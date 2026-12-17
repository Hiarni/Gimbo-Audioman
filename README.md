<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="README.en.md">English</a>

<img src="docs/icon.png" width="112" alt="Gimbo Audioman">

# Gimbo Audioman

**Bringt Ordnung in Musiksammlungen: Tags, Cover, Dateinamen und Formate.**

MP3, AAC/M4A, FLAC, WAV, Opus, OGG und mehr · Tags und Cover von iTunes und Deezer, kostenlos und ohne Konto

[Download](../../releases/latest) · [Schnellstart](#schnellstart) · [Funktionen](#funktionen) · [Änderungen](CHANGELOG.md)

<sub>Windows 10/11 (64 Bit) · Setup oder portable ZIP · ffmpeg eingebaut · Deutsch und Englisch</sub>

</div>

![Bibliothek](docs/screenshots/bibliothek.png)

## Schnellstart

1. **Setup** (empfohlen): `Gimbo-Audioman-Setup-….exe` aus [Releases](../../releases/latest) ausführen. Es installiert für den angemeldeten Benutzer ohne Administratorrechte und lässt sich unter „Apps“ wieder entfernen.
   **Portabel**: die ZIP entpacken und `Gimbo Audioman.exe` starten, ohne Installation.
2. In der **Bibliothek** einen Musikordner öffnen oder Dateien hineinziehen.
3. Titel wählen, Tags ändern oder **Online suchen**, das passende Album wählen und übernehmen, dann **Umbenennen** oder **Konvertieren**.

> Zeigt Windows eine SmartScreen-Warnung: *Weitere Informationen* → *Trotzdem ausführen*.

## Funktionen

| Bereich | Was es tut |
|---|---|
| **Bibliothek** | Liest einen Ordner samt Unterordnern ein, zeigt Cover, Titel, Interpret, Album, Nummer, Format und Qualität (verlustfrei grün, verlustbehaftet gelb), auf Wunsch Jahr und Genre; Sortieren per Klick auf den Spaltenkopf, Suche über alle Felder, Filter „Unvollständig“, „Ohne Cover“, „Verlustbehaftet“ und „Doppelte“ (gleiches Lied, beste Qualität zuerst). Ordner und Dateien per Ziehen und Ablegen, leere Bibliothek mit den zuletzt geöffneten Ordnern. Reinhören mit einem Klick aufs Cover; F5 liest neu ein, Strg+S speichert die Tags |
| **Werkzeuge** | Für die markierten Titel, jeweils mit Prüffenster: Tags aus Datei- und Ordnernamen (`{Nr} - {Interpret} - {Titel}` rückwärts), Text bearbeiten (Schreibweise, Suchen und Ersetzen, Leerzeichen aufräumen, „feat.“ vereinheitlichen), Liedtexte von LRCLIB (kostenlos, ohne Konto; auf Wunsch zeitgenau), Lautstärke angleichen mit ReplayGain (EBU R128, der Klang bleibt unverändert); Wiedergabeliste als M3U8 oder M3U für ältere Geräte, für Stick und Autoradio (mit Warnung, wenn Namen Zeichen haben, die .m3u nicht kann) |
| **Tags** | Titel, Interpret, Albuminterpret, Album, Jahr, Genre, Nummer und Anzahl, CD und Anzahl, Komponist und Kommentar für eine oder viele Dateien auf einmal; abweichende Werte bleiben unangetastet, solange das Feld leer bleibt. Geänderte Felder sind farbig markiert, dazu Format, Qualität, Länge und Größe der Auswahl. Der Bereich ist breit und mit der Trennlinie verstellbar |
| **Online suchen** | Eigenes Fenster: sucht das Album zu Album und Interpret (ohne Album: zum Titel) bei iTunes (Apple) und Deezer zugleich. Links die Treffer mit Cover, Quelle und Passgenauigkeit, rechts das Album mit Titelliste; jede Datei bekommt ihren Titel per Auswahl, Abweichungen bei Länge oder Titel und doppelte Zuordnungen sind markiert |
| **Erst prüfen, dann schreiben** | Vor jedem Speichern, Übernehmen, Cover holen oder Automatisch-Taggen zeigt ein Fenster je Datei jedes Feld bisher → neu, auch das Cover als Bild; einzelne Änderungen lassen sich abwählen. Umbenennen, Rückgängig und Umwandeln fragen vorher nach |
| **Automatisch taggen** | Ein Knopf für die ganze Bibliothek (oder die Auswahl), auf Wunsch nach jedem Laden: Alben als Ganzes, Titel ohne Album einzeln (Interpret und Titel notfalls aus dem Dateinamen); nur eindeutige Treffer samt Cover, vollständige Dateien bleiben unberührt. Erst iTunes, ohne Treffer Deezer |
| **Cover** | Holt das Cover von iTunes oder Deezer, eigenes Bild einsetzen oder Cover entfernen. Eingebettet wird es so, dass jedes Gerät es zeigt: ein Titelbild als Standard-JPEG (baseline, RGB) in 600 × 600 (wählbar 500 bis 1200), MP3 mit ID3v2.3; auch beim Umwandeln |
| **Umbenennen** | Der geänderte Teil jedes Namens ist hervorgehoben, Unveränderte lassen sich ausblenden; eigene Ordner- und Dateiwahl (oder aus der Bibliothek), Aktualisieren mit F5; Dateien per Haken markieren, „Markierte automatisch taggen“; Vorlagen (mitgelieferte und eigene: speichern, umbenennen, löschen) und Muster wie `{Albuminterpret}/{Album}/[{CD}-][{Nr} - ][{Titelinterpret} - ]{Titel}` (der Interpret steht nur bei Samplern im Namen); erst nur die Dateinamen, Ordner nach dem Muster auf Wunsch; Ziel frei wählbar: im Quellordner, in einen Zielordner verschieben oder kopieren; mit Vorschau, Konflikten und Rückgängig (auch nach einem Neustart; was nicht zurückging, etwa weil die Datei im Player offen war, holt ein weiterer Klick nach); `cover.jpg` und andere Bilder ziehen mit um, leere Ordner verschwinden |
| **Konvertieren** | Eigene Ordner- und Dateiwahl wie beim Umbenennen; nach Opus, AAC (.m4a), MP3, FLAC oder WAV, mehrere Dateien gleichzeitig; Tags und Cover kommen mit. Ziel direkt auf der Seite: Unterordner je Format, daneben, eigener Ordner oder Quelle ersetzen (alte Datei in den Papierkorb; auf USB-Stick und Netzlaufwerk, die keinen haben, fragt es deutlich nach). Fortschritt mit Stand, Musikdauer, Restzeit, Uhrzeit des Endes, Tempo und laufenden Dateien, auch in der Taskleiste. Auch MP3 und AAC in jedes Format, wenn ein Gerät es braucht. Größe vorher geschätzt, danach das Gesparte; auf Wunsch Lautstärke angleichen (-16 LUFS, für Geräte ohne ReplayGain) |
| **Qualität schützen** | Verlustbehaftete Dateien werden von sich aus nicht noch einmal komprimiert und nicht zu FLAC oder WAV aufgebläht (ein Schalter erlaubt es); ein Containerwechsel kopiert den Ton unverändert |
| **Einstellungen** | Qualität je Format, Ziel (Unterordner, daneben oder eigener Ordner), Covergröße, Design hell, dunkel oder wie Windows, Sprache Deutsch, Englisch oder wie Windows; welches ffmpeg (automatisch, eingebaut oder eigener Ordner, gefundene Fassungen zur Wahl) und das eingebaute aktualisieren oder zurückstellen; alle Einstellungen lassen sich in einer Datei sichern und wiederherstellen |
| **Fortschritt** | Alles, was länger dauert (Umwandeln, automatisch taggen, Cover holen, Speichern, Umbenennen, Rückgängig, Updates), zeigt eine Karte mit Prozent, Balken, Stand, Restzeit, „Fertig gegen“, Tempo, was gerade dran ist, und Abbrechen; auf jeder Seite, mehrere Vorgänge untereinander, dazu in Taskleiste und Infobereich. Andere Schreibvorgänge warten, bis der laufende fertig ist |
| **Start und Infobereich** | Mit Windows starten (auf Wunsch nur im Infobereich), Symbol neben der Uhr mit Zustand und Menü, Minimieren und Schließen in den Infobereich |
| **Updates** | Sucht beim Start und alle 6 Stunden auf GitHub nach einer neuen Version: nur per Knopf, mit Hinweis oder automatisch installieren, sobald nichts umgewandelt wird. Zeigt vorher die Neuerungen, alle früheren Versionen stehen zum Aufklappen im Programm. Installiert nur, wenn die SHA-256-Prüfsumme stimmt und mit dem Gimbo-Schlüssel signiert ist (seit 1.2.0) |

## Darauf ist Verlass

- **Die Quelle bleibt erhalten.** Konvertieren schreibt immer eine neue Datei, erst in eine Zwischendatei und dann an ihren Platz.
- **Keine Qualität verschenken:** MP3 in Opus und Co. ist erst einmal aus, weil jede weitere Komprimierung kostet; für Geräte, die nur ein Format abspielen, gibt es einen Schalter.
- **Umbenennen lässt sich zurücknehmen**, das letzte Mal auch nach einem Neustart.
- **Tags werden über eine Kopie geschrieben:** Ist der Stick voll oder wird er abgezogen, bleibt die Originaldatei heil.
- **Ein Vorgang nach dem anderen:** Während umgewandelt, gespeichert oder umbenannt wird, warten andere Schreibvorgänge, statt dieselben Dateien gleichzeitig anzufassen.
- **Kostenlos und ohne Konto:** die iTunes-Suche von Apple und Deezer brauchen weder Konto noch Schlüssel. Gesendet werden nur die Suchbegriffe, keine Dateien.

## Screenshots

<table>
<tr>
<td width="50%"><img src="docs/screenshots/suchen.png" alt="Online suchen"><br><sub><b>Online suchen und zuordnen</b></sub></td>
<td width="50%"><img src="docs/screenshots/pruefen.png" alt="Änderungen prüfen"><br><sub><b>Erst prüfen, dann schreiben</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/umbenennen.png" alt="Umbenennen"><br><sub><b>Umbenennen mit Vorschau</b></sub></td>
<td width="50%"><img src="docs/screenshots/konvertieren.png" alt="Konvertieren"><br><sub><b>Konvertieren</b></sub></td>
</tr>
<tr>
<td><img src="docs/screenshots/einstellungen.png" alt="Einstellungen"><br><sub><b>Einstellungen</b></sub></td>
<td><img src="docs/screenshots/bibliothek-hell.png" alt="Helles Design"><br><sub><b>Helles Design</b></sub></td>
</tr>
</table>

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Audioman"></p>

## Lizenz und Rechtliches

- **Lizenz:** Gimbo Audioman steht unter der [MIT-Lizenz](LICENSE). Nutzen, ändern und weitergeben ist erlaubt, solange der Copyright-Hinweis erhalten bleibt. Die Software wird ohne Gewähr bereitgestellt.
- **Drittanbieter:** Der Download enthält unveränderte FFmpeg-Programmdateien (GPL-3.0) und TagLib# (LGPL-2.1). Lizenztexte und alle weiteren Komponenten stehen in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
- **Datenschutz:** Keine Telemetrie, kein Konto. Das Programm verbindet sich nur mit GitHub (Update-Prüfung, ffmpeg-Update auf Knopfdruck), und auf Knopfdruck (oder beim automatischen Taggen) mit der iTunes-Suche von Apple und Deezer, für Liedtexte mit LRCLIB.
- **Nutzung:** Verwende Gimbo Audioman nur für Musik, die du rechtmäßig besitzt. Cover können urheberrechtlich geschützt sein.

## Bauen

```powershell
dotnet publish app/src/GimboAudioman.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish
```

Benötigt das .NET 10 SDK. Ergebnis: `publish\GimboAudioman.exe` (das Release benennt sie in `Gimbo Audioman.exe` um). ffmpeg ist nur im Release eingebettet; ein eigener Build nutzt ein installiertes ffmpeg (`PATH` oder `FFMPEG_DIR`). Einstellungen liegen unter `%APPDATA%\GimboAudioman`.

---

<div align="center"><sub>Entwickelt von <a href="https://github.com/Hiarni">Hiarni</a> · <a href="LICENSE">MIT-Lizenz</a></sub></div>
