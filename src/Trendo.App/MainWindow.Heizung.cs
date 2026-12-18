using System.Globalization;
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

/// <summary>T-0823a: Studio „Heizung &amp; Energie“ (STUDIO-HEATING-01). Räume mit Heizlast, Zähler mit Verbrauch und Witterung, Heizarten, Maßnahmen, Rechenwege mit Quelle.
/// Vorbilder nur in der Arbeitsweise: Raum-für-Raum-Heizlastrechner und Energiekonten. Kern: <see cref="Heizung"/>.</summary>
public partial class MainWindow
{
    public const string HeizungKey = "heizung-programm";
    public const string HeizungStudio = "STUDIO-HEATING-01";
    public static readonly string[] HzModes = ["Räume", "Verbrauch", "Heizarten", "Maßnahmen", "Rechenwege"];
    readonly Dictionary<string, int> _hzMode = [], _hzJahr = [];
    readonly Dictionary<string, string> _hzRaum = [], _hzZaehler = [];

    private void InitHeizung() => RegisterProgram(FachTabs, HzSpec(), "heizung", "heizlast", "energie", "gasverbrauch", "stromverbrauch", "zählerstand", "dämmung", "u-wert", "wärmepumpe", "gradtage", "heizkosten");

    public static HzBuch HzBuchVon(ProgramDocument d) => Heizung.Lesen(d.Data);
    public void HzSetMode(ProgramDocument d, int m) => _hzMode[d.Id] = Math.Clamp(m, 0, HzModes.Length - 1);
    static void HzAendern(ProgramDocument d, string label, Action<HzBuch> tu) { var b = HzBuchVon(d); tu(b); GeldSetzen(d, label, Heizung.Json(b)); }
    HzRaum? HzRaumVon(ProgramDocument d, HzBuch b) => b.Raeume.FirstOrDefault(r => r.Id == _hzRaum.GetValueOrDefault(d.Id)) ?? b.Raeume.FirstOrDefault();
    HzZaehler? HzZaehlerVon(ProgramDocument d, HzBuch b) => b.Zaehler.FirstOrDefault(z => z.Id == _hzZaehler.GetValueOrDefault(d.Id)) ?? b.Zaehler.FirstOrDefault();

    void HzNeuerRaum(ProgramDocument d) { HzAendern(d, "Raum angelegt", b => _hzRaum[d.Id] = Heizung.NeuerRaum(b, "Raum " + (b.Raeume.Count + 1), 15).Id); HzSetMode(d, 0); _progMsg[HeizungKey] = "Raum angelegt. Fläche eintragen, dann Wände und Fenster hinzufügen."; }
    void HzNeuerZaehler(ProgramDocument d)
    {
        HzAendern(d, "Zähler angelegt", b => { var z = new HzZaehler { Id = BizJson.NewId("zl"), Name = "Zähler " + (b.Zaehler.Count + 1) }; b.Zaehler.Add(z); _hzZaehler[d.Id] = z.Id; });
        HzSetMode(d, 1); _progMsg[HeizungKey] = "Zähler angelegt. Energie wählen und den ersten Stand eintragen.";
    }
    void HzNeueHeizart(ProgramDocument d) { HzAendern(d, "Heizart angelegt", b => b.Heizarten.Add(new() { Id = BizJson.NewId("ha"), Name = "Wärmepumpe", Energie = "Strom", Faktor = 3 })); HzSetMode(d, 2); }
    void HzNeueMassnahme(ProgramDocument d)
    {
        HzAendern(d, "Maßnahme angelegt", b => { var art = b.Raeume.SelectMany(r => r.Bauteile).Select(t => t.Art).FirstOrDefault(a => b.Massnahmen.All(m => m.Art != a)) ?? "wand-massiv"; var f = art.StartsWith("fenster", StringComparison.Ordinal) || art.StartsWith("tuer", StringComparison.Ordinal);
            b.Massnahmen.Add(new() { Id = BizJson.NewId("ms"), Name = f ? "Austauschen" : "Dämmen", Art = art, NeuU = f ? 1 : 0 }); }); HzSetMode(d, 3);
    }

