using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0829e: Arbeitsfläche der PDF-Werkstatt (Aufbau wie PDF24 oder PDFsam, Clean-Room): links Dateien und Ergebnisse, in der Mitte das Seitenraster mit echten Vorschauen,
/// rechts Einstellungen, „Ausführen“ und die große Vorschau. Ohne Datei ist die Mitte die Startseite mit allen Werkzeugen und der Ablagefläche. In schmalen Fenstern wechseln sich die Bereiche ab.</summary>
public partial class MainWindow
{
    PdfSeitenbilder? _pwBilder; TextBlock? _pwStandText; ProgramDocument? _pwDoc; SeitenRaster? _pwRaster; Border? _pwLinksHost, _pwKopfHost, _pwVorschauHost, _pwMitteHost, _pwLaufHost; KeyModifiers _pwLastMods;
    /// <summary>Seitenvorschauen (Hintergrund, begrenzter Speicher).</summary>
    public PdfSeitenbilder PwBilder => _pwBilder ??= new(a => _ui.Post(a));
    static readonly int[] PwZoomStufen = [104, 150, 230];
    static readonly IBrush PwBlattRand = Brush.Parse("#9CA3AF"); // weißes Blatt bleibt auch auf hellem Grund sichtbar
    static IBrush PwGewaehltGrund => Brush.Parse("#33C9A227");

    Border PwKarte(Control child, string? name = null) => ConKarte(child, name);
    static bool PwIstPdf(string f) => Path.GetExtension(f).Equals(".pdf", StringComparison.OrdinalIgnoreCase);

    Button PwKnopf(string name, string text, string tip, Action tun, bool an = true)
    {
        var b = new Button { Name = name, Content = text, Padding = new Thickness(10, 4), FontSize = 12, IsEnabled = an }; ToolTip.SetTip(b, tip); AutomationProperties.SetName(b, tip.Split(" (")[0]);
        if (text.Length == 1) SimpleWords.Keep(b); // Pfeile, ＋/−, ✕: allgemein bekannt, das Wort steht im Hinweis und für Vorlesehilfen
        b.Click += (_, _) => ProgramRun(PwKey, tun); return b;
    }
    Button PwReiter(ProgramDocument d, string id, string text)
    {
        var st = PwSt(d); var an = st.Ansicht == id;
        var b = new Button { Name = "pw-ansicht-" + id, Content = text, Padding = new Thickness(12, 5), CornerRadius = new CornerRadius(8), FontSize = 12.5, FontWeight = an ? FontWeight.SemiBold : FontWeight.Normal, Foreground = Text,
            Background = an ? PwGewaehltGrund : Brushes.Transparent, BorderBrush = an ? Accent : PaneEdge, BorderThickness = new Thickness(1) };
        AutomationProperties.SetName(b, text + (an ? " (gewählt)" : "")); b.Click += (_, _) => ProgramRun(PwKey, () => st.Ansicht = id); return b;
    }

    /// <summary>Neu zeichnen, wenn die Werkstatt zu sehen ist – erst nach dem Loslassen der Maus. Steht der Cursor in einem Feld, bleibt das Feld stehen und nur der Rest zieht nach.</summary>
    void PwNeu()
    {
        if (_ddZu) return;
        NachKlick(() =>
        {
            if (CurrentView != PwKey || ProgramActive(PwKey) is not { } d) return;
            if (_pwDoc == d && FocusManager?.GetFocusedElement() is TextBox) PwNachziehen(d); else Show(PwKey);
        });
    }
    /// <summary>Alles außer den Einstellungsfeldern neu aufbauen.</summary>
    void PwNachziehen(ProgramDocument d)
    {
        if (_pwDoc != d || ProgramActive(PwKey) != d) return;
        if (_pwLinksHost is { } l) l.Child = PwLinks(d); if (_pwMitteHost is { } m) m.Child = PwMitte(d); if (_pwLaufHost is { } r) r.Child = PwLaufLeiste(d); if (_pwVorschauHost is { } v) v.Child = PwVorschau(d);
    }

    Control PwWorkspace(ProgramDocument d)
    {
        _pwDoc = d; var st = PwSt(d);
        _pwLinksHost = new Border { Child = PwLinks(d) }; _pwMitteHost = new Border { Child = PwMitte(d) }; _pwVorschauHost = new Border { Child = PwVorschau(d) }; _pwLaufHost = new Border { Child = PwLaufLeiste(d) };
        var tool = d.Text("tool", "zusammenfuegen"); var t = PwTools.FirstOrDefault(x => x.Id == tool); if (t.Id is null) t = PwTools[0];

        var rechtsInhalt = new StackPanel { Spacing = 10, Margin = new Thickness(0, 0, 14, 4), Children =
        {
            new TextBlock { Name = "pw-tool-title", Text = t.Name, FontSize = 17, FontWeight = FontWeight.SemiBold, Foreground = Text }, P(t.What, Muted, 12), PwOptions(d), _pwLaufHost, _pwVorschauHost, PwAngaben(d),
        } };
        var rechtsRolle = new ScrollViewer { Name = "pw-rechts", HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = rechtsInhalt }; CvScrollMerken(rechtsRolle, "pw-rechts-" + d.Id + tool);
        var rechts = PwKarte(rechtsRolle, "pw-tool-card"); rechts.Padding = new Thickness(14, 12, 0, 6);
        var links = _pwLinksHost; var mitte = _pwMitteHost;

        // schmales Fenster: die Bereiche wechseln sich ab
        var ansicht = st.Ansicht; if (ansicht is not ("dateien" or "seiten" or "werkzeug")) ansicht = st.Ansicht = "seiten";
        var rDateien = PwReiter(d, "dateien", "Dateien"); var reiter = new WrapPanel { Name = "pw-ansicht", ItemSpacing = 4, LineSpacing = 4, Margin = new Thickness(0, 0, 0, 8), Children = { rDateien, PwReiter(d, "seiten", PwFiles(d).Count == 0 ? "Start" : "Seiten"), PwReiter(d, "werkzeug", "Einstellungen") } };
        var body = new Grid { Children = { links, mitte, rechts } }; var stufe = -1;
        void Anordnen(double w)
        {
            var neu = w >= 1000 ? 2 : w >= 640 ? 1 : 0; if (neu == stufe) return; stufe = neu;
            reiter.IsVisible = neu < 2; rDateien.IsVisible = neu == 0; var zeig = neu == 1 && ansicht == "dateien" ? "seiten" : ansicht;
            links.IsVisible = neu > 0 || zeig == "dateien"; mitte.IsVisible = neu == 2 || zeig == "seiten"; rechts.IsVisible = neu == 2 || zeig == "werkzeug";
            body.ColumnDefinitions = new ColumnDefinitions(neu switch { 2 => "270,12,*,12,330", 1 => "236,12,*", _ => "*" });
            Grid.SetColumn(mitte, neu > 0 ? 2 : 0); Grid.SetColumn(rechts, neu switch { 2 => 4, 1 => 2, _ => 0 });
        }
        body.SizeChanged += (_, e) => Anordnen(e.NewSize.Width); Anordnen(1200);
        DockPanel.SetDock(reiter, Avalonia.Controls.Dock.Top);
        var root = new DockPanel { Name = "pw-work", Background = Brushes.Transparent, Children = { reiter, body } };
        // T-0705: PDFs und Bilder aus dem Explorer auf die Arbeitsfläche ziehen
        BueroFileDrop(root, PwKey, f => PwIstPdf(f) || PwIsImage(f), "PDFs oder Bilder (PNG, JPG)", (dd, add) => { PfadErlauben(add); PwHinzu(dd, add); });
        return WorkSurface.Mark(root, "PDF-Werkstatt mit Werkzeugen, Seitenraster und Vorschau (wie PDF24)");
    }

