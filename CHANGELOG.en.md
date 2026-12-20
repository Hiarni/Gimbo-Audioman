<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="CHANGELOG.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="72" alt="Gimbo Audioman">

# Changelog

**Everything new in Gimbo Audioman, newest version first.**

[Download](../../releases/latest) · [README](README.en.md)

</div>

## 1.3.2

- Normalize loudness writes the value Opus players actually read for Opus files (R128_TRACK_GAIN as the Opus standard says)

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-4.svg" alt="4 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | “Replace source” no longer freezes the window for minutes with many files; old files go to the recycle bin in the background |
| <picture><img src="https://img.shields.io/badge/Tools-14B8A6?style=flat-square" alt="Tools"></picture> | Normalize loudness only measures formats that can carry ReplayGain; WMA, APE and WavPack are named instead of measured first and then refused |
| <picture><img src="https://img.shields.io/badge/Rename-EC4899?style=flat-square" alt="Rename"></picture> | “Undo” is saved safely; if that fails, a message says so instead of it vanishing silently |
| <picture><img src="https://img.shields.io/badge/Search_window-F59E0B?style=flat-square" alt="Search window"></picture> | After a second search with no matches the spinner kept turning and nothing could be picked |

</details>

## 1.3.1

- New icon without the small G, in the program, the taskbar, the setup and the README

## 1.3.0

- Changelog built in: Settings → General shows every version under “What’s new” to expand, even offline; a found update shows what’s new before updating

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-1.svg" alt="1 bug fix – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | The update notice pointed to “Settings → Data and info”; the update is under “General → Updates” |

</details>

## 1.2.0

- Updates are now signed: Gimbo Audioman installs an update only when its checksum is signed with the Gimbo key. A hijacked GitHub account alone can no longer ship a fake update

## 1.1.2

- Undo after renaming catches up on files that did not go back the first time (for example because a player had them open)
- More reviews of the whole program: 8 bugs fixed, including “Replace source” when converting and input in number fields

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-8.svg" alt="8 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | A file with broken tags stopped converting; with “Replace source” all old files then stayed |
| <picture><img src="https://img.shields.io/badge/Rename-EC4899?style=flat-square" alt="Rename"></picture> | Undo forgot files that did not go back (e.g. open in a player); they are now remembered |
| <picture><img src="https://img.shields.io/badge/Rename-EC4899?style=flat-square" alt="Rename"></picture> | A run that renamed nothing wiped the undo of the run before |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | An exact album match comes before similar ones (“Greatest Hits” before “Greatest Hits II”), also when fetching covers |
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | Text in year, track or disc (such as “2024-05-01” or “3/12”) cleared the field; now a hint appears |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Reloading while saving could make a file report “not saved” |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Playlist .m3u: a warning when names have characters older devices cannot read (such as “Dvořák”) |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Playlist: the suggested file name is always valid, also for albums like “Live: Tokyo” |

</details>

## 1.1.1

- Windows → “Apps” shows the right version after an update from within the program (important for winget)
- Deep review of the whole program: 14 bugs fixed, including the automatic update and “Replace source” on USB sticks

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-14.svg" alt="14 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | “Replace source” on a USB stick or network drive: there is no recycle bin there, the question now clearly says “delete permanently” |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Playlist “for older devices” (.m3u) in the old Windows encoding, so names with umlauts are found |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Half-finished files from converting showed up in the library on reload; leftovers after a crash are cleaned up |
| <picture><img src="https://img.shields.io/badge/Tools-14B8A6?style=flat-square" alt="Tools"></picture> | Silent tracks: no more ReplayGain of +52 dB, they are left out and named |
| <picture><img src="https://img.shields.io/badge/Tools-14B8A6?style=flat-square" alt="Tools"></picture> | Lyrics: an instrumental version of the same length no longer ends the search |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | Automatic update failed with an error after every job; it now also waits while a dialog is open |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | “Restore settings” waits for running saves or renames instead of cutting them off with the restart |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | Automatic tagging: a timeout while fetching the cover discarded the album already found |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | After saving many files the interface hung; files are now re-read in the background |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | Reopen last: a drive unplugged at startup disappeared from the list for good |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Thumbnails per album instead of per file: large libraries need hundreds of MB less memory |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Loading from the library and automatic tagging much faster with very many tracks |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | Settings were not saved when Windows shut down before the window was ever opened (start in the notification area) |
| <picture><img src="https://img.shields.io/badge/Search_window-F59E0B?style=flat-square" alt="Search window"></picture> | The loading circle disappeared while the first album was still loading |

