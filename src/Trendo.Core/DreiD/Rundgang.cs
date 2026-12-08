using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Trendo.Core.Arch;
using Trendo.Core.Sys;

namespace Trendo.Core.DreiD;

/// <summary>Sonnenstand nach dem Verfahren der NOAA (Jean Meeus, Astronomical Algorithms, Kapitel 25, vereinfachte Reihe) mit Lichtbrechung. Genauigkeit rund 0,01° bis 0,02°.</summary>
public static class Sonnenstand
{
    public const string Quelle = "Sonnenstand nach NOAA Solar Calculator (Meeus, Astronomical Algorithms), Stand 08.12.2026";
    const double G = Math.PI / 180;
    static double Umlauf(double v) => (v % 360 + 360) % 360;

    /// <summary>Scheinbare Deklination und Rektaszension in Grad, Zeitgleichung in Minuten.</summary>
    public static (double Dekl, double Rekt, double Zeitgleichung) Ort(DateTime utc)
    {
        var jd = utc.Ticks / (double)TimeSpan.TicksPerDay + 1721425.5; var t = (jd - 2451545) / 36525; var l0 = Umlauf(280.46646 + t * (36000.76983 + t * .0003032)); var m = 357.52911 + t * (35999.05029 - .0001537 * t); var e = .016708634 - t * (.000042037 + .0000001267 * t);
        var c = Math.Sin(m * G) * (1.914602 - t * (.004817 + .000014 * t)) + Math.Sin(2 * m * G) * (.019993 - .000101 * t) + Math.Sin(3 * m * G) * .000289; var om = 125.04 - 1934.136 * t; var la = l0 + c - .00569 - .00478 * Math.Sin(om * G);
        var ep = 23 + (26 + (21.448 - t * (46.815 + t * (.00059 - t * .001813))) / 60) / 60 + .00256 * Math.Cos(om * G); var y = Math.Pow(Math.Tan(ep / 2 * G), 2);
        var zg = 4 / G * (y * Math.Sin(2 * l0 * G) - 2 * e * Math.Sin(m * G) + 4 * e * y * Math.Sin(m * G) * Math.Cos(2 * l0 * G) - .5 * y * y * Math.Sin(4 * l0 * G) - 1.25 * e * e * Math.Sin(2 * m * G));
        return (Math.Asin(Math.Sin(ep * G) * Math.Sin(la * G)) / G, Umlauf(Math.Atan2(Math.Cos(ep * G) * Math.Sin(la * G), Math.Cos(la * G)) / G), zg);
    }

    /// <summary>Höhe über dem Horizont (mit Lichtbrechung) und Himmelsrichtung, beides in Grad. 0° = Norden, 90° = Osten.</summary>
    public static (double Hoehe, double Richtung) Rechnen(DateTime utc, double breite, double laenge)
    {
        var (d, _, zg) = Ort(utc); var min = utc.TimeOfDay.TotalMinutes + zg + 4 * laenge; var h = (min / 4 - 180) * G; double b = breite * G, de = d * G; var s = Math.Clamp(Math.Sin(b) * Math.Sin(de) + Math.Cos(b) * Math.Cos(de) * Math.Cos(h), -1, 1); var e = Math.Asin(s) / G;
        var r = Umlauf(Math.Atan2(Math.Sin(h), Math.Cos(h) * Math.Sin(b) - Math.Tan(de) * Math.Cos(b)) / G + 180); return (e + Brechung(e), r);
    }
    static double Brechung(double e)
    {
        if (e > 85) return 0; var t = Math.Tan(Math.Max(e, -5) * G); var s = e > 5 ? 58.1 / t - .07 / (t * t * t) + .000086 / Math.Pow(t, 5) : e > -.575 ? 1735 + e * (-518.2 + e * (103.4 + e * (-12.79 + e * .711))) : -20.772 / t; return s / 3600;
    }

