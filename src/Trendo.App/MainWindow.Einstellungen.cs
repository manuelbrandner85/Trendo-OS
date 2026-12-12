using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Trendo.App;

/// <summary>Systemumbau 2, E1 (freigegeben 03.11.2026): die System-Programme als eine Einstellungen-App wie in Windows 11 – links Bereiche mit
/// Suche über alle Einstellungen, rechts die jeweilige Seite. Gilt für alle Einstellungs-Seiten auf einmal (vorher: lose Reiter-Seiten).</summary>
public partial class MainWindow
{
    /// <summary>Bereiche der Einstellungen-App (Reihenfolge wie Windows: System, Geräte, Programme, Datenschutz & Sicherheit, Zustand).</summary>
    public static readonly (string Group, string Icon, (string Key, string Label)[] Pages)[] SettingsGroups =
    [
        ("System", Mdi.CogOutline, [("settings", "Darstellung & Sprache"), ("personen", "Personen & Konten"), ("bedien-sehen", "Sehen & Bedienhilfen"), ("updates", "Trendo-Updates"), ("lizenz", "Konto, Lizenz & Vollversion"), ("modus", "Betriebsmodus")]),
        ("Geräte", Mdi.Monitor, [("geraete", "Geräte & Laufwerke"), ("handy", "Handy verbinden"), ("verbund", "Geräteverbund"), ("teilen", "Im Heimnetz teilen")]),
        ("Programme", Mdi.Apps, [("apps", "Apps"), ("appcenter", "Programme verwalten"), ("hinzufuegen", "Hinzufügen"), ("prog-pflege", "Pflegen & Aktualisieren"), ("components", "Zusatzprogramme"), ("downloads", "Downloads & Links")]),
        ("Datenschutz & Sicherheit", Mdi.ShieldCheck, [("schutz", "Schutz & Datenschutz"), ("approvals", "Freigaben"), ("sicherung", "Sicherung"), ("heilung", "Selbstheilung"), ("netz-pruefen", "Sicher prüfen"), ("forensik", "Sicherheits-Werkzeuge"), ("system", "Protokoll & Abstürze")]),
        ("Zustand & Leistung", Mdi.ChartLine, [("qual-check", "Alles prüfen"), ("hardware", "Hardware & Leistung"), ("ressourcen", "Speicher & Leistung"), ("qual-leistung", "Leistung messen"), ("systemcheck", "Systemcheck"), ("qualitaet", "Qualitäts-Ampel"), ("fortschritt", "Bau-Fortschritt")]),
    ];

    /// <summary>E2 (freigegeben 03.11.2026): KI-Zentrale wie LM Studio – alles rund um KI in einer App: fragen, Modelle, Anweisungen, Team & Abläufe, Verbindungen.</summary>
    public static readonly (string Group, string Icon, (string Key, string Label)[] Pages)[] KiGroups =
    [
        ("Fragen", Mdi.StarFourPoints, [("ki-fragen", "KI fragen"), ("ki", "Trendo KI (lokal)"), ("claude-verbinden", "Mit Claude verbinden")]),
        ("Modelle", Mdi.CubeOutline, [("ki-bibliothek", "KI-Bibliothek"), ("ki-quellen", "KI-Quellen"), ("ki-internet", "Kostenlose Internet-KIs")]),
        ("Anweisungen", Mdi.Pencil, [("ki-vorlagen", "KI-Vorlagen"), ("ki-skills", "KI-Fähigkeiten (Skills)")]),
        ("Team & Abläufe", Mdi.Robot, [("ki-rollen", "KI-Helfer und Teams"), ("ablaeufe", "Abläufe"), ("produktion", "Produktion")]),
        ("Verbindungen", Mdi.Web, [("verbindungen", "Verbindungen"), ("keys", "Online-Dienste")]),
    ];

