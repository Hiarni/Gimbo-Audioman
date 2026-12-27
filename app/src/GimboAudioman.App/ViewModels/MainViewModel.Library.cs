using System.ComponentModel;
using System.Text;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Util;
using GimboAudioman.App.Controls;

namespace GimboAudioman.App.ViewModels;

/// <summary>Bibliothek: Filter, Sortierung, Doppelte, zuletzt geöffnete Ordner, Wiedergabeliste, Reinhören.</summary>
public sealed partial class MainViewModel
{
    /// <summary>Aktiver Filter: All, Untagged, NoCover, Lossy, Duplicates.</summary>
    [ObservableProperty]
    private string _libFilter = "All";

    [ObservableProperty] private int _untaggedCount;
    [ObservableProperty] private int _noCoverCount;
    [ObservableProperty] private int _lossyCount;
    [ObservableProperty] private int _duplicateCount;

    private bool FilterOk(TrackRow r) => LibFilter switch
    {
        "Untagged" => r.Untagged || r.Artist.Length == 0 || r.Album.Length == 0,
        "NoCover" => !r.HasCover && r.Error is null,
        "Lossy" => !r.Info.Lossless && r.Error is null,
        "Duplicates" => r.DupGroup > 0,
        _ => true,
    };

    partial void OnLibFilterChanged(string value)
    {
        using (TracksView.DeferRefresh())
        {
            if (value == "Duplicates")
            {
                MarkDuplicates();
                TracksView.SortDescriptions.Clear();
                TracksView.SortDescriptions.Add(new SortDescription(nameof(TrackRow.DupGroup), ListSortDirection.Ascending));
            }
            else if (TracksView.SortDescriptions.FirstOrDefault().PropertyName == nameof(TrackRow.DupGroup))
            {
                TracksView.SortDescriptions.Clear();
            }
        }
        // DeferRefresh filtert nur neu, wenn sich die Sortierung geändert hat
        TracksView.Refresh();
        OnPropertyChanged(nameof(SortColumn));
    }

    /// <summary>Gruppennummer je doppeltem Lied setzen (beste Qualität zuerst, siehe <see cref="Duplicates"/>).</summary>
    private void MarkDuplicates()
    {
        var byPath = Tracks.ToDictionary(t => t.Info.Path, StringComparer.OrdinalIgnoreCase);
        foreach (var t in Tracks) t.DupGroup = 0;
        var groups = Duplicates.Find(Tracks.Where(t => t.Error is null).Select(t => t.Info));
        for (var g = 0; g < groups.Count; g++)
            for (var i = 0; i < groups[g].Count; i++)
                if (byPath.TryGetValue(groups[g][i].Path, out var row)) row.DupGroup = (g + 1) * 1000 + i;
        DuplicateCount = groups.Sum(x => x.Count);
    }

    /// <summary>Zähler für die Filter neu rechnen (nach Laden, Speichern, Umbenennen).</summary>
    private void UpdateCounts()
    {
        UntaggedCount = Tracks.Count(r => r.Untagged || r.Artist.Length == 0 || r.Album.Length == 0);
        NoCoverCount = Tracks.Count(r => !r.HasCover && r.Error is null);
        LossyCount = Tracks.Count(r => !r.Info.Lossless && r.Error is null);
        if (LibFilter == "Duplicates") MarkDuplicates();
        else DuplicateCount = Duplicates.Find(Tracks.Where(t => t.Error is null).Select(t => t.Info)).Sum(x => x.Count);
        HomeChanged();
    }

    /// <summary>Sortierte Spalte und Richtung („Album“, „-Album“) oder "" für die Lade-Reihenfolge.</summary>
    public string SortColumn => TracksView.SortDescriptions.FirstOrDefault() is { PropertyName: { } p } d && p.StartsWith("Sort.")
        ? (d.Direction == ListSortDirection.Descending ? "-" : "") + p[5..] : "";

    /// <summary>Klick auf einen Spaltenkopf: aufsteigend, absteigend, wieder ungeordnet.</summary>
    public void SortBy(string column)
    {
        var now = SortColumn;
        using (TracksView.DeferRefresh())
        {
            TracksView.SortDescriptions.Clear();
            if (now == "-" + column) { }
            else TracksView.SortDescriptions.Add(new SortDescription("Sort." + column, now == column ? ListSortDirection.Descending : ListSortDirection.Ascending));
        }
        OnPropertyChanged(nameof(SortColumn));
    }

    public IReadOnlyList<RecentFolder> RecentFolders { get; private set; } = [];

    public bool HasRecent => RecentFolders.Count > 0;

    /// <summary>Nur erreichbare Ordner, im Hintergrund gesucht: ein ausgeschaltetes NAS antwortet erst nach vielen Sekunden.</summary>
    public async void RefreshRecent()
    {
        var all = Settings.RecentFolders;
        var there = await Task.Run(() => all.Where(p => App.Demo is not null || Directory.Exists(p)).Select(p => new RecentFolder(p)).ToList());
        if (!ReferenceEquals(all, Settings.RecentFolders)) return;
        RecentFolders = there;
        OnPropertyChanged(nameof(RecentFolders));
        OnPropertyChanged(nameof(HasRecent));
    }

