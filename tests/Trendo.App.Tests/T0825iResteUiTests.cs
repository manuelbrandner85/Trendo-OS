using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Sichern;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825i: kleine Reste aus den vier Paketen und die Entscheidung zur sparsamen Sicherung.</summary>
[Collection("Claude")]
public class T0825iReste_Ui
{
    static readonly string? Beleg = Environment.GetEnvironmentVariable("TRENDO_T0825I_BELEG");
    static void Bild(MainWindow w, string name) { if (Beleg is null) return; Directory.CreateDirectory(Beleg); Settle(); using var b = Avalonia.Headless.HeadlessWindowExtensions.CaptureRenderedFrame(w); b?.Save(Path.Combine(Beleg, name + ".png")); }
    static void Ruhe(MainWindow w) { for (var i = 0; i < 4; i++) { Settle(); w.UpdateLayout(); } }
    static Rect Im(Control c, Visual oben) => new Rect(c.Bounds.Size).TransformToAABB(c.TransformToVisual(oben)!.Value);

    [AvaloniaTheory(DisplayName = "T-0825i 7: Läuft etwas, ist im Fenster immer genau ein „Abbrechen“ ganz zu sehen, auch klein, nicht maximiert und mit Knopfleiste; es bricht wirklich ab")]
    [InlineData(1600, 1000, 820, 460, true)]
    [InlineData(1100, 700, 700, 420, true)]
    [InlineData(1600, 1000, 0, 0, false)]
    public async Task Abbrechen(int breite, int hoehe, int fb, int fh, bool leiste)
    {
        var (w, _, _) = Ui.Open(); w.Width = breite; w.Height = hoehe; w.ProgramBand = leiste;
        try
        {
            foreach (var (key, vor) in new[] { (MainWindow.AndroidKey, "an"), (MainWindow.ErwKey, "ew"), (MainWindow.DesktopappKey, "da") })
            {
                w.ProgramSetLevel(UserLevel.Profi); var d = Open(w, key, MainWindow.Programs[key].Templates.First(t => t.Id != "leer").Id); if (w.Windows.Active is { Maximized: var m } f && m == leiste) w.Windows.ToggleMaximize(f.Id); if (leiste) { w.Windows.Resize(w.Windows.AreaW, w.Windows.AreaH); (w.Windows.Active!.W, w.Windows.Active.H) = (fb, fh); w.Windows.Activate(w.Windows.Active.Id); } Ruhe(w);
                var lauf = (Task)typeof(MainWindow).GetMethod("DdArbeit", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(w, [d, key, "Trendo baut gerade. Das dauert einige Minuten.", (Func<CancellationToken, Task<string>>)(async ct => { await Task.Delay(-1, ct); return ""; }), true])!; Ruhe(w);
                var seite = w.ActivePageRoot!; var alle = seite.GetVisualDescendants().OfType<Button>().Where(b => b.Content is "Abbrechen" && b.IsEffectivelyVisible && Ganz(b, w)).ToList(); Bild(w, $"abbrechen-{vor}-{breite}");
                Assert.True(alle.Count == 1, $"{key} ({w.Windows.Rect(w.Windows.Active!)}): {alle.Count} zu sehen ({string.Join(", ", alle.Select(b => b.Name))})"); if (leiste && vor != "da" && breite < 1600) Assert.Equal("prog-abbrechen", alle[0].Name); // T-0825k: seit die hohe Knopfleiste rollt, passt im 820×460-Fenster das eigene „Abbrechen“; der Kopf zeigt nur bei Platzmangel eins if (!leiste) Assert.NotEqual("prog-abbrechen", alle[0].Name);
                alle[0].Press(); await lauf; Ruhe(w); Assert.StartsWith("Abgebrochen", w.ProgramMessage(key)); Assert.DoesNotContain(w.ActivePageRoot!.GetVisualDescendants().OfType<Button>(), b => b.Name == "prog-abbrechen" && b.IsVisible);
            }
        }
        finally { w.Close(); }
        static bool Ganz(Control c, Visual w) => c.GetVisualAncestors().TakeWhile(a => a != w).Append(w).All(a => Im(c, a) is var r && r.X >= -2 && r.Y >= -2 && r.Right <= a.Bounds.Width + 2 && r.Bottom <= a.Bounds.Height + 2);
    }

    [AvaloniaTheory(DisplayName = "T-0825i 7: Lange Meldung im Windows-, Mac- und GNOME-Stil: neben den Menüs, in der Statusleiste oder in der Kopfleiste; nichts überdeckt sich, nichts wird höher")]
    [InlineData("windows", 1600)]
    [InlineData("windows", 1100)]
    [InlineData("mac", 1600)]
    [InlineData("mac", 1100)]
    [InlineData("linux", 1600)]
    [InlineData("linux", 1100)]
    public void Meldung(string stil, int breite)
    {
        static MainWindow Stil(MainWindow w, string s) { w.Show("settings"); Settle(); w.Find<Button>("style-" + s).Press(); Settle(); var n = w.ReopenedAs ?? w; Settle(); return n; }
        const string K = MainWindow.AbgleichKey, lang = "Abgleich fertig: 12 kopiert, 3 verschoben, 2 in den Papierkorb gelegt, 1 übersprungen, weil die Datei gerade offen ist.";
        var (w, _, _) = Ui.Open(); try
        {
            w = Stil(w, stil); w.Width = breite; w.Height = breite == 1600 ? 1000 : 700; w.ProgramBand = false; w.ProgramSetLevel(UserLevel.Profi); Open(w, K).Title = "Bilder und Briefe vom Sommer"; Zeige(""); if (w.Windows.Active is { Maximized: false } f) { w.Windows.ToggleMaximize(f.Id); Zeige(""); }
            double Kopf() => w.ActivePageRoot!.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "prog-band").Bounds.Height; double Unten() => w.ActivePageRoot!.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "prog-status").Bounds.Height; var (h0, u0) = (Kopf(), Unten());
            Zeige(lang); var n = w.ActivePageRoot!.GetVisualDescendants().OfType<SelectableTextBlock>().Single(t => t.Name == "prog-msg"); Bild(w, $"meldung-{stil}-{breite}"); var p = (Grid)n.Parent!; var alt = p.ColumnDefinitions.Count == 7; var ganz = n.TextLayout.TextLines.Sum(z => z.Length) >= lang.Length && !n.TextLayout.TextLines.Any(z => z.HasCollapsed);
            Assert.True(ganz || n.Bounds.Width >= 300, $"nur {n.Bounds.Width:0} px"); if (breite == 1100) Assert.False(alt, "steht noch in der vollen Dokumentzeile"); if (breite == 1600) Assert.True(ganz || n.Bounds.Width >= 600, $"nur {n.Bounds.Width:0} px"); Assert.InRange(Kopf(), 0, h0 + 1); Assert.InRange(Unten(), 0, u0 + 1);
            var r = Im(n, p); Assert.True(r.Right <= p.Bounds.Width + 1 && r.X >= -1); foreach (var c in p.Children.Where(c => c != n && c.IsVisible)) { var q = c.Name == "prog-status-text" ? new Rect(c.Bounds.Position, c.DesiredSize) : c.Bounds; Assert.True(q.Intersect(n.Bounds).Width <= 1 || q.Intersect(n.Bounds).Height <= 1, $"{c.Name ?? c.GetType().Name} liegt unter der Meldung"); }
            Assert.Equal(lang, Avalonia.Automation.AutomationProperties.GetName(n));
        }
        finally { try { w = Stil(w, "trendo"); } finally { w.Close(); } }
        void Zeige(string m) { ((Dictionary<string, string>)typeof(MainWindow).GetField("_progMsg", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(w)!)[K] = m; w.Show(K); Ruhe(w); }
    }

