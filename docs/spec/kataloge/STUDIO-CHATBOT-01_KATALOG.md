# STUDIO-CHATBOT-01 „Chatbots bauen“: Funktionskatalog

Stand 08.12.2026, T-0825c. Vorbilder: `docs/claude/vorbilder/chatbot-voiceflow-typebot.md`.

| ID | Funktion | Vorbild | Stand | Prüfung | Test |
|---|---|---|---|---|---|
| CB-01 | Gesprächsplan mit Nachricht, Auswahl, Frage, Bedingung, gemerktem Wert, Wissen, Mensch und Ende | Typebot | umgesetzt | Beispiel mit acht Schritten durchgespielt | T0825cChatbotTests |
| CB-02 | Eingaben prüfen: Text, Zahl, E-Mail, Datum | Typebot | umgesetzt | 31.02., 29.02., „a@b“ und Text statt Zahl | T0825cChatbotTests |
| CB-03 | Antworten nur aus eigenen Wissenstexten, mit Quelle und Schreibfehler-Suche | Voiceflow | umgesetzt | Quelle stimmt, Unbekanntes wird nicht erfunden | T0825cChatbotTests |
| CB-04 | Eingelesene Texte bleiben Text und steuern den Bot nicht | – | umgesetzt | Datei mit Anweisungen eingelesen | T0825cChatbot_Ui |
| CB-05 | Prüfung auf Kreise, Sackgassen, unbekannte Werte und fehlenden Kontakt | Voiceflow | umgesetzt | Export hält mit Grund an | T0825cChatbotTests |
| CB-06 | Testgespräch im Studio, auf Wunsch von der lokalen KI formuliert | Voiceflow | umgesetzt | neue Zahlen und Links der KI fallen weg | T0825cChatbotTests |
| CB-07 | Gespeicherte Testfälle | Voiceflow | umgesetzt | geändertes Wissen macht einen Fall rot | T0825cChatbot_Ui |
| CB-08 | Offene Fragen sammeln, aus der fertigen Seite einlesen, als Wissenstext beantworten | Voiceflow | umgesetzt | Liste aus Edge und Chrome gesichert | T0825cChatbot_Ui |
| CB-09 | Übergabe an einen Menschen per E-Mail mit Gesprächsverlauf, Telefon oder Webseite | Voiceflow | umgesetzt | E-Mail schickt der Besucher selbst ab | `reports/T-0825c/logs/chatbot-browser.txt` |
| CB-10 | Webseite als eine Datei, ohne Internet, mit Hinweis auf den Bot | Typebot | umgesetzt | Edge und Chrome ohne Netz, Tastatur, hell und dunkel, 380 px | `reports/T-0825c/logs/chatbot-browser.txt` |
| CB-11 | Einbau als Fenster für eigene Webseiten, vom Stil der Seite getrennt | Typebot | umgesetzt | Seite mit störendem Stil geprüft | `reports/T-0825c/logs/chatbot-browser.txt` |
| CB-12 | Studio und fertiger Bot führen dieselben Gespräche | – | umgesetzt | C# gegen JavaScript in Node verglichen | T0825cChatbotTests |
| CB-13 | Lokale KI legt Fragen nach Ja an, Claude baut mit; Kontakt, Besucherfragen und Einlesen nur die Person | – | umgesetzt | echte Brücke mit Gegenproben | T0825cChatbot_Ui |
| CB-14 | WhatsApp, Telegram, Sprache, Anbindung an andere Programme | Botpress | offen | – | – |
