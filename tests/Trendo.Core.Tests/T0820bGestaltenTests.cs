using System.Text;
using System.Text.Json.Nodes;
using PdfSharp.Pdf.IO;
using Trendo.Core.Business.Gestalten;
using Trendo.Core.Kreativ;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0820b „Gestalten“: Fachkerne von Flyer &amp; Visitenkarten (Druck-PDF mit Beschnitt), Verkaufsseiten (eigenständiges HTML) und Newsletter (E-Mail-HTML, Textfassung, .eml).</summary>
public class T0820b_Druck
{
    const double MmPt = 72 / 25.4;

    [Fact(DisplayName = "T-0820b Druck: Formate mit Beschnitt (Visitenkarte 85×55 → 91×61 mm), quer, Beschnitt ändern verschiebt Formen mit, Speichern/Laden als JSON")]
    public void Formate_und_beschnitt()
    {
        var d = DruckKit.Neu("visitenkarte");
        Assert.Equal((85.0, 55.0), DruckKit.Endformat(d));
        Assert.Equal((910.0, 610.0), DruckKit.Flaeche(d));
        DruckKit.SetzeFormat(d, "a5", false); Assert.Equal((148.0, 210.0), DruckKit.Endformat(d));
        DruckKit.SetzeFormat(d, "a5", true); Assert.Equal((210.0, 148.0), DruckKit.Endformat(d));
        DruckKit.SetzeFormat(d, "din-lang", false); Assert.Equal((99.0, 210.0), DruckKit.Endformat(d));
        var v = DruckKit.Seite(d, "vorne");
        v.Shapes.Add(VectorKit.New("rect", 100, 100, 50, 50, "r1"));
        DruckKit.SetzeSeite(d, "vorne", v);
        DruckKit.SetzeBeschnitt(d, 2);
        var r = DruckKit.Seite(d, "vorne").Shapes.Single();
        Assert.Equal(90, r.X, 6); Assert.Equal((1030.0, 2140.0), DruckKit.Flaeche(d));
        // Rundreise wie die Hülle speichert (JSON-Text)
        var wieder = JsonNode.Parse(d.ToJsonString())!.AsObject();
        Assert.Equal(d.ToJsonString(), wieder.ToJsonString());
        Assert.Equal(90, DruckKit.Seite(wieder, "vorne").Shapes.Single().X, 6);
        Assert.Throws<ArgumentException>(() => DruckKit.SetzeBeschnitt(d, 9));
        Assert.Throws<ArgumentException>(() => DruckKit.SetzeFormat(d, "a3", false));
    }

    [Fact(DisplayName = "T-0820b Druck: Prüfung findet Text im Sicherheitsabstand, Fläche ohne Beschnitt, zu kleines Bild (dpi) und winzige Schrift – Beispiele ohne Fehler")]
    public void Preflight()
    {
        Assert.DoesNotContain(DruckKit.Pruefen(DruckKit.BeispielVisitenkarte()), b => b.Stufe == "Fehler");
        Assert.DoesNotContain(DruckKit.Pruefen(DruckKit.BeispielFlyer()), b => b.Stufe == "Fehler");
        var d = DruckKit.Neu("visitenkarte"); var v = DruckKit.Seite(d, "vorne");
        var s = DruckKit.Schnitt(d);
        var t = VectorKit.New("text", s.X + 5, s.Y + 100, 300, 40, "t1", "#000000"); t.Text = "Zu nah am Rand"; t.FontSize = 30; v.Shapes.Add(t);
        var band = VectorKit.New("rect", s.X, 0, 100, 610, "band", "#123456"); v.Shapes.Add(band); // links genau an der Schnittkante, nicht im Beschnitt
        var klein = VectorKit.New("text", 400, 300, 100, 20, "klein", "#000000"); klein.Text = "winzig"; klein.FontSize = 15; v.Shapes.Add(klein); // 1,5 mm ≈ 4,3 pt
        // 100 × 100 px auf 30 mm Breite ≈ 85 dpi
        var png = Png(100, 100);
        var bild = new VShape { Id = "bild1", Kind = "image", Name = "Foto", Fill = "", X = 400, Y = 150, W = 300, H = 300, Image = "data:image/png;base64," + Convert.ToBase64String(png) };
        v.Shapes.Add(bild);
        DruckKit.SetzeSeite(d, "vorne", v);
        var f = DruckKit.Pruefen(d);
        Assert.Contains(f, b => b.Form == "t1" && b.Stufe == "Fehler" && b.Text.Contains("Sicherheitsabstand"));
        Assert.Contains(f, b => b.Form == "band" && b.Stufe == "Fehler" && b.Text.Contains("Beschnitt"));
        Assert.Contains(f, b => b.Form == "bild1" && b.Stufe == "Fehler" && b.Text.Contains("85 dpi"));
        Assert.Contains(f, b => b.Form == "klein" && b.Text.Contains("4,3 pt"));
        Assert.Contains(f, b => b.Seite == "hinten" && b.Text.Contains("leer"));
        // Band bis in den Beschnitt gezogen → kein Befund mehr
        v.Shapes.Single(x => x.Id == "band").X = 0; DruckKit.SetzeSeite(d, "vorne", v);
        Assert.DoesNotContain(DruckKit.Pruefen(d), b => b.Form == "band");
    }

