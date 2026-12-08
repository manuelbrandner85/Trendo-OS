using Trendo.Core.Business;

namespace Trendo.Core.Spiele.Pixel;

/// <summary>Zeichenwerkzeuge für Bilder und Karten (beide sind Felder aus Zeichen) und die Änderungen, die mehrere Teile des Spiels betreffen.</summary>
public static class PixelMalen
{
    public static readonly (string Id, string Name)[] Werkzeuge = [("stift", "Stift"), ("radierer", "Radierer"), ("fuellen", "Füllen"), ("linie", "Linie"), ("rechteck", "Rechteck"), ("pipette", "Aufnehmen"), ("schieben", "Verschieben")];

    /// <summary>Ein Strich von (x0,y0) nach (x1,y1). Spiegel X und Y malen die Gegenseite mit. Gibt ein neues Feld zurück.</summary>
    public static char[] Strich(char[] feld, int w, int h, string werkzeug, int x0, int y0, int x1, int y1, char farbe, bool spiegelX = false, bool spiegelY = false)
    {
        var o = (char[])feld.Clone(); if (werkzeug == "radierer") farbe = '.';
        void P(int x, int y)
        {
            void E(int a, int b) { if (a >= 0 && b >= 0 && a < w && b < h) o[b * w + a] = farbe; }
            E(x, y); if (spiegelX) E(w - 1 - x, y); if (spiegelY) E(x, h - 1 - y); if (spiegelX && spiegelY) E(w - 1 - x, h - 1 - y);
        }
        void Linie(int ax, int ay, int bx, int by)
        {
            int dx = Math.Abs(bx - ax), dy = -Math.Abs(by - ay), sx = ax < bx ? 1 : -1, sy = ay < by ? 1 : -1, f = dx + dy;
            while (true) { P(ax, ay); if (ax == bx && ay == by) return; var e = 2 * f; if (e >= dy) { f += dy; ax += sx; } if (e <= dx) { f += dx; ay += sy; } }
        }
        switch (werkzeug)
        {
            case "stift" or "radierer" or "linie": Linie(x0, y0, x1, y1); break;
            case "rechteck": Linie(x0, y0, x1, y0); Linie(x0, y1, x1, y1); Linie(x0, y0, x0, y1); Linie(x1, y0, x1, y1); break;
            case "fuellen": foreach (var (x, y) in new[] { (x1, y1), (w - 1 - x1, y1), (x1, h - 1 - y1), (w - 1 - x1, h - 1 - y1) }.Where((_, i) => i == 0 || i == 1 && spiegelX || i == 2 && spiegelY || i == 3 && spiegelX && spiegelY)) Fuelle(o, w, h, x, y, farbe); break;
            case "schieben": return Schieben(feld, w, h, x1 - x0, y1 - y0);
        }
        return o;
    }
    static void Fuelle(char[] o, int w, int h, int x, int y, char farbe)
    {
        if (x < 0 || y < 0 || x >= w || y >= h || o[y * w + x] == farbe) return;
        var alt = o[y * w + x]; var offen = new Stack<int>(); offen.Push(y * w + x); o[y * w + x] = farbe;
        while (offen.TryPop(out var i))
        {
            void N(int j) { if (o[j] == alt) { o[j] = farbe; offen.Push(j); } }
            if (i % w > 0) N(i - 1); if (i % w < w - 1) N(i + 1); if (i >= w) N(i - w); if (i < w * (h - 1)) N(i + w);
        }
    }
    /// <summary>Verschiebt den Inhalt; was hinausragt, kommt auf der anderen Seite wieder herein.</summary>
    public static char[] Schieben(char[] f, int w, int h, int dx, int dy)
    { var o = new char[f.Length]; for (var i = 0; i < f.Length; i++) o[((i / w + dy) % h + h) % h * w + ((i % w + dx) % w + w) % w] = f[i]; return o; }

    /// <summary>waagerecht, senkrecht oder rechts (Vierteldrehung, nur bei gleichen Seiten) – alle Ebenen und Einzelbilder.</summary>
    public static void Drehen(PixelBild b, string wie)
    {
        if (wie == "rechts" && b.W != b.H) throw new ArgumentException("Drehen geht nur bei Bildern mit gleich langen Seiten.");
        int w = b.W, h = b.H;
        string D(string t) => string.Create(t.Length, t, (o, q) => { for (var i = 0; i < o.Length; i++) { int x = i % w, y = i / w; o[i] = wie switch { "waagerecht" => q[y * w + w - 1 - x], "senkrecht" => q[(h - 1 - y) * w + x], _ => q[(h - 1 - x) * w + y] }; } });
        b.Bilder = [.. b.Bilder.Select(f => f.Select(D).ToList())];
    }

