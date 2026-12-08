using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using static Trendo.Core.Wissen.TimelineKit;

namespace Trendo.App;

/// <summary>T-0825c: gemeinsame Zeichenfläche für „Server &amp; Container“ und „Chatbots bauen“. Zeichnet dieselben Bausteine wie SVG und PDF.
/// Kasten ziehen = verschieben (eine Änderung je Zug), leere Fläche ziehen = Ausschnitt, Mausrad = Zoom, Klick = wählen; im Verbinden-Modus wählt der Klick das Ziel.
/// Tasten: N und P wählen den nächsten oder vorigen Kasten, Pfeile schieben ihn um 10, Entf löscht, + − 0 zoomen, Esc beendet das Verbinden, Enter bestätigt das Ziel.</summary>
public sealed class PlanFlaeche(Scene szene) : Control
{
    Scene _szene = szene;
    public string? Gewaehlt { get; set; }
    /// <summary>Verbinden-Modus: Kasten, von dem die Verbindung ausgeht.</summary>
    public string? VerbindenVon { get; set; }
    /// <summary>Ansicht (Zoom, Verschiebung); null = einpassen.</summary>
    public (double Zoom, double X, double Y)? Ansicht { get; set; }
    public Action<(double, double, double)?>? AnsichtNeu { get; set; }
    public Action<string?>? Geklickt { get; set; }
    public Action<string, double, double>? Verschoben { get; set; }
    public Action? Loeschen { get; set; }
    public Action? Abbrechen { get; set; }
    string? _zug, _ziel; bool _aktiv; Point _start, _maus; (double Z, double X, double Y) _v0; Vector _versatz;

