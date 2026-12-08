using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml;
using System.Xml.Linq;
using Trendo.Core.Business;
using Trendo.Core.Kreativ;

namespace Trendo.Core.Spiele.Pixel;

/// <summary>Bilder und Tiled-Karten einlesen. Fremde Dateien gelten als feindlich: Größe, Anzahl, Tiefe und Verweise werden vor dem Lesen begrenzt.
/// Ein Import ersetzt nie etwas, er fügt nur hinzu.</summary>
public static class PixelImport
{
    public const int MaxBildBytes = 8_000_000, MaxKarteBytes = 5_000_000, MaxSeite = 2048;

    /// <summary>Liest nur den Kopf einer PNG-Datei und lehnt riesige Bilder ab, bevor etwas entpackt wird.</summary>
    public static (int W, int H) PngMasse(byte[] png)
    {
        if (png.Length > MaxBildBytes) throw new InvalidDataException("Das Bild ist größer als 8 MB.");
        if (png.Length < 33 || !png.AsSpan(0, 8).SequenceEqual((byte[])[137, 80, 78, 71, 13, 10, 26, 10]) || !png.AsSpan(12, 4).SequenceEqual("IHDR"u8)) throw new InvalidDataException("Das ist keine PNG-Datei.");
        int w = png[16] << 24 | png[17] << 16 | png[18] << 8 | png[19], h = png[20] << 24 | png[21] << 16 | png[22] << 8 | png[23];
        if (w is < 1 or > MaxSeite || h is < 1 or > MaxSeite) throw new InvalidDataException($"Das Bild darf höchstens {MaxSeite} × {MaxSeite} Bildpunkte haben.");
        return (w, h);
    }
    public static Pixmap Png(byte[] png, Func<byte[], Pixmap>? leser = null)
    {
        var (w, h) = PngMasse(png);
        var p = (leser ?? PngCodec.Decode)(png);
        return p.W == w && p.H == h ? p : throw new InvalidDataException("Die PNG-Datei ist beschädigt.");
    }

    /// <summary>Ordnet Farben der Palette zu: gleiche Farbe, sonst neuer Platz, sonst die ähnlichste.</summary>
    sealed class Farbwahl(PixelSpiel s)
    {
        readonly Dictionary<int, char> _da = []; public int Neu, Aehnlich;
        public char Von(byte r, byte g, byte b, byte a)
        {
            if (a < 128) return '.';
            var k = r << 16 | g << 8 | b;
            if (_da.TryGetValue(k, out var c)) return c;
            var hex = "#" + k.ToString("x6"); var i = s.Farben.FindIndex(f => f.Equals(hex, StringComparison.OrdinalIgnoreCase));
            if (i < 0 && s.Farben.Count < PixelSpiel.MaxFarben) { s.Farben.Add(hex); i = s.Farben.Count - 1; Neu++; }
            else if (i < 0)
            {
                Aehnlich++; var best = int.MaxValue;
                for (var n = 0; n < s.Farben.Count; n++) { var f = PixelExport.Rgb(s.Farben[n]); int dr = f.R - r, dg = f.G - g, db = f.B - b, d = 3 * dr * dr + 6 * dg * dg + db * db; if (d < best) { best = d; i = n; } }
            }
            return _da[k] = PixelSpiel.Zeichen[i + 1];
        }
        public void Melde(List<string> h)
        {
            if (Neu > 0) h.Add(Neu == 1 ? "1 neue Farbe ist in der Palette." : $"{Neu} neue Farben sind in der Palette.");
            if (Aehnlich > 0) h.Add($"Die Palette ist voll. {(Aehnlich == 1 ? "1 Farbe wurde" : $"{Aehnlich} Farben wurden")} durch die ähnlichste ersetzt.");
        }
    }
    static string Ausschnitt(Pixmap p, int x0, int y0, int w, int h, Farbwahl f, int zw, int zh)
    {
        var o = new char[zw * zh];
        for (var i = 0; i < o.Length; i++) { var (r, g, b, a) = p.At(x0 + i % zw * w / zw, y0 + i / zw * h / zh); o[i] = f.Von(r, g, b, a); }
        return new(o);
    }

