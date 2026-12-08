using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using PdfSharp.Pdf.IO;
using Trendo.Core.Cad;
using Trendo.Core.Spiele.Brett;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0824c „Brettspiele entwerfen“, Kern. Vergleichswerte zu Chancen und Rennen stammen aus einer getrennten Rechnung in Python (Aufzählen aller Fälle, Markow-Kette), nicht aus diesem Code.</summary>
public class T0824c_Brett(ITestOutputHelper o)
{
    static BrettBuch Rennen(int felder, string wuerfel, bool genau = false) { var b = new BrettBuch(); b.Plan.Mass = 20; Brettspiel.StreckeAnlegen(b, felder); b.Regeln.Wuerfel = wuerfel; b.Regeln.Genau = genau; Assert.Null(Brettspiel.Problem(b)); return b; }

    [Fact(DisplayName = "T-0824c Würfel: 2W6, 4W6 beste drei und eigene Seiten treffen die abgezählten Werte genau")]
    public void Wuerfel_exakt()
    {
        var v = Wuerfel.Lesen("2W6").Rechnen(); Assert.Equal(7 / 12.0, v.Mindestens(7), 12); Assert.Equal(1 / 6.0, v.Genau(7), 12); Assert.Equal(7, v.Mittel, 12); Assert.Equal(Math.Sqrt(35 / 6.0), v.Streuung, 12);
        v = Wuerfel.Lesen("4W6b3").Rechnen(); Assert.Equal(1296, (int)v.Alle); Assert.Equal(21, (int)v.Anzahl[18]); Assert.Equal(300 / 1296.0, v.Mindestens(15), 12); Assert.Equal(15869 / 1296.0, v.Mittel, 10); Assert.Equal(2.8468444453, v.Streuung, 9);
        v = Wuerfel.Lesen("2W{0,1,1,2}").Rechnen(); Assert.Equal([1, 4, 6, 4, 1], v.Anzahl.Values.Select(x => (int)x)); v = Wuerfel.Lesen("1W6 − 1W6 + 3").Rechnen(); Assert.Equal((-2, 8), (v.Anzahl.Keys.Min(), v.Anzahl.Keys.Max())); Assert.Equal(6 / 36.0, v.Genau(3), 12);
        v = Wuerfel.Lesen("20W100").Rechnen(); Assert.Equal(1010, v.Mittel, 6); Assert.Equal(1, v.Mindestens(20), 9);
        foreach (var s in new[] { "", "abc", "0W6", "21W6", "2W0", "2W101", "11W6b3", "3W6b4", "2W6++", "2W{1,2", "5", "W6;", "2W6+1001", new string('9', 500) }) Assert.NotNull(Wuerfel.Problem(s));
        var z = new BrettZufall(7); var w = Wuerfel.Lesen("4W6b3"); Assert.Equal(15869 / 1296.0, Enumerable.Range(0, 200000).Average(_ => (double)w.Wurf(z)), 1.5e-2);
    }

    [Fact(DisplayName = "T-0824c Beutel und Stapel: mit und ohne Zurücklegen wie nachgerechnet")]
    public void Beutel_exakt()
    {
        Assert.Equal(3903 / 9139.0, Chance.Mindestens(40, 4, 5, 1, false), 10); Assert.Equal(70 / 210.0, Chance.Mindestens(10, 3, 4, 2, false), 10); Assert.Equal(0.3483, Chance.Mindestens(10, 3, 4, 2, true), 10);
        Assert.Equal(1, Enumerable.Range(0, 6).Sum(k => Chance.Genau(40, 4, 5, k, false)), 10); Assert.Equal(41 / 5.0, Chance.BisTreffer(40, 4, false), 12); Assert.Equal(10, Chance.BisTreffer(40, 4, true), 12); Assert.Equal(0, Chance.Mindestens(10, 0, 3, 1, false), 10); Assert.Equal(1, Chance.Mindestens(10, 10, 3, 3, false), 10); Assert.True(double.IsFinite(Chance.Mindestens(2000, 700, 1500, 500, true)));
    }

