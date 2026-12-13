using System.Text.Json;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Online;
using GimboAudioman.Core.Settings;
using GimboAudioman.Core.Util;

namespace GimboAudioman.Core.Tests;

public sealed class OnlineAndSettingsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gimbo-audioman-tests", Guid.NewGuid().ToString("N")[..8]);

    public OnlineAndSettingsTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    private static Release Rel() => new("it:1", "Album Eins", "Band A & Gast", "2019-05-03", "Indie Rock",
    [
        new(1, 1, "Morgenlicht", "Band A & Gast", TimeSpan.FromSeconds(201), "it:11"),
        new(1, 2, "Über den Dächern", "Band A feat. Gast", TimeSpan.FromSeconds(185), "it:12"),
        new(2, 1, "Abendrot", "Band A & Gast", TimeSpan.FromSeconds(240), "it:13"),
    ], 2);

    [Fact]
    public void Match_uses_disc_and_number_first()
    {
        var r = Rel();
        var a = new TrackInfo(@"C:\x\z.flac") { Track = 1, Disc = 2 };
        var b = new TrackInfo(@"C:\x\y.flac") { Track = 1, Disc = 1 };
        var m = AlbumMatch.Match([a, b], r);
        Assert.Equal("Abendrot", m[a].Title);
        Assert.Equal("Morgenlicht", m[b].Title);
    }

    [Fact]
    public void Match_without_numbers_uses_file_order_when_counts_fit_else_titles()
    {
        var r = Rel();
        var files = new[] { new TrackInfo(@"C:\x\03.wav"), new TrackInfo(@"C:\x\01.wav"), new TrackInfo(@"C:\x\02.wav") };
        var m = AlbumMatch.Match(files, r);
        Assert.Equal("Morgenlicht", m[files[1]].Title);
        Assert.Equal("Abendrot", m[files[0]].Title);

        var one = new TrackInfo(@"C:\x\07 ueber den daechern (remaster).mp3");
        var single = new TrackInfo(@"C:\x\abendrot.mp3");
        var m2 = AlbumMatch.Match([one, single], Rel() with { Tracks = Rel().Tracks.Take(3).ToList() });
        Assert.Equal("Abendrot", m2[single].Title);
    }

    [Fact]
    public void Edit_from_release_fills_all_fields()
    {
        var r = Rel();
        var e = AlbumMatch.Edit(r, r.Tracks[2]);
        Assert.Equal(("Abendrot", "Band A & Gast", 2u, 2u, 1u, 2019u, "Indie Rock"), (e.Title, e.AlbumArtist, e.Disc, e.DiscCount, e.TrackCount, e.Year, e.Genre));
    }

    [Fact]
    public void Settings_backup_restores_on_next_load_and_rejects_foreign_files()
    {
        var store = new SettingsStore(_dir);
        Assert.True(store.TrySave(new AppSettings { OpusKbps = 96 }));
        var backup = Path.Combine(_dir, "sicherung.json");
        SettingsStore.Export(backup, new AppSettings { OpusKbps = 192, RenamePattern = "{Titel}" });

        var foreign = Path.Combine(_dir, "fremd.json");
        File.WriteAllText(foreign, """{ "Profiles": [] }""");
        Assert.Throws<InvalidDataException>(() => store.PrepareRestore(foreign));

        store.PrepareRestore(backup);
        Assert.Equal(96, JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(store.SettingsFile), SettingsStore.Json)!.OpusKbps);
        var loaded = new SettingsStore(_dir).Load();
        Assert.Equal(192, loaded.OpusKbps);
        Assert.Equal("{Titel}", loaded.RenamePattern);
        Assert.True(File.Exists(store.BeforeRestoreFile));
    }

    [Fact]
    public void Broken_settings_fall_back_to_backup_then_defaults()
    {
        var store = new SettingsStore(_dir);
        store.TrySave(new AppSettings { AacKbps = 128 });
        store.TrySave(new AppSettings { AacKbps = 192 });
        File.WriteAllText(store.SettingsFile, "{ kaputt");
        Assert.Equal(128, store.Load().AacKbps);
        File.Delete(store.SettingsFile + ".bak");
        Assert.Equal(256, store.Load().AacKbps);
    }

    [Fact]
    public void Update_reads_zip_asset_and_skips_prereleases()
    {
        var json = """
            { "tag_name": "v0.2.0", "assets": [ { "name": "Gimbo-Audioman-Setup-v0.2.0.exe", "browser_download_url": "https://x/s.exe" },
              { "name": "Gimbo-Audioman-v0.2.0.zip", "browser_download_url": "https://x/a.zip", "digest": "sha256:ABC" } ] }
            """;
        var r = AppUpdate.Parse(json);
        Assert.NotNull(r);
        Assert.Equal(("0.2.0", "https://x/a.zip", "abc"), (r.VersionText, r.ZipUrl.ToString(), r.Sha256));
        Assert.Null(AppUpdate.Parse(json.Replace("\"tag_name\"", "\"prerelease\": true, \"tag_name\"")));
    }
}
