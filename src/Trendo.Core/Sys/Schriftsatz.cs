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

    /// <summary>Zeichen, mit denen nichts zu tun ist (westeuropäische Texte).</summary>
    static bool Schlicht(char c) => c is (>= ' ' and < (char)0x7F) or (>= (char)0xA0 and < (char)0x180) && c != (char)0xAD;
    /// <summary>Hautfarbe hinter einem Emoji – die einfarbige Symbolschrift zeichnet sie als eigenes graues Quadrat.</summary>
    static bool Hautfarbe(int z) => z is >= 0x1F3FB and <= 0x1F3FF;

    /// <summary>T-0829a2: Text so, wie er gesetzt wird; gespeichert bleibt, was getippt wurde. Tab → Leerzeichen, Zeilentrenner (U+2028, U+2029, U+0085 …) → Zeilenumbruch,
    /// übrige Steuerzeichen, weiche Trennstriche und Richtungszeichen fallen weg, zerlegte Umlaute (a + Punkte) werden zusammengesetzt.</summary>
    public static string Setzbar(string? text)
    {
        if (string.IsNullOrEmpty(text)) return ""; if (text.All(c => Schlicht(c) || c == '\n')) return text;
        var sb = new StringBuilder(text.Length);
        foreach (var r in text.Replace("\r\n", "\n").EnumerateRunes()) // halbe Zeichen (kaputtes Emoji) werden dabei zu U+FFFD, sonst bräche das Zusammensetzen ab
            switch (r.Value)
            {
                case '\t': sb.Append(' '); break;
                case '\n' or '\r' or 0x0B or 0x0C or 0x85 or 0x2028 or 0x2029: sb.Append('\n'); break;
                case < 32 or (>= 0x7F and < 0xA0) or 0xAD or (>= 0x200B and <= 0x200F and not 0x200D) or (>= 0x202A and <= 0x202E) or (>= 0x2060 and <= 0x206F) or 0xFEFF: break;
                default: sb.Append(r.ToString()); break;
            }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Enthält der Text Schrift, die von rechts nach links läuft (Arabisch, Hebräisch …)? Das PDF setzt stur von links nach rechts – die Wörter stünden verkehrt herum.</summary>
    public static bool VonRechts(IEnumerable<string> texte) => texte.Any(t => (t ?? "").EnumerateRunes().Any(VonRechts));
    /// <summary>Die Meldung dazu – überall dieselbe (Bewerbung, Briefe schreiben, Verträge).</summary>
    public const string VonRechtsText = "Arabische, hebräische und andere Schrift, die von rechts nach links läuft, kann Trendo noch nicht drucken – im PDF stünden die Zeichen in falscher Reihenfolge. Bitte in lateinischer Schrift schreiben.";
    static bool VonRechts(Rune r) => r.Value is (>= 0x590 and <= 0x8FF) or (>= 0xFB1D and <= 0xFDFF) or (>= 0xFE70 and <= 0xFEFE) or (>= 0x10800 and <= 0x10FFF) or (>= 0x1E800 and <= 0x1EFFF);

    static string? Familie(string familie, int z) => Unsichtbar(z) || PdfTools.HatZeichen(familie, z) ? familie : Ersatz.FirstOrDefault(f => PdfTools.HatZeichen(f, z));

    /// <summary>Text in Stücke gleicher Schrift teilen. Hat keine Schrift das Zeichen, bleibt es bei der gewählten (siehe <see cref="Fehlend"/>).</summary>
    public static List<(string Text, string Familie)> Stuecke(string text, string familie)
    {
        if (text.All(Schlicht)) return [(text, familie)]; // übliche westeuropäische Texte: nichts nachzuschlagen
        var res = new List<(string, string)>(); var sb = new StringBuilder(); var jetzt = familie; var vor = ' ';
        foreach (var r in Setzbar(text).Replace('\n', ' ').EnumerateRunes())
        {
            if (Unsichtbar(r.Value) || Hautfarbe(r.Value) && vor != ' ') continue; // sonst stünde hinter dem Emoji ein leeres Kästchen oder ein graues Quadrat
            vor = r.Value == ' ' ? ' ' : 'x';
            var f = r.Value == ' ' ? jetzt : Familie(familie, r.Value) ?? familie;
            if (f != jetzt && sb.Length > 0) { res.Add((sb.ToString(), jetzt)); sb.Clear(); }
            jetzt = f; sb.Append(r.ToString());
        }
        if (sb.Length > 0 || res.Count == 0) res.Add((sb.ToString(), jetzt));
        return res;
    }

    /// <summary>Zeichen, für die es auf diesem Gerät keine Schrift gibt – sie wären im PDF ein leeres Kästchen.</summary>
    public static List<string> Fehlend(IEnumerable<string> texte, string familie) =>
        [.. texte.SelectMany(t => Stuecke(t ?? "", familie)).SelectMany(s => s.Text.EnumerateRunes()).Where(r => r.Value >= 0x180 && !VonRechts(r)).Distinct().Where(r => Familie(familie, r.Value) is null).Select(r => r.ToString())];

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
        while (gut < b && Rune.TryGetRuneAt(s, gut, out var r) && (Hautfarbe(r.Value) || r.Value is 0x200D or (>= 0xFE00 and <= 0xFE0F) or (>= 0x300 and <= 0x36F))) gut += r.Utf16SequenceLength; // gehört zum Zeichen davor, kostet keine Breite
        return gut;
    }
}
