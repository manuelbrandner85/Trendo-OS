using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Trendo.Core.Haus;
using static Trendo.Core.Wissen.TimelineKit;

namespace Trendo.App;

/// <summary>T-0823a: Zeichenfläche von „Netzwerk planen“. Zeichnet dieselben Bausteine wie SVG und PDF (<see cref="Netzplan.Szene"/>).
/// Gerät ziehen = verschieben (eine Änderung je Zug), leere Fläche ziehen = Ausschnitt, Mausrad = Zoom, Klick = wählen; im Verbinden-Modus wählt der Klick das zweite Gerät.
/// Tasten: N und P wählen das nächste oder vorige Gerät, Pfeile schieben es um 10, Entf löscht, + − 0 zoomen, Esc beendet das Verbinden.</summary>
public sealed class NetzplanCanvas : Control
{
    readonly NpBuch _b; Scene _szene;
    public NetzplanCanvas(NpBuch b) { _b = b; _szene = Netzplan.Szene(b); ClipToBounds = true; Focusable = true; }

    public string? Gewaehlt { get; set; }
    /// <summary>Verbinden-Modus: Gerät, von dem das Kabel ausgeht.</summary>
    public string? VerbindenVon { get; set; }
    /// <summary>Ansicht (Zoom, Verschiebung); null = einpassen.</summary>
    public (double Zoom, double X, double Y)? Ansicht { get; set; }
    public Action<(double, double, double)?>? AnsichtNeu { get; set; }
    public Action<string?>? Geklickt { get; set; }
    public Action<string, double, double>? Verschoben { get; set; }
    public Action? Loeschen { get; set; }
    public Action? Abbrechen { get; set; }

    string? _zug; bool _aktiv; Point _start, _maus; (double Z, double X, double Y) _v0; double _gx, _gy;

    protected override Size MeasureOverride(Size a) => new(double.IsInfinity(a.Width) ? 900 : a.Width, double.IsInfinity(a.Height) ? 480 : a.Height);

