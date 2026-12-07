using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;
using Trendo.Core.Sys;

namespace Trendo.Core.Technik.Holz;

/// <summary>Platz eines Teils im Möbel (mm, Z oben). <see cref="Achsen"/> nennt, entlang welcher Raumachse Länge, Breite und Dicke liegen (z. B. „ZYX“ = Länge senkrecht).</summary>
public sealed class HolzLage
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
    public string Achsen { get; set; } = "XYZ";
}

/// <summary>Teil der Stückliste. Maße sind Fertigmaße in mm; die Länge läuft bei Platten mit Maserung in Faserrichtung.</summary>
public sealed class HolzTeil
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Gruppe { get; set; } = "";
    /// <summary>„platte“ oder „leiste“.</summary>
    public string Art { get; set; } = "platte";
    public string Material { get; set; } = "";
    public int Anzahl { get; set; } = 1;
    public double L { get; set; }
    public double B { get; set; }
    public double D { get; set; }
    /// <summary>„laengs“ (Maserung in Längsrichtung), „quer“ oder „egal“ (Teil darf gedreht werden).</summary>
    public string Faser { get; set; } = "laengs";
    public bool KanteL1 { get; set; }
    public bool KanteL2 { get; set; }
    public bool KanteB1 { get; set; }
    public bool KanteB2 { get; set; }
    public List<HolzLage> Lagen { get; set; } = [];
}

/// <summary>Lagerware: Platte oder Leiste. <see cref="Anzahl"/> 0 = beliebig viele kaufen. Bei Platten läuft die Maserung in Längsrichtung.</summary>
public sealed class HolzLager
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Art { get; set; } = "platte";
    public string Material { get; set; } = "";
    public double L { get; set; }
    public double B { get; set; }
    public double D { get; set; }
    public int Anzahl { get; set; }
    public decimal Preis { get; set; }
    /// <summary>Reststück: wird zuerst verbraucht und kostet nichts.</summary>
    public bool Rest { get; set; }
}

public sealed class HolzVerbindung
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>„duebel“ oder „schraube“.</summary>
    public string Art { get; set; } = "duebel";
    /// <summary>Teil, in dessen Fläche gebohrt wird (Seite).</summary>
    public string TeilA { get; set; } = "";
    /// <summary>Teil, in dessen Stirnseite gebohrt wird (Boden).</summary>
    public string TeilB { get; set; } = "";
    /// <summary>Der Stoß läuft an der Längskante von Teil B entlang (Kastenboden unter einer Seite) statt an der kurzen Stirnseite.</summary>
    public bool Laengs { get; set; }
    /// <summary>Wie oft dieser Stoß im Möbel vorkommt.</summary>
    public int Stoesse { get; set; } = 1;
    /// <summary>Durchmesser in mm; 0 = Vorschlag.</summary>
    public double D { get; set; }
    /// <summary>Länge in mm; 0 = Vorschlag.</summary>
    public double Laenge { get; set; }
    /// <summary>Kerndurchmesser der Schraube in mm; 0 = Schätzung 0,6 × Durchmesser.</summary>
    public double Kern { get; set; }
    public bool Hartholz { get; set; }
    public double Rand { get; set; } = 40;
    public double Abstand { get; set; } = 160;
}

public sealed class HolzBeschlag
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Anzahl { get; set; } = 1;
    public decimal Preis { get; set; }
}

public sealed class HolzProjekt
{
    public string Name { get; set; } = "Neues Werkstück";
    public List<HolzTeil> Teile { get; set; } = [];
    public List<HolzLager> Lager { get; set; } = [];
    public List<HolzVerbindung> Verbindungen { get; set; } = [];
    public List<HolzBeschlag> Beschlaege { get; set; } = [];
    public double Saegeblatt { get; set; } = 3.2;
    public double Besaeumen { get; set; } = 10;
    /// <summary>Dicke des Kantenumleimers in mm – wird vom Zuschnittmaß abgezogen.</summary>
    public double KantenDicke { get; set; }
    public decimal KantenPreis { get; set; }
    public decimal DuebelPreis { get; set; }
    public decimal SchraubenPreis { get; set; }
    /// <summary>Reste ab dieser kurzen und langen Seite (mm) gelten als brauchbar.</summary>
    public double RestMin { get; set; } = 150;
    public string Notiz { get; set; } = "";
}

