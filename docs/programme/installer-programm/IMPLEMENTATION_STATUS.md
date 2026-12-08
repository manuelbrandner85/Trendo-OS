# Installer bauen – Umsetzungsstand

Studio: Installer bauen (STUDIO-INSTALLER-01) · Bereich: Entwickeln · Seite: `installer-programm` · Stand: 0.9.142 (Stand e5a2e2d)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| IB-01 | Programmordner wählen; Hauptprogramm, Name, Version und Herausgeber kommen aus der EXE | Implementiert | `T0825a_Setup, T0825aInstaller_Ui` |
| IB-02 | Dateien weglassen, einzeln, als Ordner oder nach Endung | Implementiert | `T0825a_Setup, T0825aInstaller_Ui` |
| IB-03 | Symbol aus ICO oder PNG | Implementiert | `T0825aInstaller_Ui` |
| IB-04 | Kennung, die über Versionen gleich bleibt | Implementiert | `T0825a_Setup, T0825aInstaller_Ui` |
| IB-05 | Prüfung: fehlende Dateien, Debug-Bau, Schlüsseldateien, Zugangsdaten, Benutzerpfade, Version, Größe, Signatur | Implementiert | `T0825a_Setup` |
| IB-06 | Ein Befund springt zur Stelle | Implementiert | `T0825aInstaller_Ui` |
| IB-07 | Setup ohne Administrator mit Startmenü, Desktop und Entfernen | Implementiert | `T0825a_Setup, T0825aInstaller_Ui` |
| IB-08 | Starter für Programme ohne Velopack | Implementiert | `T0825a_Setup` |
| IB-09 | Portables ZIP mit Prüfsummen | Implementiert | `T0825a_Setup` |
| IB-10 | Inno-Setup-Projekt mit Lizenztext, wahlweise für alle Benutzer | Implementiert | `T0825a_Setup` |
| IB-11 | Update-Dateien und Neuerungen | Implementiert | `T0825a_Setup, T0825aInstaller_Ui` |
| IB-12 | Beispielprogramm zum Ausprobieren | Implementiert | `T0825aInstaller_Ui` |
| IB-13 | Fremde Setups: Öffnen liest keinen Ordner, Bauen erst nach dem Ja der Person | Implementiert | `T0825aInstaller_Ui` |
| IB-14 | KI schreibt Neuerungen, ändert nichts anderes | Implementiert | `T0825aInstaller_Ui` |

0 von 14 Funktionen getestet.
