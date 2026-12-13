using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0829c: Mathe-Helfer als Graphrechner – Algebra-Liste, Graphfläche (Ziehen, Zoom, Ablesen), Eingabezeile, Rechenweg. Bedient wird mit echter Maus und Tastatur
/// des Testfensters; geprüft wird immer auch der gerechnete Wert.
[Collection("Claude")]
public class T0829cMathe_Ui
{
    const string M = MainWindow.MatheKey;

    static ProgramDocument Oeffne(MainWindow w, string tpl = "leer", int level = UserLevel.Erweitert)
    {
        w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(level); w.ProgramNew(M, tpl); w.Show(M); Gross(w); Warte(w); return w.ProgramActive(M)!;
    }
    static void Gross(MainWindow w) { if (w.Windows.Active is { Maximized: false } a) { w.Windows.ToggleMaximize(a.Id); w.Show(M); } Settle(); }
    static void Warte(MainWindow w) { Settle(); bis(() => !w.MhRechnetNoch); Settle(); }
    static void bis(Func<bool> ok, int ms = 8000) { var sw = System.Diagnostics.Stopwatch.StartNew(); while (!ok() && sw.ElapsedMilliseconds < ms) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); } Assert.True(ok(), "Zustand nicht erreicht"); }
    static void Klick(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, w.Find<Button>(name)); Warte(w); }
    static void Enter(MainWindow w, string text, string feld = "mh-eingabe")
    {
        var t = w.Find<TextBox>(feld); t.Focus(); t.Text = text; Settle();
        t.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = t }); Warte(w);
    }
    static FunctionPlotView Plot(MainWindow w) => w.Find<FunctionPlotView>("mh-flaeche");
    static Point Im(MainWindow w, double x, double y) { var p = Plot(w); return p.TranslatePoint(p.Pixel(x, y), w)!.Value; }
    static void Ziehe(MainWindow w, Point a, Point b) { w.MouseMove(a); w.MouseDown(a, MouseButton.Left); for (var i = 1; i <= 8; i++) w.MouseMove(a + (b - a) * (i / 8.0)); w.MouseUp(b, MouseButton.Left); Warte(w); }
    static string Def(ProgramDocument d, string n) => MainWindow.MhObjekte(d).First(o => o.Name == n).Def;
    static void Taste(MainWindow w, Key k, KeyModifiers m = KeyModifiers.None) { var p = Plot(w); p.Focus(NavigationMethod.Tab); p.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = k, KeyModifiers = m, Source = p }); Warte(w); }

    [AvaloniaFact(DisplayName = "T-0829c Mathe: Enter zeichnet „f(x) = x² − 4“ – Algebra-Liste, Kurve, Nullstellen und Tiefpunkt abgelesen; Aufgaben werden weiter gerechnet")]
    public void Eingabe_zeichnet_und_rechnet()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w); Assert.NotNull(w.TryFind<Border>("mh-leer"));
            Enter(w, "f(x) = x² − 4");
            Assert.Single(d.List("objekte")); Assert.Empty(d.List("rechnungen")); Assert.Equal("", w.Find<TextBox>("mh-eingabe").Text ?? "");
            Assert.Equal("f", w.MhGewaehlt(d)); Assert.NotNull(w.Find<Button>("mh-obj-f"));
            var s = Plot(w).Stellen.Select(x => x.S).ToList();
            Assert.Equal([-2.0, 2.0], s.Where(x => x.Art == "nullstelle").Select(x => Math.Round(x.X, 9)));
            var t = Assert.Single(s, x => x.Art == "tiefpunkt"); Assert.Equal(0, t.X, 6); Assert.Equal(-4, t.Y, 9);
            Assert.Contains("Nullstelle  x = 2", w.Find<TextBlock>("mh-ablesen").Text);
            w.Find<TextBox>("mh-obj-x").Text = "3"; Settle(); Assert.Equal("f(3) = 5", w.Find<TextBlock>("mh-obj-fx").Text);
            Enter(w, "3/4 + 5/6"); Assert.Single(d.List("rechnungen")); Assert.StartsWith("19/12", w.Find<TextBlock>("mh-ergebnis").Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Mathe: Mausrad zoomt zum Mauszeiger, Ziehen verschiebt, Umschalt nur waagerecht, „Start“ und Pos1 zurück; Ausschnitt bleibt gespeichert, ohne Rückgängig-Schritt")]
    public void Zoom_und_Verschieben()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Oeffne(w); Enter(w, "f(x) = sin(x)"); var h = d.History.Count; var p = Plot(w);
            var an = Im(w, 3, 1); w.MouseMove(an); w.MouseWheel(an, new Vector(0, 2)); Settle();
            var nach = p.Welt(w.TranslatePoint(an, p)!.Value); Assert.Equal(3, nach.X, 6); Assert.Equal(1, nach.Y, 6); Assert.True(p.Blick.X1 - p.Blick.X0 < 15);
            var y0 = p.Y1 - p.Y0; w.MouseWheel(an, new Vector(0, 1), RawInputModifiers.Shift); Settle(); Assert.Equal(y0, p.Y1 - p.Y0, 9);
            var x0 = p.Blick.X0; var frei = Im(w, 3, (p.Y0 + p.Y1) / 2 + (p.Y1 - p.Y0) * 0.4); Ziehe(w, frei, frei + new Vector(80, 0)); Assert.True(p.Blick.X0 < x0 - 0.1); Assert.Same(p, Plot(w)); // kein Neuaufbau beim Verschieben
            Assert.Equal(h, d.History.Count); var blick = p.Blick;
            var datei = Path.Combine(root, "graph" + ProgramDocument.Extension); d.Save(datei); var wieder = ProgramDocument.Load(datei, d.Studio);
            Assert.Equal(blick.X0, wieder.Meta["graphBlick"]!["x0"]!.GetValue<double>(), 9);
            w.Show(M); Warte(w); Assert.Equal(blick.X0, Plot(w).Blick.X0, 9);
            Klick(w, "mh-zoom-start"); Assert.Equal(new PlotBlick(-10, 10, 0, 1), Plot(w).Blick);
            Taste(w, Key.OemPlus); Assert.Equal(16, Plot(w).Blick.X1 - Plot(w).Blick.X0, 6); Taste(w, Key.Right); Assert.True(Plot(w).Blick.X0 > -8); Taste(w, Key.Home); Assert.Equal(-10, Plot(w).Blick.X0);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Mathe: Punkt mit der Maus ziehen – Koordinaten und abhängiger Kreis folgen, ein Rückgängig-Schritt; Punkt auf der Kurve bleibt auf ihr; Pfeiltasten")]
    public void Punkt_ziehen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w); Enter(w, "A = (1; 2)"); Enter(w, "Kreis(A; 2)"); w.MhWaehleObjekt(d, null); Warte(w); var h = d.History.Count;
            Ziehe(w, Im(w, 1, 2), Im(w, 4, -1));
            Assert.Equal((4.0, -1.0), w.MhWelt(d)["A"].Punkt); Assert.Equal(h + 1, d.History.Count); Assert.Equal((4.0, -1.0), w.MhWelt(d)["s"].Ecken[0]); Assert.Equal("A", w.MhGewaehlt(d));
            d.Undo(); w.Show(M); Warte(w); Assert.Equal("(1; 2)", Def(d, "A")); d.Redo(); w.Show(M); Warte(w); Assert.Equal((4.0, -1.0), w.MhWelt(d)["A"].Punkt);
            Taste(w, Key.Left); var x = w.MhWelt(d)["A"].Punkt!.Value.X; Assert.True(x < 4 && x > 3); Assert.True(Plot(w).IsFocused); // Fokus bleibt für weitere Tastendrücke
            Enter(w, "f(x) = x^2/4"); Klick(w, "mh-obj-punkt"); var b = MainWindow.MhObjekte(d).Last(); Assert.Equal("punkt", b.Art); Assert.Equal("f", w.MhWelt(d)[b.Name].AufKurve);
            var von = w.MhWelt(d)[b.Name].Punkt!.Value; Ziehe(w, Im(w, von.X, von.Y), Im(w, 2, 5)); var nun = w.MhWelt(d)[b.Name].Punkt!.Value; Assert.Equal(2, nun.X, 6); Assert.Equal(1, nun.Y, 6);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Mathe: unbekannter Buchstabe legt einen Schieberegler an; Regler ändert die Kurve, ein Rückgängig-Schritt; Bereich einstellbar, ungültiger Bereich wird gemeldet")]
    public void Regler()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w); Enter(w, "f(x) = a*x + 1"); Assert.Equal(["a", "f"], MainWindow.MhObjekte(d).Select(o => o.Name)); Assert.Contains("Schieberegler a", w.ProgramMessage(M)); var h = d.History.Count;
            var s = w.Find<Slider>("mh-regler-a"); s.Focus(); s.Value = 3; Settle();
            Assert.Equal("3", Def(d, "a")); Assert.Equal(7, Plot(w).Objekte[0].Wert.F!(2), 9); s.Value = 2; s.Value = 3; Settle(); // sofort im Dokument, zusammen ein Schritt
            Assert.Equal(h + 1, d.History.Count); Assert.Equal(7, w.MhWelt(d)["f"].F!(2), 9);
            Klick(w, "mh-obj-a"); Enter(w, "10", "mh-regler-bis"); Assert.Equal(10, w.Find<Slider>("mh-regler-a").Maximum);
            Enter(w, "20", "mh-regler-von"); Assert.Contains("„Bis“ muss größer", w.ProgramMessage(M)); Assert.Equal(-5, MainWindow.MhObjekte(d)[0].Min);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Mathe: Polstelle, Definitionslücke, ungültige und im Kreis verweisende Eingaben – richtig abgelesen bzw. verständlich gemeldet, nichts wird angelegt")]
    public void Polstellen_und_Fehler()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w); Enter(w, "f(x) = 1/(x - 2)"); var t = w.Find<TextBlock>("mh-ablesen").Text!; Assert.Contains("Polstelle  bei x = 2", t); Assert.DoesNotContain("Nullstelle", t);
            w.Find<TextBox>("mh-obj-x").Text = "2"; Settle(); Assert.Contains("nicht definiert", w.Find<TextBlock>("mh-obj-fx").Text);
            Enter(w, "g(x) = (x^2 - 1)/(x - 1)"); Assert.Contains("Definitionslücke  bei x = 1, Grenzwert 2", w.Find<TextBlock>("mh-ablesen").Text);
            var n = d.List("objekte").Count; var h = d.History.Count;
            foreach (var (ein, wort) in new[] { ("h(x) = (x + 1", "Klammer"), ("h(x) = ", "fehlt"), ("h(x) = h(x) + 1", "Kreis"), ("e(x) = x", "vergeben"), ("Kreis(A; 2)", "Punkt") })
            {
                Enter(w, ein); Assert.Contains(wort, w.ProgramMessage(M)); Assert.Equal(n, d.List("objekte").Count); Assert.Equal(ein.Trim(), w.Find<TextBox>("mh-eingabe").Text!.Trim()); // Eingabe bleibt zum Verbessern stehen
            }
            Assert.Equal(h, d.History.Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Mathe: „Zeichnen“ legt bei einer Gleichung beide Seiten an, die Schnittpunkte sind die Lösungen; „Rechnen“ löst dieselbe Gleichung")]
    public void Gleichung_zeichnen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w); w.Find<TextBox>("mh-eingabe").Text = "x^2 = 2x + 3"; Klick(w, "mh-zeichnen-zeile");
            Assert.Equal(["x^2", "2x + 3"], MainWindow.MhObjekte(d).Select(o => o.Def)); Assert.Equal([-1.0, 3.0], Plot(w).Stellen.Where(s => s.Mit == "g").Select(s => Math.Round(s.S.X, 8)));
            w.Find<TextBox>("mh-eingabe").Text = "x^2 = 2x + 3"; Klick(w, "mh-rechnen-zeile"); Assert.Equal("x₁ = −1;  x₂ = 3", w.Find<TextBlock>("mh-ergebnis").Text); Assert.Null(w.MhGewaehlt(d));
            w.Find<TextBox>("mh-eingabe").Text = "x^2 - 9 = 0"; Klick(w, "mh-rechnen-zeile"); Klick(w, "mh-graph-gross"); Assert.Equal(4, d.List("objekte").Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Mathe: Objekt ausblenden, umfärben, Festlegung ändern, Ableitung zeichnen, löschen – alles mit Rückgängig; gebrauchte Objekte werden benannt")]
    public void Objekte_bearbeiten()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w); Enter(w, "f(x) = x^3"); Klick(w, "mh-auge-f"); Assert.Empty(Plot(w).Objekte); Assert.Contains("einblenden", AutomationProperties.GetName(w.Find<Button>("mh-auge-f"))); Klick(w, "mh-auge-f"); Assert.Single(Plot(w).Objekte);
            var farbe = Plot(w).Objekte[0].Farbe; Klick(w, "mh-farbe-4"); Assert.NotEqual(farbe, Plot(w).Objekte[0].Farbe);
            Enter(w, "x^3 - 3x", "mh-obj-def"); Assert.Equal("x^3 - 3x", Def(d, "f")); Assert.Equal(4, d.List("objekte")[0]!["farbe"]!.GetValue<int>()); // Farbe bleibt
            Klick(w, "mh-obj-ableitung"); Assert.Equal("f'(x)", Def(d, "g")); Assert.Equal(9, w.MhWelt(d)["g"].F!(2), 9);
            Klick(w, "mh-obj-f"); Taste(w, Key.Delete); Assert.Equal(["g"], MainWindow.MhObjekte(d).Select(o => o.Name)); Assert.Contains("gebraucht von: g", w.ProgramMessage(M)); Assert.Empty(Plot(w).Objekte);
            Klick(w, "prog-undo"); Assert.Equal(["f", "g"], MainWindow.MhObjekte(d).Select(o => o.Name)); Assert.Equal(2, Plot(w).Objekte.Count);
            Klick(w, "mh-obj-f"); Klick(w, "mh-obj-weg"); Assert.Single(d.List("rechnungen")); Assert.StartsWith("f'(x) = 3x²", w.Find<TextBlock>("mh-ergebnis").Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Mathe: altes Rechenblatt (ohne Objekte) lädt unverändert, alle Rechnungen und der Export bleiben; Klick auf Funktion und leere Fläche wechselt die Ansicht rechts")]
    public void Altes_Dokument()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var alt = new JsonObject { ["title"] = "Übungsblatt", ["art"] = "gleichung", ["eingabe"] = "2x = 8", ["graphVon"] = "-4", ["graphBis"] = "6",
                ["rechnungen"] = new JsonArray(new JsonObject { ["art"] = "gleichung", ["eingabe"] = "3x + 7 = 22", ["variable"] = "", ["von"] = "", ["bis"] = "", ["quelle"] = "" }, new JsonObject { ["art"] = "integrieren", ["eingabe"] = "x^2", ["variable"] = "x", ["von"] = "0", ["bis"] = "3", ["quelle"] = "blatt.txt" }) };
            var f = Path.Combine(root, "alt" + ProgramDocument.Extension); new ProgramDocument(MainWindow.MatheStudio, "Übungsblatt", (JsonObject)alt.DeepClone()).Save(f);
            w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Erweitert); w.ProgramOpen(M, f); w.Show(M); Gross(w); Warte(w); var d = w.ProgramActive(M)!;
            Assert.True(JsonNode.DeepEquals(alt, d.Data), d.Data.ToJsonString()); Assert.Equal(new PlotBlick(-4, 6, 0, 1), Plot(w).Blick); Assert.Equal("2x = 8", w.Find<TextBox>("mh-eingabe").Text);
            Assert.StartsWith("9", w.Find<TextBlock>("mh-ergebnis").Text!.Split('=')[^1].Trim()); Klick(w, "mh-zeile-0"); Assert.Equal("x = 5", w.Find<TextBlock>("mh-ergebnis").Text);
            Assert.True(JsonNode.DeepEquals(alt, d.Data)); // Ansehen ändert nichts
            Klick(w, "mh-art-auto"); Enter(w, "g(x) = 2x"); Assert.NotNull(w.TryFind<StackPanel>("mh-objekt")); RealKlick(w, Im(w, -3, 2)); Assert.Null(w.MhGewaehlt(d)); Assert.NotNull(w.TryFind<StackPanel>("mh-detail"));
            RealKlick(w, Im(w, 1, 2)); Assert.Equal("g", w.MhGewaehlt(d));
        }
        finally { w.Close(); }
    }
    [AvaloniaTheory(DisplayName = "T-0829c Mathe: offener Text in Eingabezeile, Festlegung und Titel geht auf keinem Weg verloren")]
    [InlineData("speichern")]
    [InlineData("menue")]
    [InlineData("autosichern")]
    [InlineData("export")]
    [InlineData("rueckgaengig")]
    [InlineData("strg-w")]
    [InlineData("wechsel")]
    [InlineData("fenster")]
    public void Offener_Text(string weg)
    {
        var (w, _, root) = Ui.Open(); var zu = false;
        try
        {
            var d = Oeffne(w); Enter(w, "f(x) = x^2"); Enter(w, "g(x) = x"); Klick(w, "mh-obj-f"); var datei = Path.Combine(root, "offen" + ProgramDocument.Extension); d.Save(datei);
            void Tippe(string n, string t) { var b = w.Find<TextBox>(n); b.Focus(); b.Text = t; Settle(); }
            Tippe("mh-titel", "Mein Blatt"); Tippe("mh-obj-def", "x^2 +"); Assert.Contains("Noch nicht übernommen", w.Find<TextBlock>("mh-obj-hinweis").Text); Tippe("mh-eingabe", "h(x) = 5x"); // alles noch offen, kein Enter
            void Pruefe(ProgramDocument p) { Assert.Equal("h(x) = 5x", p.Text("eingabe")); Assert.Equal("Mein Blatt", p.Text("title")); Assert.Equal("x^2 +", p.Meta["entwurf"]!["f.def"]!.GetValue<string>()); Assert.Equal("x^2", Def(p, "f")); }
            void Kurz(Key k) { w.KeyPress(k, RawInputModifiers.Control, PhysicalKey.None, null); Settle(); }
            switch (weg)
            {
                case "speichern": Kurz(Key.S); bis(() => !d.Dirty); Pruefe(ProgramDocument.Load(datei, d.Studio)); break;
                case "menue": Klick(w, "prog-save"); bis(() => !d.Dirty); Pruefe(ProgramDocument.Load(datei, d.Studio)); break;
                case "autosichern": w.ProgramAutosaveAll(); Pruefe(ProgramDocument.Load(ProgramDocument.AutosaveFile(datei), d.Studio)); break;
                case "export": Klick(w, "prog-export-md"); Assert.StartsWith("# Mein Blatt", File.ReadAllText(w.ProgramMessage(M)["Exportiert: ".Length..].Trim())); Pruefe(d); Assert.Equal("h(x) = 5x", w.Find<TextBox>("mh-eingabe").Text); break;
                case "rueckgaengig":
                    Klick(w, "prog-undo"); Assert.Equal("h(x) = 5x", w.Find<TextBox>("mh-eingabe").Text); Assert.Equal("h(x) = 5x", d.Text("eingabe")); Assert.Equal("x^2 +", w.Find<TextBox>("mh-obj-def").Text); Assert.Equal("", d.Text("title"));
                    Klick(w, "prog-redo"); Pruefe(d); Assert.Equal("h(x) = 5x", w.Find<TextBox>("mh-eingabe").Text); break;
                case "strg-w": Kurz(Key.W); bis(() => w.ProgramActive(M)?.Id != d.Id); Pruefe(d); Pruefe(Geschlossen(w, datei, d)); break;
                case "wechsel":
                    w.ProgramNew(M, "leer"); w.Show(M); Warte(w); var zwei = w.ProgramActive(M)!; Assert.NotEqual(d.Id, zwei.Id); Assert.Equal("", w.Find<TextBox>("mh-eingabe").Text ?? ""); Tippe("mh-eingabe", "k = 7"); Pruefe(d); Assert.Equal("k = 7", zwei.Text("eingabe"));
                    w.ProgramOpen(M, datei); w.Show(M); Warte(w); Assert.Equal(d.Id, w.ProgramActive(M)!.Id); Assert.Equal("h(x) = 5x", w.Find<TextBox>("mh-eingabe").Text); Assert.Equal("k = 7", zwei.Text("eingabe")); break;
                case "fenster": w.Close(); zu = true; Pruefe(d); Pruefe(Geschlossen(w, datei, d)); break;
            }
        }
        finally { if (!zu) w.Close(); }
    }
    /// <summary>Nach dem Schließen: der Stand steht in der Datei oder in ihrer Sicherung.</summary>
    static ProgramDocument Geschlossen(MainWindow w, string datei, ProgramDocument d)
    {
        var s = ProgramDocument.AutosaveFile(datei); var backup = Directory.EnumerateFiles(w.Core.DataRoot, "*" + d.Id + "*", SearchOption.AllDirectories).FirstOrDefault();
        var f = ProgramDocument.Load(datei, d.Studio); if (f.Text("eingabe") == d.Text("eingabe")) return f; Assert.True(File.Exists(s) || backup is not null, "weder Datei noch Sicherung hat den letzten Stand"); return ProgramDocument.Load(File.Exists(s) ? s : backup!, d.Studio);
    }

    [AvaloniaFact(DisplayName = "T-0829c Mathe: der erste Klick nach dem Tippen wirkt; gültige Festlegungen gelten sofort, zusammen ein Rückgängig-Schritt")]
    public void Erster_Klick()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w); Enter(w, "f(x) = x^2"); var h = d.History.Count; var t = w.Find<TextBox>("mh-obj-def"); t.Focus(); foreach (var s in new[] { "x^2 ", "x^2 -", "x^2 - 1", "x^2 - 16" }) { t.Text = s; Settle(); }
            Assert.Equal("x^2 - 16", Def(d, "f")); Assert.Equal(h + 1, d.History.Count); Assert.Equal(-16, Plot(w).Objekte[0].Wert.F!(0), 9); Assert.Contains("x = 4", w.Find<TextBlock>("mh-ablesen").Text);
            RealClick(w, w.Find<Button>("mh-auge-f")); Settle(); Assert.Empty(Plot(w).Objekte); // ein einziger Klick, direkt aus dem Feld heraus
            Enter(w, "x^2"); w.Find<TextBox>("mh-eingabe").Text = "integrieren"; Klick(w, "mh-art-integrieren"); Enter(w, "x^2"); w.Find<Expander>("mh-blatt-auf").IsExpanded = true; Settle(); var v = w.Find<TextBox>("mh-prop-von"); v.BringIntoView(); Settle(); v.Focus(); v.Text = "0"; w.Find<TextBox>("mh-prop-bis").Focus(); Settle(); w.Find<TextBox>("mh-prop-bis").Text = "3"; Settle();
            RealClick(w, w.Find<Button>("mh-zoom-rein")); Settle(); Assert.True(Plot(w).Blick.X1 < 10); Assert.Contains("9", w.Find<TextBlock>("mh-ergebnis").Text);
        }
        finally { w.Close(); }
    }

    static void RealKlick(MainWindow w, Point p) { w.MouseMove(p); w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); Warte(w); }

    [AvaloniaFact(DisplayName = "T-0829c Mathe: Matrizen und Statistik rechnen, „Warum?“ erklärt den Schritt; Export enthält Graphfläche und Rechnungen; Bild der Graphfläche als PNG")]
    public void Matrix_Statistik_Erklaerung_Export()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w); Enter(w, "[1 2; 3 4]^-1"); Assert.Contains("−2", w.Find<TextBlock>("mh-ergebnis").Text); Enter(w, "2; 4; 4; 5; 10"); Assert.Contains("5", w.Find<TextBlock>("mh-ergebnis").Text); Assert.Equal(2, d.List("rechnungen").Count);
            Enter(w, "2x + 4 = 10"); var warum = w.Find<StackPanel>("mh-weg"); var knopf = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(warum).OfType<Button>().First(b => b.Name!.StartsWith("mh-warum-")); var nr = knopf.Name!["mh-warum-".Length..];
            Assert.False(w.Find<TextBlock>("mh-warum-text-" + nr).IsVisible); Klick(w, knopf.Name!); Assert.True(w.Find<TextBlock>("mh-warum-text-" + nr).IsVisible); Assert.True(w.Find<TextBlock>("mh-warum-text-" + nr).Text!.Length > 20);
            Enter(w, "f(x) = x² − 4"); Klick(w, "prog-export-md"); var md = File.ReadAllText(w.ProgramMessage(M)["Exportiert: ".Length..].Trim()); Assert.Contains("Graphfläche", md); Assert.Contains("Nullstelle x = 2", md); Assert.Contains("x = 3", md);
            Klick(w, "prog-cmd-mh-bild"); var png = w.ProgramMessage(M)["Exportiert: ".Length..].Trim(); Assert.EndsWith(".png", png); Assert.True(File.Exists(png)); if (Environment.GetEnvironmentVariable("TRENDO_TEST_BILDER") == "1") Assert.True(new FileInfo(png).Length > 0); // ohne echtes Zeichnen schreibt die Testplattform eine leere Datei
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Mathe: Foto einlesen – erkannte Zeilen werden nur angeboten, gerechnet wird erst nach dem Prüfen; ohne Texterkennung klare Meldung (Erkennung ersetzt)")]
    public async Task Foto()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Oeffne(w); Klick(w, "prog-cmd-mh-foto"); Assert.Contains("Tesseract", w.ProgramMessage(M));
            MainWindow.MhOcrFuerTests = _ => Task.FromResult((true, "Hausaufgabe Seite 12\n1) 3x + 7 = 22\n2) 3/4 × 5/6\nBitte sauber schreiben", ""));
            var foto = Path.Combine(root, "foto.png"); await w.MhFotoAsync(d, foto); Warte(w); Assert.Contains("gibt es nicht mehr", w.ProgramMessage(M)); File.WriteAllBytes(foto, [1]); await w.MhFotoAsync(d, foto); Warte(w);
            Assert.Empty(d.List("rechnungen")); Assert.NotNull(w.Find<Button>("mh-foto-1")); Assert.Null(w.TryFind<Button>("mh-foto-2"));
            Klick(w, "mh-foto-0"); Assert.Equal("3x + 7 = 22", w.Find<TextBox>("mh-eingabe").Text); Assert.Empty(d.List("rechnungen")); Klick(w, "mh-rechnen-zeile"); Assert.Equal("x = 5", w.Find<TextBlock>("mh-ergebnis").Text);
            Klick(w, "mh-foto-zu"); Assert.Null(w.TryFind<Button>("mh-foto-0"));
        }
        finally { MainWindow.MhOcrFuerTests = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Mathe: Arbeitsfläche meldet sich auch leer; die Graphfläche sagt Bildschirmlesern, was zu sehen ist; in „Einfach“ sind Zeichnen, Zoom und Regler da")]
    public void Arbeitsflaeche_und_Barrierefreiheit()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w, level: UserLevel.Einfach); Assert.Contains("Graphrechner", WorkSurface.KindOf(w.Find<Grid>("mh-arbeitsflaeche"))); Enter(w, "f(x) = b*x"); var p = Plot(w); Assert.True(p.Bounds.Height > 250, p.Bounds.ToString()); Assert.True(p.Bounds.Width > 400, p.Bounds.ToString());
            var name = ControlAutomationPeer.CreatePeerForElement(p).GetName(); Assert.Contains("x von −10 bis 10", name); Assert.Contains("f(x) = b·x", name);
            foreach (var n in new[] { "mh-zoom-rein", "mh-zoom-raus", "mh-zoom-start", "mh-zoom-alles", "mh-zeichnen-zeile" }) Assert.NotNull(w.Find<Button>(n)); Assert.NotNull(w.Find<Slider>("mh-regler-b"));
            Klick(w, "mh-neu-punkt"); Assert.Equal("A = (1; 2)", w.Find<TextBox>("mh-eingabe").Text); Enter(w, "A = (30; 40)"); Klick(w, "mh-zoom-alles"); var (x, y) = (Plot(w).Pixel(30, 40).X, Plot(w).Pixel(30, 40).Y); Assert.InRange(x, 0, Plot(w).Bounds.Width); Assert.InRange(y, 0, Plot(w).Bounds.Height);
            Assert.Equal(3, d.List("objekte").Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829c Mathe: Text, den das Feld noch nicht gemeldet hat, wird über OffeneEingaben auf jedem Weg übernommen")]
    [InlineData("speichern")]
    [InlineData("autosichern")]
    [InlineData("export")]
    [InlineData("rueckgaengig")]
    [InlineData("schliessen")]
    [InlineData("wechsel")]
    [InlineData("fenster")]
    public void Ungemeldeter_Text(string weg)
    {
        var (w, _, root) = Ui.Open(); var zu = false;
        try
        {
            var d = Oeffne(w); Enter(w, "f(x) = x^2"); var datei = Path.Combine(root, "ungemeldet" + ProgramDocument.Extension); d.Save(datei);
            void Tippe(string n, string t) => w.Find<TextBox>(n).Text = t; // absichtlich ohne Settle: TextChanged ist noch nicht gemeldet
            w.Find<Expander>("mh-blatt-auf").IsExpanded = true; Settle();
            Tippe("mh-titel", "Blatt 7"); Tippe("mh-obj-def", "x^2 +"); Tippe("mh-eingabe", "h(x) = 5x");
            void Pruefe(ProgramDocument p) { Assert.Equal("h(x) = 5x", p.Text("eingabe")); Assert.Equal("Blatt 7", p.Text("title")); Assert.Equal("x^2 +", p.Meta["entwurf"]!["f.def"]!.GetValue<string>()); }
            switch (weg)
            {
                case "speichern": w.ProgramSave(M); Pruefe(ProgramDocument.Load(datei, d.Studio)); Assert.False(d.Dirty); break;
                case "autosichern": w.ProgramAutosaveAll(); var s = ProgramDocument.AutosaveFile(datei); Pruefe(ProgramDocument.Load(File.Exists(s) ? s : datei, d.Studio)); break;
                case "export": w.Find<Button>("prog-export-md").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pruefe(d); break;
                case "rueckgaengig": w.Find<Button>("prog-undo").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); Assert.True(d.CanRedo); w.Find<Button>("prog-redo").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); Pruefe(d); break;
                case "schliessen": w.Find<Button>("prog-tab-close-0").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pruefe(d); break;
                case "wechsel": w.ProgramNew(M, "leer"); Pruefe(d); Assert.NotEqual(d.Id, w.ProgramActive(M)!.Id); break;
                case "fenster": w.Close(); zu = true; Pruefe(d); break;
            }
        }
        finally { if (!zu) w.Close(); }
    }
}
