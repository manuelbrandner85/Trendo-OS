# Daten von „Kommandozeilen-Programme“

Gelesen wird mit `Konsolenbuch.Lesen`. Der Leser prüft Grenzen, Verweise und Anzahl. Eine kaputte Datei wird abgelehnt und nie leer geöffnet.

## Dokument (`.tdoc`)
| Teil | Inhalt |
|---|---|
| Programm | Name, Hilfe, Version, Sprache zum Bauen (`csharp`, `python`, `rust`) |
| Befehle | Der erste ist das Programm selbst, alle anderen hängen über `eltern` darunter; Name, Hilfe, Teile, Schritte |
| Teile | Art (`argument`, `option`, `schalter`, `zaehler`), Typ (`text`, `ganz`, `zahl`, `wahl`, `datei`, `ordner`, `pfad`, `geheim`), Pflicht, Vorgabe, Umgebungsvariable, Werte, Grenzen |
| Schritte | Baustein mit Ziel, Werten und Bedingung; `{name}` setzt einen Wert ein |
| Testfälle | Aufrufe (einer je Zeile, gleicher leerer Ordner), Eingabedateien, Exitcode, Ausgabe, Fehlerkanal |
| Auswahl | Ansicht und die gerade gewählten Einträge |

Ob ein Projekt als eigenes gilt, steht nicht im Dokument. Trendo merkt sich dafür Prüfsummen eigener Stände auf diesem PC.
