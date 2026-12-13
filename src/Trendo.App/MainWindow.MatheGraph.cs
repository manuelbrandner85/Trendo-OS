using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;

namespace Trendo.App;

/// <summary>T-0829c Mathe-Helfer als Graphrechner: links die Algebra-Liste (Funktionen, Punkte, Regler, Werte, Figuren) mit den Rechnungen, in der Mitte die
/// Graphfläche <see cref="FunctionPlotView"/>, rechts die Angaben zum gewählten Objekt oder der Rechenweg. Gespeichert werden nur Festlegungen („objekte“);
/// Werte, Nullstellen und Schnittpunkte rechnet immer der Kern (<see cref="GraphWelt"/>, <see cref="FunktionsAnalyse"/>).</summary>
public partial class MainWindow
{
    /// <summary>Gewähltes Objekt der Graphfläche je Dokument (nur Ansicht).</summary>
    readonly Dictionary<string, string> _mhObj = [];
    /// <summary>Aus einem Foto gelesene Zeilen je Dokument – erst nach Klick eine Eingabe, nie ungefragt gerechnet.</summary>
    readonly Dictionary<string, List<string>> _mhFoto = [];
    /// <summary>Bedienelement, das nach dem Neuzeichnen wieder den Fokus bekommt.</summary>
    string? _mhFokus;
    readonly HashSet<string> _mhBlattOffen = [];
    FunctionPlotView? _mhPlot; StackPanel? _mhAlgebraListe;
    readonly Dictionary<string, TextBlock> _mhTexte = [];
    TextBlock? _mhSicht;
    (string Json, GraphWelt Welt)? _mhWelt;
    /// <summary>Dokument, zu dem <see cref="_mhPlot"/> und die Algebra-Texte gehören – bei zwei offenen Blättern nie das falsche beschreiben.</summary>
    string? _mhPlotDoc;
    /// <summary>Rechnungsliste und Rechenweg zum Auffrischen, ohne die Seite neu aufzubauen (Fokus und Mausklick bleiben heil).</summary>
    ContentControl? _mhListeHost, _mhDetailHost;

    /// <summary>Textfeld, das jeden Tastendruck sofort ins Dokument schreibt – ein Rückgängig-Schritt je Eingabe, kein Neuaufbau beim Verlassen.</summary>
    static TextBox WiBox(ProgramDocument d, string key, string name, string label, int max = 2000, bool mehrzeilig = false, Action<string>? live = null)
    {
        var t = new TextBox { Name = name, PlaceholderText = label, MaxLength = max, AcceptsReturn = mehrzeilig, TextWrapping = mehrzeilig ? TextWrapping.Wrap : TextWrapping.NoWrap, MinHeight = mehrzeilig ? 80 : 0 };
        AutomationProperties.SetName(t, label); FeldFuellen(t, d.Text(key), d.ReadOnly); var schritt = new LaufenderSchritt(d, label);
        FlaechenFeld(t, schritt, () => { var neu = t.Text ?? ""; if (neu != d.Text(key)) schritt.Schreibe(x => x[key] = neu); live?.Invoke(neu); });
        return t;
    }

    /// <summary>T-0829c: Ein Feld, das jede Eingabe sofort ins Dokument schreibt, samt Anmeldung bei <see cref="OffeneEingaben"/> (Avalonia meldet <c>TextChanged</c> verzögert; Speichern, Export usw. holen den Text deshalb selbst ab).
    /// Geschrieben wird nur, was seit dem letzten Mal im Feld geändert wurde – ein gekürzt gezeigter Anfangstext oder ein zurückgenommener Schritt wird nie zurückgeschrieben.</summary>
    static void FlaechenFeld(TextBox t, LaufenderSchritt? schritt, Action schreiben)
    {
        var stand = t.Text ?? "";
        void Nimm() { var neu = t.Text ?? ""; if (neu == stand) return; stand = neu; schreiben(); }
        t.TextChanged += (_, _) => Nimm(); t.LostFocus += (_, _) => { Nimm(); schritt?.Beende(); };
        OffeneEingaben.Anmelden(t, schliessen => { Nimm(); if (schliessen) schritt?.Beende(); });
    }

    /// <summary>Noch nicht verstandene Eingaben („x^2 +“) stehen als Entwurf in den Begleitdaten: gespeichert, aber kein Rückgängig-Schritt.</summary>
    static string? MhEntwurf(ProgramDocument d, string feld) => (d.Meta["entwurf"] as JsonObject)?[feld] is { } n ? Js(n) : null;
    static void MhEntwurfSetzen(ProgramDocument d, string feld, string? text)
    {
        if (d.ReadOnly || MhEntwurf(d, feld) == text) return;
        d.EditMeta(m => { var e = m["entwurf"] as JsonObject; if (e is null) m["entwurf"] = e = new JsonObject(); if (text is null) e.Remove(feld); else e[feld] = text; if (e.Count == 0) m.Remove("entwurf"); });
    }

    static readonly string[] MhFarbenDunkel = ["#E3B83A", "#45C4B4", "#F47C7F", "#F59C52", "#B39DFA", "#8CC46A"], MhFarbenHell = ["#8A6A00", "#0B7A6F", "#C22F34", "#B4540A", "#6B46C1", "#44761C"],
        MhFarbNamen = ["Gold", "Türkis", "Rot", "Orange", "Violett", "Grün"];
    static Color MhFarbe(int i, bool hell) => Color.Parse((hell ? MhFarbenHell : MhFarbenDunkel)[((i % 6) + 6) % 6]);

    // Meldefarben mit genug Kontrast in beiden Farbwelten
    static IBrush MhWarn => ThemeIsLight ? Brush.Parse("#9A4B00") : K4Warn;
    static IBrush MhGut => ThemeIsLight ? Brush.Parse("#15702F") : K4Good;
    static IBrush MhFalsch => ThemeIsLight ? Brush.Parse("#B42318") : K4Bad;

    // ---------- Daten ----------
    static GraphObjekt MhObjekt(JsonNode? n) => new(Js(n?["name"]), Js(n?["art"]), Js(n?["def"]))
    {
        Min = ProgramDocument.ToNumber(n?["min"], -5), Max = ProgramDocument.ToNumber(n?["max"], 5), Schritt = ProgramDocument.ToNumber(n?["schritt"], 0.1),
    };

    static JsonObject MhObjektJson(GraphObjekt o, int farbe)
    {
        var j = new JsonObject { ["name"] = o.Name, ["art"] = o.Art, ["def"] = o.Def, ["farbe"] = farbe, ["sichtbar"] = true };
        if (o.Art == "regler") { j["min"] = o.Min; j["max"] = o.Max; j["schritt"] = o.Schritt; }
        return j;
    }

    static IEnumerable<JsonObject> MhObjektKnoten(ProgramDocument d) => d.List("objekte").OfType<JsonObject>().Where(n => Js(n["name"]).Length > 0);
    public static IReadOnlyList<GraphObjekt> MhObjekte(ProgramDocument d) => [.. MhObjektKnoten(d).Select(MhObjekt)];
    static List<string> MhNamen(ProgramDocument d) => [.. MhObjekte(d).Select(o => o.Name)];
    static int MhFarbNr(JsonObject n) => (int)ProgramDocument.ToNumber(n["farbe"]);
    static bool MhZeichenbar(string art) => art is "funktion" or "punkt" or "figur";

