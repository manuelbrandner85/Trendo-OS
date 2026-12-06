using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Kreativ;

namespace Trendo.Core.Business.Gestalten;

/// <summary>Ein Befund der Prüfung einer Verkaufsseite oder eines Newsletters: „Fehler“ (verhindert Übergabe/Versand) oder „Hinweis“.</summary>
public sealed record GestaltBefund(string Stufe, string Text, string Block = "");

/// <summary>T-0820b: gemeinsame Hilfen der Gestalten-Studios – sicheres HTML, erlaubte Links, Farben aus einem Logo, Kontrast.</summary>
public static partial class GestaltenKit
{
    /// <summary>Text für HTML: nur &amp; &lt; &gt; " ' maskiert – Umlaute bleiben lesbar (die Seite ist UTF-8), statt zu Zahlen-Entitäten zu werden.</summary>
    public static string Esc(string? s) => (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;");

    /// <summary>Nur sichere Ziele für Links: https/http, mailto, tel oder ein Sprung auf der Seite (#…). Alles andere (javascript:, data:, Dateipfade) → null.</summary>
    public static string? SafeLink(string? link)
    {
        var l = (link ?? "").Trim();
        if (l.Length == 0 || l.Length > 2000) return null;
        if (l.StartsWith('#')) return Regex.IsMatch(l, @"^#[A-Za-z][\w-]*$") ? l : null;
        if (Regex.IsMatch(l, @"^mailto:[^@\s<>""]+@[^@\s<>""]+\.[A-Za-z]{2,}(\?[^\s<>""]*)?$", RegexOptions.IgnoreCase)) return l;
        if (Regex.IsMatch(l, @"^tel:\+?[0-9 ()/-]{3,30}$", RegexOptions.IgnoreCase)) return l.Replace(" ", "");
        return Uri.TryCreate(l, UriKind.Absolute, out var u) && u.Scheme is "https" or "http" && !l.Contains('"') && !l.Contains('<') ? u.AbsoluteUri : null;
    }

    public static bool IstFarbe(string? c) => c is not null && LogoKit.IsHex(c);
    public static double Kontrast(string a, string b) => LogoKit.Contrast(a, b);
    /// <summary>Gut lesbare Schrift (dunkel oder hell) auf einer Fläche.</summary>
    public static string SchriftAuf(string flaeche) => Kontrast(flaeche, "#FFFFFF") >= Kontrast(flaeche, "#111827") ? "#FFFFFF" : "#111827";

    /// <summary>Zwei Markenfarben aus den Bildpunkten eines Logos: häufigste kräftige Farbe = Hauptfarbe, die nächste deutlich andere = Akzent.
    /// Fast Weiß, fast Schwarz, Grau und Durchsichtiges zählen nicht. Liefert null, wenn das Logo keine Farbe hat.</summary>
    public static (string Haupt, string Akzent)? FarbenAusBildpunkten(IEnumerable<(byte R, byte G, byte B, byte A)> px)
    {
        var buckets = new Dictionary<int, (long N, long R, long G, long B)>();
        foreach (var (r, g, b, a) in px)
        {
            if (a < 128) continue;
            var max = Math.Max(r, Math.Max(g, b)); var min = Math.Min(r, Math.Min(g, b));
            if (max < 35 || min > 225 || max - min < 28) continue; // schwarz, weiß, grau
            var k = (r >> 4) << 8 | (g >> 4) << 4 | (b >> 4);
            var c = buckets.GetValueOrDefault(k);
            buckets[k] = (c.N + 1, c.R + r, c.G + g, c.B + b);
        }
        var order = buckets.Values.OrderByDescending(v => v.N).Select(v => VectorKit.Hex((int)(v.R / v.N), (int)(v.G / v.N), (int)(v.B / v.N))).ToList();
        if (order.Count == 0) return null;
        var haupt = order[0];
        var akzent = order.Skip(1).FirstOrDefault(c => Abstand(c, haupt) > 90) ?? VectorKit.Mix(haupt, "#FFFFFF", 0.55);
        return (haupt, akzent);
    }

    /// <summary>Farben aus einem Vektor-Logo (SVG aus „Logos &amp; Marken“): Füllfarben nach Fläche gewichtet.</summary>
    public static (string Haupt, string Akzent)? FarbenAusVektor(VDoc v)
    {
        var px = new List<(byte, byte, byte, byte)>();
        foreach (var s in v.Shapes)
            foreach (var c in new[] { s.Fill, s.Fill2, s.Stroke }.Where(VectorKit.IsColor))
            {
                var (r, g, b) = VectorKit.Rgb(c);
                var n = (int)Math.Clamp(s.W * s.H / 100, 1, 5000);
                for (var i = 0; i < n; i++) px.Add(((byte)r, (byte)g, (byte)b, 255));
            }
        return FarbenAusBildpunkten(px);
    }

    static double Abstand(string a, string b) { var (r1, g1, b1) = VectorKit.Rgb(a); var (r2, g2, b2) = VectorKit.Rgb(b); return Math.Sqrt((r1 - r2) * (r1 - r2) + (g1 - g2) * (g1 - g2) + (b1 - b2) * (b1 - b2)); }

    /// <summary>Annäherung, wie ein E-Mail-Programm im Dunkelmodus eine Farbe umstellt (helle Flächen werden dunkel, dunkle Schrift hell). Nur Vorschau –
    /// jedes Programm macht es anders.</summary>
    public static string Dunkel(string hex)
    {
        if (!IstFarbe(hex)) return hex;
        var (r, g, b) = VectorKit.Rgb(hex);
        double R = r / 255.0, G = g / 255.0, B = b / 255.0;
        var max = Math.Max(R, Math.Max(G, B)); var min = Math.Min(R, Math.Min(G, B)); var l = (max + min) / 2;
        if (l > 0.35 && l < 0.65 && max - min > 0.25) return hex; // kräftige Mittelfarben bleiben meist
        var neu = 1 - l * 0.88; // hell ↔ dunkel
        var k = neu / Math.Max(0.001, l);
        int C(double v) => (int)Math.Round(Math.Clamp(l < 0.001 ? neu : v * k, 0, 1) * 255);
        return l < 0.001 ? VectorKit.Hex(C(0), C(0), C(0)) : VectorKit.Hex(C(R), C(G), C(B));
    }

    static string S(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";
    public static string Feld(JsonObject o, string k) => S(o[k]);
    public static string NeueId(string vorsilbe) => vorsilbe + "-" + Guid.NewGuid().ToString("N")[..8];
    /// <summary>Zeilen eines Textfelds ohne leere Zeilen.</summary>
    public static List<string> Zeilen(string t) => (t ?? "").Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
}
