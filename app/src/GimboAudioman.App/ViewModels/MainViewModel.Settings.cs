using System.Diagnostics;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Media;
using GimboAudioman.Core.Settings;
using GimboAudioman.Core.Util;
using ThemeMode = GimboAudioman.Core.Settings.ThemeMode;
using GimboAudioman.App.Controls;

namespace GimboAudioman.App.ViewModels;

public sealed record Choice(string Label, int Value)
{
    public override string ToString() => Label;
}

public sealed partial class MainViewModel
{
    public static List<Choice> LanguageChoices { get; } =
        [new(L.T("Wie Windows", "Like Windows"), (int)UiLanguage.Auto), new("Deutsch", (int)UiLanguage.German), new("English", (int)UiLanguage.English)];

    public static List<Choice> ThemeChoices { get; } =
        [new(L.T("Automatisch", "Automatic"), (int)ThemeMode.System), new(L.T("Hell", "Light"), (int)ThemeMode.Light), new("Warm", (int)ThemeMode.Warm), new(L.T("Dunkel", "Dark"), (int)ThemeMode.Dark)];

    public static List<Choice> OpusChoices { get; } = new[] { 96, 128, 160, 192, 256 }.Select(k => new Choice($"{k} kbit/s", k)).ToList();
    public static List<Choice> AacChoices { get; } = new[] { 128, 192, 256, 320 }.Select(k => new Choice($"{k} kbit/s", k)).ToList();

    /// <summary>MP3: negative Werte = VBR-Stufe (−1 = V0 …), positive = feste Bitrate.</summary>
    public static List<Choice> Mp3Choices { get; } =
        [new(L.T("V0, variabel (ca. 245 kbit/s)", "V0, variable (about 245 kbit/s)"), -1), new(L.T("V2, variabel (ca. 190 kbit/s)", "V2, variable (about 190 kbit/s)"), -3),
         new("320 kbit/s", 320), new("256 kbit/s", 256), new("192 kbit/s", 192)];

    public static List<Choice> CoverChoices { get; } =
        [new(L.T("500 × 500 (sehr alte Geräte)", "500 × 500 (very old devices)"), 500), new(L.T("600 × 600 (jedes Gerät, empfohlen)", "600 × 600 (every device, recommended)"), 600),
         new(L.T("1000 × 1000 (neuere Geräte)", "1000 × 1000 (newer devices)"), 1000), new(L.T("1200 × 1200 (Handy, PC, Fernseher)", "1200 × 1200 (phone, PC, TV)"), 1200)];

    public static List<Choice> ParallelChoices { get; } = Enumerable.Range(1, Math.Min(16, Environment.ProcessorCount)).Select(i => new Choice(i.ToString(), i)).ToList();

    public static List<Choice> OutputChoices { get; } =
        [new(L.T("Neben der Quelle, Unterordner je Format", "Next to the source, subfolder per format"), (int)OutputMode.SubFolder),
         new(L.T("Neben der Quelle", "Next to the source"), (int)OutputMode.SameFolder),
         new(L.T("Quelle ersetzen (alte Datei in den Papierkorb)", "Replace the source (old file to the recycle bin)"), (int)OutputMode.Replace),
         new(L.T("Eigener Ordner (gleiche Ordnerstruktur)", "Own folder (same folder structure)"), (int)OutputMode.Folder)];

    public int LanguageValue
    {
        get => (int)Settings.Language;
        set
        {
            if (value == (int)Settings.Language) return;
            Settings.Language = (UiLanguage)value;
            SaveSettings();
            Show(L.T("Die Sprache wechselt beim nächsten Start.", "The language changes on the next start."));
        }
    }

    public int ThemeValue
    {
        get => (int)Settings.Theme;
        set
        {
            Settings.Theme = (ThemeMode)value;
            SaveSettings();
            ThemeHelper.Apply(Settings.Theme);
            OnPropertyChanged();
        }
    }

