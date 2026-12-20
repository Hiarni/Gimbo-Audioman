<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="CHANGELOG.en.md">English</a>

<img src="docs/icon.png" width="72" alt="Gimbo Audioman">

# Änderungen

**Alle Neuerungen in Gimbo Audioman, die neueste Version zuerst.**

[Download](../../releases/latest) · [README](README.md)

</div>

## 1.3.2

- Lautstärke angleichen schreibt bei Opus den Wert, den Opus-Player wirklich lesen (R128_TRACK_GAIN nach dem Opus-Standard)

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-de-4.svg" alt="4 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Konvertieren-0EA5E9?style=flat-square" alt="Konvertieren"></picture> | „Quelle ersetzen“ hält das Fenster bei vielen Dateien nicht mehr minutenlang an; alte Dateien gehen im Hintergrund in den Papierkorb |
| <picture><img src="https://img.shields.io/badge/Werkzeuge-14B8A6?style=flat-square" alt="Werkzeuge"></picture> | Lautstärke angleichen misst nur noch Formate, die ReplayGain tragen können; WMA, APE und WavPack werden genannt statt erst gemessen und dann abgelehnt |
| <picture><img src="https://img.shields.io/badge/Umbenennen-EC4899?style=flat-square" alt="Umbenennen"></picture> | „Rückgängig“ wird sicher gespeichert; klappt das nicht, sagt eine Meldung es, statt still zu verschwinden |
| <picture><img src="https://img.shields.io/badge/Suchfenster-F59E0B?style=flat-square" alt="Suchfenster"></picture> | Nach einer zweiten Suche ohne Treffer drehte der Ladekreis weiter und nichts ließ sich mehr wählen |

</details>

## 1.3.1

- Neues Symbol ohne das kleine G, im Programm, in der Taskleiste, im Setup und in der README

## 1.3.0

- Changelog im Programm: Einstellungen → Allgemein zeigt unter „Neuerungen“ alle Versionen zum Aufklappen, auch ohne Internet; ein gefundenes Update zeigt seine Neuerungen schon vor dem Aktualisieren

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-de-1.svg" alt="1 Fehlerbehebung – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Programm-64748B?style=flat-square" alt="Programm"></picture> | Der Hinweis auf ein Update verwies auf „Einstellungen → Daten und Info“; das Update steht unter „Allgemein → Updates“ |

</details>

## 1.2.0

- Updates sind jetzt signiert: Gimbo Audioman installiert ein Update nur, wenn seine Prüfsumme mit dem Gimbo-Schlüssel unterschrieben ist. Ein übernommenes GitHub-Konto allein kann so kein falsches Update mehr verteilen

## 1.1.2

- Rückgängig beim Umbenennen holt Dateien nach, die beim ersten Mal nicht zurückgingen (etwa weil sie im Player offen waren)
- Weitere Prüfungen des ganzen Programms: 8 Fehler behoben, darunter „Quelle ersetzen“ beim Umwandeln und Eingaben in Zahlenfeldern

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-de-8.svg" alt="8 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Konvertieren-0EA5E9?style=flat-square" alt="Konvertieren"></picture> | Eine Datei mit kaputten Tags brach das Umwandeln ab; bei „Quelle ersetzen“ blieben dann alle alten Dateien liegen |
| <picture><img src="https://img.shields.io/badge/Umbenennen-EC4899?style=flat-square" alt="Umbenennen"></picture> | Rückgängig vergaß Dateien, die nicht zurückgingen (z. B. im Player offen); sie bleiben jetzt gemerkt |
| <picture><img src="https://img.shields.io/badge/Umbenennen-EC4899?style=flat-square" alt="Umbenennen"></picture> | Ein Lauf ganz ohne Erfolg löschte das Rückgängig des vorigen |
| <picture><img src="https://img.shields.io/badge/Online--Suche-8B5CF6?style=flat-square" alt="Online-Suche"></picture> | Ein genau passendes Album steht vor ähnlichen („Greatest Hits“ vor „Greatest Hits II“), auch beim Cover holen |
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | Text in Jahr, Titel-Nr oder CD (etwa „2024-05-01“ oder „3/12“) leerte das Feld; jetzt kommt ein Hinweis |
| <picture><img src="https://img.shields.io/badge/Bibliothek-10B981?style=flat-square" alt="Bibliothek"></picture> | Neu laden während des Speicherns konnte eine Datei „nicht gespeichert“ melden lassen |
| <picture><img src="https://img.shields.io/badge/Bibliothek-10B981?style=flat-square" alt="Bibliothek"></picture> | Wiedergabeliste .m3u: Warnung, wenn Namen Zeichen haben, die ältere Geräte nicht lesen (etwa „Dvořák“) |
| <picture><img src="https://img.shields.io/badge/Bibliothek-10B981?style=flat-square" alt="Bibliothek"></picture> | Wiedergabeliste: der vorgeschlagene Dateiname ist immer gültig, auch bei Alben wie „Live: Tokyo“ |

