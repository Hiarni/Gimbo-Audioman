using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GimboAudioman.App.Behaviors;

/// <summary>Spalten einer Liste, die sich den freien Platz teilen: <c>b:StarColumns.Weight="1.4"</c> an der Spalte, <c>b:StarColumns.Enabled="True"</c> an der Liste.</summary>
public static class StarColumns
{
    /// <summary>Platz für Rand der Zeile und Rollbalken; schmaler als <see cref="Min"/> wird keine Spalte, dann rollt die Liste seitlich.</summary>
    private const double Reserve = 34, Min = 90;

    public static readonly DependencyProperty WeightProperty = DependencyProperty.RegisterAttached("Weight", typeof(double), typeof(StarColumns), new PropertyMetadata(0d));

    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached("Enabled", typeof(bool), typeof(StarColumns), new PropertyMetadata(false, (d, e) =>
    {
        if (d is not ListView list || e.NewValue is not true) return;
        list.Loaded += (_, _) =>
        {
            Fit(list);
            HideCorner(list);
        };
        list.SizeChanged += (_, s) => { if (s.WidthChanged) Fit(list); };
    }));

    // Die Vorlage der Liste malt zwischen den Rollbalken einen festen weißen Winkel, im dunklen Design fällt er auf.
    private static void HideCorner(DependencyObject d)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++)
        {
            var c = VisualTreeHelper.GetChild(d, i);
            if (c is Rectangle { Fill: SolidColorBrush { Color: var color } } r && color == Colors.White && (r.Width == 1 || r.Height == 1)) r.Visibility = Visibility.Collapsed;
            else if (c is not ListViewItem) HideCorner(c);
        }
    }

    public static double GetWeight(DependencyObject d) => (double)d.GetValue(WeightProperty);
    public static void SetWeight(DependencyObject d, double value) => d.SetValue(WeightProperty, value);
    public static bool GetEnabled(DependencyObject d) => (bool)d.GetValue(EnabledProperty);
    public static void SetEnabled(DependencyObject d, bool value) => d.SetValue(EnabledProperty, value);

    /// <summary>Neu verteilen, auch nach dem Ein- oder Ausblenden einer Spalte.</summary>
    public static void Fit(ListView list)
    {
        if (list.View is not GridView view || list.ActualWidth <= 0) return;
        var stars = view.Columns.Where(c => GetWeight(c) > 0).ToList();
        var free = list.ActualWidth - Reserve - view.Columns.Except(stars).Sum(c => c.Width);
        var weights = stars.Sum(GetWeight);
        foreach (var c in stars) c.Width = Math.Max(Min, Math.Floor(free * GetWeight(c) / weights));
    }
}
