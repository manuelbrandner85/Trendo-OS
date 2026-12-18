using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core.Shell;

namespace Trendo.App;

/// <summary>Fenster auf dem Trendo-Schreibtisch: jedes Studio in einem eigenen Fenster mit eigenem Taskleisten-Eintrag.
/// Der Startbildschirm bleibt immer dahinter. Reiter desselben Studios teilen sich ein Fenster. Die Windows-Taskleiste und die Windows-Shell bleiben unangetastet.</summary>
public partial class MainWindow
{
    public WindowManager Windows { get; } = new();
    private readonly Panel _deskHost = new() { Name = "desk-host" };
    private readonly Canvas _winCanvas = new() { Name = "window-area" };
    /// <summary>Liegt über Seitenleiste, Arbeitsfläche und Assistent. Maximierte Fenster füllen diese Fläche.</summary>
    private readonly WorkAreaLayer _workArea = new();
    private readonly StackPanel _taskbar = new() { Name = "taskbar-windows", Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
    private readonly Dictionary<string, (Border Frame, ContentControl Body, TextBlock Title)> _frames = [];
    private readonly Dictionary<string, Button> _closeButtons = [];
    private readonly Dictionary<string, string> _windowGroups = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _windowStudio = new(StringComparer.OrdinalIgnoreCase);
    private bool _windowsReady;
    static readonly BoxShadows WindowShadow = BoxShadows.Parse("0 10 30 0 #66000000");
    /// <summary>Gold-Blau-Stil (Logo C): Rahmen des aktiven Fensters in Gold.</summary>
    static readonly IBrush GoldEdge = Brush.Parse("#D4A84B"); // T-0788: unveränderlich – darf in jedem Thread entstehen (ClaudeRunProcess löst den statischen Aufbau von MainWindow auch außerhalb der Oberfläche aus)

    /// <summary>Wurzel der gerade sichtbaren Seite (aktives Fenster oder Startbildschirm).</summary>
    /// <summary>Für Tests: Wurzel der gerade gezeigten Seite.</summary>
    public Control? ActivePageRootForTests => ActivePageRoot;
    public Control? ActivePageRoot => Windows.Active is { } a && _frames.TryGetValue(a.Id, out var f) ? f.Body.Content as Control : _deskHost.Children.FirstOrDefault();

    public string WindowGroupOf(string key) => _windowGroups.TryGetValue(key, out var g) ? g : key;

    private void EnsureWindowLayer()
    {
        if (_windowsReady) return; _windowsReady = true; Windows.Vorher = () => EingabenVorWechsel();
        // Klick oder Taste außerhalb eines Fensters (Startmenü, Dock, Taskleiste, Startseite): das nächste Ziel öffnet in seinem eigenen Fenster.
        // Tunnel: läuft vor dem Handler des Fensterrahmens, der die Merkung für Klicks im Fenster wieder setzt.
        AddHandler(PointerPressedEvent, (_, _) => _navWindow = null, Avalonia.Interactivity.RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(KeyDownEvent, (_, _) => _navWindow = null, Avalonia.Interactivity.RoutingStrategies.Tunnel, handledEventsToo: true);
        // Zurück wie im Browser: Alt+← im aktiven Fenster
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Left && e.KeyModifiers == KeyModifiers.Alt && Windows.Active is { CanGoBack: true } a) { GoBack(a.Id); e.Handled = true; }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        _center.Children.Clear();
        _deskHost.ZIndex = 0;
        _center.Children.Add(_deskHost);
        // Fenster liegen über der ganzen Arbeitsfläche (Leiste und Status bleiben sichtbar, solange kein Fenster darüber liegt).
        // Die leere Fläche fängt keine Klicks ab, der Startbildschirm darunter bleibt erreichbar.
        _winCanvas.ZIndex = 2; _winCanvas.Background = null;
        if (_center.Parent is Grid body)
        {
            // Fenster dürfen über die Seitenspalten ragen wie auf einem echten Schreibtisch; das Dock bleibt frei.
            Grid.SetColumnSpan(_winCanvas, Math.Max(1, body.ColumnDefinitions.Count));
            body.Children.Add(_winCanvas);
        }
        else _center.Children.Add(_winCanvas);
        _winCanvas.SizeChanged += (_, e) => { Windows.Resize(e.NewSize.Width, e.NewSize.Height); LayoutWindows(); };
    }

    /// <summary>Wird von Show aufgerufen: Startbildschirm zeigen (alle Fenster minimiert) oder Seite im passenden Fenster.</summary>
    private void PresentPage(string key)
    {
        if (PresentSetupFullscreen(key)) return; // Ersteinrichtung im Vollbild (Wunsch 04.11.2026)
        EnsureWindowLayer();
        if (key == "start")
        {
            Windows.MinimizeAll();
            _deskHost.Children.Clear(); _deskHost.Children.Add(SafeView(key));
            RenderWindows(); return;
        }
        if (_deskHost.Children.Count == 0) _deskHost.Children.Add(SafeView("start"));
        _relatedPlaced = false; // V-13: setzt der Seitenkopf, wenn er die verwandten Programme ins Menü „Mehr“ nimmt
        var view = SafeView(key);
        var content = WithFoldedStrip(key, view);
        var (win, closed) = Windows.Open(_backWindow ?? TargetWindow(key), key, PresentTitle(key), back: _backWindow is not null);
        if (closed is not null && _frames.Remove(closed.Id, out var old)) { _closeButtons.Remove(closed.Id); DetachFrame(old.Frame); _framePage.Remove(closed.Id); _windowStudio.Remove(closed.Id); ClaudeDockWindowClosed(closed.Id); }
        if (StudioKeyFor(key) is { } sid) _windowStudio[win.Id] = sid;
        if (!_frames.TryGetValue(win.Id, out var fr)) { fr = MakeFrame(win); _frames[win.Id] = fr; _winCanvas.Children.Add(fr.Frame); }
        // Wunsch 03.11.2026: Klick auf einen Knopf baut die Seite neu – die Scrollposition bleibt dabei stehen (vorher sprang sie nach oben)
        var keep = _framePage.TryGetValue(win.Id, out var shown) && shown == key ? ScrollOffsets(fr.Body) : null;
        fr.Title.Text = win.Title; ((DeskFrame)fr.Frame).WindowTitle = win.Title; fr.Body.Content = WithClaudeDock(win.Id, content);
        SyncKiTitleButton(win.Id, key, content); // T-0816b (D6)
        // T-0710: Menüleiste der Programme außerhalb der Hülle steht in der Titelleiste des Fensters (keine zusätzliche Zeile über der Arbeitsfläche)
        if (fr.Frame.GetLogicalDescendants().OfType<ContentControl>().FirstOrDefault(c => c.Name == "win-menu-" + win.Id) is { } menuSlot) { menuSlot.Content = _titleMenu; FitTitleMenu(menuSlot); }
        _titleMenu = null;
        _framePage[win.Id] = key;
        if (keep is { Count: > 0 }) RestoreScroll(fr.Body, keep);
        if (fr.Frame.GetLogicalDescendants().OfType<ContentControl>().FirstOrDefault(c => c.Name == "win-icon-" + win.Id) is { } icon)
            icon.Content = CalmGlyph(_windowStudio.TryGetValue(win.Id, out var ws) ? ws : ModuleOf(key), 16); // S6: Fenstertitel einfarbig
        RenderWindows();
    }

    readonly Dictionary<string, string> _framePage = [];

    /// <summary>Scrollstand aller Bildlaufbereiche einer Seite, in Baumreihenfolge.</summary>
    static List<Vector> ScrollOffsets(Control root) => root.GetVisualDescendants().OfType<ScrollViewer>().Select(v => v.Offset).ToList();

    /// <summary>Scrollstand nach dem Neuaufbau wieder setzen – erst nach dem Layout (vorher ist die Seite noch nicht lang genug);
    /// zweimal, falls Inhalte nachladen.</summary>
    void RestoreScroll(Control root, List<Vector> offsets)
    {
        void Apply()
        {
            var views = root.GetVisualDescendants().OfType<ScrollViewer>().ToList();
            for (var i = 0; i < views.Count && i < offsets.Count; i++) if (offsets[i] != default) views[i].Offset = offsets[i];
        }
        _ui.Post(Apply, DispatcherPriority.Loaded);
        _ui.Post(Apply, DispatcherPriority.Background);
    }

    // Vorgabe 27.10.2026: Ein Klick innerhalb eines Fensters öffnet das Ziel in demselben Fenster – nicht in einem neuen.
    private string? _navWindow; private DateTime _navAt;
    /// <summary>Wie lange nach einem Klick im Fenster das nächste Ziel noch dort öffnet. Vorher 3 s – dann gingen beim Laden neue Fenster auf (Rückmeldung 01.11.2026).</summary>
    const double NavWindowSeconds = 30;
    private string? _backWindow;
    private readonly Dictionary<string, Button> _backButtons = [];
    /// <summary>T-0816b (D6): Knopf „KI-Zeile“ je Fenster (sichtbar, solange die KI-Zeile der Seite eingeklappt ist).</summary>
    private readonly Dictionary<string, Button> _kiTitleButtons = [];

    /// <summary>Zurück im Fenster: die vorige Seite erscheint in demselben Fenster (kein neues Fenster).</summary>
    public void GoBack(string id)
    {
        if (Windows.Back(id) is not { } page) return;
        if (!_showMap.ContainsKey(page) && page != "start") { GoBack(id); return; } // Seite gibt es nicht mehr: einen Schritt weiter
        _backWindow = id;
        try { Show(page); } finally { _backWindow = null; }
    }

    /// <summary>Welches Fenster zeigt die Seite? 1. ein Fenster, das genau diese Seite schon zeigt; 2. nach einem Klick in einem Fenster dieses Fenster
    /// (außer die Seite hat schon ihr eigenes offenes Fenster); 3. sonst das Fenster ihres Studios.</summary>
    private string TargetWindow(string key)
    {
        if (Windows.Stack.FirstOrDefault(w => w.Page == key) is { } showing) return showing.Id;
        var own = PresentGroup(key);
        if (_navWindow is { } nw && (DateTime.UtcNow - _navAt).TotalSeconds < NavWindowSeconds && Windows.Get(nw) is { Minimized: false } && Windows.Get(own) is null)
            return nw;
        return own;
    }

    /// <summary>Programm-Fragen liegen im Fenster des Studios, das sie ausgelöst hat – nicht in einem gemeinsamen Fenster, das andere Studios verdrängt.</summary>
    private string PresentGroup(string key)
    {
        if (key == "studio-deps" && _depStudio.Length > 0 && HasStudioWorkspace(_depStudio))
            return WindowGroupOf(PageForStudio(_depStudio)!);
        return WindowGroupOf(key);
    }

    private string PresentTitle(string key)
    {
        if (key == "dateien") return FilesTitle;
        if (key == "studio-deps" && _depStudio.Length > 0)
            return StudioCatalog.NameOf(_depStudio, string.IsNullOrWhiteSpace(_depStudioTitle) ? _depStudio : _depStudioTitle);
        return PageTitle(key);
    }

    private string? StudioKeyFor(string key)
    {
        if (key == "studio-deps" && _depStudio.Length > 0) return _depStudio;
        if (key.StartsWith("studio-status-", StringComparison.OrdinalIgnoreCase)) return key["studio-status-".Length..];
        return IsStudioWorkspace(key) ? ModuleOf(key) : null;
    }

    private (Border, ContentControl, TextBlock) MakeFrame(DeskWindow w)
    {
        var id = w.Id;
        var titleIcon = new ContentControl { Name = "win-icon-" + id, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Content = CalmGlyph(_windowStudio.TryGetValue(id, out var sid) ? sid : ModuleOf(w.Page), 16) }; // S6: Fenstertitel ruhig einfarbig
        var title = new TextBlock { Name = "win-titletext-" + id, Foreground = Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0), TextTrimming = TextTrimming.CharacterEllipsis };
        var mac = _style == "mac"; var round = _style is "mac" or "linux";
        Button Cap(string name, string glyph, string tip, Action a)
        {
            var b = new Button { Name = name + "-" + id, Content = glyph, Width = 42, Height = 28, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Text,
                HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, FontSize = Schrift.Text, CornerRadius = new CornerRadius(name == "win-close" ? 6 : 4), Margin = new Thickness(0, 0, name == "win-close" ? 6 : 0, 0) };
            if (mac && name is "win-close" or "win-min" or "win-max")
            {
                // Wie Mac: kleine runde Ampel-Knöpfe (Rot schließen, Gelb minimieren, Grün maximieren), Zeichen erst beim Darüberfahren
                var col = name switch { "win-close" => "#FF5F57", "win-min" => "#FEBC2E", _ => "#28C840" };
                b.Width = 14; b.Height = 14; b.CornerRadius = new CornerRadius(7); b.Background = Brush.Parse(col); b.FontSize = Schrift.Leiste; b.Foreground = Brush.Parse("#66000000");
                b.Margin = new Thickness(name == "win-close" ? 12 : 0, 0, 8, 0); b.Content = "";
                var g = glyph; b.PointerEntered += (_, _) => b.Content = g; b.PointerExited += (_, _) => b.Content = "";
            }
            else if (_style == "windows" && name is "win-close" or "win-min" or "win-max")
            {
                // Windows 11: 46 × 32 eckig, Schließen beim Darüberfahren rot (#C42B1C) mit weißem Zeichen
                b.Width = 46; b.Height = 32; b.CornerRadius = new CornerRadius(0); b.FontSize = Schrift.Leiste; b.Margin = new Thickness(0);
                b.Content = name switch { "win-close" => "✕", "win-min" => "—", _ => "☐" };
                var hover = name == "win-close" ? Brush.Parse("#C42B1C") : Brush.Parse(_theme == "hell" ? "#0F000000" : "#0FFFFFFF");
                b.PointerEntered += (_, _) => { b.Background = hover; if (name == "win-close") b.Foreground = Brushes.White; };
                b.PointerExited += (_, _) => { b.Background = Brushes.Transparent; b.Foreground = Text; };
            }
            else if (round && name is "win-close" or "win-min" or "win-max")
            {
                // Wie Linux (GNOME): runde, ruhige Knöpfe rechts
                b.Width = 24; b.Height = 24; b.CornerRadius = new CornerRadius(12); b.Background = Brush.Parse(_theme == "hell" ? "#14000000" : "#1AFFFFFF"); b.FontSize = Schrift.Leiste; b.Margin = new Thickness(0, 0, name == "win-close" ? 10 : 6, 0);
                if (_style == "linux" && name != "win-close") b.IsVisible = false; // GNOME zeigt nur „Schließen“ (Doppelklick auf den Titel maximiert)
            }
            // T-0816c2 (K5): in Windows, Mac und GNOME wie im Original nur das Symbol – auch in „Einfach“ (Hinweis und Bildschirmleser-Name nennen es)
            if ((_style is "windows" or "mac" or "linux") && (name is "win-close" or "win-min" or "win-max")) SimpleWords.Keep(b);
            ToolTip.SetTip(b, tip); Avalonia.Automation.AutomationProperties.SetName(b, tip); b.Click += (_, _) => a(); return b;
        }
        var bMin = Cap("win-min", "—", "Minimieren", () => { Windows.Minimize(id); AfterWindowChange(); });
        var bMax = Cap("win-max", "☐", "Maximieren / Wiederherstellen", () => { Windows.ToggleMaximize(id); AfterWindowChange(); });
        var bClose = Cap("win-close", "✕", "Schließen", () => CloseWindow(id));
        var caps = new StackPanel { Name = "win-caps-" + id, Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { } };
        if (mac) { caps.Children.Add(bClose); caps.Children.Add(bMin); caps.Children.Add(bMax); } else { caps.Children.Add(bMin); caps.Children.Add(bMax); caps.Children.Add(bClose); }
        if (_style is "mac" or "linux") { title.TextAlignment = TextAlignment.Center; title.HorizontalAlignment = HorizontalAlignment.Center; }
        // Zurück-Knopf in jedem Fenster (Wunsch 01.11.2026): vorige Seite im selben Fenster, auch mit Alt+← oder der Zurück-Taste der Maus
        var back = Cap("win-back", "←", "Zurück", () => GoBack(id)); back.Margin = new Thickness(6, 0, 0, 0); back.Width = 34; back.FontSize = Schrift.Zwischentitel; back.IsEnabled = w.CanGoBack;
        // T-0816c (D12): ohne vorige Seite nur blass – kein grauer Kasten (Fluent „deaktiviert“). Mac/GNOME: schlichtes Chevron wie Finder/Nautilus.
        foreach (var rk in new[] { "ButtonBackgroundDisabled", "ButtonBorderBrushDisabled" }) back.Resources[rk] = Brushes.Transparent;
        back.Styles.Add(new Avalonia.Styling.Style(x => Avalonia.Styling.Selectors.OfType<Avalonia.Controls.Presenters.ContentPresenter>(Avalonia.Styling.Selectors.Template(Avalonia.Styling.Selectors.Class(Avalonia.Styling.Selectors.OfType<Button>(x), ":disabled"))))
            { Setters = { new Avalonia.Styling.Setter(Avalonia.Controls.Presenters.ContentPresenter.BackgroundProperty, Brushes.Transparent) } });
        if (_style is "mac" or "linux")
        {
            var backIcon = new Avalonia.Controls.Shapes.Path { Name = "win-back-icon-" + id, Data = Geometry.Parse(Mdi.ChevronLeft), Stretch = Stretch.Uniform, Width = 18, Height = 18, Fill = Text, Opacity = back.IsEnabled ? 1 : 0.45 };
            back.Content = backIcon; back.Width = 30;
            back.PropertyChanged += (_, e) => { if (e.Property == IsEnabledProperty) backIcon.Opacity = back.IsEnabled ? 1 : 0.45; };
            SimpleWords.Keep(back); SimpleWords.Named(back, "Zurück");
        }
        _backButtons[id] = back;
        // T-0816b (D6): ist die KI-Zeile der Seite eingeklappt, holt dieser Knopf sie zurück (Symbol + Wort, mit Tastatur erreichbar)
        var kiBtn = new Button { Name = "win-ki-" + id, IsVisible = false, Height = Raster.KnopfKlein, Padding = new Thickness(Raster.A8, 0), Margin = new Thickness(0, 0, Raster.A8, 0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), CornerRadius = new CornerRadius(Raster.EckeKlein),
            VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A4, Children = { Ico(Mdi.StarFourPoints, 12, Muted), new TextBlock { Text = "KI-Zeile", Foreground = Text, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center },
            new Avalonia.Controls.Shapes.Ellipse { Name = "win-ki-punkt-" + id, Width = 6, Height = 6, Fill = Accent, IsVisible = false, VerticalAlignment = VerticalAlignment.Center } /* T-0816b2 (H2): KI arbeitet, während die Zeile eingeklappt ist */ } } };
        ToolTip.SetTip(kiBtn, "KI-Zeile wieder zeigen"); Avalonia.Automation.AutomationProperties.SetName(kiBtn, "KI-Zeile zeigen");
        kiBtn.Click += (_, _) => { if (kiBtn.Tag is ValueTuple<string?, string> { Item1: { } st } t) { KiBarSetCollapsed(st, false); Show(t.Item2); } };
        _kiTitleButtons[id] = kiBtn;
        var bar = new Border { Name = "win-title-" + id, Height = WindowManager.TitleBar, Background = _style switch { "windows" or "mac" => GlassStrong, "linux" => Brush.Parse(_theme == "hell" ? "#FFEBEBED" : "#FF2E2E32"), _ => Brush.Parse("#333F3F3F") }, CornerRadius = new CornerRadius(0), Cursor = new Cursor(StandardCursorType.SizeAll),
            Child = mac
                ? new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto,*,Auto"), Children = { caps, Pos(back, 1), Pos(titleIcon, 2), Pos(title, 3), Pos(kiBtn, 4) } } // Mac: Knöpfe links
                : new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto,*,Auto,Auto"), Children = { back, Pos(titleIcon, 1), Pos(new ContentControl { Name = "win-menu-" + id, VerticalAlignment = VerticalAlignment.Center }, 2), Pos(title, 3), Pos(kiBtn, 4), Pos(caps, 5) } } }; // T-0710: Platz für die Menüleiste der Programme außerhalb der Hülle
        // Verschieben mit der Maus an der Titelleiste; Doppelklick maximiert
        Point? from = null;
        bar.PointerPressed += (_, e) =>
        {
            if (e.Source is Visual v && (v.FindAncestorOfType<Button>(true) is not null || v.FindAncestorOfType<Menu>(true) is not null)) return; // Knöpfe und Menüleiste (T-0710) behalten ihren Klick
            if (e.ClickCount == 2) { Windows.ToggleMaximize(id); AfterWindowChange(); return; }
            from = e.GetPosition(_winCanvas); e.Pointer.Capture(bar); FocusWindow(id);
        };
        var dragged = false;
        bar.PointerMoved += (_, e) =>
        {
            if (from is not { } f) return; var p = e.GetPosition(_winCanvas);
            if (Windows.Get(id) is { Maximized: true } mx) { mx.Maximized = false; mx.X = p.X - mx.W / 2; mx.Y = 0; } // aus maximiert herausziehen
            if (!dragged) CloseChipPopups(); // T-0816b2 (M5): Vorschläge nicht am alten Platz stehen lassen
            Windows.Move(id, p.X - f.X, p.Y - f.Y); from = p; dragged = true; LayoutWindows();
        };
        bar.PointerReleased += (_, e) =>
        {
            if (from is not null && dragged) { Windows.SnapAt(id, e.GetPosition(_winCanvas).X); LayoutWindows(); }
            from = null; dragged = false; e.Pointer.Capture(null);
        };
        _titleBars[id] = bar;
        var body = new ContentControl { Name = "win-body-" + id, Margin = new Thickness(6, 4, 6, 6) };
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*") }; grid.Children.Add(bar); Grid.SetRow(body, 1); grid.Children.Add(body);
        var layers = new Panel { Children = { grid } };
        foreach (var h in ResizeHandles(id)) layers.Children.Add(h);
        var frame = new DeskFrame { Name = "win-" + id, WindowTitle = w.Title, Background = GlassStrong, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(11), Child = layers, ClipToBounds = true, BoxShadow = LowPower ? default : WindowShadow };
        // Klick ins Fenster holt es nach vorn (nach dem Klick, damit Knöpfe ihren Klick behalten)
        frame.AddHandler(PointerPressedEvent, (_, e) =>
        {
            _navWindow = id; _navAt = DateTime.UtcNow;
            if (e.GetCurrentPoint(frame).Properties.IsXButton1Pressed && Windows.Get(id) is { CanGoBack: true }) { e.Handled = true; _ui.Post(() => GoBack(id)); return; } // Zurück-Taste der Maus
            if (Windows.Active?.Id != id) _ui.Post(() => FocusWindow(id), DispatcherPriority.Background);
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel, handledEventsToo: true);
        frame.AddHandler(KeyDownEvent, (_, _) => { _navWindow = id; _navAt = DateTime.UtcNow; }, Avalonia.Interactivity.RoutingStrategies.Tunnel, handledEventsToo: true);
        return (frame, body, title);
    }

    /// <summary>Unsichtbare Griffe an den vier Rändern und Ecken (6 px breit) zum Größe-Ändern wie bei Windows.</summary>
    private IEnumerable<Control> ResizeHandles(string id)
    {
        const double T = 6, C = 12;
        (string Edge, HorizontalAlignment H, VerticalAlignment V, double W, double Ht, StandardCursorType Cur)[] spec =
        [
            ("L", HorizontalAlignment.Left, VerticalAlignment.Stretch, T, double.NaN, StandardCursorType.LeftSide),
            ("R", HorizontalAlignment.Right, VerticalAlignment.Stretch, T, double.NaN, StandardCursorType.RightSide),
            ("T", HorizontalAlignment.Stretch, VerticalAlignment.Top, double.NaN, T, StandardCursorType.TopSide),
            ("B", HorizontalAlignment.Stretch, VerticalAlignment.Bottom, double.NaN, T, StandardCursorType.BottomSide),
            ("TL", HorizontalAlignment.Left, VerticalAlignment.Top, C, C, StandardCursorType.TopLeftCorner),
            ("TR", HorizontalAlignment.Right, VerticalAlignment.Top, C, C, StandardCursorType.TopRightCorner),
            ("BL", HorizontalAlignment.Left, VerticalAlignment.Bottom, C, C, StandardCursorType.BottomLeftCorner),
            ("BR", HorizontalAlignment.Right, VerticalAlignment.Bottom, C, C, StandardCursorType.BottomRightCorner),
        ];
        foreach (var s in spec)
        {
            var h = new Border { Name = $"win-size-{s.Edge}-{id}", Background = Brushes.Transparent, HorizontalAlignment = s.H, VerticalAlignment = s.V, Width = s.W, Height = s.Ht, Cursor = new Cursor(s.Cur) };
            Point? from = null; var edge = s.Edge;
            h.PointerPressed += (_, e) => { from = e.GetPosition(_winCanvas); e.Pointer.Capture(h); e.Handled = true; FocusWindow(id); };
            h.PointerMoved += (_, e) => { if (from is not { } f) return; var p = e.GetPosition(_winCanvas); Windows.ResizeEdge(id, edge, p.X - f.X, p.Y - f.Y); from = p; LayoutWindows(); };
            h.PointerReleased += (_, e) => { from = null; e.Pointer.Capture(null); };
            yield return h;
        }
    }

    /// <summary>Nach dem Neuaufbau (Einstellungen übernehmen): dieselben Fenster wieder öffnen, mit Lage, Größe, Zustand und Reihenfolge. Titel kommen neu aus der Namenskarte.</summary>
    public void RestoreWindows((List<WindowManager.Saved> Windows, List<string> Stack) s, string? activePage)
    {
        foreach (var x in s.Windows) if (_showMap.ContainsKey(x.Page) && Windows.Get(x.Id) is null) PresentPage(x.Page);
        Windows.Apply(s);
        if (activePage is not null && Windows.Get(WindowGroupOf(activePage)) is { } a && !a.Minimized) Windows.Activate(a.Id);
        AfterWindowChange();
    }

    public void FocusWindow(string id) { if (Windows.Get(id) is null || Windows.Active?.Id == id) return; Windows.Activate(id); AfterWindowChange(); }
    public void CloseWindow(string id) { if (!FensterHaelt(id)) FensterZu(id); } // T-0829f3
    void FensterZu(string id)
    {
        if (EingabeHaeltFenster(id)) return; // T-0830: Text aus dem offenen Feld geht nicht verloren
        Windows.Close(id); ClaudeDockWindowClosed(id);
        _windowStudio.Remove(id);
        if (_frames.Remove(id, out var f)) { DetachFrame(f.Frame); _framePage.Remove(id); }
        _backButtons.Remove(id); _kiTitleButtons.Remove(id);
        AfterWindowChange();
    }
    public void TaskbarClick(string id) { Windows.TaskbarClick(id); AfterWindowChange(); }

    /// <summary>Nächstes oder vorheriges Fenster (Ctrl+Tab / Ctrl+Umschalt+Tab). Minimierte Fenster werden dabei geöffnet.</summary>
    public void CycleWindows(int direction)
    {
        var ids = Windows.TaskOrder.Select(w => w.Id).ToList();
        if (ids.Count == 0 || direction == 0) return;
        var i = Windows.Active is { } a ? ids.IndexOf(a.Id) : -1;
        var n = i < 0 ? 0 : (i + direction) % ids.Count;
        if (n < 0) n += ids.Count;
        Windows.Activate(ids[n]);
        AfterWindowChange();
    }

    /// <summary>Nach Fensterwechsel: aktuelle Seite, Markierungen und Taskleiste nachziehen.</summary>
    /// <summary>T-0816b2 (M5): offene Vorschlagslisten der KI-Zeilen (schwach gehalten).</summary>
    readonly List<WeakReference<Avalonia.Controls.Primitives.Popup>> _chipPops = [];
    void CloseChipPopups()
    {
        foreach (var r in _chipPops.ToList()) if (!r.TryGetTarget(out var pp)) _chipPops.Remove(r); else if (pp.IsOpen) pp.IsOpen = false;
    }

    private void AfterWindowChange()
    {
        CloseChipPopups(); // T-0816b2 (M5)
        var a = Windows.Active;
        CurrentView = a?.Page ?? "start"; MarkTab(CurrentView); MarkSide(CurrentView); PlaceToasts(); // T-0820k (K9)
        RenderWindows();
        if (CurrentView == GK && _gameStale) { _gameStale = false; Show(GK); } // T-0610: KI-Antwort kam, während ein anderes Fenster vorne war
    }

    private void RenderWindows()
    {
        if (_fensterBau) return; // T-0830: läuft schon
        _fensterBau = true;
        try { FensterZeichnen(); } finally { _fensterBau = false; }
    }

    /// <summary>T-0830: Ausblenden nimmt einem Feld den Cursor; was daraufhin geschieht, darf weder die Fenster in dieser Schleife ändern noch das gerade minimierte wieder öffnen. <see cref="Show"/> wartet so lange.</summary>
    bool _fensterBau;
    void FensterZeichnen()
    {
        var active = Windows.Active;
        foreach (var (bid, bb) in _backButtons.ToList())
            if (Windows.Get(bid) is { } bw)
            {
                bb.IsEnabled = bw.CanGoBack;
                ToolTip.SetTip(bb, bw.CanGoBack ? $"Zurück zu „{PageTitle(bw.History[^1])}“ (Alt+←)" : "Zurück – in diesem Fenster gibt es noch keine vorige Seite");
            }
        // Aktives Fenster zuerst in der Liste (wird zuerst gefunden), Zeichenreihenfolge über ZIndex.
        // Maximierte Fenster liegen in der Arbeitsfläche über Seitenleiste und Assistent, die übrigen im Mittelbereich.
        var order = Windows.Stack.Reverse().Where(w => !w.Maximized).Select(w => _frames[w.Id].Frame).ToList();
        var maxOrder = Windows.Stack.Where(w => w.Maximized).Select(w => _frames[w.Id].Frame).ToList();
        Host(_winCanvas, order);
        Host(_workArea, maxOrder);
        var z = 0;
        // Prüfung 04.11.2026: liegt das oberste Fenster maximiert vorn, sind alle anderen verdeckt – nicht mitberechnen und nicht zeichnen
        var coveredBy = Windows.Stack.LastOrDefault(w => !w.Minimized) is { Maximized: true } top ? top.Id : null;
        foreach (var w in Windows.Stack.ToList())
        {
            var f = _frames[w.Id].Frame; f.ZIndex = ++z; f.IsVisible = !w.Minimized && (coveredBy is null || w.Id == coveredBy);
            var on = active?.Id == w.Id;
            // S3 (13.11.2026): Fenster wie im Desktop-System – feiner neutraler Rand, weicher Schatten, kein Goldleuchten
            f.BorderBrush = on ? Brush.Parse(_theme == "hell" ? "#40000000" : "#4DFFFFFF") : Edge; f.Opacity = 1;
            f.BoxShadow = LowPower ? default : on ? BoxShadows.Parse("0 12 32 0 #80000000") : BoxShadows.Parse("0 4 12 0 #4D000000");
            _frames[w.Id].Title.Foreground = on ? Text : Muted;
            if (f.Child is Panel { Children: [Grid g, ..] } && g.Children[0] is Border bar) bar.Background = Brush.Parse(_theme == "hell" ? (on ? "#FFF3F4F6" : "#FFEAEBEE") : (on ? "#FF26272B" : "#FF202124"));
            // Schließen-Knopf einmal suchen und merken – vorher wurde bei jedem Seitenaufbau der ganze Inhalt jedes Fensters durchsucht
            if (!_closeButtons.TryGetValue(w.Id, out var close)) { close = f.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "win-close-" + w.Id); if (close is not null) _closeButtons[w.Id] = close; }
            if (close is not null)
            { close.Background = on ? Brush.Parse("#E23B4A") : Brushes.Transparent; close.Foreground = on ? Brushes.White : Text; }
        }
        _deskHost.IsHitTestVisible = true;
        LayoutWindows(); RenderTaskbar();
        Rescale?.Invoke();
    }

