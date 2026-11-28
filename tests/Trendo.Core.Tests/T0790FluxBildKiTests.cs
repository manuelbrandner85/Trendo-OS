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
        Assert.Contains("eigener Prüfung", KiLibrary.StabilityNotice);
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
}
