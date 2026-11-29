using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0792: Restpunkte N9–N12 aus T-0790. sd-cli und FFmpeg sind ersetzt (<c>SdRunOverride</c>, <c>VideoKiOverride</c>); die Modelldateien sind
/// leere Sparse-Dateien mit Katalog-Größe. Diese Datei nutzt nur Schnittstellen, die es schon auf main 0.9.116 gab (Rot-Prüfung dort).</summary>
[Collection("Claude")]
public class T0792_BildKiRest_Ui
{
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle h, uint code, IntPtr inBuf, uint inSize, IntPtr outBuf, uint outSize, out uint returned, IntPtr overlapped);

    static void Sparse(string path, long length)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var fs = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite);
        if (!DeviceIoControl(fs.SafeFileHandle, 0x000900C4 /* FSCTL_SET_SPARSE */, IntPtr.Zero, 0, IntPtr.Zero, 0, out _, IntPtr.Zero)) throw new IOException("sparse geht nicht");
        fs.SetLength(length);
    }
    static void Model(MainWindow w, string id) { var m = KiLibrary.Models.First(x => x.Id == id); foreach (var f in m.Files) Sparse(w.KiStore.ModelFile(m, f), f.Bytes); }
    static void Runtime(MainWindow w) { var exe = w.KiStore.RuntimeExe(KiRuntime.StableDiffusionCpp); Directory.CreateDirectory(Path.GetDirectoryName(exe)!); File.WriteAllText(exe, "MZ"); }
    static async Task Pump(int n = 8) { for (var i = 0; i < n; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); await Task.Delay(10); } }
    static async Task Until(Func<bool> ok, string what) { for (var i = 0; i < 1500 && !ok(); i++) await Pump(1); Assert.True(ok(), what); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, w.Find<Button>(name)); Settle(); }

    /// <summary>sd-cli-Ersatz wie auf einem PC ohne Grafikkarte: meldet „CPU“, wartet dann auf „Abbrechen“.</summary>
    static Func<string, IReadOnlyList<string>, Action<string>, CancellationToken, Task<Cli.Result>> CpuFake(Action onCancel) => async (exe, args, line, ct) =>
    {
        line("[I] flash attention auto: CPU -> on (CPU) --- flash_attn.cpp:66");
        try { await Task.Delay(TimeSpan.FromMinutes(5), ct); } catch (OperationCanceledException) { onCancel(); return new Cli.Result(Cli.Cancelled, "", "Abgebrochen"); }
        return new Cli.Result(1, "", "zu lange");
    };

    [AvaloniaFact(DisplayName = "T-0792 N9 KI-Bibliothek „Ausprobieren“: ohne Grafikkarte Warnung mit Dauer, Knopf „Abbrechen“ im selben Kasten beendet sd-cli")]
    public async Task Ausprobieren_cpu_cancel()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Runtime(w); Model(w, "flux2-klein-4b");
            var cancelled = false; w.SdRunOverride = CpuFake(() => cancelled = true);
            w.Show("ki-bibliothek"); Settle(); w.KiLibraryShow(KiKind.BildErzeugen, "flux2-klein-4b"); Settle();
            w.Find<TextBox>("kilib-prompt").Text = "ein Leuchtturm";
            Tap(w, "kilib-run");
            await Until(() => w.TryFind<TextBlock>("kilib-cpu-text")?.Text?.Contains("Keine passende Grafikkarte") == true, "Warnung beim Ausprobieren");
            Assert.Contains("Minuten", w.Find<TextBlock>("kilib-cpu-text").Text);
            var box = w.Find<DockPanel>("kilib-cpu");
            Assert.Contains(w.Find<Button>("kilib-cancel"), box.GetLogicalChildren());
            Tap(w, "kilib-cancel");
            await Until(() => w.TryFind<DockPanel>("kilib-cpu") is null && w.TryFind<TextBlock>("kilib-msg")?.Text?.Contains("Abgebrochen") == true, "abgebrochen");
            Assert.True(cancelled);
        }
        finally { w.SdRunOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0792 N10 Musikvideo: halbe gesang###.wav wird nicht wiederverwendet, FFmpeg schreibt erst .tmp, eigene verwaiste .tmp werden entfernt, fremde bleiben")]
    public async Task Musikvideo_gesang_tmp()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var f = Path.Combine(root, "lied.mp3"); File.WriteAllBytes(f, "ID3"u8.ToArray());
            var s = new SongLibrary(root).Add(new MusicSong { Title = "Lied", Style = "pop", Lyrics = "[Strophe – Sie]\nIch warte am Meer", Seconds = 10, File = f });
            w.StemSplitOverride = (src, dir) => { Directory.CreateDirectory(dir); File.WriteAllBytes(Path.Combine(dir, "begleitung.wav"), [1]); File.WriteAllBytes(Path.Combine(dir, "gesang.wav"), [1]); return Task.FromResult(true); };
            w.SectionsOverride = _ => Task.FromResult<string?>("""{"bpm":120,"duration":10,"sections":[{"start":0,"end":10,"energy":1.0}]}""");
            w.SingersOverride = _ => Task.FromResult<string?>("""{"singers":[{"id":0,"gender":"w","voice":"Alt"}],"phrases":[{"start":0,"end":9,"singer":0}]}""");
            w.WordsOverride = _ => Task.FromResult<string?>(null);
            w.ThemeOverride = _ => Task.FromResult<string?>(null);
            var vocalOuts = new List<string>();
            w.VideoKiOverride = (exe, args) =>
            {
                var i = args.ToList().IndexOf("-o"); var o = i >= 0 ? args[i + 1] : args[^1];
                Directory.CreateDirectory(Path.GetDirectoryName(o)!);
                if (Path.GetFileName(o).StartsWith("gesang", StringComparison.Ordinal))
                {
                    lock (vocalOuts) vocalOuts.Add(o);
                    var data = new byte[64]; "RIFF"u8.CopyTo(data); BitConverter.GetBytes(56u).CopyTo(data, 4); "WAVE"u8.CopyTo(data.AsSpan(8)); // vollständige WAV (RIFF-Länge stimmt)
                    File.WriteAllBytes(o, data);
                }
                else File.WriteAllText(o, "x");
                return Task.FromResult(true);
            };
            w.VideoCheckOverride = (clip, attempt) => Task.FromResult("""{"ok":true,"issues":[]}""");
            w.VisionCheckOverride = clip => Task.FromResult<string?>("OK");
            w.MusicStudioSelect(s.Id); w.MsDetailTab("video"); w.Show("musik-studio"); await Pump();
            var sc = await w.MsScriptPlan(s.Id); await Pump();
            Assert.Contains(sc!.Shots, x => x.Singing);
            var dir = Path.Combine(Path.GetDirectoryName(s.File)!, "Lied – Musikvideo", "vorschau"); Directory.CreateDirectory(dir);
            var sing = sc.Shots.First(x => x.Singing);
            var half = Path.Combine(dir, $"gesang{sing.Index:000}.wav");
            File.WriteAllBytes(half, [.. "RIFF"u8.ToArray(), 0, 0, 0, 0, .. "WAVE"u8.ToArray(), .. new byte[40]]); // abgebrochen: RIFF-Länge 0
            var orphan = Path.Combine(dir, "gesang099.wav.tmp"); File.WriteAllBytes(orphan, [1, 2, 3]);
            var foreign = Path.Combine(dir, "fremd.wav.tmp"); File.WriteAllBytes(foreign, [1]);
            await w.MsRenderVideo(s.Id, preview: true); await Pump();
            Assert.NotEmpty(vocalOuts);
            Assert.All(vocalOuts, o => Assert.EndsWith(".wav.tmp", o)); // FFmpeg schreibt nie direkt in gesang###.wav
            Assert.Contains(vocalOuts, o => o == half + ".tmp"); // die halbe Datei wurde neu erzeugt, nicht wiederverwendet
            Assert.Equal(64, new FileInfo(half).Length);
            Assert.False(File.Exists(orphan)); // eigene verwaiste Zwischendatei entfernt
            Assert.True(File.Exists(foreign)); // fremde Datei bleibt
            Assert.Empty(Directory.GetFiles(dir, "gesang*.wav.tmp"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0792 N11 Musik-Cover: Warnung und „Cover abbrechen“ im selben Kasten, Warnfarbe = Warn-Pinsel des Themes")]
    public async Task Cover_warn_box()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            MainWindow.CoverImageOverride = null; Runtime(w); Model(w, "flux2-klein-4b");
            var cancelled = false; w.SdRunOverride = CpuFake(() => cancelled = true);
            var dir = Path.Combine(root, "musik-test"); Directory.CreateDirectory(dir);
            var f = Path.Combine(dir, "lied.mp3"); File.WriteAllBytes(f, "ID3"u8.ToArray());
            var s = new SongLibrary(root).Add(new MusicSong { Title = "Lied", Style = "Jazz", Seconds = 30, File = f });
            w.MusicStudioSelect(s.Id); w.Show("musik-studio"); await Pump();
            var run = w.MsMakeCover(s.Id, 5);
            await Until(() => { w.Show("musik-studio"); return w.TryFind<TextBlock>("ms-cover-warn-text")?.Text?.Contains("Keine passende Grafikkarte") == true; }, "Warnung beim Cover");
            var text = w.Find<TextBlock>("ms-cover-warn-text");
            var box = w.Find<DockPanel>("ms-cover-warn");
            Assert.Contains(text, box.GetLogicalChildren());
            Assert.Contains(w.Find<Button>("ms-cover-cancel"), box.GetLogicalChildren());
            var warn = Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(typeof(MainWindow).GetField("WarnBrush", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)!.GetValue(null));
            Assert.Same(warn, text.Foreground); // Theme-Pinsel, kein eigener
            Assert.Contains("Minuten", text.Text);
            w.Find<Button>("ms-cover-cancel").Press(); // im Detailbereich weiter unten in der Bildlaufleiste
            await Until(() => run.IsCompleted, "Cover beendet");
            Assert.True(cancelled); Assert.Null(await run);
            Assert.Null(w.TryFind<DockPanel>("ms-cover-warn"));
        }
        finally { w.SdRunOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0792 N12 Musik-Cover: auch der zweite Versuch nach der Musik-KI-Pause meldet „keine Grafikkarte“")]
    public async Task Cover_second_try_warns()
    {
        var (w, _, root) = Ui.Open();
        System.Diagnostics.Process? dummy = null;
        try
        {
            MainWindow.CoverImageOverride = null; Runtime(w); Model(w, "flux2-klein-4b");
            // eigener Ersatz für den Musik-KI-Server (ein harmloses Warteprogramm) – Trendo beendet ihn für den zweiten Versuch selbst
            dummy = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ping", ["-n", "120", "127.0.0.1"]) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true })!;
            typeof(MainWindow).GetField("_aceServer", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(w, dummy);
            var calls = 0; var cancelled = false; var cpu = CpuFake(() => cancelled = true);
            w.SdRunOverride = (e, a, l, c) => ++calls <= 1 ? Task.FromResult(new Cli.Result(1, "", "ErrorOutOfDeviceMemory")) : cpu(e, a, l, c); // Versuch 1 scheitert (Grafikkarte voll; FLUX läuft schon mit Auslagern)
            var dir = Path.Combine(root, "musik-test"); Directory.CreateDirectory(dir);
            var f = Path.Combine(dir, "lied.mp3"); File.WriteAllBytes(f, "ID3"u8.ToArray());
            var s = new SongLibrary(root).Add(new MusicSong { Title = "Lied", Style = "Jazz", Seconds = 30, File = f });
            w.MusicStudioSelect(s.Id); w.Show("musik-studio"); await Pump();
            var run = w.MsMakeCover(s.Id, 5);
            await Until(() => { w.Show("musik-studio"); return w.TryFind<TextBlock>("ms-cover-warn-text")?.Text?.Contains("Keine passende Grafikkarte") == true; }, "Warnung beim zweiten Versuch");
            Assert.Equal(2, calls); // die Warnung kam aus dem Versuch nach der Pause
            Assert.True(dummy.HasExited);
            w.MsCoverCancel();
            await Until(() => run.IsCompleted, "Cover beendet");
            Assert.True(cancelled);
        }
        finally { w.SdRunOverride = null; try { if (dummy is { HasExited: false }) dummy.Kill(); } catch (InvalidOperationException) { } dummy?.Dispose(); w.Close(); }
    }
}
