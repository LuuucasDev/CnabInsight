namespace CnabInsight.Domain.Validation;

public sealed record FileSummary(int Lines, int Batches, int Details, decimal TotalAmount);

public sealed record ValidationReport(string Layout, FileSummary Summary, IReadOnlyList<ValidationIssue> Issues)
{
    public bool IsValid => Issues.All(i => i.Severity != Severity.Error);
    public int ErrorCount => Issues.Count(i => i.Severity == Severity.Error);
    public int WarningCount => Issues.Count(i => i.Severity == Severity.Warning);
}
