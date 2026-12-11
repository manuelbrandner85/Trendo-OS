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
        // T-0800: der Name wird erfasst und in MusterTreffer mit AdressName geprüft – so zählen auch eigene Namen wie myHost, serverIp, HOST_ADDR
        // als Adresse (den Wert prüft der Wächter dort, wo er zugewiesen wird: "0.0.0.0" steht in Verboten)
        ([".js", ".mjs", ".ts"], new(@"\.listen\(\s*[^,()'""`]+\s*,\s*(\(|function\b|async\b|(?<name>[A-Za-z_$][\w$]*)\s*(=>|\)\s*;?\s*$|\)\s*\)))"), ".listen(port, callback) ohne Adresse"),
        ([".cs"], new(@"TcpListener\.Create\("), "TcpListener.Create (lauscht auf allen Karten)"),
    ];

    /// <summary>T-0796 Korrektur 2 (M2): „python -m http.server“ lauscht ohne --bind/-b auf allen Karten – in jeder Datei (Skript, Doku-Befehl, Python).</summary>
    // T-0799: auch die Listenform (subprocess.run(["python", "-m", "http.server", …]) bzw. "--bind", "127.0.0.1")
    static readonly Regex HttpServerModul = new(@"-m(\s+|['""]\s*,\s*['""])http\.server\b");
    static readonly Regex HttpServerLokal = new(@"(--bind|-b)(\s+|['""]\s*,\s*['""])(127\.0\.0\.1|localhost|::1)\b");

    /// <summary>T-0799: mehrzeilige Aufrufe (<c>listen(</c> über einen Zeilenumbruch) werden zu einer Zeile zusammengezogen.</summary>
    static string EineZeile(string text) => Regex.Replace(text, @"\s*\r?\n\s*", " ");

    /// <summary>T-0799 Korrekturrunde 1 (K4): offene „(“/„[“ minus geschlossene – ohne Klammern in Zeichenketten ('…', "…", `…`) und Kommentaren
    /// (// in C#/JS/TS, # in Python/Shell/PowerShell). So zieht eine Zeile wie <c>log("(")</c> keine Folgezeilen heran.
    /// T-0800: auch C#-Verbatim-Strings (<c>@"…"</c>, <c>$@"…"</c>, <c>@$"…"</c>: kein „\“-Escape, <c>""</c> ist ein Anführungszeichen), C#-Raw-Strings
    /// (<c>"""…"""</c>, auch mit mehr Anführungszeichen), Python-Dreifach-Anführungszeichen (<c>'''…'''</c>, <c>"""…"""</c>), JS/TS-Regex-Literale
    /// (<c>/…/</c>, auch mit Zeichenklasse) und Blockkommentare <c>/* … */</c> in C#/JS/TS. Eine nicht geschlossene Zeichenkette reicht wie bisher
    /// bis zum Ende des Textes.</summary>
    internal static int OffeneKlammern(string text, string ext)
    {
        var hash = ext is ".py" or ".sh" or ".ps1";
        var cs = ext == ".cs"; var js = ext is ".js" or ".mjs" or ".ts"; var py = ext == ".py";
        var n = 0; var prev = '\0'; // letztes Zeichen außerhalb von Zeichenketten und Kommentaren (JS: Regex oder Division?)
        char At(int k) => k >= 0 && k < text.Length ? text[k] : '\0';
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (char.IsWhiteSpace(c)) continue;
            if (!hash && c == '/' && At(i + 1) == '/') { var nl = text.IndexOf('\n', i); if (nl < 0) break; i = nl; continue; }
            if ((cs || js) && c == '/' && At(i + 1) == '*') { var end = text.IndexOf("*/", i + 2, StringComparison.Ordinal); if (end < 0) break; i = end + 1; continue; }
            if (hash && c == '#') { var nl = text.IndexOf('\n', i); if (nl < 0) break; i = nl; continue; }
            if (cs && c == '"')
            {
                var q = 0; while (At(i + q) == '"') q++;
                if (q >= 3) { var close = text.IndexOf(new string('"', q), i + q, StringComparison.Ordinal); if (close < 0) break; i = close + q - 1; prev = '"'; continue; }
                if (At(i - 1) == '@' || (At(i - 1) == '$' && At(i - 2) == '@'))
                {
                    var j = i + 1;
                    while (j < text.Length && !(text[j] == '"' && At(j + 1) != '"')) j += text[j] == '"' ? 2 : 1;
                    if (j >= text.Length) break; i = j; prev = '"'; continue;
                }
            }
            if (py && c is '\'' or '"' && At(i + 1) == c && At(i + 2) == c)
            {
                var close = text.IndexOf(new string(c, 3), i + 3, StringComparison.Ordinal);
                if (close < 0) break; i = close + 2; prev = c; continue;
            }
            if (js && c == '/' && RegexDarf(text, i, prev))
            {
                var j = i + 1; var klasse = false;
                while (j < text.Length && text[j] != '\n')
                {
                    var d = text[j];
                    if (d == '\\') { j += 2; continue; }
                    if (klasse) { if (d == ']') klasse = false; }
                    else if (d == '[') klasse = true;
                    else if (d == '/') break;
                    j++;
                }
                if (j < text.Length && text[j] == '/') { i = j; prev = '/'; continue; } // ohne schließendes „/“ in der Zeile: Division
            }
            if (c is '\'' or '"' or '`')
            {
                var j = i + 1;
                while (j < text.Length && text[j] != c) j += text[j] == '\\' ? 2 : 1;
                if (j >= text.Length) break; i = j; prev = c; continue;
            }
            if (c is '(' or '[') n++; else if (c is ')' or ']') n--;
            prev = c;
        }
        return n;
    }

    /// <summary>T-0800: beginnt an <paramref name="i"/> ein JS-Regex-Literal? Ja am Anfang, nach einem Operator, einer öffnenden Klammer, Komma oder
    /// Semikolon und nach Schlüsselwörtern wie <c>return</c>; nach einem Namen, einer Zahl oder „)“/„]“ ist „/“ eine Division.</summary>
    static bool RegexDarf(string text, int i, char prev)
    {
        if (prev == '\0' || "(,=:[!&|?{};+-*%<>~^".Contains(prev)) return true;
        if (!(char.IsLetterOrDigit(prev) || prev is '_' or '$')) return false;
        var k = i - 1; while (k >= 0 && char.IsWhiteSpace(text[k])) k--;
        var e = k; while (k >= 0 && (char.IsLetterOrDigit(text[k]) || text[k] is '_' or '$')) k--;
        return text[(k + 1)..(e + 1)] is "return" or "typeof" or "case" or "in" or "of" or "delete" or "void" or "throw" or "new" or "yield" or "await";
    }

    /// <summary>T-0800: sieht der Name eines zweiten listen-Arguments nach einer Adresse aus (dann ist es kein Rückruf)?
    /// <list type="bullet">
    /// <item>Typische ganze Namen wie bisher: host, hostname, addr, address, bind, bindAddr, ip, ipAddress, iface, interface, listenHost, serverHost, localhost.</item>
    /// <item>Korrekturrunde 2 (K-b): sonst nur, wenn der LETZTE Wortteil ein Adress-Wort ist (host, hostname, addr, address, ip, iface, interface, localhost)
    /// UND jeder Wortteil davor ein bekannter Beiname aus <see cref="Beinamen"/> ist (myHost, serverIp, HOST_ADDR, publicHost, apiHost).
    /// Unbekannte Vorsilben (logAddress, announceAddress, welcomeHost, printHost, showIp, handleHost) gelten als Rückruf – also als Treffer.
    /// Das ist bewusst die sichere Seite: Ein ungewöhnlicher Adress-Name wie bindHost oder fooHost meldet sich, bis er in der Datei mit einer
    /// Zeichenkette belegt wird (<paramref name="zugewiesen"/>, z. B. <c>const fooHost = '127.0.0.1'</c>) oder in die Beinamen-Liste kommt.</item>
    /// <item>Ein Name, der in derselben Datei als Funktion steht (<c>function x</c>, <c>x = (…) =&gt;</c>, <c>x = function</c>), ist immer ein Rückruf.</item>
    /// </list></summary>
    internal static bool AdressName(string name, IReadOnlySet<string>? zugewiesen = null, IReadOnlySet<string>? funktionen = null)
    {
        if (funktionen?.Contains(name) == true) return false;
        if (zugewiesen?.Contains(name) == true) return true;
        if (Regex.IsMatch(name, @"^(?i:host(?:name)?|addr(?:ess)?|bind(?:addr(?:ess)?)?|ip(?:addr(?:ess)?)?|iface|interface|listen(?:host|addr(?:ess)?)|server(?:host|addr(?:ess)?)|localhost)$")) return true;
        var teile = Regex.Matches(name, @"[A-Z]?[a-z0-9]+|[A-Z]+(?![a-z])").Select(m => m.Value.ToLowerInvariant()).ToList();
        if (teile.Count < 2 || !AdressWort(teile[^1])) return false;
        return teile.Take(teile.Count - 1).All(t => Beinamen.Contains(t) || AdressWort(t));
    }

    static bool AdressWort(string t) => t is "host" or "hostname" or "addr" or "address" or "ip" or "iface" or "interface" or "localhost";

    /// <summary>T-0800 Korrekturrunde 2: Beinamen vor einem Adress-Wort, die eine Adresse beschreiben (keine Verben).</summary>
    static readonly HashSet<string> Beinamen = ["my", "the", "server", "srv", "public", "local", "listen", "listening", "http", "https", "api", "web", "app", "default", "own",
        "target", "dev", "proxy", "ws", "socket", "internal", "external", "lan", "wan", "test", "mock", "fake", "stub", "dummy", "backend", "frontend", "service",
        "upstream", "remote", "client", "current", "config", "cfg", "env", "admin", "metrics", "debug", "health", "preview", "static", "loopback", "bound", "real", "base"];

    /// <summary>T-0800 Korrekturrunde 2: Namen, die in der Datei mit einer Zeichenkette (Adresse) belegt werden, und Namen, die dort als Funktion stehen.</summary>
    internal static (HashSet<string> Zugewiesen, HashSet<string> Funktionen) DateiNamen(IEnumerable<string> zeilen)
    {
        var z = new HashSet<string>(StringComparer.Ordinal); var f = new HashSet<string>(StringComparer.Ordinal);
        foreach (var l in zeilen)
        {
            foreach (Match m in Regex.Matches(l, @"(?<![\w$.])(?<n>[A-Za-z_$][\w$]*)\s*=\s*['""`]")) z.Add(m.Groups["n"].Value);
            foreach (Match m in Regex.Matches(l, @"\bfunction\s+(?<n>[A-Za-z_$][\w$]*)|(?<![\w$.])(?<n>[A-Za-z_$][\w$]*)\s*=\s*(?:async\s+)?(?:function\b|\([^()]*\)\s*=>|[A-Za-z_$][\w$]*\s*=>)")) f.Add(m.Groups["n"].Value);
        }
        return (z, f);
    }

    /// <summary>Trifft eines der Muster diese Zeile (je Dateiart)?</summary>
    internal static bool MusterTreffer(string ext, string line, IReadOnlySet<string>? zugewiesen = null, IReadOnlySet<string>? funktionen = null)
    {
        line = EineZeile(line);
        return Muster.Any(m => m.Ext.Contains(ext) && m.Rx.Matches(line).Any(x => !(x.Groups["name"] is { Success: true } g && AdressName(g.Value, zugewiesen, funktionen))))
            || (HttpServerModul.IsMatch(line) && !HttpServerLokal.IsMatch(line));
    }

    /// <summary>T-0800: Entscheidung des Wächters für eine (ggf. zusammengezogene) Zeile – wörtlich verbotene Schreibweise oder Muster.</summary>
    internal static bool Treffer(string ext, string line, IReadOnlySet<string>? zugewiesen = null, IReadOnlySet<string>? funktionen = null) =>
        Verboten.Any(v => line.Contains(v, StringComparison.OrdinalIgnoreCase)) || MusterTreffer(ext, line, zugewiesen, funktionen);

    /// <summary>T-0800: Fundstellen einer Datei (Zeilennummer ab 1, zusammengezogene Zeile) – dieselbe Logik wie im Lauf über das Repo.</summary>
    internal static List<(int Nr, string Line)> TrefferZeilen(string[] zeilen, string ext)
    {
        var res = new List<(int, string)>();
        var (zugewiesen, funktionen) = DateiNamen(zeilen); // T-0800 Korrekturrunde 2
        for (var i = 1; i <= zeilen.Length; i++)
        {
            var line = zeilen[i - 1];
            // T-0799: offener Aufruf (mehr „(“/„[“ als „)“/„]“) – bis zu 5 Folgezeilen dazunehmen, damit „listen(⏎ 8080⏎)“ und
            // subprocess.run([⏎ "python", "-m", "http.server" …]) erkannt werden
            for (var k = i; k < Math.Min(zeilen.Length, i + 5) && OffeneKlammern(line, ext) > 0; k++) line += "\n" + zeilen[k];
            if (Treffer(ext, line, zugewiesen, funktionen)) res.Add((i, line));
        }
        return res;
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
        // T-0826a (Volltest 0.9.142): neue Studios aus T-0823/T-0825 – Netz- und Compose-Daten, die nur gerechnet oder geprüft werden, kein Server
        ("tests/Trendo.App.Tests/T0823kNetzUiTests.cs", "Tippe(\"np-r-netz\", \"10.0.0.0/22\")", "Testdaten: Netz 10.0.0.0/22 im Subnetz-Rechner (enthält „0.0.0.0“ nur als Teil von 10.0.0.0), kein Server"),
        ("tests/Trendo.App.Tests/T0823kNetzUiTests.cs", "Assert.Contains(\"10.0.0.0/24\", t)", "Testdaten: erwartetes Teilnetz 10.0.0.0/24 im Subnetz-Rechner, kein Server"),
        ("tests/Trendo.App.Tests/T0825cServerUiTests.cs", "[\"ip\"] = \"0.0.0.0\"); await Karte(\"Ports ins Netz\")", "Testdaten: ein Port auf 0.0.0.0 muss die Rückfrage „Ports ins Netz“ auslösen; der Start wird abgelehnt („Noch nicht gestartet“), es lauscht nichts"),
        ("tests/Trendo.Core.Tests/T0823aHausTests.cs", "Assert.Equal(\"0.0.0.0/0\", IpNetz.Lesen(\"1.2.3.4/0\").ToString())", "Testdaten: Netzadresse eines /0-Präfixes im Netzrechner, kein Server"),
        ("tests/Trendo.Core.Tests/T0825cServerSicherTests.cs", "Roh = \"\\\"0.0.0.0:80:80\\\"\"", "Testdaten: abweichende Roh-Angabe einer Compose-Datei muss abgelehnt werden; es wird nichts gestartet"),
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
                foreach (var (i, line) in TrefferZeilen(File.ReadAllLines(f), Path.GetExtension(f).ToLowerInvariant()))
                {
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
    // T-0800: eigene Host-Variablennamen – der Wert zählt dort, wo er steht; ein Adress-Name allein ist kein Rückruf
    [InlineData(".js", "var bindAddr = \"0.0.0.0\"; listen(port, bindAddr)", true)]
    [InlineData(".js", "var bindAddr = \"127.0.0.1\"; srv.listen(port, bindAddr);", false)]
    [InlineData(".js", "const myHost = '127.0.0.1'; srv.listen(port, myHost);", false)]
    [InlineData(".ts", "srv.listen(port, serverIp);", false)]
    [InlineData(".js", "srv.listen(PORT, HOST_ADDR);", false)]
    [InlineData(".mjs", "app.listen(port, publicHost, () => {});", false)]
    [InlineData(".js", "const HOST = process.env.HOST || '0.0.0.0';", true)]
    [InlineData(".js", "srv.listen(port, onBind);", true)]
    [InlineData(".js", "srv.listen(port, handleHost);", true)]
    [InlineData(".js", "srv.listen(port, shipIt);", true)]
    // Korrekturrunde 1 (K1): Rückrufe, deren Name auf einen Adress-Wortteil endet oder ihn enthält
    [InlineData(".js", "server.listen(port, logAddress);", true)]
    [InlineData(".js", "server.listen(port, printHost);", true)]
    [InlineData(".js", "app.listen(PORT, bindRoutes);", true)]
    [InlineData(".js", "app.listen(PORT, showIp);", true)]
    // Korrekturrunde 2 (K-b): unbekannte Vorsilbe = Rückruf
    [InlineData(".js", "server.listen(port, announceAddress);", true)]
    [InlineData(".js", "server.listen(port, welcomeHost);", true)]
    [InlineData(".js", "server.listen(port, apiHost);", false)]
    [InlineData(".js", "server.listen(port, bindHost);", true)] // dokumentierter Fehlalarm auf der sicheren Seite
    [InlineData(".py", "BIND_HOST = \"0.0.0.0\"", true)]
    [InlineData(".cs", "var bindAddr = IPAddress.Any; var l = new TcpListener(bindAddr, port);", true)]
    [InlineData(".cs", "var bindAddr = IPAddress.Loopback; var l = new TcpListener(bindAddr, port);", false)]
    public void Muster_treffen(string ext, string line, bool hit) =>
        Assert.Equal(hit, Treffer(ext, line));

    [Theory(DisplayName = "T-0800 Wächter-Grenzfälle: mehrzeilige Aufrufe hinter C#-Verbatim-/Raw-Strings, JS-Regex-Literalen, Blockkommentaren und Python-Dreifach-Anführungszeichen werden gefunden, lokale nicht")]
    [InlineData(".cs", "var d = @\"C:\\temp\\\"; var l = new TcpListener(\n    port);", true)]
    [InlineData(".cs", "var d = @\"C:\\temp\\\"; var l = new TcpListener(\n    IPAddress.Loopback, port);", false)]
    [InlineData(".cs", "var d = $@\"{root}\\\"; var l = new TcpListener(\n    port);", true)]
    [InlineData(".cs", "var d = @$\"{root}\\\"; var l = new TcpListener(\n    port);", true)]
    [InlineData(".cs", "var s = @\"sagt \"\"hi\"\"\"; var l = new TcpListener(\n    port);", true)]
    [InlineData(".cs", "var t = \"\"\"a\"b\"\"\"; var l = new TcpListener(\n    port);", true)]
    [InlineData(".cs", "var t = $\"\"\"{x}\"\"\"; var l = new TcpListener(\n    IPAddress.Loopback, 0);", false)]
    [InlineData(".js", "const q = /'/; server.listen(\n  8080\n);", true)]
    [InlineData(".js", "const q = /[\"/]/g; server.listen(\n  8080\n);", true)]
    [InlineData(".js", "const q = /'/; server.listen(\n  8080,\n  '127.0.0.1'\n);", false)]
    [InlineData(".ts", "const half = total / 2; server.listen(\n  8080\n);", true)]
    [InlineData(".js", "/* ' */ server.listen(\n  8080\n);", true)]
    [InlineData(".py", "doc = '''Don't'''; srv = HTTPServer((\n    \"\", 8000), H)", true)]
    [InlineData(".py", "doc = \"\"\"Er sagt \"Hallo\" \"\"\"; srv = HTTPServer((\n    \"\", 8000), H)", true)]
    [InlineData(".py", "doc = '''Don't'''; srv = HTTPServer((\n    '127.0.0.1', 8000), H)", false)]
    // Korrekturrunde 2 (K-b): Datei-Kontext – mit Zeichenkette belegter Name ist Adresse, als Funktion definierter Name ist Rückruf
    [InlineData(".js", "const fooHost = '127.0.0.1';\nserver.listen(port, fooHost);", false)]
    [InlineData(".js", "function serverHost() { console.log('bereit'); }\nserver.listen(port, serverHost);", true)]
    [InlineData(".js", "const welcomeHost = () => console.log('hallo');\nserver.listen(port, welcomeHost);", true)]
    public void Zeilen_treffen(string ext, string text, bool hit) =>
        Assert.Equal(hit, TrefferZeilen(text.Split('\n'), ext).Count > 0);

    [Theory(DisplayName = "T-0799 K4: offene Klammern ohne Zeichenketten und Kommentare zählen")]
    [InlineData(".js", "console.log('(');", 0)]
    [InlineData(".js", "log(\"[\" + x", 1)]
    [InlineData(".js", "server.listen( // (port", 1)]
    [InlineData(".py", "subprocess.run([  # ( Kommentar", 2)]
    [InlineData(".js", "a(`(${b})`);", 0)]
    // T-0800
    [InlineData(".cs", "var p = @\"C:\\a\\\"; f(", 1)]
    [InlineData(".cs", "var s = @\"sagt \"\"(\"\" \"; f(", 1)]
    [InlineData(".cs", "var j = \"\"\"{\"a\":\"(\"}\"\"\"; f(", 1)]
    [InlineData(".cs", "var j = \"\"\"\"x\"\"\"(\"\"\"\"; f(", 1)]
    [InlineData(".cs", "/* ( */ f(", 1)]
    [InlineData(".js", "const q = /'/; f(", 1)]
    [InlineData(".js", "const r = /[(/]/g; f(", 1)]
    [InlineData(".js", "const r = /\\(/g; f(", 1)]
    [InlineData(".js", "const x = a / b; f(", 1)]
    [InlineData(".js", "return /(/.test(s) && f(", 1)]
    [InlineData(".py", "doc = '''Don't'''; f(", 1)]
    [InlineData(".py", "x = \"\"\"(\"\"\"; f(", 1)]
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
