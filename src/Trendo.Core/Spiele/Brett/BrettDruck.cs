using PdfSharp.Drawing;
using PdfSharp.Pdf;
using Trendo.Core.Business;
using Trendo.Core.Cad;

namespace Trendo.Core.Spiele.Brett;

/// <summary>T-0824c: Druckbogen in Originalgröße. Schnittmarken liegen außen, die Rückseite passt zum Wenden über die gewählte Kante.</summary>
public static class BrettDruck
{
    public static readonly Dictionary<string, (string Name, double B, double H)> Papiere = new() { ["a4"] = ("A4", 210, 297), ["a3"] = ("A3", 297, 420) };
    public const double Rand = 10, MarkeAb = 1, MarkeLang = 4, KarteDick = 0.3;
    const string Schwarz = "#000000";
    /// <param name="Endformat">Beschnittenes Endformat auf der Seite (x, y, b, h) für die TrimBox.</param>
    public sealed record Seite(BrettBild Bild, (double X, double Y, double B, double H)? Endformat = null, double Beschnitt = 0);
    public sealed record Gitter(double B, double H, int Spalten, int Reihen, double X0, double Y0, double Sx, double Sy) { public int Anzahl => Spalten * Reihen; public bool Quer => B > H; }

    /// <summary>Ausrichtung mit den meisten Teilen je Blatt. Das Gitter sitzt in der Mitte, damit Vorder- und Rückseite aufeinander fallen.</summary>
    public static Gitter Raster(string papier, double b, double h, double be)
    {
        var p = Papiere[papier]; Gitter G(double w, double l) { var (sx, sy) = (b + 2 * be, h + 2 * be); var (c, r) = ((int)((w - 2 * Rand + 1e-6) / sx), (int)((l - 2 * Rand + 1e-6) / sy)); return new(w, l, c, r, (w - c * sx) / 2, (l - r * sy) / 2, sx, sy); }
        var (hoch, quer) = (G(p.B, p.H), G(p.H, p.B)); var g = quer.Anzahl > hoch.Anzahl ? quer : hoch; return g.Anzahl > 0 ? g : throw new InvalidOperationException($"{Brettspiel.Mm(b)} × {Brettspiel.Mm(h)} mm passt nicht auf {p.Name}. Nimm A3 oder ein kleineres Maß.");
    }

    /// <summary>Platz der Rückseite. Wenden um die senkrechte Achse (hochkant über die lange, quer über die kurze Kante): links und rechts vertauscht, aufrecht. Sonst oben und unten vertauscht, auf dem Kopf.</summary>
    public static (double X, double Y, bool Kopf) Rueckplatz(double seiteB, double seiteH, double x, double y, double b, double h, string duplex) => seiteB > seiteH != (duplex == "lang") ? (seiteB - x - b, y, false) : (x, seiteH - y - h, true);

