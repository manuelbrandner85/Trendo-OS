# T-0816: Design-Etappe A – Leiste, Schrift auf Gold, ruhige Farben, keine abgeschnittenen Texte, ruhigere Startseite (D1, D2, D4, D9, D13)

**Ziel:** Die Leiste unten ist wieder eine saubere Leiste: offene Fenster und angeheftete Studios stehen in ihr selbst, nichts ragt heraus, bei Platzmangel gibt es „Weitere (n)“. Schrift auf Gold ist überall lesbar (≥ 4,5 : 1), die Shell ist ruhig in Dunkel-Gold ohne Blau-Reste und Leuchten, Texte in Leiste, Seitenleiste und Startseite sind nicht abgeschnitten, die Startseite ist leiser.
**Branch:** claude/T-0816-design-a (Basis main 70d74e5d2)
**Dateien/Bereich:** `src/Trendo.App/MainWindow.Windows.cs` (RenderTaskbar), `MainWindow.DockLook.cs` (Einträge, Überlauf, Hover), `MainWindow.axaml.cs` (Leistenaufbau, Layout), `MainWindow.OsStyles.cs` (Windows-/Mac-Leiste), `MainWindow.ShellAudit.cs` (neu, Prüfung), `CalmLook.cs`, `MainWindow.Look.cs`, `MainWindow.Shell.cs`, `MainWindow.DesktopIcons.cs`, D2-Stellen in rund 70 Dateien, `src/Trendo.Core/Shell/Windows.cs`, `src/Trendo.Core/Sys/Sys12.cs`, `src/Trendo.Core/UserSettings.cs`, `Assets/wallpapers/graphit.jpg` (neu), `tools/Trendo.Render/Program.cs`, Tests `T0816LeisteKernTests.cs`, `T0816LeisteUiTests.cs`, `T0816DesignUiTests.cs`, `reports/T-0816/`.
**Fertig, wenn:**
- [x] D1: keine Chip-Reihe mehr; Fenster und Anheftungen zusammengeführt in der Leiste, Goldstrich für aktiv, Überlauf „Weitere (n)“ mit Liste, Hover ohne Vergrößern, Fenster enden über der Leiste; Windows-Stil: Spaltenraster, Überlaufmenü, deckende Leiste; Mac-Stil: keine Lücken, Dock verkleinert sich
- [x] D2: zentrale Hilfe `A11y.TextOn` / `MainWindow.OnAccent`, helle Schrift auf Gold umgestellt, Sicherheitsnetz in `CalmLook`
- [x] D4: Blau-Reste weg, einfarbige Symbole in Leiste und Seitenleiste, kein Leuchtring, ruhiger Standard-Hintergrund „Graphit“, alte Hintergründe wählbar
- [x] D9: Prüftest für alle vier Stile × 1366 × 768 / 1920 × 1080 × Größe 100 / 130 %, mit echter Schrift über das Render-Werkzeug
- [x] D13: Hinweistext und leere Projektkarte dezent, Profilkarte unten links entfernt (Profil über das Symbol oben)
- [x] je Fehler ein Test, der auf dem alten Code rot war; gezielte Läufe grün (kein Volltest)
- [x] Vorher/Nachher-Bilder unter `reports/T-0816/`
**Nicht tun:** keine Funktion entfernen (Anheften, Lösen, Fensterwechsel, Kontextmenüs, Not-Stopp bleiben); Testdateien des Tempo-Pakets nicht anfassen; nichts nach main; kein Volltest.
**Am Ende:** Branch pushen, Bericht `tasks/T-0816-design-a.bericht.md`.
