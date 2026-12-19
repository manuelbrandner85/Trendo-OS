# Stammbaum – Testergebnisse

Studio: Stammbaum (STUDIO-FAMILY-01) · Bereich: Wissen & Lernen · Seite: `stammbaum-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 27 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0788 Claude-Schutz: Brücke dokument_lesen/dokument_setzen mit Lebenden und Schutz an abgelehnt; ohne Lebende oder mit Schutz aus erlaubt | ✓ bestanden |
| T-0788 Claude-Schutz: Chat mit Studio-.tdoc – Schutz an + Lebende: kein Claude-Aufruf, keine .tdoc, ehrliche Meldung; Schutz aus: Claude bekommt die .tdoc | ✓ bestanden |
| T-0788 Claude-Schutz: Claudes .tdoc-Änderung wird nicht übernommen, wenn während des Laufs der Schutz eingeschaltet wurde (Rückweg des Abgleichs) | ✓ bestanden |
| T-0788 Claude-Schutz: Plan-Zeilen (ClaudeRunPlan) im geschützten Stammbaum werden nicht ausgeführt; Schutz aus: ausgeführt | ✓ bestanden |
| T-0788 ECHT: lokale KI (Ollama) – „Personen aus Text“ im offenen Stammbaum, Prüfung, GEDCOM, Rückgängig (nur mit TRENDO_T0788_ECHT) | übersprungen |
| T-0788 G1: Claude-Brücke „dokument_lesen“ gibt bei Lebenden und Schutz an nichts heraus (ganz und für Teilpfade) | ✓ bestanden |
| T-0788 G1: Die KI-Kette sieht im Stammbaum keine lebenden Personen (Name, Datum), solange „Lebende ausblenden“ an ist – ohne Schutz sieht sie alles | ✓ bestanden |
| T-0788 G2: Prüfung läuft je Dokumentstand nur einmal (Statusleiste und Prüfbereich teilen das Ergebnis) | ✓ bestanden |
| T-0788 G3: GEDCOM-Import liest im Hintergrund – das Fenster bleibt bedienbar, danach steht alles im Dokument | ✓ bestanden |
| T-0788 R2 HOCH: Reiterwechsel während des Laufs (Chat auf Dokument nur mit Verstorbenen, dann wird der geschützte Stammbaum aktiv) – Claudes Ordner enthält danach keine Lebenden, der geschützte Stammbaum bleibt unverändert | ✓ bestanden |
| T-0788 R2 HOCH: Schutz wird während des Laufs eingeschaltet – Claudes Ordner enthält danach keine Lebenden, nichts wird übernommen | ✓ bestanden |
| T-0788 R2 NIEDRIG: Schutz einschalten löscht die frühere Arbeitskopie dieses Stammbaums in Claudes Ordner (nur die von Trendo angelegte) und sagt es | ✓ bestanden |
| T-0788 R3 HOCH: eigenes Dokument in Claudes Ordner → Schutz an → Strg+S: in Claudes Ordner keine Lebenden, Dokument am neuen Ort vollständig, Rückgängig geht | ✓ bestanden |
| T-0788 R3 HOCH: gleichnamige eigene Datei mit anderem Inhalt in Claudes Ordner bleibt beim Einschalten des Schutzes unverändert – ehrliche Meldung | ✓ bestanden |
| T-0788 R3 NIEDRIG: Arbeitskopie lässt sich nicht löschen (schreibgeschützt) – Meldung mit Namen statt still schlucken; gespeichertes Dokument bleibt, wo es war | ✓ bestanden |
| T-0788 R4 HOCH: Begleitdateien (Wiederherstellung, Notsicherung, Zwischendatei) bleiben nicht in Claudes Ordner – die Wiederherstellung liegt am neuen Ort | ✓ bestanden |
| T-0788 R4 HOCH: Versionen ziehen beim Verlegen einzeln mit (kopiert, geprüft, dann entfernt) – in Claudes Ordner bleibt nichts mit Lebenden, die Meldung widerspricht sich nicht | ✓ bestanden |
| T-0788 R4 MITTEL: „Speichern unter“ in einen Unterordner unterhalb von Claudes Ordnern legt den geschützten Stammbaum nicht dort ab; das neue Ziel liegt nie darunter | ✓ bestanden |
| T-0788 R4 NIEDRIG: Verlegen scheitert (Ziel nicht schreibbar) – Schutz gilt trotzdem, nichts geht verloren, die Meldung sagt, dass die Kopie noch in Claudes Ordner liegt | ✓ bestanden |
| T-0788 R5 MITTEL: „Speichern unter“ über eine Junction auf Claudes Ordner legt den geschützten Stammbaum nicht dort ab | ✓ bestanden |
| T-0788 R5 NIEDRIG/MITTEL: Verlegen entfernt nur eigene Zwischendateien – eine fremde „….tdoc.notiz.tmp“ bleibt unverändert | ✓ bestanden |
| T-0788 Stammbaum (UI): GEDCOM aus einem Fremdprogramm einlesen (Knopf), zweite Datei in ANSEL per Ziehen in neuen Reiter; Export behält unbekannte Angaben | ✓ bestanden |
| T-0788 Stammbaum (UI): Person im Baum anklicken wählt sie, Mausrad zoomt, Ziehen verschiebt, Rechtsklick-Menü, „In die Mitte“, Nachkommen-Ansicht, Entf löscht, Rückgängig | ✓ bestanden |
| T-0788 Stammbaum (UI): Stufe Einfach zeigt Personenzeile, Baum und genau eine goldene Hauptaktion („Person“) | ✓ bestanden |
| T-0788 Stammbaum (UI): leere Vorlage → erste Person → Vater (Menüband) → Mutter (Klick auf „+ Mutter“ im Baum) → Prüfung zeigt Widerspruch → alle acht Ausgaben als echte Dateien, Lebende ausgeblendet | ✓ bestanden |
| T-0788 Stammbaum KI: „Personen aus Text“ – Vorschau ändert nichts, „Ja, behalten“ fügt Personen und Eltern als EIN Rückgängig-Schritt ein; unlesbare Daten und Änderung von Quellen werden abgelehnt (KI ersetzt) | ✓ bestanden |
| T-0829a2 (2. Abnahme, 2) Felder, die nur beim Verlassen übernehmen: auch dort nehmen Strg+S und Strg+W das Getippte mit | ✓ bestanden |
| T-0830d Programmfenster mit nicht lesbarem Datum: Doppelklick auf Schließen stellt nur die Frage; erst ein eigener Klick schließt | ✓ bestanden |
