# Bilder mit KI – Testplan

Studio: Bilder mit KI (STUDIO-IMAGEAI-01) · Bereich: KI & Automatik · Seite: `bild-ki-programm` · Stand: 0.9.142 (Stand 51ca3f0)

20 Tests sprechen dieses Programm an.

- Bilder mit KI: ohne Bild-KI klarer Hinweis, gesperrte Beschreibung, Varianten mit Herkunftsnachweis, Galerie und ZIP
- T-0738 Belege: Benutzerordner (auch URL-kodiert), bloßer Benutzername, Rechnername und ANSI-Steuerfolgen werden entfernt
- T-0738 Bilder mit KI: fehlt die Bild-KI, nennt die App Programm und Modell einzeln und führt zur KI-Bibliothek
- T-0738 ECHT Bilder mit KI: Klick auf „Bilder malen“ → sd-cli dieses PCs → PNG im Projekt (nur mit TRENDO_ECHT_KI)
- T-0738 ECHT Trendo Musik: Klick auf „Erstellen“ → ACE-Step dieses PCs → 30-s-Lied in der Bibliothek (nur mit TRENDO_ECHT_KI)
- T-0738 Trendo Musik: der Hinweis unter „Erstellen“ nennt die gemessene Dauer statt „unter einer Minute“
- T-0790 KI-Bibliothek „Ausprobieren“ mit FLUX.2 klein: sd-cli bekommt --diffusion-model/--vae/--llm, 4 Schritte, cfg 1.0, 1024 × 1024, --offload-to-cpu
- T-0790 KI-Bibliothek: SDXL/SD Turbo zeigen den Stability-Lizenzhinweis deutlich auf der Karte, FLUX.2 klein steht zuerst mit „Apache-2.0“
- T-0790 Kein Automatismus: liegt nur SDXL Turbo da, fehlt der Bild-KI ein Modell – erst „Für Bilder zulassen“ (zweimal klicken) gibt es frei, mit Lizenzhinweis im Studio
- T-0790 M2: ohne Grafikkarte meldet „Bilder mit KI“ das sofort mit geschätzter Dauer; „Abbrechen“ beendet den Lauf, kein Bild, keine weiteren Bilder
- T-0790 M2b Ideenskizze (Künstlerstudio): ohne Grafikkarte Warnung mit Dauer, „Abbrechen“ beendet sd-cli
- T-0790 M2b Musik-Cover: ohne Grafikkarte Warnung mit Dauer, „Cover abbrechen“ beendet sd-cli, altes Cover bleibt
- T-0790 M2b Musikvideo: Figurenbild ohne Grafikkarte – Warnung im Status, „Abbrechen“ beendet den laufenden sd-cli-Prozess
- T-0790 M2b Storyboard (Film): ohne Grafikkarte Warnung mit Dauer, „Abbrechen“ beendet sd-cli, kein Bild
- T-0790 M2b Szenenbilder (Videos mit KI): ohne Grafikkarte Warnung mit Dauer, „Abbrechen“ – keine weiteren Szenen
- T-0790 M3/N4: Musikvideo mit zugelassenem SDXL Turbo – Lizenzhinweis im Bereich und in der Abschlussmeldung, Herkunft neben Figuren- und Startbild
- T-0790 M3: Claude-Ausweichweg „bild“ mit zugelassenem SDXL Turbo – Bild entsteht, die Rückmeldung trägt den Lizenzhinweis; mit FLUX.2 klein keiner
- T-0790 N6: nur die gekennzeichneten T-0790-Hinweise bleiben in „Einfach“ ungekürzt – ältere „…-license“-Elemente wie auf main
- T-0813 K2 M-a Bildstudio „Neuestes Bild (.png)“: schreibt auch „….png.json“ – liegt nur diese Begleitdatei schon da, bleibt sie byte-gleich und Bild und Nachweis bekommen gemeinsam „(2)“ (T-0825d)
- T-0822: ohne Knopfleiste – Hauptschritt in der Kopfzeile löst denselben Befehl aus wie der Menüeintrag, „Jetzt einrichten“ steht als Hinweiszeile und im Menü, Verlauf und Projektdaten öffnen aus dem Menü, Claude darf die Befehle weiter bedienen