/// <summary>T-0823b: Werkstücke aus Teilen – lesen, prüfen, Vorlagen, Zuschnittmaß. Vorbilder nur nach Arbeitsweise: CutList Optimizer, SketchList 3D, MaxCut, OpenCutList.</summary>
public static partial class Holz
{
    public const int MaxTeile = 200, MaxStueck = 600, MaxLager = 60;
    public const double MaxMass = 10_000;
    public const string Hinweis = "Überschlag für Möbel und Hobby. Tragende Teile (Decken, Treppen, Geländer, schwere Wandlasten) gehören in Fachhand.";
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public static readonly string[] Fasern = ["laengs", "quer", "egal"];
    public static string FaserName(string f) => f switch { "laengs" => "längs", "quer" => "quer", _ => "egal" };
    public static string Mm(double v) => v.ToString("0.#", De);

    public static JsonObject Json(HolzProjekt p) => BizJson.To(p);

    /// <summary>Streng lesen: Kennungen absichern, Maße und Mengen prüfen. Kaputte Daten werfen – sie werden nie leer geöffnet.</summary>
    public static HolzProjekt Lesen(JsonNode? n)
    {
        var p = BizJson.From<HolzProjekt>(n);
        if (p.Teile is null || p.Lager is null || p.Verbindungen is null || p.Beschlaege is null || p.Name is null || p.Notiz is null
            || p.Teile.Any(t => t?.Lagen is null || t.Lagen.Any(l => l is null) || t.Name is null || t.Material is null || t.Gruppe is null)
            || p.Lager.Any(l => l?.Name is null || l.Material is null) || p.Verbindungen.Any(v => v?.TeilA is null || v.TeilB is null || v.Name is null) || p.Beschlaege.Any(b => b?.Name is null))
            throw new BizDatenException("Im gespeicherten Werkstück fehlen Angaben. Trendo hat nichts überschrieben.");
        foreach (var t in p.Teile) t.Id = DokumentIds.Sicher(t.Id);
        foreach (var l in p.Lager) l.Id = DokumentIds.Sicher(l.Id);
        foreach (var v in p.Verbindungen) { v.Id = DokumentIds.Sicher(v.Id); v.TeilA = v.TeilA.Length == 0 ? "" : DokumentIds.Sicher(v.TeilA); v.TeilB = v.TeilB.Length == 0 ? "" : DokumentIds.Sicher(v.TeilB); }
        foreach (var b in p.Beschlaege) b.Id = DokumentIds.Sicher(b.Id);
        if (Problem(p) is { } g) throw new BizDatenException(g);
        return p;
    }

    /// <summary>Maß oder Anzahl aus Text. „1.200“ ist nicht eindeutig und wird wie bei <see cref="Haus.HausZahl"/> abgelehnt statt als 1,2 gelesen.</summary>
    public static double Zahl(string? text, string was)
    {
        var s = (text ?? "").Trim();
        if (Regex.IsMatch(s, @"^[-+]?[1-9][0-9]{0,2}\.[0-9]{3}$")) throw new ArgumentException($"{was}: „{s}“ ist nicht eindeutig – bitte {s.Replace(".", "")} oder {s.Replace('.', ',')} schreiben.");
        return BizJson.TryBetrag(s, out var v) ? (double)v : throw new ArgumentException($"{was}: bitte eine Zahl eintragen, z. B. 1200 oder 12,5.");
    }

    static bool Mass(double v) => double.IsFinite(v) && v is >= 1 and <= MaxMass;

