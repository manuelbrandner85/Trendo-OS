using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;
using Trendo.Core.Haus;

namespace Trendo.Core.Spiele.Brett;

/// <summary>Feld auf dem Plan. Nr 0 gehört nicht zur Laufstrecke, sonst ist es die Stelle auf der Strecke.</summary>
public sealed class BrettFeld
{
    public string Id { get; set; } = BizJson.NewId("f"); public string Text { get; set; } = ""; public int Nr { get; set; }
    public double X { get; set; } public double Y { get; set; } public string Farbe { get; set; } = "#EBDDBD"; public string Wirkung { get; set; } = ""; public int Wert { get; set; }
}
public sealed class BrettWeg { public string Von { get; set; } = ""; public string Nach { get; set; } = ""; }
public sealed class BrettPlan
{
    public double B { get; set; } = 277; public double H { get; set; } = 190; public string Raster { get; set; } = "quadrat"; public double Mass { get; set; } = 25; public string Farbe { get; set; } = "#F7F2E6";
    public List<BrettFeld> Felder { get; set; } = []; public List<BrettWeg> Wege { get; set; } = [];
}

/// <summary>Teil der Vorlage, Maße in mm ab der oberen linken Schnittkante. {Spalte} wird je Karte eingesetzt.</summary>
public sealed class BrettElement
{
    public string Art { get; set; } = "text"; public string Inhalt { get; set; } = ""; public double X { get; set; } = 5; public double Y { get; set; } = 5; public double B { get; set; } = 50; public double H { get; set; } = 10;
    public double Pt { get; set; } = 10; public string Farbe { get; set; } = "#1F2937"; public bool Fett { get; set; } public bool Mitte { get; set; } = true;
}
public sealed class BrettKarte { public int Anzahl { get; set; } = 1; public List<string> Werte { get; set; } = []; }
public sealed class BrettSerie
{
    public string Id { get; set; } = BizJson.NewId("s"); public string Name { get; set; } = "Karten"; public string Form { get; set; } = "rechteck"; public double B { get; set; } = 63; public double H { get; set; } = 88; public double Ecke { get; set; } = 3;
    public string Farbe { get; set; } = "#FBF7EC"; public string Rueckfarbe { get; set; } = "#1E3A5F"; public string Rueckseite { get; set; } = ""; public string Ruecksymbol { get; set; } = "stern";
    public List<string> Spalten { get; set; } = ["Titel", "Text", "Symbol"]; public List<BrettKarte> Karten { get; set; } = []; public List<BrettElement> Elemente { get; set; } = [];
    /// <summary>Aus einer Tabelle eingelesen. Den Inhalt bekommt die KI nicht zu sehen.</summary>
    public bool Fremd { get; set; }
}
public sealed class BrettSymbol { public string Id { get; set; } = BizJson.NewId("y"); public string Name { get; set; } = ""; public string Pfad { get; set; } = ""; }
public sealed class BrettKapitel { public string Art { get; set; } = "sonst"; public string Titel { get; set; } = ""; public string Text { get; set; } = ""; }

/// <summary>Regelbausteine, nach denen Testpartie und Simulation rechnen.</summary>
public sealed class BrettRegeln
{
    public string Wuerfel { get; set; } = "1W6"; public string Ende { get; set; } = "strecke"; public bool Genau { get; set; } public bool Schlagen { get; set; } public bool Nochmal { get; set; }
    public int Punkte { get; set; } = 10; public int Runden { get; set; } = 10; public string Kartenserie { get; set; } = ""; public string Freitext { get; set; } = ""; public double Sekunden { get; set; } = 20;
}
public sealed class BrettZug { public string Art { get; set; } = "wurf"; public int Spieler { get; set; } = -1; public string Ziel { get; set; } = ""; public int Wert { get; set; } }
public sealed class BrettPartieDaten { public List<string> Spieler { get; set; } = []; public int Saat { get; set; } = 1; public List<BrettZug> Zuege { get; set; } = []; }
public sealed class BrettDruckOption { public string Papier { get; set; } = "a4"; public double Beschnitt { get; set; } = 0; public string Duplex { get; set; } = "lang"; public bool Rueckseiten { get; set; } = true; }
public sealed class BrettSchachtel { public string Art { get; set; } = "stuelp"; public double L { get; set; } = 200; public double B { get; set; } = 140; public double H { get; set; } = 40; public double Deckel { get; set; } = 25; public double Dicke { get; set; } = 0.5; }
public sealed class BrettTeil { public string Art { get; set; } = "kegel"; public double H { get; set; } = 28; public double B { get; set; } = 16; public int Spalten { get; set; } = 2; public int Reihen { get; set; } = 2; public double L { get; set; } = 120; public double T { get; set; } = 80; public double Wand { get; set; } = 1.6; }
public sealed class BrettFrage { public string Wuerfel { get; set; } = "2W6"; public int Mindestens { get; set; } = 7; public int Gesamt { get; set; } = 40; public int Treffer { get; set; } = 4; public int Ziehen { get; set; } = 5; public int Gut { get; set; } = 1; public bool Zurueck { get; set; } public int Spieler { get; set; } = 3; public int Partien { get; set; } = 10000; public int Saat { get; set; } = 1; }

