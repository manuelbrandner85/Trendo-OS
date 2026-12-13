# T-0829b – „Eigene KI trainieren“ und „KI-Modelle vergleichen“ als echte Arbeitsflächen

Ausgangspunkt main c78953d4 (0.9.144), Zweig `claude/T-0829b-ki-training-vergleich`.

> **Berichtigung (T-0829b2).** Die unabhängige Abnahme hat mehrere Aussagen dieses Berichts widerlegt: Die Reihenfolge im Blindvergleich war vorhersagbar, der Bericht (.md) verriet verdeckte Runden über Dauer und Tempo, Nachfragen zu älteren Gesprächen landeten im letzten, getippte Eingaben konnten verloren gehen, und die Genauigkeit war bei doppelten Beispielen zu hoch. Die Stellen unten sind berichtigt; behoben ist alles in `T-0829b2-fix.bericht.md`.

## Eigene KI trainieren (STUDIO-TRAIN-01)

Drei Spalten mit Pfeilen dazwischen, schmal untereinander (`MainWindow.TrainStudio.cs`, Logik `ClassifierTraining.cs`):

1. **Beispiele sammeln:** Kategorien als Karten mit Anzahl. Anlegen, umbenennen, löschen. Beispiele tippen (Eingabetaste, mehrere Zeilen auf einmal), bearbeiten (F2, Doppelklick), entfernen (Entf), mit der Maus in eine andere Kategorie ziehen (auch mehrere, Esc bricht ab). TXT, CSV oder Ordner ablegen.
2. **Trainieren:** vorhandener Naive-Bayes-Klassifikator. Fortschritt zählt echte Schritte, „Abbrechen“ lässt das alte Modell stehen. Einstellungen aufklappbar: Prüfanteil, Startwert, Glättung, Füllwörter, Kreuzprüfung.
3. **Ausprobieren:** Balken je Kategorie beim Tippen; unbekannte Wörter werden als geraten gekennzeichnet. Genauigkeit, Präzision, Trefferquote, F1, Verwechslungen und falsch erkannte Beispiele nur, wenn wirklich geprüft wurde (mit doppelten Beispielen war der Wert bis T-0829b2 zu hoch). Ein Klick übernimmt den Text als Beispiel der richtigen Kategorie.

## KI-Modelle vergleichen (STUDIO-MODELS-01)

Eingabe unten, Antworten nebeneinander, Verlauf links (`MainWindow.ModelsArena.cs`, Logik `ModelArena.cs`):

- Antworten treffen laufend ein, nacheinander in der angezeigten Reihenfolge. Abbrechen übernimmt nichts, die Frage bleibt stehen.
- Blind oder offen. Blind nennt kein Text das Modell, auch die allgemeine KI-Anzeige nicht; Dauer und Tempo stehen auf der Seite erst nach der Stimme da (im Bericht .md erst seit T-0829b2).
- Abstimmen mit Knopf oder Alt+1, Alt+2, Alt+0, Alt+9. Danach stehen die Namen über den Antworten.
- Nachfragen im selben Gespräch (bis T-0829b2 nur beim neuesten richtig zugeordnet); jede KI bekommt nur ihre eigenen Antworten.
- Rangliste nach Elo-Art aus den eigenen Stimmen, wahlweise nur Blindstimmen; unter 10 Vergleichen als unsicher gekennzeichnet. Export als CSV.
- Temperatur und Höchstlänge je Modell auf diesem PC. Bild zur Frage nur an Bildmodelle auf diesem PC.
- Passt das nächste Modell nicht neben das vorige in den Grafikspeicher, wird das vorige vorher entladen. Entladen werden nur Modelle dieses Vergleichs.

## Funktionsliste der alten Seiten

| Alte Funktion | Heute |
|---|---|
| Beispiel anlegen, Text und Kategorie ändern, löschen | Karten, Ziehen, F2, Entf |
| CSV importieren; CSV oder Ordner einordnen, abbrechen, Vorhersagen speichern | Menü „Training“ und „Anwenden“, Ablegen auf Spalte 2 und 3 |
| Trainieren (F5), Prüfanteil, Startwert | Spalte 2 |
| Genauigkeit, Verwechslungstabelle, Präzision, Trefferquote, Ausprobieren | Spalte 3 |
| Modell speichern und laden; Export json, md, csv, Vorhersagen | unverändert |
| KI-Quellen suchen, anhaken, einrichten; Hinweis auf fehlende Quelle | Zeile über dem Gespräch („Modelle suchen“, „Ändern“) |
| Frage stellen, nächste Frage, gemeinsame Anweisung, Startwert | Eingabe unten, „Neue Frage“, „Einstellungen“; der Startwert fürs Mischen ist seit T-0829b2 durch echtes Auslosen ersetzt |
| Sterne 1–5, Aufdecken, Ergebnistabelle | „Einstellungen“ schaltet Sterne für neue Vergleiche ein; alte Vergleiche behalten sie. Tabelle unter „Rangliste“ |
| Fragenreihe: Liste, Datei, starten, abbrechen, fortsetzen, Tabelle | Bereich „Fragenreihe“ |
| Export md, csv, Fragenreihe csv und md | unverändert, md um Stimmen und Rangliste ergänzt |