    /// <summary>Bögen einer Serie, Vorder- und Rückseite abwechselnd.</summary>
    public static List<Seite> Bogen(BrettBuch b, BrettSerie s)
    {
        var o = b.Druck; var be = o.Beschnitt; var g = Raster(o.Papier, s.B, s.H, be); var st = s.Karten.SelectMany((k, i) => Enumerable.Repeat(i, k.Anzahl)).ToList(); if (st.Count == 0) throw new InvalidOperationException($"„{s.Name}“ hat keine Teile zum Drucken."); var blaetter = (st.Count + g.Anzahl - 1) / g.Anzahl; var l = new List<Seite>(); var kontur = s.Form != "rechteck"; var warn = new HashSet<string>();
        var vorn = s.Karten.Select((_, i) => BrettZeichnen.Teil(b, s, i, false, be)).ToList(); var hinten = BrettZeichnen.Teil(b, s, 0, true, be); foreach (var w in vorn.SelectMany(v => v.Warnungen).Concat(o.Rueckseiten ? hinten.Warnungen : [])) warn.Add(w);
        for (var n = 0; n < blaetter; n++)
            foreach (var rueck in o.Rueckseiten ? new[] { false, true } : [false])
            {
                var v = new BrettBild { B = g.B, H = g.H }; if (n == 0 && !rueck) v.Warnungen.AddRange(warn);
                for (var i = 0; i < g.Anzahl && n * g.Anzahl + i < st.Count; i++)
                {
                    var (x, y, kopf) = (g.X0 + i % g.Spalten * g.Sx + be, g.Y0 + i / g.Spalten * g.Sy + be, false); if (rueck) (x, y, kopf) = Rueckplatz(g.B, g.H, x, y, s.B, s.H, o.Duplex);
                    v.Formen.Add(new BrettGruppe(x, y, s.B, s.H, kopf, (-be, -be, s.B + 2 * be, s.H + 2 * be), (rueck ? hinten : vorn[st[n * g.Anzahl + i]]).Formen)); if (kontur && !rueck) v.Formen.Add(new BrettGruppe(x, y, s.B, s.H, false, null, [new BrettFlaeche([BrettZeichnen.Umriss(s)], "", "#808080", 0.1)]));
                }
                if (!rueck) { for (var c = 0; c < g.Spalten; c++) foreach (var x in new[] { g.X0 + c * g.Sx + be, g.X0 + (c + 1) * g.Sx - be }) Senkrecht(v, x, g.Y0, g.Y0 + g.Reihen * g.Sy); for (var r = 0; r < g.Reihen; r++) foreach (var y in new[] { g.Y0 + r * g.Sy + be, g.Y0 + (r + 1) * g.Sy - be }) Waagerecht(v, y, g.X0, g.X0 + g.Spalten * g.Sx); Fuss(v, $"{s.Name} · Blatt {n + 1} von {blaetter}"); }
                l.Add(new(v));
            }
        return l;
    }
    static void Senkrecht(BrettBild v, double x, double o, double u) { v.Formen.Add(new BrettLinie(x, o - MarkeAb - MarkeLang, x, o - MarkeAb, Schwarz, 0.1)); v.Formen.Add(new BrettLinie(x, u + MarkeAb, x, u + MarkeAb + MarkeLang, Schwarz, 0.1)); }
    static void Waagerecht(BrettBild v, double y, double li, double re) { v.Formen.Add(new BrettLinie(li - MarkeAb - MarkeLang, y, li - MarkeAb, y, Schwarz, 0.1)); v.Formen.Add(new BrettLinie(re + MarkeAb, y, re + MarkeAb + MarkeLang, y, Schwarz, 0.1)); }
    /// <summary>Prüflinie von genau 100 mm und Blattangabe am unteren Rand.</summary>
    static void Fuss(BrettBild v, string t) { var (x, y) = ((v.B - 100) / 2, v.H - 4.6); v.Formen.Add(new BrettLinie(x, y, x + 100, y, Schwarz, 0.1)); foreach (var e in new[] { x, x + 100 }) v.Formen.Add(new BrettLinie(e, y - 0.6, e, y + 0.6, Schwarz, 0.1)); v.Formen.Add(new BrettText("100 mm", x + 101.5, y + 0.8, 6, Schwarz, false, false)); while (t.Length > 4 && BrettZeichnen.Breite(t, 6, false) > x - 8) t = t[..^2] + "…"; v.Formen.Add(new BrettText(t, 6, y + 0.8, 6, Schwarz, false, false)); }

    /// <summary>Zeichnung in einem Stück, Blatt so groß wie nötig.</summary>
    public static Seite Ganz(BrettBild v, double be, bool marken)
    {
        var r = be + MarkeAb + MarkeLang + 1; var s = new BrettBild { B = v.B + 2 * r, H = v.H + 2 * r }; s.Warnungen.AddRange(v.Warnungen); s.Formen.Add(new BrettGruppe(r, r, v.B, v.H, false, (-be, -be, v.B + 2 * be, v.H + 2 * be), v.Formen)); if (marken) { foreach (var x in new[] { r, r + v.B }) Senkrecht(s, x, r - be, r + v.H + be); foreach (var y in new[] { r, r + v.H }) Waagerecht(s, y, r - be, r + v.B + be); } return new(s, (r, r, v.B, v.H), be);
    }

    /// <summary>Große Zeichnung auf mehrere Blätter verteilt, Stoß an Stoß zum Zusammenkleben.</summary>
    public static List<Seite> Kacheln(BrettBild v, string papier, string name)
    {
        var p = Papiere[papier]; (int C, int R, double B, double H) K(double w, double h) => ((int)Math.Ceiling((v.B - 1e-6) / (w - 2 * Rand)), (int)Math.Ceiling((v.H - 1e-6) / (h - 2 * Rand)), w, h); var (a, q) = (K(p.B, p.H), K(p.H, p.B)); var k = q.C * q.R < a.C * a.R ? q : a; var (tb, th) = (k.B - 2 * Rand, k.H - 2 * Rand); var l = new List<Seite>();
        for (var r = 0; r < k.R; r++) for (var c = 0; c < k.C; c++)
        {
            var (x, y) = (c * tb, r * th); var (b, h) = (Math.Min(tb, v.B - x), Math.Min(th, v.H - y)); var s = new BrettBild { B = k.B, H = k.H }; if (l.Count == 0) s.Warnungen.AddRange(v.Warnungen); s.Formen.Add(new BrettGruppe(Rand - x, Rand - y, v.B, v.H, false, (x, y, b, h), v.Formen)); foreach (var m in new[] { Rand, Rand + b }) Senkrecht(s, m, Rand, Rand + h); foreach (var m in new[] { Rand, Rand + h }) Waagerecht(s, m, Rand, Rand + b); Fuss(s, $"{name} · Reihe {r + 1}, Spalte {c + 1}"); l.Add(new(s));
        }
        return l;
    }

