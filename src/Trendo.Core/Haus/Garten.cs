using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Sys;
using static Trendo.Core.Wissen.TimelineKit;

namespace Trendo.Core.Haus;

// ===================== STUDIO-GARDEN-01 „Garten planen“ (T-0823c, Etappe 0.9.140 Technik) =====================
// Clean-Room nach der Arbeitsweise von GrowVeg (Hauptvorbild: Beetplan, Frostdaten, Fruchtfolge, Aufgaben) und dem Gardena-Gartenplaner (Flächen im Maßstab) –
// nur Arbeitsweise, kein Code, keine Texte, keine Grafiken. Zahlen und ihre Quellen: GartenKatalog.

/// <summary>Fläche im Plan. Maße in cm, Ursprung oben links. Art: siehe <see cref="Garten.Arten"/>.</summary>
public sealed class GartenElement
{
    public string Id { get; set; } = "";
    public string Art { get; set; } = "beet";
    public string Name { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public double B { get; set; } = 120;
    public double T { get; set; } = 300;
}

/// <summary>Kultur in einem Beet: ein Streifen entlang der langen Seite (ab <see cref="Ab"/>, <see cref="Laenge"/> in cm) in einem Jahr.</summary>
public sealed class Pflanzung
{
    public string Id { get; set; } = "";
    public string Beet { get; set; } = "";
    public string Pflanze { get; set; } = "";
    public int Jahr { get; set; }
    public double Ab { get; set; }
    public double Laenge { get; set; }
    /// <summary>Gewählter Tag (JJJJ-MM-TT); leer = Anfang des Pflanzfensters.</summary>
    public string Datum { get; set; } = "";
    /// <summary>Eigener Reihenabstand und Abstand in der Reihe in cm, z. B. von der Samentüte; 0 = Wert der Pflanzenliste.</summary>
    public double Reihe { get; set; }
    public double Abstand { get; set; }
}

public sealed class GartenAufgabe
{
    public string Id { get; set; } = "";
    public string Datum { get; set; } = "";
    public string Text { get; set; } = "";
}

public sealed class GartenBuch
{
    public string Name { get; set; } = "Mein Garten";
    public double Breite { get; set; } = 1000;
    public double Tiefe { get; set; } = 800;
    /// <summary>Mittleres Datum des letzten Frosts, „TT.MM.“ – gibt die Person ein; leer = noch nicht eingetragen.</summary>
    public string Frost { get; set; } = "";
    public int Jahr { get; set; }
    public string Aktiv { get; set; } = "";
    public string Ansicht { get; set; } = "plan";
    public List<GartenElement> Elemente { get; set; } = [];
    public List<Pflanzung> Pflanzungen { get; set; } = [];
    public List<GartenPflanze> Eigene { get; set; } = [];
    public List<GartenAufgabe> Aufgaben { get; set; } = [];
    public List<string> Erledigt { get; set; } = [];
    /// <summary>Aufzufüllende Höhe in cm, Mulchdicke in cm, Sackgrößen in Litern, Regen in mm je Woche.</summary>
    public double Fuellhoehe { get; set; } = 5;
    public double SackErde { get; set; } = 40;
    public double Mulch { get; set; } = 10;
    public double SackMulch { get; set; } = 60;
    public double Regen { get; set; }
    public string Notiz { get; set; } = "";
}

public sealed record GartenTermin(string Key, string Art, DateOnly Von, DateOnly Bis, string Titel, string Info, bool Erledigt);
/// <summary>Stufe: warnung, info oder gut.</summary>
public sealed record GartenHinweis(string Stufe, string Text, string BeetId);
public sealed record GartenMengen(double Beetflaeche, double ErdeLiter, int ErdeSaecke, double MulchLiter, int MulchSaecke, double WasserWoche, List<string> Rechenweg);

public static class Garten
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public const int MaxElemente = 200, MaxPflanzungen = 1000, MaxEigene = 200, MaxAufgaben = 500;
    /// <summary>1 Zoll Regen je Woche (HGB 202) = 25,4 mm = 25,4 Liter je m².</summary>
    public const double WasserJeWoche = 25.4;
    public const string Hinweis = "Richtwerte aus US-Quellen (USDA). Sorte, Boden und Wetter vor Ort verschieben Termine und Abstände; die Samentüte geht vor.";
    public static readonly IReadOnlyList<(string Art, string Name, string Farbe, double B, double T)> Arten =
    [
        ("beet", "Beet", "#6B4F35", 120, 300), ("weg", "Weg", "#7D7868", 60, 300), ("baum", "Baum", "#3F6B3A", 200, 200),
        ("rasen", "Rasen", "#3E5F38", 300, 300), ("haus", "Gebäude", "#5A5F68", 250, 200), ("kompost", "Kompost", "#4A3B2A", 100, 100),
    ];

    public static string ArtName(string a) => Arten.FirstOrDefault(x => x.Art == a).Name ?? "Fläche";
    static string N(double v, string f = "#,0.##") => v.ToString(f, De);
    public static string Meter(double cm) => N(cm / 100, "0.##") + " m";
    public static string Pflanzen(int n) => n == 1 ? "1 Pflanze" : $"{N(n, "#,0")} Pflanzen";

    // ---------------- Lesen und Prüfen ----------------

    public static JsonObject Json(GartenBuch b) => BizJson.To(b);
    public static GartenBuch Neu(int jahr) => new() { Jahr = jahr };

    /// <summary>Liest streng: unbekannte Arten, kaputte Zahlen und fehlende Listen werden abgelehnt, nicht still ersetzt.</summary>
    public static GartenBuch Lesen(JsonObject d)
    {
        var b = BizJson.From<GartenBuch>(d);
        if (b.Elemente is null || b.Pflanzungen is null || b.Eigene is null || b.Aufgaben is null || b.Erledigt is null || b.Frost is null || b.Name is null || b.Notiz is null || b.Aktiv is null || b.Ansicht is null
            || b.Elemente.Any(x => x is null || x.Name is null || x.Art is null) || b.Pflanzungen.Any(x => x?.Pflanze is null || x.Datum is null) || b.Aufgaben.Any(x => x?.Text is null)
            || b.Eigene.Any(x => x?.Name is null || x.Familie is null || x.Ab is null || x.Bis is null || x.Quelle is null))
            throw new BizDatenException("Im Gartenplan fehlen Angaben. Trendo hat nichts überschrieben.");
        if (b.Jahr == 0) b.Jahr = DateTime.Today.Year;
        foreach (var e in b.Elemente) e.Id = DokumentIds.Sicher(e.Id);
        foreach (var p in b.Pflanzungen) { p.Id = DokumentIds.Sicher(p.Id); p.Beet = DokumentIds.Sicher(p.Beet); p.Pflanze = DokumentIds.Sicher(p.Pflanze); }
        foreach (var p in b.Eigene) p.Id = DokumentIds.Sicher(p.Id);
        foreach (var a in b.Aufgaben) a.Id = DokumentIds.Sicher(a.Id);
        if (Problem(b) is { } x2) throw new BizDatenException(x2 + " Trendo hat nichts überschrieben.");
        return b;
    }

    static bool Mass(double v, double min, double max) => double.IsFinite(v) && v >= min && v <= max;

