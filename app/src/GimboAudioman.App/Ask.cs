using System.Windows;
using System.Windows.Controls;
using GimboAudioman.Core.Util;

namespace GimboAudioman.App;

/// <summary>Rückfrage vor Schritten, die Dateien ändern („Wirklich …?“), im Stil von WPF-UI.</summary>
public static class Ask
{
    public static async Task<bool> YesAsync(string title, string text, string yes)
    {
        if (App.Demo is not null) return false;
        var box = new Wpf.Ui.Controls.MessageBox
        {
            Title = title,
            Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 460 },
            PrimaryButtonText = yes,
            CloseButtonText = L.T("Abbrechen", "Cancel"),
            Owner = Application.Current.MainWindow is { IsVisible: true } w ? w : null,
        };
        return await box.ShowDialogAsync() == Wpf.Ui.Controls.MessageBoxResult.Primary;
    }
}
