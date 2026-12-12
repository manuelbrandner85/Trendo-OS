# STUDIO-ART-01 – Künstlerstudio: Funktionskatalog

Funktionen nach den Vorbildern (Krita, Procreate, Clip Studio Paint, Rebelle – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/kunst-krita-procreate.md`, Anforderungen `docs/nachbau/kuenstlerstudio/anforderungen.md`), Stand 12.12.2026.
„Stand“: umgesetzt = im Code mit Test; offen = fehlt; teilweise = im Code, aber unvollständig oder ohne eigenen Test.

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| ART-01 | Pinsel-Engine aus Tupfern, Stiftdruck steuert Breite, Marker baut sich nicht auf | Krita, Procreate | umgesetzt | Strich lückenlos, weicher Rand, Druck ändert die Breite | KuenstlerTests, Kuenstlerstudio_Ui |
| ART-02 | Pinselsatz mit Radierer, Glätten der Eingabe | Procreate StreamLine | umgesetzt | Radierer senkt Deckkraft, Glätten verringert Zittern | KuenstlerTests |
| ART-03 | Ebenen: anlegen, kopieren, verschieben, verbinden, sperren, Deckkraft sperren | Krita | umgesetzt | letzte Ebene bleibt, Deckkraft sperren färbt nur Gemaltes | KuenstlerTests, Kuenstlerstudio_Ui |
| ART-04 | Mischarten nach den Compositing-Formeln | Krita | umgesetzt | Formeln nachgerechnet | KuenstlerTests |
| ART-05 | Farbrad, Hex, Paletten (.gpl), Farben aus Foto, Harmonien | Krita, Procreate | umgesetzt | Rundreise .gpl, drei Farbflächen gefunden | KuenstlerTests, Kuenstlerstudio_Ui |
| ART-06 | Spiegeln (auch radial), Perspektive mit Fluchtpunkten, Lineal, gerade Linie | Procreate Zeichenhilfe, Clip Studio | umgesetzt | Spiegelpunkte, Einrasten auf den Fluchtpunkt | KuenstlerTests, Kuenstlerstudio_Ui |
| ART-07 | Referenzbild mit Farbaufnahme, Posenpuppe, Ideenskizze nur als Referenz | Clip Studio 3D-Puppe | umgesetzt | Puppe mit 13 Knochen, Skizze nie als Ebene | KuenstlerTests, Kuenstlerstudio_Ui |
| ART-08 | Auswahl als Rechteck oder Lasso, Inhalt verschieben, skalieren, löschen | Krita, Procreate | umgesetzt | echte Pixel vorher/nachher, Rückgängig je Schritt | T0733_BildMalen_Ui |
| ART-09 | Skizze säubern und Vorfärben geschlossener Flächen | Clip Studio | umgesetzt | Linienebene ohne Krümel, nur geschlossene Flächen gefüllt | KuenstlerTests, Kuenstlerstudio_Ui |
| ART-10 | Zeitraffer als Video, Export PNG, ORA, PSD; Druckdatei 300 dpi mit Beschnitt; Portfolio | Procreate Zeitraffer | umgesetzt | ORA-Rundreise, Druckmaße A4 mit 3 mm Beschnitt | KuenstlerTests, Kuenstlerstudio_Ui |
| ART-11 | Geführte Malkurse, die jeden Schritt prüfen | – | umgesetzt | Kurs geht erst weiter, wenn die Bedingung erfüllt ist | KuenstlerTests, Kuenstlerstudio_Ui |
| ART-12 | Leinwand zoomen, verschieben und drehen | Procreate, Krita | teilweise | Zoomen und Verschieben vorhanden, Drehen fehlt | – |
| ART-13 | Füllwerkzeug mit Lückenschluss | Clip Studio | offen | – | – |
| ART-14 | Eigene Pinsel bauen (Spitze aus Bild, Struktur) | Krita, Procreate Brush Studio | offen | – | – |
| ART-15 | Natur-Farbmischung nass-in-nass | Rebelle | offen | – | – |
