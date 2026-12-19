# Formulare ausfüllen – Testergebnisse

Studio: Formulare ausfüllen (STUDIO-FORMS-01) · Bereich: Arbeiten & Büro · Seite: `formulare-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 19 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| B6 UI: Präparierte PDF wird in Trendo PDF, PDF-Werkstatt, Formulare und Verträgen verständlich abgelehnt – Trendo läuft weiter | ✓ bestanden |
| FO-02/03/04 UI: auf der Seite tippen, ankreuzen, auswählen; Pflichtfeld-Hinweis verschwindet; geglättet speichern – Werte stehen fest im Text der Seite | ✓ bestanden |
| FO-05 UI: Formular ohne Felder – Text, Datum und Häkchen per Klick setzen, Unterschrift zeichnen und setzen, speichern | ✓ bestanden |
| FO-06 UI: „Meine Angaben“ speichern (IBAN geprüft), einsetzen – IBAN nur maskiert und nie im Dokument; beim Speichern steht sie in der PDF | ✓ bestanden |
| Formulare: eigene Seite im Studio; Beispiel-Antrag zeigt Felder auf der Seite und in der Liste, leere Pflichtfelder sind markiert | ✓ bestanden |
| STUDIO-FORMS-01 Adapter: Feldnamen werden „Meinen Angaben“ zugeordnet – ohne Werte, Pflichtfeld Felder | ✓ bestanden |
| T-0705 Absturz in allen sieben Büro-Studios: Änderung per Klick, Sicherungstakt (≤ 20 s), Fenster stirbt ohne Speichern – das neue Fenster bietet „Wiederherstellen“ an und bringt jede Änderung zurück | ✓ bestanden |
| T-0705 Echtlauf Formulare: AcroForm-PDF von LibreOffice öffnen, Felder auf der Oberfläche ausfüllen, speichern und geglättet speichern – qpdf liest die Feldwerte bzw. findet keine Felder mehr, LibreOffice öffnet beide | übersprungen |
| T-0705 Formulare, Verträge, Bewerbung, Karten: Datei auf die Arbeitsfläche ziehen öffnet bzw. hängt an; Rechtsklick am Vertrag schreibt die Kündigung als PDF | ✓ bestanden |
| T-0705 Klick bis Datei – Formulare: kein Formular, „Formular öffnen …“, Felder auf der Seite ausgefüllt, gespeichert (Felder bleiben) und fertig geglättet (Werte fest in der Seite) | ✓ bestanden |
| T-0829e5 Kopfzeile: auch im engen Fenster ist jeder Knopf ganz zu sehen, mit und ohne Knopfleiste; die Höhe springt nach dem ersten Zeichnen nicht; Reiter stehen oben, sobald dort Platz ist | ✓ bestanden |
| T-0829e5: Festschreiben behält mehrere Zeilen mit Umbruch, Ausrichtung und Schriftart des Felds – gedreht wie ungedreht | ✓ bestanden |
| T-0829e5: ein altes Dokument mit mehrdeutigem kurzen Feldnamen meldet den Wert und die möglichen Felder beim Öffnen und beim Speichern; ein Klick trägt ihn ein | ✓ bestanden |
| T-0829e5: eine alte Notsicherung aus „Trendo PDF“ mit kurzen Feldnamen füllt eindeutige Felder und meldet den Rest, kein Feld wird still leer | ✓ bestanden |
| T-0829e5: gibt es „ort“ und „kunde.ort“, meldet ein altes Dokument, dass der Wert nur noch in „ort“ steht; „So lassen“ beendet den Hinweis, ein neues Dokument meldet nichts | ✓ bestanden |
| T-0829e6: alte Notsicherung aus „Trendo PDF“ mit geleertem kurzen Feldnamen – Hinweis nennt die Felder mit Vorbelegung, nie still | ✓ bestanden |
| T-0829e6: altes Dokument mit geleertem kurzen Feldnamen und vorbelegter PDF – Karte beim Öffnen, Meldung beim Speichern, ein Klick leert alle diese Felder | ✓ bestanden |
| T-0829e6: ein geleertes altes Feld meldet nichts, wenn die Felder in der Datei ohnehin leer sind | ✓ bestanden |
| T-0829e6: gibt es „ort“ und „kunde.ort“ (vorbelegt), meldet ein geleertes altes „ort“, dass „kunde.ort“ wieder die Vorbelegung hat | ✓ bestanden |
| T-0829e6: „Trendo PDF“ legt im Kinderprofil nichts neben eine Datei außerhalb der Freigabe (Drehen, Anmerkung); Erwachsene wie bisher | ✓ bestanden |
