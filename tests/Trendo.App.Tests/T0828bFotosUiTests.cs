using System.Diagnostics;
using System.Security.Cryptography;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using SkiaSharp;
using Trendo.App;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Trendo.Core.Tests;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0828b: Fotobibliothek mit echten Klicks und Tasten. Alle Fotos erzeugt der Test selbst in einem eigenen Temp-Ordner (mit Umlaut im Pfad);
/// Papierkorb und Ordnerauswahl sind ersetzt. Gewartet wird auf Zustände, nie auf feste Zeiten.</summary>
[Collection("Claude")]
public class T0828bFotos_Ui
{
    const string K = "fotos-verwalten-programm";

    internal sealed class Lauf : IDisposable
    {
        public MainWindow W { get; }
        public FakeLauncher L { get; }
        public string Root { get; }
        public string Dir { get; } = Path.Combine(Path.GetTempPath(), "trendo-t0828b-" + Guid.NewGuid().ToString("N")[..8], "Fotos für Köln");
        public Lauf(bool fotos = true, double width = 1600, double height = 1000)
        {
            (W, L, Root) = Ui.Open(knopfleiste: false); W.Width = width; W.Height = height; W.ProgramSetLevel(UserLevel.Einfach);
            Directory.CreateDirectory(Dir); if (fotos) Beispiele(Dir);
        }
        /// <summary>Über die Vorlage „Fotobibliothek“ und den Ordnerdialog starten, bis die Fotos da sind.</summary>
        public Lauf Auf()
        {
            W.Show(K); Settle(); Voll(); RealClick(W, W.Find<Button>("prog-tpl-bibliothek")); Settle();
            MainWindow.FolderPickOverride = _ => Dir; Tap("fv-first-add"); Da(); return this;
        }
        public void Da() => Bis(() => W.FotosRaster is { Count: > 0 } && !W.FotosBeschaeftigt, "Fotos geladen");
        public void Voll() { if (W.Windows.Active is { Maximized: false } p) { W.Windows.ToggleMaximize(p.Id); Settle(); } }
        public FotoRaster R => W.FotosRaster!;
        /// <summary>T-0828e: Sterne und Schlagwörter speichert der Hintergrund; jede Bedienung wartet hier, bis sie auf der Platte stehen.</summary>
        public bool Warten { get; set; } = true;
        public void Ruhe() { Settle(); if (Warten && W.FotosSchreiben) Bis(() => !W.FotosSchreiben, "gespeichert"); }
        public void Tap(string name) { var b = V<Control>(W, name); b.BringIntoView(); Settle(); RealClick(W, V<Control>(W, name)); Ruhe(); }
        public FotoKachel Kachel(string foto)
        {
            var roller = V<ScrollViewer>(W, "fv-scroll"); FotoKachel? Da() => W.GetVisualDescendants().OfType<FotoKachel>().FirstOrDefault(t => t.IsVisible && t.Photo?.Name == foto && t.TranslatePoint(new Point(0, t.Bounds.Height / 2), roller) is { Y: > 0 } p && p.Y < roller.Bounds.Height);
            for (var y = 0.0; Da() is null && y <= roller.Extent.Height; y += 100) { roller.Offset = new Vector(0, y); Settle(); } // rollen wie mit dem Mausrad
            return Da() ?? throw new InvalidOperationException("Kachel nicht gefunden: " + foto);
        }
        public PhotoItem P(string name) => W.FotosGeladen.First(p => p.Name == name);
        public string F(string name) => P(name).Path;
        public void Klick(string foto, RawInputModifiers m = RawInputModifiers.None)
        {
            var t = Kachel(foto); var at = t.TranslatePoint(new Point(t.Bounds.Width / 2, t.Bounds.Height / 2), W)!.Value;
            W.MouseDown(at, MouseButton.Left, m); W.MouseUp(at, MouseButton.Left, m); Settle();
        }
        public void Taste(PhysicalKey k, RawInputModifiers m = RawInputModifiers.None) { W.Key(k, m); Ruhe(); }
        public void Tippen(string feld, string text)
        {
            V<Control>(W, feld).BringIntoView(); Settle(); var c = V<Control>(W, feld);
            var tb = c as TextBox ?? c.GetVisualDescendants().OfType<TextBox>().First(); tb.Focus(); Settle(); tb.SelectAll(); W.KeyTextInput(text); Settle();
        }
        /// <summary>Eintrag im Baum links anklicken; <paramref name="ende"/> ist das Ende seiner Kennung.</summary>
        public TreeViewItem Baum(string ende, bool klick = true)
        {
            var i = V<TreeView>(W, "fv-tree").GetLogicalDescendants().OfType<TreeViewItem>().First(x => (x.Tag as string)?.EndsWith(ende, StringComparison.Ordinal) == true);
            if (klick) { i.BringIntoView(); Settle(); RealClick(W, (Control)i.Header!); Settle(); }
            return i;
        }
        public string Text(string name) => V<TextBlock>(W, name).Text ?? "";
        public void Dispose() { MainWindow.FolderPickOverride = null; W.Close(); try { Directory.Delete(Path.GetDirectoryName(Dir)!, true); } catch (IOException) { } }
    }

