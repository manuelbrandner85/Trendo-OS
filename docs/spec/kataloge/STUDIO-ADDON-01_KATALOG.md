# STUDIO-ADDON-01 – Plugins & Add-ons bauen: Funktionskatalog

Funktionen nach den Vorbildern (Yeoman, Blender Extensions – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/addon-yeoman-blender.md`), Stand 08.12.2026.
Abgrenzung: Erweiterungen für Trendo selbst entstehen in „Trendo erweitern“, Erweiterungen für Browser in „Browser-Erweiterungen“.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0825a_Addon = Kern, T0825aAddon_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| AD-01 | Add-ons für Blender, Godot, VS Code und Obsidian, je eine fertige Vorlage | Yeoman | umgesetzt | jede Vorlage ist ohne Befund | T0825a_Addon, T0825aAddon_Ui |
| AD-02 | Befehle aus je vier Bausteinen, die wirklich etwas tun | Yeoman | umgesetzt | Ergebnis jedes Befehls im echten Programm verglichen, Obsidian gegen nachgebaute Schnittstelle | T0825a_Addon |
| AD-03 | Eigener Code je Befehl in Python, GDScript oder JavaScript | Yeoman | umgesetzt | läuft in Godot und in der Obsidian-Probe; Getipptes bleibt beim Wechseln | T0825a_Addon, T0825aAddon_Ui |
| AD-04 | Einstellungen mit Text, Zahl, Schalter und Auswahl, nutzbar als {name} | Blender Extensions | umgesetzt | Wert wirkt im Befehl; Passwörter werden beanstandet | T0825a_Addon, T0825aAddon_Ui |
| AD-05 | Knopf in Seitenleiste, Dock, Rechtsklick-Menü oder Symbolleiste | – | umgesetzt | Blender entfernt die Leiste beim Abschalten | T0825a_Addon |
| AD-06 | Tastenkürzel, doppelte werden gefunden | – | umgesetzt | Regeln geprüft; die Tasten selbst wurden nicht gedrückt | T0825a_Addon |
| AD-07 | Angaben nach den Regeln des Programms, mit Quelle und Datum | Blender Extensions | umgesetzt | 19 falsche Angaben werden gefunden, dann entsteht kein Paket | T0825a_Addon |
| AD-08 | Versionsbereich | Blender Extensions | umgesetzt | zu alte und verdrehte Versionen werden abgelehnt | T0825a_Addon |
| AD-09 | Echte Probe in einem eigenen Fenster mit leerem Profil | – | umgesetzt | Blender 5.2.3, Godot 4.7.2 und VS Code 1.143.1 echt gestartet | T0825a_Addon |
| AD-10 | Fehler im eigenen Code springt zur Zeile | – | umgesetzt | Zeile ist markiert | T0825a_Addon, T0825aAddon_Ui |
| AD-11 | Installierbares Paket, Quelltext und Anleitung | Yeoman | umgesetzt | alle Exporte nacheinander, jede Datei bleibt | T0825aAddon_Ui |
| AD-12 | Programm wechseln, passende Befehle bleiben | – | umgesetzt | Verlorenes wird genannt, Rückgängig holt es zurück | T0825a_Addon, T0825aAddon_Ui |
| AD-13 | Fremde Add-ons und eigener Code starten nie von selbst | – | umgesetzt | Claude kann weder vertrauen noch eigenen Code starten | T0825aAddon_Ui |
| AD-14 | KI legt Befehle aus Bausteinen an, ändert nichts anderes | – | umgesetzt | Vorschau ändert nichts, Ja ist ein Schritt; Echtlauf mit lokaler KI | T0825aAddon_Ui |
