<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="README.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="112" alt="Gimbo Audioman">

# Gimbo Audioman

**Tidies music collections: tags, covers, file names and formats.**

MP3, AAC/M4A, FLAC, WAV, Opus, OGG and more · tags and covers from iTunes and Deezer, free and without an account

[Download](../../releases/latest) · [Quick start](#quick-start) · [Features](#features) · [Changelog](CHANGELOG.en.md)

<sub>Windows 10/11 (64-bit) · setup or portable ZIP · ffmpeg built in · German and English</sub>

</div>

![Library](docs/screenshots/en/bibliothek.png)

## Quick start

1. **Setup** (recommended): run `Gimbo-Audioman-Setup-….exe` from [Releases](../../releases/latest). It installs for the signed-in user without administrator rights and can be removed under “Apps”.
   **Portable**: unzip and run `Gimbo Audioman.exe`, no installation.
2. In the **Library**, open a music folder or drop files onto it.
3. Select tracks, edit tags or **Search album** and apply it, then **Rename** or **Convert**.

> If Windows shows a SmartScreen warning: *More info* → *Run anyway*.

## Features

| Area | What it does |
|---|---|
| **Library** | Reads a folder with its subfolders, shows cover, title, artist, album, number, format and quality (lossless green, lossy yellow), year and genre on request; sort by clicking a column header, search across all fields, filters “Incomplete”, “No cover”, “Lossy” and “Duplicates” (same song, best quality first). Drag and drop of folders and files, empty library with recently opened folders. Preview with one click on the cover; F5 reloads, Ctrl+S saves the tags |
| **Tools** | For the marked tracks, each with the review window: tags from file and folder names (`{Track} - {Artist} - {Title}` backwards), edit text (capitalisation, find and replace, tidy spaces, unify “feat.”), lyrics from LRCLIB (free, no account; time-synced on request), even out volume with ReplayGain (EBU R128, the audio stays untouched); playlist as M3U8 or M3U for older devices, for USB stick and car radio (with a warning when names have characters .m3u cannot hold) |
| **Tags** | Title, artist, album artist, album, year, genre, number and count, disc and count, composer and comment for one or many files at once; differing values stay untouched as long as the field stays empty. Changed fields are highlighted, plus format, quality, length and size of the selection. The pane is wide and can be resized with the divider |
| **Search online** | A window of its own: finds the album for album and artist (without an album: for the title) on iTunes (Apple) and Deezer at once. On the left the matches with cover, source and fit, on the right the album with its track list; each file gets its track by choice, differences in length or title and double assignments are marked |
| **Review first, then write** | Before every save, apply, cover fetch or automatic tagging a window shows each field before → after per file, the cover as an image too; single changes can be unticked. Rename, undo and convert ask first |
| **Automatic tagging** | One button for the whole library (or the selection), optionally after every load: albums as a whole, tracks without an album one by one (artist and title from the file name if needed); only clear matches with covers, complete files are left alone. iTunes first, Deezer if there is no match |
| **Covers** | Fetches the cover from iTunes or Deezer, set your own image or remove covers. Embedded so every device shows it: one front cover as standard JPEG (baseline, RGB) at 600 × 600 (500 to 1200 to choose), MP3 with ID3v2.3; when converting too |
| **Rename** | The changed part of each name is highlighted, unchanged ones can be hidden; own folder and file selection (or from the library), refresh with F5; mark files with a tick, “Tag marked automatically”; templates (built-in and your own: save, rename, delete) and patterns like `{AlbumArtist}/{Album}/[{Disc}-][{Track} - ][{TrackArtist} - ]{Title}` (the artist is only in the name on compilations); file names only at first, folders from the pattern on request; free choice of target: in the source folder, move or copy into a target folder; with preview, conflicts and undo (also after a restart; what did not go back, for example because a player had the file open, another click catches up on); `cover.jpg` and other images move along, empty folders disappear |
| **Convert** | Own folder and file selection like Rename; to Opus, AAC (.m4a), MP3, FLAC or WAV, several files at once; tags and covers come along. Target right on the page: subfolder per format, next to the source, own folder or replace the source (old file to the recycle bin; on USB sticks and network drives, which have none, it asks clearly first). Progress with count, music length, time left, finishing time, speed and running files, in the taskbar too. Also MP3 and AAC to any format if a device needs it. Size estimated up front, savings shown afterwards; optionally even out volume (-16 LUFS, for devices without ReplayGain) |
| **Quality guard** | By default lossy files are not compressed again and not bloated to FLAC or WAV (a switch allows it); a container change copies the audio unchanged |
| **Settings** | Quality per format, target (subfolder, next to the source or own folder), cover size, theme light, dark or like Windows, language German, English or like Windows; which ffmpeg (automatic, built-in or own folder, found versions to choose from) and updating or rolling back the built-in one; all settings can be backed up to a file and restored |
| **Progress** | Everything that takes longer (converting, auto-tagging, fetching covers, saving, renaming, undo, updates) shows a card with percent, bar, status, time left, “done around”, speed, what is being worked on, and Cancel; on every page, several jobs stacked, also in the taskbar and notification area. Other writes wait until the running one is done |
| **Startup and notification area** | Start with Windows (optionally in the notification area only), icon next to the clock with status and menu, minimize and close to the notification area |
| **Updates** | Checks GitHub for a new version at startup and every 6 hours: only on request, with a notice, or installs automatically as soon as nothing is converting. Shows what’s new beforehand, and every earlier version can be expanded in the program. Installs only when the SHA-256 checksum matches and is signed with the Gimbo key (since 1.2.0) |

## You can rely on this

- **The source is kept.** Converting always writes a new file, first to a temporary file and then into place.
- **No quality wasted:** MP3 to Opus and the like is off at first, because every extra compression costs; for devices that only play one format there is a switch.
- **Renaming can be undone**, the last one even after a restart.
- **Tags are written via a copy:** if the stick is full or pulled out, the original file stays intact.
- **One job at a time:** while converting, saving or renaming, other write jobs wait instead of touching the same files at once.
- **Free and without an account:** Apple's iTunes search and Deezer need neither an account nor a key. Only the search terms are sent, no files.

## Screenshots

<table>
<tr>
<td width="50%"><img src="docs/screenshots/en/suchen.png" alt="Search online"><br><sub><b>Search online and assign</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/pruefen.png" alt="Review changes"><br><sub><b>Review first, then write</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/umbenennen.png" alt="Rename"><br><sub><b>Rename with preview</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/konvertieren.png" alt="Convert"><br><sub><b>Convert</b></sub></td>
</tr>
<tr>
<td><img src="docs/screenshots/en/einstellungen.png" alt="Settings"><br><sub><b>Settings</b></sub></td>
<td><img src="docs/screenshots/en/bibliothek-hell.png" alt="Light theme"><br><sub><b>Light theme</b></sub></td>
</tr>
</table>

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Audioman"></p>

## License and legal

- **License:** Gimbo Audioman is licensed under the [MIT License](LICENSE). Use, modify and share it as long as the copyright notice is kept. The software is provided without warranty.
- **Third parties:** The download contains unmodified FFmpeg program files (GPL-3.0) and TagLib# (LGPL-2.1). License texts and all other components are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
- **Privacy:** No telemetry, no account. The program only connects to GitHub (update check, ffmpeg update on request) and, at the push of a button (or when tagging automatically), to Apple's iTunes search and Deezer, for lyrics to LRCLIB.
- **Use:** Only use Gimbo Audioman for music you lawfully own. Covers may be protected by copyright.

## Building

```powershell
dotnet publish app/src/GimboAudioman.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish
```

Requires the .NET 10 SDK. Result: `publish\GimboAudioman.exe` (the release renames it to `Gimbo Audioman.exe`). ffmpeg is only embedded in the release; your own build uses an installed ffmpeg (`PATH` or `FFMPEG_DIR`). Settings live in `%APPDATA%\GimboAudioman`.

---

<div align="center"><sub>Made by <a href="https://github.com/Hiarni">Hiarni</a> · <a href="LICENSE">MIT License</a></sub></div>
