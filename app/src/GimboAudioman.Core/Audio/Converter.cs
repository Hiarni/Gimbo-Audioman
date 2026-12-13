using GimboAudioman.Core.Media;
using GimboAudioman.Core.Settings;
using GimboAudioman.Core.Util;

namespace GimboAudioman.Core.Audio;

public enum ConvertTarget
{
    Opus,
    Aac,
    Mp3,
    Flac,
    Wav,
}

public enum ConvertAction
{
    Encode,
    /// <summary>Nur den Container wechseln (Ton unverändert kopiert), z. B. .aac → .m4a oder .ogg (Opus) → .opus.</summary>
    Remux,
    Skip,
}

public enum SkipReason
{
    None,
    SameFormat,
    LossyToLossy,
    LossyToLossless,
    Unknown,
    TargetExists,
}

public enum OutputMode
{
    /// <summary>Neben der Quelle in einem Unterordner je Format („Opus“, „MP3“ …).</summary>
    SubFolder,
    SameFolder,
    /// <summary>Eigener Ordner, darin dieselbe Ordnerstruktur wie unter dem geladenen Ordner.</summary>
    Folder,
    /// <summary>Neben der Quelle; nach dem Umwandeln wandert die Quelle in den Papierkorb (die App erledigt das).</summary>
    Replace,
}

public sealed record ConvertPlan(TrackInfo Source, string Target, ConvertAction Action, SkipReason Reason = SkipReason.None);

public sealed record ConvertResult(bool Ok, long SizeBefore, long SizeAfter, string? Error = null);

public static class Converter
{
    public static Codec CodecOf(ConvertTarget t) => t switch
    {
        ConvertTarget.Opus => Codec.Opus,
        ConvertTarget.Aac => Codec.Aac,
        ConvertTarget.Mp3 => Codec.Mp3,
        ConvertTarget.Flac => Codec.Flac,
        _ => Codec.Wav,
    };

    public static string Extension(ConvertTarget t) => t switch
    {
        ConvertTarget.Opus => ".opus",
        ConvertTarget.Aac => ".m4a",
        ConvertTarget.Mp3 => ".mp3",
        ConvertTarget.Flac => ".flac",
        _ => ".wav",
    };

    public static string Label(ConvertTarget t) => t switch
    {
        ConvertTarget.Aac => "AAC",
        ConvertTarget.Mp3 => "MP3",
        ConvertTarget.Flac => "FLAC",
        ConvertTarget.Wav => "WAV",
        _ => "Opus",
    };

    public static bool IsLossless(ConvertTarget t) => t is ConvertTarget.Flac or ConvertTarget.Wav;

    /// <summary>Zielpfad je Ausgabe-Art. <paramref name="root"/> = geladener Ordner (für die Struktur unter einem eigenen Ordner).</summary>
    public static string TargetPath(string source, ConvertTarget target, AppSettings s, string? root)
    {
        var name = Path.GetFileNameWithoutExtension(source) + Extension(target);
        var dir = Path.GetDirectoryName(source) ?? "";
        switch (s.OutputMode)
        {
            case OutputMode.SameFolder or OutputMode.Replace:
                return Path.Combine(dir, name);
            case OutputMode.Folder when !string.IsNullOrWhiteSpace(s.OutputFolder):
                var rel = root is not null && IsUnder(dir, root) ? Path.GetRelativePath(root, dir) : "";
                return Path.GetFullPath(Path.Combine(s.OutputFolder, rel == "." ? "" : rel, name));
            default:
                return Path.Combine(dir, Label(target), name);
        }
    }

