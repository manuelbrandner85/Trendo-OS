# T-0821c Messung – 2026-12-06 16:19:42 +01:00

16 logische Prozessoren, .NET 10.0.15, Release-Build.

| Schritt | Zeit |
|---|---|
| 2 000 Dateien à 50 KB schreiben (Vorbereitung) | 1763 ms |
| Vergleich nach Zeit und Größe (rechts leer) | 60 ms |
| Abgleich Spiegeln (2 000 Dateien kopieren) | 4474 ms |
| Vergleich nach Zeit und Größe (alles gleich) | 32 ms |
| Vergleich nach Inhalt, Zeit und Größe gleich (kein Hash nötig) | 62 ms |
| Vergleich nach Inhalt, Zeit verschieden (SHA-256 beider Seiten, 200 MB gelesen) | 61455 ms |
| Sicherung als ZIP (mit SHA-256 je Datei) | 5464 ms |
| Stand (ZIP) prüfen | 350 ms |
| Sicherung als Ordner (mit SHA-256 je Datei) | 3042 ms |
| Stand (Ordner) prüfen | 25441 ms |
| Sicherung als ZIP, verschlüsselt (AES-256-GCM) | 2775 ms |
| verschlüsselten Stand prüfen | 337 ms |
