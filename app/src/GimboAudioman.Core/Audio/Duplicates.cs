using System.Text.RegularExpressions;
using Match = GimboAudioman.Core.Online.Match;
using AutoTag = GimboAudioman.Core.Online.AutoTag;

namespace GimboAudioman.Core.Audio;

/// <summary>Doppelte Titel: gleicher Interpret und Titel (ohne Klammerzusätze, Satzzeichen, Groß/klein), Länge bis 2 s verschieden.</summary>
public static partial class Duplicates
{
    /// <summary>Gruppen ab zwei Dateien, nach Titel sortiert; in jeder Gruppe die beste Qualität zuerst.</summary>
    public static List<List<TrackInfo>> Find(IEnumerable<TrackInfo> tracks)
    {
        var groups = new List<List<TrackInfo>>();
        var byName = tracks.Select(t => (Track: t, Name: AutoTag.Guess(t)))
            .Select(x => (x.Track, x.Name, Artist: Key(x.Name.Artist), Title: Key(x.Name.Title)))
            .Where(x => x.Artist.Length > 0 && x.Title.Length > 0)
            .GroupBy(x => (x.Artist, x.Title));
        foreach (var g in byName)
        {
            var clusters = new List<List<TrackInfo>>();
            foreach (var t in g.Select(x => x.Track).OrderBy(t => t.Duration))
            {
                if (clusters.FirstOrDefault(c => c.All(o => Near(o, t))) is { } c) c.Add(t);
                else clusters.Add([t]);
            }
            groups.AddRange(clusters.Where(c => c.Count >= 2)
                .Select(c => c.OrderByDescending(t => t.Lossless).ThenByDescending(t => t.Bitrate).ThenByDescending(t => t.Size).ToList()));
        }
        return groups.OrderBy(g => AutoTag.Guess(g[0]).Title, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(g => AutoTag.Guess(g[0]).Artist, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    // Länge 0 = unbekannt, passt zu allem
    private static bool Near(TrackInfo a, TrackInfo b) =>
        a.Duration == TimeSpan.Zero || b.Duration == TimeSpan.Zero || Math.Abs((a.Duration - b.Duration).TotalSeconds) <= 2;

    private static string Key(string s)
    {
        var k = Match.Norm(Extra().Replace(s, ""));
        return k.Length > 0 ? k : Match.Norm(s);
    }

    // „(Remastered 2011)“, „[Live]“ …
    [GeneratedRegex(@"[\(\[][^\)\]]*[\)\]]")]
    private static partial Regex Extra();
}
