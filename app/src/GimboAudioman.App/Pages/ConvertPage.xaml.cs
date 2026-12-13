using System.Windows.Controls;

namespace GimboAudioman.App.Pages;

public partial class ConvertPage : Page
{
    public ConvertPage()
    {
        InitializeComponent();
        DataContext = App.Vm;
        Loaded += (_, _) => App.Vm.RefreshConvert();
    }
}
