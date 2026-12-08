using System.Text.RegularExpressions;

namespace Trendo.Core.Entwickeln.Geraete;

/// <summary>T-0825b: Bauschritte für die Studios „Android-Apps“ und „TV- &amp; Uhr-Apps“. Was ein neues Teil braucht (Wert, Liste), entsteht gleich mit.</summary>
public static class AppBau
{
    /// <summary>Teile, die zum Gerät passen. Fotos auf der Uhr und Diashows außerhalb des Fernsehers bleiben weg.</summary>
    public static IEnumerable<(string Id, string Name, string Ziel)> TeilArten(string geraet) => AppPlan.TeilArten.Where(a => (a.Id != "diashow" || geraet == "tv") && (a.Id != "bild" || geraet != "uhr"));

    /// <summary>Fügt hinter „nach“ (oder am Ende) ein Teil ein und gibt seine Kennung zurück.</summary>
    public static string TeilDazu(AppPlan p, string seite, string art, string? nach = null)
    {
        var s = p.SeiteOf(seite) ?? throw new InvalidOperationException("Die Seite gibt es nicht.");
        var a = AppPlan.TeilArten.FirstOrDefault(x => x.Id == art); if (a.Id is null) throw new ArgumentException("Dieses Teil gibt es nicht.");
        if (art is "bild" or "diashow" && p.Bilder.Count == 0) throw new InvalidOperationException("Es gibt noch kein Bild. Lies zuerst eins ein.");
        var t = new AppTeil
        {
            Id = p.Neu("t"), Art = art, Zahl = art == "diashow" ? 10 : art == "fortschritt" ? 100 : 0, Ziel = a.Ziel == "" ? "" : p.Ziele(a.Ziel).Select(z => z.Id).FirstOrDefault() ?? "",
            Text = art switch { "titel" => "Überschrift", "text" => "Text", "gross" => "{uhrzeit}", "knopf" => "Knopf", "eingabe" => "Eingabe", "zahlfeld" => "Zahl", "schalter" => "Schalter", "liste" => "Noch nichts da", "fortschritt" => "Fortschritt", "bild" => "Bild", _ => "" },
        };
        if (art is "eingabe" or "zahlfeld" or "schalter" || t.Ziel == "" && a.Ziel != "") t.Ziel = a.Ziel == "liste" ? ListeDazu(p) : WertDazu(p, a.Ziel, a.Ziel == "text" ? "eingabe" : a.Ziel == "janein" ? "schalter" : "zahl");
        var i = s.Teile.FindIndex(x => x.Id == nach); s.Teile.Insert(i < 0 ? s.Teile.Count : i + 1, t); return t.Id;
    }
    public static string WertDazu(AppPlan p, string art, string name) { var id = p.DatenId(name, "wert"); p.Werte.Add(new() { Id = id, Art = art, Start = art == "zahl" ? "0" : art == "janein" ? "nein" : "" }); return id; }
    public static string ListeDazu(AppPlan p, string name = "liste") { var id = p.DatenId(name, "liste"); p.Listen.Add(new() { Id = id, Felder = ["Name"] }); return id; }

    /// <summary>Legt ein Teil einige Stellen höher oder tiefer.</summary>
    public static void TeilRuecken(AppPlan p, string id, int weite)
    {
        var s = p.Seiten.FirstOrDefault(x => x.Teile.Any(t => t.Id == id)) ?? throw new InvalidOperationException("Wähl zuerst ein Teil.");
        var i = s.Teile.FindIndex(t => t.Id == id); var t = s.Teile[i]; s.Teile.RemoveAt(i); s.Teile.Insert(Math.Clamp(i + weite, 0, s.Teile.Count), t);
    }

