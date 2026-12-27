using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Media;
using GimboAudioman.Core.Settings;

namespace GimboAudioman.Core.Tests;

public sealed class ConvertTests : IDisposable
{
    // 1×1-PNG als Cover
    public static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gimbo-audioman-tests", Guid.NewGuid().ToString("N")[..8]);

    public ConvertTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    private static TrackInfo T(string path, Codec c) => new(path) { Codec = c };

    [Theory]
    [InlineData(Codec.Flac, ConvertTarget.Opus, ConvertAction.Encode, SkipReason.None)]
    [InlineData(Codec.Wav, ConvertTarget.Flac, ConvertAction.Encode, SkipReason.None)]
    [InlineData(Codec.Mp3, ConvertTarget.Opus, ConvertAction.Skip, SkipReason.LossyToLossy)]
    [InlineData(Codec.Aac, ConvertTarget.Flac, ConvertAction.Skip, SkipReason.LossyToLossless)]
    [InlineData(Codec.Other, ConvertTarget.Mp3, ConvertAction.Skip, SkipReason.Unknown)]
    public void Plan_follows_the_lossy_rules(Codec codec, ConvertTarget target, ConvertAction action, SkipReason reason)
    {
        var p = Converter.Plan(T(@"C:\m\a.xyz", codec), target, new AppSettings(), null, _ => false);
        Assert.Equal(action, p.Action);
        Assert.Equal(reason, p.Reason);
    }

    [Fact]
    public void Lossy_sources_convert_to_any_format_when_switched_on()
    {
        var s = new AppSettings { ConvertLossy = true };
        Assert.Equal(ConvertAction.Encode, Converter.Plan(T(@"C:\m\a.mp3", Codec.Mp3), ConvertTarget.Opus, s, null, _ => false).Action);
        Assert.Equal(ConvertAction.Encode, Converter.Plan(T(@"C:\m\a.mp3", Codec.Mp3), ConvertTarget.Wav, s, null, _ => false).Action);
        Assert.Equal(ConvertAction.Encode, Converter.Plan(T(@"C:\m\a.m4a", Codec.Aac), ConvertTarget.Flac, s, null, _ => false).Action);
    }

    [Fact]
    public void Same_codec_in_other_container_is_a_remux_and_same_file_is_skipped()
    {
        var s = new AppSettings();
        Assert.Equal(ConvertAction.Remux, Converter.Plan(T(@"C:\m\a.aac", Codec.Aac), ConvertTarget.Aac, s, null, _ => false).Action);
        Assert.Equal(ConvertAction.Remux, Converter.Plan(T(@"C:\m\a.ogg", Codec.Opus), ConvertTarget.Opus, s, null, _ => false).Action);
        Assert.Equal(SkipReason.SameFormat, Converter.Plan(T(@"C:\m\a.opus", Codec.Opus), ConvertTarget.Opus, s, null, _ => false).Reason);
        Assert.Equal(SkipReason.TargetExists, Converter.Plan(T(@"C:\m\a.flac", Codec.Flac), ConvertTarget.Opus, s, null, _ => true).Reason);
    }

    [Fact]
    public void Target_paths_per_output_mode()
    {
        var src = Path.GetFullPath(@"C:\Musik\Band\Album\01.flac");
        Assert.Equal(Path.GetFullPath(@"C:\Musik\Band\Album\Opus\01.opus"), Converter.TargetPath(src, ConvertTarget.Opus, new AppSettings(), null));
        Assert.Equal(Path.GetFullPath(@"C:\Musik\Band\Album\01.mp3"),
            Converter.TargetPath(src, ConvertTarget.Mp3, new AppSettings { OutputMode = OutputMode.SameFolder }, null));
        Assert.Equal(Path.GetFullPath(@"D:\Handy\Band\Album\01.m4a"),
            Converter.TargetPath(src, ConvertTarget.Aac, new AppSettings { OutputMode = OutputMode.Folder, OutputFolder = @"D:\Handy" }, @"C:\Musik"));
    }

