# Figuren & Animation – Testergebnisse

Studio: Figuren & Animation (STUDIO-CHARACTER-01) · Bereich: 3D & Spiele · Seite: `figuren-programm` · Stand: 0.9.141 (Stand 2b4152d)

Lauf: `app.trx, kern.trx`

Bestanden 7 · Fehlgeschlagen 0 · Übersprungen 0 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0824b Figuren KI: Bewegung erst als Vorschau, „Ja, behalten“ = ein Rückgängig-Schritt; Herkunft bleibt unsichtbar; Vorhandenes ist geschützt | ✓ bestanden |
| T-0824b Figuren: BVH und GLB einlesen überträgt, FBX geht über assimp (Ersatz); kaputte Dateien, Mixamo-Ausgabe und fehlende Figur ändern nichts und sagen warum | ✓ bestanden |
| T-0824b Figuren: KI-Sperre und Claude-Brücke – Figur und Bewegung liest nur die Person ein; danach wirkt es | ✓ bestanden |
| T-0824b Figuren: Knopfleiste aus → Menü „Bewegung hinzufügen“, „Bild rechnen“ (Blender-Ersatz) → Bild; Sitzen bringt den Stuhl mit | ✓ bestanden |
| T-0824b Figuren: erster Schritt → Tempo, Ablauf, Schlüsselbilder, Gelenk, Gleichgewicht, Kurve → GLB, Unreal, Godot, Blender (Ersatz); ungültige Werte ändern nichts | ✓ bestanden |
| T-0824b GLB-Bilder: viele große Bilder werden vor dem Entpacken gezählt und abgelehnt | ✓ bestanden |
| T-0824b KI-Sicht: Namen und Kennungen aus fremden Dateien bleiben in allen drei Studios weg, auch nach „Umwandeln“; Rohdaten gehen nicht an Claude | ✓ bestanden |
