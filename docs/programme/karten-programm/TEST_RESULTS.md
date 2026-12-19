# Karten & Einladungen – Testergebnisse

Studio: Karten & Einladungen (STUDIO-CARDS-01) · Bereich: Arbeiten & Büro · Seite: `karten-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 38 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Arbeiten & Büro A: alle drei Studios haben eine eigene Seite und öffnen ihre Vorlagen | ✓ bestanden |
| Karten: Seite wählen, Text anklicken und ändern, neuer Text, Gäste eintragen und Antwort wählen, Format wechseln, Druck-PDF und Serienkarten, CSV | ✓ bestanden |
| STUDIO-CARDS-01 Adapter: Karte aus Anlass anlegen, Platzhalter füllen, Gäste zählen – ohne Nebenwirkung, Pflichtfeld Anlass | ✓ bestanden |
| T-0705 Absturz in allen sieben Büro-Studios: Änderung per Klick, Sicherungstakt (≤ 20 s), Fenster stirbt ohne Speichern – das neue Fenster bietet „Wiederherstellen“ an und bringt jede Änderung zurück | ✓ bestanden |
| T-0705 Echtlauf Karten und Verträge: Druck-PDF der Karte und Kündigungsschreiben – qpdf prüft, LibreOffice öffnet beide; Kalenderdatei mit Erinnerung protokolliert | übersprungen |
| T-0705 Formulare, Verträge, Bewerbung, Karten: Datei auf die Arbeitsfläche ziehen öffnet bzw. hängt an; Rechtsklick am Vertrag schreibt die Kündigung als PDF | ✓ bestanden |
| T-0705 Klick bis Datei – Karten: Vorlage unverändert, „Text anpassen“ klappt die Eigenschaften auf, eigener Text getippt, Druck-PDF enthält ihn | ✓ bestanden |
| T-0829a Karten: Doppelklick schreibt direkt auf der Karte, Esc übernimmt; leerer Text verschwindet | ✓ bestanden |
| T-0829a Karten: Druck-PDF und Arbeitsfläche stimmen überein – Textblöcke liegen auf ±0,6 mm an derselben Stelle, auch verschoben und umbrochen | ✓ bestanden |
| T-0829a Karten: Ebenen – am Griff ziehen ordnet um, Pfeiltaste ebenso, Auge blendet aus (auch im PDF-Dokument), Schloss sperrt gegen Ziehen | ✓ bestanden |
| T-0829a Karten: Form rastet beim Ziehen an der Seitenmitte ein und zeigt die Linie; mit Alt bleibt sie frei | ✓ bestanden |
| T-0829a Karten: Seitengriff ändert die Textbreite (Umbruch), Eckgriff die Schriftgröße, runder Griff dreht | ✓ bestanden |
| T-0829a Karten: Text mit der Maus ziehen, Strg+Z holt ihn zurück, Pfeiltaste schiebt 1 mm, Entf löscht | ✓ bestanden |
| T-0829a Karten: Umschalt-Klick und Rahmen wählen mehrere, gemeinsam ziehen, gruppieren, Schriftfarbe für beide; Strg+A | ✓ bestanden |
| T-0829a Karten: Vorlage links wechselt die Gestaltung, Gäste bleiben; Bild auf der Karte wird freies Element, Maße rechts in Millimetern | ✓ bestanden |
| T-0829a Karten: in „Einfach“ öffnen sich die Eigenschaften beim Anklicken eines Textes; Umschläge aus der Gästeliste | ✓ bestanden |
| T-0829a2 (1) Autosichern bei offenem Feld: der Text steht in der Datei, das Feld bleibt offen und man schreibt weiter; alles zusammen ist ein Rückgängig-Schritt | ✓ bestanden |
| T-0829a2 (1) Fenster schließen bei offenem Feld: der Text steht in der Datei | ✓ bestanden |
| T-0829a2 (1) Notsicherung (automatisches Speichern aus) nimmt den Text aus dem offenen Feld mit | ✓ bestanden |
| T-0829a2 (1) Strg+W bei offenem Feld: der Text steht in der Datei (automatisches Speichern) bzw. in der Notsicherung | ✓ bestanden |
| T-0829a2 (1) Zeitgeber: eine Sekunde nach dem Tippen steht der Text im Dokument, das Feld bleibt offen | ✓ bestanden |
| T-0829a2 (1, 3) Datei ▸ Speichern bei offenem Feld: der Text steht in der Datei | ✓ bestanden |
| T-0829a2 (1, 3) Strg+S bei offenem Feld: der Text steht in der Datei, erst dann heißt es „Gespeichert“ | ✓ bestanden |
| T-0829a2 (1, 4) Anderes Dokument wählen bei offenem Feld: der Text bleibt im richtigen Dokument, die Fläche zeigt das gewählte | ✓ bestanden |
| T-0829a2 (2) Bearbeiten ▸ Rückgängig bei offenem Feld nimmt genau das Getippte zurück, Wiederholen bringt es wieder; ohne Änderung bleibt Wiederholen erhalten | ✓ bestanden |
| T-0829a2 (3) Datei ▸ Exportieren bei offenem Feld: die Ausgabe enthält den Text | ✓ bestanden |
| T-0829a2 (4) Ein Feld des verdeckten Dokuments zeichnet nie über das sichtbare – Bewerbung und Karten | ✓ bestanden |
| T-0829a2 108-Megapixel-Foto: die Oberfläche bleibt frei, eingefügt wird eine Kopie in Druckgröße, Neuzeichnen geht sofort | ✓ bestanden |
| T-0829a2 Erster Klick nach dem Schreiben wirkt: Bewerbung – linke Liste, linkes Feld (Cursor bleibt dort, Anzeige zieht nach) und Ansicht wechseln | ✓ bestanden |
| T-0829a2 Erster Klick nach dem Schreiben wirkt: Karten „＋ Text“ und Seitenwechsel | ✓ bestanden |
| T-0829a2 Handyfoto mit Drehangabe steht im PDF aufrecht | ✓ bestanden |
| T-0829a2 Kaputte Bilder werden nie eingefügt – Meldung mit Dateiname (Bewerbungsfoto, Anlage, Kartenhintergrund, freies Kartenbild) | ✓ bestanden |
| T-0829a2 Selbst eingefügt von einem Netzort oder über eine Verknüpfung: Foto, Kartenbild und PDF-Anlage kommen als Kopie in den Arbeitsordner und funktionieren weiter | ✓ bestanden |
| T-0829a2 Sicherheit Bewerbung: Öffnen, Ansehen und Ausgeben fasst Foto und Anlage auf einem anderen Rechner nicht an; Meldung am Foto, der Pfad bleibt | ✓ bestanden |
| T-0829a2 Sicherheit Karten: Fläche, Seitenstreifen, Prüfung und PDF fassen das Bild auf einem anderen Rechner nicht an; Meldung am Bild, der Pfad bleibt | ✓ bestanden |
| T-0829a2 WebP mit der Endung .png: als Foto und auf der Karte einsetzbar, beide PDFs entstehen | ✓ bestanden |
| T-0829a2 Zeichen ohne Schrift: der PDF-Export bricht mit klarer Meldung ab, statt leere Kästchen zu drucken | ✓ bestanden |
| T-0829a2 „Professionell“: im Auslieferungszustand keine Knopfleiste, die Seite hat den Platz; auch mit eingeschalteter Leiste bleibt knapp die halbe Fensterhöhe für die Seite | ✓ bestanden |
| T-0829e5: der Doppelklick des Tests öffnet das Kartenfeld auch, wenn der Rechner zwischen den Klicks 700 ms hängt | ✓ bestanden |
