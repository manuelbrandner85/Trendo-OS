# STUDIO-CLI-01 – Kommandozeilen-Programme: Funktionskatalog

Funktionen nach den Vorbildern (Click, Typer, clap – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/konsole-click-typer-clap.md`), Stand 08.12.2026.
Abgrenzung: Programme mit Fenster entstehen in „Desktop-Programme“.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0825a_Konsole = Kern, T0825aKonsole_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| KB-01 | Befehle und Unterbefehle als Baum | clap, Click | umgesetzt | doppelte und vergebene Namen werden gemeldet, Klick springt zur Stelle | T0825a_Konsole, T0825aKonsole_Ui |
| KB-02 | Angaben, Optionen, Schalter und Zähler mit Typ, Vorgabe, Grenzen, Auswahl und Umgebungsvariable | clap | umgesetzt | falsche Vorgaben und Werte werden abgelehnt | T0825a_Konsole |
| KB-03 | Bausteine: rechnen, ausgeben, Textdatei lesen und schreiben, filtern, sortieren, abbrechen, je mit Bedingung | – | umgesetzt | Vorlagen laufen in drei Sprachen | T0825a_Konsole |
| KB-04 | Formeln mit Funktionen, ohne Programmcode | – | umgesetzt | richtig gerechnet, kaputte Formeln mit einem Satz abgewiesen | T0825a_Konsole |
| KB-05 | Hilfe, Version, Exitcodes und Vorschläge bei Tippfehlern | clap, clig.dev | umgesetzt | in allen Sprachen wortgleich | T0825a_Konsole |
| KB-06 | Geheimes nur über Umgebungsvariablen | clig.dev | umgesetzt | Geheimes im Aufruf wird beanstandet | T0825a_Konsole |
| KB-07 | Sofort-Probe ohne Bauen im Übungsordner | – | umgesetzt | schreibt draußen nichts, sieht keine Umgebungsvariablen | T0825a_Konsole |
| KB-08 | Bauen und starten mit Ausgabe, Fehlerkanal, Exitcode, Zeitlimit und Abbruch; startet Claude oder eine KI, gehen nur Dateien im Übungsordner | – | umgesetzt | echt gebaut; Abbruch beendet auch Unterprozesse; die Ordnergrenze gilt im gestarteten Programm | T0825a_Konsole, T0825a_Sicherheit, T0825aKonsole_Ui |
| KB-09 | Gespeicherte Testfälle mit Eingabedateien, auch in allen Sprachen | – | umgesetzt | ein geänderter Testfall fällt auf | T0825aKonsole_Ui |
| KB-10 | Code in C#, Python und Rust mit gleichem Verhalten | clap, Click | umgesetzt | Ausgabe, Fehlerkanal und Exitcode verglichen; cargo fmt, clippy und test; unittest | T0825a_Konsole |
| KB-11 | Tab-Vervollständigung für PowerShell und Bash | clap | umgesetzt | in beiden Shells wirklich ausgeführt | T0825a_Konsole |
| KB-12 | Fertiges Programm, Projekt je Sprache und Anleitung als Datei | – | umgesetzt | alle Exporte nacheinander, Programm aus dem ZIP läuft, kein Benutzerpfad | T0825aKonsole_Ui |
| KB-13 | Fremde Projekte: Öffnen startet nichts, Bauen erst nach dem Ja der Person | – | umgesetzt | Claude kann nicht vertrauen; fremder Inhalt bleibt fremd nach Übernehmen, alter Version, Vorher/Nachher und KI-Vorschau | T0825aKonsole_Ui |
| KB-14 | KI legt einen neuen Befehl an, ändert nichts Vorhandenes | – | umgesetzt | Vorschau ändert nichts, Ja ist ein Schritt; Echtlauf mit lokaler KI | T0825aKonsole_Ui |
