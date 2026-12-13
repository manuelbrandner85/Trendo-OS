using System.Globalization;
using System.Text.RegularExpressions;

namespace Trendo.Core.Buero;

/// <summary>T-0830c: Getippte Zahlen lesen. Was nur eine Deutung hat, gilt: „1,5“, „1.5“, „0.125“, „1.234,56“, „1,234.56“, „1.234.567“.
/// „1.234“ kann eintausend oder eins Komma zwei heißen und bleibt deshalb ungelesen.</summary>
public static partial class Zahltext
{
    public enum Ergebnis { Zahl, KeineZahl, Mehrdeutig }

    public static Ergebnis Lies(string? text, out double wert)
    {
        var s = (text ?? "").Trim().Replace('−', '-'); wert = 0;
        if (Mehrdeutig().IsMatch(s)) return Ergebnis.Mehrdeutig;
        if (Deutsch().IsMatch(s)) s = s.Replace(".", "").Replace(',', '.');
        else if (Englisch().IsMatch(s)) s = s.Replace(",", "");
        else if (!s.Contains('.')) s = s.Replace(',', '.');
        else if (s.Contains(',')) return Ergebnis.KeineZahl;
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out wert) && double.IsFinite(wert) ? Ergebnis.Zahl : Ergebnis.KeineZahl;
    }

    [GeneratedRegex(@"^[+-]?[1-9]\d{0,2}\.\d{3}$")] private static partial Regex Mehrdeutig();
    /// <summary>Tausenderpunkte mit Komma dahinter oder mindestens zwei Tausenderpunkte.</summary>
    [GeneratedRegex(@"^[+-]?[1-9]\d{0,2}(?:(?:\.\d{3})+,\d+|(?:\.\d{3}){2,})$")] private static partial Regex Deutsch();
    [GeneratedRegex(@"^[+-]?[1-9]\d{0,2}(?:(?:,\d{3})+\.\d+|(?:,\d{3}){2,})$")] private static partial Regex Englisch();
}
