using System.Windows;
using System.Windows.Controls;
using GimboAudioman.App.Controls;

namespace GimboAudioman.App.Pages;

public partial class ConvertPage : UserControl
{
    public ConvertPage()
    {
        InitializeComponent();
        DataContext = App.Vm;
        Loaded += async (_, _) =>
        {
            // die Ergebnisse des letzten Laufs bleiben stehen
            if (!App.Vm.ConvertRan) App.Vm.RefreshConvert();
            await App.Vm.ConvertSource.FillOnceAsync();
        };
    }

    private void OnDrop(object sender, DragEventArgs e) => SourceBar.DropOn(App.Vm.ConvertSource, e);
}
