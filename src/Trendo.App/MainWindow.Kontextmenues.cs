using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.LogicalTree;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Trendo.Core.Shell;

namespace Trendo.App;

/// <summary>T-0806: Kennzeichen an einem Rechtsklick-Menü (ContextMenu.Tag) – seine Einträge sind wie Knöpfe für Claude erreichbar
/// (Seitenlesen, Plan-Weg und MCP-Brücke, <see cref="MainWindow.ClaudeReadPage"/>), solange das Element, an dem es hängt, bedienbar ist.</summary>
public sealed class ClaudeKontext
{
    public static readonly ClaudeKontext Ja = new();
    ClaudeKontext() { }
}

/// <summary>T-0806 (T-0775 N1/N2): Rechtsklick-Menüs wie in Profi-Programmen – im Brief (Ausschneiden, Kopieren, Einfügen, Alles markieren,
/// Rechtschreibvorschläge, Brief prüfen, KI, Claude) und im Dateibaum von Code-Editor und „Code mit KI“ (Neue Datei, Neuer Ordner, Umbenennen,
/// Löschen in den Papierkorb, Pfad kopieren, Im Explorer zeigen). Die Einträge sind dieselben Befehle (<see cref="MenuCmd"/>) wie Menüleiste und
/// Tastenkürzel; gesperrte Einträge stehen sichtbar ausgegraut da. Das Aussehen kommt aus dem Systemstil (<c>OsMenuStyles</c>), Kürzel und
/// Beschriftungen folgen Windows, Mac und GNOME.</summary>
public partial class MainWindow
{
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<ContextMenu, Action> _cmdMenuFill = [];

    /// <summary>Kürzeltext im Systemstil: Mac „⌘X“, „⇧⌘A“; sonst „Strg+X“.</summary>
    internal static string OsKeys(string keys) => _style != "mac" || keys.Length == 0 ? keys
        : keys.Replace("Strg+Umschalt+", "⇧⌘", StringComparison.Ordinal).Replace("Strg+", "⌘", StringComparison.Ordinal).Replace("Umschalt+", "⇧", StringComparison.Ordinal).Replace("Entf", "⌘⌫", StringComparison.Ordinal);

