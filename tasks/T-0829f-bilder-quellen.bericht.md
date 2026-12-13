# T-0829f: „Bilder mit KI“ und „Recherche mit Quellen“ als Arbeitsflächen

Zweig `claude/T-0829f-bilder-quellen`, ausgehend von `claude/T-0829a2-fix`. Clean-Room: nur das Bedienkonzept von Fooocus und Zotero, kein fremder Code, keine fremden Symbole oder Texte, keine neuen Pakete.

## Bilder mit KI (STUDIO-IMAGEAI-01)

Links der Verlauf, in der Mitte das große Bild mit Aktionen und Beschreibung, rechts die Einstellungen (Erweitert eingeklappt) und alle Angaben zum gezeigten Bild.

| Bisherige Funktion | Jetzt |
|---|---|
| Bilder malen, Abbrechen | Knopf unter der Beschreibung, Menü „Malen“, Strg+Eingabetaste |
| Bild-KI einrichten, Hinweis wenn etwas fehlt | in der Bildfläche, am Dokumentkopf und im Menü |
| Stil, Format, Varianten 1 bis 4, Startwert, „Nicht im Bild“ | rechts; Stil und Format zusätzlich im Menü |
| Hinweis „läuft ohne Grafikkarte“, Weiterlaufen lassen | unverändert, beim Lauf |
| Lizenzhinweis, Regeln zu Personen und Marken | unverändert |
| Galerie | Verlauf links |
| Export PNG und ZIP mit Nachweisen | unverändert; PNG nimmt das gezeigte Bild statt des neuesten |
| Sperre für unzulässige Beschreibungen | unverändert, gilt auch beim Weiterarbeiten, bei Varianten und beim Wiederholen |
| kie.ai-Leiste (eigenes Konto) | nicht verändert |

Neu: Einstellungen je Bild aus dem Nachweis, Varianten, noch einmal mit gleichem Startwert, Einstellungen übernehmen, weiterarbeiten an einem Bild, groß ansehen, in den Papierkorb legen, Fortschritt aus den Schrittangaben von sd-cli, fehlende Dateien benennen und aus der Liste nehmen. Ein Lauf gehört zu seinem Dokument und endet, wenn es geschlossen wird.

## Recherche mit Quellen (STUDIO-CITE-01)

Links Sammlungen, „Zu prüfen“ und Schlagwörter, in der Mitte die sortier- und durchsuchbare Liste, das Literaturverzeichnis oder alle Zitate, rechts Angaben, Zitate, Notizen und Anhänge.

| Bisherige Funktion | Jetzt |
|---|---|
| Buch, Artikel, Webseite anlegen | „Neue Quelle“ und Menü; Buchbeitrag kam dazu |
| Aus „Sicher recherchieren“, DOI, BibTeX/RIS einlesen | „Neue Quelle“, DOI-Feld, Menü „Quelle“ |
| Angaben bearbeiten, Quelle entfernen | Reiter „Angaben“ |
| APA 7, Harvard, DIN ISO 690 | Auswahl über der Liste, Menü „Stil“ |
| Zitate mit Seite und Notiz, löschen | Reiter „Zitate“ |
| Aussage prüfen mit Claude, Claude-Befehl | Reiter „Zitate“, Menü |
| Fehlende Angaben, Doppelte | an der Zeile, links unter „Zu prüfen“, rechts mit „Zusammenführen“ |
| Vorschau und Verzeichnis | rechts oben und als Ansicht der Mitte |
| Export Markdown, Text, BibTeX, RIS, CSL-JSON | unverändert fünf Wege |

Neu: Sammlungen, Schlagwörter, Notizen, Anhänge (nur Verweise), Sortieren und Suchen, Beleg kopieren, Zusammenführen, Herkunft je Quelle. Angaben der KI gelten als ungeprüft, bis die Person sie bestätigt; ungekennzeichnete KI-Angaben werden abgelehnt. DOI-Abruf nur nach Klick und über den vorhandenen geschützten Abrufweg. Links öffnen nur mit http und https. Die Leser für BibTeX und RIS haben Längen- und Tiefengrenzen.

## Sicherheit: was eine KI in beiden Programmen darf

