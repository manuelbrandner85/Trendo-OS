# T-0823k: Bericht zur Korrekturrunde Etappe Technik

Basis `e74b6a37c`, Zweig `claude/T-0823i-technik`. Alle 30 Punkte sind bearbeitet. Jeder Befund wurde zuerst nachgestellt; Rotläufe stehen in `reports/T-0823k/rot/`, Rohlogs in `reports/T-0823k/logs/`, Bilder in `reports/T-0823k/bilder/`.

## Commits
| Commit | Punkte |
|---|---|
| `4ebca7093586ce8d9db33468976867783dab9fd7` | 1–3 Holzbau |
| `12c53c6b616b6b8ca1c3339348a16baa4bd8f8e6` | 4–7 Heizung; 9, 10, 14, 15, 23, 26 Heimautomation |
| `2a2e6bff0bb4c32afd20619e392700860d3324e3` | 11, 12, 16, 17, 18, 28, 29, 30 (Pins) |
| `d1c2c8b20cf6675af269c257236e32989814abf3` | 8, 19, 24 Netzplan |
| `cfa4bcf6c5253fabc4d2752e05d94154709a8b2a` | 13, 21, 22, 30 („Fertig am“) Renovieren |
| `58398897f69be0f643fcff95e21c6d5504503550` | 25, 30 (Schilder, Auswahl) Garten |
| `c028f1f8e643cae3fa0fbe08bfd9d445bde6a714` | 20, 27 Terminbuchung |
| `d0e3d11d533dd6ff08c2f3a2e7d900ddd8c243d3` | Absturz im Netzplan, Streifen mit mehr Platz (20), Katalogtexte, Bilder, Neuerungen |
| letzter Commit des Zweigs | Testlogs und dieser Bericht, kein Code |

## Befunde
| Nr. | Behebung | Test |
|---|---|---|
| 1 | Schnittfolge, Reste, Anzeige, PDF und DXF kommen aus derselben Teilung. | `T0823kHolzTests`, Zufallspläne mit fester Saat und unabhängigem Nachbau |
| 2 | Bodenlöcher über die ganze Stoßlänge, Boden auch an den Kurzseiten verbunden, Einkaufsliste passend. | `T0823kHolzTests` |
| 3 | „1.200“ in der CSV wird abgelehnt und gemeldet. | `T0823kHolzTests` |
| 4 | Wärmepumpe: Warmwasser mal 0,30. | `T0823kHeizungTests` |
| 5 | Auswahl Heizwert oder Brennwert, 1,11 nur bei Brennwert. | `T0823kHeizungTests` |
| 6 | Warmwasser je Haushalt nur einmal abgezogen. | `T0823kHeizungTests` |
| 7 | Stand vom 31.12. gilt als volles Jahr, auch im Schaltjahr. | `T0823kHeizungTests` |
| 8 | 100 m gelten für die ganze Strecke durch Patchfelder. | `T0823kNetzTests` |
| 9 | `data` als Vorlage: Ablauf wird mit Grund nicht übernommen. | `T0823kHeimTests` |
| 10 | Nur Zustandswechsel als `to: null`, leeres `to:` bleibt erhalten. | `T0823kHeimTests` |
| 11 | Warnung für D9/D10 auf Uno und Nano, Servos zuerst auf Pins ohne PWM. | `T0823kMcuTests` |
| 12 | Traf zu: „Servo“ fehlte beim Pico in der Bibliotheksliste. Ergänzt, nicht echt übersetzt. | `T0823kMcuTests` |
| 13 | Rangfolge je Fläche, Grundieren vor Fliesen. | `T0823kRenoTests` |
| 14, 15 | YAML-Tiefe wird vor dem Laden begrenzt, ausufernde Verweise werden abgelehnt. | `T0823kHeimTests` |
| 16 | Erkennung erweitert, harmloser Code bleibt, Hinweis vor dem Export, gesäuberte Sicherung ohne Eingriff in den Editor. | `T0823kMcuTests`, `T0823kMcu_Ui` |
| 17 | Startfehler werden gefangen und gemeldet, auch bei „Boards suchen“. | `T0823kMcu_Ui` |
| 18 | .ino öffnet als neues Dokument, auch beim Hineinziehen. Die anderen sechs Studios ersetzen nichts still. | `T0823kMcu_Ui` |
| 19 | Namen ab 12 px, Adressen ab 11 px, Ports erst beim Vergrößern, Reihen brechen um, PDF ab 7 pt. | `T0823kNetz_Ui`, `T0823kNetzTests` |
| 20 | Erster Schritt als Streifen, auch bei 16 Programmen mit demselben Fehler. | `T0823kTermin_Ui` |
| 21 | 77 statt 84 Dielen, „Reststücke mitgenutzt“ nur wenn es stimmt. | `T0823kRenoTests` |
| 22 | Säcke über alle Räume, günstigste Mischung (693 €), Cent und Kniestock. | `T0823kRenoTests` |
| 23, 26 | Probelauf wie Home Assistant, Hinweis nach 24 Uhr, Adressen und Tage streng, über 1.000 Abläufe gemeldet. | `T0823kHeimTests` |
| 24 | Netzrechner zählt den Router mit. | `T0823kNetzTests`, `T0823kNetz_Ui` |
| 25 | Abstand je Pflanzung, Erklärung wenn nichts passt, Hinweis bei vier Pflanzen ohne deutschen Termin, Zählweise der Anbaupause. | `T0823kGartenTests`, `T0823kGarten_Ui` |
| 27 | Pfeile wandern, Enter übernimmt, „1 freie Zeit“, volle Tage erreichbar. | `T0823kTermin_Ui` |
| 28 | Nur eigene alte Zwischenordner werden aufgeräumt, `arduino_secrets.h` bleibt stehen. | `T0823kMcuNeuTests`, `T0823kMcuTests` |
| 29 | Einlesen über `GtTextDatei`, Monitor gebündelt und begrenzt, Plan-Karte nur für ihren Stand. | `T0823kMcu_Ui` |
| 30 | Dunkle Schrift auf Gold, Schilder verdecken keine Pflanzen, „Fertig am“ mit Trockenzeit. | `T0823kMcu_Ui`, `T0823kGarten_Ui`, `T0823kRenoTests` |

