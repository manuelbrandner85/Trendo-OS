# Social Media planen – Anforderungen (Clean-Room)

Freigabe: Paket T-0820c „Kunden & Reichweite“ (Paket-Brief 0820, 06.12.2026). Id `STUDIO-SOCIAL-01`, Programm „Social Media planen“.

## Vorbilder (nur Verhalten und Bedienung, kein Code, keine Grafiken)

| Vorbild | Warum | Lizenz / Zugang | Quelle (Stand 06.12.2026) |
|---|---|---|---|
| Buffer | Ideen-Spalte, Kalender, ein Beitrag für mehrere Kanäle | proprietär, Konto | buffer.com, Hilfe-Center |
| Later | Monatskalender, Bild je Kanal zuschneiden | proprietär, Konto | later.com, Hilfe-Center |
| Hootsuite | Status-Folge und Planung je Kanal | proprietär, Konto | hootsuite.com |
| Hilfe- und Entwicklerseiten der Netzwerke | Zeichen-, Hashtag- und Bildgrenzen | öffentlich | je Kanal im Programm (Quelle und Stand) |

## Anforderungen

| ID | Funktion | Erwartetes Verhalten | Prüfung | Stufe |
|---|---|---|---|---|
| SOC-01 | Plan als Daten | Beiträge, Kanäle, Termin, Status, Bild, Hashtag-Gruppen als JSON speicherbar und ladbar | Core `T0820c_Social` (Speichern und Laden) | 1 |
| SOC-02 | Zeichen je Kanal | Emoji und Umlaut je ein Zeichen; Links bei X und Mastodon 23 | Core `T0820c_Social` | 1 |
| SOC-03 | Prüfung | zu langer Text, zu viele Hashtags, zu langer Pinterest-Titel, Bildformat, fehlender Termin | Core `T0820c_Social` | 1 |
| SOC-04 | Status-Folge | Idee → Entwurf → geplant → erledigt; „geplant“ nur ohne Fehler und mit Termin | Core `T0820c_Social` | 1 |
| SOC-05 | Erinnerung | „geplant“ trägt Termin mit Erinnerung in „E-Mails & Termine“ ein, „erledigt“ nimmt sie heraus | UI `T0820cKunden_Ui` | 1 |
| SOC-06 | Bild je Kanal | Zuschnitt aus der Mitte auf das Kanalformat, Original bleibt | Core `T0820c_Social`, UI `T0820cKunden_Ui` | 1 |
| SOC-07 | ICS | nur geplante Beiträge, mit VALARM, liest sich zurück | Core `T0820c_Social` | 1 |
| SOC-08 | CSV | Semikolon, UTF-8 mit BOM, mehrzeilige Felder; Import nennt unlesbare Zeilen mit Grund | Core `T0820c_Social` | 1 |
| SOC-09 | KI-Entwurf | „beitrag.entwerfen“ legt einen Entwurf an (Vorschau, Rückgängig), lehnt zu lange Texte ab statt zu kürzen | UI `T0820cKunden_Ui` (KI ersetzt) und Echtlauf lokale KI | 1 |
| SOC-10 | Nichts veröffentlichen | keine Anmeldung bei Netzwerken; nur „Text kopieren und Bild öffnen“ | Adapter-Test, Code-Durchsicht | 1 |

## Nicht gebaut (nächste Schritte)
- Automatisches Posten und Auswertung (braucht Netzwerk-Konten, nur nach ausdrücklichem Ja)
- Wiederkehrende Beiträge, Team-Freigabe
