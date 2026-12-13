using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;

namespace Trendo.App;

/// <summary>T-0829c Naturwissenschaft, Arbeitsfläche: das Periodensystem als Hauptfläche (färben, suchen, Temperatur), rechts Steckbrief und Laborheft.
/// Die Rechner (Molmasse, Reaktionen, Stoffmengen, Physik, Einheiten) sind eigene Bereiche; jede Eingabe steht sofort im Dokument.</summary>
public partial class MainWindow
{
    /// <summary>Wonach das Periodensystem gefärbt werden kann. <c>Wert</c> ist null bei Einteilungen (Art, Gruppe, Block, Zustand).</summary>
    sealed record NwFaerbung(string Id, string Label, string Einheit, Func<Element, double?>? Wert = null, string Format = "0.##", Func<Element, bool>? Vorhergesagt = null);

    static readonly NwFaerbung[] NwFaerbungen =
    [
        new("kategorie", "Art", ""), new("gruppe", "Gruppe", ""), new("block", "Block (s, p, d, f)", ""), new("zustand", "Aggregatzustand", ""),
        new("en", "Elektronegativität", "", e => e.En, "0.00", e => e.EnVorhergesagt), new("masse", "Atommasse", "g/mol", e => e.Masse, "0.#", e => e.MasseGeschaetzt),
        new("radius", "Atomradius (kovalent)", "pm", e => ElementDaten.Werte(e.Z).Radius, "0"), new("ionisierung", "Ionisierungsenergie (erste)", "eV", e => ElementDaten.Werte(e.Z).Ionisierung, "0.00", e => ElementDaten.IonisierungVorhergesagt(e.Z)),
        new("schmelz", "Schmelzpunkt", "°C", e => ElementDaten.Werte(e.Z).Schmelz - 273.15, "0"), new("siede", "Siedepunkt", "°C", e => ElementDaten.Werte(e.Z).Siede - 273.15, "0"),
        new("dichte", "Dichte", "g/cm³", e => ElementDaten.Werte(e.Z).Dichte, "0.##"),
    ];
    static NwFaerbung NwFaerbungVon(ProgramDocument d) => NwFaerbungen.FirstOrDefault(f => f.Id == d.Text("faerben")) ?? NwFaerbungen[0];

    readonly Dictionary<int, ElementZelle> _nwZellen = [];
    readonly Dictionary<string, string> _nwSuche = [], _nwVerbindungMit = [], _nwFormelSuche = [];
    /// <summary>Dokument, zu dem Tabelle und Steckbrief auf dem Bildschirm gehören; Feld, das nach dem Neuzeichnen den Fokus bekommt.</summary>
    string? _nwDoc, _nwFokus;
    ContentControl? _nwSteckHost, _nwLegende;
    readonly HashSet<string> _nwAuf = [];

