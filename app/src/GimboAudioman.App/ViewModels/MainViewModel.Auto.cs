using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Online;
using GimboAudioman.Core.Util;
using Wpf.Ui.Controls;

namespace GimboAudioman.App.ViewModels;

/// <summary>
/// Automatisch taggen (Regeln in <see cref="Core.Online.AutoTag"/>): Alben als Ganzes, Titel ohne Album einzeln,
/// erst MusicBrainz, dann Deezer. Nur eindeutige Treffer werden geschrieben; vollständige Dateien bleiben unberührt.
/// </summary>
public sealed partial class MainViewModel
{
    [ObservableProperty]
    private bool _autoRunning;

    private CancellationTokenSource? _autoCts;

    /// <summary>Bibliothek: die markierten Titel, ohne Markierung alle.</summary>
    [RelayCommand]
    private Task AutoTag() => AutoTagAsync(Selected.Count > 0 ? Selected : Tracks.ToList());

    /// <summary>Umbenennen und Konvertieren: die markierten Dateien der Seite; danach plant die Seite mit den neuen Tags neu.</summary>
    [RelayCommand]
    private Task AutoTagSource(FileSource source) => AutoTagAsync(source.Rows.Where(r => r.IsChecked).ToList());

    [RelayCommand]
    private void CancelAutoTag() => _autoCts?.Cancel();

    private sealed class Tally
    {
        public int Albums, Singles, Filled, Covers, NotFound, Failed;
        public List<string> Missing { get; } = [];
    }

