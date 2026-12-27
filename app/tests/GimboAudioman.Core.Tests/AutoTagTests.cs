using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Online;

namespace GimboAudioman.Core.Tests;

public sealed class AutoTagTests
{
    private static TrackInfo F(string path, string album = "Album Eins", string title = "", uint nr = 0) =>
        new(path) { Album = album, Title = title, Track = nr };

    private static Release Rel(params string[] titles) =>
        new("it:1", "Album Eins", "Band A", "2021", "", titles.Select((t, i) => new ReleaseTrack(1, i + 1, t, "Band A", TimeSpan.Zero, "rec" + i)).ToList(), 1);

    [Fact]
    public void AlbumsGroupByFolderAndAlbumAndSkipUntagged()
    {
        var albums = AutoTag.Albums([F(@"D:\A\1.flac"), F(@"D:\A\2.flac", "album eins"), F(@"D:\B\1.flac"), F(@"D:\C\x.wav", "")]);
        Assert.Equal(2, albums.Count);
        Assert.Equal(2, albums.Single(a => a[0].Path.StartsWith(@"D:\A")).Count);
    }

    [Fact]
    public void PickNeedsScoreTitleAndTrackCount()
    {
        ReleaseHit H(string id, string title, int tracks, int score) => new(id, title, "Band A", "2021", "DE", tracks, "CD", score);
        Assert.Equal("ok", AutoTag.Pick([H("low", "Album Eins", 3, 80), H("ok", "Album Eins", 3, 95), H("count", "Album Eins", 5, 100)], "Album Eins", 3)?.Id);
        Assert.Null(AutoTag.Pick([H("other", "Ganz anderes Werk", 3, 100)], "Album Eins", 3));
        Assert.Null(AutoTag.Pick([H("low", "Album Eins", 3, 89)], "Album Eins", 3));
    }

    [Fact]
    public void SureOnlyWhenEveryFileMatchesAndTitlesAgree()
    {
        var files = new List<TrackInfo> { F("1", title: "Morgenlicht", nr: 1), F("2", title: "Nachtzug", nr: 2) };
        Assert.True(AutoTag.Sure(files, AlbumMatch.Match(files, Rel("Morgenlicht", "Nachtzug"))));
        Assert.False(AutoTag.Sure(files, AlbumMatch.Match(files, Rel("Morgenlicht", "Völlig anders"))));
        var three = files.Append(F("3", title: "Zugabe", nr: 9)).ToList();
        Assert.False(AutoTag.Sure(three, AlbumMatch.Match(three, Rel("Morgenlicht", "Nachtzug"))));
        // reine Nummern: nur wenn jede Länge passt, sonst wäre jedes gleichnamige Album mit gleicher Titelzahl recht
        var rel = Rel("Morgenlicht", "Nachtzug");
        rel = rel with { Tracks = [rel.Tracks[0] with { Length = TimeSpan.FromSeconds(200) }, rel.Tracks[1] with { Length = TimeSpan.FromSeconds(300) }] };
        List<TrackInfo> Untitled(int a, int b) => [F(@"D:\A\01.wav") with { Duration = TimeSpan.FromSeconds(a) }, F(@"D:\A\02.wav") with { Duration = TimeSpan.FromSeconds(b) }];
        bool Sure(List<TrackInfo> f) => AutoTag.Sure(f, AlbumMatch.Match(f, rel));
        Assert.True(Sure(Untitled(202, 297)));
        Assert.False(Sure(Untitled(202, 240)));
        Assert.False(Sure(Untitled(0, 0)));
    }

    [Fact]
    public void Titled_files_with_mostly_other_lengths_are_not_sure()
    {
        var rel = Rel("Intro", "Lied", "Outro");
        rel = rel with { Tracks = rel.Tracks.Select(t => t with { Length = TimeSpan.FromSeconds(200) }).ToList() };
        List<TrackInfo> Files(params int[] sec) => sec.Select((s, i) => F($"{i}", title: rel.Tracks[i].Title, nr: (uint)i + 1) with { Duration = TimeSpan.FromSeconds(s) }).ToList();
        bool Sure(List<TrackInfo> f) => AutoTag.Sure(f, AlbumMatch.Match(f, rel));
        Assert.True(Sure(Files(200, 201, 260)));
        Assert.False(Sure(Files(200, 150, 260)));
    }

    [Fact]
    public void Best_prefers_the_exact_title_over_a_live_version()
    {
        OnlineTrack H(string id, string title, string artist = "Band") => new(id, title, artist, "it:9", "", "");
        Assert.Equal("studio", AutoTag.Best([H("live", "Lied (Live in Berlin)"), H("cover", "Lied", "Band Tribute"), H("studio", "Lied")], "Band", "Lied")?.Id);
        Assert.Equal("live", AutoTag.Best([H("live", "Lied (Live in Berlin)")], "Band", "Lied")?.Id);
        Assert.Null(AutoTag.Best([H("x", "Anders")], "Band", "Lied"));
    }
}

