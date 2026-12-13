using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using GimboAudioman.Core.Util;

namespace GimboAudioman.Core.Media;

public enum FfmpegMode
{
    /// <summary>Neueste Fassung, die alle Audio-Encoder hat (eingebaut oder auf dem PC).</summary>
    Auto,
    /// <summary>Immer die eingebaute (oder ihr heruntergeladenes Update).</summary>
    Bundled,
    /// <summary>Ein selbst gewählter Ordner.</summary>
    Custom,
}

/// <summary>Ein gefundenes ffmpeg: Ordner, Versionstext („8.0.1-full_build-…“), eingebaut oder vom PC, alle Audio-Encoder da.</summary>
public sealed record FfmpegCandidate(string Folder, string Version, bool Bundled, bool Complete)
{
    public Version? Parsed => FfmpegSetup.ParseVersion(Version);
}

/// <summary>Ein ffmpeg-Paket vom GitHub-Spiegel von gyan.dev (voller Build mit DLLs), Prüfsumme aus der GitHub-API.</summary>
public sealed record FfmpegRelease(string Version, Uri ZipUrl, string Sha256)
{
    /// <summary>Version mit Variante, z. B. „8.0.1-full_build-shared“: Ordnername und Inhalt von version.txt.</summary>
    public string Build => Version + "-" + FfmpegSetup.Variant;
    public Version? Parsed => FfmpegSetup.ParseVersion(Version);
}

/// <summary>
/// Welches ffmpeg benutzt wird und wie das eingebaute aktualisiert wird (übernommen aus Gimbo Converter, auf Audio zugeschnitten).
/// </summary>
public static partial class FfmpegSetup
{
    public const string MirrorRepo = "GyanD/codexffmpeg";
    public const string Variant = "full_build-shared";
    public static readonly Uri LatestUrl = new($"https://api.github.com/repos/{MirrorRepo}/releases/latest");

    /// <summary>Ohne diese Encoder geht ein Zielformat nicht (Opus, AAC, MP3, FLAC, WAV).</summary>
    public static readonly string[] AudioEncoders = ["libopus", "aac", "libmp3lame", "flac", "pcm_s16le"];

    [GeneratedRegex(@"(?:^|version\s+)n?(?<a>\d+)\.(?<b>\d+)(?:\.(?<c>\d+))?")]
    private static partial Regex VersionRx();

    /// <summary>„8.0.1-full_build“, „ffmpeg version 7.1-essentials“ oder „n6.1“ → Version; ohne Zahl (z. B. Git-Build „2025-01-…“) null.</summary>
    public static Version? ParseVersion(string? text)
    {
        var m = VersionRx().Match((text ?? "").Trim());
        if (!m.Success) return null;
        return new Version(int.Parse(m.Groups["a"].Value), int.Parse(m.Groups["b"].Value), m.Groups["c"].Success ? int.Parse(m.Groups["c"].Value) : 0);
    }

    private static string Exe(string dir) => Path.Combine(dir, Ffmpeg.ExeName);

