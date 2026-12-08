using System.Globalization;
using Trendo.Core.Kreativ;

namespace Trendo.Core.Entwickeln.Geraete;

/// <summary>T-0825b: Farben einer App, hell und dunkel. Aus der einen gewählten Farbe werden Töne, auf denen Schrift mit mindestens 4,5 zu 1 lesbar bleibt.</summary>
public sealed record AppFarben(string Grund, string Flaeche, string Text, string Leise, string Rand, string Akzent, string AufAkzent)
{
    public static AppFarben Fuer(AppPlan p, bool dunkel)
    {
        dunkel |= p.Geraet != "handy"; var grund = p.Geraet == "uhr" ? "#000000" : dunkel ? "#141312" : "#fbfaf7"; var flaeche = dunkel ? "#262320" : "#ffffff"; var a = p.Farbe;
        for (var i = 0; i < 40 && Math.Min(Kontrast(a, grund), Kontrast(a, flaeche)) < 4.5; i++) a = Misch(a, dunkel ? "#ffffff" : "#000000", 0.06);
        return new(grund, flaeche, dunkel ? "#f3f0ea" : "#1c1b19", dunkel ? "#bdb7ab" : "#5b5750", dunkel ? "#8f887c" : "#837d72", a, Kontrast(a, "#ffffff") >= Kontrast(a, "#141312") ? "#ffffff" : "#141312");
    }
    static int Teil(string hex, int i) => int.Parse(hex.AsSpan(1 + 2 * i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    static string Misch(string a, string b, double n) => "#" + string.Concat(Enumerable.Range(0, 3).Select(i => ((int)Math.Round(Teil(a, i) + (Teil(b, i) - Teil(a, i)) * n, Teil(b, i) > 0 ? MidpointRounding.ToPositiveInfinity : MidpointRounding.ToZero)).ToString("x2", CultureInfo.InvariantCulture)));
    static double Hell(string hex) { double L(int i) { var c = Teil(hex, i) / 255.0; return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); } return 0.2126 * L(0) + 0.7152 * L(1) + 0.0722 * L(2); }
    public static double Kontrast(string a, string b) { var x = Hell(a); var y = Hell(b); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05); }
}

