using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Trendo.App;

/// <summary>T-0816 (D1, D9): Prüfung „Leisten sauber“ am gerenderten Baum – für Tests und das Render-Werkzeug (dort mit echter Schrift).
/// Gemessen wird in Designpunkten der skalierten Oberfläche, also unabhängig von Fenstergröße und Einstellung „Größe“.</summary>
public partial class MainWindow
{
    static readonly string[] AuditBars = ["dock-bar", "os-taskbar", "os-dock", "os-topbar", "os-menubar", "top-bar"];
    static readonly string[] AuditTextAreas = ["dock-bar", "os-taskbar", "os-dock", "os-topbar", "os-menubar", "top-bar", "left-column", "desk-host", "start-menu"];
    /// <summary>Gegenprüfung S8: Leisten, die je Bedienstil da sein müssen – fehlt eine, ist das ein Befund (nicht „sauber“).</summary>
    static string[] ExpectedBars(string style) => style switch
    {
        "windows" => ["os-taskbar"], "mac" => ["os-menubar", "os-dock"], "linux" => ["os-topbar"], _ => ["top-bar", "dock-bar"],
    };
    static readonly string[] WinTray = ["os-halt", "os-cloud", "os-toggle-quick", "os-toggle-clock", "os-bell"];

    static bool AuditShown(Control c) => c.IsEffectivelyVisible && c.Bounds.Width > 0.5 && c.Bounds.Height > 0.5 && c.Opacity > 0;

