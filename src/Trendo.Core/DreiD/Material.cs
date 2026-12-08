using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Trendo.Core.DreiD;

/// <summary>Eine Schicht: Art, Farben, Maße in Millimetern und Regler von 0 bis 1. Was ein Wert bedeutet, steht je Art in <see cref="MaterialKern.Arten"/>.</summary>
public sealed class MatEbene
{
    public string Id { get; set; } = "";
    public string Art { get; set; } = "rauschen";
    public string Name { get; set; } = "";
    public bool An { get; set; } = true;
    public string Farbe { get; set; } = "#9A8F82";
    public string Farbe2 { get; set; } = "#7D7368";
    /// <summary>Deckkraft bzw. Menge, 0 … 1.</summary>
    public double Menge { get; set; } = 1;
    /// <summary>Größe des Musters in mm: Steinlänge, Dielenbreite, Korn, Fadenabstand, Fleckgröße.</summary>
    public double Groesse { get; set; } = 10;
    /// <summary>Zweites Maß in mm: Steinhöhe, Dielenlänge.</summary>
    public double Groesse2 { get; set; } = 10;
    /// <summary>Fugenbreite in mm.</summary>
    public double Fuge { get; set; } = 2;
    /// <summary>Relief in mm.</summary>
    public double Tiefe { get; set; } = 1;
    public double Rauheit { get; set; } = .7;
    /// <summary>Farb- und Rauheitsunterschiede, 0 … 1.</summary>
    public double Streuung { get; set; } = .5;
    /// <summary>Verband bei Ziegel und Fliesen: 0 Kreuzfuge, 1 halber Versatz, 2 Drittelversatz.</summary>
    public int Verband { get; set; } = 1;
}

/// <summary>Ein Punkt 0 … 1 im Foto.</summary>
public sealed class MatPunkt { public double X { get; set; } public double Y { get; set; } }

public sealed class MatFoto
{
    /// <summary>Ecken im Foto: links oben, rechts oben, rechts unten, links unten.</summary>
    public List<MatPunkt> Ecken { get; set; } = [new() { X = 0, Y = 0 }, new() { X = 1, Y = 0 }, new() { X = 1, Y = 1 }, new() { X = 0, Y = 1 }];
    public double Licht { get; set; } = .8;
    public double Relief { get; set; } = 2;
    public double Rauheit { get; set; } = .7;
    public bool Hell { get; set; } = true;
    public bool Metall { get; set; }
}

public sealed class MatProjekt
{
    public string Name { get; set; } = "Material";
    /// <summary>Kantenlänge der quadratischen Kachel in cm.</summary>
    public double Cm { get; set; } = 100;
    public int Saat { get; set; } = 1;
    public int Px { get; set; } = 2048;
    /// <summary>ebenen, foto oder karten.</summary>
    public string Quelle { get; set; } = "ebenen";
    public List<MatEbene> Ebenen { get; set; } = [];
    public MatFoto Foto { get; set; } = new();
    /// <summary>Bilddateien (Name im Bildordner) je Rolle: foto, farbe, normal, normaldx, rauheit, metall, hoehe, ao, orm.</summary>
    public Dictionary<string, string> Bilder { get; set; } = [];
    /// <summary>Relief der Höhenkarte in mm (nur bei eingelesenen Karten).</summary>
    public double ReliefMm { get; set; } = 5;
    /// <summary>Herkunft und Lizenz des Ausgangsmaterials, wandert in jeden Export.</summary>
    public string Herkunft { get; set; } = "";
    public string Vorschau { get; set; } = "kugel";
    /// <summary>Eigenes Modell für die Vorschau (Datei im Bildordner) und seine größte Kante in cm.</summary>
    public string Modell { get; set; } = "";
    public double ModellCm { get; set; } = 30;
}

public sealed record MatArt(string Id, string Name, string Satz, string[] Felder);

