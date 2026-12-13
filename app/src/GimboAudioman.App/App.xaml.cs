using System.Diagnostics;
using System.Reflection;
using System.Windows;
using GimboAudioman.App.ViewModels;
using GimboAudioman.Core.Media;
using GimboAudioman.Core.Settings;
using GimboAudioman.Core.Util;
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

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var args = e.Args;
        string? Arg(string name) => Array.IndexOf(args, name) is var i and >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        ScreenshotFolder = Arg("--screenshots");
        Offscreen = args.Contains("--offscreen");

        SettingsStore store;
        AppSettings settings;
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
            if (Environment.ProcessPath is { } exe) AppUpdate.CleanupOld(exe);
        }
        L.Set(settings.Language);
        Thread.CurrentThread.CurrentCulture = L.Culture;
        Thread.CurrentThread.CurrentUICulture = L.Culture;

        Vm = new MainViewModel(store, settings);
        var window = new MainWindow();
        MainWindow = window;
        ThemeHelper.Apply(settings.Theme);
        window.Loaded += (_, _) => ThemeHelper.Apply(Vm.Settings.Theme);
        window.Show();

        if (Demo is not null)
        {
            _skipSave = true;
            _ = Screenshots.RunAsync(window, ScreenshotFolder!);
            return;
        }
        _ = StartBackgroundAsync(settings);
    }

    private static async Task StartBackgroundAsync(AppSettings settings)
    {
        try
        {
            Ffmpeg.Folder = await Task.Run(() => BundledFfmpeg.EnsureExtracted(
                () => typeof(App).Assembly.GetManifestResourceStream(BundledFfmpeg.ResourceName), Vm.Store.FfmpegFolder));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Vm.Show(L.T("Eingebautes ffmpeg ließ sich nicht entpacken: ", "Built-in ffmpeg could not be unpacked: ") + ex.Message, Wpf.Ui.Controls.InfoBarSeverity.Error);
        }
        await Vm.RefreshFfmpegAsync();
        if (Directory.Exists(settings.LastFolder)) await Vm.LoadAsync([settings.LastFolder], replace: true);
        if (settings.CheckUpdates) await Vm.CheckUpdate();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (!_skipSave && Demo is null) Vm.SaveSettings();
        base.OnExit(e);
    }

    /// <summary>Neu starten (Wiederherstellen, Update). Ohne Speichern, damit eine bereitgelegte Sicherung nicht überschrieben wird.</summary>
    public static void Restart(bool saveSettings)
    {
        if (Current is App app) app._skipSave = !saveSettings;
        if (saveSettings) Vm.SaveSettings();
        if (Environment.ProcessPath is { } exe) Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false });
        Current.Shutdown();
    }
}

public static class ThemeHelper
{
    public static void Apply(ThemeMode mode)
    {
        Controls.ThemeBrushes.Ensure();
        // Beobachten geht erst, wenn das Fenster geladen ist; OnStartup ruft Apply dafür nach Loaded noch einmal
        var window = Application.Current?.MainWindow is { IsLoaded: true } w ? w : null;
        Wpf.Ui.Appearance.ApplicationTheme theme;
        if (mode == ThemeMode.System)
        {
            if (window is not null) Wpf.Ui.Appearance.SystemThemeWatcher.Watch(window);
            theme = Wpf.Ui.Appearance.ApplicationThemeManager.GetSystemTheme() == Wpf.Ui.Appearance.SystemTheme.Dark
                ? Wpf.Ui.Appearance.ApplicationTheme.Dark : Wpf.Ui.Appearance.ApplicationTheme.Light;
        }
        else
        {
            if (window is not null) Wpf.Ui.Appearance.SystemThemeWatcher.UnWatch(window);
            theme = mode == ThemeMode.Light ? Wpf.Ui.Appearance.ApplicationTheme.Light : Wpf.Ui.Appearance.ApplicationTheme.Dark;
        }
        Apply(theme);
    }

    /// <summary>Im Bildschirmfoto-Modus immer das Gimbo-Türkis als Akzent, damit die README-Bilder überall gleich aussehen.</summary>
    public static void Apply(Wpf.Ui.Appearance.ApplicationTheme theme)
    {
        if (App.Demo is null)
        {
            Wpf.Ui.Appearance.ApplicationThemeManager.Apply(theme);
            return;
        }
        Wpf.Ui.Appearance.ApplicationAccentColorManager.Apply(System.Windows.Media.Color.FromRgb(0x00, 0xB7, 0xC3), theme);
        Wpf.Ui.Appearance.ApplicationThemeManager.Apply(theme, updateAccent: false);
    }
}
