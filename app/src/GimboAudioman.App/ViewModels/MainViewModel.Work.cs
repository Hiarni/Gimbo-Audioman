using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Rename;
using GimboAudioman.Core.Util;
using Wpf.Ui.Controls;

namespace GimboAudioman.App.ViewModels;

/// <summary>Umbenennen und Konvertieren: jede Seite mit eigener Auswahl von Ordnern und Dateien (<see cref="FileSource"/>).</summary>
public sealed partial class MainViewModel
{
    public FileSource RenameSource { get; }
    public FileSource ConvertSource { get; }

    /// <summary>Nach Umbenennen oder Rückgängig: Pfade überall nachziehen (Bibliothek, beide Seiten).</summary>
    private void Moved(IReadOnlyCollection<RenameMove> moves, bool back)
    {
        var map = moves.ToDictionary(m => back ? m.To : m.From, m => back ? m.From : m.To, StringComparer.OrdinalIgnoreCase);
        foreach (var row in Tracks)
            if (map.TryGetValue(row.Info.Path, out var to)) row.Info = row.Info with { Path = to };
        RenameSource.Moved(map);
        ConvertSource.Moved(map);
    }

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

    public bool CanRename => RenameRows.Any(r => r.Track.IsChecked && r.Item.State == RenameState.Ok);

    partial void OnRenamePatternChanged(string value)
    {
        Settings.RenamePattern = value;
        SaveSettings();
        RefreshRename();
    }

    public bool RenameFolders
    {
        get => Settings.RenameFolders;
        set
        {
            Settings.RenameFolders = value;
            SaveSettings();
            OnPropertyChanged();
            RefreshRename();
        }
    }

    public string RenameModeText => Settings.RenameFolders
        ? L.T($"Ordner nach dem Muster entstehen unter {(RenameSource.Root.Length > 0 ? RenameSource.Root : "dem gewählten Ordner")}.",
              $"Folders from the pattern are created below {(RenameSource.Root.Length > 0 ? RenameSource.Root : "the chosen folder")}.")
        : L.T("Nur die Dateinamen ändern sich (der Teil nach dem letzten /), jede Datei bleibt in ihrem Ordner.",
              "Only the file names change (the part after the last /), every file stays in its folder.");

    [RelayCommand]
    private void InsertToken(string token) => RenamePattern += token == "/" ? "/" : "{" + token + "}";

    [RelayCommand]
    private void ResetPattern() => RenamePattern = Renamer.DefaultPattern;

    public void RefreshRename()
    {
        RenameRows.Clear();
        PatternError = "";
        OnPropertyChanged(nameof(RenameModeText));
        var root = RenameSource.Root;
        if (root.Length == 0 || RenameSource.IsEmpty)
        {
            RenameSummary = L.T("Erst oben Ordner oder Dateien wählen.", "Choose folders or files above first.");
            OnPropertyChanged(nameof(CanRename));
            return;
        }
        try
        {
            var rowOf = RenameSource.Rows.ToDictionary(r => r.Info.Path, StringComparer.OrdinalIgnoreCase);
            foreach (var item in Renamer.Plan(rowOf.Values.Select(r => r.Info), root, RenamePattern, App.Demo is null ? null : _ => false, Settings.RenameFolders))
                RenameRows.Add(new RenameRow(item, root, rowOf[item.Old]));
        }
        catch (FormatException ex)
        {
            PatternError = ex.Message;
        }
        UpdateRenameSummary();
    }

    /// <summary>Zahlen unten, nach jedem Haken neu (ohne die Liste neu aufzubauen, damit sie nicht nach oben springt).</summary>
    private void UpdateRenameSummary()
    {
        if (RenameSource.IsEmpty) return;
        var on = RenameRows.Where(r => r.Track.IsChecked).ToList();
        int ok = on.Count(r => r.Item.State == RenameState.Ok), conflict = on.Count(r => r.Item.State == RenameState.Conflict), off = RenameRows.Count - on.Count;
        RenameSummary = L.T($"{ok} Änderungen · {conflict} Konflikte · {on.Count - ok - conflict} unverändert", $"{ok} changes · {conflict} conflicts · {on.Count - ok - conflict} unchanged")
                        + (off > 0 ? L.T($" · {off} nicht markiert", $" · {off} not marked") : "");
        OnPropertyChanged(nameof(CanRename));
    }

