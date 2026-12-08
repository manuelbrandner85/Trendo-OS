using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core.Entwickeln.Doku;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825k: Grenzen für Claude in Erweiterungen und Dokumentation, Zeitgrenzen als Meldung.</summary>
[Collection("Claude")]
public class T0825kPruef_Ui
{
    [AvaloniaFact(DisplayName = "T-0825k Erweiterung: Claude trägt keine Muster über ganze Endungen ein; bei der Person sind sie rot, und die Anleitung nennt denselben Ordner für neue Fassungen")]
    public async Task Endungen()
    {
        const string K = MainWindow.ErwKey; var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, K); d.Edit("x", x => x["wo"] = "liste"); var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "c")); var vorher = d.Data.ToJsonString();
            foreach (var s in new[] { "*.co.uk", "*.com.au", "*.github.io" }) { var r = await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = "seiten", ["wert"] = new JsonArray(s) }, true); Assert.True(r.Failed, s + r.Text); Assert.Equal(vorher, d.Data.ToJsonString()); }
            var gut = await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = "seiten", ["wert"] = new JsonArray("*.beispiel.de") }, true); Assert.False(gut.Failed, gut.Text);
            Assert.Contains("denselben Ordner", Trendo.Core.Entwickeln.Browser.ErwExport.NeueFassung);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825k Doku: Die KI-Sicht nennt weder Name, Titel noch Dateiname eingelesener Seiten, auch nicht in alten Versionen; nach der Freigabe schon")]
    public void Doku_sicht()
    {
        var b = DokuPlan.Beispiel(); b.Name = "GEHEIM Firma"; DokuPlan.Neu(b, "GEHEIM Akte", "", "GEHEIM", "geheim-akte.md", true); DokuPlan.Einfrieren(b, "9.9", "08.12.2026"); var j = DokuPlan.Json(b); var s = MainWindow.DkKiSicht(j); Assert.DoesNotContain("GEHEIM", s.ToJsonString(), StringComparison.OrdinalIgnoreCase); Assert.Null(DokuPlan.Problem(DokuPlan.Lesen(s)));
        j["freigabe"] = true; Assert.Contains("GEHEIM Akte", MainWindow.DkKiSicht(j).ToJsonString()); var eigen = DokuPlan.Beispiel(); Assert.Equal(eigen.Name, DokuPlan.Lesen(MainWindow.DkKiSicht(DokuPlan.Json(eigen))).Name);
    }

    [AvaloniaFact(DisplayName = "T-0825k: Eine Zeitüberschreitung bei einem Muster wird zur Meldung statt zum Absturz")]
    public void Zeitgrenze()
    {
        var (w, _, _) = Ui.Open(); try { Open(w, MainWindow.DokuKey); w.ProgramRun(MainWindow.DokuKey, () => throw new RegexMatchTimeoutException()); Assert.NotEqual("", w.ProgramMessage(MainWindow.DokuKey)); } finally { w.Close(); }
    }
}
