# Dateien synchronisieren – Testergebnisse

Studio: Dateien synchronisieren (STUDIO-FILESYNC-01) · Bereich: System & Sicherheit · Seite: `abgleich-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 17 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0821c (STUDIO-FILESYNC-01, STUDIO-BACKUP-01) ECHT: lokale KI (Ollama) – Filter vorschlagen und Sicherungsauftrag anlegen in den offenen Dokumenten (nur mit TRENDO_T0821C_ECHT) | übersprungen |
| T-0821c E2E Claude Abgleich: „Ja, synchronisieren“ (fs-run-yes) – Karte nennt Wirkung und Ordnerpaar; Nein: beide Ordner byte-gleich; auch nach Ja auf der Karte lehnt der Knopf während des KI-Schritts ab (ki.denied); die Person selbst führt genau den Plan aus | ✓ bestanden |
| T-0821c Lehre Kinderprofil: nur freigegebene Ordner – fremder Ordner für links/rechts, Quelle, Ziel oder Stand wird abgelehnt (rbac.denied); ein Paar, dessen Ordner nicht (mehr) freigegeben ist, wird nicht verglichen | ✓ bestanden |
| T-0821c STUDIO-FILESYNC-01 Abgleich (UI): erster Schritt wählt links, „Ordner …“ rechts (Umlaute, Pfad über 260 Zeichen) → Vergleichen ändert nichts → Richtung per Klick und Rechtsklick → Plan → „Ja, synchronisieren“ → kopiert, Altes im Papierkorb, Protokoll, CSV und Profil als echte Dateien | ✓ bestanden |
| T-0821c STUDIO-FILESYNC-01 Abgleich KI: „filter.vorschlagen“ – Vorschau ändert nichts, „Ja, behalten“ ergänzt nur Ausschlussmuster (EIN Rückgängig-Schritt); Laufwerkspfad und Ordner-Änderung werden abgelehnt (KI ersetzt) | ✓ bestanden |
| T-0821c STUDIO-FILESYNC-01 Abgleich Rechte: Kinderprofil darf vergleichen und den Plan sehen, „Ja, synchronisieren“ ist gesperrt; der Aufruf wird vom Rechte-Kern abgelehnt (rbac.denied), keine Datei ändert sich | ✓ bestanden |
| T-0821c STUDIO-FILESYNC-01 Adapter: Abgleich-Profil (JSON) außerhalb des Studios – ohne Ordner, prüft Art und Muster, lässt sich im Studio wieder einlesen; gleicht nichts ab | ✓ bestanden |
| T-0821c STUDIO-FILESYNC-01 Fremdformat: Vorschau und Protokoll als CSV – ein fremder strenger Parser (TextFieldParser) liest gleich viele Spalten je Zeile, Semikolon und Anführungszeichen im Namen bleiben erhalten, Formeln entschärft | ✓ bestanden |
| T-0821k K4: Abgleich – „1 Stunde ignorieren“ bleibt beim Ordnerwählen aus (NTFS) und geht nur an, wenn eine Seite FAT/exFAT ist | ✓ bestanden |
| T-0821k K8 Dateien synchronisieren: Knopfleiste aus → Menü „Vergleichen“ zeigt die Vorschau und ändert nichts | ✓ bestanden |
| T-0821k W2: Abgleich – ein Ordner links ist nicht lesbar: kein Löschvorschlag rechts, sichtbarer Hinweis „nicht lesbar – übersprungen“, Ausführen lässt rechts alles stehen | ✓ bestanden |
| T-0821k W3: Speicher, Fernzugriff, Abgleich und Datensicherung – die KI-Sicht enthält keinen echten Benutzerordner (auch nicht über die Claude-Brücke); die Seiten sind sensibel wie Autostart und Protokolle | ✓ bestanden |
| T-0821k2 (4): Abgleich in „Einfach“ – Aktions-Knopf zeigt „nichts tun“ ohne Restzeichen, die Spalte „Warum“ bricht um statt abzuschneiden | ✓ bestanden |
| T-0825d 2 (UI, Claude): verschobene Datei steht im Plan als „von … nach …“; nach dem Ja nur verschoben; „Verschieben zurücknehmen“ (fs-um-yes): Karte nennt die Wirkung, Nein und KI-Ja ändern nichts, die Person selbst bringt die Datei an den alten Ort | ✓ bestanden |
| T-0825d 4: lange Meldung nutzt den freien Platz des Programmkopfs – neben den Menüs, wenn die Dokumentzeile voll ist; nichts ragt hinaus, der Kopf wird nicht höher; voller Text beim Zeigen und per Tabulator, Esc schließt | ✓ bestanden |
| T-0825i 7: Lange Meldung im Windows-, Mac- und GNOME-Stil: neben den Menüs, in der Statusleiste oder in der Kopfleiste; nichts überdeckt sich, nichts wird höher | ✓ bestanden |
| T-0825k B14/B12 Abgleich: „Verschieben zurücknehmen“ läuft im Hintergrund; nach Abbrechen bleibt der Rest zurücknehmbar; die Meldung warnt vor dem nächsten Abgleich | ✓ bestanden |
| T-0825k B6: Im kleinen Fenster mit Knopfleiste ist die Meldung ganz zu lesen, kein Menü weicht, nichts überdeckt sich | ✓ bestanden |