    public GraphWelt MhWelt(ProgramDocument d)
    {
        var j = d.List("objekte").ToJsonString(); if (_mhWelt is { } w && w.Json == j) return w.Welt;
        var neu = new GraphWelt(MhObjekte(d)); _mhWelt = (j, neu); return neu;
    }

    static List<PlotObjekt> MhPlotObjekte(ProgramDocument d, GraphWelt welt, bool hell) =>
        [.. MhObjektKnoten(d).Where(n => n["sichtbar"].AsBool(true) && MhZeichenbar(Js(n["art"]))).Select(n => new PlotObjekt(Js(n["name"]), Js(n["art"]), welt[Js(n["name"])], MhFarbe(MhFarbNr(n), hell))).Where(o => o.Wert.Fehler is null)];

    public string? MhGewaehlt(ProgramDocument d) => _mhObj.TryGetValue(d.Id, out var n) && MhObjekte(d).Any(o => o.Name == n) ? n : null;
    public void MhWaehleObjekt(ProgramDocument d, string? name) { if (name is null) _mhObj.Remove(d.Id); else _mhObj[d.Id] = name; Show(MatheKey); }

    static JsonObject MhKnoten(JsonObject x, string name) => ((JsonArray)x["objekte"]!).OfType<JsonObject>().First(o => Js(o["name"]) == name);
    static void MhObjektAendern(ProgramDocument d, string name, string label, Action<JsonObject> a) => d.Edit(label, x => a(MhKnoten(x, name)));
    static string MhZahltext(double v) => Math.Round(v, 9).ToString("0.#########", CultureInfo.GetCultureInfo("de-DE"));

    // ---------- Eingabe ----------
    string MhText(ProgramDocument d) => (_mhTyped.GetValueOrDefault(d.Id) ?? d.Text("eingabe")).Trim();

    /// <summary>Getipptes in der Eingabezeile steht immer auch im Dokument (kein Rückgängig-Schritt). Nach Rückgängig, Wiederholen oder Zurücksetzen bleibt offener Text stehen.</summary>
    void MhEingabeSichern(ProgramDocument d)
    {
        if (!d.ReadOnly && _mhTyped.TryGetValue(d.Id, out var t) && t != d.Text("eingabe")) d.Track(x => x["eingabe"] = t);
    }

    /// <summary>Enter in der Eingabezeile: Festlegungen („f(x) = …“, „a = 2“, „A = (1; 2)“, „Kreis(A; 3)“) kommen auf die Graphfläche, alles andere wird gerechnet.
    /// Ist eine Aufgabenart gewählt, wird immer gerechnet.</summary>
    public void MhEnter(ProgramDocument d)
    {
        _mhFokus = "mh-eingabe"; var text = MhText(d);
        if (d.Text("art", "auto") == "auto" && text.Length > 0 && GraphWelt.Eingabe(text, MhNamen(d)) is { } o) MhFestlegen(d, [o]); else MhRechnen(d);
    }

    /// <summary>„Zeichnen“: auch ein einfacher Term in x wird eine Funktion; eine Gleichung zeichnet beide Seiten (Schnittpunkte = Lösungen).</summary>
    public void MhZeichnen(ProgramDocument d)
    {
        _mhFokus = "mh-eingabe"; var text = MhText(d); if (text.Length == 0) throw new ArgumentException("Tippe oben eine Funktion ein, z. B. f(x) = x² − 4.");
        var namen = MhNamen(d);
        if (GraphWelt.Eingabe(text, namen, immer: true) is { } o) { MhFestlegen(d, [o]); return; }
        var s = text.Split('=');
        if (s.Length != 2 || text.Contains(';')) throw new ArgumentException("Das lässt sich nicht zeichnen. Beispiele: f(x) = x² − 4, A = (1; 2), Kreis(A; 3) oder eine Gleichung in x.");
        var a = GraphWelt.Eingabe(s[0], namen, immer: true); var b = GraphWelt.Eingabe(s[1], a is null ? namen : [.. namen, a.Name], immer: true);
        if (a is not { Art: "funktion" } || b is not { Art: "funktion" } || a.Def.Contains('y') || b.Def.Contains('y')) throw new ArgumentException("Beide Seiten einer Gleichung lassen sich nur zeichnen, wenn allein x vorkommt, z. B. x² = 2x + 3.");
        MhFestlegen(d, [a, b]); Melde(MatheKey, d, $"{a.Name} ist die linke, {b.Name} die rechte Seite. Wo sich die Kurven schneiden, liegen die Lösungen.");
    }

    /// <summary>Objekte anlegen oder (bei gleichem Namen) ersetzen – mit fehlenden Reglern, ein Rückgängig-Schritt. Was der Kern nicht versteht, wird nicht angelegt.</summary>
    void MhFestlegen(ProgramDocument d, IReadOnlyList<GraphObjekt> neu, bool eingabe = true)
    {
        var da = MhObjekte(d).ToList(); var alle = new List<GraphObjekt>();
        foreach (var o in neu) alle.AddRange([.. GraphWelt.FehlendeRegler(o, [.. da, .. alle]), o]);
        var danach = da.Where(x => alle.All(y => y.Name != x.Name)).Concat(alle).ToList();
        if (danach.Count > GraphWelt.MaxObjekte) throw new ArgumentException($"Mehr als {GraphWelt.MaxObjekte} Objekte passen nicht auf die Graphfläche. Lösche zuerst eins.");
        var welt = new GraphWelt(danach); foreach (var o in alle) if (welt[o.Name].Fehler is { } f) throw new ArgumentException(f);
        d.Edit((da.Any(x => x.Name == neu[0].Name) ? "Geändert: " : "Neu: ") + neu[0].Name, x =>
        {
            var a = (JsonArray)(x["objekte"] ??= new JsonArray());
            foreach (var o in alle)
            {
                if (a.OfType<JsonObject>().FirstOrDefault(n => Js(n["name"]) == o.Name) is { } alt) { a[a.IndexOf(alt)] = MhObjektJson(o, MhFarbNr(alt)); continue; }
                var belegt = a.OfType<JsonObject>().Where(n => MhZeichenbar(Js(n["art"]))).Select(MhFarbNr).ToList();
                a.Add(MhObjektJson(o, Enumerable.Range(0, 6).OrderBy(i => belegt.Count(b => b == i)).ThenBy(i => i).First()));
            }
            if (eingabe) x["eingabe"] = "";
        });
        if (eingabe) _mhTyped.Remove(d.Id); foreach (var o in alle) MhEntwurfSetzen(d, o.Name + ".def", null);
        _mhObj[d.Id] = neu[0].Name; var regler = alle.Where(o => !neu.Contains(o)).Select(o => o.Name).ToList();
        Melde(MatheKey, d, MhKurz(welt[neu[0].Name].Anzeige) + (regler.Count == 0 ? "" : $" – Schieberegler {string.Join(", ", regler)} angelegt."));
    }

    public void MhObjektLoeschen(ProgramDocument d, string name)
    {
        var vorher = MhWelt(d); d.Edit("Gelöscht: " + name, x => ((JsonArray)x["objekte"]!).Remove(MhKnoten(x, name))); _mhObj.Remove(d.Id); foreach (var feld in new[] { "def", "min", "max", "schritt" }) MhEntwurfSetzen(d, name + "." + feld, null);
        var w = MhWelt(d); var offen = MhObjekte(d).Where(o => w[o.Name].Fehler is not null && vorher[o.Name].Fehler is null).Select(o => o.Name).ToList();
        Melde(MatheKey, d, $"{name} gelöscht" + (offen.Count > 0 ? $". Noch gebraucht von: {string.Join(", ", offen)}. Rückgängig holt {name} zurück." : " – Rückgängig holt es zurück."));
    }

