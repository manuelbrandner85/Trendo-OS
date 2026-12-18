using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Shell;

namespace Trendo.App;

/// <summary>T-0828c (V3): „Desktop-Symbole“ als Startbildschirm-Editor. Links die Programmbibliothek, in der Mitte der maßstäbliche Trendo-Desktop im
/// aktuellen Bedienstil, rechts die Eigenschaften. Jede Änderung gilt sofort auf dem echten Desktop, wird gespeichert und lässt sich rückgängig machen.
/// Es geht nur um den Desktop innerhalb von Trendo; Programme und Dateien werden hier nie gelöscht.</summary>
public partial class MainWindow
{
    const string DePage = "desktop-symbole";

    // ---------- feste Teile der echten Oberfläche, die die Vorschau spiegelt ----------
    Grid? _deShell; Control[] _deBars = []; StackPanel? _deskStack; Control? _deskIconsPart;

    // ---------- Änderungen: ein Weg für Editor, Startmenü, Studio Manager und Desktop ----------
    sealed record DeskState(List<string> Icons, DesktopLook Look);
    sealed record DeskStep(string Label, string Before, string After, string[] Pinned, string[] Unpinned);
    const int DeskStepsMax = 100;
    readonly List<DeskStep> _deUndo = [], _deRedo = [];
    string _deMessage = "";

    string DeskSnapshot() => JsonSerializer.Serialize(new DeskState(_settings.DesktopIcons, _settings.DesktopLook));

    /// <summary>Desktop ändern: merken (Rückgängig), speichern, echten Desktop und Vorschau erneuern. Ändert sich nichts, entsteht kein Schritt.</summary>
    /// <returns>true, wenn sich etwas geändert hat.</returns>
    bool DeskChange(string label, Action change)
    {
        var before = DeskSnapshot(); var pins = _settings.PinnedStudios.ToList();
        change();
        var after = DeskSnapshot();
        string[] added = [.. _settings.PinnedStudios.Except(pins)], gone = [.. pins.Except(_settings.PinnedStudios)];
        if (before == after && added.Length == 0 && gone.Length == 0) return false;
        _deUndo.Add(new(label, before, after, added, gone)); if (_deUndo.Count > DeskStepsMax) _deUndo.RemoveAt(0);
        _deRedo.Clear();
        DeskChanged(label, added.Length + gone.Length > 0);
        return true;
    }

    void DeskChanged(string message, bool pins)
    {
        _deMessage = message;
        try { _settings.Save(_core.DataRoot); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _core.Audit.Append("app", "settings.save_failed", e.GetType().Name);
            _deMessage = "Nicht gespeichert: " + FriendlyError.Say(e);
            if (CurrentView != DePage) Toast("Der Desktop ist geändert, aber noch nicht gespeichert. " + FriendlyError.Say(e));
        }
        if (pins) { FillStartMenu(); RefreshPins(); }
        RefreshDesktop(); if (_deTippt) _deOffen = true; else DeRefresh();
    }
    bool _deTippt, _deOffen; // T-0830c: Während der Name noch getippt wird, bleibt die Seite mit dem Feld stehen
    void DeskVerwerfen(DeskStep s)
    {
        var state = JsonSerializer.Deserialize<DeskState>(s.Before)!; _settings.DesktopIcons = state.Icons; _settings.DesktopLook = state.Look; DeskChanged("Name nicht geändert.", false);
    }

    public bool DesktopCanUndo => _deUndo.Count > 0; internal int DesktopUndoCount => _deUndo.Count;
    public bool DesktopCanRedo => _deRedo.Count > 0;
    public void DesktopUndo() => DeskTravel(_deUndo, _deRedo, true);
    public void DesktopRedo() => DeskTravel(_deRedo, _deUndo, false);

    void DeskTravel(List<DeskStep> from, List<DeskStep> to, bool back)
    {
        if (from.Count == 0) return;
        var s = from[^1]; from.RemoveAt(from.Count - 1); to.Add(s);
        var state = JsonSerializer.Deserialize<DeskState>(back ? s.Before : s.After)!;
        _settings.DesktopIcons = state.Icons; _settings.DesktopLook = state.Look;
        // Nur die Anheftungen dieses Schritts zurücknehmen – was inzwischen im Startmenü angeheftet wurde, bleibt
        var (off, on) = back ? (s.Pinned, s.Unpinned) : (s.Unpinned, s.Pinned);
        foreach (var p in off) _settings.PinnedStudios = StartMenu.Unpin(_settings.PinnedStudios, p);
        foreach (var p in on) _settings.PinnedStudios = StartMenu.Pin(_settings.PinnedStudios, p);
        DeskChanged((back ? "Rückgängig: " : "Wiederholt: ") + s.Label, off.Length + on.Length > 0);
    }

    // ---------- Zustand des Editors ----------
    readonly List<string> _deSel = [];
    readonly HashSet<string> _deGroups = [StudioCatalog.Areas[0]]; // die erste Gruppe ist offen, damit gleich etwas zum Ziehen da ist
    string _deArea = ""; bool _deAskReset, _deQueued;
    Grid? _dePageRoot, _deScreen; Panel? _deStageHost; StackPanel? _deLib, _deProps; TextBlock? _deStatus; Button? _deUndoBtn, _deRedoBtn;
    DeskIconPanel? _dePanel; Canvas? _deOver, _deGhostLayer; Control? _deDock; Rectangle? _deHint;
    readonly Dictionary<string, Button> _deToggles = [];

    /// <summary>Ausgewählte Symbole des Editors.</summary>
    public IReadOnlyList<string> DesktopSelection => _deSel;
    void DeskSelect(params string[] ids) { _deSel.Clear(); _deSel.AddRange(ids.Distinct()); _deAskReset = false; }

