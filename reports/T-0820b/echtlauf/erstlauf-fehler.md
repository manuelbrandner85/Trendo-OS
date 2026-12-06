# T-0820b ECHT – erster Lauf (06.12.2026 06:15, qwen3:14b über Ollama): gescheitert, Ursache behoben

Auszug aus dem Rohlog des ersten Laufs (die Datei echtlauf-lokale-ki.md wurde beim zweiten Lauf überschrieben):

- Auftrag: Schreib den Text für meine Visitenkarte: Erika Muster, Fahrradmechanikerin, Telefon 0123 456789
- KI-Antwort (roh): `{"steps":[{"action":"druck.text","args":{"titel":"Erika Muster","text":"Fahrradmechanikerin","kontakt":"Telefon 0123 456789","seite":"vorne"}},{"action":"dokument.setzen","args":{"pfad":"titel","wert":"Erika Muster"}},{"action":"dokument.setzen","args":{"pfad":"abschnitte/0/text","wert":"Fahrradmechanikerin"}},{"action":"dokument.setzen","args":{"pfad":"abschnitte/0/kontakt","wert":"Telefon 0123 456789"}}],"frage":"Soll der Text auf der Vorder- oder Rückseite der Visitenkarte stehen?"}`
- Phase: fehler – „Nach „Text auf Flyer oder Visitenkarte setzen …“ darf in einem Auftrag nichts mehr folgen – die KI erzeugt je Auftrag höchstens eine neue Datei, als letzten Schritt. Bitte den Auftrag aufteilen.“

Ursache: Das Modell hängte nach der Fachaktion drei überflüssige `dokument.setzen`-Schritte an und übernahm dabei die Beispielpfade der gemeinsamen Anweisung („titel“, „abschnitte/0/text“), die es im Druck-Dokument nicht gibt. Die Hülle hat das richtig abgelehnt (nichts wurde geändert).

Behebung: Die KI-Hinweise der drei Studios sagen jetzt ausdrücklich „Je Auftrag genau diese eine Aktion und sonst nichts – kein „dokument.setzen“ davor oder danach, die Aktion setzt alles selbst.“ Zweiter Lauf: alle drei Studios bestanden (echtlauf-lokale-ki.md). Die gemeinsame Anweisung (AssistChain.KiPrompt) blieb unverändert, weil sie alle Studios betrifft.
