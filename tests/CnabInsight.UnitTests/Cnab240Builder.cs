namespace CnabInsight.UnitTests;

/// <summary>Builds valid CNAB 240 payment files; tests then break one thing at a time.</summary>
public sealed class Cnab240Builder
{
    public const string Bank = "341";
    public const string CompanyCnpj = "11222333000181";   // valid check digits
    public const string BeneficiaryCpf = "52998224725";   // valid check digits

    private readonly List<long[]> _batches = [];

    public Cnab240Builder WithBatch(params long[] amountsInCents)
    {
        _batches.Add(amountsInCents);
        return this;
    }

    public List<string> BuildLines()
    {
        var lines = new List<string> { FileHeader() };
        for (var b = 0; b < _batches.Count; b++)
        {
            var lot = (b + 1).ToString("0000");
            lines.Add(BatchHeader(lot));
            var seq = 0;
            foreach (var amount in _batches[b])
            {
                lines.Add(SegmentA(lot, ++seq, amount));
                lines.Add(SegmentB(lot, ++seq));
            }
            lines.Add(BatchTrailer(lot, seq + 2, _batches[b].Sum()));
        }
        lines.Add(FileTrailer(_batches.Count, lines.Count + 1));
        return lines;
    }

    public string Build() => string.Join("\r\n", BuildLines()) + "\r\n";

    public static string Set(string line, int start, string value) =>
        line[..(start - 1)] + value + line[(start - 1 + value.Length)..];

    private static string Line(params (int Start, string Value)[] fields)
    {
        var chars = new string(' ', 240).ToCharArray();
        foreach (var (start, value) in fields) value.CopyTo(0, chars, start - 1, value.Length);
        return new string(chars);
    }

    private static string FileHeader() => Line(
        (1, Bank), (4, "0000"), (8, "0"), (18, "2"), (19, CompanyCnpj), (73, "EMPRESA EXEMPLO LTDA".PadRight(30)),
        (103, "BANCO EXEMPLO".PadRight(30)), (143, "1"), (144, DateTime.UtcNow.ToString("ddMMyyyy")), (152, "120000"), (158, "000001"), (164, "089"));

    private static string BatchHeader(string lot) => Line(
        (1, Bank), (4, lot), (8, "1"), (9, "C"), (10, "20"), (12, "41"), (14, "046"), (18, "2"), (19, CompanyCnpj), (73, "EMPRESA EXEMPLO LTDA".PadRight(30)));

    private static string SegmentA(string lot, int seq, long cents) => Line(
        (1, Bank), (4, lot), (8, "3"), (9, seq.ToString("00000")), (14, "A"), (15, "0"), (18, "018"), (21, "001"),
        (24, "01234"), (29, "5"), (30, "000000123456"), (42, "7"), (44, "FULANO DE TAL".PadRight(30)),
        (74, $"PAG{seq:00000}".PadRight(20)), (94, DateTime.UtcNow.ToString("ddMMyyyy")), (102, "BRL"), (105, new string('0', 15)), (120, cents.ToString("000000000000000")));

    private static string SegmentB(string lot, int seq) => Line(
        (1, Bank), (4, lot), (8, "3"), (9, seq.ToString("00000")), (14, "B"), (18, "1"), (19, BeneficiaryCpf.PadLeft(14, '0')), (33, "RUA DAS FLORES".PadRight(30)));

    private static string BatchTrailer(string lot, int count, long total) => Line(
        (1, Bank), (4, lot), (8, "5"), (18, count.ToString("000000")), (24, total.ToString("000000000000000000")));

    private static string FileTrailer(int lots, int records) => Line(
        (1, Bank), (4, "9999"), (8, "9"), (18, lots.ToString("000000")), (24, records.ToString("000000")));
}
