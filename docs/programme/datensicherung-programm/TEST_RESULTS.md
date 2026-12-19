# Sicherung & Wiederherstellen – Testergebnisse

Studio: Sicherung & Wiederherstellen (STUDIO-BACKUP-01) · Bereich: System & Sicherheit · Seite: `datensicherung-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 15 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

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
| T-0821k K8 Sicherung & Wiederherstellen: Knopfleiste aus → Menü „Jetzt sichern“ schreibt einen Stand ins Ziel | ✓ bestanden |
| T-0821k W3: Speicher, Fernzugriff, Abgleich und Datensicherung – die KI-Sicht enthält keinen echten Benutzerordner (auch nicht über die Claude-Brücke); die Seiten sind sensibel wie Autostart und Protokolle | ✓ bestanden |
| T-0821k W4: Datensicherung verschlüsselt erst, wenn „Passwort wiederholen“ übereinstimmt – sonst verständliche Meldung und kein Stand | ✓ bestanden |
| T-0821k2 (5): Datensicherung – sichtbare Beschriftungen „Passwort“ und „Passwort wiederholen“ an den Feldern; der Name des Feldes enthält die Beschriftung | ✓ bestanden |
| T-0825d 3 (UI): „Nur Geändertes neu speichern“ ist aus, bis die Person den Haken setzt; der zweite Stand schreibt nichts neu und ist vollständig; „alles lesen und prüfen“ gilt genau einmal und findet eine Änderung mit gleicher Zeit und Größe | ✓ bestanden |
| T-0825i 8 (Entscheidung vom 08.12.2026): „Nur Geändertes neu speichern“ ist bei jeder neuen Sicherung aus, in Vorlagen, bei weiteren Aufträgen und in alten Dateien | ✓ bestanden |
