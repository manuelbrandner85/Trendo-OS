using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using static Trendo.Core.Wissen.TimelineKit;

namespace Trendo.App;

/// <summary>T-0823c: Zeichenfläche für „Garten planen“ und die Verlegepläne in „Renovieren &amp; Material“. Zeichnet dieselben Bausteine wie SVG und PDF; 1 Einheit = 1 cm.
/// Klick wählt, Ziehen verschiebt eine Fläche (10-cm-Raster), der goldene Griff unten rechts ändert die Größe, Ziehen auf freier Fläche verschiebt die Ansicht, Mausrad zoomt.
/// Tasten: + / − zoomen, 0 = einpassen, Pfeile schieben die gewählte Fläche um 10 cm (Umschalt: 1 cm), Entf entfernt sie.</summary>
public sealed class HausCanvas : Control
{
    public Scene Scene { get; set; } = new(600, 400, 0, 1, [], []);
    public string? Selected { get; set; }
    /// <summary>Ansicht: Faktor und Verschiebung; null = einpassen.</summary>
    public (double Zoom, double X, double Y)? View { get; set; }
    public Action<(double Zoom, double X, double Y)?>? ViewChanged { get; set; }
    public Action<string?>? Clicked { get; set; }
    /// <summary>Kennung und Verschiebung in cm.</summary>
    public Action<string, double, double>? Moved { get; set; }
    /// <summary>Kennung und Änderung von Breite und Länge in cm.</summary>
    public Action<string, double, double>? Resized { get; set; }
    public Action<string>? DeleteSelected { get; set; }

    enum Mode { None, Pan, Move, Size }
    Mode _mode; Point _down, _at; (double Z, double X, double Y) _v0; (double, double, double)? _vorher; string? _hit;
    static readonly IBrush Gold = new ImmutableSolidColorBrush(Color.Parse("#D4A017")), Grund = new ImmutableSolidColorBrush(Color.Parse("#101014"));

    public HausCanvas() { ClipToBounds = true; Focusable = true; }

    protected override Size MeasureOverride(Size a) => new(double.IsInfinity(a.Width) ? 900 : a.Width, double.IsInfinity(a.Height) ? 380 : a.Height);

    public (double Zoom, double X, double Y) Current
    {
        get
        {
            if (View is { } v) return v;
            double w = Math.Max(120, Bounds.Width), h = Math.Max(120, Bounds.Height), z = Math.Min((w - 12) / Scene.Width, (h - 12) / Scene.Height);
            return (z, (w - Scene.Width * z) / 2, (h - Scene.Height * z) / 2);
        }
    }

    public Point ToScene(Point p) { var (z, x, y) = Current; return new((p.X - x) / z, (p.Y - y) / z); }
    public Point ToScreen(Point s) { var (z, x, y) = Current; return new(s.X * z + x, s.Y * z + y); }

    /// <summary>Kleinste Fläche an der Bildschirmstelle (ein Baum auf dem Rasen bleibt wählbar).</summary>
    public string? HitAt(Point screen)
    {
        var p = ToScene(screen);
        return Scene.Hits.Where(h => p.X >= h.Value.X && p.X <= h.Value.X + h.Value.W && p.Y >= h.Value.Y && p.Y <= h.Value.Y + h.Value.H).OrderBy(h => h.Value.W * h.Value.H).Select(h => h.Key).FirstOrDefault();
    }

    bool AmGriff(Point screen)
    {
        if (Resized is null || Selected is null || !Scene.Hits.TryGetValue(Selected, out var r)) return false;
        var g = ToScreen(new(r.X + r.W, r.Y + r.H)); return Math.Abs(g.X - screen.X) <= 9 && Math.Abs(g.Y - screen.Y) <= 9;
    }

    void Set((double, double, double)? v) { View = v; InvalidateVisual(); ViewChanged?.Invoke(v); }
    public void Fit() => Set(null);
    public void Zoom(double factor, Point? at = null)
    {
        var (z, x, y) = Current; var c = at ?? new Point(Bounds.Width / 2, Bounds.Height / 2); var nz = Math.Clamp(z * factor, 0.02, 8); var k = nz / z;
        Set((nz, c.X - (c.X - x) * k, c.Y - (c.Y - y) * k));
    }

