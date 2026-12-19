# Eigene KI trainieren – Testergebnisse

Studio: Eigene KI trainieren (STUDIO-TRAIN-01) · Bereich: KI & Automatik · Seite: `ki-trainieren-programm` · Stand: 0.9.154 (Stand 8272234)

Lauf: `api.trx, kern.trx, gruppe-1.trx, gruppe-10.trx, gruppe-11.trx, gruppe-12.trx, gruppe-2.trx, gruppe-3.trx, gruppe-4.trx, gruppe-5.trx, gruppe-6.trx, gruppe-7.trx, gruppe-8.trx, gruppe-9.trx`

Bestanden 60 · Fehlgeschlagen 0 · Übersprungen 0 · nicht im Lauf 0

| Test | Ergebnis |
|---|---|
| Eigene KI trainieren: Beispiel trainieren, Genauigkeit und Verwechslungstabelle, Ausprobieren mit Sicherheit, Änderung verlangt neues Training, Modell und CSV laden, Exporte | ✓ bestanden |
| T-0740 Eigene KI ohne Modell: Einordnen sagt, was fehlt, statt etwas zu raten | ✓ bestanden |
| T-0740 Eigene KI: Beispiel trainieren, CSV aus dem Repo einordnen (Knopf), Vorschau, Speichern als CSV mit BOM, Rückgängig, Ordner einordnen, Ablegen, Menü und Rechtsklick | ✓ bestanden |
| T-0740 Eigene KI: „Abbrechen“ hält einen großen Stapel mitten im Lauf an, Fortschritt sichtbar, nichts wird übernommen | ✓ bestanden |
| T-0740 Gegenprüfung: CSV aus deutschem Excel (Windows-1252) – Umlaute kommen richtig an, kein Ersatzzeichen | ✓ bestanden |
| T-0740 Gegenprüfung: CSV ohne Kopf, erstes Wort „Rechnung“ – bleibt Datenzeile; Schalter „Erste Zeile ist Überschrift“ ordnet neu ein | ✓ bestanden |
| T-0740 Gegenprüfung: Hervorhebung und Ausfüllen nutzen dieselbe Lücken-Regel | ✓ bestanden |
| T-0740 Gegenprüfung: große CSV einordnen, danach kleine Änderung – Dokument und Rückgängig-Schnappschuss bleiben klein, Rückgängig nimmt den Verweis zurück, Export hat alle Zeilen | ✓ bestanden |
| T-0740 Gegenprüfung: in „Einfach“ speichert Datei ▸ Exportieren ▸ „Vorhersagen (.csv)“ die echte Datei (Ersatzweg für den Knopf) | ✓ bestanden |
| T-0740 Gegenprüfung: nach erneutem Training sagen die alten Vorhersagen „mit älterem Modell erstellt“ | ✓ bestanden |
| T-0740 Gegenprüfung: über 50 000 Zeilen – Meldung und Vorschau sagen „nur die ersten 50.000 von …“ | ✓ bestanden |
| T-0740 KI-Anweisungen: Texteditor – Tippen, Rückgängig im Feld (Knopf und Rechtsklick), „Lücke einfügen“ als ein Schritt, Lücken hervorgehoben, Speichern | ✓ bestanden |
| T-0740 KI-Anweisungen: Vorlage als .md speichern, ändern, einlesen → Rückfrage → Ersetzen (neue Version) und Als Kopie; Alle als .json; Ablegen | ✓ bestanden |
| T-0829b Training: Beispiel mit F2 bearbeiten, Esc verwirft, Entf entfernt; Kategorie löschen und mit Strg+Z zurückholen | ✓ bestanden |
| T-0829b Training: Beispiel mit der Maus in eine andere Kategorie ziehen, mehrere zusammen, Esc bricht ab, Rückgängig holt zurück | ✓ bestanden |
| T-0829b Training: Datei auf eine Kategorie ziehen macht Beispiele; CSV auf die freie Fläche bringt Kategorien mit; Ordner mit Unterordnern ebenso | ✓ bestanden |
| T-0829b Training: Dokument aus der Zeit vor dem Umbau lädt unverändert, seine Prüfung gilt weiter; Speichern und Laden erhält leere Kategorien | ✓ bestanden |
| T-0829b Training: Güte stimmt mit einer eigenen Nachrechnung überein; Fehler führen zum Beispiel; Einstellungen verlangen neues Training | ✓ bestanden |
| T-0829b Training: drei Spalten nebeneinander, schmal untereinander; Arbeitsfläche gemeldet, ein Goldknopf | ✓ bestanden |
| T-0829b Training: echter Fortschritt im Hintergrund, „Abbrechen“ lässt das alte Modell stehen, danach läuft es zu Ende | ✓ bestanden |
| T-0829b Training: falsch erkannter Text wird mit einem Klick Beispiel der richtigen Kategorie und nach neuem Training erkannt | ✓ bestanden |
| T-0829b Training: in jedem Stil und Design bedienbar – jedes Element hat einen Namen, Text mindestens 4,5 : 1 (Bilder zum Ansehen) | ✓ bestanden |
| T-0829b Training: von leer bis zur Antwort – Kategorien umbenennen, Beispiele tippen und einfügen, trainieren, Balken ergeben 100 Prozent | ✓ bestanden |
| T-0829b Vergleich: Abbrechen übernimmt nichts, die Frage bleibt; Rückgängig ist solange gesperrt | ✓ bestanden |
| T-0829b Vergleich: Abstimmen per Knopf und Alt+Ziffer löst die Namen auf; Verlauf, Rangliste und Export zeigen die Stimme; Rückgängig nimmt sie zurück | ✓ bestanden |
| T-0829b Vergleich: Antwort erscheint laufend; blind nennt während und nach dem Fragen nichts den Modellnamen – auch die KI-Anzeige nicht | ✓ bestanden |
| T-0829b Vergleich: Dokument aus der Zeit vor dem Umbau lädt unverändert – Sterne, Aufdecken und Tabelle arbeiten weiter | ✓ bestanden |
| T-0829b Vergleich: Modelle suchen und anhaken, Eingabetaste stellt die Frage, Umschalt+Eingabetaste macht eine Zeile, Antworten nebeneinander | ✓ bestanden |
| T-0829b Vergleich: Nachfrage gibt jeder KI nur ihren eigenen Verlauf und dieselbe Anweisung mit; die Stimme löst das ganze Gespräch auf | ✓ bestanden |
| T-0829b Vergleich: Offen zeigt die Namen sofort in gewählter Reihenfolge, zählt aber nicht als Blindstimme; eine fehlende Antwort verhindert die Abstimmung | ✓ bestanden |
| T-0829b Vergleich: ein Bild geht nur an Bildmodelle auf diesem PC; andere sagen ehrlich, dass sie es nicht ansehen können | ✓ bestanden |
| T-0829b Vergleich: in jedem Stil und Design bedienbar – jedes Element hat einen Namen, Text mindestens 4,5 : 1 (Bilder zum Ansehen) | ✓ bestanden |
| T-0829b Vergleich: zwei 8-GB-Modelle auf 12 GB Grafikspeicher laufen nacheinander – das erste wird vorher entladen; Temperatur und Länge gehen je Modell mit | ✓ bestanden |
| T-0829b2 Blind: gleiche Startwerte ergeben keine gleiche Reihenfolge – jede Frage wird neu ausgelost, die Ziehung steht in der Runde | ✓ bestanden |
| T-0829b2 Gespräch: die Nachfrage zu einem älteren Gespräch bleibt dort; die Stimme deckt nur dieses auf | ✓ bestanden |
| T-0829b2 Schließen während der Antwort: weitere Modelle werden nicht gefragt, nichts übernommen, ehrliche Meldung | ✓ bestanden |
| T-0829b2 Schließen während der Fragenreihe: die Meldung sagt „gespeichert“ nur, wenn es stimmt | ✓ bestanden |
| T-0829b2 Sicherheit: antwortet unter demselben Namen jetzt ein Dienst im Internet, bekommt er die Runden der KI auf diesem PC nicht | ✓ bestanden |
| T-0829b2 Sicherheit: auch Einzelfrage und Fragenreihe fragen keine Online-KI, die nur im Dokument steht | ✓ bestanden |
| T-0829b2 Sicherheit: ein ausgelasteter Online-Dienst weicht nicht auf ein Modell aus, das niemand angehakt hat | ✓ bestanden |
| T-0829b2 Sicherheit: eine Kopie des Dokuments fragt keine Online-KI ohne neuen Haken; Anhaken und Abhaken dort ändert am Original nichts | ✓ bestanden |
| T-0829b2 Sicherheit: eine Nachfrage geht nie an eine Online-KI, die nicht ausgewählt ist oder nur im fremden Dokument steht | ✓ bestanden |
| T-0829b2 Sicherheit: erstes Speichern, Umbenennen, Verschieben und Wiederherstellen in Trendo nehmen die Freigabe mit | ✓ bestanden |
| T-0829b2 Sicherheit: wieder angehakt fragt die Nachfrage auch die Online-KI; die Freigabe gilt nach dem Öffnen auf diesem PC weiter und endet mit dem Abhaken | ✓ bestanden |
| T-0829b2 Sicherheit: zwei Quellen mit gleicher Anzeige werden nicht verwechselt – die Nachfrage fragt keine von beiden | ✓ bestanden |
| T-0829b2 Training: 20 ähnliche Texte überstehen Export und Einlesen vollständig, in ein leeres wie in dasselbe Dokument | ✓ bestanden |
| T-0829b2 Training: Beispiel-Export entschärft Formeln; beim Einlesen kommen genau dieselben Texte zurück | ✓ bestanden |
| T-0829b2 Training: Getipptes ohne Eingabetaste bleibt auf jedem Weg erhalten | ✓ bestanden |
| T-0829b2 Training: Schließen während des Trainings hält es an; nichts wird als fertig gemeldet | ✓ bestanden |
| T-0829b2 Training: beim Einlesen fallen Doppelte weg und werden gezählt; derselbe Text in zwei Kategorien wird gemeldet | ✓ bestanden |
| T-0829b2 Training: das Bearbeiten hängt am Beispiel, nicht an der Zeilennummer – auch wenn sich die Liste darunter ändert oder ein anderes Dokument vorn ist | ✓ bestanden |
| T-0829b2 Training: der gesperrte Knopf „Trainieren“ sieht gesperrt aus, der freie golden | ✓ bestanden |
| T-0829b2 Training: ein doppelter oder leerer Kategoriename verschmilzt nichts; er bleibt als Entwurf stehen, der Hinweis sagt warum | ✓ bestanden |
| T-0829b2 Training: ein getippter Entwurf steht nach dem Öffnen wieder im Feld, wandert beim Umbenennen mit, zählt im Beispiel-Export und wird mit der Eingabetaste ein Beispiel | ✓ bestanden |
| T-0829b2 Training: eine Feldsitzung ist ein Rückgängig-Schritt; Rückgängig und Wiederholen zeigen danach den richtigen Text | ✓ bestanden |
| T-0829b2 Training: mit 50.000 Beispielen bleibt die Oberfläche bei Änderung und Start bedienbar; das Ergebnis stimmt | ✓ bestanden |
| T-0829b2 Training: zu große, gesperrte, fehlende und binäre Dateien werden übersprungen und mit Anzahl und Grund genannt; Verknüpfungen nicht verfolgt | ✓ bestanden |
| T-0829b2 Vergleich: Getipptes in Frage, Anweisung, Fragenreihe, Temperatur und Länge bleibt auf jedem Weg erhalten | ✓ bestanden |
| T-0829b2 Zeitüberschreitung einer KI ist kein Abbruch: die fertige Antwort bleibt, die andere nennt den Grund | ✓ bestanden |
| T-0829b2 Zwei Dokumente: die laufende Antwort erscheint nur in ihrem Dokument; im anderen bleiben Eingabe und Anzeige in Ruhe | ✓ bestanden |
