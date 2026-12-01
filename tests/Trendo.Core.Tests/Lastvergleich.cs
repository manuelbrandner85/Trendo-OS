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

    /// <summary>Höchster Lastfaktor (T-0802 Korrekturrunde 1, K5). Begründung: Im Volltest 0.9.121/0.9.122 lagen die gemessenen Überschreitungen bei
    /// höchstens rund dem Doppelten (14,2 s gegen 8 s, 23,5 s gegen 15 s); im eigenen Lastlauf (32 Rechenprozesse auf 16 Kernen) lag der Faktor bei 1,6–2,4.
    /// Ein Faktor über 4 hieße, dass der Rechner so überlastet ist, dass die Messung nichts mehr über das Programm aussagt – dann soll der Test
    /// nicht beliebig großzügig werden, sondern mit klarer Meldung scheitern.</summary>
    public const double MaxFaktor = 4;

    /// <summary>Lastfaktor zwischen 1 und <see cref="MaxFaktor"/>: langsamere der beiden Vergleichsmessungen (vorher/nachher) geteilt durch <see cref="NominalMs"/>.</summary>
    public static double Faktor(double vorher, double nachher) => Math.Clamp(Math.Max(vorher, nachher) / NominalMs, 1, MaxFaktor);

    /// <summary>Misst <paramref name="werk"/> (einfädig) und liefert Dauer und Lastfaktor. T-0804: vereinheitlicht – läuft über
    /// <see cref="Lastmessung.Measure"/> (Faktor aus der kleineren der beiden Vergleichsarbeiten vorher/nachher, 1 … <see cref="MaxFaktor"/>; die
    /// Fremdlast während der Messung wird nur protokolliert), damit beide Zeittest-Helfer dieselbe vorsichtige Regel haben.</summary>
    public static (long Ms, double Faktor) Messen(Action werk)
    {
        var m = Lastmessung.Measure(werk, parallel: false);
        return (m.Ms, m.Faktor);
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
        Xunit.Assert.Equal(Lastvergleich.MaxFaktor, Lastvergleich.Faktor(0, 100 * Lastvergleich.NominalMs)); // T-0802 K5: begrenzt
    }
}