    [Fact(DisplayName = "T-0820b Druck: PDF mit zwei Seiten, TrimBox = Endformat, BleedBox = Endformat + 3 mm, MediaBox mit Rand für Schnittmarken; CMYK schreibt k/K-Farben")]
    public void Pdf_boxen()
    {
        var d = DruckKit.BeispielVisitenkarte();
        var bytes = DruckKit.Pdf(d, "Visitenkarte");
        Beleg("visitenkarte-druck.pdf", bytes); Beleg("flyer-a5-druck.pdf", DruckKit.Pdf(DruckKit.BeispielFlyer(), "Flyer A5")); // Fremdprüfung (qpdf, pypdf, pdftotext) mit TRENDO_T0820B_FREMD
        using var doc = PdfReader.Open(new MemoryStream(bytes), PdfDocumentOpenMode.Import);
        Assert.Equal(2, doc.PageCount);
        foreach (var p in doc.Pages.Cast<PdfSharp.Pdf.PdfPage>())
        {
            Assert.Equal(85 * MmPt, p.TrimBox.Width, 1); Assert.Equal(55 * MmPt, p.TrimBox.Height, 1);
            Assert.Equal(91 * MmPt, p.BleedBox.Width, 1); Assert.Equal(61 * MmPt, p.BleedBox.Height, 1);
            Assert.True(p.MediaBox.Width > p.BleedBox.Width + 10 * MmPt - 0.5, "Rand für Schnittmarken fehlt");
            Assert.Equal(p.MediaBox.Width / 2, (p.TrimBox.X1 + p.TrimBox.X2) / 2, 1); // mittig
        }
        Assert.Equal("Visitenkarte", doc.Info.Title); // Text der Seiten liest pdftotext im FREMD-Beleg und PdfView im Oberflächentest
        d["cmyk"] = true;
        var cmyk = Encoding.Latin1.GetString(Inhalt(DruckKit.Pdf(d)));
        Assert.Matches(@"[\d.]+ [\d.]+ [\d.]+ [\d.]+ k", cmyk);
        Assert.DoesNotMatch(@"[\d.]+ [\d.]+ [\d.]+ rg", cmyk);
        d["schnittmarken"] = false; d["rueckseite"] = false;
        using var ohne = PdfReader.Open(new MemoryStream(DruckKit.Pdf(d)), PdfDocumentOpenMode.Import);
        Assert.Equal(1, ohne.PageCount); Assert.Equal(ohne.Pages[0].BleedBox.Width, ohne.Pages[0].MediaBox.Width, 1);
    }

