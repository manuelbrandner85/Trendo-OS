## 0.9.139 (Entwurf)

Oben steht in den Programmen nur noch die Menüleiste. Dazu kommen acht neue Studios unter „System & Sicherheit“: Speicher aufräumen, Autostart aufräumen, Systemprotokolle, Bluetooth, Drucker & Scanner, Fernzugriff, Dateien synchronisieren und Sicherung & Wiederherstellen.

**Nur noch Menüleiste**
- In den Programmen steht oben nur noch die Menüleiste mit Datei, Bearbeiten, Ansicht und den Fachmenüs, wie bei Windows. Die Knopfleiste darunter ist ausgeschaltet.
- Jeder Befehl der Knopfleiste steht auch in der Menüleiste. Es fehlt also nichts.
- Neben „Speichern“ steht der wichtigste nächste Schritt des Programms als eigener Knopf, zum Beispiel „Geräte lesen“ in „Bluetooth“.
- Ist noch etwas einzurichten, steht ein Hinweis über der Arbeitsfläche und „Jetzt einrichten …“ im Menü.
- Die Knopfleiste lässt sich unter „Ansicht ▸ Knopfleiste anzeigen“ wieder einschalten. Trendo merkt sich die Wahl, auch nach einem Neustart.
- Die Tastenkürzel wirken wie bisher.

**Speicher aufräumen**
- Ordner oder Laufwerk einlesen, im Hintergrund und jederzeit abbrechbar. Ordner, die sich nicht lesen lassen, nennt Trendo.
- Eine Kachelkarte zeigt, was Platz belegt. Daneben steht eine Liste derselben Ebene für Tastatur und Screenreader.
- Große, alte und doppelte Dateien finden. Doppelte erkennt Trendo am Inhalt (SHA-256), nicht nur am Namen.
- Sichere Kategorien: alte Temp-Dateien, Download-Altlasten und den Papierkorb (nur anzeigen).
- Gesperrt sind Laufwerkswurzel, Windows, Programme, Trendo selbst, Systemdateien und Netzpfade.
- Erst Plan und Vorschau, dann nach deinem Ja in den Papierkorb. Zurückholen geht an den vermerkten Ort. Den Papierkorb leert Trendo nie.
- Schlägt die KI Dateien vor, bleibt von jeder Gruppe doppelter Dateien mindestens eine Kopie übrig.
- Bericht als Tabelle (CSV) und PDF.

**Autostart aufräumen**
- Liest, was mit Windows startet: Run und RunOnce, Autostart-Ordner, Aufgaben und Dienste, mit Herausgeber und Signatur.
- Eigene Einträge schaltest du aus und wieder ein wie im Task-Manager. Trendo legt vorher eine Sicherung an und stellt sie auf Wunsch wieder her. Spielst du eine ältere Sicherung zurück, obwohl es eine neuere gibt, weist Trendo darauf hin.
- Für fremde Einträge zeigt Trendo den Weg über Windows. Trendo stuft dabei nichts still hoch.
- Liste als CSV. Eine frühere CSV, auch eine aus Autoruns, lässt sich mit dem heutigen Stand vergleichen.
- Die KI erklärt einen Eintrag als Notiz. Befehle oder Links übernimmt sie nicht.

**Systemprotokolle**
- Liest die Protokolle System, Anwendung und Setup für einen Zeitraum.
- Gruppen „Was ist passiert?“: Bluescreen, unerwartet ausgeschaltet, Programmabsturz, Dienst oder Treiber.
- Filter nach Ebene, Protokoll, Quelle, Ereignis-ID, Zeitraum und Text. Zeiten stehen mit Zeitzone, auch über die Zeitumstellung. Der Zeitraum „bis“ reicht am Tag der Umstellung genau bis 23:59:59 Ortszeit.
- Export als CSV und als EVTX-Kopie. Eigene .evtx- und .csv-Dateien lassen sich öffnen.
- Trendo liest nur und leert keine Protokolle. Die KI erklärt ein Ereignis in Alltagswörtern.

**Bluetooth**
- Zeigt gekoppelte Geräte mit Art, Verbindung und Akku und sucht neue in der Nähe.
- Koppeln und Entkoppeln nach Plan, Vorschau und deinem Ja.
- Die Fehlersuche geht Schritt für Schritt vor und endet mit einem Fazit.
- Eigener Name, Art und Notiz bleiben beim Neulesen erhalten. Liste als CSV und JSON, Import aus Windows PowerShell.

