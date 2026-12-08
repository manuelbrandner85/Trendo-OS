#nullable enable
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Fensterlauf;

/// <summary>Rechnen, Platzhalter, Bedingungen und Anordnung. Ohne Fenster, damit sich alles einzeln testen lässt.</summary>
public static class Kern
{
    public static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public const int MaxText = 1_000_000, MaxZeilen = 10_000;

    /// <summary>Wo ein Element steht, wenn das Fenster eine andere Größe hat. Anker: l = links, r = rechts, o = oben, u = unten. Zwei gegenüberliegende Anker dehnen das Element.</summary>
    public static (double X, double Y, double B, double H) Lage(double x, double y, double b, double h, string anker, double plusB, double plusH)
    {
        static (double, double) Achse(double start, double laenge, bool vorn, bool hinten, double plus) =>
            vorn && hinten ? (start, Math.Max(0, laenge + plus)) : hinten ? (start + plus, laenge) : vorn ? (start, laenge) : (start + plus / 2, laenge);
        var (x1, b1) = Achse(x, b, anker.Contains('l'), anker.Contains('r'), plusB);
        var (y1, h1) = Achse(y, h, anker.Contains('o'), anker.Contains('u'), plusH);
        return (x1, y1, b1, h1);
    }

    /// <summary>Ersetzt {name} durch den Wert des Elements. Eingesetzter Text wird nicht noch einmal ersetzt, Unbekanntes bleibt stehen.</summary>
    public static string Fuellen(string vorlage, Func<string, string?> wert) =>
        Kurz(Regex.Replace(vorlage, @"\{([a-z][a-z0-9_]*(?:\.anzahl)?)\}", m => m.Groups[1].Value switch
        {
            "datum" => DateTime.Now.ToString("dd.MM.yyyy", De),
            "uhrzeit" => DateTime.Now.ToString("HH:mm", De),
            var name => wert(name) ?? m.Value,
        }));

    public static string Kurz(string text) => text.Length <= MaxText ? text : text[..MaxText];

    public static bool Gilt(string links, string art, string rechts)
    {
        int? Vergleich()
        {
            if (Zahl(links) is { } a && Zahl(rechts) is { } b) return a.CompareTo(b);
            if (Datum(links) is { } d && Datum(rechts) is { } e) return d.CompareTo(e);
            // „1.000“ kann tausend oder eins heißen. Lieber nachfragen als still falsch vergleichen
            foreach (var (x, y) in new[] { (links, rechts), (rechts, links) })
                if (Unklar(x) && (Zahl(y) is not null || Unklar(y) && (art is "groesser" or "kleiner" || x.Trim() != y.Trim()))) throw Frage(x);
            return null;
        }
        return art switch
        {
            "leer" => links.Trim().Length == 0,
            "gefuellt" => links.Trim().Length > 0,
            "gleich" => Vergleich() is { } v ? v == 0 : string.Equals(links.Trim(), rechts.Trim(), StringComparison.CurrentCultureIgnoreCase),
            "ungleich" => !Gilt(links, "gleich", rechts),
            "enthaelt" => links.Contains(rechts, StringComparison.CurrentCultureIgnoreCase),
            "groesser" => Vergleich() > 0,
            "kleiner" => Vergleich() < 0,
            "zahl" => Zahl(links) is not null,
            _ => true,
        };
    }

    /// <summary>Liest eine Zahl: „1234,5“, „1234.5“, „1.234,50“ und „1.234.567“. Null, wenn es keine ist oder wenn sie wie „1.000“ zweierlei heißen kann.</summary>
    public static decimal? Zahl(string text)
    {
        var t = text.Trim().Replace('−', '-');
        if (Unklar(t)) return null;
        if (Regex.IsMatch(t, @"^[+-]?[0-9]{1,3}(\.[0-9]{3})+(,[0-9]*)?\z") && !Regex.IsMatch(t, @"^[+-]?0*\.[0-9]+\z")) t = t.Replace(".", "", StringComparison.Ordinal);
        return decimal.TryParse(t.Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var z) ? z : null;
    }

    /// <summary>„1.000“ oder „12.500“: tausend oder eins? „0.125“ und „1.5“ sind dagegen klar.</summary>
    public static bool Unklar(string text) => Regex.IsMatch(text.Trim(), @"^[+−-]?[1-9][0-9]{0,2}\.[0-9]{3}\z");
    static FormatException Frage(string text) { var t = text.Trim(); return new FormatException($"„{t}“ ist nicht eindeutig. Schreib {t.Replace(".", "", StringComparison.Ordinal)} oder {t.Replace('.', ',')}."); }

    static DateTime? Datum(string text) => DateTime.TryParseExact(text.Trim(), ["d.M.yyyy", "d.M.yy", "yyyy-M-d", "d.M.yyyy H:mm"], De, DateTimeStyles.None, out var d) ? d : null;

