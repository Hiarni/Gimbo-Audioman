using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using GimboAudioman.App.Controls;
using GimboAudioman.Core.Util;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;

namespace GimboAudioman.App;

/// <summary>Rückfragen und kleine Eingaben als eigene Karte ohne Fensterrahmen.</summary>
public static class Ask
{
    /// <param name="danger">Löscht oder bricht ab: der Knopf ist rot, Enter wählt das gefahrlose „Abbrechen“.</param>
    public static async Task<bool> YesAsync(string title, string text, string yes, string? no = null, bool danger = false) =>
        await ShowAsync(title, Text(text), danger ? UiTone.Error : UiTone.Accent,
            danger ? [new(no ?? CancelText, 0, Primary: true, Cancel: true, Default: true), new(yes, 1, Danger: true)]
                   : [new(no ?? CancelText, 0, Cancel: true), new(yes, 1, Primary: true, Default: true)]) == 1;

    /// <summary>Drei Wege (Zurück, Verwerfen, Speichern …): Nummer des Knopfs. Escape und der erste Knopf sind 0, der letzte ist der Hauptknopf.</summary>
    public static Task<int> ChooseAsync(string title, string text, string back, string discard, string go) =>
        ShowAsync(title, Text(text), UiTone.Warn, [new(back, 0, Cancel: true), new(discard, 1, Danger: true), new(go, 2, Primary: true, Default: true)]);

    /// <summary>Einen Text erfragen (z. B. den Namen einer Vorlage). null bei Abbrechen oder leerem Text.</summary>
    public static async Task<string?> TextAsync(string title, string label, string initial, string ok)
    {
        var input = new Wpf.Ui.Controls.TextBox { Text = initial, Margin = new Thickness(0, 10, 0, 0) };
        AutomationProperties.SetName(input, label);
        input.Loaded += (_, _) =>
        {
            input.Focus();
            input.SelectAll();
        };
        var panel = new StackPanel();
        panel.Children.Add(Text(label));
        panel.Children.Add(input);
        return await FormAsync(title, panel, ok, 470) && input.Text.Trim() is { Length: > 0 } text ? text : null;
    }

    /// <summary>Eigener Inhalt (Eingaben, Auswahl, Vorschau) mit Bestätigen und Abbrechen.</summary>
    public static async Task<bool> FormAsync(string title, UIElement content, string ok, double width = 560) =>
        await ShowAsync(title, content, UiTone.Accent, [new(CancelText, 0, Cancel: true), new(ok, 1, Primary: true, Default: true)], width) == 1;

    /// <summary>Bildschirmfotos: bekommt das Fenster statt es zu zeigen.</summary>
    internal static Action<Window>? Capture { get; set; }

    private static string CancelText => L.T("Abbrechen", "Cancel");

    private static TextBlock Text(string text)
    {
        var t = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 14, LineHeight = 21 };
        t.SetResourceReference(TextBlock.ForegroundProperty, "Text2");
        return t;
    }

    private static async Task<int> ShowAsync(string title, UIElement content, UiTone tone, IReadOnlyList<DialogButton> buttons, double width = 470)
    {
        if (App.Demo is not null)
        {
            if (Capture is not null) Capture(new DialogWindow(title, content, tone, buttons, width));
            return 0;
        }
        // erst zurück zum Aufrufer: aus „Closing“ heraus ließe sich das Fenster danach nicht mehr schließen
        await Dispatcher.Yield(DispatcherPriority.Normal);
        var window = new DialogWindow(title, content, tone, buttons, width);
        var app = Application.Current;
        window.Owner = app.Windows.OfType<Window>().FirstOrDefault(w => w is { IsActive: true, IsVisible: true } and not DialogWindow and not Views.Toast and not Views.TrayFlyout)
                       ?? (app.MainWindow is { IsVisible: true } main ? main : null);
        window.WindowStartupLocation = window.Owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        window.ShowInTaskbar = window.Owner is null;
        window.ShowDialog();
        return window.Picked;
    }
}