    private void Remember(string folder)
    {
        Settings.RecentFolders = [folder, .. Settings.RecentFolders.Where(p => !string.Equals(p, folder, StringComparison.OrdinalIgnoreCase)).Take(5)];
        RefreshRecent();
    }

    [RelayCommand]
    private async Task OpenRecent(string? folder)
    {
        if (folder is not null && await Task.Run(() => Directory.Exists(folder))) await LoadAsync([folder], replace: true);
    }

    /// <summary>M3U für Stick und Autoradio: die markierten Titel, ohne Markierung alle sichtbaren, in der angezeigten Reihenfolge.</summary>
    [RelayCommand]
    private void ExportPlaylist()
    {
        if (App.Demo is not null) return;
        var shown = TracksView.Cast<TrackRow>().Where(r => r.Error is null).ToList();
        var rows = Selected.Count > 0 ? shown.Where(Selected.Contains).ToList() : shown;
        if (rows.Count == 0)
        {
            Show(L.T("Keine Titel für eine Wiedergabeliste.", "No tracks for a playlist."), UiTone.Warn);
            return;
        }
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = L.T("Wiedergabeliste speichern", "Save playlist"),
            Filter = L.T("Wiedergabeliste (UTF-8)", "Playlist (UTF-8)") + "|*.m3u8|" + L.T("Wiedergabeliste für ältere Geräte", "Playlist for older devices") + "|*.m3u",
            // Albumnamen wie „Live: Tokyo“ nimmt Windows nicht als Dateinamen
            FileName = Core.Rename.Renamer.Clean(rows[0].Album.Length > 0 && rows.All(r => r.Album == rows[0].Album) ? rows[0].Album : L.T("Wiedergabeliste", "Playlist")) + ".m3u8",
            InitialDirectory = Root.Length > 0 && Directory.Exists(Root) ? Root : Settings.LastFolder,
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            // .m3u lesen ältere Geräte in der alten Windows-Kodierung (Latin-1), sonst fänden sie Namen mit Umlauten nicht
            var latin = Path.GetExtension(dlg.FileName).Equals(".m3u", StringComparison.OrdinalIgnoreCase);
            File.WriteAllText(dlg.FileName, Playlist.M3u(rows.Select(r => r.Info), dlg.FileName), latin ? Encoding.Latin1 : new UTF8Encoding(false));
            // Latin-1 kennt nur westeuropäische Zeichen: aus „Dvořák“ würde „Dvo?ák“, das Gerät fände die Datei nicht
            var lost = latin ? rows.Count(r => r.Info.Path.Any(c => c > '\u00FF')) : 0;
            Show(L.T($"Wiedergabeliste mit {rows.Count} Titeln gespeichert: {dlg.FileName}", $"Playlist with {rows.Count} tracks saved: {dlg.FileName}")
                 + (lost > 0 ? L.T($". Achtung: {lost} Titel haben Zeichen, die .m3u nicht kann; ältere Geräte finden sie nicht. Dafür .m3u8 wählen.",
                                   $". Caution: {lost} tracks have characters .m3u cannot hold; older devices will not find them. Choose .m3u8 for these.") : ""),
                lost > 0 ? UiTone.Warn : UiTone.Ok);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Show(L.T("Wiedergabeliste nicht gespeichert: ", "Playlist not saved: ") + ex.Message, UiTone.Error);
        }
    }

    private MediaPlayer? _player;

    [ObservableProperty]
    private bool _playing;

    /// <summary>Den ersten markierten Titel abspielen oder anhalten (Windows-Wiedergabe; FLAC, MP3, AAC, WAV, je nach Windows auch Opus/OGG).</summary>
    [RelayCommand]
    private void TogglePlay()
    {
        if (Playing)
        {
            StopPlay();
            return;
        }
        if (Selected.FirstOrDefault() is not { } row || App.Demo is not null) return;
        if (_player is null)
        {
            _player = new MediaPlayer();
            _player.MediaEnded += (_, _) => StopPlay();
            _player.MediaFailed += (_, e) =>
            {
                StopPlay();
                Show(L.T("Wiedergabe nicht möglich: ", "Cannot play: ") + e.ErrorException.Message
                     + L.T(" (für Opus/OGG braucht Windows die „Webmedienerweiterungen“ aus dem Store)", " (Opus/OGG need the “Web Media Extensions” from the Store)"), UiTone.Warn);
            };
        }
        _player.Open(new Uri(row.Info.Path));
        _player.Play();
        Playing = true;
    }

    public void StopPlay()
    {
        _player?.Stop();
        _player?.Close();
        Playing = false;
    }
}

public sealed record RecentFolder(string Path)
{
    public string Name => System.IO.Path.GetFileName(Path.TrimEnd('\\')) is { Length: > 0 } n ? n : Path;
}
