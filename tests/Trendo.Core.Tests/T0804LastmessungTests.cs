using System.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0804 Punkt 1 (nach der Gegenprüfung): Lastmessung bleibt bei der vorsichtigen Regel „Last vorher UND nachher“ – ein Rückschritt im Code
/// darf nie durch den Lastfaktor verdeckt werden, auch nicht, wenn er eigene Threads startet oder unter Fremdlast läuft. Neu: die Fremdlast während
/// der Messung wird gemessen (Systemzeiten minus eigene Prozesszeit) und löst in <see cref="Lastmessung.Best"/> Wiederholungen aus.
/// Nicht parallele Sammlung, weil die Tests absichtlich Last erzeugen.</summary>
[Collection("T0800 Thread-Pool-Hunger")]
public class T0804Lastmessung(ITestOutputHelper log)
{
    static long Spin(long n) { ulong x = 88172645463325252UL; for (long i = 0; i < n; i++) { x ^= x << 13; x ^= x >> 7; x ^= x << 17; } return (long)(x & 1); }
    const long Arbeit = 300_000_000; // einfädig etwa 0,4 s

    static void Werk(bool parallel, int mal = 1)
    {
        long sink = 0;
        if (!parallel) sink = Spin(Arbeit * mal);
        else Parallel.For(0, 64 * Environment.ProcessorCount, _ => Interlocked.Add(ref sink, Spin(Arbeit * mal / 64)));
        GC.KeepAlive(sink);
    }

    /// <summary>Rückschritt, der eigene Rechen-Threads startet (2 × Kerne) und erst endet, wenn die Arbeit dreimal erledigt ist.</summary>
    static void RueckschrittMitThreads(bool parallel)
    {
        var stop = false; var ts = new List<Thread>();
        for (var i = 0; i < 2 * Environment.ProcessorCount; i++) { var t = new Thread(() => { while (!Volatile.Read(ref stop)) GC.KeepAlive(Spin(100_000)); }) { IsBackground = true }; t.Start(); ts.Add(t); }
        try { Werk(parallel, 3); }
        finally { Volatile.Write(ref stop, true); foreach (var t in ts) t.Join(); }
    }

    /// <summary>Fremdlast: eigene Hilfsprozesse (cmd.exe mit Endlosschleife), werden per PID beendet.</summary>
    sealed class Fremdprozesse : IDisposable
    {
        readonly List<Process> _ps = [];
        public Fremdprozesse(int anzahl)
        {
            for (var i = 0; i < anzahl; i++)
                _ps.Add(Process.Start(new ProcessStartInfo("cmd.exe", "/c for /l %i in (0,0,1) do rem") { CreateNoWindow = true, UseShellExecute = false })!);
            Thread.Sleep(300);
        }
        public void Dispose() { foreach (var p in _ps) { try { p.Kill(true); p.WaitForExit(5000); } catch (InvalidOperationException) { } p.Dispose(); } }
    }

    [Theory(DisplayName = "T-0804: unbelastet ist der Lastfaktor über 10 Läufe immer ≤ 1,05 (einfädig und parallel)")]
    [InlineData(false)]
    [InlineData(true)]
    public void Unbelastet_faktor_eins(bool parallel)
    {
        Ueberspringen.AufGitHubBrauchtDenPc("Lastfaktor ≤ 1,05 braucht einen eigenen Rechner; die geteilte virtuelle CPU des GitHub-Rechners liegt auch ohne Fremdlast bei 1,14–1,36 (Lauf 1 und 2)."); // T-0831

        var ms = Enumerable.Range(0, 10).Select(_ => Lastmessung.Measure(() => Werk(parallel), parallel)).ToList();
        foreach (var m in ms) log.WriteLine(m.ToString());
        var ruhig = ms.Where(m => m.Fremdlast < 0.1).ToList();
        if (ruhig.Count < 5) Ueberspringen.Weil($"Rechner nicht ruhig genug ({ruhig.Count}/10 Läufe mit Fremdlast unter 10 %) – Aussage nicht prüfbar.");
        Assert.All(ruhig, m => Assert.True(m.Faktor <= 1.05, $"unbelastet Faktor {m.Faktor:0.00}: {m}"));
    }

