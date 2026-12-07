using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Trendo.Core.Media;

namespace Trendo.App;

/// <summary>T-0824c: Noten- und Schlagzeugraster für „Spiel-Sound &amp; Musik“. Klick setzt oder löscht, Ziehen nach rechts bestimmt die Länge. Pfeile wandern, Umschalt mit links und rechts ändert die Länge, Enter setzt oder löscht.</summary>
public sealed class NotenCanvas : Control
{
    public IReadOnlyList<(int Ton, string Name)> Zeilen { get; set; } = [];
    public int Spalten { get; set; } = 16;
    public int JeTakt { get; set; } = 16;
    public IReadOnlyList<(int Ton, int Start, int Laenge, int Staerke)> Noten { get; set; } = [];
    /// <summary>Ton, Beginn und Länge in Sechzehnteln.</summary>
    public Action<int, int, int>? Umschalten { get; set; }
    public (int Zeile, int Spalte) Marke { get; set; }
    public int Laenge { get; set; } = 1;
    public Action<(int Zeile, int Spalte), int>? MarkeNeu { get; set; }
    public double ZeilenHoehe { get; set; } = 17;
    const double Rand = 104;
    (int Z, int S)? _ab; int _bis;

    static IBrush B(string h) => new ImmutableSolidColorBrush(Color.Parse(h));
    static readonly IBrush Grund = B("#101014"), Dunkel = B("#17171C"), Gold = B("#D4A017"), Hell = B("#E7E3D8"), Matt = B("#A8A294"), Blass = B("#55D4A017");
    static readonly IPen Fein = new ImmutablePen(B("#24242B").ToImmutable(), 1), Schlag = new ImmutablePen(B("#3A3A44").ToImmutable(), 1), Takt = new ImmutablePen(B("#77704F").ToImmutable(), 1.5), Kante = new ImmutablePen(B("#101014").ToImmutable(), 1), Wahl = new ImmutablePen(B("#FFFFFF").ToImmutable(), 1.5);

