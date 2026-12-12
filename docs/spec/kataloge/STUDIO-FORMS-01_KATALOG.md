# STUDIO-FORMS-01 – Formulare ausfüllen: Funktionskatalog

Funktionen nach den Vorbildern (Adobe Fill & Sign, Xodo, PDF-XChange Editor – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/buero-fill-sign-xodo.md`, Anforderungen `docs/nachbau/formulare/anforderungen.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.
„Test“ nennt die Testklasse (FormulareTests = Kern, Formulare_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| FO-01 | Formularfelder lesen: Text, Ankreuzfeld, Auswahl, Liste, Optionsfeld, Pflicht, schreibgeschützt | PDF-XChange | umgesetzt | alle Feldarten mit Lage und Hinweistext | FormulareTests |
| FO-02 | Ausfüllen auf der Seite und in der Liste; neue Datei, Original bleibt | Fill & Sign | umgesetzt | falsche Auswahl gemeldet, Original-Bytes gleich | FormulareTests, Formulare_Ui |
| FO-03 | Pflichtfelder markieren und vor dem Speichern nennen | Xodo | umgesetzt | leeres Ankreuzfeld zählt als leer | FormulareTests, Formulare_Ui |
| FO-04 | Glätten beim Speichern („Fertig speichern“) | Xodo „Flatten“ | umgesetzt | Felder weg, PDFium liest die Werte | FormulareTests, Formulare_Ui |
| FO-05 | Ohne Felder: Text, Datum, Häkchen, Kreuz frei setzen und entfernen | Fill & Sign | umgesetzt | Setzen per Klick | FormulareTests, Formulare_Ui |
| FO-06 | Unterschrift zeichnen und setzen | Fill & Sign | umgesetzt | Bild der Unterschrift auf der Seite | FormulareTests, Formulare_Ui |
| FO-07 | „Meine Angaben“ als Vorschlag nach Feldnamen, nur lokal; IBAN geprüft und maskiert | Fill & Sign „Autofill“ | umgesetzt | nur leere Felder, nie Werte im Protokoll | FormulareTests, Formulare_Ui |
| FO-08 | KI ordnet Feldnamen den Angaben zu, ohne Werte und ohne Nebenwirkung | – | umgesetzt | Adapter | FormulareTests |
| FO-09 | Formular vorbereiten (Felder anlegen) | PDF-XChange | teilweise | im Kern mit Test, noch ohne eigene Oberfläche | FormulareTests |
| FO-10 | XFA-Formulare lesen | Acrobat | offen | – | – |
| FO-11 | Qualifizierte elektronische Signatur | Acrobat Sign | offen | heute nur Unterschrift als Bild | – |
| FO-12 | Felder in Formularen ohne Felder automatisch erkennen | Fill & Sign | offen | – | – |
