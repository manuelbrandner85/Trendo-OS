namespace Trendo.Core.Spiele.Pixel;

/// <summary>Drei fertige Spiele zum Umbauen. Alle Figuren, Kacheln und Karten sind für Trendo selbst gezeichnet oder hier im Code erzeugt – keine fremden Grafiken.</summary>
public static partial class PixelVorlagen
{
    public static readonly (string Id, string Name, string Hinweis)[] Alle =
    [
        ("huepfen", "Jump ’n’ Run", "Laufen, springen, Münzen sammeln, bis zur Fahne."),
        ("abenteuer", "Abenteuer von oben", "Schlüssel finden, Tore öffnen, die Truhe erreichen."),
        ("weltraum", "Schießspiel im Weltraum", "Das Schiff fliegt von selbst, am Ende wartet ein Wächter."),
        ("leer", "Leeres Spiel", "Nur eine Figur und etwas Boden."),
    ];
    public static PixelSpiel Neu(string id, string kennung)
    {
        var s = id switch { "abenteuer" => Abenteuer(), "weltraum" => Weltraum(), "leer" => Leer(), _ => Huepfen() };
        s.Kennung = kennung;
        return s.Problem() is { } p ? throw new InvalidOperationException(p) : s;
    }

    public static readonly string[] Palette =
    [
        "#1a1423", "#f7efdc", "#8f8a94", "#5b5566", "#c7c2c4", "#8cc4de", "#4a86b5", "#2c4f7c", "#6fae4e", "#3f7a3d", // 0–9
        "#27512f", "#b7d36b", "#9a6a42", "#6b4429", "#c99a63", "#edc98f", "#e9b93c", "#b57a1f", "#d8483e", "#8f2735", // A–J
        "#f08a4b", "#7d4f9e", "#4c2f6b", "#c98ad6", "#10142a", "#222b4a", "#56c8c0", "#2a7f86", "#f5a3a0", "#3a2a24", // K–T
    ];

    // ---- Zeichenhilfen ----
    static string Px(int w, int h, string zeilen, bool spiegel = false)
    {
        var z = zeilen.Replace("\r", "").Trim('\n').Split('\n').Select(x => x.Trim()).ToList();
        if (z.Count > h) throw new InvalidOperationException($"Vorlage: {z.Count} Zeilen statt {h}: {z[0]}");
        while (z.Count < h) z.Insert(0, "");
        return string.Concat(z.Select(x =>
        {
            if (spiegel) { x = x.PadRight(w / 2, '.'); x += new string([.. x.Reverse()]); }
            return x.Length > w ? throw new InvalidOperationException("Vorlage: Zeile zu lang: " + x) : x.PadRight(w, '.');
        }));
    }
    static string Mal(int w, int h, Func<int, int, char> f) => string.Create(w * h, f, (s, g) => { for (var i = 0; i < s.Length; i++) s[i] = g(i % w, i / w); });
    static int R(int x, int y, int n = 0) { unchecked { var h = (uint)(x * 374761393 + y * 668265263 + n * 974711); h = (h ^ h >> 13) * 1274126177; return (int)((h ^ h >> 16) & 0xff); } }
    static PixelBild B(string id, string name, int w, int h, int fps, params string[] bilder) =>
        new() { Id = id, Name = name, W = w, H = h, Fps = fps, Ebenen = [new() { Name = "Ebene 1" }], Bilder = [.. bilder.Select(b => new List<string> { b })] };
    static string Rund(int w, int h, double r, Func<double, double, int, int, char> farbe) => Mal(w, h, (x, y) =>
    {
        double dx = x - w / 2.0 + 0.5, dy = y - h / 2.0 + 0.5, d = Math.Sqrt(dx * dx + dy * dy) + (R(x / 3, y / 3, w) % 5 - 2) * 0.18;
        return d > r ? '.' : d > r - 1.1 ? '0' : farbe(dx / r, dy / r, x, y);
    });

    sealed class Bauer(PixelSpiel s)
    {
        public void Kachel(string id, string name, string art, params string[] bild)
        {
            s.Bilder.Add(B("k-" + id, name, 16, 16, bild.Length > 1 ? 3 : 0, bild));
            s.Kacheln.Add(new() { Id = id, Name = name, Z = s.NeuesZeichen().ToString(), Bild = "k-" + id, Art = art });
        }
        public PixelArt Art(string id, string name, string verhalten, PixelBild b, int tempo = 30, int leben = 1)
        { b.Id = id; b.Name = name; s.Bilder.Add(b); var a = new PixelArt { Id = id, Name = name, Bild = id, Verhalten = verhalten, Tempo = tempo, Leben = leben }; s.Arten.Add(a); return a; }
        public void Regel(string wenn, string art, params PixelTat[] dann) => s.Regeln.Add(new() { Id = "r" + (s.Regeln.Count + 1), Wenn = wenn, Art = art, Dann = [.. dann] });
        public char Z(string id) => s.Kacheln.First(k => k.Id == id).Z[0];
    }
    static PixelTat T(string was, int n = 1, string art = "", string text = "") => new() { Was = was, N = n, Art = art, Text = text };