    public static string? Problem(HolzTeil t)
    {
        if (string.IsNullOrWhiteSpace(t.Name)) return "Jedes Teil braucht einen Namen.";
        if (t.Art is not ("platte" or "leiste")) return $"„{t.Name}“: Art muss Platte oder Leiste sein.";
        if (!Fasern.Contains(t.Faser)) return $"„{t.Name}“: Maserung muss längs, quer oder egal sein.";
        if (!Mass(t.L) || !Mass(t.B) || !Mass(t.D)) return $"„{t.Name}“: Länge, Breite und Dicke müssen zwischen 1 und {MaxMass:0} mm liegen.";
        if (t.Anzahl is < 1 or > 500) return $"„{t.Name}“: Anzahl 1 bis 500.";
        if (t.Lagen.Count > 500 || t.Lagen.Any(l => !double.IsFinite(l.X + l.Y + l.Z) || Math.Abs(l.X) > 1e5 || Math.Abs(l.Y) > 1e5 || Math.Abs(l.Z) > 1e5 || string.Concat((l.Achsen ?? "").Order()) != "XYZ")) return $"„{t.Name}“: Die Lage im Möbel ist ungültig.";
        return null;
    }

    public static string? Problem(HolzLager l)
    {
        if (string.IsNullOrWhiteSpace(l.Name)) return "Jede Platte oder Leiste im Lager braucht einen Namen.";
        if (l.Art is not ("platte" or "leiste")) return $"„{l.Name}“: Art muss Platte oder Leiste sein.";
        if (!Mass(l.L) || !Mass(l.B) || !Mass(l.D)) return $"„{l.Name}“: Maße müssen zwischen 1 und {MaxMass:0} mm liegen.";
        if (l.Anzahl is < 0 or > 500) return $"„{l.Name}“: Anzahl 0 (beliebig) bis 500.";
        if (l.Preis is < 0 or > 100_000) return $"„{l.Name}“: Der Preis passt nicht.";
        return null;
    }

    public static string? Problem(HolzVerbindung v)
    {
        if (v.Art is not ("duebel" or "schraube")) return "Verbindung: nur Dübel oder Schraube.";
        if (v.Stoesse is < 1 or > 500) return "Verbindung: Anzahl der Stöße 1 bis 500.";
        if (new[] { v.D, v.Laenge, v.Kern }.Any(x => !double.IsFinite(x) || x is < 0 or > 300)) return "Verbindung: Durchmesser und Länge 0 (Vorschlag) bis 300 mm.";
        if (!double.IsFinite(v.Rand + v.Abstand) || v.Rand is < 5 or > 500 || v.Abstand is < 20 or > 1000) return "Verbindung: Randabstand 5 bis 500 mm, Abstand 20 bis 1000 mm.";
        return null;
    }

    public static string? Problem(HolzProjekt p)
    {
        if (p.Teile.Count > MaxTeile) return $"Höchstens {MaxTeile} verschiedene Teile.";
        if (p.Teile.Sum(t => (long)t.Anzahl) > MaxStueck) return $"Höchstens {MaxStueck} Stücke je Werkstück.";
        if (p.Lager.Count > MaxLager) return $"Höchstens {MaxLager} Einträge im Lager.";
        if (p.Verbindungen.Count > 200 || p.Beschlaege.Count > 200) return "Höchstens 200 Verbindungen und 200 Beschläge.";
        if (!double.IsFinite(p.Saegeblatt) || p.Saegeblatt is < 0 or > 20) return "Sägeblattbreite: 0 bis 20 mm.";
        if (!double.IsFinite(p.Besaeumen) || p.Besaeumen is < 0 or > 100) return "Besäumschnitt: 0 bis 100 mm.";
        if (p.Besaeumen > 0 && p.Besaeumen < p.Saegeblatt) return "Besäumschnitt: 0 oder mindestens so breit wie das Sägeblatt.";
        if (!double.IsFinite(p.KantenDicke) || p.KantenDicke is < 0 or > 10) return "Kantendicke: 0 bis 10 mm.";
        if (!double.IsFinite(p.RestMin) || p.RestMin is < 10 or > 5000) return "Brauchbarer Rest: 10 bis 5000 mm.";
        if (p.KantenPreis < 0 || p.DuebelPreis < 0 || p.SchraubenPreis < 0) return "Preise dürfen nicht negativ sein.";
        if (p.Beschlaege.FirstOrDefault(b => string.IsNullOrWhiteSpace(b.Name) || b.Anzahl is < 1 or > 5000 || b.Preis is < 0 or > 100_000) is not null) return "Beschlag: Name, Anzahl 1 bis 5000 und Preis ab 0.";
        return p.Teile.Select(Problem).Concat(p.Lager.Select(Problem)).Concat(p.Verbindungen.Select(Problem)).FirstOrDefault(x => x is not null);
    }

