# Vorbild-Analyse Newsletter: Beefree, Mailchimp, Brevo, Unlayer, MJML (Clean-Room)

- Programme: „Newsletter gestalten“
- Vorbilder: Beefree (Zeilen und Module, Handy-Modus, Dunkelmodus-Vorschau als Annäherung), Mailchimp (neuer Builder), Brevo (EU-Anbieter, ehrlich zu den Grenzen der Dunkelmodus-Vorschau), Unlayer (Export HTML und Klartext), MJML (MIT) als technisches Vorbild für robustes E-Mail-HTML mit 600 px
- Werkzeug: Funktionsumfang aus öffentlicher Doku, abgerufen am 06.12.2026; kein fremder Code (auch kein MJML-Code), keine fremden Vorlagen oder Texte. Trendo-Stand aus dem Code und den Tests T0820b_Newsletter / T0820bGestalten_Ui (T-0820b).
- Quellen: docs.beefree.io/end-user-guide/preview-options/dark-mode-preview · beefree.io/features · mailchimp.com/de/help/design-an-email-new-builder/ · help.brevo.com/hc/en-us/articles/15417444091538 · docs.unlayer.com/docs/email-builder · documentation.mjml.io · lfd.niedersachsen.de (Merkblatt Newsletter) · ihk.de (Newsletter, § 5 DDG)

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Feste Breite 600 px, Tabellen-Layout mit Inline-Stilen (Outlook-tauglich), Handy-Anpassung per Media Query
- ✓ Blöcke: Kopf, Text, Bild, Knopf, zwei Spalten, Trennlinie, Abstand
- ✓ Vorschau hell, dunkel (mit Hinweis „Annäherung“) und Handy
- ✓ Vorschauzeile im Postfach
- ✓ Textfassung automatisch oder selbst bearbeitet; Pflicht-Fuß hängt immer an
- ✓ Pflicht-Fußzeile mit Absender, Impressum und Abmeldelink, nicht löschbar
- ✓ Prüfung vor dem Senden (Betreff, Absender, Abmeldelink, Alternativtext, Größe für Gmail)
- ✓ Export .html mit Bildordner, .eml-Entwurf (multipart, Bilder per Content-ID, List-Unsubscribe), .txt
- ✓ Testmail: als Entwurf an „E-Mails & Termine“, nur an eine Adresse, Senden erst nach „Ja“
- ◐ Bilder im Mail-Entwurf: im .eml enthalten, beim Weg über „E-Mails & Termine“ noch nicht
- ✗ Personalisierung mit Platzhaltern, Social-Block, Blöcke je Gerät ausblenden
- ✗ Versand an Listen (bewusst nicht: dafür einen Newsletter-Dienst mit Einwilligungsverwaltung nehmen)

## Bedienkonzept (Profi-Bauplan A1–A3)
Wie in Beefree: Blockliste links, Eigenschaften des gewählten Blocks in der Mitte, Umschalter Bearbeiten / hell / dunkel / Handy / Textfassung oben, Nachricht und Pflichtangaben im Inspektor. Das Senden bleibt im Mailprogramm von Trendo, nie aus dem Gestalter.

## Nächste Schritte
1. Bilder auch im Entwurf für „E-Mails & Termine“ (Inline-Anhänge im Mail-Weg)
2. Platzhalter für Vorname und Anrede mit Ersatztext
3. Block „Soziale Netzwerke“ mit eigenen, freien Symbolen
