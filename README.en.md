<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="README.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="112" alt="Gimbo Audioman">

# Gimbo Audioman

**Tidies music collections: tags, covers, file names and formats.**

MP3, AAC/M4A, FLAC, WAV, Opus, OGG and more · tags and covers from iTunes and Deezer, free and without an account

![Version](https://img.shields.io/github/v/release/Hiarni/Gimbo-Audioman?label=Version&color=5b6cff)
![Windows](https://img.shields.io/badge/Windows-10%2F11-0078d4?logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHZpZXdCb3g9JzAgMCAyNCAyNCcgZmlsbD0nd2hpdGUnPjxwYXRoIGQ9J00zIDNoMThhMSAxIDAgMCAxIDEgMXYxMmExIDEgMCAwIDEtMSAxaC03djJoM3YySDd2LTJoM3YtMkgzYTEgMSAwIDAgMS0xLTFWNGExIDEgMCAwIDEgMS0xem0xIDJ2MTBoMTZWNXonLz48L3N2Zz4%3D&logoColor=white)
![.NET](https://img.shields.io/badge/.NET_10-WPF-512bd4?logo=dotnet&logoColor=white)
![License](https://img.shields.io/badge/License-MIT-f5a623)

[**Download**](../../releases/latest) · [**All versions**](../../releases) · [**Changelog**](CHANGELOG.en.md)

<sub>Windows 10/11 (64-bit) · setup or portable ZIP · ffmpeg built in · German and English</sub>

</div>

![Library](docs/screenshots/en/bibliothek.png)

## Quick start

1. Get the [setup or ZIP](../../releases/latest). The setup needs no admin rights, the ZIP runs without installing.
2. In the **Library**, open a music folder or drop files in.
3. **Tag automatically** or **Search online**, review the changes and apply them.
4. Then **Rename** or **Convert**.

> SmartScreen warning: *More info* → *Run anyway*.

## Features

| Area | What it does |
|---|---|
| **Start** | How complete the library is, what is missing, recently opened folders |
| **Library** | Reads folders, quality at a glance, search, sorting, filters (Incomplete, No cover, Lossy, Duplicates), preview |
| **Tags and covers** | One or many files at once; covers as standard JPEG that every device shows |
| **Search online** | Find the album on iTunes and Deezer and give each file its track |
| **Tag automatically** | The whole library at once, clear matches only |
| **Tools** | Tags from file names, edit text, lyrics, even out volume (ReplayGain), playlist |
| **Rename** | By pattern or template, with preview and undo; in place, moved or copied into a target folder, images come along |
| **Convert** | To Opus, AAC, MP3, FLAC or WAV, with tags and covers, all equally loud on request; free choice of target |
| **Notification area** | Runs in the background on request, with a status card and a notice when something is done |
| **Settings** | Light, warm, dark or automatically like Windows; sidebar with names or icons only; back up and restore everything in one file |
| **Updates** | Signed and verified, automatic on request; changelog built in |

## What works, what doesn’t

- **Formats:** MP3, AAC/M4A, ALAC, FLAC, Opus, Ogg, WAV, AIFF, APE, WavPack and WMA. ReplayGain only for FLAC, Ogg, Opus, MP3, AAC and M4A.
- **Lossy stays lossy:** MP3 and AAC are not compressed again by default; a switch allows it for devices that only play one format. FLAC from MP3 brings no quality back.
- **Online:** It finds what iTunes or Deezer know. Your own compilations and rare recordings stay open and can be tagged by hand.

## You can rely on it

Gimbo Audioman writes nothing you have not seen first.

- Every change to tags and covers is shown in the review window first and can be unticked one by one.
- Tags are written via a copy; a full or unplugged stick does not damage the file.
- Converting always writes a new file and keeps the source, unless you choose “Replace source” (recycle bin). Damaged sources are reported and never replaced.
- Renaming can be undone, even after a restart.
- No account, no telemetry. Connects only to GitHub (updates, ffmpeg update) and, on request or when tagging automatically, to Apple’s iTunes search, Deezer and their image servers, and LRCLIB (lyrics). Only search terms are sent (artist, title, album), plus the country set in Windows for iTunes and the track length for lyrics.

## Screenshots

<table>
<tr>
<td width="50%"><img src="docs/screenshots/en/start.png" alt="Start"><br><sub><b>Start</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/suchen.png" alt="Search online"><br><sub><b>Search online and assign</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/pruefen.png" alt="Review changes"><br><sub><b>Review first, then write</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/umbenennen.png" alt="Rename"><br><sub><b>Rename with preview</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/konvertieren.png" alt="Convert"><br><sub><b>Convert</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/einstellungen.png" alt="Settings"><br><sub><b>Settings</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/bibliothek-hell.png" alt="Light theme"><br><sub><b>Light theme</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/bibliothek-warm.png" alt="Warm theme"><br><sub><b>Warm theme</b></sub></td>
</tr>
</table>

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Audioman"></p>

## License

[MIT](LICENSE), without warranty. FFmpeg (GPL-3.0) and TagLib# (LGPL-2.1) are bundled, their terms apply, see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Use only for your own music or with permission; covers may be protected by copyright.

## Build

```powershell
dotnet publish app/src/GimboAudioman.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish
```

.NET 10 SDK. Tests: `dotnet test app/GimboAudioman.sln`. ffmpeg is embedded in the release only; your own build uses an installed one (`PATH` or `FFMPEG_DIR`).

---

<div align="center"><sub>Made by <a href="https://github.com/Hiarni">Hiarni</a> · <a href="LICENSE">MIT License</a></sub></div>
