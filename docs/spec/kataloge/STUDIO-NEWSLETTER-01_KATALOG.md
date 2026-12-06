# STUDIO-NEWSLETTER-01 – Newsletter gestalten: Funktionskatalog

Funktionen nach den Vorbildern (Beefree, Mailchimp, Brevo, Unlayer; MJML als technisches Vorbild für robustes E-Mail-HTML – nur Funktionen und Bedienkonzept, Clean-Room), Stand 06.12.2026 (T-0820b).
„Stand“: umgesetzt = im Code mit Test; „Test“ nennt die Testklasse. Vorbild-Analyse: `docs/claude/vorbilder/newsletter-beefree-mjml.md`, Anforderungen: `docs/nachbau/newsletter/anforderungen.md`.

| Nr | Funktion | Vorbild | Stand | Test |
|---|---|---|---|---|
| NL-01 | Feste Inhaltsbreite 600 px, Tabellen mit role="presentation", Inline-Stile (Outlook-tauglich) | MJML, Beefree | umgesetzt | T0820b_Newsletter |
| NL-02 | Blöcke: Kopf mit Titel, Text, Bild, Knopf, zwei Spalten, Trennlinie, Abstand; verschieben, kopieren, löschen | Beefree Module | umgesetzt | T0820bGestalten_Ui |
| NL-03 | Vorschau hell, dunkel (Annäherung mit Hinweis) und Handy (375 px) | Beefree, Brevo | umgesetzt | T0820bGestalten_Ui |
| NL-04 | Vorschauzeile (Preheader) im Postfach | branchenüblich | umgesetzt | T0820b_Newsletter |
| NL-05 | Textfassung automatisch aus den Blöcken oder selbst bearbeitet; Absender, Impressum und Abmeldelink hängt Trendo immer an | Unlayer, Beefree | umgesetzt | T0820b_Newsletter |
| NL-06 | Pflicht-Fußzeile mit Absender, Impressum und Abmeldelink, nicht löschbar; ohne sie nicht bereit | Mailchimp, § 5 DDG, Art. 7 Abs. 3 DSGVO | umgesetzt | T0820b_Newsletter |
| NL-07 | Prüfung: Betreff, Absender-Adresse, Abmeldelink (https), Bild ohne Alternativtext, Größe über 102 KB (Gmail kürzt) | Litmus/Brevo Checks | umgesetzt | T0820b_Newsletter |
| NL-08 | Export E-Mail-HTML (.html mit Bildordner), Textfassung (.txt) | Beefree/Unlayer Export | umgesetzt | T0820bGestalten_Ui |
| NL-09 | Export .eml: multipart/alternative, Bilder per Content-ID, List-Unsubscribe, als Entwurf für Outlook und Thunderbird | – | umgesetzt | T0820b_Newsletter |
| NL-10 | Farben aus dem Logo (offenes Logo oder Bilddatei) | Mailchimp Brand Kit | umgesetzt | T0820bGestalten_Ui |
| NL-11 | Als Entwurf an „E-Mails & Termine“: nur an genau eine Adresse (Probe an sich selbst), Senden erst nach „Ja, jetzt senden“; keine Massenversendung | Testmail in Beefree/Mailchimp | umgesetzt | T0820bGestalten_Ui |
| NL-12 | KI-Fachaktion „Newsletter-Text“: Betreff und Text mit Vorschau, „Ja, behalten“, ein Schritt; Absender, Abmeldelink, Impressum gesperrt | – | umgesetzt | T0820bGestalten_Ui |
| NL-13 | Personalisierung mit Platzhaltern, Social-Block, Blöcke je Gerät ausblenden, Bilder im Mail-Entwurf | Beefree, Mailchimp | geplant | – |