/// <summary>T-0824b „Materialien &amp; Texturen“: Dokument, Arten, Vorlagen und Prüfung der Eingaben. Gerechnet wird in <see cref="MaterialRechner"/>.</summary>
public static partial class MaterialKern
{
    public const int MaxEbenen = 12;
    public static readonly int[] Aufloesungen = [512, 1024, 2048, 4096];

    /// <summary>Felder: g = Größe, h = zweites Maß, f = Fuge, t = Relief, r = Rauheit, s = Unterschiede, 1 und 2 = Farben, m = Menge, v = Verband.</summary>
    public static readonly MatArt[] Arten =
    [
        new("rauschen", "Grundfläche", "Gleichmäßige Fläche mit feinem Korn", ["1", "2", "g:Korngröße mm", "t", "r", "s"]),
        new("ziegel", "Ziegel und Fliesen", "Steine mit Fugen im Verband", ["1", "2:Fugenfarbe", "g:Länge mm", "h:Höhe mm", "f", "t", "r", "s", "v"]),
        new("holz", "Holz", "Dielen mit Maserung und Poren", ["1", "2:Maserung", "g:Dielenbreite mm", "h:Dielenlänge mm", "f", "t", "r", "s"]),
        new("putz", "Putz und Beton", "Korn, Poren und Wolken", ["1", "2:Wolken", "g:Korn mm", "t", "r", "s"]),
        new("stoff", "Stoff", "Gewebe aus Kette und Schuss", ["1:Kette", "2:Schuss", "g:Fadenabstand mm", "t", "r", "s"]),
        new("metall", "Metall", "Gebürstet, mit feinen Kratzern", ["1:Metallfarbe", "g:Strichlänge mm", "t", "r", "s"]),
        new("schmutz", "Schmutz in Vertiefungen", "Sammelt sich dort, wo es tief ist", ["1", "m", "g:Fleckgröße mm", "r"]),
        new("flecken", "Flecken", "Wolkige Verfärbung", ["1", "m", "g:Fleckgröße mm", "r"]),
        new("abrieb", "Abrieb an Kanten", "Hellere, glattere Kanten", ["1", "m", "g:Fleckgröße mm", "r"]),
        new("rost", "Rost", "Deckt Metall ab und wird matt", ["1", "2", "m", "g:Fleckgröße mm", "t", "r"]),
    ];
    public static MatArt Art(string id) => Arten.FirstOrDefault(a => a.Id == id) ?? throw new ArgumentException($"Die Schicht „{id}“ gibt es nicht.");
    /// <summary>Schichten, die eine ganze Fläche bilden. Alle anderen legen sich darüber.</summary>
    public static bool IstGrund(string art) => art is "rauschen" or "ziegel" or "holz" or "putz" or "stoff" or "metall";