    public int OpusValue { get => Settings.OpusKbps; set => Set(() => Settings.OpusKbps = value); }
    public int AacValue { get => Settings.AacKbps; set => Set(() => Settings.AacKbps = value); }
    public int CoverValue { get => Settings.CoverSize; set => Set(() => Settings.CoverSize = value); }
    public int ParallelValue { get => Settings.Parallel; set => Set(() => Settings.Parallel = value); }

    public int Mp3Value
    {
        get => Settings.Mp3Kbps > 0 ? Settings.Mp3Kbps : -1 - Settings.Mp3Vbr;
        set => Set(() =>
        {
            Settings.Mp3Kbps = value > 0 ? value : 0;
            Settings.Mp3Vbr = value > 0 ? 0 : -1 - value;
        });
    }

    public int OutputValue
    {
        get => (int)Settings.OutputMode;
        set
        {
            Set(() => Settings.OutputMode = (OutputMode)value, nameof(IsOwnFolder), nameof(OutputValue));
            if (IsOwnFolder && Settings.OutputFolder.Length == 0) PickOutputFolder();
        }
    }

    public bool IsOwnFolder => Settings.OutputMode == OutputMode.Folder;

    public string OutputFolder
    {
        get => Settings.OutputFolder;
        set => Set(() => Settings.OutputFolder = value.Trim());
    }

    public bool ConvertLossy { get => Settings.ConvertLossy; set => Set(() => Settings.ConvertLossy = value, nameof(ConvertLossy)); }
    public bool NormalizeOnConvert { get => Settings.NormalizeOnConvert; set => Set(() => Settings.NormalizeOnConvert = value, nameof(NormalizeOnConvert)); }
    public bool LyricsSynced { get => Settings.LyricsSynced; set => Set(() => Settings.LyricsSynced = value, nameof(LyricsSynced)); }
    public static List<Choice> UpdateChoices { get; } =
        [new(L.T("Automatisch installieren", "Install automatically"), (int)UpdateMode.Automatic),
         new(L.T("Nur Bescheid geben", "Only notify"), (int)UpdateMode.Notify),
         new(L.T("Nur von Hand", "By hand"), (int)UpdateMode.Manual)];

    public static List<Choice> SidebarChoices { get; } = [new(L.T("Mit Beschriftung", "With labels"), 1), new(L.T("Nur Symbole", "Icons only"), 0)];

    public int UpdateValue { get => (int)Settings.Updates; set => Set(() => Settings.Updates = (UpdateMode)value); }

    /// <summary>Auch der kleine Knopf in der Seitenleiste schaltet hier um.</summary>
    public bool SidebarLabels
    {
        get => Settings.SidebarLabels;
        set
        {
            if (Settings.SidebarLabels == value) return;
            Settings.SidebarLabels = value;
            if (App.Demo is null) SaveSettings();
            OnPropertyChanged();
            OnPropertyChanged(nameof(SidebarValue));
        }
    }

    public int SidebarValue { get => SidebarLabels ? 1 : 0; set => SidebarLabels = value == 1; }

    public bool Hints { get => Settings.Hints; set => Set(() => Settings.Hints = value, nameof(Hints)); }
    public bool HintRuns { get => Settings.HintRuns; set => Set(() => Settings.HintRuns = value); }
    public bool HintUpdates { get => Settings.HintUpdates; set => Set(() => Settings.HintUpdates = value); }

    public bool StartWithWindows { get => Settings.StartWithWindows; set => Set(() => Settings.StartWithWindows = value, nameof(StartWithWindows)); }
    public bool StartMinimized { get => Settings.StartMinimized; set => Set(() => Settings.StartMinimized = value); }
    public bool ShowTrayIcon { get => Settings.ShowTrayIcon; set => Set(() => Settings.ShowTrayIcon = value, nameof(ShowTrayIcon)); }
    public bool MinimizeToTray { get => Settings.MinimizeToTray; set => Set(() => Settings.MinimizeToTray = value); }
    public bool CloseToTray { get => Settings.CloseToTray; set => Set(() => Settings.CloseToTray = value); }
    public bool AutoTagOnLoad { get => Settings.AutoTagOnLoad; set => Set(() => Settings.AutoTagOnLoad = value); }
    public bool AutoCover { get => Settings.AutoCover; set => Set(() => Settings.AutoCover = value); }
    public bool ReopenLast { get => Settings.ReopenLast; set => Set(() => Settings.ReopenLast = value); }

