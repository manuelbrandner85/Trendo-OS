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
using Trendo.Core.Wissen;

namespace Trendo.App;

/// <summary>T-0823c (Etappe 0.9.140 „Technik“): Studio „Renovieren &amp; Material“ (STUDIO-RENOVATE-01) als Programm der Hülle. Raumblatt wie im Handwerker-Aufmaß: links Maße, Schrägen, Fenster und Türen,
/// in der Mitte Zeichnung oder Verlegeplan mit Rechenweg, rechts die Arbeiten mit Material, Packungen und eigenen Preisen; dazu Einkaufsliste, Ablauf und Quellen. Kern: <see cref="Renovieren"/>.</summary>
public partial class MainWindow
{
    public const string RenoKey = "renovieren-programm";
    public const string RenoStudio = "STUDIO-RENOVATE-01";
    static readonly (string Id, string Name)[] ReAnsichten = [("raum", "Räume"), ("einkauf", "Einkaufsliste"), ("ablauf", "Ablauf"), ("quellen", "Quellen")];

    private void InitRenovieren() => RegisterProgram(FachTabs, ReSpec(), "renovieren", "renovierung", "tapete", "tapezieren", "streichen", "wandfarbe", "fliesen", "laminat", "parkett", "putz", "sockelleisten", "aufmaß", "materialbedarf", "verschnitt");

    // ---------------- Zustand ----------------

    public static RenoBuch ReBuch(ProgramDocument d) => Renovieren.Lesen(d.Data);

    static T ReAendern<T>(ProgramDocument d, string label, Func<RenoBuch, T> f)
    {
        var b = ReBuch(d); var r = f(b); if (Renovieren.Problem(b) is { } p) throw new ArgumentException(p);
        GeldSetzen(d, label, Renovieren.Json(b)); return r;
    }
    static void ReTun(ProgramDocument d, string label, Action<RenoBuch> f) => ReAendern(d, label, b => { f(b); return 0; });
    static void ReRaum(ProgramDocument d, string label, Action<RenoRaum> f) => ReTun(d, label, b => f(Renovieren.Aktiver(b) ?? throw new InvalidOperationException("Leg zuerst einen Raum an.")));
    static void ReArbeit(ProgramDocument d, string label, Action<RenoArbeit> f) => ReTun(d, label, b => f(Renovieren.AktiveArbeit(b) ?? throw new InvalidOperationException("Leg zuerst eine Arbeit an.")));

    public void ReZeige(ProgramDocument d, string ansicht) => ReTun(d, "Ansicht", b => b.Ansicht = ansicht);

    public RenoRaum ReNeuerRaum(ProgramDocument d)
    {
        var r = ReAendern(d, "Raum angelegt", b => { b.Ansicht = "raum"; return Renovieren.NeuerRaum(b, "Raum", 400, 350, 250); });
        _progMsg[RenoKey] = $"„{r.Name}“ angelegt. Trag links deine Maße ein."; HausFokus("re-l"); return r;
    }

    public void ReRaumWeg(ProgramDocument d)
    {
        var r = Renovieren.Aktiver(ReBuch(d)) ?? throw new InvalidOperationException("Es gibt keinen Raum.");
        ReTun(d, "Raum entfernt", b => { b.Raeume.RemoveAll(x => x.Id == r.Id); b.Aktiv = b.AktiveArbeit = ""; }); _progMsg[RenoKey] = $"„{r.Name}“ entfernt. Strg+Z holt ihn zurück.";
    }

    public void ReNeueArbeit(ProgramDocument d, string art)
    {
        ReTun(d, "Arbeit angelegt", b =>
        {
            var r = Renovieren.Aktiver(b) ?? throw new InvalidOperationException("Leg zuerst einen Raum an."); if (r.Arbeiten.Count >= Renovieren.MaxArbeiten) throw new InvalidOperationException($"Höchstens {Renovieren.MaxArbeiten} Arbeiten je Raum.");
            var a = Renovieren.Neu(art);
            // gleiche Arbeit aus einem anderen Raum übernehmen: Packungen und Preise muss niemand zweimal eintragen
            if (b.Raeume.SelectMany(x => x.Arbeiten).LastOrDefault(x => x.Art == art) is { } alt) { var id = a.Id; a = BizJson.Clone(alt); a.Id = id; }
            r.Arbeiten.Add(a); b.Aktiv = r.Id; b.AktiveArbeit = a.Id; b.Ansicht = "raum";
        });
        _progMsg[RenoKey] = $"{Renovieren.ArtName(art)} angelegt. Prüf rechts die Angaben mit deiner Packung.";
    }

    public void ReGrundriss(ProgramDocument d)
    {
        var plan = ProgramActive(AK) ?? ProgramDocs(AK).FirstOrDefault() ?? throw new InvalidOperationException("Öffne zuerst deinen Grundriss in „Wohnung planen“. Dann übernimmt Trendo die Räume von dort.");
        var n = ReAendern(d, "Räume übernommen", b => { b.Ansicht = "raum"; return Renovieren.AusGrundriss(b, plan.Data); });
        _progMsg[RenoKey] = $"{(n == 1 ? "1 Raum" : n + " Räume")} aus „{plan.Title}“ übernommen. Der Grundriss dort bleibt unverändert.";
    }

