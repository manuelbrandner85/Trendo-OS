using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace Trendo.Core.Business.Produktfoto;

// ===================== T-0820c STUDIO-PRODUCTPHOTO-01 „Produktfotos für Shops“ (Etappe 0.9.138 Business & Geld) =====================
// Clean-Room nach der Arbeitsweise von Photoroom, remove.bg, Pixelcut, Claid.ai und Adobe Express (nur öffentlich beschrieben, kein Code, keine Grafiken):
// Motiv freistellen (lokal: einfarbiger Hintergrund über Randfüllung oder KI-Modell U²-Net/IS-Net, Apache-2.0), weißer oder eigener Hintergrund, Schatten,
// Zuschnitt auf Shop-Vorgaben mit Stand und Quelle, Stapel, vorher/nachher, Export PNG und JPG, Prüfung des Ergebnisses gegen die Vorgabe.
// Dieser Kern rechnet auf RGBA-Puffern (ohne Grafikbibliothek) – Laden und Speichern der Bilddateien macht die Oberfläche mit SkiaSharp.

/// <summary>Bild als RGBA-Puffer (8 Bit je Kanal, nicht vormultipliziert), Zeile für Zeile.</summary>
public sealed class Rgba
{
    public int W { get; }
    public int H { get; }
    public byte[] Px { get; }
    public Rgba(int w, int h, byte[]? px = null)
    {
        if (w <= 0 || h <= 0) throw new ArgumentException("Bildgröße muss größer als 0 sein.");
        if ((long)w * h > 100_000_000) throw new InvalidDataException("Das Bild ist zu groß (höchstens 100 Megapixel).");
        W = w; H = h; Px = px ?? new byte[w * h * 4];
        if (Px.Length != w * h * 4) throw new ArgumentException("Pixelpuffer passt nicht zur Größe.");
    }
    public static Rgba Fill(int w, int h, byte r, byte g, byte b, byte a = 255)
    {
        var img = new Rgba(w, h);
        for (var i = 0; i < img.Px.Length; i += 4) { img.Px[i] = r; img.Px[i + 1] = g; img.Px[i + 2] = b; img.Px[i + 3] = a; }
        return img;
    }
    public (byte R, byte G, byte B, byte A) At(int x, int y) { var i = (y * W + x) * 4; return (Px[i], Px[i + 1], Px[i + 2], Px[i + 3]); }
}

/// <summary>Shop-Vorgabe. <paramref name="Fuellung"/>: Anteil der längeren Bildseite, den das Motiv einnimmt. <paramref name="WeissPflicht"/>: reinweißer Hintergrund
/// ist Pflicht (Prüfung schlägt sonst fehl). Werte mit <paramref name="Quelle"/> und <paramref name="Stand"/> (Abruf).</summary>
public sealed record ShopVorgabe(string Id, string Name, int Breite, int Hoehe, string Hintergrund, double Fuellung, string Format, int MinKante, int MaxKante, long MaxBytes,
    bool WeissPflicht, string Hinweis, string Quelle, string Stand);

/// <summary>Einstellungen der Verarbeitung (aus dem Dokument).</summary>
public sealed class FotoEinstellung
{
    public string Vorgabe { get; set; } = "amazon";
    /// <summary>„#FFFFFF“, eigene Farbe „#RRGGBB“ oder „transparent“ (nur PNG).</summary>
    public string Hintergrund { get; set; } = "#FFFFFF";
    /// <summary>kein, weich (Schlagschatten), boden (Kontaktschatten).</summary>
    public string Schatten { get; set; } = "boden";
    /// <summary>Deckkraft des Schattens 0–100.</summary>
    public int SchattenStaerke { get; set; } = 35;
    /// <summary>0 = Wert der Vorgabe, sonst Anteil in Prozent (50–94; ältere Werte bis 98 gelten als 94, T-0820i).</summary>
    public int Fuellung { get; set; }
    /// <summary>rand (einfarbiger Hintergrund, ohne KI), ki-schnell (U²-Net klein), ki-genau (IS-Net).</summary>
    public string Methode { get; set; } = "rand";
    /// <summary>Farbabstand für „rand“ (0–255).</summary>
    public int Toleranz { get; set; } = 40;
    /// <summary>Nur bei „eigen“: Breite und Höhe.</summary>
    public int EigenBreite { get; set; } = 1600;
    public int EigenHoehe { get; set; } = 1600;
    public string EigenFormat { get; set; } = "png";
    public int Qualitaet { get; set; } = 92;
}

