# Baukasten – Testergebnisse

Studio: Apps zusammenklicken (X-03) · Bereich: Entwickeln · Seite: `baukasten` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 44 · Fehlgeschlagen 0 · Übersprungen 0 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| App-Designer: Knopf aus der Leiste auf den ersten Baustein ziehen fügt ihn dort ein, Ziehen in der Vorschau sortiert um, Eigenschaften und Akzentfarbe wirken in der Vorschau, Rückgängig, ZIP | ✓ bestanden |
| Baukasten übernimmt die neue Seite ins Formular | ✓ bestanden |
| Claude im Studio: Fenster schließen schließt Claude | ✓ bestanden |
| Claude im Studio: wie Claude im Web – claude.ai im ganzen Fenster, kein Terminal; anmelden, Projekte des Studios anlegen, fortsetzen, entfernen | ✓ bestanden |
| Claude live: Webseite erscheint in der Vorschau, beim Ändern vorher/nachher – Behalten oder Zurücknehmen; Lieferformat index.html | ✓ bestanden |
| Claude-Chat: ohne Claude Code „einrichten“, ohne Anmeldung „Mit Claude anmelden“ – im Testmodus startet nie ein echtes Claude | ✓ bestanden |
| Claude-Chat: wie in Claude – erste Nachricht legt das Projekt an, Antwort mit Arbeitsschritten, Fortsetzen über die Sitzung, Zurücknehmen, Löschen in den Papierkorb | ✓ bestanden |
| Claude-Chat: „GitHub“ lädt das Projekt nach Ja als privates Repo hoch (gh-Ordner der Person); „Netlify“ nur im Web-Studio, veröffentlicht nach Ja | ✓ bestanden |
| T-0201: jedes Pfad- oder Ordnerfeld hat „Datei wählen …“ bzw. „Ordner wählen …“ | ✓ bestanden |
| T-0316: Studio – „Claude“ immer in der Auftragsleiste; das Claude-Projekt des Studios trägt seine Rolle, kein Terminal | ✓ bestanden |
| T-0716 Baukasten: Farbe (gespeichert) + Text getippt – Rückgängig/Wiederholen der Hülle, Notsicherung, Sperre, Karte, Zurückholen in das Feld, Enter speichert | ✓ bestanden |
| T-0716 Baukasten: Rückgängig hat jetzt die Grenze der Hülle (100 Schritte) – vorher eigener Stapel ohne Grenze | ✓ bestanden |
| T-0716 Menüleiste (T-0710) auf Baukasten und Anlagen-Monitor (Fahrzeugbuch mit T-0720 entfernt): „Bearbeiten“ ruft Rückgängig/Wiederholen der Hülle | ✓ bestanden |
| T-0718 UI Baukasten: „Veröffentlichen …“ fragt im echten Dialog; nach Ja liegt die Seite im Zielordner, Prüfung grün | ✓ bestanden |
| T-0765 (UI): KI „seite.schreiben“ ändert die App im Projekt – im Baukasten sichtbar und mit einem Klick rückgängig, Seiten und Daten bleiben | ✓ bestanden |
| T-0765 (UI): erster Schritt → Vorlage Einkaufsliste → Seite wechseln → Doppelklick-Text → Rückgängig/Wiederholen → Seiten verwalten → Knopf-Ziel → Felder → Export → ZIP wieder öffnen | ✓ bestanden |
| T-0765 Gegenprüfung (UI): eine goldene Hauptaktion je Zustand, Speicher-Hinweis, zu große ZIP wird sichtbar abgelehnt, Import überschreibt nichts und schreibt bei neuerer seite.json gar nichts | ✓ bestanden |
| T-0799 K3: Claude-Steuerung findet „Ordner mit fertiger Seite“ und „Veröffentlichen …“ im Überlauf „Mehr“ über Name und Beschriftung | ✓ bestanden |
| T-0799 Korrekturrunde 2 (M1): gesperrter oder unsichtbarer Öffner „Mehr“ – seine Einträge sind für Claude weder in seite_lesen noch per klicken erreichbar; gesperrtes Eltern-Menü sperrt die Kinder | ✓ bestanden |
| T-0799 P3: App-Baukasten bei 1600 px – Werkzeugleiste einzeilig (gleiche Oberkante), alle Befehle erreichbar; schmal bricht sie sauber um, nichts abgeschnitten | ✓ bestanden |
| T-0800 (6): Plan-Weg sieht „Mehr ▾ → Ordner mit fertiger Seite“, Claude bekommt den Eintrag mit, „Ausführen“ löst ihn aus (fertige Seite geschrieben, Ordner geöffnet) | ✓ bestanden |
| T-0800 (6): gesperrter oder unsichtbarer Öffner „Mehr“ – der Eintrag fehlt im Plan-Weg, Claude-Schritte darauf fallen weg; wird der Öffner nach dem Plan gesperrt, läuft der Schritt nicht | ✓ bestanden |
| T-0800 (6): „Veröffentlichen …“ im Plan – als „wirkt nach außen“ markiert, läuft auch „ohne Klicks“ nie von selbst; „Nein“ veröffentlicht nichts | ✓ bestanden |
| T-0800 K1 (a): alle Programme – Plan-Weg und Brücke zeigen keine Beschriftung „Avalonia.…“ oder mit Zugriffs-„_“; jeder Menüeintrag bekommt mindestens dieselbe Warnung und Zustimmung wie der Knopf, den er spiegelt | ✓ bestanden |
| T-0800 K1 (b): „Löschen“ aus der Menüleiste von „Schnitt“ läuft bei „ohne Klicks“ nicht von selbst | ✓ bestanden |
| T-0800 K1 (c): Claude bekommt in Hülle-Programmen die echten Knöpfe – Menüeinträge verdrängen sie nicht | ✓ bestanden |
| T-0800 K1: Beschriftung von Menüköpfen wie in der Hülle (Raster mit Kürzel), im Systemstil (MenuHeader) und mit Zugriffszeichen | ✓ bestanden |
| T-0802 B1: Knopf selbst bedienbar, Elternfläche ausgeblendet oder gesperrt – Plan meldet „nicht bedienbar“ statt „erledigt“, gesperrt fehlt er im Seitenlesen, die Brücke lehnt ab | ✓ bestanden |
| T-0802 B2: 150 Knöpfe auf der Seite – jeder steht im Prompt (über 100 kompakt nur mit Namen) und ist per Plan ausführbar | ✓ bestanden |
| T-0802 K-M1: Knopf in eingeklapptem Bereich (Expander) – gelistet, aber „nicht bedienbar“; Plan „aufklappen, dann drücken“ geht; Brücke ebenso | ✓ bestanden |
| T-0802 K1: wird der Knopf während der Anzeige-Pause ausgeblendet, prüft der Plan direkt vor dem Klick erneut – „nicht bedienbar“, nichts gedrückt | ✓ bestanden |
| T-0805 P3: ohne Trendo-Brücke („ohne Klicks“ aus) verweist der Claude-Prompt nicht auf das Werkzeug „seite_lesen“ (vorher nur abhängig vom Limit) | ✓ bestanden |
| T-0830c (2) Alle Programme der Hülle: drei Autosicherungen während einer Eingabe ergeben höchstens einen Rückgängig-Schritt, und Escape wirkt danach wie ohne Autosicherung | ✓ bestanden |
| T-0830c (2) Escape verwirft das Getippte auch nach einer oder mehreren Autosicherungen, im Dokument und in der Datei; es bleibt kein Rückgängig-Schritt zurück | ✓ bestanden |
| T-0830c (2) Fünf Autosicherungen während einer Eingabe sind ein Rückgängig-Schritt, ob mit Enter oder mit einem Klick daneben beendet; danach beginnt ein neuer | ✓ bestanden |
| T-0830c (2) Nach einer Autosicherung wieder den alten Wert getippt und verlassen: der alte Wert gilt | ✓ bestanden |
| T-0830c (3) Baukasten: wird ein anderer Baustein eingefügt, solange ein Text offen ist, schreibt das Feld weiter in seinen eigenen Baustein | ✓ bestanden |
| T-0830c (3) Folie: ein geleerter Bild-Platzhalter verschwindet erst beim Verlassen; weder Autosichern noch Weitertippen trifft das nächste Objekt | ✓ bestanden |
| T-0830c (3) Folie: wird die Reihenfolge der Objekte geändert, solange ein Textfeld offen ist (Claude, Handy), schreibt es weiter in sein eigenes Objekt; ist das Objekt weg, in keins | ✓ bestanden |
| T-0830c (3) Tabelle: kommt eine Zeile dazu oder wechselt das Blatt, solange die Zelle offen ist, landet der Text in der richtigen Zelle | ✓ bestanden |
| Trendo-Agent: Los → eine Rückfrage als Knopf → Umsetzen, Prüfung findet Fehler, bessert selbst nach → „Behalten?“; Nein stellt alles wieder her, Ja behält | ✓ bestanden |
| X-03 (UI): Baustein hinzufügen, verschieben, entfernen, veröffentlichen | ✓ bestanden |
| X-03: Bausteine werden zu sicherem HTML, Reihenfolge änderbar, Speichern und Laden | ✓ bestanden |
| X-03: Veröffentlichen schreibt index.html und kopiert lokale Bilder mit | ✓ bestanden |