    static double Raster10(double v) => Math.Round(v / 10) * 10;
    (double X, double Y) Delta() { var z = Current.Zoom; return (Raster10((_at.X - _down.X) / z), Raster10((_at.Y - _down.Y) / z)); }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e) { base.OnPointerWheelChanged(e); Zoom(e.Delta.Y > 0 ? 1.2 : 1 / 1.2, e.GetPosition(this)); e.Handled = true; }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e); Focus(); var p = e.GetPosition(this); _down = _at = p; _v0 = Current; _vorher = View;
        var props = e.GetCurrentPoint(this).Properties; if (props.IsRightButtonPressed) { var h = HitAt(p); if (h is not null && h != Selected) Selected = h; InvalidateVisual(); return; }
        if (!props.IsLeftButtonPressed) return;
        if (AmGriff(p)) { _hit = Selected; _mode = Mode.Size; }
        else { _hit = HitAt(p); _mode = _hit is not null && Moved is not null ? Mode.Move : Mode.Pan; if (_hit is not null) Selected = _hit; }
        e.Pointer.Capture(this); e.Handled = true; InvalidateVisual();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e); var p = e.GetPosition(this);
        if (_mode == Mode.None) { Cursor = new Cursor(AmGriff(p) ? StandardCursorType.BottomRightCorner : HitAt(p) is null ? StandardCursorType.Arrow : StandardCursorType.Hand); return; }
        _at = p; if (_mode == Mode.Pan) View = (_v0.Z, _v0.X + p.X - _down.X, _v0.Y + p.Y - _down.Y); InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); e.Pointer.Capture(null); var m = _mode; _mode = Mode.None; if (m == Mode.None) return;
        _at = e.GetPosition(this); var weit = Math.Abs(_at.X - _down.X) + Math.Abs(_at.Y - _down.Y) >= 4; var (dx, dy) = Delta(); InvalidateVisual();
        if (!weit) { if (m != Mode.Size) { View = _vorher; Clicked?.Invoke(_hit); } return; }
        if (m == Mode.Pan) ViewChanged?.Invoke(View);
        else if (dx == 0 && dy == 0) Clicked?.Invoke(_hit);
        else if (m == Mode.Move) Moved?.Invoke(_hit!, dx, dy);
        else Resized?.Invoke(_hit!, dx, dy);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); var s = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 1 : 10;
        void Schieb(double x, double y) { if (Selected is { } id && Moved is { } mv) { mv(id, x, y); e.Handled = true; } }
        switch (e.Key)
        {
            case Key.Add or Key.OemPlus: Zoom(1.2); e.Handled = true; break;
            case Key.Subtract or Key.OemMinus: Zoom(1 / 1.2); e.Handled = true; break;
            case Key.D0 or Key.NumPad0: Fit(); e.Handled = true; break;
            case Key.Left: Schieb(-s, 0); break;
            case Key.Right: Schieb(s, 0); break;
            case Key.Up: Schieb(0, -s); break;
            case Key.Down: Schieb(0, s); break;
            case Key.Delete when Selected is { } id && DeleteSelected is { } del: del(id); e.Handled = true; break;
        }
    }

    public override void Render(DrawingContext g)
    {
        g.FillRectangle(Grund, new Rect(Bounds.Size)); var (z, ox, oy) = Current;
        using (g.PushTransform(Matrix.CreateScale(z, z) * Matrix.CreateTranslation(ox, oy))) FamilyTreeCanvas.Draw(g, Scene, null);
        if (Selected is null || !Scene.Hits.TryGetValue(Selected, out var r)) return;
        var (dx, dy) = _mode is Mode.Move or Mode.Size ? Delta() : (0, 0); if (_mode == Mode.Move) { r.X += dx; r.Y += dy; } else if (_mode == Mode.Size) { r.W = Math.Max(20, r.W + dx); r.H = Math.Max(20, r.H + dy); }
        var a = ToScreen(new(r.X, r.Y)); var b = ToScreen(new(r.X + r.W, r.Y + r.H)); g.DrawRectangle(null, new Pen(Gold, 2), new Rect(a, b));
        if (Resized is not null) g.FillRectangle(Gold, new Rect(b.X - 5, b.Y - 5, 10, 10));
    }
}
