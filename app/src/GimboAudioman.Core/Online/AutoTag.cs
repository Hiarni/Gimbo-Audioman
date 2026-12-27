using System.Net.Http;
using System.Text.RegularExpressions;
using GimboAudioman.Core.Audio;

namespace GimboAudioman.Core.Online;

/// <summary>Vergleich von Namen: ohne Groß/klein, Satzzeichen und Leerzeichen.</summary>
public static class Match
{
    public static string Norm(string s) => new(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    /// <summary>0 bis 1; steckt ein Name ganz im anderen („X“ in „X feat. Y“), 0,95, damit „Greatest Hits“ vor „Greatest Hits II“ steht.</summary>
    public static double Same(string a, string b)
    {
        var (x, y) = (Norm(a), Norm(b));
        if (x.Length == 0 || y.Length == 0) return 0;
        if (x == y) return 1;
        if (Math.Min(x.Length, y.Length) >= 4 && (x.Contains(y) || y.Contains(x))) return 0.95;
        return AlbumMatch.Similar(x, y);
    }
}

/// <summary>Nur eindeutige Treffer, Rest bleibt für die Suche von Hand; Album = selber Ordner und Album-Tag, sonst einzeln.</summary>
public static partial class AutoTag
{
    /// <summary>Von 0 bis 100.</summary>
    public const int MinScore = 90;

    public static List<List<TrackInfo>> Albums(IEnumerable<TrackInfo> files) =>
        files.Where(f => f.Album.Length > 0)
            .GroupBy(f => (Path.GetDirectoryName(f.Path) ?? "").ToLowerInvariant() + "|" + f.Album.Trim().ToLowerInvariant())
            .Select(g => g.OrderBy(f => f.Path, StringComparer.OrdinalIgnoreCase).ToList())
            .ToList();

    /// <summary>Alle wichtigen Tags und ein Cover sind da.</summary>
    public static bool Complete(TrackInfo f) =>
        f.Title.Length > 0 && f.Artist.Length > 0 && f.Album.Length > 0 && f.Year > 0 && f.Track > 0 && f.Covers > 0;

    /// <summary>Bester Treffer, wenn er eindeutig genug ist: hohe Bewertung, fast gleicher Albumname, gleiche Titelzahl.</summary>
    public static ReleaseHit? Pick(IReadOnlyList<ReleaseHit> hits, string album, int files) =>
        hits.Where(h => h.Score >= MinScore && h.Tracks == files && Match.Same(album, h.Title) >= 0.8)
            .OrderByDescending(h => h.Score)
            .FirstOrDefault();

    /// <summary>
    /// Jeder Titel (sonst Dateiname) ähnelt dem Album-Titel, und die Längen sprechen nicht mehrheitlich dagegen.
    /// Reine Nummern („Track01“) verraten nichts: dort muss jede Länge passen, sonst wäre jedes gleichnamige Album recht.
    /// </summary>
    public static bool Sure(IReadOnlyList<TrackInfo> files, IReadOnlyDictionary<TrackInfo, ReleaseTrack> match)
    {
        if (!files.All(match.ContainsKey)) return false;
        int known = 0, off = 0;
        foreach (var f in files)
        {
            var t = match[f];
            var same = SameLength(f, t);
            if (AlbumMatch.PlainNumber(f) ? same != true : Match.Same(f.Title.Length > 0 ? f.Title : Guess(f).Title, t.Title) < 0.6) return false;
            if (same is not null) known++;
            if (same == false) off++;
        }
        return off * 2 <= known;
    }

    /// <summary>Auf 5 s gleich lang; null, wenn eine der beiden Längen fehlt.</summary>
    private static bool? SameLength(TrackInfo f, ReleaseTrack t) =>
        f.Duration <= TimeSpan.Zero || t.Length <= TimeSpan.Zero ? null : (f.Duration - t.Length).Duration() <= TimeSpan.FromSeconds(5);

