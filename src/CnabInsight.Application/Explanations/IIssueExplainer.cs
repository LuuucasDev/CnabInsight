using CnabInsight.Application.Parsing;
using CnabInsight.Domain.Validation;

namespace CnabInsight.Application.Explanations;

public interface IIssueExplainer
{
    Task<Explanation> ExplainAsync(ParsedFile file, ValidationReport report, CancellationToken cancellationToken);
}
