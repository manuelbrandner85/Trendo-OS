using System.Text.Json.Nodes;

namespace Trendo.Core.Spiele.Pixel;

/// <summary>Fertig gerechnete Spieldaten: nur ganze Zahlen. Studio, HTML-Datei und Godot-Projekt lesen genau diese Daten –
/// deshalb gelten überall dieselben Regeln. Entfernungen als Festkomma (256 = 1 Bildpunkt), Zeiten in Schritten (60 = 1 Sekunde).</summary>
public sealed class PixelDaten
{
    public const int Breite = 320, Hoehe = 180;
    public string Titel = "", Kennung = "";
    public int Ansicht; // 0 Seite, 1 oben, 2 Weltraum
    public string[] Farben = [];
    public int FText, FSchatten, FHerz;
    public sealed record Bild(int W, int H, int Fps, string[] Px);
    public Bild[] Bilder = [];
    /// <summary>Je Kachel (0 = leer): Bild, Art (0 frei, 1 fest, 2 einweg, 3 gefahr).</summary>
    public int[][] Kacheln = [];
    /// <summary>Bild, Verhalten, Tempo, Leben, fest, feuert, Takt, hx, hy, hw, hh, W, H.</summary>
    public int[][] Arten = [];
    /// <summary>Bild, BildLauf, BildSprung, Tempo, TempoSchräg, Beschleunigung, Sprung, Leben, Schuss, Takt, hx, hy, hw, hh, W, H.</summary>
    public int[] Spieler = [];
    /// <summary>Auslöser, Art, Zahl, Und-Art, Und-Zahl, danach je Folge vier Werte: Code, Zahl, Art, Text.</summary>
    public int[][] Regeln = [];
    /// <summary>Texte als Zeichennummern der Pixelschrift (−1 = neue Zeile).</summary>
    public int[][] Texte = [];
    public sealed record Level(int W, int H, int Himmel, int SX, int SY, int[] Hinten, int[] Boden, int[][] Objekte);
    public Level[] Levels = [];
    /// <summary>Gegenstände, deren Anzahl oben im Bild steht.</summary>
    public int[] Anzeige = [];
    public int TSieg, TAus, TNochmal;

    public JsonObject Json()
    {
        static JsonArray Z(IEnumerable<int> x) => new([.. x.Select(i => (JsonNode)i)]);
        static JsonArray ZZ(IEnumerable<int[]> x) => new([.. x.Select(i => (JsonNode)Z(i))]);
        return new()
        {
            ["v"] = 1, ["titel"] = Titel, ["kennung"] = Kennung, ["ansicht"] = Ansicht, ["farben"] = new JsonArray([.. Farben.Select(f => (JsonNode)f)]),
            ["ft"] = FText, ["fs"] = FSchatten, ["fh"] = FHerz, ["zeichen"] = PixelSpiel.Zeichen, ["schrift"] = ZZ(PixelSchrift.Zeilen),
            ["bilder"] = new JsonArray([.. Bilder.Select(b => (JsonNode)new JsonObject { ["w"] = b.W, ["h"] = b.H, ["fps"] = b.Fps, ["px"] = new JsonArray([.. b.Px.Select(p => (JsonNode)p)]) })]),
            ["kacheln"] = ZZ(Kacheln), ["arten"] = ZZ(Arten), ["spieler"] = Z(Spieler), ["regeln"] = ZZ(Regeln), ["texte"] = ZZ(Texte), ["anzeige"] = Z(Anzeige),
            ["sieg"] = TSieg, ["aus"] = TAus, ["nochmal"] = TNochmal,
            ["level"] = new JsonArray([.. Levels.Select(l => (JsonNode)new JsonObject
                { ["w"] = l.W, ["h"] = l.H, ["himmel"] = l.Himmel, ["sx"] = l.SX, ["sy"] = l.SY, ["hinten"] = Z(l.Hinten), ["boden"] = Z(l.Boden), ["obj"] = ZZ(l.Objekte) })]),
        };
    }
}

/// <summary>Rechnet ein <see cref="PixelSpiel"/> in <see cref="PixelDaten"/> um.</summary>
public static class PixelBau
{
    public const int Schwere = 48;
    static int Pos(List<string> ids, string id) => id == "" ? -1 : ids.IndexOf(id);
    static int Wurzel(int n) { long r = 0; while ((r + 1) * (r + 1) <= n) r++; return (int)r; }

