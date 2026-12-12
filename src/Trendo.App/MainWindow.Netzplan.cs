using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Haus;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Geraete;
using Trendo.Core.Wissen;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0823a: Studio „Netzwerk planen“ (STUDIO-NETPLAN-01). Zeichnung mit Ports und Kabeln, Adressplan mit VLANs, Subnetz-Rechner, Prüfung mit PoE, Materialliste.
/// Vorbilder nur in der Arbeitsweise: Zeichenprogramme und Netz-Dokumentation. Reine Planung, kein Netzscan. Kern: <see cref="Netzplan"/> und <see cref="IpNetz"/>.</summary>
public partial class MainWindow
{
    public const string NetzplanKey = "netzplan-programm";
    public const string NetzplanStudio = "STUDIO-NETPLAN-01";
    public static readonly string[] NpModes = ["Plan", "Adressen", "Rechner", "Prüfung", "Material"];
    readonly Dictionary<string, int> _npMode = [];
    readonly Dictionary<string, string?> _npSel = [], _npVon = [];
    readonly Dictionary<string, (double, double, double)?> _npAnsicht = [];
    readonly Dictionary<string, (string Netz, int Praefix, string Bedarf)> _npRechner = [];

    private void InitNetzplan() => RegisterProgram(FachTabs, NpSpec(), "netzwerk planen", "netzplan", "subnetz", "vlan", "ip-adressen", "switch", "patchfeld", "poe", "netzwerkplan", "kabelplan", "lan", "ipv6");

    public static NpBuch NpBuchVon(ProgramDocument d) => Netzplan.Lesen(d.Data);
    public void NpSetMode(ProgramDocument d, int m) => _npMode[d.Id] = Math.Clamp(m, 0, NpModes.Length - 1);
    static void NpAendern(ProgramDocument d, string label, Action<NpBuch> tu) { var b = NpBuchVon(d); tu(b); GeldSetzen(d, label, Netzplan.Json(b)); }
    NpGeraet? NpGewaehlt(ProgramDocument d, NpBuch b) => b.Geraete.FirstOrDefault(g => g.Id == _npSel.GetValueOrDefault(d.Id));

    public void NpNeu(ProgramDocument d, string art) { NpAendern(d, art + " hinzugefügt", b => _npSel[d.Id] = Netzplan.NeuesGeraet(b, art).Id); _npVon.Remove(d.Id); NpSetMode(d, 0); _progMsg[NetzplanKey] = $"{art} hinzugefügt. Im Plan mit der Maus verschieben, Name und Ports stehen rechts."; }
    void NpVerbinden(ProgramDocument d)
    {
        var b = NpBuchVon(d); if (b.Geraete.Count < 2) throw new InvalidOperationException("Für ein Kabel braucht der Plan zwei Geräte.");
        var von = NpGewaehlt(d, b) ?? b.Geraete[0]; _npSel[d.Id] = _npVon[d.Id] = von.Id; NpSetMode(d, 0); _progMsg[NetzplanKey] = $"Kabel ab „{von.Name}“: Klick jetzt auf das zweite Gerät. Esc bricht ab.";
    }
    /// <summary>Klick im Plan: wählen oder – im Verbinden-Modus – das Kabel legen.</summary>
    public void NpKlick(ProgramDocument d, string? id)
    {
        if (_npVon.GetValueOrDefault(d.Id) is { } von)
        {
            if (id is null || id == von) return;
            _npVon.Remove(d.Id); NpAendern(d, "Kabel hinzugefügt", b => { var k = Netzplan.Verbinden(b, von, id); _progMsg[NetzplanKey] = $"Kabel gelegt: Port {k.VonPort} zu Port {k.NachPort}. Typ und Länge stehen rechts."; });
        }
        else _npSel[d.Id] = id;
    }
    void NpLoeschen(ProgramDocument d) { var b = NpBuchVon(d); if (NpGewaehlt(d, b) is not { } g) throw new InvalidOperationException("Wähle zuerst ein Gerät im Plan."); NpAendern(d, "Gerät gelöscht", x => Netzplan.Loeschen(x, g.Id)); _npSel.Remove(d.Id); _npVon.Remove(d.Id); _progMsg[NetzplanKey] = $"„{g.Name}“ und seine Kabel gelöscht. Strg+Z holt beides zurück."; }
    void NpNetzNeu(ProgramDocument d)
    {
        NpAendern(d, "Netz hinzugefügt", b =>
        {
            var n = 1; while (b.Netze.Any(x => x.Cidr.Length > 0 && Ueberlappt(x.Cidr, $"192.168.{n * 10}.0/24") || x.Vlan == n * 10)) if (++n > 25) throw new InvalidOperationException("Bitte das Netz selbst im Rechner planen, alle Vorschläge sind vergeben.");
            b.Netze.Add(new() { Id = BizJson.NewId("nn"), Name = "Netz " + (b.Netze.Count + 1), Vlan = n * 10, Cidr = $"192.168.{n * 10}.0/24", Gateway = $"192.168.{n * 10}.1", DhcpVon = $"192.168.{n * 10}.100", DhcpBis = $"192.168.{n * 10}.199" });
        });
        NpSetMode(d, 1);
        static bool Ueberlappt(string a, string z) { try { return IpNetz.Lesen(a).Ueberlappt(IpNetz.Lesen(z)); } catch (ArgumentException) { return false; /* ungültige Netze meldet die Prüfung */ } }
    }
    void NpPruefen(ProgramDocument d) { var f = Netzplan.Pruefen(NpBuchVon(d)); NpSetMode(d, 3); _progMsg[NetzplanKey] = f.Count == 0 ? "Keine Konflikte gefunden." : $"{GeraeteText.Anzahl(f.Count(x => x.Fehler), "Fehler", "Fehler")}, {GeraeteText.Anzahl(f.Count(x => !x.Fehler), "Hinweis", "Hinweise")}."; }

