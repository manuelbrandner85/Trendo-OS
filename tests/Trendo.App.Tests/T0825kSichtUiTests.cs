using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core.Entwickeln.Chatbot;
using Trendo.Core.Entwickeln.Server;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Pixel;
using Trendo.Core.Wissen;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0825k Abschnitt C: Sichtprüfung der Entwickeln-Studios als Messung. Bilder mit TRENDO_T0825K_BELEG=Ordner.</summary>
[Collection("Claude")]
public class T0825kSicht_Ui
{
    static void Ruhe(MainWindow w) { for (var i = 0; i < 4; i++) { Settle(); w.UpdateLayout(); } }
    static void Bild(MainWindow w, string name) { if (Environment.GetEnvironmentVariable("TRENDO_T0825K_BELEG") is not { Length: > 0 } o) return; Directory.CreateDirectory(o); Ruhe(w); using var b = w.CaptureRenderedFrame(); b?.Save(Path.Combine(o, name + ".png")); }
    static Rect Im(Visual c, Visual w) => new(c.TranslatePoint(default, w)!.Value, c.TranslatePoint(new Point(c.Bounds.Width, c.Bounds.Height), w)!.Value);
    static ProgramDocument Gross(MainWindow w, string key, string vorlage, int b = 1600, int h = 1000) { w.ProgramBand = false; /* wie ab Werk */ var d = Open(w, key, vorlage); (w.Width, w.Height) = (b, h); Ruhe(w); if (w.Windows.Active is { Maximized: false } f) w.Windows.ToggleMaximize(f.Id); w.Show(key); Ruhe(w); return d; }

