using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Shell;

namespace Trendo.App;

/// <summary>Startmenü wie bei Windows: Startknopf unten links, Suche, Angeheftet, Zuletzt benutzt, alle Studios A–Z. Windows-Taste öffnet, Esc schließt.</summary>
public partial class MainWindow
{
    private readonly Border _startMenu = new() { Name = "start-menu", IsVisible = false };
    private readonly TextBox _smSearch = new() { Name = "startmenu-search", PlaceholderText = "Programme, Studios, Dateien und Einstellungen suchen" };
    private readonly StackPanel _smBody = new() { Spacing = Raster.A12 };
    /// <summary>T-0816b (D7): Bereichsauswahl über der Liste „Alle“ (vorher eine eigene Spalte mit 13 Knöpfen).</summary>
    private readonly ComboBox _smArea = new() { Name = "sm-bereich", MinWidth = 200, Height = Raster.Knopf, VerticalAlignment = VerticalAlignment.Center };
    private bool _smAreaFilling;
    private string _smFilter = "alle";
    public bool StartMenuOpen => _startMenu.IsVisible;

    /// <summary>T-0816b (D7): Breite des Startmenüs wie bei Windows 11 (etwa 760, nie breiter als das Fenster).</summary>
    public const double StartMenuWidth = 760;

    /// <summary>T-0816b (D7): ein Name für das eigene Profil – im Startmenü, im Windows-Stil und am Avatar oben rechts derselbe. Ohne eingetragenen Namen „Mein Profil“, nie ein fester Personenname.</summary>
    public string ProfileName => string.IsNullOrWhiteSpace(_settings.Name) ? "Mein Profil" : _settings.Name.Trim();

    private static readonly (string Id, string Label)[] SmFixedAreas = [("alle", "Alle"), ("pin", "Angeheftet"), ("recent", "Zuletzt verwendet"), ("studios", "Studios")];

