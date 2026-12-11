using System.Diagnostics;
using Trendo.Core.Haus;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0823k: Renovieren – Reihenfolge je Fläche (R-W11), Dielenplan (R-K1), Säcke und Packungen (R-K2, R-K3), Cent und Kniestock (R-K4), „Fertig am“ (S-K13). Läuft auch gegen den Stand vor der Korrektur.</summary>
public class T0823k_Reno
{
    static RenoRaum Raum(double l, double b, params RenoArbeit[] a) => new() { Id = "r", Name = "Raum", L = l, B = b, H = 250, Arbeiten = [.. a] };
    static RenoArbeit A(string art, string ziel) { var a = Renovieren.Neu(art); a.Ziel = ziel; return a; }

    [Theory]
    [InlineData("fliesen/boden grund/boden", "grund/boden fliesen/boden")]
    [InlineData("fliesen/waende grund/waende farbe/waende putz/waende", "putz/waende grund/waende fliesen/waende farbe/waende")]
    [InlineData("fliesen/waende grund/alles", "grund/alles fliesen/waende")]
    [InlineData("grund/waende fliesen/boden farbe/waende", "fliesen/boden grund/waende farbe/waende")] // andere Fläche: erst die Fliesen, dann die Malerarbeit
    [InlineData("farbe/decke tapete/decke grund/decke", "grund/decke tapete/decke farbe/decke")]
    [InlineData("farbe/decke tapete/alles farbe/waende", "tapete/alles farbe/decke farbe/waende")]
    [InlineData("sockel/boden boden/boden grund/boden farbe/waende tapete/waende farbe/decke putz/decke", "putz/decke farbe/decke tapete/waende farbe/waende grund/boden boden/boden sockel/boden")]
    [InlineData("farbe/boden farbe/decke farbe/waende grund/boden", "farbe/decke farbe/waende grund/boden farbe/boden")]
    public void Reihenfolge_je_flaeche(string ein, string aus)
    {
        var l = ein.Split(' ').Select(x => A(x.Split('/')[0], x.Split('/')[1])).ToList(); var plan = Renovieren.Ablauf(new RenoBuch { Raeume = [Raum(400, 300, [.. l])] }, new(2027, 3, 1));
        Assert.Equal(aus, string.Join(" ", plan.Select(s => l.First(a => a.Id == s.ArbeitId)).Select(a => a.Art + "/" + a.Ziel)));
    }

    /// <summary>Verfahren vor der Korrektur, als Vergleich: Dielen je Reihe, Rest der Vorreihe zuerst, sonst möglichst lang beginnen.</summary>
    static int Vorher(double W, int reihen, double L, double versatz)
    {
        var min = Math.Min(40, L / 4); List<double> anfang = [], enden = [], vorher = []; var n = 0;
        List<double> Fugen(double s) { var f = new List<double>(); for (var x = s; x < W - 1e-6; x += L) f.Add(x); return f; }
        bool Passt(double s, bool ende) { var f = Fugen(s); return f.All(x => vorher.All(v => Math.Abs(v - x) >= versatz - 1e-6)) && (!ende || f.Count == 0 || W - f[^1] >= min); }
        for (var z = 0; z < reihen; z++)
        {
            var i = anfang.FindIndex(x => Passt(x, true)); double s;
            if (i >= 0) { s = anfang[i]; anfang.RemoveAt(i); }
            else { var k = Enumerable.Range(0, (int)((L - min) / 5) + 1).Select(q => L - 5 * q).ToList(); s = k.Where(x => Passt(x, true)).Concat(k.Where(x => Passt(x, false))).FirstOrDefault(-1); if (s < 0) return int.MaxValue; n++; if (s < L - 1e-6) enden.Add(L - s); }
            for (var p = s; p < W - 1e-6; p += L) { var b = Math.Min(L, W - p); if (b < L - 1e-6 && enden.Where(q => q >= b - 1e-6).DefaultIfEmpty(0).Min() is > 0 and var e) { enden.Remove(e); continue; } n++; if (b < L - 1e-6 && L - b >= 40) { anfang.Add(L - b); anfang.Sort(); } }
            vorher = Fugen(s);
        }
        return n;
    }

    /// <summary>Zählt die Dielen unabhängig nach: Jedes Reststück muss mit einem zugeschnittenen Gegenstück (Anfang zu Ende) in eine Diele passen.</summary>
    static void Nachgezaehlt(RenoVerlegung v, RenoArbeit a, string was)
    {
        double W = v.Breite - 2; var reihen = v.Teile.GroupBy(t => Math.Round(t.Y, 3)).OrderBy(g => g.Key).Select(g => g.OrderBy(t => t.X).ToList()).ToList();
        Assert.All(reihen, r => { Assert.Equal(W, r.Sum(t => t.B), 3); Assert.All(r, t => Assert.True(t.B <= a.L + 1e-6 && t.B >= Math.Min(40, a.L / 4) - 1e-3, $"{was}: Stück {t.B}")); Assert.All(r.Skip(1).SkipLast(1), t => Assert.Equal("ganz", t.Art)); });
        Assert.Equal(v.Teile.Count(t => t.Art != "rest"), v.Stueck);
        bool Geht(bool ende) { var rest = reihen.Select(r => ende ? r[^1] : r[0]).Where(t => t.Art == "rest").Select(t => t.B).OrderDescending().ToList(); var quelle = reihen.Select(r => ende ? r[0] : r[^1]).Where(t => t.Art == "schnitt").Select(t => a.L - t.B).OrderDescending().ToList(); return rest.Count <= quelle.Count && rest.Zip(quelle).All(x => x.First <= x.Second + 1e-3); }
        Assert.True(Geht(true) && Geht(false), was + ": Reststück ohne passende Quelle");
    }

