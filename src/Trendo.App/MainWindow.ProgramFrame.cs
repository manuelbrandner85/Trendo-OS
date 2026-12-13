using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Trendo.Core;
using Avalonia.LogicalTree;

namespace Trendo.App;

/// <summary>Gemeinsamer Programmrahmen für alle Studios (Vorschläge G1–G14, freigegeben 27.10.2026).</summary>
public partial class MainWindow
{
    /// <summary>G3: Ein Reiter gehört zur Leiste, wenn er zum selben Studio (Modul) gehört wie die offene Seite. Fremde Studios erreicht man
    /// über Startmenü, Suche und Dock – nicht über eine Reiter-Wolke.</summary>
    internal bool OwnTab(string key, string? module = null)
    {
        var current = ModuleOf(CurrentView);
        return current is null || string.Equals(module ?? ModuleOf(key), current, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>G3: Eine Reiterleiste mit nur einem Eintrag zeigt nichts Neues – dann bleibt sie weg.</summary>
    static Control TabsOrNothing(Panel row) => row.Children.Count > 1 ? row : new Panel { Name = "tabs-none", IsVisible = false };

    /// <summary>G10: Mindestschrift auf Studio-Seiten – Hinweise 12 pt, Eingaben 13 pt, Knöpfe 12 pt. Der Desktop behält seine Gestaltung.</summary>
    internal static T Readable<T>(T root) where T : Control
    {
        static void Fix(ILogical l)
        {
            switch (l)
            {
                case TextBox tb when tb.FontSize < 13: tb.FontSize = 13; break;
                case Button b when b.FontSize < 12: b.FontSize = 12; break;
                case TextBlock t when t.FontSize < 12: t.FontSize = 12; break;
            }
            foreach (var c in l.LogicalChildren) Fix(c);
        }
        Fix(root);
        return root;
    }

    /// <summary>V-05 (T-0684): Ein Ergebnis, das man weiterverwenden will (mehrere Zeilen oder mehr als ein kurzer Satz) – nur dann steht „Kopieren“ als Knopf darunter.</summary>
    public static bool ResultWorthCopying(string msg) => msg.Contains('\n') || msg.Length > 140;

    // ---------- G7: Ergebnis-Karte mit Kopieren und Verlauf ----------
    readonly Dictionary<string, List<string>> _resultHistory = [];

    /// <summary>G7: Das Ergebnis einer Seite groß und gut lesbar, mit „Kopieren“ und den letzten Ergebnissen dieser Seite.</summary>
    private Control ResultCard(string msg)
    {
        if (_lastError is { } le && le.Page == CurrentView && le.Error.Fix != ErrorFix.None && le.Error.Sentence == msg) return ErrorCard(le.Error, le.Retry, le.Studio); // E7: Fehler mit „Was tun?“
        var page = CurrentView;
        if (!_resultHistory.TryGetValue(page, out var hist)) _resultHistory[page] = hist = [];
        if (hist.Count == 0 || hist[^1] != msg) { hist.Add(msg); if (hist.Count > 6) hist.RemoveAt(0); }
        var text = new TextBlock { Text = msg, Foreground = Text, FontSize = 15, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
        var card = new Border { Name = "w45-msg", Background = TileBg, BorderBrush = Accent, BorderThickness = new Thickness(4, 0, 0, 0), CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 10), Child = text };
        async void CopyMsg() { if (Clipboard is { } cb) { await cb.SetTextAsync(msg); Toast("Ergebnis kopiert."); } }
        // V-05 (T-0684): kein Knopf „Kopieren“ unter jedem kurzen Hinweis („Vorlage geöffnet.“). Der Knopf steht nur unter einem echten Ergebnis
        // (mehrzeilig oder lang); kopieren lässt sich jede Meldung weiter über den Rechtsklick.
        var copyItem = new MenuItem { Name = "result-copy-menu", Header = "Kopieren" }; copyItem.Click += (_, _) => CopyMsg();
        card.ContextMenu = new ContextMenu { Items = { copyItem } };
        var box = new StackPanel { Name = "result-card", Spacing = 4, Children = { card } };
        if (ResultWorthCopying(msg))
        {
            var copy = new Button { Name = "result-copy", Content = "Kopieren", Padding = new Thickness(10, 4) };
            copy.Click += (_, _) => CopyMsg();
            box.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { copy } });
        }
        var older = hist.Take(hist.Count - 1).Reverse().ToList();
        if (older.Count > 0)
        {
            var list = new StackPanel { Spacing = 2 };
            foreach (var o in older) list.Children.Add(new TextBlock { Text = "• " + o, Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap });
            box.Children.Add(new Expander { Name = "result-history", Header = new TextBlock { Text = $"Frühere Ergebnisse ({older.Count})", Foreground = Muted, FontSize = 12 }, Content = list });
        }
        return box;
    }

