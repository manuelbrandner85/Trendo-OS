# Vorbild-Analyse Autostart aufräumen: Sysinternals Autoruns, Task-Manager, Windows-Einstellungen (Clean-Room)

- Programme: „Autostart aufräumen“
- Vorbilder: Sysinternals Autoruns (Freeware von Microsoft, geschlossen), Task-Manager „Autostart-Apps“, Windows 11 Einstellungen → Apps → Autostart – Arbeitsweise aus der öffentlichen Doku (learn.microsoft.com) und der Bedienung
- Werkzeug: Funktionsumfang aus öffentlicher Doku. Kein fremder Code, keine fremden Grafiken oder Texte. Signaturprüfung über Windows (WinVerifyTrust, Katalog). Trendo-Stand aus Code und Tests (T-0821a), Stand 06.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Run/RunOnce (Benutzer, alle Benutzer, 32-Bit), Autostart-Ordner, geplante Aufgaben, Dienste – mit Herausgeber und Signatur
- ✓ Fehlende Dateien und unbekannte Herausgeber zuerst; Filter „Ohne Microsoft“
- ✓ Eigene Einträge aus- und einschalten wie der Task-Manager (StartupApproved), ohne sie zu löschen; Sicherung und Wiederherstellen
- ✓ Fremde Einträge: ehrlicher Hinweis und der Windows-Weg statt stillem Hochstufen
- ✓ Speichern als CSV und Vergleich mit einem gespeicherten Stand, auch aus Autoruns
- ◐ Abdeckung: Autoruns kennt viele weitere Orte (Explorer-Erweiterungen, Treiber, Winlogon, WMI) – Trendo zeigt die vier Orte, die Alltagsprogramme nutzen
- ✗ Startauswirkung messen
- ✗ Online-Virenprüfung (bewusst nicht: keine Daten ins Internet ohne eigenes Ja)

## Bedienkonzept
Links die Liste nach Startort gruppiert, farbiger Punkt für die Bewertung, rechts das Detail mit Befehl, Datei, Signatur und KI-Erklärung. Je Zeile genau ein Knopf: „Ausschalten“ (eigene Einträge) oder „Windows-Weg“ (fremde). Unten Plan, Vorschau mit „Ja, ändern“ und die Sicherungen. Die goldene Hauptaktion ist die Liste als CSV.

## Nächste Schritte
1. Weitere Startorte nur lesend zeigen (Explorer-Erweiterungen, Winlogon)
2. Startauswirkung aus dem Ereignisprotokoll „Diagnostics-Performance“ lesen
