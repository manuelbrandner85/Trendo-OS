using System.Diagnostics;
using System.Text;

namespace Trendo.Core.Tests;

/// <summary>T-0826f: Echtlauf eines Fremdprogramms (Node, Chrome über Node …) mit Zeitgrenze, die unter Last nicht fälschlich zuschlägt.
/// <para>Bisher galt eine feste Zeit (z. B. 180 s). Im sechsten Volltest lief „W3, W2, Z5, W4 in echtem Chrome“ ruhig in 7 s, unter Volllast in
/// über 180 s – die feste Grenze schlug zu, ohne zu zeigen, ob das Programm noch arbeitete oder hing.</para>
/// <list type="bullet">
/// <item>Das Programm und alle Unterprozesse (Chrome-Hilfsprozesse) laufen in einem Job-Objekt (<see cref="ProcessJob"/>).</item>
/// <item>„Arbeitet noch“ heißt: in den letzten <c>idle</c> Sekunden ist Rechenzeit im Job hinzugekommen (mindestens 50 ms) oder neue Ausgabe.
/// Steht beides so lange still, hängt das Programm: Abbruch mit Meldung „keine Arbeit seit …“ – rot.</item>
/// <item>Feste Obergrenze <c>max</c> wie bei Lipsync (T-0826d): auch ein arbeitendes Programm wird dann beendet – rot.</item>
/// <item>Am Ende werden alle Prozesse des Jobs beendet und abgewartet (nichts bleibt liegen).</item>
/// </list></summary>
public static class EchtLauf
{
    public sealed record Ergebnis(int ExitCode, string Out, string Err, TimeSpan Dauer, TimeSpan Rechenzeit, string? Abbruch)
    {
        public bool Ok => Abbruch is null && ExitCode == 0;
        /// <summary>Für Assert-Meldungen: Abbruchgrund, Dauer, Rechenzeit und Ausgabe.</summary>
        public string Text => (Abbruch is null ? "" : Abbruch + "\n") + $"Exit {ExitCode}, Dauer {Dauer.TotalSeconds:0.0} s, Rechenzeit {Rechenzeit.TotalSeconds:0.0} s\n" + Out + Err;
    }

    /// <summary>Startet <paramref name="exe"/> und wartet auf das Ende. <paramref name="idle"/>: so lange darf weder Rechenzeit noch Ausgabe
    /// hinzukommen (Standard 90 s); <paramref name="max"/>: Obergrenze (Standard 10 min).</summary>
    public static Ergebnis Run(string exe, IEnumerable<string> args, string? cwd = null, TimeSpan? idle = null, TimeSpan? max = null)
    {
        var stillLimit = idle ?? TimeSpan.FromSeconds(90); var maxLimit = max ?? TimeSpan.FromMinutes(10);
        var psi = new ProcessStartInfo(Cli.Find(exe) ?? exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = cwd ?? Environment.CurrentDirectory };
        foreach (var a in args) psi.ArgumentList.Add(a);
        var sw = Stopwatch.StartNew();
        using var job = new ProcessJob();
        using var p = Process.Start(psi)!;
        job.Add(p); // Unterprozesse, die p danach startet, landen automatisch im Job
        var o = new StringBuilder(); var e = new StringBuilder(); var gelesen = new long[1]; // Zeichen aus beiden Strömen
        var to = Reader(p.StandardOutput, o, gelesen); var te = Reader(p.StandardError, e, gelesen);
        string? stop = null; var lastCpu = job.CpuTime; var lastOut = 0L; var lastWork = sw.Elapsed;
        while (!p.WaitForExit(1000))
        {
            var cpu = job.CpuTime; var len = Interlocked.Read(ref gelesen[0]);
            if (cpu - lastCpu >= TimeSpan.FromMilliseconds(50) || len != lastOut) { lastCpu = cpu; lastOut = len; lastWork = sw.Elapsed; }
            if (sw.Elapsed - lastWork > stillLimit) { stop = $"Zeitüberschreitung: seit {stillLimit.TotalSeconds:0} s keine Arbeit (weder Rechenzeit noch Ausgabe) – das Programm hängt."; break; }
            if (sw.Elapsed > maxLimit) { stop = $"Zeitüberschreitung: Obergrenze {maxLimit.TotalMinutes:0.#} min erreicht, obwohl das Programm noch arbeitete."; break; }
        }
        var rechen = job.CpuTime;
        job.TerminateAndWait(TimeSpan.FromSeconds(60)); // beim Abbruch alles, sonst übrig gebliebene Hilfsprozesse (z. B. Chrome) nicht liegen lassen
        Task.WaitAll([to, te], TimeSpan.FromSeconds(30));
        var exit = p.HasExited ? p.ExitCode : -2;
        lock (o) lock (e) return new(stop is null ? exit : -2, o.ToString(), e.ToString(), sw.Elapsed, rechen, stop);
    }

    /// <summary>Liest auf eigenem Thread (wie <c>Cli.Run</c> seit T-0800 – ein voller Thread-Pool hält das Auslesen sonst auf) und zählt die Zeichen.</summary>
    static Task Reader(StreamReader r, StringBuilder into, long[] gelesen) => Task.Factory.StartNew(() =>
    {
        var buf = new char[4096]; int n;
        while ((n = r.Read(buf, 0, buf.Length)) > 0) { lock (into) into.Append(buf, 0, n); Interlocked.Add(ref gelesen[0], n); }
    }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
}
