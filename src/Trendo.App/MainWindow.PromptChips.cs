using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Trendo.App;

/// <summary>Modernisierung G3 (freigegeben 07.11.2026): Vorschlags-Chips unter der KI-Zeile jedes Studios – ein Klick setzt einen typischen Auftrag ein
/// (nichts startet von selbst, „Los“ bleibt beim Nutzer). Beispiele sind bewusst alltagsnah und ohne echte Namen.</summary>
public partial class MainWindow
{
    public static readonly IReadOnlyDictionary<string, string[]> PromptChips = new Dictionary<string, string[]>
    {
        ["STUDIO-LETTER-01"] = ["Kündigung meines Fitnessstudios", "Widerspruch gegen einen Bescheid", "Mietminderung wegen Heizungsausfall"],
        ["SYS-10"] = ["Haushaltsplan als Tabelle", "Präsentation über unser Projekt, 8 Folien", "Lebenslauf modern gestalten"],
        ["SYS-09"] = ["Antwort auf die letzte E-Mail entwerfen", "Termin nächste Woche Dienstag 10 Uhr", "Ungelesene Mails zusammenfassen"],
        ["SPEC-11"] = ["Monatsausgaben nach Kategorie", "Rechnung für Erika Muster schreiben", "Sparplan für 5.000 €"],
        ["STUDIO-ONLINE-BUSINESS-01"] = ["Produktbeschreibung für handgemachte Kerzen", "Preise kalkulieren", "Startplan für einen Online-Shop"],
        ["CORE-08"] = ["Urlaubsvideo mit Musik schneiden", "Foto aufhellen und zuschneiden", "Untertitel erzeugen"],
        ["STUDIO-MUSIK-01"] = ["Sommerlied über einen Roadtrip", "Ruhige Klavierballade, instrumental", "Rap über Montagmorgen"],
        ["STUDIO-FILM-01"] = ["Drehbuch für einen Kurzfilm über einen Neuanfang", "Trailer von einer Minute", "Dialog spannender machen"],
        ["STUDIO-POD-01"] = ["Motivideen für Wanderfreunde", "Verkaufstext für dieses T-Shirt", "Sinnvollen Preis ausrechnen"],
        ["STUDIO-CONSOLE-01"] = ["Erkläre mir den nächsten Schritt", "Was fehlt auf diesem PC?", "Bring es auf mein Steam Deck"],
        ["STUDIO-SUMMARY-01"] = ["Fasse diesen Text in fünf Punkten zusammen", "Erkläre ihn in einfacher Sprache", "Welche Termine stehen drin?"],
        ["STUDIO-LOGO-01"] = ["Logo für mein Café", "Ruhigere Farben vorschlagen", "Slogan dazu finden"],
        ["STUDIO-PODCAST-01"] = ["Folge über Balkongärten planen", "Shownotes schreiben", "Interviewfragen vorschlagen"],
        ["STUDIO-AIPODCAST-01"] = ["Plane eine Podcast-Reihe mit drei Folgen über ", "Schreib die Texte für Wondercraft zu meinen Themen", "Wie lang werden die Folgen auf der Gratisseite?"], // T-0834
        ["STUDIO-COMIC-01"] = ["Vier-Bilder-Comic über einen Kater", "Storyboard für einen Werbeclip", "Pointe für das letzte Bild"],
        ["STUDIO-BOOK-01"] = ["Gliedere einen Krimi in zwölf Kapitel", "Schreib den Anfang von Kapitel 1", "Lektorat für dieses Kapitel"],
        ["STUDIO-ANIM-01"] = ["Titel soll von links einfliegen", "Logo sanft einblenden", "Ein Ball springt dreimal"],
        ["STUDIO-ART-01"] = ["Mandala mit 8 Teilen", "Palette aus meinem Foto", "Würfel in Perspektive üben"],
        ["STUDIO-PHOTOS-01"] = ["Urlaubsfotos nach Monat sortieren", "Doppelte Fotos finden", "Nach Datum umbenennen"],
        ["STUDIO-IMAGEAI-01"] = ["Titelbild für meinen Blog", "Leuchtturm als Aquarell", "Vier Varianten für ein Poster"],
        ["STUDIO-VIDEOAI-01"] = ["Video über einen Morgen am Meer", "Fünf Szenen für eine Produktvorstellung", "Kürze das Video auf 20 Sekunden"],
        ["STUDIO-AGENTS-01"] = ["Helfer, der Briefe auf Fehler prüft", "Anweisungen verbessern", "Welche Werkzeuge braucht er?"],
        ["STUDIO-MODELS-01"] = ["Zehn Testfragen für den Alltag", "Woran erkenne ich eine gute Antwort?", "Erkläre die Ergebnistabelle"],
        ["STUDIO-TRAIN-01"] = ["Beispiele für E-Mail-Kategorien", "Mehr Beispiele für eine Kategorie", "Was bedeutet Trefferquote?"],
        ["SPEC-15"] = ["Stream-Szene mit Kamera und Bildschirm", "Ablauf für eine 30-Minuten-Sendung"],
        ["SPEC-01"] = ["Wohnzimmer 4 × 5 m einrichten", "Wandfläche zum Streichen berechnen"],
        ["SPEC-02"] = ["Vorwiderstand für eine LED an 12 V", "Spannungsteiler 5 V → 3,3 V"],
        ["SPEC-13"] = ["Radtour 40 km mit Höhenprofil", "GPX-Datei ansehen"],
        ["SPEC-06"] = ["Vokabeln Englisch Kapitel 3", "Prüfungsfragen zur Ersten Hilfe"],
        ["CORE-02"] = ["Erkläre mir Zinseszins", "Plane meine Woche", "Fasse diesen Text zusammen"],
        ["SYS-05"] = ["Jeden Morgen Wetter und Termine zeigen", "Downloads-Ordner wöchentlich aufräumen"],
        ["CORE-07"] = ["Webseite für ein Café", "Kontaktformular einbauen"],
        ["X-03"] = ["App für Einkaufslisten", "Vereins-App mit Terminen"],
        ["SYS-08"] = ["Recherche: Wärmepumpe Kosten 2026", "Quellen zu gesunder Ernährung"],
        ["STUDIO-CODEAI-01"] = ["Erkläre mir diese Datei", "Schreib einen Test dafür", "Warum schlägt der Test fehl?"],
        ["STUDIO-VISION-01"] = ["Beschreibe dieses Bild", "Finde unscharfe Fotos", "Lies den Text im Bild"],
        ["STUDIO-CITE-01"] = ["Zitiere nach APA", "Belegt die Quelle die Aussage?", "Welche Angaben fehlen?"],
        ["STUDIO-DECKDESIGN-01"] = ["Gestalte meine Präsentation", "Folien zum Thema entwerfen", "10 Minuten Redezeit planen"],
        ["STUDIO-DOCSCAN-01"] = ["Rechnung als PDF scannen", "Whiteboard-Foto aufbereiten", "Scan durchsuchbar machen"],
        ["STUDIO-DAYPLAN-01"] = ["Plane meinen Tag", "Was schaffe ich bis Mittag?", "Rest auf morgen schieben"],
        ["STUDIO-CV-01"] = ["Prüf meinen Lebenslauf auf Lücken", "Anschreiben für diese Stelle", "Lebenslauf für Bewerbungsportale"],
        ["STUDIO-CARDS-01"] = ["Einladung zur Hochzeit", "Geburtstagskarte für Oma", "Wer hat schon zugesagt?"],
        ["STUDIO-CONTRACTS-01"] = ["Bis wann kann ich kündigen?", "Was kosten meine Verträge im Jahr?", "Kündigung für den Handyvertrag"],
        ["STUDIO-PDFTOOLS-01"] = ["PDFs zusammenfügen", "PDF kleiner machen", "Seiten 1-3 herauslösen"],
        ["STUDIO-REFERAT-01"] = ["Gliederung für mein Thema", "Schreib die Einleitung", "Welche Formvorgaben fehlen?"], // T-0780
        ["STUDIO-TIMELINE-01"] = ["Ereignisse aus diesem Text einfügen", "Epochen als Zeiträume anlegen", "Daten prüfen"], // T-0780
        ["STUDIO-FORMS-01"] = ["Formular mit meinen Angaben ausfüllen", "Welche Pflichtfelder fehlen?", "Unterschrift einsetzen"],
        ["STUDIO-MATH-01"] = ["Löse 3x + 7 = 22", "Ein Rechteck ist 3 cm länger als breit und hat 40 cm² – wie breit?", "Leite x² · sin(x) ab"],
        ["STUDIO-SCIENCE-01"] = ["Molmasse von Glucose", "Gleiche Fe + O2 -> Fe2O3 aus", "Wie lange fällt ein Stein aus 20 m Höhe?"],
        ["STUDIO-QUIZ-01"] = ["Mach 5 Fragen aus dem Text", "Lückentext zum Kapitel", "Quiz für die Klasse mit Zeit"], // T-0779
        ["STUDIO-COURSE-01"] = ["Schreib eine Lektion zum Thema", "Kurs in drei Kapiteln gliedern", "Quiz am Ende jeder Lektion"], // T-0779
        ["STUDIO-TUTOR-01"] = ["Gib mir eine Übung zu diesem Thema", "Erklär mir das mit einem Beispiel", "Was soll ich heute wiederholen?"],
        ["STUDIO-RECIPE-01"] = ["Schreib ein Rezept für Pfannkuchen für vier Personen", "Mach aus dem folgenden Text ein Rezept mit Zutaten: ", "Schreib ein einfaches Rezept für eine Gemüsesuppe mit Kartoffeln"], // T-0787
        ["STUDIO-CODELEARN-01"] = ["Warum schlägt mein Test fehl?", "Gib mir einen kleinen Hinweis", "Was bedeutet diese Fehlermeldung?"],
        ["STUDIO-FAMILY-01"] = ["Füge die Personen aus diesem Text ein", "Lies meine GEDCOM-Datei ein", "Prüf den Stammbaum auf Widersprüche"], // T-0788
        ["STUDIO-DUNNING-01"] = ["Formulier den Text der Mahnung freundlicher", "Schreib die Zahlungserinnerung sachlich und kurz", "Formulier die 2. Mahnung bestimmt, aber höflich"], // T-0820a
        ["STUDIO-EXPENSE-01"] = ["Ordne diesen Beleg der passenden Kategorie zu", "Welcher Steuersatz gilt für diesen Beleg?", "Ordne den Tankbeleg zu"], // T-0820a
        ["STUDIO-PRICING-01"] = ["Leg eine Variante an: Holzregal, 60 € Material, 3 Stunden Arbeit", "Kalkulier eine günstigere Variante mit 8 % Gewinn", "Leg eine Variante für 500 Stück an"], // T-0820a
        ["STUDIO-PRINT-01"] = ["Schreib den Text für meine Visitenkarte: ", "Schreib einen kurzen Flyer-Text für ein Sommerfest", "Text für die Rückseite mit meinen Leistungen"], // T-0820b
        ["STUDIO-SALESPAGE-01"] = ["Schreib den Kopf für meine Verkaufsseite: ", "Schreib fünf häufige Fragen mit Antworten zu meinem Angebot", "Schreib drei Vorteile meines Angebots"], // T-0820b
        ["STUDIO-NEWSLETTER-01"] = ["Schreib einen Newsletter über unsere Neuigkeiten", "Schreib den Text für die Dezember-Ausgabe", "Schreib einen kurzen Newsletter mit Einladung zum Tag der offenen Tür"], // T-0820b
        ["STUDIO-SOCIAL-01"] = ["Schreib einen Instagram-Beitrag zu unserem neuen Angebot", "Mach daraus einen kurzen LinkedIn-Beitrag: ", "Welche Hashtags passen zu einem Café?"], // T-0820c
        ["STUDIO-PRODUCTPHOTO-01"] = ["Schreib einen Bildtext für dieses Foto", "Schlag einen Dateinamen für das Foto vor", "Welche Vorgaben gelten für Amazon?"], // T-0820c
        ["STUDIO-BOOKING-01"] = ["Leg einen Termintyp Erstgespräch mit 30 Minuten an", "Leg eine Behandlung mit 60 Minuten und 15 Minuten Puffer an", "Schreib eine Beschreibung für das Erstgespräch"], // T-0820c
        ["STUDIO-DISKCLEAN-01"] = ["Schlag vor, welche großen Dateien weg können", "Merk die alten Installationsdateien für den Plan vor", "Welche doppelten Dateien kann ich löschen?"], // T-0821a
        ["STUDIO-AUTOSTART-01"] = ["Erklär mir den gewählten Autostart-Eintrag", "Brauche ich diesen Eintrag beim Start?", "Was ist das für ein Programm?"], // T-0821a
        ["STUDIO-EVENTLOG-01"] = ["Erklär mir den gewählten Eintrag in einfachen Worten", "Was bedeutet Kernel-Power 41?", "Ist dieser Fehler schlimm?"], // T-0821a
        ["STUDIO-BLUETOOTH-01"] = ["Ordne das gewählte Gerät ein und gib ihm einen kurzen Namen", "Was für ein Gerät ist das?", "Benenn die Kopfhörer: Kopfhörer Arbeitszimmer"], // T-0821b
        ["STUDIO-PRINTSCAN-01"] = ["Warum druckt der Drucker nicht?", "Stell eine Diagnose für den Drucker, der offline ist", "Was hängt in der Warteschlange?"], // T-0821b
        ["STUDIO-REMOTE-01"] = ["Leg eine SSH-Verbindung zum Raspberry Pi 192.168.178.30 an, Benutzer pi", "Leg einen Remotedesktop zum Büro-PC an", "Leg eine Verbindung zum NAS per SSH an"], // T-0821b
        ["STUDIO-FILESYNC-01"] = ["Schlag Filter für Zwischendateien und Vorschaubilder vor", "Schließ Bau-Ordner wie bin und obj vom Abgleich aus", "Schließ Sicherungskopien *.bak und *.old aus"], // T-0821c
        ["STUDIO-BACKUP-01"] = ["Leg einen Auftrag für meine Bilder an, Erinnerung jeden Monat", "Sichere Dokumente wöchentlich und behalte 10 Stände", "Leg einen Auftrag für Musik und Videos als Ordner an"], // T-0821c
        ["STUDIO-SMARTHOME-01"] = ["Leg einen Ablauf an: um 22:00 Uhr Licht Flur aus", "Bei Sonnenuntergang die Stehlampe einschalten", "Wenn Bewegung Flur ausgelöst wird, Licht Flur einschalten"], // T-0823a
        ["STUDIO-HEATING-01"] = ["Leg ein Büro mit 14 m², 10 m² Außenwand und 2 m² Fenster an", "Leg ein Bad mit 8 m² und 24 Grad an", "Leg ein Gästezimmer mit 12 m² an"], // T-0823a
        ["STUDIO-NETPLAN-01"] = ["Setz vier Kameras in den Plan und schließ sie an", "Setz einen Access Point ins Obergeschoss und schließ ihn an", "Setz zwei PCs für das Büro in den Plan"], // T-0823a
        ["STUDIO-MCU-01"] = ["Leg eine LED, einen Taster und einen Drehregler am Arduino Uno an", "Plan ein I2C-Display und einen analogen Sensor am ESP32", "Füg einen Servo hinzu"], // T-0823b
        ["STUDIO-WOODWORK-01"] = ["Bau ein Regal, 80 cm breit, 180 cm hoch, 30 cm tief, mit 4 Böden", "Plan einen Tisch aus Buche, 140 × 80 cm, 75 cm hoch", "Füg einen Kasten 60 × 40 × 35 cm hinzu"], // T-0823b
        ["STUDIO-GARDEN-01"] = ["Leg ein Beet mit Möhren und Zwiebeln an", "Leg ein Hochbeet 1 × 2 m mit Kopfsalat und Radieschen an", "Leg ein Tomatenbeet 1,2 × 4 m an"], // T-0823c
        ["STUDIO-RENOVATE-01"] = ["Leg ein Wohnzimmer 5 × 4 m an, streichen und Boden verlegen", "Leg ein Bad 2,6 × 2 m mit Fliesen an", "Leg ein Schlafzimmer 4 × 3,5 m an, tapezieren"], // T-0823c
        ["STUDIO-PIXELGAME-01"] = ["Wenn der Spieler die Münze berührt, gibt es 50 Punkte", "Neue Regel: Nach 60 Sekunden ist das Spiel verloren", "Neue Regel: Bei 300 Punkten ist das Spiel gewonnen"], // T-0824a
        ["STUDIO-MODS-01"] = ["Gib der Spielfigur im Mod 5 Leben statt bisher", "Setz im Mod die Sprunghöhe der Spielfigur auf 70", "Setz im Mod das Tempo der Spielfigur auf 120"], // T-0824a
        ["STUDIO-MATERIAL-01"] = ["Füg Rost hinzu", "Leg für eine alte Mauer eine Schicht aus roten Ziegeln an", "Füg dunklen Schmutz in den Vertiefungen hinzu"], // T-0824b
        ["STUDIO-CHARACTER-01"] = ["Füg Gehen hinzu", "Lass die Figur mit 4 m/s laufen", "Füg Hinsetzen auf einen Stuhl hinzu"], // T-0824b
        ["STUDIO-ARCHTOUR-01"] = ["Füg einen Kamerapunkt im Wohnzimmer hinzu", "Zeig mir die Küche als Kamerapunkt", "Füg einen Kamerapunkt im Flur hinzu"], // T-0824b
        ["STUDIO-GAMEAUDIO-01"] = ["Leg Schritte auf Holz mit vier Varianten an", "Mach für mein Spiel einen Münzklang mit drei Varianten", "Leg eine knarrende Tür an, tief und langsam"], // T-0824c
        ["STUDIO-BOARDGAME-01"] = ["Mach acht Ereigniskarten für ein Wanderspiel, jede nur einmal", "Schreib zehn Schatzkarten für ein Piratenspiel, jede nur einmal", "Leg sechs Wetterkarten für mein Wegspiel an, jede zweimal"], // T-0824c
        ["STUDIO-CLI-01"] = ["Bau einen Befehl, der aus Breite und Höhe eine Fläche rechnet", "Mach einen Befehl, der Kilometer und Liter in Verbrauch umrechnet", "Leg einen Befehl an, der aus Stunden und Stundenlohn den Lohn rechnet"], // T-0825a
        ["STUDIO-INSTALLER-01"] = ["Schreib Neuerungen: schnellerer Start, dunkle Farben und ein Fehler beim Speichern behoben", "Schreib Neuerungen zur ersten Version mit Suche, Export und Drucken", "Fass diese Änderungen für Nutzer zusammen: neue Suche, weniger Abstürze, größere Schrift"], // T-0825a
        ["STUDIO-ADDON-01"] = ["Leg Befehle an, die Objekte auf den Boden stellen und eine Treppe bauen", "Leg einen Befehl an, der die Auswahl fortlaufend nummeriert", "Leg Befehle zum Sortieren von Zeilen und Zählen von Wörtern an"], // T-0825a
        ["STUDIO-DESKTOPAPP-01"] = ["Leg ein Formular mit Feldern für Vorname, Nachname und E-Mail an", "Leg ein Eingabefeld und einen Knopf zum Speichern an", "Leg eine Liste und einen Knopf zum Eintragen an"], // T-0825a
        ["STUDIO-ANDROID-01"] = ["Füg einen Knopf „Liste leeren“ hinzu, der die Einkaufsliste leert", "Mach einen Knopf, der den Timer anhält", "Füg einen Knopf hinzu, der „Gespeichert“ meldet"], // T-0825b
        ["STUDIO-TVWATCH-01"] = ["Füg einen Knopf hinzu, der 5 Minuten zum Timer dazuzählt", "Mach einen Knopf, der kurz vibriert", "Füg einen Knopf hinzu, der den Zähler auf 0 setzt"], // T-0825b
        ["STUDIO-BROWSEREXT-01"] = ["Ersetze auf meinen Seiten „Colour“ durch „Farbe“", "Blende auf der Seite alles mit der Klasse „hinweis“ aus", "Heb das Wort „Angebot“ farbig hervor"], // T-0825b
        ["STUDIO-SERVER-01"] = ["Plane eine Node-App mit Datenbank und einem Webserver davor", "Leg für meine Python-App eine Datenbank und einen Zwischenspeicher an", "Leg einen Webserver für eine einfache Seite im Plan an"], // T-0825c
        ["STUDIO-GAMESERVER-01"] = ["Leg eine Bestenliste für die gesammelten Münzen in meinem Spiel an", "Leg eine Bestenliste für die schnellste Zeit in meinem Rennspiel an", "Leg eine Bestenliste an, bei der wenige Schläge am besten sind"], // T-0825c
        ["STUDIO-CHATBOT-01"] = ["Leg eine Frage an, ob es um Verkauf oder Reparatur geht", "Leg eine Frage an, welche Größe der Besucher für sein Shirt sucht", "Leg eine Frage an, ob der Besucher einen Termin möchte"], // T-0825c
        ["STUDIO-DOCS-01"] = ["Leg eine Seite an, wie man das Programm auf dem PC einrichtet", "Leg eine Seite mit Antworten auf häufige Fragen zur App an", "Leg eine Seite an, die alle Einstellungen des Programms erklärt"], // T-0825c
    };

