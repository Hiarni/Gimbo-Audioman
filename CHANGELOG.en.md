<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="CHANGELOG.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="72" alt="Gimbo Audioman">

# Changelog

**Everything new in Gimbo Audioman, newest version first.**

[Download](../../releases/latest) · [README](README.en.md)

</div>

## 1.5.1

- Renaming now also swaps mixed-up names, for example when 01 and 02 are reversed

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-2.svg" alt="2 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Rename-EC4899?style=flat-square" alt="Rename"></picture> | Swapped names (01 and 02) and name chains are renamed instead of being left as “target taken” |
| <picture><img src="https://img.shields.io/badge/Settings-64748B?style=flat-square" alt="Settings"></picture> | Restoring works even if the stick with the backup is unplugged during the questions |

</details>

## 1.5.0

- New “Warm” theme: light background in linen and brown, also for dialogs, notices and the notification area card
- Themes are now Automatic, Light, Warm and Dark; “Automatic” used to be “Like Windows”

## 1.4.1

- Typed tags are no longer lost when signing out of Windows or reloading without the drive
- Exiting asks when something still waits for you and never stops in the middle of writing
- Search and filters stay fast even with thousands of tracks selected

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-14.svg" alt="14 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | When signing out of or shutting down Windows, the app asks about typed tags |
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | Reloading with F5 keeps typed tags when the drive cannot be reached |
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | “Discard” only takes effect once the next step really happens |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | Exiting asks first when found tags or a measured loudness have not been written yet |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | Exiting also waits when writing only starts while the question is open |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | “Save” on exit also works while a job is still running |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Search and filters no longer take several seconds with thousands of tracks selected |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | F5 in the “Duplicates” filter keeps the selection |
| <picture><img src="https://img.shields.io/badge/Start-8B5CF6?style=flat-square" alt="Start"></picture> | The figures show all matching tracks, even after an earlier search |
| <picture><img src="https://img.shields.io/badge/Start-8B5CF6?style=flat-square" alt="Start"></picture> | “Tag automatically” takes all tracks, not just previously selected ones |
| <picture><img src="https://img.shields.io/badge/Settings-64748B?style=flat-square" alt="Settings"></picture> | A cancelled restore is no longer applied at the next start |
| <picture><img src="https://img.shields.io/badge/Updates-3B82F6?style=flat-square" alt="Updates"></picture> | The update notice is no longer lost when it could not be seen |
| <picture><img src="https://img.shields.io/badge/Interface-F59E0B?style=flat-square" alt="Interface"></picture> | Tooltips and menus have crisp text |
| <picture><img src="https://img.shields.io/badge/Interface-F59E0B?style=flat-square" alt="Interface"></picture> | The progress tooltip says “Running for …” again instead of just a time |

</details>

## 1.4.0

- New interface, dark and light
- Start page: how complete the library is, what is missing, recently opened folders
- Sidebar with labels or icons only
- Notification area: a click shows a card with the status, a double click opens the window
- Own notices when a run is done or an update is available (can be turned off)

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-28.svg" alt="28 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Updates-3B82F6?style=flat-square" alt="Updates"></picture> | Updates from within the program work again, so far every new version was rejected |
| <picture><img src="https://img.shields.io/badge/Updates-3B82F6?style=flat-square" alt="Updates"></picture> | A stalled download no longer blocks the program and can be cancelled |
| <picture><img src="https://img.shields.io/badge/Updates-3B82F6?style=flat-square" alt="Updates"></picture> | The automatic update waits for unsaved tags; if the new version does not start, the current one stays |
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | Damaged and cut-off sources are detected, “Replace source” keeps them |
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | “Replace source” leaves music videos alone instead of keeping only their sound |
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | “Even out volume” also works for sources above 48 kHz (MP3) and 96 kHz (AAC) |
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | Sort names and ReplayGain are kept when converting |
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | A second “Convert” only does the rest; switches changed meanwhile apply afterwards |
| <picture><img src="https://img.shields.io/badge/Rename-EC4899?style=flat-square" alt="Rename"></picture> | Undo deletes a copy only if its source still exists and the copy has not been changed since |
| <picture><img src="https://img.shields.io/badge/Rename-EC4899?style=flat-square" alt="Rename"></picture> | Undo waits for unplugged drives and also works after a crash in the middle of renaming |
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | Typed tags are no longer lost when changing rows, loading or exiting, the program asks first |
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | If saving breaks off while the file is swapped, the track is kept |
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | Saving also works while the track is playing |
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | The number of tracks or discs can be saved without a number |
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | The review window shows that lyrics already exist |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | The filters “Incomplete”, “No cover” and “Lossy” work right away |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | F5 reloads all added folders instead of only the first and keeps the selection and typed tags |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Folders on unplugged drives stay remembered |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Slow drives no longer freeze the window |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | “Tag automatically” also compares lengths and prefers the studio over the live version |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | Albums with the same name are no longer mixed up; if Deezer has no image, it comes from iTunes |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | An error from Deezer no longer stops the search |
| <picture><img src="https://img.shields.io/badge/Tools-14B8A6?style=flat-square" alt="Tools"></picture> | ReplayGain is written to .aac files too |
| <picture><img src="https://img.shields.io/badge/Interface-F59E0B?style=flat-square" alt="Interface"></picture> | Folders can be dropped over text boxes too, F5 works right after switching pages |
| <picture><img src="https://img.shields.io/badge/Interface-F59E0B?style=flat-square" alt="Interface"></picture> | The mouse wheel scrolls the page on when the list ends |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | A backup from another PC no longer sets a foreign ffmpeg folder |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | C:\ffmpeg is no longer used unasked, choose your own folder in the settings |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | Uninstalling also removes the unpacked ffmpeg (over 100 MB) |