    /// <summary>Zuschnittmaß = Fertigmaß minus Kantenumleimer. Kanten an den Breitseiten verkürzen die Länge, Kanten an den Längsseiten die Breite.</summary>
    public static (double L, double B) Zuschnitt(HolzProjekt p, HolzTeil t) => t.Art == "leiste" ? (t.L, t.B) :
        (t.L - ((t.KanteB1 ? 1 : 0) + (t.KanteB2 ? 1 : 0)) * p.KantenDicke, t.B - ((t.KanteL1 ? 1 : 0) + (t.KanteL2 ? 1 : 0)) * p.KantenDicke);

    /// <summary>Kantenumleimer in Metern für das ganze Werkstück (ohne Zugabe).</summary>
    public static double KantenMeter(HolzProjekt p) => p.Teile.Where(t => t.Art == "platte").Sum(t => t.Anzahl * (((t.KanteL1 ? 1 : 0) + (t.KanteL2 ? 1 : 0)) * t.L + ((t.KanteB1 ? 1 : 0) + (t.KanteB2 ? 1 : 0)) * t.B)) / 1000;

    public static string KantenText(HolzTeil t) { var l = (t.KanteL1 ? 1 : 0) + (t.KanteL2 ? 1 : 0); var b = (t.KanteB1 ? 1 : 0) + (t.KanteB2 ? 1 : 0); return l + b == 0 ? "–" : string.Join(" + ", new[] { l > 0 ? $"{l}× lang" : "", b > 0 ? $"{b}× kurz" : "" }.Where(x => x.Length > 0)); }

    /// <summary>Quader eines Teils im Raum (mm).</summary>
    public static (double X, double Y, double Z, double Dx, double Dy, double Dz) Quader(HolzTeil t, HolzLage l)
    {
        double M(char a) => l.Achsen.IndexOf(a) switch { 0 => t.L, 1 => t.B, _ => t.D };
        return (l.X, l.Y, l.Z, M('X'), M('Y'), M('Z'));
    }

    /// <summary>Alle Stücke im Raum. Stücke ohne Lage (selbst ergänzt) stehen nebeneinander rechts vom Möbel, damit nichts unsichtbar fehlt.</summary>
    public static List<(HolzTeil Teil, double X, double Y, double Z, double Dx, double Dy, double Dz, bool Frei)> Aufbau(HolzProjekt p)
    {
        var r = new List<(HolzTeil, double, double, double, double, double, double, bool)>();
        double rand = 0;
        foreach (var t in p.Teile) foreach (var l in t.Lagen.Take(t.Anzahl)) { var q = Quader(t, l); r.Add((t, q.X, q.Y, q.Z, q.Dx, q.Dy, q.Dz, false)); rand = Math.Max(rand, q.X + q.Dx); }
        if (r.Count > 0) rand += 200;
        foreach (var t in p.Teile) for (var i = t.Lagen.Count; i < t.Anzahl; i++) { r.Add((t, rand, 0, 0, t.B, t.L, t.D, true)); rand += t.B + 60; }
        return r;
    }

