using CnabInsight.Application.Parsing;
using CnabInsight.Domain.Layouts;
using CnabInsight.Domain.Validation;

namespace CnabInsight.Application.Rules;

/// <summary>Flags detail records with a zero amount and payment dates far in the past.</summary>
public sealed class AmountRule(TimeProvider clock) : IValidationRule
{
    public bool AppliesTo(ParsedFile file) => true;

    public IEnumerable<ValidationIssue> Validate(ParsedFile file)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        foreach (var line in file.Lines.Where(l => l.Record?.Kind == RecordKind.Detail && l.Raw.Length == file.Layout.LineLength))
        {
            var amountField = line.Record!.Field("Amount");
            if (amountField is null) continue;

            var raw = line["Amount"];
            if (FieldValues.IsNumeric(raw) && FieldValues.Amount(raw) == 0)
                yield return new("ZERO_AMOUNT", Severity.Error, line.Number, "O valor do registro está zerado.", "Amount", amountField.Start, amountField.Length, raw);

            if (line.Record.Field("PaymentDate") is { } dateField && FieldValues.TryDate(line["PaymentDate"], out var date) && date < today.AddDays(-30))
                yield return new("OLD_PAYMENT_DATE", Severity.Warning, line.Number, $"Data de pagamento {date:dd/MM/yyyy} está mais de 30 dias no passado; o banco pode rejeitar.", "PaymentDate", dateField.Start, dateField.Length, line["PaymentDate"]);
        }
    }
}
