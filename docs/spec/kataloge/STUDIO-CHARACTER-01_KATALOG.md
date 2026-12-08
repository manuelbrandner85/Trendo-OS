# STUDIO-CHARACTER-01 – Figuren & Animation: Funktionskatalog

Funktionen nach den Vorbildern (Cascadeur, Mixamo, Rigify – nur Funktionen, Clean-Room; Analyse `docs/claude/vorbilder/figuren-cascadeur.md`), Stand 08.12.2026.
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse (T0824b_Figur = Kern, T0824bDreiD_Ui = Oberfläche).

| Nr | Funktion | Vorbild | Prüfung | Stand | Test |
|---|---|---|---|---|---|
| FG-01 | Figur einlesen: GLB direkt, FBX und DAE über assimp | Mixamo | GLB echt, assimp mit Ersatz, kaputte Dateien abgelehnt | umgesetzt | T0824b_Figur, T0824bDreiD_Ui |
| FG-02 | Skelett erkennen, anzeigen, von Hand zuordnen | Mixamo | Zwei Skelette mit anderen Namen und Achsen | umgesetzt | T0824b_Figur |
| FG-03 | Prüfung: Gelenke, Gewichte, Maßstab, Boden, Lizenz | – | Beispielfigur und veränderte Dateien | umgesetzt | T0824b_Figur |
| FG-04 | Haltung mit Griffen (IK) und Winkeln, Gelenkgrenzen | Cascadeur | Hand trifft das Ziel, Knie beugt nie nach vorn | umgesetzt | T0824b_Figur, T0824bDreiD_Ui |
| FG-05 | Schwerpunkt und Gleichgewicht | Cascadeur | Verschobenes Becken wird ausgeglichen | umgesetzt | T0824b_Figur, T0824bDreiD_Ui |
| FG-06 | Zeitleiste, Schlüsselbilder, Kurven | Cascadeur | Werte an und zwischen den Bildern | umgesetzt | T0824b_Figur, T0824bDreiD_Ui |
| FG-07 | Stehen, Gehen, Laufen, Sitzen, Springen | Mixamo | Füße, Boden, Gelenke, Schleife und Flugzeit gemessen | umgesetzt | T0824b_Figur |
| FG-08 | Ablauf mit Übergängen | Mixamo | Rutschen unter 3 cm | umgesetzt | T0824b_Figur |
| FG-09 | Am Platz oder vorwärts | Mixamo | Weg in der Datei gemessen | umgesetzt | T0824b_Figur |
| FG-10 | BVH- und GLB-Bewegungen übertragen | Mixamo | T-Haltung und Ellbogen bleiben gleich | umgesetzt | T0824b_Figur, T0824bDreiD_Ui |
| FG-11 | In Schlüsselbilder umwandeln, Original bleibt | Cascadeur | Abweichung höchstens 1 cm | umgesetzt | T0824b_Figur, T0824bDreiD_Ui |
| FG-12 | Ausgabe GLB, Blender, Unreal, Godot mit Lizenz; Mixamo-Figuren gesperrt | Mixamo | Dateien wieder gelesen | umgesetzt | T0824b_Figur, T0824bDreiD_Ui |
| FG-13 | Bild im Fotostudio über Blender | – | Ersatz im Test, echter Lauf im Bericht | umgesetzt | T0824bDreiD_Ui |
| FG-14 | KI legt eine Bewegung an (Vorschau, Ja, Rückgängig) | – | Vorhandenes geschützt | umgesetzt | T0824bDreiD_Ui |
