using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Trendo.Core;
using Trendo.Core.Buero;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>STUDIO-CARDS-01 Karten &amp; Einladungen (T-0671): Programm, Befehle, Inspektor und Gästeliste; die freie Arbeitsfläche steht in MainWindow.KartenFlaeche.cs (T-0829a). Gästeliste mit Zu- und Absagen,
/// Serienkarten mit Namen, Druck-PDF mit Beschnitt, Schnitt- und Falzmarken.</summary>
public partial class MainWindow
{
    public static Karte CardOf(ProgramDocument d) => Karte.FromJson(d.Data["karte"]);
    public void CardChange(ProgramDocument d, string label, Action<Karte> change)
    {
        var k = CardOf(d); change(k); var j = k.ToJson();
        d.Edit(label, x => x["karte"] = j);
    }
    static JsonObject CardDoc(Karte k) => new() { ["karte"] = k.ToJson(), ["page"] = "vorne", ["sel"] = -1 };

    public static string CardPage(ProgramDocument d)
    {
        var k = CardOf(d); var p = d.Text("page", "vorne");
        return KartenKit.Seiten(k).Any(s => s.Id == p) ? p : "vorne";
    }
    public static int CardSel(ProgramDocument d) => (int)d.Number("sel");

    private void InitKarten() => RegisterProgram(FachTabs, new ProgramSpec(CardKey, "STUDIO-CARDS-01", "Karten & Einladungen")
    {
        Sentence = "Klappkarten und Postkarten für jeden Anlass gestalten – mit Gästeliste, Zu- und Absagen, Serienkarten mit Namen und Druck-PDF mit Beschnitt.",
        Folder = "Karten",
        FillHeight = true, BandAnteil = 0.14,
        GroupLevels = new() { ["Karte"] = 0, ["Gäste"] = 0, ["Druck"] = 0 },
        Templates =
        [
            .. KartenVorlagen.Alle.Select(v => new ProgramTemplate(v.Id, v.Name, v.Hint + " · Klappkarte A6", () => CardDoc(KartenVorlagen.Neu(v.Id)))),
            new("hochzeit-a5", "Hochzeit (Klappkarte A5)", "Größer, mit Antwort bis", () => CardDoc(KartenVorlagen.Neu("hochzeit", "a5"))),
            new("danke-postkarte", "Danke (Postkarte)", "Vorder- und Rückseite", () => CardDoc(KartenVorlagen.Neu("danke", "postkarte"))),
        ],
        Ribbon =
        [
            ("Karte", [
                new ProgramCmd("cards-add-text", "＋ Text", d => CardAddText(d), Primary: true, Tip: "Neuer Text auf der gewählten Seite."),
                new ProgramCmd("cards-image", "Bild …", d => _ = CardPickImage(d), Tip: "Foto als Hintergrund der gewählten Seite. Freie Bilder: links unter „Bilder“."),
                new ProgramCmd("cards-check", "Prüfen", d => CardCheckNow(d), Tip: "Schrift lesbar? Text am Rand? Bild scharf genug? Angaben vollständig?"),
            ]),
            ("Gäste", [
                new ProgramCmd("cards-guests-csv", "Gästeliste laden (CSV) …", d => _ = CardPickCsv(d), Tip: "Spalten Name, E-Mail, Gruppe, Personen, Antwort – z. B. aus einer Tabelle."),
            ]),
            ("Druck", [
                new ProgramCmd("cards-print", "Druck-PDF", d => CardPrintNow(d, false), Tip: "Mit 3 mm Beschnitt, Schnitt- und Falzmarken – für den Copyshop oder zu Hause."),
                new ProgramCmd("cards-serie", "Serienkarten", d => CardPrintNow(d, true), Tip: "Für jede Person auf der Gästeliste eine Karte mit ihrem Namen ({Name})."),
            ]),
        ],
        Exports =
        [
            new("pdf", "Druck-PDF mit Beschnitt", ".pdf", (d, f) => { CvFinding.NurDruckbar(KartenKit.Pruefen(CardOf(d))); KartenPdf.Write(CardOf(d), f); return f; }),
            new("serie", "Serienkarten mit Namen (PDF)", ".pdf", (d, f) => { CvFinding.NurDruckbar(KartenKit.Pruefen(CardOf(d))); KartenPdf.WriteSerie(CardOf(d), f); return f; }),
            new("umschlaege", "Umschläge mit Anschrift (PDF)", ".pdf", (d, f) => { KartenPdf.WriteUmschlaege(CardOf(d), f); return f; }),
            new("csv", "Gästeliste (CSV)", ".csv", (d, f) => { File.WriteAllText(f, Gaeste.Csv(CardOf(d).Gaeste), new UTF8Encoding(true)); return f; }),
        ],
        SimpleExports = 2,
        // T-0702 (V-02): Texte und Farben stehen in den Eigenschaften, die „Einfach“ einklappt – der erste Schritt holt sie (nur solange die Vorlage unverändert ist)
        FirstStep = new("Text anpassen", "Schreib deinen eigenen Text auf die Karte – Schrift, Farbe und Gästeliste kommen danach.", d => { ProgramShowProperties(CardKey); CardShowPage(d); if (KartenKit.SeiteDoc(CardOf(d), CardPage(d)).Shapes.FirstOrDefault(s => s.Kind == "text") is { } t) CardSelect(d, t.Id); },
            d => SimpleCollapsed(CardKey) && !d.CanUndo),
        FirstStepStreifen = true,
        Workspace = CardWorkspace,
        Properties = CardProperties,
        Status = d =>
        {
            var k = CardOf(d); var f = KartenKit.Format(k.Format); var st = Gaeste.Zaehlen(k.Gaeste);
            return $"{f.Name} ({f.W:0} × {f.H:0} mm) · {KartenKit.Seiten(k).Count} Seiten · {st.Eingeladen} Gäste, {st.Zusagen} Zusagen ({st.PersonenZugesagt} Personen), {st.Absagen} Absagen, {st.Offen} offen";
        },
        Help = "Oben die Seite wählen. Elemente auf der Karte anklicken, ziehen, an den Griffen skalieren und drehen; rosa Linien zeigen, woran sie einrasten (Alt schaltet das kurz aus). Doppelklick auf einen Text schreibt direkt auf der Karte, rechts stehen Schrift, Farbe und Lage. Links kommen Vorlagen, Texte, Bilder, Formen und die Ebenen dazu. Umschalt-Klick oder ein Rahmen wählt mehrere. {Name}, {Datum}, {Ort} und {AntwortBis} werden beim Drucken eingesetzt. "
             + "Oben „Gästeliste“: eine Person je Zeile, z. B. „Familie Muster, 4“ – Antworten per Auswahl. „Druck-PDF“ legt die Bögen mit 3 mm Beschnitt und Marken an, „Serienkarten“ eine Karte je Gast. Trendo druckt und versendet nichts selbst.",
    }, "karte", "karten", "einladung", "einladungskarte", "glückwunschkarte", "geburtstagskarte", "hochzeitskarte", "weihnachtskarte", "dankeskarte", "rsvp", "gästeliste", "zusage", "postkarte", "klappkarte");

