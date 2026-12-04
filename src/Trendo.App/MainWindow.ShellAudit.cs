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
    static readonly string[] AuditTextAreas = ["dock-bar", "os-taskbar", "os-dock", "os-topbar", "os-menubar", "top-bar", "left-column", "desk-host"];
    static readonly string[] WinTray = ["os-halt", "os-cloud", "os-toggle-quick", "os-toggle-clock", "os-bell"];

    static bool AuditShown(Control c) => c.IsEffectivelyVisible && c.Bounds.Width > 0.5 && c.Bounds.Height > 0.5 && c.Opacity > 0;

    /// <summary>Befunde (leer = sauber): Teile ragen über eine Leistenkante oder aus dem Fenster, Fenster-Einträge stehen außerhalb der Leiste,
    /// die Leiste liegt über den Seitenspalten, Fenster reichen unter die Leiste, Windows-Symbole liegen über dem Infobereich, Mac-Dock mit Lücken,
    /// und mit <paramref name="texts"/> zusätzlich abgeschnittene Texte (nur mit echter Schrift aussagekräftig).</summary>
    public List<string> ShellAudit(bool texts, string label = "")
    {
        var bad = new List<string>();
        if ((Content as LayoutTransformControl)?.Child is not Control root) return bad;
        var area = new Rect(root.Bounds.Size);
        Control? Named(string name) => root.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == name && AuditShown(c));
        Rect At(Control c) => c.TranslatePoint(default, root) is { } a && c.TranslatePoint(new Point(c.Bounds.Width, c.Bounds.Height), root) is { } b
            ? new Rect(new Point(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)), new Point(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y))) : default;
        static string N(Control c) => c.Name ?? (c is TextBlock tb ? "„" + tb.Text + "“" : c.GetType().Name);
        bool Inside(Rect inner, Rect outer) => inner.X >= outer.X - 1 && inner.Right <= outer.Right + 1 && inner.Y >= outer.Y - 1 && inner.Bottom <= outer.Bottom + 1;
        static bool Clipped(Control c, Control stop) => c.GetVisualAncestors().TakeWhile(a => a != stop).Any(a => a is ScrollViewer or Viewbox || a is Control { ClipToBounds: true } && a is not Button);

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
        if (texts)
            foreach (var name in AuditTextAreas)
                if (Named(name) is { } part)
                    foreach (var t in part.GetVisualDescendants().OfType<TextBlock>())
                        if (TextCut(t)) bad.Add($"{label}Text {N(t)} ist abgeschnitten ({name}, braucht {NaturalWidth(t):0}, hat {t.Bounds.Width:0} Punkte)");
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
