# Speicher aufräumen – Umsetzungsstand

Studio: Speicher aufräumen (STUDIO-DISKCLEAN-01) · Bereich: System & Sicherheit · Seite: `speicher-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| DC-01 | Ordner oder Laufwerk einlesen – im Hintergrund, abbrechbar, mit Fortschritt; nicht lesbare Ordner werden gezählt und genannt | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| DC-02 | Belegung als Kachelkarte (Fläche nach Größe), hinein und eine Ebene hoch; dieselbe Ebene als Liste für Tastatur und Screenreader | Implementiert | `T0821aAufraeumen_Ui` |
| DC-03 | Große Dateien ab einstellbarer Grenze (MB) | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| DC-04 | Alte Dateien (lange nicht geändert, ab Mindestgröße) | Implementiert | `T0821a_Aufraeumen` |
| DC-05 | Doppelte Dateien: erst gleiche Größe, dann die ersten 64 KB, dann SHA-256 über die ganze Datei | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| DC-06 | Sichere Kategorien: Temp-Dateien älter als N Tage (ohne Trendos und fremde laufende Ordner), Download-Altlasten, Papierkorb nur als Anzeige | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| DC-07 | Gesperrt: Laufwerkswurzel, Windows-, Programm- und Trendo-Ordner, Papierkorb-Ordner, Systemdateien, Netz- und unvollständige Pfade | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| DC-08 | Plan → Vorschau → Ja: alles nur in den Papierkorb, nie endgültig; ohne Papierkorb auf dem Laufwerk wird nichts gelöscht | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| DC-09 | Zurückholen aus dem Papierkorb an den alten Platz | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| DC-10 | Bericht als CSV (in LibreOffice Calc geöffnet, Formelzeichen entschärft) und als PDF (qpdf geprüft) | Implementiert | `T0821a_Aufraeumen, T0821a_Fremd, T0821aAufraeumen_Ui` |
| DC-11 | Speichern und Laden des Berichts mit Plan und Status | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| DC-12 | KI „Aufräumen vorschlagen“ merkt nur Gefundenes vor (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt); gesperrte und fremde Pfade abgelehnt | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| DC-13 | Kinderprofil und Nicht-Verwalter sehen nur an – „Plan ausführen“ aus, klarer Satz, Protokoll rbac.denied | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| DC-14 | Papierkorb leeren | Geplant | `–` |
| DC-15 | Windows-Speicheroptimierung (Storage Sense) einstellen | Geplant | `–` |

0 von 15 Funktionen getestet.
