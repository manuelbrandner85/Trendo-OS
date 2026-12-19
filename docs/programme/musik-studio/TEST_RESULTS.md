# Trendo Musik – Testergebnisse

Studio: Trendo Musik (STUDIO-MUSIK-01) · Bereich: Kreativ & Medien · Seite: `musik-studio` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 85 · Fehlgeschlagen 0 · Übersprungen 2 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Abbrechen: voller Grafikspeicher wird gemeldet, hängendes Lied zeigt „Abbrechen“, der Klick stoppt es, nichts landet in der Bibliothek, ehrlicher Hinweis | ✓ bestanden |
| C1/C2/C4: Ist Claude verbunden, geht „Los“ der Studio-Zeile an Claude (Studio bleibt sichtbar, volle Rechte mit Rückfrage bei Wirkung nach außen); der zweite Auftrag läuft in derselben Sitzung; ohne Claude plant Trendo selbst | ✓ bestanden |
| Cover-Werkstatt UI: Karaoke ohne Original meldet freundlich; mit Original trennt es die Spuren und startet das Mitsingen | ✓ bestanden |
| Cover-Werkstatt UI: Lied suchen und wählen, Original untersuchen (Bauplan sichtbar), ohne Text freundlicher Hinweis, Cover mit Tempo/Tonart/Takt, rote Ampel → neuer Versuch näher am Original → grün, Klang 1956 als neue Fassung | ✓ bestanden |
| Einfach-Modus mit Stimme: die Text-KI schreibt den Liedtext (Sprache, Länge, Abschnitte) – an ACE-Step geht dieser Text, nicht „[Instrumental]“, die Länge bleibt | ✓ bestanden |
| Einfach-Modus mit „Instrumental“: kein Text, kein Gesang – ACE-Step bekommt „[Instrumental]“ | ✓ bestanden |
| Einfach-Modus ohne Text-KI: ACE-Step schreibt und singt selbst (sample_query in der Sprache), gesungener Text und echte Länge landen beim Lied | ✓ bestanden |
| Erstellen: Ablaufplan baut das Textgerüst (Texte bleiben), Klang-Referenz geht als Datei an ACE-Step | ✓ bestanden |
| Fortschritt: Prozent aus der Musik-KI im Text und als Balken, steigt nur an; ohne Angabe läuft der Balken unbestimmt | ✓ bestanden |
| G3/G4: Vorschlags-Chips unter der Studio-KI-Zeile setzen den Auftrag ein (starten nichts) und verschwinden beim Tippen; Desktop „Weitermachen“ mit zuletzt benutzten Programmen | ✓ bestanden |
| G9: Seitenleisten in Trendo Musik mit Griff; Breite gemerkt und beim nächsten Öffnen angewandt; Doppelklick klappt ein und zur letzten Breite aus | ✓ bestanden |
| Grafikspeicher-Warteschlange: zweites Lied wartet („noch 1 Auftrag vor dir“), startet erst nach dem ersten; Abbrechen im Warten geht | ✓ bestanden |
| Im Stil von aus dem Web: MusicBrainz und Wikipedia nachschlagen, die KI bekommt die Angaben als Grundlage; ohne Text-KI die Merkmale aus dem Web, mit Quelle | ✓ bestanden |
| K3: Abspielleiste von Trendo Musik zeigt die echte Wellenform des gewählten Lieds; ohne Lied keine Welle | ✓ bestanden |
| KI-Musikvideo A: „Lied verstehen“ trennt den Gesang ab, erkennt Stimmen, Zeilen und Thema und zeigt wer wann singt | ✓ bestanden |
| Lied-Ansicht übersichtlich: Registerkarten Lied, Bearbeiten, Spuren & Mitsingen, Musikvideo – jede zeigt nur ihre Werkzeuge, keine Funktion fehlt | ✓ bestanden |
| M1/M8/M6: Genre-Auswahl (Gruppe, Suche, höchstens drei), Stimme, Tonlage und Instrumente landen als ACE-Step-Begriffe im Auftrag; Tempo-Vorschlag übernehmbar | ✓ bestanden |
| M10 Verlängern: Abschnitt ab dem Ende (30 → 90 s) mit dem Grundmodell, Refrain kommt dazu, neues Lied „– länger“ | ✓ bestanden |
| M10 ohne Grundmodell: Hinweis auf das Grundmodell und „Grundmodell laden“ über das Download-Werkzeug von ACE-Step | ✓ bestanden |
| M2 „Im Stil von“: Stilmerkmale statt Namen – der Name wird entfernt, auch wenn die KI ihn nennt; ohne Text-KI ehrlicher Hinweis | ✓ bestanden |
| M3/M5: eigene Aufnahme hinzufügen → analysiert (Tonart, BPM, Takt, Tonumfang), Hinweis „nur privat“, „Als Vorlage“ setzt Tempo, Tonart und Takt im Profi-Modus | ✓ bestanden |
| M4/M9: eingefügten Text gliedern, Refrain wiederholen, Silben zählen, Refrain eingängiger (KI) | ✓ bestanden |
| M6 Eigene Stimme: ohne Zustimmung keine Aufnahme, lernen erst ab 6 Aufnahmen, Cover in der eigenen Stimme (Spuren → umwandeln → mischen), Löschen entfernt alles | ✓ bestanden |
| M7: Tonart und Tempo eines bekannten Songs (MusicBrainz + AcousticBrainz, Quelle sichtbar), übernehmbar; Archiv-Dienst ohne Messung = ehrlicher Hinweis | ✓ bestanden |
| Musik-Cover ohne Bild-KI: gestaltete Farbfläche mit Schrift und ehrlicher Hinweis; „MP3 mit Cover“ bettet das Bild in die Datei ein (alter Tag ersetzt, Ton unverändert) | ✓ bestanden |
| Musik-Cover: „Cover-Bild erstellen“ – Motiv zum Genre (Jazz-Club), 1400 × 1400 JPEG mit Titel und Name, erscheint in Bibliothek und Lied; Layout wechseln, Neu würfeln | ✓ bestanden |
| Musikvideo V3: ohne Schlüssel ehrlicher Hinweis; mit Schlüssel Suche nach Bildwörtern aus dem Stil, Clips geladen, Schlüssel im Tresor statt im Feld, Quellen notiert | ✓ bestanden |
| Musikvideo ohne Video-KI: ehrlicher Hinweis und Weg in die KI-Bibliothek; Abbrechen behält Fertiges | ✓ bestanden |
| Musikvideo: Shotliste aus den Abschnitten, eigene Clips, Rendern in 16:9 und 9:16 mit Look, Balken und Liedtext; dann in den Videoschnitt | ✓ bestanden |
| Musikvideo: Vorschau → Prüfung findet „3 Arme“ → automatisch neu (strengere Beschreibung) → grün; dauerhaft fehlerhaft = rot; Zusammensetzen im Videoschnitt | ✓ bestanden |
| Profi-Reiter: Mastern mit Stil/Ziel/Referenz, Übe-Fassung, MIDI, Loop, Kurzclip – jeweils neue Fassung, Original bleibt; FFmpeg ersetzt | ✓ bestanden |
| Profi: Liedtext der Text-KI mit KI-Floskeln wird einmal gezielt überarbeitet, bevor gesungen wird; die Songwriter-Regeln stehen im Auftrag | ✓ bestanden |
| Profi: neues Lied wird gleich gemastert (messen, dann linear auf −14 LUFS), Datei ersetzt, „✓ Gemastert“; ohne FFmpeg bleibt das Lied wie es ist | ✓ bestanden |
| Profi: „KI-Floskeln prüfen“ unter dem Liedtext nennt gefundene Phrasen oder meldet „keine gefunden“ | ✓ bestanden |
| S1: 20 s aufnehmen → Analyse → Profil „Erika“ mit Zusammenfassung, Aufnahme wird gelöscht; „Für mein nächstes Lied“ setzt Stimme, Tonlage, Tonart und Stimmklang | ✓ bestanden |
| S1: zu wenig gesungen → ehrlicher Hinweis, kein Profil | ✓ bestanden |
| S4-04 Trendo Musik: Noten per Mausklick in die Piano-Roll, quantisieren, transponieren, als MIDI speichern und identisch öffnen; kaputte Datei → Warnung, Stück bleibt | ✓ bestanden |
| S4-13 Trendo Musik: Beat-Modus – Raster klicken (an → betont → aus), Tempo 140, Arpeggio ab; als Lied gespeichert (WAV 24 Bit + Muster); 600 BPM wird abgelehnt, nichts gespeichert | ✓ bestanden |
| S5: Mitsingen spielt die Begleitung, zeigt live Ziel/gesungener Ton und Treffer; S6: Mischen (Versatz, Hall) und Mastern ergeben „– mit meiner Stimme“ | ✓ bestanden |
| S5: ohne getrennte Spuren ehrlicher Hinweis „zuerst Spuren trennen“, kein Start | ✓ bestanden |
| STUDIO-MUSIK-01: Claude als Produzent – Briefing mit Silben und Reimen, Plan mit Rhythmus vorher/nachher, Ausführen füllt den Entwurf, Erstellen hängt die Fassung ans Original, Mastering-Ziel „laut“ | ✓ bestanden |
| Spuren trennen ohne Demucs: „einrichten“ lädt Demucs 4.0.1 mit PyTorch in eine eigene Umgebung | ✓ bestanden |
| Spuren trennen: Begleitung und Gesang werden eigene Lieder (mit Herkunft), alle Spuren im Ordner „– Spuren“ | ✓ bestanden |
| Suno V1/V2/V3: Navigation (Erstellen, Studio, Bibliothek, Stimmen), Abspielleiste unten; Modellwahl, Bild → Stimmung, Idee-Würfel; Mehr Optionen gehen an die Musik-KI | ✓ bestanden |
| Suno V13: Mein Geschmack – ohne Favoriten Hinweis, mit zwei Wörter sichtbar und Vorschlag in der Beschreibung; Bibliothek „Für dich“ | ✓ bestanden |
| Suno V15: Cover nach eigener Beschreibung (übersetzt, an die Bild-KI); bewegtes Cover aus dem Bild mit der Video-KI (Startbild), nahtlose Schleife 1080² mit echtem FFmpeg + Herkunftsnachweis; ohne Modell klarer Hinweis | ✓ bestanden |
| Suno V16/V17: Idee des Tages mit 7-Tage-Kalender (Tage mit Liedern markiert, ältere Idee wählbar, übernehmen); Kurzvideo 9:16 im Remix-Menü (echtes FFmpeg) | ✓ bestanden |
| Suno V4: Playlist anlegen (mit gewähltem Lied), Ansicht Playlist/Arbeitsbereich, Filter, Raster, Seitenzahl | ✓ bestanden |
| Suno V5: Remix-Knopf je Lied; Beschreibung wiederverwenden; Zuschneiden und Abschnitt entfernen (echtes FFmpeg); Remaster als eigene Fassung | ✓ bestanden |
| Suno V6: Vollbild-Editor – Etikett an der Marke, Zeile nach Wunsch, 3 Varianten wählen, ganzer Text, Texter-Beispiel fließt in die Anweisung | ✓ bestanden |
| Suno V7/V8: Reiter Lieder/Sounds/Sprache; One-Shot und Loop aus dem Stück der Musik-KI (Rohstück aufgehoben); Sprache mit Musik (echtes FFmpeg, Musik abgesenkt) | ✓ bestanden |
| Suno V9: 6 Spuren (Gitarre, Klavier), „Holen“ = Spur allein + ohne Spur (zusammen das Original), MIDI je Spur mit Bericht; Modell wird übergeben | ✓ bestanden |
| T-0711 Trendo Musik: Liedbeschreibung – Rückgängig, Notsicherung, Karte, Zurückholen | ✓ bestanden |
| T-0711 Trendo Musik: Notenrolle – Rückgängig und Wiederholen über die Hülle, Notsicherung, Karte, Zurückholen; MIDI speichern räumt weg | ✓ bestanden |
| T-0715 Trendo Musik Spuren-Mischer: Stumm/Solo – Rückgängig mehrere Schritte, Notsicherung, zweites Fenster nichts, Karte bringt die Mischung zurück, „Als Lied speichern“ räumt weg | ✓ bestanden |
| T-0727 B5: Schon getrenntes Lied zeigt ohne Demucs den Spuren-Mischer (nicht nur „Einrichten“) – Stumm wirkt auf die echten Spur-Dateien | ✓ bestanden |
| T-0738 Belege: Benutzerordner (auch URL-kodiert), bloßer Benutzername, Rechnername und ANSI-Steuerfolgen werden entfernt | ✓ bestanden |
| T-0738 Bilder mit KI: fehlt die Bild-KI, nennt die App Programm und Modell einzeln und führt zur KI-Bibliothek | ✓ bestanden |
| T-0738 ECHT Bilder mit KI: Klick auf „Bilder malen“ → sd-cli dieses PCs → PNG im Projekt (nur mit TRENDO_ECHT_KI) | übersprungen |
| T-0738 ECHT Trendo Musik: Klick auf „Erstellen“ → ACE-Step dieses PCs → 30-s-Lied in der Bibliothek (nur mit TRENDO_ECHT_KI) | übersprungen |
| T-0738 Trendo Musik: der Hinweis unter „Erstellen“ nennt die gemessene Dauer statt „unter einer Minute“ | ✓ bestanden |
| T-0790 M2b Musik-Cover: ohne Grafikkarte Warnung mit Dauer, „Cover abbrechen“ beendet sd-cli, altes Cover bleibt | ✓ bestanden |
| T-0790 M2b Musikvideo: Figurenbild ohne Grafikkarte – Warnung im Status, „Abbrechen“ beendet den laufenden sd-cli-Prozess | ✓ bestanden |
| T-0790 M3/N4: Musikvideo mit zugelassenem SDXL Turbo – Lizenzhinweis im Bereich und in der Abschlussmeldung, Herkunft neben Figuren- und Startbild | ✓ bestanden |
| T-0792 Korrektur M2: „Cover abbrechen“ in der Statuszeile oben (Warnfarbe) bricht dasselbe Cover ab – echter Klick | ✓ bestanden |
| T-0792 N10 Musikvideo: halbe gesang###.wav wird nicht wiederverwendet, FFmpeg schreibt erst .tmp, eigene verwaiste .tmp werden entfernt, fremde bleiben | ✓ bestanden |
| T-0792 N11 Musik-Cover: Warnung und „Cover abbrechen“ im selben Kasten, Warnfarbe = Warn-Pinsel des Themes | ✓ bestanden |
| T-0792 N12 Musik-Cover: auch der zweite Versuch nach der Musik-KI-Pause meldet „keine Grafikkarte“ | ✓ bestanden |
| T-0794 (3): Cover-Warnung in Sicht – „Idee des Tages“ bleibt im sichtbaren Bereich | ✓ bestanden |
| T-0808 Runde 2 (H1): Trendo Musik „⋯“ – Untereinträge von Playlist/Album/Arbeitsbereich haben feste Namen (ms-menu-<n>-<menü>-<id>), kein unbenannter Eintrag | ✓ bestanden |
| T-0813 E2E Trendo Musik: Lied löschen – Nein: Liedbibliothek und Audiodatei byte-gleich; Ja: Lied weg, Datei im Papierkorb (ersetzt); Karte nennt den Titel | ✓ bestanden |
| T-0814 E2E Stimmen: Stimme aus der Stimmenbank löschen – Nein: Stimmenordner byte-gleich; Ja: genau diese Stimme weg; Karte nennt die Stimme | ✓ bestanden |
| T-0815 E2E Stimmen (Cover-Werkstatt): „Meine Stimme löschen“ – Karte nennt Anzahl der Aufnahmen und den Ordner; Nein: Stimmenordner byte-gleich; Ja: Aufnahmen und gelernte Stimme weg | ✓ bestanden |
| T-0815 E2E Trendo Musik: „⋯“ › Löschen eines Lieds – Karte nennt Titel und Datei; Nein: Bibliothek byte-gleich; Ja: Lied weg; Rechtsklick-Menü der Liste ist für Claude nicht erreichbar | ✓ bestanden |
| T-0818 Wiederherstellen-Karte in schmaler Spalte: Knöpfe und Titel bleiben in der Karte, Knopf ist anklickbar | ✓ bestanden |
| T-0828e Trendo Musik: Lied auf einem Laufwerk ohne Papierkorb bleibt in der Liste, mit klarer Meldung statt Absturz | ✓ bestanden |
| Trendo Musik DAW: Transportleiste zeigt Takt 1.1 und Tempo, Arrangement mit Abschnitten, Text und Gesang/Begleitung; Fortschritt bewegt Takt-Anzeige; Mischpult legt Mehrspur-Projekt mit den Spuren an | ✓ bestanden |
| Trendo Musik Profi: Liedtext läuft mit (laufende Zeile gold), Zeile anklicken springt dorthin; Raster mit Tonart, Tonleiter, Takten; Fassungen A/B an gleicher Stelle | ✓ bestanden |
| Trendo Musik „＋ Eigene Aufnahme“: Dialog bietet MP3, M4A, AAC, OPUS, WMA, MP4 … an; M4A und MP4 werden echt in WAV umgewandelt und landen in der Bibliothek; Datei ohne Ton wird gemeldet | ✓ bestanden |
| Trendo Musik: Abschnitt neu und Cover laden das Lied hoch (kein Dateipfad), neue Fassung verweist aufs Original; Liedtext mit KI; Favorit, Export, Löschen in den Papierkorb | ✓ bestanden |
| Trendo Musik: Einfach – ein Satz → zwei Varianten in „Meine Lieder“; ohne Beschreibung nur Hinweis; Profi mit Tempo, Tonart, Takt, [Strophe]/[Refrain] und Spanisch | ✓ bestanden |
| Trendo Musik: Treffer anklicken übernimmt Titel, Länge, Stil ohne Namen, Tonart und Tempo ins Profi-Formular; ohne Messung freundlicher Hinweis; MusicBrainz-Seite öffnet sich dabei nicht | ✓ bestanden |
| V1/V2/V7 Trendo Musik: hochgeladenes Lied wird gleich getrennt, Qualität gemessen (sauber), Spuren-Mischer spielt in Trendo (Gesang stumm leiser), Mischung als Lied; Modellwahl „Genau“; ohne Auto-Trennen nichts getrennt | ✓ bestanden |
| V3/V6: Stimme aus Gesang lernen nur mit Einwilligung (bekannte Person gesperrt, fremde Person braucht Erklärung), zu wenig Gesang abgelehnt, gelernte Stimme in der Bibliothek, Löschen entfernt alles | ✓ bestanden |
| V4/V5: neues Lied in der gelernten Stimme (Umwandeln mit der Stimm-Id, neues Lied „(Stimme …)“); neuer eigener Text auf die Begleitung – ACE-Step bekommt Cover-Auftrag mit dem Text | ✓ bestanden |
| Wie bei Suno: „Erstellen“ mit „Mehr Optionen“ (alle Einstellungen bleiben), „⋯“-Menü je Lied mit allen Aktionen | ✓ bestanden |
| Y1: YouTube-Link → Titel/Interpret per oEmbed (kein Download), Stil aus dem Web, Titel vorgeschlagen, Profi-Modus; falscher Link = Hinweis | ✓ bestanden |
