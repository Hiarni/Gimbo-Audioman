using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Rename;
using GimboAudioman.Core.Util;
using Wpf.Ui.Controls;

namespace GimboAudioman.App.ViewModels;

/// <summary>Umbenennen und Konvertieren: gelten für die gewählten Titel, ohne Auswahl für alle.</summary>
public sealed partial class MainViewModel
{
    private List<TrackRow> Scope => Selected.Count > 0 ? Selected : Tracks.ToList();

    public string ScopeText => Selected.Count > 0
        ? L.T($"Gilt für die {Selected.Count} gewählten Titel.", $"Applies to the {Selected.Count} selected tracks.")
        : L.T($"Gilt für alle {Tracks.Count} Titel (in der Bibliothek wählen, um nur einige zu nehmen).", $"Applies to all {Tracks.Count} tracks (select some in the library to limit it).");

    // ---------- Umbenennen ----------

    public ObservableCollection<RenameRow> RenameRows { get; } = [];

    [ObservableProperty]
    private string _renamePattern;

    [ObservableProperty]
    private string _patternError = "";

    [ObservableProperty]
    private string _renameSummary = "";

    [ObservableProperty]
    private bool _canUndoRename;

    public bool CanRename => RenameRows.Any(r => r.Item.State == RenameState.Ok);

    partial void OnRenamePatternChanged(string value)
    {
        Settings.RenamePattern = value;
        SaveSettings();
        RefreshRename();
    }

    [RelayCommand]
    private void InsertToken(string token) => RenamePattern += token == "/" ? "/" : "{" + token + "}";

    [RelayCommand]
    private void ResetPattern() => RenamePattern = Renamer.DefaultPattern;

    public void RefreshRename()
    {
        RenameRows.Clear();
        PatternError = "";
        OnPropertyChanged(nameof(ScopeText));
        if (Root.Length == 0 || Tracks.Count == 0)
        {
            RenameSummary = L.T("Erst in der Bibliothek einen Ordner laden.", "Load a folder in the library first.");
            OnPropertyChanged(nameof(CanRename));
            return;
        }
        try
        {
            foreach (var item in Renamer.Plan(Scope.Select(r => r.Info), Root, RenamePattern, App.Demo is null ? null : _ => false))
                RenameRows.Add(new RenameRow(item, Root));
        }
        catch (FormatException ex)
        {
            PatternError = ex.Message;
        }
        int ok = RenameRows.Count(r => r.Item.State == RenameState.Ok), conflict = RenameRows.Count(r => r.Item.State == RenameState.Conflict);
        RenameSummary = L.T($"{ok} Änderungen · {conflict} Konflikte · {RenameRows.Count - ok - conflict} unverändert",
                            $"{ok} changes · {conflict} conflicts · {RenameRows.Count - ok - conflict} unchanged");
        OnPropertyChanged(nameof(CanRename));
    }

    [RelayCommand]
    private async Task Rename()
    {
        if (!CanRename || App.Demo is not null) return;
        var errors = new List<string>();
        var items = RenameRows.Select(r => r.Item).ToList();
        var root = Root;
        var moves = await Task.Run(() => Renamer.Apply(items, root, errors));
        var byOld = moves.ToDictionary(m => m.From, m => m.To, StringComparer.OrdinalIgnoreCase);
        foreach (var row in Tracks)
            if (byOld.TryGetValue(row.Info.Path, out var to)) row.Info = row.Info with { Path = to };
        Renamer.SaveJournal(Store.RenameJournal, root, moves);
        CanUndoRename = moves.Count > 0;
        RefreshRename();
        Show(errors.Count == 0
                ? L.T($"{moves.Count(m => Codecs.IsAudio(m.To))} Dateien umbenannt.", $"{moves.Count(m => Codecs.IsAudio(m.To))} files renamed.")
                : L.T("Teilweise umbenannt: ", "Partly renamed: ") + string.Join("; ", errors.Take(3)),
            errors.Count == 0 ? InfoBarSeverity.Success : InfoBarSeverity.Warning);
    }

    [RelayCommand]
    private async Task UndoRename()
    {
        if (Renamer.LoadJournal(Store.RenameJournal) is not { } j) return;
        var errors = new List<string>();
        var n = await Task.Run(() => Renamer.Undo(j.Moves, j.Root, errors));
        var byNew = j.Moves.ToDictionary(m => m.To, m => m.From, StringComparer.OrdinalIgnoreCase);
        foreach (var row in Tracks)
            if (byNew.TryGetValue(row.Info.Path, out var from)) row.Info = row.Info with { Path = from };
        try { File.Delete(Store.RenameJournal); } catch (IOException) { }
        CanUndoRename = false;
        RefreshRename();
        Show(errors.Count == 0 ? L.T($"Rückgängig: {n} Dateien zurück.", $"Undone: {n} files back.")
                : L.T($"{n} zurück, nicht alles: ", $"{n} back, not all: ") + string.Join("; ", errors.Take(3)),
            errors.Count == 0 ? InfoBarSeverity.Success : InfoBarSeverity.Warning);
    }

    // ---------- Konvertieren ----------

    public ObservableCollection<ConvertRow> ConvertRows { get; } = [];

    [ObservableProperty]
    private ConvertTarget _target;

    [ObservableProperty]
    private string _convertSummary = "";

    [ObservableProperty]
    private bool _converting;

    [ObservableProperty]
    private double _progress;

    [ObservableProperty]
    private string _progressText = "";

    private CancellationTokenSource? _convertCts;

