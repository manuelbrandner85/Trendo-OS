# T-0828e: „Fotos verwalten“ nach der unabhängigen Abnahme

**Branch:** `claude/T-0828e-fotos-fix` (von `claude/T-0828-v3`, 249694d1, Version 0.9.145 unverändert)
**Vorgehen:** Befunde im Kern zuerst mit roten Tests nachgestellt (18 rot). An der Oberfläche entstanden Korrektur und Tests zusammen, weil die Tests neue Prüfstellen brauchen; dort wies eine Gegenprobe mit eingesetztem Altverhalten die roten Tests nach.

## Befunde

| Nr. | Stand | Lösung | Test |
|---|---|---|---|
| 1 Papierkorb | behoben | Eine Stelle (`FileBrowser.SystemRecycle`) prüft den wirklichen Ort. Nur ein lokales, fest eingebautes Laufwerk zählt; Netz, UNC, USB, SUBST und alles Unklare wird abgelehnt. `RecycleBin.Move` und der zweite Helfer laufen darüber. | `T0828ePapierkorbTests`, UI „Fotos auf einem Laufwerk ohne Papierkorb“, „Trendo Musik“, „Doppelte im Fotoalbum“ |
| 2 Schlagwörter | behoben | Grenzen nur für neue Wörter, vorhandene bleiben Zeichen für Zeichen. Rückgängig stellt die alten Bytes her. | Kern mit 251 Wörtern (längstes 120 Zeichen), UI „Sterne per Taste bei 251 …“ |
| 3 Erst verschoben, dann bewertet | behoben | Rückgängig nimmt auch später vergebene Sterne mit. | `T0828eFotosFixTests` |
| 4 `foto.xmp` | behoben | Geht mit; braucht ein RAW-Partner sie noch, wird kopiert. | `T0828eFotosFixTests` |
| 5 Fremde Seitendatei am Ziel | behoben | Das Foto bekommt einen anderen Zielnamen; taucht sie erst nach dem Probelauf auf, bleibt das Foto liegen und wird gezählt. | `T0828eFotosFixTests` |
| 6 Einfrieren | behoben | Schreiben immer im Hintergrund, nacheinander, wenige Versuche. Meldung je Ursache, Anzeige kehrt zum echten Stand zurück. | UI „Gesperrte Seitendateien“, „Schnelle Eingaben“ |
| 7 Lupe | behoben | Höchstens eine Dekodierung, danach nur das letzte Bild (`NurLetzte`). | `T0828eNurLetzteTests`, UI „Lupe: elfmal schnell weiter“ |
| 8 Junction doppelt | behoben | Verknüpfungen im Fotoordner werden ausgelassen und genannt (siehe Zusatz). | Kern „Junction im Fotoordner“ |
| 9 Fehlende Fotos | behoben | Hinweis mit Anzahl, Grund und Namen; fehlende Ordner lassen sich dort herausnehmen. | UI „Gesperrtes Foto und verschwundener Ordner“, „Alle Ordner weg“ |
| 10 Ähnliche | behoben | Jeder Fehler endet mit Meldung, der Knopf ist wieder frei. Nicht vergleichbare Fotos werden gezählt. | UI „Ähnliche suchen: unerwarteter Fehler“ |

**Niedrig, alle behoben:** Ladeplatz wird immer frei, doppelte Anforderung zählt einmal, „Neu einlesen“ versucht fehlgeschlagene Bilder erneut. „Bilder erkennen“ überschreibt keine beschädigte Seitendatei; Sterne und Farbe bleiben beim erneuten Erkennen. Die Symbole der Einrichtung laufen über `DeskChange` und sind ein eigener Rückgängig-Schritt. Der Neuerungstext zu 0.9.145 ist berichtigt. Für den freigegebenen Ladeplatz gibt es keinen eigenen Test.

## Zusätze

1. **Verknüpfungen ins Netz.** Verknüpfungen innerhalb eines Fotoordners wird nicht mehr gefolgt, weder Ordnern noch Dateien. `Verknuepfung` entscheidet nur am Reparse-Tag des Verzeichniseintrags und öffnet kein Ziel. OneDrive-Platzhalter bleiben, unbekannte Arten werden ausgelassen und genannt. Selbst gewählte Ordner dürfen Verknüpfung oder Netzordner sein. Eine zuerst gebaute Verfolgung der Linkziele ist wieder entfernt.
2. **Seitendateien als Verknüpfung.** In beiden Schreibweisen werden sie weder gelesen, geschrieben noch mitgenommen. Am Foto steht „Die Bewertungsdatei ist eine Verknüpfung und wird nicht benutzt.“ Verzeichnis, Alben und Rückgängig-Protokolle liegen im Datenordner von Trendo, nicht im Fotoordner.
3. **Kinderprofil.** `RecycleBin.Move` verlangt jetzt Person und Protokoll und prüft selbst; kein Aufrufer kann die Prüfung vergessen. Sie gilt für Medien, Fotos verwalten, Speicherkarte, Videoschnitt und den Abgleich, auch wenn Claude den Knopf drückt.
   **Ausnahme:** Lied, Brief und Claude-Chat, wenn der Eintrag wirklich im Datenordner des Profils liegt. Der Ordner liegt in %APPDATA% und damit außerhalb der Freigabe; ohne Ausnahme könnte ein Kind sein eigenes Lied nicht löschen.
   **Schon vorher geschützt:** Dateimanager (`WriteGuard`), Dateibaum im Code-Editor (`UserFile`), „Speicher aufräumen“ (nur Erwachsene).
