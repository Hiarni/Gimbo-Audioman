using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Media;
using GimboAudioman.Core.Online;
using GimboAudioman.Core.Settings;
using GimboAudioman.Core.Util;

namespace GimboAudioman.Core.Tests;

public sealed class ToolsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gimbo-audioman-tests", Guid.NewGuid().ToString("N")[..8]);

    public ToolsTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    [Fact]
    public void Name_parse_reads_file_name_and_folders()
    {
        var e = NameParse.Parse(@"C:\Musik\03 - Band_A - Morgen Licht.flac", NameParse.DefaultPattern)!;
        Assert.Equal((3u, "Band A", "Morgen Licht"), (e.Track, e.Artist, e.Title));
        Assert.Null(e.Album);

        var f = NameParse.Parse(@"C:\Musik\Band A\2019 - Album Eins\01 - Titel - mit Strich.mp3", "{Interpret}/{Jahr} - {Album}/{Nr} - {Titel}")!;
        Assert.Equal(("Band A", 2019u, "Album Eins", 1u, "Titel - mit Strich"), (f.Artist, f.Year, f.Album, f.Track, f.Title));

        Assert.Null(NameParse.Parse(@"C:\Musik\Nur ein Name.mp3", NameParse.DefaultPattern));
        Assert.Equal("Solo", NameParse.Parse(@"C:\m\Solo.mp3", "[{Nr} - ]{Titel}")!.Title);
    }

    [Fact]
    public void Case_clean_and_feat()
    {
        Assert.Equal("The Best of the DJ in USA", TagTools.ChangeCase("the best OF the DJ in USA", CaseMode.Title));
        Assert.Equal("Song (feat. Someone)", TagTools.ChangeCase("SONG (FEAT. SOMEONE)", CaseMode.Title));
        Assert.Equal("Hello world", TagTools.ChangeCase("hELLO WORLD", CaseMode.Sentence));
        Assert.Equal("A, b!", TagTools.Clean("  A ,   b ! "));
        Assert.Equal("Band feat. X (feat. Y) feat. Z", TagTools.Feat("Band ft. X (Featuring Y) feat Z"));
        Assert.Equal("aXc", TagTools.Replace("abc", "B", "X", ignoreCase: true));
    }

    [Fact]
    public void Apply_sets_only_changed_chosen_fields()
    {
        var t = new TrackInfo("a.mp3") { Title = "song", Artist = "Band", Album = "album" };
        var e = TagTools.Apply(t, s => TagTools.ChangeCase(s, CaseMode.Title), ["Title", "Artist"]);
        Assert.Equal(new TagEdit { Title = "Song" }, e);
    }

    [Fact]
    public void Playlist_uses_relative_paths_on_same_drive()
    {
        var tracks = new[]
        {
            new TrackInfo(@"C:\Musik\Band\01.mp3") { Artist = "Band", Title = "Eins", Duration = TimeSpan.FromSeconds(185.4) },
            new TrackInfo(@"D:\Anders\02.flac"),
        };
        var m3u = Playlist.M3u(tracks, @"C:\Musik\Listen\mix.m3u");
        Assert.Equal("#EXTM3U\r\n#EXTINF:185,Band - Eins\r\n..\\Band\\01.mp3\r\n#EXTINF:-1,02\r\nD:\\Anders\\02.flac\r\n", m3u);
    }

    [Fact]
    public void Duplicates_group_by_name_and_length_best_first()
    {
        TrackInfo T(string p, string title, int sec, Codec c, int kbps = 0) =>
            new(p) { Artist = "Band", Title = title, Duration = TimeSpan.FromSeconds(sec), Codec = c, Bitrate = kbps };
        var groups = Duplicates.Find([
            T("a.mp3", "Song", 200, Codec.Mp3, 320),
            T("b.flac", "Song (Remastered 2011)", 201, Codec.Flac),
            T("c.mp3", "song!", 260, Codec.Mp3),
            new TrackInfo(@"x\Band - Song.opus") { Codec = Codec.Opus },
            T("d.mp3", "Anders", 200, Codec.Mp3),
        ]);
        var g = Assert.Single(groups);
        Assert.Equal(["b.flac", "a.mp3"], g.Take(2).Select(t => t.Path));
        Assert.Contains(g, t => t.Path.EndsWith("Song.opus"));
    }

    [Fact]
    public void Estimate_size_per_target()
    {
        var src = new TrackInfo(@"C:\a.flac") { Codec = Codec.Flac, Duration = TimeSpan.FromSeconds(100), SampleRate = 44100, Size = 30_000_000 };
        ConvertPlan P(string ext, ConvertAction a = ConvertAction.Encode) => new(src, @"C:\a" + ext, a);
        var s = new AppSettings();
        Assert.Equal(160 * 1000 / 8 * 100, Converter.EstimateBytes(P(".opus"), s));
        Assert.Equal(245 * 1000 / 8 * 100, Converter.EstimateBytes(P(".mp3"), s));
        Assert.Equal(44100L * 4 * 100, Converter.EstimateBytes(P(".wav"), s));
        Assert.Equal(0, Converter.EstimateBytes(P(".opus", ConvertAction.Skip), s));
        Assert.Equal(30_000_000, Converter.EstimateBytes(P(".flac", ConvertAction.Remux), s));
    }

    [SkippableTheory]
    [InlineData("mp3")]
    [InlineData("m4a")]
    [InlineData("opus")]
    public async Task Copying_tags_keeps_sort_names_and_replay_gain(string ext)
    {
        var flac = await MakeAsync("flac");
        var dst = await MakeAsync(ext);
        TagIo.Modify(flac, f =>
        {
            f.Tag.AlbumArtistsSort = ["Beatles, The"];
            f.Tag.TitleSort = "Lied, Das";
            (f.Tag.ReplayGainTrackGain, f.Tag.ReplayGainTrackPeak, f.Tag.ReplayGainAlbumGain) = (-6.5, 0.9, -5);
        });
        TagIo.CopyAll(flac, dst);
        using (var d = TagLib.File.Create(dst))
        {
            Assert.Equal(("Beatles, The", "Lied, Das"), (d.Tag.AlbumArtistsSort.Single(), d.Tag.TitleSort));
            if (ext == "opus") Assert.Equal("-2944", ((TagLib.Ogg.XiphComment)d.GetTag(TagLib.TagTypes.Xiph)).GetFirstField("R128_TRACK_GAIN"));
            else Assert.Equal((-6.5, -5), (d.Tag.ReplayGainTrackGain, d.Tag.ReplayGainAlbumGain));
        }
        // zurück: aus Opus wieder in dB bezogen auf −18 LUFS; angeglichen umgewandelt: ohne den alten Wert
        var back = await MakeAsync("flac");
        TagIo.CopyAll(dst, back);
        using (var b = TagLib.File.Create(back)) Assert.Equal(-6.5, b.Tag.ReplayGainTrackGain);
        var plain = await MakeAsync("mp3");
        TagIo.CopyAll(flac, plain, gain: false);
        using (var p = TagLib.File.Create(plain)) Assert.True(double.IsNaN(p.Tag.ReplayGainTrackGain));
    }

    [Fact]
    public void Lyrics_diff_shows_first_line_and_keep_passes_it()
    {
        var c = Assert.Single(TagDiff.Changes(new TrackInfo("a.mp3"), new TagEdit { Lyrics = "Zeile eins\nZeile zwei\n" }));
        Assert.Equal("Lyrics", c.Field);
        Assert.StartsWith("Zeile eins … (2", c.New);
        Assert.Equal("", c.Old);
        // ein vorhandener Text darf nicht als leer erscheinen: er wird überschrieben
        Assert.NotEqual("", Assert.Single(TagDiff.Changes(new TrackInfo("a.mp3") { HasLyrics = true }, new TagEdit { Lyrics = "x" })).Old);
        Assert.Equal("x", TagDiff.Keep(new TagEdit { Lyrics = "x" }, ["Lyrics"]).Lyrics);
        Assert.Null(TagDiff.Keep(new TagEdit { Lyrics = "x" }, ["Title"]).Lyrics);
    }

    [SkippableFact]
    public async Task Safe_write_keeps_file_visible_and_leaves_no_temp()
    {
        var flac = await MakeAsync("flac");
        TagIo.Write(flac, new TagEdit { Title = "Sicher", Lyrics = "La la\nLa" });
        Assert.Equal("Sicher", TagIo.Read(flac).Title);
        Assert.Equal("La la\nLa", TagIo.ReadLyrics(flac).Replace("\r\n", "\n"));
        TagIo.WriteLyrics(flac, "");
        Assert.Equal("", TagIo.ReadLyrics(flac));
        Assert.False(File.GetAttributes(flac).HasFlag(FileAttributes.Hidden));
        Assert.Equal([flac], Directory.GetFiles(_dir));

        // kaputte Datei: Fehler kommt hoch, das Original bleibt unverändert und keine Kopie liegt herum
        var bad = Path.Combine(_dir, "kaputt.mp3");
        File.WriteAllBytes(bad, [1, 2, 3]);
        Assert.ThrowsAny<Exception>(() => TagIo.Write(bad, new TagEdit { Title = "x" }));
        Assert.Equal([1, 2, 3], File.ReadAllBytes(bad));
        Assert.Equal(2, Directory.GetFiles(_dir).Length);
    }

    [SkippableFact]
    public async Task Broken_swap_never_deletes_the_only_copy()
    {
        var flac = await MakeAsync("flac");
        var ex = Assert.Throws<IOException>(() => TagIo.Modify(flac, f => f.Tag.Title = "Neu", (_, original) =>
        {
            File.Delete(original);
            throw new IOException("abgezogen");
        }));
        var copy = Assert.Single(Directory.GetFiles(_dir));
        Assert.Contains(copy, ex.Message);
        Assert.True(TagIo.IsOnlyCopy(copy));
        File.Copy(copy, flac);
        Assert.Equal("Neu", TagIo.Read(flac).Title);
        Assert.False(TagIo.IsOnlyCopy(copy));
    }

    [SkippableFact]
    public async Task Saving_waits_for_someone_who_only_reads_the_file_for_a_moment()
    {
        var flac = await MakeAsync("flac");
        var reader = new FileStream(flac, FileMode.Open, FileAccess.Read, FileShare.Read);
        var release = Task.Run(async () =>
        {
            await Task.Delay(300);
            reader.Dispose();
        });
        TagIo.Write(flac, new TagEdit { Title = "Neu" });
        await release;
        Assert.Equal("Neu", TagIo.Read(flac).Title);
        Assert.Single(Directory.GetFiles(_dir));
    }

    [SkippableTheory]
    [InlineData("flac")]
    [InlineData("mp3")]
    [InlineData("m4a")]
    [InlineData("opus")]
    [InlineData("aac")]
    public async Task Replay_gain_is_measured_and_written(string ext)
    {
        var file = await MakeAsync(ext);
        var r = await Loudness.MeasureAsync(Ffmpeg.Find()!, file, default);
        Assert.NotNull(r);
        Assert.InRange(r.Lufs, -40, 0);
        Assert.InRange(r.PeakDb, -30, 1);
        Loudness.WriteReplayGain(file, Loudness.Gain(r.Lufs), Math.Pow(10, r.PeakDb / 20));

        using var f = TagLib.File.Create(file);
        var text = ext switch
        {
            "mp3" or "aac" => TagLib.Id3v2.UserTextInformationFrame.Get((TagLib.Id3v2.Tag)f.GetTag(TagLib.TagTypes.Id3v2), "REPLAYGAIN_TRACK_GAIN", false).Text[0],
            "m4a" => ((TagLib.Mpeg4.AppleTag)f.GetTag(TagLib.TagTypes.Apple)).GetDashBox("com.apple.iTunes", "replaygain_track_gain"),
            "opus" => ((TagLib.Ogg.XiphComment)f.GetTag(TagLib.TagTypes.Xiph)).GetFirstField("R128_TRACK_GAIN"),
            _ => ((TagLib.Ogg.XiphComment)f.GetTag(TagLib.TagTypes.Xiph)).GetFirstField("REPLAYGAIN_TRACK_GAIN"),
        };
        if (ext == "opus")
        {
            // Opus: ganze Zahl in 1/256 dB bezogen auf −23 LUFS, und kein REPLAYGAIN_* daneben
            Assert.Equal((int)Math.Round((Loudness.Gain(r.Lufs) - 5) * 256), int.Parse(text));
            Assert.Null(((TagLib.Ogg.XiphComment)f.GetTag(TagLib.TagTypes.Xiph)).GetFirstField("REPLAYGAIN_TRACK_GAIN"));
            return;
        }
        Assert.Matches(@"^-?\d+\.\d\d dB$", text);
        if (ext == "mp3") Assert.Equal(3, ((TagLib.Id3v2.Tag)f.GetTag(TagLib.TagTypes.Id3v2)).Version);
    }

    [SkippableFact]
    public async Task Silent_track_is_measured_as_silent()
    {
        var exe = Ffmpeg.Find();
        Skip.If(exe is null, "ffmpeg nicht gefunden (FFMPEG_DIR setzen)");
        var file = Path.Combine(_dir, "still.flac");
        var r0 = await Ffmpeg.RunAsync(exe!, ["-hide_banner", "-nostdin", "-y", "-f", "lavfi", "-i", "anullsrc=r=44100:cl=stereo", "-t", "3", file]);
        Assert.True(r0.ExitCode == 0, r0.StdErr);
        var r = await Loudness.MeasureAsync(exe!, file, default);
        Assert.NotNull(r);
        Assert.True(r.Silent);
    }

    [SkippableFact]
    public async Task Replay_gain_refuses_wav()
    {
        var wav = await MakeAsync("wav");
        Assert.Throws<NotSupportedException>(() => Loudness.WriteReplayGain(wav, -3, 0.5));
        Assert.Equal([wav], Directory.GetFiles(_dir));
    }

    /// <summary>Echte Abfrage bei LRCLIB; nur mit GIMBO_NET_TESTS=1.</summary>
    [SkippableFact]
    public async Task Lyrics_come_from_lrclib()
    {
        Skip.IfNot(Environment.GetEnvironmentVariable("GIMBO_NET_TESTS") == "1");
        using var http = Lookup.CreateClient("test");
        var r = await Lyrics.GetAsync(http, new TrackInfo(@"x\Queen - Bohemian Rhapsody.mp3") { Duration = TimeSpan.FromSeconds(355) }, default);
        Assert.NotNull(r);
        Assert.Contains("Galileo", r.Plain);
        Assert.Contains("[0", r.Synced);
    }

    private async Task<string> MakeAsync(string ext)
    {
        var exe = Ffmpeg.Find();
        Skip.If(exe is null, "ffmpeg nicht gefunden (FFMPEG_DIR setzen)");
        var file = Path.Combine(_dir, $"ton-{Guid.NewGuid().ToString("N")[..4]}.{ext}");
        var r = await Ffmpeg.RunAsync(exe!, ["-hide_banner", "-nostdin", "-y", "-f", "lavfi", "-i", "sine=frequency=440:duration=3", "-ac", "2", file]);
        Assert.True(r.ExitCode == 0, r.StdErr);
        return file;
    }
}