    void MhHolen(ProgramDocument d, string name)
    {
        var o = MhObjekte(d).First(x => x.Name == name); _mhTyped[d.Id] = o.Art == "funktion" ? $"{name}(x) = {o.Def}" : $"{name} = {o.Def}"; _mhFokus = "mh-eingabe";
        if (d.Text("art", "auto") != "auto") d.Set("art", "auto", "Aufgabenart");
    }

    void MhAbleitungZeichnen(ProgramDocument d, string name) => MhFestlegen(d, [new GraphObjekt(GraphWelt.FreierName("funktion", MhNamen(d)), "funktion", name + "'(x)")], eingabe: false);

    // ---------- Ausschnitt ----------
    static PlotBlick MhStart(ProgramDocument d)
    {
        double a = -10, b = 10;
        try { a = Calc.Eval(d.Text("graphVon", "-10")); b = Calc.Eval(d.Text("graphBis", "10")); } catch (Exception e) when (e is FormatException or DivideByZeroException or OverflowException) { }
        var s = new PlotBlick(a, b, 0, 1); return b > a && s.Gueltig ? s : new(-10, 10, 0, 1);
    }

    static PlotBlick MhBlick(ProgramDocument d)
    {
        static double Z(JsonNode? n) => ProgramDocument.ToNumber(n, double.NaN);
        var s = MhStart(d); if (d.Meta["graphBlick"] is not JsonObject m || Z(m["von"]) != s.X0 || Z(m["bis"]) != s.X1) return s; // x-Bereich neu festgelegt: der gilt
        var b = new PlotBlick(Z(m["x0"]), Z(m["x1"]), Z(m["y"]), Z(m["skala"])); return b.Gueltig ? b : s;
    }

    static void MhBlickMerken(ProgramDocument d, PlotBlick b)
    {
        if (d.ReadOnly) return; var s = MhStart(d); // nur Ansicht, kein Rückgängig-Schritt
        d.EditMeta(m => m["graphBlick"] = new JsonObject { ["x0"] = b.X0, ["x1"] = b.X1, ["y"] = b.YMitte, ["skala"] = b.Skala, ["von"] = s.X0, ["bis"] = s.X1 });
    }

    // ---------- Arbeitsfläche ----------
    Border MhBereich(Control inhalt, string name) => new()
    {
        Name = name, Child = inhalt, Padding = new Thickness(Raster.A12, Raster.A8), CornerRadius = new CornerRadius(Raster.Ecke), BorderBrush = Edge, BorderThickness = new Thickness(1), Background = Brushes.Transparent,
    };

    static ScrollViewer MhRolle(string name, StackPanel inhalt)
    {
        inhalt.Spacing = Raster.A12; inhalt.Margin = new Thickness(0, 0, Raster.A8, 0);
        return new ScrollViewer { Name = name, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = inhalt };
    }

    Control MhWorkspace(ProgramDocument d)
    {
        MeldungPruefen(MatheKey, d); MhEingabeSichern(d); _mhTexte.Clear(); _mhSicht = null; _mhPlotDoc = d.Id; var fokus = _mhFokus ?? (_mhPlot is { IsFocused: true } ? "mh-flaeche" : null); _mhFokus = null;
        var welt = MhWelt(d); var gew = MhGewaehlt(d);
        var rs = new StackPanel(); if (_mhFoto.TryGetValue(d.Id, out var foto)) rs.Children.Add(MhFotoKarte(d, foto));
        rs.Children.Add(gew is not null ? MhObjektBereich(d, welt, gew) : d.List("rechnungen").Count > 0 ? _mhDetailHost = new ContentControl { Content = MhDetail(d, MhAuswahl(d)), HorizontalContentAlignment = HorizontalAlignment.Stretch } : MhLeer());
        var blatt = new Expander { Name = "mh-blatt-auf", Header = "Rechnung und Blatt einstellen", HorizontalAlignment = HorizontalAlignment.Stretch, IsExpanded = _mhBlattOffen.Contains(d.Id), Content = MhProperties(d) };
        blatt.PropertyChanged += (_, e) => { if (e.Property != Expander.IsExpandedProperty) return; if (blatt.IsExpanded) _mhBlattOffen.Add(d.Id); else _mhBlattOffen.Remove(d.Id); };
        rs.Children.Add(blatt);
        ColumnDefinition S(double anteil, double min, double max = double.PositiveInfinity) => new(anteil, GridUnitType.Star) { MinWidth = min, MaxWidth = max };
        ColumnDefinition Luft() => new(Raster.A8, GridUnitType.Pixel);
        var unten = new Grid { ColumnDefinitions = { S(4.2, 190, 320), Luft(), S(10, 240), Luft(), S(5.6, 230, 440) },
            Children = { MhRolle("mh-links", new StackPanel { Children = { MhAlgebra(d, welt, gew), (_mhListeHost = new ContentControl { Content = MhRechnungen(d), HorizontalContentAlignment = HorizontalAlignment.Stretch }) } }), Pos(MhFlaeche(d, welt, gew), 2), Pos(MhRolle("mh-rechts", rs), 4) } };
        Grid.SetRow(unten, 2);
        var flaeche = new Grid { Name = "mh-arbeitsflaeche", RowDefinitions = new RowDefinitions("Auto,8,*"), Children = { MhEingabeBereich(d), unten } }; MeldungBeimAbloesen(MatheKey, flaeche);
        BueroFileDrop(flaeche, MatheKey, BueroExt(MhImportEndungen), "ein Aufgabenblatt (.txt, .md, .csv oder .tex)", (dd, files) => _ = MhImportAsync(dd, files[0]));
        if (fokus is not null) flaeche.AttachedToVisualTree += (_, _) => _ui.Post(() =>
        {
            if (flaeche.GetLogicalDescendants().OfType<Control>().FirstOrDefault(c => c.Name == fokus) is not { } c) return;
            c.Focus(NavigationMethod.Unspecified); if (c is TextBox t) t.CaretIndex = t.Text?.Length ?? 0;
        }, DispatcherPriority.Background);
        return WorkSurface.Mark(flaeche, "Graphrechner mit Algebra-Liste, Zeichenfläche und Rechenweg (wie GeoGebra)");
    }

