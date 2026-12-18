using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Haus;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;

namespace Trendo.App;

/// <summary>T-0823c (Etappe 0.9.140 „Technik“): Studio „Garten planen“ (STUDIO-GARDEN-01) als Programm der Hülle. Links die Pflanzenliste, in der Mitte der maßstäbliche Plan zum Ziehen,
/// rechts die gewählte Fläche mit Pflanzstreifen und Hinweisen; dazu Fruchtfolge (Beete × Jahre), Aufgaben, Mengen und Pflanzen mit Quellen. Kern: <see cref="Garten"/>.</summary>
public partial class MainWindow
{
    public const string GartenKey = "garten-programm";
    public const string GartenStudio = "STUDIO-GARDEN-01";

    readonly Dictionary<string, string> _gaPflanze = [], _gaForm = [], _gaSuche = [];
    readonly Dictionary<string, (double, double, double)?> _gaZoom = [];
    static readonly (string Id, string Name)[] GaAnsichten = [("plan", "Plan"), ("folge", "Fruchtfolge"), ("aufgaben", "Aufgaben"), ("mengen", "Mengen"), ("pflanzen", "Pflanzen und Quellen")];

    private void InitGarten() => RegisterProgram(FachTabs, GaSpec(), "garten", "beet", "beete", "gartenplan", "gemüse", "gemüsebeet", "pflanzen", "pflanzplan", "aussaat", "ernte", "fruchtfolge", "mischkultur", "hochbeet", "mulch");

    // ---------------- Zustand ----------------

    public static GartenBuch GaBuch(ProgramDocument d) => Garten.Lesen(d.Data);

    /// <summary>Eine Änderung = ein Rückgängig-Schritt; passt das Ergebnis nicht, bleibt alles wie vorher.</summary>
    static T GaAendern<T>(ProgramDocument d, string label, Func<GartenBuch, T> f)
    {
        var b = GaBuch(d); var r = f(b); if (Garten.Problem(b) is { } p) throw new ArgumentException(p);
        GeldSetzen(d, label, Garten.Json(b)); return r;
    }
    static void GaTun(ProgramDocument d, string label, Action<GartenBuch> f) => GaAendern(d, label, b => { f(b); return 0; });

