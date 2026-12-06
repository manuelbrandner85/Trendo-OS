# T-0821c Messung – 2026-12-06 16:21:34 +01:00

16 logische Prozessoren, .NET 10.0.15, Release-Build.

| Schritt | Zeit |
|---|---|
| 2 000 Dateien à 50 KB schreiben (Vorbereitung) | 1963 ms |
| Vergleich nach Zeit und Größe (rechts leer) | 36 ms |
| Abgleich Spiegeln (2 000 Dateien kopieren) | 4418 ms |
| Vergleich nach Zeit und Größe (alles gleich) | 42 ms |
| Vergleich nach Inhalt, Zeit und Größe gleich (kein Hash nötig) | 76 ms |
| Vergleich nach Inhalt, Zeit verschieden (SHA-256 beider Seiten, 200 MB gelesen) | 51599 ms |
| Sicherung als ZIP (mit SHA-256 je Datei) | 3963 ms |
| Stand (ZIP) prüfen | 224 ms |
| Sicherung als Ordner (mit SHA-256 je Datei) | 2042 ms |
| Stand (Ordner) prüfen | 18358 ms |
| Sicherung als ZIP, verschlüsselt (AES-256-GCM) | 4198 ms |
| verschlüsselten Stand prüfen | 553 ms |