    // ───────────── links: Dateien und Ergebnisse ─────────────
    Control PwLinks(ProgramDocument d)
    {
        var tool = d.Text("tool"); var files = PwFiles(d); const int Max = 200;
        var fl = new StackPanel { Spacing = 2 }; // nur die Zeilen: Ziehen ändert die Reihenfolge
        for (var i = 0; i < Math.Min(files.Count, Max); i++)
        {
            var idx = i; var f = files[i]; var info = PwInfoVon(f); var gut = info is null or { Gut: true };
            var name = (tool == "vergleichen" && i < 2 ? (i == 0 ? "A  " : "B  ") : $"{i + 1}.  ") + Path.GetFileName(f);
            var text = new StackPanel { Background = Brushes.Transparent, Children = { new TextBlock { Text = ConKappen(name), Foreground = Text, FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Name = $"pw-file-info-{i}", Text = info?.Text ?? "wird gelesen …", Foreground = gut ? Muted : BueroWarn, FontSize = 11, TextWrapping = TextWrapping.Wrap, MaxLines = 4, TextTrimming = TextTrimming.CharacterEllipsis } } };
            Button Mini(string n, string zeichen, string tip, Action a, bool an = true) { var b = PwKnopf(n, zeichen, $"{tip} ({Path.GetFileName(f)})", a, an); b.Padding = new Thickness(6, 1); b.FontSize = 11; AutomationProperties.SetName(b, $"{tip}: {Path.GetFileName(f)}"); return b; }
            var k = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, VerticalAlignment = VerticalAlignment.Top, Children = {
                Mini($"pw-file-up-{i}", "▲", "Nach oben", () => PwMoveFile(d, idx, -1), i > 0), Mini($"pw-file-down-{i}", "▼", "Nach unten", () => PwMoveFile(d, idx, 1), i < files.Count - 1),
                Mini($"pw-file-del-{i}", "✕", "Aus der Liste nehmen, die Datei bleibt", () => PwDateiWeg(d, idx)) } };
            if (info?.Zustand == "netz" && PfadImNetz(f)) text.Children.Add(PwKnopf($"pw-file-frei-{i}", "Zugriff erlauben", "Zugriff auf diese Datei im Netz erlauben", () => { if (!PfadFreigeben(PwKey, f)) return; if (!PwPages(d).Any(p => p.Datei == idx) && PwFiles(d).All(PfadFrei)) PwResetPages(d); }).Also(b => b.Margin = new Thickness(0, 3, 0, 0)));
            var row = new Border { Name = $"pw-file-{i}", Padding = new Thickness(8, 6), CornerRadius = new CornerRadius(8), Background = Brushes.Transparent, Child = new Grid { ColumnDefinitions = new ColumnDefinitions("*,6,Auto"), Children = { text, Pos(k, 2) } } };
            ToolTip.SetTip(text, f); BueroReorder(fl, row, i, PwKey, (von, nach) => PwDateiNach(d, von, nach)); fl.Children.Add(row);
        }
        var oben = new StackPanel { Name = "pw-files", Spacing = 6, Children = { H($"Dateien ({files.Count})", 14) } };
        oben.Children.Add(files.Count == 0 ? P(tool == "bilder" ? "Noch keine Bilder." : "Noch keine Dateien. Die Reihenfolge hier gilt beim Zusammenfügen.", Muted, 12) : fl);
        if (files.Count > Max) oben.Children.Add(P($"und {files.Count - Max} weitere – alle werden bearbeitet.", Muted, 11));
        var mehr = new Button { Name = "pw-add-now", Content = tool == "bilder" ? "Bilder hinzufügen …" : "Dateien hinzufügen …", Padding = new Thickness(12, 6), FontSize = 12.5, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, IsEnabled = PwSt(d).Lauf is null };
        mehr.Click += (_, _) => _ = PwPick(d); if (files.Count > 0) oben.Children.Add(mehr); // T-0833 (V10): leer gibt es denselben Schritt schon golden in der Mitte („prog-first-step“) und im Menüband – nicht dreimal

