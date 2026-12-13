<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="CHANGELOG.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="72" alt="Gimbo Audioman">

# Changelog

**Everything new in Gimbo Audioman, newest version first.**

[Download](../../releases/latest) · [README](README.en.md)

</div>

## 0.1.3

- Third source for tags and covers: Apple's iTunes search (free, no account), with clean label data and covers up to 3000 px; “Find album” asks MusicBrainz, iTunes and Deezer at once, automatic tagging uses them in turn
- Rename with templates: six built-in ones (such as “Flat for USB stick and car” or “By genre”) and your own, which can be saved, changed, renamed and deleted
- Free choice of target everywhere: rename in the source folder or move or copy into a target folder; convert with the target chosen right on the page and new “Replace the source” (the old file goes to the recycle bin, on errors it stays)
- Detailed progress when converting: count, music length, percent, elapsed time, time left, finishing time, speed and which files are running, in the taskbar too; automatic tagging and the ffmpeg update also show time left and finishing time

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-4.svg" alt="4 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Online_search-0EA5E9?style=flat-square" alt="Online search"></picture> | The online search found nothing anymore: Deezer's field search currently returns no matches; now the free search steps in, matches are sorted by fit |
| <picture><img src="https://img.shields.io/badge/Online_search-0EA5E9?style=flat-square" alt="Online search"></picture> | When MusicBrainz was busy, every album waited again; now MusicBrainz pauses for two minutes and the other sources take over at once |
| <picture><img src="https://img.shields.io/badge/Layout-F59E0B?style=flat-square" alt="Layout"></picture> | With a small window the options squeezed the file list on Rename and Convert to nothing; now the page scrolls and the list keeps its room |
| <picture><img src="https://img.shields.io/badge/Settings-64748B?style=flat-square" alt="Settings"></picture> | The “Search again” button on the ffmpeg tab sat crooked next to the heading; now its own row with an explanation |

</details>

## 0.1.2

- Review first, then write: save, “Apply”, fetch cover, own image, remove cover and automatic tagging show each field before → after per file first (cover as an image), every change can be unticked; afterwards a message with the number of changes
- Rename, undo and convert ask first and say what will happen
- ffmpeg like in the Converter: automatically the newest complete version, always the built-in one or an own folder; versions found on the PC to choose from; the built-in one can be updated and rolled back
- Online search matches with source (MusicBrainz or Deezer) and how well they fit

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-7.svg" alt="7 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Startup-8B5CF6?style=flat-square" alt="Startup"></picture> | At startup the last loaded folders and files came back; now Gimbo starts empty (reopening can be switched on) |
| <picture><img src="https://img.shields.io/badge/Library-3B82F6?style=flat-square" alt="Library"></picture> | The tag pane on the right could not scroll, lower fields and matches were out of reach |
| <picture><img src="https://img.shields.io/badge/Layout-F59E0B?style=flat-square" alt="Layout"></picture> | With a small window lists, counts and buttons at the bottom were cut off (Rename, Convert); the pages now fit the window height |
| <picture><img src="https://img.shields.io/badge/Design-EC4899?style=flat-square" alt="Design"></picture> | In the settings (“Data and info”) text stayed black after switching to the dark theme |
| <picture><img src="https://img.shields.io/badge/Library-3B82F6?style=flat-square" alt="Library"></picture> | The selected online match had a glaring background and was hard to read |
| <picture><img src="https://img.shields.io/badge/Library-3B82F6?style=flat-square" alt="Library"></picture> | The summary above the list was cut off next to the buttons |
| <picture><img src="https://img.shields.io/badge/Settings-64748B?style=flat-square" alt="Settings"></picture> | Discard and saving without changes gave no feedback |

</details>

## 0.1.1

- Tag automatically with one button for the whole library, including single tracks without an album; Deezer as a second free source without an account when MusicBrainz finds nothing or is busy
- Convert: switch “Also convert lossy sources”, e.g. for devices that only play one format
- Rename only changes the file names at first, folders from the pattern on request; new placeholder {TrackArtist} for compilations
- Mark files with a tick in Library, Rename and Convert, with all/none and a counter: only marked files are renamed, converted or tagged automatically; “Tag marked automatically” also right on Rename and Convert, then the pages plan with the new tags
- At startup the last loaded folders and files come back, the sidebar stays open or closed like last time

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-5.svg" alt="5 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Design-EC4899?style=flat-square" alt="Design"></picture> | Text without its own colour stayed black after switching to the dark theme (Rename, Convert) |
| <picture><img src="https://img.shields.io/badge/Online-3B82F6?style=flat-square" alt="Online"></picture> | When MusicBrainz was busy (error 503) the lookup stopped; now it waits longer and Deezer steps in |
| <picture><img src="https://img.shields.io/badge/Cover-F59E0B?style=flat-square" alt="Cover"></picture> | “Fetch cover” only worked with a MusicBrainz ID; now also via album or title on Deezer |
| <picture><img src="https://img.shields.io/badge/Rename-10B981?style=flat-square" alt="Rename"></picture> | On compilations the artist was missing from the new file name |
| <picture><img src="https://img.shields.io/badge/Settings-64748B?style=flat-square" alt="Settings"></picture> | The ffmpeg card now shows whether the built-in ffmpeg or one from the PC is used |

</details>

## 0.1.0

- First version: library for MP3, AAC/M4A, FLAC, WAV, Opus, OGG and more, with quality display and search
- Edit tags for one or many files, search an album on MusicBrainz and apply it, covers from the Cover Art Archive (free, no account); automatically if wanted, only for clear matches
- Rename by pattern with preview and undo, images move along; Rename and Convert with their own folder and file selection
- Convert to Opus, AAC, MP3, FLAC and WAV with tags and covers; lossy sources are not compressed again
- Settings in tabs, light and dark theme, back up and restore settings, updates from GitHub (manual, notify or automatic)
- Start with Windows, notification area icon, minimize and close to the notification area