    // =====================================================================
    // Seite
    // =====================================================================
    Control DesktopEditorView()
    {
        _deSel.RemoveAll(i => !_settings.DesktopIcons.Contains(i)); _deAskReset = false;
        _deGhostLayer = new Canvas { IsHitTestVisible = false, ZIndex = 50 };
        Grid.SetColumnSpan(_deGhostLayer, 3);
        _deStageHost = new Panel();
        _deProps = new StackPanel { Name = "de-props", Spacing = Raster.A8, Margin = new Thickness(0, 0, Raster.A12, 0) };
        _deStatus = new TextBlock { Name = "de-status", Foreground = DeHintInk, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        AutomationProperties.SetLiveSetting(_deStatus, AutomationLiveSetting.Polite);
        _deUndoBtn = DeButton("de-undo", "Rückgängig", DesktopUndo, "Letzte Änderung zurücknehmen (Strg+Z)", Mdi.Undo);
        _deRedoBtn = DeButton("de-redo", "Wiederholen", DesktopRedo, "Zurückgenommene Änderung wiederholen (Strg+Y)", Mdi.Redo);
        var foot = new DockPanel { Margin = new Thickness(0, Raster.A8, 0, 0) };
        var btns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A8, Children = { _deUndoBtn, _deRedoBtn } };
        DockPanel.SetDock(btns, Avalonia.Controls.Dock.Right); foot.Children.Add(btns); foot.Children.Add(_deStatus);
        var mid = new DockPanel { Margin = new Thickness(Raster.A12, 0) };
        DockPanel.SetDock(foot, Avalonia.Controls.Dock.Bottom); mid.Children.Add(foot); mid.Children.Add(_deStageHost);
        var right = DeSide(new ScrollViewer { Content = _deProps, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        var grid = new Grid { Name = "de-page", ColumnDefinitions = new ColumnDefinitions("256,*,272"), Margin = new Thickness(Raster.A12), HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
            Children = { DeSide(DeLibrary()), Pos(mid, 1), Pos(right, 2), _deGhostLayer } };
        grid.SizeChanged += (_, e) => { if (e.WidthChanged) grid.ColumnDefinitions = new ColumnDefinitions(e.NewSize.Width < 900 ? "204,*,216" : "256,*,272"); }; // schmales Fenster: die Vorschau behält den Platz
        grid.AddHandler(KeyDownEvent, DePageKeys, RoutingStrategies.Bubble);
        _dePageRoot = grid;
        DeBuild();
        // Die Vorschau misst den echten Desktop: nach dem ersten Layout und bei Größenänderung des Fensters neu aufbauen
        grid.AttachedToVisualTree += (_, _) => { if (_deShell is { } s) s.SizeChanged += DeShellSize; DeLater(); };
        grid.DetachedFromVisualTree += (_, _) => { if (_deShell is { } s) s.SizeChanged -= DeShellSize; DeEndDrag(); };
        return WorkSurface.Mark(grid, "Startbildschirm-Editor mit maßstäblicher Vorschau des Trendo-Desktops, Programmbibliothek und Eigenschaften");
    }

    void DeShellSize(object? s, SizeChangedEventArgs e) => DeLater();
    /// <summary>Hinweistexte auf den Seitenflächen: in allen vier Stilen mindestens 4,5:1 (das gemeinsame Grau fiele bei GNOME darunter).</summary>
    static IBrush DeHintInk => Brush.Parse(C("#C2C4CA", "#4A4B50"));
    static Border DeSide(Control c) => new() { Background = TileBg, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.Ecke), Padding = new Thickness(Raster.A12), Child = c };

    static Button DeButton(string name, string label, Action click, string? tip = null, string? icon = null)
    {
        var b = new Button { Name = name, MinHeight = Raster.Knopf, Padding = new Thickness(10, 4), Foreground = Text, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, CornerRadius = new CornerRadius(Raster.EckeKlein),
            Content = icon is null ? new TextBlock { Text = label, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis }
                : new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { Ico(icon, 14, Text), new TextBlock { Text = label, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center } } } };
        AutomationProperties.SetName(b, label); if (tip is not null) ToolTip.SetTip(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    /// <summary>Nach dem nächsten Layout neu zeichnen (zusammengefasst) – die Spiegel brauchen die fertigen Maße des echten Desktops.</summary>
    void DeLater()
    {
        if (_deQueued) return; _deQueued = true;
        _ui.Post(() => { _deQueued = false; if (_dePageRoot?.IsAttachedToVisualTree() == true && _deDrag is null) DeKeepFocus(DeStage); }, DispatcherPriority.Background);
    }

    /// <summary>Editor an den Stand der Einstellungen angleichen (nach jeder Änderung, auch aus Startmenü oder Desktop).</summary>
    void DeRefresh()
    {
        if (_dePageRoot?.IsAttachedToVisualTree() != true) return;
        _deSel.RemoveAll(i => !_settings.DesktopIcons.Contains(i));
        DeBuild(); DeLater();
    }

    void DeBuild() => DeKeepFocus(() => { DeStage(); DeFillProps(); DeFillToggles(); DeFillFoot(); });

    /// <summary>Tastaturbedienung: nach einem Neuaufbau steht der Fokus wieder auf demselben Symbol oder Schalter.
    /// Die neuen Symbole hängen erst nach dem nächsten Layout im Fenster – deshalb wird der Wunsch gemerkt und dann eingelöst.</summary>
    void DeKeepFocus(Action build)
    {
        var focus = DeFocused();
        build();
        if (focus is not null && !_dePageRoot!.IsVisualAncestorOf(focus)) DeFocusLater((focus as DeskEditIcon)?.Id, focus.Name);
    }
    Control? DeFocused() => FocusManager?.GetFocusedElement() is Control c && _dePageRoot?.IsVisualAncestorOf(c) == true ? c : null;

    (string? Id, string? Name)? _deFocusWish;
    void DeFocusIcon(string? id) { if (id is not null) DeFocusLater(id, null); }
    void DeFocusLater(string? id, string? name)
    {
        _deFocusWish = (id, name);
        _ui.Post(() =>
        {
            if (_deFocusWish is not { } w || _dePageRoot is null) return; _deFocusWish = null;
            var t = w.Id is not null ? DeIcon(w.Id) ?? DeIcon(_deSel.LastOrDefault() ?? "") : w.Name is null ? null : _dePageRoot.GetLogicalDescendants().OfType<Control>().FirstOrDefault(c => c.Name == w.Name && c.Focusable);
            t?.Focus(NavigationMethod.Directional);
        }, DispatcherPriority.Loaded);
    }

    void DeFillFoot()
    {
        if (_deStatus is null) return;
        _deStatus.Text = _deMessage.Length > 0 ? _deMessage : DeSummary(); ToolTip.SetTip(_deStatus, _deStatus.Text);
        _deUndoBtn!.IsEnabled = DesktopCanUndo; _deRedoBtn!.IsEnabled = DesktopCanRedo;
    }
    string DeSummary() => DeVisible().Count switch { 0 => "Der Desktop ist leer.", 1 => "1 Symbol auf dem Desktop", var n => $"{n} Symbole auf dem Desktop" };
    void DeSay(string message) { _deMessage = message; DeFillFoot(); }

    // =====================================================================
    // Links: Programmbibliothek
    // =====================================================================
    const string DeAreaAll = "Alle Programme", DeAreaMissing = "Noch nicht auf dem Desktop";

    /// <summary>Alles, was auf den Desktop kann: Trendo-Seiten, Studios je Bereich, installierte Apps.</summary>
    List<(string Id, string Title, string Area)> DeskChoices() =>
        [.. SystemModules.Select(m => ("page:" + m.Key, m.Title, "Trendo")),
         .. MenuStudios().Select(s => (s.Id, s.Name, Area: StudioCatalog.For(s.Id)?.Area ?? "Weitere")).OrderBy(s => Array.IndexOf(StudioCatalog.Areas, s.Area) is var i && i < 0 ? 99 : i),
         .. WebApps.Catalog.Where(a => WebAppInstalled(a.Id)).Select(a => ("app:" + a.Id, a.Name, "Apps"))];

    Control DeLibrary()
    {
        var search = new TextBox { Name = "desk-icon-search", Text = _deskIconQuery, PlaceholderText = "Programm suchen …", MinHeight = Raster.Knopf };
        AutomationProperties.SetName(search, "Programm suchen");
        string[] areas = [DeAreaAll, DeAreaMissing, .. DeskChoices().Select(c => c.Area).Distinct()];
        var area = new ComboBox { Name = "de-area", ItemsSource = areas, SelectedIndex = Math.Max(0, Array.IndexOf(areas, _deArea)), HorizontalAlignment = HorizontalAlignment.Stretch, MinHeight = Raster.Knopf };
        AutomationProperties.SetName(area, "Kategorie");
        _deLib = new StackPanel { Name = "de-lib", Spacing = 2, Margin = new Thickness(0, 0, Raster.A12, 0) };
        search.TextChanged += (_, _) => { if (_deskIconQuery == (search.Text ?? "")) return; _deskIconQuery = search.Text ?? ""; DeFillLibrary(); };
        area.SelectionChanged += (_, _) => { _deArea = area.SelectedItem as string ?? ""; DeFillLibrary(); };
        DeFillLibrary();
        var head = new StackPanel { Spacing = Raster.A8, Margin = new Thickness(0, 0, 0, Raster.A8), Children = { DeTitle("Programme"), search, area,
            new TextBlock { Text = "Auf den Desktop ziehen oder „+“ drücken.", Foreground = DeHintInk, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap } } };
        DockPanel.SetDock(head, Avalonia.Controls.Dock.Top);
        return new DockPanel { Children = { head, new ScrollViewer { Content = _deLib, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } } };
    }

    static TextBlock DeTitle(string t) => new() { Text = t, Foreground = Text, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };

    void DeFillLibrary()
    {
        if (_deLib is null) return;
        _deLib.Children.Clear(); _deToggles.Clear();
        var q = _deskIconQuery.Trim(); var missing = _deArea == DeAreaMissing; var one = _deArea.Length > 0 && _deArea != DeAreaAll && !missing;
        var found = DeskChoices().Where(c => (!one || c.Area == _deArea) && (!missing || !OnDesktop(c.Id))
            && (q.Length == 0 || c.Title.Contains(q, StringComparison.OrdinalIgnoreCase) || c.Area.Contains(q, StringComparison.OrdinalIgnoreCase))).ToList();
        if (found.Count == 0)
            _deLib.Children.Add(new TextBlock { Name = "de-lib-empty", Text = q.Length > 0 ? $"Kein Programm passt zu „{q}“." : "Hier ist schon alles auf dem Desktop.", Foreground = DeHintInk, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, Raster.A8) });
        foreach (var g in found.GroupBy(c => c.Area))
        {
            var rows = new StackPanel { Spacing = 2 };
            foreach (var (id, title, _) in g) rows.Children.Add(DeLibRow(id, title));
            if (one) { _deLib.Children.Add(rows); continue; }
            var key = g.Key;
            var ex = new Expander { Name = "desk-group-" + key.Replace(' ', '-').Replace("&", "und").Replace(",", ""), Header = new TextBlock { Text = $"{key} ({g.Count()})", FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis }, Padding = new Thickness(4),
                IsExpanded = q.Length > 0 || _deGroups.Contains(key), Content = rows, HorizontalAlignment = HorizontalAlignment.Stretch };
            foreach (var (k, v) in new (string, object)[] { ("ExpanderMinHeight", (double)Raster.KnopfGross - 4), ("ExpanderHeaderPadding", new Thickness(6, 0, 0, 0)), ("ExpanderHeaderBackground", Brushes.Transparent), ("ExpanderHeaderBorderBrush", Brushes.Transparent), ("ExpanderContentBackground", Brushes.Transparent), ("ExpanderContentBorderBrush", Brushes.Transparent) }) ex.Resources[k] = v; // ruhige Zeile statt schwerer Kasten
            AutomationProperties.SetName(ex, $"{key}, {g.Count()} Programme");
            ex.PropertyChanged += (_, e) => { if (e.Property == Expander.IsExpandedProperty && _deskIconQuery.Trim().Length == 0) { if (ex.IsExpanded) _deGroups.Add(key); else _deGroups.Remove(key); } };
            _deLib.Children.Add(ex);
        }
        DeFillToggles();
    }

    Control DeLibRow(string id, string title)
    {
        var toggle = new Button { Name = "desk-toggle-" + DeskKey(id), Width = Raster.KnopfKlein, Height = Raster.KnopfKlein, Padding = new Thickness(0), CornerRadius = new CornerRadius(Raster.EckeKlein), Background = Brushes.Transparent,
            HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center };
        toggle.Click += (_, _) => { var on = !OnDesktop(id); if (on) DeskSelect(id); SetOnDesktop(id, on); };
        _deToggles[id] = toggle;
        var face = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(8), ClipToBounds = true, BorderBrush = Edge, BorderThickness = new Thickness(1), Child = DeskIconFace(id, false, 17) };
        var row = new Border { Name = "de-lib-" + DeskKey(id), Background = Brushes.Transparent, CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(4, 2), Cursor = new Cursor(StandardCursorType.Hand), Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = { face,
            Pos(new TextBlock { Text = title, Foreground = Text, FontSize = Schrift.Text, Margin = new Thickness(8, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }, 1), Pos(toggle, 2) } } };
        ToolTip.SetTip(row, title + " – auf den Desktop ziehen");
        DeDragSource(row, () => [id], true);
        return row;
    }

