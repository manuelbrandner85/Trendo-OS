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
                Assert.Contains("Stability AI Community License", t); Assert.Contains("Powered by Stability AI", t); Assert.Contains("registrieren", t); Assert.Contains("eigener Prüfung", t);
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
            Assert.Contains("FLUX.2 klein", miss); Assert.Contains("ausdrücklich", miss); Assert.DoesNotContain("SDXL Turbo oder SD Turbo wählen", miss);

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
}
