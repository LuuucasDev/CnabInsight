using CnabInsight.Application.Parsing;
using CnabInsight.Domain.Validation;

namespace CnabInsight.Application.Explanations;

/// <summary>Deterministic fallback used in demo mode (no API key) and when the LLM is unavailable.</summary>
public sealed class RuleBasedExplainer : IIssueExplainer
{
    private static readonly Dictionary<string, (string Cause, string Fix)> Catalog = new()
    {
        ["LINE_LENGTH"] = ("Campo preenchido sem padding fixo, quebra de linha extra ou encoding que altera o tamanho (ex.: UTF-8 com acentos).", "Gere cada registro com exatamente o tamanho do layout, completando com espaços (alfanuméricos) ou zeros (numéricos), e salve em ASCII/ISO-8859-1."),
        ["UNKNOWN_RECORD"] = ("Linha em branco, registro de outro layout ou deslocamento de posições.", "Remova linhas extras e confira se o tipo de registro está na posição correta."),
        ["NOT_NUMERIC"] = ("Campo numérico preenchido com espaços ou caracteres (ex.: pontos e traços de CPF).", "Preencha campos numéricos apenas com dígitos, com zeros à esquerda."),
        ["INVALID_DATE"] = ("Data em formato diferente (AAAAMMDD, com barras) ou data inexistente.", "Use o formato exigido pelo layout (DDMMAAAA no 240, DDMMAA no 400)."),
        ["REQUIRED"] = ("Campo obrigatório não mapeado na geração do arquivo.", "Preencha o campo com o valor correspondente do sistema de origem."),
        ["UNEXPECTED_VALUE"] = ("Constante do layout gravada com valor diferente do manual.", "Ajuste o valor fixo conforme o manual do banco."),
        ["INVALID_DOCUMENT"] = ("CPF/CNPJ digitado errado ou truncado no cadastro.", "Corrija o documento no cadastro de origem e gere o arquivo novamente."),
        ["INVALID_DOCUMENT_TYPE"] = ("Tipo de inscrição não informado.", "Use 1 para CPF e 2 para CNPJ."),
        ["BATCH_COUNT"] = ("O contador do trailer não foi atualizado após incluir ou remover registros do lote.", "Calcule a quantidade como header + detalhes + trailer do lote."),
        ["BATCH_TOTAL"] = ("Arredondamento ou registro incluído/removido sem recalcular a somatória.", "Recalcule a somatória a partir dos segmentos A do lote, em centavos (inteiros)."),
        ["FILE_RECORD_COUNT"] = ("O trailer do arquivo não considera todas as linhas.", "Conte todas as linhas do arquivo, incluindo headers e trailers."),
        ["FILE_LOT_COUNT"] = ("Lote adicionado ou removido sem atualizar o trailer do arquivo.", "Informe no trailer o número de lotes (headers tipo 1)."),
        ["RECORD_SEQUENCE"] = ("Numeração reiniciada ou registros reordenados após a geração.", "Renumere os registros em sequência contínua."),
        ["LOT_SEQUENCE"] = ("Lotes reordenados ou removidos.", "Numere os lotes a partir de 0001, sem saltos."),
        ["BANK_MISMATCH"] = ("Arquivo montado juntando registros de bancos diferentes.", "Gere um arquivo por banco."),
        ["ZERO_AMOUNT"] = ("Valor não preenchido ou conversão de decimal falhou.", "Grave o valor em centavos, sem separador decimal."),
    };

    public Task<Explanation> ExplainAsync(ParsedFile file, ValidationReport report, CancellationToken cancellationToken)
    {
        var items = report.Issues
            .GroupBy(i => i.Code)
            .OrderByDescending(g => g.Max(i => i.Severity))
            .ThenByDescending(g => g.Count())
            .Select(g =>
            {
                var (cause, fix) = Catalog.GetValueOrDefault(g.Key, ("Verifique o manual do layout para este campo.", "Corrija o valor conforme o manual e gere o arquivo novamente."));
                return new IssueExplanation(g.Key, g.Select(i => i.Line).Distinct().ToList(), g.First().Message, cause, fix);
            })
            .ToList();

        var summary = report.IsValid
            ? $"Nenhum erro bloqueante: o arquivo segue o layout {file.Layout.Name}." + (report.WarningCount > 0 ? $" Há {report.WarningCount} alerta(s) para revisar." : string.Empty)
            : $"O arquivo tem {report.ErrorCount} erro(s) e provavelmente será rejeitado pelo banco. Comece por: {items[0].Code}.";

        return Task.FromResult(new Explanation(summary, items, "rules"));
    }
}
