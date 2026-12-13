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
}
