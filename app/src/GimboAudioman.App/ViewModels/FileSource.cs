using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Util;

namespace GimboAudioman.App.ViewModels;

/// <summary>Eigene Auswahl von Ordnern und Dateien für Umbenennen und Konvertieren.</summary>
/// <param name="remembered">Zuletzt Geöffnetes, das gleich noch eingelesen wird: was vorher dazukommt, ersetzt es sonst.</param>
public sealed partial class FileSource(MainViewModel vm, List<string> remembered, Action<List<string>> remember) : ObservableObject
{
    private readonly List<string> _paths = [.. remembered];
    private bool _filledOnce;

    public ObservableCollection<TrackRow> Rows { get; } = [];

    /// <summary>Grundlage für Umbenennen und die Ordnerstruktur beim Konvertieren: der gewählte Ordner oder der gemeinsame Ordner der Dateien.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(Details))]
    private string _root = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    private bool _busy;

    /// <summary>Nach jedem Einlesen: die Seite plant neu.</summary>
    public event Action? Changed;

    /// <summary>Ein Haken hat sich geändert: nur die Zahlen neu.</summary>
    public event Action? CheckedChanged;

    private bool _bulk;

    /// <summary>Kopf-Haken „alle“: an, aus oder gemischt (null).</summary>
    public bool? AllChecked
    {
        get => Rows.Count == 0 ? false : Rows.All(r => r.IsChecked) ? true : Rows.Any(r => r.IsChecked) ? null : false;
        set
        {
            _bulk = true;
            foreach (var r in Rows) r.IsChecked = value ?? false;
            _bulk = false;
            Checked();
        }
    }

    public string CheckedText => Rows.Count == 0 ? "" : L.T($"{Rows.Count(r => r.IsChecked)} von {Rows.Count} markiert", $"{Rows.Count(r => r.IsChecked)} of {Rows.Count} marked");