    static string Sha(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f)));
    static int Dateien(Lauf t, string muster = "*") => Directory.GetFiles(t.Dir, muster, SearchOption.AllDirectories).Length;
    static List<string> Namen(Lauf t) => t.R.Photos.Select(p => p.Name).ToList();
    static List<string> Gewaehlt(Lauf t) => t.R.Photos.Where(p => t.R.Selection.Contains(p.Path)).Select(p => p.Name).ToList();

    internal static void Bis(Func<bool> da, string was, int ms = 60000)
    {
        var sw = Stopwatch.StartNew(); Settle();
        while (!da()) { Assert.True(sw.ElapsedMilliseconds < ms, "nicht eingetreten: " + was); Thread.Sleep(5); Settle(); }
        Settle();
    }

    /// <summary>Wie <see cref="Bis"/>, gibt aber die Schleife frei: Zeitgeber (Suche nach der Tippruhe) laufen im Testfenster nur dann verlässlich.</summary>
    static async Task Tippruhe(Func<bool> da, string was)
    {
        var sw = Stopwatch.StartNew(); while (!da()) { Assert.True(sw.ElapsedMilliseconds < 60000, "nicht eingetreten: " + was); await Task.Delay(10, TestContext.Current.CancellationToken); }
        Settle();
    }

    /// <summary>Gezeichnetes Landschaftsbild; die Saat bestimmt Motiv und Farben.</summary>
    internal static byte[] Bild(int saat, int w = 640, int h = 480, SKEncodedImageFormat f = SKEncodedImageFormat.Jpeg, int q = 88)
    {
        using var b = new SKBitmap(w, h); using var c = new SKCanvas(b); var r = new Random(saat); float W = w, H = h;
        static SKColor Ton(float hue, float s, float v) => SKColor.FromHsv(hue % 360, s, v);
        var hue0 = r.Next(360); var hor = H * (.45f + r.NextSingle() * .25f);
        using (var sh = SKShader.CreateLinearGradient(new(0, 0), new(0, hor), [Ton(hue0, 55, 60), Ton(hue0 + 40, 30, 96)], SKShaderTileMode.Clamp))
        using (var p = new SKPaint { Shader = sh }) c.DrawRect(0, 0, W, H, p);
        using (var p = new SKPaint { Color = Ton(hue0 + 50, 20, 100), IsAntialias = true }) c.DrawCircle(W * r.NextSingle(), hor * r.NextSingle() * .8f, H * .07f, p);
        for (var k = 0; k < 4; k++)
        {
            float y = hor + k * (H - hor) / 4 - H * .12f, ph = r.NextSingle() * 9, fr = 2 + r.NextSingle() * 6; var pts = new List<SKPoint> { new(0, H) };
            for (var i = 0; i <= 60; i++) pts.Add(new(W * i / 60, y + MathF.Sin(i / 60f * fr + ph) * H * .09f + MathF.Sin(i / 60f * fr * 3.1f + ph) * H * .03f));
            pts.Add(new(W, H)); using var path = new SKPath(); path.AddPoly([.. pts]);
            using var p = new SKPaint { Color = Ton(hue0 + 120 + k * 12, 45 + k * 8, 62 - k * 13), IsAntialias = true }; c.DrawPath(path, p);
        }
        using var img = SKImage.FromBitmap(b); using var d = img.Encode(f, q); return d.ToArray();
    }

    internal static void Beispiele(string dir)
    {
        void Jpg(string rel, int saat, ExifBau.Angaben a, int w = 640, int h = 480, int q = 88) { var f = Path.Combine(dir, rel); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, ExifBau.In(Bild(saat, w, h, q: q), a)); }
        for (var i = 0; i < 6; i++) Jpg($"Ostsee\\strand{i}.jpg", 100 + i, new(new DateTime(2025, 7, 14, 10, i, 0), "Beispiel", "K10", "35mm f/1.8", (54.18 + i * .0001, 12.08), 1, 200, (1, 250), (28, 10), (35, 1)));
        for (var i = 0; i < 3; i++) Jpg($"Alpen\\berg{i}.jpg", 200 + i, new(new DateTime(2024, 9, 2, 8, i, 0), "Handy", "X5", Gps: (47.42, 10.98)));
        Jpg("Ostsee\\strand0 klein.jpg", 100, new(new DateTime(2025, 7, 14, 9, 0, 0), "Beispiel", "K10"), 320, 240, 70); // dasselbe Motiv, kleiner gespeichert
        Jpg("hochkant.jpg", 300, new(new DateTime(2024, 9, 3), Orientation: 6));
        var png = Path.Combine(dir, "grafik.png"); File.WriteAllBytes(png, Bild(301, f: SKEncodedImageFormat.Png)); File.SetLastWriteTime(png, new DateTime(2023, 3, 1));
    }

    // ---------- Anzeigen ----------

    [AvaloniaFact(DisplayName = "T-0828b Bibliothek: Ordner hinzufügen, echte Vorschaubilder, Baum mit Anzahlen und Zeitachse; Programm meldet seine Arbeitsfläche")]
    public void Oeffnen()
    {
        using var t = new Lauf().Auf();
        Assert.Equal(12, t.R.Count);
        Bis(() => t.R.LiveWithImage == t.R.LiveTiles, "alle sichtbaren Vorschaubilder");
        Assert.Contains("12 Fotos", t.Text("fv-count"));
        var texts = t.W.GetLogicalTexts();
        foreach (var x in new[] { "Juli 2025 · 7", "Ostsee", "Alpen", "2025", "Favoriten" }) Assert.Contains(x, texts);
        Assert.NotEmpty(t.W.ProgramCatalogInspect(K).Item1); Assert.NotEmpty(t.W.ProgramCatalogSelfReported);
    }

    [AvaloniaFact(DisplayName = "T-0828b Baum: Ordner, Monat und „Alle Fotos“ grenzen das Raster ein")]
    public void Baum()
    {
        using var t = new Lauf().Auf();
        t.Baum("Alpen"); Assert.Equal(3, t.R.Count); Assert.Contains("3 Fotos", AutomationProperties.GetName(t.Baum("Alpen", klick: false)));
        t.Baum("zeit:2025-07"); Assert.Equal(7, t.R.Count);
        t.Baum("zeit:2024"); Assert.Equal(4, t.R.Count);
        t.Baum("alle"); Assert.Equal(12, t.R.Count);
    }

    [AvaloniaFact(DisplayName = "T-0828b EXIF-Lage: alle acht Lagen erscheinen aufrecht, die Größe stimmt, Nicht-Bilder stören nicht")]
    public void Lage()
    {
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0828b-lage-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(dir);
        try
        {
            // Aufrechtes Bild 96 x 64 mit vier Eckfarben. Für jede Lage wird es so gespeichert, wie eine Kamera es ablegt.
            SKColor[] ecken = [SKColors.Red, SKColors.Lime, SKColors.Blue, SKColors.Yellow]; const int W = 96, H = 64;
            SKColor Soll(int x, int y) => ecken[(y < H / 2 ? 0 : 2) + (x < W / 2 ? 0 : 1)];
            for (var o = 1; o <= 8; o++)
            {
                using var roh = new SKBitmap(o >= 5 ? H : W, o >= 5 ? W : H);
                for (var y = 0; y < roh.Height; y++)
                    for (var x = 0; x < roh.Width; x++)
                    {
                        var (ux, uy) = o switch { 1 => (x, y), 2 => (W - 1 - x, y), 3 => (W - 1 - x, H - 1 - y), 4 => (x, H - 1 - y), 5 => (y, x), 6 => (W - 1 - y, x), 7 => (W - 1 - y, H - 1 - x), _ => (y, H - 1 - x) };
                        roh.SetPixel(x, y, Soll(ux, uy));
                    }
                using var img = SKImage.FromBitmap(roh); using var d = img.Encode(SKEncodedImageFormat.Jpeg, 100); var f = Path.Combine(dir, $"lage{o}.jpg"); File.WriteAllBytes(f, ExifBau.In(d.ToArray(), new(Orientation: o)));
                Assert.Equal((W, H), FotoBilder.Size(f));
                using var ist = FotoBilder.Load(f, 96)!; Assert.Equal((W, H), (ist.Width, ist.Height));
                foreach (var (x, y) in new[] { (10, 10), (85, 10), (10, 53), (85, 53) })
                {
                    var a = ist.GetPixel(x, y); var b = Soll(x, y); Assert.True(Math.Abs(a.Red - b.Red) + Math.Abs(a.Green - b.Green) + Math.Abs(a.Blue - b.Blue) < 60, $"Lage {o} bei {x},{y}: {a} statt {b}");
                }
            }
            var kein = Path.Combine(dir, "kein.jpg"); File.WriteAllText(kein, "kein Bild"); Assert.Null(FotoBilder.Decode(kein, 170)); Assert.Null(FotoBilder.Print(kein)); Assert.Null(FotoBilder.Size(kein));
        }
        finally { Directory.Delete(dir, true); }
    }

    // ---------- Auswahl und Tastatur ----------

    [AvaloniaFact(DisplayName = "T-0828b Auswahl: Klick, Strg+Klick, Umschalt+Klick, Strg+A, Pfeile, Pos1/Ende, Esc")]
    public void Auswahl()
    {
        using var t = new Lauf().Auf(); var n = Namen(t);
        t.Klick(n[1]); Assert.Equal([n[1]], Gewaehlt(t));
        t.Klick(n[3], RawInputModifiers.Control); Assert.Equal([n[1], n[3]], Gewaehlt(t));
        t.Klick(n[0]); t.Klick(n[4], RawInputModifiers.Shift); Assert.Equal(n[..5], Gewaehlt(t));
        Assert.Contains("5 ausgewählt", t.Text("fv-count")); Assert.Equal("5 Fotos ausgewählt", t.Text("fv-info-name"));
        t.Klick(n[0]); t.Taste(PhysicalKey.ArrowRight); Assert.Equal([n[1]], Gewaehlt(t));
        t.Taste(PhysicalKey.ArrowRight, RawInputModifiers.Shift); Assert.Equal(n[1..3], Gewaehlt(t));
        t.Taste(PhysicalKey.End); Assert.Equal([n[^1]], Gewaehlt(t)); t.Taste(PhysicalKey.Home); Assert.Equal([n[0]], Gewaehlt(t));
        t.Taste(PhysicalKey.ArrowDown); Assert.Equal(n[Math.Min(7, t.R.Columns)], t.R.Current!.Name); // Juli 2025 hat 7 Fotos, danach beginnt der nächste Monat
        t.Taste(PhysicalKey.A, RawInputModifiers.Control); Assert.Equal(12, t.R.Selection.Count);
        t.Taste(PhysicalKey.Escape); Assert.Empty(t.R.Selection);
        Assert.IsType<FotoKachel>(t.W.FocusManager!.GetFocusedElement());
    }

    [AvaloniaFact(DisplayName = "T-0828b Screenreader: Kacheln nennen Name, Datum, Sterne, Auswahl und Platz in der Liste; jeder Knopf hat einen Namen")]
    public void Vorlesen()
    {
        using var t = new Lauf().Auf(); t.Klick("berg1.jpg"); t.Taste(PhysicalKey.Digit3);
        var k = t.Kachel("berg1.jpg"); var name = AutomationProperties.GetName(k)!;
        Assert.Contains("berg1.jpg, 02.09.2024, 3 Sterne, ausgewählt", name); Assert.Matches(@"\d+ von 12$", name);
        Assert.Equal(AutomationControlType.ListItem, ControlAutomationPeer.CreatePeerForElement(k).GetAutomationControlType());
        foreach (var b in V<Grid>(t.W, "fv-work").GetLogicalDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.Name?.StartsWith("fv-") == true))
            Assert.False(string.IsNullOrWhiteSpace(AutomationProperties.GetName(b) ?? b.Content as string), b.Name + " ohne Namen");
    }

    // ---------- Bewerten ----------

    [AvaloniaFact(DisplayName = "T-0828b Sterne und Farbe per Taste: steht in der Seitendatei, Original unverändert, Strg+Z nimmt zurück, nach Neueinlesen noch da")]
    public void Bewerten()
    {
        using var t = new Lauf().Auf(); var f = t.F("strand2.jpg"); var sha = Sha(f); var zeit = File.GetLastWriteTimeUtc(f);
        t.Klick("strand2.jpg"); t.Taste(PhysicalKey.Digit4); Assert.Equal(4, PhotoXmp.Read(f).Rating);
        t.Taste(PhysicalKey.Digit8); Assert.Equal("gruen", PhotoXmp.Read(f).Label);
        t.Taste(PhysicalKey.Z, RawInputModifiers.Control); Assert.Equal((4, ""), (PhotoXmp.Read(f).Rating, PhotoXmp.Read(f).Label));
        t.Tap("fv-undo"); Assert.False(File.Exists(f + ".xmp"));
        t.Tap("fv-star-5"); t.Tap("fv-label-blau"); t.Klick("strand2.jpg"); t.Taste(PhysicalKey.X); Assert.Equal(-1, PhotoXmp.Read(f).Rating); t.Tap("fv-star-5");
        Assert.Equal(sha, Sha(f)); Assert.Equal(zeit, File.GetLastWriteTimeUtc(f));
        t.Tap("fv-reload"); t.Da(); Assert.Equal((5, "blau"), (t.P("strand2.jpg").Mark.Rating, t.P("strand2.jpg").Mark.Label));
    }

    [AvaloniaFact(DisplayName = "T-0828b Schlagwörter für mehrere Fotos: tippen, Enter, wieder entfernen; andere Wörter bleiben")]
    public void Schlagwoerter()
    {
        using var t = new Lauf().Auf();
        t.Klick("strand1.jpg"); t.Tippen("fv-kw-add", "Möwe"); t.Taste(PhysicalKey.Enter); Assert.Equal(["Möwe"], PhotoXmp.Read(t.F("strand1.jpg")).Keywords);
        t.Klick("strand0.jpg"); t.Klick("strand1.jpg", RawInputModifiers.Control); t.Tippen("fv-kw-add", "Urlaub, Meer"); t.Tap("fv-kw-ok");
        Assert.Equal(["Möwe", "Urlaub", "Meer"], PhotoXmp.Read(t.F("strand1.jpg")).Keywords); Assert.Equal(["Urlaub", "Meer"], PhotoXmp.Read(t.F("strand0.jpg")).Keywords);
        var chip = V<WrapPanel>(t.W, "fv-keywords").Children.OfType<Button>().First(b => AutomationProperties.GetName(b)!.Contains("Urlaub")); RealClick(t.W, chip); t.Ruhe();
        Assert.Equal(["Möwe", "Meer"], PhotoXmp.Read(t.F("strand1.jpg")).Keywords); Assert.Equal(["Meer"], PhotoXmp.Read(t.F("strand0.jpg")).Keywords);
    }

    [AvaloniaFact(DisplayName = "T-0828b Beschädigte Seitendatei: wird gemeldet und nicht überschrieben")]
    public void Kaputte_Seitendatei()
    {
        using var t = new Lauf(); var f = Path.Combine(t.Dir, "Alpen", "berg0.jpg"); File.WriteAllText(f + ".xmp", "<kaputt"); t.Auf();
        t.Klick("berg0.jpg"); Assert.Contains("beschädigt", t.Text("fv-mark-problem"));
        t.Taste(PhysicalKey.Digit5); Assert.Equal("<kaputt", File.ReadAllText(f + ".xmp")); Assert.Contains("beschädigt", t.Text("fv-note")); Assert.Equal(0, t.P("berg0.jpg").Mark.Rating);
    }

    // ---------- Lupe ----------

    [AvaloniaFact(DisplayName = "T-0828b Lupe: Enter öffnet groß, Pfeile blättern, Zoom, Sterne, Esc zurück auf dasselbe Foto")]
    public void Lupe()
    {
        using var t = new Lauf().Auf(); var n = Namen(t);
        t.Klick(n[0]); t.Taste(PhysicalKey.Enter); Bis(() => t.W.FotosLupe is { HasImage: true }, "großes Foto");
        var l = t.W.FotosLupe!; Assert.True(l.IsFit); Assert.Contains("1 von 12", t.Text("fv-lupe-text"));
        t.Tap("fv-lupe-100"); t.Tap("fv-lupe-in"); Assert.Equal(1.25, l.Zoom, 3); t.Tap("fv-lupe-100"); Assert.Equal(1, l.Zoom, 3); t.Tap("fv-lupe-fit"); Assert.True(l.IsFit);
        var mitte = l.TranslatePoint(new Point(l.Bounds.Width / 2, l.Bounds.Height / 2), t.W)!.Value; t.W.MouseWheel(mitte, new Vector(0, 1)); Settle(); Assert.False(l.IsFit);
        t.Tap("fv-lupe-next"); Bis(() => t.W.FotosLupe is { HasImage: true, IsFit: true }, "nächstes Foto"); Assert.Contains("2 von 12", t.Text("fv-lupe-text"));
        t.Taste(PhysicalKey.ArrowRight); Assert.Contains("3 von 12", t.Text("fv-lupe-text"));
        t.Taste(PhysicalKey.Digit2); Assert.Equal(2, PhotoXmp.Read(t.F(n[2])).Rating);
        t.Taste(PhysicalKey.End); t.Taste(PhysicalKey.ArrowRight); Assert.Contains("12 von 12", t.Text("fv-lupe-text"));
        t.Taste(PhysicalKey.Escape); Assert.Null(t.W.FotosLupe); Assert.Equal(n[^1], t.R.Current!.Name); Assert.Equal(12, t.R.Count);
    }

    // ---------- Filter ----------

    [AvaloniaFact(DisplayName = "T-0828b Filter: Suchfeld, Sterne, Farbe, Kamera, Zeitraum, Ort; „Filter aus“ zeigt wieder alles")]
    public async Task Filtern()
    {
        using var t = new Lauf().Auf();
        void Wahl(string name, string text) { var c = V<ComboBox>(t.W, name); c.SelectedIndex = ((IEnumerable<string>)c.ItemsSource!).ToList().FindIndex(x => x.StartsWith(text)); Settle(); }
        t.Tippen("fv-search", "ostsee strand"); await Tippruhe(() => t.R.Count == 7, "Suche"); t.Taste(PhysicalKey.Escape); await Tippruhe(() => t.R.Count == 12, "Suche leer");
        t.Klick("strand3.jpg"); t.Taste(PhysicalKey.Digit5); t.Taste(PhysicalKey.Digit6);
        Wahl("fv-f-stars", "ab ★★★★"); Assert.Equal(["strand3.jpg"], Namen(t)); Wahl("fv-f-label", "Blau"); Assert.Equal(0, t.R.Count); Assert.Contains("Kein Foto passt", t.Text("fv-empty-text"));
        t.Tap("fv-empty-reset"); Assert.Equal(12, t.R.Count); Assert.False(t.W.Find<Button>("fv-f-reset").IsVisible);
        Wahl("fv-f-camera", "Handy X5"); Assert.Equal(3, t.R.Count); t.Tap("fv-f-reset"); Assert.Equal(12, t.R.Count);
        V<CalendarDatePicker>(t.W, "fv-f-from").SelectedDate = new DateTime(2024, 9, 3); V<CalendarDatePicker>(t.W, "fv-f-to").SelectedDate = new DateTime(2024, 12, 31); Settle(); Assert.Equal(["hochkant.jpg"], Namen(t)); t.Tap("fv-f-reset");
        t.Tap("fv-f-place"); Assert.Equal(9, t.R.Count); Assert.Contains("9 von 12", t.Text("fv-count"));
    }

    [AvaloniaFact(DisplayName = "T-0828b Filter: eine ausgeblendete Auswahl wird aufgehoben, nichts Unsichtbares wird bewertet")]
    public async Task Filter_Auswahl()
    {
        using var t = new Lauf().Auf(); t.Klick("berg0.jpg"); t.Taste(PhysicalKey.A, RawInputModifiers.Control);
        t.Tippen("fv-search", "Alpen"); await Tippruhe(() => t.R.Count == 3, "Suche"); Assert.Equal(3, t.R.Selection.Count);
        t.R.FocusCurrent(); Settle(); t.Taste(PhysicalKey.Digit1); Assert.Equal(3, Dateien(t, "*.xmp"));
    }

    // ---------- Alben, Papierkorb, Anschlüsse ----------

    [AvaloniaFact(DisplayName = "T-0828b Alben: neues Album aus der Auswahl, im Baum wählbar, herausnehmen, auflösen; Fotos bleiben")]
    public void Alben()
    {
        using var t = new Lauf().Auf(); t.Klick("berg0.jpg"); t.Klick("berg1.jpg", RawInputModifiers.Control);
        t.Tippen("fv-album-add", "Wandern"); t.Tap("fv-album-ok"); var al = new PhotoAlbum(t.Root); Assert.Equal(2, al.In("Wandern").Count);
        t.Baum("album:Wandern"); Assert.Equal(2, t.R.Count);
        t.Klick("berg0.jpg"); t.Tap("fv-album-out-0"); Assert.Single(al.In("Wandern")); Assert.Equal(1, t.R.Count);
        t.Tap("fv-album-delete"); Assert.DoesNotContain(al.Albums(), a => a.Name == "Wandern"); Assert.Equal(12, t.R.Count); Assert.Equal(12, Dateien(t));
    }

    [AvaloniaFact(DisplayName = "T-0828b Papierkorb: fragt erst, „Nein“ ändert nichts, „Ja“ nimmt Foto und Seitendatei, Rest bleibt")]
    public void Papierkorb()
    {
        using var t = new Lauf().Auf(); var weg = new List<string>(); t.W.TrashOverride = f => { weg.Add(Path.GetFileName(f)); File.Delete(f); };
        t.Klick("berg2.jpg"); t.Taste(PhysicalKey.Digit2); t.Taste(PhysicalKey.Delete); Assert.Empty(weg); t.Tap("fv-trash-no"); Assert.Empty(weg);
        t.Tap("fv-trash"); t.Tap("fv-trash-yes"); Assert.Equal(["berg2.jpg", "berg2.jpg.xmp"], weg); Assert.Equal(11, t.R.Count); Assert.Contains("Papierkorb", t.Text("fv-note"));
    }

    [AvaloniaFact(DisplayName = "T-0828b E2E Papierkorb über Claude: erster Klick fragt nur, die Karte nennt das Foto; Nein: Ordner byte-gleich; Ja: Foto im Papierkorb")]
    public async Task Papierkorb_Zustimmung()
    {
        using var t = new Lauf().Auf(); var w = t.W; var weg = new List<string>(); w.TrashOverride = f => { weg.Add(Path.GetFileName(f)); File.Delete(f); }; t.Klick("berg2.jpg"); var f = t.F("berg2.jpg");
        try
        {
            var m = await PlatteE2E.Bridge(w, K, Path.Combine(t.Root, "bruecke")); var vorher = PlatteE2E.Snap(t.Dir);
            var erst = await PlatteE2E.Klick(w, m, "fv-trash", ja: false); Assert.False(erst.Failed, erst.Text); Assert.Empty(erst.Karten); Assert.Empty(weg); Assert.Equal(vorher, PlatteE2E.Snap(t.Dir));
            var nein = await PlatteE2E.Nein(w, m, "fv-trash-yes", "ausgewählte Fotos der Bibliothek in den Papierkorb legen", t.Dir); Assert.Contains($"1 Foto(s), z. B. „{f}“", nein.Karte); Assert.Empty(weg);
            await PlatteE2E.Ja(w, m, "fv-trash-yes", "berg2.jpg"); Assert.Equal(["berg2.jpg"], weg); Assert.Equal(11, Dateien(t));
        }
        finally { PlatteE2E.End(); }
    }

    [AvaloniaFact(DisplayName = "T-0828b Infos: Kamera, Objektiv, Belichtung, Ort; Ordner zeigen und Bildbearbeitung mit diesem Foto")]
    public void Infos()
    {
        using var t = new Lauf().Auf(); t.Klick("strand4.jpg"); var sha = Sha(t.F("strand4.jpg")); var f = t.F("strand4.jpg");
        Bis(() => t.W.GetLogicalTexts().Any(s => s.StartsWith("640 × 480")), "Bildgröße"); var x = t.W.GetLogicalTexts();
        foreach (var s in new[] { "Beispiel K10", "35mm f/1.8", "1/250 s · f/2.8 · ISO 200 · 35 mm" }) Assert.Contains(s, x);
        Assert.Contains(x, s => s.StartsWith("54,18040° Nord, 12,08000° Ost"));
        t.Tap("fv-show-folder"); Assert.Contains(t.L.Opened, o => o.Contains("Ostsee"));
        t.Tap("fv-edit"); Bis(() => t.W.CurrentView != K, "Bildbearbeitung"); Assert.Equal(sha, Sha(f));
    }

    // ---------- Ähnliche, Karte ----------

    [AvaloniaFact(DisplayName = "T-0828b Ähnliche Fotos: findet die verkleinerte Fassung, schlägt die große zum Behalten vor, löscht nichts von selbst")]
    public void Aehnliche()
    {
        using var t = new Lauf().Auf(); t.Tap("fv-view-aehnlich"); Assert.Equal(0, t.R.Count); t.Tap("fv-similar-go"); Bis(() => !t.W.FotosBeschaeftigt && t.W.FotosGruppen > 0, "Gruppen");
        Assert.Equal(1, t.W.FotosGruppen); Assert.Equal(["strand0.jpg", "strand0 klein.jpg"], Namen(t));
        t.Tap("fv-similar-pick"); Assert.Equal(["strand0 klein.jpg"], Gewaehlt(t)); Assert.Equal(12, Dateien(t));
        t.Tap("fv-view-bibliothek"); Assert.Equal(12, t.R.Count);
    }

    [AvaloniaFact(DisplayName = "T-0828b Karte: zwei Stellen, ein Klick zeigt nur die Fotos dort; ohne Orte ein klarer Hinweis")]
    public async Task Karte()
    {
        using var t = new Lauf().Auf(); t.Tap("fv-view-karte"); Assert.NotNull(V<MapCanvas>(t.W, "fv-map")); Assert.Contains("9 Fotos an 2 Stellen", t.W.GetLogicalTexts());
        t.Tap("fv-place-1"); Assert.Equal(3, t.R.Count); Assert.All(t.R.Photos, p => Assert.StartsWith("berg", p.Name)); Assert.Contains("Umkreis", V<ToggleButton>(t.W, "fv-f-place").Content as string);
        t.Tap("fv-f-reset"); t.Klick("strand0.jpg"); t.Tap("fv-near"); Assert.Equal(6, t.R.Count); t.Tap("fv-f-reset");
        t.Tippen("fv-search", "grafik"); await Tippruhe(() => t.R.Count == 1, "Suche"); t.Tap("fv-view-karte"); Assert.Contains("Aufnahmeort", t.Text("fv-map-none"));
    }

    // ---------- Einsortieren ----------

    [AvaloniaFact(DisplayName = "T-0828b Einsortieren als eigener Bereich: Verschieben nimmt Sterne und Album mit, Rückgängig holt alles zurück")]
    public void Einsortieren()
    {
        using var t = new Lauf().Auf(); var ziel = Path.Combine(Path.GetDirectoryName(t.Dir)!, "Sortiert");
        t.Klick("berg0.jpg"); t.Taste(PhysicalKey.Digit5); t.Tippen("fv-album-add", "Wandern"); t.Tap("fv-album-ok"); var alt = t.F("berg0.jpg"); var sha = Sha(alt);
        t.Tap("fv-view-einsortieren"); var d = t.W.ProgramActive(K)!; d.Set("source", t.Dir, "Quelle"); d.Set("target", ziel, "Ziel"); d.Set("mode", "verschieben", "Art"); t.W.Show(K); Settle();
        var lauf = t.W.PhotosScan(d); Bis(() => lauf.IsCompleted, "Probelauf"); Assert.False(Directory.Exists(ziel)); t.Tap("photos-apply"); Assert.True(File.Exists(alt)); t.Tap("photos-apply-yes");
        var neu = Directory.GetFiles(ziel, "berg0.jpg", SearchOption.AllDirectories).Single(); Assert.False(File.Exists(alt)); Assert.Equal(5, PhotoXmp.Read(neu).Rating); Assert.Equal(sha, Sha(neu));
        var al = new PhotoAlbum(t.Root); Assert.Equal([neu], al.In("Wandern"));
        t.Tap("photos-undo"); Assert.True(File.Exists(alt)); Assert.Equal(5, PhotoXmp.Read(alt).Rating); Assert.Equal([alt], al.In("Wandern"));
        t.Tap("fv-view-bibliothek"); t.Da(); Assert.Equal(12, t.R.Count); Assert.Equal(5, t.P("berg0.jpg").Mark.Rating);
    }

    [AvaloniaFact(DisplayName = "T-0828b Ordner aus der Bibliothek nehmen: nur die Ansicht ändert sich, die Dateien bleiben")]
    public void Ordner_entfernen()
    {
        using var t = new Lauf().Auf(); t.Baum("ordner:" + t.Dir); t.Tap("fv-folder-remove"); Assert.NotNull(V<StackPanel>(t.W, "fv-start")); Assert.Equal(12, Dateien(t));
    }

    [AvaloniaFact(DisplayName = "T-0828b Schmales Fenster: nichts ragt hinaus, Infos und Baum lassen sich ein- und ausblenden")]
    public void Schmal()
    {
        using var t = new Lauf(width: 900, height: 700).Auf(); Assert.True(t.R.Columns >= 2);
        var work = V<Grid>(t.W, "fv-work");
        foreach (var b in work.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.Name?.StartsWith("fv-") == true))
        {
            var r = b.TranslatePoint(new Point(b.Bounds.Width, b.Bounds.Height), work)!.Value; Assert.True(r.X <= work.Bounds.Width + 1 && r.Y <= work.Bounds.Height + 1, $"{b.Name} ragt bis {r.X:0},{r.Y:0} von {work.Bounds.Width:0},{work.Bounds.Height:0}");
        }
        var vorher = t.W.Find<Border>("fv-right-pane").IsVisible; var spalten = t.R.Columns; t.Tap("fv-right"); Assert.Equal(!vorher, t.W.Find<Border>("fv-right-pane").IsVisible); Assert.Equal(!vorher, t.R.Columns < spalten);
        t.Tap("fv-left"); Assert.False(t.W.Find<DockPanel>("fv-left-pane").IsVisible);
    }

    // ---------- Viele Fotos ----------

    [AvaloniaFact(DisplayName = "T-0828b 2.000 Fotos: nur sichtbare Kacheln entstehen, Rollen bis ans Ende, Filtern; Zeiten im Protokoll")]
    public void Viele()
    {
        using var t = new Lauf(fotos: false); var vorlagen = Enumerable.Range(0, 20).Select(i => Bild(500 + i, 1600, 1200)).ToList();
        Parallel.For(0, 2000, i => { var dir = Path.Combine(t.Dir, $"Ordner {i / 200}"); Directory.CreateDirectory(dir); File.WriteAllBytes(Path.Combine(dir, $"foto{i:0000}.jpg"), ExifBau.In(vorlagen[i % 20], new(new DateTime(2020, 1, 1).AddDays(i), "Beispiel", "K" + i % 4))); });
        var o = TestContext.Current.TestOutputHelper!; var sw = Stopwatch.StartNew(); t.Auf(); o.WriteLine($"Erstes Öffnen bis Raster: {sw.ElapsedMilliseconds} ms"); Assert.Equal(2000, t.R.Count);
        Bis(() => t.R.LiveWithImage == t.R.LiveTiles, "erste Vorschaubilder"); o.WriteLine($"… bis alle sichtbaren Vorschaubilder: {sw.ElapsedMilliseconds} ms, {t.R.LiveTiles} Kacheln"); Assert.InRange(t.R.LiveTiles, 5, 150);
        var roller = V<ScrollViewer>(t.W, "fv-scroll"); var ende = roller.Extent.Height - roller.Viewport.Height; var schritte = new List<double>();
        for (var i = 1; i <= 200; i++) { sw.Restart(); roller.Offset = new Vector(0, ende * i / 200); t.W.UpdateLayout(); schritte.Add(sw.Elapsed.TotalMilliseconds); Settle(); }
        schritte.Sort(); o.WriteLine($"Rollen, 200 Sprünge durch alle 2.000: Mitte {schritte[100]:0.0} ms, 95 % unter {schritte[190]:0.0} ms, längster {schritte[^1]:0.0} ms"); Assert.InRange(t.R.LiveTiles, 1, 150);
        sw.Restart(); Bis(() => t.R.LiveWithImage == t.R.LiveTiles, "Vorschaubilder am Ende"); o.WriteLine($"Bilder am Ende der Liste: {sw.ElapsedMilliseconds} ms, Vorschauspeicher {t.W.FotosVorschauBytes / 1048576} MB"); Assert.True(t.W.FotosVorschauBytes <= FotoBilder.MaxBytes + 40_000_000);
        var c = V<ComboBox>(t.W, "fv-f-camera"); sw.Restart(); c.SelectedIndex = 1; t.W.UpdateLayout(); o.WriteLine($"Filtern nach Kamera: {sw.Elapsed.TotalMilliseconds:0.0} ms"); Settle(); Assert.Equal(500, t.R.Count); t.Tap("fv-f-reset");
        t.Klick(t.R.Photos[0].Name); sw.Restart(); t.Taste(PhysicalKey.A, RawInputModifiers.Control); o.WriteLine($"Alle 2.000 auswählen: {sw.ElapsedMilliseconds} ms");
        sw.Restart(); t.Taste(PhysicalKey.Digit3); Bis(() => !t.W.FotosBeschaeftigt, "alle gespeichert"); o.WriteLine($"2.000 Seitendateien schreiben: {sw.ElapsedMilliseconds} ms"); Assert.Equal(2000, Dateien(t, "*.xmp"));
        sw.Restart(); t.Tap("fv-reload"); t.Da(); o.WriteLine($"Neu einlesen mit Verzeichnis und 2.000 Seitendateien: {sw.ElapsedMilliseconds} ms"); Assert.All(t.W.FotosGeladen, p => Assert.Equal(3, p.Mark.Rating));
        t.Tap("fv-view-aehnlich"); sw.Restart(); t.Tap("fv-similar-go"); Bis(() => !t.W.FotosBeschaeftigt && t.W.FotosGruppen > 0, "Ähnliche", 180000); o.WriteLine($"Ähnliche in 2.000 Fotos: {sw.ElapsedMilliseconds} ms"); Assert.Equal(20, t.W.FotosGruppen);
    }

    /// <summary>Nur auf Wunsch (TRENDO_TEST_BILDER=1 und TRENDO_FOTOS_BELEG=Ordner): Seite wirklich zeichnen, um sie anzusehen.</summary>
    [AvaloniaFact(DisplayName = "T-0828b Belegbilder: Bibliothek, Lupe, Ähnliche, Karte, Einsortieren und Start lassen sich zeichnen")]
    public void Belegbilder()
    {
        var aus = Environment.GetEnvironmentVariable("TRENDO_FOTOS_BELEG");
        foreach (var breite in aus is null ? new[] { 1280 } : [1280, 900])
        {
            using var t = new Lauf(width: breite, height: 800);
            void Foto(string name) { Settle(); if (aus is not null) t.W.CaptureRenderedFrame()?.Save(Path.Combine(aus, $"{breite}-{name}.png"), new PngBitmapEncoderOptions()); }
            if (aus is not null) for (var i = 0; i < 40; i++) File.WriteAllBytes(Path.Combine(t.Dir, $"IMG_{2000 + i}.jpg"), ExifBau.In(Bild(700 + i, i % 5 == 0 ? 480 : 720, i % 5 == 0 ? 640 : 480), new(new DateTime(2025, 10, 1).AddDays(-i * 4), "Handy", "X5")));
            t.W.Show(K); Settle(); t.Voll(); Foto("0-vorlagen"); RealClick(t.W, t.W.Find<Button>("prog-tpl-bibliothek")); Settle(); Foto("1-start");
            MainWindow.FolderPickOverride = _ => t.Dir; t.Tap("fv-first-add"); t.Da(); Bis(() => t.R.LiveWithImage == t.R.LiveTiles, "Vorschaubilder"); Foto("2-bibliothek");
            t.Klick("strand3.jpg"); t.Taste(PhysicalKey.Digit4); t.Taste(PhysicalKey.Digit8); t.Klick("strand5.jpg"); t.Taste(PhysicalKey.Digit2); t.Klick("strand4.jpg"); t.Taste(PhysicalKey.X); t.Klick("strand3.jpg");
            if (breite > 1000) { t.Tippen("fv-kw-add", "Urlaub, Meer, Familie Beispiel"); t.Tap("fv-kw-ok"); } else t.Tap("fv-right");
            Bis(() => t.R.LiveWithImage == t.R.LiveTiles, "Vorschaubilder"); Foto("3-bewertet");
            t.Klick("strand3.jpg"); t.Taste(PhysicalKey.Enter); Bis(() => t.W.FotosLupe is { HasImage: true }, "Lupe"); Foto("4-lupe"); t.Taste(PhysicalKey.Escape);
            t.Tap("fv-view-aehnlich"); t.Tap("fv-similar-go"); Bis(() => !t.W.FotosBeschaeftigt && t.W.FotosGruppen > 0, "Ähnliche"); Bis(() => t.R.LiveWithImage == t.R.LiveTiles, "Vorschaubilder"); Foto("5-aehnlich");
            t.Tap("fv-view-karte"); Foto("6-karte"); t.Tap("fv-view-einsortieren"); Foto("7-einsortieren");
        }
    }
}
