using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace Trendo.App;

/// <summary>Programme in den Studios im Aufbau des gewählten Systems (Wunsch 04.11.2026) – gleiche Befehle, andere Anordnung:
/// Windows 11: Menüzeile im Fenster (Datei · Bearbeiten · Gruppen · Hilfe) mit Tastenkürzeln, darunter flaches Menüband mit Trennstrichen.
/// macOS: keine Menüs im Fenster – die Menüs des aktiven Programms stehen oben in der Menüleiste (Programmname · Ablage · Bearbeiten · Gruppen · Darstellung · Fenster · Hilfe), im Fenster eine schlanke Werkzeugleiste.
/// GNOME: Kopfleiste mit „Neu“ links, „Speichern“ (blau, empfohlene Aktion) und Hauptmenü ☰ rechts, darunter die Werkzeuge; Reiter erst ab zwei Dokumenten.</summary>
public sealed partial class MainWindow
{
    /// <summary>T-0800 Korrekturrunde 2: <paramref name="Source"/> ist der Knopf, den der Eintrag spiegelt – sein Sperr- und Sichtbarkeitszustand gilt auch im Menü.</summary>
    sealed record OsMenuItem(string Name, string Label, string Shortcut, Action Run, Button? Source = null);
    readonly Dictionary<string, (string Title, List<(string Group, List<OsMenuItem> Items)> Menus)> _osAppMenus = [];
    /// <summary>T-0829d2: Menümodell des offenen Dokuments je Programm – Mac und GNOME zeigen die Leiste nicht im Fenster, ihre Tastenkürzel gelten trotzdem.</summary>
    readonly Dictionary<string, IEnumerable<Trendo.Core.Programs.MenuTop>> _osKuerzel = [];
    StackPanel? _macMenuHost;
    /// <summary>Menüeintrag eines Programms auslösen (wie ein Klick im Menü; für Tests und die KI).</summary>
    public bool OsRunMenu(string key, string name)
    {
        if (!_osAppMenus.TryGetValue(key, out var m) || m.Menus.SelectMany(x => x.Items).FirstOrDefault(i => i.Name == name) is not { } it) return false;
        it.Run(); return true;
    }
    public IReadOnlyList<string> OsProgramMenus(string key) => _osAppMenus.TryGetValue(key, out var m) ? [.. m.Menus.Select(x => x.Group)] : [];

    static string ButtonLabel(Control c) => c is Button { Content: string s } ? s.Trim() : c is Button { Content: TextBlock t } ? (t.Text ?? "").Trim() : c.Name ?? "";
    static string CleanLabel(string s) => s.TrimStart('↶', '↷', '?', '＋', '+', ' ', '▲', '▼', '✎', '✂').Trim();

    /// <summary>Tastenkürzel wie im System anzeigen (Windows „Strg+S“, Mac „⌘S“, GNOME „Strg+S“).</summary>
    static string OsShortcut(string name) => (name, _style) switch
    {
        ("prog-new", "mac") => "N", ("prog-new", _) => "Strg+N",
        ("prog-save", "mac") => "S", ("prog-save", _) => "Strg+S",
        ("prog-saveas" or "prog-saveas-open", "mac") => "S", ("prog-saveas" or "prog-saveas-open", _) => "Strg+Umschalt+S",
        ("prog-close", "mac") => "W", ("prog-close", _) => "Strg+W",
        ("prog-undo", "mac") => "Z", ("prog-undo", _) => "Strg+Z",
        ("prog-redo", "mac") => "Z", ("prog-redo", "linux") => "Strg+Umschalt+Z", ("prog-redo", _) => "Strg+Y",
        ("prog-help", "mac") => "?", ("prog-help", _) => "F1",
        _ => "",
    };

    static string OsGroupName(string g) => (_style, g) switch { ("mac", "Datei") => "Ablage", _ => g };