    /// <summary>PNG als neues Bild. Größere Bilder werden in Einzelbilder der Größe w × h zerlegt (Zeile für Zeile, leere bleiben weg).</summary>
    public static (PixelBild Bild, List<string> Hinweise) Bild(PixelSpiel s, Pixmap p, string name, int w, int h, string herkunft)
    {
        if (!PixelSpiel.Groessen.Contains(w) || !PixelSpiel.Groessen.Contains(h)) throw new ArgumentException("Seitenlängen: 8, 16, 24 oder 32 Bildpunkte.");
        if (p.W % w != 0 || p.H % h != 0) throw new ArgumentException($"Das PNG hat {p.W} × {p.H} Bildpunkte und lässt sich nicht in Bilder mit {w} × {h} teilen. Wähle eine andere Bildgröße.");
        if (s.Bilder.Count >= PixelSpiel.MaxBilder) throw new ArgumentException($"Mehr als {PixelSpiel.MaxBilder} Bilder gehen nicht.");
        var hin = new List<string>(); var fw = new Farbwahl(s); var bilder = new List<string>(); var zuviel = 0;
        for (var y = 0; y < p.H; y += h)
            for (var x = 0; x < p.W; x += w)
            {
                if (bilder.Count >= PixelSpiel.MaxEinzelbilder) { zuviel++; continue; }
                var t = Ausschnitt(p, x, y, w, h, fw, w, h); if (t.AsSpan().IndexOfAnyExcept('.') >= 0) bilder.Add(t);
            }
        if (bilder.Count == 0) throw new ArgumentException("Das PNG ist ganz durchsichtig.");
        if (zuviel > 0) hin.Add($"Nur die ersten {PixelSpiel.MaxEinzelbilder} Einzelbilder sind übernommen.");
        fw.Melde(hin);
        var b = new PixelBild { Id = BizJson.NewId("b"), Name = Kurz(name, "Bild"), W = w, H = h, Fps = bilder.Count > 1 ? 8 : 0, Herkunft = Kurz(herkunft, "", 200), Ebenen = [new() { Name = "Ebene 1" }], Bilder = [.. bilder.Select(t => new List<string> { t })] };
        s.Bilder.Add(b); return (b, hin);
    }
    static string Kurz(string t, string ersatz, int n = 40) { t = new string([.. (t ?? "").Where(c => !char.IsControl(c))]).Trim(); return t == "" ? ersatz : t.Length > n ? t[..n] : t; }

    // ---- Tiled ----
    sealed class Satz { public int Erste, Breite, Hoehe, Spalten, Rand, Abstand; public string Bild = "", Name = ""; public HashSet<int> Fest = []; public Pixmap? Px; }
    sealed record Ebene(string Name, uint[] Felder);

