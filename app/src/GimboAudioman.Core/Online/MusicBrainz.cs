using System.Net;
using System.Text.Json;
using GimboAudioman.Core.Audio;

namespace GimboAudioman.Core.Online;

public sealed record ReleaseHit(string Id, string Title, string Artist, string Date, string Country, int Tracks, string Format, int Score)
{
    public string Year => Date.Length >= 4 ? Date[..4] : Date;
    /// <summary>Bild-Adresse, wenn die Quelle sie gleich mitliefert (Deezer, iTunes).</summary>
    public string Cover { get; init; } = "";
    public string Source => Lookup.SourceOf(Id);
}

public sealed record ReleaseTrack(int Disc, int Number, string Title, string Artist, TimeSpan Length, string RecordingId);

public sealed record Release(string Id, string Title, string Artist, string ArtistId, string Date, string ReleaseGroupId, string Genre, List<ReleaseTrack> Tracks, int Discs)
{
    public uint Year => Date.Length >= 4 && uint.TryParse(Date[..4], out var y) ? y : 0;
    /// <summary>Bild-Adresse bei Deezer und iTunes; bei MusicBrainz leer (dann Cover Art Archive).</summary>
    public string Cover { get; init; } = "";
    public string Source => Lookup.SourceOf(Id);
    public bool FromMusicBrainz => Source == "MusicBrainz";
}

/// <summary>
/// MusicBrainz (frei, ohne Konto und Schlüssel). Regeln des Dienstes: höchstens eine Anfrage je Sekunde und ein eigener
/// User-Agent mit Kontakt (hier die Projektseite). https://musicbrainz.org/doc/MusicBrainz_API
/// </summary>
public sealed class MusicBrainz(HttpClient http)
{
    public const string Api = "https://musicbrainz.org/ws/2/";

    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static DateTime _last = DateTime.MinValue;

    public static HttpClient CreateClient(string version)
    {
        var h = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd($"GimboAudioman/{version} ( https://github.com/Hiarni/Gimbo-Audioman )");
        h.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        return h;
    }

    /// <summary>Nach anhaltendem 503 eine Weile gar nicht fragen: sonst wartet jedes Album erneut, bevor Deezer drankommt.</summary>
    private static DateTime _busyUntil;

