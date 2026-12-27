using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Wpf.Ui.Controls;

namespace GimboAudioman.App.Controls;

/// <summary>Symbol in der Farbe eines Tons (siehe <see cref="UiTheme"/>); neutral = grau wie Nebentext.</summary>
public sealed class UiIcon : Border
{
    public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register(nameof(Symbol), typeof(SymbolRegular), typeof(UiIcon),
        new PropertyMetadata(SymbolRegular.Empty, (d, _) => ((UiIcon)d).Update()));

    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(nameof(Tone), typeof(UiTone), typeof(UiIcon),
        new PropertyMetadata(UiTone.Neutral, (d, _) => ((UiIcon)d).Update()));

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(nameof(Size), typeof(double), typeof(UiIcon),
        new PropertyMetadata(20d, (d, _) => ((UiIcon)d).Update()));

    private readonly SymbolIcon _icon = new();

    public UiIcon()
    {
        Child = _icon;
        VerticalAlignment = VerticalAlignment.Center;
        Focusable = false;
        Update();
    }

    public SymbolRegular Symbol { get => (SymbolRegular)GetValue(SymbolProperty); set => SetValue(SymbolProperty, value); }

    public UiTone Tone { get => (UiTone)GetValue(ToneProperty); set => SetValue(ToneProperty, value); }

    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    private void Update()
    {
        _icon.Symbol = Symbol;
        _icon.FontSize = Size;
        _icon.SetResourceReference(IconElement.ForegroundProperty, Tone == UiTone.Neutral ? "Text2" : UiTheme.Key(Tone));
    }
}

/// <summary>Kleines farbiges Abzeichen mit kurzem Text in Großbuchstaben, z. B. „SICHER“, „VORHANDEN“; ohne Text ausgeblendet.</summary>
public sealed class UiChip : Border
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(UiChip),
        new PropertyMetadata("", (d, _) => ((UiChip)d).Update()));

    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(nameof(Tone), typeof(UiTone), typeof(UiChip),
        new PropertyMetadata(UiTone.Neutral, (d, _) => ((UiChip)d).Update()));

    // Ohne Text unsichtbar, sonst wie von der Seite vorgegeben (auch per Bindung).
    static UiChip() => VisibilityProperty.OverrideMetadata(typeof(UiChip), new PropertyMetadata { CoerceValueCallback = (d, v) => string.IsNullOrEmpty(((UiChip)d).Text) ? Visibility.Collapsed : v });

    private readonly System.Windows.Controls.TextBlock _text = new() { FontSize = 11, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };

    public UiChip()
    {
        Padding = new Thickness(7, 2, 7, 2);
        CornerRadius = new CornerRadius(5);
        VerticalAlignment = VerticalAlignment.Center;
        HorizontalAlignment = HorizontalAlignment.Left;
        SnapsToDevicePixels = true;
        _text.SetResourceReference(System.Windows.Controls.TextBlock.FontFamilyProperty, "NumFont");
        Child = _text;
        Update();
    }

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    public UiTone Tone { get => (UiTone)GetValue(ToneProperty); set => SetValue(ToneProperty, value); }

    private void Update()
    {
        _text.Text = Text?.ToUpperInvariant();
        CoerceValue(VisibilityProperty);
        SetResourceReference(BackgroundProperty, UiTheme.FillKey(Tone));
        _text.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, UiTheme.Key(Tone));
    }
}

/// <summary>Seitenkopf: kleine Zeile, Titel, Unterzeile; der Inhalt (z. B. Knöpfe) steht rechts.</summary>
public sealed class UiPageHeader : ContentControl
{
    public static readonly DependencyProperty KickerProperty = DependencyProperty.Register(nameof(Kicker), typeof(string), typeof(UiPageHeader), new PropertyMetadata(""));
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(UiPageHeader), new PropertyMetadata(""));
    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(UiPageHeader), new PropertyMetadata(""));

    public string Kicker { get => (string)GetValue(KickerProperty); set => SetValue(KickerProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Subtitle { get => (string)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
}

/// <summary>Farbiger Punkt im Ton, z. B. in Filter-Chips.</summary>
public sealed class UiDot : Border
{
    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(nameof(Tone), typeof(UiTone), typeof(UiDot),
        new PropertyMetadata(UiTone.Neutral, (d, _) => ((UiDot)d).Update()));

    public UiDot()
    {
        Width = 8;
        Height = 8;
        CornerRadius = new CornerRadius(4);
        VerticalAlignment = VerticalAlignment.Center;
        Update();
    }

    public UiTone Tone { get => (UiTone)GetValue(ToneProperty); set => SetValue(ToneProperty, value); }

    private void Update() => SetResourceReference(BackgroundProperty, UiTheme.Key(Tone));
}
