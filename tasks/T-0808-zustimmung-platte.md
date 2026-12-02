# T-0808: Knöpfe mit Wirkung auf der Platte nur mit Zustimmung (Ziel 0.9.126)

**Ziel:** Jeder Knopf, der Dateien oder Ordner löscht, in den Papierkorb legt, umbenennt, verschiebt, überschreibt oder endgültig leert, darf von Claude nur mit Zustimmung des Nutzers gedrückt werden – über eine zentrale, deklarative Liste statt über das Wort auf dem Knopf (Hinweis H-b der Gegenprüfung T-0806).
**Branch:** claude/T-0808-zustimmung-platte (Basis main 4766096ab, 0.9.125)
**Freigabe:** Nutzer am 02.12.2026 („Mach“ auf den Vorschlag „Knöpfe absichern“)
**Dateien/Bereich:** neu `src/Trendo.Core/W2/ClaudePlatte.cs` (Liste `ClaudeActions.PlattenKnoepfe`, `DiskEffect`, `DiskEffectText`); geändert `src/Trendo.Core/W2/TrendoMcp.cs` (`NeedsConsent`), `src/Trendo.Core/W2/ClaudeExtras.cs` (`Risky`), `src/Trendo.App/MainWindow.ClaudeBridge.cs` (Zustimmungsfrage mit Wirkung, Testzugang mit Claude-Bereich), `src/Trendo.App/MainWindow.ClaudeOperate.cs` (Plan-Karte nennt die Plattenwirkung). Tests neu: Kern `T0808PlattenWaechter`, `T0808PlattenListe`; App `T0808ZustimmungPlatte_Ui`.
**Fertig, wenn:**
- [x] Punkt 1: Bestandsaufnahme aller Knöpfe mit Plattenwirkung (Tabelle im Bericht, Rohlog des Scans)
- [x] Punkt 2: zentrale Liste greift für alle gefundenen Knöpfe; Beschriftungsregel bleibt zusätzlich; bestehender Zustimmungsweg (Brücke, Plan-Karte) wiederverwendet
- [x] Punkt 3: Wächtertest (Quelltext-Scan) – vorher rot mit der Liste der ungekennzeichneten Knöpfe
- [x] Punkt 4: Verhaltenstests je Studio (Videoschnitt, Fotos ordnen, Dateien, Plan-Weg) vorher rot; Entscheidungsregel für jede Stelle der Liste
- [x] Punkt 5: eigene Klicks unverändert (im Test geprüft), Zustimmungsfrage in Alltagswörtern
- [x] gezielte Läufe, `T0777StilleTests`, T-0806-Tests grün
**Nicht tun:** Volltest, Claude-Echtlauf, Push nach main, Merge, Release, neue Rückfragen für eigene Klicks.
**Am Ende:** Branch pushen, Bericht `tasks/T-0808-zustimmung-platte.bericht.md`.
**Korrekturrunde:** Gegenprüfung M1–M4, S1–S4, H1, H-klein (siehe Bericht); zusätzlich `MainWindow.Dateien.cs`, `MainWindow.KreativStudios2.cs`, `KreativStudios2UiTests.cs`.
