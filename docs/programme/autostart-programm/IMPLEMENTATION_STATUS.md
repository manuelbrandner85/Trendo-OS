# Autostart aufräumen – Umsetzungsstand

Studio: Autostart aufräumen (STUDIO-AUTOSTART-01) · Bereich: System & Sicherheit · Seite: `autostart-programm` · Stand: 0.9.142 (Stand 51ca3f0)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| AS-01 | Einlesen: Run und RunOnce (Benutzer, alle Benutzer, 32-Bit), Autostart-Ordner (eigener und alle), geplante Aufgaben, automatisch startende Dienste – nur lesen | Implementiert | `T0821a_Aufraeumen (Echtlauf nur lesen)` |
| AS-02 | Herausgeber und Signatur je Datei (eingebettet oder Katalog), Datei fehlt; Bewertung bekannt / unbekannt / fehlt, fehlende zuerst | Implementiert | `T0821a_Aufraeumen` |
| AS-03 | Filter: Alle, Zu prüfen, Änderbar, Ohne Microsoft | Implementiert | `T0821aAufraeumen_Ui` |
| AS-04 | Ausschalten und Einschalten nur für eigene Einträge (Run des Benutzers, eigener Autostart-Ordner) – wie der Task-Manager über „StartupApproved“, ohne Einträge zu löschen | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| AS-05 | Plan → Vorschau → Ja; vor jeder Änderung eine Sicherung (im Dokument und als Datei), „Wiederherstellen“ stellt den alten Wert | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| AS-06 | Nach der Änderung nachlesen – übernimmt Windows sie nicht, gibt es einen klaren Fehler, die Sicherung bleibt | Implementiert | `T0821a_Aufraeumen` |
| AS-07 | Fremde Einträge (alle Benutzer, Aufgaben, Dienste): ehrlicher Hinweis und der Windows-Weg (Einstellungen, Aufgabenplanung, Dienste) – kein stilles Hochstufen | Implementiert | `T0821aAufraeumen_Ui` |
| AS-08 | Liste als CSV (in LibreOffice Calc geöffnet, Formelzeichen entschärft) | Implementiert | `T0821a_Aufraeumen, T0821a_Fremd` |
| AS-09 | Vergleich mit gespeichertem Stand – eigene CSV oder CSV von Autoruns (Entry, Launch String, Image Path): neu, weg, geändert | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| AS-10 | KI erklärt einen Eintrag als Notiz (Vorschau, „Ja, behalten“, Rückgängig); Befehle und Links abgelehnt, geschaltet wird nichts | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| AS-11 | Kinderprofil und Nicht-Verwalter: nur ansehen, Protokoll rbac.denied | Implementiert | `T0821a_Aufraeumen, T0821aAufraeumen_Ui` |
| AS-12 | Speichern und Laden der Liste mit Notizen und Sicherungen | Implementiert | `T0821a_Aufraeumen` |
| AS-13 | Startauswirkung messen (Zeit beim Anmelden) | Geplant | `–` |
| AS-14 | Prüfsumme an einen Online-Virenscanner schicken | Geplant | `–` |

0 von 14 Funktionen getestet.
