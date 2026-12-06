# T-0821c ECHT: lokale KI schreibt in die offenen Dokumente der zwei Studios

Datum: 2026-12-06 16:02 · KI: Ollama 127.0.0.1:11434 · Modell: qwen2.5:7b (Das größte vorhandene allgemeine Sprachmodell (4,4 GB), das zu deinem Arbeitsspeicher (32 GB, ohne starke Grafikkarte) passt.)
Bedienung über die Oberfläche (Vorlage, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt. Es wird nichts abgeglichen und nichts gesichert – die KI ändert nur das Dokument.

## abgleich-programm – Versuch 1
- Auftrag: Schlag Ausschlussmuster für das Ordnerpaar vor: Protokolldateien (.log), Sicherungskopien (.bak) und der Ordner node_modules sollen nicht abgeglichen werden.
- Phase nach 350 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommen die Muster in die Ausschlussliste – ein Rückgängig-Schritt nimmt sie wieder heraus. Dateien werden dabei nicht angefasst.
- Plan: Filter vorschlagen – Muster mit Komma getrennt, z. B. *.tmp, *.bak, node_modules\: *.log, *.bak, node_modules\, Warum, in einem kurzen Satz: Protokolldateien (.log), Sicherungskopien (.bak) und der Ordner node_modules sollen nicht abgeglichen werden
- KI-Antwort (roh): `{"steps":[{"action":"filter.vorschlagen","args":{"muster":"*.log, *.bak, node_modules\\","grund":"Protokolldateien (.log), Sicherungskopien (.bak) und der Ordner node_modules sollen nicht abgeglichen werden"}}],"frage":"Sollen die vorgeschlagenen Ausschlussmuster jetzt angewendet werden?"}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=157Z antwort=290Z wissen=0
  - Protokoll: assist.plan abgleich-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig ✓ Behalten (Notsicherung ist geschrieben – Strg+S legt die Datei an). Rückgängig geht hier oder mit Strg+Z.
- Im Dokument: „Dokumente → USB-Stick“ · Ausschließen: desktop.ini, Thumbs.db, ~$*, *.tmp, $RECYCLE.BIN\, System Volume Information\, .trendo-versionen\, *.bak, node_modules\, *.log
- Rückgängig-Liste: 0 → 1
- Rückgängig: Dokument wie vorher = True
- Ergebnis: bestanden

## datensicherung-programm – Versuch 1
- Auftrag: Leg einen Sicherungsauftrag „Fotos monatlich“ für meine Bilder an: als ZIP, 12 Stände behalten, erinnere mich alle 30 Tage.
- Phase nach 223 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommt der Auftrag in die Liste – ein Rückgängig-Schritt nimmt ihn wieder heraus. Gesichert wird erst, wenn du ein Ziel wählst und „Jetzt sichern“ drückst.
- Plan: Sicherungsauftrag anlegen – Kurzer Name des Auftrags: Fotos monatlich, Ordner mit Komma: Dokumente, Bilder, Musik, Videos, Desktop, Downloads: Bilder, zip oder ordner: 1, Erinnern alle … Tage (0 = aus): 30
- KI-Antwort (roh): `{"steps":[{"action":"auftrag.anlegen","args":{"name":"Fotos monatlich","quellen":["Bilder"],"format":1,"behaltens":12,"erinnern":30}}],"frage":"Sollen zusätzliche Einstellungen wie Zielverzeichnis oder Verschlüsselung vorgenommen werden?"}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=123Z antwort=239Z wissen=0
  - Protokoll: assist.plan datensicherung-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig ✓ Behalten (Notsicherung ist geschrieben – Strg+S legt die Datei an). Rückgängig geht hier oder mit Strg+Z.
- Im Dokument: 3 Aufträge · neu: „Fotos monatlich“ · Quellen Pictures · Ziel „“ · Zip · behalten 5 · erinnern 30 Tage
- Rückgängig-Liste: 0 → 1
- Rückgängig: Dokument wie vorher = True
- Ergebnis: bestanden

## Zusammenfassung
- Abgleich: True
- Sicherung: True
