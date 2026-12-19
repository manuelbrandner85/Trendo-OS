// Zentrale, verständliche Beschreibung der Studios für die Oberfläche (Karten, Kacheln, Startmenü).
// Technische Kennungen (z. B. CORE-03) und Freigabe-Status bleiben in requirements.yaml und im Tooltip – nicht in der Anzeige.
namespace Trendo.App;

/// <summary>Kurzer deutscher Name, ein einfacher Satz und der Bereich, unter dem das Studio steht.</summary>
public sealed record StudioInfo(string Name, string Sentence, string Area);

public static class StudioCatalog
{
    /// <summary>Bereiche in Anzeigereihenfolge.</summary>
    public static readonly string[] Areas =
    [
        "Arbeiten & Büro", "Business & Geld", "Kreativ & Medien", "3D & Spiele", "Technik & Fachgebiete",
        "Wissen & Lernen", "KI & Automatik", "Entwickeln", "System & Sicherheit",
    ];

    public static readonly IReadOnlyDictionary<string, StudioInfo> ById = new Dictionary<string, StudioInfo>
    {
        ["STUDIO-LETTER-01"] = new("Briefe schreiben", "Schreibt Briefe an Ämter, Firmen und Vermieter – mit Vorlagen und Fristen.", "Arbeiten & Büro"),
        ["SYS-10"] = new("Texte & Tabellen", "Texte, Tabellen und Präsentationen erstellen und bearbeiten.", "Arbeiten & Büro"),
        ["SYS-09"] = new("E-Mails & Termine", "E-Mails, Kontakte und Termine an einem Ort.", "Arbeiten & Büro"),
        ["X-11"] = new("Neues Projekt starten", "Ein Startpunkt für jedes Projekt – vom Dokument bis zum Video.", "Arbeiten & Büro"),
        ["SYS-02"] = new("Kleine Helfer & Musik", "Kleine Helfer: Rechner, Notizen, Bildschirmfoto, Musik und Videos abspielen.", "Arbeiten & Büro"),
        ["STUDIO-DECKDESIGN-01"] = new("Präsentationen gestalten", "Aus Stichpunkten eine fertig gestaltete Präsentation – Design, passende Folienarten, Sprechernotizen und Zeitplan.", "Arbeiten & Büro"),
        ["STUDIO-DOCSCAN-01"] = new("Dokumente scannen", "Fotos von Briefen, Rechnungen und Whiteboards zu sauberen Scans – entzerrt, als PDF mit Datum im Namen.", "Arbeiten & Büro"),
        ["STUDIO-DAYPLAN-01"] = new("Tagesplaner", "Aufgaben um feste Termine herum in den Tag legen – mit Pausen und einer Liste für morgen.", "KI & Automatik"), // T-0777: Nutzerentscheidung 26.11.2026 – Bereich KI & Automatik
        ["STUDIO-CV-01"] = new("Bewerbung & Lebenslauf", "Lebenslauf in mehreren Layouts, Anschreiben zur Stelle, Prüfung auf Lücken und eine fertige Bewerbungsmappe als PDF.", "Arbeiten & Büro"),
        ["STUDIO-CARDS-01"] = new("Karten & Einladungen", "Klappkarten und Postkarten für Geburtstag, Hochzeit und Feste – mit Gästeliste, Zu- und Absagen und Druck-PDF.", "Arbeiten & Büro"),
        ["STUDIO-CONTRACTS-01"] = new("Verträge-Ordner", "Alle Verträge mit Kosten und Kündigungsfrist – Ampel, Erinnerung im Kalender und Kündigungsschreiben als Entwurf.", "Arbeiten & Büro"),
        ["STUDIO-PDFTOOLS-01"] = new("PDF-Werkstatt", "PDFs zusammenfügen, teilen, ordnen, verkleinern, schwärzen und vergleichen – jede Aktion ergibt eine neue Datei.", "Arbeiten & Büro"),
        ["STUDIO-FORMS-01"] = new("Formulare ausfüllen", "PDF-Formulare ausfüllen und unterschreiben – mit deinen Angaben als Vorschlag und Prüfung der Pflichtfelder.", "Arbeiten & Büro"),

        ["STUDIO-ONLINE-BUSINESS-01"] = new("Online verkaufen", "Geschäftsidee planen, gründen und online verkaufen.", "Business & Geld"),
        ["STUDIO-POD-01"] = new("Print on Demand", "Eigene Motive auf Produkte bringen: Druckdatei prüfen, Preis rechnen, Rechtliches klären.", "Business & Geld"),
        ["SPEC-11"] = new("Geld & Rechnungen", "Haushaltsbuch, Rechnungen, Kredite und Steuern im Blick.", "Business & Geld"),

        ["CORE-08"] = new("Videos & Fotos bearbeiten", "Videos schneiden, Musik aufnehmen und Bilder gestalten.", "Kreativ & Medien"),
        ["SPEC-15"] = new("Live streamen", "Livestreams und Sendungen planen und durchführen.", "Kreativ & Medien"),
        ["STUDIO-MUSIK-01"] = new("Trendo Musik", "Lieder mit Gesang aus einer Beschreibung erzeugen – Liedtext, Stil, Sprache, bis 10 Minuten, alles auf deinem PC.", "Kreativ & Medien"),
        ["STUDIO-TV-01"] = new("TV & Live", "Fernsehen über das Internet: eigene Senderlisten, Programmführer, Aufnahmen und mehrere Sender gleichzeitig.", "Kreativ & Medien"),
        ["STUDIO-FILM-01"] = new("Filme machen", "Kurzfilme und Trailer: vom Drehbuch über Figuren und Einstellungen zum fertigen Film.", "Kreativ & Medien"),
        ["STUDIO-LOGO-01"] = new("Logos & Marken", "Logo, Farben und Schrift für deine Marke – als SVG, mit Kontrastprüfung.", "Kreativ & Medien"),
        ["STUDIO-PODCAST-01"] = new("Podcast aufnehmen", "Folgen aufnehmen, Lautheit angleichen, Kapitel, Shownotes und Feed.", "Kreativ & Medien"),
        ["STUDIO-AIPODCAST-01"] = new("KI-Podcast (Wondercraft)", "Podcast-Reihen mit der kostenlosen Seite von Wondercraft machen und übernehmen.", "Kreativ & Medien"), // T-0834
        ["STUDIO-COMIC-01"] = new("Comics & Storyboards", "Comicseiten und Storyboards mit Bildaufteilung, Sprechblasen und Texten.", "Kreativ & Medien"),
        ["STUDIO-BOOK-01"] = new("Bücher schreiben", "Romane und Sachbücher in Kapiteln schreiben – mit Wortziel und als E-Book.", "Kreativ & Medien"),
        ["STUDIO-ANIM-01"] = new("Animation & Motion", "Formen und Titel mit Schlüsselbildern bewegen – als animiertes SVG oder Video.", "Kreativ & Medien"),
        ["STUDIO-ART-01"] = new("Künstlerstudio", "Zeichnen und Malen wie auf Papier – Pinsel mit Stiftdruck, Ebenen, Farbrad, Spiegeln, Perspektive und Malkurse.", "Kreativ & Medien"),
        ["STUDIO-PHOTOS-01"] = new("Fotos verwalten", "Fotos nach Aufnahmedatum einsortieren, umbenennen und Doppelte finden.", "Kreativ & Medien"),
        ["SPEC-08"] = new("Kleidung & Produkte entwerfen", "Kleidergrößen, Schnitte und Produktideen.", "Kreativ & Medien"),
        ["X-07"] = new("Freie Bilder & Klänge finden", "Kostenlose Bilder, Klänge und Schriften finden.", "Kreativ & Medien"),
        ["CORE-12"] = new("KI-Anweisungen schreiben", "Gute Anweisungen für die KI schreiben und sammeln.", "KI & Automatik"),
        ["STUDIO-SUMMARY-01"] = new("Texte zusammenfassen", "Lange Texte auf das Wichtigste bringen – mit Stichwörtern und Lesezeit, auch ohne Internet.", "KI & Automatik"),
        ["STUDIO-IMAGEAI-01"] = new("Bilder mit KI", "Bilder aus einer Beschreibung malen – lokal, mit Stil, Format und Herkunftsnachweis.", "KI & Automatik"),
        ["STUDIO-VIDEOAI-01"] = new("Videos mit KI", "Kurze Videos aus einer Beschreibung: Szenen planen, Bilder lokal malen, mit Kamerafahrt und Überblendung als MP4.", "KI & Automatik"),
        ["STUDIO-AGENTS-01"] = new("KI-Agenten bauen", "Eigene KI-Helfer entwerfen: Aufgabe, Anweisungen, erlaubte Werkzeuge und Grenzen – für Claude Code und das KI-Team.", "KI & Automatik"),
        ["STUDIO-MODELS-01"] = new("KI-Modelle vergleichen", "Dieselbe Frage an mehrere KIs: Antworten nebeneinander, Zeit messen, blind bewerten, Ergebnis als Tabelle.", "KI & Automatik"),
        ["STUDIO-TRAIN-01"] = new("Eigene KI trainieren", "Eine kleine KI mit eigenen Beispielen trainieren, die Texte in Kategorien sortiert – auf deinem Rechner.", "KI & Automatik"),

        ["CORE-05"] = new("3D-Modelle erstellen", "3D-Modelle bauen und ansehen – Blender optional.", "3D & Spiele"),
        ["STUDIO-CONSOLE-01"] = new("Konsolenspiele portieren", "Dein eigenes PS2-Spiel als Programm für PC, Steam Deck oder Handy.", "3D & Spiele"),
        ["CORE-06"] = new("Spiele bauen", "Eigene Spiele bauen – auch mit der Unreal Engine.", "3D & Spiele"),
        ["SPEC-04"] = new("3D-Modelle ansehen", "3D-Modelle ansehen, vermessen und auf Fehler prüfen – auch aus freien Quellen.", "3D & Spiele"), // T-0722: früher „VR & AR gestalten“, VR-Teile entfernt
        ["SPEC-09"] = new("Gegenstände einscannen", "Gegenstände und Räume einscannen und vermessen.", "3D & Spiele"),

        ["SPEC-01"] = new("Wohnung planen", "Räume ausmessen, Flächen berechnen und einrichten.", "Technik & Fachgebiete"),
        ["SPEC-02"] = new("Schaltungen berechnen", "Widerstände, LEDs und Schaltungen berechnen.", "Technik & Fachgebiete"),
        ["SPEC-03"] = new("Statik nachrechnen", "Balken, Kräfte und Materialien nachrechnen.", "Technik & Fachgebiete"),
        ["SPEC-10"] = new("Geräte überwachen", "Messwerte von Geräten und Sensoren beobachten.", "Technik & Fachgebiete"),
        ["SPEC-13"] = new("Routen & Karten", "Routen planen, Strecken messen und GPS-Dateien ansehen.", "Technik & Fachgebiete"),
        ["SPEC-14"] = new("Fräsen & Fertigen", "Fräsen, Drehzahlen und Werkstücke planen.", "Technik & Fachgebiete"),
        ["SPEC-16"] = new("Auto & Fahrten", "Verbrauch, Fahrtenbuch und Kosten rund ums Auto.", "Technik & Fachgebiete"),
        ["CORE-09"] = new("Kameras & Roboter steuern", "Kameras und Roboterarme steuern und auswerten.", "Technik & Fachgebiete"),

        ["SPEC-05"] = new("Messwerte auswerten", "Messwerte auswerten und als Diagramm zeigen.", "Wissen & Lernen"),
        ["SPEC-06"] = new("Lernen mit Karteikarten", "Karteikarten, Vokabeln und Prüfungen üben.", "Wissen & Lernen"),
        ["SPEC-07"] = new("Texte übersetzen", "Texte mit der lokalen KI übersetzen.", "Wissen & Lernen"),
        ["CORE-10"] = new("Wissen merken", "Merkt sich, was du gelernt und gemacht hast.", "Wissen & Lernen"),
        ["SYS-08"] = new("Sicher recherchieren", "Sicher im Netz recherchieren – nur lesen.", "Wissen & Lernen"),
        ["STUDIO-MATH-01"] = new("Mathe-Helfer", "Rechnen mit Lösungsweg Schritt für Schritt: Gleichungen, Terme, Brüche, Ableitungen und Integrale – exakt und mit Probe.", "Wissen & Lernen"), // T-0781
        ["STUDIO-SCIENCE-01"] = new("Naturwissenschaft", "Periodensystem, Molmasse, Reaktionen ausgleichen und Physik-Formeln mit Einheiten – mit Rechenweg und Probe.", "Wissen & Lernen"), // T-0781
        ["STUDIO-CITE-01"] = new("Recherche mit Quellen", "Quellen und Zitate sammeln, sauber zitieren (APA, Harvard, DIN) und als Literaturverzeichnis ausgeben.", "KI & Automatik"), // T-0777: Nutzerentscheidung 26.11.2026 – Bereich KI & Automatik
        ["STUDIO-QUIZ-01"] = new("Quiz erstellen", "Quiz mit Auswahl, Lückentext und Zuordnen – mit Zeit, Punkten und Spielmodus, zum Weitergeben als HTML, Drucken als PDF oder für Moodle.", "Wissen & Lernen"), // T-0779
        ["STUDIO-COURSE-01"] = new("Kurse erstellen", "Online-Kurse aus Kapiteln, Lektionen und Quizzen – mit Fortschritt je Person, als Webseite oder SCORM-Paket für Lernplattformen.", "Wissen & Lernen"), // T-0779

        ["CORE-02"] = new("KI fragen", "Dein Helfer, der Fragen beantwortet und Aufgaben erledigt.", "KI & Automatik"),
        ["CORE-03"] = new("KI-Team einsetzen", "Mehrere KI-Helfer arbeiten gemeinsam an einer Aufgabe (lokale KI nötig).", "KI & Automatik"),
        ["X-05"] = new("Kostenlose KI finden", "Kostenlose KI-Modelle finden und als Ersatz nutzen.", "KI & Automatik"),
        ["SYS-05"] = new("Aufgaben automatisieren", "Wiederkehrende Aufgaben automatisch erledigen lassen.", "KI & Automatik"),
        ["X-01"] = new("Großprojekte umsetzen", "Mehrere Studios arbeiten zusammen an einem Projekt.", "KI & Automatik"),
        ["STUDIO-CODEAI-01"] = new("Code mit KI", "Projekt öffnen, Dateien mit Claude erklären und ändern, Tests ausführen und Änderungen vergleichen.", "KI & Automatik"),
        ["STUDIO-VISION-01"] = new("Bilder erkennen", "Bilder ohne Internet prüfen: Aufnahmedaten, Farben, Helligkeit, Schärfe und Text im Bild.", "KI & Automatik"),

        ["CORE-07"] = new("Webseite bauen", "Webseiten und Apps programmieren.", "Entwickeln"),
        ["X-03"] = new("Apps zusammenklicken", "Apps zusammenklicken – ganz ohne Programmieren.", "Entwickeln"),
        ["X-06"] = new("Projekte von GitHub holen", "Freie Projekte von GitHub finden und nutzen.", "Entwickeln"),
        ["X-04"] = new("Trendo erweitern", "Neue Funktionen für Trendo hinzufügen.", "Entwickeln"),
        ["X-10"] = new("Programme nachbauen", "Programme rechtlich sauber neu entwickeln.", "Entwickeln"),

        ["CORE-01"] = new("Desktop einrichten", "Fenster, Startmenü und Arbeitsfläche von Trendo.", "System & Sicherheit"),
        ["SYS-01"] = new("Startmodus wählen", "Zeigt, was Trendo auf diesem Gerät kann – im Angebot ist die Desktop Edition für Windows 11.", "System & Sicherheit"), // T-0763 Fix M4
        ["CORE-11"] = new("Daten schützen", "Prüft deinen Schutz, sichert deine Daten und findet offen liegende Passwörter.", "System & Sicherheit"), // T-0754: keine Passwortverwaltung – nichts versprechen, was es nicht gibt
        ["SPEC-12"] = new("System auf Gefahren prüfen", "Prüft das System auf Gefahren und sichert Hinweise.", "System & Sicherheit"),
        ["SYS-03"] = new("Downloads & Links", "Dateien laden, Prüfsumme prüfen, Links sammeln – Webseiten öffnen sich in deinem Standard-Browser.", "System & Sicherheit"), // T-0755: ehrlicher Name, kein eigener Browser
        ["SYS-04"] = new("Programme installieren", "Programme installieren, aktualisieren und entfernen.", "System & Sicherheit"),
        ["SYS-06"] = new("Dateien teilen", "Ordner im Heimnetz teilen – nur mit deiner Freigabe.", "System & Sicherheit"),
        ["SYS-07"] = new("Geräte erkennen", "Drucker, Kameras und andere Geräte erkennen.", "System & Sicherheit"),
        ["SYS-11"] = new("Programme starten", "Programme ohne Installation starten und verknüpfen.", "System & Sicherheit"),
        ["SYS-12"] = new("Schrift & Farben anpassen", "Größere Schrift, Farben und einfache Bedienung.", "System & Sicherheit"),
        ["SYS-13"] = new("Qualität prüfen", "Prüft, ob alles zusammen funktioniert.", "System & Sicherheit"),
        ["X-02"] = new("Einrichten & Reparieren", "Richtet Trendo automatisch ein und repariert Fehler.", "System & Sicherheit"),
        ["X-08"] = new("Handy verbinden", "Verbindet Trendo mit deinem Handy per Kabel, WLAN oder Bluetooth.", "System & Sicherheit"),
        ["CORE-04"] = new("PC, Pi & Handy verbinden", "PC mit Raspberry Pi und Handy koppeln (Gegenstellen in Arbeit).", "System & Sicherheit"),
        ["X-09"] = new("Leistung anzeigen", "Zeigt, was Speicher und Prozessor gerade tun.", "System & Sicherheit"),

        // T-0780 (Etappe 0.9.113 „Wissen & Lernen“, Freigabe 26.11.2026)
        ["STUDIO-REFERAT-01"] = new("Referate & Hausarbeiten", "Vom Thema zur fertigen Arbeit: Gliederung, Text, Zitate aus deinen Quellen, Literaturverzeichnis und Folien – als Word, PDF und PowerPoint.", "Wissen & Lernen"),
        ["STUDIO-TIMELINE-01"] = new("Zeitleisten", "Ereignisse und Epochen auf einer Zeitachse – auch vor Christus und ungefähr, in Spuren, mit Bildern; als SVG, PNG oder PDF.", "Wissen & Lernen"),
        // T-0782 (Freigabe 26.11.2026, Etappe 0.9.113): Wissen & Lernen
        ["STUDIO-TUTOR-01"] = new("Nachhilfe mit KI", "Üben nach Lernpfad je Fach und Klasse – Hinweise statt fertiger Lösung, Fortschritt je Thema und Wiederholung zur rechten Zeit, KI nur auf diesem PC.", "Wissen & Lernen"),
        ["STUDIO-CODELEARN-01"] = new("Programmieren lernen", "Python Schritt für Schritt mit echten Tests – abgeschottet ohne Internet, mit Hinweisen und Fortschritt je Konzept.", "Wissen & Lernen"),
        // T-0787 (Freigabe 26.11.2026, Etappe 0.9.115): Wissen & Lernen
        ["STUDIO-RECIPE-01"] = new("Rezepte & Ernährung", "Rezepte mit Zutaten und Schritten, Portionen umrechnen, Nährwerte je Portion als Richtwert, Wochenplan und Einkaufsliste – schema.org-Rezepte ein und aus.", "Wissen & Lernen"),
        ["STUDIO-FAMILY-01"] = new("Stammbaum", "Familie erforschen: Personen, Ereignisse, Orte und Quellen – Baum der Vorfahren und Nachkommen, GEDCOM ein und aus, Prüfung auf Widersprüche, Bericht als PDF.", "Wissen & Lernen"), // T-0788
        // T-0820a (requirements.yaml freigegeben 06.12.2026, Etappe 0.9.138): Business & Geld
        ["STUDIO-DUNNING-01"] = new("Mahnungen", "Überfällige Rechnungen mahnen – mit Fristen, Gebühren und Verzugszinsen.", "Business & Geld"),
        ["STUDIO-EXPENSE-01"] = new("Belege & Spesen", "Belege erfassen und Reisekosten abrechnen.", "Business & Geld"),
        ["STUDIO-PRICING-01"] = new("Preise kalkulieren", "Preise kalkulieren, Gewinnschwelle sehen und Varianten vergleichen.", "Business & Geld"),
        // T-0820b (Freigabe 06.12.2026, Etappe 0.9.138): Business & Geld – Gestalten
        ["STUDIO-PRINT-01"] = new("Flyer & Visitenkarten", "Visitenkarten und Flyer druckfertig gestalten – mit Beschnitt und Druck-PDF.", "Business & Geld"),
        ["STUDIO-SALESPAGE-01"] = new("Verkaufsseiten", "Verkaufsseite aus fertigen Abschnitten bauen und als HTML speichern.", "Business & Geld"),
        ["STUDIO-NEWSLETTER-01"] = new("Newsletter gestalten", "Newsletter aus Blöcken gestalten – mit Vorschau und Abmeldelink.", "Business & Geld"),
        // T-0820c (Etappe 0.9.138 Business & Geld, Freigabe 06.12.2026): Kunden & Reichweite
        ["STUDIO-SOCIAL-01"] = new("Social Media planen", "Beiträge für Instagram, LinkedIn & Co. planen – posten tust du selbst.", "Business & Geld"),
        ["STUDIO-PRODUCTPHOTO-01"] = new("Produktfotos für Shops", "Fotos freistellen und passend für Amazon, eBay, Etsy oder den eigenen Shop speichern.", "Business & Geld"),
        ["STUDIO-BOOKING-01"] = new("Terminbuchung", "Freie Termine neben deinem Kalender anbieten – mit eigener Buchungsseite.", "Business & Geld"),
        // T-0821a (Etappe 0.9.139 System): Aufräumen
        ["STUDIO-DISKCLEAN-01"] = new("Speicher aufräumen", "Platz finden, Überflüssiges in den Papierkorb.", "System & Sicherheit"),
        ["STUDIO-AUTOSTART-01"] = new("Autostart aufräumen", "Was mit Windows startet – eigene Einträge ausschalten.", "System & Sicherheit"),
        ["STUDIO-EVENTLOG-01"] = new("Systemprotokolle", "Abstürze und Fehler des PCs verstehen – nur lesen.", "System & Sicherheit"),
        // T-0821b (Etappe 0.9.139 System, Freigabe 06.12.2026): Geräte & Verbindung
        ["STUDIO-BLUETOOTH-01"] = new("Bluetooth", "Geräte mit Akku sehen, koppeln und Probleme finden.", "System & Sicherheit"),
        ["STUDIO-PRINTSCAN-01"] = new("Drucker & Scanner", "Warteschlange prüfen, Testseite drucken und scannen.", "System & Sicherheit"),
        ["STUDIO-REMOTE-01"] = new("Fernzugriff", "Eigene Rechner per Remotedesktop oder SSH öffnen.", "System & Sicherheit"),
        ["STUDIO-FILESYNC-01"] = new("Dateien synchronisieren", "Zwei Ordner abgleichen – erst dein Ja ändert etwas.", "System & Sicherheit"), // T-0821c
        ["STUDIO-BACKUP-01"] = new("Sicherung & Wiederherstellen", "Ordner sichern, prüfen und zurückspielen.", "System & Sicherheit"), // T-0821c
        // T-0823a (Etappe 0.9.140 Technik): Haus & Netz
        ["STUDIO-SMARTHOME-01"] = new("Heimautomation", "Abläufe fürs Zuhause bauen und testen.", "Technik & Fachgebiete"),
        ["STUDIO-HEATING-01"] = new("Heizung & Energie", "Heizlast, Verbrauch und Dämmung rechnen.", "Technik & Fachgebiete"),
        ["STUDIO-NETPLAN-01"] = new("Netzwerk planen", "Geräte, Kabel und Adressen planen.", "Technik & Fachgebiete"),
        ["STUDIO-MCU-01"] = new("Mikrocontroller", "Arduino, ESP32 und Pico planen und programmieren.", "Technik & Fachgebiete"), // T-0823b
        ["STUDIO-WOODWORK-01"] = new("Werkstatt & Holzbau", "Möbel planen, zuschneiden und einkaufen.", "Technik & Fachgebiete"), // T-0823b
        ["STUDIO-GARDEN-01"] = new("Garten planen", "Beete, Pflanzen und Termine planen.", "Technik & Fachgebiete"), // T-0823c
        ["STUDIO-RENOVATE-01"] = new("Renovieren & Material", "Räume ausmessen und Material berechnen.", "Technik & Fachgebiete"), // T-0823c
        ["STUDIO-PIXELGAME-01"] = new("Pixel-Spiele", "Kleine Spiele zeichnen, bauen und sofort spielen.", "3D & Spiele"), // T-0824a
        ["STUDIO-MODS-01"] = new("Mods für eigene Spiele", "Eigene Spiele mit Mods verändern und weitergeben.", "3D & Spiele"), // T-0824a
        ["STUDIO-MATERIAL-01"] = new("Materialien & Texturen", "Eigene Oberflächen bauen, aus Schichten oder einem Foto.", "3D & Spiele"), // T-0824b
        ["STUDIO-CHARACTER-01"] = new("Figuren & Animation", "Figuren mit Skelett bewegen und für Spiele ausgeben.", "3D & Spiele"), // T-0824b
        ["STUDIO-ARCHTOUR-01"] = new("Architektur-Rundgang", "Durch den eigenen Grundriss gehen, mit echtem Sonnenstand.", "3D & Spiele"), // T-0824b
        ["STUDIO-GAMEAUDIO-01"] = new("Spiel-Sound & Musik", "Geräusche und Musik für Spiele machen.", "3D & Spiele"), // T-0824c
        ["STUDIO-BOARDGAME-01"] = new("Brettspiele entwerfen", "Eigene Brett- und Kartenspiele machen.", "3D & Spiele"), // T-0824c
        ["STUDIO-CLI-01"] = new("Kommandozeilen-Programme", "Kleine Programme für die Kommandozeile bauen.", "Entwickeln"), // T-0825a
        ["STUDIO-INSTALLER-01"] = new("Installer bauen", "Aus einem Programm ein Setup machen.", "Entwickeln"), // T-0825a
        ["STUDIO-ADDON-01"] = new("Plugins & Add-ons bauen", "Blender, Godot und Co. erweitern.", "Entwickeln"), // T-0825a
        ["STUDIO-DESKTOPAPP-01"] = new("Desktop-Programme", "Windows-Programme mit Fenstern bauen.", "Entwickeln"), // T-0825a
        ["STUDIO-ANDROID-01"] = new("Android-Apps", "Eigene Handy-Apps bauen und ausprobieren.", "Entwickeln"), // T-0825b
        ["STUDIO-TVWATCH-01"] = new("TV- & Uhr-Apps", "Apps für Fernseher und Uhr bauen.", "Entwickeln"), // T-0825b
        ["STUDIO-BROWSEREXT-01"] = new("Browser-Erweiterungen", "Kleine Helfer für Chrome, Edge und Firefox.", "Entwickeln"), // T-0825b
        ["STUDIO-SERVER-01"] = new("Server & Container", "Dienste für Docker planen und starten.", "Entwickeln"), // T-0825c
        ["STUDIO-GAMESERVER-01"] = new("Spiele-Server & Bestenlisten", "Bestenlisten und Räume für deine Spiele.", "Entwickeln"), // T-0825c
        ["STUDIO-CHATBOT-01"] = new("Chatbots bauen", "Antwort-Bots für deine Webseite.", "Entwickeln"), // T-0825c
        ["STUDIO-DOCS-01"] = new("Dokumentation schreiben", "Anleitungen für deine Programme.", "Entwickeln"), // T-0825c
    };