    public static byte[] Pdf(IReadOnlyList<Seite> seiten, string titel)
    {
        Sys.PdfTools.EnsureFonts(); using var doc = new PdfDocument(); doc.Info.Title = titel; doc.Info.Creator = ""; const double k = 1 / BrettZeichnen.PtMm;
        foreach (var s in seiten)
        {
            var p = doc.AddPage(); p.Width = XUnit.FromMillimeter(s.Bild.B); p.Height = XUnit.FromMillimeter(s.Bild.H); if (s.Endformat is { } e) { PdfRectangle R(double r) => new(new XPoint((e.X - r) * k, (s.Bild.H - e.Y - e.H - r) * k), new XPoint((e.X + e.B + r) * k, (s.Bild.H - e.Y + r) * k)); p.TrimBox = R(0); p.BleedBox = R(s.Beschnitt); }
            using var g = XGraphics.FromPdfPage(p); BrettZeichnen.Pdf(g, s.Bild.Formen);
        }
        doc.ViewerPreferences.Elements.SetName("/PrintScaling", "/None"); using var ms = new MemoryStream(); doc.Save(ms, false); return ms.ToArray();
    }

    public static void Regelheft(BrettBuch b, string titel, string datei)
    {
        using var p = new BizPdf(titel, "") { Footer = titel }; p.Write(titel, 22, true); p.Write($"{(b.SpielerVon == b.SpielerBis ? b.SpielerVon : $"{b.SpielerVon} bis {b.SpielerBis}")} {(b.SpielerBis == 1 ? "Person" : "Personen")} · etwa {b.Minuten} {(b.Minuten == 1 ? "Minute" : "Minuten")} · ab {b.Alter} {(b.Alter == 1 ? "Jahr" : "Jahren")}", 10, false, BizPdf.Grey); p.Y += 4;
        var n = 0; foreach (var k in b.Regelheft.Where(k => k.Text.Trim().Length > 0)) { p.Need(20); p.Y += 3; p.Write($"{++n}. {k.Titel}", 14, true, p.Accent); p.Y += 1; foreach (var a in k.Text.ReplaceLineEndings("\n").Split('\n')) if (a.Trim().Length == 0) p.Y += 2; else p.Write(a, 11); } p.Save(datei);
    }

    // ---------------- Schachtel ----------------

    /// <summary>Innenmaß so, dass die Serie hineinpasst: 2 mm Luft, 0,3 mm je Karte.</summary>
    public static void AusSerie(BrettBuch b, BrettSerie s) { var n = s.Karten.Sum(k => k.Anzahl); (b.Schachtel.Art, b.Schachtel.L, b.Schachtel.H, b.Schachtel.B) = ("falt", Math.Max(20, Math.Ceiling(s.B + 2)), Math.Max(10, Math.Ceiling(s.H + 2)), Math.Max(10, Math.Ceiling(n * KarteDick + 2))); }

    /// <summary>Abwicklung mit Schnitt- (schwarz) und Faltlinien (gestrichelt). Angegeben ist das Innenmaß. Faltlinien liegen in der Mitte der Pappe, jede Wand nimmt also innen und außen eine halbe Dicke weg, jede innen liegende Lasche eine ganze. Der Deckel hat 1 mm Luft um den Boden.</summary>
    public static List<(string Name, BrettBild Bild)> Schachtel(BrettSchachtel c)
    {
        var d = c.Dicke; if (c.Art == "falt") return [("Faltschachtel", Falt(c.L, c.B, c.H, d))]; return [("Boden", Wanne(c.L, c.B, c.H, d)), ("Deckel", Wanne(c.L + 4 * d + 1, c.B + 2 * d + 1, c.Deckel, d))];
    }
    static BrettBild Netz(double pt, double b, double h, IReadOnlyList<(double, double)> um, IEnumerable<(double, double, double, double)> falten, params (string T, double X, double Y)[] texte) { var v = new BrettBild { B = b, H = h }; v.Formen.Add(new BrettFlaeche([um], "#FFFFFF", Schwarz, 0.2)); foreach (var (a, c, e, f) in falten) v.Formen.Add(new BrettLinie(a, c, e, f, "#C02020", 0.2, true)); foreach (var t in texte) v.Formen.Add(new BrettText(t.T, t.X, t.Y, pt, "#444444", false, true)); return v; }

