using System.Windows.Controls;

namespace GimboAudioman.App.Pages;

public partial class SettingsPage : UserControl
{
    public SettingsPage()
    {
        InitializeComponent();
        DataContext = App.Vm;
    }
}
