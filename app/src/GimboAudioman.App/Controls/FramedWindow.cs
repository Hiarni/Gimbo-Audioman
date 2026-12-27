using System.Windows;

namespace GimboAudioman.App.Controls;

/// <summary>Zweites Fenster (Online suchen, Änderungen prüfen) mit derselben Titelleiste wie das Hauptfenster; Aussehen im Stil in Styles.xaml.</summary>
public class FramedWindow : Window
{
    public FramedWindow()
    {
        SetResourceReference(StyleProperty, typeof(FramedWindow));
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        CommandBindings.Add(new(SystemCommands.CloseWindowCommand, (_, _) => Close()));
        CommandBindings.Add(new(SystemCommands.MaximizeWindowCommand, (_, _) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized));
    }
}
