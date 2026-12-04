using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;
using Trendo.Core;

namespace Trendo.App;

/// <summary>Wunsch 03.11.2026: Leiste unten viel fotorealistischer und schöner. Fotorealistische Symbole (lokal mit FLUX.2 erzeugt, tools/dock_bilder.py)
/// auf Glas-Kacheln mit Lichtkante, Goldrand und Schatten; WhatsApp, Telegram & Co. mit ihrem Original-Symbol von der Seite des Dienstes.</summary>
public partial class MainWindow
{
    static readonly Dictionary<string, Bitmap?> _dockArt = [];
    readonly StackPanel _dockWeb = new() { Name = "dock-webapps", Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
    /// <summary>Tests: Symbol-Abruf ersetzen (Adresse → Bytes oder null).</summary>
    public Func<Uri, Task<byte[]?>>? WebIconFetchOverride { get; set; }

    /// <summary>Fotorealistisches Dock-Bild aus den Assets (oder null, wenn es keins gibt).</summary>
    static Bitmap? DockArt(string id)
    {
        if (_dockArt.TryGetValue(id, out var b)) return b;
        try { using var s = AssetLoader.Open(new Uri($"avares://TrendoOS/Assets/dock/{id}.png")); b = new Bitmap(s); }
        catch (Exception e) when (e is FileNotFoundException or InvalidOperationException or IOException or ArgumentException) { b = null; }
        return _dockArt[id] = b;
    }

    /// <summary>Glas-Kachel: Inhalt (Foto oder Zeichen), Lichtkante oben, feiner Goldrand, weicher Schatten.</summary>
    Control DockTile(Control content, double size = 46, bool photo = true)
    {
        // S3 (13.11.2026): Bild bleibt; ohne Glanzschicht, ohne Goldrand, nur feiner neutraler Rand
        var r = new CornerRadius(size * 0.2);
        var rim = new Border { CornerRadius = r, IsHitTestVisible = false, BorderThickness = new Thickness(1), BorderBrush = Brush.Parse("#26FFFFFF") };
        var bg = new Border { CornerRadius = r, ClipToBounds = true, Child = content, Background = photo ? Brushes.Black : Brush.Parse("#FF26272B") };
        return new Border { Width = size, Height = size, CornerRadius = r, Child = new Grid { Children = { bg, rim } } };
    }

    /// <summary>Kachel für einen Dock-Eintrag: Foto, wenn es eins gibt, sonst das Zeichen auf dunklem Glas.</summary>
    Control DockFace(string id, Control glyph) =>
        DockArt(id) is { } art
            ? DockTile(new Image { Source = art, Stretch = Stretch.UniformToFill, RenderTransformOrigin = RelativePoint.Center, RenderTransform = new ScaleTransform(1.45, 1.45) }) // Objekt füllt die Kachel
            : DockTile(new Border { Padding = new Thickness(7), Child = glyph }, photo: false);

    /// <summary>V-19 (T-0684, freigegeben 16.11.2026): kurze Wörter unter den Symbolen der Leiste – man erkennt jedes Programm, bevor man klickt.
    /// Der ausführliche Name bleibt im Hinweis und für Bildschirmleser.</summary>
    public static readonly IReadOnlyDictionary<string, string> DockWords = new Dictionary<string, string>
    {
        ["files"] = "Dateien", ["browser"] = "Downloads", ["mail"] = "E-Mail", ["ki"] = "Trendo KI", ["media"] = "Medien", ["settings"] = "Einstellungen",
        ["blender"] = "Blender", ["unreal"] = "Unreal", ["components"] = "Hinzufügen", ["code"] = "Webseite", ["office"] = "Texte", ["security"] = "Schutz",
    };

    /// <summary>Breite eines Leisten-Eintrags mit Wort.</summary>
    public const double DockItemWidth = 72;

    /// <summary>Setzt das Wort unter das Symbol eines Leisten-Knopfs (Symbol bleibt 48 hoch, das Wort steht einzeilig darunter).
    /// T-0816 (D9): nie „…“ – ein langes Einzelwort wird etwas kleiner gesetzt, der volle Name steht im Hinweis und für Bildschirmleser.</summary>
    Button DockWord(Button b, string word)
    {
        var face = b.Content as Control; b.Content = null;
        var size = double.IsNaN(b.Height) ? 48 : b.Height;
        var text = new TextBlock { Name = (b.Name ?? "dock") + "-word", Text = word, FontSize = 11, Foreground = Brush.Parse(C("#E6FFFFFF", "#E6101114")), HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center,
            MaxWidth = DockItemWidth, MaxLines = 1 };
        // Ein zu langes Wort wird erst im Fenster gemessen – mit der Schrift, die dort wirklich gilt – und nur so weit verkleinert, dass es ganz unter
        // das Symbol passt (vorher losgelöst gemessen: „Präsentationen“ verlor sein letztes „n“)
        void Fit() { text.FontSize = 11; var natural = NaturalWidth(text); if (natural > DockItemWidth - 2) text.FontSize = Math.Max(8.5, Math.Floor(11 * (DockItemWidth - 2) / natural * 10) / 10); }
        Fit(); text.AttachedToVisualTree += (_, _) => Fit();
        b.Content = new StackPanel { Spacing = 2, Children = { new Border { Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Center, Child = face }, text } };
        b.Width = DockItemWidth; b.Height = size + 18;
        return b;
    }

    /// <summary>T-0816 (D9): kurzes Wort für einen langen Namen – so viele ganze Wörter, wie unter das Symbol passen („Videos &amp; Fotos bearbeiten“ → „Videos“).</summary>
    public static string DockShortWord(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return name;
        var probe = new TextBlock { FontSize = 11 };
        var take = words[0];
        foreach (var next in words.Skip(1))
        {
            probe.Text = take + " " + next;
            if (NaturalWidth(probe) > DockItemWidth - 2) break;
            take = probe.Text;
        }
        return take.TrimEnd('&', ',', '-', ' ', '–');
    }

    /// <summary>Hover wie in einer echten Leiste – T-0816 (D1): leicht anheben (2 Punkte) und hell hinterlegen, nichts vergrößert sich, das Wort bleibt lesbar und überdeckt keine Nachbarn.</summary>
    void DockLift(Button c)
    {
        var plate = Brush.Parse(C("#1FFFFFFF", "#14000000"));
        c.CornerRadius = new CornerRadius(8);
        if (!Motionless)
        {
            c.Transitions = [new Avalonia.Animation.TransformOperationsTransition { Property = RenderTransformProperty, Duration = TimeSpan.FromMilliseconds(120) }];
            c.RenderTransform = Avalonia.Media.Transformation.TransformOperations.Parse("translateY(0px)");
        }
        void On() { c.Background = plate; if (!Motionless) c.RenderTransform = Avalonia.Media.Transformation.TransformOperations.Parse("translateY(-2px)"); }
        void Off() { c.Background = Brushes.Transparent; if (!Motionless) c.RenderTransform = Avalonia.Media.Transformation.TransformOperations.Parse("translateY(0px)"); }
        c.PointerEntered += (_, _) => On();
        c.PointerExited += (_, _) => Off();
        _dockHover[c] = On;
    }

    readonly Dictionary<Control, Action> _dockHover = [];
    internal (double Avail, double Need) DockFitForTests() { _dockBarBorder?.Measure(Size.Infinity); return (_dockAvail, _dockBarBorder?.DesiredSize.Width ?? 0); }
    /// <summary>Für Tests und Vorschaubilder: Darstellung „Maus über dem Leisten-Eintrag“ (ohne echte Maus). Name wie „dock-settings“.</summary>
    public bool DockHoverForTests(string name)
    {
        if (_dockHover.FirstOrDefault(kv => kv.Key.Name == name && kv.Key.IsEffectivelyVisible).Value is not { } on) return false;
        on(); return true;
    }

    /// <summary>Ruhiges, einfarbiges Studio-Symbol für die Leiste (D4: keine bunten Verläufe in der Leiste).</summary>
    Control DockGlyph(string? studioOrModule, double size) =>
        StudioIcons.For(studioOrModule) is { } i ? Ico(i.Path, size, DockInk) : Ico(Mdi.Apps, size, DockInk);
    static IBrush DockInk => Brush.Parse(C("#FFD9DADD", "#FF3A3B40"));

    /// <summary>T-0816 (D1): Eintrag für ein angeheftetes Studio oder ein offenes Fenster – gleiche Form wie die festen Programme (Kachel + Wort).
    /// Darunter ein kurzer Strich, wenn das Fenster offen ist, und ein langer goldener, wenn es vorne liegt.</summary>
    Button DockEntry(string name, string? iconId, string fullName, string tip, bool running, bool active, Func<Task> click, ContextMenu? menu)
    {
        var tile = DockTile(new Border { Padding = new Thickness(9), Child = DockGlyph(iconId, 26) }, 42, photo: false);
        tile.VerticalAlignment = VerticalAlignment.Top; tile.HorizontalAlignment = HorizontalAlignment.Center;
        var mark = new Border { Name = name + "-mark", Height = 3, Width = active ? 18 : 6, CornerRadius = new CornerRadius(1.5), IsVisible = running,
            Background = active ? Accent : Brush.Parse(C("#FFA3A6AD", "#FF6B6E75")), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom };
        var b = new Button { Name = name, Width = 48, Height = 48, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            Content = new Grid { Width = 48, Height = 48, Children = { tile, mark } }, ContextMenu = menu };
        ToolTip.SetTip(b, tip); Avalonia.Automation.AutomationProperties.SetName(b, fullName);
        Avalonia.Automation.AutomationProperties.SetHelpText(b, tip);
        ToolTip.SetPlacement(b, Avalonia.Controls.PlacementMode.Top); ToolTip.SetVerticalOffset(b, -6);
        b.Click += async (_, _) => await click();
        DockWord(b, DockShortWord(fullName));
        DockLift(b);
        return b;
    }

    // ---------- T-0816 (D1): Überlauf „Weitere“ wie das Überlaufmenü von Windows 11 ----------
    double _dockAvail;
    Border? _dockBarBorder;
    StackPanel? _dockFixed;
    Button? _dockMore;
    readonly List<Control> _dockOverflow = [];
    /// <summary>Einträge, die gerade in „Weitere“ stehen (Name), für Tests.</summary>
    public IReadOnlyList<string> DockOverflowNames => [.. _dockOverflow.Select(c => c.Name ?? "")];

    Button DockMoreButton()
    {
        var b = new Button { Name = "dock-more", Width = 48, Height = 48, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), IsVisible = false,
            Content = DockTile(new Border { Padding = new Thickness(11), Child = Ico(Mdi.DotsHorizontal, 22, DockInk) }, 42, photo: false) };
        ToolTip.SetPlacement(b, Avalonia.Controls.PlacementMode.Top); ToolTip.SetVerticalOffset(b, -6);
        var flyout = new MenuFlyout { Placement = Avalonia.Controls.PlacementMode.Top };
        flyout.Opening += (_, _) =>
        {
            flyout.Items.Clear();
            foreach (var c in _dockOverflow.OfType<Button>())
            {
                var label = Avalonia.Automation.AutomationProperties.GetName(c) is { Length: > 0 } n ? n : c.Name ?? "";
                var item = new MenuItem { Name = "dock-more-item-" + c.Name, Header = label, IsEnabled = c.IsEnabled };
                if (c.Name?.StartsWith("task-", StringComparison.Ordinal) == true) item.Header = label + " (geöffnet)";
                var target = c; item.Click += (_, _) => target.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                flyout.Items.Add(item);
            }
        };
        b.Flyout = flyout;
        DockWord(b, "Weitere");
        DockLift(b);
        return b;
    }

