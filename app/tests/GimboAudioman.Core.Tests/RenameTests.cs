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

    private string At(string name) => Path.Combine(_dir, name + ".flac");

    /// <summary>Legt Dateien an, deren Inhalt ihr alter Name ist, und plant sie auf den neuen Namen.</summary>
    private List<RenameItem> PlanTitles(params (string Old, string New)[] files)
    {
        foreach (var (old, _) in files) File.WriteAllText(At(old), old);
        return Renamer.Plan(files.Select(f => T(At(f.Old), f.New)), _dir, "{Titel}", folders: false);
    }

    /// <summary>„Name=Inhalt“ je Datei im Ordner.</summary>
    private string Names() => string.Join(" ", Directory.GetFiles(_dir).Select(f => Path.GetFileNameWithoutExtension(f) + "=" + File.ReadAllText(f)).Order(StringComparer.Ordinal));

    [Theory]
    [InlineData("01>02 02>01", "01=02 02=01")]
    [InlineData("01>02 02>03 03>01", "01=03 02=01 03=02")]
    [InlineData("01>02 02>03 03>04", "02=01 03=02 04=03")]
    [InlineData("03>04 01>02 02>03", "02=01 03=02 04=03")]
    [InlineData("01>02 02>01 05>06 06>07", "01=02 02=01 06=05 07=06")]
    public void Swapped_names_and_chains_are_renamed_and_undone(string wanted, string result)
    {
        var plan = PlanTitles([.. wanted.Split(' ').Select(x => (x[..2], x[3..]))]);
        var before = Names();
        Assert.All(plan, i => Assert.Equal(RenameState.Ok, i.State));
        var errors = new List<string>();
        var planned = Renamer.Planned(plan);

        // Absturz vor dem ersten Schritt: Rückgängig rührt nichts an
        List<RenameMove> back = [];
        Assert.Empty(Renamer.Undo(planned, _dir, errors, back: back));
        Assert.Empty(back);
        Assert.Equal(before, Names());

        var moves = Renamer.Apply(plan, _dir, errors);
        Assert.Equal(result, Names());
        Assert.Equal(planned, moves);

        // das Protokoll übersteht den Neustart
        var file = Path.Combine(Directory.CreateDirectory(Path.Combine(_dir, "p")).FullName, "j.json");
        Renamer.SaveJournal(file, new Renamer.Journal(_dir, moves));
        Assert.Empty(Renamer.Undo(Renamer.LoadJournal(file)!.Moves, _dir, errors, back: back));
        Assert.Empty(errors);
        Assert.Equal(moves.Count, back.Count);
        Assert.Equal(before, Names());
    }

    [Fact]
    public void A_name_stays_taken_when_its_file_stays()
    {
        // 03 bleibt (unverändert), also auch 02 und 01
        Assert.Equal([RenameState.Conflict, RenameState.Conflict, RenameState.Unchanged], PlanTitles(("01", "02"), ("02", "03"), ("03", "03")).Select(i => i.State));
        // beim Kopieren wird kein Name frei
        Assert.All(Renamer.Plan([T(At("01"), "02"), T(At("02"), "01")], _dir, "{Titel}", folders: false, targetDir: _dir, copy: true), i => Assert.Equal(RenameState.Conflict, i.State));
        // Haken bei 02 weg: der Tausch geht nicht, 02 selbst zeigt weiter den Plan
        var swap = PlanTitles(("01", "02"), ("02", "01"));
        Assert.Equal([RenameState.Conflict, RenameState.Ok], Renamer.Settle(swap, i => i != 1).Select(i => i.State));
        Assert.Equal(swap, Renamer.Settle(swap, _ => true));
    }

    [Fact]
    public void A_swap_with_a_locked_file_changes_nothing_and_can_be_retried()
    {
        var plan = PlanTitles(("01", "02"), ("02", "03"), ("03", "01"));
        var before = Names();
        var errors = new List<string>();
        using (File.Open(At("02"), FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.Empty(Renamer.Apply(plan, _dir, errors));
        Assert.Single(errors);
        Assert.Equal(before, Names());

        var moves = Renamer.Apply(plan, _dir, errors);
        var after = Names();
        List<RenameMove> left;
        using (File.Open(At("02"), FileMode.Open, FileAccess.Read, FileShare.None))
            left = Renamer.Undo(moves, _dir, errors);
        Assert.Equal(moves, left);
        Assert.Equal(after, Names());
        // inzwischen bearbeitete Tags stören das Rückgängig nicht
        File.AppendAllText(At("01"), "+");
        Assert.Empty(Renamer.Undo(left, _dir, errors));
        Assert.Equal("01=01 02=02 03=03+", Names());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Undo_repairs_a_swap_that_broke_off(int steps)
    {
        var plan = PlanTitles(("01", "02"), ("02", "03"), ("03", "01"));
        var before = Names();
        var planned = Renamer.Planned(plan);
        var parked = At("01") + ".gimbo-tmp";
        foreach (var (from, to) in new[] { (At("01"), parked), (At("03"), At("01")), (At("02"), At("03")) }.Take(steps)) File.Move(from, to);

        var errors = new List<string>();
        Assert.Empty(Renamer.Undo(planned, _dir, errors));
        Assert.Empty(errors);
        Assert.Equal(before, Names());
    }

    [Fact]
    public void A_swap_stops_at_a_leftover_helper_file_and_undo_waits_for_the_right_stick()
    {
        var plan = PlanTitles(("01", "02"), ("02", "01"), ("05", "06"));
        File.WriteAllText(At("01") + ".gimbo-tmp", "früher");
        var before = Names();
        var errors = new List<string>();
        Assert.Equal(At("06"), Assert.Single(Renamer.Apply(plan, _dir, errors)).To);
        Assert.Single(errors);
        File.Move(At("06"), At("05"));
        Assert.Equal(before, Names());

        // nichts davon ist da: alles bleibt für später gemerkt
        var planned = Renamer.Planned(plan);
        foreach (var f in Directory.GetFiles(_dir)) File.Delete(f);
        Assert.Equal(planned, Renamer.Undo(planned, _dir, errors));
    }

    [Fact]
    public void Random_renames_never_lose_a_file_and_undo_restores_all()
    {
        var rnd = new Random(12);
        for (var round = 0; round < 150; round++)
        {
            foreach (var f in Directory.GetFiles(_dir)) File.Delete(f);
            var names = Enumerable.Range(10, 8).Select(i => i.ToString()).ToArray();
            var plan = PlanTitles([.. names.Select(n => (n, rnd.Next(4) == 0 ? "neu" + rnd.Next(4) : names[rnd.Next(names.Length)]))]);
            if (round % 2 == 0) plan = PlanTitles([.. names.Zip(names.OrderBy(_ => rnd.Next()).ToArray())]);
            var skip = round % 5 == 0 ? rnd.Next(names.Length) : -1;
            plan = Renamer.Settle(plan, i => i != skip);
            if (skip >= 0) plan.RemoveAt(skip);
            var before = Names();
            var errors = new List<string>();
            List<RenameMove> moves;
            using (round % 3 == 0 ? File.Open(At(names[rnd.Next(names.Length)]), FileMode.Open, FileAccess.Read, FileShare.None) : null)
                moves = Renamer.Apply(plan, _dir, errors);
            if (round % 3 != 0) Assert.Empty(errors);
            if (round % 3 != 0) Assert.Equal(plan.Count(i => i.State == RenameState.Ok), moves.Count);
            Assert.All(moves, m => Assert.Equal(Path.GetFileNameWithoutExtension(m.From), File.ReadAllText(m.To)));
            Assert.Equal(names, Directory.GetFiles(_dir).Select(File.ReadAllText).Order());
            errors.Clear();
            Assert.Empty(Renamer.Undo(moves, _dir, errors));
            Assert.Empty(errors);
            Assert.Equal(before, Names());
        }
    }

    [Fact]
    public void Undo_of_a_chain_that_broke_off_moves_only_what_had_moved()
    {
        var plan = PlanTitles(("01", "02"), ("02", "03"), ("03", "04"));
        var before = Names();
        var planned = Renamer.Planned(plan);
        File.Move(At("03"), At("04"));
        var errors = new List<string>();
        List<RenameMove> back = [];
        Assert.Empty(Renamer.Undo(planned, _dir, errors, back: back));
        Assert.Empty(errors);
        Assert.Equal(At("03"), Assert.Single(back).From);
        Assert.Equal(before, Names());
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
