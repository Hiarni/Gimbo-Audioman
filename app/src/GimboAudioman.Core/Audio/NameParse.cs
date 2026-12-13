using System.Text;
using System.Text.RegularExpressions;
using GimboAudioman.Core.Rename;

namespace GimboAudioman.Core.Audio;

/// <summary>
/// Tags aus dem Dateinamen: das Umbenennungsmuster rückwärts. Platzhalter wie im <see cref="Renamer"/> (deutsch oder englisch),
/// „/“ greift auf die Ordner darüber, ein Teil in [eckigen Klammern] darf fehlen.
/// </summary>
public static class NameParse
{
    public const string DefaultPattern = "{Track} - {Artist} - {Title}";

    private static readonly string[] Known = ["Artist", "AlbumArtist", "Album", "Title", "Track", "Disc", "Year", "Genre"];

    /// <summary>Nur gefundene Felder sind gesetzt; passt der Name nicht zum Muster (oder ist ein Platzhalter unbekannt), null.</summary>
    public static TagEdit? Parse(string path, string pattern)
    {
        if (ToRegex(pattern) is not { } regex) return null;
        // so viele Pfadteile wie das Muster Ebenen hat, der letzte ohne Endung
        var depth = pattern.Count(c => c is '/' or '\\') + 1;
        var parts = path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < depth) return null;
        parts[^1] = Path.GetFileNameWithoutExtension(parts[^1]);
        var m = regex.Match(string.Join('/', parts[^depth..]).Replace('_', ' '));
        if (!m.Success) return null;

        string? Text(string f) => m.Groups[f].Success ? m.Groups[f].Value.Trim() : null;
        uint? Num(string f) => uint.TryParse(Text(f), out var n) ? n : null;
        return new TagEdit
        {
            Artist = Text("Artist"),
            AlbumArtist = Text("AlbumArtist"),
            Album = Text("Album"),
            Title = Text("Title"),
            Track = Num("Track"),
            Disc = Num("Disc"),
            Year = Num("Year"),
            Genre = Text("Genre"),
        };
    }

    private static Regex? ToRegex(string pattern)
    {
        var sb = new StringBuilder("^");
        var i = 0;
        while (i < pattern.Length)
        {
            var c = pattern[i];
            if (c == '{')
            {
                var close = pattern.IndexOf('}', i);
                if (close < 0) return null;
                var token = pattern[i..(close + 1)];
                var en = Renamer.ToEnglish.FirstOrDefault(t => t.De.Equals(token, StringComparison.OrdinalIgnoreCase)).En ?? token;
                var field = en.Trim('{', '}');
                if (field.Equals("TrackArtist", StringComparison.OrdinalIgnoreCase)) field = "Artist";
                field = Known.FirstOrDefault(k => k.Equals(field, StringComparison.OrdinalIgnoreCase));
                if (field is null) return null;
                sb.Append(field is "Track" or "Disc" or "Year" ? $@"(?<{field}>\d+)" : $"(?<{field}>.+?)");
                i = close + 1;
                continue;
            }
            sb.Append(c switch
            {
                '[' => "(?:",
                ']' => ")?",
                '\\' => "/",
                // „_“ im Dateinamen gilt als Leerzeichen, also auch im Muster
                '_' => " ",
                _ => Regex.Escape(c.ToString()),
            });
            i++;
        }
        try
        {
            return new Regex(sb.Append('$').ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        // z. B. „]“ ohne „[“
        catch (ArgumentException)
        {
            return null;
        }
    }
}
