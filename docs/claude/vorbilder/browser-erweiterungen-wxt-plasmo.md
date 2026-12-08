# Vorbild-Analyse Browser-Erweiterungen (Clean-Room)

- Programme: „Browser-Erweiterungen“

Stand 08.12.2026. Grundlage sind nur öffentliche Anleitungen und Produktseiten. Kein fremder Code, keine fremden Grafiken.

| Vorbild | Was es gut macht | Daraus in Trendo |
|---|---|---|
| WXT (wxt.dev) | eine Quelle für Chrome, Edge und Firefox, Testbrowser mit eigenem Profil | ein Projekt, drei Ausgaben, Lauf mit leerem Profil |
| Plasmo (docs.plasmo.com) | Fenster, Seitenleiste, Inhaltsskript und Einstellungen als Bausteine | Ansicht „Fenster und Menüs“ |
| Extensionizr (extensionizr.com) | Manifest zusammenklicken | Manifest und Rechte entstehen aus der Auswahl |

Bewusst nicht übernommen: Nachladen von Code, Auswertung des Surfverhaltens, Zugriff auf Anmeldungen oder Verlauf, Veröffentlichen aus dem Programm.

Technik: Chrome nimmt den Startparameter `--load-extension` nicht mehr an (Ankündigung: https://groups.google.com/a/chromium.org/g/chromium-extensions/c/1-g8EFx2BBY). Trendo lädt die Testkopie über die Fernsteuerung des Browsers (`Extensions.loadUnpacked`). Am 08.12.2026 in Chrome 159 und Edge 158 ausprobiert. Firefox war auf dem PC nicht vorhanden.
