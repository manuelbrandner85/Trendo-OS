# Trendo PDF – Testplan

Studio: Texte & Tabellen (SYS-10) · Bereich: Arbeiten & Büro · Seite: `pdf` · Stand: 0.9.154 (Stand 8272234)

38 Tests sprechen dieses Programm an.

- B6 UI: Präparierte PDF wird in Trendo PDF, PDF-Werkstatt, Formulare und Verträgen verständlich abgelehnt – Trendo läuft weiter
- Klick-Audit 01.11.2026: „PDF öffnen …“ mit einer Datei, die keine PDF ist – Hinweis statt Absturz
- PDF F3: Texterkennung – ohne Tesseract ehrlicher Hinweis; mit Tesseract wird ein Bild-Scan zur durchsuchbaren PDF und die Seite als Text erkannt
- PDF F3: Unterschrift im Zeichenfeld zeichnen, dann auf die Seite klicken – fest als Bild in einer Kopie „(Trendo)“, Original unverändert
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
- T-0223 P1/P2 UI: PDF öffnen, blättern, Gehe zu, suchen, Lesezeichen – Seite wird gezeichnet
- T-0223 P3–P5 UI: Markieren in einer Kopie (Original bleibt), Seiten auswählen, Passwort setzen und wieder öffnen
- T-0303: Miniatur springt zur Seite; Seiten ordnen: Ziehen verschiebt, Drehen, Löschen, leere Seite, PDF einfügen, Rückgängig, Kopie speichern – Original bleibt
- T-0711 PDF „Seiten ordnen“: Rückgängig und jetzt auch Wiederholen über die Hülle, Notsicherung, Karte öffnet die PDF wieder im Ordnen-Modus
- T-0714 PDF-Formular: Werte tippen und ankreuzen → Rückgängig/Wiederholen; Fenster ohne Speichern geschlossen → Karte öffnet die PDF mit den Werten; „Ausgefüllt speichern“ schreibt sie und räumt die Sicherung weg
- T-0776 echt: Texte (SYS-10) – Trendo schreibt DOCX und ODT, LibreOffice 26 öffnet beide und liefert Überschrift, Absätze, Liste und Tabelle als Text zurück
- T-0829e PDF-Start: zuletzt geöffnete PDFs im Netz stehen mit Namen da, ohne angesprochen zu werden
- T-0829e2 B3: „Trendo PDF“ nennt nach Zusammenfügen, Auswählen und Teilen, was nicht übernommen wurde
- T-0829e2 W2: hält PDFium eine Datei fest, bleiben „Trendo PDF“ und die PDF-Werkstatt bedienbar und sagen, worauf sie warten; danach erscheint die Seite von selbst
- T-0829e5: eine alte Notsicherung aus „Trendo PDF“ mit kurzen Feldnamen füllt eindeutige Felder und meldet den Rest, kein Feld wird still leer
- T-0829e6: alte Notsicherung aus „Trendo PDF“ mit geleertem kurzen Feldnamen – Hinweis nennt die Felder mit Vorbelegung, nie still
- T-0829e6: „Trendo PDF“ legt im Kinderprofil nichts neben eine Datei außerhalb der Freigabe (Drehen, Anmerkung); Erwachsene wie bisher