    /// <summary>Bester passender Treffer: genau gleicher Titel vor „… (Live)“, dann genau gleicher Interpret, dann die Reihenfolge des Dienstes.</summary>
    public static OnlineTrack? Best(IEnumerable<OnlineTrack> hits, string artist, string title) =>
        hits.Where(t => Match.Same(title, t.Title) >= 0.85 && Match.Same(artist, t.Artist) >= 0.7)
            .OrderByDescending(t => Match.Same(title, t.Title)).ThenByDescending(t => Match.Same(artist, t.Artist))
            .FirstOrDefault();

    /// <summary>Aus den Tags, fehlt etwas, aus dem Dateinamen („01 - Interpret - Titel“, „Interpret - Titel“).</summary>
    public static (string Artist, string Title) Guess(TrackInfo f)
    {
        var name = LeadingNumber().Replace(Path.GetFileNameWithoutExtension(f.Path), "").Trim();
        var cut = name.IndexOf(" - ", StringComparison.Ordinal);
        var (fileArtist, fileTitle) = cut > 0 ? (name[..cut].Trim(), name[(cut + 3)..].Trim()) : ("", name);
        return (f.Artist.Length > 0 ? f.Artist : fileArtist, f.Title.Length > 0 ? f.Title : fileTitle);
    }

    [GeneratedRegex(@"^\d{1,3}\s*[-._)]?\s+")]
    private static partial Regex LeadingNumber();

    /// <summary>Erst iTunes, dann Deezer; nur ein eindeutiger Treffer mit passender Zuordnung zählt.</summary>
    public static async Task<(Release Release, Dictionary<TrackInfo, ReleaseTrack> Match)?> FindAlbumAsync(HttpClient http, IReadOnlyList<TrackInfo> album, CancellationToken ct)
    {
        var artist = album[0].AlbumArtist.Length > 0 ? album[0].AlbumArtist : album[0].Artist;
        var name = album[0].Album;
        var sources = new Func<Task<List<ReleaseHit>>>[]
        {
            () => new ITunes(http).SearchAlbumsAsync(artist, name, ct),
            () => new Deezer(http).SearchAlbumsAsync(artist, name, ct),
        };
        for (var i = 0; i < sources.Length; i++)
        {
            try
            {
                if (Pick(await sources[i]().ConfigureAwait(false), name, album.Count) is not { } hit) continue;
                var release = await Lookup.GetReleaseAsync(http, hit.Id, ct).ConfigureAwait(false);
                var match = AlbumMatch.Match(album, release);
                if (Sure(album, match)) return (release, match);
            }
            // Quelle ausgelastet oder weg: die nächste übernimmt; erst der Fehler der letzten geht hoch
            catch (Exception ex) when (i < sources.Length - 1 && (ex is HttpRequestException or System.Text.Json.JsonException || ex is TaskCanceledException && !ct.IsCancellationRequested))
            {
            }
        }
        return null;
    }

    /// <summary>Gleicher Titel und Interpret, erst iTunes, dann Deezer.</summary>
    public static async Task<(Release Release, ReleaseTrack Track)?> FindTrackAsync(HttpClient http, TrackInfo f, CancellationToken ct)
    {
        var (artist, title) = Guess(f);
        if (title.Length == 0 || artist.Length == 0) return null;
        var others = new Func<Task<List<OnlineTrack>>>[] { () => new ITunes(http).SearchTracksAsync(artist, title, ct), () => new Deezer(http).SearchTracksAsync(artist, title, ct) };
        for (var i = 0; i < others.Length; i++)
        {
            try
            {
                if (Best((await others[i]().ConfigureAwait(false)).Where(t => !t.AlbumId.EndsWith(":0", StringComparison.Ordinal) && t.AlbumId.Length > 3), artist, title) is not { } hit) continue;
                var release = await Lookup.GetReleaseAsync(http, hit.AlbumId, ct).ConfigureAwait(false);
                // „Lied“ gegen „Lied (Live)“ und andere Länge: eine andere Aufnahme, kein Treffer
                if (release.Tracks.FirstOrDefault(t => t.Id == hit.Id) is { } track && (Match.Same(title, track.Title) >= 1 || SameLength(f, track) != false)) return (release, track);
            }
            catch (Exception ex) when (i < others.Length - 1 && (ex is HttpRequestException or System.Text.Json.JsonException || ex is TaskCanceledException && !ct.IsCancellationRequested))
            {
            }
        }
        return null;
    }