    readonly Dictionary<string, Border> _titleBars = [];
    /// <summary>GNOME und Finder: die Kopfleiste des Programms ist zugleich die Titelleiste (eine Leiste statt zwei).</summary>
    bool UnifiedTitle(DeskWindow w) => (_style is "mac" or "linux" && (w.Page == "dateien" || _unifiedPages.Contains(w.Page))) || (_style == "windows" && w.Page == "dateien"); // Windows: Explorer-Registerkarten sitzen in der Titelleiste
    /// <summary>Seiten, deren eigene Kopfleiste (KI-Zeile des Studios) die Titelleiste ersetzt – Mac und GNOME.</summary>
    readonly HashSet<string> _unifiedPages = [];

    private void LayoutWindows()
    {
        foreach (var w in Windows.Stack.ToList())
        {
            if (!_frames.TryGetValue(w.Id, out var fr)) continue;
            if (_titleBars.TryGetValue(w.Id, out var tb)) { var uni = UnifiedTitle(w); tb.IsVisible = !uni; fr.Body.Margin = uni ? new Thickness(0) : new Thickness(6, 4, 6, 6); }
            var host = w.Maximized ? (Panel)_workArea : _winCanvas;
            if (!ReferenceEquals(fr.Frame.Parent, host)) { DetachFrame(fr.Frame); host.Children.Add(fr.Frame); }
            if (w.Maximized)
            {
                // Schatten würde über die maximierte Fläche (und damit aus dem Windows-Fenster) hinausragen. Das UIA-Rechteck wird dann ungültig und die ganze Baumabfrage bricht mit E_FAIL ab.
                fr.Frame.Width = double.NaN; fr.Frame.Height = double.NaN;
                fr.Frame.HorizontalAlignment = HorizontalAlignment.Stretch; fr.Frame.VerticalAlignment = VerticalAlignment.Stretch;
                fr.Frame.CornerRadius = new CornerRadius(0); fr.Frame.BorderThickness = new Thickness(0); // bis an den Bildschirmrand wie bei Windows
                fr.Frame.BoxShadow = default;
            }
            else
            {
                var (x, y, ww, hh) = Windows.Rect(w);
                Canvas.SetLeft(fr.Frame, x); Canvas.SetTop(fr.Frame, y); fr.Frame.Width = ww; fr.Frame.Height = hh;
                fr.Frame.CornerRadius = new CornerRadius(_style switch { "windows" => 8, "mac" => 12, "linux" => 14, _ => 11 }); fr.Frame.BorderThickness = new Thickness(_style == "trendo" ? 1.5 : 1);
                fr.Frame.BoxShadow = LowPower ? default : WindowShadow;
            }
        }
        var anyMax = Windows.Stack.Any(w => w.Maximized && !w.Minimized);
        _workArea.IsHitTestVisible = anyMax;
        MaxFullScreen(anyMax);
    }

