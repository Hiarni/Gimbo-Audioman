using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GimboAudioman.App.ViewModels;

namespace GimboAudioman.App.Controls;

public partial class SourceBar : UserControl
{
    public SourceBar() => InitializeComponent();

    /// <summary>Für die ganze Seite: abgelegte Ordner/Dateien ersetzen die Auswahl, mit Strg kommen sie dazu.</summary>
    public static void DropOn(FileSource source, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } paths) return;
        e.Handled = true;
        _ = source.LoadAsync(paths, add: (e.KeyStates & DragDropKeyStates.ControlKey) != 0);
    }
}