    /// <summary>Nur leere Felder füllen (Titel aus einem Album, das selbst nicht eindeutig zu finden war).</summary>
    public static TagEdit FillMissing(TrackInfo f, Release r, ReleaseTrack t) => new()
    {
        Title = f.Title.Length == 0 ? t.Title : null,
        Artist = f.Artist.Length == 0 ? t.Artist : null,
        Year = f.Year == 0 && r.Year > 0 ? r.Year : null,
        Genre = f.Genre.Length == 0 && r.Genre.Length > 0 ? r.Genre : null,
    };
}

public static class Lookup
{
    public static HttpClient CreateClient(string version)
    {
        var h = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd($"GimboAudioman/{version} ( https://github.com/Hiarni/Gimbo-Audioman )");
        h.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        return h;
    }

    public static string SourceOf(string id) => id.StartsWith(Deezer.Prefix, StringComparison.Ordinal) ? "Deezer" : "iTunes";

    public static Task<Release> GetReleaseAsync(HttpClient http, string id, CancellationToken ct = default) =>
        SourceOf(id) == "Deezer" ? new Deezer(http).GetAlbumAsync(id, ct) : new ITunes(http).GetAlbumAsync(id, ct);

    /// <summary>null, wenn es keins gibt.</summary>
    public static async Task<byte[]?> CoverAsync(HttpClient http, Release r, int size, CancellationToken ct = default) =>
        r.Cover.Length > 0 ? await DownloadAsync(http, r.Cover, size, ct).ConfigureAwait(false) : null;

    /// <summary>In der gewünschten Größe (sonst 1000 × 1000), geräte-sicher als Standard-JPEG.</summary>
    public static async Task<byte[]?> DownloadAsync(HttpClient http, string coverXl, int size, CancellationToken ct = default)
    {
        foreach (var url in new[] { Deezer.CoverUrl(coverXl, size), coverXl }.Distinct())
        {
            using var resp = await http.GetAsync(url, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) continue;
            var bytes = await resp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
            try { return CoverImage.Prepare(bytes, size); }
            catch (Exception ex) when (ex is NotSupportedException or FileFormatException or ArgumentException) { continue; }
        }
        return null;
    }

    /// <summary>Album (ohne Album den Titel) erst bei Deezer (schnell), dann bei iTunes (etwa 20 Anfragen je Minute).</summary>
    public static async Task<byte[]?> FindCoverAsync(HttpClient http, TrackInfo f, int size, CancellationToken ct = default)
    {
        var artist = f.AlbumArtist.Length > 0 ? f.AlbumArtist : AutoTag.Guess(f).Artist;
        var g = AutoTag.Guess(f);
        var sources = new (Func<Task<List<ReleaseHit>>> Albums, Func<Task<List<OnlineTrack>>> Tracks)[]
        {
            (() => new Deezer(http).SearchAlbumsAsync(artist, f.Album, ct), () => new Deezer(http).SearchTracksAsync(g.Artist, g.Title, ct)),
            (() => new ITunes(http).SearchAlbumsAsync(artist, f.Album, ct), () => new ITunes(http).SearchTracksAsync(g.Artist, g.Title, ct)),
        };
        for (var i = 0; i < sources.Length; i++)
        {
            try
            {
                string? url = null;
                // ohne Interpret gäbe es zu „Greatest Hits“ das Bild irgendeines Albums
                if (f.Album.Length > 0 && artist.Length > 0)
                    url = (await sources[i].Albums().ConfigureAwait(false)).Where(h => h.Score >= 80).OrderByDescending(h => h.Score).FirstOrDefault()?.Cover;
                else if (f.Album.Length == 0 && g.Title.Length > 0)
                    url = AutoTag.Best(await sources[i].Tracks().ConfigureAwait(false), g.Artist, g.Title)?.Cover;
                if (!string.IsNullOrEmpty(url) && await DownloadAsync(http, url, size, ct).ConfigureAwait(false) is { } image) return image;
            }
            catch (Exception ex) when (i < sources.Length - 1 && (ex is HttpRequestException or System.Text.Json.JsonException || ex is TaskCanceledException && !ct.IsCancellationRequested))
            {
            }
        }
        return null;
    }
}
