using Trendo.Core.Business;

namespace Trendo.Core.Technik.Holz;

/// <summary>Ein Stück auf einer Platte (mm ab linker unterer Ecke der ganzen Platte). Bei Leisten ist Y = 0 und H = Leistenbreite.</summary>
public sealed record PlanStueck(string TeilId, string Name, double X, double Y, double W, double H, bool Gedreht);
public sealed record PlanRest(double X, double Y, double W, double H, bool Brauchbar);
public sealed record PlanTafel(HolzLager Lager, List<PlanStueck> Stuecke, List<PlanRest> Reste)
{
    public double Nutzung => Stuecke.Sum(s => s.W * s.H) / (Lager.L * Lager.B);
    /// <summary>Schnittfolge aus derselben Teilung wie <see cref="Reste"/>. null nur bei Plänen, die nicht von <see cref="Saege.Rechnen"/> stammen.</summary>
    public List<PlanSchnitt>? Folge { get; init; }
}
/// <summary>Ein Sägeschnitt: bei <see cref="Senkrecht"/> quer zur Plattenlänge bei X = <see cref="Pos"/>, sonst längs bei Y = <see cref="Pos"/>.
/// Das Blatt läuft hinter der Linie, bei <see cref="Davor"/> (erster Besäumschnitt) davor.</summary>
public sealed record PlanSchnitt(int Nr, bool Senkrecht, double Pos, double Von, double Bis, bool Davor = false) { public double Laenge => Bis - Von; }
public sealed record ZuschnittPlan(List<PlanTafel> Tafeln, List<string> Fehlend)
{
    public double Nutzung => Tafeln.Count == 0 ? 0 : Tafeln.Sum(t => t.Stuecke.Sum(s => s.W * s.H)) / Tafeln.Sum(t => t.Lager.L * t.Lager.B);
}

/// <summary>T-0823b: Zuschnittplan für Platten (nur durchgehende Schnitte, also mit Tischkreissäge oder Plattensäge sägbar) und Leisten.
/// Eigenes Verfahren: mehrere Sortierungen und Teilungsregeln, der beste Plan gewinnt. <see cref="Pruefen"/> kontrolliert jeden Plan unabhängig davon.</summary>
public static class Saege
{
    const double Eps = 0.01;
    sealed record Stueck(HolzTeil Teil, double W, double H, bool Drehbar);
    /// <summary>Ein Stück Platte. Liegt ein Teil darin, trennen höchstens zwei Schnitte <see cref="Rechts"/> und <see cref="Oben"/> ab; sonst ist es ein Rest.</summary>
    sealed class Feld(double x, double y, double w, double h)
    {
        public double X => x; public double Y => y; public double W => w; public double H => h;
        public bool Belegt, QuerZuerst, SchnittQuer, SchnittLaengs; public double TeilW, TeilH; public Feld? Rechts, Oben;
    }

    public static ZuschnittPlan Rechnen(HolzProjekt p)
    {
        if (Holz.Problem(p) is { } g) throw new ArgumentException(g);
        var tafeln = new List<PlanTafel>(); var fehlend = new List<string>();
        foreach (var gr in p.Teile.GroupBy(t => (t.Art, Mat: t.Material.Trim().ToUpperInvariant(), D: Math.Round(t.D, 1), B: t.Art == "leiste" ? Math.Round(t.B, 1) : 0)))
        {
            var stuecke = new List<Stueck>();
            foreach (var t in gr)
            {
                var (l, b) = Holz.Zuschnitt(p, t);
                if (l < 1 || b < 1) { fehlend.Add($"{t.Name}: nach Abzug der Kanten bleibt kein Maß übrig."); continue; }
                var st = t.Art == "leiste" ? new Stueck(t, l, b, false) : t.Faser == "quer" ? new Stueck(t, b, l, false) : new Stueck(t, l, b, t.Faser == "egal");
                for (var i = 0; i < t.Anzahl; i++) stuecke.Add(st);
            }
            var lager = p.Lager.Where(l => gr.Any(t => Holz.Passt(l, t))).ToList();
            foreach (var zu in stuecke.Where(s => !lager.Any(l => PasstRein(p, l, s))).GroupBy(s => s.Teil).ToList())
            {
                fehlend.Add(lager.Count == 0 ? $"{zu.Key.Name}: keine passende Lagerware ({zu.Key.Material}, {Holz.Mm(zu.Key.D)} mm)." : $"{zu.Key.Name}: passt auf keine Platte oder Leiste im Lager ({Holz.Mm(zu.First().W)} × {Holz.Mm(zu.First().H)} mm).");
                stuecke.RemoveAll(s => s.Teil == zu.Key);
            }
            if (stuecke.Count == 0) continue;
            var best = gr.Key.Art == "leiste" ? Leisten(p, stuecke, lager) : Platten(p, stuecke, lager);
            tafeln.AddRange(best.Tafeln);
            foreach (var f in best.Offen.GroupBy(s => s.Teil)) fehlend.Add($"{f.Key.Name}: {f.Count()} Stück ohne Platz – die Lagerware reicht nicht.");
        }
        return new(tafeln, fehlend);
    }