Zwei Befunde aus der Sicherheitsprüfung sind behoben, jeweils mit Tests, die vorher rot waren (`T0829fKiWege_Ui`, 7 Tests; `Ki_Regel_Herkunft_und_Notizen` im Kern). Die Tests gehen über die Werkzeuge der Claude-Brücke; die Zustimmung ist dabei immer „ja“.

1. **Entwürfe und Herkunft.** `drafts` ist für die KI ganz gesperrt: Feld, Teilstück, Textfeld, Löschen, umbenannter Schlüssel, ganzes Dokument. Bei der Suche nach weiteren Lücken fielen auf: erfundene Herkunft mit angehängtem „KI“ wurde angenommen, und Notizen der Person ließen sich unbemerkt ersetzen. Jetzt muss die Herkunft einer KI-Angabe mit „KI“ beginnen oder die unveränderte alte Herkunft fortsetzen; an Notizen darf die KI nur gekennzeichnet anhängen. Bearbeiten und Zusammenführen erhalten die KI-Herkunft.
2. **Anhang öffnen.** Die Aktion selbst lehnt im KI-Schritt ab. Dateipfade trägt die KI nirgends ein.

| Weg | Regel | Grund |
|---|---|---|
| Anhang öffnen, anhängen, entfernen | nur Person | sonst käme die KI an Inhalte beliebiger Dateien |
| BibTeX/RIS einlesen | nur Person | liest eine Datei vom Rechner |
| DOI abrufen, Adresse im Lesemodus öffnen | nur Person | Netz nur nach Klick; Adresse oder DOI kann von der KI stammen und Daten nach außen tragen |
| ISBN-Abruf, Webseite als Quelle abrufen | gibt es nicht | – |
| „Habe ich geprüft“ | nur Person | sonst bestätigt die KI sich selbst |
| „Mit Claude prüfen“ | nur Person | schickt einen Auftrag im Namen der Person |
| Aus „Sicher recherchieren“ übernehmen | frei | nur Seiten, die in dieser Sitzung schon gelesen wurden; kein Netz |
| Stil, Sammlungen, Schlagwörter, Ansicht | frei | nur Ordnung, keine Quellenangabe, rückgängig machbar |
| Export durch Claude (beide Programme) | frei, nur im Projektordner | nie außerhalb, nie über eine vorhandene Datei |
| Bilder malen, Varianten, noch einmal | frei | nur lokal, kostenlos, abbrechbar; die Sperre für Inhalte gilt auch hier |
| An einem Bild weiterarbeiten (Bild als Vorlage) | nur Person | die Person bestimmt das Ausgangsbild; fremde Dateien als Vorlage gibt es nicht |
| „Weiterlaufen lassen“ ohne Grafikkarte | nur Person | der Hinweis ist an sie gerichtet |
| Bild in den Papierkorb | mit Zustimmung | wirkt auf der Platte |
| Groß ansehen, Bild-KI einrichten | frei | zeigt ein eigenes Bild bzw. öffnet nur die Seite; Laden bleibt dort zustimmungspflichtig. Nicht eigens über den KI-Weg getestet |
| „Ordner zeigen“ | gibt es nicht | – |

Verlauf der Bilder: Modell, Startwert und Herkunft stehen im Nachweis neben dem Bild, nicht im Dokument; über die Brücke sind sie nicht änderbar. Die KI kann im Verlauf nichts ergänzen, tauschen oder entfernen, außer Einträgen, deren Datei fehlt. Dabei behoben: Ließ Claude malen, wurde der fertige Eintrag wieder zurückgenommen, und nach „In den Papierkorb“ blieb ein leerer Eintrag. Die lokale KI probiert Befehle in einer Vorschau aus und kann dort keinen Malauftrag mehr starten.

Grenze: Der Schutz gilt für Wege durch Trendo. Wer Dateien im Datenordner von außen ändert, ändert auch den Nachweis; er ist nicht signiert.

## Beim Testen gefundene und behobene Fehler

- Getippter Text ging verloren, wenn ein fertiges Bild die Seite neu aufbaute.
- GNOME: Anzahl in der gewählten Sammlung hatte nur 4,2 : 1 Kontrast.
- „Doppelte zeigen“ wechselte die gewählte Quelle, obwohl sie selbst doppelt war.
- Gesperrte Formatknöpfe sahen beim Weiterarbeiten nicht gesperrt aus.
- „In den Papierkorb legen“ fehlte in der Liste der Knöpfe, die Claude nur mit Zustimmung drücken darf.