    [Fact]
    public void Codec_detection_tells_alac_from_aac_and_opus_from_vorbis()
    {
        Assert.Equal(Codec.Alac, Codecs.Detect("a.m4a", "MPEG-4 Audio (alac)"));
        Assert.Equal(Codec.Aac, Codecs.Detect("a.m4a", "MPEG-4 Audio (mp4a)"));
        Assert.Equal(Codec.Opus, Codecs.Detect("a.ogg", "Opus Version 1 Audio"));
        Assert.Equal(Codec.Vorbis, Codecs.Detect("a.ogg", "Vorbis Version 0 Audio"));
        Assert.True(Codecs.IsLossless(Codec.Alac));
        Assert.False(Codecs.IsLossless(Codec.Opus));
    }

    [Fact]
    public void Mp3_arguments_use_vbr_or_fixed_bitrate()
    {
        var p = new ConvertPlan(T(@"C:\a.flac", Codec.Flac), @"C:\a.mp3", ConvertAction.Encode);
        Assert.Contains("-q:a", Converter.Args(p, ConvertTarget.Mp3, new AppSettings(), "o.mp3"));
        var fixedRate = Converter.Args(p, ConvertTarget.Mp3, new AppSettings { Mp3Kbps = 320 }, "o.mp3");
        Assert.Contains("320k", fixedRate);
    }