    static double RandB(HolzProjekt p, HolzLager l) => l.Art == "leiste" ? 0 : p.Besaeumen;
    static bool PasstRein(HolzProjekt p, HolzLager l, Stueck s)
    {
        // Reststücke haben schon gesägte Kanten: kein Besäumen
        var r = l.Rest ? 0 : p.Besaeumen; double w = l.L - 2 * r, h = l.B - 2 * (l.Rest ? 0 : RandB(p, l));
        return s.W <= w + Eps && s.H <= h + Eps || s.Drehbar && s.H <= w + Eps && s.W <= h + Eps;
    }

    static (List<PlanTafel> Tafeln, List<Stueck> Offen) Platten(HolzProjekt p, List<Stueck> stuecke, List<HolzLager> lager)
    {
        Comparison<Stueck>[] folgen =
        [
            (a, b) => (b.W * b.H).CompareTo(a.W * a.H),
            (a, b) => Math.Max(b.W, b.H).CompareTo(Math.Max(a.W, a.H)),
            (a, b) => b.H != a.H ? b.H.CompareTo(a.H) : b.W.CompareTo(a.W),
            (a, b) => b.W != a.W ? b.W.CompareTo(a.W) : b.H.CompareTo(a.H),
            (a, b) => (b.W + b.H).CompareTo(a.W + a.H),
        ];
        (List<PlanTafel> T, List<Stueck> O)? best = null; (int, decimal, double, double) bw = default;
        foreach (var f in folgen)
        {
            var sort = stuecke.Select((s, i) => (s, i)).ToList(); sort.Sort((a, b) => f(a.s, b.s) is var c && c != 0 ? c : a.i.CompareTo(b.i));
            foreach (var teilung in new[] { 0, 1, 2, 3 })
                foreach (var wahl in new[] { 0, 1 })
                {
                    var r = Packen(p, [.. sort.Select(x => x.s)], lager, teilung, wahl);
                    var w = Wert(r.Tafeln, r.Offen.Count);
                    if (best is null || w.CompareTo(bw) < 0) { best = r; bw = w; }
                }
        }
        return best!.Value;
    }

    /// <summary>Kleiner ist besser: erst nichts offen, dann Kosten, dann gekaufte Fläche, dann möglichst ein großer Rest.</summary>
    static (int, decimal, double, double) Wert(List<PlanTafel> t, int offen) =>
        (offen, t.Where(x => !x.Lager.Rest).Sum(x => x.Lager.Preis), t.Where(x => !x.Lager.Rest).Sum(x => x.Lager.L * x.Lager.B), -t.SelectMany(x => x.Reste).Select(x => x.W * x.H).DefaultIfEmpty(0).Max());

