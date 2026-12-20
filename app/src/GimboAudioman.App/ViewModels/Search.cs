using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Net.Http;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Online;
using GimboAudioman.Core.Util;

namespace GimboAudioman.App.ViewModels;

/// <summary>Ein Treffer der Online-Suche mit kleinem Cover.</summary>
public sealed record HitRow(ReleaseHit Hit, ImageSource? Thumb)
{
    public string Title => Hit.Title;
    public string Details => string.Join(" · ", new[] { Hit.Artist, Hit.Year, Hit.Tracks > 0 ? L.T($"{Hit.Tracks} Titel", $"{Hit.Tracks} tracks") : "" }
        .Where(s => !string.IsNullOrEmpty(s)));
    public string Source => Hit.Source;
    public string Score => Hit.Score > 0 ? L.T($"passt zu {Hit.Score} %", $"{Hit.Score} % match") : "";
    public string ScoreTone => Hit.Score >= 90 ? "Ok" : Hit.Score >= 70 ? "Info" : "Warn";
}

/// <summary>Ein Titel des Albums zur Auswahl; ohne Titel: die Datei bleibt unverändert.</summary>
public sealed record TrackChoice(ReleaseTrack? Track, string Label)
{
    public override string ToString() => Label;
}

/// <summary>Eine markierte Datei und der Album-Titel, den sie bekommt.</summary>
public sealed partial class AssignRow(TrackRow row) : ObservableObject
{
    public TrackRow Row { get; } = row;
    public string FileName => Row.FileName;
    public string Current => string.Join(" · ", new[] { Row.Info.Title, Row.Info.Duration > TimeSpan.Zero ? Eta.Clock(Row.Info.Duration) : "" }.Where(s => s.Length > 0));

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(State), nameof(Tone))]
    private TrackChoice? _choice;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(State), nameof(Tone))]
    private bool _twice;

    /// <summary>Hinweis, ob die Zuordnung stimmt: doppelt, Länge oder Titel weichen ab.</summary>
    public (string Text, string Tone) Check
    {
        get
        {
            if (Choice?.Track is not { } t) return (L.T("bleibt unverändert", "stays unchanged"), "Neutral");
            if (Twice) return (L.T("doppelt zugeordnet", "assigned twice"), "Error");
            var f = Row.Info;
            if (f.Duration > TimeSpan.Zero && t.Length > TimeSpan.Zero && Math.Abs((f.Duration - t.Length).TotalSeconds) > 5)
                return (L.T($"Länge {Eta.Clock(t.Length)} statt {Eta.Clock(f.Duration)}", $"length {Eta.Clock(t.Length)} instead of {Eta.Clock(f.Duration)}"), "Warn");
            if (f.Title.Length > 0 && Match.Same(f.Title, t.Title) < 0.6) return (L.T("anderer Titel", "different title"), "Warn");
            return (L.T("passt", "fits"), "Ok");
        }
    }

    public string State => Check.Text;
    public string Tone => Check.Tone;
}

/// <summary>
/// Suchfenster: bei iTunes und Deezer suchen, links die Treffer mit Cover, rechts das Album mit Titelliste.
/// Jede markierte Datei bekommt einen Titel des Albums (vorgeschlagen, änderbar); geschrieben wird erst nach dem Prüffenster.
/// </summary>
public sealed partial class SearchViewModel : ObservableObject
{
    private readonly HttpClient _http;
    private readonly Dictionary<string, Release> _cache = [];
    private int _load;

    public SearchViewModel(HttpClient http, IReadOnlyList<TrackRow> files, string artist, string album, string title)
    {
        _http = http;
        Files = files;
        (_artist, _album, _title) = (artist, album, title);
    }

    public IReadOnlyList<TrackRow> Files { get; }

    public string FilesText => Files.Count == 1
        ? L.T($"Für: {Files[0].FileName}", $"For: {Files[0].FileName}")
        : L.T($"Für {Files.Count} markierte Titel", $"For {Files.Count} marked tracks");

    [ObservableProperty]
    private string _artist;

    [ObservableProperty]
    private string _album;

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private bool _useITunes = true;

