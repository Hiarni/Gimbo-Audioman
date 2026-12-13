using System.Collections.ObjectModel;
using System.Net.Http;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Online;
using GimboAudioman.Core.Util;
using Wpf.Ui.Controls;

namespace GimboAudioman.App.ViewModels;

/// <summary>Ein Feld des Tag-Bereichs: gemeinsamer Wert der Auswahl oder „verschieden“.</summary>
public sealed partial class TagField(Func<TrackInfo, string> get) : ObservableObject
{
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
    }

    public string? Value => Changed ? Text.Trim() : null;
}

public sealed partial class MainViewModel
{
    private static HttpClient? _web;
    private static HttpClient Web => _web ??= MusicBrainz.CreateClient(App.VersionText);

    public List<TrackRow> Selected { get; private set; } = [];

    public TagField FTitle { get; } = new(t => t.Title);
    public TagField FArtist { get; } = new(t => t.Artist);
    public TagField FAlbumArtist { get; } = new(t => t.AlbumArtist);
    public TagField FAlbum { get; } = new(t => t.Album);
    public TagField FYear { get; } = new(t => t.Year > 0 ? t.Year.ToString() : "");
    public TagField FTrack { get; } = new(t => t.Track > 0 ? t.Track.ToString() : "");
    public TagField FDisc { get; } = new(t => t.Disc > 0 ? t.Disc.ToString() : "");
    public TagField FGenre { get; } = new(t => t.Genre);

    private IEnumerable<TagField> Fields => [FTitle, FArtist, FAlbumArtist, FAlbum, FYear, FTrack, FDisc, FGenre];

    [ObservableProperty]
    private BitmapSource? _cover;

    [ObservableProperty]
    private string _coverInfo = "";

    [ObservableProperty]
    private string _selectionText = "";

    public bool HasSelection => Selected.Count > 0;
    public bool SingleSelection => Selected.Count == 1;

    public ObservableCollection<HitRow> Hits { get; } = [];

    [ObservableProperty]
    private HitRow? _selectedHit;

    [ObservableProperty]
    private string _hitsText = "";

    [ObservableProperty]
    private bool _online;

    [ObservableProperty]
    private bool _embedCover = true;

