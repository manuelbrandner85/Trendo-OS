# Fernzugriff – Funktionsmatrix

Studio: Fernzugriff (STUDIO-REMOTE-01) · Bereich: System & Sicherheit · Seite: `fernzugriff-programm` · Stand: 0.9.139 (Stand 957c0ea)

Quelle: `docs/spec/kataloge/STUDIO-REMOTE-01_KATALOG.md`

| Nr | Funktion | Einordnung | Stand laut Katalog |
|---|---|---|---|
| FZ-01 | Verbindungen mit Gruppe, Adresse, Port, Benutzer anlegen, speichern, laden | Vorhanden | umgesetzt |
| FZ-02 | .rdp schreiben (UTF-16, ohne Passwort, Laufwerke aus), auch IPv6 | Vorhanden | umgesetzt |
| FZ-03 | Fremde .rdp prüfen: Passwort, Startbefehl, RemoteApp verworfen | Vorhanden | umgesetzt |
| FZ-04 | SSH-config lesen und schreiben; ProxyCommand, Include, Match verworfen | Vorhanden | umgesetzt |
| FZ-05 | Schlüssel nur als geprüfter Pfad (kein .pub, kein PuTTY, kein Netzpfad) | Vorhanden | umgesetzt |
| FZ-06 | Verbinden nach Vorschau und Ja mit mstsc bzw. ssh, Argumente mit „--“ | Vorhanden | umgesetzt |
| FZ-07 | Erreichbar? (TCP-Probe) | Vorhanden | umgesetzt |
| FZ-08 | Dieser PC nur anzeigen, nichts einschalten | Vorhanden | umgesetzt |
| FZ-09 | Export JSON (ohne Passwort), CSV, .rdp, SSH-config | Vorhanden | umgesetzt |
| FZ-10 | KI legt Verbindung an (Vorschau, Ja, Rückgängig); Host mit „-“ abgelehnt | Vorhanden | umgesetzt |
| FZ-11 | Kinderprofile verbinden nicht | Vorhanden | umgesetzt |
| FZ-12 | Passwort-Tresor, eingebettete Sitzungen | Noch zu entwickeln | fehlt (bewusst) |

## Werkzeuge der Oberfläche
- Verbinden … (Verbindung)
- Erreichbar? (Verbindung)
- Importieren … (Verbindung)
- Duplizieren (Verbindung)
- Löschen (Verbindung)
- Neuer Remotedesktop (Neu)
- Neue SSH-Verbindung (Neu)
- Verbindungen (Ansicht)
- Dieser PC (Ansicht)
- Gewählte Verbindung (.rdp) (Exportieren)
- Alle Verbindungen (JSON, ohne Passwörter) (Exportieren)
- SSH-Konfiguration (für .ssh/config) (Exportieren)
- Verbindungsliste (CSV) (Exportieren)