    public async Task AutoTagAsync(IEnumerable<TrackRow> rows)
    {
        if (Online || App.Demo is not null) return;
        var list = rows.Where(r => r.Error is null).ToList();
        if (list.Count == 0)
        {
            Show(L.T("Nichts markiert.", "Nothing marked."), InfoBarSeverity.Warning);
            return;
        }
        var rowOf = list.GroupBy(r => r.Info.Path, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var todo = list.Select(r => r.Info).Where(f => !Core.Online.AutoTag.Complete(f)).ToList();
        if (todo.Count == 0)
        {
            Show(L.T("Alles schon vollständig getaggt, mit Cover.", "Everything is already fully tagged, with covers."), InfoBarSeverity.Success);
            return;
        }
        // Alben als Ganzes (auch ihre schon vollständigen Titel, damit die Titelzahl stimmt), Titel ohne Album einzeln.
        var albums = Core.Online.AutoTag.Albums(list.Select(r => r.Info)).Where(a => a.Any(f => todo.Contains(f))).ToList();
        var singles = todo.Where(f => f.Album.Length == 0).ToList();
        var steps = albums.Count + singles.Count;

        _autoCts = new CancellationTokenSource();
        var ct = _autoCts.Token;
        Online = AutoRunning = true;
        var n = new Tally();
        var step = 0;
        void Progress(string what) => Show(L.T($"Automatisch ({++step} von {steps}): ", $"Automatic ({step} of {steps}): ") + what, InfoBarSeverity.Informational, sticky: true);
        try
        {
            foreach (var album in albums)
            {
                Progress(album[0].Album);
                await AutoAlbumAsync(album, rowOf, n, ct);
            }
            foreach (var f in singles)
            {
                Progress(Path.GetFileNameWithoutExtension(f.Path));
                await AutoSingleAsync(f, rowOf, n, ct);
            }
            Show(Report(n), n.Failed > 0 || n.NotFound > 0 ? InfoBarSeverity.Warning : InfoBarSeverity.Success);
        }
        catch (OperationCanceledException)
        {
            Show(L.T("Abgebrochen. ", "Cancelled. ") + Report(n), InfoBarSeverity.Warning);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException)
        {
            Show(L.T("Online-Suche nicht erreichbar: ", "Online lookup not reachable: ") + ex.Message + " " + Report(n), InfoBarSeverity.Error);
        }
        finally
        {
            Online = AutoRunning = false;
            SetSelection(Selected);
            OnPropertyChanged(nameof(Summary));
            RefreshRename();
            RefreshConvert();
        }
    }

    private async Task AutoAlbumAsync(List<TrackInfo> album, Dictionary<string, TrackRow> rowOf, Tally n, CancellationToken ct)
    {
        if (Core.Online.AutoTag.Tagged(album))
        {
            // Album schon aus MusicBrainz: höchstens das Cover fehlt
            if (!Settings.AutoCover || album.All(f => f.Covers > 0)) return;
            if (await CoverArt.FrontAsync(Web, album[0].ReleaseId, null, Settings.CoverSize, ct) is not { } img) return;
            n.Failed += await WriteAllAsync(album.Where(f => f.Covers == 0).ToList(), rowOf, f => TagIo.SetCover(f.Path, img));
            n.Covers++;
            return;
        }
        if (await Core.Online.AutoTag.FindAlbumAsync(Web, album, ct) is { } found)
        {
            var cover = Settings.AutoCover ? await TryCoverAsync(found.Release, ct) : null;
            n.Failed += await WriteAllAsync(album, rowOf, f =>
            {
                TagIo.Write(f.Path, AlbumMatch.Edit(found.Release, found.Match[f]));
                if (cover is not null) TagIo.SetCover(f.Path, cover);
            });
            n.Albums++;
            if (cover is not null) n.Covers++;
            return;
        }
        // Album selbst nicht eindeutig (z. B. ein eigener Sampler): je Titel nur Leeres füllen, Album und Nummern bleiben.
        var any = false;
        foreach (var f in album.Where(f => !Core.Online.AutoTag.Complete(f)))
        {
            if (await Core.Online.AutoTag.FindTrackAsync(Web, f, ct) is not { } hit) continue;
            var edit = Core.Online.AutoTag.FillMissing(f, hit.Release, hit.Track);
            var cover = Settings.AutoCover && f.Covers == 0 ? await TryCoverAsync(hit.Release, ct) : null;
            if (edit.IsEmpty && cover is null) continue;
            n.Failed += await WriteAllAsync([f], rowOf, x =>
            {
                if (!edit.IsEmpty) TagIo.Write(x.Path, edit);
                if (cover is not null) TagIo.SetCover(x.Path, cover);
            });
            n.Filled++;
            if (cover is not null) n.Covers++;
            any = true;
        }
        if (!any)
        {
            n.NotFound++;
            n.Missing.Add(album[0].Album);
        }
    }

    private async Task AutoSingleAsync(TrackInfo f, Dictionary<string, TrackRow> rowOf, Tally n, CancellationToken ct)
    {
        if (await Core.Online.AutoTag.FindTrackAsync(Web, f, ct) is not { } hit)
        {
            n.NotFound++;
            n.Missing.Add(Path.GetFileNameWithoutExtension(f.Path));
            return;
        }
        var cover = Settings.AutoCover && f.Covers == 0 ? await TryCoverAsync(hit.Release, ct) : null;
        n.Failed += await WriteAllAsync([f], rowOf, x =>
        {
            TagIo.Write(x.Path, AlbumMatch.Edit(hit.Release, hit.Track));
            if (cover is not null) TagIo.SetCover(x.Path, cover);
        });
        n.Singles++;
        if (cover is not null) n.Covers++;
    }

    private async Task<byte[]?> TryCoverAsync(Release r, CancellationToken ct)
    {
        try { return await Lookup.CoverAsync(Web, r, Settings.CoverSize, ct); }
        catch (HttpRequestException) { return null; }
    }

    private static string Report(Tally n)
    {
        var parts = new List<string>();
        if (n.Albums > 0) parts.Add(L.T($"{n.Albums} Alben getaggt", $"{n.Albums} albums tagged"));
        if (n.Singles > 0) parts.Add(L.T($"{n.Singles} einzelne Titel getaggt", $"{n.Singles} single tracks tagged"));
        if (n.Filled > 0) parts.Add(L.T($"{n.Filled} Titel ergänzt (Album blieb)", $"{n.Filled} tracks completed (album kept)"));
        if (n.Covers > 0) parts.Add(L.T($"{n.Covers} Cover", $"{n.Covers} covers"));
        if (n.NotFound > 0) parts.Add(L.T($"{n.NotFound} nicht eindeutig gefunden (von Hand: {string.Join(", ", n.Missing.Take(3))}{(n.NotFound > 3 ? " …" : "")})",
            $"{n.NotFound} not found clearly (by hand: {string.Join(", ", n.Missing.Take(3))}{(n.NotFound > 3 ? " …" : "")})"));
        if (n.Failed > 0) parts.Add(L.T($"{n.Failed} Dateien nicht schreibbar", $"{n.Failed} files not writable"));
        return (parts.Count == 0 ? L.T("Nichts geändert", "Nothing changed") : string.Join(", ", parts)) + ".";
    }

    /// <summary>Schreibt in die Dateien und liest die Zeilen neu; gibt die Zahl der Fehler zurück.</summary>
    private async Task<int> WriteAllAsync(List<TrackInfo> files, Dictionary<string, TrackRow> rowOf, Action<TrackInfo> write)
    {
        var failed = await Task.Run(() => files.Count(f =>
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
        foreach (var f in files)
            if (rowOf.TryGetValue(f.Path, out var r)) Refresh(r);
        return failed;
    }
}