</details>

## 1.1.1

- Unter Windows → „Apps“ steht nach einem Update aus dem Programm die richtige Version (wichtig für winget)
- Tiefenprüfung des ganzen Programms: 14 Fehler behoben, darunter das automatische Update und „Quelle ersetzen“ auf USB-Sticks

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-de-14.svg" alt="14 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Konvertieren-0EA5E9?style=flat-square" alt="Konvertieren"></picture> | „Quelle ersetzen“ auf USB-Stick oder Netzlaufwerk: dort gibt es keinen Papierkorb, die Rückfrage sagt jetzt deutlich „endgültig löschen“ |
| <picture><img src="https://img.shields.io/badge/Bibliothek-10B981?style=flat-square" alt="Bibliothek"></picture> | Wiedergabeliste „für ältere Geräte“ (.m3u) in der alten Windows-Kodierung, damit Namen mit Umlauten gefunden werden |
| <picture><img src="https://img.shields.io/badge/Bibliothek-10B981?style=flat-square" alt="Bibliothek"></picture> | Halb fertige Dateien vom Umwandeln erschienen beim Neuladen in der Bibliothek; Reste nach einem Absturz werden weggeräumt |
| <picture><img src="https://img.shields.io/badge/Werkzeuge-14B8A6?style=flat-square" alt="Werkzeuge"></picture> | Stille Titel: kein ReplayGain von +52 dB mehr, sie bleiben ohne und werden genannt |
| <picture><img src="https://img.shields.io/badge/Werkzeuge-14B8A6?style=flat-square" alt="Werkzeuge"></picture> | Liedtexte: eine Instrumentalfassung gleicher Länge beendet die Suche nicht mehr |
| <picture><img src="https://img.shields.io/badge/Programm-64748B?style=flat-square" alt="Programm"></picture> | Automatisches Update scheiterte nach jedem Vorgang mit einer Fehlermeldung; es wartet jetzt auch, solange ein Dialog offen ist |
| <picture><img src="https://img.shields.io/badge/Programm-64748B?style=flat-square" alt="Programm"></picture> | „Einstellungen wiederherstellen“ wartet auf laufendes Speichern oder Umbenennen, statt es durch den Neustart abzubrechen |
| <picture><img src="https://img.shields.io/badge/Online--Suche-8B5CF6?style=flat-square" alt="Online-Suche"></picture> | Automatisch taggen: eine Zeitüberschreitung beim Cover verwarf das schon gefundene Album |
| <picture><img src="https://img.shields.io/badge/Bibliothek-10B981?style=flat-square" alt="Bibliothek"></picture> | Nach dem Speichern vieler Dateien hing die Oberfläche; neu gelesen wird jetzt im Hintergrund |
| <picture><img src="https://img.shields.io/badge/Programm-64748B?style=flat-square" alt="Programm"></picture> | Zuletzt Geöffnetes: ein beim Start abgestecktes Laufwerk verschwand dauerhaft aus der Liste |
| <picture><img src="https://img.shields.io/badge/Bibliothek-10B981?style=flat-square" alt="Bibliothek"></picture> | Vorschaubilder je Album statt je Datei: große Bibliotheken brauchen hunderte MB weniger Speicher |
| <picture><img src="https://img.shields.io/badge/Bibliothek-10B981?style=flat-square" alt="Bibliothek"></picture> | Laden aus der Bibliothek und automatisches Taggen bei sehr vielen Titeln deutlich schneller |
| <picture><img src="https://img.shields.io/badge/Programm-64748B?style=flat-square" alt="Programm"></picture> | Einstellungen wurden nicht gespeichert, wenn Windows herunterfuhr, bevor das Fenster je offen war (Start im Infobereich) |
| <picture><img src="https://img.shields.io/badge/Suchfenster-F59E0B?style=flat-square" alt="Suchfenster"></picture> | Der Ladekreis verschwand, während das erste Album noch lud |