    static readonly Regex Namen = AppLauf.Platz;
    static string Ersetze(string text, string alt, string neu) => Namen.Replace(text, m => { var k = m.Groups[1].Value; return k == alt ? "{" + neu + "}" : k.StartsWith(alt + ".", StringComparison.Ordinal) ? "{" + neu + k[alt.Length..] + "}" : m.Value; });
    /// <summary>Benennt einen Wert oder eine Liste um, überall: in Teilen, Regeln und Texten mit {klammern}.</summary>
    public static string Umbenennen(AppPlan p, string alt, string name)
    {
        static bool Daten(string art) => art is "wert" or "zahl" or "text" or "janein" or "liste";
        var id = AppPlan.AlsId(name, p.Werte.Select(w => w.Id).Concat(p.Listen.Select(l => l.Id)).Where(x => x != alt), "wert"); if (id == alt) return alt;
        if (p.WertOf(alt) is { } w) w.Id = id; else if (p.ListeOf(alt) is { } l) l.Id = id; else throw new InvalidOperationException("Diesen Wert gibt es nicht.");
        foreach (var t in p.Seiten.SelectMany(s => s.Teile)) { if (t.Ziel == alt && Daten(AppPlan.TeilArten.First(a => a.Id == t.Art).Ziel)) t.Ziel = id; t.Text = Ersetze(t.Text, alt, id); }
        foreach (var r in p.Regeln)
        {
            if (r.Wenn == "aendert" && r.Ziel == alt) r.Ziel = id;
            if (r.FallsWert == alt) r.FallsWert = id; else if (r.FallsWert.StartsWith(alt + ".", StringComparison.Ordinal)) r.FallsWert = id + r.FallsWert[alt.Length..];
            r.FallsZu = Ersetze(r.FallsZu, alt, id);
            foreach (var t in r.Dann) { if (t.Ziel == alt && Daten(AppPlan.Taten.First(a => a.Id == t.Was).Ziel)) t.Ziel = id; t.Text = Ersetze(t.Text, alt, id); }
        }
        return id;
    }
    /// <summary>Wo ein Wert, eine Liste oder ein Bild noch gebraucht wird.</summary>
    public static List<string> Gebraucht(AppPlan p, string id)
    {
        bool In(string text) => Namen.Matches(text).Any(m => m.Groups[1].Value is var k && (k == id || k.StartsWith(id + ".", StringComparison.Ordinal)));
        var r = new List<string>(); var bild = p.BildOf(id) is not null;
        foreach (var s in p.Seiten) foreach (var t in s.Teile) if (bild ? t.Art == "bild" && t.Ziel == id : t.Art != "bild" && t.Ziel == id || In(t.Text)) r.Add($"„{t.Kurz}“ auf „{s.Name}“");
        if (bild) { if (p.Bilder.Count == 1) r.AddRange(p.Seiten.Where(s => s.Teile.Any(t => t.Art == "diashow")).Select(s => $"Diashow auf „{s.Name}“")); return r; }
        for (var i = 0; i < p.Regeln.Count; i++)
        {
            var q = p.Regeln[i];
            if (q.Wenn == "aendert" && q.Ziel == id || q.FallsWert == id || q.FallsWert.StartsWith(id + ".", StringComparison.Ordinal) || In(q.FallsZu) || q.Dann.Any(t => t.Was != "seite" && t.Ziel == id || In(t.Text))) r.Add($"Regel {i + 1}");
        }
        return r;
    }
    public static void DatenWeg(AppPlan p, string id)
    {
        if (Gebraucht(p, id) is { Count: > 0 } g) throw new InvalidOperationException($"„{p.BildOf(id)?.Name ?? id}“ wird noch gebraucht: {string.Join(", ", g.Take(3))}{(g.Count > 3 ? " und mehr" : "")}. Ändere das zuerst.");
        if (p.Werte.RemoveAll(w => w.Id == id) + p.Listen.RemoveAll(l => l.Id == id) + p.Bilder.RemoveAll(b => b.Id == id) == 0) throw new InvalidOperationException("Wähl zuerst links einen Eintrag.");
    }

