# T-0792: Restpunkte N9–N12 aus T-0790 (Bild-KI)

**Ziel:** Warnung „keine Grafikkarte“ und Abbrechen auch in „Ausprobieren“ und im Claude-Ausweichweg. Gesangsausschnitt im Musikvideo nur vollständig. Cover-Warnung direkt beim Knopf in Warnfarbe. Warnung auch beim zweiten Cover-Versuch.
**Branch:** claude/T-0792-bildki-rest (Basis main 6437487af, 0.9.116)
**Freigabe:** Nutzer am 29.11.2026 („Ja, weiter“, erster Block N9–N12)
**Dateien/Bereich:** `src/Trendo.App/MainWindow.KiLibrary.cs`, `.ClaudeFallback.cs`, `.ClaudeChat.cs`, `.MusikVideoKi.cs`, `.MusikCover.cs`, `.BildKiLauf.cs`, `.KreativStudios3.cs` (WarnBrush nur sichtbar gemacht), `src/Trendo.Core/W2/MusicVideoRender.cs`, Tests.
**Fertig, wenn:**
- [x] N9: „Ausprobieren“ und Claude-„bild“ warnen und lassen sich abbrechen (nur eigener Prozessbaum)
- [x] N10: `gesang###.wav` nur nach Exit 0 (über `.tmp`), halbe Dateien nie wiederverwendet, eigene verwaiste `.tmp` entfernt
- [x] N11: „Cover abbrechen“ im selben Kasten wie die Warnung, Farbe = WarnBrush
- [x] N12: Warnung auch beim Versuch nach der Musik-KI-Pause
- [x] Rot-Grün-Tests je Punkt
**Nicht tun:** `requirements.yaml`, Version, `neuerungen/` (nur Vorschlag), TrendoOS/TrendoWerkzeuge, Claude-/FLUX-Echtlauf, Push nach main.
**Am Ende:** Branch pushen, Bericht `tasks/T-0792-bildki-rest.bericht.md`.
