using System.Diagnostics;
using System.IO.Compression;
using GimboAudioman.Core.Util;

namespace GimboAudioman.Core.Media;

public sealed record ProcessResult(int ExitCode, string StdOut, string StdErr);

/// <summary>Findet ffmpeg (eingebettet, FFMPEG_DIR oder PATH) und startet es ohne Fenster.</summary>
public static class Ffmpeg
{
    /// <summary>Ordner mit ffmpeg.exe; vom Programm nach dem Entpacken des eingebetteten Pakets gesetzt.</summary>
    public static string? Folder { get; set; }

    public static string ExeName => OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg";

    /// <summary>Pfad zu ffmpeg oder null: eingebettet, dann Umgebungsvariable FFMPEG_DIR, dann PATH.</summary>
    public static string? Find()
    {
        foreach (var dir in new[] { Folder, Environment.GetEnvironmentVariable("FFMPEG_DIR") }
                     .Concat((Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)))
        {
            if (string.IsNullOrWhiteSpace(dir)) continue;
            try
            {
                var exe = Path.Combine(dir.Trim('"'), ExeName);
                if (File.Exists(exe)) return exe;
            }
            catch (ArgumentException)
            {
            }
        }
        return null;
    }

    public static async Task<ProcessResult> RunAsync(string exe, IEnumerable<string> args, CancellationToken ct = default)
    {
        var psi = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var proc = Process.Start(psi) ?? throw new InvalidOperationException("ffmpeg");
        var outTask = proc.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var errTask = proc.StandardError.ReadToEndAsync(CancellationToken.None);
        try
        {
            await proc.WaitForExitAsync(ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            try { proc.Kill(entireProcessTree: true); } catch { }
            // erst warten, bis ffmpeg wirklich weg ist, sonst ist die Zwischendatei noch offen und bleibt liegen
            try { await proc.WaitForExitAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false); } catch { }
            throw;
        }
        return new ProcessResult(proc.ExitCode, await outTask.ConfigureAwait(false), await errTask.ConfigureAwait(false));
    }

    /// <summary>Erste Zeile von „ffmpeg -version“ ohne Copyright, z. B. „ffmpeg version 8.0.1-full_build“.</summary>
    public static async Task<string?> VersionAsync(CancellationToken ct = default)
    {
        if (Find() is not { } exe) return null;
        try
        {
            var r = await RunAsync(exe, ["-hide_banner", "-version"], ct).ConfigureAwait(false);
            var line = r.StdOut.Split('\n').FirstOrDefault()?.Trim() ?? "";
            var cut = line.IndexOf(" Copyright", StringComparison.Ordinal);
            return cut > 0 ? line[..cut] : line;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}

public static class BundledFfmpeg
{
    public const string ResourceName = "ffmpeg-bundle.zip";

    /// <summary>
    /// Entpackt das eingebettete Paket (ffmpeg, DLLs des shared-Builds, version.txt) flach in einen Ordner je version.txt.
    /// Fehlt eine Datei oder hat sie eine andere Größe, wird neu entpackt; andere Versionsordner fallen danach weg.
    /// (Übernommen aus Gimbo Converter.)
    /// </summary>
    public static string? EnsureExtracted(Func<Stream?> openBundle, string root)
    {
        using var stream = openBundle();
        if (stream is null) return null;
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        var versionEntry = zip.GetEntry("version.txt");
        var version = versionEntry is null ? "unbekannt" : new StreamReader(versionEntry.Open()).ReadToEnd().Trim();
        var safe = string.Concat(version.Select(c => Path.GetInvalidFileNameChars().Contains(c) || c == ' ' ? '_' : c));
        if (safe.Length == 0) safe = "ffmpeg";
        var target = Path.Combine(root, safe);

        var files = zip.Entries.Where(e => e.Name.Length > 0).ToList();
        if (files.All(e => File.Exists(Path.Combine(target, e.Name)) && new FileInfo(Path.Combine(target, e.Name)).Length == e.Length))
            return target;

        Directory.CreateDirectory(root);
        var temp = Path.Combine(root, safe + ".tmp-" + Guid.NewGuid().ToString("N")[..6]);
        Directory.CreateDirectory(temp);
        try
        {
            foreach (var e in files) e.ExtractToFile(Path.Combine(temp, e.Name), overwrite: true);
            if (Directory.Exists(target)) Directory.Delete(target, recursive: true);
            Directory.Move(temp, target);
        }
        catch
        {
            try { Directory.Delete(temp, recursive: true); } catch { }
            if (files.All(e => File.Exists(Path.Combine(target, e.Name)))) return target;
            throw;
        }

        foreach (var dir in Directory.GetDirectories(root))
        {
            if (string.Equals(dir, target, StringComparison.OrdinalIgnoreCase)) continue;
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
        return target;
    }
}
