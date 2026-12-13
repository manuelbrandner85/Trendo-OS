using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0829c: Mathe-Helfer und Naturwissenschaft in allen Bedienstilen, hell und dunkel, in zwei Größen und Stufen: nichts ragt aus dem Fenster, die Hauptfläche
/// bleibt groß genug. Mit TRENDO_TEST_BILDER=1 und TRENDO_BILD_ORDNER werden die Seiten zum Ansehen gezeichnet (nie im Repo).
[Collection("Claude")]
public class T0829cAnsicht_Ui
{
    static MainWindow Druecke(MainWindow w, string knopf) { w.Show("settings"); Settle(); if (w.TryFind<Button>(knopf) is null && w.TryFind<Button>("settings-aussehen") is { } a) { a.Press(); Settle(); } w.Find<Button>(knopf).Press(); Settle(); var n = w.ReopenedAs ?? w; Settle(); return n; }

    static void Bild(MainWindow w, string name)
    {
        if (Environment.GetEnvironmentVariable("TRENDO_TEST_BILDER") != "1" || Environment.GetEnvironmentVariable("TRENDO_BILD_ORDNER") is not { Length: > 0 } dir) return;
        for (var i = 0; i < 8; i++) { Settle(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Thread.Sleep(20); }
        Directory.CreateDirectory(dir); w.CaptureRenderedFrame()?.Save(Path.Combine(dir, name + ".png"), new PngBitmapEncoderOptions());
    }

    static void Gross(MainWindow w, string key) { w.Show(key); Settle(); if (w.Windows.Active is { Maximized: false } a) { w.Windows.ToggleMaximize(a.Id); w.Show(key); } Settle(); var sw = System.Diagnostics.Stopwatch.StartNew(); while (w.MhRechnetNoch && sw.ElapsedMilliseconds < 8000) { Settle(); Thread.Sleep(5); } Settle(); }
    static void Enter(MainWindow w, string feld, string text) { var t = w.Find<TextBox>(feld); t.Focus(); t.Text = text; Settle(); t.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = t }); Gross(w, w.CurrentView!); }

    static void Passt(MainWindow w, string flaeche, double minB, double minH)
    {
        var c = w.Find<Control>(flaeche); var r = new Rect(c.TranslatePoint(default, w)!.Value, c.TranslatePoint(new Point(c.Bounds.Width, c.Bounds.Height), w)!.Value); // mit Anzeige-Maßstab
        Assert.True(c.Bounds.Width >= minB && c.Bounds.Height >= minH, $"{flaeche}: {c.Bounds}"); Assert.True(r.X >= 0 && r.Y >= 0 && r.Right <= w.Bounds.Width + 1 && r.Bottom <= w.Bounds.Height + 1, $"{flaeche} ragt heraus: {r} in {w.Bounds.Size}");
    }

    [AvaloniaTheory(DisplayName = "T-0829c Mathe: Arbeitsfläche passt in jedem Bedienstil, hell und dunkel, klein und groß, leer und mit Inhalt")]
    [InlineData("trendo", "dunkel", 1600, 1000, UserLevel.Erweitert)]
    [InlineData("trendo", "hell", 1600, 1000, UserLevel.Erweitert)]
    [InlineData("trendo", "dunkel", 1280, 760, UserLevel.Einfach)]
    [InlineData("trendo", "hell", 1280, 760, UserLevel.Profi)]
    [InlineData("windows", "dunkel", 1600, 1000, UserLevel.Einfach)]
    [InlineData("windows", "hell", 1280, 760, UserLevel.Erweitert)]
    [InlineData("mac", "hell", 1600, 1000, UserLevel.Einfach)]
    [InlineData("linux", "dunkel", 1600, 1000, UserLevel.Profi)]
    public void Mathe(string stil, string thema, int b, int h, int stufe)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.Width = b; w.Height = h; if (stil != "trendo") w = Druecke(w, "style-" + stil); if (thema != "dunkel") w = Druecke(w, "theme-" + thema); w.Width = b; w.Height = h; w.ProgramSetLevel(stufe); w.ProgramBand = false; // Auslieferungszustand: nur Menüleiste
            const string M = MainWindow.MatheKey; var n = $"mathe-{stil}-{thema}-{b}-{stufe}"; w.ProgramNew(M, "leer"); Gross(w, M); Bild(w, n + "-leer"); Passt(w, "mh-flaeche", 380, 300);
            w.ProgramNew(M, "graph"); Gross(w, M); Bild(w, n + "-graph"); Passt(w, "mh-flaeche", 380, 300); Passt(w, "mh-eingabe", 250, 24);
            Enter(w, "mh-eingabe", "f(x) = 1/(x - 2) + a"); Enter(w, "mh-eingabe", "x^2 - 5x + 6 = 0"); Bild(w, n + "-weg"); Passt(w, "mh-flaeche", 380, 300); Assert.NotNull(w.TryFind<TextBlock>("mh-ergebnis"));
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829c Natur: Periodensystem und Rechner passen in jedem Bedienstil, hell und dunkel, klein und groß, leer und mit Inhalt")]
    [InlineData("trendo", "dunkel", 1600, 1000, UserLevel.Erweitert)]
    [InlineData("trendo", "hell", 1600, 1000, UserLevel.Erweitert)]
    [InlineData("trendo", "dunkel", 1280, 760, UserLevel.Einfach)]
    [InlineData("trendo", "hell", 1280, 760, UserLevel.Profi)]
    [InlineData("windows", "dunkel", 1600, 1000, UserLevel.Einfach)]
    [InlineData("windows", "hell", 1280, 760, UserLevel.Erweitert)]
    [InlineData("mac", "hell", 1600, 1000, UserLevel.Einfach)]
    [InlineData("linux", "dunkel", 1600, 1000, UserLevel.Profi)]
    public void Natur(string stil, string thema, int b, int h, int stufe)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.Width = b; w.Height = h; if (stil != "trendo") w = Druecke(w, "style-" + stil); if (thema != "dunkel") w = Druecke(w, "theme-" + thema); w.Width = b; w.Height = h; w.ProgramSetLevel(stufe); w.ProgramBand = false;
            const string N = MainWindow.NaturKey; var n = $"natur-{stil}-{thema}-{b}-{stufe}"; w.ProgramNew(N, "leer"); Gross(w, N); Bild(w, n + "-leer"); Passt(w, "nw-pse", 600, 300);
            foreach (var f in new[] { "zustand", "radius", "gruppe" })
            {
                w.ProgramActive(N)!.Set("faerben", f, "Färbung"); Gross(w, N); Bild(w, n + "-" + f); Passt(w, "nw-bedienung", 200, 40);
                Assert.True(w.Find<Control>("nw-bedienung").Bounds.Bottom <= w.Find<Grid>("nw-pse").RowDefinitions.Take(3).Sum(r => r.ActualHeight) + 1, f + ": Bedienung ragt in die Tabelle");
            }
            w.ProgramNew(N, "chemie"); Gross(w, N); Bild(w, n + "-chemie"); var d = w.ProgramActive(N)!;
            d.Edit("Mengen", x => { x["modus"] = "stoffmengen"; x["stMengen"] = new System.Text.Json.Nodes.JsonObject { ["CH4"] = "16 g", ["O2"] = "32 g" }; }); Gross(w, N); Bild(w, n + "-mengen"); Assert.NotNull(w.TryFind<Grid>("nw-st-zeilen"));
            w.ProgramNew(N, "physik"); Gross(w, N); Bild(w, n + "-physik"); Passt(w, "nw-formeln-karte", 120, 200);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Öffnen: beide Programme bauen Seite und Layout zügig auf (warm, Mittelwert aus 7; Grenze großzügig wegen paralleler Last)")]
    public void Oeffnen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Erweitert); w.ProgramBand = false; var zeilen = new List<string>();
            foreach (var key in new[] { MainWindow.MatheKey, MainWindow.NaturKey })
            {
                w.ProgramNew(key, "leer"); Gross(w, key); var ms = new List<double>();
                for (var i = 0; i < 8; i++) { w.Show("home"); Settle(); var sw = System.Diagnostics.Stopwatch.StartNew(); w.Show(key); Dispatcher.UIThread.RunJobs(); w.UpdateLayout(); ms.Add(sw.Elapsed.TotalMilliseconds); }
                ms.RemoveAt(0); ms.Sort(); zeilen.Add($"{key}: Median {ms[3]:0} ms, {ms[0]:0} bis {ms[^1]:0} ms"); Assert.True(ms[3] < 1500, zeilen[^1]);
            }
            if (Environment.GetEnvironmentVariable("TRENDO_BILD_ORDNER") is { Length: > 0 } o) File.WriteAllLines(Path.Combine(o, "oeffnen.txt"), zeilen);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829c Barrierefreiheit: jedes bedienbare Element beider Arbeitsflächen hat einen vorlesbaren Namen und ist mit der Tastatur erreichbar, in allen Ansichten")]
    [InlineData(UserLevel.Einfach)]
    [InlineData(UserLevel.Profi)]
    public void Namen(int stufe)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(stufe); w.ProgramBand = false; var fehlt = new SortedSet<string>(); var n = 0;
            void Pruefe(string key, string flaeche)
            {
                Gross(w, key);
                foreach (var c in w.Find<Control>(flaeche).GetVisualDescendants().OfType<Control>().Where(c => c is Button or TextBox or ComboBox or Slider or ElementZelle { Geklickt: not null } && c.TemplatedParent is null && c.IsEffectivelyVisible))
                {
                    n++; var name = Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(c).GetName() ?? ""; if (name.Length == 0 && c is Button b) name = string.Join(" ", b.Texte());
                    if (!name.Any(char.IsLetterOrDigit) && name is not ("+" or "−" or "–")) fehlt.Add($"{c.GetType().Name} „{c.Name}“ ohne Namen"); if (!c.Focusable) fehlt.Add($"{c.Name} nicht fokussierbar");
                }
            }
            w.ProgramNew(MainWindow.MatheKey, "gleichungen"); Pruefe(MainWindow.MatheKey, "mh-arbeitsflaeche"); w.ProgramNew(MainWindow.MatheKey, "graph"); Pruefe(MainWindow.MatheKey, "mh-arbeitsflaeche");
            w.ProgramNew(MainWindow.NaturKey, "elemente"); foreach (var m in new[] { "pse", "molmasse", "reaktion", "stoffmengen", "physik", "einheiten" }) { w.ProgramActive(MainWindow.NaturKey)!.Set("modus", m, "Ansicht"); Pruefe(MainWindow.NaturKey, "nw-workspace"); }
            Assert.True(n > 150, n + " Elemente"); Assert.True(fehlt.Count == 0, string.Join("; ", fehlt));
        }
        finally { w.Close(); }
    }
}
