# Vorbild-Analyse Server & Container: Portainer, Dockge, Docker Desktop (Clean-Room)

Stand 08.12.2026. Nur öffentliche Beschreibungen gelesen, kein Programm geöffnet, kein fremder Code, keine fremden Grafiken.

- Programme: „Server & Container“

| Vorbild | Was es ausmacht | Für Trendo |
|---|---|---|
| Portainer | ganzer Lebenszyklus der Container, Protokolle, Messwerte, Konsole, Vorlagen | Bausteine, Stand, Protokoll, Auslastung; keine Konsole |
| Dockge | Compose-Datei bleibt als normale Datei auf der Platte, Editor neben dem Startknopf | Projektordner mit echter `compose.yaml`, keine Bindung an Trendo |
| Docker Desktop | lokaler Motor mit Liste der Projekte | wird nur aufgerufen, nie eingerichtet |
| Komodo | mehrere Rechner, Git-Anbindung | bewusst offen |

Eigene Entscheidungen: Ports gelten ohne Änderung nur auf diesem PC. Passwörter stehen nie in der Datei. Unbekannte Compose-Angaben bleiben erhalten.

Quellen (08.12.2026): Compose-Schema `github.com/compose-spec/compose-spec`; Vergleiche auf dev.to (selfhostingsh), botmonster.com und lumadock.com; Abbild-Versionen von hub.docker.com (postgres 18, mariadb 11.8, node 24, python 3.14, nginx-unprivileged 1.31, valkey 9).
