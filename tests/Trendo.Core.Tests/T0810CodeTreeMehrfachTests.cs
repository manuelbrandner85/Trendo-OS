using Trendo.Core.Shell;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0810: Dateibaum Stufe 2 im Kern – Mehrfach-Aktionen (Eltern + Kind nur einmal, Vorprüfung, ein Rückgängig-Schritt), Fortschritt und Abbrechen
/// ohne Reste, Junction-Schutz bei mehreren Einträgen. Echte Dateien im Temp-Ordner; Papierkorb: Testordner „.Papierkorb“ (FileBrowser.Root),
/// im letzten Test der echte Windows-Papierkorb.</summary>
public class T0810CodeTreeMehrfach
{
    sealed class Lage : IDisposable
    {
        public readonly string Base = Path.Combine(Path.GetTempPath(), "trendo-t0810-" + Guid.NewGuid().ToString("N")[..8]);
        public string Proj => Path.Combine(Base, "projekt");
        public string Src => Path.Combine(Proj, "src");
        public readonly FileBrowser Files;
        public Lage()
        {
            Directory.CreateDirectory(Path.Combine(Src, "tools"));
            File.WriteAllText(Path.Combine(Proj, "main.py"), "print('Hallo')\n");
            File.WriteAllText(Path.Combine(Proj, "a.txt"), "A\n");
            File.WriteAllText(Path.Combine(Proj, "b.txt"), "B\n");
            File.WriteAllText(Path.Combine(Src, "hilfe.py"), "x = 1\n");
            File.WriteAllText(Path.Combine(Src, "tools", "t.py"), "t = 1\n");
            Files = new FileBrowser { Root = Base };
        }
        public string P(string rel) => Path.Combine(Proj, rel.Replace('/', Path.DirectorySeparatorChar));
        public IEnumerable<string> Reste => Directory.EnumerateFileSystemEntries(Proj, ".trendo-kopie-*", SearchOption.AllDirectories);
        public void Dispose()
        {
            try
            {
                foreach (var f in Directory.EnumerateFiles(Base, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal);
                Directory.Delete(Base, true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }

    static CodeTreeOps.Moved Done(CodeTreeOps.Outcome o) => o.Done ?? throw new InvalidOperationException("nicht erledigt: " + (o.Clash ?? o.Note));

    [Fact(DisplayName = "T-0810 Punkt 1: Ordner und Dateien darin markiert – nur der Ordner zählt (keine Doppelaktion); Doppelte einmal, Reihenfolge bleibt")]
    public void Eltern_und_Kind_nur_einmal()
    {
        using var l = new Lage();
        var top = CodeTreeOps.TopLevel([l.P("src/hilfe.py"), l.P("main.py"), l.Src, l.P("src/tools/t.py"), l.P("main.py"), l.P("src/tools")]);
        Assert.Equal([l.P("main.py"), l.Src], top);
        // „src2“ beginnt wie „src“, liegt aber nicht darin
        Directory.CreateDirectory(l.P("src2"));
        Assert.Equal([l.Src, l.P("src2")], CodeTreeOps.TopLevel([l.Src, l.P("src2")]));
    }

    [Fact(DisplayName = "T-0810 Punkt 1: mehrere verschieben = EIN Rückgängig-Schritt („Verschieben von 3 Elementen“), Strg+Z holt alle zurück, Wiederholen verschiebt alle wieder")]
    public void Mehrfach_verschieben_ein_Schritt()
    {
        using var l = new Lage();
        var u = new CodeTreeUndo(l.Files);
        var items = CodeTreeOps.TopLevel([l.P("a.txt"), l.P("b.txt"), l.P("src/tools"), l.P("src/tools/t.py")]);
        Assert.Equal(3, items.Count);
        CodeTreeOps.TransferPrecheck(l.Proj, items, l.P("src/.."), copy: false);
        var target = Directory.CreateDirectory(l.P("ziel")).FullName;
        var pr = new TransferProgress();
        var done = items.Select(i => Done(CodeTreeOps.Transfer(l.Proj, i, target, false, CodeTreeOps.Clash.Ask, l.Files, null, progress: pr))).ToList();
        Assert.Equal(3, pr.ItemsDone); // Verschieben = je oberster Eintrag ein Schritt
        u.RecordTransfer(done, l.Proj);
        Assert.Equal(1, u.Count);
        Assert.Equal("Verschieben von 3 Elementen nach „ziel“", u.UndoLabel);
        Assert.True(File.Exists(l.P("ziel/a.txt")) && File.Exists(l.P("ziel/b.txt")) && File.Exists(l.P("ziel/tools/t.py")));
        Assert.False(Directory.Exists(l.P("src/tools")));
        var r = u.Undo();
        Assert.True(r.Done, r.Message);
        Assert.True(File.Exists(l.P("a.txt")) && File.Exists(l.P("b.txt")) && File.Exists(l.P("src/tools/t.py")));
        Assert.Empty(Directory.GetFileSystemEntries(target));
        Assert.True(u.Redo().Done);
        Assert.True(File.Exists(l.P("ziel/tools/t.py")) && !File.Exists(l.P("a.txt")));
    }

    [Fact(DisplayName = "T-0810 Punkt 1: Vorprüfung – geht ein Eintrag nicht (Ordner in sich selbst, gibt es nicht), wird gar nichts verschoben; Meldung nennt den Eintrag")]
    public void Vorpruefung_aendert_nichts()
    {
        using var l = new Lage();
        var p = Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.TransferPrecheck(l.Proj, [l.P("a.txt"), l.Src], l.P("src/tools"), copy: false));
        Assert.Contains("„src“", p.Sentence); Assert.Contains("nichts verschoben", p.Sentence);
        var q = Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.TransferPrecheck(l.Proj, [l.P("a.txt"), l.P("weg.txt")], l.Src, copy: true));
        Assert.Contains("„weg.txt“", q.Sentence);
        Assert.True(File.Exists(l.P("a.txt"))); Assert.False(File.Exists(l.P("src/a.txt")));
        // ein einzelner Eintrag: Meldung wie bisher (T-0809)
        var one = Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.TransferPrecheck(l.Proj, [l.Src], l.P("src/tools"), copy: false));
        Assert.StartsWith("„src“ kann nicht in sich selbst", one.Sentence);
    }