</details>

## 1.1.0

- Bibliothek: Cover in jeder Zeile, Jahr und Genre als Spalten zuschaltbar, Sortieren per Klick auf den Spaltenkopf
- Filter „Unvollständig“, „Ohne Cover“, „Verlustbehaftet“ und „Doppelte“ mit Zähler; Doppelte zeigen je Lied die beste Qualität zuerst
- Werkzeuge mit Prüffenster: Tags aus Dateinamen, Text bearbeiten (Schreibweise, Ersetzen, Leerzeichen, „feat.“), Liedtexte von LRCLIB, Lautstärke angleichen mit ReplayGain
- Wiedergabeliste als M3U für Stick und Autoradio, Reinhören mit einem Klick aufs Cover
- Konvertieren: Größe vorher geschätzt und das Gesparte danach; „Lautstärke angleichen“ (EBU R128) für Geräte ohne ReplayGain
- Umbenennen hebt den geänderten Teil hervor und blendet Unveränderte auf Wunsch aus
- Fläche beim Hineinziehen, leere Bibliothek mit zuletzt geöffneten Ordnern, kurze Vorgänge mit schlanker Fortschrittskarte
- Ein Vorgang nach dem anderen: Während umgewandelt, gespeichert, umbenannt, getaggt oder aktualisiert wird, warten andere Schreibvorgänge mit einem Hinweis, statt dieselben Dateien gleichzeitig anzufassen
- Updates werden erst eingespielt, wenn nichts mehr läuft; Beenden fragt bei jedem laufenden Vorgang nach und wartet beim Speichern und Umbenennen
- Bibliothek: F5 liest neu ein, Strg+S speichert die Tags
- Umwandeln-Liste ruhiger: was umgewandelt wird in Akzentfarbe, gewollt Übersprungenes grau, gelb nur bei „Ziel vorhanden“

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-de-17.svg" alt="17 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Konvertieren-0EA5E9?style=flat-square" alt="Konvertieren"></picture> | Absturz, wenn eine Quelle während des Umwandelns verschoben oder gelöscht wurde (auch bei erneutem Start nach „Quelle ersetzen“) |
| <picture><img src="https://img.shields.io/badge/Konvertieren-0EA5E9?style=flat-square" alt="Konvertieren"></picture> | Zwei Quellen mit gleichem Ziel (Song.flac und Song.wav) schrieben gleichzeitig in dieselbe Zwischendatei; jetzt eigene Zwischendatei und die zweite als „Ziel vorhanden“ |
| <picture><img src="https://img.shields.io/badge/Konvertieren-0EA5E9?style=flat-square" alt="Konvertieren"></picture> | Nach Abbrechen blieben Zwischendateien liegen und tauchten beim nächsten Laden als Titel auf |
| <picture><img src="https://img.shields.io/badge/Online--Suche-8B5CF6?style=flat-square" alt="Online-Suche"></picture> | Ein einzelner Timeout brach „Automatisch taggen“ ganz ab und meldete „abgebrochen“; jetzt zählt das Album als offen und es geht weiter |
| <picture><img src="https://img.shields.io/badge/Online--Suche-8B5CF6?style=flat-square" alt="Online-Suche"></picture> | Ohne Titel-Tag ordnete das Taggen nach alphabetischer Reihenfolge zu, auch wenn die Dateinamen anderes sagten; jetzt entscheidet der Name, die Reihenfolge nur bei „Track01“ usw. |
| <picture><img src="https://img.shields.io/badge/Online--Suche-8B5CF6?style=flat-square" alt="Online-Suche"></picture> | Kurze Titel („Love“) schlugen längere („Love Song“) bei der Zuordnung |
| <picture><img src="https://img.shields.io/badge/Online--Suche-8B5CF6?style=flat-square" alt="Online-Suche"></picture> | „Cover holen“ nahm nach der Suche die gerade angeklickte Auswahl statt der gesuchten Titel |
| <picture><img src="https://img.shields.io/badge/Suchfenster-F59E0B?style=flat-square" alt="Suchfenster"></picture> | Enter im Suchfenster startete die Suche neu und löschte die von Hand gewählte Zuordnung |
| <picture><img src="https://img.shields.io/badge/Suchfenster-F59E0B?style=flat-square" alt="Suchfenster"></picture> | Suchfenster stürzte auf kleinen oder stark skalierten Bildschirmen ab |
| <picture><img src="https://img.shields.io/badge/Suchfenster-F59E0B?style=flat-square" alt="Suchfenster"></picture> | Zuordnungszeilen sprangen bei längeren Hinweisen; Hinweise „nichts gefunden“ jetzt farbig, dazu „Für 5 markierte Titel“ |
| <picture><img src="https://img.shields.io/badge/Bibliothek-10B981?style=flat-square" alt="Bibliothek"></picture> | Nach dem Taggen blieben Zeilen grau-kursiv und „nicht lesbar“ veraltet |
| <picture><img src="https://img.shields.io/badge/Bibliothek-10B981?style=flat-square" alt="Bibliothek"></picture> | Eine beschädigte Datei konnte das Laden eines ganzen Ordners abbrechen |
| <picture><img src="https://img.shields.io/badge/Bibliothek-10B981?style=flat-square" alt="Bibliothek"></picture> | Beim Zurückkehren zur Bibliothek gingen ungespeicherte Eingaben verloren, große Auswahlen ruckelten |
| <picture><img src="https://img.shields.io/badge/Programm-64748B?style=flat-square" alt="Programm"></picture> | Fortschrittskarten blieben bei Fehlern beim Speichern oder Umbenennen für immer stehen; unerwartete Fehler beenden das Programm nicht mehr still |
| <picture><img src="https://img.shields.io/badge/Programm-64748B?style=flat-square" alt="Programm"></picture> | Kaputte Einstellungsdatei (leere Listen) führte bei jedem Start zum Absturz; Programm-Update nur noch mit Prüfsumme |
| <picture><img src="https://img.shields.io/badge/Umbenennen-EC4899?style=flat-square" alt="Umbenennen"></picture> | {CD} ergab „0-“ bei fehlender CD-Nummer; nach Umbenennen wurden die Seitenpfade nicht gemerkt; Text lief unter die Knöpfe; im Englischen gemischte Platzhalter |
| <picture><img src="https://img.shields.io/badge/Programm-64748B?style=flat-square" alt="Programm"></picture> | Tags werden über eine Kopie geschrieben: voller oder abgezogener Stick beschädigt die Datei nicht mehr |