    /// <summary>Offene Wanne mit Innenmaß li × bi × hi: vier Wände, Klebelaschen an den Enden der oberen und unteren Wand. Diese beiden Wände sind je Ende um d kürzer, weil ihre Laschen innen an den Seitenwänden kleben.</summary>
    static BrettBild Wanne(double li, double bi, double hi, double d)
    {
        var (l, b, h) = (li + 3 * d, bi + d, hi + d / 2); var t = Math.Min(Math.Min(15, h - 1), bi / 2 - 0.5); var s = Math.Min(3, h / 4); var (x1, x2, y1, y2) = (h, h + l, h, h + b); var (a1, a2) = (x1 + d, x2 - d); var (w, g) = (l + 2 * h, b + 2 * h);
        var pt = Math.Clamp(li * 0.15, 6, 22); return Netz(pt, w, g, [(a1, 0), (a2, 0), (a2 + t, s), (a2 + t, y1 - s), (a2, y1), (w, y1), (w, y2), (a2, y2), (a2 + t, y2 + s), (a2 + t, g - s), (a2, g), (a1, g), (a1 - t, g - s), (a1 - t, y2 + s), (a1, y2), (0, y2), (0, y1), (a1, y1), (a1 - t, y1 - s), (a1 - t, s)],
            [(a1, 0, a1, y1), (a2, 0, a2, y1), (a1, y2, a1, g), (a2, y2, a2, g), (a1, y1, a2, y1), (a1, y2, a2, y2), (x1, y1, x1, y2), (x2, y1, x2, y2)], ($"innen {Brettspiel.Mm(li)} × {Brettspiel.Mm(bi)} × {Brettspiel.Mm(hi)} mm", w / 2, g / 2), ("Laschen innen ankleben", w / 2, g / 2 + pt * 0.5));
    }

    /// <summary>Kartenschachtel: Klebelasche 10 | Rückwand | Seite | Front | Seite, oben und unten Deckel mit 12-mm-Einstecklasche an der Rückwand, Staublaschen an den Seiten.
    /// Innenmaß li × bi × hi: Die Front ist um d breiter (Klebelasche liegt innen), die Seiten um d tiefer (Einstecklasche hinter der Front), Seiten und Front enden oben und unten d tiefer (Staublaschen unter dem Deckel).</summary>
    static BrettBild Falt(double li, double bi, double hi, double d)
    {
        const double k = 10, e = 12; var (l, f, b, h, de) = (li + d, li + 2 * d, bi + 2 * d, hi + 3 * d, bi + d); var o = de + e; var st = Math.Min(b, l / 2 - 1); var (x0, x1, x2, x3, x4) = (k, k + l, k + l + b, k + l + b + f, k + l + f + 2 * b); var (y1, y2) = (o, o + h); var (s1, s2) = (y1 + d, y2 - d); var g = h + 2 * o; var r = Math.Min(3, b / 4); var (t0, t1) = (x0 + d, x1 - d);
        return Netz(Math.Clamp(li * 0.25, 6, 18), x4, g, [(0, y1 + d + 3), (x0, y1 + d), (x0, e), (t0, e), (t0 + 3, 0), (t1 - 3, 0), (t1, e), (x1, e), (x1, s1), (x1 + r, s1 - st), (x2 - r, s1 - st), (x2, s1), (x3, s1), (x3 + r, s1 - st), (x4 - r, s1 - st), (x4, s1), (x4, s2), (x4 - r, s2 + st), (x3 + r, s2 + st), (x3, s2), (x2, s2), (x2 - r, s2 + st), (x1 + r, s2 + st), (x1, s2), (x1, g - e), (t1, g - e), (t1 - 3, g), (t0 + 3, g), (t0, g - e), (x0, g - e), (x0, y2 - d), (0, y2 - d - 3)],
            [(x0, s1, x0, s2), (x1, s1, x1, s2), (x2, s1, x2, s2), (x3, s1, x3, s2), (x0, y1, x1, y1), (x1, s1, x2, s1), (x3, s1, x4, s1), (x0, y2, x1, y2), (x1, s2, x2, s2), (x3, s2, x4, s2), (t0, e, t1, e), (t0, g - e, t1, g - e)], ("Rückwand", (x0 + x1) / 2, (y1 + y2) / 2), ("Front", (x2 + x3) / 2, (y1 + y2) / 2));
    }
}

