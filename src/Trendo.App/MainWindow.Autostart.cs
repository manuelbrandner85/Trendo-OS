using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Trendo.Core.Sys.Aufraeumen;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0821a (Etappe 0.9.139 „System“): Studio „Autostart aufräumen“ (STUDIO-AUTOSTART-01) als Programm der Hülle.
/// Liste aller Autostarts (Registrierung, Autostart-Ordner, geplante Aufgaben, Dienste) mit Herausgeber, Signatur und Pfad, Bewertung bekannt / unbekannt /
/// Datei fehlt (Arbeitsweise wie Autoruns und Task-Manager „Autostart-Apps“). Ausschalten nur für eigene Einträge (HKCU-Run, eigener Autostart-Ordner) –
/// so wie Windows selbst, über „StartupApproved“, mit Sicherung und Wiederherstellen. Alles andere: ehrlicher Hinweis und der Windows-Weg. Kern: <see cref="Autostart"/>.</summary>
public partial class MainWindow
{
    public const string AutostartKey = "autostart-programm";
    public const string AutostartStudio = "STUDIO-AUTOSTART-01";

    /// <summary>Tests: Ersatz für die Systemschicht. null = echtes Windows; im Testmodus (Isolated) nie das echte System.</summary>
    public static Func<IAutostartSystem>? AutostartSystemOverride { get; set; }

    readonly Dictionary<string, string> _asSel = [];
    readonly Dictionary<string, string> _asFilter = [];
    readonly HashSet<string> _asFrage = [];
    readonly HashSet<string> _asLauf = [];

    private void InitAutostart() => RegisterProgram(FachTabs, AsSpec(), "autostart aufräumen", "autostart", "startet mit windows", "beim start", "startprogramme", "pc startet langsam", "hochfahren", "run-schlüssel", "autoruns", "startup", "autostart-apps");

    /// <summary>Die Systemschicht: echt nur unter Windows und außerhalb des Testmodus.</summary>
    public IAutostartSystem AsSystem() => AutostartSystemOverride?.Invoke()
        ?? (!_opt.Isolated && OperatingSystem.IsWindows() ? new WindowsAutostart() : new KeinAutostartSystem(_opt.Isolated ? "Im Testmodus liest Trendo kein echtes System." : "Autostart lesen geht nur unter Windows."));

    /// <summary>Ehrlicher Ersatz, wenn es kein System zum Lesen gibt: liefert nichts und ändert nichts.</summary>
    sealed class KeinAutostartSystem(string warum) : IAutostartSystem
    {
        public IReadOnlyList<AutostartRoh> Lesen() => throw new InvalidOperationException(warum);
        public SignatureInfo Signatur(string datei) => throw new InvalidOperationException(warum);
        public bool Existiert(string datei) => false;
        public byte[]? Freigabe(string bereich, string name) => null;
        public void FreigabeSetzen(string bereich, string name, byte[]? wert) => throw new InvalidOperationException(warum);
    }

    public static AutostartBuch AsBuch(ProgramDocument d) => Autostart.Lesen(d.Data);
    static void AsSpeichern(ProgramDocument d, AutostartBuch b, string label) => GeldSetzen(d, label, Autostart.Json(b));

    // ---------------- Befehle ----------------

