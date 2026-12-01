# T-0802: Restwackler + Claude-Plan-Rest + Cli-Exit

**Ziel:** Restliche Volllast-Wackler aus 0.9.122 an der Ursache beheben, Claude-Plan-Rest (Elternfläche gesperrt, mehr als 100 Knöpfe) schließen, `Cli.Run` meldet unvollständige Ausgabe nicht mehr als Erfolg.
**Branch:** claude/T-0802-rest-wackler-claude (Basis main f3f1937fa, 0.9.122)
**Dateien/Bereich:**
- Kern: `Cli.cs`, `Lernen/LernSandbox.cs` (TailReader), `ExtensionSandbox.cs` (Übersetzen), `W2/ClaudeExtras.cs` (Prompt)
- App: `MainWindow.ClaudeOperate.cs`, `MainWindow.ClaudeBridge.cs`, `MainWindow.OsPrograms.cs`, `MainWindow.Connections.cs`, `MainWindow.CodeEditor.cs` (Anzeige)
- Tests: `T0802Wackler`, `Lastvergleich`, `T0802ClaudePlanUi`, Ergänzungen in `ExtensionSandboxFix2Tests`, `DxfWohnungFraesenFixTests`, `OsStylesUiTests`, `T0800WacklerTests` (Hunger intern sichtbar)

**Fertig, wenn:**
- [x] A: je Wackler Ursache mit Code-Stelle, Behebung ohne schwächere Aussage, Lastbeleg oder „nicht reproduzierbar“
- [x] B1: Elternfläche gesperrt/ausgeblendet → „nicht bedienbar“ in Plan, Seitenlesen und Brücke (Test, Rot-Grün)
- [x] B2: 150 Knöpfe – jeder erreichbar ohne Prompt-Explosion (Test, Rot-Grün)
- [x] C: unvollständige Ausgabe ist kein Erfolg (eigener Status, Test mit eigenem Hilfsprozess, Rot-Grün)
- [x] gezielte Läufe der berührten Klassen + T0777 grün, kein Volltest

**Nicht tun:** Bereiche von T-0803 (`Wissen/Algebra.cs`, `MatheKern.cs`, `MatheGleichung.cs`, `Utilities.cs` Calc), `requirements.yaml`, Version, Merge, Release.
**Am Ende:** Branch pushen, Bericht `tasks/T-0802-rest-wackler-claude.bericht.md`.
