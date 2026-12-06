# T-0820b Fremdprüfung

- visitenkarte-druck.pdf SHA-256 a48897c39de860550d03505c3427132037c6177a0893a4211d80911249d9b3c9
- newsletter.eml SHA-256 7d956791ca5ee4da7fb1a10e5c2532414de8e069c1b9f834e12bfa73a2fde1b3

## qpdf --check
```
checking reports/T-0820b/fremd\visitenkarte-druck.pdf
PDF Version: 1.7
File is not encrypted
File is not linearized
WARNING: reports/T-0820b/fremd\visitenkarte-druck.pdf (offset 678): input stream is complete but output may still be valid
WARNING: reports/T-0820b/fremd\visitenkarte-druck.pdf (offset 2291): input stream is complete but output may still be valid
WARNING: reports/T-0820b/fremd\visitenkarte-druck.pdf (offset 2707): input stream is complete but output may still be valid
WARNING: reports/T-0820b/fremd\visitenkarte-druck.pdf (offset 24265): input stream is complete but output may still be valid
WARNING: reports/T-0820b/fremd\visitenkarte-druck.pdf (offset 678): input stream is complete but output may still be valid
WARNING: reports/T-0820b/fremd\visitenkarte-druck.pdf (offset 2291): input stream is complete but output may still be valid
qpdf: operation succeeded with warnings
```
- OK: qpdf --check Rückgabe 3 (3 = Erfolg mit Warnungen; die Warnungen betreffen die Flate-Ströme von PDFsharp, wie in T-0779 belegt)
## qpdf --json (Seitenboxen)
- {'/MediaBox': [0, 0, 286.299, 201.26], '/BleedBox': [14.173, 14.173, 272.126, 187.087], '/TrimBox': [22.677, 22.677, 263.622, 178.583]}
- {'/MediaBox': [0, 0, 286.299, 201.26], '/BleedBox': [14.173, 14.173, 272.126, 187.087], '/TrimBox': [22.677, 22.677, 263.622, 178.583]}
- OK: 2 Seiten mit Boxen
## pypdf
- Seite 1: TrimBox 85.0×55.0 mm, BleedBox 91.0×61.0 mm, MediaBox 101.0×71.0 mm
- OK: Seite 1 TrimBox = 85×55 mm
- OK: Seite 1 BleedBox = 91×61 mm (3 mm Beschnitt)
- OK: Seite 1 MediaBox größer als BleedBox (Platz für Schnittmarken)
- Seite 2: TrimBox 85.0×55.0 mm, BleedBox 91.0×61.0 mm, MediaBox 101.0×71.0 mm
- OK: Seite 2 TrimBox = 85×55 mm
- OK: Seite 2 BleedBox = 91×61 mm (3 mm Beschnitt)
- OK: Seite 2 MediaBox größer als BleedBox (Platz für Schnittmarken)
## pdftotext
```
Erika Muster

Grafikdesign und Druck

Musterstraße 1 · 12345 Musterstadt
0123 456789 · erika@example.org
Gestaltung, die man anfassen kann.
```
- OK: pdftotext liest Text aus dem PDF
## Python email (policy.default)
- Content-Type: multipart/alternative
- Subject: Neu im Hofladen: Wintergemüse und Adventsmarkt
- From: Hofladen Muster <post@example.org>
- List-Unsubscribe: <https://example.org/newsletter/abmelden>
- Teile: ['multipart/alternative', 'text/plain', 'multipart/related', 'text/html', 'image/png']
- OK: Wurzel multipart/alternative
- OK: Text, HTML und related-Teil vorhanden
- OK: Bild als eigener Teil
- OK: HTML mit Tabellen und 600 px
- OK: Abmeldelink in Text und HTML
- OK: Content-ID im HTML referenziert (1)
- OK: List-Unsubscribe-Kopfzeile gesetzt

Ergebnis: alle Prüfungen bestanden