    /// <summary>Rechtsklick-Menü aus Befehlen – gleiche Einträge, Kürzel und Sperren wie in der Menüleiste. Namen „{prefix}-{id}“.
    /// Die Einträge entstehen beim Öffnen neu (und auf <see cref="CmdMenuRefresh"/>), damit Sperren und Vorschläge zum Stand passen.</summary>
    internal ContextMenu CmdMenu(string prefix, Func<IReadOnlyList<MenuCmd>> build)
    {
        var cm = new ContextMenu { Tag = ClaudeKontext.Ja };
        void Fill()
        {
            var keep = cm.Items.OfType<MenuItem>().Where(m => m.Name == "claude-context-ask").ToList(); // „Claude fragen“ (OnClaudeContext) bleibt oben
            cm.Items.Clear();
            foreach (var k in keep) cm.Items.Add(k);
            foreach (var c in build())
            {
                if (c.IsSeparator) { if (cm.Items.Count > 0 && cm.Items[^1] is not Separator) cm.Items.Add(new Separator()); continue; }
                object header = c.Label;
                if (c.Shortcut.Length > 0)
                    header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), MinWidth = 200, Children = {
                        new TextBlock { Text = c.Label, VerticalAlignment = VerticalAlignment.Center },
                        Pos(new TextBlock { Name = "menu-keys", Text = OsKeys(c.Shortcut), Foreground = Muted, Margin = new Thickness(28, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }, 1) } };
                var mi = new MenuItem { Name = $"{prefix}-{c.Id}", Header = header, Tag = new MenuTag(c, '\0') };
                if (c.Tip is { Length: > 0 } tip) ToolTip.SetTip(mi, tip);
                var cmd = c;
                mi.Click += (_, e) => { e.Handled = true; if (cmd.CanRun) cmd.Run!(); };
                Paint(mi, c);
                cm.Items.Add(mi);
            }
            if (cm.Items.Count > 0 && cm.Items[^1] is Separator) cm.Items.RemoveAt(cm.Items.Count - 1);
        }
        Fill();
        cm.Opening += (_, _) => Fill();
        _cmdMenuFill.AddOrUpdate(cm, Fill);
        return cm;
    }

    /// <summary>Einträge eines Befehlsmenüs neu aufbauen (Auswahl, Zwischenablage oder Vorschläge haben sich geändert).</summary>
    internal void CmdMenuRefresh(ContextMenu? cm) { if (cm is not null && _cmdMenuFill.TryGetValue(cm, out var f)) f(); }

    // ───────────── N1: Rechtsklick im Brief ─────────────

    /// <summary>Rechtschreibfehler an der Schreibmarke (bzw. am Anfang der Markierung) – nur Betreff und Text, wie die Prüfleiste.</summary>
    Spelling.Mistake? LetterMistakeAt(TextBox box)
    {
        if (LetterSpelling() is not { } sp || box.Text is not { Length: > 0 } text) return null;
        var at = Math.Min(box.SelectionStart, box.SelectionEnd);
        if (box.SelectionStart == box.SelectionEnd) at = box.CaretIndex;
        return sp.CheckText(text).FirstOrDefault(m => at >= m.Start && at <= m.Start + m.Length);
    }

    /// <summary>Rechtsklick-Menü eines Brieffelds: Rechtschreibvorschläge zum Wort (nur Betreff und Text), Ausschneiden · Kopieren · Einfügen ·
    /// Alles markieren (dieselben Befehle wie „Bearbeiten“ in der Menüleiste und Strg+X/C/V/A), Brief prüfen, Text von der KI verbessern lassen,
    /// Markierung an Claude. Gesperrt (ausgegraut): Ausschneiden/Kopieren ohne Markierung, Einfügen bei leerer Zwischenablage, Alles markieren im leeren Feld.</summary>
    internal ContextMenu LetterFieldMenu(LetterDraft d, TextBox box, bool spell)
    {
        var clip = true; // letzter bekannter Stand der Zwischenablage (beim Öffnen und beim Betreten des Felds neu gelesen)
        ContextMenu? cm = null;
        async void ReadClip()
        {
            try
            {
                var has = Clipboard is { } cb && !string.IsNullOrEmpty(await cb.TryGetTextAsync());
                if (has != clip) { clip = has; CmdMenuRefresh(cm); }
            }
            catch (Exception e) when (e is InvalidOperationException or NotSupportedException or System.Runtime.InteropServices.COMException or TimeoutException) { }
        }
        IReadOnlyList<MenuCmd> Build()
        {
            var l = new List<MenuCmd>();
            if (spell && LetterMistakeAt(box) is { } m && LetterSpelling() is { } sp)
            {
                var sug = sp.Suggest(m.Word).Take(5).ToList();
                // Gegenprüfung S1: Wort und Stelle stehen im Namen des Eintrags – ein Plan, der „spell-Dankee-7-0“ drückt, trifft nie ein anderes Wort;
                // wandert die Schreibmarke, gibt es den Eintrag nicht mehr (Plan meldet „nicht möglich“), und LetterSpellReplace prüft Wort und Stelle noch einmal
                var key = $"{SpellKey(m.Word)}-{m.Start}";
                if (sug.Count == 0) l.Add(new MenuCmd($"spell-none-{key}", "(Keine Vorschläge)", () => { }, Enabled: () => false));
                for (var i = 0; i < sug.Count; i++) { var s = sug[i]; l.Add(new MenuCmd($"spell-{key}-{i}", s, () => LetterSpellReplace(d, box, m.Word, s, m.Start), Tip: $"„{m.Word}“ durch „{s}“ ersetzen")); }
                l.Add(new MenuCmd($"spell-own-{SpellKey(m.Word)}", "Zum Wörterbuch hinzufügen", () => { LetterSpellOwn(m.Word); CmdMenuRefresh(cm); }, Tip: $"„{m.Word}“ ist richtig – ins eigene Wörterbuch"));
                l.Add(MenuCmd.Separator);
            }
            l.AddRange(ClipboardCmds(() => box, () => clip));
            l.Add(MenuCmd.Separator);
            l.Add(ByControl(() => ActivePageRoot, "letter-check", "Brief prüfen", id: "check"));
            l.Add(ByControl(() => ActivePageRoot, "letter-ki", "Text von der KI verbessern lassen", id: "ki"));
            if (ClaudeBelongs("brief"))
                l.Add(new MenuCmd("claude", "Markierung an Claude", () => ClaudeAskSelection("brief"), "Strg+Umschalt+A", () => box.SelectionStart != box.SelectionEnd));
            return l;
        }
        cm = CmdMenu(box.Name + "-ctx", Build);
        cm.Opening += (_, _) => ReadClip();
        box.GotFocus += (_, _) => ReadClip();
        // Rechtsklick setzt die Schreibmarke an die Stelle (wie in Word), außer er trifft die Markierung
        box.AddHandler(ContextRequestedEvent, (_, e) =>
        {
            try
            {
                if (box.GetVisualDescendants().OfType<TextPresenter>().FirstOrDefault() is not { } tp || !e.TryGetPosition(tp, out var p)) return;
                var at = tp.TextLayout.HitTestPoint(p).TextPosition;
                var (s0, s1) = (Math.Min(box.SelectionStart, box.SelectionEnd), Math.Max(box.SelectionStart, box.SelectionEnd));
                if (s0 == s1 || at < s0 || at > s1) { box.SelectionStart = box.SelectionEnd = at; box.CaretIndex = at; }
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or NullReferenceException) { }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        // Stand für Claude aktuell halten (Markierung, Schreibmarke, Text) – gesammelt, nicht bei jedem Zeichen einzeln
        var pending = false;
        box.PropertyChanged += (_, e) =>
        {
            if (pending || !(e.Property == TextBox.SelectionStartProperty || e.Property == TextBox.SelectionEndProperty || e.Property == TextBox.CaretIndexProperty || e.Property == TextBox.TextProperty)) return;
            pending = true;
            Trendo.App.UiThread.Post(() => { pending = false; CmdMenuRefresh(cm); }, Avalonia.Threading.DispatcherPriority.Background);
        };
        box.ContextFlyout = null; // das Standardmenü des Themas (nur Ausschneiden/Kopieren/Einfügen) ersetzt dieses Menü
        return cm;
    }

    /// <summary>Wort als Teil eines Element-Namens (nur Buchstaben und Ziffern).</summary>
    static string SpellKey(string word) => string.Concat(word.Where(char.IsLetterOrDigit));

    // ───────────── N2: Rechtsklick im Dateibaum ─────────────

    /// <summary>Stand eines Dateibaums: gewähltes Element, offene Rückfrage (Name für Neue Datei/Neuer Ordner/Umbenennen, endgültig löschen), Meldung.</summary>
    sealed class CodeTreeState
    {
        public string? Sel; public string? AskPath; public string Draft = ""; public string Msg = ""; public bool Bad;
        public string? Work; // Element der laufenden Aktion (für die Fehlermeldung, z. B. schreibgeschützt)
        // T-0809: laufendes Ablegen (Warteschlange, Ziel, Kopieren?), schon Erledigtes (ein Rückgängig-Schritt), Rückfrage Rückgängig/Wiederholen endgültig
        public List<string> Queue = []; public string? QueueDir; public bool QueueCopy; public List<CodeTreeOps.Moved> QueueDone = [];
        public bool PermanentRedo;
        // T-0810: Mehrfachauswahl (leer = Einzelauswahl über Sel), Anker für Umschalt+Klick, Zusatztasten des letzten Klicks, Einträge der offenen Rückfrage,
        // laufender Auftrag im Hintergrund (Fortschritt, Abbrechen), „Für alle übernehmen“ bei der Kollisionsfrage
        public List<string> Multi = []; public string? Anchor; public Avalonia.Input.KeyModifiers ClickMods;
        // Korrektur 1 (S1): Jede neue oder geschlossene Rückfrage verwirft die Einträge der vorigen – „Ja, endgültig löschen“ wirkt nur auf die Liste,
        // die genau in der angezeigten Frage stand (NukeSet, unveränderlich, beim Anzeigen festgehalten)
        string? _ask;
        public string? Ask { get => _ask; set { _ask = value; AskMany = null; NukeSet = null; } }
        public List<string>? AskMany;
        public IReadOnlyList<string>? NukeSet;
        public CtJob? Job; public bool Busy; public bool ClashAll; public CodeTreeOps.Clash? ClashForAll;
        // T-0811: Tastatur-Fokus (getrennt von der Markierung – Strg+Pfeil bewegt nur ihn), nach dem Neuzeichnen den Fokus wiederherstellen
        public string? Focus; public bool KeyNav;
    }
    readonly Dictionary<string, CodeTreeState> _ctState = [];
    FileBrowser? _ctFiles;
    /// <summary>Papierkorb für den Dateibaum: echtes System; im Testmodus nur im Datenordner des Testlaufs (Papierkorb „.Papierkorb“ dort).
    /// Dieselbe Kinderschutz-Prüfung wie im Programm „Dateien“.</summary>
    /// <summary>Für Tests: Papierkorb des Dateibaums (z. B. „kein Papierkorb“ nachbilden).</summary>
    public FileBrowser CodeTreeFiles => CtFiles;
    FileBrowser CtFiles => _ctFiles ??= new FileBrowser { Root = _opt.Isolated ? _core.DataRoot : null, WriteGuard = Files.WriteGuard, Style = _style };
    CodeTreeState CtState(string prefix) => _ctState.TryGetValue(prefix, out var s) ? s : _ctState[prefix] = new();

    /// <summary>Ein Baum: Vorsilbe („ce“ Code-Editor, „ca“ Code mit KI), Projektordner, neu zeichnen, Datei öffnen, ungespeicherte Änderungen
    /// (Grund oder null), verschoben/gelöscht melden (alt, neu bzw. null), optional „Terminal hier“.</summary>
    sealed record CodeTreeHost(string Prefix, string Root, Action Rerender, Action<string> OpenFile, Func<string, string?> Unsaved, Action<string, string?> Moved, Action? Terminal = null, Action<string>? Message = null, Action<string>? Expand = null,
        Action<string>? Collapse = null, Func<string, bool>? IsCollapsed = null); // T-0809: Expand = Ordner im Baum aufklappen (nach dem Ablegen); T-0811: Collapse/IsCollapsed für Pfeil links/rechts

    /// <summary>Knoten im Baum (Tag des Knopfs).</summary>
    sealed record CtNode(string Path, bool? IsDir = null); // T-0811 Korrektur 1 (M3): Ordner? vom Neuzeichnen mitgeführt – kein Plattenzugriff je Taste

    /// <summary>Für Tests und Claude: gewähltes Element, offene Rückfrage und Meldung eines Dateibaums.</summary>
    public string? CodeTreeSelected(string prefix) => CtState(prefix).Sel;
    public string? CodeTreeAsk(string prefix) => CtState(prefix).Ask;
    public string CodeTreeMessage(string prefix) => CtState(prefix).Msg;

    /// <summary>Knoten gewählt (Linksklick, Rechtsklick, Tastatur).</summary>
    void CodeTreeSelect(string prefix, string? path) { var s = CtState(prefix); s.Sel = path; s.Multi.Clear(); s.Anchor = path; if (path is not null) s.Focus = path; } // T-0810: Klick ohne Zusatztaste = nur dieser; T-0811: Fokus folgt

    string CtDeleteLabel => _style switch { "mac" => "In den Papierkorb legen", "linux" => "In den Papierkorb verschieben", _ => "Löschen" };
    string CtRevealLabel => _style switch { "mac" => "Im Finder zeigen", "linux" => "Im Dateimanager zeigen", _ => "Im Explorer zeigen" };

    /// <summary>Menü, Rechtsklick-Auswahl und Tasten (F2 Umbenennen, Entf Löschen; Mac zusätzlich ⌘⌫) an den Baum hängen.</summary>
    void CodeTreeHook(CodeTreeHost h, Control container)
    {
        var s = CtState(h.Prefix);
        if (s.Sel is { } old && (!File.Exists(old) && !Directory.Exists(old) || !CtUnder(old, h.Root))) s.Sel = null; // inzwischen gelöscht, verschoben oder anderes Projekt
        if (s.AskPath is { } ap && !CtUnder(ap, h.Root)) { s.Ask = null; s.AskPath = null; s.Msg = ""; }
        s.Multi.RemoveAll(m => !File.Exists(m) && !Directory.Exists(m) || !CtUnder(m, h.Root) || SamePath(m, h.Root)); // T-0810: Weggefallenes aus der Mehrfachauswahl
        _ctContainer[h.Prefix] = container; _ctHost[h.Prefix] = h;
        CtWatchFocus(); // T-0811 K2: merkt sich, welchem Baum der Tastaturfokus gehört
        var hadTreeFocus = CtHadFocus(h); // T-0811 K1 (M2), K2: Tastaturfokus lag im Baum (Eintrag oder Rückfragefeld) – nicht in einem fremden Feld
        CtIndexBuild(h, container, hadTreeFocus); // T-0811 K1: Knoten-Verzeichnis (M3), Fokus/Anker bereinigen, nach dem Löschen Fokus auf den Nachbarn (M2)
        ContextMenu? cm = null;
        bool IsDir() => s.Sel is { } p && Directory.Exists(p);
        bool Item() => s.Sel is { } p && !SamePath(p, h.Root) || s.Multi.Count > 0;
        bool Single() => Item() && s.Multi.Count <= 1; // T-0810: Umbenennen nur für einen Eintrag
        string Many(string text) => s.Multi.Count > 1 ? $"{text} ({s.Multi.Count})" : text;
        var undo = CtUndoOf(h.Root);
        IReadOnlyList<MenuCmd> Build() =>
        [
            // T-0809: Rückgängig/Wiederholen für Baum-Aktionen, mit Namen des Schritts („Rückgängig: Umbenennen von …“) – wie im Explorer
            // Namen „<präfix>-tree-undo“ und „<präfix>-tree-redo“: für Claude zustimmungspflichtig (ClaudeActions.PlattenKnoepfe)
            new("undo", (_style == "mac" ? "Widerrufen" : "Rückgängig") + (undo.UndoLabel is { } ul ? ": " + ul : ""), () => CtUndoRedo(h, redo: false), "Strg+Z", () => undo.CanUndo),
            new("redo", "Wiederholen" + (undo.RedoLabel is { } rl ? ": " + rl : ""), () => CtUndoRedo(h, redo: true), _style is "mac" or "linux" ? "Strg+Umschalt+Z" : "Strg+Y", () => undo.CanRedo),
            MenuCmd.Separator,
            new("open", "Öffnen", () => CtRun(h, () => h.OpenFile(s.Sel!)), Enabled: () => s.Sel is { } p && File.Exists(p)),
            MenuCmd.Separator,
            new("new-file", "Neue Datei …", () => CtStartAsk(h, "datei")),
            new("new-folder", "Neuer Ordner …", () => CtStartAsk(h, "ordner")),
            MenuCmd.Separator,
            new("rename", "Umbenennen …", () => CtStartAsk(h, "umbenennen"), "F2", Single),
            new("delete", Many(CtDeleteLabel), () => CtDelete(h, permanentOk: false), "Entf", Item, Tip: "Kommt in den Papierkorb – von dort zurückholbar. Gibt es keinen Papierkorb, fragt Trendo vorher."),
            // T-0809: benannter Weg für Verschieben/Kopieren (Tastatur, Claude) – mit der Maus geht es per Ziehen (Strg = kopieren)
            new("move", Many("Verschieben nach …"), () => CtStartAsk(h, "verschieben"), Enabled: Item, Tip: "Zielordner im Projekt eingeben, z. B. „src“. Mit der Maus: auf einen Ordner ziehen."),
            new("copy-to", Many("Kopieren nach …"), () => CtStartAsk(h, "kopieren"), Enabled: Item, Tip: "Zielordner im Projekt eingeben. Mit der Maus: mit gedrückter Strg-Taste auf einen Ordner ziehen."),
            MenuCmd.Separator,
            // T-0810: Mehrfachauswahl – mit der Maus Strg+Klick (Mac ⌘-Klick) bzw. Umschalt+Klick; „Mehrere markieren …“ für Tastatur und Claude (Namen nennen)
            new("select-all", "Alle markieren", () => { CodeTreeSelectAll(h.Prefix); h.Message?.Invoke(s.Msg); if (CtIndex(h.Prefix)?.Nodes.Count >= CtDrawMax) h.Rerender(); }, "Strg+A"), // T-0812: gekürzter Baum – Grenze sichtbar unter dem Baum
            new("select", "Mehrere markieren …", () => CtStartAsk(h, "markieren"), Tip: "Namen im Projekt eingeben, getrennt durch Komma, z. B. „main.py, src/hilfe.py“. Mit der Maus: Strg+Klick bzw. Umschalt+Klick."),
            // T-0811: Bereich nach Namen („a.txt bis src/hilfe.py“) – für Tastatur und Claude; markiert nur, ändert nichts auf der Platte
            new("select-range", "Bereich markieren …", () => CtStartAsk(h, "bereich"), Tip: "Anfang und Ende im Projekt nennen, z. B. „a.txt bis src/hilfe.py“. Mit der Maus: im leeren Bereich einen Rahmen aufziehen; mit der Tastatur: Umschalt+Pfeil."),
            MenuCmd.Separator,
            new("copy-path", Many("Pfad kopieren"), () => CtCopy(h, relative: false)),
            new("copy-rel", Many("Relativen Pfad kopieren"), () => CtCopy(h, relative: true), Enabled: Item),
            new("reveal", CtRevealLabel, () => CtRun(h, () => LaunchAs(s.Sel is { } p && !IsDir() ? Path.GetDirectoryName(p)! : s.Sel ?? h.Root))),
            .. h.Terminal is { } term ? new[] { new MenuCmd("terminal", "Terminal hier", term) } : [],
        ];
        cm = CmdMenu(h.Prefix + "-tree", Build);
        _ctMenu[h.Prefix] = cm; // Korrektur 2 (H7): nach jeder Auswahländerung Sperren auffrischen
        container.ContextMenu = cm;
        // Rechtsklick wählt den Knoten darunter (leere Fläche: das Projekt) – vor dem Öffnen des Menüs
        container.AddHandler(ContextRequestedEvent, (_, e) =>
        {
            var node = (e.Source as Control)?.GetSelfAndLogicalAncestors().OfType<Control>().Select(c => c.Tag).OfType<CtNode>().FirstOrDefault();
            s.Sel = node?.Path;
            // T-0810: Rechtsklick auf einen markierten Eintrag lässt die Auswahl stehen; auf einen anderen (oder die leere Fläche) setzt sie auf ihn – wie gewohnt
            if (node is null || !s.Multi.Any(m => SamePath(m, node.Path))) { if (s.Multi.Count > 0) { s.Multi.Clear(); CtRefreshLook(h.Prefix); } s.Anchor = node?.Path; }
            CmdMenuRefresh(cm);
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        container.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Source is TextBox) return;
            if (e.Key == Key.A && (e.KeyModifiers == KeyModifiers.Control || _style == "mac" && e.KeyModifiers == KeyModifiers.Meta)) { CodeTreeSelectAll(h.Prefix); h.Message?.Invoke(s.Msg); e.Handled = true; } // T-0810
            else if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None && s.Multi.Count > 0) { s.Multi.Clear(); CtRefreshLook(h.Prefix); e.Handled = true; }
            else if (e.Key == Key.F2 && e.KeyModifiers == KeyModifiers.None && Single()) { CtStartAsk(h, "umbenennen"); e.Handled = true; }
            else if ((e.Key == Key.Delete && e.KeyModifiers == KeyModifiers.None || _style == "mac" && e.Key == Key.Back && e.KeyModifiers is KeyModifiers.Meta or KeyModifiers.Control) && Item()) { CtDelete(h, permanentOk: false); e.Handled = true; }
            else if (CtUndoKey(e.Key, e.KeyModifiers) is { } redo) { CtUndoRedo(h, redo); e.Handled = true; } // T-0809: Strg+Z / Strg+Y (Mac ⌘Z / ⇧⌘Z), nur wenn der Baum den Fokus hat
            else if (CtKeyNav(h, e)) e.Handled = true; // T-0811: Pfeile, Umschalt/Strg, Strg+Leertaste, Pos1/Ende, Bild auf/ab, rechts/links, Eingabe, Esc
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        CodeTreeDragDrop(h, container); // T-0809: Ziehen und Ablegen
        CodeTreeBandHook(h, container); // T-0811: Auswahlrahmen im leeren Bereich (nach dem Ziehen eingehängt – Ziehen auf einem Eintrag bleibt Ziehen)
        container.AddHandler(GotFocusEvent, (_, e) =>
        {
            if ((e.Source as Control)?.Tag is not CtNode n) return;
            s.Focus = n.Path; // T-0811: Fokusrahmen folgt dem Tastatur-Fokus
            if (_ctNavFocusing) return; // T-0811 K1 (M3): Tastatur-Bedienung hat schon neu gezeichnet; Strg+Pfeil bewegt nur den Fokus, nicht die Auswahl
            s.Sel = n.Path;
            // T-0811 K1 (M2): Tab oder Klick ohne Zusatztaste setzt auch den Anker (Umschalt/Strg-Klick brauchen den alten Anker bzw. die alte Auswahl)
            var mods = e.NavigationMethod == NavigationMethod.Pointer ? s.ClickMods : e.KeyModifiers;
            if (mods == KeyModifiers.None) s.Anchor = n.Path;
            CmdMenuRefresh(cm);
            CtRefreshLook(h.Prefix, menu: false);
        }, Avalonia.Interactivity.RoutingStrategies.Bubble);
        CtRefreshLook(h.Prefix); // T-0810: Mehrfachauswahl in Dunkel-Gold
        CtAfterHook(h, hadTreeFocus); // T-0811: Fokus nach dem Neuzeichnen (Pfeil rechts/links, Eingabe, Strg+Z, Verschieben) wieder auf den Eintrag – K2: nur, wenn er vorher im Baum lag
    }

    void CtRun(CodeTreeHost h, Action a, bool rerender = true)
    {
        var s = CtState(h.Prefix);
        s.Work = null;
        try { a(); }
        catch (Exception e) when (CtExplain(s, e)) { }
        if (s.Msg.Length > 0) h.Message?.Invoke(s.Msg); // Gegenprüfung M1: die Programm-Meldung (auch für Claude) nennt das Ergebnis, nicht einen alten Stand
        if (rerender) h.Rerender();
    }

    /// <summary>Fehler einer Baum-Aktion als verständliche Meldung mit „Was tun“ (T-0810: herausgelöst, damit Hintergrund-Aufträge dieselben Sätze nutzen).
    /// false = kein bekannter Fehler (wird weitergereicht).</summary>
    bool CtExplain(CodeTreeState s, Exception ex)
    {
        switch (ex)
        {
            case CodeTreeOps.Problem p: s.Msg = p.Sentence + " Was tun: " + p.WhatToDo; s.Bad = true; return true;
            case UnauthorizedAccessException when s.Work is { } w && CtReadOnly(w): // Gegenprüfung H4: schreibgeschützt statt „in einem anderen Programm offen“
                s.Msg = $"„{Path.GetFileName(Path.TrimEndingDirectorySeparator(w))}“ ist schreibgeschützt. Was tun: im Explorer unter „Eigenschaften“ den Haken „Schreibgeschützt“ entfernen und es noch einmal versuchen."; s.Bad = true; return true;
            case UnauthorizedAccessException e:
                // eigene Meldungen (z. B. Kinderprofil) bleiben, wie sie sind
                s.Msg = FriendlyError.IsOwnMessage(e.Message) ? e.Message : "Dafür fehlt die Berechtigung. Was tun: einen Ordner wählen, in dem du schreiben darfst, oder eine erwachsene Person fragen."; s.Bad = true; return true;
            case IOException or InvalidOperationException or ArgumentException:
                var f = FriendlyError.From(ex);
                s.Msg = f.Sentence + (f.Sentence.Contains("Was tun", StringComparison.Ordinal) ? "" : " Was tun: prüfen, ob die Datei gerade in einem anderen Programm offen ist, und es noch einmal versuchen."); s.Bad = true; return true;
        }
        return false;
    }

    /// <summary>Schreibgeschützte Datei – oder ein Ordner, der schreibgeschützte Dateien enthält.</summary>
    static bool CtReadOnly(string p)
    {
        try
        {
            if (File.Exists(p)) return File.GetAttributes(p).HasFlag(FileAttributes.ReadOnly);
            return Directory.Exists(p) && Directory.EnumerateFiles(p, "*", SearchOption.AllDirectories).Take(2000).Any(f => File.GetAttributes(f).HasFlag(FileAttributes.ReadOnly));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    void CtStartAsk(CodeTreeHost h, string ask)
    {
        var s = CtState(h.Prefix);
        if (CtBusyRefuse(h)) return; // T-0810: während im Hintergrund kopiert wird, keine zweite Aktion
        var hadTreeFocus = CtHadFocus(h); // T-0811 K3 (M): das Rückfragefeld bekommt den Fokus nur, wenn die Person im Baum war (nie bei Claudes Klick, nie aus einem fremden Feld)
        var sel = s.Sel; var many = CtSelected(h); // Korrekturrunde 2 (M1): Auswahl der Person VOR dem Abschließen lesen
        CtQueueClose(h); // T-0809 Gegenprüfung S2: offene Kollisionsfrage erst abschließen (Erledigtes als Schritt)
        s.Sel = sel;
        CtRun(h, () =>
        {
            s.Ask = null; s.AskPath = null; s.AskMany = null; s.Msg = ""; s.Bad = false;
            string at, draft; List<string>? askMany = null;
            if (ask is "verschieben" or "kopieren" && s.Multi.Count > 0) // T-0810: alle markierten Einträge (Eltern + Kind nur einmal)
            {
                if (many.Count == 0) throw new CodeTreeOps.Problem("Es ist nichts markiert.", "erst Dateien oder Ordner im Baum markieren (Strg+Klick).");
                foreach (var m in many) CodeTreeOps.Inside(h.Root, m, allowLinkItself: true);
                at = many[0]; askMany = [.. many];
                draft = Path.GetRelativePath(h.Root, Path.GetDirectoryName(at)!) is "." ? "" : Path.GetRelativePath(h.Root, Path.GetDirectoryName(at)!).Replace('\\', '/');
            }
            else if (ask is "umbenennen" or "verschieben" or "kopieren")
            {
                var p = s.Sel ?? throw new CodeTreeOps.Problem("Es ist nichts gewählt.", "erst eine Datei oder einen Ordner im Baum anklicken.");
                at = CodeTreeOps.Inside(h.Root, p, allowLinkItself: true); draft = Path.GetFileName(p);
                if (ask != "umbenennen") draft = Path.GetRelativePath(h.Root, Path.GetDirectoryName(at)!) is "." ? "" : Path.GetRelativePath(h.Root, Path.GetDirectoryName(at)!).Replace('\\', '/'); // T-0809: Zielordner relativ zum Projekt
            }
            else if (ask == "markieren") { at = h.Root; draft = string.Join(", ", CodeTreeSelection(h.Prefix).Where(x => !SamePath(x, h.Root)).Select(x => Path.GetRelativePath(h.Root, x).Replace('\\', '/'))); } // T-0810
            else if (ask == "bereich") { at = h.Root; draft = CtRangeDraft(h); } // T-0811: „a.txt bis src/hilfe.py“
            else { at = CodeTreeOps.TargetDir(h.Root, s.Sel); draft = ""; } // wirft bei Ausbruch (Verknüpfung, außerhalb) – dann keine Rückfrage
            s.Ask = ask; s.AskPath = at; s.Draft = draft; s.AskMany = askMany; // nach Ask (der Setzer leert sie)
        });
        if (s.Ask is not null && hadTreeFocus) Trendo.App.UiThread.Post(() => { if (ActivePageRoot?.GetLogicalDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == h.Prefix + "-tree-name") is { } tb) { tb.Focus(); if (ask == "umbenennen") { tb.SelectionStart = 0; tb.SelectionEnd = Path.GetFileNameWithoutExtension(s.Draft).Length is > 0 and var n ? n : s.Draft.Length; } } });
    }

    /// <summary>Rückfrage bestätigen: Name anlegen bzw. umbenennen (öffentlich für Tests über den Knopf).</summary>
    void CtConfirm(CodeTreeHost h)
    {
        var s = CtState(h.Prefix);
        if (s.Ask is not ("datei" or "ordner" or "umbenennen" or "verschieben" or "kopieren" or "markieren" or "bereich") || s.AskPath is not { } at) return;
        var hadTreeFocus = CtHadFocus(h); // T-0811 K2 (M-neu-1): Klick von außen (z. B. Claude) bei Fokus in einem fremden Feld – dann bleibt der Fokus dort
        if (s.Ask is "markieren" or "bereich") // T-0810: Einträge nach Namen markieren; T-0811: Bereich „von – bis“ – ändert nichts auf der Platte
        {
            var range = s.Ask == "bereich";
            CtRun(h, () => { if (range) CtSelectRangeByNames(h, s.Draft); else CtSelectByNames(h, s.Draft); s.Ask = null; s.AskPath = null; s.Bad = false; });
            return;
        }
        if (s.Ask is "verschieben" or "kopieren") // T-0809: Zielordner aus der Eingabe, dann derselbe Weg wie Ziehen und Ablegen (Kollision fragt)
        {
            var copy = s.Ask == "kopieren"; string? dir = null;
            CtRun(h, () => { s.Work = at; dir = CodeTreeOps.FolderFromInput(h.Root, s.Draft); }, rerender: false);
            if (dir is null) { h.Rerender(); return; }
            var items = s.AskMany ?? [at]; // T-0810: mehrere markierte Einträge
            s.Ask = null; s.AskPath = null; s.AskMany = null;
            CtTransfer(h, items, dir, copy);
            return;
        }
        CtRun(h, () =>
        {
            s.Work = at;
            var name = s.Draft;
            if (CodeTreeOps.NameProblem(name) is { } bad) throw bad;
            switch (s.Ask)
            {
                case "datei":
                {
                    UserFile(Path.Combine(at, name)); // T-0764: Ort/Name bestimmt der Nutzer – Kinder nur Freigabe, keine ausführbare Endung
                    var f = CodeTreeOps.NewFile(h.Root, at, name);
                    _core.Audit.Append(CurrentPrincipal.Name, "code.tree.new", Path.GetRelativePath(h.Root, f));
                    CtUndoOf(h.Root).RecordNew(f, folder: false); // T-0809
                    s.Sel = f; s.Msg = $"„{name}“ angelegt."; h.OpenFile(f);
                    break;
                }
                case "ordner":
                {
                    UserFile(Path.Combine(at, name));
                    var f = CodeTreeOps.NewFolder(h.Root, at, name);
                    _core.Audit.Append(CurrentPrincipal.Name, "code.tree.newfolder", Path.GetRelativePath(h.Root, f));
                    CtUndoOf(h.Root).RecordNew(f, folder: true); // T-0809
                    s.Sel = f; s.Msg = $"Ordner „{name}“ angelegt.";
                    break;
                }
                default:
                {
                    if (h.Unsaved(at) is { } why) throw new CodeTreeOps.Problem(why, "erst speichern (Strg+S) oder die Änderungen verwerfen, dann umbenennen.");
                    UserFile(Path.Combine(Path.GetDirectoryName(at)!, name)); UserFile(at);
                    var f = CodeTreeOps.Rename(h.Root, at, name);
                    _core.Audit.Append(CurrentPrincipal.Name, "code.tree.rename", Path.GetRelativePath(h.Root, f));
                    if (!string.Equals(at, f, StringComparison.Ordinal)) CtUndoOf(h.Root).RecordRename(at, f); // T-0809
                    h.Moved(at, f); s.Sel = f; s.Anchor = f; s.Focus = f; s.KeyNav = hadTreeFocus; s.Msg = $"Umbenannt in „{name}“."; // T-0811 K1 (M2): Fokus/Anker auf den neuen Namen; K2: Tastaturfokus nur zurück in den Baum, wenn er vorher dort lag
                    break;
                }
            }
            s.Ask = null; s.AskPath = null; s.Bad = false;
        });
    }

    void CtCancel(CodeTreeHost h) { var s = CtState(h.Prefix); s.Ask = null; s.AskPath = null; s.AskMany = null; s.Msg = ""; s.Bad = false; h.Rerender(); }

    /// <summary>Löschen: in den Papierkorb (Windows-Papierkorb, Mac/Linux-Papierkorb; Testmodus: Testordner). Gibt es keinen Papierkorb,
    /// wird nichts gelöscht – erst nach „Ja, endgültig löschen“ (<paramref name="permanentOk"/>).</summary>
    void CtDelete(CodeTreeHost h, bool permanentOk, IReadOnlyList<string>? confirmed = null)
    {
        var s = CtState(h.Prefix);
        if (CtBusyRefuse(h)) return; // T-0810
        if (permanentOk && (confirmed is null || s.Ask != "endgueltig" || !ReferenceEquals(confirmed, s.NukeSet)))
        {
            // Korrektur 1 (S1): endgültig nur, was in der gerade angezeigten Frage stand – sonst nichts.
            // Korrektur 2 (H6): eine andere offene Frage (z. B. Namenskollision) bleibt unangetastet – geschlossen wird nur eine veraltete Endgültig-Frage
            if (s.Ask == "endgueltig") { s.Ask = null; s.AskPath = null; s.Msg = "Diese Frage ist nicht mehr aktuell – es wurde nichts gelöscht. Was tun: noch einmal „Löschen“ wählen."; s.Bad = true; h.Rerender(); }
            return;
        }
        var target = permanentOk ? confirmed![0] : s.Sel; // Korrekturrunde 2 (M1): Ziel VOR dem Abschließen einer offenen Frage lesen
        List<string>? many = permanentOk ? [.. confirmed!] : s.Multi.Count > 0 ? [.. CtSelected(h)] : null; // T-0810: mehrere markierte Einträge
        CtQueueClose(h); // T-0809 Gegenprüfung S2 (ändert die Auswahl nicht)
        if (many is { Count: > 1 }) { CtDeleteMany(h, many, permanentOk); return; }
        if (many is { Count: 1 }) target = many[0];
        if (target is null) return;
        CtRun(h, () =>
        {
            s.Work = target;
            s.Ask = null; s.AskPath = null; s.Bad = false;
            if (h.Unsaved(target) is { } why) throw new CodeTreeOps.Problem(why, "erst speichern (Strg+S) oder die Änderungen verwerfen, dann löschen.");
            UserFile(target);
            string? bin;
            try { bin = CodeTreeOps.Delete(h.Root, target, CtFiles, OperatingSystem.IsWindows() ? FileBrowser.SystemRecycle : null, permanentOk); }
            catch (NoRecycleBinException e)
            {
                s.Ask = "endgueltig"; s.AskPath = target; s.NukeSet = new[] { target }; s.Msg = e.Message + " Endgültig gelöscht lässt es sich nicht rückgängig machen. Was tun: „Ja, endgültig löschen“ – oder abbrechen und die Datei vorher sichern."; s.Bad = true;
                return;
            }
            _core.Audit.Append(CurrentPrincipal.Name, "code.tree.delete", Path.GetRelativePath(h.Root, target) + (bin is null ? " (endgültig)" : " (Papierkorb)"));
            CtUndoOf(h.Root).RecordDelete(target, bin is not null && CtFiles.IsTrashLocation(bin) ? bin : null); // T-0809: zurückholbar, wenn es im Papierkorb liegt
            h.Moved(target, null);
            var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(target));
            s.Msg = bin is not null && CtFiles.IsTrashLocation(bin) ? $"„{name}“ liegt im Papierkorb." : $"„{name}“ wurde endgültig gelöscht.";
            if (s.Sel is { } sel && (SamePath(sel, target) || sel.StartsWith(Path.TrimEndingDirectorySeparator(target) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))) s.Sel = null;
        });
    }

    /// <summary>T-0810: mehrere Einträge in den Papierkorb – EIN Rückgängig-Schritt. Erst alles prüfen (im Projekt, ungespeicherte Änderungen, Kinderprofil,
    /// Papierkorb vorhanden), dann löschen. Fehlt für einen Eintrag der Papierkorb, fragt Trendo für alle („Ja, endgültig löschen“). Geht mitten drin etwas schief,
    /// bleibt das schon Gelöschte ein Rückgängig-Schritt, und die Meldung sagt ehrlich, was schon im Papierkorb liegt.</summary>
    void CtDeleteMany(CodeTreeHost h, IReadOnlyList<string> targets, bool permanentOk)
    {
        var s = CtState(h.Prefix);
        CtRun(h, () =>
        {
            s.Ask = null; s.AskPath = null; s.AskMany = null; s.Bad = false;
            foreach (var t in targets)
            {
                s.Work = t;
                CodeTreeOps.Inside(h.Root, t, allowLinkItself: true);
                if (SamePath(t, h.Root)) throw new CodeTreeOps.Problem("Den ganzen Projektordner löscht der Dateibaum nicht.", "einzelne Dateien oder Unterordner markieren.");
                if (!File.Exists(t) && !Directory.Exists(t)) throw new CodeTreeOps.Problem($"„{Path.GetFileName(t)}“ gibt es nicht mehr.", "den Dateibaum neu laden.");
                if (h.Unsaved(t) is { } why) throw new CodeTreeOps.Problem(why, "erst speichern (Strg+S) oder die Änderungen verwerfen, dann löschen.");
                UserFile(t);
            }
            if (!permanentOk && targets.FirstOrDefault(t => CtFiles.TrashProblem(t) is not null) is { } nb)
            {
                s.Ask = "endgueltig"; s.AskPath = nb; s.NukeSet = targets.ToArray(); s.Bad = true;
                s.Msg = $"Für „{Path.GetFileName(nb)}“ gibt es keinen Papierkorb ({CtFiles.TrashProblem(nb)}). Endgültig gelöscht lässt es sich nicht rückgängig machen. Was tun: „Ja, endgültig löschen“ für alle {targets.Count} Einträge ({CtNames(targets)}) – oder abbrechen und die Dateien vorher sichern.";
                return;
            }
            var done = new List<(string From, string? Trash)>();
            foreach (var t in targets)
            {
                s.Work = t;
                string? bin;
                try { bin = CodeTreeOps.Delete(h.Root, t, CtFiles, OperatingSystem.IsWindows() ? FileBrowser.SystemRecycle : null, permanentOk); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or CodeTreeOps.Problem)
                {
                    CtUndoOf(h.Root).RecordDeleteMany(done);
                    CtExplain(s, e);
                    if (done.Count > 0) s.Msg = $"Bei „{Path.GetFileName(t)}“ ging es nicht weiter: {s.Msg} Schon erledigt: {done.Count} von {targets.Count} Einträgen liegen im Papierkorb – Strg+Z holt sie zurück; die übrigen sind unverändert.";
                    s.Sel = null; s.Multi.Clear();
                    return;
                }
                var trash = bin is not null && CtFiles.IsTrashLocation(bin) ? bin : null;
                done.Add((t, trash));
                _core.Audit.Append(CurrentPrincipal.Name, "code.tree.delete", Path.GetRelativePath(h.Root, t) + (trash is null ? " (endgültig)" : " (Papierkorb)"));
                h.Moved(t, null);
            }
            CtUndoOf(h.Root).RecordDeleteMany(done);
            var inBin = done.Count(d => d.Trash is not null);
            s.Msg = inBin == done.Count ? $"{done.Count} Einträge liegen im Papierkorb. Rückgängig: Strg+Z." : $"{done.Count} Einträge gelöscht, davon {done.Count - inBin} endgültig.";
            s.Sel = null; s.Multi.Clear();
        });
    }

    /// <summary>Korrektur 1: Namen für Rückfragen und Zustimmung („a.txt, b.txt und 3 weitere“).</summary>
    static string CtNames(IReadOnlyList<string> paths, int max = 5) =>
        string.Join(", ", paths.Take(max).Select(p => "„" + Path.GetFileName(Path.TrimEndingDirectorySeparator(p)) + "“")) + (paths.Count > max ? $" und {paths.Count - max} weitere" : "");

    void CtCopy(CodeTreeHost h, bool relative)
    {
        var s = CtState(h.Prefix);
        CtRun(h, () =>
        {
            if (s.Multi.Count > 1) // T-0810: alle markierten Pfade, je Zeile einer
            {
                var all = string.Join(Environment.NewLine, s.Multi.Select(p => CodeTreeOps.CopyPath(h.Root, p, relative)));
                LastClipboardText = all;
                if (Clipboard is { } c) _ = c.SetTextAsync(all);
                s.Msg = $"{s.Multi.Count} {(relative ? "relative Pfade" : "Pfade")} kopiert."; s.Bad = false;
                return;
            }
            var text = CodeTreeOps.CopyPath(h.Root, s.Sel ?? h.Root, relative);
            LastClipboardText = text;
            if (Clipboard is { } cb) _ = cb.SetTextAsync(text);
            s.Msg = (relative ? "Relativer Pfad" : "Pfad") + " kopiert."; s.Bad = false;
        });
    }

    /// <summary>Rückfrage und Meldung über dem Baum: Namensfeld mit „Anlegen“/„Umbenennen“ und „Abbrechen“ (Eingabe bestätigt, Esc bricht ab)
    /// bzw. „Ja, endgültig löschen“/„Abbrechen“. Ohne Rückfrage nur die letzte Meldung.</summary>
    Control CodeTreeAskPanel(CodeTreeHost h)
    {
        var s = CtState(h.Prefix); var p = h.Prefix;
        var sp = new StackPanel { Name = p + "-tree-ask", Spacing = 4, Margin = new Thickness(2, 0, 2, 6) };
        CodeTreeProgressPanel(h, sp); // T-0810: Fortschritt mit „Abbrechen“, solange im Hintergrund kopiert oder verschoben wird
        if (s.Ask is "datei" or "ordner" or "umbenennen" or "verschieben" or "kopieren" or "markieren" or "bereich" && s.AskPath is { } at)
        {
            var where = Path.GetRelativePath(h.Root, s.Ask == "umbenennen" ? at : at) is "." ? Path.GetFileName(Path.TrimEndingDirectorySeparator(h.Root)) : Path.GetRelativePath(h.Root, at);
            var what = s.AskMany is { Count: > 1 } am ? $"{am.Count} Einträge" : $"„{Path.GetFileName(at)}“"; // T-0810
            sp.Children.Add(new TextBlock { Text = s.Ask switch { "datei" => $"Neue Datei in „{where}“:", "ordner" => $"Neuer Ordner in „{where}“:",
                "verschieben" => $"{what} verschieben nach (Ordner im Projekt, leer = oberste Ebene):", "kopieren" => $"{what} kopieren nach (Ordner im Projekt, leer = oberste Ebene):",
                "markieren" => "Diese Einträge markieren (Namen im Projekt, getrennt durch Komma):",
                "bereich" => "Diesen Bereich markieren (Anfang „bis“ Ende, Namen im Projekt):",
                _ => $"Neuer Name für „{Path.GetFileName(at)}“:" }, Foreground = Muted, FontSize = 11.5, TextWrapping = TextWrapping.Wrap });
            var tb = new TextBox { Name = p + "-tree-name", Text = s.Draft, PlaceholderText = s.Ask switch { "ordner" => "z. B. tests", "verschieben" or "kopieren" => "z. B. src/tools", "markieren" => "z. B. main.py, src/hilfe.py", "bereich" => "z. B. a.txt bis src/hilfe.py", _ => "z. B. hallo.py" }, FontSize = 12 };
            tb.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) s.Draft = tb.Text ?? ""; }; // sofort (TextChanged kommt verzögert)
            tb.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; CtConfirm(h); } else if (e.Key == Key.Escape) { e.Handled = true; CtCancel(h); } };
            // „Markieren“ ändert nichts auf der Platte – eigener Name, damit Claude dafür keine Zustimmung braucht („*-tree-name-ok“ fragt immer)
            var ok = new Button { Name = p + (s.Ask is "markieren" or "bereich" ? "-tree-select-ok" : "-tree-name-ok"), Content = s.Ask switch { "umbenennen" => "Umbenennen", "verschieben" => "Verschieben", "kopieren" => "Kopieren", "markieren" or "bereich" => "Markieren", _ => "Anlegen" }, FontSize = 12, Padding = new Thickness(10, 3) };
            ok.Click += (_, _) => CtConfirm(h);
            var no = new Button { Name = p + "-tree-name-cancel", Content = "Abbrechen", FontSize = 12, Padding = new Thickness(10, 3), Margin = new Thickness(6, 0, 0, 0) };
            no.Click += (_, _) => CtCancel(h);
            sp.Children.Add(tb);
            sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { ok, no } });
        }
        else if (s.Ask == "endgueltig" && s.AskPath is { } gone)
        {
            var yes = new Button { Name = p + "-tree-nuke-yes", Content = "Ja, endgültig löschen", FontSize = 12, Padding = new Thickness(10, 3), Background = Brush.Parse("#7F1D1D"), Foreground = Brushes.White };
            var nuke = s.NukeSet; // Korrektur 1 (S1): genau die Liste dieser Frage
            yes.Click += (_, _) => CtDelete(h, permanentOk: true, nuke);
            var no = new Button { Name = p + "-tree-nuke-no", Content = "Abbrechen", FontSize = 12, Padding = new Thickness(10, 3), Margin = new Thickness(6, 0, 0, 0) };
            no.Click += (_, _) => { s.Ask = null; s.AskPath = null; s.Msg = "Abgebrochen – es wurde nichts gelöscht."; s.Bad = false; h.Rerender(); };
            sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { yes, no } });
            _ = gone;
        }
        else CodeTreeAskMore(h, sp); // T-0809: Namenskollision beim Ablegen, Rückgängig ohne Papierkorb
        sp.Children.Add(CodeTreeDropHint(h)); // T-0809: Hinweis beim Ziehen (verbotenes Ziel)
        if (s.Msg.Length > 0) sp.Children.Insert(s.Ask is "endgueltig" or "konflikt" or "undo-endgueltig" ? 0 : sp.Children.Count, new TextBlock { Name = p + "-tree-msg", Text = s.Msg, Foreground = s.Bad ? SchriftFarbe("#FCA5A5") : SchriftFarbe("#F5B83D"), FontSize = 11.5, TextWrapping = TextWrapping.Wrap });
        return sp;
    }
}