    public void SetSelection(IEnumerable<TrackRow> rows)
    {
        Selected = rows.ToList();
        var infos = Selected.Select(r => r.Info).ToList();
        foreach (var f in Fields) f.Load(infos);
        SelectionText = Selected.Count switch
        {
            0 => L.T("Nichts markiert", "Nothing marked"),
            1 => Selected[0].FileName,
            var n => L.T($"{n} Titel markiert", $"{n} tracks marked"),
        };
        Hits.Clear();
        HitsText = "";
        LoadCover();
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(SingleSelection));
    }

    private void LoadCover()
    {
        Cover = null;
        if (Selected.Count == 0)
        {
            CoverInfo = "";
            return;
        }
        var counts = Selected.Select(r => r.Info.Covers).Distinct().ToList();
        if (Selected[0].Info.Covers == 0)
        {
            CoverInfo = counts.Count > 1 ? L.T("Cover unterschiedlich", "Covers differ") : L.T("Kein Cover", "No cover");
            return;
        }
        var bytes = App.Demo?.CoverFor(Selected[0].Info) ?? TagIo.ReadCover(Selected[0].Info.Path);
        Cover = ToImage(bytes);
        CoverInfo = Cover is null ? L.T("Cover nicht lesbar", "Cover unreadable")
            : $"{Cover.PixelWidth} × {Cover.PixelHeight} · {Fmt(bytes!.Length)}" + (Selected.Count > 1 && counts.Count > 1 ? L.T(" · nicht bei allen", " · not on all") : "");
    }

    internal static string Fmt(long bytes) => bytes >= 1 << 20 ? $"{bytes / 1048576.0:0.0} MB" : $"{Math.Max(1, bytes / 1024)} KB";

    public static BitmapSource? ToImage(byte[]? bytes)
    {
        if (bytes is null || bytes.Length == 0) return null;
        try
        {
            var img = new BitmapImage();
            img.BeginInit();
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.StreamSource = new MemoryStream(bytes);
            img.EndInit();
            img.Freeze();
            return img;
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or InvalidOperationException)
        {
            return null;
        }
    }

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
            Disc = Num(FDisc),
            Genre = FGenre.Value,
        };
    }

    /// <summary>Prüffenster zeigen (bisher → neu, abwählbar) und nur das Angehakte schreiben.</summary>
    private async Task ReviewAndWriteAsync(string heading, string detail, IReadOnlyList<Proposal> proposals, string ok, string? note = null)
    {
        var accepted = ReviewWindow.Show(heading, detail, proposals, ok, note);
        if (accepted is null)
        {
            Show(L.T("Abgebrochen, nichts geändert.", "Cancelled, nothing changed."));
            return;
        }
        if (accepted.Count == 0)
        {
            Show(L.T("Nichts zu ändern: die Dateien haben diese Werte schon.", "Nothing to change: the files already have these values."), InfoBarSeverity.Success);
            return;
        }
        await WriteAcceptedAsync(accepted);
    }

    /// <summary>Schreibt Tags und Cover; Fehler je Datei werden gesammelt gemeldet, alle Listen lesen die Dateien neu.</summary>
    private async Task WriteAcceptedAsync(List<Accepted> list)
    {
        var changes = list.Sum(a => TagDiff.Changes(a.Row.Info, a.Edit).Count + (a.Cover is not null || a.RemoveCover ? 1 : 0));
        var errors = new List<string>();
        await Task.Run(() =>
        {
            foreach (var a in list)
            {
                try
                {
                    if (!a.Edit.IsEmpty) TagIo.Write(a.Row.Info.Path, a.Edit);
                    if (a.Cover is { } c) TagIo.SetCover(a.Row.Info.Path, c);
                    else if (a.RemoveCover) TagIo.RemoveCovers(a.Row.Info.Path);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or TagLib.CorruptFileException or TagLib.UnsupportedFormatException or NotSupportedException)
                {
                    lock (errors) errors.Add($"{a.Row.FileName}: {ex.Message}");
                }
            }
        });
        foreach (var a in list) Refresh(a.Row);
        SetSelection(Selected);
        OnPropertyChanged(nameof(Summary));
        RefreshRename();
        RefreshConvert();
        var ok = list.Count - errors.Count;
        if (errors.Count > 0)
            Show(L.T($"{ok} von {list.Count} Dateien gespeichert. Nicht gespeichert: ", $"{ok} of {list.Count} files saved. Not saved: ") + string.Join("; ", errors.Take(3)) + (errors.Count > 3 ? " …" : ""), InfoBarSeverity.Error);
        else
            Show(L.T($"Gespeichert: {changes} Änderungen in {ok} Dateien.", $"Saved: {changes} changes in {ok} files."), InfoBarSeverity.Success);
    }

    [RelayCommand]
    private async Task SaveTags()
    {
        var edit = EditFromFields();
        if (edit.IsEmpty || Selected.Count == 0)
        {
            Show(L.T("Nichts geändert: erst ein Feld oben ändern, dann speichern.", "Nothing changed: change a field above first, then save."));
            return;
        }
        if (App.Demo is not null) return;
        await ReviewAndWriteAsync(L.T("Tags speichern", "Save tags"),
            L.T($"Deine Eingaben im Tag-Bereich für {Selected.Count} Titel.", $"Your entries in the tag pane for {Selected.Count} tracks."),
            Selected.Select(r => new Proposal(r, edit)).ToList(), L.T("Speichern", "Save"));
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
        var bytes = await File.ReadAllBytesAsync(dlg.FileName);
        if (ToImage(bytes) is null)
        {
            Show(L.T("Das Bild lässt sich nicht lesen.", "The image cannot be read."), InfoBarSeverity.Error);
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

    /// <summary>Cover aus dem Cover Art Archive (über die MusicBrainz-Album-Kennung); ohne Kennung bei Deezer nach Album oder Titel.</summary>
    [RelayCommand]
    private async Task FetchCover()
    {
        if (Selected.Count == 0) return;
        // Je Album einmal suchen: MusicBrainz-Kennung, sonst Albuminterpret + Album, ohne Album je Titel
        static string Key(TrackInfo f) => f.ReleaseId.Length > 0 ? f.ReleaseId
            : f.Album.Length > 0 ? (f.AlbumArtist.Length > 0 ? f.AlbumArtist : f.Artist) + "|" + f.Album : f.Path;
        Online = true;
        try
        {
            var images = new Dictionary<string, byte[]>();
            foreach (var g in Selected.GroupBy(r => Key(r.Info)))
            {
                var f = g.First().Info;
                var img = f.ReleaseId.Length > 0 ? await CoverArt.FrontAsync(Web, f.ReleaseId, null, Settings.CoverSize) : null;
                img ??= await Lookup.FindCoverAsync(Web, f, Settings.CoverSize);
                if (img is not null) images[g.Key] = img;
            }
            if (images.Count == 0)
            {
                Show(L.T("Kein Cover gefunden (Cover Art Archive, iTunes und Deezer). Album und Interpret prüfen oder ein Bild wählen.", "No cover found (Cover Art Archive, iTunes and Deezer). Check album and artist or choose an image."), InfoBarSeverity.Warning);
                return;
            }
            var groups = Selected.GroupBy(r => Key(r.Info)).Count();
            Online = false;
            await ReviewAndWriteAsync(L.T("Gefundene Cover", "Covers found"),
                L.T($"Cover Art Archive (MusicBrainz), iTunes oder Deezer · {images.Count} von {groups} Alben gefunden.", $"Cover Art Archive (MusicBrainz), iTunes or Deezer · {images.Count} of {groups} albums found."),
                Selected.Where(r => images.ContainsKey(Key(r.Info))).Select(r => new Proposal(r, new TagEdit(), images[Key(r.Info)])).ToList(), L.T("Einbetten", "Embed"),
                images.Count < groups ? L.T("Für die übrigen Alben gab es kein Bild; sie bleiben, wie sie sind.", "There was no image for the other albums; they stay as they are.") : null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            Show(L.T("Cover-Suche nicht erreichbar: ", "Cover lookup not reachable: ") + ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            Online = false;
        }
    }

    [RelayCommand]
    private async Task FindAlbum()
    {
        if (Selected.Count == 0) return;
        var guess = Core.Online.AutoTag.Guess(Selected[0].Info);
        var artist = FAlbumArtist.Text.Length > 0 ? FAlbumArtist.Text : FArtist.Text.Length > 0 ? FArtist.Text : guess.Artist;
        var album = FAlbum.Text;
        var title = FTitle.Text.Length > 0 ? FTitle.Text : guess.Title;
        // Alle drei Quellen zugleich; was ausgelastet ist, fehlt nur in der Liste. Beste Treffer zuerst.
        static List<ReleaseHit> Hits(List<OnlineTrack> tracks) => tracks.DistinctBy(t => t.AlbumId)
            .Select(t => new ReleaseHit(t.AlbumId, t.Album, t.Artist, "", "", 0, Lookup.SourceOf(t.AlbumId), 0) { Cover = t.Cover }).ToList();
        await SearchAsync(async ct =>
        {
            var parts = await Task.WhenAll(album.Length > 0
                ? [OrNothing("MusicBrainz", new MusicBrainz(Web).SearchReleasesAsync(artist, album, Selected.Count, ct)),
                   OrNothing("iTunes", new ITunes(Web).SearchAlbumsAsync(artist, album, ct)),
                   OrNothing("Deezer", new Deezer(Web).SearchAlbumsAsync(artist, album, ct))]
                : new[]
                  {
                      OrNothing("MusicBrainz", new MusicBrainz(Web).SearchRecordingsAsync(artist, title, ct)),
                      OrNothing("iTunes", Task.Run(async () => Hits(await new ITunes(Web).SearchTracksAsync(artist, title, ct)), ct)),
                      OrNothing("Deezer", Task.Run(async () => Hits(await new Deezer(Web).SearchTracksAsync(artist, title, ct)), ct)),
                  });
            var down = parts.Where(p => p.Down is not null).Select(p => p.Down!).ToList();
            if (down.Count > 0)
                Show(L.T($"Nicht erreichbar oder ausgelastet: {string.Join(", ", down)}. Gezeigt wird, was die anderen Quellen fanden.",
                         $"Not reachable or busy: {string.Join(", ", down)}. Showing what the other sources found."), InfoBarSeverity.Warning);
            return parts.SelectMany(p => p.Hits).OrderByDescending(h => h.Score).ToList();
        });
    }

    /// <summary>Eine Quelle ausgelastet (503, 429) oder weg: ohne ihre Treffer weiter.</summary>
    private static async Task<(List<ReleaseHit> Hits, string? Down)> OrNothing(string source, Task<List<ReleaseHit>> search)
    {
        try { return (await search, null); }
        catch (HttpRequestException) { return ([], source); }
    }

    private async Task SearchAsync(Func<CancellationToken, Task<List<ReleaseHit>>> search)
    {
        Online = true;
        Hits.Clear();
        HitsText = L.T("Suche bei MusicBrainz, iTunes und Deezer …", "Searching MusicBrainz, iTunes and Deezer …");
        try
        {
            var hits = await search(CancellationToken.None);
            foreach (var h in hits) Hits.Add(new HitRow(h));
            SelectedHit = Hits.FirstOrDefault();
            HitsText = hits.Count == 0 ? L.T("Nichts gefunden. Album und Interpret prüfen.", "Nothing found. Check album and artist.")
                : L.T($"{hits.Count} Treffer. Passenden wählen, „Übernehmen“ zeigt vor dem Schreiben jede Änderung.", $"{hits.Count} matches. Pick the right one, “Apply” shows every change before writing.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            HitsText = "";
            Show(L.T("Online-Suche nicht erreichbar: ", "Online lookup not reachable: ") + ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            Online = false;
        }
    }

    /// <summary>Album übernehmen: Titel der Auswahl den Titeln des Albums zuordnen, Tags schreiben, auf Wunsch Cover dazu.</summary>
    [RelayCommand]
    private async Task ApplyHit()
    {
        if (SelectedHit is null || Selected.Count == 0) return;
        Online = true;
        try
        {
            var release = await Lookup.GetReleaseAsync(Web, SelectedHit.Hit.Id);
            var match = AlbumMatch.Match(Selected.Select(r => r.Info).ToList(), release);
            if (match.Count == 0)
            {
                Show(L.T("Keine Datei passt zu einem Titel dieses Albums.", "No file matches a track of this album."), InfoBarSeverity.Warning);
                return;
            }
            byte[]? cover = null;
            if (EmbedCover)
            {
                try { cover = await Lookup.CoverAsync(Web, release, Settings.CoverSize); }
                catch (HttpRequestException) { }
            }
            var missing = Selected.Where(r => !match.ContainsKey(r.Info)).Select(r => r.FileName).ToList();
            var source = release.Source;
            var details = string.Join(" · ", new[] { source, release.Artist, release.Year > 0 ? release.Year.ToString() : "", L.T($"{release.Tracks.Count} Titel", $"{release.Tracks.Count} tracks") }.Where(x => x.Length > 0));
            Online = false;
            await ReviewAndWriteAsync(L.T($"„{release.Title}“ übernehmen", $"Apply “{release.Title}”"),
                details + L.T($" · {match.Count} von {Selected.Count} Dateien zugeordnet", $" · {match.Count} of {Selected.Count} files matched")
                + (EmbedCover ? cover is not null ? L.T(" · mit Cover", " · with cover") : L.T(" · kein Cover gefunden", " · no cover found") : ""),
                Selected.Where(r => match.ContainsKey(r.Info)).Select(r => new Proposal(r, AlbumMatch.Edit(release, match[r.Info]), cover, Source: $"{source} · {L.T("Titel", "track")} {match[r.Info].Number}")).ToList(),
                L.T("Übernehmen", "Apply"),
                missing.Count > 0 ? L.T($"Ohne passenden Titel, bleiben unverändert: {string.Join(", ", missing.Take(4))}{(missing.Count > 4 ? " …" : "")}", $"No matching track, stay unchanged: {string.Join(", ", missing.Take(4))}{(missing.Count > 4 ? " …" : "")}") : null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            Show(L.T("Online-Suche nicht erreichbar: ", "Online lookup not reachable: ") + ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            Online = false;
        }
    }
}