    [RelayCommand]
    private async Task Rename()
    {
        if (!CanRename || App.Demo is not null) return;
        var errors = new List<string>();
        var items = RenameRows.Where(r => r.Track.IsChecked).Select(r => r.Item).ToList();
        var count = items.Count(i => i.State == RenameState.Ok);
        if (!await Ask.YesAsync(L.T($"{count} Dateien umbenennen?", $"Rename {count} files?"),
                L.T($"Die Dateien bekommen die Namen aus der Spalte „Neu“{(Settings.RenameFolders ? ", Ordner werden nach dem Muster angelegt" : ", jede bleibt in ihrem Ordner")}. Konflikte und nicht markierte bleiben, wie sie sind. „Rückgängig“ stellt alles wieder her, auch nach einem Neustart.",
                    $"The files get the names from the “New” column{(Settings.RenameFolders ? ", folders are created from the pattern" : ", each stays in its folder")}. Conflicts and unmarked files stay as they are. “Undo” restores everything, even after a restart."),
                L.T("Umbenennen", "Rename"))) return;
        var root = RenameSource.Root;
        var moves = await Task.Run(() => Renamer.Apply(items, root, errors));
        Moved(moves, back: false);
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
        if (!await Ask.YesAsync(L.T("Letztes Umbenennen rückgängig machen?", "Undo the last rename?"),
                L.T($"{j.Moves.Count(m => Codecs.IsAudio(m.To))} Dateien bekommen ihre alten Namen und Ordner zurück.", $"{j.Moves.Count(m => Codecs.IsAudio(m.To))} files get their old names and folders back."),
                L.T("Rückgängig machen", "Undo"))) return;
        var errors = new List<string>();
        var n = await Task.Run(() => Renamer.Undo(j.Moves, j.Root, errors));
        Moved(j.Moves, back: true);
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
        OnPropertyChanged(nameof(TargetHint));
        OnPropertyChanged(nameof(OutputText));
        var root = ConvertSource.Root;
        foreach (var r in ConvertSource.Rows)
            ConvertRows.Add(new ConvertRow(Converter.Plan(r.Info, Target, Settings, root.Length > 0 ? root : null, App.Demo is null ? null : _ => false), r));
        Progress = 0;
        ProgressText = "";
        UpdateConvertSummary();
    }

    private void UpdateConvertSummary()
    {
        var on = ConvertRows.Where(r => r.Track.IsChecked).ToList();
        int work = on.Count(r => r.Plan.Action != ConvertAction.Skip), off = ConvertRows.Count - on.Count;
        ConvertSummary = ConvertSource.IsEmpty ? L.T("Erst oben Ordner oder Dateien wählen.", "Choose folders or files above first.")
            : L.T($"{work} werden umgewandelt · {on.Count - work} übersprungen", $"{work} will be converted · {on.Count - work} skipped")
              + (off > 0 ? L.T($" · {off} nicht markiert", $" · {off} not marked") : "");
        StartConvertCommand.NotifyCanExecuteChanged();
    }

    private bool CanStartConvert() => !Converting && ConvertRows.Any(r => r.Track.IsChecked && r.Plan.Action != ConvertAction.Skip);

    [RelayCommand(CanExecute = nameof(CanStartConvert))]
    private async Task StartConvert()
    {
        if (App.Demo is not null) return;
        var jobs = ConvertRows.Where(r => r.Track.IsChecked && r.Plan.Action != ConvertAction.Skip).ToList();
        if (!await Ask.YesAsync(L.T($"{jobs.Count} Dateien umwandeln?", $"Convert {jobs.Count} files?"),
                TargetHint + "\n" + OutputText + L.T("\nEine schon vorhandene Zieldatei wird nicht überschrieben.", "\nAn existing target file is not overwritten."),
                L.T("Umwandeln", "Convert"))) return;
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
            InstallIfAutomatic();
        }
    }

    [RelayCommand]
    private void CancelConvert() => _convertCts?.Cancel();
}
