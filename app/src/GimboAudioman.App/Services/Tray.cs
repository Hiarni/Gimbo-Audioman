using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;
using GimboAudioman.App.ViewModels;
using GimboAudioman.App.Views;
using GimboAudioman.Core.Util;
using Wpf.Ui.Controls;
using Forms = System.Windows.Forms;
using MenuItem = System.Windows.Controls.MenuItem;
using TextBlock = System.Windows.Controls.TextBlock;

namespace GimboAudioman.App.Services;

/// <summary>Symbol im Infobereich: Klick zeigt die Karte, Doppelklick das Fenster, Rechtsklick das Menü.</summary>
public sealed class Tray : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly MainViewModel _vm;
    private readonly Action<string?> _open;
    private readonly Action _exit;
    private TrayFlyout? _card;
    private ContextMenu? _menu;
    private DateTime _lastDouble;

    /// <param name="open">Fenster zeigen, mit Seite oder ohne.</param>
    public Tray(MainViewModel vm, Action<string?> open, Action exit)
    {
        (_vm, _open, _exit) = (vm, open, exit);
        using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/GimboAudioman.ico")).Stream;
        _icon = new Forms.NotifyIcon { Icon = new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize) };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) ToggleCard();
            else if (e.Button == Forms.MouseButtons.Right) ShowMenu();
        };
        _icon.MouseDoubleClick += (_, e) =>
        {
            if (e.Button != Forms.MouseButtons.Left) return;
            _lastDouble = DateTime.UtcNow;
            _card?.Dismiss();
            _open(null);
        };
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(MainViewModel.TaskbarValue) or nameof(MainViewModel.TaskbarState) or nameof(MainViewModel.MainJob)) UpdateText();
        };
        UpdateText();
    }

    public bool Visible
    {
        get => _icon.Visible;
        set
        {
            _icon.Visible = value;
            if (!value) _card?.Dismiss();
        }
    }

    private void UpdateText()
    {
        var t = "Gimbo Audioman" + (_vm.MainJob is { } job ? " · " + string.Join(" · ", new[] { job.Title, job.Count, job.Percent }.Where(p => p.Length > 0)) : "");
        // Windows erlaubt 127 Zeichen; nur bei Änderung setzen
        t = t.Length > 127 ? t[..127] : t;
        if (_icon.Text != t) _icon.Text = t;
    }

    private void ToggleCard()
    {
        var cursor = Forms.Cursor.Position;
        // der erste Klick eines Doppelklicks soll die Karte nicht kurz aufblitzen lassen; volle Wartezeit machte jeden einfachen Klick träge
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Forms.SystemInformation.DoubleClickTime * 0.6) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if ((DateTime.UtcNow - _lastDouble).TotalMilliseconds < Forms.SystemInformation.DoubleClickTime * 2) return;
            if (_card is { IsVisible: true }) _card.Dismiss();
            // hat genau dieser Klick die Karte gerade geschlossen (Fokus verloren), nicht wieder öffnen
            else if (_card is null || (DateTime.UtcNow - _card.HiddenAt).TotalMilliseconds >= 400 + timer.Interval.TotalMilliseconds) ShowCard(cursor);
        };
        timer.Start();
    }

    private void ShowCard(System.Drawing.Point at)
    {
        if (!_icon.Visible) return;
        if (_card is null)
        {
            _card = new TrayFlyout(_vm, _open);
            _card.Closed += (_, _) => _card = null;
        }
        _card.ShowAt(at);
        SetForegroundWindow(new WindowInteropHelper(_card).Handle);
    }

    private void ShowMenu()
    {
        _card?.Dismiss();
        if (_menu is { IsOpen: true }) _menu.IsOpen = false;
        var menu = BuildMenu(_vm, _open, _exit);
        menu.Placement = PlacementMode.MousePoint;
        menu.Closed += (_, _) =>
        {
            if (_menu == menu) _menu = null;
        };
        _menu = menu;
        menu.IsOpen = true;
        // Ohne Vordergrund schließt das Menü nicht, wenn man daneben klickt, und Pfeiltasten und Esc gehen nicht.
        if (PresentationSource.FromVisual(menu) is HwndSource source) SetForegroundWindow(source.Handle);
    }

    internal static ContextMenu BuildMenu(MainViewModel vm, Action<string?> open, Action exit)
    {
        var menu = new ContextMenu { MinWidth = 270 };
        void Add(string text, SymbolRegular symbol, Action click, string? brush = null, bool bold = false)
        {
            var item = new MenuItem { Header = text.Replace("_", "__"), Icon = Icon(symbol, brush), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal };
            item.Click += (_, _) => click();
            menu.Items.Add(item);
        }

        menu.Items.Add(StatusItem(vm));
        menu.Items.Add(new Separator());
        Add(L.T("Gimbo Audioman öffnen", "Open Gimbo Audioman"), SymbolRegular.WindowNew24, () => open(null), bold: true);
        menu.Items.Add(new Separator());
        Add(L.T("Bibliothek", "Library"), SymbolRegular.Library24, () => open("Library"));
        Add(L.T("Umbenennen", "Rename"), SymbolRegular.Rename24, () => open("Rename"));
        Add(L.T("Konvertieren", "Convert"), SymbolRegular.ArrowSwap24, () => open("Convert"));
        Add(L.T("Einstellungen", "Settings"), SymbolRegular.Settings24, () => open("Settings"));
        menu.Items.Add(new Separator());
        if (vm.MainJob is { CanCancel: true, Cancelling: false } job)
            Add(vm.Converting ? L.T("Umwandeln abbrechen", "Cancel converting") : L.T("Vorgang abbrechen", "Cancel this run"), SymbolRegular.Dismiss24, () => job.CancelCommand.Execute(null), "Ui.Error");
        Add(L.T("Beenden", "Exit"), SymbolRegular.Power24, exit);
        return menu;
    }

    /// <summary>Oberste Zeile: Stand in Worten, nicht anklickbar.</summary>
    private static MenuItem StatusItem(MainViewModel vm)
    {
        var job = vm.MainJob;
        var title = new TextBlock { Text = job?.Title ?? L.T("Bereit", "Ready"), MaxWidth = 260, TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = FontWeights.SemiBold };
        var line = new TextBlock
        {
            Text = job is not null ? string.Join(" · ", new[] { job.Count, job.Percent }.Where(p => p.Length > 0))
                : vm.HasTracks ? L.T($"{vm.TrackCountText} Titel · {vm.CompleteText} vollständig", $"{vm.TrackCountText} tracks · {vm.CompleteText} complete") : L.T("keine Musik geladen", "no music loaded"),
            FontSize = 12, Margin = new Thickness(0, 2, 0, 0),
        };
        line.SetResourceReference(TextBlock.ForegroundProperty, "Text2");
        var panel = new StackPanel { Margin = new Thickness(0, 2, 0, 2) };
        panel.Children.Add(title);
        panel.Children.Add(line);
        return new MenuItem { Header = panel, Icon = Icon(job?.Icon ?? SymbolRegular.CheckmarkCircle24, job is null ? "Ui.Ok" : "Ui.Info"), Focusable = false, IsHitTestVisible = false };
    }

    private static SymbolIcon Icon(SymbolRegular symbol, string? brush)
    {
        var icon = new SymbolIcon { Symbol = symbol, FontSize = 16 };
        icon.SetResourceReference(IconElement.ForegroundProperty, brush ?? "Text2");
        return icon;
    }

    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);

    public void Dispose()
    {
        if (_menu is not null) _menu.IsOpen = false;
        _card?.Close();
        _icon.Visible = false;
        _icon.Dispose();
    }
}
