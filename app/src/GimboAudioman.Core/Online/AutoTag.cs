using System.Net.Http;
using System.Text.RegularExpressions;
using GimboAudioman.Core.Audio;

namespace GimboAudioman.Core.Online;

/// <summary>Vergleich von Namen: ohne Groß/klein, Satzzeichen und Leerzeichen.</summary>
public static class Match
{
    public static string Norm(string s) => new(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    /// <summary>0 bis 1. Steckt der eine Name ganz im anderen („Mike Posner“ in „Mike Posner feat. X“), zählt das als gleich.</summary>
    public static double Same(string a, string b)
    {
        var (x, y) = (Norm(a), Norm(b));
        if (x.Length == 0 || y.Length == 0) return 0;
        if (x == y || (Math.Min(x.Length, y.Length) >= 4 && (x.Contains(y) || y.Contains(x)))) return 1;
        return AlbumMatch.Similar(x, y);
    }
}

/// <summary>
/// Automatisch taggen: übernimmt nur eindeutige Treffer, sonst bleibt alles für die Suche von Hand.
/// Ein Album = Dateien im selben Ordner mit demselben Album-Tag; Titel ohne Album-Tag werden einzeln gesucht.
/// Erst MusicBrainz, dann iTunes, dann Deezer (alle kostenlos, ohne Konto).
/// </summary>
public static partial class AutoTag
{
    /// <summary>Mindestbewertung (0 bis 100).</summary>
    public const int MinScore = 90;

    public static List<List<TrackInfo>> Albums(IEnumerable<TrackInfo> files) =>
        files.Where(f => f.Album.Length > 0)
            .GroupBy(f => (Path.GetDirectoryName(f.Path) ?? "").ToLowerInvariant() + "|" + f.Album.Trim().ToLowerInvariant())
            .Select(g => g.OrderBy(f => f.Path, StringComparer.OrdinalIgnoreCase).ToList())
            .ToList();

    /// <summary>Hat das Album schon Tags aus MusicBrainz (alle Dateien mit derselben Album-Kennung)?</summary>
    public static bool Tagged(IReadOnlyList<TrackInfo> album) =>
        album[0].ReleaseId.Length > 0 && album.All(f => f.ReleaseId == album[0].ReleaseId);

    /// <summary>Nichts mehr zu tun: alle wichtigen Tags und ein Cover sind da.</summary>
    public static bool Complete(TrackInfo f) =>
        f.Title.Length > 0 && f.Artist.Length > 0 && f.Album.Length > 0 && f.Year > 0 && f.Track > 0 && f.Covers > 0;

    /// <summary>Bester Treffer, wenn er eindeutig genug ist: hohe Bewertung, fast gleicher Albumname, gleiche Titelzahl.</summary>
    public static ReleaseHit? Pick(IReadOnlyList<ReleaseHit> hits, string album, int files) =>
        hits.Where(h => h.Score >= MinScore && h.Tracks == files && Match.Same(album, h.Title) >= 0.8)
            .OrderByDescending(h => h.Score)
            .FirstOrDefault();

    /// <summary>Sicher genug zum Schreiben: jede Datei hat einen Titel, und vorhandene Titel ähneln dem Album-Titel.</summary>
    public static bool Sure(IReadOnlyList<TrackInfo> files, IReadOnlyDictionary<TrackInfo, ReleaseTrack> match) =>
        files.All(f => match.TryGetValue(f, out var t) && (f.Title.Length == 0 || Match.Same(f.Title, t.Title) >= 0.6));

    /// <summary>Interpret und Titel aus den Tags, fehlt etwas, aus dem Dateinamen („01 - Interpret - Titel“, „Interpret - Titel“).</summary>
    public static (string Artist, string Title) Guess(TrackInfo f)
    {
        var name = LeadingNumber().Replace(Path.GetFileNameWithoutExtension(f.Path), "").Trim();
        var cut = name.IndexOf(" - ", StringComparison.Ordinal);
        var (fileArtist, fileTitle) = cut > 0 ? (name[..cut].Trim(), name[(cut + 3)..].Trim()) : ("", name);
        return (f.Artist.Length > 0 ? f.Artist : fileArtist, f.Title.Length > 0 ? f.Title : fileTitle);
    }

    [GeneratedRegex(@"^\d{1,3}\s*[-._)]?\s+")]
    private static partial Regex LeadingNumber();

    /// <summary>Album suchen: erst MusicBrainz, dann iTunes, dann Deezer; nur ein eindeutiger Treffer mit passender Zuordnung zählt.</summary>
    public static async Task<(Release Release, Dictionary<TrackInfo, ReleaseTrack> Match)?> FindAlbumAsync(HttpClient http, IReadOnlyList<TrackInfo> album, CancellationToken ct)
    {
        var artist = album[0].AlbumArtist.Length > 0 ? album[0].AlbumArtist : album[0].Artist;
        var name = album[0].Album;
        var sources = new Func<Task<List<ReleaseHit>>>[]
        {
            () => new MusicBrainz(http).SearchReleasesAsync(artist, name, album.Count, ct),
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
            // Ist eine Quelle ausgelastet oder weg, übernimmt die nächste; erst wenn auch Deezer scheitert, geht der Fehler hoch.
            catch (HttpRequestException) when (i < sources.Length - 1)
            {
            }
        }
        return null;
    }

