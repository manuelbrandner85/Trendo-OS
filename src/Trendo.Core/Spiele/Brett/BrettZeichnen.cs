using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using PdfSharp.Drawing;
using Trendo.Core.Media;

namespace Trendo.Core.Spiele.Brett;

public abstract record BrettForm;
/// <summary>Geschlossene Ringe in mm, gefüllt nach gerade/ungerade. Leere Farbe = keine.</summary>
public sealed record BrettFlaeche(IReadOnlyList<IReadOnlyList<(double X, double Y)>> Ringe, string Fuell, string Strich = "", double Staerke = 0) : BrettForm;
public sealed record BrettLinie(double X1, double Y1, double X2, double Y2, string Farbe, double Staerke, bool Gestrichelt = false) : BrettForm;
/// <summary>Eine Zeile Text. X ist links oder die Mitte, Y die Grundlinie.</summary>
public sealed record BrettText(string Text, double X, double Y, double Pt, string Farbe, bool Fett, bool Mitte) : BrettForm;
/// <summary>Teilzeichnung: um (X, Y) verschoben, auf Wunsch im eigenen Rahmen B × H um 180° gedreht und auf ein Rechteck beschnitten.</summary>
public sealed record BrettGruppe(double X, double Y, double B, double H, bool Kopf, (double X, double Y, double B, double H)? Schnitt, IReadOnlyList<BrettForm> Formen) : BrettForm;
public sealed class BrettBild { public double B { get; init; } public double H { get; init; } public List<BrettForm> Formen { get; } = []; public List<string> Warnungen { get; } = []; }

/// <summary>T-0824c: eine Zeichenbeschreibung in Millimetern für Bildschirm und PDF, damit beide dasselbe zeigen.</summary>
public static class BrettZeichnen
{
    public const double PtMm = 25.4 / 72;
    const string Tinte = "#1F2937";

    /// <summary>Eigene Symbole im Feld 100 × 100 (selbst gezeichnet).</summary>
    public static readonly (string Id, string Name, string Pfad)[] Symbole =
    [
        ("stern", "Stern", Strahlen(5, 50, 20)), ("sonne", "Sonne", Strahlen(12, 50, 34)), ("herz", "Herz", "M50 92 C-6 54 4 10 30 10 C42 10 50 22 50 30 C50 22 58 10 70 10 C96 10 106 54 50 92 Z"),
        ("blatt", "Blatt", "M12 88 C4 34 40 8 92 8 C94 60 66 96 22 82 L12 94 Z M22 78 C40 54 56 40 76 24 C52 36 34 52 18 74 Z"), ("tropfen", "Tropfen", "M50 4 C58 28 82 46 82 66 A32 32 0 0 1 18 66 C18 46 42 28 50 4 Z"),
        ("blitz", "Blitz", "M58 2 L18 56 L46 56 L36 98 L82 38 L52 38 Z"), ("muenze", "Münze", "M50 4 A46 46 0 1 1 49.9 4 Z M50 16 A34 34 0 1 0 50.1 16 Z M50 28 L68 50 L50 72 L32 50 Z"), ("mond", "Mond", "M66 6 A46 46 0 1 0 94 70 A38 38 0 1 1 66 6 Z"),
        ("schild", "Schild", "M50 4 L90 16 L90 46 C90 72 70 88 50 96 C30 88 10 72 10 46 L10 16 Z"), ("krone", "Krone", "M8 24 L30 50 L50 12 L70 50 L92 24 L84 86 L16 86 Z"), ("schluessel", "Schlüssel", "M28 26 A24 24 0 1 1 27.9 26 Z M28 40 A10 10 0 1 0 28.1 40 Z M50 44 L96 44 L96 70 L84 70 L84 56 L74 56 L74 66 L64 66 L64 56 L50 56 Z"),
        ("figur", "Figur", "M50 4 A19 19 0 0 1 61 38 C62 56 74 70 80 88 L80 96 L20 96 L20 88 C26 70 38 56 39 38 A19 19 0 0 1 50 4 Z"), ("pfeil", "Pfeil", "M4 36 L54 36 L54 12 L96 50 L54 88 L54 64 L4 64 Z"), ("kreuz", "Kreuz", "M20 6 L50 36 L80 6 L94 20 L64 50 L94 80 L80 94 L50 64 L20 94 L6 80 L36 50 L6 20 Z"), ("haken", "Haken", "M6 54 L20 40 L40 60 L80 14 L94 28 L40 88 Z"),
    ];
    static string Strahlen(int n, double a, double i) => "M" + string.Join(" L", Enumerable.Range(0, 2 * n).Select(k => { var r = k % 2 == 0 ? a : i; var w = Math.PI * (k / (double)n - 0.5); return FormattableString.Invariant($"{50 + r * Math.Cos(w):0.##} {50 + r * Math.Sin(w):0.##}"); })) + " Z";

