using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Trendo.Core.Buero;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0829a: Arbeitsfläche „Karten“ – Seiten, freie Elemente im gemeinsamen <see cref="VectorEditor"/>, Bibliothek links, Ebenen, Gästeliste und Umschläge.
/// Fläche, Vorschau und Druck-PDF zeichnen dasselbe Dokument aus <see cref="KartenKit.SeiteDoc"/>.</summary>
public partial class MainWindow
{
    static readonly Dictionary<string, Bitmap> CardBitmaps = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Foto für die Anzeige auf höchstens 1600 Pixel verkleinert; ins PDF geht immer das Original.</summary>
    static Bitmap? CardBitmap(string pfad)
    {
        if (Dokumentdatei.Bild(pfad) is not { } file || !File.Exists(file)) return null;
        try
        {
            var key = file + "|" + File.GetLastWriteTimeUtc(file).Ticks;
            if (CardBitmaps.TryGetValue(key, out var b)) return b;
            if (CardBitmaps.Count > 12) CardBitmaps.Clear();
            int breite; using (var codec = SkiaSharp.SKCodec.Create(file)) breite = codec?.Info.Width ?? 0;
            using var s = File.OpenRead(file);
            return CardBitmaps[key] = breite > 1600 ? Bitmap.DecodeToWidth(s, 1600) : new Bitmap(s);
        }
        catch (Exception e) when (e is IOException or ArgumentException or InvalidOperationException or NotSupportedException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Hintergrundbild der Seite, am Endformat abgeschnitten – dieselbe Lage wie im Druck-PDF.</summary>
    static Control? CardUnderlay(Karte k, string page)
    {
        var s = k.Seite(page); var f = KartenKit.Format(k.Format);
        if (s.Bild.Length > 0 && Dokumentdatei.BildGrund(s.Bild) is { } grund) // T-0829a2: nicht geöffnet – das steht dort, wo das Bild wäre (unten, damit die Texte der Karte frei bleiben)
        {
            var (r, _) = KartenKit.Bildlage(k, page, 100, 100); double breit = Math.Min(f.W * 10 - 80, r.W), hoch = Math.Min(breit * 0.5, f.H * 2.5);
            var h = SatzBlatt.Bildhinweis("cards-bild-hinweis", "Hintergrundbild nicht geöffnet", grund, breit, hoch);
            Canvas.SetLeft(h, r.X + (r.W - breit) / 2); Canvas.SetTop(h, Math.Min(r.Y + r.H, f.H * 10) - hoch - 40); return new Canvas { Width = f.W * 10, Height = f.H * 10, IsHitTestVisible = false, Children = { h } };
        }
        if (CardBitmap(s.Bild) is not { } bmp) return null;
        var (a, b) = KartenKit.Bildlage(k, page, bmp.PixelSize.Width, bmp.PixelSize.Height);
        var img = new Image { Source = bmp, Stretch = Stretch.Fill, Width = b.W, Height = b.H };
        Canvas.SetLeft(img, b.X - a.X); Canvas.SetTop(img, b.Y - a.Y);
        var feld = new Canvas { Width = a.W, Height = a.H, ClipToBounds = true, Children = { img } };
        Canvas.SetLeft(feld, a.X); Canvas.SetTop(feld, a.Y);
        return new Canvas { Width = f.W * 10, Height = f.H * 10, ClipToBounds = true, IsHitTestVisible = false, Children = { feld } };
    }

    /// <summary>Seite verkleinert (Seitenstreifen, Vorlagen) – dieselben Formen wie auf der Arbeitsfläche.</summary>
    static Control CardThumb(Karte k, string page, double height)
    {
        var doc = KartenKit.SeiteDoc(k, page); var stage = new Panel { Width = doc.W, Height = doc.H, ClipToBounds = true, Background = Brush.Parse(doc.Background) };
        if (CardUnderlay(k, page) is { } u) stage.Children.Add(u);
        var shapes = new Canvas { Width = doc.W, Height = doc.H, ClipToBounds = true };
        foreach (var s in doc.Shapes) { VectorRender.FitText(s); shapes.Children.Add(VectorRender.Build(s)); }
        stage.Children.Add(shapes);
        return new Viewbox { Width = height * doc.W / doc.H, Height = height, Child = stage, IsHitTestVisible = false };
    }

    /// <summary>Geänderte Seite übernehmen (ein Rückgängig-Schritt).</summary>
    void CardSave(ProgramDocument d, VDoc v, string label, string? seite = null) { var page = seite ?? CardPage(d); CardChange(d, label, k => KartenKit.SeiteSetzen(k, page, v)); }

    /// <summary>T-0829a2: eine Zahl, die nicht passt, sagt es – vorher blieb sie stehen und galt nicht.</summary>
    void CardZahlFehler(string feld, double min, double max) => ProgramRun(CardKey, () => throw new FormatException($"„{feld}“ braucht eine Zahl von {min.ToString("0.#", De)} bis {max.ToString("0.#", De)}."));

    /// <summary>Gewählte Elemente ändern, ohne die Seite neu aufzubauen – das Eingabefeld rechts behält den Cursor.</summary>
    public void CardSelChange(ProgramDocument d, IReadOnlyCollection<string> ids, string label, Action<VShape> f)
    {
        var k = CardOf(d); var v = KartenKit.SeiteDoc(k, CardPage(d)); var any = false;
        foreach (var s in v.Shapes.Where(s => ids.Contains(s.Id)))
        {
            f(s); any = true;
            if (s.Kind == "text") { s.Shown = KartenKit.Anzeige(s.Text, k); VectorRender.FitText(s); }
        }
        if (!any) return;
        CardSave(d, v, label); CardLive(d);
    }

    readonly Dictionary<string, Border> _cardThumbs = [];
    Border? _cardFindings, _cardInspector, _cardLayers;

    /// <summary>Fläche, Seitenvorschau und Prüfung nachziehen – ohne Neuaufbau.</summary>
    void CardLive(ProgramDocument d)
    {
        ProgramGeaendert(CardKey, d); if (ProgramActive(CardKey) != d) return; // T-0829a2: nie über das sichtbare Dokument zeichnen
        var k = CardOf(d); var page = CardPage(d);
        if (VecEditors.TryGetValue(CardKey, out var ed) && ed.IsAttachedToVisualTree()) ed.ShowDoc(KartenKit.SeiteDoc(k, page));
        foreach (var (id, host) in _cardThumbs) if (host.IsAttachedToVisualTree()) host.Child = CardThumb(k, id, 64);
        if (_cardFindings is { } fh && fh.IsAttachedToVisualTree()) fh.Child = BueroFindings("cards-findings", KartenKit.Pruefen(k), "Bereit zum Drucken.");
    }

    static string CardView(ProgramDocument d) => d.Text("ansicht", "karte") == "gaeste" ? "gaeste" : "karte";
    static void CardShowPage(ProgramDocument d) => d.Data["ansicht"] = "karte";
    public void CardSelect(ProgramDocument d, params string[] ids)
    {
        var st = VecState(d); st.Selected.Clear(); st.Selected.UnionWith(ids); st.Tool = "select"; CardSyncSel(d);
    }
    /// <summary>„sel“ im Dokument = Nummer des ersten gewählten Elements (−1 = nichts).</summary>
    void CardSyncSel(ProgramDocument d)
    {
        var sel = VecState(d).Selected; var v = KartenKit.SeiteDoc(CardOf(d), CardPage(d));
        d.Data["sel"] = v.Shapes.FindIndex(s => sel.Contains(s.Id));
    }

    Control CardWorkspace(ProgramDocument d)
    {
        var k = CardOf(d); var page = CardPage(d); var view = CardView(d);
        Button Umschalter(string id, string label)
        {
            var on = id == view;
            var b = new Button { Name = "cards-view-" + id, Content = label, Padding = new Thickness(16, 6), Margin = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center, CornerRadius = new CornerRadius(8), FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal,
                Background = on ? Brush.Parse("#33C9A227") : Brushes.Transparent, BorderBrush = on ? Accent : PaneEdge, BorderThickness = new Thickness(1), Foreground = Text };
            AutomationProperties.SetName(b, label + (on ? " (gewählt)" : ""));
            b.Click += (_, _) => { d.Data["ansicht"] = id; Show(CardKey); };
            return b;
        }
        var head = new WrapPanel { Name = "cards-head", Margin = new Thickness(0, 0, 0, 6), Children = { Umschalter("karte", "Karte"), Umschalter("gaeste", $"Gästeliste ({k.Gaeste.Count})") } };
        DockPanel.SetDock(head, Avalonia.Controls.Dock.Top);
        var root = new DockPanel { Name = "cards-work", Margin = new Thickness(2, 0, 2, 2), Children = { head } };
        root.Children.Add(view == "gaeste" ? new ScrollViewer { Name = "cards-guests-scroll", Content = CardGuests(d, k) } : CardCanvas(d, k, page, head));
        return WorkSurface.Mark(root, "Kartenfläche mit frei beweglichen Elementen (wie Canva)");
    }

    Control CardCanvas(ProgramDocument d, Karte k, string page, WrapPanel head)
    {
        var f = KartenKit.Format(k.Format); var st = VecState(d);
        if (st.Grid is not (50 or 100)) st.Grid = 50;

        // Seiten als kleine Vorschau zum Anklicken
        _cardThumbs.Clear();
        var strip = new WrapPanel { Name = "cards-pages", Background = Brushes.Transparent, Margin = new Thickness(12, 0, 0, 0) };
        foreach (var (id, nm) in KartenKit.Seiten(k))
        {
            var pid = id; var on = id == page;
            var host = _cardThumbs[id] = new Border { Child = CardThumb(k, id, 64), HorizontalAlignment = HorizontalAlignment.Center, BorderBrush = on ? Accent : Brush.Parse("#44888888"), BorderThickness = new Thickness(on ? 2 : 1) };
            var b = new Button { Name = "cards-page-" + id, Padding = new Thickness(5, 3), Margin = new Thickness(0, 0, 4, 0), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                Content = new StackPanel { Spacing = 2, Children = { host, new TextBlock { Text = nm, Foreground = on ? Text : Muted, FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center } } } };
            AutomationProperties.SetName(b, nm + (on ? " (gewählt)" : ""));
            b.Click += (_, _) => { d.Data["page"] = pid; CardSelect(d); Show(CardKey); };
            strip.Children.Add(b);
        }
        head.Children.Add(strip);
        // T-0705: auf die Seitenleiste gezogen = Hintergrundbild der gewählten Seite; CSV = Gästeliste einlesen. Auf der Karte selbst wird das Foto ein freies Element.
        // (durchsichtiger Hintergrund: auch die Lücken zwischen den Seiten nehmen das Foto an)
        BueroFileDrop(strip, CardKey, BueroExt(".jpg", ".jpeg", ".png", ".csv", ".txt"), "ein Foto (JPG, PNG) oder eine Gästeliste (CSV)", CardDropFiles);

        long schritt = 0;
        var ed = new VectorEditor(KartenKit.SeiteDoc(k, page), st, (v, label) => ProgramRun(CardKey, () => { CardSave(d, v, label, page); CardSyncSel(d); }), "cards-vec", compact: true, underlay: CardUnderlay(k, page))
        {
            Zwischenstand = (v, label, zu) =>
            {
                var kk = CardOf(d); KartenKit.SeiteSetzen(kk, page, v); var j = kk.ToJson(); schritt = d.EditWeiter(label, x => x["karte"] = j, schritt);
                if (!zu) { ProgramGeaendert(CardKey, d); return; }
                schritt = 0; if (CardPage(d) == page) CardSyncSel(d); CardLive(d);
                if (_cardInspector?.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == "cards-t-text") is { } tb && v.Find(st.Selected.FirstOrDefault() ?? "") is { } s0) BueroSetzen(tb, s0.Text);
                NachKlick(() => { if (_cardLayers is { } lh && lh.IsAttachedToVisualTree() && ProgramActive(CardKey) == d) lh.Child = CardLayers(d); });
            },
            SmartSnap = true, NudgeStep = 10, InlineText = true, ShownText = t => KartenKit.Anzeige(t, CardOf(d)),
            Guides = [(new Rect(40, 40, f.W * 10 - 80, f.H * 10 - 80), "#16A34A", true)],
            Created = s =>
            {
                if (s.Kind != "text") return;
                s.Wrap = true; s.W = Math.Min(600, f.W * 10 - 160); s.Font = "Georgia"; s.Anchor = "middle"; s.LineH = 1.25; s.FontSize = 14 * KartenKit.PtE; s.Fill = CardInk(k, page);
            },
        };
        ed.Rerender = () => Show(CardKey);
        ed.DropFiles = (files, x, y) => ProgramRun(CardKey, () =>
        {
            var listen = files.Where(p => Path.GetExtension(p).ToLowerInvariant() is ".csv" or ".txt").ToList(); if (listen.Count > 0) { CardDropFiles(d, listen); return; }
            _ = BilderEinfuegen(CardKey, d, files, BildEinsatz.Seite, g =>
            {
                var v = KartenKit.SeiteDoc(CardOf(d), page); var ids = VecImport(v, g, x, y); CardSave(d, v, g.Count == 1 ? "Bild eingesetzt" : $"{g.Count} Bilder eingesetzt", page); if (CardPage(d) == page) CardSelect(d, [.. ids]);
            });
        });
        VecEditors[CardKey] = ed;
        ed.SelectionChanged += () =>
        {
            CardSyncSel(d);
            if (_cardInspector is { } host && host.IsAttachedToVisualTree()) host.Child = CardInspector(d);
            if (_cardLayers is { } lh && lh.IsAttachedToVisualTree()) lh.Child = CardLayers(d);
        };
        // „Einfach“ klappt die Eigenschaften ein: wer ein Element anklickt, will es bearbeiten – dann öffnen sie sich
        ed.Surface.AddHandler(InputElement.PointerReleasedEvent, (_, _) =>
        {
            if (!SimpleCollapsed(CardKey) || st.Selected.Count == 0 || ed.OpenText is not null) return;
            UiThread.Post(() => { if (ProgramActive(CardKey) == d && SimpleCollapsed(CardKey) && ed.IsAttachedToVisualTree() && ed.OpenText is null) { ProgramShowProperties(CardKey); Show(CardKey); } });
        }, RoutingStrategies.Bubble, handledEventsToo: true);

        var info = new TextBlock { Name = "cards-legend", Text = $"{KartenKit.Seiten(k).First(s => s.Id == page).Name} · {f.Name} · {f.W:0} × {f.H:0} mm" + (f.Klapp ? $" · Druckbogen {f.FlatW:0} × {f.H:0} mm" : "") + " · grün gestrichelt: 4 mm Sicherheitsabstand", Foreground = Muted, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 4, 0, 0) };
        DockPanel.SetDock(info, Avalonia.Controls.Dock.Bottom);
        var mitte = new DockPanel { Children = { info, new Border { Name = "cards-canvas", Child = ed } } };
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,10,*"), Children = { CardLibrary(d, k, page), mitte } }; Grid.SetColumn(mitte, 2);
        return g;
    }

    void CardDropFiles(ProgramDocument d, List<string> files)
    {
        foreach (var file in files)
            if (Path.GetExtension(file).ToLowerInvariant() is ".csv" or ".txt") CardImportCsv(d, file); else _ = BilderEinfuegen(CardKey, d, [file], BildEinsatz.Seite, g => CardSetImage(d, g[0]));
    }

    /// <summary>Schriftfarbe, die auf dieser Seite lesbar ist.</summary>
    static string CardInk(Karte k, string page)
    {
        var bg = k.Seite(page).Hintergrund is { } h && KartenKit.IsHex(h) ? h : KartenKit.IsHex(k.Hintergrund) ? k.Hintergrund : "#FFFFFF";
        return KartenKit.Kontrast("#1F2937", bg) >= 4.5 ? "#1F2937" : "#FFFFFF";
    }

    // ---------- links: Vorlagen, Text, Bilder, Formen, Ebenen ----------

    static readonly (string Id, string Name, string Icon)[] CardTabs =
    [
        ("vorlagen", "Vorlagen", "M3,3H11V13H3ZM13,3H21V8H13ZM13,10H21V21H13ZM3,15H11V21H3Z"),
        ("text", "Text", "M5,4H19V8H17V6H13V18H15V20H9V18H11V6H7V8H5Z"),
        ("bilder", "Bilder", "M3,4H21V20H3ZM5,6V16L9,11L12,15L15,12L19,17V6Z"),
        ("formen", "Formen", "M3,3H12V12H3ZM16,10A6,6 0 1,0 16,22A6,6 0 1,0 16,10Z"),
        ("ebenen", "Ebenen", "M12,2L22,8L12,14L2,8ZM4.2,11.3L12,16L19.8,11.3L22,12.6L12,18.6L2,12.6Z"),
    ];

    Control CardLibrary(ProgramDocument d, Karte k, string page)
    {
        var tab = d.Text("lib", "vorlagen"); if (!CardTabs.Any(t => t.Id == tab)) tab = "vorlagen";
        var rail = new StackPanel { Name = "cards-lib-tabs", Spacing = 2, Width = 72 };
        foreach (var (id, nm, icon) in CardTabs)
        {
            var on = id == tab; var tid = id;
            var b = new Button { Name = "cards-lib-" + id, Padding = new Thickness(2, 7), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(0), Background = on ? Brush.Parse("#33C9A227") : Brushes.Transparent,
                Content = new StackPanel { Spacing = 3, Children = { new PathIcon { Data = Geometry.Parse(icon), Width = 18, Height = 18, Foreground = on ? Text : Muted }, new TextBlock { Text = nm, FontSize = 11, Foreground = on ? Text : Muted, HorizontalAlignment = HorizontalAlignment.Center } } } };
            AutomationProperties.SetName(b, nm + (on ? " (gewählt)" : ""));
            b.Click += (_, _) => { d.Data["lib"] = tid; Show(CardKey); };
            rail.Children.Add(b);
        }
        var body = new StackPanel { Name = "cards-lib", Spacing = 8, Width = 190 };
        _cardLayers = null;
        Button Wide(string name, string label, Action a, string tip = "") { var b = KrBtn(name, label, a, key: CardKey); b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Left; if (tip.Length > 0) ToolTip.SetTip(b, tip); return b; }
        switch (tab)
        {
            case "vorlagen":
                body.Children.Add(P("Andere Gestaltung wählen – Format, Gäste und Angaben bleiben.", Muted, 11));
                var tg = new WrapPanel();
                foreach (var v in KartenVorlagen.Alle)
                {
                    var b = new Button { Name = "cards-tpl-" + v.Id, Padding = new Thickness(4), Margin = new Thickness(0, 0, 4, 4), Width = 90, Background = Brushes.Transparent, BorderBrush = PaneEdge, BorderThickness = new Thickness(1), HorizontalContentAlignment = HorizontalAlignment.Center,
                        Content = new StackPanel { Spacing = 3, Children = { CardThumb(KartenVorlagen.Neu(v.Id), "vorne", 84).Also(x => x.HorizontalAlignment = HorizontalAlignment.Center), new TextBlock { Text = v.Name, FontSize = 11, Foreground = Text, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center } } } };
                    AutomationProperties.SetName(b, "Vorlage " + v.Name); ToolTip.SetTip(b, v.Name + " – " + v.Hint);
                    b.Click += (_, _) => ProgramRun(CardKey, () => CardApplyTemplate(d, v.Id));
                    tg.Children.Add(b);
                }
                body.Children.Add(tg);
                break;
            case "text":
                foreach (var (id, nm, pt, bold) in new[] { ("titel", "Überschrift", 28.0, true), ("unter", "Unterzeile", 18.0, false), ("fliess", "Fließtext", 12.0, false) })
                {
                    var b = Wide("cards-text-" + id, nm, () => CardAddElement(d, nm, (v, kk, p) => [CardTextShape(v, kk, p, nm, pt, bold)]));
                    b.FontSize = id == "titel" ? 19 : id == "unter" ? 15 : 12.5; b.FontWeight = bold ? FontWeight.Bold : FontWeight.Normal; body.Children.Add(b);
                }
                body.Children.Add(P("Angaben, die Trendo beim Drucken einsetzt:", Muted, 11));
                foreach (var (ph, nm) in new[] { ("{Name}", "Name des Gasts"), ("{Datum}", "Datum der Feier"), ("{Ort}", "Ort der Feier"), ("{AntwortBis}", "Antwort bis") })
                    body.Children.Add(Wide("cards-ph-" + ph.Trim('{', '}').ToLowerInvariant(), nm, () => CardAddElement(d, nm, (v, kk, p) => [CardTextShape(v, kk, p, ph, 14, false)]), "Fügt " + ph + " ein"));
                break;
            case "bilder":
                body.Children.Add(Wide("cards-free-image", "Bild auf die Karte …", () => _ = CardPickFree(d), "Frei verschieben, drehen und skalieren"));
                body.Children.Add(Wide("cards-img-back", "Bild als Hintergrund …", () => _ = CardPickImage(d), "Füllt die Seite bis in den Beschnitt"));
                body.Children.Add(P("Oder ein Foto aus dem Explorer direkt auf die Karte ziehen.", Muted, 11));
                break;
            case "formen":
                CardShapeTiles(d, body, Wide);
                break;
            default:
                _cardLayers = new Border { Child = CardLayers(d) }; body.Children.Add(_cardLayers);
                break;
        }
        var scroll = new ScrollViewer { Content = body, Padding = new Thickness(8, 2, 12, 2), HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        DockPanel.SetDock(rail, Avalonia.Controls.Dock.Left);
        return new Border { Name = "cards-left", BorderBrush = PaneEdge, BorderThickness = new Thickness(0, 0, 1, 0), Child = new DockPanel { Children = { rail, scroll } } };
    }

    void CardShapeTiles(ProgramDocument d, StackPanel body, Func<string, string, Action, string, Button> wide)
    {
        const string Ton = "#A8842C";
        Button Kachel(string name, string label, List<VShape> shapes, double w, double h, Action a)
        {
            var c = new Canvas { Width = w, Height = h }; foreach (var s in shapes) c.Children.Add(VectorRender.Build(s));
            var b = KrBtn(name, label, a, key: CardKey); b.Content = new Viewbox { Child = c, IsHitTestVisible = false, Stretch = Stretch.Uniform };
            b.Width = 58; b.Height = 54; b.Padding = new Thickness(5); b.Margin = new Thickness(0, 0, 4, 4); b.Background = Brushes.Transparent; b.BorderBrush = PaneEdge; b.BorderThickness = new Thickness(1); b.HorizontalContentAlignment = HorizontalAlignment.Center; b.VerticalContentAlignment = VerticalAlignment.Center;
            AutomationProperties.SetName(b, label); ToolTip.SetTip(b, label); return b;
        }
        var fg = new WrapPanel { Name = "cards-shapes" };
        foreach (var (kind, nm) in CardShapes)
            fg.Children.Add(Kachel("cards-shape-" + kind, nm, [CardShape(new VDoc { W = 400, H = 340 }, kind, Ton)], 400, 340, () => CardAddElement(d, nm, (v, _, _) => [CardShape(v, kind, "#C9A227")])));
        body.Children.Add(fg);
        body.Children.Add(P("Rahmen und Schmuck", Muted, 11));
        var zg = new WrapPanel { Name = "cards-ornaments" };
        foreach (var (id, nm) in KartenZier.Alle)
        {
            var ganz = id is "rahmen" or "doppelrahmen" or "ecken"; // füllen die Seite – die Kachel zeigt sie ganz, alles andere wird herangeholt
            zg.Children.Add(Kachel("cards-zier-" + id, nm, ganz ? KartenZier.Neu(id, 420, 500, Ton) : CardCrop(KartenZier.Neu(id, 1050, 1480, Ton)), ganz ? 420 : 400, ganz ? 500 : 340, () => CardAddOrnament(d, id)));
        }
        body.Children.Add(zg);
        body.Children.Add(P("Selbst zeichnen", Muted, 11));
        foreach (var t in VectorEditorState.Tools.Where(t => t.Id is "pen" or "nodes"))
        {
            var an = VecState(d).Tool == t.Id; var label = t.Id == "nodes" ? "Punkte bearbeiten" : t.Label;
            body.Children.Add(wide("cards-tool-" + t.Id, an ? label + " (an)" : label, () => VecState(d).Tool = an ? "select" : t.Id, t.Tip));
        }
    }

    /// <summary>Ornament für die Kachel auf 400 × 340 einpassen.</summary>
    static List<VShape> CardCrop(List<VShape> shapes)
    {
        var b = VectorKit.Bounds(shapes); var k = Math.Min(360 / Math.Max(1, b.W), 300 / Math.Max(1, b.H));
        foreach (var s in shapes)
        {
            VectorKit.Resize(s, 200 + (s.X - b.X - b.W / 2) * k, 170 + (s.Y - b.Y - b.H / 2) * k, s.W * k, s.H * k);
            if (s.StrokeW > 0) s.StrokeW = Math.Max(s.StrokeW * k, 10);
        }
        return shapes;
    }

    static readonly (string Kind, string Name)[] CardShapes = [("rect", "Rechteck"), ("ellipse", "Kreis"), ("line", "Linie"), ("star", "Stern"), ("polygon", "Vieleck")];
    static VShape CardShape(VDoc v, string kind, string farbe)
    {
        var (w, h) = kind switch { "rect" => (320.0, 220.0), "line" => (340.0, 0.0), _ => (260.0, 260.0) }; var linie = kind == "line";
        return new VShape { Id = VectorKit.NextId(v, kind), Kind = kind, Name = CardShapes.First(c => c.Kind == kind).Name, W = w, H = h, X = (v.W - w) / 2, Y = (v.H - h) / 2, Fill = linie ? "" : farbe, Stroke = linie ? farbe : "", StrokeW = linie ? 8 : 0, Nodes = linie ? [VNode.Corner(0, 0), VNode.Corner(w, 0)] : [] };
    }

    static VShape CardTextShape(VDoc v, Karte k, string page, string text, double pt, bool bold)
    {
        var s = new VShape { Id = VectorKit.NextId(v, "text"), Kind = "text", Text = text, Shown = KartenKit.Anzeige(text, k), Font = "Georgia", FontSize = pt * KartenKit.PtE, Bold = bold, Fill = CardInk(k, page), Wrap = true, LineH = 1.25, Anchor = "middle", X = 80, W = v.W - 160 };
        VectorKit.FitWrapped(s);
        // unter den untersten Text, wenn dort Platz ist – sonst in die Mitte
        var unten = v.Shapes.Where(x => x.Kind == "text" && !x.Hidden).Select(x => VectorKit.Bounds(x)).Select(b => b.Y + b.H).DefaultIfEmpty(0).Max();
        s.Y = unten > 0 && unten + s.H + 80 < v.H ? unten + 30 : (v.H - s.H) / 2;
        return s;
    }

    /// <summary>Elemente auf die Seite legen (oben auf, Rahmen ganz unten) und auswählen.</summary>
    public void CardAddElement(ProgramDocument d, string label, Func<VDoc, Karte, string, List<VShape>> make, bool unten = false)
    {
        CardShowPage(d);
        var k = CardOf(d); var page = CardPage(d); var v = KartenKit.SeiteDoc(k, page);
        var neu = make(v, k, page);
        if (unten) v.Shapes.InsertRange(0, neu); else v.Shapes.AddRange(neu);
        CardSave(d, v, label + " eingefügt"); CardSelect(d, [.. neu.Select(s => s.Id)]);
    }

    public void CardAddOrnament(ProgramDocument d, string id) =>
        CardAddElement(d, KartenZier.Alle.First(z => z.Id == id).Name, (v, _, _) =>
        {
            var neu = KartenZier.Neu(id, v.W, v.H, KartenKit.Kontrast("#C9A227", v.Background) >= 2 ? "#C9A227" : "#8A6A12");
            if (id is "rahmen" or "doppelrahmen" or "ecken" or "konfetti") return neu;
            // einzelner Schmuck: unter den untersten Text statt mitten darauf, solange dort Platz ist
            var b = VectorKit.Bounds(neu); var y = v.Shapes.Where(x => x.Kind == "text" && !x.Hidden).Select(x => VectorKit.Bounds(x)).Select(t => t.Y + t.H).DefaultIfEmpty(-1).Max() + 40;
            if (y > b.Y - b.H && y + b.H + 80 < v.H) foreach (var s in neu) s.Y += y - b.Y;
            return neu;
        }, unten: id is "rahmen" or "doppelrahmen" or "konfetti");

    public void CardApplyTemplate(ProgramDocument d, string id)
    {
        CardChange(d, "Vorlage " + KartenVorlagen.Alle.First(v => v.Id == id).Name, k =>
        {
            var n = KartenVorlagen.Anwenden(k, id);
            (k.Hintergrund, k.Vorne, k.InnenLinks, k.InnenRechts, k.Hinten, k.Datum, k.Ort, k.AntwortBis) = (n.Hintergrund, n.Vorne, n.InnenLinks, n.InnenRechts, n.Hinten, n.Datum, n.Ort, n.AntwortBis);
        });
        CardSelect(d); _progMsg[CardKey] = "Vorlage übernommen – mit „Rückgängig“ kommt deine Karte zurück.";
    }

    async Task CardPickFree(ProgramDocument d)
    {
        var f = await PickMediaFile("cards-free-image", "Bild für die Karte", ["*.jpg", "*.jpeg", "*.png", "*.svg"]);
        if (f is not null) await BilderEinfuegen(CardKey, d, [f], BildEinsatz.Seite, g => CardPlaceImage(d, g[0]));
    }
    public void CardPlaceImage(ProgramDocument d, string file)
    {
        if (!File.Exists(file)) throw new FileNotFoundException("Die Bilddatei gibt es nicht.", file);
        CardShowPage(d); var v = KartenKit.SeiteDoc(CardOf(d), CardPage(d)); var ids = VecImport(v, [file], v.W / 2, v.H / 2);
        CardSave(d, v, "Bild eingesetzt"); CardSelect(d, [.. ids]);
    }

    Control CardLayers(ProgramDocument d)
    {
        var v = KartenKit.SeiteDoc(CardOf(d), CardPage(d)); var sel = VecState(d).Selected;
        // eine Zeile je Element; was als Gruppe beisammen liegt (Schmuckecken, Konfetti), steht in einer Zeile. Oben = vorne.
        var zeilen = new List<List<VShape>>();
        foreach (var s in Enumerable.Reverse(v.Shapes))
            if (s.Group.Length > 0 && zeilen.Count > 0 && zeilen[^1][0].Group == s.Group) zeilen[^1].Insert(0, s); else zeilen.Add([s]);
        var n = zeilen.Count;
        var sp = new StackPanel { Spacing = 6, Children = { P("Oben in der Liste liegt vorne. Am Griff ziehen ändert die Reihenfolge.", Muted, 11) } };
        if (n == 0) { sp.Children.Add(P("Diese Seite ist noch leer.", Muted, 12)); return sp; }
        var list = new SortierListe("cards-layers")
        {
            Verschoben = (a, b) => ProgramRun(CardKey, () => { var z = zeilen[a]; zeilen.RemoveAt(a); zeilen.Insert(b, z); var jetzt = KartenKit.SeiteDoc(CardOf(d), CardPage(d)); var folge = Enumerable.Reverse(zeilen).SelectMany(x => x).Select(x => x.Id).ToList(); jetzt.Shapes = [.. jetzt.Shapes.OrderBy(x => folge.IndexOf(x.Id) is >= 0 and var o ? o : int.MaxValue)]; CardSave(d, jetzt, "Reihenfolge"); CardSyncSel(d); }),
        };
        for (var i = 0; i < n; i++)
        {
            var zeile = zeilen[i]; var s = zeile[0]; var name = zeile.Count > 1 ? $"{CardName(s)} ({zeile.Count})" : CardName(s); var nr = i;
            var pick = new Button { Name = $"cards-layer-{i}", Content = new TextBlock { Text = name, FontSize = 12, Foreground = s.Hidden ? Muted : Text, TextTrimming = TextTrimming.CharacterEllipsis }, Padding = new Thickness(4, 5), Background = Brushes.Transparent, BorderThickness = new Thickness(0), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left };
            AutomationProperties.SetName(pick, name + " wählen"); ToolTip.SetTip(pick, name);
            pick.Click += (_, _) => { CardSelect(d, [.. zeile.Select(x => x.Id)]); ProgramShowProperties(CardKey); Show(CardKey); };
            bool aus = s.Hidden, zu = s.Locked;
            Button Schalter(string nm, string icon, bool on, string tip, Action<VShape> set, string label)
            {
                var b = new Button { Name = $"cards-layer-{nr}-{nm}", Content = new PathIcon { Data = Geometry.Parse(icon), Width = 14, Height = 14, Foreground = on ? Text : Muted, Opacity = on ? 1 : 0.55 }, Padding = new Thickness(5), Background = Brushes.Transparent, BorderThickness = new Thickness(0) }; SimpleWords.Keep(b);
                ToolTip.SetTip(b, tip); AutomationProperties.SetName(b, name + ": " + tip);
                b.Click += (_, _) => ProgramRun(CardKey, () => { var ids = zeile.Select(x => x.Id).ToHashSet(); var jetzt = KartenKit.SeiteDoc(CardOf(d), CardPage(d)); foreach (var x in jetzt.Shapes.Where(x => ids.Contains(x.Id))) set(x); CardSave(d, jetzt, label); }); // frisch lesen: der Text kann gerade erst dazugekommen sein
                return b;
            }
            var auge = Schalter("auge", "M12,5C7,5 3,8 1.5,12C3,16 7,19 12,19C17,19 21,16 22.5,12C21,8 17,5 12,5ZM12,8A4,4 0 1,1 12,16A4,4 0 1,1 12,8Z", !s.Hidden, s.Hidden ? "einblenden" : "ausblenden", x => x.Hidden = !aus, s.Hidden ? "Eingeblendet" : "Ausgeblendet");
            var schloss = Schalter("schloss", "M12,2A5,5 0 0,0 7,7V10H5V22H19V10H17V7A5,5 0 0,0 12,2ZM9,10V7A3,3 0 0,1 15,7V10Z", s.Locked, s.Locked ? "entsperren" : "sperren", x => x.Locked = !zu, s.Locked ? "Entsperrt" : "Gesperrt");
            list.Zeile(name, new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), Children = { pick, Pos(auge, 1), Pos(schloss, 2) } }, sel.Contains(s.Id));
        }
        sp.Children.Add(list);
        return sp;
    }

    static string CardName(VShape s) => s.Kind switch
    {
        "text" => s.Text.Trim().Length == 0 ? "Leerer Text" : s.Text.Replace('\n', ' ').Trim(),
        "image" => s.Name.Length > 0 ? "Bild: " + s.Name : "Bild",
        _ => s.Name.Length > 0 ? s.Name : CardShapes.FirstOrDefault(c => c.Kind == s.Kind).Name ?? "Form",
    };
}