    protected override Size MeasureOverride(Size a) => new(double.IsInfinity(a.Width) ? 900 : a.Width, double.IsInfinity(a.Height) ? 480 : a.Height);
    double Schirm => TopLevel.GetTopLevel(this) is { } t && this.TransformToVisual(t) is { M11: > 0.1 } m ? m.M11 : 1;
    double Passt => Math.Min(Math.Max(100, Bounds.Width) / _szene.Width, Math.Max(100, Bounds.Height) / _szene.Height);
    /// <summary>Kleinste Schrift auf dem Plan ist 12; die Startansicht bleibt lesbar, statt alles zu zeigen.</summary>
    double Lesbar => 1 / Schirm;
    public bool ZuGross => Ansicht is null && Passt < Lesbar - 0.001;
    public (double Zoom, double X, double Y) Jetzt { get { if (Ansicht is { } v) return v; var z = Math.Clamp(Passt, Lesbar, Math.Max(1.25, Lesbar)); double x = Math.Max(0, (Bounds.Width - _szene.Width * z) / 2), y = Math.Max(0, (Bounds.Height - _szene.Height * z) / 2); if (Gewaehlt is { } g && _szene.Hits.TryGetValue(g, out var h)) { if ((h.X + h.W) * z + x > Bounds.Width) x = Bounds.Width - (h.X + h.W) * z - 20; if ((h.Y + h.H) * z + y > Bounds.Height) y = Bounds.Height - (h.Y + h.H) * z - 20; } return (z, x, y); } }
    public Point AufSchirm(double x, double y) { var (z, ox, oy) = Jetzt; return new(x * z + ox, y * z + oy); }
    string? Treffer(Point p) { var (z, ox, oy) = Jetzt; double x = (p.X - ox) / z, y = (p.Y - oy) / z; return _szene.Hits.Where(h => x >= h.Value.X && x <= h.Value.X + h.Value.W && y >= h.Value.Y && y <= h.Value.Y + h.Value.H).Select(h => h.Key).LastOrDefault(); }
    void Setzen((double, double, double)? v) { Ansicht = v; InvalidateVisual(); AnsichtNeu?.Invoke(v); }
    public void Zoom(double f, Point? um = null) { var (z, x, y) = Jetzt; var c = um ?? new Point(Bounds.Width / 2, Bounds.Height / 2); var n = Math.Clamp(z * f, Math.Min(0.2, z), 3); Setzen((n, c.X - (c.X - x) * n / z, c.Y - (c.Y - y) * n / z)); }
    /// <summary>Alles zeigen, bei großen Plänen auch kleiner als die lesbare Startansicht.</summary>
    public void Einpassen() { Setzen(null); if (!ZuGross) return; var z = Math.Max(0.05, Passt); Setzen((z, Math.Max(0, (Bounds.Width - _szene.Width * z) / 2), Math.Max(0, (Bounds.Height - _szene.Height * z) / 2))); }
    static (double, double) Platz(double x, double y) => (Math.Clamp(Math.Round(x / 10) * 10, 0, 7900), Math.Clamp(Math.Round(y / 10) * 10, 0, 7900));

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e) { base.OnPointerWheelChanged(e); if (e.KeyModifiers is KeyModifiers.None && !IsFocused) return; /* sonst bliebe die Seite beim Scrollen hängen */ Zoom(e.Delta.Y > 0 ? 1.15 : 1 / 1.15, e.GetPosition(this)); e.Handled = true; }
    protected override void OnPointerPressed(PointerPressedEventArgs e) { base.OnPointerPressed(e); Focus(); if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return; _start = e.GetPosition(this); _v0 = Jetzt; _zug = Treffer(_start); _aktiv = true; _versatz = default; e.Pointer.Capture(this); e.Handled = true; }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e); _maus = e.GetPosition(this); if (!_aktiv) { if (VerbindenVon is not null) InvalidateVisual(); return; } var d = _maus - _start; if (Math.Abs(d.X) + Math.Abs(d.Y) < 4) return;
        if (_zug is not null && VerbindenVon is null) { Ansicht ??= _v0; _versatz = d / _v0.Z; } else Ansicht = (_v0.Z, _v0.X + d.X, _v0.Y + d.Y); InvalidateVisual();
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); e.Pointer.Capture(null); if (!_aktiv) return; _aktiv = false; var d = e.GetPosition(this) - _start; _versatz = default; if (Math.Abs(d.X) + Math.Abs(d.Y) < 4) { Geklickt?.Invoke(_zug); return; }
        AnsichtNeu?.Invoke(Ansicht); if (_zug is { } id && VerbindenVon is null && _szene.Hits.TryGetValue(id, out var h)) { var (x, y) = Platz(h.X + d.X / _v0.Z, h.Y + d.Y / _v0.Z); if (x != h.X || y != h.Y) Verschoben?.Invoke(id, x, y); else InvalidateVisual(); }
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); var da = Gewaehlt is { } g && _szene.Hits.ContainsKey(g); void Schieben(double dx, double dy) { if (!da) return; var h = _szene.Hits[Gewaehlt!]; var (x, y) = Platz(h.X + dx, h.Y + dy); Verschoben?.Invoke(Gewaehlt!, x, y); }
        switch (e.Key)
        {
            case Key.Left when e.KeyModifiers == KeyModifiers.None: Schieben(-10, 0); break; case Key.Right when e.KeyModifiers == KeyModifiers.None: Schieben(10, 0); break; case Key.Up when e.KeyModifiers == KeyModifiers.None: Schieben(0, -10); break; case Key.Down when e.KeyModifiers == KeyModifiers.None: Schieben(0, 10); break;
            case Key.Delete when da: Loeschen?.Invoke(); break; case Key.Escape when VerbindenVon is not null: Abbrechen?.Invoke(); break; case Key.Enter when VerbindenVon is not null && _ziel is not null: Geklickt?.Invoke(_ziel); break; case Key.Add or Key.OemPlus: Zoom(1.2); break; case Key.Subtract or Key.OemMinus: Zoom(1 / 1.2); break; case Key.D0 or Key.NumPad0: Einpassen(); break;
            case Key.N or Key.P when _szene.Hits.Count > 0 && e.KeyModifiers == KeyModifiers.None: { var l = _szene.Hits.Keys.ToList(); var i = l.IndexOf((VerbindenVon is null ? Gewaehlt : _ziel ?? Gewaehlt) ?? ""); var n = l[(i + (e.Key == Key.N ? 1 : l.Count - (i < 0 ? 0 : 1))) % l.Count]; if (VerbindenVon is null) Geklickt?.Invoke(n); else { _ziel = n; InvalidateVisual(); } break; }
            default: return;
        }
        e.Handled = true;
    }

    static readonly IBrush Grund = new ImmutableSolidColorBrush(Color.Parse("#101014")), Punkt = new ImmutableSolidColorBrush(Color.Parse("#26292E")), Gold = new ImmutableSolidColorBrush(Color.Parse("#D4A017"));
    static IBrush F(string hex) => new ImmutableSolidColorBrush(Color.Parse(hex));
    public override void Render(DrawingContext g)
    {
        g.FillRectangle(Grund, new Rect(Bounds.Size)); var (z, ox, oy) = Jetzt; var schritt = 40 * z; if (schritt >= 14) for (var x = (ox % schritt + schritt) % schritt; x < Bounds.Width; x += schritt) for (var y = (oy % schritt + schritt) % schritt; y < Bounds.Height; y += schritt) g.FillRectangle(Punkt, new Rect(x, y, 2, 2));
        using (g.PushTransform(Matrix.CreateScale(z, z) * Matrix.CreateTranslation(ox, oy)))
            foreach (var p in _szene.Prims) switch (p)
                {
                    case PLine l: g.DrawLine(new Pen(F(l.Color), l.Width, l.Dashed ? new DashStyle([4, 3], 0) : null), new(l.X1, l.Y1), new(l.X2, l.Y2)); break;
                    case PRect r: { var an = r.ItemId is not null && (r.ItemId == Gewaehlt || r.ItemId == VerbindenVon || r.ItemId == _ziel); g.DrawRectangle(F(r.Fill), new Pen(an ? Gold : F(r.Stroke ?? r.Fill), an ? 2.4 : 1.2), new Rect(r.X, r.Y, r.W, r.H), r.Radius, r.Radius); break; }
                    case PText t: { var ft = new FormattedText(t.Text, CultureInfo.GetCultureInfo("de-DE"), FlowDirection.LeftToRight, new Typeface("Inter", FontStyle.Normal, t.Bold ? FontWeight.SemiBold : FontWeight.Normal), t.Size, F(t.Color)); g.DrawText(ft, new(t.Anchor > 0 ? t.X - ft.Width : t.Anchor == 0 ? t.X - ft.Width / 2 : t.X, t.Y - ft.Baseline)); break; }
                }
        if (_zug is { } id && _versatz != default && _szene.Hits.TryGetValue(id, out var h)) g.DrawRectangle(null, new Pen(Gold, 2, new DashStyle([4, 3], 0)), new Rect(AufSchirm(h.X + _versatz.X, h.Y + _versatz.Y), new Size(h.W * z, h.H * z)), 8, 8);
        if (VerbindenVon is { } von && _szene.Hits.TryGetValue(von, out var q) && _maus != default) g.DrawLine(new Pen(Gold, 1.5, new DashStyle([4, 3], 0)), AufSchirm(q.X + q.W / 2, q.Y + q.H / 2), _maus);
    }
}
