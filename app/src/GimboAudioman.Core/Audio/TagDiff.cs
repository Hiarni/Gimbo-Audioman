namespace GimboAudioman.Core.Audio;

/// <summary>Eine sichtbare Änderung an einer Datei: Feld (Schlüssel aus <see cref="TagDiff.Fields"/>), bisher, neu.</summary>
public sealed record FieldChange(string Field, string Old, string New);

/// <summary>
/// Was ein <see cref="TagEdit"/> an einer Datei wirklich ändert (für die Vorschau vor dem Schreiben),
/// und das Edit auf die Felder beschränken, die der Benutzer angehakt hat.
/// </summary>
public static class TagDiff
{
    public const string Ids = "Ids";
    public static readonly string[] Fields = ["Title", "Artist", "AlbumArtist", "Album", "Year", "Track", "Disc", "Genre", Ids];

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
        if (e.ReleaseId is { Length: > 0 } rel && rel != f.ReleaseId || e.RecordingId is { Length: > 0 } rec && rec != f.RecordingId)
            list.Add(new(Ids, f.ReleaseId.Length > 0 ? f.ReleaseId : "", e.ReleaseId ?? f.ReleaseId));
        return list;
    }

    /// <summary>Nur die angehakten Felder schreiben; Spur- und CD-Anzahl gehen mit ihrer Nummer, die MusicBrainz-Kennungen gemeinsam.</summary>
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
            ReleaseId = K(Ids) ? e.ReleaseId : null,
            ReleaseGroupId = K(Ids) ? e.ReleaseGroupId : null,
            RecordingId = K(Ids) ? e.RecordingId : null,
            ArtistId = K(Ids) ? e.ArtistId : null,
        };
    }
}