    /// <summary>Passt die Leiste in die verfügbare Breite: zuerst alles zeigen, dann von hinten (Fenster, Web-Apps, Programme) Einträge in „Weitere“ legen, bis sie passt.
    /// Start, „Weitere“ und Papierkorb bleiben immer sichtbar.</summary>
    void FitDock()
    {
        if (_dockBarBorder is null || _dockMore is null || _dockFixed is null || _dockAvail <= 0) return;
        // Nur im Fenster messen: losgelöst (beim Neuaufbau) fehlen Vorlagen und Schrift, die Breiten wären falsch – nach dem Einhängen läuft die Anpassung erneut
        if (!_dockBarBorder.IsAttachedToVisualTree()) return;
        foreach (var c in _dockOverflow) c.IsVisible = true;
        _dockOverflow.Clear();
        void Groups() { _dockWeb.IsVisible = _dockWeb.Children.Any(c => c.IsVisible); _taskbar.IsVisible = _taskbar.Children.Any(c => c.IsVisible); }
        Groups();
        _dockMore.IsVisible = false;
        var avail = _dockAvail - _dockBarBorder.Margin.Left - _dockBarBorder.Margin.Right;
        double Need()
        {
            // frisch messen: ausgeblendete Einträge sollen sofort aus der Breite fallen (kein zwischengespeicherter Wert)
            for (Visual? v = _dockFixed; v is not null && v != _dockBarBorder; v = v.GetVisualParent()) (v as Layoutable)?.InvalidateMeasure();
            _taskbar.InvalidateMeasure(); _dockWeb.InvalidateMeasure(); _dockBarBorder.InvalidateMeasure();
            _dockBarBorder.Measure(Size.Infinity); return _dockBarBorder.DesiredSize.Width;
        }
        if (Need() > avail)
        {
            _dockMore.IsVisible = true;
            var cands = _dockFixed.Children.Concat(_dockWeb.Children).Concat(_taskbar.Children).Where(c => c.IsVisible).ToList();
            for (var i = cands.Count - 1; i >= 0 && Need() > avail; i--)
            {
                cands[i].IsVisible = false; _dockOverflow.Insert(0, cands[i]); Groups();
            }
        }
        var n = _dockOverflow.Count;
        if (_dockMore.Content is StackPanel { Children: [_, TextBlock word] }) word.Text = n > 0 ? $"Weitere ({n})" : "Weitere";
        var tip = n == 1 ? "1 weiterer Eintrag" : $"{n} weitere Einträge";
        ToolTip.SetTip(_dockMore, tip); Avalonia.Automation.AutomationProperties.SetName(_dockMore, "Weitere – " + tip);
        _dockBarBorder.InvalidateMeasure();
    }

