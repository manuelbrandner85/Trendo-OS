# Sicherung & Wiederherstellen – Testergebnisse

Studio: Sicherung & Wiederherstellen (STUDIO-BACKUP-01) · Bereich: System & Sicherheit · Seite: `datensicherung-programm` · Stand: 0.9.139

Lauf: `app.trx, kern.trx`

Bestanden 9 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0821c (STUDIO-FILESYNC-01, STUDIO-BACKUP-01) ECHT: lokale KI (Ollama) – Filter vorschlagen und Sicherungsauftrag anlegen in den offenen Dokumenten (nur mit TRENDO_T0821C_ECHT) | übersprungen |
| T-0821c E2E Claude Sicherung: „Jetzt sichern“, „Ja, zurückspielen“ und „Ja, aufräumen“ – jede Karte nennt die Wirkung; Nein: Ziel und Quelle byte-gleich; auch nach Ja lehnt jeder Knopf während des KI-Schritts ab (ki.denied); die Person selbst löst genau diese Wirkung aus | ✓ bestanden |
| T-0821c Lehre Kinderprofil: nur freigegebene Ordner – fremder Ordner für links/rechts, Quelle, Ziel oder Stand wird abgelehnt (rbac.denied); ein Paar, dessen Ordner nicht (mehr) freigegeben ist, wird nicht verglichen | ✓ bestanden |
| T-0821c STUDIO-BACKUP-01 Adapter: Aufbewahrung durchrechnen – ein Jahr mit derselben Regel wie das Studio (letzte N, je Tag, je Monat), der neueste Stand bleibt; sichert nichts | ✓ bestanden |
| T-0821c STUDIO-BACKUP-01 Fremdformat: ZIP-Stand mit 7-Zip geprüft („7z t“ ohne Fehler) und entpackt – jede Datei hat die SHA-256 der Inhaltsliste | ✓ bestanden |
| T-0821c STUDIO-BACKUP-01 Fremdformat: ZIP-Stand mit tar.exe (Windows) gelistet und entpackt – Umlaute erhalten, jede Datei hat die SHA-256 der Inhaltsliste | ✓ bestanden |
| T-0821c STUDIO-BACKUP-01 Sicherung (UI): Ordner und Ziel wählen → „Jetzt sichern“ legt ZIP mit Inhaltsliste an (Explorer-lesbar) → Prüfen → Öffnen → Datei wählen → Plan (vorhandene bleiben) → „ersetzen“ → Ja → Inhalt zurück, heutige Fassung im Papierkorb → Aufräumen mit Ja → Inhaltsliste als CSV | ✓ bestanden |
| T-0821c STUDIO-BACKUP-01 Sicherung KI: „auftrag.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ legt einen Auftrag ohne Ziel an (Quellen nur bekannte Ordner, EIN Rückgängig-Schritt); fremder Pfad und Änderung bestehender Aufträge werden abgelehnt (KI ersetzt) | ✓ bestanden |
| T-0821c STUDIO-BACKUP-01 Sicherung Rechte: Kinderprofil darf Stände prüfen und öffnen; „Jetzt sichern“ und „Ja, zurückspielen“ lehnt der Rechte-Kern ab (rbac.denied), kein Stand entsteht, keine Datei ändert sich | ✓ bestanden |
| T-0821c STUDIO-BACKUP-01 Sicherung verschlüsselt (UI): Passwortfeld, Stand „.zip.tsich“ ohne Klartext, falsches Passwort → klare Meldung, richtiges → Prüfen bestanden; das Passwort steht nirgends im Dokument | ✓ bestanden |
