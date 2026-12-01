using Trendo.Core.Wissen;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0803 Mathe-Rest aus 0.9.122: Meldung „zu groß“ beim Ausmultiplizieren, exakte bzw. ehrlich gekennzeichnete Probe bei großen Hochzahlen,
/// Speicher bei riesigem Grad, Grenze für winzige Sprünge im Graphen. Alle Fälle nutzen nur Schnittstellen, die es auf main 0.9.122 schon gab (Rot-Beleg).</summary>
public class T0803MatheRestTests(ITestOutputHelper log)
{
    static Loesung R(MatheArt art, string e) => MatheKern.Rechne(new MatheAuftrag(art, e));
    void Zeige(Loesung l) { log.WriteLine(l.Ergebnis); foreach (var s in l.Schritte) log.WriteLine("  · " + s.Text); foreach (var p in l.Proben) log.WriteLine("  Probe: " + p.Text); }

    // ---------- 1. Ausmultiplizieren über 5000 Gliedern ----------

    [Theory(DisplayName = "T-0803 P1: Ausmultiplizieren, das zu groß würde, meldet „Was tun“ statt den Term still unverändert zurückzugeben")]
    [InlineData("(x+y+z+w+v+1)^12", "5000 Glieder")]   // 6188 Glieder
    [InlineData("(x+y+z+1)^30", "5000 Glieder")]       // 5456 Glieder
    [InlineData("(x+1)^100", "hoch mehr als 64")]     // Klammer hoch über 64
    public void Zu_gross_mit_meldung(string term, string grund)
    {
        var ex = Assert.Throws<ArgumentException>(() => R(MatheArt.Ausmultiplizieren, term));
        log.WriteLine(ex.Message);
        Assert.Contains(grund, ex.Message);
        Assert.Contains("Was tun", ex.Message);
    }

    [Fact(DisplayName = "T-0803 P1: Vereinfachen eines zu großen Terms bleibt beim Term, sagt aber im Lösungsweg warum (statt „lässt sich nicht weiter vereinfachen“)")]
    public void Vereinfachen_mit_hinweis()
    {
        var l = R(MatheArt.Vereinfachen, "(x+y+z+1)^30"); Zeige(l);
        Assert.Contains(l.Schritte, s => s.Text.StartsWith("Hinweis:", StringComparison.Ordinal) && s.Text.Contains("5000 Glieder") && s.Text.Contains("Was tun"));
        Assert.DoesNotContain(l.Schritte, s => s.Text.StartsWith("Der Term lässt sich nicht weiter vereinfachen", StringComparison.Ordinal));
    }

    [Theory(DisplayName = "T-0803 P1: Schutz – große Hochzahlen ohne Klammer-Ausmultiplizieren rechnen weiter wie bisher")]
    [InlineData("(((x^10000)^64)^64)^64", "x^2621440000")]
    [InlineData("(x+y+1)^60*(x-y)", "x^61 + 59x^60y")]
    public void Schutz_rechnet_weiter(string term, string anfang)
    {
        var l = R(MatheArt.Ausmultiplizieren, term);
        Assert.StartsWith(anfang, l.Ergebnis);
    }

    // ---------- 2. Probe bei Hochzahlen über 4096 ----------

    [Fact(DisplayName = "T-0803 P2: Ergebnis mit Hochzahlen über 4096 wird exakt geprüft (vorher Gleitkomma „0 und 0“)")]
    public void Probe_exakt_ueber_4096()
    {
        var l = R(MatheArt.Ausmultiplizieren, "((x^64)^64)^2*((y^64)^64)^2+((x^64)^64)*((y^64)^64)^3"); Zeige(l);
        Assert.Equal("x^8192y^8192 + x^4096y^12288", l.Ergebnis);
        Assert.True(l.ProbeOk);
        Assert.Contains(l.Proben, p => p.Text.StartsWith("✓ Gleichwertig", StringComparison.Ordinal) && p.Text.Contains("exakt"));
        Assert.All(l.Proben, p => Assert.True(p.Text.Length < 600, "lange Zahlen werden gekürzt gezeigt"));
    }

    [Theory(DisplayName = "T-0803 P2: Jenseits der exakten Grenze sagt die Probe ehrlich „nicht sicher geprüft“ (gelb) – vorher scheinbar grün („0 und 0“) oder rot („an keiner Stelle“)")]
    [InlineData("(((x^10000)^64)^64)^64")]
    [InlineData("((x^64)^64)^48*((y^64)^64)^27+((x^64)^64)^27*((y^64)^64)^48")]
    public void Probe_ehrlich_gelb(string term)
    {
        var l = R(MatheArt.Ausmultiplizieren, term); Zeige(l);
        Assert.True(l.Unsicher);
        Assert.Contains(l.Proben, p => p.Unsicher && p.Text.Contains("Nicht sicher geprüft") && p.Text.Contains("100.000"));
    }

    // ---------- 3. Koeffizienten bei riesigem Grad ----------

    [Fact(DisplayName = "T-0803 P3: Gleichung mit Grad 16 777 216 – gleiche Meldung, aber ohne 512 MB Koeffizienten-Liste (unter 16 MB belegt)")]
    public void Riesiger_grad_ohne_speicher()
    {
        R(MatheArt.Vereinfachen, "(a+b)^2"); // Aufwärmen
        GC.Collect();
        var vor = GC.GetAllocatedBytesForCurrentThread();
        var ex = Assert.Throws<ArgumentException>(() => R(MatheArt.Gleichung, "(((x^64)^64)^64)^64-x=2"));
        var mb = (GC.GetAllocatedBytesForCurrentThread() - vor) / 1048576.0;
        log.WriteLine($"{mb:0.0} MB belegt → {ex.Message}");
        Assert.Contains("Grad 16777216", ex.Message);
        Assert.True(mb < 16, $"{mb:0.0} MB");
        Assert.Null(Polynom.Aus(TermLeser.Lies("((x^64)^64)^4+1"))!.Koeffizienten("x")); // Grad 16384 > 10 000: keine dichte Liste
        Assert.Equal(4097, Polynom.Aus(TermLeser.Lies("(x^64)^64+1"))!.Koeffizienten("x")!.Length); // bis 10 000 wie bisher
    }

    // ---------- 4. Winzige Sprünge im Graphen: Grenze bleibt (dokumentiert) ----------

    [Fact(DisplayName = "T-0803 P4: dokumentierte Grenze – ein Sprung unter 1/1000 der Änderung zwischen zwei Messpunkten bleibt verbunden, ab etwa 1/1000 wird getrennt")]
    public void Sprung_grenze_dokumentiert()
    {
        static int Luecken(string f) => Calc.Plot(f, -10, 10, 600).Count(p => double.IsNaN(p.Y));
        Assert.Equal(0, Luecken("x+floor(x)/1e7"));  // 10⁻⁷ neben 1/30 je Schritt: verbunden (Grenze)
        Assert.Equal(20, Luecken("x+floor(x)/1e3")); // 10⁻³ neben 1/30: getrennt
        Assert.Equal(20, Luecken("floor(x)/1e7"));   // ohne Steigung: getrennt (T-0801)
        Assert.Equal(0, Luecken("atan(1e9*x)"));     // steil, stetig: verbunden
    }
}
