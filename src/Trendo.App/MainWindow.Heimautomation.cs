using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Haus;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Geraete;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0823a: Studio „Heimautomation“ (STUDIO-SMARTHOME-01). Räume mit Geräten, Abläufe „Wenn, Und, Dann“, Probelauf über einen Tag, eigenes Home Assistant oder MQTT.
/// Vorbilder nur in der Arbeitsweise: Home Assistant und openHAB. Schalten geht nur durch die Person mit Vorschau und Ja; der Zugang bleibt im Speicher. Kern: <see cref="Heimautomation"/>.</summary>
public partial class MainWindow
{
    public const string HeimKey = "heimautomation-programm";
    public const string HeimStudio = "STUDIO-SMARTHOME-01";
    public static readonly string[] HsModes = ["Räume", "Abläufe", "Probelauf", "Verbindung"];
    readonly Dictionary<string, int> _hsMode = [];
    readonly Dictionary<string, string> _hsSel = [], _hsAblauf = [];
    /// <summary>Zugangsschlüssel oder Passwort je Dokument, nur im Speicher und nur für das Ziel, für das es eingetippt wurde.</summary>
    readonly Dictionary<string, (string Ziel, string Geheim)> _hsGeheim = [];
    /// <summary>Tests: Ersatz für die Verbindung. Ohne Ersatz geht im abgeschotteten Modus nichts ins Netz.</summary>
    public static IHeimNetz? HeimNetzOverride { get; set; }
    IHeimNetz? HsNetz => HeimNetzOverride ?? (_opt.Isolated ? null : new HeimNetz());

    private void InitHeimautomation() => RegisterProgram(FachTabs, HsSpec(), "heimautomation", "smart home", "smarthome", "home assistant", "openhab", "mqtt", "licht schalten", "rollladen", "automation", "hausautomation");

    public static HsBuch HsBuchVon(ProgramDocument d) => Heimautomation.Lesen(d.Data);
    public void HsSetMode(ProgramDocument d, int m) => _hsMode[d.Id] = Math.Clamp(m, 0, HsModes.Length - 1);
    static void HsAendern(ProgramDocument d, string label, Action<HsBuch> tu) { var b = HsBuchVon(d); tu(b); GeldSetzen(d, label, Heimautomation.Json(b)); }
    HsGeraet? HsGewaehlt(ProgramDocument d, HsBuch b) => b.Geraete.FirstOrDefault(g => g.Id == _hsSel.GetValueOrDefault(d.Id)) ?? b.Geraete.FirstOrDefault();
    HsAblauf? HsAblaufVon(ProgramDocument d, HsBuch b) => b.Ablaeufe.FirstOrDefault(a => a.Id == _hsAblauf.GetValueOrDefault(d.Id)) ?? b.Ablaeufe.FirstOrDefault();
    static string HsZielText(HsBuch b) => $"{b.Verbindung}|{b.Adresse.Trim()}|{b.Benutzer}";
    string HsGeheim(ProgramDocument d, HsBuch b) => _hsGeheim.TryGetValue(d.Id, out var g) && g.Ziel == HsZielText(b) ? g.Geheim : "";

    void HsNeuesGeraet(ProgramDocument d) { HsAendern(d, "Gerät angelegt", b => _hsSel[d.Id] = Heimautomation.NeuesGeraet(b, "light", "", (HsGewaehlt(d, b)?.Raum is { Length: > 0 } r ? b.Raeume.FirstOrDefault(x => x.Id == r) : null)?.Id ?? (b.Raeume.FirstOrDefault() ?? Heimautomation.NeuerRaum(b, "Wohnzimmer")).Id).Id); HsSetMode(d, 0); _progMsg[HeimKey] = "Gerät angelegt. Name, Art und Raum stehen rechts."; }
    void HsNeuerAblauf(ProgramDocument d)
    {
        HsAendern(d, "Ablauf angelegt", b => { var g = b.Geraete.FirstOrDefault(x => Heimautomation.Schaltbar.Contains(x.Bereich) && x.Bereich != "lock") ?? throw new InvalidOperationException("Für einen Ablauf braucht es zuerst ein Gerät, das sich schalten lässt."); var n = 1; while (b.Ablaeufe.Any(x => x.Name == "Ablauf " + n)) n++;
            var a = new HsAblauf { Id = BizJson.NewId("ab"), Name = "Ablauf " + n, Wenn = [new() { Id = BizJson.NewId("hb"), Art = "zeit", Zeit = "18:00" }], Dann = [new() { Id = BizJson.NewId("hb"), Art = "schalten", Entity = g.Entity, Wert = "ein" }] }; b.Ablaeufe.Add(a); _hsAblauf[d.Id] = a.Id; });
        HsSetMode(d, 1); _progMsg[HeimKey] = "Ablauf angelegt. Er läuft nur im Probelauf, bis du ihn in Home Assistant übernimmst.";
    }
    void HsProbe(ProgramDocument d) { var p = HeimProbelauf.Laufen(HsBuchVon(d)); HsSetMode(d, 2); _progMsg[HeimKey] = $"Probelauf fertig: {GeraeteText.Anzahl(p.Schritte.Count(s => s.Art == "start"), "Start", "Starts")}, {GeraeteText.Anzahl(p.Schritte.Count(s => s.Art == "aktion"), "Aktion", "Aktionen")}. Es wurde kein Gerät geschaltet."; }

    // ---------------- Verbindung: lesen und schalten ----------------

    const string HsKeinNetz = "Im abgeschotteten Modus verbindet sich Trendo mit keinem Gerät.";

