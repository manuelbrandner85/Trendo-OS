using System.Diagnostics;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>Etappe „Kreativ &amp; KI“ Teil 1 (T-0610, freigegeben 09.11.2026): Texte zusammenfassen, Logos &amp; Marken, Podcast aufnehmen, Comics &amp; Storyboards.
/// Alles läuft ohne Internet; Claude kann über die Studio-Leiste ausführlicher helfen.</summary>
public partial class MainWindow
{
    const string SumKey = "zusammenfassen-programm", LogoKey = "logo-programm", PodcKey = "podcast-programm", ComicKey = "comic-programm";

    const string SumSample = "Der Gemeinderat hat am Montag den neuen Radweg beschlossen. Er verbindet den Bahnhof mit dem Schulzentrum und ist vier Kilometer lang. " +
        "Die Kosten liegen bei 1,2 Millionen Euro, das Land übernimmt die Hälfte. Bauen will die Gemeinde ab dem Frühjahr. Während der Bauzeit wird die Hauptstraße abschnittsweise gesperrt. " +
        "Anwohner können ihre Fragen bei einer Bürgerversammlung im März stellen. Der Radweg soll vor allem Schülern einen sicheren Weg ermöglichen. " +
        "Bisher fahren viele Kinder auf der stark befahrenen Hauptstraße. Die Fertigstellung ist für den Herbst geplant.";