    private async Task<JsonDocument> GetAsync(string query, CancellationToken ct)
    {
        if (DateTime.UtcNow < _busyUntil) throw new HttpRequestException("MusicBrainz ausgelastet (503)", null, HttpStatusCode.ServiceUnavailable);
        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            for (var attempt = 0; ; attempt++)
            {
                var wait = _last.AddMilliseconds(1100) - DateTime.UtcNow;
                if (wait > TimeSpan.Zero) await Task.Delay(wait, ct).ConfigureAwait(false);
                _last = DateTime.UtcNow;
                using var resp = await http.GetAsync(Api + query, ct).ConfigureAwait(false);
                // 503 = MusicBrainz gerade ausgelastet (die Grenze gilt für alle Programme zusammen): länger warten, noch einmal.
                if (resp.StatusCode == HttpStatusCode.ServiceUnavailable)
                {
                    if (attempt >= 3)
                    {
                        _busyUntil = DateTime.UtcNow.AddMinutes(2);
                        resp.EnsureSuccessStatusCode();
                    }
                    // Retry-After sagt oft nur 1 s, die Last bleibt aber: mindestens 2, 4, 8 s
                    var retry = TimeSpan.FromSeconds(Math.Max(resp.Headers.RetryAfter?.Delta?.TotalSeconds ?? 0, 2 << attempt));
                    await Task.Delay(retry > TimeSpan.FromSeconds(20) ? TimeSpan.FromSeconds(20) : retry, ct).ConfigureAwait(false);
                    continue;
                }
                resp.EnsureSuccessStatusCode();
                return await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false), cancellationToken: ct).ConfigureAwait(false);
            }
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>Lucene-Suche: Werte in Anführungszeichen, Sonderzeichen maskiert.</summary>
    public static string Quote(string s)
    {
        var sb = new System.Text.StringBuilder("\"");
        foreach (var c in s.Trim())
        {
            if ("\\\"".Contains(c)) sb.Append('\\');
            sb.Append(c);
        }
        return sb.Append('"').ToString();
    }

    public static string ReleaseQuery(string artist, string album, int tracks)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(album)) parts.Add("release:" + Quote(album));
        if (!string.IsNullOrWhiteSpace(artist)) parts.Add("artist:" + Quote(artist));
        // Die Titelzahl ist kein Muss (Bonus-Titel, fehlende Dateien), sie hebt nur passende Alben nach oben.
        return string.Join(" AND ", parts) + (tracks > 0 ? $" tracks:{tracks}^0.5" : "");
    }

    public async Task<List<ReleaseHit>> SearchReleasesAsync(string artist, string album, int tracks, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(artist) && string.IsNullOrWhiteSpace(album)) return [];
        using var doc = await GetAsync("release/?fmt=json&limit=25&query=" + Uri.EscapeDataString(ReleaseQuery(artist, album, tracks)), ct).ConfigureAwait(false);
        return ParseReleaseHits(doc.RootElement);
    }

    /// <summary>Für einzelne Titel: Aufnahmen nach Interpret und Titel; jede Aufnahme mit ihrem ersten Album.</summary>
    public async Task<List<ReleaseHit>> SearchRecordingsAsync(string artist, string title, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(title)) return [];
        var q = "recording:" + Quote(title) + (string.IsNullOrWhiteSpace(artist) ? "" : " AND artist:" + Quote(artist));
        using var doc = await GetAsync("recording/?fmt=json&limit=15&query=" + Uri.EscapeDataString(q), ct).ConfigureAwait(false);
        var list = new List<ReleaseHit>();
        if (!doc.RootElement.TryGetProperty("recordings", out var recs)) return list;
        foreach (var r in recs.EnumerateArray())
        {
            if (!r.TryGetProperty("releases", out var rels)) continue;
            foreach (var rel in rels.EnumerateArray().Take(3))
                list.Add(Hit(rel, Credit(r), Int(r, "score")));
        }
        return list.DistinctBy(h => h.Id).ToList();
    }

    public async Task<Release> GetReleaseAsync(string id, CancellationToken ct = default)
    {
        using var doc = await GetAsync($"release/{Uri.EscapeDataString(id)}?fmt=json&inc=recordings+artist-credits+release-groups+genres", ct).ConfigureAwait(false);
        return ParseRelease(doc.RootElement);
    }

    public static List<ReleaseHit> ParseReleaseHits(JsonElement root) =>
        root.TryGetProperty("releases", out var rels)
            ? rels.EnumerateArray().Select(r => Hit(r, Credit(r), Int(r, "score"))).ToList()
            : [];

    private static ReleaseHit Hit(JsonElement r, string fallbackArtist, int score)
    {
        var artist = Credit(r);
        var format = "";
        if (r.TryGetProperty("media", out var media))
            format = string.Join(" + ", media.EnumerateArray().Select(m => Str(m, "format")).Where(f => f.Length > 0).GroupBy(f => f)
                .Select(g => g.Count() > 1 ? $"{g.Count()}× {g.Key}" : g.Key));
        return new ReleaseHit(Str(r, "id"), Str(r, "title"), artist.Length > 0 ? artist : fallbackArtist, Str(r, "date"), Str(r, "country"),
            Int(r, "track-count"), format, score);
    }

    public static Release ParseRelease(JsonElement r)
    {
        var tracks = new List<ReleaseTrack>();
        var discs = 0;
        if (r.TryGetProperty("media", out var media))
        {
            foreach (var m in media.EnumerateArray())
            {
                discs++;
                var disc = Int(m, "position") is > 0 and var p ? p : discs;
                if (!m.TryGetProperty("tracks", out var ts)) continue;
                foreach (var t in ts.EnumerateArray())
                {
                    var rec = t.TryGetProperty("recording", out var re) ? re : default;
                    var title = Str(t, "title");
                    var artist = Credit(t);
                    tracks.Add(new ReleaseTrack(disc, Int(t, "position"), title.Length > 0 ? title : Str(rec, "title"),
                        artist.Length > 0 ? artist : Credit(rec), TimeSpan.FromMilliseconds(Int(t, "length")), Str(rec, "id")));
                }
            }
        }
        var rg = r.TryGetProperty("release-group", out var g) ? g : default;
        var genre = BestGenre(r) is { Length: > 0 } gr ? gr : BestGenre(rg);
        var artistId = r.TryGetProperty("artist-credit", out var ac) && ac.ValueKind == JsonValueKind.Array && ac.GetArrayLength() > 0
                       && ac[0].TryGetProperty("artist", out var a) ? Str(a, "id") : "";
        return new Release(Str(r, "id"), Str(r, "title"), Credit(r), artistId, Str(r, "date"), Str(rg, "id"), genre, tracks, Math.Max(1, discs));
    }

    private static string BestGenre(JsonElement e) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty("genres", out var gs) && gs.ValueKind == JsonValueKind.Array
            ? gs.EnumerateArray().OrderByDescending(x => Int(x, "count")).Select(x => Str(x, "name")).FirstOrDefault() is { } n
                ? System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(n) : ""
            : "";

    /// <summary>Künstlerangabe wie auf dem Cover: Namen mit ihren Verbindungen („A feat. B“).</summary>
    private static string Credit(JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty("artist-credit", out var ac) || ac.ValueKind != JsonValueKind.Array) return "";
        var sb = new System.Text.StringBuilder();
        foreach (var c in ac.EnumerateArray())
        {
            var name = Str(c, "name");
            if (name.Length == 0 && c.TryGetProperty("artist", out var a)) name = Str(a, "name");
            sb.Append(name).Append(Str(c, "joinphrase"));
        }
        return sb.ToString();
    }

    private static string Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static int Int(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) ? v.ValueKind switch
        {
            JsonValueKind.Number => v.TryGetInt32(out var i) ? i : 0,
            JsonValueKind.String => int.TryParse(v.GetString(), out var j) ? j : 0,
            _ => 0,
        } : 0;
}

