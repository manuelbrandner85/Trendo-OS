using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Trendo.Core.Spiele.Brett;

namespace Trendo.App;

/// <summary>T-0824c: Zeichenfläche für Plan, Karten, Druckbogen und Schachtel. Zeigt dieselbe Zeichenbeschreibung, aus der das PDF entsteht. Mit <see cref="Klick"/> wird sie zum Editor: Klick, Ziehen, Pfeile, Enter und Entf.</summary>
public sealed class BrettCanvas : Control
{
    public BrettBild? Bild { get; set; }
    public IReadOnlyList<(double X, double Y)> Zellen { get; set; } = [];
    public double Zelle { get; set; } = 10;
    /// <summary>Belegte Stellen: dort kein Rasterpunkt, damit er nicht im Feldtext liegt.</summary>
    public IReadOnlySet<(double X, double Y)> Belegt { get; set; } = new HashSet<(double X, double Y)>();
    public IReadOnlyList<(double X, double Y)>? Wahl { get; set; }
    /// <summary>Schreibmarke in mm.</summary>
    public (double X, double Y) Marke { get; set; }
    /// <summary>Stelle in mm und ob Umschalt gedrückt war.</summary>
    public Action<double, double, bool>? Klick { get; set; }
    public Action<(double X, double Y), (double X, double Y)>? Ziehen { get; set; }
    public Action? Entfernen { get; set; }
    public Action<(double X, double Y)>? MarkeNeu { get; set; }
    public bool Papier { get; set; }
    Point? _ab; Point _bis;

    static ImmutableSolidColorBrush B(string h) => new(Color.Parse(h));
    static readonly IBrush Schatten = B("#66000000"), Punkt = B("#8A7A52");
    static readonly IPen Gold = new ImmutablePen(B("#B4530A"), 3), Fokus = new ImmutablePen(B("#1D4ED8"), 2, new ImmutableDashStyle([3, 2], 0)), Zug = new ImmutablePen(B("#B4530A"), 2);
    static readonly Typeface Normal = new("Arial"), Fett = new("Arial", FontStyle.Normal, FontWeight.Bold);

    public BrettCanvas() { ClipToBounds = true; }
    protected override Size MeasureOverride(Size a)
    {
        if (Bild is not { } v) return default; var w = double.IsInfinity(a.Width) ? 800 : a.Width; var h = double.IsInfinity(a.Height) ? MaxHeight : Math.Min(a.Height, MaxHeight); var m = Math.Min(w / v.B, h / v.H); return new(v.B * m, v.H * m);
    }
    public double Massstab => Bild is { } v ? Math.Min(Bounds.Width / v.B, Bounds.Height / v.H) : 1;
    public Point Stelle(double x, double y) => new(x * Massstab, y * Massstab);

