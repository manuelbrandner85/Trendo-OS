using System.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0804 Punkt 3: Die Prozessbeobachtung der LibreOffice-Kopie (<see cref="T0776_LoKopie.Run"/>) verpasste unter Last kurzlebige Prozesse,
/// weil sie nur abtastete (erst 50 ms, seit T-0800 20 ms). Jetzt meldet ein Job-Objekt jeden neuen Prozess als Ereignis. Nachweis mit kurzlebigen
/// Kindprozessen (20× hostname.exe, je wenige Millisekunden) – die Abtastung allein verpasste in 2 von 3 Läufen einen davon (19/20), die Ereignisse
/// sahen in allen Läufen alle 20.
/// Ersatz-„Installation“ wie in LoKopie_watch: cmd.exe als program\soffice.exe; die Kindprozesse sind echte Windows-Programme.</summary>
[Collection("T0800 Thread-Pool-Hunger")]
public class T0804LoBeobachtung(ITestOutputHelper log)
{
    [Fact(DisplayName = "T-0804: LibreOffice-Kopie – zwanzig kurzlebige Kindprozesse (hostname.exe) werden alle beobachtet, auch unter künstlicher Last")]
    public void Kurzlebige_kindprozesse()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows (Job-Objekt, Prozessliste über Toolhelp)."); return; }
        if (!File.Exists(Path.Combine(Environment.SystemDirectory, "hostname.exe"))) { Ueberspringen.Weil("hostname.exe fehlt auf diesem PC."); return; }
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0804-lo-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(dir);
        T0776_LoKopie? fx = null;
        var stop = false; var last = new List<Thread>();
        try
        {
            var inst = Path.Combine(dir, "libreoffice"); Directory.CreateDirectory(Path.Combine(inst, "program"));
            var fake = Path.Combine(inst, "program", "soffice.exe"); File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), fake);
            fx = new T0776_LoKopie();
            var exe = fx.Exe(fake);
            fx.BeginCase();
            // künstliche Last mit eigenen Threads (so viele wie Kerne) – die Abtastung kommt dann noch seltener dran
            for (var i = 0; i < Environment.ProcessorCount; i++) { var t = new Thread(() => { ulong x = 1; while (!Volatile.Read(ref stop)) { x ^= x << 13; x ^= x >> 7; x ^= x << 17; } GC.KeepAlive(x); }) { IsBackground = true }; t.Start(); last.Add(t); }
            var run = fx.Run(exe, ["/c", @"for /l %i in (1,1,20) do %SystemRoot%\System32\hostname.exe >nul"]); // Windows-eigenes hostname.exe: lebt nur wenige Millisekunden
            Volatile.Write(ref stop, true); foreach (var t in last) t.Join();
            var hostnames = run.Own.Count(x => x.Contains("hostname.exe", StringComparison.OrdinalIgnoreCase));
            log.WriteLine($"eigene ({run.Own.Count}): {string.Join("; ", run.Own)}");
            Assert.True(run.Result.Ok, run.Result.Err);
            Assert.Contains(run.Own, x => x.Contains("soffice.exe", StringComparison.OrdinalIgnoreCase) && x.Contains(Path.GetFullPath(fx.CopyDir!), StringComparison.OrdinalIgnoreCase));
            Assert.Equal(20, hostnames);
            Assert.Equal(20, run.OwnOutside.Count(x => x.Contains("hostname.exe", StringComparison.OrdinalIgnoreCase))); // außerhalb der Kopie erkannt
        }
        finally { Volatile.Write(ref stop, true); foreach (var t in last) t.Join(); fx?.Dispose(); try { Directory.Delete(dir, true); } catch (IOException) { } }
    }
}
