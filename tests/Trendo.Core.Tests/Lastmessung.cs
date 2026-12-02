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

    /// <param name="Fremdlast">T-0804: Anteil der Rechenzeit des ganzen Rechners, den ANDERE Prozesse während der Messung belegt haben (0 … 1;
    /// Systemauslastung minus eigene Prozess-CPU, geteilt durch Wanduhr × Kerne). Nur Protokoll und Anlass für eine Wiederholung – nie Teil des Faktors.</param>
    /// <param name="EigenGc">T-0807: Anteil der Dauer, den die geprüfte Arbeit ALLEIN (ohne andere Tests im Prozess) höchstens in Speicherbereinigungs-Pausen
    /// verbringt – je Test gemessen und begründet. Nur wenn gesetzt, zählen GC-Pausen darüber als fremd (siehe <see cref="FremdGcMs"/>); sonst wie bisher.</param>
    public sealed record Messung(long Ms, double Faktor, double RefVor, double RefNach, double Fremdlast = 0, double GcPauseMs = 0, long AllokiertBytes = 0, int Gen2 = 0, double? EigenGc = null)
    {
        /// <summary>T-0807: GC-Pausen über dem eigenen Anteil (<see cref="EigenGc"/> × Dauer). Speicherbereinigung hält ALLE Threads des Prozesses an –
        /// im Volltest auch für Speicher, den parallel laufende andere Tests belegen (Katalog 0.9.124: 53 s Pausen in 162 s, allein 2–3 s in 25 s). Diese
        /// Zeit ist keine Rechenzeit des Programms. Ein Rückschritt im Programm bleibt rot: mehr Rechenzeit wird nie gutgeschrieben, und eigene Pausen
        /// bis <see cref="EigenGc"/> zählen voll.</summary>
        public double FremdGcMs => EigenGc is { } eigen ? Math.Max(0, GcPauseMs - eigen * Ms) : 0;
        /// <summary>Grenze × Lastfaktor, dazu fremde GC-Pausen (<see cref="FremdGcMs"/>) – insgesamt höchstens Grenze × <see cref="MaxFaktor"/>.</summary>
        public double Grenze(long limit) => Math.Min(limit * MaxFaktor, limit * Faktor + FremdGcMs);
        public override string ToString() => $"{Ms} ms (Lastfaktor {Faktor:0.00}, Vergleich {RefVor:0} / {RefNach:0} ms, Fremdlast während {Fremdlast:P0}, GC-Pausen während {GcPauseMs:0} ms"
            + (EigenGc is { } e ? $", davon fremd über {e:P0} eigenem Anteil {FremdGcMs:0} ms" : "") + $", allokiert {AllokiertBytes / 1048576.0:0} MB, Gen2-Läufe {Gen2})";
        /// <summary>T-0804: gestört – Fremdlast oder GC-Pausen (auch durch andere Tests im selben Prozess) über <see cref="GcGestoert"/> der Dauer.</summary>
        public bool Gestoert => Fremdlast >= FremdlastGestoert || Ms > 0 && GcPauseMs / Ms >= GcGestoert;
    }

    /// <summary>T-0804: höchster Lastfaktor – wie <see cref="Lastvergleich.MaxFaktor"/> (Begründung dort). Darüber sagt die Messung nichts mehr aus.</summary>
    public const double MaxFaktor = Lastvergleich.MaxFaktor;

    /// <summary>T-0804 (Korrekturrunde): Fremdlast während einer Messung – Systemzeiten (GetSystemTimes) minus eigene Prozesszeit (GetProcessTimes).
    /// Eigene Threads der geprüften Arbeit zählen damit NIE als Fremdlast.</summary>
    sealed class Fremdlastmesser
    {
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr h, out long creation, out long exit, out long kernel, out long user);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        readonly long _idle, _kernel, _user, _own; readonly bool _ok;
        public Fremdlastmesser() => _ok = Lesen(out _idle, out _kernel, out _user, out _own);
        static bool Lesen(out long idle, out long kernel, out long user, out long own)
        {
            idle = kernel = user = own = 0;
            if (!OperatingSystem.IsWindows()) return false;
            if (!GetSystemTimes(out idle, out kernel, out user) || !GetProcessTimes(GetCurrentProcess(), out _, out _, out var k, out var u)) return false;
            own = k + u; return true;
        }
        /// <summary>Anteil 0 … 1 der gesamten Rechenzeit aller Kerne, den andere Prozesse belegt haben.</summary>
        public double Anteil()
        {
            if (!_ok || !Lesen(out var idle, out var kernel, out var user, out var own)) return 0;
            double total = (kernel - _kernel) + (user - _user); // Kernzeit enthält die Leerlaufzeit
            if (total <= 0) return 0;
            var busy = total - (idle - _idle);
            return Math.Clamp((busy - (own - _own)) / total, 0, 1);
        }
    }

    /// <summary>Misst <paramref name="a"/> mit Vergleichsmessung davor und danach (Faktor aus der KLEINEREN der beiden – nur Last, die vorher UND nachher
    /// da war, zählt). T-0804 Korrekturrunde: Die begleitende Stichprobe aus dem ersten T-0804-Stand ist wieder entfernt – sie schwankte ohne Last
    /// (1,00 … 1,31), wurde durch eine Spitze vor der Messung zu groß und zählte eigene Threads eines Rückschritts als Last (Gegenprüfung M1/M2).
    /// Lieber ein seltener Wackler als ein verdeckter Rückschritt. Neu ist nur die gemessene Fremdlast (<see cref="Messung.Fremdlast"/>): sie fließt
    /// nicht in den Faktor, sondern veranlasst in <see cref="Best"/> zusätzliche Wiederholungen. Begrenzt auf 1 … <see cref="MaxFaktor"/>.</summary>
    public static Messung Measure(Action a, bool parallel, double? eigenGc = null)
    {
        var bezug = parallel ? BaseParallelMs : BaseSingleMs;
        var r0 = Reference(parallel);
        var fremd = new Fremdlastmesser(); var gc0 = GC.GetTotalPauseDuration(); var alloc0 = GC.GetTotalAllocatedBytes(false); var g20 = GC.CollectionCount(2);
        var sw = Stopwatch.StartNew(); a(); var ms = sw.ElapsedMilliseconds;
        var anteil = fremd.Anteil(); var gcPause = (GC.GetTotalPauseDuration() - gc0).TotalMilliseconds;
        var alloc = GC.GetTotalAllocatedBytes(false) - alloc0; var g2 = GC.CollectionCount(2) - g20; // T-0807: Prozess-weit (auch andere Tests)
        var r1 = Reference(parallel);
        return new Messung(ms, Math.Clamp(Math.Min(r0, r1) / bezug, 1, MaxFaktor), r0, r1, anteil, gcPause, alloc, g2, eigenGc);
    }

    /// <summary>Ab diesem Anteil Fremdlast während einer Messung gilt sie als gestört und <see cref="Best"/> misst bis zu <see cref="ExtraVersuche"/>-mal nach.</summary>
    public const double FremdlastGestoert = 0.25;
    public const int ExtraVersuche = 3;
    /// <summary>GC-Pausen ab diesem Anteil der Dauer gelten als gestört. Ruhig liegt allokationsstarke Arbeit (Edge_lines_fast) schon bei ~38 % (2,5 s von 6,6 s),
    /// daher höher als bei der Fremdlast.</summary>
    public const double GcGestoert = 0.5;

    /// <summary>Kürzeste von <paramref name="n"/> Messungen (nach Dauer, Korrekturrunde: nicht mehr nach Dauer/Faktor – das wählte systematisch den
    /// größten Faktor). T-0804: War die kürzeste Messung gestört (<see cref="Messung.Gestoert"/>: Fremdlast ≥ <see cref="FremdlastGestoert"/> oder GC-Pausen ≥ <see cref="GcGestoert"/>), wird bis zu <see cref="ExtraVersuche"/>-mal
    /// nachgemessen. Das kann eine Fremdlastspitze ausgleichen, nie einen Rückschritt verdecken: auch die ruhige Wiederholung ist dann zu langsam.</summary>
    // Korrekturrunde 2 (K2): Die Nachmessungen sind bewusst auf ExtraVersuche (3) begrenzt. Ein Rückschritt, der nur GELEGENTLICH langsam ist
    // (z. B. nur bei bestimmten Daten oder Zeitpunkten), würde bei beliebig vielen Versuchen eher einmal einen schnellen Lauf erwischen und so grün
    // werden. Mehr Versuche als n + 3 gibt es deshalb nicht, und nachgemessen wird nur, wenn die bisher kürzeste Messung gestört war.
    public static Messung Best(int n, Action a, bool parallel)
    {
        Messung? best = null;
        for (var i = 0; i < n + ExtraVersuche; i++)
        {
            if (i >= n && !best!.Gestoert) break;
            var m = Measure(a, parallel);
            if (best is null || m.Ms < best.Ms) best = m;
        }
        return best!;
    }

    /// <summary>Prüft Dauer &lt; Grenze × Lastfaktor und schreibt Messwert, Faktor und Grenze ins Protokoll.</summary>
    public static void Below(ITestOutputHelper log, string name, Messung m, long limit)
    {
        log.WriteLine($"{name}: {m}, Grenze {limit} ms × {m.Faktor:0.00}{(m.FremdGcMs > 0 ? $" + fremde GC-Pausen {m.FremdGcMs:0} ms" : "")} = {m.Grenze(limit):0} ms (höchstens × {MaxFaktor})");
        Assert.True(m.Ms < m.Grenze(limit), $"{name}: {m} – Grenze {limit} ms × {m.Faktor:0.00}{(m.FremdGcMs > 0 ? $" + fremde GC-Pausen {m.FremdGcMs:0} ms" : "")} = {m.Grenze(limit):0} ms");
    }
}
