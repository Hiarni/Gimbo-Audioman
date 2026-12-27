using System.Net;
using System.Text.Json;
using GimboAudioman.Core.Audio;

namespace GimboAudioman.Core.Online;

public sealed record LyricsResult(string Plain, string Synced);

/// <summary>Liedtexte von LRCLIB (kostenlos, ohne Konto): einfacher Text und mit Zeitmarken (LRC).</summary>
public static class Lyrics
{
    private const string Api = "https://lrclib.net/api/";

    /// <summary>Erst genau (Interpret, Titel, Album, Länge), sonst Suche mit passender Länge (±3 s). Instrumental oder nichts gefunden: null.</summary>
    public static async Task<LyricsResult?> GetAsync(HttpClient http, TrackInfo f, CancellationToken ct)
    {
        var (artist, title) = AutoTag.Guess(f);
        if (artist.Length == 0 || title.Length == 0) return null;
        var sec = (int)Math.Round(f.Duration.TotalSeconds);
        static string E(string s) => Uri.EscapeDataString(s.Trim());

        var url = $"{Api}get?artist_name={E(artist)}&track_name={E(title)}"
                  + (f.Album.Trim().Length > 0 ? $"&album_name={E(f.Album)}" : "")
                  + (sec > 0 ? $"&duration={sec}" : "");
        using (var resp = await http.GetAsync(url, ct).ConfigureAwait(false))
        {
            if (resp.IsSuccessStatusCode)
            {
                using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                return From(doc.RootElement);
            }
            if (resp.StatusCode != HttpStatusCode.NotFound) resp.EnsureSuccessStatusCode();
        }

        using var hits = JsonDocument.Parse(await http.GetStringAsync($"{Api}search?track_name={E(title)}&artist_name={E(artist)}", ct).ConfigureAwait(false));
        foreach (var h in hits.RootElement.ValueKind == JsonValueKind.Array ? hits.RootElement.EnumerateArray() : default)
        {
            if (h.ValueKind != JsonValueKind.Object) continue;
            var d = h.TryGetProperty("duration", out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;
            // eine Instrumentalfassung gleicher Länge beendet die Suche nicht
            if ((sec == 0 || Math.Abs(d - sec) <= 3) && From(h) is { } r) return r;
        }
        return null;
    }

    private static LyricsResult? From(JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Object) return null;
        string S(string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
        if (e.TryGetProperty("instrumental", out var i) && i.ValueKind == JsonValueKind.True) return null;
        var r = new LyricsResult(S("plainLyrics"), S("syncedLyrics"));
        return r.Plain.Length == 0 && r.Synced.Length == 0 ? null : r;
    }
}
