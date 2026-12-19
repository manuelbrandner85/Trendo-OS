# KI-Podcast (Wondercraft) – Umsetzungsstand

Studio: KI-Podcast (Wondercraft) (STUDIO-AIPODCAST-01) · Bereich: Kreativ & Medien · Seite: `ki-podcast-programm` · Stand: 0.9.152 (Stand e4336e4)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| WC-01 | Reihe planen: Titel (höchstens 120 Zeichen), 1 bis 30 Folgen, Thema je Folge (höchstens 300 Zeichen); Themen bleiben beim Ändern der Anzahl | Implementiert | `T0834KiPodcastTests.Reihe_Anzahl, T0834KiPodcast_Ui` |
| WC-02 | Eine Folge mit übernommener MP3 wird beim Verkleinern nie still entfernt | Implementiert | `T0834KiPodcastTests.Reihe_Anzahl` |
| WC-03 | Wunschlänge 1, 3, 5, 10, 15 Minuten mit ehrlichem Hinweis: Gratisseite etwa 1 bis 1,5 Minuten je Folge (Test „etwa 5 Minuten lang“ ergab 1:24) | Implementiert | `T0834KiPodcastTests.Laenge_ehrlich, T0834KiPodcast_Ui` |
| WC-04 | Deutscher Einfügetext je Folge: Folge n von N, Thema, Sprache, Länge, Bezug auf vorige und nächste Folge, Zusammenfassung in der letzten; höchstens 1000 Zeichen | Implementiert | `T0834KiPodcastTests.Einfuegetext` |
| WC-05 | „Text kopieren“ in die Zwischenablage, „Folge starten“ kopiert, hakt Schritt 1 ab, merkt den Startzeitpunkt und öffnet die Seite | Implementiert | `T0834KiPodcast_Ui` |
| WC-06 | Checkliste mit sieben Schritten je Folge, abhaken und zurücknehmen, gespeichert im Dokument; ganz sichtbar bei der aktuellen Folge, die übrigen zeigen „n von 7 erledigt“ | Implementiert | `T0834KiPodcastTests.Checkliste, T0834KiPodcast_Ui` |
| WC-07 | Wondercraft-Seite im eingebauten Browser (WebView2, eigenes Profil wie bei Mixamo); im Fenster bleiben nur Wondercraft, Anmeldeseiten (Google, Apple, Microsoft) und Tondateien, alles andere öffnet der normale Browser | Implementiert | `T0834KiPodcastTests.Adressen, T0834KiPodcast_Ui` |
| WC-08 | „Im Browser öffnen“ als Ausweg, falls die Anmeldung im Fenster nicht klappt | Implementiert | `T0834KiPodcast_Ui.Browser_und_Abmelden` |
| WC-09 | „Bei Wondercraft abmelden (Sitzung löschen)“ verwirft das Browserprofil | Implementiert | `T0834KiPodcast_Ui.Browser_und_Abmelden` |
| WC-10 | Hinweise: kostenloses Konto zum Herunterladen legt die Person selbst an; für Veröffentlichung gelten die Bedingungen von Wondercraft (nur Verweis, nichts erfunden) | Implementiert | `T0834KiPodcast_Ui, T0834KiPodcastTests.Uebernahme` |
| WC-11 | Download-Ordner nur nach Zustimmung beobachten, jederzeit beenden; ohne Zustimmung sieht Trendo nicht nach | Implementiert | `T0834KiPodcast_Ui` |
| WC-12 | Nur MP3, die nach dem Start einer Folge entstanden; keine halben Downloads, keine leeren Dateien, abgelehnte nicht wieder | Implementiert | `T0834KiPodcastTests.Kandidaten, T0834KiPodcast_Ui` |
| WC-13 | Zuordnung zur Folge bestätigt die Person (Auswahl, „Ja, übernehmen“ oder „Nein“) | Implementiert | `T0834KiPodcast_Ui` |
| WC-14 | Übernahme kopiert in den Podcast-Ordner („Folge 01 – Thema.mp3“, -2 bei Gleichnamigen, Umlaute), Original bleibt, Herkunftsvermerk „erzeugt mit Wondercraft“ | Implementiert | `T0834KiPodcastTests.Uebernahme, T0834KiPodcast_Ui` |
| WC-15 | „Im Studio „Podcast aufnehmen“ anlegen“: Titel, Beschreibung mit Herkunft und Bedingungen, erstes Kapitel, Spur – dort Schnitt, Kapitel, Intro/Outro, MP3, RSS | Implementiert | `T0834KiPodcast_Ui` |
| WC-16 | Kinderprofil: Seite nur nach Freigabe eines Erwachsenen unter „Freigaben“, genau einmal je Freigabe | Implementiert | `T0834KiPodcast_Ui.Kinderprofil` |
| WC-17 | Claude und Trendo KI starten Seite, Beobachtung, Übernahme nicht selbst (nur die Person) | Implementiert | `Codeprüfung (NurPersonSperre)` |
| WC-18 | Auftrag außerhalb des Studios: Reihe aus Themen als Textdatei mit Einfügetexten und Checkliste | Implementiert | `T0834KiPodcastTests.Adapter_einfuegetexte` |
| WC-19 | Echter Lauf auf der Wondercraft-Seite im eingebauten Browser | Geplant | `–` |
| WC-20 | Längere Folgen als etwa 1,5 Minuten | Geplant | `–` |

0 von 20 Funktionen getestet (noch kein Testlauf eingelesen).
