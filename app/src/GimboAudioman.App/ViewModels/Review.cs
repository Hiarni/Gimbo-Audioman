using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Util;

namespace GimboAudioman.App.ViewModels;

/// <summary>Ein Vorschlag für eine Datei: neue Tags, neues Cover oder Cover entfernen, mit Herkunft (z. B. „iTunes · Album Eins“).</summary>
public sealed record Proposal(TrackRow Row, TagEdit Edit, byte[]? Cover = null, bool RemoveCover = false, string Source = "");

/// <summary>Was nach dem Prüfen geschrieben wird.</summary>
public sealed record Accepted(TrackRow Row, TagEdit Edit, byte[]? Cover, bool RemoveCover);

/// <summary>Eine Zeile im Prüffenster: ein Feld einer Datei, bisher → neu, abwählbar.</summary>
public sealed partial class ReviewItem(Proposal p, string field, string label, string old, string neu, BitmapSource? image = null) : ObservableObject
{
    public Proposal Proposal { get; } = p;
    public string Field { get; } = field;
    public string Label { get; } = label;
    public string Old { get; } = old.Length > 0 ? old : L.T("(leer)", "(empty)");
    public string New { get; } = neu.Length > 0 ? neu : L.T("(leer)", "(empty)");
    public bool OldEmpty => old.Length == 0;
    public BitmapSource? Image { get; } = image;
    /// <summary>Nur bei gleichnamigen Dateien aus verschiedenen Ordnern gesetzt.</summary>
    private string _folder = "";
    /// <summary>Gruppenkopf: Datei und Herkunft.</summary>
    public string Group => Proposal.Row.FileName + (_folder.Length > 0 ? "   ·   " + _folder : "") + (Proposal.Source.Length > 0 ? "   ·   " + Proposal.Source : "");

    [ObservableProperty]
    private bool _isChecked = true;

    public static string LabelOf(string field) => field switch
    {
        "Title" => L.T("Titel", "Title"),
        "Artist" => L.T("Interpret", "Artist"),
        "AlbumArtist" => L.T("Albuminterpret", "Album artist"),
        "Album" => "Album",
        "Year" => L.T("Jahr", "Year"),
        "Track" => L.T("Nr", "No"),
        "Disc" => "CD",
        "Genre" => "Genre",
        "Composer" => L.T("Komponist", "Composer"),
        "Lyrics" => L.T("Liedtext", "Lyrics"),
        "Comment" => L.T("Kommentar", "Comment"),
        _ => "Cover",
    };

    /// <summary>Alle sichtbaren Änderungen der Vorschläge; Dateien ohne Änderung fallen weg.</summary>
    public static List<ReviewItem> From(IReadOnlyCollection<Proposal> proposals)
    {
        var list = new List<ReviewItem>();
        var images = new Dictionary<byte[], Picture?>(ReferenceEqualityComparer.Instance);
        foreach (var p in proposals)
        {
            foreach (var c in TagDiff.Changes(p.Row.Info, p.Edit))
                list.Add(new ReviewItem(p, c.Field, LabelOf(c.Field), c.Old, c.New));
            var had = p.Row.Info.Covers > 0 ? L.T("vorhanden", "present") : "";
            if (p.Cover is { } bytes)
            {
                if (!images.TryGetValue(bytes, out var img)) images[bytes] = img = Picture.Decode(bytes, 256);
                var size = img is null ? "" : $"{img.Width} × {img.Height} · ";
                list.Add(new ReviewItem(p, "Cover", "Cover", had, size + MainViewModel.Fmt(bytes.Length) + (had.Length > 0 ? L.T(", ersetzt das alte", ", replaces the old one") : ""), img?.Image));
            }
            else if (p.RemoveCover && p.Row.Info.Covers > 0)
                list.Add(new ReviewItem(p, "Cover", "Cover", had, L.T("entfernen", "remove")));
        }
        var twice = proposals.GroupBy(p => p.Row.FileName, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var i in list.Where(i => twice.Contains(i.Proposal.Row.FileName))) i._folder = System.IO.Path.GetDirectoryName(i.Proposal.Row.Info.Path) ?? "";
        return list;
    }

    /// <summary>Angehakte Zeilen je Datei zu dem, was geschrieben wird.</summary>
    public static List<Accepted> Collect(IEnumerable<ReviewItem> items) =>
        items.Where(i => i.IsChecked).GroupBy(i => i.Proposal).Select(g =>
        {
            var fields = g.Select(i => i.Field).ToHashSet();
            return new Accepted(g.Key.Row, TagDiff.Keep(g.Key.Edit, fields), fields.Contains("Cover") ? g.Key.Cover : null, fields.Contains("Cover") && g.Key.RemoveCover);
        }).ToList();
}
