# Dateien synchronisieren – Testplan

Studio: Dateien synchronisieren (STUDIO-FILESYNC-01) · Bereich: System & Sicherheit · Seite: `abgleich-programm` · Stand: 0.9.139

8 Tests sprechen dieses Programm an.

- T-0821c (STUDIO-FILESYNC-01, STUDIO-BACKUP-01) ECHT: lokale KI (Ollama) – Filter vorschlagen und Sicherungsauftrag anlegen in den offenen Dokumenten (nur mit TRENDO_T0821C_ECHT)
- T-0821c E2E Claude Abgleich: „Ja, synchronisieren“ (fs-run-yes) – Karte nennt Wirkung und Ordnerpaar; Nein: beide Ordner byte-gleich; auch nach Ja auf der Karte lehnt der Knopf während des KI-Schritts ab (ki.denied); die Person selbst führt genau den Plan aus
- T-0821c Lehre Kinderprofil: nur freigegebene Ordner – fremder Ordner für links/rechts, Quelle, Ziel oder Stand wird abgelehnt (rbac.denied); ein Paar, dessen Ordner nicht (mehr) freigegeben ist, wird nicht verglichen
- T-0821c STUDIO-FILESYNC-01 Abgleich (UI): erster Schritt wählt links, „Ordner …“ rechts (Umlaute, Pfad über 260 Zeichen) → Vergleichen ändert nichts → Richtung per Klick und Rechtsklick → Plan → „Ja, synchronisieren“ → kopiert, Altes im Papierkorb, Protokoll, CSV und Profil als echte Dateien
- T-0821c STUDIO-FILESYNC-01 Abgleich KI: „filter.vorschlagen“ – Vorschau ändert nichts, „Ja, behalten“ ergänzt nur Ausschlussmuster (EIN Rückgängig-Schritt); Laufwerkspfad und Ordner-Änderung werden abgelehnt (KI ersetzt)
- T-0821c STUDIO-FILESYNC-01 Abgleich Rechte: Kinderprofil darf vergleichen und den Plan sehen, „Ja, synchronisieren“ ist gesperrt; der Aufruf wird vom Rechte-Kern abgelehnt (rbac.denied), keine Datei ändert sich
- T-0821c STUDIO-FILESYNC-01 Adapter: Abgleich-Profil (JSON) außerhalb des Studios – ohne Ordner, prüft Art und Muster, lässt sich im Studio wieder einlesen; gleicht nichts ab
- T-0821c STUDIO-FILESYNC-01 Fremdformat: Vorschau und Protokoll als CSV – ein fremder strenger Parser (TextFieldParser) liest gleich viele Spalten je Zeile, Semikolon und Anführungszeichen im Namen bleiben erhalten, Formeln entschärft