    /// <summary>Befunde (leer = sauber): Teile ragen über eine Leistenkante oder aus dem Fenster, Fenster-Einträge stehen außerhalb der Leiste,
    /// die Leiste liegt über den Seitenspalten, Fenster reichen unter die Leiste, Windows-Symbole liegen über dem Infobereich, Mac-Dock mit Lücken,
    /// und mit <paramref name="texts"/> zusätzlich abgeschnittene Texte (nur mit echter Schrift aussagekräftig).</summary>
    public List<string> ShellAudit(bool texts, string label = "")
    {
        var bad = new List<string>();
        if ((Content as LayoutTransformControl)?.Child is not Control root) { bad.Add($"{label}Oberfläche nicht gefunden"); return bad; }
        var area = new Rect(root.Bounds.Size);
        Control? Named(string name) => root.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == name && AuditShown(c));
        Rect At(Control c) => c.TranslatePoint(default, root) is { } a && c.TranslatePoint(new Point(c.Bounds.Width, c.Bounds.Height), root) is { } b
            ? new Rect(new Point(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)), new Point(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y))) : default;
        static string N(Control c) => c.Name ?? (c is TextBlock tb ? "„" + tb.Text + "“" : c.GetType().Name);
        bool Inside(Rect inner, Rect outer) => inner.X >= outer.X - 1 && inner.Right <= outer.Right + 1 && inner.Y >= outer.Y - 1 && inner.Bottom <= outer.Bottom + 1;
        static bool Clipped(Control c, Control stop) => c.GetVisualAncestors().TakeWhile(a => a != stop).Any(a => a is ScrollViewer or Viewbox || a is Control { ClipToBounds: true } && a is not Button);

        foreach (var name in ExpectedBars(_style))
            if (Named(name) is null) bad.Add($"{label}Leiste {name} nicht gefunden");
        foreach (var name in AuditBars)
        {
            if (Named(name) is not { } bar) continue;
            var br = At(bar);
            if (!Inside(br, area)) bad.Add($"{label}{name} ragt aus dem Fenster ({br:0} in {area:0})");
            foreach (var c in bar.GetVisualDescendants().OfType<Control>().Where(AuditShown))
            {
                if (Clipped(c, bar) || c.RenderTransform is not null && c.GetVisualAncestors().Any(a => a is Button)) continue;
                var cr = At(c);
                if (!Inside(cr, br)) { bad.Add($"{label}{N(c)} ragt über {name} ({cr:0} außerhalb {br:0})"); break; }
            }
        }
        if (_style == "trendo" && Named("dock-bar") is { } dock)
        {
            var dr = At(dock);
            foreach (var b in root.GetVisualDescendants().OfType<Button>().Where(b => AuditShown(b) && b.Name is { } n && (n.StartsWith("task-", StringComparison.Ordinal) || n.StartsWith("pinbar-", StringComparison.Ordinal))))
                if (!Inside(At(b), dr)) { bad.Add($"{label}{b.Name} steht außerhalb der Leiste ({At(b):0})"); break; }
            foreach (var side in new[] { "left-column", "right-scroll" })
                if (Named(side) is { } col)
                {
                    if (At(col).Intersects(dr.Deflate(1))) bad.Add($"{label}Leiste liegt über {side}");
                    // Teile der Spalte, die über ihren Rand hinaus unter die Leiste reichen (z. B. die Karte „Angeheftet“ bei Größe 130 %)
                    foreach (var part in col.GetVisualChildren().OfType<Control>().Where(AuditShown))
                        if (At(part) is var pr && pr.Bottom > dr.Top + 1 && pr.Right > dr.Left && pr.Left < dr.Right) { bad.Add($"{label}{N(part)} in {side} reicht unter die Leiste ({pr.Bottom:0} > {dr.Top:0})"); break; }
                }
            if (Named("start-menu") is { } sm && At(sm).Bottom > dr.Top + 1) bad.Add($"{label}Startmenü reicht über die Leiste ({At(sm).Bottom:0} > {dr.Top:0})");
            if (root.GetVisualDescendants().OfType<Canvas>().FirstOrDefault(c => c.Name == "window-area") is { } canvas)
                foreach (var f in canvas.Children.Where(AuditShown))
                    if (At(f).Bottom > dr.Top + 1) { bad.Add($"{label}Fenster {f.Name} reicht unter die Leiste ({At(f).Bottom:0} > {dr.Top:0})"); break; }
        }
        if (_style == "windows")
        {
            var tray = WinTray.Select(Named).OfType<Control>().Select(At).ToList();
            if (Named("os-toggle-widgets") is { } wd) tray.Add(At(wd));
            foreach (var b in root.GetVisualDescendants().OfType<Button>().Where(b => AuditShown(b) && b.Name is { } n && (n.StartsWith("os-app-", StringComparison.Ordinal) || n.StartsWith("os-task-", StringComparison.Ordinal) || n is "os-toggle-search" or "os-toggle-start" or "os-more")))
                if (tray.Any(t => t.Intersects(At(b).Deflate(1)))) { bad.Add($"{label}{b.Name} liegt über dem Infobereich oder den Widgets"); break; }
            if (Named("os-taskbar") is Border { Background: ISolidColorBrush { Color.A: < 255 } bg }) bad.Add($"{label}Taskleiste ist durchsichtig (Deckkraft {bg.Color.A}/255)");
        }
        if (_style == "mac" && Named("os-dock") is { } md)
            foreach (var hull in md.GetVisualDescendants().OfType<StackPanel>().Where(AuditShown))
                if (hull.Children.Count == 2 && hull.Children[0] is Button { IsVisible: false } hidden) { bad.Add($"{label}Lücke im Dock für {hidden.Name}"); break; }
        // Gegenprüfung B1: in den Rollbereichen der Shell (Karte „Angeheftet“, angeheftete Kacheln im Startmenü) darf kein Eintrag halb abgeschnitten sein –
        // ganz außerhalb ist in Ordnung (man rollt hin), teilweise sichtbar nicht. Die lange Studio-Liste im Startmenü ist bewusst ausgenommen (fortlaufende Liste).
        foreach (var sv in root.GetVisualDescendants().OfType<ScrollViewer>().Where(s => AuditShown(s) && s.Name is "pins-scroll" or "sm-pins-scroll"))
        {
            var vr = At(sv);
            // im Startmenü nur die angehefteten Kacheln (sm-pin-*) samt Inhalt – „Zuletzt verwendet“ und die Liste A–Z rollen fortlaufend
            var items = sv.Name == "pins-scroll" ? sv.GetVisualDescendants().OfType<Control>()
                : sv.GetVisualDescendants().OfType<Button>().Where(b => b.Name?.StartsWith("sm-pin-", StringComparison.Ordinal) == true).SelectMany(b => b.GetVisualDescendants().OfType<Control>().Prepend(b));
            foreach (var c in items.Where(x => x is Button or TextBlock && AuditShown(x)))
            {
                var cr = At(c);
                if (cr.Intersects(vr) && !Inside(cr, vr)) { bad.Add($"{label}{N(c)} in {sv.Name} ist nur teilweise sichtbar ({cr:0} in {vr:0})"); break; }
            }
        }
        if (_style == "trendo" && _dockBarBorder is not null)
        {
            // Mutationswächter: jedes angeheftete Studio steht in der Leiste (sichtbar oder in „Weitere“) – als pinbar-* oder als offenes Fenster task-*
            var names = _taskbar.Children.OfType<Button>().Select(b => b.Name ?? "").ToHashSet(StringComparer.Ordinal);
            foreach (var pin in _settings.PinnedStudios.Where(p => StudioCatalog.For(p) is not null))
                if (!names.Contains("pinbar-" + pin) && !Windows.TaskOrder.Any(w => string.Equals(_windowStudio.GetValueOrDefault(w.Id), pin, StringComparison.OrdinalIgnoreCase) && names.Contains("task-" + w.Id)))
                { bad.Add($"{label}angeheftetes Studio {pin} fehlt in der Leiste"); break; }
        }
        if (texts && Named("dock-bar") is { } dbar)
            foreach (var t in dbar.GetVisualDescendants().OfType<TextBlock>().Where(t => AuditShown(t) && t.Name?.EndsWith("-word", StringComparison.Ordinal) == true))
                if (t.FontSize < 10.95) bad.Add($"{label}Wort {N(t)} ist kleiner gesetzt ({t.FontSize:0.#} statt 11) – Gegenprüfung S5: einheitliche Größe");
        if (texts)
            foreach (var name in AuditTextAreas)
                if (Named(name) is { } part)
                    foreach (var t in part.GetVisualDescendants().OfType<TextBlock>())
                        if (TextCut(t)) bad.Add($"{label}Text {N(t)} ist abgeschnitten ({name}, braucht {NaturalWidth(t):0}, hat {t.Bounds.Width:0} Punkte)");
                        else if (WordSplit(t) is { } w) bad.Add($"{label}Wort „{w}“ in {N(t)} wird mitten im Wort getrennt ({name})");
        return bad;
    }

    /// <summary>Gegenprüfung B1: ein Wort, das breiter ist als sein umbrechendes Feld, wird mitten im Wort getrennt („Präsentatione / n“). Liefert das Wort.</summary>
    internal static string? WordSplit(TextBlock t)
    {
        if (t.TextWrapping == TextWrapping.NoWrap || string.IsNullOrWhiteSpace(t.Text) || !AuditShown(t) || t.Bounds.Width <= 0) return null;
        var probe = new TextBlock { FontSize = t.FontSize, FontWeight = t.FontWeight, FontFamily = t.FontFamily, FontStyle = t.FontStyle };
        foreach (var w in t.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            probe.Text = w; probe.Measure(Size.Infinity);
            if (probe.DesiredSize.Width > t.Bounds.Width + 0.01) return w; // schon ein Bruchteil zu breit trennt das Wort
        }
        return null;
    }

    /// <summary>T-0820i: Kopfzeile des offenen Programms (prog-band) auf abgeschnittene Texte prüfen – auch den kurzen Hinweis „Vorlage … geöffnet.“
    /// (nur mit echter Schrift aussagekräftig, also im Render-Werkzeug). Menüköpfe mit Zugriffstaste (AccessText, „_Datei“) zählen nicht.</summary>
    public List<string> HeadAudit(string label = "")
    {
        var bad = new List<string>();
        if (ActivePageRoot?.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == "prog-band" && AuditShown(b)) is not { } band) { bad.Add($"{label}Kopfzeile nicht gefunden"); return bad; }
        if (!band.GetVisualDescendants().OfType<SelectableTextBlock>().Any(t => t.Name == "prog-msg" && AuditShown(t))) bad.Add($"{label}Hinweis in der Kopfzeile fehlt");
        foreach (var t in band.GetVisualDescendants().OfType<TextBlock>().Where(t => t is not Avalonia.Controls.Primitives.AccessText))
            if (TextCut(t)) bad.Add($"{label}„{t.Text}“ abgeschnitten ({t.Name ?? "Text"}, {t.Bounds.Width:0} px breit)");
        return bad;
    }

    /// <summary>Text gekürzt („…“), über die erlaubten Zeilen hinaus umbrochen oder ohne Umbruch breiter als sein Feld.</summary>
    internal static bool TextCut(TextBlock t)
    {
        if (string.IsNullOrWhiteSpace(t.Text) || !AuditShown(t) || t.GetVisualAncestors().Any(a => a is TextBox or Viewbox)) return false;
        if (ManuallyCut(t)) return true;
        if (t.TextWrapping == TextWrapping.NoWrap) return NaturalWidth(t) > t.Bounds.Width + 1.5;
        var probe = new TextBlock { Text = t.Text, FontSize = t.FontSize, FontWeight = t.FontWeight, FontFamily = t.FontFamily, FontStyle = t.FontStyle, Padding = t.Padding, TextWrapping = t.TextWrapping, LetterSpacing = t.LetterSpacing, LineHeight = t.LineHeight };
        probe.Measure(new Size(t.Bounds.Width + 0.5, double.PositiveInfinity));
        return probe.DesiredSize.Height > t.Bounds.Height + 1.5;
    }

    /// <summary>Von Hand gekürzt: der Text endet auf „…“ und der Knopf trägt den längeren vollen Namen (frühere Fenster-Reihe: „Wissen…“).</summary>
    internal static bool ManuallyCut(TextBlock t)
    {
        var text = t.Text ?? "";
        if (!text.EndsWith('…') || text.Length < 2) return false;
        var stem = text[..^1].TrimEnd();
        var owner = t.GetVisualAncestors().OfType<Button>().FirstOrDefault() ?? t.Parent as Control;
        return owner is not null && Avalonia.Automation.AutomationProperties.GetName(owner) is { Length: > 0 } full && !full.EndsWith('…') && full.Length > stem.Length && full.StartsWith(stem, StringComparison.Ordinal);
    }
}
