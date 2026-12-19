# Pflegen – Testergebnisse

Studio: Programme starten (SYS-11) · Bereich: System & Sicherheit · Seite: `prog-pflege` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 29 · Fehlgeschlagen 0 · Übersprungen 0 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Fenster: Einstellung übernehmen (Design-Knopf per Mausklick) schließt keine Fenster – alle kommen mit Lage und Zustand zurück | ✓ bestanden |
| Fenster: Ziehen an der Titelleiste verschiebt; Klick ins hintere Fenster holt es nach vorn; Reiter teilen ein Fenster | ✓ bestanden |
| SYS-11 (UI): Tabs; Verknüpfung anlegen; Zurücksetzen erst nach Bestätigung; Voraussetzungen prüfen | ✓ bestanden |
| SYS-11 T-0764 UI: Kinderprofil – „Ja, entfernen“ auf der Programm-Seite verschiebt nichts (Kern lehnt ab) | ✓ bestanden |
| SYS-11 T-0764 UI: Pflegen → Öffnen → Starten/Entfernen auf einer Seite; Entfernen mit Rückfrage in die Sicherung, Wiederherstellen bringt es zurück | ✓ bestanden |
| SYS-11 T-0764: Entfernen verschiebt in die Sicherung (nichts gelöscht), Wiederherstellen bringt es zurück, „Endgültig löschen“ gibt den Platz frei | ✓ bestanden |
| SYS-11 T-0764: GitHub-Programm entfernen nimmt es aus der Liste, Wiederherstellen trägt es wieder ein | ✓ bestanden |
| SYS-11 T-0764: Läuft das Programm noch (Datei offen), wird nichts verschoben – ganz oder gar nicht | ✓ bestanden |
| SYS-11 T-0764: Nur Trendos eigener Ordner – Pfadtricks, fremde Sicherungen und Verknüpfungen werden abgelehnt; Kinderprofil darf nichts | ✓ bestanden |
| SYS-11 T-0764: Portable, Vollpaket und GitHub erscheinen an einem Ort – mit Programmdatei, Herkunft und Größe | ✓ bestanden |
| SYS-11-P07: Portable-ZIP nur mit richtiger Prüfsumme entpacken | ✓ bestanden |
| SYS-11-P10: Verknüpfungen mit Parametern (Anführungszeichen) speichern und entfernen | ✓ bestanden |
| SYS-11-P11: Autostart lesen; ein/aus nur mit Bestätigung, nichts gelöscht | ✓ bestanden |
| SYS-11-P14: Offline-Installer – Prüfsumme aus .sha256 und SHA256SUMS, falsche/fehlende erkannt | ✓ bestanden |
| SYS-11-P15/P20: Systemvoraussetzungen blockieren mit Grund; Kompatibilitätshinweise | ✓ bestanden |
| SYS-11-P18: Zurücksetzen legt Sicherung an und lässt sich wiederherstellen | ✓ bestanden |
| SYS-11-P19/P06: Programmnamen zu Zuordnungen; Update-Text | ✓ bestanden |
| SYS-11-P21: Integrationstest startet Programm und protokolliert Version/Fehler | ✓ bestanden |
| SYS-11-P22/P23: CSV-Export und winget-Wiederherstellungsliste (Rundreise) | ✓ bestanden |
| SYS-11-P24/P25: Platz je Werkzeug; Selbsttest-Bericht ohne private Pfade | ✓ bestanden |
| SYS-11/X-09: Apps hat genau eine Unterebene; Programme und Speicher-Seite öffnen | ✓ bestanden |
| T-0764 H2: Kind – „Trendo-Einstellungen zurücksetzen“ ist gesperrt und macht kein Erwachsenen-Profil; Erwachsene setzen zurück und bleiben Erwachsene | ✓ bestanden |
| T-0764 UI: Erwachsene – Portable entpacken klappt weiter (Gegenprobe zum Kinderprofil) | ✓ bestanden |
| T-0764 UI: Kinderprofil – geprüfter Offline-Installer startet auch nach „Ja, starten“ nicht | ✓ bestanden |
| T-0764 UI: Kinderprofil – „Portable Programme: Prüfen und entpacken“ entpackt nichts (Kern lehnt ab), Erwachsene schon | ✓ bestanden |
| T-0799 P2: „Pflegen“ hat genau eine goldene Hauptaktion („Nach Updates schauen“); die anderen Knöpfe sind normal und funktionieren | ✓ bestanden |
| T-0813 E2E Programmpflege: „Ja, zurücksetzen“ (alle Einstellungen) – Nein: Einstellungsdatei byte-gleich, keine Sicherung; Ja: zurückgesetzt mit Sicherung | ✓ bestanden |
| T-0815 E2E Programmpflege: entferntes Programm „Wiederherstellen“ und „Ja, endgültig löschen“ der Sicherung – Karte nennt Programm, Datum, Größe und Ordner; Nein: Werkzeugordner byte-gleich; Ja: genau das | ✓ bestanden |
| T-0815 Erster Klick ohne eigene Karte (Programmpflege): „Endgültig löschen …“ öffnet nur die Rückfrage der Seite – keine Karte, nichts geändert; die Karte kommt erst bei „Ja, endgültig löschen“ | ✓ bestanden |