    WindowState? _beforeMax;
    /// <summary>Maximiertes Studio-Fenster = echtes Vollbild: auch das Trendo-Fenster geht auf volle Bildschirmgröße und kehrt beim Wiederherstellen zurück.</summary>
    void MaxFullScreen(bool on)
    {
        if (_opt.Isolated || SetupOverlayOpen) return; // Tests und Einrichtung steuern den Fensterzustand selbst
        if (on && WindowState != WindowState.FullScreen) { _beforeMax = WindowState; WindowState = WindowState.FullScreen; }
        else if (!on && _beforeMax is { } prev && !FocusMode) { _beforeMax = null; if (WindowState == WindowState.FullScreen) WindowState = prev; }
    }

    private static void DetachFrame(Control frame) { if (frame.Parent is Panel p) p.Children.Remove(frame); }

    /// <summary>Hängt die Rahmen um, ohne einen Rahmen hinzuzufügen, der noch woanders hängt.</summary>
    private static void Host(Panel panel, IEnumerable<Control> order)
    {
        var list = order.ToList();
        if (panel.Children.SequenceEqual(list)) return;
        foreach (var f in list) DetachFrame(f);
        panel.Children.Clear();
        foreach (var f in list) panel.Children.Add(f);
    }

    /// <summary>T-0816 (D1): offene Fenster und angeheftete Studios stehen in der Leiste selbst – wie bei Windows 11 erst die angehefteten
    /// (ein offenes angeheftetes Studio erscheint nur einmal, mit Strich darunter), dahinter weitere offene Fenster. Passt nicht alles hinein,
    /// wandern die letzten Einträge in „Weitere“.</summary>
    private void RenderTaskbar()
    {
        foreach (var c in _taskbar.Children.OfType<Control>()) _dockHover.Remove(c);
        _taskbar.Children.Clear();
        var active = Windows.Active is { Minimized: false } aw ? aw.Id : null;
        if (Windows.Notice is { } note)
        {
            var hint = new TextBlock { Name = "windows-notice", Text = note, Foreground = SchriftFarbe("#FACC15"), FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 220, TextWrapping = TextWrapping.Wrap };
            ToolTip.SetTip(hint, note); Avalonia.Automation.AutomationProperties.SetName(hint, note);
            _taskbar.Children.Add(hint);
        }
        var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        _dockActive = null;
        // feste Programme (Einstellungen, Texte, Medien …): ihr offenes Fenster erscheint nicht als zweiter Eintrag, der feste Knopf zeigt den Strich
        foreach (var (app, mark) in _dockMarks) { mark.IsVisible = false; if (_dockButtons.TryGetValue(app, out var fb)) { fb.ContextMenu = null; Avalonia.Automation.AutomationProperties.SetHelpText(fb, null); } }
        _dockMergedWin.Clear();
        foreach (var w in Windows.TaskOrder)
        {
            if (FixedAppOf(w) is not { } app || _dockMergedWin.ContainsKey(app) || !_dockMarks.TryGetValue(app, out var mark) || !_dockButtons.TryGetValue(app, out var fb) || (!fb.IsVisible && !_dockOverflow.Contains(fb))) continue;
            var on = w.Id == active;
            mark.IsVisible = true; mark.Width = on ? 18 : 6; mark.Background = on ? Accent : Brush.Parse(C("#FFA3A6AD", "#FF6B6E75"));
            fb.ContextMenu = PinMenu(null, w.Id);
            Avalonia.Automation.AutomationProperties.SetHelpText(fb, w.Title + (on ? " – aktiv" : w.Minimized ? " – minimiert" : " – geöffnet"));
            if (on) _dockActive = fb;
            _dockMergedWin.TryAdd(app, w.Id);
            listed.Add(w.Id);
        }
        var shortTaken = new HashSet<string>(DockWords.Values, StringComparer.OrdinalIgnoreCase);
        foreach (var pin in _settings.PinnedStudios.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var name = StudioCatalog.NameOf(pin, _studios.FirstOrDefault(s => string.Equals(s.Id, pin, StringComparison.OrdinalIgnoreCase))?.Name ?? pin);
            if (Windows.TaskOrder.FirstOrDefault(w => !listed.Contains(w.Id) && string.Equals(_windowStudio.GetValueOrDefault(w.Id), pin, StringComparison.OrdinalIgnoreCase)) is { } open)
            {
                listed.Add(open.Id); _taskbar.Children.Add(WindowEntry(open, active, shortTaken));
                continue;
            }
            var id = pin;
            _taskbar.Children.Add(DockEntry("pinbar-" + pin, pin, name, name + " – angeheftet", running: false, active: false, () => ActivateOrOpenStudio(id, name), PinMenu(pin, null), shortTaken));
        }
        foreach (var w in Windows.TaskOrder)
            if (!listed.Contains(w.Id)) _taskbar.Children.Add(WindowEntry(w, active, shortTaken));
        _taskbar.IsVisible = _taskbar.Children.Count > 0;
        FitDock();
        RenderOsRunning();
    }

