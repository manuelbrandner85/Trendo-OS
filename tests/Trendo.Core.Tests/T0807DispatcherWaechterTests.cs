using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0807 (Wackler 1): Quelltext-Wächter. Auch Prüfen (<c>CheckAccess</c>) und Aufrufen (<c>Invoke</c>, <c>InvokeAsync</c>) über
/// <c>Dispatcher.UIThread</c> legen den Dispatcher an, falls es gerade keinen gibt, und binden ihn an den aufrufenden Thread. In der Oberfläche
/// laufen diese Stellen auch auf Hintergrund-Threads (Handy-Server, Scans, Engine-Prüfung, Freigaben) – sie gehen deshalb über den Dispatcher des
/// Fensters (<c>_ui</c>) bzw. <c>UiThread.CheckAccess()</c>. Ergänzt <see cref="T0771DispatcherWaechter"/> (dort <c>Post</c>).</summary>
public class T0807DispatcherWaechter
{
    static string Repo() { var d = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(d, "Trendo.sln"))) d = Path.GetDirectoryName(d)!; return d; }

    /// <summary>H2 (Gegenprüfung): auch über Zeilen hinweg und mit Alias (<c>using D = Avalonia.Threading.Dispatcher;</c> → <c>D.UIThread.CheckAccess()</c>):
    /// maßgeblich ist <c>UIThread . CheckAccess/Invoke/InvokeAsync (</c> mit beliebigem Leerraum. Kommentare zählen nicht. Nicht erkannt wird ein Umweg über eine
    /// Variable (<c>var d = Dispatcher.UIThread; d.Invoke(…)</c>) – den fängt der Schutz im Testrahmen (TestApp) ab.</summary>
    static readonly System.Text.RegularExpressions.Regex Verboten = new(@"\bUIThread\s*\.\s*(CheckAccess|InvokeAsync|Invoke)\s*(<[^>]*>)?\s*\(", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    /// <summary>H-c: Zeichenketten werden mitgefunden und unverändert gelassen (rohe <c>"""…"""</c>, wörtliche <c>@"…"</c>, normale <c>"…"</c>, Zeichen
    /// <c>'…'</c>) – sonst schnitte „https://“ in einer Zeichenkette den Rest der Zeile als Kommentar ab. Nur echte Kommentare werden ausgeblendet.</summary>
    static readonly System.Text.RegularExpressions.Regex Kommentar = new(""""
        """[\s\S]*?"""|@"(?:[^"]|"")*"|"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])'|//[^\n]*|/\*[\s\S]*?\*/
        """");

    /// <summary>Zeilennummern (1-basiert) der verbotenen Zugriffe in einem Quelltext.</summary>
    internal static List<int> Stellen(string text)
    {
        // Kommentare durch gleich viele Leerzeichen/Zeilenumbrüche ersetzen – Zeilennummern bleiben gleich
        var ohne = Kommentar.Replace(text, m => m.Value[0] != '/' ? m.Value : new string(m.Value.Select(c => c == '\n' ? '\n' : ' ').ToArray()));
        return [.. Verboten.Matches(ohne).Select(m => ohne.AsSpan(0, m.Index).Count('\n') + 1)];
    }

    static List<string> Treffer(IEnumerable<string> dateien) =>
        [.. dateien.SelectMany(f => Stellen(File.ReadAllText(f)).Select(z => $"{Path.GetFileName(f)}:{z}"))];

    [Fact(DisplayName = "T-0807 H2: Wächter erkennt auch Zugriffe über mehrere Zeilen und mit Alias, nicht aber Kommentare")]
    public void Waechter_mehrzeilig_und_alias()
    {
        Assert.Equal([2], Stellen("using D = Avalonia.Threading.Dispatcher;\nvoid A() { if (D.UIThread.CheckAccess()) { } }"));
        Assert.Equal([3], Stellen("x;\nvar r = Dispatcher\n    .UIThread\n    .Invoke(() => 1);"));
        Assert.Equal([1], Stellen("await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync<int>(() => 1);"));
        Assert.Empty(Stellen("// Dispatcher.UIThread.CheckAccess()\n/* Dispatcher.UIThread.Invoke(x) */\n/// <c>Dispatcher.UIThread.InvokeAsync(</c>"));
        Assert.Empty(Stellen("_ui.CheckAccess(); UiThread.CheckAccess(); Dispatcher.UIThread.Post(a);"));
    }

    [Fact(DisplayName = "T-0807 H-c: „//“ oder „/*“ in Zeichenketten ist kein Kommentar – der Zugriff dahinter wird erkannt")]
    public void Waechter_zeichenketten_sind_keine_kommentare()
    {
        Assert.Equal([1], Stellen("""var u = "https://example.org"; if (Dispatcher.UIThread.CheckAccess()) { }"""));
        Assert.Equal([2], Stellen("var u = @\"C:\\x//y\"\"z\"; var c = '/';\nDispatcher.UIThread.Invoke(a); // Dispatcher.UIThread.Invoke(b)"));
        Assert.Equal([1], Stellen("""var g = "/*"; Dispatcher.UIThread.InvokeAsync(a); var h = "*/";"""));
        Assert.Equal([3], Stellen("var j = \"\"\"\n  // kein Kommentar\n  \"\"\"; Dispatcher.UIThread.CheckAccess();"));
    }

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
