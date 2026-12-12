# Vorbild-Analyse Podcast aufnehmen: Hindenburg PRO, Riverside, Auphonic (Clean-Room)

- Programme: „Podcast aufnehmen“
- Vorbilder: Hindenburg PRO (Aufnahme, Auto-Pegel, Lautheit, Kapitel; proprietär), Riverside (getrennte Spuren je Person, Transkript, Clips; proprietär), Auphonic (Lautheit und Kapitel-Metadaten; Dienst)
- Werkzeug: Funktionsumfang aus Produktseiten und Hilfeseiten; kein fremder Code, keine fremden Klänge oder Texte. Lautheit nach EBU R128 bzw. −16 LUFS, Feed nach RSS 2.0. Quellen: https://hindenburg.com/products/radio-podcast/features/, https://podnews.net/article/hindenburg-pro-v2-review, https://riverside.com/use-cases/podcasting, https://riverside.fm/clips, https://auphonic.com/features (abgerufen 12.12.2026). Funktionskatalog: `docs/spec/kataloge/STUDIO-PODCAST-01_KATALOG.md`. Stand 12.12.2026.

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Aufnahme über das Mikrofon (FFmpeg), eine Spur je Person mit Wellenform; ohne Mikrofon ehrlicher Hinweis
- ◐ Aufnahmen laden (WAV, MP3; M4A/OGG/FLAC über FFmpeg), auch per Ziehen – vorhanden, aber ohne eigenen Test
- ✓ Stelle an der Welle markieren und aus allen Spuren löschen – Kapitel dahinter rücken mit; Pausen kürzen
- ✓ Kapitel an der Marke, Kapitelliste mit Feldern in „Einfach“
- ✓ Intro und Outro, Mischen, Lautheit −16 LUFS, MP3 mit Kapiteln und Tags („Folge fertig machen“)
- ✓ Shownotes, Kapiteldatei, RSS-Feed nur mit https-Adressen – als Datei, nichts wird hochgeladen
- ◐ Schnitt als WAV ohne Lautheit – vorhanden, aber ohne eigenen Test
- ✗ Transkript der Folge (lokal) und Schneiden im Text
- ✗ Rauschminderung und Pegelangleich je Spur (Auto-Level), Musik unter Sprache absenken
- ✗ Gäste aus der Ferne aufnehmen (getrennte Spuren je Teilnehmer)
- ✗ Kurze Ausschnitte (Clips) für soziale Netze, Video-Podcast

## Bedienkonzept
Oben die Spuren mit Wellenform und Marke, darunter Kapitel und Angaben zur Folge. Menüband: Aufnahme (● Aufnehmen, ■ Stopp, Laden, ▶ Anhören), Schnitt (Stelle löschen, Pausen kürzen, Kapitel), Musik (Intro, Outro), Fertig (Folge fertig machen). Tasten: R Aufnahme, Entf löschen, K Kapitel, Leertaste Anhören. Exporte: Shownotes, Feed, Kapiteldatei, WAV.

## Nächste Schritte
1. Transkript mit dem vorhandenen lokalen whisper, Kapitel- und Shownote-Vorschläge daraus
2. Rauschminderung und Pegelangleich je Spur, Musik unter Sprache absenken
3. Test für den WAV-Export; Clips für soziale Netze