Weggefallen: keine. Alte Dokumente laden unverändert (je Programm ein Test).

## Tests

Alle Läufe am Arbeitsstand dieses Zweigs, kein Volltest.

| Lauf | Ergebnis |
|---|---|
| Neue Oberflächentests `T0829b` | 28 von 28, mit und ohne Bildausgabe |
| Kern: `T0829b`, KreativKits3, ModelBatch, T0740, VorbildAnalysen, KiBackend, KiActivity, Katalog, NoFixedUser | 96 von 96 |
| Alte Tests beider Programme, `T0828aErkenner`, T0813Export, T0816b, T0823k, T0710, NoFixedUser (nach der letzten Änderung) | 86 bestanden, 0 Fehler, 1 übersprungen |
| UebersichtEinfach, SimpleMode, ProgramLevel, ProgramHeadDesign, T0822Menueleiste, InstallFeedback, StudioTeams | grün; danach noch Nebentextfarbe, Rollen der Verlaufsspalte und Testanpassungen geändert, nicht wiederholt |

Übersprungen: „T-0739 ECHT“ braucht echte Modelle und läuft schon immer nur mit `TRENDO_ECHT_MODELLE`.

Zwei T-0710-Tests fallen mit Bildausgabe (`TRENDO_TEST_BILDER=1`) durch und sind ohne sie grün. Die betroffenen Programme sind überwiegend fremde; auf main wurde nur der Lauf ohne Bildausgabe geprüft (grün).

Barrierefreiheit: In vier Stilen prüft je ein Test, dass jedes Bedienelement der Fläche einen Namen hat und Text auf einfarbigem Grund mindestens 4,5 : 1 erreicht. Er fand Nebentexte mit 4,2 bis 4,3 : 1 (GNOME dunkel, Mac hell, Trendo dunkel) – behoben. Ebenfalls behoben: Der Verlauf hatte in niedrigen Fenstern mit Knopfleiste keine Höhe; die linke Spalte rollt jetzt.

Bilder gezeichnet und angesehen: leer und mit Inhalt, Trendo dunkel und hell, Windows hell, Mac hell, GNOME dunkel, dazu kleine Fenster. Dabei behoben: unlesbare zweite Zeile auf goldener Listenauswahl, unsichtbares Menüzeichen der Kategorien, schwarze Aufklappköpfe, doppelter Goldknopf.

Bewusst angepasste alte Tests: Sterne vorher einschalten, Tabelle im Bereich „Rangliste“, Fragenreihe im eigenen Bereich, Kategorie wechseln durch Verschieben, leere Vorlage mit zwei leeren Kategorien statt zwei leerer Zeilen (30 statt 32 Beispiele nach dem Import).

## Offen

- Mit echten Modellen und echtem Claude-Zugang nicht geprüft; die Tests nutzen Ersatzquellen und ein Ersatz-Ollama auf 127.0.0.1.
- TR-09 (Bilder, Töne), TR-12 (ONNX/TFLite) und Feinjustieren eines Sprachmodells (TR-10) fehlen. MV-12: Vergleich mit einer Musterantwort fehlt.
- In den Stilen Mac und GNOME zeigt die Hülle zusätzliche Programmmenüs („Abstimmen“, „Bereich“) nicht; alle Befehle daraus gibt es als Knopf in der Fläche.
- Öffnungszeit nicht einzeln gemessen. Volltest und Katalog-Lauf nicht ausgeführt (erst am Schluss vorgesehen).

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS · Sprachen: C# (.NET 10, Avalonia 12)
- Rust eingesetzt: NEIN. Grund: Das Training dauert Millisekunden, die Wartezeit liegt bei den Modellen; eine zweite Sprache brächte nichts.
- Tests: siehe oben · Gemessene Verbesserungen: keine Leistungsmessung
- Offene Probleme: siehe „Offen“