    [Fact]
    public void Fuenf_mal_vier_meter_brauchen_77_dielen()
    {
        var a = Renovieren.Neu("boden"); var v = Renovieren.Verlegeplan(Raum(500, 400), a)!; Assert.Equal(84, Vorher(498, 21, 138, 40));
        Nachgezaehlt(v, a, "5 × 4"); Assert.True(Renovieren.KleinsterVersatz(v) >= 39.999); Assert.Equal(77, v.Stueck); Assert.Contains("Reststücke mitgenutzt", Renovieren.Bedarf(Raum(500, 400, a))[0].Rechenweg[0]);
    }

    [Fact]
    public void Nie_schlechter_als_vorher_gleich_bei_gleicher_eingabe_und_schnell()
    {
        var z = new Random(823); double[] laengen = [60, 90, 120, 128.5, 138, 138, 180, 200, 220]; var besser = 0; Renovieren.Verlegeplan(Raum(500, 400), Renovieren.Neu("boden")); var zeiten = new List<double>();
        var refVor = Lastmessung.Reference(false); // T-0826a: Vergleichsarbeit vor und nach den Messungen (T-0760) – im Volltest 0.9.142 lag das 95-%-Maß unter Volllast bei 57 ms
        for (var i = 0; i < 400; i++)
        {
            var a = Renovieren.Neu("boden"); a.L = laengen[z.Next(laengen.Length)]; a.Versatz = z.Next(2) == 0 ? 40 : 30; double l = z.Next(2300, 12000) / 10.0, b = z.Next(1000, 8000) / 10.0; var was = $"{l} × {b}, Diele {a.L}, Versatz {a.Versatz}";
            RenoVerlegung v = null!; var zeit = double.MaxValue; for (var lauf = 0; lauf < 5; lauf++) { var t = Stopwatch.GetTimestamp(); v = Renovieren.Verlegeplan(Raum(l, b), a)!; zeit = Math.Min(zeit, Stopwatch.GetElapsedTime(t).TotalMilliseconds); } zeiten.Add(zeit); // T-0824m: kürzester von fünf Läufen misst die Rechnung, nicht die Auslastung des PCs; Verlegeplan merkt sich nichts
            var alt = Vorher(l - 2, (int)Math.Ceiling((b - 2) / a.B - 1e-9), a.L, Math.Min(a.Versatz, a.L / 3));
            Assert.True(v.Stueck <= alt, $"{was}: {v.Stueck} statt {alt}"); if (v.Stueck < alt) besser++; Assert.Equal(v.Teile, Renovieren.Verlegeplan(Raum(l, b), a)!.Teile);
            if (v.Angaben.Any(x => x.Contains("nicht ganz einhalten")) || v.Teile.Any(q => q.B < Math.Min(40, a.L / 4) - 1e-6)) continue; // Ausnahmefall: unverändert wie vorher
            Nachgezaehlt(v, a, was); Assert.True(Renovieren.KleinsterVersatz(v) >= Math.Min(a.Versatz, a.L / 3) - 0.001, was);
        }
        // Grenze 50 ms × Lastfaktor (kleinere der beiden Vergleichsmessungen / Bezugswert, 1 … 4): nur Last, die vorher UND nachher da war, verlängert sie
        var refNach = Lastmessung.Reference(false); var faktor = Math.Clamp(Math.Min(refVor, refNach) / Lastmessung.BaseSingleMs, 1, Lastmessung.MaxFaktor);
        Assert.True(besser >= 40, $"nur {besser} von 400 sparsamer"); zeiten.Sort(); Assert.True(zeiten[^20] < 50 * faktor, $"95 % unter {zeiten[^20]:0.0} ms, längster {zeiten[^1]:0.0} ms – Grenze 50 ms × Lastfaktor {faktor:0.00} (Vergleich {refVor:0} / {refNach:0} ms)");
    }

    [Fact]
    public void Reststuecke_nur_nennen_wenn_es_welche_gibt()
    {
        var f = Renovieren.Neu("fliesen"); f.L = f.B = 50; f.Fuge = 0; Assert.DoesNotContain("Reststücke", Renovieren.Bedarf(Raum(300, 200, f))[0].Rechenweg[0]);
        var d = Renovieren.Neu("boden"); Assert.DoesNotContain("Reststücke", Renovieren.Bedarf(Raum(102, 59, d))[0].Rechenweg[0]);
    }

