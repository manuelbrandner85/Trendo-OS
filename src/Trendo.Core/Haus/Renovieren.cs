using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Arch;
using Trendo.Core.Business;
using Trendo.Core.Sys;

namespace Trendo.Core.Haus;

// ===================== STUDIO-RENOVATE-01 „Renovieren & Material“ (T-0823c, Etappe 0.9.140 Technik) =====================
// Clean-Room nach der Arbeitsweise von Handwerker-Aufmaß (Raumblatt mit Rechenweg) und Baumarkt-Rechnern (Rollen, Gebinde, Verschnitt) – kein Code, keine Texte.
// Abgrenzung: „Wohnung planen“ (SPEC-01) zeichnet Grundrisse und richtet ein. Hier geht es um Flächen, Material, Kosten und den Ablauf; Räume lassen sich von dort übernehmen.

/// <summary>Fenster, Tür oder andere Öffnung (cm). Bruestung = Höhe der Unterkante über dem Boden.</summary>
public sealed class RenoOeffnung
{
    public string Art { get; set; } = "fenster";
    public double B { get; set; } = 120;
    public double H { get; set; } = 130;
    public double Bruestung { get; set; } = 90;
    public int Anzahl { get; set; } = 1;
}

/// <summary>Packung mit Inhalt (Liter, kg, Stück oder m) und eigenem Preis; 0 = noch kein Preis.</summary>
public sealed class RenoPackung
{
    public double Inhalt { get; set; }
    public decimal Preis { get; set; }
}

/// <summary>Eine Arbeit im Raum mit ihrem Material. Welche Felder gelten, hängt von <see cref="Art"/> ab (siehe <see cref="Renovieren.Arten"/>).</summary>
public sealed class RenoArbeit
{
    public string Id { get; set; } = "";
    public string Art { get; set; } = "farbe";
    public string Material { get; set; } = "";
    /// <summary>waende, decke (mit Schrägen), alles oder boden.</summary>
    public string Ziel { get; set; } = "waende";
    public List<RenoPackung> Packungen { get; set; } = [];
    /// <summary>Farbe: m² je Liter; Grundierung: Liter je m²; Putz: kg je m² und mm.</summary>
    public double Verbrauch { get; set; }
    public int Anstriche { get; set; } = 1;
    /// <summary>Aufschlag in Prozent (Verschnitt oder Reserve).</summary>
    public double Reserve { get; set; }
    /// <summary>Tapete: Rolle (Breite, Länge); Fliese, Diele und Leiste: Länge und Breite. Alles in cm.</summary>
    public double L { get; set; }
    public double B { get; set; }
    public double Rapport { get; set; }
    public double Zugabe { get; set; }
    /// <summary>Fliesen: Fugenbreite in mm; Boden: Abstand zur Wand in mm.</summary>
    public double Fuge { get; set; }
    public double Fugentiefe { get; set; }
    /// <summary>gerade, versetzt oder diagonal.</summary>
    public string Muster { get; set; } = "gerade";
    /// <summary>Wandfliesen: bis zu dieser Höhe in cm; 0 = ganze Wand.</summary>
    public double BisHoehe { get; set; }
    public double Kleber { get; set; }
    public RenoPackung KleberSack { get; set; } = new() { Inhalt = 25 };
    public RenoPackung FugenSack { get; set; } = new() { Inhalt = 5 };
    /// <summary>Boden: Mindestabstand der Querfugen benachbarter Reihen in cm.</summary>
    public double Versatz { get; set; }
    /// <summary>Putzdicke in mm.</summary>
    public double Dicke { get; set; }
    public double Tage { get; set; } = 1;
    /// <summary>Wartezeit danach in Stunden; −1 = noch nicht eingetragen.</summary>
    public double Trocken { get; set; }
}

public sealed class RenoRaum
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Lichte Maße in cm. Schrägen laufen entlang der Länge.</summary>
    public double L { get; set; } = 400;
    public double B { get; set; } = 350;
    public double H { get; set; } = 250;
    /// <summary>Aus „Wohnung planen“ für nicht rechteckige Räume: Fläche in cm² und Umfang in cm; 0 = L × B gilt.</summary>
    public double Flaeche { get; set; }
    public double Umfang { get; set; }
    public int Schraegen { get; set; }
    public double Knie { get; set; } = 100;
    public double SchraegTiefe { get; set; } = 150;
    public List<RenoOeffnung> Oeffnungen { get; set; } = [];
    public List<RenoArbeit> Arbeiten { get; set; } = [];
}

public sealed class RenoBuch
{
    public string Name { get; set; } = "Renovierung";
    public string Aktiv { get; set; } = "";
    public string AktiveArbeit { get; set; } = "";
    public string Ansicht { get; set; } = "raum";
    public string Beginn { get; set; } = "";
    /// <summary>Aufmaß für die Abrechnung: Öffnungen bis zu dieser Größe (m²) nicht abziehen; 0 = alle abziehen. Vereinbart der Vertrag.</summary>
    public double UebermessenBis { get; set; }
    public List<RenoRaum> Raeume { get; set; } = [];
    public string Notiz { get; set; } = "";
}

/// <summary>Flächen in m², Längen in m, dazu der Rechenweg in ganzen Zeilen.</summary>
public sealed record RenoFlaechen(double Boden, double Decke, double Schraege, double WandBrutto, double Oeffnungen, double Wand, double WandAufmass, double Umfang, double Sockel, List<string> Rechenweg);
/// <summary>Bedarf eines Materials in einem Raum. Schluessel fasst Gleiches für die Einkaufsliste zusammen.</summary>
public sealed record RenoBedarf(string RaumId, string ArbeitId, string Schluessel, string Material, double Menge, string Einheit, List<RenoPackung> Packungen, List<string> Rechenweg);
public sealed record RenoPosten(string Material, double Menge, string Einheit, List<(double Inhalt, int Anzahl, decimal Preis)> Packungen, decimal? Kosten, IReadOnlyDictionary<string, double> JeRaum);
public sealed record RenoSchritt(string RaumId, string ArbeitId, string Titel, DateOnly Von, DateOnly Bis, DateOnly Weiter, string Info);
/// <summary>Verlegeplan: Teile in cm ab der linken oberen Ecke. Art: ganz, schnitt oder rest (Stück aus einem Reststück).</summary>
public sealed record RenoTeil(double X, double Y, double B, double H, string Art);
public sealed record RenoVerlegung(double Breite, double Hoehe, List<RenoTeil> Teile, int Stueck, double Verschnitt, List<string> Angaben);

