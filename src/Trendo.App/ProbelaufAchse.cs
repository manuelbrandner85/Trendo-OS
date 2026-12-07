using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Trendo.Core.Haus;

namespace Trendo.App;

/// <summary>T-0823a: Zeitachse des Probelaufs (0 bis 24 Uhr). Je Gerät eine Spur: gefüllt = an oder offen, Messwerte als Zahl an der Stelle der Änderung; oben die Starts der Abläufe.</summary>
public sealed class ProbelaufAchse(HsBuch b, HsProbe p) : Control
{
    const double Links = 170, Zeile = 26, Kopf = 46;
    readonly List<HsGeraet> _g = b.Geraete.Where(g => p.Spuren[g.Entity].Count > 1).ToList();

    protected override Size MeasureOverride(Size a) => new(double.IsInfinity(a.Width) ? 900 : a.Width, Kopf + Math.Max(1, _g.Count) * Zeile + 6);

    static readonly IBrush Hell = new ImmutableSolidColorBrush(Color.Parse("#F2F2F2")), Leise = new ImmutableSolidColorBrush(Color.Parse("#B8BEC6")), Linie = new ImmutableSolidColorBrush(Color.Parse("#2E3238")), Spur = new ImmutableSolidColorBrush(Color.Parse("#1E2126")), Gold = new ImmutableSolidColorBrush(Color.Parse("#D4A017")), Melder = new ImmutableSolidColorBrush(Color.Parse("#6FA8DC")), Nacht = new ImmutableSolidColorBrush(Color.Parse("#14171C"));
    static FormattedText T(string s, IBrush f, double max = double.PositiveInfinity) { var t = new FormattedText(s, CultureInfo.GetCultureInfo("de-DE"), FlowDirection.LeftToRight, new Typeface("Inter"), Schrift.Hilfe, f) { MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis }; if (double.IsFinite(max)) t.MaxTextWidth = max; return t; }
    static bool An(string z) => z is "on" or "open" or "unlocked" or "heat" or "playing" or "home";

    public override void Render(DrawingContext c)
    {
        double w = Bounds.Width - Links - 12, unten = Kopf + _g.Count * Zeile; double X(int s) => Links + w * s / 86400.0;
        if (Heimautomation.Sekunde(b.Aufgang) is { } auf && Heimautomation.Sekunde(b.Untergang) is { } unter && auf < unter) { c.FillRectangle(Nacht, new Rect(X(0), 20, X(auf) - X(0), unten - 20)); c.FillRectangle(Nacht, new Rect(X(unter), 20, X(86400) - X(unter), unten - 20)); }
        for (var h = 0; h <= 24; h += w > 560 ? 2 : 4) { c.DrawLine(new Pen(Linie, 1), new(X(h * 3600), 20), new(X(h * 3600), unten)); var t = T(h.ToString(CultureInfo.InvariantCulture), Leise); c.DrawText(t, new(X(h * 3600) - t.Width / 2, 2)); }
        c.DrawText(T("Ablauf startet", Leise), new(0, 25)); foreach (var s in p.Schritte.Where(s => s.Art == "start")) c.DrawEllipse(Gold, null, new Point(X(s.Sekunde), 33), 4, 4);
        for (var i = 0; i < _g.Count; i++)
        {
            var g = _g[i]; var y = Kopf + i * Zeile; c.DrawText(T(g.Name, Hell, Links - 12), new(0, y + 4)); c.FillRectangle(Spur, new Rect(X(0), y + 5, w, Zeile - 10)); var l = p.Spuren[g.Entity]; var frei = 0.0;
            for (var k = 0; k < l.Count; k++)
            {
                double von = X(l[k].Sekunde), bis = X(k + 1 < l.Count ? l[k + 1].Sekunde : 86400);
                if (An(l[k].Zustand)) c.FillRectangle(g.Bereich == "binary_sensor" ? Melder : Gold, new Rect(von, y + 5, Math.Max(3, bis - von), Zeile - 10));
                else if (double.TryParse(l[k].Zustand, NumberStyles.Float, CultureInfo.InvariantCulture, out _)) { c.DrawLine(new Pen(Melder, 2), new(von, y + 5), new(von, y + Zeile - 5)); var t = T(Heimautomation.ZustandText(l[k].Zustand, g.Bereich, g.Einheit), Hell); if (von >= frei && von + t.Width + 5 < bis) { c.DrawText(t, new(von + 4, y + 5)); frei = von + t.Width + 8; } }
            }
        }
        if (_g.Count == 0) c.DrawText(T("An diesem Tag ändert sich kein Gerät.", Leise), new(Links, Kopf + 4));
    }
}
