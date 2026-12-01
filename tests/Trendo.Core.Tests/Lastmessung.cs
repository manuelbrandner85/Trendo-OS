using System.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0760: lastrobuste Zeitmessung für Zeittests. Die Grenze bleibt, wie sie ist – sie wird nur um den Faktor verlängert, um den der
/// Rechner gerade nachweislich langsamer ist: unmittelbar vor und nach der gemessenen Arbeit läuft eine feste Vergleichsarbeit (Ganzzahl-Rechnung,
/// einfädig oder auf allen Kernen – wie die gemessene Arbeit), und deren Dauer wird mit dem ungestört gemessenen Bezugswert dieses Rechners
/// verglichen. Es zählt die kleinere der beiden Vergleichsmessungen (vorsichtig: nur Last, die vorher UND nachher da war). Faktor ≥ 1.
/// <para>Warum so: Wandzeit allein schlägt unter Fremdlast (Volltest, parallele Sitzungen) fehl; reine CPU-Zeit übersähe Verlangsamungen durch
/// Warten (Sperren, Schlafen) und misst bei paralleler Arbeit die Summe aller Kerne; eine eigene nicht parallele Sammlung hilft nur gegen Last im
/// eigenen Testprozess (die Fix16/Fix20-Tests lagen schon darin und fielen trotzdem). Die Vergleichsarbeit merkt jede Last – egal woher – und
/// bleibt von einer Verlangsamung des geprüften Codes unberührt: ein Rückschritt im Code wird weiter rot.</para></summary>
public static class Lastmessung
{
    /// <summary>Dauer der Vergleichsarbeit auf dem Bezugsrechner (16 logische Kerne): kleinster Wert aus 20 Messungen am 23.11.2026
    /// (Rohwerte in reports/T-0760/zeittests/bezug-ruhig.txt). Gemessen wurde bei etwa 35 % Fremdlast – ungestört wäre die Vergleichsarbeit eher
    /// schneller; der Lastfaktor fällt dadurch eher zu klein aus (strenger), nie zu groß. Auf schnelleren Rechnern ist der Faktor 1 – die Grenze gilt unverändert.</summary>
    public const double BaseSingleMs = 55, BaseParallelMs = 86;
    const long Work = 40_000_000;

    static long Spin(long n) { ulong x = 88172645463325252UL; for (long i = 0; i < n; i++) { x ^= x << 13; x ^= x >> 7; x ^= x << 17; } return (long)(x & 1); }

    /// <summary>Dauer der Vergleichsarbeit in ms – einfädig, oder parallel wie der geprüfte Code (Parallel.For über kleine Stücke der Gesamtarbeit,
    /// also dieselbe Thread-Pool-Planung: was den Code unter Last ausbremst, bremst auch die Vergleichsarbeit).</summary>
    public static double Reference(bool parallel)
    {
        var sw = Stopwatch.StartNew(); long sink = 0;
        if (!parallel) sink = Spin(Work);
        else { const int Pieces = 64; Parallel.For(0, Pieces * Environment.ProcessorCount, _ => Interlocked.Add(ref sink, Spin(Work / Pieces))); }
        GC.KeepAlive(sink);
        return sw.Elapsed.TotalMilliseconds;
    }

    /// <param name="Waehrend">T-0804: Lastfaktor aus den begleitenden Stichproben während der Messung (1, wenn zu wenige Stichproben).</param>
    public sealed record Messung(long Ms, double Faktor, double RefVor, double RefNach, double Waehrend = 1)
    {
        public double Grenze(long limit) => limit * Faktor;
        public override string ToString() => $"{Ms} ms (Lastfaktor {Faktor:0.00}, Vergleich {RefVor:0} / {RefNach:0} ms, während {Waehrend:0.00})";
    }

    /// <summary>T-0804: höchster Lastfaktor – wie <see cref="Lastvergleich.MaxFaktor"/> (Begründung dort). Darüber sagt die Messung nichts mehr aus.</summary>
    public const double MaxFaktor = Lastvergleich.MaxFaktor;

    /// <summary>Ein kurzer, fester Rechenhappen der begleitenden Stichprobe (1/40 der Vergleichsarbeit, unbelastet etwa 1,4 ms).</summary>
    const long Happen = Work / 40;

