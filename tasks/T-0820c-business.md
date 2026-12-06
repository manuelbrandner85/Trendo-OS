# T-0820c Kunden & Reichweite – Auftrag

Freigabe: Paket-Brief 0820, Paket c (06.12.2026). Zweig `claude/T-0820c-business` von `fbd489d37`. Nicht nach main, kein Merge, kein Release.

**Ziel:** Drei neue Studios mit echtem Kern, Speichern und Laden, Fremdformat, KI-Aktion ins Dokument und Belegen:

| Id | Programm | Kern |
|---|---|---|
| STUDIO-SOCIAL-01 | Social Media planen | `src/Trendo.Core/Business/Social/SocialPlan.cs` |
| STUDIO-PRODUCTPHOTO-01 | Produktfotos für Shops | `src/Trendo.Core/Business/Produktfoto/` |
| STUDIO-BOOKING-01 | Terminbuchung | `src/Trendo.Core/Business/Termine/` |

## Abnahme je Studio
- echter Kern mit Speichern und Laden
- Fremdformat in Zielprogramm oder Parser geprüft (ICS/CSV, PNG/JPG, HTML/ICS/EML)
- KI-Aktion schreibt ins Dokument, mit Echtlauf (Rohprotokoll unter `reports/T-0820c/echtlauf/`)
- keine Attrappen (DeadButton grün)
- Renderbilder unter `reports/T-0820c/bilder/`, jedes angesehen
- gezielte Tests grün, Rot-Protokoll je Studio

## Doku
- `docs/w6-katalog/<ID>.md` (8–15 Funktionen), Vorbild-Analyse `docs/claude/vorbilder/`, Anforderungen `docs/nachbau/<name>/anforderungen.md` (Clean-Room)
- Katalog `docs/programme/katalog.json` nur die drei eigenen Einträge, dazu `docs/programme/<id>/` (11 Dateien)

## Grenzen
- Trendo veröffentlicht, verschickt, lädt nichts hoch und meldet sich bei keinem Netzwerk an.
- Claude nur über das Abo, nie API. Modelle nur aus offiziellen Quellen nach `%LOCALAPPDATA%\TrendoWerkzeuge`, nie im Release.
- Gemeinsame Listen nur am Ende ergänzen.

Bericht: `tasks/T-0820c-business.bericht.md`.
