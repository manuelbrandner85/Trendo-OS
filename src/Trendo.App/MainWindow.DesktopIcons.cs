using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Shell;

namespace Trendo.App;

/// <summary>Wunsch 27.10.2026: Der Desktop ist standardmäßig aufgeräumt – keine Symbole. Studios, Programme und Systemmodule legt man sich selbst
/// auf den Desktop (Rechtsklick „Symbol hinzufügen“, im Startmenü „Auf den Desktop“) und nimmt sie wieder weg. Die Symbole sehen aus wie bisher
/// (Bildkacheln der Studios, Module mit ihrem Farbsymbol). Gleiches Aussehen nutzt die Handy-App.</summary>
public partial class MainWindow
{
    /// <summary>Kernfunktionen von Trendo, die man wie Apps auf den Desktop legen kann (Schlüssel „page:…“).</summary>
    internal static readonly (string Key, string Title, string Sub, string Icon, string C1, string C2)[] SystemModules =
    [
        ("ki", "Trendo KI", "Verstehen, planen, erstellen", Mdi.StarFourPoints, "#8FD8FF", "#2F86F6"),
        ("ki-rollen", "Agenten-Zentrale", "12 Rollen, Teams, Aufgaben", Mdi.RobotHappy, "#9CF5A8", "#22B35E"),
        ("ablaeufe", "Abläufe", "Schritte automatisch ausführen", Mdi.Tools, "#FFD39A", "#F08A3C"),
        ("ki-wissen", "Wissen & Gedächtnis", "Eigene Dokumente, Kontext", Mdi.Brain, "#C7A6FF", "#7C4DFF"),
        ("components", "Programme", "Vollpaket, ohne Download", Mdi.Apps, "#7FD3FF", "#3F6BFF"),
        ("ki-quellen", "Freie Quellen", "Kostenlose Modelle & Assets", Mdi.Magnify, "#8FB8FF", "#3D5BFF"),
        ("dev", "Code & GitHub", "Projekte, Versionen", Mdi.CodeTags, "#ECEFF1", "#90A4AE"),
        ("approvals", "Freigaben", "Du entscheidest vorher", Mdi.ShieldCheck, "#9CF5A8", "#15803D"),
        ("ressourcen", "Ressourcen", "Leistung gezielt verteilen", Mdi.ChartLine, "#FF8A80", "#E53935"),
        ("handy", "Handy-Verbindung", "Dateien, Bildschirm, Trendo am Handy", Mdi.Cellphone, "#80DEEA", "#00838F"),
    ];

    string _deskIconQuery = "";

    void InitDesktopIcons()
    {
        _showMap["desktop-symbole"] = DesktopEditorView;
        if (!ExtraPages.Any(p => p.Key == "desktop-symbole")) ExtraPages.Add(("Desktop-Symbole", "desktop-symbole", ["desktop", "symbol", "symbole", "verknüpfung", "kachel", "aufräumen", "desktop einrichten", "startbildschirm", "ordner", "raster", "anheften"]));
    }

    /// <summary>Liegt das Symbol auf dem Desktop – direkt oder in einem Ordner?</summary>
    public bool OnDesktop(string id) => DesktopRules.On(_settings.DesktopIcons, _settings.DesktopLook, id);

    /// <summary>Symbol auf den Desktop legen oder wegnehmen (Studio-ID oder „page:Schlüssel“).</summary>
    public void SetOnDesktop(string id, bool on)
    {
        if (on == OnDesktop(id)) return; // unverändert: kein zweites Symbol, kein leerer Rückgängig-Schritt
        DeskChange(on ? "Hinzugefügt: " + DeskTitle(id) : "Vom Desktop genommen: " + DeskTitle(id),
            () => { if (on) DesktopRules.Add(_settings.DesktopIcons, _settings.DesktopLook, id); else DesktopRules.Remove(_settings.DesktopIcons, _settings.DesktopLook, [id]); });
    }