    Control MhFlaeche(ProgramDocument d, GraphWelt welt, string? gew)
    {
        var pv = new FunctionPlotView
        {
            Name = "mh-flaeche", StartBlick = MhStart(d), Grund = Color.Parse(C("#15171B", "#FFFFFF")), Schrift = Color.Parse(C("#ECEDEF", "#1F2328")), Gedaempft = Color.Parse(C("#A9ADB5", "#57606A")),
        };
        pv.SetzeBlick(MhBlick(d), melden: false); pv.Zeige(MhPlotObjekte(d, welt, ThemeIsLight), gew); pv.Abgelesen = () => { if (_mhPlot == pv) MhStellenZeigen(); };
        pv.Gewaehltes = n => { if (n != MhGewaehlt(d)) MhWaehleObjekt(d, n); };
        pv.BlickGeaendert = b => { MhBlickMerken(d, b); MhStellenZeigen(); };
        pv.Entfernen = n => ProgramRun(MatheKey, () => MhObjektLoeschen(d, n));
        LaufenderSchritt? zug = null; ProgramDocument.Mark? vorZug = null;
        pv.PunktBewegt = (n, x, y, fertig) =>
        {
            if (d.ReadOnly) { MhLive(d); return; }
            if (!double.IsFinite(x) || !double.IsFinite(y) || MhObjekte(d).FirstOrDefault(o => o.Name == n) is not { } alt)
            {
                if (vorZug is { } m) d.Rollback(m); zug = null; vorZug = null; MhLive(d); return; // mit Esc abgebrochen: Stand vor dem Ziehen
            }
            var auf = MhWelt(d)[n].AufKurve; var xt = MhZahltext(x); var def = auf.Length > 0 ? $"({xt}; {auf}({xt}))" : $"({xt}; {MhZahltext(y)})";
            vorZug ??= d.Remember(); zug ??= new LaufenderSchritt(d, $"Punkt {n} verschieben"); if (def != alt.Def) zug.Schreibe(o => MhKnoten(o, n)["def"] = def);
            MhEntwurfSetzen(d, n + ".def", null); if (!fertig) { MhLive(d); return; }
            zug = null; vorZug = null; _mhObj[d.Id] = n; Show(MatheKey);
        };
        var leiste = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(Raster.A8) };
        void K(string name, string text, string tip, Action a)
        {
            var b = new Button { Name = name, Content = text, FontSize = 13, MinWidth = 32, Padding = new Thickness(8, 3), HorizontalContentAlignment = HorizontalAlignment.Center, Background = new SolidColorBrush(pv.Grund, 0.9), BorderBrush = Edge, BorderThickness = new Thickness(1), Foreground = Text };
            ToolTip.SetTip(b, tip); AutomationProperties.SetName(b, tip); b.Click += (_, _) => a(); leiste.Children.Add(b);
        }
        Point Mitte() => new(pv.Bounds.Width / 2, pv.Bounds.Height / 2);
        K("mh-zoom-rein", "+", "Vergrößern (Plus-Taste oder Mausrad)", () => pv.Zoom(1.25, Mitte()));
        K("mh-zoom-raus", "−", "Verkleinern (Minus-Taste oder Mausrad)", () => pv.Zoom(0.8, Mitte()));
        K("mh-zoom-start", "Start", "Zurück zum Anfangsausschnitt (Pos1)", () => pv.SetzeBlick(pv.StartBlick));
        K("mh-zoom-alles", "Alles zeigen", "Ausschnitt an Punkte, Nullstellen und Schnittpunkte anpassen", pv.AllesZeigen);
        _mhPlot = pv;
        return new Border { Name = "mh-flaeche-rahmen", CornerRadius = new CornerRadius(Raster.Ecke), ClipToBounds = true, BorderBrush = Edge, BorderThickness = new Thickness(1), Child = new Panel { Children = { pv, leiste } } };
    }

    /// <summary>Graph und Algebra-Liste auf den Stand des Dokuments bringen, ohne die Seite neu aufzubauen (beim Ziehen, an Reglern und beim Tippen).</summary>
    void MhLive(ProgramDocument d)
    {
        if (_mhPlotDoc != d.Id) return; var welt = MhWelt(d);
        foreach (var (n, t) in _mhTexte) t.Text = MhListe(welt[n].Fehler ?? welt[n].Anzeige);
        _mhPlot?.Zeige(MhPlotObjekte(d, welt, ThemeIsLight), MhGewaehlt(d)); MhStellenZeigen();
    }

    // ---------- Algebra-Liste ----------
    static string MhListe(string s) => s.Length <= 160 ? s : s[..160] + " …"; // in der schmalen Liste reicht der Anfang, alles steht rechts im Feld

    Control MhAlgebra(ProgramDocument d, GraphWelt welt, string? gew)
    {
        var objekte = MhObjektKnoten(d).ToList(); var liste = new StackPanel { Name = "mh-algebra", Spacing = 2, Focusable = true }; AutomationProperties.SetName(liste, "Algebra-Liste");
        void Zeile(JsonObject n)
        {
            var (name, art) = (Js(n["name"]), Js(n["art"])); var w = welt[name]; var an = n["sichtbar"].AsBool(true); var farbe = new SolidColorBrush(MhFarbe(MhFarbNr(n), ThemeIsLight));
            var text = new TextBlock { Text = w.Fehler is null ? MhListe(w.Anzeige) : $"{MhListe(w.Anzeige)}\n{w.Fehler}", Foreground = w.Fehler is null ? Text : MhWarn, FontFamily = Mono, FontSize = 13, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }; _mhTexte[name] = text;
            var zeile = new Button { Name = "mh-obj-" + name, Content = text, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(8, 5), Background = Brushes.Transparent, BorderThickness = new Thickness(1), BorderBrush = Brushes.Transparent };
            AutomationProperties.SetName(zeile, w.Anzeige + (w.Fehler is null ? "" : ". " + w.Fehler)); if (name == gew) QuietGold(zeile);
            zeile.Click += (_, _) => MhWaehleObjekt(d, name == MhGewaehlt(d) ? null : name);
            zeile.ContextMenu = MhObjektMenue(d, name, art);
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("30,*") };
            if (MhZeichenbar(art))
            {
                var punkt = new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(7), BorderThickness = new Thickness(2), BorderBrush = farbe, Background = an ? farbe : Brushes.Transparent };
                var auge = new Button { Name = "mh-auge-" + name, Content = punkt, Width = 28, Height = 28, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, VerticalAlignment = VerticalAlignment.Top };
                var tip = an ? $"{name} ausblenden" : $"{name} einblenden"; ToolTip.SetTip(auge, tip); AutomationProperties.SetName(auge, tip);
                auge.Click += (_, _) => ProgramRun(MatheKey, () => MhObjektAendern(d, name, tip, o => o["sichtbar"] = !an)); g.Children.Add(auge);
            }
            g.Children.Add(Pos(zeile, 1)); var block = new StackPanel { Children = { g } };
            if (art == "regler" && w.Zahl is { } v) block.Children.Add(MhRegler(d, MhObjekt(n), v));
            liste.Children.Add(block);
        }
        // Lange Listen kommen stückweise dazu: so bleibt die Oberfläche auch mit sehr vielen Objekten bedienbar
        const int Erste = 8, Stueck = 4; foreach (var n in objekte.Take(Erste)) Zeile(n); var fertig = Math.Min(Erste, objekte.Count); _mhAlgebraListe = liste;
        void Weiter()
        {
            if (_mhAlgebraListe != liste) return; // Seite inzwischen neu aufgebaut
            var jetzt = MhWelt(d); if (jetzt != welt) { welt = jetzt; var neuer = MhObjektKnoten(d).ToList(); if (neuer.Count == objekte.Count) objekte = neuer; }
            foreach (var n in objekte.Skip(fertig).Take(Stueck)) Zeile(n); fertig = Math.Min(fertig + Stueck, objekte.Count); if (fertig < objekte.Count) _ui.Post(Weiter, DispatcherPriority.Background);
        }
        if (fertig < objekte.Count) _ui.Post(Weiter, DispatcherPriority.Background);
        liste.KeyDown += (_, e) => { if (e.Key == Key.Delete && MhGewaehlt(d) is { } g) { e.Handled = true; ProgramRun(MatheKey, () => MhObjektLoeschen(d, g)); } };
        var neu = new WrapPanel();
        foreach (var (id, label, vorlage) in new[] { ("funktion", "Funktion", "(x) = "), ("punkt", "Punkt", " = (1; 2)"), ("regler", "Regler", " = 1") })
        {
            var b = new Button { Name = "mh-neu-" + id, Content = label, FontSize = 12, Padding = new Thickness(9, 3), Margin = new Thickness(0, 0, 4, 4) };
            ToolTip.SetTip(b, "Schreibt eine Vorlage in die Eingabezeile. Ergänzen und mit Enter übernehmen.");
            b.Click += (_, _) => ProgramRun(MatheKey, () =>
            {
                _mhTyped[d.Id] = GraphWelt.FreierName(id, MhNamen(d)) + vorlage; _mhFokus = "mh-eingabe"; if (d.Text("art", "auto") != "auto") d.Set("art", "auto", "Aufgabenart");
            });
            neu.Children.Add(b);
        }
        var sp = new StackPanel { Spacing = 6, Children = { H("Algebra", 14) } };
        sp.Children.Add(objekte.Count == 0 ? P("Noch nichts gezeichnet. Tippe oben zum Beispiel f(x) = x² − 4 ein und drücke Enter.", Muted, 12) : liste);
        sp.Children.Add(P("Neu anlegen", Muted, 11)); sp.Children.Add(neu);
        return MhBereich(sp, "mh-algebra-karte");
    }

    Control MhRegler(ProgramDocument d, GraphObjekt o, double v)
    {
        var s = new Slider { Name = "mh-regler-" + o.Name, Minimum = Math.Min(o.Min, v), Maximum = Math.Max(o.Max, v), Value = v, SmallChange = o.Schritt, LargeChange = o.Schritt * 10, Margin = new Thickness(38, -6, 8, -4) };
        AutomationProperties.SetName(s, "Schieberegler " + o.Name); s.IsEnabled = !d.ReadOnly; var offen = false; var schritt = new LaufenderSchritt(d, "Regler " + o.Name); var takt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        double Wert() { var k = o.Schritt > 0 ? Math.Round(s.Value / o.Schritt) * o.Schritt : s.Value; return Math.Clamp(Math.Round(k, 9), s.Minimum, s.Maximum); }
        void Fertig()
        {
            takt.Stop(); if (!offen) return; offen = false; schritt.Beende(); if (s.IsKeyboardFocusWithin) _mhFokus = s.Name;
            if (CurrentView == MatheKey && _mhPlotDoc == d.Id) Show(MatheKey); // Wert steht schon im Dokument, hier nur die übrigen Angaben auffrischen
        }
        takt.Tick += (_, _) => Fertig(); // Tastatur: nach einer kurzen Pause gilt der Schritt als fertig
        s.PropertyChanged += (_, e) =>
        {
             if (e.Property != RangeBase.ValueProperty || MhObjekte(d).All(x => x.Name != o.Name)) return;
            var def = MhZahltext(Wert()); if (schritt.Schreibe(x => MhKnoten(x, o.Name)["def"] = def)) { offen = true; MhEntwurfSetzen(d, o.Name + ".def", null); } MhLive(d); takt.Stop(); takt.Start();
        };
        s.AddHandler(PointerReleasedEvent, (_, _) => Fertig(), RoutingStrategies.Bubble, true);
        s.DetachedFromVisualTree += (_, _) => takt.Stop();
        return s;
    }

    ContextMenu MhObjektMenue(ProgramDocument d, string name, string art)
    {
        MenuItem M(string id, string text, Action a) { var m = new MenuItem { Name = $"mh-ctx-{id}-{name}", Header = text }; m.Click += (_, _) => ProgramRun(MatheKey, a); return m; }
        var c = new ContextMenu { Items = { M("bearbeiten", "In die Eingabezeile holen", () => MhHolen(d, name)) } };
        if (art == "funktion") c.Items.Add(M("ableitung", "Ableitung zeichnen", () => MhAbleitungZeichnen(d, name)));
        c.Items.Add(M("entfernen", "Löschen", () => MhObjektLoeschen(d, name)));
        return c;
    }

    // ---------- Angaben zum gewählten Objekt ----------
    Control MhObjektBereich(ProgramDocument d, GraphWelt welt, string name)
    {
        var knoten = MhObjektKnoten(d).First(o => Js(o["name"]) == name); var o = MhObjekt(knoten); var w = welt[name]; var sp = new StackPanel { Name = "mh-objekt", Spacing = Raster.A8 };
        var zu = new Button { Name = "mh-objekt-zu", Content = "Fertig", FontSize = 12, Padding = new Thickness(10, 3), VerticalAlignment = VerticalAlignment.Top }; ToolTip.SetTip(zu, "Auswahl aufheben (Esc auf der Graphfläche)"); zu.Click += (_, _) => MhWaehleObjekt(d, null);
        sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { H((o.Art switch { "funktion" => "Funktion ", "punkt" => "Punkt ", "regler" => "Schieberegler ", "figur" => "Figur ", _ => "Wert " }) + name, 15), Pos(zu, 1) } });
        sp.Children.Add(MhDefFeld(d, o));
        sp.Children.Add(new Lesart("mh-obj-lesart", MatheKey, this, () => MhObjekte(d).FirstOrDefault(x => x.Name == name)?.Def ?? "", d.ReadOnly ? null : s => MhObjektAendern(d, name, "Geändert: " + name, x => x["def"] = s)));
        if (w.Fehler is { } fehler) sp.Children.Add(P(fehler, MhWarn, 12));
        else if (o.Art != "funktion") sp.Children.Add(new TextBlock { Name = "mh-obj-wert", Text = w.Anzeige, Foreground = Text, FontFamily = Mono, FontSize = 13, TextWrapping = TextWrapping.Wrap });
        if (o.Art == "regler") sp.Children.Add(MhReglerBereich(d, o));
        if (MhZeichenbar(o.Art))
        {
            var farben = new WrapPanel { Name = "mh-obj-farben" }; var akt = MhFarbNr(knoten);
            for (var i = 0; i < 6; i++)
            {
                var k = i; var b = new Button { Name = "mh-farbe-" + i, Width = 28, Height = 28, Padding = new Thickness(0), Margin = new Thickness(0, 0, 6, 0), CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(MhFarbe(i, ThemeIsLight)), BorderBrush = i == akt ? Text : Brushes.Transparent, BorderThickness = new Thickness(2) };
                ToolTip.SetTip(b, MhFarbNamen[i]); AutomationProperties.SetName(b, $"Farbe {MhFarbNamen[i]}" + (i == akt ? " (gewählt)" : "")); b.Click += (_, _) => ProgramRun(MatheKey, () => { if (k != akt) MhObjektAendern(d, name, $"Farbe von {name}", x => x["farbe"] = k); }); farben.Children.Add(b);
            }
            sp.Children.Add(farben);
        }
        if (o.Art == "funktion" && w.F is { } f) MhAblesen(sp, name, f);
        var kn = new WrapPanel();
        void B(string id, string text, string tip, Action a) { var b = new Button { Name = id, Content = text, FontSize = 12, Padding = new Thickness(10, 4), Margin = new Thickness(0, 0, 6, 6) }; ToolTip.SetTip(b, tip); b.Click += (_, _) => ProgramRun(MatheKey, a); kn.Children.Add(b); }
        if (o.Art == "funktion" && w.Term is { } term)
        {
            B("mh-obj-ableitung", "Ableitung zeichnen", $"Legt die Ableitung von {name} als neue Funktion an", () => MhAbleitungZeichnen(d, name));
            B("mh-obj-punkt", "Punkt auf der Kurve", "Legt einen Punkt an, der sich entlang der Kurve ziehen lässt", () => MhPunktAufKurve(d, name, w.F!));
            B("mh-obj-weg", "Ableiten mit Rechenweg", "Rechnet die Ableitung Schritt für Schritt aus", () => MhAbleitenMitWeg(d, term));
        }
        B("mh-obj-loeschen", "Löschen", $"{name} entfernen (Entf). Rückgängig holt es zurück.", () => MhObjektLoeschen(d, name)); sp.Children.Add(kn);
        return MhBereich(sp, "mh-objekt-karte");
    }

    Control MhDefFeld(ProgramDocument d, GraphObjekt o)
    {
        var vor = o.Art == "funktion" ? $"{o.Name}(x) = " : $"{o.Name} = "; var feld = o.Name + ".def"; var def = new TextBox { Name = "mh-obj-def", MaxLength = 500, FontFamily = Mono, FontSize = 14 }; AutomationProperties.SetName(def, $"Festlegung von {o.Name}");
        var hinweis = P("", MhWarn, 12); hinweis.Name = "mh-obj-hinweis"; hinweis.IsVisible = false; var schritt = new LaufenderSchritt(d, "Geändert: " + o.Name);
        FeldFuellen(def, MhEntwurf(d, feld) ?? o.Def, d.ReadOnly, () =>
        {
            // Ein leeres Feld ist nur ein Entwurf und damit kein Rückgängig-Schritt. Der Zähler macht einen daraus; die erste gültige Eingabe gehört zum selben Schritt und entfernt ihn wieder
            var alt = MhEntwurf(d, feld); string? neu = null; schritt.Beende(); schritt.Schreibe(x => { var k = MhKnoten(x, o.Name); k["neuGeschrieben"] = (k["neuGeschrieben"] is JsonValue v && v.TryGetValue(out int n) ? n : 0) + 1; });
            BeimZuruecknehmen(d, zurueck => { if (zurueck) neu = MhEntwurf(d, feld); MhEntwurfSetzen(d, feld, zurueck ? alt : neu); });
        });
        GraphObjekt Lies(string t)
        {
            if (t.Length == 0) throw new ArgumentException("Die Festlegung darf nicht leer sein. Zum Entfernen gibt es „Löschen“.");
            var neu = GraphWelt.Eingabe(vor + t, MhNamen(d)) ?? throw new ArgumentException($"„{t}“ passt nicht zu {o.Name}.");
            var da = MhObjekte(d); var jetzt = da.First(x => x.Name == o.Name); if (neu.Art == "regler" && o.Art == "regler") { var z = Calc.Eval(t.Replace('−', '-')); neu = neu with { Min = Math.Min(jetzt.Min, z), Max = Math.Max(jetzt.Max, z), Schritt = jetzt.Schritt }; }
            return new GraphWelt(da.Select(x => x.Name == o.Name ? neu : x))[o.Name].Fehler is { } f ? throw new ArgumentException(f) : neu;
        }
        // Verständliches gilt sofort (Graph folgt beim Tippen); Unfertiges bleibt als Entwurf gespeichert und wird nie verworfen
        void Pruefen()
        {
            if (def.Classes.Contains("gekuerzt")) return; // nur der Anfang steht im Feld
            var t = (def.Text ?? "").Trim(); if (MhObjekte(d).FirstOrDefault(x => x.Name == o.Name) is not { } jetzt) return; string? fehler = null;
            if (t != jetzt.Def)
                try { var neu = Lies(t); schritt.Schreibe(x => { var alt = MhKnoten(x, o.Name); var j = MhObjektJson(neu, MhFarbNr(alt)); j["sichtbar"] = alt["sichtbar"].AsBool(true); var a = (JsonArray)x["objekte"]!; a[a.IndexOf(alt)] = j; }); }
                catch (Exception e) when (e is FormatException or ArgumentException or DivideByZeroException or OverflowException) { fehler = e.Message; }
            MhEntwurfSetzen(d, feld, fehler is null ? null : def.Text ?? ""); hinweis.Text = fehler is null ? "" : $"Noch nicht übernommen: {fehler} Gezeichnet ist {vor}{MhObjekte(d).First(x => x.Name == o.Name).Def}."; hinweis.IsVisible = fehler is not null; MhLive(d);
        }
        if (MhEntwurf(d, feld) is not null) Pruefen();
        FlaechenFeld(def, schritt, Pruefen);
        def.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return; e.Handled = true; if (def.Classes.Contains("gekuerzt")) return; _mhFokus = "mh-obj-def"; var t = (def.Text ?? "").Trim();
            ProgramRun(MatheKey, () => { if (t != MhObjekte(d).First(x => x.Name == o.Name).Def) MhFestlegen(d, [Eingabe(t)], eingabe: false); });
            GraphObjekt Eingabe(string s) { try { return Lies(s); } catch (ArgumentException) when (s.Length > 0 && GraphWelt.Eingabe(vor + s, MhNamen(d)) is { } g && GraphWelt.FehlendeRegler(g, MhObjekte(d)).Count > 0) { MhEntwurfSetzen(d, feld, null); return g; } }
        };
        return new StackPanel { Spacing = 4, Children = { new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { new TextBlock { Text = vor, Foreground = Muted, FontFamily = Mono, FontSize = 14, VerticalAlignment = VerticalAlignment.Center }, Pos(def, 1) } }, hinweis } };
    }

    Control MhReglerBereich(ProgramDocument d, GraphObjekt o)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*,8,*") };
        void Z(int spalte, string id, string feld, double v, string label)
        {
            var ent = o.Name + "." + feld; var t = new TextBox { Name = id, Text = MhEntwurf(d, ent) ?? MhZahltext(v), MaxLength = 30, IsReadOnly = d.ReadOnly }; AutomationProperties.SetName(t, $"{label} von {o.Name}"); var schritt = new LaufenderSchritt(d, $"Regler {o.Name} einstellen");
            double Lies()
            {
                    var neu = (t.Text ?? "").Trim(); if (!GraphWelt.IstZahltext(neu)) throw new ArgumentException($"{label}: Bitte eine Zahl eintragen, z. B. 0,5.");
                    var r = MhObjekte(d).First(x => x.Name == o.Name); var z = Calc.Eval(neu.Replace('−', '-')); double min = feld == "min" ? z : r.Min, max = feld == "max" ? z : r.Max, s = feld == "schritt" ? z : r.Schritt;
                    if (!(max > min)) throw new ArgumentException("„Bis“ muss größer sein als „Von“."); if (!(s > 0) || s > max - min) throw new ArgumentException("Die Schrittweite muss größer als 0 und kleiner als der Bereich sein.");
                    return z;
            }
            FlaechenFeld(t, schritt, () =>
            {
                if (MhObjekte(d).All(x => x.Name != o.Name)) return;
                try { var z = Lies(); if (z != ProgramDocument.ToNumber(MhKnoten(d.Data, o.Name)[feld], double.NaN)) schritt.Schreibe(x => MhKnoten(x, o.Name)[feld] = z); MhEntwurfSetzen(d, ent, null); }
                catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException) { MhEntwurfSetzen(d, ent, t.Text ?? ""); }
            });
            t.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; _mhFokus = id; ProgramRun(MatheKey, () => Lies()); } };
            g.Children.Add(Pos(new StackPanel { Spacing = 2, Children = { P(label, Muted, 11), t } }, spalte));
        }
        Z(0, "mh-regler-von", "min", o.Min, "Von"); Z(2, "mh-regler-bis", "max", o.Max, "Bis"); Z(4, "mh-regler-schritt", "schritt", o.Schritt, "Schritt");
        return g;
    }

    void MhAblesen(StackPanel sp, string name, Func<double, double> f)
    {
        _mhSicht = new TextBlock { Name = "mh-ablesen", Foreground = Text, FontFamily = Mono, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, LineHeight = 20 };
        sp.Children.Add(H("Ablesen im sichtbaren Bereich", 13)); sp.Children.Add(_mhSicht); _ui.Post(MhStellenZeigen, DispatcherPriority.Background);
        var x = new TextBox { Name = "mh-obj-x", PlaceholderText = "x = …", FontFamily = Mono, Width = 90 }; AutomationProperties.SetName(x, $"Stelle x für {name}");
        var fx = new TextBlock { Name = "mh-obj-fx", Foreground = Text, FontFamily = Mono, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        x.TextChanged += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(x.Text)) { fx.Text = ""; return; }
            try
            {
                var a = Calc.Eval(x.Text.Replace('−', '-')); var y = f(a); var offen = _mhPlot?.Stellen.Any(s => s.S.Art is "polstelle" or "luecke" && Math.Abs(s.S.X - a) < 1e-9) ?? false;
                fx.Text = double.IsFinite(y) && !offen ? $"{name}({GraphWelt.Rund(a)}) {GraphWelt.Gleich(y)}" : $"{name} ist dort nicht definiert";
            }
            catch (Exception ex) when (ex is FormatException or DivideByZeroException or OverflowException) { fx.Text = "Bitte eine Zahl"; }
        };
        sp.Children.Add(P("Wert an einer Stelle", Muted, 11)); sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { x, fx } });
    }

    /// <summary>Liste „Ablesen“ mit dem Stand der Graphfläche füllen (nach Zoom, Ziehen und Reglern).</summary>
    void MhStellenZeigen()
    {
        if (_mhSicht is not { } t || _mhPlot is not { } p) return;
        var l = p.Stellen; var mehr = Math.Max(0, l.Count - 24) + p.Weitere; var zeilen = l.Take(24).Select(s => s.S.Art == "schnittpunkt" ? $"Schnitt mit {s.Mit}  {s.S.Text}" : $"{s.S.Name}  {s.S.Text}").ToList();
        if (mehr > 0) zeilen.Add($"und {mehr} weitere – zoome hinein, um sie zu sehen");
        if (zeilen.Count == 0 && p.Hinweis.Length == 0) zeilen.Add("Keine Nullstellen, Extrema oder Polstellen in diesem Ausschnitt."); if (p.Hinweis.Length > 0) zeilen.Add(p.Hinweis);
        t.Text = string.Join("\n", zeilen);
    }

    void MhPunktAufKurve(ProgramDocument d, string name, Func<double, double> f)
    {
        var b = MhBlick(d); var mitte = (b.X0 + b.X1) / 2; // nächste definierte Stelle neben der Mitte
        var x = Enumerable.Range(1, 40).Select(i => Math.Round(mitte + (i % 2 == 0 ? -1 : 1) * ((i + 1) / 2) * (b.X1 - b.X0) / 42, 2)).FirstOrDefault(v => double.IsFinite(f(v)), double.NaN);
        if (double.IsNaN(x)) throw new ArgumentException($"{name} ist im sichtbaren Bereich nirgends definiert.");
        var t = MhZahltext(x); MhFestlegen(d, [new GraphObjekt(GraphWelt.FreierName("punkt", MhNamen(d)), "punkt", $"({t}; {name}({t}))")], eingabe: false);
    }

    void MhAbleitenMitWeg(ProgramDocument d, Term term)
    {
        var t = TermText.Eingabe(term); var e = MhEintrag("ableiten", t); var r = MhPruefen(e); if (r.L is null) throw new ArgumentException(r.Fehler!);
        MhMerken(e.ToJsonString(), r); d.Edit("Rechnen: " + (t.Length > 30 ? t[..30] + "…" : t), x => ((JsonArray)(x["rechnungen"] ??= new JsonArray())).Add(e));
        _mhObj.Remove(d.Id); _mhSel[d.Id] = d.List("rechnungen").Count - 1;
    }

    /// <summary>Funktionen einer Rechnung (Gleichung: beide Seiten, Ableiten: f und f') auf die große Graphfläche übernehmen.</summary>
    void MhRechnungZeichnen(ProgramDocument d, string graph)
    {
        var namen = MhNamen(d); var neu = new List<GraphObjekt>();
        foreach (var t in graph.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(2))
        {
            var o = new GraphObjekt(GraphWelt.FreierName("funktion", namen), "funktion", t); namen.Add(o.Name); neu.Add(o);
        }
        if (neu.Count == 0) throw new ArgumentException("Zu dieser Rechnung gibt es keinen Graphen."); MhFestlegen(d, neu, eingabe: false);
    }

    /// <summary>Objekte der Graphfläche als Eintrag für PDF, LaTeX und Markdown: Festlegung und abgelesene Stellen im gespeicherten Ausschnitt.</summary>
    BlattEintrag? MhGraphEintrag(ProgramDocument d)
    {
        var l = MhObjekte(d); if (l.Count == 0) return null; var welt = MhWelt(d); var b = MhBlick(d); var (von, bis) = PlotRechner.Bereich(b); var uhr = System.Diagnostics.Stopwatch.StartNew();
        string Ablesen(Term t)
        {
            if (PlotRechner.Vorhanden(t, b) is not { } u) // sichtbare Funktionen sind schon untersucht; für den Rest bleibt zusammen eine Zehntelsekunde, damit nichts stillsteht
                try { using var zeit = Rechenzeit.Grenze(TimeSpan.FromMilliseconds(Math.Max(0, 100 - uhr.ElapsedMilliseconds))); u = PlotRechner.Untersuche(t, von, bis); }
                catch (OperationCanceledException) { return "Funktion (Stellen nicht untersucht: blende sie auf der Graphfläche ein, warte kurz und exportiere noch einmal)"; }
            var alle = u.Stellen.Where(p => p.X >= b.X0 - 1e-9 && p.X <= b.X1 + 1e-9).ToList(); var mehr = Math.Max(0, alle.Count - 12) + u.Weitere;
            return string.Join("; ", alle.Take(12).Select(p => p.Name + " " + p.Text)) + (mehr > 0 ? $"; und {mehr} weitere" : "") + (u.Hinweis.Length > 0 ? (alle.Count > 0 ? "; " : "") + u.Hinweis : "");
        }
        var s = l.Select(o => (o, W: welt[o.Name])).Select(x =>
        {
            var st = x.W.Term is { } t && x.W.Fehler is null ? Ablesen(t) : "";
            return new Schritt(x.W.Fehler ?? (st.Length > 0 ? st : x.o.Art switch { "punkt" => "Punkt", "regler" => "Schieberegler", "figur" => "Figur", "wert" => "Wert", _ => "Funktion" }), x.W.Anzeige);
        }).ToList();
        return new BlattEintrag("Graphfläche", "Funktionen und Punkte", s, $"x von {GraphWelt.Rund(b.X0)} bis {GraphWelt.Rund(b.X1)}", "", []);
    }

    // ---------- Graph als Bild ----------
    /// <summary>Graphfläche als PNG in den Ordner „Mathe“ – heller Grund, damit das Bild auch gedruckt lesbar ist. Vorhandene Dateien bleiben.</summary>
    public void MhBildSpeichern(ProgramDocument d)
    {
        var obj = MhPlotObjekte(d, MhWelt(d), hell: true); if (obj.Count == 0) throw new ArgumentException("Auf der Graphfläche ist noch nichts zu sehen. Zeichne zuerst eine Funktion, z. B. f(x) = x² − 4.");
        var v = new FunctionPlotView { Grund = Colors.White, Schrift = Color.Parse("#1F2328"), Gedaempft = Color.Parse("#57606A"), Width = 1200, Height = 800 };
        v.Measure(new Size(1200, 800)); v.Arrange(new Rect(0, 0, 1200, 800)); v.SetzeBlick(_mhPlotDoc == d.Id && _mhPlot is { } p ? p.Blick : MhBlick(d), melden: false); v.Zeige(obj, MhGewaehlt(d));
        if (v.Rechnet) _ = MhBildSpaeter(d, v); else MhBildSchreiben(d, v);
    }

    void MhBildSchreiben(ProgramDocument d, FunctionPlotView v)
    {
        var ordner = WorkFolder("Mathe"); var stamm = DevStudio.SafeName(MhTitel(d)) + " Graph"; var ziel = Path.Combine(ordner, stamm + ".png"); for (var n = 2; File.Exists(ziel); n++) ziel = Path.Combine(ordner, $"{stamm} ({n}).png");
        using var bild = new RenderTargetBitmap(new PixelSize(2400, 1600), new Vector(192, 192)); bild.Render(v); bild.Save(ziel);
        Melde(MatheKey, d, "Exportiert: " + ziel + (v.Hinweis.StartsWith("Nicht alles", StringComparison.Ordinal) ? " – " + v.Hinweis : ""));
    }

    /// <summary>Braucht die Untersuchung der Kurven noch Zeit, wartet das Speichern im Hintergrund darauf. Wird das Dokument vorher geschlossen, entsteht kein Bild.</summary>
    async Task MhBildSpaeter(ProgramDocument d, FunctionPlotView v)
    {
        Melde(MatheKey, d, "Untersucht die Kurven und speichert dann das Bild …"); _mhSpaet++;
        try { await v.FertigAsync(); if (ProgramDocs(MatheKey).Contains(d)) MhBildSchreiben(d, v); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) { Melde(MatheKey, d, "Das Bild ließ sich nicht speichern: " + FriendlyError.Say(ex)); }
        finally { v.Anhalten(); _mhSpaet--; if (CurrentView == MatheKey) Show(MatheKey); }
    }

    // ---------- Aufgabe aus einem Foto ----------
    /// <summary>Nur für Tests: ersetzt die Texterkennung.</summary>
    internal static Func<string, Task<(bool Ok, string Text, string Meldung)>>? MhOcrFuerTests;
    const string MhOhneOcr = "Für Fotos fehlt die Texterkennung (Tesseract). Einrichten: „Programme“ → „Tesseract OCR“ (kostenlos, läuft ohne Internet).";

    async Task MhFotoPick(ProgramDocument d)
    {
        if (MhOcrFuerTests is null && ScanTesseract() is null) { Melde(MatheKey, d, MhOhneOcr); Show(MatheKey); return; }
        if (await PickMediaFile("mh-foto", "Foto oder Scan der Aufgabe", ["*.png", "*.jpg", "*.jpeg", "*.tif", "*.tiff", "*.bmp"]) is { } f) await MhFotoAsync(d, f);
    }

    async Task<(bool Ok, string Text, string Meldung)> MhFotoLesen(string bild)
    {
        if (!File.Exists(bild)) return (false, "", "Das Foto gibt es nicht mehr."); if (new FileInfo(bild).Length > 60_000_000) return (false, "", "Das Foto ist zu groß (höchstens 60 MB).");
        if (MhOcrFuerTests is { } ersatz) return await ersatz(bild);
        if (ScanTesseract() is not { } tess) return (false, "", MhOhneOcr);
        var run = new RealProcessRunner(); string? data = null; var lang = "eng";
        if (Ocr.HasUserGerman(_core.DataRoot)) { data = Ocr.UserTessdata(_core.DataRoot); lang = "deu"; } else if ((await Ocr.LanguagesAsync(run, tess)).Contains("deu")) lang = "deu";
        var o = await Ocr.RunAsync(run, tess, bild, default, data, lang); return (o.Ok, o.Text, o.Message);
    }

    /// <summary>Gedruckte Aufgabe aus einem Foto lesen. Das Erkannte wird nur angeboten – gerechnet wird erst, wenn die Person es geprüft und bestätigt hat.</summary>
    public async Task MhFotoAsync(ProgramDocument d, string bild)
    {
        if (!ProgramDocs(MatheKey).Contains(d)) return; // während der Dateiauswahl geschlossen
        Melde(MatheKey, d, "Liest das Foto …"); if (CurrentView == MatheKey) Show(MatheKey);
        try
        {
            var r = await MhFotoLesen(bild); if (!ProgramDocs(MatheKey).Contains(d)) return; // inzwischen geschlossen
            if (!r.Ok) { Melde(MatheKey, d, r.Meldung); return; }
            var zeilen = FotoAufgaben.Zeilen(r.Text);
            if (zeilen.Count == 0) { Melde(MatheKey, d, "Auf dem Foto ist keine Rechnung zu erkennen. Am besten klappt es mit gedruckten Aufgaben, gerade und scharf fotografiert."); return; }
            _mhFoto[d.Id] = [.. zeilen]; Melde(MatheKey, d, $"{zeilen.Count} Zeile(n) erkannt. Wähle rechts eine aus und prüfe sie vor dem Rechnen.");
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { Melde(MatheKey, d, "Das Foto ließ sich nicht lesen: " + FriendlyError.Say(ex)); }
        finally { if (CurrentView == MatheKey) Show(MatheKey); }
    }

    Control MhFotoKarte(ProgramDocument d, List<string> zeilen)
    {
        var sp = new StackPanel { Name = "mh-foto-karte", Spacing = 6, Children = { H("Aus dem Foto gelesen", 14), P("Texterkennung verwechselt leicht Hochzahlen, Brüche und Vorzeichen. Vergleiche die Zeile mit dem Foto, bevor du rechnest.", MhWarn, 12) } };
        for (var i = 0; i < zeilen.Count; i++)
        {
            var z = zeilen[i]; var b = new Button { Name = "mh-foto-" + i, Content = new TextBlock { Text = z, FontFamily = Mono, FontSize = 13, TextWrapping = TextWrapping.Wrap }, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(8, 5) };
            ToolTip.SetTip(b, "In die Eingabezeile übernehmen"); AutomationProperties.SetName(b, "In die Eingabezeile übernehmen: " + z); b.Click += (_, _) => ProgramRun(MatheKey, () => { _mhTyped[d.Id] = z; _mhFokus = "mh-eingabe"; }); sp.Children.Add(b);
        }
        var zu = new Button { Name = "mh-foto-zu", Content = "Schließen", FontSize = 12, Padding = new Thickness(10, 4) }; zu.Click += (_, _) => { _mhFoto.Remove(d.Id); Show(MatheKey); }; sp.Children.Add(zu);
        return MhBereich(sp, "mh-foto-rahmen");
    }
}
