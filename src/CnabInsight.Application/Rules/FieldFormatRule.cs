using CnabInsight.Application.Parsing;
using CnabInsight.Domain.Layouts;
using CnabInsight.Domain.Validation;

namespace CnabInsight.Application.Rules;

/// <summary>Checks each field against its declared type, required flag and expected constant.</summary>
public sealed class FieldFormatRule : IValidationRule
{
    public bool AppliesTo(ParsedFile file) => true;

    public IEnumerable<ValidationIssue> Validate(ParsedFile file)
    {
        foreach (var line in file.Lines.Where(l => l.Record is not null && l.Raw.Length == file.Layout.LineLength))
        {
            foreach (var field in line.Record!.Fields)
            {
                var issue = Check(line, field);
                if (issue is not null) yield return issue;
            }
        }
    }

    private static ValidationIssue? Check(ParsedLine line, FieldSpec field)
    {
        var raw = field.Extract(line.Raw);
        var value = raw.Trim();
        // Sensitive values are never echoed back; the explainer must not receive personal data.
        var shown = field.Sensitive ? null : raw;

        ValidationIssue Issue(string code, string message, string? expected = null) =>
            new(code, Severity.Error, line.Number, message, field.Name, field.Start, field.Length, shown, expected);

        if (field.Expected is not null && value != field.Expected)
            return Issue("UNEXPECTED_VALUE", $"{Label(field)} deve ser \"{field.Expected}\".", field.Expected);

        if (value.Length == 0)
            return field.Required ? Issue("REQUIRED", $"{Label(field)} é obrigatório e está vazio.") : null;

        return field.Type switch
        {
            FieldType.Numeric or FieldType.Amount when !FieldValues.IsNumeric(raw) =>
                Issue("NOT_NUMERIC", $"{Label(field)} deve conter apenas dígitos, preenchido com zeros à esquerda."),
            FieldType.Date when !FieldValues.TryDate(raw, out _) =>
                Issue("INVALID_DATE", $"{Label(field)} não é uma data válida no formato DDMMAAAA.", "DDMMAAAA"),
            FieldType.ShortDate when !FieldValues.TryShortDate(raw, out _) =>
                Issue("INVALID_DATE", $"{Label(field)} não é uma data válida no formato DDMMAA.", "DDMMAA"),
            _ => null,
        };
    }

    private static string Label(FieldSpec f) =>
        $"O campo {f.Name} (posições {f.Start}-{f.End}{(f.Description is null ? string.Empty : $", {f.Description}")})";
}
