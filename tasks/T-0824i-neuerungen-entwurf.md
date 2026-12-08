## 0.9.141 (Entwurf)

Sieben neue Studios unter „3D & Spiele“: Pixel-Spiele, Mods für eigene Spiele, Materialien & Texturen, Figuren & Animation, Architektur-Rundgang, Spiel-Sound & Musik und Brettspiele entwerfen.

**Pixel-Spiele**
Zeichne Figuren, male Level und stell Regeln aus Wenn und Dann zusammen. Vier Vorlagen helfen beim Start. Du spielst sofort im Studio. „Ist es schaffbar?“ sucht einen Weg zum Ziel und spielt ihn dir vor. Jedes Spiel hat Ton für Sprung, Sammeln, Treffer, Schuss, besiegte Gegner, nächstes Level, Sieg und Niederlage. Unter „Klänge“ nimmst du andere Klänge aus „Spiel-Sound & Musik“ oder aus einem Klangpaket. Die Taste M schaltet den Ton aus und an. Weitergeben kannst du das Spiel als eine HTML-Datei, die ohne Internet läuft, oder als Godot-Projekt.

**Mods für eigene Spiele**
Verändere eigene Spiele, ohne das Original anzufassen: Werte, Figuren, Level und Bilder. Trendo zeigt, was anders ist, ordnet mehrere Mods und meldet, wenn sich zwei überschneiden. Du spielst mit Mods zur Probe und gibst sie als Paket oder als fertiges Spiel weiter.

**Materialien & Texturen**
Baue Oberflächen wie Fliesen, Holz oder Metall aus Schichten oder mach aus einem eigenen Foto eine nahtlose Kachel. Trendo rechnet alle Karten aus und prüft, ob die Kanten passen. Ein fotoreales Bild kommt aus Blender. Export für Blender, Unreal und Godot, als Bilder oder GLB.

**Figuren & Animation**
Lade eine Figur mit Skelett oder nimm die Beispielfigur. Stehen, Gehen, Laufen, Sitzen und Springen rechnet Trendo passend zu ihrer Größe. Posen stellst du mit Griffen ein, die Gelenke bleiben dabei in ihren Grenzen. Bewegungen aus BVH- und GLB-Dateien lassen sich übertragen, auch von Skeletten mit schrägen Armen. Nach dem Einlesen gibst du bei Figuren und Bewegungen an, ob sie von Mixamo kommen. Ohne diese Angabe gibt Trendo sie nicht aus.

**Architektur-Rundgang**
Geh durch deinen Grundriss aus „Wohnung planen“, öffne Türen und sieh, wie die Sonne an einem bestimmten Tag hineinscheint. Kamerapunkte werden zu Bildern oder zu einem Video aus Blender. Den Rundgang gibst du als HTML-Datei weiter, die ohne Internet läuft. Vorher fragt Trendo, ob Titel, Ort und die Namen der Räume mit hinein sollen. Haben die Geschosse verschiedene Nordrichtungen, wählst du eine für das ganze Haus. Dein Grundriss bleibt unverändert.

**Spiel-Sound & Musik**
Erzeuge Klänge für Spiele mit Reglern und baue Musik, die sich der Spiellage anpasst. Im Probelauf hörst du, wie beides zusammenspielt. Eigene Aufnahmen brauchen eine Lizenzangabe, sonst gibt es keinen Export. Verlässt du die Seite, endet die Aufnahme und liegt als Klang im Dokument. Das Klangpaket liest auch „Pixel-Spiele“.

**Brettspiele entwerfen**
Zeichne den Spielplan in Millimetern, erstelle Karten aus einer Tabelle und schreib das Regelheft. Trendo rechnet Würfel- und Kartenchancen aus, spielt viele Partien durch und lässt dich am PC testen. Druckbögen kommen als PDF mit Schnittmarken, Spielfiguren als Datei für den 3D-Drucker.

