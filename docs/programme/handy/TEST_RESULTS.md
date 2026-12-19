# Handy verbinden – Testergebnisse

Studio: Handy verbinden (X-08) · Bereich: System & Sicherheit · Seite: `handy` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 21 · Fehlgeschlagen 0 · Übersprungen 2 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Handy (UI): Schritt für Schritt – Ort wählen → Code → Handy erreicht → verbunden → Bedienen erlauben; Hilfe nach 30 s mit Windows-Freigabe | ✓ bestanden |
| Handy (UI): Überall/Tailscale – installieren → anmelden → App aufs Handy; jeder Schritt erst, wenn der vorige geprüft ist | ✓ bestanden |
| Handy bedient Trendo: Bildschirmbild, Knopf antippen, Feld antippen und schreiben, Löschen | ✓ bestanden |
| Handy-App: Apps-Liste, App öffnet in Handy-Größe auf dem Handy (nicht am PC), Navigation bleibt auf dem Handy, Zurück zum Start | ✓ bestanden |
| T-0767 (UI): Kabel-Weg mit dem echten adb dieses PCs – Anzeige „möglich“, „Handy suchen“ läuft echt (ohne Handy: leere Liste) | übersprungen |
| T-0767 (UI): Lauf aufzeichnen → „Datei senden …“ an ein Handy → Entfernen → Aufzeichnung speichern; Kabel-Weg ehrlich | ✓ bestanden |
| T-0777 Katalog: im echten Register stehen SYS-04, SYS-07, CORE-04 und X-08 nicht mehr als PC_VERIFIED im Katalog | ✓ bestanden |
| T-0777 Nachbesserung: Studio-Karten und Fortschritt zeigen SYS-04, SYS-07, CORE-04, X-08 nicht mehr als „auf dem PC geprüft“ (Register unverändert) | ✓ bestanden |
| T-0814 E2E Handy: Gerät „Entfernen“ – Nein: Übertragungsordner byte-gleich, Gerät bleibt; Ja: genau dieses Gerät mit seinem Ordner weg; Karte nennt das Handy | ✓ bestanden |
| Updates: nach dem Neustart kommen die Fenster zurück und „Was ist neu?“ erscheint einmal | ✓ bestanden |
| X-08 Android-Seite: Modell/Version/Akku per adb, Bildschirmfoto und neuestes Foto nur mit Zustimmung, Handy-Temp gelöscht | ✓ bestanden |
| X-08 UI: Bildschirm, Apps und Überschriften über die WLAN-Adresse, scrcpy nur nach Frage | ✓ bestanden |
| X-08 UI: Bluetooth sucht ohne zu koppeln, adb-Einrichtung erst nach Ja | ✓ bestanden |
| X-08 UI: Handy suchen (adb), Freigabe-Hinweis, Senden erst nach Zustimmung | ✓ bestanden |
| X-08 UI: Verbindungsart, WLAN nur nach Haken, QR ohne gespeicherten Code, Wiederverbinden fragt | ✓ bestanden |
| X-08: BlueZ sucht ohne zu koppeln, koppelt nur nach Zustimmung, OBEX und Akku | übersprungen |
| X-08: Datei, Bildschirm, Apps und Überschriften nutzen dieselbe Seriennummer für Kabel und WLAN | ✓ bestanden |
| X-08: Kabel, WLAN-Adresse und TLS-Name, mDNS, Koppeln nur mit Zustimmung und nur im Heimnetz | ✓ bestanden |
| X-08: QR folgt dem Android-Text, Maske 0 hat die Format-Bits 0x5412, der Code ist fest und wurde gelesen | ✓ bestanden |
| X-08: Windows-Suche nutzt WinRT und koppelt nicht, fsquirt erst nach Zustimmung, böse Kennung fliegt raus | ✓ bestanden |
| X-08: adb und scrcpy stehen im Katalog, winget ohne --scope user, Prüfung version bzw. --version | ✓ bestanden |
| X-08: adb-Ausgabe lesen, Freigabe-Status verständlich, Senden nur mit Zustimmung und gültiger Datei | ✓ bestanden |
| X-08: bekanntes Handy nur nach Zustimmung, mDNS vor der alten Adresse, ohne Code in der Datei | ✓ bestanden |
