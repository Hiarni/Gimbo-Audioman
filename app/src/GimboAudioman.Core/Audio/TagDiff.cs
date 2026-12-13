using GimboAudioman.Core.Util;

namespace GimboAudioman.Core.Audio;

/// <summary>Eine sichtbare Änderung an einer Datei: Feld (Schlüssel aus <see cref="TagDiff.Fields"/>), bisher, neu.</summary>
public sealed record FieldChange(string Field, string Old, string New);

/// <summary>
/// Was ein <see cref="TagEdit"/> an einer Datei wirklich ändert (für die Vorschau vor dem Schreiben),
/// und das Edit auf die Felder beschränken, die der Benutzer angehakt hat.
/// </summary>
public static class TagDiff
{
    public static readonly string[] Fields = ["Title", "Artist", "AlbumArtist", "Album", "Year", "Track", "Disc", "Genre", "Composer", "Comment", "Lyrics"];

    private static string Num(uint n, uint of) => n == 0 ? "" : of > 0 ? $"{n} / {of}" : n.ToString();

    public static List<FieldChange> Changes(TrackInfo f, TagEdit e)
    {
        var list = new List<FieldChange>();
        void Text(string field, string old, string? neu)
        {
            if (neu is not null && neu.Trim() != old) list.Add(new(field, old, neu.Trim()));
        }
        void Pair(string field, uint n, uint of, uint? newN, uint? newOf)
        {
            if (newN is null && newOf is null) return;
            string old = Num(n, of), neu = Num(newN ?? n, newOf ?? of);
            if (neu != old) list.Add(new(field, old, neu));
        }
        Text("Title", f.Title, e.Title);
        Text("Artist", f.Artist, e.Artist);
        Text("AlbumArtist", f.AlbumArtist, e.AlbumArtist);
        Text("Album", f.Album, e.Album);
        if (e.Year is { } y && y != f.Year) list.Add(new("Year", f.Year > 0 ? f.Year.ToString() : "", y > 0 ? y.ToString() : ""));
        Pair("Track", f.Track, f.TrackCount, e.Track, e.TrackCount);
        Pair("Disc", f.Disc, f.DiscCount, e.Disc, e.DiscCount);
        Text("Genre", f.Genre, e.Genre);
        Text("Composer", f.Composer, e.Composer);
        Text("Comment", f.Comment, e.Comment);
        // TrackInfo kennt den alten Liedtext nicht: bisher bleibt leer, neu ist die erste Zeile mit der Zeilenzahl
        if (e.Lyrics is { } ly) list.Add(new("Lyrics", "", Short(ly)));
        return list;
    }

    private static string Short(string lyrics)
    {
        var lines = lyrics.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length == 0) return L.T("entfernen", "remove");
        var first = lines[0].Length > 60 ? lines[0][..60] : lines[0];
        return lines.Length == 1 ? first : first + L.T($" … ({lines.Length} Zeilen)", $" … ({lines.Length} lines)");
    }

    /// <summary>Nur die angehakten Felder schreiben; Spur- und CD-Anzahl gehen mit ihrer Nummer.</summary>
    public static TagEdit Keep(TagEdit e, IReadOnlyCollection<string> fields)
    {
        bool K(string f) => fields.Contains(f);
        return new TagEdit
        {
            Title = K("Title") ? e.Title : null,
            Artist = K("Artist") ? e.Artist : null,
            AlbumArtist = K("AlbumArtist") ? e.AlbumArtist : null,
            Album = K("Album") ? e.Album : null,
            Year = K("Year") ? e.Year : null,
            Track = K("Track") ? e.Track : null,
            TrackCount = K("Track") ? e.TrackCount : null,
            Disc = K("Disc") ? e.Disc : null,
            DiscCount = K("Disc") ? e.DiscCount : null,
            Genre = K("Genre") ? e.Genre : null,
            Composer = K("Composer") ? e.Composer : null,
            Comment = K("Comment") ? e.Comment : null,
            Lyrics = K("Lyrics") ? e.Lyrics : null,
        };
    }
}