**Kleine Verbesserungen**
- Heizung & Energie: Stehen für ein Jahr schon Gradtage da, zeigt Trendo alten und neuen Wert und fragt, bevor es sie ersetzt.
- Heimautomation: Steht eine Angabe in einer YAML-Datei doppelt, sagt Trendo, bei welchem Ablauf. Die übrigen Abläufe kommen trotzdem an.
- Mikrocontroller: Trendo erkennt WLAN-Zugangsdaten jetzt auch in Listen mit mehreren Netzen.
- Mikrocontroller: Auf Uno und Nano warnt Trendo, wenn der Summer (tone) eine dimmbare LED an D3 oder D11 stört, und schlägt andere Pins vor.
- Hinweistexte in leeren Eingabefeldern sind in allen Programmen besser lesbar.
- Der Stuhl aus „Wohnung planen“ ist neu gebaut, mit durchgehenden Pfosten und Sitzkissen.
- Mikrocontroller: Was du kurz vor dem Schließen tippst, bleibt erhalten.
- Mikrocontroller: Beim Aufräumen des eigenen Arbeitsordners folgt Trendo keinen Verknüpfungen.

**KI in den neuen Studios**
Auf Wunsch legt die KI eine Regel, eine Schicht, eine Bewegung, einen Kamerapunkt, ein Klang-Ereignis oder eine Kartenserie an oder ändert einen Wert in einem Mod. Du siehst zuerst die Vorschau, entscheidest und kannst es rückgängig machen. Claude arbeitet in diesen Studios auch ohne Vorschau: anlegen, ändern, speichern und exportieren, außer beim Rundgang. Auch das nimmst du mit „Rückgängig“ zurück. Eine vorhandene Datei, die nicht Claude oder das automatische Speichern angelegt hat, ersetzt Claude nur mit deinem Ja. Herkunft, Lizenzen, das Einlesen von Dateien und das Mikrofon bleiben bei dir. Beim Rundgang fragt Trendo, bevor Claude die Seite lesen darf, weil dort Wohnung und Standort stehen.

**Ehrlich**
- Controller sind eingebaut, aber nicht mit einem echten Gerät geprüft.
- Musik und Dauerklänge übernimmt „Pixel-Spiele“ nicht. Ein Klang ist dort höchstens drei Sekunden lang, längere werden gekürzt. Den Ton haben wir in Tests gemessen, aber nicht über Lautsprecher angehört.
- „Kein Weg gefunden“ heißt nicht sicher, dass ein Level unlösbar ist.
- Mods gehen für Pixel-Spiele und Browserspiele aus „Spiele bauen“, nicht für Unreal, Unity oder fremde Spiele.
- Bei Materialien aus Fotos sind Höhe und Rauheit geschätzt.
- Deine Figur braucht ein Skelett, Trendo baut keins ein. FBX- und DAE-Dateien sind nur mit Ersatz geprüft. Figuren und Bewegungen von Mixamo gibst du nur im fertigen Spiel weiter, Trendo exportiert sie nicht einzeln. Bei umbenannten Dateien verlässt sich Trendo auf deine Angabe.
- Die Ansichten im Studio und der Rundgang im Browser haben vereinfachtes Licht. Fotoreal rechnet Blender; die Beispielfigur wirkt auch dort nicht ganz echt.
- Die Dateien für Godot haben wir in Godot 4.7.2 geöffnet. Die für Unreal sind noch nicht in Unreal geprüft.
- Druckbögen sind am PDF gemessen, aber noch nicht ausgedruckt. 3D-Teile sind noch nicht gedruckt.
- Die Simulation beim Brettspiel trifft keine Entscheidungen wie echte Spielende.
- Aufträge mit weniger als acht Wörtern beantwortet die KI meist mit einer Rückfrage.
- Trendo erkennt Zugangsdaten im Programmtext an Mustern, das ist nie vollständig. Sieh den Text vor dem Weitergeben selbst durch.