    /// <summary>Menü-Modell aus den Knöpfen des Menübands: jeder Eintrag drückt genau den Knopf (gleiche Funktion, gleiche Prüfung).</summary>
    static List<(string Group, List<OsMenuItem> Items)> OsMenuModel(List<(string Group, List<Control> Items)> groups)
    {
        var l = new List<(string, List<OsMenuItem>)>();
        foreach (var (g, items) in groups)
        {
            var mi = new List<OsMenuItem>();
            foreach (var c in items.OfType<Button>())
            {
                var b = c;
                // T-0800 Korrekturrunde 2: ein gesperrter oder ausgeblendeter Knopf wird auch über das Menü nicht ausgelöst (vorher: RaiseEvent auch auf gesperrten Knöpfen)
                Action run = () => { if (!Bedienbar(b)) return; if (b.Flyout is not null) ShowFlyoutOf(b); else b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); }; // T-0822: auch aus der ausgeschalteten Knopfleiste
                mi.Add(new OsMenuItem(b.Name ?? "", CleanLabel(ButtonLabel(b)) + (b.Flyout is not null && !ButtonLabel(b).EndsWith('…') ? " …" : ""), OsShortcut(b.Name ?? ""), run, b));
            }
            if (mi.Count > 0) l.Add((OsGroupName(g), mi));
        }
        // Mac: Exportieren gehört ins Menü „Ablage“
        if (_style == "mac" && l.FindIndex(x => x.Item1 == "Exportieren") is var ex and >= 0 && l.FindIndex(x => x.Item1 == "Ablage") is var ab and >= 0)
        { l[ab].Item2.AddRange(l[ex].Item2.Select(i => i with { Label = "Exportieren: " + i.Label })); l.RemoveAt(ex); }
        return l;
    }

    static Control MenuHeader(string label, string shortcut) => shortcut.Length == 0 ? new TextBlock { Text = label } :
        new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), MinWidth = 210, Children = { new TextBlock { Text = label }, Pos(new TextBlock { Text = shortcut, Opacity = 0.6, Margin = new Thickness(24, 0, 0, 0) }, 1) } };

    /// <summary>T-0800 Korrekturrunde 2: Knopf bedienbar? Eigener Zustand (gesperrt/ausgeblendet) und gesperrte Eltern zählen.</summary>
    static bool Bedienbar(Button b) => ClaudeBedienbar(b); // T-0802: auch ausgeblendete oder gesperrte Elternflächen zählen

    /// <summary>Menüeintrag zu einem Knopf. T-0800 Korrekturrunde 2: Gesperrt und Sichtbar folgen dem Knopf live (Bindung), der Klick prüft zusätzlich
    /// – so löst weder die Oberfläche noch Claude (Plan-Weg, Brücke) einen gesperrten Knopf über den Menü-Spiegel aus. Gilt für alle Stile (Windows-Ersatzleiste,
    /// Mac-Menüleiste, GNOME-Hauptmenü), die alle über diese Stelle laufen.</summary>
    /// <summary>T-0802: Kennzeichen eines Menüeintrags, der im Systemstil einen Knopf spiegelt.</summary>
    public sealed record OsSpiegel(Button Knopf);

    static MenuItem ToMenuItem(OsMenuItem i)
    {
        var m = new MenuItem { Name = "menu-" + i.Name, Header = MenuHeader(i.Label, i.Shortcut) };
        if (i.Source is { } b)
        {
            // T-0802 Korrekturrunde 1 (K3): gesperrt folgt dem wirksamen Zustand des Knopfs (auch über eine gesperrte Elternfläche), live;
            // eine ausgeblendete Elternfläche wird beim Öffnen des Menüs geprüft – der Eintrag erscheint dann sichtbar gesperrt statt stumm nichts zu tun
            m.Bind(Avalonia.Input.InputElement.IsEnabledProperty, b.GetObservable(Avalonia.Input.InputElement.IsEffectivelyEnabledProperty));
            m.Bind(Visual.IsVisibleProperty, b.GetObservable(Visual.IsVisibleProperty));
            m.AttachedToVisualTree += (_, _) => m.SetCurrentValue(Avalonia.Input.InputElement.IsEnabledProperty, ClaudeFrei(b) && ClaudeSichtbar(b));
            m.Tag = new OsSpiegel(b); // T-0802: Claude prüft den gespiegelten Knopf mit (gesperrte/ausgeblendete Elternfläche)
        }
        m.Click += (_, _) => i.Run();
        return m;
    }

    /// <summary>Knopf im flachen Stil des Systems (kein Kartenhintergrund; GNOME: empfohlene Aktion blau).</summary>
    static void Flatten(Control c, bool suggested = false)
    {
        if (c is not Button b) return;
        b.CornerRadius = new CornerRadius(_style == "linux" ? 6 : _style == "mac" ? 6 : 4);
        if (suggested) { b.Background = Accent; b.Foreground = OnAccent; b.BorderThickness = new Thickness(0); return; }
        b.Background = Brushes.Transparent; b.BorderThickness = new Thickness(0); b.Foreground = Text;
    }

    /// <summary>Kopf eines Programms im Stil des Systems; liefert, was über die Arbeitsfläche kommt.</summary>
    /// <remarks>T-0822: <paramref name="bandOn"/> = Knopfleiste an. Aus (Standard) bleiben Menüleiste (Windows), globale Menüleiste (Mac) bzw. Kopfleiste mit ☰ (GNOME);
    /// die Knopfzeile darunter ist unsichtbar, bleibt aber im Baum – ihre Einträge stehen in den Menüs.</remarks>
    Control OsProgramChrome(ProgramSpec spec, List<(string Group, List<Control> Items)> groups, Control tabs, int docCount, Control? menuBar = null, bool bandOn = true)
    {
        var model = OsMenuModel(groups);
        _osAppMenus[spec.Key] = (spec.Title, model);
        if (menuBar?.Tag is IEnumerable<Trendo.Core.Programs.MenuTop> kuerzel) _osKuerzel[spec.Key] = kuerzel; // T-0829d2: Kürzel gelten auch ohne sichtbare Leiste (Mac, GNOME)
        var light = _theme == "hell";
        Control Group(string g, List<Control> items, bool label)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
            foreach (var it in items) { it.Margin = new Thickness(0); it.VerticalAlignment = VerticalAlignment.Center; Flatten(it, _style == "linux" ? it.Name == "prog-save" : it is Button gb && IsGold(gb)); row.Children.Add(it); } // T-0686 (V-03): Windows und Mac heben die eine Hauptaktion des Programms hervor; GNOME behält seine Gewohnheit (empfohlene Aktion „Speichern“ in der Kopfleiste)
            return label ? new StackPanel { Spacing = 1, Children = { row, new TextBlock { Text = g, FontSize = 10.5, Foreground = Muted, HorizontalAlignment = HorizontalAlignment.Center } } } : row;
        }
        Control Sep(double h) => new Border { Width = 1, Height = h, Background = Edge, Margin = new Thickness(8, 0), VerticalAlignment = VerticalAlignment.Center };
        tabs.IsVisible = _style == "windows" || docCount > 1; // Mac und GNOME: Reiter erst ab zwei Dokumenten
        switch (_style)
        {
            case "windows":
            {
                // T-0710: dieselbe Menüleiste wie in allen Programmen (Kürzel rechts, ausgegraute Einträge, Untermenüs, Alt/F10); ohne sie die alte aus den Knöpfen
                Control menu;
                if (menuBar is not null) { menuBar.Margin = new Thickness(0, 0, 0, 2); menu = menuBar; }
                else
                {
                    var m = new Menu { Name = "prog-menubar", Margin = new Thickness(0, 0, 0, 2) };
                    foreach (var (g, items) in model) { var top = new MenuItem { Name = "menubar-" + g, Header = g }; foreach (var i in items) top.Items.Add(ToMenuItem(i)); m.Items.Add(top); }
                    menu = m;
                }
                var band = new StackPanel { Name = "prog-ribbon", Orientation = Orientation.Horizontal };
                foreach (var (g, items) in groups.Where(x => x.Group is not ("Datei" or "Hilfe")))
                { if (band.Children.Count > 0) band.Children.Add(Sep(40)); band.Children.Add(Group(g, items, true)); }
                var ribbon = new Border { Background = Brush.Parse(light ? "#FFF9F9F9" : "#FF272727"), BorderBrush = Edge, BorderThickness = new Thickness(0, 1, 0, 1), Padding = new Thickness(8, 4),
                    Child = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = band } };
                // Datei-Befehle bleiben als Knöpfe erreichbar (Testbarkeit, schnelle Maus) – unsichtbar klein links im Band
                var file = groups.FirstOrDefault(x => x.Group == "Datei").Items ?? []; var help = groups.FirstOrDefault(x => x.Group == "Hilfe").Items ?? [];
                var quick = new StackPanel { Name = "prog-quickaccess", Orientation = Orientation.Horizontal, Spacing = 2, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
                foreach (var it in file.Concat(help)) { it.Margin = new Thickness(0); Flatten(it); quick.Children.Add(it); }
                band.Children.Insert(0, quick); if (band.Children.Count > 1) band.Children.Insert(1, Sep(40));
                if (!bandOn) BandOff(ribbon);
                return new StackPanel { Children = { new Grid { Name = "prog-head-top", ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 16, Children = { menu } }, tabs, ribbon } };
            }
            case "mac":
            {
                var bar = new StackPanel { Name = "prog-ribbon", Orientation = Orientation.Horizontal, Spacing = 6 };
                foreach (var (g, items) in groups) { if (bar.Children.Count > 0) bar.Children.Add(new Border { Width = 10 }); bar.Children.Add(Group(g, items, false)); }
                _ui.Post(RefreshMacMenus);
                var toolbar = new Border { Name = "prog-toolbar", Padding = new Thickness(8, 6), Background = Brush.Parse(light ? "#FFECECEC" : "#FF2A2A2C"), BorderBrush = Edge, BorderThickness = new Thickness(0, 0, 0, 1),
                    Child = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = bar } };
                if (!bandOn) BandOff(toolbar); // T-0822: die Befehle stehen in der Menüleiste oben am Bildschirm
                return new StackPanel { Children = { toolbar, tabs } };
            }
            default: // GNOME
            {
                var file = groups.FirstOrDefault(x => x.Group == "Datei").Items ?? [];
                Control? Take(string name) { var c = file.FirstOrDefault(x => x.Name == name); if (c is not null) { file.Remove(c); c.Margin = new Thickness(0); } return c; }
                var neu = Take("prog-new"); var save = Take("prog-save");
                if (neu is Button nb) { Flatten(nb); nb.Content = "＋ Neu"; }
                if (save is Button sb) Flatten(sb, true);
                var main = new Button { Name = "prog-mainmenu", Content = "☰", Width = 34, Height = 34, Padding = new Thickness(0), CornerRadius = new CornerRadius(6), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center };
                Flatten(main); ToolTip.SetTip(main, "Hauptmenü");
                var fl = new MenuFlyout();
                foreach (var (g, items) in model) { var sub = new MenuItem { Header = g }; foreach (var i in items) sub.Items.Add(ToMenuItem(i)); fl.Items.Add(sub); }
                main.Flyout = fl;
                var tools = new StackPanel { Name = "prog-ribbon", Orientation = Orientation.Horizontal, Spacing = 4 };
                foreach (var (g, items) in groups.Where(x => x.Group != "Datei")) { if (tools.Children.Count > 0) tools.Children.Add(Sep(24)); tools.Children.Add(Group(g, items, false)); }
                var toolRow = new Border { Padding = new Thickness(8, 4), BorderBrush = Edge, BorderThickness = new Thickness(0, 0, 0, 1), Child = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = tools } };
                if (!bandOn) BandOff(toolRow); // T-0822: Neu, Speichern und ☰ (alle Befehle) bleiben in der Kopfleiste
                var restFile = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 }; foreach (var f in file) { Flatten(f); restFile.Children.Add(f); }
                var links = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalAlignment = VerticalAlignment.Center, Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center, Children = { neu ?? new Border(), restFile } } };
                var head = new Grid { Name = "prog-head-top", ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 10, Children = {
                    links,
                    Pos(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center, Children = { save ?? new Border(), main } }, 2) } };
                // T-0829e2: in schmalen Fenstern rollen die Dateiknöpfe links (sie stehen auch unter ☰) – „Speichern“ und ☰ bleiben immer ganz sichtbar
                void Platz() { if (head.Bounds.Width > 0) links.MaxWidth = Math.Max(0, head.Bounds.Width - head.Children[1].DesiredSize.Width - 2 * head.ColumnSpacing); }
                head.SizeChanged += (_, _) => Platz(); head.Children[1].SizeChanged += (_, _) => Platz(); // ☰ bekommt je nach Stufe noch ein Wort dazu
                return new StackPanel { Children = {
                    new Border { Name = "prog-headerbar", Height = 46, Padding = new Thickness(8, 0), Background = Brush.Parse(light ? "#FFEBEBED" : "#FF2E2E32"), Child = head },
                    tabs,
                    toolRow } };
            }
        }
    }

    /// <summary>Mac: Menüleiste zeigt die Menüs des aktiven Programms (sonst die Trendo-Menüs).</summary>
    void RefreshMacMenus()
    {
        if (_style != "mac" || _macMenuHost is null) return;
        var key = Windows.Active is { Minimized: false } aw ? aw.Page : null;
        var prog = key is not null && _osAppMenus.TryGetValue(key, out var m) && ProgramActive(key) is not null ? m : default;
        _macMenuHost.Children.Clear();
        if (prog.Menus is null) { foreach (var c in _macDefaultMenus) _macMenuHost.Children.Add(c); return; }
        if (_osAppTitle is not null) _osAppTitle.Text = prog.Title;
        foreach (var (g, items) in prog.Menus.Where(x => x.Group != "Hilfe")) _macMenuHost.Children.Add(MacMenu("prog-" + g, g, [.. items.Select(ToMenuItem)]));
        foreach (var c in _macDefaultMenus.Where(c => c.Name is "os-menu-darstellung" or "os-menu-fenster")) _macMenuHost.Children.Add(c);
        var help = prog.Menus.FirstOrDefault(x => x.Group == "Hilfe").Items ?? [];
        _macMenuHost.Children.Add(MacMenu("prog-Hilfe", "Hilfe", [.. help.Select(ToMenuItem), MenuAction("Trendo KI fragen", () => Show("ki"))]));
    }
    readonly List<Control> _macDefaultMenus = [];
    static MenuItem MenuAction(string header, Action a) { var m = new MenuItem { Header = header }; m.Click += (_, _) => a(); return m; }
    Button MacMenu(string name, string title, MenuItem[] items)
    {
        var fg = Brush.Parse(_theme == "hell" ? "#E6000000" : "#FFFFFFFF");
        var b = OsFlat("os-menu-" + name, new TextBlock { Text = title, FontSize = 13, Foreground = fg, VerticalAlignment = VerticalAlignment.Center }, title, () => { }, double.NaN, 22, 5); b.Padding = new Thickness(9, 0);
        var f = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedLeft }; foreach (var i in items) f.Items.Add(i); b.Flyout = f; return b;
    }
}
