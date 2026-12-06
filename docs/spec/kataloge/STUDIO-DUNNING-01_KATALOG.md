# STUDIO-DUNNING-01 – Mahnungen: Funktionskatalog

Funktionen nach den Vorbildern (easybill, Lexware Office, sevDesk, weclapp – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/mahnungen-easybill-lexware.md`), Stand 06.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0820a_Geld = Kern, T0820aGeld_Ui = Oberfläche, T0820a_Fremd = Prüfung im Zielprogramm).

| Nr | Funktion | Vorbild | Stand | Test |
|---|---|---|---|---|
| MN-01 | Überfällige Rechnungen aus „Geld“ übernehmen (nicht doppelt) | Lexware „Überfällige“ | umgesetzt | T0820a_Geld, T0820aGeld_Ui |
| MN-02 | Mahnlauf: Vorschläge „Jetzt mahnen“, Stufen Erinnerung → 1. → 2. Mahnung mit Fristen (ein Rückgängig-Schritt) | easybill, weclapp | umgesetzt | T0820a_Geld, T0820aGeld_Ui |
| MN-03 | Verbraucher: Verzug ohne Hinweis erst durch Mahnung, erste Erinnerung ohne Gebühr | § 286 BGB | umgesetzt | T0820a_Geld |
| MN-04 | Verzugszinsen 5/9 Prozentpunkte über Basiszins, je Basiszins-Halbjahr ein Abschnitt | § 288 BGB, weclapp | umgesetzt | T0820a_Geld |
| MN-05 | Basiszins-Tabelle als Einstellung mit Stand und Quelle; fehlender Satz meldet sich verständlich | – | umgesetzt | T0820a_Geld |
| MN-06 | Mahngebühr je Stufe, B2B-Pauschale 40 € mit Anrechnung | § 288 Abs. 5 BGB, Lexware | umgesetzt | T0820a_Geld |
| MN-07 | Mahnsperre je Posten (auch per Rechtsklick) | weclapp | umgesetzt | T0820a_Geld, T0820aGeld_Ui |
| MN-08 | Zahlungseingang und Teilzahlung; Zahlung in „Geld“ beendet den Lauf | sevDesk „Als bezahlt“ | umgesetzt | T0820a_Geld, T0820aGeld_Ui |
| MN-09 | Posten von Hand und Liste (CSV) einlesen, falsche Eingaben mit verständlicher Meldung | – | umgesetzt | T0820aGeld_Ui |
| MN-10 | Mahnschreiben als PDF (qpdf geprüft) | Lexware | umgesetzt | T0820a_Geld, T0820a_Fremd |
| MN-11 | Mahnliste als CSV (in LibreOffice Calc geöffnet) | – | umgesetzt | T0820a_Fremd |
| MN-12 | E-Mail-Entwurf in „E-Mails & Termine“ erst nach „Ja“ – nichts wird gesendet | easybill Versand | umgesetzt | T0820aGeld_Ui |
| MN-13 | KI schreibt den Mahntext (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt); Drohung und erfundene Beträge abgelehnt | – | umgesetzt | T0820aGeld_Ui |
| MN-14 | Exporte ohne Formel-Einschleusung: Freitexte (Rechnung, Kunde, Text) mit = + - @ am Anfang werden in der CSV entschärft, das Dokument bleibt unverändert | OWASP CSV Injection | umgesetzt | T0820a_Sicherheit |
