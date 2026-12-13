using System.Diagnostics;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0829c2: Nachbesserungen an Mathe-Helfer und Naturwissenschaft – nur über die Oberfläche geprüft, damit dieselben Tests auf dem alten Stand rot sind.
[Collection("Claude")]
public class T0829c2_Ui
{
    const string M = MainWindow.MatheKey, N = MainWindow.NaturKey;

    static ProgramDocument Oeffne(MainWindow w, string key = M, string tpl = "leer")
    {
        w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Erweitert); w.ProgramNew(key, tpl); w.Show(key); if (w.Windows.Active is { Maximized: false } a) { w.Windows.ToggleMaximize(a.Id); w.Show(key); } Warte(w); return w.ProgramActive(key)!;
    }
    static void Bis(Func<bool> ok, int ms = 20000) { var sw = Stopwatch.StartNew(); while (!ok() && sw.ElapsedMilliseconds < ms) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); } Assert.True(ok(), "Zustand nicht erreicht"); }
    static void Warte(MainWindow w) { Settle(); Bis(() => !w.MhRechnetNoch); Settle(); }
    static void Klick(MainWindow w, string name) { w.Find<Button>(name).BringIntoView(); Settle(); RealClick(w, w.Find<Button>(name)); Warte(w); }
    static void Enter(MainWindow w, string text, string feld = "mh-eingabe") { var t = w.Find<TextBox>(feld); t.Focus(); t.Text = text; Settle(); t.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = t }); Warte(w); }
    static FunctionPlotView Plot(MainWindow w) => w.Find<FunctionPlotView>("mh-flaeche");
    static void Mit(Action<MainWindow, string> a) { var (w, _, root) = Ui.Open(); try { a(w, root); } finally { w.Close(); } }
    static void Tippe(MainWindow w, TextBox t, string zeichen) { t.BringIntoView(); Settle(); t.Focus(); t.CaretIndex = 0; w.KeyTextInput(zeichen); Settle(); }
    static bool Bilder => Environment.GetEnvironmentVariable("TRENDO_TEST_BILDER") == "1";

    // ---------- 2: keine falsche senkrechte Linie ----------
    [AvaloniaTheory(DisplayName = "T-0829c2 (2): An einer Sprungstelle steht keine senkrechte Verbindungslinie, und der Sprung wird abgelesen (braucht echtes Zeichnen)")]
    [InlineData("|x-2,3|/(x-2,3)", 2.3), InlineData("atan(1/(x-2,37))", 2.37), InlineData("3/(1+e^(1/(x-1,23)))", 1.23)]
    public void Sprung_ohne_Linie(string f, double x0) => Mit((w, _) =>
    {
        var d = Oeffne(w); Enter(w, "f(x) = " + f); Settle(); var abgelesen = w.Find<TextBlock>("mh-ablesen").Text!; if (!Bilder) { Assert.Contains("Sprungstelle", abgelesen); return; }
        var p = Plot(w); p.SetzeBlick(new PlotBlick(x0 - 5, x0 + 5, 0, 1)); Warte(w); var von = p.TranslatePoint(p.Pixel(x0 - 0.06, 0.5), w)!.Value; var bis = p.TranslatePoint(p.Pixel(x0 + 0.06, 0.2), w)!.Value; var farbe = p.Objekte.Single().Farbe;
        Assert.Equal(0, Treffer(w, new Rect(von, bis), farbe)); Assert.Contains("Sprungstelle", abgelesen); // zwischen den beiden Ästen ist nichts in Kurvenfarbe
        Assert.True(Treffer(w, new Rect(p.TranslatePoint(new Point(2, 2), w)!.Value, p.TranslatePoint(new Point(p.Bounds.Width - 2, p.Bounds.Height - 2), w)!.Value), farbe) > 200); // Gegenkontrolle: die Kurve selbst wird erkannt
    });
    static int Treffer(MainWindow w, Rect r, Color c)
    {
        using var bild = w.CaptureRenderedFrame()!; using var fb = new WriteableBitmap(bild.PixelSize, bild.Dpi, PixelFormat.Bgra8888, AlphaFormat.Premul); using var l = fb.Lock(); bild.CopyPixels(new PixelRect(bild.PixelSize), l.Address, l.RowBytes * bild.PixelSize.Height, l.RowBytes);
        var n = 0; var b = new byte[4]; for (var y = (int)r.Y; y <= (int)r.Bottom; y++) for (var x = (int)r.X; x <= (int)r.Right; x++) { System.Runtime.InteropServices.Marshal.Copy(l.Address + y * l.RowBytes + x * 4, b, 0, 4); var (rot, blau) = bild.Format == PixelFormat.Rgba8888 ? (b[0], b[2]) : (b[2], b[0]); if (Math.Abs(rot - c.R) + Math.Abs(b[1] - c.G) + Math.Abs(blau - c.B) < 90) n++; }
        return n;
    }

    [AvaloniaFact(DisplayName = "T-0829c2 (2): Gekrümmte Kurven sind rund, nicht eckig – die Linie liegt überall auf der Funktion (braucht echtes Zeichnen)")]
    public void Kurve_ist_rund() => Mit((w, _) =>
    {
        Oeffne(w); Enter(w, "f(x) = atan(1/(x-2,37))"); Klick(w, "mh-objekt-zu"); if (!Bilder) return; // die Abtastung selbst prüft T0829c2Rechner_Ui
        var p = Plot(w); var farbe = p.Objekte.Single().Farbe; for (var i = 0; i < 4; i++) p.Zoom(1.25, p.Pixel(2.37, 0)); Warte(w);
        var daneben = new List<string>(); for (var x = p.Blick.X0 + 0.2; x < p.Blick.X1 - 0.2; x += 0.05)
        {
            if (Math.Abs(x - 2.37) < 0.2) continue; var soll = p.TranslatePoint(p.Pixel(x, Math.Atan(1 / (x - 2.37))), w)!.Value; if (Treffer(w, new Rect(soll.X - 0.5, soll.Y - 0.5, 1, 1), farbe) == 0) daneben.Add($"x = {x:0.00}");
        }
        Assert.True(daneben.Count == 0, string.Join("; ", daneben));
    });

    // ---------- 3: Wert an einer Stelle ----------
    [AvaloniaTheory(DisplayName = "T-0829c2 (3): „Wert an einer Stelle“ sagt „nicht definiert“, wo die Funktion nicht definiert ist")]
    [InlineData("atan(1/x)", "0"), InlineData("1/ln(x)", "0"), InlineData("1/ln(x)", "1"), InlineData("1/(1+e^(1/x))", "0"), InlineData("e^(-1/x)", "0"), InlineData("1/(1-e^(1/x))", "0"), InlineData("x^(1/x)", "0"), InlineData("(1+1/x)^x", "0")]
    public void Wert_nicht_definiert(string f, string x) => Mit((w, _) => { Oeffne(w); Enter(w, "f(x) = " + f); w.Find<TextBox>("mh-obj-x").Text = x; Settle(); Assert.Contains("nicht definiert", w.Find<TextBlock>("mh-obj-fx").Text!); });

    // ---------- 5: nie einfrieren ----------
    // Rechenzeit des Oberflächen-Threads statt der Uhr: sonst misst der Test auf einem ausgelasteten Rechner die anderen Programme mit
    [System.Runtime.InteropServices.DllImport("kernel32")] static extern IntPtr GetCurrentThread();
    [System.Runtime.InteropServices.DllImport("kernel32")] static extern bool GetThreadTimes(IntPtr faden, out long start, out long ende, out long kern, out long nutzer);
    static double Faden() => OperatingSystem.IsWindows() && GetThreadTimes(GetCurrentThread(), out _, out _, out var k, out var n) ? (k + n) / 1e4 : Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency;
    static string Schwer(int nr) => string.Join("*", Enumerable.Range(1, 90).Select(i => $"(x^2-{i + nr},1)"));
    [AvaloniaTheory(DisplayName = "T-0829c2 (5): Viele schwere Funktionen – Öffnen, Auswählen und Zoomen halten die Oberfläche höchstens 200 ms am Stück an")]
    [InlineData(5), InlineData(60)]
    public void Nie_einfrieren(int anzahl) => Mit((w, _) =>
    {
        // Aufwärmen mit einem kleinen Blatt (Übersetzung des Programmcodes beim ersten Mal gehört nicht zur Messung)
        var klein = Oeffne(w, tpl: "graph"); for (var i = 0; i < 6; i++) { w.MhWaehleObjekt(klein, i % 2 == 0 ? "f" : null); Warte(w); Plot(w).Zoom(1.1, new Point(200, 200)); Warte(w); }
        // Jeder Handgriff mehrmals, jedes Mal mit neuen Funktionen (nichts im Zwischenspeicher). Es zählt der beste Lauf: was die Oberfläche wirklich aufhält, hält sie jedes Mal auf,
        // ein einzelner Ausreißer kommt von anderen Programmen auf demselben Rechner.
        var best = new Dictionary<string, double>(); var bericht = new List<string>(); var laeufe = anzahl > 5 ? 6 : 4; var namen = Enumerable.Range(0, anzahl).Select(i => "f_" + (i + 1)).ToList();
        for (var lauf = 0; lauf < laeufe; lauf++)
        {
            w.ProgramNew(M, "leer"); Settle(); var d = w.ProgramActive(M)!; var start = lauf * 100;
            d.Edit("Viele", x => x["objekte"] = new JsonArray([.. namen.Select((n, i) => (JsonNode)new JsonObject { ["name"] = n, ["art"] = "funktion", ["def"] = Schwer(i + start), ["farbe"] = i % 6, ["sichtbar"] = true })]));
            Messen("Öffnen", () => w.Show(M)); Messen("Auswählen", () => w.MhWaehleObjekt(d, namen[2])); Messen("Zoomen", () => Plot(w).Zoom(1.25, new Point(200, 200))); Messen("Verkleinern", () => Plot(w).Zoom(0.6, new Point(200, 200)));
            Assert.Contains(w.Find<TextBlock>("mh-ablesen").Text!, t => t is 'N' or 'S'); Assert.Equal(anzahl, Plot(w).Objekte.Count);
        }
        // Ohne echtes Zeichnen fehlen der Ersatzschrift „²“, „·“ und „−“; Avalonia sucht dann für jedes Vorkommen eine andere Schrift. Das gibt es im Programm nicht, deshalb gelten die 200 ms mit echten Schriften (TRENDO_TEST_BILDER=1)
        var grenze = Bilder ? 200 : 600; Assert.True(best.Values.All(x => x <= grenze), string.Join("; ", bericht));
        void Messen(string was, Action a)
        {
            // Ein Fühler reiht sich immer wieder hinten ein: der Abstand zwischen zwei Läufen ist die Zeit, in der die Oberfläche auf nichts anderes reagieren könnte
            double laengste = 0, uhr = 0; var ende = Stopwatch.StartNew(); var sw = Stopwatch.StartNew(); var f0 = Faden(); void Merken() { laengste = Math.Max(laengste, Faden() - f0); uhr = Math.Max(uhr, sw.Elapsed.TotalMilliseconds); Neu(); } void Neu() { f0 = Faden(); sw.Restart(); }
            a();
            do { var rest = 150; void Fuehler() { Merken(); if (--rest > 0) Dispatcher.UIThread.Post(Fuehler, DispatcherPriority.Background); } Dispatcher.UIThread.Post(Fuehler, DispatcherPriority.Background); Dispatcher.UIThread.RunJobs(); Merken(); Thread.Sleep(1); Neu(); } while (w.MhRechnetNoch && ende.ElapsedMilliseconds < 60000);
            best[was] = Math.Min(best.GetValueOrDefault(was, double.MaxValue), laengste); bericht.Add($"{was}: {laengste:0} ms Rechenzeit ({uhr:0} ms Uhr), fertig nach {ende.ElapsedMilliseconds} ms");
            if (Environment.GetEnvironmentVariable("TRENDO_T0829C2_ZEIT") is { Length: > 0 } f) File.AppendAllText(f, $"{anzahl}: {bericht[^1]}\n");
        }
    });

    // ---------- 6: Kontrast ----------
    static (double Wert, string Text) Kontrast(TextBlock p)
    {
        var weg = p.GetVisualAncestors().OfType<Visual>().ToList(); weg.Reverse(); var c = Avalonia.Media.Colors.Black;
        static Color Ueber(Color unten, Color oben, double a) { a *= oben.A / 255.0; byte X(byte u, byte o) => (byte)Math.Round(u + (o - u) * a); return Color.FromRgb(X(unten.R, oben.R), X(unten.G, oben.G), X(unten.B, oben.B)); }
        foreach (var v in weg)
        {
            var f = v switch { Border b => b.Background, Panel q => q.Background, Avalonia.Controls.Presenters.ContentPresenter q => q.Background, Window f0 => f0.Background, _ => null };
            if (f is ISolidColorBrush s0) c = Ueber(c, s0.Color, s0.Opacity); else if (f is IGradientBrush g) c = Ueber(c, g.GradientStops[0].Color, g.Opacity);
        }
        var o = p.Opacity; foreach (var v in weg) o *= v.Opacity; var s = Ueber(c, ((ISolidColorBrush)p.Foreground!).Color, o * p.Foreground.Opacity); static string H(Color x) => $"#{x.R:X2}{x.G:X2}{x.B:X2}"; var k = A11y.Contrast(H(s), H(c)); return (k, $"„{p.Text}“ {H(s)} auf {H(c)} = {k:0.00}:1");
    }
    [AvaloniaTheory(DisplayName = "T-0829c2 (6): Laborheft- und Rechnungsliste sind in jedem Stil mit mindestens 4,5:1 lesbar – auch gewählt und beim Darüberfahren")]
    [InlineData("trendo", "dunkel"), InlineData("windows", "dunkel"), InlineData("mac", "dunkel"), InlineData("gnome", "dunkel"), InlineData("daw", "dunkel"), InlineData("trendo", "hell"), InlineData("windows", "hell"), InlineData("mac", "hell"), InlineData("gnome", "hell"), InlineData("daw", "hell"), InlineData("trendo", "kontrast"), InlineData("windows", "kontrast"), InlineData("mac", "kontrast"), InlineData("gnome", "kontrast"), InlineData("daw", "kontrast")]
    public void Listen_lesbar(string stil, string design)
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root); var s = UserSettings.Load(root); (s.SetupDone, s.Style, s.Theme) = (true, stil, design); s.Save(root); var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher()), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = 1600, Height = 1000 };
        try
        {
            w.Show(); Settle(); var schlecht = new List<string>(); var n = 0;
            void Pruefen(string key, string tpl, string zeile, int anzahl)
            {
                Oeffne(w, key, tpl);
                for (var i = 0; i < anzahl; i++) foreach (var drueber in new[] { false, true })
                    {
                        var b = w.Find<Button>(zeile + i); b.BringIntoView(); Settle(); w.MouseMove(drueber ? b.TranslatePoint(new Point(b.Bounds.Width / 2, b.Bounds.Height / 2), w)!.Value : new Point(3, 3)); Settle(); if (drueber) Bis(() => b.IsPointerOver, 3000);
                        foreach (var t in b.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Text?.Length > 0)) { n++; var k = Kontrast(t); if (k.Wert < 4.5) schlecht.Add($"{stil}/{design} {zeile}{i}{(drueber ? " drüber" : "")}: {k.Text}"); }
                    }
            }
            Pruefen(N, "physik", "nw-heft-", 3); Pruefen(M, "gleichungen", "mh-zeile-", 3); Assert.True(n >= 24); Assert.True(schlecht.Count == 0, string.Join("; ", schlecht));
        }
        finally { w.Close(); s.Style = "trendo"; s.Theme = "dunkel"; s.Save(root); new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher()), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")).Close(); }
    }

    // ---------- 7: Meldungen je Dokument ----------
    [AvaloniaFact(DisplayName = "T-0829c2 (7): Foto- und Rechenergebnis von A erscheinen nie in B; zurück in A stehen sie dort")]
    public async Task Meldung_bleibt_beim_Dokument()
    {
        var (w, _, root) = Ui.Open(); var tor = new TaskCompletionSource<(bool, string, string)>(); var foto = Path.Combine(root, "foto.png"); File.WriteAllBytes(foto, [1]);
        try
        {
            MainWindow.MhOcrFuerTests = _ => tor.Task; Oeffne(w); var a = w.ProgramActive(M)!; var lesen = w.MhFotoAsync(a, foto); Settle(); Assert.Contains("Liest das Foto", w.ProgramMessage(M));
            w.ProgramNew(M, "leer"); w.Show(M); Settle(); Assert.DoesNotContain("Foto", w.ProgramMessage(M)); tor.SetResult((true, "3x + 7 = 22", "")); await lesen; Settle();
            Assert.DoesNotContain("erkannt", w.ProgramMessage(M)); Assert.Null(w.TryFind<Button>("mh-foto-0")); Klick(w, "prog-tab-0"); Assert.Contains("1 Zeile(n) erkannt", w.ProgramMessage(M)); Assert.NotNull(w.Find<Button>("mh-foto-0"));
            Enter(w, "3x + 9 = 24"); Assert.Contains("x = 5", w.ProgramMessage(M)); Klick(w, "prog-tab-1"); Assert.DoesNotContain("x = 5", w.ProgramMessage(M)); Klick(w, "prog-tab-0"); Assert.Contains("x = 5", w.ProgramMessage(M));
        }
        finally { MainWindow.MhOcrFuerTests = null; w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829c2 (7): Schließt man das Dokument beim Foto-Lesen, bleibt „Liest das Foto …“ nicht stehen")]
    [InlineData(false), InlineData(true)]
    public async Task Foto_Dokument_zu(bool zweites)
    {
        var (w, _, root) = Ui.Open(); var tor = new TaskCompletionSource<(bool, string, string)>(); var foto = Path.Combine(root, "foto.png"); File.WriteAllBytes(foto, [1]);
        try
        {
            MainWindow.MhOcrFuerTests = _ => tor.Task; if (zweites) Oeffne(w); Oeffne(w); var a = w.ProgramActive(M)!; var i = zweites ? 1 : 0; var lesen = w.MhFotoAsync(a, foto); Settle();
            w.ProgramClose(M, i); w.Show(M); Settle(); Assert.DoesNotContain("Foto", w.ProgramMessage(M)); tor.SetResult((true, "3x + 7 = 22", "")); await lesen; Settle(); Assert.DoesNotContain("Foto", w.ProgramMessage(M)); Assert.DoesNotContain("erkannt", w.ProgramMessage(M));
        }
        finally { MainWindow.MhOcrFuerTests = null; w.Close(); }
    }

    // ---------- 11: mehrdeutiger Punkt ----------
    [AvaloniaFact(DisplayName = "T-0829c2 (11): Statistik „1.000; 2.000“ sagt, wie gelesen wurde; ein Klick nimmt die andere Lesart")]
    public void Punkt_Statistik() => Mit((w, _) =>
    {
        var d = Oeffne(w); Klick(w, "mh-art-statistik"); Enter(w, "1.000; 2.000"); Assert.Contains("als 1", w.Find<TextBlock>("mh-lesart-satz").Text!); Klick(w, "mh-lesart-knopf");
        Assert.Equal("1000; 2000", (string?)d.List("rechnungen")[0]!["eingabe"]); Assert.Contains("1500", w.Find<TextBlock>("mh-ergebnis").Text!.Replace(".", "")); Assert.False(w.TryFind<Control>("mh-lesart")?.IsVisible ?? false); d.Undo(); Assert.Equal("1.000; 2.000", (string?)d.List("rechnungen")[0]!["eingabe"]);
    });
    [AvaloniaFact(DisplayName = "T-0829c2 (11): „1.000 g“ bei Stoffmengen, Einheiten und Physik: sichtbar erklärt, ein Klick für die andere Lesart")]
    public void Punkt_Natur() => Mit((w, _) =>
    {
        var d = Oeffne(w, N); d.Edit("Vorbereiten", x => { x["modus"] = "stoffmengen"; x["rxEingabe"] = "CH4 + O2 -> CO2 + H2O"; x["stMengen"] = new JsonObject { ["CH4"] = "1.000 g" }; }); w.Show(N); Settle();
        Assert.Contains("als 1", w.Find<TextBlock>("nw-st-lesart-satz").Text!); Klick(w, "nw-st-lesart-knopf"); Assert.Equal("1000 g", (string?)d.Data["stMengen"]!["CH4"]);
        d.Edit("Vorbereiten", x => { x["modus"] = "einheiten"; x["einEingabe"] = "1.000 g in kg"; }); w.Show(N); Settle(); Klick(w, "nw-ein-lesart-knopf"); Assert.Equal("1000 g in kg", d.Text("einEingabe")); Assert.Contains("1 kg", w.Find<TextBlock>("nw-ein-live-wert").Text!);
        d.Edit("Vorbereiten", x => { x["modus"] = "physik"; x["phWerte"] = "h = 1.000 m"; }); w.Show(N); Settle(); Klick(w, "nw-ph-lesart-knopf"); Assert.Equal("h = 1000 m", d.Text("phWerte"));
        d.Edit("Vorbereiten", x => x["eintraege"] = new JsonArray(new JsonObject { ["art"] = "einheiten", ["eingabe"] = "1.000 g in kg" })); w.Show(N); Settle(); Klick(w, "nw-heft-lesart-knopf"); Assert.Equal("1000 g in kg", (string?)d.List("eintraege")[0]!["eingabe"]);
    });

    // ---------- 10: Vorhergesagtes ist gekennzeichnet ----------
    [AvaloniaFact(DisplayName = "T-0829c2 (10): Vorhergesagte Werte tragen im Periodensystem einen Stern mit Erklärung, gemessene nicht")]
    public void Vorhergesagt_mit_Stern() => Mit((w, _) =>
    {
        Oeffne(w, N); string Feld(string s) => w.GetVisualDescendants().OfType<ElementZelle>().First(z => z.Element.Symbol == s).Unten; void Nach(string l) { w.Find<ComboBox>("nw-faerben").SelectedItem = l; Settle(); }
        Nach("Elektronegativität"); Assert.EndsWith("*", Feld("Am")); Assert.EndsWith("*", Feld("No")); Assert.Equal("1,83", Feld("Fe")); Assert.Contains(w.GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.Contains("* vorhergesagt oder geschätzt") == true);
        Nach("Ionisierungsenergie (erste)"); Assert.EndsWith("*", Feld("Fm")); Assert.EndsWith("*", Feld("Md")); Assert.DoesNotContain("*", Feld("Es")); Nach("Atommasse"); Assert.EndsWith("*", Feld("Tc")); Assert.DoesNotContain("*", Feld("U"));
    });

    // ---------- Datenverlust bei langen Texten ----------
    [AvaloniaFact(DisplayName = "T-0829c2: Ein getipptes Zeichen in einem gekürzt gezeigten Text verwirft den Rest nicht; „ganz bearbeiten“ lädt alles")]
    public void Langer_Text_bleibt() => Mit((w, _) =>
    {
        var lang = "3x + 7 = 22" + new string(' ', 4000) + "ENDE"; var d = Oeffne(w); d.Edit("Lang", x => x["eingabe"] = lang); w.Show(M); Settle(); Tippe(w, w.Find<TextBox>("mh-eingabe"), "9"); Assert.EndsWith("ENDE", d.Text("eingabe"));
        var ganz = w.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "mh-eingabe-ganz"); ganz.BringIntoView(); Settle(); RealClick(w, ganz); Settle(); Assert.Equal(lang, w.Find<TextBox>("mh-eingabe").Text); Tippe(w, w.Find<TextBox>("mh-eingabe"), "1"); w.ProgramRun(M, () => { }); Assert.EndsWith("ENDE", d.Text("eingabe"));
        var titel = new string('T', 900) + "ENDE"; d = Oeffne(w, N); d.Edit("Lang", x => x["title"] = titel); w.Show(N); Settle(); Tippe(w, w.Find<TextBox>("nw-titel"), "9"); Assert.Equal(titel, d.Text("title"));
        var werte = "h = 20 m; " + new string(' ', 4500) + "ENDE"; d.Edit("Lang", x => { x["modus"] = "physik"; x["phWerte"] = werte; }); w.Show(N); Settle(); Tippe(w, w.Find<TextBox>("nw-ph-werte"), "9"); Assert.Equal(werte, d.Text("phWerte"));
    });

    // ---------- Beschädigte Einträge ----------
    [AvaloniaFact(DisplayName = "T-0829c2: null und Fremdes in „rechnungen“ und „eintraege“ werden als beschädigt gemeldet; die Arbeitsfläche bleibt, das Original auch")]
    public void Beschaedigte_Eintraege() => Mit((w, _) =>
    {
        foreach (var (key, feld, zeile, flaeche) in new[] { (M, "rechnungen", "mh-zeile-", "mh-arbeitsflaeche"), (N, "eintraege", "nw-heft-", "nw-workspace") })
        {
            var d = Oeffne(w, key); d.Edit("Kaputt", x => x[feld] = new JsonArray(null, 5, "Text", new JsonObject { ["art"] = key == M ? "gleichung" : "molmasse", ["eingabe"] = key == M ? "3x + 7 = 22" : "H2O" })); var vorher = d.Data[feld]!.ToJsonString(); w.Show(key); Warte(w);
            for (var i = 0; i < 4; i++) { Klick(w, zeile + i); Assert.NotNull(w.TryFind<Control>(flaeche)); if (i < 3) Assert.Contains(w.Find<Button>(zeile + i).GetVisualDescendants().OfType<TextBlock>(), t => t.Text!.Contains("Beschädigter Eintrag")); }
            Assert.Equal(vorher, d.Data[feld]!.ToJsonString());
        }
    });

    [AvaloniaFact(DisplayName = "T-0829c2: „und N weitere“ zählt auch Stellen, die wegen der Menge gar nicht in der Liste stehen")]
    public void Und_weitere() => Mit((w, _) =>
    {
        Oeffne(w); Enter(w, "f(x) = sin(20x)"); var t = w.Find<TextBlock>("mh-ablesen").Text!; var n = int.Parse(System.Text.RegularExpressions.Regex.Match(t, @"und (\d+) weitere").Groups[1].Value); Assert.InRange(n + 24, 252, 258); // −10 … 10: 127 Nullstellen, 127 Extrema, Schnitt mit der y-Achse
    });
}