</details>

## 1.0.2

- Helles Design mit mehr Kontrast: kühler grauer Grund statt Mica, deckend weiße Karten, sichtbare Rahmen um Karten, Felder und Knöpfe, kräftigere Schrift
- Neue Fortschrittskarte für alles, was länger dauert (Umwandeln, automatisch taggen, Cover holen, Speichern, Umbenennen, Rückgängig, Updates): große Prozentzahl, Balken, Stand, vergangene Zeit, Restzeit, „Fertig gegen“, Tempo bzw. Treffer, was gerade dran ist, und Abbrechen
- Die Karte erscheint auf jeder Seite, mehrere Vorgänge stehen untereinander; Taskleiste und Infobereich zeigen den Stand ebenfalls

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-de-3.svg" alt="3 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Darstellung-F59E0B?style=flat-square" alt="Darstellung"></picture> | Im hellen Design verschwammen Karten, Eingabefelder und Knopfränder im fast gleich hellen Grund |
| <picture><img src="https://img.shields.io/badge/Fortschritt-0EA5E9?style=flat-square" alt="Fortschritt"></picture> | Speichern, Umbenennen und Rückgängig liefen bei vielen Dateien ohne jede Anzeige |
| <picture><img src="https://img.shields.io/badge/Fortschritt-0EA5E9?style=flat-square" alt="Fortschritt"></picture> | „Abbrechen“ stand doppelt (Kopfzeile und unten); jetzt einmal auf der Karte, mit „Bricht ab …“ bis zum Halt |

</details>

## 1.0.1

