using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using SkiaSharp;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Business.Produktfoto;
using Trendo.Core.Business.Social;
using Trendo.Core.Business.Termine;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0820c „Kunden &amp; Reichweite“: drei Studios vom Klick bis zur echten Datei – Social Media planen (Kalender, Zähler, Zuschnitt, Kopieren, ICS/CSV),
/// Produktfotos für Shops (Stapel, Freistellen, Vorgabe, Prüfung, Export, KI-Freisteller nachgebildet), Terminbuchung (freie Zeiten, eigener Kalender, Bestätigen,
/// E-Mail-Entwurf, Buchungsseite, Testserver nur 127.0.0.1, ICS ein). KI-Fachaktionen mit ersetzter KI; Echtlauf mit lokaler KI nur mit TRENDO_T0820C_ECHT=&lt;Belegordner&gt;.</summary>
[Collection("Claude")]
public class T0820cKunden_Ui
{
    static readonly DateTime Jetzt = new(2027, 3, 1, 8, 0, 0); // Montag

    sealed class FixedKi(Func<string, string> reply) : IKiBackend
    {
        public string Name => "Ersatz-KI"; public string BaseUrl => "http://127.0.0.1:9";
        public readonly List<string> Systems = [];
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["ersatz"]);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) { Systems.Add(messages[0].Content); return Task.FromResult(reply(messages[^1].Content)); }
    }

    static string Plan(string action, JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = action, ["args"] = args }) }.ToJsonString();
    static async Task Until(Func<bool> ok, int ms = 15000, string? what = null) { for (var i = 0; i < ms / 20 && !ok(); i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok(), what ?? "Bedingung nicht erreicht"); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); Assert.True(b.IsEffectivelyEnabled, name + " ist gesperrt"); RealClick(w, b); Settle(); }
    static void Type(MainWindow w, string name, string text) { var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle(); t.Text = text; Settle(); w.Find<Button>("prog-undo").Focus(); Settle(); }
    static string Hash(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))).ToLowerInvariant();
    static string Exported(MainWindow w, string key, string export)
    {
        Tap(w, "prog-export-" + export);
        // T-0820k (K6): Fotos werden im Hintergrund exportiert – warten, bis „Wird exportiert …“ durch das Ergebnis ersetzt ist (höchstens 60 s)
        for (var i = 0; i < 3000 && w.ProgramMessage(key).StartsWith("Wird exportiert", StringComparison.Ordinal); i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
        var msg = w.ProgramMessage(key);
        Assert.StartsWith("Exportiert: ", msg);
        var f = msg["Exportiert: ".Length..].Trim();
        Assert.True(File.Exists(f), f);
        return f;
    }

    static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000, bool real = false)
    {
        var audits = w.Core.Audit.ReadAll().Count;
        bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key));
        w.Find<TextBox>("auftrag-prompt").Text = prompt;
        Tap(w, "auftrag-pruefen");
        bool Planned() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.plan" or "assist.hinweis" or "assist.rechte" && a.Detail.StartsWith(key));
        bool Done() => NoPlan() || Planned() && w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen" or "fragen";
        for (var i = 0; i < ms / 20 && !Done(); i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.True(Done(), $"nach {ms / 1000} s noch Phase „{w.AssistLast?.Phase}“ – {w.AssistLast?.Message} | {string.Join(" | ", w.AssistLog)}");
        if (real && NoPlan()) return "ohne-plan"; // Echtlauf: unlesbare KI-Antwort wird protokolliert, der Lauf geht weiter
        Assert.False(NoPlan(), $"kein Plan aus der KI-Antwort: {w.AssistLastKiAnswer}");
        return w.AssistLast!.Value.Phase;
    }

    /// <summary>Testfoto: heller, fast einfarbiger Hintergrund mit leichtem Verlauf, rote „Tasse“ (Körper und Henkel) – so wie vor einer Hohlkehle fotografiert.</summary>
    static string Foto(string dir, string name, int w = 1200, int h = 800)
    {
        Directory.CreateDirectory(dir);
        using var bmp = new SKBitmap(w, h);
        using (var c = new SKCanvas(bmp))
        {
            using var bg = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, h), [new SKColor(238, 238, 234), new SKColor(226, 226, 222)], SKShaderTileMode.Clamp) };
            c.DrawRect(0, 0, w, h, bg);
            using var red = new SKPaint { Color = new SKColor(196, 32, 44), IsAntialias = true };
            c.DrawRoundRect(new SKRect(w * 0.38f, h * 0.30f, w * 0.58f, h * 0.75f), 18, 18, red);
            using var handle = new SKPaint { Color = new SKColor(196, 32, 44), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = h * 0.04f };
            c.DrawOval(new SKRect(w * 0.55f, h * 0.40f, w * 0.66f, h * 0.62f), handle);
        }
        var f = Path.Combine(dir, name);
        using var img = SKImage.FromBitmap(bmp); using var data = img.Encode(name.EndsWith(".png") ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg, 92);
        File.WriteAllBytes(f, data.ToArray());
        return f;
    }

    // ======================= Social Media planen =======================

    [AvaloniaFact(DisplayName = "T-0820c STUDIO-SOCIAL-01 Social (UI): erster Beitrag → Text, Kanäle, Termin → Zähler → planen (Erinnerung im Kalender) → Bild wählen und zuschneiden → kopieren → ICS und CSV als echte Dateien → erledigt")]
    public async Task Social_click_to_files()
    {
        var (w, _, root) = Ui.Open();
        MainWindow.SocialNowOverride = () => Jetzt;
        try
        {
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            w.Show(MainWindow.SocialKey); Settle(); Tap(w, "prog-tpl-leer");
            var d = w.ProgramActive(MainWindow.SocialKey)!;
            Tap(w, "prog-first-step");
            const string text = "Unsere Frühlingskarte ist da – mit Bärlauchsuppe und Rhabarberkuchen. #frühling #café";
            Type(w, "soc-f-titel", "Frühlingskarte"); Type(w, "soc-f-text", text);
            var x = w.Find<CheckBox>("soc-ch-x"); x.IsChecked = true; Settle();
            Type(w, "soc-f-zeit", "04.03.2027 10:30");
            var b = MainWindow.SocialSelected(w.ProgramActive(MainWindow.SocialKey)!)!;
            Assert.Equal(("Frühlingskarte", text, "2027-03-04T10:30", "entwurf"), (b.Titel, b.Text, b.Zeit, b.Status));
            Assert.Equal(["instagram", "x"], b.Kanaele);
            Assert.StartsWith("X: 85 / 280 Zeichen", w.Find<TextBlock>("soc-count-x").Text);
            // Zähler beim Tippen: 300 Zeichen sind für X zu viel, „Planen“ lehnt mit Satz ab
            var tb = w.Find<TextBox>("soc-f-text"); tb.Text = new string('a', 300); Settle();
            Assert.StartsWith("X: 300 / 280", w.Find<TextBlock>("soc-count-x").Text);
            tb.Text = text; Settle();
            // Planen → Erinnerung im eigenen Kalender
            Tap(w, "soc-next-btn");
            b = MainWindow.SocialSelected(w.ProgramActive(MainWindow.SocialKey)!)!;
            Assert.Equal("geplant", b.Status);
            var ev = w.Cal.Get(b.KalenderUid); Assert.NotNull(ev);
            Assert.Equal((new DateTime(2027, 3, 4, 10, 30, 0), 30), (ev!.Start, ev.RemindMin));
            Assert.Contains("Trendo veröffentlicht nichts", ev.Notes);
            // Woche zeigt den Beitrag am Donnerstag
            Assert.Contains(w.GetLogicalDescendants().OfType<Control>(), c => c.Name == "soc-day-3-0");
            // Bild wählen (Umlaut im Namen), auf das Kanalformat zuschneiden – Original bleibt
            var png = Foto(Path.Combine(root, "Bilder Ä"), "Frühling groß.png", 3000, 2000); var before = Hash(png);
            w.PickOverride = _ => Task.FromResult<string[]?>([png]);
            Tap(w, "soc-img-pick");
            await Until(() => MainWindow.SocialSelected(w.ProgramActive(MainWindow.SocialKey)!)!.Bild == png);
            Settle(); Tap(w, "soc-img-crop");
            b = MainWindow.SocialSelected(w.ProgramActive(MainWindow.SocialKey)!)!;
            Assert.NotEqual(png, b.Bild); Assert.True(File.Exists(b.Bild), b.Bild);
            using (var cropped = SKBitmap.Decode(b.Bild)) Assert.Equal((1080, 1080), (cropped.Width, cropped.Height));
            Assert.Equal(before, Hash(png));
            // Kopieren und Bild öffnen (veröffentlicht nichts)
            Tap(w, "soc-copy-btn");
            Assert.Equal(text, w.SocialLastCopy); Assert.Equal(b.Bild, w.SocialLastOpened);
            Assert.Contains("Trendo veröffentlicht nichts", w.ProgramMessage(MainWindow.SocialKey));
            // Ausgaben
            var ics = Exported(w, MainWindow.SocialKey, "ics");
            var evs = Ics.Import(File.ReadAllText(ics)); Assert.Equal(new DateTime(2027, 3, 4, 10, 30, 0), evs.Single().Start);
            Assert.Contains("TRIGGER:-PT30M", File.ReadAllText(ics));
            var csv = Exported(w, MainWindow.SocialKey, "csv");
            Assert.Equal(0xEF, File.ReadAllBytes(csv)[0]); // UTF-8 mit BOM für Tabellenprogramme
            var back = new SocialDaten(); var (n, skip) = SocialPlan.CsvImport(back, File.ReadAllText(csv));
            Assert.Equal((1, 0), (n, skip.Count)); Assert.Equal(text, back.Beitraege[0].Text);
            // Monat, dann erledigt: Erinnerung verschwindet aus dem Kalender
            Tap(w, "soc-view-month"); Assert.Equal("monat", MainWindow.SocialOf(w.ProgramActive(MainWindow.SocialKey)!).Ansicht);
            Tap(w, "soc-next-btn");
            b = MainWindow.SocialSelected(w.ProgramActive(MainWindow.SocialKey)!)!;
            Assert.Equal("erledigt", b.Status); Assert.Null(w.Cal.Get(b.KalenderUid));
            // Rückgängig nimmt „erledigt“ zurück
            Tap(w, "prog-undo"); Assert.Equal("geplant", MainWindow.SocialSelected(w.ProgramActive(MainWindow.SocialKey)!)!.Status);
        }
        finally { MainWindow.SocialNowOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820c STUDIO-SOCIAL-01 Social (UI): CSV aus einer Tabelle einlesen (Knopf), unbekannter Kanal wird mit Zeile genannt; Planen ohne Text lehnt mit Satz ab")]
    public async Task Social_csv_import()
    {
        var (w, _, root) = Ui.Open();
        MainWindow.SocialNowOverride = () => Jetzt;
        try
        {
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            w.Show(MainWindow.SocialKey); Settle(); Tap(w, "prog-tpl-leer");
            Directory.CreateDirectory(root);
            var csv = Path.Combine(root, "Plan März.csv");
            File.WriteAllText(csv, "Datum;Uhrzeit;Kanäle;Status;Titel;Text\r\n05.03.2027;09:00;Instagram, LinkedIn;Entwurf;Team;\"Heute stellen wir Jörg vor; er backt.\"\r\n06.03.2027;;myspace;;Alt;x\r\n", new UTF8Encoding(true));
            w.PickOverride = _ => Task.FromResult<string[]?>([csv]);
            Tap(w, "prog-cmd-soc-csv-in");
            await Until(() => MainWindow.SocialOf(w.ProgramActive(MainWindow.SocialKey)!).Beitraege.Count == 1);
            Assert.Contains("Zeile 3: unbekannter Kanal „myspace“", w.ProgramMessage(MainWindow.SocialKey));
            var d = w.ProgramActive(MainWindow.SocialKey)!;
            var b = MainWindow.SocialOf(d).Beitraege.Single();
            Assert.Equal(("Heute stellen wir Jörg vor; er backt.", "2027-03-05T09:00", "entwurf"), (b.Text, b.Zeit, b.Status));
            // leerer neuer Beitrag mit Termin: „Planen“ geht nicht
            w.SocialAdd(d, new DateOnly(2027, 3, 8)); w.Show(MainWindow.SocialKey); Settle();
            Tap(w, "soc-next-btn");
            Assert.Contains("geht noch nicht", w.ProgramMessage(MainWindow.SocialKey));
            Assert.Equal("entwurf", MainWindow.SocialSelected(w.ProgramActive(MainWindow.SocialKey)!)!.Status);
        }
        finally { MainWindow.SocialNowOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820c STUDIO-SOCIAL-01 Social KI: „beitrag.entwerfen“ – Vorschau ändert nichts, „Ja, behalten“ legt einen Entwurf an (EIN Rückgängig-Schritt); zu langer Text wird abgelehnt, nicht gekürzt (KI ersetzt)")]
    public async Task Social_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; MainWindow.SocialNowOverride = () => Jetzt;
        var reply = ""; var ki = new FixedKi(_ => reply);
        try
        {
            w.KiBackendsOverride = () => [ki];
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            w.Show(MainWindow.SocialKey); Settle(); Tap(w, "prog-tpl-beispiel");
            var d = w.ProgramActive(MainWindow.SocialKey)!; var before = d.Data.ToJsonString(); var history = d.History.Count;
            reply = Plan("beitrag.entwerfen", new JsonObject { ["titel"] = "Lang", ["text"] = new string('x', 290), ["kanaele"] = "x" });
            Assert.Equal("fehler", await Ask(w, MainWindow.SocialKey, "Schreib einen Beitrag für X über unser Frühstück."));
            Assert.Equal(before, d.Data.ToJsonString());
            reply = Plan("dokument.setzen", new JsonObject { ["pfad"] = "beitraege", ["wert"] = new JsonArray() });
            Assert.Equal("fehler", await Ask(w, MainWindow.SocialKey, "Lösche alle Beiträge."));
            Assert.Equal(before, d.Data.ToJsonString());
            reply = Plan("beitrag.entwerfen", new JsonObject { ["titel"] = "Frühstück am Sonntag", ["text"] = "Sonntags gibt es bei uns Frühstück bis 14 Uhr – mit frischen Brötchen.", ["kanaele"] = "instagram, facebook", ["hashtags"] = "#frühstück #sonntag", ["zeit"] = "07.03.2027 09:00" });
            Assert.Equal("vorschau", await Ask(w, MainWindow.SocialKey, "Schreib einen Beitrag für Instagram und Facebook über unser Sonntagsfrühstück, Sonntag 9 Uhr."));
            Assert.Contains("beitrag.entwerfen", ki.Systems[^1]); Assert.Contains("veröffentlichst nie", ki.Systems[^1]);
            Assert.Equal(before, d.Data.ToJsonString());
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var b = MainWindow.SocialOf(d).Beitraege.Single(x => x.Herkunft == "ki");
            Assert.Equal(("entwurf", "2027-03-07T09:00"), (b.Status, b.Zeit)); Assert.EndsWith("#frühstück #sonntag", b.Text);
            Assert.Equal(history + 1, d.History.Count);
            Tap(w, "assist-undo");
            Assert.Equal(before, w.ProgramActive(MainWindow.SocialKey)!.Data.ToJsonString());
        }
        finally { MainWindow.AssistStepDelayMs = 140; MainWindow.SocialNowOverride = null; w.KiBackendsOverride = null; w.Close(); }
    }

    // ======================= Produktfotos für Shops =======================

    [AvaloniaFact(DisplayName = "T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos (UI): Fotos hinzufügen (Umlaut-Pfad) → Amazon → „Alle verarbeiten“ → Datei 2000 × 2000, Rand reinweiß, Prüfung bestanden → Etsy → PNG und JPG exportiert; Original unverändert")]
    public async Task Photo_click_to_files()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            var dir = Path.Combine(root, "Fotos Größe Ü");
            var a = Foto(dir, "Tasse rot.jpg"); var b = Foto(dir, "Tasse quer.png", 1600, 900); var hashA = Hash(a);
            w.Show(MainWindow.PhotoKey); Settle(); Tap(w, "prog-tpl-leer");
            w.PickOverride = _ => Task.FromResult<string[]?>([a, b]);
            Tap(w, "prog-first-step");
            await Until(() => MainWindow.PhotoOf(w.ProgramActive(MainWindow.PhotoKey)!).Bilder.Count == 2);
            Settle();
            Tap(w, "prog-cmd-pf-all");
            Assert.NotNull(w.PhotoRun);
            await Until(() => MainWindow.PhotoOf(w.ProgramActive(MainWindow.PhotoKey)!).Bilder.All(p => p.Status != "offen"), 60000, "Verarbeitung endet nicht");
            var s = MainWindow.PhotoOf(w.ProgramActive(MainWindow.PhotoKey)!);
            Assert.All(s.Bilder, p => Assert.True(p.Status == "fertig", p.Name + ": " + p.Meldung));
            foreach (var p in s.Bilder)
            {
                Assert.True(File.Exists(p.Ergebnis), p.Ergebnis); Assert.EndsWith("-amazon.jpg", p.Ergebnis);
                var img = ProduktfotoSkia.Laden(p.Ergebnis, int.MaxValue);
                Assert.Equal((2000, 2000), (img.W, img.H));
                Assert.Equal((255, 255, 255, 255), img.At(0, 0)); Assert.Equal((255, 255, 255, 255), img.At(1999, 1999));
                Assert.DoesNotContain(Produktfoto.Pruefen(img, Produktfoto.VorgabeOf("amazon"), new FileInfo(p.Ergebnis).Length), f => f.Fehler);
            }
            Assert.Equal(hashA, Hash(a));
            await Until(() => w.ProgramMessage(MainWindow.PhotoKey).StartsWith("Fertig: 2 von 2"));
            // Shop wechseln: Etsy
            w.Show(MainWindow.PhotoKey); Settle();
            var combo = w.Find<ComboBox>("pf-f-vorgabe"); combo.SelectedIndex = Produktfoto.Vorgaben.ToList().FindIndex(v => v.Id == "etsy"); Settle();
            Assert.Equal("etsy", MainWindow.PhotoOf(w.ProgramActive(MainWindow.PhotoKey)!).Einstellung.Vorgabe);
            var png = Exported(w, MainWindow.PhotoKey, "png");
            using (var pi = SKBitmap.Decode(png)) Assert.Equal((2000, 2000), (pi.Width, pi.Height));
            Assert.Equal(0x89, File.ReadAllBytes(png)[0]);
            var jpg = Exported(w, MainWindow.PhotoKey, "jpg");
            Assert.Equal((0xFF, 0xD8), (File.ReadAllBytes(jpg)[0], File.ReadAllBytes(jpg)[1]));
            // Kein Motiv (leeres Foto): Fehler steht am Foto, Stapel läuft weiter
            var leer = Path.Combine(dir, "leer.png"); using (var e = new SKBitmap(400, 300)) { e.Erase(new SKColor(240, 240, 240)); using var im = SKImage.FromBitmap(e); File.WriteAllBytes(leer, im.Encode(SKEncodedImageFormat.Png, 100).ToArray()); }
            w.PhotoAdd(w.ProgramActive(MainWindow.PhotoKey)!, [leer]); w.Show(MainWindow.PhotoKey); Settle();
            Tap(w, "pf-one-btn");
            await Until(() => MainWindow.PhotoOf(w.ProgramActive(MainWindow.PhotoKey)!).Bilder.Single(p => p.Name == "leer").Status == "fehler", 30000);
            Assert.Contains("kein Motiv", MainWindow.PhotoOf(w.ProgramActive(MainWindow.PhotoKey)!).Bilder.Single(p => p.Name == "leer").Meldung);
        }
        finally { w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos (UI): KI-Freisteller (nachgebildet) – Maske der KI wird genutzt; steigt die KI aus, steht der Grund am Foto")]
    public async Task Photo_ki_freisteller()
    {
        var (w, _, root) = Ui.Open();
        var calls = new List<IReadOnlyList<string>>(); var fail = false;
        MainWindow.PhotoKiOverride = args =>
        {
            calls.Add(args);
            if (fail) return new Cli.Result(1, "", "Traceback …\nRuntimeError: Modell fehlt");
            using var src = SKBitmap.Decode(args[2]);
            using var m = new SKBitmap(new SKImageInfo(src.Width, src.Height, SKColorType.Gray8, SKAlphaType.Opaque));
            using (var c = new SKCanvas(m)) { c.Clear(SKColors.Black); using var p = new SKPaint { Color = SKColors.White }; c.DrawRect(src.Width * 0.38f, src.Height * 0.30f, src.Width * 0.2f, src.Height * 0.45f, p); }
            using (var im = SKImage.FromBitmap(m)) File.WriteAllBytes(args[3], im.Encode(SKEncodedImageFormat.Png, 100).ToArray());
            return new Cli.Result(0, $"{{\"breite\":{src.Width},\"hoehe\":{src.Height},\"ms\":5}}\n", "");
        };
        try
        {
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            var a = Foto(Path.Combine(root, "ki"), "Becher.jpg");
            w.Show(MainWindow.PhotoKey); Settle(); Tap(w, "prog-tpl-leer");
            var d = w.ProgramActive(MainWindow.PhotoKey)!;
            w.PhotoAdd(d, [a]); w.Show(MainWindow.PhotoKey); Settle();
            var combo = w.Find<ComboBox>("pf-f-methode"); combo.SelectedIndex = 1; Settle();
            Assert.Equal("ki-schnell", MainWindow.PhotoOf(w.ProgramActive(MainWindow.PhotoKey)!).Einstellung.Methode);
            Tap(w, "pf-one-btn");
            await Until(() => MainWindow.PhotoOf(w.ProgramActive(MainWindow.PhotoKey)!).Bilder[0].Status != "offen", 30000);
            var p = MainWindow.PhotoOf(w.ProgramActive(MainWindow.PhotoKey)!).Bilder[0];
            Assert.True(p.Status == "fertig", p.Meldung);
            Assert.Equal(("u2netp.onnx", "u2net"), (Path.GetFileName(calls.Single()[0]), calls.Single()[1]));
            await Until(() => w.ProgramMessage(MainWindow.PhotoKey).StartsWith("Fertig"));
            fail = true; w.Show(MainWindow.PhotoKey); Settle();
            Tap(w, "pf-one-btn");
            await Until(() => MainWindow.PhotoOf(w.ProgramActive(MainWindow.PhotoKey)!).Bilder[0].Status == "fehler", 30000);
            Assert.Contains("RuntimeError: Modell fehlt", MainWindow.PhotoOf(w.ProgramActive(MainWindow.PhotoKey)!).Bilder[0].Meldung);
        }
        finally { MainWindow.PhotoKiOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820c STUDIO-PRODUCTPHOTO-01 Produktfotos KI: „bildtext.schreiben“ – Bildbeschreibung und Dateiname nach „Ja, behalten“, zu langer Text abgelehnt (KI ersetzt)")]
    public async Task Photo_ki_text()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var reply = ""; var ki = new FixedKi(_ => reply);
        try
        {
            w.KiBackendsOverride = () => [ki];
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            w.Show(MainWindow.PhotoKey); Settle(); Tap(w, "prog-tpl-leer");
            var d = w.ProgramActive(MainWindow.PhotoKey)!;
            w.PhotoAdd(d, [Foto(Path.Combine(root, "t"), "IMG_0042.jpg")]); w.Show(MainWindow.PhotoKey); Settle();
            var before = d.Data.ToJsonString();
            reply = Plan("bildtext.schreiben", new JsonObject { ["bildtext"] = new string('a', 300) });
            Assert.Contains(await Ask(w, MainWindow.PhotoKey, "Schreib einen Bildtext für das Foto."), new[] { "fehler", "fragen" });
            Assert.Equal(before, d.Data.ToJsonString());
            reply = Plan("bildtext.schreiben", new JsonObject { ["bildtext"] = "Rote Keramiktasse mit Henkel vor hellem Hintergrund", ["datei"] = "Rote Keramiktasse groß" });
            Assert.Equal("vorschau", await Ask(w, MainWindow.PhotoKey, "Schreib einen Bildtext und Dateinamen für das gewählte Foto: rote Tasse."));
            Assert.Contains("bildtext.schreiben", ki.Systems[^1]);
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var p = MainWindow.PhotoOf(d).Bilder.Single();
            Assert.Equal(("Rote Keramiktasse mit Henkel vor hellem Hintergrund", "rote-keramiktasse-gross"), (p.AltText, p.DateiName));
            w.Show(MainWindow.PhotoKey); Settle();
            Assert.Equal("Rote Keramiktasse mit Henkel vor hellem Hintergrund", w.Find<TextBox>("pf-f-alt").Text);
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); }
    }

    // ======================= Terminbuchung =======================

    [AvaloniaFact(DisplayName = "T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): eigener Kalender belegt Zeiten → freie Zeit anklicken → Buchung eintragen → bestätigen (Kalender) → E-Mail-Entwurf → Buchungsseite und ICS als Dateien → Testserver nur 127.0.0.1 → Anfrage per ICS zurück")]
    public async Task Booking_click_to_files()
    {
        var (w, _, root) = Ui.Open();
        MainWindow.BookingNowOverride = () => Jetzt;
        try
        {
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            w.Cal.Add(new CalEvent("zahnarzt-1", new DateTime(2027, 3, 2, 13, 0, 0), new DateTime(2027, 3, 2, 14, 0, 0), "Zahnarzt"));
            w.Show(MainWindow.BookingKey); Settle(); Tap(w, "prog-tpl-beispiel");
            string[] Slots(int day) => [.. w.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith($"bk-slot-{day}-") == true).Select(b => (string)b.Content!)];
            Assert.Empty(Slots(0)); // Montag: 12 Stunden Vorlauf
            var di = Slots(1);
            Assert.Equal("09:00", di[0]); Assert.DoesNotContain("13:00", di); Assert.DoesNotContain("13:30", di); Assert.Contains("14:00", di);
            Assert.Contains(w.GetLogicalDescendants().OfType<TextBlock>(), t => t.Name?.StartsWith("bk-busy-1-") == true && t.Text!.Contains("Zahnarzt"));
            // freie Zeit anklicken und eintragen
            Tap(w, "bk-slot-1-0");
            Type(w, "bk-new-name", "Erika Muster"); Type(w, "bk-new-mail", "erika@example.org");
            Tap(w, "bk-new-save");
            var d = w.ProgramActive(MainWindow.BookingKey)!;
            var bu = MainWindow.BookingOf(d).Buchungen.Single();
            Assert.Equal(("Erika Muster", "2027-03-02T09:00", "angefragt"), (bu.Name, bu.Start, bu.Status));
            Assert.DoesNotContain("09:00", Slots(1)); Assert.DoesNotContain("09:30", Slots(1)); // Dauer 30 + Puffer 10
            Tap(w, "bk-row-0"); Tap(w, "bk-sel-confirm");
            bu = MainWindow.BookingOf(w.ProgramActive(MainWindow.BookingKey)!).Buchungen.Single();
            Assert.Equal("bestaetigt", bu.Status);
            var ev = w.Cal.Get(bu.KalenderUid); Assert.NotNull(ev); Assert.Equal(new DateTime(2027, 3, 2, 9, 0, 0), ev!.Start);
            Assert.DoesNotContain("09:00", Slots(1)); // eigener Eintrag zählt nicht doppelt, Buchung bleibt belegt
            // Antwort als Entwurf (nichts verschickt)
            Tap(w, "bk-sel-mail");
            Assert.True(File.Exists(w.BookingLastDraft)); var eml = MailCenter.ParseEml(File.ReadAllText(w.BookingLastDraft));
            Assert.Equal("erika@example.org", eml.To); Assert.StartsWith("Terminbestätigung: Erstgespräch am 02.03.2027", eml.Subject); Assert.Contains("09:00", eml.Body);
            // Buchungsseite und ICS
            var html = Exported(w, MainWindow.BookingKey, "html");
            var data = BuchungsSeite.DatenAus(File.ReadAllText(html));
            var zeiten = data["typen"]![0]!["zeiten"]!.AsArray().Select(z => z!.GetValue<string>()).ToList();
            Assert.DoesNotContain("2027-03-02T09:00", zeiten); Assert.DoesNotContain("2027-03-02T13:30", zeiten); Assert.Contains("2027-03-02T14:00", zeiten);
            Assert.Equal("Praxis Muster", data["anbieter"]!.GetValue<string>());
            var ics = Exported(w, MainWindow.BookingKey, "ics");
            Assert.Equal(new DateTime(2027, 3, 2, 9, 0, 0), Ics.Import(File.ReadAllText(ics)).Single().Start);
            // Testserver nur auf diesem PC
            Tap(w, "bk-server-btn");
            var addr = w.BookingServerAddress; Assert.StartsWith("http://127.0.0.1:", addr);
            using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) })
            {
                var page = await http.GetStringAsync(addr);
                Assert.Contains("Termin buchen – Praxis Muster", page);
            }
            Assert.Contains("nur auf diesem PC", w.ProgramMessage(MainWindow.BookingKey));
            Tap(w, "bk-server-btn"); Assert.Equal("", w.BookingServerAddress);
            // Anfrage, wie die Seite sie als Datei erzeugt, wieder einlesen
            var anfrage = Path.Combine(root, "Anfragen Ü", "terminanfrage.ics"); Directory.CreateDirectory(Path.GetDirectoryName(anfrage)!);
            File.WriteAllText(anfrage, "BEGIN:VCALENDAR\r\nVERSION:2.0\r\nPRODID:-//Terminanfrage//DE\r\nMETHOD:REQUEST\r\nBEGIN:VEVENT\r\nUID:anfrage-9\r\nDTSTAMP:20270301T070000Z\r\nDTSTART:20270303T100000\r\nDTEND:20270303T110000\r\n" +
                "SUMMARY:Terminanfrage: Behandlung – Max Muster\r\nDESCRIPTION:Name: Max Muster\\nE-Mail: max@example.org\\nTelefon: \\nTyp: t2\r\nEND:VEVENT\r\nEND:VCALENDAR\r\n");
            w.PickOverride = _ => Task.FromResult<string[]?>([anfrage]);
            Tap(w, "prog-cmd-bk-ics-in");
            await Until(() => MainWindow.BookingOf(w.ProgramActive(MainWindow.BookingKey)!).Buchungen.Count == 2);
            var neu = MainWindow.BookingOf(w.ProgramActive(MainWindow.BookingKey)!).Buchungen.Single(x => x.Herkunft == "ics");
            Assert.Equal(("Max Muster", "t2", "angefragt", 60), (neu.Name, neu.Typ, neu.Status, neu.Dauer));
            Assert.Contains("1 Anfragen", w.ProgramMessage(MainWindow.BookingKey));
        }
        finally { MainWindow.BookingNowOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): Testserver endet mit dem Fenster")]
    public async Task Booking_server_stops_with_window()
    {
        var (w, _, _) = Ui.Open();
        MainWindow.BookingNowOverride = () => Jetzt;
        string addr;
        try
        {
            w.Show(MainWindow.BookingKey); Settle(); Tap(w, "prog-tpl-beispiel");
            Tap(w, "bk-server-btn"); addr = w.BookingServerAddress; Assert.StartsWith("http://127.0.0.1:", addr);
        }
        finally { MainWindow.BookingNowOverride = null; w.Close(); }
        Settle();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        await Assert.ThrowsAnyAsync<HttpRequestException>(() => http.GetStringAsync(addr));
    }

    [AvaloniaFact(DisplayName = "T-0820c STUDIO-BOOKING-01 Terminbuchung (UI): Sonntagabend ist die Woche voll vorbei – Hinweis nennt die nächste freie Zeit, Knopf springt in die Woche mit freien Zeiten")]
    public void Booking_next_free_hint()
    {
        var (w, _, _) = Ui.Open();
        MainWindow.BookingNowOverride = () => new DateTime(2026, 12, 6, 20, 0, 0); // Sonntag
        try
        {
            w.Show(MainWindow.BookingKey); Settle(); Tap(w, "prog-tpl-beispiel");
            Assert.StartsWith("Woche 49 ", w.Find<TextBlock>("bk-range").Text);
            Assert.Null(w.TryFind<Button>("bk-slot-0-0"));
            Assert.Contains("Nächste freie Zeit: ", w.Find<TextBlock>("bk-next-free-text").Text);
            Tap(w, "bk-next-free-go");
            Assert.StartsWith("Woche 50 ", w.Find<TextBlock>("bk-range").Text);
            Assert.NotNull(w.TryFind<Button>("bk-slot-0-0") ?? w.TryFind<Button>("bk-slot-1-0"));
            Assert.Null(w.TryFind<WrapPanel>("bk-next-free"));
        }
        finally { MainWindow.BookingNowOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820c STUDIO-BOOKING-01 Terminbuchung KI: „termintyp.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ legt den Typ an; Buchungen anlegen darf die KI nicht (KI ersetzt)")]
    public async Task Booking_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; MainWindow.BookingNowOverride = () => Jetzt;
        var reply = ""; var ki = new FixedKi(_ => reply);
        try
        {
            w.KiBackendsOverride = () => [ki];
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            w.Show(MainWindow.BookingKey); Settle(); Tap(w, "prog-tpl-beispiel");
            var d = w.ProgramActive(MainWindow.BookingKey)!; var before = d.Data.ToJsonString();
            reply = Plan("dokument.setzen", new JsonObject { ["pfad"] = "buchungen", ["wert"] = new JsonArray(new JsonObject { ["name"] = "X" }) });
            Assert.Equal("fehler", await Ask(w, MainWindow.BookingKey, "Trag eine Buchung für Herrn X ein."));
            Assert.Equal(before, d.Data.ToJsonString());
            reply = Plan("termintyp.anlegen", new JsonObject { ["name"] = "Kurzberatung am Telefon", ["dauer"] = "20 Minuten", ["puffer_nach"] = "5", ["ort"] = "Telefon", ["beschreibung"] = "Kurze Fragen klären." });
            Assert.Equal("vorschau", await Ask(w, MainWindow.BookingKey, "Leg einen Termintyp Kurzberatung am Telefon an, 20 Minuten, 5 Minuten Puffer."));
            Assert.Contains("termintyp.anlegen", ki.Systems[^1]);
            Assert.Equal(before, d.Data.ToJsonString());
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var t = MainWindow.BookingOf(d).Typen.Single(x => x.Name == "Kurzberatung am Telefon");
            Assert.Equal((20, 0, 5, "Telefon", 15), (t.Dauer, t.PufferVor, t.PufferNach, t.Ort, t.Raster));
            Tap(w, "assist-undo");
            Assert.Equal(before, w.ProgramActive(MainWindow.BookingKey)!.Data.ToJsonString());
        }
        finally { MainWindow.AssistStepDelayMs = 140; MainWindow.BookingNowOverride = null; w.KiBackendsOverride = null; w.Close(); }
    }

    // ======================= gemeinsam =======================

    [AvaloniaFact(DisplayName = "T-0820c (STUDIO-SOCIAL-01, STUDIO-PRODUCTPHOTO-01, STUDIO-BOOKING-01) Stufe Einfach: je Studio genau eine goldene Hauptaktion, Kernbedienung sichtbar")]
    public void Simple_level_one_gold()
    {
        var (w, _, _) = Ui.Open();
        MainWindow.SocialNowOverride = () => Jetzt; MainWindow.BookingNowOverride = () => Jetzt;
        try
        {
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Einfach);
            foreach (var (key, tpl, must) in new[] { (MainWindow.SocialKey, "prog-tpl-beispiel", "soc-copy-btn"), (MainWindow.PhotoKey, "prog-tpl-leer", "prog-first-step"), (MainWindow.BookingKey, "prog-tpl-beispiel", "bk-server-btn") })
            {
                w.Show(key); Settle(); Tap(w, tpl);
                if (key == MainWindow.SocialKey) { Tap(w, "soc-day-1-0"); Assert.Equal("b1", MainWindow.SocialSelected(w.ProgramActive(key)!)?.Id); }
                var gold = w.GetLogicalDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && MainWindow.IsGold(b)
                    && ((b.Name ?? "").StartsWith("prog-", StringComparison.Ordinal) || (b.Name ?? "").StartsWith("soc-", StringComparison.Ordinal) || (b.Name ?? "").StartsWith("pf-", StringComparison.Ordinal) || (b.Name ?? "").StartsWith("bk-", StringComparison.Ordinal)))
                    .Select(b => b.Name).ToList();
                Assert.True(gold.Count == 1, key + " goldene Knöpfe: " + string.Join(", ", gold));
                Assert.True(w.TryFind<Button>(must) is not null, key + ": " + must + " fehlt in Stufe Einfach");
            }
        }
        finally { MainWindow.SocialNowOverride = null; MainWindow.BookingNowOverride = null; w.ProgramSetLevel(UserLevel.Profi); w.Close(); }
    }

    // ======================= Echtlauf lokale KI =======================

    static string? Beleg() => Environment.GetEnvironmentVariable("TRENDO_T0820C_ECHT") is { Length: > 0 } d ? Directory.CreateDirectory(d).FullName : null;

    [AvaloniaFact(DisplayName = "T-0820c (STUDIO-SOCIAL-01, STUDIO-PRODUCTPHOTO-01, STUDIO-BOOKING-01) ECHT: lokale KI (Ollama) – Beitrag entwerfen, Bildtext schreiben, Termintyp anlegen in den offenen Dokumenten (nur mit TRENDO_T0820C_ECHT)")]
    public async Task Real_local_ki()
    {
        if (Beleg() is not { } beleg) { Assert.Skip("Echtlauf nur mit TRENDO_T0820C_ECHT=<Belegordner> (braucht Ollama mit Modell auf diesem PC)."); return; }
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        MainWindow.SocialNowOverride = () => Jetzt; MainWindow.BookingNowOverride = () => Jetzt;
        var log = new StringBuilder(); void L(string s) => log.AppendLine(s);
        var seen = 0;
        void KiAudit() { var all = w.Core.Audit.ReadAll(); foreach (var a in all.Skip(seen).Where(a => a.Action.StartsWith("ki.", StringComparison.Ordinal) || a.Action.StartsWith("assist.", StringComparison.Ordinal))) L($"  - Protokoll: {a.Action} {a.Detail}"); seen = all.Count; }
        var ergebnis = new List<string>();
        try
        {
            w.KiBackendsOverride = () => [new OllamaBackend()];
            Ui.UseRealModels(w);
            w.Intel.LocalFirstAnswerTimeout = TimeSpan.FromMinutes(8);
            _ = w.InstalledModels; Assert.Equal("ollama-api", w.LastModelScan?.Source);
            if (Environment.GetEnvironmentVariable("TRENDO_ASSIST_MODELL") is { Length: > 0 } own) KiModel.Select(w.Core.DataRoot, own, w.Core.Audit);
            var choice = w.KiModelChoice;
            L("# T-0820c ECHT: lokale KI schreibt in die offenen Dokumente der drei Studios"); L("");
            L($"Datum: {DateTime.Now:yyyy-MM-dd HH:mm} · KI: Ollama 127.0.0.1:11434 · Modell: {choice.Model} ({choice.Reason})");
            L("Bedienung über die Oberfläche (Vorlage, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt. Namen frei erfunden."); L("");
            w.Width = 1600; w.Height = 1600; w.ProgramSetLevel(UserLevel.Profi);

            // Wie im echten Gebrauch: liefert die KI keinen lesbaren Plan, drückt die Person noch einmal „Los“ – höchstens zwei Versuche je Studio, beide stehen im Protokoll.
            async Task<bool> Lauf(string key, string tpl, Action<ProgramDocument>? prep, string prompt, Func<ProgramDocument, string> check)
            {
                for (var versuch = 1; versuch <= 2; versuch++)
                {
                    L($"## {key} – Versuch {versuch}");
                    var r = await Versuch(key, tpl, prep, prompt, check);
                    if (r is { } done) return done;
                }
                return false;
            }

            async Task<bool?> Versuch(string key, string tpl, Action<ProgramDocument>? prep, string prompt, Func<ProgramDocument, string> check)
            {
                w.Show(key); Settle(); Tap(w, tpl);
                var d = w.ProgramActive(key)!; prep?.Invoke(d); w.Show(key); Settle();
                var before = d.Data.ToJsonString(); var history = d.History.Count;
                seen = w.Core.Audit.ReadAll().Count;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var phase = await Ask(w, key, prompt, 900_000, real: true); sw.Stop();
                L($"- Auftrag: {prompt}");
                L($"- Phase nach {sw.Elapsed.TotalSeconds:F0} s: {phase} – {w.AssistLast?.Message}");
                L($"- Plan: {(phase == "ohne-plan" ? "–" : string.Join(" → ", w.AssistLast?.Steps ?? []))}");
                L($"- KI-Antwort (roh): `{(w.AssistLastKiAnswer ?? "").Replace("`", "'").ReplaceLineEndings(" ")}`"); KiAudit();
                Assert.Equal(before, d.Data.ToJsonString()); // Vorschau ändert nichts
                if (phase != "vorschau") { L("- Ergebnis: KEINE Vorschau – die KI hat keinen gültigen Plan geliefert."); L(""); return null; }
                Tap(w, "assist-apply");
                await Until(() => w.AssistLast?.Phase is "fertig" or "fehler", 60000);
                L($"- Nach „Ja, behalten“: {w.AssistLast!.Value.Phase} {w.AssistLast.Value.Message}");
                var ok = w.AssistLast.Value.Phase == "fertig";
                if (ok) { L($"- Im Dokument: {check(d)}"); L($"- Rückgängig-Liste: {history} → {d.History.Count}"); ok = d.History.Count == history + 1; }
                Tap(w, "assist-undo");
                L($"- Rückgängig: Dokument wie vorher = {before == w.ProgramActive(key)!.Data.ToJsonString()}");
                L($"- Ergebnis: {(ok ? "bestanden" : "NICHT bestanden")}"); L("");
                return ok;
            }

            ergebnis.Add("Social: " + await Lauf(MainWindow.SocialKey, "prog-tpl-leer", null,
                "Schreib einen Beitrag für Instagram und LinkedIn: Unser Café am Markt hat ab Montag, 08.03.2027, eine neue Frühlingskarte mit Bärlauchsuppe und Rhabarberkuchen. Termin 08.03.2027 09:00, höchstens drei Hashtags.",
                d => { var b = MainWindow.SocialOf(d).Beitraege.Single(); var f = SocialPlan.Pruefen(b); return $"„{b.Titel}“ · {string.Join(", ", b.Kanaele)} · {b.Zeit} · {b.Status} · {b.Text.ReplaceLineEndings(" ")} · Befunde: {(f.Count == 0 ? "keine" : string.Join("; ", f.Select(x => x.Text)))}"; }));
            var foto = Foto(Path.Combine(root, "echt"), "IMG_2041.jpg");
            ergebnis.Add("Produktfoto: " + await Lauf(MainWindow.PhotoKey, "prog-tpl-leer", d => w.PhotoAdd(d, [foto]),
                "Schreib für das gewählte Foto eine Bildbeschreibung und einen Dateinamen: eine rote Keramiktasse mit Henkel vor hellem Hintergrund.",
                d => { var p = MainWindow.PhotoOf(d).Bilder.Single(); return $"Bildtext „{p.AltText}“ ({p.AltText.Length} Zeichen) · Dateiname {p.DateiName}"; }));
            ergebnis.Add("Termine: " + await Lauf(MainWindow.BookingKey, "prog-tpl-beispiel", null,
                "Leg einen neuen Termintyp an: Kurzberatung am Telefon, 20 Minuten, danach 5 Minuten Puffer, Ort Telefon.",
                d => { var t = MainWindow.BookingOf(d).Typen.Last(); return $"„{t.Name}“ · {t.Dauer} min · Puffer {t.PufferVor}/{t.PufferNach} · Ort {t.Ort} · {t.Beschreibung}"; }));
            L("## Zusammenfassung"); foreach (var e in ergebnis) L("- " + e);
        }
        catch (Exception e) { L(""); L("FEHLER: " + e.Message); throw; }
        finally
        {
            File.WriteAllText(Path.Combine(beleg, "echtlauf-lokale-ki.md"), log.ToString().Replace(Environment.UserName, "<user>"), new UTF8Encoding(false));
            MainWindow.AssistStepDelayMs = 140; MainWindow.SocialNowOverride = null; MainWindow.BookingNowOverride = null;
            w.KiBackendsOverride = null; w.VramOverride = null; w.InstalledModelsOverride = null; w.PickOverride = null; w.Close();
        }
        Assert.All(ergebnis, e => Assert.EndsWith("True", e));
    }
}