    /// <summary>Chips für ein Studio (leer = keine Vorschläge hinterlegt).</summary>
    Control PromptChipRow(string studio, TextBox box)
    {
        var row = new WrapPanel { Name = "auftrag-chips", Margin = new Thickness(30, 0, 0, 0) };
        if (!PromptChips.TryGetValue(studio, out var chips)) { row.IsVisible = false; return row; }
        var i = 0;
        foreach (var c in chips)
        {
            var b = new Button { Name = $"auftrag-chip-{i++}", Content = c, FontSize = 12, Padding = new Thickness(10, 3), Margin = new Thickness(0, 0, 6, 4), CornerRadius = new CornerRadius(12),
                Background = Brush.Parse("#1AFFFFFF"), BorderBrush = EdgeLit, BorderThickness = new Thickness(1), Foreground = Text };
            ToolTip.SetTip(b, "Als Auftrag einsetzen – mit „Los“ startest du ihn");
            var text = c; b.Click += (_, _) => { box.Text = text; box.Focus(); box.CaretIndex = text.Length; };
            row.Children.Add(b);
        }
        // Chips nur, solange nichts getippt ist
        void Sync() => row.IsVisible = string.IsNullOrWhiteSpace(box.Text);
        box.TextChanged += (_, _) => Sync(); Sync();
        return row;
    }
}
