using System.Text;
using Fensterlauf;
using Trendo.Core.Entwickeln.Desktop;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825k: Korrekturen an „Desktop-Programme“, Kern.</summary>
public class T0825k_Desktop
{
    [Theory(DisplayName = "T-0825k Desktop-Programme: Tausenderpunkt wird richtig gelesen")]
    [InlineData("1.234,50*2", "2469")]
    [InlineData("1.234.567+1", "1234568")]
    [InlineData("0.125*8", "1")]
    [InlineData("1,000+1", "2")]
    [InlineData("2.5+2,5", "5")]
    public void Rechnen(string formel, string soll) => Assert.Equal(soll, Kern.Rechne(formel));

    [Fact(DisplayName = "T-0825k Desktop-Programme: „1.000“ ist nicht eindeutig und wird beim Rechnen und Vergleichen nie still falsch benutzt")]
    public void Unklar()
    {
        Assert.Contains("1000 oder 1,000", Assert.Throws<FormatException>(() => Kern.Rechne("1.000+1")).Message);
        foreach (var (l, art, r) in new[] { ("1.000", "groesser", "500"), ("500", "kleiner", "1.000"), ("1.000", "gleich", "1000"), ("1.000", "groesser", "2.000") }) Assert.Throws<FormatException>(() => Kern.Gilt(l, art, r));
        Assert.True(Kern.Gilt("1.000", "gleich", "1.000")); Assert.False(Kern.Gilt("1.000", "zahl", "")); Assert.False(Kern.Gilt("1.000", "gleich", "Brot"));
    }

    [Theory(DisplayName = "T-0825k Desktop-Programme: größer und kleiner gehen mit Datum")]
    [InlineData("2.12.2026", "kleiner", "01.01.2027", true)]
    [InlineData("10.01.2026", "groesser", "9.1.2026", true)]
    [InlineData("2026-12-08", "gleich", "08.12.2026", true)]
    [InlineData("31.12.2025", "groesser", "01.01.2026", false)]
    public void Datum(string l, string art, string r, bool soll) => Assert.Equal(soll, Kern.Gilt(l, art, r));

    [Fact(DisplayName = "T-0825k Desktop-Programme: Fenster, die sich beim Aufgehen im Kreis öffnen, meldet die Prüfung")]
    public void Kreis()
    {
        var b = DesktopVorlagen.Vorlage("notizen"); void R(string id, string von, string nach) => b.Regeln.Add(new() { Id = id, Element = von, Ereignis = "start", Dann = [new() { Tat = "fenster", Ziel = nach }] });
        R("x1", "haupt", "ueber"); Assert.DoesNotContain(Desktopbuch.Pruefen(b), x => x.Fehler); R("x2", "ueber", "haupt"); var f = Assert.Single(Desktopbuch.Pruefen(b), x => x.Fehler); Assert.Contains("gegenseitig", f.Text); Assert.Equal("x1", f.Teil);
        b.Regeln.RemoveAll(r => r.Id == "x1"); Assert.DoesNotContain(Desktopbuch.Pruefen(b), x => x.Fehler); R("x3", "ueber", "ueber"); Assert.Contains(Desktopbuch.Pruefen(b), x => x.Fehler);
    }

    [Fact(DisplayName = "T-0825k Desktop-Programme: Textdateien behalten Kodierung, Anfangskennung und Zeilenenden; was die alte Kodierung nicht kennt, wird UTF-8")]
    public void Dateiform()
    {
        var alt = CodePagesEncodingProvider.Instance.GetEncoding(1252)!; byte[][] dateien = [alt.GetBytes("Grüße\r\n5 €"), Encoding.UTF8.GetBytes("Grüße\nSüß"), [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes("Grüße\r\n")], [.. Encoding.Unicode.Preamble, .. Encoding.Unicode.GetBytes("Grüße\r\n")], Encoding.UTF8.GetBytes("a\nb\r\nc"), []];
        foreach (var d in dateien) { var (t, f) = Textform.Lesen(d); if (d.Length > 8) Assert.Contains("Grüße", t); var (b2, gut) = f.Schreiben(t); Assert.True(gut); Assert.Equal(d, b2); }
        var (text, form) = Textform.Lesen(dateien[0]); Assert.Equal(alt.GetBytes("Grüße\r\n5 €\r\nneu"), form.Schreiben(text + "\nneu").Bytes); var (b, gleich) = form.Schreiben("Grüße 😀"); Assert.False(gleich); Assert.Equal("Grüße 😀", Textform.Lesen(b).Text); Assert.Throws<FormatException>(() => Textform.Lesen([1, 0, 2]));
    }
}
