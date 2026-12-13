using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Shell;

namespace Trendo.App;

/// <summary>Bedienstil wie Windows 11, macOS oder Linux (GNOME) – Wunsch 04.11.2026: Desktop, Leisten, Startmenü, Fenster und Farben wie beim
/// jeweiligen System, ohne eine Trendo-Funktion zu verlieren. Der Stil „Trendo“ bleibt unverändert.
/// Nachgebaut nach den öffentlichen Gestaltungsregeln (Fluent/Windows 11, Apple HIG, GNOME HIG/Adwaita): Maße, Anordnung, Farben, Verhalten.
/// Fremde Logos, Hintergrundbilder und Symbole werden nicht übernommen – an ihrer Stelle steht das Trendo-Logo bzw. eigene Symbole.</summary>
public sealed partial class MainWindow
{
    static bool OsStyle => _style is "windows" or "mac" or "linux";
    private readonly Border _osLauncher = new() { Name = "os-launcher", IsVisible = false, ZIndex = 1000 };
    private readonly Border _osWidgets = new() { Name = "os-widgets", IsVisible = false, ZIndex = 990 };
    private readonly StackPanel _osRunning = new() { Name = "os-running", Orientation = Orientation.Horizontal, Spacing = 2 };
    private readonly StackPanel _osDeskExtras = new() { Name = "os-desk-extras", Spacing = 10 };
    private readonly TextBox _osSearch = new() { Name = "os-search" };
    private readonly StackPanel _osResults = new() { Name = "os-results", Spacing = 2 };
    /// <summary>Aktualisierungen der Leiste (Uhr, Datum, Zähler, Mitteilungspunkt) je Element – ein Neuaufbau der Leiste ersetzt den alten Eintrag,
    /// statt ihn anzuhängen (T-0816c2, K1).</summary>
    private readonly Dictionary<string, Action> _osClockUpdates = [];
    /// <summary>T-0816c2 (K1): ungelesene Mitteilungen – nach dem Öffnen des Uhr- bzw. Mitteilungsmenüs gelesen, bis eine neue kommt.</summary>
    private bool _osNotesUnread;
    private readonly HashSet<string> _osApprovalsSeen = [];
    private readonly Dictionary<string, Button> _dockButtons = [];
    private List<DockApp> _dockApps = [];
    private TextBlock? _osAppTitle;
    private string _osMode = "";
    private readonly Border _osCal = new() { Name = "os-calendar-panel", IsVisible = false, ZIndex = 991 };
    private readonly Border _osQuick = new() { Name = "os-quick", IsVisible = false, ZIndex = 992 };
    private readonly List<(DateTime At, string Text)> _osNotes = [];
    private DateTime _osMonth = DateTime.Today;
    /// <summary>„Nicht stören“: Hinweise landen nur in den Mitteilungen.</summary>
    public bool OsDnd { get; set; }
    private readonly ContentControl _osNotesHost = new() { Name = "os-notes-host" };
    public bool OsCalendarOpen => _osCal.IsVisible || (_style != "windows" && _osWidgets.IsVisible);
    public bool OsQuickOpen => _osQuick.IsVisible;
    public IReadOnlyList<string> OsNotifications => [.. _osNotes.Select(n => n.Text)];
    private (Control Main, Control Results)? _osViews;
    public bool OsLauncherOpen => _osLauncher.IsVisible;
    public bool OsWidgetsOpen => _osWidgets.IsVisible;
    public string OsLauncherMode => _osMode;

    /// <summary>Höhe der Leisten oben/unten je Stil (Bildpunkte bei 100 %): Windows-Taskleiste 48, Mac-Menüleiste 24 + Dock, GNOME-Leiste 32.</summary>
    static (double Top, double Bottom) OsBars => _style switch { "windows" => (0, 48), "mac" => (24, 76), "linux" => (32, 0), _ => (0, 0) };
    static bool OsLight => _theme == "hell";

    /// <summary>Farben wie im Original (Windows 11 Mica, macOS, Adwaita) – hell und dunkel; eigene Akzentfarbe des Nutzers hat Vorrang.
    /// T-0700: Akzent in allen Bedienstilen Trendo-Gold statt des blauen System-Akzents (Dunkel-Gold-Look, kein Blau als Akzent).</summary>
    private static void ApplyOsPalette(UserSettings s)
    {
        var l = OsLight;
        (string glass, string strong, string tile, string edge, string muted, string text, string accent, string shadow) p = (_style, l) switch
        {
            ("windows", false) => ("#F2272727", "#FF202020", "#FF2B2B2B", "#1FFFFFFF", "#FFC5C5C5", "#FFFFFFFF", "#FFC9A227", "0 8 16 0 #42000000"),
            ("windows", true) => ("#F2F9F9F9", "#FFF3F3F3", "#FFFFFFFF", "#1A000000", "#FF5C5C5C", "#FF1B1B1B", "#FFB8901C", "0 8 16 0 #24000000"),
            ("mac", false) => ("#E6282828", "#FF1E1E1E", "#FF2C2C2E", "#26FFFFFF", "#FF98989D", "#E5FFFFFF", "#FFC9A227", "0 22 70 4 #59000000"),
            ("mac", true) => ("#E6F5F5F5", "#FFECECEC", "#FFFFFFFF", "#1A000000", "#FF5F5F64", "#D9000000", "#FFB8901C", "0 22 70 4 #40000000"),
            ("linux", false) => ("#FF2E2E32", "#FF222226", "#FF36363A", "#26FFFFFF", "#FFA6A6AA", "#FFFFFFFF", "#FFC9A227", "0 2 8 0 #4D000000"),
            _ => ("#FFFFFFFF", "#FFFAFAFB", "#FFFFFFFF", "#1F000000", "#FF5E5C64", "#CC000006", "#FFB8901C", "0 2 8 0 #26000000"),
        };
        Glass = Brush.Parse(p.glass); GlassStrong = Brush.Parse(p.strong); TileBg = Brush.Parse(p.tile); Edge = Brush.Parse(p.edge); EdgeLit = Edge;
        Muted = Brush.Parse(p.muted); Text = Brush.Parse(p.text); CardShadow = BoxShadows.Parse(p.shadow);
        var own = s.EffectiveAccent(DateTime.Now);
        Accent = own != "#C9A227" && AccentChoices.Any(a => a.Id == own) ? Brush.Parse(own) : Brush.Parse(p.accent);
    }

    /// <summary>Systemschrift: Segoe UI Variable (Windows), SF Pro (Mac, nur wenn vorhanden), Cantarell (GNOME) – sonst Inter.</summary>
    static FontFamily? OsFont => _style switch
    {
        "windows" => new FontFamily("Segoe UI Variable Text, Segoe UI, Inter"),
        "mac" => new FontFamily("SF Pro Text, .AppleSystemUIFont, Helvetica Neue, Inter"),
        "linux" => new FontFamily("Cantarell, Adwaita Sans, Ubuntu, Inter"),
        _ => null,
    };

    /// <summary>Baut die Hülle des Stils: Seitenspalten und Trendo-Kopf weg, dafür Taskleiste/Menüleiste/Dock/GNOME-Leiste; Widgets und KI behalten ihren Platz.</summary>
    private void ApplyOsShell(Grid root, Grid ui, Grid body, Control top, Control left, Control right, Control dock)
    {
        if (!OsStyle) return;
        if (OsFont is { } f) FontFamily = f;
        if (OsArrowCursor() is { } cur) Cursor = cur; // Mauszeiger wie im System (Windows weiß, Mac und GNOME schwarz)
        OsMenuStyles();
        AddHandler(KeyDownEvent, (_, e) => { if (e.Key is not (Key.LWin or Key.RWin) && OsWindowKey(e.Key, e.KeyModifiers)) e.Handled = true; }, RoutingStrategies.Tunnel);
        top.IsVisible = false; left.IsVisible = false; dock.IsVisible = false;
        body.Children.Remove(right); // die Widgets ziehen in die Widget-Leiste / Mitteilungszentrale / Kalender-Ansicht
        body.ColumnDefinitions = new ColumnDefinitions("0,*,0"); body.Margin = new Thickness(0);
        _center.Margin = new Thickness(16, 12, 16, 8);
        var (t, b) = OsBars; ui.Margin = new Thickness(0, t, 0, b);
        switch (_style)
        {
            case "windows": root.Children.Add(WinTaskbar()); break;
            case "mac": root.Children.Add(MacMenuBar()); root.Children.Add(MacDock()); break;
            case "linux": root.Children.Add(GnomeTopBar()); break;
        }
        // Widgets: alles aus der rechten Spalte plus Schnellaktionen und Projekte vom Trendo-Desktop
        var scroll = new ScrollViewer { Content = new StackPanel { Spacing = 10, Children = { _osDeskExtras, right } }, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        right.Width = double.NaN; right.HorizontalAlignment = HorizontalAlignment.Stretch;
        var head = new TextBlock { Text = _style switch { "windows" => "Widgets", "mac" => "Mitteilungen und Widgets", _ => "Mitteilungen" }, FontSize = _style == "windows" ? 20 : 15, FontWeight = FontWeight.SemiBold, Foreground = Text, Margin = new Thickness(4, 0, 0, 10) };
        _osWidgets.Child = _style switch
        {
            "mac" => new DockPanel { Children = { Top(head), Top(OsCard(OsCalendar(), 14)), Top(_osNotesHost), scroll } },
            "linux" => new Grid { ColumnDefinitions = new ColumnDefinitions("*,16,300"), Children = {
                new DockPanel { Children = { Top(_osNotesHost), scroll } },
                Pos(new StackPanel { Spacing = 10, Children = { head, OsCalendar(), new Border { CornerRadius = new CornerRadius(12), Background = Brush.Parse(OsLight ? "#0F000000" : "#14FFFFFF"), Padding = new Thickness(12),
                    Child = new StackPanel { Children = { new TextBlock { Text = "Termine", FontWeight = FontWeight.Bold, Foreground = Text }, new TextBlock { Text = "Keine Termine", Foreground = Muted, FontSize = Schrift.Hilfe } } } } } }, 2) } },
            _ => new DockPanel { Children = { Top(head), scroll } },
        };
        _osWidgets.Background = GlassStrong; _osWidgets.BorderBrush = Edge; _osWidgets.BorderThickness = new Thickness(1); _osWidgets.BoxShadow = CardShadow; _osWidgets.Padding = new Thickness(16);
        switch (_style)
        {
            case "windows": // Widget-Leiste links, über der Taskleiste
                _osWidgets.Width = 470; _osWidgets.CornerRadius = new CornerRadius(8); _osWidgets.HorizontalAlignment = HorizontalAlignment.Left; _osWidgets.VerticalAlignment = VerticalAlignment.Stretch;
                _osWidgets.Margin = new Thickness(12, 12, 0, 60); break;
            case "mac": // Mitteilungszentrale rechts unter der Menüleiste
                _osWidgets.Width = 360; _osWidgets.CornerRadius = new CornerRadius(18); _osWidgets.HorizontalAlignment = HorizontalAlignment.Right; _osWidgets.VerticalAlignment = VerticalAlignment.Stretch;
                _osWidgets.Margin = new Thickness(0, 32, 10, 10); _osWidgets.Background = Brush.Parse(OsLight ? "#E6F2F2F2" : "#D9262626"); break;
            default: // GNOME: Kalender und Mitteilungen mittig unter der Leiste
                _osWidgets.Width = 720; _osWidgets.CornerRadius = new CornerRadius(18); _osWidgets.HorizontalAlignment = HorizontalAlignment.Center; _osWidgets.VerticalAlignment = VerticalAlignment.Top;
                _osWidgets.MaxHeight = 720; _osWidgets.Margin = new Thickness(0, 38, 0, 0);
                head.Text = DateTime.Now.ToString("dddd, d. MMMM yyyy", CultureInfo.GetCultureInfo("de-DE")); break;
        }
        Grid.SetRowSpan(_osWidgets, 2); root.Children.Add(_osWidgets);
        Grid.SetRowSpan(_osCal, 2); root.Children.Add(_osCal);
        Grid.SetRowSpan(_osQuick, 2); root.Children.Add(_osQuick);
        // Hinweise erscheinen, wo das System sie zeigt: Windows unten rechts, Mac oben rechts, GNOME oben mittig
        switch (_style)
        {
            case "mac": _toastHost.HorizontalAlignment = HorizontalAlignment.Right; _toastHost.VerticalAlignment = VerticalAlignment.Top; _toastHost.Margin = new Thickness(0, 32, 12, 0); break;
            case "linux": _toastHost.HorizontalAlignment = HorizontalAlignment.Center; _toastHost.VerticalAlignment = VerticalAlignment.Top; _toastHost.Margin = new Thickness(0, 40, 0, 0); break;
            default: _toastHost.HorizontalAlignment = HorizontalAlignment.Right; _toastHost.VerticalAlignment = VerticalAlignment.Bottom; _toastHost.Margin = new Thickness(0, 0, 12, 60); break;
        }
        Grid.SetRowSpan(_osLauncher, 2); root.Children.Add(_osLauncher);
        _osSearch.TextChanged += (_, _) => FillOsLauncher();
        _osSearch.KeyDown += async (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; await OsSearchEnter(); } else if (e.Key == Key.Escape) { CloseOsLauncher(); e.Handled = true; } };
        // Klick daneben schließt Startmenü, Launchpad, Übersicht und Widgets
        AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (e.Source is not Visual v) return;
            bool Inside(Control target) { for (Visual? p = v; p is not null; p = p.GetVisualParentSafe()) if (p == target || (p is Control c && c.Name?.StartsWith("os-toggle", StringComparison.Ordinal) == true)) return true; return false; }
            if (OsLauncherOpen && !Inside(_osLauncher)) CloseOsLauncher();
            if (OsWidgetsOpen && !Inside(_osWidgets)) _osWidgets.IsVisible = false;
            if (_osCal.IsVisible && !Inside(_osCal)) _osCal.IsVisible = false;
            if (_osQuick.IsVisible && !Inside(_osQuick)) _osQuick.IsVisible = false;
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        timer.Tick += (_, _) => RefreshOsClocks();
        timer.Start(); Closed += (_, _) => timer.Stop();
        RefreshOsClocks();
        RenderOsRunning();
        static Control Top(Control c) { DockPanel.SetDock(c, Avalonia.Controls.Dock.Top); return c; }
    }

