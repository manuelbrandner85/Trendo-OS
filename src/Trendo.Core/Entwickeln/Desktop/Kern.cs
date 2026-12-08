#nullable enable
using System.Globalization;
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
        int? Vergleich() => Zahl(links) is { } a && Zahl(rechts) is { } b ? a.CompareTo(b) : null;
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

    public static decimal? Zahl(string text) =>
        decimal.TryParse(text.Trim().Replace(',', '.').Replace('−', '-'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var z) ? z : null;

    /// <summary>Rechnet eine Zeile wie „3 + 4 × 2“ aus. Komma und Punkt trennen Nachkommastellen, 50 % ist 0,5.</summary>
    public static string Rechne(string formel)
    {
        try
        {
            var i = 0;
            var tief = 0;
            if (formel.Length > 500) throw new FormatException("Die Rechnung ist zu lang.");
            var t = formel.Replace('×', '*').Replace('÷', '/').Replace('−', '-').Replace(':', '/').Replace(',', '.');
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
                    while (i < t.Length && (char.IsAsciiDigit(t[i]) || t[i] == '.')) i++;
                    if (!decimal.TryParse(t[a..i], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out w)) throw new FormatException("Die Rechnung ist nicht vollständig.");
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
