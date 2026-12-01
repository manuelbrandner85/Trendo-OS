using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.VisualTree;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0801 (Teil D, Oberfläche): statische Pinsel unveränderlich, Kopfzeile der Programm-Hülle passt in „Einfach“ mit „Mehr Werkzeuge“ (Rezepte-Restfund),
/// „Text prüfen“ findet das Wörterbuch aus dem LibreOffice im Trendo-Werkzeugordner, langer Pfad im Claude-Ordner-Abgleich.</summary>
[Collection("Claude")]
public class T0801AltRest_Ui(ITestOutputHelper log)
{
    // ---------- 6. Statische Pinsel ----------

    [AvaloniaFact(DisplayName = "T-0801 P6: alle statischen Pinsel und Stifte der App sind unveränderlich (kein Thread-Besitz, kein versehentliches Umfärben aller Nutzer)")]
    public void Pinsel_unveraenderlich()
    {
        var falsch = new List<string>();
        foreach (var t in typeof(MainWindow).Assembly.GetTypes().Where(t => !t.ContainsGenericParameters))
        {
            try { RuntimeHelpers.RunClassConstructor(t.TypeHandle); } catch (TypeInitializationException) { continue; }
            foreach (var f in t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (!(typeof(IBrush).IsAssignableFrom(f.FieldType) || typeof(IPen).IsAssignableFrom(f.FieldType) || typeof(IDashStyle).IsAssignableFrom(f.FieldType))) continue;
                if (f.GetValue(null) is AvaloniaObject) falsch.Add($"{t.Name}.{f.Name}");
            }
        }
        log.WriteLine(falsch.Count == 0 ? "keine veränderlichen statischen Pinsel" : string.Join(", ", falsch));
        Assert.Empty(falsch);
    }