    /// <summary>T-0804: begleitende Last-Stichprobe auf eigenem Thread. Rechnet fortlaufend kurze, feste Happen und misst zweierlei:
    /// <list type="bullet">
    /// <item>die mittlere Dauer der Happen – sie steigt, wenn der Kern langsamer rechnet (z. B. weil sich zwei Threads einen Kern per Hyperthreading teilen);</item>
    /// <item>den Rechenzeit-Anteil des Begleiters (eigene CPU-Zeit / Wanduhr, Windows: GetThreadTimes) – er sinkt, wenn mehr Threads rechnen wollen,
    /// als Kerne da sind (Zeitscheiben). Diesen Anteil verfälscht Hyperthreading nicht.</item>
    /// </list>
    /// Wird der Rechner während der Messung langsamer (Lastspitze), zeigt sich das in mindestens einer der beiden Größen – auch wenn vor und nach der
    /// Messung Ruhe war.</summary>
    sealed class Begleiter : IDisposable
    {
        readonly Thread _t; volatile bool _stop; double _sum; int _n; readonly object _lock = new();
        long _cpu0 = -1, _cpu; double _wall0, _wall;
        public Begleiter()
        {
            _t = new Thread(() =>
            {
                var uhr = Stopwatch.StartNew();
                while (!_stop)
                {
                    var t0 = uhr.Elapsed.TotalMilliseconds; GC.KeepAlive(Spin(Happen)); var t1 = uhr.Elapsed.TotalMilliseconds;
                    var cpu = ThreadCpu();
                    lock (_lock)
                    {
                        _sum += t1 - t0; _n++;
                        if (cpu >= 0) { if (_cpu0 < 0) { _cpu0 = cpu; _wall0 = t1; } _cpu = cpu; _wall = t1; }
                    }
                }
            }) { IsBackground = true, Name = "Lastmessung-Begleiter" };
            _t.Start();
        }
        /// <summary>Mittlere Happen-Dauer, Anzahl und Rechenzeit-Anteil (NaN, wenn nicht messbar).</summary>
        public (double Mittel, int Anzahl, double Anteil) Stand
        {
            get
            {
                lock (_lock)
                {
                    var anteil = _cpu0 >= 0 && _wall - _wall0 > 20 ? (_cpu - _cpu0) / 10_000.0 / (_wall - _wall0) : double.NaN; // CPU-Zeit in 100-ns-Schritten
                    return (_n == 0 ? 0 : _sum / _n, _n, anteil);
                }
            }
        }
        public void Dispose() { _stop = true; _t.Join(); }

        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GetThreadTimes(IntPtr h, out long creation, out long exit, out long kernel, out long user);
        /// <summary>CPU-Zeit (Kern + Benutzer) des aufrufenden Threads in 100-ns-Schritten; −1 außerhalb von Windows.</summary>
        static long ThreadCpu() => OperatingSystem.IsWindows() && GetThreadTimes(GetCurrentThread(), out _, out _, out var k, out var u) ? k + u : -1;
    }

    /// <summary>Misst <paramref name="a"/> mit Vergleichsmessung davor und danach – und (T-0804) mit begleitenden Stichproben währenddessen.
    /// <para>Faktor = größter aus (a) vorher/nachher wie bisher (kleinere der beiden Vergleichsarbeiten / Bezugswert) und (b) „während“ =
    /// Vergleichsarbeit vorher / Bezugswert × größere der beiden Verlangsamungen des Begleiters: Happen-Dauer (während / Bezug) und
    /// Rechenzeit-Anteil (Bezug / während). Der Bezug für (b) ist eine zweite Vergleichsarbeit vorher MIT Begleiter, also unter denselben
    /// Bedingungen wie die Messung (einfädig bzw. alle Kerne belegt + Begleiter): die eigene Rechenlast der geprüften Arbeit kürzt sich heraus.
    /// Ein Rückschritt im Code macht die Arbeit länger, nicht die Happen und nicht den Anteil – er bleibt rot (Test T0804Lastmessung).
    /// Begrenzt auf 1 … <see cref="MaxFaktor"/>.</para></summary>
    public static Messung Measure(Action a, bool parallel)
    {
        var bezug = parallel ? BaseParallelMs : BaseSingleMs;
        var r0 = Reference(parallel);
        (double Mittel, int Anzahl, double Anteil) c0;
        using (var b = new Begleiter()) { Reference(parallel); c0 = b.Stand; }
        (double Mittel, int Anzahl, double Anteil) cw; long ms;
        using (var b = new Begleiter()) { var sw = Stopwatch.StartNew(); a(); ms = sw.ElapsedMilliseconds; cw = b.Stand; }
        var r1 = Reference(parallel);
        var vorNach = Math.Min(r0, r1) / bezug;
        var waehrend = 1.0;
        if (c0.Anzahl >= 3 && cw.Anzahl >= 3 && c0.Mittel > 0)
        {
            var happen = cw.Mittel / c0.Mittel;
            var anteil = double.IsNaN(c0.Anteil) || double.IsNaN(cw.Anteil) || cw.Anteil <= 0 ? 1 : c0.Anteil / cw.Anteil;
            waehrend = Math.Max(1, r0 / bezug) * Math.Max(happen, anteil); // schnellerer Rechner als der Bezug: Verlangsamung gegenüber seinem eigenen ruhigen Stand
        }
        return new Messung(ms, Math.Clamp(Math.Max(vorNach, waehrend), 1, MaxFaktor), r0, r1, waehrend);
    }

    /// <summary>Kleinste von <paramref name="n"/> Messungen (bezogen auf ihre Grenze) – wie die bisherigen Min2/Min3.</summary>
    public static Messung Best(int n, Action a, bool parallel)
    {
        Messung? best = null;
        for (var i = 0; i < n; i++) { var m = Measure(a, parallel); if (best is null || m.Ms / m.Faktor < best.Ms / best.Faktor) best = m; }
        return best!;
    }

    /// <summary>Prüft Dauer &lt; Grenze × Lastfaktor und schreibt Messwert, Faktor und Grenze ins Protokoll.</summary>
    public static void Below(ITestOutputHelper log, string name, Messung m, long limit)
    {
        log.WriteLine($"{name}: {m}, Grenze {limit} ms × {m.Faktor:0.00} = {m.Grenze(limit):0} ms");
        Assert.True(m.Ms < m.Grenze(limit), $"{name}: {m} – Grenze {limit} ms × {m.Faktor:0.00}");
    }
}
