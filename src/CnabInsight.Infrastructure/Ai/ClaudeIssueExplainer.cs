using CnabInsight.Application.Explanations;
using CnabInsight.Application.Parsing;
using CnabInsight.Domain.Validation;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace CnabInsight.Infrastructure.Ai;

/// <summary>
/// Asks Claude for a structured explanation of the validation issues.
/// The model never sees personal data (see <see cref="ExplanationContext"/>) and never decides
/// whether the file is valid — that is deterministic. If the call fails, the rule-based
/// explanation is returned so the endpoint degrades gracefully.
/// </summary>
public sealed partial class ClaudeIssueExplainer(IChatClient chat, RuleBasedExplainer fallback, ILogger<ClaudeIssueExplainer> logger) : IIssueExplainer
{
    internal const string SystemPrompt = """
        Você é um especialista em arquivos CNAB (FEBRABAN) que ajuda times de operações financeiras.
        Você recebe os problemas que um validador determinístico já encontrou em um arquivo.
        Regras:
        - Não invente problemas: explique apenas os códigos recebidos, sem omitir nenhum.
        - Escreva em português do Brasil, para alguém que não conhece o layout.
        - Seja objetivo: uma frase para o que está errado, uma para a causa provável, uma ou duas para a correção.
        - Os dados pessoais estão mascarados com X e 9; nunca tente reconstruí-los.
        - Ordene os itens pela prioridade de correção (erros que fazem o banco rejeitar o arquivo primeiro).
        """;

    public async Task<Explanation> ExplainAsync(ParsedFile file, ValidationReport report, CancellationToken cancellationToken)
    {
        if (report.Issues.Count == 0)
            return await fallback.ExplainAsync(file, report, cancellationToken);

        try
        {
            List<ChatMessage> messages =
            [
                new(ChatRole.System, SystemPrompt),
                new(ChatRole.User, ExplanationContext.Build(file, report)),
            ];
            var response = await chat.GetResponseAsync<Explanation>(messages, new ChatOptions { Temperature = 0 }, cancellationToken: cancellationToken);
            return response.Result with { Source = "claude" };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogFallback(logger, ex);
            return await fallback.ExplainAsync(file, report, cancellationToken);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Claude explanation failed; falling back to rule-based explanation")]
    private static partial void LogFallback(ILogger logger, Exception ex);
}