    // ---------- Befehle ----------

    public void CardAddText(ProgramDocument d)
    {
        CardAddElement(d, "Text", (v, k, page) => [CardTextShape(v, k, page, "Neuer Text", 14, false)]);
        ProgramShowProperties(CardKey);
        _progMsg[CardKey] = "Neuer Text – auf der Karte doppelklicken oder rechts schreiben.";
    }

    public List<CvFinding> CardCheckNow(ProgramDocument d)
    {
        var f = KartenKit.Pruefen(CardOf(d)); var err = f.Count(x => x.Fehler);
        _progMsg[CardKey] = f.Count == 0 ? "✓ Bereit zum Drucken." : $"Prüfung: {err} Pflichtpunkte, {f.Count - err} Hinweise – rechts unter „Prüfung“.";
        return f;
    }

    async Task CardPickImage(ProgramDocument d)
    {
        var f = await PickMediaFile("cards-image", "Bild für die Karte", ["*.jpg", "*.jpeg", "*.png"]);
        if (f is not null) await BilderEinfuegen(CardKey, d, [f], BildEinsatz.Seite, g => CardSetImage(d, g[0]));
    }

    public void CardSetImage(ProgramDocument d, string file)
    {
        if (!File.Exists(file)) throw new FileNotFoundException("Die Bilddatei gibt es nicht.", file);
        file = BildEinsatz.Vorbereiten(file, BildOrdner(CardKey), BildEinsatz.Seite); // nach Inhalt geprüft: ein kaputtes Bild wird nie eingefügt
        var page = CardPage(d);
        CardChange(d, "Bild", k => { var s = k.Seite(page); s.Bild = file; if (s.BildModus.Length == 0) s.BildModus = "fuellen"; });
        var warn = KartenKit.Pruefen(CardOf(d)).FirstOrDefault(x => x.Text.Contains("dpi"));
        _progMsg[CardKey] = "Bild eingefügt." + (warn is null ? "" : " " + warn.Text);
    }