    /// <summary>CSV einlesen: Gradtage oder Zählerstände, erkannt an der Kopfzeile.</summary>
    public void HzImport(ProgramDocument d, string datei)
    {
        if (NurPersonSperre(HeizungKey, "Tabelle einlesen")) return;
        var text = GtTextDatei(datei, [".csv", ".txt"], 10_000_000); var kopf = text.TrimStart('﻿', '\r', '\n').Split('\n')[0].ToLowerInvariant(); var b = HzBuchVon(d); var grad = !kopf.Contains("stand");
        var offen = new SortedDictionary<int, double>();
        var (n, h) = grad ? Heizung.GradtageLesen(b, text, offen) : Heizung.StaendeLesen(b, text, HzZaehlerVon(d, b)?.Id);
        if (n > 0) GeldSetzen(d, grad ? "Gradtage eingelesen" : "Zählerstände eingelesen", Heizung.Json(b));
        HzSetMode(d, 1); _progMsg[HeizungKey] = HausImportText(grad ? $"Gradtage für {GeraeteText.Anzahl(n, "Jahr", "Jahre")} übernommen." : $"{GeraeteText.Anzahl(n, "Zählerstand", "Zählerstände")} übernommen.", h);
        if (offen.Count == 0) return;
        if (!_hzOffen.TryGetValue(d.Id, out var o)) _hzOffen[d.Id] = o = []; foreach (var (j, w) in offen) o[j] = w;
        _progMsg[HeizungKey] += $" Schon vorhanden mit anderem Wert: {string.Join(", ", offen.Keys)}. Trendo hat dort nichts ersetzt, entscheide unten.";
    }
    /// <summary>Eingelesene Gradtage für Jahre, die schon einen anderen Wert haben: erst fragen, dann ersetzen.</summary>
    readonly Dictionary<string, SortedDictionary<int, double>> _hzOffen = [];
    public void HzGradtageErsetzen(ProgramDocument d, bool ja)
    {
        if (NurPersonSperre(HeizungKey, "Gradtage ersetzen") || !_hzOffen.Remove(d.Id, out var o)) return;
        if (ja) HzAendern(d, "Gradtage ersetzt", b => { b.Gradtage.RemoveAll(g => o.ContainsKey(g.Jahr)); b.Gradtage = [.. b.Gradtage.Concat(o.Select(x => new HzGradjahr { Jahr = x.Key, Wert = x.Value })).OrderBy(g => g.Jahr)]; });
        _progMsg[HeizungKey] = ja ? $"Gradtage ersetzt: {string.Join(", ", o.Keys)}. Strg+Z holt die alten Werte zurück." : "Die bisherigen Gradtage bleiben.";
    }
    Control HzMitFrage(ProgramDocument d, HzBuch b, Control body)
    {
        if (!_hzOffen.TryGetValue(d.Id, out var o)) return body;
        var zeilen = o.Select(x => b.Gradtage.FirstOrDefault(g => g.Jahr == x.Key) is { } alt ? $"{x.Key}: {HausZahl.Text(alt.Wert)} → {HausZahl.Text(x.Value)}" : $"{x.Key}: neu {HausZahl.Text(x.Value)}").ToList();
        var karte = GeldKarte(new StackPanel { Name = "hz-ersetzen", Spacing = Raster.A8, Children = { H(o.Count == 1 ? "Gradtage für dieses Jahr ersetzen?" : "Gradtage für diese Jahre ersetzen?", Schrift.Zwischentitel),
            HausText(string.Join("; ", zeilen.Take(12)) + (zeilen.Count > 12 ? $"; und {zeilen.Count - 12} weitere Jahre" : "")),
            new WrapPanel { Children = { GeldKnopf("hz-ersetzen-ja", "Ersetzen", () => ProgramRun(HeizungKey, () => HzGradtageErsetzen(d, true))), GeldKnopf("hz-ersetzen-nein", "Alte Werte behalten", () => ProgramRun(HeizungKey, () => HzGradtageErsetzen(d, false))) } } } });
        DockPanel.SetDock(karte, Avalonia.Controls.Dock.Top); return new DockPanel { Children = { karte, body } };
    }
    async Task HzImportWaehlen(ProgramDocument d)
    {
        if (NurPersonSperre(HeizungKey, "Tabelle einlesen")) return;
        if (await PickMediaFile("hz-import", "Zählerstände oder Gradtage (CSV)", ["*.csv", "*.txt"]) is { } f) ProgramRun(HeizungKey, () => HzImport(d, f));
    }

