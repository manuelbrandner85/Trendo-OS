using System.Text;
using Trendo.Core.Kreativ;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0830 (5 bis 7): Brief mit Schrift von rechts nach links, Fotos samt Seitendateien, Verknüpfungen. Der echte Papierkorb und das Netz werden nie benutzt.</summary>
public class T0830FotosVerknuepfungTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "trendo-t0830-kern-" + Guid.NewGuid().ToString("N")[..10]); readonly AuditLog _audit;
    public T0830FotosVerknuepfungTests() { Directory.CreateDirectory(_dir); _audit = new AuditLog(Path.Combine(_dir, "daten", "audit.jsonl")); }
    public void Dispose()
    {
        foreach (var f in Directory.EnumerateFiles(_dir, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal);
        Directory.Delete(_dir, true); GC.SuppressFinalize(this);
    }
    string P(params string[] rel) => Path.Combine([_dir, .. rel]);
    string Datei(string inhalt, params string[] rel) { var f = P(rel); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, inhalt); return f; }
    string Foto(params string[] rel) { var f = Datei("", rel); File.WriteAllBytes(f, [0xFF, 0xD8, .. Encoding.UTF8.GetBytes(string.Join("/", rel)), 0xFF, 0xD9]); File.SetLastWriteTime(f, new DateTime(2025, 7, 14)); return f; }

    // ---------- 5 ----------

    [Theory(DisplayName = "T-0830 (5) Brief: Arabisch und Hebräisch im PDF gesperrt, mit Grund und ohne Datei; die Word-Datei geht; gewöhnlicher Text geht weiter")]
    [InlineData("مرحبا", "")]
    [InlineData("", "שלום עולם")]
    public void Brief_von_rechts(string text, string empfaenger)
    {
        var d = new LetterDraft { Subject = "Betreff", Body = "Hallo " + text, Recipient = "Muster\n" + empfaenger, SenderName = "Muster" }; var pdf = P("b.pdf");
        Assert.Contains("von rechts nach links", Assert.Throws<InvalidOperationException>(() => LetterPdf.Write(d, pdf)).Message); Assert.False(File.Exists(pdf));
        Letters.WriteDocx(d, P("b.docx")); Assert.True(File.Exists(P("b.docx")));
        d.Body = "Hallo 日本 😀"; d.Recipient = "Muster"; LetterPdf.Write(d, pdf); Assert.True(File.Exists(pdf));
    }

    // ---------- 6 ----------

    string Kopieren(params string[] fotos) => PhotoOrganizer.Run(Principal.LocalOwner, _audit, PhotoOrganizer.Plan(fotos.Select(f => new Photo(f, new DateTime(2025, 7, 14), new FileInfo(f).Length, true)), P("ziel"), "jahr", false), P("undo"), true);

    [Theory(DisplayName = "T-0830 (6) Rückgängig nach Kopieren: eine gesperrte Kopie oder Seitendatei hält die anderen nicht auf, Foto und .xmp bleiben zusammen; nach dem Freigeben holt ein zweiter Versuch den Rest")]
    [InlineData("a.jpg")]
    [InlineData("a.jpg.xmp")]
    [InlineData("a.xmp")]
    public void Rueckgaengig_gesperrt(string gesperrt)
    {
        var fotos = new[] { Foto("quelle", "a.jpg"), Foto("quelle", "b.jpg"), Foto("quelle", "c.jpg") }; foreach (var f in fotos) Datei("<x/>", "quelle", Path.GetFileName(f) + ".xmp"); Datei("<y/>", "quelle", "a.xmp");
        var log = Kopieren(fotos); var ziel = P("ziel", "2025"); string[] a = ["a.jpg", "a.jpg.xmp", "a.xmp"]; Assert.All(a, n => Assert.True(File.Exists(Path.Combine(ziel, n))));
        using (File.Open(Path.Combine(ziel, gesperrt), FileMode.Open, FileAccess.Read, FileShare.Read)) // lesbar, aber nicht löschbar
        {
            Assert.Equal((2, 1), PhotoOrganizer.Undo(Principal.LocalOwner, _audit, log));
            Assert.Equal(a, Directory.GetFiles(ziel).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal)); Assert.True(File.Exists(log));
        }
        Assert.Equal((1, 0), PhotoOrganizer.Undo(Principal.LocalOwner, _audit, log)); Assert.Empty(Directory.GetFiles(ziel)); Assert.False(File.Exists(log)); Assert.All(fotos, f => Assert.True(File.Exists(f)));
    }

    [Fact(DisplayName = "T-0830 (6) Rückgängig nach Kopieren: ganz gesperrte und schreibgeschützte Kopien")]
    public void Rueckgaengig_ganz_gesperrt()
    {
        var a = Foto("quelle", "a.jpg"); var b = Foto("quelle", "b.jpg"); File.SetAttributes(b, FileAttributes.ReadOnly); var log = Kopieren(a, b);
        using (File.Open(P("ziel", "2025", "a.jpg"), FileMode.Open, FileAccess.Read, FileShare.None)) Assert.Equal((1, 1), PhotoOrganizer.Undo(Principal.LocalOwner, _audit, log));
        Assert.True(File.Exists(P("ziel", "2025", "a.jpg"))); Assert.False(File.Exists(P("ziel", "2025", "b.jpg"))); Assert.True(File.Exists(b));
    }

    [Fact(DisplayName = "T-0830 (6) Fotos nach Datum ordnen und Umbenennen: .xmp geht mit und kommt mit Rückgängig zurück, auch eine erst danach vergebene; die .xmp einer RAW-Datei bleibt; nichts wird überschrieben")]
    public void Ordnen_mit_seitendatei()
    {
        Foto("f", "a.jpg"); Datei("<a/>", "f", "a.jpg.xmp"); Foto("f", "b.jpg"); Datei("<b/>", "f", "b.xmp"); Foto("f", "c.jpg"); Datei("raw", "f", "c.cr2"); Datei("<c/>", "f", "c.xmp"); Foto("f", "d.jpg"); Datei("<d/>", "f", "d.jpg.xmp"); Datei("<fremd/>", "f", "2025", "2025-07", "d.jpg.xmp"); Foto("f", "e.jpg");
        var plan = PhotoSorter.Plan(P("f")); Assert.Equal(5, plan.Count); Assert.Equal(2, Renamer.OhneAngaben(plan)); var undo = Renamer.Apply(Principal.LocalOwner, _audit, plan, P("undo")); string z = P("f", "2025", "2025-07");
        Assert.Equal("<a/>", File.ReadAllText(Path.Combine(z, "a.jpg.xmp"))); Assert.Equal("<b/>", File.ReadAllText(Path.Combine(z, "b.xmp"))); Assert.True(File.Exists(P("f", "c.xmp"))); Assert.Equal("<fremd/>", File.ReadAllText(Path.Combine(z, "d.jpg.xmp"))); Assert.Equal("<d/>", File.ReadAllText(P("f", "d.jpg.xmp")));
        Assert.Equal(["c.cr2", "c.xmp", "d.jpg.xmp"], Directory.GetFiles(P("f")).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal));
        File.WriteAllText(Path.Combine(z, "e.jpg.xmp"), "<e/>"); File.Delete(Path.Combine(z, "a.jpg.xmp")); Renamer.Undo(Principal.LocalOwner, _audit, undo);
        Assert.Equal("<e/>", File.ReadAllText(P("f", "e.jpg.xmp"))); Assert.Equal("<b/>", File.ReadAllText(P("f", "b.xmp"))); Assert.Equal("<d/>", File.ReadAllText(P("f", "d.jpg.xmp"))); Assert.True(File.Exists(P("f", "a.jpg")));
        // Tausch: jede Bewertung bleibt bei ihrem Foto
        Datei("<1/>", "t", "x.jpg.xmp"); Datei("<2/>", "t", "y.jpg.xmp"); Foto("t", "x.jpg"); Foto("t", "y.jpg"); Renamer.Apply(Principal.LocalOwner, _audit, [new(P("t", "x.jpg"), P("t", "y.jpg")), new(P("t", "y.jpg"), P("t", "x.jpg"))], P("undo"));
        Assert.Equal("<1/>", File.ReadAllText(P("t", "y.jpg.xmp"))); Assert.Equal("<2/>", File.ReadAllText(P("t", "x.jpg.xmp")));
    }

    // ---------- 7 ----------

    static Func<string, string?> Tabelle(params (string Von, string Nach)[] l) => p => l.FirstOrDefault(x => x.Von.Equals(p, StringComparison.OrdinalIgnoreCase)).Nach;

    [Theory(DisplayName = "T-0830 (7) Zielpfad löst wie Linux auf: Ordner, Datei, Kette, relativ, ins Leere, neue Datei; ein Kreis ist nicht feststellbar")]
    [InlineData("/home/kind/Bilder/a.png", "/home/kind/Bilder/a.png")]
    [InlineData("/home/kind/Bilder/link/neu.txt", "/etc/trendo/neu.txt")]
    [InlineData("/home/kind/Bilder/datei.txt", "/home/eltern/geheim.txt")]
    [InlineData("/home/kind/Bilder/kette/x", "/etc/trendo/x")]
    [InlineData("/home/kind/Bilder/hoch/x", "/home/eltern/x")]
    [InlineData("/home/kind/Bilder/kreis/x", null)]
    public void Zielpfad(string pfad, string? ziel) => Assert.Equal(ziel, Verknuepfung.Zielpfad(pfad, Tabelle(("/home/kind/Bilder/link", "/etc/trendo"), ("/home/kind/Bilder/datei.txt", "/home/eltern/geheim.txt"), ("/home/kind/Bilder/kette", "link"), ("/home/kind/Bilder/hoch", "../../eltern"), ("/home/kind/Bilder/kreis", "kreis"))));

    [Fact(DisplayName = "T-0830 (7) Kinderprofil auf dem Linux-Weg: über eine Verknüpfung kommt nichts in den geschützten Bereich; gewöhnliche Ordner und Verknüpfungen innerhalb der Freigabe gehen; ein Kreis ist gesperrt")]
    public void Kind_linux()
    {
        var frei = P("kind"); var geheim = P("geheim"); Directory.CreateDirectory(frei); Directory.CreateDirectory(geheim); ProtectedFolders.Protect(geheim);
        using var ziele = Verknuepfung.ZieleTestweise(Tabelle((P("kind", "link"), geheim), (P("kind", "datei.txt"), P("geheim", "profile.json")), (P("kind", "ok"), P("kind", "echt")), (P("kind", "kreis"), P("kind", "kreis")))); using var f = ChildWrite.TestScope(frei);
        string? Kind(params string[] rel) => ChildWrite.Problem(Principal.ChildProfile, P(["kind", .. rel]));
        Assert.Null(Kind("neu.txt")); Assert.Null(Kind("unter", "neu.txt")); Assert.Null(Kind("ok", "neu.txt"));
        Assert.Equal(Rbac.NurErwachseneOrt, Kind("link", "neu.txt")); Assert.Equal(Rbac.NurErwachseneOrt, Kind("datei.txt")); Assert.Equal(Rbac.NurErwachseneOrt, Kind("kreis", "neu.txt"));
        Assert.True(ProtectedFolders.IsProtected(P("kind", "link", "neu.txt"))); Assert.True(ProtectedFolders.IsProtected(P("kind", "datei.txt"))); Assert.True(ProtectedFolders.IsProtected(P("kind", "kreis", "x"))); Assert.False(ProtectedFolders.IsProtected(P("kind", "ok", "x")));
        Assert.Null(ChildWrite.Problem(Principal.LocalOwner, P("kind", "link", "neu.txt")));
    }

    [Fact(DisplayName = "T-0830 (7) Doppelte-Suche der Speicherkarte: folgt keiner Verknüpfung, findet echte Kopien weiter")]
    public void Doppelte()
    {
        var inhalt = new string('x', 100); Datei(inhalt, "d", "a.bin"); Datei(inhalt, "d", "u", "b.bin"); Datei(inhalt, "d", "netz", "c.bin"); Datei(inhalt, "d", "link.bin");
        using (Verknuepfung.Testweise(p => p == P("d", "netz") || p == P("d", "link.bin") ? 0xA000000C : null)) Assert.Equal([P("d", "a.bin"), P("d", "u", "b.bin")], Assert.Single(FileAnalysis.Duplicates(P("d"))));
        Assert.Equal(4, Assert.Single(FileAnalysis.Duplicates(P("d"))).Count);
    }
}
