# Heizung & Energie – Testergebnisse

Studio: Heizung & Energie (STUDIO-HEATING-01) · Bereich: Technik & Fachgebiete · Seite: `heizung-programm` · Stand: 0.9.140 (Stand 96e590f)

Lauf: `app1.trx, app2.trx, core.trx`

Bestanden 16 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0823a Claude-Weg: Claude klickt „Ja, ausführen“ über die echte Brücke – Karte nennt die Wirkung, weder „Nein“ noch „Ja“ schaltet ein Gerät; „Geräte lesen“ lehnt die Brücke ab | ✓ bestanden |
| T-0823a ECHT: lokale KI (Ollama) in allen drei Studios – nur mit TRENDO_T0823A_ECHT | übersprungen |
| T-0823a HeimNetz HTTP (127.0.0.1): liest /api/states, schaltet über /api/services, 401 mit klarem Satz, Weiterleitung wird nicht gefolgt (Token bleibt hier) | ✓ bestanden |
| T-0823a HeimNetz MQTT (Broker im Test, 127.0.0.1): liest den gemerkten Wert des Themas und sendet ON an das Schalt-Thema | ✓ bestanden |
| T-0823a Heimautomation Probetag: Alltagswörter für den Zustand passen zur Geräteart (auf, zu, offen, an, aus) | ✓ bestanden |
| T-0823a Heimautomation Verbindung: Lesen aktualisiert, Schalten nur nach Vorschau und Ja; Token steht weder im Dokument noch im Export noch im Protokoll und gilt nicht für eine neue Adresse | ✓ bestanden |
| T-0823a Heimautomation: Gerät → Ablauf mit Wenn/Und/Dann → Probelauf → YAML-Export lässt sich wieder einlesen, CSV; kaputte YAML ändert nichts | ✓ bestanden |
| T-0823a Heizung: Raum mit Wand und Fenster → Heizlast; Zähler mit Ständen aus CSV, Gradtage aus CSV; Export PDF und CSV; falsche Eingabe ändert nichts | ✓ bestanden |
| T-0823a Heizung: jede Ansicht des Beispiels zeigt Ergebnis und Quelle; Heizart und Maßnahme anlegen | ✓ bestanden |
| T-0823a KI-Sperre: Während Claude oder die KI bedient, wird nichts gelesen, geschaltet oder eingelesen; die Person selbst kann es danach | ✓ bestanden |
| T-0823a KI: Vorschau ändert nichts, „Ja, behalten“ ist ein Rückgängig-Schritt, Rückgängig stellt alles her; die KI sieht keine privaten Namen und Adressen; unsinnige Antwort ändert nichts | ✓ bestanden |
| T-0823a Menü: Knopfleiste aus – Hauptaktion je Studio läuft über die Menüleiste (Probelauf, Raum hinzufügen, Plan prüfen) | ✓ bestanden |
| T-0823a Netzplan Rechner: 192.168.50.0/24 in /26 zeigt vier Teile, IPv6 geht ebenso, ungültiges Netz ändert nichts; „nach Bedarf“ landet im Adressplan | ✓ bestanden |
| T-0823a Netzplan: Meldung nach dem Einsetzen passt zu jeder Geräteart (kein falsches „ihn“ oder „es“) | ✓ bestanden |
| T-0823a Netzplan: Router und Switch setzen → im Plan mit der Maus verbinden und verschieben → doppelte Adresse wird gemeldet → Import CSV → PDF, SVG, CSV | ✓ bestanden |
| T-0823a Rechte: Kinderprofil liest und schaltet nichts im Haus (Protokoll „rbac.denied“); Heizung und Netzplan sind reine Planung ohne Systemschritt | ✓ bestanden |
| T-0823a STUDIO-HEATING-01 Adapter: Raum überschlagen – Lüften von Hand 20 m² × 2,5 m × 0,5 × 0,34 × 32 K = 272 W; Quellen und Überschlag-Hinweis stehen in der Datei; -60 °C wird abgelehnt | ✓ bestanden |
