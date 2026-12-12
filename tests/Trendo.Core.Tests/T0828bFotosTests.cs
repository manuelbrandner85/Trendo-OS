using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Trendo.Core.Kreativ;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0828b: Kern der Fotobibliothek – Aufnahmedaten, Seitendateien, Fingerabdruck, Filter, Zeitachse, Orte, Verzeichnis, Mitziehen beim Einsortieren.
/// Alle Fotos sind selbst erzeugt und liegen in eigenen Temp-Ordnern.</summary>
public class T0828bFotosTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "trendo-t0828b-kern-" + Guid.NewGuid().ToString("N")[..10]);
    readonly AuditLog _audit;
    public T0828bFotosTests() { Directory.CreateDirectory(_dir); _audit = new AuditLog(Path.Combine(_dir, "daten", "audit.jsonl")); }
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } GC.SuppressFinalize(this); }

    static string Sha(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f)));
    string Foto(string rel, ExifBau.Angaben? a = null)
    {
        var f = Path.Combine(_dir, rel); Directory.CreateDirectory(Path.GetDirectoryName(f)!);
        File.WriteAllBytes(f, ExifBau.In([0xFF, 0xD8, .. Encoding.UTF8.GetBytes(rel), 0xFF, 0xD9], a ?? new())); return f;
    }
    static PhotoItem It(string name, DateTime? taken = null, PhotoMark? mark = null, string camera = "", double? lat = null, double? lon = null, long bytes = 1, PhotoPrint? print = null) =>
        new() { Path = Path.Combine(@"C:\Fotos", name), Taken = taken ?? new DateTime(2025, 7, 1), Mark = mark ?? PhotoMark.None, Camera = camera, Lat = lat, Lon = lon, Bytes = bytes, Print = print };

    // ---------- EXIF ----------

    [Fact(DisplayName = "T-0828b EXIF: Objektiv, Ort und Belichtung; Süd und West sind negativ")]
    public void Exif()
    {
        var e = VisionKit.Exif(File.ReadAllBytes(Foto("a.jpg", new(new(2025, 7, 14, 10, 30, 0), "Beispiel", "K10", "Beispiel 35mm f/1.8", (48.137154, 11.576124), 6, 200, (1, 250), (28, 10), (35, 1)))))!;
        Assert.Equal(new DateTime(2025, 7, 14, 10, 30, 0), e.Taken); Assert.Equal("Beispiel 35mm f/1.8", e.Lens); Assert.Equal(6, e.Orientation);
        Assert.Equal("1/250 s", e.Exposure); Assert.Equal("f/2.8", e.FNumber); Assert.Equal("35 mm", e.Focal); Assert.Equal(200, e.Iso);
        Assert.Equal(48.137154, e.Gps!.Value.Lat, 5); Assert.Equal(11.576124, e.Gps.Value.Lon, 5);
        var s = VisionKit.Exif(File.ReadAllBytes(Foto("b.jpg", new(Gps: (-33.8568, -70.25)))))!.Gps!.Value;
        Assert.Equal(-33.8568, s.Lat, 4); Assert.Equal(-70.25, s.Lon, 4);
    }

    [Fact(DisplayName = "T-0828b EXIF: 0/0, unmögliche und abgeschnittene Orte gelten nicht als Ort")]
    public void Exif_kaputt()
    {
        Assert.Null(VisionKit.Exif(File.ReadAllBytes(Foto("null.jpg", new(Gps: (0, 0)))))!.Gps);
        Assert.Null(VisionKit.Exif(File.ReadAllBytes(Foto("quer.jpg", new(Gps: (95, 10)))))!.Gps);
        var b = File.ReadAllBytes(Foto("c.jpg", new(new(2025, 1, 1), "A", "B", "C", (1, 2))));
        for (var i = 0; i < b.Length; i++) _ = VisionKit.Exif(b[..i]);
        for (var i = 12; i < b.Length; i++) { var x = (byte[])b.Clone(); x[i] ^= 0xFF; _ = VisionKit.Exif(x); }
    }

    // ---------- Seitendatei ----------

    [Fact(DisplayName = "T-0828b XMP: Sterne, Farbe und Schlagwörter stehen neben dem Foto, das Foto bleibt Byte für Byte gleich")]
    public void Xmp_schreiben_lesen()
    {
        var f = Foto(Path.Combine("Über uns", "Straße & Café.jpg")); var sha = Sha(f);
        var (before, after) = PhotoXmp.Update(f, m => m with { Rating = 4, Label = "gruen", Keywords = ["Urlaub", "  Grüße   aus <Rom> ", "urlaub"] });
        Assert.True(before.IsEmpty); Assert.Equal(["Urlaub", "Grüße aus <Rom>"], after.Keywords);
        Assert.Equal(f + ".xmp", PhotoXmp.Existing(f)); Assert.True(PhotoXmp.Read(f).Same(after)); Assert.Equal(sha, Sha(f));
        var x = XDocument.Load(f + ".xmp"); XNamespace xmp = "http://ns.adobe.com/xap/1.0/", digi = "http://www.digikam.org/ns/1.0/";
        var d = x.Descendants().First(e => e.Name.LocalName == "Description");
        Assert.Equal("4", (string?)d.Attribute(xmp + "Rating")); Assert.Equal("Green", (string?)d.Attribute(xmp + "Label")); Assert.Equal("4", (string?)d.Attribute(digi + "ColorLabel"));
        PhotoXmp.Update(f, _ => PhotoMark.None);
        Assert.False(File.Exists(f + ".xmp")); Assert.Equal(sha, Sha(f)); // leere eigene Datei bleibt nicht liegen
    }

    [Fact(DisplayName = "T-0828b XMP: fremde Angaben bleiben, Schlagwortbäume von digiKam und Lightroom gehen mit")]
    public void Xmp_fremd()
    {
        var f = Foto("f.jpg");
        File.WriteAllText(f + ".xmp", """
            <x:xmpmeta xmlns:x="adobe:ns:meta/"><rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#">
            <rdf:Description rdf:about="" xmlns:xmp="http://ns.adobe.com/xap/1.0/" xmlns:crs="http://ns.adobe.com/camera-raw-settings/1.0/" xmlns:dc="http://purl.org/dc/elements/1.1/" xmlns:digiKam="http://www.digikam.org/ns/1.0/" xmlns:lr="http://ns.adobe.com/lightroom/1.0/" crs:Exposure2012="+0.50">
            <xmp:Rating>2</xmp:Rating><xmp:Label>Auswahl</xmp:Label>
            <dc:subject><rdf:Bag><rdf:li>Rom</rdf:li><rdf:li>Anna</rdf:li></rdf:Bag></dc:subject>
            <digiKam:TagsList><rdf:Seq><rdf:li>Orte/Rom</rdf:li><rdf:li>Personen/Anna</rdf:li></rdf:Seq></digiKam:TagsList>
            <lr:hierarchicalSubject><rdf:Bag><rdf:li>Orte|Rom</rdf:li></rdf:Bag></lr:hierarchicalSubject>
            </rdf:Description></rdf:RDF></x:xmpmeta>
            """);
        var m = PhotoXmp.Read(f); Assert.Equal(2, m.Rating); Assert.Equal("Auswahl", m.Label); Assert.Equal(["Rom", "Anna"], m.Keywords);
        PhotoXmp.Update(f, x => x with { Rating = 5, Keywords = ["Anna", "Familie"] });
        var t = File.ReadAllText(f + ".xmp");
        Assert.Contains("+0.50", t); Assert.Contains("Personen/Anna", t); Assert.DoesNotContain("Rom", t); Assert.Contains("Familie", t);
        var n = PhotoXmp.Read(f); Assert.Equal(5, n.Rating); Assert.Equal("Auswahl", n.Label);
        PhotoXmp.Update(f, _ => PhotoMark.None); Assert.Contains("+0.50", File.ReadAllText(f + ".xmp")); // enthält Fremdes: bleibt
    }

    [Fact(DisplayName = "T-0828b XMP: beschädigte Seitendatei und Verweise nach außen werden nie überschrieben oder geladen")]
    public void Xmp_kaputt()
    {
        var f = Foto("k.jpg"); File.WriteAllText(f + ".xmp", "<x:xmpmeta kaputt"); var sha = Sha(f + ".xmp");
        Assert.Throws<InvalidDataException>(() => PhotoXmp.Read(f)); Assert.Throws<InvalidDataException>(() => PhotoXmp.Update(f, m => m with { Rating = 3 })); Assert.Equal(sha, Sha(f + ".xmp"));
        File.WriteAllText(f + ".xmp", "<!DOCTYPE a [<!ENTITY e SYSTEM \"file:///C:/Windows/win.ini\">]><a>&e;</a>");
        Assert.Throws<InvalidDataException>(() => PhotoXmp.Read(f));
        var it = Assert.Single(new PhotoLibrary(Path.Combine(_dir, "daten")).Scan([_dir])); Assert.Contains("beschädigt", it.MarkProblem); Assert.True(it.Mark.IsEmpty);
        Assert.Throws<FileNotFoundException>(() => PhotoXmp.Update(Path.Combine(_dir, "weg.jpg"), m => m with { Rating = 1 }));
    }

    [Fact(DisplayName = "T-0828b XMP: Angaben aus foto.xmp (Lightroom) werden gelesen, geschrieben wird foto.jpg.xmp")]
    public void Xmp_lightroom_name()
    {
        var f = Foto("l.jpg"); var tmp = Foto("vorlage.jpg"); PhotoXmp.Update(tmp, m => m with { Rating = 3 }); File.Move(tmp + ".xmp", Path.Combine(_dir, "l.xmp")); var sha = Sha(Path.Combine(_dir, "l.xmp"));
        Assert.Equal(3, PhotoXmp.Read(f).Rating);
        PhotoXmp.Update(f, m => m with { Rating = 5 });
        Assert.Equal(sha, Sha(Path.Combine(_dir, "l.xmp"))); Assert.Equal(5, PhotoXmp.Read(f).Rating);
    }

    // ---------- Fingerabdruck ----------

    static byte[] Bild(int w, int h, int art, double hell = 1)
    {
        var b = new byte[w * h * 4];
        for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
            {
                double u = x / (double)w, v = y / (double)h;
                var s = art switch { 0 => Math.Sin(u * 9) * Math.Cos(v * 7), 1 => Math.Sin(v * 14 + u * 3), _ => Math.Cos((u - .5) * (v - .5) * 40) } * .5 + .5;
                var i = (y * w + x) * 4; b[i] = (byte)(s * 220 * hell); b[i + 1] = (byte)(s * 180 * hell); b[i + 2] = (byte)(60 * hell); b[i + 3] = 255;
            }
        return b;
    }

    [Fact(DisplayName = "T-0828b Ähnliche: verkleinert und leicht heller zählt als ähnlich, ein anderes Motiv nicht; bestes Foto steht vorn")]
    public void Fingerabdruck()
    {
        var a = PhotoPrint.From(Bild(640, 480, 0), 640, 480); var klein = PhotoPrint.From(Bild(160, 120, 0, .93), 160, 120); var anders = PhotoPrint.From(Bild(640, 480, 1), 640, 480); var drittes = PhotoPrint.From(Bild(640, 480, 2), 640, 480);
        Assert.True(a.Distance(klein) <= PhotoPrint.Strict, $"Abstand {a.Distance(klein)}"); Assert.False(a.Similar(anders, PhotoPrint.Loose)); Assert.False(a.Similar(drittes, PhotoPrint.Loose));
        PhotoItem[] l = [It("klein.jpg", bytes: 10, print: klein), It("gross.jpg", new(2025, 8, 1), bytes: 99, print: a), It("anders.jpg", print: anders), It("ohne.jpg")];
        var g = Assert.Single(PhotoLibrary.Similar(l, PhotoPrint.Default)); Assert.Equal(["gross.jpg", "klein.jpg"], g.Select(p => p.Name));
        l[0].Mark = PhotoMark.None with { Rating = 5 };
        Assert.Equal("klein.jpg", PhotoLibrary.Similar(l, PhotoPrint.Default)[0][0].Name); // eigene Sterne zählen mehr als die Dateigröße
    }

    [Fact(DisplayName = "T-0828b Ähnliche: einfarbige Bilder verschiedener Farbe gelten nicht als gleich")]
    public void Einfarbig()
    {
        static PhotoPrint P(byte r, byte g, byte b) { var x = new byte[64 * 64 * 4]; for (var i = 0; i < x.Length; i += 4) { x[i] = r; x[i + 1] = g; x[i + 2] = b; x[i + 3] = 255; } return PhotoPrint.From(x, 64, 64); }
        Assert.False(P(255, 0, 0).Similar(P(0, 0, 255), PhotoPrint.Loose)); Assert.True(P(255, 0, 0).Similar(P(254, 1, 0), PhotoPrint.Default));
    }

    // ---------- Filter, Zeitachse, Orte ----------

    [Fact(DisplayName = "T-0828b Filter: Text, Sterne, Farbe, Schlagwort, Kamera, Zeitraum und Umkreis, auch zusammen")]
    public void Filter()
    {
        PhotoItem[] l =
        [
            It("strand.jpg", new(2025, 7, 14, 23, 59, 0), new(5, "gruen", ["Urlaub", "Meer"]), "Beispiel K10", 54.18, 12.08), It("berg.jpg", new(2025, 7, 15), new(3, "", ["Urlaub"]), "Handy X", 47.42, 10.98),
            It("beleg.png", new(2024, 1, 2), new(-1, "", [])), It("leer.jpg", new(2023, 5, 5)),
        ];
        string[] N(PhotoFilter f) => f.Apply(l).Select(p => p.Name).ToArray();
        Assert.True(new PhotoFilter().IsEmpty); Assert.Equal(4, N(new()).Length);
        Assert.Equal(["strand.jpg"], N(new() { Stars = 4 })); Assert.Equal(["beleg.png"], N(new() { Stars = -1 })); Assert.Equal(["leer.jpg"], N(new() { Stars = -2 }));
        Assert.Equal(["strand.jpg"], N(new() { Label = "gruen" })); Assert.Equal(3, N(new() { Label = "ohne" }).Length);
        Assert.Equal(["strand.jpg", "berg.jpg"], N(new() { Keyword = "urlaub" })); Assert.Equal(["berg.jpg"], N(new() { Camera = "handy x" }));
        Assert.Equal(["strand.jpg"], N(new() { From = new(2025, 7, 14), To = new(2025, 7, 14) })); // der ganze letzte Tag zählt
        Assert.Equal(["strand.jpg", "berg.jpg"], N(new() { Text = "Juli 2025" })); Assert.Equal(["strand.jpg"], N(new() { Text = "meer k10" })); Assert.Empty(N(new() { Text = "meer handy" }));
        Assert.Equal(["strand.jpg", "berg.jpg"], N(new() { OnlyPlace = true })); Assert.Equal(["strand.jpg"], N(new() { Near = (54.18, 12.10, 5) }));
        Assert.Empty(N(new() { Keyword = "Urlaub", Stars = -1 }));
    }

    [Fact(DisplayName = "T-0828b Zeitachse und Sortierung: Jahre und Monate mit Anzahl, Überschriften passend zur Reihenfolge")]
    public void Zeitachse()
    {
        PhotoItem[] l = [It("a.jpg", new(2025, 7, 1)), It("b.jpg", new(2025, 7, 9)), It("c.jpg", new(2025, 12, 1), PhotoMark.None with { Rating = 5 }), It("d.jpg", new(2023, 1, 1))];
        var t = PhotoLibrary.Timeline(l); Assert.Equal([2025, 2023], t.Select(y => y.Year)); Assert.Equal(3, t[0].Count); Assert.Equal([("Dezember", 1), ("Juli", 2)], t[0].Months.Select(m => (m.Name, m.Count)));
        Assert.Equal(["c.jpg", "b.jpg", "a.jpg", "d.jpg"], PhotoLibrary.Sort(l, "neu").Select(p => p.Name)); Assert.Equal("d.jpg", PhotoLibrary.Sort(l, "alt")[0].Name);
        Assert.Equal(["5 Sterne", "Ohne Sterne"], PhotoLibrary.Sections(PhotoLibrary.Sort(l, "sterne"), "sterne").Select(s => s.Title)); Assert.Equal("Dezember 2025", PhotoLibrary.Sections(PhotoLibrary.Sort(l, "neu"), "neu")[0].Title);
    }

    [Fact(DisplayName = "T-0828b Orte: nahe Fotos werden eine Stelle, der Umkreis enthält alle ihre Fotos")]
    public void Orte()
    {
        var l = Enumerable.Range(0, 500).Select(i => It($"{i}.jpg", lat: 48 + i % 7 * 0.3 + i * 1e-6, lon: 11 + i % 5 * 0.4)).Append(It("ohne.jpg")).ToList();
        var p = PhotoLibrary.Places(l, 20); Assert.True(p.Count <= 20); Assert.Equal(500, p.Sum(x => x.Count));
        foreach (var x in p) Assert.True(new PhotoFilter { Near = (x.Lat, x.Lon, x.Km) }.Apply(l).Count() >= x.Count);
        Assert.Empty(PhotoLibrary.Places([It("ohne.jpg")]));
    }

    // ---------- Einlesen ----------

    [Fact(DisplayName = "T-0828b Einlesen: nur Bilder, doppelt genannte Ordner einmal, Verzeichnis spart erneutes Lesen und merkt Fingerabdrücke")]
    public void Einlesen()
    {
        var lib = new PhotoLibrary(Path.Combine(_dir, "daten")); var ordner = Path.Combine(_dir, "bilder");
        var a = Foto(Path.Combine("bilder", "Süden", "a.jpg"), new(new(2025, 7, 14), Model: "K10", Gps: (48.1, 11.5))); Foto(Path.Combine("bilder", "b.jpg"), new(new(2024, 1, 1))); File.WriteAllText(Path.Combine(ordner, "notiz.txt"), "x");
        PhotoXmp.Update(a, m => m with { Rating = 4 });
        var l = lib.Scan([ordner, Path.Combine(ordner, "Süden"), Path.Combine(_dir, "gibt es nicht")]);
        Assert.Equal(["a.jpg", "b.jpg"], l.Select(p => p.Name)); Assert.Equal(4, l[0].Mark.Rating); Assert.True(l[0].FromExif && l[0].HasPlace); Assert.Equal("K10", l[0].Camera);
        l[0].Print = new PhotoPrint(1, 2, 3, 4, 5); lib.Remember(l);
        var again = new PhotoLibrary(Path.Combine(_dir, "daten")).Scan([ordner]); Assert.Equal(new PhotoPrint(1, 2, 3, 4, 5), again[0].Print); Assert.Equal(4, again[0].Mark.Rating);
        File.WriteAllBytes(a, ExifBau.In([0xFF, 0xD8, 0xFF, 0xD9], new(new(2020, 2, 2)))); // geändert: neu gelesen, alter Fingerabdruck gilt nicht mehr
        var neu = new PhotoLibrary(Path.Combine(_dir, "daten")).Scan([ordner]).Single(p => p.Name == "a.jpg"); Assert.Equal(2020, neu.Taken.Year); Assert.Null(neu.Print);
        File.WriteAllText(Path.Combine(_dir, "daten", "fotos", "bibliothek.json"), "{kaputt"); Assert.Equal(2, lib.Scan([ordner]).Count);
        using var cts = new CancellationTokenSource(); cts.Cancel(); Assert.ThrowsAny<OperationCanceledException>(() => lib.Scan([ordner], ct: cts.Token));
    }

    // ---------- Einsortieren ----------

    [Theory(DisplayName = "T-0828b Einsortieren: die Seitendatei geht mit dem Foto mit und kommt beim Zurücknehmen zurück")]
    [InlineData(true), InlineData(false)]
    public void Einsortieren(bool copy)
    {
        var a = Foto(Path.Combine("quelle", "a.jpg"), new(new(2025, 7, 14))); PhotoXmp.Update(a, m => m with { Rating = 4 }); var ziel = Path.Combine(_dir, "ziel", "2025", "a.jpg");
        var log = PhotoOrganizer.Run(Principal.LocalOwner, _audit, [new(a, ziel)], Path.Combine(_dir, "undo"), copy);
        Assert.Equal(4, PhotoXmp.Read(ziel).Rating); Assert.Equal(copy, File.Exists(a + ".xmp")); Assert.Equal(copy, File.Exists(a));
        if (!copy) PhotoXmp.Update(ziel, m => m with { Rating = 5 }); // danach noch bewertet
        PhotoOrganizer.Undo(Principal.LocalOwner, _audit, log);
        Assert.False(File.Exists(ziel)); Assert.False(File.Exists(ziel + ".xmp")); Assert.Equal(copy ? 4 : 5, PhotoXmp.Read(a).Rating);
    }

    [Fact(DisplayName = "T-0828b Alben: verschobene Fotos bleiben in ihren Alben")]
    public void Alben()
    {
        var al = new PhotoAlbum(Path.Combine(_dir, "daten")); al.Add("Rom", [@"C:\x\a.jpg", @"C:\x\b.jpg"]); al.Add(PhotoAlbum.Favorites, [@"C:\x\a.jpg"]);
        al.Move(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [@"c:\X\a.jpg"] = @"C:\y\a.jpg" });
        Assert.Equal([@"C:\y\a.jpg", @"C:\x\b.jpg"], al.In("Rom")); Assert.Equal([@"C:\y\a.jpg"], al.In(PhotoAlbum.Favorites));
    }
}