    /// <summary>Fügt eine Tiled-Karte (.tmj, .json, .tmx) als neues Level hinzu. <paramref name="leser"/> liefert Dateien aus demselben Ordner – nur nach Dateiname, nie nach Pfad.</summary>
    public static (PixelLevel Level, List<string> Hinweise) Tiled(PixelSpiel s, byte[] datei, string name, Func<string, byte[]?> leser, string herkunft, Func<byte[], Pixmap>? png = null)
    {
        if (datei.Length > MaxKarteBytes) throw new InvalidDataException("Die Karte ist größer als 5 MB.");
        if (s.Level.Count >= PixelSpiel.MaxLevel) throw new ArgumentException($"Mehr als {PixelSpiel.MaxLevel} Level gehen nicht.");
        var k = (s.Kopie(), new List<string>()); var (neu, hin) = k; // erst an einer Kopie, damit bei einem Fehler nichts halb übernommen ist
        var (w, h, tw, th, saetze, ebenen, objekte) = IstXml(datei) ? Tmx(datei, leser) : Tmj(datei, leser);
        if (tw is < 1 or > 256 || th is < 1 or > 256) throw new InvalidDataException("Die Kachelgröße der Karte ist ungültig.");
        if (ebenen.Count == 0) throw new InvalidDataException("Die Karte hat keine Kachel-Ebene.");
        int zw = Math.Max(w, PixelSpiel.MinBreite), zh = Math.Max(h, PixelSpiel.MinHoehe);
        if (zw > PixelSpiel.MaxBreite || zh > PixelSpiel.MaxHoehe || zw * zh > PixelSpiel.MaxFelder) throw new InvalidDataException($"Die Karte hat {w} × {h} Felder. Möglich sind höchstens {PixelSpiel.MaxBreite} × {PixelSpiel.MaxHoehe} und zusammen {PixelSpiel.MaxFelder} Felder.");
        if (neu.Ansicht == "weltraum" && zw != PixelSpiel.MinBreite) throw new InvalidDataException($"Im Weltraum-Spiel muss die Karte genau {PixelSpiel.MinBreite} Felder breit sein.");
        if (zw != w || zh != h) hin.Add($"Die Karte war kleiner als {PixelSpiel.MinBreite} × {PixelSpiel.MinHoehe} Felder und ist rechts und unten mit leeren Feldern ergänzt.");
        if (tw != 16 || th != 16) hin.Add($"Die Kacheln hatten {tw} × {th} Bildpunkte und sind auf 16 × 16 umgerechnet.");
        if (objekte) hin.Add("Objekte aus Tiled sind nicht übernommen. Figuren setzt du im Studio.");
        var fw = new Farbwahl(neu); var zeichen = new Dictionary<(uint, bool), char>(); var bilder = new Dictionary<uint, PixelBild>(); var ohneFest = saetze.All(x => x.Fest.Count == 0);
        var gelesen = new Dictionary<string, Pixmap>(StringComparer.OrdinalIgnoreCase); // viele Kachelsätze teilen sich oft ein Bild
        foreach (var t in saetze) if (t.Bild != "") { var dn = Dateiname(t.Bild); if (!gelesen.TryGetValue(dn, out t.Px)) gelesen[dn] = t.Px = Png(leser(dn) ?? throw new InvalidDataException($"Das Kachelbild „{dn}“ liegt nicht neben der Karte."), png); }
        // Dieselbe Kachel kann hinten Zierde und vorn fester Boden sein, deshalb gehört die Art zur Ebene
        char Kachel(uint roh, bool vorn, bool festeEbene)
        {
            var gid = (int)(roh & 0x0FFFFFFF); if (gid == 0) return '.'; var satz = saetze.LastOrDefault(x => x.Erste <= gid); var fest = vorn && (ohneFest ? festeEbene : satz?.Fest.Contains(gid - satz.Erste) == true);
            if (zeichen.TryGetValue((roh, fest), out var c)) return c;
            var t = satz ?? throw new InvalidDataException("Die Karte nutzt eine Kachel ohne Kachelsatz.");
            if (t.Px is null) throw new InvalidDataException($"Der Kachelsatz „{Kurz(t.Name, "ohne Namen")}“ hat kein gemeinsames Bild. Nur Kachelsätze mit einem Bild gehen.");
            var n = gid - t.Erste; int sp = t.Spalten > 0 ? t.Spalten : Math.Max(1, (t.Px.W - 2 * t.Rand + t.Abstand) / (t.Breite + t.Abstand));
            long x = t.Rand + (long)(n % sp) * (t.Breite + t.Abstand), y = t.Rand + (long)(n / sp) * (t.Hoehe + t.Abstand);
            if (x + t.Breite > t.Px.W || y + t.Hoehe > t.Px.H) throw new InvalidDataException("Die Karte nutzt eine Kachel außerhalb des Kachelbilds.");
            if (neu.Kacheln.Count >= PixelSpiel.MaxKacheln || neu.Bilder.Count >= PixelSpiel.MaxBilder && !bilder.ContainsKey(roh)) throw new InvalidDataException($"Die Karte braucht mehr verschiedene Kacheln, als noch Platz ist (höchstens {PixelSpiel.MaxKacheln} je Spiel).");
            if (!bilder.TryGetValue(roh, out var b))
            {
                bilder[roh] = b = PixelBild.Leer(BizJson.NewId("b"), Kurz($"{t.Name} {n}", "Kachel"), 16, 16);
                b.Bilder[0][0] = Gedreht(Ausschnitt(t.Px, (int)x, (int)y, t.Breite, t.Hoehe, fw, 16, 16), roh); b.Herkunft = Kurz(herkunft, "", 200);
                neu.Bilder.Add(b);
            }
            c = neu.NeuesZeichen(); neu.Kacheln.Add(new() { Id = BizJson.NewId("k"), Name = b.Name, Z = c.ToString(), Bild = b.Id, Art = fest ? "fest" : "frei" });
            return zeichen[(roh, fest)] = c;
        }
        char[][] Leer() => [.. Enumerable.Range(0, zh).Select(_ => Enumerable.Repeat('.', zw).ToArray())];
        char[][] hinten = Leer(), boden = Leer(); var festDa = new bool[zh, zw]; var verdeckt = 0; bool Heisst(Ebene e, params string[] w) => w.Any(x => e.Name.Contains(x, StringComparison.OrdinalIgnoreCase));
        // Hintergrund ist nur, was so heißt. Eine Zier-Ebene und eine lückenlose Fläche unter anderen Ebenen sind ohne Kollisionsangaben nicht fest.
        bool Hinten(Ebene e) => Heisst(e, "hint", "back", "himmel", "sky") || e.Name.Equals("bg", StringComparison.OrdinalIgnoreCase); var alleHinten = ebenen.All(Hinten);
        for (var e = 0; e < ebenen.Count; e++)
        {
            var eb = ebenen[e]; var vorn = alleHinten ? e == ebenen.Count - 1 : !Hinten(eb); var festeEbene = ebenen.Count == 1 || !Heisst(eb, "deco", "deko", "zier", "schmuck", "detail", "overlay") && !(e < ebenen.Count - 1 && eb.Felder.All(f => (f & 0x0FFFFFFF) != 0));
            for (var i = 0; i < w * h; i++)
            {
                var c = Kachel(eb.Felder[i], vorn, festeEbene); if (c == '.') continue; int y = i / w, x = i % w; if (!vorn) { hinten[y][x] = c; continue; }
                var fest = neu.Kacheln.Last(k => k.Z[0] == c).Art == "fest"; if (festDa[y, x] && !fest) { verdeckt++; continue; } // frei überschreibt nie fest
                if (boden[y][x] != '.' && !festDa[y, x]) hinten[y][x] = boden[y][x]; (boden[y][x], festDa[y, x]) = (c, fest);
            }
        }
        if (verdeckt > 0) hin.Add(verdeckt == 1 ? "1 Zierkachel lag auf einem festen Feld und ist weggelassen." : $"{verdeckt} Zierkacheln lagen auf festen Feldern und sind weggelassen.");
        hin.Add(ohneFest ? "In der Karte steht nicht, was fest ist. Alles auf der vorderen Ebene ist jetzt fest, Zier-Ebenen nicht. Ändern kannst du das unter „Kacheln“." : "Fest ist, was in Tiled eine Kollisionsform oder die Eigenschaft „fest“ hat.");
        fw.Melde(hin);
        int sx = 1, sy = 1; // Start: erstes freies Feld über festem Boden
        for (int x = 0, gefunden = 0; x < zw && gefunden == 0; x++) for (var y = 0; y < zh - 1; y++) if (!festDa[y, x] && festDa[y + 1, x]) { (sx, sy, gefunden) = (x, y, 1); break; }
        var l = new PixelLevel { Id = BizJson.NewId("l"), Name = Kurz(name, "Karte"), Himmel = neu.Level[0].Himmel, StartX = sx, StartY = sy, Hinten = [.. hinten.Select(z => new string(z))], Boden = [.. boden.Select(z => new string(z))] };
        neu.Level.Add(l);
        if (neu.Problem() is { } p) throw new InvalidDataException(p);
        (s.Farben, s.Bilder, s.Kacheln, s.Level) = (neu.Farben, neu.Bilder, neu.Kacheln, neu.Level);
        return (l, hin);
    }

