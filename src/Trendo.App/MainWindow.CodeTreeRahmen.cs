using Avalonia;
using Avalonia.Automation;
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

/// <summary>T-0811: Dateibaum Stufe 3 (Code-Editor, „Code mit KI“) – Auswahlrahmen mit der Maus und Tastatur-Auswahl wie im Dateibaum von VS Code /
/// JetBrains / Windows-Explorer (eigene Umsetzung). Im leeren Bereich aufziehen = Rahmen (Dunkel-Gold, halbtransparent), alle berührten Einträge werden
/// markiert, mit Strg (Mac ⌘) umgeschaltet; am oberen/unteren Rand scrollt der Baum mit. Ein Ziehen, das auf einem Eintrag beginnt, bleibt Ziehen und
/// Ablegen (T-0809). Ein Klick ohne Bewegung ins Leere hebt die Auswahl auf. Pfeile bewegen den Fokus (eigener Rahmen, getrennt von der Markierung),
/// Umschalt erweitert vom Anker, Strg bewegt nur den Fokus, Strg+Leertaste schaltet um, Pos1/Ende, Bild auf/ab, rechts/links klappt auf/zu.
/// Die Auswahllogik selbst liegt im Kern (<see cref="CodeTreeAuswahl"/>); Markieren ändert nie etwas auf der Platte.</summary>
public partial class MainWindow
{
    /// <summary>Laufendes Aufziehen eines Rahmens: Startpunkt (im Baum-Inhalt), Auswahl davor (für Strg), letzte Zeigerstelle in der Ansicht.</summary>
    sealed class CtBandDrag
    {
        public Point Start; public bool Moved; public bool Toggle; public List<string> Basis = [];
        public Point LastView; public DispatcherTimer? Timer;
    }

    readonly Dictionary<string, (Panel Layer, Border Rect)> _ctBandUi = [];
    readonly Dictionary<string, CtBandDrag> _ctBandDrag = [];
    readonly Dictionary<string, TextBlock> _ctCount = [];
    bool _ctNavFocusing; // Fokus wird von der Tastatur-Bedienung gesetzt (dann bleibt die Auswahl, wie sie ist)
    bool _ctSpaceUp; // Strg+Leertaste behandelt: das folgende Loslassen der Leertaste nicht an den Knopf weitergeben (sonst „Klick“ = nur dieser)

    static readonly IBrush CtBandFill = new SolidColorBrush(Color.FromArgb(0x38, 0xF5, 0xB8, 0x3D)); // Dunkel-Gold, halbtransparent
    static readonly IBrush CtFocusBrush = Brush.Parse("#C9B27A"); // Fokusrahmen: helles Gold, deutlich anders als die Markierung
    static readonly IBrush CtSingleBack = Brush.Parse("#1F2633"); // gewählt (Einzelauswahl), wie bisher beim Neuzeichnen

    /// <summary>Für Tests und Claude: Eintrag mit dem Tastatur-Fokus (null = keiner).</summary>
    public string? CodeTreeFocus(string prefix) => CtState(prefix).Focus;
    /// <summary>Für Tests: Statuszeile („5 markiert“, leer = nichts markiert).</summary>
    public string CodeTreeCountText(string prefix) => CodeTreeAuswahl.CountText(CtState(prefix).Multi.Count);
    /// <summary>Für Tests: wird gerade ein Auswahlrahmen aufgezogen (sichtbar)?</summary>
    public bool CodeTreeBandShown(string prefix) => _ctBandUi.TryGetValue(prefix, out var b) && b.Rect.IsVisible;

