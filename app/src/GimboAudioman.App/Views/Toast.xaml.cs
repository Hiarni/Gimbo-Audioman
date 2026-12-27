using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using GimboAudioman.App.Controls;
using GimboAudioman.App.ViewModels;
using Wpf.Ui.Controls;

namespace GimboAudioman.App.Views;

/// <summary>Hinweiskarte unten rechts. Nimmt keinen Fokus, geht nach 9 s (nicht unter der Maus), höchstens drei übereinander.</summary>
public partial class Toast : Window
{
    /// <summary>Rand von <see cref="DialogWindow.Card"/> für den Schatten.</summary>
    private const double Shade = 24;

    private static readonly List<Toast> Shown = [];

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(9) };
    private bool _closing;

    /// <param name="open">Klick auf die Karte: Fenster nach vorn.</param>
    public Toast(Hint hint, Action open)
    {
        InitializeComponent();
        TitleText.Text = hint.Title;
        BodyText.Text = hint.Text;
        BodyText.Visibility = hint.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        TimeText.Text = App.Demo is null ? $"{DateTime.Now:HH:mm}" : "14:32";
        Ico.Tone = hint.Tone;
        Ico.Symbol = hint.Tone switch
        {
            UiTone.Ok => SymbolRegular.Checkmark24,
            UiTone.Warn => SymbolRegular.Warning24,
            UiTone.Error => SymbolRegular.DismissCircle24,
            _ => SymbolRegular.Info24,
        };
        Badge.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, UiTheme.FillKey(hint.Tone));
        foreach (var b in hint.Buttons)
        {
            var button = new Wpf.Ui.Controls.Button
            {
                Content = new System.Windows.Controls.TextBlock { Text = b.Text },
                Appearance = b.Primary ? ControlAppearance.Primary : ControlAppearance.Secondary,
                Margin = new Thickness(0, 0, 8, 0),
            };
            System.Windows.Automation.AutomationProperties.SetName(button, b.Text);
            button.Click += (_, _) =>
            {
                FadeOut();
                b.Run();
            };
            Buttons.Children.Add(button);
        }
        Buttons.Visibility = hint.Buttons.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        // die Karte mit getrenntem Schatten erst jetzt um den Inhalt legen
        Content = null;
        Content = DialogWindow.Card(Body, new Thickness(18, 16, 14, 16), 400);

        SourceInitialized += (_, _) =>
        {
            var h = new WindowInteropHelper(this).Handle;
            SetWindowLong(h, GwlExStyle, GetWindowLong(h, GwlExStyle) | WsExNoActivate | WsExToolWindow);
        };
        Loaded += (_, _) =>
        {
            Restack();
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
        };
        _timer.Tick += (_, _) => FadeOut();
        MouseEnter += (_, _) => _timer.Stop();
        MouseLeave += (_, _) =>
        {
            if (!_closing) _timer.Start();
        };
        MouseLeftButtonUp += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject d && IsInButton(d)) return;
            FadeOut();
            open();
        };
        Closed += (_, _) =>
        {
            _timer.Stop();
            Shown.Remove(this);
            Restack();
        };
    }

    public static void Show(Hint hint, Action open)
    {
        // eine schon ausblendende zählt nicht mehr
        if (Shown.Where(t => !t._closing).ToList() is { Count: >= 3 } full) full[0].FadeOut();
        var toast = new Toast(hint, open);
        Shown.Add(toast);
        toast.Show();
        toast._timer.Start();
    }

    /// <summary>Das Fenster ist wieder da, die Karten haben ausgedient.</summary>
    public static void CloseAll()
    {
        foreach (var t in Shown.ToList()) t.FadeOut();
    }

    private static bool IsInButton(DependencyObject d)
    {
        for (var p = d; p is not null and not Window; p = p is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(p) : LogicalTreeHelper.GetParent(p))
            if (p is ButtonBase) return true;
        return false;
    }

    private static void Restack()
    {
        var area = SystemParameters.WorkArea;
        // die Karte steht 14 vom Rand, ihr Schatten darf darüber hinausragen
        double bottom = area.Bottom - 14 + Shade;
        foreach (var t in Enumerable.Reverse(Shown).Where(t => t.IsLoaded))
        {
            t.Left = area.Right - t.ActualWidth - 14 + Shade;
            t.Top = bottom - t.ActualHeight;
            bottom = t.Top + 2 * Shade - 10;
        }
    }

    private void FadeOut()
    {
        if (_closing) return;
        _closing = true;
        _timer.Stop();
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(160));
        fade.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fade);
    }

    private void OnClose(object sender, RoutedEventArgs e) => FadeOut();

    private const int GwlExStyle = -20, WsExNoActivate = 0x08000000, WsExToolWindow = 0x00000080;
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr h, int index, int value);
}
