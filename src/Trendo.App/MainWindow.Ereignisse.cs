using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Aufraeumen;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0821a (Etappe 0.9.139 „System“): Studio „Systemprotokolle“ (STUDIO-EVENTLOG-01) als Programm der Hülle – nur lesen.
/// Protokolle System, Anwendung und Setup; Filter nach Ebene, Protokoll, Quelle, Kennung, Zeit und Text (wie Ereignisanzeige, FullEventLogView);
/// gruppiert nach „was ist passiert“ – Bluescreens, unerwartetes Ausschalten und Abstürze zuerst. Die KI erklärt einen Eintrag in Alltagswörtern.
/// Export CSV und EVTX-Kopie, Import gespeicherter .evtx/.csv. Kern: <see cref="Ereignisse"/>.</summary>
public partial class MainWindow
{
    public const string EreignisKey = "ereignisse-programm";
    public const string EreignisStudio = "STUDIO-EVENTLOG-01";

    /// <summary>Tests: Ersatz für die Ereignis-Schnittstelle. null = Windows; im Testmodus (Isolated) nie die echten Protokolle.</summary>
    public static Func<IEreignisQuelle>? EreignisQuelleOverride { get; set; }

    readonly Dictionary<string, string> _evSel = [];
    readonly HashSet<string> _evOffen = [];
    readonly HashSet<string> _evLauf = [];

    private void InitEreignisse() => RegisterProgram(FachTabs, EvSpec(), "systemprotokolle", "ereignisanzeige", "ereignisprotokoll", "event log", "eventlog", "bluescreen", "absturz", "abgestürzt", "fehlerprotokoll", "kernel-power", "evtx", "warum ist der pc abgestürzt");

    public IEreignisQuelle EvQuelle() => EreignisQuelleOverride?.Invoke()
        ?? (!_opt.Isolated && OperatingSystem.IsWindows() ? new WindowsEreignisse() : new KeineEreignisQuelle(_opt.Isolated ? "Im Testmodus liest Trendo keine echten Protokolle." : "Ereignisprotokolle gibt es nur unter Windows."));

    sealed class KeineEreignisQuelle(string warum) : IEreignisQuelle
    {
        public IReadOnlyList<Ereignis> Lesen(string protokoll, DateTimeOffset seit, int max) => throw new InvalidOperationException(warum);
        public IReadOnlyList<Ereignis> AusDatei(string evtx, int max) => throw new InvalidOperationException(warum + " (.evtx-Dateien liest nur Windows – .csv geht überall.)");
        public string? ExportEvtx(string protokoll, DateTimeOffset seit, string ziel) => throw new InvalidOperationException(warum);
    }

    public static EreignisBuch EvBuch(ProgramDocument d) => Ereignisse.Lesen(d.Data);
    static void EvSpeichern(ProgramDocument d, EreignisBuch b, string label) => GeldSetzen(d, label, Ereignisse.Json(b));

    // ---------------- Befehle ----------------

