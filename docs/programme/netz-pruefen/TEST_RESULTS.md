# Sicher prüfen – Testergebnisse

Studio: Downloads & Links (SYS-03) · Bereich: System & Sicherheit · Seite: `netz-pruefen` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 20 · Fehlgeschlagen 0 · Übersprungen 1 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| SYS-03 (UI): Tabs; Prüfsumme rot/grün; Link-Warnung; Suchmaschine wirkt in Strg+K; Webnotiz in der Suche | ✓ bestanden |
| SYS-03-P06: Prüfsumme – Algorithmus erkannt, Abweichung gemeldet | ✓ bestanden |
| SYS-03-P07: Download abbrechen und fortsetzen ergibt dieselbe Prüfsumme (lokaler Testserver) | ✓ bestanden |
| SYS-03-P07: Fortsetzen-Zustand nur für dieselbe Adresse | ✓ bestanden |
| SYS-03-P08: Lesezeichen – Chrome-HTML-Import mit Ordnern, Export/Import verlustfrei | ✓ bestanden |
| SYS-03-P09/P22: Lesemodus ohne Skripte; Offline-Kopie ohne Skripte, mit Basis-Adresse | ✓ bestanden |
| SYS-03-P10/P11/P12/P25: Tor nur offiziell, Privat-Parameter je Browser, Standardbrowser lesen, Verlauf-Anleitung | ✓ bestanden |
| SYS-03-P13: Suchmaschine gespeichert, Standard DuckDuckGo, wirkt auf die Suchadresse | ✓ bestanden |
| SYS-03-P14: PDF-Befehl für Chrome/Edge (A4-Prüfung über pdfinfo) | ✓ bestanden |
| SYS-03-P14: Seite als PDF – A4, Prüfsumme im Protokoll (nur wenn Chrome/Edge da) | übersprungen |
| SYS-03-P15/P16: Echte Adressen bleiben ohne Warnung; Ziel wird erklärt | ✓ bestanden |
| SYS-03-P15/P16: Warnzeichen bei Phishing-Adressen | ✓ bestanden |
| SYS-03-P17: Formular-Hinweise (IBAN, Karte, Passwort, http) – nie Absenden | ✓ bestanden |
| SYS-03-P18/P19/P20/P21/P24: Downloads sortieren + rückgängig, Quarantäne, Defender-Auswertung, Webnotiz, Proxy | ✓ bestanden |
| SYS-03: Adressen werden sicher normalisiert (nur http/https, sonst Suche oder Ablehnung) | ✓ bestanden |
| SYS-03: Browser werden über bekannte Pfade gefunden; riskante und unfertige Downloads erkannt | ✓ bestanden |
| SYS-03: Dock-Symbol öffnet „Downloads & Links“; Adresse öffnet im Standard-Browser, javascript: abgelehnt; offline gesperrt | ✓ bestanden |
| T-0755 SYS-03 UI: „Downloads & Links“ – echter HTTP-Download (lokaler Testserver) zeigt SHA-256, vergleicht mit der Angabe, Anhalten/Fortsetzen, Verlauf bleibt; Links sammeln und im Standard-Browser öffnen | ✓ bestanden |
| T-0755 SYS-03: SHA-256 wird immer berechnet, Verlauf bleibt nach „Fertige aus der Liste nehmen“ und über Neustart; Links sammeln ohne Doppelte | ✓ bestanden |
| T-0813 E2E Netz prüfen: „In Quarantäne“ – Nein: Datei byte-gleich am Ort; Ja: weggesperrt (nicht mehr am Ort); Karte nennt die Datei | ✓ bestanden |
| T-0815 E2E Netz prüfen: „Zurücklegen“ aus der Quarantäne – Karte nennt Datei, Ursprungsordner und Datum; Nein: Quarantäne und Ordner byte-gleich; Ja: Datei wieder am Ort | ✓ bestanden |