    [Fact(DisplayName = "T-0824c Simulation: Siegchance je Platz und Dauer liegen bei den exakt gerechneten Werten, gleiche Saat gleiches Ergebnis")]
    public void Simulation_gegen_exakt()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew(); var s = BrettPartie.Simulieren(Rennen(2, "1W2"), 2, 40000, 5); Assert.Equal(0.75, s.Plaetze[0].Anteil, 0.01); Assert.Equal(1.25, s.Runden, 0.01); Assert.Equal(0.4330, s.Streuung, 0.01); Assert.Equal(1, s.Median);
        s = BrettPartie.Simulieren(Rennen(20, "1W6"), 3, 40000, 5); double[] soll = [0.470610, 0.311661, 0.217729]; for (var i = 0; i < 3; i++) { Assert.Equal(soll[i], s.Plaetze[i].Anteil, 0.01); Assert.InRange(s.Plaetze[i].Anteil, s.Plaetze[i].Von, s.Plaetze[i].Bis); } Assert.Equal(5.2325, s.Runden, 0.02); Assert.Equal(0.7693, s.Streuung, 0.02);
        s = BrettPartie.Simulieren(Rennen(20, "1W6", true), 2, 40000, 5); Assert.Equal(0.537691, s.Plaetze[0].Anteil, 0.01); Assert.Equal(7.6620, s.Runden, 0.06); Assert.Equal(2.8979, s.Streuung, 0.06);
        var b = Brettspiel.BeispielBuch(); var t = sw.ElapsedMilliseconds; var a = BrettPartie.Simulieren(b, 4, 10000, 1); o.WriteLine($"10.000 Partien in {sw.ElapsedMilliseconds - t} ms"); Assert.Equal(a.Plaetze, BrettPartie.Simulieren(b, 4, 10000, 1).Plaetze); Assert.NotEqual(a.Plaetze, BrettPartie.Simulieren(b, 4, 10000, 2).Plaetze); Assert.Equal(10000, a.Plaetze.Sum(p => p.Siege) + a.Gleichstand + a.Offen);
        var (von, bis) = BrettPartie.Wilson(50, 100); Assert.Equal(0.40383, von, 4); Assert.Equal(0.59617, bis, 4);
    }

    [Fact(DisplayName = "T-0824c Simulation sagt, was sie nicht rechnet, und meldet Partien ohne Ende")]
    public void Simulation_grenzen()
    {
        var b = Rennen(5, "1W6"); b.Regeln.Wuerfel = "1W{0}"; var s = BrettPartie.Simulieren(b, 2, 100, 1); Assert.Equal(100, s.Offen); Assert.Equal(0, s.Plaetze[0].Siege);
        b = Brettspiel.BeispielBuch(); b.Regeln.Freitext = "Tauscht Karten\nBluffen erlaubt"; b.Serien[0].Karten[0].Werte[3] = "zaubern"; b.Plan.Wege.Add(new() { Von = b.Plan.Felder[2].Id, Nach = b.Plan.Felder[20].Id }); var n = BrettPartie.NichtSimuliert(b); Assert.Contains(n, x => x.Contains("Bluffen")); Assert.Contains(n, x => x.StartsWith("1 Ereigniskarte ")); Assert.Contains(n, x => x.Contains("Abkürzungen")); Assert.Contains(n, x => x.Contains("Marker"));
        b = Rennen(10, "1W6"); b.Regeln.Ende = "runden"; b.Regeln.Runden = 3; s = BrettPartie.Simulieren(b, 2, 100, 1); Assert.Equal(100, s.Gleichstand); Assert.Equal(3, s.Runden); Assert.Throws<InvalidOperationException>(() => BrettPartie.Simulieren(new BrettBuch(), 2, 100, 1));
    }

    [Fact(DisplayName = "T-0824c Partie: Feldwirkung, Schlagen, Aussetzen, Karten und Zurücknehmen; der Stand entsteht durch Nachspielen")]
    public void Partie_regeln()
    {
        var b = Rennen(10, "1W{3}"); b.Regeln.Schlagen = true; b.Partie.Spieler = ["Erika Muster", "Max Beispiel"]; BrettPartie Z(params string[] art) { foreach (var a in art) b.Partie.Zuege.Add(new() { Art = a }); return BrettPartie.Stand(b); }
        var p = Z("wurf"); Assert.Equal((3, 1), (p.Nr[0], p.Dran)); p = Z("wurf"); Assert.Equal([0, 3], p.Nr); Assert.Contains(p.Protokoll, l => l.Contains("Erika Muster muss zurück")); b.Partie.Zuege.RemoveAt(1); Assert.Equal([3, 0], BrettPartie.Stand(b).Nr);
        b.Partie.Zuege.Clear(); b.Regeln.Schlagen = false; (b.Plan.Felder[2].Wirkung, b.Plan.Felder[2].Wert) = ("aussetzen", 1); p = Z("wurf", "wurf", "wurf"); Assert.Equal([3, 3], p.Nr); Assert.Contains("Erika Muster setzt aus.", p.Protokoll);
        b.Partie.Zuege.Clear(); (b.Plan.Felder[2].Wirkung, b.Plan.Felder[2].Wert) = ("nochmal", 0); (b.Plan.Felder[5].Wirkung, b.Plan.Felder[5].Wert) = ("zurueck", 2); p = Z("wurf"); Assert.Equal(4, p.Nr[0]); p = Z("wurf", "wurf", "wurf", "wurf"); Assert.Equal([0], p.Sieger); Assert.Throws<InvalidOperationException>(() => Z("wurf"));
        b = Brettspiel.BeispielBuch(); b.Partie.Spieler = ["A", "B"]; b.Partie.Saat = 3; var s = b.Serien[0]; for (var i = 0; i < 12; i++) b.Partie.Zuege.Add(new() { Art = "ziehen", Ziel = s.Id, Spieler = 0 }); p = BrettPartie.Stand(b); Assert.Equal(12, p.Hand[0].Count); Assert.Equal([4, 3, 2, 3], p.Hand[0].GroupBy(k => k.Zeile).OrderBy(g => g.Key).Select(g => g.Count())); Assert.DoesNotContain(p.Protokoll, l => l.Contains("Regen"));
        b.Partie.Zuege.Add(new() { Art = "ziehen", Ziel = s.Id, Spieler = 1 }); Assert.Throws<InvalidOperationException>(() => BrettPartie.Stand(b)); b.Partie.Zuege[^1] = new() { Art = "legen", Spieler = 0, Wert = 0 }; b.Partie.Zuege.Add(new() { Art = "ziehen", Ziel = s.Id, Spieler = 1 }); Assert.Single(BrettPartie.Stand(b).Hand[1]);
    }

    [Fact(DisplayName = "T-0824c Plan: Sechseck- und Quadratraster in Millimetern, nichts ragt über den Plan, Strecke lückenlos")]
    public void Plan_raster()
    {
        var p = new BrettPlan { B = 200, H = 150, Raster = "hex", Mass = 25 }; var z = Brettspiel.Zellen(p); Assert.Equal(7 * 6, z.Count); var a = z[0]; double D((int, int, double X, double Y) c) => Math.Sqrt((c.X - a.X) * (c.X - a.X) + (c.Y - a.Y) * (c.Y - a.Y)); Assert.Equal(25, D(z[1]), 2); Assert.Equal(25, D(z[7]), 2); Assert.All(z, c => { Assert.InRange(c.X, 12.5, 187.5); Assert.InRange(c.Y, 25 / Math.Sqrt(3), 150 - 25 / Math.Sqrt(3)); });
        p.Raster = "quadrat"; Assert.Equal(7 * 5, Brettspiel.Zellen(p).Count); var b = new BrettBuch { Plan = p }; Brettspiel.StreckeAnlegen(b, 12); Assert.Equal(11, p.Wege.Count); Assert.All(p.Wege, w => Assert.Equal(25, Math.Abs(p.Felder.First(f => f.Id == w.Von).X - p.Felder.First(f => f.Id == w.Nach).X) + Math.Abs(p.Felder.First(f => f.Id == w.Von).Y - p.Felder.First(f => f.Id == w.Nach).Y), 3));
        Brettspiel.FeldWeg(b, p.Felder[4].Id); Assert.Null(Brettspiel.Problem(b)); Assert.Equal(11, Brettspiel.Strecke(b).Count); Assert.Equal(9, p.Wege.Count); Assert.Throws<InvalidOperationException>(() => Brettspiel.StreckeAnlegen(b, 5)); Assert.Throws<InvalidOperationException>(() => Brettspiel.NeuesFeld(b, p.Felder[0].X, p.Felder[0].Y));
    }

    [Fact(DisplayName = "T-0824c Serien: CSV hin und zurück, Anzahl, falsche Zeilen gemeldet, Formeln entschärft, Platzhalter eingesetzt")]
    public void Serien_csv()
    {
        var b = Brettspiel.BeispielBuch(); var s = b.Serien[0]; var csv = Brettspiel.Csv(s); var (n, f) = Brettspiel.CsvEinlesen(b, csv, "Wegkarten"); Assert.Empty(f); Assert.Equal("Wegkarten 2", n.Name); Assert.Equal(s.Karten.Select(k => (k.Anzahl, string.Join("|", k.Werte))), n.Karten.Select(k => (k.Anzahl, string.Join("|", k.Werte)))); Assert.Null(Brettspiel.Problem(b));
        (n, f) = Brettspiel.CsvEinlesen(b, "﻿Titel;Anzahl;Text\r\nEins;2;a\r\nZwei;viele;b\r\n;;\r\nDrei;;\"c;d\"\r\n", "X"); Assert.Single(f); Assert.Contains("Zeile 3", f[0]); Assert.Equal([2, 1], n.Karten.Select(k => k.Anzahl)); Assert.Equal("c;d", n.Karten[1].Werte[1]); Assert.Equal("Eins {Fehlt}", Brettspiel.Einsetzen(n, n.Karten[0], "{titel} {Fehlt}"));
        n.Karten[0].Werte[0] = "=1+1"; Assert.DoesNotContain(";=1+1", Brettspiel.Csv(n)); var anzahl = b.Serien.Count; foreach (var k in new[] { "", "Titel", "A;A\r\n1;2", "{x}\r\n1", new string('a', 2_000_001), "T\r\n" + string.Concat(Enumerable.Repeat("x\r\n", 600)) }) Assert.Throws<InvalidOperationException>(() => Brettspiel.CsvEinlesen(b, k, "Y")); Assert.Equal(anzahl, b.Serien.Count);
    }

    [Fact(DisplayName = "T-0824c Symbole: SVG wird eingepasst; DTD, kaputte, leere, tiefe und übergroße Dateien werden abgelehnt")]
    public void Symbol_svg()
    {
        var y = BrettZeichnen.SvgLesen("<svg xmlns='http://www.w3.org/2000/svg'><script>x</script><rect x='10' y='10' width='40' height='20'/><circle cx='30' cy='20' r='5'/></svg>", "Haus"); var b = new BrettBuch(); b.Symbole.Add(y); Assert.Null(Brettspiel.Problem(b)); var r = BrettZeichnen.Symbol(b, "haus")!; Assert.Equal(2, r.Count); Assert.Equal((0d, 100d, 25d, 75d), (r[0].Min(p => p.X), r[0].Max(p => p.X), r[0].Min(p => p.Y), r[0].Max(p => p.Y)));
        foreach (var s in new[] { "", "kein xml", "<html/>", "<svg/>", "<!DOCTYPE svg [<!ENTITY a 'b'>]><svg><path d='M0 0 L1 1 L2 0Z'/></svg>", "<svg><path d='M0 0 L10'/></svg>", "<svg><g transform='scale(2)'><rect width='1' height='1'/></g></svg>", "<svg><path d='M0 0 L1e300 1 L2 0Z'/></svg>", string.Concat(Enumerable.Repeat("<svg>", 60)) + string.Concat(Enumerable.Repeat("</svg>", 60)), "<svg>" + new string(' ', 500_001) + "</svg>", "<svg><path d='M0 0 " + string.Concat(Enumerable.Range(0, 6000).Select(i => $"L{i} {i % 7} ")) + "Z'/></svg>" }) Assert.Throws<InvalidOperationException>(() => BrettZeichnen.SvgLesen(s, "x"));
        foreach (var s in BrettZeichnen.Symbole) Assert.All(BrettZeichnen.Symbol(b, s.Id)!.SelectMany(q => q), p => { Assert.InRange(p.X, -0.5, 100.5); Assert.InRange(p.Y, -0.5, 100.5); });
    }

    // ---------------- Druckmaße: der PDF-Inhalt wird hier selbst gelesen ----------------

    /// <summary>Linien und Rechteckpfade einer Seite in mm ab oben links, mit eigener Matrixrechnung aus dem entpackten Inhaltsstrom.</summary>
    static List<(string Art, double X1, double Y1, double X2, double Y2)> Lesen(byte[] pdf, int seite)
    {
        using var d = PdfReader.Open(new MemoryStream(pdf), PdfDocumentOpenMode.Import); var pg = d.Pages[seite]; var t = new StringBuilder(); foreach (var c in pg.Contents.Elements) { var dict = (PdfSharp.Pdf.PdfDictionary)((c as PdfSharp.Pdf.Advanced.PdfReference)?.Value ?? (PdfSharp.Pdf.PdfObject)c); t.Append(Encoding.Latin1.GetString(dict.Stream.UnfilteredValue)).Append('\n'); }
        var h = pg.MediaBox.Height; var m = new[] { 1d, 0, 0, 1, 0, 0 }; var stapel = new Stack<double[]>(); var z = new List<double>(); var l = new List<(string, double, double, double, double)>(); var p = new List<(double X, double Y)>();
        (double, double) P(double x, double y) => ((m[0] * x + m[2] * y + m[4]) * 25.4 / 72, (h - (m[1] * x + m[3] * y + m[5])) * 25.4 / 72);
        foreach (var w in Regex.Replace(t.ToString(), @"\((?:\\.|[^\\)])*\)|<[0-9A-Fa-f]*>", " ").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (double.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) { z.Add(v); continue; }
            switch (w)
            {
                case "q": stapel.Push([.. m]); break; case "Q": m = stapel.Pop(); break;
                case "cm": var n = z.TakeLast(6).ToArray(); m = [n[0] * m[0] + n[1] * m[2], n[0] * m[1] + n[1] * m[3], n[2] * m[0] + n[3] * m[2], n[2] * m[1] + n[3] * m[3], n[4] * m[0] + n[5] * m[2] + m[4], n[4] * m[1] + n[5] * m[3] + m[5]]; break;
                case "m": case "l": if (w == "m" && p.Count > 0 && l.Count == 0) { } p.Add(P(z[^2], z[^1])); break;
                case "re": p.Add(P(z[^4], z[^3])); p.Add(P(z[^4] + z[^2], z[^3] + z[^1])); break;
                case "S": case "s": case "f": case "f*": case "B": case "B*": case "n": if (p.Count > 0) l.Add((w, p.Min(q => q.X), p.Min(q => q.Y), p.Max(q => q.X), p.Max(q => q.Y))); p.Clear(); break;
            }
            z.Clear();
        }
        return l;
    }

    [Theory(DisplayName = "T-0824c Druckbogen: Kartenmaß, Marken und 100-mm-Linie auf 0,02 mm genau; die Rückseite liegt nach dem Wenden genau hinter der Vorderseite")]
    [InlineData(0, "lang", 9, false)]
    [InlineData(0, "kurz", 9, false)]
    [InlineData(3, "lang", 8, true)]
    [InlineData(3, "kurz", 8, true)]
    public void Druck_masse(double be, string duplex, int jeBlatt, bool quer)
    {
        var b = Brettspiel.BeispielBuch(); var s = b.Serien[0]; b.Druck.Beschnitt = be; b.Druck.Duplex = duplex; var g = BrettDruck.Raster("a4", 63, 88, be); Assert.Equal((jeBlatt, quer), (g.Anzahl, g.Quer)); var seiten = BrettDruck.Bogen(b, s); Assert.Equal(4, seiten.Count); var pdf = BrettDruck.Pdf(seiten, "Probe");
        using (var d = PdfReader.Open(new MemoryStream(pdf), PdfDocumentOpenMode.Import)) Assert.Equal(quer ? (297d, 210d) : (210d, 297d), (Math.Round(d.Pages[0].Width.Millimeter, 1), Math.Round(d.Pages[0].Height.Millimeter, 1)));
        var (v, r) = (Lesen(pdf, 0), Lesen(pdf, 1)); var (w, h) = (63 + 2 * be, 88 + 2 * be); List<(double X, double Y)> Karten(List<(string Art, double X1, double Y1, double X2, double Y2)> l) => [.. l.Where(a => a.Art.StartsWith('f') && Math.Abs(a.X2 - a.X1 - w) < 0.02 && Math.Abs(a.Y2 - a.Y1 - h) < 0.02).Select(a => (a.X1, a.Y1)).Distinct()]; var (kv, kr) = (Karten(v), Karten(r)); Assert.Equal(jeBlatt, kv.Count); Assert.Equal(jeBlatt, kr.Count);
        // Wenden um die senkrechte Achse (hoch/lang, quer/kurz) spiegelt x, sonst y
        var senkrecht = quer ? duplex == "kurz" : duplex == "lang"; foreach (var (x, y) in kr) { var q = senkrecht ? (X: (quer ? 297 : 210) - x - w, Y: y) : (X: x, Y: (quer ? 210 : 297) - y - h); Assert.Contains(kv, k => Math.Abs(k.X - q.X) < 0.02 && Math.Abs(k.Y - q.Y) < 0.02); }
        Assert.Contains(v, a => a.Art == "S" && Math.Abs(a.X2 - a.X1 - 100) < 0.02 && a.Y2 - a.Y1 < 0.01); var marken = v.Where(a => a.Art == "S" && a.X2 - a.X1 < 0.01 && Math.Abs(a.Y2 - a.Y1 - 4) < 0.02).Select(a => Math.Round(a.X1, 2)).Distinct().Order().ToList(); Assert.Equal(63, marken[1] - marken[0], 0.02);
        Assert.Equal(senkrecht, !((BrettGruppe)seiten[1].Bild.Formen[0]).Kopf);
    }

    [Fact(DisplayName = "T-0824c Plan und Schachtel im Druck: Endformat als TrimBox, Kacheln decken alles ohne Lücke, Deckel innen 1 mm größer als der Boden außen (T-0824k: mit Pappe und Laschen)")]
    public void Druck_plan_schachtel()
    {
        var b = Brettspiel.BeispielBuch(); b.Plan.B = 420; b.Plan.H = 297; b.Druck.Beschnitt = 3; var pdf = BrettDruck.Pdf([BrettDruck.Ganz(BrettZeichnen.Plan(b, 3), 3, true)], "Plan"); using (var d = PdfReader.Open(new MemoryStream(pdf), PdfDocumentOpenMode.Import)) { var t = d.Pages[0].TrimBox; Assert.Equal(420, t.Width * 25.4 / 72, 0.02); Assert.Equal(297, t.Height * 25.4 / 72, 0.02); Assert.Equal(426, d.Pages[0].BleedBox.Width * 25.4 / 72, 0.02); }
        Assert.Contains(Lesen(pdf, 0), a => a.Art.StartsWith('f') && Math.Abs(a.X2 - a.X1 - 426) < 0.02 && Math.Abs(a.Y2 - a.Y1 - 303) < 0.02); var k = BrettDruck.Kacheln(BrettZeichnen.Plan(b), "a4", "Plan"); Assert.Equal(4, k.Count); Assert.Equal(420 * 297, k.Sum(s => { var c = ((BrettGruppe)s.Bild.Formen[0]).Schnitt!.Value; return c.B * c.H; }), 0.01);
        var n = BrettDruck.Schachtel(new() { L = 200, B = 140, H = 40, Deckel = 25, Dicke = 0.5 }); Assert.Equal((282d, 221d), (n[0].Bild.B, n[0].Bild.H)); Assert.Equal((255d, 193d), (n[1].Bild.B, n[1].Bild.H)); var f = BrettDruck.Schachtel(new() { Art = "falt", L = 65, B = 18, H = 90, Dicke = 0.5 })[0].Bild; Assert.Equal((10 + 65.5 + 66 + 2 * 19, 91.5 + 2 * 30.5), (f.B, f.H)); foreach (var x in n.Select(q => q.Bild).Append(f)) Assert.All(((BrettFlaeche)x.Formen[0]).Ringe[0], p => { Assert.InRange(p.X, 0, x.B); Assert.InRange(p.Y, 0, x.H); });
        BrettDruck.AusSerie(b, b.Serien[0]); Assert.Equal(("falt", 65d, 90d, 10d), (b.Schachtel.Art, b.Schachtel.L, b.Schachtel.H, b.Schachtel.B)); Assert.Null(Brettspiel.Problem(b));
    }

    [Fact(DisplayName = "T-0824c 3D-Teile: wasserdicht, Maße und Volumen stimmen, runde Teile mit 96 Segmenten")]
    public void Teile_3d()
    {
        foreach (var (id, _) in BrettTeile.Arten) foreach (var (h, d) in new[] { (28.0, 16.0), (12.0, 24.0) }) { var t = new BrettTeil { Art = id, H = h, B = d }; var s = BrettTeile.Bauen(t); Assert.Equal(0, BrettTeile.OffeneKanten(s)); var (lo, hi) = s.Bounds(); Assert.Equal(h, hi.Z - lo.Z, 0.01); Assert.True(s.Volume() > 0, id); if (id != "einsatz") Assert.Equal(d, hi.X - lo.X, 0.02); }
        var e = BrettTeile.Bauen(new() { Art = "einsatz", L = 120, T = 80, H = 25, Spalten = 3, Reihen = 2, Wand = 1.6 }); Assert.Equal(120 * 80 * 25 - (120 - 4 * 1.6) * (80 - 3 * 1.6) * (25 - 1.6), e.Volume(), 1.0); var m = BrettTeile.Bauen(new() { Art = "scheibe", H = 4, B = 20 }).Volume(); Assert.InRange(m, Math.PI * 100 * 4 * 0.96, Math.PI * 100 * 4);
        var dir = Directory.CreateTempSubdirectory("t0824c-"); try { var f = Path.Combine(dir.FullName, "a.stl"); CadExport.WriteStl([e], f); Assert.True(new FileInfo(f).Length > 84); f = Path.Combine(dir.FullName, "a.3mf"); CadExport.Write3mf([("Einsatz", "#C9B37A", e)], f); using var z = System.IO.Compression.ZipFile.OpenRead(f); Assert.Contains(z.Entries, x => x.FullName.EndsWith(".model")); } finally { dir.Delete(true); }
    }

    [Fact(DisplayName = "T-0824c Regelheft: Pflichtteile werden geprüft, Material stammt aus dem Projekt, PDF entsteht")]
    public void Regelheft()
    {
        var b = Brettspiel.BeispielBuch(); Assert.Empty(Brettspiel.RegelLuecken(b)); b.Regelheft.RemoveAll(k => k.Art == "gleichstand"); Assert.Contains("Gleichstand", Assert.Single(Brettspiel.RegelLuecken(b))); Brettspiel.NeueSerie(b, "plaettchen", "Inseln"); Assert.Contains(Brettspiel.RegelLuecken(b), l => l.Contains("Inseln")); Assert.Contains("12 × Wegkarten", Brettspiel.Material(b)); Assert.Equal(6, Brettspiel.RegelLuecken(new BrettBuch()).Count);
        var f = Path.GetTempFileName(); try { BrettDruck.Regelheft(b, "Waldlauf", f); Assert.Equal("%PDF", Encoding.ASCII.GetString(File.ReadAllBytes(f), 0, 4)); } finally { File.Delete(f); }
    }

    [Fact(DisplayName = "T-0824c Brettspiel speichern und laden: hin und zurück gleich; kaputte und unmögliche Werte werden abgelehnt; zu langer Text wird gemeldet")]
    public void Laden_pruefen()
    {
        var b = Brettspiel.BeispielBuch(); var j = Brettspiel.Json(b); Assert.Equal(j.ToJsonString(), Brettspiel.Json(Brettspiel.Lesen(j)).ToJsonString());
        void Kaputt(Action<BrettBuch> f) { var x = Brettspiel.Lesen(j); f(x); Assert.Throws<InvalidOperationException>(() => Brettspiel.Lesen(Brettspiel.Json(x))); }
        Kaputt(x => x.Plan.Felder[0].X = -1); Kaputt(x => x.Plan.Felder[0].Farbe = "rot"); Kaputt(x => x.Plan.Felder[0].Nr = 7); Kaputt(x => x.Plan.Wege[0].Nach = "weg"); Kaputt(x => x.Serien[0].Karten[0].Werte.Clear()); Kaputt(x => x.Serien[0].Karten[0].Anzahl = 9999); Kaputt(x => x.Serien = null!); Kaputt(x => x.Serien[0].Karten.Add(null!)); Kaputt(x => x.Regeln.Wuerfel = "x"); Kaputt(x => x.Plan.Mass = 0); Kaputt(x => x.Druck.Papier = "a9"); Kaputt(x => x.Teil.Art = "x"); Kaputt(x => x.Frage.Treffer = 99);
        Assert.Empty(BrettZeichnen.Teil(b, b.Serien[0], 0, false).Warnungen); Assert.Empty(BrettZeichnen.Plan(b).Warnungen); b.Serien[0].Karten[0].Werte[1] = string.Concat(Enumerable.Repeat("Sehr langer Text ", 40)); b.Serien[0].Karten[0].Werte[2] = "drache"; Assert.Equal(2, BrettZeichnen.Teil(b, b.Serien[0], 0, false).Warnungen.Count);
    }

    [Fact(DisplayName = "T-0824c Auftrag außerhalb des Studios: 2W6 ab 9 sind 10 von 36 Würfen; kaputter Würfeltext wird gemeldet")]
    public void Adapter_wuerfel()
    {
        T0824cAdapter.Lauf("STUDIO-BOARDGAME-01", "würfel: 2W6\nmindestens: 9", "wuerfelchance.md", s => { Assert.Contains("27,78 %", s); Assert.Contains("10 von 36", s); });
        Assert.NotEmpty(new Trendo.Core.PromptAction.BrettWuerfelAdapter().Validate(new Dictionary<string, string> { ["wuerfel"] = "zwei", ["mindestens"] = "9" }));
    }
}
