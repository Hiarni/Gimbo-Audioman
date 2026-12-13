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
    public string Composer { get; init; } = "";
    public string Comment { get; init; } = "";
    public TimeSpan Duration { get; init; }
    /// <summary>kbit/s laut Datei (bei verlustfreien Formaten der Durchschnitt).</summary>
    public int Bitrate { get; init; }
    public int SampleRate { get; init; }
    public int BitsPerSample { get; init; }
    public Codec Codec { get; init; }
    public int Covers { get; init; }
    /// <summary>Dateigröße in Byte (0, wenn unbekannt).</summary>
    public long Size { get; init; }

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
    public string? Composer { get; init; }
    public string? Comment { get; init; }
    public string? Lyrics { get; init; }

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
    // ID3v2.3 statt 2.4: 2.4 lesen viele Autoradios, ältere Player und der Windows-Explorer nicht.
    static TagIo()
    {
        TagLib.Id3v2.Tag.DefaultVersion = 3;
        TagLib.Id3v2.Tag.ForceDefaultVersion = true;
    }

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
            Composer = t.JoinedComposers ?? "",
            Comment = t.Comment ?? "",
            Duration = p?.Duration ?? TimeSpan.Zero,
            Bitrate = p?.AudioBitrate ?? 0,
            SampleRate = p?.AudioSampleRate ?? 0,
            BitsPerSample = p?.BitsPerSample ?? 0,
            Codec = Codecs.Detect(path, p?.Description),
            Covers = t.Pictures?.Length ?? 0,
            Size = f.Length,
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
        // TagLib wirft bei kaputten Dateien auch ArgumentOutOfRange, IndexOutOfRange, Overflow …: eine Datei darf das Laden nie abbrechen
        catch (Exception ex)
        {
            error = ex.Message;
            return new TrackInfo(path) { Codec = Codecs.Detect(path, null) };
        }
    }

    public static void Write(string path, TagEdit edit)
    {
        if (edit.IsEmpty) return;
        Modify(path, f =>
        {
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
            if (edit.Composer is { } c) t.Composers = Split(c);
            if (edit.Comment is { } cm) t.Comment = Null(cm);
            if (edit.Lyrics is { } ly) t.Lyrics = Null(ly);
        });
    }

    /// <summary>Ersetzt alle Bilder durch genau ein Titelbild (Vorderseite, JPEG): so erkennt es jedes Gerät.</summary>
    public static void SetCover(string path, byte[] image) => Modify(path, f => f.Tag.Pictures = [Front(image)]);

    private static Picture Front(byte[] jpeg) =>
        new(new ByteVector(jpeg)) { Type = PictureType.FrontCover, MimeType = "image/jpeg", Description = "" };

    public static void RemoveCovers(string path) => Modify(path, f => f.Tag.Pictures = []);

    /// <summary>Liedtext aus dem Tag ("" wenn keiner da ist oder die Datei sich nicht lesen lässt).</summary>
    public static string ReadLyrics(string path)
    {
        try
        {
            using var f = File.Create(path);
            return f.Tag.Lyrics ?? "";
        }
        // wie TryRead: TagLib wirft bei kaputten Dateien alles Mögliche
        catch (Exception)
        {
            return "";
        }
    }

    /// <summary>Schreibt den Liedtext; leer = entfernen.</summary>
    public static void WriteLyrics(string path, string text) => Modify(path, f => f.Tag.Lyrics = Null(text));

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

    /// <summary>
    /// Alle Tags von einer Datei auf eine andere (nach dem Umwandeln). Vom Cover nur das Titelbild, geräte-sicher
    /// aufbereitet (<see cref="CoverImage"/>), weil umgewandelte Dateien meist für ein bestimmtes Gerät sind.
    /// </summary>
    public static void CopyAll(string from, string to, int coverSize = CoverImage.SafeSize)
    {
        using var src = File.Create(from);
        using var dst = Open(to);
        var s = src.Tag;
        var d = dst.Tag;
        s.CopyTo(d, overwrite: true);
        var pics = s.Pictures ?? [];
        var front = pics.FirstOrDefault(p => p.Type == PictureType.FrontCover) ?? pics.FirstOrDefault();
        d.Pictures = front?.Data?.Data is { Length: > 0 } img ? [Front(SafeCover(img, coverSize))] : [];
        // CopyTo lässt die MusicBrainz-Kennungen anderer Programme aus: mitnehmen, damit beim Umwandeln nichts verloren geht.
        if (Has(s.MusicBrainzReleaseId)) d.MusicBrainzReleaseId = s.MusicBrainzReleaseId;
        if (Has(s.MusicBrainzReleaseGroupId)) d.MusicBrainzReleaseGroupId = s.MusicBrainzReleaseGroupId;
        if (Has(s.MusicBrainzTrackId)) d.MusicBrainzTrackId = s.MusicBrainzTrackId;
        if (Has(s.MusicBrainzArtistId)) d.MusicBrainzArtistId = s.MusicBrainzArtistId;
        if (Has(s.MusicBrainzReleaseArtistId)) d.MusicBrainzReleaseArtistId = s.MusicBrainzReleaseArtistId;
        dst.Save();
    }

    /// <summary>
    /// Ändert die Tags über eine versteckte Kopie im selben Ordner und tauscht sie dann gegen das Original: ist der Stick voll
    /// oder wird er mitten im Schreiben abgezogen, bleibt das Original heil (TagLib schreibt sonst direkt in die Datei).
    /// </summary>
    internal static void Modify(string path, Action<File> change)
    {
        var tmp = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path))!,
            System.IO.Path.GetFileName(path) + ".gimbo-" + Guid.NewGuid().ToString("N")[..8] + ".tmp");
        var attrs = System.IO.File.GetAttributes(path);
        System.IO.File.Copy(path, tmp);
        try
        {
            System.IO.File.SetAttributes(tmp, (attrs | FileAttributes.Hidden) & ~FileAttributes.ReadOnly);
            // TagLib erkennt das Format an der Endung: die der Kopie ist .tmp, darum die des Originals mitgeben
            using (var f = Open(tmp, "taglib/" + System.IO.Path.GetExtension(path).TrimStart('.').ToLowerInvariant()))
            {
                change(f);
                f.Save();
            }
            try { System.IO.File.Replace(tmp, path, null); }
            catch (Exception ex) when (ex is IOException or PlatformNotSupportedException) { System.IO.File.Move(tmp, path, overwrite: true); }
            // Replace bzw. Move kann das Versteckt-Merkmal der Kopie mitnehmen
            System.IO.File.SetAttributes(path, attrs);
        }
        catch
        {
            try { if (System.IO.File.Exists(tmp)) System.IO.File.Delete(tmp); } catch { }
            throw;
        }
    }

    // WAV und AIFF haben oft gar keinen Tag-Bereich: einen ID3v2-Tag anlegen, sonst ginge das Schreiben ins Leere.
    private static File Open(string path, string? mime = null)
    {
        var f = File.Create(path, mime, ReadStyle.Average);
        if (f is TagLib.Riff.File or TagLib.Aiff.File) f.GetTag(TagTypes.Id3v2, true);
        return f;
    }

    private static bool Has(string? s) => !string.IsNullOrWhiteSpace(s);

    // Ein Bild, das sich nicht lesen lässt, unverändert mitnehmen statt es zu verlieren.
    private static byte[] SafeCover(byte[] img, int size)
    {
        try { return CoverImage.Prepare(img, size); }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or ArgumentException or InvalidOperationException) { return img; }
    }

    private static string? Null(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    // Mehrere Interpreten/Genres stehen in der Oberfläche durch „; “ getrennt (wie TagLib sie zusammenfügt).
    private static string[] Split(string s) =>
        s.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