    [ObservableProperty]
    private bool _useDeezer = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanApply))]
    private bool _busy;

    [ObservableProperty]
    private string _status = "";

    [ObservableProperty]
    private string _statusTone = "Neutral";

    public ObservableCollection<HitRow> Hits { get; } = [];

    [ObservableProperty]
    private HitRow? _selectedHit;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRelease), nameof(ReleaseDetails), nameof(CanApply))]
    private Release? _release;

    [ObservableProperty]
    private ImageSource? _bigCover;

    [ObservableProperty]
    private bool _takeCover = true;

    [ObservableProperty]
    private string _assignText = "";

    public ObservableCollection<AssignRow> Rows { get; } = [];
    public ObservableCollection<TrackChoice> Choices { get; } = [];

    public bool HasRelease => Release is not null;

    public string ReleaseDetails => Release is not { } r ? "" : string.Join(" · ", new[]
    {
        r.Artist, r.Year > 0 ? r.Year.ToString() : "", r.Genre, L.T($"{r.Tracks.Count} Titel", $"{r.Tracks.Count} tracks"),
        r.Discs > 1 ? L.T($"{r.Discs} CDs", $"{r.Discs} discs") : "",
    }.Where(s => s.Length > 0));

    public bool CanApply => Release is not null && !Busy && Rows.Any(r => r.Choice?.Track is not null) && !Rows.Any(r => r.Twice);

    /// <summary>Bild aus dem Netz (WPF lädt es selbst nach); Demo: das gemalte Cover.</summary>
    public Func<string, int, ImageSource?> Image { get; init; } = (url, size) =>
        string.IsNullOrEmpty(url) ? null : new BitmapImage(new Uri(Deezer.CoverUrl(url, size)));

    [RelayCommand]
    private async Task Search()
    {
        var names = new[] { UseITunes ? "iTunes" : null, UseDeezer ? "Deezer" : null }.OfType<string>().ToList();
        if (names.Count == 0)
        {
            Say(L.T("Mindestens eine Quelle wählen.", "Choose at least one source."), "Warn");
            return;
        }
        var (artist, album, title) = (Artist.Trim(), Album.Trim(), Title.Trim());
        if (album.Length == 0 && title.Length == 0)
        {
            Say(L.T("Album oder Titel eingeben.", "Enter an album or a title."), "Warn");
            return;
        }
        Busy = true;
        Hits.Clear();
        Clear();
        // erst nach dem Leeren merken: das Leeren hebt die Auswahl auf und zählt _load hoch, sonst bliebe der Ladekreis an
        var load = _load;
        Say(L.T($"Suche bei {string.Join(" und ", names)} …", $"Searching {string.Join(" and ", names)} …"), "Info");
        try
        {
            // Ohne Album: nach dem Titel suchen und die Alben zeigen, auf denen er ist.
            List<ReleaseHit> FromTracks(List<OnlineTrack> tracks) => tracks.DistinctBy(t => t.AlbumId)
                .Select(t => new ReleaseHit(t.AlbumId, t.Album, t.Artist, "", "", 0, "", (int)(100 * Math.Min(Match.Same(title, t.Title), artist.Length > 0 ? Match.Same(artist, t.Artist) : 1))) { Cover = t.Cover })
                .ToList();
            var jobs = new List<Task<(List<ReleaseHit> Hits, string? Down)>>();
            if (UseITunes)
                jobs.Add(OrNothing("iTunes", album.Length > 0 ? new ITunes(_http).SearchAlbumsAsync(artist, album) : Task.Run(async () => FromTracks(await new ITunes(_http).SearchTracksAsync(artist, title)))));
            if (UseDeezer)
                jobs.Add(OrNothing("Deezer", album.Length > 0 ? new Deezer(_http).SearchAlbumsAsync(artist, album) : Task.Run(async () => FromTracks(await new Deezer(_http).SearchTracksAsync(artist, title)))));
            var parts = await Task.WhenAll(jobs);
            ShowHits(parts.SelectMany(p => p.Hits).OrderByDescending(h => h.Score).ToList(), parts.Select(p => p.Down).OfType<string>().ToList());
        }
        finally
        {
            // ShowHits lädt schon das erste Album und zeigt dafür den Ladekreis: den nicht ausschalten
            if (_load == load) Busy = false;
        }
    }

    /// <summary>Treffer zeigen (auch für den Bildschirmfoto-Modus) und den besten wählen.</summary>
    public void ShowHits(List<ReleaseHit> hits, List<string> down)
    {
        Hits.Clear();
        foreach (var h in hits) Hits.Add(new HitRow(h, Image(h.Cover, 250)));
        var downText = down.Count > 0 ? L.T($" Nicht erreichbar: {string.Join(", ", down)}.", $" Not reachable: {string.Join(", ", down)}.") : "";
        if (hits.Count == 0)
            Say(L.T("Nichts gefunden. Schreibweise prüfen, weniger eingeben oder Album leer lassen und nach dem Titel suchen.", "Nothing found. Check the spelling, enter less or leave the album empty and search by title.") + downText, "Warn");
        else
            Say(L.T($"{hits.Count} Treffer, der passendste zuerst. Links ein Album wählen, rechts die Zuordnung prüfen.", $"{hits.Count} matches, best first. Pick an album on the left, check the assignment on the right.") + downText, down.Count > 0 ? "Warn" : "Neutral");
        SelectedHit = Hits.FirstOrDefault();
    }

    /// <summary>Bildschirmfoto-Modus: Album schon bekannt, nichts aus dem Netz.</summary>
    public void Remember(Release r) => _cache[r.Id] = r;

    private static async Task<(List<ReleaseHit> Hits, string? Down)> OrNothing(string source, Task<List<ReleaseHit>> search)
    {
        try { return (await search, null); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException) { return ([], source); }
    }

    partial void OnSelectedHitChanged(HitRow? value) => _ = LoadAsync(value);

    private async Task LoadAsync(HitRow? hit)
    {
        var my = ++_load;
        Clear();
        if (hit is null) return;
        BigCover = Image(hit.Hit.Cover, 600);
        try
        {
            if (!_cache.TryGetValue(hit.Hit.Id, out var r))
            {
                Busy = true;
                r = await Lookup.GetReleaseAsync(_http, hit.Hit.Id);
                _cache[hit.Hit.Id] = r;
            }
            if (my != _load) return;
            Show(r);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            if (my == _load) Say(L.T("Album nicht ladbar: ", "Album could not be loaded: ") + ex.Message, "Error");
        }
        finally
        {
            if (my == _load) Busy = false;
        }
    }

    private void Clear()
    {
        foreach (var row in Rows) row.PropertyChanged -= OnRowChanged;
        Rows.Clear();
        Choices.Clear();
        Release = null;
        BigCover = null;
        AssignText = "";
    }

    private void Show(Release r)
    {
        var none = new TrackChoice(null, L.T("– nicht ändern –", "– don't change –"));
        Choices.Add(none);
        var choiceOf = new Dictionary<ReleaseTrack, TrackChoice>();
        foreach (var t in r.Tracks)
        {
            var nr = r.Discs > 1 ? $"{t.Disc}-{t.Number:00}" : $"{t.Number:00}";
            var who = t.Artist.Length > 0 && Match.Same(t.Artist, r.Artist) < 1 ? $" – {t.Artist}" : "";
            var len = t.Length > TimeSpan.Zero ? $"  ({Eta.Clock(t.Length)})" : "";
            Choices.Add(choiceOf[t] = new TrackChoice(t, $"{nr}  {t.Title}{who}{len}"));
        }
        var match = AlbumMatch.Match(Files.Select(f => f.Info).ToList(), r);
        foreach (var f in Files)
        {
            var row = new AssignRow(f) { Choice = match.TryGetValue(f.Info, out var t) ? choiceOf[t] : none };
            row.PropertyChanged += OnRowChanged;
            Rows.Add(row);
        }
        Release = r;
        UpdateAssign();
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AssignRow.Choice)) UpdateAssign();
    }

    private void UpdateAssign()
    {
        var used = Rows.Where(r => r.Choice?.Track is not null).GroupBy(r => r.Choice!.Track).Where(g => g.Count() > 1).SelectMany(g => g).ToHashSet();
        foreach (var r in Rows) r.Twice = used.Contains(r);
        int on = Rows.Count(r => r.Choice?.Track is not null), warn = Rows.Count(r => r.Tone is "Warn" or "Error");
        AssignText = L.T($"{on} von {Rows.Count} Dateien zugeordnet", $"{on} of {Rows.Count} files assigned")
                     + (warn > 0 ? L.T($" · {warn} bitte prüfen", $" · {warn} to check") : "");
        OnPropertyChanged(nameof(CanApply));
    }

    private void Say(string text, string tone) => (Status, StatusTone) = (text, tone);
}
