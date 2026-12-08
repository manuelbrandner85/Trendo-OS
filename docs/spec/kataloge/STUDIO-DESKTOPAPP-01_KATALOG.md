# STUDIO-DESKTOPAPP-01 – Desktop-Programme: Funktionskatalog

Funktionen nach den Vorbildern (Visual Studio, Qt Designer, Lazarus – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/desktopapp-visualstudio-qt.md`), Stand 08.12.2026.
Abgrenzung: Quelltext bearbeitet „Programmieren“, kleine Apps in Trendo entstehen in „Apps zusammenklicken“, Teile für Trendo in „Trendo erweitern“, Vorbilder untersucht „Programme nachbauen“.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0825a_Desktop = Kern, T0825aDesktop_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| PA-01 | Elemente ins Fenster ziehen, schieben mit Hilfslinien, Größe an der Ecke, alles auch per Tastatur | Visual Studio | umgesetzt | jede Aktion ist ein Rückgängig-Schritt | T0825aDesktop_Ui |
| PA-02 | Mehrere Elemente ausrichten, angleichen, verteilen | Visual Studio | umgesetzt | Lage nach dem Befehl verglichen | T0825a_Desktop, T0825aDesktop_Ui |
| PA-03 | Neun Arten von Elementen mit Eigenschaften | Qt Designer | umgesetzt | jede Art über das Menü angelegt | T0825aDesktop_Ui |
| PA-04 | Ränder verankern, kleinste Fenstergröße | Visual Studio | umgesetzt | Überlappung im kleinsten Fenster wird gefunden; Vorschau wächst mit | T0825a_Desktop, T0825aDesktop_Ui |
| PA-05 | Menüs, Tastenkürzel, Tab-Reihenfolge | Qt Designer | umgesetzt | Rechner mit Tasten bedient; doppelte Tasten werden gefunden | T0825a_Desktop, T0825aDesktop_Ui |
| PA-06 | Mehrere Fenster | Lazarus | umgesetzt | zweites Fenster im gebauten Programm geöffnet und geschlossen | T0825aDesktop_Ui |
| PA-07 | Verhalten als Wenn und Dann mit Bedingung | Qt Designer | umgesetzt | Regel per Klick angelegt, wirkt in der Vorschau | T0825a_Desktop, T0825aDesktop_Ui |
| PA-08 | Eigener C#-Code | Visual Studio | umgesetzt | wird gebaut, läuft nie in der Vorschau | T0825a_Desktop, T0825aDesktop_Ui |
| PA-09 | Werte merken und wieder laden | – | umgesetzt | Liste nach Neustart gleich; kaputte Datei wird zur Seite gelegt | T0825aDesktop_Ui |
| PA-10 | Vier fertige Vorlagen: Notizen, Liste mit Suche, Rechner, Bildbetrachter | – | umgesetzt | jede gebaut und bedient, jede als EXE sichtbar gestartet | T0825a_Desktop, T0825aDesktop_Ui |
| PA-11 | Vorschau im Studio in verschiedenen Größen | Qt Designer | umgesetzt | Rechner, Suche und Fenstergröße bedient | T0825aDesktop_Ui |
| PA-12 | Bauen und starten, Fehler springt zur Zeile | Visual Studio | umgesetzt | falsche Zeile ist markiert, Absturz wird gemeldet | T0825aDesktop_Ui |
| PA-13 | Prüfung von Kontrast, Beschriftung, Größe und Tastatur | – | umgesetzt | Befund springt zum Element | T0825a_Desktop, T0825aDesktop_Ui |
| PA-14 | Export als EXE, C#-Projekt und Anleitung | Visual Studio | umgesetzt | alle Exporte nacheinander, jede Datei bleibt, kein Benutzerpfad | T0825a_Desktop, T0825aDesktop_Ui |
| PA-15 | Fremde Programme und eigener Code starten nie von selbst | – | umgesetzt | Claude kann weder vertrauen noch eigenen Code starten | T0825aDesktop_Ui |
| PA-16 | KI legt Elemente an, ändert nichts anderes | – | umgesetzt | Vorschau ändert nichts, Ja ist ein Schritt; Echtlauf mit lokaler KI | T0825aDesktop_Ui |