    static string Gedreht(string t, uint roh)
    {
        if (roh >> 29 == 0) return t;
        bool fx = (roh & 0x80000000) != 0, fy = (roh & 0x40000000) != 0, d = (roh & 0x20000000) != 0; var o = new char[256];
        for (var i = 0; i < 256; i++) { int x = i % 16, y = i / 16; if (fx) x = 15 - x; if (fy) y = 15 - y; if (d) (x, y) = (y, x); o[i] = t[y * 16 + x]; }
        return new(o);
    }
    static bool IstXml(byte[] d) { foreach (var b in d.AsSpan(0, Math.Min(64, d.Length))) if (b is not (0xEF or 0xBB or 0xBF or 32 or 9 or 10 or 13)) return b == '<'; return false; }
    /// <summary>Nur ein reiner Dateiname ist erlaubt – kein Ordner, kein „..“, kein Laufwerk, keine Adresse.</summary>
    static string Dateiname(string n)
    {
        if (n.Length is 0 or > 120 || n.Contains("..") || n.IndexOfAny(['/', '\\', ':', '*', '?', '"', '<', '>', '|', '\0']) >= 0) throw new InvalidDataException("Die Karte verweist auf eine Datei in einem anderen Ordner. Lege alle Dateien neben die Karte.");
        return n;
    }
    static int Zahl(string? t, int ersatz = 0) => t is null ? ersatz : int.TryParse(t, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n) ? n : throw new InvalidDataException("In der Karte steht eine ungültige Zahl.");
    static void Groesse(int w, int h) { if (w is < 1 or > 10_000 || h is < 1 or > 10_000 || (long)w * h > PixelSpiel.MaxFelder) throw new InvalidDataException($"Die Karte hat {w} × {h} Felder. Möglich sind höchstens {PixelSpiel.MaxFelder} Felder."); }
    static void PruefeSatz(Satz t)
    {
        if (t.Erste < 1 || t.Breite is < 1 or > 256 || t.Hoehe is < 1 or > 256 || t.Spalten is < 0 or > 2048 || t.Rand is < 0 or > 256 || t.Abstand is < 0 or > 256) throw new InvalidDataException("Ein Kachelsatz hat ungültige Maße.");
    }
    static bool FestName(string n) => n.ToLowerInvariant() is "fest" or "solid" or "collide" or "collision" or "wall";

