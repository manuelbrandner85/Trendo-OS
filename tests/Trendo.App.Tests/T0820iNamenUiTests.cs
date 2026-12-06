using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0820i (Katalog nach dem Zusammenführen): Belege &amp; Spesen (Paket a) und Verkaufsseiten (Paket b) benutzten beide Oberflächennamen
/// „sp-…“ – auch dieselben („sp-work“, „sp-item-…“, „sp-del“). Der Katalog-Generator erkannte deshalb in Belege &amp; Spesen den
/// „Abschnitts-Baukasten (wie Webflow)“ der Verkaufsseite, und Namen für Tests und Bedienhilfen waren nicht eindeutig. Verkaufsseiten heißen jetzt „vs-…“.</summary>
public class T0820iNamen_Ui
{
    static List<string> Names(MainWindow w, string key)
    {
        for (var i = 0; i < 8; i++) Dispatcher.UIThread.RunJobs();
        Assert.Equal(key, w.CurrentView);
        return (w.ActivePageRoot ?? w).GetLogicalDescendants().OfType<Control>().Select(c => c.Name).OfType<string>().Where(n => n.Length > 0).Distinct().ToList();
    }

    [AvaloniaFact(DisplayName = "T-0820i Namen: Verkaufsseiten und Belege & Spesen teilen keine Oberflächennamen; der Katalog erkennt den Baukasten nur bei den Verkaufsseiten")]
    public void Verkaufsseite_und_Spesen_getrennt()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var spesen = w.ProgramCatalogInspect(MainWindow.SpesenKey).Ui;
            var a = Names(w, MainWindow.SpesenKey).Where(n => n.StartsWith("sp-", StringComparison.Ordinal)).ToHashSet();
            var verkauf = w.ProgramCatalogInspect(MainWindow.VsKey).Ui;
            var b = Names(w, MainWindow.VsKey);
            Assert.DoesNotContain(spesen, u => u.Contains("Abschnitts-Baukasten", StringComparison.Ordinal));
            Assert.Contains(verkauf, u => u.Contains("Abschnitts-Baukasten", StringComparison.Ordinal));

            Assert.NotEmpty(a);
            Assert.Contains(b, n => n.StartsWith("vs-", StringComparison.Ordinal));
            var gemeinsam = b.Where(a.Contains).ToList();
            Assert.True(gemeinsam.Count == 0, "gleiche Namen: " + string.Join(", ", gemeinsam));
            Assert.DoesNotContain(b, n => n.StartsWith("sp-", StringComparison.Ordinal));
        }
        finally { w.Close(); }
    }
}