    [AvaloniaFact(DisplayName = "T-0825i 8 (Entscheidung vom 08.12.2026): „Nur Geändertes neu speichern“ ist bei jeder neuen Sicherung aus, in Vorlagen, bei weiteren Aufträgen und in alten Dateien")]
    public void Sparsam_aus()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1200; const string K = MainWindow.SicherungKey; try
        {
            foreach (var t in MainWindow.Programs[K].Templates) { var d = Open(w, K, t.Id); Assert.All(Sicherung.Lesen(d.Data).Auftraege, a => Assert.False(a.NurGeaendert)); Assert.False(w.Find<CheckBox>("sb-geaendert").IsChecked); }
            Assert.False(Sicherung.NeuerAuftrag(new SicherBuch()).NurGeaendert); Assert.False(System.Text.Json.JsonSerializer.Deserialize<SicherAuftrag>("{}")!.NurGeaendert);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825i 7: Der Installer sagt, dass das schnelle Setup den Lizenztext nicht anzeigt; die Dokumentation nennt fehlende PDF-Zeichen schon vor dem Export in der Statusleiste")]
    public void Hinweise()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000; w.ProgramBand = false; try
        {
            var i = Open(w, MainWindow.InstallerKey, "leer"); i.Edit("Ansicht", x => x["ansicht"] = "installation"); w.Show(MainWindow.InstallerKey); Settle(); Assert.Contains(w.ActivePageRoot!.GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.Contains("Das schnelle Setup zeigt ihn nicht an.") == true);
            var d = Open(w, MainWindow.DokuKey, "beispiel"); string Unten() => w.ActivePageRoot!.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "prog-status-text").Text!; Assert.DoesNotContain("PDF", Unten());
            d.Edit("Text", x => x["seiten"]![0]!["text"] = "# Obst\n\nEine Birne 🍐 ist reif.\n"); w.Show(MainWindow.DokuKey); Settle(); Assert.EndsWith("Im PDF fehlt: 🍐", Unten()); Menue(w, MainWindow.DokuKey, "dk-pruefen"); w.Show(MainWindow.DokuKey); Settle(); Assert.Contains(w.ActivePageRoot!.GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.Contains("Im PDF fehlt dieses Zeichen: 🍐") == true);
        }
        finally { w.Close(); }
    }
}
