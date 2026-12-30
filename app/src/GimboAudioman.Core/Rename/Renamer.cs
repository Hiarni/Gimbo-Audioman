using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Util;

namespace GimboAudioman.Core.Rename;

public enum RenameState
{
    Ok,
    Unchanged,
    Conflict,
}

public sealed record RenameItem(string Old, string New, RenameState State);

/// <param name="Stamp">Nur bei der ersten Datei eines Tausches: Größe, Zeit und Anfang der Datei vorher. Daran sieht Rückgängig, ob er überhaupt begonnen hat.</param>
public sealed record RenameMove(string From, string To, string? Stamp = null);

/// <summary>Eigene liegen in den Einstellungen.</summary>
public sealed record RenameTemplate(string Name, string Pattern);

/// <summary>Move und Copy gehen in einen Zielordner.</summary>
public enum RenameMode
{
    InPlace,
    Move,
    Copy,
}

/// <summary>{Titelinterpret} nur, wenn vom Albuminterpreten abweichend (Sampler); „/“ trennt Ordner; [Teil] nur, wenn alle Platzhalter darin gefüllt sind.</summary>
public static class Renamer
{
    public const string DefaultPattern = "{Albuminterpret}/{Album}/[{CD}-][{Nr} - ][{Titelinterpret} - ]{Titel}";

    /// <summary>Im Englischen {Artist} statt {Interpret} usw.; beide Schreibweisen gelten immer.</summary>
    public static string Localize(string pattern) => L.T(pattern, ToEnglish.Aggregate(pattern, (p, t) => p.Replace(t.De, t.En, StringComparison.OrdinalIgnoreCase)));

    internal static readonly (string De, string En)[] ToEnglish =
    [
        ("{Albuminterpret}", "{AlbumArtist}"), ("{Titelinterpret}", "{TrackArtist}"), ("{Interpret}", "{Artist}"),
        ("{Titel}", "{Title}"), ("{Nr}", "{Track}"), ("{CD}", "{Disc}"), ("{Jahr}", "{Year}"),
    ];

    /// <summary>Nicht löschbar.</summary>
    public static IReadOnlyList<RenameTemplate> BuiltInTemplates =>
    [
        new(L.T("Standard: Interpret / Album / Nr - Titel", "Default: Artist / Album / Track - Title"), Localize(DefaultPattern)),
        new(L.T("Album mit Jahr: Interpret / Jahr - Album / Nr - Titel", "Album with year: Artist / Year - Album / Track - Title"), Localize("{Albuminterpret}/[{Jahr} - ]{Album}/[{CD}-][{Nr} - ][{Titelinterpret} - ]{Titel}")),
        new(L.T("Nach Genre: Genre / Interpret / Album / Nr - Titel", "By genre: Genre / Artist / Album / Track - Title"), Localize("{Genre}/{Albuminterpret}/{Album}/[{CD}-][{Nr} - ][{Titelinterpret} - ]{Titel}")),
        new(L.T("Flach (USB-Stick, Auto): Interpret - Album - Nr - Titel", "Flat (USB stick, car): Artist - Album - Track - Title"), Localize("{Albuminterpret} - {Album} - [{CD}-][{Nr} - ]{Titel}")),
        new(L.T("Nr - Titel", "Track - Title"), Localize("[{CD}-][{Nr} - ][{Titelinterpret} - ]{Titel}")),
        new(L.T("Interpret - Titel", "Artist - Title"), Localize("{Interpret} - {Titel}")),
    ];

    private static readonly string[] ImageExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp"];

    public static string? Value(string token, TrackInfo t) => token.ToLowerInvariant() switch
    {
        "interpret" or "artist" => Or(t.Artist, L.T("Unbekannter Interpret", "Unknown artist")),
        "titelinterpret" or "trackartist" => t.AlbumArtist.Trim().Length > 0 && t.Artist.Trim().Length > 0
                                             && !string.Equals(t.AlbumArtist.Trim(), t.Artist.Trim(), StringComparison.CurrentCultureIgnoreCase) ? t.Artist.Trim() : "",
        "albuminterpret" or "albumartist" => Or(t.AlbumArtist, Or(t.Artist, L.T("Unbekannter Interpret", "Unknown artist"))),
        "album" => Or(t.Album, L.T("Unbekanntes Album", "Unknown album")),
        "titel" or "title" => Or(t.Title, Path.GetFileNameWithoutExtension(t.Path)),
        "nr" or "track" => t.Track > 0 ? t.Track.ToString(t.TrackCount >= 100 ? "000" : "00") : "",
        "cd" or "disc" => t.Disc > 1 || t.Disc > 0 && t.DiscCount > 1 ? t.Disc.ToString() : "",
        "jahr" or "year" => t.Year > 0 ? t.Year.ToString() : "",
        "genre" => t.Genre.Split(';')[0].Trim(),
        _ => null,
    };