    /// <summary>Inhalt des Baums mit einer Ebene für den Rahmen darüber (in denselben Koordinaten, scrollt mit).</summary>
    Control CtBandLayer(string prefix, Control tree)
    {
        var rect = new Border { Name = prefix + "-tree-band", IsVisible = false, IsHitTestVisible = false, Background = CtBandFill, BorderBrush = CtGoldBrush, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(2) };
        var layer = new Panel { Name = prefix + "-tree-layer", Children = { tree, new Canvas { IsHitTestVisible = false, Children = { rect } } } };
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

    /// <summary>Aussehen und Bildschirmleser-Angaben eines Eintrags: Fokusrahmen (getrennt von der Markierung), Einzelauswahl, Name/Art/Zustand/Position.</summary>
    void CtDecorate(string prefix, CodeTreeState s, Button b, string path, bool marked, IBrush? baseBack)
    {
        var focused = s.Focus is { } f && SamePath(f, path);
        if (!marked)
        {
            var single = s.Multi.Count == 0 && s.Sel is { } sel && SamePath(sel, path);
            var wasSingle = baseBack is ISolidColorBrush bb && bb.Color == ((ISolidColorBrush)CtSingleBack).Color;
            var plain = baseBack is null || baseBack is ISolidColorBrush tb && tb.Color.A == 0;
            if (wasSingle && !single) b.Background = Brushes.Transparent;
            else if (single && plain) b.Background = CtSingleBack;
            if (focused) { b.BorderBrush = CtFocusBrush; b.BorderThickness = new Thickness(1); }
        }
        else if (focused) b.BorderThickness = new Thickness(2);
        b.Classes.Set("ct-fokus", focused);
        var dir = Directory.Exists(path);
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
        var collapsed = _ctHost.TryGetValue(prefix, out var h) && h.IsCollapsed?.Invoke(path) == true;
        AutomationProperties.SetName(b, dir ? $"{name}, Ordner, {(collapsed ? "zugeklappt" : "aufgeklappt")}" : $"{name}, Datei");
        AutomationProperties.SetItemStatus(b, marked && focused ? "markiert, fokussiert" : marked ? "markiert" : focused ? "fokussiert" : "");
    }

    /// <summary>Statuszeile und Anzahl für Bildschirmleser auffrischen; Position je Eintrag („2 von 4“).</summary>
    void CtCountRefresh(string prefix, Control container)
    {
        var n = CtState(prefix).Multi.Count;
        if (_ctCount.TryGetValue(prefix, out var t)) { t.Text = CodeTreeAuswahl.CountText(n); t.IsVisible = n > 0; }
        AutomationProperties.SetName(container, "Dateibaum");
        AutomationProperties.SetItemStatus(container, n == 0 ? "Nichts markiert" : CodeTreeAuswahl.CountText(n));
        var nodes = container.GetLogicalDescendants().OfType<Button>().Where(b => b.Tag is CtNode).ToList();
        for (var i = 0; i < nodes.Count; i++) { AutomationProperties.SetPositionInSet(nodes[i], i + 1); AutomationProperties.SetSizeOfSet(nodes[i], nodes.Count); }
    }

    /// <summary>Knopf eines Eintrags im Baum (null = nicht sichtbar).</summary>
    Button? CtNodeButton(string prefix, string? path) => path is null || !_ctContainer.TryGetValue(prefix, out var c) ? null
        : c.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Tag is CtNode n && SamePath(n.Path, path));

    /// <summary>Tastatur-Fokus auf einen Eintrag legen, ohne die Auswahl zu ändern, und ihn sichtbar machen (der Fokus folgt dem Scrollen).</summary>
    void CtFocusNode(string prefix, string? path)
    {
        if (CtNodeButton(prefix, path) is not { } b) return;
        _ctNavFocusing = true;
        try { b.Focus(); } // ohne den weißen System-Fokusrahmen – der eigene Fokusrahmen (helles Gold) zeigt ihn
        finally { _ctNavFocusing = false; }
        b.BringIntoView();
    }

    /// <summary>Nach dem Neuzeichnen (Pfeil rechts/links, Eingabe auf einem Ordner): Fokus wieder auf den Eintrag.</summary>
    void CtAfterHook(CodeTreeHost h)
    {
        var s = CtState(h.Prefix);
        if (!s.KeyNav) return;
        s.KeyNav = false;
        Trendo.App.UiThread.Post(() => CtFocusNode(h.Prefix, s.Focus));
    }