    /// <summary>Infobereich und Autostart wirken lassen (App hört darauf).</summary>
    public event Action? ShellSettingsChanged;

    private void Set(Action change, params string[] also)
    {
        change();
        SaveSettings();
        foreach (var p in also) OnPropertyChanged(p);
        ShellSettingsChanged?.Invoke();
        OnPropertyChanged(nameof(OpusHint));
        OnPropertyChanged(nameof(AacHint));
        OnPropertyChanged(nameof(Mp3Hint));
        OnPropertyChanged(nameof(OutputText));
        // auch während noch geplant wird (Liste leer): der Plan mischte sonst alte und neue Einstellungen
        if (_plannedFor == PlanSettings) UpdateConvertSummary();
        else if (Converting) _convertAgain = true;
        else if (!ConvertSource.IsEmpty) RefreshConvert();
    }

    [RelayCommand]
    private void PickOutputFolder()
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = L.T("Zielordner für umgewandelte Dateien", "Target folder for converted files") };
        if (App.Demo is not null) return;
        if (Settings.OutputFolder.Length > 0 && Directory.Exists(Settings.OutputFolder)) dlg.InitialDirectory = Settings.OutputFolder;
        if (dlg.ShowDialog() != true) return;
        OutputFolder = dlg.FolderName;
        OnPropertyChanged(nameof(OutputFolder));
    }

    public string VersionText => "Gimbo Audioman " + App.VersionText;

    [RelayCommand]
    private void BackupSettings()
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = L.T("Einstellungen sichern", "Back up settings"),
            FileName = $"Gimbo-Audioman-{L.T("Einstellungen", "Settings")}-{DateTime.Now:yyyy-MM-dd}.json",
            Filter = "JSON|*.json",
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            SettingsStore.Export(dlg.FileName, Settings);
            Show(L.T("Einstellungen gesichert.", "Settings backed up."), UiTone.Ok);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Show(ex.Message, UiTone.Error);
        }
    }

    [RelayCommand]
    private async Task RestoreSettings()
    {
        // der Neustart danach bräche laufendes Speichern oder Umbenennen mittendrin ab
        if (Waiting()) return;
        var dlg = new Microsoft.Win32.OpenFileDialog { Title = L.T("Einstellungen wiederherstellen", "Restore settings"), Filter = "JSON|*.json" };
        if (dlg.ShowDialog() != true) return;
        // einmal lesen: nach „Verwerfen“ darf ein inzwischen gezogener Stick den Neustart nicht mehr aufhalten
        string? text = null;
        // erst nur prüfen: läge die Sicherung während der Fragen bereit, gälte sie auch, wenn man dabei beendet
        if (!Prepare()) return;
        Store.CancelRestore();
        if (!await Ask.YesAsync(L.T("Einstellungen wiederherstellen?", "Restore settings?"),
                L.T("Gimbo Audioman startet dafür neu. Der bisherige Stand bleibt als settings.vor-wiederherstellung.json erhalten.",
                    "Gimbo Audioman restarts for this. The current state is kept as settings.vor-wiederherstellung.json."),
                L.T("Neu starten", "Restart")) || !await MayDiscardAsync() || !Prepare()) return;
        App.Restart(saveSettings: false);

        bool Prepare()
        {
            try
            {
                Store.PrepareRestore(text ??= File.ReadAllText(dlg.FileName));
                return true;
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
            {
                Show(ex.Message, UiTone.Error);
                return false;
            }
        }
    }

    [RelayCommand]
    private void ResetWindow() => (System.Windows.Application.Current.MainWindow as MainWindow)?.ResetPlace();

    [RelayCommand]
    private static void OpenProject() => Process.Start(new ProcessStartInfo("https://github.com/Hiarni/Gimbo-Audioman") { UseShellExecute = true });

    [ObservableProperty]
    private string _updateText = "";

    private AppRelease? _release;

    [ObservableProperty]
    private bool _updateReady;

    /// <summary>Hauptpunkte des gefundenen Updates aus seinen Release-Notizen.</summary>
    [ObservableProperty]
    private string[] _updatePoints = [];

    // Changelog: neueste Version, darunter „Frühere Versionen“ (5), der Rest auf Wunsch

    // erst beim ersten Zugriff: die Sprache steht dann fest
    private static IReadOnlyList<Changelog.Entry>? _changelog;
    private static IReadOnlyList<Changelog.Entry> ChangelogEntries => _changelog ??= LoadChangelog();

    private static IReadOnlyList<Changelog.Entry> LoadChangelog()
    {
        using var s = typeof(MainViewModel).Assembly.GetManifestResourceStream(L.German ? "Changelog.de.md" : "Changelog.en.md");
        return s is null ? [] : Changelog.Parse(new StreamReader(s).ReadToEnd());
    }

    public Changelog.Entry? ChangelogCurrent => ChangelogEntries.FirstOrDefault();
    public IEnumerable<Changelog.Entry> ChangelogEarlier => ChangelogEntries.Skip(1).Take(5);
    public IEnumerable<Changelog.Entry> ChangelogOlder => ChangelogEntries.Skip(6);
    public bool HasChangelogEarlier => ChangelogEntries.Count > 1;
    public bool HasChangelogOlder => ChangelogEntries.Count > 6;
    public string ChangelogEarlierTitle => L.T("Frühere Versionen", "Earlier versions") + "  ·  " + (ChangelogEntries.Count - 1);
    public string ChangelogOlderText => ChangelogEntries.Count - 6 == 1 ? L.T("1 ältere Version anzeigen", "Show 1 older version")
        : L.T($"{ChangelogEntries.Count - 6} ältere Versionen anzeigen", $"Show {ChangelogEntries.Count - 6} older versions");

    /// <summary>Im Hintergrund, beim Start und stündlich: alle 6 Stunden suchen, je nach Einstellung.</summary>
    public async Task CheckUpdateAutoAsync()
    {
        if (App.Demo is not null || Settings.Updates == UpdateMode.Manual) return;
        if (AppUpdate.IsDue(Settings.LastUpdateCheck, DateTime.Now)) await CheckUpdate();
        // stündlich: ein gefundenes Update, das wegen eines Vorgangs oder Dialogs warten musste, jetzt einspielen
        InstallIfAutomatic();
    }

    /// <summary>Automatisch: einspielen, sobald nichts umgewandelt wird (sonst nach dem Umwandeln).</summary>
    public void InstallIfAutomatic()
    {
        if (Settings.Updates == UpdateMode.Automatic && UpdateReady && Jobs.Count == 0 && !_installing && MayRestart)
            _ = InstallUpdateAsync(automatic: true);
    }

    /// <summary>Der Neustart verwürfe ungespeicherte Tag-Eingaben und was in einem offenen Dialog wartet (Prüffenster, Rückfrage, Suche).</summary>
    private bool MayRestart => !HasChanges && !Online && !Busy && !ReviewOpen
        && !DialogOpen;

    private static bool DialogOpen => System.Windows.Application.Current.Windows.OfType<System.Windows.Window>()
        .Any(w => w != System.Windows.Application.Current.MainWindow && w.IsVisible && w is not (Views.Toast or Views.TrayFlyout));

    private bool _installing;
    private string _hinted = "";

    [RelayCommand]
    public async Task CheckUpdate()
    {
        UpdateText = L.T("Suche nach Updates …", "Checking for updates …");
        try
        {
            using var http = AppUpdate.CreateClient();
            var r = await AppUpdate.CheckAsync(http);
            // erst jetzt: ohne Netz gescheiterte Suchen versucht der stündliche Zeitgeber wieder
            Settings.LastUpdateCheck = DateTime.Now;
            SaveSettings();
            var newer = r is not null && r.Version > AppUpdate.Norm(App.Version);
            _release = newer && !r!.SignatureMissing ? r : null;
            UpdateReady = _release is not null;
            UpdatePoints = _release?.Points ?? [];
            UpdateText = newer && _release is null ? L.T($"Version {r!.VersionText}: ", $"Version {r!.VersionText}: ") + AppUpdate.NotSignedText
                : _release is null ? L.T("Aktuell.", "Up to date.") : L.T($"Version {_release.VersionText} ist da.", $"Version {_release.VersionText} is available.");
            if (_release is not null && Settings.Updates != UpdateMode.Automatic) 
            {
                Show(UpdateText + L.T(" Einstellungen → Allgemein → Updates.", " Settings → General → Updates."));
                // je Version nur einmal (gezeigt, nicht nur gefunden), gesucht wird alle 6 Stunden
                if (_hinted != _release.VersionText
                    && Notify(new Hint(UiTone.Info, UpdateText.TrimEnd('.'), L.T($"Installiert ist {App.VersionText}.", $"Installed is {App.VersionText}."),
                        new HintButton(L.T("Später", "Later"), () => { }), new HintButton(L.T("Aktualisieren", "Update"), () =>
                        {
                            // muss es noch warten, steht der Grund im Fenster
                            App.Open("Settings");
                            InstallUpdateCommand.Execute(null);
                        }, Primary: true)), run: false))
                    _hinted = _release.VersionText;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException)
        {
            UpdateText = ex.Message;
        }
    }

    [RelayCommand]
    private Task InstallUpdate() => InstallUpdateAsync(automatic: false);

    private async Task InstallUpdateAsync(bool automatic)
    {
        if (_release is null || Environment.ProcessPath is not { } exe || _installing || Waiting()) return;
        void Later()
        {
            UpdateText = L.T("Das Update wartet: erst die Eingaben im Tag-Bereich speichern oder verwerfen und offene Fenster schließen.", "The update is waiting: first save or discard the entries in the tag pane and close open windows.");
            if (!automatic) Show(UpdateText, UiTone.Warn);
        }
        if (!MayRestart)
        {
            Later();
            return;
        }
        _installing = true;
        using var cts = new CancellationTokenSource();
        Job? job = null;
        try
        {
            UpdateText = L.T("Lädt …", "Downloading …");
            job = StartJob(L.T($"Lädt das Update {_release.Version}", $"Downloading update {_release.Version}"), Wpf.Ui.Controls.SymbolRegular.ArrowDownload24, cts.Cancel);
            using var http = AppUpdate.CreateClient();
            var fresh = await AppUpdate.PrepareAsync(http, _release, exe, new Progress<double>(p =>
            {
                UpdateText = L.T($"Lädt … {p:P0}", $"Downloading … {p:P0}");
                job.Update(p, $"{p * 100:0} %", "GitHub");
            }), cts.Token);
            cts.Token.ThrowIfCancellationRequested();
            // während des Ladens kann jemand Tags getippt oder ein Fenster geöffnet haben
            if (!MayRestart)
            {
                AppUpdate.CleanupOld(exe);
                Later();
                return;
            }
            AppUpdate.Swap(exe, fresh);
            try { App.Restart(saveSettings: true, afterUpdate: true); }
            catch (System.ComponentModel.Win32Exception)
            {
                AppUpdate.Undo(exe);
                throw;
            }
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            UpdateText = L.T("Abgebrochen, es bleibt die bisherige Version.", "Cancelled, the current version stays.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            UpdateText = ex.Message;
            Show(L.T("Update gescheitert: ", "Update failed: ") + ex.Message, UiTone.Error);
        }
        finally
        {
            _installing = false;
            job?.End();
        }
    }
}