    void DeFillToggles()
    {
        foreach (var (id, b) in _deToggles)
        {
            var on = OnDesktop(id); var title = DeskIconInfo(id)?.Title ?? id; var state = on ? title + " vom Desktop nehmen" : title + " auf den Desktop legen";
            b.Content = Ico(on ? Mdi.CheckboxMarkedOutline : Mdi.Plus, 16, on ? Accent : Text);
            AutomationProperties.SetName(b, state); ToolTip.SetTip(b, state);
        }
    }

    // =====================================================================
    // Mitte: maßstäbliche Vorschau
    // =====================================================================
    DeskEditIcon? DeIcon(string id) => _dePanel?.Children.OfType<DeskEditIcon>().FirstOrDefault(i => i.Id == id);
    List<string> DeVisible() => [.. _settings.DesktopIcons.Where(i => DeskIconInfo(i) is not null)];

    void DeStage()
    {
        if (_deStageHost is null) return;
        var size = _deShell is { } sh && sh.Bounds.Width > 100 && sh.Bounds.Height > 100 ? sh.Bounds.Size : new Size(DesignW, DesignH);
        var offset = (_deScreen?.Children.OfType<ScrollViewer>().FirstOrDefault())?.Offset ?? default;
        _deScreen = new Grid { Name = "de-screen", Width = size.Width, Height = size.Height, ClipToBounds = true, Background = Brush.Parse("#FF1A1B1E") };
        if (_deShell?.Children.FirstOrDefault() is { } paper && paper.Bounds.Width > 0) _deScreen.Children.Add(new ShellMirror(paper, size));

        // Mitte des Desktops: dieselben Teile in derselben Reihenfolge; nur die Symbole sind bedienbar
        var area = DeAreaOf(_deskHost, size);
        DeLivePanel(out var part);
        var stack = new StackPanel();
        if (_deskStack is { } real && _deskIconsPart is not null)
            foreach (var c in real.Children.ToList())
            {
                if (ReferenceEquals(c, _deskIconsPart)) stack.Children.Add(part);
                else if (c.IsVisible && c.Bounds is { Width: > 0, Height: > 0 } b) stack.Children.Add(new ShellMirror(c, b.Size) { Margin = new Thickness(b.X, c.Margin.Top, 0, c.Margin.Bottom) });
            }
        else stack.Children.Add(part);
        var desk = new ScrollViewer { Name = "de-desk", Content = stack, Width = area.Width, Height = area.Height, Margin = new Thickness(area.X, area.Y, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Background = Brushes.Transparent };
        _deScreen.Children.Add(desk);

        // Leisten und Spalten im aktuellen Stil
        _deDock = null;
        var bars = OsStyle ? _deShell?.Children.Where(c => c.Name is "os-taskbar" or "os-menubar" or "os-dock" or "os-topbar") ?? [] : _deBars;
        foreach (var bar in bars)
        {
            if (!bar.IsVisible || bar.Bounds is not { Width: > 0, Height: > 0 } b || _deShell is null || bar.TranslatePoint(default, _deShell) is not { } at) continue;
            var m = new ShellMirror(bar, b.Size) { Margin = new Thickness(at.X, at.Y, 0, 0) };
            _deScreen.Children.Add(m);
            if (bar.Name is "os-taskbar" or "os-dock" || !OsStyle && ReferenceEquals(bar, _deBars.LastOrDefault())) _deDock = m;
        }
        _deOver = new Canvas { IsHitTestVisible = false }; _deScreen.Children.Add(_deOver);
        _deHint = null; _deBand = null; _deBandFrom = null;
        _deScreen.PointerPressed += DeBandStart; _deScreen.PointerMoved += DeBandMove; _deScreen.PointerReleased += DeBandEnd; _deScreen.PointerCaptureLost += (_, _) => DeBandStop();
        _deScreen.ContextMenu = DeSurfaceMenu();
        var frame = new Border { BorderBrush = EdgeLit, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(8), ClipToBounds = true, Child = _deScreen };
        var box = new Viewbox { Name = "de-preview", Stretch = Stretch.Uniform, Child = frame };
        AutomationProperties.SetName(box, "Vorschau des Trendo-Desktops");
        _deStageHost.Children.Clear(); _deStageHost.Children.Add(box);
        if (offset != default) _ui.Post(() => desk.Offset = offset, DispatcherPriority.Loaded);
        if (_calmShell) _ui.Post(() => { if (box.IsAttachedToVisualTree()) CalmLook.Apply(box); }, DispatcherPriority.Loaded);
    }

    /// <summary>Lage des Desktop-Bereichs im Fenster (vor dem ersten Layout: die Grundmaße des Stils).</summary>
    Rect DeAreaOf(Control host, Size size)
    {
        if (_deShell is { } s && host.Bounds is { Width: > 50, Height: > 50 } b && host.TranslatePoint(default, s) is { } p) return new Rect(p, b.Size);
        var (t, u) = OsBars;
        return OsStyle ? new Rect(16, t + 12, size.Width - 32, size.Height - t - u - 20) : new Rect(220, 70, Math.Max(200, size.Width - 540), size.Height - 160);
    }

    void DeLivePanel(out Control part)
    {
        var p = DeskPanel("de-icons"); _dePanel = p; p.Background = Brushes.Transparent;
        AutomationProperties.SetName(p, "Symbole auf dem Desktop");
        if (OsStyle)
            foreach (var (name, icon, label, _) in OsSystemIcons())
            {
                var fix = new Border { Margin = new Thickness(2), Padding = new Thickness(3, 5), Child = OsIconContent(icon, label, false), VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false };
                fix.SetValue(DeskIconPanel.IconIdProperty, name); fix.SetValue(DeskIconPanel.FixedProperty, true); p.Children.Add(fix);
            }
        var ids = DeVisible();
        foreach (var id in ids)
        {
            var large = _settings.DesktopLook.Large.Contains(id); var title = DeskTitle(id); var folder = DesktopRules.IsFolder(id);
            Control face = OsStyle ? new Border { Padding = new Thickness(3, 5), Child = OsIconContent(OsIconGlyph(id), title, large) }
                : new Border { CornerRadius = new CornerRadius(10), ClipToBounds = true, BorderBrush = EdgeLit, BorderThickness = new Thickness(1), Child = DeskTileContent(id) };
            face.IsHitTestVisible = false;
            var ic = new DeskEditIcon(id, folder ? $"Ordner {title}, {DeskIconInfo(id)!.Value.Sub}" : title, face) { Name = "de-icon-" + DeskKey(id), Gold = Accent, Margin = new Thickness(OsStyle ? 2 : 4), IsSelected = _deSel.Contains(id) };
            ic.SetValue(DeskIconPanel.IconIdProperty, id); ic.SetValue(DeskIconPanel.LargeProperty, large);
            ToolTip.SetTip(ic, title);
            ic.KeyDown += DeIconKeys; ic.DoubleTapped += (_, e) => { e.Handled = true; DeFocusName(); };
            ic.ContextMenu = DeIconMenu(id);
            DeDragSource(ic, () => _deSel.Contains(id) ? [.. DeVisible().Where(_deSel.Contains)] : [id], false);
            p.Children.Add(ic);
        }
        if (OsStyle) { part = p; return; }
        // Trendo-Stil: gleiche Glasfläche wie auf dem Desktop; leer = Ablagefläche
        if (ids.Count == 0) p.MinHeight = p.CellH;
        var body = new Grid { Children = { p } };
        if (ids.Count == 0) body.Children.Add(new TextBlock { Name = "de-empty", Text = "Zieh hier ein Programm hin.", Foreground = Text, FontSize = Schrift.Abschnitt, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false });
        part = Glass2(body, 10);
    }

    void DeMarkSelection() { if (_dePanel is { } p) foreach (var i in p.Children.OfType<DeskEditIcon>()) i.IsSelected = _deSel.Contains(i.Id); }
    void DeSelChanged()
    {
        DeMarkSelection(); _deAskReset = false; DeFillProps();
        DeSay(_deSel.Count switch { 0 => "", 1 => DeskTitle(_deSel[0]) + " ausgewählt", var n => $"{n} Symbole ausgewählt" });
    }
    /// <summary>Auswahl nach einem Schritt zeigen, ohne die Meldung des Schritts zu überschreiben.</summary>
    void DeSelShow() { DeMarkSelection(); DeFillProps(); }

    void DePick(string id, KeyModifiers m)
    {
        var ids = DeVisible();
        if (m.HasFlag(KeyModifiers.Control)) { if (!_deSel.Remove(id)) _deSel.Add(id); }
        else if (m.HasFlag(KeyModifiers.Shift) && _deSel.Count > 0)
        {
            int a = ids.IndexOf(_deSel[0]), b = ids.IndexOf(id); var first = _deSel[0];
            _deSel.Clear(); _deSel.Add(first);
            for (var i = Math.Min(a, b); i <= Math.Max(a, b); i++) if (i >= 0 && ids[i] != first) _deSel.Add(ids[i]);
        }
        else { _deSel.Clear(); _deSel.Add(id); }
        DeSelChanged();
    }

    // ---------- Auswahlrahmen auf freier Fläche ----------
    Point? _deBandFrom; Rectangle? _deBand; List<string> _deBandKeep = [];
    void DeBandStart(object? s, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(_deScreen).Properties.IsLeftButtonPressed || (e.Source as Visual)?.FindAncestorOfType<ScrollBar>(true) is not null) return;
        _deBandFrom = e.GetPosition(_deScreen); _deBandKeep = e.KeyModifiers.HasFlag(KeyModifiers.Control) ? [.. _deSel] : [];
        if (_deSel.Count != _deBandKeep.Count) { _deSel.Clear(); DeSelChanged(); }
        e.Pointer.Capture(_deScreen); e.Handled = true;
    }
    void DeBandMove(object? s, PointerEventArgs e)
    {
        if (_deBandFrom is not { } a || _deOver is null || _dePanel is null || _deScreen is null) return;
        var r = new Rect(a, e.GetPosition(_deScreen)).Normalize(); if (_deBand is null && r.Width + r.Height < 6) return;
        if (_deBand is null) _deOver.Children.Add(_deBand = new Rectangle { Name = "de-band", Stroke = Accent, StrokeThickness = 2, Fill = new SolidColorBrush(Colors.White, 0.12) });
        Canvas.SetLeft(_deBand, r.X); Canvas.SetTop(_deBand, r.Y); _deBand.Width = r.Width; _deBand.Height = r.Height;
        _deSel.Clear(); _deSel.AddRange(_deBandKeep);
        foreach (var i in _dePanel.Children.OfType<DeskEditIcon>())
            if (i.TranslatePoint(default, _deScreen) is { } p && r.Intersects(new Rect(p, i.Bounds.Size)) && !_deSel.Contains(i.Id)) _deSel.Add(i.Id);
        DeMarkSelection();
    }
    void DeBandEnd(object? s, PointerReleasedEventArgs e) { if (_deBandFrom is null) return; var had = _deBand is not null; DeBandStop(); e.Pointer.Capture(null); if (had) DeSelChanged(); }
    void DeBandStop() { _deBandFrom = null; if (_deBand is { } b) { _deOver?.Children.Remove(b); _deBand = null; } }