    ProgramKiAction HzKiRaum => new(new AssistAction("raum.anlegen", "Einen neuen Raum anlegen: name, flaeche in m², optional wand und fenster in m², hoehe in m, innen in °C", ["raum", "zimmer", "anlegen", "heizlast", "fläche", "fenster", "außenwand", "büro"],
        [new AssistParam("name", "Name des Raums"), new AssistParam("flaeche", "Bodenfläche in m²"), new AssistParam("wand", "Außenwandfläche ohne Fenster in m²", Required: false), new AssistParam("fenster", "Fensterfläche in m²", Required: false), new AssistParam("hoehe", "Raumhöhe in m", Required: false), new AssistParam("innen", "Raumtemperatur in °C", Required: false)]),
        (d, a) => { var b = HzBuchVon(d); var r = Heizung.KiRaum(b, a); GeldSetzen(d, "Raum angelegt (KI)", Heizung.Json(b)); _hzRaum[d.Id] = r.Id; HzSetMode(d, 0); _progMsg[HeizungKey] = $"KI: Raum „{r.Name}“ angelegt. Die U-Werte kommen aus der Tabelle zum Baujahr."; },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ steht der Raum im Haus. Ein Rückgängig-Schritt nimmt ihn zurück." };

    public static string? HzKiCheck(JsonObject vorher, JsonObject nachher) => Heizung.KiPruefen(Heizung.Lesen(vorher), Heizung.Lesen(nachher));

    ProgramSpec HzSpec() => new(HeizungKey, HeizungStudio, "Heizung & Energie")
    {
        Sentence = "Heizlast je Raum überschlagen, Zählerstände auswerten und Heizarten oder Dämmung mit eigenen Preisen vergleichen.",
        Folder = "Heizung", FillHeight = true, GroupLevels = new() { ["Haus"] = 0, ["Vergleich"] = 0, ["Ansicht"] = 0 },
        Templates = [new("leer", "Mein Haus", "Mit dem ersten Raum oder Zähler beginnen", Heizung.Neu), new("beispiel", "Beispiel: Reihenhaus 1975", "Sechs Räume, Gas und Strom über drei Jahre", Heizung.Beispiel)],
        Ribbon =
        [
            ("Haus", [new ProgramCmd("hz-raum", "Raum hinzufügen", HzNeuerRaum, Primary: true) { NoKi = true }, new ProgramCmd("hz-zaehler", "Zähler hinzufügen", HzNeuerZaehler) { NoKi = true }, new ProgramCmd("hz-import", "Tabelle einlesen …", d => _ = HzImportWaehlen(d), Tip: "Zählerstände oder Gradtage als CSV") { NurPerson = true }]),
            ("Vergleich", [new ProgramCmd("hz-heizart", "Heizart hinzufügen", HzNeueHeizart) { NoKi = true }, new ProgramCmd("hz-massnahme", "Maßnahme hinzufügen", HzNeueMassnahme) { NoKi = true }]),
            ("Ansicht", [.. HzModes.Select((m, i) => new ProgramCmd("hz-v-" + i, m, d => HzSetMode(d, i)) { NoKi = true })]),
        ],
        MainStep = d => HzBuchVon(d) is var b && b.Raeume.Count == 0 ? "hz-raum" : b.Zaehler.Count == 0 ? "hz-zaehler" : b.Gradtage.Count == 0 ? "hz-import" : b.Massnahmen.Count == 0 ? "hz-massnahme" : "hz-v-3",
        Exports =
        [
            new("pdf", "Bericht (PDF)", ".pdf", (d, f) => RzAtomic(f, t => Heizung.Pdf(HzBuchVon(d), t))),
            new("staende", "Zählerstände (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Heizung.StaendeCsv(HzBuchVon(d)), new System.Text.UTF8Encoding(true)))),
            new("raeume", "Heizlast je Raum (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Heizung.RaeumeCsv(HzBuchVon(d)), new System.Text.UTF8Encoding(true)))),
        ],
        SimpleExports = 2, SimplePrefer = ["hz-raum", "hz-zaehler", "hz-import", "hz-massnahme"],
        KiActions = [HzKiRaum], KiCheck = HzKiCheck, KiLocked = [.. Heizung.Neu().Select(x => x.Key)],
        KiView = o => Heizung.Json(Heizung.KiSicht(Heizung.Lesen(o))), KiNurSicht = true, KiSichtExporte = ["raeume"],
        KiHint = "In „Heizung & Energie“ legst du mit „raum.anlegen“ genau einen Raum an: name, flaeche (m²), optional wand, fenster (m²), hoehe (m), innen (°C). Nur diese Felder, kein „bauteile“: Wand und Fenster legt Trendo daraus selbst an. Übernimm nur Zahlen aus dem Auftrag, erfinde keine. Zähler, Preise und vorhandene Räume änderst du nicht. „raum.anlegen“ ist der einzige Schritt: kein „dokument.setzen“ davor oder danach.",
        FirstStep = new("Ersten Raum anlegen", "Fläche, Wände und Fenster eintragen. Trendo rechnet die Heizlast und schlägt U-Werte zum Baujahr vor.", HzNeuerRaum, d => HzBuchVon(d) is { Raeume.Count: 0, Gradtage.Count: 0, Zaehler.Count: 0 }) { Befehl = "hz-raum" },
        Workspace = HzWorkspace, DataCheck = d => HzBuchVon(d), Properties = HzProperties,
        Status = d => { var b = HzBuchVon(d); var l = Heizung.Lasten(b); return $"{GeraeteText.Anzahl(b.Raeume.Count, "Raum", "Räume")} · {(l.Count > 0 ? HausZahl.Text(l.Sum(x => x.Summe) / 1000, 1) + " kW Heizlast (Überschlag)" : "noch keine Heizlast")} · {GeraeteText.Anzahl(b.Zaehler.Count, "Zähler", "Zähler")}"; },
        Help = "Räume: Baujahr und Auslegungs-Außentemperatur eintragen, dann je Raum Wände, Fenster, Dach oder Boden. Verbrauch: Zählerstände mit Datum; beim Zählerwechsel Endstand und neuen Anfangsstand eintragen. Mit Gradtagen rechnet Trendo milde und kalte Winter heraus. "
             + "Heizarten und Maßnahmen rechnen mit deinen Preisen. „Rechenwege“ zeigt jede Formel mit Quelle. " + Heizung.Hinweis,
    };

    // ---------------- Arbeitsfläche ----------------

    Control HzWorkspace(ProgramDocument d)
    {
        var b = HzBuchVon(d); var mode = _hzMode.GetValueOrDefault(d.Id);
        Control body = mode switch { 1 => HzMitFrage(d, b, HzVerbrauch(d, b)), 2 => HzHeizarten(d, b), 3 => HzMassnahmen(d, b), 4 => GeldKarte(HausRollen(new StackPanel { Spacing = Raster.A16, MaxWidth = 820, HorizontalAlignment = HorizontalAlignment.Left, Children = { HausQuellen("hz-quellen", HzTabellen.Quellen), HausText(Heizung.Hinweis, Muted) } })), _ => HzRaeume(d, b) };
        var g = WorkSurface.Mark(GtRahmen("hz-work", HeizungKey, "hz", GtAnsichten(HeizungKey, "hz", HzModes, mode, i => HzSetMode(d, i)), body), "Raumliste mit Bauteilen und Heizlast, Verbrauch im Jahresverlauf und Vergleich (wie Heizlast-Rechner und Energiekonten)");
        BueroFileDrop(g, HeizungKey, f => Path.GetExtension(f).ToLowerInvariant() is ".csv" or ".txt", "Zählerstände oder Gradtage (CSV)", (doc, files) => ProgramRun(HeizungKey, () => { foreach (var f in files) HzImport(doc, f); }));
        return g;
    }

    Control HzRaeume(ProgramDocument d, HzBuch b)
    {
        var sel = HzRaumVon(d, b); var lasten = Heizung.Lasten(b);
        var kopf = new WrapPanel { Name = "hz-haus" };
        kopf.Children.Add(HausWahl(HeizungKey, "hz-klasse", "Baujahr", HzTabellen.Klassen, b.Klasse, i => { List<string> offen = []; HzAendern(d, "Baujahr geändert", x => offen = Heizung.KlasseSetzen(x, i)); _progMsg[HeizungKey] = offen.Count == 0 ? "U-Werte an das Baujahr angepasst." : $"Ohne Tabellenwert, bitte selbst eintragen: {string.Join(", ", offen.Distinct())}."; }, 130));
        kopf.Children.Add(HausFeld(HeizungKey, "hz-aussen", "Auslegung außen °C", b.Aussen is { } a ? HausZahl.Feld(a) : "", v => HzAendern(d, "Außentemperatur", x => x.Aussen = v.Trim().Length == 0 ? null : HausZahl.Lesen(v, "Außentemperatur", -30, 10)), 120));
        kopf.Children.Add(HausFeld(HeizungKey, "hz-flaeche", "Wohnfläche m²", HausZahl.Feld(b.Wohnflaeche), v => HzAendern(d, "Wohnfläche", x => x.Wohnflaeche = HausZahl.Lesen(v, "Wohnfläche", 0, 10000)), 100));
        kopf.Children.Add(HausFeld(HeizungKey, "hz-vorlauf", "Vorlauf °C", HausZahl.Feld(b.Vorlauf), v => HzAendern(d, "Vorlauf", x => { var t = HausZahl.Lesen(v, "Vorlauf", 25, 90); x.Vorlauf = t >= x.Ruecklauf ? t : throw new ArgumentException("Der Vorlauf muss wärmer als der Rücklauf sein."); }), 80));
        kopf.Children.Add(HausFeld(HeizungKey, "hz-ruecklauf", "Rücklauf °C", HausZahl.Feld(b.Ruecklauf), v => HzAendern(d, "Rücklauf", x => { var t = HausZahl.Lesen(v, "Rücklauf", 20, 90); x.Ruecklauf = t <= x.Vorlauf ? t : throw new ArgumentException("Der Rücklauf muss kälter als der Vorlauf sein."); }), 80));
        if (lasten.Count > 0)
        {
            kopf.Children.Add(GeldKennzahl("hz-summe", "Heizlast (Überschlag)", HausZahl.Text(lasten.Sum(l => l.Summe) / 1000, 1) + " kW", TextAkzent)); // T-0830e: Gold als Schrift im hellen Design dunkler
            if (Heizung.LastAusVerbrauch(b) is { } g) kopf.Children.Add(GeldKennzahl("hz-probe", "Gegenprobe Verbrauch", HausZahl.Text(g / 1000, 1) + " kW"));
        }
        var links = new StackPanel { Name = "hz-liste", Spacing = 2 };
        if (b.Raeume.Count == 0) links.Children.Add(P("Noch kein Raum. Menü „Haus“, „Raum hinzufügen“.", Muted));
        for (var i = 0; i < b.Raeume.Count; i++)
        {
            var r = b.Raeume[i]; var l = lasten.FirstOrDefault(x => x.Raum == r); var knapp = l is { Heizkoerper: > 0 } && l.Heizkoerper < l.Summe;
            var unter = l is null ? $"{HausZahl.Text(r.Flaeche, 1)} m²" : $"{HausZahl.Text(l.Summe, 0)} W" + (knapp ? " · Heizkörper zu klein" : r.Flaeche > 0 ? $" · {HausZahl.Text(l.Summe / r.Flaeche, 0)} W/m²" : "");
            links.Children.Add(GtListenZeile("hz-raum-" + i, r.Name, unter, r == sel, knapp, $"{r.Name}, {unter}", () => { _hzRaum[d.Id] = r.Id; Show(HeizungKey); }));
        }
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*") }; grid.Children.Add(kopf);
        Control body = GtZweiSpalten("hz", links, sel is null ? P("Leg einen Raum an.", Muted) : HzRaumDetail(d, b, sel, lasten.FirstOrDefault(l => l.Raum == sel)), 250); Grid.SetRow(body, 1); grid.Children.Add(body);
        return grid;
    }

    Control HzRaumDetail(ProgramDocument d, HzBuch b, HzRaum r, HzRaumlast? last)
    {
        var id = r.Id; void R(string label, Action<HzRaum> tu) => HzAendern(d, label, x => tu(x.Raeume.First(q => q.Id == id)));
        void T(string tid, string label, Action<HzBauteil> tu) => R(label, q => tu(q.Bauteile.First(t => t.Id == tid)));
        var sp = new StackPanel { Name = "hz-detail", Spacing = Raster.A8 };
        sp.Children.Add(new WrapPanel { Children = {
            HausFeld(HeizungKey, "hz-r-name", "Raum", r.Name, v => R("Raum umbenannt", q => q.Name = GeraeteRechte.Einzeilig(v, 60) is { Length: > 0 } n ? n : throw new ArgumentException("Der Name fehlt.")), 160),
            HausFeld(HeizungKey, "hz-r-flaeche", "Fläche m²", HausZahl.Feld(r.Flaeche), v => R("Fläche", q => q.Flaeche = HausZahl.Lesen(v, "Fläche", 0, 1000)), 80),
            HausFeld(HeizungKey, "hz-r-hoehe", "Höhe m", HausZahl.Feld(r.Hoehe), v => R("Höhe", q => q.Hoehe = HausZahl.Lesen(v, "Höhe", 1.5, 10)), 70),
            HausFeld(HeizungKey, "hz-r-innen", "Innen °C", HausZahl.Feld(r.Innen), v => R("Temperatur", q => q.Innen = HausZahl.Lesen(v, "Innentemperatur", 5, 30)), 70),
            HausFeld(HeizungKey, "hz-r-luft", "Luftwechsel je Stunde", HausZahl.Feld(r.Luftwechsel), v => R("Luftwechsel", q => q.Luftwechsel = HausZahl.Lesen(v, "Luftwechsel", 0, 10)), 130),
            HausFeld(HeizungKey, "hz-r-hk", "Heizkörper W bei 75/65/20", HausZahl.Feld(r.HeizkoerperW), v => R("Heizkörper", q => q.HeizkoerperW = HausZahl.Lesen(v, "Heizkörper", 0, 50000)), 160) } });
        if (last is null) sp.Children.Add(GtZeile("hz-ohne", "Trag oben die Auslegungs-Außentemperatur deines Orts ein. Sie steht im Heizlast-Nachweis oder beim Fachbetrieb.", false));
        else
        {
            sp.Children.Add(HausText($"{HausZahl.Text(last.Summe, 0)} W Heizlast: {HausZahl.Text(last.Transmission, 0)} W durch Bauteile, {HausZahl.Text(last.Lueftung, 0)} W durch Lüften", fett: true, name: "hz-last"));
            if (last.Heizkoerper > 0) sp.Children.Add(GtZeile("hz-hk", $"Die Heizkörper geben bei {HausZahl.Text(b.Vorlauf, 0)}/{HausZahl.Text(b.Ruecklauf, 0)} °C {HausZahl.Text(last.Heizkoerper, 0)} W ab. {(last.Heizkoerper >= last.Summe ? "Das reicht." : "Das reicht am kältesten Tag nicht.")}", last.Heizkoerper >= last.Summe));
        }
        var arten = HzTabellen.Arten; var namen = arten.Select(a => a.Name).ToArray(); var k = 0;
        foreach (var t in r.Bauteile)
        {
            var tid = t.Id; var n = k++;
            sp.Children.Add(new WrapPanel { Name = "hz-teil-" + n, Children = {
                HausWahl(HeizungKey, "hz-t-art-" + n, "Bauteil", namen, Array.FindIndex(arten, a => a.Id == t.Art), i => HzAendern(d, "Bauteil geändert", x => { var q = x.Raeume.First(z => z.Id == id).Bauteile.First(z => z.Id == tid); var neu = Heizung.NeuesBauteil(x, arten[i].Id, q.Flaeche); if (neu.Art != "eigen") (q.U, q.Grenze) = (neu.U, neu.Grenze); (q.Art, q.Name) = (neu.Art, neu.Name); }), 270),
                HausFeld(HeizungKey, "hz-t-flaeche-" + n, "Fläche m²", HausZahl.Feld(t.Flaeche), v => T(tid, "Fläche", q => q.Flaeche = HausZahl.Lesen(v, "Fläche", 0, 2000)), 80),
                HausFeld(HeizungKey, "hz-t-u-" + n, "U-Wert", HausZahl.Feld(t.U), v => T(tid, "U-Wert", q => q.U = HausZahl.Lesen(v, "U-Wert", 0.05, 8)), 70),
                HausWahl(HeizungKey, "hz-t-grenze-" + n, "Grenzt", HzTabellen.Grenzen.Select(g => g.Name).ToArray(), Array.FindIndex(HzTabellen.Grenzen, g => g.Id == t.Grenze), i => T(tid, "Lage", q => q.Grenze = HzTabellen.Grenzen[i].Id), 190),
                HausZeilenKnopf("hz-t-weg-" + n, "Entfernen", () => ProgramRun(HeizungKey, () => R("Bauteil entfernt", q => q.Bauteile.RemoveAll(z => z.Id == tid)))) } });
        }
        sp.Children.Add(new WrapPanel { Children = {
            GeldKnopf("hz-t-wand", "Wand hinzufügen", () => ProgramRun(HeizungKey, () => HzTeil(d, id, "wand-massiv", 10))), GeldKnopf("hz-t-fenster", "Fenster hinzufügen", () => ProgramRun(HeizungKey, () => HzTeil(d, id, "fenster-kunststoff", 1.5))),
            GeldKnopf("hz-t-boden", "Boden hinzufügen", () => ProgramRun(HeizungKey, () => HzTeil(d, id, "keller-beton", r.Flaeche))), GeldKnopf("hz-t-dach", "Dach oder Decke hinzufügen", () => ProgramRun(HeizungKey, () => HzTeil(d, id, "dach-holz", r.Flaeche))),
            GeldKnopf("hz-r-weg", "Raum löschen", () => ProgramRun(HeizungKey, () => HzAendern(d, "Raum gelöscht", x => x.Raeume.RemoveAll(q => q.Id == id)))) } });
        return sp;
    }
    static void HzTeil(ProgramDocument d, string raum, string art, double flaeche) => HzAendern(d, "Bauteil hinzugefügt", x => x.Raeume.First(q => q.Id == raum).Bauteile.Add(Heizung.NeuesBauteil(x, art, flaeche)));

    Control HzVerbrauch(ProgramDocument d, HzBuch b)
    {
        if (HzZaehlerVon(d, b) is not { } z) return GeldKarte(P("Noch kein Zähler. Menü „Haus“, „Zähler hinzufügen“ oder eine CSV-Datei hierher ziehen.", Muted));
        var id = z.Id; void Z(string label, Action<HzZaehler> tu) => HzAendern(d, label, x => tu(x.Zaehler.First(q => q.Id == id)));
        var jahre = Heizung.Jahre(b, z); var jahr = jahre.Any(j => j.Jahr == _hzJahr.GetValueOrDefault(d.Id)) ? _hzJahr[d.Id] : jahre.LastOrDefault(j => j.Tage > 31)?.Jahr ?? jahre.LastOrDefault()?.Jahr ?? DateTime.Today.Year;
        var links = new StackPanel { Name = "hz-staende", Spacing = Raster.A8 };
        links.Children.Add(HausWahl(HeizungKey, "hz-z-wahl", "Zähler", b.Zaehler.Select(x => x.Name).ToArray(), b.Zaehler.IndexOf(z), i => _hzZaehler[d.Id] = b.Zaehler[i].Id, 280));
        links.Children.Add(new WrapPanel { Children = {
            HausFeld(HeizungKey, "hz-z-name", "Name", z.Name, v => Z("Zähler umbenannt", q => q.Name = GeraeteRechte.Einzeilig(v, 60) is { Length: > 0 } n ? n : throw new ArgumentException("Der Name fehlt.")), 140),
            HausWahl(HeizungKey, "hz-z-energie", "Energie", HzTabellen.Energien.Select(e => e.Name).ToArray(), Array.FindIndex(HzTabellen.Energien, e => e.Name == z.Energie), i => Z("Energie", q => { var e = HzTabellen.Energien[i]; (q.Energie, q.Einheit, q.KwhJeEinheit) = (e.Name, e.Einheit, e.Kwh); if (e.Name == "Strom") q.Heizung = false; }), 125),
            HausFeld(HeizungKey, "hz-z-kwh", "kWh je " + z.Einheit, HausZahl.Feld(z.KwhJeEinheit), v => Z("Umrechnung", q => q.KwhJeEinheit = HausZahl.Lesen(v, "kWh je Einheit", 0.01, 1000)), 80), HausHaken(HeizungKey, "hz-z-heizung", "Heizt das Haus", z.Heizung, v => Z("Heizungszähler", q => q.Heizung = v)) } });
        if (Heizung.IstGas(z)) links.Children.Add(HausWahl(HeizungKey, "hz-z-brennwert", "kWh gerechnet mit", ["Heizwert", "Brennwert (steht auf der Rechnung)"], z.Brennwert ? 1 : 0, i => Z("Heizwert oder Brennwert", q => q.Brennwert = i == 1), 280));
        if (Heizung.IstGas(z) && z.Brennwert && HzTabellen.Energien.Any(e => e.Name == z.Energie && e.Kwh == z.KwhJeEinheit)) links.Children.Add(HausText($"{HausZahl.Text(z.KwhJeEinheit)} kWh je m³ ist der Heizwert. Trag den Wert aus der Rechnung ein: Brennwert mal Zustandszahl.", K4Warn, Schrift.Hilfe, name: "hz-z-brennwert-hinweis"));
        if (z is { Energie: "Strom", Heizung: true }) links.Children.Add(HausWahl(HeizungKey, "hz-z-wp", "Der Strom heizt", ["mit Wärmepumpe", "direkt, z. B. Nachtspeicher"], z.Waermepumpe ? 0 : 1, i => Z("Art der Stromheizung", q => q.Waermepumpe = i == 0), 280));
        var datum = new TextBox { Name = "hz-s-datum", Width = 100, Text = DateTime.Today.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) }; var stand = new TextBox { Name = "hz-s-stand", Width = 90 }; var neu = new TextBox { Name = "hz-s-neu", Width = 120 };
        AutomationProperties.SetName(datum, "Datum"); AutomationProperties.SetName(stand, "Stand"); AutomationProperties.SetName(neu, "Neuer Zähler ab"); ToolTip.SetTip(neu, "Nur beim Zählerwechsel: Anfangsstand des neuen Zählers");
        void Eintragen() => ProgramRun(HeizungKey, () =>
        {
            var tag = GeldDatum(datum.Text ?? "", "Datum"); var s = HausZahl.Lesen(stand.Text, "Stand", 0, 1e9); double? anfang = string.IsNullOrWhiteSpace(neu.Text) ? null : HausZahl.Lesen(neu.Text, "Neuer Zähler ab", 0, 1e9);
            Z("Zählerstand", q => { if (q.Staende.Any(x => BizJson.Datum(x.Datum) == tag)) throw new ArgumentException($"Für den {BizJson.Text(tag)} gibt es schon einen Stand."); q.Staende.Add(new() { Datum = BizJson.Iso(tag), Stand = s, NeuerAnfang = anfang }); q.Staende = [.. q.Staende.OrderBy(x => BizJson.Datum(x.Datum))]; });
            _progMsg[HeizungKey] = "Zählerstand gespeichert.";
        });
        OnEnter(stand, Eintragen); OnEnter(neu, Eintragen);
        links.Children.Add(new WrapPanel { Children = { GeldBeschriftet("Datum", datum), GeldBeschriftet("Stand " + z.Einheit, stand), GeldBeschriftet("Neuer Zähler ab", neu), HausZeilenKnopf("hz-s-plus", "Eintragen", Eintragen) } });
        var nr = 0;
        foreach (var s in z.Staende.AsEnumerable().Reverse())
        {
            var weg = GeldKnopf("hz-s-weg-" + nr++, "Löschen", () => ProgramRun(HeizungKey, () => Z("Stand gelöscht", q => q.Staende.RemoveAll(x => x.Datum == s.Datum)))); DockPanel.SetDock(weg, Avalonia.Controls.Dock.Right);
            var t = HausText($"{BizJson.TextOf(s.Datum)}: {HausZahl.Text(s.Stand)} {z.Einheit}" + (s.NeuerAnfang is { } n ? $", neuer Zähler ab {HausZahl.Text(n)}" : "")); t.VerticalAlignment = VerticalAlignment.Center;
            links.Children.Add(new DockPanel { Children = { weg, t } });
        }
        links.Children.Add(GeldKnopf("hz-z-weg", "Zähler löschen", () => ProgramRun(HeizungKey, () => HzAendern(d, "Zähler gelöscht", x => x.Zaehler.RemoveAll(q => q.Id == id)))));

        var rechts = new StackPanel { Name = "hz-auswertung", Spacing = Raster.A12 };
        foreach (var f in Heizung.Abschnitte(z).Fehler) rechts.Children.Add(GtZeile("hz-fehler", f, false));
        if (jahre.Count == 0) rechts.Children.Add(P("Ab zwei Zählerständen zeigt Trendo den Verbrauch.", Muted));
        else
        {
            rechts.Children.Add(HausWahl(HeizungKey, "hz-jahr", "Jahr", jahre.Select(j => j.Jahr.ToString(CultureInfo.InvariantCulture)).ToArray(), jahre.FindIndex(j => j.Jahr == jahr), i => _hzJahr[d.Id] = jahre[i].Jahr, 110));
            var c = new BarChart { Name = "hz-diagramm", Height = 220, Labels = ["Jan", "Feb", "Mär", "Apr", "Mai", "Jun", "Jul", "Aug", "Sep", "Okt", "Nov", "Dez"], Foreground = Muted };
            if (jahre.Any(j => j.Jahr == jahr - 1)) c.Series.Add(((jahr - 1).ToString(CultureInfo.InvariantCulture), "#7C8794", Heizung.Monate(z, jahr - 1).Monate)); c.Series.Add((jahr.ToString(CultureInfo.InvariantCulture), "#D4A017", Heizung.Monate(z, jahr).Monate));
            AutomationProperties.SetName(c, $"Verbrauch {jahr} in kWh je Monat"); rechts.Children.Add(c);
            rechts.Children.Add(HausText($"kWh je Monat. Gold: {jahr}{(c.Series.Count > 1 ? $", grau: {jahr - 1}" : "")}. Zwischen zwei Ständen gleichmäßig verteilt.", Muted, Schrift.Hilfe));
            rechts.Children.Add(HausTabelle("hz-jahre", "*,1.4*,1.2*,*,1.6*", "lrrrr", ["Jahr", "erfasste Tage", "kWh", "Faktor", "wetterbereinigt kWh"], jahre.Select(j => new[] { j.Jahr.ToString(CultureInfo.InvariantCulture), $"{j.Tage} von {j.TageImJahr}", HausZahl.Text(j.Kwh, 0), j.Faktor is { } f ? HausZahl.Text(f) : "–", j.Bereinigt is { } w ? HausZahl.Text(w, 0) : "–" })));
        }
        if (z.Heizung)
        {
            rechts.Children.Add(H("Gradtage (Gt20/15)", Schrift.Zwischentitel)); var reihe = new WrapPanel();
            foreach (var g in b.Gradtage) { var j = g.Jahr; reihe.Children.Add(HausFeld(HeizungKey, "hz-g-" + j, j.ToString(CultureInfo.InvariantCulture), HausZahl.Feld(g.Wert), v => HzAendern(d, "Gradtage", x => { if (v.Trim().Length == 0) { if (!OffeneEingaben.Zwischen) x.Gradtage.RemoveAll(q => q.Jahr == j); } else x.Gradtage.First(q => q.Jahr == j).Wert = HausZahl.Lesen(v, "Gradtage", 1, 12000); }), 80)); }
            if (jahre.FirstOrDefault(j => b.Gradtage.All(g => g.Jahr != j.Jahr)) is { } fehlt) reihe.Children.Add(HausFeld(HeizungKey, "hz-g-neu", $"{fehlt.Jahr} ergänzen", "", v => HzAendern(d, "Gradtage", x => { x.Gradtage.Add(new() { Jahr = fehlt.Jahr, Wert = HausZahl.Lesen(v, "Gradtage", 1, 12000) }); x.Gradtage = [.. x.Gradtage.OrderBy(q => q.Jahr)]; }), 110));
            reihe.Children.Add(HausFeld(HeizungKey, "hz-g-mittel", "Langjähriges Mittel", b.GradMittel is { } m ? HausZahl.Feld(m) : "", v => HzAendern(d, "Mittel", x => x.GradMittel = v.Trim().Length == 0 ? null : HausZahl.Lesen(v, "Mittel", 1, 12000)), 130));
            reihe.Children.Add(HausFeld(HeizungKey, "hz-ww", "Warmwasser kWh im Jahr", b.WarmwasserKwh is { } w2 ? HausZahl.Feld(w2) : "", v => HzAendern(d, "Warmwasser", x => x.WarmwasserKwh = v.Trim().Length == 0 ? null : HausZahl.Lesen(v, "Warmwasser", 0, 100000)), 200));
            rechts.Children.Add(reihe); rechts.Children.Add(HausHaken(HeizungKey, "hz-ww-an", "Warmwasser kommt aus der Heizung", b.Warmwasser, v => HzAendern(d, "Warmwasser", x => x.Warmwasser = v)));
            var heizt = b.Zaehler.Where(x => x.Heizung).ToList(); var ueber = Heizung.WarmwasserUeber(b, jahr);
            if (b.Warmwasser && heizt.Count > 1) rechts.Children.Add(HausWahl(HeizungKey, "hz-ww-zaehler", "Warmwasser läuft über", heizt.Select(x => x.Name).ToArray(), heizt.FindIndex(x => x.Id == (b.WarmwasserZaehler.Length > 0 ? b.WarmwasserZaehler : ueber?.Id)), i => HzAendern(d, "Warmwasser", x => x.WarmwasserZaehler = heizt[i].Id), 280));
            rechts.Children.Add(HausText($"{(b.Warmwasser && ueber is not null && ueber != z ? $"Das Warmwasser ist {jahr} schon bei „{ueber.Name}“ abgezogen." : $"Gerechnet mit {HausZahl.Text(Heizung.WarmwasserJahr(b, z, jahr), 0)} kWh Warmwasser.")} Leeres Mittel: Durchschnitt der Jahre oben. Gradtage gibt es beim Deutschen Wetterdienst, auch als CSV.", Muted, Schrift.Hilfe));
        }
        return GtZweiSpalten("hz-v", links, rechts, 370);
    }

    Control HzHeizarten(ProgramDocument d, HzBuch b)
    {
        var sp = new StackPanel { Name = "hz-heizarten", Spacing = Raster.A12 }; var q = Heizung.Nutzwaerme(b); var energien = HzTabellen.Energien.Select(e => e.Name).ToArray();
        sp.Children.Add(HausText(q is { } w ? $"Dein Haus braucht rund {HausZahl.Text(w, 0)} kWh Wärme im Jahr (aus dem bereinigten Verbrauch)." : "Für den Vergleich braucht es ein volles Verbrauchsjahr und seine Gradtage. Beides trägst du unter „Verbrauch“ ein.", q is null ? K4Warn : Text, fett: true, name: "hz-bedarf"));
        if (q is { } nutz && b.Heizarten.Count > 0)
            sp.Children.Add(HausTabelle("hz-vergleich", "2*,*,*,1.3*,*", "lrrrr", ["Heizart", "Energie kWh", "Betrieb €/Jahr", "mit Anschaffung €/Jahr", "CO2 kg/Jahr"], b.Heizarten.Select(h => Heizung.Vergleich(h, nutz)).Select(v => new[] { v.Art.Name, HausZahl.Text(v.Energie, 0), v.PreisFehlt ? "Preis fehlt" : HausZahl.Text(v.Betrieb, 0), v.PreisFehlt ? "–" : HausZahl.Text(v.Gesamt, 0), v.Co2Kg is { } c ? HausZahl.Text(c, 0) : "je nach Netz" })));
        var i = 0;
        foreach (var h in b.Heizarten)
        {
            var id = h.Id; var n = i++; void A(string l, Action<HzHeizart> tu) => HzAendern(d, l, x => tu(x.Heizarten.First(y => y.Id == id))); Control F(string name, string label, double wert, double min, double max, Action<HzHeizart, double> setz, double br) => HausFeld(HeizungKey, $"hz-a-{name}-{n}", label, HausZahl.Feld(wert), v => A(label, y => setz(y, HausZahl.Lesen(v, label, min, max))), br);
            sp.Children.Add(new WrapPanel { Children = {
                HausFeld(HeizungKey, "hz-a-name-" + n, Heizung.Heute(b) == h ? "Heizung heute" : "Heizart", h.Name, v => A("Heizart umbenannt", y => y.Name = GeraeteRechte.Einzeilig(v, 60)), 160), HausWahl(HeizungKey, "hz-a-energie-" + n, "Energie", energien, Array.IndexOf(energien, h.Energie), k => A("Energie", y => y.Energie = energien[k]), 125),
                F("faktor", "Wirkungsgrad oder JAZ", h.Faktor, 0.1, 10, (y, v) => y.Faktor = v, 140), F("preis", "Preis ct/kWh", h.PreisCt, 0, 500, (y, v) => y.PreisCt = v, 90), F("grund", "Fix €/Jahr", h.GrundEuro, 0, 100000, (y, v) => y.GrundEuro = v, 80), F("invest", "Anschaffung €", h.InvestEuro, 0, 1e6, (y, v) => y.InvestEuro = v, 100), F("jahre", "Nutzung Jahre", h.Jahre, 1, 60, (y, v) => y.Jahre = v, 90),
                HausZeilenKnopf("hz-a-weg-" + n, "Entfernen", () => ProgramRun(HeizungKey, () => HzAendern(d, "Heizart entfernt", x => x.Heizarten.RemoveAll(y => y.Id == id)))) } });
        }
        sp.Children.Add(GeldKnopf("hz-a-plus", "Heizart hinzufügen", () => ProgramRun(HeizungKey, () => HzNeueHeizart(d))));
        sp.Children.Add(HausText("Preise trägst du selbst ein. Bei einer Wärmepumpe steht hier die Jahresarbeitszahl aus dem Angebot.", Muted, Schrift.Hilfe));
        return GeldKarte(HausRollen(sp), "hz-heizarten-karte");
    }

    Control HzMassnahmen(ProgramDocument d, HzBuch b)
    {
        var sp = new StackPanel { Name = "hz-massnahmen", Spacing = Raster.A12 }; var arten = HzTabellen.Arten.Where(a => b.Raeume.Any(r => r.Bauteile.Any(t => t.Art == a.Id)) || b.Massnahmen.Any(m => m.Art == a.Id)).ToArray(); var i = 0;
        if (b.Massnahmen.Count == 0) sp.Children.Add(P("Noch keine Maßnahme. Füge eine Dämmung oder neue Fenster hinzu.", Muted));
        else sp.Children.Add(HausTabelle("hz-wirkung", "2*,*,1.3*,*,*,1.2*", "lrrrrr", ["Maßnahme", "Fläche m²", "U vorher / nachher", "kWh/Jahr", "€/Jahr", "bezahlt nach"], b.Massnahmen.Select(m => Heizung.Wirkung(b, m)).Select(w => new[] { w.Massnahme.Name, HausZahl.Text(w.Flaeche, 1), $"{HausZahl.Text(w.UAlt)} / {HausZahl.Text(w.UNeu)}", HausZahl.Text(w.SparKwh, 0), w.SparEuro is { } e ? HausZahl.Text(e, 0) : "–", w.Jahre is { } j ? HausZahl.Text(j, 0) + " Jahren" : "–" })));
        foreach (var t in b.Massnahmen.Select(m => Heizung.Wirkung(b, m).Hinweis).Where(h => h.Length > 0).Distinct()) sp.Children.Add(GtZeile("hz-m-hinweis", t, false));
        foreach (var m in b.Massnahmen)
        {
            var id = m.Id; var n = i++; void A(string l, Action<HzMassnahme> tu) => HzAendern(d, l, x => tu(x.Massnahmen.First(y => y.Id == id))); Control F(string name, string label, double wert, double min, double max, Action<HzMassnahme, double> setz, double br) => HausFeld(HeizungKey, $"hz-m-{name}-{n}", label, HausZahl.Feld(wert), v => A(label, y => setz(y, HausZahl.Lesen(v, label, min, max))), br);
            var zeile = new WrapPanel { Children = { HausFeld(HeizungKey, "hz-m-name-" + n, "Maßnahme", m.Name, v => A("Maßnahme umbenannt", y => y.Name = GeraeteRechte.Einzeilig(v, 60)), 170), HausWahl(HeizungKey, "hz-m-art-" + n, "Bauteil", arten.Select(a => a.Name).ToArray(), Array.FindIndex(arten, a => a.Id == m.Art), k => A("Bauteil", y => y.Art = arten[k].Id), 270) } };
            if (m.NeuU > 0) zeile.Children.Add(F("u", "Neuer U-Wert", m.NeuU, 0, 5, (y, v) => y.NeuU = v, 90));
            else { zeile.Children.Add(F("dicke", "Dämmung cm", m.DickeCm, 0, 60, (y, v) => y.DickeCm = v, 90)); zeile.Children.Add(F("lambda", "λ W/mK", m.Lambda, 0.005, 1, (y, v) => y.Lambda = v, 80)); }
            zeile.Children.Add(F("kosten", "Kosten €", m.KostenEuro, 0, 1e6, (y, v) => y.KostenEuro = v, 90)); zeile.Children.Add(HausZeilenKnopf("hz-m-weg-" + n, "Entfernen", () => ProgramRun(HeizungKey, () => HzAendern(d, "Maßnahme entfernt", x => x.Massnahmen.RemoveAll(y => y.Id == id))))); sp.Children.Add(zeile);
        }
        sp.Children.Add(GeldKnopf("hz-m-plus", "Maßnahme hinzufügen", () => ProgramRun(HeizungKey, () => HzNeueMassnahme(d))));
        sp.Children.Add(HausText("Überschlag ohne Sonne und Wärme von Geräten. Die echte Ersparnis ist meist kleiner. Mehrere Maßnahmen einzeln gerechnet, nicht zusammen.", Muted, Schrift.Hilfe));
        return GeldKarte(HausRollen(sp), "hz-massnahmen-karte");
    }

    Control HzProperties(ProgramDocument d)
    {
        var b = HzBuchVon(d); var sp = new StackPanel { Spacing = Raster.A8 };
        sp.Children.Add(HausFeld(HeizungKey, "hz-titel", "Titel im Bericht", b.Titel, v => HzAendern(d, "Titel", x => x.Titel = GeraeteRechte.Einzeilig(v, 100)), 200));
        sp.Children.Add(HausFeld(HeizungKey, "hz-exponent", "Heizkörper-Exponent n", HausZahl.Feld(b.Exponent), v => HzAendern(d, "Exponent", x => x.Exponent = HausZahl.Lesen(v, "Exponent", 1, 1.6)), 80));
        sp.Children.Add(P(Heizung.Hinweis, Muted)); return sp;
    }
}