    public (double Zoom, double X, double Y) Jetzt
    {
        get
        {
            if (Ansicht is { } v) return v;
            double w = Math.Max(100, Bounds.Width), h = Math.Max(100, Bounds.Height), unten = Netzplan.Lesbar / Schirm, z = Math.Clamp(Passt, unten, Math.Max(1.3, unten)); // stark verkleinerte Oberfläche (z. B. Fenster-Animation): lesbar geht vor, nie Min über Max
            return (z, Math.Max(0, (w - _szene.Width * z) / 2), Math.Max(0, (h - _szene.Height * z) / 2));
        }
    }
    /// <summary>Echte Bildschirmpixel je Einheit dieser Fläche: Das Fenster skaliert seine Oberfläche mit.</summary>
    double Schirm => TopLevel.GetTopLevel(this) is { } t && this.TransformToVisual(t) is { M11: > 0.1 } m ? m.M11 : 1;
    double Passt => Math.Min(Math.Max(100, Bounds.Width) / _szene.Width, Math.Max(100, Bounds.Height) / _szene.Height);
    /// <summary>Schriftgröße in Bildschirmpixeln bei der jetzigen Ansicht.</summary>
    public double Pixel(double groesse) => groesse * Jetzt.Zoom * Schirm;
    /// <summary>Die lesbare Ansicht zeigt nicht den ganzen Plan.</summary>
    public bool ZuGross => Ansicht is null && Passt < Netzplan.Lesbar / Schirm - 0.001;
    /// <summary>Portnummern erscheinen erst, wenn sie lesbar sind.</summary>
    public bool ZeigtPorts => Pixel(Netzplan.PortGroesse) >= 11;
    public Point AufSchirm(double x, double y) { var (z, ox, oy) = Jetzt; return new(x * z + ox, y * z + oy); }
    string? Treffer(Point p) { var (z, ox, oy) = Jetzt; double x = (p.X - ox) / z, y = (p.Y - oy) / z; return _szene.Hits.Where(h => x >= h.Value.X && x <= h.Value.X + h.Value.W && y >= h.Value.Y && y <= h.Value.Y + h.Value.H).Select(h => h.Key).LastOrDefault(); }
    void Setzen((double, double, double)? v) { Ansicht = v; InvalidateVisual(); AnsichtNeu?.Invoke(v); }
    public void Zoom(double f, Point? um = null) { var (z, x, y) = Jetzt; var c = um ?? new Point(Bounds.Width / 2, Bounds.Height / 2); var n = Math.Clamp(z * f, Math.Min(0.2, z), 3); Setzen((n, c.X - (c.X - x) * n / z, c.Y - (c.Y - y) * n / z)); }
    /// <summary>Alles zeigen: bei großen Plänen auch kleiner als die lesbare Startansicht.</summary>
    public void Einpassen() { Setzen(null); if (!ZuGross) return; var z = Math.Max(0.05, Passt); Setzen((z, Math.Max(0, (Bounds.Width - _szene.Width * z) / 2), Math.Max(0, (Bounds.Height - _szene.Height * z) / 2))); }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e) { base.OnPointerWheelChanged(e); Zoom(e.Delta.Y > 0 ? 1.15 : 1 / 1.15, e.GetPosition(this)); e.Handled = true; }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e); Focus(); if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _start = e.GetPosition(this); _v0 = Jetzt; _zug = Treffer(_start); _aktiv = true;
        if (_zug is { } id) { var g = _b.Geraete.First(x => x.Id == id); (_gx, _gy) = (g.X, g.Y); }
        e.Pointer.Capture(this); e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e); _maus = e.GetPosition(this);
        if (!_aktiv) { var tipp = Treffer(_maus) is { } t && _b.Geraete.FirstOrDefault(q => q.Id == t) is { } n ? string.Join("\n", new[] { n.Name, n.Art, n.Ort, n.Ip, n.Ip6 }.Where(q => q.Length > 0).Distinct()) : null; if (!Equals(ToolTip.GetTip(this), tipp)) ToolTip.SetTip(this, tipp); }
        if (!_aktiv) { if (VerbindenVon is not null) InvalidateVisual(); return; }
        var d = _maus - _start; if (Math.Abs(d.X) + Math.Abs(d.Y) < 4) return;
        if (_zug is not null && VerbindenVon is null) { if (Ansicht is null) Ansicht = _v0; var g = _b.Geraete.First(x => x.Id == _zug); (g.X, g.Y) = Platz(_gx + d.X / _v0.Z, _gy + d.Y / _v0.Z); _szene = Netzplan.Szene(_b); }
        else Ansicht = (_v0.Z, _v0.X + d.X, _v0.Y + d.Y);
        InvalidateVisual();
    }

    /// <summary>Auf das 10er-Raster und in die Zeichnung.</summary>
    static (double, double) Platz(double x, double y) => (Math.Clamp(Math.Round(x / 10) * 10, 0, 8000), Math.Clamp(Math.Round(y / 10) * 10, 0, 8000));

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); e.Pointer.Capture(null); if (!_aktiv) return; _aktiv = false;
        var d = e.GetPosition(this) - _start;
        if (Math.Abs(d.X) + Math.Abs(d.Y) < 4) { Geklickt?.Invoke(_zug); return; }
        AnsichtNeu?.Invoke(Ansicht);
        if (_zug is { } id && VerbindenVon is null) { var g = _b.Geraete.First(x => x.Id == id); if (g.X != _gx || g.Y != _gy) Verschoben?.Invoke(id, g.X, g.Y); }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); var g = _b.Geraete.FirstOrDefault(x => x.Id == Gewaehlt);
        void Schieben(double dx, double dy) { if (g is null) return; var (x, y) = Platz(g.X + dx, g.Y + dy); Verschoben?.Invoke(g.Id, x, y); }
        switch (e.Key)
        {
            case Key.Left: Schieben(-10, 0); break;
            case Key.Right: Schieben(10, 0); break;
            case Key.Up: Schieben(0, -10); break;
            case Key.Down: Schieben(0, 10); break;
            case Key.Delete when g is not null: Loeschen?.Invoke(); break;
            case Key.Escape when VerbindenVon is not null: Abbrechen?.Invoke(); break;
            case Key.Add or Key.OemPlus: Zoom(1.2); break;
            case Key.Subtract or Key.OemMinus: Zoom(1 / 1.2); break;
            case Key.D0 or Key.NumPad0: Einpassen(); break;
            case Key.N or Key.P when _b.Geraete.Count > 0 && e.KeyModifiers == KeyModifiers.None: { var i = _b.Geraete.FindIndex(x => x.Id == Gewaehlt); Geklickt?.Invoke(_b.Geraete[(i + (e.Key == Key.N ? 1 : _b.Geraete.Count - (i < 0 ? 0 : 1))) % _b.Geraete.Count].Id); break; }
            default: return;
        }
        e.Handled = true;
    }

    static readonly IBrush Grund = new ImmutableSolidColorBrush(Color.Parse("#101014")), Punkt = new ImmutableSolidColorBrush(Color.Parse("#26292E")), Gold = new ImmutableSolidColorBrush(Color.Parse("#D4A017"));
    static IBrush F(string hex) => new ImmutableSolidColorBrush(Color.Parse(hex));

    public override void Render(DrawingContext g)
    {
        g.FillRectangle(Grund, new Rect(Bounds.Size)); var (z, ox, oy) = Jetzt; var schritt = 40 * z; var ports = ZeigtPorts;
        if (schritt >= 14) for (var x = (ox % schritt + schritt) % schritt; x < Bounds.Width; x += schritt) for (var y = (oy % schritt + schritt) % schritt; y < Bounds.Height; y += schritt) g.FillRectangle(Punkt, new Rect(x, y, 2, 2));
        using (g.PushTransform(Matrix.CreateScale(z, z) * Matrix.CreateTranslation(ox, oy)))
            foreach (var p in _szene.Prims)
                switch (p)
                {
                    case PLine l: g.DrawLine(new Pen(F(l.Color), l.Width, l.Dashed ? new DashStyle([4, 3], 0) : null), new(l.X1, l.Y1), new(l.X2, l.Y2)); break;
                    case PRect r: { var an = r.ItemId == Gewaehlt || r.ItemId == VerbindenVon; g.DrawRectangle(F(r.Fill), new Pen(an ? Gold : F(r.Stroke ?? r.Fill), an ? 2.4 : 1.2), new Rect(r.X, r.Y, r.W, r.H), r.Radius, r.Radius); break; }
                    case PText { Size: Netzplan.PortGroesse } when !ports: break;
                    case PText t: { var ft = new FormattedText(t.Text, CultureInfo.GetCultureInfo("de-DE"), FlowDirection.LeftToRight, new Typeface("Inter", FontStyle.Normal, t.Bold ? FontWeight.SemiBold : FontWeight.Normal), t.Size, F(t.Color)); g.DrawText(ft, new(t.Anchor > 0 ? t.X - ft.Width : t.X, t.Y - ft.Baseline)); break; }
                }
        if (VerbindenVon is { } id && _b.Geraete.FirstOrDefault(x => x.Id == id) is { } von && _maus != default) g.DrawLine(new Pen(Gold, 1.5, new DashStyle([4, 3], 0)), AufSchirm(von.X + Netzplan.B / 2, von.Y + Netzplan.H / 2), _maus);
    }
}
