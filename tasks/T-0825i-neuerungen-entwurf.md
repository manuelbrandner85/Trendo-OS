## 0.9.142 (Entwurf)

Elf neue Studios unter „Entwickeln“: Desktop-Programme, Installer bauen, Kommandozeilen-Programme, Plugins & Add-ons bauen, Android-Apps, TV- & Uhr-Apps, Browser-Erweiterungen, Server & Container, Spiele-Server & Bestenlisten, Chatbots bauen und Dokumentation schreiben.

**Desktop-Programme**
Zeichne Fenster mit Knöpfen, Feldern, Listen und Menüs und leg mit Wenn und Dann fest, was passiert. Notizen, Liste mit Suche, Rechner und Bildbetrachter gibt es als Vorlage. Du probierst das Programm gleich im Studio aus und nimmst es als EXE oder als C#-Projekt mit.

**Installer bauen**
Aus einem Programmordner wird ein Setup, das keinen Administrator braucht, dazu ein portables ZIP und Dateien für Updates. Vorher sucht Trendo nach fehlenden Dateien, vergessenen Zugangsdaten und Benutzerpfaden. Installiert wird dabei nichts.

**Kommandozeilen-Programme**
Stell Befehle, Angaben und Optionen zusammen und probier sie sofort in einem Übungsordner aus. Aufrufe merkst du dir als Testfälle. Das Ergebnis gibt es in C#, Python oder Rust, mit Hilfe, Anleitung und Tab-Vervollständigung.

**Plugins & Add-ons bauen**
Bau Erweiterungen für Blender, Godot, VS Code und Obsidian. Trendo prüft die Angaben nach den Regeln des Programms. In Blender, Godot und VS Code kannst du sie in einem eigenen Fenster ausprobieren, deine Einstellungen dort bleiben unberührt.

**Android-Apps**
Klick eine App aus Seiten, Knöpfen, Feldern und Regeln zusammen und bedien sie sofort im Studio, in mehreren Gerätegrößen, hell und dunkel. Weitergeben kannst du sie als Web-App, die ohne Internet läuft, oder als Projekt für Android Studio.

**TV- & Uhr-Apps**
Bau Apps für Fernseher und Uhr mit sieben Vorlagen. Trendo zeigt den Weg der Fernbedienung und meldet Stellen, die du mit ihr nicht erreichst. Bei der Uhr warnt es, wenn zu viel nebeneinander steht, Knopftexte zu lang sind oder der Weg zu einer Seite weit ist.

**Browser-Erweiterungen**
Tausch Wörter aus, heb Text hervor, blende Störendes aus, merk dir Seiten oder heft Notizen an Webseiten. Eine Ampel zeigt, was die Erweiterung darf und warum. Es gibt Pakete für Chrome, Edge und Firefox.

**Server & Container**
Stell Dienste als Plan zusammen. Trendo schreibt daraus Compose-Datei und Dockerfile und findet Schwachstellen wie offene Ports oder Passwörter im Klartext. Ist Docker oder Podman auf dem PC, startest und stoppst du alles hier.

**Spiele-Server & Bestenlisten**
Bestenlisten, Spielstände und Räume für deine eigenen Spiele. Der Server läuft im Studio nur auf diesem PC. Für einen anderen Rechner nimmst du ihn als fertiges Projekt mit.

**Chatbots bauen**
Plane Gespräche als Ablauf und gib dem Bot eigene Texte als Wissen. Er antwortet mit Fundstelle. Kommt er nicht weiter oder will jemand mit einem Menschen sprechen, zeigt er die Kontaktdaten, die du hinterlegt hast. Du testest ihn im Studio und gibst ihn als Webseite weiter, die ohne Internet und ohne KI läuft.

**Dokumentation schreiben**
Schreib Seiten mit Vorschau, Tabellen, Bildern und Hinweisen. Aus C#-, Python- oder JavaScript-Quelltext baut Trendo ein Gerüst. Ausgeben kannst du eine Webseite mit Suche, ein PDF oder Markdown.

**Pixel-Spiele mit Bestenliste**
Schalte im Menü „Spiel“ die Bestenliste ein und leg das Spiel mit „Auf den Spiele-Server legen“ auf deinen laufenden Server. Das Spiel meldet dann Name und Punkte und zeigt die Liste. Ab Werk ist das aus, dann geht die HTML-Datei nicht ins Netz.

