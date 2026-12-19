# Social Media planen – Testergebnisse

Studio: Social Media planen (STUDIO-SOCIAL-01) · Bereich: Business & Geld · Seite: `social-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 18 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0820c (STUDIO-SOCIAL-01, STUDIO-PRODUCTPHOTO-01, STUDIO-BOOKING-01) ECHT: lokale KI (Ollama) – Beitrag entwerfen, Bildtext schreiben, Termintyp anlegen in den offenen Dokumenten (nur mit TRENDO_T0820C_ECHT) | übersprungen |
| T-0820c (STUDIO-SOCIAL-01, STUDIO-PRODUCTPHOTO-01, STUDIO-BOOKING-01) Stufe Einfach: je Studio genau eine goldene Hauptaktion, Kernbedienung sichtbar | ✓ bestanden |
| T-0820c STUDIO-SOCIAL-01 Auftrag außerhalb des Studios: Zeilen → geprüfter Redaktionsplan (CSV) im Projekt, ohne Veröffentlichung | ✓ bestanden |
| T-0820c STUDIO-SOCIAL-01 Social (UI): CSV aus einer Tabelle einlesen (Knopf), unbekannter Kanal wird mit Zeile genannt; Planen ohne Text lehnt mit Satz ab | ✓ bestanden |
| T-0820c STUDIO-SOCIAL-01 Social (UI): erster Beitrag → Text, Kanäle, Termin → Zähler → planen (Erinnerung im Kalender) → Bild wählen und zuschneiden → kopieren → ICS und CSV als echte Dateien → erledigt | ✓ bestanden |
| T-0820c STUDIO-SOCIAL-01 Social KI: „beitrag.entwerfen“ – Vorschau ändert nichts, „Ja, behalten“ legt einen Entwurf an (EIN Rückgängig-Schritt); zu langer Text wird abgelehnt, nicht gekürzt (KI ersetzt) | ✓ bestanden |
| T-0820c STUDIO-SOCIAL-01 Social: CSV hin und zurück (Semikolon, Zeilenumbruch, Anführungszeichen, Umlaute) | ✓ bestanden |
| T-0820c STUDIO-SOCIAL-01 Social: CSV-Zeile mit unbekanntem Kanal wird mit Grund übersprungen, Datei ohne Kopf abgelehnt | ✓ bestanden |
| T-0820c STUDIO-SOCIAL-01 Social: Dokument speichern und laden behält alle Felder | ✓ bestanden |
| T-0820c STUDIO-SOCIAL-01 Social: ICS enthält nur geplante Beiträge mit Erinnerung und liest sich zurück | ✓ bestanden |
| T-0820c STUDIO-SOCIAL-01 Social: Idee → Entwurf → geplant → erledigt, „geplant“ nur mit Termin und Text | ✓ bestanden |
| T-0820c STUDIO-SOCIAL-01 Social: KI-Entwurf über der Grenze wird abgelehnt, nicht gekürzt; gültiger Entwurf bekommt Hashtags | ✓ bestanden |
| T-0820c STUDIO-SOCIAL-01 Social: Prüfung meldet zu langen Text, zu viele Hashtags und zu langen Pinterest-Titel | ✓ bestanden |
| T-0820c STUDIO-SOCIAL-01 Social: Zeichen zählen wie der Kanal (Link 23 bei X, Emoji und Umlaut je eins) | ✓ bestanden |
| T-0820c STUDIO-SOCIAL-01 Social: Zuschnitt in der Mitte auf das Kanalformat | ✓ bestanden |
| T-0820k K2/K9 (UI): X-Zähler sagt „gewichtet“, Terminbuchung spricht von „Probe-Ansicht“ und „Kalenderdatei“, Platzhalter widerspruchsfrei, Beschriftungen umbrechen | ✓ bestanden |
| T-0820k K6 Social: „Text kopiert“ erst nach der Zwischenablage, mit Zeichenzahl | ✓ bestanden |
| T-0820k W3 Social/Produktfotos (UI): Netzwerkpfad und .exe als Bild abgewiesen, Ausgabeordner nur lokal, nichts gestartet | ✓ bestanden |
| T-0820k W7 Katalog: Mahnungen, Belege & Spesen, Preise, Social, Produktfotos und Terminbuchung melden eine benannte Arbeitsfläche | ✓ bestanden |