public sealed class BrettBuch
{
    public string Ansicht { get; set; } = "plan"; public string Notiz { get; set; } = ""; public int SpielerVon { get; set; } = 2; public int SpielerBis { get; set; } = 4; public int Minuten { get; set; } = 30; public int Alter { get; set; } = 8;
    public BrettPlan Plan { get; set; } = new(); public List<BrettSerie> Serien { get; set; } = []; public List<BrettSymbol> Symbole { get; set; } = []; public List<BrettKapitel> Regelheft { get; set; } = []; public BrettRegeln Regeln { get; set; } = new();
    public BrettPartieDaten Partie { get; set; } = new(); public BrettDruckOption Druck { get; set; } = new(); public BrettSchachtel Schachtel { get; set; } = new(); public BrettTeil Teil { get; set; } = new(); public BrettFrage Frage { get; set; } = new();
    public string AktivFeld { get; set; } = ""; public string AktivSerie { get; set; } = ""; public int AktivKarte { get; set; } public int AktivElement { get; set; } public int AktivKapitel { get; set; }
}

/// <summary>T-0824c STUDIO-BOARDGAME-01 „Brettspiele entwerfen“ (Clean-Room, Vorbild nanDECK und Component.Studio in der Arbeitsweise: Vorlage plus Tabelle). Alle Maße in Millimetern.</summary>
public static partial class Brettspiel
{
    public const int MaxFelder = 600, MaxKarten = 500, MaxSerien = 24, MaxStueck = 2000, MaxZuege = 5000;
    public static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public static readonly (string Id, string Name)[] Ansichten = [("plan", "Plan"), ("karten", "Karten"), ("regeln", "Regelheft"), ("chancen", "Chancen"), ("partie", "Testpartie"), ("simulation", "Simulation"), ("druck", "Druck"), ("schachtel", "Schachtel"), ("teile", "3D-Teile")];
    public static readonly (string Id, string Name)[] Raster = [("quadrat", "Quadrate"), ("hex", "Sechsecke"), ("ohne", "Freie Kreise")];
    public static readonly (string Id, string Name)[] Wirkungen = [("", "keine"), ("vor", "Felder vor"), ("zurueck", "Felder zurück"), ("punkte", "Punkte"), ("aussetzen", "Runden aussetzen"), ("nochmal", "noch einmal würfeln"), ("karte", "Karte ziehen")];
    public static readonly (string Id, string Name)[] Enden = [("strecke", "Wer zuerst im Ziel ist, gewinnt"), ("punkte", "Wer zuerst genug Punkte hat, gewinnt"), ("runden", "Nach allen Runden gewinnen die meisten Punkte")];
    public static readonly (string Id, string Name)[] Formen = [("rechteck", "Rechteck"), ("rund", "rund"), ("hex", "Sechseck")];
    public static readonly (string Id, string Name, bool Pflicht, string Hilfe)[] Kapitel =
    [
        ("ziel", "Ziel des Spiels", true, "Wer gewinnt und womit?"), ("material", "Material", true, "Was liegt in der Schachtel?"), ("aufbau", "Aufbau", true, "Was liegt wo, bevor es losgeht? Wer beginnt?"),
        ("zug", "Dein Zug", true, "Was darfst du, was musst du, in welcher Reihenfolge?"), ("ende", "Ende des Spiels", true, "Wann ist Schluss?"), ("gleichstand", "Gleichstand", true, "Wer gewinnt, wenn zwei gleichauf sind?"), ("sonst", "Weitere Regeln", false, "Sonderfälle und Beispiele"),
    ];

    public static string FreierName(IEnumerable<string> da, string name) => Klang.SpielKlang.FreierName(da, name);
    public static BrettSerie? Serie(BrettBuch b) => b.Serien.FirstOrDefault(s => s.Id == b.AktivSerie) ?? b.Serien.FirstOrDefault();
    public static BrettFeld? Feld(BrettBuch b) => b.Plan.Felder.FirstOrDefault(f => f.Id == b.AktivFeld);
    public static List<BrettFeld> Strecke(BrettBuch b) => [.. b.Plan.Felder.Where(f => f.Nr > 0).OrderBy(f => f.Nr)];
    public static string Mm(double v) => v.ToString("0.##", De);

    // ---------------- Laden und Prüfen ----------------