    /// <summary>Mitteleuropäische Sommerzeit: letzter Sonntag im März bis letzter Sonntag im Oktober, Wechsel um 01:00 UTC (EU-Richtlinie 2000/84/EG).</summary>
    public static bool Sommerzeit(DateTime ortszeitNormal, double zone)
    {
        static DateTime Letzter(int j, int m) { var d = new DateTime(j, m, 31); return d.AddDays(-(int)d.DayOfWeek).AddHours(1); } var u = ortszeitNormal.AddHours(-zone); return u >= Letzter(u.Year, 3) && u < Letzter(u.Year, 10);
    }
    /// <summary>Uhrzeit auf der Uhr in Weltzeit.</summary>
    public static DateTime Utc(DateTime uhr, double zone, bool sommerzeit) => uhr.AddHours(-zone - (sommerzeit && Sommerzeit(uhr.AddHours(-1), zone) ? 1 : 0));

    /// <summary>Auf- und Untergang als Uhrzeit (Oberrand der Sonne, −0,833°); null bei Polartag oder Polarnacht.</summary>
    public static (TimeSpan Auf, TimeSpan Unter)? AufUnter(DateOnly tag, double breite, double laenge, double zone, bool sommerzeit)
    {
        var mitternacht = tag.ToDateTime(default); TimeSpan? Suche(bool auf)
        {
            var min = 720.0; for (var i = 0; i < 4; i++) { var u = Utc(mitternacht.AddMinutes(Math.Clamp(min, 0, 1439)), zone, sommerzeit); var (d, _, zg) = Ort(u); var c = (Math.Cos(90.833 * G) - Math.Sin(breite * G) * Math.Sin(d * G)) / (Math.Cos(breite * G) * Math.Cos(d * G)); if (Math.Abs(c) > 1) return null; var ha = Math.Acos(c) / G; var off = (mitternacht.AddMinutes(Math.Clamp(min, 0, 1439)) - u).TotalMinutes; min = 720 - 4 * (laenge + (auf ? ha : -ha)) - zg + off; } return TimeSpan.FromMinutes(min);
        }
        return Suche(true) is { } a && Suche(false) is { } b ? (a, b) : null;
    }
}

/// <summary>Kamerapunkt: Ort in Metern auf dem Plan, Blickrichtung in Grad (0 = auf dem Plan nach oben, im Uhrzeigersinn), Neigung nach oben positiv.</summary>
public sealed class RgPunkt { public string Id { get; set; } = ""; public string Name { get; set; } = ""; public int Geschoss { get; set; } public double X { get; set; } public double Y { get; set; } public double Blick { get; set; } public double Neigung { get; set; } }
/// <summary>Abweichung vom Grundriss für einen Raum. Leere Angaben lassen den Plan gelten.</summary>
public sealed class RgRaum { public string Boden { get; set; } = ""; public string Farbe { get; set; } = ""; public bool Lampe { get; set; } }
public sealed class RgProjekt
{
    public string Name { get; set; } = "Mein Rundgang"; public JsonObject Plan { get; set; } = []; public string Ort { get; set; } = "Berlin"; public double Breite { get; set; } = 52.52; public double Laenge { get; set; } = 13.405; public double Zone { get; set; } = 1; public bool Sommerzeit { get; set; } = true;
    public string Datum { get; set; } = "2026-06-21"; public double Uhr { get; set; } = 10; public double Auge { get; set; } = 1.65; public double Tempo { get; set; } = .9; public bool Gardinen { get; set; } = true; public Dictionary<string, RgRaum> Raeume { get; set; } = []; public List<RgPunkt> Punkte { get; set; } = [];
}