    public static (double B, double T, double H) Aussen(HolzProjekt p)
    {
        var a = Aufbau(p).Where(x => !x.Frei).ToList();
        return a.Count == 0 ? (0, 0, 0) : (a.Max(x => x.X + x.Dx) - a.Min(x => x.X), a.Max(x => x.Y + x.Dy) - a.Min(x => x.Y), a.Max(x => x.Z + x.Dz) - a.Min(x => x.Z));
    }

    /// <summary>3D-Netz in Zentimetern (Z oben) für die vorhandene 3D-Ansicht; Platten in hellem, Leisten in dunklerem Holzton, das gewählte Teil in Gold.</summary>
    public static Mesh Netz(HolzProjekt p, string? gewaehlt = null)
    {
        var m = new Mesh(); var teile = Aufbau(p); var feld = teile.Count <= 25 ? 10.0 : teile.Count <= 80 ? 25.0 : double.MaxValue;
        foreach (var a in teile)
        {
            (m.CR, m.CG, m.CB) = a.Teil.Id == gewaehlt ? ((byte)214, (byte)168, (byte)32) : a.Teil.Art == "leiste" ? ((byte)150, (byte)108, (byte)68) : ((byte)205, (byte)170, (byte)125);
            Quader(m, a.X / 10, (a.X + a.Dx) / 10, a.Y / 10, (a.Y + a.Dy) / 10, a.Z / 10, (a.Z + a.Dz) / 10, feld);
        }
        return m;
    }

    /// <summary>Quader mit Flächen aus kleinen Feldern (höchstens <paramref name="feld"/> cm). Die 3D-Ansicht sortiert nach Tiefe; mit nur zwei Dreiecken je Brettseite stechen sonst Böden durch die Seiten.</summary>
    static void Quader(Mesh m, double x0, double x1, double y0, double y1, double z0, double z1, double feld)
    {
        void Q(Vec3 a, Vec3 b, Vec3 c, Vec3 d)
        {
            Vec3 u = b - a, v = d - a; int nu = Math.Max(1, (int)Math.Ceiling(u.Len / feld)), nv = Math.Max(1, (int)Math.Ceiling(v.Len / feld));
            Vec3 P(int i, int k) => a + u * ((double)i / nu) + v * ((double)k / nv);
            for (var i = 0; i < nu; i++) for (var k = 0; k < nv; k++) { m.Add(P(i, k), P(i + 1, k), P(i + 1, k + 1)); m.Add(P(i, k), P(i + 1, k + 1), P(i, k + 1)); }
        }
        Q(new(x1, y0, z0), new(x1, y1, z0), new(x1, y1, z1), new(x1, y0, z1)); Q(new(x0, y0, z0), new(x0, y0, z1), new(x0, y1, z1), new(x0, y1, z0));
        Q(new(x0, y1, z0), new(x0, y1, z1), new(x1, y1, z1), new(x1, y1, z0)); Q(new(x0, y0, z0), new(x1, y0, z0), new(x1, y0, z1), new(x0, y0, z1));
        Q(new(x0, y0, z1), new(x1, y0, z1), new(x1, y1, z1), new(x0, y1, z1)); Q(new(x0, y0, z0), new(x0, y1, z0), new(x1, y1, z0), new(x1, y0, z0));
    }

    // ---------------- Vorlagen ----------------

    public static readonly (string Id, string Name)[] Moebel = [("regal", "Regal"), ("tisch", "Tisch"), ("kasten", "Kasten")];