public sealed class FotoPosten
{
    public string Id { get; set; } = "";
    public string Quelle { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>offen, fertig, fehler.</summary>
    public string Status { get; set; } = "offen";
    public string Meldung { get; set; } = "";
    /// <summary>Letzte gespeicherte Ausgabe (Pfad).</summary>
    public string Ergebnis { get; set; } = "";
    /// <summary>Bildbeschreibung (Alternativtext) für den Shop.</summary>
    public string AltText { get; set; } = "";
    /// <summary>Vorschlag für den Dateinamen (ohne Endung).</summary>
    public string DateiName { get; set; } = "";
}

public sealed class FotoDaten
{
    public FotoEinstellung Einstellung { get; set; } = new();
    public List<FotoPosten> Bilder { get; set; } = [];
    public string Auswahl { get; set; } = "";
    public string Ausgabe { get; set; } = "";
}

public sealed record FotoBefund(string Text, bool Fehler);

public static class Produktfoto
{
    public const string Stand = "06.12.2026";
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>Shop-Vorgaben (Abruf 06.12.2026). P = Pflicht laut Anbieter, E = Empfehlung; „Sekundärquelle“ = nicht offiziell bestätigt.</summary>
    public static readonly IReadOnlyList<ShopVorgabe> Vorgaben =
    [
        new("amazon", "Amazon Hauptbild", 2000, 2000, "#FFFFFF", 0.85, "jpg", 1000, 10000, 10_000_000, true,
            "Hauptbild: reinweißer Hintergrund (RGB 255/255/255) ist Pflicht. Das Produkt soll etwa 85 % des Bildes füllen; ab 1000 px längster Seite ist Zoom möglich.",
            "Weiß: Seller-Central-Hilfe (laut Suchauszug, Seite ohne Anmeldung nicht lesbar). 85 %, 1000 px, 10000 px: Sekundärquellen, nicht offiziell bestätigt", Stand),
        new("ebay", "eBay", 1600, 1600, "#FFFFFF", 0.8, "jpg", 500, 9000, 12_000_000, false,
            "Mindestens 500 × 500 px (Pflicht), empfohlen etwa 1600 × 1600 px, höchstens 12 MB je Foto; neutraler, am besten weißer Hintergrund (Empfehlung).",
            "offiziell: eBay-Hilfe „Add pictures“ (ebay.com/help, id 4148)", Stand),
        new("etsy", "Etsy", 2000, 2000, "#FFFFFF", 0.8, "jpg", 2000, 10000, 1_000_000, false,
            "Mindestens 2000 px Breite und Höhe (Empfehlung), Datei unter 1 MB (Empfehlung). Pflicht laut Etsy: mindestens ein unbearbeitetes Foto des echten Artikels vor echtem Hintergrund – das Original also mit hochladen.",
            "offiziell: Etsy-Hilfe Artikel 115015663347", Stand),
        new("shopify", "Eigener Shop (Shopify)", 2048, 2048, "#FFFFFF", 0.8, "png", 0, 5000, 20_000_000, false,
            "Empfohlen 2048 × 2048 px quadratisch, höchstens 5000 × 5000 px (25 Megapixel) und 20 MB; PNG bevorzugt.",
            "offiziell: Shopify-Hilfe „Product media types“", Stand),
        new("eigen", "Eigene Vorgabe", 1600, 1600, "", 0.8, "png", 0, 10000, 0, false,
            "Größe, Hintergrund und Format frei wählbar.", "eigene Angabe", Stand),
    ];

    public static ShopVorgabe VorgabeOf(string id) => Vorgaben.FirstOrDefault(v => v.Id == id) ?? Vorgaben[0];

    /// <summary>T-0820i: Höchste Füllung in Prozent. Darüber stünde das Motiv (mit Schatten) fast bündig am Rand.</summary>
    public const int FuellungMax = 94;

    /// <summary>T-0820i: Mindestabstand von Motiv und Schatten zu jeder Bildkante, als Anteil der jeweiligen Bildseite. Das Produkt steht nie bündig am Rand.</summary>
    public const double RandMin = 0.03;