    static uint[] Daten(string text, string kodierung, string packung, int n)
    {
        if (kodierung == "csv")
        {
            var o = new uint[n]; var i = 0;
            foreach (var r in text.AsSpan().Split(',')) { if (i >= n || !uint.TryParse(text.AsSpan()[r].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out o[i])) throw new InvalidDataException("Die Kacheldaten der Karte sind beschädigt."); i++; }
            return i == n ? o : throw new InvalidDataException("Der Karte fehlen Kacheln.");
        }
        if (kodierung != "base64") throw new InvalidDataException("Diese Art von Kacheldaten kann Trendo nicht lesen. Speichere die Karte in Tiled als CSV.");
        byte[] roh; try { roh = Convert.FromBase64String(text.Trim()); } catch (FormatException) { throw new InvalidDataException("Die Kacheldaten der Karte sind beschädigt."); }
        using Stream q = packung switch { "" => new MemoryStream(roh), "zlib" => new ZLibStream(new MemoryStream(roh), CompressionMode.Decompress), "gzip" => new GZipStream(new MemoryStream(roh), CompressionMode.Decompress), _ => throw new InvalidDataException($"Die Packart „{Kurz(packung, "?")}“ kann Trendo nicht lesen. Speichere die Karte in Tiled als CSV.") };
        var b = new byte[n * 4 + 1]; // ein Byte mehr: zu lange Daten fallen auf, ohne sie ganz zu entpacken
        if (q.ReadAtLeast(b, b.Length, false) != n * 4) throw new InvalidDataException("Die Kacheldaten passen nicht zur Größe der Karte.");
        return [.. Enumerable.Range(0, n).Select(i => BitConverter.ToUInt32(b, i * 4))];
    }

