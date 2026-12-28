using System.Text.Json;
using System.Text.Json.Serialization;
using GimboAudioman.Core.Audio;
using GimboAudioman.Core.Rename;
using GimboAudioman.Core.Util;

namespace GimboAudioman.Core.Settings;

public enum ThemeMode
{
    System,
    Light,
    Dark,
    /// <summary>Zweites helles Design in Leinen und Braun.</summary>
    Warm,
}

public enum UpdateMode
{
    /// <summary>Nur per Knopf suchen.</summary>
    Manual,
    /// <summary>Beim Start und alle 6 Stunden suchen und Bescheid geben.</summary>
    Notify,
    /// <summary>Suchen und einspielen, sobald gerade nichts umgewandelt wird.</summary>
    Automatic,
}

public sealed class WindowPlace
{
    public double Left { get; set; }
    public double Top { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public bool Maximized { get; set; }
}

public sealed class AppSettings
{
    /// <summary>So erkennt „Wiederherstellen“ eine Sicherung dieser App.</summary>
    public string App { get; set; } = "Gimbo Audioman";

    public UiLanguage Language { get; set; } = UiLanguage.Auto;
    [JsonConverter(typeof(ThemeModeConverter))]
    public ThemeMode Theme { get; set; } = ThemeMode.System;
    public UpdateMode Updates { get; set; } = UpdateMode.Notify;
    public DateTime LastUpdateCheck { get; set; }

    public bool StartWithWindows { get; set; }
    /// <summary>Beim Windows-Start nur im Infobereich (braucht das Symbol im Infobereich).</summary>
    public bool StartMinimized { get; set; } = true;
    public bool ShowTrayIcon { get; set; } = true;
    public bool MinimizeToTray { get; set; }
    public bool CloseToTray { get; set; }

    /// <summary>Nach dem Laden eindeutige Treffer für Tags und Cover von selbst übernehmen.</summary>
    public bool AutoTagOnLoad { get; set; }
    /// <summary>Beim automatischen Taggen auch Cover einbetten und fehlende zu bekannten Alben holen.</summary>
    public bool AutoCover { get; set; } = true;

    public ConvertTarget Target { get; set; } = ConvertTarget.Opus;
    public int OpusKbps { get; set; } = 160;
    public int AacKbps { get; set; } = 256;
    /// <summary>kbit/s; 0 = variabel nach <see cref="Mp3Vbr"/>.</summary>
    public int Mp3Kbps { get; set; }
    /// <summary>LAME-Stufe 0 (beste) bis 9.</summary>
    public int Mp3Vbr { get; set; }
    public OutputMode OutputMode { get; set; } = OutputMode.SubFolder;
    public string OutputFolder { get; set; } = "";
    /// <summary>Auch verlustbehaftete Quellen umwandeln, etwa für Geräte, die nur ein Format abspielen.</summary>
    public bool ConvertLossy { get; set; }
    public int Parallel { get; set; } = Math.Clamp(Environment.ProcessorCount / 2, 1, 8);

    public string RenamePattern { get; set; } = Renamer.DefaultPattern;
    /// <summary>Nur eigene; die mitgelieferten stehen in Renamer.BuiltInTemplates.</summary>
    public List<RenameTemplate> RenameTemplates { get; set; } = [];
    public RenameMode RenameMode { get; set; } = RenameMode.InPlace;
    public string RenameTargetFolder { get; set; } = "";
    /// <summary>Aus: nur Dateinamen ändern, jede Datei bleibt in ihrem Ordner.</summary>
    public bool RenameFolders { get; set; }

    /// <summary>Pixel (<see cref="Audio.CoverImage.Sizes"/>); eigener JSON-Name, damit die alte Vorgabe 1200 nicht übernommen wird.</summary>
    [System.Text.Json.Serialization.JsonPropertyName("CoverPixels")]
    public int CoverSize { get; set; } = Audio.CoverImage.SafeSize;

    public string LastFolder { get; set; } = "";
    /// <summary>Nicht „RestoreLast“: dort steht in alten Dateien schon „an“, die Vorgabe ist aber aus.</summary>
    public bool ReopenLast { get; set; }
    public List<string> LibraryPaths { get; set; } = [];
    public List<string> RenamePaths { get; set; } = [];
    public List<string> ConvertPaths { get; set; } = [];
    /// <summary>Namen unter den Symbolen der Seitenleiste; aus: nur Symbole, schmaler.</summary>
    public bool SidebarLabels { get; set; } = true;

