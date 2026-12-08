# Vorbild-Analyse Desktop-Programme: Visual Studio, Qt Designer, Lazarus (Clean-Room)

- Programme: „Desktop-Programme“
- Vorbilder: Windows Forms Designer (Visual Studio), Qt Widgets Designer, Lazarus. Nur Funktionsumfang und Verhalten, kein Code, keine Texte übernommen.
- Quellen (08.12.2026): Microsoft Learn „Windows Forms Designer tutorial“, Qt-Handbuch „Qt Widgets Designer’s Editing Modes“. Was hier zu Lazarus steht, ist allgemeines Fachwissen.
- Werkzeuge: Das .NET SDK (MIT) ruft Trendo nur auf, wenn es auf dem PC ist. Avalonia (MIT) ist schon Teil von Trendo. Designer, Prüfung, Vorschau und Code-Erzeugung: eigener Kern in C# (`src/Trendo.Core/Entwickeln/Desktop/`).

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Elemente ziehen, Hilfslinien, ausrichten, gleiche Größe, verteilen
- ✓ Eigenschaften, Ränder verankern, kleinste Fenstergröße
- ✓ Menüs, Tastenkürzel, Tab-Reihenfolge, mehrere Fenster
- ✓ Verhalten verbinden (Wenn und Dann) und eigener Code
- ✓ Vorschau, Bauen, Starten, Sprung zum Fehler
- ◐ Layout: Ränder statt Tabellen und Teilern
- ◐ Elemente: neun Arten, keine Tabelle und keine Reiter
- ✗ Haltepunkte und Schritt für Schritt ausführen
- ✗ Datenbank-Anbindung, fremde Pakete
- ✗ Eigenes Programmsymbol

## Abgrenzung
- „Programmieren“ (CORE-07) und „Code mit KI“ bearbeiten beliebigen Quelltext.
- „Apps zusammenklicken“ (X-03) macht kleine Apps, die in Trendo laufen.
- „Trendo erweitern“ (X-04) baut Teile für Trendo selbst.
- „Programme nachbauen“ (X-10) untersucht Vorbilder.
- Hier entsteht ein eigenständiges Windows-Programm mit Fenstern. Das Setup dazu baut „Installer bauen“.

## Bedienkonzept
Sechs Ansichten: Fenster, Verhalten, Vorschau, Code, Prüfen, Programm. Entwurf, Vorschau und gebautes Programm nutzen dieselben Bausteine.

## Nächste Schritte
1. Eigenes Programmsymbol
2. Tabelle und Reiter als Elemente
3. Direkt an „Installer bauen“ übergeben
