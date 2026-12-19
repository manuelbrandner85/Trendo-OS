# Naturwissenschaft – Testergebnisse

Studio: Naturwissenschaft (STUDIO-SCIENCE-01) · Bereich: Wissen & Lernen · Seite: `naturwissenschaft-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 52 · Fehlgeschlagen 0 · Übersprungen 2 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| T-0781 ECHT: lokale KI (Ollama) übersetzt Textaufgaben – Mathe-Helfer (Rechteck) und Naturwissenschaft (Glucose), gerechnet vom Kern, Rückgängig (nur mit TRENDO_T0781_ECHT) | übersprungen |
| T-0781 FREMD: Aufgabenblatt aus LibreOffice (Text) über die Oberfläche einlesen, rechnen, als PDF/Markdown exportieren; Laborheft als CSV/PDF – Dateien für die Gegenprobe im Fremdprogramm (nur mit TRENDO_T0781_FREMD) | übersprungen |
| T-0781 Gegenprüfung (Einfrieren): Riesenaufgabe hält die Oberfläche nicht an – klare Meldung, nichts angelegt; unsichere Probe wird gelb („?“) angezeigt | ✓ bestanden |
| T-0781 Gegenprüfung (MITTEL): fertige Ergebnisse wie „x + 0 = 5“ und „1x = 5“ lehnt die Sperre ab; Löschen/Kopieren sind für die KI gesperrt (KI ersetzt) | ✓ bestanden |
| T-0781 Mathe-Helfer: Absturz vor dem Speichern – die automatische Sicherung (20-s-Takt der Hülle) bringt die Rechnungen zurück | ✓ bestanden |
| T-0781 Mathe-Helfer: Aufgabenblatt aus einer Fremddatei (Text) über „Aufgabenblatt öffnen …“ – jede Zeile gerechnet, Unverständliches übergangen, Datei unverändert | ✓ bestanden |
| T-0781 Mathe-Helfer: Fehler verständlich, nichts wird angelegt; Entf und Rechtsklick „Kopieren“ wirken | ✓ bestanden |
| T-0781 Mathe-Helfer: KI übersetzt eine Textaufgabe – Vorschau ändert nichts, „Ja, behalten“ legt die vom Kern gerechnete Rechnung an (ein Rückgängig-Schritt), Rückgängig nimmt sie heraus (KI ersetzt) | ✓ bestanden |
| T-0781 Mathe-Helfer: die KI darf kein Ergebnis liefern – „x = 5“ und direkt gesetzte Rechnungen werden abgelehnt, das Dokument bleibt unverändert (KI ersetzt) | ✓ bestanden |
| T-0781 Mathe-Helfer: leeres Rechenblatt → Aufgabe tippen → „Rechnen“ → Ergebnis, Lösungsweg, Probe und Graph; Rückgängig; Export PDF, LaTeX, Markdown | ✓ bestanden |
| T-0781 Naturwissenschaft: KI übersetzt „Wie lange fällt ein Stein aus 20 m?“ in die Formel – gerechnet vom Programm, ein Rückgängig-Schritt; Faktoren der KI werden abgelehnt (KI ersetzt) | ✓ bestanden |
| T-0781 Naturwissenschaft: Periodensystem anklicken → Steckbrief; Reaktion, Molmasse, Physik und Einheiten → „Ins Laborheft“; Export PDF und CSV | ✓ bestanden |
| T-0781 Studios eingebunden: Katalog (Wissen & Lernen), Symbol, Profil, Team, Fähigkeiten, KI-Fachaktion, Bild | ✓ bestanden |
| T-0829c Barrierefreiheit: jedes bedienbare Element beider Arbeitsflächen hat einen vorlesbaren Namen und ist mit der Tastatur erreichbar, in allen Ansichten | ✓ bestanden |
| T-0829c Grenzen: CSV des Laborhefts – Notizen mit =, +, -, @, Tab und Zeilenumbruch werden Text, echte Zahlen bleiben Zahlen | ✓ bestanden |
| T-0829c Grenzen: Mathe-Helfer öffnet ein präpariertes Dokument, zeigt Meldungen, hängt nicht und rechnet danach normal weiter; der Text im Dokument bleibt | ✓ bestanden |
| T-0829c Grenzen: Naturwissenschaft öffnet ein präpariertes Dokument in jedem Bereich und zeigt Meldungen | ✓ bestanden |
| T-0829c Natur: Aggregatzustand bei jeder Temperatur – der Regler färbt sofort um; Temperatur bleibt gespeichert, ohne Rückgängig-Schritt | ✓ bestanden |
| T-0829c Natur: Färben nach allen Eigenschaften – Skala vom kleinsten bis zum größten Wert, Unbekanntes grau, Schrift immer ≥ 4,5:1 (hell und dunkel); Rückgängig; alte Befehle bleiben | ✓ bestanden |
| T-0829c Natur: Isotope mit Häufigkeit und Halbwertszeit; Verbindungen zu gewählten Elementen, Klick rechnet die Molmasse | ✓ bestanden |
| T-0829c Natur: Klick auf ein Element zeigt Steckbrief mit Messwerten, ohne die Seite neu aufzubauen; Unbekanntes heißt „unbekannt“ | ✓ bestanden |
| T-0829c Natur: Laborheft – Notiz schreiben, verschieben, löschen, alles rückgängig; Notizen stehen in Markdown, CSV und PDF | ✓ bestanden |
| T-0829c Natur: Periodensystem mit Pfeiltasten (Lücken werden übersprungen), genau ein Tabulator-Halt; in „Einfach“ ist die ganze Tabelle da und anklickbar | ✓ bestanden |
| T-0829c Natur: Periodensystem und Rechner passen in jedem Bedienstil, hell und dunkel, klein und groß, leer und mit Inhalt | ✓ bestanden |
| T-0829c Natur: Stoffmengen – begrenzender Stoff, Rest und Ausbeute; falsche Menge wird gemeldet; Eintrag bleibt nach dem Speichern rechenbar | ✓ bestanden |
| T-0829c Natur: Suche hebt Treffer hervor, Enter wählt, Esc leert; Unsinn wird verständlich gemeldet und bleibt zum Verbessern stehen | ✓ bestanden |
| T-0829c Natur: Text, den das Feld noch nicht gemeldet hat, wird über OffeneEingaben auf jedem Weg übernommen | ✓ bestanden |
| T-0829c Natur: altes Laborheft lädt unverändert, alle Einträge rechnen wie bisher; Formelliste mit Suche; die Rechner melden sich nicht als Arbeitsfläche | ✓ bestanden |
| T-0829c Natur: der erste Klick nach dem Tippen wirkt; sehr langer Text friert nichts ein und wird verständlich beantwortet | ✓ bestanden |
| T-0829c Natur: offener Text in Notiz, Titel und Rechner geht auf keinem Weg verloren; zwei offene Laborhefte bleiben getrennt | ✓ bestanden |
| T-0829c Öffnen: beide Programme bauen Seite und Layout zügig auf (warm, Mittelwert aus 7; Grenze großzügig wegen paralleler Last) | ✓ bestanden |
| T-0829c2 (10): Vorhergesagte Werte tragen im Periodensystem einen Stern mit Erklärung, gemessene nicht | ✓ bestanden |
| T-0829c2 (11): Statistik „1.000; 2.000“ sagt, wie gelesen wurde; ein Klick nimmt die andere Lesart | ✓ bestanden |
| T-0829c2 (11): „1.000 g“ bei Stoffmengen, Einheiten und Physik: sichtbar erklärt, ein Klick für die andere Lesart | ✓ bestanden |
| T-0829c2 (2): An einer Sprungstelle steht keine senkrechte Verbindungslinie, und der Sprung wird abgelesen (braucht echtes Zeichnen) | ✓ bestanden |
| T-0829c2 (2): Gekrümmte Kurven sind rund, nicht eckig – die Linie liegt überall auf der Funktion (braucht echtes Zeichnen) | ✓ bestanden |
| T-0829c2 (3): „Wert an einer Stelle“ sagt „nicht definiert“, wo die Funktion nicht definiert ist | ✓ bestanden |
| T-0829c2 (5): Viele schwere Funktionen – Öffnen, Auswählen und Zoomen halten die Oberfläche höchstens 200 ms am Stück an | ✓ bestanden |
| T-0829c2 (6): Laborheft- und Rechnungsliste sind in jedem Stil mit mindestens 4,5:1 lesbar – auch gewählt und beim Darüberfahren | ✓ bestanden |
| T-0829c2 (7): Foto- und Rechenergebnis von A erscheinen nie in B; zurück in A stehen sie dort | ✓ bestanden |
| T-0829c2 (7): Schließt man das Dokument beim Foto-Lesen, bleibt „Liest das Foto …“ nicht stehen | ✓ bestanden |
| T-0829c2: Ein getipptes Zeichen in einem gekürzt gezeigten Text verwirft den Rest nicht; „ganz bearbeiten“ lädt alles | ✓ bestanden |
| T-0829c2: null und Fremdes in „rechnungen“ und „eintraege“ werden als beschädigt gemeldet; die Arbeitsfläche bleibt, das Original auch | ✓ bestanden |
| T-0829c2: „und N weitere“ zählt auch Stellen, die wegen der Menge gar nicht in der Liste stehen | ✓ bestanden |
| T-0829c3 (2): Der Knopf „Rückgängig“ holt den alten Text in der Eingabezeile zurück, „Wiederholen“ den neuen | ✓ bestanden |
| T-0829c3 (2): Gegenprobe – im gewöhnlichen Feld nimmt Strg+Z weiter die eigene Eingabe zurück, keinen anderen Schritt | ✓ bestanden |
| T-0829c3 (2): „neu schreiben“ lässt sich zurücknehmen – mit Strg+Z im Feld, auch nach neuem Text; Wiederholen bringt den neuen Text wieder | ✓ bestanden |
| T-0829c3 (4): floor(x) wird mit einer Meldung abgelehnt, ohne Regler anzulegen; tanh(x) wird gezeichnet | ✓ bestanden |
| T-0829c3 (5): Der Knopf für gekürzte Texte ist klein, verdeckt den Text nicht und liegt nicht in der Mitte | ✓ bestanden |
| T-0829c3 (6): Steckbrief und Laborheft nennen Ts und Og „vorhergesagt“, Chlor nicht | ✓ bestanden |
| T-0829c3 (Sicherheit) Fremdes Dokument mit fernem, schmalem oder ungültigem Ausschnitt: die Graphfläche öffnet mit einem brauchbaren Bereich | ✓ bestanden |
| T-0829c3 (Sicherheit) Graphfläche lehnt Ausschnitte ab, die für ihre Größenordnung zu schmal oder keine Zahlen sind | ✓ bestanden |
| T-0829c3 (Sicherheit) Hineinzoomen hält an der Genauigkeitsgrenze an: die Stelle unter dem Mauszeiger bleibt, nichts springt, Herauszoomen geht weiter | ✓ bestanden |
| T-0829c3 (Sicherheit) Kleiner Graph im Rechenweg und im Rechner: ferne und schmale Bereiche sowie riesige Werte werden gezeichnet statt einzufrieren | ✓ bestanden |