    static readonly Dictionary<string, IReadOnlyList<IReadOnlyList<(double X, double Y)>>> Ringe = Symbole.ToDictionary(s => s.Id, s => Pfad(s.Pfad));
    static IReadOnlyList<IReadOnlyList<(double X, double Y)>> Pfad(string p) => [.. ImageVector.ParseSubpaths(p, 16).Where(s => s.Points.Count >= 3).Select(s => (IReadOnlyList<(double X, double Y)>)s.Points)];

    /// <summary>SVG-Datei als Symbol: nur Flächen aus path, polygon, rect, circle und ellipse, in das Feld 100 × 100 eingepasst. Ohne DTD, Skript, Verweise und Verschiebungen.</summary>
    public static BrettSymbol SvgLesen(string svg, string name)
    {
        if (svg.Length > 500_000) throw new InvalidOperationException("Die SVG-Datei ist zu groß, höchstens 500 KB."); XDocument x;
        try { using var r = XmlReader.Create(new StringReader(svg), new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 500_000 }); var tiefe = 0; while (r.Read()) tiefe = Math.Max(tiefe, r.Depth); if (tiefe > 40) throw new InvalidOperationException("Die SVG-Datei ist zu tief verschachtelt."); using var q = XmlReader.Create(new StringReader(svg), new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }); x = XDocument.Load(q); }
        catch (XmlException e) { throw new InvalidOperationException("Das ist keine lesbare SVG-Datei.", e); }
        if (x.Root?.Name.LocalName != "svg") throw new InvalidOperationException("Das ist keine SVG-Datei."); if (x.Descendants().Any(e => e.Attribute("transform") is not null)) throw new InvalidOperationException("Dieses SVG enthält Verschiebungen. Wandle sie im Zeichenprogramm in Pfade um und speichere neu.");
        static double D(XElement e, string a) => double.TryParse(e.Attribute(a)?.Value.Replace("px", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v) ? v : 0; var l = new List<IReadOnlyList<(double X, double Y)>>();
        foreach (var e in x.Descendants().Where(e => !e.Ancestors().Any(a => a.Name.LocalName is "defs" or "clipPath" or "mask" or "symbol")))
            try
            {
                switch (e.Name.LocalName)
                {
                    case "path": l.AddRange(Pfad(e.Attribute("d")?.Value ?? "")); break;
                    case "polygon": l.AddRange(Pfad("M" + e.Attribute("points")?.Value + " Z")); break;
                    case "rect": var (a, b, w, h) = (D(e, "x"), D(e, "y"), D(e, "width"), D(e, "height")); if (w > 0 && h > 0) l.Add([(a, b), (a + w, b), (a + w, b + h), (a, b + h)]); break;
                    case "circle": case "ellipse": var rx = D(e, e.Name.LocalName == "circle" ? "r" : "rx"); var ry = e.Name.LocalName == "circle" ? rx : D(e, "ry"); if (rx > 0 && ry > 0) l.Add(Kreis(D(e, "cx"), D(e, "cy"), rx, ry)); break;
                }
                if (l.Sum(r => r.Count) > 4000) throw new InvalidOperationException("Das Symbol hat zu viele Punkte. Vereinfache es im Zeichenprogramm.");
            }
            catch (FormatException f) { throw new InvalidOperationException("Ein Pfad im SVG ist unvollständig.", f); }
        var p = l.SelectMany(r => r).ToList(); if (p.Count == 0) throw new InvalidOperationException("In der SVG-Datei ist keine Fläche. Wandle Linien und Text in Pfade um."); if (p.Any(q => !double.IsFinite(q.X) || !double.IsFinite(q.Y) || Math.Abs(q.X) > 1e6 || Math.Abs(q.Y) > 1e6)) throw new InvalidOperationException("Das SVG enthält unmögliche Maße.");
        var (x0, x1, y0, y1) = (p.Min(q => q.X), p.Max(q => q.X), p.Min(q => q.Y), p.Max(q => q.Y)); var f2 = 100 / Math.Max(Math.Max(x1 - x0, y1 - y0), 1e-6); var (ox, oy) = (50 - (x0 + x1) / 2 * f2, 50 - (y0 + y1) / 2 * f2);
        var pfad = string.Join(" ", l.Select(r => "M" + string.Join(" L", r.Select(q => FormattableString.Invariant($"{q.X * f2 + ox:0.#} {q.Y * f2 + oy:0.#}"))) + " Z")); if (pfad.Length > 20000) throw new InvalidOperationException("Das Symbol hat zu viele Punkte. Vereinfache es im Zeichenprogramm."); return new() { Name = name.Length > 40 ? name[..40] : name, Pfad = pfad };
    }

    /// <summary>Ringe eines Symbols nach Kennung oder Name, null wenn unbekannt.</summary>
    public static IReadOnlyList<IReadOnlyList<(double X, double Y)>>? Symbol(BrettBuch b, string name)
    {
        name = name.Trim(); if (b.Symbole.FirstOrDefault(y => y.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } e) return Pfad(e.Pfad); var s = Symbole.FirstOrDefault(y => y.Id.Equals(name, StringComparison.OrdinalIgnoreCase) || y.Name.Equals(name, StringComparison.OrdinalIgnoreCase)); return s.Id is null ? null : Ringe[s.Id];
    }

    static IReadOnlyList<(double X, double Y)> Kreis(double x, double y, double rx, double ry, int n = 96) => [.. Enumerable.Range(0, n).Select(i => (x + rx * Math.Cos(2 * Math.PI * i / n), y + ry * Math.Sin(2 * Math.PI * i / n)))];
    public static IReadOnlyList<(double X, double Y)> Rechteck(double x, double y, double b, double h, double r = 0)
    {
        if (r <= 0) return [(x, y), (x + b, y), (x + b, y + h), (x, y + h)]; var l = new List<(double, double)>(); foreach (var (cx, cy, w) in new[] { (x + b - r, y + r, -90), (x + b - r, y + h - r, 0), (x + r, y + h - r, 90), (x + r, y + r, 180) }) for (var i = 0; i <= 8; i++) { var a = (w + i * 11.25) * Math.PI / 180; l.Add((cx + r * Math.Cos(a), cy + r * Math.Sin(a))); } return l;
    }
    static IReadOnlyList<(double X, double Y)> Hex(double x, double y, double b, double h) => [(x + b / 2, y), (x + b, y + h / 4), (x + b, y + h * 3 / 4), (x + b / 2, y + h), (x, y + h * 3 / 4), (x, y + h / 4)];
    /// <summary>Schnittkante eines Teils, um den Beschnitt erweitert.</summary>
    public static IReadOnlyList<(double X, double Y)> Umriss(BrettSerie s, double be = 0, bool ecken = false) => s.Form switch { "rund" => Kreis(s.B / 2, s.H / 2, s.B / 2 + be, s.H / 2 + be), "hex" => Hex(-be, -be * 2 / Math.Sqrt(3), s.B + 2 * be, s.H + 4 * be / Math.Sqrt(3)), _ => Rechteck(-be, -be, s.B + 2 * be, s.H + 2 * be, ecken ? s.Ecke : 0) };

    // ---------------- Text ----------------

    static readonly Lock Sperre = new(); static XGraphics? _mess;
    public static double Breite(string t, double pt, bool fett) { lock (Sperre) { if (_mess is null) { Sys.PdfTools.EnsureFonts(); _mess = XGraphics.CreateMeasureContext(new XSize(2000, 2000), XGraphicsUnit.Point, XPageDirection.Downwards); } return _mess.MeasureString(t, Business.BizPdf.F(pt, fett)).Width * PtMm; } }
    public static List<string> Umbruch(string text, double breite, double pt, bool fett)
    {
        var l = new List<string>();
        foreach (var abs in text.ReplaceLineEndings("\n").Split('\n'))
        {
            var z = ""; foreach (var wort in abs.Split(' ', StringSplitOptions.RemoveEmptyEntries)) { var w = wort; if (z.Length > 0 && Breite(z + " " + w, pt, fett) <= breite) { z += " " + w; continue; } if (z.Length > 0) l.Add(z); while (w.Length > 1 && Breite(w, pt, fett) > breite) { var n = w.Length - 1; while (n > 1 && Breite(w[..n], pt, fett) > breite) n--; l.Add(w[..n]); w = w[n..]; } z = w; } l.Add(z);
        }
        return l;
    }
    /// <summary>Textblock im Rechteck. Ergebnis false, wenn er nicht hineinpasst.</summary>
    static bool Block(List<BrettForm> f, string t, double x, double y, double b, double h, double pt, string farbe, bool fett, bool mitte, bool mittig = false)
    {
        var z = Umbruch(t, b, pt, fett); var zh = pt * PtMm * 1.2; var oben = mittig ? y + (h - z.Count * zh) / 2 : y; for (var i = 0; i < z.Count; i++) if (z[i].Length > 0) f.Add(new BrettText(z[i], mitte ? x + b / 2 : x, oben + i * zh + pt * PtMm * 0.95, pt, farbe, fett, mitte)); return z.Count * zh <= h + 0.3;
    }

    // ---------------- Teile und Plan ----------------

    /// <param name="be">Beschnitt in mm, um den die Grundfläche übersteht.</param>
    /// <param name="ecken">Runde Ecken zeigen (Bildschirm). Im Druck bleibt die Fläche eckig, gerundet wird beim Schneiden.</param>
    public static BrettBild Teil(BrettBuch b, BrettSerie s, int zeile, bool rueck, double be = 0, bool ecken = false)
    {
        var v = new BrettBild { B = s.B, H = s.H }; var um = Umriss(s, be, ecken); v.Formen.Add(new BrettFlaeche([um], rueck ? s.Rueckfarbe : s.Farbe)); var k = s.Karten.ElementAtOrDefault(zeile);
        void Sym(string name, double x, double y, double w, double h, string farbe) { if (name.Trim().Length == 0) return; if (Symbol(b, name) is not { } r) { v.Warnungen.Add($"Symbol „{name}“ gibt es nicht."); return; } var m = Math.Min(w, h) / 100; var (ox, oy) = (x + w / 2 - 50 * m, y + h / 2 - 50 * m); v.Formen.Add(new BrettFlaeche([.. r.Select(q => (IReadOnlyList<(double X, double Y)>)[.. q.Select(p => (ox + p.X * m, oy + p.Y * m))])], farbe)); }
        if (rueck) { var hell = Hell(s.Rueckfarbe) ? Tinte : "#F3E3B3"; var g = Math.Min(s.B, s.H) * 0.45; var text = s.Rueckseite.Length > 0; Sym(s.Ruecksymbol, (s.B - g) / 2, (s.H - g) / 2 - (text ? 4 : 0), g, g, hell); if (text && !Block(v.Formen, s.Rueckseite, 4, s.H / 2 + g / 2, s.B - 8, 12, 12, hell, true, true)) v.Warnungen.Add("Der Text der Rückseite passt nicht."); return v; }
        if (k is null) return v;
        foreach (var e in s.Elemente)
            switch (e.Art)
            {
                case "flaeche": v.Formen.Add(new BrettFlaeche([Rechteck(e.X, e.Y, e.B, e.H)], e.Farbe)); break;
                case "symbol": Sym(Brettspiel.Einsetzen(s, k, e.Inhalt), e.X, e.Y, e.B, e.H, e.Farbe); break;
                default: var t = Brettspiel.Einsetzen(s, k, e.Inhalt); if (t.Trim().Length == 0) break; if (!Block(v.Formen, t, e.X, e.Y, e.B, e.H, e.Pt, e.Farbe, e.Fett, e.Mitte)) v.Warnungen.Add($"„{(t.Length > 24 ? t[..24] + "…" : t)}“ passt nicht in sein Feld."); break;
            }
        return v;
    }
    static bool Hell(string c) => Convert.ToInt32(c[1..3], 16) * 0.299 + Convert.ToInt32(c[3..5], 16) * 0.587 + Convert.ToInt32(c[5..7], 16) * 0.114 > 140;

    public static IReadOnlyList<(double X, double Y)> FeldUmriss(BrettPlan p, BrettFeld f, double innen = 0.6)
    {
        var m = p.Mass - 2 * innen; var u = m / Math.Sqrt(3); return p.Raster switch { "hex" => [.. Enumerable.Range(0, 6).Select(i => { var w = Math.PI / 180 * (60 * i - 90); return (f.X + u * Math.Cos(w), f.Y + u * Math.Sin(w)); })], "ohne" => Kreis(f.X, f.Y, m / 2, m / 2), _ => Rechteck(f.X - m / 2, f.Y - m / 2, m, m, m * 0.08) };
    }

    public static BrettBild Plan(BrettBuch b, double be = 0)
    {
        var p = b.Plan; var v = new BrettBild { B = p.B, H = p.H }; v.Formen.Add(new BrettFlaeche([Rechteck(-be, -be, p.B + 2 * be, p.H + 2 * be)], p.Farbe)); var f = p.Felder.ToDictionary(x => x.Id); foreach (var w in p.Wege) v.Formen.Add(new BrettLinie(f[w.Von].X, f[w.Von].Y, f[w.Nach].X, f[w.Nach].Y, "#8A6A12", 1.6));
        foreach (var x in p.Felder)
        {
            v.Formen.Add(new BrettFlaeche([FeldUmriss(p, x)], x.Farbe, "#7A6A45", 0.35)); var m = p.Mass; var ink = Hell(x.Farbe) ? Tinte : "#FFFFFF"; var nr = x.Nr > 0; if (nr) v.Formen.Add(new BrettText(x.Nr.ToString(CultureInfo.InvariantCulture), x.X, x.Y - m * 0.2, Math.Clamp(m * 0.32, 5, 14), ink, false, true)); if (x.Text.Trim().Length == 0) continue;
            var (tb, th) = (m * 0.82, m * (nr ? 0.48 : 0.6)); var ty = nr ? x.Y - m * 0.14 : x.Y - th / 2; var pt = Math.Clamp(m * 0.42, 5, 24); while (pt > 5 && (Umbruch(x.Text, tb, pt, true) is var z && (z.Count * pt * PtMm * 1.2 > th || z.Count > x.Text.Split(' ').Length))) pt = Math.Max(5, pt - 0.5); if (!Block(v.Formen, x.Text, x.X - tb / 2, ty, tb, th, pt, ink, true, true, true)) v.Warnungen.Add($"„{x.Text}“ passt nicht auf das Feld.");
        }
        return v;
    }

    // ---------------- PDF ----------------

    public static XColor Farbe(string c) => XColor.FromArgb(Convert.ToInt32(c[1..3], 16), Convert.ToInt32(c[3..5], 16), Convert.ToInt32(c[5..7], 16));
    /// <summary>Formen auf eine PDF-Seite, Ursprung oben links, 1 Einheit = 1 mm.</summary>
    public static void Pdf(XGraphics g, IEnumerable<BrettForm> formen)
    {
        const double k = 1 / PtMm;
        foreach (var f in formen)
            switch (f)
            {
                case BrettFlaeche a: var path = new XGraphicsPath { FillMode = XFillMode.Alternate }; foreach (var r in a.Ringe) { path.StartFigure(); path.AddPolygon([.. r.Select(p => new XPoint(p.X * k, p.Y * k))]); path.CloseFigure(); } if (a.Fuell.Length > 0) g.DrawPath(new XSolidBrush(Farbe(a.Fuell)), path); if (a.Strich.Length > 0) g.DrawPath(new XPen(Farbe(a.Strich), a.Staerke * k), path); break;
                case BrettLinie l: g.DrawLine(new XPen(Farbe(l.Farbe), l.Staerke * k) { DashStyle = l.Gestrichelt ? XDashStyle.Dash : XDashStyle.Solid }, l.X1 * k, l.Y1 * k, l.X2 * k, l.Y2 * k); break;
                case BrettText t: g.DrawString(t.Text, Business.BizPdf.F(t.Pt, t.Fett), new XSolidBrush(Farbe(t.Farbe)), t.X * k, t.Y * k, t.Mitte ? XStringFormats.BaseLineCenter : XStringFormats.BaseLineLeft); break;
                case BrettGruppe q: var st = g.Save(); g.TranslateTransform(q.X * k, q.Y * k); if (q.Kopf) { g.TranslateTransform(q.B * k, q.H * k); g.RotateTransform(180); } if (q.Schnitt is { } c) g.IntersectClip(new XRect(c.X * k, c.Y * k, c.B * k, c.H * k)); Pdf(g, q.Formen); g.Restore(st); break;
            }
    }
}
