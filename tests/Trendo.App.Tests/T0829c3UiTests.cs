using System.Diagnostics;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0829c3: kleine Runde vor der Veröffentlichung – nur über die Oberfläche geprüft, damit dieselben Tests auf dem alten Stand rot sind.
[Collection("Claude")]
public class T0829c3_Ui
{
    const string M = MainWindow.MatheKey, N = MainWindow.NaturKey;

    static ProgramDocument Oeffne(MainWindow w, string key = M)
    {
        w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Erweitert); w.ProgramNew(key, "leer"); w.Show(key); if (w.Windows.Active is { Maximized: false } a) { w.Windows.ToggleMaximize(a.Id); w.Show(key); } Warte(w); return w.ProgramActive(key)!;
    }
    static void Warte(MainWindow w) { Settle(); var sw = Stopwatch.StartNew(); while (w.MhRechnetNoch && sw.ElapsedMilliseconds < 20000) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); } Settle(); }
    static void Mit(Action<MainWindow> a) { var (w, _, _) = Ui.Open(); try { a(w); } finally { w.Close(); } }
    static void Enter(MainWindow w, string text) { var t = w.Find<TextBox>("mh-eingabe"); t.Focus(); t.Text = text; Settle(); t.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = t }); Warte(w); }
    static void StrgZ(MainWindow w) { w.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, null); w.KeyRelease(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, null); Warte(w); }
    static Button Knopf(MainWindow w, string feld) => w.GetVisualDescendants().OfType<Button>().Single(b => b.Name == feld + "-ganz");

    /// <summary>Bringt einen langen Text in das Feld und liefert, was davon gespeichert ist.</summary>
    static (ProgramDocument D, Func<string> Stand) Lang(MainWindow w, string feld, string text)
    {
        var d = Oeffne(w, feld.StartsWith("nw") ? N : M);
        switch (feld)
        {
            case "mh-eingabe": d.Edit("Lang", x => x["eingabe"] = text); w.Show(M); Warte(w); return (d, () => d.Text("eingabe"));
            case "mh-titel": d.Edit("Lang", x => x["title"] = text); w.Show(M); Warte(w); Auf(); return (d, () => d.Text("title"));
            case "mh-obj-def": Enter(w, "f(x) = x^2"); d.Edit("Lang", x => x["objekte"]![0]!["def"] = text); w.Show(M); Warte(w); if (w.TryFind<TextBox>(feld) is null) { RealClick(w, w.Find<Button>("mh-obj-f")); Warte(w); } return (d, () => d.Data["objekte"]![0]!["def"]!.GetValue<string>());
            case "mh-prop-von": Enter(w, "3x + 7 = 22"); d.Edit("Lang", x => x["rechnungen"]![0]!["von"] = text); w.Show(M); Warte(w); Auf(); return (d, () => d.Data["rechnungen"]![0]!["von"]!.GetValue<string>());
            case "nw-titel": d.Edit("Lang", x => x["title"] = text); w.Show(N); Warte(w); return (d, () => d.Text("title"));
            default: d.Edit("Lang", x => { x["modus"] = "physik"; x["phWerte"] = text; }); w.Show(N); Warte(w); return (d, () => d.Text("phWerte"));
        }
        void Auf() { w.Find<Expander>("mh-blatt-auf").IsExpanded = true; Settle(); }
    }

    // ---------- 2 ----------
    [AvaloniaTheory(DisplayName = "T-0829c3 (2): „neu schreiben“ lässt sich zurücknehmen – mit Strg+Z im Feld, auch nach neuem Text; Wiederholen bringt den neuen Text wieder")]
    [InlineData("mh-eingabe")] [InlineData("mh-titel")] [InlineData("mh-obj-def")] [InlineData("mh-prop-von")] [InlineData("nw-titel")] [InlineData("nw-ph-werte")]
    public void Neu_schreiben_zurueck(string feld) => Mit(w =>
    {
        var lang = "3" + new string(' ', 60_000) + "ENDE"; var (d, stand) = Lang(w, feld, lang); Assert.Equal(lang, stand());
        foreach (var tippen in new[] { "", "7" })
        {
            var b = Knopf(w, feld); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); var t = w.Find<TextBox>(feld); Assert.Equal("", t.Text); Assert.False(t.IsReadOnly); Assert.True(t.IsFocused);
            if (tippen.Length > 0) { w.KeyTextInput(tippen); Settle(); Assert.Equal(tippen, t.Text); if (feld != "mh-obj-def") Assert.Equal(tippen, stand()); }
            for (var i = 0; i < 3 && (stand() != lang || w.Find<TextBox>(feld) == t); i++) StrgZ(w);
            Assert.Equal(lang, stand()); Assert.StartsWith("3  ", w.Find<TextBox>(feld).Text); Assert.True(w.Find<TextBox>(feld).IsReadOnly); if (feld.StartsWith("mh-titel") || feld.StartsWith("mh-prop")) { w.Find<Expander>("mh-blatt-auf").IsExpanded = true; Settle(); }
        }
        Assert.True(d.CanRedo);
    });

    [AvaloniaFact(DisplayName = "T-0829c3 (2): Der Knopf „Rückgängig“ holt den alten Text in der Eingabezeile zurück, „Wiederholen“ den neuen")]
    public void Neu_schreiben_Knopf() => Mit(w =>
    {
        var lang = "3x + 7 = 22" + new string(' ', 60_000) + "ENDE"; var (d, stand) = Lang(w, "mh-eingabe", lang); RealClick(w, Knopf(w, "mh-eingabe")); Settle(); w.KeyTextInput("5x"); Settle(); Assert.Equal("5x", stand());
        w.ProgramRun(M, () => d.Undo()); Warte(w); Assert.Equal(lang, stand()); Assert.StartsWith("3x + 7 = 22", w.Find<TextBox>("mh-eingabe").Text);
        w.ProgramRun(M, () => d.Redo()); Warte(w); Assert.Equal("5x", stand()); Assert.Equal("5x", w.Find<TextBox>("mh-eingabe").Text); w.ProgramRun(M, () => d.Undo()); Warte(w); Assert.Equal(lang, stand());
    });

    [AvaloniaFact(DisplayName = "T-0829c3 (2): Gegenprobe – im gewöhnlichen Feld nimmt Strg+Z weiter die eigene Eingabe zurück, keinen anderen Schritt")]
    public void Gewoehnliches_Feld() => Mit(w =>
    {
        var d = Oeffne(w); Enter(w, "f(x) = x^2"); var t = w.Find<TextBox>("mh-eingabe"); t.Focus(); w.KeyTextInput("5x"); Settle(); StrgZ(w); Assert.Single(d.List("objekte")); Assert.Equal("", w.Find<TextBox>("mh-eingabe").Text ?? "");
    });

    // ---------- Sicherheit: Ausschnitt weit weg oder extrem schmal ----------
    static void Zeichne(Control c) { c.Measure(new Size(1200, 800)); c.Arrange(new Rect(0, 0, 1200, 800)); using var bild = new Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize(1200, 800)); bild.Render(c); }

    [AvaloniaTheory(DisplayName = "T-0829c3 (Sicherheit) Graphfläche lehnt Ausschnitte ab, die für ihre Größenordnung zu schmal oder keine Zahlen sind")]
    [InlineData(1e17, 1e17 + 10, 0, 1)] [InlineData(1000 - 5e-15, 1000 + 5e-15, 0, 1)] [InlineData(9e8, 9e8 + 1e-6, 0, 1)] [InlineData(-1e-8, 1e-8, 9e11, 1)] [InlineData(-5, 5, 9e11, 1e-8)]
    [InlineData(double.NaN, 1, 0, 1)] [InlineData(0, double.PositiveInfinity, 0, 1)] [InlineData(double.NegativeInfinity, 0, 0, 1)] [InlineData(0, 1, double.NaN, 1)] [InlineData(0, 1, 0, double.NaN)] [InlineData(0, 1, 0, double.PositiveInfinity)] [InlineData(1, 0, 0, 1)]
    public void Ausschnitt_ungueltig(double x0, double x1, double y, double skala)
    {
        var b = new PlotBlick(x0, x1, y, skala); Assert.False(b.Gueltig); var v = new FunctionPlotView(); var vorher = v.Blick; v.SetzeBlick(b); Assert.Equal(vorher, v.Blick); Zeichne(v);
    }

    [AvaloniaFact(DisplayName = "T-0829c3 (Sicherheit) Hineinzoomen hält an der Genauigkeitsgrenze an: die Stelle unter dem Mauszeiger bleibt, nichts springt, Herauszoomen geht weiter")]
    public void Zoom_haelt_an()
    {
        foreach (var start in new PlotBlick[] { new(990, 1010, 1e6, 1), new(-10, 10, 0, 1), new(9e8, 9.1e8, -9e11, 1) }) foreach (var art in new[] { 0, 1, 2 })
        {
            var v = new FunctionPlotView(); v.Measure(new Size(1200, 800)); v.Arrange(new Rect(0, 0, 1200, 800)); v.SetzeBlick(start); Assert.Equal(start, v.Blick); var um = new Point(300, 200); var anker = v.Welt(um); var steht = 0;
            for (var i = 0; i < 400; i++)
            {
                var vor = v.Blick; v.Zoom(1.18, um, art == 1, art == 2); if (v.Blick == vor) steht++; else Assert.Equal(0, steht); var p = v.Pixel(anker.X, anker.Y); Assert.True(v.Blick.Gueltig && Math.Abs(p.X - um.X) < 2 && Math.Abs(p.Y - um.Y) < 2, $"{start} {art} nach {i}: {p}");
            }
            Assert.True(steht > 100); Zeichne(v); var eng = v.Blick; v.Zoom(1 / 1.18, um, art == 1, art == 2); Assert.NotEqual(eng, v.Blick);
        }
    }

    [AvaloniaTheory(DisplayName = "T-0829c3 (Sicherheit) Kleiner Graph im Rechenweg und im Rechner: ferne und schmale Bereiche sowie riesige Werte werden gezeichnet statt einzufrieren")]
    [InlineData("x", 1e17, 1e17 + 10)] [InlineData("x", 1000, 1000 + 1e-12)] [InlineData("10^17", -10, 10)] [InlineData("x", -1e300, 1e300)] [InlineData("x^2", 0, 1e-300)]
    public void Kleiner_Graph(string f, double a, double b) { var v = new GraphView(); v.Series.Add((f, Trendo.Core.Calc.Plot(f, a, b))); Zeichne(v); }

    [AvaloniaTheory(DisplayName = "T-0829c3 (Sicherheit) Fremdes Dokument mit fernem, schmalem oder ungültigem Ausschnitt: die Graphfläche öffnet mit einem brauchbaren Bereich")]
    [InlineData("10^17", "10^17+10", "", "")] [InlineData("1000", "1000+10^(-14)", "", "")] [InlineData("-10", "10", "900000000", "900000000.000001")] [InlineData("-10", "10", "NaN", "Infinity")] [InlineData("-10", "10", "1e999", "1e17")] [InlineData("10^400", "1", "", "")]
    public void Fremdes_Dokument(string von, string bis, string x0, string x1) => Mit(w =>
    {
        var d = Oeffne(w); Enter(w, "f(x) = x^2"); Enter(w, "3x + 7 = 22"); d.Edit("Bereich", x => { x["graphVon"] = von; x["graphBis"] = bis; });
        static JsonNode N(string s) => double.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, out var z) && double.IsFinite(z) ? z : s;
        if (x0.Length > 0) d.EditMeta(m => m["graphBlick"] = new JsonObject { ["x0"] = N(x0), ["x1"] = N(x1), ["y"] = 0.0, ["skala"] = 1.0, ["von"] = -10.0, ["bis"] = 10.0 });
        w.Show(M); Warte(w); w.CaptureRenderedFrame(); var v = w.GetVisualDescendants().OfType<FunctionPlotView>().First(); Assert.Equal(new PlotBlick(-10, 10, 0, 1), v.Blick); Zeichne(v);
        var klein = w.GetVisualDescendants().OfType<GraphView>().ToList(); Assert.NotEmpty(klein); foreach (var g in klein) Zeichne(g);
    });

    // ---------- 5 ----------
    [AvaloniaTheory(DisplayName = "T-0829c3 (5): Der Knopf für gekürzte Texte ist klein, verdeckt den Text nicht und liegt nicht in der Mitte")]
    [InlineData("mh-eingabe")] [InlineData("mh-titel")] [InlineData("mh-obj-def")] [InlineData("mh-prop-von")] [InlineData("nw-titel")] [InlineData("nw-ph-werte")]
    public void Knopf_klein(string feld) => Mit(w =>
    {
        foreach (var laenge in new[] { 9_000, 60_000 })
        {
            var lang = "123456789 " + new string('9', laenge); var (d, stand) = Lang(w, feld, lang); var t = w.Find<TextBox>(feld); t.BringIntoView(); Settle(); var b = Knopf(w, feld); var text = t.GetVisualDescendants().OfType<TextPresenter>().Single().GetVisualParent()!;
            Assert.True(b.Bounds.Width is >= 24 and <= 32 && b.Bounds.Height >= 24, $"{feld}: {b.Bounds}"); Assert.True(text.Bounds.Width >= t.Bounds.Width - 60, $"{feld}: Textbreite {text.Bounds.Width} von {t.Bounds.Width}");
            RealClick(w, t); Settle(); Assert.True(t.IsReadOnly); Assert.Equal(lang, stand()); // Klick in die Mitte löst nichts aus
            var name = Avalonia.Automation.AutomationProperties.GetName(b)!; Assert.Contains(laenge > 50_000 ? "neu schreiben" : "ganz bearbeiten", name); Assert.Contains("Stift", ToolTip.GetTip(t) as string); if (Environment.GetEnvironmentVariable("TRENDO_BILD_ORDNER") is { Length: > 0 } o && laenge < 50_000) w.CaptureRenderedFrame()!.Save(Path.Combine(o, "c3-" + feld + ".png"));
        }
    });

    // ---------- 4 und 6 ----------
    [AvaloniaFact(DisplayName = "T-0829c3 (4): floor(x) wird mit einer Meldung abgelehnt, ohne Regler anzulegen; tanh(x) wird gezeichnet")]
    public void Nicht_unterstuetzt() => Mit(w =>
    {
        var d = Oeffne(w); Enter(w, "f(x) = floor(x)"); Assert.DoesNotContain(d.List("objekte"), o => o!["art"]!.GetValue<string>() == "regler"); Assert.Contains(w.GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.Contains("„floor“ wird nicht unterstützt") == true); Assert.Contains("floor", w.Find<TextBox>("mh-eingabe").Text);
        Enter(w, "f(x) = tanh(x)"); Assert.Single(d.List("objekte")); Assert.Contains("x = 0", w.Find<TextBlock>("mh-ablesen").Text);
    });

    [AvaloniaFact(DisplayName = "T-0829c3 (6): Steckbrief und Laborheft nennen Ts und Og „vorhergesagt“, Chlor nicht")]
    public void Vorhergesagt() => Mit(w =>
    {
        Oeffne(w, N); foreach (var (s, soll) in new[] { ("Ts", "Halogen (vorhergesagt)"), ("Og", "Edelgas (vorhergesagt)"), ("Cl", "Halogen") }) { var b = w.Find<Button>("nw-el-" + s); b.BringIntoView(); Settle(); RealClick(w, b); Warte(w); Assert.Equal(soll, w.Find<TextBlock>("nw-el-kategorie").Text); }
    });
}
