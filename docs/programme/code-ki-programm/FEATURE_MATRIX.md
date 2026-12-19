# Code mit KI – Funktionsmatrix

Studio: Code mit KI (STUDIO-CODEAI-01) · Bereich: KI & Automatik · Seite: `code-ki-programm` · Stand: 0.9.154 (Stand 8272234)

Quelle: `docs/spec/kataloge/STUDIO-CODEAI-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| CA-01 | Projektordner öffnen, Projektart und Testbefehl je Art erkennen | Vorhanden | umgesetzt |
| CA-02 | Datei ansehen, bearbeiten, speichern; fremde Datei außerhalb abgelehnt | Vorhanden | umgesetzt |
| CA-03 | Dateibaum: Umbenennen, neue Datei, Ziehen aus dem Explorer (kopiert) | Vorhanden | umgesetzt |
| CA-04 | Auftrag → Plan → Unterschied je Datei → Ja/Nein je Datei, ein Rückgängig-Schritt | Vorhanden | umgesetzt |
| CA-05 | Tests nach der Änderung, bei Rot „zurücknehmen?“ | Vorhanden | umgesetzt |
| CA-06 | Claude ändert im Projektordner mit Sicherung; Zurücknehmen je Datei oder alles | Vorhanden | umgesetzt |
| CA-07 | Projektgrenzen, Not-Stopp, kein Testlauf ohne Ja; Kinder starten keine Tests | Vorhanden | umgesetzt |
| CA-08 | Tests erst nach zweitem Klick, mit Zeitlimit | Vorhanden | umgesetzt |
| CA-09 | Schnappschuss mit Prüfsummen, Zeilen-Diff, Export .patch und Bericht | Vorhanden | umgesetzt |
| CA-10 | Datei erklären und Test schreiben lassen mit Claude | Teilweise vorhanden | teilweise |
| CA-11 | Vervollständigen beim Tippen | Noch zu entwickeln | offen |
| CA-12 | Fragen an das ganze Projekt | Noch zu entwickeln | offen |
| CA-13 | Rote Tests selbst nachbessern (begrenzte Schleife mit Freigabe) | Noch zu entwickeln | offen |
| CA-14 | Zurückspulen auf einen beliebigen früheren Auftrag | Noch zu entwickeln | offen |

## Werkzeuge der Oberfläche
- Ordner öffnen … (Projekt)
- Datei speichern (Projekt)
- Im Code-Editor öffnen (Projekt)
- Mit KI ändern (KI)
- Mit Claude erklären (KI)
- Mit Claude ändern (KI)
- Test schreiben mit Claude (KI)
- Tests ausführen … (Prüfen)
- Schnappschuss (Prüfen)
- Seit Schnappschuss geändert (Prüfen)
- Änderungen (.patch) (Exportieren)
- Bericht (.md) (Exportieren)
