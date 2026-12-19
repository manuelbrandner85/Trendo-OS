# KI-Modelle vergleichen – Testplan

Studio: KI-Modelle vergleichen (STUDIO-MODELS-01) · Bereich: KI & Automatik · Seite: `modelle-vergleichen-programm` · Stand: 0.9.154 (Stand 8272234)

8 Tests sprechen dieses Programm an.

- KI-Modelle vergleichen: Quellen finden, fehlende Quelle ohne Absturz, Antworten gemischt und verdeckt, Sterne, Aufdecken, Ergebnistabelle, Exporte
- T-0739 ECHT: zehn Fragen aus Datei gegen zwei Ollama-Modelle in einem Durchgang, Tabelle, CSV/MD; Abbrechen und Fortsetzen echt (nur mit TRENDO_ECHT_MODELLE)
- T-0739 Fragenreihe: CSV importieren, alle Fragen an zwei Modelle, Fehler mitten im Lauf steht je Frage, Tabelle, CSV/MD-Export, ein Rückgängig-Schritt
- T-0739 Fragenreihe: „Abbrechen“ mitten in einer Antwort behält das Erhaltene, „Fortsetzen“ fragt nur das Fehlende; ohne erreichbares Modell BLOCKIERT
- T-0739 Gegenprüfung: Rückgängig während eines laufenden Durchgangs ist gesperrt, mit Hinweis; danach bleibt der Stand sauber
- T-0739 Gegenprüfung: nach Absturz (Teilergebnisse ohne Abbruch-Merker) bietet „Fortsetzen“ nur die fehlenden Paare an; „Neu starten“ fragt vorher
- T-0829b Training: in jedem Stil und Design bedienbar – jedes Element hat einen Namen, Text mindestens 4,5 : 1 (Bilder zum Ansehen)
- T-0829b2 Training: mit 50.000 Beispielen bleibt die Oberfläche bei Änderung und Start bedienbar; das Ergebnis stimmt
