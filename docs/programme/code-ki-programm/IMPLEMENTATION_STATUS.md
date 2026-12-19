# Code mit KI – Umsetzungsstand

Studio: Code mit KI (STUDIO-CODEAI-01) · Bereich: KI & Automatik · Seite: `code-ki-programm` · Stand: 0.9.154 (Stand 8272234)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| CA-01 | Projektordner öffnen, Projektart und Testbefehl je Art erkennen | Implementiert | `KreativKits4Tests, KreativStudios4_Ui` |
| CA-02 | Datei ansehen, bearbeiten, speichern; fremde Datei außerhalb abgelehnt | Implementiert | `KreativStudios4_Ui` |
| CA-03 | Dateibaum: Umbenennen, neue Datei, Ziehen aus dem Explorer (kopiert) | Implementiert | `T0806Kontextmenue_Ui, T0809DateibaumZiehen_Ui` |
| CA-04 | Auftrag → Plan → Unterschied je Datei → Ja/Nein je Datei, ein Rückgängig-Schritt | Implementiert | `CodeAiKi_Ui, T0728_Bedienung_Ui` |
| CA-05 | Tests nach der Änderung, bei Rot „zurücknehmen?“ | Implementiert | `CodeAiKi_Ui` |
| CA-06 | Claude ändert im Projektordner mit Sicherung; Zurücknehmen je Datei oder alles | Implementiert | `T0688_SoftwareStudio_Ui, T0814ZustimmungRest_Ui` |
| CA-07 | Projektgrenzen, Not-Stopp, kein Testlauf ohne Ja; Kinder starten keine Tests | Implementiert | `CodeAiKi_Ui, RechteKernFix5Ui` |
| CA-08 | Tests erst nach zweitem Klick, mit Zeitlimit | Implementiert | `KreativStudios4_Ui` |
| CA-09 | Schnappschuss mit Prüfsummen, Zeilen-Diff, Export .patch und Bericht | Implementiert | `KreativKits4Tests, KreativStudios4_Ui` |
| CA-10 | Datei erklären und Test schreiben lassen mit Claude | In Arbeit | `KreativStudios4_Ui` |
| CA-11 | Vervollständigen beim Tippen | Geplant | `–` |
| CA-12 | Fragen an das ganze Projekt | Geplant | `–` |
| CA-13 | Rote Tests selbst nachbessern (begrenzte Schleife mit Freigabe) | Geplant | `–` |
| CA-14 | Zurückspulen auf einen beliebigen früheren Auftrag | Geplant | `–` |

0 von 14 Funktionen getestet.