## Tests

Kein Volltest, nur gezielte Läufe, nacheinander:

| Lauf | Ergebnis |
|---|---|
| Endstand, Kern (T0829, Zitate, Kreativ, KI-Regeln, Plattenwächter, Kataloge, Datenschutz …) | 962 bestanden, 2 übersprungen, 0 rot |
| Endstand, App im Standardmodus ohne `TRENDO_TEST_BILDER` (alle T0829, beide Programme, Claude-Brücke, Zustimmung, KI-Wächter, Export) | 377 bestanden, 5 übersprungen, 0 rot |
| Endstand, T0829f mit gezeichneten Bildern | 51 bestanden, 0 rot |
| Stand vor der Sicherheitsarbeit, App mit breiterem Filter (zusätzlich Menüleiste, Barrierefreiheit, Bedienstufen, Design) | 320 bestanden, 5 übersprungen, 0 rot |

Übersprungen sind vorhandene Echtläufe, die eine eigene Freigabe per Umgebungsvariable oder fehlende Werkzeuge brauchen; keiner davon ist neu.

Angesehen (gezeichnet): beide Programme leer, gefüllt und klein (1180 × 760), dazu ohne Bild-KI, Weiterarbeiten, Zitate, Notizen, Verzeichnis, alle Zitate und die gestapelte schmale Anordnung. Alle Ansichten werden in Trendo dunkel und hell, Windows hell, Mac hell und GNOME dunkel gezeichnet und automatisch auf Namen und Kontrast geprüft; mit eigenen Augen angesehen ist eine Auswahl davon, jeder Stil mindestens einmal. Alle Aufnahmen sind ohne Menüband.

## Offen und nicht geprüft

- Kein Lauf mit echtem Bildmodell. Die Tests nutzen einen Ersatz für sd-cli; der Fortschrittsleser ist zusätzlich gegen eine echte frühere Ausgabe geprüft (`reports/T-0790/bild-ki-lauf.log`).
- „Weiterarbeiten“ übergibt das Ausgangsbild mit `-r`. Das steht so in der Anleitung von stable-diffusion.cpp für FLUX.2, wurde aber nicht echt ausprobiert. Es gibt keinen Stärke-Regler und keine fremden Ausgangsbilder.
- Bilder mit KI: Übermalen, Erweitern, lokales Hochskalieren, Posensteuerung und Zusatzstile fehlen weiterhin.
- Quellen: ISBN-Abruf, Speichern aus dem Browser, weitere Zitierstile, Volltextsuche in Anhängen, Zitieren in „Trendo Text“ und Abgleich zwischen Geräten fehlen weiterhin.
- DOI-Abruf: Meine Tests nutzen Ersatzantworten. Ein schon vorhandener Test fragt Crossref wirklich ab, wenn Internet da ist; er lief mit und war grün. Prüfen mit Claude nicht mit echtem Zugang getestet.
- Wird eine Bilddatei außerhalb von Trendo unter gleichem Namen ersetzt, zeigt der Verlauf bis zum Neustart die alte Vorschau.
- In den Stilen Mac und GNOME zeigt die Hülle zusätzliche Programmmenüs nicht; die Befehle daraus gibt es auch als Knopf.
- Tippt die Person genau in den Millisekunden, in denen ein KI-Schritt läuft und abgelehnt wird, nimmt der gemeinsame Wächter auch diese Eingabe zurück. Das gilt für alle Programme mit KI-Prüfung und ist hier nicht geändert.
- Nach einem Claude-Klick ohne Wirkung zeigt die Hülle trotzdem „Claude hat … geändert“. Auch das ist gemeinsames Verhalten, nicht geändert.
- Öffnungszeit nicht einzeln gemessen. Volltest nicht ausgeführt. `docs/programme` entsteht aus dem Volltest und zeigt deshalb noch den alten Stand.

## ENTWICKLUNGSBERICHT

- Projekt: Trendo OS · Sprachen: C# (.NET 10, Avalonia 12)
- Rust eingesetzt: NEIN. Grund: Oberfläche und Textverarbeitung ohne messbaren Engpass; die Rechenzeit liegt im vorhandenen Bildprogramm.
- Tests: siehe oben · Gemessene Verbesserungen: keine Leistungsmessung
- Offene Probleme: siehe „Offen und nicht geprüft“
