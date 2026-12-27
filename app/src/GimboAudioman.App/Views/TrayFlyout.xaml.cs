using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using GimboAudioman.App.ViewModels;

namespace GimboAudioman.App.Views;

/// <summary>Kleine Karte am Infobereich: was läuft oder wie vollständig die Bibliothek ist. Schließt beim Klick daneben und mit Esc.</summary>
public partial class TrayFlyout : Window
{
    /// <summary>Rand von <see cref="DialogWindow.Card"/> für den Schatten; die Karte steht 12 vom Rand des Bildschirms.</summary>
    private const double Shade = 24, Gap = 12;

    private readonly Action<string?> _open;

    /// <summary>Ein Klick auf das Symbol, der die Karte gerade zugemacht hat, öffnet sie nicht gleich wieder.</summary>
    public DateTime HiddenAt { get; private set; }
    private bool _closing;

    /// <param name="open">Fenster zeigen, mit Seite oder ohne.</param>
    public TrayFlyout(MainViewModel vm, Action<string?> open)
    {
        InitializeComponent();
        _open = open;
        DataContext = vm;
        Content = null;
        Content = DialogWindow.Card(Body, new Thickness(20, 18, 20, 20), 330);
        Deactivated += (_, _) => Dismiss();
        PreviewKeyDown += (_, e) =>
        {
            // Alt+F4 blendet aus wie Escape: die Karte wird wieder gebraucht
            if (e.Key != Key.Escape && e.SystemKey != Key.F4) return;
            e.Handled = true;
            Dismiss();
        };
        Closing += (_, _) => _closing = true;
    }

    /// <summary>Zeigen am Rand des Arbeitsbereichs beim Mauszeiger (in Pixeln), dort wo die Taskleiste ist.</summary>
    public void ShowAt(System.Drawing.Point cursor)
    {
        var screen = System.Windows.Forms.Screen.FromPoint(cursor);
        System.Drawing.Rectangle work = screen.WorkingArea, bounds = screen.Bounds;
        // erst unsichtbar zeigen, damit Größe und DPI des Bildschirms bekannt sind; WPF rechnet Left/Top bei gemischter Skalierung falsch um
        Opacity = 0;
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        Move(hwnd, work.Left, work.Top);
        Show();
        UpdateLayout();
        var dpi = VisualTreeHelper.GetDpi(this);
        double w = ActualWidth * dpi.DpiScaleX, h = ActualHeight * dpi.DpiScaleY;
        // der Schatten darf über den Arbeitsbereich ragen
        double over = (Shade - Gap) * dpi.DpiScaleX;
        double left = work.Left - over, top = work.Top - over, right = work.Right + over - w, bottom = work.Bottom + over - h;

        double x = cursor.X - w / 2, y = work.Top > bounds.Top ? top : bottom;
        if (work.Right < bounds.Right) x = right;
        else if (work.Left > bounds.Left) x = left;
        Move(hwnd, (int)Math.Clamp(x, left, Math.Max(left, right)), (int)Math.Clamp(y, top, Math.Max(top, bottom)));
        Opacity = 1;
        Activate();
    }

    public void Dismiss()
    {
        if (!IsVisible || _closing) return;
        HiddenAt = DateTime.UtcNow;
        Hide();
    }

    private void OnOpen(object sender, RoutedEventArgs e)
    {
        var page = App.Vm.HasJob ? App.Vm.JobPage : null;
        Dismiss();
        _open(page);
    }

    private void OnFolder(object sender, RoutedEventArgs e)
    {
        Dismiss();
        _open("Library");
        App.Vm.OpenFolderCommand.Execute(null);
    }

    private static void Move(IntPtr hwnd, int x, int y) => SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, 0x0001 | 0x0004 | 0x0010); // NOSIZE, NOZORDER, NOACTIVATE

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