    [Fact(DisplayName = "T-0820b Druck: Text einsetzen (KI-Weg) landet im Sicherheitsbereich, Pixelmaße aus PNG/JPEG-Kopf, KI darf Format nicht ändern")]
    public void Text_einsetzen()
    {
        var d = DruckKit.Neu("a6");
        var ids = DruckKit.TextEinsetzen(d, "vorne", "Herbstmarkt", "Samstag ab 10 Uhr auf dem Kirchplatz mit Kürbissen, Äpfeln und Musik aus der Region.", "info@example.org");
        Assert.Equal(3, ids.Count);
        var sb = DruckKit.Sicherheit(d);
        foreach (var s in DruckKit.Seite(d, "vorne").Shapes) { var (x, y, w, h) = VectorKit.Bounds(s); Assert.True(sb.Contains(new(x, y, w, h)), s.Id); }
        // mindestens 1,5 mm Luft zur Sicherheitslinie – Text klebt nicht auf der Linie (Befund am Render-Bild des A5-Beispiels)
        foreach (var s in DruckKit.Seite(d, "vorne").Shapes) { var (x, y, w, h) = VectorKit.Bounds(s); Assert.True(x - sb.X >= 15 - 0.01 && y - sb.Y >= 15 - 0.01 && sb.X + sb.W - (x + w) >= 15 - 0.01 && sb.Y + sb.H - (y + h) >= 15 - 0.01, s.Id); }
        Assert.DoesNotContain(DruckKit.Pruefen(d), b => b.Seite == "vorne" && b.Stufe == "Fehler");
        Assert.Equal((100, 80), DruckKit.Pixel(Png(100, 80)));
        var vorher = JsonNode.Parse(d.ToJsonString())!.AsObject(); var nachher = JsonNode.Parse(d.ToJsonString())!.AsObject(); nachher["beschnitt"] = 0.0;
        Assert.NotNull(DruckKit.KiCheck(vorher, nachher));
        Assert.Null(DruckKit.KiCheck(vorher, JsonNode.Parse(d.ToJsonString())!.AsObject()));
    }

    /// <summary>Kleines echtes PNG (einfarbig, ohne Fremdbibliothek): Signatur, IHDR, IDAT (zlib), IEND.</summary>
    internal static byte[] Png(int w, int h)
    {
        var raw = new MemoryStream();
        for (var y = 0; y < h; y++) { raw.WriteByte(0); for (var x = 0; x < w; x++) { raw.WriteByte(200); raw.WriteByte(60); raw.WriteByte(40); } }
        var z = new MemoryStream(); using (var zs = new System.IO.Compression.ZLibStream(z, System.IO.Compression.CompressionLevel.Optimal, true)) raw.WriteTo(zs);
        var o = new MemoryStream(); o.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        void Chunk(string typ, byte[] data)
        {
            var len = new byte[4]; System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(len, data.Length); o.Write(len);
            var td = Encoding.ASCII.GetBytes(typ).Concat(data).ToArray(); o.Write(td);
            var crc = new byte[4]; System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(crc, Crc(td)); o.Write(crc);
        }
        var ihdr = new byte[13]; System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(ihdr, w); System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), h);
        ihdr[8] = 8; ihdr[9] = 2; // 8 bit, RGB
        static uint Crc(byte[] b) { var c = 0xFFFFFFFFu; foreach (var x in b) { c ^= x; for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; } return c ^ 0xFFFFFFFFu; }
        Chunk("IHDR", ihdr); Chunk("IDAT", z.ToArray()); Chunk("IEND", []);
        return o.ToArray();
    }

    /// <summary>Legt eine Ausgabe für die Fremdprüfung ab – nur wenn TRENDO_T0820B_FREMD einen Belegordner nennt.</summary>
    internal static void Beleg(string name, byte[] daten)
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0820B_FREMD") is { Length: > 0 } dir) File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(dir).FullName, name), daten);
    }

    internal static byte[] Inhalt(byte[] pdf)
    {
        using var doc = PdfReader.Open(new MemoryStream(pdf), PdfDocumentOpenMode.Modify);
        var ms = new MemoryStream();
        foreach (var p in doc.Pages.Cast<PdfSharp.Pdf.PdfPage>())
            foreach (var c in p.Contents.Elements.Select(e => e is PdfSharp.Pdf.Advanced.PdfReference r ? r.Value : e).OfType<PdfSharp.Pdf.PdfDictionary>())
                if (c.Stream?.UnfilteredValue is { } b) ms.Write(b);
        return ms.ToArray();
    }
}

