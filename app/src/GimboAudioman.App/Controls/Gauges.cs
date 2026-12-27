using System.Windows;
using System.Windows.Media;

namespace GimboAudioman.App.Controls;

/// <summary>Fortschrittsring 0–100, unten offen; den Inhalt in der Mitte setzt die Seite per Grid darüber.</summary>
public sealed class RingGauge : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(double), typeof(RingGauge), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(nameof(Thickness), typeof(double), typeof(RingGauge), new FrameworkPropertyMetadata(15d, FrameworkPropertyMetadataOptions.AffectsRender));

    // Winkel ab oben im Uhrzeigersinn
    private const double Start = 225, Sweep = 270;

    public RingGauge()
    {
        Loaded += (_, _) => { ThemeBrushes.Changed -= InvalidateVisual; ThemeBrushes.Changed += InvalidateVisual; };
        Unloaded += (_, _) => ThemeBrushes.Changed -= InvalidateVisual;
    }

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        var size = Math.Min(ActualWidth, ActualHeight);
        var t = Thickness;
        var r = (size - t) / 2 - t * 0.6; // Platz für das Leuchten
        if (r <= 0) return;
        var c = new Point(ActualWidth / 2, ActualHeight / 2);
        dc.DrawGeometry(null, Pen(Design.Brush("Track"), t), Arc(c, r, Start, Start + Sweep));
        // Teilstriche nur bei großen Ringen, in kleinen kreuzen sie sich in der Mitte
        for (var i = 0; i <= 10 && r - t / 2 - 14 > 40; i++)
        {
            var a = Start + Sweep * i / 10;
            dc.DrawLine(Pen(Design.Brush("Track"), 1.2), On(c, r - t / 2 - 6, a), On(c, r - t / 2 - (i % 5 == 0 ? 14 : 10), a));
        }
        var v = double.IsNaN(Value) ? 0 : Math.Clamp(Value, 0, 100) / 100;
        if (v <= 0.001) return;
        var arc = Arc(c, r, Start, Start + Sweep * v);
        Color from = Design.Color("Accent"), to = Design.Color("AccentHi");
        dc.DrawGeometry(null, Pen(new SolidColorBrush(Contrast.WithAlpha(from, 0.1)), t * 2.2), arc);
        dc.DrawGeometry(null, Pen(new LinearGradientBrush(from, to, new Point(0, 1), new Point(1, 0)), t), arc);
        dc.DrawEllipse(Design.Brush("Bg2"), null, On(c, r, Start + Sweep * v), t * 0.26, t * 0.26);
    }

    private static Pen Pen(Brush brush, double thickness)
    {
        var p = new Pen(brush, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        p.Freeze();
        return p;
    }

    private static Point On(Point c, double r, double deg)
    {
        var a = (deg - 90) * Math.PI / 180;
        return new Point(c.X + r * Math.Cos(a), c.Y + r * Math.Sin(a));
    }

    private static Geometry Arc(Point c, double r, double fromDeg, double toDeg)
    {
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(On(c, r, fromDeg), false, false);
            ctx.ArcTo(On(c, r, toDeg), new Size(r, r), 0, toDeg - fromDeg > 180, SweepDirection.Clockwise, true, false);
        }
        g.Freeze();
        return g;
    }
}