    static (List<PlanTafel> Tafeln, List<Stueck> Offen) Packen(HolzProjekt p, List<Stueck> sort, List<HolzLager> lager, int teilung, int wahl)
    {
        var k = p.Saegeblatt; var tafeln = new List<(HolzLager L, List<PlanStueck> S, List<Feld> F, Feld Wurzel)>(); var offen = new List<Stueck>();
        var verbraucht = new Dictionary<string, int>();
        foreach (var s in sort)
        {
            if (Setzen(s)) continue;
            // neue Tafel: erst Reststücke (kleinste zuerst), dann die günstigste je Fläche, in die das Stück passt
            var l = lager.Where(x => PasstRein(p, x, s) && (x.Anzahl == 0 && !x.Rest || verbraucht.GetValueOrDefault(x.Id) < Math.Max(x.Anzahl, x.Rest ? 1 : 0)))
                .OrderBy(x => x.Rest ? 0 : 1).ThenBy(x => x.Rest ? x.L * x.B : 0).ThenBy(x => x.Preis / (decimal)(x.L * x.B)).ThenByDescending(x => x.L * x.B).FirstOrDefault();
            if (l is null) { offen.Add(s); continue; }
            verbraucht[l.Id] = verbraucht.GetValueOrDefault(l.Id) + 1;
            var r = l.Rest ? 0 : p.Besaeumen;
            var ganz = new Feld(r, r, l.L - 2 * r, l.B - 2 * r); tafeln.Add((l, [], [ganz], ganz));
            if (!Setzen(s)) offen.Add(s);
        }
        return ([.. tafeln.Select(t => new PlanTafel(t.L, t.S, [.. t.F.Where(f => f.W > 1 && f.H > 1).Select(f => new PlanRest(f.X, f.Y, f.W, f.H, Math.Min(f.W, f.H) >= p.RestMin))]) { Folge = Folge(p, t.L, t.Wurzel) })], offen);

        bool Setzen(Stueck s)
        {
            (int T, int F, double W, double H, bool D)? b = null; var bw = double.MaxValue;
            for (var ti = 0; ti < tafeln.Count; ti++)
                for (var fi = 0; fi < tafeln[ti].F.Count; fi++)
                    foreach (var dreh in s.Drehbar ? new[] { false, true } : [false])
                    {
                        var f = tafeln[ti].F[fi]; double w = dreh ? s.H : s.W, h = dreh ? s.W : s.H;
                        if (w > f.W + Eps || h > f.H + Eps) continue;
                        var wert = (wahl == 0 ? Math.Min(f.W - w, f.H - h) : f.W * f.H - w * h) + ti * 1e9; // volle Tafeln zuerst auffüllen
                        if (wert < bw) { bw = wert; b = (ti, fi, w, h, dreh); }
                    }
            if (b is not { } z) return false;
            var (_, st, felder, _) = tafeln[z.T]; var q = felder[z.F]; felder.RemoveAt(z.F);
            st.Add(new(s.Teil.Id, s.Teil.Name, q.X, q.Y, z.W, z.H, z.D));
            double rw = q.W - z.W - k, rh = q.H - z.H - k; // Rest schmaler als das Sägeblatt wird zu Spänen
            var querZuerst = teilung switch { 0 => rw > rh, 1 => rw <= rh, 2 => true, _ => false };
            q.Belegt = true; q.QuerZuerst = querZuerst; q.TeilW = z.W; q.TeilH = z.H; q.SchnittQuer = q.W - z.W > Eps; q.SchnittLaengs = q.H - z.H > Eps;
            if (rw > Eps) felder.Add(q.Rechts = new(q.X + z.W + k, q.Y, rw, querZuerst || !q.SchnittLaengs ? q.H : z.H));
            if (rh > Eps) felder.Add(q.Oben = new(q.X, q.Y + z.H + k, querZuerst && q.SchnittQuer ? z.W : q.W, rh));
            return true;
        }
    }

    static List<PlanSchnitt> Besaeumt(HolzLager l, double rx, double ry)
    {
        var r = new List<PlanSchnitt>();
        if (rx > 0) { r.Add(new(1, true, rx, 0, l.B, true)); r.Add(new(2, true, l.L - rx, 0, l.B)); }
        if (ry > 0) { r.Add(new(r.Count + 1, false, ry, rx, l.L - rx, true)); r.Add(new(r.Count + 1, false, l.B - ry, rx, l.L - rx)); }
        return r;
    }

    /// <summary>Schnittfolge aus der Teilung: erst besäumen, dann je Feld die beiden Schnitte, danach die abgetrennten Stücke.</summary>
    static List<PlanSchnitt> Folge(HolzProjekt p, HolzLager l, Feld wurzel)
    {
        var rand = l.Rest ? 0 : p.Besaeumen; var r = Besaeumt(l, rand, rand); var offen = new Stack<Feld>([wurzel]);
        while (offen.TryPop(out var f))
        {
            if (!f.Belegt) continue;
            void Quer() { if (f.SchnittQuer) r.Add(new(r.Count + 1, true, f.X + f.TeilW, f.Y, f.Y + (f.QuerZuerst || !f.SchnittLaengs ? f.H : f.TeilH))); }
            void Laengs() { if (f.SchnittLaengs) r.Add(new(r.Count + 1, false, f.Y + f.TeilH, f.X, f.X + (f.QuerZuerst && f.SchnittQuer ? f.TeilW : f.W))); }
            if (f.QuerZuerst) { Quer(); Laengs(); } else { Laengs(); Quer(); }
            if (f.Rechts is { } a) offen.Push(a);
            if (f.Oben is { } b) offen.Push(b);
        }
        return r;
    }