**Drucker & Scanner**
- Zeigt Drucker und Warteschlangen mit Zeitangaben samt Zeitzone.
- Standarddrucker setzen, Testseite drucken und hängende Aufträge abbrechen, jeweils nach deinem Ja.
- Fehlersuche bei hängendem Auftrag, blockierter Warteschlange, Drucker offline, Papier oder Toner.
- Scannen über WIA nach deinem Ja. Bilder lassen sich als Seiten übernehmen, aufbereiten und als PDF speichern.
- Neue Tastenkürzel: Strg+Umschalt+E zeigt die Scan-Vorschau, Strg+Umschalt+H öffnet die Fehlersuche (auch in Bluetooth).

**Fernzugriff**
- Remotedesktop- und SSH-Verbindungen in Gruppen anlegen, speichern und laden.
- .rdp-Dateien schreibt Trendo ohne Passwort. Beim Einlesen fremder .rdp- und SSH-Dateien verwirft Trendo Passwörter, Startbefehle und Proxy-Befehle.
- „Erreichbar?“ prüft, ob der Rechner antwortet, bevor du verbindest. Verbunden wird nach deinem Ja.
- „Dieser PC“ zeigt, ob Remotedesktop an ist. Trendo schaltet ihn nicht ein.
- Export als JSON (ohne Passwort), CSV, .rdp und SSH-Konfiguration. Benutzernamen mit Leerzeichen stehen dort in Anführungszeichen, IPv6-Adressen ohne Klammern.

**Dateien synchronisieren**
- Ordnerpaare mit den Arten Spiegeln, Aktualisieren und Zweiseitig. Zweiseitig merkt sich den letzten Stand und löscht beim ersten Lauf nie.
- Vergleich nach Zeit und Größe oder nach Inhalt. Die Vorschau zeigt jede Datei mit Richtung. Synchronisiert wird erst nach „Ja, synchronisieren“.
- Lässt sich ein Ordner nicht lesen, schlägt Trendo darunter nichts zum Löschen vor. Die Vorschau meldet „nicht lesbar – übersprungen“.
- Zweiseitig merkt sich nur, was wirklich abgeglichen wurde. Ein offener Konflikt oder eine Datei, die nicht kopiert werden konnte, kommt beim nächsten Vergleich wieder.
- „1 Stunde ignorieren“ ist aus. Trendo schaltet es selbst ein, wenn eine Seite auf FAT oder exFAT liegt, etwa ein USB-Stick.
- Ersetztes und Gelöschtes kommt in den Papierkorb, ohne Papierkorb in einen Versionsordner.
- Filter für Dateien, die nicht mit sollen. Die KI kann Filter vorschlagen, synchronisiert aber nie selbst.

**Sicherung & Wiederherstellen**
- Sicherungsaufträge mit Quellen, Ziel, ZIP oder Ordner und Aufbewahrung (letzte Stände, je Tag, je Monat).
- Jeder Stand hat eine Inhaltsliste mit Prüfsummen und lässt sich prüfen. Ein unverschlüsselter Stand lässt sich auch ohne Trendo öffnen, etwa im Explorer oder mit 7-Zip.
- Auf Wunsch verschlüsselt (AES-256). Trendo speichert das Passwort nicht. Verschlüsselt wird erst, wenn „Passwort wiederholen“ genau übereinstimmt.
- Kann eine Datei während der Sicherung nicht gelesen werden, steht sie unter „nicht gesichert“, und die Sicherung läuft weiter. Größe und Prüfsumme in der Inhaltsliste stammen aus dem, was wirklich gesichert wurde.
- Große Dateien liest Trendo beim Sichern über eine Zwischendatei. Sie liegt in einem eigenen Ordner, ist mit einem Schlüssel verschlüsselt, der nur im Arbeitsspeicher steht, und wird sofort gelöscht. Dasselbe gilt beim Öffnen eines verschlüsselten Stands. Bleibt nach einem Absturz eine liegen, räumt Trendo sie beim nächsten Start weg.
- Zurückspielen an den Originalort oder in einen gewählten Ordner. Vorhandene Dateien bleiben, außer du wählst „ersetzen“. Dann kommt die heutige Fassung in den Papierkorb.
- Die KI legt auf Wunsch einen Auftrag an. Sichern, Zurückspielen und Aufräumen machst nur du.

