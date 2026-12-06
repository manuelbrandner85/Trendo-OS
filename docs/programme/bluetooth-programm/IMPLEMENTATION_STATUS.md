# Bluetooth – Umsetzungsstand

Studio: Bluetooth (STUDIO-BLUETOOTH-01) · Bereich: System & Sicherheit · Seite: `bluetooth-programm` · Stand: 0.9.139 (Stand 957c0ea)

Stufen: Geplant · In Arbeit · Implementiert · Getestet · Blockiert. „Getestet“ nur, wenn der zugehörige Test im letzten echten Lauf bestanden hat.

| Nr | Funktion | Stand | Test |
|---|---|---|---|
| BT-01 | Gekoppelte Geräte lesen mit Art, Verbindung, Akku | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| BT-02 | Sichtbare Geräte in der Nähe suchen | Implementiert | `T0821bGeraete_Ui` |
| BT-03 | Koppeln nach Vorschau und Ja (WinRT) | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| BT-04 | Entkoppeln nach Vorschau und Ja | Implementiert | `T0821b_Geraete` |
| BT-05 | Zahl/PIN-Kopplung und Zugriff verweigert ehrlich melden, Windows-Weg anbieten | Implementiert | `T0821b_Geraete` |
| BT-06 | Fehlersuche in fester Reihenfolge mit Fazit | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| BT-07 | Eigener Name, Art und Notiz bleiben beim Neulesen | Implementiert | `T0821b_Geraete` |
| BT-08 | Geräteliste als CSV (Formeln entschärft) und JSON | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| BT-09 | Import aus Windows (Get-PnpDevice) ohne Dienste und Funk-Baustein | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| BT-10 | KI ordnet Gerät ein (Vorschau, Ja, Rückgängig); erfundene Art abgelehnt | Implementiert | `T0821bGeraete_Ui` |
| BT-11 | Kinderprofile ändern nichts | Implementiert | `T0821b_Geraete, T0821bGeraete_Ui` |
| BT-12 | Bluetooth ein-/ausschalten, Treiber | Geplant | `–` |

0 von 12 Funktionen getestet.
