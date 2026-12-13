using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Business.Gestalten;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0820b (Etappe 0.9.138 „Business &amp; Geld“, Freigabe 06.12.2026): Studio „Flyer &amp; Visitenkarten“ (STUDIO-PRINT-01) als Programm der Hülle.
/// Arbeitsweise wie in Satzprogrammen (Vorbild Affinity/Canva, Clean-Room): Seite in Endformat plus Beschnitt, Hilfslinien für Schnittkante und Sicherheitsabstand,
/// Raster, Vorder- und Rückseite, Druckprüfung vor der Ausgabe. Gezeichnet wird mit dem gemeinsamen Vektor-Editor (1 Einheit = 0,1 mm).
/// Fachkern: <see cref="DruckKit"/> (Formate, Beschnitt, Prüfung, Druck-PDF mit TrimBox/BleedBox, Schnittmarken, wahlweise einfache CMYK-Umrechnung).
/// Die KI setzt über die eine Kette Text in den Sicherheitsbereich (Vorschau → „Ja, behalten“ → ein Rückgängig-Schritt).</summary>
public partial class MainWindow
{
    public const string FlyKey = "flyer-programm";
    public const string FlyStudio = "STUDIO-PRINT-01";
    static readonly CultureInfo FlyDe = CultureInfo.GetCultureInfo("de-DE");

    readonly Dictionary<string, string> _flySide = [];

    private void InitFlyer() => RegisterProgram(FachTabs, FlySpec(), "flyer", "visitenkarte", "visitenkarten", "handzettel", "faltblatt", "druck", "drucksache", "druckdatei", "beschnitt", "schnittmarken", "din lang", "a5", "a6", "postkarte", "einladung", "cmyk");

    // ---------------- Zustand ----------------

    /// <summary>Gerade bearbeitete Seite („vorne“ oder „hinten“).</summary>
    public string FlySide(ProgramDocument d)
    {
        var s = _flySide.GetValueOrDefault(d.Id, "vorne");
        return s == "hinten" && !DruckKit.Rueckseite(d.Data) ? "vorne" : s;
    }
    public void FlySetSide(ProgramDocument d, string seite)
    {
        if (!DruckKit.Seiten.Contains(seite)) throw new ArgumentException("Seite ist „vorne“ oder „hinten“.");
        if (seite == "hinten" && !DruckKit.Rueckseite(d.Data)) throw new InvalidOperationException("Diese Drucksache hat keine Rückseite – rechts „Rückseite drucken“ einschalten.");
        _flySide[d.Id] = seite;
        VecState(d).Selected.Clear();
    }

    static void FlySave(ProgramDocument d, string seite, VDoc v, string label) => d.Edit(label, x => DruckKit.SetzeSeite(x, seite, v));

    public void FlyFormat(ProgramDocument d, string format, bool quer)
    {
        if (DruckKit.FormatVon(d.Data).Id == format && DruckKit.Quer(d.Data) == quer) return;
        d.Edit("Format: " + DruckKit.Formate.First(f => f.Id == format).Name, x => DruckKit.SetzeFormat(x, format, quer));
        var n = DruckKit.Pruefen(d.Data).Count(b => b.Stufe == "Fehler");
        _progMsg[FlyKey] = "Format gewechselt" + (n > 0 ? $" – {n} Fund(e) in der Druckprüfung rechts, Strg+Z holt das alte Format zurück." : ".");
    }