public sealed class LookupTests
{
    [Theory]
    [InlineData(@"C:\m\01 - Klangkarussell - Sonnentanz.mp3", "Klangkarussell", "Sonnentanz")]
    [InlineData(@"C:\m\DJSchulle - All In Tonight.mp3", "DJSchulle", "All In Tonight")]
    [InlineData(@"C:\m\07. Nachtzug.flac", "", "Nachtzug")]
    public void Guess_reads_artist_and_title_from_the_file_name(string path, string artist, string title)
    {
        Assert.Equal((artist, title), AutoTag.Guess(new TrackInfo(path)));
        Assert.Equal(("Tag", "Lied"), AutoTag.Guess(new TrackInfo(path) { Artist = "Tag", Title = "Lied" }));
    }

    [Fact]
    public void Same_ignores_case_punctuation_and_featured_artists()
    {
        Assert.Equal(0.95, Match.Same("Mike Posner", "Mike Posner feat. Seeb"));
        Assert.True(Match.Same("Greatest Hits", "Greatest Hits") > Match.Same("Greatest Hits", "Greatest Hits II"));
        Assert.Equal(1, Match.Same("Wer? Was!", "wer was"));
        Assert.True(Match.Same("Sonnentanz", "Ganz anders") < 0.5);
        Assert.Equal(0, Match.Same("", "x"));
    }

    [Fact]
    public void Complete_needs_tags_and_cover()
    {
        var full = new TrackInfo("a") { Title = "T", Artist = "A", Album = "B", Year = 2020, Track = 1, Covers = 1 };
        Assert.True(AutoTag.Complete(full));
        Assert.False(AutoTag.Complete(full with { Covers = 0 }));
    }

    [Fact]
    public void Fill_missing_keeps_existing_values()
    {
        var r = new Release("dz:1", "Single", "Band", "2019-05-01", "Dance", [], 1);
        var e = AutoTag.FillMissing(new TrackInfo("a") { Title = "Eigen", Artist = "" }, r, new ReleaseTrack(1, 1, "Fremd", "Band", TimeSpan.Zero, "dz:2"));
        Assert.Null(e.Title);
        Assert.Equal("Band", e.Artist);
        Assert.Equal(2019u, e.Year);
        Assert.Equal("Dance", e.Genre);
    }

    [Fact]
    public void Deezer_album_parses_positions_and_discs()
    {
        using var album = System.Text.Json.JsonDocument.Parse("""
            {"id":302127,"title":"Discovery","release_date":"2001-03-07","cover_xl":"https://x/images/cover/ab/1000x1000-000000-80-0-0.jpg",
             "artist":{"name":"Daft Punk"},"genres":{"data":[{"name":"Electro"}]}}
            """);
        using var tracks = System.Text.Json.JsonDocument.Parse("""
            {"data":[{"id":3135553,"title":"One More Time","duration":320,"track_position":1,"disk_number":1,"artist":{"name":"Daft Punk"}},
                     {"id":3135554,"title":"Aerodynamic","duration":212,"track_position":2,"disk_number":1,"artist":{"name":"Daft Punk"}}]}
            """);
        var r = Deezer.ParseAlbum(album.RootElement, tracks.RootElement);
        Assert.Equal("dz:302127", r.Id);
        Assert.Equal(2001u, r.Year);
        Assert.Equal("Electro", r.Genre);
        Assert.Equal(2, r.Tracks[1].Number);
        Assert.Equal(("One More Time", 2u), (AlbumMatch.Edit(r, r.Tracks[0]).Title, AlbumMatch.Edit(r, r.Tracks[0]).TrackCount));
        Assert.Equal("https://x/images/cover/ab/1200x1200-000000-80-0-0.jpg", Deezer.CoverUrl(r.Cover, 1200));
    }

    [Fact]
    public void Deezer_album_hits_get_a_similarity_score()
    {
        using var doc = System.Text.Json.JsonDocument.Parse("""
            {"data":[{"id":1,"title":"Discovery","nb_tracks":14,"artist":{"name":"Daft Punk"}},{"id":2,"title":"Homework","nb_tracks":16,"artist":{"name":"Daft Punk"}}]}
            """);
        var hits = Deezer.ParseAlbumHits(doc.RootElement, "Daft Punk", "Discovery");
        Assert.Equal(100, hits[0].Score);
        Assert.True(hits[1].Score < AutoTag.MinScore);
        Assert.Equal("dz:1", AutoTag.Pick(hits, "Discovery", 14)?.Id);
    }