    public static JsonObject Json(BrettBuch b) => BizJson.To(b);
    public static BrettBuch Lesen(JsonObject d)
    {
        BrettBuch b;
        try { b = BizJson.FromStreng<BrettBuch>(d); } catch (Exception e) when (e is System.Text.Json.JsonException or InvalidOperationException or FormatException or BizDatenException) { throw new InvalidOperationException("Dieses Brettspiel ist beschädigt und wird nicht geöffnet. Die Datei bleibt, wie sie ist.", e); }
        if (b.Plan is null || b.Regeln is null || b.Partie?.Spieler is null || b.Partie.Zuege is null || b.Druck is null || b.Schachtel is null || b.Teil is null || b.Frage is null || b.Serien is null || b.Symbole is null || b.Regelheft is null || b.Plan.Felder is null || b.Plan.Wege is null
            || b.Serien.Any(s => s?.Spalten is null || s.Karten is null || s.Elemente is null || s.Karten.Any(k => k?.Werte is null) || s.Elemente.Any(e => e is null)) || b.Plan.Felder.Contains(null!) || b.Plan.Wege.Contains(null!) || b.Symbole.Contains(null!) || b.Regelheft.Contains(null!) || b.Partie.Zuege.Contains(null!))
            throw Luecke();
        if (new[] { b.Ansicht, b.Notiz, b.AktivFeld, b.AktivSerie, b.Plan.Farbe, b.Plan.Raster, b.Regeln.Wuerfel, b.Regeln.Ende, b.Regeln.Kartenserie, b.Regeln.Freitext, b.Druck.Papier, b.Druck.Duplex, b.Schachtel.Art, b.Teil.Art, b.Frage.Wuerfel }.Concat(b.Plan.Felder.SelectMany(f => new[] { f.Id, f.Text, f.Farbe, f.Wirkung })).Concat(b.Plan.Wege.SelectMany(w => new[] { w.Von, w.Nach }))
            .Concat(b.Serien.SelectMany(s => new[] { s.Id, s.Name, s.Form, s.Farbe, s.Rueckfarbe, s.Rueckseite, s.Ruecksymbol }.Concat(s.Spalten).Concat(s.Elemente.SelectMany(e => new[] { e.Art, e.Inhalt, e.Farbe })))).Concat(b.Symbole.SelectMany(y => new[] { y.Id, y.Name, y.Pfad })).Concat(b.Regelheft.SelectMany(k => new[] { k.Art, k.Titel, k.Text })).Concat(b.Partie.Spieler).Concat(b.Partie.Zuege.SelectMany(z => new[] { z.Art, z.Ziel })).Contains(null!)) throw Luecke();
        if (Problem(b) is { } p) throw new InvalidOperationException($"Dieses Brettspiel hat ungültige Angaben: {p}"); return b;
    }

    static InvalidOperationException Luecke() => new("Diesem Brettspiel fehlen Angaben. Es wird nicht geöffnet, die Datei bleibt, wie sie ist.");
    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")] private static partial Regex FarbeForm();
    static bool In(double v, double von, double bis) => double.IsFinite(v) && v >= von && v <= bis;
    static bool Kennt((string Id, string Name)[] l, string id) => l.Any(x => x.Id == id);

