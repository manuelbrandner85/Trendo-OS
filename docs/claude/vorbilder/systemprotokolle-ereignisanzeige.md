# Vorbild-Analyse Systemprotokolle: Windows-Ereignisanzeige, Zuverlässigkeitsüberwachung, BlueScreenView (Clean-Room)

- Programme: „Systemprotokolle“
- Vorbilder: Windows-Ereignisanzeige (eventvwr), Zuverlässigkeitsüberwachung (perfmon /rel), NirSoft BlueScreenView (Freeware, geschlossen) – Arbeitsweise aus öffentlicher Doku und der Bedienung
- Werkzeug: Funktionsumfang aus öffentlicher Doku. Kein fremder Code, keine fremden Grafiken oder Texte. Lesen und Export über System.Diagnostics.EventLog (MIT, Microsoft). Trendo-Stand aus Code und Tests (T-0821a), Stand 06.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ System, Anwendung und Setup lesen; Zeitraum wählbar
- ✓ Nach Art gruppiert wie die Zuverlässigkeitsüberwachung: Bluescreen, unerwartet aus, Absturz, Dienst- und Treiberfehler zuerst
- ✓ Filter nach Ebene, Protokoll, Quelle, IDs, Zeitraum und Text
- ✓ CSV-Export und EVTX-Kopie; .evtx- und .csv-Dateien öffnen
- ✓ Zeit mit Zeitzone, Zeitumstellung richtig
- ✓ KI erklärt einen Eintrag in Alltagswörtern
- ◐ EVTX-Kopie ohne eingebettete Meldungstexte – das Archivieren der Texte scheiterte auf dem Prüf-PC auch mit wevtutil; Trendo sagt das ehrlich und empfiehlt die CSV
- ✗ Eigene Ansichten mit XML-Abfrage
- ✗ Minidump-Auswertung wie BlueScreenView (braucht Debug-Symbole)

## Bedienkonzept
Oben Filter (Ebene, Protokoll, Felder), darunter Kennzahlen. Links die Gruppen „Was ist passiert“ mit den Einträgen, rechts das Detail mit Erklärung der KI, ganzem Text und „Nur diese Art zeigen“. Die goldene Hauptaktion ist die CSV der gefilterten Einträge. Trendo ändert keine Protokolle.

## Nächste Schritte
1. Weitere Protokolle wählbar machen (z. B. Microsoft-Windows-Diagnostics-Performance)
2. Gespeicherte Filter als eigene Ansichten
