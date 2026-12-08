# Installer bauen – Testergebnisse

Studio: Installer bauen (STUDIO-INSTALLER-01) · Bereich: Entwickeln · Seite: `installer-programm` · Stand: 0.9.142 (Stand e5a2e2d)

Lauf: `a1.trx, a2.trx, a3.trx, eigene.trx, kern.trx`

Bestanden 8 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0825a (STUDIO-INSTALLER-01) ECHT: lokale KI (Ollama) schreibt Neuerungen (nur mit TRENDO_T0825A_ECHT) | übersprungen |
| T-0825a Kinderprofil: In allen vier Studios baut, startet und exportiert ein Kind kein Programm und vertraut keinem fremden Projekt; Entwerfen geht | ✓ bestanden |
| T-0825a STUDIO-INSTALLER-01 Angaben per Klick: Kennung folgt dem Namen, bis man sie selbst setzt; PNG wird ein Symbol in sieben Größen; Getipptes überlebt den Ansichtswechsel; ein Befund springt zur Datei; Laufwerk und Benutzerordner sind kein Programmordner | ✓ bestanden |
| T-0825a STUDIO-INSTALLER-01 Auftrag: aus vier Angaben wird ein Inno-Setup-Skript; Pfade, Klammern und falsche Versionen werden abgelehnt | ✓ bestanden |
| T-0825a STUDIO-INSTALLER-01 Claude baut: Beispiel nehmen, Angaben ändern, prüfen, bauen, speichern, exportieren ohne Karte; sieht nur den Ordnernamen; Ordner, Symbol und Lizenz bleiben bei der Person | ✓ bestanden |
| T-0825a STUDIO-INSTALLER-01 ECHT: Beispiel nehmen, prüfen, Setup bauen, alle Exporte nacheinander, jede Datei bleibt, kein Benutzerpfad; Verlassen springt nicht zurück; nach einer Änderung gilt das Setup nicht mehr als fertig; Abbrechen endet | ✓ bestanden |
| T-0825a STUDIO-INSTALLER-01 Fremdes Setup: Öffnen liest den genannten Ordner nicht, Prüfen, Bauen und Exporte sind gesperrt, Claude kann weder vertrauen noch den Ordner setzen | ✓ bestanden |
| T-0825a STUDIO-INSTALLER-01 KI „neuerungen.schreiben“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; ältere Neuerungen bleiben; alles andere ist gesperrt; die KI sieht weder Pfad noch Symbol | ✓ bestanden |
| T-0825a STUDIO-INSTALLER-01 Menüleiste: Knopfleiste aus → Ordner, Symbol, Dateien, Prüfen und alle Ansichten über das Menü; der goldene Hauptschritt ist der nächste Schritt; keine Ansicht ist überladen | ✓ bestanden |