    public static string? Problem(BrettBuch b)
    {
        var p = b.Plan; if (!In(p.B, 40, 1200) || !In(p.H, 40, 1200)) return "Der Plan darf 40 bis 1200 mm groß sein."; if (!In(p.Mass, 8, 200)) return "Felder dürfen 8 bis 200 mm groß sein.";
        if (!Kennt(Raster, p.Raster)) return "Unbekanntes Raster."; if (p.Felder.Count > MaxFelder) return $"Höchstens {MaxFelder} Felder."; if (p.Felder.Select(f => f.Id).Distinct().Count() != p.Felder.Count) return "Zwei Felder haben dieselbe Kennung.";
        foreach (var f in p.Felder)
        {
            if (!In(f.X, 0, p.B) || !In(f.Y, 0, p.H)) return "Ein Feld liegt außerhalb des Plans."; if (!FarbeForm().IsMatch(f.Farbe ?? "") || !FarbeForm().IsMatch(p.Farbe ?? "")) return "Farben bitte wie #1E3A5F."; if (f.Text is null || f.Text.Length > 60) return "Feldtexte höchstens 60 Zeichen."; if (!Kennt(Wirkungen, f.Wirkung)) return "Unbekannte Feldwirkung.";
            if (f.Wirkung is "vor" or "zurueck" && f.Wert is < 1 or > 100 || f.Wirkung == "aussetzen" && f.Wert is < 1 or > 10 || f.Wert is < -1000 or > 1000) return "Der Wert passt nicht zur Wirkung: Schritte 1 bis 100, Aussetzen 1 bis 10.";
        }
        var nr = p.Felder.Where(f => f.Nr != 0).Select(f => f.Nr).Order().ToList(); if (!nr.SequenceEqual(Enumerable.Range(1, nr.Count))) return "Die Laufstrecke muss lückenlos von 1 an nummeriert sein.";
        var ids = p.Felder.Select(f => f.Id).ToHashSet(); if (p.Wege.Count > 2000 || p.Wege.Any(w => w.Von == w.Nach || !ids.Contains(w.Von) || !ids.Contains(w.Nach))) return "Ein Weg führt ins Leere.";
        if (b.Serien.Count > MaxSerien) return $"Höchstens {MaxSerien} Serien."; if (b.Serien.Select(s => s.Id).Distinct().Count() != b.Serien.Count) return "Zwei Serien haben dieselbe Kennung.";
        foreach (var s in b.Serien) if (SerieProblem(s) is { } q) return $"„{s.Name}“: {q}";
        if (b.Symbole.Count > 60 || b.Symbole.Any(y => string.IsNullOrWhiteSpace(y.Name) || y.Name.Length > 40 || y.Pfad is null || y.Pfad.Length > 20000)) return "Höchstens 60 eigene Symbole mit kurzem Namen.";
        if (b.Regelheft.Count > 60 || b.Regelheft.Any(k => k.Titel is null || k.Text is null || k.Titel.Length > 80 || k.Text.Length > 20000 || Kapitel.All(x => x.Id != k.Art))) return "Das Regelheft hat höchstens 60 Kapitel mit je 20.000 Zeichen.";
        if (b.SpielerVon is < 1 or > 8 || b.SpielerBis < b.SpielerVon || b.SpielerBis > 8) return "1 bis 8 Personen, die kleinere Zahl zuerst."; if (b.Minuten is < 1 or > 1440 || b.Alter is < 0 or > 99) return "Dauer oder Alter passt nicht.";
        var r = b.Regeln; if (!Kennt(Enden, r.Ende)) return "Unbekanntes Spielende."; if (Wuerfel.Problem(r.Wuerfel) is { } wp) return wp; if (r.Punkte is < 1 or > 10000 || r.Runden is < 1 or > 500 || !In(r.Sekunden, 1, 3600)) return "Punkte 1 bis 10.000, Runden 1 bis 500, Sekunden je Zug 1 bis 3600.";
        if (r.Kartenserie.Length > 0 && b.Serien.All(s => s.Id != r.Kartenserie)) return "Die Ereigniskarten gibt es nicht mehr."; if (r.Freitext is null || r.Freitext.Length > 5000) return "Die freien Regeln sind zu lang.";
        var g = b.Partie; if (g.Spieler.Count is 1 or > 8 || g.Spieler.Any(n => string.IsNullOrWhiteSpace(n) || n.Length > 30) || g.Zuege.Count > MaxZuege) return "Eine Testpartie hat 2 bis 8 Personen und höchstens 5000 Züge.";
        if (!In(b.Druck.Beschnitt, 0, 5) || !BrettDruck.Papiere.ContainsKey(b.Druck.Papier) || b.Druck.Duplex is not ("lang" or "kurz")) return "Beschnitt 0 bis 5 mm.";
        var c = b.Schachtel; if (c.Art is not ("stuelp" or "falt") || !In(c.L, 20, 600) || !In(c.B, 10, 600) || !In(c.H, 10, 300) || !In(c.Deckel, 10, 300) || !In(c.Dicke, 0.1, 5)) return "Schachtel: Länge 20 bis 600, Breite 10 bis 600, Höhe 10 bis 300, Pappe 0,1 bis 5 mm."; if (c.Deckel > c.H + 5) return "Der Deckel ist höher als die Schachtel.";
        var t = b.Teil; if (BrettTeile.Arten.All(a => a.Id != t.Art) || !In(t.H, 2, 120) || !In(t.B, 5, 80) || t.Spalten is < 1 or > 8 || t.Reihen is < 1 or > 8 || !In(t.L, 20, 300) || !In(t.T, 20, 300) || !In(t.Wand, 0.8, 5)) return "3D-Teil: Höhe 2 bis 120 mm, Durchmesser 5 bis 80 mm, Einsatz 20 bis 300 mm, Wand 0,8 bis 5 mm.";
        if (t.Art == "einsatz" && ((t.L - t.Wand) / t.Spalten - t.Wand < 5 || (t.T - t.Wand) / t.Reihen - t.Wand < 5 || t.H <= t.Wand + 2)) return "Die Fächer werden kleiner als 5 mm.";
        var q2 = b.Frage; if (Wuerfel.Problem(q2.Wuerfel) is { } fp) return fp; if (q2.Gesamt is < 1 or > 2000 || q2.Treffer < 0 || q2.Treffer > q2.Gesamt || q2.Ziehen is < 1 or > 2000 || !q2.Zurueck && q2.Ziehen > q2.Gesamt || q2.Gut < 0 || q2.Gut > q2.Ziehen) return "Beutel und Stapel: Treffer und Züge dürfen nicht größer sein als der Inhalt.";
        if (q2.Spieler is < 2 or > 8 || q2.Partien is < 100 or > 100000) return "Simulation: 2 bis 8 Personen, 100 bis 100.000 Partien."; return null;
    }

