using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using GimboAudioman.App.Pages;
using GimboAudioman.App.ViewModels;
using GimboAudioman.Core.Util;
using Wpf.Ui.Controls;
using Forms = System.Windows.Forms;
using MenuItem = System.Windows.Controls.MenuItem;

namespace GimboAudioman.App.Services;

/// <summary>
/// Symbol im Infobereich (nach Gimbo Bench): Klick öffnet das Fenster, Rechtsklick ein Menü im Stil des Programms,
/// beim Überfahren der Zustand.
/// </summary>
public sealed class Tray : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly MainViewModel _vm;
    private readonly Action _open;
    private readonly Action<Type> _openPage;
    private readonly Action _exit;
    private ContextMenu? _menu;

    public Tray(MainViewModel vm, Action open, Action<Type> openPage, Action exit)
    {
        _vm = vm;
        _open = open;
        _openPage = openPage;
        _exit = exit;
        var stream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/GimboAudioman.ico"))?.Stream;
        _icon = new Forms.NotifyIcon
        {
            Icon = stream != null ? new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize) : System.Drawing.SystemIcons.Application,
            Text = "Gimbo Audioman",
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) _open();
            else if (e.Button == Forms.MouseButtons.Right) ShowMenu();
        };
        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(MainViewModel.ProgressText) or nameof(MainViewModel.Converting)) SetStatus();
        };
    }

    public bool Visible
    {
        get => _icon.Visible;
        set => _icon.Visible = value;
    }

    private string Status => _vm.Converting
        ? L.T("Wandelt um", "Converting") + (_vm.ProgressText.Length > 0 ? ": " + _vm.ProgressText : " …")
        : L.T("Bereit", "Ready");

    private void SetStatus()
    {
        var t = "Gimbo Audioman · " + Status;
        _icon.Text = t.Length > 127 ? t[..127] : t;
    }

    public void Balloon(string title, string text)
    {
        if (_icon.Visible) _icon.ShowBalloonTip(5000, title, text, Forms.ToolTipIcon.None);
    }

    private void ShowMenu()
    {
        if (_menu?.IsOpen == true) _menu.IsOpen = false;
        var menu = BuildMenu();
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

    private ContextMenu BuildMenu()
    {
        var menu = new ContextMenu { MinWidth = 250 };
        var status = new MenuItem
        {
            Header = Status,
            Icon = Icon(_vm.Converting ? SymbolRegular.ArrowSync24 : SymbolRegular.CheckmarkCircle24, _vm.Converting ? "Ui.Info" : "Ui.Ok"),
            Focusable = false,
            IsHitTestVisible = false,
        };
        menu.Items.Add(status);
        menu.Items.Add(new Separator());
        var open = Item(L.T("Gimbo Audioman öffnen", "Open Gimbo Audioman"), SymbolRegular.WindowNew24, _open);
        open.FontWeight = FontWeights.SemiBold;
        menu.Items.Add(open);
        menu.Items.Add(Item(L.T("Bibliothek", "Library"), SymbolRegular.Library24, () => _openPage(typeof(LibraryPage))));
        menu.Items.Add(Item(L.T("Umbenennen", "Rename"), SymbolRegular.Rename24, () => _openPage(typeof(RenamePage))));
        menu.Items.Add(Item(L.T("Konvertieren", "Convert"), SymbolRegular.ArrowSwap24, () => _openPage(typeof(ConvertPage))));
        menu.Items.Add(Item(L.T("Einstellungen", "Settings"), SymbolRegular.Settings24, () => _openPage(typeof(SettingsPage))));
        if (_vm.Converting)
        {
            menu.Items.Add(new Separator());
            var cancel = Item(L.T("Umwandeln abbrechen", "Cancel converting"), SymbolRegular.Dismiss24, () => _vm.CancelConvertCommand.Execute(null));
            cancel.Icon = Icon(SymbolRegular.Dismiss24, "Ui.Error");
            menu.Items.Add(cancel);
        }
        menu.Items.Add(new Separator());
        menu.Items.Add(Item(L.T("Beenden", "Exit"), SymbolRegular.Power24, _exit));
        return menu;
    }

    private static SymbolIcon Icon(SymbolRegular symbol, string? brush = null)
    {
        var icon = new SymbolIcon { Symbol = symbol, FontSize = 16 };
        if (brush is not null) icon.SetResourceReference(Control.ForegroundProperty, brush);
        return icon;
    }

    private static MenuItem Item(string text, SymbolRegular symbol, Action click)
    {
        var item = new MenuItem { Header = text.Replace("_", "__"), Icon = Icon(symbol) };
        item.Click += (_, _) => click();
        return item;
    }

    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);

    public void Dispose()
    {
        _menu?.SetCurrentValue(ContextMenu.IsOpenProperty, false);
        _icon.Visible = false;
        _icon.Dispose();
    }
}
