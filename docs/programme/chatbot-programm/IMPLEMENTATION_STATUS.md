# Chatbots bauen – Umsetzungsstand

Studio: Chatbots bauen (STUDIO-CHATBOT-01) · Bereich: Entwickeln · Seite: `chatbot-programm` · Stand: 0.9.142 (Stand f817b6a)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| CB-01 | Gesprächsplan mit Nachricht, Auswahl, Frage, Bedingung, gemerktem Wert, Wissen, Mensch und Ende | Implementiert | `T0825cChatbotTests` |
| CB-02 | Eingaben prüfen: Text, Zahl, E-Mail, Datum | Implementiert | `T0825cChatbotTests` |
| CB-03 | Antworten nur aus eigenen Wissenstexten, mit Quelle und Schreibfehler-Suche | Implementiert | `T0825cChatbotTests` |
| CB-04 | Eingelesene Texte bleiben Text und steuern den Bot nicht | Implementiert | `T0825cChatbot_Ui` |
| CB-05 | Prüfung auf Kreise, Sackgassen, unbekannte Werte und fehlenden Kontakt | Implementiert | `T0825cChatbotTests` |
| CB-06 | Testgespräch im Studio, auf Wunsch von der lokalen KI formuliert | Implementiert | `T0825cChatbotTests` |
| CB-07 | Gespeicherte Testfälle | Implementiert | `T0825cChatbot_Ui` |
| CB-08 | Offene Fragen sammeln, aus der fertigen Seite einlesen, als Wissenstext beantworten | Implementiert | `T0825cChatbot_Ui` |
| CB-09 | Übergabe an einen Menschen per E-Mail mit Gesprächsverlauf, Telefon oder Webseite | Implementiert | `reports/T-0825c/logs/chatbot-browser.txt` |
| CB-10 | Webseite als eine Datei, ohne Internet, mit Hinweis auf den Bot | Implementiert | `reports/T-0825c/logs/chatbot-browser.txt` |
| CB-11 | Einbau als Fenster für eigene Webseiten, vom Stil der Seite getrennt | Implementiert | `reports/T-0825c/logs/chatbot-browser.txt` |
| CB-12 | Studio und fertiger Bot führen dieselben Gespräche | Implementiert | `T0825cChatbotTests` |
| CB-13 | Lokale KI legt Fragen nach Ja an, Claude baut mit; Kontakt, Besucherfragen und Einlesen nur die Person | Implementiert | `T0825cChatbot_Ui` |
| CB-14 | WhatsApp, Telegram, Sprache, Anbindung an andere Programme | Geplant | `–` |

0 von 14 Funktionen getestet.