    /// <summary>Wirksame Vorgabe: bei „eigen“ die eigenen Maße und das eigene Format; Füllung ggf. überschrieben.</summary>
    public static ShopVorgabe Wirksam(FotoEinstellung e)
    {
        var v = VorgabeOf(e.Vorgabe);
        if (v.Id == "eigen") v = v with { Breite = Math.Clamp(e.EigenBreite, 100, 10000), Hoehe = Math.Clamp(e.EigenHoehe, 100, 10000), Format = e.EigenFormat == "jpg" ? "jpg" : "png" };
        if (e.Fuellung is >= 50 and <= 98) v = v with { Fuellung = Math.Min(e.Fuellung, FuellungMax) / 100.0 }; // ältere Dokumente mit 95–98 % gelten als 94 %
        return v;
    }

    /// <summary>Hintergrundfarbe als RGBA; „transparent“ nur bei PNG (JPG bekommt dann Weiß). Pflicht-Weiß der Vorgabe gewinnt immer.</summary>
    public static (byte R, byte G, byte B, byte A) HintergrundFarbe(FotoEinstellung e, ShopVorgabe v)
    {
        if (v.WeissPflicht) return (255, 255, 255, 255);
        var h = (e.Hintergrund ?? "").Trim();
        if (h.Equals("transparent", StringComparison.OrdinalIgnoreCase)) return v.Format == "png" ? ((byte)255, (byte)255, (byte)255, (byte)0) : ((byte)255, (byte)255, (byte)255, (byte)255);
        var (r, g, b) = Sys.Colors.ParseHex(h.Length == 0 ? "#FFFFFF" : h);
        return (r, g, b, 255);
    }

    // ---------- Dokument ----------

    public static JsonObject Neu() => BizJson.To(new FotoDaten());
    public static FotoDaten Lesen(JsonObject d) => BizJson.From<FotoDaten>(d);
    public static void Schreiben(JsonObject data, FotoDaten s)
    {
        var n = BizJson.To(s); data.Clear();
        foreach (var (k, v) in n.ToList()) { n.Remove(k); data[k] = v; }
    }

    public static readonly string[] Endungen = [".jpg", ".jpeg", ".png", ".webp", ".bmp"];

    /// <summary>Bilder in den Stapel (doppelte Pfade werden übersprungen). Rückgabe: wie viele neu.</summary>
    public static int Hinzufuegen(FotoDaten s, IEnumerable<string> files)
    {
        var n = 0;
        foreach (var f in files)
        {
            if (!Endungen.Contains(Path.GetExtension(f ?? "").ToLowerInvariant())) throw new InvalidDataException($"„{Path.GetFileName(f)}“ ist kein Foto (JPG, PNG, WEBP, BMP).");
            // T-0820k (W3): nur Fotos auf diesem PC – kein Netzwerkpfad, kein Netzlaufwerk, kein „..“
            if (SichererPfad.Grund(f, Endungen, out var full) is { } grund) throw new InvalidDataException($"„{Path.GetFileName(f)}“: {grund}");
            if (s.Bilder.Any(b => string.Equals(b.Quelle, full, StringComparison.OrdinalIgnoreCase))) continue;
            var p = new FotoPosten { Id = BizJson.NewId("p"), Quelle = full, Name = Path.GetFileNameWithoutExtension(full) };
            s.Bilder.Add(p); s.Auswahl = p.Id; n++;
        }
        return n;
    }

    /// <summary>Ausgabedatei für einen Posten: „&lt;Name&gt;-&lt;vorgabe&gt;.jpg“ (Dateiname aus dem Vorschlag, wenn vorhanden).</summary>
    public static string AusgabeName(FotoPosten p, ShopVorgabe v)
    {
        var baseName = (p.DateiName.Length > 0 ? p.DateiName : p.Name).Trim();
        foreach (var c in Path.GetInvalidFileNameChars()) baseName = baseName.Replace(c, '-');
        if (baseName.Length == 0) baseName = "produkt";
        return baseName + "-" + v.Id + "." + v.Format;
    }

