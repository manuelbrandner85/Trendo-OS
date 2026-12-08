# Vorbild-Analyse Installer bauen: Inno Setup, Advanced Installer, Velopack (Clean-Room)

- Programme: „Installer bauen“
- Vorbilder: Inno Setup, Advanced Installer, Velopack. Nur Funktionsumfang und Verhalten – kein Code, keine Texte übernommen.
- Quellen (08.12.2026): Hilfe und Ausgaben von vpk 1.2.161, auf diesem PC ausprobiert, ohne etwas zu installieren. Was hier zu Inno Setup und Advanced Installer steht, ist allgemeines Fachwissen.
- Werkzeuge: vpk (Velopack, MIT) ruft Trendo auf, wenn es auf dem PC ist; es liegt Trendo nicht bei. Der kleine Starter entsteht mit dem C#-Compiler von Windows. Prüfung und Verpackung: eigener Kern in C# (`src/Trendo.Core/Entwickeln/Setup/`).

## Was die Vorbilder ausmacht
| Vorbild | Stärke | Beobachtbar über |
|---|---|---|
| Velopack | Setup mit einem Klick, ohne Administrator, mit Updates | Werkzeug vpk |
| Inno Setup | Assistent mit Lizenztext, Aufgaben, Startmenü, frei anpassbares Skript | Fachwissen |
| Advanced Installer | Angaben im Formular, Prüfung vor dem Bau | Fachwissen |

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Programmordner wählen, Name, Version und Herausgeber aus der EXE lesen
- ✓ Dateien weglassen, einzeln oder nach Endung
- ✓ Symbol aus ICO oder PNG, Lizenztext, Startmenü, Desktop, Entfernen über Windows
- ✓ Installation ohne Administrator für die angemeldete Person
- ✓ Prüfung: fehlende Dateien, Zugangsdaten, Benutzerpfade, Version, Größe, Signatur
- ✓ Echtes Setup, danach jede Datei mit dem Original verglichen
- ✓ Portables ZIP mit Prüfsummen, Inno-Setup-Projekt, Update-Dateien
- ◐ Updates: von allein nur bei Programmen, die Velopack enthalten
- ◐ Lizenztext: Assistent nur mit Inno Setup, im schnellen Setup als Datei
- ✗ Signieren mit eigenem Zertifikat
- ✗ MSI-Pakete
- ✗ Voraussetzungen wie .NET mitinstallieren

## Bedienkonzept
Fünf Ansichten: Programm, Dateien, Installation, Prüfung, Setup. Ein Befund springt zur Datei oder zum Feld.

## Nächste Schritte
1. Signieren mit einem Zertifikat aus dem Windows-Speicher
2. Voraussetzungen erkennen und im Inno-Projekt eintragen
3. Deltapakete für kleinere Updates