    static Color NwMix(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0, 1); byte L(byte x, byte y) => (byte)Math.Round(x + (y - x) * t);
        return Color.FromRgb(L(a.R, b.R), L(a.G, b.G), L(a.B, b.B));
    }
    /// <summary>Dunkle Grundfarbe; im hellen Aussehen als Pastellton.</summary>
    static Color NwTon(string dunkel) => ThemeIsLight ? NwMix(Color.Parse(dunkel), Colors.White, 0.58) : Color.Parse(dunkel);
    static Color NwUnbekannt => Color.Parse(C("#33353A", "#E4E6EA"));
    static Color NwSkala(double t) => NwMix(Color.Parse(C("#25303F", "#E8EEF6")), Color.Parse(C("#E0A93A", "#B07A00")), t);
    static Color NwKlasse(string id, string klasse) => id switch
    {
        "gruppe" => int.TryParse(klasse, out var g) ? new HsvColor(1, g * 20 % 360, ThemeIsLight ? 0.24 : 0.5, ThemeIsLight ? 0.96 : g % 2 == 0 ? 0.5 : 0.38).ToRgb() : NwUnbekannt,
        "block" => NwTon(klasse switch { "s" => "#7A2E2E", "p" => "#2E5038", "d" => "#4A4624", _ => "#4A3360" }),
        "zustand" => klasse switch { "fest" => NwTon("#4B5563"), "flüssig" => NwTon("#1B5E9B"), "gasförmig" => NwTon("#8A4B12"), _ => NwUnbekannt },
        _ => NwTon(NwFarbe.GetValueOrDefault(klasse, "#333333")),
    };
    static double NwKelvin(ProgramDocument d) => Math.Clamp(ProgramDocument.ToNumber(d.Meta["temperatur"], 298.15), 0, 6000);
    static string NwKlasseVon(string id, Element e, double kelvin) => id switch { "gruppe" => e.Gruppe?.ToString(CultureInfo.InvariantCulture) ?? "", "block" => e.Block.ToString(), "zustand" => ElementDaten.Zustand(e.Z, kelvin), _ => e.Kategorie };

    /// <summary>Tabelle nach der gewählten Eigenschaft färben – ohne die Seite neu aufzubauen.</summary>
    void NwFaerben(ProgramDocument d)
    {
        var f = NwFaerbungVon(d); var kelvin = NwKelvin(d); var werte = f.Wert is { } w ? Elemente.Alle.Select(w).OfType<double>().ToList() : []; double min = werte.DefaultIfEmpty(0).Min(), max = werte.DefaultIfEmpty(1).Max();
        foreach (var z in _nwZellen.Values)
            if (f.Wert is { } wert) { if (wert(z.Element) is { } v) z.Setze(NwSkala((v - min) / (max - min)), v.ToString(f.Format, NwDe) + (f.Vorhergesagt?.Invoke(z.Element) == true ? "*" : "")); else z.Setze(NwUnbekannt, "unbekannt"); }
            else { var k = NwKlasseVon(f.Id, z.Element, kelvin); z.Setze(NwKlasse(f.Id, k), z.Element.Name); }
        if (_nwLegende is { } l) l.Content = NwLegende(f, min, max);
    }

    static Control NwLegende(NwFaerbung f, double min, double max)
    {
        var wrap = new WrapPanel { Name = "nw-legende" };
        void Chip(string text, Color farbe) => wrap.Children.Add(new Border { Background = new SolidColorBrush(farbe), CornerRadius = new CornerRadius(3), Padding = new Thickness(6, 1), Margin = new Thickness(0, 0, 5, 4), Child = new TextBlock { Text = text, FontSize = 11, Foreground = new SolidColorBrush(ElementZelle.Schrift(farbe)) } });
        if (f.Wert is null)
        {
            foreach (var k in f.Id switch { "gruppe" => Enumerable.Range(1, 18).Select(i => i.ToString(CultureInfo.InvariantCulture)), "block" => ["s", "p", "d", "f"], "zustand" => ["fest", "flüssig", "gasförmig", "unbekannt"], _ => NwFarbe.Keys.AsEnumerable() }) Chip(f.Id == "block" ? k + "-Block" : k, NwKlasse(f.Id, k));
            if (f.Id == "gruppe") Chip("ohne Gruppe", NwUnbekannt);
            return wrap;
        }
        var stufen = new StackPanel { Name = "nw-skala", Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 4) }; // feste Stufen: Verläufe glättet CalmLook zu einer Farbe
        for (var i = 0; i < 10; i++) stufen.Children.Add(new Border { Width = 16, Height = 12, Background = new SolidColorBrush(NwSkala(i / 9.0)) });
        TextBlock Z(double v) => new() { Text = v.ToString(f.Format, NwDe) + (f.Einheit.Length > 0 ? " " + f.Einheit : ""), FontSize = 11.5, Foreground = Text, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 4) };
        wrap.Children.Add(Z(min));
        wrap.Children.Add(stufen);
        wrap.Children.Add(Z(max)); Chip("unbekannt", NwUnbekannt);
        if (f.Vorhergesagt is not null) wrap.Children.Add(new TextBlock { Name = "nw-legende-stern", Text = f.Id == "masse" ? "* Massenzahl des langlebigsten bekannten Isotops" : "* vorhergesagt oder geschätzt", FontSize = 11.5, Foreground = Text, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 4) });
        return wrap;
    }

    // ---------- Seite ----------

    Control NwWorkspace(ProgramDocument d)
    {
        MeldungPruefen(NaturKey, d); _nwDoc = d.Id; _nwZellen.Clear(); _nwSteckHost = null; _nwLegende = null; var fokus = _nwFokus; _nwFokus = null; var modus = d.Text("modus", "pse"); var pse = modus == "pse" || NwModi.All(m => m.Id != modus);
        var tabs = new WrapPanel { Name = "nw-modi", LineSpacing = 4 };
        foreach (var (id, label) in NwModi)
        {
            var b = new Button { Name = "nw-tab-" + id, Content = label, Padding = new Thickness(12, 5), Margin = new Thickness(0, 0, 6, 0), CornerRadius = new CornerRadius(13) };
            if (id == modus) QuietGold(b);
            var m = id; b.Click += (_, _) => ProgramRun(NaturKey, () => NwModus(d, m));
            tabs.Children.Add(b);
        }
        Control haupt = modus switch { "molmasse" => NwMolmasse(d), "reaktion" => NwReaktion(d), "stoffmengen" => NwStoffmengen(d), "physik" => NwPhysik(d), "einheiten" => NwEinheiten(d), _ => NwPse(d) };
        Control rechts = MhRolle("nw-rechts", new StackPanel { Children = { NwLaborheft(d) } });
        if (pse)
        {
            _nwSteckHost = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, Content = NwSteckbrief(NwElement(d), d) }; Grid.SetRow(rechts, 2); rechts.MaxHeight = 320;
            rechts = new Grid { RowDefinitions = new RowDefinitions("*,8,Auto"), Children = { MhRolle("nw-rechts-oben", new StackPanel { Children = { _nwSteckHost } }), rechts } }; // beides immer zu sehen, jedes rollt für sich
        }
        var unten = new Grid { ColumnDefinitions = { new(10, GridUnitType.Star) { MinWidth = 380 }, new(Raster.A8, GridUnitType.Pixel), new(4, GridUnitType.Star) { MinWidth = 250, MaxWidth = 380 } },
            Children = { pse || modus == "physik" ? haupt : MhRolle("nw-mitte", new StackPanel { Children = { haupt } }), Pos(rechts, 2) } };
        Grid.SetRow(unten, 2); var kopf = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { tabs } }; if (pse) kopf.Children.Add(Pos(NwSuchfeld(d), 1));
        var flaeche = new Grid { Name = "nw-workspace", RowDefinitions = new RowDefinitions("Auto,8,*"), Children = { kopf, unten } }; MeldungBeimAbloesen(NaturKey, flaeche);
        if (fokus is not null) flaeche.AttachedToVisualTree += (_, _) => _ui.Post(() =>
        {
            if (flaeche.GetLogicalDescendants().OfType<Control>().FirstOrDefault(c => c.Name == fokus) is not { } c) return;
            c.Focus(NavigationMethod.Unspecified); if (c is TextBox t) t.CaretIndex = t.Text?.Length ?? 0;
        }, DispatcherPriority.Background);
        return pse ? WorkSurface.Mark(flaeche, "Interaktives Periodensystem mit Steckbrief und Laborheft (wie Ptable)") : flaeche; // die Rechner sind Eingabemasken und melden sich nicht als Arbeitsfläche
    }

    // ---------- Periodensystem ----------

    static bool NwPasst(Element e, string s) => s.Length == 0 || e.Z.ToString(CultureInfo.InvariantCulture) == s || e.Symbol.StartsWith(s, StringComparison.OrdinalIgnoreCase) || e.Name.Contains(s, StringComparison.OrdinalIgnoreCase);

    Control NwSuchfeld(ProgramDocument d)
    {
        var suche = new TextBox { Name = "nw-suche", Text = _nwSuche.GetValueOrDefault(d.Id) ?? "", PlaceholderText = "Element suchen: Name, Symbol, Nummer", Width = 290, MaxLength = 40 };
        AutomationProperties.SetName(suche, "Element suchen"); ToolTip.SetTip(suche, "Passende Elemente bleiben hervorgehoben; Enter wählt das erste");
        suche.TextChanged += (_, _) => { _nwSuche[d.Id] = suche.Text ?? ""; NwHervorheben(d); };
        suche.KeyDown += (_, e) =>
        {
            var s = (suche.Text ?? "").Trim();
            if (e.Key == Key.Escape && s.Length > 0) { e.Handled = true; suche.Text = ""; }
            if (e.Key != Key.Enter || s.Length == 0) return; e.Handled = true;
            if ((Elemente.Finde(s) ?? Elemente.Alle.FirstOrDefault(x => NwPasst(x, s))) is { } el) NwWaehleElement(d, el.Z);
            else ProgramRun(NaturKey, () => { _nwFokus = "nw-suche"; throw new ArgumentException($"„{s}“ ist kein Element. Suche nach Name, Symbol oder Ordnungszahl (1 bis 118)."); });
        };
        return suche;
    }
    void NwHervorheben(ProgramDocument d) { var s = (_nwSuche.GetValueOrDefault(d.Id) ?? "").Trim(); foreach (var z in _nwZellen.Values) z.Blende(!NwPasst(z.Element, s)); }

    public Element NwElement(ProgramDocument d) => Elemente.Nummer(Math.Clamp(_nwElement.GetValueOrDefault(d.Id, 26), 1, 118));

    /// <summary>Element wählen: steht die Tabelle schon da, ändern sich nur Markierung, Steckbrief und Statuszeile (Fokus bleibt im Feld).</summary>
    public void NwWaehleElement(ProgramDocument d, int z)
    {
        _nwElement[d.Id] = z;
        if (CurrentView != NaturKey || _nwDoc != d.Id || _nwZellen.Count == 0 || _nwSteckHost is not { } host || TopLevel.GetTopLevel(host) is null) { Show(NaturKey); return; }
        foreach (var c in _nwZellen.Values) c.Markiere(c.Element.Z == z);
        host.Content = NwSteckbrief(NwElement(d), d); NwTabStopp(z);
        if (host.GetLogicalAncestors().LastOrDefault() is { } wurzel)
            foreach (var st in wurzel.GetLogicalDescendants().OfType<TextBlock>().Where(t => t.Name == "prog-status-text" && t.IsEffectivelyVisible)) st.Text = NwStatus(d);
    }
    string NwStatus(ProgramDocument d) { var n = d.List("eintraege").Count; var e = NwElement(d); return $"{e.Name} ({e.Symbol}), {e.MasseText} g/mol · Laborheft: {n} {(n == 1 ? "Eintrag" : "Einträge")}"; }

    /// <summary>Nur das gewählte Feld ist ein Tabulator-Halt; weiter geht es mit den Pfeiltasten.</summary>
    void NwTabStopp(int z) { foreach (var c in _nwZellen.Values) NwFeldVon(c).IsTabStop = c.Element.Z == z; }
    static InputElement NwFeldVon(ElementZelle c) => c.Parent as Button ?? (InputElement)c;

    Control NwPse(ProgramDocument d)
    {
        var sel = NwElement(d);
        var grid = new Grid { Name = "nw-pse", ClipToBounds = true, ColumnDefinitions = new ColumnDefinitions(string.Join(",", Enumerable.Repeat("*", 18))) };
        for (var i = 0; i < 10; i++) grid.RowDefinitions.Add(i == 7 ? new RowDefinition(8, GridUnitType.Pixel) : new RowDefinition(1, GridUnitType.Star) { MinHeight = 30, MaxHeight = 92 });
        AutomationProperties.SetName(grid, "Periodensystem der Elemente"); var einfach = IsSimple;
        foreach (var e in Elemente.Alle)
        {
            var (r, c) = Elemente.Raster(e); var z = e.Z; var zelle = new ElementZelle(e) { Rand = PickedRim() }; zelle.Markiere(z == sel.Z); _nwZellen[z] = zelle; Control feld = zelle;
            if (einfach) { zelle.Name = "nw-zelle-" + e.Symbol; zelle.Focusable = true; zelle.Geklickt = () => NwWaehleElement(d, z); } // T-0784 (V10 „Einfach“): keine 118 Knöpfe; T-0829c: die Tabelle ist trotzdem da
            else
            {
                var b = new Button { Name = "nw-el-" + e.Symbol, Padding = default, BorderThickness = default, Background = Brushes.Transparent, MinHeight = 0, MinWidth = 0, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch, Content = zelle };
                AutomationProperties.SetName(b, $"{e.Name}, Ordnungszahl {z}"); b.Click += (_, _) => NwWaehleElement(d, z);
                b.ContextMenu = new ContextMenu { Items = { NwMenu($"nw-ctx-mol-{e.Symbol}", "Molmasse rechnen", () => NwAlsMolmasse(d, e.Symbol)),
                                                            NwMenu($"nw-ctx-heft-{e.Symbol}", "Steckbrief ins Laborheft", () => NwElementInsHeft(d, e)) } };
                feld = b;
            }
            ToolTip.SetTip(feld, $"{e.Name} – {e.MasseText} g/mol"); Grid.SetRow(feld, r); Grid.SetColumn(feld, c); grid.Children.Add(feld);
        }
        // Bedienung in der freien Fläche über den Nebengruppen, wie auf Wandtafeln üblich
        var f = NwFaerbungVon(d); var wahl = new ComboBox { Name = "nw-faerben", MinWidth = 220, ItemsSource = NwFaerbungen.Select(x => x.Label).ToList(), SelectedIndex = Array.IndexOf(NwFaerbungen, f) }; AutomationProperties.SetName(wahl, "Periodensystem färben nach");
        var temp = new Slider { Name = "nw-temperatur", Minimum = 0, Maximum = 6000, Value = NwKelvin(d), SmallChange = 10, LargeChange = 100, Width = 190, VerticalAlignment = VerticalAlignment.Center, IsEnabled = !d.ReadOnly }; AutomationProperties.SetName(temp, "Temperatur in Kelvin");
        var tempText = new TextBlock { Name = "nw-temperatur-text", Foreground = Text, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        void TempText() => tempText.Text = $"{(NwKelvin(d) - 273.15).ToString("0", NwDe)} °C ({NwKelvin(d).ToString("0", NwDe)} K)"; TempText();
        var tempZeile = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Height = 32, IsVisible = f.Id == "zustand", Children = { new TextBlock { Text = "bei", Foreground = Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center }, temp, tempText } };
        temp.ValueChanged += (_, e) => { if (Math.Abs(e.NewValue - NwKelvin(d)) < 1e-9) return; d.EditMeta(m => m["temperatur"] = Math.Round(e.NewValue, 2)); TempText(); NwFaerben(d); };
        wahl.SelectionChanged += (_, _) =>
        {
            if (wahl.SelectedIndex < 0 || NwFaerbungen[wahl.SelectedIndex].Id == NwFaerbungVon(d).Id) return;
            ProgramRun(NaturKey, () => { _nwFokus = "nw-faerben"; d.Set("faerben", NwFaerbungen[wahl.SelectedIndex].Id, "Färbung"); });
        };
        _nwLegende = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var bedienung = new StackPanel { Name = "nw-bedienung", Spacing = 5, Margin = new Thickness(10, 2, 10, 4), VerticalAlignment = VerticalAlignment.Center, Children = {
            new WrapPanel { ItemSpacing = 12, LineSpacing = 4, Children = { new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { new TextBlock { Text = "Färben nach", Foreground = Text, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center }, wahl } }, tempZeile } }, _nwLegende } };
        Grid.SetColumn(bedienung, 2); Grid.SetColumnSpan(bedienung, 10); Grid.SetRow(bedienung, 0); Grid.SetRowSpan(bedienung, 3); grid.Children.Add(bedienung);
        grid.KeyDown += (_, e) =>
        {
            if (e.Source is not Control v || (v as ElementZelle ?? (v as Button)?.Content as ElementZelle) is not { } jetzt || e.KeyModifiers != KeyModifiers.None || NwNachbar(jetzt.Element, e.Key) is not { } n) return;
            e.Handled = true; NwWaehleElement(d, n.Z); NwFeldVon(_nwZellen[n.Z]).Focus(NavigationMethod.Directional);
        };
        NwFaerben(d); NwHervorheben(d); NwTabStopp(sel.Z);
        return MhBereich(grid, "nw-pse-karte");
    }

    /// <summary>Nächstes Element in Pfeilrichtung (Lücken werden übersprungen); Pos1 und Ende: erstes und letztes Element.</summary>
    internal static Element? NwNachbar(Element e, Key taste)
    {
        if (taste is Key.Home or Key.End) return Elemente.Nummer(taste == Key.Home ? 1 : 118);
        var (r, c) = Elemente.Raster(e); var (dr, dc) = taste switch { Key.Left => (0, -1), Key.Right => (0, 1), Key.Up => (-1, 0), Key.Down => (1, 0), _ => (0, 0) }; if (dr == 0 && dc == 0) return null;
        for (var i = 1; i < 18; i++) if (Elemente.Alle.FirstOrDefault(x => Elemente.Raster(x) == (r + dr * i, c + dc * i)) is { } n) return n;
        return null;
    }

    void NwAlsMolmasse(ProgramDocument d, string formel) => ProgramRun(NaturKey, () => d.Edit("Molmasse", x => { x["modus"] = "molmasse"; x["molEingabe"] = formel; }));
    void NwElementInsHeft(ProgramDocument d, Element e) => ProgramRun(NaturKey, () => { _nwElement[d.Id] = e.Z; NwInsHeft(d, NwEintrag("element", e.Symbol)); });

    static MenuItem NwMenu(string name, string text, Action a) { var m = new MenuItem { Name = name, Header = text }; m.Click += (_, _) => a(); return m; }

    Expander NwKlappe(string name, string titel, Control inhalt)
    {
        var x = new Expander { Name = name, Header = titel, HorizontalAlignment = HorizontalAlignment.Stretch, IsExpanded = _nwAuf.Contains(name), Content = inhalt };
        x.PropertyChanged += (_, e) => { if (e.Property != Expander.IsExpandedProperty) return; if (x.IsExpanded) _nwAuf.Add(name); else _nwAuf.Remove(name); }; return x;
    }

    Control NwSteckbrief(Element e, ProgramDocument d)
    {
        var sp = new StackPanel { Name = "nw-steckbrief", Spacing = 5 }; var ton = NwTon(NwFarbe.GetValueOrDefault(e.Kategorie, "#333333")); var w = ElementDaten.Werte(e.Z);
        var wahl = new ComboBox { Name = "nw-el-wahl", HorizontalAlignment = HorizontalAlignment.Stretch, ItemsSource = Elemente.Alle.Select(x => $"{x.Z} {x.Symbol} – {x.Name}").ToList(), SelectedIndex = e.Z - 1 };
        AutomationProperties.SetName(wahl, "Element wählen"); wahl.SelectionChanged += (_, _) => { if (wahl.SelectedIndex >= 0 && wahl.SelectedIndex + 1 != NwElement(d).Z) NwWaehleElement(d, wahl.SelectedIndex + 1); };
        sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = {
            new Border { Width = 60, Height = 60, CornerRadius = new CornerRadius(8), Background = new SolidColorBrush(ton), BorderBrush = Accent, BorderThickness = new Thickness(1),
                Child = new TextBlock { Text = e.Symbol, FontSize = 26, FontWeight = FontWeight.Bold, Foreground = new SolidColorBrush(ElementZelle.Schrift(ton)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } },
            new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Name = "nw-el-name", Text = e.Name, FontSize = 18, FontWeight = FontWeight.SemiBold, Foreground = Text }, new TextBlock { Name = "nw-el-kategorie", Text = e.KategorieText, Foreground = Muted, FontSize = 12 } } } } });
        sp.Children.Add(wahl);
        void Zeile(string k, string v) => sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("128,*"), Children = { new TextBlock { Text = k, Foreground = Muted, FontSize = 12 }, Pos(new TextBlock { Text = v, Foreground = v == "unbekannt" ? Muted : Text, FontSize = 12.5, TextWrapping = TextWrapping.Wrap }, 1) } });
        static string Grad(double? k) => k is { } v ? $"{(v - 273.15).ToString("#,##0.#", NwDe)} °C ({v.ToString("#,##0.##", NwDe)} K)" : "unbekannt";
        Zeile("Ordnungszahl", e.Z.ToString(CultureInfo.InvariantCulture));
        Zeile("Atommasse", e.MasseText + " g/mol" + (e.MasseGeschaetzt ? " (Massenzahl des langlebigsten bekannten Isotops)" : ""));
        Zeile("Periode / Gruppe", $"{e.Periode} / {(e.Gruppe is { } g ? g.ToString(CultureInfo.InvariantCulture) : "ohne")} ({e.Block}-Block)");
        Zeile("Zustand (25 °C)", e.Zustand);
        Zeile("Schmelzpunkt", Grad(w.Schmelz)); Zeile(e.Z is 6 or 33 ? "Sublimation" : "Siedepunkt", Grad(w.Siede)); if (ElementDaten.Phasenhinweis(e.Z) is { Length: > 0 } ph) sp.Children.Add(P(ph, Muted, 11.5));
        Zeile("Dichte", w.Dichte is { } di ? di.ToString(di < 0.01 ? "0.0000000" : "0.###", NwDe) + " g/cm³" : "unbekannt");
        Zeile("Elektronegativität", e.EnText ?? "unbekannt");
        Zeile("Atomradius", w.Radius is { } ra ? ra.ToString("0", NwDe) + " pm (kovalent)" : "unbekannt");
        Zeile("Ionisierungsenergie", w.Ionisierung is { } io ? io.ToString("0.000", NwDe) + " eV" + (ElementDaten.IonisierungVorhergesagt(e.Z) ? " (vorhergesagt)" : "") : "unbekannt");
        Zeile("Elektronen", e.KonfigurationText);
        Zeile("Entdeckt", w.EntdecktText);
        var heft = new Button { Name = "nw-el-heft", Content = "Ins Laborheft", Margin = new Thickness(0, 4, 6, 4), IsEnabled = !d.ReadOnly }; heft.Click += (_, _) => NwElementInsHeft(d, e);
        var mol = new Button { Name = "nw-el-molmasse", Content = "Molmasse mit diesem Element …", Margin = new Thickness(0, 4, 0, 4) }; mol.Click += (_, _) => NwAlsMolmasse(d, e.Symbol);
        sp.Children.Add(new WrapPanel { Children = { heft, mol } });
        sp.Children.Add(NwKlappe("nw-isotope-auf", $"Isotope von {e.Name}", NwIsotope(e)));
        sp.Children.Add(NwKlappe("nw-verbindungen-auf", $"Verbindungen mit {e.Name}", NwVerbindungen(e, d)));
        sp.Children.Add(P("Quellen: Atommassen IUPAC/CIAAW (2021, Änderungen 2024), Elektronegativität nach Pauling, Radien Cordero u. a. 2008, Ionisierungsenergien NIST, Schmelz- und Siedepunkte, Dichten PubChem, Entdeckungsjahre PubChem und Royal Society of Chemistry, Isotope IAEA und NUBASE2020.", Muted, 11));
        return MhBereich(sp, "nw-steckbrief-karte");
    }

    static Control NwIsotope(Element e)
    {
        var g = new Grid { Name = "nw-isotope", ColumnDefinitions = new ColumnDefinitions("Auto,12,Auto,12,*"), RowSpacing = 3 }; var r = 0;
        void Zeile(string a, string b, string c, IBrush f)
        {
            g.RowDefinitions.Add(new RowDefinition(GridLength.Auto)); var k = 0;
            foreach (var t in new[] { a, b, c }) { var x = new TextBlock { Text = t, FontSize = 12, Foreground = f, TextWrapping = k == 4 ? TextWrapping.Wrap : TextWrapping.NoWrap }; Grid.SetRow(x, r); Grid.SetColumn(x, k); g.Children.Add(x); k += 2; }
            r++;
        }
        Zeile("Isotop", "Häufigkeit", "Halbwertszeit", Muted);
        foreach (var i in ElementDaten.Isotope(e.Z)) Zeile($"{e.Symbol}-{i.Kennung}", i.Anteil is { } a ? a.ToString("0.####", NwDe) + " %" : "–", i.HalbwertszeitText + (i.Zerfall.Length > 0 ? $" ({i.Zerfall})" : "") + (i.Unsicher ? ", unsicher" : ""), Text);
        return new StackPanel { Spacing = 6, Children = { g, P("Alle natürlichen Isotope mit Häufigkeit und die langlebigsten radioaktiven. Keine vollständige Nuklidkarte. „unsicher“: Die Messungen weichen stark voneinander ab, oft wurden nur wenige Zerfälle beobachtet.", Muted, 11) } };
    }

    Control NwVerbindungen(Element e, ProgramDocument d)
    {
        var liste = new StackPanel { Name = "nw-verbindungen", Spacing = 2 };
        var mit = new TextBox { Name = "nw-vb-mit", Text = _nwVerbindungMit.GetValueOrDefault(d.Id) ?? "", PlaceholderText = "und mit, z. B. H, O", MaxLength = 60 }; AutomationProperties.SetName(mit, "Weitere Elemente in der Verbindung");
        void Zeige()
        {
            liste.Children.Clear(); var dazu = (mit.Text ?? "").Split([',', ';', ' ', '+'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(t => (T: t, E: Elemente.Finde(t))).ToList();
            if (dazu.Where(x => x.E is null).Select(x => x.T).FirstOrDefault() is { } falsch) { liste.Children.Add(P($"„{falsch}“ ist kein Element.", MhWarn, 12)); return; }
            var v = Verbindungen.Mit([e.Symbol, .. dazu.Select(x => x.E!.Symbol)]);
            if (v.Count == 0) liste.Children.Add(P("Keine in der kleinen Sammlung häufiger Verbindungen. Die Molmasse jeder Summenformel rechnet „Molmasse“.", Muted, 12));
            foreach (var x in v)
            {
                var b = new Button { Name = "nw-vb-" + liste.Children.Count, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Background = Brushes.Transparent, Padding = new Thickness(6, 3), Content = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = {
                    new TextBlock { Text = $"{x.Name}  {Chemie.Schoen(x.Formel)}", FontSize = 12.5, Foreground = Text, TextTrimming = TextTrimming.CharacterEllipsis }, Pos(new TextBlock { Text = Chemie.G(Chemie.Molmasse(x.Formel).Summe) + " g/mol", FontSize = 12, Foreground = Muted }, 1) } } };
                AutomationProperties.SetName(b, $"Molmasse von {x.Name} rechnen"); ToolTip.SetTip(b, "Molmasse mit Rechenweg zeigen"); b.Click += (_, _) => NwAlsMolmasse(d, x.Formel); liste.Children.Add(b);
            }
        }
        mit.TextChanged += (_, _) => { _nwVerbindungMit[d.Id] = mit.Text ?? ""; Zeige(); }; Zeige();
        return new StackPanel { Spacing = 6, Children = { mit, liste } };
    }

    // ---------- Rechner ----------

    /// <summary>Eingabefeld: jeder Tastendruck steht sofort im Dokument und wird live gerechnet; Enter legt das Ergebnis ins Laborheft.</summary>
    TextBox NwFeld(ProgramDocument d, string feld, string name, string platz, Action<string> live)
    {
        var t = WiBox(d, feld, name, platz, 2000, live: live); t.FontFamily = Mono; t.FontSize = 16;
        t.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; _nwFokus = name; ProgramRun(NaturKey, () => NwRechnen(d)); } };
        return t;
    }

    static Control NwErgebnis(BlattEintrag b, string name)
    {
        var sp = new StackPanel { Name = name, Spacing = 6 };
        if (b.Fehler is { } f) { sp.Children.Add(P(f, MhWarn, 13)); return sp; }
        sp.Children.Add(new Border { Padding = new Thickness(12, 8), CornerRadius = new CornerRadius(8), Background = Brush.Parse("#1AD4A017"), BorderBrush = Brush.Parse("#55D4A017"), BorderThickness = new Thickness(1),
            Child = new TextBlock { Name = name + "-wert", Text = b.Ergebnis, Foreground = Text, FontSize = 18, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap } });
        var k = 0;
        foreach (var s in b.Schritte)
            sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("24,*"), Children = {
                new TextBlock { Text = ++k + ".", Foreground = Muted, FontSize = 12.5 },
                Pos(new StackPanel { Children = { new TextBlock { Text = s.Text, Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap }, new TextBlock { Text = s.Formel, Foreground = Text, FontFamily = Mono, FontSize = 13, TextWrapping = TextWrapping.Wrap } } }, 1) } });
        foreach (var p in b.Proben) sp.Children.Add(new TextBlock { Text = p.Text, Foreground = p.Unsicher ? MhWarn : p.Ok ? MhGut : MhFalsch, FontSize = 12, TextWrapping = TextWrapping.Wrap });
        return sp;
    }

    Control NwLive(ProgramDocument d, string feld, string name, string platz, string erklaerung, Func<string, BlattEintrag> rechne, Control? dazu = null)
    {
        var holder = new ContentControl { Name = name + "-ergebnis", HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var lesart = NwLesart(d, feld, name);
        void Zeige(string s) { lesart.Neu(); holder.Content = s.Trim().Length == 0 ? P("Noch keine Eingabe.", Muted, 12) : NwErgebnis(rechne(s), name + "-live"); }
        var box = NwFeld(d, feld, name, platz, Zeige); Zeige(d.Text(feld));
        var sp = new StackPanel { Spacing = 8, Children = { P(erklaerung, Muted, 12), box, lesart, holder } }; if (dazu is not null) sp.Children.Add(dazu);
        return MhBereich(sp, name + "-karte");
    }

    /// <summary>Mehrdeutiger Punkt in einem Eingabefeld der Ansicht.</summary>
    Lesart NwLesart(ProgramDocument d, string feld, string name) => new(name + "-lesart", NaturKey, this, () => d.Text(feld), d.ReadOnly ? null : s => d.Set(feld, s, "Zahl lesen"));

    Control NwMolmasse(ProgramDocument d) => NwLive(d, "molEingabe", "nw-mol", "Summenformel, z. B. Ca(OH)2 oder CuSO4·5H2O", "Summenformel eintippen – Groß- und Kleinschreibung zählt (Co = Cobalt, CO = Kohlenstoffmonoxid). Klammern, eckige Klammern und Kristallwasser (·5H2O) gehen.",
        s => NwRechne(NwEintrag("molmasse", s)));

    Control NwReaktion(ProgramDocument d)
    {
        var weiter = new Button { Name = "nw-rx-mengen", Content = "Mit Mengen weiterrechnen", HorizontalAlignment = HorizontalAlignment.Left }; weiter.Click += (_, _) => ProgramRun(NaturKey, () => NwModus(d, "stoffmengen"));
        return NwLive(d, "rxEingabe", "nw-rx", "z. B. Fe + O2 -> Fe2O3", "Ausgangsstoffe und Produkte ohne Faktoren eingeben, getrennt durch einen Pfeil (Minus und Größer-als, → oder =). Ionen mit Ladung: Fe^3+, SO4^2-.", s => NwRechne(NwEintrag("reaktion", s)), weiter);
    }

    Control NwEinheiten(ProgramDocument d) => NwLive(d, "einEingabe", "nw-ein", "z. B. 3 km / 20 min in km/h", "Mit Einheiten rechnen und umrechnen: „100 km/h in m/s“, „12 V · 0,5 A“, „20 °C in K“. Ungleiche Größen (Meter plus Sekunden) lehnt die Dimensionsprüfung ab.",
        s => NwRechne(NwEintrag("einheiten", s)));

    static Dictionary<string, string> NwMengen(JsonNode? n) => (n as JsonObject)?.ToDictionary(p => p.Key, p => Js(p.Value), StringComparer.Ordinal) ?? [];
    static bool NwRechenfehler(Exception e) => e is FormatException or ArgumentException or OverflowException or OperationCanceledException or KeyNotFoundException or DivideByZeroException;

    /// <summary>NW-12: zu jedem Ausgangsstoff der Gleichung ein Mengenfeld; die Tabelle zeigt, was verbraucht wird, übrig bleibt und entsteht.</summary>
    Control NwStoffmengen(ProgramDocument d)
    {
        var felder = new StackPanel { Name = "nw-st-mengen", Spacing = 6 }; var tabelle = new ContentControl { Name = "nw-st-tabelle", HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var holder = new ContentControl { Name = "nw-st-ergebnis", HorizontalContentAlignment = HorizontalAlignment.Stretch }; string? stoffe = null;
        var lesart = new Lesart("nw-st-lesart", NaturKey, this, () => string.Join("; ", NwMengen(d.Data["stMengen"]).Values), d.ReadOnly ? null : _ => d.Edit("Zahl lesen", x => { if (x["stMengen"] is JsonObject o) foreach (var k in o.Select(p => p.Key).ToList()) o[k] = Schreibweise.AlsTausend(Js(o[k])); }));
        void Rechne()
        {
            lesart.Neu();
            tabelle.Content = null; var mengen = NwMengen(d.Data["stMengen"]);
            if (mengen.Values.Any(v => v.Trim().Length > 0)) try { using var zeit = Rechenzeit.Grenze(Rechenzeit.Standard); tabelle.Content = NwMengenTabelle(Stoffmengen.Rechne(d.Text("rxEingabe"), mengen)); } catch (Exception e) when (NwRechenfehler(e)) { } // die Meldung steht im Ergebnis darunter
            holder.Content = NwErgebnis(NwRechne(NwMengenEintrag(d)), "nw-st-live");
        }
        void Felder(string gleichung)
        {
            List<string> links;
            try { using var zeit = Rechenzeit.Grenze(Rechenzeit.Standard); links = [.. Chemie.Ausgleichen(gleichung).Links.Select(x => x.F.Text)]; }
            catch (Exception e) when (NwRechenfehler(e)) { stoffe = null; felder.Children.Clear(); tabelle.Content = null; holder.Content = P(e.Message, MhWarn, 13); return; }
            if (string.Join("|", links) is var neu && neu != stoffe)
            {
                stoffe = neu; felder.Children.Clear(); var i = 0;
                foreach (var s in links)
                {
                    string Alt() => NwMengen(d.Data["stMengen"]).GetValueOrDefault(s) ?? "";
                    var t = new TextBox { Name = $"nw-st-menge-{i++}", Text = Alt(), PlaceholderText = "reichlich vorhanden – oder z. B. 10 g, 0,5 mol", FontFamily = Mono, FontSize = 14, MaxLength = 30, IsReadOnly = d.ReadOnly };
                    AutomationProperties.SetName(t, "Menge " + s); var schritt = new LaufenderSchritt(d, "Menge " + s);
                    FlaechenFeld(t, schritt, () => { var v = t.Text ?? ""; if (v != Alt()) schritt.Schreibe(x => { if (x["stMengen"] is not JsonObject o) x["stMengen"] = o = []; if (v.Length == 0) o.Remove(s); else o[s] = v; }); Rechne(); });
                    t.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; _nwFokus = t.Name; ProgramRun(NaturKey, () => NwRechnen(d)); } };
                    felder.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("150,*"), Children = { new TextBlock { Text = Chemie.Schoen(s), FontFamily = Mono, FontSize = 15, Foreground = Text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }, Pos(t, 1) } });
                }
            }
            Rechne();
        }
        var box = NwFeld(d, "rxEingabe", "nw-st-gleichung", "z. B. Fe + O2 -> Fe2O3", Felder); Felder(d.Text("rxEingabe"));
        return MhBereich(new StackPanel { Spacing = 8, Children = { P("Reaktion eingeben und für die Ausgangsstoffe Mengen eintragen (g, mg, kg, mol, mmol). Trendo zeigt, welcher Stoff begrenzt, was entsteht und was übrig bleibt. Rein rechnerisch, ohne Aussage darüber, ob oder wie eine Reaktion abläuft.", Muted, 12), box, felder, lesart, tabelle, holder } }, "nw-st-karte");
    }
    static JsonObject NwMengenEintrag(ProgramDocument d)
    {
        var e = NwEintrag("stoffmengen", d.Text("rxEingabe")); var o = new JsonObject(); foreach (var (k, v) in NwMengen(d.Data["stMengen"])) if (v.Trim().Length > 0) o[k] = v; e["mengen"] = o; return e;
    }

    static Control NwMengenTabelle(Stoffmengen.Ergebnis r)
    {
        var g = new Grid { Name = "nw-st-zeilen", ColumnDefinitions = new ColumnDefinitions("1.4*,*,*,*"), RowSpacing = 4, ColumnSpacing = 10 }; var n = 0;
        void Zeile(IBrush f, bool fett, params string[] t)
        {
            g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var i = 0; i < t.Length; i++) { var x = new TextBlock { Text = t[i], Foreground = f, FontSize = 12.5, FontWeight = fett ? FontWeight.SemiBold : FontWeight.Normal, TextWrapping = TextWrapping.Wrap }; Grid.SetRow(x, n); Grid.SetColumn(x, i); g.Children.Add(x); }
            n++;
        }
        static string M(double mol, double m) => $"{Stoffmengen.Zahl(mol * m)} g"; Zeile(Muted, false, "Stoff", "vorhanden", "verbraucht / entsteht", "übrig");
        foreach (var z in r.Zeilen) Zeile(Text, z.Begrenzend, $"{(z.Produkt ? "→ " : "")}{z.Faktor} {Chemie.Schoen(z.Stoff.Text)}" + (z.Begrenzend ? " (begrenzt)" : ""), z.Produkt ? "" : z.Vorhanden is { } v ? M(v, z.Molmasse) : "reichlich", (z.Produkt ? "+ " : "− ") + M(z.Umgesetzt, z.Molmasse), z.Rest is { } rest ? M(rest, z.Molmasse) : "");
        return g;
    }

    Control NwPhysik(ProgramDocument d)
    {
        var f = Formelsammlung.Finde(d.Text("phFormel")) ?? Formelsammlung.Alle[0];
        var formeln = Formelsammlung.Alle.ToList();
        var wahl = new ComboBox { Name = "nw-ph-formel", HorizontalAlignment = HorizontalAlignment.Stretch, ItemsSource = formeln.Select(x => $"{x.Bereich}: {x.Name}  ({x.Gleichung})").ToList(), SelectedIndex = formeln.IndexOf(f) }; AutomationProperties.SetName(wahl, "Formel wählen");
        wahl.SelectionChanged += (_, _) => { if (wahl.SelectedIndex >= 0 && formeln[wahl.SelectedIndex].Id != d.Text("phFormel")) ProgramRun(NaturKey, () => NwFormelWaehlen(d, formeln[wahl.SelectedIndex])); };
        var gesucht = new WrapPanel { Name = "nw-ph-gesucht" };
        foreach (var g in f.Groessen.Where(g => f.Umgestellt.ContainsKey(g.Zeichen)))
        {
            var b = new Button { Name = "nw-ph-ges-" + Formelsammlung.Ersatz(g.Zeichen).Replace("Δ", "d"), Content = $"{g.Zeichen} – {g.Bedeutung}".Replace("_", "__"), FontSize = 12, Padding = new Thickness(10, 4), Margin = new Thickness(0, 0, 6, 6) };
            if (g.Zeichen == d.Text("phGesucht")) QuietGold(b);
            var z = g.Zeichen; b.Click += (_, _) => ProgramRun(NaturKey, () => NwGesucht(d, z));
            gesucht.Children.Add(b);
        }
        var bekannt = string.Join("; ", f.Groessen.Where(g => g.Zeichen != d.Text("phGesucht")).Select(g => $"{g.Zeichen} = … {g.Einheit}" + (g.Konstante is { } k ? $" (Vorgabe {k})" : "")));
        var holder = new ContentControl { Name = "nw-ph-ergebnis", HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var lesart = NwLesart(d, "phWerte", "nw-ph");
        void Zeige() { lesart.Neu(); holder.Content = NwErgebnis(NwRechne(NwEintrag("physik", d.Text("phWerte"), f.Id, d.Text("phGesucht"), d.Text("phZiel"))), "nw-ph-live"); }
        var werte = NwFeld(d, "phWerte", "nw-ph-werte", "bekannte Werte, z. B. " + bekannt, _ => Zeige());
        var ziel = NwFeld(d, "phZiel", "nw-ph-ziel", "Einheit des Ergebnisses (leer = " + (f.Groessen.FirstOrDefault(g => g.Zeichen == d.Text("phGesucht"))?.Einheit ?? "SI") + ")", _ => Zeige()); ziel.FontSize = 14;
        Zeige();
        var rechnung = MhBereich(new StackPanel { Spacing = 8, Children = {
            P("Formel", Muted, 12), wahl, P("Gesucht ist …", Muted, 12), gesucht,
            P("Gegeben (Werte mit Einheit; Unsicherheit mit ±; mehrere mit „;“ trennen): " + bekannt, Muted, 12), werte, lesart, ziel, holder,
        } }, "nw-ph-karte");
        return new Grid { ColumnDefinitions = { new(4, GridUnitType.Star) { MinWidth = 180, MaxWidth = 300 }, new(Raster.A8, GridUnitType.Pixel), new(8, GridUnitType.Star) }, Children = { NwFormelliste(d, f), Pos(MhRolle("nw-mitte", new StackPanel { Children = { rechnung } }), 2) } };
    }

    Control NwFormelliste(ProgramDocument d, PhysikFormel gewaehlt)
    {
        var sp = new StackPanel { Name = "nw-formeln", Spacing = 2 }; var gruppen = new List<(Control Kopf, List<(Button B, string Text)> F)>();
        var suche = new TextBox { Name = "nw-fs-suche", PlaceholderText = "Formel suchen", Text = _nwFormelSuche.GetValueOrDefault(d.Id) ?? "", MaxLength = 60 }; AutomationProperties.SetName(suche, "Formel suchen");
        foreach (var bereich in Formelsammlung.Bereiche)
        {
            var kopf = new TextBlock { Text = bereich, Foreground = Muted, FontSize = 12, Margin = new Thickness(0, 6, 0, 2) }; sp.Children.Add(kopf); var l = new List<(Button, string)>();
            foreach (var f in Formelsammlung.Alle.Where(x => x.Bereich == bereich))
            {
                var b = new Button { Name = "nw-fs-" + f.Id, Content = new TextBlock { Text = $"{f.Name}: {f.Gleichung}", FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis }, Padding = new Thickness(6, 3), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Background = Brushes.Transparent };
                AutomationProperties.SetName(b, $"{f.Name}: {f.Gleichung}"); ToolTip.SetTip(b, $"{f.Name}: {f.Gleichung}"); if (f.Id == gewaehlt.Id) QuietGold(b);
                b.Click += (_, _) => ProgramRun(NaturKey, () => { if (f.Id != d.Text("phFormel")) NwFormelWaehlen(d, f); }); sp.Children.Add(b); l.Add((b, $"{bereich} {f.Name} {f.Gleichung}"));
            }
            gruppen.Add((kopf, l));
        }
        void Filtern() { var s = (suche.Text ?? "").Trim(); foreach (var (kopf, l) in gruppen) { foreach (var (b, t) in l) b.IsVisible = t.Contains(s, StringComparison.OrdinalIgnoreCase); kopf.IsVisible = l.Any(x => x.B.IsVisible); } }
        suche.TextChanged += (_, _) => { _nwFormelSuche[d.Id] = suche.Text ?? ""; Filtern(); }; Filtern();
        var rolle = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = sp }; Grid.SetRow(rolle, 1);
        return MhBereich(new Grid { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 4, Children = { suche, rolle } }, "nw-formeln-karte");
    }

    void NwFormelWaehlen(ProgramDocument d, PhysikFormel f)
    {
        var ges = f.Umgestellt.Keys.First();
        var werte = string.Join("; ", f.Groessen.Where(g => g.Zeichen != ges && g.Konstante is null).Select(g => $"{g.Zeichen} = 1 {g.Einheit}"));
        d.Edit("Formel wählen", x => { x["phFormel"] = f.Id; x["phGesucht"] = ges; x["phWerte"] = werte; x["phZiel"] = ""; });
    }

    void NwGesucht(ProgramDocument d, string z)
    {
        var f = Formelsammlung.Finde(d.Text("phFormel")) ?? Formelsammlung.Alle[0];
        // die bisher gesuchte Größe wird zu einer bekannten, die neue gesuchte fällt aus den Werten heraus
        var alt = NwWerte(d.Text("phWerte"));
        alt.Remove(z);
        var neu = string.Join("; ", f.Groessen.Where(g => g.Zeichen != z && g.Konstante is null || alt.ContainsKey(g.Zeichen) && g.Zeichen != z)
            .Select(g => alt.TryGetValue(g.Zeichen, out var w) ? $"{g.Zeichen} = {w.Wert}{(w.Unsicherheit.Length > 0 ? " ± " + w.Unsicherheit : "")} {w.Einheit}".TrimEnd() : $"{g.Zeichen} = 1 {g.Einheit}"));
        d.Edit("Gesuchte Größe", x => { x["phGesucht"] = z; x["phWerte"] = neu; x["phZiel"] = ""; });
    }

    // ---------- Laborheft ----------

    readonly Dictionary<string, BlattEintrag> _nwCache = [];
    BlattEintrag NwGerechnet(JsonNode? e) { var k = e?.ToJsonString() ?? ""; if (_nwCache.TryGetValue(k, out var b)) return b; if (_nwCache.Count > 400) _nwCache.Clear(); return _nwCache[k] = NwRechne(e); }

    void NwInsHeft(ProgramDocument d, JsonObject e, string label = "Ins Laborheft") { d.Edit(label, x => ((JsonArray)(x["eintraege"] ??= new JsonArray())).Add(e)); _nwSel[d.Id] = d.List("eintraege").Count - 1; }
    void NwNotiz(ProgramDocument d) { NwInsHeft(d, NwEintrag("notiz", ""), "Notiz"); _nwFokus = "nw-notiz-text"; }
    void NwVerschieben(ProgramDocument d, int um)
    {
        var i = NwAuswahl(d); var j = i + um; if (i < 0) throw new ArgumentException("Das Laborheft ist noch leer."); if (j < 0 || j >= d.List("eintraege").Count) return;
        d.Edit("Eintrag verschieben", x => { var a = (JsonArray)x["eintraege"]!; var n = a[i]; a.RemoveAt(i); a.Insert(j, n); }); _nwSel[d.Id] = j;
    }

    Control NwLaborheft(ProgramDocument d)
    {
        var l = d.List("eintraege"); var sp = new StackPanel { Name = "nw-heft", Spacing = 6 };
        var notiz = new Button { Name = "nw-notiz-neu", Content = "Notiz schreiben", FontSize = 12, Padding = new Thickness(8, 3), IsEnabled = !d.ReadOnly }; notiz.Click += (_, _) => ProgramRun(NaturKey, () => NwNotiz(d));
        sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { H($"Laborheft ({l.Count})", 14), Pos(notiz, 1) } });
        sp.Children.Add(WiBox(d, "title", "nw-titel", "Titel (für den Export)", 200));
        if (l.Count == 0) { sp.Children.Add(P("Noch leer. Rechne etwas und drück Enter oder „Ins Laborheft“. Auch der KI-Auftrag oben rechnet Textaufgaben hier hinein.", Muted, 12)); return MhBereich(sp, "nw-heft-karte"); }
        var sel = NwAuswahl(d); var liste = new StackPanel { Name = "nw-heft-liste", Spacing = 3, Focusable = true };
        for (var i = 0; i < l.Count; i++)
        {
            var b = NwGerechnet(l[i]); var istNotiz = MhFeld(l[i], "art") == "notiz"; var ok = b.Fehler is null && b.Proben.All(p => p.Ok);
            var zeilen = new StackPanel { Children = { new TextBlock { Text = istNotiz ? NwNotizZeile(MhFeld(l[i], "eingabe")) : MhKurz(b.Aufgabe), Foreground = Text, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis } } };
            if (!istNotiz) zeilen.Children.Add(new TextBlock { Text = MhKurz(b.Fehler ?? b.Ergebnis), Foreground = Text, FontSize = 12, // volle Schriftfarbe: in jedem Stil lesbar, auch gewählt und beim Darüberfahren; Fehler trägt das Zeichen links
                TextTrimming = TextTrimming.CharacterEllipsis });
            var zeile = new Button { Name = $"nw-heft-{i}", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(8, 4),
                Content = new Grid { ColumnDefinitions = new ColumnDefinitions("20,*"), Children = { new TextBlock { Text = istNotiz ? "¶" : ok ? "✓" : "!", Foreground = Text, FontWeight = FontWeight.SemiBold }, Pos(zeilen, 1) } } };
            AutomationProperties.SetName(zeile, $"Eintrag {i + 1}: {(istNotiz ? "Notiz" : b.Aufgabe)}"); if (i == sel) QuietGold(zeile);
            var k = i; zeile.Click += (_, _) => { _nwSel[d.Id] = k; _nwFokus = $"nw-heft-{k}"; Show(NaturKey); };
            zeile.ContextMenu = new ContextMenu { Items = { NwMenu($"nw-heft-ctx-hoch-{i}", "Nach oben", () => ProgramRun(NaturKey, () => { _nwSel[d.Id] = k; NwVerschieben(d, -1); })), NwMenu($"nw-heft-ctx-runter-{i}", "Nach unten", () => ProgramRun(NaturKey, () => { _nwSel[d.Id] = k; NwVerschieben(d, 1); })),
                                                            NwMenu($"nw-heft-ctx-loeschen-{i}", "Löschen", () => ProgramRun(NaturKey, () => NwLoeschen(d, k))) } };
            liste.Children.Add(zeile);
        }
        liste.KeyDown += (_, e) => { if (e.Key == Key.Delete) { e.Handled = true; ProgramRun(NaturKey, () => NwLoeschen(d, NwAuswahl(d))); } };
        sp.Children.Add(liste);
        if (sel >= 0 && MhFeld(l[sel], "art") == "notiz") sp.Children.Add(NwNotizFeld(d, sel, (liste.Children[sel] as Button)?.Content as Grid));
        else if (sel >= 0) sp.Children.Add(new Expander { Name = "nw-heft-detail", Header = H("Rechenweg des gewählten Eintrags", 13), IsExpanded = true, HorizontalAlignment = HorizontalAlignment.Stretch, Content = new StackPanel { Spacing = 6, Children = { NwHeftLesart(d, sel), NwErgebnis(NwGerechnet(l[sel]), "nw-heft-weg") } } });
        return MhBereich(sp, "nw-heft-karte");
    }
    Lesart NwHeftLesart(ProgramDocument d, int i)
    {
        JsonObject? Ich(JsonObject x) => (x["eintraege"] as JsonArray)?.ElementAtOrDefault(i) as JsonObject;
        return new("nw-heft-lesart", NaturKey, this, () => Ich(d.Data) is { } e ? string.Join("; ", [Js(e["eingabe"]), .. NwMengen(e["mengen"]).Values]) : "", d.ReadOnly ? null : _ => d.Edit("Zahl lesen", x =>
        {
            if (Ich(x) is not { } e) return; e["eingabe"] = Schreibweise.AlsTausend(Js(e["eingabe"])); if (e["mengen"] is JsonObject o) foreach (var k in o.Select(p => p.Key).ToList()) o[k] = Schreibweise.AlsTausend(Js(o[k]));
        }));
    }
    static string NwNotizZeile(string t) => t.Split('\n').Select(x => x.Trim()).FirstOrDefault(x => x.Length > 0) is { } z ? z.Length > 200 ? z[..200] + " …" : z : "Leere Notiz";

    /// <summary>Notiz im Laborheft: jeder Tastendruck steht sofort im Eintrag, ein Rückgängig-Schritt je Schreibphase.</summary>
    static TextBox NwNotizFeld(ProgramDocument d, int i, Grid? zeile)
    {
        JsonNode? Ich(JsonObject x) => (x["eintraege"] as JsonArray)?.ElementAtOrDefault(i) is { } n && Js(n["art"]) == "notiz" ? n : null;
        var t = new TextBox { Name = "nw-notiz-text", Text = Js(Ich(d.Data)?["eingabe"]), PlaceholderText = "Beobachtung, Quelle oder Gedanke …", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 90, MaxHeight = 260, MaxLength = 20000, IsReadOnly = d.ReadOnly };
        AutomationProperties.SetName(t, "Text der Notiz"); var schritt = new LaufenderSchritt(d, "Notiz schreiben");
        FlaechenFeld(t, schritt, () =>
        {
            var neu = (t.Text ?? "").Replace("\r\n", "\n"); if (Ich(d.Data) is not { } n || Js(n["eingabe"]) == neu) return; schritt.Schreibe(x => Ich(x)!["eingabe"] = neu);
            if (zeile?.Children.OfType<StackPanel>().FirstOrDefault()?.Children[0] is TextBlock kopf) kopf.Text = NwNotizZeile(neu);
        });
        return t;
    }
}
