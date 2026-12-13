using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.T0829b;

namespace Trendo.App.Tests;

/// <summary>T-0829f (STUDIO-IMAGEAI-01): „Bilder mit KI“ als Arbeitsfläche. Das Werkzeug sd-cli ist ersetzt (kein Modell, keine Grafikkarte, kein ComfyUI); alles andere läuft echt.</summary>
[Collection("Claude")]
public class T0829fBilder_Ui
{
    const string K = "bild-ki-programm";

    /// <summary>Eine gemalte Testlandschaft: Himmel, Sonne, Hügel. Der Startwert bestimmt die Farben.</summary>
    internal static void Png(string file, int seed, int w = 320, int h = 320)
    {
        var zeilen = new byte[h * (w * 3 + 1)]; var r = new Random(seed); int a = r.Next(60, 200), c = r.Next(40, 160), o = 0; double sx = w * r.NextDouble(), p = r.NextDouble() * 6;
        for (var y = 0; y < h; y++)
        {
            zeilen[o++] = 0; var t = (double)y / h;
            for (var x = 0; x < w; x++)
            {
                int R = (int)(a + 55 * t), G = (int)(c + 60 * t), B = (int)(210 - 90 * t);
                if ((x - sx) * (x - sx) + (y - h * 0.35) * (y - h * 0.35) < w * w / 90.0) (R, G, B) = (255, 226, 150);
                if (y > h * (0.66 + 0.07 * Math.Sin(x * 6.0 / w + p))) (R, G, B) = (40 + c / 4, 70 + a / 5, 60);
                zeilen[o++] = (byte)R; zeilen[o++] = (byte)G; zeilen[o++] = (byte)B;
            }
        }
        // PNG von Hand: der Test-Zeichner ohne Skia schreibt keine echten Bilddateien
        using var daten = new MemoryStream(); using (var z = new System.IO.Compression.ZLibStream(daten, System.IO.Compression.CompressionLevel.Fastest, true)) z.Write(zeilen);
        using var f = File.Create(file); f.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]); byte[] Z(int v) => [(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v];
        void Teil(string art, byte[] d) { byte[] k = [.. System.Text.Encoding.ASCII.GetBytes(art), .. d]; f.Write(Z(d.Length)); f.Write(k); var crc = 0xFFFFFFFFu; foreach (var b in k) { crc ^= b; for (var i = 0; i < 8; i++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xEDB88320u : crc >> 1; } f.Write(Z((int)~crc)); }
        Teil("IHDR", [.. Z(w), .. Z(h), 8, 2, 0, 0, 0]); Teil("IDAT", daten.ToArray()); Teil("IEND", []);
    }

    static (MainWindow W, string Root, ProgramDocument D) Offen(string vorlage = "beispiel", bool bereit = true)
    {
        if (bereit) MainWindow.ImageAiOverride = (_, seed, png, w, h) => { Png(png, seed, w / 4, h / 4); return Task.FromResult(true); };
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.ProgramBand = false;
        w.ProgramNew(K, vorlage); w.Show(K); Until(() => Find<Border>(w, "img-side") is { Bounds.Width: > 0 }, "Seite angeordnet");
        return (w, root, w.ProgramActive(K)!);
    }
    static void Zu(MainWindow w) { MainWindow.ImageAiOverride = null; MainWindow.ImgRecycleOverride = null; w.Close(); }
    static int Malen(MainWindow w, ProgramDocument d) { var t = w.ImgGenerate(d); Until(() => t.IsCompleted, "gemalt"); Pump(); return t.Result; }
    static List<string> Bilder(ProgramDocument d) => [.. d.List("images").Select(n => n!.ToString())];
    static ImageAiKit.Provenance Nachweis(string png) => ImageAiKit.ReadProvenance(png)!;

    /// <summary>Echter Weg mit FLUX.2 klein (leere Sparse-Dateien), nur der Prozess sd-cli ist ersetzt.</summary>
    static (MainWindow W, ProgramDocument D) Echt(Func<IReadOnlyList<string>, Action<string>, CancellationToken, Task<Cli.Result>> sd)
    {
        MainWindow.ImageAiOverride = null; var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000; w.ProgramBand = false;
        w.KiRealToolsInTests = true; T0790_FluxBildKi_Ui.Runtime(w); T0790_FluxBildKi_Ui.Model(w, "flux2-klein-4b"); w.SdRunOverride = (_, args, line, ct) => sd(args, line, ct);
        w.ProgramNew(K, "beispiel"); w.Show(K); Pump(); return (w, w.ProgramActive(K)!);
    }
    static string Arg(IReadOnlyList<string> a, string k) => a[a.ToList().IndexOf(k) + 1];
    static async Task<Cli.Result> Warte(CancellationToken ct) { try { await Task.Delay(Timeout.Infinite, ct); } catch (OperationCanceledException) { } return new(Cli.Cancelled, "", "Abgebrochen"); }

    [AvaloniaFact(DisplayName = "T-0829f Bilder: Verlauf, großes Bild und Einstellungen nebeneinander, schmal untereinander; Arbeitsfläche gemeldet; ohne Knopfleiste ist „Bilder malen“ der eine goldene Knopf")]
    public void Flaeche()
    {
        var (w, _, d) = Offen();
        try
        {
            double X(string n) => At(w, Get<Border>(w, n), 0, 0).X; double Y(string n) => At(w, Get<Border>(w, n), 0, 0).Y;
            Assert.True(X("img-history") < X("img-center") && X("img-center") < X("img-side")); Assert.True(Get<Border>(w, "img-center").Bounds.Width > 700);
            Assert.NotEmpty(w.ProgramCatalogInspect(K).Item1); w.Show(K); Pump();
            var gold = w.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && MainWindow.IsGold(b) && b.Name is not ("auftrag-pruefen" or "desk-prompt-go")).Select(b => b.Name).ToList(); Assert.Equal(["img-go"], gold);
            Assert.False(Get<Expander>(w, "img-advanced").IsExpanded); // Erweitertes ist eingeklappt
            Get<ScrollViewer>(w, "img-scroll").MaxWidth = 700; Until(() => Y("img-side") > Y("img-center") + 50, "untereinander"); Assert.Equal(X("img-side"), X("img-center"), 1);
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Bilder: Getipptes zählt sofort beim Klick, jedes Bild behält alle Einstellungen; Auswahl im Verlauf, gleicher Startwert, Varianten, Einstellungen übernehmen")]
    public void Malen_und_verlauf()
    {
        var (w, _, d) = Offen("leer");
        try
        {
            Assert.True(d.Flag("random")); // neue Dokumente: jedes Mal ein neuer Startwert
            Type(w, "img-prompt", "Ein Leuchtturm im Nebel"); Click(w, "img-count-3"); Click(w, "img-format-quer"); Click(w, "img-go"); // kein Warten nach dem Tippen
            Until(() => Bilder(d).Count == 3, "drei Bilder"); Until(() => Find<Button>(w, "img-go") is { IsEffectivelyVisible: true, IsEnabled: true }, "fertig");
            var b = Bilder(d); Assert.All(b, p => Assert.Equal("Ein Leuchtturm im Nebel", Nachweis(p).Prompt)); Assert.Equal(3, b.Select(p => Nachweis(p).Seed).Distinct().Count());
            var erster = Nachweis(b[0]); Assert.True(erster.Width > erster.Height); Assert.Equal(erster.Seed.ToString(), d.Text("seed")); Assert.StartsWith("✓ 3 Bilder fertig", w.ProgramMessage(K));
            Assert.Equal(3, Get<WrapPanel>(w, "img-gallery").Children.Count);
            // neuestes zuerst; das älteste anklicken zeigt seine Angaben
            Click(w, "img-thumb-2"); Assert.Contains(erster.Seed.ToString(), w.GetVisualDescendants().OfType<SelectableTextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text));
            // noch einmal: gleicher Startwert, gleiche Größe, genau ein Bild – auch wenn die Felder inzwischen anders stehen
            Type(w, "img-prompt", "Etwas ganz anderes"); Click(w, "img-again"); Until(() => Bilder(d).Count == 4, "wiederholt"); Pump(); var viertes = Nachweis(Bilder(d)[3]);
            Assert.Equal((erster.Prompt, erster.Style, erster.Seed, erster.Width, erster.Height), (viertes.Prompt, viertes.Style, viertes.Seed, viertes.Width, viertes.Height)); Assert.Equal(File.ReadAllBytes(b[0]), File.ReadAllBytes(Bilder(d)[3]));
            Assert.Equal("Etwas ganz anderes", d.Text("prompt"));
            // Varianten: gleiche Beschreibung, neue Startwerte
            Click(w, "img-count-2"); Click(w, "img-vary"); Until(() => Bilder(d).Count == 6, "Varianten"); Pump();
            Assert.All(Bilder(d).Skip(4), p => { Assert.Equal(erster.Prompt, Nachweis(p).Prompt); Assert.NotEqual(erster.Seed, Nachweis(p).Seed); });
            // Einstellungen übernehmen ist ein Schritt
            Click(w, "img-take"); Assert.Equal((erster.Prompt, "quer", Nachweis(Bilder(d)[5]).Seed.ToString()), (d.Text("prompt"), d.Text("format"), d.Text("seed"))); Assert.False(d.Flag("random"));
            Assert.True(d.Undo()); Assert.Equal("Etwas ganz anderes", d.Text("prompt")); Assert.True(d.Flag("random"));
            // Pfeiltaste blättert
            w.Show(K); Click(w, "img-thumb-0"); Press(w, PhysicalKey.ArrowRight); Until(() => w.FocusManager?.GetFocusedElement() is Button { Name: "img-thumb-1" }, "nächstes Bild");
        }
        finally { Zu(w); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f Bilder: eine offene Beschreibung geht auf keinem Weg verloren (Speichern, Menü-Stand, Rückgängig, Schließen, Fenster zu, anderes Dokument)")]
    [InlineData("strg-s")] [InlineData("strg-w")] [InlineData("fenster")] [InlineData("wechsel")] [InlineData("rueckgaengig")] [InlineData("stil")]
    public void Offenes_feld(string weg)
    {
        var (w, _, d) = Offen(); var zu = false;
        try
        {
            w.AutoSaveDocs = weg is "strg-w" or "fenster"; if (weg == "wechsel") { w.ProgramNew(K, "leer"); w.Show(K); Pump(); d = w.ProgramActive(K)!; }
            Type(w, "img-prompt", "Noch im Feld");
            switch (weg)
            {
                case "strg-s": Press(w, PhysicalKey.S, RawInputModifiers.Control); Assert.StartsWith("Gespeichert", w.ProgramMessage(K)); Assert.Equal("Noch im Feld", ProgramDocument.Load(d.Path!).Text("prompt")); break;
                case "strg-w": Press(w, PhysicalKey.W, RawInputModifiers.Control); Assert.Equal("Noch im Feld", ProgramDocument.Load(d.Path!).Text("prompt")); break;
                case "fenster": zu = true; Zu(w); Pump(); Assert.Equal("Noch im Feld", ProgramDocument.Load(d.Path!).Text("prompt")); break;
                case "wechsel": Click(w, "prog-tab-0"); Assert.NotSame(d, w.ProgramActive(K)); Assert.Equal("Noch im Feld", d.Text("prompt")); Assert.NotEqual("Noch im Feld", w.ProgramActive(K)!.Text("prompt")); Assert.NotEqual("Noch im Feld", Get<TextBox>(w, "img-prompt").Text); break;
                case "rueckgaengig": var alt = ProgramAlt(w, d); Assert.Equal("Noch im Feld", d.Text("prompt")); Assert.True(d.Undo()); Assert.Equal(alt, d.Text("prompt")); Assert.True(d.Redo()); Assert.Equal("Noch im Feld", d.Text("prompt")); break;
                default: Click(w, "img-count-4"); Assert.Equal(("Noch im Feld", "4"), (d.Text("prompt"), d.Text("count"))); break;
            }
        }
        finally { w.AutoSaveDocs = false; if (!zu) Zu(w); }
    }
    static string ProgramAlt(MainWindow w, ProgramDocument d) { var alt = d.Text("prompt"); w.ProgramRun(K, () => { }); Pump(); return alt; }

    [AvaloniaFact(DisplayName = "T-0829f Bilder: der Fortschritt kommt aus den Zeilen von sd-cli, weitertippen stört nicht, „Abbrechen“ lässt fertige Bilder liegen")]
    public void Fortschritt()
    {
        Action<string>? zeile = null; TaskCompletionSource? weiter = null; var n = 0;
        var (w, d) = Echt(async (args, line, ct) =>
        {
            zeile = line; if (++n == 2) return await Warte(ct); weiter = new(); await weiter.Task; Png(Arg(args, "-o"), n); return new(0, "", "");
        });
        try
        {
            var lauf = w.ImgGenerate(d); Until(() => zeile is not null && Find<Button>(w, "img-cancel") is { IsEffectivelyVisible: true }, "Lauf sichtbar");
            Assert.True(Get<ProgressBar>(w, "img-progress").IsIndeterminate); Assert.False(Find<Button>(w, "img-go")!.IsVisible);
            foreach (var l in File.ReadAllLines(Path.Combine(Ordner(), "reports", "T-0790", "bild-ki-lauf.log")).TakeWhile(l => !l.Contains("3/4"))) zeile!(l); // echte Ausgabe eines früheren Laufs
            Until(() => Get<TextBlock>(w, "img-status").Text == "Bild 1 von 2 · Schritt 2 von 4", "Schritt 2 von 4"); Assert.Equal(0.25, Get<ProgressBar>(w, "img-progress").Value, 3);
            Type(w, "img-prompt", "Schon der nächste Einfall"); weiter!.SetResult(); Until(() => Bilder(d).Count == 1 && n == 2, "erstes Bild fertig"); Pump();
            Assert.Equal("Schon der nächste Einfall", Get<TextBox>(w, "img-prompt").Text); Assert.IsType<TextBox>(w.FocusManager?.GetFocusedElement()); w.KeyTextInput("!"); Pump(); Assert.Equal("Schon der nächste Einfall!", Get<TextBox>(w, "img-prompt").Text);
            Click(w, "img-cancel"); Until(() => lauf.IsCompleted, "beendet"); Assert.Equal(1, lauf.Result); Assert.Equal("Abgebrochen – 1 Bild von 2 fertig.", w.ProgramMessage(K)); Assert.Single(Bilder(d)); Assert.True(File.Exists(Bilder(d)[0]));
        }
        finally { w.Close(); }
    }
    static string Ordner() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (d is not null && !Directory.Exists(Path.Combine(d.FullName, "reports"))) d = d.Parent; return d!.FullName; }

    [AvaloniaFact(DisplayName = "T-0829f Bilder: ein Lauf gehört zu seinem Dokument – im anderen steht nur ein Hinweis, das fertige Bild landet im richtigen")]
    public void Zwei_dokumente()
    {
        var fertig = new TaskCompletionSource(); var (w, d) = Echt(async (args, _, _) => { await fertig.Task; Png(Arg(args, "-o"), 5); return new(0, "", ""); });
        try
        {
            d.Set("count", "1", "Anzahl"); var lauf = w.ImgGenerate(d); Pump(); var zwei = w.ProgramNew(K, "leer"); w.Show(K); Pump();
            Assert.False(Find<Button>(w, "img-cancel")!.IsVisible); Assert.False(Get<Button>(w, "img-go").IsEnabled); Assert.Contains("wird gerade gemalt", Get<TextBlock>(w, "img-status").Text); Assert.DoesNotContain("Es wird gemalt", w.ProgramMessage(K) ?? "");
            zwei.Set("prompt", "Ein Baum", "Beschreibung"); var nein = w.ImgGenerate(zwei); Until(() => nein.IsCompleted, "abgelehnt"); Assert.Equal(0, nein.Result); Assert.Contains("In „", w.ProgramMessage(K));
            fertig.SetResult(); Until(() => lauf.IsCompleted, "fertig"); Pump(); Assert.Single(Bilder(d)); Assert.Empty(Bilder(zwei)); Assert.Same(zwei, w.ProgramActive(K)); Assert.DoesNotContain("✓ 1 Bild", w.ProgramMessage(K) ?? ""); Assert.True(Get<Button>(w, "img-go").IsEnabled);
            Assert.Contains(w.GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.Contains("1 Bild fertig") == true); // Hinweis mit „Öffnen“
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Bilder: Dokument schließen bricht den Lauf ab, schreibt nichts mehr hinein und meldet keinen Erfolg; ein anderes Dokument kann danach malen")]
    public void Schliessen_bricht_ab()
    {
        var ab = 0; var (w, d) = Echt(async (args, _, ct) => { var r = await Warte(ct); ab++; Png(Arg(args, "-o"), 1); return r; });
        try
        {
            var lauf = w.ImgGenerate(d); Pump(); var vor = d.Data.ToJsonString(); w.ProgramClose(K, 0); w.Show(K); Until(() => lauf.IsCompleted, "Lauf beendet"); Pump();
            Assert.Equal((1, 0), (ab, lauf.Result)); Assert.Equal(vor, d.Data.ToJsonString()); Assert.DoesNotContain("fertig", w.ProgramMessage(K) ?? "");
            Assert.DoesNotContain(w.GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.Contains("fertig.") == true);
            w.SdRunOverride = (_, args, _, _) => { Png(Arg(args, "-o"), 2); return Task.FromResult(new Cli.Result(0, "", "")); }; var neu = w.ProgramNew(K, "beispiel"); w.Show(K); Pump(); Assert.Equal(2, Malen(w, neu));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Bilder: Zeitüberschreitung heißt auch so (kein zweiter Versuch, kein „Abgebrochen“), ein Fehler zeigt kein Platzhalterbild")]
    public void Zeitgrenze_und_fehler()
    {
        var n = 0; var exit = -2; var (w, d) = Echt((_, _, _) => { n++; return Task.FromResult(new Cli.Result(exit, "", "error: ggml out of memory")); });
        try
        {
            Assert.Equal(0, Malen(w, d)); Assert.Equal(1, n); Assert.Contains("nach einer Stunde nicht fertig", w.ProgramMessage(K)); Assert.DoesNotContain("Abgebrochen", w.ProgramMessage(K)); Assert.Empty(Bilder(d));
            exit = 1; n = 0; Assert.Equal(0, Malen(w, d)); Assert.Contains("kein Bild geliefert", w.ProgramMessage(K)); Assert.Empty(Bilder(d)); Assert.Null(Find<Image>(w, "img-big")); Assert.NotNull(Find<StackPanel>(w, "img-start"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Bilder: Weiterarbeiten gibt sd-cli das Ausgangsbild mit, Original und Beschreibung bleiben; mit SDXL Turbo sagt Trendo, dass es nicht geht")]
    public void Weiterarbeiten()
    {
        IReadOnlyList<string> a = []; var (w, d) = Echt((args, _, _) => { a = args; Png(Arg(args, "-o"), 3, 384, 256); return Task.FromResult(new Cli.Result(0, "", "")); });
        try
        {
            d.Set("count", "1", "Anzahl"); Malen(w, d); var orig = Bilder(d)[0]; var bytes = File.ReadAllBytes(orig); var prompt = d.Text("prompt"); Assert.DoesNotContain("-r", a);
            Click(w, "img-continue"); Until(() => w.FocusManager?.GetFocusedElement() is TextBox { Name: "img-prompt" }, "Feld bereit"); Assert.Equal("", Get<TextBox>(w, "img-prompt").Text);
            Click(w, "img-go"); Until(() => w.ProgramMessage(K) == "Beschreibe, was sich am Bild ändern soll.", "ohne Text nichts gemalt"); Assert.Single(Bilder(d));
            Type(w, "img-prompt", "Es ist Nacht"); Click(w, "img-go"); Until(() => Bilder(d).Count == 2, "geändert"); Pump();
            Assert.Equal(orig, Arg(a, "-r")); Assert.Equal(("384", "256"), (Arg(a, "-W"), Arg(a, "-H"))); Assert.Equal(bytes, File.ReadAllBytes(orig)); Assert.Equal(prompt, d.Text("prompt"));
            var p = Nachweis(Bilder(d)[1]); Assert.Equal(("Es ist Nacht", Path.GetFileName(orig)), (p.Prompt, p.BasedOn)); Click(w, "img-base-off"); Assert.Equal(prompt, Get<TextBox>(w, "img-prompt").Text);
            // gesperrte Inhalte bleiben auch beim Ändern gesperrt
            d.Edit("x", x => { x["base"] = orig; x["change"] = "porn"; }); Assert.Equal(0, Malen(w, d)); Assert.Equal("Solche Bilder malt Trendo nicht.", w.ProgramMessage(K));
            // ein Ausgangsbild, das nicht zu diesem Dokument gehört, wird nicht benutzt
            var fremd = Path.Combine(Path.GetTempPath(), "fremd-" + Guid.NewGuid().ToString("N") + ".png"); d.Edit("x", x => { x["base"] = fremd; x["prompt"] = "Ein Baum"; }); Malen(w, d); Assert.DoesNotContain("-r", a);
        }
        finally { w.Close(); }
        Assert.False(ImageAiKit.CanEdit(KiLibrary.Models.First(m => m.Id == "sdxl-turbo")));
    }

    [AvaloniaFact(DisplayName = "T-0829f Bilder: Löschen legt Bild und Nachweis in den Papierkorb; geht das nicht, bleibt alles da und Trendo sagt es")]
    public void Papierkorb()
    {
        var (w, _, d) = Offen();
        try
        {
            Malen(w, d); w.Show(K); Pump(); var b = Bilder(d); MainWindow.ImgRecycleOverride = _ => throw new IOException("Auf diesem Laufwerk gibt es keinen Papierkorb.");
            Click(w, "img-delete"); Assert.Equal(b, Bilder(d)); Assert.True(File.Exists(b[1])); Assert.Contains("Papierkorb", w.ProgramMessage(K));
            var weg = new List<string>(); MainWindow.ImgRecycleOverride = f => { weg.Add(f); File.Delete(f); }; Get<Button>(w, "img-thumb-0").Focus(); Press(w, PhysicalKey.Delete);
            Assert.Equal([b[1], b[1] + ".json"], weg); Assert.Equal([b[0]], Bilder(d)); Assert.Equal("Das Bild liegt im Papierkorb.", w.ProgramMessage(K));
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Bilder: fremde Pfade, fehlende, kaputte und riesige Bilder frieren nichts ein und werden benannt; der Pfad im Netz wird nie angefasst")]
    public void Kaputte_bilder()
    {
        var (w, _, d) = Offen();
        try
        {
            Malen(w, d); var b = Bilder(d); var dir = Path.GetDirectoryName(b[0])!; var kaputt = Path.Combine(dir, "kaputt.png"); File.WriteAllText(kaputt, "kein Bild");
            var riese = Path.Combine(dir, "riese.png"); var kopf = File.ReadAllBytes(b[1]).AsSpan(0, 33).ToArray(); kopf[16] = 0; kopf[17] = 0; kopf[18] = 0xFF; kopf[19] = 0xFF; kopf[20] = 0; kopf[21] = 0; kopf[22] = 0xFF; kopf[23] = 0xFF; File.WriteAllBytes(riese, kopf);
            d.Edit("x", x => { var l = (JsonArray)x["images"]!; l.Add(kaputt); l.Add(riese); l.Add(Path.Combine(dir, "weg.png")); l.Add(@"\\rechner\freigabe\bild.png"); l.Add(Path.Combine(Path.GetTempPath(), "woanders.png")); });
            w.Show(K); Pump(); Assert.Equal(4, Get<WrapPanel>(w, "img-gallery").Children.Count); Assert.Equal("⚠ 3 Bilder liegen nicht mehr im Bildordner dieses Dokuments.", Get<TextBlock>(w, "img-missing").Text);
            Click(w, "img-thumb-0"); Until(() => Get<TextBlock>(w, "img-big-text").Text == "Nicht lesbar", "riesiges Bild benannt"); Until(() => Get<TextBlock>(w, "img-thumb-bild-1-text").Text == "Nicht lesbar", "kaputtes Bild benannt"); Until(() => Get<Image>(w, "img-thumb-bild-2").Source is not null, "gutes Bild gezeigt");
            Click(w, "img-missing-drop"); Assert.Equal(4, Bilder(d).Count); Assert.Null(Find<TextBlock>(w, "img-missing"));
            Type(w, "img-prompt", new string('W', 1400)); Assert.Equal(1400, Get<TextBox>(w, "img-prompt").Text!.Length); Type(w, "img-prompt", "porn"); Until(() => Get<TextBlock>(w, "img-blocked").Text == "⚠ Solche Bilder malt Trendo nicht.", "Regel sofort sichtbar");
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Bilder: ein altes Dokument lädt unverändert – fester Startwert bleibt, die Galerie ist da, Ansehen ändert nichts")]
    public void Altes_dokument()
    {
        var (w, root, vorlage) = Offen();
        try
        {
            Malen(w, vorlage); var alt = new JsonObject { ["dir"] = vorlage.Text("dir"), ["prompt"] = "Alter Leuchtturm", ["style"] = "foto", ["format"] = "quadrat", ["count"] = "2", ["seed"] = "42", ["negative"] = "Menschen", ["images"] = vorlage.Data["images"]!.DeepClone() };
            var f = Path.Combine(root, "alt.tdoc"); var d0 = new ProgramDocument("STUDIO-IMAGEAI-01", "Alt", alt); d0.Save(f); var d = w.ProgramOpen(K, f); w.Show(K); Pump(); var stand = d.Data.ToJsonString();
            Assert.Equal(2, Get<WrapPanel>(w, "img-gallery").Children.Count); Assert.Equal("Alter Leuchtturm", Get<TextBox>(w, "img-prompt").Text); Assert.Equal(stand, d.Data.ToJsonString()); Assert.False(d.Dirty);
            var seeds = new List<int>(); MainWindow.ImageAiOverride = (_, s, p, _, _) => { seeds.Add(s); Png(p, s, 64, 64); return Task.FromResult(true); }; Malen(w, d); Malen(w, d); Assert.Equal(seeds[..2], seeds[2..]); Assert.Equal(ImageAiKit.Seed(42, 0), seeds[0]); // wie bisher: gleicher Startwert, gleiche Bilder
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Bilder: ohne eingerichtete Bild-KI steht da, was fehlt und was zu tun ist; der Knopf führt in die KI-Bibliothek")]
    public void Nicht_eingerichtet()
    {
        MainWindow.ImageAiOverride = null; var (w, _, d) = Offen("beispiel", false);
        try
        {
            var m = w.ImgAiMissing()!.Value; Assert.Equal(m.Long, Get<TextBlock>(w, "img-start-text").Text); Assert.Null(Find<Image>(w, "img-big")); if (Find<Border>(w, "splash") is { } start) { start.Transitions = null; start.IsVisible = false; } // Startbild der Hülle verdeckt sonst die Aufnahme
            Bild(w, "bilder-ohne-ki");
            Assert.Equal(0, Malen(w, d)); Assert.Equal(m.Long, w.ProgramMessage(K)); Assert.Empty(Bilder(d)); Click(w, "img-setup-now"); Assert.Equal("ki-bibliothek", w.CurrentView);
        }
        finally { Zu(w); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f Bilder: in jedem Stil und Design bedienbar – jedes Element hat einen Namen, Text mindestens 4,5 : 1 (Bilder zum Ansehen)")]
    [InlineData("style-trendo", "theme-dunkel")] [InlineData("style-trendo", "theme-hell")] [InlineData("style-windows", "theme-hell")] [InlineData("style-mac", "theme-hell")] [InlineData("style-linux", "theme-dunkel")]
    public void Stile(string stil, string design)
    {
        var (w0, _, _) = Ui.Open(); var w = w0; MainWindow.ImageAiOverride = (_, seed, png, b, h) => { Png(png, seed, b, h); return Task.FromResult(true); };
        try
        {
            w = Look(Look(w0, stil), design); w.Width = 1600; w.Height = 1000; var n = stil[6..] + "-" + design[6..]; w.ProgramBand = false;
            w.ProgramNew(K, "leer"); w.Show(K); Get<Button>(w, "img-go"); if (Find<Border>(w, "splash") is { } start) { start.Transitions = null; start.IsVisible = false; } // Startbild der Hülle verdeckt sonst die Aufnahme
            Bild(w, "bilder-leer-" + n); Barrierefrei(w, "img-workspace", "leer");
            w.ProgramNew(K, "beispiel"); var d = w.ProgramActive(K)!; d.Set("count", "4", "Anzahl"); w.Show(K); Malen(w, d); Malen(w, d); Until(() => Get<Image>(w, "img-big").Source is not null && Get<Image>(w, "img-thumb-bild-7").Source is not null, "Bilder gelesen");
            Get<Expander>(w, "img-advanced").IsExpanded = true; Pump(); Bild(w, "bilder-voll-" + n); Barrierefrei(w, "img-workspace", "voll"); Get<Expander>(w, "img-advanced").IsExpanded = false;
            Click(w, "img-continue"); Bild(w, "bilder-weiter-" + n); w.Width = 1180; w.Height = 760; w.Show(K); Pump(); Bild(w, "bilder-klein-" + n); Barrierefrei(w, "img-workspace", "klein"); Get<ScrollViewer>(w, "img-scroll").Width = 700; Pump(); Assert.Single(Get<Grid>(w, "img-workspace").ColumnDefinitions); Bild(w, "bilder-schmal-" + n); Barrierefrei(w, "img-workspace", "schmal");
        }
        finally { MainWindow.ImageAiOverride = null; try { w = Look(Look(w, "style-trendo"), "theme-dunkel"); } catch (InvalidOperationException) { } w.Close(); }
    }
}
