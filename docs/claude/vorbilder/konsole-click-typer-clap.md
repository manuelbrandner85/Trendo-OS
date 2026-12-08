# Vorbild-Analyse Kommandozeilen-Programme: Click, Typer, clap (Clean-Room)

- Programme: „Kommandozeilen-Programme“
- Vorbilder: Click und Typer (Python), clap (Rust). Nur Funktionsumfang und Verhalten – kein Code, keine Texte übernommen. Die erzeugten Programme binden keine dieser Bibliotheken ein.
- Quellen (abgerufen 08.12.2026): clig.dev (Regeln für gute Kommandozeilen-Programme), Dokumentation zu clap 4.6.10. Was hier zu Click und Typer steht, ist allgemeines Fachwissen.
- Werkzeug: keines. Eigener Kern in C# (`src/Trendo.Core/Entwickeln/Konsole/`), dazu dieselbe Laufzeit in Python und Rust.

## Was die Vorbilder ausmacht
| Vorbild | Stärke | Beobachtbar über |
|---|---|---|
| clap | Unterbefehle, Werte mit Typ und Grenzen, Vorschläge bei Tippfehlern, Vervollständigung | Dokumentation |
| Click, Typer | Hilfe und Prüfung entstehen aus der Beschreibung der Angaben | Fachwissen |
| clig.dev | Ergebnis auf stdout, Fehler auf stderr, Exitcodes, keine Geheimnisse im Aufruf, `NO_COLOR` | Webseite |

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Befehle und Unterbefehle, Angaben, Optionen, Schalter und Zähler
- ✓ Typen, Vorgaben, Grenzen, Auswahl und Umgebungsvariablen
- ✓ Hilfe, Version, Exitcodes und Vorschläge bei Tippfehlern von allein
- ✓ Gleiches Verhalten in C#, Python und Rust
- ✓ Probelauf mit Ausgabe, Fehlerkanal, Exitcode und Zeitlimit, gespeicherte Testfälle
- ✓ Tab-Vervollständigung für PowerShell und Bash
- ✓ Fertiges Programm, Projekt und Anleitung als Datei
- ◐ Logik: Bausteine für Text, Zahlen und Textdateien; alles andere im erzeugten Projekt
- ◐ Das C#-Projekt hat kein eigenes Testprojekt, Python und Rust bringen ihre Testfälle mit
- ✗ Vervollständigung für Zsh und Fish
- ✗ Netzzugriffe als Baustein
- ✗ Handbuchseiten (man)

## Bedienkonzept
Vier Ansichten: Befehle, Probelauf, Testfälle, Code. Links der Befehlsbaum, rechts Angaben und Bausteine. Ausprobiert wird sofort in Trendo, gebaut erst auf Wunsch.

## Nächste Schritte
1. Testprojekt für C#
2. Baustein für JSON und CSV
3. Vervollständigung für Zsh
