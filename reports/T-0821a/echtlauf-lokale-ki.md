# T-0821a ECHT: KI-Fachaktionen in Speicher aufräumen, Autostart aufräumen, Systemprotokolle

Datum: 2026-12-06 14:55 · KI: Ollama 127.0.0.1:11434 · Modell: qwen3:14b (Das größte vorhandene allgemeine Sprachmodell (8,6 GB), das in deinen Grafikspeicher (12 GB) passt.)
Bedienung über die Oberfläche (Vorlage, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt.
Systemteile sind Ersatz: Testordner im Testbereich, Autostart- und Protokoll-Ersatz im Speicher. Nichts am echten PC geändert.

## Speicher aufräumen: aufraeumen.vorschlagen
- Auftrag: Schlag mir vor, welche Dateien ich aufräumen kann: die doppelte Kopie der Rechnung und die alte Installationsdatei.
- Phase: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommen die Einträge in den Plan – verschoben wird dann noch nichts. Ein Rückgängig-Schritt nimmt sie wieder heraus.
- Plan (verstanden über: KI (Ollama, qwen3:14b), 48 s): Dateien aus den gefundenen Listen für den Aufräum-Plan vormerken (es wird nichts verschoben) – Vollständige Pfade aus den Listen, mit Semikolon getrennt: C:\Users\<user>\AppData\Local\Temp\trendo-testlauf-22664-6b156946\trendo-ui-6f97dda97b6e432c8e9784a8d3795d93\dateien-test\speicher\Übung ÄÖÜ\Urlaubsfotos Größe xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx\Rechnung März (1).pdf;C:\Users\<user>\AppData\Local\Temp\trendo-testlauf-22664-6b156946\trendo-ui-6f97dda97b6e432c8e9784a8d3795d93\dateien-test\speicher\Übung ÄÖÜ\Installationsdatei Grafiktreiber Müller.exe, Kurzer Grund in Alltagswörtern: Doppelte Rechnungskopie (261KB) und alte Installationsdatei (3,0MB) sind entbehrlich
- KI-Antwort (roh): `{"steps":[{"action":"aufraeumen.vorschlagen","args":{"pfade":"C:\\Users\\<user>\\AppData\\Local\\Temp\\trendo-testlauf-22664-6b156946\\trendo-ui-6f97dda97b6e432c8e9784a8d3795d93\\dateien-test\\speicher\\Übung ÄÖÜ\\Urlaubsfotos Größe xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx\\Rechnung März (1).pdf;C:\\Users\\<user>\\AppData\\Local\\Temp\\trendo-testlauf-22664-6b156946\\trendo-ui-6f97dda97b6e432c8e9784a8d3795d93\\dateien-test\\speicher\\Übung ÄÖÜ\\Installationsdatei Grafiktreiber Müller.exe","grund":"Doppelte Rechnungskopie (261KB) und alte Installationsdatei (3,0MB) sind entbehrlich"}}],"frage":"Sollen diese Dateien wirklich für den Aufräum-Plan vorgemerkt werden?"}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=115Z antwort=750Z wissen=0
  - Protokoll: assist.plan speicher-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig – KI: 2 Einträge (3,2 MB) vorgemerkt – verschoben wird erst nach „Plan ausführen …“ und deinem Ja.
  - Protokoll: assist.apply speicher-programm „Schlag mir vor, welche Dateien ich aufräumen kan…“
- Vorgemerkt: Rechnung März (1).pdf (255 KB) – Grund „KI: Doppelte Rechnungskopie (261KB) und alte Installationsdatei (3,0MB) sind entbehrlich“, Status geplant
- Vorgemerkt: Installationsdatei Grafiktreiber Müller.exe (3,0 MB) – Grund „KI: Doppelte Rechnungskopie (261KB) und alte Installationsdatei (3,0MB) sind entbehrlich“, Status geplant
- Rückgängig: Dokument wie vorher = True

## Autostart aufräumen: autostart.erklaeren
- Auftrag: Erklär mir, was der Autostart-Eintrag Chat ist und ob ich ihn brauche.
- Phase: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ steht die Erklärung beim Eintrag – geschaltet wird nichts. Ein Rückgängig-Schritt nimmt sie wieder heraus.
- Plan (verstanden über: KI (Ollama, qwen3:14b), 15 s): Einen Autostart-Eintrag in Alltagswörtern erklären (wird als Notiz gespeichert, es wird nichts geschaltet) – Name des Eintrags genau wie in der Liste: Chat, Erklärung in zwei bis vier Sätzen, ohne Befehle und ohne Links: Chat ist eine Kommunikationssoftware von Beispiel Software GmbH, die bei jedem Systemstart automatisch geöffnet wird. Sie ist mit einer gültigen Signatur versehen und wahrscheinlich sicher. Du brauchst sie nur, wenn du diese Chat-App regelmäßig nutzt.
- KI-Antwort (roh): `{"steps":[{"action":"autostart.erklaeren","args":{"name":"Chat","erklaerung":"Chat ist eine Kommunikationssoftware von Beispiel Software GmbH, die bei jedem Systemstart automatisch geöffnet wird. Sie ist mit einer gültigen Signatur versehen und wahrscheinlich sicher. Du brauchst sie nur, wenn du diese Chat-App regelmäßig nutzt."}}],"frage":""}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=70Z antwort=345Z wissen=0
  - Protokoll: assist.plan autostart-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig – KI: Erklärung zu „Chat“ steht rechts. Ob du ihn ausschaltest, entscheidest du.
  - Protokoll: assist.apply autostart-programm „Erklär mir, was der Autostart-Eintrag Chat ist u…“
- Notiz zu „Chat“: „Chat ist eine Kommunikationssoftware von Beispiel Software GmbH, die bei jedem Systemstart automatisch geöffnet wird. Sie ist mit einer gültigen Signatur versehen und wahrscheinlich sicher. Du brauchst sie nur, wenn du diese Chat-App regelmäßig nutzt.“
- Rückgängig: Dokument wie vorher = True

## Systemprotokolle: ereignis.erklaeren
- Auftrag: Erklär mir den Eintrag Kernel-Power mit der Ereignis-ID 41.
- Phase: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ steht die Erklärung beim Eintrag – das Protokoll selbst bleibt unverändert. Ein Rückgängig-Schritt nimmt sie wieder heraus.
- Plan (verstanden über: KI (Ollama, qwen3:14b), 11 s): Einen Protokolleintrag in Alltagswörtern erklären (wird beim Eintrag gespeichert) – Erklärung in zwei bis vier Sätzen: was passiert ist und ob man etwas tun sollte; ohne Befehle und Links: Der Computer wurde unerwartet neu gestartet, ohne dass er zuvor ordnungsgemäß heruntergefahren wurde. Das könnte durch einen Stromausfall, eine manuelle Neustellung oder einen Softwarefehler verursacht worden sein. Prüfen Sie, ob es in der gleichen Zeit andere Warnungen gab, und sichern Sie wichtige Daten ab., Quelle des Eintrags (leer = gewählter Eintrag): Microsoft-Windows-Kernel-Power, Ereignis-ID (leer = gewählter Eintrag): 41
- KI-Antwort (roh): `{"steps":[{"action":"ereignis.erklaeren","args":{"erklaerung":"Der Computer wurde unerwartet neu gestartet, ohne dass er zuvor ordnungsgemäß heruntergefahren wurde. Das könnte durch einen Stromausfall, eine manuelle Neustellung oder einen Softwarefehler verursacht worden sein. Prüfen Sie, ob es in der gleichen Zeit andere Warnungen gab, und sichern Sie wichtige Daten ab.","quelle":"Microsoft-Windows-Kernel-Power","id":41}}],"frage":"Ist der Neustart mit diesem Ereignis korrelierend mit anderen Vorfällen?"}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=59Z antwort=511Z wissen=0
  - Protokoll: assist.plan ereignisse-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig – KI: Erklärung zu „Microsoft-Windows-Kernel-Power“ (41) steht rechts.
  - Protokoll: assist.apply ereignisse-programm „Erklär mir den Eintrag Kernel-Power mit der Erei…“
- Erklärung zu „Microsoft-Windows-Kernel-Power“ (41): „Der Computer wurde unerwartet neu gestartet, ohne dass er zuvor ordnungsgemäß heruntergefahren wurde. Das könnte durch einen Stromausfall, eine manuelle Neustellung oder einen Softwarefehler verursacht worden sein. Prüfen Sie, ob es in der gleichen Zeit andere Warnungen gab, und sichern Sie wichtige Daten ab.“
- Rückgängig: Dokument wie vorher = True

Ergebnis: bestanden.
