using GimboAudioman.Core.Util;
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
    /// <summary>Byte, 0 = unbekannt.</summary>
    public long Size { get; init; }
    /// <summary>Musikvideo (.mp4 …): beim Umwandeln bleibt davon nur der Ton.</summary>
    public bool HasVideo { get; init; }
    public bool HasLyrics { get; init; }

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

    /// <summary>Die TagLib-Beschreibung unterscheidet ALAC/AAC in .m4a und Opus/Vorbis/FLAC in .ogg.</summary>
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

public static class TagIo
{
    // ID3v2.3 statt 2.4: 2.4 lesen viele Autoradios, ältere Player und der Windows-Explorer nicht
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
            HasVideo = p?.MediaTypes.HasFlag(MediaTypes.Video) == true,
            HasLyrics = !string.IsNullOrWhiteSpace(t.Lyrics),
        };
    }

    /// <summary>MP3, deren Kopfdaten die Zahl der Tonblöcke nennen (Xing, VBRI); ohne sie ist die Dauer aus der Größe geschätzt.</summary>
    public static bool HasExactLength(string mp3)
    {
        try
        {
            using var f = File.Create(mp3);
            return f.Properties?.Codecs.OfType<TagLib.Mpeg.AudioHeader>().Any(h => h.XingHeader.Present || h.VBRIHeader.Present) == true;
        }
        // TagLib wirft bei kaputten Dateien alles Mögliche
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Beschädigt oder kein Audio: nur Pfad und Codec nach Endung.</summary>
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

    /// <summary>Genau ein Titelbild (Vorderseite, JPEG): so erkennt es jedes Gerät.</summary>
    public static void SetCover(string path, byte[] image) => Modify(path, f => f.Tag.Pictures = [Front(image)]);

    private static Picture Front(byte[] jpeg) =>
        new(new ByteVector(jpeg)) { Type = PictureType.FrontCover, MimeType = "image/jpeg", Description = "" };

    public static void RemoveCovers(string path) => Modify(path, f => f.Tag.Pictures = []);

    /// <summary>"", wenn keiner da ist oder die Datei sich nicht lesen lässt.</summary>
    public static string ReadLyrics(string path)
    {
        try
        {
            using var f = File.Create(path);
            return f.Tag.Lyrics ?? "";
        }
        // TagLib wirft bei kaputten Dateien alles Mögliche
        catch (Exception)
        {
            return "";
        }
    }

    /// <summary>Leer = entfernen.</summary>
    public static void WriteLyrics(string path, string text) => Modify(path, f => f.Tag.Lyrics = Null(text));

    /// <summary>Titelbild, sonst das erste Bild, sonst null.</summary>
    public static byte[]? ReadCover(string path)
    {
        try
        {
            using var f = File.Create(path);
            var pics = f.Tag.Pictures ?? [];
            var pic = pics.FirstOrDefault(p => p.Type == PictureType.FrontCover) ?? pics.FirstOrDefault();
            return pic?.Data?.Data;
        }
        // TagLib wirft bei kaputten Dateien alles Mögliche
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Nur das Titelbild, geräte-sicher aufbereitet: umgewandelte Dateien sind meist für ein bestimmtes Gerät.</summary>
    /// <param name="gain">ReplayGain mitnehmen; aus, wenn die Lautstärke beim Umwandeln angeglichen wurde.</param>
    public static void CopyAll(string from, string to, int coverSize = CoverImage.SafeSize, bool gain = true)
    {
        using var src = File.Create(from);
        using var dst = Open(to);
        var s = src.Tag;
        var d = dst.Tag;
        s.CopyTo(d, overwrite: true);
        var pics = s.Pictures ?? [];
        var front = pics.FirstOrDefault(p => p.Type == PictureType.FrontCover) ?? pics.FirstOrDefault();
        d.Pictures = front?.Data?.Data is { Length: > 0 } img ? [Front(SafeCover(img, coverSize))] : [];
        // CopyTo lässt Sortiernamen, ReplayGain und die MusicBrainz-Kennungen aus
        if (Has(s.TitleSort)) d.TitleSort = s.TitleSort;
        if (Has(s.AlbumSort)) d.AlbumSort = s.AlbumSort;
        if (s.PerformersSort is { Length: > 0 } ps) d.PerformersSort = ps;
        if (s.AlbumArtistsSort is { Length: > 0 } aas) d.AlbumArtistsSort = aas;
        if (s.ComposersSort is { Length: > 0 } cs) d.ComposersSort = cs;
        if (gain) Loudness.CopyGain(src, dst);
        if (Has(s.MusicBrainzReleaseId)) d.MusicBrainzReleaseId = s.MusicBrainzReleaseId;
        if (Has(s.MusicBrainzReleaseGroupId)) d.MusicBrainzReleaseGroupId = s.MusicBrainzReleaseGroupId;
        if (Has(s.MusicBrainzTrackId)) d.MusicBrainzTrackId = s.MusicBrainzTrackId;
        if (Has(s.MusicBrainzArtistId)) d.MusicBrainzArtistId = s.MusicBrainzArtistId;
        if (Has(s.MusicBrainzReleaseArtistId)) d.MusicBrainzReleaseArtistId = s.MusicBrainzReleaseArtistId;
        dst.Save();
    }

    /// <summary>Über eine versteckte Kopie und Tausch: ist der Stick voll oder wird abgezogen, bleibt das Original heil (TagLib schreibt sonst direkt).</summary>
    /// <param name="swap">Nur für Tests: der Tausch (Kopie, Original).</param>
    public static void Modify(string path, Action<File> change, Action<string, string>? swap = null)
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
            (swap ?? Swap)(tmp, path);
            // Replace bzw. Move kann das Versteckt-Merkmal der Kopie mitnehmen
            System.IO.File.SetAttributes(path, attrs);
        }
        catch (Exception ex)
        {
            if (!System.IO.File.Exists(tmp)) throw;
            if (System.IO.File.Exists(path))
            {
                try { System.IO.File.Delete(tmp); } catch { }
                throw;
            }
            // der Tausch hat das Original schon entfernt und scheiterte dann: die Kopie ist das Lied, nie löschen
            try { System.IO.File.SetAttributes(tmp, attrs); } catch { }
            throw new IOException(L.T($"{ex.Message} Das Lied liegt jetzt hier: {tmp}", $"{ex.Message} The track is now here: {tmp}"), ex);
        }
    }

    private static void Swap(string tmp, string path)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                try { System.IO.File.Replace(tmp, path, null); }
                catch (Exception ex) when (ex is IOException or PlatformNotSupportedException) { System.IO.File.Move(tmp, path, overwrite: true); }
                return;
            }
            // oft liest nur kurz jemand mit (Vorschaubild, Virenscanner, eben gestoppte Wiedergabe)
            catch (Exception ex) when (attempt < 3 && ex is IOException or UnauthorizedAccessException && System.IO.File.Exists(tmp))
            {
                Thread.Sleep(200);
            }
        }
    }

    /// <summary>Liegen gebliebene Kopie von <see cref="Modify"/>, deren Original fehlt: sie ist das einzige Exemplar.</summary>
    public static bool IsOnlyCopy(string tmp)
    {
        var at = tmp.LastIndexOf(".gimbo-", StringComparison.Ordinal);
        return at > 0 && tmp.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) && !System.IO.File.Exists(tmp[..at]);
    }

    // WAV und AIFF haben oft keinen Tag-Bereich: ID3v2 anlegen, sonst ginge das Schreiben ins Leere
    private static File Open(string path, string? mime = null)
    {
        var f = File.Create(path, mime, ReadStyle.Average);
        if (f is TagLib.Riff.File or TagLib.Aiff.File) f.GetTag(TagTypes.Id3v2, true);
        return f;
    }

    private static bool Has(string? s) => !string.IsNullOrWhiteSpace(s);

    // unlesbares Bild unverändert mitnehmen statt es zu verlieren
    private static byte[] SafeCover(byte[] img, int size)
    {
        try { return CoverImage.Prepare(img, size); }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or ArgumentException or InvalidOperationException) { return img; }
    }

    private static string? Null(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    // „; “ wie TagLib.Joined*
    private static string[] Split(string s) =>
        s.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