    private void OnRowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TrackRow.IsChecked) && !_bulk) Checked();
    }

    private void Checked()
    {
        OnPropertyChanged(nameof(AllChecked));
        OnPropertyChanged(nameof(CheckedText));
        CheckedChanged?.Invoke();
    }

    private void Add(TrackRow r)
    {
        r.PropertyChanged += OnRowChanged;
        Rows.Add(r);
    }

    public bool IsEmpty => Rows.Count == 0;

    public string Title => Busy ? L.T("Liest ein …", "Reading …")
        : Rows.Count == 0 ? L.T("Ordner oder Dateien wählen, hierher ziehen oder aus der Bibliothek übernehmen", "Choose or drop folders or files, or take them from the library")
        : L.T($"{Rows.Count} Titel", $"{Rows.Count} tracks");

    public string Details => _paths.Count == 0 ? L.T("Nichts gewählt.", "Nothing chosen.")
        : string.Join(" · ", _paths.Take(4)) + (_paths.Count > 4 ? L.T($" und {_paths.Count - 4} weitere", $" and {_paths.Count - 4} more") : "");

    [RelayCommand]
    private async Task AddFolder()
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog
        {
            Title = L.T("Ordner mit Musik wählen", "Choose a music folder"),
            Multiselect = true,
            InitialDirectory = Directory.Exists(Root) ? Root : Directory.Exists(vm.Settings.LastFolder) ? vm.Settings.LastFolder : "",
        };
        if (dlg.ShowDialog() == true) await LoadAsync(dlg.FolderNames, add: false);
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
        if (dlg.ShowDialog() == true) await LoadAsync(dlg.FileNames, add: true);
    }

    [RelayCommand]
    public async Task Refresh()
    {
        if (_paths.Count > 0) await LoadAsync(_paths.ToList(), add: false);
    }

    [RelayCommand]
    private void Clear()
    {
        _paths.Clear();
        Rows.Clear();
        Root = "";
        remember([]);
        vm.SaveSettings();
        Done();
    }

    /// <summary>Die Auswahl der Bibliothek übernehmen, ohne Auswahl alles Geladene.</summary>
    [RelayCommand]
    public async Task FromLibrary()
    {
        if (vm.Selected.Count > 0) await LoadAsync(vm.Selected.Select(r => r.Info.Path).ToList(), add: false);
        else if (vm.LoadedPaths.Count > 0) await LoadAsync(vm.LoadedPaths, add: false);
        else if (vm.Tracks.Count > 0) await LoadAsync(vm.Tracks.Select(r => r.Info.Path).ToList(), add: false);
    }

    /// <summary>Beim ersten Öffnen der Seite: leer, aber die Bibliothek hat etwas, dann das nehmen.</summary>
    public async Task FillOnceAsync()
    {
        if (_filledOnce || !IsEmpty || _paths.Count > 0 || vm.Writing) return;
        _filledOnce = true;
        if (vm.Tracks.Count > 0) await FromLibrary();
    }

    /// <summary>Demodaten (Bildschirmfotos): Zeilen direkt setzen.</summary>
    public void Set(IEnumerable<TrackRow> rows, string root)
    {
        _filledOnce = true;
        Rows.Clear();
        foreach (var r in rows) Add(new TrackRow(r.Info, r.Error));
        _paths.Clear();
        _paths.Add(root);
        Root = root;
        Done();
    }

    public async Task LoadAsync(IReadOnlyList<string> paths, bool add, bool restoring = false)
    {
        TrackRow[] added = [];
        if (Busy || paths.Count == 0 || vm.Writing && vm.Waiting()) return;
        _filledOnce = true;
        Busy = true;
        try
        {
            var (rows, unreadable) = await MainViewModel.ReadAsync(paths);
            if (!add)
            {
                _paths.Clear();
                Rows.Clear();
            }
            var seen = _paths.ToHashSet(StringComparer.OrdinalIgnoreCase);
            _paths.AddRange(paths.Where(seen.Add));
            var known = Rows.Select(r => r.Info.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            added = [.. rows.Where(r => r.Error is null && known.Add(r.Info.Path))];
            foreach (var r in added) Add(r);
            // abgesteckte Laufwerke bleiben gemerkt, zählen hier aber nicht
            var chosen = _paths.ToList();
            var folder = await Task.Run(() => chosen.Where(p => Directory.Exists(p) || File.Exists(p)).ToList() is [var only] && Directory.Exists(only) ? only : null);
            Root = folder ?? (Rows.Count > 0 ? MainViewModel.CommonFolder(Rows.Select(r => r.Info.Path)) : "");
            if (!restoring || rows.Length > 0) vm.ReportRead(rows.Length, unreadable);
            if (App.Demo is null && !restoring)
            {
                remember([.. _paths]);
                vm.SaveSettings();
            }
        }
        finally
        {
            Busy = false;
            Done();
        }
        // neu Geladenes gleich taggen, danach plant die Seite mit den neuen Tags
        if (added.Length > 0 && vm.Settings.AutoTagOnLoad && !restoring && App.Demo is null) await vm.AutoTagAsync(added);
    }

    /// <summary>Nach Umbenennen oder Rückgängig: Pfade nachziehen, ausgewählte Pfade ebenso.</summary>
    public void Moved(IReadOnlyDictionary<string, string> map)
    {
        MainViewModel.DropOverwritten(Rows, map);
        foreach (var r in Rows)
            if (map.TryGetValue(r.Info.Path, out var to)) r.Info = r.Info with { Path = to };
        for (var i = 0; i < _paths.Count; i++)
            if (map.TryGetValue(_paths[i], out var to)) _paths[i] = to;
        if (App.Demo is null) remember([.. _paths]);
        OnPropertyChanged(nameof(Details));
    }

    private void Done()
    {
        OnPropertyChanged(nameof(AllChecked));
        OnPropertyChanged(nameof(CheckedText));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Details));
        Changed?.Invoke();
    }
}