    /// <summary>Studio-Liste mit den alltagsnahen Namen (gilt dann überall: Karten, Kacheln, Startmenü, Fenstertitel).</summary>
    public static IReadOnlyList<Trendo.Core.StudioEntry> Friendly(IEnumerable<Trendo.Core.StudioEntry> list) =>
        list.Select(s => For(s.Id) is { } i ? s with { Name = i.Name } : s).ToList();

    /// <summary>Anzeigenamen der Seitenleiste (Schlüssel = bisherige Bezeichnung, bleibt für Steuerelement-Namen erhalten).</summary>
    public static readonly IReadOnlyDictionary<string, string> SideLabels = new Dictionary<string, string>
    {
        ["Online Business"] = "Online verkaufen", ["3D & Games"] = "3D & Spiele", ["Kreativ & Medien"] = "Videos, Fotos & Musik",
        ["Office & Dokumente"] = "Texte & Tabellen", ["Briefstudio"] = "Briefe schreiben", ["Kommunikation"] = "E-Mails & Termine",
        ["Tools & Entwickler"] = "Programmieren", ["System & Sicherheit"] = "Schutz & System", ["KI Assistent"] = "KI fragen",
    };

    /// <summary>Info zu einem Studio oder null.</summary>
    /// <summary>Unterteilung großer Bereiche: nur für die Anzeige, der Bereich selbst bleibt gleich.</summary>
    public static readonly IReadOnlyDictionary<string, string> SubAreas = new Dictionary<string, string>
    {
        ["CORE-01"] = "Einrichten", ["SYS-01"] = "Einrichten", ["SYS-12"] = "Einrichten", ["X-02"] = "Einrichten",
        ["CORE-11"] = "Sicherheit & Daten", ["SPEC-12"] = "Sicherheit & Daten", ["SYS-03"] = "Sicherheit & Daten", ["SYS-06"] = "Sicherheit & Daten",
        ["SYS-04"] = "Programme & Geräte", ["SYS-11"] = "Programme & Geräte", ["SYS-07"] = "Programme & Geräte", ["X-08"] = "Programme & Geräte", ["CORE-04"] = "Programme & Geräte",
        ["SYS-13"] = "Prüfen & Messen", ["X-09"] = "Prüfen & Messen",
        ["STUDIO-DISKCLEAN-01"] = "Prüfen & Messen", ["STUDIO-AUTOSTART-01"] = "Prüfen & Messen", ["STUDIO-EVENTLOG-01"] = "Prüfen & Messen", // T-0821a
        ["STUDIO-BLUETOOTH-01"] = "Programme & Geräte", ["STUDIO-PRINTSCAN-01"] = "Programme & Geräte", ["STUDIO-REMOTE-01"] = "Programme & Geräte", // T-0821b
        ["STUDIO-FILESYNC-01"] = "Sicherheit & Daten", ["STUDIO-BACKUP-01"] = "Sicherheit & Daten", // T-0821c
    };

