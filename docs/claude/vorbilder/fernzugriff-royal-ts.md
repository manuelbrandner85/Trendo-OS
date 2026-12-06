# Vorbild-Analyse Fernzugriff: Royal TS, Remote Desktop Manager, mRemoteNG, RDP-Dateien von Microsoft (Clean-Room)

- Programme: „Fernzugriff“
- Vorbilder (Stand 06.12.2026, öffentliche Seiten gelesen):

| Kandidat | Was ihn ausmacht | Beobachtbar über | Quelle |
|---|---|---|---|
| Royal TS (Windows) | Verbindungen in Ordnern, RDP und SSH, Anmeldedaten getrennt, Lite kostenlos | Funktionsseite | royalapps.com, 06.12.2026 |
| Devolutions Remote Desktop Manager | viele Protokolle, Passwort-Tresor, Protokolle der Sitzungen | Produktseite | devolutions.net, 06.12.2026 |
| mRemoteNG | Tabs, RDP/SSH/VNC, GPL v2 | Produktseite | mremoteng.org, 06.12.2026 |
| Microsoft „RDP-Dateieigenschaften“ | Bedeutung der Einträge in .rdp-Dateien (Anzeige, Umleitungen, Startprogramm) | Referenz | learn.microsoft.com, 06.12.2026 |

- Gewählt: Royal TS als Bedienvorbild (Liste mit Gruppen, Eigenschaften rechts); das .rdp-Format nach der Microsoft-Referenz. mRemoteNG ist GPL – nur als Vergleich, kein Code.
- Bewusst anders: Trendo speichert keine Passwörter und startet die Windows-eigenen Programme (mstsc, ssh) statt eines eigenen Protokolls.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Verbindungen mit Gruppe, Adresse, Port, Benutzer, Notiz
- ✓ Remotedesktop als .rdp (Anzeige, Mehrbildschirm, Zwischenablage, Ton, Gateway; Laufwerke standardmäßig aus)
- ✓ SSH mit Sprung-Host und Schlüssel nur als geprüfter Pfad
- ✓ Verbinden nach Vorschau und Ja mit mstsc bzw. ssh
- ✓ Erreichbarkeit prüfen (kurze TCP-Probe)
- ✓ Import .rdp, SSH-config, JSON; Passwörter, Startbefehle, RemoteApp, ProxyCommand werden verworfen und gemeldet
- ✓ Export .rdp, SSH-config, JSON, CSV
- ✓ „Dieser PC“: Erreichbarkeit nur anzeigen
- ✗ Passwort-Tresor, Tabs mit eingebetteter Sitzung, VNC – bewusst nicht
- ✗ Remotedesktop einschalten, Portfreigabe, Firewall – macht Trendo nie

## Bedienkonzept
Verbindungsliste links (mit Gruppe), Eigenschaften rechts. Eine goldene Hauptaktion „Verbinden …“ mit Plan-Karte.

## Nächste Schritte
1. Ordnerbaum statt flacher Gruppen
2. Wake-on-LAN nur nach Ja (eigener Paket-Vorschlag)
