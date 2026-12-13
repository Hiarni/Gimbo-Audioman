using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GimboAudioman.App.Pages;
using GimboAudioman.App.ViewModels;
using GimboAudioman.Core.Util;

namespace GimboAudioman.App;

/// <summary>Bildschirmfoto-Modus: alle Seiten dunkel und hell als PNG (README, CI), dann Ende.</summary>
public static class Screenshots
{
    public static async Task RunAsync(MainWindow window, string folder)
    {
        try
        {
            var vm = App.Vm;
            var demo = App.Demo!;
            vm.Root = DemoData.Root;
            foreach (var t in demo.Tracks) vm.Tracks.Add(new TrackRow(t));
            vm.RenameSource.Set(vm.Tracks, DemoData.Root);
            vm.ConvertSource.Set(vm.Tracks, DemoData.Root);
            // zeigt das Markieren: die drei Rohaufnahmen bleiben liegen
            foreach (var r in vm.ConvertSource.Rows.Where(r => r.Info.Path.Contains("Rip 2019"))) r.IsChecked = false;
            vm.FfmpegText = "ffmpeg 8.0 (essentials)";
            vm.FfmpegOk = true;
            vm.UpdateText = L.T("Aktuell.", "Up to date.");
            window.Height = 1000;   // etwas höher als der Standard, damit die MusicBrainz-Treffer mit aufs Bild passen

            foreach (var (theme, suffix) in new[] { (Wpf.Ui.Appearance.ApplicationTheme.Light, "-hell"), (Wpf.Ui.Appearance.ApplicationTheme.Dark, "") })
            {
                ThemeHelper.Apply(theme);
                await Settle();

                window.NavigateTo(typeof(LibraryPage));
                await Settle();
                if (FindChild<LibraryPage>(window) is { } lib) lib.Select(0, 5);
                await Settle();
                vm.Hits.Clear();
                foreach (var h in demo.Hits) vm.Hits.Add(new HitRow(h));
                vm.SelectedHit = vm.Hits[0];
                vm.HitsText = L.T($"{demo.Hits.Count} Alben gefunden. Passendes wählen und übernehmen.", $"{demo.Hits.Count} albums found. Pick the right one and apply it.");
                await Save(window, folder, "bibliothek" + suffix);

                // ohne Auswahl: Umbenennen und Konvertieren planen die ganze Bibliothek, das zeigt Änderungen und Übersprungenes
                vm.SetSelection([]);
                window.NavigateTo(typeof(RenamePage));
                await Save(window, folder, "umbenennen" + suffix);

                window.NavigateTo(typeof(ConvertPage));
                await Save(window, folder, "konvertieren" + suffix);

                window.NavigateTo(typeof(SettingsPage));
                await Save(window, folder, "einstellungen" + suffix);
            }
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(folder, "FEHLER.txt"), ex.ToString());
        }
        Application.Current.Shutdown();
    }

    private static Task Settle() => Task.Delay(600);

    private static async Task Save(Window window, string folder, string name)
    {
        await Settle();
        if (window.Content is not FrameworkElement root) return;
        window.UpdateLayout();
        int w = (int)Math.Ceiling(root.ActualWidth), h = (int)Math.Ceiling(root.ActualHeight);
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            var bg = window.TryFindResource("ApplicationBackgroundBrush") as Brush ?? Brushes.Black;
            dc.DrawRectangle(bg, null, new Rect(0, 0, w, h));
            dc.DrawRectangle(new VisualBrush(root) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, new Rect(0, 0, w, h));
        }
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        await using var fs = File.Create(Path.Combine(folder, name + ".png"));
        enc.Save(fs);
    }

    private static T? FindChild<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var c = VisualTreeHelper.GetChild(root, i);
            if (c is T t) return t;
            if (FindChild<T>(c) is { } x) return x;
        }
        return null;
    }
}