    async Task CardPickCsv(ProgramDocument d)
    {
        var f = await PickMediaFile("cards-csv", "Gästeliste (CSV)", ["*.csv", "*.txt"]);
        if (f is not null) ProgramRun(CardKey, () => CardImportCsv(d, f));
    }

    public int CardImportCsv(ProgramDocument d, string file)
    {
        var got = Gaeste.FromCsv(File.ReadAllText(file));
        if (got.Count == 0) throw new InvalidDataException("In der Datei stehen keine Gäste (Spalte „Name“).");
        var added = 0;
        CardChange(d, "Gästeliste geladen", k => { foreach (var g in got.Where(g => !k.Gaeste.Any(x => x.Name.Equals(g.Name, StringComparison.OrdinalIgnoreCase)))) { k.Gaeste.Add(g); added++; } }); d.Data["ansicht"] = "gaeste";
        _progMsg[CardKey] = $"{added} Gäste übernommen" + (got.Count > added ? $", {got.Count - added} standen schon auf der Liste." : ".");
        return added;
    }

    public void CardAddGuests(ProgramDocument d, string text)
    {
        var got = Gaeste.ParseLines(text);
        if (got.Count == 0) throw new ArgumentException("Schreib eine Person je Zeile, z. B. „Familie Muster, 4“.");
        CardChange(d, "Gäste", k => k.Gaeste.AddRange(got)); d.Data["ansicht"] = "gaeste";
        _progMsg[CardKey] = got.Count == 1 ? $"„{got[0].Name}“ eingetragen ({got[0].Personen} Personen)." : $"{got.Count} Gäste eingetragen.";
    }

    public string CardPrintNow(ProgramDocument d, bool serie)
    {
        var k = CardOf(d);
        var blocking = KartenKit.Pruefen(k).Where(x => x.Fehler).ToList();
        if (blocking.Count > 0) throw new InvalidOperationException("Vor dem Druck: " + blocking[0].Text);
        var stem = DevStudio.SafeName((serie ? "Serienkarten " : "Karte ") + d.Title); var dir = WorkFolder("Karten");
        var f = Path.Combine(dir, stem + ".pdf"); for (var n = 2; File.Exists(f); n++) f = Path.Combine(dir, $"{stem} ({n}).pdf");
        var pages = serie ? KartenPdf.WriteSerie(k, f) : KartenPdf.Write(k, f);
        var (pw, ph) = KartenPdf.PageSize(k);
        _progMsg[CardKey] = (serie ? $"Serienkarten für {pages / KartenKit.Boegen(k).Count} Gäste" : "Druck-PDF") + $" fertig: {pages} Bögen à {pw:0} × {ph:0} mm mit {k.Beschnitt:0.#} mm Beschnitt – {f}";
        NotifyFileResult(_progMsg[CardKey]);
        return f;
    }

    // ---------- Gästeliste und Umschläge ----------

