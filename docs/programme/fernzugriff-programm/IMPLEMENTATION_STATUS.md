# Fernzugriff – Umsetzungsstand

Studio: Fernzugriff (STUDIO-REMOTE-01) · Bereich: System & Sicherheit · Seite: `fernzugriff-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| FZ-01 | Verbindungen mit Gruppe, Adresse, Port, Benutzer anlegen, speichern, laden | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| FZ-02 | .rdp schreiben (UTF-16, ohne Passwort, Laufwerke aus), auch IPv6 | Implementiert | `T0821b_Geraete` |
| FZ-03 | Fremde .rdp prüfen: Passwort, Startbefehl, RemoteApp verworfen | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| FZ-04 | SSH-config lesen und schreiben; ProxyCommand, Include, Match verworfen | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| FZ-05 | Schlüssel nur als geprüfter Pfad (kein .pub, kein PuTTY, kein Netzpfad) | Implementiert | `T0821b_Geraete` |
| FZ-06 | Verbinden nach Vorschau und Ja mit mstsc bzw. ssh, Argumente mit „--“ | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| FZ-07 | Erreichbar? (TCP-Probe) | Implementiert | `T0821bGeraete_Ui` |
| FZ-08 | Dieser PC nur anzeigen, nichts einschalten | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| FZ-09 | Export JSON (ohne Passwort), CSV, .rdp, SSH-config | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| FZ-10 | KI legt Verbindung an (Vorschau, Ja, Rückgängig); Host mit „-“ abgelehnt | Implementiert | `T0821bGeraete_Ui` |
| FZ-11 | Kinderprofile verbinden nicht | Implementiert | `T0821bGeraete_Ui` |
| FZ-12 | Passwort-Tresor, eingebettete Sitzungen | Geplant | `–` |

0 von 12 Funktionen getestet.