/// <summary>T-0824c: druckbare Figuren und Einsätze als geschlossene Körper, Maße in mm. Runde Teile sind glatt gedreht (96 Segmente).</summary>
public static class BrettTeile
{
    public const int Seg = 96;
    public static readonly (string Id, string Name)[] Arten = [("kegel", "Spielkegel"), ("turm", "Turm"), ("scheibe", "Marker"), ("fuss", "Standfuß für Papierfiguren"), ("einsatz", "Sortiereinsatz")];

    public static Solid Bauen(BrettTeil t)
    {
        var (r, h) = (t.B / 2, t.H);
        switch (t.Art)
        {
            case "kegel":
            {
                // Kopf als Kugel auf geschwungenem Körper; der Hals trifft die Kugel 40° über dem unteren Pol
                var k = Math.Min(r * 0.62, h * 0.24); var kz = h - k; var w0 = -50 * Math.PI / 180; var (hr, hz) = (k * Math.Cos(w0), kz + k * Math.Sin(w0)); var f = Math.Min(1.2, h * 0.06); var l = new List<(double, double)> { (0, 0) }; for (var i = 0; i <= 6; i++) { var w = (i * 15 - 90) * Math.PI / 180; l.Add((r - f / 2 + f / 2 * Math.Cos(w), f / 2 + f / 2 * Math.Sin(w))); } l.Add((r, f)); for (var i = 1; i <= 24; i++) { var u = i / 24.0; l.Add((hr + (r - hr) * Math.Pow(1 - u, 1.9), f + (hz - f) * u)); } for (var i = 1; i < 24; i++) { var w = w0 + (Math.PI / 2 - w0) * i / 24; l.Add((k * Math.Cos(w), kz + k * Math.Sin(w))); } l.Add((0, h)); return CadShapes.Revolve(l, 360, Seg);
            }
            case "turm": { var l = new List<(double, double)> { (0, 0), (r - 0.6, 0), (r, 0.6), (r, h * 0.1) }; for (var i = 1; i <= 24; i++) { var u = i / 24.0; l.Add((r * (0.66 + 0.34 * Math.Pow(1 - u, 2.2)), h * (0.1 + 0.6 * u))); } for (var i = 1; i <= 8; i++) { var u = i / 8.0; l.Add((r * (0.66 + 0.2 * u * u * (3 - 2 * u)), h * (0.7 + 0.12 * u))); } l.AddRange([(r * 0.86, h - 0.5), (r * 0.86 - 0.5, h), (r * 0.6, h), (r * 0.6, h * 0.9), (0, h * 0.9)]); return CadShapes.Revolve(l, 360, Seg); }
            case "scheibe": return Scheibe(r, h);
            case "fuss": var s = Math.Min(t.Wand, t.B * 0.3); return Scheibe(r, h).Subtract(CadShapes.Box(new(-t.B, -s / 2, h * 0.3), 2 * t.B, s, h));
            default: var e = CadShapes.Box(new(0, 0, 0), t.L, t.T, h); var (fb, ft) = ((t.L - t.Wand) / t.Spalten - t.Wand, (t.T - t.Wand) / t.Reihen - t.Wand); for (var y = 0; y < t.Reihen; y++) for (var x = 0; x < t.Spalten; x++) e = e.Subtract(CadShapes.Box(new(t.Wand + x * (fb + t.Wand), t.Wand + y * (ft + t.Wand), t.Wand), fb, ft, h)); return e;
        }
    }
    static Solid Scheibe(double r, double h) { var f = Math.Min(Math.Min(0.8, h / 3), r / 4); var l = new List<(double, double)> { (0, 0) }; for (var i = 0; i <= 8; i++) { var w = (i * 11.25 - 90) * Math.PI / 180; l.Add((r - f + f * Math.Cos(w), f + f * Math.Sin(w))); } for (var i = 0; i <= 8; i++) { var w = i * 11.25 * Math.PI / 180; l.Add((r - f + f * Math.Cos(w), h - f + f * Math.Sin(w))); } l.Add((0, h)); return CadShapes.Revolve(l, 360, Seg); }

    /// <summary>Kanten, die nicht genau zweimal in Gegenrichtung vorkommen. 0 = wasserdicht.</summary>
    public static int OffeneKanten(Solid s) { var (_, t) = CadExport.Indexed(s); var k = new Dictionary<(int, int), int>(); foreach (var (a, b, c) in t) foreach (var e in new[] { (a, b), (b, c), (c, a) }) k[e] = k.GetValueOrDefault(e) + 1; return k.Count(e => k.GetValueOrDefault((e.Key.Item2, e.Key.Item1)) != e.Value); }
}
