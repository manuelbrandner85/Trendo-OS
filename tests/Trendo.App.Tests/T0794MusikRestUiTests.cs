using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Avalonia.Input;
using Trendo.App;
using Trendo.Core;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0794: Musik-Restpunkte aus T-0792. Musik-KI (ACE-Step) und sd-cli sind ersetzt; der „Musik-Server“ ist ein eigenes harmloses
/// Warteprogramm (ping), damit sichtbar wird, ob Trendo ihn beendet. Nutzt nur Schnittstellen, die es auf main 0.9.117 schon gab (Rot-Prüfung dort).</summary>
[Collection("Claude")]
public class T0794_MusikRest_Ui
{
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle h, uint code, IntPtr inBuf, uint inSize, IntPtr outBuf, uint outSize, out uint returned, IntPtr overlapped);
    static void Sparse(string path, long length)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var fs = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite);
        if (!DeviceIoControl(fs.SafeFileHandle, 0x000900C4, IntPtr.Zero, 0, IntPtr.Zero, 0, out _, IntPtr.Zero)) throw new IOException("sparse geht nicht");
        fs.SetLength(length);
    }
    static async Task Pump(int n = 8) { for (var i = 0; i < n; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); await Task.Delay(10); } }
    static async Task Until(Func<bool> ok, string what) { for (var i = 0; i < 1500 && !ok(); i++) await Pump(1); Assert.True(ok(), what); }
    static string Ping => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "PING.EXE");
    static Process Dummy(MainWindow w)
    {
        var p = Process.Start(new ProcessStartInfo(Ping, ["-n", "120", "127.0.0.1"]) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true })!;
        typeof(MainWindow).GetField("_aceServer", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(w, p);
        return p;
    }
    static void Kill(Process? p) { try { if (p is { HasExited: false }) p.Kill(); } catch (InvalidOperationException) { } p?.Dispose(); }

    sealed class SlowAce : HttpMessageHandler
    {
        public int Queries, Releases;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            static HttpResponseMessage J(string s) => new(System.Net.HttpStatusCode.OK) { Content = new StringContent(s, System.Text.Encoding.UTF8, "application/json") };
            if (r.RequestUri!.AbsolutePath == "/query_result") Interlocked.Increment(ref Queries);
            if (r.RequestUri!.AbsolutePath == "/release_task") Interlocked.Increment(ref Releases);
            return Task.FromResult(r.RequestUri!.AbsolutePath switch
            {
                "/health" => J("{\"status\":\"ok\"}"),
                "/release_task" => J("{\"data\":{\"task_id\":\"t1\"},\"code\":200}"),
                "/query_result" => J("{\"data\":[{\"task_id\":\"t1\",\"status\":0}],\"code\":200}"), // wird nie fertig
                _ => new HttpResponseMessage(System.Net.HttpStatusCode.NotFound),
            });
        }
    }

    static async Task StartProbe(MainWindow w)
    {
        w.Show("ki-bibliothek"); Settle(); w.KiLibraryShow(KiKind.Musik, "ace-step"); Settle();
        w.Find<TextBox>("kilib-prompt").Text = "ruhiger Jazz";
        var go = w.Find<Button>("kilib-run"); go.BringIntoView(); Settle(); RealClick(w, w.Find<Button>("kilib-run"));
        await Pump();
    }

    static void AceReady(MainWindow w, SlowAce ace)
    {
        var py = w.KiStore.RuntimeExe(KiRuntime.AceStep); Directory.CreateDirectory(Path.GetDirectoryName(py)!); File.WriteAllText(py, "MZ");
        w.AceClientOverride = new AceStepClient(new HttpClient(ace));
        w.GpuMemoryProbe = () => null;
    }

    [AvaloniaFact(DisplayName = "T-0794 (1): „Ausprobieren“ Musik läuft über die Grafikkarten-Warteschlange – ein Bildlauf wartet, der Musik-Server wird nicht beendet; Abbrechen gibt frei")]
    public async Task Probe_in_gpu_queue()
    {
        var (w, _, root) = Ui.Open();
        Process? dummy = null;
        try
        {
            var ace = new SlowAce(); AceReady(w, ace);
            dummy = Dummy(w);
            w.FreeGpuOverride = () => 0.1; // Grafikspeicher knapp: ein Bildlauf würde sonst den Musik-Server beenden
            await StartProbe(w);
            await Until(() => ace.Queries > 0, "Probe läuft");
            Assert.Contains(w.Gpu.Items, t => t.Kind == "musik" && t.Running); // in der Warteschlange
            // ein Bild über den Claude-Weg (sd-cli ersetzt) – muss hinter der Probe warten und darf den Server nicht beenden
            var exe = w.KiStore.RuntimeExe(KiRuntime.StableDiffusionCpp); Directory.CreateDirectory(Path.GetDirectoryName(exe)!); File.WriteAllText(exe, "MZ");
            var m = KiLibrary.Models.First(x => x.Id == "flux2-klein-4b"); foreach (var f in m.Files) Sparse(w.KiStore.ModelFile(m, f), f.Bytes);
            var imgStarted = false;
            w.SdRunOverride = (e, a, l, c) => { imgStarted = true; File.WriteAllBytes(a[a.ToList().IndexOf("-o") + 1], [0x89, 0x50, 0x4E, 0x47]); return Task.FromResult(new Cli.Result(0, "", "")); };
            var folder = Path.Combine(root, "projekt"); Directory.CreateDirectory(folder);
            var img = w.KiToolRun("bild", "ein Haus", folder, "medien/haus.png", null, CancellationToken.None, null);
            await Pump(50);
            Assert.False(imgStarted); Assert.False(img.IsCompleted); // wartet auf die Grafikkarte
            Assert.False(dummy.HasExited); // der Musik-Server läuft weiter
            // Abbrechen der Probe gibt die Grafikkarte frei
            var stop = w.Find<Button>("kilib-music-cancel"); Assert.True(stop.IsVisible);
            stop.BringIntoView(); Settle(); RealClick(w, w.Find<Button>("kilib-music-cancel"));
            var (ok, _) = await img.WaitAsync(TimeSpan.FromSeconds(60));
            Assert.True(ok); Assert.True(imgStarted);
            Assert.Equal(0, w.AceLibRuns);
        }
        finally { w.SdRunOverride = null; w.AceClientOverride = null; Kill(dummy); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0794 (2): Claude-Musik angehalten, während der Musik-Server weiter gebraucht wird – Meldung sagt ehrlich, dass das Stück im Hintergrund zu Ende rechnet")]
    public async Task Claude_musik_honest()
    {
        var (w, _, root) = Ui.Open();
        Process? dummy = null;
        try
        {
            var ace = new SlowAce(); AceReady(w, ace);
            dummy = Dummy(w);
            var folder = Path.Combine(root, "projekt"); Directory.CreateDirectory(folder);
            using var cts = new CancellationTokenSource();
            var run = w.KiToolRun("musik", "Pop", folder, "medien/lied.mp3", null, cts.Token, null);
            await Until(() => ace.Releases > 0 && ace.Queries > 1, "Claude-Musik ist abgeschickt");
            // in Trendo Musik entsteht gerade ein Lied (wartet auf die Grafikkarte) – es braucht den Musik-Server gleich wieder
            var running = (System.Collections.IList)typeof(MainWindow).GetField("_msRunning", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(w)!;
            using var songCts = new CancellationTokenSource();
            running.Add(("Lied", DateTime.Now, songCts));
            cts.Cancel();
            var (ok, msg) = await run.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.False(ok); Assert.Contains("angehalten", msg);
            Assert.Contains("im Hintergrund noch zu Ende", msg);
            Assert.False(dummy.HasExited);
            Assert.False(File.Exists(Path.Combine(folder, "medien", "lied.mp3")));
        }
        finally { w.AceClientOverride = null; Kill(dummy); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0794 (3): Cover-Warnung in Sicht – „Idee des Tages“ bleibt im sichtbaren Bereich")]
    public async Task Idee_des_Tages_bleibt_sichtbar()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            MainWindow.CoverImageOverride = null;
            var exe = w.KiStore.RuntimeExe(KiRuntime.StableDiffusionCpp); Directory.CreateDirectory(Path.GetDirectoryName(exe)!); File.WriteAllText(exe, "MZ");
            var m = KiLibrary.Models.First(x => x.Id == "flux2-klein-4b"); foreach (var f in m.Files) Sparse(w.KiStore.ModelFile(m, f), f.Bytes);
            w.SdRunOverride = async (e, a, line, ct) =>
            {
                line("[I] flash attention auto: CPU -> on (CPU) --- flash_attn.cpp:66");
                try { await Task.Delay(TimeSpan.FromMinutes(5), ct); } catch (OperationCanceledException) { return new Cli.Result(Cli.Cancelled, "", ""); }
                return new Cli.Result(1, "", "");
            };
            var dir = Path.Combine(root, "musik-test"); Directory.CreateDirectory(dir);
            var f2 = Path.Combine(dir, "lied.mp3"); File.WriteAllBytes(f2, "ID3"u8.ToArray());
            var s = new SongLibrary(root).Add(new MusicSong { Title = "Lied", Style = "Jazz", Seconds = 30, File = f2 });
            // Studio als normales (nicht maximiertes) Fenster: der Bildlaufbereich „Erstellen“ ist knapp; die Cover-Warnung in der Statusleiste
            // darunter darf ihn nicht so weit verdrängen, dass „Idee des Tages“ verschwindet (vorher wuchs die Leiste um rund 130 px)
            w.Height = 1000;
            w.MusicStudioSelect(s.Id); w.Show("musik-studio"); await Pump(); Settle();
            bool IdeaVisible()
            {
                var t = w.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(x => x.Name == "ms-idea-text" && x.IsEffectivelyVisible);
                if (t is null) return false;
                var p = t.TranslatePoint(new Point(Math.Min(20, t.Bounds.Width / 2), Math.Min(8, t.Bounds.Height / 2)), w);
                if (p is not { } pt || pt.Y < 0 || pt.Y > w.ClientSize.Height) return false;
                var hit = w.InputHitTest(pt) as Visual;
                // sichtbar = im Sichtbereich seines Bildlaufbereichs und an der Stelle liegt nichts anderes darüber (Treffer ist der Text,
                // etwas in ihm oder einer seiner eigenen Vorfahren – Text ohne Hintergrund wird nicht selbst getroffen)
                if (t.FindAncestorOfType<ScrollViewer>() is { } sv && t.TranslatePoint(new Point(0, 0), sv) is { } ps && (ps.Y < 0 || ps.Y + 8 > sv.Bounds.Height)) return false;
                return hit is not null && (hit == t || hit.GetVisualAncestors().Contains(t) || t.GetVisualAncestors().Contains(hit));
            }
            Assert.True(IdeaVisible(), "vorher sichtbar");
            var createSv = w.GetVisualDescendants().OfType<TextBlock>().First(x => x.Name == "ms-idea-text").FindAncestorOfType<ScrollViewer>()!;
            var createOffset = createSv.Offset;
            var run = w.MsMakeCover(s.Id, 5);
            await Until(() => w.TryFind<TextBlock>("ms-cover-warn-text")?.Text?.Contains("Keine passende Grafikkarte") == true, "Warnung beim Cover");
            await Pump(); Settle(); w.UpdateLayout(); Settle();
            Assert.True(IdeaVisible(), "„Idee des Tages“ wurde weggescrollt");
            // T-0794 Korrektur N1: der Cover-Kasten wird nur im eigenen Bildlaufbereich (ms-detail) in Sicht geholt – „Erstellen“ bewegt sich nicht.
            // Gemessen: über dem Kasten liegt genau ein Bildlaufbereich; ein Unterschied zwischen BringIntoView und gezieltem Scrollen ist hier nicht möglich.
            var box = w.GetVisualDescendants().OfType<Control>().First(x => x.Name == "ms-cover-warn-box");
            var svs = box.GetVisualAncestors().OfType<ScrollViewer>().ToList();
            Assert.Single(svs);
            Assert.Equal(createOffset, w.GetVisualDescendants().OfType<TextBlock>().First(x => x.Name == "ms-idea-text").FindAncestorOfType<ScrollViewer>()!.Offset);
            Assert.True(svs[0].Offset.Y > 0, "Cover-Kasten wurde im Detailbereich in Sicht geholt");
            RealClick(w, w.Find<Button>("ms-cover-cancel")); // Warnung und „Cover abbrechen“ sind trotzdem erreichbar
            await Until(() => run.IsCompleted, "Cover beendet");
        }
        finally { w.SdRunOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0794 Korrektur M1: wartet die Probe nur in der Schlange, darf der Auftrag vor ihr den Musik-Server wie bisher beenden (Grafikspeicher frei)")]
    public async Task Waiting_probe_does_not_block()
    {
        var (w, _, root) = Ui.Open();
        Process? dummy = null; IDisposable? song = null;
        try
        {
            var ace = new SlowAce(); AceReady(w, ace);
            dummy = Dummy(w);
            w.FreeGpuOverride = () => 0.1; // Grafikspeicher knapp
            song = await w.Gpu.AcquireAsync("musik", "Lied in Trendo Musik"); // 1. ein Lied läuft
            var exe = w.KiStore.RuntimeExe(KiRuntime.StableDiffusionCpp); Directory.CreateDirectory(Path.GetDirectoryName(exe)!); File.WriteAllText(exe, "MZ");
            var m = KiLibrary.Models.First(x => x.Id == "flux2-klein-4b"); foreach (var f in m.Files) Sparse(w.KiStore.ModelFile(m, f), f.Bytes);
            var serverAtImage = true;
            w.SdRunOverride = (e, a, l, c) => { serverAtImage = dummy is { HasExited: false }; File.WriteAllBytes(a[a.ToList().IndexOf("-o") + 1], [0x89, 0x50, 0x4E, 0x47]); return Task.FromResult(new Cli.Result(0, "", "")); };
            var folder = Path.Combine(root, "projekt"); Directory.CreateDirectory(folder);
            var img = w.KiToolRun("bild", "ein Haus", folder, "medien/haus.png", null, CancellationToken.None, null); // 2. ein Bild wartet
            await Pump(20);
            await StartProbe(w); // 3. die Probe wartet hinter dem Bild
            await Until(() => w.Gpu.Items.Count(t => !t.Running) >= 2, "Bild und Probe warten");
            Assert.Equal(0, w.AceLibRuns); // eine wartende Probe zählt nicht
            song.Dispose(); song = null; // 4. das Lied ist fertig, das Bild ist dran
            var (ok, _) = await img.WaitAsync(TimeSpan.FromSeconds(60));
            Assert.True(ok);
            Assert.False(serverAtImage, "der Musik-Server lief noch, als das Bild gemalt wurde"); // Grafikspeicher wurde freigeräumt
            Assert.True(dummy.HasExited);
        }
        finally { song?.Dispose(); w.SdRunOverride = null; w.AceClientOverride = null; Kill(dummy); w.Close(); }
    }

    sealed class DownAce : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable)); // Server fährt noch hoch
    }

    [AvaloniaFact(DisplayName = "T-0794 Korrektur M2: „Abbrechen“ während die Musik-KI hochfährt – greift sofort, eigens gestarteter Server beendet, Grafikkarte frei")]
    public async Task Probe_cancel_during_start()
    {
        var (w, _, _) = Ui.Open();
        Process? dummy = null;
        try
        {
            var py = w.KiStore.RuntimeExe(KiRuntime.AceStep); Directory.CreateDirectory(Path.GetDirectoryName(py)!); File.WriteAllText(py, "MZ");
            w.AceClientOverride = new AceStepClient(new HttpClient(new DownAce()));
            w.GpuMemoryProbe = () => null;
            w.AceServerStartOverride = psi => dummy = Process.Start(new ProcessStartInfo(Ping, ["-n", "120", "127.0.0.1"]) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true });
            await StartProbe(w);
            var status = w.Find<TextBlock>("kilib-status");
            await Until(() => status.Text?.Contains("ACE-Step startet") == true, "Musik-KI fährt hoch");
            Assert.Equal(1, w.AceLibRuns);
            var stop = w.Find<Button>("kilib-music-cancel"); stop.BringIntoView(); Settle();
            RealClick(w, w.Find<Button>("kilib-music-cancel"));
            var sw = Stopwatch.StartNew(); var seenStart = false;
            while (sw.Elapsed < TimeSpan.FromSeconds(30) && !(status.Text?.StartsWith("Abgebrochen", StringComparison.Ordinal) ?? false)) { if (status.Text?.Contains("startet") == true) seenStart = true; await Pump(1); }
            Assert.StartsWith("Abgebrochen", status.Text);
            Assert.False(seenStart, "„Wird abgebrochen“ wurde von „ACE-Step startet …“ überschrieben");
            Assert.Contains("kein Stück abgeschickt", status.Text); // N4: nichts abgeschickt → kein „rechnet im Hintergrund“
            Assert.True(sw.Elapsed < TimeSpan.FromSeconds(15), $"Abbruch dauerte {sw.Elapsed.TotalSeconds:0} s");
            await Pump(20);
            Assert.Equal(0, w.AceLibRuns);
            Assert.DoesNotContain(w.Gpu.Items, t => t.Kind == "musik");
            Assert.True(dummy is { HasExited: true }, "der eigens gestartete Server wurde nicht beendet");
        }
        finally { w.AceServerStartOverride = null; w.AceClientOverride = null; Kill(dummy); w.Close(); }
    }
}
