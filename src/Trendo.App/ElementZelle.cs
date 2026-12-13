using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Trendo.Core.Wissen;

namespace Trendo.App;

/// <summary>T-0829c: ein Feld des Periodensystems – gezeichnet statt aus Einzelteilen gebaut, damit 118 Felder schnell da sind und beim Umfärben nur neu gezeichnet werden.
/// Steht entweder in einem Knopf (Erweitert, Profi) oder wird selbst angeklickt (<see cref="Geklickt"/>, Einfach).</summary>
public sealed class ElementZelle : Control
{
    public ElementZelle(Element e) { Element = e; AutomationProperties.SetName(this, $"{e.Name}, Ordnungszahl {e.Z}"); }

    public Element Element { get; }
    /// <summary>Wert der gewählten Eigenschaft oder der Name.</summary>
    public string Unten { get; private set; } = "";
    public Color Flaeche { get; private set; } = Colors.Gray;
    public bool Gewaehlt { get; private set; }
    /// <summary>Passt nicht zur Suche.</summary>
    public bool Blass { get; private set; }
    public IBrush Rand { get; set; } = Brushes.Gold;
    public Action? Geklickt;

    public void Setze(Color flaeche, string unten) { if (Flaeche == flaeche && Unten == unten) return; (Flaeche, Unten) = (flaeche, unten); InvalidateVisual(); }
    public void Markiere(bool gewaehlt) { if (Gewaehlt == gewaehlt) return; Gewaehlt = gewaehlt; InvalidateVisual(); }
    public void Blende(bool blass) { if (Blass == blass) return; Blass = blass; InvalidateVisual(); }

    /// <summary>Schwarz oder Weiß, je nachdem, was auf der Fläche besser zu lesen ist (immer mindestens 4,5:1).</summary>
    public static Color Schrift(Color f) => Helligkeit(f) > 0.179 ? Colors.Black : Colors.White;
    public static double Helligkeit(Color c)
    {
        static double L(byte b) { var v = b / 255.0; return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }
        return 0.2126 * L(c.R) + 0.7152 * L(c.G) + 0.0722 * L(c.B);
    }

    public override void Render(DrawingContext g)
    {
        double w = Bounds.Width, h = Bounds.Height; if (w < 4 || h < 4) return;
        var r = new Rect(1, 1, w - 2, h - 2);
        using var _ = g.PushOpacity(Blass ? 0.28 : 1);
        g.DrawRectangle(new SolidColorBrush(Flaeche), null, r, 4, 4);
        var s = new SolidColorBrush(Schrift(Flaeche)); var klein = Math.Clamp(h * 0.19, 9, 12); var gross = Math.Clamp(Math.Min(h * 0.36, w * 0.42), 12, 24);
        var nr = T(Element.Z.ToString(CultureInfo.InvariantCulture), klein, s, false); var sym = T(Element.Symbol, gross, s, true); var mitUnten = h >= 42 && Unten.Length > 0;
        g.DrawText(nr, new Point(5, 3)); g.DrawText(sym, new Point((w - sym.Width) / 2, (h - sym.Height) / 2 + (mitUnten ? 0 : 3)));
        if (mitUnten)
        {
            var u = T(Unten, Math.Min(klein, 11), s, false); var breit = Math.Min(u.Width, w - 5); u.MaxTextWidth = w - 5; u.MaxLineCount = 1; u.Trimming = TextTrimming.CharacterEllipsis;
            g.DrawText(u, new Point((w - breit) / 2, h - u.Height - 2));
        }
        if (Gewaehlt || IsFocused || IsPointerOver) g.DrawRectangle(null, new Pen(Gewaehlt || IsFocused ? Rand : s, Gewaehlt ? 3 : 1.6), r.Deflate(0.5), 4, 4);
        if (Gewaehlt) g.DrawRectangle(null, new Pen(s, 1), r.Deflate(2.5), 3, 3);
    }
    static FormattedText T(string t, double size, IBrush b, bool fett) => new(t, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI, Inter, DejaVu Sans", weight: fett ? FontWeight.SemiBold : FontWeight.Normal), size, b);

    protected override void OnPointerEntered(PointerEventArgs e) { base.OnPointerEntered(e); InvalidateVisual(); }
    protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); InvalidateVisual(); }
    protected override void OnGotFocus(FocusChangedEventArgs e) { base.OnGotFocus(e); InvalidateVisual(); }
    protected override void OnLostFocus(FocusChangedEventArgs e) { base.OnLostFocus(e); InvalidateVisual(); }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e); if (Geklickt is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        e.Handled = true; Focus(); Geklickt();
    }
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (Geklickt is not null && e.Key is Key.Enter or Key.Space) { e.Handled = true; Geklickt?.Invoke(); } }
    protected override AutomationPeer OnCreateAutomationPeer() => Geklickt is null ? new NoneAutomationPeer(this) : new Peer(this);
    sealed class Peer(ElementZelle z) : ControlAutomationPeer(z), IInvokeProvider
    {
        public void Invoke() => z.Geklickt?.Invoke();
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;
        protected override bool IsKeyboardFocusableCore() => true;
    }
}
