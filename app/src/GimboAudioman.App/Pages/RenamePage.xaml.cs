using System.Windows;
using System.Windows.Controls;
using GimboAudioman.App.Controls;

namespace GimboAudioman.App.Pages;

public partial class RenamePage : UserControl
{
    public RenamePage()
    {
        InitializeComponent();
        DataContext = App.Vm;
        Loaded += async (_, _) =>
        {
            App.Vm.RefreshRename();
            await App.Vm.RenameSource.FillOnceAsync();
        };
    }

    private void OnDrop(object sender, DragEventArgs e) => SourceBar.DropOn(App.Vm.RenameSource, e);
}
