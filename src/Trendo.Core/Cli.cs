using System.Diagnostics;

namespace Trendo.Core;

/// <summary>Startet ein Kommandozeilenprogramm ohne Shell, mit Zeitlimit. Gibt Exitcode und Ausgabe zurück.</summary>
public static class Cli
{
    /// <param name="Incomplete">T-0802: Die Ausgabe ließ sich nicht bis zum Ende lesen (ein gestartetes Unterprogramm hielt sie offen, oder das Lesen lief ab).
    /// Dann ist der Lauf nie <see cref="Result.Ok"/> – auch bei Exit 0 –, und <see cref="Result.Err"/> nennt den Grund.</param>
    public sealed record Result(int Exit, string Out, string Err, bool Incomplete = false) { public bool Ok => Exit == 0 && !Incomplete; }

    /// <summary>T-0802: Ersatz-Exitcode für Aufrufer, die nur den Exitcode weiterreichen – unvollständige Ausgabe bei Exit 0.</summary>
    public const int IncompleteExit = -4;

    /// <summary>T-0802: Meldung, wenn die Ausgabe unvollständig ist.</summary>
    public const string IncompleteText = "Ausgabe unvollständig: ein gestartetes Unterprogramm hält die Ausgabe noch offen – das Ergebnis gilt nicht als Erfolg.";

    /// <summary>T-0805: echter Grund eines nicht erfolgreichen Laufs für Meldungen – bei unvollständiger Ausgabe <see cref="IncompleteText"/>, sonst „Exit N“.
    /// Vorher zeigten Meldungen bei Exit 0 mit unvollständiger Ausgabe „✕ Exit 0“.</summary>
    public static string Grund(Result r) => r.Incomplete ? IncompleteText : $"Exit {r.Exit}";

    /// <summary>T-0805 (Korrekturrunde): Zusatz in Klammern für eine Meldung, die schon „nicht bestanden“ sagt – bei Exit 0 ohne Unvollständigkeit leer
    /// (vorher „✕ Tests nicht bestanden: … (Exit 0)“), sonst „ (Exit N)“ bzw. der Grund.</summary>
    public static string Zusatz(Result r) => r.Exit == 0 && !r.Incomplete ? "" : $" ({Grund(r)})";

    public static string? Find(string name)
    {
        if (Path.IsPathRooted(name)) return File.Exists(name) ? name : null;
        var exts = OperatingSystem.IsWindows() ? new[] { ".exe", ".cmd", ".bat", "" } : new[] { "" };
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            foreach (var e in exts) { var p = Path.Combine(dir, name + e); if (File.Exists(p)) return p; }
        return null;
    }

    /// <param name="encoding">Kodierung der Ausgabe; ohne Angabe die der Konsole. Python mit PYTHONIOENCODING=utf-8 braucht UTF-8, sonst werden Umlaute verstümmelt.</param>
    public static Result Run(string exe, IEnumerable<string> args, string? cwd = null, int timeoutMs = 60000, IDictionary<string, string>? env = null, System.Text.Encoding? encoding = null)
    {
        var psi = new ProcessStartInfo(Find(exe) ?? exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = cwd ?? Environment.CurrentDirectory };
        if (encoding is not null) { psi.StandardOutputEncoding = encoding; psi.StandardErrorEncoding = encoding; }
        foreach (var a in args) psi.ArgumentList.Add(a);
        if (env is not null) foreach (var kv in env) psi.Environment[kv.Key] = kv.Value;
        try
        {
            var started = Stopwatch.StartNew();
            using var p = Process.Start(psi)!;
            // T-0800: Ausgabe auf eigenen Threads lesen statt über den Thread-Pool. Unter Volllast (viele blockierte Pool-Threads) kam das Auslesen
            // sonst erst nach Ablauf der Wartezeit dran – der Lauf galt als erfolgreich (Exit 0), die Ausgabe war aber leer.
            var o = ReadAll(p.StandardOutput); var e = ReadAll(p.StandardError);
            if (!p.WaitForExit(timeoutMs)) { try { p.Kill(true); } catch { } return new(-2, o.IsCompleted ? o.Result : "", "Zeitüberschreitung"); }
            // Ein Kindprozess kann die geerbte Ausgabe offen halten: nicht unbegrenzt auf das Ende der Ausgabe warten
            // T-0620: auf langsamen oder ausgelasteten Rechnern braucht das Auslesen länger – der Rest des Zeitlimits, mindestens 10 s
            if (!Task.WaitAll([o, e], (int)Math.Max(10000, timeoutMs - started.ElapsedMilliseconds))) return new(p.ExitCode, o.IsCompleted ? o.Result : "", (e.IsCompleted ? e.Result + "\n" : "") + IncompleteText, true); // T-0802: nicht als Erfolg melden
            return new(p.ExitCode, o.Result, e.Result);
        }
        catch (Exception ex) { return new(-1, "", ex.Message); }
    }

