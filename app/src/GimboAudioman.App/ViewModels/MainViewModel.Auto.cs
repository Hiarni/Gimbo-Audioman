using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.App.Controls;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Online;
using GimboAudioman.Core.Util;
using Wpf.Ui.Controls;

namespace GimboAudioman.App.ViewModels;

/// <summary>Automatisch taggen (Regeln in <see cref="Core.Online.AutoTag"/>): erst iTunes, dann Deezer; nur eindeutige Treffer, vollständige Dateien bleiben unberührt.</summary>
public sealed partial class MainViewModel
{
    [ObservableProperty]
    private bool _autoRunning;

    private CancellationTokenSource? _autoCts;

    /// <summary>Bibliothek: die markierten Titel, ohne Markierung alle.</summary>
    [RelayCommand]
    private Task AutoTag() => AutoTagAsync(Selected.Count > 0 ? Selected : Tracks.ToList());

    /// <summary>Startseite: alle, sie zeigt keine Auswahl.</summary>
    [RelayCommand]
    private Task AutoTagAll() => AutoTagAsync(Tracks.ToList());

    /// <summary>Umbenennen und Konvertieren: die markierten Dateien der Seite; danach plant die Seite mit den neuen Tags neu.</summary>
    [RelayCommand]
    private Task AutoTagSource(FileSource source) => AutoTagAsync(source.Rows.Where(r => r.IsChecked).ToList());

    private sealed class Tally
    {
        public int Albums, Singles, Filled, Covers, NotFound;
        public List<string> Missing { get; } = [];
        /// <summary>Gefundenes, noch nicht geschrieben: erst nach dem Prüffenster.</summary>
        public List<Proposal> Found { get; } = [];
    }

    public async Task AutoTagAsync(IEnumerable<TrackRow> rows)
    {
        if (App.Demo is not null || Waiting()) return;
        var list = rows.Where(r => r.Error is null).ToList();
        if (list.Count == 0)
        {
            Show(L.T("Nichts markiert.", "Nothing marked."), UiTone.Warn);
            return;
        }
        var rowOf = list.GroupBy(r => r.Info.Path, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var todo = list.Select(r => r.Info).Where(f => !Core.Online.AutoTag.Complete(f)).ToList();
        if (todo.Count == 0)
        {
            Show(L.T($"Alle {list.Count} Titel sind schon vollständig getaggt, mit Cover.", $"All {list.Count} tracks are already fully tagged, with covers."), UiTone.Ok);
            return;
        }
        // Alben als Ganzes (auch ihre schon vollständigen Titel, damit die Titelzahl stimmt), Titel ohne Album einzeln.
        var open = todo.ToHashSet(ReferenceEqualityComparer.Instance);
        var albums = Core.Online.AutoTag.Albums(list.Select(r => r.Info)).Where(a => a.Any(open.Contains)).ToList();
        var singles = todo.Where(f => f.Album.Length == 0).ToList();
        var steps = albums.Count + singles.Count;

        _autoCts = new CancellationTokenSource();
        var ct = _autoCts.Token;
        Online = AutoRunning = true;
        var n = new Tally();
        var step = 0;
        var stopped = "";
        var lastError = "";
        var job = StartJob(L.T($"Taggt {list.Count} Titel automatisch", $"Tagging {list.Count} tracks automatically"), SymbolRegular.Wand24, _autoCts.Cancel);
        void Progress(string what)
        {
            job.SetExtra(L.T("Gefunden", "Found"), $"{n.Albums + n.Filled}" + (n.NotFound > 0 ? L.T($" · {n.NotFound} offen", $" · {n.NotFound} open") : ""));
            job.Update((double)step / steps, L.T($"{step + 1} von {steps}", $"{step + 1} of {steps}"), what);
            step++;
        }
        try
        {
            // ein Album nicht erreichbar oder zu langsam: als offen zählen und weiter
            async Task Each(string name, Func<Task> work)
            {
                Progress(name);
                try { await work(); }
                catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException || ex is TaskCanceledException && !ct.IsCancellationRequested)
                {
                    n.NotFound++;
                    n.Missing.Add(name);
                    lastError = ex.Message;
                }
            }
            foreach (var album in albums) await Each(album[0].Album, () => AutoAlbumAsync(album, rowOf, n, ct));
            foreach (var f in singles) await Each(Path.GetFileNameWithoutExtension(f.Path), () => AutoSingleAsync(f, rowOf, n, ct));
        }
        catch (OperationCanceledException)
        {
            stopped = L.T("Suche abgebrochen; was bis dahin gefunden wurde, steht hier. ", "Search cancelled; what was found until then is listed here. ");
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException)
        {
            stopped = L.T("Online-Suche unterbrochen (", "Online lookup interrupted (") + ex.Message + "). ";
        }
        finally
        {
            Online = AutoRunning = false;
            job.End();
        }
        if (lastError.Length > 0) stopped += L.T($"Manche Abfragen nicht erreichbar ({lastError}). ", $"Some lookups not reachable ({lastError}). ");
        if (n.Found.Count == 0)
        {
            Finished(L.T("Automatisches Taggen fertig", "Automatic tagging done"), stopped + Report(n), n.NotFound > 0 || stopped.Length > 0 ? UiTone.Warn : UiTone.Ok, OpenButton("Library"));
            return;
        }
        Notify(new Hint(UiTone.Info, L.T("Tags gefunden, bitte prüfen", "Tags found, please review"), stopped + Report(n), OpenButton("Library", L.T("Ansehen", "View"))), run: true);
        await ReviewAndWriteAsync(L.T("Automatisch gefunden", "Found automatically"), stopped + Report(n), n.Found, L.T("Übernehmen", "Apply"),
            n.NotFound > 0 ? L.T($"Nicht eindeutig gefunden, bleiben unverändert (von Hand mit „Online suchen“): {string.Join(", ", n.Missing.Take(5))}{(n.NotFound > 5 ? " …" : "")}",
                                 $"Not found clearly, stay unchanged (by hand with “Search online”): {string.Join(", ", n.Missing.Take(5))}{(n.NotFound > 5 ? " …" : "")}") : null, wait: true);
    }

