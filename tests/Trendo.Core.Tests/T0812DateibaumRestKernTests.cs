using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0812: Dateibaum Stufe 4 im Kern – reine Auswahllogik (ändert nichts auf der Platte): Strg+Umschalt nimmt den Bereich vom Anker zur bestehenden
/// Auswahl dazu (Punkt 2), „Bereich markieren …“ über die Grenze der gezeichneten Einträge sagt die Grenze statt still zu kürzen (Punkt 3), und die Frage,
/// ob ein Druck im freien Bereich rechts neben dem Namen liegt (Punkt 1). Die Reihenfolge kommt aus einem echten Ordner (<see cref="CodeProject.Tree"/>).</summary>
public class T0812DateibaumRestKern
{
    sealed class Lage : IDisposable
    {
        public readonly string Proj = Path.Combine(Path.GetTempPath(), "trendo-t0812-" + Guid.NewGuid().ToString("N")[..8], "projekt");
        public Lage(int extra = 0)
        {
            Directory.CreateDirectory(Path.Combine(Proj, "src"));
            File.WriteAllText(Path.Combine(Proj, "a.txt"), "A\n");
            File.WriteAllText(Path.Combine(Proj, "b.txt"), "B\n");
            File.WriteAllText(Path.Combine(Proj, "c.txt"), "C\n");
            File.WriteAllText(Path.Combine(Proj, "d.txt"), "D\n");
            File.WriteAllText(Path.Combine(Proj, "e.txt"), "E\n");
            File.WriteAllText(Path.Combine(Proj, "src", "hilfe.py"), "x = 1\n");
            for (var i = 0; i < extra; i++) File.WriteAllText(Path.Combine(Proj, $"f{i:0000}.txt"), "f\n");
        }
        public string P(string rel) => Path.Combine(Proj, rel.Replace('/', Path.DirectorySeparatorChar));
        public IReadOnlyList<string> Shown() => CodeTreeAuswahl.VisibleOrder(Proj, _ => false);
        public string[] Rel(IEnumerable<string> l) => [.. l.Select(x => Path.GetRelativePath(Proj, x).Replace('\\', '/'))];
        public void Dispose() { try { Directory.Delete(Path.GetDirectoryName(Proj)!, true); } catch (IOException) { } }
    }

    [Fact(DisplayName = "T-0812 Punkt 2: Strg+Umschalt nimmt den Bereich vom Anker zur bestehenden Auswahl dazu – die übrige Auswahl bleibt, Verkleinern nimmt nur den Bereich zurück")]
    public void RangeAdd_vereinigt()
    {
        using var l = new Lage();
        var shown = l.Shown();
        Assert.Equal(["src", "src/hilfe.py", "a.txt", "b.txt", "c.txt", "d.txt", "e.txt"], l.Rel(shown));
        var basis = new[] { l.P("src/hilfe.py"), l.P("a.txt") };
        // Anker c.txt, Fokus bis e.txt: c, d, e kommen dazu, hilfe.py und a.txt bleiben (vorne, in ihrer Reihenfolge)
        Assert.Equal(["src/hilfe.py", "a.txt", "c.txt", "d.txt", "e.txt"], l.Rel(CodeTreeAuswahl.RangeAdd(shown, basis, l.P("c.txt"), l.P("e.txt"))));
        // zurück bis d.txt: nur der Bereich wird kleiner – die Grundauswahl bleibt
        Assert.Equal(["src/hilfe.py", "a.txt", "c.txt", "d.txt"], l.Rel(CodeTreeAuswahl.RangeAdd(shown, basis, l.P("c.txt"), l.P("d.txt"))));
        // nach oben über die Grundauswahl hinweg: nichts doppelt
        Assert.Equal(["src/hilfe.py", "a.txt", "b.txt", "c.txt"], l.Rel(CodeTreeAuswahl.RangeAdd(shown, basis, l.P("c.txt"), l.P("a.txt"))));
        // Groß-/Kleinschreibung wie im Dateisystem (Windows/Mac egal)
        if (OperatingSystem.IsWindows()) Assert.Equal(["src/hilfe.py", "a.txt", "c.txt", "d.txt"], l.Rel(CodeTreeAuswahl.RangeAdd(shown, basis, l.P("C.TXT"), l.P("d.txt"))));
        // unbekannter Anker: nur das Ziel kommt dazu; unbekanntes Ziel: Grundauswahl unverändert
        Assert.Equal(["src/hilfe.py", "a.txt", "e.txt"], l.Rel(CodeTreeAuswahl.RangeAdd(shown, basis, l.P("weg.txt"), l.P("e.txt"))));
        Assert.Equal(["src/hilfe.py", "a.txt"], l.Rel(CodeTreeAuswahl.RangeAdd(shown, basis, l.P("c.txt"), l.P("weg.txt"))));
        // leere Grundauswahl = wie Umschalt+Pfeil
        Assert.Equal(CodeTreeAuswahl.Range(shown, l.P("b.txt"), l.P("d.txt")), CodeTreeAuswahl.RangeAdd(shown, [], l.P("b.txt"), l.P("d.txt")));
    }

