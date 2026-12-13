<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="CHANGELOG.en.md">English</a>

<img src="docs/icon.png" width="72" alt="Gimbo Audioman">

# Änderungen

**Alle Neuerungen in Gimbo Audioman, die neueste Version zuerst.**

[Download](../../releases/latest) · [README](README.md)

</div>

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