    /// <summary>Echten Desktop neu aufbauen – Änderungen aus Editor, Startmenü oder Handy sind sofort zu sehen.</summary>
    void RefreshDesktop()
    {
        if (CurrentView != "start" && _deskHost.Children.Count == 0) return;
        _deskHost.Children.Clear(); _deskHost.Children.Add(SafeView("start"));
        ApplyShellAccessibility();
        _ui.Post(() => { if (_calmShell) CalmLook.Apply(_deskHost); }, Avalonia.Threading.DispatcherPriority.Loaded);
        // „Studio Manager“ rechts zeigt denselben Stand (gleicher Wert löst nichts aus)
        if (_rightCol is { } rc)
            foreach (var sw in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(rc).OfType<ToggleSwitch>())
                if (sw.Name?.StartsWith("mgr-", StringComparison.Ordinal) == true) sw.IsChecked = OnDesktop(sw.Name[4..]);
    }

    /// <summary>Name, der auf dem Desktop steht: der eigene Name, sonst der des Programms.</summary>
    internal string DeskTitle(string id) => _settings.DesktopLook.Names.GetValueOrDefault(id) ?? DeskIconInfo(id)?.Title ?? id;

    /// <summary>Ein Symbol öffnen (Programm, Systemseite, App) – derselbe Weg für Desktop und Ordner.</summary>
    async Task OpenDeskIcon(string id)
    {
        if (id.StartsWith("page:", StringComparison.Ordinal)) Show(id[5..]);
        else if (id.StartsWith("app:", StringComparison.Ordinal)) OpenWebApp(id[4..]);
        else await OpenStudio(id, DeskIconInfo(id)?.Title ?? id);
    }

    static string DeskKey(string id) => id.Replace(':', '-');

    (string Title, string Sub)? DeskIconInfo(string id)
    {
        if (DesktopRules.IsFolder(id))
            return DesktopRules.Folder(_settings.DesktopLook, id) is { } fo ? (fo.Name, fo.Items.Count(i => DeskIconInfo(i) is not null) is var n && n == 1 ? "1 Programm" : $"{n} Programme") : null;
        if (id.StartsWith("app:", StringComparison.Ordinal))
            return WebApps.Get(id[4..]) is { } wa && WebAppInstalled(wa.Id) ? (wa.Name, "App") : null;
        if (id.StartsWith("page:", StringComparison.Ordinal))
            return SystemModules.FirstOrDefault(m => "page:" + m.Key == id) is { Title: not null } m ? (m.Title, m.Sub) : null;
        if (FeaturedStudios.FirstOrDefault(f => f.Id == id) is { Id: not null } f) return (StudioCatalog.NameOf(f.Id, f.Title), f.Sub);
        return StudioCatalog.For(id) is { } info ? (info.Name, info.Sentence) : _studios.FirstOrDefault(s => s.Id == id) is { } s ? (s.Name, "") : null;
    }