public static class Renovieren
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public const int MaxRaeume = 100, MaxArbeiten = 20, MaxOeffnungen = 50, MaxTeile = 20000;
    public const string Hinweis = "Überschlag aus deinen Maßen. Maßgeblich sind die Angaben auf der Packung und im Merkblatt des Produkts. Arbeiten an Strom, Gas, Heizung und tragenden Teilen gehören in Fachhände.";

    public static readonly IReadOnlyList<(string Art, string Name)> Arten =
        [("farbe", "Streichen"), ("tapete", "Tapezieren"), ("fliesen", "Fliesen"), ("boden", "Boden verlegen"), ("putz", "Verputzen"), ("grund", "Grundieren"), ("sockel", "Sockelleisten")];
    public static readonly IReadOnlyList<(string Ziel, string Name)> Ziele = [("waende", "Wände"), ("decke", "Decke und Schrägen"), ("alles", "Wände, Decke und Schrägen"), ("boden", "Boden")];

    public static readonly IReadOnlyList<HausQuelle> Quellen =
    [
        new("farbe", "deutschland-rechner.de, Wandfarbe-Rechner: Liter = Fläche ÷ Ergiebigkeit × Anstriche × Reserve; Vorgabe 7 m² je Liter, 2 Anstriche, 10 %", "05.06.2026", "https://www.deutschland-rechner.de/wandfarbe-rechner", "Formel und Vorgaben, kein Text übernommen."),
        new("tapete", "deutschland-rechner.de, Tapeten-Rechner: Bahnen = Umfang ÷ Rollenbreite, Bahnlänge auf den Rapport aufgerundet, 10 cm Zugabe, Rolle 0,53 × 10,05 m", "05.06.2026", "https://www.deutschland-rechner.de/tapeten-rechner", "Formel und Vorgaben, kein Text übernommen."),
        new("fliesen", "deutschland-rechner.de, Fliesen-Rechner: Fliese mit Fuge, Verschnitt 10 % gerade; diagonal 15 bis 20 %; Kleber 1,6 kg/m² bei 4-mm-Zahnkelle", "05.06.2026", "https://www.deutschland-rechner.de/fliesen-rechner", "Formel und Vorgaben, kein Text übernommen."),
        new("fuge", "miniwebtool.com, Fugenmörtel-Rechner: (Länge + Breite) ÷ (Länge × Breite) × Fugenbreite × Fugentiefe × Dichte. Dichte 1,6 kg/dm³ nach omnicalculator.com", "abgerufen 07.12.2026", "https://miniwebtool.com/de/fugenmoertel-rechner/", "Geometrische Formel."),
        new("boden", "toom, „Laminat verlegen“: Querfugen mindestens 30 cm versetzt, bei Klicksystemen 40 cm, Reststück ab 40 cm, 10 bis 15 mm Abstand zur Wand. Letzte Reihe ab 5 cm nach hausjournal.net", "abgerufen 07.12.2026", "https://toom.de/selbermachen/bauen-renovieren/bodenbelaege/laminat-verlegen/", "Einzelne Maße; die Anleitung deines Produkts geht vor."),
        new("putz", "Knauf, Technisches Blatt P113 (Gipsputz MP 75 L): 8 kg je m² bei 10 mm; Trockenzeit bei 10 mm im Mittel 14 Tage", "August 2019", "https://heinze.de/m2/29/62129/etc/55/47794355.pdf", "Einzelne Kennwerte aus dem Produktblatt."),
        new("grund", "Murexin, Merkblatt Tiefengrund LF 14: 150 bis 200 ml je m² und Anstrich, nach rund 6 Stunden überstreichbar", "abgerufen 07.12.2026", "https://cdn.shopify.com/s/files/1/0054/9866/7123/files/T_TIEFENGRUND_LF_14.pdf", "Einzelne Kennwerte aus dem Merkblatt."),
        new("trocken", "Innenfarbe: Caparol CapaDIN, Technische Information 342 (März 2022), nach 4 bis 6 Stunden überstreichbar. Fliesenkleber: Merkblatt SAKRET Flexkleber universal, nach rund 24 Stunden verfugbar", "abgerufen 07.12.2026", "https://cdn.shopify.com/s/files/1/0548/9954/0164/files/capadin_tm.pdf", "Einzelne Kennwerte; Kälte und feuchte Luft verlängern sie."),
    ];

    static string N(double v, string f = "#,0.##") => v.ToString(f, De);
    public static string ArtName(string a) => Arten.FirstOrDefault(x => x.Art == a).Name ?? a;
    public static string ZielName(string z) => Ziele.FirstOrDefault(x => x.Ziel == z).Name ?? z;

    // ---------------- Lesen und Prüfen ----------------

    public static JsonObject Json(RenoBuch b) => BizJson.To(b);

    public static RenoBuch Lesen(JsonObject d)
    {
        var b = BizJson.From<RenoBuch>(d);
        if (b.Raeume is null || b.Name is null || b.Beginn is null || b.Notiz is null || b.Aktiv is null || b.AktiveArbeit is null || b.Ansicht is null
            || b.Raeume.Any(r => r?.Name is null || r.Oeffnungen is null || r.Arbeiten is null || r.Oeffnungen.Any(o => o?.Art is null)
                || r.Arbeiten.Any(a => a?.Art is null || a.Material is null || a.Ziel is null || a.Muster is null || a.Packungen is null || a.KleberSack is null || a.FugenSack is null || a.Packungen.Any(p => p is null))))
            throw new BizDatenException("In der Renovierung fehlen Angaben. Trendo hat nichts überschrieben.");
        foreach (var r in b.Raeume) { r.Id = DokumentIds.Sicher(r.Id); foreach (var a in r.Arbeiten) a.Id = DokumentIds.Sicher(a.Id); }
        if (Problem(b) is { } x) throw new BizDatenException(x + " Trendo hat nichts überschrieben.");
        return b;
    }

    static bool M(double v, double min, double max) => double.IsFinite(v) && v >= min && v <= max;

    public static string? Problem(RenoBuch b)
    {
        if (b.Raeume.Count > MaxRaeume) return $"Höchstens {MaxRaeume} Räume.";
        if (b.Beginn.Length > 0 && BizJson.Datum(b.Beginn) is null) return "Der Beginn ist kein Datum.";
        if (!M(b.UebermessenBis, 0, 100)) return "Übermessen bitte 0 bis 100 m².";
        foreach (var r in b.Raeume) if (RaumProblem(r) is { } p) return p;
        return null;
    }

    public static string? RaumProblem(RenoRaum r)
    {
        if (string.IsNullOrWhiteSpace(r.Name) || r.Name.Length > 60) return "Der Raum braucht einen Namen mit höchstens 60 Zeichen.";
        if (!M(r.L, 50, 10000) || !M(r.B, 50, 10000) || !M(r.H, 100, 2000)) return $"„{r.Name}“: Länge und Breite bitte 0,5 bis 100 m, Höhe 1 bis 20 m.";
        if (!M(r.Flaeche, 0, 1e8) || !M(r.Umfang, 0, 1e6) || r.Flaeche > 0 != r.Umfang > 0) return $"„{r.Name}“: Fläche und Umfang passen nicht zusammen.";
        if (r.Schraegen is < 0 or > 2) return $"„{r.Name}“: keine, eine oder zwei Schrägen.";
        if (r.Schraegen > 0 && (!M(r.Knie, 0, r.H) || !M(r.SchraegTiefe, 1, r.B / r.Schraegen + 0.01))) return $"„{r.Name}“: Der Kniestock ist höher als der Raum oder die Schräge tiefer als der Raum breit.";
        if (r.Oeffnungen.Count > MaxOeffnungen || r.Arbeiten.Count > MaxArbeiten) return $"„{r.Name}“ enthält zu viele Einträge.";
        foreach (var o in r.Oeffnungen)
            if (o.Art is not ("fenster" or "tuer") || !M(o.B, 1, 2000) || !M(o.H, 1, 2000) || !M(o.Bruestung, 0, 2000) || o.Anzahl is < 1 or > 50) return $"„{r.Name}“: Ein Fenster oder eine Tür hat unmögliche Maße.";
        if (r.Schraegen == 0 && r.Oeffnungen.Any(o => o.H > r.H)) return $"„{r.Name}“: Ein Fenster oder eine Tür ist höher als der Raum.";
        if (r.Oeffnungen.Sum(o => o.B * o.H * o.Anzahl) / 10000 > WandBrutto(r) + 1e-6) return $"„{r.Name}“: Fenster und Türen sind größer als die Wände.";
        foreach (var a in r.Arbeiten) if (ArbeitProblem(a) is { } p) return $"„{r.Name}“: {p}";
        return null;
    }

    public static string? ArbeitProblem(RenoArbeit a)
    {
        if (Arten.All(x => x.Art != a.Art)) return $"Unbekannte Arbeit „{a.Art}“.";
        if (Ziele.All(x => x.Ziel != a.Ziel)) return $"Unbekannte Fläche „{a.Ziel}“.";
        if (a.Material.Length > 80) return "Der Materialname hat höchstens 80 Zeichen.";
        if (a.Packungen.Count is < 1 or > 4 || a.Packungen.Append(a.KleberSack).Append(a.FugenSack).Any(p => !M(p.Inhalt, 0.01, 100000) || p.Preis is < 0 or > 1000000)) return "Packungen brauchen einen Inhalt über 0 und einen Preis ab 0 Euro.";
        if (!M(a.Reserve, 0, 100) || !M(a.Tage, 0.25, 365) || !M(a.Trocken, -1, 10000)) return "Reserve 0 bis 100 %, Arbeitszeit 0,25 bis 365 Tage.";
        return a.Art switch
        {
            "farbe" => M(a.Verbrauch, 0.5, 50) && a.Anstriche is >= 1 and <= 10 ? null : "Ergiebigkeit 0,5 bis 50 m² je Liter und 1 bis 10 Anstriche.",
            "grund" => M(a.Verbrauch, 0.01, 5) ? null : "Grundierung 0,01 bis 5 Liter je m².",
            "putz" => M(a.Verbrauch, 0.1, 5) && M(a.Dicke, 1, 100) ? null : "Putz 1 bis 100 mm dick und 0,1 bis 5 kg je m² und mm.",
            "tapete" => M(a.B, 10, 500) && M(a.L, 100, 20000) && M(a.Rapport, 0, 500) && M(a.Zugabe, 0, 100) ? null : "Die Maße der Tapetenrolle passen nicht.",
            "fliesen" => M(a.L, 1, 400) && M(a.B, 1, 400) && M(a.Fuge, 0, 50) && M(a.Fugentiefe, 0, 50) && M(a.Kleber, 0, 50) && M(a.BisHoehe, 0, 2000) && a.Muster is "gerade" or "versetzt" or "diagonal" ? null : "Die Maße der Fliese passen nicht.",
            "boden" => M(a.L, 20, 1000) && M(a.B, 3, 500) && M(a.Fuge, 0, 50) && M(a.Versatz, 0, 200) ? null : "Die Maße der Diele passen nicht.",
            _ => M(a.L, 20, 1000) ? null : "Die Länge der Leiste passt nicht.",
        };
    }

    /// <summary>Neue Arbeit mit den Vorgaben aus den Quellen; alles ist änderbar, Preise trägt die Person ein.</summary>
    public static RenoArbeit Neu(string art)
    {
        static List<RenoPackung> P(params double[] i) => [.. i.Select(x => new RenoPackung { Inhalt = x })];
        var a = art switch
        {
            "farbe" => new RenoArbeit { Material = "Wandfarbe", Ziel = "waende", Verbrauch = 7, Anstriche = 2, Reserve = 10, Packungen = P(10, 5, 2.5), Trocken = 6 },
            "grund" => new RenoArbeit { Material = "Tiefgrund", Ziel = "waende", Verbrauch = 0.2, Packungen = P(10, 5), Trocken = 6 },
            "putz" => new RenoArbeit { Material = "Gipsputz", Ziel = "waende", Verbrauch = 0.8, Dicke = 10, Reserve = 5, Packungen = P(30), Trocken = 336 },
            "tapete" => new RenoArbeit { Material = "Tapete", Ziel = "waende", B = 53, L = 1005, Zugabe = 10, Packungen = P(1), Trocken = -1 },
            "fliesen" => new RenoArbeit { Material = "Fliesen", Ziel = "boden", L = 60, B = 30, Fuge = 3, Fugentiefe = 8, Kleber = 1.6, Reserve = 10, Packungen = P(6), Trocken = 24 },
            "boden" => new RenoArbeit { Material = "Laminat", Ziel = "boden", L = 138, B = 19.3, Fuge = 10, Versatz = 40, Reserve = 5, Packungen = P(8) },
            "sockel" => new RenoArbeit { Material = "Sockelleiste", Ziel = "boden", L = 240, Reserve = 10, Packungen = P(1) },
            _ => throw new ArgumentException($"Unbekannte Arbeit „{art}“."),
        };
        a.Art = art; a.Id = BizJson.NewId("a"); return a;
    }

    public static RenoRaum NeuerRaum(RenoBuch b, string name, double l, double br, double h)
    {
        if (b.Raeume.Count >= MaxRaeume) throw new InvalidOperationException($"Höchstens {MaxRaeume} Räume.");
        var n = name.Trim(); if (n.Length == 0) n = "Raum"; var frei = n; for (var i = 2; b.Raeume.Any(r => r.Name.Equals(frei, StringComparison.OrdinalIgnoreCase)); i++) frei = $"{n} {i}";
        var raum = new RenoRaum { Id = BizJson.NewId("r"), Name = frei, L = l, B = br, H = h };
        if (RaumProblem(raum) is { } p) throw new ArgumentException(p);
        b.Raeume.Add(raum); b.Aktiv = raum.Id; b.AktiveArbeit = ""; return raum;
    }

    public static RenoRaum? Aktiver(RenoBuch b) => b.Raeume.FirstOrDefault(r => r.Id == b.Aktiv) ?? b.Raeume.FirstOrDefault();
    public static RenoArbeit? AktiveArbeit(RenoBuch b) => Aktiver(b) is { } r ? r.Arbeiten.FirstOrDefault(a => a.Id == b.AktiveArbeit) ?? r.Arbeiten.FirstOrDefault() : null;

    // ---------------- Flächen ----------------

    static bool Frei(RenoRaum r) => r.Flaeche > 0;
    static double Grund(RenoRaum r) => Frei(r) ? r.Flaeche : r.L * r.B;
    static double Um(RenoRaum r) => Frei(r) ? r.Umfang : 2 * (r.L + r.B);
    /// <summary>Wände brutto in m²: Umfang × Höhe, bei Schrägen minus das, was über dem Kniestock fehlt (eine lange Wand und zwei Dreiecke je Schräge).</summary>
    static double WandBrutto(RenoRaum r) => (Um(r) * r.H - r.Schraegen * (r.H - r.Knie) * (r.L + r.SchraegTiefe)) / 10000;

    public static RenoFlaechen Flaechen(RenoRaum r, double uebermessenBis = 0)
    {
        var w = new List<string>(); string m(double cm) => N(cm / 100, "#,0.###");
        var boden = Grund(r) / 10000; var um = Um(r) / 100; var n = r.Schraegen;
        w.Add(Frei(r) ? $"Boden: {N(boden)} m² (Grundriss aus „Wohnung planen“)" : $"Boden: {m(r.L)} × {m(r.B)} = {N(boden)} m²");
        w.Add(Frei(r) ? $"Umfang: {N(um)} m (aus dem Grundriss)" : $"Umfang: 2 × ({m(r.L)} + {m(r.B)}) = {N(um)} m");
        double decke = boden, schraeg = 0; var brutto = WandBrutto(r);
        if (n > 0)
        {
            var s = Math.Sqrt(r.SchraegTiefe * r.SchraegTiefe + (r.H - r.Knie) * (r.H - r.Knie));
            decke = Math.Max(0, boden - n * r.L * r.SchraegTiefe / 10000); schraeg = n * r.L * s / 10000;
            w.Add($"Decke: {N(boden)} − {n} × {m(r.L)} × {m(r.SchraegTiefe)} = {N(decke)} m²");
            w.Add($"Schrägen: {n} × {m(r.L)} × {m(s)} (schräge Länge aus {m(r.SchraegTiefe)} und {m(r.H - r.Knie)}) = {N(schraeg)} m²");
            w.Add($"Wände: {N(um)} × {m(r.H)} − {n} × {m(r.H - r.Knie)} × ({m(r.L)} + {m(r.SchraegTiefe)}) = {N(brutto)} m²");
        }
        else { w.Add($"Decke: wie Boden = {N(decke)} m²"); w.Add($"Wände: {N(um)} × {m(r.H)} = {N(brutto)} m²"); }
        double offen = 0, abzug = 0;
        foreach (var o in r.Oeffnungen)
        {
            var einzeln = o.B * o.H / 10000; offen += einzeln * o.Anzahl; if (einzeln > uebermessenBis + 1e-9) abzug += einzeln * o.Anzahl;
            w.Add($"Abzug {(o.Art == "tuer" ? "Tür" : "Fenster")}: {o.Anzahl} × {m(o.B)} × {m(o.H)} = {N(einzeln * o.Anzahl)} m²");
        }
        var netto = Math.Max(0, brutto - offen); var aufmass = Math.Max(0, brutto - abzug);
        if (offen > 0) w.Add($"Wände ohne Öffnungen: {N(brutto)} − {N(offen)} = {N(netto)} m²");
        if (uebermessenBis > 0) w.Add($"Aufmaß für die Abrechnung: Öffnungen bis {N(uebermessenBis)} m² nicht abgezogen = {N(aufmass)} m²");
        var tuer = r.Oeffnungen.Where(o => o.Bruestung < 1).Sum(o => o.B * o.Anzahl) / 100; var sockel = Math.Max(0, um - tuer);
        w.Add($"Sockel: {N(um)} − {N(tuer, "#,0.###")} m Türbreite = {N(sockel)} m");
        return new(boden, decke, schraeg, brutto, offen, netto, aufmass, um, sockel, w);
    }

    /// <summary>Fläche einer Arbeit in m². Wandfliesen bis zu einer Höhe: nur der Teil der Öffnungen, der in diesem Streifen liegt, wird abgezogen.</summary>
    public static double ZielFlaeche(RenoRaum r, RenoArbeit a)
    {
        var f = Flaechen(r);
        if (a is { Art: "fliesen", Ziel: "waende", BisHoehe: > 0 } && a.BisHoehe < r.H)
        {
            if (r.Schraegen > 0 && a.BisHoehe > r.Knie) return f.Wand; // Streifen schneidet die Schräge: lieber die ganze Wand als zu wenig
            return Math.Max(0, Um(r) * a.BisHoehe - r.Oeffnungen.Sum(o => o.Anzahl * o.B * Math.Max(0, Math.Min(a.BisHoehe, o.Bruestung + o.H) - o.Bruestung))) / 10000;
        }
        return a.Ziel switch { "decke" => f.Decke + f.Schraege, "alles" => f.Wand + f.Decke + f.Schraege, "boden" => f.Boden, _ => f.Wand };
    }

    // ---------------- Material ----------------

    /// <summary>Tapete: Bahnen = Umfang ÷ Rollenbreite (aufgerundet), Bahnlänge = Höhe + Zugabe, mit Muster auf das nächste Vielfache des Rapports, Rollen aufgerundet.</summary>
    public static (int Bahnen, double Bahnlaenge, int JeRolle, int Rollen) Tapete(double umfang, double hoehe, double rolleB, double rolleL, double rapport, double zugabe)
    {
        var bahnen = Auf(umfang / rolleB); var len = hoehe + zugabe; if (rapport > 0) len = Auf(len / rapport) * rapport;
        var je = (int)Math.Floor(rolleL / len + 1e-9);
        if (je > 0) return (bahnen, len, je, Auf(bahnen / (double)je));
        throw new InvalidOperationException($"Eine Bahn braucht {N(len / 100)} m, die Rolle hat nur {N(rolleL / 100)} m.");
    }

    /// <summary>Überschlag für Fliesen: Fläche ÷ (Fliese mit Fuge), aufgerundet, dann Verschnitt, wieder aufgerundet.</summary>
    public static (int Ohne, int Mit) FliesenUeberschlag(double m2, double l, double b, double fugeMm, double prozent)
    {
        var ohne = Auf(m2 / ((l + fugeMm / 10) * (b + fugeMm / 10) / 10000)); return (ohne, Auf(ohne * (1 + prozent / 100)));
    }

    /// <summary>Fugenmörtel in kg je m². Maße der Fliese in cm, Fuge in mm, Dichte 1,6 kg/dm³.</summary>
    public static double Fugenmoertel(double l, double b, double breite, double tiefe) => (l + b) * 10 / (l * 10 * (b * 10)) * breite * tiefe * 1.6;

    static string Mitgenutzt(RenoVerlegung v) => v.Teile.Any(t => t.Art == "rest") ? " (Reststücke mitgenutzt)" : "";
    static int Auf(double v) => (int)Math.Ceiling(v - 1e-9);

    public static List<RenoBedarf> Bedarf(RenoRaum r)
    {
        var res = new List<RenoBedarf>();
        foreach (var a in r.Arbeiten)
        {
            void Add(string mat, double menge, string einheit, List<RenoPackung> packs, params string[] weg) =>
                res.Add(new(r.Id, a.Id, string.Join("|", a.Art, mat.Trim().ToLowerInvariant(), einheit, mat is "Fliesenkleber" or "Fugenmörtel" ? "" : N(a.L) + "x" + N(a.B), string.Join("/", packs.Select(p => $"{N(p.Inhalt)}:{p.Preis}"))), mat, menge, einheit, packs, [.. weg]));
            var mat = a.Material.Trim().Length > 0 ? a.Material.Trim() : ArtName(a.Art); var m2 = ZielFlaeche(r, a); var ziel = ZielName(a.Ziel);
            var plus = a.Reserve > 0 ? $" + {N(a.Reserve)} %" : ""; var f = 1 + a.Reserve / 100;
            switch (a.Art)
            {
                case "farbe": { var l = m2 / a.Verbrauch * a.Anstriche * f; Add(mat, l, "Liter", a.Packungen, $"{ziel}: {N(m2)} m² ÷ {N(a.Verbrauch)} m² je Liter × {a.Anstriche} {(a.Anstriche == 1 ? "Anstrich" : "Anstriche")}{plus} = {N(l)} Liter"); break; }
                case "grund": { var l = m2 * a.Verbrauch * f; Add(mat, l, "Liter", a.Packungen, $"{ziel}: {N(m2)} m² × {N(a.Verbrauch)} Liter je m²{plus} = {N(l)} Liter"); break; }
                case "putz": { var k = m2 * a.Dicke * a.Verbrauch * f; Add(mat, k, "kg", a.Packungen, $"{ziel}: {N(m2)} m² × {N(a.Dicke)} mm × {N(a.Verbrauch)} kg{plus} = {N(k)} kg"); break; }
                case "tapete":
                {
                    var fl = Flaechen(r); var teile = new List<string>(); var rollen = 0;
                    void T(string was, double um, double h) { if (um <= 0 || h <= 0) return; var t = Tapete(um, h, a.B, a.L, a.Rapport, a.Zugabe); rollen += t.Rollen; teile.Add($"{was}: {N(um / 100)} m ÷ {N(a.B / 100)} m = {t.Bahnen} Bahnen zu {N(t.Bahnlaenge / 100)} m, {t.JeRolle} je Rolle = {t.Rollen} {(t.Rollen == 1 ? "Rolle" : "Rollen")}"); }
                    if (a.Ziel is "waende" or "alles")
                    {
                        // Unter der Schräge steht nur die Kniestockwand: eigene, kürzere Bahnen – außer das Aufrunden auf ganze Rollen macht es teurer
                        double um = fl.Umfang * 100, knie = Math.Min(um, r.Schraegen * r.L); int R(double u, double h) => u > 0 && h > 0 ? Tapete(u, h, a.B, a.L, a.Rapport, a.Zugabe).Rollen : 0;
                        if (knie > 0 && R(um - knie, r.H) + R(knie, r.Knie) <= R(um, r.H)) { T("Wände ohne Kniestock", um - knie, r.H); T(r.Schraegen == 1 ? "Kniestockwand" : "Kniestockwände", knie, r.Knie); } else T("Wände", um, r.H);
                        if (r.Schraegen > 0) teile.Add("Giebelwände sind mit voller Raumhöhe gerechnet, obwohl die Bahnen unter der Schräge kürzer sind.");
                    }
                    if (a.Ziel is "decke" or "alles")
                    {
                        var db = Frei(r) ? fl.Decke * 10000 / r.L : r.B - r.Schraegen * r.SchraegTiefe;
                        T("Decke", db, r.L);
                        if (r.Schraegen > 0) T("Schrägen", r.Schraegen * r.L, Math.Sqrt(r.SchraegTiefe * r.SchraegTiefe + (r.H - r.Knie) * (r.H - r.Knie)));
                    }
                    if (a.Ziel == "boden") throw new InvalidOperationException("Tapete gehört an Wände oder Decke. Wähl eine andere Fläche.");
                    var mit = Auf(rollen * f); teile.Add($"Türen und Fenster sind nicht abgezogen{(a.Reserve > 0 ? $"; mit {N(a.Reserve)} % Reserve {mit} Rollen" : "")}.");
                    Add(mat, mit, "Rollen", a.Packungen, [.. teile]); break;
                }
                case "fliesen":
                {
                    int st; string weg;
                    if (Verlegeplan(r, a) is { } v) { st = Auf(v.Stueck * f); weg = $"Verlegeplan: {N(v.Stueck, "#,0")} Fliesen{Mitgenutzt(v)}{plus} = {N(st, "#,0")}"; }
                    else { var u = FliesenUeberschlag(m2, a.L, a.B, a.Fuge, a.Reserve); st = u.Mit; weg = $"{ziel}: {N(m2)} m² ÷ ({N(a.L + a.Fuge / 10)} × {N(a.B + a.Fuge / 10)} cm mit Fuge) = {N(u.Ohne, "#,0")}{plus} = {N(st, "#,0")} Fliesen"; }
                    Add(mat, st, "Stück", a.Packungen, weg);
                    if (a.Kleber > 0) Add("Fliesenkleber", m2 * a.Kleber, "kg", [a.KleberSack], $"Kleber: {N(m2)} m² × {N(a.Kleber)} kg = {N(m2 * a.Kleber)} kg");
                    var fu = Fugenmoertel(a.L, a.B, a.Fuge, a.Fugentiefe); if (fu > 0) Add("Fugenmörtel", m2 * fu, "kg", [a.FugenSack], $"Fugen: {N(m2)} m² × {N(fu, "0.###")} kg = {N(m2 * fu)} kg");
                    break;
                }
                case "boden":
                {
                    if (Verlegeplan(r, a) is { } v) { var st = Auf(v.Stueck * f); Add(mat, st, "Stück", a.Packungen, $"Verlegeplan: {N(v.Stueck, "#,0")} Dielen{Mitgenutzt(v)}{plus} = {N(st, "#,0")}"); }
                    else { var ohne = Auf(m2 / (a.L * a.B / 10000)); var p = Math.Max(a.Reserve, 10); var st = Auf(ohne * (1 + p / 100)); Add(mat, st, "Stück", a.Packungen, $"Boden: {N(m2)} m² ÷ ({N(a.L)} × {N(a.B)} cm) = {N(ohne, "#,0")} + {N(p)} % = {N(st, "#,0")} Dielen (kein Verlegeplan, weil der Raum nicht rechteckig ist)"); }
                    break;
                }
                default: { var s = Flaechen(r).Sockel; var st = Auf(s * f / (a.L / 100)); Add(mat, st, "Stück", a.Packungen, $"Sockel: {N(s)} m{plus} ÷ {N(a.L / 100)} m je Leiste = {st} {(st == 1 ? "Leiste" : "Leisten")}"); break; }
            }
        }
        return res;
    }

    /// <summary>Ganze Packungen für einen Bedarf: sind alle Preise bekannt, die günstigste Mischung; sonst die mit dem kleinsten Rest, bei Gleichstand mit weniger Packungen.</summary>
    public static List<(double Inhalt, int Anzahl, decimal Preis)> Packen(double menge, IReadOnlyList<RenoPackung> packs)
    {
        if (menge <= 1e-9) return [];
        var p = packs.Where(x => x.Inhalt > 0).OrderByDescending(x => x.Inhalt).ToList(); var mitPreis = p.All(x => x.Preis > 0);
        if (Genau(menge, p, mitPreis) is { } genau) return genau;
        int[]? best = null; (decimal, decimal, int) bk = default; var z = new int[p.Count];
        void Pruefe()
        {
            var inhalt = 0.0; var preis = 0m; for (var i = 0; i < p.Count; i++) { inhalt += z[i] * p[i].Inhalt; preis += z[i] * p[i].Preis; }
            var k = (mitPreis ? preis : 0m, (decimal)Math.Round(inhalt - menge, 4), z.Sum()); if (best is null || k.CompareTo(bk) < 0) { best = [.. z]; bk = k; }
        }
        // Von den kleineren Größen braucht keine Mischung sehr viele: Der größte Teil liegt immer in der günstigsten bzw. größten Packung.
        void Suche(int i, double rest)
        {
            if (i == p.Count - 1) { z[i] = rest > 1e-9 ? Auf(rest / p[i].Inhalt) : 0; Pruefe(); z[i] = 0; return; }
            var max = rest > 1e-9 ? Auf(rest / p[i].Inhalt) : 0; var min = Math.Max(0, max - 12);
            for (var n = max; n >= 0; n = n > min || n == 0 ? n - 1 : 0) { z[i] = n; Suche(i + 1, rest - n * p[i].Inhalt); }
            z[i] = 0;
        }
        Suche(0, menge);
        return [.. p.Select((x, i) => (x.Inhalt, best![i], x.Preis)).Where(x => x.Item2 > 0)];
    }

    /// <summary>Exakt: kleinste Kosten (dann kleinster Rest, dann wenige Packungen), die den Bedarf decken, Schritt für Schritt in der größten gemeinsamen Maßeinheit.
    /// Von den übrigen Größen braucht es zusammen weniger Packungen, als die günstigste Einheiten hat – sonst ließe sich ein Teil davon durch sie ersetzen. Nur dieser Rest wird durchgerechnet. null = zu feine Maße.</summary>
    static List<(double, int, decimal)>? Genau(double menge, List<RenoPackung> p, bool mitPreis)
    {
        var g = p.Select(x => (long)Math.Round(x.Inhalt * 10000)).ToArray(); if (p.Where((x, i) => g[i] < 1 || Math.Abs(x.Inhalt * 10000 - g[i]) > 1e-3).Any()) return null;
        var teiler = g.Aggregate((a, b) => { while (b != 0) (a, b) = (b, a % b); return a; }); for (var i = 0; i < g.Length; i++) g[i] /= teiler;
        var bedarf = Math.Ceiling(menge * 10000 / teiler - 1e-6); if (bedarf > 1e15) return null; var rest = Math.Max(1, (long)bedarf);
        var b0 = Enumerable.Range(0, g.Length).OrderBy(i => mitPreis ? p[i].Preis / g[i] : 0m).ThenByDescending(i => g[i]).First();
        var grenze = (double)g[b0] * g.Max(); var voll = rest > grenze ? (long)((rest - grenze) / g[b0]) : 0; if (voll > int.MaxValue / 2) return null; rest -= voll * g[b0]; if (rest > 400_000) return null;
        var k = new (decimal Preis, long Inhalt, int Anzahl)[rest + 1]; var von = new int[rest + 1];
        for (var m = 1L; m <= rest; m++)
            for (var i = 0; i < g.Length; i++)
            {
                var v = k[Math.Max(0, m - g[i])]; var n = (v.Preis + (mitPreis ? p[i].Preis : 0m), v.Inhalt + g[i], v.Anzahl + 1);
                if (i == 0 || n.CompareTo(k[m]) < 0) { k[m] = n; von[m] = i; }
            }
        var z = new int[g.Length]; z[b0] = (int)voll; for (var m = rest; m > 0; m -= g[von[m]]) z[von[m]]++;
        return [.. p.Select((x, i) => (x.Inhalt, z[i], x.Preis)).Where(x => x.Item2 > 0)];
    }

    /// <summary>Einkaufsliste: gleiches Material aus allen Räumen zusammengezählt und erst dann auf ganze Packungen gerundet. Kosten null = ein Preis fehlt.</summary>
    public static List<RenoPosten> Einkauf(RenoBuch b) => [.. b.Raeume.SelectMany(Bedarf).GroupBy(x => x.Schluessel).Select(g =>
    {
        var erst = g.First(); var menge = g.Sum(x => x.Menge); var packs = Packen(menge, erst.Packungen);
        return new RenoPosten(erst.Material, menge, erst.Einheit, packs, packs.All(p => p.Preis > 0) ? packs.Sum(p => p.Anzahl * p.Preis) : null,
            g.GroupBy(x => x.RaumId).ToDictionary(x => x.Key, x => menge > 0 ? x.Sum(y => y.Menge) / menge : 0));
    }).Where(p => p.Menge > 0)];

    /// <summary>Kosten je Raum: der Anteil am Posten der Einkaufsliste – die Summe der Räume ist die Summe der Liste.</summary>
    public static (Dictionary<string, decimal> JeRaum, decimal Summe, int OhnePreis) Kosten(RenoBuch b)
    {
        var posten = Einkauf(b); var summe = Math.Round(posten.Sum(p => p.Kosten ?? 0), 2, MidpointRounding.AwayFromZero);
        var genau = b.Raeume.ToDictionary(r => r.Id, r => posten.Sum(p => (p.Kosten ?? 0) * (decimal)p.JeRaum.GetValueOrDefault(r.Id))); var je = genau.ToDictionary(x => x.Key, x => Math.Floor(x.Value * 100) / 100);
        // Fehlende Cent bekommen die Räume mit dem größten abgeschnittenen Rest
        foreach (var id in genau.Keys.OrderByDescending(i => genau[i] - je[i]).Take((int)Math.Clamp((summe - je.Values.Sum()) * 100, 0, genau.Count)).ToList()) je[id] += 0.01m;
        return (je, summe, posten.Count(p => p.Kosten is null));
    }

    public static string PackText(RenoPosten p)
    {
        string Wort(int n) => p.Einheit switch { "Liter" => n == 1 ? "Eimer" : "Eimer", "kg" => n == 1 ? "Sack" : "Säcke", "Rollen" => n == 1 ? "Rolle" : "Rollen", _ => n == 1 ? "Packung" : "Packungen" };
        return string.Join(" + ", p.Packungen.Select(x => p.Einheit == "Rollen" && x.Inhalt == 1 ? $"{x.Anzahl} {Wort(x.Anzahl)}" : p.Einheit == "Stück" && x.Inhalt == 1 ? $"{x.Anzahl} Stück" : $"{x.Anzahl} {Wort(x.Anzahl)} zu {N(x.Inhalt)} {p.Einheit}"));
    }

    // ---------------- Verlegeplan ----------------

    /// <summary>Verlegeplan für den Boden eines rechteckigen Raums: Fliesen gerade oder halb versetzt, Dielen in Reihen mit Versatz. null = nur Überschlag möglich.</summary>
    public static RenoVerlegung? Verlegeplan(RenoRaum r, RenoArbeit a)
    {
        if (Frei(r) || a.Ziel != "boden" || r.L * r.B / Math.Max(1, a.L * a.B) > MaxTeile) return null;
        return a.Art == "boden" ? Dielen(r.L, r.B, a) : a.Art == "fliesen" && a.Muster != "diagonal" ? Fliesen(r.L, r.B, a) : null;
    }

    /// <summary>Fliesen Reihe für Reihe ab der linken oberen Ecke. Ein Reststück wird wiederverwendet, wenn es in beiden Richtungen groß genug ist.</summary>
    static RenoVerlegung Fliesen(double w, double h, RenoArbeit a)
    {
        var f = a.Fuge / 10; var teile = new List<RenoTeil>(); var reste = new List<(double B, double H)>(); var stueck = 0; var schnitt = 0;
        var zeile = 0;
        for (var y = 0.0; y < h - 1e-6; y += a.B + f, zeile++)
        {
            var th = Math.Min(a.B, h - y);
            for (var x = a.Muster == "versetzt" && zeile % 2 == 1 ? -(a.L + f) / 2 : 0; x < w - 1e-6; x += a.L + f)
            {
                var x0 = Math.Max(0, x); var tb = Math.Min(x + a.L, w) - x0; if (tb <= 1e-6) continue;
                if (tb > a.L - 1e-6 && th > a.B - 1e-6) { stueck++; teile.Add(new(x0, y, a.L, a.B, "ganz")); continue; }
                schnitt++;
                var i = reste.FindIndex(q => q.B >= tb - 1e-6 && q.H >= th - 1e-6); double qb = a.L, qh = a.B; var art = "schnitt";
                if (i >= 0) { (qb, qh) = reste[i]; reste.RemoveAt(i); art = "rest"; } else stueck++;
                // gerader Schnitt über die ganze Breite, dann der Rest des Streifens; 3 mm Sägeverlust
                if (qb - tb - 0.3 > 1) reste.Add((qb - tb - 0.3, qh)); if (qh - th - 0.3 > 1) reste.Add((tb, qh - th - 0.3));
                reste.Sort((p, q) => (p.B * p.H).CompareTo(q.B * q.H));
                teile.Add(new(x0, y, tb, th, art));
            }
        }
        var rb = teile.Count > 0 ? teile[^1].H : 0; var v = Verlust(stueck * a.L * a.B, teile.Sum(t => t.B * t.H));
        var ang = new List<string> { $"{N(stueck, "#,0")} Fliesen, davon {N(schnitt, "#,0")} Stellen mit Zuschnitt", $"Verschnitt im Plan: {N(v, "0.#")} %" };
        if (rb < a.B / 3 && rb < a.B - 1e-6) ang.Add($"Die letzte Reihe wird nur {N(rb, "0.#")} cm breit. Rück den Anfang ein, damit beide Ränder gleich breit werden.");
        return new(w, h, teile, stueck, v, ang);
    }

    static double Verlust(double gekauft, double verlegt) => gekauft > 0 ? (gekauft - verlegt) / gekauft * 100 : 0;

    /// <summary>Dielen: Reihen entlang der Länge. Das Endstück einer Reihe beginnt eine spätere, wenn es ab 40 cm lang ist und die Querfugen den Mindestversatz halten.
    /// Gesucht wird der sparsamste Plan: reihenweise mit verschiedenen Anfangslängen und als wiederkehrendes Muster (<see cref="Muster"/>). Gleiche Eingabe = gleicher Plan.
    /// Wird die letzte Reihe schmaler als 5 cm, teilt Trendo den Rest auf die erste und letzte Reihe auf.</summary>
    static RenoVerlegung Dielen(double lang, double breit, RenoArbeit a)
    {
        const double MinRest = 40, MinReihe = 5; var ang = new List<string>(); var rand = a.Fuge / 10;
        double W = lang - 2 * rand, H = breit - 2 * rand; var versatz = a.Versatz;
        if (versatz > a.L / 3) { versatz = a.L / 3; ang.Add($"Die Diele ist zu kurz für {N(a.Versatz)} cm Versatz. Gerechnet ist mit {N(versatz, "0.#")} cm."); }
        var reihen = Auf(H / a.B); var rest = H - (reihen - 1) * a.B; var erste = a.B;
        if (reihen > 1 && rest < MinReihe) { erste = rest = (a.B + rest) / 2; ang.Add($"Erste und letzte Reihe auf {N(erste, "0.#")} cm zuschneiden, sonst wäre die letzte schmaler als 5 cm."); }
        else if (reihen > 1 && rest < a.B - 1e-6) ang.Add($"Letzte Reihe auf {N(rest, "0.#")} cm zuschneiden.");
        double Hoehe(int z) => reihen == 1 ? H : z == 0 ? erste : z == reihen - 1 ? rest : a.B;
        var (teile, stueck, eng) = Reihenweise(null);
        if (!eng && W > a.L)
        {
            var mind = Auf(reihen * W / a.L);
            if (teile.Count <= 500) for (var s = a.L - 5; s >= Math.Min(MinRest, a.L / 4) && stueck > mind; s -= 5) if (Reihenweise(s) is { Eng: false } n && n.Stueck < stueck) (teile, stueck, eng) = n;
            if (stueck > mind && Muster(W, reihen, a.L, versatz, stueck, mind) is { } m) { var n = NachMuster(m); if (n.Stueck < stueck) (teile, stueck) = n; }
        }
        if (eng) ang.Add("An einer Stelle ließ sich der Mindestversatz nicht ganz einhalten.");
        var v2 = Verlust(stueck * a.L * a.B, W * H);
        ang.InsertRange(0, [$"{reihen} {(reihen == 1 ? "Reihe" : "Reihen")}, {N(stueck, "#,0")} Dielen, Versatz mindestens {N(versatz, "0.#")} cm", $"Verschnitt im Plan: {N(v2, "0.#")} %"]);
        return new(lang, breit, teile, stueck, v2, ang);

        // Reihen mit festen Anfangslängen: Anfang der einen und Ende einer anderen Reihe kommen aus derselben Diele, wenn beides hineinpasst
        (List<RenoTeil> Teile, int Stueck) NachMuster(double[] muster)
        {
            var s = Enumerable.Range(0, reihen).Select(z => muster[z % muster.Length]).ToArray(); var e = s.Select(x => Ende(W, x, a.L)).ToArray(); var ausRest = new HashSet<(int, bool)>(); var paare = 0;
            var freie = new Queue<int>(Enumerable.Range(0, reihen).OrderBy(z => e[z]).ThenBy(z => z));
            foreach (var z in Enumerable.Range(0, reihen).Where(z => s[z] >= MinRest).OrderByDescending(z => s[z]).ThenBy(z => z)) if (freie.Count > 0 && s[z] + e[freie.Peek()] <= a.L + 1e-6) { var q = freie.Dequeue(); paare++; ausRest.Add(z <= q ? (q, true) : (z, false)); }
            var l = new List<RenoTeil>(); var y = rand;
            for (var z = 0; z < reihen; y += Hoehe(z), z++)
                for (var x = 0.0; x < W - 1e-6;) { var b = x == 0 ? s[z] : Math.Min(a.L, W - x); var letzte = x + b > W - 1e-6; l.Add(new(rand + x, y, b, Hoehe(z), b > a.L - 1e-6 ? "ganz" : (x == 0 || letzte) && ausRest.Contains((z, x > 0)) ? "rest" : "schnitt")); x += b; }
            return (l, l.Count - paare);
        }

        (List<RenoTeil> Teile, int Stueck, bool Eng) Reihenweise(double? ersterAnfang)
        {
        var teile = new List<RenoTeil>(); var anfang = new List<double>(); var enden = new List<double>(); var stueck = 0; List<double> vorher = []; var y = rand; var eng = false;
        List<double> Fugen(double start) { var f = new List<double>(); for (var x = start; x < W - 1e-6; x += a.L) f.Add(x); return f; }
        bool Passt(double start, bool ende) { var f = Fugen(start); return f.All(x => vorher.All(v => Math.Abs(v - x) >= versatz - 1e-6)) && (!ende || f.Count == 0 || W - f[^1] >= Math.Min(MinRest, a.L / 4)); }
        for (var z = 0; z < reihen; z++)
        {
            var hoehe = Hoehe(z); double start; var art = "ganz";
            var i = anfang.FindIndex(x => Passt(x, true));
            if (i >= 0) { start = anfang[i]; anfang.RemoveAt(i); art = "rest"; }
            else
            {
                var kand = Enumerable.Range(0, Math.Max(1, (int)((a.L - Math.Min(MinRest, a.L / 4)) / 5) + 1)).Select(k => a.L - 5 * k).ToList();
                var ok = kand.Where(x => Passt(x, true)).ToList(); if (z == 0 && ersterAnfang is { } wunsch) ok.RemoveAll(x => Math.Abs(x - wunsch) > 1e-6); if (ok.Count == 0) ok = [.. kand.Where(x => Passt(x, false))];
                if (ok.Count > 0) start = ok[0]; else { start = kand.MaxBy(x => Fugen(x).SelectMany(q => vorher.Select(v => Math.Abs(v - q))).DefaultIfEmpty(1e9).Min()); eng = true; }
                stueck++; if (start < a.L - 1e-6) { art = "schnitt"; enden.Add(a.L - start); }
            }
            if (start > W) { if (art != "rest" && start - W >= MinRest) anfang.Add(start - W); start = W; if (art == "ganz") art = "schnitt"; }
            teile.Add(new(rand, y, start, hoehe, art));
            var pos = start;
            while (pos < W - 1e-6)
            {
                var b = Math.Min(a.L, W - pos); var t = "ganz";
                if (b < a.L - 1e-6)
                {
                    var e = enden.Where(q => q >= b - 1e-6).DefaultIfEmpty(0).Min();
                    if (e > 0) { enden.Remove(e); t = "rest"; } else { stueck++; t = "schnitt"; if (a.L - b >= MinRest) { anfang.Add(a.L - b); anfang.Sort(); } }
                }
                else stueck++;
                teile.Add(new(rand + pos, y, b, hoehe, t)); pos += b;
            }
            vorher = Fugen(start); y += hoehe;
        }
        return (teile, stueck, eng);
        }
    }

    /// <summary>Länge des letzten Stücks einer Reihe, die mit <paramref name="start"/> beginnt.</summary>
    static double Ende(double w, double start, double l) { var r = (w - start) % l; return r < 1e-6 || r > l - 1e-6 ? l : r; }

    /// <summary>Anfangslängen, die sich alle zwei, drei oder vier Reihen wiederholen und weniger Dielen brauchen als <paramref name="bisher"/>. Probiert werden die Grenzfälle
    /// der Regeln (kürzestes Stück, Versatz, Rest der Vorreihe), denn dort passen Anfang und Ende am besten in eine Diele. null = nichts Besseres.</summary>
    static double[]? Muster(double w, int reihen, double l, double versatz, int bisher, int mind)
    {
        const double MinRest = 40; var min = Math.Min(MinRest, l / 4); var r = Ende(w, 0, l); double Mod(double x) { x = (x % l + l) % l; return x < 1e-6 ? l : x; }
        double[] v = [min, MinRest, r - min, r - MinRest, r, l, l - min, l - MinRest, l / 2, r / 2, (r + l) / 2, r - l + MinRest, r + l - min, r + l - MinRest];
        var c = v.SelectMany(x => new[] { x, Mod(x + versatz), Mod(x - versatz), Mod(x - w) }).Select(x => Math.Round(x, 4)).Distinct().Where(x => x >= min - 1e-9 && x <= l && Ende(w, x, l) >= min - 1e-6).Order().ToArray();
        var e = c.Select(x => Ende(w, x, l)).ToArray(); var fest = c.Select((x, i) => (int)Math.Round((w - x - e[i]) / l) + 2).ToArray();
        bool Nachbar(int i, int k) { var d = Math.Abs(c[i] - c[k]); return d >= versatz - 1e-6 && l - d >= versatz - 1e-6; }
        double[]? best = null; Span<int> anzahl = stackalloc int[4], oben = stackalloc int[4], unten = stackalloc int[4], frei = stackalloc int[4];
        for (var i = 0; i < c.Length; i++)
            for (var k = 0; k < c.Length; k++)
            {
                if (!Nachbar(i, k)) continue; Probe([i, k], anzahl, oben, unten, frei);
                for (var m = 0; m < c.Length; m++) { if (!Nachbar(i, m)) continue; if (m > k) { Probe([i, k, i, m], anzahl, oben, unten, frei); Probe([k, i, m, i], anzahl, oben, unten, frei); } if (Nachbar(k, m)) Probe([i, k, m], anzahl, oben, unten, frei); }
                if (bisher <= mind) return best;
            }
        return best;

        void Probe(ReadOnlySpan<int> p, Span<int> anzahl, Span<int> oben, Span<int> unten, Span<int> frei)
        {
            var n = p.Length; var summe = 0;
            for (var i = 0; i < n; i++) { anzahl[i] = (reihen - i + n - 1) / n; summe += anzahl[i] * fest[p[i]]; oben[i] = unten[i] = i; }
            if (summe - reihen >= bisher) return; // selbst wenn jeder Anfang aus einem Rest käme
            for (var i = 1; i < n; i++) for (var k = i; k > 0; k--) { if (c[p[oben[k]]] > c[p[oben[k - 1]]]) (oben[k], oben[k - 1]) = (oben[k - 1], oben[k]); if (e[p[unten[k]]] < e[p[unten[k - 1]]]) (unten[k], unten[k - 1]) = (unten[k - 1], unten[k]); }
            for (var i = 0; i < n; i++) frei[i] = anzahl[unten[i]];
            for (int i = 0, q = 0; i < n; i++) { var s = c[p[oben[i]]]; if (s < MinRest) continue; var da = anzahl[oben[i]]; while (da > 0 && q < n && s + e[p[unten[q]]] <= l + 1e-6) { var x = Math.Min(da, frei[q]); da -= x; frei[q] -= x; summe -= x; if (frei[q] == 0) q++; } }
            if (summe >= bisher) return; bisher = summe; best = new double[n]; for (var i = 0; i < n; i++) best[i] = c[p[i]];
        }
    }

    /// <summary>Kleinster Abstand der Querfugen zwischen benachbarten Reihen eines Dielenplans (für Prüfung und Anzeige).</summary>
    public static double KleinsterVersatz(RenoVerlegung v)
    {
        var reihen = v.Teile.GroupBy(t => Math.Round(t.Y, 3)).OrderBy(g => g.Key).Select(g => g.OrderBy(t => t.X).Skip(1).Select(t => t.X).ToList()).ToList(); var min = double.MaxValue;
        for (var i = 1; i < reihen.Count; i++) foreach (var x in reihen[i]) foreach (var y in reihen[i - 1]) min = Math.Min(min, Math.Abs(x - y));
        return min;
    }

    // ---------------- Zeichnungen ----------------

    /// <summary>Grundriss oder Verlegeplan als Zeichnung (1 Einheit = 1 cm). Ganze Stücke hell, Zuschnitte mittel, Reststücke golden.</summary>
    public static Wissen.TimelineKit.Scene Zeichnung(RenoRaum r, RenoArbeit? a, bool papier = false)
    {
        var s = new List<Wissen.TimelineKit.Prim>(); var ink = papier ? "#1B1B1B" : "#EDE8DC"; var leise = papier ? "#555555" : "#A9A395"; var grund = papier ? "#FFFFFF" : "#101014";
        var v = a is null ? null : Verlegeplan(r, a); double k = Math.Max(0.3, Math.Max(r.L / 620, r.B / 280)), X0 = 64 * k, Y0 = 34 * k, F = 14 * k, W = r.L + 2 * X0, H = r.B + Y0 + 58 * k;
        s.Add(new Wissen.TimelineKit.PRect(0, 0, W, H, grund)); s.Add(new Wissen.TimelineKit.PRect(X0, Y0, r.L, r.B, papier ? "#EFEDE6" : "#1B1D21", leise));
        if (v is not null) foreach (var t in v.Teile) s.Add(new Wissen.TimelineKit.PRect(X0 + t.X, Y0 + t.Y, t.B, t.H, t.Art switch { "ganz" => papier ? "#D9D2C3" : "#4B4639", "rest" => papier ? "#E3B94A" : "#A37C14", _ => papier ? "#B5AB96" : "#70674F" }, papier ? "#6B6455" : "#15130F"));
        else if (r.Schraegen > 0) for (var i = 0; i < r.Schraegen; i++) { var y = i == 0 ? Y0 : Y0 + r.B - r.SchraegTiefe; s.Add(new Wissen.TimelineKit.PRect(X0, y, r.L, r.SchraegTiefe, papier ? "#DAD5C8" : "#2B2E34", leise, 0, true)); s.Add(new Wissen.TimelineKit.PText(X0 + r.L / 2, y + r.SchraegTiefe / 2 + F / 3, "Schräge", F, ink)); }
        s.Add(new Wissen.TimelineKit.PText(X0 + r.L / 2, Y0 - 10 * k, N(r.L / 100) + " m", F, ink, true)); s.Add(new Wissen.TimelineKit.PText(X0 - 8 * k, Y0 + r.B / 2, N(r.B / 100) + " m", F, ink, true, 1));
        if (v is not null)
        {
            var x = X0; foreach (var (farbe, wort) in new[] { (papier ? "#D9D2C3" : "#4B4639", "ganz"), (papier ? "#B5AB96" : "#70674F", "zugeschnitten"), (papier ? "#E3B94A" : "#A37C14", "Reststück") })
            { s.Add(new Wissen.TimelineKit.PRect(x, Y0 + r.B + 18 * k, 13 * k, 13 * k, farbe, leise)); s.Add(new Wissen.TimelineKit.PText(x + 19 * k, Y0 + r.B + 29 * k, wort, F, leise, false, -1)); x += (wort.Length * 8 + 38) * k; }
        }
        else s.Add(new Wissen.TimelineKit.PText(X0 + r.L / 2, Y0 + r.B + 26 * k, Frei(r) ? $"Nicht rechteckig: {N(r.Flaeche / 10000)} m². Gezeichnet ist ein Ersatzrechteck." : $"{N(r.L * r.B / 10000)} m² Boden, {N(r.H / 100)} m hoch", F, leise));
        return new(W, H, 0, 1, s, []);
    }

    // ---------------- Ablauf ----------------

    /// <summary>Übliche Reihenfolge im Raum: Putz, Fliesen (ihre Fläche vorher grundieren), dann Decke vor Wand und je Fläche Grund, Tapete, Farbe; zuletzt Boden (Grund, Farbe, Belag) und Sockel.</summary>
    static int Rang(RenoRaum r, RenoArbeit a)
    {
        static bool Trifft(string x, string y) => x == y || x == "alles" && y != "boden" || y == "alles" && x != "boden";
        return (a.Art, a.Ziel) switch
        {
            ("putz", _) => 0, ("grund", _) when r.Arbeiten.Any(f => f.Art == "fliesen" && Trifft(a.Ziel, f.Ziel)) => 1, ("fliesen", _) => 2,
            ("grund", "boden") => 8, ("grund", _) => 3, ("tapete", "decke" or "alles") => 4, ("farbe", "decke") => 5, ("tapete", _) => 6, ("farbe", "boden") => 9, ("farbe", _) => 7, ("boden", _) => 10, _ => 11,
        };
    }

    /// <summary>Wann alles fertig ist: letzter Arbeitstag und, wenn danach noch etwas trocknet, der Tag, ab dem es trocken ist.</summary>
    public static string FertigText(IReadOnlyCollection<RenoSchritt> plan)
    {
        var bis = plan.Max(x => x.Bis); var trocken = plan.Max(x => x.Weiter); var offen = plan.GroupBy(x => x.RaumId).Any(g => g.Last().Info.StartsWith("Trockenzeit fehlt", StringComparison.Ordinal));
        return (trocken > bis.AddDays(1) ? $"Letzte Arbeit am {BizJson.Text(bis)}. Danach trocknet es noch, fertig ab {BizJson.Text(trocken)}." : $"Fertig am {BizJson.Text(bis)}.") + (offen ? " Dazu kommt Trockenzeit, die noch fehlt." : "");
    }

    /// <summary>Ablaufplan für eine Person: je Raum in der üblichen Reihenfolge, Wartezeiten eingehalten; während ein Raum trocknet, geht es im nächsten weiter.
    /// Eine Nacht (12 Stunden) zählt als Trockenzeit, darüber hinaus zählen ganze Tage. Arbeitszeiten schätzt die Person.</summary>
    public static List<RenoSchritt> Ablauf(RenoBuch b, DateOnly heute)
    {
        var start = BizJson.Datum(b.Beginn) ?? heute; var frei = start; var res = new List<RenoSchritt>();
        var offen = b.Raeume.Where(r => r.Arbeiten.Count > 0).Select(r => (Raum: r, Offen: new Queue<RenoArbeit>(r.Arbeiten.OrderBy(a => Rang(r, a))))).ToList(); var bereit = offen.ToDictionary(o => o.Raum.Id, _ => start);
        while (offen.Any(o => o.Offen.Count > 0))
        {
            var o = offen.Where(x => x.Offen.Count > 0).MinBy(x => bereit[x.Raum.Id] > frei ? bereit[x.Raum.Id] : frei); var a = o.Offen.Dequeue();
            var von = bereit[o.Raum.Id] > frei ? bereit[o.Raum.Id] : frei; var bis = von.AddDays(Auf(a.Tage) - 1); frei = bis.AddDays(1);
            var weiter = frei.AddDays(a.Trocken > 12 ? Auf((a.Trocken - 12) / 24) : 0); bereit[o.Raum.Id] = weiter;
            var info = a.Trocken < 0 ? "Trockenzeit fehlt. Trag sie von der Packung ein." : a.Trocken == 0 ? "Keine Wartezeit" : a.Trocken >= 48 ? $"{N(a.Trocken / 24, "0.#")} Tage trocknen lassen" : $"{N(a.Trocken)} Stunden trocknen lassen" + (a.Art == "farbe" && a.Anstriche > 1 ? ", auch zwischen den Anstrichen" : "");
            res.Add(new(o.Raum.Id, a.Id, $"{o.Raum.Name}: {ArtName(a.Art)}" + (a.Art is "farbe" or "tapete" or "putz" or "grund" ? $" ({ZielName(a.Ziel)})" : ""), von, bis, weiter, info));
        }
        return res;
    }

    /// <summary>Kurzer Satz, wann eine Fachkraft nötig ist.</summary>
    public static string? Sicherheit(RenoArbeit a) => a.Art switch
    {
        "fliesen" => "Dusche und Wannenbereich brauchen eine Abdichtung unter den Fliesen. Lass sie von einem Fachbetrieb machen.",
        "putz" => "Risse in tragenden Wänden, Feuchte und Schimmel vorher von einer Fachkraft ansehen lassen.",
        "farbe" or "tapete" => "Steckdosen und Schalter nimmt nur eine Elektrofachkraft ab.",
        "boden" => "Vor dem Bohren und Nageln klären, ob Leitungen oder eine Fußbodenheizung im Boden liegen.",
        _ => null,
    };

    // ---------------- Übernahme und Austausch ----------------

    /// <summary>Räume aus „Wohnung planen“ übernehmen (Maße, Fenster, Türen, Schrägen). Vorhandene Räume bleiben; gleiche Namen bekommen eine Nummer.</summary>
    public static int AusGrundriss(RenoBuch b, JsonObject grundriss)
    {
        var n = 0;
        foreach (var plan in FloorPlan.Levels(grundriss))
            foreach (var r in plan.Rooms.Where(r => r.Points.Count >= 3 && r.Area >= 2500))
            {
                var xs = r.Points.Select(p => p.X).ToList(); var ys = r.Points.Select(p => p.Y).ToList(); double w = xs.Max() - xs.Min(), h = ys.Max() - ys.Min();
                var rechteck = r.Points.Count == 4 && Math.Abs(w * h - r.Area) < 1; double l = Math.Max(w, h), br = Math.Min(w, h);
                var neu = NeuerRaum(b, r.Name.Length > 50 ? r.Name[..50] : r.Name, Math.Max(50, Math.Round(l, 1)), Math.Max(50, Math.Round(br, 1)), r.Height);
                if (!rechteck) { neu.Flaeche = r.Area; neu.Umfang = r.Perimeter; }
                neu.Schraegen = Math.Clamp(r.SlopeSides, 0, 2); neu.Knie = Math.Min(r.Knee, neu.H); if (neu.Schraegen > 0) neu.SchraegTiefe = Math.Clamp(r.SlopeDepth, 1, neu.B / neu.Schraegen);
                neu.Oeffnungen = [.. plan.OpeningsOf(r).Select(o => o.O).GroupBy(o => (o.Kind, B: Math.Round(o.Width, 1), H: Math.Round(o.Height, 1), o.Sill)).Select(g => new RenoOeffnung { Art = g.Key.Kind == "fenster" ? "fenster" : "tuer", B = g.Key.B, H = g.Key.H, Bruestung = g.Key.Kind == "fenster" ? g.Key.Sill : 0, Anzahl = g.Count() })];
                if (RaumProblem(neu) is { } p) { b.Raeume.Remove(neu); throw new InvalidOperationException(p + " Nichts übernommen."); }
                n++;
            }
        return n > 0 ? n : throw new InvalidOperationException("Im Grundriss gibt es noch keinen Raum.");
    }

    public static readonly string[] CsvKopf = ["Raum", "Länge m", "Breite m", "Höhe m", "Schrägen", "Kniestock m", "Schrägentiefe m", "Öffnungen", "Boden m²", "Decke m²", "Schrägfläche m²", "Wände m²", "Wände ohne Öffnungen m²", "Aufmaß Wände m²", "Umfang m", "Sockel m"];

    public static string AufmassCsv(RenoBuch b)
    {
        static string Z(double v) => v.ToString("0.###", De); var sb = new StringBuilder(string.Join(";", CsvKopf)).Append("\r\n");
        foreach (var r in b.Raeume)
        {
            var f = Flaechen(r, b.UebermessenBis);
            sb.Append(string.Join(";", ExportZelle.Csv(r.Name), Z(r.L / 100), Z(r.B / 100), Z(r.H / 100), r.Schraegen, r.Schraegen > 0 ? Z(r.Knie / 100) : "", r.Schraegen > 0 ? Z(r.SchraegTiefe / 100) : "",
                ExportZelle.Csv(string.Join(" + ", r.Oeffnungen.Select(o => $"{o.Anzahl} {(o.Art == "tuer" ? "Tür" : "Fenster")} {Z(o.B / 100)} x {Z(o.H / 100)}"))),
                Z(f.Boden), Z(f.Decke), Z(f.Schraege), Z(f.WandBrutto), Z(f.Wand), Z(f.WandAufmass), Z(f.Umfang), Z(f.Sockel))).Append("\r\n");
        }
        return sb.ToString();
    }

    /// <summary>Räume aus CSV (Spalten Raum, Länge m, Breite m, Höhe m; Schrägen und Öffnungen wie im Export). Fehlerhafte Zeilen werden mit Grund übersprungen.</summary>
    public static (int Neu, List<string> Uebersprungen) AufmassEinlesen(RenoBuch b, string csv)
    {
        var rows = Shop.ParseCsv(csv); if (rows.Count == 0) throw new InvalidOperationException("Die Datei ist leer.");
        var kopf = rows[0].Select(x => x.Trim()).ToList(); int S(string n) => kopf.FindIndex(k => k.Equals(n, StringComparison.OrdinalIgnoreCase));
        if (CsvKopf.Take(4).Any(k => S(k) < 0)) throw new InvalidOperationException("Es fehlen Spalten. Nötig sind „Raum“, „Länge m“, „Breite m“ und „Höhe m“.");
        static double? Cm(string t) => double.TryParse(t.Replace('.', ','), NumberStyles.AllowDecimalPoint, De, out var v) && v <= 1000 ? Math.Round(v * 100, 2) : null;
        var neu = 0; var weg = new List<string>();
        for (var i = 1; i < rows.Count; i++)
        {
            var z = rows[i]; string F(string n) => S(n) is >= 0 and var c && c < z.Length ? ExportZelle.Zurueck(z[c].Trim()) : "";
            if (Cm(F("Länge m")) is not { } l || Cm(F("Breite m")) is not { } br || Cm(F("Höhe m")) is not { } h) { weg.Add($"Zeile {i + 1}: Länge, Breite oder Höhe ist keine Zahl"); continue; }
            var oe = new List<RenoOeffnung>(); var ok = true;
            foreach (var t in F("Öffnungen").Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var m = System.Text.RegularExpressions.Regex.Match(t, @"^(\d{1,2}) (Tür|Fenster) ([\d.,]+) ?[x×] ?([\d.,]+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
                if (!m.Success || Cm(m.Groups[3].Value) is not { } ob || Cm(m.Groups[4].Value) is not { } oh) { ok = false; break; }
                var tuer = m.Groups[2].Value.StartsWith("T", StringComparison.OrdinalIgnoreCase); oe.Add(new() { Art = tuer ? "tuer" : "fenster", B = ob, H = oh, Bruestung = tuer ? 0 : 90, Anzahl = int.Parse(m.Groups[1].Value, De) });
            }
            if (!ok) { weg.Add($"Zeile {i + 1}: Öffnungen bitte wie „1 Tür 0,885 x 2,01 + 2 Fenster 1,2 x 1,3“"); continue; }
            var aktiv = b.Aktiv; RenoRaum? r = null;
            try
            {
                r = NeuerRaum(b, F("Raum"), l, br, h); r.Oeffnungen = oe;
                if (F("Schrägen") is "1" or "2") { r.Schraegen = F("Schrägen")[0] - '0'; r.Knie = Cm(F("Kniestock m")) ?? 100; r.SchraegTiefe = Cm(F("Schrägentiefe m")) ?? 150; }
                if (RaumProblem(r) is { } p) throw new ArgumentException(p); neu++;
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException) { if (r is not null) b.Raeume.Remove(r); b.Aktiv = aktiv; weg.Add($"Zeile {i + 1}: {e.Message}"); }
        }
        return (neu, weg);
    }

    public static string EinkaufCsv(RenoBuch b)
    {
        var sb = new StringBuilder("Material;Bedarf;Einheit;Packungen;Kosten Euro\r\n");
        foreach (var p in Einkauf(b)) sb.Append(string.Join(";", ExportZelle.Csv(p.Material), p.Menge.ToString("0.##", De), p.Einheit, ExportZelle.Csv(PackText(p)), p.Kosten?.ToString("0.00", De) ?? "")).Append("\r\n");
        return sb.ToString();
    }

    /// <summary>PDF: Einkaufsliste mit Kosten, Aufmaß je Raum mit Rechenweg und Verlegeplan, Ablauf und Quellen.</summary>
    public static int Pdf(RenoBuch b, string path, DateOnly heute)
    {
        if (b.Raeume.Count == 0) throw new InvalidOperationException("Leg zuerst einen Raum an.");
        using var pdf = new BizPdf("Aufmaß und Einkaufsliste", "") /* T-0826a: Trendo ist nicht der Autor */; pdf.Footer = Hinweis; var k = Kosten(b);
        void Titel(string t) { pdf.Y += 4; pdf.Need(28); pdf.Write(t, 13, true); pdf.Y += 1; }
        pdf.Write(b.Name, 16, true); var ein = Einkauf(b);
        if (ein.Count > 0)
        {
            Titel("Einkaufsliste");
            pdf.Table(["Material", "Bedarf", "Packungen", "Kosten"], [50, 30, 62, 28], "lrlr", ein.Select(p => new[] { p.Material, $"{N(p.Menge)} {p.Einheit}", PackText(p), p.Kosten is { } e ? BizJson.Euro(e) : "Preis fehlt" }).Append(["Summe", "", k.OhnePreis == 0 ? "" : k.OhnePreis == 1 ? "1 Posten ohne Preis" : $"{k.OhnePreis} Posten ohne Preis", BizJson.Euro(k.Summe)]), 9, i => i == ein.Count);
        }
        foreach (var r in b.Raeume)
        {
            Titel("Aufmaß " + r.Name); foreach (var z in Flaechen(r, b.UebermessenBis).Rechenweg) pdf.Write(z, 9.5);
            foreach (var x in Bedarf(r)) foreach (var z in x.Rechenweg) pdf.Write($"{x.Material}: {z}", 9.5);
            if (ein.Count > 0) pdf.Write($"Materialkosten: {BizJson.Euro(k.JeRaum[r.Id])}", 9.5, true);
            foreach (var a in r.Arbeiten) if (Verlegeplan(r, a) is { } v) { pdf.Y += 2; pdf.Need(95); pdf.Write("Verlegeplan " + a.Material, 10.5, true); HausPdf.Zeichnung(pdf, Zeichnung(r, a, true), 80); foreach (var z in v.Angaben) pdf.Write(z, 9.5); }
        }
        var ab = Ablauf(b, heute);
        if (ab.Count > 0) { Titel("Ablauf"); pdf.Table(["Von", "Bis", "Arbeit", "Danach"], [22, 22, 66, 60], "llll", ab.Select(s => new[] { BizJson.Text(s.Von), BizJson.Text(s.Bis), s.Titel, s.Info }), 9); pdf.Y += 2; pdf.Write(FertigText(ab), 10, true); }
        Titel("Quellen"); foreach (var q in Quellen) pdf.Write($"{q.Titel}. Stand: {q.Stand}.", 8.5);
        return pdf.Save(path);
    }

    public static RenoBuch BeispielBuch()
    {
        var b = new RenoBuch { Name = "Wohnung renovieren", Aktiv = "r-wohnen", AktiveArbeit = "a-boden" };
        RenoArbeit A(string art, string id, string mat, params decimal[] preise) { var a = Neu(art); a.Id = id; a.Material = mat; for (var i = 0; i < preise.Length && i < a.Packungen.Count; i++) a.Packungen[i].Preis = preise[i]; return a; }
        b.Raeume.Add(new() { Id = "r-wohnen", Name = "Wohnzimmer", L = 500, B = 400, H = 250, Oeffnungen = [new() { Art = "tuer", B = 88.5, H = 201, Bruestung = 0 }, new() { B = 150, H = 130 }],
            Arbeiten = [A("farbe", "a-farbe", "Wandfarbe weiß"), A("boden", "a-boden", "Laminat Eiche"), A("sockel", "a-sockel", "Sockelleiste weiß")] });
        b.Raeume.Add(new() { Id = "r-dach", Name = "Schlafzimmer", L = 450, B = 380, H = 240, Schraegen = 1, Knie = 110, SchraegTiefe = 130, Oeffnungen = [new() { Art = "tuer", B = 88.5, H = 201, Bruestung = 0 }, new() { B = 100, H = 120 }],
            Arbeiten = [A("tapete", "a-tapete", "Vliestapete"), A("farbe", "a-decke", "Wandfarbe weiß")] });
        b.Raeume[1].Arbeiten[0].Rapport = 64; b.Raeume[1].Arbeiten[1].Ziel = "decke";
        b.Raeume.Add(new() { Id = "r-bad", Name = "Bad", L = 260, B = 200, H = 250, Oeffnungen = [new() { Art = "tuer", B = 76, H = 201, Bruestung = 0 }], Arbeiten = [A("fliesen", "a-fliesen", "Bodenfliese grau")] });
        return b;
    }
}