    private static string Src(Release r) => r.Source;

    private async Task AutoAlbumAsync(List<TrackInfo> album, Dictionary<string, TrackRow> rowOf, Tally n, CancellationToken ct)
    {
        if (await Core.Online.AutoTag.FindAlbumAsync(Web, album, ct) is { } found)
        {
            var cover = Settings.AutoCover ? await TryCoverAsync(found.Release, ct) : null;
            foreach (var f in album)
                n.Found.Add(new Proposal(rowOf[f.Path], AlbumMatch.Edit(found.Release, found.Match[f]), cover,
                    Source: $"{Src(found.Release)} · „{found.Release.Title}“ · {L.T("Titel", "track")} {found.Match[f].Number}"));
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
            n.Found.Add(new Proposal(rowOf[f.Path], edit, cover, Source: $"{Src(hit.Release)} · {L.T("nur leere Felder", "empty fields only")}"));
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
        n.Found.Add(new Proposal(rowOf[f.Path], AlbumMatch.Edit(hit.Release, hit.Track), cover, Source: $"{Src(hit.Release)} · „{hit.Release.Title}“"));
        n.Singles++;
        if (cover is not null) n.Covers++;
    }

    private async Task<byte[]?> TryCoverAsync(Release r, CancellationToken ct)
    {
        try { return await Lookup.CoverAsync(Web, r, Settings.CoverSize, ct); }
        // auch die Zeitüberschreitung (TaskCanceledException ohne Abbruch): ohne Cover weiter, das Album bleibt gefunden
        catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException && !ct.IsCancellationRequested) { return null; }
    }

    private static string Report(Tally n)
    {
        var parts = new List<string>();
        if (n.Albums > 0) parts.Add(L.T($"{n.Albums} Alben gefunden", $"{n.Albums} albums found"));
        if (n.Singles > 0) parts.Add(L.T($"{n.Singles} einzelne Titel gefunden", $"{n.Singles} single tracks found"));
        if (n.Filled > 0) parts.Add(L.T($"{n.Filled} Titel ergänzt (Album bleibt)", $"{n.Filled} tracks completed (album kept)"));
        if (n.Covers > 0) parts.Add(L.T($"{n.Covers} Cover", $"{n.Covers} covers"));
        if (n.NotFound > 0) parts.Add(L.T($"{n.NotFound} nicht eindeutig", $"{n.NotFound} not clear"));
        return (parts.Count == 0 ? L.T("Nichts gefunden", "Nothing found") : string.Join(" · ", parts)) + ".";
    }
}