    sealed class Karte(Bauer b, int w, int h)
    {
        readonly char[,] _v = Leer(w, h), _h = Leer(w, h);
        readonly List<PixelObjekt> _o = [];
        static char[,] Leer(int w, int h) { var a = new char[h, w]; for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) a[y, x] = '.'; return a; }
        public Karte Boden(string k, int x, int y, int bw = 1, int bh = 1) => Fuelle(_v, k, x, y, bw, bh);
        public Karte Hinten(string k, int x, int y, int bw = 1, int bh = 1) => Fuelle(_h, k, x, y, bw, bh);
        Karte Fuelle(char[,] a, string k, int x, int y, int bw, int bh)
        { var z = k == "" ? '.' : b.Z(k); for (var j = y; j < y + bh; j++) for (var i = x; i < x + bw; i++) if (i >= 0 && i < w && j >= 0 && j < h) a[j, i] = z; return this; }
        public Karte Obj(string art, params (int X, int Y)[] wo) { foreach (var (x, y) in wo) _o.Add(new() { Art = art, X = x, Y = y }); return this; }
        /// <summary>Schmuck vor dem Hintergrund, nur auf leere Felder.</summary>
        public Karte Davor(string k, int x, int y, int bw = 1, int bh = 1) { for (var j = y; j < y + bh; j++) for (var i = x; i < x + bw; i++) if (j >= 0 && Frei(i, j)) Boden(k, i, j); return this; }
        public bool Frei(int x, int y) => _v[y, x] == '.';
        static List<string> Zeilen(char[,] a) => [.. Enumerable.Range(0, a.GetLength(0)).Select(y => new string([.. Enumerable.Range(0, a.GetLength(1)).Select(x => a[y, x])]))];
        public PixelLevel Fertig(string id, string name, string himmel, int sx, int sy) => new() { Id = id, Name = name, Himmel = himmel, StartX = sx, StartY = sy, Hinten = Zeilen(_h), Boden = Zeilen(_v), Objekte = _o };
    }

    // ---- Jump ’n’ Run ----
    static PixelSpiel Huepfen()
    {
        var s = new PixelSpiel { Name = "Münzwald", Ansicht = "seite", Farben = [.. Palette] };
        s.Bilder.AddRange([HeldSteht(), HeldLauf(), HeldSprung()]);
        s.Spieler = new() { Bild = "held", BildLauf = "held-lauf", BildSprung = "held-sprung", Tempo = 90, Sprung = 52, Leben = 3 };
        var b = new Bauer(s);
        char Erde(int x, int y, int n) => R(x / 2, y / 2, n) < 34 ? 'D' : R(x, y, n + 5) < 14 ? 'E' : 'C';
        b.Kachel("gras", "Gras", "fest", Mal(16, 16, (x, y) => y < 2 + R(x, 1) % 2 ? (R(x, 7) < 90 ? 'B' : '8') : y < 4 + R(x / 2, 2) % 3 ? '9' : y == 4 + R(x / 2, 2) % 3 ? 'D' : Erde(x, y, 1)));
        b.Kachel("erde", "Erde", "fest", Mal(16, 16, (x, y) => Erde(x, y, 2)));
        b.Kachel("stein", "Stein", "fest", Mal(16, 16, (x, y) => { int u = (x + y / 8 % 2 * 4) % 8, q = y % 8; return q == 7 || u == 7 ? '3' : q == 0 || u == 0 ? '4' : R(x, y, 3) < 22 ? '3' : '2'; }));
        b.Kachel("brett", "Brett", "einweg", Mal(16, 16, (x, y) => y == 0 ? 'F' : y < 4 ? (x % 8 == 7 ? 'D' : R(x / 3, y, 4) < 60 ? 'C' : 'E') : y == 4 ? 'D' : y < 8 && x is 3 or 12 && y < 8 ? 'D' : '.'));
        b.Kachel("dornen", "Dornen", "gefahr", Mal(16, 16, (x, y) => { int u = x % 8, hoch = 15 - (u < 4 ? u : 7 - u) * 3; return y < hoch - 1 ? '.' : y < hoch + 1 ? '0' : u < 4 ? '4' : '2'; }));
        string Wasser(int n) => Mal(16, 16, (x, y) => y < 2 ? ((x + n * 4) % 16 < 7 && y == 1 ? '1' : y == 1 ? '5' : '.') : y == 2 ? '5' : (x + n * 4 + y * 3) % 16 < 3 && y % 5 == 0 ? '5' : y > 10 ? '7' : '6');
        b.Kachel("wasser", "Wasser", "gefahr", Wasser(0), Wasser(1), Wasser(2), Wasser(3));
        string Wolke(int q) => Mal(16, 16, (x, y) =>
        {
            double X = x + q * 16, d = Math.Min(Math.Min(Math.Pow((X - 9) / 8, 2) + Math.Pow((y - 10.0) / 5, 2), Math.Pow((X - 17) / 9, 2) + Math.Pow((y - 7.5) / 7, 2)), Math.Pow((X - 25) / 6, 2) + Math.Pow((y - 11.0) / 4, 2));
            return d > 1 || y > 13 ? '.' : y > 11 ? '4' : '1';
        });
        b.Kachel("wolke1", "Wolke links", "frei", Wolke(0)); b.Kachel("wolke2", "Wolke rechts", "frei", Wolke(1));
        b.Kachel("busch", "Busch", "frei", Mal(16, 16, (x, y) => { var d = Math.Min(Math.Pow((x - 5.0) / 5, 2) + Math.Pow((y - 12.0) / 5, 2), Math.Pow((x - 10.5) / 5, 2) + Math.Pow((y - 10.5) / 6, 2)); return d > 1 ? '.' : d > 0.78 ? 'A' : R(x, y, 9) < 50 ? 'B' : y > 12 ? '9' : '8'; }));
        b.Kachel("stamm", "Baumstamm", "frei", Mal(16, 16, (x, y) => x is < 5 or > 10 ? '.' : x == 5 ? 'D' : x == 10 ? 'T' : R(x, y / 3, 11) < 70 ? 'D' : 'C'));
        b.Kachel("krone", "Baumkrone", "frei", Mal(16, 16, (x, y) => Laub(x, y)));
        foreach (var (id, name, mx, my) in new[] { ("ol", "oben links", 16, 16), ("or", "oben rechts", -1, 16), ("ul", "unten links", 16, -1), ("ur", "unten rechts", -1, -1) })
            b.Kachel("krone-" + id, "Baumkrone " + name, "frei", Mal(16, 16, (x, y) => { var d = Math.Sqrt(Math.Pow(x - mx, 2) + Math.Pow(y - my, 2)) + R(x / 3, y / 3, 15) % 3 * 0.6; return d > 16.5 ? '.' : d > 15 ? 'A' : Laub(x, y); }));
        b.Kachel("huegel", "Ferner Hügel", "frei", Mal(16, 16, (_, _) => 'U'));
        b.Kachel("huegel-auf", "Hügel steigt", "frei", Mal(16, 16, (x, y) => x + y >= 15 ? 'U' : '.')); b.Kachel("huegel-ab", "Hügel fällt", "frei", Mal(16, 16, (x, y) => y >= x ? 'U' : '.'));
        s.Farben.Add("#7fb4c4"); // U: ferne Hügel, nur wenig dunkler als der Himmel

        b.Art("muenze", "Münze", "steht", B("", "", 16, 16, 8, Muenze(0), Muenze(1), Muenze(2), Muenze(1)));
        b.Art("igel", "Igel", "laeuft", B("", "", 16, 16, 6, Igel(0), Igel(1)), 28);
        b.Art("kaefer", "Käfer", "fliegt", B("", "", 16, 16, 12, Kaefer(0), Kaefer(1)), 36);
        b.Art("feder", "Sprungfeder", "steht", B("", "", 16, 16, 0, Feder));
        b.Art("herz", "Herz", "steht", B("", "", 16, 16, 0, HerzBild));
        b.Art("laterne", "Laterne", "steht", B("", "", 16, 32, 4, Laterne(false), Laterne(true)));
        b.Art("fahne", "Zielfahne", "steht", B("", "", 16, 32, 6, Fahne(0), Fahne(1), Fahne(2)));

        b.Regel("start", "", T("text", text: "Pfeiltasten: laufen. Leertaste: springen."));
        b.Regel("beruehrt", "muenze", T("sammeln"), T("punkte", 10));
        b.Regel("beruehrt", "igel", T("treffer"));
        b.Regel("springt", "igel", T("schaden"), T("punkte", 50), T("hoch", 28));
        b.Regel("beruehrt", "kaefer", T("treffer"));
        b.Regel("springt", "kaefer", T("schaden"), T("punkte", 80), T("hoch", 40));
        b.Regel("beruehrt", "feder", T("hoch", 96)); b.Regel("springt", "feder", T("hoch", 96));
        b.Regel("beruehrt", "herz", T("weg"), T("leben", 1));
        b.Regel("beruehrt", "laterne", T("speichern"), T("text", text: "Hier geht es nach einem Sturz weiter."));
        b.Regel("beruehrt", "fahne", T("punkte", 100), T("weiter"));

        void Landschaft(Karte k, int w, int boden, int n)
        {
            for (var x = 0; x < w; x++) {
                int H(int i) => Math.Max(0, (int)(2.5 + 1.6 * Math.Sin(i * 0.31 + n) + 1.1 * Math.Sin(i * 0.17 + n * 2)));
                var h = H(x); k.Hinten("huegel", x, boden - h, 1, h + 3);
                if (H(x + 1) > h) k.Hinten("huegel-auf", x, boden - h - 1); else if (H(x - 1) > h) k.Hinten("huegel-ab", x, boden - h - 1);
            }
            for (var x = 4 + n; x < w - 3; x += 9 + R(x, n) % 5) { var y = 1 + R(x, n, 2) % 3; k.Hinten("wolke1", x, y).Hinten("wolke2", x + 1, y); }
            for (var x = 6; x < w - 6; x += 7 + R(x, n, 3) % 6)
                if (!k.Frei(x, boden) && !k.Frei(x + 1, boden) && k.Frei(x, boden - 1))
                { if (R(x, n, 4) < 120 || !Enumerable.Range(1, 6).All(i => k.Frei(x, boden - i))) k.Davor("busch", x, boden - 1); else k.Davor("stamm", x, boden - 3, 1, 3).Davor("krone-ol", x - 1, boden - 6).Davor("krone-or", x + 1, boden - 6).Davor("krone-ul", x - 1, boden - 4).Davor("krone-ur", x + 1, boden - 4).Davor("krone", x - 1, boden - 5, 3).Davor("krone", x, boden - 6, 1, 3); }
        }
        {
            const int w = 96, g = 11; var k = new Karte(b, w, 14);
            void Grund(int x, int n, int y = g) => k.Boden("gras", x, y, n).Boden("erde", x, y + 1, n, 14 - y);
            Grund(0, 18); Grund(20, 14); Grund(37, 12); Grund(52, 18); Grund(73, 23);
            k.Boden("wasser", 18, 13, 2).Boden("wasser", 34, 13, 3).Boden("brett", 11, 8, 4).Boden("brett", 24, 8, 4).Boden("brett", 29, 5, 4).Boden("stein", 42, 10).Boden("stein", 43, 9, 1, 2).Boden("brett", 49, 9, 3)
             .Boden("dornen", 60, 10, 2).Boden("brett", 58, 7, 5).Boden("stein", 80, 10).Boden("stein", 81, 9, 1, 2).Boden("stein", 82, 8, 1, 3);
            k.Obj("muenze", (6, 10), (7, 10), (8, 10), (12, 7), (13, 7), (25, 7), (26, 7), (30, 4), (31, 4), (35, 8), (40, 10), (50, 8), (59, 6), (60, 6), (61, 6), (71, 8), (78, 10), (84, 10), (85, 10))
             .Obj("igel", (27, 10), (46, 10), (67, 10), (87, 10)).Obj("kaefer", (56, 8)).Obj("herz", (32, 4)).Obj("laterne", (54, 10)).Obj("fahne", (92, 10));
            Landschaft(k, w, g, 1); s.Level.Add(k.Fertig("wald", "Am Waldrand", "5", 2, 10));
        }
        {
            const int w = 110, g = 13; var k = new Karte(b, w, 16);
            void Grund(int x, int n, int y = g) => k.Boden("gras", x, y, n).Boden("erde", x, y + 1, n, 16 - y);
            Grund(0, 12); Grund(14, 8, 11); Grund(25, 10); Grund(38, 7, 10); Grund(48, 16); Grund(67, 9, 11); Grund(79, 31);
            k.Boden("brett", 22, 10, 2).Boden("brett", 35, 11, 2).Boden("dornen", 30, 12, 2).Boden("brett", 45, 11, 3).Boden("stein", 58, 8, 4).Boden("brett", 64, 12, 2).Boden("brett", 76, 12, 2)
             .Boden("stein", 90, 11, 1, 2).Boden("dornen", 91, 12, 3).Boden("stein", 94, 11, 1, 2).Boden("brett", 91, 9, 3);
            k.Obj("muenze", (5, 12), (6, 12), (16, 10), (17, 10), (22, 9), (35, 10), (41, 9), (42, 9), (46, 10), (59, 7), (60, 7), (61, 7), (70, 10), (71, 10), (91, 8), (92, 8), (93, 8), (99, 12), (100, 12))
             .Obj("igel", (19, 10), (42, 9), (57, 12), (73, 10), (84, 12), (102, 12)).Obj("kaefer", (33, 9), (62, 11), (97, 10)).Obj("feder", (54, 12)).Obj("herz", (60, 5)).Obj("laterne", (50, 12)).Obj("fahne", (106, 12));
            Landschaft(k, w, g, 3); s.Level.Add(k.Fertig("huegel", "Über die Hügel", "5", 2, 12));
        }
        return s;
    }

    // ---- Abenteuer von oben ----
    static PixelSpiel Abenteuer()
    {
        var s = new PixelSpiel { Name = "Die drei Kristalle", Ansicht = "oben", Farben = [.. Palette] };
        s.Bilder.AddRange([HeldSteht(), HeldLauf()]);
        s.Spieler = new() { Bild = "held", BildLauf = "held-lauf", Tempo = 80, Leben = 4, Schuss = "funke", Takt = 5 };
        var b = new Bauer(s);
        char Wiese(int x, int y, int n) => R(x, y, n) < 10 ? 'B' : R(x / 2, y / 2, n + 3) < 7 ? '9' : '8';
        b.Kachel("wiese", "Wiese", "frei", Mal(16, 16, (x, y) => Wiese(x, y, 21)));
        b.Kachel("blumen", "Blumen", "frei", Mal(16, 16, (x, y) =>
        {
            foreach (var (a, c, f) in new[] { (3, 4, 'I'), (11, 3, 'G'), (7, 10, 'N'), (13, 12, 'I') }) { var d = Math.Abs(x - a) + Math.Abs(y - c); if (d == 0) return '1'; if (d == 1) return f; }
            return Wiese(x, y, 22);
        }));
        b.Kachel("weg", "Weg", "frei", Mal(16, 16, (x, y) => R(x, y, 23) < 16 ? 'C' : R(x / 2, y / 2, 24) < 30 ? 'F' : 'E'));
        b.Kachel("baum", "Baum", "fest", Mal(16, 16, (x, y) =>
        {
            var d = Math.Pow((x - 7.5) / 8, 2) + Math.Pow((y - 6.5) / 7.2, 2);
            return d <= 1 ? d > 0.8 ? 'A' : R(x / 2, y / 2, 25) < 60 ? 'A' : x + y < 11 && R(x, y, 26) < 120 ? '8' : '9' : y > 10 && x is >= 6 and <= 9 ? x == 6 ? 'C' : 'D' : y > 13 && x is >= 4 and <= 11 ? 'A' : Wiese(x, y, 21);
        }));
        string Wasser(int n) => Mal(16, 16, (x, y) => (x + n * 4 + y * 5) % 16 < 4 && y % 4 == 1 ? '5' : R(x / 3, y / 2, 27) < 30 ? '7' : '6');
        b.Kachel("wasser", "Wasser", "fest", Wasser(0), Wasser(1), Wasser(2), Wasser(3));
        b.Kachel("bruecke", "Brücke", "frei", Mal(16, 16, (x, y) => y is 0 or 15 ? 'T' : x % 4 == 3 ? 'D' : R(x, y / 5, 28) < 50 ? 'E' : 'C'));
        b.Kachel("mauer", "Mauer", "fest", Mal(16, 16, (x, y) => { if (y < 5) return y == 4 ? '3' : y == 0 ? '1' : '4'; int q = (y - 5) % 5, u = (x + (y - 5) / 5 % 2 * 4) % 8; return q == 4 || u == 7 ? '0' : q == 0 ? '4' : '2'; }));
        b.Kachel("boden", "Steinboden", "frei", Mal(16, 16, (x, y) => x % 8 == 7 || y % 8 == 7 ? 'T' : R(x, y, 30) < 10 ? '2' : '3'));
        b.Kachel("glut", "Glut", "gefahr", Mal(16, 16, (x, y) => R(x / 3, y / 2, 32) < 70 ? 'G' : R(x / 2, y / 2, 33) < 90 ? 'K' : 'I'));

        b.Art("kristall", "Kristall", "steht", B("", "", 16, 16, 4, Kristall(0), Kristall(1)));
        b.Art("schluessel", "Schlüssel", "steht", B("", "", 16, 16, 0, SchluesselBild));
        b.Art("tor", "Tor", "steht", B("", "", 16, 16, 0, TorBild)).Fest = true;
        b.Art("schild", "Schild", "steht", B("", "", 16, 16, 0, SchildBild)).Fest = true;
        b.Art("schleim", "Schleim", "laeuft", B("", "", 16, 16, 4, Schleim(0), Schleim(1)), 24, 2);
        b.Art("geist", "Geist", "verfolgt", B("", "", 16, 16, 4, Geist(0), Geist(1)), 34, 2);
        b.Art("funke", "Funke", "schuss", B("", "", 8, 8, 12, Funke(0), Funke(1)), 170);
        b.Art("herz", "Herz", "steht", B("", "", 16, 16, 0, HerzBild));
        b.Art("truhe", "Truhe", "steht", B("", "", 16, 16, 0, TruheBild)).Fest = true;
        b.Art("treppe", "Treppe", "steht", B("", "", 16, 16, 0, Mal(16, 16, (x, y) => x is 0 or 15 || y is 0 or 15 ? '0' : y % 4 == 0 ? '4' : (y / 4) switch { 0 => '2', 1 => '3', 2 => 'T', _ => '0' })));

        b.Regel("start", "", T("text", text: "Pfeiltasten: gehen. Leertaste: Funken werfen. Suche die Kristalle."));
        b.Regel("beruehrt", "kristall", T("sammeln"), T("punkte", 100));
        b.Regel("beruehrt", "schluessel", T("sammeln"), T("text", text: "Ein Schlüssel! Damit geht ein Tor auf."));
        b.Regel("beruehrt", "tor", T("text", text: "Das Tor ist zu. Du brauchst einen Schlüssel."));
        b.Regel("beruehrt", "tor", T("weg"), T("verbrauchen", 1, "schluessel"), T("text", text: "Das Tor ist offen.")); s.Regeln[^1].UndArt = "schluessel";
        b.Regel("beruehrt", "schild", T("text", text: "Im Gewölbe öffnen drei Kristalle die Truhe."));
        b.Regel("beruehrt", "schleim", T("treffer")); b.Regel("beruehrt", "geist", T("treffer"));
        b.Regel("trifft", "schleim", T("schaden")); b.Regel("trifft", "geist", T("schaden"));
        b.Regel("besiegt", "schleim", T("punkte", 30)); b.Regel("besiegt", "geist", T("punkte", 50));
        b.Regel("beruehrt", "herz", T("weg"), T("leben", 1));
        b.Regel("beruehrt", "treppe", T("weiter"));
        b.Regel("beruehrt", "truhe", T("text", text: "Dir fehlen noch Kristalle. Du brauchst drei."));
        b.Regel("beruehrt", "truhe", T("punkte", 500), T("gewonnen")); s.Regeln[^1].UndArt = "kristall"; s.Regeln[^1].UndN = 3;
        {
            const int w = 36, h = 22; var k = new Karte(b, w, h);
            k.Hinten("wiese", 0, 0, w, h);
            for (var i = 0; i < 46; i++) k.Hinten("blumen", 2 + R(i, 1) % (w - 4), 2 + R(i, 2) % (h - 4));
            k.Hinten("weg", 3, 11, 30, 2).Hinten("weg", 8, 4, 2, 8).Hinten("weg", 26, 12, 2, 7)
             .Boden("baum", 0, 0, w).Boden("baum", 0, h - 1, w).Boden("baum", 0, 0, 1, h).Boden("baum", w - 1, 0, 1, h)
             .Boden("wasser", 17, 1, 3, 20).Boden("", 17, 11, 3, 2).Hinten("bruecke", 17, 11, 3, 2)
             .Boden("baum", 4, 8, 3).Boden("baum", 12, 6, 1, 4).Boden("baum", 4, 15, 6).Boden("baum", 12, 16, 3, 2).Boden("baum", 22, 4, 5).Boden("baum", 23, 16, 1, 4).Boden("baum", 31, 16, 2)
             .Boden("mauer", 28, 8, 7).Boden("mauer", 28, 8, 1, 7).Boden("mauer", 28, 14, 7).Boden("", 28, 11).Hinten("boden", 28, 9, 7, 5)
             .Obj("schluessel", (8, 3)).Obj("tor", (28, 11)).Obj("treppe", (32, 11)).Obj("schild", (5, 10)).Obj("schleim", (9, 7), (13, 13), (22, 9), (26, 18), (22, 13)).Obj("herz", (21, 2));
            s.Level.Add(k.Fertig("wiese", "Die Wiese", "8", 3, 12));
        }
        {
            const int w = 40, h = 24; var k = new Karte(b, w, h);
            k.Hinten("boden", 0, 0, w, h).Boden("mauer", 0, 0, w).Boden("mauer", 0, h - 1, w).Boden("mauer", 0, 0, 1, h).Boden("mauer", w - 1, 0, 1, h)
             .Boden("mauer", 12, 1, 1, 9).Boden("mauer", 12, 13, 1, 10).Boden("mauer", 26, 1, 1, 11).Boden("mauer", 26, 13, 1, 10).Boden("mauer", 1, 15, 8).Boden("mauer", 16, 8, 7).Boden("mauer", 16, 15, 7).Boden("mauer", 30, 9, 9).Boden("", 36, 9, 2)
             .Boden("glut", 17, 11, 4, 2).Boden("glut", 3, 5, 3, 2).Boden("glut", 30, 16, 3, 2)
             .Obj("kristall", (3, 20), (19, 3), (34, 4)).Obj("schluessel", (19, 20)).Obj("tor", (26, 12)).Obj("truhe", (36, 20)).Obj("geist", (6, 19), (20, 5), (33, 13)).Obj("schleim", (9, 8), (15, 18), (30, 5), (34, 19)).Obj("herz", (14, 2), (28, 21));
            s.Level.Add(k.Fertig("gewoelbe", "Das Gewölbe", "T", 2, 2));
        }
        return s;
    }

    // ---- Schießspiel im Weltraum ----
    static PixelSpiel Weltraum()
    {
        var s = new PixelSpiel { Name = "Sternenwache", Ansicht = "weltraum", Farben = [.. Palette] };
        s.Bilder.Add(B("schiff", "Schiff", 16, 16, 12, Schiff(0), Schiff(1)));
        s.Spieler = new() { Bild = "schiff", Tempo = 120, Leben = 4, Schuss = "laser", Takt = 2 };
        var b = new Bauer(s);
        b.Kachel("sterne1", "Sterne", "frei", Mal(16, 16, (x, y) => (x, y) is (3, 4) ? '1' : (x, y) is (11, 12) ? '2' : (x, y) is (13, 2) ? '3' : '.'));
        b.Kachel("sterne2", "Heller Stern", "frei", Mal(16, 16, (x, y) => Math.Abs(x - 8) + Math.Abs(y - 7) is var d && d == 0 ? '1' : d == 1 ? '5' : d == 2 && (x == 8 || y == 7) ? '6' : '.'));
        b.Kachel("nebel", "Nebel", "frei", Mal(16, 16, (x, y) => R(x, y, 45) < 46 ? 'P' : '.'));
        b.Kachel("fels", "Fels", "fest", Mal(16, 16, (x, y) => R(x / 3, y / 3, 47) < 60 ? '3' : R(x, y, 48) < 20 ? '4' : R(x / 2, y / 2, 49) < 50 ? 'T' : '2'));

        b.Art("laser", "Laser", "schuss", B("", "", 8, 8, 0, Px(8, 8, "...11...\n..Q11Q..\n..Q11Q..\n..Q11Q..\n..QQQQ..\n...QQ...\n...RR...")), 230);
        b.Art("kugel", "Feindschuss", "schuss", B("", "", 8, 8, 8, Px(8, 8, "..0000..\n.0IKKI0.\n0IK11KI0\n0K1111K0\n0IK11KI0\n.0IKKI0.\n..0000.."), Px(8, 8, "..0000..\n.0JIIJ0.\n0JIKKIJ0\n0IK11KI0\n0JIKKIJ0\n.0JIIJ0.\n..0000..")), 80);
        static char Stein(double x, double y, int i, int j) => x * 0.7 + y < -0.55 ? '4' : R(i / 3, j / 3, 51) < 46 ? '3' : x + y > 0.7 ? '3' : '2';
        static bool Krater(int i, int j, double x, double y, double r) => Math.Abs(Math.Sqrt(Math.Pow(i - x, 2) + Math.Pow(j - y, 2)) - r) < 0.8;
        b.Art("meteor", "Meteor", "faellt", B("", "", 16, 16, 0, Rund(16, 16, 7.4, Stein)), 60, 2);
        b.Art("brocken", "Großer Meteor", "faellt", B("", "", 32, 32, 0, Rund(32, 32, 14.6, (x, y, i, j) => Krater(i, j, 20, 12, 3.5) || Krater(i, j, 11, 20, 2.6) ? '3' : Stein(x, y, i, j))), 36, 6);
        b.Art("qualle", "Raumqualle", "wellen", B("", "", 16, 16, 5, Qualle(0), Qualle(1)), 44);
        var jaeger = b.Art("jaeger", "Jäger", "faellt", B("", "", 16, 16, 0, JaegerBild), 40, 2); jaeger.Feuert = "kugel"; jaeger.Takt = 14;
        var boss = b.Art("waechter", "Wächter", "boss", B("", "", 32, 32, 4, Waechter(0), Waechter(1)), 50, 40); boss.Feuert = "kugel"; boss.Takt = 6;
        b.Art("werkzeug", "Reparatur", "faellt", B("", "", 16, 16, 0, Px(16, 16, "..000000\n.0444444\n.0411111\n.0411111\n.041111I\n.041111I\n.041IIII\n.041IIII\n.041111I\n.041111I\n.0411111\n.0444444\n..000000", true)), 40);

        b.Regel("start", "", T("text", text: "Pfeiltasten: fliegen. Leertaste halten: schießen."));
        foreach (var (a, p) in new[] { ("meteor", 20), ("brocken", 80), ("qualle", 30), ("jaeger", 60) })
        { b.Regel("beruehrt", a, T("weg"), T("treffer")); b.Regel("trifft", a, T("schaden")); b.Regel("besiegt", a, T("punkte", p)); }
        b.Regel("beruehrt", "kugel", T("weg"), T("treffer"));
        b.Regel("beruehrt", "werkzeug", T("weg"), T("leben", 1));
        b.Regel("beruehrt", "waechter", T("treffer"));
        b.Regel("trifft", "waechter", T("schaden"), T("punkte", 5));
        b.Regel("besiegt", "waechter", T("punkte", 500), T("weiter"));
        for (var n = 0; n < 2; n++)
        {
            int h = n == 0 ? 110 : 130; var k = new Karte(b, 20, h);
            for (var y = 0; y < h; y++)
                for (var x = 0; x < 20; x++) { var r = R(x, y, 60 + n); if (r < 60) k.Hinten("sterne1", x, y); else if (r < 66) k.Hinten("sterne2", x, y); else if (R(x / 4, y / 3, 70 + n) < 30) k.Hinten("nebel", x, y); }
            for (int y = h - 16, i = 0; y > 14; y -= 5 - n, i++)
            {
                var x = 2 + R(i, n, 80) % 15;
                switch ((i + n) % 6)
                {
                    case 0: k.Obj("meteor", (x, y), ((x + 6) % 17 + 1, y - 1), ((x + 11) % 17 + 1, y - 2)); break;
                    case 1: k.Obj("qualle", (4 + x % 11, y), (5 + x % 11, y - 2), (6 + x % 11, y - 4)); break;
                    case 2: k.Obj("jaeger", (x, y)); break;
                    case 3: k.Obj("brocken", (3 + x % 13, y)); if (i % 2 == 1) k.Obj("werkzeug", ((x + 8) % 17 + 1, y)); break;
                    case 4: k.Obj("jaeger", (3 + x % 6, y), (12 + x % 5, y - 1)); break;
                    default: k.Obj("meteor", (x, y), ((x + 9) % 17 + 1, y)).Obj("qualle", (9, y - 3)); break;
                }
            }
            if (n == 1) k.Boden("fels", 0, 88, 4, 3).Boden("fels", 16, 76, 4, 3).Boden("fels", 0, 60, 5, 2).Boden("fels", 15, 46, 5, 2);
            k.Obj("waechter", (9, 2));
            s.Level.Add(k.Fertig(n == 0 ? "guertel" : "felsentor", n == 0 ? "Der Gürtel" : "Das Felsentor", "O", 9, h - 3));
        }
        return s;
    }

    static PixelSpiel Leer()
    {
        var s = new PixelSpiel { Name = "Mein Pixel-Spiel", Ansicht = "seite", Farben = [.. Palette] };
        s.Bilder.Add(HeldSteht()); s.Spieler = new() { Bild = "held" };
        var b = new Bauer(s);
        b.Kachel("boden", "Boden", "fest", Mal(16, 16, (x, y) => y == 0 ? 'B' : y < 4 ? '8' : R(x / 2, y / 2, 2) < 40 ? 'D' : 'C'));
        b.Art("ziel", "Ziel", "steht", B("", "", 16, 32, 6, Fahne(0), Fahne(1), Fahne(2)));
        b.Regel("beruehrt", "ziel", T("gewonnen"));
        s.Level.Add(new Karte(b, 30, 12).Boden("boden", 0, 10, 30, 2).Obj("ziel", (26, 9)).Fertig("level-1", "Level 1", "5", 2, 9));
        return s;
    }
}