    static string? SerieProblem(BrettSerie s)
    {
        if (string.IsNullOrWhiteSpace(s.Name) || s.Name.Length > 60) return "Name mit 1 bis 60 Zeichen."; if (!Kennt(Formen, s.Form) || !In(s.B, 10, 200) || !In(s.H, 10, 280)) return "Breite 10 bis 200 mm, Höhe 10 bis 280 mm."; if (!In(s.Ecke, 0, Math.Min(s.B, s.H) / 2)) return "Der Eckenradius ist zu groß.";
        if (s.Rueckseite is null || s.Rueckseite.Length > 80 || s.Ruecksymbol is null) return "Text der Rückseite höchstens 80 Zeichen."; if (s.Spalten.Count is < 1 or > 20 || s.Spalten.Any(c => string.IsNullOrWhiteSpace(c) || c.Length > 40 || c.IndexOfAny(['{', '}']) >= 0) || s.Spalten.Distinct(StringComparer.OrdinalIgnoreCase).Count() != s.Spalten.Count) return "1 bis 20 Spalten mit verschiedenen Namen.";
        if (s.Karten.Count > MaxKarten || s.Karten.Sum(k => (long)k.Anzahl) > MaxStueck) return $"Höchstens {MaxKarten} Zeilen und {MaxStueck} Stück."; if (s.Karten.Any(k => k.Anzahl is < 0 or > 500 || k.Werte.Count != s.Spalten.Count || k.Werte.Any(w => w is null || w.Length > 1000))) return "Anzahl 0 bis 500, Texte höchstens 1000 Zeichen.";
        if (!FarbeForm().IsMatch(s.Farbe) || !FarbeForm().IsMatch(s.Rueckfarbe) || s.Elemente.Any(e => !FarbeForm().IsMatch(e.Farbe ?? ""))) return "Farben bitte wie #1E3A5F.";
        if (s.Elemente.Count > 30 || s.Elemente.Any(e => e.Art is not ("text" or "symbol" or "flaeche") || e.Inhalt is null || e.Inhalt.Length > 500 || !In(e.X, -5, 200) || !In(e.Y, -5, 280) || !In(e.B, 1, 210) || !In(e.H, 1, 290) || !In(e.Pt, 4, 120))) return "Ein Teil der Vorlage hat unmögliche Maße (Schrift 4 bis 120 Punkt)."; return null;
    }

    // ---------------- Plan ----------------

    /// <summary>Mittelpunkte aller Rasterzellen. Sechsecke stehen auf der Spitze, Mass ist der Abstand zweier Nachbarn (Schlüsselweite); Reihenabstand = Mass · √3 / 2, Umkreis = Mass / √3.</summary>
    public static List<(int Spalte, int Reihe, double X, double Y)> Zellen(BrettPlan p)
    {
        const double rand = 5; var m = p.Mass; var l = new List<(int, int, double, double)>(); if (p.Raster == "ohne") return l; var hex = p.Raster == "hex"; var dy = hex ? m * Math.Sqrt(3) / 2 : m; var halb = hex ? m / Math.Sqrt(3) : m / 2;
        var sp = (int)((p.B - 2 * rand - (hex ? m / 2 : 0) + 1e-6) / m); var re = (int)Math.Floor((p.H - 2 * rand - 2 * halb + 1e-6) / dy) + 1; if (sp < 1 || re < 1) return l;
        var x0 = (p.B - sp * m - (hex ? m / 2 : 0)) / 2 + m / 2; var y0 = (p.H - (re - 1) * dy) / 2; for (var r = 0; r < re; r++) for (var s = 0; s < sp; s++) l.Add((s, r, Math.Round(x0 + s * m + (hex && r % 2 == 1 ? m / 2 : 0), 3), Math.Round(y0 + r * dy, 3))); return l;
    }

    /// <summary>Feld an dieser Stelle (mm) oder null.</summary>
    public static BrettFeld? FeldBei(BrettPlan p, double x, double y) => p.Felder.Select(f => (f, D: Math.Sqrt((f.X - x) * (f.X - x) + (f.Y - y) * (f.Y - y)))).Where(a => a.D <= p.Mass / 2).OrderBy(a => a.D).Select(a => a.f).FirstOrDefault();

    /// <summary>Neues Feld in der nächsten Rasterzelle, ohne Raster genau dort (auf 1 mm gerundet).</summary>
    public static BrettFeld NeuesFeld(BrettBuch b, double x, double y)
    {
        var p = b.Plan; if (p.Raster != "ohne") { var z = Zellen(p); if (z.Count == 0) throw new InvalidOperationException("Kein Feld dieser Größe passt auf den Plan."); var n = z.MinBy(c => (c.X - x) * (c.X - x) + (c.Y - y) * (c.Y - y)); (x, y) = (n.X, n.Y); }
        else { var h = p.Mass / 2; if (p.B < p.Mass || p.H < p.Mass) throw new InvalidOperationException("Das Feld ist größer als der Plan."); (x, y) = (Math.Clamp(Math.Round(x), h, p.B - h), Math.Clamp(Math.Round(y), h, p.H - h)); }
        if (p.Felder.Any(f => Math.Abs(f.X - x) < 0.5 && Math.Abs(f.Y - y) < 0.5)) throw new InvalidOperationException("Hier liegt schon ein Feld."); var neu = new BrettFeld { X = x, Y = y }; p.Felder.Add(neu); b.AktivFeld = neu.Id; return neu;
    }