    /// <summary>Text aus Dokumentdaten, auch wenn eine fremde Datei dort eine Zahl oder ein Objekt hat.</summary>
    static string Js(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    private void InitKreativStudios() { InitSummary(); InitLogo(); InitPodcast(); InitComic(); }

    /// <summary>Gemeinsames Textfeld: übernimmt Getipptes nach einer Sekunde Pause, beim Verlassen und beim Schließen.</summary>
    TextBox KrBox(ProgramDocument d, string key, string name, string label, bool multi = false, Action<string>? live = null)
    {
        var t = new TextBox { Name = name, Text = d.Text(key), PlaceholderText = label, AcceptsReturn = multi, TextWrapping = multi ? TextWrapping.Wrap : TextWrapping.NoWrap, MinHeight = multi ? 90 : 0, VerticalContentAlignment = multi ? VerticalAlignment.Top : VerticalAlignment.Center };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        // nur Getipptes übernehmen: Nach einem Befehl (z. B. „Neues Kapitel“) darf das alte Feld beim Neuzeichnen den neuen Stand nicht überschreiben
        var shown = d.Text(key); // was das Feld beim Aufbau zeigte
        void Commit()
        {
            timer.Stop();
            var now = t.Text ?? "";
            if (now != shown && now != d.Text(key)) { d.Set(key, now, label); shown = now; }
        }
        timer.Tick += (_, _) => Commit();
        t.TextChanged += (_, _) => { live?.Invoke(t.Text ?? ""); timer.Stop(); if ((t.Text ?? "") != shown) timer.Start(); };
        t.LostFocus += (_, _) => Commit();
        t.DetachedFromVisualTree += (_, _) => Commit();
        return t;
    }

    static Border KrCard(Control child, string? name = null) => new()
    {
        Name = name, Padding = new Thickness(16, 14), CornerRadius = new CornerRadius(10), Child = child,
        Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative), GradientStops = { new GradientStop(Color.Parse("#1F2A3D"), 0), new GradientStop(Color.Parse("#151D2B"), 1) } },
        BorderBrush = Brush.Parse("#33D4A017"), BorderThickness = new Thickness(1), BoxShadow = BoxShadows.Parse("0 6 18 0 #55000000"),
    };

    Button KrBtn(string name, string label, Action click, bool primary = false, string key = "")
    {
        var b = new Button { Name = name, Content = label, Padding = new Thickness(12, 6) };
        if (primary) b.Classes.Add("accent");
        b.Click += (_, _) => ProgramRun(key, click);
        return b;
    }

    // ---------------- Texte zusammenfassen ----------------

    static JsonObject SumDoc(string title, string text) => new() { ["title"] = title, ["text"] = text, ["length"] = "mittel" };
    static SummaryKit.Summary SumOf(ProgramDocument d) => SummaryKit.Summarize(d.Text("text"), SummaryKit.CountFor(d.Text("length")));

    private void InitSummary() => RegisterProgram(FachTabs, new ProgramSpec(SumKey, "STUDIO-SUMMARY-01", "Texte zusammenfassen")
    {
        Sentence = "Lange Texte, Protokolle und Artikel auf das Wichtigste bringen – ohne Internet, mit Stichwörtern und Lesezeit.",
        Folder = "Zusammenfassungen",
        ScrollWorkspace = true,
        Templates =
        [
            new("leer", "Leerer Text", "Text einfügen und zusammenfassen", () => SumDoc("", "")),
            new("beispiel", "Beispiel: Zeitungsmeldung", "Eine kurze Meldung zum Ausprobieren", () => SumDoc("Neuer Radweg", SumSample)),
        ],
        Ribbon =
        [
            ("Länge", [
                new ProgramCmd("sum-kurz", "Kurz (3 Sätze)", d => d.Set("length", "kurz", "Länge kurz")),
                new ProgramCmd("sum-mittel", "Mittel (5 Sätze)", d => d.Set("length", "mittel", "Länge mittel"), Primary: true),
                new ProgramCmd("sum-lang", "Lang (8 Sätze)", d => d.Set("length", "lang", "Länge lang")),
            ]),
            ("Claude", [
                new ProgramCmd("sum-claude", "Mit Claude ausführlicher", d => _ = ClaudeFromStudioBar("STUDIO-SUMMARY-01", "Fasse diesen Text auf Deutsch in einfachen Worten zusammen, mit den wichtigsten Punkten als Liste:\n\n" + d.Text("text"), null), Tip: "Nutzt deinen Claude-Zugang. Ohne Anmeldung bleibt es bei der eingebauten Zusammenfassung."),
            ]),
        ],
        Exports =
        [
            new("md", "Zusammenfassung (.md)", ".md", (d, f) => { File.WriteAllText(f, SummaryKit.Markdown(d.Text("title"), SumOf(d))); return f; }),
            new("txt", "Nur Kernsätze (.txt)", ".txt", (d, f) => { File.WriteAllText(f, string.Join("\n", SumOf(d).Sentences)); return f; }),
        ],
        Workspace = SumWorkspace,
        Status = d => { var s = SumOf(d); return $"{s.Words} Wörter · etwa {s.ReadMinutes} min Lesezeit · {s.Sentences.Count} Kernsätze"; },
        Help = "Text links einfügen. Rechts stehen sofort die wichtigsten Sätze in der ursprünglichen Reihenfolge. Oben wählst du die Länge. Für eine frei formulierte Fassung „Mit Claude ausführlicher“ nehmen.",
    }, "zusammenfassen", "zusammenfassung", "kurzfassung", "tldr", "protokoll kürzen", "text kürzen", "kernaussagen", "stichwörter");

    Control SumWorkspace(ProgramDocument d)
    {
        var result = new StackPanel { Name = "sum-result", Spacing = 8 };
        void Render(string text)
        {
            result.Children.Clear();
            var s = SummaryKit.Summarize(text, SummaryKit.CountFor(d.Text("length")));
            result.Children.Add(H("Das Wichtigste", 15));
            if (s.Sentences.Count == 0) { result.Children.Add(P("Noch kein Text. Füge links einen Text ein.", Muted, 12)); return; }
            foreach (var x in s.Sentences)
                result.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("18,*"), Children = { new TextBlock { Text = "•", Foreground = Accent, FontSize = 14 }, Pos(P(x, Text, 13), 1) } });
            var chips = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            foreach (var k in s.Keywords)
                chips.Children.Add(new Border { Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(9, 3), CornerRadius = new CornerRadius(12), Background = Brush.Parse("#2A3A55"), Child = new TextBlock { Text = k, Foreground = Text, FontSize = 12 } });
            result.Children.Add(P("Stichwörter", Muted, 11)); result.Children.Add(chips);
            result.Children.Add(P($"{s.Words} Wörter · etwa {s.ReadMinutes} Minuten Lesezeit", Muted, 11));
        }
        var title = KrBox(d, "title", "sum-title", "Überschrift (optional)");
        var box = KrBox(d, "text", "sum-text", "Text hier einfügen …", true, Render);
        box.MinHeight = 380;
        Render(d.Text("text"));
        var left = new StackPanel { Spacing = 8, Children = { title, box } };
        return new Grid { ColumnDefinitions = new ColumnDefinitions("*,14,*"), Margin = new Thickness(4, 0, 10, 4), Children = { left, Pos(KrCard(result, "sum-card"), 2) } };
    }

    // ---------------- Logos & Marken ----------------

    static JsonObject LogoDoc(string name, string tag, string primary, string accent, string layout) => new() { ["name"] = name, ["tagline"] = tag, ["primary"] = primary, ["accent"] = accent, ["layout"] = layout, ["font"] = LogoKit.Fonts[0] };
    static LogoKit.Spec LogoSpec(ProgramDocument d) => new(d.Text("name"), d.Text("tagline"), LogoKit.IsHex(d.Text("primary")) ? d.Text("primary") : "#1E3A8A", LogoKit.IsHex(d.Text("accent")) ? d.Text("accent") : "#D4A017", d.Text("layout"), d.Text("font"));

    private void InitLogo() => RegisterProgram(FachTabs, new ProgramSpec(LogoKey, "STUDIO-LOGO-01", "Logos & Marken")
    {
        Sentence = "Logo, Farben und Schrift für deine Marke – als SVG für Druck und Web, mit Kontrastprüfung.",
        Folder = "Logos",
        // T-0686 (V-02): Name und Farben stehen in den Eigenschaften, die „Einfach“ einklappt – der erste Schritt holt sie
        FirstStep = new("Namen eingeben", "Trag den Namen deiner Marke ein – Form und Farben wählst du danach.", _ => ProgramShowProperties(LogoKey),
            d => SimpleCollapsed(LogoKey) && d.Text("name") is "Meine Marke" or ""),
        Templates =
        [
            new("leer", "Neues Logo", "Name eintragen, Form und Farben wählen", () => LogoDoc("Meine Marke", "", "#1E3A8A", "#D4A017", "kreis")),
            new("cafe", "Beispiel: Café", "Warme Farben, Schild-Form", () => LogoDoc("Café Morgenrot", "Röstet seit heute", "#7A2E1F", "#E0A458", "schild")),
            new("tech", "Beispiel: Technik", "Kühle Farben, Wortmarke", () => LogoDoc("Nordlicht Labs", "Software mit Ruhe", "#0F4C5C", "#5FA8D3", "wort")),
        ],
        Ribbon =
        [
            ("Form", LogoKit.Layouts.Select((l, i) => new ProgramCmd("logo-form-" + l.Id, l.Label, d => d.Set("layout", l.Id, "Form " + l.Label), Primary: i == 0)).ToList()),
            ("Schrift", LogoKit.Fonts.Select(f => new ProgramCmd("logo-font-" + f.Replace(' ', '-').ToLowerInvariant(), f, d => d.Set("font", f, "Schrift " + f))).ToList()),
        ],
        GroupLevels = new() { ["Schrift"] = 1 },
        Exports =
        [
            new("svg", "Logo (.svg)", ".svg", (d, f) => { File.WriteAllText(f, LogoKit.Svg(LogoSpec(d))); return f; }),
            new("md", "Markenpaket (.md)", ".md", (d, f) => { File.WriteAllText(f, LogoKit.BrandMarkdown(LogoSpec(d))); return f; }),
        ],
        Workspace = LogoWorkspace,
        Properties = LogoProperties,
        Status = d => { var s = LogoSpec(d); return $"Kontrast Schrift auf Hauptfarbe {LogoKit.Contrast(s.Primary, LogoKit.TextOn(s.Primary)).ToString("0.0", De)}:1"; },
        Help = "In den Eigenschaften Namen, Untertitel und Farben eintragen (in „Einfach“ über „Namen eingeben“ oder „Mehr Werkzeuge“), oben die Form wählen. Die Vorschau zeigt das Logo auf hellem und dunklem Grund. Vor einer Markenanmeldung prüfen, ob es den Namen schon gibt.",
    }, "logo", "logos", "marke", "branding", "markenzeichen", "wortmarke", "firmenlogo", "corporate design", "markenfarben");

    /// <summary>Zeichnet das Logo nativ, gleiche Maße wie das SVG (640 × 180).</summary>
    static Control LogoDraw(LogoKit.Spec s, IBrush bg)
    {
        var c = new Canvas { Width = 640, Height = 180, Background = bg };
        IBrush P1 = Brush.Parse(s.Primary), A1 = Brush.Parse(s.Accent), On = Brush.Parse(LogoKit.TextOn(s.Primary));
        var font = new FontFamily(LogoKit.Fonts.Contains(s.Font) ? s.Font : LogoKit.Fonts[0]);
        void Add(Control x, double l, double t) { Canvas.SetLeft(x, l); Canvas.SetTop(x, t); c.Children.Add(x); }
        TextBlock T(string text, double size, IBrush fg, bool bold = true) => new() { Text = text, FontSize = size, Foreground = fg, FontFamily = font, FontWeight = bold ? FontWeight.Bold : FontWeight.Normal };
        void Ini(IBrush fg, double size, double cy)
        {
            var t = T(LogoKit.Initials(s.Name), size, fg); t.Width = 180; t.TextAlignment = TextAlignment.Center; Add(t, 0, cy - size * 0.68);
        }
        switch (s.Layout)
        {
            case "schild": Add(new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse("M40,20 H140 V90 Q140,140 90,160 Q40,140 40,90 Z"), Fill = P1 }, 0, 0); Ini(On, 52, 84); break;
            case "quadrat": Add(new Rectangle { Width = 120, Height = 120, RadiusX = 26, RadiusY = 26, Fill = P1 }, 30, 30); Ini(On, 56, 88); break;
            case "wort": break;
            case "linie": Add(new Rectangle { Width = 120, Height = 8, Fill = A1 }, 30, 118); Ini(P1, 60, 84); break;
            default: Add(new Ellipse { Width = 124, Height = 124, Fill = P1, Stroke = A1, StrokeThickness = 6 }, 28, 28); Ini(On, 52, 90); break;
        }
        var tx = s.Layout == "wort" ? 30 : 180;
        Add(T(s.Name.Trim(), 44, P1), tx, 40);
        if (s.Tagline.Trim().Length > 0) Add(T(s.Tagline.Trim(), 20, A1, false), tx, 104);
        return new Viewbox { Stretch = Stretch.Uniform, Child = c };
    }

    Control LogoWorkspace(ProgramDocument d)
    {
        var s = LogoSpec(d);
        Border Stage(string label, string bg, string name) => new()
        {
            Name = name, CornerRadius = new CornerRadius(10), Padding = new Thickness(18), Background = Brush.Parse(bg), BoxShadow = BoxShadows.Parse("0 6 20 0 #55000000"),
            Child = new StackPanel { Spacing = 6, Children = { new TextBlock { Text = label, FontSize = 11, Foreground = Brush.Parse(bg == "#FFFFFF" ? "#6B7280" : "#9CA3AF") }, new Border { MaxHeight = 170, HorizontalAlignment = HorizontalAlignment.Left, Child = LogoDraw(s, Brush.Parse(bg)) } } },
        };
        var sp = new StackPanel { Name = "logo-workspace", Spacing = 14, Margin = new Thickness(4, 0, 10, 4) };
        if (string.IsNullOrWhiteSpace(s.Name)) { sp.Children.Add(P("Trag rechts einen Namen ein.", Muted, 13)); return sp; }
        sp.Children.Add(Stage("Auf hellem Grund", "#FFFFFF", "logo-light"));
        sp.Children.Add(Stage("Auf dunklem Grund", "#111827", "logo-dark"));
        var row = new WrapPanel();
        foreach (var size in new[] { 48.0, 96, 160 })
            row.Children.Add(new Border { Margin = new Thickness(0, 0, 12, 0), Background = Brushes.White, CornerRadius = new CornerRadius(6), Padding = new Thickness(6), Child = new Viewbox { Height = size * 0.6, Child = LogoDraw(s, Brushes.White) } });
        sp.Children.Add(P("Kleine Größen (Briefkopf, App-Symbol, Stempel)", Muted, 11));
        sp.Children.Add(row);
        return sp;
    }

    Control LogoProperties(ProgramDocument d)
    {
        var s = LogoSpec(d);
        var sp = new StackPanel { Spacing = 4 };
        void Txt(string key, string label) { sp.Children.Add(P(label, null, 11)); sp.Children.Add(KrBox(d, key, "logo-p-" + key, label)); }
        Txt("name", "Name der Marke");
        Txt("tagline", "Untertitel (optional)");
        Txt("primary", "Hauptfarbe (#RRGGBB)");
        Txt("accent", "Akzentfarbe (#RRGGBB)");
        var cw = LogoKit.Contrast(s.Primary, "#FFFFFF"); var cb = LogoKit.Contrast(s.Primary, "#000000");
        sp.Children.Add(H("Kontrast", 13));
        sp.Children.Add(P($"Hauptfarbe zu Weiß {cw.ToString("0.0", De)}:1 · zu Schwarz {cb.ToString("0.0", De)}:1", Text, 12));
        sp.Children.Add(P(Math.Max(cw, cb) >= 4.5 ? "✓ Gut lesbar auch in kleiner Schrift." : "⚠ Unter 4,5:1 – für kleine Schrift eine kräftigere Farbe wählen.", Math.Max(cw, cb) >= 4.5 ? Brush.Parse("#4ADE80") : Brush.Parse("#F5A524"), 12));
        if (!LogoKit.IsHex(d.Text("primary")) || !LogoKit.IsHex(d.Text("accent"))) sp.Children.Add(P("Farben bitte als #RRGGBB eintragen, z. B. #1E3A8A.", Brush.Parse("#F5A524"), 12));
        return sp;
    }

    // Podcast aufnehmen: MainWindow.PodcastStudio.cs (T-0697)
    // Comics & Storyboards: MainWindow.ComicStudio.cs (T-0697)
}
