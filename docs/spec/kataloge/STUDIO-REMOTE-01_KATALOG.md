# STUDIO-REMOTE-01 – Fernzugriff: Funktionskatalog

Funktionen nach den Vorbildern (Royal TS, Remote Desktop Manager, mRemoteNG, Microsoft RDP-Dateien – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/fernzugriff-royal-ts.md`), Stand 06.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0821b_Geraete = Kern, T0821bGeraete_Ui = Oberfläche mit Test-Ersatz für Windows).

| Nr | Funktion | Vorbild | Prüfung | Stand | Test |
|---|---|---|---|---|---|
| FZ-01 | Verbindungen mit Gruppe, Adresse, Port, Benutzer anlegen, speichern, laden | Royal TS | Felder prüfen | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| FZ-02 | .rdp schreiben (UTF-16, ohne Passwort, Laufwerke aus), auch IPv6 | Microsoft RDP-Dateien | Hin und zurück gleich | umgesetzt | T0821b_Geraete |
| FZ-03 | Fremde .rdp prüfen: Passwort, Startbefehl, RemoteApp verworfen | Microsoft RDP-Dateien | Hinweise genannt | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| FZ-04 | SSH-config lesen und schreiben; ProxyCommand, Include, Match verworfen | Royal TS | Hin und zurück | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| FZ-05 | Schlüssel nur als geprüfter Pfad (kein .pub, kein PuTTY, kein Netzpfad) | – | Grund als Satz | umgesetzt | T0821b_Geraete |
| FZ-06 | Verbinden nach Vorschau und Ja mit mstsc bzw. ssh, Argumente mit „--“ | Royal TS | Vorschau startet nichts | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| FZ-07 | Erreichbar? (TCP-Probe) | Royal TS | Ergebnis am Profil | umgesetzt | T0821bGeraete_Ui |
| FZ-08 | Dieser PC nur anzeigen, nichts einschalten | – | Text nennt Grenzen | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| FZ-09 | Export JSON (ohne Passwort), CSV, .rdp, SSH-config | Remote Desktop Manager | Dateien wieder lesbar | umgesetzt | T0821b_Geraete, T0821bGeraete_Ui |
| FZ-10 | KI legt Verbindung an (Vorschau, Ja, Rückgängig); Host mit „-“ abgelehnt | – | KiCheck | umgesetzt | T0821bGeraete_Ui |
| FZ-11 | Kinderprofile verbinden nicht | – | rbac.denied | umgesetzt | T0821bGeraete_Ui |
| FZ-12 | Passwort-Tresor, eingebettete Sitzungen | Remote Desktop Manager | – | fehlt (bewusst) | – |