    public void FlyBleed(ProgramDocument d, double mm)
    {
        if (Math.Abs(DruckKit.Beschnitt(d.Data) - mm) < 0.001) return;
        d.Edit($"Beschnitt {mm.ToString("0.#", FlyDe)} mm", x => DruckKit.SetzeBeschnitt(x, mm));
    }

    public void FlySafe(ProgramDocument d, double mm)
    {
        if (Math.Abs(DruckKit.Sicher(d.Data) - mm) < 0.001) return;
        d.Edit($"Sicherheitsabstand {mm.ToString("0.#", FlyDe)} mm", x => DruckKit.SetzeSicher(x, mm));
    }

    public void FlyToggle(ProgramDocument d, string feld, bool an)
    {
        if (feld is not ("rueckseite" or "cmyk" or "schnittmarken")) throw new ArgumentException("Unbekannte Einstellung.");
        if ((d.Data[feld]?.GetValue<bool>() ?? false) == an && d.Data[feld] is not null) return;
        d.Edit(feld switch { "rueckseite" => an ? "Mit Rückseite" : "Ohne Rückseite", "cmyk" => an ? "Farben als CMYK" : "Farben als RGB", _ => an ? "Mit Schnittmarken" : "Ohne Schnittmarken" }, x => x[feld] = an);
        if (feld == "rueckseite" && !an) _flySide[d.Id] = "vorne";
    }

    /// <summary>Text in den Sicherheitsbereich setzen (Überschrift, Text, Kontakt unten) – ein Rückgängig-Schritt.</summary>
    public List<string> FlyText(ProgramDocument d, string seite, string titel, string text, string kontakt)
    {
        if ((titel + text + kontakt).Trim().Length == 0) throw new ArgumentException("Schreib zuerst einen Text.");
        List<string> ids = [];
        d.Edit("Text eingesetzt", x => ids = DruckKit.TextEinsetzen(x, seite, titel, text, kontakt));
        var st = VecState(d); st.Selected.Clear(); st.Selected.UnionWith(ids); st.Tool = "select";
        return ids;
    }

    /// <summary>Logo (Vektor) in den Sicherheitsbereich einsetzen – oben mittig, höchstens halb so breit wie die Seite. Bleibt bearbeitbar.</summary>
    public List<string> FlyLogo(ProgramDocument d, VDoc logo, string name)
    {
        if (logo.Shapes.Count == 0) throw new InvalidOperationException("Das Logo ist noch leer.");
        var seite = FlySide(d); List<string> ids = [];
        d.Edit("Logo eingesetzt", x =>
        {
            var v = DruckKit.Seite(x, seite); var sb = DruckKit.Sicherheit(x);
            var maxW = sb.W * 0.5; var maxH = sb.H * 0.35;
            ids = VectorKit.Place(v, logo, sb.X + sb.W / 2, sb.Y + maxH / 2, maxW, maxH);
            DruckKit.SetzeSeite(x, seite, v);
        });
        var st = VecState(d); st.Selected.Clear(); st.Selected.UnionWith(ids); st.Tool = "select";
        _progMsg[FlyKey] = $"Logo „{name}“ eingesetzt – als Vektor, bleibt im Druck scharf.";
        return ids;
    }

    /// <summary>Logos aus „Logos &amp; Marken“, die gerade offen sind (Name, Vektor).</summary>
    public List<(string Name, VDoc Logo)> FlyOpenLogos() =>
        [.. ProgramDocs(LogoKey).Select(l => (l.Text("name") is { Length: > 0 } n ? n : l.Title, LogoVec(l))).Where(t => t.Item2.Shapes.Count > 0)];

    public void FlyLogoFile(ProgramDocument d, string file)
    {
        if (!KreativSafe.LocalFile(file, KreativSafe.MaxImageBytes)) throw new InvalidOperationException("Wähle eine SVG-Datei auf diesem Rechner.");
        if (!Path.GetExtension(file).Equals(".svg", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Ein Logo setzt Trendo als Vektor ein – bitte eine SVG-Datei wählen (aus „Logos & Marken“: Export „Logo (.svg)“). Bilder gehen über „Bild einsetzen“.");
        var (v, skipped) = VectorKit.FromSvg(File.ReadAllText(file));
        FlyLogo(d, v, Path.GetFileNameWithoutExtension(file));
        if (skipped > 0) _progMsg[FlyKey] += $" {skipped} Teil(e) der SVG kannte Trendo nicht und hat sie ausgelassen.";
    }

    // ---------------- Ausgabe ----------------

    /// <summary>PNG einer Seite im Endformat (ohne Beschnitt) mit 300 dpi – zum Ansehen, Teilen oder für Online-Druckereien, die Bilder annehmen.</summary>
    public static byte[] FlyPng(JsonObject data, string seite, int dpi = 300)
    {
        var v = DruckKit.Seite(data, seite); var s = DruckKit.Schnitt(data);
        var crop = new VDoc { W = s.W, H = s.H, Background = v.Background, Shapes = [.. v.Shapes.Select(x => { var c = x.Clone(); c.X -= s.X; c.Y -= s.Y; return c; })] };
        var (b, h) = DruckKit.Endformat(data);
        return VectorRender.Png(crop, (int)Math.Round(b / 25.4 * dpi), null, (int)Math.Round(h / 25.4 * dpi));
    }

    static string FlyBackFile(string f) => Path.Combine(Path.GetDirectoryName(f)!, Path.GetFileNameWithoutExtension(f) + " – Rückseite.png");

    static string FlyWritePng(ProgramDocument d, string f)
    {
        AtomicFile.WriteAllBytes(f, FlyPng(d.Data, "vorne"));
        if (DruckKit.Rueckseite(d.Data)) AtomicFile.WriteAllBytes(FlyBackFile(f), FlyPng(d.Data, "hinten"));
        return f;
    }

    static string FlyTitle(ProgramDocument d) => d.Title is { Length: > 0 } t && t != "Unbenannt" ? t : DruckKit.FormatVon(d.Data).Name;

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Text für die Drucksache“: Überschrift, Text und Kontaktzeile in den Sicherheitsbereich der gewählten Seite. Format, Beschnitt und Farben bleiben gesperrt.</summary>
    ProgramKiAction FlyKiText => new(new AssistAction("druck.text", "Text auf Flyer oder Visitenkarte setzen (titel = Überschrift oder Name, text = Haupttext, kontakt = eine Kontaktzeile)",
        ["flyer", "visitenkarte", "text", "überschrift", "werbung", "einladung", "schreib", "mach", "entwurf", "kontakt", "seite"],
        [new AssistParam("titel", "Überschrift oder Name", Words: ["titel", "überschrift", "name"]), new AssistParam("text", "Haupttext (kurz)", Max: 1200, Multiline: true, Required: false),
         new AssistParam("kontakt", "Kontaktzeile (Telefon, E-Mail, Adresse)", Required: false, Words: ["kontakt", "telefon", "adresse"]),
         new AssistParam("seite", "vorne oder hinten", Default: "vorne", Required: false, Words: ["seite", "rückseite"])]),
        (d, a) =>
        {
            var titel = (a.GetValueOrDefault("titel") ?? "").Trim(); var text = (a.GetValueOrDefault("text") ?? "").Replace("\\n", "\n").Trim(); var kontakt = (a.GetValueOrDefault("kontakt") ?? "").Trim();
            if (titel.Length == 0 && text.Length == 0) throw new InvalidOperationException("Die KI hat keinen Text geliefert. Nichts übernommen.");
            if (titel.Length > 120) titel = titel[..120]; if (text.Length > 1200) text = text[..1200]; if (kontakt.Length > 200) kontakt = kontakt[..200];
            var seite = (a.GetValueOrDefault("seite") ?? "").Trim().ToLowerInvariant() is "hinten" or "rückseite" && DruckKit.Rueckseite(d.Data) ? "hinten" : "vorne";
            List<string> ids = [];
            d.Edit("KI: Text auf der " + DruckKit.SeitenName(seite), x => ids = DruckKit.TextEinsetzen(x, seite, titel, text, kontakt));
            _flySide[d.Id] = seite;
            var fehler = DruckKit.Pruefen(d.Data).Where(b => b.Stufe == "Fehler" && ids.Contains(b.Form)).ToList();
            _progMsg[FlyKey] = $"KI: Text auf der {DruckKit.SeitenName(seite)} im Sicherheitsbereich" + (fehler.Count > 0 ? $" – ⚠ {fehler[0].Text}" : ".");
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt der Text auf die Seite – ein Rückgängig-Schritt nimmt ihn wieder heraus. Format, Beschnitt und Farben bleiben, wie du sie eingestellt hast." };

    // ---------------- Programm ----------------

    ProgramSpec FlySpec() => new(FlyKey, FlyStudio, "Flyer & Visitenkarten")
    {
        Sentence = "Visitenkarten, Flyer und Karten druckfertig gestalten: Endformat mit Beschnitt, Sicherheitsabstand und Raster, Vorder- und Rückseite, Logo als Vektor – Druckprüfung und Druck-PDF mit Schnittmarken.",
        Folder = "Drucksachen",
        FillHeight = true,
        Templates =
        [
            new("leer", "Leere Visitenkarte", "85 × 55 mm, Vorder- und Rückseite, 3 mm Beschnitt", DruckKit.Neu),
            new("visitenkarte", "Beispiel: Visitenkarte", "Name, Beruf und Kontakt, farbige Rückseite", DruckKit.BeispielVisitenkarte),
            new("flyer-a5", "Beispiel: Flyer A5", "Einladung zum Stadtteilfest, einseitig", DruckKit.BeispielFlyer),
            new("din-lang", "Leerer Flyer DIN lang", "99 × 210 mm, Hochformat", () => DruckKit.Neu("din-lang")),
            new("a6-quer", "Leere Postkarte A6 quer", "148 × 105 mm, Vorder- und Rückseite", () => DruckKit.Neu("a6", true)),
        ],
        Tools = VecTools(FlyKey),
        Ribbon =
        [
            ("Seite", [
                new ProgramCmd("fly-front", "Vorderseite", d => FlySetSide(d, "vorne"), Tip: "Vorderseite bearbeiten") { NoKi = true },
                new ProgramCmd("fly-back", "Rückseite", d => FlySetSide(d, "hinten"), Tip: "Rückseite bearbeiten") { NoKi = true },
                new ProgramCmd("fly-rotate", "Hoch/Quer drehen", d => FlyFormat(d, DruckKit.FormatVon(d.Data).Id, !DruckKit.Quer(d.Data)), Tip: "Zwischen Hoch- und Querformat wechseln", Level: 1) { NoKi = true },
            ]),
            ("Einsetzen", [
                new ProgramCmd("fly-text", "Text einsetzen", d => FlyText(d, FlySide(d), "Überschrift", "Hier steht dein Text.", ""), Primary: true, Tip: "Überschrift und Text in den Sicherheitsbereich – danach doppelt klicken und überschreiben") { NoKi = true },
                new ProgramCmd("fly-logo", "Logo einsetzen …", d => FlyPickLogo(d), Tip: "Logo aus „Logos & Marken“ (offen) oder als SVG-Datei – bleibt Vektor") { NoKi = true },
                new ProgramCmd("fly-image", "Bild einsetzen …", d => VecEditors.GetValueOrDefault(FlyKey)?.PickImport?.Invoke(), Tip: "Foto (PNG, JPEG) oder SVG – für den Druck mindestens 300 dpi") { NoKi = true },
            ]),
            ("Prüfen", [
                new ProgramCmd("fly-check", "Druckprüfung", d => FlyCheckMessage(d), Tip: "Sicherheitsabstand, Beschnitt, Bildauflösung, Schriftgröße") { NoKi = true },
            ]),
        ],
        Exports =
        [
            new("pdf", "Druck-PDF mit Beschnitt (.pdf)", ".pdf", (d, f) => { AtomicFile.WriteAllBytes(f, DruckKit.Pdf(d.Data, FlyTitle(d))); return f; }),
            new("png", "Bild 300 dpi im Endformat (.png)", ".png", FlyWritePng) { Targets = (d, f) => DruckKit.Rueckseite(d.Data) ? [f, FlyBackFile(f)] : [f] },
            new("svg", "Vorderseite als SVG (.svg)", ".svg", (d, f) => { AtomicFile.WriteAllText(f, VectorKit.ToSvg(DruckKit.Seite(d.Data, "vorne"))); return f; }),
        ],
        PrimaryExport = "pdf",
        SimpleExports = 2,
        GroupLevels = new() { ["Prüfen"] = 1 },
        KiActions = [FlyKiText],
        KiLocked = ["format", "quer", "beschnitt", "sicher", "cmyk", "schnittmarken", "rueckseite"],
        KiCheck = DruckKit.KiCheck,
        KiHint = "Text für die Drucksache schreibst du mit „druck.text“: titel (Überschrift oder Name, kurz), text (zwei bis vier kurze Sätze), kontakt (eine Zeile mit Telefon, E-Mail oder Adresse, nur wenn im Auftrag genannt), seite (vorne oder hinten). "
               + "Keine erfundenen Telefonnummern, Adressen oder Preise – fehlt etwas, lass das Feld leer. Format, Beschnitt, Sicherheitsabstand und Farbeinstellungen ändert nur die Person. Je Auftrag genau diese eine Aktion und sonst nichts – kein „dokument.setzen“ davor oder danach, die Aktion setzt alles selbst.",
        FirstStep = new("Text einsetzen", "Setz Überschrift und Text in den Sicherheitsbereich – oder zieh ein Bild oder Logo (SVG) auf die Seite. Format und Beschnitt stehen rechts.",
            d => FlyText(d, FlySide(d), "Überschrift", "Hier steht dein Text.", ""), d => DruckKit.Seiten.All(s => DruckKit.Seite(d.Data, s).Shapes.Count == 0)),
        Workspace = FlyWorkspace,
        Properties = FlyProperties,
        Status = d =>
        {
            var (b, h) = DruckKit.Endformat(d.Data); var be = DruckKit.Beschnitt(d.Data);
            var bef = DruckKit.Pruefen(d.Data); var f = bef.Count(x => x.Stufe == "Fehler");
            return $"{DruckKit.SeitenName(FlySide(d))} · Endformat {b.ToString("0.#", FlyDe)} × {h.ToString("0.#", FlyDe)} mm · Datenformat mit Beschnitt {(b + 2 * be).ToString("0.#", FlyDe)} × {(h + 2 * be).ToString("0.#", FlyDe)} mm · "
                + (DruckKit.Cmyk(d.Data) ? "CMYK (einfach)" : "RGB") + " · " + (f == 0 ? "Druckprüfung ohne Fehler" : $"Druckprüfung: {f} Fehler");
        },
        Help = "Die Seite zeigt das Datenformat: Endformat plus Beschnitt rundherum. Die rote Linie ist die Schnittkante – dort schneidet die Druckerei. Alles, was bis an den Rand reichen soll (Hintergrund, Bilder), "
             + "ziehst du bis an den äußeren Rand, also in den Beschnitt. Wichtiges (Text, Logo) bleibt innerhalb der grünen gestrichelten Linie, dem Sicherheitsabstand – Schneiden ist nie ganz genau. "
             + "Links ein Werkzeug wählen und auf der Seite ziehen; Text mit Doppelklick bearbeiten; Bilder und SVG einfach auf die Seite ziehen. Für den Druck brauchen Fotos 300 dpi in der gedruckten Größe – die Druckprüfung rechnet das nach. "
             + "Das Druck-PDF enthält Beschnitt, Endformat (TrimBox) und auf Wunsch Schnittmarken; jede Seite ist eine PDF-Seite. Übliche Vorgaben deutscher Druckereien: 2 bis 3 mm Beschnitt, 3 mm Sicherheitsabstand, 300 dpi – prüf die Angaben deiner Druckerei. "
             + DruckKit.CmykHinweis,
    };

    void FlyPickLogo(ProgramDocument d)
    {
        var open = FlyOpenLogos();
        if (open.Count == 1) { FlyLogo(d, open[0].Logo, open[0].Name); return; }
        if (open.Count > 1) { _progMsg[FlyKey] = "Mehrere Logos sind offen – rechts unter „Logo“ das passende wählen."; ProgramShowProperties(FlyKey); return; }
        _ = ProgramPickThen(FlyKey, "fly-logo-file", "Logo als SVG wählen", ["svg"], false, files => FlyLogoFile(d, files[0]));
    }

    void FlyCheckMessage(ProgramDocument d)
    {
        var b = DruckKit.Pruefen(d.Data);
        var f = b.Where(x => x.Stufe == "Fehler").ToList(); var h = b.Count - f.Count;
        _progMsg[FlyKey] = f.Count == 0 ? (h == 0 ? "Druckprüfung: alles in Ordnung." : $"Druckprüfung: keine Fehler, {h} Hinweis(e) rechts.") : $"Druckprüfung: {f.Count} Fehler – {f[0].Text}";
    }

    // ---------------- Arbeitsfläche ----------------

    Control FlyWorkspace(ProgramDocument d)
    {
        var seite = FlySide(d);
        var v = DruckKit.Seite(d.Data, seite);
        var cut = DruckKit.Schnitt(d.Data); var safe = DruckKit.Sicherheit(d.Data);
        var st = VecState(d);
        if (st.Grid != 10 && st.Grid != 20 && st.Grid != 50) st.Grid = 10;
        var ed = VecEditor(FlyKey, d, v, (nv, label) => FlySave(d, seite, nv, label), prefix: "fly-vec", aktuell: () => DruckKit.Seite(d.Data, seite),
            guides: [(new Rect(cut.X, cut.Y, cut.W, cut.H), "#DC2626", false), (new Rect(safe.X, safe.Y, safe.W, safe.H), "#16A34A", true)]);

        var bar = new WrapPanel { Name = "fly-sides", Margin = new Thickness(0, 0, 0, 6) };
        foreach (var s in DruckKit.AktiveSeiten(d.Data))
        {
            var on = s == seite; var ss = s;
            var b = new Button { Name = "fly-side-" + s, Content = DruckKit.SeitenName(s), Padding = new Thickness(14, 5), Margin = new Thickness(0, 0, 6, 0),
                Background = on ? Brush.Parse("#3AD4A017") : Brush.Parse("#151A22"), BorderBrush = on ? Accent : Brush.Parse("#22FFFFFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14) };
            AutomationProperties.SetName(b, DruckKit.SeitenName(s) + (on ? " (gewählt)" : ""));
            b.Click += (_, _) => ProgramRun(FlyKey, () => FlySetSide(d, ss));
            bar.Children.Add(b);
        }
        var (eb, eh) = DruckKit.Endformat(d.Data);
        bar.Children.Add(new TextBlock { Name = "fly-legend", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0), Foreground = Muted, FontSize = 11.5, TextWrapping = TextWrapping.Wrap,
            Text = $"{eb.ToString("0.#", FlyDe)} × {eh.ToString("0.#", FlyDe)} mm · rote Linie: Schnittkante · grün gestrichelt: Sicherheitsabstand {DruckKit.Sicher(d.Data).ToString("0.#", FlyDe)} mm · außen: {DruckKit.Beschnitt(d.Data).ToString("0.#", FlyDe)} mm Beschnitt" });
        DockPanel.SetDock(bar, Avalonia.Controls.Dock.Top);
        return new DockPanel { Name = "fly-work", Margin = new Thickness(4, 0, 6, 4), Children = { bar, ed } };
    }

    Control FlyProperties(ProgramDocument d)
    {
        var sp = new StackPanel { Name = "fly-props", Spacing = 6 };
        Control Labeled(string label, Control c) { AutomationProperties.SetName(c, label); return new StackPanel { Spacing = 2, Children = { new TextBlock { Text = label, Foreground = Muted, FontSize = 11 }, c } }; }

        sp.Children.Add(H("Format", 13));
        var fmt = new ComboBox { Name = "fly-format", HorizontalAlignment = HorizontalAlignment.Stretch, ItemsSource = DruckKit.Formate.Select(f => f.Name).ToList(), SelectedIndex = DruckKit.Formate.ToList().FindIndex(f => f.Id == DruckKit.FormatVon(d.Data).Id) };
        fmt.SelectionChanged += (_, _) => { if (fmt.SelectedIndex >= 0) ProgramRun(FlyKey, () => FlyFormat(d, DruckKit.Formate[fmt.SelectedIndex].Id, DruckKit.Quer(d.Data))); };
        sp.Children.Add(Labeled("Endformat", fmt));
        CheckBox Toggle(string name, string label, bool on, Action<bool> set) { var c = new CheckBox { Name = name, Content = label, IsChecked = on, FontSize = 12 }; c.Click += (_, _) => ProgramRun(FlyKey, () => set(c.IsChecked == true)); return c; }
        sp.Children.Add(Toggle("fly-quer", "Querformat", DruckKit.Quer(d.Data), on => FlyFormat(d, DruckKit.FormatVon(d.Data).Id, on)));
        sp.Children.Add(Toggle("fly-rueckseite", "Rückseite drucken", DruckKit.Rueckseite(d.Data), on => FlyToggle(d, "rueckseite", on)));

        TextBox Mm(string name, double value, Action<double> set)
        {
            var shown = value.ToString("0.#", FlyDe);
            var t = new TextBox { Name = name, Text = shown, Width = 70, HorizontalAlignment = HorizontalAlignment.Left };
            void Commit()
            {
                var now = (t.Text ?? "").Trim(); if (now == shown) return;
                if (!double.TryParse(now.Replace('.', ','), NumberStyles.Float, FlyDe, out var mm)) { _progMsg[FlyKey] = "Bitte eine Zahl in Millimetern eintragen, z. B. 3."; Show(FlyKey); return; }
                shown = now; ProgramRun(FlyKey, () => set(mm));
            }
            t.LostFocus += (_, _) => Commit(); OnEnter(t, Commit);
            return t;
        }
        var row = new WrapPanel();
        row.Children.Add(new Border { Margin = new Thickness(0, 0, 14, 0), Child = Labeled("Beschnitt (mm)", Mm("fly-beschnitt", DruckKit.Beschnitt(d.Data), mm => FlyBleed(d, mm))) });
        row.Children.Add(Labeled("Sicherheitsabstand (mm)", Mm("fly-sicher", DruckKit.Sicher(d.Data), mm => FlySafe(d, mm))));
        sp.Children.Add(row);
        sp.Children.Add(Toggle("fly-marken", "Schnittmarken im PDF", DruckKit.Schnittmarken(d.Data), on => FlyToggle(d, "schnittmarken", on)));

        var st = VecState(d);
        var grid = new ComboBox { Name = "fly-raster", ItemsSource = new[] { "Raster 1 mm", "Raster 2 mm", "Raster 5 mm" }, SelectedIndex = st.Grid switch { 20 => 1, 50 => 2, _ => 0 } };
        grid.SelectionChanged += (_, _) => { st.Grid = grid.SelectedIndex switch { 1 => 20, 2 => 50, _ => 10 }; st.ShowGrid = true; Show(FlyKey); };
        sp.Children.Add(Labeled("Raster und Einrasten", grid));

        // Logo
        sp.Children.Add(H("Logo", 13));
        var logos = FlyOpenLogos();
        if (logos.Count == 0) sp.Children.Add(P("Kein Logo offen. Öffne es in „Logos & Marken“ oder wähle eine SVG-Datei.", Muted, 11));
        for (var i = 0; i < logos.Count; i++)
        {
            var (name, logo) = logos[i];
            var b = new Button { Name = "fly-logo-" + i, Content = "„" + name + "“ einsetzen", Padding = new Thickness(10, 4) };
            b.Click += (_, _) => ProgramRun(FlyKey, () => FlyLogo(d, logo, name));
            sp.Children.Add(b);
        }
        var file = new Button { Name = "fly-logo-datei", Content = "Logo-Datei (SVG) …", Padding = new Thickness(10, 4) };
        file.Click += (_, _) => _ = ProgramPickThen(FlyKey, "fly-logo-file", "Logo als SVG wählen", ["svg"], false, files => FlyLogoFile(d, files[0]));
        sp.Children.Add(file);

        // Druckprüfung
        sp.Children.Add(H("Druckprüfung", 13));
        var befunde = DruckKit.Pruefen(d.Data);
        var list = new StackPanel { Name = "fly-befunde", Spacing = 3 };
        if (befunde.Count == 0) list.Children.Add(new TextBlock { Name = "fly-befund-ok", Text = "Alles in Ordnung – bereit für den Druck.", Foreground = K4Good, FontSize = 11.5, TextWrapping = TextWrapping.Wrap });
        for (var i = 0; i < befunde.Count && i < 30; i++)
        {
            var b = befunde[i];
            var t = new TextBlock { Name = "fly-befund-" + i, Text = $"{(b.Stufe == "Fehler" ? "Fehler" : "Hinweis")} ({DruckKit.SeitenName(b.Seite)}): {b.Text}", Foreground = b.Stufe == "Fehler" ? K4Bad : K4Warn, FontSize = 11.5, TextWrapping = TextWrapping.Wrap };
            if (b.Form.Length > 0)
            {
                var bb = b; var btn = new Button { Name = "fly-befund-zeigen-" + i, Content = t, Padding = new Thickness(4, 2), Background = Brushes.Transparent, HorizontalContentAlignment = HorizontalAlignment.Left };
                ToolTip.SetTip(btn, "Form auswählen");
                btn.Click += (_, _) => ProgramRun(FlyKey, () => { if (bb.Seite != FlySide(d)) FlySetSide(d, bb.Seite); var s2 = VecState(d); s2.Selected.Clear(); s2.Selected.Add(bb.Form); s2.Tool = "select"; });
                list.Children.Add(btn);
            }
            else list.Children.Add(t);
        }
        sp.Children.Add(list);

        // Farbe
        sp.Children.Add(H("Farben im PDF", 13));
        sp.Children.Add(Toggle("fly-cmyk", "Farben in CMYK umrechnen (einfach, ohne Profil)", DruckKit.Cmyk(d.Data), on => FlyToggle(d, "cmyk", on)));
        sp.Children.Add(new TextBlock { Name = "fly-cmyk-hinweis", Text = DruckKit.CmykHinweis, Foreground = Muted, FontSize = 10.5, TextWrapping = TextWrapping.Wrap });
        return sp;
    }
}
