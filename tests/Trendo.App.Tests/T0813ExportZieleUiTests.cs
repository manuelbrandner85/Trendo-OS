using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0813 Korrekturrunde 1 (S1): datengetriebener Wächter über ALLE registrierten Exporte – die vorhergesagten Zieldateien (<see cref="ProgramExport.Targets"/>)
/// sind genau die Dateien, die der Export schreibt. Grundlage der Rückfrage „Exportdatei schon da?“ (<c>MainWindow.PlatteJetzt</c>) und des freien Namens im Werkzeug „exportieren“.</summary>
[Collection("Claude")]
public class T0813ExportZiele_Ui
{
    /// <summary>Stand eines Ordners: Datei → SHA-256.</summary>
    static Dictionary<string, string> Stand(string dir) => Directory.Exists(dir)
        ? Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).ToDictionary(f => f, f => { using var s = File.OpenRead(f); return Convert.ToHexString(SHA256.HashData(s)); }, StringComparer.OrdinalIgnoreCase)
        : new(StringComparer.OrdinalIgnoreCase);

    [AvaloniaFact(DisplayName = "T-0813 K1 S1 Wächter: für JEDEN registrierten Export stimmen die vorhergesagten Zieldateien (Targets) mit den tatsächlich geschriebenen Dateien überein – auch beim zweiten Mal (Überschreiben)")]
    public void Every_export_writes_exactly_its_targets()
    {
        var (w, _, root) = Ui.Open();
        var log = new List<string>(); var fehler = new List<string>(); var geprueft = 0; var nichtAusfuehrbar = new List<string>();
        try
        {
            foreach (var spec in MainWindow.Programs.Values.OrderBy(s => s.Key, StringComparer.Ordinal))
            {
                var vorlagen = spec.Templates.OrderBy(t => t.Id == "leer" ? 1 : 0).ToList();
                foreach (var x in spec.Exports)
                {
                    string? ok = null; string letzterFehler = "";
                    foreach (var t in vorlagen.Count > 0 ? vorlagen : [null])
                    {
                        var d = new ProgramDocument(spec.Studio, t is null || t.Id == "leer" ? "Unbenannt" : t.Name, t?.Create() ?? []);
                        var dir = Path.Combine(root, "export-waechter", spec.Key, x.Name + "-" + (t?.Id ?? "ohne")); Directory.CreateDirectory(dir);
                        var file = Path.Combine(dir, DevStudio.SafeName(d.Title) + x.Extension);
                        var vorher = Stand(root);
                        var sw = Stopwatch.StartNew();
                        try { x.Write(d, file); }
                        catch (Exception e) when (e is not OutOfMemoryException) { letzterFehler = $"{e.GetType().Name}: {e.Message}"; Directory.Delete(dir, true); continue; }
                        var nachher = Stand(root);
                        var geschrieben = nachher.Where(kv => !vorher.TryGetValue(kv.Key, out var h) || h != kv.Value).Select(kv => kv.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
                        var ausserhalb = geschrieben.Where(g => !g.StartsWith(dir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)).ToList();
                        geschrieben.ExceptWith(ausserhalb);
                        var ziele = x.TargetsFor(d, file).Select(Path.GetFullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
                        string Rel(IEnumerable<string> l) => string.Join(", ", l.Select(p => Path.GetRelativePath(dir, p)).OrderBy(p => p, StringComparer.Ordinal));
                        if (!geschrieben.SetEquals(ziele)) fehler.Add($"{spec.Key}/{x.Name} ({t?.Id}): vorhergesagt [{Rel(ziele)}], geschrieben [{Rel(geschrieben)}]");
                        if (ausserhalb.Count > 0) log.Add($"Hinweis {spec.Key}/{x.Name}: außerhalb des Zielordners geändert (Trendo-eigene Dateien?): {string.Join(", ", ausserhalb.Select(a => Path.GetRelativePath(root, a)))}");
                        // zweites Mal: dieselben Dateien liegen schon da – was jetzt geändert wird, muss ebenfalls vorhergesagt sein (Überschreiben)
                        foreach (var z in ziele.Where(File.Exists)) File.WriteAllText(z, "VORHER");
                        var vor2 = Stand(dir);
                        try { x.Write(d, file); } catch (Exception e) when (e is not OutOfMemoryException) { fehler.Add($"{spec.Key}/{x.Name}: zweites Mal fehlgeschlagen – {e.Message}"); }
                        var nach2 = Stand(dir);
                        var zweit = nach2.Where(kv => !vor2.TryGetValue(kv.Key, out var h) || h != kv.Value).Select(kv => kv.Key).Where(p => !ziele.Contains(p)).ToList();
                        if (zweit.Count > 0) fehler.Add($"{spec.Key}/{x.Name}: beim zweiten Mal nicht vorhergesagt geschrieben [{Rel(zweit)}]");
                        ok = $"{spec.Key}/{x.Name} ({t?.Id}, {sw.ElapsedMilliseconds} ms): {Rel(ziele)}";
                        Directory.Delete(dir, true);
                        break;
                    }
                    if (ok is not null) { geprueft++; log.Add(ok); }
                    else nichtAusfuehrbar.Add($"{spec.Key}/{x.Name}: {letzterFehler}");
                }
            }
        }
        finally { w.Close(); try { Directory.Delete(Path.Combine(root, "export-waechter"), true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
        var bericht = $"geprüft {geprueft}, nicht ausführbar {nichtAusfuehrbar.Count} (ohne passende Vorlage bzw. ohne Werkzeug auf diesem PC):\n" + string.Join("\n", nichtAusfuehrbar) + "\n\n" + string.Join("\n", log);
        if (Environment.GetEnvironmentVariable("TRENDO_T0813_EXPORTE") is { Length: > 0 } ziel) File.WriteAllText(ziel, bericht.Replace("\r\n", "\n"));
        Assert.True(fehler.Count == 0, string.Join("\n", fehler) + "\n\n" + bericht);
        Assert.True(geprueft >= 100, "zu wenige Exporte ausführbar – Wächter sagt sonst nichts: " + bericht);
    }

}