    static List<PlanSchnitt> LeisteFolge(HolzProjekt p, HolzLager l, List<PlanStueck> st, double ende)
    {
        var r = Besaeumt(l, l.Rest ? 0 : p.Besaeumen, 0);
        foreach (var s in st) if (ende - s.X - s.W > Eps) r.Add(new(r.Count + 1, true, s.X + s.W, 0, l.B));
        return r;
    }

    /// <summary>Leisten: längstes Stück zuerst in die Stange mit dem kleinsten passenden Rest. Besäumen heißt hier: beide Stangenenden kappen.</summary>
    static (List<PlanTafel> Tafeln, List<Stueck> Offen) Leisten(HolzProjekt p, List<Stueck> stuecke, List<HolzLager> lager)
    {
        var best = Packe(null);
        foreach (var l in lager.Where(x => !x.Rest)) { var r = Packe(l); if (Wert(r.Tafeln, r.Offen.Count).CompareTo(Wert(best.Tafeln, best.Offen.Count)) < 0) best = r; }
        return best;

        (List<PlanTafel> Tafeln, List<Stueck> Offen) Packe(HolzLager? zuerst)
        {
            var k = p.Saegeblatt; var st = new List<(HolzLager L, List<PlanStueck> S, double Pos, double Ende)>(); var offen = new List<Stueck>(); var verbraucht = new Dictionary<string, int>();
            foreach (var s in stuecke.OrderByDescending(x => x.W))
            {
                var i = -1; for (var j = 0; j < st.Count; j++) if (st[j].Ende - st[j].Pos >= s.W - Eps && (i < 0 || st[j].Ende - st[j].Pos < st[i].Ende - st[i].Pos)) i = j;
                if (i < 0)
                {
                    var l = lager.Where(x => PasstRein(p, x, s) && (x.Anzahl == 0 && !x.Rest || verbraucht.GetValueOrDefault(x.Id) < Math.Max(x.Anzahl, x.Rest ? 1 : 0)))
                        .OrderBy(x => x.Rest ? 0 : x == zuerst ? 1 : 2).ThenBy(x => x.Rest ? x.L : 0).ThenBy(x => x.Preis / (decimal)x.L).ThenByDescending(x => x.L).FirstOrDefault();
                    if (l is null) { offen.Add(s); continue; }
                    verbraucht[l.Id] = verbraucht.GetValueOrDefault(l.Id) + 1; var r = l.Rest ? 0 : p.Besaeumen;
                    st.Add((l, [], r, l.L - r)); i = st.Count - 1;
                }
                var z = st[i]; z.S.Add(new(s.Teil.Id, s.Teil.Name, z.Pos, 0, s.W, z.L.B, false)); st[i] = z with { Pos = z.Pos + s.W + k };
            }
            return ([.. st.Select(z => new PlanTafel(z.L, z.S, z.Ende - z.Pos > 1 ? [new(z.Pos, 0, z.Ende - z.Pos, z.L.B, z.Ende - z.Pos >= p.RestMin)] : []) { Folge = LeisteFolge(p, z.L, z.S, z.Ende) })], offen);
        }
    }

    // ---------------- Unabhängige Kontrolle ----------------

