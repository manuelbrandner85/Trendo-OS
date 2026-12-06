# Newsletter gestalten – Anforderungen (Clean-Room)

Paket T-0820b „Gestalten“, Etappe 0.9.138 Business & Geld (Freigabe 06.12.2026). Id `STUDIO-NEWSLETTER-01`, Programm `newsletter-programm`.

## Vorbilder (nur Bedienkonzept und Funktionsumfang)

| Vorbild | Warum | Lizenz / Zugang | Quelle (abgerufen 06.12.2026) |
|---|---|---|---|
| Beefree | Zeilen und Module, Handy-Modus, Dunkelmodus-Vorschau | proprietär | docs.beefree.io/end-user-guide/preview-options/dark-mode-preview |
| Mailchimp | Blöcke für Einsteiger, Desktop/Handy-Umschalter | proprietär | mailchimp.com/de/help/design-an-email-new-builder/ |
| Brevo | EU-Anbieter, Dunkelmodus-Vorschau mit ehrlichen Grenzen | proprietär | help.brevo.com/hc/en-us/articles/15417444091538 |
| MJML | robustes E-Mail-HTML mit 600 px (nur als Vorbild, kein Code übernommen) | MIT | documentation.mjml.io |

Wiederverwendet: Mailprogramm „E-Mails & Termine“ (`MailComposeNewsletter`, Senden nur nach „Ja, jetzt senden“), eigener MIME-Leser `MailMime.Parse` für den Selbsttest. Keine Massenversendung, keine Rechtsberatung.

## Anforderungen

| ID | Funktion | Erwartetes Verhalten | Prüfung | Quelle | Stufe |
|---|---|---|---|---|---|
| NL-01 | E-Mail-HTML | 600 px, Tabellen mit role="presentation", Inline-Stile, Media Query für Handy und Dunkelmodus, kein Skript | Core `Html_und_text` | MJML | 1 |
| NL-02 | Blöcke | Kopf, Text, Bild, Knopf, zwei Spalten, Trennlinie, Abstand; verschieben, kopieren, löschen | UI `Newsletter_klick_bis_datei` | Beefree | 1 |
| NL-03 | Vorschau | hell, dunkel (Hinweis „Annäherung“), Handy 375 px | UI `Newsletter_klick_bis_datei`, Render-Bilder | Beefree, Brevo | 1 |
| NL-04 | Vorschauzeile | verborgen im HTML, sichtbar im Postfach | Core `Html_und_text` | branchenüblich | 1 |
| NL-05 | Textfassung | aus den Blöcken oder selbst geschrieben; Absender, Impressum, Abmeldelink hängt immer an | Core `Html_und_text`, UI `Newsletter_klick_bis_datei` | Unlayer | 1 |
| NL-06 | Pflicht-Fußzeile | Absender, Impressum, „Newsletter abbestellen“ – nicht löschbar; fehlt etwas, ist der Newsletter nicht bereit | Core `Pflicht` | § 5 DDG, Art. 7 Abs. 3 DSGVO, LfD Niedersachsen | 1 |
| NL-07 | Prüfung | Betreff, gültige Absender-Adresse, Abmeldelink nur https, Bild ohne Alternativtext = Fehler, über 102 KB Hinweis (Gmail kürzt) | Core `Pflicht` | Brevo/Litmus | 1 |
| NL-08 | HTML- und Text-Export | .html mit Bildordner daneben, .txt | Core `Eml_und_dateien`, UI `Newsletter_klick_bis_datei` | Beefree Export | 1 |
| NL-09 | .eml | multipart/alternative, Bilder per Content-ID (multipart/related), List-Unsubscribe, X-Unsent | Core `Eml_und_dateien`; fremd: Python `email` (`reports/T-0820b/fremd/fremdpruefung.md`) | – | 1 |
| NL-10 | Farbe aus dem Logo | offenes Logo oder Datei → Akzentfarbe, ein Schritt | UI `Newsletter_klick_bis_datei` | Mailchimp Brand Kit | 1 |
| NL-11 | Testmail | Entwurf in „E-Mails & Termine“ mit genau dem gestalteten HTML; zwei Empfänger werden abgelehnt; Senden erst nach „Ja, jetzt senden“ | UI `Newsletter_an_mail` (Rückbau-Rot `reports/T-0820b/logs/rot-mail-fester-entwurf.txt`) | Beefree Testmail | 1 |
| NL-12 | KI-Fachaktion | „Newsletter-Text“: Betreff und Text mit Vorschau, „Ja, behalten“, ein Schritt; Knopf ohne https fällt weg; Pflichtfelder gesperrt | UI `Newsletter_ki`, Core `Pflicht` (KiCheck), Echtlauf `Real_local_ki` | – | 1 |

## Nicht gebaut (nächste Schritte)
- Bilder im Mail-Entwurf (heute nur im .eml), Platzhalter für Personalisierung, Social-Block, Ausblenden je Gerät, Listenversand (bewusst nicht).
