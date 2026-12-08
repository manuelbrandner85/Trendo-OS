# Materialien & Texturen – Testplan

Studio: Materialien & Texturen (STUDIO-MATERIAL-01) · Bereich: 3D & Spiele · Seite: `material-programm` · Stand: 0.9.141 (Stand 2b4152d)

6 Tests sprechen dieses Programm an.

- T-0824b Blender: Fehler und Abbruch setzen den Lauf zurück, es bleibt kein Bild; ohne Blender steht genau ein nächster Schritt da
- T-0824b Materialien KI: Schicht erst als Vorschau, „Ja, behalten“ = ein Rückgängig-Schritt; Herkunft bleibt unsichtbar; Vorhandenes ist geschützt
- T-0824b Materialien: Foto einlesen lässt Schichten stehen, Ecken per Feld, unmögliche Ecken und kaputte, riesige oder falsche Dateien ändern nichts
- T-0824b Materialien: KI-Sperre und Claude-Brücke – Foto, Karten und Modell liest nur die Person ein; danach wirkt es
- T-0824b Materialien: Knopfleiste aus → Menü „Schicht hinzufügen“, „Fotoreal rechnen“ (Blender-Ersatz) → Bild
- T-0824b Materialien: erster Schritt → Farbe, Maß, Schmutz → ungültige Eingabe ändert nichts → PNG, GLB, Unreal, Godot, Blender (Ersatz) → Kartensatz wieder einlesen
