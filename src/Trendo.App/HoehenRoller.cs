using Avalonia;
using Avalonia.Controls;

namespace Trendo.App;

/// <summary>T-0825k: Rollfläche der Arbeitsfläche, die ihrem <see cref="FuellStapel"/> sagt, wie hoch sie ist.</summary>
public sealed class HoehenRoller : ScrollViewer
{
    protected override Type StyleKeyOverride => typeof(ScrollViewer);
    protected override Size MeasureOverride(Size a) { if (Content is FuellStapel s) s.Platz = a.Height; return base.MeasureOverride(a); }
}

/// <summary>T-0825k: Stapel, dessen letztes Element den Rest der Höhe bekommt, mindestens aber <see cref="Mindestens"/>. Reicht das Fenster nicht, rollt die Arbeitsfläche. Ohne <see cref="Fuellt"/> ein gewöhnlicher Stapel.</summary>
public sealed class FuellStapel : StackPanel
{
    double _platz;
    public bool Fuellt { get; set; }
    /// <summary>Wie <see cref="Fuellt"/>, aber das letzte Element darf höher werden als der Platz.</summary>
    public bool Dehnt { get; set; }
    public double Mindestens { get; set; } = 340;
    internal double Platz { set { if (_platz == value) return; _platz = value; if (Fuellt || Dehnt) InvalidateMeasure(); } }
    protected override Size MeasureOverride(Size a)
    {
        if ((Fuellt || Dehnt) && Children.Count > 0 && _platz is > 0 and < 1e6)
        {
            var h = _platz - Margin.Top - Margin.Bottom; foreach (var c in Children.SkipLast(1)) { c.Measure(new Size(a.Width, double.PositiveInfinity)); if (c.IsVisible) h -= c.DesiredSize.Height + Spacing; }
            if (Fuellt) Children[^1].Height = Math.Max(Mindestens, Math.Floor(h)); else Children[^1].MinHeight = Math.Max(0, Math.Floor(h));
        }
        return base.MeasureOverride(a);
    }
}