    // ---- Einzelbilder und Ebenen ----
    public static void BildDazu(PixelBild b, int nach) { if (b.Bilder.Count >= PixelSpiel.MaxEinzelbilder) throw new ArgumentException($"Mehr als {PixelSpiel.MaxEinzelbilder} Einzelbilder gehen nicht."); b.Bilder.Insert(nach + 1, [.. b.Bilder[nach]]); if (b.Fps == 0) b.Fps = 6; }
    public static void BildWeg(PixelBild b, int nr) { if (b.Bilder.Count == 1) throw new InvalidOperationException("Das letzte Einzelbild bleibt."); b.Bilder.RemoveAt(nr); }
    public static int BildTauschen(PixelBild b, int nr, int um) { var z = nr + um; if (z < 0 || z >= b.Bilder.Count) return nr; (b.Bilder[nr], b.Bilder[z]) = (b.Bilder[z], b.Bilder[nr]); return z; }
    public static void EbeneDazu(PixelBild b)
    { if (b.Ebenen.Count >= PixelSpiel.MaxEbenen) throw new ArgumentException($"Mehr als {PixelSpiel.MaxEbenen} Ebenen gehen nicht."); var n = b.Ebenen.Count + 1; while (b.Ebenen.Any(e => e.Name == "Ebene " + n)) n++; b.Ebenen.Add(new() { Name = "Ebene " + n }); foreach (var f in b.Bilder) f.Add(new('.', b.W * b.H)); }
    public static void EbeneWeg(PixelBild b, int nr) { if (b.Ebenen.Count == 1) throw new InvalidOperationException("Die letzte Ebene bleibt."); b.Ebenen.RemoveAt(nr); foreach (var f in b.Bilder) f.RemoveAt(nr); }
    public static int EbeneTauschen(PixelBild b, int nr, int um)
    { var z = nr + um; if (z < 0 || z >= b.Ebenen.Count) return nr; (b.Ebenen[nr], b.Ebenen[z]) = (b.Ebenen[z], b.Ebenen[nr]); foreach (var f in b.Bilder) (f[nr], f[z]) = (f[z], f[nr]); return z; }

    // ---- Ganze Teile ----
    /// <summary>Wo ein Bild gebraucht wird (leer = nirgends).</summary>
    public static List<string> BildBenutzt(PixelSpiel s, string id) =>
        [.. s.Kacheln.Where(k => k.Bild == id).Select(k => k.Name), .. s.Arten.Where(a => a.Bild == id).Select(a => a.Name), .. s.Spieler.Bild == id || s.Spieler.BildLauf == id || s.Spieler.BildSprung == id ? new[] { "Spielfigur" } : []];
    public static void BildLoeschen(PixelSpiel s, string id)
    {
        if (BildBenutzt(s, id) is { Count: > 0 } wo) throw new InvalidOperationException($"Dieses Bild wird noch gebraucht von {string.Join(", ", wo.Distinct().Take(4))}.");
        s.Bilder.RemoveAll(b => b.Id == id);
    }
    /// <summary>Löscht eine Figur samt ihren Plätzen auf den Karten und allen Regeln, die sie nennen. Gibt die Zahl der gelöschten Regeln zurück.</summary>
    public static int ArtLoeschen(PixelSpiel s, string id)
    {
        s.Arten.RemoveAll(a => a.Id == id); foreach (var a in s.Arten) if (a.Feuert == id) a.Feuert = "";
        if (s.Spieler.Schuss == id) s.Spieler.Schuss = "";
        foreach (var l in s.Level) l.Objekte.RemoveAll(o => o.Art == id);
        return s.Regeln.RemoveAll(r => r.Art == id || r.UndArt == id || r.Dann.Any(t => t.Art == id));
    }
    public static void KachelLoeschen(PixelSpiel s, string id)
    {
        var k = s.Kacheln.First(x => x.Id == id); s.Kacheln.Remove(k);
        foreach (var l in s.Level) { l.Boden = [.. l.Boden.Select(z => z.Replace(k.Z[0], '.'))]; l.Hinten = [.. l.Hinten.Select(z => z.Replace(k.Z[0], '.'))]; }
    }
    public static PixelLevel LevelNeu(PixelSpiel s, PixelLevel? kopie = null)
    {
        if (s.Level.Count >= PixelSpiel.MaxLevel) throw new ArgumentException($"Mehr als {PixelSpiel.MaxLevel} Level gehen nicht.");
        int w = PixelSpiel.MinBreite, h = s.Ansicht == "weltraum" ? 60 : 12; var n = s.Level.Count + 1;
        var l = kopie is null ? new PixelLevel { StartX = 2, StartY = h - 3, Himmel = s.Level[^1].Himmel, Boden = [.. Enumerable.Repeat(new string('.', w), h)], Hinten = [.. Enumerable.Repeat(new string('.', w), h)] } : BizJson.Clone(kopie);
        if (kopie is null && s.Ansicht == "seite" && s.Kacheln.FirstOrDefault(k => k.Art == "fest") is { } fest) l.Boden[^1] = l.Boden[^2] = new(fest.Z[0], w);
        l.Id = BizJson.NewId("l"); l.Name = $"Level {n}"; s.Level.Add(l); return l;
    }
    /// <summary>Neue Kartengröße: rechts und (von der Seite) oben kommt etwas dazu oder weg; Figuren außerhalb verschwinden. Gibt ihre Zahl zurück.</summary>
    public static int LevelGroesse(PixelLevel l, int w, int h, bool obenWachsen)
    {
        if (w is < PixelSpiel.MinBreite or > PixelSpiel.MaxBreite || h is < PixelSpiel.MinHoehe or > PixelSpiel.MaxHoehe) throw new ArgumentException($"Karten sind {PixelSpiel.MinBreite} bis {PixelSpiel.MaxBreite} Felder breit und {PixelSpiel.MinHoehe} bis {PixelSpiel.MaxHoehe} hoch.");
        var dy = obenWachsen ? h - l.H : 0;
        List<string> Neu(List<string> alt) => [.. Enumerable.Range(0, h).Select(y => y - dy is var q && q >= 0 && q < alt.Count ? (alt[q].Length > w ? alt[q][..w] : alt[q].PadRight(w, '.')) : new string('.', w))];
        (l.Boden, l.Hinten) = (Neu(l.Boden), Neu(l.Hinten)); foreach (var o in l.Objekte) o.Y += dy;
        l.StartX = Math.Clamp(l.StartX, 0, w - 1); l.StartY = Math.Clamp(l.StartY + dy, 0, h - 1);
        return l.Objekte.RemoveAll(o => o.X >= w || o.Y < 0 || o.Y >= h);
    }

