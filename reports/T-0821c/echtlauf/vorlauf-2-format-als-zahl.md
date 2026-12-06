# T-0821c ECHT: lokale KI schreibt in die offenen Dokumente der zwei Studios

Datum: 2026-12-06 15:40 · KI: Ollama 127.0.0.1:11434 · Modell: qwen3:14b (Das größte vorhandene allgemeine Sprachmodell (8,6 GB), das in deinen Grafikspeicher (12 GB) passt.)
Bedienung über die Oberfläche (Vorlage, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt. Es wird nichts abgeglichen und nichts gesichert – die KI ändert nur das Dokument.

## abgleich-programm – Versuch 1
- Auftrag: Schlag Ausschlussmuster für das Ordnerpaar vor: Protokolldateien (.log), Sicherungskopien (.bak) und der Ordner node_modules sollen nicht abgeglichen werden.
- Phase nach 738 s: vorschau – So sieht es aus. Behalten? Erst bei „Ja, behalten“ kommen die Muster in die Ausschlussliste – ein Rückgängig-Schritt nimmt sie wieder heraus. Dateien werden dabei nicht angefasst.
- Plan: Filter vorschlagen – Muster mit Komma getrennt, z. B. *.tmp, *.bak, node_modules\: *.log, Warum, in einem kurzen Satz: Protokolldateien (.log), Sicherungskopien (.bak) und der Ordner node_modules sollen nicht abgeglichen werden.
- KI-Antwort (roh): `{"steps":[{"action":"filter.vorschlagen","args":{"muster":"*.log","grund":"Protokolldateien (.log), Sicherungskopien (.bak) und der Ordner node_modules sollen nicht abgeglichen werden."}}],"frage":""}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=157Z antwort=200Z wissen=0
  - Protokoll: assist.plan abgleich-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Nach „Ja, behalten“: fertig ✓ Behalten (Notsicherung ist geschrieben – Strg+S legt die Datei an). Rückgängig geht hier oder mit Strg+Z.
- Im Dokument: „Dokumente → USB-Stick“ · Ausschließen: desktop.ini, Thumbs.db, ~$*, *.tmp, $RECYCLE.BIN\, System Volume Information\, .trendo-versionen\, *.bak, node_modules\, *.log
- Rückgängig-Liste: 0 → 1
- Rückgängig: Dokument wie vorher = True
- Ergebnis: bestanden

## datensicherung-programm – Versuch 1
- Auftrag: Leg einen Sicherungsauftrag „Fotos monatlich“ für meine Bilder an: als ZIP, 12 Stände behalten, erinnere mich alle 30 Tage.
- Phase nach 48 s: fehler – „Sicherungsauftrag anlegen – Kurzer Name des Auftrags: Fotos monatlich, Ordner mit Komma: Dokumente, Bilder, Musik, Videos, Desktop, Downloads: Bilder, zip oder ordner: 1, Wie viele letzte Stände behalten (1–99): 12, Erinnern alle … Tage (0 = aus): 30“ hat nicht geklappt: Format „1“ gibt es nicht (zip oder ordner). Nichts angelegt.
- Plan: Sicherungsauftrag anlegen – Kurzer Name des Auftrags: Fotos monatlich, Ordner mit Komma: Dokumente, Bilder, Musik, Videos, Desktop, Downloads: Bilder, zip oder ordner: 1, Wie viele letzte Stände behalten (1–99): 12, Erinnern alle … Tage (0 = aus): 30
- KI-Antwort (roh): `{"steps":[{"action":"auftrag.anlegen","args":{"name":"Fotos monatlich","quellen":["Bilder"],"format":1,"behalten":12,"erinnern":30}}],"frage":"Soll der Sicherungsauftrag sofort aktiviert werden?"}`
  - Protokoll: ki.ask quelle=Ollama modell=qwen3:14b frage=123Z antwort=196Z wissen=0
  - Protokoll: assist.plan datensicherung-programm schritte=1 fragen=0 quelle=KI (Ollama, qwen3:14b) einstieg=Auftragszeile
- Ergebnis: KEINE Vorschau – die KI hat keinen gültigen Plan geliefert.

## datensicherung-programm – Versuch 2

FEHLER: Sequence contains no matching element