    /// <summary>Leisten-Eintrag eines offenen Fensters: Symbol des Studios, kurzes Wort, Strich = geöffnet, langer goldener Strich = aktiv.</summary>
    Button WindowEntry(DeskWindow w, string? active, ISet<string> shortTaken)
    {
        var studio = _windowStudio.TryGetValue(w.Id, out var sid) ? sid : null;
        var on = w.Id == active;
        var id = w.Id;
        var b = DockEntry("task-" + w.Id, studio ?? (DockPageGlyph.ContainsKey("page:" + w.Page) ? "page:" + w.Page : ModuleOf(w.Page)), w.Title, w.Title + (w.Minimized ? " – minimiert" : on ? " – aktiv" : " – geöffnet"), running: true, active: on,
            () => { TaskbarClick(id); return Task.CompletedTask; }, PinMenu(studio, id), shortTaken);
        if (on) _dockActive = b;
        return b;
    }

    /// <summary>T-0816 (Gegenprüfung S4): festes Programm der Leiste, zu dem dieses Fenster gehört (Einstellungen, Trendo KI, Texte, Downloads, Medien, Webseite, Schutz) – oder null.</summary>
    internal string? FixedAppOf(DeskWindow w) => _windowStudio.GetValueOrDefault(w.Id) switch
    {
        "CORE-08" => "media", "CORE-07" => "code", "CORE-11" => "security",
        _ => w.Page switch { "settings" => "settings", "ki" => "ki", "downloads" => "browser", "office" => "office", _ => null },
    };