- „Online suchen“ und „Änderungen prüfen“ öffnen groß, lassen sich maximieren und merken sich ihre Größe; im Prüffenster wachsen die Spalten mit dem Fenster
- „Cover holen“ zeigt den Fortschritt (Stand, Restzeit, schon gefunden, gerade gesucht), lässt sich abbrechen und fragt zuerst Deezer (schnell), dann iTunes; ein nicht erreichbares Album hält die übrigen nicht mehr auf
- „Online suchen“ mit mehreren Alben oder Einzeltiteln bietet „Automatisch taggen“ an, das alle auf einmal sucht
- Updates an einer Stelle: wie aktualisiert wird und „Jetzt nach Update suchen“ stehen zusammen unter Allgemein

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-de-4.svg" alt="4 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Online--Suche-0EA5E9?style=flat-square" alt="Online-Suche"></picture> | „Cover holen“ lief bei vielen Titeln minutenlang ohne jede Anzeige, der Knopf blieb grau und es kam nichts; jetzt mit Fortschritt und Abbrechen |
| <picture><img src="https://img.shields.io/badge/Online--Suche-0EA5E9?style=flat-square" alt="Online-Suche"></picture> | Bei Online-Abfragen und beim Laden des Covers nach der Suche war nichts zu sehen; jetzt Ladekreis in der Kopfzeile und Hinweis |
| <picture><img src="https://img.shields.io/badge/Darstellung-F59E0B?style=flat-square" alt="Darstellung"></picture> | Such- und Prüffenster öffneten zu klein und vergaßen ihre Größe |
| <picture><img src="https://img.shields.io/badge/Einstellungen-64748B?style=flat-square" alt="Einstellungen"></picture> | Update stand doppelt in den Einstellungen (Allgemein sowie Daten und Info) |

</details>

## 1.0.0

- MusicBrainz und das Cover Art Archive sind raus, weil sie oft ausgelastet waren: Tags und Cover kommen jetzt von iTunes (Apple) und Deezer, beide kostenlos und ohne Konto, schneller und verlässlicher
- Eigenes Fenster „Online suchen“: links die Treffer mit Cover, Quelle und Passgenauigkeit, rechts das Album mit Cover, Angaben und Titelliste; jede Datei bekommt ihren Titel per Auswahl, Abweichungen bei Länge oder Titel und doppelte Zuordnungen sind markiert, erst danach kommt das Prüffenster
- Tag-Bereich neu: breiter und mit der Trennlinie verstellbar (wird gemerkt), zwei Spalten, neue Felder für Titel- und CD-Anzahl, Komponist und Kommentar; geänderte Felder in Akzentfarbe mit Zähler, Format, Bit, kHz, kbit/s, Länge und Größe der Auswahl auf einen Blick
- Cover für jedes Gerät: genau ein Titelbild als Standard-JPEG (baseline, RGB) in wählbarer Größe, neu mit 600 × 600 als Vorgabe, die auch ältere Autoradios zeigen; MP3-Tags als ID3v2.3; gilt für geladene und eigene Bilder und beim Umwandeln

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-de-6.svg" alt="6 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Online--Suche-0EA5E9?style=flat-square" alt="Online-Suche"></picture> | Die Treffer der Online-Suche drängten sich im schmalen Tag-Bereich und zeigten weder Cover noch Titelliste; jetzt im eigenen Fenster |
| <picture><img src="https://img.shields.io/badge/Online--Suche-0EA5E9?style=flat-square" alt="Online-Suche"></picture> | Ohne Album fand die Titelsuche bei iTunes und Deezer Treffer ohne Bewertung; jetzt mit Passgenauigkeit, der beste zuerst |
| <picture><img src="https://img.shields.io/badge/Cover-A855F7?style=flat-square" alt="Cover"></picture> | PNG-, progressive oder sehr große Cover zeigten manche Autoradios, Player und Fernseher nicht an; sie werden jetzt als Standard-JPEG eingebettet |
| <picture><img src="https://img.shields.io/badge/Cover-A855F7?style=flat-square" alt="Cover"></picture> | Beim Umwandeln kamen alle Bilder einer Datei mit (etwa die Rückseite), manche Geräte zeigten dann das falsche; jetzt nur das Titelbild |
| <picture><img src="https://img.shields.io/badge/Tags-22C55E?style=flat-square" alt="Tags"></picture> | MP3-Tags wurden als ID3v2.4 geschrieben, das ältere Geräte und der Windows-Explorer teils nicht lesen; jetzt ID3v2.3 |
| <picture><img src="https://img.shields.io/badge/Darstellung-F59E0B?style=flat-square" alt="Darstellung"></picture> | Speichern und Verwerfen waren auch ohne Änderung aktiv; jetzt erst, wenn sich ein Feld geändert hat |