    /// <summary>Rechnet eine Zeile wie „3 + 4 × 2“ aus. Das Komma trennt Nachkommastellen, 50 % ist 0,5. Zahlen liest <see cref="Zahl"/>.</summary>
    public static string Rechne(string formel)
    {
        try
        {
            var i = 0;
            var tief = 0;
            if (formel.Length > 500) throw new FormatException("Die Rechnung ist zu lang.");
            var t = formel.Replace('×', '*').Replace('÷', '/').Replace('−', '-').Replace(':', '/');
            bool Nimm(char c)
            {
                while (i < t.Length && char.IsWhiteSpace(t[i])) i++;
                if (i >= t.Length || t[i] != c) return false;
                i++;
                return true;
            }
            decimal Summe()
            {
                var w = Produkt();
                while (true)
                {
                    if (Nimm('+')) w += Produkt();
                    else if (Nimm('-')) w -= Produkt();
                    else return w;
                }
            }
            decimal Produkt()
            {
                var w = Wert();
                while (true)
                {
                    if (Nimm('*')) w *= Wert();
                    else if (Nimm('/')) w /= Wert();
                    else return w;
                }
            }
            decimal Wert()
            {
                if (++tief > 100) throw new FormatException("Die Rechnung ist zu verschachtelt.");
                decimal w;
                if (Nimm('-')) w = -Wert();
                else if (Nimm('('))
                {
                    w = Summe();
                    if (!Nimm(')')) throw new FormatException("Eine Klammer fehlt.");
                }
                else
                {
                    while (i < t.Length && char.IsWhiteSpace(t[i])) i++;
                    var a = i;
                    while (i < t.Length && (char.IsAsciiDigit(t[i]) || t[i] is '.' or ',')) i++;
                    if (Unklar(t[a..i])) throw Frage(t[a..i]);
                    w = Zahl(t[a..i]) ?? throw new FormatException(i == a ? "Die Rechnung ist nicht vollständig." : $"„{t[a..i]}“ ist keine Zahl.");
                }
                while (Nimm('%')) w /= 100;
                tief--;
                return w;
            }
            var summe = Summe();
            if (t[i..].Trim().Length > 0) throw new FormatException("Die Rechnung ist nicht lesbar.");
            return summe.ToString("0.############", De);
        }
        catch (DivideByZeroException e) { throw new FormatException("Durch 0 lässt sich nicht teilen.", e); }
        catch (OverflowException e) { throw new FormatException("Das Ergebnis ist zu groß.", e); }
    }
}

/// <summary>Wie eine Textdatei gespeichert war: Kodierung, Kennung am Anfang (BOM) und Zeilenenden. Beim Speichern bleibt alles so.</summary>
public sealed record Textform(Encoding Art, string? Zeilen)
{
    public static readonly Textform Neu = new(new UTF8Encoding(false), null);

    /// <summary>UTF-8 oder UTF-16, sonst Windows-1252 wie bei älteren Programmen.</summary>
    public static (string Text, Textform Form) Lesen(byte[] b)
    {
        Encoding art = b is [0xEF, 0xBB, 0xBF, ..] ? new UTF8Encoding(true, true) : b is [0xFF, 0xFE, ..] ? new UnicodeEncoding(false, true, true) : b is [0xFE, 0xFF, ..] ? new UnicodeEncoding(true, true, true) : new UTF8Encoding(false, true);
        string t;
        try { t = art.GetString(b.AsSpan(art.Preamble.Length)); }
        catch (DecoderFallbackException e)
        {
            if (art.Preamble.Length > 0) throw new FormatException("Die Datei ist beschädigt und lässt sich nicht als Text lesen.", e);
            art = CodePagesEncodingProvider.Instance.GetEncoding(1252, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)!;
            t = art.GetString(b);
        }
        if (t.Contains('\0')) throw new FormatException("Das ist keine Textdatei.");
        var crlf = t.Split("\r\n").Length - 1;
        var lf = t.Count(c => c == '\n') - crlf;
        return (t, new(art, crlf > 0 && lf == 0 ? "\r\n" : lf > 0 && crlf == 0 ? "\n" : null));
    }

    /// <summary>Bytes zum Speichern. False: Die alte Kodierung kennt ein Zeichen nicht, deshalb wurde es UTF-8.</summary>
    public (byte[] Bytes, bool Gleich) Schreiben(string text)
    {
        if (Zeilen is not null) text = text.ReplaceLineEndings(Zeilen);
        try { return ([.. Art.Preamble, .. Art.GetBytes(text)], true); }
        catch (EncoderFallbackException) { return ([.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(text)], false); }
    }
}
