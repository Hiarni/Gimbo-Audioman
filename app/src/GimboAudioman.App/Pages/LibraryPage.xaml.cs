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
        Loaded += (_, _) =>
        {
            foreach (var r in App.Vm.Selected) List.SelectedItems.Add(r);
        };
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
        if (!IsLoaded) return;
        App.Vm.SetSelection(List.SelectedItems.Cast<TrackRow>());
    }

    private void OnAllClick(object sender, RoutedEventArgs e)
    {
        if (List.SelectedItems.Count == List.Items.Count) List.UnselectAll();
        else List.SelectAll();
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && paths.Length > 0)
            await App.Vm.LoadAsync(paths, replace: paths.Length == 1 && Directory.Exists(paths[0]));
    }

    /// <summary>Für den Bildschirmfoto-Modus.</summary>
    public void Select(int from, int count)
    {
        List.SelectedItems.Clear();
        foreach (var r in App.Vm.Tracks.Skip(from).Take(count)) List.SelectedItems.Add(r);
    }
}
