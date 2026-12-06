# T-0821b ECHT: Geräte & Verbindung

Datum: 2026-12-06 15:40 +01:00
Teil 1 – echtes Windows, nur lesen (Nur-lesen-Ersatz lehnt jeden Eingriff ab). Gerätenamen werden nicht protokolliert.
- Bluetooth lesen (64,1 s): 2 gekoppelte Geräte, davon 1 verbunden, 0 mit Akku; Funk an, Dienst läuft; Arten: Tastatur 1, Maus 1
- Drucker lesen (1,3 s): 2 Drucker (1 virtuell), 1 Standard, 0 Aufträge, 1 WIA-Scanner; Windows verwaltet Standard: True; Befunde: 0
- Dieser PC (0,2 s): Remotedesktop möglich: True, eingeschaltet: False, Adressen: 2; mstsc vorhanden: True, ssh vorhanden: True

Teil 2 – KI: Ollama 127.0.0.1:11434 · Modell: qwen3:14b (Das größte vorhandene allgemeine Sprachmodell (8,6 GB), das in deinen Grafikspeicher (12 GB) passt.). Bedienung über die Oberfläche (Vorlage „Beispiel“, Auftragszeile, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt.

## Bluetooth: geraet.einordnen

FEHLER: kein Plan aus der KI-Antwort: ```json
[
  {"action": "dokument.setzen", "args": {"pfad": "geraete/3", "wert": {"name": "Lautsprecher Küche", "eigenerName": "Lautsprecher Küche", "art": "Lautsprecher", "notiz": "In der Küche"}}},
  {"action": "geraet.einordnen", "args": {"name": "Lautsprecher Küche"}}
]
```
