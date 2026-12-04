# T-0813: Zustimmung Ende-zu-Ende in allen Bereichen mit Plattenwirkung (Ziel 0.9.131)

**Ziel:** Jede Aktion mit Plattenwirkung, die Claude über die Brücke auslösen kann, fragt über die vorhandene Zustimmungskarte; je Bereich ein Ende-zu-Ende-Test über den echten Claude-Weg; ein datengetriebener Wächter hält die Tabelle aktuell.
**Branch:** claude/T-0813-zustimmung-e2e (Basis main cfb4d65a1, 0.9.130)
**Dateien/Bereich:** `src/Trendo.Core/W2/ClaudePlatte.cs` (Liste `PlattenKnoepfe`), `src/Trendo.App/MainWindow.ClaudeBridge.cs` (Kartentext mit Ziel, zustandsabhängige Rückfrage `PlatteJetzt`, Werkzeug `speichern`), `MainWindow.ClaudeOperate.cs` (Plan-Karte), `MainWindow.ProgramShell.cs` (Ziel von Speichern unter/Export), `MainWindow.Helfer.cs` (Notizbuch). Tests neu: Kern `T0813ZustimmungAbdeckung`, App `T0813Luecken_Ui`, `T0813ZustimmungE2E_Ui`, Hilfe `PlatteE2E`; Bildfall `zustimmung` in `tools/Trendo.Render/Program.cs`. Beleg `reports/T-0813/`.
**Fertig, wenn:**
- [x] Punkt 1: Bestand `reports/T-0813/bestand.md` (Bereich, Aktion, Plattenwirkung, Zustimmung, E2E) – erzeugt aus der Wächter-Tabelle
- [x] Punkt 2: Lücken über `PlattenKnoepfe`/Zustimmungskarte geschlossen, kein zweiter Mechanismus; Ausnahmen begründet in der Tabelle; Kinderprofil bleibt gesperrt
- [x] Punkt 3: je neu abgedecktem Bereich ein E2E-Test (Nein → byte-gleich und Karte weg, Ja → genau die angekündigte Änderung, Karte nennt Pfad/Namen); Wächter wird rot bei Aktion ohne Eintrag
- [x] Punkt 4: Rest nach Risiko offen in Bericht und Tabelle
- [x] Punkt 5: Fokus (KiStepGuarded, KiWatchFocus, KiGiveBackFocus) unverändert und grün; keine neuen Pinsel; Deutsch
- [x] je Lücke ein Test vorher rot; gezielte Läufe mit T0777, T0801AltRest, T0806, T0808–T0812, T0780, allen RechteKern-Wächtern und NoFixedUser grün; Renderbild einer Karte
**Nicht tun:** Volltest, Push nach main, Merge, Release, `dotnet build-server shutdown`.
**Am Ende:** Branch pushen, Bericht `tasks/T-0813-zustimmung-e2e.bericht.md`.
