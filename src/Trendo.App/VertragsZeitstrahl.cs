using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace Trendo.App;

/// <summary>T-0829e: Zeitstrahl der Verträge – eine Zeile je Vertrag, Balken bis zum nächsten Vertragsende, Raute am letzten Kündigungstag, Linie für heute.
/// Klick oder Pfeiltasten wählen den Vertrag.</summary>
public sealed class VertragsZeitstrahl : Control
{
    public sealed record Zeile(string Id, string Name, DateTime? Von, DateTime? Ende, DateTime? Bis, bool LaeuftWeiter, string Ampel, string Text);

    public IReadOnlyList<Zeile> Zeilen { get; init; } = [];
    /// <summary>Erster gezeigter Tag (Monatserster) und Anzahl der Monate.</summary>
    public DateTime Von { get; init; }
    public int Monate { get; init; } = 13;
    public DateTime Heute { get; init; }
    public string Auswahl { get; init; } = "";
    public Action<string>? Gewaehlt { get; init; }
    public Func<string, IBrush> Farbe { get; init; } = _ => Brushes.Gray;
    public IBrush Schrift { get; init; } = Brushes.White;
    public IBrush Leise { get; init; } = Brushes.Gray;
    public IBrush Linie { get; init; } = Brushes.DimGray;
    public IBrush Akzent { get; init; } = Brushes.Gold;
    const double Kopf = 26, Hoehe = 30;
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public VertragsZeitstrahl() { Focusable = true; ClipToBounds = true; Cursor = new Cursor(StandardCursorType.Hand); }

    double Namen => Math.Clamp(Bounds.Width * 0.24, 84, 170);
    DateTime Ende => Von.AddMonths(Monate);
    double X(DateTime t) => Namen + (Bounds.Width - Namen - 6) * Math.Clamp((t - Von).TotalDays / (Ende - Von).TotalDays, 0, 1);
    /// <summary>Tests: Stelle eines Tages in der Zeile eines Vertrags.</summary>
    public Point Stelle(string id, DateTime t) => new(X(t), Kopf + (Index(id) + 0.5) * Hoehe);
    int Index(string id) { for (var i = 0; i < Zeilen.Count; i++) if (Zeilen[i].Id == id) return i; return -1; }

    protected override Size MeasureOverride(Size a) => new(double.IsInfinity(a.Width) ? 640 : a.Width, Kopf + Zeilen.Count * Hoehe + 4);

    FormattedText Schreib(string s, double size, IBrush b, double breit, FontWeight w = FontWeight.Normal) =>
        new((s.Length > 80 ? s[..80] : s).Replace('\n', ' '), De, FlowDirection.LeftToRight, new Typeface(Avalonia.Controls.Documents.TextElement.GetFontFamily(this), FontStyle.Normal, w), size, b) { MaxTextWidth = Math.Max(10, breit), MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis };

    public override void Render(DrawingContext c)
    {
        c.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        var fein = new Pen(Linie, 1); var jeder = (Bounds.Width - Namen) / Monate < 34 ? 2 : 1;
        for (var m = 0; m < Monate; m++)
        {
            var t = Von.AddMonths(m); var x = Math.Round(X(t)) + 0.5; var neu = t.Month == 1;
            c.DrawLine(fein, new Point(x, Kopf - 4), new Point(x, Bounds.Height));
            if (neu || m % jeder == 0 && t.Month - 1 >= jeder && 13 - t.Month >= jeder) // neben der Jahreszahl bleibt Platz
                c.DrawText(Schreib(t.ToString(neu ? "yyyy" : "MMM", De).TrimEnd('.'), 10.5, neu ? Schrift : Leise, 60, neu ? FontWeight.SemiBold : FontWeight.Normal), new Point(x + 3, 4));
        }
        for (var i = 0; i < Zeilen.Count; i++)
        {
            var z = Zeilen[i]; var y = Kopf + i * Hoehe; var f = Farbe(z.Ampel);
            if (z.Id == Auswahl) using (c.PushOpacity(0.16)) c.DrawRectangle(Akzent, null, new Rect(0, y + 1, Bounds.Width, Hoehe - 2), 6, 6);
            var n = Schreib(z.Name.Length > 0 ? z.Name : "Ohne Namen", 12, Schrift, Namen - 14, z.Id == Auswahl ? FontWeight.SemiBold : FontWeight.Normal); c.DrawText(n, new Point(6, y + (Hoehe - n.Height) / 2));
            if (z.Von is { } von && z.Ende is { } ende)
            {
                double a = X(von), b = X(ende.AddDays(1));
                if (z.LaeuftWeiter && b < X(Ende)) using (c.PushOpacity(0.22)) c.DrawRectangle(f, null, new Rect(b, y + 11, X(Ende) - b, 8), 2, 2);
                if (b > a) using (c.PushOpacity(0.55)) c.DrawRectangle(f, null, new Rect(a, y + 9, b - a, 12), 4, 4);
                if (ende >= Von && ende < Ende) c.DrawLine(new Pen(f, 2), new Point(b, y + 6), new Point(b, y + 24));
            }
            if (z.Bis is { } bis && bis >= Von && bis < Ende)
            {
                var p = new Point(X(bis), y + Hoehe / 2); var g = new StreamGeometry();
                using (var k = g.Open()) { k.BeginFigure(p + new Vector(0, -7), true); k.LineTo(p + new Vector(7, 0)); k.LineTo(p + new Vector(0, 7)); k.LineTo(p + new Vector(-7, 0)); k.EndFigure(true); }
                c.DrawGeometry(f, new Pen(Schrift, 1.4), g);
            }
        }
        if (Heute >= Von && Heute < Ende) { var x = Math.Round(X(Heute)) + 0.5; c.DrawLine(new Pen(Akzent, 1.6, new DashStyle([3, 3], 0)), new Point(x, Kopf - 6), new Point(x, Bounds.Height)); }
        if (IsFocused) c.DrawRectangle(null, new Pen(Akzent, 1.5), new Rect(Bounds.Size).Deflate(1), 4, 4);
    }

    Zeile? Bei(Point p) { var i = (int)Math.Floor((p.Y - Kopf) / Hoehe); return i >= 0 && i < Zeilen.Count ? Zeilen[i] : null; }
    protected override void OnPointerMoved(PointerEventArgs e) { base.OnPointerMoved(e); ToolTip.SetTip(this, Bei(e.GetPosition(this)) is { } z ? $"{z.Name}: {z.Text}" : null); }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); var p = e.GetPosition(this);
        if (e.InitialPressMouseButton == MouseButton.Left && new Rect(Bounds.Size).Contains(p) && Bei(p) is { } z) { e.Handled = true; Gewaehlt?.Invoke(z.Id); }
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); if (e.Key is not (Key.Up or Key.Down) || Zeilen.Count == 0) return;
        e.Handled = true; var i = Math.Clamp(Index(Auswahl) + (e.Key == Key.Down ? 1 : -1), 0, Zeilen.Count - 1); if (Zeilen[i].Id != Auswahl) Gewaehlt?.Invoke(Zeilen[i].Id);
    }
    protected override void OnGotFocus(FocusChangedEventArgs e) { base.OnGotFocus(e); InvalidateVisual(); }
    protected override void OnLostFocus(FocusChangedEventArgs e) { base.OnLostFocus(e); InvalidateVisual(); }
}
