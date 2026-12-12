# Speicher aufräumen – Funktionsmatrix

Studio: Speicher aufräumen (STUDIO-DISKCLEAN-01) · Bereich: System & Sicherheit · Seite: `speicher-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Quelle: `docs/spec/kataloge/STUDIO-DISKCLEAN-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| DC-01 | Ordner oder Laufwerk einlesen – im Hintergrund, abbrechbar, mit Fortschritt; nicht lesbare Ordner werden gezählt und genannt | Vorhanden | umgesetzt |
| DC-02 | Belegung als Kachelkarte (Fläche nach Größe), hinein und eine Ebene hoch; dieselbe Ebene als Liste für Tastatur und Screenreader | Vorhanden | umgesetzt |
| DC-03 | Große Dateien ab einstellbarer Grenze (MB) | Vorhanden | umgesetzt |
| DC-04 | Alte Dateien (lange nicht geändert, ab Mindestgröße) | Vorhanden | umgesetzt |
| DC-05 | Doppelte Dateien: erst gleiche Größe, dann die ersten 64 KB, dann SHA-256 über die ganze Datei | Vorhanden | umgesetzt |
| DC-06 | Sichere Kategorien: Temp-Dateien älter als N Tage (ohne Trendos und fremde laufende Ordner), Download-Altlasten, Papierkorb nur als Anzeige | Vorhanden | umgesetzt |
| DC-07 | Gesperrt: Laufwerkswurzel, Windows-, Programm- und Trendo-Ordner, Papierkorb-Ordner, Systemdateien, Netz- und unvollständige Pfade | Vorhanden | umgesetzt |
| DC-08 | Plan → Vorschau → Ja: alles nur in den Papierkorb, nie endgültig; ohne Papierkorb auf dem Laufwerk wird nichts gelöscht | Vorhanden | umgesetzt |
| DC-09 | Zurückholen aus dem Papierkorb an den alten Platz | Vorhanden | umgesetzt |
| DC-10 | Bericht als CSV (in LibreOffice Calc geöffnet, Formelzeichen entschärft) und als PDF (qpdf geprüft) | Vorhanden | umgesetzt |
| DC-11 | Speichern und Laden des Berichts mit Plan und Status | Vorhanden | umgesetzt |
| DC-12 | KI „Aufräumen vorschlagen“ merkt nur Gefundenes vor (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt); gesperrte und fremde Pfade abgelehnt | Vorhanden | umgesetzt |
| DC-13 | Kinderprofil und Nicht-Verwalter sehen nur an – „Plan ausführen“ aus, klarer Satz, Protokoll rbac.denied | Vorhanden | umgesetzt |
| DC-14 | Papierkorb leeren | Noch zu entwickeln | bewusst nicht (macht die Person selbst im Papierkorb) |
| DC-15 | Windows-Speicheroptimierung (Storage Sense) einstellen | Noch zu entwickeln | fehlt |

## Werkzeuge der Oberfläche
- Ordner einlesen … (Einlesen)
- Sichere Kategorien prüfen (Einlesen)
- Abbrechen (Einlesen)
- Plan ausführen … (Aufräumen)
- Bericht als Tabelle (CSV) (Exportieren)
- Bericht (PDF) (Exportieren)
