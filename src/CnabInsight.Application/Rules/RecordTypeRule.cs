using CnabInsight.Application.Parsing;
using CnabInsight.Domain.Validation;

namespace CnabInsight.Application.Rules;

public sealed class RecordTypeRule : IValidationRule
{
    public bool AppliesTo(ParsedFile file) => true;

    public IEnumerable<ValidationIssue> Validate(ParsedFile file)
    {
        foreach (var line in file.Lines.Where(l => l.Record is null))
        {
            yield return new ValidationIssue("UNKNOWN_RECORD", Severity.Error, line.Number,
                $"Tipo de registro desconhecido para o layout {file.Layout.Name}.",
                Found: file.Layout.DescribeKey(line.Raw));
        }
    }
}
