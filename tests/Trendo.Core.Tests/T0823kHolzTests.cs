using Trendo.Core.Technik.Holz;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0823k: Befunde der Gegenprüfung zum Holzbau (R-B1, R-W1, R-W2). Der Nachbau der Säge hier kennt weder das Verfahren noch die Kontrolle in <see cref="Saege"/>.</summary>
public class T0823k_Holz
{
    static HolzTeil T(string n, double l, double b, int z, string faser, string art = "platte") => new() { Id = n, Name = n, L = l, B = b, D = 18, Anzahl = z, Material = "M", Faser = faser, Art = art };

    /// <summary>Legt die Tafel auf und sägt Schnitt für Schnitt. Gibt alle Stücke zurück, die am Ende auf dem Tisch liegen.</summary>
    static List<double[]> Saegen(HolzProjekt p, PlanTafel t)
    {
        var rand = t.Lager.Rest ? 0 : p.Besaeumen; var tisch = new List<double[]> { new[] { 0, 0, t.Lager.L, t.Lager.B } }; // links, unten, rechts, oben
        foreach (var c in Saege.Schnitte(p, t) ?? throw new InvalidOperationException("keine Schnittfolge"))
        {
            int a = c.Senkrecht ? 0 : 1, q = 1 - a; var stueck = Assert.Single(tisch, s => s[a] < c.Pos && c.Pos < s[a + 2] && s[q] < c.Bis - 0.1 && c.Von + 0.1 < s[q + 2]);
            Assert.Equal(stueck[q], c.Von, 1); Assert.Equal(stueck[q + 2], c.Bis, 1); // durchgehend, nicht nur ein Teil davon
            var vorn = rand > 0 && Math.Abs(c.Pos - rand) < 0.001; // erster Besäumschnitt: Das Blatt frisst den Rand, nicht die Platte
            tisch.Remove(stueck); double[] u = [.. stueck], v = [.. stueck]; u[a + 2] = vorn ? c.Pos - p.Saegeblatt : c.Pos; v[a] = vorn ? c.Pos : c.Pos + p.Saegeblatt;
            foreach (var s in new[] { u, v }) if (s[a + 2] - s[a] > 0.001) tisch.Add(s);
        }
        return tisch;
    }

    static void AllesDa(HolzProjekt p, ZuschnittPlan plan)
    {
        foreach (var t in plan.Tafeln)
        {
            var tisch = Saegen(p, t);
            void Nimm(string was, double w, double h) { var i = tisch.FindIndex(s => Math.Abs(s[2] - s[0] - w) < 0.1 && Math.Abs(s[3] - s[1] - h) < 0.1); Assert.True(i >= 0, $"Nach dem Sägen fehlt: {was} {w} × {h}"); tisch.RemoveAt(i); }
            foreach (var s in t.Stuecke) Nimm(s.Name, s.W, s.H);
            foreach (var r in t.Reste.Where(r => r.Brauchbar)) Nimm("Rest", r.W, r.H);
        }
    }

    [Fact]
    public void Ein_brett_laesst_den_gebuchten_rest_ganz()
    {
        var p = new HolzProjekt(); p.Teile.Add(T("Brett", 800, 300, 1, "laengs")); p.Lager.Add(new() { Id = "x", Name = "x", Material = "M", L = 2500, B = 1250, D = 18 });
        var plan = Saege.Rechnen(p); Assert.Contains(plan.Tafeln[0].Reste, r => Math.Floor(r.W) == 2480 && Math.Floor(r.H) == 926); AllesDa(p, plan);
        Saege.ResteInsLager(p, plan); Assert.Contains(p.Lager, l => l.Rest && l.L == 2480 && l.B == 926);
    }

    [Fact]
    public void Zufallsplaene_schnittfolge_liefert_teile_und_reste()
    {
        var z = new Random(823); var tafeln = 0; var reste = 0;
        for (var n = 0; n < 250; n++)
        {
            var p = new HolzProjekt { Saegeblatt = z.Next(0, 5) * 0.8, Besaeumen = z.Next(3) * 10, RestMin = z.Next(2) == 0 ? 150 : 40 }; var leiste = n % 5 == 4;
            for (var i = z.Next(1, 8); i > 0; i--) p.Teile.Add(T("t" + i, z.Next(60, 1200) + z.Next(10) / 10.0, leiste ? 40 : z.Next(40, 700), z.Next(1, 5), leiste ? "laengs" : Holz.Fasern[z.Next(3)], leiste ? "leiste" : "platte"));
            p.Lager.Add(new() { Id = "gross", Name = "gross", Art = leiste ? "leiste" : "platte", Material = "M", L = 2500, B = leiste ? 40 : 1250, D = 18 });
            p.Lager.Add(new() { Id = "rest", Name = "rest", Art = leiste ? "leiste" : "platte", Material = "M", L = 900, B = leiste ? 40 : 500, D = 18, Anzahl = 1, Rest = true });
            var plan = Saege.Rechnen(p); Assert.Empty(plan.Fehlend); Assert.Empty(Saege.Pruefen(p, plan)); AllesDa(p, plan);
            tafeln += plan.Tafeln.Count; reste += plan.Tafeln.Sum(t => t.Reste.Count(r => r.Brauchbar));
        }
        Assert.True(tafeln > 300 && reste > 300, $"{tafeln} Tafeln, {reste} Reste"); // der Test prüft wirklich etwas
    }

