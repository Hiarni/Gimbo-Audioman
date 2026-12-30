using CommunityToolkit.Mvvm.ComponentModel;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Rename;
using GimboAudioman.Core.Util;

namespace GimboAudioman.App.ViewModels;

/// <summary>Eine Zeile der Bibliothek.</summary>
public sealed partial class TrackRow(TrackInfo info, string? error = null) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(Artist), nameof(Album), nameof(Nr), nameof(Format), nameof(Quality), nameof(QualityTone), nameof(FileName), nameof(Untagged), nameof(Year), nameof(Genre), nameof(HasCover), nameof(Sort))]
    private TrackInfo _info = info;

    partial void OnInfoChanged(TrackInfo value)
    {
        // Cover kann sich geändert haben: Vorschaubild beim nächsten Anzeigen neu laden
        ThumbCache.Remove(ThumbKey);
        _thumbLoaded = false;
        _thumb = null;
        OnPropertyChanged(nameof(Thumb));
    }

    /// <summary>Gruppe beim Filter „Doppelte“ (gleiche Nummer = gleiches Lied), sonst 0.</summary>
    [ObservableProperty]
    private int _dupGroup;

    private System.Windows.Media.ImageSource? _thumb;
    private bool _thumbLoaded;
    private static readonly SemaphoreSlim ThumbGate = new(2);

    // shortcut: ein Bild je Ordner und Album statt je Datei (20 000 Titel kosteten sonst über 300 MB); ein Titel mit eigenem
    // Cover im selben Album zeigt in der Liste das des Albums. Je Datei laden, falls das stört.
    private static readonly Dictionary<string, Task<System.Windows.Media.ImageSource?>> ThumbCache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Beim Neuladen: Cover können außerhalb geändert worden sein.</summary>
    public static void ForgetThumbs() => ThumbCache.Clear();

    private string ThumbKey => Info.Album.Length > 0 ? Path.GetDirectoryName(Info.Path) + "|" + Info.Album : Info.Path;

    /// <summary>Kleines Cover für die Liste; wird erst geladen, wenn die Zeile sichtbar wird (Liste virtualisiert).</summary>
    public System.Windows.Media.ImageSource? Thumb
    {
        get
        {
            if (!_thumbLoaded && Info.Covers > 0 && App.Demo is null)
            {
                _thumbLoaded = true;
                _ = LoadThumbAsync(Info.Path);
            }
            return _thumb ?? (App.Demo is not null && Info.Covers > 0 ? App.Demo.Thumb(Info) : null);
        }
    }

    private async Task LoadThumbAsync(string path)
    {
        // nur auf dem UI-Thread (Getter von Thumb): das Wörterbuch braucht keine Sperre
        if (!ThumbCache.TryGetValue(ThumbKey, out var load)) ThumbCache[ThumbKey] = load = ReadThumbAsync(path);
        var img = await load;
        if (path != Info.Path) return;
        _thumb = img;
        OnPropertyChanged(nameof(Thumb));
    }

    private static async Task<System.Windows.Media.ImageSource?> ReadThumbAsync(string path)
    {
        await ThumbGate.WaitAsync();
        try { return await Task.Run(() => (System.Windows.Media.ImageSource?)Picture.Decode(TagIo.ReadCover(path), 64)?.Image); }
        finally { ThumbGate.Release(); }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Quality), nameof(QualityTone))]
    private string? _error = error;

    /// <summary>Markiert (Umbenennen, Konvertieren): nur markierte Dateien werden bearbeitet.</summary>
    [ObservableProperty]
    private bool _isChecked = true;

    public string Title => Info.Title.Length > 0 ? Info.Title : Path.GetFileNameWithoutExtension(Info.Path);
    public bool Untagged => Info.Title.Length == 0;
    public string Artist => Info.Artist;
    public string Album => Info.Album;
    public string Nr => Info.Track > 0 ? Info.Track.ToString("00") : "";
    public string FileName => Path.GetFileName(Info.Path);
    public string Format => Codecs.Name(Info.Codec);
    public string Year => Info.Year > 0 ? Info.Year.ToString() : "";
    public string Genre => Info.Genre;
    public bool HasCover => Info.Covers > 0;

    /// <summary>Sortierschlüssel je Spalte (Nummern zweistellig, damit 2 vor 10 kommt).</summary>
    public TrackSort Sort => new(this);

    public string Quality => Error is not null ? L.T("nicht lesbar", "unreadable")
        : Info.Lossless ? L.T("verlustfrei", "lossless")
        : Info.Bitrate > 0 ? $"{Info.Bitrate} kbit/s" : "–";

    /// <summary>Ton des Qualitäts-Chips: grün verlustfrei, gelb verlustbehaftet (nicht mehr komprimieren), rot nicht lesbar.</summary>
    public string QualityTone => Error is not null ? "Error" : Info.Lossless ? "Ok" : "Warn";

    public bool Matches(string search) =>
        search.Length == 0
        || Title.Contains(search, StringComparison.CurrentCultureIgnoreCase)
        || Artist.Contains(search, StringComparison.CurrentCultureIgnoreCase)
        || Album.Contains(search, StringComparison.CurrentCultureIgnoreCase)
        || FileName.Contains(search, StringComparison.CurrentCultureIgnoreCase);
}

