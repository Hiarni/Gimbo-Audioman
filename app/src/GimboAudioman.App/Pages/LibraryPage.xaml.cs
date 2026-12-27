using System.Windows;
using System.Windows.Controls;
using GimboAudioman.App.Behaviors;
using GimboAudioman.App.ViewModels;

namespace GimboAudioman.App.Pages;

public partial class LibraryPage : UserControl
{
    public LibraryPage()
    {
        InitializeComponent();
        DataContext = App.Vm;
        PaneColumn.Width = new GridLength(App.Vm.Settings.TagPaneWidth);
        _sortKey = new()
        {
            [ColCover] = "Cover", [ColTitle] = "Title", [ColArtist] = "Artist", [ColAlbum] = "Album", [ColNr] = "Nr",
            [ColYear] = "Year", [ColGenre] = "Genre", [ColFormat] = "Format", [ColQuality] = "Quality",
        };
        foreach (var col in _sortKey.Keys) _header[col] = col.Header as string ?? "";
        _optional = [(ColCover, ColCoverItem, () => App.Vm.Settings.ShowCoverColumn, v => App.Vm.Settings.ShowCoverColumn = v),
                     (ColYear, ColYearItem, () => App.Vm.Settings.ShowYearColumn, v => App.Vm.Settings.ShowYearColumn = v),
                     (ColGenre, ColGenreItem, () => App.Vm.Settings.ShowGenreColumn, v => App.Vm.Settings.ShowGenreColumn = v)];
        ApplyColumns();
        ShowSort();
        Loaded += (_, _) =>
        {
            App.Vm.RefreshRecent();
            MarkSelected();
        };
        // die Seite bleibt bestehen und folgt der Bibliothek auch, während eine andere offen ist
        App.Vm.SelectionKept += MarkSelected;
        App.Vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(App.Vm.SortColumn)) ShowSort();
            // wieder eingeblendete Titel sind noch ausgewählt, solange Eingaben warten
            if (e.PropertyName is nameof(App.Vm.Search) or nameof(App.Vm.LibFilter) && App.Vm.HasChanges) MarkSelected();
        };
    }

    /// <summary>Ohne SetSelection je Zeile (das las jedes Mal das Cover und setzte ungespeicherte Eingaben zurück).</summary>
    private void MarkSelected()
    {
        _restoring = true;
        List.SelectedItems.Clear();
        var marked = App.Vm.Selected.ToHashSet();
        var rows = List.Items.Cast<TrackRow>().Where(marked.Contains).ToList();
        if (rows.Count > 0 && rows.Count == List.Items.Count) List.SelectAll();
        else foreach (var r in rows) List.SelectedItems.Add(r);
        _restoring = false;
        // ein Filter hat markierte Titel ausgeblendet, während die Seite zu war; getippte Eingaben halten sie fest
        if (IsLoaded && rows.Count < marked.Count && !App.Vm.HasChanges) App.Vm.SetSelection(rows);
        AllBox.IsChecked = List.SelectedItems.Count == 0 ? false : List.SelectedItems.Count == List.Items.Count ? true : null;
    }

    private bool _restoring, _asking;
    private readonly Dictionary<GridViewColumn, string> _sortKey;
    private readonly Dictionary<GridViewColumn, string> _header = [];
    private readonly (GridViewColumn Col, MenuItem Item, Func<bool> Get, Action<bool> Set)[] _optional;

    /// <summary>Zusatzspalten aus den Einstellungen: ausgeblendete werden aus der Liste genommen, die Reihenfolge bleibt.</summary>
    private void ApplyColumns()
    {
        var view = (GridView)List.View;
        foreach (var (col, item, get, _) in _optional)
        {
            item.IsChecked = get();
            if (!get()) view.Columns.Remove(col);
        }
    }

    private void OnColumnToggle(object sender, RoutedEventArgs e)
    {
        var (col, item, _, set) = _optional.First(o => o.Item == sender);
        set(item.IsChecked);
        App.Vm.SaveSettings();
        var view = (GridView)List.View;
        if (!item.IsChecked) view.Columns.Remove(col);
        else if (!view.Columns.Contains(col))
        {
            // an ihren festen Platz: hinter alle sichtbaren Spalten, die in der Grundordnung davor stehen
            var order = _sortKey.Keys.ToList();
            var at = view.Columns.TakeWhile(c => !_sortKey.ContainsKey(c) || order.IndexOf(c) < order.IndexOf(col)).Count();
            view.Columns.Insert(at, col);
        }
        StarColumns.Fit(List);
    }

    /// <summary>Klick auf einen Spaltenkopf: aufsteigend, absteigend, wieder Lade-Reihenfolge.</summary>
    private void OnHeaderClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not GridViewColumnHeader { Column: { } col } || !_sortKey.TryGetValue(col, out var key)) return;
        if (App.Vm.LibFilter == "Duplicates") App.Vm.LibFilter = "All";
        App.Vm.SortBy(key);
    }

    /// <summary>Pfeil am sortierten Spaltenkopf.</summary>
    private void ShowSort()
    {
        var now = App.Vm.SortColumn;
        foreach (var (col, key) in _sortKey)
            col.Header = _header[col] + (now == key ? " ↑" : now == "-" + key ? " ↓" : "");
    }

    private void OnPaneResized(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
    {
        App.Vm.Settings.TagPaneWidth = Math.Round(PaneColumn.ActualWidth);
        App.Vm.SaveSettings();
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var n = List.SelectedItems.Count;
        AllBox.IsChecked = n == 0 ? false : n == List.Items.Count ? true : null;
        if (_restoring || !IsLoaded) return;
        var wanted = List.SelectedItems.Cast<TrackRow>().ToList();
        // getippte Tags gingen mit der Auswahl verloren; verschwundene Zeilen (neu geladen) überträgt KeepSelection
        if (App.Vm.HasChanges && App.Demo is null && App.Vm.Selected.ToHashSet().IsSubsetOf(App.Vm.Tracks))
        {
            if (App.Vm.Selected.ToHashSet().SetEquals(wanted)) return;
            // Suche oder Filter haben den Titel nur ausgeblendet: Auswahl und Eingaben bleiben
            if (e.AddedItems.Count == 0 && !e.RemovedItems.Cast<object>().Any(List.Items.Contains)) return;
            _ = AskFirstAsync(wanted);
            return;
        }
        App.Vm.SetSelection(wanted);
    }

    /// <summary>Erst die alte Auswahl zurück, dann fragen; bei „Verwerfen“ oder nach dem Speichern gilt die neue.</summary>
    private async Task AskFirstAsync(List<TrackRow> wanted)
    {
        MarkSelected();
        if (_asking) return;
        _asking = true;
        try
        {
            if (!await App.Vm.MayDiscardAsync()) return;
            var paths = wanted.Select(r => r.Info.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            App.Vm.SetSelection(App.Vm.Tracks.Where(t => paths.Contains(t.Info.Path)));
            MarkSelected();
        }
        finally { _asking = false; }
    }

    private void OnAllClick(object sender, RoutedEventArgs e)
    {
        if (List.SelectedItems.Count == List.Items.Count) List.UnselectAll();
        else List.SelectAll();
    }

    private async void OnDrop(object sender, DragEventArgs e) => await DropOn(e);

    /// <summary>Ein einzelner Ordner ersetzt die Bibliothek, alles andere kommt dazu.</summary>
    internal static async Task DropOn(DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } paths) return;
        e.Handled = true;
        await App.Vm.LoadAsync(paths, replace: paths.Length == 1 && Directory.Exists(paths[0]));
    }

    /// <summary>Für den Bildschirmfoto-Modus: eine Zeile markieren, Werkzeuge ins Bild holen.</summary>
    public void SelectPath(string path)
    {
        foreach (var r in App.Vm.Tracks.Where(t => t.Info.Path == path)) List.SelectedItems.Add(r);
    }

    public void ShowTools(bool show)
    {
        if (show) Pane.ScrollToEnd();
        else Pane.ScrollToHome();
    }

    /// <summary>Für den Bildschirmfoto-Modus.</summary>
    public void Select(int from, int count)
    {
        List.SelectedItems.Clear();
        foreach (var r in App.Vm.Tracks.Skip(from).Take(count)) List.SelectedItems.Add(r);
    }
}
