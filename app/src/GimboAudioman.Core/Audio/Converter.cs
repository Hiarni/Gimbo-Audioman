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
    HasVideo,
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

    /// <summary>Verlustbehaftet → verlustbehaftet kostet Qualität, → verlustfrei nur Platz: beides übersprungen, außer ConvertLossy ist an.</summary>
    public static ConvertPlan Plan(TrackInfo src, ConvertTarget target, AppSettings s, string? root, Func<string, bool>? exists = null)
    {
        exists ??= File.Exists;
        var dest = TargetPath(src.Path, target, s, root);
        if (src.Codec == Codec.Other) return new(src, dest, ConvertAction.Skip, SkipReason.Unknown);
        // aus dem Video bliebe nur der Ton: herausziehen ja, das Video dafür löschen nie
        if (src.HasVideo && s.OutputMode == OutputMode.Replace) return new(src, dest, ConvertAction.Skip, SkipReason.HasVideo);

        ConvertPlan plan;
        if (src.Codec == CodecOf(target))
            plan = string.Equals(Path.GetExtension(src.Path), Extension(target), StringComparison.OrdinalIgnoreCase)
                ? new(src, dest, ConvertAction.Skip, SkipReason.SameFormat)
                : new(src, dest, s.NormalizeOnConvert ? ConvertAction.Encode : ConvertAction.Remux);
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
        SkipReason.HasVideo => L.T("enthält ein Video, wird nicht ersetzt", "contains a video, is not replaced"),
        _ => "",
    };

    /// <summary>ffmpeg-Argumente: nur die erste Tonspur, keine Tags (die kopiert danach TagLib samt Cover in jedes Format).</summary>
    public static List<string> Args(ConvertPlan plan, ConvertTarget target, AppSettings s, string output)
    {
        var a = new List<string> { "-hide_banner", "-nostdin", "-y" };
        // FLAC und WavPack tragen Prüfsummen, ffmpeg vergleicht sie nur auf Wunsch (nicht bei MP3: alte Encoder schrieben falsche)
        if (plan.Source.Codec is Codec.Flac or Codec.WavPack) a.AddRange(["-err_detect", "crccheck"]);
        a.AddRange(["-i", plan.Source.Path, "-map", "0:a:0", "-map_metadata", "-1", "-vn"]);
        if (plan.Action == ConvertAction.Remux && !s.NormalizeOnConvert)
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
            if (s.NormalizeOnConvert)
            {
                // EBU R128 auf -16 LUFS (Streaming-Lautheit), Spitzen unter -1,5 dB; loudnorm rechnet intern mit 192 kHz, darum Rate zurücksetzen
                a.AddRange(["-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-ar", Rate(plan.Source.SampleRate, target).ToString()]);
            }
        }
        if (target == ConvertTarget.Aac) a.AddRange(["-movflags", "+faststart"]);
        a.Add(output);
        return a;
    }

    /// <summary>Rate der Quelle, halbiert, bis der Encoder sie kann (MP3 bis 48 kHz, AAC bis 96 kHz).</summary>
    private static int Rate(int source, ConvertTarget target)
    {
        if (target == ConvertTarget.Opus) return 48000;
        var rate = source > 0 ? source : 44100;
        var max = target switch { ConvertTarget.Mp3 => 48000, ConvertTarget.Aac => 96000, _ => int.MaxValue };
        while (rate > max) rate /= 2;
        return rate;
    }

    /// <summary>Wandelt um: erst in eine Zwischendatei neben dem Ziel, Tags und Cover dazu, dann umbenennen. Die Quelle bleibt.</summary>
    public static async Task<ConvertResult> RunAsync(ConvertPlan plan, ConvertTarget target, AppSettings s, CancellationToken ct = default)
    {
        // Quelle inzwischen weg: als Fehler dieser Datei melden, nicht den Lauf abbrechen
        if (!File.Exists(plan.Source.Path)) return new(false, 0, 0, L.T("Quelle nicht mehr da.", "Source no longer there."));
        var before = new FileInfo(plan.Source.Path).Length;
        // seit dem Planen entstanden: nicht erst nach dem Umwandeln merken
        if (File.Exists(plan.Target)) return new(false, before, 0, ReasonText(SkipReason.TargetExists));
        if (Ffmpeg.Find() is not { } exe) return new(false, before, 0, L.T("ffmpeg fehlt.", "ffmpeg is missing."));
        var dir = Path.GetDirectoryName(plan.Target)!;
        // eigene Zwischendatei je Lauf: zwei Quellen mit gleichem Ziel (Song.flac, Song.wav) schreiben nie in dieselbe Datei
        var temp = Path.Combine(dir, Path.GetFileNameWithoutExtension(plan.Target) + ".gimbo-" + Guid.NewGuid().ToString("N")[..8] + Extension(target));
        try
        {
            Directory.CreateDirectory(dir);
            var r = await Ffmpeg.RunAsync(exe, Args(plan, target, s, temp), ct).ConfigureAwait(false);
            if (r.ExitCode != 0 || !File.Exists(temp))
                return new(false, before, 0, LastLine(r.StdErr));
            var log = r.StdErr;
            // nur umgepackt: ob der Ton heil ist, zeigt erst das Dekodieren
            if (plan.Action == ConvertAction.Remux && !s.NormalizeOnConvert)
                log += (await Ffmpeg.RunAsync(exe, ["-hide_banner", "-nostdin", "-i", plan.Source.Path, "-map", "0:a:0", "-f", "null", "-"], ct).ConfigureAwait(false)).StdErr;
            var cut = Cut(plan.Source, temp, log);
            try
            {
                TagIo.CopyAll(plan.Source.Path, temp, s.CoverSize, gain: !s.NormalizeOnConvert);
            }
            // TagLib wirft bei kaputten Tags alles Mögliche; eine Datei darf nie den ganzen Lauf abbrechen
            catch (Exception ex)
            {
                // Ton ist fertig, nur die Tags fehlen: behalten, aber melden
                File.Move(temp, plan.Target);
                return new(true, before, new FileInfo(plan.Target).Length, L.T("Tags nicht übernommen: ", "Tags not copied: ") + ex.Message);
            }
            File.Move(temp, plan.Target);
            return new(true, before, new FileInfo(plan.Target).Length, cut);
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

    /// <summary>Beschädigte Quelle oder Lesefehler: ffmpeg endet trotzdem mit 0 und schreibt, was es bekam. Meldung statt null, dann wird die Quelle nie ersetzt.</summary>
    private static string? Cut(TrackInfo src, string output, string log)
    {
        // Dauer von MP3 und .aac ohne Kopfdaten ist nur geschätzt, bei Videos zählt das Bild mit: der Vergleich schlüge falsch an
        var known = src.Duration > TimeSpan.Zero && !src.HasVideo && !src.Path.EndsWith(".aac", StringComparison.OrdinalIgnoreCase)
                    && (src.Codec != Codec.Mp3 || TagIo.HasExactLength(src.Path));
        var got = TagIo.TryRead(output, out _).Duration;
        if (known && src.Duration - got > TimeSpan.FromSeconds(1))
            return L.T($"Quelle beschädigt: nur {Eta.Clock(got)} von {Eta.Clock(src.Duration)} umgewandelt", $"source damaged: only {Eta.Clock(got)} of {Eta.Clock(src.Duration)} converted");
        // Schaden mittendrin: die Zeitstempel behalten die Lücke, die Dauer stimmt also trotzdem
        return ReadErrors.Any(e => log.Contains(e, StringComparison.OrdinalIgnoreCase)) ? L.T("Lesefehler in der Quelle, Ton evtl. unvollständig", "read error in the source, sound may be incomplete") : null;
    }

    private static readonly string[] ReadErrors = ["Error during demuxing", "Invalid data found when processing input", "Error while decoding",
        "CRC mismatch", "CRC error", "filesize and duration do not match"];

    // ungefähre Durchschnitts-Bitrate von LAME je VBR-Stufe V0 … V9 (kbit/s)
    private static readonly int[] Mp3VbrKbps = [245, 225, 190, 175, 165, 130, 115, 100, 85, 65];

    /// <summary>Geschätzte Größe des Ziels in Byte (für die Vorschau); ohne bekannte Dauer die Quellgröße.</summary>
    public static long EstimateBytes(ConvertPlan plan, AppSettings s)
    {
        var src = plan.Source;
        if (plan.Action == ConvertAction.Skip) return 0;
        if (plan.Action == ConvertAction.Remux || src.Duration <= TimeSpan.Zero) return src.Size;
        var sec = src.Duration.TotalSeconds;
        double Kbps(int k) => k * 1000 / 8.0 * sec;
        // über 16 Bit schreibt Args 24-Bit-PCM
        var wav = (src.SampleRate > 0 ? src.SampleRate : 44100) * 2.0 * (src.BitsPerSample > 16 ? 3 : 2) * sec;
        return (long)(Path.GetExtension(plan.Target).ToLowerInvariant() switch
        {
            ".opus" => Kbps(s.OpusKbps),
            ".m4a" => Kbps(s.AacKbps),
            ".mp3" => Kbps(s.Mp3Kbps > 0 ? s.Mp3Kbps : Mp3VbrKbps[Math.Clamp(s.Mp3Vbr, 0, 9)]),
            ".flac" => src.Codec == Codec.Flac ? src.Size : wav * 0.6,
            _ => wav,
        });
    }

    private static string LastLine(string text) =>
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault() ?? "ffmpeg";
}