</details>

## 1.3.2

- Normalize loudness writes R128_TRACK_GAIN for Opus, the value Opus players read

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-4.svg" alt="4 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | “Replace source” no longer freezes the window with many files |
| <picture><img src="https://img.shields.io/badge/Tools-14B8A6?style=flat-square" alt="Tools"></picture> | Normalize loudness only measures formats that can carry ReplayGain |
| <picture><img src="https://img.shields.io/badge/Rename-EC4899?style=flat-square" alt="Rename"></picture> | “Undo” is saved safely, a failure is reported |
| <picture><img src="https://img.shields.io/badge/Search_window-F59E0B?style=flat-square" alt="Search window"></picture> | After a search with no matches the spinner kept turning |

</details>

## 1.3.1

- New icon without the small G

## 1.3.0

- Changelog built in (Settings → General), also offline
- A found update shows what’s new before installing

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-1.svg" alt="1 bug fix – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | The update notice points to “General → Updates” |

</details>

## 1.2.0

- Updates install only with a valid signature of the Gimbo key

## 1.1.2

- Undo catches up on files that did not go back the first time
- 8 bugs fixed, including “Replace source” and number fields

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-8.svg" alt="8 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | A file with broken tags no longer stops converting |
| <picture><img src="https://img.shields.io/badge/Rename-EC4899?style=flat-square" alt="Rename"></picture> | Undo remembers files that did not go back |
| <picture><img src="https://img.shields.io/badge/Rename-EC4899?style=flat-square" alt="Rename"></picture> | A run that renamed nothing wiped the undo of the run before |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | An exact album match comes before similar ones |
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | Text in year, track or disc no longer clears the field, a hint appears |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Reloading while saving could make a file report “not saved” |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Playlist .m3u warns about characters older devices cannot read |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Playlist: the suggested file name is always valid, also for albums like “Live: Tokyo” |

</details>

## 1.1.1

- “Apps” shows the right version after an update
- 14 bugs fixed, including the automatic update and “Replace source” on USB sticks

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-14.svg" alt="14 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | “Replace source” without a recycle bin (USB stick, network drive) asks clearly first |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Playlist “for older devices” (.m3u) in the old Windows encoding, so names with umlauts are found |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Half-finished files from converting no longer show up in the library |
| <picture><img src="https://img.shields.io/badge/Tools-14B8A6?style=flat-square" alt="Tools"></picture> | Silent tracks: no more ReplayGain of +52 dB, they are left out and named |
| <picture><img src="https://img.shields.io/badge/Tools-14B8A6?style=flat-square" alt="Tools"></picture> | Lyrics: an instrumental version of the same length no longer ends the search |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | The automatic update no longer fails after every job |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | “Restore settings” waits for running saves or renames |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | Automatic tagging: a timeout while fetching the cover discarded the album already found |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | After saving many files the interface hung; files are now re-read in the background |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | Reopen last: a drive unplugged at startup disappeared from the list for good |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Large libraries need much less memory (thumbnails per album) |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Loading from the library and automatic tagging much faster with very many tracks |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | Settings are no longer lost at shutdown when the window was never opened |
| <picture><img src="https://img.shields.io/badge/Search_window-F59E0B?style=flat-square" alt="Search window"></picture> | The loading circle disappeared while the first album was still loading |

