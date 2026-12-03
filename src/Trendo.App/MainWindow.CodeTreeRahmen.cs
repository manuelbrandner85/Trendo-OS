using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core;

namespace Trendo.App;

/// <summary>T-0811 Korrektur 1 (H5): Knopf eines Eintrags im Dateibaum – sieht aus wie ein normaler Knopf, meldet Bildschirmlesern aber das Auswahl-Muster
/// (markiert?, wählen, dazunehmen, wegnehmen).</summary>
sealed class CtTreeButton : Button
{
    protected override Type StyleKeyOverride => typeof(Button);
    /// <summary>Auswahl über den Bildschirmleser: 0 = nur diesen wählen, 1 = dazunehmen, 2 = wegnehmen.</summary>
    internal Action<int>? SelectOp;
    protected override AutomationPeer OnCreateAutomationPeer() => new CtTreePeer(this);
}

/// <summary>Automatisierungs-Gegenstück eines Baum-Eintrags: Knopf (Öffnen) plus Auswahl-Muster.</summary>
sealed class CtTreePeer(CtTreeButton owner) : ButtonAutomationPeer(owner), ISelectionItemProvider
{
    public bool IsSelected => owner.Classes.Contains("ct-markiert") || owner.Classes.Contains("ct-gewaehlt");
    public ISelectionProvider? SelectionContainer => null;
    public void Select() => owner.SelectOp?.Invoke(0);
    public void AddToSelection() => owner.SelectOp?.Invoke(1);
    public void RemoveFromSelection() => owner.SelectOp?.Invoke(2);
}

/// <summary>T-0811: Dateibaum Stufe 3 (Code-Editor, „Code mit KI“) – Auswahlrahmen mit der Maus und Tastatur-Auswahl wie im Dateibaum von VS Code /
/// JetBrains / Windows-Explorer (eigene Umsetzung). Im leeren Bereich der Baumfläche aufziehen = Rahmen (Dunkel-Gold, halbtransparent), alle berührten
/// Einträge werden markiert, mit Strg (Mac ⌘) umgeschaltet; am oberen/unteren Rand scrollt der Baum mit. Ein Ziehen, das auf einem Eintrag beginnt, bleibt
/// Ziehen und Ablegen (T-0809). Ein Klick ohne Bewegung ins Leere hebt die Auswahl auf. Pfeile bewegen den Fokus (eigener Rahmen, getrennt von der
/// Markierung), Umschalt erweitert vom Anker, Strg bewegt nur den Fokus, Strg+Leertaste schaltet um, Pos1/Ende, Bild auf/ab, rechts/links klappt auf/zu.
/// Die Auswahllogik selbst liegt im Kern (<see cref="CodeTreeAuswahl"/>); Markieren ändert nie etwas auf der Platte.
/// Korrektur 1: Knoten-Verzeichnis je Baum (kein Durchlauf und kein Plattenzugriff je Taste), nur geänderte Einträge neu zeichnen, Tasten nur auf
/// Einträgen, Fokus/Anker nach Umbenennen und Löschen, Rahmen nur in der Baumfläche.</summary>
public partial class MainWindow
{
    /// <summary>Laufendes Aufziehen eines Rahmens: Startpunkt (im Baum-Inhalt), Auswahl davor (für Strg), letzte Zeigerstelle in der Ansicht.</summary>
    sealed class CtBandDrag
    {
        public Point Start; public bool Moved; public bool Toggle; public List<string> Basis = [];
        public bool OnRow; // T-0812 (Punkt 1): begonnen im freien Bereich rechts neben dem Namen eines Eintrags – ohne Bewegung bleibt es ein normaler Klick auf den Eintrag
        public Point LastView; public DispatcherTimer? Timer;
        public Vector C0; // Baum-Inhalt = Stelle in der Ansicht + Bildlauf + C0 (beim Drücken bestimmt; hängt nicht davon ab, ob das Layout nach dem Scrollen schon lief)
    }

    /// <summary>T-0811 K1 (M3): Knoten-Verzeichnis eines gezeichneten Baums – Knöpfe und Pfade in Reihenfolge, Stelle je Pfad.</summary>
    sealed class CtIx(Control container, List<Button> nodes, List<string> paths, Dictionary<string, int> at)
    {
        public readonly Control Container = container; public readonly List<Button> Nodes = nodes; public readonly List<string> Paths = paths; public readonly Dictionary<string, int> At = at;
        public int Find(string? p) => p is null ? -1 : At.TryGetValue(Path.TrimEndingDirectorySeparator(p), out var i) ? i : -1;
    }

    /// <summary>Höchstzahl gezeichneter Einträge (Code-Editor und Code mit KI zeichnen je höchstens 800).</summary>
    internal const int CtDrawMax = 800;

    readonly Dictionary<string, (Panel Layer, Border Rect)> _ctBandUi = [];
    readonly Dictionary<string, CtBandDrag> _ctBandDrag = [];
    readonly Dictionary<string, TextBlock> _ctCount = [];
    readonly Dictionary<string, CtIx> _ctIndex = [];
    readonly ConditionalWeakTable<Button, StrongBox<int>> _ctApplied = new(); // zuletzt gezeichneter Zustand je Knopf (markiert/fokussiert/gewählt)
    readonly ConditionalWeakTable<Button, StrongBox<Thickness>> _ctPad = new(); // Innenabstand beim Zeichnen – Rand + Abstand bleiben gleich, die Zeile wächst nicht
    bool _ctNavFocusing; // Fokus wird von der Tastatur-Bedienung gesetzt (dann bleibt die Auswahl, wie sie ist)
    string? _ctSpaceUp; // Korrektur 1 (H6): Baum, in dem Strg+Leertaste behandelt wurde – nur dort wird das Loslassen der Leertaste verschluckt
    string? _ctFocusOwner; // Korrektur 2: Baum, dem der Tastaturfokus zuletzt gehörte (Eintrag oder Rückfrage-/Fortschrittsfeld) – gilt weiter, wenn das Neuzeichnen das Element entfernt
    bool _ctFocusWatch;
    FocusMark? _ctOtherFocus; // Korrektur 2/3: zuletzt fokussiertes fremdes Element (z. B. „ce-new-name“, die Eingabefläche des Editors) – baut das Neuzeichnen die Seite neu, bekommt es den Fokus zurück