    public static string? Problem(GartenBuch b)
    {
        if (!Mass(b.Breite, 100, 20000) || !Mass(b.Tiefe, 100, 20000)) return "Der Garten braucht 1 bis 200 m Breite und Länge.";
        if (b.Jahr is < 2000 or > 2200) return "Das Jahr passt nicht.";
        if (b.Frost.Length > 0 && FrostTag(b.Frost) is null) return "Letzter Frost bitte als Tag und Monat zwischen Januar und Juli, z. B. „10.05.“.";
        if (b.Elemente.Count > MaxElemente || b.Pflanzungen.Count > MaxPflanzungen || b.Eigene.Count > MaxEigene || b.Aufgaben.Count > MaxAufgaben) return "Der Plan enthält zu viele Einträge.";
        foreach (var e in b.Elemente)
        {
            if (Arten.All(a => a.Art != e.Art)) return $"Unbekannte Fläche „{e.Art}“.";
            if (!Mass(e.B, 20, 20000) || !Mass(e.T, 20, 20000)) return $"„{e.Name}“: Breite und Länge bitte ab 20 cm.";
            if (!Mass(e.X, 0, b.Breite) || !Mass(e.Y, 0, b.Tiefe) || e.X + e.B > b.Breite + 0.01 || e.Y + e.T > b.Tiefe + 0.01) return $"„{e.Name}“ passt so nicht in den Garten.";
        }
        foreach (var p in b.Pflanzungen)
        {
            if (Element(b, p.Beet) is not { Art: "beet" } beet) return "Eine Pflanzung gehört zu keinem Beet.";
            if (Pflanze(b, p.Pflanze) is null) return $"Die Pflanze „{p.Pflanze}“ ist nicht in der Liste.";
            if (p.Jahr is < 2000 or > 2200) return "Das Jahr einer Pflanzung passt nicht.";
            if (!Mass(p.Laenge, 5, Lang(beet) + 0.01) || !Mass(p.Ab, 0, Lang(beet)) || p.Ab + p.Laenge > Lang(beet) + 0.01) return $"Der Streifen ragt über „{beet.Name}“ hinaus ({Meter(Lang(beet))} lang).";
            if ((p.Reihe != 0 && !Mass(p.Reihe, 1, 1000)) || (p.Abstand != 0 && !Mass(p.Abstand, 1, 1000))) return $"{Pflanze(b, p.Pflanze)!.Name}: Abstände bitte 1 bis 1000 cm.";
            if (p.Datum.Length > 0 && BizJson.Datum(p.Datum) is null) return "Das Datum einer Pflanzung ist kein Datum.";
        }
        foreach (var p in b.Eigene) if (PflanzeProblem(p) is { } x) return x;
        foreach (var a in b.Aufgaben) if (BizJson.Datum(a.Datum) is null) return "Eine Aufgabe hat kein gültiges Datum.";
        if (!Mass(b.Fuellhoehe, 0, 200) || !Mass(b.Mulch, 0, 50)) return "Füllhöhe bitte 0 bis 200 cm, Mulch 0 bis 50 cm.";
        if (!Mass(b.SackErde, 1, 2000) || !Mass(b.SackMulch, 1, 2000)) return "Sackgröße bitte 1 bis 2000 Liter.";
        return Mass(b.Regen, 0, 500) ? null : "Regen bitte 0 bis 500 mm je Woche.";
    }

    public static string? PflanzeProblem(GartenPflanze p)
    {
        if (string.IsNullOrWhiteSpace(p.Name) || p.Name.Length > 60) return "Die Pflanze braucht einen Namen mit höchstens 60 Zeichen.";
        if (!Mass(p.Reihe, 1, 1000) || !Mass(p.Abstand, 1, 1000) || !Mass(p.Tiefe, 0, 100)) return $"„{p.Name}“: Abstände bitte 1 bis 1000 cm, Saattiefe bis 100 cm.";
        if (!GartenKatalog.Pausen.ContainsKey(p.Familie)) return $"„{p.Name}“: unbekannte Pflanzenfamilie „{p.Familie}“.";
        if (p.ErnteVon < 0 || p.ErnteBis < p.ErnteVon || p.ErnteBis > 1000) return $"„{p.Name}“: Tage bis zur Ernte bitte als Spanne, z. B. 60 bis 85.";
        if (p.Vorzucht is < 0 or > 30) return $"„{p.Name}“: Vorzucht 0 bis 30 Wochen.";
        var ohne = p.Ab.Length == 0 && p.Bis.Length == 0;
        return ohne || (TagMonat(p.Ab) is not null && TagMonat(p.Bis) is not null) ? null : $"„{p.Name}“: Pflanzzeit bitte mit Anfang und Ende, z. B. 15.05. und 10.06.";
    }

    static int? TagMonat(string s)
    {
        var p = s.Trim().TrimEnd('.').Split('.');
        return p.Length == 2 && int.TryParse(p[0], NumberStyles.None, De, out var t) && int.TryParse(p[1], NumberStyles.None, De, out var m) && m is >= 1 and <= 12 && t >= 1 && t <= DateTime.DaysInMonth(2025, m)
            ? new DateOnly(2025, m, t).DayOfYear : null;
    }
    public static int? FrostTag(string s) => TagMonat(s) is { } t and <= 212 ? t : null;

    public static double Lang(GartenElement e) => Math.Max(e.B, e.T);
    public static double Kurz(GartenElement e) => Math.Min(e.B, e.T);
    public static GartenElement? Element(GartenBuch b, string id) => b.Elemente.FirstOrDefault(e => e.Id == id);
    public static GartenPflanze? Pflanze(GartenBuch b, string id) => GartenKatalog.Hole(id) ?? b.Eigene.FirstOrDefault(p => p.Id == id);
    public static IEnumerable<GartenPflanze> AllePflanzen(GartenBuch b) => b.Eigene.Concat(GartenKatalog.Alle);