    public void NpImport(ProgramDocument d, string datei)
    {
        if (NurPersonSperre(NetzplanKey, "Geräteliste einlesen")) return;
        var b = NpBuchVon(d); var (n, h) = Netzplan.GeraeteLesen(b, GtTextDatei(datei, [".csv", ".txt"], 2_000_000));
        if (n > 0) GeldSetzen(d, "Geräteliste eingelesen", Netzplan.Json(b)); NpSetMode(d, 0); _progMsg[NetzplanKey] = HausImportText($"{GeraeteText.Anzahl(n, "Gerät", "Geräte")} übernommen.", h);
    }
    async Task NpImportWaehlen(ProgramDocument d)
    {
        if (NurPersonSperre(NetzplanKey, "Geräteliste einlesen")) return;
        if (await PickMediaFile("np-import", "Geräteliste (CSV)", ["*.csv", "*.txt"]) is { } f) ProgramRun(NetzplanKey, () => NpImport(d, f));
    }

    ProgramKiAction NpKiGeraete => new(new AssistAction("geraete.anlegen", "Geräte in den Plan setzen: art, anzahl (1 bis 20), optional name, ort und verbinden (ja: an Switch oder Router anschließen)", ["gerät", "geräte", "anlegen", "kamera", "access point", "switch", "anschließen", "plan"],
        [new AssistParam("art", "Router, Firewall, Switch, Patchfeld, Access Point, Server, NAS, PC, Drucker, Kamera, Telefon oder Sonstiges"), new AssistParam("anzahl", "1 bis 20", Required: false), new AssistParam("name", "Name der Geräte", Required: false), new AssistParam("ort", "Raum", Required: false), new AssistParam("verbinden", "ja oder nein", Required: false)]),
        (d, a) => { var b = NpBuchVon(d); var l = Netzplan.KiGeraete(b, a); GeldSetzen(d, "Geräte angelegt (KI)", Netzplan.Json(b)); _npSel[d.Id] = l[0].Id; NpSetMode(d, 0); _progMsg[NetzplanKey] = $"KI: {GeraeteText.Anzahl(l.Count, "Gerät", "Geräte")} in den Plan gesetzt."; },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ stehen die Geräte im Plan. Ein Rückgängig-Schritt nimmt sie zurück." };

    public static string? NpKiCheck(JsonObject vorher, JsonObject nachher) => Netzplan.KiPruefen(Netzplan.Lesen(vorher), Netzplan.Lesen(nachher));

    ProgramSpec NpSpec() => new(NetzplanKey, NetzplanStudio, "Netzwerk planen")
    {
        Sentence = "Geräte, Kabel und Ports zeichnen, Adressen und VLANs verteilen und Konflikte, PoE und Kabellängen prüfen.",
        Folder = "Netzplan", FillHeight = true, GroupLevels = new() { ["Plan"] = 0, ["Gerät"] = 0, ["Ansicht"] = 0 },
        Templates = [new("leer", "Mein Netz", "Mit dem Router beginnen", Netzplan.Neu), new("beispiel", "Beispiel: Haus mit Büro", "Neun Geräte, drei VLANs, PoE-Switch", Netzplan.Beispiel)],
        Ribbon =
        [
            ("Plan", [new ProgramCmd("np-verbinden", "Verbinden", NpVerbinden, Primary: true, Tip: "Gerät wählen, dann das zweite anklicken") { NoKi = true }, new ProgramCmd("np-netz", "Netz hinzufügen", NpNetzNeu) { NoKi = true }, new ProgramCmd("np-pruefen", "Plan prüfen", NpPruefen) { NoKi = true },
                new ProgramCmd("np-ordnen", "Anordnen", d => { NpAendern(d, "Plan angeordnet", Netzplan.Ordnen); _npAnsicht.Remove(d.Id); NpSetMode(d, 0); }) { NoKi = true }, new ProgramCmd("np-import", "Geräteliste einlesen …", d => _ = NpImportWaehlen(d), Tip: "CSV mit Name, Art, Ort, IPv4 … oder NetBox-Export") { NurPerson = true }, new ProgramCmd("np-del", "Gerät löschen", NpLoeschen, Level: 1) { NoKi = true }]),
            ("Gerät", [.. Netzplan.Arten.Select(a => new ProgramCmd("np-neu-" + a.Name.ToLowerInvariant().Replace(' ', '-'), a.Name, d => NpNeu(d, a.Name), Tip: a.Name + " in den Plan setzen", Level: a.Name is "Firewall" or "Patchfeld" or "Server" or "Telefon" or "Sonstiges" ? 1 : 0) { NoKi = true })]),
            ("Ansicht", [.. NpModes.Select((m, i) => new ProgramCmd("np-v-" + i, m, d => NpSetMode(d, i)) { NoKi = true })]),
        ],
        MainStep = d => NpBuchVon(d) is var b && b.Geraete.Count == 0 ? "np-neu-router" : b.Geraete.Count == 1 ? "np-neu-switch" : b.Kabel.Count == 0 ? "np-verbinden" : b.Netze.Count == 0 ? "np-netz" : "np-pruefen",
        Exports =
        [
            new("pdf", "Netzplan mit Listen (PDF)", ".pdf", (d, f) => RzAtomic(f, t => Netzplan.Pdf(NpBuchVon(d), t))),
            new("svg", "Zeichnung (SVG)", ".svg", (d, f) => RzAtomic(f, t => File.WriteAllText(t, TimelineKit.ToSvg(Netzplan.Szene(NpBuchVon(d), true), "Netzplan"), new System.Text.UTF8Encoding(false)))),
            new("geraete", "Geräteliste (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Netzplan.GeraeteCsvText(NpBuchVon(d)), new System.Text.UTF8Encoding(true)))),
            new("material", "Materialliste (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Netzplan.MaterialCsv(NpBuchVon(d)), new System.Text.UTF8Encoding(true)))),
        ],
        SimpleExports = 2, SimplePrefer = ["np-verbinden", "np-netz", "np-pruefen", "np-neu-router", "np-neu-switch"],
        KiActions = [NpKiGeraete], KiCheck = NpKiCheck, KiLocked = [.. Netzplan.Neu().Select(x => x.Key)],
        KiView = o => Netzplan.Json(Netzplan.KiSicht(Netzplan.Lesen(o))), KiNurSicht = true, KiSichtExporte = ["material"],
        KiHint = "In „Netzwerk planen“ setzt du mit „geraete.anlegen“ neue Geräte in den Plan: art, anzahl, optional name, ort, verbinden (ja). Mehrere gleiche Geräte sind EIN Schritt mit anzahl; name nur, wenn er im Auftrag steht. Vorhandene Geräte, Adressen und Netze änderst du nicht. „geraete.anlegen“ ist der einzige Schritt: kein „dokument.setzen“ davor oder danach.",
        FirstStep = new("Mit dem Router beginnen", "Danach Switch, WLAN und Geräte dazusetzen und verbinden. Trendo plant nur und sucht nichts in deinem Netz.", d => NpNeu(d, "Router"), d => NpBuchVon(d) is { Geraete.Count: 0, Netze.Count: 0 }) { Befehl = "np-neu-router" },
        Workspace = NpWorkspace, DataCheck = d => NpBuchVon(d), Properties = NpProperties,
        Status = d => { var b = NpBuchVon(d); return $"{GeraeteText.Anzahl(b.Geraete.Count, "Gerät", "Geräte")} · {GeraeteText.Anzahl(b.Kabel.Count, "Verbindung", "Verbindungen")} · {GeraeteText.Anzahl(b.Netze.Count, "Netz", "Netze")} · {GeraeteText.Anzahl(Netzplan.Pruefen(b).Count(x => x.Fehler), "Fehler", "Fehler")}"; },
        Help = "Geräte über das Menü „Gerät“ einsetzen und im Plan verschieben. „Verbinden“ und dann das zweite Gerät anklicken legt ein Kabel an den nächsten freien Port. Im Plan: Mausrad zoomt, N und P wechseln das Gerät, Pfeile schieben, Entf löscht, 0 zeigt alles. Portnummern erscheinen beim Vergrößern und stehen immer rechts in der Liste. "
             + "„Adressen“ hält VLANs, Gateway und DHCP. „Rechner“ teilt IPv4- und IPv6-Netze. „Prüfung“ meldet doppelte Adressen, überschneidende Netze, belegte Ports, zu lange Kabel und zu wenig PoE. Feste Elektroinstallation macht eine Elektrofachkraft.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control NpWorkspace(ProgramDocument d)
    {
        var b = NpBuchVon(d); var mode = _npMode.GetValueOrDefault(d.Id);
        Control body = mode switch { 1 => NpAdressen(d, b), 2 => NpRechner(d), 3 => NpPruefung(d, b), 4 => NpMaterialView(d, b), _ => NpPlan(d, b) };
        var g = WorkSurface.Mark(GtRahmen("np-work", NetzplanKey, "np", GtAnsichten(NetzplanKey, "np", NpModes, mode, i => NpSetMode(d, i)), body), "Zeichenfläche mit Geräten, Ports und Kabeln, Adressplan und Prüfung (wie draw.io und NetBox)");
        BueroFileDrop(g, NetzplanKey, f => Path.GetExtension(f).ToLowerInvariant() is ".csv" or ".txt", "Geräteliste (CSV)", (doc, files) => ProgramRun(NetzplanKey, () => { foreach (var f in files) NpImport(doc, f); }));
        return g;
    }

    Control NpPlan(ProgramDocument d, NpBuch b)
    {
        var c = new NetzplanCanvas(b) { Name = "np-plan", Gewaehlt = _npSel.GetValueOrDefault(d.Id), VerbindenVon = _npVon.GetValueOrDefault(d.Id), Ansicht = _npAnsicht.GetValueOrDefault(d.Id) };
        AutomationProperties.SetName(c, $"Netzplan mit {GeraeteText.Anzahl(b.Geraete.Count, "Gerät", "Geräten")}. N und P wechseln das Gerät, Pfeiltasten verschieben es." + (NpGewaehlt(d, b) is { } an ? $" Gewählt: {an.Name}, {an.Art}{(an.Ip.Length > 0 ? ", " + an.Ip : "")}." : ""));
        // Nach jeder Änderung baut die Seite neu auf: Tastatur bleibt im Plan
        void Fokus() => UiThread.Post(() => this.GetVisualDescendants().OfType<NetzplanCanvas>().FirstOrDefault()?.Focus());
        var hinweis = new Border { Name = "np-groesse-hinweis", IsVisible = false, Background = TileBg, CornerRadius = new CornerRadius(Raster.Ecke), Padding = new Thickness(Raster.A8, Raster.A4), Margin = new Thickness(Raster.A8), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Child = HausText("Der Plan ist größer als die Fläche. Ziehen zeigt den Rest, „Anordnen“ rückt ihn zusammen.") };
        void Hinweis() => hinweis.IsVisible = c.ZuGross; c.SizeChanged += (_, _) => Hinweis();
        c.AnsichtNeu = v => { _npAnsicht[d.Id] = v; Hinweis(); }; c.Geklickt = id => { ProgramRun(NetzplanKey, () => NpKlick(d, id)); Fokus(); };
        c.Verschoben = (id, x, y) => { ProgramRun(NetzplanKey, () => NpAendern(d, "Gerät verschoben", q => { var g = q.Geraete.First(z => z.Id == id); (g.X, g.Y) = (x, y); })); Fokus(); };
        c.Loeschen = () => { ProgramRun(NetzplanKey, () => NpLoeschen(d)); Fokus(); }; c.Abbrechen = () => { _npVon.Remove(d.Id); _progMsg[NetzplanKey] = "Kein Kabel gelegt."; Show(NetzplanKey); Fokus(); };
        var zoom = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(Raster.A8), Children = { GeldKnopf("np-kleiner", "Kleiner", () => c.Zoom(1 / 1.2)), GeldKnopf("np-groesser", "Größer", () => c.Zoom(1.2)), GeldKnopf("np-alles", "Alles zeigen", c.Einpassen) } };
        var flaeche = new Border { CornerRadius = new CornerRadius(Raster.Ecke), ClipToBounds = true, BorderBrush = GeldLinie, BorderThickness = new Thickness(1), Child = new Grid { Children = { c, hinweis, zoom } } };
        var rechts = GeldKarte(HausRollen(NpGewaehlt(d, b) is { } g ? NpDetail(d, b, g) : P(b.Geraete.Count == 0 ? "Setz über das Menü „Gerät“ das erste Gerät in den Plan." : "Klick auf ein Gerät zeigt Ports, Adresse und Kabel.", Muted)), "np-detail-karte");
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,310") }; Grid.SetColumn(rechts, 2); grid.Children.Add(flaeche); grid.Children.Add(rechts); return grid;
    }

    Control NpDetail(ProgramDocument d, NpBuch b, NpGeraet g)
    {
        var id = g.Id; void A(string l, Action<NpBuch, NpGeraet> tu) => NpAendern(d, l, x => tu(x, x.Geraete.First(q => q.Id == id)));
        string Ip(string v, bool v6) { v = v.Trim(); return v.Length == 0 || IpNetz.Adresse(v, out var s, out _) && s == v6 ? v : throw new ArgumentException(v6 ? "Bitte eine IPv6-Adresse wie fd12::10." : "Bitte eine IPv4-Adresse wie 192.168.10.20."); }
        var sp = new StackPanel { Name = "np-detail", Spacing = Raster.A4 };
        sp.Children.Add(new WrapPanel { Children = {
            HausFeld(NetzplanKey, "np-g-name", "Name", g.Name, v => A("Gerät umbenannt", (_, q) => q.Name = GeraeteRechte.Einzeilig(v, 60) is { Length: > 0 } n ? n : throw new ArgumentException("Der Name fehlt.")), 250),
            HausWahl(NetzplanKey, "np-g-art", "Art", Netzplan.Arten.Select(a => a.Name).ToArray(), Array.FindIndex(Netzplan.Arten, a => a.Name == g.Art), i => A("Art", (_, q) => q.Art = Netzplan.Arten[i].Name), 130), HausFeld(NetzplanKey, "np-g-ort", "Raum", g.Ort, v => A("Raum", (_, q) => q.Ort = GeraeteRechte.Einzeilig(v, 60)), 108),
            HausFeld(NetzplanKey, "np-g-ip", "IPv4-Adresse", g.Ip, v => A("Adresse", (_, q) => q.Ip = Ip(v, false)), 130) } });
        if (b.Netze.Where(n => n.Cidr.Length > 0).ToList() is { Count: > 0 } netze) ((WrapPanel)sp.Children[0]).Children.Add(HausWahl(NetzplanKey, "np-g-frei", "Freie Adresse aus", netze.Select(n => n.Name).ToArray(), -1, i => A("Freie Adresse", (x, q) => { q.Ip = ""; q.Ip = Netzplan.FreieIp(x, x.Netze.First(n => n.Id == netze[i].Id)); }), 108));
        sp.Children.Add(new WrapPanel { Children = {
            HausFeld(NetzplanKey, "np-g-ip6", "IPv6-Adresse", g.Ip6, v => A("Adresse", (_, q) => q.Ip6 = Ip(v, true)), 250),
            HausFeld(NetzplanKey, "np-g-ports", "Ports", g.Ports.ToString(CultureInfo.InvariantCulture), v => A("Ports", (_, q) => q.Ports = HausZahl.Ganz(v, "Ports", 1, 512)), 55), HausWahl(NetzplanKey, "np-g-poe", "Braucht PoE", Enumerable.Range(0, 9).Select(Netzplan.PoeText).ToArray(), g.PoeKlasse, i => A("PoE", (_, q) => q.PoeKlasse = i), 183),
            HausFeld(NetzplanKey, "np-g-budget", "Liefert PoE, Watt", HausZahl.Feld(g.PoeBudget), v => A("PoE-Budget", (_, q) => q.PoeBudget = HausZahl.Lesen(v, "PoE-Budget", 0, 5000)), 110) } });
        if (g.PoeBudget > 0) ((WrapPanel)sp.Children[1]).Children.Add(HausWahl(NetzplanKey, "np-g-bis", "je Port bis", Enumerable.Range(1, 8).Select(k => "Klasse " + k).ToArray(), g.PoeBis - 1, i => A("PoE je Port", (_, q) => q.PoeBis = i + 1), 110));
        var kabel = b.Kabel.Where(k => k.Von == id || k.Nach == id).ToList(); sp.Children.Add(H(GeraeteText.Anzahl(kabel.Count, "Verbindung", "Verbindungen"), Schrift.Zwischentitel));
        for (var i = 0; i < kabel.Count; i++)
        {
            var k = kabel[i]; var von = k.Von == id; var andere = b.Geraete.First(x => x.Id == (von ? k.Nach : k.Von)); void K(string l, Action<NpKabel> tu) => NpAendern(d, l, x => tu(x.Kabel.First(q => q.Id == k.Id)));
            sp.Children.Add(HausText($"{andere.Name}" + (k.Typ == "WLAN" ? " über WLAN" : $", dort Port {(von ? k.NachPort : k.VonPort)}")));
            sp.Children.Add(new WrapPanel { Children = {
                HausFeld(NetzplanKey, "np-k-port-" + i, "Port", (von ? k.VonPort : k.NachPort).ToString(CultureInfo.InvariantCulture), v => K("Port", q => { var p = HausZahl.Ganz(v, "Port", 1, g.Ports); if (von) q.VonPort = p; else q.NachPort = p; }), 42), HausWahl(NetzplanKey, "np-k-typ-" + i, "Kabel", Netzplan.Kabeltypen, Array.IndexOf(Netzplan.Kabeltypen, k.Typ), n => K("Kabeltyp", q => q.Typ = Netzplan.Kabeltypen[n]), 105),
                HausFeld(NetzplanKey, "np-k-meter-" + i, "Meter", HausZahl.Feld(k.Meter), v => K("Kabellänge", q => q.Meter = HausZahl.Lesen(v, "Länge", 0, 100000)), 55), GeldKnopf("np-k-weg-" + i, "Kabel entfernen", () => ProgramRun(NetzplanKey, () => NpAendern(d, "Kabel entfernt", x => x.Kabel.RemoveAll(q => q.Id == k.Id)))) } });
        }
        sp.Children.Add(new WrapPanel { Margin = new Thickness(0, Raster.A8, 0, 0), Children = { GeldKnopf("np-g-verbinden", "Verbinden", () => ProgramRun(NetzplanKey, () => NpVerbinden(d))), GeldKnopf("np-g-weg", "Gerät löschen", () => ProgramRun(NetzplanKey, () => NpLoeschen(d))) } });
        return sp;
    }

    Control NpAdressen(ProgramDocument d, NpBuch b)
    {
        var sp = new StackPanel { Name = "np-netze", Spacing = Raster.A12 }; if (b.Netze.Count == 0) sp.Children.Add(P("Noch kein Netz. „Netz hinzufügen“ schlägt eines vor.", Muted)); var i = 0;
        foreach (var n in b.Netze)
        {
            var id = n.Id; var nr = i++; void N(string l, Action<NpNetz> tu) => NpAendern(d, l, x => tu(x.Netze.First(q => q.Id == id))); static string Z(string v) => GeraeteRechte.Einzeilig(v, 60); static string Netz(string v, bool v6) { if (v.Trim().Length == 0) return ""; var x = IpNetz.Lesen(v); return x.V6 == v6 ? x.ToString() : throw new ArgumentException(v6 ? "Hier gehört ein IPv6-Netz hin." : "Hier gehört ein IPv4-Netz hin."); }
            sp.Children.Add(new WrapPanel { Children = {
                HausFeld(NetzplanKey, "np-n-name-" + nr, "Netz", n.Name, v => N("Netz umbenannt", q => q.Name = Z(v)), 120), HausFeld(NetzplanKey, "np-n-vlan-" + nr, "VLAN", n.Vlan > 0 ? n.Vlan.ToString(CultureInfo.InvariantCulture) : "", v => N("VLAN", q => q.Vlan = v.Trim().Length == 0 ? 0 : HausZahl.Ganz(v, "VLAN", 1, 4094)), 60),
                HausFeld(NetzplanKey, "np-n-cidr-" + nr, "IPv4-Netz", n.Cidr, v => N("IPv4-Netz", q => q.Cidr = Netz(v, false)), 140), HausFeld(NetzplanKey, "np-n-gw-" + nr, "Gateway", n.Gateway, v => N("Gateway", q => q.Gateway = Z(v)), 120), HausFeld(NetzplanKey, "np-n-von-" + nr, "DHCP von", n.DhcpVon, v => N("DHCP", q => q.DhcpVon = Z(v)), 120), HausFeld(NetzplanKey, "np-n-bis-" + nr, "DHCP bis", n.DhcpBis, v => N("DHCP", q => q.DhcpBis = Z(v)), 120),
                HausFeld(NetzplanKey, "np-n-cidr6-" + nr, "IPv6-Netz", n.Cidr6, v => N("IPv6-Netz", q => q.Cidr6 = Netz(v, true)), 200), HausZeilenKnopf("np-n-weg-" + nr, "Entfernen", () => ProgramRun(NetzplanKey, () => NpAendern(d, "Netz entfernt", x => x.Netze.RemoveAll(q => q.Id == id)))) } });
        }
        sp.Children.Add(GeldKnopf("np-n-plus", "Netz hinzufügen", () => ProgramRun(NetzplanKey, () => NpNetzNeu(d))));
        foreach (var f in Netzplan.Pruefen(b).Where(x => x.Fehler && b.Netze.Any(n => n.Id == x.ZielId))) sp.Children.Add(GtZeile("np-n-fehler", f.Text, false));
        var mit = b.Geraete.Where(g => g.Ip.Length + g.Ip6.Length > 0).OrderBy(g => IpNetz.Adresse(g.Ip, out _, out var a) ? a : UInt128.MaxValue).ToList();
        if (mit.Count > 0) { sp.Children.Add(H("Vergebene Adressen", Schrift.Zwischentitel)); sp.Children.Add(HausTabelle("np-adressen", "1.2*,1.6*,1.6*,1.2*", "llll", ["IPv4", "IPv6", "Gerät", "Netz"], mit.Select(g => new[] { g.Ip, g.Ip6, g.Name, (Netzplan.NetzVon(b, g.Ip) ?? Netzplan.NetzVon(b, g.Ip6))?.Name ?? "keines" }))); }
        return GeldKarte(HausRollen(sp), "np-netze-karte");
    }

    Control NpRechner(ProgramDocument d)
    {
        var r = _npRechner.GetValueOrDefault(d.Id, ("192.168.10.0/24", 26, "Büro 50; Gäste 25; Kameras 10")); var sp = new StackPanel { Name = "np-rechner", Spacing = Raster.A12 };
        void S((string, int, string) neu) => _npRechner[d.Id] = neu;
        sp.Children.Add(new WrapPanel { Children = { HausFeld(NetzplanKey, "np-r-netz", "Netz (IPv4 oder IPv6)", r.Item1, v => { var n = IpNetz.Lesen(v); S((n.ToString(), Math.Min(n.Bits, n.Praefix + 2), r.Item3)); }, 230), HausFeld(NetzplanKey, "np-r-praefix", "Teilen in /", r.Item2.ToString(CultureInfo.InvariantCulture), v => S((r.Item1, HausZahl.Ganz(v, "Präfix", 0, 128), r.Item3)), 80), HausFeld(NetzplanKey, "np-r-bedarf", "Oder nach Bedarf: Name und Geräte", r.Item3, v => S((r.Item1, r.Item2, GeraeteRechte.Einzeilig(v, 500))), 360) } });
        var netz = IpNetz.Lesen(r.Item1); string T(UInt128 x) => IpNetz.Text(x, netz.V6);
        sp.Children.Add(HausTabelle("np-r-info", "1.6*,1.3*,1.6*,1.6*,*,1.6*", "llllrl", ["Netz", "Maske", "Erste Adresse", "Letzte Adresse", "Nutzbar", "Bereich"], [[netz.ToString(), netz.Maske, T(netz.Erste), T(netz.Letzte), IpNetz.Zahl(netz.Nutzbar), netz.Bereich]]));
        void Teil(string titel, Action tu) { sp.Children.Add(H(titel, Schrift.Zwischentitel)); try { tu(); } catch (ArgumentException e) { sp.Children.Add(GtZeile("np-r-fehler", e.Message, false)); } }
        Teil("Gleich große Teile", () => { var (teile, gesamt) = netz.Teilen(r.Item2, 64); sp.Children.Add(HausTabelle("np-r-teile", "1.6*,1.6*,1.6*,*", "lllr", ["Netz", "Erste Adresse", "Letzte Adresse", "Nutzbar"], teile.Select(t => new[] { t.ToString(), T(t.Erste), T(t.Letzte), IpNetz.Zahl(t.Nutzbar) }))); if (gesamt > (UInt128)teile.Count) sp.Children.Add(P($"Gezeigt sind {teile.Count} von {IpNetz.Zahl(gesamt)} Netzen.", Muted)); });
        if (r.Item3.Length > 0) Teil("Nach Bedarf, größtes zuerst", () =>
        {
            var bedarf = r.Item3.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x => Regex.Match(x, @"^(.+?)[ :]+([0-9]{1,7})\z") is { Success: true } m ? (m.Groups[1].Value, int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture)) : throw new ArgumentException($"„{x}“: bitte Name und Anzahl schreiben, getrennt mit Semikolon.")).ToList();
            var l = netz.NachGeraeten(bedarf, true); sp.Children.Add(P("Der Router braucht in jedem Netz eine eigene Adresse und ist eingerechnet.", Muted)); sp.Children.Add(HausTabelle("np-r-plan", "1.4*,*,1.1*,1.6*,1.6*,1.6*,*", "lrrlllr", ["Name", "Geräte", "mit Router", "Netz", "Erste Adresse", "Letzte Adresse", "Nutzbar"], l.Select(x => new[] { x.Name, x.Geraete.ToString(CultureInfo.InvariantCulture), (x.Geraete + 1).ToString(CultureInfo.InvariantCulture), x.Netz.ToString(), T(x.Netz.Erste), T(x.Netz.Letzte), IpNetz.Zahl(x.Netz.Nutzbar) })));
            sp.Children.Add(new WrapPanel { Children = { GeldKnopf("np-r-uebernehmen", "In den Adressplan übernehmen", () => ProgramRun(NetzplanKey, () => { NpAendern(d, "Netze übernommen", b => b.Netze.AddRange(l.Select(x => new NpNetz { Id = BizJson.NewId("nn"), Name = x.Name, Cidr = netz.V6 ? "" : x.Netz.ToString(), Cidr6 = netz.V6 ? x.Netz.ToString() : "", Gateway = netz.V6 ? "" : T(x.Netz.Erste) }))); NpSetMode(d, 1); _progMsg[NetzplanKey] = $"{GeraeteText.Anzahl(l.Count, "Netz", "Netze")} übernommen. VLAN-Nummern trägst du selbst ein."; })) } });
        });
        return GeldKarte(HausRollen(sp), "np-rechner-karte");
    }

    Control NpPruefung(ProgramDocument d, NpBuch b)
    {
        var sp = new StackPanel { Name = "np-befunde", Spacing = Raster.A4 }; var l = Netzplan.Pruefen(b); var i = 0;
        if (l.Count == 0) sp.Children.Add(GtZeile("np-ok", b.Geraete.Count == 0 ? "Noch nichts zu prüfen." : "Keine Konflikte gefunden.", b.Geraete.Count == 0 ? null : true));
        foreach (var f in l)
        {
            var nr = i++; var z = GtZeile("np-befund-" + nr, (f.Fehler ? "Fehler: " : "Hinweis: ") + f.Text, f.Fehler ? false : null);
            if (b.Geraete.All(g => g.Id != f.ZielId)) { sp.Children.Add(z); continue; }
            var zeigen = GeldKnopf("np-zeigen-" + nr, "Im Plan zeigen", () => { _npSel[d.Id] = f.ZielId; NpSetMode(d, 0); Show(NetzplanKey); }); DockPanel.SetDock(zeigen, Avalonia.Controls.Dock.Right); sp.Children.Add(new DockPanel { Children = { zeigen, z } });
        }
        if (Netzplan.Poe(b) is { Count: > 0 } poe) { sp.Children.Add(H("Strom über Netzwerkkabel (PoE)", Schrift.Zwischentitel)); sp.Children.Add(HausTabelle("np-poe", "2*,*,*,*,*", "lrrrr", ["Switch", "Geräte", "gebraucht W", "vorhanden W", "frei W"], poe.Select(p => new[] { p.Quelle.Name, p.Verbraucher.ToString(CultureInfo.InvariantCulture), HausZahl.Text(p.Bedarf), HausZahl.Text(p.Quelle.PoeBudget), HausZahl.Text(p.Quelle.PoeBudget - p.Bedarf) }))); }
        sp.Children.Add(H("Regeln und Quellen", Schrift.Zwischentitel)); sp.Children.Add(HausQuellen("np-quellen", Netzplan.Quellen));
        return GeldKarte(HausRollen(sp), "np-pruefung-karte");
    }

    Control NpMaterialView(ProgramDocument d, NpBuch b)
    {
        var sp = new StackPanel { Name = "np-material", Spacing = Raster.A12 }; sp.Children.Add(HausFeld(NetzplanKey, "np-reserve", "Kabelreserve in %", HausZahl.Feld(b.Reserve), v => NpAendern(d, "Reserve", x => x.Reserve = HausZahl.Lesen(v, "Reserve", 0, 100)), 110));
        if (b.Geraete.Count == 0) sp.Children.Add(P("Die Liste entsteht aus dem Plan.", Muted)); else sp.Children.Add(HausTabelle("np-liste", "2*,*,*,2*", "lrrl", ["Was", "Anzahl", "Meter", "Hinweis"], Netzplan.Material(b).Select(m => new[] { m.Art, m.Anzahl.ToString(CultureInfo.InvariantCulture), m.Meter > 0 ? HausZahl.Text(m.Meter) : "", m.Hinweis })));
        return GeldKarte(HausRollen(sp), "np-material-karte");
    }

    Control NpProperties(ProgramDocument d)
    {
        var b = NpBuchVon(d); return new StackPanel { Spacing = Raster.A8, Children = { HausFeld(NetzplanKey, "np-titel", "Titel im Plan", b.Titel, v => NpAendern(d, "Titel", x => x.Titel = GeraeteRechte.Einzeilig(v, 100)), 200), P("Goldgelbe Linie: Glasfaser. Graue Linie: Kupferkabel. Blau gestrichelt: WLAN.", Muted) } };
    }
}