    /// <summary>Kontrolliert einen Plan ohne Wissen über das Verfahren: alles auf der Tafel, nichts überlappt, Sägeblatt passt dazwischen, jedes Teil genau so oft wie bestellt
    /// und im richtigen Maß, Maserung stimmt, Lagerware reicht, jede Tafel ist mit durchgehenden Schnitten sägbar. Leere Liste = in Ordnung.</summary>
    public static List<string> Pruefen(HolzProjekt p, ZuschnittPlan plan)
    {
        var f = new List<string>(); var zahl = new Dictionary<string, int>();
        for (var i = 0; i < plan.Tafeln.Count; i++)
        {
            var t = plan.Tafeln[i]; var wo = $"Tafel {i + 1}"; var r = t.Lager.Rest ? 0 : p.Besaeumen; var ry = t.Lager.Art == "leiste" ? 0 : r;
            foreach (var s in t.Stuecke)
            {
                zahl[s.TeilId] = zahl.GetValueOrDefault(s.TeilId) + 1;
                if (s.X < r - Eps || s.Y < ry - Eps || s.X + s.W > t.Lager.L - r + Eps || s.Y + s.H > t.Lager.B - ry + Eps) f.Add($"{wo}: „{s.Name}“ ragt über die nutzbare Fläche.");
                if (p.Teile.FirstOrDefault(x => x.Id == s.TeilId) is not { } teil) { f.Add($"{wo}: „{s.Name}“ steht nicht in der Stückliste."); continue; }
                if (!Holz.Passt(t.Lager, teil)) f.Add($"{wo}: „{s.Name}“ liegt auf dem falschen Material.");
                var (l, b) = Holz.Zuschnitt(p, teil); var laengs = Math.Abs(s.W - l) < Eps && Math.Abs(s.H - b) < Eps; var quer = Math.Abs(s.W - b) < Eps && Math.Abs(s.H - l) < Eps;
                if (!(teil.Art == "leiste" ? laengs : teil.Faser switch { "laengs" => laengs, "quer" => quer, _ => laengs || quer })) f.Add($"{wo}: „{s.Name}“ hat falsches Maß oder falsche Maserung.");
            }
            for (var a = 0; a < t.Stuecke.Count; a++) for (var b = a + 1; b < t.Stuecke.Count; b++)
                { var u = t.Stuecke[a]; var v = t.Stuecke[b]; if (u.X < v.X + v.W - Eps && v.X < u.X + u.W - Eps && u.Y < v.Y + v.H - Eps && v.Y < u.Y + u.H - Eps) f.Add($"{wo}: „{u.Name}“ und „{v.Name}“ überlappen."); }
            if (Schnitte(p, t) is not { } folge) f.Add($"{wo}: nicht mit durchgehenden Schnitten sägbar.");
            else if (Nachsaegen(p, t, folge) is { } fehler) f.Add($"{wo}: {fehler}");
        }
        foreach (var t in p.Teile) if (zahl.GetValueOrDefault(t.Id) != t.Anzahl) f.Add($"„{t.Name}“: {zahl.GetValueOrDefault(t.Id)} von {t.Anzahl} Stück im Plan.");
        foreach (var g in plan.Tafeln.GroupBy(t => t.Lager.Id)) { var l = g.First().Lager; var max = l.Rest ? Math.Max(1, l.Anzahl) : l.Anzahl; if (max > 0 && g.Count() > max) f.Add($"„{l.Name}“: {g.Count()} gebraucht, {max} vorhanden."); }
        return f;
    }

    /// <summary>Führt die Schnittfolge aus: Jeder Schnitt muss ein vorhandenes Stück ganz durchtrennen, am Ende müssen alle Teile und alle gemeldeten Reste da sein. null = in Ordnung.</summary>
    static string? Nachsaegen(HolzProjekt p, PlanTafel t, List<PlanSchnitt> folge)
    {
        const double e = 0.05; var da = new List<(double X0, double Y0, double X1, double Y1)> { (0, 0, t.Lager.L, t.Lager.B) };
        foreach (var c in folge)
        {
            var i = da.FindIndex(q => c.Senkrecht ? c.Pos > q.X0 && c.Pos < q.X1 && Math.Abs(q.Y0 - c.Von) < e && Math.Abs(q.Y1 - c.Bis) < e : c.Pos > q.Y0 && c.Pos < q.Y1 && Math.Abs(q.X0 - c.Von) < e && Math.Abs(q.X1 - c.Bis) < e);
            if (i < 0) return $"Schnitt {c.Nr} geht nicht durch ein ganzes Stück.";
            var s = da[i]; da.RemoveAt(i); double a = c.Davor ? c.Pos - p.Saegeblatt : c.Pos, b = c.Davor ? c.Pos : c.Pos + p.Saegeblatt;
            if (c.Senkrecht) { if (a > s.X0) da.Add(s with { X1 = a }); if (b < s.X1) da.Add(s with { X0 = b }); }
            else { if (a > s.Y0) da.Add(s with { Y1 = a }); if (b < s.Y1) da.Add(s with { Y0 = b }); }
        }
        foreach (var (name, x, y, w, h) in t.Stuecke.Select(s => ($"„{s.Name}“", s.X, s.Y, s.W, s.H)).Concat(t.Reste.Select(r => ($"der Rest {Holz.Mm(r.W)} × {Holz.Mm(r.H)}", r.X, r.Y, r.W, r.H))))
        {
            var i = da.FindIndex(q => Math.Abs(q.X0 - x) < e && Math.Abs(q.Y0 - y) < e && Math.Abs(q.X1 - x - w) < e && Math.Abs(q.Y1 - y - h) < e);
            if (i < 0) return $"Nach dem Sägen fehlt {name}.";
            da.RemoveAt(i);
        }
        return null;
    }