    /// <summary>Zahl mit Komma oder Punkt; eine Einheit dahinter ist erlaubt („1,2 m“).</summary>
    static double MassZahl(string text, string was)
    {
        var t = (text ?? "").Trim();
        foreach (var e in new[] { "m²", "cm", "mm", "kg", "%", "€", "m", "l" }) if (t.EndsWith(e, StringComparison.OrdinalIgnoreCase)) { t = t[..^e.Length].Trim(); break; }
        return double.TryParse(t.Replace('.', ','), NumberStyles.AllowDecimalPoint, CultureInfo.GetCultureInfo("de-DE"), out var v) ? v : throw new ArgumentException($"{was}: Trag eine Zahl ein, z. B. „1,25“.");
    }
    static string HausText(double v) => v.ToString("0.###", CultureInfo.GetCultureInfo("de-DE"));
    static string HausTag(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    static string HausName(string t) => t.Trim().Length is > 0 and <= 60 ? t.Trim() : throw new ArgumentException("Der Name braucht 1 bis 60 Zeichen.");

    string GaPflanze(ProgramDocument d, GartenBuch b) => _gaPflanze.GetValueOrDefault(d.Id) is { } id && Garten.Pflanze(b, id) is not null ? id : "moehre";

    public void GaZeige(ProgramDocument d, string ansicht) => GaTun(d, "Ansicht", b => b.Ansicht = ansicht);
    public void GaWaehle(ProgramDocument d, string? id) { if (GaBuch(d).Aktiv != (id ?? "")) GaTun(d, "Fläche gewählt", b => b.Aktiv = id ?? ""); }

    public GartenElement GaNeu(ProgramDocument d, string art)
    {
        var v = Garten.Arten.First(a => a.Art == art);
        var e = GaAendern(d, v.Name + " angelegt", b => { b.Ansicht = "plan"; return Garten.Neues(b, art, v.B, v.T); });
        _progMsg[GartenKey] = $"„{e.Name}“ liegt im Plan. Zieh es an seinen Platz, der goldene Griff ändert die Größe.";
        return e;
    }

    public void GaSetzen(ProgramDocument d)
    {
        string? eng = null;
        var (g, e, n) = GaAendern(d, "Pflanze gesetzt", b =>
        {
            if (Garten.Element(b, b.Aktiv) is not { Art: "beet" } && b.Elemente.Where(x => x.Art == "beet").ToList() is [var einziges]) b.Aktiv = einziges.Id;
            b.Ansicht = "plan"; var p = Garten.Setze(b, b.Aktiv, GaPflanze(d, b)); var beet = Garten.Element(b, p.Beet)!; var pf = Garten.Pflanze(b, p.Pflanze)!; eng = Garten.KeinPlatz(b, p);
            return (pf, beet, Garten.Anzahl(beet, pf, p.Laenge).Anzahl);
        });
        _progMsg[GartenKey] = eng is null ? $"{g.Name} in „{e.Name}“ gesetzt: {Garten.Pflanzen(n)}." : $"Streifen in „{e.Name}“ angelegt, aber noch ohne Pflanze. {eng} Die Felder stehen rechts.";
    }

    public void GaVerschieben(ProgramDocument d, string id, double dx, double dy) => GaTun(d, "Verschoben", b =>
    {
        if (Garten.Element(b, id) is not { } e) return;
        b.Aktiv = id; e.X = Math.Clamp(e.X + dx, 0, b.Breite - e.B); e.Y = Math.Clamp(e.Y + dy, 0, b.Tiefe - e.T);
    });

    public void GaGroesse(ProgramDocument d, string id, double breite, double tiefe) { OffeneEingaben.VonVorn(); GaTun(d, "Größe geändert", b =>
    {
        if (Garten.Element(b, id) is not { } e) return;
        if (breite < 20 || tiefe < 20) throw new ArgumentException("Breite und Länge bitte ab 20 cm.");
        if (breite > b.Breite || tiefe > b.Tiefe) throw new ArgumentException("So groß ist der Garten nicht. Vergrößere ihn unten rechts unter „Garten“.");
        b.Aktiv = id; Garten.Groesse(b, e, breite, tiefe); e.X = Math.Min(e.X, b.Breite - e.B); e.Y = Math.Min(e.Y, b.Tiefe - e.T);
    }); }

    public void GaEntfernen(ProgramDocument d, string id)
    {
        var name = Garten.Element(GaBuch(d), id)?.Name ?? throw new InvalidOperationException("Wähl zuerst eine Fläche im Plan.");
        GaTun(d, "Fläche entfernt", b => Garten.Entferne(b, id)); _progMsg[GartenKey] = $"„{name}“ entfernt. Strg+Z holt es zurück.";
    }

    public void GaFrost(ProgramDocument d, string text)
    {
        var t = text.Trim(); if (t.Length > 0 && Garten.FrostTag(t) is null) throw new ArgumentException("Trag Tag und Monat zwischen Januar und Juli ein, z. B. „10.05.“.");
        GaTun(d, "Letzter Frost", b => b.Frost = t.Length > 0 && !t.EndsWith('.') ? t + "." : t);
    }

    public void GaFolgejahr(ProgramDocument d)
    {
        var (jahr, n, v) = GaAendern(d, "Folgejahr geplant", b => { b.Ansicht = "folge"; return Garten.FolgejahrPlanen(b); });
        _progMsg[GartenKey] = $"{jahr}: {(n == 1 ? "1 Pflanzung" : n + " Pflanzungen")} auf die Beete verteilt. " + (v == 0 ? "Alle Anbaupausen sind eingehalten."
            : (v == 1 ? "Eine Anbaupause lässt" : $"{v} Anbaupausen lassen") + " sich nicht einhalten. Mehr Beete oder andere Pflanzen helfen.");
    }

    public void GaEinlesen(ProgramDocument d, string file)
    {
        var text = GtTextDatei(file, [".csv", ".txt"], 2_000_000); var (neu, weg) = GaAendern(d, "Pflanzenliste eingelesen", b => { b.Ansicht = "pflanzen"; return Garten.PflanzenEinlesen(b, text); });
        _progMsg[GartenKey] = (neu == 1 ? "1 Pflanze übernommen." : $"{neu} Pflanzen übernommen.") + HausWeg(weg);
    }
    static string HausWeg(List<string> weg) => weg.Count == 0 ? "" : $" {(weg.Count == 1 ? "1 Zeile" : weg.Count + " Zeilen")} übersprungen: {string.Join("; ", weg.Take(3))}{(weg.Count > 3 ? " …" : "")}";
    async Task GaPickCsv(ProgramDocument d) { if (await PickMediaFile("ga-csv", "Pflanzenliste (CSV)", ["*.csv", "*.txt"]) is { } f) ProgramRun(GartenKey, () => GaEinlesen(d, f)); }

    /// <summary>Nach dem Neuzeichnen ein Feld oder die Zeichenfläche wieder ansteuern (Tastaturbedienung).</summary>
    void HausFokus(string name) => UiThread.Post(() => this.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == name)?.Focus());

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Beet anlegen“: Die KI nennt Name, Maße und Pflanzen; Platz, Streifen, Anzahl und Termine bestimmt Trendo.</summary>
    ProgramKiAction GaKiBeet => new(new AssistAction("beet.anlegen", "Neues Beet mit Pflanzen anlegen",
        ["beet", "hochbeet", "anlegen", "pflanzen", "pflanze", "gemüse", "säen", "garten"],
        [new AssistParam("name", "Name des Beets"), new AssistParam("breite", "Breite in Metern, z. B. 1,2", Required: false, Default: "1,2"), new AssistParam("laenge", "Länge in Metern, z. B. 3", Required: false, Default: "3"),
         new AssistParam("pflanzen", "Pflanzen mit Komma getrennt, z. B. Möhre, Steckzwiebel", Multiline: true)]),
        (d, a) =>
        {
            var namen = (a.GetValueOrDefault("pflanzen") ?? "").Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (namen.Count is 0 or > 8) throw new InvalidOperationException("Die KI hat keine passende Pflanzenliste geliefert (1 bis 8). Nichts übernommen.");
            var b = GaBuch(d); var pfl = namen.Select(n => Garten.Finde(b, n) ?? throw new InvalidOperationException($"„{(n.Length > 40 ? n[..40] : n)}“ ist nicht in der Pflanzenliste. Nichts übernommen.")).DistinctBy(p => p.Id).ToList();
            var name = (a.GetValueOrDefault("name") ?? "").Trim(); if (name.Length > 60) name = name[..60];
            var e = Garten.Neues(b, "beet", HausKiMeter(a, "breite", 120), HausKiMeter(a, "laenge", 300), name); b.Ansicht = "plan"; var len = Garten.Aufteilen(e, pfl);
            for (var i = 0; i < pfl.Count; i++) b.Pflanzungen.Add(new() { Id = BizJson.NewId("p"), Beet = e.Id, Pflanze = pfl[i].Id, Jahr = b.Jahr, Ab = len.Take(i).Sum(), Laenge = len[i] });
            if (Garten.Problem(b) is { } p) throw new InvalidOperationException(p + " Nichts übernommen.");
            GeldSetzen(d, "Beet von der KI", Garten.Json(b));
            var warn = Garten.Hinweise(b, b.Jahr).Where(h => h.BeetId == e.Id && h.Stufe == "warnung").Select(h => h.Text).ToList();
            _progMsg[GartenKey] = $"KI: „{e.Name}“ mit {string.Join(", ", pfl.Select((x, i) => $"{x.Name} ({Garten.Anzahl(e, x, len[i]).Anzahl})"))}." + (warn.Count > 0 ? " " + string.Join(" ", warn) : "");
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt das Beet in den Plan. Ein Rückgängig-Schritt nimmt es wieder heraus." };

    /// <summary>Meterangabe der KI in cm.</summary>
    /// <summary>Meter aus der KI-Antwort in cm. Kleine Modelle liefern manchmal cm: Ab 50 gilt die Zahl als cm, denn 50 m lange Beete oder Räume legt hier niemand per KI an. Die Maße stehen in der Vorschau.</summary>
    public static double HausKiMeter(IReadOnlyDictionary<string, string> a, string k, double def)
    {
        var t = (a.GetValueOrDefault(k) ?? "").Trim(); if (t.Length == 0) return def;
        try { var z = MassZahl(t, k); return Math.Round(z >= 50 ? z : z * 100, 1); }
        catch (ArgumentException) { throw new InvalidOperationException($"Die KI hat für „{k}“ keine Zahl geliefert. Nichts übernommen."); }
    }

    /// <summary>Nach jeder KI-Änderung: Die KI ergänzt nur neue Beete und deren Pflanzen; alles Vorhandene bleibt gleich.</summary>
    public static string? GaKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = Garten.Lesen(vorher); var b = Garten.Lesen(nachher); var alt = a.Elemente.Select(e => e.Id).ToHashSet();
        b.Elemente.RemoveAll(e => !alt.Contains(e.Id) && e.Art == "beet"); b.Pflanzungen.RemoveAll(p => !alt.Contains(p.Beet)); (b.Aktiv, b.Ansicht) = (a.Aktiv, a.Ansicht);
        return Garten.Json(a).ToJsonString() == Garten.Json(b).ToJsonString() ? null : "Die KI darf in „Garten planen“ nur neue Beete anlegen. Vorhandenes bleibt, wie du es eingetragen hast.";
    }

    /// <summary>Sicht für KI-Dienste: ohne Notiz und eigene Aufgaben.</summary>
    public static JsonObject GaKiSicht(JsonObject d) { var b = Garten.Lesen(d); b.Notiz = ""; b.Aufgaben.Clear(); return Garten.Json(b); }

    // ---------------- Programm ----------------

    ProgramSpec GaSpec() => new(GartenKey, GartenStudio, "Garten planen")
    {
        Sentence = "Beete, Wege und Bäume maßstäblich planen, Pflanzen mit dem richtigen Abstand setzen und sehen, wann was zu tun ist.",
        Folder = "Garten", FillHeight = true,
        GroupLevels = new() { ["Plan"] = 0, ["Pflanzen"] = 0, ["Ansehen"] = 0 },
        SimplePrefer = ["ga-beet", "ga-setzen", "ga-aufgaben", "ga-folgejahr"],
        Templates =
        [
            new("leer", "Neuer Garten", "Leere Fläche, 10 × 8 m", () => Garten.Json(Garten.Neu(GeldTag.Year))),
            new("beispiel", "Beispiel: Gemüsegarten", "Vier Beete, Weg, Apfelbaum und Kompost", () => Garten.Json(Garten.BeispielBuch(GeldTag.Year))),
        ],
        Ribbon =
        [
            ("Plan", [
                new ProgramCmd("ga-beet", "Beet anlegen", d => GaNeu(d, "beet"), Tip: "Neues Beet, 1,2 × 3 m (Strg+Umschalt+N)") { NoKi = true },
                new ProgramCmd("ga-weg", "Weg anlegen", d => GaNeu(d, "weg")) { NoKi = true },
                new ProgramCmd("ga-baum", "Baum anlegen", d => GaNeu(d, "baum")) { NoKi = true },
                new ProgramCmd("ga-rasen", "Rasen anlegen", d => GaNeu(d, "rasen"), Level: 1) { NoKi = true },
                new ProgramCmd("ga-haus", "Gebäude anlegen", d => GaNeu(d, "haus"), Level: 1) { NoKi = true },
                new ProgramCmd("ga-kompost", "Kompost anlegen", d => GaNeu(d, "kompost"), Level: 1) { NoKi = true },
                new ProgramCmd("ga-entfernen", "Fläche entfernen", d => GaEntfernen(d, GaBuch(d).Aktiv), Level: 1, Tip: "Entfernt die gewählte Fläche samt Pflanzen (Entf im Plan)") { NoKi = true },
                new ProgramCmd("ga-einpassen", "Plan einpassen", d => { _gaZoom.Remove(d.Id); GaZeige(d, "plan"); }, Level: 1) { NoKi = true },
            ]),
            ("Pflanzen", [
                new ProgramCmd("ga-frost-feld", "Letzten Frost eintragen", d => { if (GaBuch(d).Ansicht != "plan") GaZeige(d, "plan"); HausFokus("ga-frost"); }, Tip: "Mittleres Datum des letzten Frosts in deinem Ort. Daraus rechnet Trendo die Pflanzzeiten.") { NoKi = true },
                new ProgramCmd("ga-setzen", "Pflanze setzen", d => GaSetzen(d), Tip: "Setzt die links gewählte Pflanze in das gewählte Beet (Strg+Umschalt+E)") { NoKi = true },
                new ProgramCmd("ga-folgejahr", "Folgejahr planen", d => GaFolgejahr(d), Tip: "Verteilt die Pflanzen im nächsten Jahr so, dass die Anbaupausen passen") { NoKi = true },
                new ProgramCmd("ga-csv-in", "Pflanzenliste einlesen …", d => _ = GaPickCsv(d), Level: 1, Tip: "CSV mit Name, Reihenabstand cm und Abstand cm") { NoKi = true },
            ]),
            ("Ansehen", [.. GaAnsichten.Select(a => new ProgramCmd("ga-" + a.Id, a.Name, d => GaZeige(d, a.Id), Level: a.Id is "mengen" or "pflanzen" ? 1 : 0) { NoKi = true })]),
        ],
        MainStep = d =>
        {
            var b = GaBuch(d);
            return b.Elemente.All(e => e.Art != "beet") ? "ga-beet" : b.Frost.Length == 0 ? "ga-frost-feld" : b.Pflanzungen.All(p => p.Jahr != b.Jahr) ? "ga-setzen"
                : b.Ansicht != "aufgaben" || b.Pflanzungen.Any(p => p.Jahr == b.Jahr + 1) ? "ga-aufgaben" : "ga-folgejahr";
        },
        Exports =
        [
            new("pdf", "Gartenplan mit Listen (PDF)", ".pdf", (d, f) => RzAtomic(f, t => Garten.Pdf(GaBuch(d), t))),
            new("ics", "Aufgaben für den Kalender (ICS)", ".ics", (d, f) =>
            {
                var b = GaBuch(d); if (Garten.Termine(b, b.Jahr).All(t => t.Erledigt)) throw new InvalidOperationException("Es gibt keine offenen Aufgaben. Setz Pflanzen und trag den letzten Frost ein.");
                AtomicFile.WriteAllText(f, Garten.Ics(b, b.Jahr)); return f;
            }),
            new("svg", "Plan als Zeichnung (SVG)", ".svg", (d, f) => { AtomicFile.WriteAllText(f, TimelineKit.ToSvg(Garten.Plan(GaBuch(d), true), "Gartenplan")); return f; }),
            new("csv", "Pflanzenliste (CSV)", ".csv", (d, f) => { AtomicFile.WriteAllText(f, "﻿" + Garten.PflanzenCsv(GaBuch(d))); return f; }),
        ],
        SimpleExports = 2,
        KiActions = [GaKiBeet], KiCheck = GaKiCheck, KiView = GaKiSicht, KiNurSicht = true, KiSichtExporte = ["pdf", "ics", "svg", "csv"],
        KiHint = "In „Garten planen“ legst du mit „beet.anlegen“ genau ein neues Beet an: name, breite und laenge in Metern (1,2 m ist 1.2, nicht 120), pflanzen als Komma-Liste. Erlaubte Pflanzen: " + string.Join(", ", GartenKatalog.Alle.Select(p => p.Name))
               + ". Abstände, Anzahl und Termine rechnet Trendo. Vorhandene Beete änderst du nicht.",
        Menus = d =>
        [
            new("Plan", [new("ga-key-beet", "Beet anlegen", () => ProgramRun(GartenKey, () => GaNeu(d, "beet")), "Strg+Umschalt+N"), new("ga-key-setzen", "Pflanze setzen", () => ProgramRun(GartenKey, () => GaSetzen(d)), "Strg+Umschalt+E")]),
        ],
        FirstStep = new("Beet anlegen", "Leg ein Beet an und zieh es an seinen Platz. Danach wählst du links eine Pflanze und setzt sie hinein.", d => GaNeu(d, "beet"), d => GaBuch(d).Elemente.Count == 0) { Befehl = "ga-beet" },
        Workspace = GaWorkspace, DataCheck = d => GaBuch(d),
        Status = d =>
        {
            var b = GaBuch(d); var beete = b.Elemente.Count(e => e.Art == "beet"); var w = Garten.Hinweise(b, b.Jahr).Count(h => h.Stufe == "warnung");
            var n = b.Pflanzungen.Where(p => p.Jahr == b.Jahr).Sum(p => Garten.Anzahl(Garten.Element(b, p.Beet)!, Garten.Wirksam(b, p), p.Laenge).Anzahl);
            return $"{(beete == 1 ? "1 Beet" : beete + " Beete")} · {Garten.Pflanzen(n)} {b.Jahr}" + (w == 0 ? "" : w == 1 ? " · 1 Warnung" : $" · {w} Warnungen");
        },
        Help = "Leg Beete, Wege und Bäume an und zieh sie im Plan an ihren Platz. Der goldene Griff unten rechts ändert die Größe, die Pfeiltasten schieben um 10 cm. Wähl links eine Pflanze und setz sie in das gewählte Beet. "
             + "Trendo rechnet aus Reihenabstand und Pflanzabstand, wie viele passen. Steht auf der Samentüte ein anderer Abstand, trag ihn rechts beim Streifen ein. Trag den mittleren letzten Frost deines Orts ein: Daraus kommen Pflanz- und Erntezeiten. "
             + "Die Fruchtfolge warnt, wenn eine Pflanzenfamilie zu früh auf dasselbe Beet kommt. " + GartenKatalog.PausenZaehlung + " „Folgejahr planen“ verteilt die Pflanzen neu. " + Garten.Hinweis,
    };

    // ---------------- Arbeitsfläche ----------------

    /// <summary>Umschalter für Ansichten; die gewählte ist golden umrandet.</summary>
    Control HausTabs(string key, string pre, IEnumerable<(string Id, string Name)> tabs, string aktiv, Action<string> zeige)
    {
        var bar = new WrapPanel { Name = pre + "-ansichten" };
        foreach (var (id, name) in tabs)
        {
            var an = id == aktiv; var t = GeldKnopf($"{pre}-tab-{id}", name, () => ProgramRun(key, () => zeige(id)));
            t.Background = an ? GeldWahl : Brushes.Transparent; t.BorderBrush = an ? Accent : GeldLinie; t.BorderThickness = new Thickness(1); t.Margin = new Thickness(0, 0, 6, 6);
            AutomationProperties.SetName(t, name + (an ? " (gewählt)" : "")); bar.Children.Add(t);
        }
        return bar;
    }

    static TextBlock HausZeile(string t, IBrush? farbe = null, string? name = null, bool fett = false) =>
        new() { Name = name, Text = t, Foreground = farbe ?? Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap, FontWeight = fett ? FontWeight.SemiBold : FontWeight.Normal };

    static Control HausQuellen(string name, IEnumerable<HausQuelle> quellen)
    {
        var sp = new StackPanel { Name = name, Spacing = Raster.A8 }; sp.Children.Add(H("Quellen"));
        foreach (var q in quellen)
            sp.Children.Add(new StackPanel { Children = { HausZeile(q.Titel), P($"Stand: {q.Stand}. {q.Recht}"), new SelectableTextBlock { Text = q.Adresse, Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap } } });
        return sp;
    }

    Control GaFeld(string n, string label, string wert, Action<string> set, double w = 90, bool multi = false) => GeldBeschriftet(label, GeldFeld(GartenKey, n, wert, label, set, w, multi));

    Control GaWorkspace(ProgramDocument d)
    {
        var b = GaBuch(d); var root = new Grid { Name = "ga-work", [WorkSurface.KindProperty] = "Maßstäblicher Gartenplan zum Ziehen mit Pflanzenliste, Fruchtfolge und Aufgaben (wie GrowVeg)", RowDefinitions = new RowDefinitions("Auto,*") };
        var kopf = new WrapPanel { Name = "ga-kopf" };
        kopf.Children.Add(new Border { Margin = new Thickness(0, 16, Raster.A12, 0), Child = HausTabs(GartenKey, "ga", GaAnsichten, b.Ansicht, a => GaZeige(d, a)) });
        var jahr = new StackPanel { Orientation = Orientation.Horizontal, Children = {
            GeldKnopf("ga-jahr-zurueck", "Voriges", () => ProgramRun(GartenKey, () => GaTun(d, "Jahr", x => x.Jahr--))),
            new TextBlock { Name = "ga-jahr", Text = b.Jahr.ToString(CultureInfo.InvariantCulture), Foreground = Text, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) },
            GeldKnopf("ga-jahr-vor", "Nächstes", () => ProgramRun(GartenKey, () => GaTun(d, "Jahr", x => x.Jahr++))) } };
        kopf.Children.Add(GeldBeschriftet("Gartenjahr", jahr));
        kopf.Children.Add(GaFeld("ga-frost", "Letzter Frost (Tag.Monat.)", b.Frost, t => GaFrost(d, t), 150));
        root.Children.Add(kopf);
        Control inhalt = b.Ansicht switch
        {
            "folge" => new ScrollViewer { Content = GaFolge(d, b) },
            "aufgaben" => new ScrollViewer { Content = GaAufgaben(d, b) },
            "mengen" => new ScrollViewer { Content = GaMengen(d, b) },
            "pflanzen" => new ScrollViewer { Content = GaPflanzen(d, b) },
            _ => GaPlan(d, b),
        };
        Grid.SetRow(inhalt, 1); root.Children.Add(inhalt);
        BueroFileDrop(root, GartenKey, BueroExt(".csv"), "Pflanzenlisten (.csv)", (doc, files) => { foreach (var f in files) ProgramRun(GartenKey, () => GaEinlesen(doc, f)); });
        return root;
    }

