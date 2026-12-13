using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GimboAudioman.Core.Audio;

/// <summary>
/// Cover so, dass jedes Gerät sie zeigt (Autoradio, alte MP3-Player, Fernseher): Standard-JPEG (baseline, nicht progressiv),
/// RGB, höchstens <c>maxSize</c> Pixel an der längeren Seite. PNG, progressive oder CMYK-JPEGs und zu große Bilder
/// zeigen viele Geräte nicht an; ein Bild, das schon passt, bleibt Byte für Byte, wie es ist.
/// </summary>
public static class CoverImage
{
    /// <summary>Zeigen auch ältere Autoradios und Player.</summary>
    public const int SafeSize = 600;

    public static readonly int[] Sizes = [500, 600, 1000, 1200];

    public static byte[] Prepare(byte[] image, int maxSize)
    {
        var frame = BitmapFrame.Create(new MemoryStream(image), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        int w = frame.PixelWidth, h = frame.PixelHeight;
        if (IsBaselineJpeg(image) && Math.Max(w, h) <= maxSize && (frame.Format == PixelFormats.Bgr24 || frame.Format == PixelFormats.Bgr32))
            return image;

        BitmapSource src = frame;
        if (Math.Max(w, h) > maxSize)
        {
            // Beim Dekodieren verkleinern: gleichmäßiger als ein nachträgliches Skalieren.
            var small = new BitmapImage();
            small.BeginInit();
            small.StreamSource = new MemoryStream(image);
            small.CacheOption = BitmapCacheOption.OnLoad;
            if (w >= h) small.DecodePixelWidth = maxSize;
            else small.DecodePixelHeight = maxSize;
            small.EndInit();
            src = small;
        }
        // shortcut: Transparenz (PNG) wird nicht auf Weiß gelegt, sondern fällt weg; Cover sind praktisch nie transparent.
        if (src.Format != PixelFormats.Bgr24) src = new FormatConvertedBitmap(src, PixelFormats.Bgr24, null, 0);
        var enc = new JpegBitmapEncoder { QualityLevel = 90 };
        enc.Frames.Add(BitmapFrame.Create(src));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return ms.ToArray();
    }

    /// <summary>JPEG mit Baseline-Bild (SOF0/SOF1), nicht progressiv (SOF2).</summary>
    public static bool IsBaselineJpeg(byte[] b)
    {
        if (b.Length < 4 || b[0] != 0xFF || b[1] != 0xD8) return false;
        var i = 2;
        while (i + 3 < b.Length)
        {
            if (b[i] != 0xFF) return false;
            var marker = b[i + 1];
            if (marker is 0xC0 or 0xC1) return true;
            if (marker is >= 0xC2 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC) return false;
            if (marker == 0xDA) return false;
            i += 2 + (b[i + 2] << 8 | b[i + 3]);
        }
        return false;
    }
}
