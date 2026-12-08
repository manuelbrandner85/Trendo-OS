using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Entwickeln.Setup;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Sichern;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0825k Abschnitt B am echten Knopf: Meldung im kleinen Fenster, Lesen im Hintergrund, Zurücknehmen, freie Exportnamen, Godot-Absturz.</summary>
[Collection("Claude")]
public class T0825kReste_Ui
{
    static void Meldung(MainWindow w, string key, string m) { ((Dictionary<string, string>)typeof(MainWindow).GetField("_progMsg", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(w)!)[key] = m; w.Show(key); for (var i = 0; i < 4; i++) { Settle(); w.UpdateLayout(); } }

    [AvaloniaTheory(DisplayName = "T-0825k B6: Im kleinen Fenster mit Knopfleiste ist die Meldung ganz zu lesen, kein Menü weicht, nichts überdeckt sich")]
    [InlineData(1100, MainWindow.AbgleichKey)]
    [InlineData(900, MainWindow.AbgleichKey)]
    [InlineData(1100, MainWindow.InstallerKey)]
    [InlineData(900, MainWindow.InstallerKey)]
    public void Meldung_klein(int breite, string key)
    {
        const string text = "Trendo hat den Ordner gelesen. Prüf Name, Version und Herausgeber, dann kannst du weitermachen."; var (w, _, _) = Ui.Open(); w.Width = breite; w.Height = 700; w.ProgramBand = true; w.ProgramSetLevel(UserLevel.Profi);
        try
        {
            w.ProgramNew(key, "leer").Title = "Bilder und Briefe vom Sommer"; Meldung(w, key, ""); if (w.Windows.Active is { Maximized: false } f) w.Windows.ToggleMaximize(f.Id); Meldung(w, key, ""); string[] Menues() => [.. w.ActivePageRoot!.GetVisualDescendants().OfType<MenuItem>().Where(m => m.IsEffectivelyVisible && m.Bounds.Width > 0).Select(m => m.Header?.ToString() ?? "")]; var vorher = Menues();
            Meldung(w, key, text); var n = w.ActivePageRoot!.GetVisualDescendants().OfType<SelectableTextBlock>().Single(t => t.Name == "prog-msg");
            Assert.True(n.TextLayout.TextLines.Sum(z => z.Length) >= text.Length && !n.TextLayout.TextLines.Any(z => z.HasCollapsed), $"nur {n.Bounds.Width:0} px"); Assert.Equal(vorher, Menues());
            foreach (var c in ((Grid)n.Parent!).Children.Where(c => c != n && c.IsVisible)) { var q = c.Bounds.Intersect(n.Bounds); Assert.True(q.Width <= 1 || q.Height <= 1, $"{c.Name ?? c.GetType().Name} liegt unter der Meldung"); }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825k B14 Installer: Der Programmordner wird im Hintergrund gelesen, „Abbrechen“ lässt die Angaben, wie sie waren, Schließen hält nicht auf", Timeout = 120_000)]
    public async Task Ordner_hintergrund()
    {
        const string K = MainWindow.InstallerKey; var (w, _, root) = Ui.Open(); var o = Directory.CreateDirectory(Path.Combine(root, "Programm")).FullName; for (var i = 0; i < 3000; i++) File.WriteAllText(Path.Combine(o, $"d{i}.txt"), "x"); File.WriteAllText(Path.Combine(o, "Zettel.exe"), "x");
        try
        {
            var d = Open(w, K); w.IbOrdner(d, o); Assert.True(w.DdLaeuft(K)); Assert.Equal("", MainWindow.IbBuchVon(d).Ordner); w.DdAbbrechen(K); await T0825aHilfe.Fertig(w, K, 30_000); Assert.Contains("Abgebrochen", w.ProgramMessage(K)); Assert.Equal("", MainWindow.IbBuchVon(d).Ordner);
            w.IbOrdner(d, o); await T0825aHilfe.Fertig(w, K, 60_000); Assert.Equal((o, "Zettel.exe"), (MainWindow.IbBuchVon(d).Ordner, MainWindow.IbBuchVon(d).Haupt)); w.IbOrdner(d, o); Assert.True(w.DdLaeuft(K));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825k B14/B12 Abgleich: „Verschieben zurücknehmen“ läuft im Hintergrund; nach Abbrechen bleibt der Rest zurücknehmbar; die Meldung warnt vor dem nächsten Abgleich", Timeout = 120_000)]
    public async Task Zuruecknehmen()
    {
        const string K = MainWindow.AbgleichKey; const int N = 300; var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; var korb = new OrdnerPapierkorb(Path.Combine(root, "korb")); MainWindow.PapierkorbOverride = korb;
        try
        {
            string l = Directory.CreateDirectory(Path.Combine(root, "Links")).FullName, r = Directory.CreateDirectory(Path.Combine(root, "Rechts")).FullName; for (var i = 0; i < N; i++) { File.WriteAllText(Path.Combine(l, $"neu{i}.txt"), "inhalt " + i); File.WriteAllText(Path.Combine(r, $"alt{i}.txt"), "inhalt " + i); }
            var d = w.ProgramNew(K, "leer"); w.FsSetzeOrdner(d, true, l); w.FsSetzeOrdner(d, false, r); w.FsVergleichen(d); await Da(); w.FsFragen(d); w.Show(K); Settle(); Tap(w, "fs-run-yes"); await Da(); Settle(); Assert.Contains($"{N} verschoben", w.ProgramMessage(K));
            Tap(w, "fs-um-zurueck"); Tap(w, "fs-um-yes"); Assert.False(w.FsLauf!.IsCompleted); Tap(w, "fs-cancel"); await Da(); Settle(); int Alt() => Directory.GetFiles(r, "alt*").Length; var n = Alt(); Assert.Equal(N, n + Directory.GetFiles(r, "neu*").Length);
            if (n < N) { Assert.Contains("kannst du noch zurücknehmen", w.ProgramMessage(K)); w.Show(K); Settle(); Tap(w, "fs-um-zurueck"); Tap(w, "fs-um-yes"); await Da(); Settle(); }
            Assert.Equal(N, Alt()); Assert.Contains("Der nächste Abgleich verschiebt sie wieder", w.ProgramMessage(K)); Assert.Empty(korb.Weggeworfen);
        }
        finally { MainWindow.PapierkorbOverride = null; w.Close(); }
        Task Da() => Until(() => w.FsLauf is { IsCompleted: true }, 60_000, () => w.ProgramMessage(K));
    }

    [AvaloniaFact(DisplayName = "T-0825k B17: Adressbuch zweimal sichern ergibt zwei Dateien, die erste bleibt")]
    public void Export_frei()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100; var alt = MainWindow.MailDraftFolder; var o = MainWindow.MailDraftFolder = Directory.CreateDirectory(Path.Combine(root, "entwuerfe")).FullName;
        try
        {
            foreach (var (b, f) in new[] { ("ab-vcf-export", "kontakte.vcf"), ("ab-csv-export", "kontakte.csv") }) { File.WriteAllText(Path.Combine(o, f), "meins"); w.Show("kontakte"); Settle(); w.Find<Button>(b).Press(); Settle(); Assert.Equal("meins", File.ReadAllText(Path.Combine(o, f))); Assert.True(File.Exists(Path.Combine(o, f.Replace(".", " (2).")))); }
        }
        finally { MainWindow.MailDraftFolder = alt; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825k B17: Kein Export mit festem Namen schreibt mehr ohne freien Namen (Adressen, Kalender, Listen)")]
    public void Export_liste()
    {
        var src = Path.Combine(T0808Wurzel(), "src", "Trendo.App"); var namen = new[] { "\"kontakte.vcf\"", "\"kontakte.csv\"", "\"etiketten.pdf\"", "\"kalender.ics\"", "\"termine.ics\"", "\"lesezeichen.html\"", "\"aufgaben.ics\"", "\"softwareliste.csv\"", "\"ablaufplan.csv\"", "\"wochenplan.csv\"", "\"alarmregeln.json\"", "\"girocode.txt\"" };
        var zeilen = Directory.GetFiles(src, "MainWindow.*.cs").SelectMany(f => File.ReadLines(f).Where(z => z.Contains("Path.Combine(") && namen.Any(z.Contains)).Select(z => (Path.GetFileName(f), z))).ToList();
        Assert.True(zeilen.Count >= 12); Assert.Empty(zeilen.Where(z => !z.z.Contains("ExportFrei(")).Select(z => z.Item1 + ": " + z.z.Trim()));
    }
    static string T0808Wurzel() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (d is not null && !File.Exists(Path.Combine(d.FullName, "src", "Trendo.App", "Trendo.App.csproj"))) d = d.Parent; if (d is null) Assert.Skip("Quelltext nicht da."); return d.FullName; }

    [AvaloniaTheory(DisplayName = "T-0825k B16: Stürzt Godot ab, versucht Trendo es einmal neu und sagt das; bleibt es dabei, steht „Godot ist abgestürzt. Prüf noch einmal.“; ein Fehler im Projekt wird nie wiederholt")]
    [InlineData("import", 1)]
    [InlineData("import", 2)]
    [InlineData("pruefung", 1)]
    [InlineData("pruefung", 2)]
    [InlineData("projekt", 0)]
    public void Godot(string wo, int mal)
    {
        var (w, _, root) = Ui.Open(); try
        {
            var d = w.ProgramNew("spiele-programm", "leer"); var p = Directory.CreateDirectory(Path.Combine(root, "godot")).FullName; d.Set("godotProject", p, "Godot-Projekt"); w.EngineProbeOverride = () => EngineTargets.Summary([], _ => "", [], [("4.4-stable", "G.exe")], null, _ => false); var runs = new List<string>(); var weg = 0;
            w.EngineRunOverride = (_, a) =>
            {
                var import = a.Contains("--import"); var level = a.Contains("res://tests/check_level.gd"); runs.Add(import ? "import" : level ? "level" : "sonst");
                if ((wo == "import" && import || wo == "pruefung" && level) && weg++ < mal) return (-1073741819, ""); if (wo == "projekt" && level) return (1, "TRENDO-FEHLER kein Ziel"); return (0, import ? "" : "TRENDO-OK gut");
            };
            w.GameEngineTest(d, "godot"); var b = w.LastEngineReport;
            if (wo == "projekt") { Assert.Single(runs, "level"); Assert.Contains("⚠ kein Ziel", b); return; }
            Assert.Equal(2, runs.Count(r => r == (wo == "import" ? "import" : "level"))); if (mal == 2) Assert.Contains("⚠ Godot ist abgestürzt. Prüf noch einmal.", b); else { Assert.DoesNotContain("⚠", b); Assert.Contains("einmal abgestürzt", b); } if (wo == "import" && mal == 2) Assert.DoesNotContain("level", runs);
        }
        finally { w.Close(); }
    }
}