    /// <summary>Pfeil-Zeiger selbst gezeichnet: Windows weiß mit schwarzem Rand, Mac schwarz mit weißem Rand und Schatten, GNOME (Adwaita) schwarz mit weißem Rand.</summary>
    static Cursor? OsArrowCursor()
    {
        try
        {
            var white = _style == "windows";
            var path = new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse("M2,2 L2,23 L7.2,18 L10.6,25.6 L13.8,24.2 L10.5,16.8 L17.6,16.8 Z"), Fill = white ? Brushes.White : Brushes.Black,
                Stroke = white ? Brushes.Black : Brushes.White, StrokeThickness = 1.4, StrokeJoin = PenLineJoin.Round };
            if (_style == "mac") path.Effect = new DropShadowEffect { BlurRadius = 3, OffsetX = 0, OffsetY = 1, Opacity = 0.45, Color = Colors.Black };
            var host = new Canvas { Width = 32, Height = 32, Children = { path } };
            host.Measure(new Size(32, 32)); host.Arrange(new Rect(0, 0, 32, 32));
            var rtb = new Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize(32, 32)); rtb.Render(host);
            return new Cursor(rtb, new PixelPoint(2, 2));
        }
        catch (Exception e) when (e is InvalidOperationException or NotSupportedException or PlatformNotSupportedException or ArgumentException or NullReferenceException) { return null; }
    }

    /// <summary>Menüs wie im System: Windows 11 Ecken 8, Mac 6 (schmale Ränder), GNOME 12; Hintergrund wie die Fenster.</summary>
    void OsMenuStyles()
    {
        var r = _style switch { "mac" => 6, "linux" => 12, _ => 8 };
        foreach (var t in new[] { typeof(ContextMenu), typeof(MenuFlyoutPresenter) })
        {
            var st = new Avalonia.Styling.Style(x => x.OfType(t));
            st.Setters.Add(new Avalonia.Styling.Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(r)));
            st.Setters.Add(new Avalonia.Styling.Setter(TemplatedControl.BackgroundProperty, GlassStrong));
            st.Setters.Add(new Avalonia.Styling.Setter(TemplatedControl.BorderBrushProperty, Edge));
            st.Setters.Add(new Avalonia.Styling.Setter(TemplatedControl.PaddingProperty, new Thickness(_style == "mac" ? 5 : 4)));
            Styles.Add(st);
        }
        var mi = new Avalonia.Styling.Style(x => x.OfType<MenuItem>());
        mi.Setters.Add(new Avalonia.Styling.Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(_style == "mac" ? 4 : _style == "linux" ? 6 : 4)));
        mi.Setters.Add(new Avalonia.Styling.Setter(TemplatedControl.PaddingProperty, _style == "mac" ? new Thickness(10, 3) : _style == "linux" ? new Thickness(12, 8) : new Thickness(12, 6)));
        Styles.Add(mi);
    }

    /// <summary>Fenster-Tastenkürzel wie im System (Mac ⌘W/⌘M/⌘Q/⌘Leer/⌘,; Windows Alt+F4, Win+↑/↓, Win+E/W/S/D; GNOME Alt+F4, Super+↑/↓/A).</summary>
    public bool OsWindowKey(Key key, KeyModifiers mods)
    {
        var act = OsBehavior.WindowKey(_style, key.ToString(), ModsOf(mods), OperatingSystem.IsMacOS());
        var w = Windows.Active;
        switch (act)
        {
            case "close" when w is not null && w.Page == "dateien" && key == Key.W && FilesTabCount > 1: FilesCloseTab(); return true; // ⌘W/Strg+W: erst die Registerkarte
            case "close" when w is not null && key == Key.W && Programs.ContainsKey(w.Page) && ProgramActive(w.Page) is not null: return false; // T-0829d2: ebenso in Programmen – erst das Dokument (Kürzel der Menüs), dann das Fenster
            case "close" when w is not null: CloseWindow(w.Id); return true;
            case "minimize" when w is not null: Windows.Minimize(w.Id); AfterWindowChange(); return true;
            case "maximize" when w is not null && !w.Maximized: Windows.ToggleMaximize(w.Id); AfterWindowChange(); return true;
            case "restore" when w is not null && w.Maximized: Windows.ToggleMaximize(w.Id); AfterWindowChange(); return true;
            case "restore" when w is not null: Windows.Minimize(w.Id); AfterWindowChange(); return true;
            case "desktop": ShowDesktopToggle(); return true; // T-0816c (D12): wie Windows – zweimal drücken holt die Fenster zurück
            case "spotlight": ToggleOsLauncher(_style == "mac" ? "spotlight" : "search"); return true;
            case "search": ToggleOsLauncher("search"); return true;
            case "apps" or "overview": ToggleOsLauncher("start"); return true;
            case "settings": Show("settings"); return true;
            case "files": Show("dateien"); return true;
            case "widgets": ToggleOsWidgets(); return true;
            case "switch": CycleWindows(mods.HasFlag(KeyModifiers.Shift) ? -1 : 1); return true;
            default: return false;
        }
    }

    /// <summary>Desktop-Symbole wie im System: Spalte links oben (Windows, GNOME) bzw. rechts oben (Mac), Symbol mit Beschriftung darunter,
    /// Einfachklick wählt, Doppelklick öffnet. Windows zeigt „Dieser PC“ und „Papierkorb“ wie ab Werk.</summary>
    private Control OsDesktopIcons()
    {
        var col = DeskPanel("os-desktop-icons");
        Button? selected = null;
        void Ic(string name, string? id, Control content, string label, string tip, Func<Button, Task> open)
        {
            var b = new Button { Name = name, Margin = new Thickness(2), Padding = new Thickness(2, 4), Background = Brushes.Transparent, BorderThickness = new Thickness(1), BorderBrush = Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
                CornerRadius = new CornerRadius(_style == "windows" ? 2 : 6), VerticalContentAlignment = VerticalAlignment.Top, HorizontalContentAlignment = HorizontalAlignment.Center, Content = content };
            b.SetValue(DeskIconPanel.IconIdProperty, id ?? name); b.SetValue(DeskIconPanel.FixedProperty, id is null); b.SetValue(DeskIconPanel.LargeProperty, id is not null && _settings.DesktopLook.Large.Contains(id));
            Avalonia.Automation.AutomationProperties.SetName(b, label); ToolTip.SetTip(b, tip);
            b.Click += (_, _) =>
            {
                if (selected is { } old) { old.Background = Brushes.Transparent; old.BorderBrush = Brushes.Transparent; }
                selected = b; b.Background = Brush.Parse(_style == "windows" ? "#4DC9A227" : "#40FFFFFF"); b.BorderBrush = Brush.Parse(_style == "windows" ? "#99C9A227" : "#00FFFFFF");
            };
            b.DoubleTapped += async (_, _) => await open(b);
            b.KeyDown += async (_, e) => { if (e.Key == Key.Enter && _style != "mac") await open(b); };
            if (id is not null) b.ContextMenu = DeskIconMenu(id);
            col.Children.Add(b);
        }
        foreach (var (name, icon, label, open) in OsSystemIcons()) Ic(name, null, OsIconContent(icon, label, false), label, label, _ => { open(); return Task.CompletedTask; });
        foreach (var id in _settings.DesktopIcons)
        {
            if (DeskIconInfo(id) is not { } info) continue;
            var sid = id; var title = DeskTitle(id); var folder = DesktopRules.IsFolder(id);
            Ic("os-desk-" + DeskKey(sid), sid, OsIconContent(OsIconGlyph(sid), title, _settings.DesktopLook.Large.Contains(sid)), folder ? $"Ordner {title}, {info.Sub}" : title, folder ? $"{title} – {info.Sub}" : title,
                async b => { if (folder) OpenDeskFolder(sid, b); else await OpenDeskIcon(sid); });
        }
        return col;
    }

    /// <summary>Systemsymbole des Stils: Windows zeigt „Dieser PC“ und „Papierkorb“ wie ab Werk; sie stehen immer zuerst.</summary>
    List<(string Name, Control Icon, string Label, Action Open)> OsSystemIcons()
    {
        if (_style != "windows") return [];
        var f = _settings.DesktopLook.Factor();
        return [
            ("os-desk-pc", new Border { Width = 48 * f, Height = 40 * f, CornerRadius = new CornerRadius(3), Background = OsGrad("#4FC3F7", "#0277BD"), Child = Ico(Mdi.Monitor, 30 * f, Brushes.White) }, "Dieser PC", () => FilesGo(PcPlace)),
            ("os-desk-trash", Ico(Mdi.Delete, 44 * f, OsGrad("#ECEFF1", "#90A4AE")), "Papierkorb", () => { if (_dockButtons.TryGetValue("trash", out var t)) t.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); })];
    }

    /// <summary>Symbolbild eines Desktop-Symbols in den Systemstilen (Ordner mit dem Ordnersymbol des Stils).</summary>
    Control OsIconGlyph(string id)
    {
        var l = _settings.DesktopLook; var size = 46 * l.Factor() * (l.Large.Contains(id) ? 2.2 : 1);
        if (DesktopRules.IsFolder(id)) return FolderIcon(size);
        return id.StartsWith("page:", StringComparison.Ordinal) || id.StartsWith("app:", StringComparison.Ordinal) ? Chip(Mdi.Apps, "#5C9DFF", "#283593", size, 0.58)
            : StudioIcons.For(id) is { } si ? Chip(si.Path, si.C1, si.C2, size, 0.58) : Chip(Mdi.Apps, "#90A4AE", "#455A64", size, 0.58);
    }

    /// <summary>Symbol mit Beschriftung darunter (weiß mit Schatten, höchstens zwei Zeilen) – für Desktop und Vorschau im Editor.</summary>
    Control OsIconContent(Control icon, string label, bool large)
    {
        var l = _settings.DesktopLook; var width = 94 * l.Factor() * (large ? 2 : 1) - 10;
        var box = new StackPanel { Spacing = 4, Children = { new Border { HorizontalAlignment = HorizontalAlignment.Center, Child = icon } } };
        if (l.Labels) box.Children.Add(new TextBlock { Text = label, FontSize = Schrift.Hilfe, Foreground = Brushes.White, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxWidth = width, MaxHeight = 34, TextTrimming = TextTrimming.CharacterEllipsis,
            Effect = new DropShadowEffect { BlurRadius = 4, OffsetX = 0, OffsetY = 1, Opacity = 0.9, Color = Colors.Black } });
        return box;
    }

    /// <summary>Fenster zur Seite (zum Zeitpunkt des Klicks – die Leiste entsteht manchmal, bevor es das Fenster gibt).</summary>
    DeskWindow? WindowOfPage(string page) => Windows.Active is { } a && a.Page == page ? a : Windows.Stack.LastOrDefault(w => w.Page == page);

    /// <summary>Fensterknöpfe für eine eigene Kopfleiste: Mac-Ampel (links) bzw. GNOME-Schließen (rechts).</summary>
    Control OsHeaderCaps(string page)
    {
        Button Cap(string name, string tip, string glyph, string col, Action<DeskWindow> a)
        {
            var mac = _style == "mac";
            var b = new Button { Name = name, Width = mac ? 12 : 24, Height = mac ? 12 : 24, Padding = new Thickness(0), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(0),
                Background = Brush.Parse(col), Foreground = mac ? Brush.Parse("#80000000") : Text, FontSize = mac ? 8 : 10, Content = mac ? "" : glyph,
                HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, mac ? 8 : 0, 0), VerticalAlignment = VerticalAlignment.Center };
            if (mac) { b.PointerEntered += (_, _) => b.Content = glyph; b.PointerExited += (_, _) => b.Content = ""; }
            ToolTip.SetTip(b, tip); Avalonia.Automation.AutomationProperties.SetName(b, tip); SimpleWords.Keep(b); // T-0816c2 (K5): nur Symbol wie im Original
            b.Click += (_, _) => { if (WindowOfPage(page) is { } w) a(w); }; return b;
        }
        if (_style == "windows") // Windows 11: Minimieren, Maximieren, Schließen – 46 × 32, Schließen beim Darüberfahren rot
        {
            Button W(string name, string glyph, string tip, Action<DeskWindow> a)
            {
                var b = new Button { Name = name, Content = glyph, Width = 46, Height = 32, Padding = new Thickness(0), CornerRadius = new CornerRadius(0), BorderThickness = new Thickness(0), Background = Brushes.Transparent,
                    Foreground = Text, FontSize = Schrift.Leiste, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, VerticalAlignment = VerticalAlignment.Top };
                var hover = name == "head-close" ? Brush.Parse("#C42B1C") : Brush.Parse(_theme == "hell" ? "#0F000000" : "#0FFFFFFF");
                b.PointerEntered += (_, _) => { b.Background = hover; if (name == "head-close") b.Foreground = Brushes.White; };
                b.PointerExited += (_, _) => { b.Background = Brushes.Transparent; b.Foreground = Text; };
                ToolTip.SetTip(b, tip); Avalonia.Automation.AutomationProperties.SetName(b, tip); SimpleWords.Keep(b); // T-0816c2 (K5): nur Symbol wie im Original
            b.Click += (_, _) => { if (WindowOfPage(page) is { } w) a(w); }; return b;
            }
            return new StackPanel { Name = "head-caps", Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Children = {
                W("head-min", "—", "Minimieren", w => { Windows.Minimize(w.Id); AfterWindowChange(); }), W("head-max", "☐", "Maximieren", w => { Windows.ToggleMaximize(w.Id); AfterWindowChange(); }),
                W("head-close", "✕", "Schließen", w => CloseWindow(w.Id)) } };
        }
        if (_style == "mac")
            return new StackPanel { Name = "head-caps", Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 6, 0), Children = {
                Cap("head-close", "Schließen", "✕", "#FF5F57", w => CloseWindow(w.Id)), Cap("head-min", "Im Dock ablegen", "—", "#FEBC2E", w => { Windows.Minimize(w.Id); AfterWindowChange(); }),
                Cap("head-max", "Zoomen", "+", "#28C840", w => { Windows.ToggleMaximize(w.Id); AfterWindowChange(); }) } };
        return Cap("head-close", "Schließen", "✕", _theme == "hell" ? "#14000000" : "#1AFFFFFF", w => CloseWindow(w.Id));
    }

    /// <summary>Eigene Kopfleiste verschiebt das Fenster (Doppelklick maximiert) – wie Titelleisten in Mac und GNOME.</summary>
    void OsHeaderDrag(Control bar, string page)
    {
        Point? from = null; string? wid = null;
        bar.PointerPressed += (_, e) =>
        {
            if (e.Source is Visual v && (v.FindAncestorOfType<Button>(true) is not null || v.FindAncestorOfType<TextBox>(true) is not null)) return;
            if (WindowOfPage(page) is not { } w) return; wid = w.Id;
            if (e.ClickCount == 2) { Windows.ToggleMaximize(w.Id); AfterWindowChange(); return; }
            from = e.GetPosition(_winCanvas); e.Pointer.Capture(bar);
        };
        bar.PointerMoved += (_, e) =>
        {
            if (from is not { } f || wid is null) return; var p = e.GetPosition(_winCanvas);
            if (Windows.Get(wid) is { Maximized: true } mx) { mx.Maximized = false; mx.X = p.X - mx.W / 2; mx.Y = 0; }
            Windows.Move(wid, p.X - f.X, p.Y - f.Y); from = p; LayoutWindows();
        };
        bar.PointerReleased += (_, e) => { from = null; e.Pointer.Capture(null); };
    }

    // ---------- gemeinsame Bausteine ----------
    static readonly CultureInfo OsDe = CultureInfo.GetCultureInfo("de-DE");
    TextBlock OsClock(string name, Func<DateTime, string> fmt, double size, FontWeight weight = FontWeight.Normal, TextAlignment align = TextAlignment.Right)
    {
        var t = new TextBlock { Name = name, FontSize = size, FontWeight = weight, TextAlignment = align, VerticalAlignment = VerticalAlignment.Center };
        _osClockUpdates[name] = () => t.Text = fmt(DateTime.Now);
        return t;
    }

    /// <summary>Uhr, Zähler und Mitteilungspunkt sofort nachziehen (nicht erst im 15-Sekunden-Takt).</summary>
    void RefreshOsClocks() { foreach (var u in _osClockUpdates.Values.ToList()) u(); }

    /// <summary>T-0816c2 (K1): Punkt an der Uhr – ungelesene Mitteilungen oder neue Freigaben seit dem letzten Öffnen.</summary>
    bool OsNoteDotShown()
    {
        // neue Freigabe = eine Kennung, die beim letzten Öffnen noch nicht da war (nicht nur die Anzahl – erledigt + neu hielte sie gleich)
        return (_osNotesUnread && _osNotes.Count > 0) || _core.Approvals.Pending().Any(a => !_osApprovalsSeen.Contains(a.Id));
    }

    /// <summary>Mitteilungen wurden angesehen: der Punkt verschwindet, bis eine neue Mitteilung oder Freigabe kommt.</summary>
    void MarkOsNotesRead() { _osNotesUnread = false; _osApprovalsSeen.Clear(); _osApprovalsSeen.UnionWith(_core.Approvals.Pending().Select(a => a.Id)); RefreshOsClocks(); }

    /// <summary>Neue Mitteilung (aus <see cref="Toast"/>): Liste sofort zeigen, wenn sie offen ist, sonst als ungelesen markieren.</summary>
    void OsNoteArrived()
    {
        if (!OsStyle) return;
        if (OsWidgetsOpen) _osNotesHost.Content = OsNotesView();          // Liste offen: sofort darin zeigen, gilt als gesehen
        else if (_osCal.IsVisible) { _osCal.IsVisible = false; ToggleOsCal(); } // Windows: Benachrichtigungen und Kalender neu aufbauen
        else _osNotesUnread = true;
        RefreshOsClocks();
    }

    static Button OsFlat(string name, Control content, string tip, Action click, double w = double.NaN, double h = double.NaN, double radius = 4)
    {
        var b = new Button { Name = name, Content = content, Width = w, Height = h, Padding = new Thickness(6, 0), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(radius), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Foreground = Text };
        ToolTip.SetTip(b, tip); Avalonia.Automation.AutomationProperties.SetName(b, tip); b.Click += (_, _) => click();
        return b;
    }

    /// <summary>Eigene, einfache Statussymbole (WLAN, Lautsprecher, Akku) – keine fremden Symbole.</summary>
    static Control StatusGlyphs(IBrush fg, double size = 15)
    {
        Control P(string d) => new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse(d), Fill = fg, Stretch = Stretch.Uniform, Width = size, Height = size * 0.8, Margin = new Thickness(4, 0) };
        return new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = {
            P(Mdi.Wifi),
            P("M3 9 H7 L12 4 V20 L7 15 H3 Z M15 8 C17 9.5 17 14.5 15 16 L14 15 C15.3 13.8 15.3 10.2 14 9 Z M17.5 5.5 C21 8.5 21 15.5 17.5 18.5 L16.5 17.5 C19.3 15 19.3 9 16.5 6.5 Z"),
            P("M2 7 H19 V17 H2 Z M3.5 8.5 V15.5 H15 V8.5 Z M20 10 H22 V14 H20 Z") } };
    }

    /// <summary>Taskleisten-/Dock-Knopf für ein Trendo-Programm – ruft genau die Funktion des Trendo-Docks auf.</summary>
    Button OsAppButton(DockApp a, double box, double icon, double radius, bool squircle)
    {
        Control face = squircle
            ? new Border { Width = icon, Height = icon, CornerRadius = new CornerRadius(icon * 0.225), Background = OsGrad(a.C1, a.C2), BoxShadow = BoxShadows.Parse("0 1 3 0 #40000000"),
                Child = Ico(a.Icon, icon * 0.58, a.Fg ?? Brushes.White) }
            : Ico(a.Icon, icon, a.Fg ?? OsGrad(a.C1, a.C2));
        if (_style == "windows")
        {
            // Gegenprüfung S3: Strich unter dem Programm, wenn sein Fenster offen ist – das Fenster steht dann nicht ein zweites Mal in der Taskleiste
            var mark = new Border { Name = "os-app-" + a.Id + "-mark", Height = 3, Width = 6, CornerRadius = new CornerRadius(1.5), IsVisible = false, IsHitTestVisible = false,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 1) };
            face = new Grid { Width = box, Height = box, Children = { new Border { Child = face, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, mark } };
            _osAppMarks[a.Id] = mark;
        }
        var b = OsFlat("os-app-" + a.Id, face, a.Label, () => { if (_dockButtons.TryGetValue(a.Id, out var d)) d.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); }, box, box, radius);
        b.Padding = new Thickness(0);
        if (_dockButtons.TryGetValue(a.Id, out var orig)) { b.IsVisible = orig.IsVisible; b.IsEnabled = orig.IsEnabled; }
        ToolTip.SetPlacement(b, _style == "linux" ? PlacementMode.Top : PlacementMode.Top);
        return b;
    }

    // ---------- Windows 11 ----------
    private Control WinTaskbar()
    {
        var fg = Brush.Parse(OsLight ? "#FF1B1B1B" : "#FFFFFFFF");
        // T-0816c (D12): Start-Logo in Originalgröße 24 px
        var start = OsFlat("os-start", Logo(24, tile: false), "Start", () => ToggleOsLauncher("start"), 40, 40);
        start.Name = "os-toggle-start";
        var search = new Button { Name = "os-toggle-search", Height = 32, Width = 210, Padding = new Thickness(12, 0), CornerRadius = new CornerRadius(16), HorizontalContentAlignment = HorizontalAlignment.Left,
            Background = Brush.Parse(OsLight ? "#B3FFFFFF" : "#0FFFFFFF"), BorderBrush = Brush.Parse(OsLight ? "#14000000" : "#17FFFFFF"), BorderThickness = new Thickness(1), Margin = new Thickness(4, 0),
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { Ico(Mdi.Magnify, 15, fg), new TextBlock { Text = "Suche", Foreground = Brush.Parse(OsLight ? "#FF5C5C5C" : "#FFC5C5C5"), FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center } } } };
        ToolTip.SetTip(search, "Suchen und Trendo KI fragen"); search.Click += (_, _) => ToggleOsLauncher("search");
        // T-0816c (D12): Knopf „Aufgabenansicht“ wie in Windows 11 – zeigt alle offenen Fenster zum Wechseln
        var taskView = OsFlat("os-taskview", Ico(Mdi.TaskView, 20, fg), "Aufgabenansicht", () => { }, 40, 40);
        taskView.Padding = new Thickness(0); taskView.Flyout = TaskViewFlyout(fg);
        var center = new StackPanel { Name = "os-center", Orientation = Orientation.Horizontal, Spacing = 2, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Children = { start, search, taskView } };
        var apps = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        foreach (var a in _dockApps) apps.Children.Add(OsAppButton(a, 40, 24, 4, false));
        center.Children.Add(apps);
        center.Children.Add(_osRunning);
        // T-0816 (D1): Überlaufmenü wie bei Windows 11 – „…“ nimmt die Symbole auf, die nicht mehr in die Mitte passen
        var more = OsFlat("os-more", Ico(Mdi.DotsHorizontal, 18, fg), "Weitere Programme", () => { }, 40, 40);
        more.Padding = new Thickness(0); more.IsVisible = false; more.Flyout = OverflowFlyout(_osOverflow);
        center.Children.Add(more);
        var widgets = OsFlat("os-toggle-widgets", new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = {
            Ico(Mdi.StarFourPoints, 22, OsGrad("#FFE08A", "#C9A227")),
            new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = "Trendo KI", FontSize = Schrift.Hilfe, Foreground = fg }, new TextBlock { Text = "Widgets", FontSize = Schrift.Leiste, Foreground = Brush.Parse(OsLight ? "#FF5C5C5C" : "#FFC5C5C5") } } } } },
            "Widgets", ToggleOsWidgets, double.NaN, 40);
        widgets.Margin = new Thickness(8, 0, 0, 0); widgets.HorizontalAlignment = HorizontalAlignment.Left; widgets.Padding = new Thickness(8, 0);
        var halt = HaltCompact();
        var tray = OsFlat("os-toggle-quick", StatusGlyphs(fg), "Schnelleinstellungen", ToggleOsQuick, double.NaN, 40);
        var clockBox = OsFlat("os-toggle-clock", new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = {
            Fg(OsClock("os-clock", d => d.ToString("HH:mm", OsDe), 12), fg), Fg(OsClock("os-date", d => d.ToString("dd.MM.yyyy", OsDe), 12), fg) } }, "Datum, Uhrzeit und Mitteilungen", ToggleOsCal, double.NaN, 40);
        var bell = OsFlat("os-bell", new Grid { Children = { Ico(Mdi.Bell, 16, fg), new Border { Background = Accent, CornerRadius = new CornerRadius(7), MinWidth = 12, Height = 12, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -4, -6, 0), Child = new Viewbox { Child = OsBadge() } } } }, "Freigaben", () => Show("approvals"), 36, 40);
        // T-0816c (D12): Chevron „Ausgeblendete Symbole“ (dort liegen jetzt die Online-Dienste) und ganz rechts „Desktop anzeigen“;
        // der Not-Stopp bleibt als einziges Zusatzsymbol sichtbar
        var trayMore = OsFlat("os-tray-more", Ico(Mdi.ChevronUp, 16, fg), "Ausgeblendete Symbole anzeigen", () => { }, 32, 40);
        trayMore.Padding = new Thickness(0); trayMore.Flyout = TrayMoreFlyout();
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0),
            Children = { halt, trayMore, tray, clockBox, bell, ShowDesktopSliver() } };
        // T-0816 (D1): drei Spalten (Widgets | Mitte | Infobereich) – die Mitte bleibt auf die Bildschirmmitte zentriert und überdeckt nie den Infobereich; deckend wie das Original
        Grid.SetColumn(widgets, 0); Grid.SetColumn(center, 1); Grid.SetColumn(right, 2);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,*"), Children = { widgets, center, right } };
        var bar = new Border { Name = "os-taskbar", Height = 48, VerticalAlignment = VerticalAlignment.Bottom, ZIndex = 40,
            Background = Brush.Parse(OsLight ? "#FFF3F3F3" : "#FF1C1C1C"), BorderBrush = Brush.Parse(OsLight ? "#14000000" : "#1AFFFFFF"), BorderThickness = new Thickness(0, 1, 0, 0),
            Child = grid };
        _osFit = () =>
        {
            if (bar.Bounds.Width <= 0 || !bar.IsAttachedToVisualTree()) return;
            widgets.Measure(Size.Infinity); right.Measure(Size.Infinity);
            var side = Math.Max(widgets.DesiredSize.Width + widgets.Margin.Left + widgets.Margin.Right, right.DesiredSize.Width + right.Margin.Left + right.Margin.Right);
            // Gegenprüfung S3: zuerst wandern Programme ohne Fenster in „•••“, dann laufende; das Fenster, das vorne liegt, bleibt sichtbar (wie Windows 11)
            var idle = apps.Children.Where(c => !_osAppMarks.Any(kv => kv.Value.IsVisible && ReferenceEquals(c, kv.Value.Parent?.Parent))).Reverse();
            var busy = apps.Children.Where(c => _osAppMarks.Any(kv => kv.Value.IsVisible && ReferenceEquals(c, kv.Value.Parent?.Parent)) && !ReferenceEquals(c, _osActive)).Reverse();
            static bool Pin(Control c) => c.Name?.StartsWith("os-pin-", StringComparison.Ordinal) == true; // T-0828c: Angeheftete ohne Fenster wandern als Erste
            var running = _osRunning.Children.Where(c => !Pin(c) && !ReferenceEquals(c, _osActive)).Reverse();
            FitRow(center, [.. _osRunning.Children.Where(Pin).Reverse(), .. idle, .. running, .. busy], more, bar.Bounds.Width - 2 * side - 8, _osOverflow, [apps, _osRunning], [.. apps.Children, .. _osRunning.Children]);
        };
        bar.SizeChanged += (_, _) => _osFit();
        Grid.SetRowSpan(bar, 2);
        return bar;
    }

    static T Fg<T>(T t, IBrush b) where T : TextBlock { t.Foreground = b; return t; }
    TextBlock OsBadge() { var t = new TextBlock { FontSize = Schrift.Leiste, Foreground = Brushes.White, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center }; _osClockUpdates["os-badge"] = () => { t.Text = _core.Approvals.Pending().Count is var n && n > 0 ? n.ToString(OsDe) : ""; }; return t; }

    /// <summary>Not-Stopp als kleines Symbol in Taskleiste/Menüleiste – gleiche Funktion wie der große Knopf.</summary>
    Button HaltCompact()
    {
        var dot = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(8) };
        void Mark() { var on = _core.Approvals.Halted; dot.Background = Brush.Parse(on ? "#15803D" : "#DC2626"); dot.Child = Ico(on ? PlayIcon : StopIcon, 9, Brushes.White); }
        Mark(); _core.Approvals.HaltChanged += () => _ui.Post(Mark);
        var b = OsFlat("os-halt", dot, "Not-Stopp: alle Automationen sofort anhalten (Pause-Taste)", async () => { if (_core.Approvals.Halted) ResumeAll(); else await HaltAll("Not-Stopp (Leiste)"); }, 34, _style == "mac" ? 22 : _style == "linux" ? 28 : 40);
        return b;
    }

    // ---------- macOS ----------
    private Control MacMenuBar()
    {
        var fg = Brush.Parse(OsLight ? "#E6000000" : "#FFFFFFFF");
        MenuItem Mi(string header, Action a, string? gesture = null) { var m = new MenuItem { Header = header, InputGesture = gesture is null ? null : KeyGesture.Parse(gesture) }; m.Click += (_, _) => a(); return m; }
        Button Menu(string name, Control content, params MenuItem[] items)
        {
            var b = OsFlat("os-menu-" + name, content, name, () => { }, double.NaN, 22, 5); b.Padding = new Thickness(9, 0);
            var flyout = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedLeft };
            foreach (var i in items) flyout.Items.Add(i);
            b.Flyout = flyout; return b;
        }
        TextBlock T(string s, FontWeight w = FontWeight.Normal) => new() { Text = s, FontSize = Schrift.Text, FontWeight = w, Foreground = fg, VerticalAlignment = VerticalAlignment.Center };
        _osAppTitle = T("Trendo OS", FontWeight.Bold);
        _macMenuHost = new StackPanel { Name = "os-menu-host", Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var left = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Children = {
            Menu("logo", Logo(15, tile: false), Mi("Über Trendo OS", () => Show("system")), Mi("Systemeinstellungen …", () => Show("settings"), "Ctrl+OemComma"), Mi("Programme hinzufügen …", () => OpenAddHub()), Mi("Freigaben …", () => Show("approvals")), Mi("Not-Stopp", () => _ = HaltAll("Not-Stopp (Menü)"))),
            Menu("app", _osAppTitle, Mi("Studios", () => Show("studios")), Mi("Projekte", () => Show("projects")), Mi("Command Center", () => Show("ki"))),
            _macMenuHost! } };
        _macDefaultMenus.Clear();
        _macDefaultMenus.AddRange([
            Menu("ablage", T("Ablage"), Mi("Neues Projekt", () => Show("projects")), Mi("Neues Finder-Fenster", () => Show("dateien")), Mi("Fenster schließen", () => { if (Windows.Active is { } w) CloseWindow(w.Id); })),
            Menu("bearbeiten", T("Bearbeiten"), Mi("Dateiaktion widerrufen", () => FilesUndo()), Mi("Dateiaktion wiederholen", FilesRedo), Mi("Suchen …", () => ToggleOsLauncher("spotlight"))), // T-0754
            Menu("darstellung", T("Darstellung"), Mi("Mitteilungen und Widgets", ToggleOsWidgets), Mi("Launchpad", () => ToggleOsLauncher("start")), Mi("Aussehen …", () => Show("settings"))),
            Menu("gehezu", T("Gehe zu"), [.. SideNav.Select(n => Mi(n.Label, () => Show(n.Key))), Mi("Dateien", () => Show("dateien"))]),
            Menu("fenster", T("Fenster"), Mi("Minimieren", () => { if (Windows.Active is { } w) { Windows.Minimize(w.Id); AfterWindowChange(); } }), Mi("Zoomen", () => { if (Windows.Active is { } w) { Windows.ToggleMaximize(w.Id); AfterWindowChange(); } })),
            Menu("hilfe", T("Hilfe"), Mi("Trendo KI fragen", () => Show("ki")), Mi("Hilfe zu Trendo", () => Show("hilfe")))]);
        RefreshMacMenus();
        var spot = OsFlat("os-toggle-spotlight", Ico(Mdi.Magnify, 14, fg), "Spotlight – suchen und Trendo KI fragen", () => ToggleOsLauncher("spotlight"), 30, 22, 5);
        var cc = OsFlat("os-toggle-quick", Ico("M7 6 A4 4 0 1 1 7 14 A4 4 0 1 1 7 6 M17 6 A4 4 0 1 1 17 14 A4 4 0 1 1 17 6 M4 16 H20 V20 H4 Z", 14, fg), "Kontrollzentrum", ToggleOsQuick, 30, 22, 5);
        var clock = OsFlat("os-toggle-clock", Fg(OsClock("os-clock", d => d.ToString("ddd d. MMM  HH:mm", OsDe), 13), fg), "Mitteilungszentrale", ToggleOsWidgets, double.NaN, 22, 5);
        var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0),
            // T-0816c (D12): wie macOS keine eigene Glocke – Freigaben stehen in der Mitteilungszentrale (Uhr) und im Logo-Menü; Not-Stopp bleibt
            Children = { HaltCompact(), OsFlat("os-tray", StatusGlyphs(fg, 14), "Kontrollzentrum", ToggleOsQuick, double.NaN, 22, 5), spot, cc, clock } };
        var bar = new Border { Name = "os-menubar", Height = 24, VerticalAlignment = VerticalAlignment.Top, ZIndex = 40, Background = Brush.Parse(OsLight ? "#B8F6F6F6" : "#B81E1E1E"),
            Child = new Grid { Children = { left, right } } };
        Grid.SetRowSpan(bar, 2);
        return bar;
    }

    private Control MacDock()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Bottom };
        var lp = new Border { Width = 50, Height = 50, CornerRadius = new CornerRadius(11), Background = OsGrad("#F4F4F6", "#B9BCC4"), Child = Ico(Mdi.ViewGrid, 28, OsGrad("#FF6B6B", "#4D7CFE")) };
        var launch = OsFlat("os-toggle-start", lp, "Launchpad", () => ToggleOsLauncher("start"), 54, 54, 12); launch.Padding = new Thickness(0);
        row.Children.Add(launch);
        foreach (var a in _dockApps) row.Children.Add(Dot(OsAppButton(a, 54, 50, 12, true), false));
        row.Children.Add(Sep()); row.Children.Add(_osRunning); row.Children.Add(Sep());
        var trash = OsFlat("os-trash", new Border { Width = 50, Height = 50, CornerRadius = new CornerRadius(11), Background = OsGrad("#ECEFF1", "#90A4AE"), Child = Ico(Mdi.Delete, 28, Brush.Parse("#455A64")) },
            "Papierkorb", () => { if (_dockButtons.TryGetValue("trash", out var t)) t.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); }, 54, 54, 12);
        trash.Padding = new Thickness(0); row.Children.Add(trash);
        // T-0816 (D1): wie macOS – passt das Dock nicht mehr in die Breite, werden alle Symbole gleichmäßig kleiner
        var shrink = new LayoutTransformControl { Name = "os-dock-scale", Child = row };
        var dock = new Border { Name = "os-dock", ZIndex = 40, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 4), Padding = new Thickness(5, 4, 5, 6),
            CornerRadius = new CornerRadius(18), Background = Brush.Parse(OsLight ? "#8CF6F6F6" : "#8C2A2A2C"), BorderBrush = Brush.Parse(OsLight ? "#66FFFFFF" : "#33FFFFFF"), BorderThickness = new Thickness(1),
            BoxShadow = BoxShadows.Parse("0 10 30 0 #59000000"), Child = shrink };
        _osFit = () =>
        {
            if (dock.Parent is not Control host || host.Bounds.Width <= 0) return;
            row.Measure(Size.Infinity);
            var need = row.DesiredSize.Width + dock.Padding.Left + dock.Padding.Right + 2 + 24;
            var k = Math.Clamp(host.Bounds.Width / need, 0.5, 1);
            if (Math.Abs((shrink.LayoutTransform is ScaleTransform st ? st.ScaleX : 1) - k) > 0.005) shrink.LayoutTransform = k >= 0.999 ? null : new ScaleTransform(k, k);
            row.InvalidateMeasure();
        };
        // Gegenprüfung S7: beim Einhängen anmelden, beim Aushängen abmelden – kein weiterer Handler bei jedem Neuaufbau
        Control? sizeHost = null;
        void HostSized(object? s, SizeChangedEventArgs e) { OsFitCallsForTests++; _osFit?.Invoke(); }
        dock.AttachedToVisualTree += (_, _) => { if (sizeHost is not null) sizeHost.SizeChanged -= HostSized; sizeHost = dock.Parent as Control; if (sizeHost is not null) sizeHost.SizeChanged += HostSized; };
        dock.DetachedFromVisualTree += (_, _) => { if (sizeHost is not null) sizeHost.SizeChanged -= HostSized; sizeHost = null; };
        Grid.SetRowSpan(dock, 2);
        return dock;
        Control Sep() => new Border { Width = 1, Height = 46, Margin = new Thickness(5, 0), VerticalAlignment = VerticalAlignment.Center, Background = Brush.Parse(OsLight ? "#33000000" : "#40FFFFFF") };
    }

    /// <summary>Kleiner Punkt unter dem Dock-Symbol, wenn das Programm läuft (wie im Mac-Dock).</summary>
    /// <summary>T-0816 (D1): die Hülle folgt der Sichtbarkeit des Knopfs – ein nicht installiertes Programm hinterlässt keine Lücke.</summary>
    static Control Dot(Control c, bool running)
    {
        var hull = new StackPanel { Spacing = 1, Children = { c, new Border { Width = 4, Height = 4, CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Center, Background = running ? Text : Brushes.Transparent } } };
        hull.Bind(IsVisibleProperty, c.GetObservable(IsVisibleProperty));
        return hull;
    }

    // ---------- Linux (GNOME) ----------
    private Control GnomeTopBar()
    {
        var fg = Brushes.White;
        var pill = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, VerticalAlignment = VerticalAlignment.Center, Children = {
            new Border { Width = 32, Height = 8, CornerRadius = new CornerRadius(4), Background = fg },
            new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = Brush.Parse("#99FFFFFF") } } };
        var act = OsFlat("os-toggle-activities", pill, "Aktivitäten – Übersicht, Programme und Suche", () => ToggleOsLauncher("start"), double.NaN, 24, 12);
        act.Padding = new Thickness(10, 0); act.Margin = new Thickness(6, 0, 0, 0); act.HorizontalAlignment = HorizontalAlignment.Left;
        // T-0816c (D12): Uhr mit Datum wie GNOME („Sa. 6. Dez. 14:30“); ein Punkt zeigt offene Mitteilungen und Freigaben – sie stehen im Uhr-Menü
        var noteDot = new Border { Name = "os-clock-dot", Width = 6, Height = 6, CornerRadius = new CornerRadius(3), Background = fg, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
        // T-0816c2 (K1): sofort bei neuer Mitteilung, weg nach dem Öffnen des Uhrmenüs (gelesen); ein Neuaufbau ersetzt den alten Eintrag
        _osClockUpdates["os-clock-dot"] = () => noteDot.IsVisible = OsNoteDotShown();
        noteDot.IsVisible = OsNoteDotShown();
        var clock = OsFlat("os-toggle-clock", new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = {
            Fg(OsClock("os-clock", d => d.ToString("ddd", OsDe).TrimEnd('.') + ". " + d.ToString("d. MMM", OsDe) + "  " + d.ToString("HH:mm", OsDe), 14, FontWeight.Bold, TextAlignment.Center), fg), noteDot } },
            "Kalender und Mitteilungen", ToggleOsWidgets, double.NaN, 24, 12);
        clock.Padding = new Thickness(10, 0); clock.HorizontalAlignment = HorizontalAlignment.Center;
        var status = OsFlat("os-toggle-quick", StatusGlyphs(fg, 14), "Schnelleinstellungen", ToggleOsQuick, double.NaN, 24, 12);
        status.Padding = new Thickness(8, 0);
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0),
            // T-0816c (D12): wie GNOME nur das Systemmenü (dort: Einstellungen) – Mitteilungen im Uhr-Menü; Not-Stopp bleibt als einziges Zusatzsymbol
            Children = { HaltCompact(), status } };
        var bar = new Border { Name = "os-topbar", Height = 32, VerticalAlignment = VerticalAlignment.Top, ZIndex = 40, Background = Brushes.Black, Child = new Grid { Children = { act, clock, right } } };
        Grid.SetRowSpan(bar, 2);
        return bar;
    }

    // ---------- T-0816 (D1): Überlauf der Taskleiste ----------
    Action? _osFit;
    readonly List<Control> _osOverflow = [];
    readonly Dictionary<string, Border> _osAppMarks = [];
    /// <summary>Tests (Gegenprüfung S7): wie oft sich das Mac-Dock seit dem Start eingepasst hat.</summary>
    internal int OsFitCallsForTests { get; private set; }
    Control? _osActive;
    /// <summary>Symbole, die gerade im Überlaufmenü stehen (Name), für Tests.</summary>
    public IReadOnlyList<string> OsOverflowNames => [.. _osOverflow.Select(c => c.Name ?? "")];

    /// <summary>Zeigt so viele Einträge der Reihe, wie in <paramref name="avail"/> passen; der Rest (von hinten) kommt in die Liste hinter <paramref name="more"/>.</summary>
    /// <param name="hideOrder">Reihenfolge, in der Einträge in „•••“ wandern (erster zuerst).</param>
    /// <param name="barOrder">Reihenfolge in der Leiste – so stehen sie auch in der Liste.</param>
    static void FitRow(Control row, IReadOnlyList<Control> hideOrder, Control more, double avail, List<Control> hidden, IReadOnlyList<Panel> groups, IReadOnlyList<Control> barOrder)
    {
        foreach (var c in hidden) c.IsVisible = true;
        hidden.Clear();
        void Groups() { foreach (var g in groups) g.IsVisible = g.Children.Count == 0 || g.Children.Any(c => c.IsVisible); }
        Groups();
        more.IsVisible = false;
        if (avail <= 0) return;
        // frisch messen: ein ausgeblendeter Eintrag soll sofort aus der Breite fallen (sonst wanderte alles in „Weitere“, obwohl Platz war)
        double Need() { foreach (var g in groups) g.InvalidateMeasure(); row.InvalidateMeasure(); row.Measure(Size.Infinity); return row.DesiredSize.Width; }
        if (Need() > avail)
        {
            more.IsVisible = true;
            foreach (var c in hideOrder.Where(c => c.IsVisible).ToList())
            {
                if (Need() <= avail) break;
                c.IsVisible = false; hidden.Add(c); Groups();
            }
            hidden.Sort((a, b) => barOrder.ToList().IndexOf(a).CompareTo(barOrder.ToList().IndexOf(b)));
        }
        row.InvalidateMeasure();
    }

    /// <summary>Liste der ausgelagerten Einträge – jeder Eintrag ruft genau die Funktion seines Symbols auf.</summary>
    static MenuFlyout OverflowFlyout(List<Control> hidden)
    {
        var flyout = new MenuFlyout { Placement = PlacementMode.Top };
        flyout.Opening += (_, _) =>
        {
            flyout.Items.Clear();
            foreach (var b in hidden.OfType<Button>())
            {
                var label = Avalonia.Automation.AutomationProperties.GetName(b) is { Length: > 0 } n ? n : ToolTip.GetTip(b) as string ?? b.Name ?? "";
                flyout.Items.Add(OverflowItem("os-more", b, label)); // Gegenprüfung S1: Kontextmenü (Lösen, Fenster schließen) wandert mit
            }
        };
        return flyout;
    }

    // ---------- Laufende Fenster in Taskleiste/Dock ----------
    private void RenderOsRunning()
    {
        if (!OsStyle) return;
        _osRunning.Children.Clear();
        if (_style == "linux") return; // GNOME zeigt laufende Programme in der Übersicht
        var active = Windows.Active?.Id;
        _osActive = null;
        foreach (var (_, m) in _osAppMarks) { m.IsVisible = false; if (m.Parent?.Parent is Button ob) ob.ContextMenu = null; }
        var mergedOs = new HashSet<string>(StringComparer.Ordinal);
        // T-0828c: angeheftete Studios stehen wie im Original in Taskleiste und Dock (bisher nur im Trendo-Stil sichtbar); ein offenes erscheint nur als Fenster
        foreach (var (pid, pname) in OsPins())
        {
            var b = _style == "windows" ? OsFlat("os-pin-" + pid, IconFor(pid, 22) ?? Ico(Mdi.Apps, 22, Text), pname + " – angeheftet", () => _ = ActivateOrOpenStudio(pid, pname), 40, 40)
                : OsFlat("os-pin-" + pid, new Border { Width = 50, Height = 50, CornerRadius = new CornerRadius(11), Background = TileBg, Child = IconFor(pid, 30) ?? Ico(Mdi.Apps, 30, Text) }, pname + " – im Dock", () => _ = ActivateOrOpenStudio(pid, pname), 54, 54, 12);
            b.Padding = new Thickness(0); b.ContextMenu = PinMenu(pid, null);
            _osRunning.Children.Add(_style == "windows" ? b : Dot(b, false));
        }
        foreach (var w in Windows.TaskOrder)
        {
            var id = w.Id; var on = id == active && !w.Minimized;
            if (_style == "windows" && FixedAppOf(w) is { } app && _osAppMarks.TryGetValue(app, out var am) && am.Parent?.Parent is Button ob2 && (ob2.IsVisible || _osOverflow.Contains(ob2)) && mergedOs.Add(app)) // je festes Programm ein Fenster im Knopf, weitere als eigene Einträge
            {
                am.IsVisible = true; am.Width = on ? 16 : 6; am.Background = on ? Accent : Brush.Parse(OsLight ? "#FF8A8A8A" : "#FF9D9D9D");
                ob2.ContextMenu = PinMenu(null, id);
                if (on) { _osActive = ob2; ob2.Background = Brush.Parse(OsLight ? "#B3FFFFFF" : "#0FFFFFFF"); } else ob2.Background = Brushes.Transparent;
                continue;
            }
            var iconId = _windowStudio.TryGetValue(w.Id, out var sid) ? sid : ModuleOf(w.Page);
            Control? Own(double s) => w.Page == "dateien" ? FolderIcon(s) : IconFor(iconId, s);
            if (_style == "windows")
            {
                var ic = Own(22) ?? Ico(Mdi.Apps, 22, Text);
                var mark = new Border { Height = 3, Width = on ? 16 : 6, CornerRadius = new CornerRadius(1.5), Background = on ? Accent : Brush.Parse(OsLight ? "#FF8A8A8A" : "#FF9D9D9D"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 1) };
                var b = OsFlat("os-task-" + id, new Grid { Width = 40, Height = 40, Children = { new Border { Child = ic, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, mark } }, w.Title, () => TaskbarClick(id), 40, 40);
                b.Padding = new Thickness(0); if (on) { b.Background = Brush.Parse(OsLight ? "#B3FFFFFF" : "#0FFFFFFF"); _osActive = b; }
                b.ContextMenu = PinMenu(_windowStudio.GetValueOrDefault(id), id); // wie in der Trendo-Leiste: anheften/lösen, Fenster schließen
                _osRunning.Children.Add(b);
            }
            else
            {
                var face = new Border { Width = 50, Height = 50, CornerRadius = new CornerRadius(11), Background = TileBg, Child = Own(30) ?? Ico(Mdi.Apps, 30, Text) };
                var b = OsFlat("os-task-" + id, face, w.Title, () => TaskbarClick(id), 54, 54, 12); b.Padding = new Thickness(0);
                _osRunning.Children.Add(Dot(b, true));
            }
        }
        if (_osAppTitle is not null) _osAppTitle.Text = Windows.Active is { Minimized: false } aw ? (aw.Page == "dateien" ? "Finder" : aw.Title) : "Trendo OS";
        RefreshMacMenus();
        _osFit?.Invoke();
    }

    /// <summary>Angeheftete Studios ohne offenes Fenster (Kennung, Name).</summary>
    List<(string Id, string Name)> OsPins() => [.. _settings.PinnedStudios.Distinct(StringComparer.OrdinalIgnoreCase).Where(p => StudioCatalog.For(p) is not null
        && !Windows.TaskOrder.Any(w => string.Equals(_windowStudio.GetValueOrDefault(w.Id), p, StringComparison.OrdinalIgnoreCase))).Select(p => (p, StudioCatalog.NameOf(p, p)))];

    // ---------- Startmenü (Windows), Launchpad/Spotlight (Mac), Übersicht (GNOME) ----------
    public void ToggleOsLauncher(string mode) { if (OsLauncherOpen && _osMode == mode) CloseOsLauncher(); else OpenOsLauncher(mode); }
    public void ToggleOsWidgets() { var on = !_osWidgets.IsVisible; CloseOsPanels(); _osWidgets.IsVisible = on; if (on) { _osNotesHost.Content = OsNotesView(); HideToasts(); MarkOsNotesRead(); } }
    void CloseOsPanels() { CloseOsLauncher(); _osWidgets.IsVisible = false; _osCal.IsVisible = false; _osQuick.IsVisible = false; }
    /// <summary>Beim Öffnen der Mitteilungen verschwinden die aufgepoppten Hinweise – sie stehen ja in der Liste (wie im System).</summary>
    void HideToasts() => _toastHost.Children.Clear();

    /// <summary>Windows: Klick auf die Uhr – Benachrichtigungen und Kalender rechts über der Taskleiste.</summary>
    public void ToggleOsCal()
    {
        if (_style != "windows") { ToggleOsWidgets(); return; }
        var on = !_osCal.IsVisible; CloseOsPanels(); if (!on) return; HideToasts(); MarkOsNotesRead();
        _osCal.Child = new StackPanel { Spacing = 12, Children = { OsCard(OsNotesView(), 8), OsCard(new StackPanel { Spacing = 8, Children = {
            new TextBlock { Text = DateTime.Now.ToString("dddd, d. MMMM", OsDe), FontWeight = FontWeight.SemiBold, Foreground = Text, FontSize = Schrift.Zwischentitel }, OsCalendar() } }, 8) } };
        _osCal.Width = 360; _osCal.HorizontalAlignment = HorizontalAlignment.Right; _osCal.VerticalAlignment = VerticalAlignment.Bottom; _osCal.Margin = new Thickness(0, 0, 12, 60);
        _osCal.IsVisible = true;
    }

    /// <summary>Schnelleinstellungen (Windows), Kontrollzentrum (Mac), Systemmenü (GNOME): Kacheln für Trendo-Funktionen, Regler, Einstellungen, Ein/Aus.
    /// Systemeinstellungen von Windows/macOS/Linux ändert Trendo nicht – die Kacheln schalten Trendo-eigene Dinge.</summary>
    public void ToggleOsQuick()
    {
        var on = !_osQuick.IsVisible; CloseOsPanels(); if (!on) return;
        var light = OsLight;
        Control Tile(string name, string icon, string label, string sub, bool active, Action a)
        {
            var round = _style == "linux";
            var ic = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = active ? Accent : Brush.Parse(light ? "#14000000" : "#26FFFFFF"), Child = Ico(icon, 15, active ? OnAccent : Text) };
            var b = new Button { Name = name, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 8), BorderThickness = new Thickness(0),
                CornerRadius = new CornerRadius(round ? 24 : _style == "mac" ? 14 : 6), Margin = new Thickness(0, 0, 8, 8),
                Background = round && active ? Accent : Brush.Parse(light ? "#0F000000" : "#14FFFFFF"),
                Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { round ? Ico(icon, 16, active ? Brushes.White : Text) : ic,
                    new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = label, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, Foreground = round && active ? Brushes.White : Text },
                        new TextBlock { Text = sub, FontSize = Schrift.Hilfe, Foreground = round && active ? Brush.Parse("#DDFFFFFF") : Muted, IsVisible = sub.Length > 0 } } } } } };
            b.Click += (_, _) => a(); return b;
        }
        var tiles = new UniformGrid { Columns = _style == "windows" ? 3 : 2 };
        tiles.Children.Add(Tile("os-q-net", Mdi.Wifi, _style == "mac" ? "WLAN" : "Netzwerk", _core.Offline ? "Offline" : "Verbunden", !_core.Offline, () => { CloseOsPanels(); Show("verbindungen"); }));
        tiles.Children.Add(Tile("os-q-dnd", Mdi.Bell, "Nicht stören", OsDnd ? "An" : "Aus", OsDnd, () => { OsDnd = !OsDnd; _osQuick.IsVisible = false; ToggleOsQuick(); }));
        tiles.Children.Add(Tile("os-q-dark", "M12 3 A9 9 0 1 0 21 12 A7 7 0 0 1 12 3 Z", _style == "mac" ? "Dunkelmodus" : "Dunkler Stil", _theme == "hell" ? "Aus" : "An", _theme != "hell", () => Umbau(CurrentView.Length > 0 ? CurrentView : "start", () => { _settings.Theme = _theme == "hell" ? "dunkel" : "hell"; SaveSettings(); })));
        tiles.Children.Add(Tile("os-q-halt", StopIcon, "Not-Stopp", _core.Approvals.Halted ? "Angehalten" : "Bereit", _core.Approvals.Halted, async () => { if (_core.Approvals.Halted) ResumeAll(); else await HaltAll("Schnelleinstellungen"); _osQuick.IsVisible = false; ToggleOsQuick(); }));
        tiles.Children.Add(Tile("os-q-devices", Mdi.Monitor, "Geräte", "Handy, Raspberry Pi", false, () => { CloseOsPanels(); Show("geraete"); }));
        tiles.Children.Add(Tile("os-q-cloud", Mdi.CloudOutline, "Online-Dienste", "Schlüssel", false, () => { CloseOsPanels(); Show("keys"); }));
        var scale = new Slider { Name = "os-q-scale", Minimum = 80, Maximum = 150, Value = UserSettings.ClampScale(_settings.UiScale) * 100, Margin = new Thickness(8, 0) };
        scale.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) { _settings.UiScale = Math.Round(scale.Value / 100, 2); SaveSettings(); Rescale?.Invoke(); } };
        var scaleRow = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Margin = new Thickness(0, 4, 0, 8), Children = { new TextBlock { Text = "Größe", Foreground = Text, VerticalAlignment = VerticalAlignment.Center, FontSize = Schrift.Hilfe }, Pos(scale, 1) } };
        var settings = OsFlat("os-q-settings", Ico(Mdi.CogOutline, 16, Text), "Einstellungen", () => { CloseOsPanels(); Show("settings"); }, 36, 36, 18);
        var power = OsFlat("os-q-power", Ico(Mdi.Power, 16, Text), "Ein/Aus", () => { }, 36, 36, 18);
        var pf = new MenuFlyout(); var re = new MenuItem { Header = "Trendo neu starten" }; re.Click += (_, _) => Umbau("start"); var off = new MenuItem { Header = "Trendo beenden" }; off.Click += (_, _) => Close();
        pf.Items.Add(re); pf.Items.Add(off); power.Flyout = pf;
        var bottom = new Grid { Children = { new TextBlock { Text = _core.Offline ? "Offline" : "Online", Foreground = Muted, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center },
            new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right, Children = { settings, power } } } };
        _osQuick.Child = _style == "linux"
            ? new StackPanel { Children = { bottom, scaleRow, tiles } }   // GNOME: Knöpfe oben, Regler, dann die Pillen-Kacheln
            : new StackPanel { Children = { tiles, scaleRow, new Border { BorderBrush = Edge, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 8, 0, 0), Child = bottom } } };
        _osQuick.Padding = new Thickness(16); _osQuick.BoxShadow = CardShadow; _osQuick.BorderBrush = Edge; _osQuick.BorderThickness = new Thickness(1);
        switch (_style)
        {
            case "windows": _osQuick.Width = 360; _osQuick.CornerRadius = new CornerRadius(8); _osQuick.Background = GlassStrong; _osQuick.HorizontalAlignment = HorizontalAlignment.Right; _osQuick.VerticalAlignment = VerticalAlignment.Bottom; _osQuick.Margin = new Thickness(0, 0, 12, 60); break;
            case "mac": _osQuick.Width = 320; _osQuick.CornerRadius = new CornerRadius(18); _osQuick.Background = Brush.Parse(light ? "#E6F2F2F2" : "#D9262626"); _osQuick.HorizontalAlignment = HorizontalAlignment.Right; _osQuick.VerticalAlignment = VerticalAlignment.Top; _osQuick.Margin = new Thickness(0, 30, 10, 0); break;
            default: _osQuick.Width = 380; _osQuick.CornerRadius = new CornerRadius(24); _osQuick.Background = Brush.Parse(light ? "#FFFAFAFB" : "#FF2E2E32"); _osQuick.HorizontalAlignment = HorizontalAlignment.Right; _osQuick.VerticalAlignment = VerticalAlignment.Top; _osQuick.Margin = new Thickness(0, 38, 8, 0); break;
        }
        _osQuick.IsVisible = true;
    }

    Border OsCard(Control c, double radius) => new() { CornerRadius = new CornerRadius(radius), Background = GlassStrong, BorderBrush = Edge, BorderThickness = new Thickness(1), Padding = new Thickness(14), BoxShadow = CardShadow, Child = c, Margin = new Thickness(0, 0, 0, 10) };

    /// <summary>Mitteilungen: offene Freigaben und die letzten Trendo-Hinweise; leer wie im System („Keine neuen Benachrichtigungen“ bzw. „Keine Mitteilungen“).</summary>
    Control OsNotesView()
    {
        var sp = new StackPanel { Name = "os-notes", Spacing = 6 };
        var head = new Grid { Children = { new TextBlock { Text = _style == "windows" ? "Benachrichtigungen" : "Mitteilungen", FontWeight = FontWeight.SemiBold, Foreground = Text, FontSize = Schrift.Zwischentitel } } };
        if (_osNotes.Count > 0)
        {
            var clear = new Button { Name = "os-notes-clear", Content = _style == "windows" ? "Alle löschen" : "Leeren", FontSize = Schrift.Hilfe, Padding = new Thickness(10, 3), HorizontalAlignment = HorizontalAlignment.Right, CornerRadius = new CornerRadius(_style == "linux" ? 12 : 4) };
            clear.Click += (_, _) => { _osNotes.Clear(); _osNotesUnread = false; sp.Children.Clear(); sp.Children.Add(OsNotesView()); RefreshOsClocks(); };
            head.Children.Add(clear);
        }
        sp.Children.Add(head);
        foreach (var a in _core.Approvals.Pending().Take(5))
        {
            var b = new Button { HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 8), CornerRadius = new CornerRadius(_style == "linux" ? 12 : 8), Background = Brush.Parse(OsLight ? "#0F000000" : "#14FFFFFF"), BorderThickness = new Thickness(0),
                Content = new StackPanel { Children = { new TextBlock { Text = "Freigabe nötig", FontSize = Schrift.Hilfe, Foreground = Muted }, new TextBlock { Text = a.Description, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap } } } };
            b.Click += (_, _) => { CloseOsPanels(); Show("approvals"); }; sp.Children.Add(b);
        }
        foreach (var (at, text) in _osNotes.Take(8))
            sp.Children.Add(new Border { Padding = new Thickness(10, 8), CornerRadius = new CornerRadius(_style == "linux" ? 12 : 8), Background = Brush.Parse(OsLight ? "#0F000000" : "#14FFFFFF"),
                Child = new StackPanel { Children = { new TextBlock { Text = "Trendo OS · " + at.ToString("HH:mm", OsDe), FontSize = Schrift.Hilfe, Foreground = Muted }, new TextBlock { Text = text, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap } } } });
        if (sp.Children.Count == 1)
            sp.Children.Add(new StackPanel { Name = "os-notes-empty", Spacing = 6, Margin = new Thickness(0, 16), HorizontalAlignment = HorizontalAlignment.Center, Children = {
                Ico(Mdi.Bell, 28, Muted), new TextBlock { Text = _style == "windows" ? "Keine neuen Benachrichtigungen" : "Keine Mitteilungen", Foreground = Muted, HorizontalAlignment = HorizontalAlignment.Center } } });
        return sp;
    }

    /// <summary>Monatskalender wie im System: Woche beginnt am Montag, heute im Akzentkreis, Tage anderer Monate blass, ‹ › blättern.</summary>
    Control OsCalendar()
    {
        var host = new StackPanel { Name = "os-calendar", Spacing = 6 };
        void Fill()
        {
            host.Children.Clear();
            var m = new DateTime(_osMonth.Year, _osMonth.Month, 1);
            Button Nav(string name, string g, int by) { var b = new Button { Name = name, Content = g, Width = 28, Height = 28, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), CornerRadius = new CornerRadius(14), Foreground = Text, HorizontalContentAlignment = HorizontalAlignment.Center };
                b.Click += (_, _) => { _osMonth = m.AddMonths(by); Fill(); }; return b; }
            host.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = {
                Nav("os-cal-prev", "‹", -1), Pos(new TextBlock { Name = "os-cal-month", Text = m.ToString("MMMM yyyy", OsDe), FontWeight = FontWeight.SemiBold, Foreground = Text, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, 1), Pos(Nav("os-cal-next", "›", 1), 2) } });
            var grid = new UniformGrid { Columns = 7 };
            foreach (var d in new[] { "Mo", "Di", "Mi", "Do", "Fr", "Sa", "So" }) grid.Children.Add(new TextBlock { Text = d, FontSize = Schrift.Hilfe, Foreground = Muted, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2) });
            var start = m.AddDays(-(((int)m.DayOfWeek + 6) % 7));
            for (var i = 0; i < 42; i++)
            {
                var day = start.AddDays(i); var today = day.Date == DateTime.Today; var inMonth = day.Month == m.Month;
                grid.Children.Add(new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), HorizontalAlignment = HorizontalAlignment.Center, Background = today ? Accent : Brushes.Transparent,
                    Child = new TextBlock { Text = day.Day.ToString(OsDe), FontSize = Schrift.Hilfe, Foreground = today ? Brushes.White : inMonth ? Text : Muted, Opacity = inMonth || today ? 1 : 0.55, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontWeight = today ? FontWeight.Bold : FontWeight.Normal } });
            }
            host.Children.Add(grid);
        }
        Fill();
        return host;
    }
    public void CloseOsLauncher() { _osLauncher.IsVisible = false; _osMode = ""; }

    public void OpenOsLauncher(string mode)
    {
        if (!OsStyle) { OpenStartMenu(); return; }
        _osWidgets.IsVisible = false; _osMode = mode; _osViews = null;
        _osSearch.Text = ""; Detach(_osSearch); Detach(_osResults);
        var light = OsLight;
        _osSearch.BorderThickness = new Thickness(0); _osSearch.Background = Brushes.Transparent;
        foreach (var k in new[] { "TextControlBackgroundFocused", "TextControlBackgroundPointerOver", "TextControlBorderBrushFocused", "TextControlBorderBrushPointerOver" }) _osSearch.Resources[k] = Brushes.Transparent; // kein eigener Rahmen im Suchfeld _osSearch.VerticalContentAlignment = VerticalAlignment.Center; _osSearch.Foreground = Text;
        Border SearchBox(double w, double h, double radius, string placeholder, string bg, double font)
        {
            _osSearch.PlaceholderText = placeholder; _osSearch.FontSize = font; _osSearch.Height = h - 2;
            return new Border { Width = w, Height = h, CornerRadius = new CornerRadius(radius), Background = Brush.Parse(bg), BorderBrush = Edge, BorderThickness = new Thickness(1), Padding = new Thickness(10, 0),
                HorizontalAlignment = HorizontalAlignment.Center, Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { new Border { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0), Child = Ico(Mdi.Magnify, font, Muted) }, Pos(_osSearch, 1) } } };
        }
        var grid = new WrapPanel { Name = "os-grid", HorizontalAlignment = HorizontalAlignment.Center };
        switch (_style)
        {
            case "windows":
            {
                var all = new Button { Name = "os-all-apps", Content = "Alle  ›", FontSize = Schrift.Hilfe, Padding = new Thickness(10, 3), CornerRadius = new CornerRadius(4), Background = Brush.Parse(light ? "#B3FFFFFF" : "#0FFFFFFF"), BorderBrush = Edge, BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Right };
                all.Click += (_, _) => { _osSearch.Text = " "; };
                var pinnedHead = new Grid { Margin = new Thickness(28, 18, 28, 6), Children = { new TextBlock { Text = "Angeheftet", FontWeight = FontWeight.SemiBold, FontSize = Schrift.Zwischentitel, Foreground = Text }, all } };
                grid.Width = 600; grid.HorizontalAlignment = HorizontalAlignment.Center;
                FillOsGrid(grid, 96, 32, 18, false);
                var recent = new WrapPanel { Width = 600, HorizontalAlignment = HorizontalAlignment.Center };
                foreach (var k in _settings.RecentPages.Take(6))
                {
                    var kk = k; var b = OsTile("os-recent-" + k, IconFor(ModuleOf(k), 28) ?? Ico(Mdi.FileDocumentOutline, 28, Accent), PageTitle(k), () => { CloseOsLauncher(); Show(kk); }, 290, 50, true);
                    recent.Children.Add(b);
                }
                if (recent.Children.Count == 0) recent.Children.Add(new TextBlock { Text = "Hier erscheint, was du zuletzt geöffnet hast.", Foreground = Muted, FontSize = Schrift.Hilfe, Margin = new Thickness(8) });
                var body = new StackPanel { Children = { pinnedHead, grid, new TextBlock { Text = "Empfohlen", FontWeight = FontWeight.SemiBold, FontSize = Schrift.Zwischentitel, Foreground = Text, Margin = new Thickness(28, 14, 0, 6) }, recent } };
                var user = OsFlat("os-user", new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = {
                    new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Background = Accent, Child = AvatarFace(_settings.Name, Schrift.Text, 20) }, // T-0816b2 (N5): ohne Namen das Konto-Symbol
                    new TextBlock { Name = "os-profile-name", Text = ProfileName /* T-0816b (D7): derselbe Name wie im Trendo-Startmenü */, Foreground = Text, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center } } }, "Konto und Einstellungen", () => { CloseOsLauncher(); Show("settings"); }, double.NaN, 40);
                user.HorizontalAlignment = HorizontalAlignment.Left; user.Padding = new Thickness(10, 0);
                var power = OsFlat("os-power", Ico(Mdi.Power, 16, Text), "Ein/Aus", () => { }, 40, 40);
                var pf = new MenuFlyout(); var re = new MenuItem { Header = "Trendo neu starten" }; re.Click += (_, _) => Umbau("start"); var off = new MenuItem { Header = "Trendo beenden" }; off.Click += (_, _) => Close();
                pf.Items.Add(re); pf.Items.Add(off); power.Flyout = pf; power.HorizontalAlignment = HorizontalAlignment.Right;
                var foot = new Border { Height = 64, Background = Brush.Parse(light ? "#FFEEEEEE" : "#FF1F1F1F"), BorderBrush = Edge, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(40, 0), CornerRadius = new CornerRadius(0, 0, 8, 8),
                    Child = new Grid { Children = { user, power } } };
                var top = SearchBox(580, 36, 18, "Nach Apps, Einstellungen und Dokumenten suchen", light ? "#FFFFFFFF" : "#FF1F1F1F", 13);
                top.Margin = new Thickness(0, 28, 0, 0);
                var content = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
                var results = new ScrollViewer { Content = _osResults, Margin = new Thickness(28, 12, 28, 0) };
                var main = new ScrollViewer { Content = body };
                _osViews = (main, results);
                Grid.SetRow(results, 1); Grid.SetRow(main, 1);
                content.Children.Add(top); content.Children.Add(main); content.Children.Add(results);
                _osLauncher.Child = new DockPanel { Children = { Bottom(foot), content } };
                _osLauncher.Width = 650; _osLauncher.Height = 700; _osLauncher.CornerRadius = new CornerRadius(8); _osLauncher.Padding = new Thickness(0);
                _osLauncher.Background = Brush.Parse(light ? "#FFF3F3F3" : "#FF2C2C2C" /* T-0816b2 (M1): deckend, kein Desktop-Text scheint durch */); _osLauncher.BorderBrush = Brush.Parse(light ? "#1A000000" : "#33757575"); _osLauncher.BorderThickness = new Thickness(1);
                _osLauncher.BoxShadow = BoxShadows.Parse("0 32 64 0 #47000000"); _osLauncher.HorizontalAlignment = HorizontalAlignment.Center; _osLauncher.VerticalAlignment = VerticalAlignment.Bottom;
                _osLauncher.Margin = new Thickness(0, 0, 0, 60);
                break;
            }
            case "mac" when mode == "spotlight":
            {
                var box = SearchBox(680, 52, 14, "Spotlight-Suche", "#00000000", 22); box.BorderThickness = new Thickness(0);
                _osLauncher.Child = new StackPanel { Children = { box, new ScrollViewer { Content = _osResults, MaxHeight = 420, Margin = new Thickness(6, 0, 6, 6) } } };
                _osLauncher.Width = 680; _osLauncher.Height = double.NaN; _osLauncher.CornerRadius = new CornerRadius(26); _osLauncher.Padding = new Thickness(0);
                _osLauncher.Background = Brush.Parse(light ? "#EBF6F6F6" : "#EB2A2A2A"); _osLauncher.BorderBrush = Brush.Parse(light ? "#26000000" : "#26FFFFFF"); _osLauncher.BorderThickness = new Thickness(1);
                _osLauncher.BoxShadow = BoxShadows.Parse("0 20 60 0 #66000000"); _osLauncher.HorizontalAlignment = HorizontalAlignment.Center; _osLauncher.VerticalAlignment = VerticalAlignment.Top;
                _osLauncher.Margin = new Thickness(0, 180, 0, 0);
                break;
            }
            case "mac": // Launchpad: Vollbild, abgedunkelt, Suchfeld oben, Raster mit großen Symbolen
            {
                var box = SearchBox(240, 28, 7, "Suchen", "#33FFFFFF", 13); box.Margin = new Thickness(0, 40, 0, 40); box.BorderThickness = new Thickness(0);
                _osSearch.Foreground = Brushes.White;
                grid.Width = 7 * 150; FillOsGrid(grid, 150, 72, 400, true, Brushes.White);
                var results = new ScrollViewer { Content = _osResults, Width = 680, HorizontalAlignment = HorizontalAlignment.Center };
                var main = new ScrollViewer { Content = grid };
                _osViews = (main, results);
                _osLauncher.Child = new DockPanel { Children = { Top(box), new Grid { Children = { main, results } } } };
                FullScreen("#B3101014");
                break;
            }
            default: // GNOME-Übersicht: Suche oben, Programmraster, Dash unten
            {
                var box = SearchBox(320, 36, 18, "Zum Suchen tippen", "#26FFFFFF", 14); box.Margin = new Thickness(0, 24, 0, 24); box.BorderThickness = new Thickness(0);
                _osSearch.Foreground = Brushes.White;
                grid.Width = 6 * 160; FillOsGrid(grid, 160, 72, 400, true, Brushes.White);
                var dashRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
                foreach (var a in _dockApps.Take(9)) dashRow.Children.Add(OsAppButton(a, 60, 48, 12, true));
                foreach (var (pid, pname) in OsPins()) // T-0828c: angeheftete Studios in der Dash wie bei GNOME
                {
                    var pb = OsFlat("os-pin-" + pid, new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(11), Background = Brush.Parse("#FF36363A"), Child = IconFor(pid, 28) ?? Ico(Mdi.Apps, 28, Brushes.White) }, pname + " – angeheftet", () => { CloseOsLauncher(); _ = ActivateOrOpenStudio(pid, pname); }, 60, 60, 12);
                    pb.ContextMenu = PinMenu(pid, null); dashRow.Children.Add(pb);
                }
                foreach (var w in Windows.TaskOrder) { var id = w.Id; var ic = new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(11), Background = Brush.Parse("#FF36363A"), Child = IconFor(_windowStudio.TryGetValue(w.Id, out var sid) ? sid : ModuleOf(w.Page), 28) ?? Ico(Mdi.Apps, 28, Brushes.White) }; var b = OsFlat("os-task-" + id, ic, w.Title, () => { CloseOsLauncher(); TaskbarClick(id); }, 60, 60, 12); b.Padding = new Thickness(0); dashRow.Children.Add(Dot(b, true)); }
                dashRow.Children.Add(new Border { Width = 1, Height = 44, Background = Brush.Parse("#40FFFFFF"), Margin = new Thickness(4, 0), VerticalAlignment = VerticalAlignment.Center });
                var appsBtn = OsFlat("os-show-apps", new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(24), Background = Brush.Parse("#33FFFFFF"), Child = Ico(Mdi.ViewGrid, 24, Brushes.White) }, "Anwendungen anzeigen", () => _osSearch.Focus(), 60, 60, 30);
                dashRow.Children.Add(appsBtn);
                var dash = new Border { Name = "os-dash", Background = Brush.Parse("#FF2E2E32"), CornerRadius = new CornerRadius(24), Padding = new Thickness(8), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(12, 12, 12, 18), Child = new Viewbox { StretchDirection = StretchDirection.DownOnly, Child = dashRow } }; // viele Angeheftete: gleichmäßig kleiner statt abgeschnitten
                var results = new ScrollViewer { Content = _osResults, Width = 680, HorizontalAlignment = HorizontalAlignment.Center };
                var main = new ScrollViewer { Content = grid };
                _osViews = (main, results);
                _osLauncher.Child = new DockPanel { Children = { Top(box), Bottom(dash), new Grid { Children = { main, results } } } };
                FullScreen("#F21D1D20");
                _osLauncher.Margin = new Thickness(0, 32, 0, 0);
                break;
            }
        }
        _osResults.IsVisible = false; ShowOsViews();
        _osLauncher.IsVisible = true;
        if (mode is "search" or "spotlight") _osSearch.Focus(); else _osSearch.Focus();
        static Control Top(Control c) { DockPanel.SetDock(c, Avalonia.Controls.Dock.Top); return c; }
        static Control Bottom(Control c) { DockPanel.SetDock(c, Avalonia.Controls.Dock.Bottom); return c; }
        void FullScreen(string bg)
        {
            _osLauncher.Width = double.NaN; _osLauncher.Height = double.NaN; _osLauncher.CornerRadius = new CornerRadius(0); _osLauncher.Padding = new Thickness(0); _osLauncher.BorderThickness = new Thickness(0);
            _osLauncher.Background = Brush.Parse(bg); _osLauncher.BoxShadow = default; _osLauncher.HorizontalAlignment = HorizontalAlignment.Stretch; _osLauncher.VerticalAlignment = VerticalAlignment.Stretch; _osLauncher.Margin = new Thickness(0);
        }
    }

    /// <summary>Alles, was der Launcher zeigt: Trendo-Bereiche (früher linke Spalte), Trendo KI, dann alle Studios.</summary>
    private List<(string Name, string Label, Func<double, Control> Icon, Func<Task> Open)> OsEntries()
    {
        var l = new List<(string, string, Func<double, Control>, Func<Task>)>
        {
            ("os-ki", "Trendo KI", s => Chip(Mdi.StarFourPoints, "#FFE08A", "#C9A227", s, 0.6), () => { Show("ki"); return Task.CompletedTask; }),
        };
        foreach (var (key, label, icon) in SideNav.Where(n => n.Key != "start"))
        {
            var k = key; l.Add(("os-nav-" + key, label, s => Chip(icon, "#5C9DFF", "#283593", s, 0.58), () => { if (k == "studios") { _studioFilter = null; _studioQuery = ""; } Show(k); return Task.CompletedTask; }));
        }
        foreach (var (id, name) in MenuStudios().OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var sid = id; var nm = name;
            l.Add(("os-studio-" + id, name, s => StudioIcons.For(sid) is { } i ? Chip(i.Path, i.C1, i.C2, s, 0.58) : Chip(Mdi.Apps, "#90A4AE", "#455A64", s, 0.58), () => ActivateOrOpenStudio(sid, nm)));
        }
        return l;
    }

    private void FillOsGrid(WrapPanel grid, double tileW, double icon, int max, bool bigLabels, IBrush? labelBrush = null)
    {
        grid.Children.Clear();
        foreach (var (name, label, ic, open) in OsEntries().Take(max))
        {
            var o = open;
            grid.Children.Add(OsTile(name, ic(icon), label, async () => { CloseOsLauncher(); await o(); }, tileW, bigLabels ? icon + 52 : icon + 50, false, labelBrush, bigLabels ? 13 : 11.5));
        }
    }

    static Button OsTile(string name, Control icon, string label, Action click, double w, double h, bool row, IBrush? labelBrush = null, double font = 12)
    {
        var text = new TextBlock { Text = label, FontSize = font, Foreground = labelBrush ?? Text, TextAlignment = row ? TextAlignment.Left : TextAlignment.Center, TextWrapping = row ? TextWrapping.NoWrap : TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = font * 2.7, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = row ? HorizontalAlignment.Left : HorizontalAlignment.Center };
        Control content = row
            ? new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { icon, text } }
            : new StackPanel { Spacing = 6, HorizontalAlignment = HorizontalAlignment.Center, Children = { new Border { Child = icon, HorizontalAlignment = HorizontalAlignment.Center }, text } };
        var b = OsFlat(name, content, label, click, w, h, 4);
        b.Padding = new Thickness(row ? 10 : 4, 4); b.HorizontalContentAlignment = row ? HorizontalAlignment.Left : HorizontalAlignment.Center; b.VerticalContentAlignment = row ? VerticalAlignment.Center : VerticalAlignment.Top;
        return b;
    }

    /// <summary>Suche: Treffer wie im Trendo-Startmenü, oben immer „Trendo KI fragen“ – Enter öffnet den ersten Treffer.</summary>
    private void FillOsLauncher()
    {
        var q = (_osSearch.Text ?? "").Trim();
        _osResults.Children.Clear();
        _osResults.IsVisible = (_osSearch.Text ?? "").Length > 0; ShowOsViews();
        if (!_osResults.IsVisible) return;
        if (q.Length > 0)
            _osResults.Children.Add(OsTile("os-hit-ki", Chip(Mdi.StarFourPoints, "#FFE08A", "#C9A227", 30, 0.6), $"Trendo KI fragen: „{q}“", () => _ = OsAskKi(q), double.NaN, 48, true, null, 13));
        var entries = OsEntries().Where(e => q.Length == 0 || e.Label.Contains(q, StringComparison.CurrentCultureIgnoreCase)).Take(q.Length == 0 ? 400 : 8).ToList();
        foreach (var (name, label, ic, open) in entries) { var o = open; _osResults.Children.Add(OsTile(name + "-hit", ic(30), label, async () => { CloseOsLauncher(); await o(); }, double.NaN, 46, true, null, 13)); }
        if (q.Length > 0)
            foreach (var h in StartHits(q).Where(h => !entries.Any(e => e.Label == h.Title)).Take(6))
            {
                var hit = h; _osResults.Children.Add(OsTile("os-hit-" + _osResults.Children.Count, Ico(Mdi.Magnify, 22, Muted), h.Title, async () => { CloseOsLauncher(); await OpenStartHit(hit); }, double.NaN, 42, true, null, 13));
            }
        foreach (var c in _osResults.Children.OfType<Button>()) c.HorizontalAlignment = HorizontalAlignment.Stretch;
    }

    void ShowOsViews() { if (_osViews is { } v) { v.Main.IsVisible = !_osResults.IsVisible; v.Results.IsVisible = _osResults.IsVisible; } }

    private async Task OsSearchEnter()
    {
        var q = (_osSearch.Text ?? "").Trim(); if (q.Length == 0) return;
        var first = OsEntries().FirstOrDefault(e => e.Label.Contains(q, StringComparison.CurrentCultureIgnoreCase));
        if (first.Open is not null) { CloseOsLauncher(); await first.Open(); return; }
        if (StartHits(q).FirstOrDefault() is { } h) { CloseOsLauncher(); await OpenStartHit(h); return; }
        await OsAskKi(q);
    }

    private async Task OsAskKi(string q) { CloseOsLauncher(); Show("ki"); if (_kiInput.IsEnabled) await AskKi(q); }
}
