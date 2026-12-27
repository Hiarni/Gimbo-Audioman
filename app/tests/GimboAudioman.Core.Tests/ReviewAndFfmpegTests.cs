using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Media;
using GimboAudioman.Core.Util;

namespace GimboAudioman.Core.Tests;

public sealed class TagDiffTests
{
    private static readonly TrackInfo File = new("a.mp3") { Title = "Sonnentanz", Artist = "Klangkarussell", Track = 1, Year = 2012 };

    [Fact]
    public void Only_real_changes_are_listed()
    {
        var edit = new TagEdit { Title = "Sonnentanz", Artist = "Klangkarussell", Album = "Netzwerk", Track = 1, TrackCount = 12, Year = 2012, Genre = "", Composer = "K" };
        var c = TagDiff.Changes(File, edit);
        Assert.Equal(["Album", "Track", "Composer"], c.Select(x => x.Field));
        Assert.Equal(("1", "1 / 12"), (c[1].Old, c[1].New));
    }

    [Fact]
    public void Count_without_a_number_is_a_change_too()
    {
        var c = Assert.Single(TagDiff.Changes(new TrackInfo("a.mp3"), new TagEdit { TrackCount = 12 }));
        Assert.Equal(("Track", "", "– / 12"), (c.Field, c.Old, c.New));
        Assert.Equal(12u, TagDiff.Keep(new TagEdit { TrackCount = 12 }, ["Track"]).TrackCount);
    }

    [Fact]
    public void Keep_drops_unticked_fields_and_counts_go_with_their_number()
    {
        var edit = new TagEdit { Title = "T", Album = "A", Track = 3, TrackCount = 9, Comment = "c" };
        var kept = TagDiff.Keep(edit, ["Album", "Track"]);
        Assert.Equal(new TagEdit { Album = "A", Track = 3, TrackCount = 9 }, kept);
        Assert.True(TagDiff.Keep(edit, []).IsEmpty);
    }
}

public sealed class FfmpegSetupTests
{
    [Theory]
    [InlineData("8.0.1-full_build-www.gyan.dev", "8.0.1")]
    [InlineData("ffmpeg version 7.1-essentials_build", "7.1.0")]
    [InlineData("n6.1", "6.1.0")]
    public void Versions_are_read(string text, string expected) => Assert.Equal(Version.Parse(expected), FfmpegSetup.ParseVersion(text));

    [SkippableFact]
    public async Task Probe_reads_version_and_audio_encoders_of_a_real_ffmpeg()
    {
        var dir = Environment.GetEnvironmentVariable("FFMPEG_DIR");
        Skip.If(string.IsNullOrEmpty(dir), "FFMPEG_DIR fehlt");
        var c = await FfmpegSetup.ProbeAsync(dir!, bundled: false);
        Assert.NotNull(c);
        Assert.NotNull(c.Parsed);
        Assert.True(c.Complete, "libopus, aac, libmp3lame, flac, pcm_s16le erwartet");
        Assert.Null(await FfmpegSetup.ProbeAsync(Path.GetTempPath(), bundled: false));
    }

    [Fact]
    public void Git_builds_have_no_version() => Assert.Null(FfmpegSetup.ParseVersion("2025-01-04-git-abc"));

    private static FfmpegCandidate C(string dir, string v, bool bundled = false, bool complete = true) => new(dir, v, bundled, complete);

    [Fact]
    public void Auto_takes_the_newest_complete_one_and_prefers_built_in_on_ties()
    {
        var b = C(@"C:\b", "8.0", bundled: true);
        var pc = C(@"C:\pc", "8.1");
        var broken = C(@"C:\x", "9.0", complete: false);
        Assert.Same(pc, FfmpegSetup.Pick([b, pc, broken], FfmpegMode.Auto, null));
        var same = C(@"C:\pc2", "8.0");
        Assert.Same(b, FfmpegSetup.Pick([same, b], FfmpegMode.Auto, null));
        Assert.Same(b, FfmpegSetup.Pick([b, pc], FfmpegMode.Bundled, null));
        Assert.Same(broken, FfmpegSetup.Pick([b, pc, broken], FfmpegMode.Custom, @"C:\x\"));
        Assert.Same(pc, FfmpegSetup.Pick([b, pc], FfmpegMode.Custom, @"C:\gone"));
    }

    [Fact]
    public void Mirror_release_needs_the_shared_zip_with_checksum()
    {
        var sha = new string('a', 64);
        string Json(string name, string digest, bool pre = false) =>
            $$"""{"tag_name":"8.0.1","prerelease":{{(pre ? "true" : "false")}},"assets":[{"name":"{{name}}","browser_download_url":"https://github.com/x/{{name}}","digest":"{{digest}}"}]}""";
        var ok = FfmpegSetup.ParseMirror(Json("ffmpeg-8.0.1-full_build-shared.zip", "sha256:" + sha));
        Assert.Equal(("8.0.1", sha), (ok?.Version, ok?.Sha256));
        Assert.Null(FfmpegSetup.ParseMirror(Json("ffmpeg-8.0.1-essentials_build.zip", "sha256:" + sha)));
        Assert.Null(FfmpegSetup.ParseMirror(Json("ffmpeg-8.0.1-full_build-shared.zip", "")));
        Assert.Null(FfmpegSetup.ParseMirror(Json("ffmpeg-8.0.1-full_build-shared.zip", "sha256:" + sha, pre: true)));
        Assert.True(FfmpegSetup.IsNewer(ok!, "8.0-full_build"));
        Assert.False(FfmpegSetup.IsNewer(ok!, "8.0.1-full_build-shared"));
    }
}

public sealed class EtaTests
{
    [Fact]
    public void Remaining_time_and_end_follow_the_done_share()
    {
        var start = new DateTime(2026, 12, 13, 14, 0, 0);
        var eta = new Eta(start);
        var now = start.AddMinutes(1);
        Assert.Equal(TimeSpan.FromMinutes(3), eta.Remaining(0.25, now));
        Assert.Null(eta.Remaining(0.01, now));
        Assert.Null(eta.Remaining(0.5, start.AddSeconds(1)));
        Assert.Contains("14:04", eta.Text(0.25, now));
        Assert.Equal("1:02:03", Eta.Clock(new TimeSpan(1, 2, 3)));
        Assert.Equal("2:05", Eta.Clock(TimeSpan.FromSeconds(125)));
    }
}
