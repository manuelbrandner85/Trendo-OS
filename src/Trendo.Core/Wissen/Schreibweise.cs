using System.Text.RegularExpressions;

namespace Trendo.Core.Wissen;

/// <summary>T-0829c2: mehrdeutiger Punkt. „1.000“ ist in deutscher Schreibweise tausend, der Rechenkern liest den Punkt wie ein Komma (1,000). Gerechnet wird weiter so,
/// aber nie stillschweigend: <see cref="Satz"/> sagt, wie gelesen wurde, <see cref="AlsTausend"/> liefert den Text in der anderen Lesart.</summary>
public static partial class Schreibweise
{
    /// <summary>Zahlen mit Punkt und genau drei Ziffern dahinter, deren Punkt auch Tausender trennen könnte („0.125“ nicht).</summary>
    public static IReadOnlyList<string> Mehrdeutig(string? text) => string.IsNullOrEmpty(text) || text.Length > 20_000 ? [] : [.. TausenderRegex().Matches(text).Select(m => m.Value).Distinct().Take(20)];

    /// <summary>„„1.000“ wurde als 1 gelesen (Punkt wie Komma).“ – leer, wenn nichts mehrdeutig ist.</summary>
    public static string Satz(string? text)
    {
        var l = Mehrdeutig(text); if (l.Count == 0) return ""; var zeige = l.Take(3).Select(z => $"„{z}“ als {Komma(z)}");
        return $"Der Punkt ist mehrdeutig. Gelesen wurde {string.Join(", ", zeige)}{(l.Count > 3 ? " usw." : "")}.";
    }
    /// <summary>Beschriftung für die andere Lesart: „Als 1000 lesen“.</summary>
    public static string Knopf(string? text) { var l = Mehrdeutig(text); return l.Count == 0 ? "" : l.Count == 1 ? $"Als {l[0].Replace(".", "")} lesen" : "Punkte als Tausenderpunkte lesen"; }
    /// <summary>Derselbe Text ohne Tausenderpunkte.</summary>
    public static string AlsTausend(string text) => TausenderRegex().Replace(text, m => m.Value.Replace(".", ""));

    static string Komma(string z) => z.Replace('.', ',').TrimEnd('0').TrimEnd(',');

    [GeneratedRegex(@"(?<![0-9.,\p{L}_])[1-9][0-9]{0,2}\.[0-9]{3}(?![0-9]|[.,][0-9])")] private static partial Regex TausenderRegex();
}
