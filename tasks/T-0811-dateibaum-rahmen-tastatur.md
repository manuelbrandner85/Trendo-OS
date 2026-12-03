# T-0811: Dateibaum Stufe 3 – Auswahlrahmen und Tastatur-Auswahl (Ziel 0.9.129)

**Ziel:** Der Dateibaum im Code-Editor und in „Code mit KI“ lässt sich wie im Dateibaum von VS Code / JetBrains / Windows-Explorer mit einem aufgezogenen Rahmen und ganz mit der Tastatur auswählen; Claude bekommt einen benannten Weg für Bereichsauswahl, Bildschirmleser bekommen Name, Zustand und Anzahl.
**Branch:** claude/T-0811-dateibaum-rahmen-tastatur (Basis main 7e583a37d, 0.9.128)
**Freigabe:** Nutzer am 03.12.2026 („Mach“ auf „Auswahlrahmen + Tastatur“ nach 0.9.128)
**Dateien/Bereich:** neu `src/Trendo.Core/CodeTreeAuswahl.cs` (reine Auswahllogik), `src/Trendo.App/MainWindow.CodeTreeRahmen.cs` (Rahmen, Tasten, Fokus, Bildschirmleser, Bereich nach Namen); geändert `src/Trendo.App/MainWindow.Kontextmenues.cs` (Zustand `Focus`, Host `Collapse`/`IsCollapsed`, Menü „Bereich markieren …“, Tasten-Rückfall, Fokus-Ereignis), `src/Trendo.App/MainWindow.CodeTreeMehrfach.cs` (Fokus beim Klick, Aussehen), `MainWindow.CodeEditor.cs`/`MainWindow.KreativStudios4.cs` (Ebene für den Rahmen, Statuszeile, Zuklappen), `tools/Trendo.Render/Program.cs` (Demos „rahmen“, „fokus“), `.gitattributes`. Tests neu: Kern `T0811CodeTreeAuswahl`, App `T0811DateibaumRahmen_Ui`.
**Fertig, wenn:**
- [x] Punkt 1: Rahmen im leeren Bereich (Dunkel-Gold, halbtransparent), berührte Einträge markiert, Strg schaltet um, Mitscrollen am Rand, Ziehen auf einem Eintrag bleibt Ziehen, Klick ins Leere hebt die Auswahl auf
- [x] Punkt 2: Pfeile, Umschalt+Pfeil vom Anker, Strg+Pfeil nur Fokus, Strg+Leertaste, Pos1/Ende (+Umschalt), Bild auf/ab, rechts/links, Eingabe, Entf, F2, Esc; Fokus bleibt sichtbar; Mac ⌘
- [x] Punkt 3: „Bereich markieren …“ für Claude ohne Zustimmung (keine Plattenwirkung), Löschen weiter nur mit Zustimmung; T0808 grün
- [x] Punkt 4: Name/Art/Zustand/Position je Eintrag, Anzahl am Baum, Statuszeile „5 markiert“
- [x] Punkt 5: Stile, Dunkel-Gold, Deutsch; T-0810-Bedienung unverändert (alle T-0810-Tests grün)
- [x] je Punkt Test vorher rot; gezielte Läufe mit T0777, T0806, T0808, T0809, T0810, allen RechteKern-Wächtern und NoFixedUser grün; Render-Bilder
**Nicht tun:** Volltest, Push nach main, Merge, Release.
**Am Ende:** Branch pushen, Bericht `tasks/T-0811-dateibaum-rahmen-tastatur.bericht.md`.
