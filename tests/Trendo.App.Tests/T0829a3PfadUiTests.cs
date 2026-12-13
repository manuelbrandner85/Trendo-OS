using System.IO.Pipes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using PdfSharp.Pdf;
using SkiaSharp;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0829a2 (Sicherheitsprüfung): Bewerbung und Karten fassen Dateien auf anderen Rechnern nicht von selbst an, sagen es am Bild und legen beim Einfügen eine Kopie an.
/// Der Nachweis läuft über eine Pipe auf diesem PC (siehe T0829a3_Pfade), nie über ein Netz.</summary>
public class T0829a3Pfad_Ui
{
    const string Cv = MainWindow.CvKey, Card = MainWindow.CardKey;
    static (MainWindow W, ProgramDocument D, string Root) Auf(string key)
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Profi); w.ProgramNew(key, key == Cv ? "beispiel" : "geburtstag"); w.Show(key); Settle();
        if (w.Windows.Active is { Maximized: false } pw) { w.Windows.ToggleMaximize(pw.Id); w.Show(key); Settle(); }
        return (w, w.ProgramActive(key)!, root);
    }
    static string Jpg(string ordner, string name)
    {
        Directory.CreateDirectory(ordner); using var b = new SKBitmap(300, 400); b.Erase(SKColors.Teal); using var img = SKImage.FromBitmap(b); using var d = img.Encode(SKEncodedImageFormat.Jpeg, 90);
        var p = Path.Combine(ordner, name); File.WriteAllBytes(p, d.ToArray()); return p;
    }
    static void Warte(Task t) { var sw = System.Diagnostics.Stopwatch.StartNew(); while (!t.IsCompleted && sw.ElapsedMilliseconds < 30000) { Thread.Sleep(10); Settle(); } Assert.True(t.IsCompleted); t.GetAwaiter().GetResult(); Settle(); }
    static string Alles(Control c) => string.Join("\n", c.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));

    sealed class Falle : IDisposable
    {
        readonly NamedPipeServerStream _p; readonly string _n; public string Pfad { get; }
        public Falle(string endung) { var n = _n = "trendo-t0829a3-" + Guid.NewGuid().ToString("N") + endung; _p = new(n, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous); _ = _p.WaitForConnectionAsync(); Pfad = @"\\.\pipe\" + n; }
        /// <summary>Einmal fragen: Die Pipe hat genau einen Platz. Kommt der Test selbst noch hinein, war vorher niemand da (keine Wartezeit).</summary>
        public bool Zu { get { using var c = new NamedPipeClientStream(".", _n, PipeDirection.InOut); try { c.Connect(0); return false; } catch (TimeoutException) { return true; } } }
        public void Dispose() => _p.Dispose();
    }

    [AvaloniaFact(DisplayName = "T-0829a2 Sicherheit Bewerbung: Öffnen, Ansehen und Ausgeben fasst Foto und Anlage auf einem anderen Rechner nicht an; Meldung am Foto, der Pfad bleibt")]
    public void Bewerbung()
    {
        var (w, d, root) = Auf(Cv); using var foto = new Falle(".jpg"); using var pdf = new Falle(".pdf");
        try
        {
            w.CvChange(d, "x", a => { a.Cv.Person.Foto = foto.Pfad; a.Anlagen = [pdf.Pfad]; a.Deckblatt = true; });
            foreach (var v in new[] { "lebenslauf", "anschreiben", "mappe", "uebersicht", "lebenslauf" }) { d.Data["view"] = v; w.Show(Cv); Settle(); w.CaptureRenderedFrame(); if (v == "mappe") Assert.Contains("wird nicht geöffnet: " + Path.GetFileName(pdf.Pfad), Alles(w.Find<StackPanel>("cv-attachments"))); }
            var hinweis = w.Find<Border>("cv-bild-hinweis"); Assert.Contains("nicht auf diesem PC", Alles(hinweis)); Assert.True(hinweis.Bounds.Height > 40);
            RealClick(w, w.CvBlaetter[0].Stelle("person.name")!); Settle(); Assert.True(w.CvBlaetter[0].Stelle("person.foto") is not null); // die Stelle bleibt anklickbar
            foreach (var f in Ausgaben(Cv)) try { f.Write(d, Path.Combine(root, "x-" + f.Name + f.Extension)); } catch (InvalidDataException e) { Assert.Contains("nicht auf diesem PC", e.Message); }
            Assert.False(foto.Zu); Assert.False(pdf.Zu); Assert.Equal(foto.Pfad, MainWindow.CvOf(d).Cv.Person.Foto); Assert.Equal([pdf.Pfad], MainWindow.CvOf(d).Anlagen);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a2 Sicherheit Karten: Fläche, Seitenstreifen, Prüfung und PDF fassen das Bild auf einem anderen Rechner nicht an; Meldung am Bild, der Pfad bleibt")]
    public void Karten()
    {
        var (w, d, root) = Auf(Card); using var bild = new Falle(".jpg");
        try
        {
            w.CardChange(d, "x", k => { k.Vorne.Bild = bild.Pfad; k.Vorne.BildModus = "fuellen"; }); w.Show(Card); Settle(); w.CaptureRenderedFrame();
            Assert.Contains("nicht auf diesem PC", Alles(V<Border>(w, "cards-bild-hinweis")));
            foreach (var f in Ausgaben(Card)) try { f.Write(d, Path.Combine(root, "x-" + f.Name + f.Extension)); } catch (Exception e) when (e is InvalidDataException or InvalidOperationException) { }
            Assert.False(bild.Zu); Assert.Equal(bild.Pfad, MainWindow.CardOf(d).Vorne.Bild);
        }
        finally { w.Close(); }
    }

    static IEnumerable<ProgramExport> Ausgaben(string key) => MainWindow.Programs[key].Exports;

    [AvaloniaFact(DisplayName = "T-0829a2 Selbst eingefügt von einem Netzort oder über eine Verknüpfung: Foto, Kartenbild und PDF-Anlage kommen als Kopie in den Arbeitsordner und funktionieren weiter")]
    public void Kopie()
    {
        var (w, d, root) = Auf(Cv); var netz = Path.Combine(root, "netz"); var foto = Jpg(netz, "foto.jpg"); var zeugnis = Path.Combine(netz, "zeugnis.pdf"); using (var p = new PdfDocument()) { p.AddPage(); p.Save(zeugnis); }
        try
        {
            using (Verknuepfung.Testweise(p => p.Equals(netz, StringComparison.OrdinalIgnoreCase) ? 0xA000000C : null))
            {
                Warte(w.CvFotoEinfuegen(d, foto)); var a = MainWindow.CvOf(d); Assert.NotEqual(foto, a.Cv.Person.Foto); Assert.Equal("foto.jpg", Path.GetFileName(a.Cv.Person.Foto)); Assert.Equal(File.ReadAllBytes(foto), File.ReadAllBytes(a.Cv.Person.Foto)); Assert.Equal((300, 400), CvSatz.BildMass(a.Cv.Person.Foto));
                Assert.Contains("Kopie", w.ProgramMessage(Cv));
                w.PickOverride = _ => Task.FromResult<string[]?>([zeugnis]); Warte(w.CvPickAttachment(d)); w.PickOverride = _ => Task.FromResult<string[]?>([foto]); Warte(w.CvPickAttachment(d)); a = MainWindow.CvOf(d);
                Assert.Equal(["zeugnis.pdf", "foto.jpg"], a.Anlagen.Select(Path.GetFileName)); Assert.All(a.Anlagen, f => { Assert.False(f.StartsWith(netz, StringComparison.OrdinalIgnoreCase)); Assert.True(File.Exists(f)); });
                w.ProgramNew(Card, "geburtstag"); w.Show(Card); Settle(); var k = w.ProgramActive(Card)!; w.CardSetImage(k, foto); var b = MainWindow.CardOf(k).Vorne.Bild; Assert.False(b.StartsWith(netz, StringComparison.OrdinalIgnoreCase)); Assert.DoesNotContain(KartenKit.Pruefen(MainWindow.CardOf(k)), x => x.Luecke);
                // ein Bild, das schon auf diesem PC liegt, wird weiter unverändert benutzt
                var hier = Jpg(root, "hier.jpg"); Warte(w.CvFotoEinfuegen(d, hier)); Assert.Equal(hier, MainWindow.CvOf(d).Cv.Person.Foto);
            }
            Assert.True(File.Exists(foto)); Assert.True(File.Exists(zeugnis));
        }
        finally { w.Close(); }
    }
}
