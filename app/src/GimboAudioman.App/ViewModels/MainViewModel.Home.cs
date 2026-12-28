using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimboAudioman.App.Controls;
using GimboAudioman.App.Pages;
using GimboAudioman.Core.Util;

namespace GimboAudioman.App.ViewModels;

/// <summary>Startseite, Titelleiste und Karte im Infobereich: wie vollständig die Bibliothek ist und was gerade läuft.</summary>
public sealed partial class MainViewModel
{
    /// <summary>Der Vorgang, den Startseite, Titelleiste und Infobereich zeigen.</summary>
    public Job? MainJob => Jobs.FirstOrDefault();

    public bool HasJob => Jobs.Count > 0;

    /// <summary>Startseite: läuft nichts, ist entweder etwas geladen oder nicht.</summary>
    public bool ShowHome => !HasJob && HasTracks;
    public bool ShowEmpty => !HasJob && !HasTracks;

    public string TrackCountText => Tracks.Count.ToString("N0", L.Culture);
    public string TrackSizeText => SizeText(Tracks.Sum(t => t.Info.Size));

    /// <summary>„9.1“ statt „9.1-full_build-www.gyan.dev“.</summary>
    public string FfmpegShort => FfmpegRows.FirstOrDefault(r => r.Active)?.C.Version.Split('-')[0] is { Length: > 0 } v ? v : "–";

    public int CompleteCount => Tracks.Count - UntaggedCount;
    public double CompletePercent => Tracks.Count == 0 ? 0 : 100d * CompleteCount / Tracks.Count;

    // abgerundet: 100 % erst, wenn wirklich nichts mehr fehlt
    public string CompleteText => Tracks.Count == 0 ? "–" : $"{Math.Floor(CompletePercent):0} %";
    public string CompleteDetail => L.T($"{CompleteCount} von {Tracks.Count} Titeln", $"{CompleteCount} of {Tracks.Count} tracks");
    public string CompleteShort => L.T($"{CompleteCount} von {Tracks.Count} vollständig", $"{CompleteCount} of {Tracks.Count} complete");

    public string HomeTitle => UntaggedCount switch
    {
        0 => L.T("Alle Titel haben ihre Tags", "All tracks have their tags"),
        1 => L.T("1 Titel braucht noch Tags", "1 track still needs tags"),
        var n => L.T($"{n} Titel brauchen noch Tags", $"{n} tracks still need tags"),
    };

    public string HomeText => (Root.Length > 0 ? Root + "  ·  " : "") + L.T($"{TrackCountText} Titel", $"{TrackCountText} tracks") + "  ·  " + TrackSizeText;

    public double UntaggedShare => Share(UntaggedCount);
    public double NoCoverShare => Share(NoCoverCount);
    public double LossyShare => Share(LossyCount);
    public double DuplicateShare => Share(DuplicateCount);

    private double Share(int count) => Tracks.Count == 0 ? 0 : 100d * count / Tracks.Count;

    private void HomeChanged()
    {
        foreach (var p in new[]
                 {
                     nameof(Summary), nameof(TrackCountText), nameof(TrackSizeText), nameof(CompletePercent), nameof(CompleteText), nameof(CompleteDetail), nameof(CompleteShort), nameof(HomeTitle), nameof(HomeText),
                     nameof(UntaggedShare), nameof(NoCoverShare), nameof(LossyShare), nameof(DuplicateShare), nameof(ShowHome), nameof(ShowEmpty),
                 })
            OnPropertyChanged(p);
    }

    private static string SizeText(long bytes) => bytes switch
    {
        >= 1L << 30 => (bytes / (double)(1L << 30)).ToString("0.0", L.Culture) + " GB",
        _ => (bytes / (double)(1L << 20)).ToString("0", L.Culture) + " MB",
    };

    /// <summary>Kennzahl angeklickt: die Bibliothek mit diesem Filter.</summary>
    [RelayCommand]
    private void ShowFiltered(string filter)
    {
        // die Kennzahl zählt alle Titel, eine alte Suche blendete welche aus
        Search = "";
        LibFilter = filter;
        GoTo("Library");
    }

    [RelayCommand]
    private void GoTo(string? page) => (System.Windows.Application.Current.MainWindow as MainWindow)?.ShowPage(page switch
    {
        "Library" => typeof(LibraryPage),
        "Rename" => typeof(RenamePage),
        "Convert" => typeof(ConvertPage),
        "Settings" => typeof(SettingsPage),
        _ => typeof(StartPage),
    });

    /// <summary>„Zur Liste“ während eines Laufs: Umwandeln hat eine eigene Seite, alles andere arbeitet an der Bibliothek.</summary>
    [RelayCommand]
    private void GoToJob() => GoTo(JobPage);

    public string JobPage => Converting ? "Convert" : "Library";

    /// <summary>Hinweiskarte unten rechts; die App zeigt sie nur, wenn das Fenster nicht vorn ist, und meldet, ob sie zu sehen war.</summary>
    public Func<Hint, bool>? ShowHint { get; set; }

    /// <param name="run">Ergebnis eines Laufs (eigener Schalter), sonst ein Update.</param>
    private bool Notify(Hint hint, bool run) => Settings.Hints && (run ? Settings.HintRuns : Settings.HintUpdates) && ShowHint?.Invoke(hint) == true;

    /// <summary>Lauf fertig: Meldung im Fenster und Karte unten rechts.</summary>
    private void Finished(string title, string text, UiTone tone, params HintButton[] buttons)
    {
        Show(text, tone);
        Notify(new Hint(tone, title, text, buttons), run: true);
    }

    private static HintButton OpenButton(string page, string? text = null) => new(text ?? L.T("Öffnen", "Open"), () => App.Open(page), Primary: true);
}

public sealed record HintButton(string Text, Action Run, bool Primary = false);

/// <summary>Inhalt einer Hinweiskarte.</summary>
public sealed record Hint(UiTone Tone, string Title, string Text, params HintButton[] Buttons);