    /// <summary>Schnittfolge einer Tafel. Gerechnete Pläne bringen sie mit (gleiche Teilung wie die Reste); sonst wird sie aus den Positionen hergeleitet. null = so nicht sägbar.</summary>
    public static List<PlanSchnitt>? Schnitte(HolzProjekt p, PlanTafel t)
    {
        if (t.Folge is { } fertig) return fertig;
        var leiste = t.Lager.Art == "leiste"; double rx = t.Lager.Rest ? 0 : p.Besaeumen, ry = leiste ? 0 : rx;
        var r = Besaeumt(t.Lager, rx, ry);
        void S(bool senk, double pos, double von, double bis, bool davor = false) => r.Add(new(r.Count + 1, senk, pos, von, bis, davor));
        return Teilen([.. t.Stuecke], rx, ry, t.Lager.L - rx, t.Lager.B - ry) ? r : null;

        bool Teilen(List<PlanStueck> st, double x0, double y0, double x1, double y1)
        {
            if (st.Count == 0) return true;
            if (st.Count == 1)
            {
                var s = st[0];
                // ein Stück freisägen: Reste nur abschneiden, wo noch Material steht
                if (s.X - x0 > Eps) { S(true, s.X, y0, y1, true); x0 = s.X; }
                if (x1 - s.X - s.W > Eps) { S(true, s.X + s.W, y0, y1); x1 = s.X + s.W; }
                if (s.Y - y0 > Eps) { S(false, s.Y, x0, x1, true); y0 = s.Y; }
                if (y1 - s.Y - s.H > Eps) S(false, s.Y + s.H, x0, x1);
                return true;
            }
            foreach (var senk in new[] { true, false })
            {
                double A(PlanStueck s) => senk ? s.X : s.Y; double E(PlanStueck s) => senk ? s.X + s.W : s.Y + s.H;
                var sort = st.OrderBy(A).ToList(); var ende = E(sort[0]);
                for (var i = 1; i < sort.Count; i++)
                {
                    if (A(sort[i]) - ende >= p.Saegeblatt - Eps && A(sort[i]) >= ende - Eps)
                    {
                        S(senk, ende, senk ? y0 : x0, senk ? y1 : x1); var ab = ende + p.Saegeblatt;
                        return senk ? Teilen(sort[..i], x0, y0, ende, y1) && Teilen(sort[i..], ab, y0, x1, y1) : Teilen(sort[..i], x0, y0, x1, ende) && Teilen(sort[i..], x0, ab, x1, y1);
                    }
                    ende = Math.Max(ende, E(sort[i]));
                }
            }
            return false;
        }
    }

    /// <summary>Brauchbare Reste als Lagerware übernehmen; verbrauchte Reststücke und verbrauchte Vorräte gehen ab. Gibt die Zahl der neuen Reste zurück.</summary>
    public static int ResteInsLager(HolzProjekt p, ZuschnittPlan plan)
    {
        var neu = plan.Tafeln.SelectMany(t => t.Reste.Where(r => r.Brauchbar).Select(r => new HolzLager { Id = BizJson.NewId("l"), Name = $"Rest {t.Lager.Material} {Holz.Mm(Math.Floor(r.W))} × {Holz.Mm(Math.Floor(r.H))}", Art = t.Lager.Art, Material = t.Lager.Material, L = Math.Floor(r.W), B = t.Lager.Art == "leiste" ? t.Lager.B : Math.Floor(r.H), D = t.Lager.D, Anzahl = 1, Rest = true })).ToList();
        foreach (var g in plan.Tafeln.GroupBy(t => t.Lager.Id))
            if (p.Lager.FirstOrDefault(l => l.Id == g.Key) is { } l && (l.Rest || l.Anzahl > 0)) { l.Anzahl = Math.Max(l.Anzahl, 1) - g.Count(); if (l.Anzahl <= 0) p.Lager.Remove(l); }
        if (p.Lager.Count + neu.Count > Holz.MaxLager) throw new InvalidOperationException($"Das Lager fasst höchstens {Holz.MaxLager} Einträge. Lösch erst alte Reste.");
        p.Lager.AddRange(neu);
        return neu.Count;
    }
}
