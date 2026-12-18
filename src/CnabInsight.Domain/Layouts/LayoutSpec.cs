namespace CnabInsight.Domain.Layouts;

public abstract class LayoutSpec
{
    public abstract string Name { get; }
    public abstract int LineLength { get; }
    public abstract IReadOnlyList<RecordSpec> Records { get; }

    /// <summary>Identifies the record type of a raw line, or null when it is unknown.</summary>
    public abstract RecordSpec? Identify(string line);

    /// <summary>Human-readable key that identifies the record type in a line (used in error messages).</summary>
    public abstract string DescribeKey(string line);
}
