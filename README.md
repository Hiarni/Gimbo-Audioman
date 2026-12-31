<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="README.en.md">English</a>

<img src="docs/icon.png" width="112" alt="Gimbo Audioman">

# Gimbo Audioman

**Bringt Ordnung in Musiksammlungen: Tags, Cover, Dateinamen und Formate.**

MP3, AAC/M4A, FLAC, WAV, Opus, OGG und mehr · Tags und Cover von iTunes und Deezer, kostenlos und ohne Konto

![Version](https://img.shields.io/github/v/release/Hiarni/Gimbo-Audioman?label=Version&color=5b6cff)
![Windows](https://img.shields.io/badge/Windows-10%2F11-0078d4?logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHZpZXdCb3g9JzAgMCAyNCAyNCcgZmlsbD0nd2hpdGUnPjxwYXRoIGQ9J00zIDNoMThhMSAxIDAgMCAxIDEgMXYxMmExIDEgMCAwIDEtMSAxaC03djJoM3YySDd2LTJoM3YtMkgzYTEgMSAwIDAgMS0xLTFWNGExIDEgMCAwIDEgMS0xem0xIDJ2MTBoMTZWNXonLz48L3N2Zz4%3D&logoColor=white)
![.NET](https://img.shields.io/badge/.NET_10-WPF-512bd4?logo=dotnet&logoColor=white)
![Lizenz](https://img.shields.io/badge/Lizenz-MIT-f5a623)

[**Herunterladen**](../../releases/latest) · [**Alle Versionen**](../../releases) · [**Änderungen**](CHANGELOG.md)

<sub>Windows 10/11 (64 Bit) · Setup oder portable ZIP · ffmpeg eingebaut · Deutsch und Englisch</sub>

</div>

![Bibliothek](docs/screenshots/bibliothek.png)

## Schnellstart

1. [Setup oder ZIP](../../releases/latest) laden. Das Setup braucht keine Adminrechte, die ZIP läuft ohne Installation.
2. In der **Bibliothek** einen Musikordner öffnen oder Dateien hineinziehen.
3. **Automatisch taggen** oder **Online suchen**, die Änderungen prüfen und übernehmen.
4. Danach **Umbenennen** oder **Konvertieren**.

> SmartScreen-Warnung: *Weitere Informationen* → *Trotzdem ausführen*.

## Funktionen

| Bereich | Was es tut |
|---|---|
| **Start** | Wie vollständig die Bibliothek ist, was fehlt, zuletzt geöffnete Ordner |
| **Bibliothek** | Ordner einlesen, Qualität auf einen Blick, Suche, Sortieren, Filter (Unvollständig, Ohne Cover, Verlustbehaftet, Doppelte), Reinhören |
| **Tags und Cover** | Eine oder viele Dateien auf einmal; Cover als Standard-JPEG, das jedes Gerät zeigt |
| **Online suchen** | Album bei iTunes und Deezer finden und jeder Datei ihren Titel zuordnen |
| **Automatisch taggen** | Die ganze Bibliothek auf einmal, nur eindeutige Treffer |
| **Werkzeuge** | Tags aus Dateinamen, Text bearbeiten, Liedtexte, Lautstärke angleichen (ReplayGain), Wiedergabeliste |
| **Umbenennen** | Nach Muster oder Vorlage, mit Vorschau und Rückgängig; an Ort und Stelle, in einen Zielordner verschoben oder kopiert, Bilder kommen mit |
| **Konvertieren** | Nach Opus, AAC, MP3, FLAC oder WAV, mit Tags und Cover, auf Wunsch alles gleich laut; Ziel frei wählbar |
| **Infobereich** | Läuft auf Wunsch im Hintergrund, mit Karte zum Stand und Hinweis, wenn etwas fertig ist |
| **Einstellungen** | Hell, warm, dunkel oder automatisch wie Windows; Seitenleiste mit Namen oder nur mit Symbolen; alles in einer Datei sichern und wiederherstellen |
| **Updates** | Signiert und geprüft, auf Wunsch automatisch; Changelog eingebaut |

### Im Einzelnen

**Bibliothek**
- Cover in jeder Zeile, Spalten für Jahr und Genre zuschaltbar; ein Klick auf den Spaltenkopf sortiert.
- „Doppelte“ findet dasselbe Lied in mehreren Dateien und stellt die beste Qualität nach oben.
- Tasten: `Strg+A` markiert alles, `F5` liest neu ein, `Strg+S` speichert die Tags.

**Tags und Cover**
- Titel, Interpret, Albuminterpret, Album, Jahr, Genre, Titel- und CD-Nummer, Komponist und Kommentar.
- Cover online holen, ein eigenes Bild nehmen oder entfernen. Größe von 500 × 500 bis 1200 × 1200, voreingestellt sind 600 × 600.
- Auf Wunsch werden neue Ordner gleich nach dem Laden automatisch getaggt.

**Werkzeuge**
- **Text bearbeiten:** Groß- und Kleinschreibung, Suchen und Ersetzen, Leerzeichen aufräumen, „feat.“ vereinheitlichen.
- **Liedtexte** kommen von LRCLIB, auf Wunsch mit Zeitmarken zum Mitlaufen.
- **Wiedergabelisten** als `.m3u8` oder als `.m3u` für Autoradio und ältere Geräte.

**Umbenennen**
- Sechs fertige Vorlagen, eigene lassen sich speichern. Geändertes ist in der Vorschau hervorgehoben.
- Sind Namen vertauscht, etwa 01 und 02, tauscht Gimbo sie in einem Durchgang.
- Zuerst ändern sich nur Dateinamen; Ordner legt Gimbo erst an, wenn du es einschaltest.

**Konvertieren**
- Die Größe wird vorab geschätzt, ein Lauf zeigt Restzeit, Ende und Ersparnis, den Fortschritt auch in der Taskleiste.
- Mehrere Dateien gleichzeitig, Bitrate je Format einstellbar.
- ffmpeg ist eingebaut und lässt sich aktualisieren; ein eigenes geht auch.

**Programm**
- Startet auf Wunsch mit Windows, nur im Infobereich und mit den zuletzt geladenen Ordnern.
- Beenden und Abmelden fragen nach, solange Tags noch nicht gespeichert sind.
- Updates automatisch, nur mit Hinweis oder von Hand; vorher siehst du, was neu ist.

## Was geht, was nicht

- **Formate:** MP3, AAC/M4A, ALAC, FLAC, Opus, Ogg, WAV, AIFF, APE, WavPack und WMA. ReplayGain nur bei FLAC, Ogg, Opus, MP3, AAC und M4A.
- **Verlustbehaftet bleibt verlustbehaftet:** MP3 und AAC werden von sich aus nicht noch einmal komprimiert; ein Schalter erlaubt es für Geräte, die nur ein Format abspielen. FLAC aus MP3 bringt keine Qualität zurück.
- **Online:** Gefunden wird, was iTunes oder Deezer kennen. Eigene Sampler und seltene Aufnahmen bleiben offen und lassen sich von Hand taggen.

## Darauf ist Verlass

Gimbo Audioman schreibt nichts, was du nicht vorher gesehen hast.

- Jede Änderung an Tags und Cover steht vorher im Prüffenster und lässt sich einzeln abwählen.
- Tags werden über eine Kopie geschrieben; ein voller oder abgezogener Stick beschädigt die Datei nicht.
- Konvertieren schreibt immer eine neue Datei, die Quelle bleibt, außer du wählst „Quelle ersetzen“ (Papierkorb). Beschädigte Quellen werden gemeldet und nie ersetzt.
- Umbenennen lässt sich zurücknehmen, auch nach einem Neustart.
- Kein Konto, keine Telemetrie. Verbindet sich nur mit GitHub (Updates, ffmpeg-Update) und auf Knopfdruck oder beim automatischen Taggen mit der iTunes-Suche von Apple, Deezer und deren Bildservern sowie mit LRCLIB (Liedtexte). Gesendet werden nur Suchbegriffe (Interpret, Titel, Album), bei iTunes das Land aus Windows und bei Liedtexten die Titellänge.

## Screenshots

<table>
<tr>
<td width="50%"><img src="docs/screenshots/start.png" alt="Start"><br><sub><b>Start</b></sub></td>
<td width="50%"><img src="docs/screenshots/suchen.png" alt="Online suchen"><br><sub><b>Online suchen und zuordnen</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/pruefen.png" alt="Änderungen prüfen"><br><sub><b>Erst prüfen, dann schreiben</b></sub></td>
<td width="50%"><img src="docs/screenshots/umbenennen.png" alt="Umbenennen"><br><sub><b>Umbenennen mit Vorschau</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/konvertieren.png" alt="Konvertieren"><br><sub><b>Konvertieren</b></sub></td>
<td width="50%"><img src="docs/screenshots/einstellungen.png" alt="Einstellungen"><br><sub><b>Einstellungen</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/bibliothek-hell.png" alt="Helles Design"><br><sub><b>Helles Design</b></sub></td>
<td width="50%"><img src="docs/screenshots/bibliothek-warm.png" alt="Warmes Design"><br><sub><b>Warmes Design</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/bibliothek-werkzeuge.png" alt="Werkzeuge"><br><sub><b>Doppelte Titel und Werkzeuge</b></sub></td>
<td width="50%"><img src="docs/screenshots/konvertieren-laeuft.png" alt="Konvertieren läuft"><br><sub><b>Fortschritt mit Restzeit und Ersparnis</b></sub></td>
</tr>
<tr>
<td width="50%" align="center"><img src="docs/screenshots/infobereich-laeuft.png" alt="Karte im Infobereich"><br><sub><b>Karte im Infobereich</b></sub></td>
<td width="50%" align="center"><img src="docs/screenshots/hinweis-1.png" alt="Hinweis"><br><sub><b>Hinweis, wenn etwas fertig ist</b></sub></td>
</tr>
</table>

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Audioman"></p>

## Lizenz

[MIT](LICENSE), ohne Gewähr. Mitgeliefert werden FFmpeg (GPL-3.0) und TagLib# (LGPL-2.1), deren Bedingungen gelten, siehe [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Nur für eigene Musik oder mit Erlaubnis verwenden; Cover können urheberrechtlich geschützt sein.

## Bauen

```powershell
dotnet publish app/src/GimboAudioman.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish
```

.NET 10 SDK. Tests: `dotnet test app/GimboAudioman.sln`. ffmpeg ist nur im Release eingebettet; ein eigener Build nutzt ein installiertes (`PATH` oder `FFMPEG_DIR`).

---

<div align="center"><sub>Entwickelt von <a href="https://github.com/Hiarni">Hiarni</a> · <a href="LICENSE">MIT-Lizenz</a></sub></div>
