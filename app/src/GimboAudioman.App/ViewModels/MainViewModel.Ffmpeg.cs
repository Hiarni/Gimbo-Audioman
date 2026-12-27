using System.Collections.ObjectModel;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.Core.Media;
using GimboAudioman.Core.Util;
using Wpf.Ui.Controls;

namespace GimboAudioman.App.ViewModels;

/// <summary>Eine Zeile „Gefunden auf diesem PC“.</summary>
public sealed record FfmpegRow(FfmpegCandidate C, bool Active)
{
    public string Title => (C.Bundled ? L.T("Eingebaut", "Built-in") : L.T("Auf diesem PC", "On this PC")) + "  ·  " + C.Version;
    public string Folder => C.Folder;
    public string State => Active ? L.T("aktiv", "active") : C.Complete ? L.T("vollständig", "complete") : L.T("ohne Opus/MP3", "no Opus/MP3");
    public string Tone => Active ? "Ok" : C.Complete ? "Neutral" : "Warn";
    public bool CanUse => !Active;
}

/// <summary>ffmpeg: automatisch die neueste vollständige Fassung, die eingebaute (vom gyan.dev-Spiegel aktualisierbar) oder ein eigener Ordner.</summary>
public sealed partial class MainViewModel
{
    public static List<Choice> FfmpegModeChoices { get; } =
    [
        new(L.T("Automatisch (neueste)", "Automatic (newest)"), (int)FfmpegMode.Auto),
        new(L.T("Immer eingebaut", "Always built-in"), (int)FfmpegMode.Bundled),
        new(L.T("Eigener Ordner", "Own folder"), (int)FfmpegMode.Custom),
    ];

    /// <summary>Entpacktes ffmpeg aus dem Programm (vom Start gesetzt).</summary>
    public string? EmbeddedFfmpeg { get; set; }

    public ObservableCollection<FfmpegRow> FfmpegRows { get; } = [];

    [ObservableProperty] private string _ffmpegText = L.T("ffmpeg wird gesucht …", "Looking for ffmpeg …");
    [ObservableProperty] private bool _ffmpegOk;
    [ObservableProperty] private string _ffmpegUpdateText = L.T("Noch nicht gesucht.", "Not checked yet.");
    [ObservableProperty] private bool _ffmpegUpdateReady;
    [ObservableProperty] private bool _ffmpegUpdating;

    private FfmpegRelease? _ffmpegOffer;

    public int FfmpegModeValue
    {
        get => (int)Settings.FfmpegMode;
        set
        {
            if (value == (int)Settings.FfmpegMode) return;
            if (value == (int)FfmpegMode.Custom && !Directory.Exists(Settings.FfmpegDir))
            {
                _ = BrowseFfmpeg();   // ohne Ordner gibt es nichts zu nehmen: erst wählen lassen
                OnPropertyChanged();
                return;
            }
            Settings.FfmpegMode = (FfmpegMode)value;
            SaveSettings();
            OnPropertyChanged();
            OnPropertyChanged(nameof(FfmpegModeHint));
            _ = ResolveFfmpegAsync(announce: true);
        }
    }

    public string FfmpegModeHint => Settings.FfmpegMode switch
    {
        FfmpegMode.Auto => L.T("Vergleicht das eingebaute mit dem, was auf dem PC installiert ist (winget, PATH, FFMPEG_DIR), und nimmt die neueste Fassung, die Opus, AAC, MP3 und FLAC kann. Bei gleicher Version das eingebaute.",
                               "Compares the built-in one with what is installed on the PC (winget, PATH, FFMPEG_DIR) and takes the newest version that can do Opus, AAC, MP3 and FLAC. With equal versions the built-in one."),
        FfmpegMode.Bundled => L.T("Unabhängig davon, was sonst auf dem PC liegt. Aktualisieren unten lädt eine neuere Fassung.", "Regardless of what else is on the PC. Update below downloads a newer version."),
        _ => L.T("Der gewählte Ordner: ", "The chosen folder: ") + Settings.FfmpegDir,
    };

    public bool CanFfmpegRollback => Directory.Exists(Settings.FfmpegUpdateDir) && !FfmpegUpdating;