public class T0820b_Verkaufsseite
{
    [Fact(DisplayName = "T-0820b Verkaufsseite: Beispiel ohne Fehler, HTML eigenständig (lang, title, ein h1, main, Impressum/Datenschutz, kein Skript), Ordner mit style.css")]
    public void Html_und_ordner()
    {
        var d = Verkaufsseite.Beispiel();
        Assert.DoesNotContain(Verkaufsseite.Pruefen(d), b => b.Stufe == "Fehler");
        Assert.True(Verkaufsseite.Bereit(d));
        var html = Verkaufsseite.Html(d);
        Assert.Contains("<html lang=\"de\">", html); Assert.Contains("<title>Fahrradwerkstatt Muster", html);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "<h1"));
        Assert.Contains("<main>", html); Assert.Contains("id=\"impressum\"", html); Assert.Contains("id=\"datenschutz\"", html);
        Assert.Contains("<details><summary>Was kostet die Abholung?</summary>", html);
        Assert.Contains("59 €", html); Assert.DoesNotContain("<script", html); Assert.DoesNotContain("http://", html.Replace("http://www.w3.org", ""));
        Assert.Contains("@media (min-width:768px)", html); Assert.Contains("--haupt:#1E3A5F", html);
        Assert.Contains("<meta name=\"description\" content=\"", html); // Kurzbeschreibung für Suchmaschinen (VS-07)
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0820b-" + Guid.NewGuid().ToString("N")[..8], "Seite mit Ümlaut");
        try
        {
            var files = Verkaufsseite.SchreibeOrdner(d, dir);
            Assert.Equal(2, files.Count); Assert.Contains("href=\"style.css\"", File.ReadAllText(files[0])); Assert.Contains(".knopf{", File.ReadAllText(files[1]));
        }
        finally { Directory.Delete(Path.GetDirectoryName(dir)!, true); }
    }

    [Fact(DisplayName = "T-0820b Verkaufsseite: Pflichtangaben, Kontrast und Links werden geprüft; gefährliche Links und HTML im Text werden entschärft")]
    public void Pruefung_und_sicherheit()
    {
        var d = Verkaufsseite.Neu();
        var f = Verkaufsseite.Pruefen(d);
        Assert.Contains(f, b => b.Stufe == "Fehler" && b.Text.Contains("Impressum") && b.Text.Contains("Anbieter"));
        Assert.Contains(f, b => b.Stufe == "Fehler" && b.Text.Contains("Datenschutzerklärung"));
        Assert.False(Verkaufsseite.Bereit(d));
        var k = Verkaufsseite.NeuerBlock("kopf") with { Titel = "<script>alert(1)</script>", Link = "javascript:alert(1)" };
        Verkaufsseite.Speichern(d, [k]);
        Assert.Contains(Verkaufsseite.Pruefen(d), b => b.Block == k.Id && b.Text.Contains("kein gültiges Ziel"));
        var html = Verkaufsseite.Html(d);
        Assert.DoesNotContain("<script>", html); Assert.Contains("&lt;script&gt;", html); Assert.DoesNotContain("javascript:", html);
        Verkaufsseite.SetzeFarbe(d, "schrift", "#BBBBBB");
        Assert.Contains(Verkaufsseite.Pruefen(d), b => b.Stufe == "Fehler" && b.Text.Contains("Kontrast"));
        Assert.Throws<ArgumentException>(() => Verkaufsseite.SetzeFarbe(d, "schrift", "rot"));
        Assert.Equal("https://example.org/", GestaltenKit.SafeLink("https://example.org"));
        Assert.Null(GestaltenKit.SafeLink("data:text/html,x")); Assert.Null(GestaltenKit.SafeLink("file:///C:/x"));
        var v = JsonNode.Parse(Verkaufsseite.Beispiel().ToJsonString())!.AsObject(); var n = JsonNode.Parse(v.ToJsonString())!.AsObject();
        Verkaufsseite.SetzePflicht(n, "anbieter", "Jemand anderes");
        Assert.NotNull(Verkaufsseite.KiCheck(v, n));
    }

    [Fact(DisplayName = "T-0820b Verkaufsseite: Farben aus dem Logo – aus Bildpunkten und aus einem Vektor-Logo von „Logos & Marken“")]
    public void Farben_aus_logo()
    {
        var px = Enumerable.Repeat(((byte)30, (byte)58, (byte)95, (byte)255), 500).Concat(Enumerable.Repeat(((byte)255, (byte)255, (byte)255, (byte)255), 2000))
            .Concat(Enumerable.Repeat(((byte)212, (byte)160, (byte)23, (byte)255), 200));
        var (haupt, akzent) = GestaltenKit.FarbenAusBildpunkten(px)!.Value;
        Assert.Equal("#1E3A5F", haupt); Assert.Equal("#D4A017", akzent);
        var logo = VectorKit.FromLogo(new LogoKit.Spec("Café Morgenrot", "", "#7A2E1F", "#E0A458", "schild", LogoKit.Fonts[0]));
        var aus = GestaltenKit.FarbenAusVektor(logo);
        Assert.NotNull(aus);
        Assert.Contains(aus!.Value.Haupt, new[] { "#7A2E1F", "#E0A458" });
        Assert.Null(GestaltenKit.FarbenAusBildpunkten(Enumerable.Repeat(((byte)0, (byte)0, (byte)0, (byte)255), 10)));
    }

    [Fact(DisplayName = "T-0820b Verkaufsseite ECHT: axe-core prüft die exportierte Seite – keine schweren Befunde (braucht axe-core im Werkzeugordner)")]
    public void Axe_echt()
    {
        if (EchtWerkzeuge.Node() is not { } node || EchtWerkzeuge.AxeDir() is not { } axe) { Ueberspringen.Weil("axe-core oder Node.js fehlt auf diesem PC (Werkzeugordner TrendoWerkzeuge\\axe)."); return; }
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0820b-axe-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            Verkaufsseite.SchreibeOrdner(Verkaufsseite.Beispiel(), dir);
            File.WriteAllText(Path.Combine(dir, "eine-datei.html"), Verkaufsseite.Html(Verkaufsseite.Beispiel()));
            var (r, msg) = AxeCheck.Run(node, axe, dir);
            Assert.True(r is not null, msg);
            Assert.Equal(2, r!.Files);
            Assert.DoesNotContain(r.Findings, f => f.Level == "Fehler");
            if (Environment.GetEnvironmentVariable("TRENDO_T0820B_FREMD") is { Length: > 0 } beleg)
                File.WriteAllText(Path.Combine(Directory.CreateDirectory(beleg).FullName, "axe-verkaufsseite.txt"), msg + "\n" + string.Join("\n", r.Findings.Select(f => f.Level + ": " + f.Text)) + "\n");
        }
        finally { Directory.Delete(dir, true); }
    }
}

