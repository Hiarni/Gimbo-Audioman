using System.Collections.ObjectModel;
using System.Net.Http;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.App.Controls;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Online;
using GimboAudioman.Core.Util;
using Wpf.Ui.Controls;

namespace GimboAudioman.App.ViewModels;

/// <summary>Ein Feld des Tag-Bereichs: gemeinsamer Wert der Auswahl oder „verschieden“.</summary>
public sealed partial class TagField(string label, Func<TrackInfo, string> get) : ObservableObject
{
    public string Label { get; } = label;

    private string _original = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Changed))]
    private string _text = "";

    [ObservableProperty]
    private bool _mixed;

    public string Placeholder => Mixed ? L.T("‹mehrere›", "‹various›") : "";

    partial void OnMixedChanged(bool value) => OnPropertyChanged(nameof(Placeholder));

    /// <summary>Geändert: anderer Text als vorher; bei „verschieden“ nur, wenn etwas eingetragen wurde.</summary>
    public bool Changed => Mixed ? Text.Length > 0 : Text != _original;

    public void Load(IReadOnlyList<TrackInfo> tracks)
    {
        var values = tracks.Select(get).Distinct().ToList();
        Mixed = values.Count > 1;
        _original = values.Count == 1 ? values[0] : "";
        Text = _original;
        // blieb der Text gleich (eben gespeichert), meldet der Setter nichts
        OnPropertyChanged(nameof(Changed));
    }

    public string? Value => Changed ? Text.Trim() : null;
}

public sealed partial class MainViewModel
{
    private static HttpClient? _web;
    private static HttpClient Web => _web ??= Lookup.CreateClient(App.VersionText);

    public List<TrackRow> Selected { get; private set; } = [];

    private static string N(uint n) => n > 0 ? n.ToString() : "";

    public TagField FTitle { get; } = new(L.T("Titel", "Title"), t => t.Title);
    public TagField FArtist { get; } = new(L.T("Interpret", "Artist"), t => t.Artist);
    public TagField FAlbumArtist { get; } = new(L.T("Albuminterpret", "Album artist"), t => t.AlbumArtist);
    public TagField FAlbum { get; } = new("Album", t => t.Album);
    public TagField FYear { get; } = new(L.T("Jahr", "Year"), t => N(t.Year));
    public TagField FGenre { get; } = new("Genre", t => t.Genre);
    public TagField FTrack { get; } = new(L.T("Titel-Nr", "Track"), t => N(t.Track));
    public TagField FTrackCount { get; } = new(L.T("von", "of"), t => N(t.TrackCount));
    public TagField FDisc { get; } = new("CD", t => N(t.Disc));
    public TagField FDiscCount { get; } = new(L.T("von", "of"), t => N(t.DiscCount));
    public TagField FComposer { get; } = new(L.T("Komponist", "Composer"), t => t.Composer);
    public TagField FComment { get; } = new(L.T("Kommentar", "Comment"), t => t.Comment);

    private IEnumerable<TagField> Fields => [FTitle, FArtist, FAlbumArtist, FAlbum, FYear, FGenre, FTrack, FTrackCount, FDisc, FDiscCount, FComposer, FComment];
    private bool _watching;

    public bool HasChanges => Fields.Any(f => f.Changed);

    public string ChangedText => Fields.Count(f => f.Changed) switch
    {
        0 => L.T("Keine Änderungen", "No changes"),
        1 => L.T("1 Feld geändert", "1 field changed"),
        var n => L.T($"{n} Felder geändert", $"{n} fields changed"),
    };

    /// <summary>Format, Qualität, Länge und Größe der Auswahl.</summary>
    [ObservableProperty]
    private string _fileInfoText = "";

    [ObservableProperty]
    private BitmapSource? _cover;

    [ObservableProperty]
    private string _coverInfo = "";

    [ObservableProperty]
    private string _selectionText = "";

    public bool HasSelection => Selected.Count > 0;