    // =====================================================================
    // Ziehen (Symbol in der Vorschau, Programm aus der Bibliothek)
    // =====================================================================
    enum DeTargetKind { None, Place, Folder, Pin }
    readonly record struct DeTarget(DeTargetKind Kind, double Col = 0, double Row = 0, string On = "");
    sealed class DeDragState { public required Control Source; public required List<string> Ids; public required bool FromLibrary; public Point Start; public bool Active; public Control? Ghost; public DeTarget Target; }
    DeDragState? _deDrag;

    void DeDragSource(Control c, Func<List<string>> ids, bool library)
    {
        c.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(c).Properties.IsLeftButtonPressed) { if (c is DeskEditIcon r) { r.Focus(NavigationMethod.Pointer); if (!_deSel.Contains(r.Id)) DePick(r.Id, KeyModifiers.None); } return; }
            if (c is DeskEditIcon i)
            {
                i.Focus(NavigationMethod.Pointer);
                // Ein Klick auf ein schon gewähltes Symbol behält die Auswahl, damit mehrere zusammen gezogen werden können
                if (!_deSel.Contains(i.Id) || (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Shift)) != 0) DePick(i.Id, e.KeyModifiers);
            }
            _deDrag = new DeDragState { Source = c, Ids = ids(), FromLibrary = library, Start = e.GetPosition(_dePageRoot) };
            e.Pointer.Capture(c); e.Handled = true;
        };
        c.PointerMoved += (_, e) =>
        {
            if (_deDrag is not { } d || !ReferenceEquals(d.Source, c)) return;
            var p = e.GetPosition(_dePageRoot);
            if (!d.Active) { if (Math.Abs(p.X - d.Start.X) + Math.Abs(p.Y - d.Start.Y) < 6) return; d.Active = true; DeGhost(d); }
            d.Target = DeTargetAt(d, e); DeShowTarget(d, p);
        };
        c.PointerReleased += (_, e) =>
        {
            if (_deDrag is not { } d || !ReferenceEquals(d.Source, c)) return;
            if (d.Active) d.Target = DeTargetAt(d, e);
            DeEndDrag(); e.Pointer.Capture(null); e.Handled = true;
            if (d.Active) DeDrop(d);
            else if (c is DeskEditIcon i && _deSel.Count > 1 && (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Shift)) == 0) DePick(i.Id, KeyModifiers.None);
        };
        c.PointerCaptureLost += (_, _) => { if (_deDrag is { } d && ReferenceEquals(d.Source, c)) DeEndDrag(); };
    }

    void DeGhost(DeDragState d)
    {
        var g = new Border { Name = "de-ghost", Width = 168, Padding = new Thickness(6), CornerRadius = new CornerRadius(Raster.Ecke), Background = GlassStrong, BorderBrush = Accent, BorderThickness = new Thickness(1), Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = {
            new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(8), ClipToBounds = true, Child = DeskIconFace(d.Ids[0], false, 17) },
            Pos(new TextBlock { Name = "de-ghost-text", Text = DeGhostText(d), Foreground = Text, FontSize = Schrift.Hilfe, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxLines = 2 }, 1) } } };
        d.Ghost = g; _deGhostLayer?.Children.Add(g);
        AddHandler(KeyDownEvent, DeDragKeys, RoutingStrategies.Tunnel); // Esc gilt beim Ziehen überall, auch wenn der Fokus im Suchfeld steht
        if (!d.FromLibrary) foreach (var i in d.Ids) if (DeIcon(i) is { } ic) ic.Opacity = 0.35;
    }

    string DeGhostText(DeDragState d)
    {
        var what = DeWhat(d.Ids);
        return d.Target.Kind switch
        {
            DeTargetKind.Folder => DesktopRules.IsFolder(d.Target.On) ? $"In „{DeskTitle(d.Target.On)}“ legen" : $"Ordner mit „{DeskTitle(d.Target.On)}“",
            DeTargetKind.Pin => d.Ids.Any(DeCanPin) ? "Anheften: " + what : "Nur Studios lassen sich anheften",
            _ => what,
        };
    }
    string DeWhat(IReadOnlyList<string> ids) => ids.Count == 1 ? DeskTitle(ids[0]) : $"{ids.Count} Symbole";

    /// <summary>Wohin zeigt der Mauszeiger? Leiste = anheften, Mitte eines Symbols = Ordner, sonst ein Platz auf dem Desktop.</summary>
    DeTarget DeTargetAt(DeDragState d, PointerEventArgs e)
    {
        if (_deScreen is null || _dePanel is null) return default;
        var s = e.GetPosition(_deScreen);
        if (!new Rect(_deScreen.Bounds.Size).Contains(s)) return default;
        if (_deDock is { } dock && dock.Bounds.Contains(s)) return new(DeTargetKind.Pin);
        var p = e.GetPosition(_dePanel);
        foreach (var i in _dePanel.Children.OfType<DeskEditIcon>())
        {
            if (d.Ids.Contains(i.Id)) continue;
            var r = i.Bounds; if (r.Deflate(new Thickness(r.Width * 0.25, r.Height * 0.2)).Contains(p)) return new(DeTargetKind.Folder, On: i.Id);
        }
        var (c, row) = _dePanel.CellAt(p);
        return new(DeTargetKind.Place, Math.Max(0, c), Math.Max(0, row));
    }

    void DeShowTarget(DeDragState d, Point p)
    {
        if (d.Ghost is { } g)
        {
            Canvas.SetLeft(g, Math.Clamp(p.X + 12, 0, Math.Max(0, (_dePageRoot?.Bounds.Width ?? 0) - 170))); Canvas.SetTop(g, p.Y + 12);
            if (g.GetLogicalDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Name == "de-ghost-text") is { } t) t.Text = DeGhostText(d);
        }
        if (_deOver is null || _dePanel is null || _deScreen is null) return;
        if (DeTargetRect(d) is not { } r) { if (_deHint is not null) _deHint.IsVisible = false; return; }
        if (_deHint is null) _deOver.Children.Add(_deHint = new Rectangle { Name = "de-target", Stroke = Accent, StrokeThickness = 3, RadiusX = 4, RadiusY = 4 });
        _deHint.IsVisible = true; _deHint.Fill = new SolidColorBrush(Color.Parse("#C9A227"), d.Target.Kind == DeTargetKind.Place ? 0.18 : 0.35);
        Canvas.SetLeft(_deHint, r.X); Canvas.SetTop(_deHint, r.Y); _deHint.Width = r.Width; _deHint.Height = r.Height;
    }

    Rect? DeTargetRect(DeDragState d)
    {
        Rect? Of(Rect r) => _dePanel!.TranslatePoint(r.Position, _deScreen!) is { } p ? new Rect(p, r.Size) : null;
        switch (d.Target.Kind)
        {
            case DeTargetKind.Pin when d.Ids.Any(DeCanPin): return _deDock!.Bounds;
            case DeTargetKind.Folder: return DeIcon(d.Target.On) is { } i ? Of(i.Bounds) : null;
            case DeTargetKind.Place when _settings.DesktopLook.Auto: // Einfügestelle: schmaler Strich vor dem nächsten Symbol
            {
                var rest = DeVisible().Where(i => !d.Ids.Contains(i)).ToList();
                if (rest.Count == 0) return null;
                var at = DesktopRules.FlowIndex(rest, _dePanel!.Cells, d.Ids, d.Target.Col, d.Target.Row, _dePanel.Vertical);
                var end = at >= rest.Count; if (!_dePanel.Cells.TryGetValue(rest[end ? ^1 : at], out var c)) return null;
                var r = _dePanel.RectOf(c);
                return Of(_dePanel.Vertical ? new Rect(r.X, end ? r.Bottom - 3 : r.Y - 3, r.Width, 6) : new Rect(end ? r.Right - 3 : r.X - 3, r.Y, 6, r.Height));
            }
            case DeTargetKind.Place:
            {
                var span = _settings.DesktopLook.Large.Contains(d.Ids[0]) ? 2 : 1;
                var (c, r) = DeFreePlace(d.Target, span);
                return Of(_dePanel!.RectOf(new(c, r, span)));
            }
            default: return null;
        }
    }

    /// <summary>Losgelassen: das Symbol liegt mittig unter dem Zeiger; mit Raster auf dem nächsten Feld.</summary>
    (double Col, double Row) DeFreePlace(DeTarget t, int span)
    {
        double c = t.Col - span / 2.0, r = t.Row - span / 2.0;
        if (_settings.DesktopLook.Grid) (c, r) = (Math.Round(c), Math.Round(r));
        return (Math.Clamp(c, 0, Math.Max(0, (_dePanel?.Cols ?? 1) - span)), Math.Max(0, r));
    }

    void DeEndDrag()
    {
        if (_deDrag is not { } d) return; _deDrag = null;
        if (d.Ghost is { } g) { _deGhostLayer?.Children.Remove(g); RemoveHandler(KeyDownEvent, DeDragKeys); }
        if (_deHint is { } h) { _deOver?.Children.Remove(h); _deHint = null; }
        foreach (var i in d.Ids) if (DeIcon(i) is { } ic) ic.Opacity = 1;
    }
    void DeDragKeys(object? s, KeyEventArgs e) { if (e.Key != Key.Escape) return; DeEndDrag(); DeSay("Ziehen abgebrochen."); e.Handled = true; }

    void DeDrop(DeDragState d)
    {
        var t = d.Target; var ids = d.Ids;
        switch (t.Kind)
        {
            case DeTargetKind.Pin: DePin(ids, true); break;
            case DeTargetKind.Folder: DeIntoFolder(ids, t.On); break;
            case DeTargetKind.Place:
                if (DeskChange((d.FromLibrary && !OnDesktop(ids[0]) ? "Auf den Desktop gelegt: " : "Verschoben: ") + DeWhat(ids), () => DePlace(ids, t))) { DeskSelect([.. ids]); DeSelShow(); }
                break;
        }
    }

    void DePlace(List<string> ids, DeTarget t)
    {
        var icons = _settings.DesktopIcons; var look = _settings.DesktopLook; var panel = _dePanel!;
        var start = ids.Select(i => panel.Cells.TryGetValue(i, out var c) ? c : (DesktopCell?)null).ToList();
        foreach (var i in ids.Where(i => !icons.Contains(i))) DesktopRules.Add(icons, look, i); // neu aus der Bibliothek oder aus einem Ordner
        if (look.Auto) { DesktopRules.Reorder(icons, ids, DesktopRules.FlowIndex(icons, panel.Cells, ids, t.Col, t.Row, panel.Vertical)); return; }
        var (c0, r0) = DeFreePlace(t, look.Large.Contains(ids[0]) ? 2 : 1);
        var places = DePlaces();
        for (var i = 0; i < ids.Count; i++)
        {
            // Mehrere Symbole behalten ihre Lage zueinander
            var (dc, dr) = start[0] is { } a && start[i] is { } b ? (b.Col - a.Col, b.Row - a.Row) : (0, i);
            places[ids[i]] = [Math.Max(0, c0 + dc), Math.Max(0, r0 + dr)];
        }
        DesktopRules.Reorder(icons, ids, int.MaxValue); // bewegte Symbole weichen aus, nicht die liegenden
        DeFixPlaces();
    }

    Dictionary<string, double[]> DePlaces() => _settings.DesktopLook.Places.TryGetValue(_style, out var have) ? have : _settings.DesktopLook.Places[_style] = [];

    /// <summary>Berechnete Plätze festschreiben – was die Vorschau zeigt, steht danach genauso in den Einstellungen.</summary>
    void DeFixPlaces()
    {
        if (_dePanel is not { } p) return; var look = _settings.DesktopLook; var ids = DeVisible();
        var items = p.Children.Where(c => c.GetValue(DeskIconPanel.FixedProperty)).Select(c => new DesktopItem(c.GetValue(DeskIconPanel.IconIdProperty)!, Fixed: true)).Concat(ids.Select(i => new DesktopItem(i, look.Large.Contains(i)))).ToList();
        DeStorePlaces(DesktopRules.Arrange(items, look.Places.GetValueOrDefault(_style), p.Cols, p.Lines, p.Vertical, false, look.Grid));
    }
    void DeStorePlaces(IReadOnlyDictionary<string, DesktopCell> cells) => _settings.DesktopLook.Places[_style] = DeVisible().Where(cells.ContainsKey).ToDictionary(i => i, i => new[] { cells[i].Col, cells[i].Row });

    void DeIntoFolder(List<string> ids, string on)
    {
        var icons = _settings.DesktopIcons; var look = _settings.DesktopLook; string? folder = null; var name = DeskTitle(on); var into = DesktopRules.IsFolder(on);
        if (DeskChange(into ? $"In „{name}“ gelegt: {DeWhat(ids)}" : $"Ordner angelegt mit „{name}“", () =>
            {
                if (into) { DesktopRules.IntoFolder(icons, look, ids.SelectMany(i => DesktopRules.Folder(look, i)?.Items.ToList() ?? [i]).ToList(), on); folder = on; }
                else folder = DesktopRules.Group(icons, look, [on, .. ids], on)?.Id;
            }) && folder is not null) { DeskSelect(folder); DeSelShow(); }
    }

    void DeGroupSelection()
    {
        if (_deSel.Count < 2) { DeSay("Wähle mindestens zwei Symbole für einen Ordner."); return; }
        var ids = DeVisible().Where(_deSel.Contains).ToList(); string? f = null;
        if (DeskChange("Ordner angelegt", () => f = DesktopRules.Group(_settings.DesktopIcons, _settings.DesktopLook, ids)?.Id) && f is not null) { DeskSelect(f); DeSelShow(); DeFocusName(); }
    }

    void DeRemoveSelection()
    {
        if (_deSel.Count == 0) return;
        var ids = _deSel.ToList(); var vis = DeVisible(); var next = vis.SkipWhile(i => !ids.Contains(i)).FirstOrDefault(i => !ids.Contains(i)) ?? vis.LastOrDefault(i => !ids.Contains(i));
        DeskChange("Vom Desktop genommen: " + DeWhat(ids), () => DesktopRules.Remove(_settings.DesktopIcons, _settings.DesktopLook, ids));
        _deSel.Clear(); DeSelShow();
        DeFocusIcon(next);
    }

    // ---------- Anheften (Taskleiste, Dock, Startmenü) ----------
    static bool DeCanPin(string id) => !id.Contains(':') && StudioCatalog.For(id) is not null;
    string DePinLabel => _style switch { "mac" => "Im Dock anheften", "linux" => "In der Dash anheften", _ => "An die Taskleiste anheften" };
    string DeUnpinLabel => _style switch { "mac" => "Vom Dock lösen", "linux" => "Von der Dash lösen", _ => "Von der Taskleiste lösen" };
    void DePin(IReadOnlyCollection<string> ids, bool on)
    {
        var can = ids.Where(DeCanPin).Where(i => _settings.PinnedStudios.Contains(i) != on).ToList();
        if (can.Count == 0) { DeSay(ids.Any(DeCanPin) ? on ? "Ist schon angeheftet." : "Ist nicht angeheftet." : "Nur Studios lassen sich anheften – Systemseiten, Apps und Ordner nicht."); return; }
        if (on && _settings.PinnedStudios.Count + can.Count > StartMenu.MaxPinned) { DeSay($"Es passen höchstens {StartMenu.MaxPinned} angeheftete Programme. Löse zuerst eines."); return; }
        DeskChange((on ? "Angeheftet: " : "Gelöst: ") + DeWhat(can), () => { foreach (var i in can) _settings.PinnedStudios = on ? StartMenu.Pin(_settings.PinnedStudios, i) : StartMenu.Unpin(_settings.PinnedStudios, i); });
    }

    // ---------- Einstellungen für alle Symbole ----------
    void DeSetAuto(bool on)
    {
        var look = _settings.DesktopLook; if (look.Auto == on || _dePanel is not { } p) return;
        DeskChange(on ? "Symbole werden automatisch angeordnet" : "Symbole bleiben, wo du sie hinlegst", () =>
        {
            if (on) DesktopRules.OrderByPlace(_settings.DesktopIcons, p.Cells, p.Vertical); else DeStorePlaces(p.Cells);
            look.Auto = on;
        });
    }
    void DeSetGrid(bool on) => DeskChange("Am Raster ausrichten ist " + (on ? "an" : "aus"), () => { _settings.DesktopLook.Grid = on; if (on && !_settings.DesktopLook.Auto) DeFixPlaces(); });
    void DeSetLabels(bool on) => DeskChange("Beschriftung ist " + (on ? "an" : "aus"), () => _settings.DesktopLook.Labels = on);
    void DeSetSize(string s) => DeskChange("Symbolgröße: " + DeSizeName(s), () => _settings.DesktopLook.Size = s);
    static string DeSizeName(string s) => s switch { "klein" => "Klein", "gross" => "Groß", _ => "Mittel" };
    /// <summary>Einmal aufräumen: lückenlos in Lesereihenfolge, danach bleibt die freie Anordnung an.</summary>
    void DeTidy() => DeskChange("Symbole aufgereiht", () => { if (_dePanel is not { } p) return; DesktopRules.OrderByPlace(_settings.DesktopIcons, p.Cells, p.Vertical); _settings.DesktopLook.Places.Remove(_style); DeFixPlaces(); });
    void DeSortByName() => DeskChange("Nach Namen sortiert", () =>
    {
        _settings.DesktopIcons = [.. _settings.DesktopIcons.OrderBy(DeskTitle, StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("de-DE"), true))];
        if (_settings.DesktopLook.Auto) return;
        _settings.DesktopLook.Places.Remove(_style); DeFixPlaces();
    });
    /// <summary>Wie frisch installiert: leerer Desktop, automatische Anordnung. Angeheftete Programme bleiben.</summary>
    void DeReset() { _deAskReset = false; _deSel.Clear(); if (!DeskChange("Desktop auf Werk zurückgesetzt", () => { _settings.DesktopIcons = []; _settings.DesktopLook = new(); })) { DeFillProps(); DeSay("Der Desktop ist schon wie ab Werk."); } }
    void DeSetLarge(bool on) => DeskChange(on ? "Doppelte Größe" : "Normale Größe", () => { foreach (var i in _deSel) { _settings.DesktopLook.Large.Remove(i); if (on) _settings.DesktopLook.Large.Add(i); } if (!_settings.DesktopLook.Auto) DeFixPlaces(); });
    void DeDissolve(string f) => DeskChange("Ordner aufgelöst: " + DeskTitle(f), () => DesktopRules.Dissolve(_settings.DesktopIcons, _settings.DesktopLook, f));
    void DeAskReset() { _deAskReset = true; DeFillProps(); _ui.Post(() => DeProp<Button>("de-reset-no")?.Focus(NavigationMethod.Tab), DispatcherPriority.Loaded); }

    // =====================================================================
    // Rechts: Eigenschaften
    // =====================================================================
    T? DeProp<T>(string name) where T : Control => _deProps?.GetLogicalDescendants().OfType<T>().FirstOrDefault(b => b.Name == name);

    void DeFillProps()
    {
        if (_deProps is not { } sp) return;
        sp.Children.Clear();
        TextBlock Small(string t) => new() { Text = t, Foreground = DeHintInk, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap };
        ToggleSwitch Sw(string name, string label, bool on, Action<bool> set, string? tip = null, bool enabled = true)
        {
            var s = new ToggleSwitch { Name = name, OnContent = label, OffContent = label, IsChecked = on, IsEnabled = enabled, FontSize = Schrift.Text };
            AutomationProperties.SetName(s, label); if (tip is not null) ToolTip.SetTip(s, tip);
            s.IsCheckedChanged += (_, _) => { if (s.IsChecked is { } v && v != on) set(v); };
            return s;
        }
        static Button Wide(Button b) { b.HorizontalAlignment = HorizontalAlignment.Stretch; return b; }

        var sel = _deSel.ToList(); var look = _settings.DesktopLook;
        if (sel.Count == 0)
        {
            sp.Children.Add(DeTitle("Auswahl"));
            sp.Children.Add(Small("Klick in der Vorschau auf ein Symbol, um es umzubenennen, zu vergrößern oder anzuheften."));
        }
        else
        {
            var id = sel[0]; var one = sel.Count == 1; var folder = one && DesktopRules.IsFolder(id);
            sp.Children.Add(DeTitle(one ? folder ? "Ordner" : DeskIconInfo(id)?.Title ?? id : $"{sel.Count} Symbole ausgewählt"));
            if (one)
            {
                var name = new TextBox { Name = "de-name", Text = DeskTitle(id), MaxLength = DesktopRules.MaxName, MinHeight = Raster.Knopf };
                AutomationProperties.SetName(name, "Name auf dem Desktop");
                void Commit()
                {
                    var n = DesktopRules.CleanName(name.Text); var orig = DeskIconInfo(id)?.Title ?? id;
                    if (OnDesktop(id) && n != DeskTitle(id)) DeskChange("Umbenannt: " + (n.Length > 0 ? n : orig), () => DesktopRules.Rename(_settings.DesktopLook, id, name.Text, orig));
                }
                OffeneEingaben.Ursprung(name, DeskTitle(id));
                void Fertig() { OffeneEingaben.Schreiben(name, Commit, this); if (_deOffen) { _deOffen = false; DeRefresh(); } }
                name.KeyDown += (_, e) =>
                {
                    if (e.Key == Key.Enter) { e.Handled = true; Fertig(); DeFocusIcon(id); }
                    else if (e.Key == Key.Escape) { e.Handled = true; _deOffen = false; OffeneEingaben.Zurueck(name); name.Text = DeskTitle(id); DeFocusIcon(id); }
                };
                name.LostFocus += (_, _) => _ui.Post(Fertig, DispatcherPriority.Input);
                OffeneEingaben.Anmelden(name, zu => { if (zu) { Commit(); return; } _deTippt = true; try { Commit(); } finally { _deTippt = false; } }, darin: true); // T-0830: beim Sichern und Schließen sofort
                sp.Children.Add(Small("Name auf dem Desktop")); sp.Children.Add(name);
                if (look.Names.ContainsKey(id)) sp.Children.Add(Wide(DeButton("de-name-reset", "Programmnamen verwenden", () => DeskChange("Programmname wiederhergestellt", () => _settings.DesktopLook.Names.Remove(id)))));
            }
            sp.Children.Add(Sw("de-large", "Doppelte Größe", sel.All(look.Large.Contains), DeSetLarge));
            var pin = sel.Where(DeCanPin).ToList();
            if (pin.Count > 0) sp.Children.Add(Sw("de-pin", DePinLabel, pin.All(_settings.PinnedStudios.Contains), v => { DePin(pin, v); DeFillProps(); }, "Angeheftete Programme stehen auch im Startmenü."));
            else if (!folder) sp.Children.Add(Small("Nur Studios lassen sich anheften."));
            if (folder && DesktopRules.Folder(look, id) is { } f)
            {
                sp.Children.Add(Small("Im Ordner"));
                foreach (var item in f.Items.Where(i => DeskIconInfo(i) is not null).ToList())
                {
                    var take = DeButton("de-takeout-" + DeskKey(item), "Herausnehmen", () => DeskChange($"Aus dem Ordner genommen: {DeskTitle(item)}", () => DesktopRules.TakeOut(_settings.DesktopIcons, _settings.DesktopLook, id, item)), $"„{DeskTitle(item)}“ wieder direkt auf den Desktop legen");
                    AutomationProperties.SetName(take, DeskTitle(item) + " herausnehmen");
                    sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { new TextBlock { Text = DeskTitle(item), Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }, Pos(take, 1) } });
                }
                sp.Children.Add(Wide(DeButton("de-dissolve", "Ordner auflösen", () => DeDissolve(id), "Alle Symbole des Ordners einzeln auf den Desktop legen")));
            }
            if (!one) sp.Children.Add(Wide(DeButton("de-group", "In einen Ordner legen", DeGroupSelection, "Strg+G", Mdi.FolderPlus)));
            sp.Children.Add(Wide(DeButton("de-remove", "Vom Desktop entfernen", DeRemoveSelection, "Nur das Symbol verschwindet; das Programm bleibt im Startmenü (Entf)")));
        }

        sp.Children.Add(new Border { Height = 1, Background = Edge, Margin = new Thickness(0, Raster.A4) });
        sp.Children.Add(DeTitle("Alle Symbole"));
        sp.Children.Add(Small("Symbolgröße"));
        var sizes = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*"), ColumnSpacing = Raster.A4 };
        for (var i = 0; i < DesktopLook.Sizes.Length; i++)
        {
            var s = DesktopLook.Sizes[i];
            var b = new RadioButton { Name = "de-size-" + s, GroupName = "de-size", IsChecked = look.Size == s, Content = new TextBlock { Text = DeSizeName(s), FontSize = Schrift.Hilfe }, MinHeight = Raster.Knopf, MinWidth = 0, Padding = new Thickness(4, 0) };
            AutomationProperties.SetName(b, "Symbolgröße " + DeSizeName(s));
            b.IsCheckedChanged += (_, _) => { if (b.IsChecked == true && _settings.DesktopLook.Size != s) DeSetSize(s); };
            sizes.Children.Add(Pos(b, i));
        }
        sp.Children.Add(sizes);
        sp.Children.Add(Sw("de-labels", "Beschriftung zeigen", look.Labels, DeSetLabels));
        sp.Children.Add(Sw("de-auto", "Automatisch anordnen", look.Auto, DeSetAuto, "An: Symbole rücken lückenlos auf. Aus: jedes Symbol bleibt, wo du es hinlegst."));
        sp.Children.Add(Sw("de-grid", "Am Raster ausrichten", look.Grid || look.Auto, DeSetGrid, look.Auto ? "Bei automatischer Anordnung gilt immer das Raster." : "Aus: Symbole liegen genau dort, wo du sie loslässt.", !look.Auto));
        if (!look.Auto) sp.Children.Add(Wide(DeButton("de-tidy", "Jetzt aufreihen", DeTidy, "Lücken einmal schließen")));
        var sort = Wide(DeButton("de-sort", "Nach Namen sortieren", DeSortByName)); sort.IsEnabled = _settings.DesktopIcons.Count > 1; sp.Children.Add(sort);
        sp.Children.Add(Wide(DeButton("de-wallpaper", "Hintergrund und Stil ändern …", () => Show("settings"))));
        if (!_deAskReset) { sp.Children.Add(Wide(DeButton("de-reset", "Zurück auf Werk …", DeAskReset))); return; }
        var ask = new Border { Name = "de-reset-ask", BorderBrush = Accent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A8), Child = new StackPanel { Spacing = Raster.A8, Children = {
            new TextBlock { Text = "Alle Symbole und Ordner vom Desktop nehmen und die Anordnung zurücksetzen? Programme und angeheftete Symbole bleiben. Du kannst es rückgängig machen.", Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap },
            new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A8, Children = { DeButton("de-reset-yes", "Zurücksetzen", DeReset), DeButton("de-reset-no", "Abbrechen", () => { _deAskReset = false; DeFillProps(); }) } } } } };
        sp.Children.Add(ask); _ui.Post(() => ask.BringIntoView(), DispatcherPriority.Background);
    }

    void DeFocusName() => _ui.Post(() => { if (DeProp<TextBox>("de-name") is { } t) { t.Focus(NavigationMethod.Tab); t.SelectAll(); } }, DispatcherPriority.Background);

    // =====================================================================
    // Tastatur und Menüs
    // =====================================================================
    void DePageKeys(object? s, KeyEventArgs e)
    {
        if (e.Handled) return;
        if (e.Source is TextBox) return; // im Namensfeld gelten die Textkürzel
        var ctrl = e.KeyModifiers == KeyModifiers.Control;
        if (ctrl && e.Key == Key.Z) { DesktopUndo(); e.Handled = true; }
        else if (ctrl && e.Key == Key.Y || e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift) && e.Key == Key.Z) { DesktopRedo(); e.Handled = true; }
        else if (ctrl && e.Key == Key.A) { DeSelectAll(); e.Handled = true; }
        else if (ctrl && e.Key == Key.G) { DeGroupSelection(); e.Handled = true; }
    }

    void DeSelectAll() { _deSel.Clear(); _deSel.AddRange(DeVisible()); DeSelChanged(); }

    void DeIconKeys(object? s, KeyEventArgs e)
    {
        if (s is not DeskEditIcon me || _deDrag is { Active: true }) return;
        (int X, int Y) d = e.Key switch { Key.Left => (-1, 0), Key.Right => (1, 0), Key.Up => (0, -1), Key.Down => (0, 1), _ => (0, 0) };
        var mods = e.KeyModifiers;
        if (d != (0, 0))
        {
            if (mods is KeyModifiers.None or KeyModifiers.Shift)
            {
                e.Handled = true;
                if (DeNeighbour(me, d) is not { } n) return;
                n.Focus(NavigationMethod.Directional); n.BringIntoView();
                if (mods == KeyModifiers.None) { DePick(n.Id, KeyModifiers.None); return; }
                if (!_deSel.Contains(me.Id)) _deSel.Add(me.Id); if (!_deSel.Contains(n.Id)) _deSel.Add(n.Id); DeSelChanged();
            }
            else if (mods == KeyModifiers.Control) { e.Handled = true; if (!_deSel.Contains(me.Id)) DePick(me.Id, KeyModifiers.None); DeNudge(d.X, d.Y); }
            return;
        }
        if (mods != KeyModifiers.None) return;
        switch (e.Key)
        {
            case Key.Space: DePick(me.Id, KeyModifiers.Control); break;
            case Key.Delete: if (!_deSel.Contains(me.Id)) DePick(me.Id, KeyModifiers.None); DeRemoveSelection(); break;
            case Key.F2 or Key.Enter: if (_deSel.Count != 1 || _deSel[0] != me.Id) DePick(me.Id, KeyModifiers.None); DeFocusName(); break;
            case Key.Escape when _deSel.Count > 0: _deSel.Clear(); DeSelChanged(); break;
            default: return;
        }
        e.Handled = true;
    }

    DeskEditIcon? DeNeighbour(DeskEditIcon me, (int X, int Y) d)
    {
        var a = me.Bounds.Center;
        return _dePanel?.Children.OfType<DeskEditIcon>().Where(i => i != me).Select(i => (i, V: i.Bounds.Center - a))
            .Select(x => (x.i, Along: x.V.X * d.X + x.V.Y * d.Y, Off: Math.Abs(x.V.X * d.Y) + Math.Abs(x.V.Y * d.X))).Where(x => x.Along > 4)
            .OrderBy(x => x.Along + x.Off * 3).Select(x => x.i).FirstOrDefault();
    }

    /// <summary>Auswahl mit Strg+Pfeil verschieben: ein Rasterfeld, bei automatischer Anordnung eine Stelle (quer: eine ganze Zeile bzw. Spalte).</summary>
    void DeNudge(int dx, int dy)
    {
        if (_dePanel is not { } p) return;
        var ids = DeVisible().Where(_deSel.Contains).ToList(); if (ids.Count == 0) return; var look = _settings.DesktopLook;
        if (p.FromRight) dx = -dx;
        DeskChange("Verschoben: " + DeWhat(ids), () =>
        {
            var icons = _settings.DesktopIcons;
            if (look.Auto)
            {
                var step = p.Vertical ? dy + dx * p.Lines : dx + dy * p.Cols; var at = icons.TakeWhile(i => !ids.Contains(i)).Count();
                DesktopRules.Reorder(icons, ids, Math.Max(0, at + step)); return;
            }
            var cells = ids.Where(p.Cells.ContainsKey).ToDictionary(i => i, i => p.Cells[i]); var unit = look.Grid ? 1 : 0.1;
            // Am Rand bleibt die ganze Gruppe stehen, statt zusammenzuschieben
            if (cells.Values.Any(c => c.Col + dx * unit < -0.01 || c.Row + dy * unit < -0.01 || c.Col + c.Span + dx * unit > p.Cols + 0.01 || p.Vertical && c.Row + c.Span + dy * unit > p.Lines + 0.01)) return;
            var places = DePlaces();
            foreach (var (i, c) in cells)
            {
                double nc = c.Col + dx * unit, nr = c.Row + dy * unit;
                // belegtes Nachbarfeld: ein einzelnes Symbol tauscht den Platz
                if (look.Grid && ids.Count == 1 && c.Span == 1 && p.Cells.FirstOrDefault(x => x.Key != i && x.Value.Span == 1 && x.Value.Col == nc && x.Value.Row == nr && icons.Contains(x.Key)) is { Key: not null } other) places[other.Key] = [c.Col, c.Row];
                places[i] = [nc, nr];
            }
            DesktopRules.Reorder(icons, ids, int.MaxValue); DeFixPlaces();
        });
    }

    static MenuItem DeItem(string name, string label, Action run, KeyGesture? keys = null, bool enabled = true, bool? check = null)
    {
        var m = new MenuItem { Name = name, Header = label, IsEnabled = enabled, InputGesture = keys };
        if (check is { } c) { m.ToggleType = MenuItemToggleType.CheckBox; m.IsChecked = c; }
        m.Click += (_, _) => run();
        return m;
    }

    /// <summary>Rechtsklick auf ein Symbol der Vorschau; gilt für die ganze Auswahl, wenn das Symbol dazugehört.</summary>
    ContextMenu DeIconMenu(string id)
    {
        var menu = new ContextMenu();
        menu.Opening += (_, _) =>
        {
            if (!_deSel.Contains(id)) DePick(id, KeyModifiers.None);
            menu.Items.Clear(); var folder = DesktopRules.IsFolder(id); var one = _deSel.Count == 1; var large = _deSel.All(_settings.DesktopLook.Large.Contains);
            if (one && !folder) menu.Items.Add(DeItem("de-m-open", "Programm öffnen", () => _ = OpenDeskIcon(id)));
            if (one) menu.Items.Add(DeItem("de-m-rename", "Umbenennen", DeFocusName, new KeyGesture(Key.F2)));
            menu.Items.Add(DeItem("de-m-large", "Doppelte Größe", () => DeSetLarge(!large), check: large));
            if (!one) menu.Items.Add(DeItem("de-m-group", "In einen Ordner legen", DeGroupSelection, new KeyGesture(Key.G, KeyModifiers.Control)));
            if (one && folder) menu.Items.Add(DeItem("de-m-dissolve", "Ordner auflösen", () => DeDissolve(id)));
            if (_deSel.Where(DeCanPin).ToList() is { Count: > 0 } pin) { var all = pin.All(_settings.PinnedStudios.Contains); menu.Items.Add(DeItem("de-m-pin", all ? DeUnpinLabel : DePinLabel, () => DePin(pin, !all))); }
            menu.Items.Add(new Separator());
            menu.Items.Add(DeItem("de-m-remove", "Vom Desktop entfernen", DeRemoveSelection, new KeyGesture(Key.Delete)));
        };
        menu.Items.Add(DeItem("de-m-rename", "Umbenennen", DeFocusName)); // wird beim Öffnen passend zur Auswahl gefüllt
        return menu;
    }

    /// <summary>Rechtsklick auf die freie Fläche der Vorschau.</summary>
    ContextMenu DeSurfaceMenu()
    {
        var menu = new ContextMenu();
        void Fill()
        {
            var l = _settings.DesktopLook; menu.Items.Clear();
            menu.Items.Add(new MenuItem { Name = "de-s-size", Header = "Symbolgröße", ItemsSource = DesktopLook.Sizes.Select(s => DeItem("de-s-size-" + s, DeSizeName(s), () => DeSetSize(s), check: l.Size == s)).ToList() });
            menu.Items.Add(DeItem("de-s-labels", "Beschriftung zeigen", () => DeSetLabels(!l.Labels), check: l.Labels));
            menu.Items.Add(DeItem("de-s-auto", "Automatisch anordnen", () => DeSetAuto(!l.Auto), check: l.Auto));
            menu.Items.Add(DeItem("de-s-grid", "Am Raster ausrichten", () => DeSetGrid(!l.Grid), enabled: !l.Auto, check: l.Grid || l.Auto));
            menu.Items.Add(DeItem("de-s-sort", "Nach Namen sortieren", DeSortByName, enabled: _settings.DesktopIcons.Count > 1));
            menu.Items.Add(new Separator());
            menu.Items.Add(DeItem("de-s-undo", "Rückgängig", DesktopUndo, new KeyGesture(Key.Z, KeyModifiers.Control), DesktopCanUndo));
            menu.Items.Add(DeItem("de-s-redo", "Wiederholen", DesktopRedo, new KeyGesture(Key.Y, KeyModifiers.Control), DesktopCanRedo));
        }
        Fill(); menu.Opening += (_, _) => Fill();
        return menu;
    }

    /// <summary>Menüleiste in der Titelleiste (Datei, Bearbeiten, Ansicht) – dieselben Befehle wie Knöpfe, Tasten und Rechtsklick.</summary>
    List<MenuTop> DeskEditorMenus()
    {
        DesktopLook L() => _settings.DesktopLook;
        return
        [
            new(ProgramMenu.Datei, [new("de-x-show", "Desktop zeigen", () => Show("start")), new("de-x-look", "Hintergrund und Stil ändern …", () => Show("settings")), MenuCmd.Separator, new("de-x-reset", "Zurück auf Werk …", DeAskReset)]),
            new(ProgramMenu.Bearbeiten, [new("de-x-undo", "Rückgängig", DesktopUndo, ProgramMenu.Keys.Rueckgaengig, () => DesktopCanUndo), new("de-x-redo", "Wiederholen", DesktopRedo, ProgramMenu.Keys.Wiederholen, () => DesktopCanRedo), MenuCmd.Separator,
                new("de-x-all", "Alle Symbole auswählen", DeSelectAll, ProgramMenu.Keys.AllesMarkieren), new("de-x-group", "In einen Ordner legen", DeGroupSelection, "Strg+G", () => _deSel.Count > 1),
                new("de-x-rename", "Umbenennen", DeFocusName, "F2", () => _deSel.Count == 1), new("de-x-remove", "Vom Desktop entfernen", DeRemoveSelection, "Entf", () => _deSel.Count > 0)]),
            new(ProgramMenu.Ansicht, [new("de-x-size", "Symbolgröße", Sub: [.. DesktopLook.Sizes.Select(s => new MenuCmd("de-x-size-" + s, DeSizeName(s), () => DeSetSize(s), Checked: () => L().Size == s))]),
                new("de-x-labels", "Beschriftung zeigen", () => DeSetLabels(!L().Labels), Checked: () => L().Labels), new("de-x-auto", "Automatisch anordnen", () => DeSetAuto(!L().Auto), Checked: () => L().Auto),
                new("de-x-grid", "Am Raster ausrichten", () => DeSetGrid(!L().Grid), Enabled: () => !L().Auto, Checked: () => L().Grid || L().Auto), new("de-x-sort", "Nach Namen sortieren", DeSortByName, Enabled: () => _settings.DesktopIcons.Count > 1)]),
        ];
    }
}