    /// <summary>Ordner, in denen auf diesem PC ein ffmpeg liegen kann: FFMPEG_DIR, übliche Orte, winget (Gyan), PATH.</summary>
    public static IEnumerable<string> PcFolders()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        IEnumerable<string?> Raw()
        {
            yield return Environment.GetEnvironmentVariable("FFMPEG_DIR");
            var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            yield return Path.Combine(pf, "ffmpeg", "bin");
            yield return @"C:\ffmpeg\bin";
            var winget = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet", "Packages");
            foreach (var pkg in Dirs(winget).Where(d => Path.GetFileName(d).StartsWith("Gyan.FFmpeg", StringComparison.OrdinalIgnoreCase)))
                foreach (var sub in Dirs(pkg))
                    yield return Path.Combine(sub, "bin");
            foreach (var p in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)) yield return p;
        }
        foreach (var d in Raw())
        {
            if (string.IsNullOrWhiteSpace(d)) continue;
            string full;
            try { full = Path.GetFullPath(d.Trim().Trim('"')); }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { continue; }
            if (seen.Add(full.TrimEnd('\\', '/')) && File.Exists(Exe(full))) yield return full;
        }
    }

    private static IEnumerable<string> Dirs(string dir)
    {
        try { return Directory.Exists(dir) ? Directory.GetDirectories(dir) : []; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return []; }
    }

    /// <summary>Startet ffmpeg im Ordner: Versionstext und ob alle Audio-Encoder da sind; null, wenn es nicht startet.</summary>
    public static async Task<FfmpegCandidate?> ProbeAsync(string folder, bool bundled, CancellationToken ct = default)
    {
        if (!File.Exists(Exe(folder))) return null;
        try
        {
            var v = await Ffmpeg.RunAsync(Exe(folder), ["-hide_banner", "-version"], ct).ConfigureAwait(false);
            var line = v.StdOut.Split('\n').FirstOrDefault()?.Trim() ?? "";
            if (!line.StartsWith("ffmpeg version ", StringComparison.OrdinalIgnoreCase)) return null;
            var version = line["ffmpeg version ".Length..].Split(' ')[0];
            var enc = await Ffmpeg.RunAsync(Exe(folder), ["-hide_banner", "-encoders"], ct).ConfigureAwait(false);
            var complete = AudioEncoders.All(e => Regex.IsMatch(enc.StdOut, $@"^\s*\S+\s+{Regex.Escape(e)}\s", RegexOptions.Multiline));
            return new FfmpegCandidate(folder, version, bundled, complete);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Welcher Ordner gilt: eigener Ordner (wenn er läuft), sonst eingebaut, bei Automatisch die neueste vollständige Fassung
    /// (bei gleicher Version die eingebaute). Fehlt alles Passende, irgendeine, die startet.
    /// </summary>
    public static FfmpegCandidate? Pick(IReadOnlyList<FfmpegCandidate> all, FfmpegMode mode, string? customFolder)
    {
        if (mode == FfmpegMode.Custom && all.FirstOrDefault(c => Same(c.Folder, customFolder)) is { } custom) return custom;
        if (mode == FfmpegMode.Bundled && all.FirstOrDefault(c => c.Bundled) is { } bundled) return bundled;
        return all.Where(c => c.Complete).OrderByDescending(c => c.Parsed ?? new Version(0, 0)).ThenByDescending(c => c.Bundled).FirstOrDefault()
               ?? all.FirstOrDefault(c => c.Bundled) ?? all.FirstOrDefault();
    }

    public static bool Same(string? a, string? b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;
        try { return string.Equals(Path.GetFullPath(a).TrimEnd('\\', '/'), Path.GetFullPath(b).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return false; }
    }

    // ---------------- Eingebautes ffmpeg aktualisieren ----------------

    public static HttpClient CreateClient(string version)
    {
        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"GimboAudioman/{version}");
        return http;
    }

    /// <summary>Neueste stabile Fassung des Spiegels; null = erreichbar, aber ohne passendes Paket. Nicht erreichbar: Ausnahme.</summary>
    public static async Task<FfmpegRelease?> CheckAsync(HttpClient http, CancellationToken ct = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(30));
        using var req = new HttpRequestMessage(HttpMethod.Get, LatestUrl);
        req.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var resp = await http.SendAsync(req, cts.Token).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();
        return ParseMirror(await resp.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false));
    }

    /// <summary>Genau „ffmpeg-&lt;tag&gt;-full_build-shared.zip“, nur über https und mit sha256-Digest; Entwürfe und Vorabversionen nicht.</summary>
    public static FfmpegRelease? ParseMirror(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            if (root.TryGetProperty("draft", out var dr) && dr.ValueKind == JsonValueKind.True) return null;
            if (root.TryGetProperty("prerelease", out var pr) && pr.ValueKind == JsonValueKind.True) return null;
            var tag = root.TryGetProperty("tag_name", out var t) && t.ValueKind == JsonValueKind.String ? (t.GetString() ?? "").Trim() : "";
            if (tag.Length is 0 or >= 40 || ParseVersion(tag) is null || tag.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_'))) return null;
            if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;
            var wanted = $"ffmpeg-{tag}-{Variant}.zip";
            foreach (var a in assets.EnumerateArray())
            {
                if (!(a.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "").Equals(wanted, StringComparison.OrdinalIgnoreCase)) continue;
                var url = a.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
                var digest = a.TryGetProperty("digest", out var d) ? d.GetString() : null;
                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) continue;
                if (digest is null || !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) || digest.Length != 71 || !digest[7..].All(char.IsAsciiHexDigit)) continue;
                return new FfmpegRelease(tag, uri, digest[7..].ToLowerInvariant());
            }
        }
        catch (JsonException)
        {
        }
        return null;
    }

    public static bool IsNewer(FfmpegRelease release, string? current) =>
        release.Parsed is { } r && (ParseVersion(current) is not { } c || r > c);

    /// <summary>
    /// Lädt das Paket, prüft die Prüfsumme, entpackt ffmpeg, ffprobe und die DLLs nach &lt;root&gt;/&lt;Build&gt; und prüft, dass es startet
    /// und alle Audio-Encoder hat. Erst dann ist der Ordner da; vorher bleibt alles, wie es war.
    /// </summary>
    public static async Task<string> InstallAsync(HttpClient http, FfmpegRelease release, string root, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        Directory.CreateDirectory(root);
        var stamp = Guid.NewGuid().ToString("N")[..6];
        var zipFile = Path.Combine(root, $"download-{stamp}.zip");
        var temp = Path.Combine(root, $"{release.Build}.tmp-{stamp}");
        try
        {
            using (var resp = await http.GetAsync(release.ZipUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
            {
                resp.EnsureSuccessStatusCode();
                var total = resp.Content.Headers.ContentLength ?? 0;
                await using var src = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                await using var dst = File.Create(zipFile);
                var buf = new byte[1 << 16];
                long done = 0;
                int n;
                while ((n = await src.ReadAsync(buf, ct).ConfigureAwait(false)) > 0)
                {
                    await dst.WriteAsync(buf.AsMemory(0, n), ct).ConfigureAwait(false);
                    done += n;
                    if (total > 0) progress?.Report(0.9 * done / total);
                }
            }
            string actual;
            await using (var fs = File.OpenRead(zipFile)) actual = Convert.ToHexString(await SHA256.HashDataAsync(fs, ct).ConfigureAwait(false)).ToLowerInvariant();
            if (actual != release.Sha256)
                throw new InvalidOperationException(L.T("Die heruntergeladene Datei ist beschädigt (Prüfsumme stimmt nicht). Es wurde nichts geändert.",
                                                        "The downloaded file is damaged (checksum mismatch). Nothing was changed."));
            Directory.CreateDirectory(temp);
            using (var zip = ZipFile.OpenRead(zipFile))
                foreach (var e in BinEntries(zip)) e.ExtractToFile(Path.Combine(temp, e.Name), overwrite: true);
            await File.WriteAllTextAsync(Path.Combine(temp, "version.txt"), release.Build, ct).ConfigureAwait(false);
            if (await ProbeAsync(temp, bundled: true, ct).ConfigureAwait(false) is not { Complete: true })
                throw new InvalidOperationException(L.T("Die neue Fassung startet nicht oder ihr fehlen Audio-Encoder. Es bleibt die bisherige.",
                                                        "The new version does not start or lacks audio encoders. The current one stays."));
            var target = Path.Combine(root, release.Build);
            if (Directory.Exists(target)) Directory.Delete(target, recursive: true);
            Directory.Move(temp, target);
            progress?.Report(1);
            return target;
        }
        finally
        {
            try { if (File.Exists(zipFile)) File.Delete(zipFile); } catch (IOException) { }
            try { if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true); } catch (IOException) { }
        }
    }

    /// <summary>Alle Dateien neben ffmpeg im bin-Ordner des Pakets (ffmpeg, ffprobe, DLLs), ohne ffplay.</summary>
    public static List<ZipArchiveEntry> BinEntries(ZipArchive zip)
    {
        static string DirOf(ZipArchiveEntry e) { var f = e.FullName.Replace('\\', '/'); return f[..(f.Length - e.Name.Length)]; }
        var ff = zip.Entries.FirstOrDefault(e => e.Name.Equals(Ffmpeg.ExeName, StringComparison.OrdinalIgnoreCase))
                 ?? throw new InvalidOperationException(L.T("ffmpeg fehlt im Paket.", "ffmpeg is missing in the package."));
        var dir = DirOf(ff);
        var invalid = Path.GetInvalidFileNameChars();
        return zip.Entries.Where(e => e.Name.Length > 0 && !e.Name.Any(c => invalid.Contains(c)) && DirOf(e) == dir
                                      && !Path.GetFileNameWithoutExtension(e.Name).Equals("ffplay", StringComparison.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>Löscht alte Update-Ordner und liegen gebliebene Downloads; die genannten Ordner bleiben.</summary>
    public static void Prune(string root, params string?[] keep)
    {
        foreach (var d in Dirs(root).Where(d => !keep.Any(k => Same(k, d))))
            try { Directory.Delete(d, recursive: true); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        try { foreach (var f in Directory.Exists(root) ? Directory.GetFiles(root, "download-*.zip") : []) File.Delete(f); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
