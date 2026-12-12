using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0826e: Nachstellung des Volltest-Fehlers vom 12.12.2026. Während die LibreOffice-Kopie (<see cref="T0776_LoKopie"/>) läuft, legt ein
/// zweiter Faden im „Programmordner“ laufend Dateien an und löscht sie wieder – wie ein fremdes LibreOffice, das aus dem Original startet
/// (<c>program\opencl\.~lock.cl-test.ods#</c>). Nutzt nur die öffentliche Schnittstelle von 438ce5b17, damit derselbe Test dort laufen kann
/// (dort rot: <see cref="FileNotFoundException"/> beim Kopieren).</summary>
public class T0826e_KopieRennen
{
    static string Tmp() { var d = Path.Combine(Path.GetTempPath(), "trendo-t0826e-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(d); return d; }

    [Fact(DisplayName = "T-0826e LibreOffice-Kopie: fremdes LibreOffice legt während des Kopierens Sperr- und Zwischendateien an und löscht sie wieder – die Kopie gelingt, alle festen Dateien sind gleich, keine Sperrdatei kopiert")]
    public void Copy_survives_vanishing_files()
    {
        var dir = Tmp();
        var fx = (T0776_LoKopie?)null;
        using var stop = new CancellationTokenSource();
        Thread? churn = null; var made = 0; Exception? churnError = null;
        try
        {
            var inst = Path.Combine(dir, "libreoffice"); var program = Path.Combine(inst, "program"); var opencl = Path.Combine(program, "opencl");
            Directory.CreateDirectory(opencl); Directory.CreateDirectory(Path.Combine(inst, "share", "registry"));
            var fake = Path.Combine(program, "soffice.exe"); File.WriteAllText(fake, "x");
            // feste Dateien: genug, dass das Kopieren eine Weile dauert; im opencl-Ordner vor den wechselnden Dateien (Namen sortieren davor)
            var fixedFiles = new List<string> { fake };
            for (var i = 0; i < 2500; i++)
            {
                var f = Path.Combine(i % 2 == 0 ? opencl : Path.Combine(inst, "share", "registry"), $"f{i:0000}.bin");
                File.WriteAllBytes(f, Enumerable.Range(0, 512).Select(k => (byte)(k * 7 + i)).ToArray()); fixedFiles.Add(f);
            }
            File.WriteAllText(Path.Combine(opencl, "cl-test.ods"), "ods"); fixedFiles.Add(Path.Combine(opencl, "cl-test.ods"));
            // Wechselnde Dateien: die nächste entsteht, bevor die vorige gelöscht wird – zu jedem Zeitpunkt liegt eine da. „zz-…“ sortiert hinter
            // alle festen Dateien, wird also aufgezählt und erst viel später kopiert, wenn sie längst weg ist.
            churn = new Thread(() =>
            {
                try
                {
                    string? prevLock = null, prevTmp = null;
                    while (!stop.IsCancellationRequested)
                    {
                        var n = Interlocked.Increment(ref made);
                        var lk = Path.Combine(opencl, $".~lock.cl-test-{n}.ods#"); var tmp = Path.Combine(opencl, $"zz-{n:000000}.tmp");
                        File.WriteAllText(lk, "sperre"); File.WriteAllText(tmp, "zwischen");
                        if (prevLock is not null) File.Delete(prevLock);
                        if (prevTmp is not null) File.Delete(prevTmp);
                        prevLock = lk; prevTmp = tmp;
                        Thread.Sleep(1); // kurz wie die OpenCL-Probe: verschwindet meist zwischen Aufzählen und Kopieren
                    }
                    if (prevLock is not null) File.Delete(prevLock);
                    if (prevTmp is not null) File.Delete(prevTmp);
                }
                catch (Exception ex) { churnError = ex; }
            }) { IsBackground = true, Name = "T-0826e fremdes LibreOffice" };
            churn.Start();
            SpinWait.SpinUntil(() => Volatile.Read(ref made) >= 3, 10000);

            fx = new T0776_LoKopie();
            var exe = fx.Exe(fake); // 438ce5b17: FileNotFoundException (Größe oder Kopie) – danach sperrt „schon einmal gescheitert“ alle Folgefälle
            stop.Cancel(); churn.Join(10000);
            Assert.Null(churnError);
            Assert.True(made >= 3, $"nur {made} wechselnde Dateien angelegt – das Rennen fand nicht statt");
            var copy = fx.CopyDir!;
            Assert.StartsWith(Path.GetFullPath(copy), Path.GetFullPath(exe), StringComparison.OrdinalIgnoreCase);
            foreach (var f in fixedFiles)
            {
                var to = Path.Combine(copy, Path.GetRelativePath(inst, f));
                Assert.True(File.Exists(to), $"feste Datei fehlt in der Kopie: {Path.GetRelativePath(inst, f)}");
                Assert.Equal(File.ReadAllBytes(f), File.ReadAllBytes(to));
            }
            var locks = Directory.GetFiles(copy, ".~lock.*", SearchOption.AllDirectories);
            Assert.True(locks.Length == 0, "Sperrdateien mitkopiert: " + string.Join(", ", locks.Select(Path.GetFileName)));
            Assert.Same(exe, fx.Exe(fake)); // nur einmal kopiert
        }
        finally
        {
            stop.Cancel(); churn?.Join(10000);
            fx?.Dispose();
            Directory.Delete(dir, true);
        }
    }
}
