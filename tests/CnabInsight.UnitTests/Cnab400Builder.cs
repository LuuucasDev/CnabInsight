namespace CnabInsight.UnitTests;

public static class Cnab400Builder
{
    private static string Line(params (int Start, string Value)[] fields)
    {
        var chars = new string(' ', 400).ToCharArray();
        foreach (var (start, value) in fields) value.CopyTo(0, chars, start - 1, value.Length);
        return new string(chars);
    }

    public static List<string> BuildLines(int titles = 2)
    {
        var today = DateTime.UtcNow;
        var lines = new List<string>
        {
            Line((1, "0"), (2, "1"), (3, "REMESSA"), (10, "01"), (12, "COBRANCA".PadRight(15)), (47, "EMPRESA EXEMPLO LTDA".PadRight(30)),
                 (77, "237"), (80, "BRADESCO".PadRight(15)), (95, today.ToString("ddMMyy")), (395, "000001")),
        };
        for (var i = 0; i < titles; i++)
        {
            lines.Add(Line((1, "1"), (2, "02"), (4, Cnab240Builder.CompanyCnpj), (38, $"TIT{i:00000}".PadRight(25)),
                (121, today.AddDays(30).ToString("ddMMyy")), (127, (15000 + i).ToString("0000000000000")), (151, today.ToString("ddMMyy")),
                (219, "01"), (221, Cnab240Builder.BeneficiaryCpf.PadLeft(14, '0')), (235, "CICLANO DA SILVA".PadRight(40)), (395, (lines.Count + 1).ToString("000000"))));
        }
        lines.Add(Line((1, "9"), (395, (lines.Count + 1).ToString("000000"))));
        return lines;
    }
}