    /// <summary>FLAC mit Tags und Cover nach Opus, AAC und MP3: alles muss mitkommen.</summary>
    [SkippableTheory]
    [InlineData(ConvertTarget.Opus)]
    [InlineData(ConvertTarget.Aac)]
    [InlineData(ConvertTarget.Mp3)]
    public async Task Converting_keeps_tags_and_cover(ConvertTarget target)
    {
        var flac = await MakeFlacAsync();
        TagIo.Write(flac, new TagEdit { Title = "Morgenlicht", Artist = "Band A", Album = "Album Eins", Track = 3, Year = 2019, Composer = "Komponistin K", Comment = "Live" });
        TagIo.SetCover(flac, Png);

        var src = TagIo.Read(flac);
        Assert.True(src.Lossless);
        var plan = Converter.Plan(src, target, new AppSettings(), _dir);
        Assert.Equal(ConvertAction.Encode, plan.Action);
        var r = await Converter.RunAsync(plan, target, new AppSettings());

        Assert.True(r.Ok, r.Error);
        Assert.Null(r.Error);
        var dst = TagIo.Read(plan.Target);
        Assert.Equal(Converter.CodecOf(target), dst.Codec);
        Assert.Equal("Morgenlicht", dst.Title);
        Assert.Equal("Band A", dst.Artist);
        Assert.Equal(3u, dst.Track);
        Assert.Equal(2019u, dst.Year);
        Assert.Equal(("Komponistin K", "Live"), (dst.Composer, dst.Comment));
        // umgewandelte Dateien bekommen das Cover geräte-sicher als Standard-JPEG
        Assert.True(CoverImage.IsBaselineJpeg(TagIo.ReadCover(plan.Target)!));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(plan.Target)!, "*.gimbo-*"));
    }

    [SkippableFact]
    public async Task Tag_edit_changes_only_given_fields_and_clears_with_empty_text()
    {
        var flac = await MakeFlacAsync();
        TagIo.Write(flac, new TagEdit { Title = "A", Artist = "B", Genre = "Rock; Pop" });
        TagIo.Write(flac, new TagEdit { Artist = "C", Genre = "" });
        var t = TagIo.Read(flac);
        Assert.Equal("A", t.Title);
        Assert.Equal("C", t.Artist);
        Assert.Equal("", t.Genre);
        TagIo.RemoveCovers(flac);
        Assert.Null(TagIo.ReadCover(flac));
    }

    [SkippableFact]
    public async Task Wav_gets_tags_too()
    {
        var wav = await MakeAsync("wav");
        TagIo.Write(wav, new TagEdit { Title = "Roh", Track = 1 });
        Assert.Equal("Roh", TagIo.Read(wav).Title);
    }

    private Task<string> MakeFlacAsync() => MakeAsync("flac");

    private async Task<string> MakeAsync(string ext, int seconds = 1, bool noise = false)
    {
        var exe = Ffmpeg.Find();
        Skip.If(exe is null, "ffmpeg nicht gefunden (FFMPEG_DIR setzen)");
        var file = Path.Combine(_dir, $"ton-{Guid.NewGuid().ToString("N")[..4]}.{ext}");
        var r = await Ffmpeg.RunAsync(exe!, ["-hide_banner", "-nostdin", "-y", "-f", "lavfi", "-i", noise ? $"anoisesrc=duration={seconds}:amplitude=0.3:seed=7" : $"sine=frequency=440:duration={seconds}", "-ac", "2", file]);
        Assert.True(r.ExitCode == 0, r.StdErr);
        return file;
    }

    [Fact]
    public async Task Existing_target_is_refused_before_converting()
    {
        var src = Path.Combine(_dir, "a.flac");
        var dst = Path.Combine(_dir, "a.opus");
        File.WriteAllText(src, "kein Ton, ffmpeg würde scheitern");
        File.WriteAllText(dst, "alt");
        var r = await Converter.RunAsync(new ConvertPlan(T(src, Codec.Flac), dst, ConvertAction.Encode), ConvertTarget.Opus, new AppSettings());
        Assert.Equal((false, Converter.ReasonText(SkipReason.TargetExists)), (r.Ok, r.Error));
        Assert.Equal("alt", File.ReadAllText(dst));
    }

    [SkippableFact]
    public async Task Music_video_is_never_replaced_by_its_sound()
    {
        var exe = Ffmpeg.Find();
        Skip.If(exe is null, "ffmpeg nicht gefunden (FFMPEG_DIR setzen)");
        var mp4 = Path.Combine(_dir, "Konzert.mp4");
        var r = await Ffmpeg.RunAsync(exe!, ["-hide_banner", "-nostdin", "-y", "-f", "lavfi", "-i", "testsrc=duration=1:size=64x64:rate=10", "-f", "lavfi", "-i", "sine=duration=1", "-c:v", "mpeg4", "-c:a", "aac", "-shortest", mp4]);
        Assert.True(r.ExitCode == 0, r.StdErr);
        var src = TagIo.Read(mp4);
        Assert.True(src.HasVideo);
        var plan = Converter.Plan(src, ConvertTarget.Aac, new AppSettings { OutputMode = OutputMode.Replace }, null);
        Assert.Equal((ConvertAction.Skip, SkipReason.HasVideo), (plan.Action, plan.Reason));
        // ohne Ersetzen bleibt das Video liegen: Ton herausziehen geht weiter
        Assert.Equal(ConvertAction.Remux, Converter.Plan(src, ConvertTarget.Aac, new AppSettings(), null).Action);
        Assert.False(TagIo.Read(await MakeAsync("m4a")).HasVideo);
    }

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cut_off_source_is_reported_so_it_is_never_replaced(bool half)
    {
        var flac = await MakeAsync("flac", seconds: 10);
        var plan = Converter.Plan(TagIo.Read(flac), ConvertTarget.Opus, new AppSettings(), null);
        if (half)
            using (var f = File.OpenWrite(flac)) f.SetLength(f.Length / 2);
        var r = await Converter.RunAsync(plan, ConvertTarget.Opus, new AppSettings());
        Assert.True(r.Ok, r.Error);
        Assert.Equal(half, r.Error is not null);
    }

    [SkippableTheory]
    [InlineData("flac", ConvertTarget.Opus)]
    [InlineData("m4a", ConvertTarget.Opus)]
    [InlineData("flac", ConvertTarget.Aac)]
    public async Task Damage_in_the_middle_is_reported_although_the_length_fits(string ext, ConvertTarget target)
    {
        var src = await MakeAsync(ext, seconds: 20);
        var plan = Converter.Plan(TagIo.Read(src), target, new AppSettings { ConvertLossy = true }, null);
        using (var f = File.OpenWrite(src))
        {
            f.Position = f.Length * 2 / 5;
            f.Write(new byte[f.Length / 5]);
        }
        var r = await Converter.RunAsync(plan, target, new AppSettings());
        Assert.True(r.Ok, r.Error);
        Assert.NotNull(r.Error);
    }

    [SkippableTheory]
    [InlineData("ogg", ConvertTarget.Aac, 64)]
    [InlineData("opus", ConvertTarget.Aac, 64)]
    [InlineData("flac", ConvertTarget.Opus, 64)]
    [InlineData("wv", ConvertTarget.Opus, 64)]
    [InlineData("wv", ConvertTarget.Opus, 0)]
    [InlineData("aac", ConvertTarget.Aac, 64)]
    [InlineData("aac", ConvertTarget.Aac, -1)]
    [InlineData("mp3", ConvertTarget.Opus, -1)]
    [InlineData("ogg", ConvertTarget.Aac, 0)]
    [InlineData("opus", ConvertTarget.Aac, 0)]
    [InlineData("flac", ConvertTarget.Opus, 0)]
    [InlineData("aac", ConvertTarget.Aac, 0)]
    [InlineData("mp3", ConvertTarget.Opus, 0)]
    public async Task Small_damage_is_reported_and_healthy_files_are_not(string ext, ConvertTarget target, int damage)
    {
        var src = await MakeAsync(ext, seconds: 20, noise: true);
        // großes Cover: Größe und Dauer dürfen trotzdem als passend gelten
        if (ext is "mp3" or "flac") TagIo.SetCover(src, new byte[300_000]);
        using (var f = File.OpenWrite(src))
        {
            // 0 = heil, -1 = halbiert, sonst so viele Bytes zerstört
            if (damage < 0) f.SetLength(f.Length / 2);
            else
            {
                f.Position = f.Length * 3 / 5;
                f.Write(new byte[damage]);
            }
        }
        var s = new AppSettings { ConvertLossy = true };
        var r = await Converter.RunAsync(Converter.Plan(TagIo.Read(src), target, s, null), target, s);
        Assert.True(r.Ok, r.Error);
        Assert.Equal(damage != 0, r.Error is not null);
    }

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cut_off_vbr_mp3_is_reported(bool half)
    {
        var vbr = await Converter.RunAsync(Converter.Plan(TagIo.Read(await MakeAsync("flac", seconds: 20)), ConvertTarget.Mp3, new AppSettings { Mp3Kbps = 0 }, null), ConvertTarget.Mp3, new AppSettings { Mp3Kbps = 0 });
        Assert.True(vbr.Ok, vbr.Error);
        var mp3 = Directory.GetFiles(_dir, "*.mp3", SearchOption.AllDirectories).Single();
        Assert.True(TagIo.HasExactLength(mp3));
        var plan = Converter.Plan(TagIo.Read(mp3), ConvertTarget.Opus, new AppSettings { ConvertLossy = true }, null);
        if (half)
            using (var f = File.OpenWrite(mp3)) f.SetLength(f.Length / 2);
        var r = await Converter.RunAsync(plan, ConvertTarget.Opus, new AppSettings());
        Assert.True(r.Ok, r.Error);
        Assert.Equal(half, r.Error is not null);
    }

    [Theory]
    [InlineData(96000, ConvertTarget.Mp3, "48000")]
    [InlineData(176400, ConvertTarget.Mp3, "44100")]
    [InlineData(192000, ConvertTarget.Aac, "96000")]
    [InlineData(192000, ConvertTarget.Flac, "192000")]
    [InlineData(44100, ConvertTarget.Opus, "48000")]
    public void Normalize_picks_a_rate_the_encoder_can_do(int source, ConvertTarget target, string rate)
    {
        var plan = new ConvertPlan(new TrackInfo(@"C:\m\a.flac") { Codec = Codec.Flac, SampleRate = source }, @"C:\m\a.x", ConvertAction.Encode);
        var args = Converter.Args(plan, target, new AppSettings { NormalizeOnConvert = true }, "o");
        Assert.Equal(rate, args[args.IndexOf("-ar") + 1]);
    }

    [Fact]
    public void Normalize_adds_loudnorm_and_reencodes_remux()
    {
        var src = new TrackInfo(@"C:\m\a.aac") { Codec = Codec.Aac, SampleRate = 44100, Duration = TimeSpan.FromMinutes(3) };
        var s = new AppSettings { NormalizeOnConvert = true };
        var plan = new ConvertPlan(src, @"C:\m\a.m4a", ConvertAction.Remux);
        var args = Converter.Args(plan, ConvertTarget.Aac, s, @"C:\m\t.m4a");
        Assert.Contains("loudnorm=I=-16:TP=-1.5:LRA=11", args);
        Assert.DoesNotContain("copy", args);
        Assert.Equal("44100", args[args.IndexOf("-ar") + 1]);
    }
}