    partial void OnFfmpegUpdatingChanged(bool value) => OnPropertyChanged(nameof(CanFfmpegRollback));

    /// <summary>Eingebautes ffmpeg: das heruntergeladene Update, wenn es neuer ist als das im Programm enthaltene.</summary>
    private async Task<FfmpegCandidate?> BundledAsync()
    {
        var embedded = EmbeddedFfmpeg is null ? null : await FfmpegSetup.ProbeAsync(EmbeddedFfmpeg, bundled: true);
        if (Directory.Exists(Settings.FfmpegUpdateDir) && await FfmpegSetup.ProbeAsync(Settings.FfmpegUpdateDir, bundled: true) is { } upd
            && (embedded?.Parsed is not { } e || upd.Parsed is { } u && u > e))
            return upd;
        if (Settings.FfmpegUpdateDir.Length > 0 && embedded is not null)
        {
            // Ein neueres Programm bringt mindestens diese Fassung schon mit: Update weg
            Settings.FfmpegUpdateDir = Settings.FfmpegPreviousDir = "";
            SaveSettings();
            FfmpegSetup.Prune(Store.FfmpegUpdateFolder);
        }
        return embedded;
    }

    /// <summary>Alle Fassungen suchen und die nach der Einstellung passende aktiv setzen.</summary>
    public async Task ResolveFfmpegAsync(bool announce = false)
    {
        var all = new List<FfmpegCandidate>();
        if (await BundledAsync() is { } b) all.Add(b);
        foreach (var dir in await Task.Run(() => FfmpegSetup.PcFolders().ToList()))
            if (!all.Any(c => FfmpegSetup.Same(c.Folder, dir)) && await FfmpegSetup.ProbeAsync(dir, bundled: false) is { } c) all.Add(c);
        if (Settings.FfmpegMode == FfmpegMode.Custom && !all.Any(c => FfmpegSetup.Same(c.Folder, Settings.FfmpegDir))
            && await FfmpegSetup.ProbeAsync(Settings.FfmpegDir, bundled: false) is { } own)
            all.Add(own);

        var active = FfmpegSetup.Pick(all, Settings.FfmpegMode, Settings.FfmpegDir);
        Ffmpeg.Folder = active?.Folder;
        FfmpegRows.Clear();
        foreach (var c in all.OrderByDescending(c => c.Parsed ?? new Version(0, 0)).ThenByDescending(c => c.Bundled))
            FfmpegRows.Add(new FfmpegRow(c, c == active));
        FfmpegOk = active is not null;
        var fallback = active is not null && Settings.FfmpegMode == FfmpegMode.Custom && !FfmpegSetup.Same(active.Folder, Settings.FfmpegDir);
        FfmpegText = active is null
            ? L.T("Kein ffmpeg gefunden: Konvertieren geht nicht. Tags, Cover und Umbenennen gehen trotzdem.", "No ffmpeg found: converting does not work. Tags, covers and renaming still work.")
            : (active.Bundled ? L.T("Eingebaut", "Built-in") : L.T("Von diesem PC", "From this PC")) + $" · {active.Version}\n{active.Folder}"
              + (active.Complete ? "" : L.T("\nDieser Fassung fehlen Encoder: Opus oder MP3 gehen damit nicht.", "\nThis version lacks encoders: Opus or MP3 will not work with it."))
              + (fallback ? L.T("\nDer eigene Ordner startet nicht, deshalb automatisch gewählt.", "\nThe own folder does not start, so chosen automatically.") : "");
        OnPropertyChanged(nameof(FfmpegModeHint));
        OnPropertyChanged(nameof(CanFfmpegRollback));
        if (announce && active is not null) Show(L.T($"ffmpeg {active.Version} ist jetzt aktiv.", $"ffmpeg {active.Version} is now active."), InfoBarSeverity.Success);
    }

    private bool FfmpegBusy()
    {
        if (!Converting) return false;
        Show(L.T("Gerade wird umgewandelt. Bitte danach ffmpeg wechseln.", "Converting right now. Please switch ffmpeg afterwards."), InfoBarSeverity.Warning);
        return true;
    }

