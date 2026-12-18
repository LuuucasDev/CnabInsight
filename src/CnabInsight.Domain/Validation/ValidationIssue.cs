using System.Text.Json.Serialization;

namespace CnabInsight.Domain.Validation;

[JsonConverter(typeof(JsonStringEnumConverter<Severity>))]
public enum Severity
{
    Warning,
    Error,
}

/// <summary>A problem found in the file. <paramref name="Line"/> is 1-based; 0 means the whole file.</summary>
public sealed record ValidationIssue(
    string Code,
    Severity Severity,
    int Line,
    string Message,
    string? Field = null,
    int? Start = null,
    int? Length = null,
    string? Found = null,
    string? Expected = null);