    /// <summary>Echte Abfrage bei iTunes und Deezer; nur mit GIMBO_NET_TESTS=1 (nicht in der CI).</summary>
    [SkippableFact]
    public async Task Live_lookup_finds_a_well_known_single()
    {
        Skip.IfNot(Environment.GetEnvironmentVariable("GIMBO_NET_TESTS") == "1");
        using var http = Lookup.CreateClient("test");
        var hit = await AutoTag.FindTrackAsync(http, new TrackInfo(@"C:\m\Daft Punk - One More Time.mp3"), CancellationToken.None);
        Assert.NotNull(hit);
        Assert.True(Match.Same("One More Time", hit.Value.Track.Title) >= 0.95);
        var dz = await new Deezer(http).SearchTracksAsync("Daft Punk", "One More Time");
        Assert.NotEmpty(dz);
        var album = await new Deezer(http).GetAlbumAsync(dz[0].AlbumId);
        Assert.Contains(album.Tracks, t => t.Id == dz[0].Id && t.Number > 0);
        Assert.NotNull(await Lookup.DownloadAsync(http, album.Cover, 500));
        // Deezers Feldsuche (artist:"…") findet zeitweise nichts: die freie Suche muss einspringen
        var albums = await new Deezer(http).SearchAlbumsAsync("Klangkarussell", "Netzwerk");
        Assert.True(albums.Count > 0 && albums[0].Score >= 90, string.Join(", ", albums.Select(h => $"{h.Title} {h.Score}")));
        Assert.NotEmpty(await new Deezer(http).SearchTracksAsync("Klangkarussell", "Sonnentanz"));
        // iTunes: Album samt Titeln, Nummern und Cover
        var it = await new ITunes(http).SearchAlbumsAsync("Daft Punk", "Discovery");
        Assert.True(it.Count > 0 && it[0].Score >= 90, string.Join(", ", it.Select(h => $"{h.Title} {h.Score}")));
        var itAlbum = await Lookup.GetReleaseAsync(http, it[0].Id);
        Assert.Equal("iTunes", itAlbum.Source);
        Assert.Contains(itAlbum.Tracks, t => t.Number == 1 && Match.Same("One More Time", t.Title) >= 0.95);
        Assert.NotNull(await Lookup.DownloadAsync(http, itAlbum.Cover, 1200));
        // „Cover holen“: Album und Einzeltitel, als Standard-JPEG in der gewünschten Größe
        var front = await Lookup.FindCoverAsync(http, new TrackInfo(@"C:\m\x.mp3") { Album = "Discovery", AlbumArtist = "Daft Punk" }, 600);
        Assert.True(front is not null && CoverImage.IsBaselineJpeg(front));
        Assert.NotNull(await Lookup.FindCoverAsync(http, new TrackInfo(@"C:\m\Klangkarussell - Sonnentanz.mp3"), 600));
    }

    [Fact]
    public void ITunes_album_lookup_is_parsed()
    {
        using var doc = System.Text.Json.JsonDocument.Parse("""
            {"results":[{"wrapperType":"collection","collectionId":5,"collectionName":"Netzwerk - Single","artistName":"Klangkarussell","releaseDate":"2014-05-02T07:00:00Z","primaryGenreName":"Dance","artworkUrl100":"https://x/a/100x100bb.jpg"},
                        {"wrapperType":"track","trackId":9,"trackName":"B","artistName":"K","trackNumber":2,"discNumber":1,"trackTimeMillis":1000},
                        {"wrapperType":"track","trackId":8,"trackName":"A","artistName":"K","trackNumber":1,"discNumber":1,"trackTimeMillis":2000}]}
            """);
        var r = ITunes.ParseAlbum(doc.RootElement);
        Assert.Equal(("it:5", "Netzwerk", 2014u, "Dance", "https://x/a/1000x1000bb.jpg"), (r.Id, r.Title, r.Year, r.Genre, r.Cover));
        Assert.Equal(["it:8", "it:9"], r.Tracks.Select(t => t.Id));
        Assert.Equal("iTunes", r.Source);
        Assert.Equal("https://x/a/1200x1200bb.jpg", Deezer.CoverUrl(r.Cover, 1200));
    }