    /// <summary>Protokolle dieses PCs lesen (im Hintergrund, nur lesen).</summary>
    public async Task EvEinlesen(ProgramDocument d)
    {
        if (NurPersonSperre(EreignisKey, "Protokolle lesen")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        if (!_evLauf.Add(d.Id)) return;
        var b = EvBuch(d); var jetzt = SysJetzt; var q = EvQuelle();
        _progMsg[EreignisKey] = $"Lese die Protokolle der letzten {b.Tage} Tage …"; Show(EreignisKey);
        try
        {
            await Task.Run(() => Ereignisse.Einlesen(b, q, jetzt));
            if (!ProgramDocs(EreignisKey).Contains(d)) return;
            EvSpeichern(d, b, "Protokolle gelesen"); _evSel.Remove(d.Id); _progErr.Remove(EreignisKey);
            var g = Ereignisse.Gruppen(Ereignisse.Gefiltert(b));
            _progMsg[EreignisKey] = $"{b.Eintraege.Count:N0} Einträge gelesen. " + (g.FirstOrDefault(x => x.Rang <= 2) is { } w ? $"Wichtig: {w.Titel} ({w.Eintraege.Count}×)." : "Keine Abstürze oder Bluescreens im Zeitraum.") + (b.Protokoll[^1].Contains("nicht lesbar") ? " " + b.Protokoll[^1].Split(" – ", 2)[^1] : "");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            var fe = FriendlyError.From(ex); _progMsg[EreignisKey] = fe.Sentence; _progErr[EreignisKey] = (fe, () => _ = EvEinlesen(d));
        }
        finally { _evLauf.Remove(d.Id); if (CurrentView == EreignisKey) Show(EreignisKey); }
    }

    /// <summary>Gespeicherte .evtx oder .csv öffnen (Ereignisanzeige, Trendo). Aus der Datei wird nichts gestartet.</summary>
    public int EvDatei(ProgramDocument d, string pfad)
    {
        var b = EvBuch(d); var n = Ereignisse.DateiEinlesen(b, pfad, EvQuelle(), SysJetzt); EvSpeichern(d, b, "Datei eingelesen"); _evSel.Remove(d.Id);
        _progMsg[EreignisKey] = $"{n:N0} Einträge aus „{Path.GetFileName(pfad)}“ – das ist der Stand der Datei, nicht dieser PC.";
        return n;
    }

    async Task EvDateiWaehlen(ProgramDocument d)
    {
        if (NurPersonSperre(EreignisKey, "Datei öffnen")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        if (await PickMediaFile("ev-datei", "Gespeichertes Protokoll (.evtx oder .csv)", ["*.evtx", "*.csv"]) is { } f) ProgramRun(EreignisKey, () => EvDatei(d, f));
    }

    public void EvFilter(ProgramDocument d, Action<EreignisFilter> change, string label = "Filter")
    {
        var b = EvBuch(d); change(b.Filter);
        if (b.Filter.Ids.Trim().Length > 0) Ereignisse.IdsAus(b.Filter.Ids); // prüft und meldet „Kennung „x“: bitte Zahlen …“
        EvSpeichern(d, b, label);
    }

    public void EvEbene(ProgramDocument d, int ebene) => EvFilter(d, f => { if (!f.Ebenen.Remove(ebene)) f.Ebenen.Add(ebene); f.Ebenen.Sort(); });
    public void EvProtokoll(ProgramDocument d, string p) => EvFilter(d, f => { if (f.Protokolle.RemoveAll(x => x.Equals(p, StringComparison.OrdinalIgnoreCase)) == 0) f.Protokolle.Add(p); });

    public void EvZeit(ProgramDocument d, string feld, string wert)
    {
        var w = (wert ?? "").Trim(); string iso = "";
        if (w.Length > 0)
        {
            var t = Ereignisse.ZeitAus(w) ?? (BizJson.Datum(w) is { } dd ? Ereignisse.TagesGrenze(dd, feld == "bis") : (DateTimeOffset?)null)
                ?? throw new ArgumentException($"{(feld == "von" ? "Von" : "Bis")}: bitte ein Datum wie „01.12.2026“ oder „01.12.2026 14:30“.");
            iso = SysZeit.Iso(t);
        }
        EvFilter(d, f => { if (feld == "von") f.Von = iso; else f.Bis = iso; });
    }

    public void EvTage(ProgramDocument d, string wert)
    {
        if (!int.TryParse((wert ?? "").Trim(), out var n) || n is < 1 or > 365) throw new ArgumentException("Zeitraum: 1 bis 365 Tage.");
        var b = EvBuch(d); b.Tage = n; EvSpeichern(d, b, "Zeitraum"); _progMsg[EreignisKey] = "Gilt beim nächsten Lesen.";
    }

    /// <summary>Hinweis des letzten EVTX-Exports (fehlende Meldungstexte) – steht nach dem Export in der Statuszeile des Studios.</summary>
    public string? EvEvtxHinweis { get; private set; }

    /// <summary>EVTX-Kopie (Windows-Export) des Protokolls im Filter – oder „System“, wenn keins oder mehrere gewählt sind.</summary>
    string EvEvtx(ProgramDocument d, string ziel)
    {
        var b = EvBuch(d);
        if (!b.Herkunft.StartsWith("Dieser PC", StringComparison.Ordinal)) throw new InvalidOperationException("Eine EVTX-Kopie gibt es nur von den Protokollen dieses PCs – geöffnete Dateien liegen ja schon vor. CSV geht immer.");
        var p = b.Filter.Protokolle.Count == 1 ? b.Filter.Protokolle[0] : "System";
        string? hinweis = null;
        RzAtomic(ziel, t => hinweis = EvQuelle().ExportEvtx(p, SysJetzt.AddDays(-Math.Clamp(b.Tage, 1, 365)), t));
        EvEvtxHinweis = hinweis;
        return ziel;
    }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Eintrag erklären“: Die KI erklärt den gewählten Eintrag (oder Quelle + Kennung) in Alltagswörtern; die Erklärung wird beim Eintrag gespeichert.</summary>
    ProgramKiAction EvKiErklaeren => new(new AssistAction("ereignis.erklaeren", "Einen Protokolleintrag in Alltagswörtern erklären (wird beim Eintrag gespeichert)",
        ["erklär", "erklaer", "was bedeutet", "was heißt", "ereignis", "eintrag", "fehler", "absturz", "bluescreen", "warum"],
        [new AssistParam("erklaerung", "Erklärung in zwei bis vier Sätzen: was passiert ist und ob man etwas tun sollte; ohne Befehle und Links"),
         new AssistParam("quelle", "Quelle des Eintrags (leer = gewählter Eintrag)", Required: false, Default: ""), new AssistParam("id", "Ereignis-ID (leer = gewählter Eintrag)", Required: false, Default: "")]),
        (d, a) =>
        {
            var b = EvBuch(d); var text = (a.GetValueOrDefault("erklaerung") ?? "").Trim();
            var quelle = (a.GetValueOrDefault("quelle") ?? "").Trim(); var id = (a.GetValueOrDefault("id") ?? "").Trim();
            var e = (quelle.Length > 0 && int.TryParse(id, out var n) ? Ereignisse.Gefiltert(b).FirstOrDefault(x => (x.Quelle.Equals(quelle, StringComparison.OrdinalIgnoreCase) || KiSchwaerzen.Text(x.Quelle).Equals(quelle, StringComparison.OrdinalIgnoreCase)) && x.Id == n) : null)
                ?? (_evSel.TryGetValue(d.Id, out var sel) ? b.Eintraege.FirstOrDefault(x => x.Schluessel == sel) : null)
                ?? throw new InvalidOperationException("Wähle erst links einen Eintrag – oder nenne Quelle und Ereignis-ID. Nichts übernommen.");
            if (Autostart.KiTextProblem(text) is { } p) throw new InvalidOperationException(p + " Nichts übernommen.");
            b.Erklaerungen[e.Schluessel] = text; EvSpeichern(d, b, "Erklärung der KI"); _evSel[d.Id] = e.Schluessel;
            _progMsg[EreignisKey] = $"KI: Erklärung zu „{e.Quelle}“ ({e.Id}) steht rechts.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ steht die Erklärung beim Eintrag – das Protokoll selbst bleibt unverändert. Ein Rückgängig-Schritt nimmt sie wieder heraus." };

    /// <summary>Die KI sieht nur die wichtigsten gefilterten Einträge (gekürzt) – nicht Tausende Zeilen.</summary>
    static JsonObject EvKiView(JsonObject data)
    {
        var b = Ereignisse.Lesen(data);
        var wichtig = Ereignisse.Gruppen(Ereignisse.Gefiltert(b)).SelectMany(g => g.Eintraege.Take(8)).Take(40).ToList();
        foreach (var e in wichtig)
        {
            // T-0821a (Sicherheitsprüfung): Ereignistexte enthalten oft Benutzernamen, Pfade, SIDs, Adressen oder Kennwörter aus Befehlszeilen – vor der KI schwärzen
            e.Text = KiSchwaerzen.Text(e.Text); if (e.Text.Length > 500) e.Text = e.Text[..500] + " …";
            e.Quelle = KiSchwaerzen.Text(e.Quelle);
        }
        foreach (var k in b.Erklaerungen.Keys.ToList()) b.Erklaerungen[k] = KiSchwaerzen.Text(b.Erklaerungen[k]);
        b.Eintraege = wichtig; b.Protokoll = [];
        return Ereignisse.Json(b);
    }

    ProgramSpec EvSpec() => new(EreignisKey, EreignisStudio, "Systemprotokolle")
    {
        Sentence = "Was ist auf dem PC passiert? Protokolle System, Anwendung und Setup lesen, nach Ebene, Quelle, Kennung und Zeit filtern, nach Art gruppiert – Bluescreens und Abstürze zuerst. Nur lesen.",
        Folder = "Systemprotokolle",
        ScrollWorkspace = true,
        GroupLevels = new() { ["Lesen"] = 0 },
        Templates = [new("leer", "Neue Auswertung", "Protokolle dieses PCs oder eine gespeicherte Datei", Ereignisse.Neu)],
        Ribbon =
        [
            ("Lesen", [
                new ProgramCmd("ev-einlesen", "Protokolle lesen", d => _ = EvEinlesen(d), Tip: "System, Anwendung und Setup dieses PCs – nur lesen") { NurPerson = true },
                new ProgramCmd("ev-datei", "Datei öffnen …", d => _ = EvDateiWaehlen(d), Tip: "Gespeicherte .evtx (Ereignisanzeige) oder .csv") { NurPerson = true },
            ]),
        ],
        PrimaryExport = "csv",
        MainStep = _ => "ev-einlesen", // T-0821k4
        Exports =
        [
            new("csv", "Gefilterte Einträge (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Ereignisse.Csv(Ereignisse.Gefiltert(EvBuch(d))), new System.Text.UTF8Encoding(true)))),
            new("evtx", "Protokoll-Kopie (EVTX, für die Ereignisanzeige)", ".evtx", (d, f) => EvEvtx(d, f)),
        ],
        SimpleExports = 1,
        KiActions = [EvKiErklaeren],
        KiCheck = (a, b) => Ereignisse.KiPruefen(Ereignisse.Lesen(a), Ereignisse.Lesen(b)),
        KiView = EvKiView,
        KiNurSicht = true, KiSichtExporte = ["csv"], // T-0821a Befund 7: Protokolltexte nur geschwärzt; die EVTX-Kopie (Rohdaten) exportiert nur die Person
        KiHint = "In „Systemprotokolle“ erklärst du mit „ereignis.erklaeren“ einen Eintrag: erklaerung (zwei bis vier Sätze in Alltagswörtern – was passiert ist, ob es schlimm ist, was man tun kann), dazu quelle und id, wenn nicht der gewählte Eintrag gemeint ist. "
               + "Keine Befehle zum Abtippen, keine Links. Du änderst keine Einträge und keinen Filter.",
        FirstStepStreifen = true, FirstStep = new("Protokolle lesen", "Trendo liest die Protokolle der letzten Tage und sortiert sie nach dem, was passiert ist. Es ändert nichts.", d => _ = EvEinlesen(d), d => EvBuch(d).Gelesen.Length == 0) { Befehl = "ev-einlesen" },
        Workspace = EvWorkspace, DataCheck = d => EvBuch(d),
        Properties = EvProperties,
        Status = d =>
        {
            var b = EvBuch(d); if (b.Gelesen.Length == 0) return "Noch nichts gelesen";
            return $"{b.Herkunft} · {Ereignisse.Gefiltert(b).Count:N0} von {b.Eintraege.Count:N0} Einträgen · gelesen {SysZeit.TextOf(b.Gelesen)}" + (EvEvtxHinweis is { } h ? " · EVTX-Kopie: " + h : "");
        },
        Help = "„Protokolle lesen“ holt die Einträge der letzten Tage aus System, Anwendung und Setup (Zeitraum rechts einstellbar). Trendo sortiert sie nach Art: Bluescreen, unerwartet ausgeschaltet, Programm abgestürzt, hängt, Dienst startete nicht, Datenträger, Update – das Wichtigste oben. "
             + "Oben filterst du nach Ebene (Kritisch, Fehler, Warnung, Information), Protokoll, Quelle, Ereignis-ID (mehrere mit Komma), Zeitraum und Text. Ein Klick auf einen Eintrag zeigt rechts den ganzen Text; die KI kann ihn in Alltagswörtern erklären. "
             + "„Datei öffnen …“ liest eine gespeicherte .evtx aus der Ereignisanzeige oder eine .csv. Zeiten stehen mit Zeitzone – so bleibt die doppelte Stunde bei der Zeitumstellung eindeutig. Trendo löscht und ändert keine Protokolle.",
    };

    // ---------------- Arbeitsfläche ----------------

    static IBrush EvFarbe(int ebene) => ebene switch { 1 => K4Bad, 2 => K4Bad, 3 => K4Warn, _ => Muted };

    Control EvWorkspace(ProgramDocument d)
    {
        var b = EvBuch(d);
        var root = new Grid { Name = "ev-work", [WorkSurface.KindProperty] = "Ereignisse nach Art gruppiert mit Filter und Detail (wie die Ereignisanzeige)", ColumnDefinitions = new ColumnDefinitions("3*,12,2*"), Margin = new Thickness(4, 0, 10, 4) };
        var links = new StackPanel { Spacing = Raster.A8 };
        links.Children.Add(EvFilterLeiste(d, b));

        IReadOnlyList<Ereignis> sicht;
        try { sicht = Ereignisse.Gefiltert(b); }
        catch (ArgumentException ex) { sicht = []; links.Children.Add(P(ex.Message, K4Bad, Schrift.Text)); }
        var gruppen = Ereignisse.Gruppen(sicht);
        var zahlen = new WrapPanel();
        zahlen.Children.Add(GeldKennzahl("ev-k-sicht", "Im Filter", $"{sicht.Count:N0} von {b.Eintraege.Count:N0}"));
        zahlen.Children.Add(GeldKennzahl("ev-k-blue", "Bluescreens", gruppen.FirstOrDefault(g => g.Id == "bluescreen")?.Eintraege.Count.ToString() ?? "0", gruppen.Any(g => g.Id == "bluescreen") ? K4Bad : null));
        zahlen.Children.Add(GeldKennzahl("ev-k-aus", "Unerwartet aus", gruppen.FirstOrDefault(g => g.Id == "aus")?.Eintraege.Count.ToString() ?? "0", gruppen.Any(g => g.Id == "aus") ? K4Bad : null));
        zahlen.Children.Add(GeldKennzahl("ev-k-absturz", "Abstürze", gruppen.FirstOrDefault(g => g.Id == "absturz")?.Eintraege.Count.ToString() ?? "0", gruppen.Any(g => g.Id == "absturz") ? K4Warn : null));
        links.Children.Add(zahlen);

        var liste = new StackPanel { Name = "ev-gruppen", Spacing = Raster.A8 };
        var gi = 0;
        foreach (var g in gruppen)
        {
            var gid = g.Id; var auf = _evOffen.Contains(d.Id + "|" + g.Id) || g.Rang <= 2;
            var kopf = new Button { Name = "ev-g-" + g.Id, Background = Brushes.Transparent, BorderThickness = new Thickness(0), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(0, 2),
                Content = new StackPanel { Children = {
                    new TextBlock { Text = $"{(auf ? "▾" : "▸")} {g.Titel} – {g.Eintraege.Count}×", Foreground = g.Rang <= 1 ? K4Bad : g.Rang <= 3 ? K4Warn : Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold },
                    new TextBlock { Text = g.Erklaerung, Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap } } } };
            AutomationProperties.SetName(kopf, $"{g.Titel}, {g.Eintraege.Count} Einträge, {(auf ? "aufgeklappt" : "zugeklappt")}");
            kopf.Click += (_, _) => { var k = d.Id + "|" + gid; if (!_evOffen.Remove(k)) _evOffen.Add(k); Show(EreignisKey); };
            liste.Children.Add(kopf);
            if (auf)
            {
                var ei = 0;
                foreach (var e in g.Eintraege.Take(30))
                {
                    var key = e.Schluessel; var on = _evSel.GetValueOrDefault(d.Id) == key;
                    var z = new Button { Name = $"ev-e-{gi}-{ei}", Background = on ? GeldWahl : Brushes.Transparent, BorderThickness = new Thickness(0), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(12, 2, 4, 2),
                        Content = new TextBlock { Text = $"{SysZeit.TextOf(e.Zeit)} · {Ereignisse.EbeneText(e.Ebene)} · {e.Quelle} ({e.Id}) · {Ereignisse.ProtokollText(e.Protokoll)}", Foreground = EvFarbe(e.Ebene) == Muted ? Text : EvFarbe(e.Ebene), FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis } };
                    AutomationProperties.SetName(z, $"{Ereignisse.EbeneText(e.Ebene)} {SysZeit.TextOf(e.Zeit)}, {e.Quelle}, Ereignis {e.Id}");
                    z.Click += (_, _) => { _evSel[d.Id] = key; Show(EreignisKey); };
                    liste.Children.Add(z); ei++;
                }
                if (g.Eintraege.Count > 30) liste.Children.Add(P($"… und {g.Eintraege.Count - 30} weitere – Filter enger stellen oder als CSV exportieren.", Muted));
            }
            gi++;
        }
        if (b.Gelesen.Length == 0) liste.Children.Add(P("Noch nichts gelesen – oben „Protokolle lesen“ oder „Datei öffnen …“.", Muted, Schrift.Text));
        else if (sicht.Count == 0) liste.Children.Add(P("Im Filter gibt es keine Einträge.", Muted, Schrift.Text));
        links.Children.Add(liste);
        root.Children.Add(GeldKarte(links, "ev-liste-karte"));
        var rk = GeldKarte(EvDetail(d, b), "ev-detail-karte"); Grid.SetColumn(rk, 2); root.Children.Add(rk);
        return root;
    }

    /// <summary>Filter-Chip wie die Reiter in „Speicher aufräumen“: gewählt mit goldenem Rand, nicht als goldene Fläche – die einzige goldene Fläche bleibt die Hauptaktion.</summary>
    ToggleButton EvChip(string name, string text, bool on)
    {
        var k = new ToggleButton { Name = name, Content = text, IsChecked = on, Padding = new Thickness(10, 3), Margin = new Thickness(0, 0, 6, 4), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(Raster.EckeKlein), Background = Brushes.Transparent, BorderBrush = GeldLinie, Foreground = Text };
        foreach (var z in new[] { "Checked", "CheckedPointerOver", "CheckedPressed" })
        {
            k.Resources["ToggleButtonBackground" + z] = GeldWahl; k.Resources["ToggleButtonBorderBrush" + z] = Accent; k.Resources["ToggleButtonForeground" + z] = Text;
        }
        return k;
    }

    Control EvFilterLeiste(ProgramDocument d, EreignisBuch b)
    {
        var f = b.Filter;
        var sp = new StackPanel { Name = "ev-filter", Spacing = 4 };
        var eb = new WrapPanel();
        foreach (var (n, t) in new[] { (1, "Kritisch"), (2, "Fehler"), (3, "Warnung"), (4, "Information") })
        {
            var x = n; var on = f.Ebenen.Contains(n);
            var k = EvChip("ev-ebene-" + n, t, on);
            AutomationProperties.SetName(k, "Ebene " + t); k.Click += (_, _) => ProgramRun(EreignisKey, () => EvEbene(d, x));
            eb.Children.Add(k);
        }
        foreach (var (name, text) in Ereignisse.Protokolle)
        {
            var p = name; var on = f.Protokolle.Contains(name, StringComparer.OrdinalIgnoreCase);
            var k = EvChip("ev-prot-" + name.ToLowerInvariant(), text, on);
            AutomationProperties.SetName(k, "Nur Protokoll " + text); ToolTip.SetTip(k, "Kein Protokoll gewählt = alle");
            k.Click += (_, _) => ProgramRun(EreignisKey, () => EvProtokoll(d, p));
            eb.Children.Add(k);
        }
        sp.Children.Add(eb);
        sp.Children.Add(new WrapPanel { Children = {
            GeldBeschriftet("Quelle enthält", GeldFeld(EreignisKey, "ev-f-quelle", f.Quelle, "Quelle enthält", x => EvFilter(d, ff => ff.Quelle = x.Trim()), 150)),
            GeldBeschriftet("Ereignis-ID", GeldFeld(EreignisKey, "ev-f-ids", f.Ids, "z. B. 41, 1001", x => EvFilter(d, ff => ff.Ids = x.Trim()), 120)),
            GeldBeschriftet("Von", GeldFeld(EreignisKey, "ev-f-von", f.Von.Length > 0 ? SysZeit.TextOf(f.Von) : "", "Von Datum", x => EvZeit(d, "von", x), 150)),
            GeldBeschriftet("Bis", GeldFeld(EreignisKey, "ev-f-bis", f.Bis.Length > 0 ? SysZeit.TextOf(f.Bis) : "", "Bis Datum", x => EvZeit(d, "bis", x), 150)),
            GeldBeschriftet("Text", GeldFeld(EreignisKey, "ev-f-text", f.Text, "Text im Eintrag", x => EvFilter(d, ff => ff.Text = x.Trim()), 150)) } });
        return sp;
    }

    Control EvDetail(ProgramDocument d, EreignisBuch b)
    {
        var sp = new StackPanel { Name = "ev-detail", Spacing = 4 };
        if (!_evSel.TryGetValue(d.Id, out var key) || b.Eintraege.FirstOrDefault(x => x.Schluessel == key) is not { } e)
        {
            sp.Children.Add(H("Eintrag", Schrift.Zwischentitel));
            sp.Children.Add(P("Wähle links einen Eintrag – hier stehen dann der ganze Text, was er bedeutet und die Erklärung der KI.", Muted, Schrift.Text));
            sp.Children.Add(P("Herkunft: " + (b.Herkunft.Length > 0 ? b.Herkunft : "–"), Muted));
            return sp;
        }
        var g = Ereignisse.Gruppe(e);
        sp.Children.Add(H($"{e.Quelle} – Ereignis {e.Id}", Schrift.Zwischentitel));
        sp.Children.Add(new TextBlock { Name = "ev-d-kopf", Text = $"{Ereignisse.EbeneText(e.Ebene)} · {SysZeit.TextOf(e.Zeit)} · {Ereignisse.ProtokollText(e.Protokoll)}" + (e.Aufgabe.Length > 0 ? " · " + e.Aufgabe : ""), Foreground = EvFarbe(e.Ebene) == Muted ? Text : EvFarbe(e.Ebene), FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(P(g.Titel + ": " + g.Erklaerung, Text, Schrift.Text));
        if (b.Erklaerungen.TryGetValue(e.Schluessel, out var ki)) { sp.Children.Add(P("Erklärung (KI)", Muted)); sp.Children.Add(new TextBlock { Name = "ev-d-ki", Text = ki, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap }); }
        sp.Children.Add(P("Text des Eintrags", Muted));
        sp.Children.Add(new SelectableTextBlock { Name = "ev-d-text", Text = e.Text.Length > 0 ? (e.Text.Length > 6000 ? e.Text[..6000] + " …" : e.Text) : "(ohne Text)", Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        var gleich = Ereignisse.Gefiltert(b).Count(x => x.Quelle == e.Quelle && x.Id == e.Id);
        sp.Children.Add(P($"Gleicher Eintrag im Filter: {gleich}×.", Muted));
        var nur = GeldKnopf("ev-d-gleiche", "Nur diese Art zeigen", () => ProgramRun(EreignisKey, () => EvFilter(d, f => { f.Quelle = e.Quelle; f.Ids = e.Id.ToString(System.Globalization.CultureInfo.InvariantCulture); })));
        sp.Children.Add(nur);
        return sp;
    }

    Control EvProperties(ProgramDocument d)
    {
        var b = EvBuch(d);
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Zeitraum", Schrift.Zwischentitel));
        sp.Children.Add(GeldBeschriftet("Letzte Tage lesen (1–365)", GeldFeld(EreignisKey, "ev-tage", b.Tage.ToString(System.Globalization.CultureInfo.InvariantCulture), "Letzte Tage lesen", x => EvTage(d, x), 80)));
        sp.Children.Add(P($"Je Protokoll höchstens {Ereignisse.Max:N0} neueste Einträge.", Muted));
        sp.Children.Add(GeldKnopf("ev-filter-weg", "Filter zurücksetzen", () => ProgramRun(EreignisKey, () => EvFilter(d, f => { f.Ebenen = [1, 2, 3]; f.Protokolle = []; f.Quelle = ""; f.Ids = ""; f.Von = ""; f.Bis = ""; f.Text = ""; }, "Filter zurückgesetzt"))));
        sp.Children.Add(H("Protokoll", Schrift.Zwischentitel));
        foreach (var z in b.Protokoll.TakeLast(8).Reverse()) sp.Children.Add(P(z, Muted));
        if (b.Protokoll.Count == 0) sp.Children.Add(P("Noch keine Einträge.", Muted));
        return sp;
    }
}