    public static void FeldWeg(BrettBuch b, string id)
    {
        var f = b.Plan.Felder.First(x => x.Id == id); if (f.Nr > 0) foreach (var x in b.Plan.Felder.Where(x => x.Nr > f.Nr)) x.Nr--; b.Plan.Felder.Remove(f); b.Plan.Wege.RemoveAll(w => w.Von == id || w.Nach == id); if (b.AktivFeld == id) b.AktivFeld = "";
    }

    /// <summary>Feld ans Ende der Laufstrecke setzen oder herausnehmen.</summary>
    public static void Nummer(BrettBuch b, string id)
    {
        var f = b.Plan.Felder.First(x => x.Id == id); if (f.Nr == 0) { f.Nr = b.Plan.Felder.Max(x => x.Nr) + 1; return; } foreach (var x in b.Plan.Felder.Where(x => x.Nr > f.Nr)) x.Nr--; f.Nr = 0;
    }

    public static bool WegUmschalten(BrettBuch b, string von, string nach)
    {
        if (von == nach) throw new InvalidOperationException("Ein Weg braucht zwei verschiedene Felder."); if (b.Plan.Wege.RemoveAll(w => w.Von == von && w.Nach == nach || w.Von == nach && w.Nach == von) > 0) return false; b.Plan.Wege.Add(new() { Von = von, Nach = nach }); return true;
    }

    /// <summary>Laufstrecke als Schlangenlinie auf einem leeren Plan.</summary>
    public static void StreckeAnlegen(BrettBuch b, int n)
    {
        var p = b.Plan; if (p.Felder.Count > 0) throw new InvalidOperationException("Der Plan hat schon Felder. Leer ihn zuerst, Strg+Z holt ihn zurück."); if (p.Raster == "ohne") throw new InvalidOperationException("Für eine Laufstrecke wähl Quadrate oder Sechsecke.");
        var z = Zellen(p).GroupBy(c => c.Reihe).SelectMany(g => g.Key % 2 == 0 ? g.OrderBy(c => c.Spalte) : g.OrderByDescending(c => c.Spalte)).ToList(); if (n < 2 || n > z.Count) throw new InvalidOperationException($"Auf diesen Plan passen 2 bis {z.Count} Felder.");
        for (var i = 0; i < n; i++) p.Felder.Add(new() { X = z[i].X, Y = z[i].Y, Nr = i + 1 }); for (var i = 1; i < n; i++) p.Wege.Add(new() { Von = p.Felder[i - 1].Id, Nach = p.Felder[i].Id });
        (p.Felder[0].Text, p.Felder[^1].Text, p.Felder[0].Farbe, p.Felder[^1].Farbe) = ("Start", "Ziel", "#BFD8C2", "#E4B94A"); b.AktivFeld = p.Felder[0].Id;
    }

    // ---------------- Serien ----------------

    public static BrettSerie NeueSerie(BrettBuch b, string art, string? name = null)
    {
        var s = art switch { "plaettchen" => new BrettSerie { Name = "Plättchen", Form = "hex", B = 40, H = Math.Round(40 * 2 / Math.Sqrt(3), 2), Ecke = 0 }, "marker" => new BrettSerie { Name = "Marker", Form = "rund", B = 22, H = 22, Ecke = 0 }, _ => new BrettSerie() };
        s.Name = FreierName(b.Serien.Select(x => x.Name), name ?? s.Name);
        s.Elemente = art switch
        {
            "plaettchen" => [new() { Art = "symbol", Inhalt = "{Symbol}", X = 12, Y = 9, B = 16, H = 16, Farbe = "#8A6A12" }, new() { Inhalt = "{Titel}", X = 4, Y = 28, B = 32, H = 5, Pt = 8, Fett = true }],
            "marker" => [new() { Art = "symbol", Inhalt = "{Symbol}", X = 5, Y = 5, B = 12, H = 12, Farbe = "#8A6A12" }],
            _ => [new() { Inhalt = "{Titel}", X = 5, Y = 6, B = 53, H = 7, Pt = 14, Fett = true }, new() { Art = "symbol", Inhalt = "{Symbol}", X = 19, Y = 20, B = 25, H = 25, Farbe = "#8A6A12" }, new() { Art = "flaeche", X = 5, Y = 52, B = 53, H = 1, Farbe = "#C9B37A" }, new() { Inhalt = "{Text}", X = 5, Y = 56, B = 53, H = 26, Pt = 10 }],
        };
        s.Karten.Add(new() { Werte = [s.Name + " 1", art == "karte" ? "Text der Karte" : "", "stern"] }); b.Serien.Add(s); b.AktivSerie = s.Id; b.AktivKarte = b.AktivElement = 0; return s;
    }

