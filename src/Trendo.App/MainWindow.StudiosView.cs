using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Trendo.Core;

namespace Trendo.App;

/// <summary>T-0218: „Alle Studios“ nach Referenzbild 2 – Eingabezeile, Bereichs-Chips, Bildkarten je Studio (lokal mit KI erzeugt),
/// Systemmodule, aktuelle Projekte und rechts KI, Geräte, KI-Team und GitHub. Nur echte Zustände.</summary>
public partial class MainWindow
{
    private double? _lastCpu, _lastRam;
    private static readonly Dictionary<string, Bitmap?> StudioPictures = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Kartenbild aus Assets/studios/&lt;ID&gt;.jpg (Herkunft docs/design/STUDIOBILDER.json); fehlt es, bleibt die Farbfläche.</summary>
    internal static Bitmap? StudioPicture(string id)
    {
        lock (StudioPictures)
        {
            if (StudioPictures.TryGetValue(id, out var cached)) return cached;
            Bitmap? bmp = null;
            try { using var st = AssetLoader.Open(new Uri($"avares://TrendoOS/Assets/studios/{id}.jpg")); bmp = Bitmap.DecodeToWidth(st, 384); }
            catch (Exception ex) when (ex is FileNotFoundException or IOException or ArgumentException or InvalidOperationException) { bmp = null; }
            StudioPictures[id] = bmp;
            return bmp;
        }
    }

