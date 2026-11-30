using System.Text.RegularExpressions;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0796: Testserver und Attrappen lauschen nur auf 127.0.0.1 (bzw. ::1). Lauscht ein Test auf allen Netzwerkkarten, fragt die
/// Windows-Firewall beim Volltest nach – das soll nie wieder passieren. Der Wächter verbietet in <c>tests/</c> und <c>tools/</c> die typischen
/// Schreibweisen für „alle Karten“. Ausnahmen nur über die kleine, begründete Erlaubnisliste unten (dort wird nichts geöffnet).</summary>
public class T0796NurLokalTests
{
    static string Root([System.Runtime.CompilerServices.CallerFilePath] string f = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(f)!, "..", ".."));

    /// <summary>Verbotene Schreibweisen (wörtlich, ohne Groß-/Kleinschreibung).</summary>
    internal static readonly string[] Verboten = ["http://+:", "http://*:", "IPAddress.Any", "IPv6Any", "0.0.0.0", "ListenAnyIP", "\"[::]\"", "--host ::", "new IPEndPoint(0,"];

    /// <summary>T-0796 Korrektur K1: weitere Schreibweisen für „alle Karten“, als Muster je Dateiart (eng gefasst, damit es keine Fehlalarme gibt).</summary>
    internal static readonly (string[] Ext, Regex Rx, string What)[] Muster =
    [
        ([".cs"], new(@"new\s+(System\.Net\.Sockets\.)?TcpListener\(\s*[^,()]+\)"), "TcpListener nur mit Port (lauscht auf allen Karten)"),
        ([".cs"], new(@"IPAddress\.Parse\(\s*""::""\s*\)"), "IPAddress.Parse(\"::\")"),
        ([".py"], new(@"\(\(\s*['""]{2}\s*,|(bind|Server)\s*\(\s*\(\s*['""]{2}\s*,"), "Python-Server mit leerem Host (\"\" = alle Karten)"),
        ([".js", ".mjs", ".ts"], new(@"\.listen\(\s*[^,()]+\s*\)"), ".listen(port) ohne Adresse"),
        // T-0796 Korrektur 2 (M2)
        ([".js", ".mjs", ".ts"], new(@"\.listen\(\s*\)"), ".listen() ohne Port und Adresse"),
        // T-0799: ein Bezeichner als zweites Argument gilt nur als Rückruf, wenn er nicht nach Adresse aussieht. Korrekturrunde 1 (K4): nur ganze,
        // typische Namen (host, hostname, HOST, addr, address, bind, bindAddress, ip, ipAddress, iface, interface, listenHost …) – „onSkip“ bleibt Rückruf
        ([".js", ".mjs", ".ts"], new(@"\.listen\(\s*[^,()'""`]+\s*,\s*(\(|function\b|async\b|(?!(?i:host(?:name)?|addr(?:ess)?|bind(?:addr(?:ess)?)?|ip(?:addr(?:ess)?)?|iface|interface|listen(?:host|addr(?:ess)?)|server(?:host|addr(?:ess)?)|localhost)(?![\w$]))[A-Za-z_$][\w$]*\s*(=>|\)\s*;?\s*$|\)\s*\)))"), ".listen(port, callback) ohne Adresse"),
        ([".cs"], new(@"TcpListener\.Create\("), "TcpListener.Create (lauscht auf allen Karten)"),
    ];

    /// <summary>T-0796 Korrektur 2 (M2): „python -m http.server“ lauscht ohne --bind/-b auf allen Karten – in jeder Datei (Skript, Doku-Befehl, Python).</summary>
    // T-0799: auch die Listenform (subprocess.run(["python", "-m", "http.server", …]) bzw. "--bind", "127.0.0.1")
    static readonly Regex HttpServerModul = new(@"-m(\s+|['""]\s*,\s*['""])http\.server\b");
    static readonly Regex HttpServerLokal = new(@"(--bind|-b)(\s+|['""]\s*,\s*['""])(127\.0\.0\.1|localhost|::1)\b");

    /// <summary>T-0799: mehrzeilige Aufrufe (<c>listen(</c> über einen Zeilenumbruch) werden zu einer Zeile zusammengezogen.</summary>
    static string EineZeile(string text) => Regex.Replace(text, @"\s*\r?\n\s*", " ");

    /// <summary>T-0799 Korrekturrunde 1 (K4): offene „(“/„[“ minus geschlossene – ohne Klammern in Zeichenketten ('…', "…", `…`) und Kommentaren
    /// (// in C#/JS/TS, # in Python/Shell/PowerShell). So zieht eine Zeile wie <c>log("(")</c> keine Folgezeilen heran.</summary>
    internal static int OffeneKlammern(string text, string ext)
    {
        var hash = ext is ".py" or ".sh" or ".ps1";
        var n = 0; char? str = null;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (str is { } q) { if (c == '\\') i++; else if (c == q) str = null; continue; }
            if (c is '\'' or '"' or '`') { str = c; continue; }
            if (c == '\n') continue;
            if (!hash && c == '/' && i + 1 < text.Length && text[i + 1] == '/') { var nl = text.IndexOf('\n', i); if (nl < 0) break; i = nl; continue; }
            if (hash && c == '#') { var nl = text.IndexOf('\n', i); if (nl < 0) break; i = nl; continue; }
            if (c is '(' or '[') n++; else if (c is ')' or ']') n--;
        }
        return n;
    }

    /// <summary>Trifft eines der Muster diese Zeile (je Dateiart)?</summary>
    internal static bool MusterTreffer(string ext, string line)
    {
        line = EineZeile(line);
        return Muster.Any(m => m.Ext.Contains(ext) && m.Rx.IsMatch(line)) || (HttpServerModul.IsMatch(line) && !HttpServerLokal.IsMatch(line));
    }

    /// <summary>Erlaubnisliste: Datei (relativ, mit „/“) und ein Stück der Zeile. Jede Ausnahme ist begründet und öffnet keinen Server.</summary>
    internal static readonly (string File, string LineContains, string Why)[] Erlaubt =
    [
        ("tests/Trendo.Core.Tests/W7Tests.cs", "Assert.Equal(\"http://+:2/\", lan.ListenPrefix)", "prüft nur die Zeichenkette des Heimnetz-Modus des Begleiters, startet nichts"),
        ("tests/Trendo.Core.Tests/W7Tests.cs", "Assert.Equal($\"http://+:{portLan}/\", lan.ListenPrefix)", "prüft nur die Zeichenkette; der echte Heimnetz-Start läuft nur mit TRENDO_LAN_TESTS=1"),
        ("tests/Trendo.Core.Tests/W7Tests.cs", "[InlineData(\"127.0.0.1\", true)] [InlineData(\"0.0.0.0\", true)]", "Testdaten: 0.0.0.0 muss als interne Adresse erkannt werden (SSRF-Schutz), kein Server"),
        ("tests/Trendo.Core.Tests/W7Tests.cs", "[InlineData(\"http://0.0.0.0/\")]", "Testdaten: Adresse muss abgelehnt werden (SSRF-Schutz), kein Server"),
        ("tests/Trendo.Core.Tests/W7Tests.cs", "auch mapped IPv6, CGNAT, ULA, 0.0.0.0", "nur Testname"),
        ("tests/Trendo.Core.Tests/TwinAlarmTests.cs", "[InlineData(\"0.0.0.0\", false)]", "Testdaten: 0.0.0.0 ist als Alarm-Ziel nicht erlaubt, kein Server"),
    ];

    static readonly string[] Endungen = [".cs", ".py", ".js", ".mjs", ".ts", ".ps1", ".sh", ".cmd", ".bat", ".json"];

    /// <summary>Alle Fundstellen in tests/ und tools/ (ohne bin/obj, ohne diese Datei), die nicht auf der Erlaubnisliste stehen.</summary>
    internal static List<string> Funde(string root)
    {
        var hits = new List<string>();
        var self = Path.GetFullPath(Path.Combine(root, "tests", "Trendo.Core.Tests", "T0796NurLokalTests.cs"));
        foreach (var dir in new[] { "tests", "tools" })
        {
            var d = Path.Combine(root, dir);
            if (!Directory.Exists(d)) continue;
            foreach (var f in Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories))
            {
                var sep = Path.DirectorySeparatorChar;
                if (f.Contains($"{sep}bin{sep}") || f.Contains($"{sep}obj{sep}") || f.Contains($"{sep}node_modules{sep}") || f.Contains($"{sep}.venv{sep}")) continue;
                if (!Endungen.Contains(Path.GetExtension(f).ToLowerInvariant()) || Path.GetFullPath(f) == self) continue;
                var rel = Path.GetRelativePath(root, f).Replace('\\', '/');
                var zeilen = File.ReadAllLines(f);
                var ext = Path.GetExtension(f).ToLowerInvariant();
                for (var i = 1; i <= zeilen.Length; i++)
                {
                    var line = zeilen[i - 1];
                    // T-0799: offener Aufruf (mehr „(“/„[“ als „)“/„]“) – bis zu 5 Folgezeilen dazunehmen, damit „listen(⏎ 8080⏎)“ und
                    // subprocess.run([⏎ "python", "-m", "http.server" …]) erkannt werden
                    for (var k = i; k < Math.Min(zeilen.Length, i + 5) && OffeneKlammern(line, ext) > 0; k++) line += "\n" + zeilen[k];
                    if (!Verboten.Any(v => line.Contains(v, StringComparison.OrdinalIgnoreCase)) && !MusterTreffer(ext, line)) continue;
                    if (Erlaubt.Any(e => e.File == rel && line.Contains(e.LineContains, StringComparison.Ordinal))) continue;
                    hits.Add($"{rel}:{i}: {line.Trim()}");
                }
            }
        }
        return hits;
    }

    [Fact(DisplayName = "T-0796 Wächter: kein Test und kein Werkzeug lauscht auf allen Netzwerkkarten (http://+:, http://*:, IPAddress.Any, IPv6Any, 0.0.0.0, ListenAnyIP)")]
    public void Nur_lokal()
    {
        var hits = Funde(Root());
        Assert.True(hits.Count == 0, "Lauscht auf allen Karten (nur 127.0.0.1 erlaubt):\n" + string.Join("\n", hits));
    }

    [Theory(DisplayName = "T-0796 Korrektur K1: die Muster schlagen bei typischen „alle Karten“-Zeilen an und nicht bei lokalen")]
    [InlineData(".cs", "var l = new TcpListener(5000);", true)]
    [InlineData(".cs", "var l = new System.Net.Sockets.TcpListener(port);", true)]
    [InlineData(".cs", "var l = new TcpListener(IPAddress.Loopback, 0);", false)]
    [InlineData(".cs", "var a = IPAddress.Parse(\"::\");", true)]
    [InlineData(".cs", "var a = IPAddress.Parse(\"::1\");", false)]
    [InlineData(".py", "srv = HTTPServer((\"\", 8000), H)", true)]
    [InlineData(".py", "s.bind(('', 8000))", true)]
    [InlineData(".py", "srv = HTTPServer(('127.0.0.1', 8000), H)", false)]
    [InlineData(".py", "text = ANSI.sub(\"\", text)", false)]
    [InlineData(".js", "server.listen(8080);", true)]
    [InlineData(".js", "server.listen(port, '127.0.0.1', () => {});", false)]
    // Korrektur 2 (M2)
    [InlineData(".js", "server.listen(8080, () => console.log('läuft'));", true)]
    [InlineData(".mjs", "app.listen(port, function () {});", true)]
    [InlineData(".ts", "srv.listen(port, ready);", true)]
    [InlineData(".js", "await new Promise((r) => server.listen(0, r));", true)]
    [InlineData(".js", "server.listen();", true)]
    [InlineData(".mjs", "await new Promise((r) => server.listen(0, \"127.0.0.1\", r));", false)]
    [InlineData(".js", "server.listen(8080, 'localhost', () => {});", false)]
    [InlineData(".cs", "var l = TcpListener.Create(5000);", true)]
    [InlineData(".cs", "var l = new TcpListener(IPAddress.Loopback, 5000);", false)]
    [InlineData(".ps1", "python -m http.server 8000", true)]
    [InlineData(".sh", "python3 -m http.server 8000 --bind 0.1.2.3", true)]
    [InlineData(".ps1", "python -m http.server 8000 --bind 127.0.0.1", false)]
    [InlineData(".sh", "python3 -m http.server -b localhost 8000", false)]
    [InlineData(".py", "import http.server", false)]
    // T-0799: Kleinfunde des Wächters
    [InlineData(".js", "server.listen(PORT, HOST);", false)]
    [InlineData(".mjs", "app.listen(port, host, () => {});", false)]
    [InlineData(".ts", "srv.listen(port, bindAddress);", false)]
    [InlineData(".js", "srv.listen(port, onReady);", true)]
    [InlineData(".py", "subprocess.run([\"python\", \"-m\", \"http.server\", \"8000\"])", true)]
    [InlineData(".py", "subprocess.Popen(['python3', '-m', 'http.server', str(port)])", true)]
    [InlineData(".py", "subprocess.run([\"python\", \"-m\", \"http.server\", \"8000\", \"--bind\", \"127.0.0.1\"])", false)]
    [InlineData(".js", "server.listen(\n  8080\n);", true)]
    [InlineData(".js", "server.listen(\n  8080,\n  '127.0.0.1'\n);", false)]
    // T-0799 Korrekturrunde 1 (K4): Rückruf-Namen, die auf „ip“ enden, sind Rückrufe
    [InlineData(".js", "srv.listen(port, onSkip);", true)]
    [InlineData(".ts", "srv.listen(port, handleShip);", true)]
    [InlineData(".js", "srv.listen(port, hostname);", false)]
    [InlineData(".js", "srv.listen(port, ipAddress);", false)]
    [InlineData(".mjs", "srv.listen(port, listenHost, () => {});", false)]
    public void Muster_treffen(string ext, string line, bool hit) =>
        Assert.Equal(hit, MusterTreffer(ext, line));

    [Theory(DisplayName = "T-0799 K4: offene Klammern ohne Zeichenketten und Kommentare zählen")]
    [InlineData(".js", "console.log('(');", 0)]
    [InlineData(".js", "log(\"[\" + x", 1)]
    [InlineData(".js", "server.listen( // (port", 1)]
    [InlineData(".py", "subprocess.run([  # ( Kommentar", 2)]
    [InlineData(".js", "a(`(${b})`);", 0)]
    public void Klammern_zaehlen(string ext, string text, int offen) => Assert.Equal(offen, OffeneKlammern(text, ext));

    [Fact(DisplayName = "T-0796 Wächter: jede Ausnahme der Erlaubnisliste gibt es noch (sonst veraltet und zu entfernen)")]
    public void Erlaubnisliste_aktuell()
    {
        foreach (var (file, part, why) in Erlaubt)
        {
            Assert.False(string.IsNullOrWhiteSpace(why), file);
            var f = Path.Combine(Root(), file.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(f), "fehlt: " + file);
            Assert.Contains(File.ReadLines(f), l => l.Contains(part, StringComparison.Ordinal));
        }
    }
}
