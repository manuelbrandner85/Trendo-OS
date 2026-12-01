using System.Diagnostics;
using Trendo.Core.Media;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0800: Diese Tests legen den Thread-Pool absichtlich lahm – deshalb nicht parallel zu anderen Testklassen (xUnit führt die Sammlung
/// nach den parallelen aus).</summary>
[CollectionDefinition("T0800 Thread-Pool-Hunger", DisableParallelization = true)]
public class T0800HungerCollection { }

/// <summary>T-0800 Teil A: Ursache der Volllast-Wackler (Browser_js, Record_until_stop_with_level, LoKopie_watch, LoConvert) war dieselbe: Ausgabe,
/// Pegel-Strom und Prozessbeobachtung liefen über den Thread-Pool. Im Volltest sind viele Pool-Threads blockiert; dann kam die Arbeit erst
/// Sekunden später dran – Ausgabe leer, Pegel still, Prozess schon weg. Die Tests hier stellen genau diese Lage künstlich her
/// (<see cref="Hunger"/>) und prüfen mit den echten Werkzeugen (cmd/sh, FFmpeg, Prozessliste), dass es trotzdem klappt.</summary>
[Collection("T0800 Thread-Pool-Hunger")]
public class T0800Wackler(ITestOutputHelper log)
{
    /// <summary>Blockiert den Thread-Pool: viele Arbeitspakete warten auf ein Signal. Neue Pool-Arbeit (Task.Run, ReadToEndAsync, Task.Delay-Fortsetzungen)
    /// kommt erst dran, wenn die Sperre fällt – spätestens nach <paramref name="maxMs"/> (eigener Zeitgeber-Thread, damit nichts hängen bleibt).</summary>
    internal sealed class Hunger : IDisposable // T-0802: auch von T0802Wackler genutzt
    {
        readonly ManualResetEventSlim _go = new(false);
        public Hunger(int maxMs)
        {
            for (var i = 0; i < 2000; i++) ThreadPool.UnsafeQueueUserWorkItem(_ => _go.Wait(), null);
            new Thread(() => { _go.Wait(maxMs); _go.Set(); }) { IsBackground = true, Name = "T0800 Hunger-Ende" }.Start();
        }
        public void Dispose() => _go.Set();
    }

    /// <summary>Gegenprobe zur künstlichen Last: Pool-Arbeit kommt unter <see cref="Hunger"/> wirklich nicht dran.</summary>
    [Fact(DisplayName = "T-0800 Gegenprobe: unter künstlichem Hunger kommt Thread-Pool-Arbeit 2 s lang nicht dran")]
    public void Hunger_wirkt()
    {
        using (new Hunger(10000))
        {
            using var ran = new ManualResetEventSlim(false); // nicht über Task.Wait prüfen – das führt die Aufgabe notfalls selbst aus
            ThreadPool.UnsafeQueueUserWorkItem(_ => ran.Set(), null);
            var hit = ran.Wait(2000);
            log.WriteLine($"Pool-Threads {ThreadPool.ThreadCount}, wartend {ThreadPool.PendingWorkItemCount}, Testfaden aus dem Pool: {Thread.CurrentThread.IsThreadPoolThread}");
            Assert.False(hit, "Die künstliche Last legt den Thread-Pool nicht lahm – die anderen Tests hier wären ohne Aussage.");
        }
    }

    [Fact(DisplayName = "T-0800 (Browser_js): Cli.Run liefert die Ausgabe auch, wenn der Thread-Pool ausgelastet ist – nicht Exit 0 mit leerer Ausgabe")]
    public void Cli_run_ausgabe_unter_last()
    {
        var (exe, args) = OperatingSystem.IsWindows() ? ("cmd.exe", new[] { "/c", "echo hallo-t0800" }) : ("sh", new[] { "-c", "echo hallo-t0800" });
        var sw = Stopwatch.StartNew();
        Cli.Result r;
        using (new Hunger(20000)) r = Cli.Run(exe, args, null, 3000);
        log.WriteLine($"Exit {r.Exit} nach {sw.Elapsed.TotalSeconds:0.0} s, Ausgabe „{r.Out.Trim()}“, Fehler „{r.Err.Trim()}“");
        Assert.True(r.Ok, r.Err);
        Assert.Contains("hallo-t0800", r.Out);
        Assert.DoesNotContain("Ausgabe unvollständig", r.Err);
    }

    [NeedsFact("ffmpeg", DisplayName = "T-0800 (Record_until_stop_with_level): Aufnahme zählt Dauer und Pegel auch bei ausgelastetem Thread-Pool (echtes FFmpeg)")]
    public void Aufnahme_pegel_unter_last()
    {
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0800-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(dir);
        try
        {
            var wav = Path.Combine(dir, "aufnahme.wav");
            double secs, level; string? got; bool lief;
            using (new Hunger(20000))
            {
                using var rec = MicRecorder.Start("ffmpeg", ["-re", "-f", "lavfi", "-i", "sine=frequency=440:sample_rate=44100:duration=600"], wav);
                var sw = Stopwatch.StartNew();
                while (rec.Seconds < 2.0 && sw.Elapsed < TimeSpan.FromSeconds(8)) Thread.Sleep(50); // bewusst ohne Pool (kein await)
                secs = rec.Seconds; level = rec.Level; lief = rec.Running;
                got = rec.Stop();
            }
            log.WriteLine($"gezählt {secs:0.00} s, Pegel {level:0.000}, lief {lief}");
            Assert.True(lief, "FFmpeg muss bis Stopp laufen");
            Assert.True(secs >= 2.0, $"Pegel-Strom stand still: nur {secs:0.00} s gezählt");
            Assert.InRange(level, 0.05, 1.0);
            Assert.Equal(wav, got);
            Assert.InRange(AudioFile.Read(wav).Seconds, secs - 0.5, secs + 1.0);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    [Fact(DisplayName = "T-0800 (LoKopie_watch / LoConvert): Prozessbeobachtung der LibreOffice-Kopie sieht gestarteten Prozess und Kindprozess auch bei ausgelastetem Thread-Pool")]
    public void LoKopie_beobachtung_unter_last()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows (Prozessliste über Toolhelp)."); return; }
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0800-lo-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(dir);
        T0776_LoKopie? fx = null;
        try
        {
            // Ersatz-„Installation“ wie in LoKopie_watch: cmd.exe als program\soffice.exe – nur, um Start und Kindprozess zu beobachten
            var inst = Path.Combine(dir, "libreoffice"); Directory.CreateDirectory(Path.Combine(inst, "program"));
            var fake = Path.Combine(inst, "program", "soffice.exe"); File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), fake);
            fx = new T0776_LoKopie();
            var exe = fx.Exe(fake);
            fx.BeginCase();
            T0776_LoKopie.LoRun run;
            var sw = Stopwatch.StartNew();
            // Der Pool bleibt 6 s blockiert, der Fall selbst dauert ~2 s: alles, was über den Pool liefe, käme erst nach dem Prozessende dran
            using (new Hunger(6000)) run = fx.Run(exe, ["/c", "ping -n 3 127.0.0.1 >nul"]);
            log.WriteLine($"nach {sw.Elapsed.TotalSeconds:0.0} s, eigene: {string.Join("; ", run.Own)}; außerhalb: {string.Join("; ", run.OwnOutside)}");
            Assert.True(run.Result.Ok, run.Result.Err);
            Assert.Contains(run.Own, x => x.Contains("soffice.exe", StringComparison.OrdinalIgnoreCase) && x.Contains(Path.GetFullPath(fx.CopyDir!), StringComparison.OrdinalIgnoreCase));
            Assert.Contains(run.OwnOutside, x => x.Contains("ping.exe", StringComparison.OrdinalIgnoreCase));
            Assert.Empty(run.Foreign);
        }
        finally { fx?.Dispose(); try { Directory.Delete(dir, true); } catch (IOException) { } }
    }
}
