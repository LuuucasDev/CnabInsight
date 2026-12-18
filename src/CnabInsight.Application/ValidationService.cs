using CnabInsight.Application.Parsing;
using CnabInsight.Application.Rules;
using CnabInsight.Domain.Layouts;
using CnabInsight.Domain.Validation;

namespace CnabInsight.Application;

public sealed class ValidationService(IEnumerable<IValidationRule> rules)
{
    public const int MaxIssues = 500;

    public (ParsedFile File, ValidationReport Report) Validate(string content)
    {
        var file = CnabParser.Parse(content);
        var issues = rules
            .Where(r => r.AppliesTo(file))
            .SelectMany(r => r.Validate(file))
            .OrderBy(i => i.Line)
            .ThenByDescending(i => i.Severity)
            .Take(MaxIssues)
            .ToList();

        return (file, new ValidationReport(file.Layout.Name, Summarize(file), issues));
    }

    private static FileSummary Summarize(ParsedFile file)
    {
        var details = file.Lines.Where(l => l.Record?.Kind == RecordKind.Detail).ToList();
        var batches = file.Lines.Count(l => l.Record?.Kind == RecordKind.BatchHeader);
        var total = details.Where(d => d.Record!.Field("Amount") is not null).Sum(d => FieldValues.Amount(d["Amount"]));
        return new FileSummary(file.Lines.Count, batches, details.Count, total);
    }
}