    public void ReEinlesen(ProgramDocument d, string file)
    {
        var text = GtTextDatei(file, [".csv", ".txt"], 2_000_000); var (neu, weg) = ReAendern(d, "Räume eingelesen", b => { b.Ansicht = "raum"; return Renovieren.AufmassEinlesen(b, text); });
        _progMsg[RenoKey] = (neu == 1 ? "1 Raum übernommen." : $"{neu} Räume übernommen.") + HausWeg(weg);
    }
    async Task RePickCsv(ProgramDocument d) { if (await PickMediaFile("re-csv", "Räume (CSV)", ["*.csv", "*.txt"]) is { } f) ProgramRun(RenoKey, () => ReEinlesen(d, f)); }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Raum anlegen“: Die KI nennt Maße, Türen, Fenster und Arbeiten; Flächen, Material und Packungen rechnet Trendo. Preise trägt nur die Person ein.</summary>
    ProgramKiAction ReKiRaum => new(new AssistAction("raum.anlegen", "Neuen Raum mit Arbeiten anlegen",
        ["raum", "zimmer", "anlegen", "streichen", "tapezieren", "fliesen", "boden", "renovieren", "wohnzimmer", "küche", "bad"],
        [new AssistParam("name", "Name des Raums"), new AssistParam("laenge", "Länge in Metern"), new AssistParam("breite", "Breite in Metern"), new AssistParam("hoehe", "Höhe in Metern", Required: false, Default: "2,5"),
         new AssistParam("tueren", "Anzahl Türen", Required: false, Default: "1"), new AssistParam("fenster", "Anzahl Fenster", Required: false, Default: "1"),
         new AssistParam("arbeiten", "Mit Komma getrennt: farbe, tapete, fliesen, boden, putz, grund, sockel", Multiline: true)]),
        (d, a) =>
        {
            int Z(string k) { var t = (a.GetValueOrDefault(k) ?? "").Trim(); return t.Length == 0 ? 1 : int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n <= 20 ? n : throw new InvalidOperationException($"Die KI hat für „{k}“ keine passende Zahl geliefert. Nichts übernommen."); }
            var arten = (a.GetValueOrDefault("arbeiten") ?? "").Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x => ReArtAus(x) ?? throw new InvalidOperationException($"„{(x.Length > 40 ? x[..40] : x)}“ ist keine bekannte Arbeit. Nichts übernommen.")).Distinct().ToList();
            if (arten.Count == 0) throw new InvalidOperationException("Die KI hat keine Arbeit genannt. Nichts übernommen.");
            var b = ReBuch(d); var name = (a.GetValueOrDefault("name") ?? "").Trim(); if (name.Length > 50) name = name[..50];
            var r = Renovieren.NeuerRaum(b, name, HausKiMeter(a, "laenge", 0), HausKiMeter(a, "breite", 0), HausKiMeter(a, "hoehe", 250));
            if (Z("tueren") is > 0 and var tu) r.Oeffnungen.Add(ReOeffnung("tuer", tu)); if (Z("fenster") is > 0 and var fe) r.Oeffnungen.Add(ReOeffnung("fenster", fe));
            r.Arbeiten.AddRange(arten.Select(Renovieren.Neu)); b.AktiveArbeit = r.Arbeiten[0].Id; b.Ansicht = "raum";
            if (Renovieren.Problem(b) is { } p) throw new InvalidOperationException(p + " Nichts übernommen.");
            GeldSetzen(d, "Raum von der KI", Renovieren.Json(b)); var f = Renovieren.Flaechen(r);
            _progMsg[RenoKey] = $"KI: „{r.Name}“ mit {HausText(Math.Round(f.Boden, 2))} m² Boden und {HausText(Math.Round(f.Wand, 2))} m² Wand. Prüf die Maße der Türen und Fenster.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt der Raum dazu. Ein Rückgängig-Schritt nimmt ihn wieder heraus. Flächen und Material rechnet Trendo." };

    static string? ReArtAus(string t)
    {
        var s = t.ToLowerInvariant(); if (s.StartsWith("re-", StringComparison.Ordinal)) s = s[3..]; if (s.StartsWith("a-", StringComparison.Ordinal)) s = s[2..]; // kleine Modelle nehmen gern die Befehlsnamen
        if (Renovieren.Arten.FirstOrDefault(x => x.Art == s || x.Name.ToLowerInvariant() == s).Art is { } art) return art;
        return s switch { "wandfarbe" or "streichen" or "malern" or "wände streichen" => "farbe", "tapezieren" => "tapete", "boden verlegen" or "laminat" or "parkett" or "vinyl" => "boden", "grundierung" or "tiefgrund" => "grund", "verputzen" => "putz", "sockelleiste" => "sockel", "fliese" => "fliesen", _ => null };
    }
    static RenoOeffnung ReOeffnung(string art, int anzahl = 1) => art == "tuer" ? new() { Art = "tuer", B = 88.5, H = 201, Bruestung = 0, Anzahl = anzahl } : new() { Anzahl = anzahl };