    /// <summary>Möbel als neue Gruppe anfügen (rechts neben Vorhandenem). Vorhandene Teile bleiben unberührt. Fehlt passende Lagerware, kommt ein Standardformat dazu.</summary>
    public static string Anfuegen(HolzProjekt p, string art, double b, double h, double t, double d, int boeden, string material)
    {
        material = string.IsNullOrWhiteSpace(material) ? "Fichte Leimholz" : material.Trim();
        if (material.Length > 60) material = material[..60];
        if (new[] { b, h, t, d }.Any(x => !double.IsFinite(x))) throw new ArgumentException("Bitte Maße in Millimetern eintragen.");
        if (b is < 100 or > 4000 || h is < 50 or > 3000 || t is < 50 or > 2000) throw new ArgumentException("Möbelmaße: Breite 100 bis 4000, Höhe 50 bis 3000, Tiefe 50 bis 2000 mm.");
        if (d is < 6 or > 60) throw new ArgumentException("Plattendicke: 6 bis 60 mm.");
        if (boeden is < 0 or > 20) throw new ArgumentException("Böden: 0 bis 20.");
        var name = Moebel.FirstOrDefault(x => x.Id == art).Name ?? throw new ArgumentException("Möbelart: Regal, Tisch oder Kasten.");
        var gruppe = name; for (var i = 2; p.Teile.Any(x => x.Gruppe == gruppe); i++) gruppe = $"{name} {i}";
        var auf = Aufbau(p); var x0 = auf.Count == 0 ? 0 : auf.Max(x => x.X + x.Dx) + 300;
        var neu = new List<HolzTeil>(); var verb = new List<HolzVerbindung>();
        HolzTeil T(string n, double l, double br, double di, string faser, params HolzLage[] lagen) { var x = new HolzTeil { Id = BizJson.NewId("t"), Name = n, Gruppe = gruppe, Material = material, Anzahl = lagen.Length, L = l, B = br, D = di, Faser = faser, Lagen = [.. lagen] }; neu.Add(x); return x; }
        HolzLage La(double x, double y, double z, string a) => new() { X = x0 + x, Y = y, Z = z, Achsen = a };
        void V(string n, HolzTeil flaeche, HolzTeil stirn, int stoesse, string va = "duebel", bool laengs = false) => verb.Add(new() { Id = BizJson.NewId("v"), Name = n, Art = va, TeilA = flaeche.Id, TeilB = stirn.Id, Stoesse = stoesse, Laengs = laengs });
        switch (art)
        {
            case "regal":
            {
                if (b <= 2 * d + 50) throw new ArgumentException("Das Regal ist zu schmal für zwei Seiten.");
                var n = boeden + 2; var innen = b - 2 * d;
                if (h < n * d + (n - 1) * 30) throw new ArgumentException("So viele Böden passen nicht in diese Höhe.");
                var seite = T("Seite", h, t, d, "laengs", La(0, 0, 0, "ZYX"), La(b - d, 0, 0, "ZYX")); seite.KanteL1 = true;
                var schritt = (h - d) / (n - 1);
                var boden = T("Boden", innen, t, d, "laengs", [.. Enumerable.Range(0, n).Select(i => La(d, 0, Math.Round(i * schritt, 1), "XYZ"))]); boden.KanteL1 = true;
                V("Boden an Seite", seite, boden, 2 * n);
                break;
            }
            case "tisch":
            {
                const double bein = 60, rueck = 40, zd = 20, zb = 90;
                if (b < 2 * (bein + rueck) + 100 || t < 2 * (bein + rueck) + 100 || h < d + zb + 60) throw new ArgumentException("Tisch: mindestens 300 × 300 mm und genug Höhe für Platte und Zarge.");
                T("Tischplatte", b, t, d, "laengs", La(0, 0, h - d, "XYZ"));
                var hb = h - d; double xl = rueck, xr = b - rueck - bein, yv = rueck, yh = t - rueck - bein;
                var be = T("Tischbein", hb, bein, bein, "laengs", La(xl, yv, 0, "ZYX"), La(xr, yv, 0, "ZYX"), La(xl, yh, 0, "ZYX"), La(xr, yh, 0, "ZYX")); be.Art = "leiste";
                var zl = T("Zarge lang", b - 2 * (rueck + bein), zb, zd, "laengs", La(rueck + bein, yv + 10, hb - zb, "XZY"), La(rueck + bein, yh + bein - 10 - zd, hb - zb, "XZY")); zl.Art = "leiste";
                var zk = T("Zarge kurz", t - 2 * (rueck + bein), zb, zd, "laengs", La(xl + 10, rueck + bein, hb - zb, "YZX"), La(xr + bein - 10 - zd, rueck + bein, hb - zb, "YZX")); zk.Art = "leiste";
                V("Zarge lang an Bein", be, zl, 4); V("Zarge kurz an Bein", be, zk, 4);
                break;
            }
            default:
            {
                if (b <= 2 * d + 30 || t <= 2 * d + 30 || h <= d + 20) throw new ArgumentException("Der Kasten ist zu klein für diese Plattendicke.");
                var lang = T("Langseite", b, h - d, d, "laengs", La(0, 0, d, "XZY"), La(0, t - d, d, "XZY")); lang.KanteL1 = true;
                var kurz = T("Kurzseite", t - 2 * d, h - d, d, "laengs", La(0, d, d, "YZX"), La(b - d, d, d, "YZX")); kurz.KanteL1 = true;
                var bo = T("Kastenboden", b, t, d, "laengs", La(0, 0, 0, "XYZ"));
                V("Langseite an Kurzseite", lang, kurz, 4); V("Boden an Langseite", bo, lang, 2, "schraube", true); V("Boden an Kurzseite", bo, kurz, 2, "schraube", true);
                break;
            }
        }
        p.Teile.AddRange(neu); p.Verbindungen.AddRange(verb);
        LagerErgaenzen(p, neu);
        if (Problem(p) is { } g) throw new ArgumentException(g);
        return gruppe;
    }