    static readonly Dictionary<string, string> Andersherum = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Karotte"] = "moehre", ["Karotten"] = "moehre", ["Porree"] = "lauch", ["Zwiebel"] = "zwiebel", ["Zwiebeln"] = "zwiebel", ["Salat"] = "kopfsalat", ["Bohne"] = "buschbohne", ["Bohnen"] = "buschbohne",
        ["Mais"] = "mais", ["Sellerie"] = "knollensellerie", ["Fenchel"] = "fenchel", ["Rote Beete"] = "rotebete", ["Kohl"] = "kopfkohl", ["Weißkohl"] = "kopfkohl", ["Rotkohl"] = "kopfkohl", ["Melone"] = "melone",
    };

    /// <summary>Pflanze nach Namen finden – auch Mehrzahl („Tomaten“) und übliche andere Wörter („Karotten“).</summary>
    public static GartenPflanze? Finde(GartenBuch b, string name)
    {
        var n = name.Trim(); if (n.Length == 0) return null;
        static string Stamm(string s) { s = s.ToLowerInvariant(); foreach (var e in new[] { "en", "n", "e", "s" }) if (s.Length > 4 && s.EndsWith(e, StringComparison.Ordinal)) return s[..^e.Length]; return s; }
        var alle = AllePflanzen(b).ToList();
        return alle.FirstOrDefault(p => p.Name.Equals(n, StringComparison.OrdinalIgnoreCase)) ?? (Andersherum.TryGetValue(n, out var id) ? GartenKatalog.Hole(id) : null) ?? alle.FirstOrDefault(p => Stamm(p.Name) == Stamm(n));
    }

    // ---------------- Plan ändern ----------------

    /// <summary>Neue Fläche an der ersten freien Stelle (Raster 10 cm, 40 cm Abstand zu anderen Flächen). Ohne freie Stelle wirft es mit einem Satz.</summary>
    public static GartenElement Neues(GartenBuch b, string art, double breite, double tiefe, string? name = null)
    {
        if (Arten.All(a => a.Art != art)) throw new ArgumentException($"Unbekannte Fläche „{art}“.");
        if (b.Elemente.Count >= MaxElemente) throw new InvalidOperationException($"Höchstens {MaxElemente} Flächen je Plan.");
        if (!Mass(breite, 20, 20000) || !Mass(tiefe, 20, 20000)) throw new ArgumentException("Breite und Länge bitte ab 20 cm.");
        if (breite > b.Breite || tiefe > b.Tiefe) throw new InvalidOperationException("Die Fläche ist größer als der Garten. Mach sie kleiner oder vergrößere den Garten.");
        const double frei = 40; var schritt = Math.Max(10, Math.Max(b.Breite, b.Tiefe) / 200);
        foreach (var rand in new[] { 50.0, 0 })
            for (var y = rand; y + tiefe <= b.Tiefe; y += schritt)
                for (var x = rand; x + breite <= b.Breite; x += schritt)
                {
                    if (b.Elemente.Any(e => x < e.X + e.B + frei && e.X < x + breite + frei && y < e.Y + e.T + frei && e.Y < y + tiefe + frei)) continue;
                    var nr = 1; while (b.Elemente.Any(e => e.Name == $"{ArtName(art)} {nr}")) nr++;
                    var el = new GartenElement { Id = BizJson.NewId("g"), Art = art, Name = string.IsNullOrWhiteSpace(name) ? $"{ArtName(art)} {nr}" : name.Trim(), X = x, Y = y, B = breite, T = tiefe };
                    b.Elemente.Add(el); b.Aktiv = el.Id; return el;
                }
        throw new InvalidOperationException("Dafür ist im Plan kein Platz frei. Verschieb etwas oder vergrößere den Garten.");
    }

    public static void Entferne(GartenBuch b, string id)
    {
        b.Elemente.RemoveAll(e => e.Id == id); b.Pflanzungen.RemoveAll(p => p.Beet == id); if (b.Aktiv == id) b.Aktiv = "";
    }

    /// <summary>Größe ändern; wird das Beet kürzer, schrumpfen die Pflanzstreifen aller Jahre im selben Verhältnis.</summary>
    public static void Groesse(GartenBuch b, GartenElement e, double breite, double tiefe)
    {
        var alt = Lang(e); e.B = breite; e.T = tiefe; var f = Lang(e) / alt; if (f >= 1) return;
        foreach (var p in b.Pflanzungen.Where(p => p.Beet == e.Id)) { p.Ab *= f; p.Laenge = Math.Min(p.Laenge * f, Lang(e) - p.Ab); }
    }

    /// <summary>Kultur in das Beet setzen: in den größten Streifen, der zu ihrer Zeit frei ist. Ist die Vorkultur vorher geerntet, zählt ihr Platz als frei (Nachkultur).</summary>
    public static Pflanzung Setze(GartenBuch b, string beetId, string pflanze, double? laenge = null)
    {
        var beet = Element(b, beetId) is { Art: "beet" } x ? x : throw new InvalidOperationException("Wähl zuerst ein Beet im Plan.");
        var g = Pflanze(b, pflanze) ?? throw new InvalidOperationException("Diese Pflanze ist nicht in der Liste.");
        if (b.Pflanzungen.Count >= MaxPflanzungen) throw new InvalidOperationException($"Höchstens {MaxPflanzungen} Pflanzungen je Plan.");
        var neu = new Pflanzung { Id = BizJson.NewId("p"), Beet = beetId, Pflanze = g.Id, Jahr = b.Jahr };
        double pos = 0, ab = 0, len = 0;
        foreach (var (von, bis) in b.Pflanzungen.Where(p => p.Beet == beetId && p.Jahr == b.Jahr && ZeitUeberlappt(b, p, neu)).Select(p => (p.Ab, p.Ab + p.Laenge)).Append((Lang(beet), Lang(beet))).OrderBy(p => p.Item1))
        {
            if (von - pos > len + 0.01) (ab, len) = (pos, von - pos);
            pos = Math.Max(pos, bis);
        }
        if (len < 10) throw new InvalidOperationException($"„{beet.Name}“ ist {b.Jahr} schon voll. Kürz einen Streifen oder nimm ein anderes Beet.");
        neu.Ab = ab; neu.Laenge = Math.Min(len, laenge ?? Math.Max(Math.Max(Math.Min(g.Reihe, Math.Max(g.Abstand, 40)), Lang(beet) / 3), Mindestlaenge(beet, g) ?? 0));
        b.Pflanzungen.Add(neu); return neu;
    }

    /// <summary>Kürzester Streifen (cm), in den eine Pflanze passt; null, wenn das Beet dafür zu schmal ist.</summary>
    public static double? Mindestlaenge(GartenElement beet, GartenPflanze g) =>
        (Kurz(beet) >= g.Reihe, Kurz(beet) >= g.Abstand) switch { (true, true) => Math.Min(g.Reihe, g.Abstand), (true, _) => g.Abstand, (_, true) => g.Reihe, _ => null };

    /// <summary>Beet unter mehreren Pflanzen aufteilen: gleich lang; braucht eine mehr, bekommt jede zuerst ihr Mindestmaß, sofern das Beet reicht.</summary>
    public static double[] Aufteilen(GartenElement beet, IReadOnlyList<GartenPflanze> pfl)
    {
        var gleich = Lang(beet) / pfl.Count; var min = pfl.Select(p => Mindestlaenge(beet, p) ?? 0).ToArray(); var rest = Lang(beet) - min.Sum();
        return min.All(m => m <= gleich) || rest < 5 * pfl.Count ? [.. pfl.Select(_ => gleich)] : [.. min.Select(m => m + rest / pfl.Count)];
    }

    /// <summary>Warum keine Pflanze in den Streifen passt und was hilft; null, wenn mindestens eine passt.</summary>
    public static string? KeinPlatz(GartenBuch b, Pflanzung p)
    {
        var beet = Element(b, p.Beet)!; var g = Wirksam(b, p); if (Anzahl(beet, g, p.Laenge).Anzahl > 0) return null;
        var laenger = Mindestlaenge(beet, g) is { } m ? $"Mach den Streifen mindestens {Meter(Math.Ceiling(m))} lang oder trag kleinere Abstände ein" : "Trag kleinere Abstände ein";
        return $"{g.Name} braucht {N(g.Reihe)} × {N(g.Abstand)} cm je Pflanze, der Streifen hat {N(Kurz(beet), "0.#")} × {N(p.Laenge, "0.#")} cm. {laenger}, z. B. von der Samentüte.";
    }

    /// <summary>Die Pflanze einer Pflanzung mit den Abständen, die dort gelten.</summary>
    public static GartenPflanze Wirksam(GartenBuch b, Pflanzung p)
    {
        var g = Pflanze(b, p.Pflanze)!; return p.Reihe == 0 && p.Abstand == 0 ? g : g.MitAbstand(p.Reihe > 0 ? p.Reihe : g.Reihe, p.Abstand > 0 ? p.Abstand : g.Abstand);
    }

    /// <summary>Stehen zwei Kulturen zur selben Zeit im Beet? Ohne bekannte Termine gilt: ja.</summary>
    public static bool ZeitUeberlappt(GartenBuch b, Pflanzung p, Pflanzung q) =>
        Start(b, p) is not { } a || Ende(b, p) is not { } ae || Start(b, q) is not { } c || Ende(b, q) is not { } ce || (a < ce && c < ae);

    // ---------------- Pflanzen zählen, Termine ----------------

    /// <summary>So viele Pflanzen passen in den Streifen: Reihen längs oder quer, je nachdem, was mehr ergibt. Jede Pflanze braucht Reihenabstand × Abstand in der Reihe.</summary>
    public static (int Anzahl, int Reihen, int JeReihe, bool Laengs) Anzahl(GartenElement beet, GartenPflanze p, double laenge)
    {
        static int F(double a, double d) => (int)Math.Floor(a / d + 1e-6);
        var (lr, lp, qr, qp) = (F(Kurz(beet), p.Reihe), F(laenge, p.Abstand), F(laenge, p.Reihe), F(Kurz(beet), p.Abstand));
        return lr * lp >= qr * qp ? (lr * lp, lr, lp, true) : (qr * qp, qr, qp, false);
    }

    /// <summary>Pflanzfenster im Jahr: eigene Pflanzen mit eigenem Termin, sonst Tabelle 4 zum eingetragenen Frostdatum.</summary>
    public static (DateOnly Von, DateOnly Bis)? Fenster(GartenBuch b, GartenPflanze p, int jahr)
    {
        static DateOnly D(int jahr, int tag) { var d = new DateOnly(2025, 1, 1).AddDays(tag - 1); return new(jahr, d.Month, d.Day); }
        if (TagMonat(p.Ab) is { } a && TagMonat(p.Bis) is { } z) return (D(jahr, a), D(z < a ? jahr + 1 : jahr, z));
        return FrostTag(b.Frost) is { } f && GartenKatalog.Fenster(p.Id, f, out _) is { } w ? (D(jahr, w.Von), D(jahr, w.Bis)) : null;
    }

    public static DateOnly? Start(GartenBuch b, Pflanzung p) => BizJson.Datum(p.Datum) ?? (Pflanze(b, p.Pflanze) is { } g ? Fenster(b, g, p.Jahr)?.Von : null);
    public static DateOnly? Ende(GartenBuch b, Pflanzung p) => Start(b, p) is { } s && Pflanze(b, p.Pflanze) is { ErnteBis: > 0 } g ? s.AddDays(g.ErnteBis) : null;

    /// <summary>Alle Termine zu einem Gartenjahr, sortiert: vorziehen, säen/pflanzen, ernten und eigene Aufgaben.</summary>
    public static List<GartenTermin> Termine(GartenBuch b, int jahr)
    {
        var r = new List<GartenTermin>();
        foreach (var p in b.Pflanzungen.Where(p => p.Jahr == jahr))
        {
            if (Pflanze(b, p.Pflanze) is null || Element(b, p.Beet) is not { } beet || Start(b, p) is not { } s) continue;
            var g = Wirksam(b, p);
            var menge = Pflanzen(Anzahl(beet, g, p.Laenge).Anzahl);
            void T(string art, DateOnly von, DateOnly bis, string titel, string info) { var k = $"{p.Id}-{art}"; r.Add(new(k, art, von, bis, titel, info, b.Erledigt.Contains(k))); }
            if (g.Jungpflanze && g.Vorzucht > 0) T("vorziehen", s.AddDays(-7 * g.Vorzucht), s.AddDays(-7 * g.Vorzucht), $"{g.Name} vorziehen", $"{beet.Name}, {menge}, {(g.Vorzucht == 1 ? "1 Woche" : g.Vorzucht + " Wochen")} vor dem Auspflanzen");
            T("pflanzen", s, p.Datum.Length > 0 ? s : Fenster(b, g, p.Jahr)?.Bis ?? s, g.Jungpflanze ? $"{g.Name} auspflanzen" : g.Id is "zwiebel" or "schalotte" or "knoblauch" or "kartoffel" ? $"{g.Name} stecken" : $"{g.Name} säen",
                $"{beet.Name}, {menge}, Reihen {N(g.Reihe)} cm, in der Reihe {N(g.Abstand)} cm" + (g.Tiefe > 0 && !g.Jungpflanze ? $", {N(g.Tiefe, "0.#")} cm tief" : ""));
            if (g.ErnteVon > 0) T("ernten", s.AddDays(g.ErnteVon), s.AddDays(g.ErnteBis), $"{g.Name} ernten", $"{beet.Name}, {(g.ErnteVon == g.ErnteBis ? g.ErnteVon.ToString(De) : $"{g.ErnteVon} bis {g.ErnteBis}")} Tage nach dem {(g.Jungpflanze ? "Auspflanzen" : "Säen")}");
        }
        foreach (var a in b.Aufgaben) if (BizJson.Datum(a.Datum) is { } d && d.Year == jahr) r.Add(new(a.Id, "eigene", d, d, a.Text, "Eigene Aufgabe", b.Erledigt.Contains(a.Id)));
        return [.. r.OrderBy(t => t.Von).ThenBy(t => t.Titel, StringComparer.Ordinal)];
    }

    /// <summary>Offene Aufgaben als Kalenderdatei (ganztägige Termine, darum ohne Zeitzonen-Verschiebung).</summary>
    public static string Ics(GartenBuch b, int jahr) => Trendo.Core.Sys.Ics.Export(Termine(b, jahr).Where(t => !t.Erledigt).Select(t =>
        new CalEvent($"{t.Key}-{jahr}@gartenplan", t.Von.ToDateTime(TimeOnly.MinValue), t.Bis.AddDays(1).ToDateTime(TimeOnly.MinValue), t.Titel, "", t.Info, true, -1)), null, TimeZoneInfo.Local);

    // ---------------- Fruchtfolge und Mischkultur ----------------

    static Pflanzung? ZuFrueh(GartenBuch b, string beet, string familie, int jahr)
    {
        var pause = GartenKatalog.Pausen.GetValueOrDefault(familie);
        return b.Pflanzungen.Where(p => p.Beet == beet && p.Jahr < jahr && jahr - p.Jahr < pause && Pflanze(b, p.Pflanze)?.Familie == familie).MaxBy(p => p.Jahr);
    }

    /// <summary>Hinweise für ein Jahr: Fruchtfolge (gleiche Familie zu früh), Nachbarn im selben Beet, zu wenig Platz, doppelt belegte Streifen, fehlende Termine.</summary>
    public static List<GartenHinweis> Hinweise(GartenBuch b, int jahr)
    {
        var r = new List<GartenHinweis>();
        void Add(string stufe, string text, GartenElement beet) { if (r.All(x => x.Text != text)) r.Add(new(stufe, text, beet.Id)); }
        foreach (var beet in b.Elemente.Where(e => e.Art == "beet"))
        {
            var jetzt = b.Pflanzungen.Where(p => p.Beet == beet.Id && p.Jahr == jahr).Select(p => (P: p, G: Wirksam(b, p))).ToList();
            foreach (var fam in jetzt.Select(x => x.G.Familie).Distinct())
                if (ZuFrueh(b, beet.Id, fam, jahr) is { } vor)
                    Add("warnung", $"{beet.Name}: {fam} standen hier schon {vor.Jahr} ({Pflanze(b, vor.Pflanze)!.Name}). Frühestens {vor.Jahr + GartenKatalog.Pausen[fam]} wieder.", beet);
            for (var i = 0; i < jetzt.Count; i++)
            {
                var (p, g) = jetzt[i];
                if (KeinPlatz(b, p) is { } eng) Add("warnung", $"{beet.Name}: {eng}", beet);
                if (GartenKatalog.TerminHinweis(g.Id) is { } th) { if (p.Datum.Length == 0) Add("info", $"{g.Name}: {th}", beet); }
                else if (b.Frost.Length > 0 && Start(b, p) is null) Add("info", GartenKatalog.Hole(g.Id) is null ? $"{g.Name}: Pflanzzeit fehlt. Trag sie bei der Pflanze oder als Datum ein." : $"{g.Name}: Für dieses Frostdatum nennt die Quelle keine sichere Pflanzzeit im Freien. Trag ein Datum ein.", beet);
                foreach (var (q, h) in jetzt.Skip(i + 1).Where(x => ZeitUeberlappt(b, p, x.P)))
                {
                    if (p.Ab < q.Ab + q.Laenge - 0.5 && q.Ab < p.Ab + p.Laenge - 0.5) Add("warnung", $"{beet.Name}: {g.Name} und {h.Name} liegen auf demselben Streifen.", beet);
                    var n = GartenKatalog.Nachbarn(g.Id, h.Id); if (n == 0) continue;
                    Add(n < 0 ? "warnung" : "gut", $"{beet.Name}: {g.Name} neben {h.Name} gilt als {(n < 0 ? "ungünstig" : "gute Mischung")}.", beet);
                }
            }
        }
        return [.. r.OrderBy(x => x.Stufe switch { "warnung" => 0, "info" => 1, _ => 2 })];
    }

    /// <summary>Fruchtfolge für das nächste Jahr: Die Kulturen eines Beets ziehen gemeinsam in ein anderes. Bis 7 Beete prüft Trendo jede Verteilung, darüber jedes Weiterrücken,
    /// und nimmt die mit den wenigsten Verstößen gegen die Anbaupausen. Bestehende Pflanzungen des Folgejahres werden nie ersetzt.</summary>
    public static (int Jahr, int Anzahl, int Verstoesse) FolgejahrPlanen(GartenBuch b)
    {
        var ziel = b.Jahr + 1; var beete = b.Elemente.Where(e => e.Art == "beet").ToList();
        var alt = b.Pflanzungen.Where(p => p.Jahr == b.Jahr).ToList();
        if (alt.Count == 0) throw new InvalidOperationException($"Für {b.Jahr} ist noch nichts gepflanzt.");
        if (b.Pflanzungen.Any(p => p.Jahr == ziel)) throw new InvalidOperationException($"Für {ziel} gibt es schon Pflanzungen. Trendo ersetzt sie nicht.");
        if (b.Pflanzungen.Count + alt.Count > MaxPflanzungen) throw new InvalidOperationException($"Höchstens {MaxPflanzungen} Pflanzungen je Plan.");
        // Kosten je Umzug i → k einmal rechnen: 1000 je Verstoß, 10 wenn kein Platz ist, 1 wenn alles im selben Beet bleibt
        var kosten = new int[beete.Count, beete.Count];
        for (var i = 0; i < beete.Count; i++)
            for (var k = 0; k < beete.Count; k++)
                foreach (var p in alt.Where(p => p.Beet == beete[i].Id))
                {
                    var g = Wirksam(b, p);
                    if (ZuFrueh(b, beete[k].Id, g.Familie, ziel) is not null) kosten[i, k] += 1000;
                    if (Anzahl(beete[i], g, p.Laenge).Anzahl > 0 && Anzahl(beete[k], g, p.Laenge * Lang(beete[k]) / Lang(beete[i])).Anzahl == 0) kosten[i, k] += 10;
                    if (i == k) kosten[i, k]++;
                }
        int[]? best = null; var bk = int.MaxValue; var wege = beete.Count <= 7 ? Verteilungen([.. Enumerable.Range(0, beete.Count)], 0)
            : Enumerable.Range(0, beete.Count).Select(s => Enumerable.Range(0, beete.Count).Select(i => (i + s) % beete.Count).ToArray());
        foreach (var w in wege) { var k = 0; for (var i = 0; i < w.Length; i++) k += kosten[i, w[i]]; if (k < bk) { bk = k; best = [.. w]; } }
        for (var i = 0; i < beete.Count; i++)
        {
            var nach = beete[best![i]]; var f = Lang(nach) / Lang(beete[i]);
            foreach (var p in alt.Where(p => p.Beet == beete[i].Id))
            {
                var len = Math.Clamp(p.Laenge * f, 5, Lang(nach));
                b.Pflanzungen.Add(new() { Id = BizJson.NewId("p"), Beet = nach.Id, Pflanze = p.Pflanze, Jahr = ziel, Ab = Math.Min(p.Ab * f, Lang(nach) - len), Laenge = len, Reihe = p.Reihe, Abstand = p.Abstand });
            }
        }
        b.Jahr = ziel;
        return (ziel, alt.Count, bk / 1000);
    }

    static IEnumerable<int[]> Verteilungen(int[] a, int k)
    {
        if (k >= a.Length - 1) { yield return a; yield break; }
        for (var i = k; i < a.Length; i++) { (a[k], a[i]) = (a[i], a[k]); foreach (var x in Verteilungen(a, k + 1)) yield return x; (a[k], a[i]) = (a[i], a[k]); }
    }

    // ---------------- Mengen ----------------

    public static GartenMengen Mengen(GartenBuch b)
    {
        var fl = b.Elemente.Where(e => e.Art == "beet").Sum(e => e.B * e.T) / 10000;
        var erde = fl * b.Fuellhoehe * 10; var mulch = fl * b.Mulch * 10; var wasser = fl * Math.Max(0, WasserJeWoche - b.Regen);
        static int S(double l, double s) => (int)Math.Ceiling(l / s - 1e-9);
        static string Sack(int n) => n == 1 ? "1 Sack" : $"{N(n, "#,0")} Säcke";
        var es = S(erde, b.SackErde); var ms = S(mulch, b.SackMulch);
        return new(fl, erde, es, mulch, ms, wasser,
        [
            $"Beetfläche: Breite × Länge aller Beete = {N(fl)} m²",
            $"Erde: {N(fl)} m² × {N(b.Fuellhoehe)} cm × 10 = {N(erde, "#,0")} Liter, geteilt durch {N(b.SackErde)} Liter je Sack = {Sack(es)}",
            $"Mulch: {N(fl)} m² × {N(b.Mulch)} cm × 10 = {N(mulch, "#,0")} Liter, geteilt durch {N(b.SackMulch)} Liter je Sack = {Sack(ms)}",
            $"Wasser: {N(fl)} m² × ({N(WasserJeWoche)} mm Bedarf − {N(b.Regen)} mm Regen) = {N(wasser, "#,0")} Liter je Woche",
        ]);
    }

    // ---------------- Zeichnung ----------------

    public const double RandLinks = 44, RandOben = 40;

    /// <summary>Maßstäblicher Plan (1 Einheit = 1 cm). Beete zeigen ihre Streifen mit Pflanzstellen des gewählten Jahres. Treffer: Kennung der Fläche.</summary>
    public static Scene Plan(GartenBuch b, bool papier = false, string? aktiv = null)
    {
        const double L = RandLinks, O = RandOben, U = 46;
        var ink = papier ? "#1B1B1B" : "#EDE8DC"; var leise = papier ? "#555555" : "#A9A395"; var gitter = papier ? "#DDDDD8" : "#2A2C30";
        double W = b.Breite, H = b.Tiefe, sc = Math.Max(1, Math.Max(W, H) / 1200); // große Gärten: Schrift wächst mit, damit sie eingepasst lesbar bleibt
        var s = new List<Prim> { new PRect(0, 0, W + L * sc + 20, H + (O + U) * sc, papier ? "#FFFFFF" : "#101014"), new PRect(L * sc, O * sc, W, H, papier ? "#F7F6F1" : "#191B1E", leise) };
        double X0 = L * sc, Y0 = O * sc, F = 13 * sc; var hits = new Dictionary<string, (double, double, double, double)>();
        var ohne = false; var schilder = new List<(double X, double Y, double W, double H)>(); var groesste = Math.Max(W, H); var schritt = groesste <= 2000 ? 100 : groesste <= 6000 ? 500 : 2000;
        for (double x = 0; x <= W + 0.1; x += schritt) { if (x > 0 && x < W) s.Add(new PLine(X0 + x, Y0, X0 + x, Y0 + H, gitter, sc)); s.Add(new PText(X0 + x, Y0 - 8 * sc, N(x / 100, "0") + " m", F, leise)); }
        for (double y = schritt; y <= H + 0.1; y += schritt) { if (y < H) s.Add(new PLine(X0, Y0 + y, X0 + W, Y0 + y, gitter, sc)); s.Add(new PText(X0 - 6 * sc, Y0 + y + 4 * sc, N(y / 100, "0") + " m", F, leise, false, 1)); }
        foreach (var e in b.Elemente.OrderBy(e => e.Art switch { "rasen" => 0, "weg" => 1, "baum" => 3, _ => 2 }))
        {
            double x = X0 + e.X, y = Y0 + e.Y; var farbe = Arten.First(a => a.Art == e.Art).Farbe; var rand = e.Id == aktiv && !papier ? "#D4A017" : "#2A241D";
            if (e.Art == "baum") { var r = Math.Min(e.B, e.T) / 2; s.Add(new PCircle(x + e.B / 2, y + e.T / 2, r, farbe, rand)); s.Add(new PCircle(x + e.B / 2, y + e.T / 2, Math.Max(3, r / 8), "#8A6B47")); }
            else s.Add(new PRect(x, y, e.B, e.T, farbe, rand, e.Art == "beet" ? 4 : 0, false, 1, e.Id));
            if (e.Art == "beet")
            {
                foreach (var p in b.Pflanzungen.Where(p => p.Beet == e.Id && p.Jahr == b.Jahr).OrderBy(p => Start(b, p)))
                {
                    if (Pflanze(b, p.Pflanze) is null) continue;
                    var g = Wirksam(b, p);
                    var hoch = e.T >= e.B; var (sx, sy, sw, sh) = hoch ? (x, y + p.Ab, e.B, p.Laenge) : (x + p.Ab, y, p.Laenge, e.T);
                    s.Add(new PRect(sx + 2, sy + 2, Math.Max(1, sw - 4), Math.Max(1, sh - 4), "#463524", "#8A6B47", 3));
                    ohne |= !Streifen(s, b, e, p, g, hoch, (sx, sy, sw, sh), (X0, Y0), F, schilder);
                }
                s.Add(new PText(x, y - 5 * sc, Kuerzen(e.Name, Math.Max(e.B + 30, 60 * sc), F), F, ink, true, -1));
            }
            else if (e.B >= 40 * sc && e.T >= 18 * sc) Schild(s, e.Name, x + e.B / 2, y + e.T / 2 + (e.Art == "baum" ? e.T / 4 : 0), e.B - 6, F);
            hits[e.Id] = (x, y, e.B, e.T);
        }
        s.Add(new PText(X0, Y0 + H + 20 * sc, $"{b.Name} · {b.Jahr} · {Meter(W)} × {Meter(H)}", F, ink, true, -1));
        s.Add(new PText(X0, Y0 + H + 37 * sc, $"Flächen maßstäblich, Raster {N(schritt / 100.0, "0")} m" + (ohne ? ". Namen ohne Platz im Plan stehen in der Liste." : ""), F, leise, false, -1));
        return new(W + L * sc + 20, H + (O + U) * sc, 0, 1, s, hits);
    }

    /// <summary>Ein Punkt je Pflanzstelle; dichte Saat wird ausgedünnt gezeichnet (höchstens rund 300 Punkte je Streifen) – die genaue Zahl steht in der Liste.</summary>
    static List<PCircle> Stellen(GartenElement e, Pflanzung p, GartenPflanze g, bool hoch, double sx, double sy)
    {
        var s = new List<PCircle>(); var (n, reihen, je, laengs) = Anzahl(e, g, p.Laenge); if (n == 0) return s;
        var jeder = (int)Math.Ceiling(Math.Max(n / 300.0, 6 / g.Abstand)); var r = Math.Clamp(g.Abstand / 4, 2, 11);
        for (var i = 0; i < reihen; i += Math.Max(1, reihen / 60))
            for (var k = 0; k < je; k += jeder)
            {
                double quer = (i + 0.5) / reihen, entlang = (k + 0.5) / je;
                var (l, q) = laengs ? (entlang * p.Laenge, quer * Kurz(e)) : (quer * p.Laenge, entlang * Kurz(e));
                s.Add(hoch ? new PCircle(sx + q, sy + l, r, "#6FA35C") : new PCircle(sx + l, sy + q, r, "#6FA35C"));
            }
        return s;
    }

    /// <summary>Pflanzstellen und Name eines Streifens, ohne dass das Schild eine Pflanze verdeckt: erst eine Lücke nahe der Mitte, sonst ein Band am oberen Rand
    /// (die Punkte rücken zusammen), sonst neben dem Beet. Findet sich nirgends Platz, bleibt der Name weg und die Antwort ist false.</summary>
    static bool Streifen(List<Prim> s, GartenBuch b, GartenElement e, Pflanzung p, GartenPflanze g, bool hoch, (double X, double Y, double W, double H) f, (double X, double Y) null0, double pt, List<(double X, double Y, double W, double H)> schilder)
    {
        var st = Stellen(e, p, g, hoch, f.X, f.Y); double h = pt * 1.5, rand = pt * 0.8; var name = Kuerzen(g.Name, f.W - 6 - rand, pt); var w = SchildBreite(name, pt); var innen = w <= f.W - 4 && (name == g.Name || name.Length >= 4);
        bool Frei(double cx, double cy) => st.All(c => { var dx = Math.Max(0, Math.Abs(c.Cx - cx) - w / 2); var dy = Math.Max(0, Math.Abs(c.Cy - cy) - h / 2); return dx * dx + dy * dy >= c.R * c.R; });
        if (innen && f.H >= h + 4)
        {
            double hx = (f.W - w) / 2 - 2, hy = (f.H - h) / 2 - 2; (double X, double Y)? best = null; var nah = double.MaxValue;
            for (var i = -20; i <= 20; i++)
                for (var k = -2; k <= 2; k++)
                {
                    double dx = hx * k / 2, dy = hy * i / 20, weit = dx * dx + dy * dy;
                    if (weit < nah && Frei(f.X + f.W / 2 + dx, f.Y + f.H / 2 + dy)) { best = (f.X + f.W / 2 + dx, f.Y + f.H / 2 + dy); nah = weit; }
                }
            if (best is { } m) { s.AddRange(st); Merken(m.X, m.Y, name); return true; }
            var band = h + 4; // so viel Höhe bekommt der Name; die Punkte dürfen sich dabei nicht berühren
            var eng = st.Select(c => c.Cy).Distinct().Order().ToList(); var pitch = eng.Zip(eng.Skip(1), (u, v) => v - u).DefaultIfEmpty(f.H).Min(); var q = (f.H - band) / f.H;
            var neu = st.Select(c => c with { Cy = f.Y + band + (c.Cy - f.Y) * q }).ToList();
            if (q > 0 && pitch * q >= 2 * st[0].R && neu.All(c => c.Cy - c.R >= f.Y + band - 2)) { s.AddRange(neu); Merken(f.X + f.W / 2, f.Y + 2 + h / 2, name); return true; }
        }
        s.AddRange(st); name = g.Name; w = SchildBreite(name, pt);
        foreach (var x in new[] { e.X + null0.X + e.B + 4 + w / 2, e.X + null0.X - 4 - w / 2 })
        {
            var r = (X: x - w / 2, Y: f.Y + f.H / 2 - h / 2, W: w, H: h);
            bool Trifft(double ax, double ay, double aw, double ah) => r.X < ax + aw && ax < r.X + r.W && r.Y < ay + ah && ay < r.Y + r.H;
            if (r.X < null0.X || r.X + w > null0.X + b.Breite || b.Elemente.Any(o => Trifft(o.X + null0.X, o.Y + null0.Y - (o.Art == "beet" ? h : 0), o.B, o.T + (o.Art == "beet" ? h : 0))) || schilder.Any(o => Trifft(o.X, o.Y, o.W, o.H))) continue;
            Merken(x, f.Y + f.H / 2, name); return true;
        }
        return false;
        void Merken(double cx, double cy, string t) { schilder.Add((cx - w / 2, cy - h / 2, w, h)); Schild(s, t, cx, cy, double.MaxValue, pt); }
    }
    static double SchildBreite(string t, double pt) => t.Length * pt * 0.58 + pt * 0.8;

    static void Schild(List<Prim> s, string t, double cx, double cy, double breite, double pt)
    {
        var k = Kuerzen(t, breite, pt); var w = SchildBreite(k, pt);
        s.Add(new PRect(cx - w / 2, cy - pt * 0.75, w, pt * 1.5, "#15130F", null, 3, false, 0.85)); s.Add(new PText(cx, cy + pt * 0.35, k, pt, "#F4EFE3"));
    }
    static string Kuerzen(string t, double breite, double pt) { var n = (int)Math.Clamp(breite / (pt * 0.58), 2, 1000); return t.Length <= n ? t : t[..(n - 1)].TrimEnd() + "…"; }

    // ---------------- Austausch ----------------

    public static readonly string[] CsvKopf = ["Name", "Familie", "Reihenabstand cm", "Abstand cm", "Saattiefe cm", "Jungpflanze", "Vorzucht Wochen", "Ernte ab Tage", "Ernte bis Tage", "Pflanzen ab", "Pflanzen bis", "Quelle"];

    /// <summary>Pflanzenliste (eigene und Katalog) als CSV; die Pflanzzeit richtet sich nach dem eingetragenen Frostdatum.</summary>
    public static string PflanzenCsv(GartenBuch b)
    {
        var sb = new StringBuilder(string.Join(";", CsvKopf)).Append("\r\n");
        static string T(DateOnly? d) => d?.ToString("dd.MM.", CultureInfo.InvariantCulture) ?? "";
        static string Z(double v) => v > 0 ? v.ToString("0.##", De) : "";
        foreach (var p in AllePflanzen(b))
        {
            var f = Fenster(b, p, 2025);
            sb.Append(string.Join(";", ExportZelle.Csv(p.Name), ExportZelle.Csv(p.Familie), Z(p.Reihe), Z(p.Abstand), Z(p.Tiefe), p.Jungpflanze ? "ja" : "nein", Z(p.Vorzucht), Z(p.ErnteVon), Z(p.ErnteBis), T(f?.Von), T(f?.Bis), ExportZelle.Csv(p.Quelle))).Append("\r\n");
        }
        return sb.ToString();
    }

    /// <summary>Pflanzenliste einlesen: neue Namen werden eigene Pflanzen, vorhandene bleiben unverändert. Zeilen mit Fehlern werden mit Grund übersprungen.</summary>
    public static (int Neu, List<string> Uebersprungen) PflanzenEinlesen(GartenBuch b, string csv)
    {
        var rows = Shop.ParseCsv(csv); if (rows.Count == 0) throw new InvalidOperationException("Die Datei ist leer.");
        var kopf = rows[0].Select(x => x.Trim()).ToList(); int S(string n) => kopf.FindIndex(k => k.Equals(n, StringComparison.OrdinalIgnoreCase));
        if (S("Name") < 0 || S("Reihenabstand cm") < 0 || S("Abstand cm") < 0) throw new InvalidOperationException("Es fehlen Spalten. Nötig sind „Name“, „Reihenabstand cm“ und „Abstand cm“.");
        var neu = 0; var weg = new List<string>();
        for (var i = 1; i < rows.Count; i++)
        {
            var r = rows[i]; var zahlOk = true;
            string F(string n) => S(n) is >= 0 and var c && c < r.Length ? ExportZelle.Zurueck(r[c].Trim()) : "";
            double Zahl(string n) { var t = F(n); if (t.Length == 0) return 0; if (double.TryParse(t.Replace('.', ','), NumberStyles.AllowDecimalPoint, De, out var v) && v <= 10000) return v; zahlOk = false; return 0; }
            var name = F("Name"); var fam = F("Familie"); var q = F("Quelle");
            if (name.Length > 0 && AllePflanzen(b).Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) { weg.Add($"Zeile {i + 1}: „{name}“ gibt es schon"); continue; }
            if (b.Eigene.Count >= MaxEigene) { weg.Add($"ab Zeile {i + 1}: höchstens {MaxEigene} eigene Pflanzen"); break; }
            var p = new GartenPflanze
            {
                Id = BizJson.NewId("e"), Name = name, Familie = fam.Length == 0 ? GartenKatalog.Andere : fam, Reihe = Zahl("Reihenabstand cm"), Abstand = Zahl("Abstand cm"), Tiefe = Zahl("Saattiefe cm"),
                Jungpflanze = F("Jungpflanze").Equals("ja", StringComparison.OrdinalIgnoreCase), Vorzucht = (int)Zahl("Vorzucht Wochen"), ErnteVon = (int)Zahl("Ernte ab Tage"), ErnteBis = (int)Math.Max(Zahl("Ernte bis Tage"), S("Ernte bis Tage") < 0 || F("Ernte bis Tage").Length == 0 ? Zahl("Ernte ab Tage") : 0),
                Ab = F("Pflanzen ab"), Bis = F("Pflanzen bis"), Quelle = q.Length == 0 ? "Eigene Angabe" : q[..Math.Min(q.Length, 200)],
            };
            if (!zahlOk) { weg.Add($"Zeile {i + 1}: keine gültige Zahl"); continue; }
            if (PflanzeProblem(p) is { } x) { weg.Add($"Zeile {i + 1}: {x}"); continue; }
            b.Eigene.Add(p); neu++;
        }
        return (neu, weg);
    }

    /// <summary>PDF: Plan, Pflanzliste, Aufgaben, Mengen mit Rechenweg, Hinweise und Quellen.</summary>
    public static int Pdf(GartenBuch b, string path)
    {
        using var pdf = new BizPdf("Gartenplan", "") /* T-0826a: Trendo ist nicht der Autor */; pdf.Footer = Hinweis;
        pdf.Write($"{b.Name} {b.Jahr}", 16, true); pdf.Y += 2;
        HausPdf.Zeichnung(pdf, Plan(b, true), 190);
        void Titel(string t) { pdf.Y += 4; pdf.Need(30); pdf.Write(t, 13, true); pdf.Y += 1; }
        var pfl = b.Pflanzungen.Where(p => p.Jahr == b.Jahr).ToList();
        if (pfl.Count > 0)
        {
            Titel("Pflanzliste");
            pdf.Table(["Beet", "Pflanze", "Streifen", "Pflanzen", "Reihe × Abstand", "Termin"], [36, 36, 24, 18, 32, 24], "llrrrl", pfl.Select(p =>
            {
                var e = Element(b, p.Beet)!; var g = Wirksam(b, p);
                return new[] { e.Name, g.Name, Meter(p.Laenge), N(Anzahl(e, g, p.Laenge).Anzahl, "0"), $"{N(g.Reihe)} × {N(g.Abstand)} cm", Start(b, p) is { } d ? BizJson.Text(d) : "offen" };
            }), 9);
        }
        var termine = Termine(b, b.Jahr);
        if (termine.Count > 0) { Titel("Aufgaben"); pdf.Table(["Von", "Bis", "Aufgabe", "Angaben"], [22, 22, 52, 74], "llll", termine.Select(t => new[] { BizJson.Text(t.Von), t.Bis == t.Von ? "" : BizJson.Text(t.Bis), t.Titel + (t.Erledigt ? " (erledigt)" : ""), t.Info }), 9); }
        Titel("Mengen"); foreach (var z in Mengen(b).Rechenweg) pdf.Write(z, 9.5);
        var hin = Hinweise(b, b.Jahr); if (hin.Count > 0) { Titel("Hinweise"); foreach (var h in hin) pdf.Write(h.Text, 9.5); }
        Titel("Quellen"); foreach (var q in GartenKatalog.Quellen) pdf.Write($"{q.Titel}. Stand: {q.Stand}.", 8.5);
        return pdf.Save(path);
    }

    public static GartenBuch BeispielBuch(int jahr)
    {
        var b = new GartenBuch { Name = "Gemüsegarten", Breite = 1100, Tiefe = 700, Frost = "10.05.", Jahr = jahr, Aktiv = "g-beet1" };
        void E(string id, string art, string name, double x, double y, double w, double t) => b.Elemente.Add(new() { Id = id, Art = art, Name = name, X = x, Y = y, B = w, T = t });
        void P(string beet, string pfl, double ab, double len, int j) => b.Pflanzungen.Add(new() { Id = $"p-{beet}-{pfl}-{j}", Beet = beet, Pflanze = pfl, Jahr = j, Ab = ab, Laenge = len });
        E("g-beet1", "beet", "Beet 1", 50, 60, 120, 400); E("g-beet2", "beet", "Beet 2", 220, 60, 120, 400); E("g-beet3", "beet", "Beet 3", 390, 60, 120, 400); E("g-beet4", "beet", "Beet 4", 560, 60, 120, 400);
        E("g-weg", "weg", "Weg", 50, 490, 630, 60); E("g-baum", "baum", "Apfelbaum", 700, 60, 190, 190); E("g-kompost", "kompost", "Kompost", 750, 560, 120, 120); E("g-rasen", "rasen", "Rasen", 50, 570, 630, 110);
        P("g-beet1", "tomate", 0, 230, jahr); P("g-beet1", "petersilie", 230, 170, jahr);
        P("g-beet2", "moehre", 0, 200, jahr); P("g-beet2", "zwiebel", 200, 200, jahr);
        P("g-beet3", "buschbohne", 0, 250, jahr); P("g-beet3", "rotebete", 250, 150, jahr);
        P("g-beet4", "kopfkohl", 0, 250, jahr); P("g-beet4", "kopfsalat", 250, 150, jahr);
        P("g-beet2", "pastinake", 0, 400, jahr - 1); P("g-beet1", "buschbohne", 0, 400, jahr - 1);
        return b;
    }
}

/// <summary>Zeichnung (<see cref="Scene"/>) in eine laufende PDF-Seite setzen – für Gartenplan und Verlegepläne.</summary>
public static class HausPdf
{
    public static void Zeichnung(BizPdf pdf, Scene s, double maxHoehe)
    {
        const double Mm = 72 / 25.4; var f = Math.Min((pdf.Right - pdf.Left) / s.Width, maxHoehe / s.Height); pdf.Need(Math.Min(250, s.Height * f + 2)); var top = pdf.Y;
        double X(double v) => (pdf.Left + v * f) * Mm; double Y(double v) => (top + v * f) * Mm;
        static PdfSharp.Drawing.XColor C(string c, double o = 1) { var n = int.Parse(c.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture); return PdfSharp.Drawing.XColor.FromArgb((int)(o * 255), n >> 16 & 255, n >> 8 & 255, n & 255); }
        foreach (var p in s.Prims)
            switch (p)
            {
                case PRect r: pdf.G.DrawRectangle(r.Stroke is { } st ? new PdfSharp.Drawing.XPen(C(st), 0.4) : null, new PdfSharp.Drawing.XSolidBrush(C(r.Fill, r.Opacity)), X(r.X), Y(r.Y), r.W * f * Mm, r.H * f * Mm); break;
                case PLine l: pdf.G.DrawLine(new PdfSharp.Drawing.XPen(C(l.Color), 0.4), X(l.X1), Y(l.Y1), X(l.X2), Y(l.Y2)); break;
                case PCircle c: pdf.G.DrawEllipse(new PdfSharp.Drawing.XSolidBrush(C(c.Fill)), X(c.Cx - c.R), Y(c.Cy - c.R), 2 * c.R * f * Mm, 2 * c.R * f * Mm); break;
                case PText t:
                {
                    var pt = Math.Max(3, t.Size * f * Mm); var fmt = t.Anchor < 0 ? PdfSharp.Drawing.XStringFormats.BaseLineLeft : t.Anchor > 0 ? PdfSharp.Drawing.XStringFormats.BaseLineRight : PdfSharp.Drawing.XStringFormats.BaseLineCenter;
                    pdf.G.DrawString(t.Text, BizPdf.F(pt, t.Bold), new PdfSharp.Drawing.XSolidBrush(C(t.Color)), new PdfSharp.Drawing.XPoint(X(t.X), Y(t.Y)), fmt); break;
                }
            }
        pdf.Y = top + s.Height * f + 2;
    }
}
