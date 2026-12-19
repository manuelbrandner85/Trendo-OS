# Garten planen – Testergebnisse

Studio: Garten planen (STUDIO-GARDEN-01) · Bereich: Technik & Fachgebiete · Seite: `garten-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 17 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0823c (STUDIO-GARDEN-01, STUDIO-RENOVATE-01) ECHT: lokale KI (Ollama) legt ein Beet und einen Raum an (nur mit TRENDO_T0823C_ECHT) | übersprungen |
| T-0823c KI: „beet.anlegen“ und „raum.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ ein Schritt, Rückgängig; Notizen gehen nicht an die KI | ✓ bestanden |
| T-0823c KiCheck: Die KI darf nur neue Beete und neue Räume ohne Preise anlegen; Änderungen an Vorhandenem werden abgelehnt, Notizen und eigene Aufgaben fehlen in der KI-Sicht | ✓ bestanden |
| T-0823c STUDIO-GARDEN-01 Adapter: 150 Möhren im Beet 1,2 × 3 m mit Quelle; unbekannte Pflanze wird abgelehnt | ✓ bestanden |
| T-0823c STUDIO-GARDEN-01 Dateien: Beispiel → PDF, SVG, ICS (ical.net) und CSV; Pflanzenliste einlesen, Aufgabe abhaken und anlegen | ✓ bestanden |
| T-0823c STUDIO-GARDEN-01 Menüleiste: Knopfleiste aus → Beet anlegen, Pflanze setzen, Folgejahr und alle Ansichten über das Menü | ✓ bestanden |
| T-0823c STUDIO-GARDEN-01 Plan: erster Schritt legt ein Beet an, Maus zieht und vergrößert im 10-cm-Raster, Pfeiltaste und Entf wirken, je ein Rückgängig-Schritt; falsche Eingabe ändert nichts | ✓ bestanden |
| T-0823c STUDIO-RENOVATE-01 Menüleiste: Knopfleiste aus → Raum anlegen, jede Arbeit, Einkaufsliste und Ablauf über das Menü | ✓ bestanden |
| T-0823c STUDIO-RENOVATE-01 Raumblatt: 5 × 4 × 2,5 m mit Tür zeigt 43,22 m² Wand; Farbe 13,58 Liter → Packungen, eigener Preis, Kosten; falsche Eingabe und unmögliche Öffnung ändern nichts | ✓ bestanden |
| T-0823c STUDIO-RENOVATE-01 Übernahme und Dateien: Räume aus „Wohnung planen“ (Grundriss bleibt gleich), CSV einlesen, PDF, zwei CSV und Verlegeplan-SVG; unpassende Rolle zeigt eine Meldung statt Absturz | ✓ bestanden |
| T-0823i Terminbuchung: Claude sieht die Tage mit Namen und kann einen anderen Tag wählen | ✓ bestanden |
| T-0823i: Auch mit Zustimmung liest und füllt Claude keine Zugangsdaten – Token der Heimautomation, WLAN-Passwort des Mikrocontrollers | ✓ bestanden |
| T-0823i: Heimautomation, Heizung, Netzplan und Mikrocontroller sind private Seiten – ohne Zustimmung gibt die Claude-Brücke weder Adressen noch Gerätenamen heraus | ✓ bestanden |
| T-0823i: alle sieben Technik-Studios sind Hüllen-Programme (also in T-0822 „alle Hüllen-Programme“ enthalten); ab Werk ist kein Befehl der Knopfleiste sichtbar, jeder steht im Menü | ✓ bestanden |
| T-0823k 25: Die Fruchtfolge nennt, wie die Anbaupause zählt; die Pflanzenliste markiert Termine, die man prüfen soll | ✓ bestanden |
| T-0823k 25: Zuckermelone einsetzen erklärt, warum nichts passt; kleinerer Abstand am Streifen hilft, leeres Feld setzt ihn zurück | ✓ bestanden |
| T-0823k 29: Garten und Renovieren lesen nur CSV oder TXT bis 2 MB ein | ✓ bestanden |
| T-0823k 30: Gewählte Pflanze in der Liste hat Kontrast ab 4,5:1, beide Zeilen, auch mit Fokus und beim Überfahren | ✓ bestanden |
