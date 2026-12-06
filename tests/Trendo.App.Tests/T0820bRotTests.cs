using Avalonia.Headless.XUnit;
using Trendo.App;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0820b Rot-Grün: nur Namen und Kennungen, keine neuen Typen – übersetzt auch auf dem alten Stand (main fbd489d37) und ist dort rot.
/// Je Studio ein Test: Programm der Hülle in „Business &amp; Geld“, Vorlagen, Fremdformat-Ausgabe und KI-Fachaktion.</summary>
public class T0820b_Rot
{
    static void Studio(string key, string studio, string[] exts, string ki)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Assert.True(MainWindow.Programs.TryGetValue(key, out var spec), key + " fehlt");
            Assert.Equal(studio, spec.Studio);
            Assert.Equal("Business & Geld", StudioCatalog.For(studio)?.Area);
            Assert.True(spec.Templates.Count >= 2);
            foreach (var e in exts) Assert.Contains(spec.Exports, x => x.Extension == e);
            Assert.Contains(spec.KiActions, a => a.Def.Id == ki);
            Assert.Equal(key, w.PageForStudio(studio));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820b Rot-Grün: „Flyer & Visitenkarten“ ist ein Programm der Hülle mit Druck-PDF, PNG und KI-Fachaktion")]
    public void Print_exists() => Studio("flyer-programm", "STUDIO-PRINT-01", [".pdf", ".png"], "druck.text");

    [AvaloniaFact(DisplayName = "T-0820b Rot-Grün: „Verkaufsseiten“ ist ein Programm der Hülle mit HTML-Ausgabe und KI-Fachaktion")]
    public void Salespage_exists() => Studio("verkaufsseite-programm", "STUDIO-SALESPAGE-01", [".html"], "abschnitt.anlegen");

    [AvaloniaFact(DisplayName = "T-0820b Rot-Grün: „Newsletter gestalten“ ist ein Programm der Hülle mit HTML- und EML-Ausgabe und KI-Fachaktion")]
    public void Newsletter_exists() => Studio("newsletter-programm", "STUDIO-NEWSLETTER-01", [".html", ".eml"], "newsletter.text");
}