internal sealed record DialogButton(string Text, int Result, bool Primary = false, bool Cancel = false, bool Default = false, bool Danger = false);

/// <summary>Karte mit Überschrift, Inhalt und Knöpfen; am Rand verschiebbar.</summary>
internal sealed class DialogWindow : Window
{
    /// <summary>Nummer des gedrückten Knopfs, 0 ohne Wahl.</summary>
    public int Picked { get; private set; }

    public DialogWindow(string title, UIElement content, UiTone tone, IReadOnlyList<DialogButton> buttons, double width)
    {
        Title = title;
        Icon = Application.Current.MainWindow?.Icon;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        UseLayoutRounding = true;
        FontSize = 13;
        SetResourceReference(FontFamilyProperty, "UiFont");
        SetResourceReference(ForegroundProperty, "Text1");

        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(new UiDot { Tone = tone, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(Styled("GIMBO AUDIOMAN", "Caps"));

        var heading = Styled(title, "H2");
        heading.TextWrapping = TextWrapping.Wrap;
        heading.Margin = new Thickness(0, 0, 0, 10);
        var body = new StackPanel();
        body.Children.Add(heading);
        body.Children.Add(content);
        // Lange Texte rollen, statt über den Bildschirm hinauszuwachsen.
        var scroll = new ScrollViewer
        {
            Content = body,
            Margin = new Thickness(0, 14, 0, 0),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            MaxHeight = Math.Max(200, SystemParameters.WorkArea.Height * 0.7),
            Focusable = false,
        };
        RenderOptions.SetClearTypeHint(body, ClearTypeHint.Enabled);

        var row = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        Wpf.Ui.Controls.Button? first = null;
        foreach (var button in buttons)
        {
            // Als TextBlock, damit ein Unterstrich im Text nicht als Zugriffstaste verschluckt wird.
            var b = new Wpf.Ui.Controls.Button
            {
                Content = new TextBlock { Text = button.Text },
                MinWidth = 90,
                Margin = new Thickness(10, 8, 0, 0),
                IsCancel = button.Cancel,
                IsDefault = button.Default,
                Appearance = button.Primary ? ControlAppearance.Primary : button.Danger ? ControlAppearance.Danger : ControlAppearance.Secondary,
            };
            AutomationProperties.SetName(b, button.Text);
            b.Click += (_, _) =>
            {
                Picked = button.Result;
                if (IsVisible) DialogResult = true;
            };
            if (button.Default) first = b;
            row.Children.Add(b);
        }

        var root = new StackPanel();
        root.Children.Add(head);
        root.Children.Add(scroll);
        root.Children.Add(row);
        Content = Card(root, new Thickness(28, 26, 28, 22), width);
        MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        Loaded += (_, _) => { if (content is not Panel) first?.Focus(); };
    }

    private static TextBlock Styled(string text, string style)
    {
        var t = new TextBlock { Text = text };
        t.SetResourceReference(StyleProperty, style);
        return t;
    }

    /// <summary>Schwebende Karte mit Schatten. Der Schatten liegt als eigene Fläche darunter: auf der Karte selbst nähme er der Schrift die Kantenglättung.</summary>
    internal static Grid Card(UIElement content, Thickness padding, double width)
    {
        var shade = new Border { CornerRadius = new CornerRadius(16), Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 0, Opacity = Design.IsLight ? 0.28 : 0.55, Color = Colors.Black } };
        shade.SetResourceReference(Border.BackgroundProperty, "Bg2");
        var card = new Border { Width = width, Padding = padding, CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1), Child = content };
        card.SetResourceReference(Border.BackgroundProperty, "Bg2");
        card.SetResourceReference(Border.BorderBrushProperty, "Stroke2");
        RenderOptions.SetClearTypeHint(card, ClearTypeHint.Enabled);
        return new Grid { Margin = new Thickness(24), Children = { shade, card } };
    }
}
