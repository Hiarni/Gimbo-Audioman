using System.Globalization;
using System.Text.RegularExpressions;
using GimboAudioman.Core.Media;
using GimboAudioman.Core.Util;
using TagLib;

namespace GimboAudioman.Core.Audio;

/// <summary><see cref="Silent"/>: ffmpeg meldet bei Stille −70 LUFS (Messgrenze) bzw. Spitze „-inf“; ReplayGain hätte sonst +52 dB.</summary>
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

    /// <summary>Vor dem Messen filtern, das dauert.</summary>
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

    /// <summary>REPLAYGAIN_TRACK_GAIN („-6.52 dB“) und _PEAK („0.988123“, linear): Xiph bei FLAC/Ogg (Opus: R128_TRACK_GAIN), TXXX bei MP3, Freiform bei MP4.</summary>
    public static void WriteReplayGain(string path, double gainDb, double peakLinear)
    {
        var inv = CultureInfo.InvariantCulture;
        string gain = gainDb.ToString("0.00", inv) + " dB", peak = peakLinear.ToString("0.000000", inv);
        TagIo.Modify(path, f =>
        {
            switch (f)
            {
                case TagLib.Ogg.File when IsOpus(f):
                    // Opus (RFC 7845): R128_TRACK_GAIN in 1/256 dB, bezogen auf −23 statt −18 LUFS; REPLAYGAIN_* soll dort nicht stehen
                    var o = (TagLib.Ogg.XiphComment)f.GetTag(TagTypes.Xiph, true);
                    o.SetField("R128_TRACK_GAIN", R128(gainDb));
                    o.RemoveField("REPLAYGAIN_TRACK_GAIN");
                    o.RemoveField("REPLAYGAIN_TRACK_PEAK");
                    break;
                case TagLib.Flac.File or TagLib.Ogg.File:
                    var x = (TagLib.Ogg.XiphComment)f.GetTag(TagTypes.Xiph, true);
                    x.SetField("REPLAYGAIN_TRACK_GAIN", gain);
                    x.SetField("REPLAYGAIN_TRACK_PEAK", peak);
                    break;
                case TagLib.Mpeg.AudioFile or TagLib.Aac.File:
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
                    throw new NotSupportedException(L.T("ReplayGain geht nur bei FLAC, Ogg, Opus, MP3, AAC und M4A.", "ReplayGain only works with FLAC, Ogg, Opus, MP3, AAC and M4A."));
            }
        });
    }

    private static bool IsOpus(TagLib.File f) => f is TagLib.Ogg.File && f.Properties?.Description?.Contains("Opus", StringComparison.OrdinalIgnoreCase) == true;

    private static string R128(double gainDb) => ((int)Math.Clamp(Math.Round((gainDb - 5) * 256), short.MinValue, short.MaxValue)).ToString(CultureInfo.InvariantCulture);

    /// <summary>ReplayGain (Titel und Album) von einer offenen Datei in die andere, zwischen Opus und den übrigen umgerechnet.</summary>
    internal static void CopyGain(TagLib.File from, TagLib.File to)
    {
        var (s, d) = (from.Tag, to.Tag);
        double track = s.ReplayGainTrackGain, album = s.ReplayGainAlbumGain;
        if (IsOpus(from) && from.GetTag(TagTypes.Xiph) is TagLib.Ogg.XiphComment x)
        {
            double Read(string field, double other) => int.TryParse(x.GetFirstField(field), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v / 256.0 + 5 : other;
            (track, album) = (Read("R128_TRACK_GAIN", track), Read("R128_ALBUM_GAIN", album));
        }
        if (IsOpus(to))
        {
            var o = (TagLib.Ogg.XiphComment)to.GetTag(TagTypes.Xiph, true);
            if (!double.IsNaN(track)) o.SetField("R128_TRACK_GAIN", R128(track));
            if (!double.IsNaN(album)) o.SetField("R128_ALBUM_GAIN", R128(album));
            return;
        }
        if (!double.IsNaN(track)) d.ReplayGainTrackGain = track;
        if (!double.IsNaN(album)) d.ReplayGainAlbumGain = album;
        if (!double.IsNaN(s.ReplayGainTrackPeak)) d.ReplayGainTrackPeak = s.ReplayGainTrackPeak;
        if (!double.IsNaN(s.ReplayGainAlbumPeak)) d.ReplayGainAlbumPeak = s.ReplayGainAlbumPeak;
    }

    [GeneratedRegex(@"I:\s+(-?[\d.]+|-inf) LUFS")]
    private static partial Regex IntegratedLine();

    [GeneratedRegex(@"Peak:\s+(-?[\d.]+|-inf) dBFS")]
    private static partial Regex PeakLine();
}