    // ---------- E7 (T-0616): Fehler mit „Was tun?“ ----------
    /// <summary>Letzter Seitenfehler (Seiten mit Ergebnis-Karte), damit die Karte den passenden Knopf zeigt.</summary>
    private (FriendlyError Error, Action? Retry, string? Studio, string Page)? _lastError;

    /// <summary>Fehler merken und den Alltagssatz zurückgeben (für Seiten, die ihre Meldung selbst zeigen).</summary>
    internal string RememberError(Exception ex, Action? retry = null)
    {
        var fe = FriendlyError.From(ex);
        _lastError = (fe, retry, ClaudeBelongs(CurrentView) ? ClaudeStudioOf(CurrentView) : null, CurrentView);
        return fe.Sentence;
    }

    /// <summary>Was der Knopf neben der Meldung tut: Nochmal, Einrichten über „Hinzufügen“, einen anderen Ort wählen, Claude fragen (mit der Meldung, abgeschickt wird nichts).</summary>
    Action? ErrorFixAction(FriendlyError fe, Action? retry, string? studio, Action? pickFolder = null) => fe.Fix switch
    {
        ErrorFix.Retry => retry,
        ErrorFix.Setup => () => { if (studio is not null) OpenAddHubFor(studio); else Show("hinzufuegen"); },
        ErrorFix.PickFolder => pickFolder ?? (() => Show("dateien")),
        ErrorFix.AskClaude when ClaudeBlockedFor(studio) => null, // T-0782 H1b: kein „Claude fragen“ in Programmen nur mit lokaler KI
        ErrorFix.AskClaude => () => { var t = "Hilf mir bitte bei dieser Meldung in Trendo und sag mir in einfachen Worten, was ich tun kann:\n" + fe.Technical; if (studio is not null) ClaudeOpenFor(studio, t); else if (Windows.Active?.Id is { } id && _claudeDocks.ContainsKey(id)) { } else ClaudeDockToggle(null, t); }, // nur vorbefüllen, nie ein offenes Claude schließen
        _ => null,
    };

