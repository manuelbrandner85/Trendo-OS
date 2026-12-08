using System.Text;

namespace Trendo.Core.PromptAction;

public sealed record StudioProfile(
    string Id,
    string Title,
    string Area,
    string Existing,
    string PlannedAction,
    string Inputs,
    string Outputs,
    string Blocker);

/// <summary>Alle Einträge aus StudioCatalog. Reife kommt nur aus registrierten Adaptern, nie aus der Wunschliste.</summary>
public static class CapabilityCatalog
{
    private static readonly StudioProfile[] All =
    [
        P("STUDIO-LETTER-01", "Briefe schreiben", "Arbeiten & Büro", "Letters, LetterArchive, LetterCase, PdfExport", "Brief als DOCX entwerfen", "Absender, Empfänger, Betreff, Text", "DOCX, optional PDF", "Über den KI-Auftrag entsteht das PDF nur, wenn LibreOffice (soffice) vorhanden ist. Im Programm „Briefe“ schreibt Trendo das PDF selbst, ohne LibreOffice."),
        P("SYS-10", "Texte & Tabellen", "Arbeiten & Büro", "Ooxml, Csv, Pdf, Writing", "Dokument oder Tabelle mit geprüfter Formel", "Text oder Zellen", "DOCX, XLSX", "Über den KI-Auftrag nur Grundrechenarten und SUMME; Trendo liest das Ergebnis selbst zurück, kein fremdes Programm rechnet nach. Text, Tabelle, Präsentation und PDF arbeiten ohne LibreOffice."),
        P("SYS-09", "E-Mails & Termine", "Arbeiten & Büro", "MailCenter", "Entwurf, Versand nur mit Freigabe", "Empfänger, Betreff, Text", "EML-Entwurf", "Über den KI-Auftrag entsteht nur der Entwurf; von dort wird nichts verschickt. Im Programm „E-Mail“ sendest du selbst über dein eingerichtetes Postfach (SMTP)."),
        P("X-11", "Neues Projekt starten", "Arbeiten & Büro", "ProjectStore", "Projekt anlegen", "Projekt-ID", "Projektordner, Text", "Es entsteht ein Projektordner. Es öffnet sich kein Fenster."),
        P("SYS-02", "Kleine Helfer & Musik", "Arbeiten & Büro", "Calc, NoteStore, FileShelf", "Notiz oder Rechnung", "Text oder Ausdruck", "Notiz, Zahl", "Musik abspielen und Dateien verschieben sind nicht angeschlossen."),
        P("STUDIO-DECKDESIGN-01", "Präsentationen gestalten", "Arbeiten & Büro", "DeckDesign, SlideDoc, SlideFiles, SlidePdf", "Präsentation gestalten", "Gliederung, Design, Redezeit", "Präsentation (PPTX), Folienplan (TXT); im Studio auch PDF", "Gestaltet nur nach Regeln und Vorlagen; Bilder musst du selbst einfügen. Die KI erfindet keine Zahlen."),
        P("STUDIO-DOCSCAN-01", "Dokumente scannen", "Arbeiten & Büro", "DocScan, VisionPlus.Homography, PdfTools, Ocr", "Scan-Auftrag anlegen", "Titel, Datum, Modus", "Scan-Auftrag (TXT); im Studio mehrseitige PDF", "Scanner (WIA/TWAIN) und Kamera sind nicht angeschlossen – es werden Fotos und Bilder eingelesen. Texterkennung braucht Tesseract."),
        P("STUDIO-DAYPLAN-01", "Tagesplaner", "KI & Automatik", "DayPlanner, Calendar", "Tag planen", "Aufgaben, Termine, Arbeitszeit", "Tagesplan (TXT), im Studio auch Kalenderdatei (ICS)", "Trägt nichts in den Kalender ein; die Kalenderdatei importierst du selbst."),
        P("STUDIO-CV-01", "Bewerbung & Lebenslauf", "Arbeiten & Büro", "CvCheck, CvText, CvPdf, Anschreiben, Mappe, LetterPdf, PdfTools", "Lebenslauf prüfen", "Name, Stationen, Ausbildung, Kenntnisse, Sprachen, Anzeige", "Prüfbericht und ATS-Fassung (TXT), im Studio PDF/DOCX, Anschreiben, Mappe", "Versendet nichts; Bewerbungen schickst du selbst ab."),
        P("STUDIO-CARDS-01", "Karten & Einladungen", "Arbeiten & Büro", "Karten, KartenVorlagen, KartenPdf, Gaeste", "Karte anlegen", "Anlass, Format, Datum, Ort, Gäste", "Kartenplan mit Gästeliste (TXT), im Studio Druck-PDF und CSV", "Druckt und versendet nichts."),
        P("STUDIO-CONTRACTS-01", "Verträge-Ordner", "Arbeiten & Büro", "Vertraege, Ics, LetterKit, LetterPdf", "Kündigungsfrist berechnen", "Beginn, Laufzeit, Verlängerung, Frist, Kosten", "Fristbericht (TXT), im Studio Kalenderdatei und Kündigungsschreiben", "Kündigt nichts und versendet nichts – der Brief bleibt ein Entwurf."),
        P("STUDIO-PDFTOOLS-01", "PDF-Werkstatt", "Arbeiten & Büro", "PdfTools (Trendo PDF), PdfView", "PDF-Auftrag vorbereiten", "Aktion, Seiten, Seitenzahl", "Arbeitsauftrag (TXT), im Studio neue PDF-Dateien", "Die KI bearbeitet keine PDFs selbst; ausgeführt wird in der Werkstatt, das Original bleibt."),
        P("STUDIO-FORMS-01", "Formulare ausfüllen", "Arbeiten & Büro", "PdfFormular, FormProfile, PdfTools", "Formularfelder zuordnen", "Feldnamen des Formulars", "Zuordnung (TXT), im Studio ausgefüllte PDF", "Ausgefüllt und abgeschickt wird nur von dir; „Meine Angaben“ bleiben lokal."),
        P("STUDIO-ONLINE-BUSINESS-01", "Online verkaufen", "Business & Geld", "BusinessStudio", "Geschäftsplan rechnen", "Preis, Kosten, Menge", "Markdown", "Nur eine Schätzung aus deinen Zahlen. Kein Shop, keine Zahlung, keine Rechtsberatung."),
        P("STUDIO-POD-01", "Print on Demand", "Business & Geld", "PodCheck, PodPrice, PodLegal", "Druckdatei prüfen und Preis rechnen", "Motiv, Produkt, Kosten", "Prüfbericht, Verkaufstext", "Über den KI-Auftrag nur Prüfung und Preis; von dort wird nichts online gestellt und nichts bestellt. Im Studio lassen sich Printful, Printify, Stripe und Netlify mit dem eigenen Konto verbinden; veröffentlicht und bestellt wird nur nach Freigabe."),
        P("SPEC-11", "Geld & Rechnungen", "Business & Geld", "Finance, Ledger", "Rechnung mit Decimal rechnen, nicht buchen", "Verkäufer, Käufer, Positionen", "HTML-Entwurf", "Über den KI-Auftrag wird nichts gebucht und nichts bezahlt. Im Programm trägt „Rechnung erstellen“ die Einnahme ein. Keine Steuerberatung."),
        P("CORE-08", "Videos & Fotos bearbeiten", "Kreativ & Medien", "MediaStudio, ffmpeg", "Datei wirklich umwandeln", "Quelldatei im Projekt", "Mediendatei", "Hochladen ist nicht angeschlossen. Umwandeln braucht ffmpeg."),
        P("STUDIO-MUSIK-01", "Trendo Musik", "Kreativ & Medien", "SongLibrary, AceStepClient (ACE-Step 1.5)", "Liedplan schreiben", "Thema, Stil", "Liedplan (TXT); im Studio MP3 (WAV/FLAC über ffmpeg)", "Über den KI-Auftrag entsteht nur der Liedplan. Das Lied mit Gesang erzeugst du im Studio; dafür muss ACE-Step in der KI-Bibliothek eingerichtet sein. Verlängern und Spuren trennen gehen mit dem Turbo-Modell nicht."),
        P("STUDIO-FILM-01", "Filme machen", "Kreativ & Medien", "Fountain, FilmBreakdowns, ShotPlan, FilmCut, VideoEdit (FFmpeg)", "Drehbuch, Shotliste und fertiger Film aus eigenen Clips und Fotos", "Drehbuch als Text, eigene Videos, Fotos, Musik", "Film (MP4) mit Untertiteln (SRT), Fountain, Shotliste (CSV)", "Der Film entsteht aus deinen eigenen Clips und Fotos; wo Material fehlt, steht eine Texttafel. Trendo dreht keine Szenen und erzeugt hier keine Videoclips. Einzelne Storyboard-Bilder malt die lokale Bild-KI, wenn sie eingerichtet ist. Gerendert wird nur auf deinen Klick, mit FFmpeg."),
        P("STUDIO-LOGO-01", "Logos & Marken", "Kreativ & Medien", "LogoKit", "Logo als SVG entwerfen", "Name, Farben, Form", "SVG, Markenpaket (MD)", "Keine Markenrecherche beim Amt. Bilder-KI ist hier nicht angeschlossen."),
        P("STUDIO-PODCAST-01", "Podcast aufnehmen", "Kreativ & Medien", "PodcastKit, ffmpeg", "Shownotes und Kapitel schreiben", "Titel, Kapitel, Aufnahme", "Shownotes (MD), Kapiteldatei, RSS, MP3", "Lautheit braucht ffmpeg. Veröffentlichen macht die Person selbst."),
        P("STUDIO-COMIC-01", "Comics & Storyboards", "Kreativ & Medien", "ComicKit", "Comicseite anlegen", "Geschichte, Bilder", "SVG-Seite, Storyboard (MD)", "Bilder entstehen nicht hier, sie werden eingesetzt."),
        P("STUDIO-BOOK-01", "Bücher schreiben", "Kreativ & Medien", "BookKit", "Buch gliedern", "Titel, Kapitelzahl, Idee", "Manuskript (MD), E-Book (EPUB)", "Ohne Claude nur Gerüst und Statistik, kein Text."),
        P("STUDIO-ANIM-01", "Animation & Motion", "Kreativ & Medien", "AnimKit, ffmpeg", "Titel animieren", "Text, Bewegung", "Animiertes SVG, Video (MP4)", "Video braucht ffmpeg. Keine Figurenanimation."),
        P("STUDIO-ART-01", "Künstlerstudio", "Kreativ & Medien", "StrokeEngine, PaintDoc, PaintFiles, Palettes, Mannequin, Sketch", "Malvorlage anlegen", "Motiv, Format, Farben, Spiegeln", "Malvorlage (ORA mit Ebenen), Palette (GPL)", "Malen selbst geschieht mit Stift oder Maus im Studio; die KI malt keine fertigen Bilder."),
        P("STUDIO-PHOTOS-01", "Fotos verwalten", "Kreativ & Medien", "PhotoOrganizer, PhotoAlbum, Renamer", "Fotos ordnen (Probelauf)", "Fotoordner, Zielordner", "Plan, Kopien oder verschobene Fotos", "Über die KI nur der Probelauf; einsortiert wird im Studio nach Bestätigung."),
        P("STUDIO-TV-01", "TV & Live", "Kreativ & Medien", "TvLibrary, M3u, Xmltv, mpv, ffmpeg", "Senderliste und Programmführer zeigen", "Senderliste (M3U/Xtream), EPG", "Wiedergabe, Aufnahme (TS)", "Trendo bringt keine Sender mit. Aufnehmen braucht ffmpeg, Abspielen mpv."),
        P("SPEC-15", "Live streamen", "Kreativ & Medien", "Live-Studio der App", "Sendungsplan", "Titel, Ablauf", "Plan", "Über den KI-Auftrag entsteht nur der Plan; gesendet wird von dort nichts. Im Studio startest du den Stream selbst, nach Zustimmung."),
        P("SPEC-08", "Kleidung & Produkte entwerfen", "Kreativ & Medien", "Größen- und Schnittlogik der App", "Maße prüfen", "Maße", "Größentext", "Nur die Größentabelle. Es wird nichts bestellt."),
        P("X-07", "Freie Bilder & Klänge finden", "Kreativ & Medien", "OpenSource, FreeAssets", "Quelle mit Lizenz merken; freies Stück von Poly Haven laden", "Name und Lizenz; zum Laden „Holen: ja“ und „Asset: Kennung“", "Hinweis; geladene Dateien mit Lizenz- und Quellenbeleg (HERKUNFT.txt)", "Geladen wird nur nach deiner Freigabe und nur CC0-Stücke von Poly Haven, höchstens 2 MB je Datei."),
        P("CORE-12", "KI-Anweisungen schreiben", "KI & Automatik", "PromptLibrary", "Vorlage füllen", "Vorlage, Platzhalter", "Text", "Die Vorlage wird gefüllt. Die KI wird nicht gefragt."),
        P("CORE-05", "3D-Modelle erstellen", "3D & Spiele", "Scene3D, Mesh3D, Studio3D", "Modelldatei, Render nur mit Blender", "Form und Maße", "OBJ, optional Blend", "Blender wird aus dem Auftrag nicht gestartet. OBJ und die eingebaute Vorschau brauchen es nicht."),
        P("STUDIO-CONSOLE-01", "Konsolenspiele portieren", "3D & Spiele", "ConsolePortKit, console-skill, PS2Recomp", "Portierung planen", "Spiel, eigenes Abbild", "Plan, später ein Programm", "Nur eigene PS2-Spiele. Trendo liefert keine Spiele und kein BIOS. Portieren macht Claude mit den Skills und ist experimentell."),
        P("STUDIO-SUMMARY-01", "Texte zusammenfassen", "KI & Automatik", "SummaryKit", "Text zusammenfassen", "Text, Länge", "Zusammenfassung (MD)", "Ohne Claude nur die wichtigsten Sätze, keine eigene Formulierung."),
        P("STUDIO-IMAGEAI-01", "Bilder mit KI", "KI & Automatik", "ImageAiKit, stable-diffusion.cpp", "Bildauftrag vorbereiten", "Beschreibung, Stil, Format", "PNG mit Herkunftsnachweis", "Malen braucht FLUX.2 klein aus der KI-Bibliothek (frei nutzbar); SD/SDXL Turbo nur ausdrücklich zugelassen, mit Lizenzhinweis."),
        P("STUDIO-VIDEOAI-01", "Videos mit KI", "KI & Automatik", "VideoAiKit, ImageAiKit, stable-diffusion.cpp, ffmpeg", "Szenenplan für ein KI-Video", "Szenen, Titel", "Szenenplan, Standbilder, Video (MP4) mit Herkunftsnachweis", "Bilder braucht die lokale Bild-KI, das Video ffmpeg; höchstens 60 Sekunden. Echte KI-Videoclips nur über das eigene kie.ai-Konto."),
        P("STUDIO-AGENTS-01", "KI-Agenten bauen", "KI & Automatik", "AgentBlueprint, AgentCenter, StudioAgentsExport", "Eigenen KI-Helfer entwerfen", "Name, Aufgabe, Anweisungen, Werkzeuge", "Claude-Code-Subagent (MD), Trendo-Rolle", "Gespeichert wird erst nach Ordnerwahl, nie überschrieben; keine Schlüssel im Text."),
        P("STUDIO-MODELS-01", "KI-Modelle vergleichen", "KI & Automatik", "ModelCompare, IntelligenceCore", "Vergleichsfragen vorbereiten", "Fragen", "Ergebnistabelle (MD, CSV)", "Gefragt wird nur bei eingerichteten KI-Quellen; ohne Quelle ein Hinweis."),
        P("STUDIO-TRAIN-01", "Eigene KI trainieren", "KI & Automatik", "TextClassifier (Naive Bayes)", "Textklassifikator trainieren", "Beispiele: Text = Kategorie", "Modell (JSON), Auswertung (MD)", "Nur Textkategorien, kein Sprachmodell; gut ab etwa 20 Beispielen je Kategorie."),
        P("CORE-06", "Spiele bauen", "3D & Spiele", "GameStudio", "Browser-Spiel, Unreal nur wenn installiert", "Vorlage, Name", "HTML oder uproject", "Der Unreal-Editor wird nicht gestartet. Browser-Spiel und Projektdatei gehen ohne ihn."),
        P("SPEC-04", "3D-Modelle ansehen", "3D & Spiele", "XrInspector, XrPlus, Mesh3D", "3D-Modell prüfen", "3D-Datei im Projekt (GLB, glTF, OBJ, STL)", "Prüfbericht (MD)", "Liest das Modell nur, verändert es nicht. Die Seitengruppe steht nicht in der Übersicht; Modell-Prüfer und 3D-Bibliothek erreichst du aus 3D-Druck, Architektur und über die Suche."),
        P("SPEC-09", "Gegenstände einscannen", "3D & Spiele", "PhotoScan, PointCloud", "Scan aus echten Bildern", "Bilder", "keine", "COLMAP und Meshroom werden aus dem Auftrag nicht gestartet. Punktwolken (PLY, XYZ) bearbeitest du im Programm „Punktwolke“."),
        P("SPEC-01", "Wohnung planen", "Technik & Fachgebiete", "Flächenrechnung der App", "Fläche aus Maßen", "Länge, Breite", "SVG, Fläche", "Nur Fläche, Bedarf und Grundriss. Es wird nichts bestellt."),
        P("SPEC-02", "Schaltungen berechnen", "Technik & Fachgebiete", "Elektronik-Rechner der App", "Widerstand und LED prüfen", "Spannung, Strom", "Zahl mit Einheit", "Nur die Rechnung. Es wird keine Schaltung aufgebaut."),
        P("SPEC-03", "Statik nachrechnen", "Technik & Fachgebiete", "Balkenrechnung der App", "Balken mit Annahmen prüfen", "Last, Länge, Profil", "Prüftext", "Nur die eingebaute Balkenrechnung. Keine Prüfung durch eine Fachperson."),
        P("SPEC-10", "Geräte überwachen", "Technik & Fachgebiete", "Messwert-Ansichten der App", "Messreihe zeigen", "Werte", "Tabelle", "Über den KI-Auftrag nur die eingetippten Werte. Im Studio liest Trendo Live-Messwerte über MQTT mit; geschaltet wird nichts."),
        P("SPEC-13", "Routen & Karten", "Technik & Fachgebiete", "Routenlogik der App", "Strecke aus Punkten", "Punkte", "Länge", "Über den KI-Auftrag nur die Strecke. Im Programm „Karten & Touren“ lädt Trendo mit Internet OpenStreetMap-Kacheln."),
        P("SPEC-14", "Fräsen & Fertigen", "Technik & Fachgebiete", "Drehzahlrechnung der App", "Nur rechnen, keine Maschine starten", "Werkzeug, Material", "Drehzahl", "Keine Fräs- oder Maschinenbefehle aus einem Prompt."),
        P("SPEC-05", "Messwerte auswerten", "Wissen & Lernen", "Science", "Messreihe auswerten", "Werte", "Kennzahl", "Nur die eingebaute Statistik. Keine wissenschaftliche Beratung."),
        P("SPEC-06", "Lernen mit Karteikarten", "Wissen & Lernen", "Karteikarten der App", "Karte anlegen", "Vorderseite, Rückseite", "CSV", "Nur die Karte auf diesem PC. Es gibt keinen Kurs."),
        P("SPEC-07", "Texte übersetzen", "Wissen & Lernen", "bestehendes Basisstudio, kein 2.0-Ausbau", "keine neue Übersetzung über diesen Auftrag", "keine", "keine", "Language & Localization Studio 2.0 bleibt abgelehnt. Kein neuer Übersetzungsadapter."),
        P("CORE-10", "Wissen merken", "Wissen & Lernen", "Knowledge", "Notiz ins eigene Wissen", "Text", "Eintrag", "Nur der eigene Eintrag auf diesem PC. Es wird nichts hochgeladen."),
        P("SYS-08", "Sicher recherchieren", "Wissen & Lernen", "ResearchDesk", "Seite nur lesen", "Adresse", "Lesetext", "Nur der Lesemodus. .onion, das eigene Netz und Downloads bleiben draußen. Offline wird nichts geholt."),
        P("STUDIO-CITE-01", "Recherche mit Quellen", "KI & Automatik", "CiteKit, ResearchDesk", "Quelle zitieren", "Titel, Autorin, Jahr, Verlag oder URL, Stil", "Quellenangabe (MD) mit BibTeX", "Nur Formatieren und Prüfen der Angaben. Ob die Quelle die Aussage belegt, prüft Claude im Studio."),
        P("CORE-02", "KI fragen", "KI & Automatik", "IntelligenceCore.AskAsync", "Frage an die lokale KI", "Frage", "Antwort", "Nur die angeschlossene lokale KI. Ohne erreichbare Quelle gibt es keine Antwort."),
        P("CORE-03", "KI-Team einsetzen", "KI & Automatik", "AgentCenter", "Team um Rat fragen", "Aufgabe, Team", "Text", "Nur die vorhandenen Rollen. Ohne lokale KI gibt es keinen Rat."),
        P("X-05", "Kostenlose KI finden", "KI & Automatik", "KiCatalog, nur Loopback", "Lokale Quelle prüfen", "keine", "Status", "Nur Loopback aus dem Katalog. Kostenpflichtige und Online-Konten werden nicht gefragt."),
        P("SYS-05", "Aufgaben automatisieren", "KI & Automatik", "WorkflowEngine", "Ablauf planen", "Schritte", "Ablauf", "Nur der Plan. Der Ablauf verschiebt und kopiert nichts."),
        P("X-01", "Großprojekte umsetzen", "KI & Automatik", "bestehende Studios", "Studios nur nennen", "Ziel", "Plan", "Nur die Namen der Studios. Es wird nichts ausgeführt."),
        P("STUDIO-CODEAI-01", "Code mit KI", "KI & Automatik", "CodeAiKit, CodeProject, DevStudio", "Projekt untersuchen", "Projektordner", "Bericht (MD) mit Projektart und Testbefehl", "Über die KI wird nichts ausgeführt; Tests startet das Studio nach Bestätigung."),
        P("STUDIO-VISION-01", "Bilder erkennen", "KI & Automatik", "VisionKit, Tesseract (optional)", "Bildfakten auflisten", "Bildordner", "Liste (MD) mit Format, Größe und EXIF", "Schärfe, Helligkeit, Farben und Texterkennung nur im Studio; Texterkennung braucht Tesseract."),
        P("CORE-07", "Webseite bauen", "Entwickeln", "DevStudio", "Projektvorlage anlegen, nicht veröffentlichen", "Vorlage, Name", "Quelltext", "Über den KI-Auftrag wird nichts veröffentlicht und nichts hochgeladen. Im Studio lädst du die Seite selbst zu Netlify hoch, mit eigenem Konto und Zustimmung."),
        P("X-03", "Apps zusammenklicken", "Entwickeln", "PageBuilder", "Seitenentwurf", "Inhalt", "HTML, seite.json", "HTML und Formulardatei im Projekt. Kein Shop, kein 3D, kein Pixel-Streaming. Veröffentlichen ist nicht angeschlossen."),
        P("X-06", "Projekte von GitHub holen", "Entwickeln", "OpenSource", "Nur anzeigen, nicht mergen", "Name", "Hinweis", "Der KI-Auftrag erklärt nur die Lizenz und klont selbst nichts. Im Studio holt „Quellcode holen“ eine echte Kopie (git clone, neuester Stand, mit Herkunftsdatei) in den Ordner „Open Source“; „Im Code-Editor“ öffnet sie mit erkannter Bauanleitung. Fertige Windows-Programme richtet „Installieren & starten“ mit Prüfsumme ein, Installer erst nach Signaturprüfung und eigener Bestätigung."),
        P("X-04", "Trendo erweitern", "Entwickeln", "ExtensionCatalog", "Erweiterung entwerfen", "Name", "Entwurf", "Nur der Entwurf. Es wird nichts installiert."),
        P("X-10", "Programme nachbauen", "Entwickeln", "CleanRoom", "Nur eigene Beschreibung", "Verhalten", "Entwurf", "Nur die Beschreibung im Projekt. Keine Rechtsberatung und kein Originalcode."),
        P("CORE-01", "Desktop einrichten", "System & Sicherheit", "UserSettings, Startseite T-0218", "Desktop nur zeigen", "keine", "Text", "Nur Anzeige. Desktop, Startmenü und Fenster richtest du unter Einstellungen → Startbildschirm ein."),
        P("SYS-01", "Startmodus wählen", "System & Sicherheit", "OsMode", "Modus nur anzeigen", "keine", "Hinweis", "Nur der erkannte Modus. Es wird nichts umgestellt."),
        P("CORE-11", "Daten schützen", "System & Sicherheit", "ISecretStore", "Speicher nur nennen", "keine", "Text", "Nur der Name des Speichers. Werte werden nicht gelesen, gesetzt oder gelöscht."),
        P("SPEC-12", "System auf Gefahren prüfen", "System & Sicherheit", "ForensicsLab, 120 Stunden", "Forensik unverändert lassen", "keine", "keine", "Verbesserung 34 bleibt abgelehnt. Die 120-Stunden-Regel wird nicht angetastet."),
        P("SYS-03", "Downloads & Links", "System & Sicherheit", "ResearchDesk", "Datei nach Freigabe laden", "Adresse", "Datei", "Erst nach der Freigabe, höchstens 2 MB, nur http(s) im Lesemodus. Ohne „Laden: ja“ passiert nichts."),
        P("SYS-04", "Programme installieren", "System & Sicherheit", "DependencyManager", "Katalogprogramm nach Zustimmung und Freigabe", "Programm", "Plan oder Prüfergebnis", "Nur Katalogprogramme, nur nach Lizenzdatei und Freigabe. winget läuft nicht von allein."),
        P("SYS-06", "Dateien teilen", "System & Sicherheit", "FolderShare, ShareServer", "Ordner im Projekt nach Freigabe", "Ordner", "Hinweis", "Nur ein Ordner im Projekt, nur nach Freigabe, höchstens 24 Stunden. Ohne „Teilen: ja“ passiert nichts."),
        P("SYS-07", "Geräte erkennen", "System & Sicherheit", "DeviceScanner", "Geräte nur nennen", "keine", "Liste", "Nur die gelesene Liste. Es wird kein Gerät gestartet."),
        P("SYS-11", "Programme starten", "System & Sicherheit", "ExternalApps", "Programm aus der Liste nach Freigabe", "Programm, Datei", "Plan", "Nur die feste Liste und eine Datei im Projekt, nur nach Freigabe."),
        P("SYS-12", "Schrift & Farben anpassen", "System & Sicherheit", "UserSettings, Design 41", "Darstellung nur zeigen", "keine", "Text", "Nur Anzeige. Schrift und Farben bleiben beim laufenden Design."),
        P("SYS-13", "Qualität prüfen", "System & Sicherheit", "AuditLog, SelfHealer", "Protokoll schreiben", "keine", "Protokoll", "Protokoll und Prüfung. Der Explorer wird nicht geöffnet."),
        P("X-02", "Einrichten & Reparieren", "System & Sicherheit", "SelfHealer", "Nur prüfen", "keine", "Protokoll", "Über den KI-Auftrag nur die Prüfung. Im Studio repariert „Jetzt prüfen und reparieren“ die sicheren Fälle. Verbesserung 35 bleibt offen."),
        P("X-08", "Handy verbinden", "System & Sicherheit", "MobileBridge", "adb-Liste, wenn adb schon da ist", "keine", "Liste", "Nur „adb devices -l“. Kein Spiegel, kein Foto, keine Installation."),
        P("CORE-04", "PC, Pi & Handy verbinden", "System & Sicherheit", "FusionStore", "Verbund nur zeigen", "keine", "Liste", "Nur die gespeicherten Geräte. Es wird nichts gekoppelt."),
        P("X-09", "Leistung anzeigen", "System & Sicherheit", "ResourceMonitor, SystemMetrics", "Messwerte lesen", "keine", "Messwert", "Nur die gelesenen Messwerte. Es wird kein Programm beendet."),
        // T-0780 (Etappe 0.9.113 „Wissen & Lernen“)
        P("STUDIO-REFERAT-01", "Referate & Hausarbeiten", "Wissen & Lernen", "ReferatKit, CiteKit, TextDoc (DOCX/ODT/PDF), SlideDoc (PPTX/ODP)", "Gliederung anlegen", "Thema, Punkte des Hauptteils", "Gliederung (MD), im Studio Arbeit als DOCX/ODT/PDF und Folien als PPTX/ODP", "Über den Auftrag nur das Gliederungs-Gerüst. Text und Zitate entstehen im Studio; zitiert wird nur aus den eigenen Quellen, nichts wird abgegeben."),
        P("STUDIO-TIMELINE-01", "Zeitleisten", "Wissen & Lernen", "TimelineKit, HistDate", "Ereignisse als Tabelle", "Zeilen mit Datum, Titel und Spur", "Tabelle (CSV), im Studio Zeitleiste als SVG, PNG und PDF", "Über den Auftrag nur die geprüfte Tabelle. Daten werden nicht geraten; unlesbare Zeilen werden genannt."),
        // T-0781 Wissen & Lernen (Freigabe 26.11.2026)
        P("STUDIO-MATH-01", "Mathe-Helfer", "Wissen & Lernen", "MatheKern, Bruch, Polynom, Rechenblatt, GraphView", "Aufgabe mit Lösungsweg rechnen", "Aufgabe, Art (Gleichung, System, Bruch, Ableiten …)", "Lösungsweg (MD); im Studio Rechenblatt als PDF, LaTeX, Markdown", "Gerechnet wird nur im eigenen Rechenkern; die KI übersetzt höchstens eine Textaufgabe. Integrale nur für Grundfunktionen und Polynom mal e/sin/cos; Gleichungen höheren Grades ohne rationale Nullstelle nur als Näherung."),
        P("STUDIO-SCIENCE-01", "Naturwissenschaft", "Wissen & Lernen", "Elemente, Chemie, Einheiten, Formelsammlung, StatsPlus.Propagate", "Molmasse, Reaktion oder Einheiten rechnen", "Summenformel, Reaktionsgleichung oder Rechnung mit Einheiten", "Rechnung (MD); im Studio Laborheft als PDF, CSV, Markdown und Element-Tabelle", "Physik nur mit den Formeln der eingebauten Formelsammlung; keine Strukturformeln, keine Simulation. Messreihen wertet „Messdaten & Auswertung“ aus."),
        P("STUDIO-QUIZ-01", "Quiz erstellen", "Wissen & Lernen", "QuizKit, QuizText, QuizGift, QuizHtml, QuizPdf, LearnBox", "Quiz anlegen", "Fragen im Fragen-Format, Titel, Zeit", "Quiz als HTML, im Studio auch PDF mit Lösungen und GIFT für Moodle", "Veröffentlicht nichts; das Quiz gibst du selbst weiter. Ein Moodle-Import wurde hier nicht geprüft."), // T-0779
        P("STUDIO-COURSE-01", "Kurse erstellen", "Wissen & Lernen", "KursKit, KursHtml, Quiz aus STUDIO-QUIZ-01", "Kurs aus Gliederung", "Titel, Gliederung mit Kapiteln und Lektionen", "Kurs als Webseite (HTML), im Studio auch SCORM-1.2-Paket und Fortschritt (CSV)", "Lädt nichts auf eine Lernplattform hoch; das SCORM-Paket lädst du selbst hoch."), // T-0779
        P("STUDIO-TUTOR-01", "Nachhilfe mit KI", "Wissen & Lernen", "Nachhilfe, Fsrs, KI auf diesem PC", "Arbeitsblatt erstellen", "Thema, Anzahl", "Arbeitsblatt (MD) mit Lösungen", "Üben, Prüfen, Hinweise und KI-Übungen nur im Studio; die KI dort läuft nur auf diesem PC."),
        P("STUDIO-CODELEARN-01", "Programmieren lernen", "Wissen & Lernen", "CodeLernen, LernSandbox (AppContainer)", "Aufgabe als Datei", "Aufgabe", "Python-Datei mit Tests", "Tests laufen nur im Studio im abgeschotteten Lauf; ohne mitgeliefertes Python blockiert."),
        P("STUDIO-RECIPE-01", "Rezepte & Ernährung", "Wissen & Lernen", "RezeptKit, NaehrwertTabelle (USDA SR Legacy, CC0)", "Rezept als schema.org-Datei", "Name, Zutaten, Schritte", "JSON-LD (schema.org/Recipe) mit Nährwert-Richtwerten", "Wochenplan, Einkaufsliste, Druck und Import nur im Studio; Nährwerte sind Richtwerte, keine Beratung."), // T-0787
        P("STUDIO-FAMILY-01", "Stammbaum", "Wissen & Lernen", "FamilyKit, Gedcom, GenDate", "Personen als GEDCOM", "Zeilen „Name | Geschlecht | Geburt | Geburtsort | Tod | Sterbeort | Vater | Mutter“", "GEDCOM 5.5.1 (.ged) mit Prüfung; im Studio Baum (SVG, PNG, PDF), Bericht (PDF, DOCX, ODT), CSV", "Über den Auftrag nur die geprüften Zeilen; Daten werden nicht geraten, Lebende sind ausgeblendet. Abgleich mit Online-Stammbäumen gibt es nicht."), // T-0788
        P("STUDIO-DUNNING-01", "Mahnungen", "Business & Geld", "Mahnwesen, Rechnungen aus „Geld“, BizPdf", "Mahnschreiben mit Zinsrechnung", "Rechnung, Kunde, Betrag, Fällig", "Mahnschreiben (Text) mit Forderung und Verzugszinsen", "Mahnlauf, PDF und E-Mail-Entwurf nur im Studio; gesendet wird nur im Postfach nach eigener Bestätigung. Basiszins mit Stand von Hand pflegen, keine Rechtsberatung."), // T-0820a
        P("STUDIO-EXPENSE-01", "Belege & Spesen", "Business & Geld", "Spesen, DocScan, Tesseract (lokal), Datev", "Reisekosten mit Pauschalen", "Beginn, Ende, Kilometer, Mahlzeiten", "Reisekosten (CSV) je Tag", "Belege erfassen, Texterkennung und DATEV nur im Studio; nur Inlandspauschalen, keine Steuerberatung."), // T-0820a
        P("STUDIO-PRICING-01", "Preise kalkulieren", "Business & Geld", "Kalkulation, SheetFiles (XLSX mit Formeln), BizPdf", "Preis kalkulieren", "Material, Stunden, Zuschläge", "Kalkulationsschema (CSV) mit Deckungsbeitrag und Gewinnschwelle", "Varianten, Diagramm und XLSX nur im Studio; Zuschläge kommen von dir, keine Unternehmensberatung."), // T-0820a
        P("STUDIO-PRINT-01", "Flyer & Visitenkarten", "Business & Geld", "DruckKit, VectorKit, PDFsharp", "Visitenkarte als SVG", "Titel, Text, Kontakt, Format", "SVG der Vorderseite; im Studio Druck-PDF mit Beschnitt (TrimBox/BleedBox) und Schnittmarken, PNG 300 dpi", "Über den Auftrag nur die Vorderseite als SVG; Bestellen bei Druckereien gibt es nicht, CMYK nur einfach ohne Farbprofil."), // T-0820b
        P("STUDIO-SALESPAGE-01", "Verkaufsseiten", "Business & Geld", "Verkaufsseite, GestaltenKit, AxeCheck", "Verkaufsseite als HTML", "Angebot, Vorteile, Preise, Pflichtangaben", "Eigenständige HTML-Seite ohne Skripte; im Studio auch Ordner mit index.html und style.css", "Veröffentlichen nur über „Webseite bauen“ nach „Ja“; die Pflichtangaben-Prüfung ist keine Rechtsberatung."), // T-0820b
        P("STUDIO-NEWSLETTER-01", "Newsletter gestalten", "Business & Geld", "Newsletter, GestaltenKit, MailMime", "Newsletter als E-Mail-HTML", "Betreff, Text, Absender, Abmeldelink, Impressum", "E-Mail-HTML (600 px, Tabellen, Inline-Stile); im Studio Textfassung und .eml-Entwurf", "Senden nur über „E-Mails & Termine“ nach „Ja“ an eine Adresse – keine Massenversendung, keine Empfängerlisten."), // T-0820b
        P("STUDIO-SOCIAL-01", "Social Media planen", "Business & Geld", "SocialPlan, Ics, Calendar", "Redaktionsplan als CSV", "Beiträge: eine Zeile je Beitrag „Datum; Uhrzeit; Kanäle; Titel; Text“", "Redaktionsplan (CSV, Semikolon, UTF-8) mit Prüfung der Zeichengrenzen", "Veröffentlicht nichts. Kalender, Bildzuschnitt, Hashtag-Sammlung und Erinnerung nur im Studio."), // T-0820c
        P("STUDIO-PRODUCTPHOTO-01", "Produktfotos für Shops", "Business & Geld", "Produktfoto, Freisteller (U²-Net/IS-Net über onnxruntime), ProduktfotoSkia", "Bildvorgaben eines Shops", "Shop (amazon, ebay, etsy, shopify)", "Prüfliste (MD) mit Maßen, Hintergrund, Dateigröße, Stand und Quelle", "Freistellen, Zuschnitt und Export nur im Studio; der KI-Freisteller braucht einmaliges Einrichten (Laufzeit und Modell)."), // T-0820c
        P("STUDIO-BOOKING-01", "Terminbuchung", "Business & Geld", "Terminbuchung, BuchungsSeite, BuchungsServer (127.0.0.1), Ics", "Buchungsseite erstellen", "Anbieter, E-Mail, Termin, Dauer, Wochenzeiten", "Buchungsseite (eigenständiges HTML) mit freien Zeiten", "Veröffentlicht nichts. Buchungen, Kalenderabgleich, Bestätigung und Testserver nur im Studio."), // T-0820c
        P("STUDIO-DISKCLEAN-01", "Speicher aufräumen", "System & Sicherheit", "Speicher, DiskMap, FileBrowser.Trash, BizPdf", "Prüfliste: darf das weg?", "Pfade (mit Semikolon getrennt)", "Prüfliste (CSV) mit erlaubt oder gesperrt und Grund", "Nur geprüft. Belegung, Duplikate und das Verschieben in den Papierkorb nur im Studio nach Plan, Vorschau und Ja; System- und Programmordner bleiben gesperrt."), // T-0821a
        P("STUDIO-AUTOSTART-01", "Autostart aufräumen", "System & Sicherheit", "Autostart, SystemScan, Authenticode, StartupApproved (HKCU)", "Autostart-Eintrag einschätzen", "Befehl, Ort, Name", "Einschätzung (Text) mit Datei, Startort und Windows-Weg", "Ändert nichts. Ausschalten nur im Studio für eigene Run- und Startordner-Einträge mit Sicherung; HKLM, Aufgaben und Dienste nur lesen."), // T-0821a
        P("STUDIO-EVENTLOG-01", "Systemprotokolle", "System & Sicherheit", "Ereignisse, EventLogReader, EVTX/CSV-Import", "Ereignis in Alltagswörtern", "Quelle, ID, Ebene", "Erklärung (Text) nach festen Regeln", "Nur lesen. Protokolle durchsuchen, gruppieren und als CSV oder EVTX sichern nur im Studio; Trendo löscht keine Protokolle."), // T-0821a
        P("STUDIO-BLUETOOTH-01", "Bluetooth", "System & Sicherheit", "BluetoothStudio, WinRT über Windows PowerShell (Windows.Devices.Enumeration), W7/BluetoothLink (Handy)", "Fehlersuche-Anleitung für ein Gerät", "Gerät, optional Problem", "Fehlersuche (MD) mit Schritten wie im Studio", "Geräte lesen, Koppeln und Entkoppeln nur im Studio nach Vorschau und Ja; Bluetooth ein- und ausschalten nur in Windows."), // T-0821b
        P("STUDIO-PRINTSCAN-01", "Drucker & Scanner", "System & Sicherheit", "DruckScan, CIM Win32_Printer/Win32_PrintJob, WIA, DocScan", "Druckerhilfe nach Problem", "Problem, optional Drucker", "Druckerhilfe (MD) mit Ursache aus fester Liste und Schritten", "Drucker lesen, Standard, Testseite, Abbrechen und Scannen nur im Studio nach Vorschau und Ja; die Druckwarteschlange neu starten braucht Verwalterrechte."), // T-0821b
        P("STUDIO-REMOTE-01", "Fernzugriff", "System & Sicherheit", "Fernzugriff, mstsc, OpenSSH-Client (Windows)", "Remotedesktop-Datei (.rdp)", "Host, optional Benutzer, Port, Name", "Verbindungsdatei (.rdp) ohne Passwort", "Verbinden nur im Studio nach Vorschau und Ja; Remotedesktop einschalten, Portfreigabe und Firewall macht Trendo nie."), // T-0821b
        P("STUDIO-FILESYNC-01", "Dateien synchronisieren", "System & Sicherheit", "Abgleich, DateiFilter, AbgleichStand, IPapierkorb", "Abgleich-Profil anlegen", "Name, Art, Ausschlussmuster", "Abgleich-Profil (JSON) zum Einlesen im Studio", "Gleicht nichts ab. Ordner wählen, Vergleich, Plan und Ja nur im Studio (Erwachsenen-Profil)."), // T-0821c
        P("STUDIO-BACKUP-01", "Sicherung & Wiederherstellen", "System & Sicherheit", "Sicherung, Tresor (AES-256-GCM), Leser, Aussortieren", "Aufbewahrung durchrechnen", "Rhythmus, letzte Stände, je Tag, je Monat", "Stände nach einem Jahr (Markdown)", "Sichert nichts. Sichern, Prüfen, Zurückspielen und Aufräumen nur im Studio (Erwachsenen-Profil)."), // T-0821c
        P("STUDIO-SMARTHOME-01", "Heimautomation", "Technik & Fachgebiete", "Heimautomation, HeimProbelauf, HeimYaml, HeimNetz (Home Assistant REST, MQTT)", "Ablauf für Home Assistant", "Zeit, Kennung, Aktion", "Ablauf (YAML), ausgeschaltet", "Geräte lesen und schalten nur im Studio durch die Person, Schalten nach Vorschau und Ja."), // T-0823a
        P("STUDIO-HEATING-01", "Heizung & Energie", "Technik & Fachgebiete", "Heizung, HzTabellen, BizPdf", "Heizlast eines Raums überschlagen", "Fläche, Außentemperatur, optional Außenwand, Fenster, Baujahr", "Heizlast (MD) mit Rechenweg und Quellen", "Überschlag, ersetzt keine Heizlastberechnung nach Norm durch den Fachbetrieb."), // T-0823a
        P("STUDIO-NETPLAN-01", "Netzwerk planen", "Technik & Fachgebiete", "Netzplan, IpNetz, TimelineKit, BizPdf", "Netz in Teilnetze zerlegen", "Netz, Präfix", "Teilnetze (CSV)", "Reine Planung, kein Netzscan und kein Zugriff auf Geräte."), // T-0823a
        P("STUDIO-MCU-01", "Mikrocontroller", "Technik & Fachgebiete", "Mcu, McuBoards, McuGeheim, arduino-cli (getrennt)", "Pinplan anlegen", "Board, Bauteile", "Pinplan (CSV)", "Lädt nichts auf ein Board. Übersetzen, Hochladen und Monitor nur im Studio durch die Person."), // T-0823b
        P("STUDIO-WOODWORK-01", "Werkstatt & Holzbau", "Technik & Fachgebiete", "Holz, Saege, Verbinden", "Stückliste für ein Möbel", "Art, Breite, Höhe, Tiefe", "Stückliste (CSV)", "Keine Statik und keine Preise. Zuschnittplan, Bohrmaße, PDF und DXF im Studio."), // T-0823b
        P("STUDIO-GARDEN-01", "Garten planen", "Technik & Fachgebiete", "Garten, GartenKatalog (USDA HGB 202), Ics, BizPdf", "Pflanzen für ein Beet berechnen", "Pflanze, Breite, Länge", "Anzahl mit Abständen und Quelle (Markdown)", "Nur die Rechnung für ein Beet. Plan, Fruchtfolge, Aufgaben und Mengen im Studio; Richtwerte, die Samentüte geht vor."), // T-0823c
        P("STUDIO-RENOVATE-01", "Renovieren & Material", "Technik & Fachgebiete", "Renovieren, FloorPlan, BizPdf", "Wandfarbe für einen Raum berechnen", "Länge, Breite, Höhe", "Bedarf mit Rechenweg und ganzen Eimern (Markdown)", "Überschlag ohne Öffnungen. Tapete, Fliesen, Boden, Kosten und Ablauf im Studio; es wird nichts bestellt, Preise trägt die Person ein."), // T-0823c
        P("STUDIO-PIXELGAME-01", "Pixel-Spiele", "3D & Spiele", "PixelSpiel, PixelLauf, PixelExport", "Fertiges Pixel-Spiel aus einer Vorlage", "Vorlage, Titel", "Spiel (HTML)", "Veröffentlicht nichts. Zeichnen, Karten, Regeln, Godot-Projekt und Bilderbogen im Studio."), // T-0824a
        P("STUDIO-MODS-01", "Mods für eigene Spiele", "3D & Spiele", "ModWerk, ModPaket, ModBau", "Pixel-Spiel aus einer Vorlage mit eingebautem Mod", "Vorlage, Leben oder Tempo", "Spiel mit Mod (HTML)", "Lädt nichts hoch, nur eigene Spiele. Pakete, Vergleich, Ladereihenfolge und Testspiel im Studio."), // T-0824a
        P("STUDIO-MATERIAL-01", "Materialien & Texturen", "3D & Spiele", "MaterialKern, MaterialRechner, MaterialFoto, MaterialAusgabe", "Materialkarten erzeugen", "Art, optional Farbe, Kachel", "PBR-Karten (ZIP)", "Rechnet Karten mit 1024 px. Foto, größere Karten und Blender-Bild im Studio."), // T-0824b
        P("STUDIO-CHARACTER-01", "Figuren & Animation", "3D & Spiele", "FigurPlan, FigurDatei, Skelett, Bewegungen, Bvh", "Figur mit Bewegung erzeugen", "Art, optional Wert", "GLB", "Beispielfigur mit einer Bewegung. Eigene Figuren, Haltungen und Abläufe im Studio."), // T-0824b
        P("STUDIO-ARCHTOUR-01", "Architektur-Rundgang", "3D & Spiele", "Rundgang, RgHaus, RundgangAusgabe, Sonnenstand", "Rundgang für den Browser erzeugen", "Haus, optional Uhr", "HTML", "Beispielwohnung oder Beispielhaus ohne Möbel. Eigener Grundriss, Kamerafahrt, Bild und Video im Studio."), // T-0824b
        P("STUDIO-GAMEAUDIO-01", "Spiel-Sound & Musik", "3D & Spiele", "SpielKlang, KlangErzeuger, KlangMotor, SpielklangPaket", "Länge einer Musikschleife berechnen", "Tempo, Takte", "Sekunden und Samples mit Rechenweg (Markdown)", "Nur die Rechnung. Klänge, Ereignisse, Musik nach Spiellage, Mischpult und Export im Studio; die Skripte für Godot und Unreal sind in keiner Engine ausgeführt."), // T-0824c
        P("STUDIO-BOARDGAME-01", "Brettspiele entwerfen", "3D & Spiele", "Brettspiel, Wuerfel, BrettPartie, BrettZeichnen, BrettDruck", "Würfelchance berechnen", "Würfel, Mindestzahl", "Chance mit Zählung aller Würfe (Markdown)", "Nur die Rechnung. Plan, Karten, Regelheft, Testpartie, Simulation, Druckbogen, Schachtel und 3D-Teile im Studio; ein echter Ausdruck ist nicht nachgemessen."), // T-0824c
    ];

