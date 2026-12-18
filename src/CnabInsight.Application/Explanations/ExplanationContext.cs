using System.Text;
using CnabInsight.Application.Parsing;
using CnabInsight.Domain.Validation;

namespace CnabInsight.Application.Explanations;

/// <summary>
/// Builds the context sent to the LLM. Sensitive fields (names, documents, accounts, addresses)
/// are masked before anything leaves the process — the model sees structure, never personal data (LGPD).
/// </summary>
public static class ExplanationContext
{
    public const int MaxGroups = 25;
    public const int MaxSampleLines = 3;

    public static string MaskLine(ParsedLine line)
    {
        if (line.Record is null) return line.Raw;
        var chars = line.Raw.ToCharArray();
        foreach (var f in line.Record.Fields.Where(f => f.Sensitive))
        {
            for (var i = f.Start - 1; i < Math.Min(f.End, chars.Length); i++)
                chars[i] = chars[i] == ' ' ? ' ' : (char.IsAsciiDigit(chars[i]) ? '9' : 'X');
        }
        return new string(chars);
    }

    public static string Build(ParsedFile file, ValidationReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Layout: {file.Layout.Name} ({file.Layout.LineLength} posições por linha)");
        sb.AppendLine($"Resumo: {report.Summary.Lines} linhas, {report.Summary.Batches} lotes, {report.Summary.Details} detalhes, {report.ErrorCount} erros, {report.WarningCount} alertas.");
        sb.AppendLine();
        sb.AppendLine("Problemas agrupados por código (dados pessoais mascarados com X/9):");

        foreach (var group in report.Issues.GroupBy(i => i.Code).Take(MaxGroups))
        {
            var first = group.First();
            sb.AppendLine();
            sb.AppendLine($"## {group.Key} — {group.Count()} ocorrência(s), severidade {first.Severity}");
            sb.AppendLine($"Linhas: {string.Join(", ", group.Select(i => i.Line).Distinct().Take(20))}");
            foreach (var issue in group.Take(MaxSampleLines))
            {
                sb.AppendLine($"- Linha {issue.Line}: {issue.Message}" +
                    (issue.Found is null ? string.Empty : $" Encontrado: \"{issue.Found}\".") +
                    (issue.Expected is null ? string.Empty : $" Esperado: \"{issue.Expected}\"."));
                if (issue.Line > 0 && issue.Line <= file.Lines.Count)
                    sb.AppendLine($"  Registro: `{MaskLine(file.Lines[issue.Line - 1])}`");
            }
        }
        return sb.ToString();
    }
}
