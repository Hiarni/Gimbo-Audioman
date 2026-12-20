using System.Globalization;
using System.Text.RegularExpressions;
using GimboAudioman.Core.Media;
using GimboAudioman.Core.Util;
using TagLib;

namespace GimboAudioman.Core.Audio;

/// <summary>Messergebnis; <see cref="Silent"/> bei einem stillen Titel: ffmpeg meldet dann −70 LUFS (die Messgrenze) und Spitze „-inf“.
/// Anzugleichen gibt es dort nichts, ReplayGain hätte sonst +52 dB.</summary>
public sealed record LoudnessResult(double Lufs, double PeakDb)
{
    public bool Silent => Lufs <= -70 || double.IsNegativeInfinity(PeakDb);
}

/// <summary>Lautheit nach EBU R128 (ffmpeg-Filter ebur128) und ReplayGain 2.0 in die Tags.</summary>
public static partial class Loudness
{
    /// <summary>Bezugslautheit von ReplayGain 2.0 in LUFS.</summary>
    public const double Reference = -18;

    public static double Gain(double lufs) => Reference - lufs;

    /// <summary>Formate, in die <see cref="WriteReplayGain"/> schreiben kann (vor dem Messen filtern, das dauert).</summary>
    public static bool CanWrite(Codec c) => c is Codec.Flac or Codec.Opus or Codec.Vorbis or Codec.Mp3 or Codec.Aac or Codec.Alac;

    /// <summary>Integrierte Lautheit und True Peak; null, wenn ffmpeg scheitert oder nichts Lesbares ausgibt.</summary>
    public static async Task<LoudnessResult?> MeasureAsync(string ffmpegExe, string path, CancellationToken ct)
    {
        try
        {
            var r = await Ffmpeg.RunAsync(ffmpegExe, ["-hide_banner", "-nostdin", "-nostats", "-i", path, "-vn", "-af", "ebur128=peak=true", "-f", "null", "-"], ct).ConfigureAwait(false);
            if (r.ExitCode != 0) return null;
            // die Zusammenfassung steht am Ende; „I:“ steht auch in jeder Zwischenzeile, darum der letzte Treffer
            var i = IntegratedLine().Matches(r.StdErr).LastOrDefault();
            var p = PeakLine().Matches(r.StdErr).LastOrDefault();
            if (i is null || p is null) return null;
            static bool Num(string s, out double v)
            {
                if (s == "-inf") { v = double.NegativeInfinity; return true; }
                return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
            }
            return Num(i.Groups[1].Value, out var lufs) && Num(p.Groups[1].Value, out var peak) ? new LoudnessResult(lufs, peak) : null;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Schreibt REPLAYGAIN_TRACK_GAIN („-6.52 dB“) und REPLAYGAIN_TRACK_PEAK („0.988123“, linear): Xiph-Kommentar bei FLAC/Ogg (Opus: R128_TRACK_GAIN),
    /// ID3v2-TXXX bei MP3, Freiform-Feld bei MP4. Andere Formate: <see cref="NotSupportedException"/>.
    /// </summary>
    public static void WriteReplayGain(string path, double gainDb, double peakLinear)
    {
        var inv = CultureInfo.InvariantCulture;
        string gain = gainDb.ToString("0.00", inv) + " dB", peak = peakLinear.ToString("0.000000", inv);
        TagIo.Modify(path, f =>
        {
            switch (f)
            {
                case TagLib.Ogg.File when f.Properties?.Description?.Contains("Opus", StringComparison.OrdinalIgnoreCase) == true:
                    // Opus (RFC 7845): R128_TRACK_GAIN in 1/256 dB, bezogen auf −23 statt −18 LUFS; REPLAYGAIN_* soll dort nicht stehen
                    var o = (TagLib.Ogg.XiphComment)f.GetTag(TagTypes.Xiph, true);
                    o.SetField("R128_TRACK_GAIN", ((int)Math.Clamp(Math.Round((gainDb - 5) * 256), short.MinValue, short.MaxValue)).ToString(inv));
                    o.RemoveField("REPLAYGAIN_TRACK_GAIN");
                    o.RemoveField("REPLAYGAIN_TRACK_PEAK");
                    break;
                case TagLib.Flac.File or TagLib.Ogg.File:
                    var x = (TagLib.Ogg.XiphComment)f.GetTag(TagTypes.Xiph, true);
                    x.SetField("REPLAYGAIN_TRACK_GAIN", gain);
                    x.SetField("REPLAYGAIN_TRACK_PEAK", peak);
                    break;
                case TagLib.Mpeg.AudioFile:
                    var id3 = (TagLib.Id3v2.Tag)f.GetTag(TagTypes.Id3v2, true);
                    // ohne Groß/klein: foobar2000 schreibt die Namen klein, sonst stünden sie doppelt drin
                    TagLib.Id3v2.UserTextInformationFrame.Get(id3, "REPLAYGAIN_TRACK_GAIN", TagLib.Id3v2.Tag.DefaultEncoding, true, false).Text = [gain];
                    TagLib.Id3v2.UserTextInformationFrame.Get(id3, "REPLAYGAIN_TRACK_PEAK", TagLib.Id3v2.Tag.DefaultEncoding, true, false).Text = [peak];
                    break;
                case TagLib.Mpeg4.File:
                    var mp4 = (TagLib.Mpeg4.AppleTag)f.GetTag(TagTypes.Apple, true);
                    mp4.SetDashBox("com.apple.iTunes", "replaygain_track_gain", gain);
                    mp4.SetDashBox("com.apple.iTunes", "replaygain_track_peak", peak);
                    break;
                default:
                    throw new NotSupportedException(L.T("ReplayGain geht nur bei FLAC, Ogg, Opus, MP3 und M4A.", "ReplayGain only works with FLAC, Ogg, Opus, MP3 and M4A."));
            }
        });
    }

    [GeneratedRegex(@"I:\s+(-?[\d.]+|-inf) LUFS")]
    private static partial Regex IntegratedLine();

    [GeneratedRegex(@"Peak:\s+(-?[\d.]+|-inf) dBFS")]
    private static partial Regex PeakLine();
}
