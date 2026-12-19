# Karten & Einladungen – Testplan

Studio: Karten & Einladungen (STUDIO-CARDS-01) · Bereich: Arbeiten & Büro · Seite: `karten-programm` · Stand: 0.9.154 (Stand 8272234)

39 Tests sprechen dieses Programm an.

- Arbeiten & Büro A: alle drei Studios haben eine eigene Seite und öffnen ihre Vorlagen
- Karten: Seite wählen, Text anklicken und ändern, neuer Text, Gäste eintragen und Antwort wählen, Format wechseln, Druck-PDF und Serienkarten, CSV
- STUDIO-CARDS-01 Adapter: Karte aus Anlass anlegen, Platzhalter füllen, Gäste zählen – ohne Nebenwirkung, Pflichtfeld Anlass
- T-0705 Absturz in allen sieben Büro-Studios: Änderung per Klick, Sicherungstakt (≤ 20 s), Fenster stirbt ohne Speichern – das neue Fenster bietet „Wiederherstellen“ an und bringt jede Änderung zurück
- T-0705 Echtlauf Karten und Verträge: Druck-PDF der Karte und Kündigungsschreiben – qpdf prüft, LibreOffice öffnet beide; Kalenderdatei mit Erinnerung protokolliert
- T-0705 Formulare, Verträge, Bewerbung, Karten: Datei auf die Arbeitsfläche ziehen öffnet bzw. hängt an; Rechtsklick am Vertrag schreibt die Kündigung als PDF
- T-0705 Klick bis Datei – Karten: Vorlage unverändert, „Text anpassen“ klappt die Eigenschaften auf, eigener Text getippt, Druck-PDF enthält ihn
- T-0829a Karten: Doppelklick schreibt direkt auf der Karte, Esc übernimmt; leerer Text verschwindet
- T-0829a Karten: Druck-PDF und Arbeitsfläche stimmen überein – Textblöcke liegen auf ±0,6 mm an derselben Stelle, auch verschoben und umbrochen
- T-0829a Karten: Ebenen – am Griff ziehen ordnet um, Pfeiltaste ebenso, Auge blendet aus (auch im PDF-Dokument), Schloss sperrt gegen Ziehen
- T-0829a Karten: Form rastet beim Ziehen an der Seitenmitte ein und zeigt die Linie; mit Alt bleibt sie frei
- T-0829a Karten: Seitengriff ändert die Textbreite (Umbruch), Eckgriff die Schriftgröße, runder Griff dreht
- T-0829a Karten: Text mit der Maus ziehen, Strg+Z holt ihn zurück, Pfeiltaste schiebt 1 mm, Entf löscht
- T-0829a Karten: Umschalt-Klick und Rahmen wählen mehrere, gemeinsam ziehen, gruppieren, Schriftfarbe für beide; Strg+A
- T-0829a Karten: Vorlage links wechselt die Gestaltung, Gäste bleiben; Bild auf der Karte wird freies Element, Maße rechts in Millimetern
- T-0829a Karten: in „Einfach“ öffnen sich die Eigenschaften beim Anklicken eines Textes; Umschläge aus der Gästeliste
- T-0829a2 (1) Autosichern bei offenem Feld: der Text steht in der Datei, das Feld bleibt offen und man schreibt weiter; alles zusammen ist ein Rückgängig-Schritt
- T-0829a2 (1) Fenster schließen bei offenem Feld: der Text steht in der Datei
- T-0829a2 (1) Notsicherung (automatisches Speichern aus) nimmt den Text aus dem offenen Feld mit
- T-0829a2 (1) Strg+W bei offenem Feld: der Text steht in der Datei (automatisches Speichern) bzw. in der Notsicherung
- T-0829a2 (1) Zeitgeber: eine Sekunde nach dem Tippen steht der Text im Dokument, das Feld bleibt offen
- T-0829a2 (1, 3) Datei ▸ Speichern bei offenem Feld: der Text steht in der Datei
- T-0829a2 (1, 3) Strg+S bei offenem Feld: der Text steht in der Datei, erst dann heißt es „Gespeichert“
- T-0829a2 (1, 4) Anderes Dokument wählen bei offenem Feld: der Text bleibt im richtigen Dokument, die Fläche zeigt das gewählte
- T-0829a2 (2) Bearbeiten ▸ Rückgängig bei offenem Feld nimmt genau das Getippte zurück, Wiederholen bringt es wieder; ohne Änderung bleibt Wiederholen erhalten
- T-0829a2 (3) Datei ▸ Exportieren bei offenem Feld: die Ausgabe enthält den Text
- T-0829a2 (4) Ein Feld des verdeckten Dokuments zeichnet nie über das sichtbare – Bewerbung und Karten
- T-0829a2 108-Megapixel-Foto: die Oberfläche bleibt frei, eingefügt wird eine Kopie in Druckgröße, Neuzeichnen geht sofort
- T-0829a2 Erster Klick nach dem Schreiben wirkt: Bewerbung – linke Liste, linkes Feld (Cursor bleibt dort, Anzeige zieht nach) und Ansicht wechseln
- T-0829a2 Erster Klick nach dem Schreiben wirkt: Karten „＋ Text“ und Seitenwechsel
- T-0829a2 Handyfoto mit Drehangabe steht im PDF aufrecht
- T-0829a2 Kaputte Bilder werden nie eingefügt – Meldung mit Dateiname (Bewerbungsfoto, Anlage, Kartenhintergrund, freies Kartenbild)
- T-0829a2 Selbst eingefügt von einem Netzort oder über eine Verknüpfung: Foto, Kartenbild und PDF-Anlage kommen als Kopie in den Arbeitsordner und funktionieren weiter
- T-0829a2 Sicherheit Bewerbung: Öffnen, Ansehen und Ausgeben fasst Foto und Anlage auf einem anderen Rechner nicht an; Meldung am Foto, der Pfad bleibt
- T-0829a2 Sicherheit Karten: Fläche, Seitenstreifen, Prüfung und PDF fassen das Bild auf einem anderen Rechner nicht an; Meldung am Bild, der Pfad bleibt
- T-0829a2 WebP mit der Endung .png: als Foto und auf der Karte einsetzbar, beide PDFs entstehen
- T-0829a2 Zeichen ohne Schrift: der PDF-Export bricht mit klarer Meldung ab, statt leere Kästchen zu drucken
- T-0829a2 „Professionell“: im Auslieferungszustand keine Knopfleiste, die Seite hat den Platz; auch mit eingeschalteter Leiste bleibt knapp die halbe Fensterhöhe für die Seite
- T-0829e5: der Doppelklick des Tests öffnet das Kartenfeld auch, wenn der Rechner zwischen den Klicks 700 ms hängt
