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

    private static string Fmt(long bytes) => bytes >= 1 << 20 ? $"{bytes / 1048576.0:0.0} MB" : $"{Math.Max(1, bytes / 1024)} KB";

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

    /// <summary>Schreibt in alle gewählten Dateien; Fehler je Datei werden gesammelt gemeldet.</summary>
    private async Task<int> WriteAsync(Func<TrackRow, Action?> work, string done)
    {
        var errors = new List<string>();
        var rows = Selected.ToList();
        var jobs = rows.Select(r => (r, work(r))).Where(x => x.Item2 is not null).ToList();
        await Task.Run(() =>
        {
            foreach (var (r, a) in jobs)
            {
                try { a!(); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or TagLib.CorruptFileException or TagLib.UnsupportedFormatException or NotSupportedException)
                {
                    lock (errors) errors.Add($"{r.FileName}: {ex.Message}");
                }
            }
        });
        foreach (var (r, _) in jobs) Refresh(r);
        SetSelection(rows);
        OnPropertyChanged(nameof(Summary));
        if (errors.Count > 0) Show(L.T("Nicht gespeichert: ", "Not saved: ") + string.Join("; ", errors.Take(3)) + (errors.Count > 3 ? " …" : ""), InfoBarSeverity.Error);
        else Show(done, InfoBarSeverity.Success);
        return jobs.Count - errors.Count;
    }

    [RelayCommand]
    private async Task SaveTags()
    {
        var edit = EditFromFields();
        if (edit.IsEmpty || Selected.Count == 0) return;
        if (App.Demo is not null) return;
        await WriteAsync(r => () => TagIo.Write(r.Info.Path, edit), L.T($"Tags von {Selected.Count} Titeln gespeichert.", $"Tags of {Selected.Count} tracks saved."));
    }

    [RelayCommand]
    private void RevertTags() => SetSelection(Selected);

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
        await WriteAsync(r => () => TagIo.SetCover(r.Info.Path, bytes), L.T("Cover eingebettet.", "Cover embedded."));
    }

    [RelayCommand]
    private async Task RemoveCover()
    {
        if (Selected.Count == 0) return;
        await WriteAsync(r => r.Info.Covers > 0 ? () => TagIo.RemoveCovers(r.Info.Path) : null, L.T("Cover entfernt.", "Cover removed."));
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
                Show(L.T("Kein Cover gefunden (Cover Art Archive und Deezer). Album und Interpret prüfen oder ein Bild wählen.", "No cover found (Cover Art Archive and Deezer). Check album and artist or choose an image."), InfoBarSeverity.Warning);
                return;
            }
            await WriteAsync(r => images.TryGetValue(Key(r.Info), out var b) ? () => TagIo.SetCover(r.Info.Path, b) : null,
                L.T($"Cover geholt und eingebettet ({images.Count} von {Selected.GroupBy(r => Key(r.Info)).Count()}).", $"Cover fetched and embedded ({images.Count} of {Selected.GroupBy(r => Key(r.Info)).Count()})."));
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
        // Erst MusicBrainz, dahinter Deezer (kennt viele Singles und Sampler, die MusicBrainz fehlen)
        await SearchAsync(album.Length > 0
            ? async ct => [.. await MbOrNothing(new MusicBrainz(Web).SearchReleasesAsync(artist, album, Selected.Count, ct)), .. await new Deezer(Web).SearchAlbumsAsync(artist, album, ct)]
            : async ct => [.. await MbOrNothing(new MusicBrainz(Web).SearchRecordingsAsync(artist, title, ct)),
                           .. (await new Deezer(Web).SearchTracksAsync(artist, title, ct)).DistinctBy(t => t.AlbumId)
                               .Select(t => new ReleaseHit(Deezer.Prefix + t.AlbumId, t.Album, t.Artist, "", "", 0, "Deezer", 0) { Cover = t.Cover })]);
    }

    /// <summary>MusicBrainz ausgelastet (503) oder weg: ohne seine Treffer weiter, Deezer sucht trotzdem.</summary>
    private async Task<List<ReleaseHit>> MbOrNothing(Task<List<ReleaseHit>> mb)
    {
        try { return await mb; }
        catch (HttpRequestException)
        {
            Show(L.T("MusicBrainz ist gerade ausgelastet, gezeigt werden nur Treffer von Deezer.", "MusicBrainz is busy right now, only Deezer results are shown."), InfoBarSeverity.Warning);
            return [];
        }
    }

    private async Task SearchAsync(Func<CancellationToken, Task<List<ReleaseHit>>> search)
    {
        Online = true;
        Hits.Clear();
        HitsText = L.T("Suche bei MusicBrainz …", "Searching MusicBrainz …");
        try
        {
            var hits = await search(CancellationToken.None);
            foreach (var h in hits) Hits.Add(new HitRow(h));
            SelectedHit = Hits.FirstOrDefault();
            HitsText = hits.Count == 0 ? L.T("Nichts gefunden. Album und Interpret prüfen.", "Nothing found. Check album and artist.")
                : L.T($"{hits.Count} Alben gefunden. Passendes wählen und übernehmen.", $"{hits.Count} albums found. Pick the right one and apply it.");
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
            var missing = Selected.Count - match.Count;
            await WriteAsync(r => match.TryGetValue(r.Info, out var t) ? () =>
            {
                TagIo.Write(r.Info.Path, AlbumMatch.Edit(release, t));
                if (cover is not null) TagIo.SetCover(r.Info.Path, cover);
            } : null, L.T($"„{release.Title}“ übernommen: {match.Count} Titel", $"“{release.Title}” applied: {match.Count} tracks")
                     + (cover is not null ? L.T(" mit Cover", " with cover") : EmbedCover ? L.T(", kein Cover gefunden", ", no cover found") : "")
                     + (missing > 0 ? L.T($", {missing} ohne passenden Titel.", $", {missing} without a matching track.") : "."));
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
