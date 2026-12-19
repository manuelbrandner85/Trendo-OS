# Mathe-Helfer – Testergebnisse

Studio: Mathe-Helfer (STUDIO-MATH-01) · Bereich: Wissen & Lernen · Seite: `mathe-helfer-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 69 · Fehlgeschlagen 0 · Übersprungen 2 · nicht im Lauf 0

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
| T-0829c Mathe: Arbeitsfläche meldet sich auch leer; die Graphfläche sagt Bildschirmlesern, was zu sehen ist; in „Einfach“ sind Zeichnen, Zoom und Regler da | ✓ bestanden |
| T-0829c Mathe: Arbeitsfläche passt in jedem Bedienstil, hell und dunkel, klein und groß, leer und mit Inhalt | ✓ bestanden |
| T-0829c Mathe: Enter zeichnet „f(x) = x² − 4“ – Algebra-Liste, Kurve, Nullstellen und Tiefpunkt abgelesen; Aufgaben werden weiter gerechnet | ✓ bestanden |
| T-0829c Mathe: Foto einlesen – erkannte Zeilen werden nur angeboten, gerechnet wird erst nach dem Prüfen; ohne Texterkennung klare Meldung (Erkennung ersetzt) | ✓ bestanden |
| T-0829c Mathe: Matrizen und Statistik rechnen, „Warum?“ erklärt den Schritt; Export enthält Graphfläche und Rechnungen; Bild der Graphfläche als PNG | ✓ bestanden |
| T-0829c Mathe: Mausrad zoomt zum Mauszeiger, Ziehen verschiebt, Umschalt nur waagerecht, „Start“ und Pos1 zurück; Ausschnitt bleibt gespeichert, ohne Rückgängig-Schritt | ✓ bestanden |
| T-0829c Mathe: Objekt ausblenden, umfärben, Festlegung ändern, Ableitung zeichnen, löschen – alles mit Rückgängig; gebrauchte Objekte werden benannt | ✓ bestanden |
| T-0829c Mathe: Polstelle, Definitionslücke, ungültige und im Kreis verweisende Eingaben – richtig abgelesen bzw. verständlich gemeldet, nichts wird angelegt | ✓ bestanden |
| T-0829c Mathe: Punkt mit der Maus ziehen – Koordinaten und abhängiger Kreis folgen, ein Rückgängig-Schritt; Punkt auf der Kurve bleibt auf ihr; Pfeiltasten | ✓ bestanden |
| T-0829c Mathe: Text, den das Feld noch nicht gemeldet hat, wird über OffeneEingaben auf jedem Weg übernommen | ✓ bestanden |
| T-0829c Mathe: altes Rechenblatt (ohne Objekte) lädt unverändert, alle Rechnungen und der Export bleiben; Klick auf Funktion und leere Fläche wechselt die Ansicht rechts | ✓ bestanden |
| T-0829c Mathe: der erste Klick nach dem Tippen wirkt; gültige Festlegungen gelten sofort, zusammen ein Rückgängig-Schritt | ✓ bestanden |
| T-0829c Mathe: offener Text in Eingabezeile, Festlegung und Titel geht auf keinem Weg verloren | ✓ bestanden |
| T-0829c Mathe: unbekannter Buchstabe legt einen Schieberegler an; Regler ändert die Kurve, ein Rückgängig-Schritt; Bereich einstellbar, ungültiger Bereich wird gemeldet | ✓ bestanden |
| T-0829c Mathe: „Zeichnen“ legt bei einer Gleichung beide Seiten an, die Schnittpunkte sind die Lösungen; „Rechnen“ löst dieselbe Gleichung | ✓ bestanden |
| T-0829c Öffnen: beide Programme bauen Seite und Layout zügig auf (warm, Mittelwert aus 7; Grenze großzügig wegen paralleler Last) | ✓ bestanden |
| T-0829c2 (10): Vorhergesagte Werte tragen im Periodensystem einen Stern mit Erklärung, gemessene nicht | ✓ bestanden |
| T-0829c2 (11): Statistik „1.000; 2.000“ sagt, wie gelesen wurde; ein Klick nimmt die andere Lesart | ✓ bestanden |
| T-0829c2 (11): „1.000 g“ bei Stoffmengen, Einheiten und Physik: sichtbar erklärt, ein Klick für die andere Lesart | ✓ bestanden |
| T-0829c2 (2): An einer Sprungstelle steht keine senkrechte Verbindungslinie, und der Sprung wird abgelesen (braucht echtes Zeichnen) | ✓ bestanden |
| T-0829c2 (2): Ausdünnen der Linie – kein Punkt liegt mehr als 0,1 Pixel neben der gezeichneten Linie, Gerades wird trotzdem kurz | ✓ bestanden |
| T-0829c2 (2): Der Linienzug der Kurve ist an Sprungstelle und Polstelle unterbrochen | ✓ bestanden |
| T-0829c2 (2): Gekrümmte Kurven sind rund, nicht eckig – die Linie liegt überall auf der Funktion (braucht echtes Zeichnen) | ✓ bestanden |
| T-0829c2 (3): „Wert an einer Stelle“ sagt „nicht definiert“, wo die Funktion nicht definiert ist | ✓ bestanden |
| T-0829c2 (5): Dokument schließen und Dokumentwechsel brechen die Untersuchung ab; sie landet nie im anderen Dokument | ✓ bestanden |
| T-0829c2 (5): Reicht die gemeinsame Zeit nicht, steht das auf der Graphfläche und in der Liste – alle Kurven bleiben da | ✓ bestanden |
| T-0829c2 (5): Viele schwere Funktionen – Öffnen, Auswählen und Zoomen halten die Oberfläche höchstens 200 ms am Stück an | ✓ bestanden |
| T-0829c2 (5): „Graph als Bild speichern“ wartet auf die Untersuchung; geschlossenes Dokument: kein Bild, keine Meldung; leere Fläche: verständliche Meldung | ✓ bestanden |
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
| T-0829c4 (3) Dokument mit gespeicherter Ableitung von cot(cot(cot(cot(x)))) öffnet sofort; der Graph kommt nach | ✓ bestanden |
| T-0829c4 (6) Diagramm in der Tabelle: riesige, winzige und gleiche Zahlen werden gezeichnet statt einzufrieren | ✓ bestanden |
| T-0829c4 (6) Fräsbahn: weit entfernte, riesige und ungültige Koordinaten werden gezeichnet statt einzufrieren | ✓ bestanden |
| T-0829c4 (6) Wellenform: überlange, winzige und ungültige Längen sowie sehr schmale Fenster werden gezeichnet statt einzufrieren | ✓ bestanden |
| T-0829c5 (2) Kommt das Ergebnis von „Rechnen“ später, bleibt das inzwischen Getippte mit Fokus, Cursor und Auswahl | ✓ bestanden |
| T-0829c5 (2, 3) Wird der langsame Graph fertig, bleiben Fokus, Cursor und Auswahl; die Seite wird nicht neu aufgebaut | ✓ bestanden |
| T-0829c5 (2, 3) Wird die gespeicherte Rechnung fertig, bleiben Fokus, Cursor und Auswahl; nur Liste, Rechenweg und Statuszeile werden neu | ✓ bestanden |
| T-0829c5 (4) Meldung und Rechenweg sagen „nicht definiert“ bzw. „zu groß für eine Dezimalzahl“, nicht „Probe nicht bestanden“ | ✓ bestanden |
| T-0829c6 Eingabezeile: Winkel in Grad, große Zwischenwerte und 0⁰ mit richtigem Ergebnis und ohne rote Probe | ✓ bestanden |
| T-0829c6 Eingabezeile: tan(π/2) und Verwandte zeigen „nicht definiert“ | ✓ bestanden |