4. **Linux: verlinkter Ordner im Datenordner.** Die Ausnahme für eigene Einträge verglich dort nur den Pfadtext; über einen Link im eigenen Ordner ließ sich Fremdes löschen. `Verknuepfung.Realpath` löst jetzt jeden Teil auf (höchstens 40 Verknüpfungen), die zu löschende Verknüpfung selbst nicht. Scheitert das, greift `ChildWrite.Demand`. Die zwei vorhandenen Auflösungen (`RealPath` im Code-Baum, `FinalPath` im Claude-Chat) liefern bei Fehlern den unaufgelösten Pfad und lösen Verknüpfungen in Zielpfaden nicht ganz auf, deshalb wurden sie nicht benutzt.

**Nebenbei gefunden und behoben:** Die Seite „Medien“ zeigte ihre Meldungen nie an, auch nicht „im Papierkorb“. Beim Löschen eines Claude-Chats verschwand der Chat, bevor der Ordner im Papierkorb lag.

## Prüfungen

- **Kern, gezielt:** 794 bestanden, 0 Fehler, 3 übersprungen (Messungen und Echtläufe, die einen Schalter brauchen).
- **Oberfläche, gezielt:** 369 bestanden, 0 Fehler, 5 übersprungen (Echtläufe mit KI-Modellen oder echtem System), 19 Minuten. Darin Fotos, Fotoalbum, Speicherkarte, Dateimanager, Dateibaum, Plattenaktionen, Zustimmung, Rechte, alle T-0828-Tests.
- **Gegenproben mit Altverhalten:** Kern 9 rot, Oberfläche 11 von 15 rot, Kinderprofil 2 rot, Verknüpfungen 6 rot, Linux-Auflösung 11 von 19 rot; danach zurückgesetzt.
- **Release-Build `Trendo.App`:** 0 Fehler, 85 Warnungen. In den geänderten Dateien steht nur eine, sie betrifft eine alte, nicht geänderte Zeile. Einen Vergleichslauf des Ausgangsstands gab es nicht.
- **Nach Zusatz 4 (Linux) erneut:** Kern T-0828 101 bestanden; Oberfläche nur die vier Kinderprofil-Tests, 3 bestanden, 1 übersprungen. Die großen Runden und der Release-Build oben liefen davor.
- **Linux:** Die Auflösung ist unter Windows mit nachgebildeten Verknüpfungen geprüft. Der Test mit echten Verknüpfungen ist hier übersprungen und lief noch nie, denn auf diesem PC gibt es kein Linux.
- **Kein Volltest** (laut Auftrag).
- **Ersetzt im Test:** Papierkorb, Laufwerksarten und das Reparse-Tag symbolischer Verknüpfungen (sie anzulegen verlangt Sonderrechte). Junctions sind echt. Ein echtes Netzlaufwerk, ein USB-Stick und echte OneDrive-Platzhalter wurden nicht geprüft.

## Offen

- **Linux, Kinderprofil allgemein:** `ChildWrite` und `ProtectedFolders` lösen Verknüpfungen nur unter Windows auf. Liegt unter Linux in einem freigegebenen Ordner (etwa Bilder) ein Link nach draußen, gilt das Ziel als freigegeben, auch beim Schreiben. Das bestand schon vorher und ist hier nicht geändert.
- Die Ablehnung ohne Papierkorb ist bei Videoschnitt, Briefen und Claude-Chat nicht einzeln getestet; sie nutzen denselben geprüften Helfer.
- „Bilder erkennen“ und die Suche nach doppelten Dateien in der Speicherkarte listen Ordner selbst auf; die neue Verknüpfungsregel gilt dort noch nicht.
- Zwischen Prüfung und Öffnen könnte ein anderes Programm eine Datei gegen eine Verknüpfung tauschen; das fängt Trendo nicht ab.
- Alltag „Fotos ordnen“ nimmt Seitendateien nicht mit, „Medien“ lässt sie beim Löschen liegen.
- Als Ordner eingehängte Laufwerke gelten als Verknüpfung und werden im Fotoordner ausgelassen; direkt hinzugefügt gehen sie.
- Seitendateien über 512 KB kommen beim Rückgängig nicht Byte für Byte zurück, nur die eigene Änderung wird zurückgenommen.