    /// <summary>Sortiert Studios für die Übersicht: innerhalb einer Unterteilung alphabetisch (deutsche Sortierung).</summary>
    public static IEnumerable<T> Sorted<T>(IEnumerable<T> items, Func<T, string> id, Func<T, string> fallbackName)
    {
        var de = StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("de-DE"), true);
        return items.OrderBy(x => SubAreas.GetValueOrDefault(id(x), ""), de).ThenBy(x => For(id(x))?.Name ?? fallbackName(x), de);
    }

    /// <summary>Bereich „Einstellungen“ als Ziel einer Zusammenlegung.</summary>
    public const string SettingsHost = "settings";

    /// <summary>Aus der Liste entfernt (SPEC-07 abgelehnt, die übrigen auf Wunsch vom 09.11.2026): nirgends mehr angeboten. Die Kennungen bleiben für Register und Modelle erhalten.
    /// T-0720 (Nutzerentscheidung 16.11.2026): SPEC-16 und CORE-09 sind gelöscht (Code, Seiten, KI-Auftrag, Tests); wie bei SPEC-07 bleiben nur Kennung, Name, Symbol und Bild,
    /// damit Einträge in requirements.yaml, alte Desktop-Symbole, Verläufe und Claude-Gespräche sauber ins Leere laufen. SPEC-04 bleibt entfernt, seine Seiten
    /// Modell-Prüfer und 3D-Bibliothek bleiben, weil 3D-Druck und Architektur sie nutzen. T-0722 (Nutzerentscheidung 16.11.2026): die VR-Teile sind entfernt,
    /// die Seitengruppe heißt neutral „3D-Modelle ansehen“; erreichbar aus 3D-Druck, Architektur und über die Suche, nicht aus der Studio-Übersicht.</summary>
    public static readonly IReadOnlySet<string> Removed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SPEC-07", "SPEC-04", "SPEC-16", "CORE-09" };

    /// <summary>T-0720: gelöscht (Nutzerentscheidung 16.11.2026) – Teil von <see cref="Removed"/>. Es gibt keinen Code, keine Seite, keinen KI-Auftrag, kein Team, kein Profil und kein Fachwissen mehr;
    /// nur Kennung, Name, Symbol und Bild bleiben (wie bei SPEC-07).</summary>
    public static readonly IReadOnlySet<string> Deleted = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SPEC-16", "CORE-09" };

    /// <summary>Zusammengelegt (Freigabe 09.11.2026): Das Studio steht nicht mehr in der Übersicht, bleibt aber über die Suche und die Leiste des aufnehmenden Studios erreichbar. Keine Funktion geht verloren.</summary>
    public static readonly IReadOnlyDictionary<string, string> FoldedInto = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["X-08"] = "CORE-04", ["SYS-11"] = "SYS-04", ["SPEC-10"] = "SPEC-05", ["X-03"] = "CORE-07",
        ["CORE-01"] = SettingsHost, ["SYS-01"] = SettingsHost, ["SYS-12"] = SettingsHost, ["X-09"] = SettingsHost, ["SYS-13"] = SettingsHost, ["SYS-07"] = SettingsHost, ["X-02"] = SettingsHost,
        ["CORE-03"] = "CORE-02", ["X-05"] = "CORE-02", ["CORE-12"] = "CORE-02", ["X-01"] = "X-11",
        ["X-06"] = "X-04", ["X-10"] = "X-04", ["X-07"] = "CORE-08",
    };

    /// <summary>Nur über die Suche erreichbar, ohne aufnehmendes Studio.</summary>
    public static readonly IReadOnlySet<string> SearchOnly = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Steht das Studio in der Übersicht, im Startmenü und auf dem Desktop?</summary>
    public static bool InOverview(string id) => !Removed.Contains(id) && !FoldedInto.ContainsKey(id) && !SearchOnly.Contains(id);

    /// <summary>Studios, die in ein Studio oder die Einstellungen eingegliedert sind.</summary>
    public static IEnumerable<string> FoldedFor(string host) => FoldedInto.Where(k => string.Equals(k.Value, host, StringComparison.OrdinalIgnoreCase)).Select(k => k.Key);

    public static StudioInfo? For(string? id) => id is not null && ById.TryGetValue(id, out var i) ? i : null;

    /// <summary>Anzeigename aus dem Katalog. Fehlt der Eintrag, bleibt der bisherige Text.</summary>
    public static string NameOf(string? id, string fallback) => For(id)?.Name ?? fallback;
}
