using System.Diagnostics;
using Trendo.Core.Lernen;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0802 Teil A/C: weitere Volllast-Wackler mit derselben Ursache wie in T-0800 (Arbeit über den ausgelasteten Thread-Pool) –
/// Lern-Sandbox (M3/M4: leere Ausgabe, Ausgabegrenze griff nicht), Übersetzen der Erweiterungen (N11) – und Cli.Run meldet unvollständige Ausgabe
/// nicht mehr als Erfolg. Läuft in der nicht parallelen Sammlung von T-0800, weil <see cref="T0800Wackler.Hunger"/> den Pool absichtlich lahmlegt.</summary>
[Collection("T0800 Thread-Pool-Hunger")]
public class T0802Wackler(ITestOutputHelper log)
{
    static string? Py(out string root)
    {
        root = Path.Combine(Path.GetTempPath(), "trendo-t0802-py-" + Guid.NewGuid().ToString("N")[..6]);
        if (!OperatingSystem.IsWindows() || LernSandbox.BundledPython() is null) return null;
        return LernSandbox.PrepareRuntime(root).Exe;
    }
    static void Clean(string root) { try { Directory.Delete(root, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }

    [Fact(DisplayName = "T-0802 (M4_registry_storage): Lern-Sandbox liest die Ausgabe auch bei ausgelastetem Thread-Pool (echtes Python im Container)")]
    public void Lernsandbox_ausgabe_unter_last()
    {
        if (Py(out var root) is not { } py) { Ueberspringen.Weil("mitgeliefertes Python fehlt auf diesem PC."); return; }
        try
        {
            var w = Path.Combine(root, "lauf"); Directory.CreateDirectory(w);
            File.WriteAllText(Path.Combine(w, "p.py"), "print('REG', 0, flush=True)\n");
            LernSandbox.Result r;
            var sw = Stopwatch.StartNew();
            using (new T0800Wackler.Hunger(15000)) r = LernSandbox.Run(py, ["-I", "-B", "p.py"], w, 20_000);
            log.WriteLine($"nach {sw.Elapsed.TotalSeconds:0.0} s: „{r.Out.Trim()}“ {r.Text}");
            Assert.Contains("REG 0", r.Out + r.Err);
        }
        finally { Clean(root); }
    }

    [Fact(DisplayName = "T-0802 (M3_output_flood): Ausgabeflut wird auch bei ausgelastetem Thread-Pool erkannt und abgebrochen, nicht erst an der Zeitgrenze")]
    public void Lernsandbox_flut_unter_last()
    {
        if (Py(out var root) is not { } py) { Ueberspringen.Weil("mitgeliefertes Python fehlt auf diesem PC."); return; }
        try
        {
            var w = Path.Combine(root, "lauf"); Directory.CreateDirectory(w);
            File.WriteAllText(Path.Combine(w, "p.py"), "import os\nwhile True:\n    os.write(1, b'x' * 65536)\n");
            LernSandbox.Result r;
            using (new T0800Wackler.Hunger(25000)) r = LernSandbox.Run(py, ["-I", "-B", "p.py"], w, new LernSandbox.Limits(TimeoutMs: 20_000, OutputBytes: 4L << 20));
            log.WriteLine(r.Text);
            Assert.True(r.OutputLimit, r.Text); Assert.False(r.TimedOut);
        }
        finally { Clean(root); }
    }

    [Fact(DisplayName = "T-0802 (N11_names): Erweiterung wird auch bei ausgelastetem Thread-Pool übersetzt und läuft – nicht „Zeitgrenze schon beim Übersetzen“")]
    public void Erweiterung_uebersetzen_unter_last()
    {
        var wasm = Wasmtime.Module.ConvertText("""
            (module
              (memory (export "memory") 1)
              (func (export "_start")))
            """);
        SandboxResult r;
        var sw = Stopwatch.StartNew();
        using (new T0800Wackler.Hunger(15000)) r = ExtensionSandbox.Run(wasm, [], [], new(), SandboxLimits.Default with { Time = TimeSpan.FromSeconds(10) });
        log.WriteLine($"nach {sw.Elapsed.TotalSeconds:0.0} s: Ok={r.Ok} {r.Error}");
        Assert.True(r.Ok, r.Error);
    }

    [Fact(DisplayName = "T-0802 (C): Cli.Run – hält ein Unterprogramm die Ausgabe offen, ist das Ergebnis kein Erfolg (eigener Status, Meldung), auch bei Exit 0")]
    public void Cli_unvollstaendig_ist_kein_erfolg()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("Hilfsprozess über cmd.exe – nur unter Windows."); return; }
        // eigener Hilfsprozess: cmd startet ping im Hintergrund (erbt die Ausgabe-Pipe) und endet sofort mit Exit 0. ping läuft ~12 s und endet von selbst
        // kurz nach der Lesefrist von Cli.Run (10 s) – es wird kein Prozess beendet, auch kein fremder.
        var sw = Stopwatch.StartNew();
        var r = Cli.Run("cmd.exe", ["/c", "start", "/b", "", "ping", "-n", "13", "127.0.0.1"], null, 3000);
        log.WriteLine($"Exit {r.Exit} nach {sw.Elapsed.TotalSeconds:0.0} s, Incomplete={r.Incomplete}, Fehler „{r.Err.Trim()}“");
        Assert.Equal(0, r.Exit);
        Assert.True(r.Incomplete);
        Assert.False(r.Ok);
        Assert.Contains(Cli.IncompleteText, r.Err);
        // Gegenprobe: ein normaler Lauf bleibt Erfolg
        var ok = Cli.Run("cmd.exe", ["/c", "echo", "hallo"], null, 10000);
        Assert.True(ok.Ok); Assert.False(ok.Incomplete); Assert.Contains("hallo", ok.Out);
    }
    [Fact(DisplayName = "T-0802 K2: Defender – unvollständig gelesene Ausgabe meldet nie „Keine Bedrohung gefunden“, auch bei Exit 0")]
    public void Defender_unvollstaendig()
    {
        var unvollstaendig = new Cli.Result(0, "", Cli.IncompleteText, true);
        var t = Trendo.Core.Sys.Web.DefenderResult(unvollstaendig);
        log.WriteLine(t);
        Assert.NotEqual("Keine Bedrohung gefunden.", t);
        Assert.Contains("nicht abgeschlossen", t);
        Assert.Equal("Keine Bedrohung gefunden.", Trendo.Core.Sys.Web.DefenderResult(new Cli.Result(0, "", ""))); // Gegenprobe: vollständiger Lauf
        Assert.Contains("Bedrohung gefunden", Trendo.Core.Sys.Web.DefenderResult(new Cli.Result(2, "", "")));
    }

    [Fact(DisplayName = "T-0833b: Zeitgrenze einer Erweiterung greift auch bei ausgelastetem Thread-Pool – Endlosschleife mit 1 s Grenze endet nach wenigen Sekunden")]
    public void Erweiterung_zeitgrenze_unter_last()
    {
        var loop = Wasmtime.Module.ConvertText("""(module (memory (export "memory") 1) (func (export "_start") (loop $l (br $l))))""");
        SandboxResult r; var sw = Stopwatch.StartNew();
        // Pool 20 s lahm; die Grenze läuft seit T-0833b auf einem eigenen Wächter-Faden (am PC gemessen: früher 1525 ms, jetzt 1005 ms)
        using (new T0800Wackler.Hunger(20000)) { r = ExtensionSandbox.Run(loop, [], [], new(), SandboxLimits.Default with { Time = TimeSpan.FromSeconds(1), Fuel = ulong.MaxValue }); sw.Stop(); }
        log.WriteLine($"{sw.ElapsedMilliseconds} ms: {r.Error}");
        Assert.False(r.Ok); Assert.Contains("Zeitgrenze", r.Error);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(8), $"{sw.Elapsed.TotalSeconds:0.0} s – die Zeitgrenze wartete auf den Thread-Pool");
    }
}
