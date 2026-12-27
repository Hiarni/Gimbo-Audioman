using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Rename;
using GimboAudioman.Core.Util;

namespace GimboAudioman.Core.Tests;

public sealed class RenameTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gimbo-audioman-tests", Guid.NewGuid().ToString("N")[..8]);

    public RenameTests()
    {
        L.Set(UiLanguage.German);
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    private static TrackInfo T(string path, string title = "", string artist = "", string album = "", uint nr = 0, uint disc = 0, uint discs = 0, string albumArtist = "") =>
        new(path) { Title = title, Artist = artist, Album = album, Track = nr, Disc = disc, DiscCount = discs, AlbumArtist = albumArtist };

    [Fact]
    public void Default_pattern_builds_artist_album_number_title()
    {
        var t = T(@"C:\x\a.flac", "Morgenlicht", "Band A", "Album Eins", 1, 1, 1);
        Assert.Equal(Path.Combine("Band A", "Album Eins", "01 - Morgenlicht"), Renamer.Format(Renamer.DefaultPattern, t));
    }

    [Fact]
    public void Optional_parts_disappear_without_value_and_fallbacks_fill_gaps()
    {
        var t = T(@"C:\x\track03.wav");
        Assert.Equal(Path.Combine("Unbekannter Interpret", "Unbekanntes Album", "track03"), Renamer.Format(Renamer.DefaultPattern, t));
        var multi = T(@"C:\x\a.mp3", "Lied", "B", "Doppel", 4, 2, 2);
        Assert.Equal(Path.Combine("B", "Doppel", "2-04 - Lied"), Renamer.Format(Renamer.DefaultPattern, multi));
    }

    [Fact]
    public void Album_artist_wins_and_english_tokens_work()
    {
        var t = T(@"C:\x\a.mp3", "Song", "Guest feat. X", "Comp", 7, albumArtist: "Various");
        Assert.Equal(Path.Combine("Various", "07 Song"), Renamer.Format("{albumartist}/{TRACK} {title}", t));
    }

    [Fact]
    public void Track_artist_only_on_compilations()
    {
        var comp = T(@"C:\x\a.mp3", "Sonnentanz", "Klangkarussell", "Summer Mix", 1, albumArtist: "Various Artists");
        Assert.Equal(Path.Combine("Various Artists", "Summer Mix", "01 - Klangkarussell - Sonnentanz"), Renamer.Format(Renamer.DefaultPattern, comp));
        var band = T(@"C:\x\a.mp3", "Lied", "Band", "Platte", 2, albumArtist: "band");
        Assert.Equal(Path.Combine("band", "Platte", "02 - Lied"), Renamer.Format(Renamer.DefaultPattern, band));
    }

    [Fact]
    public void Without_folders_only_the_file_name_changes()
    {
        var t = T(@"C:\Musik\Mix\x.mp3", "Sonnentanz", "Klangkarussell", "Summer Mix", 1, albumArtist: "Various Artists");
        var plan = Renamer.Plan([t], @"C:\Musik\Mix", Renamer.DefaultPattern, _ => false, folders: false);
        Assert.Equal(@"C:\Musik\Mix\01 - Klangkarussell - Sonnentanz.mp3", plan[0].New);
    }

    [Fact]
    public void Slashes_and_forbidden_characters_in_values_do_not_create_folders()
    {
        var t = T(@"C:\x\a.mp3", "Wer? Was: Wie*", "AC/DC", "Live.", 1);
        Assert.Equal(Path.Combine("AC_DC", "Live", "01 - Wer_ Was- Wie_"), Renamer.Format(Renamer.DefaultPattern, t));
        Assert.Equal("_CON", Renamer.Clean("CON"));
        Assert.Equal("_com1.mp3", Renamer.Clean("com1.mp3"));
    }

    [Fact]
    public void Unknown_placeholder_is_an_error()
    {
        Assert.Throws<FormatException>(() => Renamer.Format("{Künstler}", T(@"C:\x\a.mp3")));
        Assert.Throws<FormatException>(() => Renamer.Format("[{Nr}", T(@"C:\x\a.mp3")));
    }

    [Fact]
    public void Plan_marks_unchanged_duplicates_and_existing_targets()
    {
        var root = @"C:\Musik";
        var tracks = new[]
        {
            T(@"C:\Musik\A\B\01 - X.flac", "X", "A", "B", 1),
            T(@"C:\Musik\eins.flac", "Y", "A", "B", 2),
            T(@"C:\Musik\zwei.flac", "Y", "A", "B", 2),
            T(@"C:\Musik\drei.flac", "Z", "A", "B", 3),
        };
        var existing = Path.GetFullPath(@"C:\Musik\A\B\03 - Z.flac");
        var plan = Renamer.Plan(tracks, root, "{Interpret}/{Album}/{Nr} - {Titel}", p => p == existing);
        Assert.Equal([RenameState.Unchanged, RenameState.Conflict, RenameState.Conflict, RenameState.Conflict], plan.Select(p => p.State));
    }

    [Fact]
    public void Case_only_change_is_no_conflict()
    {
        var t = T(@"C:\Musik\a\b\01 - x.mp3", "X", "A", "B", 1);
        var plan = Renamer.Plan([t], @"C:\Musik", "{Interpret}/{Album}/{Nr} - {Titel}", _ => true);
        Assert.Equal(RenameState.Ok, plan[0].State);
    }

    [Fact]
    public void Apply_moves_files_takes_cover_images_along_and_undo_restores_everything()
    {
        var old = Path.Combine(_dir, "unsortiert");
        Directory.CreateDirectory(old);
        var a = Path.Combine(old, "a.flac");
        var b = Path.Combine(old, "b.flac");
        File.WriteAllText(a, "a");
        File.WriteAllText(b, "b");
        File.WriteAllText(Path.Combine(old, "cover.jpg"), "img");
        var plan = Renamer.Plan([T(a, "Eins", "Band", "Platte", 1), T(b, "Zwei", "Band", "Platte", 2)], _dir, Renamer.DefaultPattern);
        var errors = new List<string>();

        var moves = Renamer.Apply(plan, _dir, errors);

        Assert.Empty(errors);
        var album = Path.Combine(_dir, "Band", "Platte");
        Assert.True(File.Exists(Path.Combine(album, "01 - Eins.flac")));
        Assert.True(File.Exists(Path.Combine(album, "cover.jpg")));
        Assert.False(Directory.Exists(old));

        Assert.Empty(Renamer.Undo(moves, _dir, errors));
        Assert.Empty(errors);
        Assert.Equal("a", File.ReadAllText(a));
        Assert.True(File.Exists(Path.Combine(old, "cover.jpg")));
        Assert.False(Directory.Exists(Path.Combine(_dir, "Band")));
    }

    [Fact]
    public void Copy_into_a_target_folder_keeps_sources_and_undo_deletes_the_copies()
    {
        var src = Path.Combine(_dir, "quelle");
        var dst = Path.Combine(_dir, "ziel");
        Directory.CreateDirectory(src);
        var a = Path.Combine(src, "a.flac");
        File.WriteAllText(a, "a");
        File.WriteAllText(Path.Combine(src, "cover.jpg"), "img");
        var plan = Renamer.Plan([T(a, "Eins", "Band", "Platte", 1)], src, Renamer.DefaultPattern, targetDir: dst);
        Assert.Equal(Path.Combine(dst, "Band", "Platte", "01 - Eins.flac"), plan[0].New);
        // ohne Ordner: alle Dateien direkt in den Zielordner
        Assert.Equal(Path.Combine(dst, "01 - Eins.flac"), Renamer.Plan([T(a, "Eins", "Band", "Platte", 1)], src, Renamer.DefaultPattern, folders: false, targetDir: dst)[0].New);
        var errors = new List<string>();

        var moves = Renamer.Apply(plan, src, errors, copy: true);

        Assert.Empty(errors);
        Assert.True(File.Exists(a));
        Assert.True(File.Exists(Path.Combine(dst, "Band", "Platte", "cover.jpg")));
        Assert.Empty(Renamer.Undo(moves, dst, errors, copy: true));
        Assert.Empty(errors);
        Assert.True(File.Exists(a) && File.Exists(Path.Combine(src, "cover.jpg")));
        Assert.False(Directory.Exists(Path.Combine(dst, "Band")));
    }

    [Fact]
    public void Undo_keeps_moves_that_could_not_go_back()
    {
        var a = Path.Combine(_dir, "a.flac");
        var b = Path.Combine(_dir, "b.flac");
        File.WriteAllText(a, "a");
        File.WriteAllText(b, "b");
        var errors = new List<string>();
        var moves = Renamer.Apply(Renamer.Plan([T(a, "Eins", "Band", "Platte", 1), T(b, "Zwei", "Band", "Platte", 2)], _dir, Renamer.DefaultPattern), _dir, errors);
        Assert.Equal(2, moves.Count);

        // eine Datei ist gerade offen (z. B. im Player): sie bleibt für ein zweites Rückgängig gemerkt
        List<RenameMove> left;
        using (File.Open(moves[1].To, FileMode.Open, FileAccess.Read, FileShare.None))
            left = Renamer.Undo(moves, _dir, errors);
        Assert.Equal([moves[1]], left);
        Assert.Single(errors);
        Assert.True(File.Exists(a));

        Assert.Empty(Renamer.Undo(left, _dir, errors));
        Assert.Equal("b", File.ReadAllText(b));
    }

    [Fact]
    public void Undo_never_deletes_the_last_copy()
    {
        var src = Path.Combine(_dir, "quelle");
        Directory.CreateDirectory(src);
        var a = Path.Combine(src, "a.flac");
        File.WriteAllText(a, "a");
        var errors = new List<string>();
        var dst = Path.Combine(_dir, "ziel");
        var moves = Renamer.Apply(Renamer.Plan([T(a, "Eins", "Band", "Platte", 1)], src, Renamer.DefaultPattern, targetDir: dst), src, errors, copy: true);
        File.Delete(a);

        Assert.Equal(moves, Renamer.Undo(moves, dst, errors, copy: true));
        Assert.Single(errors);
        Assert.Equal("a", File.ReadAllText(moves[0].To));
    }

    [Fact]
    public void Undo_keeps_everything_when_the_drive_or_all_files_are_missing()
    {
        var free = Enumerable.Range('D', 23).Select(c => (char)c + @":\").First(d => !Directory.Exists(d));
        List<RenameMove> gone = [new(free + "alt1.mp3", free + "neu1.mp3"), new(free + "alt2.mp3", free + "neu2.mp3")];
        var errors = new List<string>();
        Assert.Equal(gone, Renamer.Undo(gone, free, errors));
        Assert.Single(errors);
        // ein anderer Stick unter demselben Buchstaben: nichts davon ist da
        List<RenameMove> other = [new(Path.Combine(_dir, "alt.mp3"), Path.Combine(_dir, "neu.mp3"))];
        Assert.Equal(other, Renamer.Undo(other, _dir, errors));
    }

    [Fact]
    public void Planned_journal_undoes_a_run_that_broke_off()
    {
        var a = Path.Combine(_dir, "a.flac");
        var b = Path.Combine(_dir, "b.flac");
        File.WriteAllText(a, "a");
        File.WriteAllText(b, "b");
        var plan = Renamer.Plan([T(a, "Eins", "Band", "Platte", 1), T(b, "Zwei", "Band", "Platte", 2)], _dir, Renamer.DefaultPattern);
        var planned = Renamer.Planned(plan);
        var errors = new List<string>();
        // Absturz nach der ersten Datei
        Renamer.Apply(plan.Take(1), _dir, errors);

        Assert.Empty(Renamer.Undo(planned, _dir, errors));
        Assert.Empty(errors);
        Assert.Equal(("a", "b"), (File.ReadAllText(a), File.ReadAllText(b)));
    }

    [Fact]
    public void Built_in_templates_are_valid_patterns()
    {
        foreach (var t in Renamer.BuiltInTemplates)
            Assert.False(string.IsNullOrWhiteSpace(Renamer.Format(t.Pattern, T(@"C:\x\a.mp3", "Titel", "Band", "Album", 3))), t.Name);
    }

    [Fact]
    public void Journal_round_trips()
    {
        var file = Path.Combine(_dir, "j.json");
        Assert.Null(Renamer.SaveJournal(file, new Renamer.Journal(_dir, [new RenameMove("a", "b")], @"D:\Ziel", Copy: true)));
        var j = Renamer.LoadJournal(file);
        Assert.NotNull(j);
        Assert.Equal((_dir, "b", @"D:\Ziel", true), (j.Root, j.Moves[0].To, j.CleanRoot, j.Copy));
    }

    [Fact]
    public void Journal_that_cannot_be_written_leaves_the_old_one_untouched()
    {
        var file = Path.Combine(_dir, "j.json");
        Renamer.SaveJournal(file, new Renamer.Journal(_dir, [new RenameMove("alt", "x")]));
        // ein Ordner mit dem Namen der Zwischendatei: das Schreiben scheitert
        Directory.CreateDirectory(file + ".tmp");
        Assert.NotNull(Renamer.SaveJournal(file, new Renamer.Journal(_dir, [new RenameMove("neu", "y")])));
        Assert.Equal("alt", Renamer.LoadJournal(file)!.Moves[0].From);
    }

    [Fact]
    public void LocalizedPatternGivesSameNames()
    {
        var t = new TrackInfo(@"C:\m\a.flac") { Artist = "Gast", AlbumArtist = "Band", Album = "Eins", Title = "Lied", Track = 3, Year = 2020 };
        var de = Renamer.DefaultPattern;
        var en = "{AlbumArtist}/{Album}/[{Disc}-][{Track} - ][{TrackArtist} - ]{Title}";
        Assert.Equal(Renamer.Format(de, t), Renamer.Format(en, t));
    }

    [Fact]
    public void Undo_of_a_finished_copy_keeps_files_changed_since()
    {
        string At(string n) => Path.Combine(_dir, n);
        foreach (var n in new[] { "a.flac", "b.flac" }) File.WriteAllText(At(n), n);
        var errors = new List<string>();
        var done = Renamer.Apply([new(At("a.flac"), At("x.flac"), RenameState.Ok), new(At("b.flac"), At("y.flac"), RenameState.Ok)], _dir, errors, copy: true);
        File.WriteAllText(At("y.flac"), "eigene Datei gleichen Namens");
        Assert.Equal(At("y.flac"), Assert.Single(Renamer.Undo(done, _dir, errors, copy: true)).To);
        Assert.Single(errors);
        Assert.Equal(["a.flac", "b.flac", "y.flac"], Directory.GetFiles(_dir).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void Undo_of_a_broken_off_copy_deletes_only_our_own_copies()
    {
        string At(params string[] p) => Path.Combine([_dir, .. p]);
        foreach (var n in new[] { "eins", "zwei", "drei" }) File.WriteAllText(At(n + ".flac"), n);
        // „eins“ bekommt nur einen großen Anfangsbuchstaben: gleicher Ordner, dieselbe Datei
        var plan = Renamer.Plan([T(At("eins.flac"), "Eins", "B", "P", 1), T(At("zwei.flac"), "Neu", "B", "P", 2), T(At("drei.flac"), "Fremd", "B", "P", 3)], _dir, "{Titel}", folders: false, targetDir: _dir);
        Assert.All(plan, i => Assert.Equal(RenameState.Ok, i.State));
        var planned = Renamer.Planned(plan, copy: true);
        Assert.Equal(2, planned.Count);
        // Absturz nach „zwei“; „Fremd.flac“ hat inzwischen jemand anderes angelegt
        File.Copy(At("zwei.flac"), At("Neu.flac"));
        File.WriteAllText(At("Fremd.flac"), "etwas anderes");

        var errors = new List<string>();
        // auch ein altes Protokoll, das „eins“ noch enthält, löscht das Original nicht
        var left = Renamer.Undo([new(At("eins.flac"), At("Eins.flac")), .. planned], _dir, errors, copy: true);
        Assert.Equal(At("Fremd.flac"), Assert.Single(left).To);
        Assert.Single(errors);
        Assert.Equal(["drei.flac", "eins.flac", "Fremd.flac", "zwei.flac"], Directory.GetFiles(_dir).Select(Path.GetFileName).Order(StringComparer.OrdinalIgnoreCase));
    }
}

/// <summary>Stellt die Sprache um, die für alle Tests gilt: läuft darum allein.</summary>
[CollectionDefinition("Sprache", DisableParallelization = true)]
[Collection("Sprache")]
public sealed class LanguageTests
{
    [Fact]
    public void English_templates_give_the_same_names_as_the_german_ones()
    {
        var t = new TrackInfo(@"C:\m\a.flac") { Artist = "Gast", AlbumArtist = "Band", Album = "Eins", Title = "Lied", Genre = "Pop", Track = 3, Disc = 2, DiscCount = 2, Year = 2020 };
        L.Set(UiLanguage.German);
        var de = Renamer.BuiltInTemplates.Select(x => x.Pattern).ToList();
        try
        {
            L.Set(UiLanguage.English);
            var en = Renamer.BuiltInTemplates.Select(x => x.Pattern).ToList();
            Assert.All(en, p => Assert.DoesNotContain("{Titel}", p));
            Assert.Equal(de.Select(p => Renamer.Format(p, t)), en.Select(p => Renamer.Format(p, t)));
        }
        finally
        {
            L.Set(UiLanguage.German);
        }
    }
}
