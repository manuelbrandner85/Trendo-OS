## 0.9.140 (Entwurf)

Sieben neue Studios unter „Technik & Fachgebiete“: Heimautomation, Heizung & Energie, Netzwerk planen, Mikrocontroller, Werkstatt & Holzbau, Garten planen und Renovieren & Material. In der Terminbuchung wählst du jetzt zuerst den Tag und dann die Zeit.

**Heimautomation**
Lege Räume und Geräte an und baue Abläufe aus Wenn, Und, Dann, zum Beispiel „Licht an bei Bewegung“. Der Probelauf spielt einen gedachten Tag durch und schaltet dabei nichts. Die Abläufe gibst du als Datei an Home Assistant weiter und liest sie von dort wieder ein. Was Trendo dabei nicht versteht, übernimmt es nicht und nennt den Grund. Geräte liest Trendo über Home Assistant oder einen MQTT-Server. Geschaltet wird nur nach Vorschau und deinem Ja, nie durch Claude oder die KI und nicht im Kinderprofil. Passwort und Zugriffstoken speichert Trendo nicht.

**Heizung & Energie**
Trage Räume mit Wänden, Fenstern und Decken ein, Trendo überschlägt die Heizlast und zeigt, welche Heizkörper zu klein sind. Zählerstände vergleichst du mit dem Vorjahr, auch wetterbereinigt. Bei Gas stellst du ein, ob deine Rechnung mit Heizwert oder Brennwert rechnet. Heizarten und Dämmung lassen sich mit deinen eigenen Preisen vergleichen. Unter „Rechenwege“ stehen Formel, Quelle und Stand. Bericht als PDF, Tabellen als CSV.

**Netzwerk planen**
Zeichne Router, Switches und Geräte, ziehe Kabel von Port zu Port und vergib Adressen. Trendo findet doppelte Adressen, belegte Ports, zu lange Strecken (über 100 m, auch durch Patchfelder) und zu wenig Strom über das Netzwerkkabel (PoE). Dazu gibt es eine Materialliste und einen Rechner für Netze, der den Router mitzählt. Export als PDF, Zeichnung (SVG) und CSV.

**Mikrocontroller**
Plane, was an Arduino Uno, Nano, ESP32 oder Pico angeschlossen wird. Trendo schlägt freie Pins vor, warnt vor doppelten Pins, falscher Spannung, zu viel Strom und Servos, die auf Uno und Nano PWM an D9 und D10 abschalten, und schreibt ein Testprogramm. Eine .ino-Datei öffnet sich als neues Dokument. Übersetzen geht mit arduino-cli. Aufs Board kommt das Programm erst nach Vorschau und deinem Ja. Erkannte WLAN-Zugangsdaten nimmt Trendo aus Dokument und Export heraus.

**Werkstatt & Holzbau**
Regal, Tisch oder Kasten nach Maß, mit 3D-Ansicht und Stückliste. Der Zuschnittplan rechnet das Sägeblatt mit, zeigt die Reihenfolge der Schnitte und verbraucht Reststücke zuerst. Dazu Bohrmaße für Dübel und Schrauben und eine Einkaufsliste mit deinen Preisen. Export als PDF, CSV und DXF.

**Garten planen**
Zeichne Beete im Maßstab und setze Pflanzen mit dem passenden Abstand, den du je Pflanzung ändern kannst. Passt etwas nicht ins Beet, sagt Trendo warum. Termine für Aussaat, Auspflanzen und Ernte richten sich nach dem letzten Frost, den du einträgst. Trendo achtet auf gute Nachbarn und Fruchtfolge und rechnet Erde, Mulch und Wasser aus. Die Aufgaben gibst du als Kalenderdatei weiter.

**Renovieren & Material**
Miss Räume aus oder übernimm sie aus „Wohnung planen“. Trendo rechnet Farbe, Tapete, Fliesen, Boden, Putz und Sockelleisten aus, zeichnet Verlegepläne, die Reststücke mitnutzen, wo es passt, und stellt die Einkaufsliste in ganzen Packungen zusammen. Der Ablauf berücksichtigt Trockenzeiten.

**Terminbuchung**
Die Woche zeigt je Tag, wie viele Zeiten frei sind. Ein Klick auf den Tag zeigt seine freien Zeiten. Vorher standen alle freien Zeiten der Woche gleichzeitig da, montags oft 50 und mehr. Jede freie Zeit bleibt buchbar. Mit den Pfeiltasten wanderst du durch Tage und Zeiten, Enter übernimmt. Auch volle Tage lassen sich öffnen und zeigen, was belegt ist.

**Erster Schritt**
In der Terminbuchung und 16 weiteren Programmen steht der Hinweis auf den ersten Schritt jetzt als Streifen über der Seite und verdeckt nichts mehr.

**KI in den neuen Studios**
Auf Wunsch legt die KI einen Ablauf, einen Raum, Netzwerkgeräte, Bauteile, ein Möbel oder ein Beet an. Du siehst zuerst die Vorschau, entscheidest und kannst es rückgängig machen. Bei Heimautomation, Heizung, Netzwerk planen und Mikrocontroller fragt Trendo, bevor Claude die Seite lesen darf.

**Ehrlich**
- Heimautomation ist nur mit Testservern geprüft, nicht mit echten Geräten. Die Abläufe laufen in Home Assistant, nicht dauerhaft in Trendo.
- Die Heizlast ist ein Überschlag und ersetzt keine Berechnung nach Norm. Das Einlesen der Wetterdaten des DWD ist nicht mit einer echten Datei geprüft.
- „Netzwerk planen“ durchsucht dein Netz nicht und richtet keine Geräte ein. Passt ein großer Plan nicht lesbar ins Fenster, zeigt Trendo erst einen Ausschnitt; „Alles zeigen“ verkleinert ihn.
- Das Hochladen auf ein echtes Board ist noch nicht geprüft. Übersetzt wurde nur für Uno und Nano, nicht für ESP32 und Pico. Ein Nano mit altem Bootloader wird nicht unterstützt. arduino-cli lädt Trendo erst nach deinem Ja.
- Trendo erkennt Zugangsdaten im Programmtext an Mustern, das ist nie vollständig. Sieh den Text vor dem Weitergeben selbst durch.
- Die Holzmaße gelten für Möbel und Hobby, nicht für tragende Teile. Türen, Schubladen und Gehrungen gibt es noch nicht.
- Die Pflanzdaten stammen aus US-Quellen, die Samentüte geht vor. Für Feldsalat, Knoblauch, Grünkohl und Rosenkohl hat Trendo keine deutschen Termine, dort steht ein Hinweis. Mischkultur ist Erfahrungswissen. Einen Wetterabruf gibt es nicht.
- Verlegepläne gelten für rechteckige Räume, diagonal verlegte Fliesen sind ein Überschlag. Das Merkblatt des Herstellers geht vor.
- Nennt die KI bei Garten oder Renovieren Maße ab 50, liest Trendo sie als Zentimeter. Schau sie in der Vorschau an.
- Trendo kennt keine Marktpreise und bestellt nichts.
- Strom, Gas, Heizung und tragende Teile gehören in Fachhände.
