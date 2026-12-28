using System.ComponentModel;
using System.Windows;
using GimboAudioman.App.Controls;
using GimboAudioman.App.Pages;
using GimboAudioman.Core.Settings;
using GimboAudioman.Core.Util;

namespace GimboAudioman.App;

public partial class MainWindow : Window
{
    private const double DefaultWidth = 1320, DefaultHeight = 860;
    private bool _closeConfirmed;
    private bool _reallyClose;
    private bool _askingToClose;
    /// <summary>Normal oder maximiert, wie es vor dem Minimieren war.</summary>
    private WindowState _shownState;

    /// <summary>Fenster in den Infobereich versteckt (für den einmaligen Hinweis).</summary>
    public event Action? HiddenToTray;

    private bool TrayOn => App.Demo is null && App.Vm.Settings.ShowTrayIcon;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = App.Vm;
        if (App.Offscreen)
        {
            // Prüfbilder ohne sichtbares Fenster: weit außerhalb, ohne Fokus und Taskleiste.
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = -32000;
            Top = -32000;
            ShowActivated = false;
            ShowInTaskbar = false;
        }
        else if (App.Demo is null)
        {
            RestorePlace(App.Vm.Settings.Window);
        }
        InitShell();
        // Startseite bewusst nicht gespeichert: immer der Überblick.
        ShowPage(typeof(StartPage));
        Closing += OnClosing;
        _shownState = WindowState;
        StateChanged += (_, _) =>
        {
            if (WindowState != WindowState.Minimized) _shownState = WindowState;
            if (WindowState == WindowState.Minimized && TrayOn && App.Vm.Settings.MinimizeToTray) ToTray();
        };
    }

    /// <summary>F5 und Strg+S gelten auch, wenn der Fokus noch auf dem Menü liegt statt in der Seite.</summary>
    protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || Host.Content is not UIElement page) return;
        if (page.InputBindings.OfType<System.Windows.Input.KeyBinding>().FirstOrDefault(b => b.Gesture.Matches(page, e)) is not { Command: { } cmd } || !cmd.CanExecute(null)) return;
        cmd.Execute(null);
        e.Handled = true;
    }

    /// <summary>Wirklich beenden (Knopf „Beenden“, Menü im Infobereich), nicht nur in den Infobereich.</summary>
    public void Exit()
    {
        _reallyClose = true;
        // gleich kommt eine Rückfrage: die muss man sehen
        if (App.Vm.HasChanges || App.Vm.HasJob || App.Vm.ReviewOpen) ((App)Application.Current).ShowMainWindow();
        else if (!IsVisible) Show();
        Close();
    }

    /// <summary>Aus der Taskleiste zurück, maximiert, wenn es das vorher war.</summary>
    public void Restore()
    {
        if (WindowState == WindowState.Minimized) WindowState = _shownState;
    }

    /// <summary>Vor dem Neustart: ohne Rückfrage und nicht in den Infobereich.</summary>
    public void CloseForRestart() => _reallyClose = _closeConfirmed = true;

    /// <summary>Solange gefragt wird, öffnet ein weiteres „Beenden“ aus dem Infobereich keine zweite Rückfrage.</summary>
    private async Task<bool> AskToClose(Task<bool> question)
    {
        _askingToClose = App.Vm.HoldReviews = true;
        try { return await question; }
        finally { _askingToClose = App.Vm.HoldReviews = false; }
    }

    private void ToTray()
    {
        Hide();
        HiddenToTray?.Invoke();
    }

    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_askingToClose && !_closeConfirmed)
        {
            e.Cancel = true;
            return;
        }
        if (!_reallyClose && TrayOn && App.Vm.Settings.CloseToTray)
        {
            e.Cancel = true;
            App.Vm.Settings.Window = CurrentPlace();
            App.Vm.SaveSettings();
            ToTray();
            return;
        }
        if (!_closeConfirmed && (App.Vm.HasJob || (App.Vm.HasChanges || App.Vm.ReviewOpen) && App.Demo is null))
        {
            e.Cancel = true;
            if (!await AskToClose(MayCloseAsync()))
            {
                _reallyClose = false;
                return;
            }
            foreach (var j in App.Vm.Jobs.ToList()) j.CancelCommand.Execute(null);
            _closeConfirmed = true;
            Close();
            return;
        }
        // nie gezeigt (Start im Infobereich): Left/Top sind NaN, das ließe sich nicht als JSON speichern
        if (App.Demo is null && IsLoaded) App.Vm.Settings.Window = CurrentPlace();
    }

    /// <summary>Erst nach dem laufenden Vorgang fragen, dann nach den Tags: „Verwerfen“ gilt nur, wenn danach wirklich beendet wird.</summary>
    private static async Task<bool> MayCloseAsync()
    {
        if (MustWait()) return false;
        if (App.Vm.MainJob is { } running && !await Ask.YesAsync(L.T("Beenden?", "Exit?"),
                L.T($"Es läuft noch: {running.Title}. Abbrechen und beenden? Fertige Dateien bleiben.", $"Still running: {running.Title}. Cancel and exit? Finished files are kept."),
                L.T("Beenden", "Exit"), L.T("Weiterlaufen lassen", "Keep running"), danger: true)) return false;
        if (App.Vm.ReviewOpen && !await Ask.YesAsync(L.T("Beenden, ohne zu schreiben?", "Exit without writing?"),
                L.T("Änderungen warten noch auf deine Bestätigung und sind nicht geschrieben.", "Changes still wait for your confirmation and are not written."),
                L.T("Beenden", "Exit"), L.T("Zurück", "Back"), danger: true)) return false;
        // während der Fragen kann ein Schreibvorgang begonnen haben; „Speichern“ bricht den Vorgang ab, das ist schon bestätigt
        return !MustWait() && await App.Vm.MayDiscardAsync(App.Vm.CancelJobsAsync) && !MustWait();
    }

    /// <summary>Speichern, Umbenennen und Updates lassen sich nicht abbrechen: mittendrin beenden könnte Dateien beschädigen.</summary>
    private static bool MustWait()
    {
        if (App.Vm.Jobs.FirstOrDefault(j => !j.CanCancel) is not { } job) return false;
        App.Vm.Show(L.T($"Bitte kurz warten, bis „{job.Title}“ fertig ist, dann beenden.", $"Please wait a moment until “{job.Title}” is done, then exit."), UiTone.Warn);
        return true;
    }

    private WindowPlace CurrentPlace()
    {
        var r = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        return new WindowPlace { Left = r.Left, Top = r.Top, Width = r.Width, Height = r.Height, Maximized = _shownState == WindowState.Maximized };
    }

    // shortcut: prüft nur gegen die Fläche aller Bildschirme zusammen, nicht je Bildschirm; reicht für abgesteckte Zweitbildschirme.
    private void RestorePlace(WindowPlace? p)
    {
        if (p is null || p.Width < MinWidth || p.Height < MinHeight) return;
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        var title = new Rect(p.Left + 40, p.Top, Math.Max(1, p.Width - 80), 32);
        if (!screen.IntersectsWith(title)) return;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = p.Left;
        Top = p.Top;
        Width = p.Width;
        Height = p.Height;
        if (p.Maximized) WindowState = WindowState.Maximized;
    }

    /// <summary>Ursprüngliche Größe, mittig auf dem Bildschirm, auf dem es gerade ist, nicht maximiert (Karte „Fenstergröße“).</summary>
    public void ResetPlace()
    {
        WindowState = WindowState.Normal;
        var px = System.Windows.Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(this).Handle).WorkingArea;
        var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(this);
        var area = new Rect(px.X / dpi.DpiScaleX, px.Y / dpi.DpiScaleY, px.Width / dpi.DpiScaleX, px.Height / dpi.DpiScaleY);
        Width = Math.Min(DefaultWidth, area.Width);
        Height = Math.Min(DefaultHeight, area.Height);
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
    }
}
