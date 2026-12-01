# T-0800: Wackler stabil machen + Claude/Wächter-Rest

**Ziel:** Die Volllast-Wackler aus dem Volltest 0.9.121 an der Ursache beheben und im Claude-Plan-Weg Einträge von Überlauf-Menüs (mit Sperr-Regel) sowie Grenzfälle des Nur-lokal-Wächters ergänzen.
**Branch:** claude/T-0800-wackler-claude (Basis main 526981c89, 0.9.121)
**Dateien/Bereich:** `src/Trendo.Core/Cli.cs`, `src/Trendo.Core/Media/MicRecorder.cs`, `src/Trendo.App/MainWindow.ClaudeOperate.cs`; Tests `GameplayTests`, `TonMedienT0732Tests`, `T0776FremdnachlaufTests` (nur `T0776_LoKopie.Run`), `T0766ErweiterungenUiTests`, `T0796NurLokalTests`, neu `T0800WacklerTests`, `T0800ClaudePlanUiTests`.
**Fertig, wenn:**
- [x] Teil A: je Wackler Ursache mit Code-Stelle, Änderung, Rot-Grün unter künstlicher Last (oder ehrlich „nicht reproduziert“)
- [x] Teil B 6: Plan-Weg sieht und führt „Mehr ▾ → Ordner mit fertiger Seite“ aus; gesperrter/unsichtbarer Öffner → nicht ausführbar; „Veröffentlichen …“ läuft nie ohne „Ausführen – ich bin einverstanden“
- [x] Teil B 7: Wächter kennt C#-Verbatim/Raw-Strings, JS-Regex-Literale, Python-Dreifach-Anführungszeichen, eigene Host-Namen; `Nur_lokal` grün
- [x] gezielte Läufe der berührten Testklassen grün (kein Volltest – macht die Hauptsitzung)
**Nicht tun:** Bereiche von T-0801 (Calc in `Utilities.cs`, `Wissen/MatheKern.cs`, SvgSauber, Rezepte, Pinsel, LibreOffice-Werkzeugordner), `requirements.yaml`, Version, Merge, Release.
**Am Ende:** Branch pushen, Bericht `tasks/T-0800-wackler-claude.bericht.md`.