    public static PixelDaten Daten(PixelSpiel s)
    {
        if (s.Problem() is { } p) throw new ArgumentException(p);
        var d = new PixelDaten { Titel = s.Name, Kennung = s.Kennung, Ansicht = s.Ansicht switch { "oben" => 1, "weltraum" => 2, _ => 0 } };
        var n = s.Farben.Count;
        d.Farben = [.. s.Farben, "#fff6e0", "#15110d", "#e0524a"];
        (d.FText, d.FSchatten, d.FHerz) = (n + 1, n + 2, n + 3);
        d.Bilder = [.. s.Bilder.Select(b => new PixelDaten.Bild(b.W, b.H, b.Fps, [.. Enumerable.Range(0, b.Bilder.Count).Select(b.Zusammen)]))];
        List<string> bi = [.. s.Bilder.Select(b => b.Id)], ar = [.. s.Arten.Select(a => a.Id)];
        d.Kacheln = [[-1, 0], .. s.Kacheln.Select(k => new[] { Pos(bi, k.Bild), k.Art switch { "fest" => 1, "einweg" => 2, "gefahr" => 3, _ => 0 } })];
        d.Arten = [.. s.Arten.Select(a =>
        {
            var b = Pos(bi, a.Bild); var k = Kasten(d.Bilder[b], a.Fest ? 0 : 1);
            return new[] { b, PixelSpiel.Verhalten.ToList().FindIndex(v => v.Id == a.Verhalten), a.Tempo * 256 / 60, a.Leben, a.Fest ? 1 : 0, Pos(ar, a.Feuert), a.Takt * 6, k.X, k.Y, k.W, k.H, d.Bilder[b].W, d.Bilder[b].H };
        })];
        var sp = s.Spieler; var sb = Pos(bi, sp.Bild); var sk = Kasten(d.Bilder[sb], 1); if (d.Ansicht == 1 && sk.H > 10) sk = (sk.X, sk.Y + sk.H - 10, sk.W, 10); /* von oben zählen nur die Füße, damit man durch Türen kommt */ var t = sp.Tempo * 256 / 60;
        d.Spieler = [sb, Pos(bi, sp.BildLauf), Pos(bi, sp.BildSprung), t, t * 181 / 256, t / 8 + 4, Wurzel(2 * Schwere * sp.Sprung * 256), sp.Leben, Pos(ar, sp.Schuss), sp.Takt * 6,
            sk.X, sk.Y, sk.W, sk.H, d.Bilder[sb].W, d.Bilder[sb].H];
        var texte = new List<int[]>();
        int Text(string x) { texte.Add(PixelSchrift.Umbruch(x)); return texte.Count - 1; }
        d.Regeln = [.. s.Regeln.Select(r => (int[])[PixelSpiel.Ausloeser.ToList().FindIndex(a => a.Id == r.Wenn), PixelSpiel.Ausloeser.First(a => a.Id == r.Wenn).Mit ? Pos(ar, r.Art) : -1, r.N, Pos(ar, r.UndArt), r.UndN,
            .. r.Dann.SelectMany(x => new[] { PixelSpiel.Taten.ToList().FindIndex(a => a.Id == x.Was), x.Was == "hoch" ? Wurzel(2 * Schwere * x.N * 256) : x.N, Pos(ar, x.Art ?? ""), x.Was == "text" ? Text(x.Text) : -1 })])];
        (d.TSieg, d.TAus, d.TNochmal) = (Text("Geschafft!"), Text("Verloren"), Text("Enter: noch einmal"));
        d.Texte = [.. texte];
        d.Anzeige = [.. s.Regeln.Where(r => r.Dann.Any(x => x.Was == "sammeln") && r.Art != "").Select(r => Pos(ar, r.Art)).Distinct().Where(a => a >= 0 && d.Arten[a][12] <= 16 && s.Regeln.Any(r => Pos(ar, r.UndArt) == a)).Take(3)];
        var kz = s.Kacheln.Select((k, i) => (k.Z[0], i + 1)).ToDictionary(x => x.Item1, x => x.Item2); kz['.'] = 0;
        d.Levels = [.. s.Level.Select(l => new PixelDaten.Level(l.W, l.H, PixelSpiel.Zeichen.IndexOf(l.Himmel[0]), l.StartX, l.StartY, [.. l.Hinten.SelectMany(z => z.Select(c => kz[c]))], [.. l.Boden.SelectMany(z => z.Select(c => kz[c]))],
            [.. l.Objekte.Select(o => new[] { Pos(ar, o.Art), o.X, o.Y })]))];
        return d;
    }

