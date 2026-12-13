using System.Text;
using GimboAudioman.Core.Audio;

namespace GimboAudioman.Core.Util;

public static class Playlist
{
    /// <summary>
    /// Erweiterte M3U: Pfade relativ zum Ordner der Wiedergabeliste (so bleibt sie mit dem Ordner zusammen verschiebbar),
    /// auf einem anderen Laufwerk absolut.
    /// </summary>
    public static string M3u(IEnumerable<TrackInfo> tracks, string playlistPath)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(playlistPath))!;
        var sb = new StringBuilder("#EXTM3U\r\n");
        foreach (var t in tracks)
        {
            var name = t.Artist.Length > 0 && t.Title.Length > 0 ? $"{t.Artist} - {t.Title}" : Path.GetFileNameWithoutExtension(t.Path);
            // -1 = Länge unbekannt
            var sec = t.Duration > TimeSpan.Zero ? (int)Math.Round(t.Duration.TotalSeconds) : -1;
            // GetRelativePath gibt bei anderem Laufwerk den vollen Pfad zurück
            var file = Path.GetRelativePath(dir, Path.GetFullPath(t.Path)).Replace('/', '\\');
            sb.Append($"#EXTINF:{sec},{name}\r\n{file}\r\n");
        }
        return sb.ToString();
    }
}
