# Third-party notices / Drittanbieter-Hinweise

Gimbo Audioman itself is licensed under the [MIT License](LICENSE). The release download also contains
the third-party software listed below, each under its own license.

Gimbo Audioman selbst steht unter der [MIT-Lizenz](LICENSE). Der Download im Release enthält zusätzlich
die folgende Software anderer Hersteller, jeweils unter deren eigener Lizenz.

---

## FFmpeg

- **Included / Enthalten:** `ffmpeg.exe`, `ffprobe.exe` and the shared FFmpeg libraries (`avcodec-*.dll`, `avformat-*.dll`,
  `avfilter-*.dll`, `avutil-*.dll`, `avdevice-*.dll`, `swscale-*.dll`, `swresample-*.dll`) from the unmodified
  **full shared builds by Gyan Doshi** ([gyan.dev](https://www.gyan.dev/ffmpeg/builds/), `ffmpeg-<version>-full_build-shared`),
  embedded in `Gimbo Audioman.exe` and unpacked to `%LOCALAPPDATA%\GimboAudioman\ffmpeg` on first use. `ffplay.exe` is not included.
  The exact version is shown in the app under Settings → Data and info.
- **License / Lizenz:** GNU General Public License, version 3 or later (the build is configured with `--enable-gpl --enable-version3`).
  Full text: [licenses/GPL-3.0.txt](licenses/GPL-3.0.txt) (also included in the release ZIP as `FFmpeg-GPL-3.0.txt`).
- **Libraries used by Gimbo Audioman / Von Gimbo Audioman genutzte Bibliotheken** (each under its own license / jeweils unter eigener Lizenz):

  | Library / Bibliothek | Used for / Wofür | License / Lizenz |
  |---|---|---|
  | [libopus](https://opus-codec.org/) | Opus | BSD-3-Clause |
  | [LAME](https://lame.sourceforge.io/) | MP3 | LGPL-2.0-or-later |
  | FFmpeg native AAC, FLAC, PCM | AAC, FLAC, WAV | part of FFmpeg / Teil von FFmpeg |

  The complete list of libraries, versions and licenses of each build is published at
  [gyan.dev/ffmpeg/builds](https://www.gyan.dev/ffmpeg/builds/) (and in `README.txt` of the build).
  Die vollständige Liste der Bibliotheken, Versionen und Lizenzen jedes Builds steht bei
  [gyan.dev/ffmpeg/builds](https://www.gyan.dev/ffmpeg/builds/) (und in der `README.txt` des Builds).
- **Copyright:** © the FFmpeg developers, see [ffmpeg.org](https://ffmpeg.org/). FFmpeg is a trademark of Fabrice Bellard.
- **Source code / Quellcode:** FFmpeg source releases are available at [ffmpeg.org/download.html](https://ffmpeg.org/download.html),
  build information and the sources of the libraries contained in the builds at
  [gyan.dev/ffmpeg/builds](https://www.gyan.dev/ffmpeg/builds/). On request, the author of Gimbo Audioman provides the
  corresponding source code of the included FFmpeg version for at least three years after the release.
- Gimbo Audioman runs FFmpeg as a separate program and does not link against it.
  Gimbo Audioman startet FFmpeg als eigenständiges Programm und bindet es nicht als Bibliothek ein.

## TagLib#

- **Version:** 2.3.0 (NuGet `TagLibSharp`) · [github.com/mono/taglib-sharp](https://github.com/mono/taglib-sharp)
- **License / Lizenz:** GNU Lesser General Public License, version 2.1 (LGPL-2.1). Reads and writes tags and covers.
  Liest und schreibt Tags und Cover.
- TagLib# is used unmodified as a separate library (`TaglibSharp.dll`, inside the single-file EXE). Its source code is available
  at the link above.

## WPF-UI

- **Version:** 4.3.0 · [github.com/lepoco/wpfui](https://github.com/lepoco/wpfui)
- **License / Lizenz:** MIT · Copyright (c) 2021-2025 Leszek Pomianowski and WPF UI Contributors
- Further notices of components contained in the package:
  [lepoco/wpfui ThirdPartyNotices.txt](https://github.com/lepoco/wpfui/blob/main/ThirdPartyNotices.txt)

## CommunityToolkit.Mvvm

- **Version:** 8.4.2 · [github.com/CommunityToolkit/dotnet](https://github.com/CommunityToolkit/dotnet)
- **License / Lizenz:** MIT · Copyright (c) .NET Foundation and Contributors

## Online data / Online-Daten

- **MusicBrainz:** tag data is fetched on request from the [MusicBrainz](https://musicbrainz.org/) web service. The core data is
  in the public domain (CC0), see [musicbrainz.org/doc/About/Data_License](https://musicbrainz.org/doc/About/Data_License).
  Tags kommen auf Anfrage vom MusicBrainz-Webdienst; die Kerndaten sind gemeinfrei (CC0).
- **Cover Art Archive:** covers are fetched on request from the [Cover Art Archive](https://coverartarchive.org/) (MusicBrainz and
  Internet Archive). The images are uploaded by users and may be protected by copyright; they are embedded only into the
  user's own files. Cover kommen auf Anfrage vom Cover Art Archive; die Bilder können urheberrechtlich geschützt sein und
  werden nur in die eigenen Dateien des Benutzers eingebettet.
- **Deezer:** when MusicBrainz has no match, track and album data and covers are fetched on request from the public
  [Deezer API](https://developers.deezer.com/api) (no account, no key). Covers may be protected by copyright and are embedded
  only into the user's own files. Fehlt ein Treffer bei MusicBrainz, kommen Titel-, Albumdaten und Cover auf Anfrage von der
  öffentlichen Deezer-Schnittstelle (ohne Konto und Schlüssel); Cover werden nur in die eigenen Dateien eingebettet.
