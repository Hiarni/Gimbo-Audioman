using System.Text.RegularExpressions;

namespace GimboAudioman.Core.Util;

/// <summary>Changelog im Programm (wie Gimbo Wall): jede Version bleibt offline lesbar, auf GitHub steht nur das neueste Release.</summary>
public static partial class Changelog
{
    public sealed record Entry(string Version, string[] Points, string[] Fixes)
    {
        public bool HasFixes => Fixes.Length > 0;
        public string Teaser => Points.Length > 0 ? Points[0] : "";
        public string FixTitle => Fixes.Length == 1 ? L.T("1 Fehlerbehebung", "1 fix") : L.T($"{Fixes.Length} Fehlerbehebungen", $"{Fixes.Length} fixes");
    }

    /// <summary>Versionen aus CHANGELOG.md: „## X.Y.Z“, darunter „- “-Punkte und die Fehlerbehebungen aus der Tabelle („| &lt;picture&gt;… | Text |“).</summary>
    public static IReadOnlyList<Entry> Parse(string markdown)
    {
        var entries = new List<Entry>();
        string? version = null;
        List<string> points = [], fixes = [];
        foreach (var raw in markdown.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                Flush();
                version = line[3..].Trim();
            }
            else if (version is null) continue;
            else if (line.StartsWith("- ", StringComparison.Ordinal)) points.Add(Clean(line[2..]));
            else if (FixRow().Match(line) is { Success: true } row) fixes.Add(Clean(row.Groups["t"].Value));
        }
        Flush();
        return entries;

        void Flush()
        {
            if (version is not null) entries.Add(new Entry(version, [.. points], [.. fixes]));
            points = [];
            fixes = [];
        }
    }

    /// <summary>Die Hauptpunkte eines Updates aus seinen Release-Notizen („* “ im Abschnitt Deutsch bzw. English).</summary>
    public static string[] ReleasePoints(string? body, bool german)
    {
        if (string.IsNullOrWhiteSpace(body)) return [];
        var (wanted, other) = german ? ("Deutsch", "English") : ("English", "Deutsch");
        var m = Regex.Match(body, $@"^#{{1,6}}[^\n]*\b{wanted}\b[^\n]*\n(?<n>.*?)(?=^#{{1,6}}[^\n]*\b{other}\b|\z)",
            RegexOptions.Singleline | RegexOptions.Multiline);
        var section = m.Success ? m.Groups["n"].Value : body;
        return [.. section.Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith("* ", StringComparison.Ordinal)).Select(l => Clean(l[2..]))];
    }

    private static string Clean(string s) =>
        Regex.Replace(s, @"\[([^\]]+)\]\([^)]*\)", "$1").Replace("**", "").Replace("`", "").Trim();

    [GeneratedRegex(@"^\|\s*<picture>.*?</picture>\s*\|(?<t>.*)\|\s*$")]
    private static partial Regex FixRow();
}
