# Vorbild-Analyse Android-Apps und TV- & Uhr-Apps (Clean-Room)

- Programme: „Android-Apps“, „TV- & Uhr-Apps“

Stand 08.12.2026. Grundlage sind nur öffentliche Anleitungen und Produktseiten. Kein fremder Code, keine fremden Grafiken.

| Vorbild | Was es gut macht | Daraus in Trendo |
|---|---|---|
| Android Studio (developer.android.com/studio) | Vorschau in Gerätegrößen, hell/dunkel, große Schrift; Lint; signierter Bau | Gerätewahl, Farben und Schrift bis 200 %, Prüfung vor dem Export, Kotlin-Projekt mit Test und Lint |
| Kodular, MIT App Inventor (kodular.io, appinventor.mit.edu) | Bildschirme zusammenklicken, Verhalten aus Bausteinen, sofort ausprobieren | Teile auf dem Bildschirm, Regeln aus Wenn, Falls und Dann als lesbarer Satz, App läuft im Studio |
| Compose for TV (developer.android.com/training/tv) | Fokus führt durch die App, Rand 48/27 dp, große Schrift | Steuerkreuz, sichtbarer Fokusrahmen, Fokusweg mit Nummern und Prüfung, Randabstand fest eingebaut |
| Wear OS (developer.android.com/training/wearables) | runde und eckige Uhr, Krone, wenig Inhalt, dunkler Grund | drei Uhrgrößen, Tippziele ab 48 dp, Krone rollt, schwarzer Grund, Bildschirm bleibt nur an, wenn eingestellt |

Bewusst nicht übernommen: Konten, Cloud-Bau beim Anbieter, Werbe-Bausteine, Zugriff auf Kontakte, Standort oder Kamera.

Technik: AGP 9.5.3, Gradle 9.6.0 mit hinterlegter Prüfsumme, Ziel-API nach den Play-Regeln seit 31.08.2026 (Handy 36, Uhr 35, Fernseher 34). Die erzeugten Apps nutzen nur das Android-SDK, keine weiteren Bibliotheken.