    /// <summary>Trefferfläche: gemalter Bereich über alle Einzelbilder, an den Seiten etwas schmaler.</summary>
    static (int X, int Y, int W, int H) Kasten(PixelDaten.Bild b, int rand)
    {
        int x0 = b.W, y0 = b.H, x1 = -1, y1 = -1;
        foreach (var f in b.Px) for (var i = 0; i < f.Length; i++) if (f[i] != '.') { int x = i % b.W, y = i / b.W; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        if (x1 < 0) return (0, 0, b.W, b.H);
        if (x1 - x0 > 7) { x0 += rand * 2; x1 -= rand * 2; }
        if (y1 - y0 > 7) y0 += rand;
        return (x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }
}

/// <summary>Eigene Pixelschrift, 5 × 7 Punkte, nur Großbuchstaben – überall gleich, weil sie in den Spieldaten steckt.</summary>
public static class PixelSchrift
{
    public const string Vorrat = " 0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZÄÖÜß.,!?:;-+'\"()/%♥×";
    static readonly string[] Muster =
    [
        "..... ..... ..... ..... ..... ..... .....", ".###. #...# #..## #.#.# ##..# #...# .###.", "..#.. .##.. ..#.. ..#.. ..#.. ..#.. .###.", ".###. #...# ....# ...#. ..#.. .#... #####",
        "####. ....# ....# .###. ....# ....# ####.", "...#. ..##. .#.#. #..#. ##### ...#. ...#.", "##### #.... ####. ....# ....# #...# .###.", "..##. .#... #.... ####. #...# #...# .###.",
        "##### ....# ...#. ..#.. .#... .#... .#...", ".###. #...# #...# .###. #...# #...# .###.", ".###. #...# #...# .#### ....# ...#. .##..",
        ".###. #...# #...# ##### #...# #...# #...#", "####. #...# #...# ####. #...# #...# ####.", ".###. #...# #.... #.... #.... #...# .###.", "####. #...# #...# #...# #...# #...# ####.",
        "##### #.... #.... ####. #.... #.... #####", "##### #.... #.... ####. #.... #.... #....", ".###. #...# #.... #.### #...# #...# .####", "#...# #...# #...# ##### #...# #...# #...#",
        ".###. ..#.. ..#.. ..#.. ..#.. ..#.. .###.", "..### ...#. ...#. ...#. ...#. #..#. .##..", "#...# #..#. #.#.. ##... #.#.. #..#. #...#", "#.... #.... #.... #.... #.... #.... #####",
        "#...# ##.## #.#.# #.#.# #...# #...# #...#", "#...# ##..# #.#.# #..## #...# #...# #...#", ".###. #...# #...# #...# #...# #...# .###.", "####. #...# #...# ####. #.... #.... #....",
        ".###. #...# #...# #...# #.#.# #..#. .##.#", "####. #...# #...# ####. #.#.. #..#. #...#", ".#### #.... #.... .###. ....# ....# ####.", "##### ..#.. ..#.. ..#.. ..#.. ..#.. ..#..",
        "#...# #...# #...# #...# #...# #...# .###.", "#...# #...# #...# #...# #...# .#.#. ..#..", "#...# #...# #...# #.#.# #.#.# #.#.# .#.#.", "#...# #...# .#.#. ..#.. .#.#. #...# #...#",
        "#...# #...# .#.#. ..#.. ..#.. ..#.. ..#..", "##### ....# ...#. ..#.. .#... #.... #####",
        "#...# ..... .###. #...# ##### #...# #...#", "#...# ..... .###. #...# #...# #...# .###.", "#...# ..... #...# #...# #...# #...# .###.", ".##.. #..#. #..#. #.##. #...# #...# #.##.",
        "..... ..... ..... ..... ..... .##.. .##..", "..... ..... ..... ..... .##.. ..#.. .#...", "..#.. ..#.. ..#.. ..#.. ..#.. ..... ..#..", ".###. #...# ....# ...#. ..#.. ..... ..#..",
        "..... .##.. ..... ..... ..... .##.. .....", "..... .##.. ..... ..... ..... .##.. .#...", "..... ..... ..... ##### ..... ..... .....", "..... ..#.. ..#.. ##### ..#.. ..#.. .....",
        "..#.. ..#.. .#... ..... ..... ..... .....", ".#.#. .#.#. ..... ..... ..... ..... .....", "...#. ..#.. .#... .#... .#... ..#.. ...#.", ".#... ..#.. ...#. ...#. ...#. ..#.. .#...",
        "..... ....# ...#. ..#.. .#... #.... .....", "##..# ##..# ...#. ..#.. .#... #..## #..##", ".#.#. ##### ##### ##### .###. ..#.. .....", "..... #...# .#.#. ..#.. .#.#. #...# .....",
    ];
    /// <summary>Je Zeichen sieben Zeilen zu fünf Bit (links = höchstes Bit).</summary>
    public static readonly int[][] Zeilen = [.. Muster.Select(m => m.Split(' ').Select(z => z.Aggregate(0, (a, c) => a * 2 + (c == '#' ? 1 : 0))).ToArray())];
    public const int Herz = 55, Mal = 56;

    static int Nr(char c) => Vorrat.IndexOf(c == 'ß' ? 'ß' : char.ToUpperInvariant(c)) is var i and >= 0 ? i : c is '–' or '—' ? Vorrat.IndexOf('-') : c is '„' or '“' or '”' ? Vorrat.IndexOf('"') : c == '’' ? Vorrat.IndexOf('\'') : Vorrat.IndexOf('?');
    /// <summary>Text in Zeichennummern mit Umbruch nach höchstens 48 Zeichen.</summary>
    public static int[] Umbruch(string text)
    {
        var o = new List<int>(); var breite = 0;
        foreach (var w0 in text.Split([' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries))
        {
            var w = w0.Length > 48 ? w0[..48] : w0;
            if (breite > 0 && breite + 1 + w.Length > 48) { o.Add(-1); breite = 0; }
            if (breite > 0) { o.Add(0); breite++; }
            foreach (var c in w) o.Add(Nr(c));
            breite += w.Length;
        }
        return [.. o];
    }
}
