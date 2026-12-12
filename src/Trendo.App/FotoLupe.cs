using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Trendo.App;

/// <summary>T-0828b: Lupe der Fotobibliothek – ein Foto groß, eingepasst oder vergrößert. Mausrad zoomt auf den Zeiger, Ziehen verschiebt,
/// Doppelklick wechselt zwischen Einpassen und 100 %.</summary>
public sealed class FotoLupe : Control, IWorkSurface
{
    public string WorkSurfaceKind => "Foto-Lupe mit Zoom";
    public const double MaxZoom = 8;
    Bitmap? _bmp; double _zoom; Vector _pan; Point? _drag; double _scaleToFull = 1;
    public IBrush Hint { get; init; } = Brushes.Gray;
    public string Message { get; private set; } = "";
    public bool HasImage => _bmp is not null;
    public event Action? ZoomChanged;

    public FotoLupe() { ClipToBounds = true; Focusable = false; }

    /// <summary>Bild zeigen. <paramref name="fullWidth"/> ist die Breite der Originaldatei – darauf bezieht sich „100 %“, auch wenn vorerst nur die Vorschau da ist.</summary>
    public void Set(Bitmap? b, int fullWidth, string message = "", bool keepView = false)
    {
        _bmp = b; Message = message; _scaleToFull = b is null || fullWidth <= 0 ? 1 : fullWidth / (double)b.PixelSize.Width;
        if (!keepView) { _zoom = 0; _pan = default; }
        InvalidateVisual(); ZoomChanged?.Invoke();
    }

    double Dpi => TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
    Size FullSize => _bmp is null ? default : new(_bmp.PixelSize.Width * _scaleToFull / Dpi, _bmp.PixelSize.Height * _scaleToFull / Dpi);
    double Fit => _bmp is null || Bounds.Width < 2 ? 1 : Math.Min(1, Math.Min(Bounds.Width / FullSize.Width, Bounds.Height / FullSize.Height));
    /// <summary>Eingepasst (folgt der Fenstergröße)?</summary>
    public bool IsFit => _zoom == 0;
    /// <summary>1 = ein Bildpunkt des Fotos je Bildpunkt des Bildschirms.</summary>
    public double Zoom => IsFit ? Fit : _zoom;

    public void ToFit() { _zoom = 0; _pan = default; InvalidateVisual(); ZoomChanged?.Invoke(); }
    public void ZoomBy(double factor, Point? at = null) => ZoomTo(Zoom * factor, at);
    public void ZoomTo(double z, Point? at = null)
    {
        if (_bmp is null) return;
        var old = Zoom; z = Math.Clamp(z, Math.Min(Fit, 0.02), MaxZoom);
        if (z <= Fit * 1.001 && z < old) { ToFit(); return; }
        var c = new Point(Bounds.Width / 2, Bounds.Height / 2); var v = (at ?? c) - c; // der Punkt unter dem Zeiger bleibt stehen
        _pan = v - (v - _pan) * (z / old); _zoom = z; ClampPan(); InvalidateVisual(); ZoomChanged?.Invoke();
    }
    public void Toggle100(Point? at = null) { if (IsFit || Math.Abs(Zoom - 1) > 0.01) ZoomTo(1, at); else ToFit(); }

    void ClampPan()
    {
        double mx = Math.Max(0, (FullSize.Width * Zoom - Bounds.Width) / 2), my = Math.Max(0, (FullSize.Height * Zoom - Bounds.Height) / 2);
        _pan = new(Math.Clamp(_pan.X, -mx, mx), Math.Clamp(_pan.Y, -my, my));
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e) { base.OnSizeChanged(e); ClampPan(); InvalidateVisual(); if (IsFit) ZoomChanged?.Invoke(); }
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e) { base.OnPointerWheelChanged(e); ZoomBy(e.Delta.Y > 0 ? 1.25 : 0.8, e.GetPosition(this)); e.Handled = true; }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e); if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (e.ClickCount == 2) { Toggle100(e.GetPosition(this)); _drag = null; return; }
        _drag = e.GetPosition(this); e.Pointer.Capture(this);
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e); if (_drag is not { } d || IsFit) return;
        var p = e.GetPosition(this); _pan += p - d; _drag = p; ClampPan(); InvalidateVisual();
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e) { base.OnPointerReleased(e); _drag = null; e.Pointer.Capture(null); }

    public override void Render(DrawingContext ctx)
    {
        ctx.FillRectangle(new SolidColorBrush(Color.Parse("#FF0C0C0C")), new Rect(Bounds.Size));
        if (_bmp is null)
        {
            var t = new FormattedText(Message, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Inter"), 14, Hint) { MaxTextWidth = Math.Max(50, Bounds.Width - 40), TextAlignment = TextAlignment.Center };
            ctx.DrawText(t, new Point(20, (Bounds.Height - t.Height) / 2)); return;
        }
        var z = Zoom; double w = FullSize.Width * z, h = FullSize.Height * z;
        var r = new Rect((Bounds.Width - w) / 2 + _pan.X, (Bounds.Height - h) / 2 + _pan.Y, w, h);
        using (ctx.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = z >= 3 ? BitmapInterpolationMode.None : BitmapInterpolationMode.HighQuality }))
            ctx.DrawImage(_bmp, new Rect(0, 0, _bmp.Size.Width, _bmp.Size.Height), r);
    }
}
