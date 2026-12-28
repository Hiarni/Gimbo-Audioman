using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Rename;
using GimboAudioman.Core.Settings;
using GimboAudioman.Core.Util;
using GimboAudioman.App.Controls;

namespace GimboAudioman.App.ViewModels;

/// <summary>Ein Ansichtsmodell für alle Seiten: geladene Titel, Auswahl, Tags, Umbenennen, Konvertieren, Einstellungen.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    public SettingsStore Store { get; }
    public AppSettings Settings { get; }

    public ObservableCollection<TrackRow> Tracks { get; } = [];

    /// <summary>Laufende Vorgänge; jede Seite zeigt sie als Fortschrittskarte, die Taskleiste den ersten.</summary>
    public ObservableCollection<Job> Jobs { get; } = [];

    public System.Windows.Shell.TaskbarItemProgressState TaskbarState =>
        Jobs.Count > 0 ? System.Windows.Shell.TaskbarItemProgressState.Normal : System.Windows.Shell.TaskbarItemProgressState.None;

    public double TaskbarValue => Jobs.FirstOrDefault()?.Value ?? 0;

    /// <param name="cancel">Ohne: der Vorgang schreibt in Dateien und lässt sich nicht abbrechen.</param>
    public Job StartJob(string title, Wpf.Ui.Controls.SymbolRegular icon, Action? cancel = null)
    {
        // Reinhören hält die Datei offen
        if (cancel is null && Playing) StopPlay();
        return Job.Start(Jobs, title, icon, cancel);
    }

    /// <summary>Ein Vorgang nach dem anderen, da alle auf dieselben Dateien zugreifen; läuft schon etwas: Hinweis und true.</summary>
    public bool Waiting()
    {
        if (Idle) return false;
        Show(Jobs.FirstOrDefault() is { } j ? L.T($"Bitte warten, bis „{j.Title}“ fertig ist.", $"Please wait until “{j.Title}” is done.")
             : Online ? L.T("Bitte warten, bis die Online-Suche fertig ist.", "Please wait until the online search is done.")
             : L.T("Bitte warten, bis die Dateien eingelesen sind.", "Please wait until the files have been read."), UiTone.Warn);
        return true;
    }

    /// <summary>Alles Abbrechbare abbrechen und kurz auf das Ende warten.</summary>
    public async Task CancelJobsAsync()
    {
        foreach (var j in Jobs.Where(j => j.CanCancel).ToList()) j.CancelCommand.Execute(null);
        for (var i = 0; i < 100 && !Idle; i++) await Task.Delay(100);
    }

    private bool Idle => Jobs.Count == 0 && !Online && !Busy && !RenameSource.Busy && !ConvertSource.Busy;

    /// <summary>Gerade werden Dateien geschrieben oder verschoben (nicht abbrechbar): Einlesen fände gesperrte Dateien und alte Pfade.</summary>
    public bool Writing => Jobs.Any(j => !j.CanCancel);
    public ICollectionView TracksView { get; }

    /// <summary>Zuletzt geladener Ordner: Grundlage für Umbenennen und die Ordnerstruktur beim Konvertieren.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    private string _root = "";

    [ObservableProperty]
    private string _search = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    private bool _busy;

    [ObservableProperty]
    private string _notice = "";

    [ObservableProperty]
    private UiTone _noticeTone = UiTone.Info;

    [ObservableProperty]
    private bool _noticeOpen;

    private readonly DispatcherTimer _noticeTimer = new();
    private readonly DispatcherTimer _countsTimer = new() { Interval = TimeSpan.FromMilliseconds(300) };

    private void CountsLater()
    {
        _countsTimer.Stop();
        _countsTimer.Start();
    }

    public MainViewModel(SettingsStore store, AppSettings settings)
    {
        Store = store;
        Settings = settings;
        TracksView = CollectionViewSource.GetDefaultView(Tracks);
        TracksView.Filter = o => o is TrackRow r && r.Matches(Search.Trim()) && FilterOk(r);
        // Zähler der Filter gebündelt neu rechnen: beim Laden kommt jede Zeile einzeln
        _countsTimer.Tick += (_, _) =>
        {
            _countsTimer.Stop();
            UpdateCounts();
            if (LibFilter != "All") TracksView.Refresh();
        };
        Jobs.CollectionChanged += (_, e) =>
        {
            foreach (Job j in e.NewItems ?? Array.Empty<Job>())
                j.PropertyChanged += (_, p) => { if (p.PropertyName == nameof(Job.Value)) OnPropertyChanged(nameof(TaskbarValue)); };
            OnPropertyChanged(nameof(TaskbarState));
            OnPropertyChanged(nameof(TaskbarValue));
            OnPropertyChanged(nameof(MainJob));
            OnPropertyChanged(nameof(HasJob));
            OnPropertyChanged(nameof(ShowHome));
            OnPropertyChanged(nameof(ShowEmpty));
        };
        Tracks.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(Summary));
            OnPropertyChanged(nameof(HasTracks));
            OnPropertyChanged(nameof(ShowHome));
            OnPropertyChanged(nameof(ShowEmpty));
            CountsLater();
        };
        _noticeTimer.Tick += (_, _) =>
        {
            _noticeTimer.Stop();
            NoticeOpen = false;
        };
        RenameSource = new FileSource(this, settings.ReopenLast ? settings.RenamePaths : [], p => Settings.RenamePaths = p);
        ConvertSource = new FileSource(this, settings.ReopenLast ? settings.ConvertPaths : [], p => Settings.ConvertPaths = p);
        RenameSource.Changed += RefreshRename;
        ConvertSource.Changed += () =>
        {
            if (Converting) _convertAgain = true;
            RefreshConvert();
        };
        RenameSource.CheckedChanged += UpdateRenameSummary;
        ConvertSource.CheckedChanged += UpdateConvertSummary;
        _target = settings.Target;
        _renamePattern = settings.RenamePattern == Renamer.DefaultPattern ? Renamer.Localize(Renamer.DefaultPattern) : settings.RenamePattern;
        // gleich merken: was vor dem Wiederherstellen dazukommt, ersetzt die gemerkten Ordner sonst
        if (settings.ReopenLast) LoadedPaths = [.. settings.LibraryPaths];
        LoadTemplates();
        RefreshRecent();
        CanUndoRename = Core.Rename.Renamer.LoadJournal(store.RenameJournal) is not null;
    }

    public bool HasTracks => Tracks.Count > 0;

    public string Summary => Busy ? L.T("Lädt …", "Loading …")
        : Tracks.Count == 0 ? L.T("Ordner oder Dateien laden oder hierher ziehen.", "Load or drop a folder or files.")
        : $"{(Root.Length > 0 ? Root + " · " : "")}{L.T($"{Tracks.Count} Titel", $"{Tracks.Count} tracks")}"
          + (UntaggedCount > 0 ? L.T($" · {UntaggedCount} unvollständig", $" · {UntaggedCount} incomplete") : "");

    partial void OnSearchChanged(string value) => TracksView.Refresh();

    /// <summary>Meldung unten im Fenster: schließt sich nach 10 s, Fehler nach 20 s.</summary>
    /// <param name="sticky">Bleibt stehen, bis die nächste Meldung kommt (Fortschritt).</param>
    public void Show(string text, UiTone severity = UiTone.Info, bool sticky = false)
    {
        Notice = text;
        NoticeTone = severity;
        NoticeOpen = true;
        _noticeTimer.Stop();
        if (sticky) return;
        _noticeTimer.Interval = TimeSpan.FromSeconds(severity == UiTone.Error ? 20 : 10);
        _noticeTimer.Start();
    }

    public void SaveSettings()
    {
        if (!Store.TrySave(Settings)) Show(L.T("Einstellungen nicht gespeichert: ", "Settings not saved: ") + Store.LastSaveError, UiTone.Error);
    }

    [RelayCommand]
    private async Task OpenFolder()
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog
        {
            Title = L.T("Ordner mit Musik wählen", "Choose a music folder"),
            InitialDirectory = Directory.Exists(Settings.LastFolder) ? Settings.LastFolder : Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
        };
        if (dlg.ShowDialog() == true) await LoadAsync([dlg.FolderName], replace: true);
    }

    [RelayCommand]
    private async Task AddFiles()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = L.T("Musikdateien hinzufügen", "Add music files"),
            Multiselect = true,
            Filter = L.T("Musik", "Music") + "|" + string.Join(";", Codecs.Extensions.Select(e => "*" + e)),
        };
        if (dlg.ShowDialog() == true) await LoadAsync(dlg.FileNames, replace: false);
    }

    [RelayCommand]
    private async Task Reload()
    {
        if (LoadedPaths.Count > 0) await LoadAsync(LoadedPaths, replace: true);
    }

    /// <summary>Was in der Bibliothek geladen wurde: gewählte Ordner und einzelne Dateien.</summary>
    public IReadOnlyList<string> LoadedPaths { get; private set; } = [];

    /// <summary>Lädt Ordner (mit Unterordnern) und Dateien. Ein einzelner Ordner wird zur Grundlage fürs Umbenennen.</summary>
    public async Task LoadAsync(IReadOnlyList<string> paths, bool replace, bool restoring = false)
    {
        if (Busy || Writing && Waiting()) return;
        // beim Aktualisieren bleiben die Eingaben stehen (KeepSelection), sonst wären sie weg
        if (replace && !restoring && !paths.SequenceEqual(LoadedPaths, StringComparer.OrdinalIgnoreCase) && !await MayDiscardAsync() || Busy) return;
        Busy = true;
        TrackRow[] added = [];
        try
        {
            var folders = await Task.Run(() => paths.Where(Directory.Exists).ToList());
            var (rows, unreadable) = await ReadAsync(paths);
            // vorher merken: beim Leeren meldet die Liste „nichts markiert“ und die Eingaben sind weg
            var (marked, typed) = (Selected, Fields.Where(f => f.Changed).Select(f => (Field: f, f.Text)).ToList());
            // Laufwerk weg oder Dateien verschoben: „leer“ heißt nicht gelöscht, die Eingaben hätten kein Ziel mehr
            if (replace && marked.Count > 0 && typed.Count > 0)
            {
                var found = rows.Select(r => r.Info.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (!marked.Any(r => found.Contains(r.Info.Path)))
                {
                    Show(!paths.SequenceEqual(LoadedPaths, StringComparer.OrdinalIgnoreCase)
                        ? L.T("Nicht geladen: Du hast inzwischen Tags geändert. Erst speichern oder verwerfen.", "Not loaded: you have changed tags in the meantime. Save or discard them first.")
                        : L.T("Nicht neu geladen: Die markierten Titel sind gerade nicht erreichbar, deine Eingaben wären weg. Laufwerk wieder verbinden oder die Eingaben verwerfen.",
                        "Not reloaded: the marked tracks cannot be reached right now and your entries would be lost. Reconnect the drive or discard the entries."), UiTone.Warn);
                    return;
                }
            }
            if (replace) Tracks.Clear();
            var known = Tracks.Select(t => t.Info.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var r in rows.Where(r => known.Add(r.Info.Path))) Tracks.Add(r);
            if (replace)
            {
                TrackRow.ForgetThumbs();
                KeepSelection(marked, typed);
            }
            if (restoring) LoadedPaths = [.. paths];
            else
            {
                Settings.LibraryPaths = replace ? [.. paths] : [.. LoadedPaths.Union(paths, StringComparer.OrdinalIgnoreCase)];
                LoadedPaths = [.. Settings.LibraryPaths];
                SaveSettings();
            }
            if (folders.Count == 1 && (replace || Root.Length == 0))
            {
                Root = folders[0];
                Settings.LastFolder = folders[0];
                Remember(folders[0]);
                SaveSettings();
            }
            else if (replace)
            {
                Root = Tracks.Count > 0 ? CommonFolder(Tracks.Select(t => t.Info.Path)) : "";
            }
            if (!restoring || rows.Length > 0) ReportRead(rows.Length, unreadable);
            added = rows;
        }
        finally
        {
            Busy = false;
            OnPropertyChanged(nameof(Summary));
        }
        if (added.Length > 0 && Settings.AutoTagOnLoad && !restoring && App.Demo is null) _ = AutoTagAsync(added);
    }

    /// <summary>Nach dem Neuladen: die Auswahl auf die neuen Zeilen übertragen; was nicht mehr geladen ist, fällt heraus.</summary>
    private void KeepSelection(IReadOnlyCollection<TrackRow> marked, IEnumerable<(TagField Field, string Text)> typed)
    {
        if (marked.Count == 0) return;
        var rows = Tracks.ToDictionary(t => t.Info.Path, StringComparer.OrdinalIgnoreCase);
        var now = marked.Select(r => rows.GetValueOrDefault(r.Info.Path)).OfType<TrackRow>().ToList();
        SetSelection(now);
        // getippte, noch nicht gespeicherte Eingaben bleiben, auch wenn einer der Titel inzwischen fehlt
        if (now.Count > 0)
            foreach (var (field, text) in typed) field.Text = text;
        // sonst blendet der Filter die neuen Zeilen noch aus und die Auswahl wäre weg
        if (LibFilter == "Duplicates")
        {
            MarkDuplicates();
            TracksView.Refresh();
        }
        SelectionKept?.Invoke();
    }

    /// <summary>Die Auswahl kam nicht aus der Liste: sie soll dieselben Zeilen markieren.</summary>
    public event Action? SelectionKept;

    /// <summary>Ordner (mit Unterordnern) und Dateien einlesen, sortiert nach Pfad; Zahl der unlesbaren Dateien dazu.</summary>
    public static Task<(TrackRow[] Rows, int Unreadable)> ReadAsync(IReadOnlyList<string> paths) => Task.Run(() =>
    {
        var files = paths.Where(File.Exists).Where(Codecs.IsAudio)
            .Concat(paths.Where(Directory.Exists).SelectMany(SafeEnumerate))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(f => f, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var list = new TrackRow[files.Count];
        Parallel.For(0, files.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var info = TagIo.TryRead(files[i], out var err);
            list[i] = new TrackRow(info, err);
        });
        return (list, list.Count(r => r.Error is not null));
    });

    public void ReportRead(int rows, int unreadable)
    {
        if (rows == 0) Show(L.T("Keine Musikdateien gefunden.", "No music files found."), UiTone.Warn);
        else if (unreadable > 0) Show(L.T($"{unreadable} Dateien ließen sich nicht lesen (beschädigt oder unbekanntes Format).", $"{unreadable} files could not be read (damaged or unknown format)."), UiTone.Warn);
    }

    private static IEnumerable<string> SafeEnumerate(string dir)
    {
        var opts = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.System };
        foreach (var f in Directory.EnumerateFiles(dir, "*", opts))
        {
            if (!IsGimboTemp(f))
            {
                if (Codecs.IsAudio(f)) yield return f;
                continue;
            }
            // Zwischendatei vom Speichern (Lied.mp3.gimbo-xxxxxxxx.tmp) oder Umwandeln (Lied.gimbo-xxxxxxxx.opus): nie laden.
            // Ist sie älter als eine Stunde, blieb sie nach einem Absturz liegen und wird weggeräumt; jüngere schreibt gerade jemand.
            // Beide Zeiten: eine frische Kopie beim Speichern trägt das alte Änderungsdatum des Lieds, aber ein neues Erstelldatum.
            var old = DateTime.UtcNow.AddHours(-1);
            try { if (File.GetLastWriteTimeUtc(f) < old && File.GetCreationTimeUtc(f) < old && !TagIo.IsOnlyCopy(f)) File.Delete(f); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    internal static bool IsGimboTemp(string path) => GimboTemp().IsMatch(Path.GetFileName(path));

    [System.Text.RegularExpressions.GeneratedRegex(@"\.gimbo-[0-9a-f]{8}\.[A-Za-z0-9]+$")]
    private static partial System.Text.RegularExpressions.Regex GimboTemp();

    public static string CommonFolder(IEnumerable<string> files)
    {
        var dirs = files.Select(f => Path.GetDirectoryName(f) ?? "").ToList();
        var common = dirs[0];
        foreach (var d in dirs)
            while (common.Length > 0 && !(d + "\\").StartsWith(common.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
                common = Path.GetDirectoryName(common) ?? "";
        return common;
    }

    /// <summary>Datei neu lesen; dieselbe Datei in Bibliothek, Umbenennen und Konvertieren gleich mit, damit alle Listen stimmen.</summary>
    private void Refresh(TrackRow row, string? newPath = null)
    {
        var old = row.Info.Path;
        var info = TagIo.TryRead(newPath ?? old, out var err);
        foreach (var r in Tracks.Concat(RenameSource.Rows).Concat(ConvertSource.Rows).Append(row)
                     .Where(r => string.Equals(r.Info.Path, old, StringComparison.OrdinalIgnoreCase)))
        {
            r.Info = info;
            r.Error = err;
        }
        CountsLater();
    }

    /// <summary>Viele Dateien im Hintergrund neu lesen, dann alle Listen in einem Durchgang abgleichen (je Zeile über <see cref="Refresh"/> hinge die Oberfläche bei tausenden).</summary>
    private async Task RefreshAsync(IReadOnlyCollection<TrackRow> rows)
    {
        var paths = rows.Select(r => r.Info.Path).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var read = await Task.Run(() => paths.ToDictionary(p => p, p => (Info: TagIo.TryRead(p, out var e), Err: e), StringComparer.OrdinalIgnoreCase));
        foreach (var r in Tracks.Concat(RenameSource.Rows).Concat(ConvertSource.Rows).Concat(rows))
            if (read.TryGetValue(r.Info.Path, out var x))
            {
                r.Info = x.Info;
                r.Error = x.Err;
            }
        CountsLater();
    }
}