    static XElement Xml(byte[] d, string wurzel)
    {
        try
        {
            using var r = XmlReader.Create(new MemoryStream(d), new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxKarteBytes });
            var tiefe = 0; using (var pr = XmlReader.Create(new MemoryStream(d), new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxKarteBytes })) while (pr.Read()) if ((tiefe = pr.Depth) > 24) throw new InvalidDataException("Die Datei ist zu tief verschachtelt.");
            var x = XElement.Load(r); return x.Name.LocalName == wurzel ? x : throw new InvalidDataException("Das ist keine Tiled-Datei.");
        }
        catch (XmlException) { throw new InvalidDataException("Die Tiled-Datei ist beschädigt."); }
    }
    static (int, int, int, int, List<Satz>, List<Ebene>, bool) Tmx(byte[] d, Func<string, byte[]?> leser)
    {
        var m = Xml(d, "map"); string? A(XElement e, string n) => (string?)e.Attribute(n);
        if (A(m, "orientation") is { } o && o != "orthogonal") throw new InvalidDataException("Nur rechtwinklige Karten gehen, keine schrägen oder sechseckigen.");
        if (A(m, "infinite") == "1") throw new InvalidDataException("Endlose Karten gehen nicht. Schalte „Unendlich“ in Tiled aus.");
        int w = Zahl(A(m, "width")), h = Zahl(A(m, "height")); Groesse(w, h);
        var saetze = new List<Satz>();
        foreach (var t0 in m.Elements("tileset").Take(33))
        {
            if (saetze.Count == 32) throw new InvalidDataException("Mehr als 32 Kachelsätze gehen nicht.");
            var t = t0; if (A(t0, "source") is { } q) { saetze.Add(Extern(q, leser, Zahl(A(t0, "firstgid")))); continue; }
            saetze.Add(SatzXml(t, Zahl(A(t0, "firstgid"))));
        }
        var ebenen = new List<Ebene>();
        foreach (var l in m.Descendants("layer"))
        {
            if (ebenen.Count == 16) throw new InvalidDataException("Mehr als 16 Ebenen gehen nicht.");
            if (A(l, "visible") == "0") continue;
            var dt = l.Element("data") ?? throw new InvalidDataException("Einer Ebene fehlen die Kacheln.");
            if (Zahl(A(l, "width"), w) != w || Zahl(A(l, "height"), h) != h) throw new InvalidDataException("Eine Ebene ist anders groß als die Karte.");
            ebenen.Add(new(Kurz(A(l, "name") ?? "", "Ebene"), A(dt, "encoding") is { } k ? Daten(dt.Value, k, A(dt, "compression") ?? "", w * h) : throw new InvalidDataException("Speichere die Karte in Tiled als CSV.")));
        }
        return (w, h, Zahl(A(m, "tilewidth")), Zahl(A(m, "tileheight")), Sortiert(saetze), ebenen, m.Descendants("objectgroup").Any(g => g.Parent?.Name.LocalName != "tile" && g.HasElements));
    }
    static List<Satz> Sortiert(List<Satz> s) => [.. s.OrderBy(x => x.Erste)];
    static Satz SatzXml(XElement t, int erste)
    {
        string? A(XElement e, string n) => (string?)e.Attribute(n);
        var s = new Satz { Erste = erste, Name = A(t, "name") ?? "", Breite = Zahl(A(t, "tilewidth")), Hoehe = Zahl(A(t, "tileheight")), Spalten = Zahl(A(t, "columns")), Rand = Zahl(A(t, "margin")), Abstand = Zahl(A(t, "spacing")), Bild = A(t.Element("image") ?? new("x"), "source") ?? "" };
        foreach (var k in t.Elements("tile"))
            if (k.Element("objectgroup")?.HasElements == true || k.Descendants("property").Any(p => FestName(A(p, "name") ?? "") && (A(p, "value") ?? "true") is "true" or "1")) s.Fest.Add(Zahl(A(k, "id")));
        PruefeSatz(s); return s;
    }
    static Satz Extern(string quelle, Func<string, byte[]?> leser, int erste)
    {
        var n = Dateiname(quelle); var d = leser(n) ?? throw new InvalidDataException($"Der Kachelsatz „{n}“ liegt nicht neben der Karte.");
        if (d.Length > MaxKarteBytes) throw new InvalidDataException("Der Kachelsatz ist größer als 5 MB.");
        return IstXml(d) ? SatzXml(Xml(d, "tileset"), erste) : SatzJson(Json(d), erste);
    }

    static JsonObject Json(byte[] d)
    {
        try { return JsonNode.Parse(d.AsSpan().StartsWith((byte[])[0xEF, 0xBB, 0xBF]) ? d.AsSpan(3) : d, null, new() { MaxDepth = 24 }) as JsonObject ?? throw new InvalidDataException("Das ist keine Tiled-Datei."); }
        catch (JsonException) { throw new InvalidDataException("Die Tiled-Datei ist beschädigt oder zu tief verschachtelt."); }
    }
    static int I(JsonObject o, string n, int ersatz = 0) => o[n] is null ? ersatz : o[n] is JsonValue v && v.TryGetValue<int>(out var i) ? i : throw new InvalidDataException("In der Karte steht eine ungültige Zahl.");
    static string S(JsonObject o, string n) => o[n] is JsonValue v && v.TryGetValue<string>(out var t) ? t : "";
    static bool W(JsonObject o, string n, bool ersatz) => o[n] is JsonValue v && v.TryGetValue<bool>(out var b) ? b : ersatz;
    static IEnumerable<JsonObject> Liste(JsonObject o, string n) => (o[n] as JsonArray)?.OfType<JsonObject>() ?? [];
    static Satz SatzJson(JsonObject t, int erste)
    {
        var s = new Satz { Erste = erste, Name = S(t, "name"), Breite = I(t, "tilewidth"), Hoehe = I(t, "tileheight"), Spalten = I(t, "columns"), Rand = I(t, "margin"), Abstand = I(t, "spacing"), Bild = S(t, "image") };
        foreach (var k in Liste(t, "tiles"))
            if (k["objectgroup"] is JsonObject g && Liste(g, "objects").Any() || Liste(k, "properties").Any(p => FestName(S(p, "name")) && W(p, "value", false))) s.Fest.Add(I(k, "id"));
        PruefeSatz(s); return s;
    }
    static (int, int, int, int, List<Satz>, List<Ebene>, bool) Tmj(byte[] d, Func<string, byte[]?> leser)
    {
        var m = Json(d);
        if (m["layers"] is not JsonArray || m["tilesets"] is not JsonArray) throw new InvalidDataException("Das ist keine Tiled-Karte.");
        if (S(m, "orientation") is not ("" or "orthogonal")) throw new InvalidDataException("Nur rechtwinklige Karten gehen, keine schrägen oder sechseckigen.");
        if (W(m, "infinite", false)) throw new InvalidDataException("Endlose Karten gehen nicht. Schalte „Unendlich“ in Tiled aus.");
        int w = I(m, "width"), h = I(m, "height"); Groesse(w, h);
        var saetze = new List<Satz>();
        foreach (var t in Liste(m, "tilesets")) { if (saetze.Count == 32) throw new InvalidDataException("Mehr als 32 Kachelsätze gehen nicht."); saetze.Add(S(t, "source") is { Length: > 0 } q ? Extern(q, leser, I(t, "firstgid")) : SatzJson(t, I(t, "firstgid"))); }
        var ebenen = new List<Ebene>(); var objekte = false;
        void Rein(IEnumerable<JsonObject> liste)
        {
            foreach (var l in liste)
            {
                if (S(l, "type") == "group") { Rein(Liste(l, "layers")); continue; }
                if (S(l, "type") == "objectgroup") { objekte |= Liste(l, "objects").Any(); continue; }
                if (S(l, "type") != "tilelayer" || !W(l, "visible", true)) continue;
                if (ebenen.Count == 16) throw new InvalidDataException("Mehr als 16 Ebenen gehen nicht.");
                if (I(l, "width", w) != w || I(l, "height", h) != h) throw new InvalidDataException("Eine Ebene ist anders groß als die Karte.");
                uint[] f = l["data"] is JsonArray a
                    ? a.Count == w * h ? [.. a.Select(x => x is JsonValue v && v.TryGetValue<uint>(out var u) ? u : throw new InvalidDataException("Die Kacheldaten der Karte sind beschädigt."))] : throw new InvalidDataException("Der Karte fehlen Kacheln.")
                    : Daten(S(l, "data"), S(l, "encoding"), S(l, "compression"), w * h);
                ebenen.Add(new(Kurz(S(l, "name"), "Ebene"), f));
            }
        }
        Rein(Liste(m, "layers"));
        return (w, h, I(m, "tilewidth"), I(m, "tileheight"), Sortiert(saetze), ebenen, objekte);
    }
}
