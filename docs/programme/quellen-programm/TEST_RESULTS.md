# Recherche mit Quellen – Testergebnisse

Studio: Recherche mit Quellen (STUDIO-CITE-01) · Bereich: KI & Automatik · Seite: `quellen-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 80 · Fehlgeschlagen 0 · Übersprungen 0 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Recherche mit Quellen: Beispiel, Stil wechseln, Quelle anlegen und ausfüllen, Doppelte, Zitat mit Seite, BibTeX hin und zurück, aus der Recherche übernehmen | ✓ bestanden |
| STUDIO-CITE-01 (UI): DOI eintippen füllt die Quelle mit Herkunft, Rückgängig nimmt sie weg; RIS und CSL-JSON aus, RIS wieder ein (Netz ersetzt) | ✓ bestanden |
| STUDIO-CITE-01 echt: DOI 10.1038/nature14539 bei Crossref über den echten Lese-Weg (übersprungen nur ohne Internet) | ✓ bestanden |
| SYS-08 (UI): Suchen zeigt Treffer mit Herkunft, Klick liest im Lesemodus; Sammlung behalten übersteht den Neustart (Netz ersetzt) | ✓ bestanden |
| SYS-08 echt: Wikipedia-Suche und Lesen des ersten Treffers über den echten Lese-Weg (übersprungen nur ohne Internet) | ✓ bestanden |
| SYS-08: Sammlung behalten ausschalten fragt vorher; Fehler beim Verschieben zeigt eine Meldung ohne halben Zustand | ✓ bestanden |
| SYS-08: ohne Sammlung behalten beginnt jede Sitzung leer (wie bisher) | ✓ bestanden |
| T-0780 Referate (UI): Quellen aus „Recherche mit Quellen“ übernehmen (offenes Dokument) und RIS aus Zotero einlesen – Kennungen bleiben, Doppelte nicht doppelt | ✓ bestanden |
| T-0829f KI-Weg Bilder: Export der KI geht nur in den Projektordner und nur mit eigenen Bildern; der Entscheid „trotz Prozessor weiterlaufen“ gehört der Person | ✓ bestanden |
| T-0829f KI-Weg Bilder: Malen ist frei und das Ergebnis bleibt im Verlauf; die Schutzregeln für Inhalte gelten auch für die KI; Löschen nur mit Zustimmung, dann ist auch der Eintrag weg | ✓ bestanden |
| T-0829f KI-Weg Bilder: Verlauf, Ausgangsbild und Bildordner ändert die KI nicht; Modell, Startwert und Herkunft jedes Bildes bleiben, wie sie beim Malen aufgeschrieben wurden | ✓ bestanden |
| T-0829f KI-Weg Quellen: Anhang öffnen, Datei einlesen, Datei anhängen, Adresse öffnen, DOI abrufen und „geprüft“ startet nur die Person – als Knopf, Befehl und direkt, auch mit Zustimmung | ✓ bestanden |
| T-0829f KI-Weg Quellen: Entwürfe (drafts) ändert die KI auf keinem Weg – Feld, Teilstück, Schlüssel umbenannt, gelöscht, Textfeld, ganzes Dokument | ✓ bestanden |
| T-0829f KI-Weg Quellen: Herkunft, Notizen und Anhänge – nichts Erfundenes ohne Kennzeichen, keine fremde Notiz überschrieben, kein Dateipfad von der KI; gekennzeichnete Angaben gehen | ✓ bestanden |
| T-0829f KI-Weg Quellen: frei bleibt, was nur das Dokument ordnet oder in den Projektordner schreibt – Stil, Aus der Recherche, Export unter freiem Namen | ✓ bestanden |
| T-0829f Quellen: 3000 Quellen – die Seite steht in unter 2 Sekunden, gebaut werden nur die sichtbaren Zeilen | ✓ bestanden |
| T-0829f Quellen: Angaben der KI bleiben als ungeprüft sichtbar, bis die Person sie bestätigt; erfundene Herkunft lehnt Trendo ab | ✓ bestanden |
| T-0829f Quellen: Anhänge – anhängen, fehlende benennen, Netzpfade und Programme nie öffnen, Entfernen lässt die Datei liegen | ✓ bestanden |
| T-0829f Quellen: Doppelte finden und zusammenführen – Zitate, Notizen und angefangene Zitate ziehen mit, Strg+Z stellt alles her | ✓ bestanden |
| T-0829f Quellen: Sammlung anlegen, zuordnen, umbenennen, auflösen; Schlagwörter filtern gemeinsam; keine Quelle geht dabei verloren | ✓ bestanden |
| T-0829f Quellen: Sammlungen, Liste und Angaben nebeneinander, schmal untereinander; Arbeitsfläche gemeldet, „Neue Quelle“ ist der eine goldene Knopf | ✓ bestanden |
| T-0829f Quellen: Suche beim Tippen, Sortieren am Spaltenkopf, Pfeiltasten wählen, Entf entfernt und Strg+Z holt zurück | ✓ bestanden |
| T-0829f Quellen: Tippen im Feld zieht Liste und Vorschau nach, ohne das Feld neu zu bauen; ein Feld ist ein Rückgängig-Schritt; der Stil gilt für alle | ✓ bestanden |
| T-0829f Quellen: der DOI-Abruf gehört zu seinem Dokument – abbrechen ändert nichts, Schließen beendet ihn, beim Reiterwechsel landet er im richtigen | ✓ bestanden |
| T-0829f Quellen: ein altes Dokument lädt unverändert und bleibt beim Ansehen, wie es ist; alle fünf Ausgaben gehen; kaputte Werte machen nichts kaputt | ✓ bestanden |
| T-0829f Quellen: in jedem Stil und Design bedienbar – jedes Element hat einen Namen, Text mindestens 4,5 : 1 (Bilder zum Ansehen) | ✓ bestanden |
| T-0829f Quellen: offene Felder und angefangene Zitate gehen auf keinem Weg verloren | ✓ bestanden |
| T-0829f2 Anhang: eine Verknüpfung oder Junction irgendwo im Pfad wird weder angehängt noch geöffnet | ✓ bestanden |
| T-0829f2 Bilder: lange Beschreibung und „Nicht im Bild“ stehen ganz im Nachweis; über der Grenze wird nicht gemalt und der Text bleibt | ✓ bestanden |
| T-0829f2 Bilder: viele große Bilder nacheinander belegen höchstens 100 MB Vorschau-Speicher; das gezeigte Bild bleibt, ein altes kommt wieder | ✓ bestanden |
| T-0829f2 Doppelte: Unterschiede werden gezeigt, die Person wählt; nichts geht verloren; „Getrennt lassen“ ändert nichts; Strg+Z stellt alles her | ✓ bestanden |
| T-0829f2 Doppelte: zwei Editorials verschiedener Zeitschriften werden nie als doppelt angeboten | ✓ bestanden |
| T-0829f2 Einlesen läuft im Hintergrund: die Oberfläche bleibt frei, das Ergebnis landet im richtigen Dokument, Schließen beendet es | ✓ bestanden |
| T-0829f2 KI-Weg: Zitate und Notizen der Person ändert oder löscht die KI nicht; andere Schreibweisen, Listen und doppelte Kennungen fallen auf; ein KI-Zitat mit Kennwort geht | ✓ bestanden |
| T-0829f2 KI-Weg: ein eingelesener Stand ohne Kennzeichen kommt nicht über die Berichtigung der Person zurück | ✓ bestanden |
| T-0829f2 Kinderprofil: „Bilder mit KI“ verhält sich wie die anderen Bildprogramme – malen geht, gesperrte Inhalte nicht | ✓ bestanden |
| T-0829f2 Kopfzeile: mit zwei und drei offenen Dokumenten ist jeder Knopf ganz zu sehen, in jedem Stil bei 1600, 1180 und 900 Punkten (Bilder zum Ansehen) | ✓ bestanden |
| T-0829f2 Schließen: Malen und DOI-Abruf enden beide mit ihrem Dokument (nach dem Zusammenführen mit main) | ✓ bestanden |
| T-0829f2 fremde Datei mit doppelten und fehlenden Kennungen: jede Ansicht geht auf, alles ist da, Trendo sagt, was es gerichtet hat | ✓ bestanden |
| T-0829f2 lange Texte: Notiz, Feld und Zitat werden ganz gespeichert; über der Grenze bleibt der Text im Feld und Trendo sagt es; eingelesene lange Notizen bleiben beim Tippen ganz | ✓ bestanden |
| T-0829f3 Andere farbige Knöpfe mit heller Schrift (Not-Stopp, Kasse, Themen im Bilder-Finder, Markierfarben) bleiben unter der Maus und gedrückt lesbar | ✓ bestanden |
| T-0829f3 Befehl mit zu langem Text: „Neue Quelle“ hält beim ersten Mal an, danach fragt der Wechsel; der Text landet nie bei einer anderen Quelle | ✓ bestanden |
| T-0829f3 Bilder mit KI: ein langer Auftrag geht beim Wechseln und Schließen nicht verloren; erst das Malen lehnt ihn ab | ✓ bestanden |
| T-0829f3 Claude verwirft keinen Text der Person: er wechselt nicht, auch nicht beim zweiten Mal | ✓ bestanden |
| T-0829f3 Quiz: jede Antwort bleibt unter der Maus und gedrückt lesbar (mindestens 4,5:1), im Spiel und im Editor | ✓ bestanden |
| T-0829f3 Rückfrage beim Wechseln: Text und Knöpfe sind in jedem Stil lesbar, auch unter der Maus und gedrückt | ✓ bestanden |
| T-0829f3 Zu langer Text: Sortieren, andere Ansicht und Startseite zeichnen neu, der Text bleibt im Feld | ✓ bestanden |
| T-0829f3 Zu langer Text: Trendo schließen fragt einmal nach, auch wenn ein anderes Fenster vorn ist; Windows hält es nie auf | ✓ bestanden |
| T-0829f3 Zu langer Text: der Knopf „Ohne diesen Text weiter“ wechselt; ein danach geänderter Text wird neu erfragt | ✓ bestanden |
| T-0829f3 Zu langer Text: der Wechsel fragt nach, der Text bleibt, dieselbe Wahl noch einmal wechselt | ✓ bestanden |
| T-0829f3 Zu langer Text: „Text verbessern“, kürzen, dann geht der Wechsel ohne Rückfrage und der Text steht im Dokument | ✓ bestanden |
| T-0829f3 Zusammenführen: Claude ändert die Auswahl der Person nicht | ✓ bestanden |
| T-0829f5 Design wechseln: dieselbe Wahl noch einmal geht ohne den Text weiter; ein kurzer Text braucht keine Frage und ist danach gesichert | ✓ bestanden |
| T-0829f5 Graue Standardknöpfe sind auch unter der Maus und gedrückt lesbar, und gedrückt sieht anders aus als in Ruhe | ✓ bestanden |
| T-0829f5 KI: sie darf Sammlungen und Schlagwörter ergänzen, aber keine entfernen oder umbenennen – auch nicht in der Liste des Dokuments | ✓ bestanden |
| T-0829f5 Lernen: „Nochmal“, „Schwer“, „Gut“, „Leicht“ sind lesbar – in Ruhe, unter der Maus und gedrückt | ✓ bestanden |
| T-0829f5 Nach „Trotzdem schließen“ steht die Meldung „zu lang“ nicht mehr da | ✓ bestanden |
| T-0829f5 Projektdaten mit Tippfehler: Meldung auf Deutsch mit Zeile und Stelle, der eingefügte Text bleibt im Feld | ✓ bestanden |
| T-0829f5 Rückgängig nähme die neue Quelle samt zu langer Notiz weg: auch beim zweiten Klick fragt Trendo erst | ✓ bestanden |
| T-0829f5 Windows stellt von selbst auf hell um: Trendo wartet mit dem Umbau, solange ein Text nicht passt, und holt ihn danach nach | ✓ bestanden |
| T-0829f5 Zu langer Text in einem Fenster dahinter: Design, Stil, Farbe und „Neu aufbauen“ fragen erst nach; nichts ist umgestellt, der Text steht noch da | ✓ bestanden |
| T-0829f5 Zu langer Text: die Antwort auf einen Befehl geht auch nur mit der Tastatur; Claude darf sie nicht geben | ✓ bestanden |
| T-0829f5 Zu langer Text: „Neues Dokument“, „Quelle löschen“ und „Neue Quelle“ fragen nach; der Knopf „Ohne diesen Text weiter“ führt den Befehl aus | ✓ bestanden |
| T-0829f5 Zu langer Text: „Quelle entfernen“ per Maus fragt beim ersten Klick; „Text verbessern“ lässt alles stehen | ✓ bestanden |
| T-0829f5 „Sicher recherchieren“: Lesetext, Überschriften, Markierungen und Links sind in jedem Stil lesbar | ✓ bestanden |
| T-0829f6 Claude, zweistufig über die Brücke: Herkunft auf KI umschreiben oder Angaben leeren und dann entfernen geht nicht; auch „Rückgängig“ nimmt keine Quelle und kein Schlagwort der Person weg | ✓ bestanden |
| T-0829f6 Doppelklick bei zu langem Text: Der erste Klick stellt die Frage, der zweite beantwortet sie nicht – Text, Dokumente und Frage bleiben | ✓ bestanden |
| T-0829f6 Lernen: Das Diagramm „Nächste 7 Tage“ passt zum Design und ist in jedem Stil lesbar | ✓ bestanden |
| T-0829f6 Startseite: Name, Datum, Uhrzeit und die Marken „Einrichten“, „Optional“, „Bereit“ sind in jedem Stil lesbar | ✓ bestanden |
| T-0829f6 Strg+W gehalten oder schnell doppelt getippt bei zu langem Text: Das Dokument bleibt offen, der Text steht noch da | ✓ bestanden |
| T-0829f6 Terminbuchung, Dauer „abc?“: Design-Wechsel fragt erst, der Text bleibt; „Text verbessern“ und „Ohne diesen Text weiter“ wirken | ✓ bestanden |
| T-0829f6 Trendo schließen oder Design wechseln, zweimal kurz hintereinander: fragt nur, verwirft nichts | ✓ bestanden |
| T-0829f6 Windows hat hell/dunkel gewechselt und Trendo wartet: Wird dieselbe Seite neu gezeichnet, bleibt der Text, und der Umbau wartet weiter | ✓ bestanden |
| T-0829f6 Zwei zu lange Felder und ein Befehl: Die Frage nennt alles, was verworfen würde | ✓ bestanden |
| T-0829f6 Zwei zu lange Felder und ein Design-Wechsel: eine Frage nennt beide, beide Texte bleiben stehen, die Antwort gilt für beide | ✓ bestanden |
| T-0829f6 Zwei zu lange Felder: Der Weg in die Einstellungen fragt einmal und nennt beide; „Ohne diesen Text weiter“ geht hin, dieselbe Wahl später noch einmal auch | ✓ bestanden |
| T-0829f6 Zweiter schneller Klick oder Enter trifft „Ohne diesen Text weiter“ oder „Trotzdem schließen“: zählt nicht | ✓ bestanden |
| T-0830d Quellen: Sammlung umbenennen, Autosicherung, Escape – die Sammlung heißt wieder wie vorher und bleibt gewählt | ✓ bestanden |
| T-0833 KI-Weg Bilder: Löschen per Knopf und per Menü „Bild > In den Papierkorb“ zeigt die Zustimmungskarte; Nein lässt jede Datei byte-gleich, Ja legt genau das gezeigte Bild weg | ✓ bestanden |
| X-07 echt: KI-Auftrag „Quelle holen“ lädt nach Freigabe ein HDRI von Poly Haven mit Beleg je Datei (übersprungen nur ohne Internet) | ✓ bestanden |