    Control CardGuests(ProgramDocument d, Karte k)
    {
        var st = Gaeste.Zaehlen(k.Gaeste);
        var g = new StackPanel { Name = "cards-guests", Spacing = 6, Margin = new Thickness(4, 4, 14, 8) };
        g.Children.Add(H($"Gästeliste ({st.Eingeladen})", 14));
        var chips = new WrapPanel { Name = "cards-rsvp" };
        Border Chip(string t, string dunkel, string hell) => BueroChip(t, Brush.Parse(C(dunkel, hell)));
        chips.Children.Add(Chip($"Zusagen: {st.Zusagen} ({st.PersonenZugesagt} Personen)", "#1F4D35", "#D5F0E0"));
        chips.Children.Add(Chip($"Vielleicht: {st.Vielleicht}", "#4D3A1F", "#F6E7C8"));
        chips.Children.Add(Chip($"Absagen: {st.Absagen}", "#4D1F1F", "#F7D9D9"));
        chips.Children.Add(Chip($"Offen: {st.Offen}", "#33363D", "#E3E5EA"));
        chips.Children.Add(Chip($"Höchstens {st.PersonenMoeglich} Personen", "#33363D", "#E3E5EA"));
        g.Children.Add(chips);
        var quick = new TextBox { Name = "cards-guest-quick", PlaceholderText = "z. B. „Familie Muster, 4“ oder „Erika Muster, erika@example.org“ – eine je Zeile", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 40, FontSize = 12.5 };
        AutomationProperties.SetName(quick, "Neue Gäste, eine Person je Zeile");
        var add = new Button { Name = "cards-guest-add", Content = "Eintragen", Padding = new Thickness(14, 6), VerticalAlignment = VerticalAlignment.Top };
        add.Click += (_, _) => ProgramRun(CardKey, () => CardAddGuests(d, quick.Text ?? ""));
        g.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,Auto"), Children = { quick, Pos(add, 2) } });
        const string Cols = "3*,8,64,8,130,8,2*,8,2*,8,3*,8,34";
        if (k.Gaeste.Count > 0)
            g.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions(Cols), Children = { P("Name", Muted, 11), Pos(P("Personen", Muted, 11), 2), Pos(P("Antwort", Muted, 11), 4), Pos(P("Gruppe / Tisch", Muted, 11), 6), Pos(P("Essen / Notiz", Muted, 11), 8), Pos(P("Anschrift (für Umschläge)", Muted, 11), 10) } });
        var i = 0;
        foreach (var gast in k.Gaeste)
        {
            var id = gast.Id; var n = i++;
            TextBox F(string key, string label, string value, Action<Gast, string> set)
            {
                var b = BueroBox($"cards-g-{n}-{key}", value, label, v => CardChange(d, label, x => { if (x.Gaeste.FirstOrDefault(y => y.Id == id) is { } y) set(y, v); }));
                AutomationProperties.SetName(b, $"{label} – {gast.Name}"); return b;
            }
            g.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions(Cols), Children = {
                F("name", "Name", gast.Name, (y, v) => y.Name = v),
                Pos(F("n", "Personen", gast.Personen.ToString(CultureInfo.InvariantCulture), (y, v) => y.Personen = int.TryParse(v, out var p) && p is >= 1 and <= 50 ? p : y.Personen), 2),
                Pos(BueroCombo(CardKey, $"cards-g-{n}-status", Gaeste.Status, gast.Status, v => CardChange(d, "Antwort", x => { if (x.Gaeste.FirstOrDefault(y => y.Id == id) is { } y) y.Status = v; }), 120).Also(c => AutomationProperties.SetName(c, $"Antwort – {gast.Name}")), 4),
                Pos(F("gruppe", "Gruppe", gast.Gruppe, (y, v) => y.Gruppe = v), 6), Pos(F("essen", "z. B. vegetarisch", gast.Essen, (y, v) => y.Essen = v), 8),
                Pos(F("anschrift", "z. B. Musterweg 1, 12345 Musterstadt", gast.Anschrift.Replace("\n", ", "), (y, v) => y.Anschrift = string.Join("\n", v.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))), 10),
                Pos(KrBtn($"cards-g-{n}-del", "✕", () => CardChange(d, "Gast entfernt", x => x.Gaeste.RemoveAll(y => y.Id == id)), key: CardKey).Also(b => { b.Padding = new Thickness(6); AutomationProperties.SetName(b, gast.Name + " entfernen"); }), 12) } });
        }
        // Umschläge (KA-12)
        var abs = BueroBox("cards-absender", k.Absender, "Absender, eine Angabe je Zeile", v => CardChange(d, "Absender", x => x.Absender = v), true, 280); AutomationProperties.SetName(abs, "Absender auf dem Umschlag");
        g.Children.Add(H("Umschläge", 14).Also(h => h.Margin = new Thickness(0, 12, 0, 0)));
        g.Children.Add(new WrapPanel { Children = {
            BueroLabeled("Format", BueroCombo(CardKey, "cards-umschlag", KartenKit.Umschlaege.Select(x => (x.Id, x.Name)), KartenKit.Umschlag(k).Id, v => CardChange(d, "Umschlag", x => x.Umschlag = v), 210)).Also(x => x.Margin = new Thickness(0, 0, 12, 6)),
            BueroLabeled("Absender", abs).Also(x => x.Margin = new Thickness(0, 0, 12, 6)),
            KrBtn("cards-envelopes", "Umschläge als PDF", () => CardEnvelopes(d), key: CardKey).Also(b => { b.VerticalAlignment = VerticalAlignment.Top; b.Margin = new Thickness(0, 17, 0, 6); }) } });
        g.Background ??= Brushes.Transparent; BueroFileDrop(g, CardKey, BueroExt(".csv", ".txt"), "eine Gästeliste (CSV)", CardDropFiles);
        return g;
    }

    public string CardEnvelopes(ProgramDocument d)
    {
        var k = CardOf(d); var dir = WorkFolder("Karten"); var stem = DevStudio.SafeName("Umschläge " + d.Title);
        var f = Path.Combine(dir, stem + ".pdf"); for (var n = 2; File.Exists(f); n++) f = Path.Combine(dir, $"{stem} ({n}).pdf");
        var pages = KartenPdf.WriteUmschlaege(k, f); var ohne = k.Gaeste.Count(g => g.Name.Trim().Length > 0 && g.Status != "abgesagt" && g.Anschrift.Trim().Length == 0);
        _progMsg[CardKey] = $"{pages} Umschläge {KartenKit.Umschlag(k).Name} fertig" + (ohne > 0 ? $" – bei {ohne} fehlt die Anschrift" : "") + $": {f}";
        NotifyFileResult(_progMsg[CardKey]);
        return f;
    }

    // ---------- rechts: Inspektor ----------

    static readonly string[] CardSwatches = ["#FFFFFF", "#FFF4E0", "#FBF8F3", "#F0FDF4", "#EFF6FF", "#FDF2F8", "#1E293B", "#7F1D1D", "#14532D", "#1F2937"];

    /// <summary>Eigenschaften der Auswahl: Text, Form, Bild oder mehrere zugleich; Lage in Millimetern.</summary>
    Control CardInspector(ProgramDocument d)
    {
        var k = CardOf(d); var v = KartenKit.SeiteDoc(k, CardPage(d)); var sel = v.Shapes.Where(s => VecState(d).Selected.Contains(s.Id)).ToList();
        var sp = new StackPanel { Name = "cards-inspector", Spacing = 6 };
        if (sel.Count == 0) { sp.Children.Add(P("Element auf der Karte anklicken, um es hier zu gestalten. Links kommen Text, Bilder und Formen dazu.", Muted, 12)); return sp; }
        // die Auswahl beim Aufbau festhalten: ein Feld übernimmt sein Getipptes auch dann noch richtig, wenn schon das nächste Element gewählt ist
        var ids = sel.Select(x => x.Id).ToHashSet();
        void Set(string label, Action<VShape> a) => CardSelChange(d, ids, label, a);
        var s = sel[0]; var ed = VecEditors.GetValueOrDefault(CardKey);
        Control Named(Control c, string name) { AutomationProperties.SetName(c, name); return c; }
        Control Zahl(string name, string label, double value, string unit, double min, double max, Action<double> set, string fmt = "0.#") => BueroLabeled(label + (unit.Length > 0 ? " (" + unit + ")" : ""), Named(
            BueroBox(name, value.ToString(fmt, De), label, t => { if (double.TryParse(t.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var z) && z >= min && z <= max) set(z); else CardZahlFehler(label, min, max); }, false, 62).Also(b => b.HorizontalAlignment = HorizontalAlignment.Left), label));
        Control Farbe(string name, string label, string value, bool none, Action<string> set) => ed is null ? new Panel()
            : ed.ColorPicker(name, label, value, none, c => ProgramRun(CardKey, () => { if (c.Length > 0 && !KartenKit.IsHex(c)) throw new ArgumentException("Farbe bitte als #RRGGBB angeben."); set(c.ToUpperInvariant()); }));
        Button Um(string name, string label, bool on, string tip, Action a, string? icon = null)
        {
            var b = KrBtn(name, label, a, key: CardKey); if (icon is not null) b.Content = new PathIcon { Data = Geometry.Parse(icon), Width = 14, Height = 14, Foreground = Text };
            b.Width = 34; b.Height = 30; b.Padding = new Thickness(0); b.HorizontalContentAlignment = HorizontalAlignment.Center; b.VerticalContentAlignment = VerticalAlignment.Center;
            b.Margin = new Thickness(0, 0, 4, 4); b.Background = on ? Brush.Parse("#33C9A227") : Brushes.Transparent; b.BorderBrush = on ? Accent : PaneEdge; b.BorderThickness = new Thickness(1); b.Foreground = Text;
            ToolTip.SetTip(b, tip); AutomationProperties.SetName(b, tip + (on ? " (an)" : "")); return b;
        }
        sp.Children.Add(H(sel.Count > 1 ? $"{sel.Count} Elemente gewählt" : s.Kind switch { "text" => "Text", "image" => "Bild", _ => CardName(s) }, 13));

        if (sel.All(x => x.Kind == "text"))
        {
            if (sel.Count == 1)
                sp.Children.Add(Named(BueroBox("cards-t-text", s.Text, "Text – {Name}, {Datum}, {Ort}, {AntwortBis} werden eingesetzt", t => Set("Text", x => x.Text = t), true), "Text"));
            sp.Children.Add(new WrapPanel { Children = {
                Named(BueroCombo(CardKey, "cards-t-font", KartenKit.Schriften.Select(x => (x, x)), s.Font, f => Set("Schrift", x => x.Font = f), 150), "Schrift").Also(c => c.Margin = new Thickness(0, 0, 6, 4)),
                Named(BueroBox("cards-t-size", (s.FontSize / KartenKit.PtE).ToString("0.#", De), "Größe in pt", t => { if (double.TryParse(t.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var z) && z is >= 4 and <= 120) Set("Schriftgröße", x => x.FontSize = z * KartenKit.PtE); else CardZahlFehler("Schriftgröße", 4, 120); }, false, 56), "Schriftgröße in Punkt") } });
            sp.Children.Add(new WrapPanel { Children = {
                Um("cards-t-bold", "F", s.Bold, "Fett", () => Set("Fett", x => x.Bold = !s.Bold)).Also(b => b.FontWeight = FontWeight.Bold),
                Um("cards-t-italic", "K", s.Italic, "Kursiv", () => Set("Kursiv", x => x.Italic = !s.Italic)).Also(b => b.FontStyle = FontStyle.Italic),
                Um("cards-t-align-links", "", s.Anchor == "start", "Linksbündig", () => Set("Ausrichtung", x => x.Anchor = "start"), "M3,4H21V6H3ZM3,9H14V11H3ZM3,14H21V16H3ZM3,19H14V21H3Z"),
                Um("cards-t-align-mitte", "", s.Anchor == "middle", "Zentriert", () => Set("Ausrichtung", x => x.Anchor = "middle"), "M3,4H21V6H3ZM6,9H18V11H6ZM3,14H21V16H3ZM6,19H18V21H6Z"),
                Um("cards-t-align-rechts", "", s.Anchor == "end", "Rechtsbündig", () => Set("Ausrichtung", x => x.Anchor = "end"), "M3,4H21V6H3ZM10,9H21V11H10ZM3,14H21V16H3ZM10,19H21V21H10Z") } });
            sp.Children.Add(new WrapPanel { Children = { Farbe("cards-t-color", "Schriftfarbe", s.Fill, false, c => Set("Schriftfarbe", x => x.Fill = c)).Also(c => { c.Margin = new Thickness(0, 0, 10, 0); c.VerticalAlignment = VerticalAlignment.Bottom; }),
                Zahl("cards-t-line", "Zeilenabstand", VectorKit.LineOf(s), "", 0.8, 3, z => Set("Zeilenabstand", x => x.LineH = z), "0.##") } });
        }
        else if (sel.All(x => x.Kind is not ("text" or "image")))
        {
            var w = new WrapPanel();
            void Add(Control c) { c.Margin = new Thickness(0, 0, 6, 4); w.Children.Add(c); }
            if (s.Kind != "line") Add(Farbe("cards-s-fill", "Füllung", s.Fill, true, c => Set("Füllung", x => { if (x.Kind != "line") x.Fill = c; })));
            Add(Farbe("cards-s-stroke", "Linie", s.Stroke, s.Kind != "line", c => Set("Linienfarbe", x => { x.Stroke = c; if (c.Length > 0 && x.StrokeW <= 0) x.StrokeW = 5; })));
            sp.Children.Add(w);
            sp.Children.Add(Zahl("cards-s-strokew", "Linienstärke", s.StrokeW / 10, "mm", 0, 20, z => Set("Linienstärke", x => x.StrokeW = z * 10), "0.##"));
        }
        // Lage und Größe
        if (sel.Count == 1)
        {
            void Lage(Action<VShape> a) => Set("Lage", a);
            var g = new WrapPanel { Name = "cards-pos" };
            void Add(Control c) { c.Margin = new Thickness(0, 0, 8, 4); g.Children.Add(c); }
            Add(Zahl("cards-x", "Links", s.X / 10, "mm", -500, 500, z => Lage(x => x.X = z * 10)));
            Add(Zahl("cards-t-y", "Oben", s.Y / 10, "mm", -500, 500, z => Lage(x => x.Y = z * 10)));
            Add(Zahl("cards-w", "Breite", s.W / 10, "mm", 1, 600, z => Lage(x => { if (x.Kind == "text") x.W = z * 10; else VectorKit.Resize(x, x.X, x.Y, z * 10, x.Kind == "image" ? x.H * z * 10 / Math.Max(1, x.W) : x.H); })));
            if (s.Kind is not ("text" or "line")) Add(Zahl("cards-h", "Höhe", s.H / 10, "mm", 1, 600, z => Lage(x => VectorKit.Resize(x, x.X, x.Y, x.Kind == "image" ? x.W * z * 10 / Math.Max(1, x.H) : x.W, z * 10))));
            Add(Zahl("cards-rot", "Drehung", s.Rot, "°", -360, 360, z => Lage(x => x.Rot = z)));
            Add(Zahl("cards-opacity", "Deckkraft", s.Opacity * 100, "%", 5, 100, z => Set("Deckkraft", x => x.Opacity = z / 100), "0"));
            sp.Children.Add(g);
        }
        sp.Children.Add(new WrapPanel { Children = {
            KrBtn("cards-dup", "Duplizieren", () => ed?.Act("duplicate"), key: CardKey).Also(b => b.Margin = new Thickness(0, 0, 6, 4)),
            KrBtn("cards-t-del", "Löschen", () => ed?.Act("delete"), key: CardKey) } });
        return sp;
    }

    Control CardProperties(ProgramDocument d)
    {
        var k = CardOf(d); var page = CardPage(d); var s = k.Seite(page);
        var sp = new StackPanel { Name = "cards-props", Spacing = 6 };
        _cardInspector = null;
        if (CardView(d) == "karte")
        {
            _cardInspector = new Border { Child = CardInspector(d), Padding = new Thickness(0, 0, 0, 8), BorderBrush = PaneEdge, BorderThickness = new Thickness(0, 0, 0, 1) };
            sp.Children.Add(_cardInspector);

            // Seite
            sp.Children.Add(H("Seite: " + KartenKit.Seiten(k).First(x => x.Id == page).Name, 13));
            sp.Children.Add(BueroLabeled("Hintergrund dieser Seite (leer = wie die Karte)", BueroBox("cards-page-bg", s.Hintergrund, "#RRGGBB", v => { if (v.Trim().Length == 0 || KartenKit.IsHex(v)) { CardChange(d, "Seitenfarbe", x => x.Seite(page).Hintergrund = v.Trim().ToUpperInvariant()); UiThread.Post(() => { if (ProgramActive(CardKey) == d && CurrentView == CardKey) Show(CardKey); }); } else ProgramRun(CardKey, () => throw new FormatException("Farbe bitte als #RRGGBB angeben, z. B. #FDF6EC.")); })));
            sp.Children.Add(new WrapPanel { Children = {
                KrBtn("cards-img-add", s.Bild.Length > 0 ? "Hintergrundbild ersetzen …" : "Hintergrundbild …", () => _ = CardPickImage(d), key: CardKey).Also(b => b.Margin = new Thickness(0, 0, 6, 6)),
                s.Bild.Length > 0 ? KrBtn("cards-img-del", "Bild entfernen", () => CardChange(d, "Bild entfernt", x => x.Seite(page).Bild = ""), key: CardKey) : new Border() } });
            if (s.Bild.Length > 0) sp.Children.Add(BueroCombo(CardKey, "cards-img-mode", [("fuellen", "Ganze Seite (bis in den Beschnitt)"), ("oben", "Obere Hälfte"), ("mitte", "Eingepasst in der Mitte")], s.BildModus, v => CardChange(d, "Bildlage", x => x.Seite(page).BildModus = v), 220));
        }

        // Karte
        sp.Children.Add(H("Karte", 13));
        sp.Children.Add(BueroCombo(CardKey, "cards-format", KartenKit.Formate.Select(x => (x.Id, $"{x.Name} – {x.Hint}")), k.Format, v => { CardChange(d, "Format", x => KartenKit.FormatWechseln(x, v)); d.Data["page"] = "vorne"; CardSelect(d); }, 220));
        var sw = new WrapPanel();
        for (var i = 0; i < CardSwatches.Length; i++)
        {
            var c = CardSwatches[i];
            var b = new Button { Name = "cards-bg-" + i, Width = 24, Height = 24, Margin = new Thickness(0, 0, 4, 4), Background = Brush.Parse(c), BorderBrush = k.Hintergrund.Equals(c, StringComparison.OrdinalIgnoreCase) ? Accent : Brush.Parse("#88888888"), BorderThickness = new Thickness(2) };
            ToolTip.SetTip(b, "Grundfarbe " + c); AutomationProperties.SetName(b, "Grundfarbe " + c);
            b.Click += (_, _) => ProgramRun(CardKey, () => CardChange(d, "Grundfarbe", x => x.Hintergrund = c));
            sw.Children.Add(b);
        }
        sp.Children.Add(new TextBlock { Text = "Grundfarbe", Foreground = Muted, FontSize = 11 }); sp.Children.Add(sw);
        void Angabe(string label, Action<Karte> set) { CardChange(d, label, set); CardLive(d); }
        sp.Children.Add(BueroLabeled("Datum der Feier ({Datum})", BueroBox("cards-datum", k.Datum, "z. B. Samstag, 12.06.2027, 14 Uhr", v => Angabe("Datum", x => x.Datum = v))));
        sp.Children.Add(BueroLabeled("Ort ({Ort})", BueroBox("cards-ort", k.Ort, "z. B. Gemeindesaal Musterstadt", v => Angabe("Ort", x => x.Ort = v))));
        sp.Children.Add(BueroLabeled("Antwort bis ({AntwortBis})", BueroBox("cards-antwort", k.AntwortBis, "z. B. 01.05.2027", v => Angabe("Antwort bis", x => x.AntwortBis = v))));

        // Druck
        sp.Children.Add(H("Druck", 13));
        sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = {
            new TextBlock { Text = "Beschnitt (mm)", Foreground = Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center },
            BueroBox("cards-bleed", k.Beschnitt.ToString("0.#", CultureInfo.InvariantCulture), "üblich 3 mm", v => { if (double.TryParse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var z) && z is >= 0 and <= 10) Angabe("Beschnitt", x => x.Beschnitt = z); else CardZahlFehler("Beschnitt", 0, 10); }, false, 56) } });
        var marks = new CheckBox { Name = "cards-marks", Content = "Schnitt- und Falzmarken", IsChecked = k.Marken, Foreground = Text, FontSize = 12 };
        marks.IsCheckedChanged += (_, _) => { if ((marks.IsChecked == true) != k.Marken) ProgramRun(CardKey, () => CardChange(d, "Marken", x => x.Marken = marks.IsChecked == true)); };
        sp.Children.Add(marks);
        sp.Children.Add(H("Prüfung", 13));
        sp.Children.Add(_cardFindings = new Border { Child = BueroFindings("cards-findings", KartenKit.Pruefen(k), "Bereit zum Drucken.") });
        return sp;
    }
}
