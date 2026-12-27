using System.Windows;
using System.Windows.Controls;
using GimboAudioman.App.ViewModels;

namespace GimboAudioman.App.Pages;

public partial class LibraryPage : Page
{
    public LibraryPage()
    {
        InitializeComponent();
        DataContext = App.Vm;
        // Auswahl beim Zurückkommen wiederherstellen (die Seite wird bei jedem Besuch neu gebaut).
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
            App.Vm.SelectionKept -= MarkSelected;
            App.Vm.SelectionKept += MarkSelected;
        };
        Unloaded += (_, _) => App.Vm.SelectionKept -= MarkSelected;
    }

    /// <summary>Ohne SetSelection je Zeile (das las jedes Mal das Cover und setzte ungespeicherte Eingaben zurück).</summary>
    private void MarkSelected()
    {
        _restoring = true;
        foreach (var r in App.Vm.Selected) List.SelectedItems.Add(r);
        _restoring = false;
        AllBox.IsChecked = List.SelectedItems.Count == 0 ? false : List.SelectedItems.Count == List.Items.Count ? true : null;
    }

    private bool _restoring;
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
    }

    /// <summary>Klick auf einen Spaltenkopf: aufsteigend, absteigend, wieder Lade-Reihenfolge.</summary>
    private void OnHeaderClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not GridViewColumnHeader { Column: { } col } || !_sortKey.TryGetValue(col, out var key)) return;
        if (App.Vm.LibFilter == "Duplicates") App.Vm.LibFilter = "All";
        App.Vm.SortBy(key);
        ShowSort();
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
        if (!IsLoaded || _restoring) return;
        App.Vm.SetSelection(List.SelectedItems.Cast<TrackRow>());
    }

    private void OnAllClick(object sender, RoutedEventArgs e)
    {
        if (List.SelectedItems.Count == List.Items.Count) List.UnselectAll();
        else List.SelectAll();
    }

    private async void OnDrop(object sender, DragEventArgs e)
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

    public void ShowTools() => Pane.ScrollToEnd();

    /// <summary>Für den Bildschirmfoto-Modus.</summary>
    public void Select(int from, int count)
    {
        List.SelectedItems.Clear();
        foreach (var r in App.Vm.Tracks.Skip(from).Take(count)) List.SelectedItems.Add(r);
    }
}