    /// <summary>Hinzugefügte Apps (WhatsApp, Telegram …) mit Original-Symbol in der Leiste; fehlt das Symbol, wird es einmal geholt.</summary>
    public void RefreshDockWebApps()
    {
        foreach (var c in _dockWeb.Children.OfType<Control>()) _dockHover.Remove(c);
        _dockWeb.Children.Clear();
        foreach (var id in WebApps.Installed(_core.DataRoot))
        {
            if (WebApps.Get(id) is not { } app) continue;
            var b = new Button { Name = "dock-app-" + id, Width = 48, Height = 48, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Content = WebAppTile(app, 46) };
            ToolTip.SetTip(b, app.Name); Avalonia.Automation.AutomationProperties.SetName(b, app.Name);
            ToolTip.SetPlacement(b, Avalonia.Controls.PlacementMode.Top); ToolTip.SetVerticalOffset(b, -6);
            var aid = id; b.Click += (_, _) => { if (!OpenWebApp(aid) && _hubMsg.Length > 0) Toast(_hubMsg); };
            DockWord(b, app.Name);
            DockLift(b); _dockWeb.Children.Add(b);
            // Symbol einmal holen – Tests (abgeschottet) gehen nie von selbst ins Netz
            if (WebAppIcons.Cached(_core.DataRoot, id) is null && !_core.Offline && (!_opt.Isolated || WebIconFetchOverride is not null)) _ = FetchWebAppIcon(id);
        }
        _dockWeb.IsVisible = _dockWeb.Children.Count > 0;
        FitDock();
    }

