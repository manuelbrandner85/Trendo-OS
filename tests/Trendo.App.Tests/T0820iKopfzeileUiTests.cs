using System.Diagnostics;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0820i (Sichtprüfung der Hauptsitzung): In der Kopfzeile der neun Business-Programme ist bei 1600 px in „Professionell“ kein Text
/// abgeschnitten – auch der kurze Hinweis „Vorlage … geöffnet.“ nicht. Früher bekam er in Flyer &amp; Visitenkarten und Verkaufsseiten nur den Rest
/// der Zeile („Vorlage „Beispi…“), weil die Menüleiste ihn nicht mitrechnete. Geprüft mit echter Schrift über das Render-Werkzeug
/// (wie D9 in T0816Leiste_Ui) – der Oberflächen-Testrahmen misst Text nur mit Ersatzmaßen.</summary>
public class T0820iKopfzeile_Ui
{
    [AvaloniaFact(DisplayName = "T-0820i Kopfzeile: neun Business-Programme bei 1600 px in „Professionell“ – Hinweis „Vorlage … geöffnet.“ und alle Texte vollständig (echte Schrift)")]
    public void Kopfzeile_ohne_abgeschnittenen_text()
    {
        var repo = AppContext.BaseDirectory;
        while (repo is not null && !File.Exists(Path.Combine(repo, "Trendo.sln"))) repo = Path.GetDirectoryName(repo);
        Assert.NotNull(repo);
        var config = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar)).Parent!.Name;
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
            psi.Environment["TRENDO_KOPF_AUDIT"] = "1";
            using var p = Process.Start(psi)!;
            var stdout = p.StandardOutput.ReadToEndAsync(); var stderr = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(TimeSpan.FromMinutes(10))) { p.Kill(true); Assert.Fail("Prüflauf dauerte länger als 10 Minuten."); }
            Assert.True(p.ExitCode == 0, $"Render-Werkzeug endete mit {p.ExitCode}: {stdout.Result} {stderr.Result}");
            var m = System.Text.RegularExpressions.Regex.Match(stdout.Result, @"in (\d+) F");
            Assert.True(m.Success && m.Groups[1].Value == "9", $"erwartet 9 Prüffälle: {stdout.Result}");
            var found = File.ReadAllLines(outFile);
            Assert.True(found.Length == 0, $"{found.Length} Befunde:{Environment.NewLine}" + string.Join(Environment.NewLine, found));
        }
        finally { try { Directory.Delete(dir, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* eigener Temp-Ordner */ } }
    }
}
