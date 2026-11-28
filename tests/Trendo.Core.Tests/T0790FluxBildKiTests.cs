using System.Text.Json;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0790: Bild-KI auf FLUX.2 [klein] 4B (Apache-2.0). SD/SDXL Turbo nur ausdrücklich zugelassen, nie automatisch;
/// Argumente genau nach docs/flux2.md der hinterlegten stable-diffusion.cpp-Fassung; Herkunft nennt Modell und Lizenz.</summary>
public class T0790FluxBildKiTests
{
    static KiLibraryModel Get(string id) => KiLibrary.Models.First(m => m.Id == id);
    static string Temp() { var d = Path.Combine(Path.GetTempPath(), "trendo-t0790-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }

    [Fact(DisplayName = "T-0790 Katalog: FLUX.2 klein 4B ist das erste Bildmodell – Apache-2.0, drei Dateien mit Größe und SHA-256 von Hugging Face, keine 9B-Fassung")]
    public void Flux_in_catalog()
    {
        var f = KiLibrary.OfKind(KiKind.BildErzeugen).First();
        Assert.Equal("flux2-klein-4b", f.Id);
        Assert.Equal("Apache-2.0", f.License); Assert.True(f.OpenLicense);
        Assert.Equal(KiRuntime.StableDiffusionCpp, f.Runtime);
        Assert.Equal(["flux-2-klein-4b.safetensors", "qwen_3_4b.safetensors", "flux2-vae.safetensors"], f.Files.Select(x => x.FileName));
        Assert.Equal([7_751_105_712L, 8_044_982_048L, 336_211_292L], f.Files.Select(x => x.Bytes));
        Assert.All(f.Files, x => { Assert.StartsWith("https://huggingface.co/Comfy-Org/Flux-2-Klein-4B/resolve/main/split_files/", x.Url); Assert.True(x.HasSha); });
        Assert.Equal("ec3d4e733a771f61c052fb4856c48b336c55eaf2c65487c2a1faeb9bbda7a343", f.Files[0].Sha256);
        Assert.True(f.Checksum.Fixed);
        Assert.Equal(new KiImageGen(KiImageLayout.Flux2, 4, 1024, 1.0, true, true), f.Image);
        Assert.DoesNotContain(KiLibrary.Models, m => m.Id.Contains("9b", StringComparison.OrdinalIgnoreCase) || m.Files.Any(x => x.Url.Contains("klein-9B", StringComparison.OrdinalIgnoreCase)));
        // ehrlich: 15 GB auf der Platte, Größe 1024 × 1024 laut Modellkarte
        Assert.InRange(f.Bytes / (double)(1L << 30), 14.9, 15.1);
        Assert.Contains("1024 × 1024", f.GoodFor);
    }

    [Fact(DisplayName = "T-0790 Auswahlreihenfolge: FLUX.2 klein zuerst; SD/SDXL Turbo nur, wenn zugelassen – sonst nie")]
    public void Order()
    {
        Assert.Equal(["flux2-klein-4b"], KiLibrary.ImageModels(_ => false).Select(m => m.Id));
        Assert.Equal(["flux2-klein-4b", "sdxl-turbo"], KiLibrary.ImageModels(id => id == "sdxl-turbo").Select(m => m.Id));
        Assert.Equal("flux2-klein-4b", KiLibrary.ImageModels(_ => true).First().Id);
        foreach (var id in new[] { "sd-turbo", "sdxl-turbo" })
        {
            var m = Get(id);
            Assert.False(m.Image!.Auto); Assert.False(m.OpenLicense);
            Assert.Equal(KiLibrary.StabilityNotice, m.Image.LicenseNotice);
        }
        Assert.Contains("Stability AI Community License", KiLibrary.StabilityNotice);
        Assert.Contains("1 Million US-Dollar", KiLibrary.StabilityNotice);
        Assert.Contains("registrieren", KiLibrary.StabilityNotice);
        Assert.Contains("Powered by Stability AI", KiLibrary.StabilityNotice);
        Assert.Contains("selbst prüfen", KiLibrary.StabilityNotice);
        // N3: korrekt nach der Lizenz (Stand 05.07.2024) – Hinweispflicht bei Weitergabe von Modell/abgeleiteten Werken/Produkten, Bilder sind keine abgeleiteten Werke
        Assert.Contains("05.07.2024", KiLibrary.StabilityNotice);
        Assert.Contains("Erzeugte Bilder zählen laut Lizenz nicht als abgeleitete Werke", KiLibrary.StabilityNotice);
        Assert.DoesNotContain("Wer Bilder", KiLibrary.StabilityNotice);
    }

    [Fact(DisplayName = "T-0790 Kein Automatismus: liegt nur SDXL Turbo da, nimmt Trendo es nicht – erst nach „zulassen“; Sperren lässt die Dateien liegen")]
    public void No_auto_sdxl()
    {
        var d = Temp();
        try
        {
            var store = new KiLibraryStore(d);
            var exe = store.RuntimeExe(KiRuntime.StableDiffusionCpp);
            Directory.CreateDirectory(Path.GetDirectoryName(exe)!); File.WriteAllText(exe, "MZ");
            var sdxl = Get("sdxl-turbo");
            Directory.CreateDirectory(store.ModelDir(sdxl));
            var file = T0757RestpunkteTests.Sparse(store.ModelFile(sdxl, sdxl.Files[0]), sdxl.Files[0].Bytes); // belegt keinen Platz
            Assert.True(store.ModelReady(sdxl));
            Assert.Null(store.ImageModel()); // nie automatisch

            store.SetImageAllowed(Principal.LocalOwner, sdxl, true);
            Assert.True(store.ImageAllowed("sdxl-turbo")); Assert.False(store.ImageAllowed("sd-turbo"));
            Assert.Equal("sdxl-turbo", store.ImageModel()!.Id);

            // FLUX.2 klein dazu: es geht wieder vor
            var flux = Get("flux2-klein-4b");
            Directory.CreateDirectory(store.ModelDir(flux));
            foreach (var f in flux.Files) T0757RestpunkteTests.Sparse(store.ModelFile(flux, f), f.Bytes);
            Assert.Equal("flux2-klein-4b", store.ImageModel()!.Id);

            store.SetImageAllowed(Principal.LocalOwner, sdxl, false);
            Assert.False(store.ImageAllowed("sdxl-turbo"));
            Assert.True(File.Exists(file)); // nichts gelöscht
            Assert.Throws<ArgumentException>(() => store.SetImageAllowed(Principal.LocalOwner, flux, true)); // FLUX braucht keine Zulassung
            Assert.Throws<UnauthorizedAccessException>(() => store.SetImageAllowed(Principal.ChildProfile, sdxl, true));
        }
        finally { Directory.Delete(d, true); }
    }

    [Fact(DisplayName = "T-0790 Argumente FLUX.2 klein genau nach docs/flux2.md: --diffusion-model, --vae, --llm, --cfg-scale 1.0, --steps 4, --offload-to-cpu – ohne -m und ohne Ausschlussliste")]
    public void Flux_args()
    {
        var m = Get("flux2-klein-4b");
        var a = KiLibrary.ImageArgs(m, f => @"M\" + f.FileName, "a lovely cat", "out.png", 1024, 1024, 42, negative: "blurry", vaeTiling: true);
        Assert.Equal(["--diffusion-model", @"M\flux-2-klein-4b.safetensors", "--vae", @"M\flux2-vae.safetensors", "--llm", @"M\qwen_3_4b.safetensors",
            "-p", "a lovely cat", "-o", "out.png", "--cfg-scale", "1.0", "--steps", "4", "-W", "1024", "-H", "1024", "--seed", "42", "--offload-to-cpu"], a);
        // Bilder mit KI: Stil an die Beschreibung, keine Ausschlussliste
        var b = ImageAiKit.Args(m, f => f.FileName, "Haus", "foto", "", "o.png", 1024, 576, 7);
        Assert.DoesNotContain("-m", b); Assert.DoesNotContain("-n", b); Assert.DoesNotContain("--vae-tiling", b);
        Assert.Equal(ImageAiKit.FullPrompt("Haus", "foto"), b[b.ToList().IndexOf("-p") + 1]);
        // SDXL Turbo bleibt wie bisher (eine Datei, 4 Schritte, Ausschlussliste, VAE-Kacheln)
        var sd = Get("sdxl-turbo");
        Assert.Equal(ImageAiKit.Args("x.safetensors", "Haus", "foto", "", "o.png", 1024, 1024, 7, true),
            ImageAiKit.Args(sd, _ => "x.safetensors", "Haus", "foto", "", "o.png", 1024, 1024, 7));
        Assert.Equal("1", KiLibrary.ImageArgs(Get("sd-turbo"), _ => "s", "p", "o", 512, 512)[7]);
        Assert.Throws<ArgumentException>(() => KiLibrary.ImageArgs(Get("wan2.1-t2v-1.3b"), _ => "", "p", "o", 1, 1));
    }

    [Fact(DisplayName = "T-0790 Größe aus den Modelldaten: FLUX.2 klein 1024er Fläche, SD Turbo 512; Musikvideo-Startbild bei FLUX 1024 × 576")]
    public void Sizes()
    {
        Assert.Equal((1024, 1024), ImageAiKit.Size("quadrat", Get("flux2-klein-4b").Image!.Size));
        Assert.Equal((512, 512), ImageAiKit.Size("quadrat", Get("sd-turbo").Image!.Size));
        Assert.Equal((1024, 576), MusicVideoRender.KeyframeSize(false, flux2: true));
        Assert.Equal((576, 1024), MusicVideoRender.KeyframeSize(true, flux2: true));
        Assert.Equal((768, 448), MusicVideoRender.KeyframeSize(false)); // SDXL-Messung bleibt
    }

    [Fact(DisplayName = "T-0790 Herkunft: der Nachweis neben dem Bild nennt Modell-Id und Lizenz „Apache-2.0“")]
    public void Provenance_license()
    {
        var d = Temp();
        try
        {
            var png = Path.Combine(d, "b.png"); File.WriteAllBytes(png, [0x89, 0x50, 0x4E, 0x47]);
            var m = Get("flux2-klein-4b");
            var f = ImageAiKit.WriteProvenance(png, new("stable-diffusion.cpp", m.Id, "Haus", "foto", "", 7, 1024, 1024, DateTime.UtcNow, "", License: m.License));
            using var j = JsonDocument.Parse(File.ReadAllText(f));
            Assert.Equal("flux2-klein-4b", j.RootElement.GetProperty("Model").GetString());
            Assert.Equal("Apache-2.0", j.RootElement.GetProperty("License").GetString());
            Assert.True(j.RootElement.GetProperty("AiGenerated").GetBoolean());
        }
        finally { Directory.Delete(d, true); }
    }

    [Fact(DisplayName = "T-0790 N1: Zulassungsdatei mit Müll- oder Binärinhalt – nichts gilt als zugelassen, kein Absturz; Zulassen schreibt sie sauber neu")]
    public void Allowed_file_garbage()
    {
        var d = Temp();
        try
        {
            var store = new KiLibraryStore(d);
            Directory.CreateDirectory(store.Root);
            var bytes = new byte[4096]; new Random(5).NextBytes(bytes); bytes[100] = (byte)'\n';
            File.WriteAllBytes(store.ImageAllowedFile, [.. "flux2-klein-4b\nunbekannt\n"u8.ToArray(), .. bytes]);
            Assert.False(store.ImageAllowed("sdxl-turbo")); Assert.False(store.ImageAllowed("sd-turbo"));
            Assert.False(store.ImageAllowed("flux2-klein-4b")); // kein Modell mit Auflagen – zählt nicht
            Assert.False(store.ImageAllowed("unbekannt"));
            store.SetImageAllowed(Principal.LocalOwner, Get("sdxl-turbo"), true);
            Assert.Equal("sdxl-turbo\n", File.ReadAllText(store.ImageAllowedFile)); // Müll verworfen
            // gesperrte Datei (Ordner statt Datei → UnauthorizedAccessException beim Lesen): ebenfalls nichts zugelassen, kein Absturz
            File.Delete(store.ImageAllowedFile); Directory.CreateDirectory(store.ImageAllowedFile);
            Assert.False(store.ImageAllowed("sdxl-turbo"));
        }
        finally { Directory.Delete(d, true); }
    }

    [Fact(DisplayName = "T-0790 M2: Prozessor statt Grafikkarte wird an der sd-cli-Ausgabe erkannt; Meldung nennt geschätzte Dauer, weiterlaufen oder abbrechen")]
    public void Cpu_detection()
    {
        Assert.True(ImageAiKit.RunsOnCpu("[I] flash attention auto: CPU -> on (CPU) --- flash_attn.cpp:66")); // Rohlog ohne Vulkan, 28.11.2026
        Assert.True(ImageAiKit.RunsOnCpu("[I] conv2d direct auto: CPU -> off (no implicit GEMM path) --- conv_direct.cpp:90"));
        Assert.True(ImageAiKit.RunsOnCpu("ggml_vulkan: No devices found."));
        Assert.False(ImageAiKit.RunsOnCpu("[I] flash attention auto: Vulkan0 -> on (Vulkan NVIDIA RTX) --- flash_attn.cpp:78")); // mit Grafikkarte
        Assert.False(ImageAiKit.RunsOnCpu("load_backend: loaded CPU backend from ggml-cpu-haswell.dll")); // steht auch mit Grafikkarte da
        Assert.False(ImageAiKit.RunsOnCpu(null));
        var flux = Get("flux2-klein-4b");
        Assert.InRange(ImageAiKit.CpuMinutes(flux, 1024, 1024), 13, 16); // gemessen: 193 s je Schritt, 4 Schritte
        var t = ImageAiKit.CpuNotice(flux, 1024, 1024, 2);
        Assert.Contains("Keine passende Grafikkarte", t); Assert.Contains("Minuten", t); Assert.Contains("für 2 Bilder", t);
        Assert.Contains("weiterlaufen lassen oder abbrechen", t);
        Assert.Contains("Ohne passende Grafikkarte", flux.HowTo);
    }

    [Fact(DisplayName = "T-0790 N4: Herkunft eines Bildes lesen (Modell, Lizenz); Video-Herkunft nimmt sie je Szene auf; kaputter Nachweis → nichts")]
    public void Provenance_read_and_video()
    {
        var d = Temp();
        try
        {
            var png = Path.Combine(d, "s.png"); File.WriteAllBytes(png, [1, 2]);
            Assert.Equal((null, null), ImageAiKit.ProvenanceOf(png));
            ImageAiKit.WriteProvenance(png, new("stable-diffusion.cpp", "flux2-klein-4b", "p", "", "", 1, 1024, 576, DateTime.UtcNow, "", License: "Apache-2.0"));
            Assert.Equal(("flux2-klein-4b", "Apache-2.0"), ImageAiKit.ProvenanceOf(png));
            File.WriteAllText(png + ".json", "{ kaputt");
            Assert.Equal((null, null), ImageAiKit.ProvenanceOf(png));
            var mp4 = Path.Combine(d, "v.mp4"); File.WriteAllBytes(mp4, [0]);
            var f = VideoAiKit.WriteProvenance(mp4, new("t", [new("p", 3, "zoom", "", "ki", "abc", "flux2-klein-4b", "Apache-2.0")], 1024, 576, 3, DateTime.UtcNow, ""));
            var txt = File.ReadAllText(f);
            Assert.Contains("\"Model\": \"flux2-klein-4b\"", txt); Assert.Contains("\"License\": \"Apache-2.0\"", txt);
        }
        finally { Directory.Delete(d, true); }
    }
}