    /// <summary>Aussehen eines Symbols wie auf dem Desktop: Studios als Bildkachel (Bild, Verlauf), Module mit Farbsymbol.</summary>
    Control DeskIconFace(string id, bool label, double iconSize = 30)
    {
        if (DesktopRules.IsFolder(id)) return DeskFolderFace(id, label, iconSize);
        if (id.StartsWith("app:", StringComparison.Ordinal) && WebApps.Get(id[4..]) is { } wa)
        {
            // Original-Symbol als Glas-Kachel mittig auf dunklem Grund – der Name steht darunter frei
            if (WebAppIcons.Cached(_core.DataRoot, wa.Id) is not null)
                return new Border { Background = new RadialGradientBrush { GradientStops = { new GradientStop(Color.Parse("#33" + wa.C2.TrimStart('#')), 0), new GradientStop(Color.Parse("#1C1C20"), 1) } },
                    Child = new Border { Margin = new Thickness(0, 0, 0, label ? 32 : 0), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = WebAppTile(wa, iconSize * 1.2) } };
            return WebAppFace(wa, iconSize * 1.3);
        }
        // T-0816c (D3): „Schlicht“ (Standard) – Linien-Symbol hellgrau auf ruhiger Graphitfläche, kein Foto, kein Verlauf. Web-Apps behalten ihr Original-Zeichen (oben).
        if (!FotoSymbole)
        {
            var mod = id.StartsWith("page:", StringComparison.Ordinal) ? SystemModules.FirstOrDefault(x => "page:" + x.Key == id) : default;
            var glyph = mod.Key is not null ? Ico(mod.Icon, iconSize, CalmInk) : CalmGlyph(id, iconSize);
            glyph.HorizontalAlignment = label ? HorizontalAlignment.Left : HorizontalAlignment.Center;
            glyph.VerticalAlignment = label ? VerticalAlignment.Top : VerticalAlignment.Center;
            if (label) glyph.Margin = new Thickness(10, 10, 0, 0);
            return new Border { Name = "desk-face-schlicht", Background = GraphiteTile, Child = glyph };
        }
        if (id.StartsWith("page:", StringComparison.Ordinal) && SystemModules.FirstOrDefault(m => "page:" + m.Key == id) is { Key: not null } m)
            return new Border { Background = new RadialGradientBrush { GradientStops = { new GradientStop(Color.Parse("#2B4C86"), 0), new GradientStop(Color.Parse("#262626"), 1) } },
                Child = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 4, Children = { Chip(m.Icon, m.C1, m.C2, iconSize * 1.4, 0.58) } } };
        var face = new Grid { ClipToBounds = true };
        if (StudioPicture(id) is { } pic) face.Children.Add(new Image { Source = pic, Stretch = Stretch.UniformToFill });
        else
        {
            face.Children.Add(new Border { Background = Grad("#1A3A6B", "#222222") });
            if (IconFor(id, iconSize) is { } ico) { ico.HorizontalAlignment = HorizontalAlignment.Center; ico.VerticalAlignment = VerticalAlignment.Center; face.Children.Add(ico); }
        }
        face.Children.Add(new Border { Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0.35, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Color.Parse("#000D0D0F"), 0), new GradientStop(Color.Parse(label ? "#E60D0D0F" : "#660D0D0F"), 1) } } });
        return face;
    }

    /// <summary>Die Symbole auf dem Desktop – oder, wenn keine da sind, ein dezenter Hinweis.</summary>
    Control DesktopIconsPanel()
    {
        var ids = _settings.DesktopIcons.Where(i => DeskIconInfo(i) is not null).ToList();
        if (ids.Count == 0)
        {
            // T-0816 (D13): dezente Leerfläche – ein kurzer Satz und ein leiser Knopf; die ausführliche Erklärung steht im Hinweis
            var add = Flat("desk-add-hint", new TextBlock { Text = "Symbol hinzufügen", Foreground = Text, FontSize = 12, TextDecorations = TextDecorations.Underline }, "Symbol hinzufügen");
            add.Padding = new Thickness(4, 2); add.Click += (_, _) => Show("desktop-symbole");
            const string how = "Symbole legst du dir selbst hierher – mit Rechtsklick auf den Desktop oder im Startmenü „Auf den Desktop“.";
            ToolTip.SetTip(add, how);
            var empty = new Border { Name = "desk-empty", Margin = new Thickness(0, 2, 0, 8), HorizontalAlignment = HorizontalAlignment.Center, Opacity = ThemeIsLight ? 1 : 0.8,
                Child = AufBild("desk-empty-grund", new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = {
                    new TextBlock { Text = "Noch keine Symbole auf dem Desktop.", Foreground = Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center },
                    add } }, default) };
            ToolTip.SetTip(empty, how);
            return empty;
        }
        var wrap = DeskPanel("desk-icons");
        foreach (var id in ids)
        {
            var (title, sub) = (DeskTitle(id), DeskIconInfo(id)!.Value.Sub);
            var module = id.StartsWith("page:", StringComparison.Ordinal);
            var webApp = id.StartsWith("app:", StringComparison.Ordinal);
            var t = new Button { Name = module ? "module-" + id[5..] : webApp ? "app-" + id[4..] : "tile-" + DeskKey(id), Margin = new Thickness(4), Padding = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch, CornerRadius = new CornerRadius(10), ClipToBounds = true,
                Background = Brushes.Transparent, BorderBrush = EdgeLit, BorderThickness = new Thickness(1), Content = DeskTileContent(id) };
            t.SetValue(DeskIconPanel.IconIdProperty, id); t.SetValue(DeskIconPanel.LargeProperty, _settings.DesktopLook.Large.Contains(id));
            Avalonia.Automation.AutomationProperties.SetName(t, DesktopRules.IsFolder(id) ? $"Ordner {title}, {sub}" : title); ToolTip.SetTip(t, sub.Length > 0 ? $"{title} – {sub}" : title);
            var sid = id;
            t.Click += async (_, _) => { if (DesktopRules.IsFolder(sid)) OpenDeskFolder(sid, t); else await OpenDeskIcon(sid); };
            t.ContextMenu = DeskIconMenu(sid);
            Hover(t); wrap.Children.Add(t);
        }
        var panel = Glass2(new StackPanel { Children = { wrap } }, 10);
        panel.Name = "widget-desktop-icons";
        return panel;
    }

    /// <summary>T-0828c: Fläche der Symbole im aktuellen Stil – mit Raster, Größe und freien Plätzen aus den Einstellungen. Gilt für Desktop und Vorschau im Editor.</summary>
    DeskIconPanel DeskPanel(string name)
    {
        var l = _settings.DesktopLook; var f = l.Factor(); var places = l.Places.GetValueOrDefault(_style);
        return OsStyle
            ? new DeskIconPanel { Name = name, Vertical = true, FromRight = _style == "mac", CellW = 94 * f, CellH = 96 * f, Lines = Math.Max(1, (int)(760 / (96 * f))), Auto = l.Auto, Snap = l.Grid, Places = places,
                HorizontalAlignment = _style == "mac" ? HorizontalAlignment.Right : HorizontalAlignment.Left }
            : new DeskIconPanel { Name = name, CellW = 158 * f, CellH = 92 * f, Auto = l.Auto, Snap = l.Grid, Places = places };
    }

    /// <summary>Inhalt einer Desktop-Kachel im Trendo-Stil (Bild oder Symbol, Name, Unterzeile).</summary>
    Grid DeskTileContent(string id)
    {
        var l = _settings.DesktopLook; var large = l.Large.Contains(id); var k = l.Factor() * (large ? 1.8 : 1);
        var face = new Grid { Children = { DeskIconFace(id, l.Labels, (FotoSymbole ? 30 : 22) * k) } };
        if (!l.Labels) return face;
        // T-0816c (D3): auf der Graphitfläche („Schlicht“) Schrift in Seitenfarben – über Fotos bleibt sie hell (Lesbarkeit über dem Bild)
        var photoFace = !DesktopRules.IsFolder(id) && (FotoSymbole || id.StartsWith("app:", StringComparison.Ordinal));
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 0, 6, 6), Children = {
            new TextBlock { Text = DeskTitle(id), Foreground = photoFace ? Brushes.White : Text, FontSize = Schrift.Hilfe, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis } } };
        // „Klein“: nur der Name – für zwei Zeilen neben dem Symbol ist die Kachel zu niedrig
        if (large || l.Size != "klein") text.Children.Add(new TextBlock { Text = DeskIconInfo(id)?.Sub ?? "", Foreground = photoFace ? Brush.Parse("#C9D6EA") : Muted, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis });
        face.Children.Add(text);
        return face;
    }

    /// <summary>Ordner-Kachel: bis zu vier kleine Symbole des Inhalts auf ruhiger Fläche.</summary>
    Control DeskFolderFace(string id, bool label, double size)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = label ? HorizontalAlignment.Left : HorizontalAlignment.Center, VerticalAlignment = label ? VerticalAlignment.Top : VerticalAlignment.Center, Margin = label ? new Thickness(10, 8, 0, 0) : default };
        foreach (var i in (DesktopRules.Folder(_settings.DesktopLook, id)?.Items ?? []).Where(i => DeskIconInfo(i) is not null).Take(4))
            row.Children.Add(new Border { Width = size * 1.1, Height = size * 1.1, CornerRadius = new CornerRadius(size * 0.25), ClipToBounds = true, BorderBrush = Edge, BorderThickness = new Thickness(1), Child = DeskIconFace(i, false, size * 0.6) });
        return new Border { Name = "desk-face-ordner", Background = GraphiteTile, Child = row };
    }

    /// <summary>Rechtsklick auf ein Symbol des Desktops.</summary>
    ContextMenu DeskIconMenu(string id)
    {
        var rm = new MenuItem { Name = "desk-remove-" + DeskKey(id), Header = "Vom Desktop entfernen" }; rm.Click += (_, _) => SetOnDesktop(id, false);
        var edit = new MenuItem { Name = "desk-edit-" + DeskKey(id), Header = "Desktop einrichten …" }; edit.Click += (_, _) => { DeskSelect(id); Show("desktop-symbole"); };
        var menu = new ContextMenu();
        if (DesktopRules.IsFolder(id))
        {
            var un = new MenuItem { Name = "desk-dissolve-" + DeskKey(id), Header = "Ordner auflösen" };
            un.Click += (_, _) => DeskChange("Ordner aufgelöst: " + DeskTitle(id), () => DesktopRules.Dissolve(_settings.DesktopIcons, _settings.DesktopLook, id));
            menu.Items.Add(un);
        }
        menu.Items.Add(rm); menu.Items.Add(edit);
        return menu;
    }

    /// <summary>Ordner auf dem Desktop öffnen: ein Klappfeld mit den Symbolen; ein Klick startet das Programm.</summary>
    void OpenDeskFolder(string id, Control at)
    {
        if (DesktopRules.Folder(_settings.DesktopLook, id) is not { } f) return;
        var wrap = new WrapPanel { Name = "desk-folder-items", MaxWidth = 432 };
        var fly = new Flyout { Placement = PlacementMode.Bottom, Content = new StackPanel { Name = "desk-folder-open", Spacing = 8, Children = {
            new TextBlock { Text = f.Name, Foreground = Text, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold, Margin = new Thickness(4, 0) }, wrap } } };
        foreach (var i in f.Items.Where(i => DeskIconInfo(i) is not null).ToList())
        {
            var sid = i; var name = DeskTitle(i);
            var b = new Button { Name = "desk-in-" + DeskKey(i), Width = 100, Height = 92, Margin = new Thickness(4), Padding = new Thickness(4), Background = Brushes.Transparent, BorderThickness = new Thickness(0), CornerRadius = new CornerRadius(8),
                HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Top,
                Content = new StackPanel { Spacing = 5, Children = {
                    new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(10), ClipToBounds = true, BorderBrush = Edge, BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Center, Child = DeskIconFace(i, false, 22) },
                    new TextBlock { Text = name, Foreground = Text, FontSize = Schrift.Hilfe, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis } } } };
            Avalonia.Automation.AutomationProperties.SetName(b, name); ToolTip.SetTip(b, name);
            b.Click += async (_, _) => { fly.Hide(); await OpenDeskIcon(sid); };
            var take = new MenuItem { Name = "desk-takeout-" + DeskKey(i), Header = "Aus dem Ordner nehmen" };
            take.Click += (_, _) => { fly.Hide(); DeskChange($"„{name}“ aus dem Ordner genommen.", () => DesktopRules.TakeOut(_settings.DesktopIcons, _settings.DesktopLook, id, sid)); };
            b.ContextMenu = new ContextMenu { Items = { take } };
            wrap.Children.Add(b);
        }
        _deskFolderFlyout = fly;
        fly.ShowAt(at);
    }
    Flyout? _deskFolderFlyout;
    /// <summary>Tests: Inhalt des zuletzt geöffneten Ordners.</summary>
    internal Control? DeskFolderContentForTests => _deskFolderFlyout is { IsOpen: true } f ? f.Content as Control : null;
}