    [Theory(DisplayName = "T-0804: Lastspitze nur VOR der Messung vergrößert den Faktor nicht (kleinere der beiden Vergleichsarbeiten zählt)")]
    [InlineData(false)]
    [InlineData(true)]
    public void Spitze_vor_der_messung(bool parallel)
    {
        var stop = false; var ts = new List<Thread>();
        for (var i = 0; i < 2 * Environment.ProcessorCount; i++) { var t = new Thread(() => { while (!Volatile.Read(ref stop)) GC.KeepAlive(Spin(100_000)); }) { IsBackground = true }; t.Start(); ts.Add(t); }
        // die Spitze läuft während der Vergleichsarbeit vorher und endet mit Beginn der gemessenen Arbeit
        var m = Lastmessung.Measure(() => { Volatile.Write(ref stop, true); foreach (var t in ts) t.Join(); Werk(parallel); }, parallel);
        log.WriteLine(m.ToString());
        Assert.True(m.RefVor > m.RefNach * 1.3, $"Spitze hat die Vergleichsarbeit vorher nicht verlangsamt – Test ohne Aussage: {m}");
        if (m.RefNach / (parallel ? Lastmessung.BaseParallelMs : Lastmessung.BaseSingleMs) > 1.05) Ueberspringen.Weil($"Last auch nach der Messung (Vergleich nachher über dem Bezugswert) – nicht prüfbar: {m}");
        Assert.True(m.Faktor <= 1.05, $"Spitze vor der Messung hat den Faktor vergrößert: {m}");
    }

    [Theory(DisplayName = "T-0804 Gegenprobe: Rückschritt (dreifache Arbeit) bleibt rot – im selben Thread, mit eigenen Threads und unter Fremdlast")]
    [InlineData(false, "selber Thread", false)]
    [InlineData(true, "selber Thread", false)]
    [InlineData(false, "eigene Threads", false)]
    [InlineData(true, "eigene Threads", false)]
    [InlineData(false, "eigene Threads", true)]
    [InlineData(true, "eigene Threads", true)]
    public void Rueckschritt_bleibt_rot(bool parallel, string art, bool fremdlast)
    {
        var ruhig = Lastmessung.Best(2, () => Werk(parallel), parallel);
        var limit = (long)(ruhig.Ms * 1.3); // Grenze 30 % über der ruhigen Dauer
        using var fremd = fremdlast ? new Fremdprozesse(Environment.ProcessorCount) : null;
        Action rueck = art == "selber Thread" ? () => Werk(parallel, 3) : () => RueckschrittMitThreads(parallel);
        // jede Messung einzeln – nicht die günstigste herauspicken
        for (var i = 0; i < 2; i++)
        {
            var m = Lastmessung.Measure(rueck, parallel);
            log.WriteLine($"{(parallel ? "parallel" : "einfädig")}, {art}{(fremdlast ? ", Fremdlast" : "")}: ruhig {ruhig}; Rückschritt {m}; Grenze {limit} ms × {m.Faktor:0.00} = {m.Grenze(limit):0} ms");
            Assert.True(m.Ms >= m.Grenze(limit), $"Rückschritt würde durch den Lastfaktor verdeckt: {m}");
            // Korrekturrunde 2: ob eigene Threads als Fremdlast zählen, prüft Fremdlast_gemessen gegen eine Grundmessung – hier nicht fest,
            // sonst würde der Test neben anderen Sitzungen bzw. im Volltest rot, obwohl der Rückschritt korrekt erkannt ist
        }
    }

    [Fact(DisplayName = "T-0804: Fremdlast anderer Prozesse wird gemessen, eigene Threads nicht; Best misst bei gestörter Messung nach")]
    public void Fremdlast_gemessen()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("Systemzeiten nur unter Windows."); return; }
        // (1) fremde Prozesse werden erkannt, und Best misst dann nach – das gilt auch, wenn der Rechner schon belastet ist
        Lastmessung.Messung fremdM; int versuche = 0;
        using (new Fremdprozesse(Environment.ProcessorCount))
        {
            fremdM = Lastmessung.Measure(() => Werk(false), false);
            Lastmessung.Best(2, () => { versuche++; Werk(false); }, false);
        }
        log.WriteLine($"Fremdprozesse: {fremdM}; Best-Versuche unter Fremdlast: {versuche}");
        Assert.True(fremdM.Fremdlast >= 0.4, $"Fremdlast nicht erkannt: {fremdM}");
        Assert.Equal(2 + Lastmessung.ExtraVersuche, versuche);
        // (2) eigene Threads zählen nicht: Grundmessung ohne eigene Threads direkt davor, nur der Unterschied zählt (höchstens 10 Prozentpunkte).
        // Korrekturrunde 2: nicht mehr fest „< 25 %“ – neben anderen Sitzungen lag die Grund-Fremdlast schon bei 29–36 %.
        var grund = Lastmessung.Measure(() => Werk(false), false);
        var eigen = Lastmessung.Measure(() => RueckschrittMitThreads(false), false);
        log.WriteLine($"Grundmessung: {grund}; eigene Threads: {eigen}");
        if (grund.Fremdlast >= 0.10) Ueberspringen.Weil($"Grund-Fremdlast {grund.Fremdlast:P0} (ab 10 % nicht prüfbar) – ob eigene Threads als Fremdlast zählen, lässt sich so nicht trennen.");
        Assert.True(eigen.Fremdlast - grund.Fremdlast <= 0.10, $"eigene Threads zählten als Fremdlast: Grund {grund.Fremdlast:P0}, mit eigenen Threads {eigen.Fremdlast:P0}");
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
