using System.Text;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Trendo.Core.Sys;

/// <summary>T-0829e2 (W3): auf die Seite so zeichnen, wie sie zu sehen ist – Drehung, Zuschnitt (CropBox) und verschobener Ursprung eingerechnet.</summary>
public static partial class PdfTools
{
    /// <summary>Sichtbarer Ausschnitt in Seitenkoordinaten: CropBox, begrenzt auf die MediaBox (wie jeder PDF-Betrachter).</summary>
    static (double X0, double Y0, double X1, double Y1) Ausschnitt(PdfPage p)
    {
        var m = p.MediaBoxReadOnly; double x0 = Math.Min(m.X1, m.X2), y0 = Math.Min(m.Y1, m.Y2), x1 = Math.Max(m.X1, m.X2), y1 = Math.Max(m.Y1, m.Y2);
        if (!p.HasCropBox) return (x0, y0, x1, y1);
        var c = p.CropBoxReadOnly; double a0 = Math.Max(x0, Math.Min(c.X1, c.X2)), b0 = Math.Max(y0, Math.Min(c.Y1, c.Y2)), a1 = Math.Min(x1, Math.Max(c.X1, c.X2)), b1 = Math.Min(y1, Math.Max(c.Y1, c.Y2));
        return a1 - a0 > 1 && b1 - b0 > 1 ? (a0, b0, a1, b1) : (x0, y0, x1, y1);
    }

    internal static int Drehung(PdfPage p) => ((int)Math.Round(p.Elements.GetInteger("/Rotate") / 90.0) % 4 + 4) % 4 * 90;

    /// <summary>Von der angezeigten Seite (Punkte, Ursprung links unten) in Seitenkoordinaten (Matrix wie beim PDF-Befehl cm) und die angezeigte Größe.</summary>
    internal static ((double A, double B, double C, double D, double E, double F) M, double W, double H) Lage(PdfPage p)
    {
        var (x0, y0, x1, y1) = Ausschnitt(p); double w = x1 - x0, h = y1 - y0;
        return Drehung(p) switch { 90 => ((0, 1, -1, 0, x1, y0), h, w), 180 => ((-1, 0, 0, -1, x1, y1), w, h), 270 => ((0, -1, 1, 0, x0, y1), h, w), _ => ((1, 0, 0, 1, x0, y0), w, h) };
    }

    /// <summary>Punkt der angezeigten Seite (Ursprung links unten) in Seitenkoordinaten.</summary>
    internal static (double X, double Y) Punkt(PdfPage p, double x, double y) { var m = Lage(p).M; return (m.A * x + m.C * y + m.E, m.B * x + m.D * y + m.F); }

    /// <summary>T-0829e4: Rechteck in Seitenkoordinaten (zwei Ecken) auf der angezeigten Seite, Punkte von links oben – Umkehrung von <see cref="Punkt"/>.</summary>
    internal static (double X, double YTop, double W, double H) Angezeigt(PdfPage p, double x1, double y1, double x2, double y2)
    {
        var (m, _, hoch) = Lage(p); (double X, double Y) U(double x, double y) => (m.A * (x - m.E) + m.B * (y - m.F), m.C * (x - m.E) + m.D * (y - m.F));
        var (a, b) = (U(x1, y1), U(x2, y2)); return (Math.Min(a.X, b.X), hoch - Math.Max(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
    }

    /// <summary>Zeichnen in Punkten von links oben der angezeigten Seite; <paramref name="zeichnen"/> bekommt deren Breite und Höhe.</summary>
    internal static void AufSeite(PdfPage p, Action<XGraphics, double, double> zeichnen)
    {
        var (lage, bw, bh) = Lage(p);
        // PDFsharp beachtet weder Zuschnitt noch Drehung: Seite kurz als schlichte Seite ausgeben, danach den neuen Inhalt an die sichtbare Stelle rücken
        var merken = new[] { "/MediaBox", "/CropBox", "/Rotate" }.Select(k => (k, v: p.Elements[k])).ToList();
        p.Contents.PrependContent().CreateStream("q\n"u8.ToArray()); p.Contents.AppendContent().CreateStream(Encoding.ASCII.GetBytes(FormattableString.Invariant($"\nQ q {lage.A} {lage.B} {lage.C} {lage.D} {lage.E:0.####} {lage.F:0.####} cm\n")));
        var alt = p.MediaBoxReadOnly; p.Elements.Remove("/CropBox"); p.Elements.Remove("/Rotate"); p.MediaBox = new PdfRectangle(new XPoint(0, 0), new XPoint(bw, bh));
        try { using var g = XGraphics.FromPdfPage(p, XGraphicsPdfPageOptions.Append); zeichnen(g, bw, bh); }
        finally
        {
            p.MediaBox = alt; foreach (var (k, v) in merken) if (v is null) p.Elements.Remove(k); else p.Elements[k] = v;
            p.Contents.AppendContent().CreateStream("\nQ\n"u8.ToArray());
        }
    }

    /// <summary>Faktor, mit dem ein Kasten (Breite, Höhe) unter <paramref name="grad"/> Grad gerade noch in die Fläche passt.</summary>
    static double Passt(double w, double h, double grad, double bw, double bh)
    {
        double c = Math.Abs(Math.Cos(grad * Math.PI / 180)), s = Math.Abs(Math.Sin(grad * Math.PI / 180));
        return Math.Min(bw / Math.Max(0.01, w * c + h * s), bh / Math.Max(0.01, w * s + h * c));
    }
}