    [AvaloniaFact(DisplayName = "T-0801 P6: Zeitleiste, Tagesplan und Comic zeichnen fehlerfrei, nachdem ihre statischen Pinsel auf einem fremden Thread entstanden sind")]
    public void Pinsel_fremder_thread()
    {
        // Vorher: veränderliche SolidColorBrush gehörten dem Thread, der den statischen Aufbau auslöste – das erste Zeichnen in der Oberfläche warf
        // „The calling thread cannot access this object“ (Befund T-0688/T-0788). Jeder Typ einzeln, damit die Klasse noch nicht aufgebaut ist.
        var typen = new[] { "Trendo.App.KeyTimeline", "Trendo.App.DayTimeline", "Trendo.App.LevelCanvas", "Trendo.App.TextPageView", "Trendo.App.PlaytestCanvas" };
        var fehler = new List<string>();
        foreach (var name in typen)
        {
            var t = typeof(MainWindow).Assembly.GetType(name);
            if (t is null) { fehler.Add(name + " fehlt"); continue; }
            var th = new Thread(() => RuntimeHelpers.RunClassConstructor(t.TypeHandle)); th.Start(); th.Join();
            foreach (var f in t.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).Where(f => typeof(IBrush).IsAssignableFrom(f.FieldType) || typeof(IPen).IsAssignableFrom(f.FieldType)))
            {
                try
                {
                    var v = f.GetValue(null);
                    if (v is IBrush b) _ = new Border { Background = b }.Background!.Opacity; // Zugriff im Oberflächen-Thread
                    if (v is AvaloniaObject ao) ao.VerifyAccess();
                }
                catch (InvalidOperationException e) { fehler.Add($"{t.Name}.{f.Name}: {e.Message}"); }
            }
        }
        Assert.Empty(fehler);
    }

    // ---------- 7. Rezepte-Restfund: Kopfzeile ----------

    static void Settle2() => Settle();

    [AvaloniaTheory(DisplayName = "T-0801 P7 (Befund T-0787): in „Einfach“ nach „Mehr Werkzeuge“ passt die Kopfzeile bei 1600 px – die Stufenwahl ragt nicht rechts hinaus und ist echt klickbar")]
    [InlineData(MainWindow.RzKey)]
    [InlineData(MainWindow.RefKey)]
    public void Kopfzeile_passt(string key)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Einfach);
            w.Show(key); Settle2();
            RealClick(w, w.GetLogicalDescendants().OfType<Button>().First(b => b.Name?.StartsWith("prog-tpl-") == true && b.IsEffectivelyVisible)); Settle2();
            Assert.NotNull(w.ProgramActive(key));
            RealClick(w, w.Find<Button>("prog-tools-more")); Settle2();
            var band = w.GetLogicalDescendants().OfType<Border>().First(b => b.Name == "prog-band" && b.IsEffectivelyVisible);
            var bandRechts = band.TranslatePoint(new Point(band.Bounds.Width, 0), w)!.Value.X;
            foreach (var n in new[] { "prog-level-einfach", "prog-level-erweitert", "prog-level-profi", "prog-tools-more", "btn-help" })
            {
                var c = w.Find<Control>(n);
                var r = c.TranslatePoint(new Point(c.Bounds.Width, 0), w)!.Value.X;
                log.WriteLine($"{key} {n}: rechts {r:0} (Kopfzeile bis {bandRechts:0}, Fenster {w.Bounds.Width:0})");
                Assert.True(r <= bandRechts + 0.5 && r <= w.Bounds.Width, $"{n} ragt hinaus: {r:0} > {bandRechts:0}");
            }
            RealClick(w, w.Find<Button>("prog-level-profi")); Settle2(); // echter Zeigerklick statt Klick-Ereignis
            Assert.Equal(UserLevel.Profi, w.ProgramLevel);
        }
        finally { w.ProgramSetLevel(UserLevel.Erweitert); w.Close(); }
    }

    // ---------- 8. LibreOffice aus dem Werkzeugordner ----------

    static string? EchtesWoerterbuch()
    {
        var werkzeuge = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrendoWerkzeuge");
        var dic = Path.Combine(werkzeuge, "libreoffice", "App", "libreoffice", "share", "extensions", "dict-de", "de_DE_frami.dic");
        return File.Exists(dic) && File.Exists(Path.ChangeExtension(dic, ".aff")) ? dic : null;
    }

    [AvaloniaFact(DisplayName = "T-0801 P8: „Text prüfen“ (Büro-Helfer) nutzt das deutsche Wörterbuch aus dem LibreOffice im Trendo-Werkzeugordner (echte Kopie, nur gelesen)")]
    public void Text_pruefen_mit_werkzeugordner()
    {
        if (EchtesWoerterbuch() is not { } echt) { Assert.Skip("Übersprungen – kein LibreOffice-Wörterbuch im Trendo-Werkzeugordner."); return; }
        var (w, _, root) = Ui.Open();
        try
        {
            // Das isolierte Testfenster nutzt <Testdaten>\werkzeuge als Werkzeugordner – dorthin eine Kopie (das Original bleibt unberührt)
            var ziel = Path.Combine(root, "werkzeuge", "libreoffice", "App", "libreoffice", "share", "extensions", "dict-de");
            Directory.CreateDirectory(ziel);
            File.Copy(echt, Path.Combine(ziel, "de_DE_frami.dic")); File.Copy(Path.ChangeExtension(echt, ".aff"), Path.Combine(ziel, "de_DE_frami.aff"));
            var programme = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "LibreOffice", "share", "extensions", "dict-de", "de_DE_frami.dic");
            log.WriteLine($"installiertes LibreOffice-Wörterbuch vorhanden: {File.Exists(programme)}");
            w.Show("doku-schreiben"); Settle2();
            w.Find<TextBox>("text-input").Text = "Das Haus ist schön. Ein Fehller steht hier.";
            w.Find<Button>("text-spell").Press(); Settle2();
            var texte = w.Find<StackPanel>("text-result").GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
            log.WriteLine(string.Join(" | ", texte));
            Assert.Contains(texte, t => t?.StartsWith("Vielleicht falsch:", StringComparison.Ordinal) == true && t.Contains("Fehller"));
            Assert.DoesNotContain(texte, t => t?.Contains("Haus") == true);
        }
        finally { w.Close(); }
    }

    // ---------- 5. Langer Pfad (App-Weg: Claude-Ordner-Abgleich) ----------

    [AvaloniaFact(DisplayName = "T-0801 P5: Endpfad der App löst eine Junction auch in einem Pfad mit über 1024 Zeichen auf (vorher blieb er unaufgelöst)")]
    public void Langer_pfad_app()
    {
        if (!OperatingSystem.IsWindows()) { Assert.Skip("Übersprungen – nur unter Windows prüfbar"); return; } // T-0805: nicht still bestanden
        var root = Path.Combine(Path.GetTempPath(), "trendo-T0801-lang-" + Guid.NewGuid().ToString("N")[..8]);
        var ziel = Path.Combine(root, "ziel"); var link = Path.Combine(root, "verkn");
        Directory.CreateDirectory(ziel);
        try
        {
            Assert.True(T0801Hilfe.Junction(link, ziel), "Junction ließ sich nicht anlegen");
            var tief = link; while (tief.Length < 1100) tief = Path.Combine(tief, "Ordner-mit-einem-recht-langen-Namen-fuer-den-Test-" + tief.Length.ToString("0000"));
            Directory.CreateDirectory(tief);
            var echtZiel = MainWindow.FinalPath(ziel);
            var fin = MainWindow.FinalPath(Path.Combine(tief, "datei.txt"));
            log.WriteLine($"Länge {tief.Length}: {fin[..Math.Min(80, fin.Length)]} …");
            Assert.StartsWith(echtZiel + Path.DirectorySeparatorChar, fin, StringComparison.OrdinalIgnoreCase);
            Assert.EndsWith("datei.txt", fin);
        }
        finally { T0801Hilfe.Aufraeumen(root, link); }
    }
}

/// <summary>Hilfen für die T-0801-Tests: Junction ohne Admin (mklink /J), Aufräumen ohne der Junction zu folgen.</summary>
public static class T0801Hilfe
{
    public static bool Junction(string link, string ziel)
    {
        var psi = new System.Diagnostics.ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        psi.ArgumentList.Add("/c"); psi.ArgumentList.Add("mklink"); psi.ArgumentList.Add("/J"); psi.ArgumentList.Add(link); psi.ArgumentList.Add(ziel);
        using var p = System.Diagnostics.Process.Start(psi)!;
        p.WaitForExit(15000);
        return Directory.Exists(link) && new DirectoryInfo(link).LinkTarget is not null;
    }

    public static void Aufraeumen(string root, string link)
    {
        try { if (Directory.Exists(link) && new DirectoryInfo(link).LinkTarget is not null) Directory.Delete(link); } catch (IOException) { } // nur die Verknüpfung, nie ihr Ziel über sie
        try { if (Directory.Exists(root)) Directory.Delete(root, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