    private Control StudiosView()
    {
        var list = _studios.Where(StudioHit).ToList();
        var main = new StackPanel { Spacing = 12 };

        // Bereichs-Chips (Filter)
        var filters = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        void ChipFilter(string? area, string label)
        {
            var on = string.IsNullOrWhiteSpace(area) ? string.IsNullOrWhiteSpace(_studioFilter) : string.Equals(_studioFilter, area, StringComparison.OrdinalIgnoreCase);
            var b = new Button { Name = "studio-filter-" + StudioFilterId(area), Content = label, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(10, 4), CornerRadius = new CornerRadius(4), FontSize = 12, Foreground = on ? OnAccent : Text,
                Background = on ? Accent : Brushes.Transparent, BorderBrush = Edge, BorderThickness = new Thickness(on ? 0 : 1) };
            b.Click += (_, _) => { _studioFilter = string.IsNullOrWhiteSpace(area) ? null : area; _studioQuery = ""; Show("studios"); };
            filters.Children.Add(b);
        }
        ChipFilter(null, "Alle");
        foreach (var area in StudioCatalog.Areas) ChipFilter(area, $"{area} ({_studios.Count(s => StudioCatalog.For(s.Id)?.Area == area && StudioCatalog.InOverview(s.Id))})");
        main.Children.Add(filters);

        // Kopf „Studios“ mit Suche
        // E11 (T-0616): ein Suchfeld je Seite – Tippen filtert die Studios sofort, Enter sucht auch in Seiten, Projekten und Dateien (früher zwei Felder)
        var search = new TextBox { Name = "txt-studio-search", Text = _studioQuery, PlaceholderText = "Studio oder Aufgabe suchen – Enter sucht überall", Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Text, FontSize = 13, MinWidth = 300 };
        search.KeyDown += (_, e) => { if (e.Key == Key.Enter && (search.Text ?? "").Trim() is { Length: > 0 } q) { e.Handled = true; _query = q; Show("suche"); } };
        ToolTip.SetTip(search, "Tippen filtert die Studios, Enter sucht zusätzlich in Seiten, Projekten und Dateien");
        search.TextChanged += (_, _) =>
        {
            if (_studioRebuild > 0) return;
            var next = search.Text ?? "";
            if (next == _studioQuery) return;
            _studioQuery = next;
            _studioRebuild++;
            try { Show("studios"); }
            finally { _studioRebuild--; }
        };
        var count = new TextBlock { Name = "studios-count", Foreground = Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 2, 0, 0),
            Text = _studios.Count == 0 ? "Die Studio-Liste wurde nicht gefunden." : string.IsNullOrWhiteSpace(_studioFilter) && _studioQuery.Trim().Length == 0 ? $"{list.Count} Studios – alle kreativen und technischen Studios auf einen Blick" : $"{list.Count} Studios in dieser Ansicht" };
        if (_studios.Count == 0) count.Foreground = Brushes.OrangeRed;
        var searchBox = new Border { CornerRadius = new CornerRadius(10), BorderBrush = Edge, BorderThickness = new Thickness(1), Background = Brush.Parse(C("#55393939", "#CCFFFFFF")), Padding = new Thickness(10, 4),
            Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { Ico(Mdi.Magnify, 14, Muted), search } } };
        main.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto"), Children = {
            Ico(Mdi.ViewGridOutline, 20, Text), Pos(new TextBlock { Text = "Studios", Foreground = Text, FontSize = 19, FontWeight = FontWeight.SemiBold, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }, 1),
            Pos(count, 2), Pos(searchBox, 3) } });

        // Zuletzt benutzt: nur ohne Suche und Filter, aus dem vorhandenen Verlauf
        if (string.IsNullOrWhiteSpace(_studioFilter) && _studioQuery.Trim().Length == 0)
        {
            var recent = _settings.RecentPages.Select(k => _studios.FirstOrDefault(s => PageForStudio(s.Id) == k)).OfType<StudioEntry>().Where(s => !StudioCatalog.Removed.Contains(s.Id)).DistinctBy(s => s.Id)
                .Take(ProgramLevel == Trendo.Core.Programs.UserLevel.Einfach ? 4 : 6).ToList(); // T-0821a: „Einfach“ zeigt vier statt sechs Karten – die Übersicht bleibt unter 400 Wörtern
            if (recent.Count > 0)
            {
                var rw = new WrapPanel { Name = "studios-recent" };
                foreach (var st in recent) rw.Children.Add(StudioCard(st));
                main.Children.Add(new StackPanel { Spacing = 4, Children = { new TextBlock { Name = "studios-recent-head", Text = "Zuletzt benutzt", Foreground = Muted, FontSize = 12, FontWeight = FontWeight.SemiBold, Margin = new Thickness(2, 4, 0, 0) }, rw } });
            }
        }

        // Bildkarten, nach Bereichen gruppiert
        var groups = list.GroupBy(s => StudioCatalog.For(s.Id)?.Area ?? "Weitere")
            .OrderBy(g => Array.IndexOf(StudioCatalog.Areas, g.Key) is var k && k < 0 ? 99 : k).ToList();
        // V9 (T-0663): in „Einfach“ ohne Suche und Filter zuerst „Zuletzt benutzt“ und je Bereich eine Kachel – ein Klick zeigt die Studios des Bereichs
        if (ProgramLevel == Trendo.Core.Programs.UserLevel.Einfach && string.IsNullOrWhiteSpace(_studioFilter) && _studioQuery.Trim().Length == 0 && list.Count > 0)
        {
            filters.IsVisible = false;
            var tiles = new WrapPanel { Name = "studio-areas" };
            foreach (var g in groups)
            {
                var area = g.Key;
                var names = StudioCatalog.Sorted(g, s => s.Id, s => s.Name).Select(s => StudioCatalog.For(s.Id)?.Name ?? s.Name).ToList();
                var tile = new Button { Name = "studio-area-tile-" + StudioFilterId(area), Width = 280, Margin = new Thickness(0, 0, 10, 10), Padding = new Thickness(14, 10), CornerRadius = new CornerRadius(8),
                    Background = TileBg, BorderBrush = Edge, BorderThickness = new Thickness(1), HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Content = new StackPanel { Spacing = 3, Children = {
                        new TextBlock { Text = $"{area} ({names.Count})", Foreground = Text, FontSize = 14, FontWeight = FontWeight.SemiBold },
                        new TextBlock { Text = string.Join(", ", names.Take(3)) + (names.Count > 3 ? " …" : ""), Foreground = Muted, FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis } } } };
                ToolTip.SetTip(tile, "Alle Studios: " + string.Join(", ", names));
                tile.Click += (_, _) => { _studioFilter = area; _studioQuery = ""; Show("studios"); };
                tiles.Children.Add(tile);
            }
            main.Children.Add(new StackPanel { Spacing = 4, Children = { new TextBlock { Name = "studio-areas-head", Text = "Bereiche", Foreground = Muted, FontSize = 12, FontWeight = FontWeight.SemiBold, Margin = new Thickness(2, 4, 0, 0) }, tiles } });
            groups = [];
        }
        foreach (var g in groups)
        {
            var head = new TextBlock { Name = "studio-area-" + g.Key, Text = g.Key, Foreground = Muted, FontSize = 12, FontWeight = FontWeight.SemiBold, Margin = new Thickness(2, 4, 0, 0) };
            var section = new StackPanel { Spacing = 4, Children = { head } };
            foreach (var sub in StudioCatalog.Sorted(g, s => s.Id, s => s.Name).GroupBy(s => StudioCatalog.SubAreas.GetValueOrDefault(s.Id, "")))
            {
                if (sub.Key.Length > 0) section.Children.Add(new TextBlock { Name = "studio-sub-" + sub.Key, Text = sub.Key, Foreground = Muted, FontSize = 11, Margin = new Thickness(2, 2, 0, 0), Opacity = 0.85 });
                var wrap = new WrapPanel();
                foreach (var st in sub) wrap.Children.Add(StudioCard(st));
                section.Children.Add(wrap);
            }
            main.Children.Add(section);
        }
        if (list.Count == 0 && _studios.Count > 0) main.Children.Add(P("Kein Studio passt zu dieser Suche.", Text));

        main.Children.Add(SystemModulesRow());
        main.Children.Add(RecentProjectsRow());

        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("*,290") };
        body.Children.Add(main);
        var side = StudiosSide(); side.Margin = new Thickness(16, 0, 0, 0); Grid.SetColumn(side, 1); body.Children.Add(side);
        return Page("Alle Studios", body);
    }

    /// <summary>Bildkarte: KI-Bild, Studio-Symbol, Name und Satz; Klick öffnet das Studio im eigenen Fenster.</summary>
    private Button StudioCard(StudioEntry st)
    {
        var info = StudioCatalog.For(st.Id);
        var name = info?.Name ?? st.Name;
        var si = StudioIcons.For(st.Id);
        // S1 (13.11.2026): Bild bleibt, aber ohne Farbschleier; Symbol, Name und Satz stehen darunter auf ruhiger Fläche
        var layers = new Grid { Height = 92, ClipToBounds = true };
        if (StudioPicture(st.Id) is { } pic)
            layers.Children.Add(new Image { Source = pic, Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        else
            layers.Children.Add(new Border { Background = Brush.Parse(C("#FF2C2D31", "#FFEDEEF1")) });
        var badge = Badge(st); badge.Margin = new Thickness(0);
        layers.Children.Add(new Border { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 6, 6, 0), CornerRadius = new CornerRadius(3), Padding = new Thickness(5, 1),
            Background = Brush.Parse("#CC1A1B1E"), IsVisible = badge.IsVisible, Child = badge });
        var chip = si is null ? new Border { Width = 22, Height = 22 } : Chip(si.Path, si.C1, si.C2, 22, 0.62);
        chip.Name = "studio-icon-" + st.Id; chip.VerticalAlignment = VerticalAlignment.Top;
        // T-0821k4: lange Titel in zwei Zeilen; die zweite nimmt den Platz des Satzes (der steht im Hinweis), damit die Kachel gleich hoch bleibt und nichts verschiebt
        var titel = new TextBlock { Text = name, Foreground = Text, FontSize = 12.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis };
        var satz = new TextBlock { Text = info?.Sentence ?? "", Foreground = Muted, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis };
        titel.SizeChanged += (_, _) => { if (satz.IsVisible && titel.TextLayout.TextLines is { Count: > 1 } z) { titel.LineHeight = (z[0].Height + 1 + satz.DesiredSize.Height) / 2; satz.IsVisible = false; } }; // zwei Zeilen = Höhe von Titel, Abstand und Satz, in jeder Schrift
        var text = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Margin = new Thickness(8, 7, 8, 8), Children = {
            chip,
            Pos(new StackPanel { Margin = new Thickness(8, 0, 0, 0), Spacing = 1, Children = { titel, satz } }, 1) } };
        var card = new Button { Name = "studio-card-" + st.Id, Width = 190, Padding = new Thickness(0), Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(6), ClipToBounds = true,
            Background = TileBg, BorderBrush = Edge, BorderThickness = new Thickness(1), HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch,
            Content = new Border { CornerRadius = new CornerRadius(5), ClipToBounds = true, Child = new StackPanel { Children = { layers, text } } } };
        Avalonia.Automation.AutomationProperties.SetName(card, name);
        ToolTip.SetTip(card, info is null ? name : $"{name} – {info.Sentence}");
        var sid = st.Id;
        card.Click += async (_, _) => await OpenStudio(sid, name);
        Hover(card);
        return card;
    }

    /// <summary>Kernfunktionen von Trendo als eigene Reihe (öffnen die echten Studios).</summary>
    private Control SystemModulesRow()
    {
        var wrap = new WrapPanel();
        foreach (var id in new[] { "CORE-02", "CORE-03", "SYS-05", "CORE-10", "X-06", "X-05" })
        {
            var info = StudioCatalog.For(id); if (info is null) continue;
            var icon = StudioIcons.For(id) is { } si ? Chip(si.Path, si.C1, si.C2, 34, 0.6) : Chip(Mdi.Apps, "#42A5F5", "#1565C0", 34, 0.6);
            var b = new Button { Name = "sysmod-" + id, Width = 228, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(10, 8), CornerRadius = new CornerRadius(10), Background = Brush.Parse(C("#99292929", "#E6FFFFFF")), BorderBrush = Edge, BorderThickness = new Thickness(1),
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Content = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { icon, Pos(new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Children = {
                    new TextBlock { Text = info.Name, Foreground = Text, FontSize = 12.5, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                    new TextBlock { Text = info.Sentence, Foreground = Muted, FontSize = 10.5, TextTrimming = TextTrimming.CharacterEllipsis } } }, 1) } } };
            Avalonia.Automation.AutomationProperties.SetName(b, info.Name);
            var sid = id; var nm = info.Name;
            b.Click += async (_, _) => await OpenStudio(sid, nm);
            Hover(b); wrap.Children.Add(b);
        }
        return new StackPanel { Spacing = 6, Children = { Section2(Mdi.Apps, "Systemmodule", "Kernfunktionen von Trendo"), wrap } };
    }

    private Control RecentProjectsRow()
    {
        var wrap = new WrapPanel();
        var all = SmallOutline("studios-projects-all", "Alle Projekte anzeigen"); all.Click += (_, _) => Show("projects");
        var list = _core.Projects.List().OrderByDescending(p => p.CreatedAt).Take(5).ToList();
        if (list.Count == 0)
        {
            var first = new Button { Name = "studios-first-project", Content = "＋ Erstes Projekt anlegen", Padding = new Thickness(12, 6), Background = Accent, Foreground = OnAccent, CornerRadius = new CornerRadius(8) };
            first.Click += (_, _) => Show("projects");
            wrap.Children.Add(new StackPanel { Spacing = 6, Children = { P("Noch keine Projekte.", Text), first } });
        }
        foreach (var p in list)
        {
            var b = new Button { Name = "studios-project-" + p.Id, Width = 190, Height = 78, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(10, 8), CornerRadius = new CornerRadius(10), Background = Brush.Parse(C("#99292929", "#E6FFFFFF")), BorderBrush = Edge, BorderThickness = new Thickness(1),
                HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top,
                Content = new StackPanel { Spacing = 3, Children = { new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { Chip(Mdi.Folder, "#42A5F5", "#1565C0", 22), new TextBlock { Text = p.Name, Foreground = Text, FontSize = 12.5, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 130 } } },
                    new TextBlock { Text = $"Angelegt {p.CreatedAt:dd.MM.yyyy}", Foreground = Muted, FontSize = 10.5 } } } };
            Avalonia.Automation.AutomationProperties.SetName(b, p.Name);
            b.Click += (_, _) => Show("projects");
            wrap.Children.Add(b);
        }
        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { Section2(Mdi.Folder, "Aktuelle Projekte", "Zuletzt angelegt"), Pos(all, 1) } };
        return new StackPanel { Spacing = 6, Children = { head, wrap } };
    }

    private static Control Section2(string icon, string title, string sub) => new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = {
        Ico(icon, 18, Text), new TextBlock { Text = title, Foreground = Text, FontSize = 16, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center },
        new TextBlock { Text = sub, Foreground = Muted, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center } } };

    /// <summary>Rechte Spalte der Übersicht: KI, Geräte, KI-Team, GitHub – mit echten Zuständen.</summary>
    private Control StudiosSide()
    {
        var sp = new StackPanel { Spacing = 10 };
        Border Card(string name, string icon, string title, string? sub, Control body, Button? more = null)
        {
            var head = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = { Ico(icon, 17, Text) /* T-0816c (D3): einfarbig, Gold nur für aktiv/läuft */,
                Pos(new StackPanel { Margin = new Thickness(8, 0, 6, 0), Children = { new TextBlock { Text = title, Foreground = Text, FontSize = 14, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis } } }, 1) } };
            if (sub is not null) ((StackPanel)head.Children[1]).Children.Add(new TextBlock { Text = sub, Foreground = Muted, FontSize = 10.5, TextTrimming = TextTrimming.CharacterEllipsis }); // T-0821k4: nie unter den Knopf
            if (more is not null) head.Children.Add(Pos(more, 2));
            var b = new Border { Name = name, Background = Glass, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 10), Child = new StackPanel { Spacing = 8, Children = { head, body } } };
            return b;
        }
        Control Row(Control left, string title, string sub, string state, string stateColor) => new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = { left,
            Pos(new StackPanel { Margin = new Thickness(10, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = title, Foreground = Text, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis }, new TextBlock { Text = sub, Foreground = Muted, FontSize = 10.5, TextTrimming = TextTrimming.CharacterEllipsis } } }, 1),
            Pos(new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(6, 1), Background = Brush.Parse("#22" + stateColor.TrimStart('#')), VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = state, Foreground = SchriftFarbe(stateColor), FontSize = 10.5 } }, 2) } };

        // KI: lokal und kostenlos; bezahlte Dienste sind optional
        var kiMore = SmallOutline("studios-ki-open", "Öffnen"); kiMore.Click += (_, _) => Show("ki");
        var ki = new StackPanel { Spacing = 8, Children = {
            Row(Chip(Mdi.Brain, "#5C9DFF", "#283593", 30), "Lokale KI", _kiConnected ? KiModelName : "Kostenlos auf diesem PC", _kiConnected ? "Bereit" : "Nicht verbunden", _kiConnected ? "#4ADE80" : "#93A4C3"),
            Row(Chip(Mdi.CloudOutline, "#90A4AE", "#455A64", 30), "Online-KI", "Optional, eigener Schlüssel", "Optional", "#93A4C3"),
            Row(Chip(Mdi.ShieldCheck, "#66BB6A", "#1B5E20", 30), "Kosten", "Keine bezahlte KI nötig", "0 €", "#4ADE80") } };
        sp.Children.Add(Card("studios-side-ki", Mdi.Brain, "KI", "Kostenlos nutzbar", ki, kiMore));

        // Geräte: dieser PC mit echten Messwerten, weitere Geräte über „PC, Pi & Handy verbinden“
        var devMore = SmallOutline("studios-devices-open", "Alle anzeigen"); devMore.Click += (_, _) => Show("geraete");
        string Pct(double? v) => v is { } x ? $"{x:0} %" : "n. v.";
        var dev = new StackPanel { Spacing = 8, Children = {
            Row(Chip(Mdi.Monitor, "#42A5F5", "#1565C0", 30), "Dieser PC", $"CPU {Pct(_lastCpu)} · RAM {Pct(_lastRam)}", "Online", "#4ADE80") } };
        var link = new Button { Name = "studios-devices-connect", Content = "Raspberry Pi oder Handy verbinden …", Padding = new Thickness(8, 3), FontSize = 11, Background = Brushes.Transparent, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6) };
        link.Click += async (_, _) => await OpenStudio("CORE-04", StudioCatalog.NameOf("CORE-04", "PC, Pi & Handy verbinden"));
        dev.Children.Add(link);
        sp.Children.Add(Card("studios-side-devices", Mdi.Monitor, "Geräte", null, dev, devMore));

        // KI-Team: die echten Rollen des Agenten-Centers
        var teamMore = SmallOutline("studios-team-open", "Alle anzeigen"); teamMore.Click += (_, _) => Show("ki-rollen");
        var team = new StackPanel { Spacing = 6 };
        foreach (var r in AgentCenter.Roles.Take(5))
            team.Children.Add(Row(Chip(Mdi.RobotHappy, "#7FD3FF", "#2F86F6", 26), r.Name, r.Does, "Bereit", "#93A4C3"));
        sp.Children.Add(Card("studios-side-team", Mdi.RobotHappy, "KI-Team", $"{AgentCenter.Roles.Count} Rollen", team, teamMore));

        // GitHub & Open Source
        var gh = new Button { Name = "studios-github-open", Content = "Freie Projekte auf GitHub finden", Padding = new Thickness(10, 5), Background = Accent, Foreground = OnAccent, CornerRadius = new CornerRadius(8), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        gh.Click += async (_, _) => await OpenStudio("X-06", StudioCatalog.NameOf("X-06", "Projekte von GitHub holen"));
        sp.Children.Add(Card("studios-side-github", Mdi.CodeTags, "GitHub & Open Source", "Installiert nichts automatisch", gh));
        return sp;
    }
}