    // ───────────── Tastatur ─────────────

    /// <summary>Zeilen je „Bild auf/ab“ aus der Höhe der Ansicht und einer Zeile.</summary>
    int CtPage(string prefix)
    {
        if (CtNodeButton(prefix, CtShown(prefix).FirstOrDefault()) is not { } b || b.FindAncestorOfType<ScrollViewer>() is not { } sv) return 10;
        return CodeTreeAuswahl.PageSize(sv.Viewport.Height, b.Bounds.Height);
    }

    /// <summary>Fokus bewegen: ohne Taste wandert die Auswahl mit (nur dieser), mit Umschalt Bereich vom Anker, mit Strg (Mac ⌘) nur der Fokus.</summary>
    void CtMoveFocus(CodeTreeHost h, string target, bool range, bool focusOnly)
    {
        var s = CtState(h.Prefix);
        if (range)
        {
            var anchor = s.Anchor ?? s.Focus ?? s.Sel ?? target;
            s.Anchor = anchor;
            s.Multi = [.. CodeTreeAuswahl.Range(CtShown(h.Prefix), anchor, target)];
            s.Sel = target;
        }
        else if (!focusOnly) { s.Multi.Clear(); s.Sel = target; s.Anchor = target; }
        s.Focus = target;
        CtRefreshLook(h.Prefix);
        CtFocusNode(h.Prefix, target);
    }