    static readonly IBrush CtBandFill = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.FromArgb(0x38, 0xF5, 0xB8, 0x3D)); // Dunkel-Gold, halbtransparent; unveränderlich (Wächter T-0801 P6)
    static readonly IBrush CtFocusBrush = Brush.Parse("#C9B27A"); // Fokusrahmen: helles Gold, deutlich anders als die Markierung
    static readonly IBrush CtSingleBack = Brush.Parse("#1F2633"); // gewählt (Einzelauswahl), wie bisher beim Neuzeichnen
    static readonly StringComparer CtCmp = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>T-0812 (Punkt 2): laufende Strg+Umschalt-Folge je Baum – Grundauswahl, zuletzt gesetzte Auswahl, Anker.</summary>
    readonly Dictionary<string, (List<string> Basis, List<string> Last, string Anchor)> _ctAddRange = [];
    static bool CtSameSet(IReadOnlyList<string> a, IReadOnlyList<string> b) => a.Count == b.Count && a.All(x => b.Any(y => CodeTreeAuswahl.Same(x, y)));

    /// <summary>Für Tests und Claude: Eintrag mit dem Tastatur-Fokus (null = keiner).</summary>
    public string? CodeTreeFocus(string prefix) => CtState(prefix).Focus;
    /// <summary>Für Tests: Statuszeile („5 markiert“, leer = nichts markiert).</summary>
    public string CodeTreeCountText(string prefix) => CodeTreeAuswahl.CountText(CtState(prefix).Multi.Count);
    /// <summary>Für Tests: wird gerade ein Auswahlrahmen aufgezogen (sichtbar)?</summary>
    public bool CodeTreeBandShown(string prefix) => _ctBandUi.TryGetValue(prefix, out var b) && b.Rect.IsVisible;

    /// <summary>Inhalt des Baums mit einer Ebene für den Rahmen darüber (in denselben Koordinaten, scrollt mit). Unter dem letzten Eintrag bleibt
    /// immer ein freier Streifen – dort beginnt ein Rahmen auch in einem vollen Baum.</summary>
    Control CtBandLayer(string prefix, Control tree)
    {
        tree.Margin = new Thickness(tree.Margin.Left, tree.Margin.Top, tree.Margin.Right, tree.Margin.Bottom + 32);
        var rect = new Border { Name = prefix + "-tree-band", IsVisible = false, IsHitTestVisible = false, Background = CtBandFill, BorderBrush = CtGoldBrush, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(2) };
        var layer = new Panel { Name = prefix + "-tree-layer", Background = Brushes.Transparent, Children = { tree, new Canvas { IsHitTestVisible = false, Children = { rect } } } };
        _ctBandUi[prefix] = (layer, rect);
        return layer;
    }

    /// <summary>Statuszeile unter dem Baum: „5 markiert“ (nur sichtbar, wenn etwas markiert ist); Bildschirmleser lesen Änderungen vor.</summary>
    TextBlock CtCountLine(string prefix)
    {
        var n = CtState(prefix).Multi.Count;
        var t = new TextBlock { Name = prefix + "-tree-count", Text = CodeTreeAuswahl.CountText(n), IsVisible = n > 0, Foreground = CtGoldBrush, FontSize = 11.5, Margin = new Thickness(6, 4, 6, 0) };
        AutomationProperties.SetLiveSetting(t, AutomationLiveSetting.Polite);
        DockPanel.SetDock(t, Avalonia.Controls.Dock.Bottom); // im Code-Editor unter dem Baum (DockPanel), sonst ohne Wirkung
        _ctCount[prefix] = t;
        return t;
    }

    // ───────────── Knoten-Verzeichnis (Korrektur 1, M2/M3) ─────────────

    /// <summary>Verzeichnis des gerade gezeichneten Baums (baut es nach, falls der Baum neu ist).</summary>
    CtIx? CtIndex(string prefix)
    {
        if (!_ctContainer.TryGetValue(prefix, out var c)) return null;
        if (_ctIndex.TryGetValue(prefix, out var ix) && ReferenceEquals(ix.Container, c)) return ix;
        return _ctIndex[prefix] = CtIndexOf(c);
    }

    static CtIx CtIndexOf(Control container)
    {
        var nodes = new List<Button>(); var paths = new List<string>(); var at = new Dictionary<string, int>(CtCmp);
        foreach (var b in container.GetLogicalDescendants().OfType<Button>())
        {
            if (b.Tag is not CtNode n) continue;
            var key = Path.TrimEndingDirectorySeparator(n.Path);
            if (!at.TryAdd(key, nodes.Count)) continue;
            nodes.Add(b); paths.Add(n.Path);
        }
        return new CtIx(container, nodes, paths, at);
    }

    /// <summary>Beim Neuzeichnen: Verzeichnis bauen, Name/Ebene/Position je Eintrag (einmal, nicht je Taste), Fokus und Anker bereinigen. Ist der fokussierte
    /// Eintrag weg (gelöscht, verschoben), geht der Fokus auf den Nachbarn (erst den nächsten, sonst den vorigen); lag der Tastaturfokus im Baum, kommt er dorthin zurück.</summary>
    void CtIndexBuild(CodeTreeHost h, Control container, bool hadTreeFocus)
    {
        var s = CtState(h.Prefix); var p = h.Prefix;
        _ctIndex.TryGetValue(p, out var old);
        var ix = _ctIndex[p] = CtIndexOf(container);
        var rootN = Path.TrimEndingDirectorySeparator(h.Root);
        for (var i = 0; i < ix.Nodes.Count; i++)
        {
            var b = ix.Nodes[i]; var n = (CtNode)b.Tag!;
            var dir = n.IsDir ?? Directory.Exists(n.Path);
            var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(n.Path));
            AutomationProperties.SetName(b, dir ? $"{name}, Ordner, {(h.IsCollapsed?.Invoke(n.Path) == true ? "zugeklappt" : "aufgeklappt")}" : $"{name}, Datei");
            var rel = n.Path.Length > rootN.Length ? n.Path[(rootN.Length + 1)..] : "";
            AutomationProperties.SetHelpText(b, $"Ebene {1 + rel.Count(c => c == Path.DirectorySeparatorChar || c == Path.AltDirectorySeparatorChar)}");
            AutomationProperties.SetPositionInSet(b, i + 1); AutomationProperties.SetSizeOfSet(b, ix.Nodes.Count);
            if (b is CtTreeButton tb) { var path = n.Path; tb.SelectOp = op => CtPeerSelect(p, path, op); }
        }
        AutomationProperties.SetName(container, "Dateibaum");
        bool Valid(string? x) => x is not null && (File.Exists(x) || Directory.Exists(x)) && CtUnder(x, h.Root) && !SamePath(x, h.Root);
        if (s.Focus is { } f && !Valid(f))
        {
            string? next = null;
            if (old is not null && old.Find(f) is var k and >= 0)
            {
                for (var j = k + 1; j < old.Paths.Count && next is null; j++) if (ix.Find(old.Paths[j]) >= 0) next = old.Paths[j];
                for (var j = k - 1; j >= 0 && next is null; j--) if (ix.Find(old.Paths[j]) >= 0) next = old.Paths[j];
            }
            s.Focus = next;
            if (next is not null && hadTreeFocus) s.KeyNav = true; // Tastaturfokus auf den Nachbarn
        }
        if (!Valid(s.Anchor)) s.Anchor = Valid(s.Sel) ? s.Sel : s.Focus;
    }

    /// <summary>Auswahl über den Bildschirmleser (Auswahl-Muster): nur diesen, dazunehmen, wegnehmen.</summary>
    void CtPeerSelect(string prefix, string path, int op)
    {
        var s = CtState(prefix);
        if (op == 0) CodeTreeSelect(prefix, path);
        else
        {
            if (s.Multi.Count == 0 && s.Sel is { } one) s.Multi.Add(one);
            var has = s.Multi.Any(x => CtCmp.Equals(Path.TrimEndingDirectorySeparator(x), Path.TrimEndingDirectorySeparator(path)));
            if (op == 1 && !has || op == 2 && has) s.Multi = CodeTreeAuswahl.Toggle(s.Multi, path);
            s.Sel = s.Multi.LastOrDefault(); s.Focus = path;
        }
        CtRefreshLook(prefix);
    }

    /// <summary>Aussehen und Bildschirmleser-Zustand der Einträge auffrischen – nur Knöpfe, deren Zustand (markiert, fokussiert, gewählt) sich geändert hat.</summary>
    void CtRefreshNodes(string prefix)
    {
        if (CtIndex(prefix) is not { } ix) return;
        var s = CtState(prefix);
        var marked = new HashSet<int>();
        foreach (var m in s.Multi) if (ix.Find(m) is var k and >= 0) marked.Add(k);
        var fi = ix.Find(s.Focus); var si = s.Multi.Count == 0 ? ix.Find(s.Sel) : -1;
        for (var i = 0; i < ix.Nodes.Count; i++)
        {
            var on = marked.Contains(i); var focused = i == fi; var single = i == si;
            var code = 8 | (on ? 1 : 0) | (focused ? 2 : 0) | (single ? 4 : 0);
            var b = ix.Nodes[i];
            var box = _ctApplied.GetOrCreateValue(b);
            if (box.Value == code) continue;
            box.Value = code;
            if (!_ctLook.TryGetValue(b, out var look)) _ctLook.Add(b, look = new CtLook(b.Background, b.BorderBrush, b.BorderThickness));
            var pad = _ctPad.GetValue(b, x => new StrongBox<Thickness>(x.Padding)).Value;
            Thickness thick;
            if (on) { b.Background = CtSelBack; b.BorderBrush = CtGoldBrush; thick = new Thickness(focused ? 2 : 1); }
            else
            {
                var wasSingle = look.Back is ISolidColorBrush bb && bb.Color == ((ISolidColorBrush)CtSingleBack).Color;
                var plain = look.Back is null || look.Back is ISolidColorBrush tb && tb.Color.A == 0;
                b.Background = single ? (plain ? CtSingleBack : look.Back) : wasSingle ? Brushes.Transparent : look.Back;
                b.BorderBrush = focused ? CtFocusBrush : look.Border;
                thick = focused ? new Thickness(1) : look.Thick;
            }
            // Korrektur 1: Rand und Innenabstand zusammen gleich – sonst wird eine markierte Zeile 2 Bildpunkte höher und alles darunter rutscht (beim Rahmen verrutschten die Treffer)
            b.BorderThickness = thick;
            b.Padding = new Thickness(Math.Max(0, pad.Left + look.Thick.Left - thick.Left), Math.Max(0, pad.Top + look.Thick.Top - thick.Top), Math.Max(0, pad.Right + look.Thick.Right - thick.Right), Math.Max(0, pad.Bottom + look.Thick.Bottom - thick.Bottom));
            b.Classes.Set("ct-markiert", on); b.Classes.Set("ct-fokus", focused); b.Classes.Set("ct-gewaehlt", single);
            AutomationProperties.SetItemStatus(b, on && focused ? "markiert, fokussiert" : on ? "markiert" : focused ? "fokussiert" : single ? "gewählt" : "");
        }
        CtCountRefresh(prefix, ix.Container);
    }

    /// <summary>Statuszeile und Anzahl für Bildschirmleser. Wird die Markierung aufgehoben, bleibt die Zeile bis zum nächsten Neuzeichnen stehen und sagt
    /// „Nichts markiert“ bzw. „Markierung aufgehoben“ (Korrektur 1, H5 – sonst hörte man nichts).</summary>
    void CtCountRefresh(string prefix, Control container)
    {
        var s = CtState(prefix); var n = s.Multi.Count;
        if (_ctCount.TryGetValue(prefix, out var t))
        {
            if (n > 0) { t.Text = CodeTreeAuswahl.CountText(n); t.IsVisible = true; }
            else if (t.IsVisible) t.Text = s.Sel is null ? "Nichts markiert" : "Markierung aufgehoben";
        }
        AutomationProperties.SetItemStatus(container, n > 0 ? CodeTreeAuswahl.CountText(n) : s.Sel is null ? "Nichts markiert" : "1 gewählt");
    }

    /// <summary>Knopf eines Eintrags im Baum (null = nicht gezeichnet).</summary>
    Button? CtNodeButton(string prefix, string? path) => CtIndex(prefix) is { } ix && ix.Find(path) is var i and >= 0 ? ix.Nodes[i] : null;

    /// <summary>Tastatur-Fokus auf einen Eintrag legen, ohne die Auswahl zu ändern, und ihn sichtbar machen (der Fokus folgt dem Scrollen).</summary>
    void CtFocusNode(string prefix, string? path)
    {
        if (CtNodeButton(prefix, path) is not { } b) return;
        _ctNavFocusing = true;
        try { b.Focus(); } // ohne den weißen System-Fokusrahmen – der eigene Fokusrahmen (helles Gold) zeigt ihn
        finally { _ctNavFocusing = false; }
        b.BringIntoView();
    }

    /// <summary>Gehört das Element zum Baum <paramref name="prefix"/>? Einträge („…-node-…“) und Felder/Knöpfe der Rückfrage und des Fortschritts („…-tree-…“) –
    /// Korrektur 3 (H2/H3): und nur, wenn es im Baum-Container liegt (Vorfahre mit dem Namen des Containers, z. B. „ce-explorer“ bzw. „ca-tree-card“; auch das Menü des Baums).
    /// Ein gleich benanntes Element außerhalb (gespiegelter Knopf, Werkzeugleiste) zählt nicht.</summary>
    bool CtOwns(string prefix, Control? c)
    {
        if (c?.Name is not { } n || !(n.StartsWith(prefix + "-node-", StringComparison.Ordinal) || n.StartsWith(prefix + "-tree-", StringComparison.Ordinal))) return false;
        if (!_ctContainer.TryGetValue(prefix, out var box)) return false;
        foreach (var a in c.GetLogicalAncestors().OfType<Control>())
            if (ReferenceEquals(a, box) || box.Name is { Length: > 0 } bn && a.Name == bn) return true;
        return false;
    }

    /// <summary>Korrektur 2: Lag der Tastaturfokus im Baum? Ist ein Element fokussiert, entscheidet es selbst (ein fremdes Feld wie „ce-new-name“ = nein).
    /// Ist nichts mehr fokussiert, weil das Neuzeichnen das fokussierte Element entfernt hat, gilt der Baum, dem der Fokus zuletzt gehörte.
    /// Korrektur 3 (M): Während Claude einen Schritt ausführt (Brücke oder Plan im Chat), hat der Baum den Fokus nie – Claudes Klicks verschieben ihn nicht.</summary>
    bool CtHadFocus(CodeTreeHost h)
    {
        if (KiActing) return false;
        if (FocusManager?.GetFocusedElement() is Control fe) return CtOwns(h.Prefix, fe);
        return _ctFocusOwner == h.Prefix;
    }

    /// <summary>Korrektur 3 (H1): gemerkter Tastaturfokus – vorrangig das Element selbst (schwach gehalten), der Name (eigener oder der des nächsten benannten Vorfahren,
    /// z. B. „ce-editor“ für die Eingabefläche des Editors) nur als Ersatz, wenn das Element nicht mehr im Fenster hängt. Einträge des Baums nie über den Namen
    /// (nach dem Neuzeichnen hieße „ce-node-2“ ein anderer Eintrag).</summary>
    /// T-0812 (Punkt 4): dazu das Dokument, in dem gemerkt wurde (Seite, Programm-Dokument, offene Datei – schwach gehalten), ob das Element zum Dokument gehört
    /// (Editor, Arbeitsfläche/Eigenschaften/Titel eines Programms) und – bei einem Baum-Eintrag – Baum und Pfad.
    sealed record FocusMark(WeakReference<Control> El, string? Name, bool TreeNode)
    {
        public string View = ""; public WeakReference<object>? ProgDoc, FileDoc; public bool DocBound;
        public string? TreePrefix, TreePath;
    }

    FocusMark? FocusMarkOf(Control? c)
    {
        if (c is null) return null;
        var named = c.Name is { Length: > 0 } ? c : c.GetLogicalAncestors().OfType<Control>().FirstOrDefault(a => a.Name is { Length: > 0 });
        var node = c.Tag is CtNode ? c as Button : c.FindLogicalAncestorOfType<CtTreeButton>();
        var (view, prog, file) = FocusDocNow();
        return new FocusMark(new WeakReference<Control>(c), named?.Name, node is not null)
        {
            View = view, ProgDoc = prog is null ? null : new(prog), FileDoc = file is null ? null : new(file), DocBound = FocusDocBound(c),
            TreePrefix = node is null ? null : _ctHost.Keys.FirstOrDefault(k => CtOwns(k, node)), TreePath = (node?.Tag as CtNode)?.Path,
        };
    }

    /// <summary>T-0812 (H-a): das gerade offene Dokument – Seite, Programm-Dokument, offene Datei im Code-Editor bzw. in „Code mit KI“.</summary>
    (string View, object? Prog, object? File) FocusDocNow()
    {
        var v = CurrentView;
        object? prog = Programs.ContainsKey(v) ? ProgramActive(v) : null;
        object? file = v == CEK ? (_ceActive >= 0 && _ceActive < _ceFiles.Count ? _ceFiles[_ceActive].Doc : null) : v == CodeAiKey ? _caDoc : null;
        return (v, prog, file);
    }

    /// <summary>T-0812 (H-a): Ist das noch dasselbe Dokument wie beim Merken?</summary>
    bool FocusDocSame(FocusMark m)
    {
        var (v, prog, file) = FocusDocNow();
        static bool Same(WeakReference<object>? w, object? now) => w is null ? now is null : w.TryGetTarget(out var o) && ReferenceEquals(o, now);
        return m.View == v && Same(m.ProgDoc, prog) && Same(m.FileDoc, file);
    }

    /// <summary>T-0812 (H-a): Gehört das Element zum Dokument – Texteditor, Arbeitsfläche, Eigenschaften, unterer Bereich oder Titel eines Programms?</summary>
    static bool FocusDocBound(Control c)
    {
        static bool Doc(Visual v) => v is AvaloniaEdit.TextEditor || v is Control { Name: "prog-workspace" or "prog-properties" or "prog-bottom" or "prog-title" };
        return Doc(c) || c.GetVisualAncestors().Any(Doc) || c.GetLogicalAncestors().OfType<Visual>().Any(Doc);
    }

    /// <summary>Gemerkten Fokus zurückgeben (siehe <see cref="FocusMark"/>). Rückgabe: ob ein Ziel gefunden wurde.
    /// T-0812 (H-a): Lebt das gemerkte Element noch, bekommt es den Fokus zurück (dasselbe Element). Ist es ersetzt, sucht der Rückgriff über den Namen nur dann, wenn
    /// das Feld nicht zu einem Dokument gehört oder noch dasselbe Dokument offen ist – sonst landete der Fokus im gleichnamigen Feld des neuen Dokuments;
    /// ein Baum-Eintrag, den das Neuzeichnen ersetzt hat, gibt den Fokus an denselben Eintrag im neuen Baum zurück (H-c).</summary>
    bool FocusMarkGive(FocusMark? m)
    {
        if (m is null) return false;
        Control? t = null;
        if (m.El.TryGetTarget(out var el) && TopLevel.GetTopLevel(el) is not null && el.IsEffectivelyVisible && el.IsEffectivelyEnabled) t = el;
        else if (m.DocBound && !FocusDocSame(m)) return false; // H-a: Element ersetzt und anderes Dokument – nicht umsetzen
        else if (m.TreePrefix is { } tp) return CtFocusTreeBack(tp, m.TreePath);
        else if (!m.TreeNode && m.Name is { } n)
            t = ActivePageRoot?.GetLogicalDescendants().OfType<Control>().FirstOrDefault(x => x.Name == n && x.IsEffectivelyVisible && x.IsEffectivelyEnabled && x.Focusable);
        if (t is null) return false;
        if (!ReferenceEquals(FocusManager?.GetFocusedElement(), t)) t.Focus();
        return true;
    }

    /// <summary>T-0812 (H-c): Tastaturfokus zurück in den Baum – auf den Eintrag, auf dem die Person stand (sonst den Fokus-Eintrag des Baums). Die Auswahl bleibt,
    /// wie sie ist (z. B. Claudes Klick); nur der Fokusrahmen geht dorthin.</summary>
    bool CtFocusTreeBack(string prefix, string? path)
    {
        var s = CtState(prefix);
        foreach (var cand in new[] { path, s.Focus, s.Sel })
            if (CtNodeButton(prefix, cand) is { } b && TopLevel.GetTopLevel(b) is not null && b.IsEffectivelyVisible)
            {
                CtFocusNode(prefix, cand);
                return true;
            }
        return false;
    }

    /// <summary>Einmal je Fenster: merkt sich, welchem Baum der Tastaturfokus gehört (jeder Fokuswechsel im Fenster, auch außerhalb der Bäume).</summary>
    void CtWatchFocus()
    {
        if (_ctFocusWatch) return;
        _ctFocusWatch = true;
        AddHandler(GotFocusEvent, (_, e) =>
        {
            var c = e.Source as Control;
            _ctFocusOwner = _ctHost.Keys.FirstOrDefault(k => CtOwns(k, c));
            _ctOtherFocus = _ctFocusOwner is null ? FocusMarkOf(c) : null;
        }, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>Nach dem Neuzeichnen (Pfeil rechts/links, Eingabe auf einem Ordner, Umbenennen, Löschen, Strg+Z, Verschieben): Fokus wieder auf den Eintrag –
    /// Korrektur 2: nur, wenn der Tastaturfokus vorher im Baum lag. Ohne KeyNav nur, wenn der Fokus durch das Neuzeichnen verloren ging (nie einem fremden Feld weggenommen);
    /// ist eine Rückfrage offen, bekommt ihr Eingabefeld den Fokus.</summary>
    void CtAfterHook(CodeTreeHost h, bool hadTreeFocus)
    {
        var s = CtState(h.Prefix); var p = h.Prefix;
        if (KiActing) { s.KeyNav = false; return; } // Korrektur 3 (M): Claudes Schritt – keine Baum-Aktion ändert den Fokus; den Fokus der Person gibt KiStepGuarded zurück
        if (s.KeyNav)
        {
            s.KeyNav = false;
            if (hadTreeFocus) Trendo.App.UiThread.Post(() => CtFocusNode(p, s.Focus));
            return;
        }
        if (!hadTreeFocus)
        {
            // Korrektur 2 (M-neu-1): Der Fokus lag in einem fremden Feld (z. B. „ce-new-name“), und das Neuzeichnen hat die Seite neu gebaut – das neue Feld
            // mit demselben Namen bekommt ihn zurück, nie der Baum (sonst würde ein folgendes Entf eine Datei löschen)
            // Korrektur 3 (H1): vorrangig das Element selbst, der Name nur als Ersatz (auch die Eingabefläche des Editors ohne eigenen Namen)
            if (_ctOtherFocus is not { } other) return;
            Trendo.App.UiThread.Post(() =>
            {
                if (FocusManager?.GetFocusedElement() is Visual fe && TopLevel.GetTopLevel(fe) is not null) return;
                FocusMarkGive(other);
            });
            return;
        }
        Trendo.App.UiThread.Post(() =>
        {
            if (FocusManager?.GetFocusedElement() is Visual fe && TopLevel.GetTopLevel(fe) is not null) return; // Fokus ist noch da (z. B. im Rückfragefeld) – nichts anfassen
            if (s.Ask is not null && ActivePageRoot?.GetLogicalDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == p + "-tree-name") is { } tb) { tb.Focus(); return; }
            CtFocusNode(p, s.Focus ?? s.Sel);
        });
    }

    // ───────────── Tastatur ─────────────

    /// <summary>Zeilen je „Bild auf/ab“ aus der Höhe der Ansicht und einer Zeile.</summary>
    int CtPage(string prefix)
    {
        if (CtIndex(prefix) is not { Nodes.Count: > 0 } ix || ix.Nodes[0].FindAncestorOfType<ScrollViewer>() is not { } sv) return 10;
        return CodeTreeAuswahl.PageSize(sv.Viewport.Height, ix.Nodes[0].Bounds.Height);
    }

    /// <summary>Fokus bewegen: ohne Taste wandert die Auswahl mit (nur dieser), mit Umschalt Bereich vom Anker, mit Strg (Mac ⌘) nur der Fokus.</summary>
    void CtMoveFocus(CodeTreeHost h, string target, bool range, bool focusOnly, bool add = false)
    {
        var s = CtState(h.Prefix);
        if (range)
        {
            var anchor = s.Anchor ?? s.Focus ?? s.Sel ?? target;
            s.Anchor = anchor;
            var shown = CtIndex(h.Prefix)?.Paths ?? [];
            if (add)
            {
                // T-0812 (Punkt 2): Strg+Umschalt – Bereich zur Grundauswahl dazunehmen. Grundauswahl = was markiert war, als diese Strg+Umschalt-Folge begann
                // (gleicher Anker, seither nichts anderes geändert); so wird ein Bereich beim Zurückgehen wieder kleiner, ohne die übrige Auswahl zu verlieren.
                var cur = CodeTreeSelection(h.Prefix);
                if (!_ctAddRange.TryGetValue(h.Prefix, out var g) || !CodeTreeAuswahl.Same(g.Anchor, anchor) || !CtSameSet(g.Last, cur)) g = ([.. cur], [], anchor);
                s.Multi = CodeTreeAuswahl.RangeAdd(shown, g.Basis, anchor, target);
                _ctAddRange[h.Prefix] = (g.Basis, [.. s.Multi], anchor);
            }
            else s.Multi = [.. CodeTreeAuswahl.Range(shown, anchor, target)];
            s.Sel = target;
        }
        else if (!focusOnly) { s.Multi.Clear(); s.Sel = target; s.Anchor = target; }
        s.Focus = target;
        CtRefreshLook(h.Prefix, menu: !focusOnly);
        CtFocusNode(h.Prefix, target);
    }

    /// <summary>Tasten im Baum (nach F2/Entf/Strg+A/Strg+Z aus T-0806–T-0810). Rückgabe true = behandelt. Korrektur 1 (M1): nur, wenn die Taste auf einem
    /// Eintrag (oder dem Baum selbst) gedrückt wurde – Knöpfe und Felder der Rückfrage („Umbenennen“, „Abbrechen“ …) behalten ihre Tasten.</summary>
    bool CtKeyNav(CodeTreeHost h, KeyEventArgs e)
    {
        var s = CtState(h.Prefix); var p = h.Prefix; var m = e.KeyModifiers;
        if (CtIndex(p) is not { } ix || !(e.Source is Control { Tag: CtNode } || ReferenceEquals(e.Source, ix.Container))) return false;
        if ((m & ~(KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Meta)) != KeyModifiers.None) return false; // Alt: nicht unsere Taste
        if (m.HasFlag(KeyModifiers.Meta) && _style != "mac") return false; // Windows-Taste: nicht unsere Taste (Mac: ⌘ statt Strg)
        var shift = m.HasFlag(KeyModifiers.Shift); var mod = CtToggleMod(m);
        var shown = ix.Paths;
        var cur = ix.Find(s.Focus) is var fi and >= 0 ? shown[fi] : ix.Find(s.Sel) is var si and >= 0 ? shown[si] : null;
        int? delta = e.Key switch
        {
            Key.Up => -1, Key.Down => 1, Key.Home => int.MinValue, Key.End => int.MaxValue,
            Key.PageUp => -CtPage(p), Key.PageDown => CtPage(p), _ => null,
        };
        if (delta is { } d)
        {
            if (CodeTreeAuswahl.Step(shown, cur, d) is { } t) CtMoveFocus(h, t, shift, mod && !shift, add: mod && shift); // T-0812: Strg+Umschalt (Mac ⌘⇧) nimmt dazu
            return true;
        }
        switch (e.Key)
        {
            case Key.Space when mod && !shift: // Strg+Leertaste (Mac ⌘+Leertaste): fokussierten Eintrag umschalten
            {
                if (cur is null) return true;
                _ctSpaceUp = p; // das Loslassen der Leertaste gehört dazu – der Knopf darf daraus keinen Klick machen (nur in diesem Baum)
                if (s.Multi.Count == 0 && s.Sel is { } one && ix.Find(one) is var oi and >= 0 && oi != ix.Find(cur)) s.Multi.Add(one);
                s.Multi = CodeTreeAuswahl.Toggle(s.Multi, cur);
                s.Sel = s.Multi.Any(x => CodeTreeAuswahl.Same(x, cur)) ? cur : s.Multi.LastOrDefault();
                s.Anchor = cur; s.Focus = cur;
                CtRefreshLook(p);
                return true;
            }
            case Key.Right or Key.Left when m == KeyModifiers.None:
            {
                var rows = CodeTreeAuswahl.KeyRows(h.Root, shown, x => h.IsCollapsed?.Invoke(x) == true, x => (ix.Nodes[ix.Find(x)].Tag as CtNode)?.IsDir ?? Directory.Exists(x));
                var (nf, expand, collapse) = CodeTreeAuswahl.Horizontal(rows, cur, e.Key == Key.Right);
                if (expand is not null && h.Expand is { } ex) { s.Focus = expand; ex(expand); s.KeyNav = true; h.Rerender(); }
                else if (collapse is not null && h.Collapse is { } co) { s.Focus = collapse; co(collapse); s.KeyNav = true; h.Rerender(); }
                else if (nf is not null) CtMoveFocus(h, nf, range: false, focusOnly: false);
                return true;
            }
            case Key.Enter when m == KeyModifiers.None: // Eingabe: Datei öffnen bzw. Ordner auf-/zuklappen
            {
                if (cur is null) return false;
                // Korrektur 1 (H2): gehört der Eintrag zu einer Mehrfachauswahl, bleibt sie stehen
                if (s.Multi.Count > 1 && s.Multi.Any(x => CodeTreeAuswahl.Same(x, cur))) { s.Sel = cur; s.Focus = cur; }
                else CodeTreeSelect(p, cur);
                if ((ix.Nodes[ix.Find(cur)].Tag as CtNode)?.IsDir ?? Directory.Exists(cur))
                {
                    if (h.IsCollapsed?.Invoke(cur) == true) h.Expand?.Invoke(cur); else h.Collapse?.Invoke(cur);
                    s.KeyNav = true;
                }
                else
                {
                    try { h.OpenFile(cur); }
                    catch (Exception x) when (CtExplain(s, x)) { h.Message?.Invoke(s.Msg); }
                }
                h.Rerender();
                return true;
            }
            case Key.Escape when m == KeyModifiers.None && s.Multi.Count == 0 && s.Sel is not null: // zweites Esc: auch die Einzelauswahl weg (der Fokus bleibt)
                s.Sel = null; s.Anchor = null;
                CtRefreshLook(p);
                return true;
        }
        return false;
    }

    // ───────────── Bereich nach Namen (Claude, Tastatur) ─────────────

    /// <summary>Vorschlag für „Bereich markieren …“: erster bis letzter markierter Eintrag (sonst leer).</summary>
    string CtRangeDraft(CodeTreeHost h)
    {
        var sel = CodeTreeSelection(h.Prefix).Where(x => !SamePath(x, h.Root)).ToList();
        string Rel(string x) => Path.GetRelativePath(h.Root, x).Replace('\\', '/');
        return sel.Count > 1 ? $"{Rel(sel[0])} bis {Rel(sel[^1])}" : "";
    }

    /// <summary>Name im Projekt → voller Pfad (wie „Mehrere markieren …“): keine ganzen Pfade, nicht der Projektordner, muss es geben.</summary>
    string CtResolveName(CodeTreeHost h, string raw)
    {
        var rel = raw.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar).Trim(Path.DirectorySeparatorChar);
        if (Path.IsPathRooted(rel)) throw new CodeTreeOps.Problem($"„{raw}“ ist ein ganzer Pfad.", "Namen im Projekt angeben, z. B. „src/hilfe.py“.");
        var full = CodeTreeOps.Inside(h.Root, Path.Combine(h.Root, rel), allowLinkItself: true);
        if (SamePath(full, h.Root)) throw new CodeTreeOps.Problem("Den Projektordner selbst kann man nicht markieren.", "die Dateien und Ordner darin nennen.");
        if (!File.Exists(full) && !Directory.Exists(full)) throw new CodeTreeOps.Problem($"„{raw}“ gibt es im Projekt nicht.", "den Namen so eingeben, wie er im Baum steht – mit Ordner davor, z. B. „src/hilfe.py“.");
        return full;
    }

    /// <summary>T-0812 (Punkt 3): alle sichtbaren Einträge des Baums (Inhalt zugeklappter Ordner fehlt), höchstens 4000 gezählt – capped = die Zählung hat dort aufgehört.</summary>
    static (IReadOnlyList<string> Visible, bool Capped) CtVisibleAll(CodeTreeHost h)
    {
        const int Cap = 4001;
        var v = CodeTreeAuswahl.VisibleOrder(h.Root, x => h.IsCollapsed?.Invoke(x) == true, Cap);
        return (v, v.Count >= Cap);
    }

    /// <summary>T-0812 (Punkt 3): Hinweis unter einem gekürzten Baum – „… und 24 weitere: der Baum zeigt nur die ersten 800 …“ (null = alles gezeichnet).</summary>
    TextBlock? CtMoreLine(string prefix, int total, bool capped)
    {
        if (total <= CtDrawMax) return null;
        var rest = capped ? "über " + (total - 1 - CtDrawMax) : (total - CtDrawMax).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return new TextBlock { Name = prefix + "-tree-more", Text = $"… und {rest} weitere – der Baum zeigt nur die ersten {CtDrawMax}. Was tun: Ordner zuklappen, die du gerade nicht brauchst.",
            Foreground = Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 4, 4, 0) };
    }

    /// <summary>„Bereich markieren …“: alle Einträge von A bis B in Baum-Reihenfolge markieren (Ordner darüber klappen auf). Ändert nichts auf der Platte.
    /// Korrektur 1 (H4): nur, was der Baum zeigt (höchstens <see cref="CtDrawMax"/> Einträge) – nie Unsichtbares, denn Löschen/Verschieben wirkt auf die
    /// Auswahl. Liegt Anfang oder Ende jenseits davon, wird nichts markiert und die Meldung sagt es.</summary>
    void CtSelectRangeByNames(CodeTreeHost h, string input)
    {
        var s = CtState(h.Prefix);
        var r = CodeTreeAuswahl.ParseRange(input) ?? throw new CodeTreeOps.Problem("Es ist kein Bereich genannt.", "Anfang und Ende mit „bis“ verbinden, z. B. „a.txt bis src/hilfe.py“.");
        var a = CtResolveName(h, r.From); var b = CtResolveName(h, r.To);
        foreach (var f in new[] { a, b })
            for (var d = Path.GetDirectoryName(f); d is not null && CodeTreeOps.UnderOrSame(h.Root, d) && !SamePath(d, h.Root); d = Path.GetDirectoryName(d)) h.Expand?.Invoke(d);
        // T-0812 (Punkt 3): Entscheidung bleibt „nur, was der Baum zeigt“ (siehe oben) – aber die Rückmeldung nennt die Grenze mit Zahlen, damit Claude und die Person
        // wissen, dass es nur die ersten 800 sichtbaren Einträge sind und nichts still gekürzt wurde
        var (visible, capped) = CtVisibleAll(h);
        var res = CodeTreeAuswahl.RangeShown(visible, CtDrawMax, a, b);
        if (res.Beyond is { } beyond)
        {
            var raw = CodeTreeAuswahl.Same(beyond, a) ? r.From : r.To;
            throw new CodeTreeOps.Problem($"„{raw}“ ist im Baum nicht zu sehen: {CodeTreeAuswahl.LimitText(CtDrawMax, res.Total, capped)}, „{raw}“ liegt dahinter – deshalb wurde nichts markiert (nicht still gekürzt).",
                "Ordner zuklappen, die nicht dazugehören, oder einen kleineren Bereich innerhalb der ersten " + CtDrawMax + " Einträge nennen.");
        }
        var range = res.Range;
        s.Multi = [.. range]; s.Anchor = a; s.Sel = b; s.Focus = b;
        s.Msg = range.Count == 1 ? $"„{Path.GetFileName(range[0])}“ markiert." : $"{range.Count} Einträge markiert (von „{Path.GetFileName(a)}“ bis „{Path.GetFileName(b)}“).";
    }

    // ───────────── Auswahlrahmen mit der Maus ─────────────

    /// <summary>Korrektur 1 (H1): Liegt die Stelle im leeren Teil der Baumfläche? Nur innerhalb der Bildlauf-Ansicht des Baums, unterhalb der Oberkante des ersten
    /// Eintrags (Überschrift, Rückfrage und Meldungen liegen darüber), nicht auf einem Eintrag, Knopf, Feld, einer Beschriftung oder Bildlaufleiste.</summary>
    bool CtTreeArea(string prefix, PointerEventArgs e, Control container)
    {
        if (e.Source is not Visual v0 || !_ctBandUi.TryGetValue(prefix, out var ui) || CtBandView(ui.Layer) is not { } sv || CtIndex(prefix) is not { Nodes.Count: > 0 } ix) return false;
        var inView = false;
        for (var v = v0; v is not null; v = v.GetVisualParent())
        {
            if (v is Control { Tag: CtNode }) return false;
            if (v is Button or TextBox or TextBlock or ScrollBar or Avalonia.Controls.Primitives.Thumb or ProgressBar or ComboBox or Slider or MenuItem) return false;
            if (ReferenceEquals(v, sv)) { inView = true; break; }
            if (ReferenceEquals(v, container)) return false;
        }
        if (!inView || ix.Nodes[0].TranslatePoint(new Point(0, 0), ui.Layer) is not { } top) return false;
        return e.GetPosition(ui.Layer).Y >= top.Y;
    }

    /// <summary>T-0812 (Punkt 1): Liegt der Druck im freien Bereich rechts neben dem Namen eines Eintrags dieses Baums (wie im Windows-Explorer)? Dann der Eintrag,
    /// sonst null. Auf Symbol, Aufklapp-Pfeil und Name (samt kleinem Abstand dahinter) bleibt es Klick bzw. Ziehen; Felder, Bildlaufleisten und fremde Knöpfe nie.</summary>
    Button? CtBesideName(string prefix, PointerEventArgs e)
    {
        if (e.Source is not Visual v0 || CtIndex(prefix) is not { } ix) return null;
        Button? b = null;
        for (var v = v0; v is not null; v = v.GetVisualParent())
        {
            if (v is TextBox or ScrollBar or Avalonia.Controls.Primitives.Thumb) return null;
            if (v is Button { Tag: CtNode } nb) { b = nb; break; }
            if (v is Button || ReferenceEquals(v, ix.Container)) return null;
        }
        if (b?.Tag is not CtNode n || ix.Find(n.Path) is not (var i and >= 0) || !ReferenceEquals(ix.Nodes[i], b) || b.Content is not Control name) return null;
        if (name.TranslatePoint(new Point(name.Bounds.Width, 0), b) is not { } right) return null;
        return CodeTreeAuswahl.BesideName(e.GetPosition(b).X, right.X, b.Bounds.Width) ? b : null;
    }

    /// <summary>Rahmen an den Baum hängen: Drücken im Leeren, Ziehen (ab 4 Bildpunkten), Loslassen. Ohne Bewegung = Klick ins Leere (Auswahl aufheben).</summary>
    void CodeTreeBandHook(CodeTreeHost h, Control container)
    {
        var p = h.Prefix;
        container.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (!e.GetCurrentPoint(container).Properties.IsLeftButtonPressed || !_ctBandUi.TryGetValue(p, out var ui)) return;
            var onRow = CtBesideName(p, e) is not null; // T-0812 (Punkt 1): auch im freien Bereich rechts neben dem Namen eines Eintrags
            if (!onRow && !CtTreeArea(p, e, container)) return;
            if (_ctBandDrag.Remove(p, out var old)) old.Timer?.Stop();
            var basis = CodeTreeSelection(p).ToList(); // Auswahl vor dem Druck (der Druck auf eine Zeile fokussiert den Eintrag erst danach)
            var start = e.GetPosition(ui.Layer);
            var d0 = new CtBandDrag { Start = start, Toggle = CtToggleMod(e.KeyModifiers), Basis = basis, OnRow = onRow };
            if (CtBandView(ui.Layer) is { } sv) { d0.LastView = e.GetPosition(sv); d0.C0 = start - d0.LastView - sv.Offset; }
            _ctBandDrag[p] = d0;
            // Auf einer Zeile behält der Eintrag den Druck, bis sich der Zeiger bewegt – ohne Bewegung bleibt es ein Klick (wählen, öffnen, aufklappen, Doppelklick)
            if (!onRow) e.Pointer.Capture(container);
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        container.AddHandler(PointerMovedEvent, (_, e) =>
        {
            if (!_ctBandDrag.TryGetValue(p, out var d) || !_ctBandUi.TryGetValue(p, out var ui)) return;
            if (!e.GetCurrentPoint(container).Properties.IsLeftButtonPressed) { CtBandStop(p, e.Pointer); return; }
            var view = CtBandView(ui.Layer);
            var pos = view is null ? e.GetPosition(ui.Layer) : e.GetPosition(view) + view.Offset + d.C0;
            if (!d.Moved && Math.Abs(pos.X - d.Start.X) < 4 && Math.Abs(pos.Y - d.Start.Y) < 4) return;
            if (!d.Moved && d.OnRow) e.Pointer.Capture(container); // T-0812 (Punkt 1): ab jetzt Rahmen – der Eintrag verliert den Druck, beim Loslassen kein Klick
            d.Moved = true;
            if (view is not null) d.LastView = e.GetPosition(view);
            CtBandUpdate(h, pos);
            CtBandScroll(h);
            e.Handled = true;
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        container.AddHandler(PointerReleasedEvent, (_, e) =>
        {
            if (!_ctBandDrag.TryGetValue(p, out var d)) return;
            if (d.OnRow && !d.Moved) { _ctBandDrag.Remove(p); d.Timer?.Stop(); return; } // T-0812: Klick neben dem Namen = Klick auf den Eintrag (den macht der Knopf)
            CtBandStop(p, e.Pointer);
            var s = CtState(p);
            if (!d.Moved) // Klick ohne Bewegung ins Leere: Auswahl aufheben (der Fokus bleibt)
            {
                if (s.Multi.Count == 0 && s.Sel is null) return;
                s.Multi.Clear(); s.Sel = null; s.Anchor = null;
                CtRefreshLook(p);
                return;
            }
            CtFocusNode(p, s.Focus);
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        // T-0812: nur, wenn der Baum selbst den Zeiger verliert – nicht, wenn ein Eintrag ihn beim Übergang zum Rahmen abgibt
        container.AddHandler(PointerCaptureLostEvent, (_, e) => { if (ReferenceEquals(e.Source, container) && _ctBandDrag.ContainsKey(p)) CtBandStop(p, null); });
        container.AddHandler(KeyUpEvent, (_, e) => { if (e.Key == Key.Space && _ctSpaceUp == p) { _ctSpaceUp = null; e.Handled = true; } }, RoutingStrategies.Tunnel);
    }

    /// <summary>Die Bildlauf-Ansicht des Baums (null = keine).</summary>
    static ScrollViewer? CtBandView(Panel layer) => layer.Parent as ScrollViewer ?? layer.FindAncestorOfType<ScrollViewer>();

    /// <summary>Rahmen beenden: unsichtbar, Zeitgeber aus, Zeiger frei.</summary>
    void CtBandStop(string prefix, IPointer? pointer)
    {
        if (_ctBandDrag.Remove(prefix, out var d)) d.Timer?.Stop();
        if (_ctBandUi.TryGetValue(prefix, out var ui)) ui.Rect.IsVisible = false;
        pointer?.Capture(null);
    }

    /// <summary>Rahmen bis <paramref name="pos"/> (im Baum-Inhalt) zeichnen und die berührten Einträge markieren (ohne Strg nur sie, mit Strg umgeschaltet).</summary>
    void CtBandUpdate(CodeTreeHost h, Point pos)
    {
        var p = h.Prefix;
        if (!_ctBandDrag.TryGetValue(p, out var d) || !_ctBandUi.TryGetValue(p, out var ui) || CtIndex(p) is not { } ix) return;
        var x0 = Math.Max(0, Math.Min(d.Start.X, pos.X)); var y0 = Math.Min(d.Start.Y, pos.Y);
        Canvas.SetLeft(ui.Rect, x0); Canvas.SetTop(ui.Rect, y0);
        ui.Rect.Width = Math.Max(1, Math.Max(d.Start.X, pos.X) - x0); ui.Rect.Height = Math.Max(1, Math.Abs(pos.Y - d.Start.Y));
        ui.Rect.IsVisible = true;
        var rows = new List<CodeTreeAuswahl.Row>();
        for (var i = 0; i < ix.Nodes.Count; i++)
            if (ix.Nodes[i] is { IsEffectivelyVisible: true } b && b.TranslatePoint(new Point(0, 0), ui.Layer) is { } tl)
                rows.Add(new CodeTreeAuswahl.Row(ix.Paths[i], tl.Y, tl.Y + b.Bounds.Height));
        var hits = CodeTreeAuswahl.BandHits(rows, d.Start.Y, pos.Y);
        var s = CtState(p);
        s.Multi = CodeTreeAuswahl.BandApply(d.Basis, hits, d.Toggle);
        if (hits.Count > 0)
        {
            var up = pos.Y < d.Start.Y; // Anker = Seite, an der der Rahmen begann
            s.Anchor = up ? hits[^1] : hits[0];
            s.Focus = up ? hits[0] : hits[^1];
        }
        s.Sel = s.Focus is { } f && s.Multi.Any(x => CodeTreeAuswahl.Same(x, f)) ? f : s.Multi.LastOrDefault();
        CtRefreshLook(p);
    }

    /// <summary>Mitscrollen, solange der Zeiger beim Aufziehen am oberen/unteren Rand der Ansicht steht (auch ohne weitere Bewegung, per Zeitgeber).</summary>
    void CtBandScroll(CodeTreeHost h)
    {
        var p = h.Prefix;
        if (!_ctBandDrag.TryGetValue(p, out var d) || !d.Moved || !_ctBandUi.TryGetValue(p, out var ui) || CtBandView(ui.Layer) is not { } sv) return;
        var step = CodeTreeAuswahl.AutoScroll(d.LastView.Y, sv.Viewport.Height);
        if (step == 0) { d.Timer?.Stop(); return; }
        var before = sv.Offset.Y;
        var max = Math.Max(0, sv.Extent.Height - sv.Viewport.Height);
        sv.Offset = new Vector(sv.Offset.X, Math.Clamp(before + step, 0, max));
        // Zeiger im Baum-Inhalt: Stelle in der Ansicht + Bildlauf (gerade gesetzt) + fester Abstand vom Drücken
        CtBandUpdate(h, d.LastView + sv.Offset + d.C0);
        if (d.Timer is null)
        {
            d.Timer = new DispatcherTimer(TimeSpan.FromMilliseconds(40), DispatcherPriority.Input, (_, _) => CtBandScroll(h));
            d.Timer.Start();
        }
        else if (!d.Timer.IsEnabled) d.Timer.Start();
    }
}