public class T0820b_Newsletter
{
    [Fact(DisplayName = "T-0820b Newsletter: E-Mail-HTML mit Tabellen, 600 px, Inline-Stilen, Vorschauzeile, Pflicht-Fußzeile mit Abmeldelink; Textfassung")]
    public void Html_und_text()
    {
        var d = Newsletter.Beispiel();
        Assert.True(Newsletter.Bereit(d), string.Join(" | ", Newsletter.Pruefen(d).Select(b => b.Text)));
        var html = Newsletter.Html(d, _ => null);
        Assert.Contains("role=\"presentation\"", html); Assert.Contains("width=\"600\"", html); Assert.Contains("max-width:600px", html);
        Assert.Contains("Was es jetzt frisch gibt", html); Assert.Contains("href=\"https://example.org/newsletter/abmelden\"", html);
        Assert.Contains("Newsletter abbestellen", html); Assert.Contains("prefers-color-scheme:dark", html); Assert.True(Newsletter.OhneSkript(html));
        Assert.DoesNotContain("<div class", html.Replace("<div style", ""));
        Assert.Matches("<p style=\"[^\"]*color:#1F2937", html); // Inline-Stile
        var text = Newsletter.Textfassung(d);
        Assert.Contains("NEUES AUS DEM HOFLADEN", text); Assert.Contains("Zum Wochenangebot: https://example.org/angebot", text);
        Assert.Contains("Newsletter abbestellen: https://example.org/newsletter/abmelden", text); Assert.Contains("Musterweg 5", text);
        d["textEigen"] = true; d["textfassung"] = "Eigener Text.";
        Assert.StartsWith("Eigener Text.", Newsletter.Textfassung(d)); Assert.Contains("abbestellen", Newsletter.Textfassung(d)); // Fuß bleibt Pflicht
    }

