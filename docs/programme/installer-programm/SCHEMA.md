# Daten von „Installer bauen“

Gelesen wird mit `Setupbuch.Lesen`. Eine kaputte Datei wird abgelehnt und nie leer geöffnet.

## Dokument (`.tdoc`)
| Teil | Inhalt |
|---|---|
| Programm | Name, Version, Herausgeber, Beschreibung, Kennung (bleibt in jeder Version gleich) |
| Dateien | Programmordner, Hauptprogramm, Liste „ohne“ (Datei, Ordner oder `*.endung`) |
| Installation | Startmenü, Desktop, für alle Benutzer (nur Inno Setup), Lizenztext, Neuerungen |
| Symbol | ICO als Base64 |
| Auswahl | Ansicht und gewählte Datei |

Die Programmdateien selbst liegen nicht im Dokument. Bei einem fremden Dokument liest Trendo den genannten Ordner erst nach dem Ja der Person.
