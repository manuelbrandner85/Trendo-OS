using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0811: Dateibaum Stufe 3 im Kern – reine Auswahllogik (ändert nichts auf der Platte): Bereich vom Anker, Umschalten, Treffer eines
/// Auswahlrahmens bei auf- und zugeklappten Ordnern, Fokus-Bewegung über Ordnergrenzen, Pfeil rechts/links, Bereich nach Namen („von A bis B“),
/// Mitscrollen am Rand und die Statuszeile („5 markiert“). Die Reihenfolge kommt aus einem echten Ordner (<see cref="CodeProject.Tree"/>).</summary>
public class T0811CodeTreeAuswahl
{
    sealed class Lage : IDisposable
    {
        public readonly string Proj = Path.Combine(Path.GetTempPath(), "trendo-t0811-" + Guid.NewGuid().ToString("N")[..8], "projekt");
        public readonly HashSet<string> Zu = new(StringComparer.OrdinalIgnoreCase);
        public Lage()
        {
            Directory.CreateDirectory(Path.Combine(Proj, "src", "tools"));
            Directory.CreateDirectory(Path.Combine(Proj, "docs"));
            File.WriteAllText(Path.Combine(Proj, "main.py"), "print('Hallo')\n");
            File.WriteAllText(Path.Combine(Proj, "a.txt"), "A\n");
            File.WriteAllText(Path.Combine(Proj, "b.txt"), "B\n");
            File.WriteAllText(Path.Combine(Proj, "docs", "lies.md"), "# Lies\n");
            File.WriteAllText(Path.Combine(Proj, "src", "hilfe.py"), "x = 1\n");
            File.WriteAllText(Path.Combine(Proj, "src", "tools", "t.py"), "t = 1\n");
        }
        public string P(string rel) => Path.Combine(Proj, rel.Replace('/', Path.DirectorySeparatorChar));
        public IReadOnlyList<string> Shown() => CodeTreeAuswahl.VisibleOrder(Proj, p => Zu.Contains(p));
        public IReadOnlyList<CodeTreeAuswahl.KeyRow> Rows() => CodeTreeAuswahl.KeyRows(Proj, Shown(), p => Zu.Contains(p));
        public void Dispose() { try { Directory.Delete(Path.GetDirectoryName(Proj)!, true); } catch (IOException) { } }
    }

    static (string?, string?, string?) H(string? focus, string? expand, string? collapse) => (focus, expand, collapse);
    static string[] Rel(Lage l, IEnumerable<string> paths) => [.. paths.Select(p => Path.GetRelativePath(l.Proj, p).Replace('\\', '/'))];

    [Fact(DisplayName = "T-0811 Kern: sichtbare Reihenfolge wie im Baum – zugeklappte Ordner verbergen ihren Inhalt")]
    public void Sichtbare_Reihenfolge()
    {
        using var l = new Lage();
        Assert.Equal(["docs", "docs/lies.md", "src", "src/tools", "src/tools/t.py", "src/hilfe.py", "a.txt", "b.txt", "main.py"], Rel(l, l.Shown()));
        l.Zu.Add(l.P("src"));
        Assert.Equal(["docs", "docs/lies.md", "src", "a.txt", "b.txt", "main.py"], Rel(l, l.Shown()));
        // gleiche Reihenfolge wie CodeProject.Tree (das zeichnet der Baum)
        Assert.Equal(CodeProject.Tree(l.Proj, l.Zu).Select(e => e.Path), l.Shown());
    }

    [Fact(DisplayName = "T-0811 Kern: Bereich vom Anker – in beide Richtungen, verkleinert sich zum Anker hin, unbekannter Anker = nur der Eintrag")]
    public void Bereich_vom_Anker()
    {
        using var l = new Lage();
        var shown = l.Shown();
        Assert.Equal(["src/hilfe.py", "a.txt", "b.txt"], Rel(l, CodeTreeAuswahl.Range(shown, l.P("src/hilfe.py"), l.P("b.txt"))));
        Assert.Equal(["src/tools/t.py", "src/hilfe.py"], Rel(l, CodeTreeAuswahl.Range(shown, l.P("src/hilfe.py"), l.P("src/tools/t.py")))); // rückwärts
        Assert.Equal(["src/hilfe.py"], Rel(l, CodeTreeAuswahl.Range(shown, l.P("src/hilfe.py"), l.P("src/hilfe.py")))); // ganz verkleinert = nur der Anker
        Assert.Equal(["a.txt"], Rel(l, CodeTreeAuswahl.Range(shown, l.P("gibt-es-nicht.txt"), l.P("a.txt"))));
        Assert.Empty(CodeTreeAuswahl.Range(shown, l.P("a.txt"), l.P("gibt-es-nicht.txt")));
        // Groß-/Kleinschreibung und Schrägstrich am Ende wie im Dateisystem (Windows)
        if (OperatingSystem.IsWindows()) Assert.Equal(3, CodeTreeAuswahl.Range(shown, l.P("SRC/HILFE.PY"), l.P("b.txt") + "\\").Count);
    }