    /// <summary>Rechtsklick auf einen Leisten-Eintrag: anheften oder lösen (bei Studios) und Fenster schließen (bei offenen Fenstern).</summary>
    ContextMenu? PinMenu(string? studio, string? windowId)
    {
        var items = new List<MenuItem>();
        if (studio is not null && StudioCatalog.For(studio) is not null)
        {
            var pinned = StartMenu.IsPinned(_settings.PinnedStudios, studio);
            var pin = new MenuItem { Name = "dock-pin-toggle-" + studio, Header = pinned ? "Von der Leiste lösen" : "An die Leiste anheften" };
            pin.Click += (_, _) => { if (StartMenu.IsPinned(_settings.PinnedStudios, studio)) UnpinStudio(studio); else PinStudio(studio); };
            items.Add(pin);
        }
        if (windowId is not null)
        {
            var close = new MenuItem { Name = "dock-close-" + windowId, Header = "Fenster schließen" };
            close.Click += (_, _) => CloseWindow(windowId);
            items.Add(close);
        }
        if (items.Count == 0) return null;
        var menu = new ContextMenu();
        foreach (var i in items) menu.Items.Add(i);
        return menu;
    }

    /// <summary>Misst sich mit Größe 0, damit die Fläche die Zeilen nicht aufbläht, und legt Kinder beim Anordnen auf die ganze Fläche.</summary>
    private sealed class WorkAreaLayer : Panel
    {
        public WorkAreaLayer()
        {
            Name = "work-area"; Background = Brushes.Transparent; IsHitTestVisible = false;
            // Eigene Kennung: maximiert hat das Fenster dieselben Grenzen. Zwei namenlose Knoten mit gleichem Rechteck lässt Windows die ganze Baumabfrage mit E_FAIL abbrechen.
            AutomationProperties.SetName(this, "Arbeitsfläche");
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.Pane);
        }
        protected override Size MeasureOverride(Size available)
        {
            // Infinity und NaN dürfen nicht an die Kinder: Measure wirft bei NaN, und ein ungültiges Rechteck reißt den UIA-Baum ab.
            var finite = new Size(double.IsFinite(available.Width) ? available.Width : 0, double.IsFinite(available.Height) ? available.Height : 0);
            foreach (var c in Children) c.Measure(finite);
            return new Size();
        }
        protected override AutomationPeer OnCreateAutomationPeer() => new WorkAreaPeer(this);