    private static StudioProfile P(string id, string title, string area, string existing, string action, string inputs, string outputs, string blocker) =>
        new(id, title, area, existing, action, inputs, outputs, blocker);

    public static IReadOnlyList<StudioProfile> Profiles => All;
    public static IReadOnlyList<string> Ids => All.Select(p => p.Id).ToList();
    public static StudioProfile? Find(string? id) => All.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));
    public static string Title(string id) => Find(id)?.Title ?? id;
    public static string Area(string id) => Find(id)?.Area ?? "";

    public static CapabilityLevel Level(string id, IReadOnlyList<IStudioActionAdapter> adapters)
    {
        var mine = adapters.Where(a => string.Equals(a.StudioId, id, StringComparison.OrdinalIgnoreCase)).ToList();
        if (mine.Count == 0) return CapabilityLevel.NotImplemented;
        if (mine.All(a => a.DeclaredLevel == CapabilityLevel.Blocked)) return CapabilityLevel.Blocked;
        if (mine.All(a => a.DeclaredLevel == CapabilityLevel.Ready)) return CapabilityLevel.Ready;
        if (mine.Any(a => a.DeclaredLevel is CapabilityLevel.Ready or CapabilityLevel.Partial)) return CapabilityLevel.Partial;
        return mine[0].DeclaredLevel;
    }

    public static string UiLine(string id, IReadOnlyList<IStudioActionAdapter> adapters)
    {
        var profile = Find(id);
        var title = profile?.Title ?? id;
        var mine = adapters.Where(a => string.Equals(a.StudioId, id, StringComparison.OrdinalIgnoreCase)).ToList();
        if (mine.Count == 0) return title + ": " + StatusText.German(CapabilityLevel.NotImplemented) + ". " + (profile?.Blocker ?? "Kein Fachadapter registriert.");
        return title + ": " + StatusText.German(Level(id, adapters)) + ". " + string.Join(", ", mine.Select(a => a.Label));
    }

    public static string Markdown(IReadOnlyList<IStudioActionAdapter> adapters)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Studio-Abdeckung – Verbesserung 42");
        sb.AppendLine();
        sb.AppendLine("Erzeugt aus `CapabilityCatalog` und den wirklich registrierten Adaptern. `ready` steht nur an einem Adapter, dessen Beleg ein vorhandener Test ist. Einträge ohne Adapter sind `not_implemented`.");
        sb.AppendLine();
        sb.AppendLine("| Studio-ID | Titel | Bereich | Vorhandene Bausteine | Vorgesehene Aktion | Eingaben | Adapter | Ausgabe | Reife | Beleg | Blocker |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var p in All)
        {
            var mine = adapters.Where(a => string.Equals(a.StudioId, p.Id, StringComparison.OrdinalIgnoreCase)).ToList();
            var adapter = mine.Count == 0 ? "keiner" : string.Join(", ", mine.Select(a => a.ActionId));
            var evidence = mine.Count == 0 ? "—" : string.Join(", ", mine.Select(a => string.IsNullOrWhiteSpace(a.Evidence) ? "—" : a.Evidence));
            var blocker = mine.Count == 0 ? p.Blocker : mine.Any(a => a.DeclaredLevel != CapabilityLevel.Ready) ? p.Blocker : "—";
            sb.Append("| ").Append(p.Id).Append(" | ").Append(p.Title).Append(" | ").Append(p.Area).Append(" | ")
                .Append(p.Existing).Append(" | ").Append(p.PlannedAction).Append(" | ").Append(p.Inputs).Append(" | ")
                .Append(adapter).Append(" | ").Append(p.Outputs).Append(" | ").Append(LevelName(Level(p.Id, adapters))).Append(" | ")
                .Append(evidence).Append(" | ").Append(blocker).AppendLine(" |");
        }
        sb.AppendLine();
        sb.AppendLine($"Anzahl: {All.Length} Katalogeinträge, {adapters.Count} registrierte Aktionen.");
        return sb.ToString();
    }

    public static string LevelName(CapabilityLevel level) => level switch
    {
        CapabilityLevel.Ready => "ready",
        CapabilityLevel.Partial => "partial",
        CapabilityLevel.Blocked => "blocked",
        _ => "not_implemented"
    };
}
