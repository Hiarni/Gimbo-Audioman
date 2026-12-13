using System.Windows.Controls;

namespace GimboAudioman.App.Pages;

public partial class RenamePage : Page
{
    public RenamePage()
    {
        InitializeComponent();
        DataContext = App.Vm;
        Loaded += (_, _) => App.Vm.RefreshRename();
    }
}
