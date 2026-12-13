using CommunityToolkit.Mvvm.ComponentModel;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Rename;
using GimboAudioman.Core.Util;

namespace GimboAudioman.App.ViewModels;

/// <summary>Eine Zeile der Bibliothek.</summary>
public sealed partial class TrackRow(TrackInfo info, string? error = null) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(Artist), nameof(Album), nameof(Nr), nameof(Format), nameof(Quality), nameof(QualityTone), nameof(FileName))]
    private TrackInfo _info = info;

    [ObservableProperty]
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

/// <param name="newRoot">Wozu „Neu“ relativ gezeigt wird: der Zielordner, sonst der Quellordner.</param>
public sealed class RenameRow(RenameItem item, string root, TrackRow track, string? newRoot = null)
{
    public RenameItem Item { get; } = item;
    /// <summary>Die Datei dahinter; ihr Haken entscheidet, ob sie umbenannt wird.</summary>
    public TrackRow Track { get; } = track;
    public string Old { get; } = Rel(item.Old, root);
    public string New { get; } = Rel(item.New, newRoot ?? root);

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
        return r.StartsWith("..", StringComparison.Ordinal) ? path : r;
    }
}

public sealed partial class ConvertRow(ConvertPlan plan, TrackRow track) : ObservableObject
{
    public ConvertPlan Plan { get; } = plan;
    /// <summary>Die Datei dahinter; ihr Haken entscheidet, ob sie umgewandelt wird.</summary>
    public TrackRow Track { get; } = track;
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
        ConvertAction.Skip => "Warn",
        ConvertAction.Remux => "Info",
        _ => "Neutral",
    };
}

public sealed record HitRow(Core.Online.ReleaseHit Hit)
{
    public string Title => Hit.Title;
    public string Details => string.Join(" · ", new[] { Hit.Artist, Hit.Year, Hit.Country, Hit.Tracks > 0 ? L.T($"{Hit.Tracks} Titel", $"{Hit.Tracks} tracks") : "", Hit.Format is "Deezer" or "iTunes" ? "" : Hit.Format }
        .Where(s => !string.IsNullOrEmpty(s)));

    /// <summary>Quelle und wie gut der Treffer zur Suche passt.</summary>
    public string Source => Hit.Source + (Hit.Score > 0 ? $" · {Hit.Score} %" : "");
    public string SourceTone => Hit.Score >= 90 ? "Ok" : Hit.Score >= 70 ? "Info" : "Neutral";
}
