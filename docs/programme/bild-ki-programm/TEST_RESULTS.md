# Bilder mit KI – Testergebnisse

Studio: Bilder mit KI (STUDIO-IMAGEAI-01) · Bereich: KI & Automatik · Seite: `bild-ki-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 64 · Fehlgeschlagen 0 · Übersprungen 2 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Bilder mit KI: ohne Bild-KI klarer Hinweis, gesperrte Beschreibung, Varianten mit Herkunftsnachweis, Galerie und ZIP | ✓ bestanden |
| T-0738 Belege: Benutzerordner (auch URL-kodiert), bloßer Benutzername, Rechnername und ANSI-Steuerfolgen werden entfernt | ✓ bestanden |
| T-0738 Bilder mit KI: fehlt die Bild-KI, nennt die App Programm und Modell einzeln und führt zur KI-Bibliothek | ✓ bestanden |
| T-0738 ECHT Bilder mit KI: Klick auf „Bilder malen“ → sd-cli dieses PCs → PNG im Projekt (nur mit TRENDO_ECHT_KI) | übersprungen |
| T-0738 ECHT Trendo Musik: Klick auf „Erstellen“ → ACE-Step dieses PCs → 30-s-Lied in der Bibliothek (nur mit TRENDO_ECHT_KI) | übersprungen |
| T-0738 Trendo Musik: der Hinweis unter „Erstellen“ nennt die gemessene Dauer statt „unter einer Minute“ | ✓ bestanden |
| T-0790 KI-Bibliothek „Ausprobieren“ mit FLUX.2 klein: sd-cli bekommt --diffusion-model/--vae/--llm, 4 Schritte, cfg 1.0, 1024 × 1024, --offload-to-cpu | ✓ bestanden |
| T-0790 KI-Bibliothek: SDXL/SD Turbo zeigen den Stability-Lizenzhinweis deutlich auf der Karte, FLUX.2 klein steht zuerst mit „Apache-2.0“ | ✓ bestanden |
| T-0790 Kein Automatismus: liegt nur SDXL Turbo da, fehlt der Bild-KI ein Modell – erst „Für Bilder zulassen“ (zweimal klicken) gibt es frei, mit Lizenzhinweis im Studio | ✓ bestanden |
| T-0790 M2: ohne Grafikkarte meldet „Bilder mit KI“ das sofort mit geschätzter Dauer; „Abbrechen“ beendet den Lauf, kein Bild, keine weiteren Bilder | ✓ bestanden |
| T-0790 M2b Ideenskizze (Künstlerstudio): ohne Grafikkarte Warnung mit Dauer, „Abbrechen“ beendet sd-cli | ✓ bestanden |
| T-0790 M2b Musik-Cover: ohne Grafikkarte Warnung mit Dauer, „Cover abbrechen“ beendet sd-cli, altes Cover bleibt | ✓ bestanden |
| T-0790 M2b Musikvideo: Figurenbild ohne Grafikkarte – Warnung im Status, „Abbrechen“ beendet den laufenden sd-cli-Prozess | ✓ bestanden |
| T-0790 M2b Storyboard (Film): ohne Grafikkarte Warnung mit Dauer, „Abbrechen“ beendet sd-cli, kein Bild | ✓ bestanden |
| T-0790 M2b Szenenbilder (Videos mit KI): ohne Grafikkarte Warnung mit Dauer, „Abbrechen“ – keine weiteren Szenen | ✓ bestanden |
| T-0790 M3/N4: Musikvideo mit zugelassenem SDXL Turbo – Lizenzhinweis im Bereich und in der Abschlussmeldung, Herkunft neben Figuren- und Startbild | ✓ bestanden |
| T-0790 M3: Claude-Ausweichweg „bild“ mit zugelassenem SDXL Turbo – Bild entsteht, die Rückmeldung trägt den Lizenzhinweis; mit FLUX.2 klein keiner | ✓ bestanden |
| T-0790 N6: nur die gekennzeichneten T-0790-Hinweise bleiben in „Einfach“ ungekürzt – ältere „…-license“-Elemente wie auf main | ✓ bestanden |
| T-0813 K2 M-a Bildstudio „Neuestes Bild (.png)“: schreibt auch „….png.json“ – liegt nur diese Begleitdatei schon da, bleibt sie byte-gleich und Bild und Nachweis bekommen gemeinsam „(2)“ (T-0825d) | ✓ bestanden |
| T-0822: ohne Knopfleiste – Hauptschritt in der Kopfzeile löst denselben Befehl aus wie der Menüeintrag, „Jetzt einrichten“ steht als Hinweiszeile und im Menü, Verlauf und Projektdaten öffnen aus dem Menü, Claude darf die Befehle weiter bedienen | ✓ bestanden |
| T-0829f Bilder: Dokument schließen bricht den Lauf ab, schreibt nichts mehr hinein und meldet keinen Erfolg; ein anderes Dokument kann danach malen | ✓ bestanden |
| T-0829f Bilder: Getipptes zählt sofort beim Klick, jedes Bild behält alle Einstellungen; Auswahl im Verlauf, gleicher Startwert, Varianten, Einstellungen übernehmen | ✓ bestanden |
| T-0829f Bilder: Löschen legt Bild und Nachweis in den Papierkorb; geht das nicht, bleibt alles da und Trendo sagt es | ✓ bestanden |
| T-0829f Bilder: Verlauf, großes Bild und Einstellungen nebeneinander, schmal untereinander; Arbeitsfläche gemeldet; ohne Knopfleiste ist „Bilder malen“ der eine goldene Knopf | ✓ bestanden |
| T-0829f Bilder: Weiterarbeiten gibt sd-cli das Ausgangsbild mit, Original und Beschreibung bleiben; mit SDXL Turbo sagt Trendo, dass es nicht geht | ✓ bestanden |
| T-0829f Bilder: Zeitüberschreitung heißt auch so (kein zweiter Versuch, kein „Abgebrochen“), ein Fehler zeigt kein Platzhalterbild | ✓ bestanden |
| T-0829f Bilder: der Fortschritt kommt aus den Zeilen von sd-cli, weitertippen stört nicht, „Abbrechen“ lässt fertige Bilder liegen | ✓ bestanden |
| T-0829f Bilder: ein Lauf gehört zu seinem Dokument – im anderen steht nur ein Hinweis, das fertige Bild landet im richtigen | ✓ bestanden |
| T-0829f Bilder: ein altes Dokument lädt unverändert – fester Startwert bleibt, die Galerie ist da, Ansehen ändert nichts | ✓ bestanden |
| T-0829f Bilder: eine offene Beschreibung geht auf keinem Weg verloren (Speichern, Menü-Stand, Rückgängig, Schließen, Fenster zu, anderes Dokument) | ✓ bestanden |
| T-0829f Bilder: fremde Pfade, fehlende, kaputte und riesige Bilder frieren nichts ein und werden benannt; der Pfad im Netz wird nie angefasst | ✓ bestanden |
| T-0829f Bilder: in jedem Stil und Design bedienbar – jedes Element hat einen Namen, Text mindestens 4,5 : 1 (Bilder zum Ansehen) | ✓ bestanden |
| T-0829f Bilder: ohne eingerichtete Bild-KI steht da, was fehlt und was zu tun ist; der Knopf führt in die KI-Bibliothek | ✓ bestanden |
| T-0829f KI-Weg Bilder: Export der KI geht nur in den Projektordner und nur mit eigenen Bildern; der Entscheid „trotz Prozessor weiterlaufen“ gehört der Person | ✓ bestanden |
| T-0829f KI-Weg Bilder: Malen ist frei und das Ergebnis bleibt im Verlauf; die Schutzregeln für Inhalte gelten auch für die KI; Löschen nur mit Zustimmung, dann ist auch der Eintrag weg | ✓ bestanden |
| T-0829f KI-Weg Bilder: Verlauf, Ausgangsbild und Bildordner ändert die KI nicht; Modell, Startwert und Herkunft jedes Bildes bleiben, wie sie beim Malen aufgeschrieben wurden | ✓ bestanden |
| T-0829f KI-Weg Quellen: Anhang öffnen, Datei einlesen, Datei anhängen, Adresse öffnen, DOI abrufen und „geprüft“ startet nur die Person – als Knopf, Befehl und direkt, auch mit Zustimmung | ✓ bestanden |
| T-0829f KI-Weg Quellen: Entwürfe (drafts) ändert die KI auf keinem Weg – Feld, Teilstück, Schlüssel umbenannt, gelöscht, Textfeld, ganzes Dokument | ✓ bestanden |
| T-0829f KI-Weg Quellen: Herkunft, Notizen und Anhänge – nichts Erfundenes ohne Kennzeichen, keine fremde Notiz überschrieben, kein Dateipfad von der KI; gekennzeichnete Angaben gehen | ✓ bestanden |
| T-0829f KI-Weg Quellen: frei bleibt, was nur das Dokument ordnet oder in den Projektordner schreibt – Stil, Aus der Recherche, Export unter freiem Namen | ✓ bestanden |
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
| T-0833 KI-Weg Bilder: Löschen per Knopf und per Menü „Bild > In den Papierkorb“ zeigt die Zustimmungskarte; Nein lässt jede Datei byte-gleich, Ja legt genau das gezeigte Bild weg | ✓ bestanden |