</details>

## 1.1.0

- Library: cover in every row, year and genre as optional columns, sort by clicking a column header
- Filters “Incomplete”, “No cover”, “Lossy” and “Duplicates” with counts; duplicates show the best quality of each song first
- Tools with the review window: tags from file names, edit text (capitalisation, replace, spaces, “feat.”), lyrics from LRCLIB, even out volume with ReplayGain
- Playlist as M3U for USB stick and car radio, preview with one click on the cover
- Convert: size estimated up front and savings afterwards; “Even out volume” (EBU R128) for devices without ReplayGain
- Rename highlights the changed part and hides unchanged ones on request
- Drop area when dragging in, empty library with recently opened folders, short jobs with a slim progress card
- One job at a time: while converting, saving, renaming, tagging or updating, other write jobs wait with a notice instead of touching the same files at once
- Updates install only when nothing is running; exiting asks about every running job and waits while saving or renaming
- Library: F5 reloads, Ctrl+S saves the tags
- Calmer convert list: files to convert in the accent colour, intentionally skipped ones grey, yellow only for “target exists”

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-17.svg" alt="17 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | Crash when a source was moved or deleted while converting (also when starting again after “Replace source”) |
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | Two sources with the same target (Song.flac and Song.wav) wrote into the same temp file at once; now a temp file each and the second marked “target exists” |
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | After cancelling, temp files were left behind and showed up as tracks on the next load |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | A single timeout aborted “Tag automatically” entirely and said “cancelled”; now the album counts as open and it continues |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | Without title tags, tagging assigned by alphabetical order even when the file names said otherwise; now the name decides, order only for “Track01” etc. |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | Short titles (“Love”) beat longer ones (“Love Song”) in the assignment |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | “Fetch cover” used the selection clicked during the search instead of the searched tracks |
| <picture><img src="https://img.shields.io/badge/Search_window-F59E0B?style=flat-square" alt="Search window"></picture> | Enter in the search window restarted the search and wiped the hand-picked assignment |
| <picture><img src="https://img.shields.io/badge/Search_window-F59E0B?style=flat-square" alt="Search window"></picture> | Search window crashed on small or highly scaled screens |
| <picture><img src="https://img.shields.io/badge/Search_window-F59E0B?style=flat-square" alt="Search window"></picture> | Assignment rows jumped with longer notes; “nothing found” now coloured, plus “For 5 marked tracks” |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | After tagging, rows stayed grey italic and “unreadable” stale |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | One damaged file could abort loading a whole folder |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Returning to the library lost unsaved input, large selections stuttered |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | Progress cards stayed forever after errors while saving or renaming; unexpected errors no longer close the program silently |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | A broken settings file (null lists) crashed every start; program update only with a checksum |
| <picture><img src="https://img.shields.io/badge/Rename-EC4899?style=flat-square" alt="Rename"></picture> | {CD} gave “0-” without a disc number; page paths were not remembered after renaming; text ran under the buttons; mixed placeholders in English |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | Tags are written via a copy: a full or pulled-out stick no longer damages the file |

</details>

## 1.0.2