    /// <summary>Eigene Hinweiskarten unten rechts, wenn das Fenster nicht zu sehen ist.</summary>
    public bool Hints { get; set; } = true;
    public bool HintRuns { get; set; } = true;
    public bool HintUpdates { get; set; } = true;
    public double TagPaneWidth { get; set; } = 440;

    /// <summary>Neueste zuerst, höchstens 6; für die leere Bibliothek.</summary>
    public List<string> RecentFolders { get; set; } = [];

    public bool ShowCoverColumn { get; set; } = true;
    public bool ShowYearColumn { get; set; }
    public bool ShowGenreColumn { get; set; }

    /// <summary>LRC mit Zeitmarken statt reinem Text; nur für Player mit Karaoke-Anzeige.</summary>
    public bool LyricsSynced { get; set; }

    /// <summary>Für „Tags aus Dateinamen“.</summary>
    public string NamePattern { get; set; } = "";

    /// <summary>EBU R128 auf -16 LUFS: alle Titel gleich laut, etwa fürs Auto.</summary>
    public bool NormalizeOnConvert { get; set; }

    public Media.FfmpegMode FfmpegMode { get; set; }
    public string FfmpegDir { get; set; } = "";
    /// <summary>Heruntergeladenes Update des eingebauten ffmpeg; leer = das im Programm enthaltene.</summary>
    public string FfmpegUpdateDir { get; set; } = "";
    public string FfmpegPreviousDir { get; set; } = "";
    public WindowPlace? Window { get; set; }
    /// <summary>Schlüssel: Fenstername.</summary>
    public Dictionary<string, WindowPlace> Dialogs { get; set; } = [];

    public void Normalize()
    {
        OpusKbps = Math.Clamp(OpusKbps, 32, 512);
        AacKbps = Math.Clamp(AacKbps, 64, 320);
        if (Mp3Kbps is not (0 or 128 or 160 or 192 or 256 or 320)) Mp3Kbps = 0;
        Mp3Vbr = Math.Clamp(Mp3Vbr, 0, 9);
        Parallel = Math.Clamp(Parallel, 1, 16);
        TagPaneWidth = double.IsFinite(TagPaneWidth) ? Math.Clamp(TagPaneWidth, 380, 760) : 440;
        if (!Audio.CoverImage.Sizes.Contains(CoverSize)) CoverSize = Audio.CoverImage.SafeSize;
        if (string.IsNullOrWhiteSpace(RenamePattern)) RenamePattern = Renamer.DefaultPattern;
        if (!Enum.IsDefined(Theme)) Theme = ThemeMode.System;
        if (!Enum.IsDefined(Target)) Target = ConvertTarget.Opus;
        if (!Enum.IsDefined(OutputMode)) OutputMode = OutputMode.SubFolder;
        if (!Enum.IsDefined(RenameMode)) RenameMode = RenameMode.InPlace;
        // von Hand bearbeitete oder alte Dateien: null in Listen und Texten nie bis in die Oberfläche durchlassen
        RenameTemplates = (RenameTemplates ?? []).Where(t => t is not null && !string.IsNullOrWhiteSpace(t.Name) && !string.IsNullOrWhiteSpace(t.Pattern)).ToList();
        OutputFolder ??= "";
        RenameTargetFolder ??= "";
        LibraryPaths = (LibraryPaths ?? []).Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        RenamePaths = (RenamePaths ?? []).Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        ConvertPaths = (ConvertPaths ?? []).Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        RecentFolders = (RecentFolders ?? []).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase).Take(6).ToList();
        if (!Enum.IsDefined(Updates)) Updates = UpdateMode.Notify;
        Dialogs ??= [];
    }
}

/// <summary>Ein unbekanntes Design (etwa aus einer neueren Version) wird „Automatisch“, statt alle Einstellungen zu verwerfen.</summary>
public sealed class ThemeModeConverter : JsonConverter<ThemeMode>
{
    public override bool HandleNull => true;

