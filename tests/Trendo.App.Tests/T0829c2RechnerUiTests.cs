using System.Diagnostics;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Trendo.Core.Wissen;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0829c2: Untersuchung der Kurven im Hintergrund (PlotRechner) – Abbruch, gemeinsame Zeitgrenze, Sprungstellen und Bild speichern.
[Collection("Claude")]
public class T0829c2Rechner_Ui
{
    const string M = MainWindow.MatheKey;
    static string Schwer(int nr) => string.Join("*", Enumerable.Range(1, 90).Select(i => $"(x^2-{i + nr},1)"));
    static void Bis(Func<bool> ok, int ms = 30000) { var sw = Stopwatch.StartNew(); while (!ok() && sw.ElapsedMilliseconds < ms) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); } Assert.True(ok(), "Zustand nicht erreicht"); }
    static FunctionPlotView Plot(MainWindow w) => w.Find<FunctionPlotView>("mh-flaeche");
    static void Mit(Action<MainWindow, string> a) { var (w, _, root) = Ui.Open(); try { w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Erweitert); a(w, root); } finally { w.Close(); } }
    static ProgramDocument Neu(MainWindow w, int anzahl, int start)
    {
        w.ProgramNew(M, "leer"); var d = w.ProgramActive(M)!;
        d.Edit("Viele", x => x["objekte"] = new JsonArray([.. Enumerable.Range(0, anzahl).Select(i => (JsonNode)new JsonObject { ["name"] = "f_" + (i + 1), ["art"] = "funktion", ["def"] = Schwer(start + i), ["farbe"] = i % 6, ["sichtbar"] = true })])); w.Show(M); Settle0(); return d;
    }
    static void Settle0() { for (var i = 0; i < 3; i++) Dispatcher.UIThread.RunJobs(DispatcherPriority.Render); }

    [AvaloniaTheory(DisplayName = "T-0829c2 (2): Der Linienzug der Kurve ist an Sprungstelle und Polstelle unterbrochen")]
    [InlineData("|x-2,3|/(x-2,3)", 2.3), InlineData("atan(1/x)", 0), InlineData("atan(1/(x-2,37))", 2.37), InlineData("1/(1+e^(1/x))", 0), InlineData("3/(1+e^(1/(x-1,23)))", 1.23), InlineData("|x|/x", 0), InlineData("1/(x-1,7)", 1.7)]
    public void Linienzug_unterbrochen(string def, double x0)
    {
        var w = new GraphWelt([new GraphObjekt("f", "funktion", def)])["f"]; var b = PlotRechner.Bild(new Kurvenauftrag("f", w.Term!, w.F!), new PlotBlick(-10, 10, 0, 1), 1200);
        var durch = Enumerable.Range(1, b.Xs.Length - 1).Where(i => double.IsFinite(b.Ys[i - 1]) && double.IsFinite(b.Ys[i]) && b.Xs[i - 1] < x0 && b.Xs[i] > x0).ToList();
        Assert.Empty(durch); Assert.Contains(Enumerable.Range(0, b.Xs.Length), i => b.Xs[i] < x0 && double.IsFinite(b.Ys[i])); Assert.Contains(Enumerable.Range(0, b.Xs.Length), i => b.Xs[i] > x0 && double.IsFinite(b.Ys[i]));
    }

    [Fact(DisplayName = "T-0829c2 (2): Ausdünnen der Linie – kein Punkt liegt mehr als 0,1 Pixel neben der gezeichneten Linie, Gerades wird trotzdem kurz")]
    public void Ausduennen_bleibt_genau()
    {
        foreach (var f in new Func<double, double>[] { x => 100 * Math.Atan(1 / (x / 40 + 0.01)), x => x * x / 300, x => 200 * Math.Sin(x / 3), x => x % 50 < 1 ? 300 : 0 })
        {
            var p = Enumerable.Range(0, 1600).Select(i => new Avalonia.Point(i / 2.0, f(i / 2.0))).ToList(); var r = PlotRechner.Ausduennen(p); var k = 0; Assert.Equal(p[0], r[0]); Assert.Equal(p[^1], r[^1]);
            foreach (var q in p) { while (r[k + 1].X < q.X) k++; var d = r[k + 1] - r[k]; Assert.True(Math.Abs(d.X * (q.Y - r[k].Y) - d.Y * (q.X - r[k].X)) / Math.Sqrt(d.X * d.X + d.Y * d.Y) <= 0.1001, $"{q}"); }
        }
        Assert.InRange(PlotRechner.Ausduennen([.. Enumerable.Range(0, 1600).Select(i => new Avalonia.Point(i / 2.0, i * 0.3))]).Count, 2, 30);
    }

    [AvaloniaFact(DisplayName = "T-0829c2 (5): Reicht die gemeinsame Zeit nicht, steht das auf der Graphfläche und in der Liste – alle Kurven bleiben da")]
    public void Zeitgrenze_wird_gemeldet() => Mit((w, _) =>
    {
        var alt = PlotRechner.Zeit;
        try
        {
            PlotRechner.Zeit = TimeSpan.FromMilliseconds(40); var d = Neu(w, 20, 2000); Bis(() => !w.MhRechnetNoch); w.MhWaehleObjekt(d, "f_2"); Settle(); Bis(() => !w.MhRechnetNoch); Settle();
            Assert.StartsWith("Nicht alles untersucht", Plot(w).Hinweis); Assert.Contains("Nicht alles untersucht", w.Find<TextBlock>("mh-ablesen").Text!); Assert.Equal(20, Plot(w).Objekte.Count);
        }
        finally { PlotRechner.Zeit = alt; }
    });

    [AvaloniaFact(DisplayName = "T-0829c2 (5): Dokument schließen und Dokumentwechsel brechen die Untersuchung ab; sie landet nie im anderen Dokument")]
    public void Schliessen_bricht_ab() => Mit((w, _) =>
    {
        Neu(w, 30, 3000); var alt = Plot(w); Assert.True(alt.Rechnet); w.ProgramClose(M, 0); w.ProgramNew(M, "leer"); w.Show(M); Settle(); Assert.False(alt.Rechnet); Assert.Empty(Plot(w).Objekte); Assert.Empty(Plot(w).Stellen);
        var d = Neu(w, 30, 4000); alt = Plot(w); Assert.True(alt.Rechnet); w.ProgramNew(M, "leer"); w.Show(M); Settle(); Assert.False(alt.Rechnet); Assert.Empty(Plot(w).Objekte); Assert.Contains(d, w.ProgramDocs(M));
    });

    [AvaloniaFact(DisplayName = "T-0829c2 (5): „Graph als Bild speichern“ wartet auf die Untersuchung; geschlossenes Dokument: kein Bild, keine Meldung; leere Fläche: verständliche Meldung")]
    public void Bild_speichern() => Mit((w, root) =>
    {
        int Bilder() => Directory.GetFiles(root, "*Graph*.png", SearchOption.AllDirectories).Length;
        w.ProgramNew(M, "leer"); w.Show(M); Settle(); w.ProgramRun(M, () => w.MhBildSpeichern(w.ProgramActive(M)!)); Settle(); Assert.Contains("noch nichts zu sehen", w.ProgramMessage(M)); Assert.Equal(0, Bilder());
        var d = Neu(w, 20, 5000); w.ProgramRun(M, () => w.MhBildSpeichern(d)); Assert.Contains("Untersucht die Kurven", w.ProgramMessage(M)); Assert.Equal(0, Bilder()); Bis(() => Bilder() == 1 && !w.MhRechnetNoch); Settle(); Assert.StartsWith("Exportiert: ", w.ProgramMessage(M));
        d = Neu(w, 20, 6000); w.ProgramRun(M, () => w.MhBildSpeichern(d)); w.ProgramClose(M, w.ProgramDocs(M).ToList().IndexOf(d)); w.Show(M); Bis(() => !w.MhRechnetNoch); Settle(); Assert.Equal(1, Bilder()); Assert.DoesNotContain("Untersucht", w.ProgramMessage(M));
    });
}