    public string TargetHint => Target switch
    {
        ConvertTarget.Opus => L.T($"Opus {Settings.OpusKbps} kbit/s: am kleinsten bei sehr guter Qualität, ideal fürs Handy.", $"Opus {Settings.OpusKbps} kbit/s: smallest at very good quality, ideal for phones."),
        ConvertTarget.Aac => L.T($"AAC {Settings.AacKbps} kbit/s in .m4a: läuft überall, auch auf Apple-Geräten.", $"AAC {Settings.AacKbps} kbit/s in .m4a: plays everywhere, Apple devices too."),
        ConvertTarget.Mp3 => (Settings.Mp3Kbps > 0 ? $"MP3 {Settings.Mp3Kbps} kbit/s" : $"MP3 V{Settings.Mp3Vbr}") + L.T(": für alte Geräte und Autoradios.", ": for old devices and car stereos."),
        ConvertTarget.Flac => L.T("FLAC: verlustfrei, etwa halb so groß wie WAV.", "FLAC: lossless, about half the size of WAV."),
        _ => L.T("WAV: unkomprimiert, für Schnittprogramme.", "WAV: uncompressed, for editing software."),
    };

    public string OutputText => Settings.OutputMode switch
    {
        OutputMode.SameFolder => L.T("Ziel: neben der Quelle.", "Target: next to the source."),
        OutputMode.Folder when Settings.OutputFolder.Length > 0 => L.T($"Ziel: {Settings.OutputFolder} (gleiche Ordner wie in der Bibliothek).", $"Target: {Settings.OutputFolder} (same folders as in the library)."),
        _ => L.T($"Ziel: neben der Quelle im Unterordner „{Converter.Label(Target)}“.", $"Target: next to the source in the subfolder “{Converter.Label(Target)}”."),
    } + L.T(" Die Quelle bleibt erhalten.", " The source is kept.");

    partial void OnTargetChanged(ConvertTarget value)
    {
        Settings.Target = value;
        SaveSettings();
        RefreshConvert();
    }

    public void RefreshConvert()
    {
        if (Converting) return;
        ConvertRows.Clear();
        OnPropertyChanged(nameof(ScopeText));
        OnPropertyChanged(nameof(TargetHint));
        OnPropertyChanged(nameof(OutputText));
        foreach (var r in Scope.Where(r => r.Error is null))
            ConvertRows.Add(new ConvertRow(Converter.Plan(r.Info, Target, Settings, Root.Length > 0 ? Root : null, App.Demo is null ? null : _ => false)));
        var work = ConvertRows.Count(r => r.Plan.Action != ConvertAction.Skip);
        ConvertSummary = Tracks.Count == 0 ? L.T("Erst in der Bibliothek Titel laden.", "Load tracks in the library first.")
            : L.T($"{work} werden umgewandelt · {ConvertRows.Count - work} übersprungen", $"{work} will be converted · {ConvertRows.Count - work} skipped");
        Progress = 0;
        ProgressText = "";
        StartConvertCommand.NotifyCanExecuteChanged();
    }

    private bool CanStartConvert() => !Converting && ConvertRows.Any(r => r.Plan.Action != ConvertAction.Skip);

    [RelayCommand(CanExecute = nameof(CanStartConvert))]
    private async Task StartConvert()
    {
        if (App.Demo is not null) return;
        var jobs = ConvertRows.Where(r => r.Plan.Action != ConvertAction.Skip).ToList();
        _convertCts = new CancellationTokenSource();
        var ct = _convertCts.Token;
        Converting = true;
        StartConvertCommand.NotifyCanExecuteChanged();
        int done = 0, failed = 0;
        long before = 0, after = 0;
        var target = Target;
        var gate = new SemaphoreSlim(Settings.Parallel);
        try
        {
            await Task.WhenAll(jobs.Select(async row =>
            {
                await gate.WaitAsync(ct);
                try
                {
                    row.State = L.T("läuft …", "running …");
                    row.Tone = "Info";
                    var r = await Converter.RunAsync(row.Plan, target, Settings, ct);
                    Interlocked.Increment(ref done);
                    if (r.Ok)
                    {
                        Interlocked.Add(ref before, r.SizeBefore);
                        Interlocked.Add(ref after, r.SizeAfter);
                        row.State = (r.SizeBefore > 0 ? $"{(r.SizeAfter - r.SizeBefore) * 100 / r.SizeBefore:+0;−0} %" : L.T("fertig", "done")) + (r.Error is null ? "" : " · " + r.Error);
                        row.Tone = r.Error is null ? "Ok" : "Warn";
                    }
                    else
                    {
                        Interlocked.Increment(ref failed);
                        row.State = L.T("Fehler: ", "Error: ") + r.Error;
                        row.Tone = "Error";
                    }
                    Progress = (double)done / jobs.Count;
                    ProgressText = L.T($"{done} von {jobs.Count}", $"{done} of {jobs.Count}");
                }
                finally
                {
                    gate.Release();
                }
            }));
            Show(L.T($"Fertig: {done - failed} umgewandelt", $"Done: {done - failed} converted")
                 + (failed > 0 ? L.T($", {failed} Fehler", $", {failed} errors") : "")
                 + (before > 0 ? $", {Fmt(before)} → {Fmt(after)}." : "."),
                failed > 0 ? InfoBarSeverity.Warning : InfoBarSeverity.Success);
        }
        catch (OperationCanceledException)
        {
            foreach (var row in jobs.Where(r => r.Tone is "Info" or "Neutral"))
            {
                row.State = L.T("abgebrochen", "cancelled");
                row.Tone = "Neutral";
            }
            Show(L.T($"Abgebrochen nach {done} Dateien.", $"Cancelled after {done} files."), InfoBarSeverity.Warning);
        }
        finally
        {
            Converting = false;
            StartConvertCommand.NotifyCanExecuteChanged();
        }
    }

    [RelayCommand]
    private void CancelConvert() => _convertCts?.Cancel();
}
