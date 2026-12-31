using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GimboAudioman.App.Controls;
using GimboAudioman.App.Pages;
using GimboAudioman.App.Services;
using GimboAudioman.App.ViewModels;
using GimboAudioman.App.Views;
using GimboAudioman.Core.Settings;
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
            // 01 und 02 tragen den Namen des anderen: zeigt den Tausch beim Umbenennen
            var mixed = vm.Tracks.ToList();
            var (one, two) = (mixed[0].Info, mixed[1].Info);
            (mixed[0], mixed[1]) = (new TrackRow(one with { Path = two.Path }), new TrackRow(two with { Path = one.Path }));
            vm.RenameSource.Set(mixed, DemoData.Root);
            vm.ConvertSource.Set(vm.Tracks, DemoData.Root);
            // zeigt das Markieren: die drei Rohaufnahmen bleiben liegen
            foreach (var r in vm.ConvertSource.Rows.Where(r => r.Info.Path.Contains("Rip 2019"))) r.IsChecked = false;
            vm.FfmpegText = L.T("Eingebaut · 8.0.1-full_build-shared\n%LOCALAPPDATA%\\GimboAudioman\\ffmpeg\\8.0.1-full_build-shared", "Built-in · 8.0.1-full_build-shared\n%LOCALAPPDATA%\\GimboAudioman\\ffmpeg\\8.0.1-full_build-shared");
            vm.FfmpegRows.Add(new FfmpegRow(new Core.Media.FfmpegCandidate(@"%LOCALAPPDATA%\GimboAudioman\ffmpeg\8.0.1-full_build-shared", "8.0.1-full_build-shared", true, true), true));
            vm.FfmpegRows.Add(new FfmpegRow(new Core.Media.FfmpegCandidate(@"C:\ffmpeg\bin", "7.1-essentials_build", false, true), false));
            vm.FfmpegOk = true;
            vm.Settings.RecentFolders = [@"D:\Musik\Neu", @"D:\Musik\Rip 2019", @"E:\Autoradio"];
            vm.FfmpegUpdateText = L.T("Aktuell (eingebaut 8.0.1, neueste 8.0.1).", "Up to date (built-in 8.0.1, newest 8.0.1).");
            vm.UpdateText = L.T("Aktuell.", "Up to date.");
            window.Height = 1000;   // etwas höher als der Standard, damit der Tag-Bereich ganz aufs Bild passt
            // Prüfen auf abgeschnittene Texte: GIMBO_SHOT_SIZE=1000x640 (kleinste Fenstergröße)
            if (Environment.GetEnvironmentVariable("GIMBO_SHOT_SIZE")?.Split('x') is [var sw, var sh] && double.TryParse(sw, out var ww) && double.TryParse(sh, out var hh))
                (window.Width, window.Height) = (ww, hh);

            foreach (var (theme, suffix) in new[] { (Core.Settings.ThemeMode.Light, "-hell"), (Core.Settings.ThemeMode.Warm, "-warm"), (Core.Settings.ThemeMode.Dark, "") })
            {
                vm.ThemeValue = (int)theme;
                window.ShowPage(typeof(StartPage));
                await Save(window, folder, "start" + suffix);
                // Seitenleiste nur mit Symbolen (nur zum Prüfen)
                vm.SidebarLabels = false;
                await Save(window, folder, "start-schmal" + suffix);
                vm.SidebarLabels = true;
                await SaveEmpty(window, folder, "start-leer" + suffix);
                await SaveFloating(folder, suffix);

                window.ShowPage(typeof(LibraryPage));
                await Settle();
                if (FindChild<LibraryPage>(window) is { } lib) 
                {
                    lib.ShowTools(false);
                    lib.Select(0, 5);
                }
                await Settle();
                vm.FGenre.Text = "Indie Pop";   // zeigt ein geändertes Feld
                await Save(window, folder, "bibliothek" + suffix);
                await SaveSearch(window, folder, "suchen" + suffix);
                // Filter „Doppelte“ und die Werkzeuge (nur zum Prüfen, nicht in der README)
                vm.LibFilter = "Duplicates";
                await Settle();
                if (FindChild<LibraryPage>(window) is { } lib2)
                {
                    lib2.Select(0, 0);
                    lib2.SelectPath(vm.Tracks.Last().Info.Path);
                    await Settle();
                    lib2.ShowTools(true);
                }
                await Save(window, folder, "bibliothek-werkzeuge" + suffix);
                vm.LibFilter = "All";
                vm.SetSelection([]);

                // ohne Auswahl: Umbenennen und Konvertieren planen die ganze Bibliothek, das zeigt Änderungen und Übersprungenes
                vm.SetSelection([]);
                window.ShowPage(typeof(RenamePage));
                await Save(window, folder, "umbenennen" + suffix);

                window.ShowPage(typeof(ConvertPage));
                await Save(window, folder, "konvertieren" + suffix);
                // laufendes Umwandeln nur zum Prüfen der Fortschrittsanzeige (nicht in der README)
                var work = vm.ConvertRows.Where(r => r.Track.IsChecked && r.Plan.Action != Core.Audio.ConvertAction.Skip).ToList();
                for (var i = 0; i < work.Count; i++) (work[i].State, work[i].Tone) = i < 3 ? ("−38 %", "Ok") : i < 5 ? (L.T("läuft …", "running …"), "Info") : (work[i].State, work[i].Tone);
                vm.Converting = true;
                var job = ViewModels.Job.Demo(vm.Jobs, L.T($"Wandle {work.Count} Dateien nach Opus um", $"Converting {work.Count} files to Opus"), Wpf.Ui.Controls.SymbolRegular.ArrowSwap24,
                    TimeSpan.FromSeconds(84), 0.42, L.T($"3 von {work.Count}", $"3 of {work.Count}"), string.Join(", ", work.Skip(3).Take(2).Select(r => r.Name)));
                job.SetExtra(L.T("Gespart", "Saved"), "61 MB");
                await Save(window, folder, "konvertieren-laeuft" + suffix);
                window.ShowPage(typeof(StartPage));
                await Save(window, folder, "start-laeuft" + suffix);
                await SaveCard(folder, "infobereich-laeuft" + suffix);
                SaveMenu(folder, "infobereich-menue-laeuft" + suffix);
                // Cover-Suche in der Bibliothek, nur zum Prüfen der Karte
                job.End();
                window.ShowPage(typeof(LibraryPage));
                var cover = ViewModels.Job.Demo(vm.Jobs, L.T("Sucht Cover für 12 Alben bzw. Titel", "Searching covers for 12 albums or tracks"), Wpf.Ui.Controls.SymbolRegular.Image24,
                    TimeSpan.FromSeconds(23), 0.58, L.T("8 von 12", "8 of 12"), "Sommer Mix 2024");
                cover.SetExtra(L.T("Gefunden", "Found"), "6");
                await Save(window, folder, "bibliothek-laeuft" + suffix);
                cover.End();
                vm.Converting = false;
                vm.RefreshConvert();

                window.ShowPage(typeof(SettingsPage));
                await Settle();
                foreach (var sv in All<System.Windows.Controls.ScrollViewer>(window)) sv.ScrollToHome();
                await Save(window, folder, "einstellungen" + suffix);
                // die übrigen Reiter nur zum Prüfen (nicht in der README)
                if (FindChild<System.Windows.Controls.TabControl>(window) is { } tabs)
                {
                    for (var i = 1; i < tabs.Items.Count; i++)
                    {
                        tabs.SelectedIndex = i;
                        await Save(window, folder, $"einstellungen-{i}" + suffix);
                    }
                    tabs.SelectedIndex = 0;
                }
                // Updates mit gefundenem Update und aufgeklapptem Changelog (nur zum Prüfen)
                vm.UpdateText = L.T("Version 1.3.0 ist da.", "Version 1.3.0 is available.");
                vm.UpdatePoints = [L.T("Beispiel: eine Neuerung aus den Release-Notizen des Updates", "Example: a new feature from the update's release notes")];
                vm.UpdateReady = true;
                await Settle();
                var heads = All<System.Windows.Controls.Primitives.ToggleButton>(window).Where(t => t.Name is "Head" or "EarlierHead").Take(3).ToList();
                foreach (var t in heads) t.IsChecked = true;
                await Settle();
                // erst jetzt sind die früheren Versionen erzeugt: die erste davon auch aufklappen (zeigt die Fehlerbehebungen)
                if (All<System.Windows.Controls.Primitives.ToggleButton>(window).Where(t => t.Name == "Head").Skip(1).FirstOrDefault() is { } first)
                {
                    first.IsChecked = true;
                    heads.Add(first);
                    await Settle();
                }
                heads.LastOrDefault()?.BringIntoView();
                await Save(window, folder, "einstellungen-update" + suffix);
                DependencyObject? up = heads.FirstOrDefault();
                while (up is not null and not System.Windows.Controls.ScrollViewer) up = VisualTreeHelper.GetParent(up);
                (up as System.Windows.Controls.ScrollViewer)?.ScrollToEnd();
                await Save(window, folder, "einstellungen-update-2" + suffix);
                foreach (var t in heads) t.IsChecked = false;
                vm.UpdateReady = false;
                vm.UpdateText = L.T("Aktuell.", "Up to date.");
                vm.UpdatePoints = [];
                await SaveReview(window, folder, "pruefen" + suffix);
            }
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(folder, "FEHLER.txt"), ex.ToString());
        }
        Application.Current.Shutdown();
    }

    private static Task Settle() => Task.Delay(500);

    /// <summary>Startseite ohne geladene Musik.</summary>
    private static async Task SaveEmpty(Window window, string folder, string name)
    {
        var vm = App.Vm;
        var tracks = vm.Tracks.ToList();
        vm.Tracks.Clear();
        await Save(window, folder, name);
        foreach (var t in tracks) vm.Tracks.Add(t);
    }

    /// <summary>Alles, was über dem Fenster schwebt: Karte und Menü am Infobereich, Hinweiskarten, Rückfragen.</summary>
    private static async Task SaveFloating(string folder, string suffix)
    {
        await SaveCard(folder, "infobereich" + suffix);
        SaveMenu(folder, "infobereich-menue" + suffix);
        Hint[] hints =
        [
            new(UiTone.Ok, L.T("Umwandeln fertig", "Converting done"), L.T("6 Dateien nach Opus umgewandelt, 61 MB gespart.", "6 files converted to Opus, 61 MB saved."), new HintButton(L.T("Ordner zeigen", "Show folder"), () => { }), new HintButton(L.T("Öffnen", "Open"), () => { }, true)),
            new(UiTone.Error, L.T("Umwandeln mit Fehlern", "Converting with errors"), L.T("5 fertig, 1 fehlgeschlagen. Die Quelle bleibt unverändert.", "5 done, 1 failed. The source stays unchanged."), new HintButton(L.T("Ansehen", "View"), () => { }, true)),
            new(UiTone.Info, L.T("Läuft im Infobereich weiter", "Keeps running in the notification area"), L.T("Klick aufs Symbol zeigt den Stand, „Beenden“ beendet wirklich.", "Click the icon for the status, “Exit” really quits.")),
        ];
        for (var i = 0; i < hints.Length; i++) await SaveOff(new Toast(hints[i], () => { }), folder, $"hinweis-{i + 1}{suffix}");

        var dialogs = new List<Window>();
        Ask.Capture = dialogs.Add;
        _ = Ask.ChooseAsync(L.T("Änderungen an den Tags speichern?", "Save the changes to the tags?"), L.T("2 Felder geändert, aber noch nicht gespeichert.", "2 fields changed but not saved yet."), L.T("Zurück", "Back"), L.T("Verwerfen", "Discard"), L.T("Speichern …", "Save …"));
        _ = Ask.YesAsync(L.T("Beenden?", "Exit?"), L.T("Es läuft noch: Umwandeln. Abbrechen und beenden? Fertige Dateien bleiben.", "Still running: converting. Cancel and exit? Finished files are kept."), L.T("Beenden", "Exit"), L.T("Weiterlaufen lassen", "Keep running"), danger: true);
        _ = Ask.TextAsync(L.T("Vorlage speichern", "Save template"), L.T("Name der Vorlage", "Name of the template"), "Autoradio", L.T("Speichern", "Save"));
        App.Vm.SetSelection(App.Vm.Tracks.Take(3));
        App.Vm.EditTextCommand.Execute(null);
        App.Vm.SetSelection([]);
        Ask.Capture = null;
        for (var i = 0; i < dialogs.Count; i++) await SaveOff(dialogs[i], folder, $"dialog-{i + 1}{suffix}");
    }

    private static Task SaveCard(string folder, string name) => SaveOff(new TrayFlyout(App.Vm, _ => { }), folder, name);

    /// <summary>Ein Menü öffnet Windows nur am Bildschirm: hier ohne Popup gezeichnet.</summary>
    private static void SaveMenu(string folder, string name)
    {
        var menu = Tray.BuildMenu(App.Vm, _ => { }, () => { });
        menu.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        menu.Arrange(new Rect(menu.DesiredSize));
        menu.UpdateLayout();
        Render(menu, folder, name, Brushes.Transparent);
    }

    private static async Task SaveOff(Window w, string folder, string name)
    {
        w.WindowStartupLocation = WindowStartupLocation.Manual;
        (w.Left, w.Top, w.ShowActivated, w.ShowInTaskbar) = (-32000, -32000, false, false);
        w.Show();
        await Save(w, folder, name);
        w.Close();
    }

    /// <summary>Prüffenster mit einem Album aus den Demodaten: neue Tags und Cover, so wie „Übernehmen“ es zeigt.</summary>
    private static async Task SaveReview(Window owner, string folder, string name)
    {
        var vm = App.Vm;
        var cover = App.Demo!.CoverFor(vm.Tracks[8].Info);
        var props = vm.Tracks.Skip(8).Take(3).Select((r, i) => new Proposal(r, new Core.Audio.TagEdit
        {
            AlbumArtist = "Sängerin B", Year = 2019, Track = (uint)i + 1, TrackCount = 11, Disc = 1, DiscCount = 1, Genre = "Pop",
        }, cover, Source: $"iTunes · „Fenster“ · {L.T("Titel", "track")} {i + 1}")).ToList();
        var w = new ReviewWindow(L.T("„Fenster“ übernehmen", "Apply “Fenster”"),
            L.T("iTunes · Sängerin B · 2019 · 11 Titel · 3 von 3 Dateien zugeordnet · mit Cover", "iTunes · Sängerin B · 2019 · 11 tracks · 3 of 3 files assigned · with cover"),
            ReviewItem.From(props), L.T("Übernehmen", "Apply"))
        {
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -32000, Top = -32000, ShowActivated = false, Owner = owner,
        };
        w.Show();
        await Save(w, folder, name);
        w.Close();
    }

    /// <summary>Suchfenster mit Demo-Treffern und dem ersten Album samt Zuordnung (ohne Netz).</summary>
    private static async Task SaveSearch(Window owner, string folder, string name)
    {
        var vm = App.Vm;
        var demo = App.Demo!;
        var images = new Dictionary<string, ImageSource?> { ["a"] = MainViewModel.ToImage(demo.CoverFor(vm.Tracks[0].Info)), ["b"] = MainViewModel.ToImage(demo.CoverFor(vm.Tracks[8].Info)) };
        var search = new SearchViewModel(null!, vm.Tracks.Take(5).ToList(), "Band A", "Album Eins", "") { Image = (url, _) => images.GetValueOrDefault(url) };
        search.Remember(demo.Release);
        search.ShowHits(demo.Hits, []);
        var w = new SearchWindow(search, searchNow: false)
        {
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -32000, Top = -32000, ShowActivated = false, Owner = owner,
        };
        w.Show();
        await Save(w, folder, name);
        w.Close();
    }

    private static async Task Save(Window window, string folder, string name)
    {
        await Settle();
        // das ganze Fenster samt eigener Titelleiste, die bei FramedWindow in der Vorlage steckt
        if (VisualTreeHelper.GetChildrenCount(window) == 0 || VisualTreeHelper.GetChild(window, 0) is not FrameworkElement root) return;
        window.UpdateLayout();
        Render(root, folder, name, window.AllowsTransparency ? Brushes.Transparent : Design.Brush("Bg0"));
    }

    private static void Render(FrameworkElement root, string folder, string name, Brush bg)
    {
        int w = (int)Math.Ceiling(root.ActualWidth), h = (int)Math.Ceiling(root.ActualHeight);
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(bg, null, new Rect(0, 0, w, h));
            dc.DrawRectangle(new VisualBrush(root) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, new Rect(0, 0, w, h));
        }
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        CheckContrast(root, folder, name, Design.Brush("Bg0"));
        using var fs = File.Create(Path.Combine(folder, name + ".png"));
        enc.Save(fs);
    }

    /// <summary>Sichtbarer Text unter 3 : 1 gegen die Fläche dahinter landet in KONTRAST.txt (z. B. nicht geerbte Schriftfarbe im Dunklen).</summary>
    private static void CheckContrast(FrameworkElement root, string folder, string name, Brush windowBg)
    {
        var bad = new List<string>();
        void Walk(DependencyObject d)
        {
            if (d is UIElement { IsVisible: false }) return;
            if (d is System.Windows.Controls.TextBlock { IsEnabled: true } tb && tb.Opacity > 0.9)
            {
                var bg = Behind(tb, windowBg);
                foreach (var (text, fg) in Texts(tb))
                    if (text.Trim().Length > 0 && fg is SolidColorBrush { Color.A: > 200 } f && bg is { } b && Ratio(f.Color, b) < 3)
                        bad.Add($"{name}: „{text.Trim()}“ {f.Color} auf {b} ({Ratio(f.Color, b):0.0} : 1)");
            }
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) Walk(VisualTreeHelper.GetChild(d, i));
        }
        Walk(root);
        if (bad.Count > 0) File.AppendAllLines(Path.Combine(folder, "KONTRAST.txt"), bad.Distinct());
    }

    private static IEnumerable<(string, Brush)> Texts(System.Windows.Controls.TextBlock tb) =>
        tb.Inlines.Count == 0 ? [(tb.Text, tb.Foreground)]
            : tb.Inlines.OfType<System.Windows.Documents.Run>().Select(r => (r.Text, r.Foreground));

    /// <summary>Flächen der Eltern über dem Seitengrund gemischt; Verläufe, Bilder und Abgeblendetes ergeben null (nicht prüfbar).</summary>
    private static Color? Behind(DependencyObject d, Brush windowBg)
    {
        var layers = new List<(Color C, double A)>();
        var child = d;
        for (var p = VisualTreeHelper.GetParent(d); p is not null and not Window; child = p, p = VisualTreeHelper.GetParent(p))
        {
            // Knöpfe malen ihre Fläche als Geschwister unter dem Text
            if (p is System.Windows.Controls.Grid)
                for (var i = VisualTreeHelper.GetChildrenCount(p) - 1; i >= 0; i--)
                    if (VisualTreeHelper.GetChild(p, i) is System.Windows.Controls.Border { Name: "Bd", Background: SolidColorBrush { Color.A: > 0 } fill } under && under != child)
                        layers.Add((fill.Color, fill.Color.A / 255.0 * fill.Opacity));
            if (p is UIElement { Opacity: < 0.9 }) return null;
            // nur Border und Panel malen ihre Fläche selbst; Control.Background malt erst die Vorlage (ihr Border steht im Baum)
            var b = p switch { System.Windows.Controls.Border x => x.Background, System.Windows.Controls.Panel x => x.Background, _ => null };
            if (b is null) continue;
            if (b is not SolidColorBrush sb) return null;
            if (sb.Color.A > 0 && sb.Opacity > 0) layers.Add((sb.Color, sb.Color.A / 255.0 * sb.Opacity));
            if (sb.Color.A == 255 && sb.Opacity >= 1) break;
        }
        if (windowBg is not SolidColorBrush wb) return null;
        double r = wb.Color.R, g = wb.Color.G, bl = wb.Color.B;
        for (var i = layers.Count - 1; i >= 0; i--)
        {
            var (c, a) = layers[i];
            (r, g, bl) = (r + (c.R - r) * a, g + (c.G - g) * a, bl + (c.B - bl) * a);
        }
        return Color.FromRgb((byte)Math.Round(r), (byte)Math.Round(g), (byte)Math.Round(bl));
    }

    private static double Ratio(Color a, Color b)
    {
        static double L(Color c)
        {
            static double Ch(byte v) => v / 255.0 is var x && x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
            return 0.2126 * Ch(c.R) + 0.7152 * Ch(c.G) + 0.0722 * Ch(c.B);
        }
        double la = L(a), lb = L(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static IEnumerable<T> All<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var c = VisualTreeHelper.GetChild(root, i);
            if (c is T t) yield return t;
            foreach (var x in All<T>(c)) yield return x;
        }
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
