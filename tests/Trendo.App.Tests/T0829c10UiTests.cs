using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Trendo.App;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0829c10: In „Tabelle“ liegen Knopfleiste, Formelleiste, Gitter, Blattreiter und Statuszeile untereinander und überdecken sich nie.</summary>
public class T0829c10UiTests
{
    static void Pump() { for (var i = 0; i < 4; i++) Avalonia.Threading.Dispatcher.UIThread.RunJobs(); }
    static readonly int[] Hoehen = [600, 720, 900, 1080], Breiten = [1000, 1280, 1440, 1920];

    /// <summary>Lage im Fenster: ganze Fläche des Teils, ohne Rücksicht auf Abschneiden. Beide Ecken umrechnen – die Seite ist je nach Fenster verkleinert.</summary>
    static Rect Lage(MainWindow w, Visual v) => v.TransformToVisual(w) is { } m ? new Rect(v.Bounds.Size).TransformToAABB(m) : throw new InvalidOperationException(v.Name + " ist nicht im Fenster");

    [AvaloniaTheory(DisplayName = "T-0829c10 Tabelle: Formelleiste, Gitter und Blattreiter überlappen nie (4 Höhen, 4 Breiten, Knopfleiste an/aus, mit und ohne CSV-Hinweis)")]
    [InlineData("trendo")] [InlineData("windows")] [InlineData("mac")] [InlineData("linux")]
    public void Kein_Ueberlappen(string stil)
    {
        var (w0, _, root) = Ui.Open(); var w = w0; var schlecht = new List<string>(); var faelle = new HashSet<string>(); var masse = new List<string>();
        if (stil != "trendo") { w0.Show("settings"); Pump(); w0.Find<Button>("style-" + stil).Press(); Pump(); w = w0.ReopenedAs ?? w0; Pump(); }
        Assert.Equal(stil, MainWindow.StyleNow); var f = Path.Combine(root, "kunden.csv");
        try
        {
            foreach (var hinweis in new[] { false, true })
            {
                File.WriteAllText(f, hinweis ? "Nr.;PLZ;Fax;Menge\n001;01067;0351 123456;05" : "Artikel;Menge\na;05"); w.SheetOpen(f);
                foreach (var band in new[] { true, false }) foreach (var h in Hoehen) foreach (var b in Breiten)
                {
                    w.ProgramBand = band; w.Width = b; w.Height = h; Pump(); w.Show("tabelle"); Pump(); w.UpdateLayout(); Pump(); Assert.Equal((b, h), ((int)w.ClientSize.Width, (int)w.ClientSize.Height));
                    var fall = $"{stil} {b}×{h} {(band ? "mit" : "ohne")} Leiste{(hinweis ? " mit Hinweis" : "")}"; Assert.Equal(hinweis, w.TryFind<Border>("tabelle-csv-hinweis") is not null);
                    var leiste = w.TryFind<Control>("tabelle-ribbon"); var formel = Lage(w, w.Find<TextBox>("tabelle-formula")); var gitter = Lage(w, (Visual)w.Find<SheetGridView>("tabelle-grid").Parent!.Parent!); var reiter = Lage(w, w.Find<Control>("tabelle-sheets").GetVisualChildren().First()); var status = Lage(w, w.Find<TextBlock>("tabelle-status"));
                    var seite = Lage(w, w.Find<Border>("tabelle-page-root")); masse.Add($"{fall}: Formel {formel.Top:0}-{formel.Bottom:0}, Gitter {gitter.Top:0}-{gitter.Bottom:0}, Reiter {reiter.Top:0}-{reiter.Bottom:0}, Status {status.Top:0}-{status.Bottom:0}, Seite {seite.Top:0}-{seite.Bottom:0}");
                    void Muss(bool ok, string was) { if (!ok) { faelle.Add(fall); schlecht.Add($"{was}: {masse[^1]}"); } }
                    if (leiste is { IsEffectivelyVisible: true, Bounds.Height: > 0 }) Muss(Lage(w, leiste).Bottom <= formel.Top + 0.5, "Leiste über Formel");
                    Muss(w.Find<TextBox>("tabelle-formula").Bounds.Height >= 24, "Formelleiste gestaucht"); Muss(formel.Bottom <= gitter.Top + 0.5, "Gitter über Formelleiste"); Muss(gitter.Bottom <= reiter.Top + 0.5, "Gitter über Blattreiter"); Muss(reiter.Bottom <= status.Top + 0.5, "Reiter über Status");
                    /* Kopf und zwei Zeilen; mit den breiteren Ersatzschriften der Tests bricht der Hinweis um */ Muss(w.Find<SheetGridView>("tabelle-grid").Bounds.Height >= 70, "Gitter zu klein"); Muss(status.Bottom <= seite.Bottom + 0.5, "unten abgeschnitten"); if (b == 1440 && h is 600 or 900) Bild(w, fall);
                }
            }
            if (Environment.GetEnvironmentVariable("TRENDO_BILD_ORDNER") is { Length: > 0 } dir) File.WriteAllLines(Path.Combine(dir, stil + ".txt"), masse);
            Assert.True(schlecht.Count == 0, $"{faelle.Count} von {masse.Count} Fenstern\n" + string.Join("\n", schlecht));
        }
        finally { w.Close(); }
    }

    /// <summary>Mit TRENDO_TEST_BILDER=1 und TRENDO_BILD_ORDNER Bilder zum Ansehen ablegen (nie im Repo).</summary>
    static void Bild(MainWindow w, string name)
    {
        if (Environment.GetEnvironmentVariable("TRENDO_TEST_BILDER") != "1" || Environment.GetEnvironmentVariable("TRENDO_BILD_ORDNER") is not { Length: > 0 } dir) return;
        for (var i = 0; i < 40; i++) { Pump(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Thread.Sleep(30); }
        w.CaptureRenderedFrame()?.Save(Path.Combine(dir, name.Replace(' ', '_').Replace('×', 'x') + ".png"));
    }
}
