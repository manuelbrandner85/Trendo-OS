using System.Text.Json.Nodes;

namespace Trendo.Core.Sys;

/// <summary>Eine Seite im Raster der PDF-Werkstatt: Datei in der Liste, Seite darin (0-basiert), zusätzliche Drehung (0/90/180/270).</summary>
public readonly record struct RasterSeite(int Datei, int Seite, int Dreh);

/// <summary>T-0829e: Rechenregeln des Seitenrasters der PDF-Werkstatt – ohne Oberfläche. Eingelesen wird aus gespeicherten Dokumenten, die beschädigt oder verändert sein können:
/// Anzahl, Werte und Drehung werden deshalb hier begrenzt.</summary>
public static class PdfRaster
{
    /// <summary>So viele Seiten nimmt eine Liste auf. Darüber wird abgelehnt, nicht still gekürzt.</summary>
    public const int MaxSeiten = 10_000;
    /// <summary>Größte Datei, die eingelesen wird – geprüft vor dem Lesen.</summary>
    public const long MaxDatei = 500L << 20;

    /// <summary>Seitenliste eines gespeicherten Dokuments; unsinnige Einträge fallen weg, mehr als <see cref="MaxSeiten"/> werden nicht gelesen.</summary>
    public static List<RasterSeite> Lesen(JsonNode? n, int dateien)
    {
        var l = new List<RasterSeite>(); if (n is not JsonArray a) return l;
        foreach (var o in a.OfType<JsonObject>().Take(MaxSeiten))
            if (Zahl(o["f"]) is { } f && f >= 0 && f < dateien && Zahl(o["p"]) is { } p && p >= 0) l.Add(new(f, p, Viertel(Zahl(o["r"]) ?? 0)));
        return l;
    }
    public static JsonArray Json(IEnumerable<RasterSeite> seiten) => new([.. seiten.Select(s => (JsonNode)new JsonObject { ["f"] = s.Datei, ["p"] = s.Seite, ["r"] = s.Dreh })]);
    static int? Zahl(JsonNode? n) => n is JsonValue v ? v.TryGetValue<int>(out var i) ? i : v.TryGetValue<double>(out var d) && d is > -1e6 and < 1e6 ? (int)d : null : null;
    /// <summary>Drehung auf Viertel zwischen 0 und 270.</summary>
    public static int Viertel(int grad) => (((int)Math.Round(grad % 360 / 90.0) * 90 % 360) + 360) % 360;

    /// <summary>Stehen alle <paramref name="anzahl"/> Seiten der Datei ungedreht und in der alten Folge? Dann kann direkt mit der Originaldatei gearbeitet werden.</summary>
    public static bool Unveraendert(IReadOnlyList<RasterSeite> seitenDerDatei, int anzahl)
    {
        if (seitenDerDatei.Count != anzahl) return false;
        for (var i = 0; i < anzahl; i++) if (seitenDerDatei[i].Seite != i || seitenDerDatei[i].Dreh != 0) return false;
        return true;
    }

    /// <summary>Dateiliste umgestellt oder gekürzt: <paramref name="neu"/>[alter Index] = neuer Index oder −1 (entfernt). Gelöschte und gedrehte Seiten bleiben es;
    /// mit <paramref name="gruppieren"/> folgen die Seiten der neuen Reihenfolge der Dateien.</summary>
    public static List<RasterSeite> DateienNeu(IEnumerable<RasterSeite> seiten, IReadOnlyList<int> neu, bool gruppieren)
    {
        var l = seiten.Where(s => s.Datei >= 0 && s.Datei < neu.Count && neu[s.Datei] >= 0).Select(s => s with { Datei = neu[s.Datei] });
        return gruppieren ? [.. l.OrderBy(s => s.Datei)] : [.. l]; // OrderBy ist stabil
    }

    /// <summary>Wo steht nach dem Teilen welche Seite? Je Seite die Nummer des Teils (0-basiert, der erste Treffer), −1 = kommt in keinen Teil. Wirft bei unverständlicher Angabe wie beim Teilen selbst.</summary>
    public static int[] Teile(string bereiche, int anzahl)
    {
        var teil = new int[anzahl]; Array.Fill(teil, -1); var k = 0;
        foreach (var g in Gruppen(bereiche)) { foreach (var p in PdfTools.ParsePages(g, anzahl)) if (teil[p] < 0) teil[p] = k; k++; }
        if (k == 0) throw new ArgumentException("Bitte Bereiche angeben, z. B. „1-3; 4-6; 7-z“.");
        return teil;
    }
    static string[] Gruppen(string s) => s.Split([';', '\n', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Schnitt hinter Seite <paramref name="nach"/> (1-basiert) setzen oder, wenn dort schon einer ist, entfernen. Ergebnis ist wieder eine Angabe wie „1-3; 4-z“.
    /// Angaben, die keine lückenlose Folge sind (z. B. „1,5“), werden durch die neue Aufteilung ersetzt.</summary>
    public static string Schnitt(string bereiche, int anzahl, int nach)
    {
        if (nach < 1 || nach >= anzahl) throw new ArgumentException("Hinter der letzten Seite lässt sich nicht trennen.");
        var enden = new SortedSet<int>();
        try
        {
            var soll = 0; foreach (var g in Gruppen(bereiche)) { var p = PdfTools.ParsePages(g, anzahl); foreach (var i in p) if (i != soll++) throw new ArgumentException("keine Folge"); enden.Add(soll); }
            if (soll != anzahl) enden.Clear();
        }
        catch (Exception e) when (e is ArgumentException or OverflowException) { enden.Clear(); }
        enden.Remove(anzahl); if (!enden.Remove(nach)) enden.Add(nach);
        var von = 1; var t = new List<string>(); foreach (var e in enden) { t.Add(von == e ? $"{e}" : $"{von}-{e}"); von = e + 1; }
        t.Add(von == anzahl ? "z" : $"{von}-z"); return string.Join("; ", t);
    }

    /// <summary>Gewählte Seiten an eine andere Stelle: neue Reihenfolge der alten Indizes und die Stelle der ersten verschobenen Seite. Nach hinten gezogen landen sie hinter dem Ziel, nach vorn davor.</summary>
    public static (List<int> Folge, int Erste) Verschieben(int anzahl, IReadOnlyCollection<int> was, int von, int nach)
    {
        var moving = was.Where(i => i >= 0 && i < anzahl).Distinct().Order().ToList(); var m = moving.ToHashSet();
        var rest = Enumerable.Range(0, anzahl).Where(i => !m.Contains(i)).ToList(); var at = rest.IndexOf(nach); if (at < 0 || moving.Count == 0) return (Enumerable.Range(0, anzahl).ToList(), -1);
        if (nach > von) at++; rest.InsertRange(at, moving); return (rest, at);
    }

    /// <summary>Datei vor dem Lesen prüfen: vorhanden, nicht leer, nicht zu groß.</summary>
    public static long Pruefen(string datei)
    {
        var i = new FileInfo(datei); if (!i.Exists) throw new FileNotFoundException($"„{i.Name}“ gibt es nicht mehr – verschoben oder gelöscht?", datei);
        if (i.Length == 0) throw new InvalidDataException($"„{i.Name}“ ist leer.");
        if (i.Length > MaxDatei) throw new InvalidDataException($"„{i.Name}“ ist größer als {MaxDatei >> 20} MB – so große Dateien liest die PDF-Werkstatt nicht.");
        return i.Length;
    }
}