    /// <summary>Alles einlesen (im Hintergrund – Signaturen prüfen dauert). Nur lesen.</summary>
    public async Task AsEinlesen(ProgramDocument d)
    {
        if (NurPersonSperre(AutostartKey, "Autostarts einlesen")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        if (!_asLauf.Add(d.Id)) return;
        var b = AsBuch(d); var jetzt = SysJetzt; var sys = AsSystem();
        _progMsg[AutostartKey] = "Lese Autostarts und prüfe Signaturen …"; Show(AutostartKey);
        try
        {
            await Task.Run(() => Autostart.Einlesen(b, sys, jetzt));
            if (!ProgramDocs(AutostartKey).Contains(d)) return;
            AsSpeichern(d, b, "Eingelesen"); _asFrage.Remove(d.Id); _progErr.Remove(AutostartKey);
            _progMsg[AutostartKey] = $"{b.Eintraege.Count} Autostarts gelesen: {b.Eintraege.Count(e => e.Bewertung == "fehlt")} mit fehlender Datei, {b.Eintraege.Count(e => e.Bewertung == "unbekannt")} unbekannt. Nichts geändert.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or System.Security.SecurityException)
        {
            var fe = FriendlyError.From(ex); _progMsg[AutostartKey] = fe.Sentence; _progErr[AutostartKey] = (fe, () => _ = AsEinlesen(d));
        }
        finally { _asLauf.Remove(d.Id); if (CurrentView == AutostartKey) Show(AutostartKey); }
    }

    public void AsWaehle(ProgramDocument d, string id) => _asSel[d.Id] = id;

    public void AsPlanen(ProgramDocument d, string id, bool aus)
    {
        var b = AsBuch(d); Autostart.Planen(b, id, aus); AsSpeichern(d, b, aus ? "Ausschalten geplant" : "Einschalten geplant"); _asFrage.Remove(d.Id);
        var e = b.Eintraege.First(x => x.Id == id);
        _progMsg[AutostartKey] = $"„{e.Name}“ {(aus ? "ausschalten" : "einschalten")} steht im Plan – noch nichts geändert.";
    }

    public void AsAusPlan(ProgramDocument d, string id)
    {
        var b = AsBuch(d); if (b.Plan.RemoveAll(p => p.EintragId == id) == 0) return; AsSpeichern(d, b, "Aus dem Plan"); _asFrage.Remove(d.Id);
    }

    public void AsFragen(ProgramDocument d)
    {
        if (NurPersonSperre(AutostartKey, "Plan ausführen")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var b = AsBuch(d);
        if (b.Plan.Count == 0) throw new InvalidOperationException("Der Plan ist leer – erst bei einem eigenen Eintrag „Ausschalten“ wählen.");
        if (!CanManageSoftware) { _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", "autostart.aendern"); throw new UnauthorizedAccessException(SystemRechte.NurErwachseneSystem); }
        _asFrage.Add(d.Id);
        _progMsg[AutostartKey] = $"Bitte prüfen: {b.Plan.Count} Änderung(en) übernehmen?";
    }

    /// <summary>Nach „Ja“: sichern, ändern, nachlesen. Die Sicherungen liegen zusätzlich als Datei im Ordner „Autostart/Sicherungen“.</summary>
    public int AsJa(ProgramDocument d)
    {
        if (KiActing) throw new UnauthorizedAccessException(SysNurMensch);
        if (!_asFrage.Remove(d.Id)) throw new InvalidOperationException("Bitte zuerst „Plan ausführen …“ wählen und die Vorschau bestätigen.");
        var b = AsBuch(d);
        var ordner = WorkFolder(Path.Combine("Autostart", "Sicherungen")); UserFile(Path.Combine(ordner, "sicherung.json"));
        int n;
        try { n = Autostart.Ausfuehren(b, AsSystem(), CurrentPrincipal, SysJetzt, ja: true, ordner, _core.Audit); }
        finally { AsSpeichern(d, b, "Autostart geändert"); } // auch nach einem Fehler: die Sicherungen, die schon angelegt sind, bleiben im Dokument
        _progMsg[AutostartKey] = $"{n} Änderung(en) übernommen und nachgeprüft. Rückweg: unten bei „Sicherungen“ → „Wiederherstellen“. Wirksam beim nächsten Anmelden.";
        return n;
    }

    public void AsWiederherstellen(ProgramDocument d, string sicherungId)
    {
        if (KiActing) throw new UnauthorizedAccessException(SysNurMensch);
        var b = AsBuch(d); var hinweis = Autostart.Wiederherstellen(b, sicherungId, AsSystem(), CurrentPrincipal, SysJetzt, _core.Audit); AsSpeichern(d, b, "Wiederhergestellt");
        _progMsg[AutostartKey] = "Wiederhergestellt – der alte Zustand gilt wieder (ab dem nächsten Anmelden)." + (hinweis is null ? "" : " " + hinweis); // T-0821k K7
    }

    /// <summary>Windows-Weg öffnen (Einstellungen → Autostart, Aufgabenplanung, Dienste). Nie im Testmodus, nie mit Pfaden aus fremden Daten.</summary>
    public string AsWindowsWeg(AutostartEintrag e)
    {
        var ziel = e.Quelle switch { Autostart.QAufgabe => "taskschd.msc", Autostart.QDienst => "services.msc", _ => "ms-settings:startupapps" };
        if (_opt.Isolated) { _progMsg[AutostartKey] = $"Testmodus: würde „{ziel}“ öffnen. " + Autostart.WindowsWeg(e.Quelle); return ziel; }
        if (!LaunchAs(ziel)) _progMsg[AutostartKey] = "Windows-Weg ließ sich nicht öffnen. " + Autostart.WindowsWeg(e.Quelle);
        else _progMsg[AutostartKey] = Autostart.WindowsWeg(e.Quelle);
        return ziel;
    }

    /// <summary>Gespeicherten Stand (eigene CSV oder Autoruns-CSV) als Vergleich einlesen – nur Text, aus der Datei wird nichts gestartet.</summary>
    public int AsVergleichDatei(ProgramDocument d, string pfad)
    {
        if (SichererPfad.Grund(pfad, [".csv", ".txt"], out var voll) is { } g) throw new ArgumentException(g.Replace("kein Bild", "keine CSV-Datei").Replace("öffnet hier nur Bilder", "liest hier nur .csv"));
        if (!File.Exists(voll)) throw new FileNotFoundException("Die Datei gibt es nicht.", voll);
        if (new FileInfo(voll).Length > 20L * 1024 * 1024) throw new InvalidDataException("Die Datei ist größer als 20 MB.");
        var b = AsBuch(d); var n = Autostart.VergleichEinlesen(b, File.ReadAllText(voll), Path.GetFileName(voll)); AsSpeichern(d, b, "Vergleich eingelesen");
        var v = Autostart.Vergleichen(b);
        _progMsg[AutostartKey] = $"Vergleich mit „{Path.GetFileName(voll)}“ ({n} Einträge): {v.Neu.Count} neu, {v.Weg.Count} weg, {v.Geaendert.Count} geändert.";
        return n;
    }

    async Task AsVergleichWaehlen(ProgramDocument d)
    {
        if (NurPersonSperre(AutostartKey, "Mit Stand vergleichen")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        if (await PickMediaFile("as-vergleich", "Gespeicherte Autostart-Liste (CSV)", ["*.csv"]) is { } f) ProgramRun(AutostartKey, () => AsVergleichDatei(d, f));
    }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Eintrag erklären“: Die KI schreibt in Alltagswörtern, was ein Autostart-Eintrag ist und ob man ihn braucht – als Notiz. Sie schaltet nichts.</summary>
    ProgramKiAction AsKiErklaeren => new(new AssistAction("autostart.erklaeren", "Einen Autostart-Eintrag in Alltagswörtern erklären (wird als Notiz gespeichert, es wird nichts geschaltet)",
        ["erklär", "erklaer", "was ist", "brauche ich", "autostart", "eintrag", "startet", "wofür", "notiz"],
        [new AssistParam("name", "Name des Eintrags genau wie in der Liste"), new AssistParam("erklaerung", "Erklärung in zwei bis vier Sätzen, ohne Befehle und ohne Links")]),
        (d, a) =>
        {
            var name = (a.GetValueOrDefault("name") ?? "").Trim(); var text = (a.GetValueOrDefault("erklaerung") ?? "").Trim();
            var b = AsBuch(d);
            var e = b.Eintraege.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase) || x.Id == name || KiSchwaerzen.Text(x.Name).Equals(name, StringComparison.OrdinalIgnoreCase)) // die KI kennt nur den geschwärzten Namen
                ?? (_asSel.TryGetValue(d.Id, out var sel) ? b.Eintraege.FirstOrDefault(x => x.Id == sel) : null)
                ?? throw new InvalidOperationException($"Einen Eintrag „{name}“ gibt es nicht. Nichts übernommen.");
            if (Autostart.KiTextProblem(text) is { } p) throw new InvalidOperationException(p + " Nichts übernommen.");
            b.Notizen[e.Id] = text; AsSpeichern(d, b, "Erklärung der KI"); _asSel[d.Id] = e.Id;
            _progMsg[AutostartKey] = $"KI: Erklärung zu „{e.Name}“ steht rechts. Ob du ihn ausschaltest, entscheidest du.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ steht die Erklärung beim Eintrag – geschaltet wird nichts. Ein Rückgängig-Schritt nimmt sie wieder heraus." };

    /// <summary>T-0821a (Sicherheitsprüfung): Die KI sieht nur Programmdateien statt Befehlszeilen, Geheimnisse geschwärzt (<see cref="Autostart.KiSicht"/>).</summary>
    static JsonObject AsKiView(JsonObject data) => Autostart.Json(Autostart.KiSicht(Autostart.Lesen(data)));

    ProgramSpec AsSpec() => new(AutostartKey, AutostartStudio, "Autostart aufräumen")
    {
        Sentence = "Sehen, was mit Windows startet – mit Herausgeber, Signatur und Pfad; fehlende und unbekannte Einträge zuerst. Eigene Einträge schaltest du nach Vorschau und Ja aus, mit Sicherung; für alles andere zeigt Trendo den Windows-Weg.",
        Folder = "Autostart",
        ScrollWorkspace = true,
        GroupLevels = new() { ["Lesen"] = 0, ["Ändern"] = 0, ["Vergleich"] = 1 },
        Templates = [new("leer", "Neue Autostart-Liste", "Autostarts dieses PCs einlesen", Autostart.Neu)],
        Ribbon =
        [
            ("Lesen", [
                new ProgramCmd("as-einlesen", "Einlesen", d => _ = AsEinlesen(d), Tip: "Registrierung, Autostart-Ordner, geplante Aufgaben und Dienste lesen – nur lesen") { NurPerson = true },
            ]),
            ("Ändern", [
                new ProgramCmd("as-ausfuehren", "Plan ausführen …", d => AsFragen(d), Tip: "Zeigt erst die Vorschau – geändert wird nur nach deinem Ja, mit Sicherung") { NurPerson = true },
            ]),
            ("Vergleich", [
                new ProgramCmd("as-vergleich", "Mit Stand vergleichen …", d => _ = AsVergleichWaehlen(d), Tip: "Gespeicherte Liste (CSV von Trendo oder Autoruns) – was ist neu, weg, geändert?") { NurPerson = true },
            ]),
        ],
        PrimaryExport = "csv",
        MainStep = d => AsBuch(d).Plan.Count > 0 && CanManageSoftware ? "as-ausfuehren" : "as-einlesen", // T-0821k4
        Exports = [new("csv", "Autostart-Liste (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Autostart.Csv(AsBuch(d)), new System.Text.UTF8Encoding(true))))],
        SimpleExports = 1,
        KiActions = [AsKiErklaeren],
        KiCheck = (a, b) => Autostart.KiPruefen(Autostart.Lesen(a), Autostart.Lesen(b)),
        KiView = AsKiView,
        KiNurSicht = true, KiSichtExporte = ["csv"], // T-0821a Befund 7: Claude bekommt Befehlszeilen nie, auch nicht über Export, Speichern oder die Arbeitsdatei
        KiHint = "In „Autostart aufräumen“ erklärst du mit „autostart.erklaeren“ einen Eintrag: name (genau wie in der Liste) und erklaerung (zwei bis vier Sätze in Alltagswörtern: was das Programm ist, ob man es beim Start braucht). "
               + "Keine Befehle, keine Links. Du schaltest nichts aus und änderst keine Liste – das tut die Person mit Ja.",
        FirstStepStreifen = true, FirstStep = new("Autostarts einlesen", "Trendo liest, was mit Windows startet, und prüft die Signaturen. Es ändert dabei nichts.", d => _ = AsEinlesen(d), d => AsBuch(d).Gelesen.Length == 0) { Befehl = "as-einlesen" },
        Workspace = AsWorkspace, DataCheck = d => AsBuch(d),
        Properties = AsProperties,
        Status = d =>
        {
            var b = AsBuch(d); if (b.Gelesen.Length == 0) return "Noch nicht eingelesen";
            return $"{b.Eintraege.Count} Autostarts · {b.Eintraege.Count(e => e.Aktiv)} an · {b.Eintraege.Count(e => e.Bewertung != "bekannt")} zu prüfen · gelesen {SysZeit.TextOf(b.Gelesen)}";
        },
        Help = "„Einlesen“ zeigt alles, was mit Windows startet: Einträge in der Registrierung (nur du oder alle Benutzer), im Autostart-Ordner, geplante Aufgaben, die bei der Anmeldung starten, und automatisch startende Dienste. "
             + "Bekannt heißt: Datei vorhanden und gültig signiert. Unbekannt: ohne gültige Signatur – das ist nicht automatisch schlecht. Datei fehlt: der Eintrag zeigt ins Leere und kann weg. "
             + "Ausschalten geht für deine eigenen Einträge (Registrierung nur für dich, eigener Autostart-Ordner) genauso wie in Windows unter Einstellungen → Apps → Autostart: der Eintrag bleibt, Windows startet ihn nur nicht mehr. "
             + "Vorher sichert Trendo den alten Zustand; „Wiederherstellen“ holt ihn zurück. Einträge für alle Benutzer, Aufgaben und Dienste ändert Trendo nicht – dafür öffnet „Windows-Weg“ die passende Windows-Stelle.",
    };

    // ---------------- Arbeitsfläche ----------------

    static IBrush AsFarbe(string bew) => bew switch { "fehlt" => K4Bad, "unbekannt" => K4Warn, _ => K4Good };
    static string AsBewText(string bew) => bew switch { "fehlt" => "Datei fehlt", "unbekannt" => "unbekannt", _ => "bekannt" };

    Control AsWorkspace(ProgramDocument d)
    {
        var b = AsBuch(d);
        var root = new Grid { Name = "as-work", [WorkSurface.KindProperty] = "Autostart-Liste mit Bewertung, Plan und Sicherungen (wie Autoruns)", ColumnDefinitions = new ColumnDefinitions("3*,12,2*"), Margin = new Thickness(4, 0, 10, 4) };
        var links = new StackPanel { Spacing = Raster.A8 };
        var zahlen = new WrapPanel();
        zahlen.Children.Add(GeldKennzahl("as-k-alle", "Autostarts", b.Eintraege.Count.ToString()));
        zahlen.Children.Add(GeldKennzahl("as-k-an", "Davon an", b.Eintraege.Count(e => e.Aktiv).ToString()));
        zahlen.Children.Add(GeldKennzahl("as-k-fehlt", "Datei fehlt", b.Eintraege.Count(e => e.Bewertung == "fehlt").ToString(), b.Eintraege.Any(e => e.Bewertung == "fehlt") ? K4Bad : null));
        zahlen.Children.Add(GeldKennzahl("as-k-unbekannt", "Unbekannt", b.Eintraege.Count(e => e.Bewertung == "unbekannt").ToString(), b.Eintraege.Any(e => e.Bewertung == "unbekannt") ? K4Warn : null));
        links.Children.Add(zahlen);

        var filter = _asFilter.GetValueOrDefault(d.Id, "alle");
        var fl = new WrapPanel { Name = "as-filter" };
        foreach (var (id, text) in new[] { ("alle", "Alle"), ("pruefen", "Zu prüfen"), ("eigene", "Änderbar"), ("ohne-ms", "Ohne Microsoft") })
        {
            var f = id; var on = id == filter;
            var k = new Button { Name = "as-filter-" + id, Content = text, Padding = new Thickness(12, 4), Margin = new Thickness(0, 0, 6, 6), Background = on ? GeldWahl : Brushes.Transparent,
                BorderBrush = on ? Accent : GeldLinie, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein) };
            AutomationProperties.SetName(k, "Filter " + text + (on ? " (gewählt)" : "")); k.Click += (_, _) => { _asFilter[d.Id] = f; Show(AutostartKey); };
            fl.Children.Add(k);
        }
        links.Children.Add(fl);

        var liste = new StackPanel { Name = "as-liste", Spacing = 2 };
        var sicht = b.Eintraege.Where(e => filter switch { "pruefen" => e.Bewertung != "bekannt", "eigene" => e.Aenderbar, "ohne-ms" => !e.Microsoft, _ => true }).ToList();
        string? letzte = null; var i = 0;
        foreach (var e in sicht.OrderBy(e => e.Quelle).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (e.Quelle != letzte) { liste.Children.Add(H(Autostart.QuelleText(e.Quelle), Schrift.Text)); letzte = e.Quelle; }
            var eid = e.Id; var on = _asSel.GetValueOrDefault(d.Id) == e.Id; var geplant = b.Plan.FirstOrDefault(p => p.EintragId == e.Id);
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 1) };
            row.Children.Add(new Ellipse { Width = 10, Height = 10, Fill = AsFarbe(e.Bewertung), Margin = new Thickness(0, 0, Raster.A8, 0), VerticalAlignment = VerticalAlignment.Center });
            var wahl = new Button { Name = $"as-e-{i}", Background = on ? GeldWahl : Brushes.Transparent, BorderThickness = new Thickness(0), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(6, 3),
                Content = new StackPanel { Children = {
                    new TextBlock { Text = e.Name + (e.Aktiv ? "" : " (aus)"), Foreground = e.Aktiv ? Text : Muted, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis },
                    new TextBlock { Text = $"{AsBewText(e.Bewertung)} · {(e.Herausgeber.Length > 0 ? e.Herausgeber : "ohne Herausgeber")}", Foreground = Muted, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis } } } };
            AutomationProperties.SetName(wahl, $"{e.Name}, {AsBewText(e.Bewertung)}, {(e.Aktiv ? "an" : "aus")}, {Autostart.QuelleText(e.Quelle)}");
            wahl.Click += (_, _) => { AsWaehle(d, eid); Show(AutostartKey); };
            Grid.SetColumn(wahl, 1); row.Children.Add(wahl);
            Button k;
            if (geplant is not null) k = GeldKnopf($"as-e-{i}-plan", geplant.Aktion == "aus" ? "Aus (geplant)" : "An (geplant)", () => ProgramRun(AutostartKey, () => AsAusPlan(d, eid)), "Klick nimmt es wieder aus dem Plan");
            else if (e.Aenderbar) k = GeldKnopf($"as-e-{i}-schalten", e.Aktiv ? "Ausschalten" : "Einschalten", () => ProgramRun(AutostartKey, () => AsPlanen(d, eid, e.Aktiv)), "Kommt erst in den Plan – geändert wird nach deinem Ja");
            else { var ee = e; k = GeldKnopf($"as-e-{i}-weg", "Windows-Weg", () => { AsWindowsWeg(ee); Show(AutostartKey); }, Autostart.WindowsWeg(e.Quelle)); }
            AutomationProperties.SetName(k, (string)k.Content! + ": " + e.Name);
            Grid.SetColumn(k, 2); row.Children.Add(k);
            liste.Children.Add(row); i++;
        }
        if (b.Gelesen.Length == 0) liste.Children.Add(P("Noch nicht eingelesen – oben „Einlesen“.", Muted, Schrift.Text));
        else if (sicht.Count == 0) liste.Children.Add(P("Für diesen Filter gibt es keine Einträge.", Muted, Schrift.Text));
        links.Children.Add(liste);
        root.Children.Add(GeldKarte(links, "as-liste-karte"));

        var rechts = new StackPanel { Spacing = Raster.A8 };
        rechts.Children.Add(AsDetail(d, b));
        rechts.Children.Add(AsPlanKarte(d, b));
        if (b.Sicherungen.Count > 0) rechts.Children.Add(AsSicherungen(d, b));
        if (b.VergleichQuelle.Length > 0) rechts.Children.Add(AsVergleichKarte(b));
        var rk = GeldKarte(rechts, "as-detail-karte"); Grid.SetColumn(rk, 2); root.Children.Add(rk);
        return root;
    }

    Control AsDetail(ProgramDocument d, AutostartBuch b)
    {
        var sp = new StackPanel { Name = "as-detail", Spacing = 4 };
        if (!_asSel.TryGetValue(d.Id, out var id) || b.Eintraege.FirstOrDefault(x => x.Id == id) is not { } e) { sp.Children.Add(P("Wähle links einen Eintrag – hier stehen dann Befehl, Datei, Signatur und was du tun kannst.", Muted, Schrift.Text)); return sp; }
        sp.Children.Add(H(e.Name, Schrift.Zwischentitel));
        sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = {
            new Ellipse { Width = 12, Height = 12, Fill = AsFarbe(e.Bewertung), VerticalAlignment = VerticalAlignment.Center },
            new TextBlock { Name = "as-d-bewertung", Text = $"{AsBewText(e.Bewertung)} – {e.Grund}", Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap, MaxWidth = 420 } } });
        void Feld(string label, string wert, string name) { if (wert.Length == 0) return; sp.Children.Add(P(label, Muted)); sp.Children.Add(new SelectableTextBlock { Name = name, Text = wert, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap }); }
        Feld("Startort", Autostart.QuelleText(e.Quelle) + " – " + e.Ort, "as-d-ort");
        Feld("Befehl", e.Befehl, "as-d-befehl");
        Feld("Datei", e.Datei, "as-d-datei");
        Feld("Herausgeber und Signatur", (e.Herausgeber.Length > 0 ? e.Herausgeber + " – " : "") + e.Signatur, "as-d-signatur");
        sp.Children.Add(P(Autostart.WindowsWeg(e.Quelle), Text, Schrift.Text));
        if (b.Notizen.TryGetValue(e.Id, out var n)) { sp.Children.Add(P("Erklärung (KI)", Muted)); sp.Children.Add(new TextBlock { Name = "as-d-notiz", Text = n, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap }); }
        return sp;
    }

    Control AsPlanKarte(ProgramDocument d, AutostartBuch b)
    {
        var sp = new StackPanel { Name = "as-plan", Spacing = 4 };
        sp.Children.Add(H("Plan", Schrift.Zwischentitel));
        if (b.Plan.Count == 0) { sp.Children.Add(P("Noch nichts geplant.", Muted)); return sp; }
        foreach (var z in Autostart.Vorschau(b)) sp.Children.Add(new TextBlock { Text = z, Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        if (!_asFrage.Contains(d.Id))
        {
            var los = GeldKnopf("as-plan-ausfuehren", "Plan ausführen …", () => ProgramRun(AutostartKey, () => AsFragen(d)), "Zeigt erst die Vorschau");
            if (!CanManageSoftware) { los.IsEnabled = false; ToolTip.SetTip(los, SystemRechte.NurErwachseneSystem); sp.Children.Add(P(SystemRechte.NurErwachseneSystem, K4Warn)); }
            sp.Children.Add(los);
        }
        else
        {
            var ja = PlatteZiel(GeldKnopf("as-ja", "Ja, ändern", () => ProgramRun(AutostartKey, () => AsJa(d))), string.Join(", ", Autostart.Vorschau(b).Take(5)));
            var nein = GeldKnopf("as-nein", "Abbrechen", () => { _asFrage.Remove(d.Id); _progMsg[AutostartKey] = "Nichts geändert."; Show(AutostartKey); });
            sp.Children.Add(new Border { Name = "as-frage", BorderBrush = Accent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A8),
                Child = new StackPanel { Spacing = 6, Children = {
                    P("Trendo sichert zuerst den jetzigen Zustand, ändert dann den Schalter, den auch Windows dafür nutzt, und prüft nach. Programm und Eintrag bleiben erhalten. Wirksam ab dem nächsten Anmelden.", Text, Schrift.Text),
                    new WrapPanel { Children = { ja, nein } } } } });
        }
        return sp;
    }

    Control AsSicherungen(ProgramDocument d, AutostartBuch b)
    {
        var sp = new StackPanel { Name = "as-sicherungen", Spacing = 4 };
        sp.Children.Add(H("Sicherungen", Schrift.Zwischentitel));
        foreach (var (s, i) in b.Sicherungen.Select((x, i) => (x, i)).Reverse().Take(20))
        {
            var sid = s.Id; var row = new DockPanel();
            if (s.Status == "aktiv")
            {
                var k = PlatteZiel(GeldKnopf($"as-s-{i}-zurueck", "Wiederherstellen", () => ProgramRun(AutostartKey, () => AsWiederherstellen(d, sid))), s.Name);
                k.IsEnabled = CanManageSoftware; AutomationProperties.SetName(k, "Wiederherstellen: " + s.Name);
                DockPanel.SetDock(k, Avalonia.Controls.Dock.Right); row.Children.Add(k);
            }
            row.Children.Add(new TextBlock { Text = $"{SysZeit.TextOf(s.Zeit)} – {s.Name} {(s.Aktion == "aus" ? "ausgeschaltet" : "eingeschaltet")}" + (s.Status == "zurueck" ? " (wiederhergestellt)" : ""), Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(row);
        }
        return sp;
    }

    static Control AsVergleichKarte(AutostartBuch b)
    {
        var v = Autostart.Vergleichen(b);
        var sp = new StackPanel { Name = "as-vergleich", Spacing = 2 };
        sp.Children.Add(H("Vergleich mit " + b.VergleichQuelle, Schrift.Zwischentitel));
        sp.Children.Add(P($"{v.Neu.Count} neu · {v.Weg.Count} weg · {v.Geaendert.Count} geändert", Text, Schrift.Text));
        foreach (var e in v.Neu.Take(15)) sp.Children.Add(P("Neu: " + e.Name + " – " + Autostart.QuelleText(e.Quelle), K4Warn));
        foreach (var e in v.Geaendert.Take(15)) sp.Children.Add(P("Geändert: " + e.Name, K4Warn));
        foreach (var w in v.Weg.Take(15)) sp.Children.Add(P("Weg: " + w, Muted));
        return sp;
    }

    Control AsProperties(ProgramDocument d)
    {
        var b = AsBuch(d);
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Bewertung", Schrift.Zwischentitel));
        sp.Children.Add(P("Grün: Datei da und gültig signiert. Gelb: ohne gültige Signatur – prüfen, nicht automatisch schlecht. Rot: Datei fehlt – der Eintrag zeigt ins Leere.", Muted));
        sp.Children.Add(H("Protokoll", Schrift.Zwischentitel));
        foreach (var z in b.Protokoll.TakeLast(8).Reverse()) sp.Children.Add(P(z, Muted));
        if (b.Protokoll.Count == 0) sp.Children.Add(P("Noch keine Einträge.", Muted));
        return sp;
    }
}