</details>

## 0.1.3

- Dritte Quelle für Tags und Cover: die iTunes-Suche von Apple (kostenlos, ohne Konto), mit sauberen Daten der Plattenfirmen und Covern bis 3000 px; „Album suchen“ fragt MusicBrainz, iTunes und Deezer zugleich, automatisches Taggen nimmt sie der Reihe nach
- Umbenennen mit Vorlagen: sechs mitgelieferte (etwa „Flach für USB-Stick und Auto“ oder „Nach Genre“) und eigene, die sich speichern, ändern, umbenennen und löschen lassen
- Ziel überall frei wählbar: Umbenennen im Quellordner oder in einen Zielordner verschieben bzw. kopieren; Konvertieren mit Zielwahl direkt auf der Seite und neu „Quelle ersetzen“ (die alte Datei wandert in den Papierkorb, bei Fehlern bleibt sie)
- Ausführlicher Fortschritt beim Umwandeln: Stand, Musikdauer, Prozent, vergangene Zeit, Restzeit, Uhrzeit des Endes, Tempo und welche Dateien gerade laufen, dazu in der Taskleiste; automatisches Taggen und ffmpeg-Update zeigen ebenfalls Restzeit und Ende

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-de-4.svg" alt="4 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Online--Suche-0EA5E9?style=flat-square" alt="Online-Suche"></picture> | Die Online-Suche fand nichts mehr: Deezers Feldsuche liefert zurzeit keine Treffer; jetzt springt die freie Suche ein, Treffer werden nach Passgenauigkeit sortiert |
| <picture><img src="https://img.shields.io/badge/Online--Suche-0EA5E9?style=flat-square" alt="Online-Suche"></picture> | War MusicBrainz ausgelastet, wartete jedes Album erneut; jetzt pausiert MusicBrainz zwei Minuten und die anderen Quellen übernehmen sofort |
| <picture><img src="https://img.shields.io/badge/Darstellung-F59E0B?style=flat-square" alt="Darstellung"></picture> | Bei kleinem Fenster drückten die Einstellungen die Dateiliste beim Umbenennen und Konvertieren auf null; jetzt scrollt die Seite und die Liste behält Platz |
| <picture><img src="https://img.shields.io/badge/Einstellungen-64748B?style=flat-square" alt="Einstellungen"></picture> | Der Knopf „Neu suchen“ im Reiter ffmpeg hing schief neben der Überschrift; jetzt eine eigene Zeile mit Erklärung |

</details>

## 0.1.2

- Erst prüfen, dann schreiben: Speichern, „Übernehmen“, Cover holen, eigenes Bild, Cover entfernen und automatisches Taggen zeigen vorher je Datei jedes Feld bisher → neu (Cover als Bild), jede Änderung einzeln abwählbar; danach eine Meldung mit der Zahl der Änderungen
- Umbenennen, Rückgängig und Umwandeln fragen vorher nach und sagen, was passiert
- ffmpeg wie im Converter: automatisch die neueste vollständige Fassung, immer das eingebaute oder ein eigener Ordner; gefundene Fassungen auf dem PC zum Wählen; das eingebaute lässt sich aktualisieren und zurückstellen
- Treffer der Online-Suche mit Quelle (MusicBrainz oder Deezer) und Passgenauigkeit

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-de-7.svg" alt="7 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Start-8B5CF6?style=flat-square" alt="Start"></picture> | Beim Start kamen die zuletzt geladenen Ordner und Dateien wieder; jetzt startet Gimbo leer (wieder öffnen lässt sich einschalten) |
| <picture><img src="https://img.shields.io/badge/Bibliothek-3B82F6?style=flat-square" alt="Bibliothek"></picture> | Der Tag-Bereich rechts ließ sich nicht scrollen, untere Felder und Treffer waren nicht erreichbar |
| <picture><img src="https://img.shields.io/badge/Darstellung-F59E0B?style=flat-square" alt="Darstellung"></picture> | Bei kleinem Fenster waren Listen, Zahlen und Knöpfe unten abgeschnitten (Umbenennen, Konvertieren); die Seiten passen sich jetzt der Fensterhöhe an |
| <picture><img src="https://img.shields.io/badge/Design-EC4899?style=flat-square" alt="Design"></picture> | In den Einstellungen („Daten und Info“) blieb Text nach dem Wechsel ins dunkle Design schwarz |
| <picture><img src="https://img.shields.io/badge/Bibliothek-3B82F6?style=flat-square" alt="Bibliothek"></picture> | Der gewählte Treffer der Online-Suche war grell hinterlegt und schwer lesbar |
| <picture><img src="https://img.shields.io/badge/Bibliothek-3B82F6?style=flat-square" alt="Bibliothek"></picture> | Die Zusammenfassung über der Liste wurde neben den Knöpfen abgeschnitten |
| <picture><img src="https://img.shields.io/badge/Einstellungen-64748B?style=flat-square" alt="Einstellungen"></picture> | Verwerfen und Speichern ohne Änderung gaben keine Rückmeldung |

