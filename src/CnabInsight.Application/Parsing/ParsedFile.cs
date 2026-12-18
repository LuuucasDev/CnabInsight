using CnabInsight.Domain.Layouts;

namespace CnabInsight.Application.Parsing;

/// <summary>A line of the file. <see cref="Number"/> is 1-based; <see cref="Record"/> is null when the type is unknown.</summary>
public sealed record ParsedLine(int Number, string Raw, RecordSpec? Record)
{
    public string this[string field] => Record?.Field(field)?.Extract(Raw) ?? string.Empty;
}

public sealed record ParsedFile(LayoutSpec Layout, IReadOnlyList<ParsedLine> Lines);