    [Fact(DisplayName = "T-0820b Newsletter: ohne Abmeldelink, Absender oder Impressum nicht bereit; Bild ohne Alternativtext ist ein Fehler; KI darf Pflichtfelder nicht ändern")]
    public void Pflicht()
    {
        var d = Newsletter.Neu();
        var f = Newsletter.Pruefen(d);
        foreach (var w in new[] { "Abmeldelink", "Absender: Name", "Absender: gültige", "Impressum", "Betreff" }) Assert.Contains(f, b => b.Stufe == "Fehler" && b.Text.Contains(w));
        Assert.Contains(Newsletter.Pruefen(Newsletter.Beispiel(), 150 * 1024), b => b.Text.Contains("Gmail kürzt")); // NL-07: Größe über 102 KB
        Assert.DoesNotContain(Newsletter.Pruefen(Newsletter.Beispiel(), 20 * 1024), b => b.Text.Contains("Gmail kürzt"));
        d = Newsletter.Beispiel(); d["abmeldung"] = "javascript:alert(1)";
        Assert.False(Newsletter.Bereit(d)); Assert.Contains("Abmeldelink fehlt", Newsletter.Html(d, _ => null));
        d = Newsletter.Beispiel();
        var bl = Newsletter.Bloecke(d); bl.Add(Newsletter.NeuerBlock("bild") with { Bild = "data:image/png;base64," + Convert.ToBase64String(T0820b_Druck.Png(20, 10)) });
        Newsletter.Speichern(d, bl);
        Assert.Contains(Newsletter.Pruefen(d), b => b.Stufe == "Fehler" && b.Text.Contains("Alternativtext"));
        var v = Newsletter.Beispiel(); var n = JsonNode.Parse(v.ToJsonString())!.AsObject(); n["abmeldung"] = "";
        Assert.NotNull(Newsletter.KiCheck(v, n));
    }

    [Fact(DisplayName = "T-0820b Newsletter: .eml mit multipart/alternative, Bild per Content-ID, List-Unsubscribe – gelesen vom eigenen MIME-Leser; .html mit Bild-Ordner")]
    public void Eml_und_dateien()
    {
        var d = Newsletter.Beispiel();
        var bl = Newsletter.Bloecke(d); var bild = Newsletter.NeuerBlock("bild") with { Bild = "data:image/png;base64," + Convert.ToBase64String(T0820b_Druck.Png(40, 20)), Alt = "Kisten mit Gemüse" };
        bl.Insert(1, bild); Newsletter.Speichern(d, bl);
        var eml = Newsletter.Eml(d, new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.FromHours(1)));
        T0820b_Druck.Beleg("newsletter.eml", System.Text.Encoding.UTF8.GetBytes(eml)); // Fremdprüfung (Python email) mit TRENDO_T0820B_FREMD
        Assert.Contains("Content-Type: multipart/alternative", eml); Assert.Contains("multipart/related", eml);
        Assert.Contains($"Content-ID: <{Newsletter.ContentId(bild)}>", eml); Assert.Contains("List-Unsubscribe: <https://example.org/newsletter/abmelden>", eml);
        Assert.Contains("X-Unsent: 1", eml); Assert.Contains("Date: Sun, 06 Dec 2026 10:00:00 +0100", eml);
        var p = MailMime.Parse(eml);
        Assert.Equal("Neu im Hofladen: Wintergemüse und Adventsmarkt", p.Subject);
        Assert.Contains("post@example.org", p.From); Assert.Contains("Frisch vom Feld", p.Body);
        Assert.Contains("cid:" + Newsletter.ContentId(bild), p.Html);
        Assert.Contains(p.Attachments, a => a.Inline && a.ContentId == Newsletter.ContentId(bild) && a.Data.Length > 50);
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0820b-nl-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            Directory.CreateDirectory(dir);
            var files = Newsletter.SchreibeHtml(d, Path.Combine(dir, "Dezember Ausgabe.html"));
            Assert.Equal(2, files.Count); Assert.True(File.Exists(files[1]));
            Assert.Equal(Newsletter.Ziele(d, Path.Combine(dir, "Dezember Ausgabe.html")), files);
            Assert.Contains("src=\"Dezember%20Ausgabe-bilder/" + Newsletter.BildDatei(bild) + "\"", File.ReadAllText(files[0]));
        }
        finally { Directory.Delete(dir, true); }
    }
}
