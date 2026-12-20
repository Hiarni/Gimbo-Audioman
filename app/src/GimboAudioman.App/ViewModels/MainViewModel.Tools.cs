using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Media;
using GimboAudioman.Core.Online;
using GimboAudioman.Core.Util;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;
using TextBox = Wpf.Ui.Controls.TextBox;

namespace GimboAudioman.App.ViewModels;

/// <summary>Werkzeuge für die markierten Titel: Tags aus Dateinamen, Text bearbeiten, Liedtexte, Lautstärke (ReplayGain).</summary>
public sealed partial class MainViewModel
{
    private List<TrackRow>? ToolRows()
    {
        var rows = Selected.Where(r => r.Error is null).ToList();
        if (rows.Count > 0 && App.Demo is null && !Waiting()) return rows;
        if (rows.Count == 0) Show(L.T("Erst Titel markieren.", "Mark tracks first."), InfoBarSeverity.Warning);
        return null;
    }

    private static TextBlock Label(string text, double top = 0) =>
        new() { Text = text, Margin = new Thickness(0, top, 0, 4), TextWrapping = TextWrapping.Wrap, Style = (Style)Application.Current.Resources["FieldLabel"] };

    private static TextBlock Hint(string text) =>
        new() { Text = text, Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap, Style = (Style)Application.Current.Resources["Faint"] };

    // ---- Tags aus Dateinamen ------------------------------------------------------------------

