# T-0820a: Geld – Mahnungen, Belege & Spesen, Preise kalkulieren

**Ziel:** Drei neue Business-Studios mit echtem Fachkern, Fremdformat-Weg, KI-Fachaktion und Profi-Oberfläche: Mahnungen (`STUDIO-DUNNING-01`), Belege & Spesen (`STUDIO-EXPENSE-01`), Preise kalkulieren (`STUDIO-PRICING-01`).
**Branch:** claude/T-0820a-business
**Dateien/Bereich:**
- Fachkerne: `src/Trendo.Core/Business/Mahnung/Mahnwesen.cs`, `Business/Spesen/Spesen.cs`, `Business/Preise/Kalkulation.cs`, KI-Adapter `PromptAction/GeldStudioAdapters.cs`
- Seiten: `src/Trendo.App/MainWindow.Mahnungen.cs`, `MainWindow.Spesen.cs`, `MainWindow.Preise.cs`, gemeinsame Helfer `MainWindow.GeldStudios.cs`
- gemeinsame Listen nur mit Einträgen am Listenende (Programme, Studios, requirements.yaml, Studiobilder, `.gitattributes`)
- Tests `tests/Trendo.Core.Tests/T0820a*`, `tests/Trendo.App.Tests/T0820aGeldUiTests.cs`
- Doku `docs/programme/{mahnungen,spesen,preise}-programm/`, Belege `reports/T-0820a/`
- eine Zeile `TRENDO_SP_MODE` in `tools/Trendo.Render/Program.cs` (Ansicht für Bilder)

**Fertig, wenn:**
- [ ] Mahnungen: Stufen Erinnerung → 1. → 2. Mahnung mit Fristen, Mahngebühr, Verzugszinsen nach § 288 BGB (Basiszins als Einstellung mit Stand und Quelle), Mahn-PDF, Mahnliste (CSV), Zahlungseingang beendet den Lauf, Versand nur als E-Mail-Entwurf in „E-Mails & Termine“ nach Ja
- [ ] Belege & Spesen: Belege aus Foto, PDF oder Scan, Texterkennung lokal (Tesseract, sonst ehrlich von Hand), Kategorien und Steuersatz, Reisekosten mit Kilometer- und Verpflegungspauschale DE (Stand und Quelle), Abrechnung als PDF, Export CSV und DATEV (EXTF)
- [ ] Preise kalkulieren: Zuschlagskalkulation, Rückwärtsrechnung vom Marktpreis, Staffelpreise, Deckungsbeitrag, Break-even mit Diagramm, Variantenvergleich, Export XLSX (mit Formeln), CSV und PDF
- [ ] je Studio KI-Fachaktion (Vorschau → „Ja, behalten“ → ein Rückgängig-Schritt) mit echtem Lauf über die lokale KI
- [ ] je Studio Fremdformat geprüft (LibreOffice Calc, qpdf, strenger DATEV-Parser)
- [ ] DeadButton grün, Bilder unter `reports/T-0820a/bilder/` selbst angesehen
- [ ] je Studio mindestens ein Test, der vorher rot war (Rot-Protokoll)
- [ ] Sicherheitsprüfung der Hauptsitzung: Exporte ohne Formel-Einschleusung (CSV, XLSX), Belegpfad nur im Ordner „Spesen/Belege“ – je Fund ein vorher roter Test
- [ ] gezielte Tests grün (Zahlen in den Bericht), kein Volltest
**Nicht tun:** nichts senden, veröffentlichen oder kaufen; keine Steuerberatung versprechen; Claude nur über das Abo; nicht nach main, kein Merge, kein Release.
**Am Ende:** Branch pushen, Bericht `tasks/T-0820a-business.bericht.md`.
