# T-0809: Dateibaum mit Ziehen, Ablegen und Rückgängig (Ziel 0.9.127)

**Ziel:** Der Dateibaum im Code-Editor und in „Code mit KI“ arbeitet wie in VS Code / JetBrains: Dateien und Ordner per Maus verschieben (Strg = kopieren), Dateien aus dem Explorer ablegen, Kollision mit Auswahl, Rückgängig/Wiederholen für alle Baum-Aktionen – Claude nur mit Zustimmung.
**Branch:** claude/T-0809-dateibaum-ziehen (Basis main de844d30a, 0.9.126)
**Freigabe:** Nutzer am 02.12.2026 („Mach“ auf den Vorschlag „Dateibaum ausbauen“)
**Dateien/Bereich:** neu `src/Trendo.Core/CodeTreeZiehen.cs` (`CodeTreeOps.Transfer`, `DropProblem`, `FolderFromInput`, `CodeTreeUndo`), `src/Trendo.App/MainWindow.CodeTreeZiehen.cs` (Ziehen/Ablegen, Kollision, Rückgängig im Baum); geändert `src/Trendo.Core/CodeTreeOps.cs` (partial), `src/Trendo.Core/W2/ClaudePlatte.cs` (Liste), `src/Trendo.App/MainWindow.Kontextmenues.cs` (Menüeinträge, Tasten, Rückfragen), `MainWindow.CodeEditor.cs`/`MainWindow.KreativStudios4.cs` (Ordner aufklappen nach dem Ablegen), `tools/Trendo.Render/Program.cs` (Demo „konflikt“). Tests neu: Kern `T0809CodeTreeZiehen`, App `T0809DateibaumZiehen_Ui`; Wächter `T0808PlattenWaechter` um zwei begründete Einträge ergänzt.
**Fertig, wenn:**
- [x] Punkt 1: Ziehen auf Ordner = verschieben, Strg = kopieren; Markierung Dunkel-Gold; sich selbst/Unterordner verboten mit Hinweis; Kollision Ersetzen / Beide behalten / Abbrechen; nur im Projekt (Junction-Schutz)
- [x] Punkt 2: Ablegen aus dem Explorer = kopieren, gleiche Kollisionsregel
- [x] Punkt 3: Rückgängig/Wiederholen (Neue Datei/Ordner, Umbenennen, Verschieben, Kopieren, Löschen aus dem Papierkorb), Strg+Z/Strg+Y im Baum, Kontextmenü „Rückgängig: …“, Verlauf je Projekt (50), außerhalb geändert = Meldung
- [x] Punkt 4: Plattenwirkung in `PlattenKnoepfe`, benannter Weg „Verschieben nach …“/„Kopieren nach …“ für Claude, T0808 grün
- [x] Punkt 5: Windows/Mac/GNOME gleiche Funktion, Beschriftung und Kürzel je Stil
- [x] je Punkt Test vorher rot; gezielte Läufe, `T0777`, `T0806`, `T0808` grün
**Nicht tun:** Volltest, Push nach main, Merge, Release, Mehrfachauswahl im Baum (eigenes Paket).
**Am Ende:** Branch pushen, Bericht `tasks/T-0809-dateibaum-ziehen.bericht.md`.