/// <summary>Sortierschlüssel einer Zeile für die Spaltenköpfe der Bibliothek.</summary>
public sealed class TrackSort(TrackRow r)
{
    public string Title => r.Title;
    public string Artist => r.Artist;
    /// <summary>Album, dann CD und Nummer: ein Album bleibt in seiner Reihenfolge.</summary>
    public string Album => $"{r.Album}\u0001{r.Info.Disc:000}{r.Info.Track:0000}";
    public uint Nr => r.Info.Track;
    public string Format => r.Format;
    public int Quality => r.Info.Lossless ? 100000 : r.Info.Bitrate;
    public uint Year => r.Info.Year;
    public string Genre => r.Genre;
    public int Cover => r.Info.Covers > 0 ? 1 : 0;
}

/// <param name="newRoot">Wozu „Neu“ relativ gezeigt wird: der Zielordner, sonst der Quellordner.</param>
public sealed class RenameRow(RenameItem item, string root, TrackRow track, string? newRoot = null) : ObservableObject
{
    /// <summary>Wie geplant, wenn alle Dateien markiert sind.</summary>
    public RenameItem Planned { get; } = item;

    /// <summary>Mit den jetzigen Haken: Konflikt, wenn das Ziel einer nicht markierten Datei gehört.</summary>
    public RenameItem Item
    {
        get => _item;
        set
        {
            if (_item == value) return;
            _item = value;
            OnPropertyChanged(string.Empty);
        }
    }
    private RenameItem _item = item;
    /// <summary>Die Datei dahinter; ihr Haken entscheidet, ob sie umbenannt wird.</summary>
    public TrackRow Track { get; } = track;
    public string Old { get; } = Rel(item.Old, root);
    public string New { get; } = Rel(item.New, newRoot ?? root);

    /// <summary>„Neu“ in drei Teilen: gleicher Anfang, geänderter Teil (hervorgehoben), gleiches Ende.</summary>
    public string NewHead => Split().Head;
    public string NewMid => Split().Mid;
    public string NewTail => Split().Tail;

    private (string Head, string Mid, string Tail) Split()
    {
        if (Item.State != RenameState.Ok) return (New, "", "");
        int a = 0, max = Math.Min(Old.Length, New.Length);
        while (a < max && Old[a] == New[a]) a++;
        int b = 0;
        while (b < max - a && Old[^(b + 1)] == New[^(b + 1)]) b++;
        return (New[..a], New[a..(New.Length - b)], New[(New.Length - b)..]);
    }

    public string State => Item.State switch
    {
        RenameState.Conflict => L.T("Ziel belegt", "target taken"),
        RenameState.Unchanged => L.T("unverändert", "unchanged"),
        _ => L.T("neu", "new"),
    };

    public string Tone => Item.State switch
    {
        RenameState.Conflict => "Warn",
        RenameState.Unchanged => "Neutral",
        _ => "Accent",
    };

    private static string Rel(string path, string root)
    {
        var r = Path.GetRelativePath(root, path);
        // Ordner dürfen selbst mit Punkten beginnen („...Baby One More Time“)
        return r == ".." || r.StartsWith(@"..\", StringComparison.Ordinal) || Path.IsPathRooted(r) ? path : r;
    }
}

public sealed partial class ConvertRow(ConvertPlan plan, TrackRow track) : ObservableObject
{
    public ConvertPlan Plan { get; } = plan;
    /// <summary>Die Datei dahinter; ihr Haken entscheidet, ob sie umgewandelt wird.</summary>
    public TrackRow Track { get; } = track;
    /// <summary>In diesem Durchgang schon umgewandelt: ein zweiter Klick auf „Umwandeln“ nimmt nur den Rest.</summary>
    public bool Done { get; set; }
    public bool Todo => Track.IsChecked && !Done && Plan.Action != ConvertAction.Skip;
    public string Name { get; } = Path.GetFileName(plan.Source.Path);
    public string Source { get; } = Codecs.Name(plan.Source.Codec) + (plan.Source.Lossless ? "" : plan.Source.Bitrate > 0 ? $" · {plan.Source.Bitrate} kbit/s" : "");

    [ObservableProperty]
    private string _state = plan.Action switch
    {
        ConvertAction.Skip => L.T("übersprungen: ", "skipped: ") + Converter.ReasonText(plan.Reason),
        ConvertAction.Remux => L.T("nur Container", "container only"),
        _ => L.T("wird umgewandelt", "will be converted"),
    };

    [ObservableProperty]
    private string _tone = plan.Action switch
    {
        // gewollt Übersprungenes ist kein Warnfall; gelb nur, wenn das Ziel schon da ist. Was umgewandelt wird, trägt die Akzentfarbe.
        ConvertAction.Skip => plan.Reason == SkipReason.TargetExists ? "Warn" : "Neutral",
        ConvertAction.Remux => "Info",
        _ => "Accent",
    };
}
