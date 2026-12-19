# Logos & Marken – Testplan

Studio: Logos & Marken (STUDIO-LOGO-01) · Bereich: Kreativ & Medien · Seite: `logo-programm` · Stand: 0.9.154 (Stand 8272234)

18 Tests sprechen dieses Programm an.

- Animation mit echtem FFmpeg, vom Klick bis zur Datei: erste Form, auf der Bühne ziehen setzt Schlüssel bei 0 s und 2 s, Raute in der Zeitleiste ziehen und Strg+Z, Kurve per Rechtsklick; MP4 (ffprobe) zeigt die Form bei t=0 links und am Ende rechts; GIF und animiertes SVG
- Animation: alte Ebenen-Dokumente öffnen weiter, Hochformat 1080×1920, Text und SVG auf der Bühne, Farbe als Schlüssel
- Logo aus leerer Vorlage mit der Maus: Stern zeichnen, verschieben, drehen, skalieren, Strg+Z; Zeichenstift-Pfad mit Bézier-Rundung schließen, Punkt ziehen; Entf, Strg+D, Rechtsklick-Menü, Raster
- Logo-Exporte echt geprüft: SVG in Chrome gerendert und Pixel mit der Vorschau verglichen, PDF mit PDFium gezeichnet, PNG 512/1024/2048, Favicon, Paket mit hell/dunkel/einfarbig/negativ
- Logo: fremdes SVG hineinziehen und umfärben, PNG einsetzen; Vorschlag erzeugen ersetzt nur mit Rückgängig; Namensfeld ändert den Text in der Zeichnung
- Logos: Vorschau hell und dunkel, Form wechseln, falsche Farbe wird gemeldet, SVG-Export ist gültig
- T-0775 ECHT Kreativ: „Ideen mit Claude“ in Logos & Marken färbt das offene Logo um – Vorschau, Ja, Datei, Strg+Z (nur mit TRENDO_ECHT_CLAUDE)
- T-0775: „Ideen mit Claude“ – die Ideen der KI (Feld „hinweis“) stehen sichtbar in der Vorschau (KI ersetzt)
- T-0829a2 (2. Abnahme, 1) Autosichern mit ungültiger Eingabe: stört nicht, leert nichts, der übrige Stand ist gesichert; auch die Pause beim Tippen
- T-0829a2 (2. Abnahme, 1) Klick auf einen anderen Befehl mit ungültiger Eingabe: erst die Meldung, danach lässt sich weiterarbeiten; der Text bleibt stehen, und Speichern weist ihn weiter ab
- T-0829a2 (2. Abnahme, 1) Menü „Datei“ öffnen mit ungültiger Eingabe: das Menü bleibt offen, „Speichern“ meldet den Fehler, die Eingabe steht noch da
- T-0829a2 (2. Abnahme, 1) Strg+S mit ungültiger Eingabe: nicht gespeichert, die Meldung bleibt, die Eingabe steht noch im Feld und lässt sich verbessern
- T-0829a2 (2. Abnahme, 1) Strg+W mit ungültiger Eingabe: erst eine Rückfrage, die Eingabe bleibt; „Trotzdem schließen“ oder ein zweites Strg+W schließt und sichert den übrigen Stand
- T-0829a2 (2. Abnahme, 1) Trendo-Fenster schließen mit ungültiger Eingabe: beim ersten Mal die Rückfrage, beim zweiten Mal geht es zu; ohne solche Eingabe sofort; von Windows oder vom Programm aus nie aufgehalten
- T-0829a2 (2. Abnahme, 1) „Angabe verbessern“ nimmt die Rückfrage weg und setzt den Cursor ins Feld; ein erneutes Strg+W fragt wieder
- T-0829a2 (2. Abnahme, 2) Felder, die nur beim Verlassen übernehmen: auch dort nehmen Strg+S und Strg+W das Getippte mit
- T-0829a2 (2. Abnahme, 2) Logo und Animation, Textfeld in der Leiste: Strg+S, Strg+W, Autosichern, Notsicherung und Fenster schließen nehmen den Text mit
- T-0829a2 (2. Abnahme, 2) Logo und Animation: nach Auswahl- oder Dokumentwechsel steht der getippte Text im richtigen Objekt
