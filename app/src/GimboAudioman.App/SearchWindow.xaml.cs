using System.Windows;
using GimboAudioman.App.Controls;
using GimboAudioman.App.ViewModels;

namespace GimboAudioman.App;

/// <summary>Online suchen und zuordnen (<see cref="SearchViewModel"/>); OK heißt: weiter zum Prüffenster.</summary>
public partial class SearchWindow : FramedWindow
{
    public SearchWindow(SearchViewModel vm, bool searchNow = true)
    {
        InitializeComponent();
        DialogSize.Remember(this, "Search", 1440, 900);
        DataContext = vm;
        if (searchNow) Loaded += (_, _) => vm.SearchCommand.Execute(null);
    }

    private void OnOk(object sender, RoutedEventArgs e) => DialogResult = true;

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;
}
