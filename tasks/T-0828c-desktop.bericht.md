# T-0828c (V3, Teil 2) – „Desktop-Symbole“ als Startbildschirm-Editor

Stand: Ausgangspunkt `claude/T-0828-etappe1` c78953d45 (Version 0.9.144), Zweig `claude/T-0828c-desktop`. Freigabe vom 12.12.2026.
Es geht nur um den Desktop innerhalb von Trendo, nie um den Windows-Desktop.

## Was neu ist

1. **Seite „Desktop-Symbole“** (`src/Trendo.App/MainWindow.DesktopEditor.cs`), volle Höhe, drei Bereiche
   - Links: alle Programme mit Suche und Kategorien (auch „Noch nicht auf dem Desktop“). Ziehen auf den Desktop oder „+“. Die alten Schalter
     (`desk-toggle-…`) und Gruppen gibt es weiter, neu kommen installierte Apps dazu.
   - Mitte: maßstäblicher Trendo-Desktop im aktuellen Stil. Hintergrund, Leisten und Spalten sind Spiegelbilder der echten Oberfläche
     (`ShellMirror`); die Symbole sind eigene, bedienbare Elemente. Ziehen mit mitlaufendem Symbol und Zielmarkierung, Auswahlrahmen,
     Strg- und Umschalt-Klick, Rechtsklick auf Symbol und freie Fläche.
   - Rechts: Name auf dem Desktop, doppelte Größe, Anheften, Ordnerinhalt; für alle Symbole Größe, Beschriftung, automatisch anordnen, Raster,
     aufreihen, nach Namen sortieren, Zurück auf Werk mit Rückfrage.
   - Tastatur: Pfeile, Umschalt+Pfeile, Strg+Pfeile (verschieben), Leertaste, Enter/F2 (Name), Entf, Strg+A, Strg+G (Ordner), Strg+Z/Y, Esc.
     Dieselben Befehle stehen in der Menüleiste (Datei, Bearbeiten, Ansicht).
2. **Eine Anordnung für Desktop und Vorschau** (`DeskIconPanel`, `DesktopRules.Arrange`). Mit den Standardwerten steht jedes Symbol dort, wo es
   vorher stand (Trendo 158 × 92, Windows/Mac/GNOME 94 × 96, höchstens 7 je Spalte, Mac von rechts).
3. **Ordner auf dem echten Desktop**: Klick (in den Systemstilen Doppelklick) klappt ihn auf, Klick auf ein Programm öffnet es.
4. **Ein Änderungsweg** (`DeskChange`) für Editor, Startmenü, Studio Manager und Rechtsklick: Rückgängig (100 Schritte), Speichern, sofort sichtbar.
   Geht das Speichern nicht, steht das jetzt da; vorher wurde der Fehler nur protokolliert.

## Im Datenmodell ergänzt

- `UserSettings.DesktopLook`: Ordner, eigene Namen, doppelte Größe, freie Plätze je Stil, automatisch/Raster, Beschriftung, Symbolgröße.
  `DesktopIcons` bleibt die Quelle für Zugehörigkeit und Reihenfolge. Alte Dateien laden unverändert, beschädigte Werte werden repariert.
- **Angeheftete Studios in Windows-Taskleiste, Mac-Dock und GNOME-Dash.** Bisher erschienen sie nur im Trendo-Stil; der Schalter „anheften“ wäre in
  den anderen Stilen sonst ohne sichtbare Wirkung gewesen. Ein offenes Studio erscheint nur einmal (als Fenster).

## Geändertes Verhalten

- „Vom Desktop“ im Startmenü und der Studio Manager gelten auch für Symbole, die in einem Ordner liegen.
- Das Rechtsklick-Menü eines Desktop-Symbols hat zusätzlich „Desktop einrichten …“, bei Ordnern „Ordner auflösen“.
- Die Seite wird in der Stufe „Einfach“ nicht mehr als Textseite gekürzt (sie hat keine langen Listen mehr in der Mitte).

## Tests

| Lauf (Release, headless, eigener Datenordner je Test) | Ergebnis |
|---|---|
| `T0828cDesktop_Ui`, neu: Ziehen aus der Bibliothek, Abbrechen, Verschieben, Raster, Ordner, Entfernen/Rückgängig, Anheften, Tastatur, Aussehen/Werk, Neustart, Rahmen/Menüs, Katalog, vier Stile | 16/16 |
| `T0828cDesktopRulesTests`, neu (Regeln ohne Oberfläche), mit Settings, StartMenu, ProgramMenu in Trendo.Core.Tests | 17/17, davon 5 neu |
| Endstand: T0816, OsStyles, DesktopIcons, T0828cDesktop, Barrierefreiheit | 118/118 |
| `T0828aErkenner` (Wächter, Ausnahme „Desktop-Symbole“ entfernt) | 5/5 |
| T0710, T0816, T0822, Proposals, Uebersicht, Phone, WebApp, Setup, Zettel, Dock | 170 von 171; der eine Fehler war echt, siehe unten |
| `dotnet build tools/Trendo.Render -c Release --no-incremental` | 0 Fehler, 93 Warnungen, vorher auch 93 |

Der Bestandstest T-0816 S3 fand einen Fehler dieser Änderung: angeheftete Symbole verdrängten in der Windows-Taskleiste offene Fenster. Behoben,
Angeheftete ohne Fenster wandern jetzt als Erste in „•••“; danach grün (im Lauf 118/118 enthalten). Die übrigen 170 liefen vor dieser Korrektur;
davon wurden danach nur die T0816-Tests wiederholt.

Ein früherer, breiterer Lauf wurde nach 20 Minuten von Hand beendet. Darin war `LetterSendUiTests.Design_gallery` einmal rot
(PDF-Datei nach fester Wartezeit noch nicht da), einzeln wiederholt grün. Der Test hat mit dem Desktop nichts zu tun; nicht weiter untersucht. Kein Volltest (nach Vorgabe).

Bilder: alle vier Stile (dunkel) vor und nach Änderungen, beim Ziehen und mit Ordner, dazu Trendo und Windows in Hell, gezeichnet und angesehen;
nicht committet. Dabei behoben: Rollbalken lag über Knöpfen, zu schwere Gruppenköpfe, zu blasser Hinweistext im GNOME-Stil (überschlägig 4,2:1).

## Grenzen

- Rückgängig gilt für die laufende Sitzung; nach Neustart oder Stilwechsel beginnt die Liste neu.
- Anheften geht nur für Studios (höchstens 12, Grenze des Startmenüs). Systemseiten, Apps und Ordner sagen das beim Versuch.
- Ordner liegen nie in Ordnern; beim Zusammenlegen zweier Ordner wandert der Inhalt zusammen.
- GNOME zeigt die Dash nur in der Übersicht; dort gibt es in der Vorschau kein Ziehen auf die Leiste, sondern den Schalter rechts und den Rechtsklick.
- Freie Plätze gelten für die Fensterbreite, in der sie gesetzt wurden; ist der Desktop schmaler, rücken Symbole an den Rand. Die gespeicherten
  Plätze bleiben, bis man in dieser schmaleren Ansicht wieder etwas verschiebt.
- Nur im Headless-Lauf geprüft, kein Lauf mit echter Maus am installierten Programm und kein Lauf mit einem echten Screenreader.
- `docs/programme/desktop-symbole` wird erzeugt und ist erst nach dem nächsten Volltest mit Katalog aktuell.
