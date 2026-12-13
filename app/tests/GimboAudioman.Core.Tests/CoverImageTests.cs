using System.Windows.Media;
using System.Windows.Media.Imaging;
using GimboAudioman.Core.Audio;

namespace GimboAudioman.Core.Tests;

public sealed class CoverImageTests
{
    private static byte[] Encode(BitmapEncoder enc, int w, int h)
    {
        var px = new byte[w * h * 4];
        for (var i = 0; i < px.Length; i += 4) (px[i], px[i + 1], px[i + 2], px[i + 3]) = (200, 80, 40, 255);
        enc.Frames.Add(BitmapFrame.Create(BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4)));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return ms.ToArray();
    }

    [Fact]
    public void Large_png_becomes_a_small_baseline_jpeg()
    {
        var png = Encode(new PngBitmapEncoder(), 1500, 1000);
        var jpg = CoverImage.Prepare(png, 600);
        Assert.True(CoverImage.IsBaselineJpeg(jpg));
        var f = BitmapFrame.Create(new MemoryStream(jpg));
        Assert.Equal((600, 400), (f.PixelWidth, f.PixelHeight));
    }

    [Fact]
    public void Fitting_baseline_jpeg_stays_untouched()
    {
        var jpg = CoverImage.Prepare(Encode(new PngBitmapEncoder(), 300, 300), 600);
        Assert.Same(jpg, CoverImage.Prepare(jpg, 600));
        Assert.False(CoverImage.IsBaselineJpeg([0xFF, 0xD8, 0xFF, 0xC2, 0, 2]));
    }
}
