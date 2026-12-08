using Trendo.Core.Programs;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825d (1): Exportieren ersetzt nichts – freie Nummer, gemeinsame Nummer für zusammengehörige Dateien, keine Teildatei, kein doppelter Name.</summary>
public sealed class T0825dExportTests : IDisposable
{
    readonly string _d = Directory.CreateTempSubdirectory("trendo-0825d-export-").FullName;
    public void Dispose() => Directory.Delete(_d, true);
    string P(string n) => Path.Combine(_d, n);
    static IReadOnlyList<string> Eins(string f) => [f];
    static IReadOnlyList<string> Obj(string f) => [f, Path.ChangeExtension(f, ".mtl")];
    static string ObjSchreiben(string f) { var m = Path.ChangeExtension(f, ".mtl"); File.WriteAllText(m, "mtl"); File.WriteAllText(f, "mtllib " + Path.GetFileName(m)); return f; }
    string[] Namen() => [.. Directory.GetFileSystemEntries(_d).Select(e => Path.GetFileName(e)!).Order(StringComparer.Ordinal)];

    [Fact(DisplayName = "T-0825d 1: Dreimal exportiert ergibt drei Dateien, keine wird ersetzt, die Meldung nennt die wirkliche Datei")]
    public void Nummern()
    {
        File.WriteAllText(P("Plan.pdf"), "ALT");
        for (var i = 2; i < 5; i++) { var e = ExportAblage.Lauf(P("Plan.pdf"), Eins, f => { File.WriteAllText(f, "neu"); return f; }); Assert.Equal(P($"Plan ({i}).pdf"), e.Datei); Assert.Equal(e.Datei, e.Text); }
        Assert.Equal("ALT", File.ReadAllText(P("Plan.pdf"))); Assert.Equal(["Plan (2).pdf", "Plan (3).pdf", "Plan (4).pdf", "Plan.pdf"], Namen());
    }

    [Theory(DisplayName = "T-0825d 1: OBJ und MTL bekommen dieselbe Nummer, auch wenn nur eine der beiden Dateien da ist; der Verweis stimmt"), InlineData("Haus.obj"), InlineData("Haus.mtl")]
    public void Gemeinsam(string da)
    {
        File.WriteAllText(P(da), "ALT"); var e = ExportAblage.Lauf(P("Haus.obj"), Obj, ObjSchreiben);
        Assert.Equal(P("Haus (2).obj"), e.Datei); Assert.Equal("mtllib Haus (2).mtl", File.ReadAllText(e.Datei!)); Assert.True(File.Exists(P("Haus (2).mtl"))); Assert.Equal("ALT", File.ReadAllText(P(da))); Assert.Equal(3, Namen().Length);
    }

    [Fact(DisplayName = "T-0825d 1: Ein anderes Programm belegt den Namen während des Exports. Nichts wird ersetzt, auch bei mehreren Dateien bleibt die Nummer gemeinsam")]
    public void Dazwischen()
    {
        var e = ExportAblage.Lauf(P("a.pdf"), Eins, f => { File.WriteAllText(f, "neu"); File.WriteAllText(P("a.pdf"), "FREMD"); return f; });
        Assert.Equal(P("a (2).pdf"), e.Datei); Assert.Equal("FREMD", File.ReadAllText(P("a.pdf")));
        var n = 0; e = ExportAblage.Lauf(P("b.obj"), Obj, f => { if (n++ == 0) File.WriteAllText(P("b.obj"), "FREMD"); return ObjSchreiben(f); });
        Assert.Equal(2, n); Assert.Equal(P("b (2).obj"), e.Datei); Assert.Equal("mtllib b (2).mtl", File.ReadAllText(e.Datei!)); Assert.Equal("FREMD", File.ReadAllText(P("b.obj"))); Assert.False(File.Exists(P("b.mtl")));
    }

    [Fact(DisplayName = "T-0825d 1: 24 gleichzeitige Exporte desselben Namens ergeben 24 verschiedene Dateien")]
    public async Task Gleichzeitig()
    {
        var r = await Task.WhenAll(Enumerable.Range(0, 24).Select(i => Task.Run(() => ExportAblage.LaufAsync(P("x.txt"), Eins, async f => { await Task.Delay(i % 5 * 4); File.WriteAllText(f, i.ToString()); return f; }))));
        Assert.Equal(24, r.Select(e => e.Datei).Distinct().Count()); Assert.Equal(24, Namen().Length); Assert.Equal(Enumerable.Range(0, 24), r.Select(e => int.Parse(File.ReadAllText(e.Datei!)))); // jeder hat seinen eigenen Inhalt
    }

