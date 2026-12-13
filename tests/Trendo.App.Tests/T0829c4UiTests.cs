using System.Diagnostics;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0829c4: kleine Folgearbeit – Öffnen ohne Stillstand, Zeichenflächen ohne Endlosschleife.
[Collection("Claude")]
public class T0829c4_Ui
{
    const string M = MainWindow.MatheKey;

    static void Zeichne(Control c, double b = 1200) { c.Measure(new Size(b, 800)); c.Arrange(new Rect(0, 0, b, 800)); using var bild = new Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize((int)Math.Max(1, b), 800)); bild.Render(c); }

    // ---------- 3 ----------
    [AvaloniaFact(DisplayName = "T-0829c4 (3) Dokument mit gespeicherter Ableitung von cot(cot(cot(cot(x)))) öffnet sofort; der Graph kommt nach")]
    public void Oeffnen_blockiert_nicht()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Erweitert);
            TimeSpan Oeffne(string f)
            {
                w.ProgramNew(M, "leer"); w.Show(M); Settle(); w.ProgramActive(M)!.Edit("Rechnung", x => x["rechnungen"] = new JsonArray(new JsonObject { ["art"] = "ableiten", ["eingabe"] = f }));
                var uhr = Stopwatch.StartNew(); w.Show(M); return uhr.Elapsed;
            }
            void Warte() { var uhr = Stopwatch.StartNew(); while (w.MhRechnetNoch && uhr.ElapsedMilliseconds < 25_000) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); } Settle(); }

            Oeffne("x^3"); Warte(); Assert.Equal(2, w.Find<GraphView>("mh-graph").Series.Count); Oeffne("sin(x)*x"); Warte();
            var langsam = Stopwatch.StartNew(); Trendo.Core.Calc.Plot(Trendo.Core.Wissen.MatheKern.Rechne(new(Trendo.Core.Wissen.MatheArt.Ableiten, "cot(cot(cot(cot(x))))")).Graph.Split(';')[1], -10, 10, 500); langsam.Stop();
            var dauer = Oeffne("cot(cot(cot(cot(x))))"); Assert.True(dauer < langsam.Elapsed * 0.6, $"Öffnen hält das Fenster {dauer.TotalMilliseconds:0} ms an, der Graph allein braucht {langsam.ElapsedMilliseconds} ms");
            Assert.True(w.MhRechnetNoch); Settle(); Assert.NotNull(w.TryFind<TextBlock>("mh-ergebnis")); Assert.NotNull(w.TryFind<TextBlock>("mh-graph-rechnet"));
            Warte(); var g = w.Find<GraphView>("mh-graph"); Assert.Equal(["f(x)", "f'(x)"], g.Series.Select(s => s.Item1)); Assert.True(g.Series.All(s => s.Item2.Count(p => double.IsFinite(p.Y)) > 400)); Assert.Null(w.TryFind<TextBlock>("mh-graph-rechnet"));
            var nochmal = Stopwatch.StartNew(); w.Show(M); Assert.True(nochmal.Elapsed < langsam.Elapsed * 0.6); Assert.False(w.MhRechnetNoch); Assert.NotNull(w.TryFind<GraphView>("mh-graph"));
        }
        finally { w.Close(); }
    }

    // ---------- 6 ----------
    [AvaloniaTheory(DisplayName = "T-0829c4 (6) Diagramm in der Tabelle: riesige, winzige und gleiche Zahlen werden gezeichnet statt einzufrieren")]
    [InlineData(-1e17, -1e17)] [InlineData(-1e300, -1e300)] [InlineData(1e308, -1e308)] [InlineData(1e300, 3)] [InlineData(1e-320, 0)] [InlineData(0, 0)] [InlineData(-5, -5)] [InlineData(double.NaN, 1)] [InlineData(double.PositiveInfinity, 1)] [InlineData(double.NegativeInfinity, 1)]
    public void Diagramm(double a, double b)
    {
        foreach (var art in Enum.GetValues<ChartKind>()) Zeichne(new SheetChartView(new SheetChart(art, "A1:A2", "Probe"), () => new ChartData(["a", "b"], [("Reihe", [a, b])])));
    }

    [AvaloniaTheory(DisplayName = "T-0829c4 (6) Fräsbahn: weit entfernte, riesige und ungültige Koordinaten werden gezeichnet statt einzufrieren")]
    [InlineData(1e17, 1)] [InlineData(0, 1e9)] [InlineData(0, 1e17)] [InlineData(0, 1e200)] [InlineData(-1e300, 1)] [InlineData(0, 0)] [InlineData(double.NaN, 1)] [InlineData(0, double.PositiveInfinity)]
    public void Fraesbahn(double x, double breite)
    {
        foreach (var iso in new[] { false, true }) foreach (var raum in new[] { (300.0, 300.0, 60.0), (1e12, 1e12, 1.0), (double.NaN, double.PositiveInfinity, 0.0) })
            Zeichne(new CncPathView { Iso = iso, Envelope = raum, Segs = [new CncSeg(x, x, 0, x + breite, x + breite, 5, true, 1, 1), new CncSeg(x + breite, x, 5, x, x + breite, 0, false, 2, 1)] });
        Zeichne(new CncPathView { Envelope = (x, breite, 0) });
    }

    [AvaloniaTheory(DisplayName = "T-0829c4 (6) Wellenform: überlange, winzige und ungültige Längen sowie sehr schmale Fenster werden gezeichnet statt einzufrieren")]
    [InlineData(1e9)] [InlineData(1e17)] [InlineData(1e300)] [InlineData(double.PositiveInfinity)] [InlineData(double.NaN)] [InlineData(1e-300)] [InlineData(0)] [InlineData(-5)] [InlineData(90)] [InlineData(36_000)]
    public void Wellenform(double sekunden)
    {
        foreach (var breite in new[] { 1200.0, 3, 0 }) Zeichne(new WaveView { Seconds = sekunden, Peaks = [(-0.5f, 0.5f), (-0.2f, 0.4f)], SelA = 1, SelB = 2, Playhead = 1 }, breite);
    }
}
