# Produktfotos für Shops – Testplan

Studio: Produktfotos für Shops (STUDIO-PRODUCTPHOTO-01) · Bereich: Business & Geld · Seite: `produktfoto-programm` · Stand: 0.9.154 (Stand 8272234)

28 Tests sprechen dieses Programm an.

- T-0820c (STUDIO-SOCIAL-01, STUDIO-PRODUCTPHOTO-01, STUDIO-BOOKING-01) ECHT: lokale KI (Ollama) – Beitrag entwerfen, Bildtext schreiben, Termintyp anlegen in den offenen Dokumenten (nur mit TRENDO_T0820C_ECHT)
- T-0820c (STUDIO-SOCIAL-01, STUDIO-PRODUCTPHOTO-01, STUDIO-BOOKING-01) Stufe Einfach: je Studio genau eine goldene Hauptaktion, Kernbedienung sichtbar
- T-0820c STUDIO-PRODUCTPHOTO-01 Auftrag außerhalb des Studios: Shop-Vorgaben mit Stand und Quelle als Datei im Projekt
- T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Amazon-Hauptbild 2000 × 2000, Rand reinweiß, Motiv füllt 85 %, Prüfung ohne Fehler
- T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Bildtext und Dateiname (Umlaute ausgeschrieben, „Foto von“ fällt weg, zu lang abgelehnt)
- T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Dokument speichern und laden
- T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Freistellen vom Rand findet das Motiv
- T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: KI-Maske mit falscher Größe wird abgelehnt, Rauschen wird 0
- T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Modelldatei mit falscher Prüfsumme wird nicht übernommen
- T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Prüfung meldet grauen Rand, falsche Größe und zu große Datei
- T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: eigene Vorgabe mit transparentem Hintergrund, JPG bekommt Weiß
- T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos (UI): Fotos hinzufügen (Umlaut-Pfad) → Amazon → „Alle verarbeiten“ → Datei 2000 × 2000, Rand reinweiß, Prüfung bestanden → Etsy → PNG und JPG exportiert; Original unverändert
- T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos (UI): KI-Freisteller (nachgebildet) – Maske der KI wird genutzt; steigt die KI aus, steht der Grund am Foto
- T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos KI: „bildtext.schreiben“ – Bildbeschreibung und Dateiname nach „Ja, behalten“, zu langer Text abgelehnt (KI ersetzt)
- T-0820k K2/K9 (UI): X-Zähler sagt „gewichtet“, Terminbuchung spricht von „Probe-Ansicht“ und „Kalenderdatei“, Platzhalter widerspruchsfrei, Beschriftungen umbrechen
- T-0820k K6 Produktfotos: Export rechnet im Hintergrund, „läuft“ endet auch bei einem Fehler (finally)
- T-0820k W3 Social/Produktfotos (UI): Netzwerkpfad und .exe als Bild abgewiesen, Ausgabeordner nur lokal, nichts gestartet
- T-0820k W7 Katalog: Mahnungen, Belege & Spesen, Preise, Social, Produktfotos und Terminbuchung melden eine benannte Arbeitsfläche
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
