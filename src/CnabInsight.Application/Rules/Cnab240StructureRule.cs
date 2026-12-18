using CnabInsight.Application.Parsing;
using CnabInsight.Domain.Layouts;
using CnabInsight.Domain.Validation;

namespace CnabInsight.Application.Rules;

/// <summary>
/// Structural checks for CNAB 240: header/trailer placement, batch nesting, sequential numbering,
/// trailer counters and the sum of payment amounts per batch.
/// </summary>
public sealed class Cnab240StructureRule : IValidationRule
{
    public bool AppliesTo(ParsedFile file) => file.Layout is Cnab240Layout;

    public IEnumerable<ValidationIssue> Validate(ParsedFile file)
    {
        var issues = new List<ValidationIssue>();
        var lines = file.Lines.Where(l => l.Record is not null).ToList();
        if (lines.Count == 0) return issues;

        if (lines[0].Record!.Kind != RecordKind.FileHeader)
            issues.Add(new("MISSING_FILE_HEADER", Severity.Error, lines[0].Number, "A primeira linha deve ser o header de arquivo (tipo 0)."));
        if (lines[^1].Record!.Kind != RecordKind.FileTrailer)
            issues.Add(new("MISSING_FILE_TRAILER", Severity.Error, lines[^1].Number, "A última linha deve ser o trailer de arquivo (tipo 9)."));

        var bank = lines[0]["BankCode"];
        foreach (var l in lines.Where(l => l["BankCode"] != bank))
            issues.Add(new("BANK_MISMATCH", Severity.Error, l.Number, $"Código do banco diferente do header do arquivo ({bank}).", "BankCode", 1, 3, l["BankCode"], bank));

        ValidateBatches(lines, issues);
        ValidateFileTrailer(file, lines, issues);
        return issues;
    }

    private static void ValidateBatches(List<ParsedLine> lines, List<ValidationIssue> issues)
    {
        var expectedLot = 1;
        ParsedLine? header = null;
        var batch = new List<ParsedLine>();

        foreach (var line in lines)
        {
            switch (line.Record!.Kind)
            {
                case RecordKind.BatchHeader:
                    if (header is not null)
                    {
                        issues.Add(new("UNCLOSED_BATCH", Severity.Error, line.Number, $"Novo lote aberto sem o trailer (tipo 5) do lote iniciado na linha {header.Number}."));
                        CheckSequence(batch, issues);
                    }
                    header = line;
                    batch = [];
                    var lot = FieldValues.Number(line["Lot"]);
                    if (lot != expectedLot)
                        issues.Add(new("LOT_SEQUENCE", Severity.Error, line.Number, $"Número do lote fora de sequência: esperado {expectedLot:0000}.", "Lot", 4, 4, line["Lot"], expectedLot.ToString("0000")));
                    expectedLot = Math.Max(expectedLot, lot) + 1;
                    break;

                case RecordKind.Detail:
                    if (header is null)
                        issues.Add(new("DETAIL_OUTSIDE_BATCH", Severity.Error, line.Number, "Registro de detalhe fora de um lote (sem header de lote antes)."));
                    else
                        batch.Add(line);
                    break;

                case RecordKind.BatchTrailer:
                    if (header is null)
                    {
                        issues.Add(new("TRAILER_WITHOUT_HEADER", Severity.Error, line.Number, "Trailer de lote sem header de lote correspondente."));
                        break;
                    }
                    CheckBatch(header, batch, line, issues);
                    header = null;
                    break;
            }
        }

        if (header is not null)
        {
            issues.Add(new("UNCLOSED_BATCH", Severity.Error, header.Number, "Lote aberto nesta linha nunca foi fechado com um trailer de lote (tipo 5)."));
            CheckSequence(batch, issues);
        }
    }

    private static void CheckSequence(List<ParsedLine> details, List<ValidationIssue> issues)
    {
        for (var i = 0; i < details.Count; i++)
        {
            var expected = (i + 1).ToString("00000");
            if (details[i]["SequenceInLot"] != expected)
                issues.Add(new("RECORD_SEQUENCE", Severity.Error, details[i].Number, $"Nº sequencial do registro no lote deveria ser {expected}.", "SequenceInLot", 9, 5, details[i]["SequenceInLot"], expected));
        }
    }

    private static void CheckBatch(ParsedLine header, List<ParsedLine> details, ParsedLine trailer, List<ValidationIssue> issues)
    {
        var lot = header["Lot"];
        foreach (var l in details.Append(trailer).Where(l => l["Lot"] != lot))
            issues.Add(new("LOT_MISMATCH", Severity.Error, l.Number, $"Registro com número de lote diferente do header do lote ({lot}).", "Lot", 4, 4, l["Lot"], lot));

        CheckSequence(details, issues);

        var expectedCount = details.Count + 2;
        var declaredCount = FieldValues.Number(trailer["RecordCount"]);
        if (declaredCount != expectedCount)
            issues.Add(new("BATCH_COUNT", Severity.Error, trailer.Number,
                $"O trailer do lote {lot} informa {declaredCount} registros, mas o lote tem {expectedCount} (header + {details.Count} detalhes + trailer).",
                "RecordCount", 18, 6, trailer["RecordCount"], expectedCount.ToString("000000")));

        var sum = details.Where(d => d.Record!.Code == "3A").Sum(d => FieldValues.Amount(d["Amount"]));
        var declared = FieldValues.Amount(trailer["TotalAmount"]);
        if (sum != declared)
            issues.Add(new("BATCH_TOTAL", Severity.Error, trailer.Number,
                $"A somatória dos valores no trailer do lote {lot} é {declared:N2}, mas a soma dos segmentos A é {sum:N2}.",
                "TotalAmount", 24, 18, trailer["TotalAmount"], ((long)(sum * 100)).ToString("000000000000000000")));

        var segmentA = details.Count(d => d.Record!.Code == "3A");
        var segmentB = details.Count(d => d.Record!.Code == "3B");
        if (segmentB > 0 && segmentB != segmentA)
            issues.Add(new("SEGMENT_PAIRING", Severity.Warning, header.Number, $"O lote {lot} tem {segmentA} segmentos A e {segmentB} segmentos B; normalmente cada A é seguido de um B."));
    }

    private static void ValidateFileTrailer(ParsedFile file, List<ParsedLine> lines, List<ValidationIssue> issues)
    {
        var trailer = lines.LastOrDefault(l => l.Record!.Kind == RecordKind.FileTrailer);
        if (trailer is null) return;

        var lots = lines.Count(l => l.Record!.Kind == RecordKind.BatchHeader);
        var declaredLots = FieldValues.Number(trailer["LotCount"]);
        if (declaredLots != lots)
            issues.Add(new("FILE_LOT_COUNT", Severity.Error, trailer.Number, $"O trailer do arquivo informa {declaredLots} lotes, mas o arquivo tem {lots}.", "LotCount", 18, 6, trailer["LotCount"], lots.ToString("000000")));

        var total = file.Lines.Count;
        var declaredTotal = FieldValues.Number(trailer["RecordCount"]);
        if (declaredTotal != total)
            issues.Add(new("FILE_RECORD_COUNT", Severity.Error, trailer.Number, $"O trailer do arquivo informa {declaredTotal} registros, mas o arquivo tem {total} linhas.", "RecordCount", 24, 6, trailer["RecordCount"], total.ToString("000000")));
    }
}
