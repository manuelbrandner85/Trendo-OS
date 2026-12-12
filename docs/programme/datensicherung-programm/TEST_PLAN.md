# Sicherung & Wiederherstellen – Testplan

Studio: Sicherung & Wiederherstellen (STUDIO-BACKUP-01) · Bereich: System & Sicherheit · Seite: `datensicherung-programm` · Stand: 0.9.142 (Stand 51ca3f0)

16 Tests sprechen dieses Programm an.

- T-0821c (STUDIO-FILESYNC-01, STUDIO-BACKUP-01) ECHT: lokale KI (Ollama) – Filter vorschlagen und Sicherungsauftrag anlegen in den offenen Dokumenten (nur mit TRENDO_T0821C_ECHT)
- T-0821c E2E Claude Sicherung: „Jetzt sichern“, „Ja, zurückspielen“ und „Ja, aufräumen“ – jede Karte nennt die Wirkung; Nein: Ziel und Quelle byte-gleich; auch nach Ja lehnt jeder Knopf während des KI-Schritts ab (ki.denied); die Person selbst löst genau diese Wirkung aus
- T-0821c Lehre Kinderprofil: nur freigegebene Ordner – fremder Ordner für links/rechts, Quelle, Ziel oder Stand wird abgelehnt (rbac.denied); ein Paar, dessen Ordner nicht (mehr) freigegeben ist, wird nicht verglichen
- T-0821c STUDIO-BACKUP-01 Adapter: Aufbewahrung durchrechnen – ein Jahr mit derselben Regel wie das Studio (letzte N, je Tag, je Monat), der neueste Stand bleibt; sichert nichts
- T-0821c STUDIO-BACKUP-01 Fremdformat: ZIP-Stand mit 7-Zip geprüft („7z t“ ohne Fehler) und entpackt – jede Datei hat die SHA-256 der Inhaltsliste
- T-0821c STUDIO-BACKUP-01 Fremdformat: ZIP-Stand mit tar.exe (Windows) gelistet und entpackt – Umlaute erhalten, jede Datei hat die SHA-256 der Inhaltsliste
- T-0821c STUDIO-BACKUP-01 Sicherung (UI): Ordner und Ziel wählen → „Jetzt sichern“ legt ZIP mit Inhaltsliste an (Explorer-lesbar) → Prüfen → Öffnen → Datei wählen → Plan (vorhandene bleiben) → „ersetzen“ → Ja → Inhalt zurück, heutige Fassung im Papierkorb → Aufräumen mit Ja → Inhaltsliste als CSV
- T-0821c STUDIO-BACKUP-01 Sicherung KI: „auftrag.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ legt einen Auftrag ohne Ziel an (Quellen nur bekannte Ordner, EIN Rückgängig-Schritt); fremder Pfad und Änderung bestehender Aufträge werden abgelehnt (KI ersetzt)
- T-0821c STUDIO-BACKUP-01 Sicherung Rechte: Kinderprofil darf Stände prüfen und öffnen; „Jetzt sichern“ und „Ja, zurückspielen“ lehnt der Rechte-Kern ab (rbac.denied), kein Stand entsteht, keine Datei ändert sich
- T-0821c STUDIO-BACKUP-01 Sicherung verschlüsselt (UI): Passwortfeld, Stand „.zip.tsich“ ohne Klartext, falsches Passwort → klare Meldung, richtiges → Prüfen bestanden; das Passwort steht nirgends im Dokument
- T-0821k K8 Sicherung & Wiederherstellen: Knopfleiste aus → Menü „Jetzt sichern“ schreibt einen Stand ins Ziel
- T-0821k W3: Speicher, Fernzugriff, Abgleich und Datensicherung – die KI-Sicht enthält keinen echten Benutzerordner (auch nicht über die Claude-Brücke); die Seiten sind sensibel wie Autostart und Protokolle
- T-0821k W4: Datensicherung verschlüsselt erst, wenn „Passwort wiederholen“ übereinstimmt – sonst verständliche Meldung und kein Stand
- T-0821k2 (5): Datensicherung – sichtbare Beschriftungen „Passwort“ und „Passwort wiederholen“ an den Feldern; der Name des Feldes enthält die Beschriftung
- T-0825d 3 (UI): „Nur Geändertes neu speichern“ ist aus, bis die Person den Haken setzt; der zweite Stand schreibt nichts neu und ist vollständig; „alles lesen und prüfen“ gilt genau einmal und findet eine Änderung mit gleicher Zeit und Größe
- T-0825i 8 (Entscheidung vom 08.12.2026): „Nur Geändertes neu speichern“ ist bei jeder neuen Sicherung aus, in Vorlagen, bei weiteren Aufträgen und in alten Dateien
