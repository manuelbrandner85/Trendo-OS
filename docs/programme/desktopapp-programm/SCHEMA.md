# Daten von „Desktop-Programme“

Gelesen wird mit `Desktopbuch.Lesen`. Eine kaputte Datei wird abgelehnt und nie leer geöffnet.

## Dokument (`.tdoc`)
| Teil | Inhalt |
|---|---|
| Programm | Name, Kennung (Name der EXE und des Datenordners), Version, Autor, hell oder dunkel, Farbe der Hauptknöpfe |
| Fenster | Titel, Größe, kleinste Größe, Elemente in Tab-Reihenfolge, Menüpunkte |
| Element | Art, Text, Beschriftung, Lage, Größe, Ränder, Schrift, Taste, Einträge, „Inhalt merken“ |
| Regeln | Auslöser, Bedingung, Schritte der Reihe nach |
| Code | eigener C#-Code (`Eigenes.cs`), leer, wenn nicht gebraucht |
| Auswahl | Ansicht, gewähltes Fenster, Element, Regel und Datei |

## Daten des gebauten Programms
`daten.json` im Benutzerordner unter der Kennung. Eine beschädigte Datei wird als `daten-kaputt-*.json` zur Seite gelegt, nicht überschrieben.

Ein fremdes Dokument wird erst nach dem Ja der Person gebaut. Enthält ein Programm eigenen Code, startet es nur die Person.