    public Task HsLesen(ProgramDocument d)
    {
        if (NurPersonSperre(HeimKey, "Geräte lesen")) return Task.CompletedTask;
        if (!GtDarf(HeimKey, "Heimautomation verbinden")) return Task.CompletedTask;
        var b = HsBuchVon(d); HsSetMode(d, 3); var ziel = Heimautomation.Ziel(b); if (HsNetz is not { } netz) { _progMsg[HeimKey] = HsKeinNetz; return Task.CompletedTask; }
        var geheim = HsGeheim(d, b);
        return GtLetzterLauf = GtLauf(HeimKey, $"Lese Geräte von {ziel.Adresse.Host} …", async () =>
        {
            var l = await netz.LesenAsync(ziel, geheim, b.Geraete, CancellationToken.None); if (!ProgramDocs(HeimKey).Contains(d)) return;
            (int Neu, int Aktuell) n = default; HsAendern(d, "Geräte gelesen", x => n = Heimautomation.Uebernehmen(x, l)); HsSetMode(d, 0); _progMsg[HeimKey] = $"{GeraeteText.Anzahl(n.Neu, "neues Gerät", "neue Geräte")}, {GeraeteText.Anzahl(n.Aktuell, "Zustand", "Zustände")} aktualisiert. Nichts wurde geschaltet.";
        });
    }

    /// <summary>Schalten: erst Vorschau, dann „Ja, ausführen“. Nur die Person, nur Erwachsenen-Profile.</summary>
    public bool HsSchalten(ProgramDocument d, string geraet, HsBaustein was)
    {
        if (NurPersonSperre(HeimKey, "Gerät schalten")) return false;
        var b = HsBuchVon(d); var g = b.Geraete.First(x => x.Id == geraet); was.Entity = g.Entity; Heimautomation.Dienst(was); var ziel = Heimautomation.Ziel(b);
        if (HsNetz is not { } netz) { _progMsg[HeimKey] = HsKeinNetz; return false; }
        var satz = Heimautomation.Satz(b, was, "dann"); var geheim = HsGeheim(d, b);
        List<string> schritte = [$"Trendo sendet einen Befehl an {ziel.Adresse.Host}: {satz}."]; if (g.Bereich == "lock" && was.Wert == "ein") schritte.Add("Danach ist die Tür offen. Schau nach, wer davor steht."); else if (g.Bereich is "cover" or "climate" or "switch") schritte.Add("Das Gerät reagiert sofort, auch wenn gerade niemand danebensteht.");
        return GtPlanZeigen(HeimKey, new SysPlan("heim-schalten", satz, schritte, "Den Gegenbefehl senden.", Ziel: g.Entity), async () =>
        {
            var r = await netz.SchaltenAsync(ziel, geheim, g, was, CancellationToken.None);
            return r.Ok ? r with { Meldung = r.Meldung + " „Geräte lesen“ zeigt den neuen Zustand." } : r;
        }, GtAn(d, () => d.Data.ToJsonString() + "\n" + HsGeheim(d, HsBuchVon(d))));
    }

    public void HsImport(ProgramDocument d, string datei)
    {
        if (NurPersonSperre(HeimKey, "Abläufe einlesen")) return;
        var b = HsBuchVon(d); var (n, h) = HeimYaml.Lesen(b, GtTextDatei(datei, [".yaml", ".yml"], 1_000_000)); if (n > 0) { GeldSetzen(d, "Abläufe eingelesen", Heimautomation.Json(b)); _hsAblauf[d.Id] = b.Ablaeufe[^1].Id; }
        HsSetMode(d, 1); _progMsg[HeimKey] = HausImportText($"{GeraeteText.Anzahl(n, "Ablauf", "Abläufe")} übernommen.", h);
    }
    async Task HsImportWaehlen(ProgramDocument d)
    {
        if (NurPersonSperre(HeimKey, "Abläufe einlesen")) return;
        if (await PickMediaFile("hs-import", "Abläufe aus Home Assistant (YAML)", ["*.yaml", "*.yml"]) is { } f) ProgramRun(HeimKey, () => HsImport(d, f));
    }