    /// <summary>Anfangszeilen einer Liste als Text: eine Zeile je Eintrag, Spalten mit senkrechtem Strich getrennt.</summary>
    public static string ZeilenText(AppListe l) => string.Join("\n", l.Start.Select(z => string.Join(" | ", z.Select(f => f.Replace("\n", " ")))));
    public static List<List<string>> ZeilenAus(AppListe l, string text) => [.. text.ReplaceLineEndings("\n").Split('\n').Where(z => z.Trim().Length > 0).Select(z => { var t = z.Split('|'); return Enumerable.Range(0, l.Felder.Count).Select(i => i < t.Length ? t[i].Trim() : "").ToList(); })];
    public static void SpaltenSetzen(AppListe l, string text)
    {
        var f = text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList(); if (f.Count is 0 or > 4) throw new ArgumentException("Eine Liste braucht 1 bis 4 Spalten, getrennt mit Komma.");
        l.Start = [.. l.Start.Select(z => Enumerable.Range(0, f.Count).Select(i => i < z.Count ? z[i] : "").ToList())]; l.Felder = f;
    }

    /// <summary>Für die KI: ein Knopf mit genau einer Folge. Kennungen und sichtbare Namen gehen beide.</summary>
    public static string KnopfDazu(AppPlan p, string text, string tat, string ziel, string wert, string seite)
    {
        static bool Gleich(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
        if (Gleich(tat, "liste_loeschen") || Gleich(tat, "liste_löschen")) tat = "liste_leeren"; // so nennt es die lokale KI gern
        var t = AppPlan.Taten.FirstOrDefault(x => Gleich(x.Id, tat) || Gleich(x.Name, tat)); if (t.Id is null) throw new ArgumentException($"Die Folge „{tat}“ gibt es nicht. Möglich sind: {string.Join(", ", AppPlan.Taten.Select(x => x.Id))}.");
        if (t.Id is "zeile_haken" or "zeile_weg" or "zeile_aendern") throw new ArgumentException("Diese Folge braucht eine gewählte Zeile. Leg die Regel selbst unter „Verhalten“ an.");
        var s = seite.Trim() == "" ? p.Seiten[0] : p.Seiten.FirstOrDefault(x => Gleich(x.Id, seite) || Gleich(x.Name, seite)) ?? throw new ArgumentException($"Die Seite „{seite}“ gibt es nicht."); var z = "";
        if (t.Ziel != "")
        {
            var l = p.Ziele(t.Ziel).ToList();
            z = l.FirstOrDefault(x => Gleich(x.Id, ziel) || Gleich(x.Name, ziel)).Id ?? throw new ArgumentException(l.Count == 0 ? $"Für „{t.Name}“ fehlt noch etwas Passendes unter „Daten“." : $"Das Ziel „{ziel}“ passt nicht. Möglich sind: {string.Join(", ", l.Select(x => x.Id))}.");
        }
        if (text.Trim() == "") throw new ArgumentException("Der Knopf braucht eine Beschriftung.");
        var k = new AppTeil { Id = p.Neu("t"), Art = "knopf", Text = text.Trim() }; s.Teile.Add(k);
        var r = new AppRegel { Id = p.Neu("r"), Wenn = "tippen", Ziel = k.Id, Dann = [new() { Was = t.Id, Ziel = z, Text = t.Text ? wert.Trim() : "" }] }; p.Regeln.Add(r);
        return p.RegelText(r);
    }
    /// <summary>Nach einer Änderung der lokalen KI: nur ein Knopf am Ende einer Seite und seine Regel dürfen dazugekommen sein.</summary>
    public static bool NurEinKnopf(AppPlan a, AppPlan b)
    {
        b = b.Kopie();
        if (b.Regeln.Count == a.Regeln.Count + 1)
        {
            var r = b.Regeln[^1]; var s = b.Seiten.FirstOrDefault(x => x.Teile.LastOrDefault() is { Art: "knopf" } t && t.Id == r.Ziel);
            if (s is null || r.Wenn != "tippen" || r.Dann.Count != 1 || a.TeilOf(r.Ziel) is not null) return false;
            b.Regeln.RemoveAt(b.Regeln.Count - 1); s.Teile.RemoveAt(s.Teile.Count - 1);
        }
        return a.Json().ToJsonString() == b.Json().ToJsonString();
    }
}