    public override ThemeMode Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String && Enum.TryParse<ThemeMode>(reader.GetString(), true, out var named)) return named;
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var number)) return (ThemeMode)number;
        reader.Skip();
        return ThemeMode.System;
    }

    public override void Write(Utf8JsonWriter writer, ThemeMode value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
}

public sealed class SettingsStore
{
    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public string Folder { get; }
    public string SettingsFile => Path.Combine(Folder, "settings.json");
    public string RenameJournal => Path.Combine(Folder, "umbenennen-letztes.json");
    public string FfmpegFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GimboAudioman", "ffmpeg");
    public string FfmpegUpdateFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GimboAudioman", "ffmpeg-update");

    /// <summary>Erst beim nächsten Start übernommen, weil das laufende Programm beim Beenden noch einmal speichert.</summary>
    public string PendingRestoreFile => Path.Combine(Folder, "settings.wiederherstellen.json");
    public string BeforeRestoreFile => Path.Combine(Folder, "settings.vor-wiederherstellung.json");

    public string? LastSaveError { get; private set; }

    public SettingsStore(string? folder = null)
    {
        Folder = folder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GimboAudioman");
        Directory.CreateDirectory(Folder);
    }

    public AppSettings Load()
    {
        ApplyPendingRestore();
        foreach (var file in new[] { SettingsFile, SettingsFile + ".bak" })
        {
            try
            {
                if (!File.Exists(file)) continue;
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(file), Json);
                if (s is null) continue;
                s.Normalize();
                return s;
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException or NullReferenceException or InvalidOperationException)
            {
                // kaputt oder gesperrt: die Sicherung daneben versuchen, sonst Standard
            }
        }
        return new AppSettings();
    }

    public bool TrySave(AppSettings s)
    {
        try
        {
            var tmp = SettingsFile + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(s, Json));
            if (File.Exists(SettingsFile)) File.Copy(SettingsFile, SettingsFile + ".bak", overwrite: true);
            File.Move(tmp, SettingsFile, overwrite: true);
            LastSaveError = null;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LastSaveError = ex.Message;
            return false;
        }
    }

    public static void Export(string file, AppSettings s) => File.WriteAllText(file, JsonSerializer.Serialize(s, Json));

    /// <summary>Prüft eine Sicherung und legt sie für den nächsten Start bereit. Wirft InvalidDataException bei fremden Dateien.</summary>
    public void PrepareRestore(string backup)
    {
        var text = File.ReadAllText(backup);
        AppSettings? s = null;
        try
        {
            using var doc = JsonDocument.Parse(text, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty(nameof(AppSettings.App), out var app)
                && app.ValueKind == JsonValueKind.String && app.GetString() == "Gimbo Audioman")
                s = doc.RootElement.Deserialize<AppSettings>(Json);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
        }
        if (s is null)
            throw new InvalidDataException(L.T("Die Datei ist keine Sicherung der Einstellungen von Gimbo Audioman.", "The file is not a backup of Gimbo Audioman's settings."));
        // eine fremde Sicherung darf kein ffmpeg nennen, das danach ungefragt startet: nur Ordner, die hier schon gelten
        var now = TryRead(SettingsFile);
        if (s.FfmpegMode == Media.FfmpegMode.Custom && !Media.FfmpegSetup.Same(s.FfmpegDir, now?.FfmpegDir)) (s.FfmpegMode, s.FfmpegDir) = (Media.FfmpegMode.Auto, "");
        (s.FfmpegUpdateDir, s.FfmpegPreviousDir) = (now?.FfmpegUpdateDir ?? "", now?.FfmpegPreviousDir ?? "");
        File.WriteAllText(PendingRestoreFile, JsonSerializer.Serialize(s, Json));
    }

    private static AppSettings? TryRead(string file)
    {
        try { return File.Exists(file) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(file), Json) : null; }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException) { return null; }
    }

    public void CancelRestore()
    {
        try { File.Delete(PendingRestoreFile); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private void ApplyPendingRestore()
    {
        if (!File.Exists(PendingRestoreFile)) return;
        try
        {
            if (File.Exists(SettingsFile)) File.Copy(SettingsFile, BeforeRestoreFile, overwrite: true);
            File.Move(PendingRestoreFile, SettingsFile, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // bleibt liegen und klappt beim nächsten Start
        }
    }
}