    protected override void OnPointerPressed(PointerPressedEventArgs e) { base.OnPointerPressed(e); if (Klick is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return; Focus(); _ab = _bis = e.GetPosition(this); e.Pointer.Capture(this); e.Handled = true; }
    protected override void OnPointerMoved(PointerEventArgs e) { base.OnPointerMoved(e); if (_ab is null) return; _bis = e.GetPosition(this); InvalidateVisual(); }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); e.Pointer.Capture(null); if (_ab is not { } a || Bild is not { } v) return; _ab = null; var m = Massstab; (double X, double Y) P(Point p) => (Math.Clamp(p.X / m, 0, v.B), Math.Clamp(p.Y / m, 0, v.H)); Marke = P(_bis); MarkeNeu?.Invoke(Marke);
        if (Ziehen is not null && Point.Distance(a, _bis) > 8) Ziehen(P(a), P(_bis)); else Klick?.Invoke(P(a).X, P(a).Y, e.KeyModifiers.HasFlag(KeyModifiers.Shift)); InvalidateVisual();
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); if (Klick is null || Bild is not { } v) return; var (x, y) = Marke;
        switch (e.Key)
        {
            case Key.Enter or Key.Space: e.Handled = true; Klick(x, y, e.KeyModifiers.HasFlag(KeyModifiers.Shift)); return;
            case Key.Delete when Entfernen is not null: e.Handled = true; Entfernen(); return;
            case Key.Left or Key.Right or Key.Up or Key.Down:
                var (dx, dy) = e.Key switch { Key.Left => (-1, 0), Key.Right => (1, 0), Key.Up => (0, -1), _ => (0, 1) };
                if (Zellen.Count == 0) (x, y) = (Math.Clamp(x + dx * 5, 0, v.B), Math.Clamp(y + dy * 5, 0, v.H));
                else { var da = Zellen.MinBy(c => (c.X - x) * (c.X - x) + (c.Y - y) * (c.Y - y)); var n = Zellen.Where(c => dx != 0 ? (c.X - da.X) * dx > 0.1 && Math.Abs(c.Y - da.Y) < 0.1 : (c.Y - da.Y) * dy > 0.1).OrderBy(c => Math.Abs(c.X - da.X) + 3 * Math.Abs(c.Y - da.Y)).ToList(); (x, y) = n.Count > 0 ? n[0] : da; }
                break;
            default: return;
        }
        Marke = (x, y); MarkeNeu?.Invoke(Marke); e.Handled = true; InvalidateVisual();
    }
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs c) { base.OnPropertyChanged(c); if (c.Property == IsFocusedProperty) InvalidateVisual(); }

    public override void Render(DrawingContext g)
    {
        if (Bild is not { } v) return; var m = Massstab; g.FillRectangle(Papier ? Brushes.White : Brushes.Transparent, new Rect(0, 0, v.B * m, v.H * m)); Male(g, v.Formen, m);
        foreach (var (x, y) in Zellen) if (!Belegt.Contains((x, y))) g.DrawEllipse(Punkt, null, new Point(x * m, y * m), 1.6, 1.6);
        if (Wahl is { Count: > 2 } w) g.DrawGeometry(null, Gold, Geometrie([w], m)); if (IsFocused && Klick is not null) { var r = Zelle * m * 0.5; g.DrawRectangle(null, Fokus, new Rect(Marke.X * m - r, Marke.Y * m - r, 2 * r, 2 * r)); } if (_ab is { } a && Ziehen is not null && Point.Distance(a, _bis) > 8) g.DrawLine(Zug, a, _bis);
    }

    static StreamGeometry Geometrie(IReadOnlyList<IReadOnlyList<(double X, double Y)>> ringe, double m)
    {
        var s = new StreamGeometry(); using var c = s.Open(); c.SetFillRule(FillRule.EvenOdd); foreach (var r in ringe) { if (r.Count < 2) continue; c.BeginFigure(new(r[0].X * m, r[0].Y * m), true); for (var i = 1; i < r.Count; i++) c.LineTo(new(r[i].X * m, r[i].Y * m)); c.EndFigure(true); } return s;
    }
    static void Male(DrawingContext g, IEnumerable<BrettForm> formen, double m)
    {
        foreach (var f in formen)
            switch (f)
            {
                case BrettFlaeche a: g.DrawGeometry(a.Fuell.Length > 0 ? B(a.Fuell) : null, a.Strich.Length > 0 ? new ImmutablePen(B(a.Strich), Math.Max(1, a.Staerke * m)) : null, Geometrie(a.Ringe, m)); break;
                case BrettLinie l: g.DrawLine(new ImmutablePen(B(l.Farbe), Math.Max(1, l.Staerke * m), l.Gestrichelt ? new ImmutableDashStyle([4, 3], 0) : null), new(l.X1 * m, l.Y1 * m), new(l.X2 * m, l.Y2 * m)); break;
                case BrettText t: var px = t.Pt * BrettZeichnen.PtMm * m; if (px < 1.5) break; var ft = new FormattedText(t.Text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, t.Fett ? Fett : Normal, px, B(t.Farbe)); g.DrawText(ft, new(t.X * m - (t.Mitte ? ft.Width / 2 : 0), t.Y * m - ft.Baseline)); break;
                case BrettGruppe q:
                    var lage = q.Kopf ? Matrix.CreateRotation(Math.PI) * Matrix.CreateTranslation((q.X + q.B) * m, (q.Y + q.H) * m) : Matrix.CreateTranslation(q.X * m, q.Y * m);
                    using (g.PushTransform(lage)) { if (q.Schnitt is { } c) using (g.PushClip(new Rect(c.X * m, c.Y * m, c.B * m, c.H * m))) Male(g, q.Formen, m); else Male(g, q.Formen, m); } break;
            }
    }
}

/// <summary>Balken für Wahrscheinlichkeiten, auf Wunsch mit Streubereich. Der Wert steht über dem Balken, solange Platz ist.</summary>
public sealed class BrettBalken : Control
{
    public IReadOnlyList<(string Name, double Wert, double Von, double Bis, bool An)> Werte { get; set; } = [];
    static readonly ImmutableSolidColorBrush Gold = new(Color.Parse("#D4A017")), Blass = new(Color.Parse("#6B6350")), Hell = new(Color.Parse("#E7E3D8")), Linie = new(Color.Parse("#3A3A44"));
    static readonly IPen Achse = new ImmutablePen(Linie, 1), Streu = new ImmutablePen(Hell, 1.5);
    protected override Size MeasureOverride(Size a) => new(double.IsInfinity(a.Width) ? 600 : a.Width, double.IsInfinity(a.Height) ? 200 : a.Height);
    public override void Render(DrawingContext g)
    {
        if (Werte.Count == 0) return; var (b, h) = (Math.Min(90, Bounds.Width / Werte.Count), Bounds.Height - 40); var max = Math.Max(1e-9, Werte.Max(w => Math.Max(w.Wert, w.Bis))); static FormattedText T(string t) => new(t, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, 12, Hell); g.DrawLine(Achse, new(0, 20 + h), new(b * Werte.Count, 20 + h)); double frei = -1, freiOben = -1;
        for (var i = 0; i < Werte.Count; i++)
        {
            var w = Werte[i]; var x = i * b; var y = 20 + h - h * w.Wert / max; g.FillRectangle(w.An ? Gold : Blass, new Rect(x + b * 0.12, y, Math.Max(1, b * 0.76), 20 + h - y)); var n = T(w.Name); var nx = x + (b - n.Width) / 2; if (nx >= frei) { g.DrawText(n, new(nx, 22 + h)); frei = nx + n.Width + 6; }
            if (w.Bis > 0) { var (o, u) = (20 + h - h * w.Bis / max, 20 + h - h * w.Von / max); g.DrawLine(Streu, new(x + b / 2, o), new(x + b / 2, u)); y = o; } var p = T((w.Wert * 100).ToString("0.0", Brettspiel.De) + " %"); var px = x + (b - p.Width) / 2; if (p.Width < b + 2 && px >= freiOben) { g.DrawText(p, new(px, y - 17)); freiOben = px + p.Width; }
        }
    }
}
