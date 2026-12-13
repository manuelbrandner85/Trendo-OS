using System.Text.RegularExpressions;

namespace Trendo.Core.Wissen;

/// <summary>T-0829c (MH-13): Rechenzeilen aus erkanntem Text eines Fotos – Überschriften und Fließtext entfallen, typografische Zeichen werden zu Rechenzeichen.
/// Es wird nichts ergänzt oder geraten; die Person prüft jede Zeile vor dem Rechnen.</summary>
public static partial class FotoAufgaben
{
    public const int MaxZeilen = 20;

    public static IReadOnlyList<string> Zeilen(string text)
    {
        var r = new List<string>();
        foreach (var roh in text.Split('\n'))
        {
            var z = roh.Trim().Replace('—', '-').Replace('–', '-').Replace('−', '-').Replace('×', '*').Replace('÷', ':').Replace('’', '\'');
            z = NummerRegex().Replace(z, ""); z = LeerRegex().Replace(z, " ").Trim().TrimEnd('.', ',').Trim();
            if (z.Length is < 3 or > 200 || !z.Any(char.IsDigit) || !ZeichenRegex().IsMatch(z)) continue;
            if (WortRegex().Matches(z).Any(m => !Rechenwort.Contains(m.Value.ToLowerInvariant()))) continue; // Fließtext
            r.Add(z); if (r.Count >= MaxZeilen) break;
        }
        return r;
    }

    static readonly HashSet<string> Rechenwort = ["sin", "cos", "tan", "log", "sqrt", "exp", "asin", "acos", "atan", "abs", "det", "wurzel", "sinh", "cosh", "tanh", "cot"];
    [GeneratedRegex(@"^\s*(\d{1,2}\)|[a-hA-H]\)|\d{1,2}\.(?=\s)|[•*]\s)\s*")] private static partial Regex NummerRegex();
    [GeneratedRegex(@"\s+")] private static partial Regex LeerRegex();
    [GeneratedRegex(@"[=+\-*/:^²³√·(]")] private static partial Regex ZeichenRegex();
    [GeneratedRegex(@"\p{L}{3,}")] private static partial Regex WortRegex();
}
