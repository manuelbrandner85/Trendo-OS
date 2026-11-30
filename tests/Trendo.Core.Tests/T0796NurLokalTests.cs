using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0796: Testserver und Attrappen lauschen nur auf 127.0.0.1 (bzw. ::1). Lauscht ein Test auf allen Netzwerkkarten, fragt die
/// Windows-Firewall beim Volltest nach – das soll nie wieder passieren. Der Wächter verbietet in <c>tests/</c> und <c>tools/</c> die typischen
/// Schreibweisen für „alle Karten“. Ausnahmen nur über die kleine, begründete Erlaubnisliste unten (dort wird nichts geöffnet).</summary>
public class T0796NurLokalTests
{
    static string Root([System.Runtime.CompilerServices.CallerFilePath] string f = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(f)!, "..", ".."));

    /// <summary>Verbotene Schreibweisen (wörtlich, ohne Groß-/Kleinschreibung).</summary>
    internal static readonly string[] Verboten = ["http://+:", "http://*:", "IPAddress.Any", "IPv6Any", "0.0.0.0", "ListenAnyIP"];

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
                var i = 0;
                foreach (var line in File.ReadLines(f))
                {
                    i++;
                    if (!Verboten.Any(v => line.Contains(v, StringComparison.OrdinalIgnoreCase))) continue;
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