    Control GaPlan(ProgramDocument d, GartenBuch b)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("190,10,*,10,290") }; var wahl = GaPflanze(d, b);
        // Pflanzenliste
        var liste = new ListBox { Name = "ga-liste", Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0) }; var leer = P("Nicht dabei. Unter „Pflanzen und Quellen“ legst du eigene an."); leer.IsVisible = false;
        AutomationProperties.SetName(liste, "Pflanzen"); ScrollViewer.SetHorizontalScrollBarVisibility(liste, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
        GaListenFarben(liste);
        void Fuellen(string q)
        {
            var zeilen = Garten.AllePflanzen(b).Where(p => q.Length == 0 || p.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).Select(p =>
            {
                var z = new ListBoxItem
                {
                    Name = "ga-p-" + p.Id, Tag = p.Id, Padding = new Thickness(8, 4),
                    Content = new StackPanel { Children = { new TextBlock { Text = p.Name, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis }, new TextBlock { Text = $"{HausText(p.Reihe)} × {HausText(p.Abstand)} cm" + (GartenKatalog.TerminHinweis(p.Id) is null ? "" : " · Termin prüfen"), Opacity = 0.85, FontSize = Schrift.Hilfe } } },
                };
                if (GartenKatalog.TerminHinweis(p.Id) is { } th) { ToolTip.SetTip(z, th); AutomationProperties.SetHelpText(z, th); }
                AutomationProperties.SetName(z, p.Name); return z;
            }).ToList();
            liste.ItemsSource = zeilen; leer.IsVisible = zeilen.Count == 0; var gewaehlt = _gaPflanze.GetValueOrDefault(d.Id, wahl); liste.SelectedItem = zeilen.FirstOrDefault(z => (string)z.Tag! == gewaehlt);
        }
        liste.SelectionChanged += (_, _) => { if (liste.SelectedItem is ListBoxItem { Tag: string id }) _gaPflanze[d.Id] = id; };
        liste.DoubleTapped += (_, _) => { if (liste.SelectedItem is not null) ProgramRun(GartenKey, () => GaSetzen(d)); };
        var suche = new TextBox { Name = "ga-suche", Text = _gaSuche.GetValueOrDefault(d.Id, ""), PlaceholderText = "Name eingeben" }; AutomationProperties.SetName(suche, "Pflanze suchen");
        suche.TextChanged += (_, _) => { _gaSuche[d.Id] = suche.Text ?? ""; Fuellen((suche.Text ?? "").Trim()); };
        Fuellen((suche.Text ?? "").Trim());
        var setzen = GeldKnopf("ga-k-setzen", "Ins Beet setzen", () => ProgramRun(GartenKey, () => GaSetzen(d)));
        setzen.Margin = new Thickness(0, 8, 0, 0); setzen.HorizontalAlignment = HorizontalAlignment.Stretch; setzen.HorizontalContentAlignment = HorizontalAlignment.Center;
        var links = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") }; links.Children.Add(GeldBeschriftet("Pflanze suchen", suche));
        Grid.SetRow(liste, 1); links.Children.Add(liste); Grid.SetRow(leer, 1); links.Children.Add(leer); Grid.SetRow(setzen, 2); links.Children.Add(setzen); g.Children.Add(links);
        // Plan
        var c = new HausCanvas { Name = "ga-canvas", Scene = Garten.Plan(b, false, b.Aktiv), Selected = b.Aktiv.Length > 0 ? b.Aktiv : null, View = _gaZoom.GetValueOrDefault(d.Id) };
        AutomationProperties.SetName(c, "Gartenplan");
        c.ViewChanged = v => _gaZoom[d.Id] = v;
        c.Clicked = id => ProgramRun(GartenKey, () => GaWaehle(d, id));
        c.Moved = (id, x, y) => { ProgramRun(GartenKey, () => GaVerschieben(d, id, x, y)); HausFokus("ga-canvas"); };
        c.Resized = (id, x, y) => ProgramRun(GartenKey, () => { var e = Garten.Element(GaBuch(d), id)!; GaGroesse(d, id, Math.Max(20, e.B + x), Math.Max(20, e.T + y)); });
        c.DeleteSelected = id => ProgramRun(GartenKey, () => GaEntfernen(d, id));
        c.ContextMenu = BueroMenu(GartenKey, "ga-menu", () => { if (c.Selected is { } s) GaWaehle(d, s); },
            ("ga-m-setzen", "Pflanze setzen", () => GaSetzen(d), true),
            ("ga-m-drehen", "Um 90 Grad drehen", () => GaDrehen(d), true),
            ("ga-m-weg", "Entfernen", () => GaEntfernen(d, GaBuch(d).Aktiv), true));
        var rahmen = new Border { CornerRadius = new CornerRadius(Raster.Ecke), ClipToBounds = true, BorderBrush = GeldLinie, BorderThickness = new Thickness(1), Child = c }; Grid.SetColumn(rahmen, 2); g.Children.Add(rahmen);
        var rechts = new ScrollViewer { Content = GaDetails(d, b) }; Grid.SetColumn(rechts, 4); g.Children.Add(rechts);
        return g;
    }

    static readonly IBrush GaGold = new ImmutableSolidColorBrush(Color.Parse("#D9B24A")), GaDunkel = new ImmutableSolidColorBrush(Color.Parse("#1B1508"));

    /// <summary>Gewählte Pflanze: dunkle Schrift auf Gold, auch mit Fokus, beim Überfahren und beim Drücken.</summary>
    static void GaListenFarben(ListBox liste)
    {
        void Stil(string? zustand, IBrush? grund, IBrush schrift, bool gewaehlt)
        {
            var s = new Style(x => { var y = x.OfType<ListBoxItem>(); if (gewaehlt) y = y.Class(":selected"); if (zustand is not null) y = y.Class(zustand); return y.Template().OfType<ContentPresenter>(); });
            if (grund is not null) s.Setters.Add(new Setter(ContentPresenter.BackgroundProperty, grund));
            s.Setters.Add(new Setter(ContentPresenter.ForegroundProperty, schrift)); liste.Styles.Add(s);
        }
        foreach (var z in new[] { null, ":pointerover", ":pressed" }) Stil(z, null, Text, false);
        foreach (var z in new[] { null, ":focus", ":pointerover", ":pressed" }) Stil(z, GaGold, GaDunkel, true);
    }

    public void GaDrehen(ProgramDocument d)
    {
        var b = GaBuch(d); var e = Garten.Element(b, b.Aktiv) ?? throw new InvalidOperationException("Wähl zuerst eine Fläche im Plan.");
        GaGroesse(d, e.Id, e.T, e.B);
    }

    Control GaDetails(ProgramDocument d, GartenBuch b)
    {
        var sp = new StackPanel { Name = "ga-details", Spacing = Raster.A8, Margin = new Thickness(0, 0, 12, 0) };
        if (Garten.Element(b, b.Aktiv) is { } e)
        {
            var id = e.Id; sp.Children.Add(H(Garten.ArtName(e.Art)));
            sp.Children.Add(GaFeld("ga-name", "Name", e.Name, t => GaTun(d, "Name", x => Garten.Element(x, id)!.Name = HausName(t)), 240));
            sp.Children.Add(new WrapPanel { Children = {
                GaFeld("ga-breite", "Breite (m)", HausText(e.B / 100), t => GaGroesse(d, id, MassZahl(t, "Breite") * 100, Garten.Element(GaBuch(d), id)!.T)),
                GaFeld("ga-laenge", "Länge (m)", HausText(e.T / 100), t => GaGroesse(d, id, Garten.Element(GaBuch(d), id)!.B, MassZahl(t, "Länge") * 100)) } });
            sp.Children.Add(new WrapPanel { Children = { GeldKnopf("ga-k-drehen", "Drehen", () => ProgramRun(GartenKey, () => GaDrehen(d))), GeldKnopf("ga-k-weg", "Fläche entfernen", () => ProgramRun(GartenKey, () => GaEntfernen(d, id))) } });
            if (e.Art == "beet") GaStreifen(d, b, e, sp);
        }
        else sp.Children.Add(P("Klick im Plan auf eine Fläche, um sie zu ändern.", null, Schrift.Text));
        var hin = Garten.Hinweise(b, b.Jahr).OrderBy(h => h.BeetId == b.Aktiv ? 0 : 1).ToList();
        if (hin.Count > 0)
        {
            sp.Children.Add(H("Hinweise"));
            foreach (var h in hin.Take(12)) sp.Children.Add(HausZeile(h.Text, h.Stufe switch { "warnung" => K4Warn, "gut" => K4Good, _ => Muted }));
            if (hin.Count > 12) sp.Children.Add(P($"Weitere Hinweise stehen im PDF ({hin.Count - 12})."));
        }
        sp.Children.Add(H("Garten"));
        sp.Children.Add(GaFeld("ga-titel", "Name des Gartens", b.Name, t => GaTun(d, "Name", x => x.Name = HausName(t)), 240));
        sp.Children.Add(new WrapPanel { Children = {
            GaFeld("ga-g-breite", "Breite (m)", HausText(b.Breite / 100), t => GaTun(d, "Gartengröße", x => x.Breite = MassZahl(t, "Breite") * 100)),
            GaFeld("ga-g-tiefe", "Länge (m)", HausText(b.Tiefe / 100), t => GaTun(d, "Gartengröße", x => x.Tiefe = MassZahl(t, "Länge") * 100)) } });
        return sp;
    }

    /// <summary>Pflanzstreifen des gewählten Beets: Anzahl, Lage, Länge, Abstände und Pflanztag.</summary>
    void GaStreifen(ProgramDocument d, GartenBuch b, GartenElement e, StackPanel sp)
    {
        var pfl = b.Pflanzungen.Where(p => p.Beet == e.Id && p.Jahr == b.Jahr).OrderBy(p => p.Ab).ToList();
        sp.Children.Add(H($"Pflanzen {b.Jahr}")); if (pfl.Count == 0) sp.Children.Add(P("Noch leer. Wähl links eine Pflanze und setz sie ins Beet."));
        for (var i = 0; i < pfl.Count; i++)
        {
            var p = pfl[i]; var pid = p.Id; var x = Garten.Wirksam(b, p); var liste = Garten.Pflanze(b, p.Pflanze)!; var (n, r, je, _) = Garten.Anzahl(e, x, p.Laenge);
            void Aendern(string label, Action<Pflanzung> f) => GaTun(d, label, y => f(y.Pflanzungen.First(q => q.Id == pid)));
            var weg = GeldKnopf("ga-s-weg-" + i, "Entfernen", () => ProgramRun(GartenKey, () => GaTun(d, "Pflanze entfernt", y => y.Pflanzungen.RemoveAll(q => q.Id == pid))));
            AutomationProperties.SetName(weg, x.Name + " entfernen"); weg.HorizontalAlignment = HorizontalAlignment.Left;
            static double Cm(string t, string was) => t.Trim().Length == 0 ? 0 : MassZahl(t, was) is > 0 and var v ? v : throw new ArgumentException($"{was} bitte 1 bis 1000 cm. Leer gilt der Wert der Pflanzenliste.");
            var karte = new StackPanel { Spacing = 4, Children = {
                HausZeile($"{x.Name}: {Garten.Pflanzen(n)}", null, "ga-s-" + i, true),
                P(n == 0 ? Garten.KeinPlatz(b, p)! : $"{(r == 1 ? "1 Reihe" : r + " Reihen")} mit je {Garten.Pflanzen(je)}"),
                new WrapPanel { Children = {
                    GaFeld("ga-s-ab-" + i, "Ab (m)", HausText(p.Ab / 100), t => Aendern("Streifen", q => q.Ab = MassZahl(t, "Ab") * 100), 70),
                    GaFeld("ga-s-len-" + i, "Länge (m)", HausText(p.Laenge / 100), t => Aendern("Streifen", q => q.Laenge = MassZahl(t, "Länge") * 100), 70),
                    GaFeld("ga-s-tag-" + i, "Pflanztag", Garten.Start(b, p) is { } s ? BizJson.Text(s) : "", t => Aendern("Pflanztag", q => q.Datum = t.Trim().Length == 0 ? "" : HausTag(GeldDatum(t, "Pflanztag"))), 110) } },
                new WrapPanel { Children = {
                    GaFeld("ga-s-reihe-" + i, "Reihen (cm)", HausText(x.Reihe), t => Aendern("Abstand", q => q.Reihe = Cm(t, "Reihenabstand") is var v && v == liste.Reihe ? 0 : v), 90),
                    GaFeld("ga-s-abstand-" + i, "In der Reihe (cm)", HausText(x.Abstand), t => Aendern("Abstand", q => q.Abstand = Cm(t, "Abstand") is var v && v == liste.Abstand ? 0 : v), 90) } } } };
            if (p.Reihe > 0 || p.Abstand > 0) karte.Children.Add(P($"Eigener Abstand. Liste: {HausText(liste.Reihe)} × {HausText(liste.Abstand)} cm. Feld leeren setzt ihn zurück."));
            if (GartenKatalog.TerminHinweis(p.Pflanze) is { } th && p.Datum.Length == 0) karte.Children.Add(P(th));
            karte.Children.Add(weg); sp.Children.Add(GeldKarte(karte));
        }
    }

    Control GaFolge(ProgramDocument d, GartenBuch b)
    {
        var sp = new StackPanel { Name = "ga-folge-blatt", Spacing = Raster.A12, Margin = new Thickness(0, 0, 14, 8) }; var beete = b.Elemente.Where(e => e.Art == "beet").ToList();
        if (beete.Count == 0) { sp.Children.Add(P("Leg zuerst ein Beet an.", null, Schrift.Text)); return sp; }
        var jahre = b.Pflanzungen.Select(p => p.Jahr).Append(b.Jahr).Distinct().Where(j => Math.Abs(j - b.Jahr) <= 4).Order().TakeLast(6).ToList();
        var t = new Grid { ColumnDefinitions = new ColumnDefinitions("140" + string.Concat(jahre.Select(_ => ",*"))), RowDefinitions = new RowDefinitions(string.Join(",", Enumerable.Repeat("Auto", beete.Count + 1))) };
        void Zelle(Control c, int z, int s) { var r = new Border { Child = c, Padding = new Thickness(8, 6), BorderBrush = GeldLinie, BorderThickness = new Thickness(0, 0, 0, 1) }; Grid.SetRow(r, z); Grid.SetColumn(r, s); t.Children.Add(r); }
        Zelle(HausZeile("Beet", Muted), 0, 0);
        for (var i = 0; i < beete.Count; i++) Zelle(HausZeile(beete[i].Name, null, null, true), i + 1, 0);
        for (var j = 0; j < jahre.Count; j++)
        {
            var jahr = jahre[j]; Zelle(HausZeile(jahr.ToString(CultureInfo.InvariantCulture), jahr == b.Jahr ? Accent : Text, null, true), 0, j + 1);
            var frueh = Garten.Hinweise(b, jahr).Where(h => h.Text.Contains("standen hier schon", StringComparison.Ordinal)).Select(h => h.BeetId).ToHashSet();
            for (var i = 0; i < beete.Count; i++)
            {
                var pfl = b.Pflanzungen.Where(p => p.Beet == beete[i].Id && p.Jahr == jahr).Select(p => Garten.Pflanze(b, p.Pflanze)!).DistinctBy(p => p.Id).ToList(); var z = new StackPanel();
                foreach (var p in pfl) { z.Children.Add(HausZeile(p.Name)); z.Children.Add(P(p.Familie)); }
                if (pfl.Count == 0) z.Children.Add(P("leer"));
                if (frueh.Contains(beete[i].Id)) z.Children.Add(HausZeile("Zu früh wieder hier", K4Warn));
                Zelle(z, i + 1, j + 1);
            }
        }
        sp.Children.Add(GeldKarte(t, "ga-folge-tabelle"));
        sp.Children.Add(GeldKnopf("ga-k-folgejahr", $"{b.Jahr + 1} planen", () => ProgramRun(GartenKey, () => GaFolgejahr(d))));
        foreach (var h in jahre.SelectMany(j => Garten.Hinweise(b, j)).Where(h => h.Stufe == "warnung").Select(h => h.Text).Distinct().Take(20)) sp.Children.Add(HausZeile(h, K4Warn));
        var q = GartenKatalog.Quellen.First(x => x.Id == "pause");
        sp.Children.Add(P("Anbaupausen: " + string.Join(", ", GartenKatalog.Pausen.Where(x => x.Value > 0).Select(x => $"{x.Key} {x.Value} Jahre")) + $". Quelle: {q.Titel}, {q.Stand}. Andere Ratgeber nennen leicht andere Werte."));
        sp.Children.Add(HausZeile(GartenKatalog.PausenZaehlung, null, "ga-pause-zaehlung"));
        return sp;
    }

    Control GaAufgaben(ProgramDocument d, GartenBuch b)
    {
        var sp = new StackPanel { Name = "ga-aufgaben-liste", Spacing = Raster.A8, Margin = new Thickness(0, 0, 14, 8) }; var termine = Garten.Termine(b, b.Jahr); var monat = 0; var de = CultureInfo.GetCultureInfo("de-DE");
        if (b.Frost.Length == 0) sp.Children.Add(HausZeile("Trag oben den letzten Frost ein. Dann stehen hier die Termine zum Vorziehen, Pflanzen und Ernten.", K4Warn));
        else if (termine.Count == 0) sp.Children.Add(P($"Für {b.Jahr} ist noch nichts geplant.", null, Schrift.Text));
        for (var i = 0; i < termine.Count; i++)
        {
            var t = termine[i]; var key = t.Key; var mj = t.Von.Year * 12 + t.Von.Month;
            if (mj != monat) { monat = mj; sp.Children.Add(H(t.Von.ToString("MMMM yyyy", de))); }
            var c = new CheckBox { Name = "ga-t-" + i, IsChecked = t.Erledigt, Content = new StackPanel { Children = { HausZeile($"{BizJson.Text(t.Von)}{(t.Bis > t.Von ? " bis " + BizJson.Text(t.Bis) : "")}: {t.Titel}", t.Erledigt ? Muted : Text), P(t.Info) } } };
            AutomationProperties.SetName(c, t.Titel + " erledigt");
            c.IsCheckedChanged += (_, _) => ProgramRun(GartenKey, () => GaTun(d, "Aufgabe abgehakt", x => { if (!x.Erledigt.Remove(key)) x.Erledigt.Add(key); }));
            if (t.Art != "eigene") { sp.Children.Add(c); continue; }
            var weg = GeldKnopf("ga-t-weg-" + i, "Entfernen", () => ProgramRun(GartenKey, () => GaTun(d, "Aufgabe entfernt", x => { x.Aufgaben.RemoveAll(a => a.Id == key); x.Erledigt.Remove(key); })));
            AutomationProperties.SetName(weg, t.Titel + " entfernen"); weg.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { c, weg } });
        }
        var tag = new TextBox { Name = "ga-neu-tag", Width = 120, PlaceholderText = $"01.03.{b.Jahr}" }; var text = new TextBox { Name = "ga-neu-text", Width = 320, PlaceholderText = "z. B. Beete lockern", MaxLength = 200 };
        AutomationProperties.SetName(tag, "Datum der Aufgabe"); AutomationProperties.SetName(text, "Eigene Aufgabe");
        sp.Children.Add(H("Eigene Aufgabe"));
        sp.Children.Add(new WrapPanel { Children = { GeldBeschriftet("Datum", tag), GeldBeschriftet("Aufgabe", text), GeldBeschriftet(" ", GeldKnopf("ga-neu", "Hinzufügen", () => ProgramRun(GartenKey, () =>
        {
            var dt = GeldDatum(tag.Text ?? "", "Datum"); var tx = (text.Text ?? "").Trim(); if (tx.Length == 0) throw new ArgumentException("Schreib dazu, was zu tun ist.");
            GaTun(d, "Eigene Aufgabe", x => x.Aufgaben.Add(new() { Id = BizJson.NewId("t"), Datum = HausTag(dt), Text = tx }));
            if (dt.Year != b.Jahr) _progMsg[GartenKey] = $"Die Aufgabe steht im Gartenjahr {dt.Year}.";
        }))) } });
        sp.Children.Add(GaFeld("ga-notiz", "Notiz (bekommt keine KI)", b.Notiz, t => GaTun(d, "Notiz", x => x.Notiz = t.Length > 4000 ? t[..4000] : t), 460, true));
        return sp;
    }

    Control GaMengen(ProgramDocument d, GartenBuch b)
    {
        var m = Garten.Mengen(b); var sp = new StackPanel { Name = "ga-mengen-blatt", Spacing = Raster.A12, Margin = new Thickness(0, 0, 14, 8) };
        static string Sack(int n) => n == 1 ? "1 Sack" : n + " Säcke";
        sp.Children.Add(new WrapPanel { Children = { GeldKennzahl("ga-m-flaeche", "Beetfläche", HausText(Math.Round(m.Beetflaeche, 2)) + " m²"), GeldKennzahl("ga-m-erde", "Erde", Sack(m.ErdeSaecke)),
            GeldKennzahl("ga-m-mulch", "Mulch", Sack(m.MulchSaecke)), GeldKennzahl("ga-m-wasser", "Gießen je Woche", HausText(Math.Round(m.WasserWoche)) + " Liter") } });
        Control F(string n, string label, double wert, Action<GartenBuch, double> set) => GaFeld(n, label, HausText(wert), t => GaTun(d, label, x => set(x, MassZahl(t, label))), 120);
        sp.Children.Add(new WrapPanel { Children = { F("ga-m-hoehe", "Erde auffüllen (cm)", b.Fuellhoehe, (x, v) => x.Fuellhoehe = v), F("ga-m-sack", "Sack Erde (Liter)", b.SackErde, (x, v) => x.SackErde = v),
            F("ga-m-dicke", "Mulchdicke (cm)", b.Mulch, (x, v) => x.Mulch = v), F("ga-m-msack", "Sack Mulch (Liter)", b.SackMulch, (x, v) => x.SackMulch = v), F("ga-m-regen", "Regen (mm je Woche)", b.Regen, (x, v) => x.Regen = v) } });
        sp.Children.Add(H("Rechenweg")); foreach (var z in m.Rechenweg) sp.Children.Add(HausZeile(z));
        sp.Children.Add(P("Quelle: USDA Home and Garden Bulletin 202, November 1985. Wasser rund 1 Zoll (25,4 mm) je Woche, organischer Mulch 4 bis 6 Zoll (10 bis 15 cm). Sandboden und Hitze brauchen mehr Wasser."));
        return sp;
    }

    Control GaPflanzen(ProgramDocument d, GartenBuch b)
    {
        var sp = new StackPanel { Name = "ga-pflanzen-blatt", Spacing = Raster.A12, Margin = new Thickness(0, 0, 14, 8) }; var de = CultureInfo.GetCultureInfo("de-DE");
        sp.Children.Add(GeldKarte(GaFormular(d, b), "ga-e-karte"));
        var alle = Garten.AllePflanzen(b).ToList(); var t = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,2*,110,130,130,Auto"), RowDefinitions = new RowDefinitions(string.Join(",", Enumerable.Repeat("Auto", alle.Count + 1))) };
        void Zelle(Control c, int z, int s) { c.Margin = new Thickness(0, 3, 10, 3); c.VerticalAlignment = VerticalAlignment.Center; Grid.SetRow(c, z); Grid.SetColumn(c, s); t.Children.Add(c); }
        foreach (var (s, i) in new[] { "Pflanze", "Familie", "Abstand", "Pflanzzeit", "Ernte nach" }.Select((s, i) => (s, i))) Zelle(HausZeile(s, Muted), 0, i);
        for (var i = 0; i < alle.Count; i++)
        {
            var p = alle[i]; var id = p.Id; var f = Garten.Fenster(b, p, b.Jahr);
            Zelle(HausZeile(p.Name), i + 1, 0); Zelle(HausZeile(p.Familie, Muted), i + 1, 1); Zelle(HausZeile($"{HausText(p.Reihe)} × {HausText(p.Abstand)} cm"), i + 1, 2);
            Zelle(HausZeile((f is { } x ? $"{x.Von.ToString("dd.MM.", de)} bis {x.Bis.ToString("dd.MM.", de)}" : (b.Frost.Length == 0 ? "Frost fehlt" : "keine Angabe")) + (GartenKatalog.TerminHinweis(id) is null ? "" : "\nTermin prüfen")), i + 1, 3);
            Zelle(HausZeile(p.ErnteVon == 0 ? "keine Angabe" : p.ErnteVon == p.ErnteBis ? $"{p.ErnteVon} Tagen" : $"{p.ErnteVon} bis {p.ErnteBis} Tagen"), i + 1, 4);
            var k = GeldKnopf("ga-l-" + id, i < b.Eigene.Count ? "Ändern" : "Anpassen", () => { _gaForm[d.Id] = id; Show(GartenKey); }, "Werte in die Felder oben übernehmen"); AutomationProperties.SetName(k, p.Name + " anpassen"); Zelle(k, i + 1, 5);
        }
        sp.Children.Add(GeldKarte(t, "ga-tabelle"));
        sp.Children.Add(P("Buschbohne: Die Quelle nennt 55 bis 75 Tage für grüne Bohnenkerne. Zarte Schoten sind früher reif. " + Garten.Hinweis));
        sp.Children.Add(P("Feldsalat, Knoblauch, Grünkohl und Rosenkohl: " + GartenKatalog.TerminHinweis("feldsalat")));
        sp.Children.Add(GeldKarte(HausQuellen("ga-quellen", GartenKatalog.Quellen)));
        return sp;
    }

    /// <summary>Eigene Pflanze anlegen oder ändern; „Anpassen“ füllt die Felder mit einer Katalogpflanze vor.</summary>
    Control GaFormular(ProgramDocument d, GartenBuch b)
    {
        var de = CultureInfo.GetCultureInfo("de-DE"); var vorlage = Garten.Pflanze(b, _gaForm.GetValueOrDefault(d.Id) ?? ""); var eigen = vorlage is not null && b.Eigene.Any(p => p.Id == vorlage.Id); var v = vorlage ?? new GartenPflanze { Familie = GartenKatalog.Andere };
        var zeile = new WrapPanel(); var kopf = new WrapPanel();
        TextBox T(Panel wo, string n, string label, string wert, double w) { var t = new TextBox { Name = n, Text = wert, Width = w, HorizontalAlignment = HorizontalAlignment.Left }; AutomationProperties.SetName(t, label); wo.Children.Add(GeldBeschriftet(label, t)); return t; }
        static string Z(double x) => x > 0 ? HausText(x) : "";
        var fenster = vorlage is not null && !eigen ? Garten.Fenster(b, v, b.Jahr) : null;
        var name = T(kopf, "ga-e-name", "Name", eigen || vorlage is null ? v.Name : v.Name + " (eigene)", 190);
        var fam = new ComboBox { Name = "ga-e-familie", ItemsSource = GartenKatalog.Pausen.Keys.ToList(), SelectedItem = v.Familie, MinWidth = 200 }; AutomationProperties.SetName(fam, "Pflanzenfamilie"); kopf.Children.Add(GeldBeschriftet("Pflanzenfamilie", fam));
        var quelle = T(kopf, "ga-e-quelle", "Quelle", eigen ? v.Quelle : "Samentüte", 190);
        var reihe = T(zeile, "ga-e-reihe", "Reihen (cm)", Z(v.Reihe), 80); var abst = T(zeile, "ga-e-abstand", "Abstand (cm)", Z(v.Abstand), 80); var tiefe = T(zeile, "ga-e-tiefe", "Saattiefe (cm)", Z(v.Tiefe), 80);
        var ab = T(zeile, "ga-e-ab", "Pflanzen ab", fenster?.Von.ToString("dd.MM.", de) ?? v.Ab, 90); var bis = T(zeile, "ga-e-ende", "Pflanzen bis", fenster?.Bis.ToString("dd.MM.", de) ?? v.Bis, 90);
        var ev = T(zeile, "ga-e-von", "Ernte ab Tage", Z(v.ErnteVon), 80); var eb = T(zeile, "ga-e-bis", "Ernte bis Tage", Z(v.ErnteBis), 80); var vz = T(zeile, "ga-e-vorzucht", "Vorzucht (Wochen)", Z(v.Vorzucht), 80);
        var jung = new CheckBox { Name = "ga-e-jung", Content = "Als Jungpflanze setzen", IsChecked = v.Jungpflanze };
        void Sichern()
        {
            static double N(TextBox t) => (t.Text ?? "").Trim().Length == 0 ? 0 : MassZahl(t.Text!, AutomationProperties.GetName(t)!);
            static int G(TextBox t) => N(t) is <= 10000 and var x ? (int)x : throw new ArgumentException(AutomationProperties.GetName(t) + ": Die Zahl ist zu groß.");
            var p = new GartenPflanze { Id = eigen ? v.Id : BizJson.NewId("e"), Name = (name.Text ?? "").Trim(), Familie = fam.SelectedItem as string ?? GartenKatalog.Andere, Reihe = N(reihe), Abstand = N(abst), Tiefe = N(tiefe), ErnteVon = G(ev), ErnteBis = Math.Max(G(eb), G(ev)),
                Vorzucht = G(vz), Jungpflanze = jung.IsChecked == true, Ab = (ab.Text ?? "").Trim(), Bis = (bis.Text ?? "").Trim(), Quelle = (quelle.Text ?? "").Trim() };
            if (Garten.AllePflanzen(b).Any(x => x.Id != p.Id && x.Name.Equals(p.Name, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException($"„{p.Name}“ gibt es schon. Nimm einen anderen Namen.");
            GaTun(d, "Eigene Pflanze", x => { x.Eigene.RemoveAll(y => y.Id == p.Id); x.Eigene.Add(p); });
            _gaForm.Remove(d.Id); _gaPflanze[d.Id] = p.Id; _progMsg[GartenKey] = $"„{p.Name}“ steht jetzt in deiner Pflanzenliste.";
        }
        var knoepfe = new WrapPanel { Margin = new Thickness(0, 6, 0, 0), Children = { GeldKnopf("ga-e-ok", eigen ? "Änderungen übernehmen" : "Pflanze anlegen", () => ProgramRun(GartenKey, Sichern)), GeldKnopf("ga-e-csv", "Liste einlesen …", () => _ = GaPickCsv(d)) } };
        if (vorlage is not null) knoepfe.Children.Add(GeldKnopf("ga-e-leer", "Felder leeren", () => { _gaForm.Remove(d.Id); Show(GartenKey); }));
        if (eigen) knoepfe.Children.Add(GeldKnopf("ga-e-weg", "Pflanze löschen", () => ProgramRun(GartenKey, () =>
        {
            if (b.Pflanzungen.Any(p => p.Pflanze == v.Id)) throw new InvalidOperationException($"„{v.Name}“ steht noch in einem Beet. Entfern sie dort zuerst.");
            GaTun(d, "Eigene Pflanze gelöscht", x => x.Eigene.RemoveAll(p => p.Id == v.Id)); _gaForm.Remove(d.Id);
        })));
        return new StackPanel { Spacing = 4, Children = { H(eigen ? "Eigene Pflanze ändern" : "Eigene Pflanze anlegen"), kopf, zeile, jung, knoepfe } };
    }
}
