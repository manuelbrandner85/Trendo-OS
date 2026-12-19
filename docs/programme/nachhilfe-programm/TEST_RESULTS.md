# Nachhilfe mit KI – Testergebnisse

Studio: Nachhilfe mit KI (STUDIO-TUTOR-01) · Bereich: Wissen & Lernen · Seite: `nachhilfe-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 37 · Fehlgeschlagen 0 · Übersprungen 3 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| App-Profil: Deinstallation entfernt das Profil (hier ein eigenes Test-Profil); eine Prüf-Instanz lässt es stehen | ✓ bestanden |
| H1: Kinderprofil – „Programmieren lernen“ geht auch mit „Claude ohne Klicks“ nie an Claude (Route Dokument, Studio-Leiste lehnt ab) | ✓ bestanden |
| H1: „Claude ohne Klicks“ und Claude angemeldet – Nachhilfe bleibt lokal (Auftragszeile, Menüband-Weg, Studio-Leiste): 0 Claude-Aufrufe; Gegenprobe: ein anderes Programm geht an Claude | ✓ bestanden |
| H1b Plan-Zeilen: Claude-Bereich aus einem anderen Programm, dann Wechsel in die Nachhilfe – Chat sendet nichts, ein offener Plan wird nicht ausgeführt, die Übung bleibt unverändert | ✓ bestanden |
| H1b: Nachhilfe – kein Claude-Menü (ClaudeBelongs false), kein Claude-Bereich, kein „Claude fragen“ an Fehlern; Brücke lehnt dokument_lesen/setzen, feld_setzen, befehl, klicken ab; Gegenprobe anderes Programm | ✓ bestanden |
| M2: Programmausgabe und Testmeldungen gehen weder über die KI-Kette noch über „Hinweis von der KI“ an eine nicht lokale KI; Hinweis in der App nennt Grenzen und App-Profil | ✓ bestanden |
| M6 (3.): KI setzt „thema“ auf freien Text → abgelehnt, Dokument unverändert; gültige Kennung → Vorschau | ✓ bestanden |
| M6-Rest: dokument.setzen nur für Fach, Klasse, Thema (Positivliste); Plan, Meldung und Protokoll zeigen keine Lösung | ✓ bestanden |
| M6: die KI-Kette der Nachhilfe sieht die Frage, aber keine Antwort, keinen Lösungsweg und keinen Hinweis | ✓ bestanden |
| N4: eine „lokale“ Quelle mit entfernter Adresse wird in der Nachhilfe nie gefragt | ✓ bestanden |
| T-0782 ECHT: lokale KI (Ollama) – Nachhilfe „Übung erzeugen“ und Programmieren „Hinweis geben“ im offenen Dokument, Rückgängig; Code-Tests echt (nur mit TRENDO_T0782_ECHT) | übersprungen |
| T-0782 Nachhilfe KI-Fachaktion: Übung mit Link oder ohne Antwort wird in der Vorschau abgelehnt; Fortschritt ist für die KI gesperrt | ✓ bestanden |
| T-0782 Nachhilfe KI-Fachaktion: „Gib mir eine Übung …“ → Plan uebung.erzeugen → Vorschau ändert nichts → Ja → Übung im Dokument, EIN Rückgängig-Schritt; nur die KI auf diesem PC (Claude nie gefragt) | ✓ bestanden |
| T-0782 Nachhilfe Klick bis Datei: leere Vorlage → erster Schritt → falsch → Hinweis → Lösungsweg erst nach Versuch → richtig → Fortschritt; Arbeitsblatt als ODT und DOCX | ✓ bestanden |
| T-0782 Nachhilfe „KI fragen“: verrät die lokale KI die Lösung, wird die Antwort zurückgehalten; Links werden entfernt; Frage ohne Lösung | ✓ bestanden |
| T-0782 Nachhilfe: CSV aus dem Explorer ablegen → Übungen im Dokument (ein Schritt); Rechtsklick „Dieses Thema üben“; Kinderprofil kann sokratisch nicht ausschalten | ✓ bestanden |
| T-0782 Programmieren lernen ECHT: Endlosschleife → Zeitgrenze, Syntaxfehler → verständliche Meldung; .py ablegen ersetzt den Code (ein Schritt) | übersprungen |
| T-0782 Programmieren lernen ECHT: Klick → Startcode fällt durch → Code getippt → alle Tests grün (AppContainer) → nächste Aufgabe frei; Export .py läuft in fremdem Python | übersprungen |
| T-0782 Programmieren lernen KI-Fachaktion: hinweis.geben → Vorschau → Ja → Hinweis bei der Aufgabe, EIN Rückgängig-Schritt; fertiger Code als „Hinweis“ wird abgelehnt; die KI bewertet nicht | ✓ bestanden |
| T-0829d Nachhilfe: Aufbau – Lernpfad links, Aufgabe in der Mitte, Einstellungen rechts; jedes Thema zeigt seinen Stand; genau ein goldener Knopf | ✓ bestanden |
| T-0829d Nachhilfe: Auswahl-Aufgaben haben große Knöpfe; schon Versuchtes ist gesperrt, Zifferntasten wählen | ✓ bestanden |
| T-0829d Nachhilfe: Einstufung – „Weiß ich noch nicht“ ist in Ordnung, der Fortschritt bleibt unberührt, am Ende steht ein Vorschlag | ✓ bestanden |
| T-0829d Nachhilfe: Fachwechsel springt auf eine Klasse mit Lernpfad und sagt es; sehr lange Wörter sprengen nichts; jedes Bedienelement hat einen Namen | ✓ bestanden |
| T-0829d Nachhilfe: Kinderprofil – Lösungsweg erst nach einem Versuch, keine Uhr, kein Zeitdruck; Üben geht ohne KI | ✓ bestanden |
| T-0829d Nachhilfe: Lernbericht als PDF, DOCX und ODT mit Thema, Stand und Datum | ✓ bestanden |
| T-0829d Nachhilfe: Text auf Lernpfad, Aufgabe und Einstellungen hat mindestens 4,5:1 | ✓ bestanden |
| T-0829d Nachhilfe: Vorlesen liest die Aufgabe ohne Lösung; Gesprochenes landet im Feld und zählt erst nach „Prüfen“ (ohne Ton und Mikrofon) | ✓ bestanden |
| T-0829d Nachhilfe: angefangene Antwort und eigene Übung gehen nicht verloren | ✓ bestanden |
| T-0829d Nachhilfe: der erste Klick nach dem Tippen wirkt, und ein altes Feld trifft nie die nächste Aufgabe oder ein anderes Dokument | ✓ bestanden |
| T-0829d Nachhilfe: falsch → freundliche Rückmeldung, Hinweise Stufe für Stufe, Lösungsweg nach dem Versuch; Weiter holt die nächste Aufgabe, der Cursor steht im Feld | ✓ bestanden |
| T-0829d Nachhilfe: nicht auf Anhieb Gelöstes wartet unter „nochmal üben“ und ist nach einer richtigen Antwort erledigt – auch nach Speichern und Öffnen | ✓ bestanden |
| T-0829d2 Beschädigte Datei: Quiz, Kurs und Nachhilfe öffnen nicht leer, sagen warum und lassen die Datei unverändert | ✓ bestanden |
| T-0829d2 Bildantworten: Spiel, Auswertung, PDF, Export-Meldung und Karteikarten benennen das Bild oder sagen, was fehlt | ✓ bestanden |
| T-0829d2 Kürzel: wirken in jedem Stil genau einmal – mit und ohne Fokus, auf der Startseite und im Dokument, in mehreren Programmen | ✓ bestanden |
| T-0829d2 Leeres Quiz: Startkarte und Text dahinter überlappen sich nirgends, alles ist ganz zu sehen | ✓ bestanden |
| T-0829d2 Live: 30 Geräte laden jedes Bild einmal; die laufenden Abfragen bleiben klein, fremde und künftige Bilder gibt es nicht | ✓ bestanden |
| T-0829d2 Live: echte Netzwerkadapter mit Router stehen vor virtuellen und VPN-Adaptern | ✓ bestanden |
| T-0829d2 Live: ein Gerät mit 200 Leerverbindungen sperrt die anderen nicht aus; unlesbarer Name gibt eine deutsche Meldung | ✓ bestanden |
| T-0829d2 Live: zweimal „Zusammen spielen“ mit offener Rückfrage startet nur ein Spiel; geschlossenes Quiz startet keins; andere Netzwerkadresse wählbar | ✓ bestanden |
| T-0829d2 Statuszeile: mindestens 4,5:1 in jedem Stil, auch schmal und „Einfach“ | ✓ bestanden |
