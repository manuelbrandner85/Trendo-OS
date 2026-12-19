# Installer bauen – Testergebnisse

Studio: Installer bauen (STUDIO-INSTALLER-01) · Bereich: Entwickeln · Seite: `installer-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 11 · Fehlgeschlagen 0 · Übersprungen 3 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0825a (STUDIO-INSTALLER-01) ECHT: lokale KI (Ollama) schreibt Neuerungen (nur mit TRENDO_T0825A_ECHT) | übersprungen |
| T-0825a Kinderprofil: In allen vier Studios baut, startet und exportiert ein Kind kein Programm und vertraut keinem fremden Projekt; Entwerfen geht | ✓ bestanden |
| T-0825a STUDIO-INSTALLER-01 Angaben per Klick: Kennung folgt dem Namen, bis man sie selbst setzt; PNG wird ein Symbol in sieben Größen; Getipptes überlebt den Ansichtswechsel; ein Befund springt zur Datei; Laufwerk und Benutzerordner sind kein Programmordner | ✓ bestanden |
| T-0825a STUDIO-INSTALLER-01 Auftrag: aus vier Angaben wird ein Inno-Setup-Skript; Pfade, Klammern und falsche Versionen werden abgelehnt | ✓ bestanden |
| T-0825a STUDIO-INSTALLER-01 Claude baut: Beispiel nehmen, Angaben ändern, prüfen, bauen, speichern, exportieren ohne Karte; sieht nur den Ordnernamen; Ordner, Symbol und Lizenz bleiben bei der Person | übersprungen |
| T-0825a STUDIO-INSTALLER-01 ECHT: Beispiel nehmen, prüfen, Setup bauen, alle Exporte nacheinander, jede Datei bleibt, kein Benutzerpfad; Verlassen springt nicht zurück; nach einer Änderung gilt das Setup nicht mehr als fertig; Abbrechen endet | übersprungen |
| T-0825a STUDIO-INSTALLER-01 Fremdes Setup: Öffnen liest den genannten Ordner nicht, Prüfen, Bauen und Exporte sind gesperrt, Claude kann weder vertrauen noch den Ordner setzen | ✓ bestanden |
| T-0825a STUDIO-INSTALLER-01 KI „neuerungen.schreiben“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; ältere Neuerungen bleiben; alles andere ist gesperrt; die KI sieht weder Pfad noch Symbol | ✓ bestanden |
| T-0825a STUDIO-INSTALLER-01 Menüleiste: Knopfleiste aus → Ordner, Symbol, Dateien, Prüfen und alle Ansichten über das Menü; der goldene Hauptschritt ist der nächste Schritt; keine Ansicht ist überladen | ✓ bestanden |
| T-0825i 7: Der Installer sagt, dass das schnelle Setup den Lizenztext nicht anzeigt; die Dokumentation nennt fehlende PDF-Zeichen schon vor dem Export in der Statusleiste | ✓ bestanden |
| T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich | ✓ bestanden |
| T-0825k B14 Installer: Der Programmordner wird im Hintergrund gelesen, „Abbrechen“ lässt die Angaben, wie sie waren, Schließen hält nicht auf | ✓ bestanden |
| T-0825k B6: Im kleinen Fenster mit Knopfleiste ist die Meldung ganz zu lesen, kein Menü weicht, nichts überdeckt sich | ✓ bestanden |
| T-0825k C2: Die Arbeitsfläche reicht bis zur Statuszeile unten im Fenster, in jeder Größe; die Seite selbst rollt nicht | ✓ bestanden |
