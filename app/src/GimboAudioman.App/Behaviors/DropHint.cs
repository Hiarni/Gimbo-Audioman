using System.Windows;

namespace GimboAudioman.App.Behaviors;

/// <summary>Setzt <c>IsDragOver</c>, solange Dateien über der Seite schweben; der Stil „DropOverlay“ bindet daran.</summary>
public static class DropHint
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(DropHint), new PropertyMetadata(false, OnEnabled));

    public static readonly DependencyProperty IsDragOverProperty = DependencyProperty.RegisterAttached(
        "IsDragOver", typeof(bool), typeof(DropHint), new PropertyMetadata(false));

    public static bool GetEnabled(DependencyObject d) => (bool)d.GetValue(EnabledProperty);
    public static void SetEnabled(DependencyObject d, bool value) => d.SetValue(EnabledProperty, value);
    public static bool GetIsDragOver(DependencyObject d) => (bool)d.GetValue(IsDragOverProperty);
    public static void SetIsDragOver(DependencyObject d, bool value) => d.SetValue(IsDragOverProperty, value);

    private static void OnEnabled(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement el || !(bool)e.NewValue) return;
        el.PreviewDragEnter += OnOver;
        el.PreviewDragOver += OnOver;
        // beim Wechsel zwischen inneren Elementen folgt sofort wieder „betreten“; eine brauchbare Mausposition gibt es hier nicht (Esc)
        el.PreviewDragLeave += (_, _) => el.SetValue(IsDragOverProperty, false);
        el.AddHandler(DragDrop.PreviewDropEvent, new DragEventHandler((_, _) => el.SetValue(IsDragOverProperty, false)), handledEventsToo: true);
    }

    // schon hier annehmen: Textfelder lehnen Dateien sonst ab
    private static void OnOver(object sender, DragEventArgs e)
    {
        var files = e.Data.GetDataPresent(DataFormats.FileDrop);
        ((DependencyObject)sender).SetValue(IsDragOverProperty, files);
        if (!files) return;
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
    }
}