**Kleine Verbesserungen**
- Was du exportierst, überschreibt keinen früheren Export mehr. Gibt es den Namen schon, bekommt der neue eine Nummer. Dateien, die ein Programm selbst pflegt, zum Beispiel Entwürfe für Mahnungen, werden weiter aktualisiert.
- Dateien synchronisieren erkennt beim Spiegeln und beim Abgleich in beide Richtungen verschobene und umbenannte Dateien und zieht sie auf der anderen Seite nach, statt sie neu zu kopieren. Auch Namen, bei denen sich nur Groß- und Kleinschreibung ändert, gehören dazu. Das lässt sich zurücknehmen.
- Sicherung & Wiederherstellen kann nur Geändertes neu speichern. Jede Sicherung bleibt trotzdem vollständig. Ab Werk ist das aus.
- Passt eine Meldung nicht neben die Menüs, steht sie darunter in einer eigenen Zeile.
- Läuft in einem 3D-, Spiele- oder Entwickeln-Studio etwas, ist „Abbrechen“ auch im kleinen Fenster immer zu sehen.

**KI in den neuen Studios**
Die lokale KI fügt auf Wunsch ein Teil hinzu, zum Beispiel einen Befehl, einen Knopf oder eine Seite. Du siehst zuerst die Vorschau und entscheidest. Claude legt an, ändert, speichert und exportiert ohne Vorschau und baut und startet auch eigene Projekte. Änderungen nimmst du mit „Rückgängig“ zurück. Projekte aus fremden Dateien baut und startet Trendo erst, wenn du selbst „Projekt vertrauen“ wählst. Ports ins Netz öffnen, Geheimnisse, Serverdaten löschen, eine Browser-Erweiterung für fast alle Webseiten und Veröffentlichen bleiben bei dir. Eigene Server-Pläne startet Claude selbst, auch beim ersten Mal, und lädt beim ersten Android-Bau Gradle und die Bauteile. Du siehst, was geladen wird, und kannst abbrechen. Hat ein Plan einen schweren Fund, zum Beispiel einen Ordner außerhalb des Projekts, oder kommt er aus einer fremden Datei, fragt Trendo dich vorher. Die Lizenz des Android-SDK nimmst nur du an. Im Kinderprofil geht Entwerfen, aber nicht Bauen und Starten.

**Ehrlich**
- Server & Container ist noch nicht mit echtem Docker oder Podman erprobt, nur mit einem Ersatzprogramm.
- Keine App lief bisher auf einem echten Handy, Fernseher oder einer Uhr. Für eine fertige Android-App brauchst du das Android-SDK oder ein GitHub-Konto.
- Browser-Erweiterungen liefen in Edge und Chrome. Für Firefox hat sie nur Mozillas Prüfprogramm angesehen.
- Add-ons für Obsidian sind nur gegen eine nachgebaute Schnittstelle geprüft, nicht in Obsidian.
- Setups und EXE-Dateien sind nicht signiert, Windows warnt beim Start. Das Setup haben wir gebaut und seinen Inhalt geprüft, aber nicht installiert.
- Manches braucht kostenlose Werkzeuge auf dem PC: das .NET SDK für EXE-Dateien, vpk für das Setup, Python oder Rust für diese Sprachen. Fehlt eins, sagt Trendo es.
- Das schnelle Setup zeigt den Lizenztext nicht an, er liegt als LIZENZ.txt bei. Das Inno-Setup-Projekt zeigt ihn, ist aber noch nicht übersetzt worden.
- Ein Spiel, das beim Spieler läuft, lässt sich nie ganz gegen Schummeln schützen.
- Emoji und einige andere Zeichen fehlen im PDF der Dokumentation. Trendo nennt sie vor dem Export. Auf der Webseite sind sie da.
- Die sparsame Sicherung braucht ein Laufwerk mit NTFS oder ReFS. Auf vielen USB-Sticks entsteht eine volle Sicherung.
- Bei Arduino-Projekten kopierst du deine Zugangsdaten nach einem neuen Export selbst in den neuen Ordner.
- Trendo veröffentlicht nichts in Stores oder im Netz. Das machst du selbst.