/// <summary>T-0825b: App-Symbole als Vielecke auf einem Feld von 24 mal 24. Eine Quelle für Android (pathData), Web (PNG) und die Vorschau.</summary>
public static class AppSymbole
{
    static double[] Kreis(double x, double y, double r, bool innen = false) => [.. Enumerable.Range(0, 36).SelectMany(i => { var w = (innen ? -1 : 1) * i * Math.PI / 18; return new[] { Math.Round(x + r * Math.Cos(w), 2), Math.Round(y + r * Math.Sin(w), 2) }; })];
    static double[] Eck(double x, double y, double w, double h) => [x, y, x + w, y, x + w, y + h, x, y + h];
    static double[] Stern() => [.. Enumerable.Range(0, 10).SelectMany(i => { var w = -Math.PI / 2 + i * Math.PI / 5; var r = i % 2 == 0 ? 10 : 4.2; return new[] { Math.Round(12 + r * Math.Cos(w), 2), Math.Round(12.6 + r * Math.Sin(w), 2) }; })];
    static double[] Herz() => [.. Enumerable.Range(0, 48).SelectMany(i => { var t = i * Math.PI / 24; return new[] { Math.Round(12 + 0.58 * 16 * Math.Pow(Math.Sin(t), 3), 2), Math.Round(11.4 - 0.58 * (13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t)), 2) }; })];
    /// <summary>Flächen eines Symbols. Überschneiden sich zwei, bleibt die gemeinsame Fläche frei.</summary>
    public static readonly (string Id, string Name, double[][] Flaechen)[] Alle =
    [
        ("haken", "Haken", [[3.5, 12.6, 6, 10.1, 10, 14.1, 18.4, 5.6, 20.9, 8.1, 10, 19]]),
        ("liste", "Liste", [Eck(4, 5, 3, 3), Eck(9, 5, 11, 3), Eck(4, 10.5, 3, 3), Eck(9, 10.5, 11, 3), Eck(4, 16, 3, 3), Eck(9, 16, 11, 3)]),
        ("plus", "Plus", [[10.2, 4, 13.8, 4, 13.8, 10.2, 20, 10.2, 20, 13.8, 13.8, 13.8, 13.8, 20, 10.2, 20, 10.2, 13.8, 4, 13.8, 4, 10.2, 10.2, 10.2]]),
        ("uhr", "Uhr", [Kreis(12, 12, 9.5), Kreis(12, 12, 7.2, true), [10.9, 6.5, 13.1, 6.5, 13.1, 11.5, 16.4, 14.6, 14.9, 16.2, 10.9, 12.4]]),
        ("stern", "Stern", [Stern()]), ("herz", "Herz", [Herz()]),
        ("bild", "Bild", [Eck(3, 5, 18, 14), [5, 7, 19, 7, 19, 14.5, 15.5, 11, 12.2, 14.6, 9.5, 12.2, 5, 16.6]]),
        ("abspielen", "Abspielen", [Kreis(12, 12, 9.5), [9.6, 7.4, 17, 12, 9.6, 16.6]]),
    ];
    public static string Pfad(string id) { var z = CultureInfo.InvariantCulture; return string.Concat(Alle.First(s => s.Id == id).Flaechen.Select(f => "M" + string.Join("L", Enumerable.Range(0, f.Length / 2).Select(i => f[2 * i].ToString(z) + "," + f[2 * i + 1].ToString(z))) + "Z")); }
    static bool Drin(double[] f, double x, double y) { var d = false; for (int i = 0, j = f.Length - 2; i < f.Length; j = i, i += 2) if (f[i + 1] > y != f[j + 1] > y && x < (f[j] - f[i]) * (y - f[i + 1]) / (f[j + 1] - f[i + 1]) + f[i]) d = !d; return d; }

    /// <summary>PNG in fester Größe: weißes oder dunkles Zeichen auf der App-Farbe. „anteil“ ist die Breite des Zeichens zur Breite des Bildes (bei „maskable“ höchstens 0,55).</summary>
    public static byte[] Png(AppPlan p, int w, int h, double anteil)
    {
        var m = new Pixmap(w, h); var a = p.Farbe; var vorn = AppFarben.Kontrast(a, "#ffffff") >= 3 ? "#ffffff" : "#141312"; int T(string x, int i) => int.Parse(x.AsSpan(1 + 2 * i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var fl = Alle.First(s => s.Id == p.Symbol).Flaechen; var g = Math.Min(w, h) * anteil / 24; var ox = w / 2.0 - 12 * g; var oy = h / 2.0 - 12 * g;
        for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
        {
            var n = 0; if (Math.Abs(x - w / 2.0) < 12 * g + 1 && Math.Abs(y - h / 2.0) < 12 * g + 1) for (var k = 0; k < 16; k++) { var px = (x + (k % 4 + 0.5) / 4 - ox) / g; var py = (y + (k / 4 + 0.5) / 4 - oy) / g; var d = false; foreach (var f in fl) d ^= Drin(f, px, py); if (d) n++; }
            var i = (y * w + x) * 4; for (var c = 0; c < 3; c++) m.Px[i + c] = (byte)((T(a, c) * (16 - n) + T(vorn, c) * n) / 16); m.Px[i + 3] = 255;
        }
        return PngCodec.Encode(m, false);
    }
}

/// <summary>T-0825b: Wege mit dem Steuerkreuz. Dieselbe Regel steht in web.js und MainActivity.kt: links und rechts in der Zeile, hoch und runter zur nächsten Zeile an dieselbe Stelle.</summary>
public static class AppFokus
{
    public static bool Waehlbar(string art) => art is "knopf" or "eingabe" or "zahlfeld" or "schalter" or "liste" or "diashow";
    /// <summary>Zeilen einer Seite mit den wählbaren Teilen. Listenzeilen heißen „teil#0“, „teil#1“ …</summary>
    public static List<List<string>> Zeilen(AppSeite s, Func<string, int> anzahl)
    {
        var r = new List<List<string>>();
        foreach (var z in Reihen(s)) { if (z[0].Art == "liste") { for (var i = 0; i < anzahl(z[0].Ziel); i++) r.Add([$"{z[0].Id}#{i}"]); continue; } var l = z.Where(t => Waehlbar(t.Art)).Select(t => t.Id).ToList(); if (l.Count > 0) r.Add(l); }
        return r;
    }
    /// <summary>Teile nebeneinander ergeben eine Reihe. Listen und Bilder stehen immer allein.</summary>
    public static List<List<AppTeil>> Reihen(AppSeite s)
    {
        var r = new List<List<AppTeil>>(); static bool Allein(AppTeil t) => t.Art is "liste" or "bild" or "diashow" or "titel";
        foreach (var t in s.Teile) if (t.Neben && r.Count > 0 && !Allein(t) && !Allein(r[^1][0])) r[^1].Add(t); else r.Add([t]); return r;
    }
    public static (int Z, int S) Nachbar(List<List<string>> r, int z, int s, string richtung) => richtung switch
    {
        "links" => (z, Math.Max(0, s - 1)), "rechts" => (z, Math.Min(r[z].Count - 1, s + 1)), "hoch" => z == 0 ? (z, s) : (z - 1, Math.Min(s, r[z - 1].Count - 1)), _ => z == r.Count - 1 ? (z, s) : (z + 1, Math.Min(s, r[z + 1].Count - 1)),
    };
    /// <summary>Was vom ersten Teil aus mit dem Steuerkreuz nicht erreichbar ist.</summary>
    public static List<string> Unerreichbar(List<List<string>> r)
    {
        if (r.Count == 0) return []; var da = new HashSet<(int, int)> { (0, 0) }; var offen = new Queue<(int Z, int S)>(); offen.Enqueue((0, 0));
        while (offen.TryDequeue(out var p)) foreach (var d in new[] { "links", "rechts", "hoch", "runter" }) { var n = Nachbar(r, p.Z, p.S, d); if (da.Add(n)) offen.Enqueue(n); }
        return [.. r.SelectMany((z, i) => z.Where((_, j) => !da.Contains((i, j))))];
    }
    /// <summary>Wie viele Schritte jede Seite von der ersten entfernt ist. Nur Regeln, die wirklich ausgelöst werden können, zählen.</summary>
    public static Dictionary<string, int> Wege(AppPlan p)
    {
        var w = new Dictionary<string, int> { [p.Seiten[0].Id] = 0 }; var heim = p.Seiten.SelectMany(s => s.Teile.Select(t => (t.Id, s.Id))).ToDictionary(x => x.Item1, x => x.Item2);
        for (var neu = true; neu;)
        {
            neu = false;
            foreach (var r in p.Regeln)
            {
                int? von = r.Wenn switch { "tippen" or "zeile" => heim.TryGetValue(r.Ziel, out var s) && w.TryGetValue(s, out var n) ? n : null, "seite" => w.TryGetValue(r.Ziel, out var m) ? m : null, _ => 0 }; if (von is null) continue;
                foreach (var t in r.Dann.Where(t => t.Was == "seite")) if (!w.TryGetValue(t.Ziel, out var alt) || alt > von + 1) { w[t.Ziel] = von.Value + 1; neu = true; }
            }
        }
        return w;
    }
    public static ICollection<string> ErreichbareSeiten(AppPlan p) => Wege(p).Keys;

    /// <summary>Hinweise für Fernseher und Uhr.</summary>
    public static IEnumerable<string> Pruefe(AppPlan p)
    {
        var tv = p.Geraet == "tv"; var wege = Wege(p);
        foreach (var s in p.Seiten)
        {
            if (Unerreichbar(Zeilen(s, l => p.ListeOf(l)?.Start.Count ?? 0)) is { Count: > 0 } u) yield return $"Auf „{s.Name}“ kommt das Steuerkreuz nicht überall hin: {string.Join(", ", u)}.";
            if (Reihen(s).Any(r => r.Count > (tv ? 5 : 2))) yield return tv ? $"Auf „{s.Name}“ stehen mehr als fünf Teile nebeneinander. Das wird aus drei Metern unlesbar." : $"Auf „{s.Name}“ stehen mehr als zwei Teile nebeneinander. Die Tippziele werden zu klein.";
            if (s.Teile.FirstOrDefault(t => t.Art is "eingabe" or "zahlfeld") is { } e) yield return tv ? $"„{e.Kurz}“ muss man mit der Fernbedienung tippen. Knöpfe sind bequemer." : $"„{e.Kurz}“ muss man auf der Uhr tippen. Knöpfe sind bequemer.";
            if (s.Teile.Any(t => t.Text.Length > (tv ? 220 : 90))) yield return $"Auf „{s.Name}“ ist ein Text zu lang für {(tv ? "einen Fernseher" : "eine Uhr")}.";
            if (tv) continue;
            if (s.Teile.Count > 8) yield return $"„{s.Name}“ hat {s.Teile.Count} Teile. Auf der Uhr sind höchstens acht gut."; if (s.Teile.FirstOrDefault(t => t.Art == "knopf" && t.Text.Length > (t.Neben ? 9 : 18)) is { } k) yield return $"Der Knopf „{k.Kurz}“ ist zu lang für die Uhr.";
            if (wege.GetValueOrDefault(s.Id) > 2) yield return $"„{s.Name}“ ist mehr als zwei Schritte entfernt. Auf der Uhr sind kurze Wege besser."; if (s.Wach) yield return $"„{s.Name}“ hält den Bildschirm an. Das kostet Akku.";
        }
    }
}
