using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0816 (Design-Etappe A, D1 + D9): Leisten in allen Bedienstilen bei 1366 × 768 und 1920 × 1080, Größe 100 und 130 %,
/// mit 10 angehefteten Studios, Web-Apps und zehn Fenstern. Die Lage prüft <see cref="MainWindow.ShellAudit"/> am Baum dieses Testfensters;
/// abgeschnittene Texte braucht echte Schrift und prüft deshalb das Render-Werkzeug (Skia + Inter) im selben Ablauf.</summary>
public class T0816Leiste_Ui
{
    static readonly string[] Pages = ["brief", "spiele", "3d", "settings", "werkzeuge", "office", "downloads", "medien", "ki", "projects"];

    static MainWindow Open(string style, int width, int height, double scale, int pins, int webApps = 0)
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root); lock (Roots) Roots.Add(root);
        var s = UserSettings.Load(root);
        s.SetupDone = true; s.Style = style; s.UiScale = scale;
        s.PinnedStudios = [.. StudioCatalog.ById.Keys.Where(StudioCatalog.InOverview).Take(pins)];
        s.Save(root);
        var core = new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher());
        foreach (var app in WebApps.Catalog.Take(webApps)) WebApps.Install(root, app.Id, core.Audit, Principal.LocalOwner);
        var w = new MainWindow(core, new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = width, Height = height };
        w.ProgramSetLevel(UserLevel.Erweitert);
        w.FreigabeConfirm = _ => Task.FromResult(true);
        w.Show();
        Settle(w);
        return w;
    }

    static void Settle(MainWindow w) { for (var i = 0; i < 4; i++) { W2Ui.Settle(); w.UpdateLayout(); } }

    /// <summary>Bedienstil ist statisch: nach dem Test wieder Trendo (ein Fenster mit Trendo-Einstellungen setzt ihn zurück).</summary>
    static readonly List<string> Roots = [];
    static void Reset()
    {
        var w = Open("trendo", 1366, 768, 1.0, 0); w.Close();
        lock (Roots)
        {
            foreach (var r in Roots) try { Directory.Delete(r, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* noch offen – bleibt im eigenen Temp-Ordner */ }
            Roots.Clear();
        }
    }

    public static TheoryData<string> Styles => new() { "trendo", "windows", "mac", "linux" };

    [AvaloniaTheory(DisplayName = "T-0816 D1: Startseite mit 10 Anheftungen (Trendo zusätzlich 5 Web-Apps), 1366 × 768 und 1920 × 1080, Größe 100 und 130 % – nichts ragt über die Leiste, Leiste nicht über den Spalten, keine Mac-Lücken, Windows-Infobereich frei")]
    [MemberData(nameof(Styles))]
    public void Startseite_mit_Anheftungen(string style)
    {
        var bad = new List<string>();
        try
        {
            foreach (var (wd, ht) in new[] { (1366, 768), (1920, 1080) })
                foreach (var k in new[] { 1.0, 1.3 })
                {
                    var w = Open(style, wd, ht, k, pins: 10, webApps: style == "trendo" ? 5 : 0);
                    try { w.Show("start"); Settle(w); bad.AddRange(w.ShellAudit(false, $"{style} {wd}×{ht} {k * 100:0} % Startseite: ")); }
                    finally { w.Close(); }
                }
        }
        finally { Reset(); }
        Assert.True(bad.Count == 0, string.Join(Environment.NewLine, bad.Distinct().Take(40)));
    }

    [AvaloniaTheory(DisplayName = "T-0816 D1: zehn offene Fenster – Einträge in der Leiste mit Überlauf, Fenster enden über der Leiste, Infobereich frei")]
    [MemberData(nameof(Styles))]
    public void Zehn_Fenster(string style)
    {
        var bad = new List<string>();
        try
        {
            foreach (var (wd, ht) in new[] { (1366, 768), (1920, 1080) })
                foreach (var k in new[] { 1.0, 1.3 })
                {
                    var w = Open(style, wd, ht, k, pins: 10);
                    try
                    {
                        foreach (var p in Pages) { w.Show(p); Dispatcher.UIThread.RunJobs(); }
                        Settle(w);
                        bad.AddRange(w.ShellAudit(false, $"{style} {wd}×{ht} {k * 100:0} % zehn Fenster: "));
                    }
                    finally { w.Close(); }
                }
        }
        finally { Reset(); }
        Assert.True(bad.Count == 0, string.Join(Environment.NewLine, bad.Distinct().Take(40)));
    }

    [AvaloniaFact(DisplayName = "T-0816 D1: Startmenü öffnet über der Leiste (wie Windows 11), nicht über ihr – bei 1366 × 768 und 1920 × 1080, Größe 100 und 130 %")]
    public void Startmenue_ueber_der_Leiste()
    {
        var bad = new List<string>();
        try
        {
            foreach (var (wd, ht) in new[] { (1366, 768), (1920, 1080) })
                foreach (var k in new[] { 1.0, 1.3 })
                {
                    var w = Open("trendo", wd, ht, k, pins: 5);
                    try { w.Show("start"); w.OpenStartMenu(); Settle(w); Assert.True(w.StartMenuOpen); bad.AddRange(w.ShellAudit(false, $"{wd}×{ht} {k * 100:0} %: ")); }
                    finally { w.Close(); }
                }
        }
        finally { Reset(); }
        Assert.True(bad.Count == 0, string.Join(Environment.NewLine, bad.Distinct()));
    }

    [AvaloniaFact(DisplayName = "T-0816 D1: Windows-Stil mit zehn Fenstern bei 1366 × 768, Größe 130 % – die Taskleiste nutzt den freien Platz (nicht alles landet in „Weitere“)")]
    public void Windows_Leiste_nutzt_den_Platz()
    {
        try
        {
            var w = Open("windows", 1366, 768, 1.3, pins: 10);
            try
            {
                foreach (var p in Pages) { w.Show(p); Dispatcher.UIThread.RunJobs(); }
                Settle(w);
                var shown = w.GetVisualDescendants().OfType<Button>().Count(b => b.IsEffectivelyVisible && b.Name is { } n && (n.StartsWith("os-task-", StringComparison.Ordinal) || n.StartsWith("os-app-", StringComparison.Ordinal)));
                Assert.True(shown >= 3, $"nur {shown} Symbole sichtbar, in „Weitere“: {string.Join(", ", w.OsOverflowNames)}");
                Assert.Empty(w.ShellAudit(false));
            }
            finally { w.Close(); }
        }
        finally { Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 D1: Prüfung erkennt eine Reihe außerhalb der Leiste (Gegenprobe: der Wächter schlägt an)")]
    public void Pruefung_schlaegt_an()
    {
        var w = Open("trendo", 1366, 768, 1.0, pins: 0);
        try
        {
            w.Show("start"); Settle(w);
            Assert.Empty(w.ShellAudit(false));
            // Gegenprobe: ein Leisten-Eintrag wird künstlich sehr breit
            var b = w.GetVisualDescendants().OfType<Button>().First(x => x.Name == "dock-files" && x.IsEffectivelyVisible);
            b.Margin = new Avalonia.Thickness(0, 0, 4000, 0);
            Settle(w);
            var bad = w.ShellAudit(false);
            Assert.Contains(bad, x => x.Contains("ragt", StringComparison.Ordinal));
            b.Margin = default; Settle(w);
            Assert.Empty(w.ShellAudit(false));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 D9: Prüfung erkennt von Hand gekürzte Namen („Wissen…“) und lässt ganze Wörter durch (Gegenprobe)")]
    public void Handgekuerzt_wird_erkannt()
    {
        var cut = new TextBlock { Text = "Wissen…" };
        var host = new Button { Content = cut };
        Avalonia.Automation.AutomationProperties.SetName(host, "Wissen & Lernen");
        var win = new Window { Content = host, Width = 300, Height = 100 }; win.Show(); W2Ui.Settle();
        try
        {
            Assert.True(MainWindow.ManuallyCut(cut));
            cut.Text = "Wissen"; Assert.False(MainWindow.ManuallyCut(cut));
            cut.Text = "Lädt…"; Avalonia.Automation.AutomationProperties.SetName(host, "Lädt…"); Assert.False(MainWindow.ManuallyCut(cut)); // Ladehinweis ist kein gekürzter Name
        }
        finally { win.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 D1: Überlauf – bei schmaler Fläche wandern die letzten Einträge in „Weitere (n)“, die Liste ruft dieselbe Funktion auf; Hover hebt nur leicht an, ohne zu vergrößern")]
    public void Ueberlauf_und_Hover()
    {
        var w = Open("trendo", 1366, 768, 1.3, pins: 10, webApps: 5);
        try
        {
            w.Show("start"); Settle(w);
            Assert.NotEmpty(w.DockOverflowNames);
            var more = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "dock-more");
            Assert.True(more.IsEffectivelyVisible);
            var word = more.GetVisualDescendants().OfType<TextBlock>().First(t => t.Name == "dock-more-word");
            Assert.Equal($"Weitere ({w.DockOverflowNames.Count})", word.Text);
            Assert.Contains(w.DockOverflowNames, n => n.StartsWith("pinbar-", StringComparison.Ordinal));
            // Eintrag aus der Liste öffnet das Studio wie der Knopf selbst
            var pin = w.DockOverflowNames.First(n => n.StartsWith("pinbar-", StringComparison.Ordinal));
            more.Flyout!.ShowAt(more); W2Ui.Settle();
            var item = ((MenuFlyout)more.Flyout).Items.OfType<MenuItem>().First(i => i.Name == "dock-more-item-" + pin);
            item.Items.OfType<MenuItem>().First(i => i.Name == "dock-more-open-" + pin).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); Settle(w);
            Assert.NotNull(w.Windows.Active);
            Assert.Equal(pin["pinbar-".Length..], w.WindowStudioForTests(w.Windows.Active!.Id)); // genau dieses Studio (Gegenprüfung S9)
            more.Flyout.Hide();
            // Hover: leicht anheben, keine Vergrößerung
            w.Show("start"); Settle(w);
            // nach dem Öffnen und Wechseln bleibt die Leiste nicht eingeklappt (früher: alle Einträge im Überlauf, obwohl Platz war)
            var (avail, need) = w.DockFitForTests();
            Assert.True(need <= avail + 1, $"Leiste {need:0} breit, Platz {avail:0}");
            var files = w.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "dock-files");
            Assert.True(w.DockHoverForTests("dock-files"), $"dock-files: gefunden {files is not null}, sichtbar {files?.IsVisible}, wirksam {files?.IsEffectivelyVisible}, Platz/Bedarf: {w.DockFitForTests()}, Überlauf: {string.Join(", ", w.DockOverflowNames.Take(3))}");
            var s = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "dock-files");
            Assert.True(s.Background is Avalonia.Media.ISolidColorBrush { Color.A: > 0 }, "Hover zeigt eine helle Hinterlegung");
            Assert.Empty(w.ShellAudit(false));
        }
        finally { w.Close(); Reset(); }
    }

    /// <summary>D9: abgeschnittene Texte mit echter Schrift. Läuft das gebaute Render-Werkzeug im Prüfmodus (alle Stile, beide Größen, 100/130 %).</summary>
    [AvaloniaFact(DisplayName = "T-0816 D9: kein abgeschnittener Text in Leiste, Seitenleiste und Startseite – echte Schrift (Render-Werkzeug), alle Stile, 1366 × 768 und 1920 × 1080, Größe 100/130 %")]
    public void Texte_echte_Schrift()
    {
        var repo = AppContext.BaseDirectory;
        while (repo is not null && !File.Exists(Path.Combine(repo, "Trendo.sln"))) repo = Path.GetDirectoryName(repo);
        Assert.NotNull(repo);
        // Gegenprüfung B3: kein Überspringen. Das Werkzeug wird mit dem Testprojekt gebaut (ProjectReference); fehlt es oder enthält es eine andere
        // Trendo-Fassung als dieser Testlauf, ist das ein Fehlschlag – sonst prüfte der Test alten Code.
        var config = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar)).Parent!.Name; // Release oder Debug
        var toolDir = Path.Combine(repo!, "tools", "Trendo.Render", "bin", config, "net10.0");
        var exe = Path.Combine(toolDir, OperatingSystem.IsWindows() ? "Trendo.Render.exe" : "Trendo.Render");
        Assert.True(File.Exists(exe), $"Render-Werkzeug fehlt ({exe}) – es wird mit dem Testprojekt gebaut: dotnet build tests/Trendo.App.Tests -c {config}");
        static string Sha(string f) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(f)));
        Assert.True(Sha(Path.Combine(toolDir, "TrendoOS.dll")) == Sha(Path.Combine(AppContext.BaseDirectory, "TrendoOS.dll")), "Render-Werkzeug enthält eine andere Trendo-Fassung als dieser Testlauf – neu bauen");
        var dir = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var outFile = Path.Combine(dir, "befunde.txt");
            var psi = new ProcessStartInfo(exe, [outFile]) { WorkingDirectory = repo, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
            psi.Environment["TRENDO_LEISTE_AUDIT"] = "1";
            using var p = Process.Start(psi)!;
            var stdout = p.StandardOutput.ReadToEndAsync(); var stderr = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(TimeSpan.FromMinutes(15))) { p.Kill(true); Assert.Fail("Prüflauf dauerte länger als 15 Minuten."); }
            Assert.True(p.ExitCode == 0, $"Render-Werkzeug endete mit {p.ExitCode}: {stdout.Result} {stderr.Result}");
            // 4 Stile × 2 Größen × 2 Skalierungen × Szenen (Trendo 3: Startseite, ohne Web-Apps, zehn Fenster; sonst 2) = 12 + 24 = 36 Fälle
            var m = System.Text.RegularExpressions.Regex.Match(stdout.Result, @"in (\d+) F");
            Assert.True(m.Success && m.Groups[1].Value == "36", $"erwartet 36 Prüffälle: {stdout.Result}");
            var found = File.ReadAllLines(outFile);
            Assert.True(found.Length == 0, $"{found.Length} Befunde:{Environment.NewLine}" + string.Join(Environment.NewLine, found.Distinct().Take(60)));
        }
        finally { try { Directory.Delete(dir, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* eigener Temp-Ordner, wird beim nächsten Aufräumen entfernt */ } }
    }
}