    /// <summary>Sollwerte aus dem 3D-Aufbau: Wo berühren sich die beiden Teile wirklich, wie lang ist die Fuge, und wie oft gibt es sie?</summary>
    [Theory]
    [InlineData("regal")]
    [InlineData("tisch")]
    [InlineData("kasten")]
    public void Loecher_reichen_ueber_die_echte_fuge(string art)
    {
        var p = Holz.Lesen(Holz.Vorlage(art)); Assert.NotEmpty(p.Verbindungen);
        foreach (var v in p.Verbindungen)
        {
            HolzTeil a = p.Teile.Single(t => t.Id == v.TeilA), b = p.Teile.Single(t => t.Id == v.TeilB); var fugen = new List<double>();
            foreach (var la in a.Lagen) foreach (var lb in b.Lagen)
            {
                var (x, y, w, dx, dy, dz) = Holz.Quader(a, la); var (x2, y2, w2, ex, ey, ez) = Holz.Quader(b, lb);
                double U(double p1, double l1, double p2, double l2) => Math.Round(Math.Min(p1 + l1, p2 + l2) - Math.Max(p1, p2), 1);
                double[] u = [U(x, dx, x2, ex), U(y, dy, y2, ey), U(w, dz, w2, ez)];
                if (u.Count(q => q == 0) == 1 && u.Count(q => q > 5) == 2) fugen.Add(u.Max());
            }
            var bohr = Verbinden.Rechnen(p, v); var lang = Assert.Single(fugen.Distinct());
            Assert.True(fugen.Count == v.Stoesse, $"{v.Name}: {fugen.Count} Fugen, gerechnet {v.Stoesse}");
            Assert.True(Math.Abs(bohr.Positionen[0] + bohr.Positionen[^1] - lang) < 0.2, $"{v.Name}: Fuge {lang} mm, Löcher {string.Join(" / ", bohr.Positionen)}");
        }
    }

    [Fact]
    public void Kastenboden_haengt_an_allen_vier_seiten()
    {
        var p = Holz.Lesen(Holz.Vorlage("kasten")); var boden = p.Teile.Single(t => t.Name == "Kastenboden"); var v = p.Verbindungen.Where(x => x.TeilA == boden.Id).ToList();
        Assert.Equal(["Kurzseite", "Langseite"], v.Select(x => p.Teile.Single(t => t.Id == x.TeilB).Name).Order());
        Assert.Equal([40, 170, 300, 430, 560], Verbinden.Rechnen(p, v.Single(x => x.Name.Contains("Lang"))).Positionen); // 520 frei, 4 Felder zu 130
        // Kurzseite 400 − 2 × 18 = 364: 284 frei, 2 Felder zu 142 → 3 Löcher. Schrauben: 2 × 5 + 2 × 3 = 16
        Assert.Equal([40, 182, 324], Verbinden.Rechnen(p, v.Single(x => x.Name.Contains("Kurz"))).Positionen);
        Assert.Equal("16 Stück", Assert.Single(Verbinden.Einkauf(p, Saege.Rechnen(p)), z => z.Was.StartsWith("Holzschraube", StringComparison.Ordinal)).Menge);
    }

    [Theory]
    [InlineData("1.200;300;18")]
    [InlineData("800;1.250;18")]
    public void Csv_lehnt_mehrdeutige_masse_ab(string masse)
    {
        var e = Assert.Throws<InvalidDataException>(() => Holz.CsvLesen("Name;Länge;Breite;Dicke\r\nBrett;" + masse)); Assert.Contains("Zeile 2", e.Message); Assert.Contains("nicht eindeutig", e.Message);
        Assert.Equal((1200, 300.5, 18), Holz.CsvLesen("Name;Länge;Breite;Dicke\r\nBrett;1200;300,5;18").Select(t => (t.L, t.B, t.D)).Single());
    }
}
