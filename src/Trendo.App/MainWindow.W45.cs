using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;

namespace Trendo.App;

/// <summary>Wellen 4 und 5: Kreativ & Entwicklung, Business. Je ein Bereich mit einer Unterebene.</summary>
public partial class MainWindow
{
    public static readonly List<(string Key, string Label, string Module)> KreativTabs = [];
    public static readonly List<(string Key, string Label, string Module)> BusinessTabs = [];
    /// <summary>Studio-ID → Seite, die beim Klick auf die Studio-Kachel öffnet.</summary>
    public static readonly Dictionary<string, string> StudioPages = new(StringComparer.OrdinalIgnoreCase);
    private string _w45Msg = "", _w45For = "";

    private void InitWave45()
    {
        InitW4Dev();
        InitW4Oss();
        InitW4Media(); InitVideoSchnitt(); InitBildbearbeitung(); InitAudioEditor(); InitCodeEditor();
        InitW4Studio3D();
        InitW4Game();
        InitW4Assets();
        InitW4Builder();
        InitW4Suite();
        InitW5Business();
        InitW5Finance();
        InitW5Fusion();
        InitW5Ext();
        InitW5CleanRoom();
        InitW5Market();
        InitW5Brand();
        InitW5Ops();
        InitW5Launch();
        InitSys02();
        InitSys03();
        InitSys10();
        InitSys11();
        InitSys12();
        InitSys13();
        InitStartMenu();
    }

    private void RegisterTab(List<(string, string, string)> tabs, string key, string label, string module, Func<Control> view, params string[] words)
    {
        if (ReferenceEquals(tabs, FachTabs) && StudioCatalog.For(module) is { } info && !tabs.Any(t => t.Item3 == module)) label = info.Name; // ein Reiter je Studio: alltagsnaher Name; weitere Reiter desselben Studios behalten ihren Namen (T-0231)
        if (!tabs.Any(t => t.Item1 == key)) tabs.Add((key, label, module));
        // Ein Fenster je Studio, nicht je Welle: Reiter desselben Moduls teilen sich das Fenster, andere Studios nicht.
        string group = key;
        foreach (var (k, m) in PageModules)
            if (string.Equals(m, module, StringComparison.OrdinalIgnoreCase) && _windowGroups.TryGetValue(k, out var existing)) { group = existing; break; }
        _windowGroups[key] = group;
        _showMap[key] = view; TabbedPages.Add(key); PageModules[key] = module;
        StudioPages.TryAdd(module, key);
        if (!ExtraPages.Any(p => p.Key == key)) ExtraPages.Add((label, key, words));
    }

    private Control TabNav(List<(string Key, string Label, string Module)> tabs, string prefix, bool compact = false)
    {
        var row = new WrapPanel();
        var own = tabs.Where(t => OwnTab(t.Key, t.Module)).ToList();
        // V-17 (T-0700): Ein Symbol am Reiter nur, wenn es diesen Reiter von den anderen unterscheidet – nicht zehnmal dasselbe Studio-Symbol
        var iconCount = own.Select(t => StudioIcons.For(t.Module)?.Path).Where(p => p is not null).GroupBy(p => p).ToDictionary(g => g.Key!, g => g.Count());
        foreach (var (k, l, m) in own)
        {
            object content = l;
            if (StudioIcons.For(m) is { } si && iconCount.GetValueOrDefault(si.Path) == 1)
            {
                var chip = Chip(si.Path, si.C1, si.C2, compact ? 16 : 20, 0.64); chip.Name = prefix + "-tabicon-" + k;
                content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { chip, new TextBlock { Text = l, VerticalAlignment = VerticalAlignment.Center } } };
            }
            var b = new Button { Name = prefix + "-tab-" + k, Content = content, Margin = compact ? new Thickness(0, 0, 4, 4) : new Thickness(0, 0, 6, 6), Padding = compact ? new Thickness(7, 3) : new Thickness(10, 6), CornerRadius = new CornerRadius(10), Foreground = Text, Background = CurrentView == k ? Accent : Brushes.Transparent, BorderBrush = Edge, BorderThickness = new Thickness(CurrentView == k ? 0 : 1) };
            if (compact) b.FontSize = 12;
            // T-0799 (Befund T-0764 „mehrere goldene Knöpfe auf Pflegen“): der gewählte Reiter ist „gewählt“, keine Hauptaktion – ruhig hervorgehoben
            // (goldener Rand, zarter Goldton) statt golden gefüllt. Die goldene Fläche bleibt der einen Hauptaktion der Seite.
            if (CurrentView == k) QuietGold(b);
            b.Click += (_, _) => { _w45Msg = ""; Show(k); }; row.Children.Add(b);
        }
        return TabsOrNothing(row);
    }

    private Control KreativPage(string title, Control body) => W45Page(title, KreativTabs, "kreativ", body);

    /// <summary>Wie KreativPage, aber der untere Teil füllt das Fenster. Vorschau und Knöpfe bleiben ohne Scrollen sichtbar.</summary>
    private Control FitKreativPage(string title, Control header, Control fill)
    {
        var head = new StackPanel { Spacing = 6, Children = { TabNav(KreativTabs, "kreativ", compact: true) } };
        if (_w45Msg.Length > 0) head.Children.Add(ResultCard(_w45Msg));
        head.Children.Add(header);
        return FitPage(title, head, fill);
    }
    private Control BusinessPage(string title, Control body) => W45Page(title, BusinessTabs, "business", body);

    private Control W45Page(string title, List<(string, string, string)> tabs, string prefix, Control body)
    {
        var sp = new StackPanel { Spacing = 8, Children = { TabNav(tabs, prefix) } };
        if (_w45Msg.Length > 0) sp.Children.Add(ResultCard(_w45Msg));
        sp.Children.Add(body);
        return Page(title, sp);
    }

    private Border Card(Control child) => new() { Background = PaneBg, BorderBrush = PaneEdge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(14, 10), Child = child, BoxShadow = CardShadow, Margin = new Thickness(0, 0, 0, 2) };

    private Grid Row(Control left, Control right) => new() { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { left, Pos(right, 1) } };

    private Button Act(string name, string label, Action click, bool primary = false)
    {
        var b = new Button { Name = name, Content = label, FontSize = 12, Padding = new Thickness(12, 6), CornerRadius = new CornerRadius(8), Foreground = Text, Background = primary ? Accent : Brushes.Transparent, BorderBrush = Edge, BorderThickness = new Thickness(primary ? 0 : 1) };
        b.Click += (_, _) => { try { click(); } catch (W45Feld f) { Toast(f.Message); f.Feld.Focus(); } }; // T-0830e
        return b;
    }

    private string WorkFolder(string sub)
    {
        var root = ProjectsBase(Path.Combine(_core.DataRoot, "projekte")); // T-0764 (14. Prüfrunde, M): Kinder nur in der Freigabe
        var d = Path.Combine(root, sub); Directory.CreateDirectory(d); return d;
    }

    private void Say(string msg, string view) { _w45Msg = msg; _w45For = view; Show(view); NotifyFileResult(msg); }
}
