using TagLib;
using File = TagLib.File;

namespace GimboAudioman.Core.Audio;

public enum Codec
{
    Other,
    Flac,
    Wav,
    Aiff,
    Alac,
    Ape,
    WavPack,
    Mp3,
    Aac,
    Opus,
    Vorbis,
    Wma,
}

/// <summary>Was über eine Musikdatei bekannt ist: Tags, Format und Qualität.</summary>
public sealed record TrackInfo(string Path)
{
    public string Title { get; init; } = "";
    public string Artist { get; init; } = "";
    public string AlbumArtist { get; init; } = "";
    public string Album { get; init; } = "";
    public uint Year { get; init; }
    public uint Track { get; init; }
    public uint TrackCount { get; init; }
    public uint Disc { get; init; }
    public uint DiscCount { get; init; }
    public string Genre { get; init; } = "";
    public TimeSpan Duration { get; init; }
    /// <summary>kbit/s laut Datei (bei verlustfreien Formaten der Durchschnitt).</summary>
    public int Bitrate { get; init; }
    public int SampleRate { get; init; }
    public int BitsPerSample { get; init; }
    public Codec Codec { get; init; }
    public int Covers { get; init; }
    public string ReleaseId { get; init; } = "";
    public string RecordingId { get; init; } = "";

    public bool Lossless => Codecs.IsLossless(Codec);
}

/// <summary>Zu schreibende Felder; null = unverändert lassen, "" bzw. 0 = leeren.</summary>
public sealed record TagEdit
{
    public string? Title { get; init; }
    public string? Artist { get; init; }
    public string? AlbumArtist { get; init; }
    public string? Album { get; init; }
    public uint? Year { get; init; }
    public uint? Track { get; init; }
    public uint? TrackCount { get; init; }
    public uint? Disc { get; init; }
    public uint? DiscCount { get; init; }
    public string? Genre { get; init; }
    public string? ReleaseId { get; init; }
    public string? ReleaseGroupId { get; init; }
    public string? RecordingId { get; init; }
    public string? ArtistId { get; init; }

    public bool IsEmpty => this == new TagEdit();
}

public static class Codecs
{
    public static readonly string[] Extensions = [".mp3", ".m4a", ".m4b", ".mp4", ".aac", ".flac", ".wav", ".aif", ".aiff", ".ogg", ".oga", ".opus", ".ape", ".wv", ".wma"];

    public static bool IsAudio(string path) => Extensions.Contains(System.IO.Path.GetExtension(path).ToLowerInvariant());

    public static bool IsLossless(Codec c) => c is Codec.Flac or Codec.Wav or Codec.Aiff or Codec.Alac or Codec.Ape or Codec.WavPack;

    public static string Name(Codec c) => c switch
    {
        Codec.Other => "?",
        Codec.Wav => "WAV",
        Codec.Aiff => "AIFF",
        Codec.Alac => "ALAC",
        Codec.WavPack => "WavPack",
        _ => c.ToString().ToUpperInvariant(),
    };

    /// <summary>Codec aus Endung und der Beschreibung von TagLib (unterscheidet ALAC/AAC in .m4a und Opus/Vorbis/FLAC in .ogg).</summary>
    public static Codec Detect(string path, string? description)
    {
        var d = description ?? "";
        bool Has(string s) => d.Contains(s, StringComparison.OrdinalIgnoreCase);
        return System.IO.Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".mp3" => Codec.Mp3,
            ".flac" => Codec.Flac,
            ".wav" => Codec.Wav,
            ".aif" or ".aiff" => Codec.Aiff,
            ".ape" => Codec.Ape,
            ".wv" => Codec.WavPack,
            ".wma" => Codec.Wma,
            ".opus" => Codec.Opus,
            ".aac" => Codec.Aac,
            ".m4a" or ".m4b" or ".mp4" => Has("alac") ? Codec.Alac : Codec.Aac,
            ".ogg" or ".oga" => Has("opus") ? Codec.Opus : Has("flac") ? Codec.Flac : Codec.Vorbis,
            _ => Codec.Other,
        };
    }
}

/// <summary>Lesen und Schreiben von Tags und Covern mit TagLib# (nur der Tag-Bereich wird neu geschrieben, nicht der Ton).</summary>
public static class TagIo
{
    public static TrackInfo Read(string path)
    {
        using var f = File.Create(path);
        var t = f.Tag;
        var p = f.Properties;
        return new TrackInfo(path)
        {
            Title = t.Title ?? "",
            Artist = t.JoinedPerformers ?? "",
            AlbumArtist = t.JoinedAlbumArtists ?? "",
            Album = t.Album ?? "",
            Year = t.Year,
            Track = t.Track,
            TrackCount = t.TrackCount,
            Disc = t.Disc,
            DiscCount = t.DiscCount,
            Genre = t.JoinedGenres ?? "",
            Duration = p?.Duration ?? TimeSpan.Zero,
            Bitrate = p?.AudioBitrate ?? 0,
            SampleRate = p?.AudioSampleRate ?? 0,
            BitsPerSample = p?.BitsPerSample ?? 0,
            Codec = Codecs.Detect(path, p?.Description),
            Covers = t.Pictures?.Length ?? 0,
            ReleaseId = t.MusicBrainzReleaseId ?? "",
            RecordingId = t.MusicBrainzTrackId ?? "",
        };
    }

