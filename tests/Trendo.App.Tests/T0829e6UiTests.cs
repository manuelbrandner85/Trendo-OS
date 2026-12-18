using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.App.Tests.BueroAusbau_Ui;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0829e5_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0829e6: ein früher bewusst geleertes Feld holt nie still die Vorbelegung der Datei zurück („Formulare ausfüllen“ und Notsicherung in „Trendo PDF“);
/// „Trendo PDF“ schreibt im Kinderprofil nur an freigegebene Orte.</summary>
[Collection("Claude")]
public class T0829e6_Ui
{
    const string K = MainWindow.FoKey;

    [AvaloniaFact(DisplayName = "T-0829e6: altes Dokument mit geleertem kurzen Feldnamen und vorbelegter PDF – Karte beim Öffnen, Meldung beim Speichern, ein Klick leert alle diese Felder")]
    public void Geleert()
    {
        var o = Directory.CreateTempSubdirectory("trendo-ui-e6-").FullName; var (w, d) = Alt(Nest(Path.Combine(o, "vor.pdf"), vorbelegt: "VORBELEGT"), new() { ["ort"] = "", ["plz"] = "89073" });
        try
        {
            foreach (var t in new[] { "ort", "geleert", "kunde.ort", "firma.ort" }) Assert.Contains(t, Hinweis(w)); Assert.Equal("In alle diese Felder übernehmen", V<Button>(w, "fo-namen-ja").Content?.ToString());
            var f = w.FoSave(d, false); foreach (var t in new[] { "geleert", "kunde.ort", "firma.ort" }) Assert.Contains(t, w.ProgramMessage(K)); Assert.Equal("89073", Werte(f)["kunde.plz"]);
            w.Show(K); Settle(); Click(w, "fo-namen-ja"); Settle(); Assert.DoesNotContain(w.GetVisualDescendants().OfType<Border>(), b => b.Name == "fo-namen" && b.IsEffectivelyVisible);
            f = w.FoSave(d, false); Assert.DoesNotContain("geleert", w.ProgramMessage(K)); Assert.Equal(("", "", "89073"), (Werte(f)["kunde.ort"], Werte(f)["firma.ort"], Werte(f)["kunde.plz"]));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e6: gibt es „ort“ und „kunde.ort“ (vorbelegt), meldet ein geleertes altes „ort“, dass „kunde.ort“ wieder die Vorbelegung hat")]
    public void Geleert_nur_eines()
    {
        var o = Directory.CreateTempSubdirectory("trendo-ui-e6-").FullName; var (w, d) = Alt(Nest(Path.Combine(o, "vor.pdf"), true, "VORBELEGT"), new() { ["ort"] = "" });
        try
        {
            foreach (var t in new[] { "geleert", "kunde.ort" }) Assert.Contains(t, Hinweis(w)); w.FoSave(d, false); Assert.Contains("kunde.ort", w.ProgramMessage(K));
            w.Show(K); Settle(); Click(w, "fo-namen-ja"); Settle(); var f = w.FoSave(d, false); Assert.Equal(("", ""), (Werte(f)["ort"], Werte(f)["kunde.ort"]));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e6: ein geleertes altes Feld meldet nichts, wenn die Felder in der Datei ohnehin leer sind")]
    public void Geleert_ohne_vorbelegung()
    {
        var o = Directory.CreateTempSubdirectory("trendo-ui-e6-").FullName; var pdf = Nest(Path.Combine(o, "leer.pdf"));
        var leer = PdfFormular.Fields(pdf).ToDictionary(x => x.Name, x => x.Name == "firma.ort" ? "" : x.Value);
        Assert.Empty(PdfFormular.NichtZugeordnet(leer.Keys, new Dictionary<string, string> { ["ort"] = " " }, true, leer));
        Assert.Single(PdfFormular.NichtZugeordnet(leer.Keys, new Dictionary<string, string> { ["ort"] = "" }, true)); // ohne Werte der Datei: lieber melden
        var (w, _) = Alt(pdf, new() { ["plz"] = "" });
        try { Assert.DoesNotContain(w.GetVisualDescendants().OfType<Border>(), b => b.Name == "fo-namen" && b.IsEffectivelyVisible); }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e6: alte Notsicherung aus „Trendo PDF“ mit geleertem kurzen Feldnamen – Hinweis nennt die Felder mit Vorbelegung, nie still")]
    public void Notsicherung_geleert()
    {
        var o = Directory.CreateTempSubdirectory("trendo-ui-e6-").FullName; var pdf = Path.GetFullPath(Nest(Path.Combine(o, "vor.pdf"), vorbelegt: "VORBELEGT")); var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000;
        try
        {
            w.PdfFormLink.Apply(new JsonObject { ["id"] = pdf, ["feld:ort"] = "", ["feld:plz"] = "89073" }); w.Show("pdf"); Until(() => w.GetVisualDescendants().OfType<TextBox>().Any(t => t.Name == "pdf-field-kunde.plz"), "Formular"); Settle();
            Assert.Equal("89073", V<TextBox>(w, "pdf-field-kunde.plz").Text);
            var h = V<TextBlock>(w, "pdf-form-hinweis").Text!; foreach (var t in new[] { "geleert", "kunde.ort", "firma.ort" }) Assert.Contains(t, h);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e6: „Trendo PDF“ legt im Kinderprofil nichts neben eine Datei außerhalb der Freigabe (Drehen, Anmerkung); Erwachsene wie bisher")]
    public void Kind_neben_der_datei()
    {
        foreach (var kind in new[] { true, false })
        {
            var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
            new UserSettings { Child = kind, Name = kind ? "Kind" : "Erika Muster" }.Save(root);
            var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher(), offline: true), new AppOptions(root, null, 0, true, Isolated: true), new Probe("browser"));
            w.FreigabeConfirm = _ => Task.FromResult(true); w.Show(); Dispatcher.UIThread.RunJobs(); w.Width = 1600; w.Height = 1000;
            try
            {
                var gesperrt = Directory.CreateDirectory(Path.Combine(root, "AppData-Test", "Startmenue", "Autostart")).FullName; // nicht freigegeben (wie RechteKernFix13)
                var pdf = PdfWerkstatt_Ui.TextPdf(Path.Combine(gesperrt, "a.pdf"), ["Seite"]); w.OpenPdf(pdf); w.Show("pdf"); Settle();
                w.Find<Button>("pdf-rot-90").RaiseEvent(new(Button.ClickEvent)); Settle();
                w.PdfSetMode("Highlight"); w.PdfMarkAt(0, new Avalonia.Point(20, 20), new Avalonia.Point(200, 60), 72, ""); Settle(); Assert.Equal(!kind, File.Exists(Path.Combine(gesperrt, "a (Trendo).pdf")));
                Assert.Equal(!kind, File.Exists(Path.Combine(gesperrt, "a-gedreht.pdf")));
                if (kind) Assert.Equal(["a.pdf"], Directory.GetFiles(gesperrt).Select(Path.GetFileName));
            }
            finally { w.Close(); }
        }
    }
}
