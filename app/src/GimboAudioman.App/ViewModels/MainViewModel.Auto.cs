using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Online;
using GimboAudioman.Core.Util;
using Wpf.Ui.Controls;

namespace GimboAudioman.App.ViewModels;

/// <summary>
/// Automatisch taggen: je Album bei MusicBrainz suchen und nur eindeutige Treffer übernehmen (Regeln in <see cref="Core.Online.AutoTag"/>),
/// auf Wunsch mit Cover; Alben mit MusicBrainz-Kennung, aber ohne Cover bekommen nur das Cover.
/// </summary>
public sealed partial class MainViewModel
{
    [ObservableProperty]
    private string _autoText = "";

    private CancellationTokenSource? _autoCts;

    /// <summary>Knopf „Automatisch“: für die Auswahl, ohne Auswahl für die ganze Bibliothek.</summary>
    [RelayCommand]
    private Task AutoTag() => AutoTagAsync(Selected.Count > 0 ? Selected : Tracks.ToList());

    [RelayCommand]
    private void CancelAutoTag() => _autoCts?.Cancel();

    public async Task AutoTagAsync(IEnumerable<TrackRow> rows)
    {
        if (Online || App.Demo is not null) return;
        var list = rows.Where(r => r.Error is null).ToList();
        var rowOf = list.GroupBy(r => r.Info.Path, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var albums = Core.Online.AutoTag.Albums(list.Select(r => r.Info));
        var noAlbum = list.Count(r => r.Info.Album.Length == 0);
        if (albums.Count == 0)
        {
            Show(L.T("Kein Titel hat einen Album-Tag; ohne Album geht es nur von Hand („Album suchen“ mit dem Titel).", "No track has an album tag; without an album only by hand (“Find album” by title)."), InfoBarSeverity.Warning);
            return;
        }
        _autoCts = new CancellationTokenSource();
        var ct = _autoCts.Token;
        Online = true;
        int tagged = 0, covers = 0, unsure = 0, failed = 0;
        var unsureNames = new List<string>();
        try
        {
            var mb = new MusicBrainz(Web);
            for (var i = 0; i < albums.Count; i++)
            {
                var album = albums[i];
                AutoText = L.T($"Album {i + 1} von {albums.Count}: {album[0].Album}", $"Album {i + 1} of {albums.Count}: {album[0].Album}");
                if (Core.Online.AutoTag.Tagged(album))
                {
                    if (!Settings.AutoCover || album.Any(f => f.Covers > 0)) continue;
                    if (await CoverArt.FrontAsync(Web, album[0].ReleaseId, null, Settings.CoverSize, ct) is not { } img) continue;
                    failed += await WriteAlbumAsync(album, rowOf, f => TagIo.SetCover(f.Path, img));
                    covers++;
                    continue;
                }
                var artist = album[0].AlbumArtist.Length > 0 ? album[0].AlbumArtist : album[0].Artist;
                var hit = Core.Online.AutoTag.Pick(await mb.SearchReleasesAsync(artist, album[0].Album, album.Count, ct), album[0].Album, album.Count);
                var release = hit is null ? null : await mb.GetReleaseAsync(hit.Id, ct);
                var match = release is null ? null : AlbumMatch.Match(album, release);
                if (release is null || match is null || !Core.Online.AutoTag.Sure(album, match))
                {
                    unsure++;
                    unsureNames.Add(album[0].Album);
                    continue;
                }
                byte[]? cover = null;
                if (Settings.AutoCover)
                {
                    try { cover = await CoverArt.FrontAsync(Web, release.Id, release.ReleaseGroupId, Settings.CoverSize, ct); }
                    catch (HttpRequestException) { }
                }
                failed += await WriteAlbumAsync(album, rowOf, f =>
                {
                    TagIo.Write(f.Path, AlbumMatch.Edit(release, match[f]));
                    if (cover is not null) TagIo.SetCover(f.Path, cover);
                });
                tagged++;
                if (cover is not null) covers++;
            }
            Show(L.T($"Automatisch: {tagged} Alben getaggt, {covers} Cover", $"Automatic: {tagged} albums tagged, {covers} covers")
                 + (unsure > 0 ? L.T($", {unsure} nicht eindeutig (von Hand: {string.Join(", ", unsureNames.Take(3))}{(unsure > 3 ? " …" : "")})", $", {unsure} not certain (by hand: {string.Join(", ", unsureNames.Take(3))}{(unsure > 3 ? " …" : "")})") : "")
                 + (noAlbum > 0 ? L.T($", {noAlbum} Titel ohne Album-Tag", $", {noAlbum} tracks without an album tag") : "")
                 + (failed > 0 ? L.T($", {failed} Dateien nicht schreibbar", $", {failed} files not writable") : "") + ".",
                failed > 0 ? InfoBarSeverity.Warning : InfoBarSeverity.Success);
        }
        catch (OperationCanceledException)
        {
            Show(L.T($"Automatisch abgebrochen: {tagged} Alben getaggt.", $"Automatic run cancelled: {tagged} albums tagged."), InfoBarSeverity.Warning);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException)
        {
            Show(L.T("MusicBrainz nicht erreichbar: ", "MusicBrainz not reachable: ") + ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            Online = false;
            AutoText = "";
            SetSelection(Selected);
            OnPropertyChanged(nameof(Summary));
        }
    }

    /// <summary>Schreibt in alle Dateien eines Albums und liest die Zeilen neu; gibt die Zahl der Fehler zurück.</summary>
    private async Task<int> WriteAlbumAsync(List<TrackInfo> album, Dictionary<string, TrackRow> rowOf, Action<TrackInfo> write)
    {
        var failed = await Task.Run(() => album.Count(f =>
        {
            try
            {
                write(f);
                return false;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or TagLib.CorruptFileException or TagLib.UnsupportedFormatException or NotSupportedException)
            {
                return true;
            }
        }));
        foreach (var f in album)
            if (rowOf.TryGetValue(f.Path, out var r)) Refresh(r);
        return failed;
    }
}