</details>

## 1.1.0

- Library: cover per row, year and genre columns, sorting, F5 and Ctrl+S
- Filters “Incomplete”, “No cover”, “Lossy” and “Duplicates”
- Tools: tags from file names, edit text, lyrics, ReplayGain, playlist, preview
- Convert estimates the size up front and evens out volume on request; Rename highlights changes
- One job at a time; updates and exit wait for running jobs

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-17.svg" alt="17 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | No crash when a source is moved or deleted while converting |
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | Two sources with the same target no longer overwrite each other |
| <picture><img src="https://img.shields.io/badge/Convert-0EA5E9?style=flat-square" alt="Convert"></picture> | No temp files are left behind after cancelling |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | A single timeout no longer aborts “Tag automatically” |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | Without title tags the file name decides the assignment, not the order |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | Short titles (“Love”) beat longer ones (“Love Song”) in the assignment |
| <picture><img src="https://img.shields.io/badge/Online_search-8B5CF6?style=flat-square" alt="Online search"></picture> | “Fetch cover” used the selection clicked during the search instead of the searched tracks |
| <picture><img src="https://img.shields.io/badge/Search_window-F59E0B?style=flat-square" alt="Search window"></picture> | Enter in the search window restarted the search and wiped the hand-picked assignment |
| <picture><img src="https://img.shields.io/badge/Search_window-F59E0B?style=flat-square" alt="Search window"></picture> | Search window crashed on small or highly scaled screens |
| <picture><img src="https://img.shields.io/badge/Search_window-F59E0B?style=flat-square" alt="Search window"></picture> | Assignment rows no longer jump with longer notes |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | After tagging, rows stayed grey italic and “unreadable” stale |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | One damaged file could abort loading a whole folder |
| <picture><img src="https://img.shields.io/badge/Library-10B981?style=flat-square" alt="Library"></picture> | Returning to the library lost unsaved input, large selections stuttered |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | Progress cards no longer stay after errors, unexpected errors no longer close the program silently |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | A broken settings file no longer crashes the start; updates only with a checksum |
| <picture><img src="https://img.shields.io/badge/Rename-EC4899?style=flat-square" alt="Rename"></picture> | {CD} no longer gives “0-” without a disc number, plus smaller rename fixes |
| <picture><img src="https://img.shields.io/badge/Program-64748B?style=flat-square" alt="Program"></picture> | Tags are written via a copy: a full or pulled-out stick no longer damages the file |

</details>

## 1.0.2

- Light theme with more contrast
- New progress card for every longer job, on every page and in the taskbar

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-3.svg" alt="3 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Layout-F59E0B?style=flat-square" alt="Layout"></picture> | In the light theme cards, fields and buttons stand out from the ground |
| <picture><img src="https://img.shields.io/badge/Progress-0EA5E9?style=flat-square" alt="Progress"></picture> | Saving, renaming and undo ran without any display with many files |
| <picture><img src="https://img.shields.io/badge/Progress-0EA5E9?style=flat-square" alt="Progress"></picture> | “Cancel” now appears once, on the card |

</details>

## 1.0.1

- Search and review windows open large and remember their size
- “Fetch cover” with progress and cancel
- Update settings in one place under General

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-4.svg" alt="4 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Online_search-0EA5E9?style=flat-square" alt="Online search"></picture> | “Fetch cover” with many tracks shows progress and can be cancelled |
| <picture><img src="https://img.shields.io/badge/Online_search-0EA5E9?style=flat-square" alt="Online search"></picture> | Online lookups show a spinner |
| <picture><img src="https://img.shields.io/badge/Layout-F59E0B?style=flat-square" alt="Layout"></picture> | The search and review windows opened too small and forgot their size |
| <picture><img src="https://img.shields.io/badge/Settings-64748B?style=flat-square" alt="Settings"></picture> | Update appeared twice in the settings (General and Data and info) |

</details>

## 1.0.0