    /// <summary>Dateiname für Shops: klein, Umlaute ausgeschrieben, nur a–z, 0–9 und Bindestrich, höchstens 80 Zeichen („Rote Tasse groß“ → „rote-tasse-gross“).</summary>
    public static string Dateiname(string text)
    {
        var t = (text ?? "").Trim().ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
        var sb = new System.Text.StringBuilder();
        foreach (var c in t.Normalize(System.Text.NormalizationForm.FormD))
        {
            if (c is >= 'a' and <= 'z' or >= '0' and <= '9') sb.Append(c);
            else if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            else if (sb.Length > 0 && sb[^1] != '-') sb.Append('-');
        }
        var s = sb.ToString().Trim('-');
        return s.Length > 80 ? s[..80].TrimEnd('-') : s;
    }

    /// <summary>KI-Fachaktion „bildtext.schreiben“: Bildbeschreibung (Alternativtext) und Dateiname für das gewählte Foto. Prüft statt still zu kürzen.</summary>
    public static FotoPosten BildtextSetzen(FotoDaten s, string alt, string dateiName)
    {
        var p = s.Bilder.FirstOrDefault(b => b.Id == s.Auswahl) ?? s.Bilder.FirstOrDefault() ?? throw new InvalidOperationException("Erst ein Foto in den Stapel legen.");
        alt = System.Text.RegularExpressions.Regex.Replace(alt ?? "", @"\s+", " ").Trim();
        if (alt.Length < 5) throw new InvalidOperationException("Der Bildtext ist zu kurz – beschreibe in einem Satz, was zu sehen ist.");
        if (alt.Length > 250) throw new InvalidOperationException($"Der Bildtext hat {alt.Length} Zeichen – höchstens 250 (Shops kürzen sonst).");
        if (alt.StartsWith("Bild von", StringComparison.OrdinalIgnoreCase) || alt.StartsWith("Foto von", StringComparison.OrdinalIgnoreCase))
            alt = alt[(alt.IndexOf(' ', 5) + 1)..].TrimStart();
        var name = Dateiname(string.IsNullOrWhiteSpace(dateiName) ? alt : dateiName);
        if (name.Length == 0) throw new InvalidOperationException("Aus dem Vorschlag lässt sich kein Dateiname bilden.");
        p.AltText = alt; p.DateiName = name;
        return p;
    }

    // ---------- Freistellen ----------

    /// <summary>Freistellen ohne KI für Fotos auf einfarbigem Hintergrund: vom Bildrand aus alle zusammenhängenden Pixel füllen, die der Randfarbe
    /// (Median des Rands) bis auf <paramref name="toleranz"/> gleichen. Ergebnis: Maske 0 = Hintergrund, 255 = Motiv, Kante 1 px weich.</summary>
    public static byte[] MaskeAusRand(Rgba img, int toleranz)
    {
        int w = img.W, h = img.H; var px = img.Px;
        var rand = new List<(int, int, int)>();
        for (var x = 0; x < w; x++) { rand.Add(Rgb(px, x, 0, w)); rand.Add(Rgb(px, x, h - 1, w)); }
        for (var y = 0; y < h; y++) { rand.Add(Rgb(px, 0, y, w)); rand.Add(Rgb(px, w - 1, y, w)); }
        int Med(Func<(int, int, int), int> f) { var l = rand.Select(f).ToList(); l.Sort(); return l[l.Count / 2]; }
        var (br, bg, bb) = (Med(c => c.Item1), Med(c => c.Item2), Med(c => c.Item3));
        var tol = Math.Clamp(toleranz, 0, 255); var tol2 = tol * tol * 3;
        bool Bg(int i) { var o = i * 4; if (px[o + 3] < 16) return true; int dr = px[o] - br, dg = px[o + 1] - bg, db = px[o + 2] - bb; return dr * dr + dg * dg + db * db <= tol2; }
        var seen = new bool[w * h]; var stack = new Stack<int>();
        void Push(int i) { if (!seen[i] && Bg(i)) { seen[i] = true; stack.Push(i); } }
        for (var x = 0; x < w; x++) { Push(x); Push((h - 1) * w + x); }
        for (var y = 0; y < h; y++) { Push(y * w); Push(y * w + w - 1); }
        while (stack.Count > 0)
        {
            var i = stack.Pop(); int x = i % w, y = i / w;
            if (x > 0) Push(i - 1); if (x < w - 1) Push(i + 1); if (y > 0) Push(i - w); if (y < h - 1) Push(i + w);
        }
        var m = new byte[w * h];
        for (var i = 0; i < m.Length; i++) m[i] = seen[i] ? (byte)0 : (byte)255;
        return Weich(m, w, h, 1);
    }

