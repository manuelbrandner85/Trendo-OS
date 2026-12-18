using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using SkiaSharp;
using Trendo.App;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0829a2: Bilder werden nach ihrem Inhalt geprüft und in Druckgröße vorbereitet; „Professionell“ lässt der Seite ihren Platz.</summary>
public class T0829a2Bilder_Ui
{
    const string Cv = MainWindow.CvKey, Card = MainWindow.CardKey;
    static (MainWindow W, ProgramDocument D, string Root) Auf(string key, int lv = UserLevel.Profi, bool band = false)
    {
        var (w, _, root) = Ui.Open(knopfleiste: band); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(lv); w.ProgramNew(key, key == Cv ? "beispiel" : "geburtstag"); w.Show(key); Settle();
        if (w.Windows.Active is { Maximized: false } pw) { w.Windows.ToggleMaximize(pw.Id); w.Show(key); Settle(); }
        return (w, w.ProgramActive(key)!, root);
    }
    static string Bild(string root, string name, int breit, int hoch, SKEncodedImageFormat f = SKEncodedImageFormat.Jpeg)
    {
        using var b = new SKBitmap(new SKImageInfo(breit, hoch, f == SKEncodedImageFormat.Webp ? SKColorType.Bgra8888 : SKColorType.Gray8, SKAlphaType.Opaque)); b.Erase(SKColors.Gray);
        using var img = SKImage.FromBitmap(b); using var d = img.Encode(f, 90); var p = Path.Combine(root, name); File.WriteAllBytes(p, d.ToArray()); return p;
    }
    static void Warte(Task t) { var sw = System.Diagnostics.Stopwatch.StartNew(); while (!t.IsCompleted && sw.ElapsedMilliseconds < 30000) { Thread.Sleep(10); Settle(); } Assert.True(t.IsCompleted); t.GetAwaiter().GetResult(); Settle(); }
    static string Foto(ProgramDocument d) => MainWindow.CvOf(d).Cv.Person.Foto;

