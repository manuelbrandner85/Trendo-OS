# T-0829e – „Verträge“ und „PDF-Werkstatt“ als echte Arbeitsflächen

Ausgangspunkt `claude/T-0829a2-fix` (1116a7c8), Zweig `claude/T-0829e-vertraege-pdf`. Keine neuen Pakete, kein fremder Code.
Vorbilder: Finanzguru und Volders (Verträge), PDF24 und PDFsam (PDF). Übernommen ist nur der Aufbau, nach den Katalogen im Repo.

Klarstellung: `MainWindow.PdfStart.cs` ist die Startseite von „Trendo PDF“ (SYS-10), nicht der PDF-Werkstatt. Umgebaut ist die Werkstatt (STUDIO-PDFTOOLS-01).
In `PdfStart` kam nur der Netzpfad-Schutz dazu.

## Was jetzt da ist

**Verträge:** links Liste mit Ampel, Suche und Kategorie, in der Mitte Zeitstrahl oder Fristenkalender und die Kosten je Monat und Jahr, rechts der gewählte Vertrag mit Fristen, Kosten, Dokumenten und Kündigung.
Fristen rechnet `src/Trendo.Core/Buero/Vertraege.cs`: Tage, Wochen, Monate, Monatsende, Schaltjahr, zum Laufzeitende, Monatsende, Quartalsende oder jederzeit, automatische Verlängerung, verstrichene Frist.
Das Programm versendet nichts, hat keine Kontoanbindung und sagt, dass es keine Rechtsberatung ist.

**PDF-Werkstatt:** links Dateien und Ergebnisse, in der Mitte das Seitenraster (ohne Datei eine Startseite mit Ablagefläche und Werkzeugen), rechts Einstellungen, „Ausführen“ und große Vorschau.
Drehen, Löschen, Umstellen und „Hier trennen“ geschehen im Raster und gelten für jedes Werkzeug außer „Vergleichen“.
Vorschauen und Läufe arbeiten im Hintergrund, gezeichnet wird nur der sichtbare Ausschnitt. Abbrechen verwirft das Ergebnis.
Originale bleiben unverändert; jedes Ergebnis entsteht in einem Zwischenordner und erscheint erst fertig unter einem freien Namen.

In schmalen Fenstern wechseln die Bereiche beider Programme über Reiter.

## Alte Funktionen, alle noch da

**Verträge:** Vorlagen „leer“ und „Beispiel“; Befehle Vertrag, Dokument, Löschen, Kalender (ICS), Kündigung schreiben, Kündigung als PDF, als gekündigt markieren; Exporte ICS, CSV, Kündigung;
Kennzahlen; Liste mit Ampel, Filter, Sortierung; Rechtsklick-Menü mit 5 Einträgen; Dateien auf Zeile oder Fläche ziehen; Kosten nach Kategorie und „gespart“; alle Eingabefelder; Dokumente öffnen und lösen;
Kündigung zurücknehmen; Erinnerungsvorlauf; Hinweis zur Rechtsberatung; Hilfe, Statuszeile. Das Häkchen „zum Monatsende“ ist jetzt Teil der Auswahl „Kündigung möglich“. Alte Ordner rechnen wie bisher (Test).

**PDF-Werkstatt:** 7 Vorlagen; 12 Werkzeuge; Befehle Hinzufügen, Ausführen, Liste leeren, Links, Rechts, Löschen, Früher, Später, Zurücksetzen, Ordner, Ergebnisse leeren; Exporte PDF und Vergleich; KI-Aktionen „Seiten heraus“ und „Ausführen“
(Passwort bleibt für die KI gesperrt); Einstellungen je Werkzeug; Seitenraster mit Klick, Strg, Umschalt, Ziehen, Rechtsklick; Schwärzen; Vergleich; Ergebnisliste; Ablegen von Dateien; Katalogbeispiel.

## Mängel des alten Stands, behoben

- PDF: alles lief im Oberflächenfaden, Dateien wurden bei jedem Zeichnen neu gelesen, Lesefehler verschluckt.
- PDF: Raster auf 400 Seiten begrenzt; Zusammenfügen und Teilen ignorierten das Raster; Umordnen der Dateien setzte Drehungen und Löschungen zurück.
- PDF: Auswahl, Passwort und Vergleich galten für das ganze Fenster statt für das Dokument; Ausgabe nicht atomar.
- PDF-Vergleich: große Dateien brauchten mehrere Gigabyte. Gleicher Anfang und gleiches Ende kosten jetzt nichts, zu große Unterschiede werden mit einem Satz abgelehnt.
- Beide: offene Felder waren nicht am gemeinsamen Eingabe-Weg angemeldet.
- Verträge: ein gespeicherter Filter auf eine verschwundene Kategorie zeigte eine leere Liste (beim Bau gefunden).
- GNOME dunkel: Nebentext hatte 4,3 : 1. Ein Farbwert in `MainWindow.OsStyles.cs` ist heller, das gilt für alle Programme in diesem Stil.

## Pfade aus fremden Dokumenten (Ergänzung des Koordinators)

`src/Trendo.App/MainWindow.NetzPfade.cs` prüft jeden Pfad aus einem gespeicherten Dokument vor dem ersten Zugriff, auch vor „gibt es die Datei?“ und vor der Vorschau.
Betroffene Dateien bleiben mit Namen und Grund in der Liste. Zugriff gibt es nach „Zugriff erlauben“ oder eigener Auswahl im Dialog, für diese Sitzung und nur für diese Datei.
Gilt für Vertragsdokumente, PDF-Werkstatt (Dateien und Ergebnisse), „Zuletzt geöffnet“ und das Seiten-Ordnen in „Trendo PDF“. CSV läuft über `ExportZelle.Csv`.

