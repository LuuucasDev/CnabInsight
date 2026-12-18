using CnabInsight.Domain.Layouts;

namespace CnabInsight.Application.Parsing;

public sealed class UnsupportedLayoutException(string message) : Exception(message);

public static class CnabParser
{
    private static readonly LayoutSpec[] Layouts = [Cnab240Layout.Instance, Cnab400Layout.Instance];

    public static IReadOnlyList<LayoutSpec> SupportedLayouts => Layouts;

    public static ParsedFile Parse(string content)
    {
        var lines = content.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n')
            .Split('\n')
            .Select(l => l.TrimEnd('\u001a')) // EOF marker written by some legacy systems
            .ToList();
        while (lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);

        if (lines.Count == 0) throw new UnsupportedLayoutException("O arquivo está vazio.");

        var layout = Detect(lines);
        var parsed = lines.Select((raw, i) => new ParsedLine(i + 1, raw, layout.Identify(raw))).ToList();
        return new ParsedFile(layout, parsed);
    }

    /// <summary>Picks the layout whose line length matches most lines (tolerates a few broken lines).</summary>
    private static LayoutSpec Detect(IReadOnlyList<string> lines)
    {
        var best = Layouts
            .Select(l => (Layout: l, Matches: lines.Count(x => x.Length == l.LineLength)))
            .OrderByDescending(x => x.Matches)
            .First();

        if (best.Matches == 0)
        {
            var lengths = string.Join(", ", lines.Select(l => l.Length).Distinct().Take(5));
            throw new UnsupportedLayoutException(
                $"Não foi possível identificar o layout: as linhas têm {lengths} caracteres; o esperado é 240 (CNAB 240) ou 400 (CNAB 400).");
        }
        return best.Layout;
    }
}