/// <summary>T-0820c: Testserver der Buchungsseite (liegt in der App, damit der Kern ohne Netz bleibt – QA-019).</summary>
public class T0820cKunden_Server
{
    [Fact(DisplayName = "T-0820c STUDIO-BOOKING-01 Termine: Testserver lauscht nur auf 127.0.0.1, liefert die Seite und nimmt nichts an")]
    public async Task Server_loopback()
    {
        using var srv = new BuchungsServer(() => "<!DOCTYPE html><p>Seite ä</p>");
        Assert.True(IPAddress.IsLoopback(srv.Endpunkt.Address)); Assert.Equal(IPAddress.Loopback, srv.Endpunkt.Address);
        Assert.StartsWith("http://127.0.0.1:", srv.Adresse);
        using var http = new HttpClient(new SocketsHttpHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(30) }; // im vollen App-Lauf teilen sich viele Tests den Thread-Pool
        var get = await http.GetAsync(srv.Adresse);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode); Assert.Contains("Seite ä", await get.Content.ReadAsStringAsync());
        Assert.Contains("form-action 'none'", get.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await http.PostAsync(srv.Adresse, new StringContent("name=x"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(srv.Adresse + "../etc")).StatusCode);
        Assert.Equal(1, srv.Abrufe);
        var port = srv.Port; srv.Dispose();
        using var c = new TcpClient();
        await Assert.ThrowsAnyAsync<SocketException>(() => c.ConnectAsync(IPAddress.Loopback, port));
    }
}
