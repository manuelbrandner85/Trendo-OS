using Trendo.Core.Buero;
using Xunit;

namespace Trendo.Core.Tests;

public class T0830cZahltextTests
{
    [Theory(DisplayName = "T-0830c (6) Eindeutige Schreibweisen einer Zahl werden angenommen")]
    [InlineData("1.234,56", 1234.56)] [InlineData("0.125", 0.125)] [InlineData("-0.125", -0.125)] [InlineData("0.500", 0.5)] [InlineData("1.234.567", 1234567)] [InlineData("1.234.567,8", 1234567.8)] [InlineData("1,234.56", 1234.56)] [InlineData("1,5", 1.5)] [InlineData("1.5", 1.5)] [InlineData(" 3 ", 3)]
    [InlineData("1000", 1000)] [InlineData("1000.125", 1000.125)] [InlineData("1,234", 1.234)] [InlineData("12.3456", 12.3456)] [InlineData("-2,5", -2.5)] [InlineData("00.125", 0.125)]
    public void Eindeutig(string text, double soll) { Assert.Equal(Zahltext.Ergebnis.Zahl, Zahltext.Lies(text, out var v)); Assert.Equal(soll, v, 9); }

    [Theory(DisplayName = "T-0830c (6) Mehrdeutiges und Unlesbares wird nicht geraten")]
    [InlineData("1.234", Zahltext.Ergebnis.Mehrdeutig)] [InlineData("-12.500", Zahltext.Ergebnis.Mehrdeutig)] [InlineData("1.23,4", Zahltext.Ergebnis.KeineZahl)] [InlineData("1.2.3", Zahltext.Ergebnis.KeineZahl)] [InlineData("1,2,3", Zahltext.Ergebnis.KeineZahl)] [InlineData("", Zahltext.Ergebnis.KeineZahl)] [InlineData("abc", Zahltext.Ergebnis.KeineZahl)] [InlineData("1e999", Zahltext.Ergebnis.KeineZahl)] [InlineData("NaN", Zahltext.Ergebnis.KeineZahl)] [InlineData(null, Zahltext.Ergebnis.KeineZahl)]
    public void Nicht_geraten(string? text, Zahltext.Ergebnis soll) => Assert.Equal(soll, Zahltext.Lies(text, out _));
}
