# Newsletter gestalten – Umsetzungsstand

Studio: Newsletter gestalten (STUDIO-NEWSLETTER-01) · Bereich: Business & Geld · Seite: `newsletter-programm` · Stand: 0.9.137 (Stand 96455a3)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| NL-01 | Feste Inhaltsbreite 600 px, Tabellen mit role="presentation", Inline-Stile (Outlook-tauglich) | Implementiert | `T0820b_Newsletter` |
| NL-02 | Blöcke: Kopf mit Titel, Text, Bild, Knopf, zwei Spalten, Trennlinie, Abstand; verschieben, kopieren, löschen | Implementiert | `T0820bGestalten_Ui` |
| NL-03 | Vorschau hell, dunkel (Annäherung mit Hinweis) und Handy (375 px) | Implementiert | `T0820bGestalten_Ui` |
| NL-04 | Vorschauzeile (Preheader) im Postfach | Implementiert | `T0820b_Newsletter` |
| NL-05 | Textfassung automatisch aus den Blöcken oder selbst bearbeitet; Absender, Impressum und Abmeldelink hängt Trendo immer an | Implementiert | `T0820b_Newsletter` |
| NL-06 | Pflicht-Fußzeile mit Absender, Impressum und Abmeldelink, nicht löschbar; ohne sie nicht bereit | Implementiert | `T0820b_Newsletter` |
| NL-07 | Prüfung: Betreff, Absender-Adresse, Abmeldelink (https), Bild ohne Alternativtext, Größe über 102 KB (Gmail kürzt) | Implementiert | `T0820b_Newsletter` |
| NL-08 | Export E-Mail-HTML (.html mit Bildordner), Textfassung (.txt) | Implementiert | `T0820bGestalten_Ui` |
| NL-09 | Export .eml: multipart/alternative, Bilder per Content-ID, List-Unsubscribe, als Entwurf für Outlook und Thunderbird | Implementiert | `T0820b_Newsletter` |
| NL-10 | Farben aus dem Logo (offenes Logo oder Bilddatei) | Implementiert | `T0820bGestalten_Ui` |
| NL-11 | Als Entwurf an „E-Mails & Termine“: nur an genau eine Adresse (Probe an sich selbst), Senden erst nach „Ja, jetzt senden“; keine Massenversendung | Implementiert | `T0820bGestalten_Ui` |
| NL-12 | KI-Fachaktion „Newsletter-Text“: Betreff und Text mit Vorschau, „Ja, behalten“, ein Schritt; Absender, Abmeldelink, Impressum gesperrt | Implementiert | `T0820bGestalten_Ui` |
| NL-13 | Personalisierung mit Platzhaltern, Social-Block, Blöcke je Gerät ausblenden, Bilder im Mail-Entwurf | Geplant | `–` |

0 von 13 Funktionen getestet.
