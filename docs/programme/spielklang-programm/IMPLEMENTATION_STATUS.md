# Spiel-Sound & Musik – Umsetzungsstand

Studio: Spiel-Sound & Musik (STUDIO-GAMEAUDIO-01) · Bereich: 3D & Spiele · Seite: `spielklang-programm` · Stand: 0.9.140 (Stand 921ab90)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| SK-01 | 14 Klangarten mit Sorten und Reglern für Tonhöhe, Länge, Helligkeit, Härte und Hall | Implementiert | `T0824c_Klang` |
| SK-02 | Feste Saat: gleiche Saat, gleiche Samples; neu würfeln und vier Varianten | Implementiert | `T0824c_Klang, T0824cKlang_Ui` |
| SK-03 | Ereignisse mit Varianten nach Gewicht, Tonhöhe und Lautstärke zufällig in Grenzen | Implementiert | `T0824c_Klang` |
| SK-04 | Wichtigkeit, Höchstzahl gleichzeitig, Verhalten bei voller Zahl, Mindestabstand | Implementiert | `T0824c_Klang` |
| SK-05 | Musik in Abschnitten und Spuren nach Spiellage, Wechsel am Schlag, Takt oder Abschnittsende | Implementiert | `T0824c_Klang` |
| SK-06 | Noten- und Schlagzeugraster mit Maus und Tasten | Implementiert | `T0824cKlang_Ui` |
| SK-07 | Nahtlose Schleifen, Überblendung für Aufnahmen | Implementiert | `T0824c_Klang` |
| SK-08 | Mischpult mit Gruppen, Stummschalten und Absenken der Musik bei Sprache | Implementiert | `T0824c_Klang` |
| SK-09 | Lautheit nach EBU R128 messen und angleichen, Spitze höchstens −1 dBTP | Implementiert | `T0824c_Klang` |
| SK-10 | Probelauf live mit Lage-Regler oder als durchgerechneter Ablauf mit Protokoll | Implementiert | `T0824cKlang_Ui` |
| SK-11 | Aufnahmen (WAV, MP3, OGG, FLAC, Mikrofon) mit Lizenzliste; ohne Lizenz kein Export | Implementiert | `T0824cKlang_Ui` |
| SK-12 | MIDI hinein und hinaus | Implementiert | `T0824c_Klang, T0824cKlang_Ui` |
| SK-13 | Klangpaket mit WAV, OGG und `spielklang.json`; Beigaben für Godot und Unreal | Implementiert | `T0824c_Klang, T0824cKlang_Ui` |
| SK-14 | Speichern und Laden; kaputte Dateien werden abgelehnt statt leer geöffnet | Implementiert | `T0824c_Klang` |
| SK-15 | KI legt ein neues Ereignis mit Klängen an, ändert nichts Vorhandenes, sieht keine Notizen und Pfade | Implementiert | `T0824cKlang_Ui` |

0 von 15 Funktionen getestet.
