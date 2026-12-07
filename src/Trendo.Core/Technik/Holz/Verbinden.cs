using Trendo.Core.Business;

namespace Trendo.Core.Technik.Holz;

/// <summary>Bohrmaße eines Stoßes. <see cref="Positionen"/> = Abstand der Lochmitten vom Anfang des Stoßes (mm).</summary>
public sealed record Bohrmass(string Mittel, double BohrerFlaeche, double TiefeFlaeche, double BohrerStirn, double TiefeStirn, List<double> Positionen, List<string> Warnungen);

public sealed record EinkaufZeile(string Was, string Menge, decimal Preis, string Art);

/// <summary>T-0823b: Dübel und Schrauben mit Bohrmaßen und die Einkaufsliste. Jede Regel nennt ihre Quelle (<see cref="Quellen"/>); was nur eine Trendo-Vorgabe ist, heißt auch so.</summary>
public static class Verbinden
{
    public static readonly (string Regel, string Quelle)[] Quellen =
    [
        ("Dübel: Durchmesser ein Drittel bis die Hälfte der Holzdicke an der Stirnseite; Loch in der Fläche etwa 3 mm flacher als das Holz dick ist.", "Fine Woodworking, „James Krenov’s dowel joint“, Abruf 07.12.2026"),
        ("Dübel: Bohrer genau so dick wie der Dübel, beide Löcher zusammen 2 bis 3 mm tiefer als der Dübel lang ist (Platz für Leim).", "hausjournal.net, „Holzdübel bohren“, Abruf 07.12.2026"),
        ("Schraube: Vorbohren mit etwa 70 % des Kerndurchmessers in Weichholz und 90 % in Hartholz.", "USDA Forest Products Laboratory, Wood Handbook FPL-GTR-190 (2010), Kapitel 8"),
        ("Kerndurchmesser 0,6 × Schraubendurchmesser, Randabstand 40 mm und Lochabstand 160 mm.", "Trendo-Vorgabe zum Ändern, keine Norm"),
    ];

    static readonly (double D, double L)[] Duebel = [(6, 30), (8, 40), (10, 40), (12, 60)];
    static readonly double[] SchraubenLaengen = [20, 25, 30, 35, 40, 45, 50, 60, 70, 80, 90, 100, 120];

    /// <summary>Lochmitten über die Stoßlänge: Rand an beiden Enden, dazwischen gleichmäßig und höchstens <paramref name="abstand"/> auseinander. Ein schmaler Stoß bekommt ein Loch in der Mitte.</summary>
    public static List<double> Verteilen(double stoss, double rand, double abstand)
    {
        var frei = stoss - 2 * rand;
        if (frei < 20) { var r = stoss / 4; return stoss >= 60 ? [Math.Round(r, 1), Math.Round(stoss - r, 1)] : [Math.Round(stoss / 2, 1)]; }
        var n = Math.Max(2, (int)Math.Ceiling(frei / abstand - 1e-9) + 1);
        return [.. Enumerable.Range(0, n).Select(i => Math.Round(rand + i * frei / (n - 1), 1))];
    }