    [Fact(DisplayName = "T-0811 Kern: Umschalten – dazu und wieder weg, Reihenfolge bleibt, nichts doppelt")]
    public void Umschalten()
    {
        using var l = new Lage();
        var sel = CodeTreeAuswahl.Toggle([l.P("a.txt")], l.P("main.py"));
        Assert.Equal(["a.txt", "main.py"], Rel(l, sel));
        sel = CodeTreeAuswahl.Toggle(sel, l.P("a.txt"));
        Assert.Equal(["main.py"], Rel(l, sel));
        sel = CodeTreeAuswahl.Toggle(CodeTreeAuswahl.Toggle(sel, l.P("b.txt")), l.P("b.txt"));
        Assert.Equal(["main.py"], Rel(l, sel));
    }

    [Fact(DisplayName = "T-0811 Kern: Rahmen trifft alle berührten Zeilen – zugeklappte Ordner nur als eine Zeile, aufgeklappte mit Inhalt; Strg schaltet um")]
    public void Rahmen_Treffer()
    {
        using var l = new Lage();
        const double h = 24;
        IReadOnlyList<CodeTreeAuswahl.Row> Rows(IReadOnlyList<string> shown) => [.. shown.Select((p, i) => new CodeTreeAuswahl.Row(p, i * h, i * h + h))];
        // aufgeklappt: Zeile 2 (src) bis Zeile 5 (src/hilfe.py) berührt – mittendrin beginnen und enden reicht
        var open = Rows(l.Shown());
        Assert.Equal(["src", "src/tools", "src/tools/t.py", "src/hilfe.py"], Rel(l, CodeTreeAuswahl.BandHits(open, 2 * h + 20, 5 * h + 3)));
        Assert.Equal(Rel(l, CodeTreeAuswahl.BandHits(open, 2 * h + 20, 5 * h + 3)), Rel(l, CodeTreeAuswahl.BandHits(open, 5 * h + 3, 2 * h + 20))); // nach oben gezogen = gleich
        // genau auf der Kante zwischen zwei Zeilen: nur die, in die der Rahmen hineinreicht
        Assert.Equal(["src"], Rel(l, CodeTreeAuswahl.BandHits(open, 2 * h + 1, 3 * h)));
        // zugeklappt: dieselbe Höhe trifft andere Einträge – der Inhalt von „src“ ist nicht sichtbar und wird nie markiert
        l.Zu.Add(l.P("src"));
        var closed = Rows(l.Shown());
        var hits = CodeTreeAuswahl.BandHits(closed, 2 * h + 20, 5 * h + 3);
        Assert.Equal(["src", "a.txt", "b.txt", "main.py"], Rel(l, hits));
        Assert.DoesNotContain(hits, p => p.Contains("hilfe", StringComparison.Ordinal) || p.Contains("tools", StringComparison.Ordinal));
        // ohne Strg: nur die Treffer; mit Strg: zur bestehenden Auswahl umschalten (schon markierte Treffer fallen weg)
        var basis = new[] { l.P("docs"), l.P("a.txt") };
        Assert.Equal(["src", "a.txt", "b.txt", "main.py"], Rel(l, CodeTreeAuswahl.BandApply(basis, hits, toggle: false)));
        Assert.Equal(["docs", "src", "b.txt", "main.py"], Rel(l, CodeTreeAuswahl.BandApply(basis, hits, toggle: true)));
        Assert.Empty(CodeTreeAuswahl.BandHits(closed, 40 * h, 50 * h)); // unter dem letzten Eintrag
    }

    [Fact(DisplayName = "T-0811 Kern: Fokus wandert über Ordnergrenzen, bleibt an den Enden stehen, Bild auf/ab, Pos1/Ende")]
    public void Fokus_ueber_Ordnergrenzen()
    {
        using var l = new Lage();
        var shown = l.Shown();
        Assert.Equal(l.P("src/tools"), CodeTreeAuswahl.Step(shown, l.P("src"), +1)); // hinein in den Ordner
        Assert.Equal(l.P("src/hilfe.py"), CodeTreeAuswahl.Step(shown, l.P("src/tools/t.py"), +1)); // aus dem Unterordner heraus
        Assert.Equal(l.P("a.txt"), CodeTreeAuswahl.Step(shown, l.P("src/hilfe.py"), +1)); // aus „src“ heraus auf die oberste Ebene
        Assert.Equal(l.P("docs/lies.md"), CodeTreeAuswahl.Step(shown, l.P("src"), -1)); // rückwärts in den vorigen Ordner
        Assert.Equal(l.P("main.py"), CodeTreeAuswahl.Step(shown, l.P("main.py"), +1)); // Ende: bleibt
        Assert.Equal(l.P("docs"), CodeTreeAuswahl.Step(shown, l.P("docs"), -1)); // Anfang: bleibt
        Assert.Equal(l.P("docs"), CodeTreeAuswahl.Step(shown, null, +1)); // noch kein Fokus: erster
        Assert.Equal(l.P("main.py"), CodeTreeAuswahl.Step(shown, null, -1)); // … bzw. letzter
        Assert.Equal(l.P("src/hilfe.py"), CodeTreeAuswahl.Step(shown, l.P("docs/lies.md"), +4)); // Bild ab um 4
        Assert.Equal(l.P("main.py"), CodeTreeAuswahl.Step(shown, l.P("src"), +100));
        Assert.Equal(l.P("docs"), CodeTreeAuswahl.Step(shown, l.P("b.txt"), int.MinValue)); // Pos1
        Assert.Equal(l.P("main.py"), CodeTreeAuswahl.Step(shown, l.P("docs"), int.MaxValue)); // Ende
        Assert.Null(CodeTreeAuswahl.Step([], null, 1));
        // zugeklappt: der Inhalt wird übersprungen
        l.Zu.Add(l.P("src"));
        Assert.Equal(l.P("a.txt"), CodeTreeAuswahl.Step(l.Shown(), l.P("src"), +1));
        Assert.Equal(4, CodeTreeAuswahl.PageSize(120, 24)); // 5 Zeilen sichtbar → 4 weiter (eine bleibt zur Orientierung)
        Assert.Equal(1, CodeTreeAuswahl.PageSize(10, 24));
        Assert.Equal(1, CodeTreeAuswahl.PageSize(double.NaN, 0));
    }

