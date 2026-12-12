# Trendo Präsentation – Testergebnisse

Studio: Texte & Tabellen (SYS-10) · Bereich: Arbeiten & Büro · Seite: `praesentation` · Stand: 0.9.142 (Stand 51ca3f0)

Lauf: `api.trx, gruppe-1.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, kern.trx`

Bestanden 30 · Fehlgeschlagen 0 · Übersprungen 2 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| SYS-02/SYS-10: Dateiregal filtert nach Art, neueste zuerst, ohne Office-Sperrdateien | ✓ bestanden |
| SYS-10 (T-0244 getrennt): Metadaten aus einem echten LibreOffice-PDF entfernt | übersprungen |
| SYS-10 (UI): Tabs; Aufgabe anlegen/erledigen; Tabelle anzeigen; Text zählen; Drucken nur nach Bestätigung | ✓ bestanden |
| SYS-10 F1/U1/U2: Start mit Programmkacheln und Vorlagen; Dokumente als Kacheln mit Filter; Öffnen im passenden Programm | ✓ bestanden |
| SYS-10 wie Microsoft 365: Dokumente suchen (alle Wörter im Namen), Anheften mit zeigt sie oben unter „Angeheftet“, Lösen nimmt sie weg; gelöschte Datei verschwindet | ✓ bestanden |
| SYS-10-P01 (T-0244 getrennt): LibreOffice öffnet ein von Trendo erzeugtes DOCX | ✓ bestanden |
| SYS-10-P02/P11: Neues DOCX/XLSX; Tabelle ohne Office lesen (XLSX + CSV mit ; und Anführungszeichen) | ✓ bestanden |
| SYS-10-P04: Zuletzt verwendet – neueste zuerst | ✓ bestanden |
| SYS-10-P05/P06: Seitenzahl und A4 eines echten LibreOffice-PDFs | ✓ bestanden |
| SYS-10-P07: Text aus einem echten PDF | ✓ bestanden |
| SYS-10-P08 (T-0244 getrennt): Scan → durchsuchbares PDF mit Tesseract | übersprungen |
| SYS-10-P10: Serienbrief – N Zeilen = N Dateien, Platzhalter auch über Formatgrenzen | ✓ bestanden |
| SYS-10-P12/P21: Protokoll als DOCX + Aufgaben als .ics (VTODO mit Fälligkeit und Erinnerung) | ✓ bestanden |
| SYS-10-P13: Rechtschreibung mit Hunspell-Wörterbuch (Suffixe, Großschreibung, einfache Komposita) | ✓ bestanden |
| SYS-10-P14/P15: Wörter, Sätze, Lesbarkeit; Vergleich markiert Änderungen | ✓ bestanden |
| SYS-10-P16: Metadaten aus DOCX und PDF entfernen (PDF bleibt gültig) | ✓ bestanden |
| SYS-10-P17 (T-0244 getrennt): PDF zusammenfügen = Summe der Seiten, Teilen stimmt | ✓ bestanden |
| SYS-10-P19/P24/P09: Versionen vor dem Überschreiben, Export-Paket mit stimmender SHA-Liste, Vorlagen mit Version | ✓ bestanden |
| SYS-10-P20: Suche in Dokumenten mit Fundstelle (DOCX, TXT, PDF) | ✓ bestanden |
| SYS-10-P22: Unterschrift als Bild in DOCX (Kopie, mit Hinweis „nicht rechtsverbindlich“) | ✓ bestanden |
| SYS-10-P23: PDF-Formular lesen und ausfüllen (Kopie, inkrementell, Original unverändert) | ✓ bestanden |
| SYS-10-P25: Barrierefreiheits-Bericht listet Mängel | ✓ bestanden |
| T-0229 G1/P7: Startseite mit Vorlagen; Folien aus Stichpunkten; Folienleiste zeigt alle Folien | ✓ bestanden |
| T-0229 P1/P2/P3: Neue Folie mit Layout, Text bearbeiten, Formen/Tabelle einfügen, mit Pfeiltasten schieben, Design, Sortieren, Rückgängig | ✓ bestanden |
| T-0229 P4/P5: Vorführung – Animationen per Klick, dann nächste Folie, schwarz, Laserpointer, Referentenansicht mit Notizen, Esc beendet | ✓ bestanden |
| T-0229 P6: Speichern als PPTX und wieder öffnen, Zuletzt geöffnet, Als PDF, Diagramm aus Trendo Tabelle | ✓ bestanden |
| T-0682 Präsentation: fremde PPTX – Strg+S lässt das Original bytegleich; Kopie und „Trotzdem“ mit Sicherung „Name.original.pptx“ | ✓ bestanden |
| T-0682: ODT wie DOCX geschützt; ODS und ODP kann Trendo nicht zurückschreiben – nur „Als Kopie speichern“ (XLSX/PPTX), Strg+S lässt das Original; ältere Sicherung wird nicht überschrieben | ✓ bestanden |
| T-0701 Präsentation: fremde PPTX – Design der Datei als eigene Kachel; im Textfeld auf der Folie ein Wort markieren und Strg+B/Strg+I nur dort; Strg+S behält Design, Animation und alle Textformate | ✓ bestanden |
| T-0714 Präsentation: Titel geschrieben und Folie dupliziert, Fenster ohne Speichern geschlossen → Karte → Wiederherstellen bringt die Folien; Speichern räumt weg | ✓ bestanden |
| T-0714 Text und Präsentation: 100 Rückgängig-Schritte wie die Hülle (vorher 80) | ✓ bestanden |
| T-0776 echt: Texte (SYS-10) – Trendo schreibt DOCX und ODT, LibreOffice 26 öffnet beide und liefert Überschrift, Absätze, Liste und Tabelle als Text zurück | ✓ bestanden |