    sealed record AppShellDef(string Name, string Title, string Icon, (string Group, string Icon, (string Key, string Label)[] Pages)[] Groups);
    static readonly AppShellDef[] AppShells = [new("settings", "Einstellungen", Mdi.CogOutline, SettingsGroups), new("ki", "KI-Zentrale", Mdi.StarFourPoints, KiGroups)];
    static readonly Dictionary<string, AppShellDef> ShellOf = AppShells.SelectMany(d => d.Groups.SelectMany(g => g.Pages.Select(p => (p.Key, d)))).ToDictionary(x => x.Key, x => x.d, StringComparer.OrdinalIgnoreCase);
    public static bool IsSettingsPage(string key) => ShellOf.TryGetValue(key, out var d) && d.Name == "settings";
    /// <summary>Seite gehört zu einer App-Hülle (Einstellungen oder KI-Zentrale).</summary>
    public static bool InAppShell(string key) => ShellOf.ContainsKey(key);
    string _setQuery = "";

    /// <summary>V-18 (T-0684, freigegeben 16.11.2026): Entwicklerseiten – in der Leiste der Einstellungen und in der Suche nur in „Professionell“.
    /// Die Seite selbst bleibt (Stufe umschalten oder direkter Aufruf), es entfällt nichts.</summary>
    public static readonly IReadOnlySet<string> ProOnlyPages = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "fortschritt" };

    /// <summary>E12 (T-0616): In „Einfach“ zeigen die Einstellungen diese Hauptseiten, alles Weitere nach einem Klick auf „Mehr Einstellungen“ (die Suche findet immer alles).</summary>
    public static readonly string[] SimpleSettingsPages = ["settings", "bedien-sehen", "personen", "geraete", "sicherung", "updates"];
    bool _setAllPages;

    /// <summary>Persönlicher Ordner (Bilder, Videos, Musik, Dokumente). Im Testmodus ein leerer eigener Ordner – Tests und Bildschirmfotos
    /// sehen nie echte Fotos oder Dateien der Person (Befund 04.11.2026: Medien zeigte im Testmodus echte Fotos).</summary>
    string UserFolder(Environment.SpecialFolder f)
    {
        if (!_opt.Isolated) return Environment.GetFolderPath(f);
        var d = Path.Combine(_core.DataRoot, "testordner", f.ToString());
        Directory.CreateDirectory(d);
        return d;
    }

    /// <summary>Suche über alle Einstellungen: Bereichsnamen, Seitennamen und die Suchwörter der Seiten.</summary>
    public List<(string Key, string Label)> SettingsSearch(string q, string shell = "settings")
    {
        q = q.Trim();
        var groups = AppShells.First(d => d.Name == shell).Groups;
        var pages = groups.SelectMany(g => g.Pages.Select(p => (p.Key, p.Label, g.Group))).Where(p => _showMap.ContainsKey(p.Key)).ToList();
        if (q.Length == 0) return pages.Select(p => (p.Key, ShellLabel(p.Key, p.Label))).ToList();
        bool Hit(string s) => s.Contains(q, StringComparison.CurrentCultureIgnoreCase);
        // der frühere Leistenname bleibt ein Suchwort, damit gewohnte Begriffe die Seite weiter finden
        return pages.Where(p => Hit(ShellLabel(p.Key, p.Label)) || Hit(p.Label) || Hit(p.Group) || (p.Key == "settings" && SettingsSectionFor(q) is not null) || ExtraPages.Any(e => string.Equals(e.Key, p.Key, StringComparison.OrdinalIgnoreCase) && (Hit(e.Title) || e.Words.Any(Hit))))
            .Select(p => (p.Key, ShellLabel(p.Key, p.Label))).ToList();
    }

    /// <summary>T-0816c (D11): Abschnitte der Seite „Darstellung &amp; Sprache“ mit ihren Suchwörtern – die Suche findet auch einzelne Einstellungen
    /// (Symbole, Dichte, Anzeigegröße …) und springt beim Öffnen direkt zum passenden Abschnitt.</summary>
    public static readonly (string Id, string Title, string[] Words)[] SettingsSectionWords =
    [
        ("aussehen", "Aussehen", ["Aussehen", "Thema", "Dunkel", "Hell", "Kontrast", "Symbole", "Foto", "Schlicht", "Bedienstil", "Windows", "macOS", "Linux", "GNOME"]),
        ("farbe", "Akzentfarbe", ["Akzentfarbe", "Farbe", "Akzent", "Gold"]),
        ("hintergrund", "Hintergrund", ["Hintergrund", "Hintergrundbild", "Tageszeit"]),
        ("bedienung", "Bedienung", ["Bedienung", "Bewegung", "Animation", "Updates", "Anzeigegröße", "Schriftgröße", "Größe", "Dichte", "Kompakt", "Leistung", "Sparsam", "Tastatur"]),
        ("start", "Startbildschirm anpassen", ["Startbildschirm", "Kacheln", "Dock", "Leiste", "Reihenfolge"]),
        ("mehr", "Weiteres", ["Version", "Systemcheck", "Ersteinrichtung", "Weiteres"]), // T-0816c2 (K3): wie Sprungmarke und Abschnitt
    ];

    /// <summary>Abschnitt der Seite „Darstellung &amp; Sprache“, zu dem der Suchbegriff passt (oder null).</summary>
    public static string? SettingsSectionFor(string q)
    {
        q = q.Trim();
        if (q.Length < 3) return null;
        foreach (var (id, title, words) in SettingsSectionWords)
            if (title.Split(' ').Append(title).Concat(words).Any(w => w.StartsWith(q, StringComparison.CurrentCultureIgnoreCase))) return id;
        return null;
    }

    /// <summary>T-0736 (V-10, Entscheidung des Nutzers 17.11.2026 „Studio-Name überall“): Ist eine Seite der Einstellungen oder der KI-Zentrale
    /// zugleich die Startseite eines Studios, heißt sie auch in der linken Leiste und in der Suche wie das Studio aus <see cref="StudioCatalog"/> –
    /// derselbe Name wie im Fenstertitel, im Seitenkopf, im Startmenü und in der Studio-Übersicht. Andere Seiten behalten ihren Leistennamen.</summary>
    public string ShellLabel(string key, string label) =>
        ModuleOf(key) is { } m && StudioCatalog.For(m) is { } info && string.Equals(PageForStudio(m), key, StringComparison.OrdinalIgnoreCase) ? info.Name : label;

    Control SettingsShell(string key, Control page)
    {
        var def = ShellOf[key]; var n = def.Name;
        var nav = new StackPanel { Name = n + "-nav", Spacing = 1 };
        var hits = _setQuery.Length > 0 ? SettingsSearch(_setQuery, n).Select(h => h.Key).ToHashSet(StringComparer.OrdinalIgnoreCase) : null;
        var slim = n == "settings" && IsSimple && !_setAllPages && hits is null; // E12
        var hiddenCount = 0;
        foreach (var (group, icon, pages) in def.Groups)
        {
            var visible = pages.Where(p => _showMap.ContainsKey(p.Key) && (hits is null || hits.Contains(p.Key)))
                .Where(p => !ProOnlyPages.Contains(p.Key) || ProgramLevel == Trendo.Core.Programs.UserLevel.Profi || string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase)).ToList(); // V-18
            if (slim) { var all = visible.Count; visible = visible.Where(p => SimpleSettingsPages.Contains(p.Key) || string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase)).ToList(); hiddenCount += all - visible.Count; }
            if (visible.Count == 0) continue;
            // T-0816 (S6) / T-0816c (D3): die Gruppensymbole sind selbst MDI-Pfade – einfarbig, kein Emoji mehr in der Quelle
            nav.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(10, 10, 0, 3), Children = {
                Ico(icon, 13, Muted),
                new TextBlock { Text = group, Foreground = Muted, FontSize = Schrift.Hilfe, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center } } });
            foreach (var (k, label) in visible)
            {
                var on = string.Equals(k, key, StringComparison.OrdinalIgnoreCase); var target = k;
                var b = new Button { Name = n + "-nav-" + k, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8),
                    Background = on ? Brush.Parse("#26D4A84B") : Brushes.Transparent, BorderThickness = new Thickness(0),
                    Content = new DockPanel { Children = {
                        Dk(new Border { Width = 3, Height = 16, CornerRadius = new CornerRadius(2), Background = on ? Accent : Brushes.Transparent, Margin = new Thickness(0, 0, 8, 0) }, Avalonia.Controls.Dock.Left),
                        new TextBlock { Text = ShellLabel(k, label), Foreground = on ? Text : Brush.Parse(C("#CCFFFFFF", "#CC000000")), FontSize = Schrift.Text, FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal } } } };
                b.Click += (_, _) => { if (target == "settings" && SettingsSectionFor(_setQuery) is { } sec) _settingsSection = sec; _setQuery = ""; Show(target); };
                // die geöffnete Seite ist eine Markierung, kein Knopf (ein Klick darauf hätte nichts bewirkt)
                if (on) { var c = (Control)b.Content!; b.Content = null; nav.Children.Add(new Border { Name = n + "-nav-" + k, Background = b.Background, CornerRadius = b.CornerRadius, Padding = b.Padding, Child = c }); }
                else nav.Children.Add(b);
            }
        }
        if (n == "settings" && IsSimple && hits is null && (hiddenCount > 0 || _setAllPages))
        {
            var more = new Button { Name = "settings-nav-more", Content = _setAllPages ? "Weniger anzeigen" : $"Mehr Einstellungen ({hiddenCount})", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 6), Margin = new Thickness(0, 8, 0, 0), Background = Brushes.Transparent, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8) };
            ToolTip.SetTip(more, "In der Bedienstufe „Einfach“ stehen hier nur die wichtigsten Seiten – die Suche oben findet immer alle");
            more.Click += (_, _) => { _setAllPages = !_setAllPages; Show(key); };
            nav.Children.Add(more);
        }
        if (nav.Children.Count == 0) nav.Children.Add(new TextBlock { Name = n + "-none", Text = n == "settings" ? "Keine Einstellung gefunden." : "Nichts gefunden.", Foreground = Muted, FontSize = Schrift.Hilfe, Margin = new Thickness(10) });
        var search = new TextBox { Name = n + "-search", Watermark = n == "settings" ? "Einstellung suchen" : "In der " + def.Title + " suchen", Text = _setQuery, Margin = new Thickness(6, 4, 6, 6) };
        search.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter) { _setQuery = search.Text ?? ""; var found = SettingsSearch(_setQuery, n); if (found.Count == 1) { if (found[0].Key == "settings" && SettingsSectionFor(_setQuery) is { } sec) _settingsSection = sec; _setQuery = ""; Show(found[0].Key); } else Show(key); }
            if (e.Key == Avalonia.Input.Key.Escape) { _setQuery = ""; Show(key); }
        };
        var side = new Border { Name = n + "-side", Width = 250, Background = Brush.Parse(C("#F2161618", "#FFF2F4F8")) /* T-0816 (S6): neutral statt Marineblau #0E131C */, BorderBrush = Edge, BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(6, 10),
            Child = new DockPanel { Children = {
                Dk(new StackPanel { Children = {
                    new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(8, 0, 0, 8), IsVisible = false /* T-0816b2 (M4): wie in Windows 11 keine Überschrift in der Seitenleiste, der Name steht in der Titelleiste (auch bei Downloads & Links einheitlich) */, Children = {
                        Ico(def.Icon, Schrift.Abschnitt, Accent),
                        new TextBlock { Text = def.Title, FontSize = Schrift.Abschnitt, FontWeight = FontWeight.SemiBold, Foreground = Text, VerticalAlignment = VerticalAlignment.Center } } },
                    search } }, Avalonia.Controls.Dock.Top),
                new ScrollViewer { Content = nav } } } };
        var grid = new Grid { Name = n + "-shell", [WorkSurface.KindProperty] = n switch { "settings" => "Einstellungen-App (Bereiche, Suche, Seite – wie Windows 11)", "ki" => "KI-Zentrale (Bereiche, Suche, Seite – wie LM Studio)", _ => null }, ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        grid.Children.Add(side);
        grid.Children.Add(Pos(page, 1));
        return grid;
    }
}
