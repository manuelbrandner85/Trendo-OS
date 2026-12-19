using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.LogicalTree;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>Masterprompt 131 / 19: zentraler Programmkatalog. Die Programme kommen aus den angemeldeten Seiten (ein Programm je Fenster,
/// Reiter desselben Fensters gehören dazu); Fachangaben (Engine, Formate, Tests, Vorbild) aus dem mitgelieferten, aus dem Repository erzeugten Katalog.
/// „Öffnen“ startet das echte Programm.</summary>
public partial class MainWindow
{
    private string _catQuery = "", _catArea = "";

    private void InitProgramCatalog()
    {
        _showMap["programmkatalog"] = ProgramCatalogView; SysTabs.Add(("programmkatalog", "Programmkatalog"));
        PageModules["programmkatalog"] = "SYS-13";
        if (!ExtraPages.Any(p => p.Key == "programmkatalog")) ExtraPages.Add(("Programmkatalog", "programmkatalog", ["programme", "katalog", "alle programme", "übersicht", "funktionen", "dateiformate", "tests"]));
        _showMap["qualitaet"] = QualityView; SysTabs.Add(("qualitaet", "Qualitäts-Ampel")); PageModules["qualitaet"] = "SYS-13"; // A1
        if (!ExtraPages.Any(p => p.Key == "qualitaet")) ExtraPages.Add(("Qualitäts-Ampel", "qualitaet", ["ampel", "qualität", "schwächste programme", "umbau", "linux", "trendo os"]));
    }

    /// <summary>Programme laut Laufzeit: Seite, Name, Studio, Bereich, Reiter, Werkzeuge und Exportformate der Programm-Hülle.</summary>
    public List<ProgramEntry> ProgramCatalogRuntime()
    {
        string? Listed(string key) => Pages.Concat(ExtraPages).FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase)).Title;
        string Label(string key) => Programs.TryGetValue(key, out var s) ? s.Title : Listed(key) ?? PageTitle(key);
        // nur Seiten, die man öffnen kann: im Startmenü/in der Suche, Studio-Hauptseite oder Reiter eines Studios (keine Einrichtungsschritte)
        var keys = _showMap.Keys.Where(k => ModuleOf(k) is { } m && StudioCatalog.For(m) is not null && k is not "programmkatalog" and not "qualitaet"
            && (Listed(k) is not null || StudioPages.Values.Contains(k, StringComparer.OrdinalIgnoreCase) || TabbedPages.Contains(k))).ToList();
        var groups = keys.GroupBy(k => Programs.ContainsKey(k) ? "prog:" + k : WindowGroupOf(k), StringComparer.OrdinalIgnoreCase); // Programme der Programm-Hülle sind eigene Einträge, auch als Reiter eines Studios
        var list = new List<ProgramEntry>();
        foreach (var g in groups)
        {
            var module = ModuleOf(g.First())!; var info = StudioCatalog.For(module)!;
            var main = g.FirstOrDefault(k => string.Equals(StudioPages.GetValueOrDefault(module), k, StringComparison.OrdinalIgnoreCase)) ?? g.First();
            var spec = Programs.GetValueOrDefault(main);
            list.Add(new ProgramEntry
            {
                Id = main, Name = Label(main), Studio = module, StudioName = info.Name, Area = info.Area, Shell = spec is not null,
                Tabs = g.Select(Label).Distinct().ToList(),
                Tools = spec is null ? [] : spec.Ribbon.SelectMany(r => r.Cmds.Select(c => $"{c.Label} ({r.Group})")).Concat(spec.Exports.Select(x => $"{x.Label} (Exportieren)")).ToList(),
                Formats = spec is null ? [] : spec.Exports.Select(x => x.Extension).Append(Trendo.Core.Programs.ProgramDocument.Extension).Distinct().ToList(),
                Version = Trendo.Core.CrashLog.AppVersion(typeof(MainWindow).Assembly),
            });
        }
        return list.OrderBy(e => Array.IndexOf(StudioCatalog.Areas, e.Area)).ThenBy(e => e.StudioName, StringComparer.CurrentCulture).ThenBy(e => e.Name, StringComparer.CurrentCulture).ToList();
    }

    /// <summary>T-0828a: Arten der Arbeitsflächen, die sich bei der letzten <see cref="ProgramCatalogInspect"/> selbst gemeldet haben
    /// (<see cref="IWorkSurface"/> oder <see cref="WorkSurface.KindProperty"/>) – der Rest kam aus der alten Liste.</summary>
    public IReadOnlyList<string> ProgramCatalogSelfReported { get; private set; } = [];

    /// <summary>Arbeitsfläche und Werkzeuge einer geöffneten Seite aus den tatsächlich angezeigten Bedienelementen (für den Katalog-Generator).
    /// T-0828a: geprüft wird in der Stufe „Professionell“ (sonst fehlen Flächen, die „Einfach“ ausblendet); zuerst zählt die Selbstmeldung der Fläche,
    /// die alte Liste (<see cref="ProgramCatalogLegacyKind"/>) bleibt als Rückfall.</summary>
    public (List<string> Ui, List<string> Tools) ProgramCatalogInspect(string key)
    {
        var level = ProgramLevel;
        if (level != Trendo.Core.Programs.UserLevel.Profi) ProgramSetLevel(Trendo.Core.Programs.UserLevel.Profi);
        try { return ProgramCatalogInspectCore(key); }
        finally { if (level != Trendo.Core.Programs.UserLevel.Profi) ProgramSetLevel(level); }
    }

    (List<string> Ui, List<string> Tools) ProgramCatalogInspectCore(string key)
    {
        var spec = Programs.GetValueOrDefault(key); var made = false;
        if (spec is not null && ProgramActive(key) is null) { ProgramNew(key, (spec.Templates.FirstOrDefault(t => t.Id.Contains("beispiel")) ?? spec.Templates.FirstOrDefault(t => t.Id != "leer"))?.Id); made = true; } // Arbeitsfläche mit Inhalt zeigen
        switch (key) { case "text": TextNew(); break; case "tabelle": SheetNew(); break; case "praesentation": DeckNew(); break; } // Office: mit leerem Dokument statt Startseite
        var cleanup = ProgramCatalogSample(key); // T-0828a: Flächen, die nur mangels Daten fehlen, mit Beispieldaten im eigenen Datenordner zeigen
        try
        {
            Show(key);
            // Seiten mit „Beispiel laden“: einmal laden, damit die Arbeitsfläche mit Inhalt erscheint (nur im Katalog-Generator, eigener Datenordner)
            if ((ActivePageRoot ?? this).GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.IsVisible && b.Name is { } n && (n.EndsWith("-demo") || n.EndsWith("-sample"))) is { } demo)
            { demo.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Show(key); }
            // Seiten, die im Hintergrund laden (z. B. Fotos): kurz warten, bis „… wird geladen“ verschwunden ist
            for (var w = 0; w < 30 && (ActivePageRoot ?? this).GetLogicalDescendants().OfType<Control>().Any(c => c.IsVisible && c.Name is { } n && n.EndsWith("-loading")); w++)
            { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(50); Show(key); }
            UpdateLayout(); Avalonia.Threading.Dispatcher.UIThread.RunJobs(); // T-0828a: Texteditor-Regel misst die tatsächliche Höhe nach dem Anordnen
            var page = ActivePageRoot ?? this;
            var all = page.GetLogicalDescendants().OfType<Control>().Where(c => c.IsVisible).ToList();
            var kinds = new SortedSet<string>(StringComparer.Ordinal); var self = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var c in all)
                if (WorkSurface.KindOf(c) is { } sk) { kinds.Add(sk); self.Add(sk); }
                else if (ProgramCatalogLegacyKind(c) is { } k) kinds.Add(k);
            ProgramCatalogSelfReported = [.. self];
            var tools = all.OfType<Button>().Where(b => b.Name is { Length: > 0 } n && !n.StartsWith("prog-tab") && !n.StartsWith("dock") && !n.StartsWith("win-") && !n.StartsWith("toast"))
                .Select(LabelOf).Where(l => l is { Length: > 1 } && l.Any(char.IsLetter)).Select(l => l!.Trim()).Distinct().Take(60).ToList();
            if (made) ProgramClose(key, _progActive.GetValueOrDefault(key));
            return (kinds.ToList(), tools);
        }
        finally { cleanup?.Invoke(); }
    }

    /// <summary>Alte Erkennung (Rückfall, T-0828a): feste Liste von Klassen und Namen. Neue Flächen melden sich selbst über <see cref="IWorkSurface"/>
    /// oder <see cref="WorkSurface.KindProperty"/>; die Einträge hier bleiben, damit nichts verloren geht, das noch nicht umgestellt ist.</summary>
    public static string? ProgramCatalogLegacyKind(Control c) => c switch
            {
                CadView => "CAD-/3D-Zeichenfläche", MeshView => "3D-Ansicht", FloorPlanView => "Grundriss-Zeichenfläche", CircuitCanvas => "Schaltplan-Zeichenfläche", PcbCanvas => "Platinen-Zeichenfläche",
                FrameCanvas => "Tragwerks-Zeichenfläche", MapCanvas => "Karte", PointCloudView => "Punktwolken-Ansicht", CncPathView => "Werkzeugbahn-Ansicht",
                SheetGridView or MeasureGrid => "Tabellenraster", CalTimeGrid => "Kalender-Zeitachse", EditTimeline => "Video-Zeitleiste", ShapeView => "Diagramm/Zeichnung", Border { Name: "learn-card" } => "Lernkarte", StackPanel { Name: "wf-flow" } => "Ablaufplan", LevelCanvas => "Level-Editor", ImageCanvas => "Bild-Arbeitsfläche (Ebenen)", Control { Name: "print-3d" } => "Druckplatte (3D) mit Schichten", Control { Name: "text-paper" } => "Dokumentseite (Textverarbeitung)", Control { Name: "pdf-page" } => "PDF-Seite", Grid { Name: "cal-month" } => "Monatskalender", Grid { Name: "todo-board" } => "Aufgabentafel", SlideView => "Folienansicht", GraphView or BarChart => "Diagramm", Avalonia.Controls.Image => "Bildansicht",
                TextBox { AcceptsReturn: true } t when t.Bounds.Height >= 100 => "Texteditor", // T-0828a: tatsächliche Höhe nach dem Anordnen statt MinHeight/Height
                // Arbeitsflächen der Umbau-Runden 3–6 (Masterprompt 131) – vorher als „keine Arbeitsfläche“ gemeldet
                GanttCanvas => "Zeitplan (Gantt)", DonutChart => "Diagramm", Control { Name: "tv-guide" } => "Programmraster (TV-Zeitschiene)", Control { Name: "photo-album" } => "Fotogalerie mit Betrachter",
                Control { Name: "pdf-thumbs" } => "Seiten-Miniaturen (Ordnen)", Control { Name: "kasse-cart" } => "Kasse mit Warenkorb", Control { Name: "rs-markbar" } => "Lesemodus mit Markierungen",
                Control { Name: "letter-pages" } => "Briefseite nach DIN 5008", Control { Name: "backup-timeline" } => "Sicherungs-Zeitleiste", Control { Name: "music-player" } => "Musikspieler",
                Button { Name: "game-sec-level" } => "Spiel-Editor (Bereiche, Level, Figuren, Test)", Control { Name: "ab-card" } => "Kontaktkarte", Grid { Name: "ab-book" } => "Adressbuch (Gruppen, Liste, Kontaktkarte)", Grid { Name: "inbox-columns" } => "Posteingang (Ordner, Liste, Lesebereich)", Grid { Name: "mb-window" } => "Medien-Browser (Themen/Raster, Vorschau mit Lizenz)", Grid { Name: "clean-workspace" } => "Nachbau-Projekt (Projekte, drei Schritte, Tagebuch)", Grid { Name: "ext-manager" } => "Erweiterungen (Liste, Detailseite – wie VS Code)", Grid { Name: "rs-browser" } => "Lese-Browser (Quellen, Lesebereich, Zitate)", Grid { Name: "pdf-start" } => "PDF-Startseite (Zuletzt geöffnet, Öffnen, Werkzeuge)", Grid { Name: "tools-desk" } => "Helfer-Arbeitsfläche (Haftnotizen, Rechner mit Tastenfeld, Wecker)", Grid { Name: "builder-designer" } => "App-Designer (Bausteine, Vorschau, Eigenschaften)", Grid { Name: "settings-shell" } => "Einstellungen-App (Bereiche, Suche, Seite – wie Windows 11)", Grid { Name: "ki-shell" } => "KI-Zentrale (Bereiche, Suche, Seite – wie LM Studio)",
                Border { Name: "ms-library" } => "Liederliste mit Player und Lied-Ansicht (wie Suno)", Grid { Name: "tv-live" } => "Sender-Liste mit Live-Bild", Control { Name: "tv-hero" } => "Streaming-Startseite", Control { Name: "car-trip-table" } => "Fahrtenbuch-Tabelle",
                Avalonia.Controls.Primitives.UniformGrid { Name: "doku-apps" } => "Office-Startseite (Programme, Vorlagen, Zuletzt benutzt – wie Microsoft 365)", Avalonia.Controls.Primitives.UniformGrid { Name: "alltag-apps" } => "Programm-Startseite (Kacheln der kleinen Helfer)",
                Button { Name: { } dn } when dn.StartsWith("desk-pin-", StringComparison.Ordinal) => "Desktop (Symbole, Widgets, Dock)", Button { Name: "btn-all-projects" } => "Desktop (Symbole, Widgets, Dock)",
                Control { Name: { } wn } when wn.StartsWith("wiz-", StringComparison.Ordinal) => "Einrichtungs-Assistent (Schritt für Schritt)",
                Border { Name: "fb-sidebar" } => "Dateimanager (Seitenleiste, Ordner, Laufwerke, Registerkarten – wie Explorer, Finder, Dateien)",
                Grid { Name: "proj-workspace" } => "Projektmappe (Projekte, Dateien, Details – wie ein Datei-Explorer)",
                Grid { Name: "oss-store" } => "Programm-Store (Kategorien, Treffer, Eingerichtetes – wie Flathub)",
                WrapPanel { Name: "suite-modes" } => "Projektplaner (Übersicht, Liste, Tafel, Zeitplan, Dateien – wie Asana)",
                MarkerCanvas => "Schnittlage (Teile auf der Stoffbahn)", Canvas { Name: "mode-figure" } => "Figur mit Maßen",
                WrapPanel { Name: "game-sections" } => "Spieleprojekt (Übersicht, Spielbibel, Figuren, Welt, Missionen, Level, Bauen)",
                Grid { Name: "game-shelf" } => "Spielesammlung (Bibliothek, gewähltes Spiel mit Einstellungen, Neu und Unreal)",
                Grid { Name: "media-workbench" } => "Medien-Werkbank (Dateien, Werkzeuge, Ergebnis)",
                Grid { Name: "scan-workbench" } => "Fotoscan (Fotos, Rechnung, 3D-Ergebnis – wie Meshroom)",
                WaveView => "Wellenform-Editor (Auswahl, Schnitt, Effekte – wie Audacity)", AvaloniaEdit.TextEditor => "Code-Editor (Dateibaum, Reiter, Farben je Sprache – wie VS Code)",
                VectorEditor => "Vektor-Zeichenfläche (Formen, Raster, Hilfslinien)", // T-0820b: auch Logos & Marken, Animationen, Flyer & Visitenkarten
                Grid { Name: "vs-work" } => "Abschnitts-Baukasten mit Vorschau Desktop und Handy (wie Webflow)", Grid { Name: "nl-work" } => "Block-Editor für E-Mails mit Vorschau hell, dunkel und Handy (wie Beefree)", // T-0820b
                // T-0820k (W7): Arbeitsflächen der Business-Etappe T-0820i
                Grid { Name: "mn-work" } => "Mahnliste mit Mahnstufen und Brief-Vorschau (wie lexoffice)", Grid { Name: "sp-work" } => "Belege und Reisen mit Beleg-Vorschau und Abrechnung (wie Candis)",
                StackPanel { Name: "pr-work" } => "Preis-Rechner mit Varianten und Aufschlüsselung", StackPanel { Name: "soc-work" } => "Redaktionsplan (Woche/Monat, Beiträge, Ideen – wie Buffer)",
                Grid { Name: "pf-work" } => "Foto-Stapel mit Vorher-Nachher-Vergleich", StackPanel { Name: "bk-work" } => "Wochenkalender mit freien Zeiten und Buchungsseite (wie Calendly)",
                // T-0821a: Arbeitsflächen der System-Etappe (Aufräumen)
                StackPanel { Name: "dc-work" } => "Belegung als Kacheln mit Listen und Aufräum-Plan (wie WinDirStat)", Grid { Name: "as-work" } => "Autostart-Liste mit Bewertung, Plan und Sicherungen (wie Autoruns)",
                Grid { Name: "ev-work" } => "Ereignisse nach Art gruppiert mit Filter und Detail (wie die Ereignisanzeige)",
                // T-0821b: Geräte & Verbindung
                Grid { Name: "bt-work" } => "Geräteliste mit Details, Plan-Vorschau und Fehlersuche (wie Bluetooth & Geräte in Windows)",
                Grid { Name: "ds-work" } => "Drucker mit Warteschlange, Scannen zu PDF und Fehlersuche (wie Drucker & Scanner)",
                Grid { Name: "fz-work" } => "Verbindungsliste mit Gruppen und Details (wie Remote Desktop Manager)",
                StackPanel { Name: "fs-work" } => "Ordnerpaar mit Vergleichsliste links – Aktion – rechts (wie FreeFileSync)", StackPanel { Name: "sb-work" } => "Sicherungsaufträge mit Ständen, Prüfen und Zurückspielen (wie Duplicati)", // T-0821c
                // T-0823a: Haus & Netz
                Grid { Name: "hs-work" } => "Räume als Kacheln, Abläufe aus Wenn, Und, Dann und Probetag auf der Zeitachse (wie Home Assistant)",
                Grid { Name: "hz-work" } => "Raumliste mit Bauteilen und Heizlast, Verbrauch im Jahresverlauf und Vergleich (wie Heizlast-Rechner und Energiekonten)",
                Grid { Name: "np-work" } => "Zeichenfläche mit Geräten, Ports und Kabeln, Adressplan und Prüfung (wie draw.io und NetBox)",
                Grid { Name: "mc-work" } => "Board-Zeichnung mit Pinplan, Sketch-Editor und Monitor (wie Arduino IDE)", Grid { Name: "hb-work" } => "3D-Möbel mit Stückliste, Zuschnittplan und Bohrmaßen (wie CutList Optimizer)", // T-0823b
                Grid { Name: "ga-work" } => "Maßstäblicher Gartenplan zum Ziehen mit Pflanzenliste, Fruchtfolge und Aufgaben (wie GrowVeg)", StackPanel { Name: "re-work" } => "Raumblatt mit Rechenweg, Verlegeplan, Einkaufsliste und Ablauf (wie ein Handwerker-Aufmaß)", // T-0823c
                Grid { Name: "pg-work" } => "Sprite-Zeichner mit Ebenen, Kachelkarte, Wenn-Dann-Regeln und Spielfläche (wie GB Studio und Aseprite)", // T-0824a
                Grid { Name: "mo-work" } => "Mod-Liste mit Ladereihenfolge, Vergleich mit dem Original und Testspiel (wie Mod Organizer und Vortex)", // T-0824a
                Grid { Name: "mt-work" } => "Schichten mit Kugelvorschau, Foto mit vier Ecken, Kartenübersicht mit Prüfung und Blender-Bild (wie Substance Designer)", // T-0824b
                Grid { Name: "fg-work" } => "Drehbare Figur mit Griffen, Zeitleiste mit Winkelkurven, Bewegungsliste mit Messung und Blender-Bild (wie Cascadeur)", // T-0824b
                Grid { Name: "rg-work" } => "Ich-Ansicht mit Kollision und Türen, Grundrisskarte mit Kamerapunkten, Sonnenstand nach Ort und Zeit, Bild und Video aus Blender (wie Twinmotion und Enscape)", // T-0824b
                StackPanel { Name: "sk-work" } => "Klang-Erzeuger, Ereignisse, Musikraster nach Spiellage und Mischpult (wie FMOD Studio)", // T-0824c
                StackPanel { Name: "bg-work" } => "Spielplan in Millimetern, Kartenvorlage mit Tabelle, Testpartie, Simulation und Druckbogen (wie nanDECK)", // T-0824c
                StackPanel { Name: "kb-work" } => "Befehlsbaum, Angaben, Bausteine, Probelauf mit Exitcode, Testfälle und Code in drei Sprachen (wie Click, Typer, clap)", // T-0825a
                StackPanel { Name: "ib-work" } => "Programmordner, Dateien, Installation, Prüfung und Setup in fünf Schritten (wie Inno Setup, Advanced Installer, Velopack)", // T-0825a
                StackPanel { Name: "ad-work" } => "Programm und Angaben, Befehle aus Bausteinen, Einstellungen, Code und echte Probe (wie Yeoman, Blender Extensions)", // T-0825a
                StackPanel { Name: "pa-work" } => "Fenster-Designer mit Elementen, Eigenschaften und Hilfslinien, Verhalten als Wenn und Dann, Vorschau, Code und Prüfung (wie Visual Studio, Qt Designer, Lazarus)", // T-0825a
                Grid { Name: "an-work" } => "Bildschirme in echten Gerätegrößen, Wenn-Dann-Regeln, Daten und bedienbare App (wie Android Studio und Kodular)", // T-0825b
                Grid { Name: "tu-work" } => "Fernseher mit Steuerkreuz und Fokusweg, runde und eckige Uhr mit Krone, Wenn-Dann-Regeln (wie Compose for TV und Wear OS)", // T-0825b
                Grid { Name: "ew-work" } => "Bausteine für Webseiten, Rechte-Ampel, Testseite mit Vorher und Nachher und erzeugter Code (wie WXT und Extensionizr)", // T-0825b
                StackPanel { Name: "sv-work" } => "Plan der Dienste mit Verbindungen, Prüfung, Compose-Datei und Betrieb (wie Portainer und Dockge)", // T-0825c
                StackPanel { Name: "gs-work" } => "Bestenlisten mit Grenzwerten, Schutz, laufender Server mit Spielern, Lasttest und Anbindung (wie Nakama und LootLocker)", // T-0825c
                StackPanel { Name: "cb-work" } => "Gesprächsplan mit Verbindungen, Wissenstexte, Testgespräch, Testfälle und offene Fragen (wie Voiceflow und Typebot)", // T-0825c
                StackPanel { Name: "dk-work" } => "Seitenbaum, Markdown-Editor und Vorschau nebeneinander, dazu Prüfung, Versionen und Bilder (wie MkDocs Material und GitBook)", // T-0825c
                StackPanel { Name: "wc-flaeche" } => "Reihe planen, Wondercraft-Seite im eingebauten Browser (die Person bedient sie selbst), Einfügetext und Checkliste je Folge, Übernahme der MP3 aus dem Download-Ordner nach Zustimmung", // T-0834
                _ => null,
            };

    /// <summary>T-0828a: Beispieldaten für Flächen, die ohne Daten bewusst ausgeblendet sind (Aufgabentafel, Posteingang ohne Konto, Seitenübersicht der
    /// PDF-Werkstatt ohne Datei). Nur in einem eigenen Datenordner (Katalog-Lauf, Tests) – nie in den echten Daten einer Person. Gibt das Aufräumen zurück.</summary>
    Action? ProgramCatalogSample(string key)
    {
        if (!_opt.Isolated) return null;
        switch (key)
        {
            case "aufgaben" when Cal.Todos().Count == 0:
            {
                string[] ids = ["katalog-beispiel-1", "katalog-beispiel-2", "katalog-beispiel-3"];
                Cal.AddTodo(new Trendo.Core.Sys.TodoItem(ids[0], "Angebot für den Gartenverein schreiben", DateTime.Today.AddDays(2), Priority: 1));
                Cal.AddTodo(new Trendo.Core.Sys.TodoItem(ids[1], "Rechnung an Erika Muster prüfen", Working: true));
                Cal.AddTodo(new Trendo.Core.Sys.TodoItem(ids[2], "Fotos vom Sommerfest sichern", Done: true));
                return () => { foreach (var id in ids) Cal.DeleteTodo(id); };
            }
            case "posteingang" when MailAccountCfg is null && Inbox.Count == 0:
                Inbox = [new Trendo.Core.MailHeader(2, "Erika Muster <erika@example.org>", "Chorprobe am Donnerstag", DateTimeOffset.Now.AddHours(-2), false),
                         new Trendo.Core.MailHeader(1, "Gartenverein <info@example.org>", "Einladung zum Sommerfest", DateTimeOffset.Now.AddDays(-1), true)];
                return () => Inbox = [];
            case PwKey when ProgramActive(PwKey) is { } d && PwFiles(d).Count == 0:
            {
                var dir = Path.Combine(_core.DataRoot, "katalog-beispiel"); Directory.CreateDirectory(dir);
                var file = Path.Combine(dir, "Beispiel mit drei Seiten.pdf");
                using (var pdf = new PdfSharp.Pdf.PdfDocument()) { pdf.AddPage(); pdf.AddPage(); pdf.AddPage(); pdf.Save(file); }
                PwAddFiles(d, [file]);
                return () => { try { File.Delete(file); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } };
            }
        }
        return null;
    }

    const int CatPage = 24;
    int _catShow = CatPage;

    private Control ProgramCatalogView()
    {
        var facts = ProgramCatalog.Load().ToDictionary(e => e.Id, StringComparer.OrdinalIgnoreCase);
        var all = ProgramCatalogRuntime().Select(e => facts.TryGetValue(e.Id, out var f) ? f with { Name = e.Name, Tabs = e.Tabs, Shell = e.Shell, Version = e.Version } : e).ToList();
        var q = new TextBox { Name = "cat-q", PlaceholderText = "Programm, Funktion oder Format suchen …", Width = 320, Text = _catQuery };
        q.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { _catQuery = q.Text ?? ""; _catShow = CatPage; Show("programmkatalog"); } };
        var bar = new WrapPanel { Name = "cat-bar", Children = { q, Act("cat-search", "Suchen", () => { _catQuery = q.Text ?? ""; _catShow = CatPage; Show("programmkatalog"); }) } };
        foreach (var a in StudioCatalog.Areas.Where(a => all.Any(e => e.Area == a)).Prepend(""))
        {
            var area = a; var on = _catArea == a;
            bar.Children.Add(Act("cat-area-" + (a.Length == 0 ? "alle" : Array.IndexOf(StudioCatalog.Areas, a).ToString()), a.Length == 0 ? "Alle" : a, () => { _catArea = area; _catShow = CatPage; Show("programmkatalog"); }, on));
        }
        bool Hit(ProgramEntry e)
        {
            if (_catArea.Length > 0 && e.Area != _catArea) return false;
            var t = _catQuery.Trim(); if (t.Length == 0) return true;
            return new[] { e.Name, e.StudioName, e.Area }.Concat(e.Formats).Concat(e.Tools).Concat(e.Functions.Select(f => f.Name)).Concat(e.Type).Any(x => x.Contains(t, StringComparison.CurrentCultureIgnoreCase));
        }
        var shown = all.Where(Hit).ToList();
        var list = new WrapPanel { Name = "cat-list" };
        var i = 0;
        // Prüfung 04.11.2026: alle 94 Karten auf einmal kosteten ~0,5 s beim Zeichnen – erst 24, dann „Weitere anzeigen“ (die Suche durchsucht alle)
        foreach (var e in shown.Take(_catShow))
        {
            var key = e.Id; var icon = StudioIcons.For(e.Studio);
            string Chips(IEnumerable<string> xs, int n) { var l = xs.ToList(); return l.Count == 0 ? "–" : string.Join(" · ", l.Take(n)) + (l.Count > n ? $" (+{l.Count - n})" : ""); }
            var open = Act($"cat-open-{i}", "Öffnen", () => Show(key), true);
            var card = new Border
            {
                Name = $"cat-item-{i++}", Width = 372, Margin = new Thickness(0, 0, 10, 10), Padding = new Thickness(14, 12), CornerRadius = new CornerRadius(14), Background = TileBg, BorderBrush = EdgeLit, BorderThickness = new Thickness(1), BoxShadow = CardShadow,
                Child = new StackPanel { Spacing = 5, Children = {
                    new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = {
                        new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(9), Background = icon is null ? Accent : new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative), GradientStops = { new GradientStop(Color.Parse(icon.C2), 0), new GradientStop(Color.Parse(icon.C1), 1) } },
                            Child = icon is null ? null : Ico(icon.Path, 18, Brushes.White) },
                        Pos(new StackPanel { Margin = new Thickness(10, 0, 0, 0), Children = {
                            new TextBlock { Text = e.Name, Foreground = Text, FontSize = 14.5, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                            new TextBlock { Text = $"{e.StudioName} · {e.Area}", Foreground = Muted, FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis } } }, 1),
                        Pos(open, 2) } },
                    Fact("Arbeitsfläche", e.Type.Count == 0 ? "keine eigene Arbeitsfläche erkannt" : string.Join(" · ", e.Type)),
                    Fact("Funktionen", e.Functions.Count > 0 ? $"{e.Functions.Count} im Funktionskatalog" : e.Tools.Count > 0 ? $"{e.Tools.Count} Werkzeuge" : "–"),
                    Fact("Fach-Engine", Chips(e.Engine, 3)),
                    Fact("Formate", Chips(e.Formats, 6)),
                    Fact("Braucht", Chips(e.Dependencies, 2)),
                    Fact("Tests", e.Tests.Count > 0 ? $"{e.Tests.Count} Tests" : "–"),
                    Fact("Vorbild", e.ReaSummary ?? "–"),
                    Fact("Stand", (e.Shell ? "Programm-Hülle · " : "") + (e.Status.Length > 0 ? e.Status : "–")) } },
            };
            list.Children.Add(card);
        }
        if (shown.Count == 0) list.Children.Add(P("Kein Programm passt zur Suche.", Muted, 13));
        Control? more = shown.Count > _catShow ? Act("cat-more", $"Weitere anzeigen ({shown.Count - _catShow} von {shown.Count})", () => { _catShow += CatPage; Show("programmkatalog"); }) : null;
        var head = P($"{shown.Count} von {all.Count} Programmen · {all.Count(e => e.Shell)} mit Programm-Hülle · Angaben aus Code, Funktionskatalogen und Tests" + (facts.Count == 0 ? " (Katalogdaten fehlen in diesem Build)" : ""), Muted, 12);
        head.Name = "cat-summary";
        var body = new StackPanel { Spacing = 10, Children = { bar, head, list } };
        if (more is not null) body.Children.Add(more);
        return Page("Programmkatalog", body);

        Control Fact(string k, string v) => new Grid { ColumnDefinitions = new ColumnDefinitions("92,*"), Children = {
            new TextBlock { Text = k, Foreground = Muted, FontSize = 11.5 },
            Pos(new TextBlock { Text = v, Foreground = Text, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, MaxHeight = 34 }, 1) } };
    }
}