## Rot vorher (Basis e74b6a37c)
Holz 6 von 8, Heizung 5 von 7, Heimautomation 18 von 28, Mikrocontroller 58 von 72 und in der Oberfläche 7 von 8 (einer hängt), Netzplan 11 von 14 und 4 von 4 lauffähigen in der Oberfläche, Renovieren 15 von 16, Garten 12 von 12 und 3 von 3, Terminbuchung 5 von 5. Der Tiefentest beendet die Basis mit Stapelüberlauf. Der Verweistest lief auf der Basis absichtlich nicht (über 10 GB Speicher). `T0823kMcuNeuTests` prüft neue Schnittstellen und hat keinen Basisvergleich.

## Zusätzlich behoben
- Alter Editortext überschrieb nach einem Board-Wechsel den neuen Sketch.
- Sehr viele Geräte einer Ebene machten ein Netzplan-Dokument unlesbar.
- Mein Umbau zu Punkt 19 stürzte ab, wenn das Fenster stark verkleinert gezeichnet wird. Gefunden im gezielten Lauf, behoben, eigener Test (ohne Fix 2 von 3 rot).
- Mein Streifen zu Punkt 20 nahm im normalen Fenster mit Knopfleiste zu viel Platz weg; in „Rezepte“ blieben 7 px Arbeitsfläche. Gefunden durch T-0787. Jetzt steht der Knopf neben dem Text, in niedrigen Fenstern bleibt eine Textzeile. Neuer Test `Streifen_laesst_platz` über alle 17 Programme (vorher rot bei 10).

## Angepasste ältere Tests
- T0823a `Witterung`: fachlich neuer Wert 3200, mit Brennwert 3552 (Punkt 5).
- T0823i `Anderer_Tag_buchen`: Auswahl allein übernimmt nicht mehr, erst Enter (Punkt 27).

