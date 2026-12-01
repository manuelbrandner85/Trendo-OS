using System.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0804 Punkt 1: Lastmessung erfasst Lastspitzen WÄHREND der Messung (Befund 0.9.123: Edge_lines_fast „12933 ms (Lastfaktor 1,00,
/// Vergleich 60 / 69 ms) – Grenze 12000 ms“, einzeln ~5,5 s). Die Spitze wird hier künstlich nur während der gemessenen Arbeit erzeugt (eigene
/// Rechen-Threads), vorher und nachher ist Ruhe. Gegenprobe: ein echter Rückschritt (doppelte Arbeit, ohne Last) bleibt rot.
/// Läuft in der nicht parallelen Sammlung, weil die Tests absichtlich Last erzeugen.</summary>
[Collection("T0800 Thread-Pool-Hunger")]
public class T0804Lastmessung(ITestOutputHelper log)
{
    static long Spin(long n) { ulong x = 88172645463325252UL; for (long i = 0; i < n; i++) { x ^= x << 13; x ^= x >> 7; x ^= x << 17; } return (long)(x & 1); }
    const long Arbeit = 600_000_000; // einfädig etwa 0,8 s – lang genug, dass Hintergrundrauschen sich ausmittelt (wie die echten Zeittests: 5–13 s)

    static void Werk(bool parallel, int mal = 1)
    {
        long sink = 0;
        if (!parallel) sink = Spin(Arbeit * mal);
        else Parallel.For(0, 64 * Environment.ProcessorCount, _ => Interlocked.Add(ref sink, Spin(Arbeit * mal / 64)));
        GC.KeepAlive(sink);
    }

    /// <summary>Lastspitze nur während <paramref name="werk"/>: doppelt so viele eigene Rechen-Threads wie Kerne, danach sofort beendet.</summary>
    static void MitSpitze(Action werk)
    {
        var stop = false; var ts = new List<Thread>();
        for (var i = 0; i < 2 * Environment.ProcessorCount; i++) { var t = new Thread(() => { while (!Volatile.Read(ref stop)) GC.KeepAlive(Spin(100_000)); }) { IsBackground = true }; t.Start(); ts.Add(t); }
        try { werk(); }
        finally { Volatile.Write(ref stop, true); foreach (var t in ts) t.Join(); }
    }

    [Theory(DisplayName = "T-0804: Lastspitze nur während der Messung – vorher/nachher allein ergäbe Faktor 1, der Begleiter erkennt sie (Faktor > 1,3)")]
    [InlineData(false)]
    [InlineData(true)]
    public void Spitze_waehrend_der_messung(bool parallel)
    {
        var ruhig = Lastmessung.Best(2, () => Werk(parallel), parallel);
        var unterLast = Lastmessung.Measure(() => MitSpitze(() => Werk(parallel)), parallel);
        var langsamer = (double)unterLast.Ms / ruhig.Ms;
        var vorNach = Math.Max(1, Math.Min(unterLast.RefVor, unterLast.RefNach) / (parallel ? Lastmessung.BaseParallelMs : Lastmessung.BaseSingleMs));
        log.WriteLine($"{(parallel ? "parallel" : "einfädig")}: ruhig {ruhig}; mit Spitze {unterLast}; {langsamer:0.00}× langsamer; vorher/nachher allein {vorNach:0.00}");
        if (langsamer < 1.4 || vorNach >= 1.3) Ueberspringen.Weil($"Voraussetzung nicht erfüllt (Spitze {langsamer:0.00}× – mindestens 1,4× nötig; vorher/nachher {vorNach:0.00} – unter 1,3 nötig), Fremdlast auf dem Rechner. Kein Befund.");
        // vorher/nachher allein (die alte Lastmessung) hätte Faktor vorNach < 1,3 – die Spitze wäre unbemerkt geblieben
        Assert.True(unterLast.Faktor > 1.3, $"Begleiter hat die Spitze nicht gesehen: Faktor {unterLast.Faktor:0.00} bei {langsamer:0.00}× Verlangsamung");
    }

    [Theory(DisplayName = "T-0804 Gegenprobe: dreifache Arbeit ohne Fremdlast (echter Rückschritt) bleibt über der Grenze – der Begleiter kürzt die eigene Last heraus")]
    [InlineData(false)]
    [InlineData(true)]
    public void Rueckschritt_bleibt_rot(bool parallel)
    {
        var ruhig = Lastmessung.Best(2, () => Werk(parallel), parallel);
        var limit = (long)(ruhig.Ms * 1.3); // Grenze 30 % über der ruhigen Dauer
        // ruhigste von drei Messungen (kleinster Faktor) – eine zufällige Fremdlastspitze soll den Nachweis nicht verwischen
        var dreifach = Enumerable.Range(0, 3).Select(_ => Lastmessung.Measure(() => Werk(parallel, 3), parallel)).MinBy(m => m.Faktor)!;
        log.WriteLine($"{(parallel ? "parallel" : "einfädig")}: ruhig {ruhig}; dreifach {dreifach}; Grenze {limit} ms × {dreifach.Faktor:0.00} = {dreifach.Grenze(limit):0} ms");
        Assert.True(dreifach.Ms >= dreifach.Grenze(limit), $"Rückschritt würde durch den Lastfaktor verdeckt: {dreifach}");
    }

    [Fact(DisplayName = "T-0804: Lastfaktor bleibt zwischen 1 und MaxFaktor (4)")]
    public void Faktor_begrenzt()
    {
        var m = Lastmessung.Measure(() => Thread.Sleep(50), parallel: false);
        log.WriteLine(m.ToString());
        Assert.InRange(m.Faktor, 1, Lastmessung.MaxFaktor);
        Assert.Equal(4, Lastmessung.MaxFaktor);
    }
}