- Light theme with more contrast: cool grey ground instead of Mica, solid white cards, visible borders around cards, fields and buttons, stronger text
- New progress card for everything that takes a while (converting, tagging automatically, fetching covers, saving, renaming, undo, updates): large percentage, bar, count, elapsed time, time left, “done around”, speed or hits, what is running now, and cancel
- The card shows on every page, several jobs stack; the taskbar and the notification area show the progress too

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-3.svg" alt="3 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Layout-F59E0B?style=flat-square" alt="Layout"></picture> | In the light theme cards, input fields and button borders blurred into an almost equally light ground |
| <picture><img src="https://img.shields.io/badge/Progress-0EA5E9?style=flat-square" alt="Progress"></picture> | Saving, renaming and undo ran without any display with many files |
| <picture><img src="https://img.shields.io/badge/Progress-0EA5E9?style=flat-square" alt="Progress"></picture> | “Cancel” appeared twice (header and bottom); now once on the card, with “Cancelling …” until it stops |

</details>

## 1.0.1

- “Search online” and “Review changes” open large, can be maximized and remember their size; in the review window the columns grow with the window
- “Fetch cover” shows its progress (count, time left, found so far, current search), can be cancelled and asks Deezer first (fast), then iTunes; an album that cannot be reached no longer holds up the rest
- “Search online” with several albums or single tracks offers “Tag automatically”, which looks them all up at once
- Updates in one place: how to update and “Check for an update now” are together under General

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-4.svg" alt="4 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Online_search-0EA5E9?style=flat-square" alt="Online search"></picture> | “Fetch cover” ran for minutes without any sign with many tracks, the button stayed grey and nothing came; now with progress and cancel |
| <picture><img src="https://img.shields.io/badge/Online_search-0EA5E9?style=flat-square" alt="Online search"></picture> | Online lookups and loading the cover after a search showed nothing; now a spinner in the header and a notice |
| <picture><img src="https://img.shields.io/badge/Layout-F59E0B?style=flat-square" alt="Layout"></picture> | The search and review windows opened too small and forgot their size |
| <picture><img src="https://img.shields.io/badge/Settings-64748B?style=flat-square" alt="Settings"></picture> | Update appeared twice in the settings (General and Data and info) |

</details>

## 1.0.0

- MusicBrainz and the Cover Art Archive are gone because they were often busy: tags and covers now come from iTunes (Apple) and Deezer, both free and without an account, faster and more reliable
- “Search online” window of its own: on the left the matches with cover, source and fit, on the right the album with cover, details and track list; each file gets its track by choice, differences in length or title and double assignments are marked, only then comes the review window
- New tag pane: wider and resizable with the divider (remembered), two columns, new fields for track and disc count, composer and comment; changed fields in the accent color with a counter, format, bits, kHz, kbit/s, length and size of the selection at a glance
- Covers for every device: exactly one front cover as standard JPEG (baseline, RGB) in a size of your choice, new default 600 × 600 that older car stereos show too; MP3 tags as ID3v2.3; applies to fetched and own images and when converting

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-6.svg" alt="6 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Online_search-0EA5E9?style=flat-square" alt="Online search"></picture> | The online search matches were crammed into the narrow tag pane and showed neither cover nor track list; now in a window of their own |
| <picture><img src="https://img.shields.io/badge/Online_search-0EA5E9?style=flat-square" alt="Online search"></picture> | Without an album the title search on iTunes and Deezer found matches without a score; now with fit, best first |
| <picture><img src="https://img.shields.io/badge/Covers-A855F7?style=flat-square" alt="Covers"></picture> | PNG, progressive or very large covers were not shown by some car stereos, players and TVs; they are now embedded as standard JPEG |
| <picture><img src="https://img.shields.io/badge/Covers-A855F7?style=flat-square" alt="Covers"></picture> | Converting took along every image of a file (such as the back), some devices then showed the wrong one; now only the front cover |
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | MP3 tags were written as ID3v2.4, which older devices and Windows Explorer partly cannot read; now ID3v2.3 |
| <picture><img src="https://img.shields.io/badge/Layout-F59E0B?style=flat-square" alt="Layout"></picture> | Save and Discard were active even without a change; now only once a field has changed |

</details>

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
