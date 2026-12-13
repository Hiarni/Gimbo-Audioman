using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GimboAudioman.Core.Online;

/// <summary>
/// Apples iTunes-Suche als weitere Quelle (frei, ohne Konto und Schlüssel): Daten der Plattenfirmen, sauber mit Nummer, CD,
/// Genre, Jahr und Cover bis 3000 px. Grenze des Dienstes: etwa 20 Anfragen je Minute. https://performance-partners.apple.com/search-api
/// Kennungen bekommen „it:“ davor, damit sie nie als MusicBrainz-Kennung in die Datei geraten.
/// </summary>
public sealed partial class ITunes(HttpClient http)
{
    public const string Api = "https://itunes.apple.com/";
    public const string Prefix = "it:";

    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static DateTime _last = DateTime.MinValue;

    /// <summary>Ladenland nach der Windows-Region (Titel und Alben unterscheiden sich je Land).</summary>
    private static string Country
    {
        get
        {
            try { return RegionInfo.CurrentRegion.TwoLetterISORegionName is { Length: 2 } c ? c : "US"; }
            catch (ArgumentException) { return "US"; }
        }
    }

    private async Task<JsonDocument> GetAsync(string query, CancellationToken ct)
    {
        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var wait = _last.AddMilliseconds(3000) - DateTime.UtcNow;
            if (wait > TimeSpan.Zero) await Task.Delay(wait, ct).ConfigureAwait(false);
            _last = DateTime.UtcNow;
            // 403/429 = Grenze erreicht: als HttpRequestException hoch, dann übernimmt die nächste Quelle
            using var resp = await http.GetAsync($"{Api}{query}&country={Country}", ct).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();
            return await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false), cancellationToken: ct).ConfigureAwait(false);
        }
        finally
        {
            Gate.Release();
        }
    }

    public async Task<List<ReleaseHit>> SearchAlbumsAsync(string artist, string album, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(album)) return [];
        using var doc = await GetAsync("search?entity=album&limit=25&term=" + Uri.EscapeDataString($"{artist} {album}".Trim()), ct).ConfigureAwait(false);
        return ParseAlbumHits(doc.RootElement, artist, album).OrderByDescending(h => h.Score).ToList();
    }

    public static List<ReleaseHit> ParseAlbumHits(JsonElement root, string artist, string album) =>
        Results(root).Where(a => Str(a, "wrapperType") == "collection").Select(a =>
        {
            var title = CleanTitle(Str(a, "collectionName"));
            var hitArtist = Str(a, "artistName");
            var score = (int)Math.Round(100 * Math.Min(Match.Same(album, title), artist.Length > 0 ? Match.Same(artist, hitArtist) : 1));
            return new ReleaseHit(Prefix + Long(a, "collectionId"), title, hitArtist, Str(a, "releaseDate"), "", Int(a, "trackCount"), "iTunes", score)
                { Cover = Cover(a) };
        }).ToList();

    public async Task<List<OnlineTrack>> SearchTracksAsync(string artist, string title, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(title)) return [];
        using var doc = await GetAsync("search?entity=song&limit=25&term=" + Uri.EscapeDataString($"{artist} {title}".Trim()), ct).ConfigureAwait(false);
        return ParseTracks(doc.RootElement);
    }

    public static List<OnlineTrack> ParseTracks(JsonElement root) =>
        Results(root).Where(t => Str(t, "wrapperType") == "track")
            .Select(t => new OnlineTrack(Prefix + Long(t, "trackId"), Str(t, "trackName"), Str(t, "artistName"), Prefix + Long(t, "collectionId"), CleanTitle(Str(t, "collectionName")), Cover(t)))
            .ToList();

    /// <summary>Album mit allen Titeln (lookup mit entity=song: erst das Album, dann die Titel).</summary>
    public async Task<Release> GetAlbumAsync(string id, CancellationToken ct = default)
    {
        var raw = id.StartsWith(Prefix, StringComparison.Ordinal) ? id[Prefix.Length..] : id;
        using var doc = await GetAsync("lookup?entity=song&limit=300&id=" + Uri.EscapeDataString(raw), ct).ConfigureAwait(false);
        return ParseAlbum(doc.RootElement);
    }

    public static Release ParseAlbum(JsonElement root)
    {
        var items = Results(root).ToList();
        var a = items.FirstOrDefault(i => Str(i, "wrapperType") == "collection");
        var list = items.Where(t => Str(t, "wrapperType") == "track")
            .Select((t, i) => new ReleaseTrack(Math.Max(1, Int(t, "discNumber")), Int(t, "trackNumber") is > 0 and var n ? n : i + 1, Str(t, "trackName"),
                Str(t, "artistName"), TimeSpan.FromMilliseconds(Long(t, "trackTimeMillis")), Prefix + Long(t, "trackId")))
            .OrderBy(t => t.Disc).ThenBy(t => t.Number).ToList();
        return new Release(Prefix + Long(a, "collectionId"), CleanTitle(Str(a, "collectionName")), Str(a, "artistName"), "", Str(a, "releaseDate"), "",
            Str(a, "primaryGenreName"), list, Math.Max(1, list.Select(t => t.Disc).DefaultIfEmpty(1).Max())) { Cover = Cover(a) };
    }

    /// <summary>„… - Single“ und „… - EP“ hängt Apple an; in den Tags steht nur der Name.</summary>
    public static string CleanTitle(string s) => SingleSuffix().Replace(s, "");

    [GeneratedRegex(@"\s+-\s+(Single|EP)$")]
    private static partial Regex SingleSuffix();

    /// <summary>Die Bildadresse gibt es in jeder Größe; „1000x1000“ wie bei Deezer, damit Lookup.DownloadAsync sie anpassen kann.</summary>
    private static string Cover(JsonElement e) => Str(e, "artworkUrl100").Replace("/100x100bb", "/1000x1000bb");

    private static IEnumerable<JsonElement> Results(JsonElement root) =>
        root.TryGetProperty("results", out var r) && r.ValueKind == JsonValueKind.Array ? r.EnumerateArray() : [];

    private static string Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static long Long(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var l) ? l : 0;

    private static int Int(JsonElement e, string name) => (int)Math.Clamp(Long(e, name), int.MinValue, int.MaxValue);
}