    /// <summary>Liest eine Datei; ist sie beschädigt oder kein Audio, nur Pfad und Codec nach Endung.</summary>
    public static TrackInfo TryRead(string path, out string? error)
    {
        error = null;
        try
        {
            return Read(path);
        }
        catch (Exception ex) when (ex is CorruptFileException or UnsupportedFormatException or IOException or UnauthorizedAccessException)
        {
            error = ex.Message;
            return new TrackInfo(path) { Codec = Codecs.Detect(path, null) };
        }
    }

    public static void Write(string path, TagEdit edit)
    {
        if (edit.IsEmpty) return;
        using var f = Open(path);
        var t = f.Tag;
        if (edit.Title is { } title) t.Title = Null(title);
        if (edit.Artist is { } artist) t.Performers = Split(artist);
        if (edit.AlbumArtist is { } aa) t.AlbumArtists = Split(aa);
        if (edit.Album is { } album) t.Album = Null(album);
        if (edit.Year is { } y) t.Year = y;
        if (edit.Track is { } tr) t.Track = tr;
        if (edit.TrackCount is { } tc) t.TrackCount = tc;
        if (edit.Disc is { } d) t.Disc = d;
        if (edit.DiscCount is { } dc) t.DiscCount = dc;
        if (edit.Genre is { } g) t.Genres = Split(g);
        // Kennungen nur setzen, nie leeren: TagLib stürzt bei null in Ogg- und MP4-Tags ab.
        if (Has(edit.ReleaseId)) t.MusicBrainzReleaseId = edit.ReleaseId!.Trim();
        if (Has(edit.ReleaseGroupId)) t.MusicBrainzReleaseGroupId = edit.ReleaseGroupId!.Trim();
        if (Has(edit.RecordingId)) t.MusicBrainzTrackId = edit.RecordingId!.Trim();
        if (Has(edit.ArtistId)) t.MusicBrainzArtistId = edit.ArtistId!.Trim();
        f.Save();
    }

    /// <summary>Ersetzt alle Bilder durch ein Titelbild (Vorderseite).</summary>
    public static void SetCover(string path, byte[] image)
    {
        using var f = Open(path);
        var pic = new Picture(new ByteVector(image)) { Type = PictureType.FrontCover, Description = "Cover" };
        f.Tag.Pictures = [pic];
        f.Save();
    }

    public static void RemoveCovers(string path)
    {
        using var f = Open(path);
        f.Tag.Pictures = [];
        f.Save();
    }

    /// <summary>Titelbild (oder das erste Bild) oder null.</summary>
    public static byte[]? ReadCover(string path)
    {
        try
        {
            using var f = File.Create(path);
            var pics = f.Tag.Pictures ?? [];
            var pic = pics.FirstOrDefault(p => p.Type == PictureType.FrontCover) ?? pics.FirstOrDefault();
            return pic?.Data?.Data;
        }
        catch (Exception ex) when (ex is CorruptFileException or UnsupportedFormatException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Alle Tags samt Covern von einer Datei auf eine andere (nach dem Umwandeln).</summary>
    public static void CopyAll(string from, string to)
    {
        using var src = File.Create(from);
        using var dst = Open(to);
        var s = src.Tag;
        var d = dst.Tag;
        s.CopyTo(d, overwrite: true);
        d.Pictures = s.Pictures;
        // CopyTo lässt die MusicBrainz-Kennungen aus.
        if (Has(s.MusicBrainzReleaseId)) d.MusicBrainzReleaseId = s.MusicBrainzReleaseId;
        if (Has(s.MusicBrainzReleaseGroupId)) d.MusicBrainzReleaseGroupId = s.MusicBrainzReleaseGroupId;
        if (Has(s.MusicBrainzTrackId)) d.MusicBrainzTrackId = s.MusicBrainzTrackId;
        if (Has(s.MusicBrainzArtistId)) d.MusicBrainzArtistId = s.MusicBrainzArtistId;
        if (Has(s.MusicBrainzReleaseArtistId)) d.MusicBrainzReleaseArtistId = s.MusicBrainzReleaseArtistId;
        dst.Save();
    }

    // WAV und AIFF haben oft gar keinen Tag-Bereich: einen ID3v2-Tag anlegen, sonst ginge das Schreiben ins Leere.
    private static File Open(string path)
    {
        var f = File.Create(path);
        if (f is TagLib.Riff.File or TagLib.Aiff.File) f.GetTag(TagTypes.Id3v2, true);
        return f;
    }

    private static bool Has(string? s) => !string.IsNullOrWhiteSpace(s);

    private static string? Null(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    // Mehrere Interpreten/Genres stehen in der Oberfläche durch „; “ getrennt (wie TagLib sie zusammenfügt).
    private static string[] Split(string s) =>
        s.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