        sealed class WorkAreaPeer(WorkAreaLayer owner) : ControlAutomationPeer(owner)
        {
            protected override Rect GetBoundingRectangleCore() => Finite(base.GetBoundingRectangleCore());
        }
        protected override Size ArrangeOverride(Size final)
        {
            foreach (var c in Children) c.Arrange(new Rect(final));
            return final;
        }
    }

    static Rect Finite(Rect rect) =>
        double.IsFinite(rect.X) && double.IsFinite(rect.Y) && double.IsFinite(rect.Width) && double.IsFinite(rect.Height) && rect.Width >= 0 && rect.Height >= 0
            ? rect : default;

    /// <summary>Rahmen eines Schreibtischfensters. Der Peer bleibt auch maximiert im Baum, mit dem Fenstertitel als Name.</summary>
    sealed class DeskFrame : Border
    {
        public static readonly DirectProperty<DeskFrame, string> WindowTitleProperty =
            AvaloniaProperty.RegisterDirect<DeskFrame, string>(nameof(WindowTitle), o => o.WindowTitle, (o, v) => o.WindowTitle = v);

        string _title = "";
        public string WindowTitle
        {
            get => _title;
            set
            {
                var next = value ?? "";
                if (_title == next) return;
                SetAndRaise(WindowTitleProperty, ref _title, next);
                AutomationProperties.SetName(this, next);
            }
        }

        protected override AutomationPeer OnCreateAutomationPeer() => new DeskFramePeer(this);

        sealed class DeskFramePeer : ControlAutomationPeer
        {
            public DeskFramePeer(DeskFrame owner) : base(owner)
            {
                owner.PropertyChanged += (_, e) =>
                {
                    if (e.Property == WindowTitleProperty)
                        RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, e.OldValue, e.NewValue);
                };
            }

            DeskFrame Frame => (DeskFrame)Owner;
            // Angehängte ControlType-Vorgabe ist sonst „None“ und verdeckt diesen Wert. None ist für Windows-UIA kein gültiger Typ.
            protected override AutomationControlType GetControlTypeOverrideCore() => AutomationControlType.Window;
            protected override string? GetNameCore() => string.IsNullOrWhiteSpace(Frame.WindowTitle) ? base.GetNameCore() : Frame.WindowTitle;
            protected override Rect GetBoundingRectangleCore() => Finite(base.GetBoundingRectangleCore());
        }
    }
}