    public static string Wert(BrettSerie s, BrettKarte k, string spalte) { var i = s.Spalten.FindIndex(c => c.Equals(spalte, StringComparison.OrdinalIgnoreCase)); return i < 0 ? "" : k.Werte[i]; }
    [GeneratedRegex(@"\{([^{}]+)\}")] private static partial Regex Platzhalter();
    /// <summary>{Spalte} einsetzen. Unbekannte Spalten bleiben stehen, damit man den Schreibfehler sieht.</summary>
    public static string Einsetzen(BrettSerie s, BrettKarte k, string t) => Platzhalter().Replace(t, m => s.Spalten.Any(c => c.Equals(m.Groups[1].Value.Trim(), StringComparison.OrdinalIgnoreCase)) ? Wert(s, k, m.Groups[1].Value.Trim()) : m.Value);

    public static string Csv(BrettSerie s) => string.Join(';', s.Spalten.Prepend("Anzahl").Select(ExportZelle.Csv)) + "\r\n" + string.Concat(s.Karten.Select(k => string.Join(';', k.Werte.Select(ExportZelle.Csv).Prepend(k.Anzahl.ToString(CultureInfo.InvariantCulture))) + "\r\n"));

    /// <summary>Tabulator-Datei: In der Kopfzeile stehen außerhalb von Anführungszeichen mindestens so viele Tabulatoren wie Kommas oder Semikolons.</summary>
    static bool Tabulator(string csv) { int t = 0, k = 0, s = 0; var q = false; foreach (var c in csv) { if (c == '"') q = !q; else if (q) continue; else if (c is '\r' or '\n') break; else if (c == '\t') t++; else if (c == ',') k++; else if (c == ';') s++; } return t > 0 && t >= k && t >= s; }

    /// <summary>CSV als neue Serie mit der Vorlage der gewählten. Spalte „Anzahl“ ist freiwillig. Zeilen mit falscher Anzahl werden gemeldet und ausgelassen.</summary>
    public static (BrettSerie Serie, List<string> Fehler) CsvEinlesen(BrettBuch b, string csv, string name)
    {
        if (csv.Length > 2_000_000) throw new InvalidOperationException("Die Tabelle ist zu groß."); var rows = Shop.ParseCsv(csv, Tabulator(csv) ? '\t' : null); if (rows.Count < 2) throw new InvalidOperationException("Die Tabelle braucht eine Kopfzeile und mindestens eine Karte."); if (rows.Count > MaxKarten + 1) throw new InvalidOperationException($"Höchstens {MaxKarten} Karten je Tabelle.");
        var kopf = rows[0].Select(c => ExportZelle.Zurueck(c.Trim().TrimStart('﻿'))).ToList(); while (kopf.Count > 0 && kopf[^1].Length == 0) kopf.RemoveAt(kopf.Count - 1); var ia = kopf.FindIndex(c => c.Equals("Anzahl", StringComparison.OrdinalIgnoreCase)); var spalten = kopf.Where((_, i) => i != ia).ToList();
        var v = Serie(b); var neu = v is null ? NeueSerie(new BrettBuch(), "karte", name) : BizJson.Clone(v); neu.Id = BizJson.NewId("s"); neu.Name = FreierName(b.Serien.Select(x => x.Name), name.Length > 50 ? name[..50] : name); (neu.Spalten, neu.Karten, neu.Fremd) = (spalten, [], true); var fehler = new List<string>();
        for (var r = 1; r < rows.Count; r++)
        {
            var z = rows[r].ToList(); if (z.All(string.IsNullOrWhiteSpace)) continue; while (z.Count < kopf.Count) z.Add(""); var n = 1;
            if (ia >= 0 && z[ia].Trim().Length > 0 && (!int.TryParse(z[ia].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out n) || n > 500)) { fehler.Add($"Zeile {r + 1}: „{(z[ia].Length > 20 ? z[ia][..20] : z[ia])}“ ist keine Anzahl."); continue; }
            neu.Karten.Add(new() { Anzahl = n, Werte = [.. z.Take(kopf.Count).Where((_, i) => i != ia).Select(x => ExportZelle.Zurueck(x.Trim()))] });
        }
        if (neu.Karten.Count == 0) throw new InvalidOperationException("Keine Karte lesbar. " + string.Join(" ", fehler.Take(3))); if (SerieProblem(neu) is { } p) throw new InvalidOperationException(p); b.Serien.Add(neu); b.AktivSerie = neu.Id; b.AktivKarte = 0; return (neu, fehler);
    }

    // ---------------- Regelheft ----------------

    /// <summary>Was dem Regelheft fehlt. Leer = vollständig.</summary>
    public static List<string> RegelLuecken(BrettBuch b)
    {
        var l = Kapitel.Where(k => k.Pflicht && !b.Regelheft.Any(x => x.Art == k.Id && x.Text.Trim().Length >= 10)).Select(k => $"{k.Name} fehlt. {k.Hilfe}").ToList(); var mat = string.Join(" ", b.Regelheft.Where(x => x.Art == "material").Select(x => x.Text));
        if (mat.Trim().Length >= 10) foreach (var s in b.Serien.Where(s => !mat.Contains(s.Name, StringComparison.OrdinalIgnoreCase))) l.Add($"Im Material steht die Serie „{s.Name}“ nicht."); return l;
    }

