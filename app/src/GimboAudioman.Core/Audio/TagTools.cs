using System.Globalization;
using System.Text.RegularExpressions;

namespace GimboAudioman.Core.Audio;

public enum CaseMode
{
    Title,
    Sentence,
    Upper,
    Lower,
}

/// <summary>Textwerkzeuge für Tags: Groß/klein, Suchen und Ersetzen, Aufräumen, „feat.“ vereinheitlichen.</summary>
public static partial class TagTools
{
    public static readonly string[] TextFields = ["Title", "Artist", "AlbumArtist", "Album", "Genre", "Composer", "Comment"];

    // bleiben im Titel klein, außer am Anfang
    private static readonly HashSet<string> Small = new(["a", "an", "the", "and", "or", "of", "in", "on", "at", "to", "for", "by", "with", "vs.", "feat.", "ft."], StringComparer.OrdinalIgnoreCase);

    public static string ChangeCase(string s, CaseMode m)
    {
        var inv = CultureInfo.InvariantCulture;
        switch (m)
        {
            case CaseMode.Upper: return s.ToUpper(inv);
            case CaseMode.Lower: return s.ToLower(inv);
            case CaseMode.Sentence:
                var low = s.ToLower(inv);
                var first = low.ToList().FindIndex(char.IsLetter);
                return first < 0 ? low : low[..first] + char.ToUpper(low[first], inv) + low[(first + 1)..];
        }
        // Steht alles in Versalien, ist „DJ“ kein Kürzel, sondern nur laut geschrieben
        var allUpper = s == s.ToUpper(inv);
        var words = s.Split(' ');
        for (var i = 0; i < words.Length; i++)
        {
            var w = words[i].ToLower(inv);
            if (i > 0 && Small.Contains(w.TrimStart('(', '['))) { words[i] = w; continue; }
            if (!allUpper && words[i].Count(char.IsLetter) is >= 2 and <= 4 && words[i] == words[i].ToUpper(inv)) continue;
            var at = w.ToList().FindIndex(char.IsLetter);
            words[i] = at < 0 ? w : w[..at] + char.ToUpper(w[at], inv) + w[(at + 1)..];
        }
        return string.Join(' ', words);
    }

    public static string Replace(string s, string find, string with, bool ignoreCase) =>
        find.Length == 0 ? s : s.Replace(find, with, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    /// <summary>Trimmen, mehrfache Leerzeichen zu einem, kein Leerzeichen vor Satzzeichen.</summary>
    public static string Clean(string s) => SpaceBeforePunct().Replace(Spaces().Replace(s.Trim(), " "), "$1");

    /// <summary>ft. / ft / feat / featuring (auch in Klammern) einheitlich als „feat.“.</summary>
    public static string Feat(string s) => FeatWord().Replace(s, "feat.");

    /// <summary>Wendet <paramref name="op"/> auf die gewählten Textfelder an; im Edit stehen nur Felder, die sich wirklich ändern.</summary>
    public static TagEdit Apply(TrackInfo f, Func<string, string> op, IReadOnlyCollection<string> fields)
    {
        string? N(string field, string old)
        {
            if (!fields.Contains(field)) return null;
            var neu = op(old);
            return neu == old ? null : neu;
        }
        return new TagEdit
        {
            Title = N("Title", f.Title),
            Artist = N("Artist", f.Artist),
            AlbumArtist = N("AlbumArtist", f.AlbumArtist),
            Album = N("Album", f.Album),
            Genre = N("Genre", f.Genre),
            Composer = N("Composer", f.Composer),
            Comment = N("Comment", f.Comment),
        };
    }

    [GeneratedRegex(@"\s{2,}")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\s+([,.;:!?)\]])")]
    private static partial Regex SpaceBeforePunct();

    [GeneratedRegex(@"(?<!\w)(?:featuring|feat|ft)\b\.?", RegexOptions.IgnoreCase)]
    private static partial Regex FeatWord();
}
