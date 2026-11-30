# T-0798: Lernen-Restpunkte (Mathe-Helfer, Zeitgrenze, Nachhilfe-Filter, Zahlwort-Minus, SVG im Kurs-Export)

**Ziel:** Die vier offenen Punkte aus Etappe 0.9.113 „Wissen & Lernen“ (T-0779, T-0781, T-0782) schließen.
**Branch:** claude/T-0798-lernen-rest (Basis main e94b3c873, 0.9.119), Ziel 0.9.120
**Freigabe:** Nutzer am 30.11.2026 („Ja, weiter“ zum nächsten Restlisten-Block)
**Dateien/Bereich:** `src/Trendo.Core/Wissen/{MatheGleichung,MatheKern,Algebra,Kurse}.cs`, neu `SvgSauber.cs`, `src/Trendo.Core/Utilities.cs` (`Calc.Plot`), `src/Trendo.Core/Lernen/NachhilfePruefung.cs`; Test `tests/Trendo.Core.Tests/T0798LernenRestTests.cs`.
**Fertig, wenn:**
- [x] (x − 1)^(−0,99): Integral, Definitionsbereich, Graph ohne Linie über die Polstelle, keine komplexen Werte
- [x] Zeitgrenze: Ursache gemessen und im Algorithmus behoben, Grenze nicht aufgeweicht
- [x] Nachhilfe-Filter gemessen (vorher/nachher), gleiches Verhalten
- [x] Zahlwort-Minus inkl. „minus null“, „minus einhalb“, Brüche
- [x] SVG im Kurs-Export bereinigt (Erlaubnisliste), böse Fälle + harmloses SVG
- [x] Rot-Grün je Punkt, Messwerte im Bericht
**Nicht tun:** `requirements.yaml`; Version; TrendoOS/TrendoWerkzeuge; Claude-Echtlauf; Push nach main; Server außerhalb 127.0.0.1.
**Am Ende:** Branch pushen, Bericht `tasks/T-0798-lernen-rest.bericht.md`, Vorschlag für `installer/neuerungen/0.9.120.md` nur im Bericht.