    [RelayCommand]
    private async Task BrowseFfmpeg()
    {
        if (FfmpegBusy()) return;
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = L.T("Ordner mit ffmpeg.exe wählen", "Choose the folder with ffmpeg.exe") };
        if (Directory.Exists(Settings.FfmpegDir)) dlg.InitialDirectory = Settings.FfmpegDir;
        if (dlg.ShowDialog() != true) return;
        await UseFolderAsync(dlg.FolderName);
    }

    [RelayCommand]
    private async Task UseFfmpeg(FfmpegRow? row)
    {
        if (row is null || FfmpegBusy()) return;
        if (row.C.Bundled)
        {
            Settings.FfmpegMode = FfmpegMode.Bundled;
            SaveSettings();
            OnPropertyChanged(nameof(FfmpegModeValue));
            await ResolveFfmpegAsync(announce: true);
            return;
        }
        await UseFolderAsync(row.Folder);
    }

    private async Task UseFolderAsync(string folder)
    {
        // Auch ffmpeg.exe selbst darf gewählt sein: dann gilt ihr Ordner
        if (folder.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) folder = Path.GetDirectoryName(folder) ?? folder;
        if (await FfmpegSetup.ProbeAsync(folder, bundled: false) is not { } c)
        {
            Show(L.T($"In „{folder}“ liegt kein ffmpeg.exe, das startet.", $"“{folder}” has no ffmpeg.exe that starts."), InfoBarSeverity.Error);
            return;
        }
        Settings.FfmpegDir = folder;
        Settings.FfmpegMode = FfmpegMode.Custom;
        SaveSettings();
        OnPropertyChanged(nameof(FfmpegModeValue));
        await ResolveFfmpegAsync(announce: true);
        if (!c.Complete) Show(L.T($"ffmpeg {c.Version} ist aktiv, ihm fehlen aber Encoder (Opus oder MP3).", $"ffmpeg {c.Version} is active but lacks encoders (Opus or MP3)."), InfoBarSeverity.Warning);
    }

    [RelayCommand]
    private Task RescanFfmpeg() => ResolveFfmpegAsync(announce: true);

    [RelayCommand]
    private async Task CheckFfmpegUpdate()
    {
        if (FfmpegUpdating || App.Demo is not null) return;
        FfmpegUpdateReady = false;
        FfmpegUpdateText = L.T("Suche …", "Checking …");
        try
        {
            var current = await BundledAsync();
            using var http = FfmpegSetup.CreateClient(App.VersionText);
            _ffmpegOffer = await FfmpegSetup.CheckAsync(http);
            if (_ffmpegOffer is null)
            {
                FfmpegUpdateText = L.T("Die Update-Quelle bietet gerade kein passendes Paket an.", "The update source currently offers no suitable package.");
                return;
            }
            FfmpegUpdateReady = FfmpegSetup.IsNewer(_ffmpegOffer, current?.Version);
            FfmpegUpdateText = FfmpegUpdateReady
                ? L.T($"Neue Fassung {_ffmpegOffer.Version} verfügbar (eingebaut: {current?.Version ?? "–"}). Vor dem Umstellen wird geprüft, ob sie alles kann.",
                      $"New version {_ffmpegOffer.Version} available (built-in: {current?.Version ?? "–"}). Before switching it is checked that it can do everything.")
                : L.T($"Aktuell (eingebaut {current?.Version ?? "–"}, neueste {_ffmpegOffer.Version}).", $"Up to date (built-in {current?.Version ?? "–"}, newest {_ffmpegOffer.Version}).");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            FfmpegUpdateText = L.T("Update-Quelle (GitHub) nicht erreichbar: ", "Update source (GitHub) not reachable: ") + ex.Message;
        }
    }

    [RelayCommand]
    private async Task InstallFfmpegUpdate()
    {
        if (_ffmpegOffer is null || FfmpegUpdating || FfmpegBusy()) return;
        if (!await Ask.YesAsync(L.T("ffmpeg aktualisieren?", "Update ffmpeg?"),
                L.T($"Lädt ffmpeg {_ffmpegOffer.Version} (etwa 100 MB) vom gyan.dev-Spiegel auf GitHub, prüft die Prüfsumme und ob alle Audio-Encoder da sind. Die bisherige Fassung bleibt für „Zurück“.",
                    $"Downloads ffmpeg {_ffmpegOffer.Version} (about 100 MB) from the gyan.dev mirror on GitHub, checks the checksum and that all audio encoders are there. The current version is kept for “Back”."),
                L.T("Laden und umstellen", "Download and switch"))) return;
        FfmpegUpdating = true;
        using var cts = new CancellationTokenSource();
        FfmpegUpdateText = L.T($"Lade ffmpeg {_ffmpegOffer.Version} …", $"Downloading ffmpeg {_ffmpegOffer.Version} …");
        var job = StartJob(L.T($"Aktualisiert ffmpeg auf {_ffmpegOffer.Version}", $"Updating ffmpeg to {_ffmpegOffer.Version}"), SymbolRegular.ArrowDownload24, cts.Cancel);
        try
        {
            using var http = FfmpegSetup.CreateClient(App.VersionText);
            var eta = new Eta();
            var version = _ffmpegOffer.Version;
            var folder = await FfmpegSetup.InstallAsync(http, _ffmpegOffer, Store.FfmpegUpdateFolder, new Progress<double>(p =>
            {
                // bis 90 % Download (etwa 100 MB), danach Prüfsumme, Entpacken und Probelauf
                FfmpegUpdateText = (p < 0.9 ? L.T($"Lade ffmpeg {version} · ", $"Downloading ffmpeg {version} · ") : L.T("Prüfe und entpacke · ", "Checking and unpacking · ")) + eta.Text(p);
                job.Update(p, p < 0.9 ? $"{p / 0.9 * 100:0} % " + L.T("geladen", "downloaded") : L.T("prüfen", "checking"),
                    p < 0.9 ? L.T("Download vom gyan.dev-Spiegel", "Download from the gyan.dev mirror") : L.T("Prüfsumme, Entpacken, Probelauf", "Checksum, unpacking, test run"));
            }), cts.Token);
            Settings.FfmpegPreviousDir = Settings.FfmpegUpdateDir;
            Settings.FfmpegUpdateDir = folder;
            SaveSettings();
            FfmpegSetup.Prune(Store.FfmpegUpdateFolder, Settings.FfmpegUpdateDir, Settings.FfmpegPreviousDir);
            FfmpegUpdateReady = false;
            FfmpegUpdateText = L.T($"Aktualisiert auf {_ffmpegOffer.Version}. „Zurück“ stellt die vorige Fassung wieder her.", $"Updated to {_ffmpegOffer.Version}. “Back” restores the previous version.");
            await ResolveFfmpegAsync(announce: true);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            FfmpegUpdateText = L.T("Abgebrochen, es bleibt die bisherige Fassung.", "Cancelled, the current version stays.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            FfmpegUpdateText = (ex is InvalidOperationException ? "" : L.T("Update fehlgeschlagen: ", "Update failed: ")) + ex.Message;
            Show(FfmpegUpdateText, InfoBarSeverity.Error);
        }
        finally
        {
            FfmpegUpdating = false;
            job.End();
        }
    }

    [RelayCommand]
    private async Task RollbackFfmpeg()
    {
        if (!CanFfmpegRollback || FfmpegBusy()) return;
        if (!await Ask.YesAsync(L.T("Zurück zur vorigen Fassung?", "Back to the previous version?"),
                L.T("Das eingebaute ffmpeg nimmt wieder die Fassung vor dem letzten Update (oder die im Programm enthaltene).", "The built-in ffmpeg goes back to the version before the last update (or the one included in the program)."),
                L.T("Zurückstellen", "Switch back"))) return;
        Settings.FfmpegUpdateDir = Directory.Exists(Settings.FfmpegPreviousDir) ? Settings.FfmpegPreviousDir : "";
        Settings.FfmpegPreviousDir = "";
        SaveSettings();
        FfmpegSetup.Prune(Store.FfmpegUpdateFolder, Settings.FfmpegUpdateDir);
        FfmpegUpdateText = L.T("Zurückgestellt.", "Switched back.");
        await ResolveFfmpegAsync(announce: true);
    }
}
