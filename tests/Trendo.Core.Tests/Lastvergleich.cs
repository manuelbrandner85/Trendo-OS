using System.Diagnostics;

namespace Trendo.Core.Tests;

/// <summary>T-0802: Zeitgrenzen lastfest machen, ohne die Aussage zu schwächen. Eine feste, rein rechnende Vergleichsarbeit läuft im selben Test direkt
/// vor und nach der gemessenen Arbeit. Ist der Rechner gerade ausgelastet (Volltest, Fremdlast), wird die Vergleichsarbeit im selben Maß langsamer –
/// die Zeitgrenze wächst dann genau um diesen Faktor. Unbelastet bleibt die ursprüngliche Grenze unverändert (Faktor nie unter 1).</summary>
public static class Lastvergleich
{
    /// <summary>Dauer der Vergleichsarbeit unbelastet auf dem Entwicklungs-PC (Median aus fünf Läufen, gemessen in T-0802).</summary>
    public const double NominalMs = Nominal;
    const double Nominal = 80; // gemessen 01.12.2026: 70,9–88,5 ms, Median 77 ms

    /// <summary>Feste Rechenarbeit: 400 000 Zahlen mit festem Startwert erzeugen und sortieren. Liefert die Dauer in Millisekunden.</summary>
    public static double Arbeit()
    {
        var sw = Stopwatch.StartNew();
        var r = new Random(747); var a = new double[400_000];
        for (var i = 0; i < a.Length; i++) a[i] = r.NextDouble();
        Array.Sort(a);
        if (a[0] > a[^1]) throw new InvalidOperationException(); // nicht wegoptimieren
        return sw.Elapsed.TotalMilliseconds;
    }

    /// <summary>Lastfaktor ≥ 1: langsamere der beiden Vergleichsmessungen (vorher/nachher) geteilt durch <see cref="NominalMs"/>.</summary>
    public static double Faktor(double vorher, double nachher) => Math.Max(1, Math.Max(vorher, nachher) / NominalMs);

    /// <summary>Misst <paramref name="werk"/> zwischen zwei Vergleichsarbeiten; liefert Dauer und Lastfaktor.</summary>
    public static (long Ms, double Faktor) Messen(Action werk)
    {
        var vorher = Arbeit();
        var sw = Stopwatch.StartNew(); werk(); var ms = sw.ElapsedMilliseconds;
        var nachher = Arbeit();
        return (ms, Faktor(vorher, nachher));
    }
}

public class LastvergleichTests(Xunit.Abstractions.ITestOutputHelper log)
{
    [Xunit.Fact(DisplayName = "T-0802 Lastvergleich: Vergleichsarbeit misst, Lastfaktor ist nie kleiner als 1")]
    public void Vergleichsarbeit()
    {
        var t = Enumerable.Range(0, 5).Select(_ => Lastvergleich.Arbeit()).ToList();
        log.WriteLine($"Vergleichsarbeit: {string.Join(", ", t.Select(x => x.ToString("0.0")))} ms (Nominal {Lastvergleich.NominalMs} ms)");
        Xunit.Assert.All(t, x => Xunit.Assert.True(x > 0));
        Xunit.Assert.Equal(1, Lastvergleich.Faktor(0, 0));
        Xunit.Assert.Equal(3, Lastvergleich.Faktor(Lastvergleich.NominalMs, 3 * Lastvergleich.NominalMs), 6);
    }
}
