using System.Net.Http;
using System.Text.Json;

namespace GimboAudioman.Core.Online;

/// <summary>Ein Titel aus der Suche von Deezer oder iTunes; Kennungen mit Vorsilbe („dz:“, „it:“).</summary>
public sealed record OnlineTrack(string Id, string Title, string Artist, string AlbumId, string Album, string Cover);

/// <summary>
/// Deezer als zweite Quelle (frei, ohne Konto und Schlüssel): kennt viele Singles, Sampler und neuere Titel, die MusicBrainz
/// noch fehlen. Grenze des Dienstes: 50 Anfragen in 5 Sekunden. https://developers.deezer.com/api
/// Kennungen bekommen „dz:“ davor, damit sie nie als MusicBrainz-Kennung in die Datei geraten.
/// </summary>
public sealed class Deezer(HttpClient http)
{
    public const string Api = "https://api.deezer.com/";
    public const string Prefix = "dz:";

    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static DateTime _last = DateTime.MinValue;

    private async Task<JsonDocument> GetAsync(string query, CancellationToken ct)
    {
        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            for (var attempt = 0; ; attempt++)
            {
                var wait = _last.AddMilliseconds(150) - DateTime.UtcNow;
                if (wait > TimeSpan.Zero) await Task.Delay(wait, ct).ConfigureAwait(false);
                _last = DateTime.UtcNow;
                using var resp = await http.GetAsync(Api + query, ct).ConfigureAwait(false);
                resp.EnsureSuccessStatusCode();
                var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false), cancellationToken: ct).ConfigureAwait(false);
                // Fehler kommen mit Status 200 als {"error":{…}}; Code 4 = zu viele Anfragen: kurz warten, noch einmal.
                if (!doc.RootElement.TryGetProperty("error", out var err)) return doc;
                doc.Dispose();
                if (Int(err, "code") == 4 && attempt < 2)
                {
                    await Task.Delay(2000, ct).ConfigureAwait(false);
                    continue;
                }
                throw new HttpRequestException("Deezer: " + Str(err, "message"));
            }
        }
        finally
        {
            Gate.Release();
        }
    }

    private static string Q(string field, string value) => string.IsNullOrWhiteSpace(value) ? "" : $"{field}:\"{value.Replace("\"", "")}\" ";

    /// <summary>
    /// Erst mit Feldern (artist:"…" track:"…"), ohne Treffer die freie Suche „Interpret Titel“: Deezers Feldsuche liefert zeitweise
    /// gar nichts (Dezember 2026: artist:"…" immer 0). Was passt, entscheidet danach die eigene Ähnlichkeitsprüfung.
    /// </summary>
    private async Task<JsonDocument> SearchAsync(string path, string strict, string loose, CancellationToken ct)
    {
        var doc = await GetAsync($"{path}?limit=25&q=" + Uri.EscapeDataString(strict.Trim()), ct).ConfigureAwait(false);
        if (doc.RootElement.TryGetProperty("data", out var d) && d.GetArrayLength() > 0 || string.IsNullOrWhiteSpace(loose)) return doc;
        doc.Dispose();
        return await GetAsync($"{path}?limit=25&q=" + Uri.EscapeDataString(loose.Trim()), ct).ConfigureAwait(false);
    }

    public async Task<List<OnlineTrack>> SearchTracksAsync(string artist, string title, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(title)) return [];
        using var doc = await SearchAsync("search", Q("artist", artist) + Q("track", title), $"{artist} {title}", ct).ConfigureAwait(false);
        return ParseTracks(doc.RootElement);
    }

    public static List<OnlineTrack> ParseTracks(JsonElement root) =>
        root.TryGetProperty("data", out var data)
            ? data.EnumerateArray().Select(t =>
            {
                var album = Obj(t, "album");
                return new OnlineTrack(Prefix + Long(t, "id"), Str(t, "title"), Str(Obj(t, "artist"), "name"), Prefix + Long(album, "id"), Str(album, "title"), Str(album, "cover_xl"));
            }).ToList()
            : [];

    /// <summary>Alben; die Bewertung (0 bis 100) ist die Ähnlichkeit zu Album und Interpret der Suche, wie die Bewertung von MusicBrainz.</summary>
    public async Task<List<ReleaseHit>> SearchAlbumsAsync(string artist, string album, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(album)) return [];
        using var doc = await SearchAsync("search/album", Q("artist", artist) + Q("album", album), $"{artist} {album}", ct).ConfigureAwait(false);
        return ParseAlbumHits(doc.RootElement, artist, album).OrderByDescending(h => h.Score).ToList();
    }

    public static List<ReleaseHit> ParseAlbumHits(JsonElement root, string artist, string album) =>
        root.TryGetProperty("data", out var data)
            ? data.EnumerateArray().Select(a =>
            {
                var hitArtist = Str(Obj(a, "artist"), "name");
                var score = (int)Math.Round(100 * Math.Min(Match.Same(album, Str(a, "title")), artist.Length > 0 ? Match.Same(artist, hitArtist) : 1));
                return new ReleaseHit(Prefix + Long(a, "id"), Str(a, "title"), hitArtist, "", "", Int(a, "nb_tracks"), "Deezer", score)
                    { Cover = Str(a, "cover_xl") };
            }).ToList()
            : [];

    /// <summary>Album mit allen Titeln (Nummer und CD aus /album/{id}/tracks).</summary>
    public async Task<Release> GetAlbumAsync(string id, CancellationToken ct = default)
    {
        var raw = id.StartsWith(Prefix, StringComparison.Ordinal) ? id[Prefix.Length..] : id;
        using var album = await GetAsync("album/" + Uri.EscapeDataString(raw), ct).ConfigureAwait(false);
        using var tracks = await GetAsync($"album/{Uri.EscapeDataString(raw)}/tracks?limit=300", ct).ConfigureAwait(false);
        return ParseAlbum(album.RootElement, tracks.RootElement);
    }

    public static Release ParseAlbum(JsonElement a, JsonElement tracks)
    {
        var list = new List<ReleaseTrack>();
        if (tracks.TryGetProperty("data", out var data))
        {
            var i = 0;
            foreach (var t in data.EnumerateArray())
            {
                i++;
                var disc = Int(t, "disk_number") is > 0 and var d ? d : 1;
                var nr = Int(t, "track_position") is > 0 and var p ? p : i;
                list.Add(new ReleaseTrack(disc, nr, Str(t, "title"), Str(Obj(t, "artist"), "name"), TimeSpan.FromSeconds(Int(t, "duration")), Prefix + Long(t, "id")));
            }
        }
        var genre = Obj(a, "genres") is { ValueKind: JsonValueKind.Object } g && g.TryGetProperty("data", out var gd) && gd.GetArrayLength() > 0 ? Str(gd[0], "name") : "";
        return new Release(Prefix + Long(a, "id"), Str(a, "title"), Str(Obj(a, "artist"), "name"), "", Str(a, "release_date"), "", genre,
            list, Math.Max(1, list.Select(t => t.Disc).DefaultIfEmpty(1).Max())) { Cover = Str(a, "cover_xl") };
    }

    /// <summary>Deezer-Bilder gibt es in jeder Größe: „1000x1000“ in der Adresse ersetzen (0 = so lassen).</summary>
    public static string CoverUrl(string coverXl, int size) =>
        size > 0 && coverXl.Contains("/1000x1000") ? coverXl.Replace("/1000x1000", $"/{size}x{size}") : coverXl;

    private static JsonElement Obj(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Object ? v : default;

    private static string Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static long Long(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var l) ? l : 0;

    private static int Int(JsonElement e, string name) => (int)Math.Clamp(Long(e, name), int.MinValue, int.MaxValue);
}