    /// <summary>Regel aus Wörtern (KI): Auslöser, Folge und Figuren dürfen Kennung oder Name sein. Prüft die fertige Regel.</summary>
    public static PixelRegel RegelAusWorten(PixelSpiel s, string wenn, string figur, string zahl, string dann, string folgeFigur, string folgeZahl, string text)
    {
        static string Gleich(string? x) => (x ?? "").Trim().Trim('„', '“', '"').ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
        string Fig(string n, string was) => Gleich(n) is var g && s.Arten.FirstOrDefault(a => Gleich(a.Id) == g || Gleich(a.Name) == g || Gleich(s.KiName(a)) == g) is { } a ? a.Id : throw new ArgumentException($"{was}: „{n}“ gibt es in diesem Spiel nicht. Es gibt: {string.Join(", ", s.Arten.Select(s.KiName).Take(12))}.");
        static int Zahl(string z, string was) => string.IsNullOrWhiteSpace(z) ? 1 : int.TryParse(z.Trim(), out var n) ? n : throw new ArgumentException($"{was}: bitte eine ganze Zahl.");
        var a = PixelSpiel.Ausloeser.FirstOrDefault(x => x.Id == Gleich(wenn)); var d = PixelSpiel.Taten.FirstOrDefault(x => x.Id == Gleich(dann));
        if (a.Id is null) throw new ArgumentException($"Auslöser „{wenn}“ gibt es nicht. Möglich: {string.Join(", ", PixelSpiel.Ausloeser.Select(x => x.Id))}.");
        if (d.Id is null) throw new ArgumentException($"Folge „{dann}“ gibt es nicht. Möglich: {string.Join(", ", PixelSpiel.Taten.Select(x => x.Id))}.");
        var r = new PixelRegel { Id = BizJson.NewId("r"), Wenn = a.Id, Art = a.Mit ? Fig(figur, "Figur") : "", N = a.Zahl ? Zahl(zahl, "Zahl") : 1, Dann = [new() { Was = d.Id, Art = d.Mit ? Fig(folgeFigur, "Figur der Folge") : "", N = d.Zahl ? Zahl(folgeZahl, "Zahl der Folge") : 1, Text = d.Id == "text" ? text ?? "" : "" }] };
        return s.RegelProblem(r) is { } p ? throw new ArgumentException(p) : r;
    }
}
