using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Trendo.Core.Kreativ;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0828e: Befunde der unabhängigen Abnahme von „Fotos verwalten“ im Kern – fremde Schlagwörter, Mitziehen der Seitendateien, Verknüpfungen, unlesbare Fotos.
/// Alle Fotos sind selbst erzeugt und liegen in eigenen Temp-Ordnern; der echte Papierkorb wird nie benutzt.</summary>
public partial class T0828eFotosFixTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "trendo-t0828e-kern-" + Guid.NewGuid().ToString("N")[..10]);
    readonly AuditLog _audit;
    public T0828eFotosFixTests() { Directory.CreateDirectory(_dir); _audit = new AuditLog(Path.Combine(_dir, "daten", "audit.jsonl")); }
    public void Dispose()
    {
        // Verknüpfungen zuerst: gelöscht wird nur die Verknüpfung, nie ihr Ziel
        foreach (var d in new DirectoryInfo(_dir).EnumerateDirectories("*", new EnumerationOptions { RecurseSubdirectories = false })) if (d.LinkTarget is not null) d.Delete();
        foreach (var f in Directory.EnumerateFiles(_dir, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint })) File.SetAttributes(f, FileAttributes.Normal);
        try { Directory.Delete(_dir, true); } catch (IOException) { }
        GC.SuppressFinalize(this);
    }

    static string Sha(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f)));
    string P(params string[] rel) => Path.Combine([_dir, .. rel]);
    string Foto(string rel, DateTime? taken = null, string? inhalt = null)
    {
        var f = P(rel); Directory.CreateDirectory(Path.GetDirectoryName(f)!);
        File.WriteAllBytes(f, ExifBau.In([0xFF, 0xD8, .. Encoding.UTF8.GetBytes(inhalt ?? rel), 0xFF, 0xD9], new(taken ?? new DateTime(2025, 7, 14)))); return f;
    }
    static void Xmp(string file, int rating, params string[] words) => File.WriteAllText(file,
        "<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\">\n<rdf:Description rdf:about=\"\" xmlns:xmp=\"http://ns.adobe.com/xap/1.0/\" xmlns:dc=\"http://purl.org/dc/elements/1.1/\" " +
        $"xmp:Rating=\"{rating}\" xmp:CreatorTool=\"Beispiel\">\n<dc:subject><rdf:Bag>{string.Concat(words.Select(w => $"<rdf:li>{w}</rdf:li>"))}</rdf:Bag></dc:subject>\n</rdf:Description></rdf:RDF></x:xmpmeta>\n");

    string Run(bool copy, params string[] fotos)
    {
        var plan = PhotoOrganizer.Plan(fotos.Select(f => new Photo(f, new DateTime(2025, 7, 14), new FileInfo(f).Length, true)), P("ziel"), "jahr", false);
        return PhotoOrganizer.Run(Principal.LocalOwner, _audit, plan, P("undo"), copy);
    }
    string Ziel(string name) => P("ziel", "2025", name);
    (int Done, int Skipped) Undo(string log) => PhotoOrganizer.Undo(Principal.LocalOwner, _audit, log);

    static void Junction(string link, string ziel)
    {
        using var p = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{ziel}\"") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true })!;
        p.WaitForExit(10_000); Assert.NotNull(new DirectoryInfo(link).LinkTarget);
    }

    // ---------- 2: fremde Schlagwörter ----------

    /// <summary>251 Wörter, das längste 120 Zeichen, dazu die Schlagwortbäume von digiKam und Lightroom – mit Wörtern, die Trendo selbst anders schreiben würde.</summary>
    static List<string> VieleWoerter(string datei)
    {
        var w = Enumerable.Range(0, 248).Select(i => $"Wort {i:000}").Append(new string('L', 118) + "ng").Append("mit  zwei Leerzeichen").Append("Ende mit Komma,").ToList();
        static string Li(IEnumerable<string> l) => string.Concat(l.Select(x => $"<rdf:li>{x}</rdf:li>\n"));
        File.WriteAllText(datei, "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\">\r\n" +
            "<rdf:Description rdf:about=\"\" xmlns:xmp=\"http://ns.adobe.com/xap/1.0/\" xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:digiKam=\"http://www.digikam.org/ns/1.0/\" xmlns:lr=\"http://ns.adobe.com/lightroom/1.0/\" xmp:Rating=\"2\">\r\n" +
            $"<dc:subject><rdf:Bag>{Li(w)}</rdf:Bag></dc:subject>\r\n<digiKam:TagsList><rdf:Seq>{Li(w.Select(x => "Baum/" + x))}</rdf:Seq></digiKam:TagsList>\r\n" +
            $"<lr:hierarchicalSubject><rdf:Bag>{Li(w.Select(x => "Baum|" + x))}</rdf:Bag></lr:hierarchicalSubject>\r\n</rdf:Description></rdf:RDF></x:xmpmeta>\r\n");
        return w;
    }
    static List<string> Liste(string datei, string element) =>
        System.Xml.Linq.XDocument.Load(datei).Descendants().First(e => e.Name.LocalName == element).Descendants().Where(e => e.Name.LocalName == "li").Select(e => e.Value).ToList();

    [Fact(DisplayName = "T-0828e Schlagwörter: Sterne ändern lässt 251 fremde Wörter (längstes 120 Zeichen) und ihre Bäume unberührt")]
    public void Sterne_lassen_fremde_Woerter()
    {
        var f = Foto("viele.jpg"); var s = f + ".xmp"; var w = VieleWoerter(s); Assert.Equal(251, w.Count); Assert.Equal(120, w.Max(x => x.Length));
        var (vor, _) = PhotoXmp.Update(f, m => m with { Rating = 5 });
        Assert.Equal(5, PhotoXmp.Read(f).Rating); Assert.Equal(w, Liste(s, "subject")); Assert.Equal(w.Select(x => "Baum/" + x), Liste(s, "TagsList")); Assert.Equal(w.Select(x => "Baum|" + x), Liste(s, "hierarchicalSubject"));
        PhotoXmp.Update(f, _ => vor); Assert.Equal(2, PhotoXmp.Read(f).Rating); Assert.Equal(w, Liste(s, "subject"));
    }

    [Fact(DisplayName = "T-0828e Schlagwörter: ein Wort dazu oder weg ändert nur dieses Wort; nur neue Wörter werden gekürzt")]
    public void Ein_Wort_aendert_nur_dieses()
    {
        var f = Foto("viele.jpg"); var s = f + ".xmp"; var w = VieleWoerter(s);
        PhotoXmp.Update(f, m => m with { Keywords = [.. m.Keywords, "  Neu   hier ", new string('x', 300)] });
        var jetzt = Liste(s, "subject"); Assert.Equal(w, jetzt[..251]); Assert.Equal("Neu hier", jetzt[251]); Assert.Equal(PhotoXmp.MaxKeywordLength, jetzt[252].Length); Assert.Equal(253, jetzt.Count);
        PhotoXmp.Update(f, m => m with { Keywords = m.Keywords.Where(k => k != "Wort 007").ToList() });
        Assert.Equal(252, Liste(s, "subject").Count); Assert.DoesNotContain("Baum/Wort 007", Liste(s, "TagsList")); Assert.Contains("Baum/Wort 008", Liste(s, "TagsList")); Assert.Contains(w[248], Liste(s, "subject"));
    }

    // ---------- 3 bis 5: Einsortieren ----------

    [Fact(DisplayName = "T-0828e Einsortieren: erst nach dem Verschieben vergebene Sterne kommen mit „Rückgängig“ zum Foto zurück")]
    public void Erst_danach_bewertet()
    {
        var a = Foto(Path.Combine("quelle", "a.jpg")); var log = Run(false, a); PhotoXmp.Update(Ziel("a.jpg"), m => m with { Rating = 5 });
        Assert.Equal((1, 0), Undo(log)); Assert.Equal(5, PhotoXmp.Read(a).Rating); Assert.Empty(Directory.GetFiles(P("ziel"), "*", SearchOption.AllDirectories));
    }

    [Fact(DisplayName = "T-0828e Einsortieren: Kopie erst danach bewertet gilt als geändert und bleibt beim Zurücknehmen liegen")]
    public void Kopie_danach_bewertet()
    {
        var a = Foto(Path.Combine("quelle", "a.jpg")); var log = Run(true, a); PhotoXmp.Update(Ziel("a.jpg"), m => m with { Rating = 5 });
        Assert.Equal((0, 1), Undo(log)); Assert.Equal(5, PhotoXmp.Read(Ziel("a.jpg")).Rating);
    }

    [Theory(DisplayName = "T-0828e Einsortieren: „foto.xmp“ (Lightroom) geht mit und kommt zurück")]
    [InlineData(true), InlineData(false)]
    public void Lightroom_geht_mit(bool copy)
    {
        var a = Foto(Path.Combine("quelle", "a.jpg")); var x = P("quelle", "a.xmp"); Xmp(x, 4, "Rom"); var sha = Sha(x); var log = Run(copy, a);
        Assert.Equal(4, PhotoXmp.Read(Ziel("a.jpg")).Rating); Assert.Equal(copy, File.Exists(x));
        Assert.Equal((1, 0), Undo(log)); Assert.Equal(sha, Sha(x)); Assert.Equal(4, PhotoXmp.Read(a).Rating); Assert.Empty(Directory.GetFiles(P("ziel"), "*", SearchOption.AllDirectories));
    }

    [Fact(DisplayName = "T-0828e Einsortieren: teilt sich das Foto „foto.xmp“ mit seiner RAW-Datei, wird sie kopiert und nicht weggenommen")]
    public void Raw_behaelt_seine_Datei()
    {
        var a = Foto(Path.Combine("quelle", "a.jpg")); File.WriteAllText(P("quelle", "a.cr2"), "roh"); var x = P("quelle", "a.xmp"); Xmp(x, 4, "Rom"); var sha = Sha(x); var log = Run(false, a);
        Assert.Equal(4, PhotoXmp.Read(Ziel("a.jpg")).Rating); Assert.Equal(sha, Sha(x)); Assert.False(File.Exists(a));
        Assert.Equal((1, 0), Undo(log)); Assert.Equal(sha, Sha(x)); Assert.True(File.Exists(a)); Assert.Empty(Directory.GetFiles(P("ziel"), "*", SearchOption.AllDirectories));
    }

    [Theory(DisplayName = "T-0828e Einsortieren: zwei Fotos mit gemeinsamer „foto.xmp“ behalten beide ihre Sterne, hin und zurück")]
    [InlineData(true), InlineData(false)]
    public void Paar(bool copy)
    {
        var a = Foto(Path.Combine("quelle", "a.jpg")); var b = Foto(Path.Combine("quelle", "a.png")); var x = P("quelle", "a.xmp"); Xmp(x, 3); var sha = Sha(x); var log = Run(copy, a, b);
        Assert.Equal(3, PhotoXmp.Read(Ziel("a.jpg")).Rating); Assert.Equal(3, PhotoXmp.Read(Ziel("a.png")).Rating); Assert.Equal(copy, File.Exists(x));
        Assert.Equal((2, 0), Undo(log)); Assert.Equal(sha, Sha(x)); Assert.True(File.Exists(a) && File.Exists(b)); Assert.Empty(Directory.GetFiles(P("ziel"), "*", SearchOption.AllDirectories));
    }

    [Theory(DisplayName = "T-0828e Einsortieren: verwaiste Seitendatei am Ziel wird weder überschrieben noch dem Foto zugeschlagen")]
    [InlineData("a.jpg.xmp", true, true), InlineData("a.jpg.xmp", false, false), InlineData("a.xmp", false, true), InlineData("a.xmp", true, false)]
    public void Verwaist(string name, bool copy, bool eigene)
    {
        var a = Foto(Path.Combine("quelle", "a.jpg")); if (eigene) PhotoXmp.Update(a, m => m with { Rating = 2 });
        Directory.CreateDirectory(P("ziel", "2025")); var fremd = Ziel(name); Xmp(fremd, 5, "Fremd"); var sha = Sha(fremd);
        var log = Run(copy, a); var neu = Directory.GetFiles(P("ziel", "2025"), "*.jpg").Single();
        Assert.Equal(eigene ? 2 : 0, PhotoXmp.Read(neu).Rating); Assert.Empty(PhotoXmp.Read(neu).Keywords); Assert.Equal("a (2).jpg", Path.GetFileName(neu)); Assert.Equal(sha, Sha(fremd));
        Assert.Equal((1, 0), Undo(log)); Assert.Equal(sha, Sha(fremd)); Assert.Equal(eigene ? 2 : 0, PhotoXmp.Read(a).Rating);
    }

    [Fact(DisplayName = "T-0828e Einsortieren: taucht die verwaiste Seitendatei erst nach dem Probelauf auf, bleibt das Foto am alten Platz")]
    public void Verwaist_nach_Plan()
    {
        var a = Foto(Path.Combine("quelle", "a.jpg")); Directory.CreateDirectory(P("ziel", "2025")); Xmp(Ziel("a.jpg.xmp"), 5);
        PhotoOrganizer.Run(Principal.LocalOwner, _audit, [new(a, Ziel("a.jpg"))], P("undo"), false); Assert.True(File.Exists(a)); Assert.False(File.Exists(Ziel("a.jpg")));
    }

    [Fact(DisplayName = "T-0828e Einsortieren: liegt am alten Platz inzwischen eine andere Seitendatei, bleibt das Foto mit seinen Sternen am Ziel")]
    public void Zurueck_blockiert()
    {
        var a = Foto(Path.Combine("quelle", "a.jpg")); PhotoXmp.Update(a, m => m with { Rating = 4 }); var log = Run(false, a); Xmp(a + ".xmp", 1, "anders"); var sha = Sha(a + ".xmp");
        Assert.Equal((0, 1), Undo(log)); Assert.Equal(4, PhotoXmp.Read(Ziel("a.jpg")).Rating); Assert.Equal(sha, Sha(a + ".xmp"));
    }

    [Fact(DisplayName = "T-0828e Einsortieren: zwei verschiedene Fotos gleichen Namensstamms teilen sich am Ziel nie eine „foto.xmp“")]
    public void Fremder_Stamm()
    {
        var a = Foto(Path.Combine("q1", "a.jpg")); Xmp(P("q1", "a.xmp"), 5); var b = Foto(Path.Combine("q2", "a.png")); Run(true, a, b);
        Assert.Equal(1, Directory.GetFiles(P("ziel", "2025")).Count(f => f.EndsWith("g", StringComparison.Ordinal) && PhotoXmp.Read(f).Rating == 5));
    }

    // ---------- 8: Verknüpfungen ----------

    [Fact(DisplayName = "T-0828e Verknüpfung im Ordner: jedes Foto erscheint genau einmal, auch im Album und bei Verknüpfung auf sich selbst")]
    public void Junction_einmal()
    {
        var a = Foto(Path.Combine("bilder", "echt", "a.jpg")); Junction(P("bilder", "aaa"), P("bilder", "echt")); Junction(P("bilder", "echt", "kreis"), P("bilder"));
        try
        {
            Assert.Equal([a], new PhotoLibrary(P("daten")).Scan([P("bilder")]).Select(p => p.Path)); Assert.Equal([a], PhotoAlbum.Scan([P("bilder")]).Select(p => p.Path));
            Assert.Single(new PhotoLibrary(P("daten")).Scan([P("bilder", "aaa"), P("bilder")]));
        }
        finally { Directory.Delete(P("bilder", "echt", "kreis")); Directory.Delete(P("bilder", "aaa")); }
    }

    [Fact(DisplayName = "T-0828e Verknüpfung nach außen: deren Fotos bleiben in der Bibliothek sichtbar")]
    public void Junction_aussen()
    {
        Foto(Path.Combine("woanders", "b.jpg")); Foto(Path.Combine("bilder", "a.jpg")); Junction(P("bilder", "link"), P("woanders"));
        try { Assert.Equal(["a.jpg", "b.jpg"], new PhotoLibrary(P("daten")).Scan([P("bilder")]).Select(p => p.Name).Order()); }
        finally { Directory.Delete(P("bilder", "link")); }
    }

    // ---------- Zusatz: Verknüpfungen ins Netz nie öffnen ----------

    /// <summary>ERSETZT: Linkziele, Laufwerksart (N: = Netz) und das Öffnen. <paramref name="geoeffnet"/> hält fest, was geöffnet worden wäre; keine echte Netzverbindung.</summary>
    static LinkWeg.Quelle Netz(List<string> geoeffnet, Dictionary<string, string?> ziele, Func<string, string>? endpfad = null)
    {
        var z = new Dictionary<string, string?>(ziele, StringComparer.OrdinalIgnoreCase);
        return new(p => z.TryGetValue(p, out var t) ? t : null, d => d.StartsWith("N:", StringComparison.OrdinalIgnoreCase), p => { geoeffnet.Add(p); return endpfad?.Invoke(p) ?? p; });
    }

    [Theory(DisplayName = "T-0828e Verknüpfung ins Netz: wird gemeldet und nie geöffnet, in jeder Schreibweise")]
    [InlineData(@"\\server\x"), InlineData(@"\\?\UNC\server\x"), InlineData(@"\??\UNC\server\x"), InlineData("//server/x"), InlineData(@"N:\x"), InlineData(@"\\.\UNC\server\x")]
    [InlineData(@"\Device\Mup\server\x"), InlineData(@"\??\GLOBALROOT\Device\Mup\server\x"), InlineData(@"..\zwischen\sub"), InlineData("kreis"), InlineData(@"kette\a")]
    public void Netzlink_nie_geoeffnet(string ziel)
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows prüfbar"); return; }
        Foto(Path.Combine("echt", "b.jpg")); var a = Foto(Path.Combine("bilder", "a.jpg")); var link = P("bilder", "kreis"); Junction(link, P("echt")); // auf der Platte lokal; gemeldet wird das Ziel aus der Tabelle
        try
        {
            var auf = new List<string>(); var r = new PhotoReport(); var q = Netz(auf, new() { [link] = ziel, [P("zwischen")] = @"\\server\x", [P("bilder", "kette")] = P("kette2"), [P("kette2")] = "//server/x" });
            Assert.Equal([a], PhotoFolders.Files([P("bilder")], 8, r, quelle: q).Select(f => f.FullName)); Assert.Equal([P("bilder")], auf); // nur der selbst gewählte Ordner
            var (pfad, grund) = Assert.Single(r.Folders); Assert.Equal(link, pfad); Assert.Contains(ziel is "kreis" || ziel.Contains("Device") ? "nicht sicher bestimmbar" : "ins Netzwerk", grund);
        }
        finally { Directory.Delete(link); }
    }

    [Fact(DisplayName = "T-0828e Ordner, der selbst kein Link ist, dessen echter Ort aber im Netz liegt: kommt nicht auf die Liste")]
    public void Netz_hinter_Ordner()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows prüfbar"); return; }
        Foto(Path.Combine("echt", "b.jpg")); var a = Foto(Path.Combine("bilder", "a.jpg")); var sub = P("bilder", "sub"); Junction(sub, P("echt"));
        try
        {
            var r = new PhotoReport(); var q = Netz([], [], p => p.Equals(sub, StringComparison.OrdinalIgnoreCase) ? @"\\server\x" : p); // Reparse-Punkt ohne lesbares Linkziel
            Assert.Equal([a], PhotoFolders.Files([P("bilder")], 8, r, quelle: q).Select(f => f.FullName)); Assert.Equal((sub, "Verknüpfung ins Netzwerk"), Assert.Single(r.Folders));
        }
        finally { Directory.Delete(sub); }
    }

    [Fact(DisplayName = "T-0828e Selbst gewählter Netzordner geht weiter, samt Unterordnern und Links darin; Links auf andere Server nicht")]
    public void Netzordner_gewaehlt()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows prüfbar"); return; }
        Foto(Path.Combine("nas", "a.jpg")); Foto(Path.Combine("nas", "jahr", "b.jpg")); Foto(Path.Combine("echt", "c.jpg")); Junction(P("nas", "innen"), P("echt")); Junction(P("nas", "fremd"), P("echt"));
        try
        {
            var auf = new List<string>(); var r = new PhotoReport(); const string nas = @"\\nas\fotos"; // der Ordner „nas“ steht für \\nas\fotos
            var q = Netz(auf, new() { [P("nas", "innen")] = "woanders", [P("nas", "fremd")] = @"\\server\x", [nas + @"\innen"] = "woanders", [nas + @"\fremd"] = @"\\server\x" }, p => p.Equals(P("nas"), StringComparison.OrdinalIgnoreCase) ? nas : p);
            Assert.Equal(["a.jpg", "b.jpg", "c.jpg"], PhotoFolders.Files([P("nas")], 8, r, quelle: q).Select(f => f.Name).Order()); Assert.Equal(P("nas", "fremd"), Assert.Single(r.Folders).Path); Assert.DoesNotContain(auf, p => p.Contains("server"));
        }
        finally { Directory.Delete(P("nas", "innen")); Directory.Delete(P("nas", "fremd")); }
    }

    [Fact(DisplayName = "T-0828e Linkziel echt gelesen: Junction nennt ihr Ziel, gewöhnlicher Ordner keines, lokale Kette wird aufgelöst")]
    public void Linkziel_echt()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows prüfbar"); return; }
        Foto(Path.Combine("echt", "sub", "b.jpg")); Junction(P("eins"), P("echt")); Junction(P("zwei"), P("eins", "sub"));
        Assert.Equal(P("echt"), LinkWeg.Windows.Ziel(P("eins"))); Assert.Null(LinkWeg.Windows.Ziel(P("echt"))); Assert.Equal(LangerPfad.Endpfad(P("echt", "sub")), LinkWeg.Aufloesen(P("zwei")).Pfad);
        Assert.Equal((LinkWeg.Lage.Lokal, null), LinkWeg.Aufloesen(P("gibtsnicht")));
    }

    // ---------- Erkennung ----------

    static VisionTags.Recognition Erkannt(string f) => VisionTags.Build(f, "AB", 10, 10, null, "Ein Strand", ["Strand"], "", ["Test"], new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    [Fact(DisplayName = "T-0828e Bilder erkennen: eine beschädigte Seitendatei wird nicht überschrieben")]
    public void Erkennen_beschaedigt()
    {
        var f = Foto("a.jpg"); File.WriteAllText(f + ".xmp", "<x:xmpmeta trendo:erkennung=\"1\" trendo:verwaltung=\"1\" Sterne <kaputt"); var sha = Sha(f + ".xmp");
        Assert.False(VisionTags.WriteSidecar(Erkannt(f))); Assert.Equal(sha, Sha(f + ".xmp"));
    }

    [Fact(DisplayName = "T-0828e Bilder erkennen: erneutes Erkennen behält Sterne, Farbmarke und eigene Schlagwörter, auch viele und lange")]
    public void Erkennen_behaelt()
    {
        var f = Foto("a.jpg"); Assert.True(VisionTags.WriteSidecar(Erkannt(f))); var viele = Enumerable.Range(0, 150).Select(i => "Eigenes " + i).ToList();
        PhotoXmp.Update(f, m => m with { Rating = 4, Label = "blau", Keywords = [.. m.Keywords, .. viele] });
        Assert.True(VisionTags.WriteSidecar(Erkannt(f))); var n = PhotoXmp.Read(f); Assert.Equal((4, "blau"), (n.Rating, n.Label)); Assert.Equal(151, n.Keywords.Count); Assert.Contains("Strand", n.Keywords); Assert.Contains("Ein Strand", File.ReadAllText(f + ".xmp"));
    }
}