    [AvaloniaTheory(DisplayName = "T-0825k C2: Die Arbeitsfläche reicht bis zur Statuszeile unten im Fenster, in jeder Größe; die Seite selbst rollt nicht")]
    [InlineData(MainWindow.InstallerKey, "installer")]
    [InlineData(MainWindow.AddonKey, "addons")]
    [InlineData(MainWindow.DesktopappKey, "desktop-programme")]
    [InlineData(MainWindow.SpielserverKey, "spiele-server")]
    [InlineData(MainWindow.ServerKey, "server")]
    [InlineData(MainWindow.ChatbotKey, "chatbots")]
    [InlineData(MainWindow.KonsoleKey, "kommandozeile")]
    [InlineData(MainWindow.DokuKey, "dokumentation")]
    public void Hoehe(string key, string name)
    {
        var (w, _, _) = Ui.Open(); try
        {
            foreach (var (b, h) in new[] { (1600, 1000), (1100, 700) })
            {
                Gross(w, key, "beispiel", b, h); Assert.Equal((b, h), ((int)w.ClientSize.Width, (int)w.ClientSize.Height)); Bild(w, $"studio-{name}" + (b == 1100 ? "-klein" : "")); var seite = w.ActivePageRoot!; var st = seite.GetVisualDescendants().OfType<Border>().Single(x => x.Name == "prog-status"); var ws = seite.GetVisualDescendants().OfType<Border>().Single(x => x.Name == "prog-workspace"); var (s, a, u) = (Im(st, w), Im(ws, w), Im(seite, w));
                Assert.InRange(s.Bottom, u.Bottom - 40, u.Bottom + 1); Assert.InRange(s.Y - a.Bottom, 0, 14);
                if (key is MainWindow.ServerKey or MainWindow.ChatbotKey && b == 1600) { var pl = w.Find<PlanFlaeche>(key == MainWindow.ServerKey ? "sv-plan" : "cb-plan"); Assert.True(pl.Bounds.Height >= a.Height - 230, $"{pl.Bounds.Height:0} von {a.Height:0}"); var v = w.Find<ScrollViewer>("prog-workspace-scroll"); Assert.True(v.Extent.Height <= v.Viewport.Height + 1); }
            }
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0825k C3: Beim Öffnen ist der ganze Plan zu sehen"), InlineData(MainWindow.ServerKey, "sv-plan"), InlineData(MainWindow.ChatbotKey, "cb-plan")]
    public void Plan_ganz(string key, string plan)
    {
        var (w, _, _) = Ui.Open(); try
        {
            var d = Gross(w, key, "beispiel"); var c = w.Find<PlanFlaeche>(plan); var s = key == MainWindow.ServerKey ? ServerPlan.Szene(ServerPlan.Lesen(d.Data)) : ChatbotPlan.Szene(ChatbotPlan.Lesen(d.Data));
            foreach (var (_, h) in s.Hits) { var (a, b) = (c.AufSchirm(h.X, h.Y), c.AufSchirm(h.X + h.W, h.Y + h.H)); Assert.True(a.X >= 0 && a.Y >= 0 && b.X <= c.Bounds.Width + 1 && b.Y <= c.Bounds.Height + 1, $"{b} in {c.Bounds.Size}"); } Assert.True(c.Jetzt.Zoom >= 0.75, $"Zoom {c.Jetzt.Zoom:0.00}");
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0825k C1: Gewählte Zeile in Listen mit zwei Zeilen hat in jedem Stil für beide Zeilen mindestens 4,5:1, auch mit Fokus")]
    [InlineData("trendo")]
    [InlineData("windows")]
    [InlineData("mac")]
    [InlineData("linux")]
    public void Kontrast(string stil)
    {
        static MainWindow Stil(MainWindow w, string s) { w.Show("settings"); Settle(); w.Find<Button>("style-" + s).Press(); Settle(); var n = w.ReopenedAs ?? w; Settle(); return n; }
        var (w, _, _) = Ui.Open(); try
        {
            w = Stil(w, stil); Gross(w, MainWindow.KonsoleKey, "beispiel"); var l = w.Find<ListBox>("kb-baum"); var i = (ListBoxItem)l.SelectedItem!;
            foreach (var fokus in new[] { false, true })
            {
                if (fokus) { i.Focus(); Ruhe(w); } var grund = Grund(i.GetVisualDescendants().OfType<ContentPresenter>().First()); var t = i.GetVisualDescendants().OfType<TextBlock>().ToList(); Assert.Equal(2, t.Count); Assert.All(t, x => Assert.True(K(((ISolidColorBrush)x.Foreground!).Color, grund) >= 4.5, $"{stil} {x.Text}: {x.Foreground} auf {grund} = {K(((ISolidColorBrush)x.Foreground!).Color, grund):0.00}"));
            }
            Bild(w, "liste-gewaehlt-" + stil);
        }
        finally { try { w = Stil(w, "trendo"); } finally { w.Close(); } }
        static Color Grund(Visual v)
        {
            var l = new List<Color>(); for (Visual? x = v; x is not null; x = x.GetVisualParent()) { var b = x switch { ContentPresenter p => p.Background, Border r => r.Background, Panel p => p.Background, Avalonia.Controls.Primitives.TemplatedControl t and not ListBoxItem => t.Background, _ => null }; if ((b as ISolidColorBrush)?.Color is { } c || b is IGradientBrush { GradientStops: [var g, ..] } && (c = g.Color) == c) { l.Add(c); if (c.A == 255) break; } }
            Assert.Equal(255, l[^1].A); var u = l[^1]; for (var k = l.Count - 2; k >= 0; k--) { var a = l[k].A / 255.0; byte M(byte o, byte n) => (byte)(o * a + n * (1 - a)); u = Color.FromRgb(M(l[k].R, u.R), M(l[k].G, u.G), M(l[k].B, u.B)); } return u;
        }
        static double L(Color c) { static double F(byte b) { var x = b / 255.0; return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4); } return .2126 * F(c.R) + .7152 * F(c.G) + .0722 * F(c.B); }
        static double K(Color v, Color h) { var a = v.A / 255.0; byte M(byte x, byte y) => (byte)(x * a + y * (1 - a)); var (p, q) = (L(Color.FromRgb(M(v.R, h.R), M(v.G, h.G), M(v.B, h.B))), L(h)); return (Math.Max(p, q) + .05) / (Math.Min(p, q) + .05); }
    }

    [AvaloniaTheory(DisplayName = "T-0825k C4: Kein Platzhalter wiederholt die Beschriftung über dem Feld")]
    [InlineData(MainWindow.DesktopappKey)]
    [InlineData(MainWindow.ServerKey)]
    [InlineData(MainWindow.ChatbotKey)]
    [InlineData(MainWindow.KonsoleKey)]
    [InlineData(MainWindow.AddonKey)]
    public void Platzhalter(string key)
    {
        var (w, _, _) = Ui.Open(); try { Gross(w, key, "beispiel"); var f = w.ActivePageRoot!.GetVisualDescendants().OfType<TextBox>().Where(t => t.Parent is StackPanel s && s.Children.Count == 2 && s.Children[0] is TextBlock).ToList(); Assert.NotEmpty(f); Assert.Empty(f.Where(t => t.PlaceholderText is { Length: > 0 } p && p == ((TextBlock)((StackPanel)t.Parent!).Children[0]).Text).Select(t => t.Name)); }
        finally { w.Close(); }
    }

    static IEnumerable<string> Treffer(TimelineKit.Scene s) => s.Prims.OfType<TimelineKit.PLine>().SelectMany(l => s.Hits.Where(h => Schneidet(l, h.Value)).Select(h => h.Key));
    /// <summary>Eigene Messung in 1-px-Schritten, ohne den Code des Plans.</summary>
    static bool Schneidet(TimelineKit.PLine l, (double X, double Y, double W, double H) k) { var n = (int)Math.Ceiling(Math.Sqrt(Math.Pow(l.X2 - l.X1, 2) + Math.Pow(l.Y2 - l.Y1, 2))) + 1; return Enumerable.Range(0, n + 1).Any(i => { double x = l.X1 + (l.X2 - l.X1) * i / n, y = l.Y1 + (l.Y2 - l.Y1) * i / n; return x > k.X + 1.5 && x < k.X + k.W - 1.5 && y > k.Y + 1.5 && y < k.Y + k.H - 1.5; }); }

    [Fact(DisplayName = "T-0825k C3: Keine Linie läuft durch einen Kasten: Beispiele, alte Anordnung nebeneinander und 60 zufällige Pläne")]
    public void Linien()
    {
        Assert.Empty(Treffer(ChatbotPlan.Szene(ChatbotPlan.Beispiel()))); Assert.Empty(Treffer(ServerPlan.Szene(ServerPlan.Beispiel()))); var alt = ChatbotPlan.Beispiel(); foreach (var s in alt.Schritte) (s.X, s.Y) = (40 + (s.Y - 40) / 140 * 290, 40 + (s.X - 40) / 270 * 130); Assert.Empty(Treffer(ChatbotPlan.Szene(alt)));
        var z = new Random(825); for (var r = 0; r < 60; r++) { var b = ServerPlan.Beispiel(); b.Dienste = [.. Enumerable.Range(0, 14).OrderBy(_ => z.Next()).Select((o, i) => new SvDienst { Name = "d" + i, Abbild = "x:1", X = 40 + o % 5 * 270, Y = 40 + o / 5 * 150, Nach = [.. Enumerable.Range(0, i).Where(_ => z.Next(5) == 0).Select(j => new SvAb { Dienst = "d" + j })] })]; Assert.Empty(Treffer(ServerPlan.Szene(b))); }
    }

    [Fact(DisplayName = "T-0825k C7: Die Punkte des Doppelpunkts bleiben samt Rand getrennt")]
    public void Doppelpunkt() { var g = PixelSchrift.Zeilen[PixelSchrift.Vorrat.IndexOf(':')]; var rand = Enumerable.Range(0, 7).Select(j => g[j] != 0 || j > 0 && g[j - 1] != 0 || j < 6 && g[j + 1] != 0).ToArray(); Assert.Equal(2, Enumerable.Range(0, 7).Count(j => rand[j] && (j == 0 || !rand[j - 1]))); }

    [AvaloniaFact(DisplayName = "T-0825k C5: „Bausteine an“ in der Vorschau der Erweiterung hat einen hellen Haken")]
    public void Haken()
    {
        var (w, _, _) = Ui.Open(); try { Gross(w, MainWindow.ErwKey, "beispiel"); w.Find<Button>("ew-mode-1").Press(); Ruhe(w); var h = w.Find<Avalonia.Controls.Shapes.Path>("ew-popup-haken"); Bild(w, "erweiterung-haken"); Assert.Equal(Colors.White, ((ISolidColorBrush)h.Stroke!).Color); }
        finally { w.Close(); }
    }
}