/// <summary>T-0824b: Dokument des Studios „Architektur-Rundgang“. Der Grundriss ist eine Kopie, das Original in „Wohnung planen“ bleibt unverändert.</summary>
public static class Rundgang
{
    public const int MaxPunkte = 40, MaxGeschosse = 8, MaxWaende = 2000, MaxMoebel = 1500;
    static readonly JsonSerializerOptions Opt = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, MaxDepth = 32 };
    public static readonly (string Name, double Breite, double Laenge)[] Orte = [("Berlin", 52.52, 13.405), ("Hamburg", 53.551, 9.994), ("Köln", 50.938, 6.96), ("Frankfurt am Main", 50.111, 8.682), ("Leipzig", 51.34, 12.375), ("Stuttgart", 48.776, 9.183), ("München", 48.137, 11.575), ("Wien", 48.208, 16.373), ("Salzburg", 47.8, 13.045), ("Graz", 47.07, 15.439), ("Innsbruck", 47.269, 11.404), ("Zürich", 47.377, 8.541), ("Bern", 46.948, 7.447), ("Bozen", 46.498, 11.354)];
    public static readonly (string Id, string Name)[] Boeden = [("parkett", "Parkett"), ("laminat", "Laminat"), ("vinyl", "Vinyl"), ("fliesen", "Fliesen"), ("teppich", "Teppichboden")];
    public static readonly (string Name, string Farbe)[] Farben = [("Weiß", "#EAE8E2"), ("Sand", "#D9CBB2"), ("Salbei", "#AEB8A0"), ("Graublau", "#93A5B1"), ("Terrakotta", "#C08A6C"), ("Dunkelgrün", "#4B5E50")];

    public static JsonObject Json(RgProjekt p) => JsonSerializer.SerializeToNode(p, Opt)!.AsObject();
    public static RgProjekt Lesen(JsonObject d)
    {
        const string K = "Das Rundgang-Dokument ist beschädigt und lässt sich nicht lesen."; RgProjekt p; try { p = d.Deserialize<RgProjekt>(Opt) ?? new(); } catch (Exception e) when (e is JsonException or InvalidOperationException or NotSupportedException) { throw new InvalidDataException(K, e); }
        if (p.Plan is null || p.Raeume is null || p.Punkte is null || p.Punkte.Any(x => x is null) || p.Raeume.Values.Any(x => x is null)) throw new InvalidDataException(K); return Problem(p) is { } g ? throw new InvalidDataException(g) : p;
    }
    public static string? Problem(RgProjekt p)
    {
        static bool In(double v, double a, double b) => double.IsFinite(v) && v >= a && v <= b;
        if (p.Name is null || p.Name.Trim().Length is 0 or > 60) return "Der Name braucht 1 bis 60 Zeichen."; if (p.Ort is null || p.Ort.Length > 60) return "Der Ort ist zu lang."; if (!In(p.Breite, -89, 89) || !In(p.Laenge, -180, 180)) return "Breite geht von −89 bis 89, Länge von −180 bis 180 Grad."; if (!In(p.Zone, -12, 14)) return "Die Zeitzone geht von −12 bis 14 Stunden.";
        if (!DateOnly.TryParseExact(p.Datum, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) || d.Year is < 1950 or > 2100) return "Das Datum muss zwischen 1950 und 2100 liegen."; if (!In(p.Uhr, 0, 23.999)) return "Die Uhrzeit geht von 0 bis 23:59."; if (!In(p.Auge, .5, 2.2)) return "Die Augenhöhe geht von 0,5 bis 2,2 m."; if (!In(p.Tempo, .2, 3)) return "Das Tempo geht von 0,2 bis 3 m/s.";
        if (p.Raeume.Count > 500 || p.Raeume.Any(r => r.Key.Length > 64 || r.Value.Boden is null || r.Value.Farbe is null || r.Value.Boden.Length > 0 && Boeden.All(b => b.Id != r.Value.Boden) || r.Value.Farbe.Length > 0 && !MaterialKern.FarbeOk(r.Value.Farbe))) return "Farben bitte als #RRGGBB, Böden aus der Liste wählen.";
        if (p.Punkte.Count > MaxPunkte) return $"Mehr als {MaxPunkte} Kamerapunkte gehen nicht."; if (p.Punkte.Any(q => !DokumentIds.Gueltig(q.Id) || q.Name is null || q.Name.Trim().Length is 0 or > 60 || !In(q.X, -500, 500) || !In(q.Y, -500, 500) || !In(q.Blick, -3600, 3600) || !In(q.Neigung, -80, 80) || q.Geschoss is < 0 or >= MaxGeschosse) || p.Punkte.Select(q => q.Id).Distinct().Count() != p.Punkte.Count) return "Ein Kamerapunkt ist ungültig."; return null;
    }

    /// <summary>Geschosse des übernommenen Plans von unten nach oben, geprüft.</summary>
    public static List<FloorPlan> Geschosse(RgProjekt p)
    {
        List<FloorPlan> l; try { l = [.. FloorPlan.Levels(p.Plan).OrderBy(x => x.Elevation)]; } catch (Exception e) when (e is JsonException or InvalidOperationException or NotSupportedException or NullReferenceException or ArgumentException or FormatException) { throw new InvalidDataException("Der Grundriss ist beschädigt und lässt sich nicht lesen.", e); }
        if (l.Count > MaxGeschosse) throw new InvalidDataException($"Mehr als {MaxGeschosse} Geschosse gehen nicht."); if (l.Any(x => x.Walls is null || x.Rooms is null || x.Items is null || x.Openings is null || x.Walls.Any(w => w is null) || x.Rooms.Any(r => r?.Points is null) || x.Items.Any(i => i is null) || x.Openings.Any(o => o is null))) throw new InvalidDataException("Der Grundriss ist beschädigt und lässt sich nicht lesen.");
        if (l.Sum(x => x.Walls.Count) > MaxWaende || l.Sum(x => x.Items.Count) > MaxMoebel || l.Sum(x => x.Openings.Count) > 2000 || l.Sum(x => x.Rooms.Count) > 300 || l.Any(x => x.Rooms.Any(r => r.Points.Count > 400))) throw new InvalidDataException("Der Grundriss ist zu groß für einen Rundgang."); static bool W(double v) => double.IsFinite(v) && Math.Abs(v) <= 20000;
        if (l.Any(x => !W(x.Elevation) || !W(x.North) || x.Walls.Any(w => !W(w.X1) || !W(w.X2) || !W(w.Y1) || !W(w.Y2) || w.Thickness is not (>= 0 and <= 300) || w.Height is not (> 0 and <= 2000)) || x.Rooms.Any(r => r.Height is not (> 0 and <= 2000) || r.Points.Any(q => !W(q.X) || !W(q.Y))) || x.Items.Any(i => !W(i.X) || !W(i.Y) || !W(i.Rot) || i.W is not (> 0 and <= 3000) || i.D is not (> 0 and <= 3000)) || x.Openings.Any(o => !W(o.At) || o.Width is not (> 0 and <= 3000) || o.Height is not (> 0 and <= 2000) || o.Sill is not (>= 0 and <= 2000)))) throw new InvalidDataException("Der Grundriss enthält unmögliche Maße."); return l;
    }

    /// <summary>Ändert jedes Geschoss des Plans an seinem Platz; das aktive Geschoss bleibt gewählt.</summary>
    public static void PlanAendern(JsonObject plan, Action<FloorPlan> f) { var a = FloorPlan.ActiveLevel(plan); var l = FloorPlan.Levels(plan); for (var i = 0; i < l.Count; i++) { f(l[i]); FloorPlan.SetActiveLevel(plan, i); l[i].WriteTo(plan); } FloorPlan.SetActiveLevel(plan, a); }

    static readonly HashSet<string> Ueblich = new(StringComparer.CurrentCultureIgnoreCase) { "Wohnen", "Wohnzimmer", "Wohnen & Essen", "Essen", "Esszimmer", "Küche", "Schlafen", "Schlafzimmer", "Kinderzimmer", "Kind", "Gästezimmer", "Arbeiten", "Arbeitszimmer", "Büro", "Bad", "Badezimmer", "WC", "Gäste-WC", "Flur", "Diele", "Flur & Diele", "Abstellraum", "Hauswirtschaft", "Keller", "Balkon", "Balkon/Terrasse", "Terrasse", "Garage" };
    /// <summary>Raumnamen für die KI in gleicher Reihenfolge: übliche Namen bleiben, jeder andere heißt „Raum“ mit Nummer.</summary>
    public static List<string> KiRaeume(IEnumerable<string> namen) => [.. namen.Select((n, i) => Ueblich.TryGetValue(n.Trim(), out var u) ? u : $"Raum {i + 1}")];

    public static DateTime Utc(RgProjekt p, double? uhr = null) => Sonnenstand.Utc(DateOnly.ParseExact(p.Datum, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToDateTime(default).AddHours(uhr ?? p.Uhr), p.Zone, p.Sommerzeit);
    public static (double Hoehe, double Richtung) Sonne(RgProjekt p, double? uhr = null) => Sonnenstand.Rechnen(Utc(p, uhr), p.Breite, p.Laenge);
    /// <summary>Richtung zur Sonne in der Szene (Y oben, Plan liegt in X und Z).</summary>
    public static Vector3 ZurSonne((double Hoehe, double Richtung) s, double nord) { double h = s.Hoehe * Math.PI / 180, a = (s.Richtung + nord) * Math.PI / 180; return new((float)(Math.Cos(h) * Math.Sin(a)), (float)Math.Sin(h), (float)(-Math.Cos(h) * Math.Cos(a))); }
    public static string Himmelsrichtung(double g) => new[] { "Norden", "Nordosten", "Osten", "Südosten", "Süden", "Südwesten", "Westen", "Nordwesten" }[(int)Math.Round(((g % 360 + 360) % 360) / 45) % 8];
    public static string UhrText(double u) { var m = (int)Math.Round(u * 60); return $"{m / 60:00}:{m % 60:00}"; }

    public static string NeueId(RgProjekt p) { for (var i = p.Punkte.Count + 1; ; i++) if (p.Punkte.All(q => q.Id != "p" + i)) return "p" + i; }
    public static RgPunkt Anfuegen(RgProjekt p, string name, int geschoss, double x, double y, double blick, double neigung = 0)
    {
        if (p.Punkte.Count >= MaxPunkte) throw new InvalidOperationException($"Mehr als {MaxPunkte} Kamerapunkte gehen nicht."); var n = name.Trim(); if (n.Length == 0) n = "Punkt"; if (n.Length > 50) n = n[..50]; var e = n; for (var i = 2; p.Punkte.Any(q => q.Name == e); i++) e = $"{n} {i}";
        var r = new RgPunkt { Id = NeueId(p), Name = e, Geschoss = geschoss, X = Math.Round(x, 3), Y = Math.Round(y, 3), Blick = Math.Round((blick % 360 + 360) % 360, 1), Neigung = Math.Round(Math.Clamp(neigung, -80, 80), 1) }; p.Punkte.Add(r); return r;
    }

    public static readonly (string Id, string Name, string Satz)[] Vorlagen = [("wohnung", "Wohnung mit zwei Zimmern", "Möbliert, mit drei Kamerapunkten"), ("haus", "Haus mit Obergeschoss", "Zwei Geschosse mit Treppe")];
    public static RgProjekt Vorlage(string id)
    {
        var p = new RgProjekt(); void Alle() { var h = new RgHaus(p, _ => null); foreach (var r in h.Raeume.Where(r => r.Art is not ("bad" or "abstell" or "balkon")).Take(5)) Raumpunkt(p, h, r); }
        switch (id)
        {
            case "wohnung": p.Name = "Wohnung mit zwei Zimmern"; p.Plan = AusPlan(Wohnung()); Alle(); (p.Punkte[0].X, p.Punkte[0].Y, p.Punkte[0].Blick) = (3.75, 3.7, 326); break;
            case "haus": p.Name = "Haus mit Obergeschoss"; p.Plan = HausPlan(); Alle(); break;
            case "leer": break; default: throw new ArgumentException("Diese Vorlage gibt es nicht.");
        }
        return p;
    }
    /// <summary>Punkt an einer freien Stelle in einer Raumecke mit Blick in den Raum, am liebsten gegen das Fenster.</summary>
    public static RgPunkt Raumpunkt(RgProjekt p, RgHaus h, HausRaum r) { var (x, y, b) = h.BesterBlick(r); return Anfuegen(p, r.Name, r.Geschoss, x, y, b, -4); }
    static JsonObject AusPlan(FloorPlan f) { var d = new JsonObject(); f.WriteTo(d); return d; }
    static FloorPlan Wohnung()
    {
        var f = FloorPlan.Template("wohnung"); f.Rooms[0].Floor = f.Rooms[1].Floor = "parkett"; f.Rooms[3].WallFinish = "fliesen"; f.Items.RemoveAll(i => i.Type is "sofa" or "couchtisch" or "tv" or "esstisch" or "schrank"); f.AddItem("schrank", 853, 316).Rot = 90;
        f.AddItem("sofa", 52, 150).Rot = -90; f.AddItem("teppich", 215, 150).Rot = 90; f.AddItem("couchtisch", 205, 150).Rot = 90; f.AddItem("tv", 476, 150).Rot = 90; f.AddItem("regal", 275, 399).Rot = 180; f.AddItem("pflanze", 462, 30); f.AddItem("sessel", 62, 352).Rot = -135; f.AddItem("nachttisch", 590, 28); f.AddItem("nachttisch", 818, 28);
        f.AddItem("esstisch", 205, 655); f.AddItem("stuhl", 165, 590); f.AddItem("stuhl", 245, 590); f.North = 285; return f;
    }
    static JsonObject HausPlan()
    {
        var f = FloorPlan.Template("haus"); f.LevelName = "Erdgeschoss"; f.Rooms[0].Floor = "parkett"; f.AddItem("treppe", 650, 729).Rot = -90; f.AddItem("stuhl", 430, 225); f.AddItem("stuhl", 510, 225); f.AddItem("stuhl", 430, 375).Rot = 180; f.AddItem("stuhl", 510, 375).Rot = 180; f.AddItem("buerostuhl", 120, 680); f.AddItem("pflanze", 600, 40); var d = AusPlan(f); var o = FloorPlan.AddLevel(d);
        o.AddRectRoom(0, 0, 508, 480, "Schlafzimmer", "schlafen").Floor = "parkett"; o.AddRectRoom(532, 0, 1040, 480, "Kinderzimmer", "kind"); o.AddRectRoom(0, 504, 400, 780, "Bad oben", "bad").Floor = "fliesen"; o.AddRectRoom(424, 504, 1040, 780, "Flur oben", "flur"); o.Rooms[2].WallFinish = "fliesen";
        foreach (var (x, y) in new[] { (254.0, -12.0), (786.0, -12.0), (200.0, 792.0), (732.0, 792.0) }) o.AddOpening("fenster", x, y, 140); foreach (var (x, y) in new[] { (460.0, 492.0), (600.0, 492.0), (412.0, 600.0) }) o.AddOpening("tuer", x, y);
        o.AddItem("doppelbett", 102, 215).Rot = -90; o.AddItem("nachttisch", 22, 98).Rot = -90; o.AddItem("nachttisch", 22, 332).Rot = -90; o.AddItem("schrank", 240, 448).Rot = 180; o.AddItem("bett", 990, 200); o.AddItem("schreibtisch", 640, 36); o.AddItem("dusche", 46, 550); o.AddItem("waschbecken", 200, 528); o.AddItem("wc", 340, 745).Rot = 180; o.WriteTo(d); return d;
    }
    public static string Dateiname(RgProjekt p) => FigurPlan.Dateiname(new() { Name = p.Name }) is "Figur" ? "Rundgang" : FigurPlan.Dateiname(new() { Name = p.Name });
}