    [AvaloniaFact(DisplayName = "T-0829a2 Kaputte Bilder werden nie eingefügt – Meldung mit Dateiname (Bewerbungsfoto, Anlage, Kartenhintergrund, freies Kartenbild)")]
    public void Kaputt()
    {
        var (w, d, root) = Auf(Cv);
        try
        {
            var gut = Bild(root, "gut.jpg", 900, 1200); var text = Path.Combine(root, "text.png"); File.WriteAllText(text, "kein Bild"); var halb = Path.Combine(root, "halb.jpg"); File.WriteAllBytes(halb, File.ReadAllBytes(gut)[..^400]);
            foreach (var f in new[] { text, halb }) { Warte(w.CvFotoEinfuegen(d, f)); Assert.Equal("", Foto(d)); Assert.Contains(Path.GetFileName(f), w.ProgramMessage(Cv)); Assert.Contains("nichts eingefügt", w.ProgramMessage(Cv)); }
            Warte(w.CvFotoEinfuegen(d, gut)); Assert.Equal(gut, Foto(d)); Assert.StartsWith("Foto eingefügt", w.ProgramMessage(Cv));
            foreach (var f in new[] { text, halb }) { w.PickOverride = _ => Task.FromResult<string[]?>([f]); Warte(w.CvPickAttachment(d)); Assert.Empty(MainWindow.CvOf(d).Anlagen); Assert.Contains("nichts eingefügt", w.ProgramMessage(Cv)); }
            w.PickOverride = _ => Task.FromResult<string[]?>([gut]); Warte(w.CvPickAttachment(d)); Assert.Single(MainWindow.CvOf(d).Anlagen);
            w.ProgramNew(Card, "geburtstag"); w.Show(Card); Settle(); w.Windows.ToggleMaximize(w.Windows.Active!.Id); w.Show(Card); Settle(); var k = w.ProgramActive(Card)!; var vorher = k.Data["karte"]!.ToJsonString();
            foreach (var f in new[] { text, halb })
            {
                w.VecEditors[Card].DropFiles!([f], 300, 300); Settle(); Assert.Contains("nichts eingefügt", w.ProgramMessage(Card)); Assert.Equal(vorher, k.Data["karte"]!.ToJsonString());
                w.PickOverride = _ => Task.FromResult<string[]?>([f]); RealClick(w, V<Button>(w, "cards-lib-bilder")); Settle(); RealClick(w, V<Button>(w, "cards-img-back")); Settle(); Assert.Contains("nichts eingefügt", w.ProgramMessage(Card)); Assert.Equal("", MainWindow.CardOf(k).Vorne.Bild);
            }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a2 WebP mit der Endung .png: als Foto und auf der Karte einsetzbar, beide PDFs entstehen")]
    public void Webp()
    {
        var (w, d, root) = Auf(Cv);
        try
        {
            var f = Bild(root, "handy.png", 600, 800, SKEncodedImageFormat.Webp); Warte(w.CvFotoEinfuegen(d, f)); Assert.NotEqual(f, Foto(d)); Assert.Equal((600, 800), CvSatz.BildMass(Foto(d))); CvPdf.Write(MainWindow.CvOf(d).Cv, Path.Combine(root, "cv.pdf"));
            w.ProgramNew(Card, "geburtstag"); w.Show(Card); Settle(); var k = w.ProgramActive(Card)!; w.VecEditors[Card].DropFiles!([f], 300, 300); Settle(); w.CardSetImage(k, f);
            Assert.DoesNotContain(KartenKit.Pruefen(MainWindow.CardOf(k)), x => x.Luecke); KartenPdf.Write(MainWindow.CardOf(k), Path.Combine(root, "k.pdf")); Assert.Contains(KartenKit.SeiteDoc(MainWindow.CardOf(k), "vorne").Shapes, s => s.Kind == "image");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a2 108-Megapixel-Foto: die Oberfläche bleibt frei, eingefügt wird eine Kopie in Druckgröße, Neuzeichnen geht sofort")]
    public void Riesig()
    {
        var (w, d, root) = Auf(Cv);
        try
        {
            var f = Bild(root, "riesig.jpg", 12000, 9000); var sw = System.Diagnostics.Stopwatch.StartNew(); var t = w.CvFotoEinfuegen(d, f); Assert.False(t.IsCompleted); Assert.True(sw.ElapsedMilliseconds < 1500, $"{sw.ElapsedMilliseconds} ms"); Assert.Contains("vorbereitet", w.ProgramMessage(Cv));
            Warte(t); Assert.Equal((1600, 1200), CvSatz.BildMass(Foto(d))); Assert.Contains("Kopie in Druckgröße", w.ProgramMessage(Cv)); Assert.Equal("riesig.jpg", Path.GetFileName(Foto(d)));
            sw.Restart(); w.Show(Cv); Settle(); Assert.True(sw.ElapsedMilliseconds < 3000, $"{sw.ElapsedMilliseconds} ms");
            // gleiche Datei noch einmal: dieselbe Kopie
            var eins = Foto(d); w.CvChange(d, "weg", a => a.Cv.Person.Foto = ""); Warte(w.CvFotoEinfuegen(d, f)); Assert.Equal(eins, Foto(d));
            // Dokument inzwischen geschlossen: nichts passiert
            w.CvChange(d, "weg", a => a.Cv.Person.Foto = ""); var zwei = w.CvFotoEinfuegen(d, f); w.ProgramClose(Cv, 0); Warte(zwei); Assert.Equal("", Foto(d));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a2 Handyfoto mit Drehangabe steht im PDF aufrecht")]
    public void Drehung()
    {
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0829a2-" + Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            using var b = new SKBitmap(400, 200); b.Erase(SKColors.Blue); using (var g = new SKCanvas(b)) g.DrawRect(0, 0, 200, 200, new SKPaint { Color = SKColors.Red });
            using var img = SKImage.FromBitmap(b); using var data = img.Encode(SKEncodedImageFormat.Jpeg, 95); var j = data.ToArray();
            byte[] exif = [0xFF, 0xE1, 0, 34, .. "Exif\0\0"u8, .. "MM\0*"u8, 0, 0, 0, 8, 0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, 6, 0, 0, 0, 0, 0, 0];
            var f = Path.Combine(root, "quer.jpg"); File.WriteAllBytes(f, [.. j[..2], .. exif, .. j[2..]]);
            var z = BildEinsatz.Vorbereiten(f, root, BildEinsatz.Foto); Assert.NotEqual(f, z); using var r = SKBitmap.Decode(File.ReadAllBytes(z)); Assert.Equal((200, 400), (r.Width, r.Height)); // links (rot) wird oben
            Assert.True(r.GetPixel(100, 50).Red > 200); Assert.True(r.GetPixel(100, 350).Blue > 200);
        }
        finally { Directory.Delete(root, true); }
    }

    [AvaloniaFact(DisplayName = "T-0829a2 Zeichen ohne Schrift: der PDF-Export bricht mit klarer Meldung ab, statt leere Kästchen zu drucken")]
    public void Ohne_schrift()
    {
        foreach (var key in new[] { Cv, Card })
        {
            var (w, d, root) = Auf(key, band: true);
            try
            {
                if (key == Cv) w.CvChange(d, "x", a => a.Cv.Person.Titel = "Test \U000F1234"); else w.CardChange(d, "x", k => k.Vorne.Texte[0].Text = "Test \U000F1234"); w.Show(key); Settle();
                w.Find<Button>("prog-export-pdf").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Settle(); Assert.Contains("keine druckbare Schrift", w.ProgramMessage(key)); Assert.Empty(Directory.GetFiles(root, "*.pdf", SearchOption.AllDirectories));
            }
            finally { w.Close(); }
        }
    }

    [AvaloniaTheory(DisplayName = "T-0829a2 „Professionell“: im Auslieferungszustand keine Knopfleiste, die Seite hat den Platz; auch mit eingeschalteter Leiste bleibt knapp die halbe Fensterhöhe für die Seite")]
    [InlineData(Cv)]
    [InlineData(Card)]
    public void Platz(string key)
    {
        Assert.False(new Trendo.Core.UserSettings().Knopfleiste);
        foreach (var band in new[] { false, true })
        {
            var (w, _, _) = Auf(key, band: band);
            try { var c = V<Border>(w, key == Cv ? "cv-stage" : "cards-canvas"); Assert.Equal(band, w.TryFind<ScrollViewer>("prog-band-rollen") is not null); var h = c.Bounds.Height; Assert.True(h >= (band ? 480 : 580), $"{key}, Leiste {band}: Seite nur {h:0} von 1000 px hoch"); }
            finally { w.Close(); }
        }
    }
}
