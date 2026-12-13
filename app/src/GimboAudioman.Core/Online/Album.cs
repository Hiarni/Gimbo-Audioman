using GimboAudioman.Core.Audio;

namespace GimboAudioman.Core.Online;

/// <summary>Ein Album aus der Suche; Kennung mit Vorsilbe der Quelle („it:“, „dz:“). Bewertung 0 bis 100: wie gut es zur Suche passt.</summary>
public sealed record ReleaseHit(string Id, string Title, string Artist, string Date, string Country, int Tracks, string Format, int Score)
{
    public string Year => Date.Length >= 4 ? Date[..4] : Date;
    /// <summary>Bild-Adresse, wie die Quelle sie mitliefert.</summary>
    public string Cover { get; init; } = "";
    public string Source => Lookup.SourceOf(Id);
}

public sealed record ReleaseTrack(int Disc, int Number, string Title, string Artist, TimeSpan Length, string Id);

public sealed record Release(string Id, string Title, string Artist, string Date, string Genre, List<ReleaseTrack> Tracks, int Discs)
{
    public uint Year => Date.Length >= 4 && uint.TryParse(Date[..4], out var y) ? y : 0;
    public string Cover { get; init; } = "";
    public string Source => Lookup.SourceOf(Id);
}

/// <summary>Ordnet die gewählten Dateien den Titeln eines Albums zu.</summary>
public static partial class AlbumMatch
{
    /// <summary>
    /// Erst nach CD und Nummer aus den Tags; ohne Nummern nach Reihenfolge der Dateinamen, wenn die Anzahl passt;
    /// sonst nach ähnlichstem Titel. Nicht zuordenbare Dateien fehlen im Ergebnis.
    /// </summary>
    public static Dictionary<TrackInfo, ReleaseTrack> Match(IReadOnlyList<TrackInfo> files, Release release)
    {
        var result = new Dictionary<TrackInfo, ReleaseTrack>();
        var free = release.Tracks.ToList();
        var numbered = files.Where(f => f.Track > 0).ToList();
        foreach (var f in numbered)
        {
            var disc = f.Disc > 0 ? (int)f.Disc : 1;
            var hit = free.FirstOrDefault(t => t.Number == f.Track && t.Disc == disc)
                      ?? (release.Discs == 1 || f.Disc == 0 ? free.FirstOrDefault(t => t.Number == f.Track) : null);
            if (hit is null) continue;
            result[f] = hit;
            free.Remove(hit);
        }
        // natürliche Reihenfolge: „2 …“ vor „10 …“
        var rest = files.Where(f => !result.ContainsKey(f)).OrderBy(f => Natural(f.Path), StringComparer.OrdinalIgnoreCase).ToList();
        if (rest.Count == 0) return result;
        // Reihenfolge nur, wenn die Dateien nichts verraten („Track01“, „03“); sonst entscheidet der Name
        if (result.Count == 0 && rest.Count == free.Count && rest.All(PlainNumber))
        {
            for (var i = 0; i < rest.Count; i++) result[rest[i]] = free[i];
            return result;
        }
        foreach (var f in rest)
        {
            var name = Norm(f.Title.Length > 0 ? f.Title : Path.GetFileNameWithoutExtension(f.Path));
            var best = free.Select(t => (t, score: Similar(name, Norm(t.Title)))).OrderByDescending(x => x.score).FirstOrDefault();
            if (best.t is null || best.score < 0.5) continue;
            result[f] = best.t;
            free.Remove(best.t);
        }
        return result;
    }

    /// <summary>Ohne Titel-Tag und der Dateiname ist nur eine Nummer („Track01“, „03“, „Audiotrack 7“).</summary>
    public static bool PlainNumber(TrackInfo f) => f.Title.Length == 0 && OnlyNumber().IsMatch(Path.GetFileNameWithoutExtension(f.Path));

    [System.Text.RegularExpressions.GeneratedRegex(@"^\W*(track|titel|audio\s*track|piste|spur|song)?\W*\d{1,3}\W*$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
    private static partial System.Text.RegularExpressions.Regex OnlyNumber();

    private static string Natural(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"\d+", m => m.Value.PadLeft(8, '0'));

    private static string Norm(string s) => new(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    /// <summary>0 bis 1: Anteil gemeinsamer Zeichenpaare (Dice), robust gegen Nummern und Satzzeichen im Dateinamen.</summary>
    public static double Similar(string a, string b)
    {
        if (a.Length == 0 || b.Length == 0) return 0;
        // Enthaltensein zählt fast voll, der längere gemeinsame Teil gewinnt („Love Song“ vor „Love“ für „03 - Love Song“)
        if (a.Contains(b) || b.Contains(a)) return 0.9 + 0.1 * Math.Min(a.Length, b.Length) / Math.Max(a.Length, b.Length);
        static List<string> Pairs(string s) => Enumerable.Range(0, Math.Max(0, s.Length - 1)).Select(i => s.Substring(i, 2)).ToList();
        var pa = Pairs(a);
        var pb = Pairs(b);
        if (pa.Count + pb.Count == 0) return 0;
        var common = 0;
        foreach (var p in pa)
        {
            var i = pb.IndexOf(p);
            if (i < 0) continue;
            common++;
            pb.RemoveAt(i);
        }
        return 2.0 * common / (pa.Count + Pairs(b).Count);
    }

    /// <summary>Tags, die eine Datei aus dem Album bekommt.</summary>
    public static TagEdit Edit(Release r, ReleaseTrack t) => new()
    {
        Title = t.Title,
        Artist = t.Artist,
        AlbumArtist = r.Artist,
        Album = r.Title,
        Year = r.Year > 0 ? r.Year : null,
        Track = (uint)t.Number,
        TrackCount = (uint)r.Tracks.Count(x => x.Disc == t.Disc),
        Disc = (uint)t.Disc,
        DiscCount = (uint)r.Discs,
        Genre = r.Genre.Length > 0 ? r.Genre : null,
    };
}
