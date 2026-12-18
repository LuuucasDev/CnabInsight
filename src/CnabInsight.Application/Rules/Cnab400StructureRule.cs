using CnabInsight.Application.Parsing;
using CnabInsight.Domain.Layouts;
using CnabInsight.Domain.Validation;

namespace CnabInsight.Application.Rules;

/// <summary>Structural checks for CNAB 400: header/trailer placement, record sequence and due dates.</summary>
public sealed class Cnab400StructureRule : IValidationRule
{
    public bool AppliesTo(ParsedFile file) => file.Layout is Cnab400Layout;

    public IEnumerable<ValidationIssue> Validate(ParsedFile file)
    {
        var lines = file.Lines;
        if (lines[0].Record?.Kind != RecordKind.FileHeader)
            yield return new("MISSING_FILE_HEADER", Severity.Error, 1, "A primeira linha deve ser o header (tipo 0).");
        if (lines[^1].Record?.Kind != RecordKind.FileTrailer)
            yield return new("MISSING_FILE_TRAILER", Severity.Error, lines[^1].Number, "A última linha deve ser o trailer (tipo 9).");

        foreach (var line in lines.Where(l => l.Record is not null && l.Raw.Length == file.Layout.LineLength))
        {
            var expected = line.Number.ToString("000000");
            if (line["Sequence"] != expected)
                yield return new("RECORD_SEQUENCE", Severity.Error, line.Number, $"O nº sequencial (posições 395-400) deveria ser {expected}.", "Sequence", 395, 6, line["Sequence"], expected);

            if (line.Record!.Kind == RecordKind.Detail
                && FieldValues.TryShortDate(line["DueDate"], out var due)
                && FieldValues.TryShortDate(line["IssueDate"], out var issued)
                && due < issued)
            {
                yield return new("DUE_BEFORE_ISSUE", Severity.Error, line.Number, "A data de vencimento é anterior à data de emissão do título.", "DueDate", 121, 6, line["DueDate"]);
            }
        }
    }
}
