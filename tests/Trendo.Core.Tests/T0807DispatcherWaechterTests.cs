using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0807 (Wackler 1): Quelltext-Wächter. Auch Prüfen (<c>CheckAccess</c>) und Aufrufen (<c>Invoke</c>, <c>InvokeAsync</c>) über
/// <c>Dispatcher.UIThread</c> legen den Dispatcher an, falls es gerade keinen gibt, und binden ihn an den aufrufenden Thread. In der Oberfläche
/// laufen diese Stellen auch auf Hintergrund-Threads (Handy-Server, Scans, Engine-Prüfung, Freigaben) – sie gehen deshalb über den Dispatcher des
/// Fensters (<c>_ui</c>) bzw. <c>UiThread.CheckAccess()</c>. Ergänzt <see cref="T0771DispatcherWaechter"/> (dort <c>Post</c>).</summary>
public class T0807DispatcherWaechter
{
    static string Repo() { var d = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(d, "Trendo.sln"))) d = Path.GetDirectoryName(d)!; return d; }

    static readonly string[] Verboten = ["Dispatcher.UIThread.CheckAccess(", "Dispatcher.UIThread.Invoke(", "Dispatcher.UIThread.InvokeAsync("];

    static List<string> Treffer(IEnumerable<string> dateien) => dateien
        .SelectMany(f => File.ReadAllLines(f).Select((l, i) => (f, i, l))
            .Where(x => !x.l.TrimStart().StartsWith("///", StringComparison.Ordinal) && !x.l.TrimStart().StartsWith("//", StringComparison.Ordinal))
            .Where(x => Verboten.Any(v => x.l.Contains(v, StringComparison.Ordinal)))
            .Select(x => $"{Path.GetFileName(x.f)}:{x.i + 1}"))
        .ToList();

    [Fact(DisplayName = "T-0807: kein Dispatcher.UIThread.CheckAccess/Invoke/InvokeAsync in src/Trendo.App – Prüfen und Aufrufen über _ui bzw. UiThread")]
    public void Kein_direkter_zugriff_im_programm()
    {
        var sep = Path.DirectorySeparatorChar;
        var hits = Treffer(Directory.EnumerateFiles(Path.Combine(Repo(), "src", "Trendo.App"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{sep}obj{sep}") && !f.Contains($"{sep}bin{sep}") && Path.GetFileName(f) != "UiThread.cs"));
        Assert.True(hits.Count == 0, "Dispatcher.UIThread statt _ui/UiThread: " + string.Join(", ", hits));
    }

    [Fact(DisplayName = "T-0807: das Fenster-Aufräumen nach JEDEM Test (auch gewöhnliche [Fact] auf fremden Threads) fasst Dispatcher.UIThread nicht an")]
    public void Fenster_aufraeumen_ohne_dispatcher_zugriff()
    {
        var datei = Path.Combine(Repo(), "tests", "Trendo.App.Tests", "FensterAufraeumen.cs");
        Assert.True(File.Exists(datei), datei);
        var hits = Treffer([datei]);
        Assert.True(hits.Count == 0, "FensterAufraeumen greift auf Dispatcher.UIThread zu: " + string.Join(", ", hits));
    }
}
