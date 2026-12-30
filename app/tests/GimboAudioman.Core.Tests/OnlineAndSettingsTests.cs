using System.Text.Json;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Media;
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
        Assert.Equal("Über den Dächern", m2[one].Title);
    }

    [Fact]
    public void Edit_from_release_fills_all_fields()
    {
        var r = Rel();
        var e = AlbumMatch.Edit(r, r.Tracks[2]);
        Assert.Equal(("Abendrot", "Band A & Gast", 2u, 2u, 1u, 2019u, "Indie Rock"), (e.Title, e.AlbumArtist, e.Disc, e.DiscCount, e.TrackCount, e.Year, e.Genre));
    }

    /// <summary>„Warm“ steht hinten: als Zahl gespeicherte ältere Auswahlen behalten ihre Bedeutung, Unbekanntes wird „Automatisch“.</summary>
    [Theory]
    [InlineData("1", ThemeMode.Light)]
    [InlineData("2", ThemeMode.Dark)]
    [InlineData("\"Warm\"", ThemeMode.Warm)]
    [InlineData("99", ThemeMode.System)]
    [InlineData("\"Sepia\"", ThemeMode.System)]
    [InlineData("null", ThemeMode.System)]
    public void Stored_theme_loads(string stored, ThemeMode expected)
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "settings.json"), $$"""{"Theme":{{stored}},"Parallel":3}""");
        var s = new SettingsStore(_dir).Load();
        Assert.Equal((expected, 3), (s.Theme, s.Parallel));
        Assert.True(new SettingsStore(_dir).TrySave(s));
        Assert.Equal(expected, new SettingsStore(_dir).Load().Theme);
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
        Assert.Throws<InvalidDataException>(() => store.PrepareRestore(File.ReadAllText(foreign)));

        // der Stick mit der Sicherung wird nach dem Lesen gezogen
        var text = File.ReadAllText(backup);
        File.Delete(backup);
        store.PrepareRestore(text);
        Assert.Equal(96, JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(store.SettingsFile), SettingsStore.Json)!.OpusKbps);
        var loaded = new SettingsStore(_dir).Load();
        Assert.Equal(192, loaded.OpusKbps);
        Assert.Equal("{Titel}", loaded.RenamePattern);
        Assert.True(File.Exists(store.BeforeRestoreFile));
    }

    [Fact]
    public void Restored_settings_never_bring_a_foreign_ffmpeg()
    {
        var store = new SettingsStore(_dir);
        store.TrySave(new AppSettings { FfmpegMode = FfmpegMode.Custom, FfmpegDir = @"D:\Mein\ffmpeg", FfmpegUpdateDir = @"C:\hier\update" });
        var backup = Path.Combine(_dir, "sicherung.json");
        AppSettings Restore(AppSettings s)
        {
            SettingsStore.Export(backup, s);
            store.PrepareRestore(File.ReadAllText(backup));
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(store.PendingRestoreFile), SettingsStore.Json)!;
        }
        var foreign = Restore(new AppSettings { OpusKbps = 96, FfmpegMode = FfmpegMode.Custom, FfmpegDir = @"\\fremd\x", FfmpegUpdateDir = @"\\fremd\y", FfmpegPreviousDir = @"\\fremd\z" });
        Assert.Equal((96, FfmpegMode.Auto, "", @"C:\hier\update", ""), (foreign.OpusKbps, foreign.FfmpegMode, foreign.FfmpegDir, foreign.FfmpegUpdateDir, foreign.FfmpegPreviousDir));
        // die eigene Sicherung vom selben PC behält den eigenen Ordner
        var own = Restore(new AppSettings { FfmpegMode = FfmpegMode.Custom, FfmpegDir = @"D:\Mein\ffmpeg" });
        Assert.Equal((FfmpegMode.Custom, @"D:\Mein\ffmpeg"), (own.FfmpegMode, own.FfmpegDir));
    }

    /// <summary>Liefert ein paar Bytes und dann nie wieder etwas.</summary>
    private sealed class StallingStream : MemoryStream
    {
        private bool _sent;
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            if (_sent) await Task.Delay(Timeout.Infinite, ct);
            _sent = true;
            buffer.Span[..3].Fill(1);
            return 3;
        }
    }

    [Fact]
    public async Task Stalled_download_gives_up_and_can_be_cancelled()
    {
        using var http = new HttpClient(new LookupTests.FakeWeb(_ => new(System.Net.HttpStatusCode.OK) { Content = new StreamContent(new StallingStream()) }));
        var file = Path.Combine(_dir, "laden.zip");
        var url = new Uri("https://beispiel.test/x.zip");
        await Assert.ThrowsAsync<IOException>(() => Download.ToFileAsync(http, url, file, null, default, TimeSpan.FromMilliseconds(200)));

        // Abbrechen von Hand: kein Fehler wegen der Verbindung, und nichts bleibt neben der EXE liegen
        using var cts = new CancellationTokenSource(200);
        var exe = Path.Combine(_dir, "app", "GimboAudioman.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => AppUpdate.PrepareAsync(http, new AppRelease(new Version(9, 0, 0), url, Hash), exe, null, cts.Token));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(exe)!));
    }

    [Fact]
    public void Swapped_update_can_go_back()
    {
        var exe = Path.Combine(_dir, "GimboAudioman.exe");
        File.WriteAllText(exe, "alt");
        File.WriteAllText(exe + ".new", "neu");
        AppUpdate.Swap(exe, exe + ".new");
        Assert.Equal("neu", File.ReadAllText(exe));
        AppUpdate.Undo(exe);
        Assert.Equal("alt", File.ReadAllText(exe));
        Assert.False(File.Exists(exe + ".old"));
    }

    [Fact]
    public void Update_check_is_due_after_six_hours_and_after_a_clock_set_back()
    {
        var now = new DateTime(2026, 12, 27, 12, 0, 0);
        Assert.False(AppUpdate.IsDue(now.AddHours(-5), now));
        Assert.True(AppUpdate.IsDue(now.AddHours(-6), now));
        Assert.True(AppUpdate.IsDue(now.AddDays(3), now));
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

    private static readonly System.Security.Cryptography.ECDsa TestKey = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
    private static string TestPub => Convert.ToBase64String(TestKey.ExportSubjectPublicKeyInfo());
    private const string Zip = "Gimbo-Audioman-v0.2.0.zip";
    private static readonly string Hash = new('a', 64);

    private static string Signed(params (string Name, string Sha)[] packages) =>
        "Notizen\n\n<!-- gimbo-signature\n" + string.Concat(packages.Select(p => p.Name + " " + Convert.ToBase64String(
            TestKey.SignData(System.Text.Encoding.UTF8.GetBytes($"{p.Name}\n{p.Sha}"), System.Security.Cryptography.HashAlgorithmName.SHA256)) + "\n")) + "-->";

    private static string Release(string? notes, string zip = Zip) => System.Text.Json.JsonSerializer.Serialize(new
    {
        tag_name = "v0.2.0",
        body = notes,
        assets = new object[]
        {
            new { name = "Gimbo-Audioman-Setup-v0.2.0.exe", browser_download_url = "https://x/s.exe" },
            new { name = zip, browser_download_url = "https://x/a.zip", digest = "sha256:" + Hash.ToUpperInvariant() },
        },
    });

    [Fact]
    public void Update_reads_signed_zip_asset_and_skips_prereleases()
    {
        var json = Release(Signed((Zip, Hash)));
        var r = AppUpdate.Parse(json, TestPub);
        Assert.NotNull(r);
        Assert.Equal(("0.2.0", "https://x/a.zip", Hash, false), (r.VersionText, r.ZipUrl.ToString(), r.Sha256, r.SignatureMissing));
        Assert.Null(AppUpdate.Parse(json.Replace("\"tag_name\"", "\"prerelease\":true,\"tag_name\""), TestPub));
    }

    [Fact]
    public void Update_refuses_a_checksum_without_matching_signature()
    {
        foreach (var json in new[]
                 {
                     Release(null),                                                  // keine Signatur
                     Release(Signed((Zip, new string('e', 64)))),                    // über eine andere Prüfsumme
                     Release(Signed(("Gimbo-Audioman-v0.1.0.zip", Hash))),           // Signatur eines älteren Pakets
                     Release(Signed(("Gimbo-Audioman-v0.1.0.zip", Hash)), "Gimbo-Audioman-v0.1.0.zip"), // altes Paket unter neuem Tag
                 })
        {
            var r = AppUpdate.Parse(json, TestPub);
            Assert.True(r is { SignatureMissing: true, Sha256: null });
        }
        // mit einem fremden Schlüssel signiert: der eingebaute Gimbo-Schlüssel lehnt ab
        Assert.True(AppUpdate.Parse(Release(Signed((Zip, Hash)))) is { SignatureMissing: true });
    }

    [Fact]
    public void Changelog_reads_versions_points_and_fixes_from_both_changelogs()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
        foreach (var file in new[] { "CHANGELOG.md", "CHANGELOG.en.md" })
        {
            var all = Changelog.Parse(File.ReadAllText(Path.Combine(root, file)));
            Assert.True(all.Count >= 10);
            var v112 = all.Single(e => e.Version == "1.1.2");
            Assert.Equal((2, 8), (v112.Points.Length, v112.Fixes.Length));
            Assert.All(all.SelectMany(e => e.Points.Concat(e.Fixes)), t => Assert.DoesNotContain("<", t));
        }
        // Notizen eines Releases: die Punkte der gewählten Sprache, ohne Markdown
        const string body = "### DE Deutsch\n\n* Neu **fett**\n\n| <picture>x</picture> | Fix |\n### GB English\n\n* New `code`\n";
        Assert.Equal(["Neu fett"], Changelog.ReleasePoints(body, german: true));
        Assert.Equal(["New code"], Changelog.ReleasePoints(body, german: false));
    }

    [Fact]
    public void Update_accepts_a_signature_from_the_real_gimbo_key()
    {
        // echte Signatur über ein Paket, das es nie gab: prüft, dass der eingebaute Schlüssel stimmt
        var r = AppUpdate.Parse(Release("<!-- gimbo-signature\n" + Zip + " fvt8gfiGZahfF56wC/kIWCMnDq9DCPWoYoX9cqMfyYbUwrpOYpqpfpWQx9U4xGmeUft6+VU0XbuAa/rdGgsArQ==\n-->"));
        Assert.True(r is { SignatureMissing: false, Sha256.Length: 64 });
    }
}