    static readonly JsonSerializerOptions Opt = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, MaxDepth = 16, NumberHandling = JsonNumberHandling.Strict };
    public static JsonObject Json(MatProjekt p) => JsonSerializer.SerializeToNode(p, Opt)!.AsObject();
    public static MatProjekt Lesen(JsonObject d)
    {
        MatProjekt p;
        try { p = d.Deserialize<MatProjekt>(Opt) ?? new(); } catch (Exception e) when (e is JsonException or InvalidOperationException or NotSupportedException) { throw new InvalidDataException("Das Material ist beschädigt und lässt sich nicht lesen.", e); }
        if (p.Ebenen is null || p.Foto?.Ecken is null || p.Bilder is null || p.Ebenen.Any(e => e is null) || p.Foto.Ecken.Any(e => e is null)) throw new InvalidDataException("Das Material ist beschädigt und lässt sich nicht lesen.");
        return Problem(p) is { } g ? throw new InvalidDataException(g) : p;
    }

    public static string? Problem(MatProjekt p)
    {
        static bool In(double v, double a, double b) => double.IsFinite(v) && v >= a && v <= b;
        if (p.Name is null || p.Name.Trim().Length is 0 or > 60) return "Der Name braucht 1 bis 60 Zeichen.";
        if (!In(p.Cm, 1, 1000)) return "Die Kachel muss zwischen 1 und 1000 cm groß sein.";
        if (!Aufloesungen.Contains(p.Px)) return "Diese Auflösung gibt es nicht.";
        if (p.Saat is < 0 or > 999999) return "Die Variante muss zwischen 0 und 999999 liegen.";
        if (p.Quelle is not ("ebenen" or "foto" or "karten")) return "Die Quelle des Materials ist unbekannt.";
        if (p.Ebenen.Count > MaxEbenen) return $"Mehr als {MaxEbenen} Schichten gehen nicht.";
        if (p.Herkunft is null || p.Herkunft.Length > 500) return "Die Herkunft darf höchstens 500 Zeichen haben.";
        if (!In(p.ReliefMm, 0, 200) || !In(p.Foto.Relief, 0, 200)) return "Das Relief muss zwischen 0 und 200 mm liegen.";
        if (!In(p.Foto.Licht, 0, 1) || !In(p.Foto.Rauheit, .02, 1)) return "Lichtausgleich geht von 0 bis 1, Rauheit von 0,02 bis 1.";
        if (p.Foto.Ecken.Count != 4 || p.Foto.Ecken.Any(e => !In(e.X, 0, 1) || !In(e.Y, 0, 1))) return "Die vier Ecken im Foto sind ungültig.";
        if (!In(p.ModellCm, .1, 10000)) return "Das Modell muss zwischen 0,1 und 10000 cm groß sein.";
        if (MaterialVorschau.Formen.All(f => f.Id != p.Vorschau) || p.Modell is null || !DateiOk(p.Modell, true)) return "Die Vorschau-Einstellung ist ungültig.";
        if (p.Bilder.Count > 9 || p.Bilder.Any(b => !DateiOk(b.Value, false))) return "Die Bildliste ist ungültig.";
        foreach (var e in p.Ebenen)
        {
            if (Arten.All(a => a.Id != e.Art)) return "Eine Schicht hat eine unbekannte Art.";
            if (string.IsNullOrEmpty(e.Id) || p.Ebenen.Count(x => x.Id == e.Id) > 1 || e.Name is null or { Length: > 60 }) return "Eine Schicht hat keine gültige Kennung.";
            if (!FarbeOk(e.Farbe) || !FarbeOk(e.Farbe2)) return "Farben bitte als #RRGGBB eintragen, zum Beispiel #8A5A44.";
            if (!In(e.Groesse, .05, 10000) || !In(e.Groesse2, .05, 10000)) return "Größen müssen zwischen 0,05 und 10000 mm liegen.";
            if (!In(e.Fuge, 0, 100) || !In(e.Tiefe, 0, 100)) return "Fuge und Relief müssen zwischen 0 und 100 mm liegen.";
            if (!In(e.Menge, 0, 1) || !In(e.Streuung, 0, 1) || !In(e.Rauheit, .02, 1)) return "Regler gehen von 0 bis 1, Rauheit von 0,02 bis 1.";
            if (e.Verband is < 0 or > 2) return "Den Verband gibt es nicht.";
        }
        return null;
    }

    static bool DateiOk(string? s, bool leer) => s is not null && (leer || s.Length > 0) && s.Length <= 80 && !s.Contains("..") && s.All(c => char.IsAsciiLetterOrDigit(c) || c is (char)46 or (char)45);
    public static bool FarbeOk(string? s) => s is { Length: 7 } && s[0] == '#' && s.Skip(1).All(char.IsAsciiHexDigit);
    public static (float R, float G, float B) Linear(string hex)
    {
        static float L(string h, int i) => ZuLinear(int.Parse(h.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255f);
        return (L(hex, 1), L(hex, 3), L(hex, 5));
    }
    /// <summary>sRGB nach IEC 61966-2-1.</summary>
    public static float ZuLinear(float c) => c <= .04045f ? c / 12.92f : MathF.Pow((c + .055f) / 1.055f, 2.4f);
    public static float ZuSrgb(float c) => c <= .0031308f ? c * 12.92f : 1.055f * MathF.Pow(c, 1 / 2.4f) - .055f;

    /// <summary>Metallfarben als Reflexion bei senkrechtem Blick (F0). Werte: physicallybased.info (Programmschnittstelle), abgerufen 08.12.2026, von linear nach sRGB umgerechnet und gerundet; Stahl steht dort als „Iron“.</summary>
    public static readonly (string Name, string Farbe)[] Metalle = [("Stahl", "#C0BEBB"), ("Edelstahl", "#D6D1CB"), ("Aluminium", "#F5F6F6"), ("Kupfer", "#F7CFBF"), ("Messing", "#F5E4AE"), ("Gold", "#FFE496"), ("Chrom", "#D3D8DA")];

    public static MatEbene Neu(string art, string? farbe = null)
    {
        var e = art switch
        {
            "ziegel" => new MatEbene { Farbe = "#8E5644", Farbe2 = "#A89F92", Groesse = 240, Groesse2 = 71, Fuge = 12, Tiefe = 5, Rauheit = .82, Streuung = .55 },
            "holz" => new() { Farbe = "#A77C50", Farbe2 = "#6E4A2B", Groesse = 125, Groesse2 = 1000, Fuge = 1, Tiefe = .8, Rauheit = .48, Streuung = .5 },
            "putz" => new() { Farbe = "#D2CCC0", Farbe2 = "#B9B1A3", Groesse = 2, Tiefe = 1.2, Rauheit = .88, Streuung = .4 },
            "stoff" => new() { Farbe = "#6F7B86", Farbe2 = "#8B949B", Groesse = 1.25, Tiefe = .35, Rauheit = .92, Streuung = .5 },
            "metall" => new() { Farbe = "#C0BEBB", Farbe2 = "#C0BEBB", Groesse = 60, Tiefe = .02, Rauheit = .36, Streuung = .5 },
            "schmutz" => new() { Farbe = "#4B4238", Menge = .45, Groesse = 120, Rauheit = .92, Tiefe = 0 },
            "flecken" => new() { Farbe = "#6E675C", Menge = .3, Groesse = 250, Rauheit = .8, Tiefe = 0 },
            "abrieb" => new() { Farbe = "#B08468", Menge = .4, Groesse = 60, Rauheit = .6, Tiefe = 0 },
            "rost" => new() { Farbe = "#7A4527", Farbe2 = "#4F2E1E", Menge = .4, Groesse = 90, Rauheit = .88, Tiefe = .15 },
            "rauschen" => new() { Farbe = "#A39A8D", Farbe2 = "#8D8478", Groesse = 4, Tiefe = .3, Rauheit = .7, Streuung = .4 },
            _ => throw new ArgumentException($"Die Schicht „{art}“ gibt es nicht. Möglich sind: {string.Join(", ", Arten.Select(a => a.Id))}."),
        };
        e.Art = art; e.Name = Art(art).Name; if (farbe is not null) e.Farbe = farbe;
        return e;
    }

    public static MatEbene Anfuegen(MatProjekt p, string art, string? farbe = null)
    {
        if (p.Ebenen.Count >= MaxEbenen) throw new InvalidOperationException($"Mehr als {MaxEbenen} Schichten gehen nicht.");
        if (farbe is not null && !FarbeOk(farbe)) throw new ArgumentException("Farben bitte als #RRGGBB eintragen, zum Beispiel #8A5A44.");
        var e = Neu(art, farbe); e.Id = Business.BizJson.NewId("e"); p.Ebenen.Add(e); return e;
    }

    public static readonly (string Id, string Name, string Satz)[] Vorlagen = [("ziegel", "Ziegelmauer", "Normalformat, 2 × 2 m"), ("dielen", "Holzdielen", "12,5 cm breit, 2 × 2 m"), ("putz", "Putz", "2 mm Korn, 1 × 1 m"), ("stoff", "Möbelstoff", "8 Fäden je cm, 10 × 10 cm"), ("stahl", "Stahl mit Rost", "Gebürstet, 50 × 50 cm"), ("fliesen", "Wandfliesen", "15 × 15 cm, 60 × 60 cm")];
    public static MatProjekt Vorlage(string id)
    {
        var p = new MatProjekt(); void E(string art, Action<MatEbene>? f = null) { var e = Anfuegen(p, art); f?.Invoke(e); }
        switch (id)
        {
            case "ziegel": p.Name = "Ziegelmauer"; p.Cm = 200; E("ziegel"); E("schmutz"); E("flecken", e => e.Menge = .22); break;
            case "dielen": p.Name = "Holzdielen"; p.Cm = 200; E("holz"); E("schmutz", e => { e.Menge = .3; e.Farbe = "#3A2C20"; }); break;
            case "putz": p.Name = "Putz"; E("putz"); E("flecken", e => { e.Menge = .15; e.Farbe = "#A59B8B"; }); break;
            case "stoff": p.Name = "Möbelstoff"; p.Cm = 10; E("stoff"); break;
            case "stahl": p.Name = "Stahl mit Rost"; p.Cm = 50; E("metall"); E("rost"); break;
            case "fliesen": p.Name = "Wandfliesen"; p.Cm = 60; E("ziegel", e => { e.Name = "Fliesen"; e.Farbe = "#D9DAD4"; e.Farbe2 = "#A9A59C"; e.Groesse = 147; e.Groesse2 = 147; e.Fuge = 3; e.Tiefe = 1.2; e.Rauheit = .16; e.Streuung = .15; e.Verband = 0; }); E("schmutz", e => e.Menge = .2); break;
            case "leer": p.Name = "Neues Material"; break;
            default: throw new ArgumentException("Diese Vorlage gibt es nicht.");
        }
        return p;
    }

    /// <summary>Wie viele Steine, Dielen oder Fäden wirklich in die Kachel passen. Nur ganze Zahlen ergeben eine nahtlose Kachel, darum weicht das Maß leicht ab.</summary>
    public static (int X, int Y, double MmX, double MmY) Raster(MatProjekt p, MatEbene e)
    {
        var mm = p.Cm * 10; int nx, ny;
        static int N(double v, int max) => (int)Math.Clamp(Math.Round(v), 1, max);
        switch (e.Art)
        {
            case "ziegel":
                nx = N(mm / (e.Groesse + e.Fuge), 512); ny = N(mm / (e.Groesse2 + e.Fuge), 512); var t = e.Verband + 1; // Verband muss oben und unten aufgehen
                if (ny % t != 0) ny = Math.Max(t, (int)Math.Round((double)ny / t) * t); break;
            case "holz": ny = N(mm / (e.Groesse + e.Fuge), 256); nx = N(mm / (e.Groesse2 + e.Fuge), 64); break;
            case "stoff": nx = ny = 2 * N(mm / e.Groesse / 2, 2048); break;
            default: nx = ny = N(mm / e.Groesse, 2048); break;
        }
        return (nx, ny, mm / nx, mm / ny);
    }

    public static string RasterText(MatProjekt p, MatEbene e)
    {
        var (x, y, mx, my) = Raster(p, e); static string F(double v) => v.ToString("0.#", CultureInfo.GetCultureInfo("de-DE"));
        return e.Art switch
        {
            "ziegel" => $"Passt nahtlos: {x} × {y} Steine, je {F(mx - e.Fuge)} × {F(my - e.Fuge)} mm",
            "holz" => $"Passt nahtlos: {(y == 1 ? "1 Diele" : y + " Dielen")} zu {F(my - e.Fuge)} mm, {F(mx)} mm lang",
            "stoff" => $"Passt nahtlos: {x} Fäden, {F(x / p.Cm)} je cm" + (x * 4 > p.Px ? ". Für diese Fadenzahl ist die Auflösung zu klein." : ""),
            _ => "",
        };
    }
}
