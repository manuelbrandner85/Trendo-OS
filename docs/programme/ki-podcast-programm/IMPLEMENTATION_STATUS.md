# KI-Podcast (Wondercraft) – Umsetzungsstand

Studio: KI-Podcast (Wondercraft) (STUDIO-AIPODCAST-01) · Bereich: Kreativ & Medien · Seite: `ki-podcast-programm` · Stand: 0.9.152 (Stand b8450d8)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| WC-01 | Reihe planen: Titel (höchstens 120 Zeichen), 1 bis 30 Folgen, Thema je Folge (höchstens 300 Zeichen); Themen bleiben beim Ändern der Anzahl | Implementiert | `T0834KiPodcastTests.Reihe_Anzahl, T0834KiPodcast_Ui` |
| WC-02 | Eine Folge mit übernommener MP3 wird beim Verkleinern nie still entfernt | Implementiert | `T0834KiPodcastTests.Reihe_Anzahl` |
| WC-03 | Wunschlänge 1, 3, 5, 10, 15 Minuten mit ehrlichem Hinweis: Gratisseite etwa 1 bis 1,5 Minuten je Folge (Test „etwa 5 Minuten lang“ ergab 1:24) | Implementiert | `T0834KiPodcastTests.Laenge_ehrlich, T0834KiPodcast_Ui` |
| WC-04 | Deutscher Einfügetext je Folge: Folge n von N, Thema, Sprache, Länge, Bezug auf vorige und nächste Folge, Zusammenfassung in der letzten; höchstens 1500 Zeichen | Implementiert | `T0834KiPodcastTests.Einfuegetext` |
| WC-05 | „Text kopieren“ in die Zwischenablage, „Folge starten“ kopiert, hakt Schritt 1 ab, merkt den Startzeitpunkt und öffnet die Seite; bei einer Folge mit übernommener MP3 gesperrt (Knopf, Hinweis, Befehl) | Implementiert | `T0834KiPodcast_Ui, T0834KiPodcast_Ui.Starten_gesperrt_mit_mp3` |
| WC-06 | Checkliste mit sieben Schritten je Folge, abhaken und zurücknehmen, gespeichert im Dokument; ganz sichtbar bei der aktuellen Folge, die übrigen zeigen „n von 7 erledigt“ | Implementiert | `T0834KiPodcastTests.Checkliste, T0834KiPodcast_Ui` |
| WC-07 | Wondercraft-Seite im eingebauten Browser (WebView2, eigenes Profil wie bei Mixamo); im Fenster bleiben nur Wondercraft und Anmeldeseiten (Google, Apple, Microsoft), alles andere öffnet der normale Browser (Sicherheitsprüfung: keine Tondateien fremder Rechner, kein „data:“, „about:“ nur blank, „blob:“ nur mit Wondercraft-Ursprung) | Implementiert | `T0834KiPodcastTests.Adressen, T0834KiPodcast_Ui` |
| WC-08 | „Im Browser öffnen“ als Ausweg, falls die Anmeldung im Fenster nicht klappt | Implementiert | `T0834KiPodcast_Ui.Browser_und_Abmelden` |
| WC-09 | „Bei Wondercraft abmelden (Sitzung löschen)“ verwirft das Browserprofil | Implementiert | `T0834KiPodcast_Ui.Browser_und_Abmelden, T0834KiPodcast_Ui.Abmelden_mit_Zustimmung (Claude nur mit Zustimmung, Nein byte-gleich)` |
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
| WC-21 | Regieanweisung in jedem Einfügetext: lebendiges Gespräch, Gefühle passend zum Inhalt (ernst, freudig, begeistert, nachdenklich), kurzes Lachen und Schmunzeln, Pausen, Betonung, keine Vorlese-Stimme, einwandfreies Hochdeutsch | Implementiert | `T0834KiPodcastTests.Regie_und_Aussprache_im_Text, T0834KiPodcast_Ui.Begriffe_und_Regie` |
| WC-22 | Begriffsliste je Reihe: englische Wörter, Abkürzungen (buchstabiert oder als Wort) und Fremdwörter aus Titel, Themen und Notizen vorschlagen; Hinweis ändern, entfernen (bleibt entfernt), Namen selbst ergänzen; höchstens 40 Begriffe | Implementiert | `T0834KiPodcastTests.Begriffe_erkennen, T0834KiPodcastTests.Begriffsliste, T0834KiPodcast_Ui.Begriffe_und_Regie` |
| WC-23 | Aussprachezeile im Einfügetext nur für Begriffe, die in Thema oder Notizen vorkommen (ganzes Wort), mit dem Hinweis der Person | Implementiert | `T0834KiPodcastTests.Regie_und_Aussprache_im_Text` |
| WC-24 | Ausspracheprüfung nach der Übernahme: MP3 lokal als 16-kHz-Mono an whisper.cpp (KI-Bibliothek), Wörter mit Sicherheit gegen die Begriffsliste, nicht gehörte und unsicher erkannte Wörter mit Zeitmarke; ohne Whisper klarer Hinweis | Implementiert | `T0834KiPodcastTests.Aussprache_Abgleich, T0834KiPodcast_Ui.Pruefung_nach_Uebernahme` |
| WC-25 | Klangprüfung: Tonhöhenschwankung je 3 s (zwei Stimmen zählen nicht als Schwankung), Lautstärke-Schwankung, Pausen je Minute, lange Pausen, Tempo; Hinweise wie „monoton“, ehrlich als Anhaltspunkt beschriftet | Implementiert | `T0834KiPodcastTests.Klang_messen` |
| WC-26 | Feintuning im Wondercraft-Studio: nur was wondercraft.ai öffentlich schreibt, mit Quelle; ehrlicher Hinweis, dass der Plan dazu nichts sagt; Bedingungen nur verlinkt | Implementiert | `T0834KiPodcastTests.Feintuning_belegt, T0834KiPodcast_Ui.Begriffe_und_Regie` |
| WC-27 | Echte Ausspracheprüfung mit whisper.cpp auf einer echten deutschen Sprachaufnahme | Geplant | `T0834KiPodcast_Ui.Echte_Spracherkennung` |
| WC-28 | Höchstlänge des Eingabefelds auf der Gratisseite | Geplant | `–` |
| WC-29 | Sicherheit: MP3-Pfad aus dem Dokument vor jedem Zugriff geprüft – nur .mp3 im Podcast-Ordner von Trendo, kein Netz- oder Gerätepfad (\\server, \\?\, \\.\), kein „..“, kein Datenstrom, keine Verknüpfung (Junction, Symlink); sonst verständliche Meldung | Implementiert | `T0834KiPodcastTests.Dateipfad_geprueft, T0834KiPodcastTests.Dateipfad_ohne_Verknuepfung, T0834KiPodcastTests.Dateipfad_ohne_Datei_Symlink, T0834KiPodcast_Ui.Sicherheit_Dateipfade` |
| WC-30 | „Abspielen“ im Trendo-Player (Medien), nie über die Windows-Dateizuordnung | Implementiert | `T0834KiPodcast_Ui.Sicherheit_Dateipfade` |
| WC-31 | Neue Fenster einer Seite nie als eigenes Popup: erlaubte Adressen lädt die gefilterte Ansicht, alles andere der normale Browser (höchstens einmal je 3 s) | Implementiert | `T0834KiPodcast_Ui.Sicherheit_Fenster` |
| WC-32 | Kinderprofil: fremde Adressen aus der Seite und der Bedingungen-Link öffnen sich erst nach Freigabe eines Erwachsenen, genau einmal; mehrere Anfragen werden alle verfolgt, jede freigegebene bekommt einen eigenen Knopf | Implementiert | `T0834KiPodcast_Ui.Kinderprofil_extern` |
| WC-33 | Downloads über das Download-Ereignis der Webansicht (Quelle prüfen) | Geplant | `–` |

0 von 33 Funktionen getestet (noch kein Testlauf eingelesen).