    /// <summary>Tasten im Baum (nach F2/Entf/Strg+A/Strg+Z aus T-0806–T-0810). Rückgabe true = behandelt.</summary>
    bool CtKeyNav(CodeTreeHost h, KeyEventArgs e)
    {
        var s = CtState(h.Prefix); var p = h.Prefix; var m = e.KeyModifiers;
        if ((m & ~(KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Meta)) != KeyModifiers.None) return false; // Alt: nicht unsere Taste
        if (m.HasFlag(KeyModifiers.Meta) && _style != "mac") return false; // Windows-Taste: nicht unsere Taste (Mac: ⌘ statt Strg)
        var shift = m.HasFlag(KeyModifiers.Shift); var mod = CtToggleMod(m);
        var shown = CtShown(p);
        var cur = s.Focus is { } f0 && shown.Any(x => SamePath(x, f0)) ? f0 : s.Sel is { } s0 && shown.Any(x => SamePath(x, s0)) ? s0 : null;
        int? delta = e.Key switch
        {
            Key.Up => -1, Key.Down => 1, Key.Home => int.MinValue, Key.End => int.MaxValue,
            Key.PageUp => -CtPage(p), Key.PageDown => CtPage(p), _ => null,
        };
        if (delta is { } d)
        {
            if (CodeTreeAuswahl.Step(shown, cur, d) is { } t) CtMoveFocus(h, t, shift, mod && !shift);
            return true;
        }
        switch (e.Key)
        {
            case Key.Space when mod && !shift: // Strg+Leertaste (Mac ⌘+Leertaste): fokussierten Eintrag umschalten
            {
                _ctSpaceUp = true; // das Loslassen der Leertaste gehört dazu – der Knopf darf daraus keinen Klick machen
                if (cur is null) return true;
                if (s.Multi.Count == 0 && s.Sel is { } one && !SamePath(one, cur) && shown.Any(x => SamePath(x, one))) s.Multi.Add(one);
                s.Multi = CodeTreeAuswahl.Toggle(s.Multi, cur);
                s.Sel = s.Multi.Any(x => SamePath(x, cur)) ? cur : s.Multi.LastOrDefault();
                s.Anchor = cur; s.Focus = cur;
                CtRefreshLook(p);
                return true;
            }
            case Key.Right or Key.Left when m == KeyModifiers.None:
            {
                var rows = CodeTreeAuswahl.KeyRows(h.Root, shown, x => h.IsCollapsed?.Invoke(x) == true);
                var (nf, expand, collapse) = CodeTreeAuswahl.Horizontal(rows, cur, e.Key == Key.Right);
                if (expand is not null && h.Expand is { } ex) { s.Focus = expand; ex(expand); s.KeyNav = true; h.Rerender(); }
                else if (collapse is not null && h.Collapse is { } co) { s.Focus = collapse; co(collapse); s.KeyNav = true; h.Rerender(); }
                else if (nf is not null) CtMoveFocus(h, nf, range: false, focusOnly: false);
                return true;
            }
            case Key.Enter when m == KeyModifiers.None: // Eingabe: Datei öffnen bzw. Ordner auf-/zuklappen
            {
                if (cur is null) return false;
                CodeTreeSelect(p, cur);
                if (Directory.Exists(cur))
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

    /// <summary>„Bereich markieren …“: alle Einträge von A bis B in Baum-Reihenfolge markieren (Ordner darüber klappen auf). Ändert nichts auf der Platte.</summary>
    void CtSelectRangeByNames(CodeTreeHost h, string input)
    {
        var s = CtState(h.Prefix);
        var r = CodeTreeAuswahl.ParseRange(input) ?? throw new CodeTreeOps.Problem("Es ist kein Bereich genannt.", "Anfang und Ende mit „bis“ verbinden, z. B. „a.txt bis src/hilfe.py“.");
        var a = CtResolveName(h, r.From); var b = CtResolveName(h, r.To);
        foreach (var f in new[] { a, b })
            for (var d = Path.GetDirectoryName(f); d is not null && CodeTreeOps.UnderOrSame(h.Root, d) && !SamePath(d, h.Root); d = Path.GetDirectoryName(d)) h.Expand?.Invoke(d);
        var shown = CodeTreeAuswahl.VisibleOrder(h.Root, x => h.IsCollapsed?.Invoke(x) == true);
        var range = CodeTreeAuswahl.Range(shown, a, b);
        if (range.Count == 0) throw new CodeTreeOps.Problem("Der Bereich ist im Baum nicht zu sehen.", "den Dateibaum neu laden und es noch einmal versuchen.");
        s.Multi = [.. range]; s.Anchor = a; s.Sel = b; s.Focus = b;
        s.Msg = range.Count == 1 ? $"„{Path.GetFileName(range[0])}“ markiert." : $"{range.Count} Einträge markiert (von „{Path.GetFileName(a)}“ bis „{Path.GetFileName(b)}“).";
    }

    // ───────────── Auswahlrahmen mit der Maus ─────────────

    /// <summary>Liegt die Stelle im leeren Bereich des Baums (kein Eintrag, kein Knopf, kein Eingabefeld, keine Bildlaufleiste)?</summary>
    static bool CtEmptySpot(object? source, Control container)
    {
        if (source is not Visual v0) return false;
        for (var v = v0; v is not null; v = v.GetVisualParent())
        {
            if (v is Control { Tag: CtNode }) return false;
            if (v is Button or TextBox or ScrollBar or Avalonia.Controls.Primitives.Thumb or ProgressBar or ComboBox or Slider or MenuItem) return false;
            if (ReferenceEquals(v, container)) return true;
        }
        return false;
    }

    /// <summary>Rahmen an den Baum hängen: Drücken im Leeren, Ziehen (ab 4 Bildpunkten), Loslassen. Ohne Bewegung = Klick ins Leere (Auswahl aufheben).</summary>
    void CodeTreeBandHook(CodeTreeHost h, Control container)
    {
        var p = h.Prefix;
        container.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (!e.GetCurrentPoint(container).Properties.IsLeftButtonPressed || !_ctBandUi.TryGetValue(p, out var ui) || !CtEmptySpot(e.Source, container)) return;
            if (_ctBandDrag.Remove(p, out var old)) old.Timer?.Stop();
            var basis = CodeTreeSelection(p).ToList();
            _ctBandDrag[p] = new CtBandDrag { Start = e.GetPosition(ui.Layer), Toggle = CtToggleMod(e.KeyModifiers), Basis = basis, LastView = CtBandView(ui.Layer) is { } sv ? e.GetPosition(sv) : default };
            e.Pointer.Capture(container);
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        container.AddHandler(PointerMovedEvent, (_, e) =>
        {
            if (!_ctBandDrag.TryGetValue(p, out var d) || !_ctBandUi.TryGetValue(p, out var ui)) return;
            if (!e.GetCurrentPoint(container).Properties.IsLeftButtonPressed) { CtBandStop(p, e.Pointer); return; }
            var pos = e.GetPosition(ui.Layer);
            if (!d.Moved && Math.Abs(pos.X - d.Start.X) < 4 && Math.Abs(pos.Y - d.Start.Y) < 4) return;
            d.Moved = true;
            if (CtBandView(ui.Layer) is { } sv) d.LastView = e.GetPosition(sv);
            CtBandUpdate(h, pos);
            CtBandScroll(h);
            e.Handled = true;
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        container.AddHandler(PointerReleasedEvent, (_, e) =>
        {
            if (!_ctBandDrag.TryGetValue(p, out var d)) return;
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
        container.AddHandler(PointerCaptureLostEvent, (_, _) => { if (_ctBandDrag.ContainsKey(p)) CtBandStop(p, null); });
        container.AddHandler(KeyUpEvent, (_, e) => { if (e.Key == Key.Space && _ctSpaceUp) { _ctSpaceUp = false; e.Handled = true; } }, RoutingStrategies.Tunnel);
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
        if (!_ctBandDrag.TryGetValue(p, out var d) || !_ctBandUi.TryGetValue(p, out var ui) || !_ctContainer.TryGetValue(p, out var c)) return;
        var x0 = Math.Max(0, Math.Min(d.Start.X, pos.X)); var y0 = Math.Min(d.Start.Y, pos.Y);
        Canvas.SetLeft(ui.Rect, x0); Canvas.SetTop(ui.Rect, y0);
        ui.Rect.Width = Math.Max(1, Math.Max(d.Start.X, pos.X) - x0); ui.Rect.Height = Math.Max(1, Math.Abs(pos.Y - d.Start.Y));
        ui.Rect.IsVisible = true;
        var rows = new List<CodeTreeAuswahl.Row>();
        foreach (var b in c.GetLogicalDescendants().OfType<Button>())
            if (b.Tag is CtNode n && b.IsEffectivelyVisible && b.TranslatePoint(new Point(0, 0), ui.Layer) is { } tl)
                rows.Add(new CodeTreeAuswahl.Row(n.Path, tl.Y, tl.Y + b.Bounds.Height));
        var hits = CodeTreeAuswahl.BandHits(rows, d.Start.Y, pos.Y);
        var s = CtState(p);
        s.Multi = CodeTreeAuswahl.BandApply(d.Basis, hits, d.Toggle);
        if (hits.Count > 0)
        {
            var up = pos.Y < d.Start.Y; // Anker = Seite, an der der Rahmen begann
            s.Anchor = up ? hits[^1] : hits[0];
            s.Focus = up ? hits[0] : hits[^1];
        }
        s.Sel = s.Focus is { } f && s.Multi.Any(x => SamePath(x, f)) ? f : s.Multi.LastOrDefault();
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
        var origin = ui.Layer.TranslatePoint(new Point(0, 0), sv) ?? default;
        sv.Offset = new Vector(sv.Offset.X, Math.Clamp(before + step, 0, max));
        var moved = sv.Offset.Y - before;
        // Zeiger im Baum-Inhalt: Stelle in der Ansicht minus Lage des Inhalts – nach dem Scrollen um „moved“ weiter
        CtBandUpdate(h, new Point(d.LastView.X - origin.X, d.LastView.Y - origin.Y + moved));
        if (d.Timer is null)
        {
            d.Timer = new DispatcherTimer(TimeSpan.FromMilliseconds(40), DispatcherPriority.Input, (_, _) => CtBandScroll(h));
            d.Timer.Start();
        }
    }
}
