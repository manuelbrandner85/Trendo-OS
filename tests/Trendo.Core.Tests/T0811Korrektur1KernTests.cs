using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0811 Korrektur 1 im Kern: „ bis “ hat Vorrang vor anderen Trennzeichen (H3), Zeilen für Pfeil rechts/links ohne Plattenzugriff (M3).</summary>
public class T0811Korrektur1Kern
{
    [Fact(DisplayName = "T-0811 K1 H3: „ bis “ wird zuerst geprüft – Namen mit „ - “, „–“ oder „..“ bleiben ganz")]
    public void Bis_hat_Vorrang()
    {
        Assert.Equal<(string, string)?>(("a - Kopie.txt", "b..c.txt"), CodeTreeAuswahl.ParseRange("a - Kopie.txt bis b..c.txt"));
        Assert.Equal<(string, string)?>(("x – y.md", "z.md"), CodeTreeAuswahl.ParseRange("von x – y.md bis z.md"));
        Assert.Equal<(string, string)?>(("a.txt", "b - Kopie.txt"), CodeTreeAuswahl.ParseRange("a.txt BIS b - Kopie.txt"));
        Assert.Equal<(string, string)?>(("a.txt", "b.txt"), CodeTreeAuswahl.ParseRange("a.txt – b.txt")); // ohne „bis“ weiter wie vorher
    }

    [Fact(DisplayName = "T-0811 K1 M3: Zeilen für Pfeil rechts/links nehmen die Ordner-Angabe des Baums statt das Dateisystem zu fragen")]
    public void KeyRows_ohne_Platte()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-t0811k-" + Guid.NewGuid().ToString("N")[..8]);
        var rows = CodeTreeAuswahl.KeyRows(root, [Path.Combine(root, "ordner"), Path.Combine(root, "ordner", "x.txt")], _ => false, p => p.EndsWith("ordner", StringComparison.Ordinal));
        Assert.True(rows[0].IsDir); Assert.Equal(1, rows[1].Depth); Assert.False(rows[1].IsDir);
        Assert.False(Directory.Exists(root)); // es gibt den Ordner gar nicht – trotzdem richtig
    }
}