    /// <summary>Für Teile ohne passende Lagerware ein übliches Format anlegen (Platte 2500 × 1250, Leiste 2500 mm; länger, wenn ein Teil es braucht). Preis trägt die Person ein.</summary>
    public static int LagerErgaenzen(HolzProjekt p, IEnumerable<HolzTeil> teile)
    {
        var n = 0;
        foreach (var t in teile)
        {
            if (p.Lager.Any(l => Passt(l, t))) continue;
            var rand = 2 * p.Besaeumen; var lang = Math.Max(t.L, t.B) + rand > 2500 ? Math.Min(MaxMass, Math.Ceiling((Math.Max(t.L, t.B) + rand) / 100) * 100) : 2500;
            p.Lager.Add(t.Art == "leiste"
                ? new() { Id = BizJson.NewId("l"), Name = $"{t.Material} {Mm(t.B)} × {Mm(t.D)}", Art = "leiste", Material = t.Material, L = lang, B = t.B, D = t.D }
                : new() { Id = BizJson.NewId("l"), Name = $"{t.Material} {Mm(t.D)} mm", Art = "platte", Material = t.Material, L = lang, B = 1250, D = t.D });
            n++;
        }
        return n;
    }

    /// <summary>Gleiche Art, gleiches Material (ohne Groß-/Kleinschreibung) und gleiche Dicke; bei Leisten auch gleicher Querschnitt.</summary>
    public static bool Passt(HolzLager l, HolzTeil t) => l.Art == t.Art && string.Equals(l.Material.Trim(), t.Material.Trim(), StringComparison.OrdinalIgnoreCase) && Math.Abs(l.D - t.D) < 0.05 && (t.Art == "platte" || Math.Abs(l.B - t.B) < 0.05);

    public static JsonObject Neu() => Json(new HolzProjekt());

    public static JsonObject Vorlage(string art)
    {
        var p = new HolzProjekt { Name = Moebel.First(x => x.Id == art).Name };
        switch (art) { case "regal": Anfuegen(p, art, 800, 1800, 300, 18, 3, "Fichte Leimholz"); break; case "tisch": Anfuegen(p, art, 1400, 750, 800, 27, 0, "Buche Leimholz"); break; default: Anfuegen(p, art, 600, 350, 400, 18, 0, "Birke Multiplex"); break; }
        return Json(p);
    }
}