    [ObservableProperty]
    private bool _online;

    /// <param name="keep">Geänderte Felder, deren Eingabe stehen bleibt; ohne Angabe zeigen alle wieder die Tags der Dateien.</param>
    public void SetSelection(IEnumerable<TrackRow> rows, Func<TagField, bool>? keep = null)
    {
        var typed = keep is null ? [] : Fields.Where(f => f.Changed && keep(f)).Select(f => (Field: f, f.Text)).ToList();
        Selected = rows.ToList();
        if (Playing) StopPlay();
        var infos = Selected.Select(r => r.Info).ToList();
        if (!_watching)
        {
            foreach (var f in Fields) f.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName != nameof(TagField.Changed)) return;
                OnPropertyChanged(nameof(HasChanges));
                OnPropertyChanged(nameof(ChangedText));
            };
            _watching = true;
        }
        foreach (var f in Fields) f.Load(infos);
        foreach (var (field, text) in typed) field.Text = text;
        FileInfoText = Describe(infos);
        SelectionText = Selected.Count switch
        {
            0 => L.T("Nichts markiert", "Nothing marked"),
            1 => Selected[0].FileName,
            var n => L.T($"{n} Titel markiert", $"{n} tracks marked"),
        };
        LoadCover();
        OnPropertyChanged(nameof(HasSelection));
    }

    private int _coverRead;
    private Task _coverLoad = Task.CompletedTask;
    private readonly SemaphoreSlim _coverGate = new(1);

    private void LoadCover() => _coverLoad = LoadCoverAsync();

    /// <summary>Im Hintergrund (NAS, USB); nur die neueste Auswahl zählt.</summary>
    private async Task LoadCoverAsync()
    {
        var my = ++_coverRead;
        if (Selected.Count == 0)
        {
            Cover = null;
            CoverInfo = "";
            return;
        }
        var differ = Selected.Select(r => r.Info.Covers).Distinct().Count() > 1;
        var more = Selected.Count > 1 && differ ? L.T(" · nicht bei allen", " · not on all") : "";
        var info = Selected[0].Info;
        if (info.Covers == 0)
        {
            Cover = null;
            CoverInfo = differ ? L.T("Cover unterschiedlich", "Covers differ") : L.T("Kein Cover", "No cover");
            return;
        }
        (Picture? Picture, int Bytes) read;
        if (App.Demo is { } demo) read = Decode(demo.CoverFor(info));
        else
        {
            var load = ReadCoverAsync(my, info.Path);
            // langsames Laufwerk: so lange nicht das Cover des vorigen Titels zeigen
            if (await Task.WhenAny(load, Task.Delay(150)) != load && my == _coverRead)
            {
                Cover = null;
                CoverInfo = "";
            }
            read = await load;
            if (my != _coverRead) return;
        }
        Cover = read.Picture?.Image;
        CoverInfo = read.Picture is { } p ? $"{p.Width} × {p.Height} · {Fmt(read.Bytes)}" + more : L.T("Cover nicht lesbar", "Cover unreadable");
    }

    private static (Picture?, int) Decode(byte[]? bytes) => (Picture.Decode(bytes, 400), bytes?.Length ?? 0);

    private async Task<(Picture?, int)> ReadCoverAsync(int my, string path)
    {
        await _coverGate.WaitAsync();
        // beim schnellen Blättern überholte Titel gar nicht erst lesen
        try { return my == _coverRead ? await Task.Run(() => Decode(TagIo.ReadCover(path))) : default; }
        finally { _coverGate.Release(); }
    }

    private static string Describe(List<TrackInfo> infos)
    {
        if (infos.Count == 0) return "";
        var size = infos.Sum(i => i.Size);
        var length = TimeSpan.FromSeconds(infos.Sum(i => i.Duration.TotalSeconds));
        if (infos.Count == 1)
        {
            var f = infos[0];
            return string.Join(" · ", new[]
            {
                Codecs.Name(f.Codec), f.Lossless && f.BitsPerSample > 0 ? $"{f.BitsPerSample} bit" : "",
                f.SampleRate > 0 ? $"{f.SampleRate / 1000.0:0.#} kHz" : "", f.Bitrate > 0 ? $"{f.Bitrate} kbit/s" : "",
                f.Duration > TimeSpan.Zero ? Eta.Clock(f.Duration) : "", size > 0 ? Fmt(size) : "",
            }.Where(x => x.Length > 0));
        }
        var formats = string.Join(", ", infos.Select(i => Codecs.Name(i.Codec)).Distinct().Take(4));
        return string.Join(" · ", new[] { formats, length > TimeSpan.Zero ? Eta.Clock(length) : "", size > 0 ? Fmt(size) : "" }.Where(x => x.Length > 0));
    }

    internal static string Fmt(long bytes) => bytes >= 1L << 30 ? $"{bytes / 1073741824.0:0.0} GB" : bytes >= 1 << 20 ? $"{bytes / 1048576.0:0.0} MB" : $"{Math.Max(1, bytes / 1024)} KB";

    public static BitmapSource? ToImage(byte[]? bytes) => Picture.Decode(bytes)?.Image;

    private TagEdit EditFromFields()
    {
        uint? Num(TagField f) => f.Value is { } v ? uint.TryParse(v, out var n) ? n : 0 : null;
        return new TagEdit
        {
            Title = FTitle.Value,
            Artist = FArtist.Value,
            AlbumArtist = FAlbumArtist.Value,
            Album = FAlbum.Value,
            Year = Num(FYear),
            Track = Num(FTrack),
            TrackCount = Num(FTrackCount),
            Disc = Num(FDisc),
            DiscCount = Num(FDiscCount),
            Genre = FGenre.Value,
            Composer = FComposer.Value,
            Comment = FComment.Value,
        };
    }

    private bool _reviewing;
    private int _waitingToReview;

    /// <summary>Ein Prüffenster ist offen oder Funde warten darauf: noch nichts davon ist geschrieben.</summary>
    public bool ReviewOpen => _reviewing || _waitingToReview > 0;

    /// <summary>Beim Beenden: der Abbruch einer Suche soll ihr Prüffenster nicht über „Speichern“ legen.</summary>
    public bool HoldReviews { get; set; }

    private static bool WindowOpen => System.Windows.Application.Current.MainWindow is { IsVisible: true } w && w.WindowState != System.Windows.WindowState.Minimized;

    /// <summary>Prüffenster zeigen (bisher → neu, abwählbar) und nur das Angehakte schreiben.</summary>
    private async Task ReviewAndWriteAsync(string heading, string detail, IReadOnlyList<Proposal> proposals, string ok, string? note = null, bool wait = false, bool fromFields = false)
    {
        // nach langer Suche: läuft gerade etwas anderes, auf dessen Ende warten statt die Funde zu verwerfen
        // und liegt das Fenster im Infobereich oder in der Taskleiste, bis es wieder offen ist
        if (wait)
        {
            _waitingToReview++;
            try
            {
                if (!_reviewing) Waiting();
                while (_reviewing || HoldReviews || !Idle || !WindowOpen || DialogOpen) await Task.Delay(300);
            }
            finally { _waitingToReview--; }
        }
        else if (Waiting()) return;
        else if (_reviewing)
        {
            Show(L.T("Erst das offene Prüffenster abschließen.", "Finish the open review window first."), UiTone.Warn);
            return;
        }
        List<Accepted>? accepted;
        _reviewing = true;
        try { accepted = ReviewWindow.Show(heading, detail, proposals, ok, note); }
        finally { _reviewing = false; }
        if (accepted is null)
        {
            Show(L.T("Abgebrochen, nichts geändert.", "Cancelled, nothing changed."));
            return;
        }
        if (accepted.Count == 0)
        {
            Show(L.T("Nichts zu ändern: die Dateien haben diese Werte schon.", "Nothing to change: the files already have these values."), UiTone.Ok);
            return;
        }
        await WriteAcceptedAsync(accepted, fromFields);
    }

    /// <summary>Schreibt Tags und Cover; Fehler je Datei werden gesammelt gemeldet, alle Listen lesen die Dateien neu.</summary>
    /// <param name="fromFields">Geschrieben werden die Eingaben aus dem Tag-Bereich: nach Erfolg sind sie erledigt, sonst bleiben sie stehen.</param>
    private async Task WriteAcceptedAsync(List<Accepted> list, bool fromFields)
    {
        var (rows, texts) = (Selected, Fields.ToDictionary(f => f, f => f.Text));
        var changes = list.Sum(a => TagDiff.Changes(a.Row.Info, a.Edit).Count + (a.Cover is not null || a.RemoveCover ? 1 : 0));
        var errors = new List<string>();
        var job = StartJob(L.T($"Speichert {list.Count} Dateien", $"Saving {list.Count} files"), SymbolRegular.Save24);
        var progress = new Progress<int>(i => job.Update((double)i / list.Count, L.T($"{i} von {list.Count}", $"{i} of {list.Count}"), list[Math.Min(i, list.Count - 1)].Row.FileName));
        try
        {
        // das Cover wird vielleicht gerade noch gelesen: die Datei wäre gesperrt
        await _coverLoad;
        await Task.Run(() =>
        {
            for (var i = 0; i < list.Count; i++)
            {
                var a = list[i];
                ((IProgress<int>)progress).Report(i);
                try
                {
                    if (!a.Edit.IsEmpty) TagIo.Write(a.Row.Info.Path, a.Edit);
                    if (a.Cover is { } c) TagIo.SetCover(a.Row.Info.Path, c);
                    else if (a.RemoveCover) TagIo.RemoveCovers(a.Row.Info.Path);
                }
                catch (Exception ex)
                {
                    lock (errors) errors.Add($"{a.Row.FileName}: {ex.Message}");
                }
            }
        });
        // noch vor dem Ende: sonst ließe sich so lange nach dem alten Plan umbenennen
        await RefreshAsync([.. list.Select(a => a.Row)]);
        }
        finally
        {
            job.End();
        }
        SetSelection(Selected, keep: f => !fromFields || errors.Count > 0 || !ReferenceEquals(rows, Selected) || f.Text != texts[f]);
        OnPropertyChanged(nameof(Summary));
        RefreshRename();
        RefreshConvert();
        var ok = list.Count - errors.Count;
        if (errors.Count > 0)
            Show(L.T($"{ok} von {list.Count} Dateien gespeichert. Nicht gespeichert: ", $"{ok} of {list.Count} files saved. Not saved: ") + string.Join("; ", errors.Take(3)) + (errors.Count > 3 ? " …" : ""), UiTone.Error);
        else
            Show(L.T($"Gespeichert: {changes} Änderungen in {ok} Dateien.", $"Saved: {changes} changes in {ok} files."), UiTone.Ok);
    }

    [RelayCommand]
    private async Task SaveTags()
    {
        // Text in einem Zahlenfeld („2024-05-01“, „3/12“) würde sonst zu 0, und 0 leert das Feld
        if (new[] { FYear, FTrack, FTrackCount, FDisc, FDiscCount }.FirstOrDefault(f => f.Value is { Length: > 0 } v && !uint.TryParse(v, out _)) is { } bad)
        {
            // „von“ allein sagt nichts: das Feld davor nennen
            var name = bad == FTrackCount ? FTrack.Label + " " + bad.Label : bad == FDiscCount ? FDisc.Label + " " + bad.Label : bad.Label;
            Show(L.T($"{name}: bitte nur eine Zahl eingeben (leer = Feld leeren).", $"{name}: please enter a number only (empty = clear the field)."), UiTone.Warn);
            return;
        }
        var edit = EditFromFields();
        if (edit.IsEmpty || Selected.Count == 0)
        {
            Show(L.T("Nichts geändert: erst ein Feld oben ändern, dann speichern.", "Nothing changed: change a field above first, then save."));
            return;
        }
        if (App.Demo is not null) return;
        await ReviewAndWriteAsync(L.T("Tags speichern", "Save tags"),
            L.T($"Deine Eingaben im Tag-Bereich für {Selected.Count} Titel.", $"Your entries in the tag pane for {Selected.Count} tracks."),
            Selected.Select(r => new Proposal(r, edit)).ToList(), L.T("Speichern", "Save"), fromFields: true);
    }

    /// <summary>Getippte, noch nicht gespeicherte Tags gingen gleich verloren: zurück, verwerfen oder erst speichern. false = der Schritt unterbleibt.</summary>
    /// <param name="beforeSave">Macht vor „Speichern“ den Weg frei (beim Beenden: laufende Vorgänge abbrechen).</param>
    public async Task<bool> MayDiscardAsync(Func<Task>? beforeSave = null)
    {
        if (!HasChanges || App.Demo is not null) return true;
        // sie werden gerade gespeichert oder die Dateien verschoben: „Verwerfen“ hielte das nicht mehr auf
        if (Writing)
        {
            Waiting();
            return false;
        }
        switch (await Ask.ChooseAsync(L.T("Änderungen an den Tags speichern?", "Save the changes to the tags?"),
                    ChangedText + L.T(", aber noch nicht gespeichert.", " but not saved yet."), L.T("Zurück", "Back"), L.T("Verwerfen", "Discard"), L.T("Speichern …", "Save …")))
        {
            case 1:
                // während der Frage kann das Schreiben begonnen haben
                if (Writing)
                {
                    Waiting();
                    return false;
                }
                SetSelection(Selected);
                return true;
            case 2:
                if (beforeSave is not null) await beforeSave();
                await SaveTags();
                return !HasChanges;
            default:
                return false;
        }
    }

    [RelayCommand]
    private void RevertTags()
    {
        SetSelection(Selected);
        Show(L.T("Eingaben verworfen, die Felder zeigen wieder die Tags der Dateien.", "Entries discarded, the fields show the files' tags again."));
    }

    [RelayCommand]
    private async Task PickCover()
    {
        if (Selected.Count == 0) return;
        var dlg = new Microsoft.Win32.OpenFileDialog { Title = L.T("Cover wählen", "Choose cover"), Filter = L.T("Bilder", "Images") + "|*.jpg;*.jpeg;*.png" };
        if (dlg.ShowDialog() != true) return;
        byte[] bytes;
        try
        {
            // geräte-sicher: Standard-JPEG in der eingestellten Größe
            bytes = CoverImage.Prepare(await File.ReadAllBytesAsync(dlg.FileName), Settings.CoverSize);
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or ArgumentException or IOException or UnauthorizedAccessException)
        {
            Show(L.T("Das Bild lässt sich nicht lesen.", "The image cannot be read."), UiTone.Error);
            return;
        }
        await ReviewAndWriteAsync(L.T("Cover einbetten", "Embed cover"), L.T("Eigenes Bild: ", "Own image: ") + dlg.FileName,
            Selected.Select(r => new Proposal(r, new TagEdit(), bytes)).ToList(), L.T("Einbetten", "Embed"));
    }

    [RelayCommand]
    private async Task RemoveCover()
    {
        if (Selected.Count == 0) return;
        if (Selected.All(r => r.Info.Covers == 0))
        {
            Show(L.T("Die markierten Titel haben kein Cover.", "The marked tracks have no cover."));
            return;
        }
        await ReviewAndWriteAsync(L.T("Cover entfernen", "Remove cover"), L.T("Die eingebetteten Bilder werden aus den Dateien gelöscht.", "The embedded images are deleted from the files."),
            Selected.Select(r => new Proposal(r, new TagEdit(), RemoveCover: true)).ToList(), L.T("Entfernen", "Remove"));
    }

    private static string AlbumKey(TrackInfo f) =>
        f.Album.Length > 0 ? (f.AlbumArtist.Length > 0 ? f.AlbumArtist : f.Artist).ToLowerInvariant() + "|" + f.Album.ToLowerInvariant() : f.Path;

    /// <summary>Cover bei Deezer und iTunes suchen, je Album einmal (ohne Album je Titel); mit Fortschritt und Abbrechen.</summary>
    [RelayCommand]
    private async Task FetchCover()
    {
        if (Selected.Count == 0 || App.Demo is not null || Waiting()) return;
        // Auswahl jetzt festhalten: während der Suche kann die Liste weiter angeklickt werden
        var rows = Selected.ToList();
        var groups = rows.GroupBy(r => AlbumKey(r.Info)).ToList();
        _autoCts = new CancellationTokenSource();
        var ct = _autoCts.Token;
        Online = AutoRunning = true;
        var images = new Dictionary<string, byte[]>();
        var job = StartJob(L.T($"Sucht Cover für {groups.Count} Alben bzw. Titel", $"Searching covers for {groups.Count} albums or tracks"), SymbolRegular.Image24, _autoCts.Cancel);
        var (failed, lastError, stopped) = (0, "", "");
        try
        {
            for (var i = 0; i < groups.Count; i++)
            {
                var f = groups[i].First().Info;
                var name = f.Album.Length > 0 ? f.Album : Path.GetFileNameWithoutExtension(f.Path);
                job.SetExtra(L.T("Gefunden", "Found"), $"{images.Count}" + (failed > 0 ? L.T($" · {failed} nicht erreichbar", $" · {failed} unreachable") : ""));
                job.Update((double)i / groups.Count, L.T($"{i + 1} von {groups.Count}", $"{i + 1} of {groups.Count}"), name);
                try
                {
                    if (await Lookup.FindCoverAsync(Web, f, Settings.CoverSize, ct) is { } img) images[groups[i].Key] = img;
                }
                // ein Album nicht erreichbar oder zu langsam: weiter mit dem nächsten
                catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException || ex is TaskCanceledException && !ct.IsCancellationRequested)
                {
                    failed++;
                    lastError = ex.Message;
                }
            }
        }
        catch (OperationCanceledException)
        {
            stopped = L.T("Abgebrochen. ", "Cancelled. ");
        }
        finally
        {
            Online = AutoRunning = false;
            job.End();
        }
        var problems = failed > 0 ? L.T($" {failed} Abfragen nicht erreichbar ({lastError}).", $" {failed} lookups not reachable ({lastError}).") : "";
        if (images.Count == 0)
        {
            Show(stopped + L.T("Kein Cover gefunden (Deezer und iTunes). Album und Interpret prüfen, „Online suchen“ nehmen oder ein Bild wählen.", "No cover found (Deezer and iTunes). Check album and artist, use “Search online” or choose an image.") + problems,
                failed > 0 ? UiTone.Error : UiTone.Warn);
            return;
        }
        await ReviewAndWriteAsync(L.T("Gefundene Cover", "Covers found"),
            stopped + L.T($"Deezer oder iTunes · {images.Count} von {groups.Count} Alben bzw. Titeln gefunden · als Standard-JPEG bis {Settings.CoverSize} px", $"Deezer or iTunes · {images.Count} of {groups.Count} albums or tracks found · as standard JPEG up to {Settings.CoverSize} px"),
            rows.Where(r => images.ContainsKey(AlbumKey(r.Info))).Select(r => new Proposal(r, new TagEdit(), images[AlbumKey(r.Info)])).ToList(), L.T("Einbetten", "Embed"),
            images.Count < groups.Count ? L.T($"Für {groups.Count - images.Count} Alben bzw. Titel gab es kein Bild; sie bleiben, wie sie sind.", $"There was no image for {groups.Count - images.Count} albums or tracks; they stay as they are.") + problems : null, wait: true);
    }

    /// <summary>Suchfenster öffnen; mit dem gewählten Album und der Zuordnung weiter ins Prüffenster.</summary>
    [RelayCommand]
    private async Task FindAlbum()
    {
        if (Selected.Count == 0 || App.Demo is not null || Waiting()) return;
        // Ein Suchfenster ordnet ein Album zu; für viele Alben oder Einzeltitel auf einmal ist „Automatisch taggen“ da.
        var albums = Selected.Select(r => AlbumKey(r.Info)).Distinct().Count();
        if (albums > 1)
        {
            if (await Ask.YesAsync(L.T("Mehrere Alben markiert", "Several albums marked"),
                    L.T($"Die Markierung umfasst {albums} Alben bzw. Einzeltitel. „Online suchen“ ordnet immer ein Album zu.\n\n„Automatisch taggen“ sucht jedes Album und jeden Titel einzeln, mit Fortschritt, und zeigt vor dem Schreiben alles im Prüffenster.",
                        $"The marking covers {albums} albums or single tracks. “Search online” always assigns one album.\n\n“Tag automatically” looks up every album and track one by one, with progress, and shows everything in the review window before writing."),
                    L.T("Automatisch taggen", "Tag automatically")))
                await AutoTagAsync(Selected);
            return;
        }
        var guess = Core.Online.AutoTag.Guess(Selected[0].Info);
        var artist = FAlbumArtist.Text.Length > 0 ? FAlbumArtist.Text : FArtist.Text.Length > 0 ? FArtist.Text : guess.Artist;
        var title = FTitle.Text.Length > 0 ? FTitle.Text : guess.Title;
        var search = new SearchViewModel(Web, Selected, artist, FAlbum.Text, title);
        var w = new SearchWindow(search) { Owner = System.Windows.Application.Current.MainWindow is { IsVisible: true } m ? m : null };
        if (w.ShowDialog() != true || search.Release is not { } release) return;

        var pairs = search.Rows.Where(r => r.Choice?.Track is not null).ToList();
        byte[]? cover = null;
        if (search.TakeCover)
        {
            Online = true;
            var job = StartJob(L.T("Lädt das Cover", "Loading the cover"), SymbolRegular.Image24);
            job.Update(0, L.T($"„{release.Title}“", $"“{release.Title}”"), release.Source);
            try { cover = await Lookup.CoverAsync(Web, release, Settings.CoverSize); }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { }
            finally { Online = false; job.End(); }
        }
        var details = string.Join(" · ", new[] { release.Source, release.Artist, release.Year > 0 ? release.Year.ToString() : "", L.T($"{release.Tracks.Count} Titel", $"{release.Tracks.Count} tracks") }.Where(x => x.Length > 0))
                      + L.T($" · {pairs.Count} von {Selected.Count} Dateien zugeordnet", $" · {pairs.Count} of {Selected.Count} files assigned")
                      + (search.TakeCover ? cover is not null ? L.T(" · mit Cover", " · with cover") : L.T(" · kein Cover geladen", " · no cover loaded") : "");
        var rest = search.Rows.Where(r => r.Choice?.Track is null).Select(r => r.FileName).ToList();
        await ReviewAndWriteAsync(L.T($"„{release.Title}“ übernehmen", $"Apply “{release.Title}”"), details,
            pairs.Select(r => new Proposal(r.Row, AlbumMatch.Edit(release, r.Choice!.Track!), cover, Source: $"{release.Source} · {L.T("Titel", "track")} {r.Choice!.Track!.Number}")).ToList(),
            L.T("Übernehmen", "Apply"),
            rest.Count > 0 ? L.T($"Nicht zugeordnet, bleiben unverändert: {string.Join(", ", rest.Take(4))}{(rest.Count > 4 ? " …" : "")}", $"Not assigned, stay unchanged: {string.Join(", ", rest.Take(4))}{(rest.Count > 4 ? " …" : "")}") : null, wait: true);
    }
}