    /// <summary>T-0800: liest einen Datenstrom bis zum Ende auf einem eigenen Thread (unabhängig von einem ausgelasteten Thread-Pool).</summary>
    static Task<string> ReadAll(StreamReader r) =>
        Task.Factory.StartNew(r.ReadToEnd, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    /// <summary>Exitcode von <see cref="RunStreamAsync"/> nach „Abbrechen“.</summary>
    public const int Cancelled = -3;

    /// <summary>T-0681: wie <see cref="Run"/>, aber ohne den Aufrufer zu blockieren: Die Ausgabe kommt Zeile für Zeile über <paramref name="onLine"/>
    /// (aus einem Hintergrund-Thread), und über <paramref name="ct"/> lässt sich der Lauf abbrechen – dann wird der gestartete Prozess samt seinen
    /// Unterprozessen beendet (Exit <see cref="Cancelled"/>). Zeitlimit wie bisher (Exit -2).</summary>
    /// <param name="onStart">Meldet die Prozessnummer des gestarteten Programms.</param>
    public static async Task<Result> RunStreamAsync(string exe, IEnumerable<string> args, string? cwd, Action<string>? onLine, CancellationToken ct, int timeoutMs = 120000, Action<int>? onStart = null, IDictionary<string, string>? env = null, System.Text.Encoding? encoding = null, bool nurDieseUmgebung = false)
    {
        var psi = new ProcessStartInfo(Find(exe) ?? exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = cwd ?? Environment.CurrentDirectory };
        if (nurDieseUmgebung) psi.Environment.Clear(); // T-0825c: das Programm sieht nur die übergebenen Werte, nicht die Umgebung von Trendo
        if (encoding is not null) { psi.StandardOutputEncoding = encoding; psi.StandardErrorEncoding = encoding; }
        foreach (var a in args) psi.ArgumentList.Add(a);
        if (env is not null) foreach (var kv in env) psi.Environment[kv.Key] = kv.Value;
        Process p;
        try { p = Process.Start(psi) ?? throw new InvalidOperationException("Das Programm ließ sich nicht starten."); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException) { return new(-1, "", ex.Message); }
        using (p)
        {
            onStart?.Invoke(p.Id);
            var o = new System.Text.StringBuilder(); var e = new System.Text.StringBuilder();
            // T-0800: Zeilen auf eigenen Threads lesen (nicht über den Thread-Pool) – unter Volllast blieb die Ausgabe sonst liegen und das
            // gestartete Programm blockierte beim Schreiben
            void Pump(StreamReader r, System.Text.StringBuilder sb)
            {
                try { while (r.ReadLine() is { } l) { lock (sb) sb.AppendLine(l); onLine?.Invoke(l); } }
                catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }
            }
            string Text(System.Text.StringBuilder sb) { lock (sb) return sb.ToString(); }
            Task Own(Action a) => Task.Factory.StartNew(a, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            var pumps = Task.WhenAll(Own(() => Pump(p.StandardOutput, o)), Own(() => Pump(p.StandardError, e)));
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limit.CancelAfter(timeoutMs);
            try { await p.WaitForExitAsync(limit.Token).ConfigureAwait(false); }
            catch (OperationCanceledException)
            {
                try { p.Kill(entireProcessTree: true); } catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) { }
                try { await p.WaitForExitAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false); } catch (TimeoutException) { }
                await Task.WhenAny(pumps, Task.Delay(2000, CancellationToken.None)).ConfigureAwait(false);
                return ct.IsCancellationRequested ? new(Cancelled, Text(o), (Text(e) + "\nAbgebrochen").Trim()) : new(-2, Text(o), (Text(e) + "\nZeitüberschreitung").Trim());
            }
            // Ein Kindprozess kann die geerbte Ausgabe offen halten: nicht unbegrenzt auf das Ende der Ausgabe warten
            if (await Task.WhenAny(pumps, Task.Delay(10000, CancellationToken.None)).ConfigureAwait(false) != pumps) return new(p.ExitCode, Text(o), (Text(e) + "\n" + IncompleteText).Trim(), true); // T-0802: nicht als Erfolg melden
            return new(p.ExitCode, Text(o), Text(e));
        }
    }
}
