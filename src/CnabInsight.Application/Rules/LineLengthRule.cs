using CnabInsight.Application.Parsing;
using CnabInsight.Domain.Validation;

namespace CnabInsight.Application.Rules;

public sealed class LineLengthRule : IValidationRule
{
    public bool AppliesTo(ParsedFile file) => true;

    public IEnumerable<ValidationIssue> Validate(ParsedFile file)
    {
        var expected = file.Layout.LineLength;
        foreach (var line in file.Lines.Where(l => l.Raw.Length != expected))
        {
            yield return new ValidationIssue("LINE_LENGTH", Severity.Error, line.Number,
                $"A linha tem {line.Raw.Length} caracteres; o layout exige exatamente {expected}.",
                Found: line.Raw.Length.ToString(), Expected: expected.ToString());
        }
    }
}
