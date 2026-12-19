# Quiz erstellen – Testergebnisse

Studio: Quiz erstellen (STUDIO-QUIZ-01) · Bereich: Wissen & Lernen · Seite: `quiz-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 41 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0779 ECHT: lokale KI (Ollama) – Fragen aus einem Text ins offene Quiz und eine Lektion in den offenen Kurs, Rückgängig (nur mit TRENDO_T0779_ECHT) | übersprungen |
| T-0779 Einbindung: beide Studios im Katalog (Wissen & Lernen), Seite, Symbol, Fähigkeit, Profil, Team, Fachwissen, Bildbeschreibung; Vorlagen öffnen; genau eine goldene Hauptaktion | ✓ bestanden |
| T-0779 H2: „In Karteikarten übernehmen“ ist keine Aktion des Assistenten – weder Plan noch Probelauf (wie die Live-Vorschau beim Tippen) noch KI-Plan schreiben Karteikarten | ✓ bestanden |
| T-0779 KI Kurs: „Schreib eine Lektion“ → neue Lektion mit Überschrift, Liste, Merksatz im offenen Kurs, EIN Rückgängig-Schritt (KI ersetzt) | ✓ bestanden |
| T-0779 KI Quiz: „Mach Fragen aus dem Text“ → Vorschau zeigt die Fragen, Original unverändert → „Ja, behalten“ → EIN Rückgängig-Schritt „KI: …“, Rückgängig nimmt alle zurück (KI ersetzt) | ✓ bestanden |
| T-0779 Kurs: leere Vorlage → Text, Kapitel, Lektion, Bild und Quiz-Datei per Ziehen, Rechtsklick; Kursansicht mit Person, Quiz spielen, Lektion abschließen; HTML, SCORM, CSV | ✓ bestanden |
| T-0779 M2: KI setzt im Kurs weder Bildpfade („…/bloecke/0/bild“) noch Fortschritt („lernende/0/erledigt“) noch das ganze Kurs-Objekt mit Lernenden – abgelehnt, Kurs unverändert | ✓ bestanden |
| T-0779 M4/Niedrig: andere Aktionen zeigen den vollen Wert; zu viele KI-Fragen werden gemeldet; zu große Dateien abgelehnt; keine fremden Markennamen im Fachwissen | ✓ bestanden |
| T-0779 Quiz: Spielmodus per Klick und Tasten – Antwort wählen (1–4), prüfen (Eingabe), Rückmeldung, Lücke tippen, Zuordnen wählen, Auswertung mit Prozent; Zeitlimit läuft ab | ✓ bestanden |
| T-0779 Quiz: fremde GIFT-Datei laden (Knopf) und Text für die KI per Ziehen und Ablegen; CSV-Karteikarten werden Auswahlfragen; Quiz → Karteikarten | ✓ bestanden |
| T-0779 Quiz: leere Vorlage → erster Schritt, Frage tippen, Lücke, Zuordnen, richtige Antwort klicken, Rechtsklick duplizieren/löschen + Rückgängig → HTML, PDF (PDFium-Text), GIFT als Datei | ✓ bestanden |
| T-0825d 1: Zwei Hintergrund-Exporte gleichzeitig treffen nie denselben Namen; die Meldung nennt die geschriebene Datei; ein abgebrochener Export hinterlässt nichts und hängt nicht in „Wird exportiert“ | ✓ bestanden |
| T-0829d Quiz: Aufbau – Fragenleiste links, Bühne in der Mitte, Einstellungen rechts; Arbeitsfläche gemeldet, auch leer; genau ein goldener Knopf | ✓ bestanden |
| T-0829d Quiz: Bild auf die Frage ziehen – verkleinert im Quiz, übersteht Speichern und Öffnen; kaputte, riesige und falsche Dateien werden mit Meldung abgelehnt | ✓ bestanden |
| T-0829d Quiz: Einlesen endet bei 500 Fragen mit Hinweis; ein verändertes Quiz mit 600 Fragen, 80 Antworten und kaputtem Bild öffnet sich und sagt, was nicht passt | ✓ bestanden |
| T-0829d Quiz: Fragen mit der Maus ziehen, mit Alt+Pfeil schieben, kopieren, mit Entf löschen – alles umkehrbar | ✓ bestanden |
| T-0829d Quiz: In „Einfach“ stehen Art, Zeit und Punkte auf der Bühne; jedes Bedienelement hat einen Namen | ✓ bestanden |
| T-0829d Quiz: Spielen aus demselben Dokument – Reihenfolge, Schieberegler und Umfrage mit echten Klicks, Auswertung ohne Punkte für die Umfrage | ✓ bestanden |
| T-0829d Quiz: Text auf Leiste, Bühne, Einstellungen und im Spiel hat mindestens 4,5:1 | ✓ bestanden |
| T-0829d Quiz: Text im offenen Feld geht nicht verloren | ✓ bestanden |
| T-0829d Quiz: alle acht Fragearten einfügen – jede ist auf der Bühne bearbeitbar; Zeit und Punkte rechts | ✓ bestanden |
| T-0829d Quiz: direkt in die Frage und in die Antwort tippen – Dokument und Miniatur laufen mit, eine Schreibsitzung ist ein Rückgängig-Schritt | ✓ bestanden |
| T-0829d Quiz: im Kinderprofil öffnet „Zusammen spielen“ kein Netz, allein spielen geht | ✓ bestanden |
| T-0829d Quiz: jede Antwort hat eine eigene Form UND Farbe; weiße Schrift darauf mindestens 4,5:1 | ✓ bestanden |
| T-0829d Quiz: sehr lange Wörter und 120 Fragen – die Seite bleibt bedienbar und nichts läuft aus der Fläche | ✓ bestanden |
| T-0829d Quiz: zusammen spielen – Freigabe, Adresse nur 127.0.0.1, zwei Geräte über echtes HTTP, Auflösung, Bestenliste; Beenden schließt den Zugang | ✓ bestanden |
| T-0829d Quiz: zwei offene Quiz – jedes Feld schreibt nur in sein eigenes Dokument | ✓ bestanden |
| T-0829d Quiz: „nicht gespeichert“ erscheint beim ersten Zeichen, und der erste Klick nach dem Schreiben wirkt | ✓ bestanden |
| T-0829d2 Beschädigte Datei: Quiz, Kurs und Nachhilfe öffnen nicht leer, sagen warum und lassen die Datei unverändert | ✓ bestanden |
| T-0829d2 Bildantworten: Spiel, Auswertung, PDF, Export-Meldung und Karteikarten benennen das Bild oder sagen, was fehlt | ✓ bestanden |
| T-0829d2 Kürzel: wirken in jedem Stil genau einmal – mit und ohne Fokus, auf der Startseite und im Dokument, in mehreren Programmen | ✓ bestanden |
| T-0829d2 Leeres Quiz: Startkarte und Text dahinter überlappen sich nirgends, alles ist ganz zu sehen | ✓ bestanden |
| T-0829d2 Live: 30 Geräte laden jedes Bild einmal; die laufenden Abfragen bleiben klein, fremde und künftige Bilder gibt es nicht | ✓ bestanden |
| T-0829d2 Live: echte Netzwerkadapter mit Router stehen vor virtuellen und VPN-Adaptern | ✓ bestanden |
| T-0829d2 Live: ein Gerät mit 200 Leerverbindungen sperrt die anderen nicht aus; unlesbarer Name gibt eine deutsche Meldung | ✓ bestanden |
| T-0829d2 Live: zweimal „Zusammen spielen“ mit offener Rückfrage startet nur ein Spiel; geschlossenes Quiz startet keins; andere Netzwerkadresse wählbar | ✓ bestanden |
| T-0829d2 Statuszeile: mindestens 4,5:1 in jedem Stil, auch schmal und „Einfach“ | ✓ bestanden |
| T-0829f3 Quiz: jede Antwort bleibt unter der Maus und gedrückt lesbar (mindestens 4,5:1), im Spiel und im Editor | ✓ bestanden |
| T-0829f4 Doppelte Schlüssel: Profi-Stufe und Claude werden auf Deutsch abgelehnt, nichts ändert sich; eine Datei aus 0.9.149 öffnet sich, bleibt bytegleich und ist nach dem Speichern sauber | ✓ bestanden |
| T-0830b Quiz: Kommazahl bei ganzen Sekunden und Text im Schätz-Feld werden mit Feldname gemeldet und bleiben stehen; Speichern wartet, bis es verbessert ist | ✓ bestanden |
| T-0830c Beschädigte Sicherung: Wiederherstellen meldet es, das heile Dokument bleibt und die Sicherung auch | ✓ bestanden |
| T-0831 Kürzel: ein minimiertes Programm bekommt keine Tasten | ✓ bestanden |
