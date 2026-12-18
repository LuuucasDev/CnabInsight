using CnabInsight.Application.Parsing;
using CnabInsight.Domain.Validation;

namespace CnabInsight.Application.Rules;

public interface IValidationRule
{
    /// <summary>Returns true when the rule applies to the layout of the file.</summary>
    bool AppliesTo(ParsedFile file);

    IEnumerable<ValidationIssue> Validate(ParsedFile file);
}