    [Fact(DisplayName = "T-0812 Punkt 3: Bereich über mehr als die gezeichneten Einträge – nichts markiert, die Grenze steht in der Rückmeldung („nur die ersten 800 von …“)")]
    public void RangeShown_grenze()
    {
        using var l = new Lage(extra: 830);
        var visible = CodeTreeAuswahl.VisibleOrder(l.Proj, _ => false);
        Assert.Equal(837, visible.Count);
        // beide Enden unter den ersten 800: der ganze Bereich
        var ok = CodeTreeAuswahl.RangeShown(visible, 800, l.P("a.txt"), l.P("f0005.txt"));
        Assert.Null(ok.Beyond);
        Assert.Equal(11, ok.Range.Count); // a–e, f0000–f0005
        Assert.Equal(837, ok.Total);
        // ein Ende dahinter (f0810 = Eintrag 818): nichts markiert, das Ende wird genannt – nie still gekürzt
        var cut = CodeTreeAuswahl.RangeShown(visible, 800, l.P("a.txt"), l.P("f0810.txt"));
        Assert.Empty(cut.Range);
        Assert.Equal(l.P("f0810.txt"), cut.Beyond);
        Assert.Equal(837, cut.Total);
        // auch der Anfang dahinter
        Assert.Equal(l.P("f0820.txt"), CodeTreeAuswahl.RangeShown(visible, 800, l.P("f0820.txt"), l.P("a.txt")).Beyond);
        // genau an der Grenze: Eintrag 800 (Stelle 799) zählt noch, 801 nicht
        Assert.Null(CodeTreeAuswahl.RangeShown(visible, 800, l.P("a.txt"), visible[799]).Beyond);
        Assert.Equal(visible[800], CodeTreeAuswahl.RangeShown(visible, 800, l.P("a.txt"), visible[800]).Beyond);
        // Rückmeldung in Alltagswörtern mit der Grenze
        Assert.Equal("Der Baum zeigt nur die ersten 800 von 837 sichtbaren Einträgen", CodeTreeAuswahl.LimitText(800, 837, capped: false));
        Assert.Equal("Der Baum zeigt nur die ersten 800 von über 4000 sichtbaren Einträgen", CodeTreeAuswahl.LimitText(800, 4001, capped: true));
        Assert.Equal("", CodeTreeAuswahl.LimitText(800, 12, capped: false)); // unter der Grenze: kein Zusatz
    }

    [Fact(DisplayName = "T-0812 Punkt 1: Druck rechts neben dem Namen (mit Abstand, innerhalb der Zeile) = Rahmen; auf dem Namen oder knapp daneben = Eintrag")]
    public void BesideName_abgrenzung()
    {
        // Name endet bei 80 Bildpunkten, Zeile ist 236 breit
        Assert.False(CodeTreeAuswahl.BesideName(40, 80, 236)); // auf dem Namen
        Assert.False(CodeTreeAuswahl.BesideName(85, 80, 236)); // knapp daneben – zählt noch zum Namen (Abstand 8)
        Assert.True(CodeTreeAuswahl.BesideName(90, 80, 236));
        Assert.True(CodeTreeAuswahl.BesideName(230, 80, 236));
        Assert.False(CodeTreeAuswahl.BesideName(236, 80, 236)); // Rand der Zeile
        Assert.False(CodeTreeAuswahl.BesideName(200, 230, 236)); // langer (gekürzter) Name füllt die Zeile – kein freier Bereich
        Assert.False(CodeTreeAuswahl.BesideName(double.NaN, 80, 236));
    }
}
