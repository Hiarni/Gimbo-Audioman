using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Online;

namespace GimboAudioman.Core.Tests;

public sealed class AutoTagTests
{
    private static TrackInfo F(string path, string album = "Album Eins", string title = "", uint nr = 0, string rel = "") =>
        new(path) { Album = album, Title = title, Track = nr, ReleaseId = rel };

    private static Release Rel(params string[] titles) =>
        new("r1", "Album Eins", "Band A", "a1", "2021", "g1", "", titles.Select((t, i) => new ReleaseTrack(1, i + 1, t, "Band A", TimeSpan.Zero, "rec" + i)).ToList(), 1);

    [Fact]
    public void AlbumsGroupByFolderAndAlbumAndSkipUntagged()
    {
        var albums = AutoTag.Albums([F(@"D:\A\1.flac"), F(@"D:\A\2.flac", "album eins"), F(@"D:\B\1.flac"), F(@"D:\C\x.wav", "")]);
        Assert.Equal(2, albums.Count);
        Assert.Equal(2, albums.Single(a => a[0].Path.StartsWith(@"D:\A")).Count);
    }

    [Fact]
    public void TaggedOnlyWhenAllShareTheReleaseId()
    {
        Assert.True(AutoTag.Tagged([F("a", rel: "x"), F("b", rel: "x")]));
        Assert.False(AutoTag.Tagged([F("a", rel: "x"), F("b")]));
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
        var untitled = new List<TrackInfo> { F(@"D:\A\01.wav"), F(@"D:\A\02.wav") };
        Assert.True(AutoTag.Sure(untitled, AlbumMatch.Match(untitled, Rel("Morgenlicht", "Nachtzug"))));
    }
}
