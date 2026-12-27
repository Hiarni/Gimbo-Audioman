using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

namespace GimboAudioman.App.ViewModels;

/// <summary>Ein Cover zum Anzeigen, klein dekodiert, mit den echten Maßen.</summary>
public sealed record Picture(BitmapSource Image, int Width, int Height)
{
    /// <param name="width">Höchstens so breit dekodieren (spart Speicher); 0 = volle Größe.</param>
    public static Picture? Decode(byte[]? bytes, int width = 0)
    {
        if (bytes is null || bytes.Length == 0) return null;
        try
        {
            var head = BitmapFrame.Create(new MemoryStream(bytes), BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
            var (w, h) = (head.PixelWidth, head.PixelHeight);
            var img = new BitmapImage();
            img.BeginInit();
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.StreamSource = new MemoryStream(bytes);
            if (width > 0 && w > width) img.DecodePixelWidth = width;
            img.EndInit();
            img.Freeze();
            return new Picture(img, w, h);
        }
        // WIC meldet kaputte Bilder und Farbprofile auf viele Arten
        catch (Exception ex) when (ex is NotSupportedException or FormatException or ArgumentException or IOException or InvalidOperationException or OverflowException or ExternalException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
