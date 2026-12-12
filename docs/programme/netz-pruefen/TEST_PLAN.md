# Sicher prüfen – Testplan

Studio: Downloads & Links (SYS-03) · Bereich: System & Sicherheit · Seite: `netz-pruefen` · Stand: 0.9.142 (Stand 51ca3f0)

21 Tests sprechen dieses Programm an.

- SYS-03 (UI): Tabs; Prüfsumme rot/grün; Link-Warnung; Suchmaschine wirkt in Strg+K; Webnotiz in der Suche
- SYS-03-P06: Prüfsumme – Algorithmus erkannt, Abweichung gemeldet
- SYS-03-P07: Download abbrechen und fortsetzen ergibt dieselbe Prüfsumme (lokaler Testserver)
- SYS-03-P07: Fortsetzen-Zustand nur für dieselbe Adresse
- SYS-03-P08: Lesezeichen – Chrome-HTML-Import mit Ordnern, Export/Import verlustfrei
- SYS-03-P09/P22: Lesemodus ohne Skripte; Offline-Kopie ohne Skripte, mit Basis-Adresse
- SYS-03-P10/P11/P12/P25: Tor nur offiziell, Privat-Parameter je Browser, Standardbrowser lesen, Verlauf-Anleitung
- SYS-03-P13: Suchmaschine gespeichert, Standard DuckDuckGo, wirkt auf die Suchadresse
- SYS-03-P14: PDF-Befehl für Chrome/Edge (A4-Prüfung über pdfinfo)
- SYS-03-P14: Seite als PDF – A4, Prüfsumme im Protokoll (nur wenn Chrome/Edge da)
- SYS-03-P15/P16: Echte Adressen bleiben ohne Warnung; Ziel wird erklärt
- SYS-03-P15/P16: Warnzeichen bei Phishing-Adressen
- SYS-03-P17: Formular-Hinweise (IBAN, Karte, Passwort, http) – nie Absenden
- SYS-03-P18/P19/P20/P21/P24: Downloads sortieren + rückgängig, Quarantäne, Defender-Auswertung, Webnotiz, Proxy
- SYS-03: Adressen werden sicher normalisiert (nur http/https, sonst Suche oder Ablehnung)
- SYS-03: Browser werden über bekannte Pfade gefunden; riskante und unfertige Downloads erkannt
- SYS-03: Dock-Symbol öffnet „Downloads & Links“; Adresse öffnet im Standard-Browser, javascript: abgelehnt; offline gesperrt
- T-0755 SYS-03 UI: „Downloads & Links“ – echter HTTP-Download (lokaler Testserver) zeigt SHA-256, vergleicht mit der Angabe, Anhalten/Fortsetzen, Verlauf bleibt; Links sammeln und im Standard-Browser öffnen
- T-0755 SYS-03: SHA-256 wird immer berechnet, Verlauf bleibt nach „Fertige aus der Liste nehmen“ und über Neustart; Links sammeln ohne Doppelte
- T-0813 E2E Netz prüfen: „In Quarantäne“ – Nein: Datei byte-gleich am Ort; Ja: weggesperrt (nicht mehr am Ort); Karte nennt die Datei
- T-0815 E2E Netz prüfen: „Zurücklegen“ aus der Quarantäne – Karte nennt Datei, Ursprungsordner und Datum; Nein: Quarantäne und Ordner byte-gleich; Ja: Datei wieder am Ort