</details>

## 0.1.1

- Automatisch taggen per Knopf für die ganze Bibliothek, auch einzelne Titel ohne Album; Deezer als zweite kostenlose Quelle ohne Konto, wenn MusicBrainz nichts findet oder ausgelastet ist
- Konvertieren: Schalter „Auch verlustbehaftete Quellen umwandeln“, etwa für Geräte, die nur ein Format abspielen
- Umbenennen ändert erst einmal nur die Dateinamen, Ordner nach dem Muster auf Wunsch; neuer Platzhalter {Titelinterpret} für Sampler
- Dateien markieren per Haken in Bibliothek, Umbenennen und Konvertieren, mit „alle/keine“ und Zähler: nur Markiertes wird umbenannt, umgewandelt oder automatisch getaggt; „Markierte automatisch taggen“ auch direkt beim Umbenennen und Konvertieren, danach planen die Seiten mit den neuen Tags
- Beim Start kommen die zuletzt geladenen Ordner und Dateien wieder, die Seitenleiste bleibt offen oder zu wie zuletzt

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Audioman@main/docs/badges/fix-de-5.svg" alt="5 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Design-EC4899?style=flat-square" alt="Design"></picture> | Text ohne eigene Farbe blieb nach dem Wechsel ins dunkle Design schwarz (Umbenennen, Konvertieren) |
| <picture><img src="https://img.shields.io/badge/Online-3B82F6?style=flat-square" alt="Online"></picture> | War MusicBrainz ausgelastet (Fehler 503), brach die Suche ab; jetzt wartet sie länger und Deezer springt ein |
| <picture><img src="https://img.shields.io/badge/Cover-F59E0B?style=flat-square" alt="Cover"></picture> | „Cover holen“ ging nur mit MusicBrainz-Kennung; jetzt auch über Album oder Titel bei Deezer |
| <picture><img src="https://img.shields.io/badge/Umbenennen-10B981?style=flat-square" alt="Umbenennen"></picture> | Bei Samplern fehlte der Interpret im neuen Dateinamen |
| <picture><img src="https://img.shields.io/badge/Einstellungen-64748B?style=flat-square" alt="Einstellungen"></picture> | Die ffmpeg-Karte zeigt jetzt, ob das eingebaute ffmpeg oder eines vom PC benutzt wird |

</details>

## 0.1.0

- Erste Version: Bibliothek für MP3, AAC/M4A, FLAC, WAV, Opus, OGG und mehr, mit Qualitätsanzeige und Suche
- Tags für eine oder viele Dateien bearbeiten, Album bei MusicBrainz suchen und übernehmen, Cover vom Cover Art Archive (kostenlos, ohne Konto); auf Wunsch automatisch, nur bei eindeutigen Treffern
- Umbenennen nach Muster mit Vorschau und Rückgängig, Bilder ziehen mit um; Umbenennen und Konvertieren mit eigener Ordner- und Dateiwahl
- Konvertieren nach Opus, AAC, MP3, FLAC und WAV mit Tags und Cover; verlustbehaftete Quellen werden nicht noch einmal komprimiert
- Einstellungen in Reitern, helles und dunkles Design, Einstellungen sichern und wiederherstellen, Updates von GitHub (von Hand, melden oder automatisch)
- Mit Windows starten, Symbol im Infobereich, Minimieren und Schließen in den Infobereich