    /// <summary>Einzelnen Titel suchen: gleicher Titel und Interpret, bei MusicBrainz das erste passende Album, sonst iTunes, sonst Deezer.</summary>
    public static async Task<(Release Release, ReleaseTrack Track)?> FindTrackAsync(HttpClient http, TrackInfo f, CancellationToken ct)
    {
        var (artist, title) = Guess(f);
        if (title.Length == 0 || artist.Length == 0) return null;
        bool Fits(string a, string t) => Match.Same(title, t) >= 0.85 && Match.Same(artist, a) >= 0.7;

        // MusicBrainz: Aufnahmen mit hoher Bewertung; ein Album des Interpreten selbst vor Samplern.
        try
        {
            var mbHits = (await new MusicBrainz(http).SearchRecordingsAsync(artist, title, ct).ConfigureAwait(false))
                .Where(h => h.Score >= MinScore)
                .OrderByDescending(h => Match.Same(artist, h.Artist))
                .ThenBy(h => h.Date.Length == 0)
                .ThenBy(h => h.Date, StringComparer.Ordinal)
                .ToList();
            if (mbHits.Count > 0)
            {
                var release = await new MusicBrainz(http).GetReleaseAsync(mbHits[0].Id, ct).ConfigureAwait(false);
                if (release.Tracks.FirstOrDefault(t => Fits(t.Artist, t.Title)) is { } track) return (release, track);
            }
        }
        catch (HttpRequestException)
        {
            // MusicBrainz ausgelastet oder nicht erreichbar: weiter mit iTunes und Deezer
        }

        var others = new Func<Task<List<OnlineTrack>>>[] { () => new ITunes(http).SearchTracksAsync(artist, title, ct), () => new Deezer(http).SearchTracksAsync(artist, title, ct) };
        for (var i = 0; i < others.Length; i++)
        {
            try
            {
                if ((await others[i]().ConfigureAwait(false)).FirstOrDefault(t => Fits(t.Artist, t.Title) && t.AlbumId.Length > 3) is not { } hit) continue;
                var release = await Lookup.GetReleaseAsync(http, hit.AlbumId, ct).ConfigureAwait(false);
                if (release.Tracks.FirstOrDefault(t => t.RecordingId == hit.Id) is { } track) return (release, track);
            }
            catch (HttpRequestException) when (i < others.Length - 1)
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

/// <summary>Alben und Cover aus allen Quellen.</summary>
public static class Lookup
{
    /// <summary>Quelle einer Kennung an ihrer Vorsilbe; MusicBrainz-Kennungen haben keine.</summary>
    public static string SourceOf(string id) =>
        id.StartsWith(Deezer.Prefix, StringComparison.Ordinal) ? "Deezer" : id.StartsWith(ITunes.Prefix, StringComparison.Ordinal) ? "iTunes" : "MusicBrainz";

    public static Task<Release> GetReleaseAsync(HttpClient http, string id, CancellationToken ct = default) => SourceOf(id) switch
    {
        "Deezer" => new Deezer(http).GetAlbumAsync(id, ct),
        "iTunes" => new ITunes(http).GetAlbumAsync(id, ct),
        _ => new MusicBrainz(http).GetReleaseAsync(id, ct),
    };

    /// <summary>Titelbild zum Album: bei Deezer und iTunes die mitgelieferte Adresse, sonst das Cover Art Archive. null, wenn es keins gibt.</summary>
    public static async Task<byte[]?> CoverAsync(HttpClient http, Release r, int size, CancellationToken ct = default) =>
        r.Cover.Length > 0
            ? await DownloadAsync(http, r.Cover, size, ct).ConfigureAwait(false)
            : await CoverArt.FrontAsync(http, r.Id, r.ReleaseGroupId, size, ct).ConfigureAwait(false);

    /// <summary>Deezer- oder iTunes-Bild in der gewünschten Größe; gibt es die nicht, das Bild in 1000 × 1000.</summary>
    public static async Task<byte[]?> DownloadAsync(HttpClient http, string coverXl, int size, CancellationToken ct = default)
    {
        foreach (var url in new[] { Deezer.CoverUrl(coverXl, size), coverXl }.Distinct())
        {
            using var resp = await http.GetAsync(url, ct).ConfigureAwait(false);
            if (resp.IsSuccessStatusCode) return await resp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
        }
        return null;
    }

    /// <summary>Cover für Dateien ohne MusicBrainz-Kennung: das Album (oder ohne Album den Titel) erst bei iTunes, dann bei Deezer suchen.</summary>
    public static async Task<byte[]?> FindCoverAsync(HttpClient http, TrackInfo f, int size, CancellationToken ct = default)
    {
        var artist = f.AlbumArtist.Length > 0 ? f.AlbumArtist : AutoTag.Guess(f).Artist;
        var g = AutoTag.Guess(f);
        var sources = new (Func<Task<List<ReleaseHit>>> Albums, Func<Task<List<OnlineTrack>>> Tracks)[]
        {
            (() => new ITunes(http).SearchAlbumsAsync(artist, f.Album, ct), () => new ITunes(http).SearchTracksAsync(g.Artist, g.Title, ct)),
            (() => new Deezer(http).SearchAlbumsAsync(artist, f.Album, ct), () => new Deezer(http).SearchTracksAsync(g.Artist, g.Title, ct)),
        };
        for (var i = 0; i < sources.Length; i++)
        {
            try
            {
                string? url = null;
                if (f.Album.Length > 0)
                    url = (await sources[i].Albums().ConfigureAwait(false)).Where(h => h.Score >= 80).OrderByDescending(h => h.Score).FirstOrDefault()?.Cover;
                else if (g.Title.Length > 0)
                    url = (await sources[i].Tracks().ConfigureAwait(false))
                        .FirstOrDefault(t => Match.Same(g.Title, t.Title) >= 0.85 && Match.Same(g.Artist, t.Artist) >= 0.7)?.Cover;
                if (!string.IsNullOrEmpty(url)) return await DownloadAsync(http, url, size, ct).ConfigureAwait(false);
            }
            catch (HttpRequestException) when (i < sources.Length - 1)
            {
            }
        }
        return null;
    }
}
