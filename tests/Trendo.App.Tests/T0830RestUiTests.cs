using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using SkiaSharp;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0830 (5 bis 7) in der Oberfläche: Brief als PDF, Papierkorb in „Medien“, „Bilder erkennen“.</summary>
public class T0830Rest_Ui
{
    static void Warte(Func<bool> fertig) { var sw = System.Diagnostics.Stopwatch.StartNew(); while (!fertig() && sw.ElapsedMilliseconds < 30000) { Thread.Sleep(15); Settle(); } Assert.True(fertig()); Settle(); }
    static string Png(string f, SKColor c) { Directory.CreateDirectory(Path.GetDirectoryName(f)!); using var b = new SKBitmap(64, 48); b.Erase(c); using var fs = File.Create(f); b.Encode(fs, SKEncodedImageFormat.Png, 90); return f; }

    [AvaloniaFact(DisplayName = "T-0830 (5) Briefe schreiben: „Als PDF“ mit arabischem Text speichert die Word-Datei, sagt, warum es kein PDF gibt, und bietet kein älteres PDF zum Senden an")]
    public void Brief()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Letter.SenderName = "Erika Muster"; w.Letter.SenderStreet = "Musterweg 1"; w.Letter.SenderCity = "12345 Musterstadt"; w.Letter.Recipient = "Max Beispiel\nHauptstraße 5\n54321 Beispielort"; w.Letter.Subject = "Betreff"; w.Letter.Body = "Guten Tag"; w.Show("brief"); Settle();
            w.Find<Button>("letter-pdf").Press(); Warte(() => Directory.GetFiles(root, "*.pdf", SearchOption.AllDirectories).Length == 1);
            w.Letter.Body = "مرحبا"; w.Show("brief"); Settle(); w.Find<Button>("letter-send").Press(); Warte(() => w.GetLogicalTexts().Any(t => t.Contains("von rechts nach links")));
            Assert.Single(Directory.GetFiles(root, "*.pdf", SearchOption.AllDirectories)); Assert.Equal(2, Directory.GetFiles(root, "*.docx", SearchOption.AllDirectories).Length); Assert.Contains(w.GetLogicalTexts(), t => t.StartsWith("Als Word-Datei gespeichert"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830 (6) Medien: ein Foto und doppelte Fotos gehen mit ihrer .xmp in den Papierkorb; die .xmp, die eine RAW-Datei braucht, bleibt; eine gesperrte .xmp wird gemeldet")]
    public void Medien()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100; var dir = Path.Combine(root, "Fotos"); var weg = new List<string>(); var sperre = "";
        void Click(string name) { var b = V<Control>(w, name); b.BringIntoView(); Settle(); RealClick(w, V<Control>(w, name)); Settle(); }
        try
        {
            w.TrashOverride = f => { if (f == sperre) throw new IOException("gesperrt"); File.Delete(f); weg.Add(Path.GetFileName(f)); };
            var a = Png(Path.Combine(dir, "a.png"), SKColors.Red); File.WriteAllText(a + ".xmp", "<x/>"); File.WriteAllText(Path.Combine(dir, "a.xmp"), "<x/>"); File.WriteAllText(Path.Combine(dir, "a.cr2"), "raw");
            var b = Png(Path.Combine(dir, "b.png"), SKColors.Blue); File.SetLastWriteTime(b, new DateTime(2025, 1, 1)); var k = Path.Combine(dir, "k", "b.png"); Directory.CreateDirectory(Path.GetDirectoryName(k)!); File.Copy(b, k); File.SetLastWriteTime(k, new DateTime(2025, 2, 1)); File.WriteAllText(k + ".xmp", "<x/>");
            w.PhotoFoldersOverride = [dir]; w.Show("medien"); Settle(); Warte(() => w.PhotosLoaded.Count == 3);
            Click("photo-nav-dups"); Click("photo-dups-find"); Click("photo-dups-trash"); Click("photo-dups-yes"); Assert.Equal(["b.png", "b.png.xmp"], weg); Assert.True(File.Exists(b));
            Click("photo-nav-alle"); weg.Clear(); sperre = a + ".xmp"; w.PhotoOpenForPreview(a); w.Show("medien"); Settle(); Assert.Equal(a, w.PhotoOpen);
            Click("photo-trash"); Click("photo-trash-yes"); Assert.Equal(["a.png"], weg); Assert.True(File.Exists(Path.Combine(dir, "a.xmp"))); Assert.Contains(w.GetLogicalTexts(), x => x.Contains("seine Angaben daneben"));
        }
        finally { w.TrashOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830 (7) Bilder erkennen: der Ordner-Stapel folgt keiner Verknüpfung und sagt es")]
    public void Erkennen()
    {
        var (w, _, root) = Ui.Open(); w.ProgramSetLevel(UserLevel.Profi); var dir = Path.Combine(root, "bilder"); Png(Path.Combine(dir, "netz", "fremd.png"), SKColors.Red); var link = Png(Path.Combine(dir, "link.png"), SKColors.Red);
        try
        {
            const string key = "bilder-erkennen-programm"; var d = w.ProgramNew(key); w.Show(key); Settle();
            using (Verknuepfung.Testweise(p => p == link || p == Path.Combine(dir, "netz") ? 0xA000000C : null)) { var t = w.VisionRecognizeFolder(d, dir); Warte(() => t.IsCompleted); Assert.Equal(0, t.Result); }
            Assert.Contains("keine Bilder", w.ProgramMessage(key)); Assert.Contains("Verknüpfungen folgt Trendo nicht", w.ProgramMessage(key));
        }
        finally { w.Close(); }
    }
}
