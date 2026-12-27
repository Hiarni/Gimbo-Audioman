using System.Windows;
using System.Windows.Controls;

namespace GimboAudioman.App.Pages;

/// <summary>Überblick: wie vollständig die Bibliothek ist, was läuft, und die Wege von hier.</summary>
public partial class StartPage : UserControl
{
    public StartPage()
    {
        InitializeComponent();
        DataContext = App.Vm;
        Loaded += (_, _) => App.Vm.RefreshRecent();
    }

    private async void OnDrop(object sender, DragEventArgs e) => await LibraryPage.DropOn(e);
}