    private static bool IsUnder(string dir, string root)
    {
        var r = Path.GetFullPath(root).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
        return (Path.GetFullPath(dir).TrimEnd('\\', '/') + Path.DirectorySeparatorChar).StartsWith(r, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Was mit einer Datei geschieht. Verlustbehaftet → verlustbehaftet verliert jedes Mal Qualität, verlustbehaftet → verlustfrei
    /// macht die Datei nur größer: beides übersprungen, außer „Auch verlustbehaftete Quellen umwandeln“ ist an (etwa für ein Gerät,
    /// das nur ein Format abspielt).
    /// </summary>
    public static ConvertPlan Plan(TrackInfo src, ConvertTarget target, AppSettings s, string? root, Func<string, bool>? exists = null)
    {
        exists ??= File.Exists;
        var dest = TargetPath(src.Path, target, s, root);
        if (src.Codec == Codec.Other) return new(src, dest, ConvertAction.Skip, SkipReason.Unknown);

        ConvertPlan plan;
        if (src.Codec == CodecOf(target))
            plan = string.Equals(Path.GetExtension(src.Path), Extension(target), StringComparison.OrdinalIgnoreCase)
                ? new(src, dest, ConvertAction.Skip, SkipReason.SameFormat)
                : new(src, dest, ConvertAction.Remux);
        else if (!src.Lossless && !s.ConvertLossy)
            plan = new(src, dest, ConvertAction.Skip, IsLossless(target) ? SkipReason.LossyToLossless : SkipReason.LossyToLossy);
        else
            plan = new(src, dest, ConvertAction.Encode);

        if (plan.Action != ConvertAction.Skip && (exists(dest) || string.Equals(Path.GetFullPath(dest), Path.GetFullPath(src.Path), StringComparison.OrdinalIgnoreCase)))
            return plan with { Action = ConvertAction.Skip, Reason = SkipReason.TargetExists };
        return plan;
    }

    public static string ReasonText(SkipReason r) => r switch
    {
        SkipReason.SameFormat => L.T("schon im Zielformat", "already in the target format"),
        SkipReason.LossyToLossy => L.T("schon verlustbehaftet (Schalter oben)", "already lossy (switch above)"),
        SkipReason.LossyToLossless => L.T("verlustbehaftet, wird nur größer (Schalter oben)", "lossy, only gets bigger (switch above)"),
        SkipReason.Unknown => L.T("Format unbekannt", "unknown format"),
        SkipReason.TargetExists => L.T("Ziel vorhanden", "target exists"),
        _ => "",
    };

    /// <summary>ffmpeg-Argumente: nur die erste Tonspur, keine Tags (die kopiert danach TagLib samt Cover in jedes Format).</summary>
    public static List<string> Args(ConvertPlan plan, ConvertTarget target, AppSettings s, string output)
    {
        var a = new List<string> { "-hide_banner", "-nostdin", "-y", "-i", plan.Source.Path, "-map", "0:a:0", "-map_metadata", "-1", "-vn" };
        if (plan.Action == ConvertAction.Remux)
        {
            a.AddRange(["-c:a", "copy"]);
            if (target == ConvertTarget.Aac) a.AddRange(["-bsf:a", "aac_adtstoasc"]);
        }
        else
        {
            a.AddRange(target switch
            {
                ConvertTarget.Opus => ["-c:a", "libopus", "-b:a", $"{s.OpusKbps}k", "-vbr", "on"],
                ConvertTarget.Aac => ["-c:a", "aac", "-b:a", $"{s.AacKbps}k"],
                ConvertTarget.Mp3 => s.Mp3Kbps > 0 ? ["-c:a", "libmp3lame", "-b:a", $"{s.Mp3Kbps}k"] : ["-c:a", "libmp3lame", "-q:a", s.Mp3Vbr.ToString()],
                ConvertTarget.Flac => ["-c:a", "flac", "-compression_level", "8"],
                _ => ["-c:a", plan.Source.BitsPerSample > 16 ? "pcm_s24le" : "pcm_s16le"],
            });
        }
        if (target == ConvertTarget.Aac) a.AddRange(["-movflags", "+faststart"]);
        a.Add(output);
        return a;
    }

    /// <summary>Wandelt um: erst in eine Zwischendatei neben dem Ziel, Tags und Cover dazu, dann umbenennen. Die Quelle bleibt.</summary>
    public static async Task<ConvertResult> RunAsync(ConvertPlan plan, ConvertTarget target, AppSettings s, CancellationToken ct = default)
    {
        var before = new FileInfo(plan.Source.Path).Length;
        if (Ffmpeg.Find() is not { } exe) return new(false, before, 0, L.T("ffmpeg fehlt.", "ffmpeg is missing."));
        var dir = Path.GetDirectoryName(plan.Target)!;
        var temp = Path.Combine(dir, Path.GetFileNameWithoutExtension(plan.Target) + ".gimbo-tmp" + Extension(target));
        try
        {
            Directory.CreateDirectory(dir);
            var r = await Ffmpeg.RunAsync(exe, Args(plan, target, s, temp), ct).ConfigureAwait(false);
            if (r.ExitCode != 0 || !File.Exists(temp))
                return new(false, before, 0, LastLine(r.StdErr));
            try
            {
                TagIo.CopyAll(plan.Source.Path, temp, s.CoverSize);
            }
            catch (Exception ex) when (ex is TagLib.CorruptFileException or TagLib.UnsupportedFormatException or IOException)
            {
                // Ton ist fertig, nur die Tags fehlen: trotzdem behalten, aber melden.
                File.Move(temp, plan.Target);
                return new(true, before, new FileInfo(plan.Target).Length, L.T("Tags nicht übernommen: ", "Tags not copied: ") + ex.Message);
            }
            File.Move(temp, plan.Target);
            return new(true, before, new FileInfo(plan.Target).Length);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            return new(false, before, 0, ex.Message);
        }
        finally
        {
            try { if (File.Exists(temp)) File.Delete(temp); } catch { }
        }
    }

    private static string LastLine(string text) =>
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault() ?? "ffmpeg";
}