**Lücke im gemeinsamen Baustein, nicht von mir geändert:** `KreativSafe.LocalPath/LocalFile/LocalDir` lassen unter Windows `/\server\x` und `\??\UNC\server\x` durch.
Windows hält beide für vollständige Pfade, und sie beginnen nicht mit `\\` oder `//`. Hier verlangt `PfadLokal` zusätzlich einen Laufwerksbuchstaben. Andere Pakete, die nur `KreativSafe` nutzen, sind betroffen.

## Wächter

- `T0828aErkenner`: Der Sonderfall im Kommentar zur PDF-Werkstatt ist weg, „Verträge“ steht nicht mehr in den Ausnahmen. Beide Flächen melden sich selbst, auch leer.
- `T0808PlattenWaechter`: Eintrag `PwRunTo` entfernt, vier Hintergrundwege mit Begründung eingetragen.
- `T0774KiDokument`: Der Dateibeobachter sieht jetzt auch Umbenennen, weil Ergebnisse atomar erscheinen.

## Tests

| Lauf | Ergebnis |
|---|---|
| Neu, Oberfläche: `T0829eVertraege_Ui` (22) und `T0829ePdfWerkstatt_Ui` (23) | 45 grün, in der Standard-Testumgebung und mit echten Pixeln (`TRENDO_TEST_BILDER=1`) |
| Core: `T0829e`, Büro, PDF, Plattenwächter, Katalogbelege, Doku, keine festen Namen | 193 grün, 1 übersprungen (braucht fremde Programme, nicht aus diesem Paket) |
| Alte Oberflächentests: Büro, KI-Dokumente, Hülle (`T0711`), Claude-Knöpfe | 51 grün, 1 übersprungen (braucht Ollama) |
| `T0800` mit allen Programmen, `T0813` Exporte und Zustimmung, `T0815`, Großprojekt, PDF-Werkstatt | 104 grün |
| Trendo PDF, PDF ordnen, Formulare, `T0714` | 19 grün |
| `T0828aErkenner` (mit echten Pixeln) | 5 grün |

`T0800ClaudePlanUi` legt für die PDF-Werkstatt jetzt erst zwei Dateien ein, weil „Ausführen“ ohne Datei gesperrt ist.

Mit echten Pixeln sind vier alte Tests rot, in der Standardumgebung grün. Drei davon sind es auch am Ausgangsstand: zwei Ablegetests der Bewerbung und ein KI-Test, dessen „Schließen“ unterhalb des sichtbaren Bereichs der KI-Leiste liegt.
Der vierte (`T0774`, N2) scheitert an derselben Stelle der KI-Leiste, war am Ausgangsstand aber grün. Warum er dort knapp passte, ist nicht geklärt.
`T0711` „Sauberer Nachbau“ war in einem Lauf rot und in zwei weiteren grün, also ein Wackler.

Angesehen: beide Programme in Trendo, Windows, Mac und GNOME, dunkel und hell, 1600 × 1000, dazu Innenfenster mit 900 und 560 Breite, leer und mit Inhalt, ohne Knopfleiste.
Dabei gefunden und behoben: Knöpfe ragten in der Einfach-Stufe aus der Dateizeile, weiße Seiten ohne Rand im hellen Design, gequetschte Monatsnamen im schmalen Zeitstrahl, Kopfzeilen ohne Umbruch bei breiter Schrift.

## Offen und nicht geprüft

- Kein Volltest (nach Vorgabe), keine Bedienung am installierten Programm mit echter Maus, kein echtes Ziehen aus dem Explorer.
- Die Öffnungszeit von 150 ms ist nicht einzeln gemessen.
- Eine bösartige PDF kann die PDF-Bibliothek im Hintergrund festhalten. Die Oberfläche bleibt bedienbar, aber weitere PDF-Vorschauen warten dann. Dagegen hülfe nur ein eigener Prozess.
- Ein verbundenes Netzlaufwerk mit Buchstaben gilt als lokal. Verknüpfungen, die von einem lokalen Pfad ins Netz zeigen, werden nicht vorab erkannt.
- In schmalen Fenstern schneidet die gemeinsame Kopfzeile rechts Knöpfe ab, bei mehreren offenen Dokumenten auch „＋ Vertrag“. Das liegt an der Programmhülle und ist nicht geändert; der Befehl steht auch im Menü.
- Nicht gebaut: Vertrag aus PDF oder E-Mail lesen, Preiserhöhungen, Formulare ausfüllen, sichtbare Signatur, PDF/A, Textsuche in angehängten Dokumenten. So steht es in den Katalogen.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS, Programme Verträge und PDF-Werkstatt
- Verwendete Sprachen: C#
- Rust eingesetzt: NEIN. Rust-Komponenten: keine
- Grund der Sprachwahl: Umbau in der bestehenden Oberfläche; die Engpässe lagen an Arbeit im Oberflächenfaden, mehrfachem Lesen und am Vergleichsverfahren
- Durchgeführte Tests: siehe oben
- Gemessene Verbesserungen: Vergleich zweier PDF-Texte mit je 30.000 Zeilen und einer Abweichung läuft im Test unter der Grenze von 10 s, die alte Tabelle hätte rechnerisch 3,6 GB gebraucht
- Offene Probleme: siehe „Offen und nicht geprüft“
