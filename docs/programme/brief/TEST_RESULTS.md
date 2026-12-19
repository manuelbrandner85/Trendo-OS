# Briefe schreiben – Testergebnisse

Studio: Briefe schreiben (STUDIO-LETTER-01) · Bereich: Arbeiten & Büro · Seite: `brief` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 55 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Bedienstil: in den Einstellungen wählbar; Mac setzt runde Ampel-Knöpfe links (Schließen zuerst), Linux runde Knöpfe rechts – Knöpfe funktionieren weiter | ✓ bestanden |
| Brief-Assistent: 1 Was? → Vorlage springt zu 2 An wen? → 3 Text & Design → Fertig speichert; „Alles leeren“ mit Rückgängig | ✓ bestanden |
| Brief-Design im Programm: Stil „Modern“ mit Farbband, Farbe, Zeile unter dem Namen – Vorschau zeigt es, Word-Datei auch; klassisch bleibt reiner DIN-5008-Brief | ✓ bestanden |
| Briefe F1/U3: Galerie bei neuem Brief, Vorlage wählen schließt sie; Schrittleiste zeigt Fortschritt und springt zum Feld | ✓ bestanden |
| Briefe F2: Frist berechnen, in den Brief einsetzen und als ganztägigen Termin mit Erinnerung eintragen | ✓ bestanden |
| Briefe F3/F4: Serienbrief aus CSV (ein DOCX je Zeile) und Unterschrift merken | ✓ bestanden |
| Briefe F3: Falz- und Lochmarken – Haken aus nimmt sie aus Vorschau und Brief, Haken an bringt sie zurück | ✓ bestanden |
| Briefe F3: Rechtschreibung beim Tippen – unbekanntes Wort rot in der Vorschau, Klick auf den Vorschlag ersetzt es, „+“ merkt ein Wort; ohne Wörterbuch ehrlicher Hinweis | ✓ bestanden |
| Briefe F3: Unterschrift mit der Maus zeichnen → PNG unter dem Gruß (Vorschau und DOCX), Feld leeren, gemerkt für neue Briefe | ✓ bestanden |
| Briefe-Designs wie Canva: Galerie mit Vorschaubildern (8, „Alle“ zeigt 20), große Farbpalette, zweite Farbe, neue Kopf-Layouts in Vorschau und PDF | ✓ bestanden |
| Briefe: „Als PDF“ ohne LibreOffice (Trendo setzt das PDF selbst), fehlender Punkt wird genannt und angesprungen | ✓ bestanden |
| Briefe: „Exportieren“ fragt nach Ort und Format – PDF oder Word landen genau dort | ✓ bestanden |
| Briefe: „Senden“ – E-Mail-Entwurf mit dem Brief als PDF-Anhang öffnet sich im Mailprogramm (abschicken tut man selbst) oder Drucken | ✓ bestanden |
| Briefseite zeigt den echten Brieftext in der Vorschau | ✓ bestanden |
| Briefseite zeigt die Auftragsleiste und meldet ehrlich, wenn nichts eingebaut ist | ✓ bestanden |
| Briefvorschau: kein Trendo-Logo und kein „Trendo OS“ auf dem Blatt | ✓ bestanden |
| Claude im Brief-Studio: arbeitet im offenen Brief (Brief.json) – Text und Design (z. B. Bewerbung als ZFA, zeitgemäß in Blau) erscheinen sofort im Brief-Programm | ✓ bestanden |
| Löschen überall: Brief, Akte und Briefkopf in den Papierkorb, zurückholen, Papierkorb leeren geht an den Windows-Papierkorb | ✓ bestanden |
| STUDIO-LETTER-01: Akte – Wiedervorlage setzen und erledigen, Versand mit Nachweis macht die Akte „versendet“ und steht im Postausgangsbuch; Übersicht zeigt fällige Wiedervorlagen und öffnet die Akte | ✓ bestanden |
| STUDIO-LETTER-01: Briefart erkennen – Widerspruch, Widerruf, Kündigung, Mahnung, Reklamation, DSGVO-Auskunft; Frist mit Wochenend-Verschiebung; ohne Treffer nichts | ✓ bestanden |
| STUDIO-LETTER-01: Pflichtangaben nach DIN 5008 und Briefart – Absender, Anschrift, Betreff, Platzhalter, Aktenzeichen, Kündigungstermin und Bestätigung, Anlagen | ✓ bestanden |
| STUDIO-LETTER-01: Schnellzugriff „Neuer Brief“ → Kündigung → ausfüllen → prüfen → speichern; Absender gemerkt | ✓ bestanden |
| STUDIO-LETTER-01: Widerspruch erkannt, Pflichtangaben und Anlagen, Frist erst nach „Ja“ im Kalender, „Nein“ trägt nichts ein; Brief ins Postausgangsbuch | ✓ bestanden |
| STUDIO-LETTER-01: Wiedervorlage und Fristen über alle Akten – überfällige zuerst, verworfene Fristen fehlen; Postausgangsbuch mit Empfänger-Kurzform, Pflichtfeldern und CSV | ✓ bestanden |
| Studio-Fenster wie im System: Mac und GNOME – KI-Zeile ist die Titelleiste (Ampel bzw. Schließen, Titel, Zurück), Windows behält die Titelleiste; Schließen in der Kopfleiste schließt das Fenster | ✓ bestanden |
| T-0310: Brief – Kontakt einsetzen, Form wechseln, Informationsblock in der Vorschau, langer Text auf Folgeseiten mit „Seite n von N“, Serienbrief an Gruppe ansehen und speichern | ✓ bestanden |
| T-0708 Briefe: Fenster ohne Speichern geschlossen → nach dem Neustart Wiederherstellen-Karte, Brief zurück; Speichern räumt die Sicherung weg; Verwerfen löscht | ✓ bestanden |
| T-0708 Briefe: tippen, Rückgängig über mehrere Schritte und Wiederholen über die Knöpfe links oben | ✓ bestanden |
| T-0764 M1: Kind – Öffnen zeigt Trendos eigene Auswahl (nur eigene Ordner, nicht weiter nach oben); Speichern lehnt Programm-Namen ab | ✓ bestanden |
| T-0775 ECHT Büro: Claude kürzt im Programm „Briefe schreiben“ den offenen Brief – Änderung im Brief, Strg+Z stellt ihn wieder her (nur mit TRENDO_ECHT_CLAUDE) | übersprungen |
| T-0775: Claudes Brief übernehmen – vorher Getipptes wird eigener Rückgängig-Schritt; Foto/Unterschrift nur aus dem Claude-Projektordner | ✓ bestanden |
| T-0775: Strg+Z / Strg+Y im Programm „Briefe schreiben“ – nimmt den letzten Schritt zurück und wiederholt ihn (wie die Programm-Hülle) | ✓ bestanden |
| T-0775: Strg+Z in einem Eingabefeld des Briefs bleibt beim Feld – der Brief springt nicht auf einen früheren Schritt | ✓ bestanden |
| T-0806 Gegenprüfung H4: Schreibgeschützte Datei endgültig löschen – Meldung „schreibgeschützt“ mit „Was tun“, nicht „in einem anderen Programm offen“ | ✓ bestanden |
| T-0806 Gegenprüfung M1: Claude über die Brücke – Löschen und Umbenennen im Dateibaum (Code mit KI und Code-Editor) fragen in Windows-, Mac- und GNOME-Stil immer nach; ohne Ja bleibt die Datei; die Meldung nennt das Ergebnis | ✓ bestanden |
| T-0806 Gegenprüfung S1: Claude-Plan auf einen Rechtschreibvorschlag – wandert die Schreibmarke vor „Ausführen“ auf ein anderes Wort, wird nichts ersetzt (Eintrag gehört zu Wort und Stelle) | ✓ bestanden |
| T-0806 Gegenprüfung S2: Vorschlag aus dem Menü, aber der Text hat sich inzwischen verschoben – nichts ersetzen (nie alle Stellen), Meldung mit „Was tun“ | ✓ bestanden |
| T-0806 N1: Rechtschreibvorschläge im Rechtsklick (nur das Wort an der Stelle) und „Zum Wörterbuch hinzufügen“ – derselbe Weg wie die Prüfleiste; Claude erreicht den Vorschlag als Eintrag | ✓ bestanden |
| T-0806 N1: Rechtsklick im Brief – Ausschneiden/Kopieren gesperrt ohne Markierung, Einfügen gesperrt bei leerer Zwischenablage; Kopieren, Alles markieren, Einfügen wirken wie Strg+C/A/V; gleiche Befehle wie die Menüleiste | ✓ bestanden |
| T-0806 N2: Code mit KI – derselbe Dateibaum-Rechtsklick: Umbenennen der offenen Datei, Neue Datei; Claude erreicht die Einträge und legt per Plan eine Datei an | ✓ bestanden |
| T-0806 N2: Code-Editor – Rechtsklick im Dateibaum: Neue Datei, Neuer Ordner, Umbenennen (F2), Löschen in den Papierkorb (Entf), Pfad kopieren, Im Explorer zeigen; offene Reiter folgen | ✓ bestanden |
| T-0806 N2: Kein Ausbruch über eine Junction im Projekt – Neue Datei darin wird abgewiesen, außerhalb entsteht nichts | ✓ bestanden |
| T-0806 N2: Löschen nie still endgültig – ohne Papierkorb fragt Trendo („Ja, endgültig löschen“), Abbrechen lässt alles stehen | ✓ bestanden |
| T-0806 Punkt 3: Rechtsklick-Menüs im Systemstil – Windows (Ecken 8, „Löschen“, „Im Explorer zeigen“, Strg+C), Mac (Ecken 6, „In den Papierkorb legen“, „Im Finder zeigen“, ⌘C), GNOME (Ecken 12, „In den Papierkorb verschieben“, „Im Dateimanager zeigen“); Hintergrund bleibt dunkel, kein Blau | ✓ bestanden |
| T-0815 K1 E2E Verwerfen im Brief-Assistenten („letter-discard-…“): Karte nennt den Brief und die Sicherungsdatei; Nein: Sicherung byte-gleich; Ja: genau diese Datei weg | ✓ bestanden |
| T-0816b D6: Der Seitenname steht nur einmal (Titelleiste des aktiven Fensters) – nicht noch einmal im Inhalt (Medien, Einstellungen, Briefe, 3D) | ✓ bestanden |
| T-0816b3 L1: KI-Felder ohne waagerechte Rollleiste (keine graue Linie durch den Platzhalter); Platzhalter passt ins Feld – als Seite und als verkleinertes Fenster | ✓ bestanden |
| T-0816b3 L2: 3D-Studio – „KI ▾“ steht in der seiteneigenen KI-Zeile neben dem Feld, keine eigene fast leere Zeile; Claude und Programme bleiben im Menü | ✓ bestanden |
| T-0816c D12 Mac: „Zurück“ in der Titelzeile als schlichtes Symbol ohne Fläche – auch in „Einfach“ ohne angehängtes Wort, Name „Zurück“ | ✓ bestanden |
| T-0816c D12 Windows: Start-Logo 24 px, Aufgabenansicht, Chevron im Infobereich, „Desktop anzeigen“ ganz rechts mit echter Funktion | ✓ bestanden |
| T-0822b: Menüeinträge aus der Knopfleiste wirken – Tabelle „Einfügen ▸ Zeile“, Editor „Format ▸ Zeilenumbruch“, Code „Neue Datei …“ im Klappfeld, Brief „Exportieren …“; Umschalter holt die Leiste zurück; Mac/GNOME behalten sie | ✓ bestanden |
| T-0830 (2) Briefe schreiben und Adressbuch: Foto und Unterschrift auf einem anderen Rechner werden nicht angefasst; der Brief sagt, warum das Bild fehlt, der Pfad bleibt | ✓ bestanden |
| T-0830 (5) Briefe schreiben: „Als PDF“ mit arabischem Text speichert die Word-Datei, sagt, warum es kein PDF gibt, und bietet kein älteres PDF zum Senden an | ✓ bestanden |
| Wie GNOME: schwarze Leiste mit Aktivitäten und Uhr in der Mitte, Übersicht mit Suche und Dash, nur Schließen-Knopf im Fenster, Dateien mit „Andere Orte“ | ✓ bestanden |
| Wie Windows 11: Taskleiste mit Start/Suche/Uhr, Startmenü mit Angeheftet und Suche (Trendo KI), Widgets mit allen Trendo-Karten, eckige Fensterknöpfe, Datei-Explorer mit „Dieser PC“ | ✓ bestanden |
| Wie macOS: Menüleiste mit Menüs und Uhr, Dock mit Launchpad und Papierkorb, Spotlight, Ampel-Knöpfe, ⌘W schließt, Finder mit Seitenleiste und Symbolansicht | ✓ bestanden |