## Prüfung
Nach der letzten Codeänderung (`d0e3d11d5`), kein Volltest:

| Lauf | Gesamt | Rot | Übersprungen |
|---|---|---|---|
| Release-Build der Solution | 0 Fehler, 185 Warnungen | | |
| App: T0823*, Terminbuchung | 85 | 0 | 3 |
| App: Übersicht, Studio-Ordnung, DeadButton, Density, ProgramHeadDesign, PromptBar, T0777, T0771, T0801 | 153 | 0 | 0 |
| App: T0800, T0808, T0813 bis T0816, T0822 | 205 | 0 | 0 |
| App: RechteKern | 48 | 0 | 0 |
| App: Programme mit neuem Streifen | 255 | 0 | 14 |
| App: Claude | 106 | 0 | 5 |
| Kern: alle gezielten, mit NoFixedUser, PromptAction, QA-015, ProgramCatalog | 826 | 0 | 2 |

Einzelne Tests können in zwei App-Gruppen laufen. Gründe der Auslassungen:
- T0823 (3): Echtläufe mit Ollama, nur mit `TRENDO_T0823A_ECHT`, `B`, `C`.
- Streifen-Gruppe (14): Echtläufe mit Ollama oder Fremdprogrammen nur mit Umgebungsvariable; YOLOX-Prüfumgebung fehlt; Echtlauf der Bild-KI nur mit `TRENDO_ECHT_VIDEO=1`.
- Claude (5) und Kern T-0688: Echtläufe über das Claude-Abo, nur mit Umgebungsvariable.
- Kern `Echtes_arduino_cli_uebersetzt`: nur mit `TRENDO_T0823B_CLI` und `TRENDO_T0823B_DATEN`.

## Reste
- Servo auf dem Pico und alle echten Boards: nicht übersetzt, nichts geflasht, kein Gerät angesprochen.
- Zugangsdaten-Erkennung ist nie vollständig.
- `Heizung.Nutzwaerme` summiert nacheinander genutzte Heizungszähler.
- `tone()` stört auf Uno und Nano PWM an D3 und D11; dafür gibt es keinen Hinweis (nicht beauftragt).
- Netzplan: Im nicht maximierten Fenster 1100 × 700 oder mit Knopfleiste passt der Beispielplan nicht ganz lesbar, dann lesbarer Ausschnitt mit Hinweis. Namen über etwa 2 × 17 Zeichen enden mit „…“, ganz im Tooltip.
- Renovieren: Kleber mit verschiedenem Sackpreis je Raum bleibt ein eigener Posten. Ein Raum 50 × 15 m mit 60er Dielen braucht etwa 55 ms (Ziel 50), das alte Verfahren allein ebenso.
- Garten: keine nachweislich freie Quelle mit deutschen Terminen für Feldsalat, Knoblauch, Grünkohl und Rosenkohl gefunden, darum Hinweis. In dichten Streifen rücken die Punkte für das Namensband etwas zusammen, in sehr engen kann der Name im Plan fehlen (steht in der Liste).
- Erster Schritt: „verdeckt nichts“ ist für alle Programme bei 1600 × 1000, Stufe Einfach, im ganzen Fenster geprüft, der Platzbedarf des Streifens im normalen Fenster bei 1600 × 1100 mit Knopfleiste, Stufe Erweitert. Andere Größen nur bei der Terminbuchung (1100 × 700). Videoschnitt bleibt eine Karte, weil Test V-02 sie so vorschreibt.

## ENTWICKLUNGSBERICHT
- Projekt: Trendo OS, T-0823k
- Verwendete Sprachen: C#
- Rust eingesetzt: NEIN, keine Rust-Komponenten
- Grund der Sprachwahl: Korrekturen in vorhandenem C#-Code; der rechenintensivste Teil (Dielenplan) liegt bis auf einen Riesenraum unter 50 ms.
- Durchgeführte Tests: siehe Prüfung
- Gemessene Verbesserungen: 77 statt 84 Dielen, 693 statt 704 € bei 332 Einheiten
- Offene Probleme: siehe Reste
