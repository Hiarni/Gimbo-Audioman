using System.Diagnostics;
using System.Reflection;
using System.Windows;
using GimboAudioman.App.Controls;
using GimboAudioman.App.Services;
using GimboAudioman.App.ViewModels;
using GimboAudioman.App.Views;
using GimboAudioman.Core.Media;
using GimboAudioman.Core.Settings;
using GimboAudioman.Core.Util;
using Microsoft.Win32;
using ThemeMode = GimboAudioman.Core.Settings.ThemeMode;

namespace GimboAudioman.App;

public partial class App : Application
{
    public static MainViewModel Vm { get; private set; } = null!;

    /// <summary>Bildschirmfoto-Modus (README, CI): Demodaten, alle Seiten als PNG, dann Ende. Nichts wird geschrieben.</summary>
    public static DemoData? Demo { get; private set; }

    public static string? ScreenshotFolder { get; private set; }
    public static bool Offscreen { get; private set; }

    public static Version Version { get; } = AppUpdate.Norm(Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 1, 0));
    public static string VersionText => Version.ToString(3);

    private bool _skipSave;
    private SingleInstance? _single;
    private Tray? _tray;
    private bool _trayHintShown;
    private readonly System.Windows.Threading.DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromHours(1) };

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Unerwarteter Fehler in einem Knopf: melden statt das Programm still zu beenden
        DispatcherUnhandledException += (_, ex) =>
        {
            ex.Handled = true;
            if (ScreenshotFolder is not null)
            {
                // Bildschirmfotos laufen unbeaufsichtigt: aufschreiben und enden statt auf einen Klick zu warten
                File.WriteAllText(Path.Combine(ScreenshotFolder, "FEHLER.txt"), ex.Exception.ToString());
                Environment.Exit(1);
            }
            Vm?.Show(L.T("Unerwarteter Fehler: ", "Unexpected error: ") + ex.Exception.Message, UiTone.Error);
            if (Vm is null) System.Windows.MessageBox.Show(ex.Exception.Message, "Gimbo Audioman");
        };
        TaskScheduler.UnobservedTaskException += (_, ex) => ex.SetObserved();
        var args = e.Args;
        string? Arg(string name) => Array.IndexOf(args, name) is var i and >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        ScreenshotFolder = Arg("--screenshots");
        Offscreen = args.Contains("--offscreen");

        SettingsStore store;
        AppSettings settings;
        bool trayStart = args.Contains("--tray");
        if (ScreenshotFolder is null)
        {
            // Zweiter Start holt das laufende Fenster nach vorn; nach einem Update kurz auf die alte Fassung warten.
            _single = new SingleInstance(args.Contains("--nach-update") ? TimeSpan.FromSeconds(15) : default);
            if (!_single.IsFirst)
            {
                _single.SignalFirst();
                _skipSave = true;
                Shutdown();
                return;
            }
            _single.OnShow(() => Dispatcher.Invoke(ShowMainWindow));
        }

        if (ScreenshotFolder is not null)
        {
            Directory.CreateDirectory(ScreenshotFolder);
            store = new SettingsStore(Path.Combine(Path.GetTempPath(), "gimbo-audioman-shots-" + Guid.NewGuid().ToString("N")[..6]));
            settings = new AppSettings { Language = Arg("--lang") == "en" ? UiLanguage.English : UiLanguage.German, Theme = Core.Settings.ThemeMode.Dark };
            Demo = new DemoData();
        }
        else
        {
            store = new SettingsStore();
            settings = store.Load();
            if (Environment.ProcessPath is { } exe)
            {
                AppUpdate.CleanupOld(exe);
                Services.InstallInfo.RefreshVersion(exe, VersionText);
            }
        }
        L.Set(settings.Language);
        Thread.CurrentThread.CurrentCulture = L.Culture;
        Thread.CurrentThread.CurrentUICulture = L.Culture;

        Vm = new MainViewModel(store, settings);
        // Farben vor dem ersten Fenster, sonst blitzt das falsche Design auf
        ThemeHelper.Apply(settings.Theme);
        var window = new MainWindow();
        MainWindow = window;
        window.HiddenToTray += () =>
        {
            if (_trayHintShown) return;
            _trayHintShown = true;
            if (Vm.Settings.Hints)
                Toast.Show(new Hint(UiTone.Info, L.T("Läuft im Infobereich weiter", "Keeps running in the notification area"),
                    L.T("Klick aufs Symbol zeigt den Stand, „Beenden“ beendet wirklich.", "Click the icon for the status, “Exit” really quits.")), ShowMainWindow);
        };

        if (Demo is null)
        {
            ThemeHelper.Watch();
            _tray = new Tray(Vm, Open, window.Exit);
            Vm.ShowHint = hint =>
            {
                // vorn ist auch, wenn gerade ein eigener Dialog den Fokus hat
                if (window.IsVisible && window.WindowState != WindowState.Minimized && Windows.OfType<Window>().Any(w => w.IsActive)) return false;
                Toast.Show(hint, ShowMainWindow);
                return true;
            };
            window.Activated += (_, _) => Toast.CloseAll();
            ApplyShellSettings();
            Vm.ShellSettingsChanged += ApplyShellSettings;
        }
        // Autostart mit „nur im Infobereich“: kein Fenster, nur das Symbol (ohne Symbol wäre das Programm unerreichbar)
        if (!(trayStart && settings.ShowTrayIcon)) window.Show();

        if (Demo is not null)
        {
            _skipSave = true;
            _ = Screenshots.RunAsync(window, ScreenshotFolder!);
            return;
        }
        _ = StartBackgroundAsync(settings);
        // Stündlich anstoßen; die Prüfung selbst hält den Abstand von 6 Stunden ein.
        _updateTimer.Tick += async (_, _) => await Vm.CheckUpdateAutoAsync();
        _updateTimer.Start();
    }

    private static async Task StartBackgroundAsync(AppSettings settings)
    {
        try
        {
            Vm.EmbeddedFfmpeg = await Task.Run(() => BundledFfmpeg.EnsureExtracted(
                () => typeof(App).Assembly.GetManifestResourceStream(BundledFfmpeg.ResourceName), Vm.Store.FfmpegFolder));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Vm.Show(L.T("Eingebautes ffmpeg ließ sich nicht entpacken: ", "Built-in ffmpeg could not be unpacked: ") + ex.Message, UiTone.Error);
        }
        await Vm.ResolveFfmpegAsync();
        if (settings.ReopenLast)
        {
            // Was zuletzt offen war, wieder laden. Abgesteckte Laufwerke bleiben gemerkt, eingelesen wird nur, was da ist.
            if (settings.LibraryPaths.Count > 0) await Vm.LoadAsync([.. settings.LibraryPaths], replace: true, restoring: true);
            else if (await Task.Run(() => Directory.Exists(settings.LastFolder))) await Vm.LoadAsync([settings.LastFolder], replace: true, restoring: true);
            await Vm.RenameSource.LoadAsync([.. settings.RenamePaths], add: false, restoring: true);
            await Vm.ConvertSource.LoadAsync([.. settings.ConvertPaths], add: false, restoring: true);
        }
        await Vm.CheckUpdateAutoAsync();
    }

    /// <summary>Fenster zeigen und nach vorn holen (Infobereich, zweiter Start).</summary>
    public void ShowMainWindow()
    {
        if (MainWindow is not { } w) return;
        if (!w.IsVisible) w.Show();
        (w as MainWindow)?.Restore();
        w.Activate();
        w.Topmost = true;
        w.Topmost = false;
        w.Focus();
    }

    /// <summary>Fenster nach vorn, auf Wunsch gleich mit einer Seite („Library“, „Rename“, „Convert“, „Settings“).</summary>
    public static void Open(string? page)
    {
        (Current as App)?.ShowMainWindow();
        if (page is not null) Vm.GoToCommand.Execute(page);
    }

    private void ApplyShellSettings()
    {
        var s = Vm.Settings;
        if (_tray is not null) _tray.Visible = s.ShowTrayIcon;
        if (Autostart.IsOn != s.StartWithWindows || s.StartWithWindows) Autostart.Set(s.StartWithWindows, s.StartMinimized && s.ShowTrayIcon);
    }

    /// <summary>Abmelden, Herunterfahren: WPF beendet sonst sofort, ohne auf eine Rückfrage zu warten. Aufhalten, solange Eingaben oder Funde offen sind oder geschrieben wird.</summary>
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        base.OnSessionEnding(e);
        if (Demo is not null || Vm is null || !Vm.HasChanges && !Vm.Writing && !Vm.ReviewOpen) return;
        e.Cancel = true;
        // sichtbar, sonst beendet Windows das Programm trotzdem; gefragt wird danach, Windows wartet auf diese Antwort
        ShowMainWindow();
        Dispatcher.BeginInvoke(() => (MainWindow as MainWindow)?.Exit());
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _updateTimer.Stop();
        ThemeHelper.Unwatch();
        _tray?.Dispose();
        _single?.Dispose();
        if (!_skipSave && Demo is null && Vm is not null) Vm.SaveSettings();
        base.OnExit(e);
    }

    /// <summary>Neu starten (Wiederherstellen, Update). Ohne Speichern, damit eine bereitgelegte Sicherung nicht überschrieben wird.</summary>
    public static void Restart(bool saveSettings, bool afterUpdate = false)
    {
        if (Current is App app) app._skipSave = !saveSettings;
        if (saveSettings) Vm.SaveSettings();
        // Neue Fassung wartet auf das Ende dieser (Einzelinstanz); lief das Fenster nicht sichtbar, startet sie wieder im Infobereich.
        var args = afterUpdate ? "--nach-update" + (Current.MainWindow is { IsVisible: true } ? "" : " --tray") : "--nach-update";
        if (Environment.ProcessPath is { } exe) Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false });
        (Current.MainWindow as MainWindow)?.CloseForRestart();
        Current.Shutdown();
    }
}

/// <summary>Dunkel, hell, warm oder wie Windows (hell/dunkel). Bei „System“ zieht das Programm mit, wenn Windows umschaltet.</summary>
public static class ThemeHelper
{
    private static ThemeMode _mode;

    public static void Apply(ThemeMode mode)
    {
        _mode = mode;
        Design.Apply(mode switch
        {
            ThemeMode.Light => Look.Light,
            ThemeMode.Warm => Look.Warm,
            ThemeMode.Dark => Look.Dark,
            _ => WindowsIsLight ? Look.Light : Look.Dark,
        });
    }

    public static void Watch() => SystemEvents.UserPreferenceChanged += OnWindowsChanged;
    public static void Unwatch() => SystemEvents.UserPreferenceChanged -= OnWindowsChanged;

    private static void OnWindowsChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category != UserPreferenceCategory.General || _mode != ThemeMode.System) return;
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            if (_mode == ThemeMode.System && Design.IsLight != WindowsIsLight) Apply(_mode);
        });
    }

    private static bool WindowsIsLight =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is not 0;
}