    /// <summary>Materialliste aus dem, was im Projekt wirklich angelegt ist.</summary>
    public static string Material(BrettBuch b) => string.Join("\n", new[] { b.Plan.Felder.Count > 0 ? $"1 Spielplan, {Mm(b.Plan.B)} × {Mm(b.Plan.H)} mm" : "" }.Concat(b.Serien.Select(s => $"{s.Karten.Sum(k => k.Anzahl)} × {s.Name}")).Append($"{b.SpielerBis} Spielfiguren").Append($"Würfel: {b.Regeln.Wuerfel}").Where(x => x.Length > 0));

    public static BrettBuch BeispielBuch()
    {
        var b = new BrettBuch { SpielerVon = 2, SpielerBis = 4, Minuten = 20, Alter = 6 }; b.Plan.Mass = 30; StreckeAnlegen(b, 40); var f = b.Plan.Felder;
        void W(int nr, string w, int v, string t, string c) => (f[nr - 1].Wirkung, f[nr - 1].Wert, f[nr - 1].Text, f[nr - 1].Farbe) = (w, v, t, c);
        W(5, "vor", 3, "3 vor", "#BFD8C2"); W(9, "karte", 0, "Karte", "#C5D3E8"); W(14, "zurueck", 4, "4 zurück", "#E9BFB0"); W(18, "karte", 0, "Karte", "#C5D3E8"); W(23, "aussetzen", 1, "Pause", "#E9BFB0"); W(27, "nochmal", 0, "Nochmal", "#BFD8C2"); W(31, "karte", 0, "Karte", "#C5D3E8"); W(36, "zurueck", 6, "6 zurück", "#E9BFB0");
        var s = NeueSerie(b, "karte", "Wegkarten"); s.Spalten = ["Titel", "Text", "Symbol", "Wirkung", "Wert"]; s.Rueckseite = "Wegkarten";
        s.Karten = [new() { Anzahl = 4, Werte = ["Rückenwind", "Zieh 2 Felder vor.", "blatt", "vor", "2"] }, new() { Anzahl = 3, Werte = ["Regen", "Geh 2 Felder zurück.", "tropfen", "zurueck", "2"] }, new() { Anzahl = 2, Werte = ["Rast", "Setz eine Runde aus.", "herz", "aussetzen", "1"] }, new() { Anzahl = 3, Werte = ["Abkürzung", "Würfle noch einmal.", "blitz", "nochmal", "0"] }];
        NeueSerie(b, "marker", "Münzen").Karten = [new() { Anzahl = 12, Werte = ["Münze", "", "muenze"] }]; b.AktivSerie = s.Id; b.Regeln.Kartenserie = s.Id; b.Regeln.Schlagen = true;
        b.Regelheft = [new() { Art = "ziel", Titel = "Ziel des Spiels", Text = "Wer mit seiner Figur zuerst das Zielfeld erreicht, gewinnt." }, new() { Art = "material", Titel = "Material", Text = Material(b) }, new() { Art = "aufbau", Titel = "Aufbau", Text = "Legt den Plan in die Mitte und stellt alle Figuren neben das Startfeld. Mischt die Wegkarten und legt sie verdeckt bereit. Die jüngste Person beginnt." },
            new() { Art = "zug", Titel = "Dein Zug", Text = "Würfle und zieh deine Figur um so viele Felder vor. Führ dann aus, was auf dem Feld steht. Steht dort schon eine andere Figur, geht sie zurück neben den Start." }, new() { Art = "ende", Titel = "Ende des Spiels", Text = "Das Spiel endet sofort, wenn eine Figur das Zielfeld erreicht oder darüber hinaus ziehen würde." }, new() { Art = "gleichstand", Titel = "Gleichstand", Text = "Ein Gleichstand ist nicht möglich, weil immer nur eine Person zieht." }];
        b.AktivFeld = f[4].Id; return b;
    }

    public static readonly FachQuelle[] Quellen =
    [
        new("Würfel", "Alle Kombinationen gezählt: P = günstige / alle", "abzählende Kombinatorik", "exakt gerechnet"), new("Ziehen ohne Zurücklegen", "P(X = k) = C(T, k) · C(N − T, n − k) / C(N, n)", "hypergeometrische Verteilung", "exakt gerechnet"), new("Ziehen mit Zurücklegen", "P(X = k) = C(n, k) · p^k · (1 − p)^(n − k)", "Binomialverteilung", "exakt gerechnet"),
        new("Streuung der Siegchance", "95-%-Bereich nach Wilson, z = 1,96", "Wilson 1927", "Formel"), new("Sechseck", "Schlüsselweite s: Umkreis s / √3, Reihenabstand s · √3 / 2", "Geometrie", "fest"),
    ];
}
