using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0790: Bild-KI in der Oberfläche auf FLUX.2 [klein] 4B. SD/SDXL Turbo nur mit sichtbarem Lizenzhinweis und erst nach ausdrücklichem
/// „Für Bilder zulassen“; „Ausprobieren“ startet sd-cli mit den Argumenten aus den Modelldaten. Modelldateien sind leere Sparse-Dateien mit
/// der Katalog-Größe (belegen keinen Platz) – das Werkzeug selbst ist hier ersetzt; der echte Lauf steht im Echtlauf-Test (T-0738 ECHT).</summary>
[Collection("Claude")]
public class T0790_FluxBildKi_Ui
{
    const string Img = "bild-ki-programm";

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
    /// <summary>Bild der Ansicht zum Nachprüfen, nur mit TRENDO_T0790_SHOT=&lt;Ordner&gt;.</summary>
    static void Shot(MainWindow w, string name)
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0790_SHOT") is not { Length: > 0 } dir) return;
        Directory.CreateDirectory(dir); w.CaptureRenderedFrame()?.Save(Path.Combine(dir, name));
    }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, w.Find<Button>(name)); Settle(); }
    static void Runtime(MainWindow w) { var exe = w.KiStore.RuntimeExe(KiRuntime.StableDiffusionCpp); Directory.CreateDirectory(Path.GetDirectoryName(exe)!); File.WriteAllText(exe, "MZ"); }

    [AvaloniaFact(DisplayName = "T-0790 KI-Bibliothek: SDXL/SD Turbo zeigen den Stability-Lizenzhinweis deutlich auf der Karte, FLUX.2 klein steht zuerst mit „Apache-2.0“")]
    public void License_notice_visible()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.ProgramSetLevel(Trendo.Core.Programs.UserLevel.Einfach); // auch in „Einfach“ nie auf eine Zeile gekürzt
            w.Show("ki-bibliothek"); Settle(); w.KiLibraryShow(KiKind.BildErzeugen); Settle();
            foreach (var id in new[] { "sdxl-turbo", "sd-turbo" })
            {
                var tb = w.Find<TextBlock>("kilib-license-" + id); var t = tb.Text!;
                Assert.Contains("Stability AI Community License", t); Assert.Contains("Powered by Stability AI", t); Assert.Contains("registrieren", t); Assert.Contains("selbst prüfen", t);
                Assert.NotEqual(1, tb.MaxLines);
            }
            Assert.Contains("Apache-2.0", w.Find<TextBlock>("kilib-license-flux2-klein-4b").Text);
            var get = w.Find<Button>("kilib-get-flux2-klein-4b");
            Assert.Equal("Laden", get.Content); // freie Lizenz: keine Bedingungen annehmen
            Assert.StartsWith("Bedingungen", (string)w.Find<Button>("kilib-get-sdxl-turbo").Content!);
            var names = w.GetLogicalTexts().ToList();
            Assert.True(names.FindIndex(x => x.StartsWith("FLUX.2 klein 4B", StringComparison.Ordinal)) < names.FindIndex(x => x.StartsWith("SDXL Turbo", StringComparison.Ordinal)));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0790 Kein Automatismus: liegt nur SDXL Turbo da, fehlt der Bild-KI ein Modell – erst „Für Bilder zulassen“ (zweimal klicken) gibt es frei, mit Lizenzhinweis im Studio")]
    public void Sdxl_only_after_explicit_allow()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.KiRealToolsInTests = true; // nur die Auswahl prüfen – gemalt wird hier nicht
            Runtime(w); Model(w, "sdxl-turbo");
            w.Show(Img); Settle(); RealClick(w, w.Find<Button>("prog-tpl-beispiel")); Settle();
            Assert.Equal("Bildmodell fehlt", w.Find<TextBlock>("prog-blocker-text").Text);
            var miss = w.ImgAiMissing()!.Value.Long;
            Assert.Contains("FLUX.2 klein", miss); Assert.Contains("ausdrücklich", miss); Assert.DoesNotContain("SDXL Turbo oder SD Turbo wählen", miss); Assert.DoesNotContain("FLUX,2", miss); Assert.Contains("GB, frei nutzbar", miss); // M1: nur die Zahl deutsch

            w.Show("ki-bibliothek"); Settle(); w.KiLibraryShow(KiKind.BildErzeugen); Settle();
            Assert.Contains("nicht genutzt", w.Find<TextBlock>("kilib-license-sdxl-turbo").Text);
            Tap(w, "kilib-allow-sdxl-turbo");
            Assert.False(w.KiStore.ImageAllowed("sdxl-turbo")); // ein Klick allein lässt nichts zu
            Assert.Contains("Powered by Stability AI", w.Find<TextBlock>("kilib-msg").Text);
            Assert.Equal("Lizenz geprüft – zulassen", w.Find<Button>("kilib-allow-sdxl-turbo").Content);
            Shot(w, "kilib-bilder-zulassen.png");
            Tap(w, "kilib-allow-sdxl-turbo");
            Assert.True(w.KiStore.ImageAllowed("sdxl-turbo"));
            Assert.Null(w.ImgAiMissing());

            w.Show(Img); Settle();
            Assert.Null(w.TryFind<Border>("prog-blocker"));
            Assert.Contains("Powered by Stability AI", w.Find<TextBlock>("img-license").Text);
            Shot(w, "bilder-mit-ki-sdxl-hinweis.png");

            // FLUX.2 klein kommt dazu: es geht vor, der Hinweis verschwindet
            Model(w, "flux2-klein-4b");
            w.Show(Img); Settle();
            Assert.Null(w.TryFind<TextBlock>("img-license"));
            Assert.Null(w.ImgAiMissing());

            // Sperren lässt die Dateien liegen
            w.Show("ki-bibliothek"); Settle(); w.KiLibraryShow(KiKind.BildErzeugen); Settle();
            Tap(w, "kilib-allow-sdxl-turbo");
            Assert.False(w.KiStore.ImageAllowed("sdxl-turbo"));
            var sdxl = KiLibrary.Models.First(x => x.Id == "sdxl-turbo");
            Assert.True(w.KiStore.ModelReady(sdxl));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0790 KI-Bibliothek „Ausprobieren“ mit FLUX.2 klein: sd-cli bekommt --diffusion-model/--vae/--llm, 4 Schritte, cfg 1.0, 1024 × 1024, --offload-to-cpu")]
    public async Task Try_flux_args()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Runtime(w); Model(w, "flux2-klein-4b");
            IReadOnlyList<string>? got = null;
            w.KiRunOverride = (exe, args, stdin) => { got = args; File.WriteAllBytes(args[args.ToList().IndexOf("-o") + 1], [0x89, 0x50, 0x4E, 0x47]); return Task.FromResult(new Cli.Result(0, "", "")); };
            w.Show("ki-bibliothek"); Settle();
            w.KiLibraryShow(KiKind.BildErzeugen, "flux2-klein-4b"); Settle();
            Assert.Null(w.TryFind<TextBlock>("kilib-try-license"));
            w.Find<TextBox>("kilib-prompt").Text = "ein Leuchtturm bei Sonnenuntergang";
            Tap(w, "kilib-run");
            for (var i = 0; i < 200 && got is null; i++) { Settle(); await Task.Delay(20); }
            Assert.NotNull(got);
            var m = KiLibrary.Models.First(x => x.Id == "flux2-klein-4b");
            string At(string k) => got![got.ToList().IndexOf(k) + 1];
            Assert.Equal(w.KiStore.ModelFile(m, m.Files[0]), At("--diffusion-model"));
            Assert.Equal(w.KiStore.ModelFile(m, m.Files[1]), At("--llm"));
            Assert.Equal(w.KiStore.ModelFile(m, m.Files[2]), At("--vae"));
            Assert.Equal(("4", "1.0", "1024", "1024"), (At("--steps"), At("--cfg-scale"), At("-W"), At("-H")));
            Assert.Contains("--offload-to-cpu", got!); Assert.DoesNotContain("-m", got!);
            Settle();
            Assert.Contains("Fertig", w.Find<TextBlock>("kilib-msg").Text);

            // SDXL Turbo, ausdrücklich ausprobiert: Lizenzhinweis direkt am Erzeugen
            Model(w, "sdxl-turbo");
            w.KiLibraryShow(KiKind.BildErzeugen, "sdxl-turbo"); Settle();
            Assert.Contains("Powered by Stability AI", w.Find<TextBlock>("kilib-try-license").Text);
        }
        finally { w.Close(); }
    }

    static async Task Pump(int n = 8) { for (var i = 0; i < n; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); await Task.Delay(10); } }

    [AvaloniaFact(DisplayName = "T-0790 M2: ohne Grafikkarte meldet „Bilder mit KI“ das sofort mit geschätzter Dauer; „Abbrechen“ beendet den Lauf, kein Bild, keine weiteren Bilder")]
    public async Task Cpu_notice_and_cancel()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            MainWindow.ImageAiOverride = null;
            w.KiRealToolsInTests = true; Runtime(w); Model(w, "flux2-klein-4b");
            var runs = 0; var cancelled = false;
            w.SdRunOverride = async (exe, args, line, ct) =>
            {
                runs++;
                line("[I] Version: Flux.2 klein  --- diffusion_engine.cpp:975");
                line("[I] flash attention auto: CPU -> on (CPU) --- flash_attn.cpp:66"); // so meldet sd-cli das Rechnen ohne Grafikkarte
                try { await Task.Delay(TimeSpan.FromMinutes(5), ct); } catch (OperationCanceledException) { cancelled = true; return new Cli.Result(Cli.Cancelled, "", "Abgebrochen"); }
                return new Cli.Result(1, "", "zu lange");
            };
            w.Show(Img); Settle(); RealClick(w, w.Find<Button>("prog-tpl-beispiel")); Settle();
            var d = w.ProgramActive(Img)!; d.Set("count", "2", "Varianten");
            var run = w.ImgGenerate(d);
            for (var i = 0; i < 300 && w.TryFind<Border>("img-cpu") is null; i++) await Pump(1);
            var msg = w.ProgramMessage(Img);
            Assert.Contains("Keine passende Grafikkarte", msg); Assert.Contains("Minuten", msg); Assert.Contains("für 2 Bilder", msg);
            Assert.Contains("Keine passende Grafikkarte", w.Find<TextBlock>("img-cpu-text").Text);
            Assert.True(w.Find<Button>("img-cancel").IsVisible);
            // „Weiterlaufen lassen“: Frage weg, der Lauf geht weiter
            Tap(w, "img-cpu-continue"); await Pump();
            Assert.Null(w.TryFind<Border>("img-cpu"));
            Assert.False(run.IsCompleted);
            Tap(w, "img-cancel");
            for (var i = 0; i < 300 && !run.IsCompleted; i++) await Pump(1);
            Assert.Equal(0, await run);
            Assert.True(cancelled); Assert.Equal(1, runs); // nach dem Abbruch kein zweites Bild, kein zweiter Versuch
            Assert.Contains("Abgebrochen", w.ProgramMessage(Img));
            Assert.Empty(d.List("images"));
            Assert.False(w.Find<Button>("img-cancel").IsVisible);
        }
        finally { w.SdRunOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0790 M3: Claude-Ausweichweg „bild“ mit zugelassenem SDXL Turbo – Bild entsteht, die Rückmeldung trägt den Lizenzhinweis; mit FLUX.2 klein keiner")]
    public async Task Claude_bild_notice()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            Runtime(w); Model(w, "sdxl-turbo");
            w.KiStore.SetImageAllowed(Principal.LocalOwner, KiLibrary.Models.First(x => x.Id == "sdxl-turbo"), true);
            IReadOnlyList<string>? got = null;
            w.SdRunOverride = (exe, args, line, ct) => { got = args; File.WriteAllBytes(args[args.ToList().IndexOf("-o") + 1], [0x89, 0x50, 0x4E, 0x47]); return Task.FromResult(new Cli.Result(0, "", "")); };
            var folder = Path.Combine(root, "projekt"); Directory.CreateDirectory(folder);
            var (ok, msg) = await w.KiToolRun("bild", "ein Haus", folder, "medien/haus.png");
            Assert.True(ok);
            Assert.Contains("-m", got!); // SDXL: eine Datei
            Assert.Contains("Powered by Stability AI", msg);
            Model(w, "flux2-klein-4b");
            (ok, msg) = await w.KiToolRun("bild", "ein Haus", folder, "medien/haus2.png");
            Assert.True(ok); Assert.Equal("", msg); Assert.Contains("--diffusion-model", got!);
        }
        finally { w.SdRunOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0790 M3/N4: Musikvideo mit zugelassenem SDXL Turbo – Lizenzhinweis im Bereich und in der Abschlussmeldung, Herkunft neben Figuren- und Startbild")]
    public async Task Musikvideo_notice_and_provenance()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            Runtime(w); Model(w, "sdxl-turbo");
            w.KiStore.SetImageAllowed(Principal.LocalOwner, KiLibrary.Models.First(x => x.Id == "sdxl-turbo"), true);
            var f = Path.Combine(root, "lied.mp3"); File.WriteAllBytes(f, "ID3"u8.ToArray());
            var s = new SongLibrary(root).Add(new MusicSong { Title = "Lied", Style = "pop", Lyrics = "[Strophe]\nIch warte am Meer", Seconds = 10, File = f });
            w.StemSplitOverride = (src, dir) => { Directory.CreateDirectory(dir); File.WriteAllBytes(Path.Combine(dir, "begleitung.wav"), [1]); File.WriteAllBytes(Path.Combine(dir, "gesang.wav"), [1]); return Task.FromResult(true); };
            w.SectionsOverride = _ => Task.FromResult<string?>("""{"bpm":120,"duration":10,"sections":[{"start":0,"end":10,"energy":1.0}]}""");
            w.SingersOverride = _ => Task.FromResult<string?>("""{"singers":[{"id":0,"gender":"w","voice":"Alt"}],"phrases":[{"start":1,"end":5,"singer":0}]}""");
            w.WordsOverride = _ => Task.FromResult<string?>(null);
            w.ThemeOverride = _ => Task.FromResult<string?>(null);
            w.VideoKiOverride = (exe, args) => { var i = args.ToList().IndexOf("-o"); var o = i >= 0 ? args[i + 1] : args[^1]; Directory.CreateDirectory(Path.GetDirectoryName(o)!); File.WriteAllText(o, "x"); return Task.FromResult(true); };
            w.VideoCheckOverride = (clip, attempt) => Task.FromResult("""{"ok":true,"issues":[]}""");
            w.VisionCheckOverride = clip => Task.FromResult<string?>("OK");
            w.MusicStudioSelect(s.Id); w.MsDetailTab("video"); w.Show("musik-studio"); await Pump();
            await w.MsScriptPlan(s.Id); await Pump();
            Assert.Contains("Powered by Stability AI", w.Find<TextBlock>("ms-vk-license").Text);
            await w.MsRenderVideo(s.Id, preview: true); await Pump();
            Assert.Contains("Powered by Stability AI", w.MsMessage);
            var stills = Directory.GetFiles(root, "*.png.json", SearchOption.AllDirectories);
            Assert.NotEmpty(stills);
            Assert.All(stills, j => { var t = File.ReadAllText(j); Assert.Contains("\"Model\": \"sdxl-turbo\"", t); Assert.Contains("\"License\": \"Stability AI Community\"", t); });
        }
        finally { w.Close(); }
    }
}
