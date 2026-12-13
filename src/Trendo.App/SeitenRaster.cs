using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Trendo.App;

/// <summary>T-0829e: Raster gleich großer Kacheln, das nur den sichtbaren Ausschnitt (und je zwei Reihen darüber und darunter) als Steuerelemente baut – auch bei Tausenden Seiten.
/// Liegt in einem <see cref="ScrollViewer"/>; die Stelle zum Einfügen beim Ziehen zeigt <see cref="Marke"/>.</summary>
public sealed class SeitenRaster : Panel
{
    readonly Dictionary<int, Control> _da = []; Rect _sicht; int _spalten = 1;
    public required int Anzahl { get; init; }
    public required Size Zelle { get; init; }
    public required Func<int, Control> Bauen { get; init; }
    public IBrush? MarkeFarbe { get; init; }
    public int Spalten => _spalten;
    public IReadOnlyDictionary<int, Control> Gebaut => _da;

    /// <summary>Einfügestelle: −1 = keine, sonst vor Kachel n (n = Anzahl: hinter der letzten).</summary>
    public int Marke { get => _marke; set { if (_marke == value) return; _marke = value; _strich.Background = MarkeFarbe ?? Brushes.Gold; _strich.IsVisible = value >= 0; InvalidateArrange(); } }
    int _marke = -1; readonly Border _strich = new() { Name = "raster-marke", Width = 4, CornerRadius = new CornerRadius(2), IsVisible = false, IsHitTestVisible = false, ZIndex = 5 };

    public SeitenRaster()
    {
        Children.Add(_strich);
        EffectiveViewportChanged += (_, e) => { var alt = Bereich(); _sicht = e.EffectiveViewport; if (Bereich() != alt) InvalidateMeasure(); };
    }

    int Reihen => (Anzahl + _spalten - 1) / _spalten;
    (int Von, int Bis) Bereich()
    {
        if (Anzahl == 0) return (0, -1);
        var erste = _sicht.Height <= 0 ? 0 : (int)Math.Floor(_sicht.Top / Zelle.Height) - 2; var letzte = _sicht.Height <= 0 ? 3 : (int)Math.Ceiling(_sicht.Bottom / Zelle.Height) + 1;
        erste = Math.Clamp(erste, 0, Reihen - 1); letzte = Math.Clamp(letzte, erste, Math.Min(Reihen - 1, erste + 60)); // Obergrenze, falls jemand das Raster ohne Rollbereich einsetzt
        return (erste * _spalten, Math.Min(Anzahl, (letzte + 1) * _spalten) - 1);
    }

    protected override Size MeasureOverride(Size platz)
    {
        var b = double.IsInfinity(platz.Width) ? Zelle.Width * 6 : platz.Width; _spalten = Math.Max(1, (int)(b / Zelle.Width)); var (von, bis) = Bereich();
        foreach (var (i, c) in _da.ToList()) if ((i < von || i > bis) && !c.IsKeyboardFocusWithin && !c.IsPointerOver) { Children.Remove(c); _da.Remove(i); }
        for (var i = von; i <= bis; i++) if (!_da.ContainsKey(i)) { var c = Bauen(i); _da[i] = c; Children.Add(c); }
        foreach (var c in Children) c.Measure(Zelle);
        return new(b, Reihen * Zelle.Height);
    }

    protected override Size ArrangeOverride(Size platz)
    {
        foreach (var (i, c) in _da) c.Arrange(Ort(i));
        if (_marke < 0 || Anzahl == 0) { _strich.Arrange(default); return platz; }
        var hinter = _marke >= Anzahl || _marke % _spalten == 0 && _marke > 0; var o = Ort(hinter ? _marke - 1 : _marke); // am Reihenanfang steht der Strich hinter der letzten Kachel der Reihe davor
        _strich.Arrange(new Rect(hinter ? o.Right - 4 : o.Left, o.Top + 6, 4, o.Height - 12)); return platz;
    }
    public Rect Ort(int i) => new(i % _spalten * Zelle.Width, i / _spalten * Zelle.Height, Zelle.Width, Zelle.Height);

    /// <summary>Kachel an der Stelle; in einer Lücke hinter dem Reihenende die letzte der Reihe, außerhalb −1.</summary>
    public int Bei(Point p)
    {
        if (Anzahl == 0 || p.X < -20 || p.Y < -20 || p.X > Bounds.Width + 20 || p.Y > Bounds.Height + 20) return -1;
        var r = Math.Clamp((int)(p.Y / Zelle.Height), 0, Reihen - 1); return Math.Min(Anzahl - 1, r * _spalten + Math.Clamp((int)(p.X / Zelle.Width), 0, _spalten - 1));
    }

    /// <summary>Kachel in den sichtbaren Ausschnitt rollen.</summary>
    public void Zeigen(int i)
    {
        if (i < 0 || i >= Anzahl || this.FindAncestorOfType<ScrollViewer>() is not { } sv) return; var o = Ort(i); var y = sv.Offset.Y;
        if (o.Top < y) y = o.Top; else if (o.Bottom > y + sv.Viewport.Height) y = o.Bottom - sv.Viewport.Height; else return; sv.Offset = new(0, Math.Max(0, y));
    }
}