**Außerdem**
- Schreibt die lokale KI in ihrem Plan ein Feld, das es nicht gibt, zum Beispiel „behaltens“ statt „behalten“, nennt Trendo das Feld und, wenn es eines erkennt, das gemeinte. Trendo führt den Plan dann nicht aus, statt den Wert still wegzulassen. Das gilt für alle Programme mit KI-Aktionen.
- Befehle, die nur du selbst startest, löst Claude auch über einen Knopf, einen Menüeintrag oder den Hauptschritt nicht aus. In Speicher aufräumen, Autostart aufräumen, Systemprotokolle, Fernzugriff, Dateien synchronisieren und Sicherung & Wiederherstellen gilt das auch für Speichern und Exportieren. Claude bekommt dort nur die geschwärzte Sicht: Benutzerordner als „<benutzer>“, in Fernzugriff auch Rechnernamen, Adressen und Benutzernamen als Platzhalter. Notizen im Fernzugriff gehen nicht an Claude, ebenso wenig Namen und Gruppen der Verbindungen und das Protokoll. Erlaubst du Claude ausdrücklich den Einblick in die offene Seite, sieht es, was dort steht.
- Ist eine Seite mit privaten Inhalten offen, gibt Trendo ihren Inhalt nicht ohne deine Zustimmung an Claude weiter. Dazu zählen Speicher aufräumen, Autostart aufräumen, Systemprotokolle, Fernzugriff, Dateien synchronisieren und Sicherung & Wiederherstellen.
- Trendo schwärzt mehr, bevor Text an eine KI geht: die ganze Authorization-Zeile bei jedem Verfahren und Zugangsdaten in Adressen auch ohne Benutzernamen.
- Die 3D-Druck-Seite schreibt beim bloßen Ansehen keine Einstellungen mehr.

**Ehrlich**
- Im Mac- und GNOME-Stil behalten Programme mit eigener Seite ihre Knopfleiste. Startseite und Taskleiste bleiben, wie sie sind.
- In CAD steht „Speichern“ weiter als großer Knopf. In Tabelle und Präsentation heißt ein Menü weiter „Start“ wie der frühere Reiter.
- Speicher aufräumen liest über das Dateisystem, nicht über die MFT. Auf sehr großen Laufwerken dauert das länger als bei WizTree. Eine Dateitypen-Statistik fehlt.
- Autostart aufräumen misst nicht, wie stark ein Eintrag den Start bremst. Ändern geht nur bei Run des Benutzers und im eigenen Autostart-Ordner. Für alles andere zeigt Trendo den Weg über Windows.
- Die EVTX-Kopie enthält keine Meldungstexte. Die Ereignisanzeige zeigt sie nur auf einem PC mit denselben Programmen. Für die Texte ist die CSV gedacht.
- In „Einfach“ zeigt „Zuletzt benutzt“ in der Studio-Übersicht 4 statt 6 Karten, damit die Seite kurz bleibt.
- Bluetooth: Eine Kopplung mit Zahl oder PIN läuft über Windows. Den Akkustand zeigt Trendo nur, wenn das Gerät ihn an Windows meldet.
- Drucker & Scanner: Den Neustart der Warteschlange erledigt Windows, er braucht Verwalterrechte. Keine Texterkennung, kein beidseitiges Scannen, kein TWAIN.
- Fernzugriff hat keinen Passwort-Tresor und keine eingebetteten Sitzungen.
- Koppeln, Drucken, Scannen und Verbinden sind nur mit Test-Ersatz geprüft, nicht an echten Geräten.
- Sicherung: kein Systemabbild, keine inkrementellen Stände. Jeder Stand ist vollständig. Zeitpläne gibt es nur als Erinnerung in Trendo, keine Windows-Aufgabe.
- Verschieben oder Umbenennen erkennt der Abgleich nicht. Das wird zu „Löschen und neu“. Altes landet im Papierkorb, es wird aber mehr kopiert.
- Inhaltsvergleich und Prüfen eines Ordner-Stands sind bei vielen frisch geschriebenen Dateien langsam, vermutlich wegen des Virenscanners.
- Die Schwärzung arbeitet mit Regeln. Sie fängt die bekannten Formen, nicht jedes denkbare Geheimnis in freiem Text.
- Die KI-Sicht ersetzt den Windows-Benutzernamen überall durch „<benutzer>“, wo er als eigenes Wort steht (ab 3 Zeichen). Das trifft auch andere Ordner oder Dateien, die zufällig so heißen.
- „Nicht lesbar“ ist im Abgleich mit einem simulierten Lesefehler geprüft, nicht mit echten Rechten eines fremden Kontos.
- „1 Stunde ignorieren“ erkennt FAT und exFAT über Windows. Bei Netzpfaden bleibt es aus.