    [Fact(DisplayName = "T-0811 Kern: Pfeil rechts klappt auf bzw. springt zum ersten Eintrag, Pfeil links klappt zu bzw. springt zum Eltern-Ordner")]
    public void Pfeil_rechts_links()
    {
        using var l = new Lage();
        l.Zu.Add(l.P("src/tools"));
        var r = l.Rows();
        Assert.Equal(H(null, l.P("src/tools"), null), CodeTreeAuswahl.Horizontal(r, l.P("src/tools"), right: true)); // zu → aufklappen
        Assert.Equal(H(l.P("src/tools"), null, null), CodeTreeAuswahl.Horizontal(r, l.P("src"), right: true)); // offen → erster Eintrag darin
        Assert.Equal(H(null, null, l.P("src")), CodeTreeAuswahl.Horizontal(r, l.P("src"), right: false)); // offen → zuklappen
        Assert.Equal(H(l.P("src"), null, null), CodeTreeAuswahl.Horizontal(r, l.P("src/tools"), right: false)); // zu → Eltern-Ordner
        Assert.Equal(H(l.P("src"), null, null), CodeTreeAuswahl.Horizontal(r, l.P("src/hilfe.py"), right: false)); // Datei → Eltern-Ordner
        Assert.Equal(H(null, null, null), CodeTreeAuswahl.Horizontal(r, l.P("a.txt"), right: false)); // oberste Ebene: nichts
        Assert.Equal(H(null, null, null), CodeTreeAuswahl.Horizontal(r, l.P("a.txt"), right: true)); // Datei: rechts tut nichts
        Directory.CreateDirectory(l.P("leer"));
        Assert.Equal(H(null, null, null), CodeTreeAuswahl.Horizontal(l.Rows(), l.P("leer"), right: true)); // leerer offener Ordner: nichts
    }

    [Fact(DisplayName = "T-0811 Kern: Bereich nach Namen („a.txt bis src/hilfe.py“), Mitscrollen am Rand, Statuszeile in Alltagswörtern")]
    public void Namen_Scrollen_Status()
    {
        Assert.Equal<(string, string)?>(("a.txt", "src/hilfe.py"), CodeTreeAuswahl.ParseRange("a.txt bis src/hilfe.py"));
        Assert.Equal<(string, string)?>(("a.txt", "b.txt"), CodeTreeAuswahl.ParseRange(" von a.txt bis b.txt "));
        Assert.Equal<(string, string)?>(("a.txt", "b.txt"), CodeTreeAuswahl.ParseRange("a.txt – b.txt"));
        Assert.Equal<(string, string)?>(("a.txt", "b.txt"), CodeTreeAuswahl.ParseRange("a.txt..b.txt"));
        Assert.Null(CodeTreeAuswahl.ParseRange("nur-eins.txt"));
        Assert.Null(CodeTreeAuswahl.ParseRange(" bis b.txt"));
        Assert.True(CodeTreeAuswahl.AutoScroll(2, 300) < 0); Assert.True(CodeTreeAuswahl.AutoScroll(-30, 300) < CodeTreeAuswahl.AutoScroll(2, 300));
        Assert.True(CodeTreeAuswahl.AutoScroll(298, 300) > 0); Assert.Equal(0, CodeTreeAuswahl.AutoScroll(150, 300));
        Assert.True(CodeTreeAuswahl.AutoScroll(5000, 300) <= 60); // gedeckelt
        Assert.Equal("", CodeTreeAuswahl.CountText(0));
        Assert.Equal("1 markiert", CodeTreeAuswahl.CountText(1));
        Assert.Equal("5 markiert", CodeTreeAuswahl.CountText(5));
    }
}