    [RelayCommand]
    private async Task TagsFromName()
    {
        if (ToolRows() is not { } rows) return;
        var pattern = new TextBox { Text = Settings.NamePattern.Length > 0 ? Settings.NamePattern : Core.Rename.Renamer.Localize(NameParse.DefaultPattern), FontFamily = new System.Windows.Media.FontFamily("Cascadia Mono, Consolas") };
        var example = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };
        void Preview()
        {
            var f = rows[0];
            var e = NameParse.Parse(f.Info.Path, pattern.Text);
            var parts = e is null ? [] : TagDiff.Changes(new TrackInfo(f.Info.Path), e).Select(c => $"{ReviewItem.LabelOf(c.Field)}: {c.New}").ToList();
            example.Text = L.T("Beispiel „", "Example “") + Path.GetFileName(f.Info.Path) + L.T("“ → ", "” → ")
                + (parts.Count > 0 ? string.Join(" · ", parts) : L.T("passt nicht zum Muster", "does not fit the pattern"));
        }
        pattern.TextChanged += (_, _) => Preview();
        Preview();
        var panel = new StackPanel();
        panel.Children.Add(Label(L.T("Muster des Dateinamens", "File name pattern")));
        panel.Children.Add(pattern);
        panel.Children.Add(Hint(L.T("Platzhalter wie beim Umbenennen: {Interpret} {Titel} {Album} {Nr} {CD} {Jahr} {Genre}. „/“ nimmt Ordner dazu, z. B. „{Interpret}/{Album}/{Nr} - {Titel}“. Teile in [eckigen Klammern] dürfen fehlen.",
                                    "Placeholders as for renaming: {Artist} {Title} {Album} {Track} {Disc} {Year} {Genre}. “/” uses folders, e.g. “{Artist}/{Album}/{Track} - {Title}”. Parts in [square brackets] may be missing.")));
        panel.Children.Add(example);
        if (!await Ask.FormAsync(L.T("Tags aus Dateinamen", "Tags from file names"), panel, L.T("Weiter: Änderungen prüfen", "Next: review changes"), 620)) return;
        Settings.NamePattern = pattern.Text.Trim();
        SaveSettings();
        var proposals = new List<Proposal>();
        var miss = 0;
        foreach (var r in rows)
        {
            if (NameParse.Parse(r.Info.Path, pattern.Text) is { } e) proposals.Add(new Proposal(r, e, Source: L.T("Dateiname", "File name")));
            else miss++;
        }
        await ReviewAndWriteAsync(L.T("Tags aus Dateinamen", "Tags from file names"), L.T($"{proposals.Count} von {rows.Count} Dateinamen passen zum Muster.", $"{proposals.Count} of {rows.Count} file names fit the pattern."),
            proposals, L.T("Schreiben", "Write"), miss > 0 ? L.T($"{miss} Dateien passen nicht zum Muster und bleiben unverändert.", $"{miss} files do not fit the pattern and stay unchanged.") : null);
    }

    // ---- Text bearbeiten ----------------------------------------------------------------------

    [RelayCommand]
    private async Task EditText()
    {
        if (ToolRows() is not { } rows) return;
        (string Key, string Label)[] ops =
        [
            ("Title", L.T("Jedes Wort groß (Titel-Schreibweise)", "Capitalise each word (title case)")),
            ("Sentence", L.T("Wie ein Satz: nur der Anfang groß", "Sentence case: only the start capitalised")),
            ("Upper", L.T("ALLES GROSS", "ALL CAPS")),
            ("Lower", L.T("alles klein", "all lower case")),
            ("Clean", L.T("Leerzeichen aufräumen (doppelte, am Rand, vor Satzzeichen)", "Tidy spaces (double, at the edges, before punctuation)")),
            ("Feat", L.T("„ft.“, „featuring“ … einheitlich als „feat.“", "“ft.”, “featuring” … unified as “feat.”")),
            ("Replace", L.T("Suchen und ersetzen", "Find and replace")),
        ];
        var op = new System.Windows.Controls.ComboBox { ItemsSource = ops.Select(o => o.Label).ToList(), SelectedIndex = 0 };
        var find = new TextBox { PlaceholderText = L.T("Suchen", "Find") };
        var with = new TextBox { PlaceholderText = L.T("Ersetzen durch (leer = löschen)", "Replace with (empty = delete)"), Margin = new Thickness(0, 6, 0, 0) };
        var caseBox = new System.Windows.Controls.CheckBox { Content = L.T("Groß-/Kleinschreibung beachten", "Match case"), Margin = new Thickness(0, 6, 0, 0) };
        var replacePanel = new StackPanel { Margin = new Thickness(0, 10, 0, 0), Visibility = Visibility.Collapsed };
        replacePanel.Children.Add(find);
        replacePanel.Children.Add(with);
        replacePanel.Children.Add(caseBox);
        op.SelectionChanged += (_, _) => replacePanel.Visibility = ops[op.SelectedIndex].Key == "Replace" ? Visibility.Visible : Visibility.Collapsed;
        var fieldBoxes = TagTools.TextFields.Select(f => new System.Windows.Controls.CheckBox
        {
            Content = ReviewItem.LabelOf(f), Tag = f, Margin = new Thickness(0, 0, 16, 4),
            IsChecked = f is "Title" or "Artist" or "AlbumArtist" or "Album",
        }).ToList();
        var fields = new WrapPanel();
        foreach (var b in fieldBoxes) fields.Children.Add(b);
        var panel = new StackPanel();
        panel.Children.Add(Label(L.T("Was soll passieren?", "What should happen?")));
        panel.Children.Add(op);
        panel.Children.Add(replacePanel);
        panel.Children.Add(Label(L.T("In welchen Feldern?", "In which fields?"), 14));
        panel.Children.Add(fields);
        panel.Children.Add(Hint(L.T($"Gilt für {rows.Count} markierte Titel. Danach siehst du jede Änderung und kannst einzelne abwählen.", $"Applies to {rows.Count} marked tracks. You then see every change and can untick single ones.")));
        if (!await Ask.FormAsync(L.T("Text bearbeiten", "Edit text"), panel, L.T("Weiter: Änderungen prüfen", "Next: review changes"), 600)) return;

        var key = ops[op.SelectedIndex].Key;
        if (key == "Replace" && find.Text.Length == 0) return;
        Func<string, string> f = key switch
        {
            "Clean" => TagTools.Clean,
            "Feat" => TagTools.Feat,
            "Replace" => s => TagTools.Replace(s, find.Text, with.Text, caseBox.IsChecked != true),
            _ => s => TagTools.ChangeCase(s, Enum.Parse<CaseMode>(key)),
        };
        var chosen = fieldBoxes.Where(b => b.IsChecked == true).Select(b => (string)b.Tag).ToList();
        var proposals = rows.Select(r => new Proposal(r, TagTools.Apply(r.Info, f, chosen), Source: ops[op.SelectedIndex].Label)).Where(p => !p.Edit.IsEmpty).ToList();
        await ReviewAndWriteAsync(L.T("Text bearbeiten", "Edit text"), ops[op.SelectedIndex].Label, proposals, L.T("Schreiben", "Write"));
    }

    // ---- Liedtexte ----------------------------------------------------------------------------

    [RelayCommand]
    private async Task FetchLyrics()
    {
        if (ToolRows() is not { } rows) return;
        using var cts = new CancellationTokenSource();
        var job = StartJob(L.T($"Liedtexte für {rows.Count} Titel", $"Lyrics for {rows.Count} tracks"), SymbolRegular.TextQuote24, cts.Cancel);
        var proposals = new List<Proposal>();
        var missing = new List<string>();
        var stopped = "";
        Online = true;
        try
        {
            for (var i = 0; i < rows.Count; i++)
            {
                job.Update((double)i / rows.Count, L.T($"{i} von {rows.Count}", $"{i} of {rows.Count}"), rows[i].Title);
                job.SetExtra(L.T("Gefunden", "Found"), proposals.Count.ToString());
                try
                {
                    var res = await Lyrics.GetAsync(Web, rows[i].Info, cts.Token);
                    var text = res is null ? "" : Settings.LyricsSynced && res.Synced.Length > 0 ? res.Synced : res.Plain;
                    if (text.Length > 0) proposals.Add(new Proposal(rows[i], new TagEdit { Lyrics = text }, Source: "LRCLIB"));
                    else missing.Add(rows[i].Title);
                }
                catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or System.Text.Json.JsonException || ex is TaskCanceledException && !cts.IsCancellationRequested)
                {
                    missing.Add(rows[i].Title);
                    stopped = ex.Message;
                }
            }
        }
        catch (OperationCanceledException)
        {
            stopped = L.T("abgebrochen", "cancelled");
        }
        finally
        {
            Online = false;
            job.End();
        }
        if (proposals.Count == 0)
        {
            Show(L.T("Keine Liedtexte gefunden.", "No lyrics found.") + (stopped.Length > 0 ? $" ({stopped})" : ""), InfoBarSeverity.Warning);
            return;
        }
        var note = missing.Count > 0 ? L.T($"Ohne Treffer: {string.Join(", ", missing.Take(8))}{(missing.Count > 8 ? " …" : "")}", $"No match: {string.Join(", ", missing.Take(8))}{(missing.Count > 8 ? " …" : "")}") : null;
        await ReviewAndWriteAsync(L.T("Liedtexte einbetten", "Embed lyrics"),
            L.T($"{proposals.Count} von {rows.Count} Titeln gefunden (LRCLIB). ", $"{proposals.Count} of {rows.Count} tracks found (LRCLIB). ")
            + (Settings.LyricsSynced ? L.T("Zeitgenau, wo vorhanden.", "Time-synced where available.") : L.T("Als reiner Text.", "As plain text.")),
            proposals, L.T("Einbetten", "Embed"), note);
    }

    // ---- Lautstärke (ReplayGain) --------------------------------------------------------------

    [RelayCommand]
    private async Task MeasureLoudness()
    {
        if (ToolRows() is not { } rows) return;
        if (Ffmpeg.Find() is not { } exe)
        {
            Show(L.T("ffmpeg fehlt: Einstellungen → ffmpeg.", "ffmpeg is missing: Settings → ffmpeg."), InfoBarSeverity.Error);
            return;
        }
        var skipped = rows.Count(r => !Loudness.CanWrite(r.Info.Codec));
        rows = rows.Where(r => Loudness.CanWrite(r.Info.Codec)).ToList();
        if (rows.Count == 0)
        {
            Show(L.T("ReplayGain geht nur bei FLAC, Ogg, Opus, MP3 und M4A.", "ReplayGain only works with FLAC, Ogg, Opus, MP3 and M4A."), InfoBarSeverity.Warning);
            return;
        }
        using var cts = new CancellationTokenSource();
        var job = StartJob(L.T($"Misst die Lautheit von {rows.Count} Titeln", $"Measuring loudness of {rows.Count} tracks"), SymbolRegular.Speaker224, cts.Cancel);
        var results = new (TrackRow Row, LoudnessResult? R)[rows.Count];
        var done = 0;
        try
        {
            await Parallel.ForEachAsync(Enumerable.Range(0, rows.Count), new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 4), CancellationToken = cts.Token }, async (i, ct) =>
            {
                results[i] = (rows[i], await Loudness.MeasureAsync(exe, rows[i].Info.Path, ct));
                var n = Interlocked.Increment(ref done);
                Application.Current.Dispatcher.Invoke(() => job.Update((double)n / rows.Count, L.T($"{n} von {rows.Count}", $"{n} of {rows.Count}"), rows[i].Title));
            });
        }
        catch (OperationCanceledException)
        {
            job.End();
            Show(L.T("Messen abgebrochen, nichts geändert.", "Measuring cancelled, nothing changed."));
            return;
        }
        job.End();
        // stille Titel (Pausen, Hidden Tracks): messbar, aber nichts anzugleichen
        var silent = results.Count(x => x.R is { Silent: true });
        var ok = results.Where(x => x.R is { Silent: false }).ToList();
        if (ok.Count == 0)
        {
            Show(silent == results.Length ? L.T("Alle Titel sind still, es gibt nichts anzugleichen.", "All tracks are silent, nothing to even out.")
                                          : L.T("Lautheit ließ sich nicht messen.", "Loudness could not be measured."), InfoBarSeverity.Warning);
            return;
        }
        var gains = ok.Select(x => Loudness.Gain(x.R!.Lufs)).ToList();
        var text = L.T($"Gemessen: {ok.Count} Titel, Lautheit {ok.Min(x => x.R!.Lufs):0.0} bis {ok.Max(x => x.R!.Lufs):0.0} LUFS.\n\nReplayGain-Tags mit {gains.Min():+0.0;-0.0} bis {gains.Max():+0.0;-0.0} dB schreiben? Player mit ReplayGain (z. B. foobar2000, Poweramp, VLC) spielen dann alles gleich laut. Der Klang in der Datei bleibt unverändert; für Geräte ohne ReplayGain gibt es beim Konvertieren „Lautstärke angleichen“.",
                       $"Measured: {ok.Count} tracks, loudness {ok.Min(x => x.R!.Lufs):0.0} to {ok.Max(x => x.R!.Lufs):0.0} LUFS.\n\nWrite ReplayGain tags from {gains.Min():+0.0;-0.0} to {gains.Max():+0.0;-0.0} dB? Players with ReplayGain (e.g. foobar2000, Poweramp, VLC) then play everything equally loud. The audio in the file stays untouched; for devices without ReplayGain use “Even out volume” when converting.");
        if (skipped > 0) text += L.T($"\n\n{skipped} Titel (WAV, AIFF, WMA, APE, WavPack) können kein ReplayGain tragen und wurden nicht gemessen.", $"\n\n{skipped} tracks (WAV, AIFF, WMA, APE, WavPack) cannot carry ReplayGain and were not measured.");
        if (silent > 0) text += L.T($"\n\n{silent} Titel sind still und bleiben ohne ReplayGain.", $"\n\n{silent} tracks are silent and get no ReplayGain.");
        if (results.Length > ok.Count + silent) text += L.T($"\n\n{results.Length - ok.Count - silent} Titel ließen sich nicht messen.", $"\n\n{results.Length - ok.Count - silent} tracks could not be measured.");
        if (!await Ask.YesAsync(L.T("Lautstärke angleichen", "Even out volume"), text, L.T("Schreiben", "Write"))) return;

        var errors = new List<string>();
        var wjob = StartJob(L.T($"Schreibt ReplayGain in {ok.Count} Dateien", $"Writing ReplayGain to {ok.Count} files"), SymbolRegular.Save24);
        try
        {
            await Task.Run(() =>
            {
                for (var i = 0; i < ok.Count; i++)
                {
                    var (row, r) = ok[i];
                    Application.Current.Dispatcher.Invoke(() => wjob.Update((double)i / ok.Count, L.T($"{i} von {ok.Count}", $"{i} of {ok.Count}"), row.Title));
                    try { Loudness.WriteReplayGain(row.Info.Path, Loudness.Gain(r!.Lufs), Math.Pow(10, r.PeakDb / 20)); }
                    catch (Exception ex) { errors.Add($"{row.FileName}: {ex.Message}"); }
                }
            });
        }
        finally
        {
            wjob.End();
        }
        await RefreshAsync([.. ok.Select(x => x.Row)]);
        Show(errors.Count == 0
                ? L.T($"ReplayGain in {ok.Count} Dateien geschrieben.", $"ReplayGain written to {ok.Count} files.")
                : L.T($"{ok.Count - errors.Count} geschrieben, {errors.Count} Fehler: ", $"{ok.Count - errors.Count} written, {errors.Count} errors: ") + string.Join("; ", errors.Take(3)),
            errors.Count == 0 ? InfoBarSeverity.Success : InfoBarSeverity.Warning);
    }
}