    [Fact]
    public void Sure_checks_file_names_without_title_tags_and_lengths_for_plain_numbers()
    {
        var rel = new Release("it:1", "A", "B", "2020", "", [new(1, 1, "Apfel", "B", TimeSpan.Zero, "t1"), new(1, 2, "Zebra", "B", TimeSpan.Zero, "t2")], 1);
        TrackInfo F(string name) => new(@"C:\m\" + name) { Album = "A" };
        var named = new[] { F("Band - Zebra.mp3"), F("Band - Apfel.mp3") };
        Assert.True(AutoTag.Sure(named, AlbumMatch.Match(named, rel)));
        var timed = rel with { Tracks = rel.Tracks.Select(t => t with { Length = TimeSpan.FromSeconds(180) }).ToList() };
        var numbered = new[] { F("Track01.mp3"), F("Track02.mp3") }.Select(f => f with { Duration = TimeSpan.FromSeconds(181) }).ToArray();
        Assert.True(AutoTag.Sure(numbered, AlbumMatch.Match(numbered, timed)));
        var wrong = new[] { F("Band - Kirsche.mp3"), F("Band - Birne.mp3") };
        Assert.False(AutoTag.Sure(wrong, AlbumMatch.Match(wrong, rel)));
    }

    /// <summary>Antwortet nach Adresse statt aus dem Netz.</summary>
    internal sealed class FakeWeb(Func<string, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) => Task.FromResult(answer(r.RequestUri!.ToString()));
        public static HttpResponseMessage Json(string s) => new(System.Net.HttpStatusCode.OK) { Content = new StringContent(s) };
    }

    [Theory]
    [InlineData("""{"data":null}""")]
    [InlineData("""{"data":{}}""")]
    [InlineData("{}")]
    public async Task Odd_deezer_answers_mean_no_hits(string json)
    {
        using var http = new HttpClient(new FakeWeb(_ => FakeWeb.Json(json)));
        Assert.Empty(await new Deezer(http).SearchTracksAsync("Band", "Lied"));
        Assert.Empty((await new Deezer(http).GetAlbumAsync("dz:1")).Tracks);
    }

    [Fact]
    public async Task Deezer_error_answers_are_retried_or_reported_as_request_error()
    {
        var asked = 0;
        using var busy = new HttpClient(new FakeWeb(_ => FakeWeb.Json(asked++ == 0 ? "{\"error\":{\"code\":4,\"message\":\"Quota\"}}" : "{\"data\":[]}")));
        Assert.Empty(await new Deezer(busy).SearchTracksAsync("Band", "Lied"));
        Assert.True(asked > 1);
        using var gone = new HttpClient(new FakeWeb(_ => FakeWeb.Json("{\"error\":{\"code\":800,\"message\":\"no data\"}}")));
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => new Deezer(gone).GetAlbumAsync("dz:1"));
        Assert.Contains("no data", ex.Message);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("[null]")]
    public async Task Odd_roots_never_throw_anything_unexpected(string json)
    {
        using var http = new HttpClient(new FakeWeb(_ => FakeWeb.Json(json)));
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => new Deezer(http).SearchTracksAsync("Band", "Lied"));
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        Assert.Empty(ITunes.ParseTracks(doc.RootElement));
        Assert.Null(await Lyrics.GetAsync(http, new TrackInfo(@"C:\m\Band - Lied.mp3"), default));
    }

    [Fact]
    public async Task Cover_falls_back_to_itunes_when_the_deezer_image_is_gone_and_needs_an_artist()
    {
        var asked = 0;
        using var http = new HttpClient(new FakeWeb(url =>
        {
            asked++;
            if (url.StartsWith(Deezer.Api)) return FakeWeb.Json("""{"data":[{"id":1,"title":"Platte","cover_xl":"https://bild/dz.jpg","artist":{"name":"Band"}}]}""");
            if (url.StartsWith(ITunes.Api)) return FakeWeb.Json("""{"results":[{"wrapperType":"collection","collectionId":2,"collectionName":"Platte","artistName":"Band","artworkUrl100":"https://bild/it.png"}]}""");
            return url.EndsWith("it.png") ? new(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(ConvertTests.Png) } : new(System.Net.HttpStatusCode.NotFound);
        }));
        Assert.NotNull(await Lookup.FindCoverAsync(http, new TrackInfo(@"C:\m\x.mp3") { Album = "Platte", Artist = "Band" }, 600));
        asked = 0;
        Assert.Null(await Lookup.FindCoverAsync(http, new TrackInfo(@"C:\m\x.mp3") { Album = "Platte" }, 600));
        Assert.Equal(0, asked);
    }

    [Fact]
    public void Longer_contained_title_wins()
    {
        var rel = new Release("it:1", "A", "B", "2020", "", [new(1, 1, "Love", "B", TimeSpan.Zero, "t1"), new(1, 2, "Love Song", "B", TimeSpan.Zero, "t2")], 1);
        var f = new TrackInfo(@"C:\m\03 - Love Song.mp3") { Album = "A" };
        var g = new TrackInfo(@"C:\m\x.mp3") { Album = "A", Title = "Love" };
        Assert.Equal("Love Song", AlbumMatch.Match([f, g], rel)[f].Title);
    }
}