    ProgramKiAction HsKiAblauf => new(new AssistAction("ablauf.anlegen", "Einen neuen, ausgeschalteten Ablauf anlegen: ausloeser (zeit, sonnenuntergang, sonnenaufgang, geraet), wert, wenn_geraet, dann_geraet, aktion (ein, aus), name", ["ablauf", "automation", "wenn", "dann", "licht", "schalten", "uhr", "sonnenuntergang"],
        [new AssistParam("ausloeser", "zeit, sonnenuntergang, sonnenaufgang oder geraet"), new AssistParam("dann_geraet", "Gerät, das geschaltet wird, mit den Worten aus dem Auftrag"), new AssistParam("aktion", "ein oder aus"), new AssistParam("wert", "Uhrzeit wie 22:00, Minuten Abstand zur Sonne oder Zustand an/aus", Required: false), new AssistParam("wenn_geraet", "Nur bei ausloeser=geraet", Required: false), new AssistParam("name", "Name des Ablaufs", Required: false)]),
        (d, a) => { var b = HsBuchVon(d); var n = Heimautomation.KiAblauf(b, a); GeldSetzen(d, "Ablauf angelegt (KI)", Heimautomation.Json(b)); _hsAblauf[d.Id] = n.Id; HsSetMode(d, 1); _progMsg[HeimKey] = $"KI: Ablauf „{n.Name}“ angelegt, noch ausgeschaltet."; },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ steht der Ablauf im Dokument, ausgeschaltet. Es wird nichts geschaltet. Ein Rückgängig-Schritt nimmt ihn zurück." };

    public static string? HsKiCheck(JsonObject vorher, JsonObject nachher) => Heimautomation.KiPruefen(Heimautomation.Lesen(vorher), Heimautomation.Lesen(nachher));

    ProgramSpec HsSpec() => new(HeimKey, HeimStudio, "Heimautomation")
    {
        Sentence = "Räume und Geräte ordnen, Abläufe „Wenn, Und, Dann“ bauen, an einem Probetag testen und mit dem eigenen Home Assistant oder MQTT verbinden.",
        Folder = "Heimautomation", FillHeight = true, GroupLevels = new() { ["Haus"] = 0, ["Ablauf"] = 0, ["Ansicht"] = 0 },
        Templates = [new("leer", "Mein Zuhause", "Mit dem ersten Gerät beginnen", Heimautomation.Neu), new("beispiel", "Beispiel: Wohnung", "Vier Räume, vier Abläufe und ein Probetag", Heimautomation.Beispiel)],
        Ribbon =
        [
            ("Haus", [new ProgramCmd("hs-geraet", "Gerät hinzufügen", HsNeuesGeraet) { NoKi = true }, new ProgramCmd("hs-raum", "Raum hinzufügen", d => { HsAendern(d, "Raum angelegt", b => Heimautomation.NeuerRaum(b, "")); HsSetMode(d, 0); }) { NoKi = true }, new ProgramCmd("hs-lesen", "Geräte lesen", d => _ = HsLesen(d), Tip: "Aus Home Assistant oder MQTT. Schaltet nichts.") { NurPerson = true }]),
            ("Ablauf", [new ProgramCmd("hs-ablauf", "Ablauf hinzufügen", HsNeuerAblauf) { NoKi = true }, new ProgramCmd("hs-probe", "Probelauf", HsProbe, Primary: true, Tip: "Spielt einen Tag durch, ohne etwas zu schalten") { NoKi = true }, new ProgramCmd("hs-import", "Abläufe einlesen …", d => _ = HsImportWaehlen(d), Tip: "YAML aus Home Assistant") { NurPerson = true }]),
            ("Ansicht", [.. HsModes.Select((m, i) => new ProgramCmd("hs-v-" + i, m, d => HsSetMode(d, i)) { NoKi = true })]),
        ],
        MainStep = d => HsBuchVon(d) is var b && b.Geraete.Count == 0 ? "hs-geraet" : b.Ablaeufe.Count == 0 ? "hs-ablauf" : "hs-probe",
        Exports =
        [
            new("yaml", "Abläufe für Home Assistant (YAML)", ".yaml", (d, f) => RzAtomic(f, t => File.WriteAllText(t, HeimYaml.Schreiben(HsBuchVon(d)), new System.Text.UTF8Encoding(false)))),
            new("csv", "Geräteliste (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Heimautomation.Csv(HsBuchVon(d)), new System.Text.UTF8Encoding(true)))),
        ],
        SimpleExports = 2, SimplePrefer = ["hs-probe", "hs-geraet", "hs-ablauf", "hs-lesen"],
        KiActions = [HsKiAblauf], KiCheck = HsKiCheck, KiLocked = [.. Heimautomation.Neu().Select(x => x.Key)],
        KiView = o => Heimautomation.Json(Heimautomation.KiSicht(Heimautomation.Lesen(o))), KiNurSicht = true, KiSichtExporte = [],
        KiHint = "In „Heimautomation“ legst du mit „ablauf.anlegen“ genau einen Ablauf an. Nimm für dann_geraet und wenn_geraet die Worte aus dem Auftrag, z. B. „Licht Flur“; du siehst Geräte nur als „Licht 1“. Du schaltest nie und änderst keine Geräte. „ablauf.anlegen“ ist der einzige Schritt: kein „dokument.setzen“ davor oder danach.",
        FirstStep = new("Erstes Gerät anlegen", "Oder unter „Verbindung“ die Geräte aus deinem Home Assistant lesen.", HsNeuesGeraet, d => HsBuchVon(d) is { Geraete.Count: 0, Adresse.Length: 0 }) { Befehl = "hs-geraet" },
        Workspace = HsWorkspace, DataCheck = d => HsBuchVon(d), Properties = HsProperties,
        Status = d => { var b = HsBuchVon(d); return $"{GeraeteText.Anzahl(b.Geraete.Count, "Gerät", "Geräte")} · {GeraeteText.Anzahl(b.Ablaeufe.Count(a => a.Aktiv), "Ablauf", "Abläufe")} eingeschaltet · {(b.Gelesen.Length > 0 ? "gelesen " + GeraeteZeit.Text(b.Gelesen) : "nicht verbunden")}"; },
        Help = "Räume zeigt deine Geräte. Abläufe bestehen aus Wenn (Auslöser), Und (Bedingung) und Dann (Aktion). Der Probelauf spielt einen gedachten Tag durch und schaltet nichts. Der Export liefert YAML für die automations.yaml in Home Assistant; dort laufen die Abläufe. "
             + "Verbindung: Adresse und langlebiges Zugriffstoken aus Home Assistant oder MQTT-Server mit Themen je Gerät. Das Token bleibt nur im Speicher. Schalten fragt jedes Mal nach. Messwerte über längere Zeit sammelt „Geräte überwachen“. " + Heimautomation.Hinweis,
    };

    // ---------------- Arbeitsfläche ----------------

    Control HsWorkspace(ProgramDocument d)
    {
        var b = HsBuchVon(d); var mode = _hsMode.GetValueOrDefault(d.Id);
        Control body = mode switch { 1 => HsAblaeufe(d, b), 2 => HsProbeView(d, b), 3 => HsVerbindung(d, b), _ => HsRaeume(d, b) };
        var g = WorkSurface.Mark(GtRahmen("hs-work", HeimKey, "hs", GtAnsichten(HeimKey, "hs", HsModes, mode, i => HsSetMode(d, i)), body), "Räume als Kacheln, Abläufe aus Wenn, Und, Dann und Probetag auf der Zeitachse (wie Home Assistant)");
        BueroFileDrop(g, HeimKey, f => Path.GetExtension(f).ToLowerInvariant() is ".yaml" or ".yml", "Abläufe aus Home Assistant (YAML)", (doc, files) => ProgramRun(HeimKey, () => { foreach (var f in files) HsImport(doc, f); }));
        return g;
    }

    static bool HsAn(HsGeraet g) => g.Zustand is "on" or "open" or "unlocked" or "heat" or "playing";

    Control HsRaeume(ProgramDocument d, HsBuch b)
    {
        var sel = HsGewaehlt(d, b); var links = new StackPanel { Name = "hs-raeume", Spacing = Raster.A12 }; var nr = 0;
        if (b.Geraete.Count == 0) links.Children.Add(P("Noch kein Gerät. Menü „Haus“, „Gerät hinzufügen“.", Muted));
        foreach (var (raum, l) in b.Raeume.Select(r => (r, b.Geraete.Where(g => g.Raum == r.Id).ToList())).Append((new HsRaum { Name = "Ohne Raum" }, b.Geraete.Where(g => b.Raeume.All(r => r.Id != g.Raum)).ToList())))
        {
            if (raum.Id.Length == 0 && l.Count == 0) continue;
            var kacheln = new WrapPanel();
            foreach (var g in l)
            {
                var an = HsAn(g); var z = Heimautomation.ZustandText(g.Zustand, g.Bereich, g.Einheit); var id = g.Id; var kn = nr++;
                var kachel = new Button { Name = "hs-kachel-" + kn, Width = 200, Height = 66, Margin = new Thickness(0, 0, Raster.A8, Raster.A8), Padding = new Thickness(Raster.A12, Raster.A8), HorizontalContentAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Center, CornerRadius = new CornerRadius(Raster.Ecke), Background = an ? GeldWahl : TileBg, BorderBrush = g == sel ? Accent : GeldLinie, BorderThickness = new Thickness(1),
                    Content = new StackPanel { Spacing = 2, Children = { new TextBlock { Text = g.Name, Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 174 }, new TextBlock { Text = z, Foreground = an ? Accent : Muted, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 174 } } } };
                AutomationProperties.SetName(kachel, $"{g.Name}, {z}"); ToolTip.SetTip(kachel, g.Name); kachel.Click += (_, _) => { _hsSel[d.Id] = id; Show(HeimKey); }; kacheln.Children.Add(kachel);
            }
            links.Children.Add(new StackPanel { Spacing = Raster.A8, Children = { H(raum.Name, Schrift.Zwischentitel), l.Count > 0 ? kacheln : P("Noch leer.", Muted) } });
        }
        var rechts = GeldKarte(HausRollen(sel is null ? P("Leg ein Gerät an oder lies sie aus Home Assistant.", Muted) : HsDetail(d, b, sel)), "hs-detail-karte"); var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,310") }; Grid.SetColumn(rechts, 2); grid.Children.Add(HausRollen(links)); grid.Children.Add(rechts); return grid;
    }

    Control HsDetail(ProgramDocument d, HsBuch b, HsGeraet g)
    {
        var id = g.Id; void A(string l, Action<HsBuch, HsGeraet> tu) => HsAendern(d, l, x => tu(x, x.Geraete.First(q => q.Id == id))); var sp = new StackPanel { Name = "hs-detail", Spacing = Raster.A4 };
        sp.Children.Add(HausFeld(HeimKey, "hs-g-name", "Name", g.Name, v => A("Gerät umbenannt", (_, q) => q.Name = GeraeteRechte.Einzeilig(v, 80) is { Length: > 0 } n ? n : throw new ArgumentException("Der Name fehlt.")), 250));
        if (Array.FindIndex(Heimautomation.Arten, a => a.Bereich == g.Bereich) is >= 0 and var art)
            sp.Children.Add(HausWahl(HeimKey, "hs-g-art", "Art", Heimautomation.Arten.Select(a => a.Name).ToArray(), art, i => A("Art", (x, q) => { var a = Heimautomation.Arten[i]; Heimautomation.Umbenennen(x, q, HsFrei(x, q, a.Bereich + "." + q.Entity.Split('.')[1])); q.Zustand = a.Start; q.Einheit = a.Bereich == "sensor" ? "°C" : ""; }), 250));
        sp.Children.Add(HausWahl(HeimKey, "hs-g-raum", "Raum", b.Raeume.Select(r => r.Name).ToArray(), b.Raeume.FindIndex(r => r.Id == g.Raum), i => A("Raum", (_, q) => q.Raum = b.Raeume[i].Id), 250));
        if (b.Raeume.FirstOrDefault(r => r.Id == g.Raum) is { } raum) sp.Children.Add(HausFeld(HeimKey, "hs-g-raumname", "Raum umbenennen", raum.Name, v => A("Raum umbenannt", (x, _) => x.Raeume.First(r => r.Id == raum.Id).Name = GeraeteRechte.Einzeilig(v, 60) is { Length: > 0 } n ? n : throw new ArgumentException("Der Name fehlt.")), 250));
        sp.Children.Add(HausFeld(HeimKey, "hs-g-entity", "Kennung in Home Assistant", g.Entity, v => A("Kennung", (x, q) => Heimautomation.Umbenennen(x, q, v.Trim())), 250));
        if (b.Verbindung == "mqtt")
        {
            static string Thema(string v, string was) { v = v.Trim(); return v.Length == 0 || v.Length <= 200 && !v.Any(c => c is '+' or '#' || char.IsControl(c)) ? v : throw new ArgumentException($"{was}: ohne + und #, höchstens 200 Zeichen."); }
            sp.Children.Add(HausFeld(HeimKey, "hs-g-lesen", "MQTT-Thema zum Lesen", g.ThemaLesen, v => A("Thema", (_, q) => q.ThemaLesen = Thema(v, "Thema")), 250)); sp.Children.Add(HausFeld(HeimKey, "hs-g-schalten", "MQTT-Thema zum Schalten", g.ThemaSchalten, v => A("Thema", (_, q) => q.ThemaSchalten = Thema(v, "Thema")), 250));
        }
        if (Heimautomation.Schaltbar.Contains(g.Bereich))
        {
            var k = new WrapPanel(); foreach (var w in g.Bereich is "scene" or "script" ? new[] { "ein" } : ["ein", "aus"]) { var t = Heimautomation.SchaltText(g.Bereich, w); k.Children.Add(GeldKnopf("hs-g-" + w, char.ToUpperInvariant(t[0]) + t[1..] + " …", () => ProgramRun(HeimKey, () => HsSchalten(d, id, new HsBaustein { Art = "schalten", Wert = w })), "Zeigt erst eine Vorschau")); }
            sp.Children.Add(new StackPanel { Spacing = Raster.A4, Margin = new Thickness(0, Raster.A8), Children = { H("Echt schalten", Schrift.Zwischentitel), b.Adresse.Length > 0 ? k : P("Dafür unter „Verbindung“ die Adresse eintragen.", Muted) } });
        }
        var in_ = b.Ablaeufe.Where(a => a.Wenn.Concat(a.Und).Concat(a.Dann).Any(x => x.Entity == g.Entity)).ToList(); if (in_.Count > 0) sp.Children.Add(P("Kommt vor in: " + string.Join(", ", in_.Select(a => a.Name)) + ".", Muted));
        sp.Children.Add(new WrapPanel { Margin = new Thickness(0, Raster.A8, 0, 0), Children = { GeldKnopf("hs-g-weg", "Gerät löschen", () => ProgramRun(HeimKey, () => { HsAendern(d, "Gerät gelöscht", x => { x.Geraete.RemoveAll(q => q.Id == id); x.Ereignisse.RemoveAll(e => e.Entity == g.Entity); }); _progMsg[HeimKey] = $"„{g.Name}“ gelöscht. Strg+Z holt es zurück."; })) } });
        return sp;
    }
    static string HsFrei(HsBuch b, HsGeraet g, string e) { var n = e; for (var i = 2; b.Geraete.Any(x => x != g && x.Entity == n); i++) n = e + "_" + i; return n; }

    // ---------------- Abläufe ----------------

    static readonly (string Id, string Name)[] HsWennArten = [("zeit", "Uhrzeit"), ("sonne", "Sonne"), ("zustand", "Gerät wechselt"), ("zahl", "Messwert")], HsUndArten = [("uhrzeit", "Uhrzeit und Tage"), ("zustand", "Gerät steht auf"), ("zahl", "Messwert")], HsDannArten = [("schalten", "Schalten"), ("wert", "Wert einstellen"), ("warten", "Warten"), ("melden", "Meldung")];

    static HsBaustein HsBausteinNeu(HsBuch b, string art)
    {
        HsGeraet G(Func<HsGeraet, bool> f, string was) => b.Geraete.FirstOrDefault(f) ?? throw new InvalidOperationException($"Dafür fehlt {was}.");
        var x = new HsBaustein { Id = BizJson.NewId("hb"), Art = art };
        switch (art)
        {
            case "zeit": x.Zeit = "18:00"; break;
            case "sonne": x.Wert = "sunset"; break;
            case "uhrzeit": (x.Zeit, x.Bis) = ("18:00", "23:00"); break;
            case "zustand": { var g = b.Geraete.FirstOrDefault(y => y.Bereich == "binary_sensor") ?? G(y => y.Bereich is not ("sensor" or "number"), "ein Gerät mit Zustand"); (x.Entity, x.Wert) = (g.Entity, HsZustaende(g.Bereich)[0]); break; }
            case "zahl": x.Entity = G(y => y.Bereich is "sensor" or "number", "ein Messwert").Entity; x.Ueber = 25; break;
            case "schalten": x.Entity = G(y => Heimautomation.Schaltbar.Contains(y.Bereich), "ein Gerät, das sich schalten lässt").Entity; x.Wert = "ein"; break;
            case "wert": x.Entity = G(y => y.Bereich is "light" or "cover" or "climate" or "number", "Licht, Rollladen oder Heizung").Entity; x.Ueber = x.Entity.StartsWith("climate", StringComparison.Ordinal) ? 20 : 50; break;
            case "warten": x.Minuten = 5; break;
            case "melden": x.Text = "Hinweis aus dem Haus"; break;
        }
        return x;
    }
    static string[] HsZustaende(string bereich) => bereich switch { "cover" => ["open", "closed"], "lock" => ["locked", "unlocked"], "climate" => ["heat", "off"], "media_player" => ["playing", "off", "on", "idle"], _ => ["on", "off"] };

    /// <summary>Alltagswort zum Zustand der Geräteart: „auf“ heißt beim Rollladen offen, beim Melder ausgelöst, beim Schloss aufgeschlossen.</summary>
    static string? HsZustandAus(string bereich, string v)
    {
        if (HsZustaende(bereich).FirstOrDefault(z => z == v || Heimautomation.ZustandText(z, bereich) == v) is { } genau) return genau;
        bool an = v is "an" or "ein" or "auf" or "offen", aus = v is "aus" or "zu"; if (!an && !aus) return null;
        return bereich switch { "cover" => an ? "open" : "closed", "lock" => an ? "unlocked" : "locked", "climate" => an ? "heat" : "off", _ => an ? "on" : "off" };
    }

    Control HsAblaeufe(ProgramDocument d, HsBuch b)
    {
        var sel = HsAblaufVon(d, b); var links = new StackPanel { Name = "hs-ablaeufe", Spacing = 2 }; if (b.Ablaeufe.Count == 0) links.Children.Add(P("Noch kein Ablauf. Menü „Ablauf“, „Ablauf hinzufügen“ oder eine YAML-Datei hierher ziehen.", Muted));
        for (var i = 0; i < b.Ablaeufe.Count; i++) { var a = b.Ablaeufe[i]; var f = Heimautomation.Pruefen(b, a).Count; var u = f > 0 ? "unvollständig" : a.Aktiv ? "eingeschaltet" : "ausgeschaltet"; links.Children.Add(GtListenZeile("hs-ablauf-" + i, a.Name, u, a == sel, f > 0, $"{a.Name}, {u}", () => { _hsAblauf[d.Id] = a.Id; Show(HeimKey); })); }
        return GtZweiSpalten("hs-a", links, sel is null ? P("Ein Ablauf sagt: Wenn etwas passiert und eine Bedingung stimmt, dann tu etwas.", Muted) : HsAblaufDetail(d, b, sel), 230);
    }

    Control HsAblaufDetail(ProgramDocument d, HsBuch b, HsAblauf a)
    {
        var id = a.Id; void A(string l, Action<HsBuch, HsAblauf> tu) => HsAendern(d, l, x => tu(x, x.Ablaeufe.First(q => q.Id == id))); var sp = new StackPanel { Name = "hs-a-detail", Spacing = Raster.A8 };
        var kopf = new WrapPanel { Children = { HausFeld(HeimKey, "hs-a-name", "Ablauf", a.Name, v => A("Ablauf umbenannt", (_, q) => q.Name = GeraeteRechte.Einzeilig(v, 100) is { Length: > 0 } n ? n : throw new ArgumentException("Der Name fehlt.")), 240), HausWahl(HeimKey, "hs-a-modus", "Wenn er schon läuft", Heimautomation.Modi.Select(m => m.Name).ToArray(), Array.FindIndex(Heimautomation.Modi, m => m.Id == a.Modus), i => A("Modus", (_, q) => q.Modus = Heimautomation.Modi[i].Id), 190), HausHaken(HeimKey, "hs-a-aktiv", "Eingeschaltet", a.Aktiv, v => A(v ? "Ablauf eingeschaltet" : "Ablauf ausgeschaltet", (_, q) => q.Aktiv = v)), HausZeilenKnopf("hs-a-weg", "Ablauf löschen", () => ProgramRun(HeimKey, () => HsAendern(d, "Ablauf gelöscht", x => x.Ablaeufe.RemoveAll(q => q.Id == id)))) } }; sp.Children.Add(kopf);
        foreach (var f in Heimautomation.Pruefen(b, a)) sp.Children.Add(GtZeile("hs-a-fehler", f, false));
        sp.Children.Add(HsTeil(d, b, a, "wenn", "Wenn", "eines davon passiert", HsWennArten)); sp.Children.Add(HsTeil(d, b, a, "und", "Und", "alles davon stimmt", HsUndArten)); sp.Children.Add(HsTeil(d, b, a, "dann", "Dann", "der Reihe nach", HsDannArten)); return sp;
    }
    static List<HsBaustein> HsListe(HsAblauf a, string teil) => teil switch { "wenn" => a.Wenn, "und" => a.Und, _ => a.Dann };

    Control HsTeil(ProgramDocument d, HsBuch b, HsAblauf a, string teil, string titel, string unter, (string Id, string Name)[] arten)
    {
        var sp = new StackPanel { Spacing = Raster.A8 }; var l = HsListe(a, teil); sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A8, Children = { HausText(titel, Accent, Schrift.Zwischentitel, true), new TextBlock { Text = unter, Foreground = Muted, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center } } });
        void L(string label, Action<HsBuch, List<HsBaustein>> tu) => HsAendern(d, label, x => tu(x, HsListe(x.Ablaeufe.First(q => q.Id == a.Id), teil)));
        for (var i = 0; i < l.Count; i++) sp.Children.Add(HsBausteinZeile(b, l[i], teil, $"hs-{teil}-{i}", i, l.Count, L));
        var plus = new WrapPanel(); foreach (var (id, name) in arten) plus.Children.Add(GeldKnopf($"hs-{teil}-plus-{id}", name, () => ProgramRun(HeimKey, () => L("Baustein hinzugefügt", (x, q) => q.Add(HsBausteinNeu(x, id)))), name + " hinzufügen")); plus.Children.Insert(0, new TextBlock { Text = "Hinzufügen:", Foreground = Muted, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Raster.A8, 0) }); sp.Children.Add(plus);
        return GeldKarte(sp, "hs-karte-" + teil);
    }

    Control HsBausteinZeile(HsBuch b, HsBaustein x, string teil, string n, int i, int anzahl, Action<string, Action<HsBuch, List<HsBaustein>>> l)
    {
        void S(string label, Action<HsBaustein> tu) => l(label, (_, q) => tu(q[i])); var w = new WrapPanel(); var ber = x.Entity.Split('.')[0];
        void Feld(string k, string label, string wert, Action<HsBaustein, string> tu, double br = 80) => w.Children.Add(HausFeld(HeimKey, $"{n}-{k}", label, wert, v => S(label, q => tu(q, v.Trim())), br));
        void Wahl(string k, string label, string[] ids, string[] namen, string jetzt, Action<HsBaustein, string> tu, double br = 150) => w.Children.Add(HausWahl(HeimKey, $"{n}-{k}", label, namen, Array.IndexOf(ids, jetzt), p => S(label, q => tu(q, ids[p])), br));
        void Geraet(Func<HsGeraet, bool> f, Action<HsBaustein, HsGeraet> tu) { var g = b.Geraete.Where(f).ToList(); Wahl("geraet", "Gerät", g.Select(y => y.Entity).ToArray(), g.Select(y => y.Name).ToArray(), x.Entity, (q, e) => { q.Entity = e; tu(q, g.First(y => y.Entity == e)); }, 190); }
        static double? Zahl(string v, string was) => v.Length == 0 ? null : HausZahl.Lesen(v, was, -1e6, 1e6); static string Zeit(string v, bool leer) => v.Length == 0 && leer ? "" : Heimautomation.Sekunde(v) is { } s ? Heimautomation.Uhr(s) : throw new ArgumentException("Bitte eine Uhrzeit wie 07:30."); static string Z(double? v) => v is { } y ? HausZahl.Feld(y) : "";
        switch (x.Art)
        {
            case "zeit": Feld("zeit", "Um", x.Zeit, (q, v) => q.Zeit = Zeit(v, false)); break;
            case "sonne": Wahl("wert", "Sonne", ["sunset", "sunrise"], ["Sonnenuntergang", "Sonnenaufgang"], x.Wert, (q, v) => q.Wert = v); Feld("minuten", "Minuten danach (minus: davor)", HausZahl.Feld(x.Minuten), (q, v) => q.Minuten = HausZahl.Lesen(v, "Minuten", -719, 719), 170); break;
            case "uhrzeit":
                Feld("zeit", "Ab", x.Zeit, (q, v) => q.Zeit = Zeit(v, true)); Feld("bis", "Bis", x.Bis, (q, v) => q.Bis = Zeit(v, true));
                w.Children.Add(GeldBeschriftet("Nur an diesen Tagen (leer: immer)", new WrapPanel { Children = { HsTage(n, x, S) } })); break;
            case "zustand": Geraet(g => g.Bereich is not ("sensor" or "number"), (q, g) => q.Wert = HsZustaende(g.Bereich)[0]); { var z = HsZustaende(ber).Append(x.Wert).Where(y => y.Length > 0).Distinct().ToArray(); if (teil == "wenn") z = [.. z, "", "+"]; Wahl("wert", "Zustand", z, z.Select(y => y.Length == 0 ? "jeder Wechsel" : y == "+" ? "auch Einzelwerte, z. B. Helligkeit" : Heimautomation.ZustandText(y, ber)).ToArray(), x.Wert.Length == 0 && x.AuchEinzelwerte ? "+" : x.Wert, (q, v) => (q.Wert, q.AuchEinzelwerte) = (v == "+" ? "" : v, v == "+"), 170); } Feld("minuten", "Seit Minuten", HausZahl.Feld(x.Minuten), (q, v) => q.Minuten = v.Length == 0 ? 0 : HausZahl.Lesen(v, "Minuten", 0, 1440), 90); break;
            case "zahl": Geraet(g => g.Bereich is "sensor" or "number", (_, _) => { }); Feld("ueber", "Über", Z(x.Ueber), (q, v) => q.Ueber = Zahl(v, "Über")); Feld("unter", "Unter", Z(x.Unter), (q, v) => q.Unter = Zahl(v, "Unter")); if (teil == "wenn") Feld("minuten", "Seit Minuten", HausZahl.Feld(x.Minuten), (q, v) => q.Minuten = v.Length == 0 ? 0 : HausZahl.Lesen(v, "Minuten", 0, 1440), 90); break;
            case "schalten": { Geraet(g => Heimautomation.Schaltbar.Contains(g.Bereich), (q, _) => q.Wert = "ein"); var z = ber is "scene" or "script" ? new[] { "ein" } : ber == "lock" ? ["ein", "aus"] : ["ein", "aus", "um"]; Wahl("wert", "Aktion", z, z.Select(y => Heimautomation.SchaltText(ber, y)).ToArray(), x.Wert, (q, v) => q.Wert = v, 140); break; }
            case "wert": Geraet(g => g.Bereich is "light" or "cover" or "climate" or "number", (q, g) => q.Ueber = g.Bereich == "climate" ? 20 : 50); Feld("ueber", ber is "light" or "cover" ? "Prozent" : ber == "climate" ? "Grad" : "Wert", Z(x.Ueber), (q, v) => q.Ueber = Zahl(v, "Wert")); break;
            case "warten": Feld("minuten", "Minuten warten", HausZahl.Feld(x.Minuten), (q, v) => q.Minuten = HausZahl.Lesen(v, "Minuten", 0.01, 1440), 100); break;
            case "melden": Feld("text", "Meldung in Home Assistant", x.Text, (q, v) => q.Text = GeraeteRechte.Einzeilig(v, 200), 340); break;
        }
        if (teil == "dann" && i > 0) w.Children.Add(HausZeilenKnopf(n + "-hoch", "Früher", () => ProgramRun(HeimKey, () => l("Reihenfolge", (_, q) => (q[i - 1], q[i]) = (q[i], q[i - 1])))));
        w.Children.Add(HausZeilenKnopf(n + "-weg", "Entfernen", () => ProgramRun(HeimKey, () => l("Baustein entfernt", (_, q) => q.RemoveAt(i))))); return w;
    }
    Control HsTage(string n, HsBaustein x, Action<string, Action<HsBaustein>> s)
    {
        var w = new WrapPanel(); for (var t = 0; t < 7; t++) { var tag = Heimautomation.Wochentage[t]; var c = HausHaken(HeimKey, $"{n}-{tag}", Heimautomation.WochentageDe[t], x.Tage.Contains(tag), v => s("Tage", q => { if (v) q.Tage.Add(tag); else q.Tage.Remove(tag); q.Tage = [.. q.Tage.OrderBy(y => Array.IndexOf(Heimautomation.Wochentage, y))]; })); c.Margin = new Thickness(0, 0, Raster.A8, 0); c.MinWidth = 0; w.Children.Add(c); } return w;
    }

    // ---------------- Probelauf und Verbindung ----------------

    Control HsProbeView(ProgramDocument d, HsBuch b)
    {
        var p = HeimProbelauf.Laufen(b); var achse = new ProbelaufAchse(b, p) { Name = "hs-achse" }; AutomationProperties.SetName(achse, "Zeitachse des Probetags, 0 bis 24 Uhr. Der Verlauf steht darunter als Text.");
        string Zeit(string v) => Heimautomation.Sekunde(v) is { } s ? Heimautomation.Uhr(s) : throw new ArgumentException("Bitte eine Uhrzeit wie 07:30.");
        var kopf = new WrapPanel { Children = { HausWahl(HeimKey, "hs-p-tag", "Probetag", Heimautomation.WochentageDe, Array.IndexOf(Heimautomation.Wochentage, b.Wochentag), i => HsAendern(d, "Probetag", x => x.Wochentag = Heimautomation.Wochentage[i]), 80), HausFeld(HeimKey, "hs-p-auf", "Sonnenaufgang", b.Aufgang, v => HsAendern(d, "Sonnenaufgang", x => x.Aufgang = Zeit(v)), 100), HausFeld(HeimKey, "hs-p-unter", "Sonnenuntergang", b.Untergang, v => HsAendern(d, "Sonnenuntergang", x => x.Untergang = Zeit(v)), 110) } };
        var log = new StackPanel { Name = "hs-p-verlauf", Spacing = 2, Children = { H("Verlauf", Schrift.Zwischentitel) } }; if (p.Schritte.Count == 0) log.Children.Add(P("Kein eingeschalteter Ablauf startet an diesem Tag.", Muted));
        foreach (var s in p.Schritte.Take(300)) log.Children.Add(HausText($"{Heimautomation.Uhr(s.Sekunde)}  {s.Text}", s.Art switch { "fehler" => K4Warn, "start" => Accent, "aktion" or "danach" => Text, _ => Muted })); if (p.Schritte.Count > 300) log.Children.Add(P($"Gezeigt sind 300 von {p.Schritte.Count} Einträgen.", Muted));
        var er = new StackPanel { Name = "hs-p-ereignisse", Spacing = Raster.A4, Children = { H("Was an diesem Tag passiert", Schrift.Zwischentitel) } }; var nr = 0;
        foreach (var e in b.Ereignisse.OrderBy(e => Heimautomation.Sekunde(e.Zeit)))
        {
            var g = b.Geraete.FirstOrDefault(x => x.Entity == e.Entity); var weg = GeldKnopf("hs-e-weg-" + nr++, "Entfernen", () => ProgramRun(HeimKey, () => HsAendern(d, "Ereignis entfernt", x => x.Ereignisse.RemoveAll(q => q.Id == e.Id)))); DockPanel.SetDock(weg, Avalonia.Controls.Dock.Right);
            var t = HausText($"{e.Zeit}  {Heimautomation.NameVon(b, e.Entity)}: {Heimautomation.ZustandText(e.Zustand, g?.Bereich ?? "", g?.Einheit ?? "")}"); t.VerticalAlignment = VerticalAlignment.Center; er.Children.Add(new DockPanel { Children = { weg, t } });
        }
        if (b.Geraete.Count > 0)
        {
            var ge = new ComboBox { Name = "hs-e-geraet", ItemsSource = b.Geraete.Select(g => g.Name).ToArray(), SelectedIndex = Math.Max(0, b.Geraete.FindIndex(g => g.Bereich == "binary_sensor")), Width = 180 }; var zt = new TextBox { Name = "hs-e-zeit", Text = "19:00", Width = 70 }; var zu = new TextBox { Name = "hs-e-zustand", Text = "an", Width = 90 }; AutomationProperties.SetName(ge, "Gerät"); AutomationProperties.SetName(zt, "Uhrzeit"); AutomationProperties.SetName(zu, "Zustand oder Messwert");
            er.Children.Add(new WrapPanel { Margin = new Thickness(0, Raster.A8, 0, 0), Children = { GeldBeschriftet("Uhrzeit", zt), GeldBeschriftet("Gerät", ge), GeldBeschriftet("Zustand", zu), HausZeilenKnopf("hs-e-plus", "Hinzufügen", () => ProgramRun(HeimKey, () =>
            {
                var g = b.Geraete[ge.SelectedIndex]; var v = (zu.Text ?? "").Trim().ToLowerInvariant(); var zustand = g.Bereich is "sensor" or "number" ? HausZahl.Lesen(v, "Messwert", -1e6, 1e6).ToString(System.Globalization.CultureInfo.InvariantCulture) : HsZustandAus(g.Bereich, v) ?? throw new ArgumentException($"„{g.Name}“ kennt nur {string.Join(" oder ", HsZustaende(g.Bereich).Select(z => Heimautomation.ZustandText(z, g.Bereich)))}.");
                HsAendern(d, "Ereignis hinzugefügt", x => x.Ereignisse.Add(new() { Id = BizJson.NewId("he"), Zeit = Zeit(zt.Text ?? ""), Entity = g.Entity, Zustand = zustand }));
            })) } });
        }
        var unten = new Grid { ColumnDefinitions = new ColumnDefinitions("*,24,*"), Children = { log, er } }; Grid.SetColumn(er, 2);
        return GeldKarte(HausRollen(new StackPanel { Spacing = Raster.A12, Children = { kopf, achse, unten } }), "hs-probe-karte");
    }

    Control HsVerbindung(ProgramDocument d, HsBuch b)
    {
        var mqtt = b.Verbindung == "mqtt"; var sp = new StackPanel { Name = "hs-verbindung", Spacing = Raster.A12, MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
        var pass = new TextBox { Name = "hs-v-geheim", PasswordChar = '•', Text = HsGeheim(d, b), Width = 300 }; AutomationProperties.SetName(pass, mqtt ? "Passwort" : "Zugriffstoken"); pass.TextChanged += (_, _) => { if (!KiActing) _hsGeheim[d.Id] = (HsZielText(b), (pass.Text ?? "").Trim()); };
        var z = new WrapPanel { Children = { HausWahl(HeimKey, "hs-v-art", "Verbinden mit", ["Home Assistant", "MQTT-Server"], mqtt ? 1 : 0, i => HsAendern(d, "Verbindung", x => (x.Verbindung, x.Adresse) = (i == 1 ? "mqtt" : "ha", "")), 160), HausFeld(HeimKey, "hs-v-adresse", mqtt ? "Adresse, z. B. 192.168.178.20" : "Adresse, z. B. http://homeassistant.local:8123", b.Adresse, v => HsAendern(d, "Adresse", x => { x.Adresse = GeraeteRechte.Einzeilig(v, 200); if (x.Adresse.Length > 0) Heimautomation.Ziel(x); }), 300) } };
        if (mqtt) z.Children.Add(HausFeld(HeimKey, "hs-v-benutzer", "Benutzer (wenn nötig)", b.Benutzer, v => HsAendern(d, "Benutzer", x => x.Benutzer = GeraeteRechte.Einzeilig(v, 100)), 160)); z.Children.Add(GeldBeschriftet(mqtt ? "Passwort (wird nicht gespeichert)" : "Zugriffstoken (wird nicht gespeichert)", pass)); sp.Children.Add(z);
        sp.Children.Add(new WrapPanel { Children = { GeldKnopf("hs-v-lesen", "Geräte lesen", () => ProgramRun(HeimKey, () => _ = HsLesen(d)), "Schaltet nichts") } });
        sp.Children.Add(P(mqtt ? "Die Themen zum Lesen und Schalten stehen bei jedem Gerät unter „Räume“. Trendo liest die zuletzt gemerkten Werte." : "Das Token erstellst du in Home Assistant unter Profil, Sicherheit, „Langlebige Zugriffstoken“.", Muted)); sp.Children.Add(P(GtStandText(b.Gelesen) + " Schalten fragt jedes Mal nach.", Muted));
        sp.Children.Add(H("Quellen", Schrift.Zwischentitel)); sp.Children.Add(HausQuellen("hs-quellen", Heimautomation.Quellen)); return GeldKarte(HausRollen(sp), "hs-verbindung-karte");
    }

    Control HsProperties(ProgramDocument d) => new StackPanel { Spacing = Raster.A8, Children = { HausFeld(HeimKey, "hs-titel", "Name des Zuhauses", HsBuchVon(d).Titel, v => HsAendern(d, "Titel", x => x.Titel = GeraeteRechte.Einzeilig(v, 100)), 200), P(Heimautomation.Hinweis, Muted) } };
}
