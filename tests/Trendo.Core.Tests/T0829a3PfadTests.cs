using System.IO.Pipes;
using PdfSharp.Pdf;
using Trendo.Core;
using Trendo.Core.Buero;
using Trendo.Core.Business;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829a2 (Sicherheitsprüfung): Ein Pfad aus einem fremden Dokument löst keinen Zugriff aus. Nachgewiesen mit einer Pipe auf diesem PC statt mit einem Netz:
/// „\\.\pipe\name.jpg“ beginnt wie ein Netzwerkpfad, und schon die Frage, ob es die Datei gibt, meldet sich bei der Pipe an – genau so, wie Windows sich sonst bei einem Server anmeldet.</summary>
public class T0829a3_Pfade
{
    static string Tmp() => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0829a3-" + Guid.NewGuid().ToString("N"))).FullName;
    static string Png(string ordner, string name = "bild.png")
    {
        var f = Path.Combine(ordner, name); Directory.CreateDirectory(Path.GetDirectoryName(f)!);
        File.WriteAllBytes(f, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==")); return f;
    }
    static string Pdf(string ordner, string name) { var f = Path.Combine(ordner, name); using var d = new PdfDocument(); d.AddPage(); d.Save(f); return f; }

    /// <summary>Meldet, ob sich jemand an der Pipe gemeldet hat. Sie hat genau einen Platz: Kommt der Test danach selbst noch hinein, war vorher niemand da. Das hängt an keiner Wartezeit (parallele Testläufe).</summary>
    static bool Zugriff(string form, string endung, Action<string> tun)
    {
        var name = "trendo-t0829a3-" + Guid.NewGuid().ToString("N") + endung;
        using var p = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous); _ = p.WaitForConnectionAsync();
        try { tun(form + name); } catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException) { }
        return Belegt(name);
    }
    static bool Belegt(string name) { using var c = new NamedPipeClientStream(".", name, PipeDirection.InOut); try { c.Connect(0); return false; } catch (TimeoutException) { return true; } }

    static BewerbungsAkte Akte(string foto) { var a = CvBeispiel.Akte(); a.Cv.Person.Foto = foto; return a; }
    static Karte Karte(string bild) { var k = KartenVorlagen.Neu("geburtstag"); k.Vorne.Bild = bild; k.Vorne.BildModus = "fuellen"; return k; }

    public static readonly Dictionary<string, (string Endung, Action<string, string> Tun)> Wege = new()
    {
        ["Bildmaße"] = (".jpg", (p, _) => CvSatz.BildMass(p)),
        ["Lebenslauf"] = (".jpg", (p, _) => CvSatz.Lebenslauf(Akte(p).Cv)),
        ["Deckblatt"] = (".jpg", (p, _) => CvSatz.Deckblatt(Akte(p).Cv, Akte(p).Stelle, ["Lebenslauf"])),
        ["Lebenslauf-PDF"] = (".jpg", (p, t) => CvPdf.Write(Akte(p).Cv, Path.Combine(t, "l.pdf"))),
        ["Satz-PDF"] = (".jpg", (p, t) => { var s = new Satz(); var b = new SatzSeite(); b.Teile.Add(new SatzTeil("bild", 10, 10, 30, 40) { Datei = p }); s.Seiten.Add(b); SatzPdf.Write(s, Path.Combine(t, "s.pdf")); }),
        ["Prüfung"] = (".jpg", (p, _) => CvCheck.Run(Akte(p).Cv, new DateTime(2026, 12, 1))),
        ["Anlage PDF"] = (".pdf", (p, t) => Mappen(p, t)),
        ["Anlage Bild"] = (".png", (p, t) => Mappen(p, t)),
        ["Anlage Bildseite"] = (".png", (p, t) => Mappe.BildSeite(p, Path.Combine(t, "b.pdf"))),
        ["Kartenprüfung"] = (".jpg", (p, _) => KartenKit.Pruefen(Karte(p))),
        ["Karten-PDF"] = (".jpg", (p, t) => KartenPdf.Write(Karte(p), Path.Combine(t, "k.pdf"))),
    };
    static void Mappen(string p, string t) { var a = Akte(""); a.Anlagen = [p]; Mappe.Erstellen(a, Pdf(t, "a.pdf"), Pdf(t, "c.pdf"), Path.Combine(t, "m.pdf"), Path.Combine(t, "w")); }
    public static TheoryData<string> Namen => [.. Wege.Keys];

    [Theory(DisplayName = "T-0829a2 Sicherheit: kein Zugriff auf einen Netzwerk-/Gerätepfad aus dem Dokument")]
    [MemberData(nameof(Namen))]
    public void Kein_zugriff(string weg)
    {
        var t = Tmp(); var (endung, tun) = Wege[weg];
        try
        {
            if (OperatingSystem.IsWindows()) Assert.True(Zugriff(@"\\.\pipe\", endung, p => File.Exists(p))); // die Falle schnappt schon bei File.Exists zu
            foreach (var form in new[] { @"\\.\pipe\", @"\\?\pipe\", "//./pipe/", @"\/.\pipe\" }) Assert.False(Zugriff(form, endung, p => tun(p, t)), $"{weg}: Zugriff über {form}");
        }
        finally { Directory.Delete(t, true); }
    }

    [Fact(DisplayName = "T-0829a2 Sicherheit: eine Verknüpfung im Pfad wird erkannt, bevor etwas dahinter angefasst wird")]
    public void Verknuepfung_im_pfad()
    {
        var t = Tmp();
        try
        {
            var f = Png(t, Path.Combine("netz", "unter", "bild.png")); var link = Path.Combine(t, "netz"); Assert.Equal((1, 1), CvSatz.BildMass(f)); var gesehen = new List<string>();
            using (Verknuepfung.Testweise(p => { gesehen.Add(p); return p.Equals(link, StringComparison.OrdinalIgnoreCase) ? 0xA000000C : null; }))
            {
                Assert.Equal((0, 0), CvSatz.BildMass(f)); // das Bild wäre da und lesbar – gezeigt würde es also, wenn Trendo es öffnete
                Assert.Contains(gesehen, p => p.Equals(link, StringComparison.OrdinalIgnoreCase)); Assert.DoesNotContain(gesehen, p => p.StartsWith(link + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
                Assert.Contains(CvCheck.Run(Akte(f).Cv, new DateTime(2026, 12, 1)), x => x.Luecke && x.Text.Contains("bild.png") && x.Text.Contains("Verknüpfung"));
                Assert.Contains(KartenKit.Pruefen(Karte(f)), x => x.Luecke && x.Text.Contains("Verknüpfung"));
                Assert.Contains("Verknüpfung", Assert.Throws<InvalidDataException>(() => Mappen(f, t)).Message);
            }
        }
        finally { Directory.Delete(t, true); }
    }

    [Fact(DisplayName = "T-0829a2 Sicherheit: alle Schreibweisen für einen anderen Rechner werden abgewiesen, der Grund ist verständlich")]
    public void Formen()
    {
        foreach (var p in new[] { @"\\server\freigabe\x.jpg", "//server/freigabe/x.jpg", @"\/server\x.jpg", @"\\?\UNC\server\freigabe\x.jpg", @"\\.\UNC\server\x.jpg", @"\\server@80\DavWWWRoot\x.jpg", "  \\\\server\\x.jpg" })
        { Assert.Contains("nicht auf diesem PC", Dokumentdatei.BildGrund(p)); Assert.Null(Dokumentdatei.Bild(p)); }
        foreach (var p in new[] { "file://server/freigabe/x.jpg", "file:///C:/x.jpg", "x.jpg", "", null, @"C:\a\..\x.jpg", @"C:\x.lnk", @"C:\x.jpg:y.jpg" }) { Assert.NotNull(Dokumentdatei.BildGrund(p)); Assert.Null(Dokumentdatei.Bild(p)); }
        var t = Tmp(); try { Assert.Equal(Png(t, "Größe ß.png"), Dokumentdatei.Bild(Path.Combine(t, "Größe ß.png"))); } finally { Directory.Delete(t, true); }
    }

    static readonly AsyncLocal<bool> s_netz = new();
    [Fact(DisplayName = "T-0829a2 Sicherheit: verbundenes Netzlaufwerk wird nicht angefasst, die Prüfung nennt den Grund")]
    public void Netzlaufwerk()
    {
        var t = Tmp(); var alt = SichererPfad.IstNetzlaufwerk;
        try
        {
            var f = Png(t); Assert.Equal((1, 1), CvSatz.BildMass(f)); SichererPfad.IstNetzlaufwerk = w => s_netz.Value || alt(w); s_netz.Value = true;
            Assert.Equal((0, 0), CvSatz.BildMass(f)); Assert.Contains(CvCheck.Run(Akte(f).Cv, new DateTime(2026, 12, 1)), x => x.Luecke && x.Text.Contains("nicht auf diesem PC"));
            Assert.Contains(KartenKit.Pruefen(Karte(f)), x => x.Luecke && x.Text.Contains("nicht auf diesem PC")); Assert.Contains("nicht auf diesem PC", Assert.Throws<InvalidDataException>(() => Mappen(f, t)).Message);
        }
        finally { SichererPfad.IstNetzlaufwerk = alt; s_netz.Value = false; Directory.Delete(t, true); }
    }

    [Fact(DisplayName = "T-0829a2 Gästeliste: Formeln sind im Export entschärft, beim Wiedereinlesen steht alles wieder wie vorher")]
    public void Gaeste_rundlauf()
    {
        string[] texte = ["+49 170 1234567", "=HYPERLINK(\"http://example.org\";\"x\")", "@gruppe", "-1+2", "'=schon mit Apostroph", "'normal", "Zeile 1\nZeile 2; mit Strichpunkt", "=A1\n+B2", "\"zitiert\"", "\"", "„Ü“, ß"];
        var alle = texte.Select((x, i) => new Gast { Id = "g" + i, Name = x, Email = x, Gruppe = x, Essen = x, Notiz = x, Personen = i + 1, Status = "zugesagt" }).ToList();
        var csv = Gaeste.Csv(alle); Assert.Contains("\"'+49 170 1234567\"", csv); Assert.Contains("\"'=HYPERLINK(", csv); Assert.Contains("\"'@gruppe\"", csv); Assert.Contains("\"'-1+2\"", csv);
        var zurueck = Gaeste.FromCsv("\uFEFF" + csv);
        Assert.Equal(alle.Select(g => (g.Name, g.Email, g.Gruppe, g.Essen, g.Notiz, g.Personen, g.Status)), zurueck.Select(g => (g.Name, g.Email, g.Gruppe, g.Essen, g.Notiz, g.Personen, g.Status)));
        // ein zweiter Rundlauf ändert nichts mehr; Anschriften mit Formelanfang sind ebenfalls entschärft
        Assert.Equal(csv, Gaeste.Csv(zurueck)); var adr = Gaeste.Csv([new Gast { Name = "A", Anschrift = "=cmd()\n12345 Musterstadt" }]); Assert.Contains("\"'=cmd()", adr); Assert.Equal("=cmd()\n12345 Musterstadt", Gaeste.FromCsv(adr)[0].Anschrift);
        // fremde Liste mit Zeilenumbruch im Feld, Komma als Trenner und einem offenen Anführungszeichen mitten im Text
        var fremd = Gaeste.FromCsv("name,notiz\r\nAnna,\"kommt\r\nspäter\"\r\nBerta 5\" groß,ok\r\nCara,\r\n"); Assert.Equal(["Anna", "Berta 5\" groß", "Cara"], fremd.Select(g => g.Name)); Assert.Equal("kommt\nspäter", fremd[0].Notiz);
    }

    [Fact(DisplayName = "T-0829a2 Bewerbungsliste (CSV): Formeln sind entschärft")]
    public void Bewerbungen_csv()
    {
        var csv = BewerbungsListe.Csv([new BewerbungEintrag { Firma = "=1+1", Stelle = "@x", Notiz = "+49 30 123", Frist = "2026-12-24" }]);
        Assert.Contains("\"'=1+1\";\"'@x\"", csv); Assert.Contains("\"'+49 30 123\"", csv); Assert.Contains("\"2026-12-24\"", csv);
    }
}
