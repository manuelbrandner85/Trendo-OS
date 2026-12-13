using System.Text;
using PdfSharp.Drawing;

namespace Trendo.Core.Sys;

/// <summary>T-0829a2: gemeinsame Helfer für gesetzten Text in PDFs – Ersatzschrift für Zeichen, die der gewählten Schrift fehlen (Emoji, Japanisch …), und Trennen überlanger Wörter in einem Durchgang.</summary>
public static class Schriftsatz
{
    /// <summary>Reihenfolge der Ersatzschriften; alle gehören zu Windows. Emoji kommen aus „Segoe UI Symbol“ und sind deshalb einfarbig.</summary>
    static readonly string[] Ersatz = ["Segoe UI", "Segoe UI Symbol", "Yu Gothic", "Microsoft YaHei", "Malgun Gothic"];

    /// <summary>Zeichen ohne eigenes Bild (Variantenwähler, Verbinder, Steuerzeichen) – sie brauchen keine Schrift.</summary>
    static bool Unsichtbar(int z) => z is < 32 or (>= 0x7F and < 0xA0) or (>= 0x200B and <= 0x200F) or 0x2060 or 0xFEFF or (>= 0xFE00 and <= 0xFE0F);

    static string? Familie(string familie, int z) => Unsichtbar(z) || PdfTools.HatZeichen(familie, z) ? familie : Ersatz.FirstOrDefault(f => PdfTools.HatZeichen(f, z));

    /// <summary>Text in Stücke gleicher Schrift teilen. Hat keine Schrift das Zeichen, bleibt es bei der gewählten (siehe <see cref="Fehlend"/>).</summary>
    public static List<(string Text, string Familie)> Stuecke(string text, string familie)
    {
        if (text.All(c => c < 0x180)) return [(text, familie)]; // übliche westeuropäische Texte: nichts nachzuschlagen
        var res = new List<(string, string)>(); var sb = new StringBuilder(); var jetzt = familie;
        foreach (var r in text.EnumerateRunes())
        {
            if (Unsichtbar(r.Value) && r.Value > 0x7F) continue; // sonst stünde hinter dem Emoji ein leeres Kästchen
            var f = r.Value == ' ' ? jetzt : Familie(familie, r.Value) ?? familie;
            if (f != jetzt && sb.Length > 0) { res.Add((sb.ToString(), jetzt)); sb.Clear(); }
            jetzt = f; sb.Append(r.ToString());
        }
        if (sb.Length > 0 || res.Count == 0) res.Add((sb.ToString(), jetzt));
        return res;
    }

    /// <summary>Zeichen, für die es auf diesem Gerät keine Schrift gibt – sie wären im PDF ein leeres Kästchen.</summary>
    public static List<string> Fehlend(IEnumerable<string> texte, string familie) =>
        [.. texte.SelectMany(t => (t ?? "").EnumerateRunes()).Where(r => r.Value >= 0x180).Distinct().Where(r => Familie(familie, r.Value) is null).Select(r => r.ToString())];

    /// <summary>Kommen Zeichen aus der einfarbigen Symbolschrift (Emoji)?</summary>
    public static bool HatEmoji(IEnumerable<string> texte, string familie) => texte.SelectMany(t => (t ?? "").EnumerateRunes()).Any(r => r.Value >= 0x1F000 && Familie(familie, r.Value) == "Segoe UI Symbol");

    public static XFont Wie(XFont f, string familie)
    {
        if (f.FontFamily.Name.Equals(familie, StringComparison.OrdinalIgnoreCase)) return f;
        var k = (familie, f.Size, f.Style); lock (Fonts) return Fonts.TryGetValue(k, out var x) ? x : Fonts[k] = Neu(f, familie);
    }
    static readonly Dictionary<(string, double, XFontStyleEx), XFont> Fonts = [];
    static XFont Neu(XFont f, string familie) { try { return new XFont(familie, f.Size, f.Style); } catch (Exception e) when (e is InvalidOperationException or ArgumentException) { return f; } }

    /// <summary>Breite in Punkt, jedes Stück mit der Schrift gemessen, mit der es auch gezeichnet wird.</summary>
    public static double Breite(XGraphics m, string text, XFont f)
    {
        if (text.Length == 0) return 0;
        var st = Stuecke(text, f.FontFamily.Name); return st is [var eins] && eins.Familie == f.FontFamily.Name ? m.MeasureString(eins.Text, f).Width : st.Sum(s => m.MeasureString(s.Text, Wie(f, s.Familie)).Width);
    }

    /// <summary>Wie <see cref="XGraphics.DrawString(string, XFont, XBrush, double, double, XStringFormat)"/> auf der Grundlinie, mit Ersatzschrift. Ausrichtung: 0 = ab x, 0,5 = mittig, 1 = bis x.</summary>
    public static void Zeichne(XGraphics g, string text, XFont f, XBrush farbe, double x, double basis, double ausrichtung = 0)
    {
        if (ausrichtung > 0) x -= Breite(g, text, f) * ausrichtung;
        foreach (var (t, fam) in Stuecke(text, f.FontFamily.Name)) { var sf = Wie(f, fam); g.DrawString(t, sf, farbe, x, basis); x += g.MeasureString(t, sf).Width; }
    }

    /// <summary>Wie viele Zeichen ab <paramref name="a"/> in die Breite passen (mindestens eins, Emoji bleiben ganz). Sucht nur in der Nähe der Grenze, deshalb bleibt auch ein Wort mit zigtausend Zeichen schnell.</summary>
    public static int Passt(string s, int a, int b, double breite, Func<string, double> messen)
    {
        int gut = a + 1, n = 16;
        while (a + n < b && messen(s[a..(a + n)]) <= breite) { gut = a + n; n *= 2; }
        var zu = Math.Min(a + n, b) + 1; if (zu > b && messen(s[a..b]) <= breite) return b;
        zu = Math.Min(zu, b);
        while (zu - gut > 1) { var m = (gut + zu) / 2; if (messen(s[a..m]) <= breite) gut = m; else zu = m; }
        if (gut < b && char.IsLowSurrogate(s[gut])) gut += gut > a + 1 ? -1 : 1;
        return gut;
    }
}