    public static Bohrmass Rechnen(HolzProjekt p, HolzVerbindung v)
    {
        var a = p.Teile.FirstOrDefault(t => t.Id == v.TeilA) ?? throw new ArgumentException("Wähl zuerst das Teil, in dessen Fläche gebohrt wird.");
        var b = p.Teile.FirstOrDefault(t => t.Id == v.TeilB) ?? throw new ArgumentException("Wähl zuerst das Teil, in dessen Stirnseite gebohrt wird.");
        if (Holz.Problem(v) is { } g) throw new ArgumentException(g);
        var w = new List<string>(); var pos = Verteilen(v.Laengs ? b.L : b.B, v.Rand, v.Abstand); var tief = v.Laengs ? b.B : b.L; // Holz hinter der gebohrten Kante
        if (v.Art == "duebel")
        {
            var d = v.D > 0 ? v.D : Duebel.Where(x => x.D >= b.D / 3 - 0.01 && x.D <= b.D / 2 + 0.01).Select(x => x.D).DefaultIfEmpty(b.D < 18 ? 6 : 12).Max();
            var l = v.Laenge > 0 ? v.Laenge : Duebel.OrderBy(x => Math.Abs(x.D - d)).First().L;
            if (d > b.D / 2 + 0.01) w.Add($"Dübel {Holz.Mm(d)} mm ist dicker als die halbe Holzdicke ({Holz.Mm(b.D)} mm) – die Stirnseite kann reißen.");
            else if (d < b.D / 3 - 0.01) w.Add($"Dübel {Holz.Mm(d)} mm ist dünner als ein Drittel der Holzdicke ({Holz.Mm(b.D)} mm).");
            var tf = Math.Floor(Math.Min(l / 2 + 1, a.D - 3)); var ts = l + 2 - tf;
            if (tf < 5) w.Add("Das Teil ist zu dünn für Dübel in der Fläche. Nimm Schrauben oder dickeres Holz.");
            if (ts > tief / 2) w.Add($"Das Loch in der Stirnseite ({Holz.Mm(ts)} mm) ist tiefer als das halbe Teil.");
            return new($"Holzdübel {Holz.Mm(d)} × {Holz.Mm(l)} mm", d, Math.Max(0, tf), d, ts, pos, w);
        }
        var sd = v.D > 0 ? v.D : b.D >= 25 ? 5 : b.D >= 18 ? 4 : 3.5;
        var sl = v.Laenge > 0 ? v.Laenge : SchraubenLaengen.Where(x => x >= a.D * 2.5).DefaultIfEmpty(120).First();
        var kern = v.Kern > 0 ? v.Kern : 0.6 * sd;
        if (kern >= sd) throw new ArgumentException("Der Kerndurchmesser muss kleiner sein als die Schraube.");
        if (sl <= a.D + 5) w.Add($"Die Schraube ({Holz.Mm(sl)} mm) ist zu kurz: das erste Teil ist schon {Holz.Mm(a.D)} mm dick.");
        if (sl - a.D > tief) w.Add("Die Schraube kommt auf der anderen Seite heraus.");
        if (sd > b.D / 3 + 0.01) w.Add($"Schraube {Holz.Mm(sd)} mm ist dick für eine {Holz.Mm(b.D)} mm starke Stirnseite – auf jeden Fall vorbohren.");
        return new($"Holzschraube {Holz.Mm(sd)} × {Holz.Mm(sl)} mm", sd, a.D, Math.Round(kern * (v.Hartholz ? 0.9 : 0.7), 1), Math.Max(0, sl - a.D), pos, w);
    }

    /// <summary>Einkaufsliste: gekaufte Platten und Leisten aus dem Zuschnittplan, Kante mit 10 % Zugabe, Dübel, Schrauben, Beschläge. Preise stammen nur von der Person.</summary>
    public static List<EinkaufZeile> Einkauf(HolzProjekt p, ZuschnittPlan plan)
    {
        var r = new List<EinkaufZeile>();
        foreach (var g in plan.Tafeln.Where(t => !t.Lager.Rest).GroupBy(t => t.Lager.Id))
        { var l = g.First().Lager; r.Add(new($"{l.Name} ({Holz.Mm(l.L)} × {Holz.Mm(l.B)} × {Holz.Mm(l.D)} mm)", $"{g.Count()} Stück", g.Count() * l.Preis, l.Art == "leiste" ? "Leiste" : "Platte")); }
        if (Holz.KantenMeter(p) is > 0 and var m) { var mk = Math.Ceiling(m * 1.1 * 10) / 10; r.Add(new("Kantenumleimer (mit 10 % Zugabe)", $"{Holz.Mm(mk)} m", Math.Round((decimal)mk * p.KantenPreis, 2), "Kante")); }
        var mittel = new Dictionary<string, int>(); var leim = false;
        foreach (var v in p.Verbindungen)
        {
            if (p.Teile.All(t => t.Id != v.TeilA) || p.Teile.All(t => t.Id != v.TeilB)) continue;
            var b = Rechnen(p, v); mittel[b.Mittel] = mittel.GetValueOrDefault(b.Mittel) + b.Positionen.Count * v.Stoesse; leim |= v.Art == "duebel";
        }
        foreach (var (k, n) in mittel) r.Add(new(k, $"{n} Stück", n * (k.StartsWith("Holzd", StringComparison.Ordinal) ? p.DuebelPreis : p.SchraubenPreis), "Verbindung"));
        if (leim) r.Add(new("Holzleim", "nach Bedarf", 0, "Verbindung"));
        foreach (var b in p.Beschlaege) r.Add(new(b.Name, $"{b.Anzahl} Stück", b.Anzahl * b.Preis, "Beschlag"));
        return r;
    }
}