    private static string Or(string v, string fallback) => string.IsNullOrWhiteSpace(v) ? fallback : v.Trim();

    /// <summary>Relativer Pfad ohne Endung, z. B. „Band A\Album Eins\01 - Morgenlicht“. Wirft bei unbekanntem Platzhalter.</summary>
    public static string Format(string pattern, TrackInfo t)
    {
        var sb = new StringBuilder();
        var i = 0;
        while (i < pattern.Length)
        {
            if (pattern[i] == '[')
            {
                var end = pattern.IndexOf(']', i);
                if (end < 0) throw new FormatException(L.T("Eine „[“ ohne „]“ im Muster.", "A '[' without ']' in the pattern."));
                var (text, allSet) = Expand(pattern[(i + 1)..end], t);
                if (allSet) sb.Append(text);
                i = end + 1;
                continue;
            }
            var next = pattern.IndexOf('[', i);
            var part = next < 0 ? pattern[i..] : pattern[i..next];
            sb.Append(Expand(part, t).Text);
            i += part.Length;
        }
        var segments = sb.ToString().Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries)
            .Select(Clean).Where(s => s.Length > 0).ToList();
        if (segments.Count == 0) throw new FormatException(L.T("Das Muster ergibt einen leeren Namen.", "The pattern gives an empty name."));
        return Path.Combine([.. segments]);
    }

    private static (string Text, bool AllSet) Expand(string part, TrackInfo t)
    {
        var sb = new StringBuilder();
        var allSet = true;
        var i = 0;
        while (i < part.Length)
        {
            var open = part.IndexOf('{', i);
            if (open < 0)
            {
                sb.Append(part[i..]);
                break;
            }
            sb.Append(part[i..open]);
            var close = part.IndexOf('}', open);
            if (close < 0) throw new FormatException(L.T("Eine „{“ ohne „}“ im Muster.", "A '{' without '}' in the pattern."));
            var token = part[(open + 1)..close];
            var v = Value(token, t) ?? throw new FormatException(L.T($"Unbekannter Platzhalter {{{token}}}.", $"Unknown placeholder {{{token}}}."));
            if (v.Length == 0) allSet = false;
            // „/“ im Wert („AC/DC“) darf keinen Ordner anlegen
            sb.Append(v.Replace('/', '_').Replace('\\', '_'));
            i = close + 1;
        }
        return (sb.ToString(), allSet);
    }

    /// <summary>Name, den Windows annimmt: verbotene Zeichen ersetzt, ohne Punkt/Leerzeichen am Ende, höchstens 120 Zeichen.</summary>
    public static string Clean(string segment)
    {
        var invalid = Path.GetInvalidFileNameChars().Concat(['<', '>', ':', '"', '|', '?', '*']).ToHashSet();
        var s = new string(segment.Select(c => c == ':' ? '-' : invalid.Contains(c) || char.IsControl(c) ? '_' : c).ToArray());
        s = s.Trim();
        if (s.Length > 120) s = s[..120];
        s = s.TrimEnd('.', ' ');
        // Windows-Gerätenamen wie CON oder NUL gehen als Datei- und Ordnernamen nicht
        var stem = s.Split('.')[0].ToUpperInvariant();
        if (stem is "CON" or "PRN" or "AUX" or "NUL" || (stem.Length == 4 && (stem.StartsWith("COM") || stem.StartsWith("LPT")) && char.IsDigit(stem[3]))) s = "_" + s;
        return s;
    }

    /// <param name="folders">An: Ordner nach dem Muster unter <paramref name="root"/>. Aus: nur der letzte Teil des Musters als Dateiname, die Datei bleibt in ihrem Ordner.</param>
    /// <param name="targetDir">Zielordner statt des Quellordners: Ordner nach dem Muster darunter, sonst alle Dateien direkt hinein.</param>
    /// <param name="copy">Die Quellen bleiben: ihre Namen werden nicht frei.</param>
    public static List<RenameItem> Plan(IEnumerable<TrackInfo> tracks, string root, string pattern, Func<string, bool>? exists = null, bool folders = true, string? targetDir = null, bool copy = false)
    {
        if (string.IsNullOrWhiteSpace(targetDir)) targetDir = null;
        exists ??= File.Exists;
        tracks = tracks.ToList();
        var leaving = copy ? [] : tracks.Select(t => Path.GetFullPath(t.Path)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var items = new List<RenameItem>();
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in tracks)
        {
            var name = Format(pattern, t) + Path.GetExtension(t.Path).ToLowerInvariant();
            var target = Path.GetFullPath(folders ? Path.Combine(targetDir ?? root, name) : Path.Combine(targetDir ?? Path.GetDirectoryName(Path.GetFullPath(t.Path))!, Path.GetFileName(name)));
            var old = Path.GetFullPath(t.Path);
            RenameState state;
            if (string.Equals(old, target, StringComparison.Ordinal)) state = RenameState.Unchanged;
            else if (!taken.Add(target)) state = RenameState.Conflict;
            // nur Groß/Kleinschreibung anders: dieselbe Datei, kein Konflikt
            // belegt von einer Datei, die selbst umbenannt wird: vorerst frei, Settle prüft es
            else if (!SamePath(old, target) && !leaving.Contains(target) && exists(target)) state = RenameState.Conflict;
            else state = RenameState.Ok;
            items.Add(new RenameItem(old, target, state));
        }
        // zwei Zeilen mit demselben Ziel: beide Konflikt
        var dupes = items.GroupBy(i => i.New, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).SelectMany(g => g).ToHashSet();
        return Settle(items.Select(i => dupes.Contains(i) && i.State == RenameState.Ok ? i with { State = RenameState.Conflict } : i).ToList());
    }

    /// <summary>Konflikt, wo das Ziel einer Datei gehört, die doch bleibt (Konflikt, unverändert, nicht markiert), samt allem, was darauf wartet.</summary>
    public static List<RenameItem> Settle(IReadOnlyList<RenameItem> items, Func<int, bool>? marked = null)
    {
        var result = items.ToList();
        bool Moves(int i) => result[i].State == RenameState.Ok && marked?.Invoke(i) != false;
        var all = Enumerable.Range(0, result.Count).ToList();
        var byTarget = all.Where(Moves).ToDictionary(i => result[i].New, StringComparer.OrdinalIgnoreCase);
        var stay = new Queue<int>(all.Where(i => !Moves(i)));
        while (stay.TryDequeue(out var s))
        {
            if (!byTarget.TryGetValue(result[s].Old, out var i) || !Moves(i)) continue;
            result[i] = result[i] with { State = RenameState.Conflict };
            stay.Enqueue(i);
        }
        return result;
    }

    /// <summary>Was <see cref="Apply"/> vorhat, fürs Protokoll vor dem ersten Verschieben.</summary>
    public static List<RenameMove> Planned(IEnumerable<RenameItem> items, bool copy = false) =>
        copy ? items.Where(i => i.State == RenameState.Ok && !SamePath(i.Old, i.New)).Select(i => new RenameMove(i.Old, i.New)).ToList()
             : Units(items.Where(i => i.State == RenameState.Ok).Select(i => new RenameMove(i.Old, i.New))).SelectMany(u => u).ToList();

    /// <summary>
    /// Reihenfolge, in der jedes Ziel frei ist: bei Ketten (01→02, 02→03) die letzte Datei zuerst. Ein Tausch im Kreis (01→02, 02→01) bleibt
    /// als Gruppe beisammen, darin ist das Ziel jeder Datei der alte Name der nächsten.
    /// </summary>
    private static List<List<RenameMove>> Units(IEnumerable<RenameMove> moves)
    {
        var list = moves.ToList();
        var byFrom = new Dictionary<string, RenameMove>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in list) byFrom.TryAdd(m.From, m);
        var units = new List<List<RenameMove>>();
        var seen = new HashSet<RenameMove>();
        foreach (var start in list)
        {
            var chain = new List<RenameMove>();
            for (var m = start; m is not null && seen.Add(m); m = byFrom.GetValueOrDefault(m.To)) chain.Add(m);
            if (chain.Count > 1 && SamePath(chain[^1].To, start.From)) units.Add([chain[0].Stamp is null ? chain[0] with { Stamp = StampOf(start.From) } : chain[0], .. chain.Skip(1)]);
            else units.AddRange(chain.AsEnumerable().Reverse().Select(m => new List<RenameMove> { m }));
        }
        return units;
    }

    private static string StampOf(string file)
    {
        try
        {
            // der Anfang gehört dazu: Größe und Zeit sind bei zwei zugleich erzeugten Dateien oft gleich, die Tags darin nicht
            using var f = File.OpenRead(file);
            var head = new byte[64 * 1024];
            var n = f.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
            return $"{f.Length}/{File.GetLastWriteTimeUtc(file).Ticks}/{Convert.ToHexString(SHA256.HashData(head.AsSpan(0, n)), 0, 8)}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }

    /// <summary>Hier wartet die erste Datei eines Tausches, bis ihr neuer Name frei ist.</summary>
    private static string Parked(List<RenameMove> cycle) => cycle[0].From + ".gimbo-tmp";

    /// <summary>Alles oder nichts: scheitert ein Schritt, gehen die vorigen zurück.</summary>
    private static void MoveAll(IEnumerable<(string From, string To)> steps)
    {
        var done = new Stack<(string From, string To)>();
        try
        {
            foreach (var s in steps)
            {
                Move(s.From, s.To);
                done.Push(s);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            while (done.TryPop(out var s)) Move(s.To, s.From);
            throw;
        }
    }

    private static void Swap(List<RenameMove> cycle) =>
        MoveAll([(cycle[0].From, Parked(cycle)), .. cycle.Skip(1).Reverse().Select(m => (m.From, m.To)), (Parked(cycle), cycle[0].To)]);

    /// <summary>Nimmt einen Tausch zurück, auch einen mittendrin abgebrochenen. Rückgabe: die Dateien, die dafür zurückzogen.</summary>
    private static List<RenameMove> SwapBack(List<RenameMove> cycle)
    {
        var parked = Parked(cycle);
        var broken = File.Exists(parked);
        // nie begonnen: die erste Datei liegt unverändert am alten Platz
        if (!broken && cycle[0].Stamp is { Length: > 0 } && File.Exists(cycle[0].From) && StampOf(cycle[0].From) == cycle[0].Stamp) return [];
        if (!broken && cycle.Find(m => !File.Exists(m.To)) is { } gone)
            throw new FileNotFoundException(L.T($"Datei nicht mehr da: {Path.GetFileName(gone.To)}", $"File no longer there: {Path.GetFileName(gone.To)}"));
        // abgebrochen: was noch am alten Platz liegt, ist nicht umgezogen; frei ist genau ein Name
        var back = broken ? cycle.Skip(1).SkipWhile(m => File.Exists(m.From)).ToList() : cycle.Skip(1).ToList();
        MoveAll([.. broken ? [] : new[] { (cycle[0].To, parked) }, .. back.Select(m => (m.To, m.From)), (parked, cycle[0].From)]);
        return broken ? back : cycle;
    }

    /// <summary>Nur Ok-Zeilen; übrige Bilder (cover.jpg …) ziehen mit, leere alte Ordner fallen weg; Rückgabe in Reihenfolge für Rückgängig.</summary>
    public static List<RenameMove> Apply(IEnumerable<RenameItem> items, string root, List<string> errors, bool copy = false, IProgress<(int Done, int Total, string Name)>? progress = null)
    {
        var done = new List<RenameMove>();
        var lastTargetDir = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var todo = items.Where(i => i.State == RenameState.Ok).Select(i => new RenameMove(i.Old, i.New)).ToList();
        var n = 0;
        foreach (var unit in copy ? todo.Select(m => new List<RenameMove> { m }) : Units(todo))
        {
            progress?.Report((n, todo.Count, Path.GetFileName(unit[0].From)));
            n += unit.Count;
            // Hilfsdatei eines früheren Laufs: der Tausch scheitert dann schon am ersten Schritt
            var stale = unit.Count > 1 && File.Exists(Parked(unit));
            try
            {
                if (copy) Copy(unit[0].From, unit[0].To);
                else if (unit.Count > 1) Swap(unit);
                else Move(unit[0].From, unit[0].To);
                done.AddRange(unit);
                foreach (var m in unit) lastTargetDir[Path.GetDirectoryName(m.From)!] = Path.GetDirectoryName(m.To)!;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                errors.Add($"{string.Join(", ", unit.Select(m => Path.GetFileName(m.From)))}: {ex.Message}");
                // auch das Zurücknehmen scheiterte: im Protokoll lassen, damit Rückgängig die Datei findet
                if (unit.Count > 1 && !stale && File.Exists(Parked(unit))) done.AddRange(unit);
            }
        }
        foreach (var (oldDir, newDir) in lastTargetDir)
        {
            if (string.Equals(oldDir, newDir, StringComparison.OrdinalIgnoreCase) || !Directory.Exists(oldDir)) continue;
            string[] rest;
            try { rest = Directory.GetFileSystemEntries(oldDir); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                errors.Add($"{Path.GetFileName(oldDir)}: {ex.Message}");
                continue;
            }
            bool IsImage(string f) => File.Exists(f) && ImageExtensions.Contains(Path.GetExtension(f).ToLowerInvariant());
            if (copy) rest = rest.Where(IsImage).ToArray();
            else if (rest.Length == 0 || !rest.All(IsImage)) continue;
            foreach (var img in rest)
            {
                var to = Path.Combine(newDir, Path.GetFileName(img));
                if (File.Exists(to)) continue;
                try
                {
                    if (copy) Copy(img, to);
                    else Move(img, to);
                    done.Add(new RenameMove(img, to));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    errors.Add($"{Path.GetFileName(img)}: {ex.Message}");
                }
            }
        }
        if (!copy) RemoveEmptyDirs(done.Select(m => Path.GetDirectoryName(m.From)!), root);
        return done;
    }

    /// <summary>
    /// Rückwärts, Kopien werden gelöscht (nur wenn die Quelle noch da ist). Rückgabe: was scheiterte, aber nachholbar ist:
    /// Datei noch da, Laufwerk abgesteckt oder gar nichts gefunden (falscher Stick unter demselben Buchstaben).
    /// </summary>
    /// <param name="back">Bekommt, was jetzt wieder am alten Platz liegt, ohne die Dateien, die ein abgebrochener Lauf nie bewegt hat.</param>
    public static List<RenameMove> Undo(IReadOnlyList<RenameMove> moves, string root, List<string> errors, bool copy = false, IProgress<(int Done, int Total, string Name)>? progress = null, List<RenameMove>? back = null)
    {
        var left = new HashSet<RenameMove>();
        var missing = new List<RenameMove>();
        var found = false;
        static string Drive(string path) => Path.GetPathRoot(path) ?? "";
        // je Laufwerk nur einmal fragen: ist ein Netzlaufwerk weg, wartet jede Anfrage auf die Zeitüberschreitung
        var offline = moves.SelectMany(m => new[] { Drive(m.From), Drive(m.To) }).Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(d => d.Length > 0 && !Directory.Exists(d)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        errors.AddRange(offline.Select(d => L.T($"Laufwerk {d} ist nicht da.", $"Drive {d} is not there.")));
        bool Offline(RenameMove m) => offline.Contains(Drive(m.From)) || offline.Contains(Drive(m.To));
        var units = copy ? moves.Select(m => new List<RenameMove> { m }).ToList() : Units(moves);
        // Ketten nach einem Abbruch: liegt die nächste Datei noch auf ihrem alten Platz, ist auch diese nie umgezogen
        var never = new HashSet<RenameMove>();
        var next = new Dictionary<string, RenameMove>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in moves) next.TryAdd(m.From, m);
        var targets = moves.Select(m => m.To).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var m in units.Where(u => u.Count == 1).Select(u => u[0]))
        {
            var after = next.GetValueOrDefault(m.To);
            if (copy || Offline(m) || SamePath(m.From, m.To) || (after is null && !targets.Contains(m.From))) continue;
            if (File.Exists(m.From) && (!File.Exists(m.To) || after is not null && never.Contains(after))) never.Add(m);
        }
        var n = 0;
        foreach (var unit in units.AsEnumerable().Reverse())
        {
            var m = unit[0];
            if (unit.Any(Offline))
            {
                left.UnionWith(unit);
                continue;
            }
            progress?.Report((n, moves.Count, Path.GetFileName(m.To)));
            n += unit.Count;
            if (unit.Count > 1)
            {
                try
                {
                    var swapped = SwapBack(unit);
                    found = true;
                    back?.AddRange(swapped);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    errors.Add($"{string.Join(", ", unit.Select(x => Path.GetFileName(x.To)))}: {ex.Message}");
                    left.UnionWith(unit);
                }
                continue;
            }
            if (never.Contains(m)) continue;
            try
            {
                if (!File.Exists(m.To))
                {
                    // nie verschoben (der Lauf brach vorher ab) oder schon von Hand zurück
                    if (File.Exists(m.From))
                    {
                        back?.Add(m);
                        continue;
                    }
                    missing.Add(m);
                    throw new FileNotFoundException(L.T("Datei nicht mehr da.", "File no longer there."));
                }
                found = true;
                if (copy)
                {
                    // nur Groß/Klein anders: das ist die Quelle selbst
                    if (SamePath(m.From, m.To)) continue;
                    if (!File.Exists(m.From)) throw new IOException(L.T("Die Quelle gibt es nicht mehr, die Kopie bleibt.", "The source no longer exists, the copy stays."));
                    // seither ersetzt oder bearbeitet, oder der Lauf brach mittendrin ab
                    if (!SameContent(m.From, m.To)) throw new IOException(L.T("Nicht mehr gleich wie die Quelle, bleibt liegen.", "No longer the same as the source, it stays."));
                    File.Delete(m.To);
                    back?.Add(m);
                    continue;
                }
                if (File.Exists(m.From) && !string.Equals(m.From, m.To, StringComparison.OrdinalIgnoreCase))
                    throw new IOException(L.T("Der alte Name ist schon wieder belegt.", "The old name is already taken again."));
                Move(m.To, m.From);
                back?.Add(m);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                errors.Add($"{Path.GetFileName(m.To)}: {ex.Message}");
                if (File.Exists(m.To)) left.Add(m);
            }
        }
        if (!found) left.UnionWith(missing);
        RemoveEmptyDirs(moves.Where(m => !left.Contains(m)).Select(m => Path.GetDirectoryName(m.To)!), root);
        return moves.Where(left.Contains).ToList();
    }

    private static bool SamePath(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    // Kopieren übernimmt die Änderungszeit; FAT rundet sie auf 2 Sekunden
    private static bool SameContent(string a, string b)
    {
        var (x, y) = (new FileInfo(a), new FileInfo(b));
        return x.Length == y.Length && (x.LastWriteTimeUtc - y.LastWriteTimeUtc).Duration() <= TimeSpan.FromSeconds(2);
    }

    private static void Move(string from, string to)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        File.Move(from, to);
    }

    private static void Copy(string from, string to)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        File.Copy(from, to);
    }

    private static void RemoveEmptyDirs(IEnumerable<string> dirs, string root)
    {
        var top = Path.GetFullPath(root).TrimEnd('\\', '/');
        foreach (var start in dirs.Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(d => d.Length))
        {
            for (var d = start; d.Length > top.Length && d.StartsWith(top + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase); d = Path.GetDirectoryName(d)!)
            {
                try
                {
                    if (!Directory.Exists(d) || Directory.EnumerateFileSystemEntries(d).Any()) break;
                    Directory.Delete(d);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    break;
                }
            }
        }
    }

    /// <summary>Über eine Zwischendatei, damit ein voller Datenträger nie ein halbes Protokoll hinterlässt. Fehler: die Meldung, sonst null.</summary>
    public static string? SaveJournal(string file, Journal journal)
    {
        var tmp = file + ".tmp";
        try
        {
            File.WriteAllText(tmp, JsonSerializer.Serialize(journal));
            File.Move(tmp, file, overwrite: true);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(tmp); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return ex.Message;
        }
    }

    public static Journal? LoadJournal(string file)
    {
        try
        {
            if (!File.Exists(file)) return null;
            var j = JsonSerializer.Deserialize<Journal>(File.ReadAllText(file));
            return j is null || j.Moves.Count == 0 ? null : j;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Der letzte Lauf: Quellordner, Verschiebungen, Zielordner (leer = im Quellordner) und ob kopiert wurde.</summary>
    public sealed record Journal(string Root, List<RenameMove> Moves, string Target = "", bool Copy = false)
    {
        /// <summary>Unter diesem Ordner verschwinden nach Rückgängig leere Ordner.</summary>
        public string CleanRoot => Target.Length > 0 ? Target : Root;
    }
}