    [Fact(DisplayName = "T-0825d 1: Abbruch oder Fehler mitten im Schreiben lässt keine Teildatei und keinen belegten Namen zurück")]
    public async Task Abbruch()
    {
        Assert.Throws<IOException>(() => ExportAblage.Lauf(P("a.obj"), Obj, f => { File.WriteAllText(f, "halb"); throw new IOException("Datenträger voll"); }));
        await Assert.ThrowsAsync<OperationCanceledException>(() => ExportAblage.LaufAsync(P("a.obj"), Obj, async f => { File.WriteAllText(f, "halb"); await Task.Yield(); throw new OperationCanceledException(); }));
        Assert.Empty(Namen()); Assert.Equal(P("a.obj"), ExportAblage.Lauf(P("a.obj"), Obj, ObjSchreiben).Datei);
    }

    [Fact(DisplayName = "T-0825d 1: Während des Schreibens ist unter dem endgültigen Namen nichts zu sehen; fester Dateiname (DATEV) und Ordnerziel bekommen auch eine Nummer")]
    public void Sonderfaelle()
    {
        ExportAblage.Lauf(P("a.txt"), Eins, f => { File.WriteAllText(f, "halb"); Assert.False(File.Exists(P("a.txt"))); return f; });
        IReadOnlyList<string> Fest(string f) => [Path.Combine(Path.GetDirectoryName(f)!, "EXTF_2026.csv")]; string FestSchreiben(string f) { var z = Fest(f)[0]; File.WriteAllText(z, "neu"); return z; }
        Assert.Equal([P("EXTF_2026.csv"), P("EXTF_2026 (2).csv"), P("EXTF_2026 (3).csv")], Enumerable.Range(0, 3).Select(_ => ExportAblage.Lauf(P("Reise.csv"), Fest, FestSchreiben).Datei!));
        IReadOnlyList<string> Ordner(string f) => [Path.Combine(Path.ChangeExtension(f, null), "index.html")]; string OrdnerSchreiben(string f) { var z = Ordner(f)[0]; Directory.CreateDirectory(Path.GetDirectoryName(z)!); File.WriteAllText(z, "neu"); return z; }
        Directory.CreateDirectory(P("Seite")); File.WriteAllText(Path.Combine(P("Seite"), "impressum.html"), "MEINS");
        Assert.Equal(Path.Combine(P("Seite (2)"), "index.html"), ExportAblage.Lauf(P("Seite.html"), Ordner, OrdnerSchreiben).Datei); Assert.Equal("impressum.html", Path.GetFileName(Assert.Single(Directory.GetFiles(P("Seite")))));
        Assert.Null(ExportAblage.Lauf(P("leer.txt"), Eins, _ => "Nichts zu tun.").Datei); Assert.False(File.Exists(P("leer.txt")));
    }

    [Fact(DisplayName = "T-0825d 1: Rest eines abgestürzten Exports verschwindet beim nächsten Export; laufende und fremde Ordner bleiben")]
    public void Reste()
    {
        string Alt(string n, string innen) { Directory.CreateDirectory(Path.Combine(P(n), innen)); Directory.SetCreationTimeUtc(P(n), DateTime.UtcNow.AddHours(-1)); return P(n); }
        var rest = Alt(".trendo-export-0123abcd", "x"); var fremd = Alt(".trendo-export-0123abce", "meins"); var name = Alt(".trendo-export-notizen", "x"); var laeuft = Alt(".trendo-export-0123abcf", "x");
        using (new FileStream(Path.Combine(laeuft, "belegt"), FileMode.Create, FileAccess.ReadWrite, FileShare.None)) ExportAblage.Lauf(P("a.txt"), Eins, f => { File.WriteAllText(f, "a"); return f; });
        Assert.False(OperatingSystem.IsWindows() && Directory.Exists(rest)); /* die Anlagezeit eines Ordners lässt sich nur unter Windows setzen */ Assert.True(Directory.Exists(fremd)); Assert.True(Directory.Exists(name)); Assert.True(Directory.Exists(laeuft));
    }
}
