using GimboAudioman.Core.Audio;

namespace GimboAudioman.Core.Online;

/// <summary>
/// Automatisch taggen: nur albumweise und nur bei eindeutigem Treffer, sonst bleibt alles für die Suche von Hand.
/// Ein Album = Dateien im selben Ordner mit demselben Album-Tag.
/// </summary>
public static class AutoTag
{
    /// <summary>Mindestbewertung von MusicBrainz (0 bis 100).</summary>
    public const int MinScore = 90;

    public static List<List<TrackInfo>> Albums(IEnumerable<TrackInfo> files) =>
        files.Where(f => f.Album.Length > 0)
            .GroupBy(f => (Path.GetDirectoryName(f.Path) ?? "").ToLowerInvariant() + "|" + f.Album.Trim().ToLowerInvariant())
            .Select(g => g.OrderBy(f => f.Path, StringComparer.OrdinalIgnoreCase).ToList())
            .ToList();

    /// <summary>Hat das Album schon Tags aus MusicBrainz (alle Dateien mit derselben Album-Kennung)?</summary>
    public static bool Tagged(IReadOnlyList<TrackInfo> album) =>
        album[0].ReleaseId.Length > 0 && album.All(f => f.ReleaseId == album[0].ReleaseId);

    /// <summary>Bester Treffer, wenn er eindeutig genug ist: hohe Bewertung, fast gleicher Albumname, gleiche Titelzahl.</summary>
    public static ReleaseHit? Pick(IReadOnlyList<ReleaseHit> hits, string album, int files) =>
        hits.Where(h => h.Score >= MinScore && h.Tracks == files && AlbumMatch.Similar(Norm(album), Norm(h.Title)) >= 0.8)
            .OrderByDescending(h => h.Score)
            .FirstOrDefault();

    /// <summary>Sicher genug zum Schreiben: jede Datei hat einen Titel, und vorhandene Titel ähneln dem Album-Titel.</summary>
    public static bool Sure(IReadOnlyList<TrackInfo> files, IReadOnlyDictionary<TrackInfo, ReleaseTrack> match) =>
        files.All(f => match.TryGetValue(f, out var t) && (f.Title.Length == 0 || AlbumMatch.Similar(Norm(f.Title), Norm(t.Title)) >= 0.6));

    private static string Norm(string s) => new(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
}
