using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Trendo.Core;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0224: Desktop nach dem Referenzbild vom 25.10.2026 (dunkles Navy-Glas). Oben die große KI-Eingabe mit Leuchtkugel,
/// links Bereiche, Erdkugel und Ökosystem-Werte, in der Mitte Studios als Bildkacheln, Systemmodule und Projekte, rechts KI-Router,
/// Geräte, Agenten, Studio Manager und Open Source. Alles zeigt echte Zustände; jede Taste führt auf eine vorhandene Funktion.</summary>
public partial class MainWindow
{
    /// <summary>Designfläche der Referenz (16:9). Die Oberfläche wird darauf proportional skaliert.</summary>
    public const double DesignW = 1536, DesignH = 864;

    private static readonly IBrush NavyGlass = Brush.Parse("#C71A1A1A"); // T-0788: unveränderlich – darf in jedem Thread entstehen (ClaudeRunProcess löst den statischen Aufbau von MainWindow auch außerhalb der Oberfläche aus)
    private static readonly IBrush NavyEdge = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse("#2EFFFFFF")); // T-0816 (D4): neutrale Kante statt Blau (Name bleibt für bestehende Aufrufe) // T-0788: unveränderlich – darf in jedem Thread entstehen (ClaudeRunProcess löst den statischen Aufbau von MainWindow auch außerhalb der Oberfläche aus)

    /// <summary>Dunkle Glasfläche wie im Referenzbild (heller im hellen Design).</summary>
    private static Border Glass2(Control c, double pad = 12) => new()
    {
        Background = Brush.Parse(C("#EB1E1F22", "#F2F7F8FA")), BorderBrush = Brush.Parse(C("#2EFFFFFF", "#1F000000")), BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8), Padding = new Thickness(pad), Child = c, Margin = new Thickness(0, 0, 0, 7),
    };

    private static Control Head(string title, string? sub = null, Control? right = null, string? icon = null)
    {
        var left = new DockPanel { HorizontalSpacing = 8, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left }; // T-0829f6: der Zusatz kürzt sich, statt unter dem Knopf aus der Karte zu laufen
        if (icon is not null) left.Children.Add(Ico(icon, 16, Muted)); // T-0816 (D4): einfarbig ruhig
        left.Children.Add(new TextBlock { Text = title, Foreground = Text, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
        if (sub is not null) left.Children.Add(new TextBlock { Text = sub, Foreground = Muted, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 1, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis });
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(2, 0, 2, 6), Children = { left } };
        if (right is not null) g.Children.Add(Pos(right, 1));
        return g;
    }

    /// <summary>T-0829f6: Schrift und Grund der kleinen Marken („Aktiv“, „Bereit“, „Einrichten“ …) – in beiden Designs mindestens 4,5:1.</summary>
    private static (IBrush Schrift, IBrush Grund) Marke(bool on) => (Brush.Parse(on ? C("#4ADE80", "#166534") : C("#C9D6EA", "#41526E")), Brush.Parse(on ? "#2622C55E" : C("#22FFFFFF", "#14000000")));
    /// <summary>T-0829f6: Was direkt auf dem Hintergrundbild steht, bekommt im hellen Design dieselbe helle Fläche wie die Suche: Die dunkle Schrift wäre auf einem dunklen Bild sonst nicht zu sehen. Im dunklen Design bleibt alles, wie es war.</summary>
    private static Border AufBild(string name, Control c, Thickness rand) => new()
    {
        Name = name, Child = c, Margin = rand, CornerRadius = new CornerRadius(8), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left,
        Background = Brush.Parse(C("#00FFFFFF", "#E6FFFFFF")), Padding = ThemeIsLight ? new Thickness(8, 3) : default,
    };

    private static TextBlock StateBadge(string name, string text, bool on) => new()
    {
        Name = name, Text = text, FontSize = Schrift.Hilfe, FontWeight = FontWeight.SemiBold, Padding = new Thickness(7, 2), VerticalAlignment = VerticalAlignment.Center,
        Foreground = Marke(on).Schrift, Background = Marke(on).Grund,
    };

    private static Border Pill(TextBlock badge) => new() { CornerRadius = new CornerRadius(8), Background = badge.Background, Child = badge, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };

    /// <summary>Zeichen der KI-Eingabe: früher eine leuchtende Goldkugel, seit 13.11.2026 ein ruhiges Linien-Symbol (Name bleibt für bestehende Aufrufe).</summary>
    private static Control Orb(double size) => new Border
    {
        Width = size * 0.8, Height = size * 0.8, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false,
        Child = Ico(Mdi.Brain, size * 0.55, Muted),
    };

    // ---------- Kopfleiste: Marke · KI-Eingabe · Not-Stopp, Suche, Freigaben, Uhr, Benutzer ----------
    private readonly TextBox _prompt = new() { Name = "desk-prompt-input", PlaceholderText = "Auftrag oder Frage eingeben" };

    private Control TopBar()
    {
        var bar = new Grid { Name = "top-bar", ColumnDefinitions = new ColumnDefinitions("212,*,Auto"), Height = 68, Background = Brushes.Transparent };
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center,
            Children = { Logo(34), new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = {
                new TextBlock { Text = "Trendo OS", Foreground = Text, FontSize = Schrift.Abschnitt, FontWeight = FontWeight.SemiBold } } } } };
        bar.Children.Add(AufBild("desk-brand", brand, new Thickness(ThemeIsLight ? 8 : 16, 0, 0, 0)));

        // KI-Eingabe: Enter fragt die Trendo KI (Antwort auf der KI-Seite), ohne KI öffnet sich die Einrichtung
        Detach(_prompt);
        _prompt.Background = Brushes.Transparent; _prompt.BorderThickness = new Thickness(0); _prompt.FontSize = Schrift.Abschnitt; _prompt.Foreground = Text;
        _prompt.VerticalContentAlignment = VerticalAlignment.Center; _prompt.Padding = new Thickness(4, 0);
        async Task Go()
        {
            var q = _prompt.Text?.Trim() ?? "";
            if (q.Length == 0) { _prompt.Focus(); return; }
            _prompt.Text = "";
            Show("ki");
            if (_kiInput.IsEnabled) await AskKi(q);
        }
        _prompt.KeyDown += async (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; await Go(); } };
        var go = new Button { Name = "desk-prompt-go", Width = 32, Height = 32, CornerRadius = new CornerRadius(4), Padding = new Thickness(0), Background = Accent, Foreground = OnAccent,
            BorderThickness = new Thickness(0), Content = Ico(Mdi.ArrowRight, 16, OnAccent), VerticalAlignment = VerticalAlignment.Center }; // D2: dunkel auf Gold (gemessen)
        Avalonia.Automation.AutomationProperties.SetName(go, "Trendo KI fragen"); ToolTip.SetTip(go, "Trendo KI fragen");
        go.Click += async (_, _) => await Go();
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto"), Children = {
            Orb(40),
            Pos(new TextBlock { Text = "Trendo KI", Foreground = Muted, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 10, 0) }, 1),
            Pos(_prompt, 2), Pos(go, 3) } };
        _prompt.FontSize = Schrift.Text;
        // D1/S2 (13.11.2026): schlichtes Eingabefeld – feiner Rand, keine Goldkante, kein Leuchten
        var prompt = new Border { Name = "desk-prompt", Height = 44, MaxWidth = 820, Margin = new Thickness(8, 6, 12, 0), CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 5, 6, 5),
            Background = Brush.Parse(C("#F21E1F22", "#FFFFFFFF")), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center,
            BorderBrush = Brush.Parse(C("#33FFFFFF", "#26000000")), Child = row };
        Grid.SetColumn(prompt, 1); bar.Children.Add(prompt);

        Detach(_search);
        _search.Background = Brushes.Transparent; _search.BorderThickness = new Thickness(0); _search.Width = double.NaN; _search.Height = 30; _search.FontSize = Schrift.Hilfe;
        _search.VerticalContentAlignment = VerticalAlignment.Center; _search.PlaceholderText = "Suchen …";
        var search = new Border { Width = 138, Height = 32, CornerRadius = new CornerRadius(16), Background = Brush.Parse(C("#991A1A1A", "#CCFFFFFF")), BorderBrush = NavyEdge, BorderThickness = new Thickness(1),
            Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { new Border { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Child = Ico(Mdi.Magnify, 15, Text) }, Pos(_search, 1) } } };
        Border Circle(Control c) => new() { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Background = Brush.Parse(C("#991A1A1A", "#CCFFFFFF")), BorderBrush = NavyEdge, BorderThickness = new Thickness(1), Child = c };
        var bell = Flat("nav-approvals", new Grid { Children = { Circle(Ico(Mdi.Bell, 16, Text)),
            new Border { Background = Brush.Parse("#FF3B4A"), CornerRadius = new CornerRadius(6), MinWidth = 10, Height = 12, Padding = new Thickness(2, 0), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 1, 0),
                Child = new Viewbox { Child = _bellBadge } } } }, "Freigaben");
        bell.Padding = new Thickness(0);
        ToolTip.SetTip(bell, "Freigaben (Strg+4)");
        bell.Click += (_, _) => Show("approvals");
        var cloud = Flat("btn-cloud", Circle(Ico(Mdi.CloudOutline, 17, Text)), "Online-Dienste"); cloud.Padding = new Thickness(0);
        ToolTip.SetTip(cloud, "Online-Dienste und Schlüssel"); cloud.Click += (_, _) => Show("keys");
        _clock.FontSize = Schrift.Abschnitt; _clock.FontWeight = FontWeight.SemiBold; _clock.HorizontalAlignment = HorizontalAlignment.Right; _clock.Foreground = Text;
        _date.FontSize = Schrift.Hilfe; _date.Foreground = Muted; _date.HorizontalAlignment = HorizontalAlignment.Right;
        var clock = new StackPanel { Name = "desk-clock", VerticalAlignment = VerticalAlignment.Center, Children = { _date, _clock } };
        var user = Flat("btn-user", new Border { Width = 38, Height = 38, CornerRadius = new CornerRadius(19), Background = Accent, BorderBrush = Brush.Parse(C("#33FFFFFF", "#22000000")), BorderThickness = new Thickness(1),
            Child = AvatarFace(_settings.Name, Schrift.Zwischentitel, 22) }, "Benutzer");
        user.Padding = new Thickness(0);
        var who = "Profil: " + ProfileName; // T-0816b (D7): derselbe Name wie im Startmenü
        ToolTip.SetTip(user, who + " – Konto und Einstellungen"); Avalonia.Automation.AutomationProperties.SetName(user, who + " – Einstellungen öffnen");
        user.Click += (_, _) => Show("settings");
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 14, 0), Children = { HaltButton(), search, bell, cloud, AufBild("desk-clock-grund", clock, new Thickness(4, 0, 0, 0)), user } };
        Grid.SetColumn(tools, 2); bar.Children.Add(tools);
        _shellParts.Add(bar);
        return bar;
    }

    private static string Initial(string? name) => string.IsNullOrWhiteSpace(name) ? "" : name.Trim()[..1].ToUpperInvariant();

    /// <summary>T-0816b2 (N5): Avatar-Inhalt – mit eingetragenem Namen dessen Anfangsbuchstabe, ohne Namen überall das neutrale Konto-Symbol (nie ein erfundenes „T“).</summary>
    private Control AvatarFace(string? name, double fontSize, double iconSize) => Initial(name) is { Length: > 0 } ini
        ? new TextBlock { Name = "user-initial", Text = ini, Foreground = OnAccent, FontSize = fontSize, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        : new Border { Name = "user-initial-symbol", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = Ico(Mdi.AccountCircleOutline, iconSize, OnAccent) };

    // ---------- Linke Spalte: Bereiche, Erdkugel mit Ökosystem, Besitzer ----------
    private Button? _sideStart;
    /// <summary>Feste Teile des Desktops (Kopf, Spalten, Mitte): Barrierefreiheit und Sparmodus gelten auch hier, nicht nur auf der offenen Seite.</summary>
    private readonly List<Control> _shellParts = [];
    private Control? _deskCenter;
    private void ApplyShellAccessibility() { foreach (var c in _shellParts) ApplyAccessibility(c); }
    private readonly TextBlock _ecoDevices = new() { Name = "eco-devices" }, _ecoAgents = new() { Name = "eco-agents" }, _ecoProjects = new() { Name = "eco-projects" }, _ecoState = new() { Name = "eco-state" };

    private static readonly (string Key, string Label, string Icon)[] SideNav =
    [
        ("start", "Start", Mdi.Home), ("ki", "Command Center", Mdi.StarFourPoints), ("studios", "Studios", Mdi.ViewGridOutline), ("projects", "Projekte", Mdi.Folder),
        // T-0663 (15.11.2026): jeder Eintrag heißt wie das Fenster, das er öffnet (Fachwort bleibt im Hinweis)
        ("ki-rollen", "KI-Team einsetzen", Mdi.RobotHappy), ("ki-quellen", "Kostenlose KI finden", Mdi.Image), ("dev", "Webseite bauen", Mdi.CodeTags), ("geraete", "Geräte erkennen", Mdi.Monitor),
        ("handy", "Handy verbinden", Mdi.Cellphone), ("settings", "Einstellungen", Mdi.CogOutline),
    ];

    private Control LeftColumn()
    {
        var nav = new StackPanel { Spacing = 1 };
        foreach (var (key, label, icon) in SideNav)
        {
            var b = SideItem("side-" + key, Ico(icon, 17, Muted), Trendo.Core.Programs.PlainWords.Plain(label), () => { if (key == "studios") { _studioFilter = null; _studioQuery = ""; } Show(key); }, 13);
            if (Trendo.Core.Programs.PlainWords.Technical(label) is { } tech) ToolTip.SetTip(b, Trendo.Core.Programs.PlainWords.Plain(label) + " – " + tech); // E10: Fachwort als Hinweis
            _tabs[key] = b;
            if (key == "start") _sideStart = b;
            nav.Children.Add(b);
        }
        var navPanel = Glass2(nav, 6);

        // Erdkugel mit echten Werten
        var earth = new Image { Source = DesktopPicture("erde"), Stretch = Stretch.UniformToFill, Width = 260, Height = 260, Margin = new Thickness(-70, 0, 0, 120), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false,
            OpacityMask = new RadialGradientBrush { GradientStops = { new GradientStop(Colors.Black, 0.6), new GradientStop(Colors.Transparent, 0.72) } } };
        Control Stat(Control chip, string label, TextBlock value) { value.Foreground = Text; value.FontSize = Schrift.Hilfe; value.FontWeight = FontWeight.SemiBold; return new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Margin = new Thickness(0, 0, 0, 7), Children = { chip,
            Pos(new StackPanel { Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = label, Foreground = Muted, FontSize = Schrift.Hilfe }, value } }, 1) } }; }
        var eco = new StackPanel { Children = {
            new TextBlock { Text = Trendo.Core.Programs.PlainWords.Plain("Trendo Ökosystem"), Foreground = Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 0, 0, 8) },
            Stat(Chip(Mdi.Wifi, "#29B6F6", "#0277BD", 26), "Verbunden", _ecoDevices),
            Stat(Chip(Mdi.RobotHappy, "#66BB6A", "#2E7D32", 26), Trendo.Core.Programs.PlainWords.Plain("Aktive Agenten"), _ecoAgents),
            Stat(Chip(Mdi.Folder, "#42A5F5", "#1565C0", 26), "Laufende Projekte", _ecoProjects),
            Stat(Chip(Mdi.ShieldCheck, "#22C55E", "#15803D", 26), "System-Status", _ecoState) } };
        var ecoPanel = Glass2(eco, 10); ecoPanel.VerticalAlignment = VerticalAlignment.Bottom; ecoPanel.Margin = new Thickness(0);
        ecoPanel.Background = Brush.Parse(C("#A61A1A1A", "#E6F4F7FC"));
        var earthBox = new Grid { Name = "widget-eco", ClipToBounds = true, Children = { earth, ecoPanel }, IsVisible = TileShown("widget-eco") }; // E12: in „Einfach“ ausgeblendet
        ToolTip.SetTip(ecoPanel, "Fachwort: Trendo Ökosystem");

        // T-0816 (D13): die Profilkarte unten links entfällt – Profil und Einstellungen erreicht man über das Profilsymbol oben rechts (btn-user)

        var pins = PinsCard();
        var g = new Grid { Name = "left-column", RowDefinitions = new RowDefinitions("Auto,Auto,*"), ClipToBounds = true };
        g.SizeChanged += (_, _) => FitLeftColumn(g, navPanel);
        _leftCol = g; _leftNav = navPanel;
        g.Children.Add(navPanel);
        Grid.SetRow(pins, 1); g.Children.Add(pins);
        Grid.SetRow(earthBox, 2); g.Children.Add(earthBox);
        _shellParts.Add(g);
        return g;
    }

    private static readonly Dictionary<string, Bitmap?> DeskPictures = [];
    /// <summary>Bilder aus Assets/desktop/&lt;name&gt;.jpg (Herkunft docs/design/DESKTOPBILDER.json).</summary>
    private static Bitmap? DesktopPicture(string name)
    {
        lock (DeskPictures)
        {
            if (DeskPictures.TryGetValue(name, out var b)) return b;
            try { using var st = AssetLoader.Open(new Uri($"avares://TrendoOS/Assets/desktop/{name}.jpg")); b = Bitmap.DecodeToWidth(st, 384); }
            catch (Exception ex) when (ex is FileNotFoundException or IOException or ArgumentException or InvalidOperationException) { b = null; }
            return DeskPictures[name] = b;
        }
    }

    private static Button SideItem(string name, Control icon, string label, Action onClick, double font = 12.5)
    {
        var b = Flat(name, new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { icon, new TextBlock { Text = label, Foreground = Text, FontSize = font, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 140 } } }, label);
        ToolTip.SetTip(b, label);
        b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(12, 7); b.MinHeight = 0;
        b.Click += (_, _) => onClick();
        return b;
    }

    private ScrollViewer? _pinsScroll;
    private Grid? _leftCol;
    private Control? _leftNav;
    private bool _pinsFit = true;
    private bool _pinsSizeHooked;
    /// <summary>Für Tests (Nachprüfung N2): wie oft die linke Spalte eingepasst wurde.</summary>
    internal int FitLeftColumnRuns { get; private set; }

    /// <summary>T-0816 (D9): die Spalte links ragt nie unter die Leiste – die Liste „Angeheftet“ bekommt nur den Platz, der unter der Navigation frei ist (sie scrollt),
    /// und blendet sich aus, wenn keine Zeile mehr hineinpasst. Die angehefteten Studios bleiben über die Leiste und das Startmenü erreichbar.</summary>
    void FitLeftColumn(Grid col, Control nav)
    {
        FitLeftColumnRuns++;
        if (_pinsScroll is null || _pinCard is null) return;
        var free = col.Bounds.Height - nav.Bounds.Height - 8 /* Abstand */ - 16 /* Kartenrand */ - 22 /* Überschrift */ - 4;
        // Gegenprüfung B1: auf ganze Zeilen einrasten – keine halb abgeschnittene Beschriftung, der freie Platz wird genutzt (keine feste Obergrenze)
        _pinsScroll.MaxHeight = PinRowsHeight(free);
        _pinsFit = _pinsScroll.MaxHeight > 0;
        _pinCard.IsVisible = _pinsFit && _pinsPanel.Children.Count > 0;
    }

    /// <summary>Höhe der ganzen Zeilen der Liste „Angeheftet“, die in <paramref name="free"/> passen (0 = nicht einmal eine Zeile).</summary>
    double PinRowsHeight(double free)
    {
        // je Zeile (gleiche Oberkante) die Unterkante der höchsten Kachel – eine Kachel mit einzeiligem Namen ist kürzer als ihre Nachbarin mit zweizeiligem
        var bottoms = _pinsPanel.Children.Where(c => c.IsVisible && c.Bounds.Height > 0).GroupBy(c => Math.Round(c.Bounds.Y - c.Margin.Top))
            .Select(r => r.Max(c => c.Bounds.Bottom + c.Margin.Bottom)).OrderBy(b => b).ToList();
        if (bottoms.Count == 0)
        {
            // noch nicht angeordnet: Zeilenhöhe aus dem Maß einer Kachel
            if (_pinsPanel.Children.FirstOrDefault() is not { } first) return Math.Max(0, free);
            first.Measure(new Size(84, double.PositiveInfinity));
            var row = first.DesiredSize.Height + first.Margin.Top + first.Margin.Bottom;
            return row <= 0 ? 0 : Math.Floor(Math.Max(0, free) / row) * row;
        }
        return bottoms.LastOrDefault(b => b <= free + 0.5);
    }

    private Control PinsCard()
    {
        var head = new TextBlock { Text = "Angeheftet", Foreground = Muted, FontSize = Schrift.Hilfe, Margin = new Thickness(2, 0, 0, 2) };
        _pinsScroll = new ScrollViewer { Name = "pins-scroll", Content = _pinsPanel };
        // Nachprüfung N2: _pinsPanel überlebt jeden Neuaufbau der Spalte – den Größen-Handler nur einmal anmelden, sonst läuft das Einpassen je Neuaufbau einmal mehr
        if (!_pinsSizeHooked)
        {
            _pinsSizeHooked = true;
            _pinsPanel.SizeChanged += (_, _) => { if (_pinsScroll?.Parent is not null && _leftCol is { } lc && _leftNav is { } ln) FitLeftColumn(lc, ln); };
        }
        var card = Glass2(new StackPanel { Spacing = 4, Children = { head, _pinsScroll } }, 8);
        card.Name = "widget-pins";
        card.IsVisible = false;
        _pinCard = card;
        return card;
    }

    /// <summary>Baut die Karte „Angeheftet“ neu auf und setzt sie an ihren Platz in der linken Spalte (dieselbe Liste <see cref="_pinsPanel"/>).</summary>
    internal void RebuildPinsCard()
    {
        if (_leftCol is not { } g || _pinCard is not { } oldCard) return;
        var idx = g.Children.IndexOf(oldCard);
        var row = Grid.GetRow(oldCard);
        g.Children.Remove(oldCard);
        if (_pinsScroll is { } oldScroll) oldScroll.Content = null; // die Liste aus dem alten Rollbereich lösen
        var card = PinsCard();
        Grid.SetRow(card, row);
        g.Children.Insert(Math.Max(0, idx), card);
        card.IsVisible = _pinsFit && _pinsPanel.Children.Count > 0;
        if (_leftNav is { } ln) FitLeftColumn(g, ln);
    }

    // ---------- Mitte: Aufgaben-Chips, Studios, Systemmodule, Projekte ----------
    private readonly StackPanel _deskProjects = new() { Name = "desk-projects", Orientation = Orientation.Horizontal, Spacing = 10 };
    private Control? _projHead;
    private Border? _projPanel;

    private IEnumerable<(string Id, string Title, string Sub)> DesktopStudios()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in UserSettings.Ordered(FeaturedStudios, f => f.Item1, _settings.TileOrder))
            if (seen.Add(f.Id) && !_settings.HiddenTiles.Contains("tile-" + f.Id)) yield return (f.Id, StudioCatalog.NameOf(f.Id, f.Title), f.Sub);
        foreach (var s in _studios)
            if (StudioCatalog.InOverview(s.Id) && seen.Add(s.Id) && !_settings.HiddenTiles.Contains("tile-" + s.Id) && StudioCatalog.For(s.Id) is { } info) yield return (s.Id, info.Name, info.Sentence);
    }

    private Control DesktopView()
    {
        var chips = new WrapPanel { Name = "desk-actions", HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 6), IsVisible = TileShown("desk-actions") }; // E12: in „Einfach“ ausgeblendet
        foreach (var (label, go) in new (string, Action)[] {
                     ("Erstellen", () => Show("projects")),
                     ("Analysieren", () => Show("system")),
                     ("Recherchieren", () => Show("recherche")),
                     ("Automatisieren", () => Show("ablaeufe")),
                     ("Planen", () => Show("alltag-zeit")),
                     ("Programmieren", () => { _studioFilter = "CORE-07|CORE-06|X-06"; _studioQuery = ""; Show("studios"); }),
                     ("Visualisieren", () => { _studioFilter = "CORE-08|CORE-05|SPEC-08"; _studioQuery = ""; Show("studios"); }),
                     ("Mehr …", () => Show("apps")) })
        {
            var b = new Button { Name = "action-" + label.TrimEnd('.', ' ', '…').ToLowerInvariant(), Content = label, Margin = new Thickness(0, 0, 8, 4), Padding = new Thickness(16, 5), CornerRadius = new CornerRadius(14), FontSize = Schrift.Hilfe,
                Foreground = Text, Background = Brush.Parse(C("#991A1A1A", "#CCFFFFFF")), BorderBrush = Edge, BorderThickness = new Thickness(1) };
            b.Click += (_, _) => go();
            Hover(b); chips.Children.Add(b);
        }

        // Wunsch 27.10.2026: standardmäßig keine Symbole – nur, was der Nutzer selbst auf den Desktop gelegt hat
        var icons = DesktopIconsPanel();

        // Aktuelle Projekte: echte Projekte als Bildkarten
        var allP = SmallOutline("btn-all-projects", "Alle Projekte anzeigen"); allP.Click += (_, _) => Show("projects");
        Detach(_deskProjects);
        _projHead = Head("Aktuelle Projekte", "Zuletzt angelegt", allP, Mdi.Folder);
        var projPanel = Glass2(new StackPanel { Children = { _projHead,
            new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = _deskProjects } } }, 10);
        projPanel.Name = "widget-projekte"; projPanel.IsVisible = !_settings.HiddenTiles.Contains("widget-projekte");
        _projPanel = projPanel;
        RefreshProjects();

        // Bedienstil Windows/Mac/Linux: Desktop nur mit Symbolen wie im Original – Schnellaktionen und Projekte ziehen in die Widgets
        StackPanel stack;
        if (OsStyle) { _osDeskExtras.Children.Clear(); chips.HorizontalAlignment = HorizontalAlignment.Left; _osDeskExtras.Children.Add(chips); _osDeskExtras.Children.Add(projPanel); stack = new StackPanel { Children = { DesktopZettel(), OsDesktopIcons() } }; }
        else stack = new StackPanel { Children = { chips, DesktopZettel(), icons, ContinuePanel(), projPanel } }; // G4: Weitermachen
        _deskStack = stack; _deskIconsPart = OsStyle ? stack.Children[^1] : icons; // T-0828c: Vorschau im Editor zeigt dieselben Teile
        var g = new Grid { Children = { new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } } };
        DesktopMenu(g);
        if (_deskCenter is not null) _shellParts.Remove(_deskCenter);
        _deskCenter = g; _shellParts.Add(g);
        return g;
    }

    // ---------- Rechte Spalte: KI-Router, Geräte, Agenten Live, Studio Manager, Open Source ----------
    private readonly Dictionary<string, (Arc Arc, TextBlock Value)> _rings = [];
    private readonly TextBlock _routerLocal = new() { Name = "router-local" }, _routerLarge = new() { Name = "router-large" };
    private readonly TextBlock _agentsCount = new() { Name = "agents-count" };
    private readonly StackPanel _agentRows = new() { Name = "agent-rows", Spacing = 4 };
    private readonly TextBlock _ossCount = new() { Name = "oss-count" };

    private Control RightColumn()
    {
        var sp = new StackPanel { Name = "right-column" };        _rightCol = sp;
        void Add(Border c, string key) { c.Name = key; c.IsVisible = TileShown(key); sp.Children.Add(c); } // E12: „Einfach“ blendet die Spalte aus, „Startbildschirm anpassen“ holt sie zurück
        Control Line(Control chip, string title, string sub, Control right) => new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 6), Children = { chip,
            Pos(new StackPanel { Margin = new Thickness(9, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center, Children = {
                new TextBlock { Text = title, Foreground = Text, FontSize = Schrift.Hilfe, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Text = sub, Foreground = Muted, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis } } }, 1), Pos(right, 2) } };

        // KI-Router: welche KI arbeitet – echt
        var router = new StackPanel { Children = { Head(Trendo.Core.Programs.PlainWords.Plain("KI-Router"), "Passende KI je Aufgabe", null, Mdi.Brain),
            Line(Chip(Mdi.StarFourPoints, "#8FD8FF", "#2F86F6", 30), "Trendo KI (lokal)", "Läuft auf diesem PC, ohne Internet", Pill(_routerLocal)),
            Line(Chip(Mdi.Brain, "#C7A6FF", "#7C4DFF", 30), "Großes Modell (3B)", "Besseres Deutsch, ab 16 GB RAM", Pill(_routerLarge)),
            Line(Chip(Mdi.ShieldCheck, "#FFD39A", "#F08A3C", 30), "Kostenlimit 0 €", "Keine kostenpflichtige KI", Pill(StateBadge("router-cost", "Aktiv", true))) } };
        Add(Glass2(router, 10), "widget-ki");

        // Geräte: dieser PC mit echten Messwerten, Handy und Pi über ihre Seiten
        var rings = new UniformGrid { Columns = 4, Margin = new Thickness(0, 2, 0, 6) };
        foreach (var k in new[] { "CPU", "RAM", "SSD", "GPU" }) rings.Children.Add(Ring(k));
        Detach(_sysDot); Detach(_sysState);
        var allD = SmallOutline("btn-all-devices", "Alle anzeigen"); allD.Click += (_, _) => Show("geraete");
        Button DevLink(string name, string target, Control chip, string title, string sub)
        {
            var b = Flat(name, Line(chip, title, sub, Ico(Mdi.ChevronRight, 12, Muted)), title); b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Padding = new Thickness(0);
            b.Click += (_, _) => Show(target); return b;
        }
        var devices = new StackPanel { Children = { Head("Geräte", null, allD, Mdi.Monitor),
            new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = { Chip(Mdi.Monitor, "#42A5F5", "#1565C0", 30),
                Pos(new StackPanel { Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = "Dieser PC", Foreground = Text, FontSize = Schrift.Hilfe, FontWeight = FontWeight.SemiBold }, new TextBlock { Text = "Windows · Arbeitsplatz", Foreground = Muted, FontSize = Schrift.Hilfe } } }, 1),
                Pos(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center, Children = { _sysDot, _sysState } }, 2) } },
            rings,
            DevLink("dev-handy", "handy", Chip(Mdi.Cellphone, "#80DEEA", "#00838F", 30), "Handy", "Per Kabel oder WLAN koppeln"),
            DevLink("dev-pi", "verbund", Chip(Mdi.Raspberry, "#FF8A80", "#C62828", 30), "Raspberry Pi", "Geräteverbund einrichten") } };
        _sysState.FontSize = Schrift.Hilfe;
        Add(Glass2(devices, 10), "widget-system");

        // Agenten Live: Rollen mit echtem Stand aus dem Agenten-Zentrum
        var allA = SmallOutline("btn-all-agents", "Alle anzeigen"); allA.Click += (_, _) => Show("ki-rollen");
        _agentsCount.FontSize = Schrift.Hilfe; _agentsCount.Foreground = Muted;
        Detach(_agentRows);
        var agentsHead = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { Head(Trendo.Core.Programs.PlainWords.Plain("Agenten Live"), null, null, Mdi.RobotHappy), Pos(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { _agentsCount, allA } }, 1) } };
        Add(Glass2(new StackPanel { Children = { agentsHead, _agentRows } }, 10), "widget-agenten");

        // Studio Manager: Studios auf den Desktop legen oder wegnehmen (gespeichert)
        var mgrAll = SmallOutline("btn-desk-icons", "Alle"); mgrAll.Click += (_, _) => Show("desktop-symbole");
        var mgr = new StackPanel { Children = { Head(Trendo.Core.Programs.PlainWords.Plain("Studio Manager"), "Was auf dem Desktop liegt", mgrAll, Mdi.CogOutline) } };
        foreach (var f in FeaturedStudios.Take(4))
        {
            var name = StudioCatalog.NameOf(f.Id, f.Title); var fid = f.Id;
            var sw = new ToggleSwitch { Name = "mgr-" + f.Id, IsChecked = OnDesktop(f.Id), OnContent = "", OffContent = "", MinWidth = 0, Margin = new Thickness(0, -6, -8, -6), VerticalAlignment = VerticalAlignment.Center };
            Avalonia.Automation.AutomationProperties.SetName(sw, $"{name} auf dem Desktop zeigen");
            sw.IsCheckedChanged += (_, _) => SetOnDesktop(fid, sw.IsChecked == true);
            mgr.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 2), Children = {
                new Ellipse { Width = 7, Height = 7, Fill = Brush.Parse(sw.IsChecked == true ? "#4ADE80" : "#64748B"), VerticalAlignment = VerticalAlignment.Center },
                Pos(new TextBlock { Text = name, Foreground = Text, FontSize = Schrift.Hilfe, Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }, 1), Pos(sw, 2) } });
        }
        Add(Glass2(mgr, 10), "widget-studiomanager");

        // Open Source: mitgelieferte freie Programme – echt gezählt
        var progs = SmallOutline("btn-oss-programs", "Programme ansehen"); progs.Click += (_, _) => Show("components");
        _ossCount.FontSize = Schrift.Hilfe; _ossCount.Foreground = Text; _ossCount.FontWeight = FontWeight.SemiBold;
        Add(Glass2(new StackPanel { Children = { Head(Trendo.Core.Programs.PlainWords.Plain("Open Source"), null, progs, Mdi.CodeTags),
            new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { Chip(Mdi.Apps, "#7FD3FF", "#3F6BFF", 30),
                Pos(new StackPanel { Margin = new Thickness(9, 0, 0, 0), Children = { _ossCount, new TextBlock { Text = "Freie Programme aus dem Vollpaket, ohne Download", Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap } } }, 1) } } } }, 10), "widget-github");
        foreach (var (c, tech) in new[] { ("widget-ki", "KI-Router"), ("widget-agenten", "Agenten Live"), ("widget-studiomanager", "Studio Manager"), ("widget-github", "Open Source") })
            if (sp.Children.OfType<Control>().FirstOrDefault(x => x.Name == c) is { } wc) ToolTip.SetTip(wc, "Fachwort: " + tech); // E10
        var right = new ScrollViewer { Name = "right-scroll", Content = sp, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        _shellParts.Add(right);
        return right;
    }

    /// <summary>E12 (T-0616): nach einem Stufenwechsel die Teile des Desktops ein- oder ausblenden (ohne neuen Aufbau); ist die rechte Spalte leer, bekommt die Mitte den Platz.</summary>
    void RefreshDesktopTiles()
    {
        foreach (var part in _shellParts)
            foreach (var c in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(part).OfType<Control>().Prepend(part))
                if (c.Name is { } n && SimpleHiddenTiles.Contains(n)) c.IsVisible = TileShown(n);
        if (OsStyle || _shellGrid is not { ColumnDefinitions.Count: 3 } shell || _rightCol is null) return;
        shell.ColumnDefinitions[2].Width = new GridLength(_rightCol.Children.Any(c => c.IsVisible) ? 300 : 0);
    }
    private Grid? _shellGrid;
    private StackPanel? _rightCol;

    private Control Ring(string key)
    {
        var bg = new Ellipse { Width = 46, Height = 46, Stroke = Brush.Parse(C("#2AFFFFFF", "#22000000")), StrokeThickness = 4 };
        var arc = new Arc { Width = 46, Height = 46, StrokeThickness = 4, StartAngle = -90, SweepAngle = 0, StrokeLineCap = PenLineCap.Round,
            Stroke = Accent }; // T-0816 (D4): ruhiger Goldbogen ohne Leuchtring
        var val = new TextBlock { Name = "metric-" + key.ToLowerInvariant(), Text = "…", Foreground = Text, FontSize = Schrift.Hilfe, HorizontalAlignment = HorizontalAlignment.Center };
        _rings[key] = (arc, val);
        return new Grid { Name = "ring-" + key.ToLowerInvariant(), Width = 50, Height = 50, Children = { new Ellipse { Width = 46, Height = 46, Fill = Brush.Parse(C("#661A1A1A", "#E6FFFFFF")) }, bg, arc,
            new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = key, Foreground = Muted, FontSize = Schrift.Hilfe, HorizontalAlignment = HorizontalAlignment.Center }, val } } } };
    }

    private void SetRing(string k, double? v, string? detail)
    {
        if (!_rings.TryGetValue(k, out var r)) return;
        var pct = v is { } x ? Math.Clamp(x, 0, 100) : 0;
        r.Arc.SweepAngle = 360 * pct / 100;
        r.Value.Text = v is { } y ? $"{y:0}%" : "n. v.";
        var tip = v is null ? $"{k}: Nicht verfügbar" : detail is null ? $"{k}: {v:0} %" : $"{k}: {v:0} % · {detail}";
        if (r.Arc.Parent is Grid g) { ToolTip.SetTip(g, tip); Avalonia.Automation.AutomationProperties.SetName(g, tip); }
    }

    /// <summary>Echte Werte für Ökosystem, KI-Router, Agenten und Open Source (Projekte, Freigaben und Messwerte kommen über die eigenen Wege).</summary>
    private void RefreshDesk()
    {
        var ki = _kiInput.IsEnabled;
        void Set(TextBlock b, string text, bool on) { b.Text = text; b.FontSize = Schrift.Hilfe; b.FontWeight = FontWeight.SemiBold; b.Padding = new Thickness(7, 2); (b.Foreground, var grund) = Marke(on); if (b.Parent is Border p) p.Background = grund; }
        Set(_routerLocal, ki ? "Aktiv" : "Einrichten", ki);
        var large = _deps.HasModel(DependencyCatalog.LargeModel);
        Set(_routerLarge, large ? "Bereit" : "Optional", large);
        var tasks = Agents.Tasks();
        var running = tasks.Count(t => t.State == AgentTaskState.Laeuft);
        _agentsCount.Text = $"{running} aktiv";
        _agentRows.Children.Clear();
        foreach (var id in new[] { "planer", "recherche", "texter", "programmierer" })
        {
            var role = AgentCenter.Role(id);
            var last = tasks.FirstOrDefault(t => t.RoleId == id);
            var (state, on) = last?.State switch { AgentTaskState.Laeuft => ("Aktiv", true), AgentTaskState.WartetAufFreigabe => ("Freigabe", false), AgentTaskState.Fertig or AgentTaskState.Gespeichert => ("Fertig", true), _ => ("Bereit", false) };
            _agentRows.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = {
                new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = Brush.Parse(C("#FF2E2F33", "#FFE3E6EB")), BorderBrush = Edge, BorderThickness = new Thickness(1),
                    Child = new TextBlock { Text = role.Name[..1], Foreground = Text, FontSize = Schrift.Hilfe, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } },
                Pos(new StackPanel { Margin = new Thickness(9, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center, Children = {
                    new TextBlock { Text = role.Name, Foreground = Text, FontSize = Schrift.Hilfe, FontWeight = FontWeight.SemiBold },
                    new TextBlock { Text = last?.Goal is { Length: > 0 } g ? g : role.Does, Foreground = Muted, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis } } }, 1),
                Pos(Pill(StateBadge("agent-state-" + id, state, on)), 2) } });
        }
        var included = DependencyCatalog.All.Where(c => c.Mode == DeliveryMode.Included).ToList();
        _ossCount.Text = $"{included.Count(_deps.IsInstalled)} von {included.Count} Programmen eingerichtet";
        _ecoDevices.Text = Devices.Count > 0 ? $"Dieser PC · {Devices.Count} Geräte" : "Dieser PC";
        _ecoAgents.Text = running.ToString(System.Globalization.CultureInfo.InvariantCulture);
        _ecoProjects.Text = _core.Projects.List().Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        _ecoState.Text = _sysState.Text ?? "…";
        _ecoState.Foreground = _sysState.Foreground;
        ApplyAccessibility(_agentRows);
    }

    private void RefreshProjects()
    {
        _projectsPanel.Children.Clear();
        _deskProjects.Children.Clear();
        var list = _core.Projects.List().OrderByDescending(p => p.CreatedAt).Take(5).ToList();
        // T-0816 (D13): ohne Projekte keine leere Karte – nur ein einzelner, ruhiger Knopf als erster Schritt
        if (_projHead is not null) _projHead.IsVisible = list.Count > 0;
        if (_projPanel is not null)
        {
            var quiet = list.Count == 0 && !OsStyle;
            _projPanel.Background = quiet ? Brushes.Transparent : Brush.Parse(C("#EB1E1F22", "#F2F7F8FA"));
            _projPanel.BorderBrush = quiet ? Brushes.Transparent : Brush.Parse(C("#2EFFFFFF", "#1F000000"));
            // T-0816c2 (E1): in GNOME steht die Karte im Uhr-/Mitteilungsmenü – ohne Projekte gehört dort kein „Erstes Projekt anlegen“ hin
            // (wie GNOME: nur „Keine Mitteilungen“). Projekte bleiben über die Übersicht (Aktivitäten) und die Seite „Projekte“ erreichbar.
            _projPanel.IsVisible = TileShown("widget-projekte") && !(list.Count == 0 && _style == "linux");
            _deskProjects.HorizontalAlignment = quiet ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        }
        if (list.Count == 0)
        {
            var b = new Button { Name = "btn-first-project", Content = "＋ Erstes Projekt anlegen", FontSize = Schrift.Text, Padding = new Thickness(14, 7), CornerRadius = new CornerRadius(8),
                Background = Brush.Parse(C("#CC1E1F22", "#E6FFFFFF")), Foreground = Text, BorderBrush = Brush.Parse(C("#33FFFFFF", "#26000000")), BorderThickness = new Thickness(1) };
            ToolTip.SetTip(b, "Ein Projekt sammelt alles zu einer Sache – Texte, Bilder, Videos.");
            b.Click += (_, _) => Show("projects");
            _deskProjects.Children.Add(b);
        }
        else
        {
            string[] pics = ["CORE-05", "CORE-08", "STUDIO-LETTER-01", "CORE-07", "SPEC-01"];
            var i = 0;
            foreach (var p in list)
            {
                var face = new Grid { ClipToBounds = true };
                var foto = FotoSymbole; // T-0816c (D3): „Schlicht“ – Ordner-Symbol auf Graphit statt Foto mit Verlauf
                if (!foto) { face.Children.Add(new Border { Background = GraphiteTile }); face.Children.Add(new Border { Margin = new Thickness(10, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Child = Ico(Mdi.Folder, 20, CalmInk) }); i++; }
                else if (StudioPicture(pics[i++ % pics.Length]) is { } pic) face.Children.Add(new Image { Source = pic, Stretch = Stretch.UniformToFill, Opacity = 0.85 });
                if (foto) face.Children.Add(new Border { Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0.2, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                    GradientStops = { new GradientStop(Color.Parse("#00040A18"), 0), new GradientStop(Color.Parse("#F0040A18"), 1) } } });
                face.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 0, 8, 8), Children = {
                    new TextBlock { Text = p.Name, Foreground = foto ? Brushes.White : Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                    new TextBlock { Text = $"Angelegt {p.CreatedAt:dd.MM.yyyy}", Foreground = foto ? Brush.Parse("#C9D6EA") : Muted, FontSize = Schrift.Hilfe } } });
                var card = new Button { Name = "project-open-" + p.Id, Width = 176, Height = 84, Padding = new Thickness(0), CornerRadius = new CornerRadius(8), ClipToBounds = true, Background = Brushes.Transparent,
                    BorderBrush = Edge, BorderThickness = new Thickness(1), HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch, Content = face };
                ToolTip.SetTip(card, "Projekte öffnen"); Avalonia.Automation.AutomationProperties.SetName(card, $"{p.Name} öffnen");
                card.Click += (_, _) => Show("projects");
                Hover(card); _deskProjects.Children.Add(card);
                // dieselben Projekte auch in der bisherigen Liste (z. B. für andere Seiten)
                _projectsPanel.Children.Add(new TextBlock { Text = p.Name, Foreground = Text, FontSize = Schrift.Hilfe });
            }
        }
        RefreshPins();
        RefreshDesk();
        ApplyAccessibility(_deskProjects);
    }
}