    /// <summary>Kachel einer App: Original-Symbol, sonst Farbverlauf mit Zeichen.</summary>
    Control WebAppTile(WebApp a, double size)
    {
        if (WebAppIcons.Cached(_core.DataRoot, a.Id) is { } f)
            try { return DockTile(new Image { Source = new Bitmap(f), Stretch = Stretch.UniformToFill }, size); }
            catch (Exception e) when (e is IOException or ArgumentException or InvalidOperationException or NotSupportedException) { }
        return DockTile(WebAppGlyph(a, size * 0.5), size);
    }

    /// <summary>Original-Symbol von der Seite des Dienstes holen: Link-Tags, Manifest, apple-touch-icon, favicon – nur von den eigenen Domains des Dienstes.</summary>
    public async Task<string?> FetchWebAppIcon(string id)
    {
        if (WebApps.Get(id) is not { } app || _core.Offline) return null;
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130 Safari/537.36");
        async Task<byte[]?> Get(Uri u)
        {
            if (!WebAppIcons.Allowed(id, u)) return null;
            if (WebIconFetchOverride is { } o) return await o(u);
            try { using var r = await http.GetAsync(u); return r.IsSuccessStatusCode && WebAppIcons.Allowed(id, r.RequestMessage?.RequestUri ?? u) ? await r.Content.ReadAsByteArrayAsync() : null; }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidOperationException) { return null; }
        }
        var start = new Uri(app.Url);
        var cands = new List<Uri>();
        if (await Get(start) is { } html)
        {
            var (icons, manifest) = WebAppIcons.FromHtml(System.Text.Encoding.UTF8.GetString(html), start);
            cands.AddRange(icons);
            if (manifest is not null && await Get(manifest) is { } mj) cands.AddRange(WebAppIcons.FromManifest(System.Text.Encoding.UTF8.GetString(mj), manifest));
        }
        if (cands.Count == 0 && await Get(new Uri(start, "/manifest.json")) is { } m2) cands.AddRange(WebAppIcons.FromManifest(System.Text.Encoding.UTF8.GetString(m2), new Uri(start, "/manifest.json")));
        cands.AddRange(WebAppIcons.Fallbacks(start));
        // Bestes Bild: das größte gültige unter den ersten Kandidaten
        byte[]? best = null; var bestScore = 0;
        foreach (var u in cands.Distinct().Take(6))
        {
            if (await Get(u) is not { } data || WebAppIcons.ImageKind(data) is null) continue;
            var (w, _) = XrPlus.ImageSize(data); var score = w > 0 ? w * 100 : data.Length / 40;
            if (score > bestScore) { best = data; bestScore = score; }
            if (w >= 180) break;
        }
        if (best is null) return null;
        var file = WebAppIcons.Store(_core.DataRoot, id, best);
        _core.Audit.Append(Principal.LocalOwner.Name, "app.icon", $"{id} {Path.GetFileName(file)}");
        _ui.Post(() => { RefreshDockWebApps(); });
        return file;
    }
}
