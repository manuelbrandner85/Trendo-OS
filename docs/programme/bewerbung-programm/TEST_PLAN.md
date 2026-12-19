# Bewerbung & Lebenslauf – Testplan

Studio: Bewerbung & Lebenslauf (STUDIO-CV-01) · Bereich: Arbeiten & Büro · Seite: `bewerbung-programm` · Stand: 0.9.154 (Stand 8272234)

44 Tests sprechen dieses Programm an.

- Arbeiten & Büro A: alle drei Studios haben eine eigene Seite und öffnen ihre Vorlagen
- Bewerbung: Anschreiben – Entwurf ohne KI, Stichwörter der Anzeige, mit KI (Ersatz im Test), an „Briefe schreiben“; Mappe mit Anlage; Übersicht mit Frist
- Bewerbung: Prüfen, Feld tippen → Prüfung meldet falsches Datum, Station löschen und Rückgängig, Layout wählen, Exporte PDF/DOCX/ATS
- STUDIO-CV-01 Adapter: Lebenslauf aus Stichpunkten prüfen, ATS-Fassung und Abgleich – ohne Nebenwirkung, Pflichtfeld Name
- T-0705 Absturz in allen sieben Büro-Studios: Änderung per Klick, Sicherungstakt (≤ 20 s), Fenster stirbt ohne Speichern – das neue Fenster bietet „Wiederherstellen“ an und bringt jede Änderung zurück
- T-0705 Echtlauf Bewerbung: Zeugnis-PDF von LibreOffice als Anlage ablegen, Lebenslauf als Word und PDF, Mappe als PDF – LibreOffice öffnet das DOCX, qpdf prüft PDF und Mappe (Anlage hinten)
- T-0705 Formulare, Verträge, Bewerbung, Karten: Datei auf die Arbeitsfläche ziehen öffnet bzw. hängt an; Rechtsklick am Vertrag schreibt die Kündigung als PDF
- T-0705 Klick bis Datei – Bewerbung: leerer Lebenslauf, „Namen eintragen“ holt das Namensfeld, Name getippt, Export PDF und Word enthalten ihn
- T-0829a Bewerbung: Abschnitt am Griff nach oben ziehen ändert die Seite, Auge blendet aus, Pfeiltaste verschiebt, alles rückgängig
- T-0829a Bewerbung: Anschreiben auf der Seite schreiben – der Entwurf wird zum eigenen Text, Betreff ändert die Stelle; PDF hat dieselben Seiten
- T-0829a Bewerbung: Foto wählen, auf der Seite anklicken und wechseln, entfernen, rückgängig
- T-0829a Bewerbung: JSON-Resume-Datei einlesen behält Gestaltung und Foto, Strg+Z holt den alten Lebenslauf; kaputte Datei meldet Klartext und ändert nichts; Export schreibt sie zurück
- T-0829a Bewerbung: Name auf der Seite anklicken, tippen, Eingabe übernimmt; links steht der passende Abschnitt; Strg+Z holt den alten Namen zurück
- T-0829a Bewerbung: Seite und PDF stimmen überein – gleiche Seitenzahl, gleicher Umbruch, Druckbild Zeile für Zeile an derselben Stelle
- T-0829a Bewerbung: Stationen links ziehen, „Neueste zuerst“ stellt zurück; neue Station öffnet ihre Felder und erscheint beim Tippen auf der Seite
- T-0829a Bewerbung: Tab geht zur nächsten Angabe, Umschalt+Tab zurück, Klick auf eine andere Stelle übernimmt und öffnet sie; mehrzeilig bleibt Eingabe ein Absatz
- T-0829a Bewerbung: Vorlage, Farbe (auch eigene), Schrift, Größe, Abstände und Sprache wirken sofort auf die Seite; falsche Farbe wird erklärt
- T-0829a Bewerbung: eigener Abschnitt – anlegen, umbenennen, auf der Seite schreiben, löschen
- T-0829a Bewerbung: leere Vorlage zeigt den Hinweis nur auf dem Bildschirm, erster Schritt springt zum Namen; Anzeigegröße wechselt, jede Stelle hat einen Namen für Bildschirmleser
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
- T-0829e4 Bewerbung: ein offener Briefentwurf wird beim Übergeben nie ohne Rückfrage ersetzt; „behalten“ lässt ihn, „ersetzen“ übernimmt; Claude kann nicht selbst ersetzen
- T-0829e5: der Doppelklick des Tests öffnet das Kartenfeld auch, wenn der Rechner zwischen den Klicks 700 ms hängt
- T-0829f4 Doppelte Schlüssel: Profi-Stufe und Claude werden auf Deutsch abgelehnt, nichts ändert sich; eine Datei aus 0.9.149 öffnet sich, bleibt bytegleich und ist nach dem Speichern sauber
