namespace CnabInsight.Domain.Layouts;

public enum FieldType
{
    Alphanumeric,
    Numeric,
    /// <summary>Date in DDMMYYYY format (CNAB 240).</summary>
    Date,
    /// <summary>Date in DDMMYY format (CNAB 400).</summary>
    ShortDate,
    /// <summary>Numeric amount with two implied decimal places.</summary>
    Amount,
}

/// <summary>A fixed-width field. <paramref name="Start"/> is 1-based, as in the FEBRABAN manuals.</summary>
public sealed record FieldSpec(
    string Name,
    int Start,
    int Length,
    FieldType Type,
    bool Required = false,
    string? Expected = null,
    bool Sensitive = false,
    string? Description = null)
{
    public int End => Start + Length - 1;

    public string Extract(string line) =>
        line.Length >= End ? line.Substring(Start - 1, Length) : line.Length >= Start ? line[(Start - 1)..] : string.Empty;
}
