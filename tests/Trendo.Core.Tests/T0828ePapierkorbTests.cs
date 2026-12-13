using System.Diagnostics;
using Trendo.Core.Kreativ;
using Trendo.Core.Shell;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0828e: Papierkorb nur dort, wo es ihn sicher gibt – mit nachgebildeten Laufwerken (kein Netzlaufwerk, kein USB-Stick nötig, nichts wird gelöscht).</summary>
public partial class T0828eFotosFixTests
{
    /// <summary>C: fest, D: USB-Stick, N: verbundenes Netzlaufwerk, S: SUBST auf C:, C:\Daten\USB ein als Ordner eingehängter Stick; Verknüpfungen nach Tabelle.</summary>
    static FileBrowser.DriveProbe Pc(Dictionary<string, string?>? ziele = null, FileBrowser.BinPolicy? einstellung = null, bool ohneEinstellung = false) => new(
        d => ziele is not null && ziele.TryGetValue(d, out var z) ? z : d, l => l.Equals("S:", StringComparison.OrdinalIgnoreCase),
        p => p.StartsWith(@"C:\Daten\USB", StringComparison.OrdinalIgnoreCase) ? @"C:\Daten\USB\" : p[..3],
        v => v.StartsWith(@"C:\Daten\USB", StringComparison.OrdinalIgnoreCase) || v.StartsWith("D:", StringComparison.OrdinalIgnoreCase) ? 2 : v.StartsWith("N:", StringComparison.OrdinalIgnoreCase) ? 4 : 3,
        _ => ohneEinstellung ? null : einstellung ?? new(false, long.MaxValue));

    [Theory(DisplayName = "T-0828e Papierkorb: Netzlaufwerk, UNC, USB-Stick, SUBST und Laufwerkswurzel werden abgelehnt, die feste Platte nicht")]
    [InlineData(@"C:\Fotos\a.jpg", true), InlineData(@"\\?\C:\Fotos\a.jpg", true), InlineData(@"C:\Größe ä\Straße\ü.jpg", true)]
    [InlineData(@"N:\Fotos\a.jpg", false), InlineData(@"\\nas\fotos\a.jpg", false), InlineData(@"\\?\UNC\nas\fotos\a.jpg", false), InlineData(@"D:\a.jpg", false), InlineData(@"S:\a.jpg", false),
     InlineData(@"C:\Daten\USB\a.jpg", false), InlineData(@"C:\", false)]
    public void Laufwerke(string pfad, bool geht)
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows prüfbar"); return; }
        var p = FileBrowser.WindowsTrashProblem(pfad, Pc()); if (geht) Assert.Null(p); else Assert.Equal(FileBrowser.NoBinReason, p);
    }

    [Theory(DisplayName = "T-0828e Papierkorb: hinter einer Verknüpfung auf C: zählt das echte Ziel")]
    [InlineData(@"\\nas\fotos", false), InlineData(@"\\?\UNC\nas\fotos", false), InlineData(@"D:\Fotos", false), InlineData(@"N:\Fotos", false), InlineData(@"C:\Daten\USB\x", false), InlineData(null, false), InlineData(@"C:\Echt", true)]
    public void Verknuepfung(string? ziel, bool geht)
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows prüfbar"); return; }
        Assert.Equal(geht, FileBrowser.WindowsTrashProblem(@"C:\Fotos\link\a.jpg", Pc(new(StringComparer.OrdinalIgnoreCase) { [@"C:\Fotos\link"] = ziel })) is null);
        Assert.Null(FileBrowser.WindowsTrashProblem(@"C:\Fotos\link", Pc(new(StringComparer.OrdinalIgnoreCase) { [@"C:\Fotos\link"] = ziel }))); // die Verknüpfung selbst: nur sie wandert in den Papierkorb
    }