    /// <summary>E7: Alltagssatz, ein Knopf und der technische Text zum Aufklappen.</summary>
    internal Control ErrorCard(FriendlyError fe, Action? retry, string? studio, Action? pickFolder = null)
    {
        var card = new Border { Name = "w45-msg", Background = TileBg, BorderBrush = Brush.Parse("#C77A12"), BorderThickness = new Thickness(4, 0, 0, 0), CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 10),
            Child = new TextBlock { Name = "error-text", Text = "⚠ " + fe.Sentence, Foreground = Text, FontSize = 14, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap } };
        var box = new StackPanel { Name = "error-card", Spacing = 4, Children = { card } };
        var row = new WrapPanel { Name = "error-actions" };
        if (ErrorFixAction(fe, retry, studio, pickFolder) is { } go)
        {
            var b = new Button { Name = "error-fix", Content = fe.FixLabel, Background = Accent, Foreground = OnAccent, Padding = new Thickness(12, 4), Margin = new Thickness(0, 0, 6, 0) };
            ToolTip.SetTip(b, fe.Fix switch { ErrorFix.Retry => "Denselben Schritt noch einmal ausführen", ErrorFix.Setup => "Das fehlende Programm über „Hinzufügen“ einrichten – nur nach deiner Zustimmung", ErrorFix.PickFolder => "Einen anderen Ort wählen", _ => "Claude öffnen – die Meldung steht schon in der Eingabe, abgeschickt wird erst von dir" });
            b.Click += (_, _) => go();
            row.Children.Add(b);
        }
        if (row.Children.Count > 0) box.Children.Add(row);
        box.Children.Add(new Expander { Name = "error-details", Header = new TextBlock { Text = "Technische Einzelheiten", Foreground = Muted, FontSize = 12 },
            Content = new SelectableTextBlock { Text = fe.Technical, Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap } });
        return box;
    }

    /// <summary>E7: Fehler als Benachrichtigung – Ton ausdrücklich „Problem“, mit dem passenden Knopf.</summary>
    public void ToastError(Exception ex, Action? retry = null)
    {
        var fe = FriendlyError.From(ex);
        var studio = ClaudeBelongs(CurrentView) ? ClaudeStudioOf(CurrentView) : null;
        if (ErrorFixAction(fe, retry, studio) is { } go) Toast("⚠ " + fe.Sentence, (fe.FixLabel, go)); else Toast("⚠ " + fe.Sentence);
    }

    // ---------- G12: Benachrichtigungen unten rechts ----------
    private readonly StackPanel _toastHost = new() { Name = "toast-host", Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 18, 90), ZIndex = 4000, Width = 380 };

    private void InitToasts(Grid root) { Grid.SetRowSpan(_toastHost, 2); root.Children.Add(_toastHost); }

    /// <summary>G12: kurze Benachrichtigung unten rechts (6 s), optional mit Aktionen wie „Rückgängig“ oder „Ordner öffnen“.</summary>
    /// <summary>G11: Ton eines Hinweises – erledigt (✓, Gold), Problem (!, Bernstein) oder Info (i, neutral).</summary>
    internal static (string Icon, IBrush Bg) ToastTone(string text)
    {
        var t = text.TrimStart();
        if (t.StartsWith('✓')) return ("✓", Gold());
        if (t.StartsWith('⚠') || t.StartsWith('✕')) return ("!", Brush.Parse("#C77A12")); // E7: ausdrücklicher Ton, nicht aus Wörtern geraten
        if (System.Text.RegularExpressions.Regex.IsMatch(t, @"ging nicht|fehlgeschlagen|Fehler|fehlt|nicht möglich|abgelehnt", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return ("!", Brush.Parse("#C77A12"));
        return ("i", Brush.Parse("#3D3D3D"));
    }

    /// <summary>T-0820k (K9): Programme mit dem Ergebnis rechts (Produktfotos: Nachher-Bild) bekommen die Benachrichtigungen unten links.
    /// Gilt auch für schon sichtbare Benachrichtigungen, wenn man das Programm wechselt.</summary>
    private void PlaceToasts()
    {
        var links = Programs.TryGetValue(CurrentView, out var tsp) && tsp.ToastLeft;
        _toastHost.HorizontalAlignment = links ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        _toastHost.Margin = links ? new Thickness(18, 0, 0, 90) : new Thickness(0, 0, 18, 90);
    }

    public void Toast(string text, params (string Label, Action Run)[] actions)
    {
        _osNotes.Insert(0, (DateTime.Now, text)); if (_osNotes.Count > 30) _osNotes.RemoveAt(_osNotes.Count - 1); // Mitteilungen (Windows/Mac/GNOME)
        OsNoteArrived(); // T-0816c2 (K1): Punkt an der Uhr sofort, nicht erst im 15-Sekunden-Takt
        if (OsDnd) return; // „Nicht stören“: nur in die Mitteilungen, kein Aufpoppen
        PlaceToasts();
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right };
        var t = new Border
        {
            Name = "toast", Background = GlassStrong, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 10),
            BoxShadow = BoxShadows.Parse("0 8 24 0 #66000000"),
            Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 10, Children = {
                new Border { Name = "toast-icon", Width = 26, Height = 26, CornerRadius = new CornerRadius(13), VerticalAlignment = VerticalAlignment.Top, Background = ToastTone(text).Bg,
                    Child = new TextBlock { Text = ToastTone(text).Icon, FontSize = 13, FontWeight = FontWeight.Bold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } },
                Pos(new StackPanel { Spacing = 6, Children = { new TextBlock { Text = text, Foreground = Text, FontSize = 13, TextWrapping = TextWrapping.Wrap }, row } }, 1) } },
        };
        // G11 (07.11.2026): sanft einblenden
        if (!Motionless) { t.Opacity = 0; t.Transitions = [new Avalonia.Animation.DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(180) }]; _ui.Post(() => t.Opacity = 1, DispatcherPriority.Background); }
        foreach (var (label, run) in actions)
        {
            var b = new Button { Name = "toast-action", Content = label, Padding = new Thickness(10, 4) };
            b.Click += (_, _) => { run(); _toastHost.Children.Remove(t); };
            row.Children.Add(b);
        }
        var close = new Button { Name = "toast-close", Content = "×", Padding = new Thickness(8, 2), Background = Brushes.Transparent };
        close.Click += (_, _) => _toastHost.Children.Remove(t);
        row.Children.Add(close);
        _toastHost.Children.Add(t);
        while (_toastHost.Children.Count > 3) _toastHost.Children.RemoveAt(0);
        Later(() => _toastHost.Children.Remove(t), TimeSpan.FromSeconds(actions.Length > 0 ? 9 : 6));
    }

    /// <summary>Nennt eine Meldung eine vorhandene Datei oder einen Ordner, bietet die Benachrichtigung „Ordner öffnen“ an.</summary>
    private void NotifyFileResult(string msg)
    {
        var m = Regex.Match(msg, @"[A-Za-z]:\\[^\n„“""<>|*?]+");
        if (!m.Success) return;
        var path = m.Value.TrimEnd(' ', '.', ',', ';', ')', '“');
        string? folder = Directory.Exists(path) ? path : File.Exists(path) ? Path.GetDirectoryName(path) : null;
        if (folder is null) return;
        Toast(Path.GetFileName(path) is { Length: > 0 } n ? $"Fertig: {n}" : "Fertig.", ("Ordner öffnen", new Action(() => Launch(folder))));
    }

    // ---------- G8: Befehlssuche „Was möchtest du tun?“ (Strg+Q) · G9: Tastenkürzel · G13: Fokusmodus ----------
    private readonly Grid _palette = new() { Name = "command-palette", IsVisible = false, ZIndex = 4500, Background = Brush.Parse("#99000000") };
    private readonly TextBox _paletteBox = new() { Name = "command-search", PlaceholderText = "Was möchtest du tun? Befehl, Studio – oder einfach Claude fragen (Strg+K)", FontSize = 16, Height = 44 };
    private readonly StackPanel _paletteList = new() { Name = "command-results", Spacing = 2 };
    private List<(string Label, string Kind, Action Run)> _paletteHits = [];
    private int _paletteSel;
    WindowState _beforeFocus = WindowState.Normal;
    public bool FocusMode { get; private set; }
    public bool CommandPaletteOpen => _palette.IsVisible;

    private void InitCommandPalette(Grid root)
    {
        Grid.SetRowSpan(_palette, 2); root.Children.Add(_palette);
        var card = new Border
        {
            Width = 720, MaxHeight = 560, Margin = new Thickness(0, 90, 0, 0), VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center,
            Background = GlassStrong, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(14),
            BoxShadow = BoxShadows.Parse("0 24 60 0 #88000000"),
            Child = new DockPanel { Children = { Dock(_paletteBox), new ScrollViewer { Content = _paletteList, Margin = new Thickness(0, 10, 0, 0) } } },
        };
        _palette.Children.Add(card);
        _palette.PointerPressed += (_, e) => { if (e.Source == _palette) ClosePalette(); };
        _paletteBox.TextChanged += (_, _) => FillPalette();
        _paletteBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { ClosePalette(); e.Handled = true; }
            else if (e.Key == Key.Down) { _paletteSel = Math.Min(_paletteSel + 1, _paletteHits.Count - 1); PaintPalette(); e.Handled = true; }
            else if (e.Key == Key.Up) { _paletteSel = Math.Max(_paletteSel - 1, 0); PaintPalette(); e.Handled = true; }
            else if (e.Key == Key.Enter && _paletteHits.Count > 0) { RunPalette(_paletteSel); e.Handled = true; }
        };
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (SetupOverlayOpen) return;
            var ctrl = Tasten.Strg(e.KeyModifiers); // AltGr kommt als Strg+Alt an: „@“ ist AltGr+Q
            var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            if (ctrl && e.Key == Key.Q) { OpenPalette(); e.Handled = true; }
            else if (ctrl && shift && e.Key == Key.K) { ShowShortcuts(); e.Handled = true; }
            else if (ctrl && e.Key == Key.K) { OpenPalette(); e.Handled = true; } // Befehlsleiste (Wunsch 02.11.2026) – mit Claude
            else if (ctrl && shift && e.Key == Key.A && ClaudeBelongs(CurrentView)) { ClaudeAskSelection(CurrentView); e.Handled = true; } // Markierung an Claude
            else if (e.Key == Key.F11) { ToggleFocusMode(); e.Handled = true; }
            else if (e.Key == Key.F1 && CurrentView.Length > 0) { ShowHelp(CurrentView, force: true); e.Handled = true; }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        static Control Dock(Control c) { DockPanel.SetDock(c, Avalonia.Controls.Dock.Top); return c; }
    }

    public void OpenPalette(string text = "")
    {
        _paletteBox.Text = text; _palette.IsVisible = true; FillPalette();
        _ui.Post(() => _paletteBox.Focus());
    }

    public void ClosePalette() => _palette.IsVisible = false;

    /// <summary>Treffer: Knöpfe der offenen Seite (auch versteckte Profi-Befehle), Studios, Seiten; zuletzt „Die KI fragen“.</summary>
    public IReadOnlyList<(string Label, string Kind)> PaletteResults => _paletteHits.Select(h => (h.Label, h.Kind)).ToList();

    void FillPalette()
    {
        var q = (_paletteBox.Text ?? "").Trim();
        var hits = new List<(string, string, Action, int)>();
        static int Score(string label, string q)
        {
            if (q.Length == 0) return 1;
            var l = label.ToLowerInvariant(); var words = q.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (!words.All(l.Contains)) return 0;
            return l.StartsWith(words[0]) ? 3 : 2;
        }
        // 1) Befehle der offenen Seite
        if (ActivePageRoot is { } page)
            foreach (var b in page.GetLogicalDescendants().OfType<Button>().Where(b => b.IsEffectivelyEnabled && b.Name is not ("btn-help" or "result-copy")))
            {
                var label = ButtonText(b);
                if (label.Length < 2 || label.Length > 60) continue;
                var s = Score(label, q); if (s == 0) continue;
                var btn = b;
                hits.Add((label, "Auf dieser Seite", () => btn.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)), s + 1));
            }
        // E11 (T-0616): alle Befehle des offenen Programms – auch die, die die Bedienstufe gerade ausblendet (früher eigene Profi-Suche)
        if (Programs.TryGetValue(CurrentView, out var pspec) && ProgramActive(CurrentView) is { } pdoc)
        {
            var pkey = CurrentView;
            var onPage = ActivePageRoot?.GetLogicalDescendants().OfType<Button>().Select(b => b.Name).Where(n => n is not null).ToHashSet() ?? [];
            foreach (var (g, cmds) in pspec.Ribbon)
                foreach (var c in cmds)
                {
                    if (onPage.Contains("prog-cmd-" + c.Name)) continue; // steht schon als Knopf der Seite in der Liste
                    var s = Math.Max(Score(c.Label, q), q.Length > 0 && (Score(g, q) > 0 || Score(c.Tip ?? "", q) > 0) ? 2 : 0); if (s == 0) continue;
                    var cmd = c;
                    hits.Add((c.Label, "Befehl im Programm · " + g, () => ProgramRun(pkey, () => cmd.Run(pdoc)), s));
                }
        }
        // Claude: fragen, Markierung, Vorschläge, Abläufe, weitermachen (auch in anderen Studios)
        foreach (var h in ClaudePaletteHits(q, Score)) hits.Add(h);
        // 2) Studios und Seiten
        foreach (var (id, info) in StudioCatalog.ById)
        {
            if (PageForStudio(id) is not { } key) continue;
            var s = Score(info.Name + " " + info.Sentence, q); if (s == 0) continue;
            hits.Add((info.Name, "Studio öffnen", () => Show(key), s));
        }
        foreach (var (title, key, words) in ExtraPages)
        {
            if (!_showMap.ContainsKey(key)) continue;
            var s = Math.Max(Score(title, q), words.Any(w => Score(w, q) > 0) && q.Length > 0 ? 2 : 0); if (s == 0) continue;
            hits.Add((title, "Seite öffnen", () => Show(key), s));
        }
        // G2 (07.11.2026): zuletzt benutzte Befehle zuerst, wenn noch nichts getippt ist
        var recent = PaletteRecent();
        if (q.Length == 0)
            for (var i = 0; i < hits.Count; i++)
                if (recent.IndexOf(hits[i].Item1 + "|" + hits[i].Item2) is var r and >= 0) hits[i] = (hits[i].Item1, "Zuletzt benutzt", hits[i].Item3, 100 - r);
        var list = hits.GroupBy(h => h.Item1 + "|" + h.Item2).Select(g => g.First()).OrderByDescending(h => h.Item4).ThenBy(h => h.Item1, StringComparer.CurrentCultureIgnoreCase).Take(q.Length == 0 ? 12 : 30)
            .Select(h => (h.Item1, h.Item2, h.Item3)).ToList();
        if (q.Length > 0) { var ask = q; list.Add(($"„{q}“ – die Trendo KI fragen", "KI", () => { Show("ki-fragen"); _ = AskKi(ask); })); }
        _paletteHits = list; _paletteSel = 0; PaintPalette();
    }

    /// <summary>Art eines „Zuletzt benutzt“-Treffers aus dem Verlauf zurückholen.</summary>
    string PaletteOriginalKind(string label) => PaletteRecent().FirstOrDefault(k => k.StartsWith(label + "|"))?[(label.Length + 1)..] ?? "Auf dieser Seite";

    static string ButtonText(Button b) => b.Content switch
    {
        string s => s,
        Avalonia.Controls.Shapes.Path when GlyphIcons.GetGlyph(b) is { } g => g,
        TextBlock t => t.Text ?? "",
        Control c => string.Join(" ", c.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text).Where(x => !string.IsNullOrWhiteSpace(x))),
        _ => "",
    };

    /// <summary>G2: Symbol je Treffer-Art.</summary>
    static string PaletteIcon(string kind) => kind switch
    {
        "Auf dieser Seite" => "▸", var p when p.StartsWith("Befehl im Programm") => "▸", "Studio öffnen" => "▦", "Seite öffnen" => "▤", "KI" => "◇", "Zuletzt benutzt" => "↺", var k when k.StartsWith("Claude") => "◇", _ => "•",
    };

    string PaletteRecentFile => Path.Combine(_core.DataRoot, "befehle-zuletzt.json");

    /// <summary>G2: zuletzt benutzte Befehle („Text|Art“), neueste zuerst, höchstens 8.</summary>
    public List<string> PaletteRecent()
    {
        try { return File.Exists(PaletteRecentFile) ? System.Text.Json.JsonSerializer.Deserialize<List<string>>(File.ReadAllText(PaletteRecentFile)) ?? [] : []; }
        catch (Exception e) when (e is IOException or System.Text.Json.JsonException or UnauthorizedAccessException) { return []; }
    }

    void RememberPalette(string label, string kind)
    {
        if (kind == "KI") return; // freie Fragen nicht merken
        var key = label + "|" + kind; var l = PaletteRecent(); l.Remove(key); l.Insert(0, key); if (l.Count > 8) l.RemoveRange(8, l.Count - 8);
        try { Directory.CreateDirectory(_core.DataRoot); File.WriteAllText(PaletteRecentFile, System.Text.Json.JsonSerializer.Serialize(l)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    void PaintPalette()
    {
        _paletteList.Children.Clear();
        string? lastKind = null;
        for (var i = 0; i < _paletteHits.Count; i++)
        {
            var (label, kind, _) = _paletteHits[i]; var idx = i;
            if (kind != lastKind) // G2: Gruppen-Überschrift
            {
                _paletteList.Children.Add(new TextBlock { Name = "command-group-" + i, Text = kind.ToUpperInvariant(), Foreground = Muted, FontSize = 10.5, FontWeight = FontWeight.Bold, LetterSpacing = 0.6, Margin = new Thickness(12, i == 0 ? 0 : 8, 0, 2) });
                lastKind = kind;
            }
            var row = new Button
            {
                Name = "command-hit-" + i, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(12, 8),
                Background = i == _paletteSel ? Accent : Brushes.Transparent, BorderThickness = new Thickness(0), CornerRadius = new CornerRadius(8),
                Content = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 10, Children = {
                    new TextBlock { Text = PaletteIcon(kind), Foreground = i == _paletteSel ? Brushes.White : Accent, FontSize = 14, Width = 16, TextAlignment = TextAlignment.Center },
                    Pos(new TextBlock { Text = label, Foreground = Text, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis }, 1), Pos(new TextBlock { Text = kind, Foreground = Muted, FontSize = 12 }, 2) } },
            };
            row.Click += (_, _) => RunPalette(idx);
            _paletteList.Children.Add(row);
        }
    }

    void RunPalette(int i)
    {
        if (i < 0 || i >= _paletteHits.Count) return;
        var run = _paletteHits[i].Run; ClosePalette();
        RememberPalette(_paletteHits[i].Label, _paletteHits[i].Kind == "Zuletzt benutzt" ? PaletteOriginalKind(_paletteHits[i].Label) : _paletteHits[i].Kind);
        _core.Audit.Append(Principal.LocalOwner.Name, "palette.run", _paletteHits[i].Label);
        run();
    }

    /// <summary>G9: Übersicht der Tastenkürzel (Strg+K).</summary>
    public void ShowShortcuts() => Toast("Tastenkürzel: Strg+K oder Strg+Q Befehlsleiste (auch Claude) · Strg+Umschalt+A Markierung an Claude · Strg+Umschalt+F Suche · F1 Hilfe · F11 Fokusmodus · Strg+Umschalt+K diese Übersicht · Strg+1…5 Start, Studios, Projekte, Freigaben, System · Strg+Tab Fenster wechseln · Win Startmenü · Strg+S Speichern · Strg+Z/Y Rückgängig/Wiederholen · Strg+F Suchen");

    /// <summary>G13: Fokusmodus – Vollbild, ohne Kopfkarte und KI-Zeile, nur der Inhalt. F11 schaltet zurück.</summary>
    public void ToggleFocusMode()
    {
        FocusMode = !FocusMode;
        if (FocusMode) { _beforeFocus = WindowState; WindowState = WindowState.FullScreen; Toast("Fokusmodus an – F11 beendet ihn."); }
        else if (WindowState == WindowState.FullScreen) WindowState = _beforeFocus;
        if (CurrentView.Length > 0) Show(CurrentView);
    }

    // ---------- G11: leere Zustände mit Beispiel statt leerer Fläche ----------
    /// <summary>G11: großes Symbol, kurzer Satz, was hier passiert, und die erste Aktion bzw. Beispiele zum Antippen.</summary>
    /// <summary>V-16 (T-0684): Spalten füllen das Fenster. Auf einer rollenden Seite bekommt das Element die Höhe, die bis zum unteren Rand
    /// des sichtbaren Bereichs frei ist (mindestens <paramref name="min"/>) – und passt sich an, wenn das Fenster seine Größe ändert.</summary>
    internal static T FillDown<T>(T c, double min = 320) where T : Control
    {
        void Fit()
        {
            if (Avalonia.VisualTree.VisualExtensions.FindAncestorOfType<ScrollViewer>(c) is not { } sv || sv.Viewport.Height <= 0) return;
            if (c.TranslatePoint(new Point(0, 0), sv) is not { } p) return;
            var h = Math.Max(min, Math.Floor(sv.Viewport.Height - (p.Y + sv.Offset.Y) - 6));
            if (double.IsNaN(c.Height) || Math.Abs(c.Height - h) > 1) c.Height = h;
        }
        c.AttachedToVisualTree += (_, _) =>
        {
            Trendo.App.UiThread.Post(Fit, DispatcherPriority.Loaded);
            if (Avalonia.VisualTree.VisualExtensions.FindAncestorOfType<ScrollViewer>(c) is { } sv) sv.SizeChanged += (_, _) => Fit();
        };
        return c;
    }

    internal Control EmptyState(string name, string icon, string title, string text, params Control[] actions)
    {
        var row = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var a in actions) { a.Margin = new Thickness(4); row.Children.Add(a); }
        return new Border
        {
            Name = name, Background = TileBg, BorderBrush = EdgeLit, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(24, 28), Margin = new Thickness(0, 6, 0, 6), BoxShadow = CardShadow,
            Child = new StackPanel { Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center, Children =
            {
                // G6 (07.11.2026): Symbol im leuchtenden Goldkreis; Linien-Symbol, wenn der Name eines ist, sonst das Zeichen
                new Border { Width = 92, Height = 92, CornerRadius = new CornerRadius(46), HorizontalAlignment = HorizontalAlignment.Center,
                    Background = new RadialGradientBrush { GradientStops = { new GradientStop(Color.Parse("#40D4AF37"), 0), new GradientStop(Color.Parse("#00D4AF37"), 1) } },
                    Child = TrendoIcons.Paths.ContainsKey(icon) ? new Viewbox { Width = 46, Height = 46, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = TrendoIcons.Icon(icon, 46, Accent) }
                        : GlyphIcons.Symbol(icon, 42, Accent) },
                new TextBlock { Text = title, Foreground = Text, FontSize = 18, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center },
                new TextBlock { Text = text, Foreground = Muted, FontSize = 13, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxWidth = 560, HorizontalAlignment = HorizontalAlignment.Center },
                row,
            } },
        };
    }

    /// <summary>Kleiner Vorschlags-Knopf („Chip“) für leere Zustände.</summary>
    internal Button Chip(string name, string label, Action run)
    {
        var b = new Button { Name = name, Content = label, Padding = new Thickness(12, 6), CornerRadius = new CornerRadius(16), Background = Brush.Parse("#22FFFFFF") };
        b.Click += (_, _) => run();
        return b;
    }
}