/// <summary>Ordnet die gewählten Dateien den Titeln eines Albums zu.</summary>
public static class AlbumMatch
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
        var rest = files.Where(f => !result.ContainsKey(f)).OrderBy(f => f.Path, StringComparer.OrdinalIgnoreCase).ToList();
        if (rest.Count == 0) return result;
        if (result.Count == 0 && rest.Count == free.Count)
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

    private static string Norm(string s) => new(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    /// <summary>0 bis 1: Anteil gemeinsamer Zeichenpaare (Dice), robust gegen Nummern und Satzzeichen im Dateinamen.</summary>
    public static double Similar(string a, string b)
    {
        if (a.Length == 0 || b.Length == 0) return 0;
        if (a.Contains(b) || b.Contains(a)) return 1;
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
        // Kennungen nur von MusicBrainz; Deezer-Nummern gehören nicht in die MusicBrainz-Felder der Datei.
        ReleaseId = r.FromMusicBrainz ? r.Id : null,
        ReleaseGroupId = r.FromMusicBrainz ? r.ReleaseGroupId : null,
        RecordingId = r.FromMusicBrainz ? t.RecordingId : null,
        ArtistId = r.FromMusicBrainz ? r.ArtistId : null,
    };
}

/// <summary>Cover Art Archive (frei, ohne Konto): Titelbild eines Albums aus MusicBrainz.</summary>
public static class CoverArt
{
    /// <summary>Titelbild in der gewünschten Größe (250, 500 oder 1200; 0 = Original) oder null, wenn es keins gibt.</summary>
    public static async Task<byte[]?> FrontAsync(HttpClient http, string releaseId, string? releaseGroupId, int size, CancellationToken ct = default)
    {
        var suffix = size > 0 ? $"front-{size}" : "front";
        foreach (var url in new[] { $"https://coverartarchive.org/release/{releaseId}/{suffix}",
                     string.IsNullOrEmpty(releaseGroupId) ? null : $"https://coverartarchive.org/release-group/{releaseGroupId}/{suffix}" })
        {
            if (url is null || string.IsNullOrEmpty(releaseId) && url.Contains("/release/")) continue;
            using var resp = await http.GetAsync(url, ct).ConfigureAwait(false);
            if (resp.StatusCode == HttpStatusCode.NotFound) continue;
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
        }
        return null;
    }
}