        var results = d.List("results").OfType<JsonObject>().ToList(); var rl = new StackPanel { Name = "pw-results", Spacing = 8, Children = { H($"Ergebnisse ({results.Count})", 14) } };
        if (results.Count == 0) rl.Children.Add(P("Hier erscheinen die neuen Dateien. Die Originale bleiben unverändert.", Muted, 12));
        var ri = 0;
        foreach (var r in Enumerable.Reverse(results).Take(30))
        {
            var f = r["file"].AsText() ?? ""; var da = PwErgebnisDa(f); var n = ri++; var pdf = PwIstPdf(f);
            void Noch() { if (!PwErgebnisDa(f)) throw new FileNotFoundException("Die Datei gibt es nicht mehr.", f); }
            var open = PwKnopf($"pw-res-open-{n}", pdf ? "Öffnen in Trendo PDF" : "Öffnen", "Ergebnis öffnen", () => { }, da); var fol = PwKnopf($"pw-res-folder-{n}", "Ordner", "Ordner mit dieser Datei zeigen", () => { Noch(); RevealInFolder(f); }, da);
            open.Click += (_, _) => { if (!PwErgebnisDa(f)) ProgramRun(PwKey, Noch); else if (pdf) { OpenPdf(f); Show("pdf"); } else if (Path.GetExtension(f).Equals(".txt", StringComparison.OrdinalIgnoreCase)) Launch(f); else ProgramRun(PwKey, () => throw new InvalidOperationException("Trendo öffnet hier nur PDFs und Textdateien.")); };
            rl.Children.Add(new StackPanel { Spacing = 3, Children = { new TextBlock { Text = (da ? "" : "Fehlt: ") + ConKappen(Path.GetFileName(f)), Foreground = da ? Text : Muted, FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis }.Also(x => ToolTip.SetTip(x, f)),
                new TextBlock { Text = r["note"].AsText() ?? "", Foreground = Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap, MaxLines = 5 }, new WrapPanel { Children = { open.Also(b => b.Margin = new Thickness(0, 0, 4, 0)), fol } } } });
        }
        if (results.Count > 30) rl.Children.Add(P($"und {results.Count - 30} ältere im Ordner", Muted, 11));
        var sv = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = new StackPanel { Spacing = 14, Margin = new Thickness(0, 0, 14, 4), Children = { oben, new Border { Height = 1, Background = PaneEdge }, rl } } }; CvScrollMerken(sv, "pw-links-" + d.Id);
        return PwKarte(sv, "pw-files-card").Also(b => b.Padding = new Thickness(12, 12, 0, 6));
    }

    // ───────────── Mitte ─────────────
    Control PwMitte(ProgramDocument d)
    {
        var files = PwFiles(d); var tool = d.Text("tool", "zusammenfuegen"); var st = PwSt(d); _pwRaster = null; _pwKopfHost = null;
        if (files.Count == 0) return PwStartseite(d);
        if (tool == "schwaerzen" && files.FirstOrDefault(f => !PwIsImage(f)) is { } erste) return PwRollKarte(PwRedactView(d, erste), "pw-redact-card", "pw-redact-" + d.Id, true);
        if (tool == "vergleichen" && st.Vergleich is { } cmp) return PwRollKarte(PwCompareView(cmp), "pw-compare-card", "pw-compare-" + d.Id);
        if (tool == "bilder") return PwBilderRaster(d, files);
        if (st.Gross && PwGezeigt(d) is not null) return PwGrossAnsicht(d);
        return PwPageGrid(d, files);
    }
    Control PwRollKarte(Control c, string name, string rolle, bool quer = false)
    {
        var sv = new ScrollViewer { HorizontalScrollBarVisibility = quer ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled, Content = new Border { Padding = new Thickness(0, 0, 14, 8), Child = c } }; CvScrollMerken(sv, rolle); return PwKarte(sv, name).Also(b => b.Padding = new Thickness(14, 12, 0, 4));
    }

    /// <summary>Startseite wie in PDF24: Ablagefläche und alle Werkzeuge mit einem Satz, was sie tun.</summary>
    Control PwStartseite(ProgramDocument d)
    {
        var tool = d.Text("tool"); var bild = tool == "bilder";
        var ablage = new Grid { Name = "pw-ablage", MinHeight = 124, Background = Brushes.Transparent, Children = {
            new Rectangle { Stroke = Accent, StrokeThickness = 1.5, StrokeDashArray = [5, 4], RadiusX = 12, RadiusY = 12, Opacity = 0.7 },
            new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16), Spacing = 8, Children = {
                new TextBlock { Text = bild ? "Bilder hierher ziehen" : "PDFs hierher ziehen", FontSize = 17, FontWeight = FontWeight.SemiBold, Foreground = Text, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap },
                new TextBlock { Text = "Alles bleibt auf diesem Rechner. Die Originale werden nie verändert.", FontSize = 12, Foreground = Muted, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap } } } } };
        var kacheln = new WrapPanel { Name = "pw-start-tools" };
        foreach (var t in PwTools)
        {
            var an = t.Id == tool; var b = new Button { Name = "pw-start-" + t.Id, Width = 200, MinHeight = 82, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(12, 9), CornerRadius = new CornerRadius(10), HorizontalContentAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Top,
                Background = an ? PwGewaehltGrund : Brushes.Transparent, BorderBrush = an ? Accent : PaneEdge, BorderThickness = new Thickness(an ? 2 : 1),
                Content = new StackPanel { Spacing = 3, Children = { new TextBlock { Text = t.Name, FontWeight = FontWeight.SemiBold, FontSize = 13.5, Foreground = Text }, new TextBlock { Text = t.What, FontSize = 11.5, Foreground = Muted, TextWrapping = TextWrapping.Wrap, MaxLines = 3, TextTrimming = TextTrimming.CharacterEllipsis } } } };
            AutomationProperties.SetName(b, t.Name + (an ? " (gewählt)" : "")); AutomationProperties.SetHelpText(b, t.What); b.Click += (_, _) => ProgramRun(PwKey, () => PwSetTool(d, t.Id)); kacheln.Children.Add(b);
        }
        kacheln.SizeChanged += (_, e) => { if (!e.WidthChanged) return; var n = Math.Max(1, (int)(e.NewSize.Width / 208)); var b = Math.Floor(e.NewSize.Width / n) - 8; foreach (var k in kacheln.Children) k.Width = b; };
        return PwRollKarte(new StackPanel { Spacing = 14, Children = { ablage, H("Was möchtest du tun?", 15), kacheln } }, "pw-start-card", "pw-start-" + d.Id);
    }

    /// <summary>Kachel des Rasters: weißes Blatt mit Vorschau und Beschriftung.</summary>
    (Button Knopf, TextBlock Text) PwKachel(string name, string datei, PwInfo? info, int seite, int dreh, int kante, string text)
    {
        var (w, h) = info?.Masse is { } m && seite < m.Count ? m[seite] : (595d, 842d); if (!(w > 0 && h > 0)) (w, h) = (595, 842);
        var f = Math.Min(kante * 0.8 / (dreh is 90 or 270 ? h : w), kante / (dreh is 90 or 270 ? w : h)); double b = Math.Max(6, w * f), hh = Math.Max(6, h * f);
        var img = new Image { Width = dreh is 90 or 270 ? hh : b, Height = dreh is 90 or 270 ? b : hh, Stretch = Stretch.Fill }; var hinweis = new TextBlock { Text = info is { Gut: false } ? "Keine Vorschau" : "", FontSize = 10.5, Foreground = Brush.Parse("#4B5563"), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        if (info is { Gut: true }) PwBilder.Holen(img, datei, info.Stand, seite, dreh, (int)(b * 1.25), (int)(hh * 1.25), ok => hinweis.Text = ok ? "" : "Keine Vorschau");
        var tb = new TextBlock { Text = text, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        var blatt = new Border { Background = Brushes.White, BorderBrush = PwBlattRand, BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, BoxShadow = BoxShadows.Parse("0 1 4 0 #55000000"), Child = new Panel { Children = { hinweis, img } } };
        var kn = new Button { Name = name, Padding = new Thickness(4), Margin = new Thickness(4), CornerRadius = new CornerRadius(8), HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch, Background = Brushes.Transparent, BorderBrush = Brushes.Transparent, BorderThickness = new Thickness(2),
            Content = new DockPanel { Children = { tb.Also(x => DockPanel.SetDock(x, Avalonia.Controls.Dock.Bottom)), blatt } } };
        return (kn, tb);
    }
    static Size PwZelle(int kante) => new(kante * 0.8 + 34, kante + 44);

    static void PwMalen(Button b, TextBlock t, bool an) { b.Background = an ? PwGewaehltGrund : Brushes.Transparent; b.BorderBrush = an ? Accent : Brushes.Transparent; t.Foreground = an ? Text : Muted; }

    /// <summary>Seitenraster: Klick wählt (Strg: mehrere, Umschalt: Bereich), Ziehen verschiebt, Rechtsklick und Tasten bearbeiten. Gebaut und gezeichnet wird nur der sichtbare Ausschnitt.</summary>
    Control PwPageGrid(ProgramDocument d, List<string> files)
    {
        var st = PwSt(d); var pages = PwPages(d); var kante = PwZoomStufen[Math.Clamp(st.Zoom, 0, 2)]; var teile = PwTeile(d, files, pages, out var teilFehler);
        var infos = files.Select(f => PwIsImage(f) ? null : PwInfoVon(f)).ToList(); var sel = PwSelKeys(d); var texte = new Dictionary<int, TextBlock>();
        if (pages.Count == 0)
        {
            var ohne = infos.Where(i => i is { Gut: false }).Select(i => i!.Text).Distinct().Take(3).ToList();
            if (infos.Any(i => i is { Zustand: "ok" }) && files.All(PfadFrei))
                return PwKarte(new StackPanel { Name = "pw-ohne-seiten", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(24), Spacing = 10, Children = {
                    new TextBlock { Text = "Die Seitenübersicht ist noch leer. Ohne Übersicht nimmt jedes Werkzeug alle Seiten.", Foreground = Muted, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center }, PwKnopf("pw-seiten-zeigen", "Seiten anzeigen", "Seiten anzeigen", () => PwResetPages(d)).Also(b => b.HorizontalAlignment = HorizontalAlignment.Center) } }, "pw-pages-card");
            return PwKarte(new StackPanel { Name = "pw-ohne-seiten", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(24), Spacing = 8, Children = {
                new TextBlock { Text = infos.Any(i => i is null) && files.Any(f => !PwIsImage(f)) ? "Dateien werden gelesen …" : files.All(PwIsImage) ? "In der Liste stehen nur Bilder" : "Hier lassen sich keine Seiten zeigen", FontSize = 15, FontWeight = FontWeight.SemiBold, Foreground = Text, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap },
                new TextBlock { Text = files.All(PwIsImage) ? "Wähle „Bilder zu PDF“ oder füge eine PDF hinzu." : string.Join("\n", ohne), FontSize = 12, Foreground = Muted, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap } } }, "pw-pages-card");
        }
        Control Bauen(int i)
        {
            var pg = pages[i]; var f = files[pg.Datei]; var teil = teile is null ? -2 : teile[i];
            string Text() => (files.Count > 1 ? $"{pg.Datei + 1}·" : "") + (pg.Seite + 1) + (pg.Dreh != 0 ? $" ⟳{pg.Dreh}°" : "") + (teil >= 0 ? $" → Teil {teil + 1}" : teil == -1 ? " → fehlt" : "");
            var (b, tb) = PwKachel($"pw-page-{i}", f, infos[pg.Datei], pg.Seite, pg.Dreh, kante, Text()); texte[i] = tb; PwMalen(b, tb, sel.Contains((pg.Datei, pg.Seite)));
            AutomationProperties.SetName(b, $"Seite {i + 1} von {pages.Count}, {Path.GetFileName(f)} Seite {pg.Seite + 1}" + (pg.Dreh != 0 ? $", gedreht {pg.Dreh} Grad" : "") + (teil >= 0 ? $", Teil {teil + 1}" : "")); ToolTip.SetTip(b, $"{Path.GetFileName(f)}, Seite {pg.Seite + 1}"); ToolTip.SetShowDelay(b, 900);
            b.Click += (_, _) => { var m = _pwLastMods; _pwLastMods = KeyModifiers.None; PwAnklicken(d, pages, i, m); };
            b.DoubleTapped += (_, _) => { PwSt(d).Zeigt = (pg.Datei, pg.Seite); PwSt(d).Gross = true; _ui.Post(() => { if (CurrentView == PwKey && ProgramActive(PwKey) == d) Show(PwKey); }); };
            var letzte = pages.Count - 1;
            b.ContextMenu = BueroMenu(PwKey, "pw-page-menu-" + i, () => { if (!PwSelKeys(d).Contains((pg.Datei, pg.Seite))) PwWaehle(d, [i]); },
                ("pw-ctx-rot-left", "Nach links drehen", () => PwRotate(d, -90), true), ("pw-ctx-rot-right", "Nach rechts drehen", () => PwRotate(d, 90), true), ("-", "", () => { }, true),
                ("pw-ctx-first", "An den Anfang", () => PwMoveTo(d, i, 0), i > 0), ("pw-ctx-last", "Ans Ende", () => PwMoveTo(d, i, letzte), i < letzte), ("-", "", () => { }, true),
                ("pw-ctx-cut", "Hier trennen oder verbinden", () => PwSchnitt(d, i), teile is not null && PwSchnittGeht(files, pages, i)), ("pw-ctx-del", "Seite löschen", () => PwDeletePages(d), pages.Count > 1));
            return b;
        }
        var raster = new SeitenRaster { Name = "pw-page-grid", Anzahl = pages.Count, Zelle = PwZelle(kante), Bauen = Bauen, MarkeFarbe = Accent, Background = Brushes.Transparent }; _pwRaster = raster;
        AutomationProperties.SetName(raster, $"Seitenübersicht, {pages.Count} Seiten"); PwZiehen(raster, (von, nach) => PwMoveTo(d, von, nach)); PwTasten(d, raster, pages);
        var sv = new ScrollViewer { Name = "pw-page-scroll", HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = new Border { Padding = new Thickness(0, 0, 14, 8), Child = raster } }; CvScrollMerken(sv, "pw-seiten-" + d.Id);
        if (st.Tastatur) { st.Tastatur = false; var ziel = PwGezeigt(d) ?? 0; raster.AttachedToVisualTree += (_, _) => _ui.Post(() => PwFokus(raster, ziel), DispatcherPriority.Background); }
        _pwKopfHost = new Border { Margin = new Thickness(0, 0, 14, 8), Child = PwRasterKopf(d, pages, teilFehler) }; DockPanel.SetDock(_pwKopfHost, Avalonia.Controls.Dock.Top);
        return PwKarte(new DockPanel { Children = { _pwKopfHost, sv } }, "pw-pages-card").Also(b => b.Padding = new Thickness(12, 10, 0, 4));
    }

    /// <summary>Leiste über dem Raster: wirkt auf die gewählten Seiten; ohne Auswahl sind die Knöpfe gesperrt.</summary>
    Control PwRasterKopf(ProgramDocument d, List<RasterSeite> pages, string? teilFehler)
    {
        var n = PwGewaehlt(d).Count; var st = PwSt(d); var an = n > 0;
        var zoom = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, Margin = new Thickness(0, 0, 0, 4), Children = { PwKnopf("pw-zoom-minus", "−", "Seiten kleiner zeigen", () => st.Zoom--, st.Zoom > 0), PwKnopf("pw-zoom-plus", "+", "Seiten größer zeigen", () => st.Zoom++, st.Zoom < 2) } };
        var w = new WrapPanel(); foreach (var b in new[] { PwKnopf("pw-g-links", "⟲ Links", "Gewählte Seiten nach links drehen", () => PwRotate(d, -90), an), PwKnopf("pw-g-rechts", "⟳ Rechts", "Gewählte Seiten nach rechts drehen", () => PwRotate(d, 90), an),
            PwKnopf("pw-g-loeschen", "Löschen", "Gewählte Seiten aus der Liste nehmen (Entf)", () => PwDeletePages(d), an && n < pages.Count), PwKnopf("pw-g-alle", an ? "Auswahl aufheben" : "Alle wählen", an ? "Auswahl aufheben" : "Alle Seiten wählen (Strg+A)", () => PwWaehle(d, an ? [] : Enumerable.Range(0, pages.Count))) }) { b.Margin = new Thickness(0, 0, 5, 4); w.Children.Add(b); }
        var titel = new TextBlock { Name = "pw-pages-title", Text = $"Seiten ({pages.Count})" + (an ? $" · {n} gewählt" : ""), FontSize = 14, FontWeight = FontWeight.SemiBold, Foreground = Text, VerticalAlignment = VerticalAlignment.Center };
        var sp = new StackPanel { Spacing = 5, Children = { new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { titel, Pos(zoom, 1) } }, w } };
        if (d.Text("tool") == "vergleichen") sp.Children.Add(P("Verglichen werden immer die Originaldateien A und B.", Muted, 11));
        if (teilFehler is not null) sp.Children.Add(new TextBlock { Name = "pw-teil-fehler", Text = teilFehler, Foreground = BueroRot, FontSize = 11.5, TextWrapping = TextWrapping.Wrap });
        return sp;
    }

    void PwAnklicken(ProgramDocument d, List<RasterSeite> pages, int i, KeyModifiers m)
    {
        var st = PwSt(d); var sel = PwSelKeys(d); var k = (pages[i].Datei, pages[i].Seite);
        if (m.HasFlag(KeyModifiers.Control)) { if (!sel.Remove(k)) sel.Add(k); st.Anker = k; }
        else if (m.HasFlag(KeyModifiers.Shift) && st.Anker is { } a && pages.FindIndex(p => (p.Datei, p.Seite) == a) is >= 0 and var von) { for (var x = Math.Min(von, i); x <= Math.Max(von, i); x++) sel.Add((pages[x].Datei, pages[x].Seite)); }
        else { var nur = sel.Count == 1 && sel.Contains(k); sel.Clear(); if (!nur) sel.Add(k); st.Anker = k; }
        st.Zeigt = k; PwAuswahlZeigen(d, pages);
    }
    /// <summary>Auswahl am gebauten Raster nachziehen – ohne Neuaufbau: Rollstelle und Tastaturfokus bleiben.</summary>
    void PwAuswahlZeigen(ProgramDocument d, List<RasterSeite> pages)
    {
        if (_pwDoc != d || _pwRaster is not { } r) return; var sel = PwSelKeys(d);
        foreach (var (i, c) in r.Gebaut) if (c is Button { Content: DockPanel p } b && p.Children[0] is TextBlock t) PwMalen(b, t, sel.Contains((pages[i].Datei, pages[i].Seite)));
        if (_pwKopfHost is { } k) { PwTeile(d, PwFiles(d), pages, out var f); k.Child = PwRasterKopf(d, pages, f); } if (_pwVorschauHost is { } v) v.Child = PwVorschau(d);
    }

    void PwFokus(SeitenRaster r, int i) { r.Zeigen(i); r.UpdateLayout(); if (r.Gebaut.TryGetValue(i, out var c)) c.Focus(NavigationMethod.Directional); }
    void PwTasten(ProgramDocument d, SeitenRaster r, List<RasterSeite> pages) => r.AddHandler(KeyDownEvent, (_, e) =>
    {
        if (r.Gebaut.FirstOrDefault(x => x.Value.IsKeyboardFocusWithin) is not { Value: not null } da) return; var i = da.Key;
        if (e.Key == Key.Space && e.KeyModifiers != KeyModifiers.None) _pwLastMods = e.KeyModifiers;
        var ziel = e.Key switch { Key.Left => i - 1, Key.Right => i + 1, Key.Up => i - r.Spalten, Key.Down => i + r.Spalten, Key.Home => 0, Key.End => r.Anzahl - 1, _ => -1 };
        if (ziel >= 0 && ziel < r.Anzahl && e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift) { PwFokus(r, ziel); if (e.KeyModifiers == KeyModifiers.Shift) PwAnklicken(d, pages, ziel, KeyModifiers.Shift); e.Handled = true; }
        else if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down && e.KeyModifiers == KeyModifiers.None) e.Handled = true; // am Rand stehen bleiben
        else if (e.Key == Key.A && e.KeyModifiers == KeyModifiers.Control) { PwWaehle(d, Enumerable.Range(0, pages.Count)); PwAuswahlZeigen(d, pages); e.Handled = true; }
        else if (e.Key == Key.Delete) { e.Handled = true; PwSt(d).Tastatur = true; ProgramRun(PwKey, () => { if (PwSelKeys(d).Count == 0) PwWaehle(d, [i]); PwDeletePages(d); }); }
    }, RoutingStrategies.Tunnel);

    /// <summary>Ziehen im Raster mit sichtbarer Einfügestelle; am Rand rollt das Raster mit.</summary>
    void PwZiehen(SeitenRaster r, Action<int, int> move)
    {
        var von = -1; Point ab = default; var zieht = false;
        r.AddHandler(PointerPressedEvent, (_, e) => { _pwLastMods = e.KeyModifiers; var p = e.GetCurrentPoint(r); von = p.Properties.IsLeftButtonPressed ? r.Bei(p.Position) : -1; ab = p.Position; zieht = false; }, RoutingStrategies.Tunnel, true);
        r.AddHandler(PointerMovedEvent, (_, e) =>
        {
            if (von < 0) return; var p = e.GetPosition(r); if (!zieht && Math.Abs(p.X - ab.X) + Math.Abs(p.Y - ab.Y) < BueroDragMin) return; zieht = true;
            var nach = r.Bei(p); r.Marke = nach < 0 || nach == von ? -1 : nach > von ? nach + 1 : nach; if (r.Gebaut.TryGetValue(von, out var c)) c.Opacity = 0.5;
            if (r.FindAncestorOfType<ScrollViewer>() is { } sv) { var y = e.GetPosition(sv).Y; var schub = y < 28 ? -26 : y > sv.Bounds.Height - 28 ? 26 : 0; if (schub != 0) sv.Offset = new(0, Math.Clamp(sv.Offset.Y + schub, 0, Math.Max(0, sv.Extent.Height - sv.Viewport.Height))); }
        }, RoutingStrategies.Tunnel | RoutingStrategies.Bubble, true);
        void Ende() { if (von >= 0 && r.Gebaut.TryGetValue(von, out var c)) c.Opacity = 1; von = -1; zieht = false; r.Marke = -1; }
        r.AddHandler(PointerReleasedEvent, (_, e) =>
        {
            var start = von; var gezogen = zieht; var nach = gezogen ? r.Bei(e.GetPosition(r)) : -1; Ende(); if (nach < 0 || nach == start) return;
            _ui.Post(() => ProgramRun(PwKey, () => move(start, nach))); // erst nach dem Loslassen neu zeichnen
        }, RoutingStrategies.Tunnel, true);
        r.AddHandler(PointerCaptureLostEvent, (_, _) => { if (zieht) _ui.Post(Ende); }, RoutingStrategies.Bubble, true);
    }

    // ───────────── Teilen direkt im Raster ─────────────
    /// <summary>Beim Teilen: in welchen Teil jede Seite des Rasters kommt (−1 = in keinen). null: anderes Werkzeug oder Angabe unverständlich.</summary>
    static int[]? PwTeile(ProgramDocument d, List<string> files, List<RasterSeite> pages, out string? fehler)
    {
        fehler = null; if (d.Text("tool") != "teilen" || pages.Count == 0) return null; var res = new int[pages.Count]; var alle = d.Text("splitMode") == "alle";
        try
        {
            for (var f = 0; f < files.Count; f++)
            {
                var stellen = Enumerable.Range(0, pages.Count).Where(i => pages[i].Datei == f).ToList(); if (stellen.Count == 0) continue;
                var t = alle ? null : PdfRaster.Teile(d.Text("ranges", "1-z"), stellen.Count); var je = PwInt(d, "every", 1, 1, 10000); for (var k = 0; k < stellen.Count; k++) res[stellen[k]] = t is null ? k / je : t[k];
            }
            return res;
        }
        catch (Exception e) when (e is ArgumentException or FormatException or OverflowException) { fehler = e is ArgumentException ? e.Message : "Diese Seitenangabe verstehe ich nicht. Beispiel: 1-3; 4-z"; return null; }
    }
    static bool PwSchnittGeht(List<string> files, List<RasterSeite> pages, int i) => files.Count(f => !PwIsImage(f)) == 1 && i < pages.Count - 1;
    void PwSchnitt(ProgramDocument d, int i)
    {
        var n = PwPages(d).Count; var neu = PdfRaster.Schnitt(d.Text("splitMode") == "alle" ? "1-z" : d.Text("ranges"), n, i + 1); d.Edit("Hier trennen", x => { x["splitMode"] = "bereiche"; x["ranges"] = neu; });
        _progMsg[PwKey] = $"Bereiche: {neu}. „Ausführen“ schreibt je Bereich eine Datei.";
    }

    /// <summary>„Bilder zu PDF“: je Bild eine Kachel, Ziehen ändert die Reihenfolge der Seiten.</summary>
    Control PwBilderRaster(ProgramDocument d, List<string> files)
    {
        var st = PwSt(d); var kante = PwZoomStufen[Math.Clamp(st.Zoom, 0, 2)]; var stellen = Enumerable.Range(0, files.Count).Where(i => PwIsImage(files[i])).ToList();
        if (stellen.Count == 0) return PwKarte(new TextBlock { Text = "In der Liste stehen nur PDFs – für „Bilder zu PDF“ bitte PNG- oder JPG-Bilder hinzufügen.", Foreground = Muted, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(24) }, "pw-pages-card");
        Control Bauen(int i)
        {
            var f = files[stellen[i]]; var (b, t) = PwKachel($"pw-bild-{i}", f, PwInfoVon(f), 0, 0, kante, $"{i + 1}. {Path.GetFileName(f)}"); PwMalen(b, t, false); ToolTip.SetTip(b, f); AutomationProperties.SetName(b, $"Bild {i + 1} von {stellen.Count}, {Path.GetFileName(f)}");
            b.ContextMenu = BueroMenu(PwKey, "pw-bild-menu-" + i, null, ("pw-ctx-first", "An den Anfang", () => PwDateiNach(d, stellen[i], stellen[0]), i > 0), ("pw-ctx-last", "Ans Ende", () => PwDateiNach(d, stellen[i], stellen[^1]), i < stellen.Count - 1), ("pw-ctx-del", "Aus der Liste nehmen", () => PwDateiWeg(d, stellen[i]), true)); return b;
        }
        var raster = new SeitenRaster { Name = "pw-page-grid", Anzahl = stellen.Count, Zelle = PwZelle(kante), Bauen = Bauen, MarkeFarbe = Accent, Background = Brushes.Transparent }; PwZiehen(raster, (von, nach) => PwDateiNach(d, stellen[von], stellen[nach]));
        var sv = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = new Border { Padding = new Thickness(0, 0, 14, 8), Child = raster } }; CvScrollMerken(sv, "pw-bilder-" + d.Id);
        var kopf = new Grid { Margin = new Thickness(0, 0, 14, 8), ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { H($"Bilder ({stellen.Count}) – je Bild eine Seite", 14), Pos(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, Children = { PwKnopf("pw-zoom-minus", "−", "Bilder kleiner zeigen", () => st.Zoom--, st.Zoom > 0), PwKnopf("pw-zoom-plus", "+", "Bilder größer zeigen", () => st.Zoom++, st.Zoom < 2) } }, 1) } }; DockPanel.SetDock(kopf, Avalonia.Controls.Dock.Top);
        return PwKarte(new DockPanel { Children = { kopf, sv } }, "pw-pages-card").Also(b => b.Padding = new Thickness(12, 10, 0, 4));
    }

    // ───────────── große Vorschau ─────────────
    /// <summary>Stelle der gezeigten Seite im Raster: zuletzt angeklickt, sonst die erste gewählte, sonst die erste.</summary>
    int? PwGezeigt(ProgramDocument d)
    {
        var l = PwPages(d); if (l.Count == 0) return null; var st = PwSt(d); if (st.Zeigt is { } z && l.FindIndex(p => (p.Datei, p.Seite) == z) is >= 0 and var i) return i; return PwGewaehlt(d) is [var erste, ..] ? erste : 0;
    }
    void PwZeigeSeite(ProgramDocument d, int i)
    {
        var l = PwPages(d); if (i < 0 || i >= l.Count) return; PwSt(d).Zeigt = (l[i].Datei, l[i].Seite);
        if (PwSt(d).Gross) { if (_pwMitteHost is { } m) m.Child = PwMitte(d); } else _pwRaster?.Zeigen(i); if (_pwVorschauHost is { } v) v.Child = PwVorschau(d);
    }
    /// <summary>Blättern ohne Neuaufbau der Seite.</summary>
    Button PwBlaettern(ProgramDocument d, string name, string zeichen, string tip, int ziel, int anzahl) { var b = new Button { Name = name, Content = zeichen, Padding = new Thickness(9, 3), FontSize = 12, IsEnabled = ziel >= 0 && ziel < anzahl }; ToolTip.SetTip(b, tip); AutomationProperties.SetName(b, tip); SimpleWords.Keep(b); b.Click += (_, _) => PwZeigeSeite(d, ziel); return b; }

    Control PwBlatt(string datei, PwInfo? info, RasterSeite s, double breit, double hoch, string name)
    {
        var (w, h) = info?.Masse is { } m && s.Seite < m.Count ? m[s.Seite] : (595d, 842d); if (!(w > 0 && h > 0)) (w, h) = (595, 842); var quer = s.Dreh is 90 or 270; var f = Math.Min(breit / (quer ? h : w), hoch / (quer ? w : h)); double b = Math.Max(8, w * f), hh = Math.Max(8, h * f);
        var img = new Image { Name = name, Width = quer ? hh : b, Height = quer ? b : hh, Stretch = Stretch.Fill }; var t = new TextBlock { Text = info is null or { Gut: true } ? "wird gezeichnet …" : "Keine Vorschau", Foreground = Brush.Parse("#4B5563"), FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        if (info is { Gut: true }) PwBilder.Holen(img, datei, info.Stand, s.Seite, s.Dreh, (int)(b * 1.5), (int)(hh * 1.5), ok => t.Text = ok ? "" : "Keine Vorschau möglich");
        AutomationProperties.SetName(img, $"Vorschau von {Path.GetFileName(datei)}, Seite {s.Seite + 1}");
        return new Border { Background = Brushes.White, BorderBrush = PwBlattRand, BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, BoxShadow = BoxShadows.Parse("0 3 12 0 #66000000"), Child = new Panel { Children = { t, img } } };
    }

    Control PwVorschau(ProgramDocument d)
    {
        var tool = d.Text("tool"); if (tool is "schwaerzen" or "bilder" || PwGezeigt(d) is not { } i || PwFiles(d) is not { Count: > 0 } files) return new Panel();
        if (tool == "vergleichen" && PwSt(d).Vergleich is not null || PwSt(d).Gross) return new Panel();
        var l = PwPages(d); var s = l[i];
        return new StackPanel { Name = "pw-preview-box", Spacing = 8, Children = {
            new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,4,Auto,4,Auto"), Children = { new TextBlock { Name = "pw-preview-title", Text = $"Seite {i + 1} von {l.Count}", Foreground = Text, FontSize = 12.5, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center },
                Pos(PwBlaettern(d, "pw-preview-prev", "◀", "Vorige Seite", i - 1, l.Count), 1), Pos(PwBlaettern(d, "pw-preview-next", "▶", "Nächste Seite", i + 1, l.Count), 3), Pos(PwKnopf("pw-preview-gross", "Groß", "Seite groß in der Mitte zeigen", () => { PwSt(d).Gross = true; PwSt(d).Zeigt = (s.Datei, s.Seite); PwSt(d).Ansicht = "seiten"; }), 5) } },
            PwBlatt(files[s.Datei], PwInfoVon(files[s.Datei]), s, 276, 390, "pw-preview"),
            new TextBlock { Text = $"{ConKappen(Path.GetFileName(files[s.Datei]))}, Seite {s.Seite + 1}", Foreground = Muted, FontSize = 11, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis } } };
    }

    /// <summary>Eine Seite groß in der Mitte, mit Blättern und Zurück.</summary>
    Control PwGrossAnsicht(ProgramDocument d)
    {
        var i = PwGezeigt(d)!.Value; var l = PwPages(d); var s = l[i]; var f = PwFiles(d)[s.Datei];
        var kopf = new WrapPanel { Margin = new Thickness(0, 0, 14, 8) };
        foreach (var c in new Control[] { PwKnopf("pw-gross-zu", "Zurück zur Übersicht", "Zurück zur Übersicht", () => PwSt(d).Gross = false), PwBlaettern(d, "pw-gross-prev", "◀", "Vorige Seite", i - 1, l.Count), PwBlaettern(d, "pw-gross-next", "▶", "Nächste Seite", i + 1, l.Count), new TextBlock { Name = "pw-gross-title", Text = $"Seite {i + 1} von {l.Count}", Foreground = Text, VerticalAlignment = VerticalAlignment.Center } }) { c.Margin = new Thickness(0, 0, 6, 4); kopf.Children.Add(c); }
        DockPanel.SetDock(kopf, Avalonia.Controls.Dock.Top); var sv = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Content = new Border { Padding = new Thickness(8, 4, 18, 16), Child = PwBlatt(f, PwInfoVon(f), s, 620, 980, "pw-gross") } };
        return PwKarte(new DockPanel { Children = { kopf, sv } }, "pw-gross-card").Also(b => b.Padding = new Thickness(12, 10, 0, 4));
    }

    // ───────────── rechts: Einstellungen und Ausführen ─────────────
    Border? _pwVerlustHost;
    void PwVerlustZeigen(ProgramDocument d) { if (_pwVerlustHost is { } h) (h.Child, h.IsVisible) = PwVorherSatz(d) is { Length: > 0 } t ? (new TextBlock { Name = "pw-verlust", Text = t, Foreground = BueroWarn, FontSize = 12, TextWrapping = TextWrapping.Wrap }, true) : (null, false); }

    Control PwLaufLeiste(ProgramDocument d)
    {
        var st = PwSt(d); var sp = new StackPanel { Name = "pw-run-box", Spacing = 6 };
        var run = new Button { Name = "pw-run-now", Content = "Ausführen", Padding = new Thickness(18, 8), FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, IsEnabled = st.Lauf is null && PwFiles(d).Count > 0 }; run.Classes.Add("accent");
        run.Click += (_, _) => ProgramRun(PwKey, () => PwStart(d)); _pwVerlustHost = new Border(); PwVerlustZeigen(d); sp.Children.Add(_pwVerlustHost); sp.Children.Add(run); _pwStandText = null;
        if (st.Lauf is { } l)
        {
            _pwStandText = new TextBlock { Name = "pw-stand", Text = l.Stand + " …", Tag = l, Foreground = Text, FontSize = 12, TextWrapping = TextWrapping.Wrap }; AutomationProperties.SetLiveSetting(_pwStandText, AutomationLiveSetting.Polite);
            sp.Children.Add(new ProgressBar { IsIndeterminate = true, Height = 4 }); sp.Children.Add(_pwStandText); sp.Children.Add(PwKnopf("pw-cancel", "Abbrechen", "Arbeit abbrechen", () => PwAbbrechen(d)));
        }
        return sp;
    }

    ComboBox PwCombo(ProgramDocument d, string key, string name, IReadOnlyList<(string Id, string Name)> items, string label) => BueroCombo(PwKey, name, items, d.Text(key), v => d.Set(key, v, label)).Also(c => { c.HorizontalAlignment = HorizontalAlignment.Stretch; AutomationProperties.SetName(c, label); });
    CheckBox PwCheck(ProgramDocument d, string key, string name, string label)
    {
        var c = new CheckBox { Name = name, Content = label, IsChecked = PwBool(d, key), FontSize = 12 };
        c.IsCheckedChanged += (_, _) => { if ((c.IsChecked == true) != PwBool(d, key)) ProgramRun(PwKey, () => d.Set(key, c.IsChecked == true, label)); }; return c;
    }
    /// <summary>Feld einer Einstellung: offene Eingaben gehen auf keinem Weg verloren (Speichern, Ausführen, Wechsel, Schließen).</summary>
    Control PwFeld(ProgramDocument d, string key, string name, string label, string hint) => BueroLabeled(label, BueroBox(name, d.Text(key), hint, v =>
    {
        if (v == d.Text(key)) return; d.Set(key, v, label); ProgramGeaendert(PwKey, d);
        if (d.Text("tool") == "teilen") NachKlick(() => { if (_pwDoc == d && ProgramActive(PwKey) == d && CurrentView == PwKey && _pwMitteHost is { } m) m.Child = PwMitte(d); });
    }).Also(t => { t.Width = double.NaN; AutomationProperties.SetName(t, label); }));

    /// <summary>Einstellungen des gewählten Werkzeugs.</summary>
    Control PwOptions(ProgramDocument d)
    {
        var w = new StackPanel { Name = "pw-options", Spacing = 8 };
        switch (d.Text("tool"))
        {
            case "teilen":
                w.Children.Add(BueroLabeled("Teilen", PwCombo(d, "splitMode", "pw-split-mode", [("bereiche", "Nach Bereichen"), ("alle", "Alle n Seiten")], "Teilen")));
                w.Children.Add(d.Text("splitMode") == "alle" ? PwFeld(d, "every", "pw-every", "Seiten je Datei", "1") : PwFeld(d, "ranges", "pw-ranges", "Bereiche, je Datei durch ; getrennt", "1-3; 4-z"));
                w.Children.Add(P("Unter jeder Seite steht, in welche Datei sie kommt. Rechtsklick auf eine Seite: „Hier trennen“ (bei einer PDF in der Liste).", Muted, 11));
                break;
            case "komprimieren": w.Children.Add(BueroLabeled("Stufe", PwCombo(d, "level", "pw-level", [.. CompressLevel.All.Select(l => (l.Id, l.Name))], "Stufe"))); break;
            case "wasserzeichen":
                w.Children.Add(PwFeld(d, "wmText", "pw-wm-text", "Text", "VERTRAULICH")); w.Children.Add(PwFeld(d, "wmOpacity", "pw-wm-opacity", "Deckkraft in %", "18")); w.Children.Add(PwFeld(d, "wmPages", "pw-wm-pages", "Seiten (leer = alle)", "z. B. 1-3,5"));
                break;
            case "stempel":
                w.Children.Add(PwFeld(d, "stampText", "pw-stamp-text", "Stempeltext", "GEPRÜFT")); w.Children.Add(BueroLabeled("Ecke", PwCombo(d, "stampPos", "pw-stamp-pos", PdfTools.Positions, "Ecke"))); w.Children.Add(PwCheck(d, "stampDate", "pw-stamp-date", "Mit Datum"));
                w.Children.Add(P("Der Stempel kommt auf die erste Seite jeder Datei.", Muted, 11));
                break;
            case "seitenzahlen":
                w.Children.Add(PwFeld(d, "numFormat", "pw-num-format", "Format ({n} = Seite, {N} = alle)", "Seite {n} von {N}")); w.Children.Add(BueroLabeled("Lage", PwCombo(d, "numPos", "pw-num-pos", PdfTools.Positions, "Lage")));
                w.Children.Add(PwFeld(d, "numStart", "pw-num-start", "Erste Zahl", "1")); w.Children.Add(PwCheck(d, "numSkipFirst", "pw-num-skip", "Deckblatt ohne Zahl"));
                break;
            case "metadaten":
                w.Children.Add(BueroLabeled("Was tun?", PwCombo(d, "metaMode", "pw-meta-mode", [("setzen", "Angaben setzen"), ("entfernen", "Alle Angaben entfernen")], "Metadaten")));
                if (d.Text("metaMode") != "entfernen") foreach (var (k, n) in PdfTools.MetaNames.Where(m => m.Key is "Title" or "Author" or "Subject" or "Keywords")) w.Children.Add(PwFeld(d, "meta" + k, "pw-meta-" + k.ToLowerInvariant(), n, n));
                break;
            case "passwort":
                w.Children.Add(BueroLabeled("Was tun?", PwCombo(d, "pwMode", "pw-pw-mode", [("setzen", "Passwort setzen"), ("entfernen", "Bekanntes Passwort entfernen")], "Passwort")));
                var st = PwSt(d); var pw = new TextBox { Name = "pw-password", PasswordChar = '•', Text = st.Passwort, PlaceholderText = "Passwort" }; AutomationProperties.SetName(pw, "Passwort"); pw.TextChanged += (_, _) => st.Passwort = pw.Text ?? ""; // nur im Speicher, an diesem Dokument
                w.Children.Add(BueroLabeled("Passwort (wird nicht gespeichert)", pw));
                break;
            case "bilder": w.Children.Add(BueroLabeled("Seitengröße", PwCombo(d, "imgSize", "pw-img-size", [("a4", "A4 (Bild eingepasst)"), ("bild", "So groß wie das Bild")], "Seitengröße"))); break;
        }
        return w;
    }

    /// <summary>Angaben zur ersten PDF und gute Hinweise – zugeklappt; Metadaten werden erst beim Aufklappen im Hintergrund gelesen.</summary>
    Control PwAngaben(ProgramDocument d)
    {
        var sp = new StackPanel { Name = "pw-props", Spacing = 6 }; var f = PwFiles(d).FirstOrDefault(x => !PwIsImage(x)); var meta = new StackPanel { Spacing = 3 }; var info = f is null ? null : PwInfoVon(f);
        sp.Children.Add(H("Datei", 13)); sp.Children.Add(f is null ? P("Noch keine PDF in der Liste.", Muted, 11) : P($"{ConKappen(Path.GetFileName(f))}\n{info?.Text ?? "wird gelesen …"}", null, 11)); sp.Children.Add(meta);
        sp.Children.Add(H("Gut zu wissen", 13));
        sp.Children.Add(P("• Jede Aktion schreibt eine neue Datei – das Original bleibt.\n• Schwärzen entfernt den Inhalt wirklich: die Seite wird dabei zum Bild (nicht mehr durchsuchbar).\n• Komprimieren misst nach: wird es nicht kleiner, bekommst du eine Kopie und einen Hinweis.\n• Passwörter werden nirgends gespeichert.", Muted, 11));
        sp.Children.Add(H("Ergebnis-Ordner", 13)); sp.Children.Add(P(Path.Combine(WorkFolder("PDF-Werkstatt"), "Ergebnisse"), Muted, 11));
        var ex = new Expander { Name = "pw-props-auf", Header = "Angaben zur Datei und Hinweise", FontSize = 12, HorizontalAlignment = HorizontalAlignment.Stretch, Content = sp }; var gelesen = false;
        ex.Expanded += (_, _) =>
        {
            if (gelesen || f is null || info?.Zustand != "ok") return; gelesen = true; meta.Children.Add(P("Metadaten werden gelesen …", Muted, 11));
            _ = Task.Run(() =>
            {
                var l = new List<string>();
                try { var (m, xmp) = PdfTools.ReadMeta(f); foreach (var (k, n) in PdfTools.MetaNames) if (m.TryGetValue(k, out var v)) l.Add($"{n}: {KreativSafeKurz(v)}"); if (l.Count == 0 && !xmp) l.Add("Keine Metadaten."); if (xmp) l.Add("Dazu XMP-Angaben (unsichtbar im Dokument)."); }
                catch (Exception e) when (e is not OutOfMemoryException) { l.Clear(); l.Add("Die Metadaten lassen sich nicht lesen."); }
                _ui.Post(() => { meta.Children.Clear(); meta.Children.Add(H("Metadaten", 12)); foreach (var z in l) meta.Children.Add(P(z, null, 11)); });
            });
        };
        return ex;
    }
    static string KreativSafeKurz(string s) => s.Length > 400 ? s[..400] + " …" : s;

    // ───────────── Schwärzen ─────────────
    /// <summary>Schwärzen: Seite groß, Balken mit der Maus ziehen; gesetzte Balken schwarz, mit ✕ entfernbar.</summary>
    Control PwRedactView(ProgramDocument d, string file)
    {
        var info = PwInfoVon(file); if (info is null) return P("Datei wird gelesen …", Muted, 12); if (info.Zustand != "ok") return P(info.Zustand == "geschuetzt" ? "Diese PDF ist mit Passwort geschützt. Erst mit „Passwort“ entsperren." : info.Text, Muted, 12);
        var count = info.Seiten; var page = Math.Clamp((int)Math.Clamp(d.Number("redactPage"), 0, 1e6), 0, count - 1); var (pw, ph) = info.Masse![page];
        const double scale = 1.1; // Bildschirm-Pixel je Punkt
        if (!(pw is > 0 and < 5000 && ph is > 0 and < 5000)) return P("Diese Seite hat ein ungewöhnliches Format und lässt sich hier nicht schwärzen.", Muted, 12);
        var sp = new StackPanel { Spacing = 6 }; var boxes = PwBoxes(d);
        sp.Children.Add(new WrapPanel { Children = { H("Schwärzen", 14), PwKnopf("pw-redact-prev", "◀", "Vorige Seite", () => d.Data["redactPage"] = page - 1, page > 0).Also(b => b.Margin = new Thickness(10, 0, 6, 0)), new TextBlock { Text = $"Seite {page + 1} von {count}", Foreground = Muted, VerticalAlignment = VerticalAlignment.Center },
            PwKnopf("pw-redact-next", "▶", "Nächste Seite", () => d.Data["redactPage"] = page + 1, page < count - 1).Also(b => b.Margin = new Thickness(6, 0, 10, 0)), new TextBlock { Text = $"{boxes.Count} Balken", Foreground = Text, VerticalAlignment = VerticalAlignment.Center } } });
        sp.Children.Add(P("Mit gedrückter Maustaste einen Rahmen über die Stelle ziehen. Beim Ausführen wird jede Seite mit Balken zum Bild – der Text darunter ist danach wirklich entfernt (nicht nur überdeckt).", Muted, 11).Also(t => { t.MaxWidth = 560; t.HorizontalAlignment = HorizontalAlignment.Left; }));
        sp.Children.Add(P(PdfBestand.SchwaerzHinweis + " Ausgefüllte Felder bleiben als fester Inhalt sichtbar, wenn die PDF ihr Aussehen enthält, sonst fehlen sie im Ergebnis.", Muted, 11).Also(t => { t.Name = "pw-redact-hinweis"; t.MaxWidth = 560; t.HorizontalAlignment = HorizontalAlignment.Left; }));
        var canvas = new Canvas { Name = "pw-redact-canvas", Width = pw * scale, Height = ph * scale, Background = Brushes.White, Cursor = new Cursor(StandardCursorType.Cross), ClipToBounds = true };
        var img = new Image { Width = pw * scale, Height = ph * scale, Stretch = Stretch.Fill, IsHitTestVisible = false }; canvas.Children.Add(img); PwBilder.Holen(img, file, info.Stand, page, 0, (int)(pw * scale * 1.5), (int)(ph * scale * 1.5), _ => { });
        for (var bi = 0; bi < boxes.Count; bi++)
        {
            var b = boxes[bi]; if (b.Page != page || !(b.W is > 0 and < 10000 && b.H is > 0 and < 10000)) continue; var ziel = b;
            var r = new Border { Name = $"pw-box-{bi}", Width = b.W * scale, Height = b.H * scale, Background = Brush.Parse("#E6000000"), BorderBrush = Brush.Parse("#D4A84B"), BorderThickness = new Thickness(1) };
            var del = new Button { Name = $"pw-box-del-{bi}", Content = "✕", FontSize = 10, Padding = new Thickness(4, 0), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Foreground = Brushes.White }; SimpleWords.Keep(del); AutomationProperties.SetName(del, $"Balken {bi + 1} entfernen");
            del.Click += (_, _) => ProgramRun(PwKey, () => { var k = PwBoxes(d).IndexOf(ziel); if (k >= 0) d.Edit("Balken entfernen", x => { if (x["boxes"] is JsonArray a && k < a.Count) a.RemoveAt(k); }); }); // am Balken festgemacht, nicht an der Nummer
            r.Child = del; Canvas.SetLeft(r, b.X * scale); Canvas.SetTop(r, b.YTop * scale); canvas.Children.Add(r);
        }
        Point? start = null; Rectangle? rubber = null;
        canvas.PointerPressed += (_, e) =>
        {
            if (e.Source is Button || !e.GetCurrentPoint(canvas).Properties.IsLeftButtonPressed) return;
            start = e.GetPosition(canvas); rubber = new Rectangle { Stroke = Brush.Parse("#D4A84B"), StrokeThickness = 1.5, Fill = Brush.Parse("#66000000"), IsHitTestVisible = false };
            Canvas.SetLeft(rubber, start.Value.X); Canvas.SetTop(rubber, start.Value.Y); canvas.Children.Add(rubber); e.Pointer.Capture(canvas); e.Handled = true;
        };
        canvas.PointerMoved += (_, e) =>
        {
            if (start is not { } s || rubber is null) return; var p = e.GetPosition(canvas);
            Canvas.SetLeft(rubber, Math.Min(s.X, p.X)); Canvas.SetTop(rubber, Math.Min(s.Y, p.Y)); rubber.Width = Math.Abs(p.X - s.X); rubber.Height = Math.Abs(p.Y - s.Y);
        };
        canvas.PointerReleased += (_, e) =>
        {
            if (start is not { } s) return; var p = e.GetPosition(canvas); start = null; if (rubber is { } alt) canvas.Children.Remove(alt); rubber = null; e.Pointer.Capture(null);
            double x0 = Math.Clamp(Math.Min(s.X, p.X), 0, canvas.Width), y0 = Math.Clamp(Math.Min(s.Y, p.Y), 0, canvas.Height), x1 = Math.Clamp(Math.Max(s.X, p.X), 0, canvas.Width), y1 = Math.Clamp(Math.Max(s.Y, p.Y), 0, canvas.Height);
            ProgramRun(PwKey, () => PwAddBox(d, page, x0 / scale, y0 / scale, (x1 - x0) / scale, (y1 - y0) / scale));
        };
        sp.Children.Add(new Border { BorderBrush = PwBlattRand, BorderThickness = new Thickness(1), BoxShadow = BoxShadows.Parse("0 4 14 0 #66000000"), HorizontalAlignment = HorizontalAlignment.Left, Child = canvas });
        return sp;
    }

    // ───────────── Vergleichen ─────────────
    Control PwCompareView(PdfCompare c)
    {
        var sp = new StackPanel { Name = "pw-compare", Spacing = 2 }; const int Max = 600; var hell = ThemeIsLight;
        sp.Children.Add(H(c.Identical ? "Vergleich: Der Text ist gleich" : $"Vergleich: {c.Removed} Zeilen nur in A, {c.Added} nur in B, {c.Same} gleich", 14));
        foreach (var l in c.Lines.Take(Max))
        {
            var (bg, fg, mark) = l.Op switch { '+' => ("#2216A34A", hell ? "#166534" : "#86EFAC", $"+ B S.{l.PageB}"), '−' => ("#22DC2626", hell ? "#991B1B" : "#FCA5A5", $"− A S.{l.PageA}"), _ => ("#00000000", "", $"  S.{l.PageA}/{l.PageB}") };
            var f = fg.Length == 0 ? Muted : Brush.Parse(fg);
            sp.Children.Add(new Border { Background = Brush.Parse(bg), Padding = new Thickness(6, 1), Child = new Grid { ColumnDefinitions = new ColumnDefinitions("90,*"), Children = {
                new TextBlock { Text = mark, Foreground = f, FontSize = 11, FontFamily = new FontFamily("Cascadia Code, Consolas, monospace") }, Pos(new TextBlock { Text = l.Text.Length > 2000 ? l.Text[..2000] + " …" : l.Text, Foreground = f, FontSize = 12, TextWrapping = TextWrapping.Wrap }, 1) } } });
        }
        if (c.Lines.Count > Max) sp.Children.Add(P($"Hier stehen die ersten {Max} von {c.Lines.Count} Zeilen. Alle Unterschiede stehen in der Textdatei unter „Ergebnisse“.", Muted, 11.5));
        return sp;
    }
}