    static (int, int, int) Rgb(byte[] px, int x, int y, int w) { var o = (y * w + x) * 4; return (px[o], px[o + 1], px[o + 2]); }

    /// <summary>Begrenzungsrahmen der Maske (Werte ≥ <paramref name="schwelle"/>); null, wenn nichts übrig bleibt.</summary>
    public static (int X, int Y, int W, int H)? Rahmen(byte[] m, int w, int h, byte schwelle = 128)
    {
        int x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                if (m[y * w + x] >= schwelle) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        return x1 < 0 ? null : (x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }

    /// <summary>Kastenweichzeichner auf einer 8-Bit-Maske (getrennt nach Zeilen und Spalten, Radius in Pixeln).</summary>
    public static byte[] Weich(byte[] m, int w, int h, int r)
    {
        if (r <= 0) return (byte[])m.Clone();
        var tmp = new int[w * h]; var outp = new byte[w * h]; var d = 2 * r + 1;
        for (var y = 0; y < h; y++)
        {
            var sum = 0; var row = y * w;
            for (var k = -r; k <= r; k++) sum += m[row + Math.Clamp(k, 0, w - 1)];
            for (var x = 0; x < w; x++)
            {
                tmp[row + x] = sum;
                sum += m[row + Math.Min(x + r + 1, w - 1)] - m[row + Math.Max(x - r, 0)];
            }
        }
        for (var x = 0; x < w; x++)
        {
            var sum = 0;
            for (var k = -r; k <= r; k++) sum += tmp[Math.Clamp(k, 0, h - 1) * w + x];
            for (var y = 0; y < h; y++)
            {
                outp[y * w + x] = (byte)Math.Clamp(sum / (d * d), 0, 255);
                sum += tmp[Math.Min(y + r + 1, h - 1) * w + x] - tmp[Math.Max(y - r, 0) * w + x];
            }
        }
        return outp;
    }

    /// <summary>Maske aus einem Graustufenbild der KI (gleich groß wie das Foto) übernehmen; zu kleine Werte (Rauschen) werden 0.</summary>
    public static byte[] MaskeAusGrau(byte[] grau, int w, int h)
    {
        if (grau.Length != w * h) throw new InvalidDataException("Die Maske der KI hat nicht die Größe des Fotos.");
        var m = new byte[grau.Length];
        for (var i = 0; i < m.Length; i++) m[i] = grau[i] < 8 ? (byte)0 : grau[i];
        return m;
    }

    // ---------- Zusammensetzen ----------

    /// <summary>Freigestelltes Motiv auf die Vorgabe setzen: Motiv (Rahmen der Maske) so groß, dass seine längere Seite <c>Fuellung</c> der
    /// passenden Bildseite einnimmt, mittig; Hintergrund aus der Einstellung; Schatten „weich“ (versetzt, weichgezeichnet) oder „boden“ (Ellipse unter dem Motiv).
    /// T-0820i: Motiv und sichtbarer Schatten halten zu jeder Kante mindestens <see cref="RandMin"/> Abstand (<see cref="Einpassen"/>).</summary>
    public static Rgba Zusammensetzen(Rgba foto, byte[] maske, FotoEinstellung e)
    {
        var v = Wirksam(e);
        if (maske.Length != foto.W * foto.H) throw new ArgumentException("Maske und Foto sind nicht gleich groß.");
        var box = Rahmen(maske, foto.W, foto.H) ?? throw new InvalidOperationException("Im Foto wurde kein Motiv gefunden – bei „Einfarbiger Hintergrund“ die Toleranz kleiner stellen oder das KI-Freistellen wählen.");
        int W = v.Breite, H = v.Hoehe;
        var (scale, sw, sh, ox, oy) = Einpassen(box.W, box.H, W, H, v.Fuellung, e.Schatten, Math.Clamp(e.SchattenStaerke, 0, 100) / 100f);
        // Motiv mit Alpha skaliert (bilinear)
        var mot = new float[sw * sh * 4];
        for (var y = 0; y < sh; y++)
        {
            var fy = box.Y + (y + 0.5) / scale - 0.5;
            for (var x = 0; x < sw; x++)
            {
                var fx = box.X + (x + 0.5) / scale - 0.5;
                Sample(foto, maske, fx, fy, out var r, out var g, out var b, out var a);
                var o = (y * sw + x) * 4; mot[o] = r; mot[o + 1] = g; mot[o + 2] = b; mot[o + 3] = a;
            }
        }
        var (br, bgc, bb, ba) = HintergrundFarbe(e, v);
        var outp = Rgba.Fill(W, H, br, bgc, bb, ba);
        // Schatten
        var alpha = Math.Clamp(e.SchattenStaerke, 0, 100) / 100f;
        if (e.Schatten != "kein" && alpha > 0)
        {
            var sm = new byte[W * H];
            if (e.Schatten == "weich")
            {
                int dx = (int)Math.Round(W * 0.012), dy = (int)Math.Round(H * 0.018);
                for (var y = 0; y < sh; y++) for (var x = 0; x < sw; x++)
                {
                    int tx = ox + x + dx, ty = oy + y + dy; if (tx < 0 || ty < 0 || tx >= W || ty >= H) continue;
                    sm[ty * W + tx] = (byte)Math.Clamp(mot[(y * sw + x) * 4 + 3], 0, 255);
                }
                sm = Weich(Weich(sm, W, H, Math.Max(2, W / 120)), W, H, Math.Max(2, W / 120));
            }
            else
            {
                double cx = ox + sw / 2.0, cy = oy + sh - Math.Max(2, sh * 0.01), rx = sw * 0.46, ry = Math.Max(3, Math.Min(sh * 0.06, H * 0.03));
                for (var y = (int)Math.Max(0, cy - ry * 1.6); y < Math.Min(H, cy + ry * 1.6); y++)
                    for (var x = (int)Math.Max(0, cx - rx * 1.2); x < Math.Min(W, cx + rx * 1.2); x++)
                    {
                        var q = Math.Pow((x - cx) / rx, 2) + Math.Pow((y - cy) / ry, 2);
                        if (q < 1.6) sm[y * W + x] = (byte)Math.Clamp(255 * Math.Exp(-2.2 * q), 0, 255);
                    }
                sm = Weich(sm, W, H, Math.Max(1, W / 300));
            }
            // Schatten nie an den Rand: äußere 1 % bleibt Hintergrund (Pflicht-Weiß am Rand)
            var keep = Math.Max(2, Math.Min(W, H) / 100);
            for (var y = 0; y < H; y++) for (var x = 0; x < W; x++)
            {
                var s = sm[y * W + x]; if (s == 0) continue;
                if (x < keep || y < keep || x >= W - keep || y >= H - keep) continue;
                var a = s / 255f * alpha; var o = (y * W + x) * 4;
                outp.Px[o] = (byte)(outp.Px[o] * (1 - a)); outp.Px[o + 1] = (byte)(outp.Px[o + 1] * (1 - a)); outp.Px[o + 2] = (byte)(outp.Px[o + 2] * (1 - a));
                outp.Px[o + 3] = (byte)Math.Max(outp.Px[o + 3], (byte)(255 * a));
            }
        }
        // Motiv darüber (Alpha-Mischung)
        for (var y = 0; y < sh; y++)
        {
            var ty = oy + y; if (ty < 0 || ty >= H) continue;
            for (var x = 0; x < sw; x++)
            {
                var tx = ox + x; if (tx < 0 || tx >= W) continue;
                var s = (y * sw + x) * 4; var a = mot[s + 3] / 255f; if (a <= 0) continue;
                var o = (ty * W + tx) * 4; var da = outp.Px[o + 3] / 255f; var oa = a + da * (1 - a);
                for (var c = 0; c < 3; c++)
                {
                    var val = oa <= 0 ? 0 : (mot[s + c] * a + outp.Px[o + c] * da * (1 - a)) / oa;
                    outp.Px[o + c] = (byte)Math.Clamp(Math.Round(val), 0, 255);
                }
                outp.Px[o + 3] = (byte)Math.Clamp(Math.Round(oa * 255), 0, 255);
            }
        }
        return outp;
    }

    /// <summary>T-0820i: Sichtbare Ausdehnung des Schattens über das Motiv hinaus (links, oben, rechts, unten in Pixeln) – dieselben Formeln wie beim Zeichnen.
    /// „Sichtbar“ heißt: mindestens 8 von 255 Stufen dunkler als der Hintergrund.</summary>
    public static (double L, double T, double R, double B) SchattenRand(int sw, int sh, int W, int H, string schatten, float staerke)
    {
        if (schatten == "kein" || staerke <= 0) return (0, 0, 0, 0);
        if (schatten == "weich")
        {
            double dx = Math.Round(W * 0.012), dy = Math.Round(H * 0.018), r = 2 * Math.Max(2, W / 120); // zweimal weichgezeichnet
            return (Math.Max(0, r - dx), Math.Max(0, r - dy), dx + r, dy + r);
        }
        // „boden“: Ellipse exp(-2.2 q), sichtbar bis q = ln(255 · Stärke / 8) / 2.2
        var qv = Math.Clamp(Math.Log(255 * staerke / 8.0) / 2.2, 0, 1.6);
        double rx = sw * 0.46, ry = Math.Max(3, Math.Min(sh * 0.06, H * 0.03)), blur = Math.Max(1, W / 300);
        var seit = Math.Max(0, rx * Math.Sqrt(qv) + blur - sw / 2.0);
        var unten = Math.Max(0, -Math.Max(2, sh * 0.01) + ry * Math.Sqrt(qv) + blur);
        return (seit, 0, seit, unten);
    }

    /// <summary>T-0820i: Größe und Lage des Motivs. Erst füllt die längere Seite <paramref name="fuellung"/> der Bildseite (Shop-Vorgabe), mittig.
    /// Ragen Motiv oder Schatten dann näher als <see cref="RandMin"/> an eine Kante, wird erst verschoben und, wenn das nicht reicht, verkleinert.
    /// Ergebnis: Maßstab, Motivgröße und linke obere Ecke im Zielbild.</summary>
    public static (double Scale, int Sw, int Sh, int Ox, int Oy) Einpassen(int boxW, int boxH, int W, int H, double fuellung, string schatten, float staerke)
    {
        if (boxW <= 0 || boxH <= 0) throw new ArgumentException("Leerer Motivrahmen.");
        double mx = Math.Ceiling(W * RandMin), my = Math.Ceiling(H * RandMin);
        var scale = Math.Min(W * Math.Min(fuellung, FuellungMax / 100.0) / boxW, H * Math.Min(fuellung, FuellungMax / 100.0) / boxH);
        for (var i = 0; i < 8; i++)
        {
            double sw0 = boxW * scale, sh0 = boxH * scale;
            var (l, t, r, b) = SchattenRand((int)Math.Round(sw0), (int)Math.Round(sh0), W, H, schatten, staerke);
            double needW = l + sw0 + r, needH = t + sh0 + b, availW = W - 2 * mx, availH = H - 2 * my;
            if (needW <= availW + 0.5 && needH <= availH + 0.5) break;
            scale *= Math.Min(availW / needW, availH / needH) * 0.999;
        }
        int sw = Math.Max(1, (int)Math.Round(boxW * scale)), sh = Math.Max(1, (int)Math.Round(boxH * scale));
        int ox = (W - sw) / 2, oy = (H - sh) / 2;
        var (sl, st, sr, sb) = SchattenRand(sw, sh, W, H, schatten, staerke);
        // verschieben, falls der Schatten an einer Seite über den Mindestabstand ragt (das Motiv selbst bleibt so mittig wie möglich)
        if (ox + sw + sr > W - mx) ox = (int)Math.Floor(W - mx - sw - sr);
        if (ox - sl < mx) ox = (int)Math.Ceiling(mx + sl);
        if (oy + sh + sb > H - my) oy = (int)Math.Floor(H - my - sh - sb);
        if (oy - st < my) oy = (int)Math.Ceiling(my + st);
        return (scale, sw, sh, ox, oy);
    }

    static void Sample(Rgba img, byte[] m, double fx, double fy, out float r, out float g, out float b, out float a)
    {
        int w = img.W, h = img.H;
        fx = Math.Clamp(fx, 0, w - 1); fy = Math.Clamp(fy, 0, h - 1);
        int x0 = (int)fx, y0 = (int)fy, x1 = Math.Min(x0 + 1, w - 1), y1 = Math.Min(y0 + 1, h - 1);
        float tx = (float)(fx - x0), ty = (float)(fy - y0);
        float R = 0, G = 0, B = 0, A = 0;
        void Add(int x, int y, float wgt)
        {
            var o = (y * w + x) * 4; var ma = m[y * w + x] / 255f * (img.Px[o + 3] / 255f) * wgt;
            R += img.Px[o] * ma; G += img.Px[o + 1] * ma; B += img.Px[o + 2] * ma; A += ma;
        }
        Add(x0, y0, (1 - tx) * (1 - ty)); Add(x1, y0, tx * (1 - ty)); Add(x0, y1, (1 - tx) * ty); Add(x1, y1, tx * ty);
        if (A > 0) { r = R / A; g = G / A; b = B / A; } else { r = g = b = 0; }
        a = A * 255f;
    }

    // ---------- Prüfen ----------

    /// <summary>Ergebnis gegen die Vorgabe prüfen: Größe, Mindest- und Höchstkante, reinweißer Rand (wo Pflicht), Füllung des Motivs, Dateigröße.</summary>
    public static IReadOnlyList<FotoBefund> Pruefen(Rgba bild, ShopVorgabe v, long bytes = 0, (byte R, byte G, byte B, byte A)? hg = null)
    {
        var r = new List<FotoBefund>();
        if (bild.W != v.Breite || bild.H != v.Hoehe) r.Add(new($"Größe {bild.W} × {bild.H} statt {v.Breite} × {v.Hoehe}.", true));
        else r.Add(new($"Größe {bild.W} × {bild.H} px.", false));
        if (v.MinKante > 0 && Math.Min(bild.W, bild.H) < v.MinKante) r.Add(new($"Kürzere Seite {Math.Min(bild.W, bild.H)} px – mindestens {v.MinKante} px.", true));
        if (v.MaxKante > 0 && Math.Max(bild.W, bild.H) > v.MaxKante) r.Add(new($"Längere Seite {Math.Max(bild.W, bild.H)} px – höchstens {v.MaxKante} px.", true));
        var weissRand = Rand(bild).All(p => p is (255, 255, 255, 255));
        if (v.WeissPflicht) r.Add(weissRand ? new("Rand reinweiß (RGB 255/255/255).", false) : new("Der Rand ist nicht reinweiß – für das Hauptbild Pflicht.", true));
        var bgc = hg ?? (Rand(bild).GroupBy(p => p).OrderByDescending(g => g.Count()).First().Key);
        var box = RahmenOhne(bild, bgc);
        if (box is null) r.Add(new("Kein Motiv im Bild.", true));
        else
        {
            var f = Math.Max((double)box.Value.W / bild.W, (double)box.Value.H / bild.H);
            r.Add(f + 0.02 < v.Fuellung ? new($"Motiv füllt {f * 100:0} % – Ziel {v.Fuellung * 100:0} %.", v.WeissPflicht) : new($"Motiv füllt {f * 100:0} % des Bildes.", false));
        }
        if (bytes > 0 && v.MaxBytes > 0)
            r.Add(bytes > v.MaxBytes ? new($"Datei {Mb(bytes)} – höchstens {Mb(v.MaxBytes)}.", v.Id != "etsy") : new($"Datei {Mb(bytes)}.", false));
        return r;
    }

    static string Mb(long b) => (b / 1_000_000.0).ToString("0.0#", De) + " MB";

    static IEnumerable<(byte, byte, byte, byte)> Rand(Rgba b)
    {
        for (var x = 0; x < b.W; x++) { yield return b.At(x, 0); yield return b.At(x, b.H - 1); }
        for (var y = 1; y < b.H - 1; y++) { yield return b.At(0, y); yield return b.At(b.W - 1, y); }
    }

    /// <summary>Rahmen aller Pixel, die sich deutlich vom Hintergrund unterscheiden (Summe der Farbabstände &gt; 135; ein dunkler Schatten kann mitzählen).</summary>
    public static (int X, int Y, int W, int H)? RahmenOhne(Rgba b, (byte R, byte G, byte B, byte A) hg)
    {
        var m = new byte[b.W * b.H];
        for (var i = 0; i < m.Length; i++)
        {
            var o = i * 4; int dr = b.Px[o] - hg.R, dg = b.Px[o + 1] - hg.G, db = b.Px[o + 2] - hg.B, da = b.Px[o + 3] - hg.A;
            m[i] = Math.Abs(dr) + Math.Abs(dg) + Math.Abs(db) + Math.Abs(da) > 135 ? (byte)255 : (byte)0;
        }
        return Rahmen(m, b.W, b.H);
    }

    public static string Sha256(string file) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
}