    /// <summary>Nach jeder KI-Änderung: nur neue Räume ohne Preise sind erlaubt; alles Vorhandene bleibt gleich.</summary>
    public static string? ReKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = Renovieren.Lesen(vorher); var b = Renovieren.Lesen(nachher); var alt = a.Raeume.Select(r => r.Id).ToHashSet();
        if (b.Raeume.Where(r => !alt.Contains(r.Id)).SelectMany(r => r.Arbeiten).Any(x => x.Packungen.Append(x.KleberSack).Append(x.FugenSack).Any(p => p.Preis != 0))) return "Preise trägt nur die Person ein.";
        b.Raeume.RemoveAll(r => !alt.Contains(r.Id)); (b.Aktiv, b.AktiveArbeit, b.Ansicht) = (a.Aktiv, a.AktiveArbeit, a.Ansicht);
        return Renovieren.Json(a).ToJsonString() == Renovieren.Json(b).ToJsonString() ? null : "Die KI darf in „Renovieren & Material“ nur neue Räume anlegen. Vorhandenes bleibt, wie du es eingetragen hast.";
    }

    /// <summary>Sicht für KI-Dienste: ohne Notiz.</summary>
    public static JsonObject ReKiSicht(JsonObject d) { var b = Renovieren.Lesen(d); b.Notiz = ""; return Renovieren.Json(b); }

    // ---------------- Programm ----------------

    ProgramSpec ReSpec() => new(RenoKey, RenoStudio, "Renovieren & Material")
    {
        Sentence = "Räume ausmessen, Farbe, Tapete, Fliesen und Boden berechnen und mit einer fertigen Einkaufsliste in den Baumarkt gehen.",
        Folder = "Renovieren", ScrollWorkspace = true,
        GroupLevels = new() { ["Räume"] = 0, ["Arbeiten"] = 0, ["Ansehen"] = 0 },
        SimplePrefer = ["re-neu", "re-a-farbe", "re-einkauf", "re-ablauf"],
        Templates =
        [
            new("leer", "Neue Renovierung", "Leer, du legst den ersten Raum an", () => Renovieren.Json(new RenoBuch())),
            new("beispiel", "Beispiel: Wohnung renovieren", "Wohnzimmer, Schlafzimmer mit Schräge und Bad", () => Renovieren.Json(Renovieren.BeispielBuch())),
        ],
        Ribbon =
        [
            ("Räume", [
                new ProgramCmd("re-neu", "Raum anlegen", d => ReNeuerRaum(d), Tip: "Neuer Raum zum Ausmessen (Strg+Umschalt+N)") { NoKi = true },
                new ProgramCmd("re-grundriss", "Aus „Wohnung planen“ übernehmen", d => ReGrundriss(d), Tip: "Räume mit Fenstern, Türen und Schrägen aus dem offenen Grundriss") { NoKi = true },
                new ProgramCmd("re-csv-in", "Räume einlesen …", d => _ = RePickCsv(d), Level: 1, Tip: "CSV mit Raum, Länge m, Breite m und Höhe m") { NoKi = true },
                new ProgramCmd("re-weg", "Raum entfernen", d => ReRaumWeg(d), Level: 1) { NoKi = true },
            ]),
            ("Arbeiten", [.. Renovieren.Arten.Select(a => new ProgramCmd("re-a-" + a.Art, a.Name, d => ReNeueArbeit(d, a.Art), Level: a.Art is "putz" or "grund" ? 1 : 0) { NoKi = true })]),
            ("Ansehen", [.. ReAnsichten.Select(a => new ProgramCmd("re-" + a.Id, a.Name, d => ReZeige(d, a.Id), Level: a.Id == "quellen" ? 1 : 0) { NoKi = true })]),
        ],
        MainStep = d =>
        {
            var b = ReBuch(d); var r = Renovieren.Aktiver(b);
            return r is null ? "re-neu" : r.Arbeiten.Count == 0 ? "re-a-farbe" : b.Ansicht == "einkauf" ? "re-ablauf" : "re-einkauf";
        },
        Exports =
        [
            new("pdf", "Einkaufsliste und Aufmaß (PDF)", ".pdf", (d, f) => RzAtomic(f, t => Renovieren.Pdf(ReBuch(d), t, GeldTag))),
            new("einkauf", "Einkaufsliste (CSV)", ".csv", (d, f) => { AtomicFile.WriteAllText(f, "﻿" + Renovieren.EinkaufCsv(ReBuch(d))); return f; }),
            new("csv", "Aufmaß (CSV)", ".csv", (d, f) => { AtomicFile.WriteAllText(f, "﻿" + Renovieren.AufmassCsv(ReBuch(d))); return f; }),
            new("svg", "Zeichnung oder Verlegeplan (SVG)", ".svg", (d, f) =>
            {
                var b = ReBuch(d); var r = Renovieren.Aktiver(b) ?? throw new InvalidOperationException("Leg zuerst einen Raum an.");
                AtomicFile.WriteAllText(f, TimelineKit.ToSvg(Renovieren.Zeichnung(r, Renovieren.AktiveArbeit(b), true), r.Name)); return f;
            }),
        ],
        SimpleExports = 2,
        KiActions = [ReKiRaum], KiCheck = ReKiCheck, KiView = ReKiSicht, KiNurSicht = true, KiSichtExporte = ["pdf", "einkauf", "csv", "svg"],
        KiHint = "In „Renovieren & Material“ legst du mit „raum.anlegen“ genau einen neuen Raum an: name, laenge, breite und hoehe in Metern, tueren und fenster als Anzahl, arbeiten als Text mit Komma aus farbe, tapete, fliesen, boden, putz, grund, sockel, zum Beispiel \"farbe, boden\". "
               + "Flächen, Material und Packungen rechnet Trendo. Preise trägt die Person ein. Vorhandene Räume änderst du nicht.",
        Menus = d => [new("Räume", [new("re-key-neu", "Raum anlegen", () => ProgramRun(RenoKey, () => ReNeuerRaum(d)), "Strg+Umschalt+N")])],
        FirstStep = new("Raum anlegen", "Leg einen Raum an und trag Länge, Breite und Höhe ein. Danach wählst du, was gemacht wird.", d => ReNeuerRaum(d), d => ReBuch(d).Raeume.Count == 0) { Befehl = "re-neu" },
        Workspace = ReWorkspace, DataCheck = d => ReBuch(d),
        Status = d =>
        {
            var b = ReBuch(d); var n = b.Raeume.Count; var s = (n == 1 ? "1 Raum" : n + " Räume") + $" · {HausText(Math.Round(b.Raeume.Sum(r => Renovieren.Flaechen(r).Boden), 2))} m² Boden";
            try { var k = Renovieren.Kosten(b); return s + (k.Summe > 0 ? $" · Material {BizJson.Euro(k.Summe)}" : "") + (k.OhnePreis == 0 ? "" : k.OhnePreis == 1 ? " · 1 Preis fehlt" : $" · {k.OhnePreis} Preise fehlen"); }
            catch (InvalidOperationException e) { return s + " · " + e.Message; }
        },
        Help = "Leg je Raum Länge, Breite und Höhe an, dazu Schrägen, Fenster und Türen. Der Rechenweg steht unter der Zeichnung. Rechts wählst du die Arbeiten und prüfst Verbrauch und Packungsgröße mit deinem Produkt. "
             + "Boden und Fliesen zeigen einen Verlegeplan, in dem Reststücke weiterverwendet werden. Die Einkaufsliste zählt gleiches Material aus allen Räumen zusammen und rundet auf ganze Packungen. "
             + "Der Ablauf beachtet Trockenzeiten. " + Renovieren.Hinweis,
    };

    // ---------------- Arbeitsfläche ----------------

    Control ReFeld(string n, string label, string wert, Action<string> set, double w = 80, bool multi = false) => GeldBeschriftet(label, GeldFeld(RenoKey, n, wert, label, set, w, multi));

    Control ReAuswahl<T>(string name, string label, IReadOnlyList<(T Wert, string Text)> liste, T wert, Action<T> set, double w = 200)
    {
        var c = new ComboBox { Name = name, ItemsSource = liste.Select(x => x.Text).ToList(), SelectedIndex = liste.ToList().FindIndex(x => EqualityComparer<T>.Default.Equals(x.Wert, wert)), MinWidth = w }; AutomationProperties.SetName(c, label);
        c.SelectionChanged += (_, _) => { if (c.SelectedIndex >= 0 && !EqualityComparer<T>.Default.Equals(liste[c.SelectedIndex].Wert, wert)) ProgramRun(RenoKey, () => set(liste[c.SelectedIndex].Wert)); };
        return GeldBeschriftet(label, c);
    }

    Control ReWorkspace(ProgramDocument d)
    {
        var b = ReBuch(d); var root = new StackPanel { Name = "re-work", [WorkSurface.KindProperty] = "Raumblatt mit Rechenweg, Verlegeplan, Einkaufsliste und Ablauf (wie ein Handwerker-Aufmaß)", Spacing = Raster.A12, Margin = new Thickness(4, 0, 10, 4) };
        root.Children.Add(HausTabs(RenoKey, "re", ReAnsichten, b.Ansicht, a => ReZeige(d, a)));
        Control Inhalt()
        {
            try { return b.Ansicht switch { "einkauf" => ReEinkauf(d, b), "ablauf" => ReAblauf(d, b), "quellen" => GeldKarte(HausQuellen("re-quellen-liste", Renovieren.Quellen)), _ => ReRaeume(d, b) }; }
            catch (InvalidOperationException e) { return HausZeile(e.Message, K4Bad, "re-fehler"); }
        }
        root.Children.Add(Inhalt()); root.Children.Add(P(Renovieren.Hinweis));
        BueroFileDrop(root, RenoKey, BueroExt(".csv"), "Raumlisten (.csv)", (doc, files) => { foreach (var f in files) ProgramRun(RenoKey, () => ReEinlesen(doc, f)); });
        return root;
    }

    Control ReRaeume(ProgramDocument d, RenoBuch b)
    {
        var sp = new StackPanel { Spacing = Raster.A12 }; var r = Renovieren.Aktiver(b);
        if (r is null) { sp.Children.Add(P("Noch kein Raum. Leg einen an oder übernimm deinen Grundriss aus „Wohnung planen“.", null, Schrift.Text)); return sp; }
        sp.Children.Add(HausTabs(RenoKey, "re-r", b.Raeume.Select((x, i) => (i.ToString(CultureInfo.InvariantCulture), x.Name)), b.Raeume.IndexOf(r).ToString(CultureInfo.InvariantCulture), i => ReTun(d, "Raum gewählt", x => { x.Aktiv = x.Raeume[int.Parse(i, CultureInfo.InvariantCulture)].Id; x.AktiveArbeit = ""; })));
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("290,12,*,12,330") }; var a = Renovieren.AktiveArbeit(b);
        g.Children.Add(GeldKarte(ReMasse(d, b, r), "re-masse"));
        var m = new StackPanel { Spacing = Raster.A8 }; var v = a is null ? null : Renovieren.Verlegeplan(r, a);
        m.Children.Add(H(v is null ? "Grundfläche" : "Verlegeplan " + a!.Material));
        var c = new HausCanvas { Name = "re-canvas", Scene = Renovieren.Zeichnung(r, a), Height = 330 }; AutomationProperties.SetName(c, v is null ? "Grundfläche von " + r.Name : "Verlegeplan"); m.Children.Add(c);
        if (v is not null) foreach (var z in v.Angaben) m.Children.Add(HausZeile(z));
        m.Children.Add(H("Rechenweg")); foreach (var (z, i) in Renovieren.Flaechen(r, b.UebermessenBis).Rechenweg.Select((z, i) => (z, i))) m.Children.Add(HausZeile(z, null, "re-weg-" + i));
        var mk = GeldKarte(m, "re-mitte"); Grid.SetColumn(mk, 2); g.Children.Add(mk);
        var rk = GeldKarte(ReArbeiten(d, b, r, a), "re-arbeiten"); Grid.SetColumn(rk, 4); g.Children.Add(rk);
        sp.Children.Add(g); return sp;
    }

    Control ReMasse(ProgramDocument d, RenoBuch b, RenoRaum r)
    {
        var sp = new StackPanel { Spacing = 4 }; sp.Children.Add(H("Maße"));
        sp.Children.Add(ReFeld("re-name", "Name", r.Name, t => ReRaum(d, "Name", x => x.Name = HausName(t)), 230));
        Control M(string n, string label, double cm, Action<RenoRaum, double> set) => ReFeld(n, label + " (m)", HausText(cm / 100), t => ReRaum(d, label, x => set(x, MassZahl(t, label) * 100)), 74);
        sp.Children.Add(new WrapPanel { Children = { M("re-l", "Länge", r.L, (x, v) => { x.L = v; x.Flaeche = x.Umfang = 0; }), M("re-b", "Breite", r.B, (x, v) => { x.B = v; x.Flaeche = x.Umfang = 0; }), M("re-h", "Höhe", r.H, (x, v) => x.H = v) } });
        if (r.Flaeche > 0) sp.Children.Add(P("Fläche und Umfang kommen aus dem Grundriss. Änderst du Länge oder Breite, rechnet Trendo mit einem Rechteck."));
        sp.Children.Add(ReAuswahl("re-schraegen", "Dachschrägen", [(0, "keine"), (1, "eine Seite"), (2, "zwei Seiten")], r.Schraegen, v => ReRaum(d, "Dachschrägen", x => { x.Schraegen = v; if (v > 0) { x.SchraegTiefe = Math.Min(x.SchraegTiefe, x.B / v); x.Knie = Math.Min(x.Knie, x.H); } }), 150));
        if (r.Schraegen > 0) sp.Children.Add(new WrapPanel { Children = { M("re-knie", "Kniestock", r.Knie, (x, v) => x.Knie = v), M("re-tiefe", "Tiefe", r.SchraegTiefe, (x, v) => x.SchraegTiefe = v) } });
        sp.Children.Add(H("Fenster und Türen")); if (r.Oeffnungen.Count == 0) sp.Children.Add(P("Noch keine eingetragen."));
        for (var i = 0; i < r.Oeffnungen.Count; i++)
        {
            var o = r.Oeffnungen[i]; var k = i; var wort = o.Art == "tuer" ? "Tür" : "Fenster";
            Control O(string n, string label, string wert, Action<RenoOeffnung, double> set, double w = 62) => ReFeld($"re-o-{n}-{k}", label, wert, t => ReRaum(d, wort, x => set(x.Oeffnungen[k], MassZahl(t, label))), w);
            var weg = GeldKnopf("re-o-weg-" + k, "Entfernen", () => ProgramRun(RenoKey, () => ReRaum(d, wort + " entfernt", x => x.Oeffnungen.RemoveAt(k)))); AutomationProperties.SetName(weg, wort + " entfernen"); weg.HorizontalAlignment = HorizontalAlignment.Left;
            var felder = new WrapPanel { Children = { O("n", "Anzahl", o.Anzahl.ToString(CultureInfo.InvariantCulture), (x, v) => x.Anzahl = v is >= 1 and <= 50 && v == Math.Floor(v) ? (int)v : throw new ArgumentException("Anzahl bitte 1 bis 50.")), O("b", "Breite (m)", HausText(o.B / 100), (x, v) => x.B = v * 100), O("h", "Höhe (m)", HausText(o.H / 100), (x, v) => x.H = v * 100) } };
            if (o.Art != "tuer") felder.Children.Add(O("u", "Unterkante (m)", HausText(o.Bruestung / 100), (x, v) => x.Bruestung = v * 100, 90));
            sp.Children.Add(new StackPanel { Margin = new Thickness(0, 0, 0, 8), Children = { HausZeile(wort, null, null, true), felder, weg } });
        }
        sp.Children.Add(new WrapPanel { Children = { GeldKnopf("re-o-fenster", "Fenster dazu", () => ProgramRun(RenoKey, () => ReRaum(d, "Fenster", x => x.Oeffnungen.Add(ReOeffnung("fenster"))))), GeldKnopf("re-o-tuer", "Tür dazu", () => ProgramRun(RenoKey, () => ReRaum(d, "Tür", x => x.Oeffnungen.Add(ReOeffnung("tuer"))))) } });
        sp.Children.Add(new Border { Height = 8 });
        sp.Children.Add(ReFeld("re-uebermessen", "Öffnungen bis … m² nicht abziehen", HausText(b.UebermessenBis), t => ReTun(d, "Übermessen", x => x.UebermessenBis = MassZahl(t, "Öffnungen")), 90));
        sp.Children.Add(P("Nur für die Abrechnung mit einem Betrieb. Welche Grenze gilt, steht im Vertrag. 0 zieht alles ab. Das Material rechnet immer ohne Öffnungen."));
        return sp;
    }

    Control ReArbeiten(ProgramDocument d, RenoBuch b, RenoRaum r, RenoArbeit? a)
    {
        var sp = new StackPanel { Spacing = 4 }; sp.Children.Add(H("Arbeiten"));
        if (r.Arbeiten.Count > 0) sp.Children.Add(HausTabs(RenoKey, "re-w", r.Arbeiten.Select(x => (x.Id, Renovieren.ArtName(x.Art))), a?.Id ?? "", id => ReTun(d, "Arbeit gewählt", x => x.AktiveArbeit = id)));
        var dazu = new ComboBox { Name = "re-dazu", ItemsSource = Renovieren.Arten.Select(x => x.Name).ToList(), PlaceholderText = "Auswählen", MinWidth = 200 }; AutomationProperties.SetName(dazu, "Arbeit hinzufügen");
        dazu.SelectionChanged += (_, _) => { if (dazu.SelectedIndex >= 0) ProgramRun(RenoKey, () => ReNeueArbeit(d, Renovieren.Arten[dazu.SelectedIndex].Art)); };
        sp.Children.Add(GeldBeschriftet("Arbeit hinzufügen", dazu)); if (a is null) return sp;
        Control Z(string n, string label, double wert, Action<RenoArbeit, double> set, double w = 90) => ReFeld("re-a-" + n, label, HausText(wert), t => ReArbeit(d, label, x => set(x, MassZahl(t, label))), w);
        sp.Children.Add(H(Renovieren.ArtName(a.Art))); sp.Children.Add(ReFeld("re-a-material", "Material", a.Material, t => ReArbeit(d, "Material", x => x.Material = HausName(t)), 270));
        if (a.Art is not ("boden" or "sockel")) sp.Children.Add(ReAuswahl("re-a-ziel", "Fläche", [.. Renovieren.Ziele.Where(z => a.Art switch { "fliesen" => z.Ziel is "boden" or "waende", "tapete" or "putz" => z.Ziel != "boden", _ => true })], a.Ziel, v => ReArbeit(d, "Fläche", x => x.Ziel = v)));
        var w = new WrapPanel(); sp.Children.Add(w);
        switch (a.Art)
        {
            case "farbe": w.Children.Add(Z("verbrauch", "m² je Liter", a.Verbrauch, (x, v) => x.Verbrauch = v)); w.Children.Add(Z("anstriche", "Anstriche", a.Anstriche, (x, v) => x.Anstriche = (int)Math.Min(v, 1000))); break;
            case "grund": w.Children.Add(Z("verbrauch", "Liter je m²", a.Verbrauch, (x, v) => x.Verbrauch = v)); break;
            case "putz": w.Children.Add(Z("dicke", "Dicke (mm)", a.Dicke, (x, v) => x.Dicke = v)); w.Children.Add(Z("verbrauch", "kg je m² und mm", a.Verbrauch, (x, v) => x.Verbrauch = v, 110)); break;
            case "tapete":
                w.Children.Add(Z("b", "Rollenbreite (m)", a.B / 100, (x, v) => x.B = v * 100, 110)); w.Children.Add(Z("l", "Rollenlänge (m)", a.L / 100, (x, v) => x.L = v * 100, 110));
                w.Children.Add(Z("rapport", "Rapport (cm)", a.Rapport, (x, v) => x.Rapport = v)); w.Children.Add(Z("zugabe", "Zugabe (cm)", a.Zugabe, (x, v) => x.Zugabe = v)); break;
            case "fliesen":
                w.Children.Add(Z("l", "Länge (cm)", a.L, (x, v) => x.L = v)); w.Children.Add(Z("b", "Breite (cm)", a.B, (x, v) => x.B = v)); w.Children.Add(Z("fuge", "Fuge (mm)", a.Fuge, (x, v) => x.Fuge = v)); w.Children.Add(Z("tiefe", "Fugentiefe (mm)", a.Fugentiefe, (x, v) => x.Fugentiefe = v, 100));
                w.Children.Add(Z("kleber", "Kleber (kg je m²)", a.Kleber, (x, v) => x.Kleber = v, 110)); if (a.Ziel == "waende") w.Children.Add(Z("bis", "Bis Höhe (m), 0 = ganz", a.BisHoehe / 100, (x, v) => x.BisHoehe = v * 100, 140));
                sp.Children.Add(ReAuswahl("re-a-muster", "Verlegen", [("gerade", "gerade"), ("versetzt", "halb versetzt"), ("diagonal", "diagonal")], a.Muster, v => ReArbeit(d, "Muster", x => { x.Muster = v; if (v == "diagonal") x.Reserve = Math.Max(15, x.Reserve); }))); break;
            case "boden":
                w.Children.Add(Z("l", "Dielenlänge (cm)", a.L, (x, v) => x.L = v, 110)); w.Children.Add(Z("b", "Dielenbreite (cm)", a.B, (x, v) => x.B = v, 110)); w.Children.Add(Z("fuge", "Wandabstand (mm)", a.Fuge, (x, v) => x.Fuge = v, 110)); w.Children.Add(Z("versatz", "Versatz (cm)", a.Versatz, (x, v) => x.Versatz = v)); break;
            default: w.Children.Add(Z("l", "Leistenlänge (m)", a.L / 100, (x, v) => x.L = v * 100, 110)); break;
        }
        w.Children.Add(Z("reserve", a.Art is "farbe" or "putz" or "grund" ? "Reserve (%)" : "Verschnitt, Reserve (%)", a.Reserve, (x, v) => x.Reserve = v, 130));
        // Packungen mit eigenen Preisen
        var einheit = a.Art switch { "farbe" or "grund" => "Liter", "putz" => "kg", "tapete" => "Rollen", _ => "Stück" }; sp.Children.Add(H("Packungen und deine Preise"));
        Control Pack(string n, string label, RenoPackung p, Func<RenoArbeit, RenoPackung> von) => new WrapPanel { Children = {
            ReFeld($"re-p-{n}", label, HausText(p.Inhalt), t => ReArbeit(d, "Packung", x => von(x).Inhalt = MassZahl(t, "Inhalt")), 110),
            ReFeld($"re-p-{n}-preis", "Preis (€)", p.Preis > 0 ? BizJson.Num(p.Preis, "0.00") : "", t => ReArbeit(d, "Preis", x => von(x).Preis = t.Trim().Length == 0 ? 0 : GeldBetrag(t.Replace("€", ""), "Preis")), 80) } };
        for (var i = 0; i < a.Packungen.Count; i++) { var k = i; sp.Children.Add(Pack(k.ToString(CultureInfo.InvariantCulture), $"Inhalt ({einheit})", a.Packungen[k], x => x.Packungen[k])); }
        var pk = new WrapPanel(); if (a.Packungen.Count < 4) pk.Children.Add(GeldKnopf("re-p-neu", "Größe dazu", () => ProgramRun(RenoKey, () => ReArbeit(d, "Packung", x => x.Packungen.Add(new() { Inhalt = x.Packungen[^1].Inhalt })))));
        if (a.Packungen.Count > 1) pk.Children.Add(GeldKnopf("re-p-weg", "Letzte Größe weg", () => ProgramRun(RenoKey, () => ReArbeit(d, "Packung", x => x.Packungen.RemoveAt(x.Packungen.Count - 1))))); sp.Children.Add(pk);
        if (a.Art == "fliesen") { sp.Children.Add(Pack("kleber", "Sack Kleber (kg)", a.KleberSack, x => x.KleberSack)); sp.Children.Add(Pack("fuge", "Sack Fuge (kg)", a.FugenSack, x => x.FugenSack)); }
        sp.Children.Add(H("Bedarf in diesem Raum"));
        try { var bedarf = Renovieren.Bedarf(r).Where(x => x.ArbeitId == a.Id).ToList(); for (var i = 0; i < bedarf.Count; i++) { sp.Children.Add(HausZeile($"{bedarf[i].Material}: {HausText(Math.Round(bedarf[i].Menge, 1))} {bedarf[i].Einheit}", null, "re-bedarf-" + i, true)); foreach (var z in bedarf[i].Rechenweg) sp.Children.Add(P(z)); } }
        catch (InvalidOperationException e) { sp.Children.Add(HausZeile(e.Message, K4Bad, "re-bedarf-fehler")); }
        sp.Children.Add(H("Zeit")); sp.Children.Add(new WrapPanel { Children = { Z("tage", "Arbeit (Tage)", a.Tage, (x, v) => x.Tage = v), ReFeld("re-a-trocken", "Trocknen (Stunden)", a.Trocken < 0 ? "" : HausText(a.Trocken), t => ReArbeit(d, "Trockenzeit", x => x.Trocken = t.Trim().Length == 0 ? -1 : MassZahl(t, "Trocknen")), 120) } });
        if (Renovieren.Sicherheit(a) is { } s) sp.Children.Add(HausZeile(s, K4Warn, "re-sicherheit"));
        var weg = GeldKnopf("re-a-weg", "Arbeit entfernen", () => ProgramRun(RenoKey, () => ReTun(d, "Arbeit entfernt", x => { Renovieren.Aktiver(x)!.Arbeiten.RemoveAll(y => y.Id == a.Id); x.AktiveArbeit = ""; }))); weg.HorizontalAlignment = HorizontalAlignment.Left; weg.Margin = new Thickness(0, 8, 0, 0); sp.Children.Add(weg);
        return sp;
    }

    static Grid ReTabelle(string spalten, IReadOnlyList<string> kopf, IReadOnlyList<string[]> zeilen, string pre)
    {
        var g = new Grid { Name = pre, ColumnDefinitions = new ColumnDefinitions(spalten), RowDefinitions = new RowDefinitions(string.Join(",", Enumerable.Repeat("Auto", zeilen.Count + 1))) };
        for (var z = 0; z <= zeilen.Count; z++)
            for (var s = 0; s < kopf.Count; s++)
            {
                var c = new Border { Padding = new Thickness(0, 6, 12, 6), BorderBrush = GeldLinie, BorderThickness = new Thickness(0, 0, 0, 1), Child = HausZeile(z == 0 ? kopf[s] : zeilen[z - 1][s], z == 0 ? Muted : Text, z == 0 ? null : $"{pre}-{z - 1}-{s}") };
                Grid.SetRow(c, z); Grid.SetColumn(c, s); g.Children.Add(c);
            }
        return g;
    }

    Control ReEinkauf(ProgramDocument d, RenoBuch b)
    {
        var sp = new StackPanel { Spacing = Raster.A12 }; var liste = Renovieren.Einkauf(b); var k = Renovieren.Kosten(b);
        if (liste.Count == 0) { sp.Children.Add(P("Noch leer. Leg in einem Raum eine Arbeit an.", null, Schrift.Text)); return sp; }
        sp.Children.Add(new WrapPanel { Children = { GeldKennzahl("re-k-summe", "Material gesamt", BizJson.Euro(k.Summe)), GeldKennzahl("re-k-fehlt", "Ohne Preis", k.OhnePreis == 1 ? "1 Posten" : k.OhnePreis + " Posten", k.OhnePreis > 0 ? K4Warn : K4Good) } });
        sp.Children.Add(GeldKarte(ReTabelle("2*,1*,2*,1*", ["Material", "Bedarf", "Einkaufen", "Kosten"], [.. liste.Select(p => new[] { p.Material, $"{HausText(Math.Round(p.Menge, 1))} {p.Einheit}", Renovieren.PackText(p), p.Kosten is { } e ? BizJson.Euro(e) : "Preis fehlt" })], "re-liste")));
        if (k.OhnePreis > 0) sp.Children.Add(P("Preise trägst du im Raum bei der Arbeit ein. Sind alle Größen mit Preis da, nimmt Trendo die günstigste Mischung.", null, Schrift.Text));
        sp.Children.Add(H("Kosten je Raum")); sp.Children.Add(GeldKarte(ReTabelle("2*,1*", ["Raum", "Material"], [.. b.Raeume.Select(r => new[] { r.Name, BizJson.Euro(k.JeRaum[r.Id]) })], "re-kosten")));
        sp.Children.Add(ReFeld("re-notiz", "Notiz (bekommt keine KI)", b.Notiz, t => ReTun(d, "Notiz", x => x.Notiz = t.Length > 4000 ? t[..4000] : t), 460, true));
        return sp;
    }

    Control ReAblauf(ProgramDocument d, RenoBuch b)
    {
        var sp = new StackPanel { Spacing = Raster.A12 }; var plan = Renovieren.Ablauf(b, GeldTag);
        sp.Children.Add(ReFeld("re-beginn", "Beginn", BizJson.Datum(b.Beginn) is { } s ? BizJson.Text(s) : "", t => ReTun(d, "Beginn", x => x.Beginn = t.Trim().Length == 0 ? "" : HausTag(GeldDatum(t, "Beginn"))), 130));
        if (plan.Count == 0) { sp.Children.Add(P("Noch leer. Leg in einem Raum eine Arbeit an.", null, Schrift.Text)); return sp; }
        // Balkenplan: Gold = Arbeit, grau = trocknen
        var von = plan.Min(x => x.Von); var tage = Math.Max(1, plan.Max(x => x.Weiter).DayNumber - von.DayNumber); var g = new Grid { Name = "re-balken", ColumnDefinitions = new ColumnDefinitions("260,*"), RowDefinitions = new RowDefinitions(string.Join(",", Enumerable.Repeat("Auto", plan.Count))) };
        for (var i = 0; i < plan.Count; i++)
        {
            var x = plan[i]; double ab = x.Von.DayNumber - von.DayNumber, arbeit = x.Bis.DayNumber - x.Von.DayNumber + 1, warten = x.Weiter.DayNumber - x.Bis.DayNumber - 1; static string St(double v) => v.ToString(CultureInfo.InvariantCulture) + "*";
            var bar = new Grid { Height = 16, ColumnDefinitions = new ColumnDefinitions($"{St(ab)},{St(arbeit)},{St(warten)},{St(Math.Max(0, tage - ab - arbeit - warten))}"), VerticalAlignment = VerticalAlignment.Center };
            var p1 = new Border { Background = Accent, CornerRadius = new CornerRadius(3), MinWidth = 3 }; Grid.SetColumn(p1, 1); var p2 = new Border { Background = GeldLinie, CornerRadius = new CornerRadius(3) }; Grid.SetColumn(p2, 2); bar.Children.Add(p1); bar.Children.Add(p2);
            var t = new StackPanel { Margin = new Thickness(0, 4, 12, 4), Children = { HausZeile(x.Titel, null, "re-s-" + i, true), P($"{BizJson.Text(x.Von)}{(x.Bis > x.Von ? " bis " + BizJson.Text(x.Bis) : "")}. {x.Info}", x.Info.StartsWith("Trockenzeit fehlt", StringComparison.Ordinal) ? K4Warn : null) } };
            Grid.SetRow(t, i); Grid.SetRow(bar, i); Grid.SetColumn(bar, 1); g.Children.Add(t); g.Children.Add(bar);
        }
        sp.Children.Add(GeldKarte(g)); sp.Children.Add(HausZeile(Renovieren.FertigText(plan), null, "re-fertig", true));
        sp.Children.Add(P("Gold ist Arbeit, grau ist Trocknen. Gerechnet ist mit einer Person, die in einem anderen Raum weitermacht, während es trocknet. Arbeitstage schätzt du selbst. Kälte und feuchte Luft verlängern die Trockenzeit."));
        return sp;
    }
}