    public NotenCanvas() { Focusable = true; ClipToBounds = true; }
    protected override Size MeasureOverride(Size a) => new(double.IsInfinity(a.Width) ? 900 : a.Width, Zeilen.Count * ZeilenHoehe);
    double Breite => Math.Max(2, (Bounds.Width - Rand) / Math.Max(1, Spalten));
    public Point Mitte(int zeile, int spalte) => new(Rand + (spalte + 0.5) * Breite, (zeile + 0.5) * ZeilenHoehe);
    (int Z, int S)? Feld(Point p) { var z = (int)(p.Y / ZeilenHoehe); var s = (int)((p.X - Rand) / Breite); return p.X < Rand || z < 0 || z >= Zeilen.Count || s < 0 || s >= Spalten ? null : (z, s); }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e); Focus(); if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || Feld(e.GetPosition(this)) is not { } f) return;
        _ab = f; _bis = f.S; Marke = f; e.Pointer.Capture(this); e.Handled = true; InvalidateVisual();
    }
    protected override void OnPointerMoved(PointerEventArgs e) { base.OnPointerMoved(e); if (_ab is not { } a) return; _bis = Math.Clamp((int)((e.GetPosition(this).X - Rand) / Breite), a.S, Spalten - 1); InvalidateVisual(); }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); e.Pointer.Capture(null); if (_ab is not { } a) return; _ab = null;
        var l = _bis > a.S ? _bis - a.S + 1 : Math.Min(Laenge, Spalten - a.S); if (_bis > a.S) Laenge = l; MarkeNeu?.Invoke(Marke, Laenge); Umschalten?.Invoke(Zeilen[a.Z].Ton, a.S, l);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); if (Zeilen.Count == 0) return; var (z, s) = Marke; var um = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        switch (e.Key)
        {
            case Key.Left when um: Laenge = Math.Max(1, Laenge - 1); break;
            case Key.Right when um: Laenge = Math.Min(Spalten, Laenge + 1); break;
            case Key.Left: s--; break;
            case Key.Right: s++; break;
            case Key.Up: z--; break;
            case Key.Down: z++; break;
            case Key.Home: s = 0; break;
            case Key.End: s = Spalten - 1; break;
            case Key.Enter or Key.Space: e.Handled = true; Umschalten?.Invoke(Zeilen[z].Ton, s, Math.Min(Laenge, Spalten - s)); return;
            default: return;
        }
        Marke = (Math.Clamp(z, 0, Zeilen.Count - 1), Math.Clamp(s, 0, Spalten - 1)); MarkeNeu?.Invoke(Marke, Laenge); e.Handled = true; InvalidateVisual();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs c) { base.OnPropertyChanged(c); if (c.Property == IsFocusedProperty) InvalidateVisual(); }

    public override void Render(DrawingContext g)
    {
        g.FillRectangle(Grund, new Rect(Bounds.Size)); var b = Breite; var h = ZeilenHoehe; var ende = Rand + Spalten * b;
        for (var z = 0; z < Zeilen.Count; z++)
        {
            if (Zeilen[z].Name.Contains('#') || Zeilen.Count < 12 && z % 2 == 1) g.FillRectangle(Dunkel, new Rect(Rand, z * h, ende - Rand, h));
            g.DrawLine(Fein, new(0, z * h), new(ende, z * h));
            var t = new FormattedText(Zeilen[z].Name, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, 12, Zeilen[z].Name.StartsWith('C') && !Zeilen[z].Name.Contains('#') || Zeilen.Count < 12 ? Hell : Matt); g.DrawText(t, new(8, z * h + (h - t.Height) / 2));
        }
        for (var s = 0; s <= Spalten; s++) g.DrawLine(s % JeTakt == 0 ? Takt : s % 4 == 0 ? Schlag : Fein, new(Rand + s * b, 0), new(Rand + s * b, Zeilen.Count * h));
        foreach (var n in Noten)
            for (var z = 0; z < Zeilen.Count; z++)
                if (Zeilen[z].Ton == n.Ton) using (g.PushOpacity(0.5 + n.Staerke / 254.0)) g.DrawRectangle(Gold, Kante, new Rect(Rand + n.Start * b + 0.5, z * h + 1.5, Math.Max(2, Math.Min(n.Laenge, Spalten - n.Start) * b - 1), h - 3), 2, 2);
        if (_ab is { } a) g.DrawRectangle(Blass, null, new Rect(Rand + a.S * b, a.Z * h + 1, (_bis - a.S + 1) * b, h - 2));
        if (IsFocused) g.DrawRectangle(null, Wahl, new Rect(Rand + Marke.Spalte * b, Marke.Zeile * h + 1, Math.Min(Laenge, Spalten - Marke.Spalte) * b, h - 2));
    }
}

/// <summary>Wellenform eines fertigen Klangs mit Zeitangabe.</summary>
public sealed class KlangWelle : Control
{
    public AudioBuf? Ton { get; set; }
    static readonly ImmutableSolidColorBrush Grund = new(Color.Parse("#101014")), Gold = new(Color.Parse("#D4A017")), Matt = new(Color.Parse("#A8A294")), Linie = new(Color.Parse("#3A3A44"));
    static readonly IPen Strich = new ImmutablePen(Gold, 1), Mitte = new ImmutablePen(Linie, 1);
    protected override Size MeasureOverride(Size a) => new(double.IsInfinity(a.Width) ? 600 : a.Width, double.IsInfinity(a.Height) ? 110 : a.Height);
    public override void Render(DrawingContext g)
    {
        g.FillRectangle(Grund, new Rect(Bounds.Size)); if (Ton is null || Ton.Length == 0) return;
        var h = Bounds.Height - 18; var p = AudioEdit.Peaks(Ton, Math.Max(1, (int)Bounds.Width)); g.DrawLine(Mitte, new(0, h / 2), new(Bounds.Width, h / 2));
        for (var x = 0; x < p.Length; x++) g.DrawLine(Strich, new(x + 0.5, h / 2 * (1 - p[x].Max)), new(x + 0.5, h / 2 * (1 - p[x].Min) + 0.5));
        FormattedText T(double s) => new(s.ToString(s < 10 ? "0.00" : "0.0", CultureInfo.GetCultureInfo("de-DE")) + " s", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, 12, Matt);
        var e = T(Ton.Seconds); g.DrawText(T(0), new(4, h + 1)); g.DrawText(e, new(Bounds.Width - e.Width - 4, h + 1));
    }
}