    private void InitStartMenu()
    {
        foreach (var k in new[] { "brief", "akten", "akte", "ausgabe", "briefkoepfe" }) _windowGroups[k] = "brief";
        if (_windowGroups.TryGetValue("doku-pdf", out var doku)) _windowGroups["office"] = doku;
        _startMenu.Width = StartMenuWidth; _startMenu.MaxHeight = 680; _startMenu.Background = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse(C("#FF1F1F21", "#FFF7F7F8"))); /* T-0816b2 (M1): voll deckend – nichts vom Desktop scheint durch */ _startMenu.BorderBrush = Edge; _startMenu.BorderThickness = new Thickness(1);
        _startMenu.CornerRadius = new CornerRadius(Raster.EckeGross); _startMenu.Padding = new Thickness(0); _startMenu.BoxShadow = BoxShadows.Parse("0 16 40 0 #66000000");
        _startMenu.HorizontalAlignment = HorizontalAlignment.Center; _startMenu.VerticalAlignment = VerticalAlignment.Bottom; _startMenu.Margin = new Thickness(0, Raster.A8, 0, Raster.A12); // T-0816 (D1), T-0816b (D7): über der Leiste, nie darauf
        _startMenu.ClipToBounds = true;
        _startMenu.ZIndex = 1000;
        _smSearch.Height = Raster.KnopfGross - 4; _smSearch.FontSize = Schrift.Text; _smSearch.Background = Brushes.Transparent; _smSearch.BorderThickness = new Thickness(0); _smSearch.VerticalContentAlignment = VerticalAlignment.Center;
        _smSearch.TextChanged += (_, _) => FillStartMenu();
        _smSearch.KeyDown += async (_, e) => { if (e.Key == Key.Enter && StartHits(_smSearch.Text ?? "").FirstOrDefault() is { } h) { CloseStartMenu(); await OpenStartHit(h); } };
        var search = new Border { Height = Raster.KnopfGross, CornerRadius = new CornerRadius(Raster.KnopfGross / 2), Background = Brush.Parse(C("#40000000", "#CCFFFFFF")), BorderBrush = Edge, BorderThickness = new Thickness(1), Padding = new Thickness(Raster.A16, 0, Raster.A12, 0), Margin = new Thickness(Raster.A24, Raster.A24, Raster.A24, Raster.A16),
            Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { new Border { Margin = new Thickness(0, 0, Raster.A8, 0), VerticalAlignment = VerticalAlignment.Center, Child = Ico(Mdi.Magnify, 16, Muted) }, Pos(_smSearch, 1) } } };
        // T-0816b (D7): kein zweiter Rahmen im Suchfeld – beim Tippen leuchtet nur der Rand der runden Suchleiste
        foreach (var state in new[] { ":focus", ":pointerover" })
            _smSearch.Styles.Add(new Avalonia.Styling.Style(x => Avalonia.Styling.Selectors.Name(Avalonia.Styling.Selectors.OfType<Border>(Avalonia.Styling.Selectors.Template(Avalonia.Styling.Selectors.Class(Avalonia.Styling.Selectors.OfType<TextBox>(x), state))), "PART_BorderElement"))
                { Setters = { new Avalonia.Styling.Setter(Border.BorderThicknessProperty, new Thickness(0)), new Avalonia.Styling.Setter(Border.BackgroundProperty, Brushes.Transparent) } });
        _smSearch.GotFocus += (_, _) => search.BorderBrush = Accent;
        _smSearch.LostFocus += (_, _) => search.BorderBrush = Edge;
        Avalonia.Automation.AutomationProperties.SetName(_smArea, "Bereich der Liste „Alle“ wählen");
        ToolTip.SetTip(_smArea, "Nur einen Bereich zeigen – z. B. „Kreativ & Medien“");
        _smArea.SelectionChanged += (_, _) =>
        {
            if (_smAreaFilling || _smArea.SelectedItem is not ComboBoxItem { Tag: string id }) return;
            _smFilter = id; if (!string.IsNullOrEmpty(_smSearch.Text)) _smSearch.Text = ""; else FillStartMenu();
        };
        var mid = new ScrollViewer { Name = "sm-pins-scroll", Content = _smBody, Padding = new Thickness(Raster.A24, 0, Raster.A24, Raster.A16) };
        _startMenu.Child = new DockPanel { Children = { Top(search), Bottom(SmFooter()), mid } };
        // T-0816b (D7): Anheften und Desktop-Verknüpfung stehen für die Tastatur im Kontextmenü – Umschalt+F10 oder Menütaste öffnet es am fokussierten Eintrag
        _startMenu.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (!(e.Key == Key.Apps || (e.Key == Key.F10 && e.KeyModifiers.HasFlag(KeyModifiers.Shift)))) return;
            var host = (e.Source as Control) is { } src ? Avalonia.VisualTree.VisualExtensions.GetSelfAndVisualAncestors(src).OfType<Control>().TakeWhile(c => c != _startMenu).FirstOrDefault(c => c.ContextMenu is not null) : null;
            if (host?.ContextMenu is not { } cm) return;
            cm.Open(host); e.Handled = true;
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        if (_center.Parent is Grid body) { Grid.SetColumnSpan(_startMenu, Math.Max(1, body.ColumnDefinitions.Count)); Grid.SetRowSpan(_startMenu, 1); body.Children.Add(_startMenu); }
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key is Key.LWin or Key.RWin) { ToggleStartMenu(); e.Handled = true; }
            else if (e.Key == Key.Escape && StartMenuOpen) { CloseStartMenu(); e.Handled = true; }
            else if (e.Key == Key.Escape && (OsLauncherOpen || OsWidgetsOpen)) { CloseOsLauncher(); _osWidgets.IsVisible = false; e.Handled = true; }
            else if (e.Key == Key.Tab && e.KeyModifiers.HasFlag(KeyModifiers.Control) && !StartMenuOpen)
            {
                // Dateimanager mit mehreren Registerkarten: Strg+Tab wechselt die Karte (Explorer, Finder, Dateien) – sonst die Fenster
                if (Windows.Active is { Page: "dateien" } && FilesTabCount > 1) FilesSelectTab((FilesTabIndex + (e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? FilesTabCount - 1 : 1)) % FilesTabCount);
                else CycleWindows(e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? -1 : 1);
                e.Handled = true;
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        // Klick daneben schließt das Menü
        AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (!StartMenuOpen || e.Source is not Visual v) return;
            for (Visual? p = v; p is not null; p = p.GetVisualParentSafe()) if (p == _startMenu || (p is Control c && c.Name == "start-button")) return;
            CloseStartMenu();
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel, handledEventsToo: true);
        static Control Top(Control c) { DockPanel.SetDock(c, Avalonia.Controls.Dock.Top); return c; }
        static Control Bottom(Control c) { DockPanel.SetDock(c, Avalonia.Controls.Dock.Bottom); return c; }
    }

    public void ToggleStartMenu() { if (OsStyle) { ToggleOsLauncher("start"); return; } if (StartMenuOpen) CloseStartMenu(); else OpenStartMenu(); }
    public void OpenStartMenu()
    {
        if (OsStyle) { OpenOsLauncher("start"); return; }
        _smFilter = "alle";
        // T-0816b (D7): feste Breite wie bei Windows 11; die Höhe nimmt höchstens den Platz über der Leiste (die Oberfläche ist skaliert – Maße der Fläche, nicht des Fensters)
        var area = _startMenu.Parent is Control host && host.Bounds.Width > 0 ? host.Bounds : Bounds;
        _startMenu.Width = area.Width > 0 ? Math.Min(StartMenuWidth, area.Width - 2 * Raster.A16) : StartMenuWidth;
        _startMenu.MaxHeight = area.Height > 0 ? Math.Clamp(area.Height - 2 * Raster.A24, 360, 720) : 680;
        _smSearch.Text = ""; FillStartMenu(); _startMenu.IsVisible = true; _smSearch.Focus();
    }
    public void CloseStartMenu() => _startMenu.IsVisible = false;

    /// <summary>Startknopf ganz links in der Taskleiste (Logo A „Obsidian-Kachel“).</summary>
    private Button StartButton()
    {
        var b = new Button { Name = "start-button", Width = 48, Height = 48, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Content = Logo(38) };
        ToolTip.SetTip(b, "Start"); Avalonia.Automation.AutomationProperties.SetName(b, "Start");
        // Dock liegt am unteren Rand: Hinweis über dem Knopf, nie darauf
        ToolTip.SetPlacement(b, PlacementMode.Top); ToolTip.SetVerticalOffset(b, -6);
        if (b.Content is Control logo) ToolTip.SetTip(logo, null);
        b.Click += (_, _) => ToggleStartMenu();
        return b;
    }

    public void NoteRecent(string key)
    {
        if (key is "start" or "einrichtung" || key.StartsWith("einrichtung-")) return;
        var l = StartMenu.Touch(_settings.RecentPages, key);
        if (!l.SequenceEqual(_settings.RecentPages)) { _settings.RecentPages = l; SaveSettings(); }
    }

    /// <summary>V-10 (T-0684, freigegeben 16.11.2026): eigener Name einer Seite, wenn sie nicht einfach „das Studio“ ist – der Eintrag in der
    /// linken Leiste der Einstellungen und der KI-Zentrale, sonst der Name des Programms (z. B. „Audio bearbeiten“). Fenstertitel und
    /// Seitenkopf zeigen diesen Namen statt des Studios, in das die Seite einsortiert ist („Lizenz“ hieß „Schrift & Farben anpassen“).
    /// Ausnahmen: Die Einstiegsseiten der beiden Apps behalten deren Namen („Einstellungen“, „KI-Zentrale“). Die Startseite eines Studios heißt
    /// wie das Studio – unter diesem Namen steht es in Startmenü, Studio-Übersicht und linker Leiste des Desktops (T-0663), und so heißt dann auch das Fenster.</summary>
    public string? PageOwnName(string key)
    {
        var own = key is not ("settings" or "ki") && ShellOf.TryGetValue(key, out var shell)
            ? shell.Groups.SelectMany(g => g.Pages).First(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase)).Label
            : Programs.TryGetValue(key, out var spec) ? spec.Title : null;
        if (own is null) return null;
        var studioStart = ModuleOf(key) is { } m && StudioCatalog.For(m) is not null && string.Equals(PageForStudio(m), key, StringComparison.OrdinalIgnoreCase);
        return studioStart ? null : own;
    }

    public string PageTitle(string key)
    {
        if (string.Equals(key, "programmkatalog", StringComparison.OrdinalIgnoreCase)) return "Programmkatalog";
        if (key == "ki") return "KI-Zentrale"; // T-0663: wie in der linken Leiste und im Kopf der Seite
        if (PageOwnName(key) is { } own) return own; // V-10: der Fenstertitel ist der Name der Seite, die man sieht
        if (key.StartsWith("studio-status-", StringComparison.OrdinalIgnoreCase))
            return StudioCatalog.NameOf(key["studio-status-".Length..], key);
        if (IsStudioWorkspace(key) && ModuleOf(key) is { } mid && StudioCatalog.For(mid) is { } info) return info.Name;
        return Pages.Concat(ExtraPages).FirstOrDefault(p => p.Key == key).Title
            ?? _studios.FirstOrDefault(s => PageForStudio(s.Id) == key)?.Name
            ?? key switch { "notbuilt" => "Noch nicht gebaut", "studio-deps" => "Benötigte Programme", "akte" => "Akte", "ausgabe" => "Ausgabe", "prog-programm" => "Programm", _ => char.ToUpper(key[0]) + key[1..] };
    }

    /// <summary>Alle Katalog-Studios, plus Einträge aus der Modulliste, die der Katalog noch nicht kennt.</summary>
    private List<(string Id, string Name)> MenuStudios()
    {
        var list = new List<(string Id, string Name)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, info) in StudioCatalog.ById) { seen.Add(id); if (StudioCatalog.InOverview(id)) list.Add((id, info.Name)); }
        foreach (var s in _studios) if (seen.Add(s.Id) && StudioCatalog.InOverview(s.Id)) list.Add((s.Id, s.Name));
        return list;
    }

    private List<SearchHit> StartHits(string q) =>
        BuildSearch().Find(q).Where(h => !h.Target.StartsWith("filter:", StringComparison.OrdinalIgnoreCase) && !string.Equals(h.Target, "page:studios", StringComparison.OrdinalIgnoreCase)).Take(12).ToList();

    private async Task OpenStartHit(SearchHit h)
    {
        if (h.Target.StartsWith("studio:", StringComparison.OrdinalIgnoreCase))
        { await ActivateOrOpenStudio(h.Target[(h.Target.IndexOf(':') + 1)..], h.Title); return; }
        await OpenHit(h);
    }

    private static string? HitStudio(SearchHit h)
    {
        var i = h.Target.IndexOf(':');
        if (i < 0) return null;
        return h.Target.StartsWith("studio:", StringComparison.OrdinalIgnoreCase) ? h.Target[(i + 1)..] : null;
    }

    public void PinStudio(string id) { _settings.PinnedStudios = StartMenu.Pin(_settings.PinnedStudios, id); SaveSettings(); FillStartMenu(); RefreshPins(); }
    public void UnpinStudio(string id) { _settings.PinnedStudios = StartMenu.Unpin(_settings.PinnedStudios, id); SaveSettings(); FillStartMenu(); RefreshPins(); }

    /// <summary>Symbol aus der zentralen Studio-Symbolkarte (StudioIcons), sonst keins.</summary>
    private static Control? IconFor(string? studioId, double size) => StudioIcons.For(studioId) is { } i ? Ico(i.Path, size, Grad(i.C1, i.C2)) : null;

    /// <summary>Gegenprüfung S6: ruhiges, einfarbiges Studio-Symbol (wie in der Leiste) für Karte „Angeheftet“, Startmenü und Fenstertitel.</summary>
    private static Control CalmGlyph(string? studioId, double size) =>
        StudioIcons.For(studioId) is { } i ? Ico(i.Path, size, CalmInk) : Ico(Mdi.FileDocumentOutline, size, CalmInk);
    private static IBrush CalmInk => Brush.Parse(C("#FFD9DADD", "#FF3A3B40"));

    /// <summary>T-0816b (D5): einzige Ausnahme unter der Leistenstufe – ein einzelnes Wort, das selbst mit 11 px nicht in die Kachel passt („Präsentationen“ in der 84-px-Kachel der Seitenleiste), wird bis 10 px verkleinert statt mitten im Wort getrennt.</summary>
    internal const double UeberlangesWort = 10;

    /// <summary>Gegenprüfung B1: Namen in Kacheln brechen nur zwischen Wörtern um. Ist ein einzelnes Wort breiter als die Kachel („Präsentationen“),
    /// wird die Schrift stufenweise verkleinert (T-0816b, D5: erst Leistenstufe 11, als einzige Ausnahme <see cref="UeberlangesWort"/>), dass es ganz passt –
    /// gemessen erst im Fenster, mit der dort geltenden Schrift. Passt es auch mit 10 px nicht (T-0816b2, N7), bricht das Wort im Zeichen um statt überzustehen,
    /// und der volle Name steht im Hinweis.</summary>
    internal static void WholeWords(TextBlock t, double width)
    {
        void Fit()
        {
            double Widest(double size)
            {
                var probe = new TextBlock { FontSize = size, FontWeight = t.FontWeight, FontFamily = t.FontFamily, FontStyle = t.FontStyle };
                double widest = 0;
                foreach (var w in (t.Text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)) { probe.Text = w; probe.Measure(Size.Infinity); widest = Math.Max(widest, probe.DesiredSize.Width); }
                return widest;
            }
            if (Widest(t.FontSize) <= width) return;
            t.FontSize = Widest(Schrift.Leiste) <= width ? Schrift.Leiste : UeberlangesWort; // nur Stufen: erst 11, sonst 10
            if (Widest(t.FontSize) > width)
            {
                t.TextWrapping = TextWrapping.Wrap; // Avalonia bricht ein zu langes Einzelwort dann im Zeichen um – nichts ragt über die Kachel
                if (ToolTip.GetTip(t) is null) ToolTip.SetTip(t, t.Text);
            }
        }
        t.AttachedToVisualTree += (_, _) => Fit();
    }

    private Button SmItem(string name, string text, string? sub, Func<Task> go, string? studioId = null)
    {
        var lines = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = text, Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis } } };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A12 };
        if (studioId is not null && StudioIcons.For(studioId) is not null) row.Children.Add(CalmGlyph(studioId, 18));
        row.Children.Add(lines);
        var b = new Button { Name = name, Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(Raster.A8, Raster.A4), MinHeight = Raster.KnopfGross, CornerRadius = new CornerRadius(Raster.EckeKlein), Content = row };
        if (sub is not null) lines.Children.Add(new TextBlock { Text = sub, Foreground = Muted, FontSize = Schrift.Hilfe });
        Avalonia.Automation.AutomationProperties.SetName(b, text);
        b.Click += async (_, _) => { CloseStartMenu(); await go(); };
        return b;
    }

    /// <summary>T-0816b (D7): Zeilen-Knöpfe („Anheften“, „Auf den Desktop“, „Lösen“) sind erst sichtbar, wenn die Maus über der Zeile oder Kachel steht – wie bei Windows 11.
    /// Sie bleiben an ihrem Platz klickbar und stehen nicht in der Tab-Reihenfolge; mit der Tastatur erreicht man dieselben Befehle über das Kontextmenü (Menütaste, Umschalt+F10).</summary>
    internal static void HoverReveal(Control host, params Control[] actions)
    {
        // T-0816b2 (M3): unsichtbar heißt auch nicht antippbar (Touch trifft sonst einen Knopf, den man nicht sieht); sichtbar beim Überfahren und solange
        // die Zeile den Tastaturfokus hat. Die Tastatur erreicht die Aktionen über das Kontextmenü (Umschalt+F10), daher kein eigener Tabstopp.
        void Set(bool on) { foreach (var a in actions) { a.Opacity = on ? 1 : 0; a.IsHitTestVisible = on; } }
        foreach (var a in actions) if (a is InputElement ie) ie.IsTabStop = false;
        Set(false);
        host.PointerEntered += (_, _) => Set(true);
        host.PointerExited += (_, _) => { if (!host.IsKeyboardFocusWithin) Set(false); };
        host.GotFocus += (_, _) => Set(true);
        host.LostFocus += (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (!host.IsKeyboardFocusWithin && !host.IsPointerOver) Set(false); });
    }

    /// <summary>T-0816b (D7): Kontextmenü eines Studios im Startmenü – Öffnen, An Start anheften/Von Start lösen, Auf den Desktop/Vom Desktop.</summary>
    private ContextMenu SmContext(string id, string name)
    {
        var pinned = StartMenu.IsPinned(_settings.PinnedStudios, id);
        var onDesk = OnDesktop(id);
        MenuItem Item(string n, string header, string icon, Action a)
        {
            var mi = new MenuItem { Name = n, Header = header, Icon = Ico(icon, 16, Text) };
            Avalonia.Automation.AutomationProperties.SetName(mi, header);
            mi.Click += (_, _) => { a(); RefocusSm(id); }; // T-0816b2 (M3): nach Anheften/Desktop bleibt der Fokus auf dem Eintrag
            return mi;
        }
        return new ContextMenu
        {
            Name = "sm-ctx-" + id,
            Items =
            {
                Item("sm-ctx-open-" + id, "Öffnen", Mdi.OpenInNew, () => { CloseStartMenu(); _ = ActivateOrOpenStudio(id, name); }),
                Item("sm-ctx-pin-" + id, pinned ? "Von Start lösen" : "An Start anheften", pinned ? Mdi.PinOff : Mdi.Pin, () => { if (StartMenu.IsPinned(_settings.PinnedStudios, id)) UnpinStudio(id); else PinStudio(id); }),
                Item("sm-ctx-desk-" + id, onDesk ? "Vom Desktop nehmen" : "Auf den Desktop legen", Mdi.Monitor, () => { SetOnDesktop(id, !OnDesktop(id)); FillStartMenu(); }),
            },
        };
    }

    /// <summary>T-0816b (D7): Fußzeile wie bei Windows 11 – links das Profil, rechts Einstellungen, Startbildschirm, Hilfe, Neu starten, Beenden als ruhige Symbolknöpfe mit Hinweis und Namen.</summary>
    private Control SmFooter()
    {
        var avatar = new Border { Width = Raster.Knopf, Height = Raster.Knopf, CornerRadius = new CornerRadius(Raster.Knopf / 2), Background = Brush.Parse(C("#26FFFFFF", "#14000000")), Child = Ico(Mdi.AccountCircleOutline, 20, CalmInk) }; // D4: kein Blau
        var profile = new Button { Name = "sm-profile", Background = Brushes.Transparent, Height = Raster.KnopfGross, Padding = new Thickness(Raster.A8, 0), CornerRadius = new CornerRadius(Raster.EckeKlein), VerticalContentAlignment = VerticalAlignment.Center,
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A12, Children = { avatar, new TextBlock { Name = "sm-profile-name", Text = ProfileName, Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 280 } } } };
        Avalonia.Automation.AutomationProperties.SetName(profile, "Profil: " + ProfileName); ToolTip.SetTip(profile, "Profil und Konten");
        profile.Click += (_, _) => { CloseStartMenu(); Show("settings"); };
        Button Act(string n, string label, string icon, Action a, string? color = null)
        {
            var b = new Button { Name = n, Width = Raster.KnopfGross, Height = Raster.KnopfGross, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), CornerRadius = new CornerRadius(Raster.EckeKlein),
                HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Content = Ico(icon, 18, color is null ? Text : Brush.Parse(color)) };
            Avalonia.Automation.AutomationProperties.SetName(b, label); ToolTip.SetTip(b, label);
            b.Click += (_, _) => { CloseStartMenu(); a(); };
            return b;
        }
        var acts = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A4, VerticalAlignment = VerticalAlignment.Center, Children = {
            Act("sm-settings", "Einstellungen", Mdi.Cog, () => Show("settings")),
            Act("sm-desktop", "Startbildschirm", Mdi.Monitor, () => Show("start")),
            Act("sm-help", "Hilfe", Mdi.HelpCircle, () => { Show("start"); ShowHelp("start", force: true); }),
            Act("sm-restart", "Neu starten", Mdi.Restart, () => Reopen("start")),
            Act("sm-exit", "Trendo beenden", Mdi.Power, () => Close(), "#F07178") } };
        return new Border { Name = "sm-footer", Background = Brush.Parse(C("#1F000000", "#0A000000")), BorderBrush = Edge, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(Raster.A16, Raster.A12),
            Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = { profile, Pos(acts, 2) } } };
    }

    /// <summary>T-0816b (D7): Kopfzeile eines Abschnitts – Titel links, optional ein Bedienelement rechts.</summary>
    private static Control SmHead(string title, Control? right = null)
    {
        // T-0816b2 (N4): 12 über der Überschrift, darunter nur der Zeilenabstand der Liste; Mindesthöhe nur, wenn rechts eine Auswahl steht – sonst klafft unter „Angeheftet“ eine Lücke
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, Raster.A12, 0, 0), MinHeight = right is null ? 0 : Raster.Knopf };
        var h = H(title, Schrift.Zwischentitel); h.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(h);
        if (right is not null) { right.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(Pos(right, 1)); }
        return g;
    }

    private void FillSmArea()
    {
        _smAreaFilling = true;
        try
        {
            var items = SmFixedAreas.Concat(StudioCatalog.Areas.Select(a => ("area:" + a, a))).Select(x => new ComboBoxItem { Content = x.Item2, Tag = x.Item1 }).ToList();
            _smArea.ItemsSource = items;
            _smArea.SelectedItem = items.FirstOrDefault(i => (string)i.Tag! == _smFilter) ?? items[0];
        }
        finally { _smAreaFilling = false; }
    }

    /// <summary>T-0816b2 (M3): Startmenü neu füllen und den Tastaturfokus auf demselben Eintrag halten (Anheften per Kontextmenü baut die Liste neu).</summary>
    private void FillStartMenu()
    {
        var had = (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control) is { Name: { Length: > 0 } fn } fc && IsInStartMenu(fc) ? fn : null;
        FillStartMenuCore();
        if (had is null) return;
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            var again = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(_smBody).OfType<Control>().FirstOrDefault(c => c.Name == had && c.Focusable);
            again?.Focus(NavigationMethod.Tab);
        }, Avalonia.Threading.DispatcherPriority.Loaded);
    }
    void RefocusSm(string id) => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        if (!StartMenuOpen) return;
        var t = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(_smBody).OfType<Control>().FirstOrDefault(c => c.Name == "sm-az-" + id && c.IsEffectivelyVisible)
             ?? Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(_smBody).OfType<Control>().FirstOrDefault(c => c.Name == "sm-pin-" + id && c.IsEffectivelyVisible);
        t?.Focus(NavigationMethod.Tab);
    }, Avalonia.Threading.DispatcherPriority.Loaded);
    bool IsInStartMenu(Control c) => Avalonia.LogicalTree.LogicalExtensions.GetLogicalAncestors(c).Contains(_startMenu) || ReferenceEquals(c, _startMenu);

    private void FillStartMenuCore()
    {
        _smBody.Children.Clear();
        Detach(_smArea);
        FillSmArea();
        var q = _smSearch.Text ?? "";
        if (q.Trim().Length > 0)
        {
            var hits = StartHits(q);
            _smBody.Children.Add(SmHead("Suchergebnisse"));
            if (hits.Count == 0) _smBody.Children.Add(P("Nichts gefunden. Versuch ein anderes Wort.", Muted));
            foreach (var (h, i) in hits.Select((h, i) => (h, i))) _smBody.Children.Add(SmItem("sm-hit-" + i, h.Title, h.Kind, () => OpenStartHit(h), HitStudio(h)));
            return;
        }
        var studios = MenuStudios();
        var byId = studios.ToDictionary(s => s.Id, s => s.Name, StringComparer.OrdinalIgnoreCase);
        var showPins = _smFilter is "alle" or "pin";
        var showRecent = _smFilter is "alle" or "recent";
        var showAz = _smFilter is "alle" or "studios" || _smFilter.StartsWith("area:", StringComparison.Ordinal);
        if (_smFilter is not "alle") _smBody.Children.Add(SmHead(SmFixedAreas.FirstOrDefault(a => a.Id == _smFilter).Label ?? _smFilter["area:".Length..], _smArea));
        if (showPins)
        {
            var pins = new WrapPanel { Name = "sm-pins" };
            foreach (var id in _settings.PinnedStudios.Where(byId.ContainsKey))
                pins.Children.Add(PinTile(id, byId[id]));
            if (_smFilter == "alle") _smBody.Children.Add(SmHead("Angeheftet"));
            _smBody.Children.Add(pins.Children.Count > 0 ? pins : P("Noch nichts angeheftet. In der Liste unten mit der rechten Maustaste auf ein Studio klicken und „An Start anheften“ wählen.", Muted));
        }
        if (showRecent)
        {
            if (_smFilter == "alle") _smBody.Children.Add(SmHead("Zuletzt verwendet"));
            var rec = _settings.RecentPages.Where(_showMap.ContainsKey).ToList();
            if (rec.Count == 0) _smBody.Children.Add(P("Hier erscheint, was du zuletzt geöffnet hast.", Muted));
            else
            {
                // wie „Empfohlen“ bei Windows 11: zwei Spalten
                var grid = new Avalonia.Controls.Primitives.UniformGrid { Name = "sm-recent", Columns = 2 };
                foreach (var k in rec) grid.Children.Add(SmItem("sm-recent-" + k, PageTitle(k), null, () => { Show(k); return Task.CompletedTask; }, ModuleOf(k)));
                _smBody.Children.Add(grid);
            }
        }
        if (_smFilter == "alle") _smBody.Children.Add(StartMenuApps());
        if (!showAz) return;
        IEnumerable<(string Id, string Name)> az = studios;
        if (_smFilter.StartsWith("area:", StringComparison.Ordinal))
        {
            var area = _smFilter["area:".Length..];
            az = studios.Where(s => string.Equals(StudioCatalog.For(s.Id)?.Area, area, StringComparison.Ordinal));
        }
        if (_smFilter == "alle") _smBody.Children.Add(SmHead("Studios A–Z", _smArea)); // T-0816b2 (N4): nicht zweimal „Alle“ (Überschrift und Auswahl)
        var list = az.ToList();
        if (list.Count == 0) _smBody.Children.Add(P("In diesem Bereich ist kein Studio.", Muted));
        var azPanel = new StackPanel { Name = "sm-az", Spacing = 0 };
        foreach (var (letter, items) in StartMenu.AtoZ(list, s => s.Name))
        {
            azPanel.Children.Add(new TextBlock { Name = "sm-letter-" + letter, Text = letter, Foreground = Muted, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, Margin = new Thickness(Raster.A8, Raster.A12, 0, Raster.A4) });
            foreach (var s in items)
            {
                var pinned = StartMenu.IsPinned(_settings.PinnedStudios, s.Id);
                var sid = s.Id; var sname = s.Name;
                var pin = new Button { Name = "sm-pintoggle-" + s.Id, Content = pinned ? "Lösen" : "Anheften", FontSize = Schrift.Hilfe, Height = Raster.KnopfKlein, Padding = new Thickness(Raster.A8, 0), VerticalContentAlignment = VerticalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                Avalonia.Automation.AutomationProperties.SetName(pin, s.Name + (pinned ? " lösen" : " anheften"));
                pin.Click += (_, _) => { if (StartMenu.IsPinned(_settings.PinnedStudios, sid)) UnpinStudio(sid); else PinStudio(sid); };
                var onDesk = OnDesktop(s.Id);
                var desk = new Button { Name = "sm-desk-" + s.Id, Content = onDesk ? "Vom Desktop" : "Auf den Desktop", FontSize = Schrift.Hilfe, Height = Raster.KnopfKlein, Padding = new Thickness(Raster.A8, 0), VerticalContentAlignment = VerticalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                Avalonia.Automation.AutomationProperties.SetName(desk, s.Name + (onDesk ? " vom Desktop nehmen" : " auf den Desktop legen"));
                desk.Click += (_, _) => { SetOnDesktop(sid, !OnDesktop(sid)); FillStartMenu(); };
                var item = SmItem("sm-az-" + s.Id, s.Name, UnavailableHint(s.Id), () => ActivateOrOpenStudio(sid, sname), s.Id);
                item.ContextMenu = SmContext(sid, sname);
                // T-0816b2 (N4): die Aktionen liegen rechts über der Zeile statt in eigenen Spalten – unsichtbar kosten sie keine Breite;
                // sichtbar rückt nur das Textende des Namens ein (Abschneiden mit „…“), die Knöpfe selbst bleiben an ihrem Platz
                var acts = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A4, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Raster.A4, 0), Children = { pin, desk } };
                var g = new Grid { Name = "sm-row-" + s.Id, Background = Brushes.Transparent };
                g.Children.Add(item); g.Children.Add(acts);
                HoverReveal(g, pin, desk);
                var basePad = item.Padding;
                pin.PropertyChanged += (_, e) => { if (e.Property == OpacityProperty) item.Padding = pin.Opacity > 0 ? new Thickness(basePad.Left, basePad.Top, acts.Bounds.Width + Raster.A8, basePad.Bottom) : basePad; };
                azPanel.Children.Add(g);
            }
        }
        _smBody.Children.Add(azPanel);
    }

    private Control PinTile(string id, string name)
    {
        var icon = new Border { Width = Raster.KnopfGross, Height = Raster.KnopfGross, CornerRadius = new CornerRadius(Raster.Ecke), Background = Brush.Parse(C("#334A4A4A", "#E6FFFFFF")), HorizontalAlignment = HorizontalAlignment.Center, Child = CalmGlyph(id, 22) };
        var tileName = new TextBlock { Text = name, Foreground = Text, FontSize = Schrift.Hilfe, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap }; // Gegenprüfung B1: ganzer Name, kein Abschneiden (auch dreizeilig – nie gekappt)
        WholeWords(tileName, 96);
        var stack = new StackPanel { Width = 96, Spacing = Raster.A8, Children = { icon, tileName } };
        if (UnavailableHint(id) is { } hint) stack.Children.Add(new TextBlock { Text = hint, Foreground = Muted, FontSize = Schrift.Hilfe, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap });
        var b = new Button { Name = "sm-pin-" + id, Background = Brushes.Transparent, Padding = new Thickness(Raster.A4, Raster.A4, Raster.A4, Raster.A8), CornerRadius = new CornerRadius(Raster.EckeKlein), Content = stack, VerticalAlignment = VerticalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top }; // Symbole einer Reihe auf gleicher Höhe, auch bei zweizeiligen Namen
        Avalonia.Automation.AutomationProperties.SetName(b, name);
        var sid = id; var sname = name;
        b.Click += async (_, _) => { CloseStartMenu(); await ActivateOrOpenStudio(sid, sname); };
        b.ContextMenu = SmContext(sid, sname);
        var un = new Button { Name = "sm-unpin-" + id, Width = 24, Height = 24, Padding = new Thickness(0), CornerRadius = new CornerRadius(12), Background = Brush.Parse(C("#33FFFFFF", "#22000000")), BorderThickness = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 2, 0), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Content = Ico(Mdi.PinOff, 12, Text) };
        Avalonia.Automation.AutomationProperties.SetName(un, name + " lösen"); ToolTip.SetTip(un, "Von Start lösen");
        un.Click += (_, _) => UnpinStudio(id);
        var tile = new Grid { Name = "sm-tile-" + id, Background = Brushes.Transparent, Margin = new Thickness(0, 0, Raster.A4, Raster.A4), Children = { b, un } }; // T-0816b2 (N4): kein Zusatzrand über der ersten Reihe
        HoverReveal(tile, un);
        return tile;
    }

    private string? UnavailableHint(string id) => HasStudioWorkspace(id) || StudioStatusLabel(id) != "Noch nicht verfügbar" ? null : "Noch nicht verfügbar";

    private static string AreaIcon(string area) => area switch
    {
        "Arbeiten & Büro" => Mdi.FileDocumentOutline,
        "Business & Geld" => Mdi.Cart,
        "Kreativ & Medien" => Mdi.Palette,
        "3D & Spiele" => Mdi.CubeOutline,
        "Technik & Fachgebiete" => Mdi.Tools,
        "Wissen & Lernen" => Mdi.Translate,
        "KI & Automatik" => Mdi.Robot,
        "Entwickeln" => Mdi.CodeTags,
        "System & Sicherheit" => Mdi.ShieldCheck,
        _ => Mdi.ViewGridOutline,
    };
}

internal static class VisualExt
{
    public static Visual? GetVisualParentSafe(this Visual v) => Avalonia.VisualTree.VisualExtensions.GetVisualParent(v);
}
