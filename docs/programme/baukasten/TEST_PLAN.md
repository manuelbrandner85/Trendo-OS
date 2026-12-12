# Baukasten – Testplan

Studio: Apps zusammenklicken (X-03) · Bereich: Entwickeln · Seite: `baukasten` · Stand: 0.9.142 (Stand 51ca3f0)

36 Tests sprechen dieses Programm an.

- App-Designer: Knopf aus der Leiste auf den ersten Baustein ziehen fügt ihn dort ein, Ziehen in der Vorschau sortiert um, Eigenschaften und Akzentfarbe wirken in der Vorschau, Rückgängig, ZIP
- Baukasten übernimmt die neue Seite ins Formular
- Claude im Studio: Fenster schließen schließt Claude
- Claude im Studio: wie Claude im Web – claude.ai im ganzen Fenster, kein Terminal; anmelden, Projekte des Studios anlegen, fortsetzen, entfernen
- Claude live: Webseite erscheint in der Vorschau, beim Ändern vorher/nachher – Behalten oder Zurücknehmen; Lieferformat index.html
- Claude-Chat: ohne Claude Code „einrichten“, ohne Anmeldung „Mit Claude anmelden“ – im Testmodus startet nie ein echtes Claude
- Claude-Chat: wie in Claude – erste Nachricht legt das Projekt an, Antwort mit Arbeitsschritten, Fortsetzen über die Sitzung, Zurücknehmen, Löschen in den Papierkorb
- Claude-Chat: „GitHub“ lädt das Projekt nach Ja als privates Repo hoch (gh-Ordner der Person); „Netlify“ nur im Web-Studio, veröffentlicht nach Ja
- T-0201: jedes Pfad- oder Ordnerfeld hat „Datei wählen …“ bzw. „Ordner wählen …“
- T-0316: Studio – „Claude“ immer in der Auftragsleiste; das Claude-Projekt des Studios trägt seine Rolle, kein Terminal
- T-0716 Baukasten: Farbe (gespeichert) + Text getippt – Rückgängig/Wiederholen der Hülle, Notsicherung, Sperre, Karte, Zurückholen in das Feld, Enter speichert
- T-0716 Baukasten: Rückgängig hat jetzt die Grenze der Hülle (100 Schritte) – vorher eigener Stapel ohne Grenze
- T-0716 Menüleiste (T-0710) auf Baukasten und Anlagen-Monitor (Fahrzeugbuch mit T-0720 entfernt): „Bearbeiten“ ruft Rückgängig/Wiederholen der Hülle
- T-0718 UI Baukasten: „Veröffentlichen …“ fragt im echten Dialog; nach Ja liegt die Seite im Zielordner, Prüfung grün
- T-0765 (UI): KI „seite.schreiben“ ändert die App im Projekt – im Baukasten sichtbar und mit einem Klick rückgängig, Seiten und Daten bleiben
- T-0765 (UI): erster Schritt → Vorlage Einkaufsliste → Seite wechseln → Doppelklick-Text → Rückgängig/Wiederholen → Seiten verwalten → Knopf-Ziel → Felder → Export → ZIP wieder öffnen
- T-0765 Gegenprüfung (UI): eine goldene Hauptaktion je Zustand, Speicher-Hinweis, zu große ZIP wird sichtbar abgelehnt, Import überschreibt nichts und schreibt bei neuerer seite.json gar nichts
- T-0799 K3: Claude-Steuerung findet „Ordner mit fertiger Seite“ und „Veröffentlichen …“ im Überlauf „Mehr“ über Name und Beschriftung
- T-0799 Korrekturrunde 2 (M1): gesperrter oder unsichtbarer Öffner „Mehr“ – seine Einträge sind für Claude weder in seite_lesen noch per klicken erreichbar; gesperrtes Eltern-Menü sperrt die Kinder
- T-0799 P3: App-Baukasten bei 1600 px – Werkzeugleiste einzeilig (gleiche Oberkante), alle Befehle erreichbar; schmal bricht sie sauber um, nichts abgeschnitten
- T-0800 (6): Plan-Weg sieht „Mehr ▾ → Ordner mit fertiger Seite“, Claude bekommt den Eintrag mit, „Ausführen“ löst ihn aus (fertige Seite geschrieben, Ordner geöffnet)
- T-0800 (6): gesperrter oder unsichtbarer Öffner „Mehr“ – der Eintrag fehlt im Plan-Weg, Claude-Schritte darauf fallen weg; wird der Öffner nach dem Plan gesperrt, läuft der Schritt nicht
- T-0800 (6): „Veröffentlichen …“ im Plan – als „wirkt nach außen“ markiert, läuft auch „ohne Klicks“ nie von selbst; „Nein“ veröffentlicht nichts
- T-0800 K1 (a): alle Programme – Plan-Weg und Brücke zeigen keine Beschriftung „Avalonia.…“ oder mit Zugriffs-„_“; jeder Menüeintrag bekommt mindestens dieselbe Warnung und Zustimmung wie der Knopf, den er spiegelt
- T-0800 K1 (b): „Löschen“ aus der Menüleiste von „Schnitt“ läuft bei „ohne Klicks“ nicht von selbst
- T-0800 K1 (c): Claude bekommt in Hülle-Programmen die echten Knöpfe – Menüeinträge verdrängen sie nicht
- T-0800 K1: Beschriftung von Menüköpfen wie in der Hülle (Raster mit Kürzel), im Systemstil (MenuHeader) und mit Zugriffszeichen
- T-0802 B1: Knopf selbst bedienbar, Elternfläche ausgeblendet oder gesperrt – Plan meldet „nicht bedienbar“ statt „erledigt“, gesperrt fehlt er im Seitenlesen, die Brücke lehnt ab
- T-0802 B2: 150 Knöpfe auf der Seite – jeder steht im Prompt (über 100 kompakt nur mit Namen) und ist per Plan ausführbar
- T-0802 K-M1: Knopf in eingeklapptem Bereich (Expander) – gelistet, aber „nicht bedienbar“; Plan „aufklappen, dann drücken“ geht; Brücke ebenso
- T-0802 K1: wird der Knopf während der Anzeige-Pause ausgeblendet, prüft der Plan direkt vor dem Klick erneut – „nicht bedienbar“, nichts gedrückt
- T-0805 P3: ohne Trendo-Brücke („ohne Klicks“ aus) verweist der Claude-Prompt nicht auf das Werkzeug „seite_lesen“ (vorher nur abhängig vom Limit)
- Trendo-Agent: Los → eine Rückfrage als Knopf → Umsetzen, Prüfung findet Fehler, bessert selbst nach → „Behalten?“; Nein stellt alles wieder her, Ja behält
- X-03 (UI): Baustein hinzufügen, verschieben, entfernen, veröffentlichen
- X-03: Bausteine werden zu sicherem HTML, Reihenfolge änderbar, Speichern und Laden
- X-03: Veröffentlichen schreibt index.html und kopiert lokale Bilder mit