    [Fact(DisplayName = "T-0810 Punkt 1: Junction-Schutz bei mehreren – echte Junction in der Auswahl (Kopieren) und Ziel hinter einer Junction: abgewiesen, nichts kopiert, fremder Ordner unberührt")]
    public void Junction_bei_Mehrfach()
    {
        using var l = new Lage();
        var outside = Directory.CreateDirectory(Path.Combine(l.Base, "fremd")).FullName;
        File.WriteAllText(Path.Combine(outside, "geheim.txt"), "nicht anfassen");
        var link = l.P("verknuepft");
        if (OperatingSystem.IsWindows())
        {
            var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{outside}\"") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true })!;
            p.WaitForExit(15000);
        }
        else Directory.CreateSymbolicLink(link, outside);
        if (!Directory.Exists(link)) Ueberspringen.Weil("BLOCKIERT – Verknüpfung (Junction) ließ sich nicht anlegen");
        try
        {
            var c = Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.TransferPrecheck(l.Proj, [l.P("a.txt"), link], l.Src, copy: true));
            Assert.Contains("Verknüpfung", c.Sentence); Assert.Contains("„verknuepft“", c.Sentence);
            var t = Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.TransferPrecheck(l.Proj, [l.P("a.txt"), l.P("b.txt")], link, copy: false));
            Assert.Contains("Verknüpfung", t.Sentence);
            Assert.False(File.Exists(l.P("src/a.txt"))); Assert.True(File.Exists(l.P("a.txt")) && File.Exists(l.P("b.txt")));
            Assert.Equal(["geheim.txt"], Directory.GetFileSystemEntries(outside).Select(Path.GetFileName));
            // auch die Auswahl selbst: Einträge über die Junction erreicht werden nicht angefasst
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.TransferPrecheck(l.Proj, [Path.Combine(link, "geheim.txt")], l.Src, copy: false));
            Assert.Equal("nicht anfassen", File.ReadAllText(Path.Combine(outside, "geheim.txt")));
        }
        finally { Directory.Delete(link); }
    }

    [Fact(DisplayName = "T-0810 Punkt 3: Fortschritt zählt Einträge und Bytes (auch eine große Datei in Stücken), aktuelle Datei; Kopie inhaltsgleich mit Änderungszeit")]
    public void Fortschritt_zaehlt()
    {
        using var l = new Lage();
        var pak = Directory.CreateDirectory(l.P("pak/unter")).Parent!.FullName;
        for (var i = 0; i < 5; i++) File.WriteAllText(Path.Combine(pak, $"f{i}.txt"), new string('x', 1000 + i));
        var big = Path.Combine(pak, "unter", "gross.bin");
        var data = new byte[(int)CodeTreeOps_ChunkFrom() + 123_457]; new Random(7).NextBytes(data); File.WriteAllBytes(big, data);
        File.SetLastWriteTimeUtc(big, new DateTime(2024, 5, 6, 7, 8, 9, DateTimeKind.Utc));
        var (n, bytes) = CodeTreeOps.Measure([pak, l.P("a.txt")], copy: true);
        Assert.Equal(1 + 1 + 6 + 1, n); // pak, unter, 6 Dateien, a.txt
        Assert.Equal(5 * 1000 + 10 + data.Length + 2L, bytes); // f0…f4, gross.bin, a.txt (2 Bytes)
        var seen = new List<string>();
        var pr2 = new TransferProgress { BeforeFile = f => seen.Add(Path.GetFileName(f)) }; pr2.SetTotals(n, bytes);
        var m = Done(CodeTreeOps.Transfer(l.Proj, pak, l.Src, copy: true, CodeTreeOps.Clash.Ask, l.Files, null, progress: pr2));
        Done(CodeTreeOps.Transfer(l.Proj, l.P("a.txt"), l.Src, copy: true, CodeTreeOps.Clash.Ask, l.Files, null, progress: pr2));
        Assert.Equal(bytes, pr2.BytesDone);
        Assert.Equal(n, pr2.ItemsDone); // „unter“ + 6 Dateien + „pak“ selbst + a.txt = 9 – wie gemessen
        Assert.Contains("gross.bin", seen); Assert.Equal(7, seen.Count);
        Assert.Equal(1.0, pr2.Fraction);
        Assert.Equal(data, File.ReadAllBytes(Path.Combine(m.To, "unter", "gross.bin")));
        Assert.Equal(new DateTime(2024, 5, 6, 7, 8, 9, DateTimeKind.Utc), File.GetLastWriteTimeUtc(Path.Combine(m.To, "unter", "gross.bin")));
        Assert.StartsWith("Kopiere ", pr2.Line(copy: true)); Assert.Contains(" von ", pr2.Line(copy: true)); Assert.Contains("MB", pr2.Line(copy: true));
        Assert.Empty(l.Reste);
    }

    static long CodeTreeOps_ChunkFrom() => 4L << 20; // Grenze für Kopieren in Stücken (CodeTreeOps.ChunkFrom, intern)

    [Fact(DisplayName = "T-0810 Korrektur 1 H5: große Datei (ab 4 MB) behält wie File.Copy ihre weiteren Datenströme – z. B. den „aus dem Internet“-Vermerk (Zone.Identifier)")]
    public void Grosse_Datei_behaelt_Datenstrom()
    {
        if (!OperatingSystem.IsWindows()) Ueberspringen.Weil("weitere Datenströme (NTFS) nur unter Windows");
        using var l = new Lage();
        var big = l.P("download.bin");
        File.WriteAllBytes(big, new byte[(int)CodeTreeOps_ChunkFrom() + 1000]);
        try { File.WriteAllText(big + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n"); }
        catch (Exception e) when (e is IOException or NotSupportedException or UnauthorizedAccessException) { Ueberspringen.Weil("BLOCKIERT – Laufwerk ohne weitere Datenströme: " + e.Message); }
        var pr = new TransferProgress();
        var m = Done(CodeTreeOps.Transfer(l.Proj, big, l.Src, copy: true, CodeTreeOps.Clash.Ask, l.Files, null, progress: pr));
        Assert.Equal("[ZoneTransfer]\r\nZoneId=3\r\n", File.ReadAllText(m.To + ":Zone.Identifier"));
        Assert.Equal(new FileInfo(big).Length, pr.BytesDone); // Bytes nach Dateigröße, nicht doppelt
        Assert.Empty(l.Reste);
    }

    [Fact(DisplayName = "T-0810 Punkt 3: Abbrechen mitten im Ordner-Kopieren – keine halbe Kopie, kein Zwischenordner, Quelle unverändert")]
    public void Abbrechen_ohne_Reste()
    {
        using var l = new Lage();
        var pak = Directory.CreateDirectory(l.P("pak")).FullName;
        for (var i = 0; i < 10; i++) File.WriteAllText(Path.Combine(pak, $"f{i}.txt"), "x" + i);
        using var cts = new CancellationTokenSource();
        var count = 0;
        var pr = new TransferProgress { BeforeFile = _ => { if (++count == 4) cts.Cancel(); } };
        Assert.ThrowsAny<OperationCanceledException>(() => CodeTreeOps.Transfer(l.Proj, pak, l.Src, copy: true, CodeTreeOps.Clash.Ask, l.Files, null, progress: pr, ct: cts.Token));
        Assert.False(Directory.Exists(l.P("src/pak")));
        Assert.Empty(l.Reste);
        Assert.Equal(10, Directory.GetFiles(pak).Length);
        // auch eine einzelne große Datei (in Stücken): Abbrechen vor dem Ende lässt keine Teil-Datei zurück
        var big = Path.Combine(pak, "gross.bin"); File.WriteAllBytes(big, new byte[(int)CodeTreeOps_ChunkFrom() * 2]);
        using var c2 = new CancellationTokenSource();
        var pr2 = new TransferProgress { BeforeFile = _ => c2.Cancel() };
        Assert.ThrowsAny<OperationCanceledException>(() => CodeTreeOps.Transfer(l.Proj, big, l.Src, copy: true, CodeTreeOps.Clash.Ask, l.Files, null, progress: pr2, ct: c2.Token));
        Assert.False(File.Exists(l.P("src/gross.bin"))); Assert.Empty(l.Reste);
        // schon vorher abgebrochen: nichts geändert (auch Verschieben)
        using var c3 = new CancellationTokenSource(); c3.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() => CodeTreeOps.Transfer(l.Proj, l.P("a.txt"), l.Src, copy: false, CodeTreeOps.Clash.Ask, l.Files, null, ct: c3.Token));
        Assert.True(File.Exists(l.P("a.txt"))); Assert.False(File.Exists(l.P("src/a.txt")));
    }

    [Fact(DisplayName = "T-0810 Punkt 3: Abbrechen nach „Ersetzen“ – das Ersetzte liegt wieder an seinem Platz, keine Teilkopie")]
    public void Abbrechen_nach_Ersetzen()
    {
        using var l = new Lage();
        var pak = Directory.CreateDirectory(l.P("pak")).FullName;
        for (var i = 0; i < 6; i++) File.WriteAllText(Path.Combine(pak, $"f{i}.txt"), "neu" + i);
        var alt = Directory.CreateDirectory(l.P("src/pak")).FullName; File.WriteAllText(Path.Combine(alt, "alt.txt"), "ALT");
        using var cts = new CancellationTokenSource();
        var count = 0;
        var pr = new TransferProgress { BeforeFile = _ => { if (++count == 3) cts.Cancel(); } };
        Assert.ThrowsAny<OperationCanceledException>(() => CodeTreeOps.Transfer(l.Proj, pak, l.Src, copy: true, CodeTreeOps.Clash.Replace, l.Files, null, progress: pr, ct: cts.Token));
        Assert.Equal("ALT", File.ReadAllText(Path.Combine(alt, "alt.txt")));
        Assert.Equal(["alt.txt"], Directory.GetFileSystemEntries(alt).Select(Path.GetFileName));
        Assert.Empty(l.Reste);
    }

    [Fact(DisplayName = "T-0810 Punkt 1: Fehler mitten drin – Erledigtes bleibt ein Schritt und lässt sich zurücknehmen, der fehlerhafte Eintrag ist unverändert, keine Teilkopie")]
    public void Fehler_mitten_drin()
    {
        if (!OperatingSystem.IsWindows()) Ueberspringen.Weil("gesperrte Datei (FileShare.None) nur unter Windows");
        using var l = new Lage();
        var pak = Directory.CreateDirectory(l.P("pak")).FullName;
        File.WriteAllText(Path.Combine(pak, "1.txt"), "eins"); File.WriteAllText(Path.Combine(pak, "2.txt"), "zwei");
        var ziel = Directory.CreateDirectory(l.P("ziel")).FullName;
        var u = new CodeTreeUndo(l.Files);
        var items = new[] { l.P("a.txt"), pak, l.P("b.txt") };
        CodeTreeOps.TransferPrecheck(l.Proj, items, ziel, copy: true);
        var done = new List<CodeTreeOps.Moved>();
        using (new FileStream(Path.Combine(pak, "2.txt"), FileMode.Open, FileAccess.Read, FileShare.None)) // „in einem anderen Programm offen“
        {
            done.Add(Done(CodeTreeOps.Transfer(l.Proj, items[0], ziel, true, CodeTreeOps.Clash.Ask, l.Files, null)));
            Assert.ThrowsAny<IOException>(() => CodeTreeOps.Transfer(l.Proj, items[1], ziel, true, CodeTreeOps.Clash.Ask, l.Files, null));
        }
        u.RecordTransfer(done, l.Proj);
        Assert.False(Directory.Exists(Path.Combine(ziel, "pak"))); Assert.Empty(l.Reste);
        Assert.False(File.Exists(Path.Combine(ziel, "b.txt")));
        Assert.True(File.Exists(Path.Combine(ziel, "a.txt")));
        Assert.True(u.Undo().Done);
        Assert.Empty(Directory.GetFileSystemEntries(ziel));
    }

    [Fact(DisplayName = "T-0810 Punkt 1: mehrere löschen = EIN Schritt („Löschen von 3 Einträgen“), Rückgängig holt alle aus dem Papierkorb zurück")]
    public void Mehrfach_loeschen_ein_Schritt()
    {
        using var l = new Lage();
        var u = new CodeTreeUndo(l.Files);
        var items = new[] { l.P("a.txt"), l.P("b.txt"), l.P("src/tools") };
        var done = items.Select(i => (i, CodeTreeOps.Delete(l.Proj, i, l.Files, null))).ToList();
        Assert.All(items, i => Assert.False(File.Exists(i) || Directory.Exists(i)));
        u.RecordDeleteMany(done);
        Assert.Equal(1, u.Count); Assert.Equal("Löschen von 3 Einträgen", u.UndoLabel);
        var r = u.Undo(); Assert.True(r.Done, r.Message);
        Assert.Equal("A\n", File.ReadAllText(l.P("a.txt"))); Assert.True(File.Exists(l.P("b.txt"))); Assert.True(File.Exists(l.P("src/tools/t.py")));
        Assert.True(u.Redo().Done);
        Assert.False(File.Exists(l.P("a.txt")));
    }

    [Fact(DisplayName = "T-0810 Punkt 1: mehrere in den echten Windows-Papierkorb und zurück (ein Schritt)")]
    public void Echter_Papierkorb_mehrfach()
    {
        if (!OperatingSystem.IsWindows()) Ueberspringen.Weil("Windows-Papierkorb nur unter Windows");
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0810-bin-" + Guid.NewGuid().ToString("N")[..8]);
        var proj = Directory.CreateDirectory(Path.Combine(dir, "projekt")).FullName;
        var fb = new FileBrowser();
        if (FileBrowser.WindowsTrashProblem(proj) is { } why) { Directory.Delete(dir, true); Ueberspringen.Weil("BLOCKIERT – kein Windows-Papierkorb auf diesem Laufwerk: " + why); }
        try
        {
            var a = Path.Combine(proj, "x-" + Guid.NewGuid().ToString("N")[..6] + ".txt"); File.WriteAllText(a, "eins");
            var b = Path.Combine(proj, "y-" + Guid.NewGuid().ToString("N")[..6] + ".txt"); File.WriteAllText(b, "zwei");
            var u = new CodeTreeUndo(fb, FileBrowser.SystemRecycle);
            var done = new[] { a, b }.Select(p => (p, CodeTreeOps.Delete(proj, p, fb, FileBrowser.SystemRecycle))).ToList();
            Assert.All(done, d => Assert.True(d.Item2 is not null && Path.GetFileName(d.Item2).StartsWith("$R", StringComparison.Ordinal), "nicht im Windows-Papierkorb: " + d.Item2));
            u.RecordDeleteMany(done);
            var r = u.Undo(); Assert.True(r.Done, r.Message);
            Assert.Equal("eins", File.ReadAllText(a)); Assert.Equal("zwei", File.ReadAllText(b));
            Assert.All(done, d => Assert.False(File.Exists(d.Item2!), "liegt noch im Papierkorb: " + d.Item2));
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }
}
