# Vorbild-Analyse Brettspiele entwerfen: nanDECK, Component.Studio, Tabletop-Werkzeuge (Clean-Room)

- Programme: „Brettspiele entwerfen“
- Vorbilder: nanDECK und Component.Studio (proprietär), dazu Tabletop-Werkzeuge zum Probespielen am Bildschirm. Nur Funktionsumfang und Bedienung – kein Code, keine Grafiken, keine Texte, keine Spiele übernommen.
- Quellen (abgerufen 07.12.2026): nandeck.com (gelesen, Version 1.29.1 vom Oktober 2026) · component.studio (nur als Suchauszug). Tabletop-Werkzeuge wurden nicht nachgesehen; was hier zu ihnen steht, ist allgemeines Fachwissen.
- Werkzeug: keines. Eigener Kern in C# (`src/Trendo.Core/Spiele/Brett/`). Haupt-Vorbild: nanDECK.

## Was die Vorbilder ausmacht
| Vorbild | Stärke | Beobachtbar über |
|---|---|---|
| nanDECK | ganze Kartensätze aus einer Tabelle, PDF mit Schnittmarken und Duplex, Sechseckraster | Webseite |
| Component.Studio | Vorlage im Programm bearbeiten, Daten aus CSV, Bilder und Druck-PDF | Suchauszug |
| Tabletop-Werkzeuge | Entwurf am Bildschirm probespielen, bevor gedruckt wird | Fachwissen |

## Funktionen eines Profi-Programms – Stand in Trendo
✓ vorhanden · ◐ teilweise · ✗ fehlt

- ✓ Spielplan in Millimetern mit Quadrat- und Sechseckraster
- ✓ Karten, Plättchen und Marker aus Vorlage und Tabelle, CSV
- ✓ Eigene Symbole und SVG
- ✓ Regelheft mit Prüfung auf Lücken
- ✓ Genaue Chancen für Würfel, Beutel und Stapel
- ✓ Testpartie an einem PC mit Zugprotokoll
- ✓ Simulation mit fester Saat und Streubereich
- ✓ Druckbogen mit Beschnitt, Schnittmarken und Rückseiten, Schachtel, 3D-Teile
- ✓ KI schreibt eine Kartenserie (Vorschau, „Ja, behalten“, ein Rückgängig-Schritt)
- ◐ Vorlage: Text, Symbol und Fläche, keine Fotos auf Karten
- ◐ Simulation: Regeln aus Bausteinen, keine Spielzüge mit Entscheidungen
- ✗ Gemeinsam über das Netz probespielen
- ✗ Bestellung bei einer Druckerei

## Bedienkonzept (wie nanDECK, aber ohne Skript)
Neun Ansichten vom Plan bis zum 3D-Teil. Links Auswahl oder Einstellungen, daneben die Zeichnung in echten Maßen. Eine goldene Hauptaktion zeigt den nächsten Schritt.

## Nächste Schritte
1. Bögen auf einem echten Drucker ausdrucken und nachmessen
2. Fotos und eigene Bilder auf Karten
3. Entscheidungen in der Simulation (einfache Spielweisen)