- Tags and covers from iTunes and Deezer instead of MusicBrainz, free and without an account
- “Search online” window with matches, track list and assignment per file
- Larger, resizable tag pane with new fields
- Covers as standard JPEG (600 × 600) and MP3 tags as ID3v2.3, so every device shows them

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-6.svg" alt="6 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Online_search-0EA5E9?style=flat-square" alt="Online search"></picture> | Online search matches are in their own window instead of the narrow tag pane |
| <picture><img src="https://img.shields.io/badge/Online_search-0EA5E9?style=flat-square" alt="Online search"></picture> | The title search without an album sorts by fit |
| <picture><img src="https://img.shields.io/badge/Covers-A855F7?style=flat-square" alt="Covers"></picture> | Covers are embedded as standard JPEG that car stereos show too |
| <picture><img src="https://img.shields.io/badge/Covers-A855F7?style=flat-square" alt="Covers"></picture> | Converting takes along only the front cover, not the back |
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | MP3 tags as ID3v2.3, which older devices and Explorer read too |
| <picture><img src="https://img.shields.io/badge/Layout-F59E0B?style=flat-square" alt="Layout"></picture> | Save and Discard were active even without a change; now only once a field has changed |

</details>

## 0.1.3

- iTunes as a further source for tags and covers
- Rename with built-in and own templates
- Free choice of target everywhere, including “Replace source” when converting
- Detailed progress when converting, with time left and finishing time

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-4.svg" alt="4 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Online_search-0EA5E9?style=flat-square" alt="Online search"></picture> | The online search finds matches again, sorted by fit |
| <picture><img src="https://img.shields.io/badge/Online_search-0EA5E9?style=flat-square" alt="Online search"></picture> | When MusicBrainz is busy, the other sources take over at once |
| <picture><img src="https://img.shields.io/badge/Layout-F59E0B?style=flat-square" alt="Layout"></picture> | With a small window the file list on Rename and Convert keeps its room |
| <picture><img src="https://img.shields.io/badge/Settings-64748B?style=flat-square" alt="Settings"></picture> | The “Search again” button on the ffmpeg tab sits in its own row |

</details>

## 0.1.2

- Review first, then write: every change visible beforehand and can be unticked
- Rename, undo and convert ask first
- Choice of ffmpeg (built-in, found or own folder), the built-in one can be updated
- Online search matches with source and fit

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-7.svg" alt="7 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Startup-8B5CF6?style=flat-square" alt="Startup"></picture> | Gimbo starts empty, reopening can be switched on |
| <picture><img src="https://img.shields.io/badge/Library-3B82F6?style=flat-square" alt="Library"></picture> | The tag pane on the right can scroll |
| <picture><img src="https://img.shields.io/badge/Layout-F59E0B?style=flat-square" alt="Layout"></picture> | With a small window nothing is cut off at the bottom anymore |
| <picture><img src="https://img.shields.io/badge/Design-EC4899?style=flat-square" alt="Design"></picture> | In the settings (“Data and info”) text stayed black after switching to the dark theme |
| <picture><img src="https://img.shields.io/badge/Library-3B82F6?style=flat-square" alt="Library"></picture> | The selected online match had a glaring background and was hard to read |
| <picture><img src="https://img.shields.io/badge/Library-3B82F6?style=flat-square" alt="Library"></picture> | The summary above the list was cut off next to the buttons |
| <picture><img src="https://img.shields.io/badge/Settings-64748B?style=flat-square" alt="Settings"></picture> | Discard and saving without changes gave no feedback |

</details>

## 0.1.1

- Tag the whole library automatically, Deezer as a second source
- Convert from lossy sources on request
- Rename only changes file names at first, new placeholder {TrackArtist}
- Mark files with a tick, in every list
- The sidebar stays open or closed like last time

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-en-5.svg" alt="5 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Design-EC4899?style=flat-square" alt="Design"></picture> | Text without its own colour stayed black after switching to the dark theme (Rename, Convert) |
| <picture><img src="https://img.shields.io/badge/Online-3B82F6?style=flat-square" alt="Online"></picture> | When MusicBrainz is busy, Deezer steps in |
| <picture><img src="https://img.shields.io/badge/Cover-F59E0B?style=flat-square" alt="Cover"></picture> | “Fetch cover” only worked with a MusicBrainz ID; now also via album or title on Deezer |
| <picture><img src="https://img.shields.io/badge/Rename-10B981?style=flat-square" alt="Rename"></picture> | On compilations the artist was missing from the new file name |
| <picture><img src="https://img.shields.io/badge/Settings-64748B?style=flat-square" alt="Settings"></picture> | The ffmpeg card now shows whether the built-in ffmpeg or one from the PC is used |

</details>

## 0.1.0

- First version: library with quality display and search, tags for one or many files
- Search albums on MusicBrainz, covers from the Cover Art Archive
- Rename by pattern with preview and undo, convert with tags and covers
- Light and dark theme, updates from GitHub, notification area and autostart