    [Fact]
    public void Kleber_und_fugen_erst_summieren_dann_runden()
    {
        RenoArbeit F(double l, double b) { var a = Renovieren.Neu("fliesen"); (a.L, a.B) = (l, b); return a; }
        var b = new RenoBuch { Raeume = [Raum(200, 200, F(60, 30)), Raum(200, 200, F(30, 30), F(20, 20))] }; b.Raeume[1].Id = "r2"; b.Raeume[1].Name = "Zwei"; var e = Renovieren.Einkauf(b);
        var k = Assert.Single(e, x => x.Material == "Fliesenkleber"); Assert.Equal(3 * 4 * 1.6, k.Menge, 6); Assert.Equal(1, k.Packungen.Sum(p => p.Anzahl)); Assert.Single(e, x => x.Material == "Fugenmörtel"); Assert.Equal(3, e.Count(x => x.Einheit == "Stück"));
    }

    [Fact]
    public void Packen_ist_wirklich_am_guenstigsten()
    {
        var z = new Random(823);
        for (var i = 0; i < 300; i++)
        {
            int n = z.Next(1, 5), menge = z.Next(1, 400); var p = Enumerable.Range(0, n).Select(_ => new RenoPackung { Inhalt = z.Next(1, 41), Preis = z.Next(1, 100) }).ToList();
            var k = new decimal[menge + 1]; for (var m = 1; m <= menge; m++) k[m] = p.Min(x => x.Preis + k[Math.Max(0, m - (int)x.Inhalt)]);
            var e = Renovieren.Packen(menge, p); Assert.True(e.Sum(x => x.Anzahl * x.Inhalt) >= menge); Assert.Equal(k[menge], e.Sum(x => x.Anzahl * x.Preis));
        }
        var ohne = Renovieren.Packen(13, [new() { Inhalt = 10 }, new() { Inhalt = 5 }, new() { Inhalt = 2.5 }]); Assert.Equal((15.0, 2), (ohne.Sum(x => x.Anzahl * x.Inhalt), ohne.Sum(x => x.Anzahl)));
        Assert.Equal(1_000_000, Renovieren.Packen(1e7, [new() { Inhalt = 10, Preis = 4 }, new() { Inhalt = 2.5, Preis = 3 }]).Sum(x => x.Anzahl)); Assert.NotEmpty(Renovieren.Packen(123.456, [new() { Inhalt = 1 / 3.0, Preis = 1 }, new() { Inhalt = 7.77, Preis = 5 }]));
    }

    [Fact]
    public void Raumkosten_ergeben_auf_den_cent_die_summe()
    {
        RenoArbeit F() { var a = Renovieren.Neu("farbe"); a.Packungen = [new() { Inhalt = 50, Preis = 100 }]; return a; }
        var b = new RenoBuch { Raeume = [.. Enumerable.Range(0, 3).Select(i => { var r = Raum(200, 150, F()); (r.Id, r.Name) = ("r" + i, "R" + i); return r; })] }; var k = Renovieren.Kosten(b); Assert.Equal(100m, k.Summe); Assert.Equal(k.Summe, k.JeRaum.Values.Sum()); Assert.All(k.JeRaum.Values, x => Assert.InRange(x, 33.33m, 33.34m));
    }

    [Fact]
    public void Kniestockwand_braucht_kurze_bahnen()
    {
        var r = Raum(600, 400, Renovieren.Neu("tapete")); (r.Schraegen, r.Knie, r.SchraegTiefe) = (1, 90, 150); var b = Renovieren.Bedarf(r)[0]; // 1400 cm: 27 Bahnen zu 2,60 m, 3 je Rolle = 9; 600 cm: 12 Bahnen zu 1,00 m, 10 je Rolle = 2
        Assert.Equal(11, b.Menge); Assert.Contains(b.Rechenweg, x => x.StartsWith("Kniestockwand: 6 m")); Assert.Contains(b.Rechenweg, x => x.Contains("Giebelwände")); r.Knie = 0; Assert.Equal(9, Renovieren.Bedarf(r)[0].Menge);
    }

    [Fact]
    public void Fertig_text_nennt_das_trocknen()
    {
        string T(params RenoArbeit[] a) => (string)(typeof(Renovieren).GetMethod("FertigText")?.Invoke(null, [Renovieren.Ablauf(new RenoBuch { Raeume = [Raum(400, 300, a)] }, new(2027, 3, 1))]) ?? "fehlt");
        Assert.Equal("Letzte Arbeit am 01.03.2027. Danach trocknet es noch, fertig ab 16.03.2027.", T(A("putz", "waende"))); Assert.Equal("Fertig am 01.03.2027.", T(A("boden", "boden"))); Assert.Contains("noch fehlt", T(A("tapete", "waende")));
    }
}
