# Chatbots bauen – Testplan

Studio: Chatbots bauen (STUDIO-CHATBOT-01) · Bereich: Entwickeln · Seite: `chatbot-programm` · Stand: 0.9.142 (Stand 51ca3f0)

11 Tests sprechen dieses Programm an.

- T-0825c Chatbot Gegenprobe: Notiz, Kontakt, Besucherfragen, Merken und Einlesen bleiben für Claude gesperrt
- T-0825c Chatbot: Claude legt über die echte Brücke einen Schritt an, ändert ihn, speichert und exportiert
- T-0825c Chatbot: Die KI-Sicht zeigt weder Kontakt noch eingelesene Texte; die Seite exportiert dann nur die Person
- T-0825c Chatbot: Die lokale KI legt eine Frage erst nach Ja an, Vorhandenes bleibt, Notizen gehen nicht an die KI
- T-0825c Chatbot: Testgespräch, offene Frage, Testfall, Wissen einlesen; alle Exporte entstehen
- T-0825c Chatbot: Über die Menüleiste anlegen, verbinden und bearbeiten; die Tastatur bedient den Plan; falsche Eingaben ändern nichts
- T-0825c ECHT: lokale KI in „Chatbots bauen“
- T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich
- T-0825k C2: Die Arbeitsfläche reicht bis zur Statuszeile unten im Fenster, in jeder Größe; die Seite selbst rollt nicht
- T-0825k C3: Beim Öffnen ist der ganze Plan zu sehen
- T-0825k C4: Kein Platzhalter wiederholt die Beschriftung über dem Feld
