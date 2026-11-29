using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0792 Korrekturrunde 2: ■ „Anhalten“ greift auch beim Schreiben der Standardeingabe (Vorlesen), in der Warteschlange der Grafikkarte
/// und beendet den gemeinsamen Musik-Server nicht, solange „Ausprobieren“ in der KI-Bibliothek ihn nutzt.</summary>
[Collection("Claude")]
public class T0792_Anhalten_Ui
{
    static async Task Pump(int n = 8) { for (var i = 0; i < n; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); await Task.Delay(10); } }
    static async Task Until(Func<bool> ok, string what) { for (var i = 0; i < 1500 && !ok(); i++) await Pump(1); Assert.True(ok(), what); }

    /// <summary>Ein echtes Programm, das seine Standardeingabe nie liest und lange läuft (Windows-„ping“, wartet zwischen den Paketen).</summary>
    static string Ping => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "PING.EXE");

    [AvaloniaFact(DisplayName = "T-0792 K2 M1: Standardeingabe über 64 KB an ein Programm, das sie nie liest – ■ „Anhalten“ beendet es nach Sekunden")]
    public async Task Stdin_never_read_cancel()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Assert.True(File.Exists(Ping));
            using var cts = new CancellationTokenSource();
            var text = new string('x', 300_000); // weit über dem Pipe-Puffer
            var sw = Stopwatch.StartNew();
            var run = w.ToolRunAsync(Ping, ["-n", "120", "127.0.0.1"], text, cts.Token);
            await Task.Delay(1500);
            Assert.False(run.IsCompleted);
            cts.Cancel();
            var r = await run.WaitAsync(TimeSpan.FromSeconds(45)); // großzügig, aber endlich – vorher blieb das Schreiben bis zum Programmende hängen
            Assert.Equal(Cli.Cancelled, r.Exit);
            Assert.True(sw.Elapsed < TimeSpan.FromSeconds(30), $"dauerte {sw.Elapsed.TotalSeconds:0} s");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0792 K2 M1: dieselbe Lage ohne Anhalten – die Zeitgrenze greift auch während des Schreibens")]
    public async Task Stdin_never_read_timeout()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var r = await w.ToolRunAsync(Ping, ["-n", "120", "127.0.0.1"], new string('x', 300_000), CancellationToken.None, timeoutMs: 2000).WaitAsync(TimeSpan.FromSeconds(45));
            Assert.Equal(-2, r.Exit); Assert.Contains("Zeitüberschreitung", r.Err);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0792 K2 N3: ■ „Anhalten“ wirkt auch, solange der Auftrag auf die Grafikkarte wartet – das Werkzeug startet gar nicht")]
    public async Task Anhalten_in_gpu_queue()
    {
        var (w, _, root) = Ui.Open();
        IDisposable? busy = null;
        try
        {
            var m = KiLibrary.Models.First(x => x.Id == "realesrgan-x4");
            var exe = w.KiStore.RuntimeExe(m.Runtime); Directory.CreateDirectory(Path.GetDirectoryName(exe)!); File.WriteAllText(exe, "MZ");
            var started = false;
            w.KiToolRunOverride = (e, a, s, ct) => { started = true; return Task.FromResult(new Cli.Result(0, "", "")); };
            busy = await w.Gpu.AcquireAsync("video", "anderer Auftrag"); // Grafikkarte ist belegt
            var folder = Path.Combine(root, "projekt"); Directory.CreateDirectory(folder); File.WriteAllBytes(Path.Combine(folder, "bild.png"), [1]);
            using var cts = new CancellationTokenSource();
            var run = w.KiToolRun("verbessern", "bild.png", folder, "medien/gross.png", null, cts.Token, null);
            await Pump(20);
            Assert.False(run.IsCompleted); // wartet in der Schlange
            cts.Cancel();
            var (ok, msg) = await run.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.False(ok); Assert.Contains("angehalten", msg); Assert.False(started);
            Assert.DoesNotContain(w.Gpu.Items, t => t.Title.Contains("Verbessern", StringComparison.OrdinalIgnoreCase) || t.Kind == "verbessern"); // aus der Schlange genommen
        }
        finally { busy?.Dispose(); w.KiToolRunOverride = null; w.Close(); }
    }

    sealed class SlowAce : HttpMessageHandler
    {
        public int Queries;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            static HttpResponseMessage J(string s) => new(System.Net.HttpStatusCode.OK) { Content = new StringContent(s, System.Text.Encoding.UTF8, "application/json") };
            if (r.RequestUri!.AbsolutePath == "/query_result") Interlocked.Increment(ref Queries);
            return Task.FromResult(r.RequestUri!.AbsolutePath switch
            {
                "/health" => J("{\"status\":\"ok\"}"),
                "/release_task" => J("{\"data\":{\"task_id\":\"t1\"},\"code\":200}"),
                "/query_result" => J("{\"data\":[{\"task_id\":\"t1\",\"status\":0}],\"code\":200}"), // wird nie fertig
                _ => new HttpResponseMessage(System.Net.HttpStatusCode.NotFound),
            });
        }
    }

    [AvaloniaFact(DisplayName = "T-0792 K2 N1: ■ im Claude-Weg „musik“ beendet den eigenen Musik-Server nicht, solange „Ausprobieren“ in der KI-Bibliothek ihn nutzt")]
    public async Task Claude_musik_keeps_server_for_library()
    {
        var (w, _, root) = Ui.Open();
        Process? dummy = null;
        try
        {
            var py = w.KiStore.RuntimeExe(KiRuntime.AceStep); Directory.CreateDirectory(Path.GetDirectoryName(py)!); File.WriteAllText(py, "MZ");
            var ace = new SlowAce(); w.AceClientOverride = new AceStepClient(new HttpClient(ace));
            w.GpuMemoryProbe = () => null;
            // eigener Ersatz für den Musik-Server (harmloses Warteprogramm), damit sichtbar wird, ob Trendo ihn beendet
            dummy = Process.Start(new ProcessStartInfo(Ping, ["-n", "120", "127.0.0.1"]) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true })!;
            typeof(MainWindow).GetField("_aceServer", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(w, dummy);
            // 1. „Ausprobieren“ in der KI-Bibliothek erzeugt gerade Musik (wird nie fertig)
            w.Show("ki-bibliothek"); Settle(); w.KiLibraryShow(KiKind.Musik, "ace-step"); Settle();
            w.Find<TextBox>("kilib-prompt").Text = "ruhiger Jazz";
            var go = w.Find<Button>("kilib-run"); go.BringIntoView(); Settle(); RealClick(w, w.Find<Button>("kilib-run"));
            await Until(() => ace.Queries > 0, "Bibliothek fragt nach dem Stand");
            // 2. Claude-Musik startet und wird angehalten
            var folder = Path.Combine(root, "projekt"); Directory.CreateDirectory(folder);
            using var cts = new CancellationTokenSource();
            var before = ace.Queries;
            var run = w.KiToolRun("musik", "Pop", folder, "medien/lied.mp3", null, cts.Token, null);
            await Until(() => ace.Queries > before + 2 || run.IsCompleted, "Claude-Musik läuft");
            cts.Cancel();
            var (ok, msg) = await run.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.False(ok); Assert.Contains("angehalten", msg);
            Assert.False(dummy.HasExited); // der gemeinsame Server läuft weiter – die Bibliothek nutzt ihn noch
        }
        finally
        {
            w.AceClientOverride = null;
            try { if (dummy is { HasExited: false }) dummy.Kill(); } catch (InvalidOperationException) { }
            dummy?.Dispose(); w.Close();
        }
    }
}
