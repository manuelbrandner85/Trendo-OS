# Trendo Präsentation – Testplan

Studio: Texte & Tabellen (SYS-10) · Bereich: Arbeiten & Büro · Seite: `praesentation` · Stand: 0.9.154 (Stand 8272234)

41 Tests sprechen dieses Programm an.

- SYS-02/SYS-10: Dateiregal filtert nach Art, neueste zuerst, ohne Office-Sperrdateien
- SYS-10 (T-0244 getrennt): Metadaten aus einem echten LibreOffice-PDF entfernt
- SYS-10 (UI): Tabs; Aufgabe anlegen/erledigen; Tabelle anzeigen; Text zählen; Drucken nur nach Bestätigung
- SYS-10 F1/U1/U2: Start mit Programmkacheln und Vorlagen; Dokumente als Kacheln mit Filter; Öffnen im passenden Programm
- SYS-10 wie Microsoft 365: Dokumente suchen (alle Wörter im Namen), Anheften mit zeigt sie oben unter „Angeheftet“, Lösen nimmt sie weg; gelöschte Datei verschwindet
- SYS-10-P01 (T-0244 getrennt): LibreOffice öffnet ein von Trendo erzeugtes DOCX
- SYS-10-P02/P11: Neues DOCX/XLSX; Tabelle ohne Office lesen (XLSX + CSV mit ; und Anführungszeichen)
- SYS-10-P04: Zuletzt verwendet – neueste zuerst
- SYS-10-P05/P06: Seitenzahl und A4 eines echten LibreOffice-PDFs
- SYS-10-P07: Text aus einem echten PDF
- SYS-10-P08 (T-0244 getrennt): Scan → durchsuchbares PDF mit Tesseract
- SYS-10-P10: Serienbrief – N Zeilen = N Dateien, Platzhalter auch über Formatgrenzen
- SYS-10-P12/P21: Protokoll als DOCX + Aufgaben als .ics (VTODO mit Fälligkeit und Erinnerung)
- SYS-10-P13: Rechtschreibung mit Hunspell-Wörterbuch (Suffixe, Großschreibung, einfache Komposita)
- SYS-10-P14/P15: Wörter, Sätze, Lesbarkeit; Vergleich markiert Änderungen
- SYS-10-P16: Metadaten aus DOCX und PDF entfernen (PDF bleibt gültig)
- SYS-10-P17 (T-0244 getrennt): PDF zusammenfügen = Summe der Seiten, Teilen stimmt
- SYS-10-P19/P24/P09: Versionen vor dem Überschreiben, Export-Paket mit stimmender SHA-Liste, Vorlagen mit Version
- SYS-10-P20: Suche in Dokumenten mit Fundstelle (DOCX, TXT, PDF)
- SYS-10-P22: Unterschrift als Bild in DOCX (Kopie, mit Hinweis „nicht rechtsverbindlich“)
- SYS-10-P23: PDF-Formular lesen und ausfüllen (Kopie, inkrementell, Original unverändert)
- SYS-10-P25: Barrierefreiheits-Bericht listet Mängel
- T-0229 G1/P7: Startseite mit Vorlagen; Folien aus Stichpunkten; Folienleiste zeigt alle Folien
- T-0229 P1/P2/P3: Neue Folie mit Layout, Text bearbeiten, Formen/Tabelle einfügen, mit Pfeiltasten schieben, Design, Sortieren, Rückgängig
- T-0229 P4/P5: Vorführung – Animationen per Klick, dann nächste Folie, schwarz, Laserpointer, Referentenansicht mit Notizen, Esc beendet
- T-0229 P6: Speichern als PPTX und wieder öffnen, Zuletzt geöffnet, Als PDF, Diagramm aus Trendo Tabelle
- T-0682 Präsentation: fremde PPTX – Strg+S lässt das Original bytegleich; Kopie und „Trotzdem“ mit Sicherung „Name.original.pptx“
- T-0682: ODT wie DOCX geschützt; ODS und ODP kann Trendo nicht zurückschreiben – nur „Als Kopie speichern“ (XLSX/PPTX), Strg+S lässt das Original; ältere Sicherung wird nicht überschrieben
- T-0701 Präsentation: fremde PPTX – Design der Datei als eigene Kachel; im Textfeld auf der Folie ein Wort markieren und Strg+B/Strg+I nur dort; Strg+S behält Design, Animation und alle Textformate
- T-0714 Präsentation: Titel geschrieben und Folie dupliziert, Fenster ohne Speichern geschlossen → Karte → Wiederherstellen bringt die Folien; Speichern räumt weg
- T-0714 Text und Präsentation: 100 Rückgängig-Schritte wie die Hülle (vorher 80)
- T-0776 echt: Texte (SYS-10) – Trendo schreibt DOCX und ODT, LibreOffice 26 öffnet beide und liefert Überschrift, Absätze, Liste und Tabelle als Text zurück
- T-0830 (3) Präsentation: ein Text, in dem noch der Cursor steht, ist mit Strg+S in der Datei und nach dem Schließen des Fensters auf der Folie
- T-0830c (2) Alle Programme der Hülle: drei Autosicherungen während einer Eingabe ergeben höchstens einen Rückgängig-Schritt, und Escape wirkt danach wie ohne Autosicherung
- T-0830c (2) Escape verwirft das Getippte auch nach einer oder mehreren Autosicherungen, im Dokument und in der Datei; es bleibt kein Rückgängig-Schritt zurück
- T-0830c (2) Fünf Autosicherungen während einer Eingabe sind ein Rückgängig-Schritt, ob mit Enter oder mit einem Klick daneben beendet; danach beginnt ein neuer
- T-0830c (2) Nach einer Autosicherung wieder den alten Wert getippt und verlassen: der alte Wert gilt
- T-0830c (3) Baukasten: wird ein anderer Baustein eingefügt, solange ein Text offen ist, schreibt das Feld weiter in seinen eigenen Baustein
- T-0830c (3) Folie: ein geleerter Bild-Platzhalter verschwindet erst beim Verlassen; weder Autosichern noch Weitertippen trifft das nächste Objekt
- T-0830c (3) Folie: wird die Reihenfolge der Objekte geändert, solange ein Textfeld offen ist (Claude, Handy), schreibt es weiter in sein eigenes Objekt; ist das Objekt weg, in keins
- T-0830c (3) Tabelle: kommt eine Zeile dazu oder wechselt das Blatt, solange die Zelle offen ist, landet der Text in der richtigen Zelle