    [Theory(DisplayName = "T-0828e Papierkorb: ein Link ins Netz wird erkannt, ohne ihn zu öffnen")]
    [InlineData(@"\\server\x"), InlineData(@"\??\UNC\server\x"), InlineData("//server/x"), InlineData(@"N:\x"), InlineData(@"C:\Zwischen\tief"), InlineData(@"\Device\Mup\server\x")]
    public void Netzlink(string ziel)
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows prüfbar"); return; }
        var auf = new List<string>(); var p = Pc() with { FinalPath = d => { auf.Add(d); return d; }, LinkTarget = d => d.ToUpperInvariant() switch { @"C:\FOTOS\LINK" => ziel, @"C:\ZWISCHEN" => @"\\server\x", _ => null } };
        Assert.NotNull(FileBrowser.WindowsTrashProblem(@"C:\Fotos\link\a.jpg", p)); Assert.Empty(auf); Assert.Null(FileBrowser.WindowsTrashProblem(@"C:\Fotos\a.jpg", p)); Assert.Single(auf);
    }

    [Fact(DisplayName = "T-0828e Papierkorb: unbekannte Einstellung oder unbekanntes Laufwerk heißt ablehnen, „sofort löschen“ ebenso")]
    public void Zweifel()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows prüfbar"); return; }
        Assert.Equal(FileBrowser.UnknownDriveReason, FileBrowser.WindowsTrashProblem(@"C:\a\b.jpg", Pc(ohneEinstellung: true)));
        Assert.Equal(FileBrowser.UnknownDriveReason, FileBrowser.WindowsTrashProblem(@"C:\a\b.jpg", Pc() with { Volume = _ => null }));
        Assert.Equal(FileBrowser.UnknownDriveReason, FileBrowser.WindowsTrashProblem(@"C:\a\b.jpg", Pc() with { FinalPath = _ => throw new IOException("weg") }));
        Assert.Contains("sofort löschen", FileBrowser.WindowsTrashProblem(@"C:\a\b.jpg", Pc(einstellung: new(true, null))));
    }

    [Fact(DisplayName = "T-0828e Papierkorb (echt, nur lesend): normale Datei geht, dieselbe über eine Junction auch, über ein SUBST-Laufwerk nicht")]
    public void Echt()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows prüfbar"); return; }
        var f = Foto(Path.Combine("echt", "a.jpg")); if (FileBrowser.WindowsTrashProblem(f) is { } why) { Ueberspringen.Weil("Temp-Laufwerk ohne nutzbaren Papierkorb: " + why); return; }
        Junction(P("link"), P("echt")); Assert.Null(FileBrowser.WindowsTrashProblem(Path.Combine(P("link"), "a.jpg"))); Directory.Delete(P("link"));
        static void Subst(string args) { using var p = Process.Start(new ProcessStartInfo("subst.exe", args) { CreateNoWindow = true, UseShellExecute = false })!; p.WaitForExit(10_000); }
        var frei = "QRTUVW".First(c => !Directory.Exists(c + @":\")) + ":"; Subst($"{frei} \"{P("echt")}\"");
        try { Assert.True(File.Exists(frei + @"\a.jpg")); Assert.Equal(FileBrowser.NoBinReason, FileBrowser.WindowsTrashProblem(frei + @"\a.jpg")); if (OperatingSystem.IsWindows()) Assert.Throws<NoRecycleBinException>(() => FileBrowser.SystemRecycle(frei + @"\a.jpg")); Assert.True(File.Exists(f)); }
        finally { Subst($"{frei} /D"); }
    }

    [Fact(DisplayName = "T-0828e Papierkorb: im ganzen Quelltext gibt es genau eine Stelle, die Windows löschen lässt")]
    public void Eine_Stelle()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (d is not null && !Directory.Exists(Path.Combine(d.FullName, "src", "Trendo.Core"))) d = d.Parent;
        Assert.NotNull(d);
        var treffer = Directory.EnumerateFiles(Path.Combine(d.FullName, "src"), "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar))
            .Where(f => File.ReadAllText(f) is var t && (t.Contains("SHFileOperationW", StringComparison.Ordinal) || t.Contains("SendToRecycleBin", StringComparison.Ordinal) || t.Contains("IFileOperation", StringComparison.Ordinal))).Select(Path.GetFileName).ToList();
        Assert.Equal(["FileBrowser.cs"], treffer);
    }

    // ---------- Rückgängig, Sperren, Bericht ----------

    [Fact(DisplayName = "T-0828e Rückgängig: die Seitendatei ist danach Byte für Byte wie vorher, auch mit 251 Wörtern; eine neue verschwindet wieder")]
    public void Rueckgaengig_bytegleich()
    {
        var f = Foto("viele.jpg"); var s = f + ".xmp"; VieleWoerter(s); var sha = Sha(s);
        var a = PhotoXmp.Change(f, m => m with { Rating = 5 }); var b = PhotoXmp.Change(f, m => m with { Keywords = m.Keywords.Skip(20).Append("neu").ToList(), Label = "rot" }); Assert.NotEqual(sha, Sha(s));
        Assert.Equal(5, PhotoXmp.Undo(b).Rating); Assert.Equal(2, PhotoXmp.Undo(a).Rating); Assert.Equal(sha, Sha(s)); Assert.Equal(2, PhotoXmp.Read(f).Rating);
        var g = Foto("ohne.jpg"); PhotoXmp.Undo(PhotoXmp.Change(g, m => m with { Rating = 3 })); Assert.False(File.Exists(g + ".xmp"));
        PhotoXmp.Change(g, m => m with { Rating = 3 }); var weg = PhotoXmp.Change(g, _ => PhotoMark.None); Assert.False(File.Exists(g + ".xmp")); PhotoXmp.Undo(weg); Assert.Equal(3, PhotoXmp.Read(g).Rating);
    }

    [Fact(DisplayName = "T-0828e Rückgängig: hat ein anderes Programm inzwischen etwas geändert, geht nur die eigene Änderung zurück, lange Wörter bleiben lang")]
    public void Rueckgaengig_nach_fremder_Aenderung()
    {
        var f = Foto("viele.jpg"); var s = f + ".xmp"; var w = VieleWoerter(s);
        var schritt = PhotoXmp.Change(f, m => m with { Rating = 5, Keywords = m.Keywords.Where(k => k != w[248]).Append("eigenes").ToList() });
        File.WriteAllText(s, File.ReadAllText(s).Replace("<rdf:li>Wort 003</rdf:li>", "<rdf:li>Wort 003</rdf:li><rdf:li>von außen</rdf:li>", StringComparison.Ordinal));
        PhotoXmp.Undo(schritt); var n = PhotoXmp.Read(f); Assert.Equal(2, n.Rating); Assert.Contains("von außen", n.Keywords); Assert.Contains(w[248], n.Keywords); Assert.DoesNotContain("eigenes", n.Keywords); Assert.Equal(252, n.Keywords.Count);
    }

    [Fact(DisplayName = "T-0828e foto.xmp: Sterne wegnehmen bringt die alten Sterne aus der Lightroom-Datei nicht zurück")]
    public void Leeren_neben_Lightroom()
    {
        var f = Foto("l.jpg"); PhotoXmp.Update(f, m => m with { Rating = 4 }); File.Move(f + ".xmp", P("l.xmp")); PhotoXmp.Update(f, m => m with { Rating = 5 }); PhotoXmp.Update(f, m => m with { Rating = 0 }); Assert.Equal(0, PhotoXmp.Read(f).Rating);
    }

    [Fact(DisplayName = "T-0828e Gesperrt: schreibgeschützt und „in anderem Programm geöffnet“ werden schnell erkannt und unterschieden")]
    public void Sperren()
    {
        var f = Foto("a.jpg"); var s = f + ".xmp"; Xmp(s, 2); var sha = Sha(s); var sw = Stopwatch.StartNew();
        File.SetAttributes(s, FileAttributes.ReadOnly); Assert.Contains("schreibgeschützt", Assert.Throws<IOException>(() => PhotoXmp.Change(f, m => m with { Rating = 5 }, 4)).Message); Assert.True(sw.ElapsedMilliseconds < 500); File.SetAttributes(s, FileAttributes.Normal);
        if (OperatingSystem.IsWindows())
        {
            sw.Restart();
            using (new FileStream(s, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) Assert.Contains("anderen Programm geöffnet", Assert.Throws<IOException>(() => PhotoXmp.Change(f, m => m with { Rating = 5 }, 4)).Message);
            Assert.True(sw.ElapsedMilliseconds < 1500, $"{sw.ElapsedMilliseconds} ms");
        }
        Assert.Equal(sha, Sha(s)); Assert.Empty(Directory.GetFiles(_dir, "*.tmp"));
    }

    [Fact(DisplayName = "T-0828e Einlesen: gesperrte Fotos fehlen nicht still, der Bericht nennt Datei und Grund")]
    public void Bericht()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("Sperren gelten so nur unter Windows"); return; }
        Foto(Path.Combine("b", "a.jpg")); var zu = Foto(Path.Combine("b", "zu.jpg")); var r = new PhotoReport();
        using (new FileStream(zu, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) Assert.Single(new PhotoLibrary(P("daten")).Scan([P("b")], report: r));
        Assert.Equal([(zu, "in einem anderen Programm geöffnet")], r.Photos); Assert.Empty(r.Folders);
        var ok = new PhotoReport(); Assert.Equal(2, new PhotoLibrary(P("daten")).Scan([P("b")], report: ok).Count); Assert.True(ok.IsEmpty);
    }
}
