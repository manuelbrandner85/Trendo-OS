# T-0825c: Server & Wissen

Freigabe: 79 neue Studios (09.11.2026), Etappe „Entwickeln“ (Ziel 0.9.142), Paket-Brief 0825, Paket c.

**Ziel:** vier neue Studios mit echtem Kern, Speichern und Laden, Fremdformaten, KI-Aktion und Belegen.
**Branch:** claude/T-0825c-entwickeln von f817b6a02. Nicht nach main, kein Merge, kein Release.
**Dateien/Bereich:** `src/Trendo.Core/Entwickeln/{Server,Spielserver,Chatbot,Doku}/`, `src/Trendo.Api/Spielserver/`, `MainWindow.{Server,Spielserver,Chatbot,Doku}.cs`, `PlanFlaeche.cs`, gemeinsame Listen nur am Listenende, eigene Tests, Doku und Belege.

| Id | Programm | Schlüssel |
|---|---|---|
| STUDIO-SERVER-01 | Server & Container | `server-programm` |
| STUDIO-GAMESERVER-01 | Spiele-Server & Bestenlisten | `spielserver-programm` |
| STUDIO-CHATBOT-01 | Chatbots bauen | `chatbot-programm` |
| STUDIO-DOCS-01 | Dokumentation schreiben | `doku-programm` |

**Fertig, wenn:** alle Mindestfunktionen echt und getestet, erzeugte Seiten in Edge und Chrome geprüft, Claude-Brücke mit Gegenproben, Regression grün. Ergebnis: `T-0825c-entwickeln.bericht.md`.
