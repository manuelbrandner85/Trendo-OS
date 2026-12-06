using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Business.Produktfoto;
using Trendo.Core.Business.Social;
using Trendo.Core.Business.Termine;
using Trendo.Core.PromptAction;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0820c „Social Media planen“: Grenzen je Kanal, Status-Folge, CSV- und ICS-Austausch, Zuschnitt, KI-Entwurf ohne stilles Kürzen.</summary>
public class T0820c_Social
{
    static readonly DateTime Jetzt = new(2027, 3, 1, 8, 0, 0); // Montag

    static SocialDaten Leer() => SocialPlan.Lesen(SocialPlan.Neu(DateOnly.FromDateTime(Jetzt)));

    [Fact(DisplayName = "T-0820c STUDIO-SOCIAL-01 Social: Zeichen zählen wie der Kanal (Link 23 bei X, Emoji und Umlaut je eins)")]
    public void Zeichen_wie_Kanal()
    {
        var x = SocialPlan.KanalOf("x")!; var ig = SocialPlan.KanalOf("instagram")!;
        Assert.Equal(6 + 23, SocialPlan.Zeichen("Hallo https://example.org/ein/sehr/langer/pfad?mit=vielen&werten=1", x)); // „Hallo “ = 6 inkl. Leerzeichen
        Assert.Equal(4, SocialPlan.Zeichen("Grüß", ig));
        Assert.Equal(3, SocialPlan.Zeichen("a\U0001F600b", ig));
    }

    [Fact(DisplayName = "T-0820c STUDIO-SOCIAL-01 Social: Prüfung meldet zu langen Text, zu viele Hashtags und zu langen Pinterest-Titel")]
    public void Grenzen()
    {
        var b = new Beitrag { Titel = new string('T', 101), Text = new string('a', 281), Kanaele = ["x", "pinterest"] };
        var f = SocialPlan.Pruefen(b);
        Assert.Contains(f, x => x.Fehler && x.Text.StartsWith("X: 281 von höchstens 280"));
        Assert.Contains(f, x => x.Fehler && x.Text.Contains("Titel hat 101 Zeichen"));
        // T-0820k (K3): Instagram erlaubt seit Dezember 2025 höchstens 5 Hashtags (vorher 30) – 6 sind ein Fehler, 31 erst recht
        var tags = new Beitrag { Text = string.Join(" ", Enumerable.Range(1, 6).Select(i => "#t" + i)), Kanaele = ["instagram"] };
        Assert.Contains(SocialPlan.Pruefen(tags), x => x.Fehler && x.Text.Contains("6 Hashtags, erlaubt sind 5"));
        var viele = new Beitrag { Text = string.Join(" ", Enumerable.Range(1, 31).Select(i => "#t" + i)), Kanaele = ["instagram"] };
        Assert.Contains(SocialPlan.Pruefen(viele), x => x.Fehler && x.Text.Contains("31 Hashtags, erlaubt sind 5"));
        Assert.DoesNotContain(SocialPlan.Pruefen(new Beitrag { Text = "kurz", Kanaele = ["x"] }), x => x.Fehler);
        // Bildformat: 3:1-Bild passt nicht zu Instagram (höchstens 1,91:1), ist aber nur ein Hinweis
        Assert.Contains(SocialPlan.Pruefen(new Beitrag { Text = "a", Kanaele = ["instagram"] }, (3000, 1000)), x => !x.Fehler && x.Text.Contains("passt nicht"));
    }

    [Fact(DisplayName = "T-0820c STUDIO-SOCIAL-01 Social: Idee → Entwurf → geplant → erledigt, „geplant“ nur mit Termin und Text")]
    public void Status_folge()
    {
        var s = Leer(); var b = SocialPlan.Neuer(s, "Herbstkarte");
        Assert.Equal("entwurf", SocialPlan.Weiter(s, b.Id, Jetzt));
        var e = Assert.Throws<InvalidOperationException>(() => SocialPlan.Weiter(s, b.Id, Jetzt));
        Assert.Contains("ohne Termin", e.Message); Assert.Contains("keinen Text", e.Message);
        b.Text = "Die neue Karte ist da."; SocialPlan.AufTag(s, b.Id, new DateOnly(2027, 3, 2));
        Assert.Equal("geplant", SocialPlan.Weiter(s, b.Id, Jetzt));
        Assert.Equal("erledigt", SocialPlan.Weiter(s, b.Id, Jetzt.AddDays(1)));
        Assert.Equal("2027-03-02T08:00", b.ErledigtAm);
        Assert.Throws<InvalidOperationException>(() => SocialPlan.Weiter(s, b.Id, Jetzt));
        Assert.Throws<ArgumentException>(() => SocialPlan.StatusSetzen(s, b.Id, "veroeffentlicht", Jetzt));
    }

    [Fact(DisplayName = "T-0820c STUDIO-SOCIAL-01 Social: CSV hin und zurück (Semikolon, Zeilenumbruch, Anführungszeichen, Umlaute)")]
    public void Csv_rundreise()
    {
        var s = Leer();
        var b = SocialPlan.Neuer(s, "Größe; \"Test\"", new DateOnly(2027, 3, 3));
        b.Text = "Zeile 1; mit Semikolon\nZeile 2 mit \"Zitat\" #kaffee"; b.Kanaele = ["instagram", "linkedin"]; b.Notiz = "für Jörg";
        SocialPlan.Neuer(s, "Nur Idee");
        var csv = SocialPlan.CsvExport(s);
        Assert.StartsWith("Datum;Uhrzeit;Kanäle;Status;Titel;Text;Bild;Notiz\r\n", csv);
        var t = Leer(); var (neu, skip) = SocialPlan.CsvImport(t, "\uFEFF" + csv);
        Assert.Equal(2, neu); Assert.Empty(skip);
        var c = t.Beitraege.Single(x => x.Titel == b.Titel);
        Assert.Equal(b.Text, c.Text); Assert.Equal(b.Kanaele, c.Kanaele); Assert.Equal(b.Zeit, c.Zeit); Assert.Equal("entwurf", c.Status); Assert.Equal("für Jörg", c.Notiz);
        Assert.Equal("idee", t.Beitraege.Single(x => x.Titel == "Nur Idee").Status);
    }

    [Fact(DisplayName = "T-0820c STUDIO-SOCIAL-01 Social: CSV-Zeile mit unbekanntem Kanal wird mit Grund übersprungen, Datei ohne Kopf abgelehnt")]
    public void Csv_fehler()
    {
        var s = Leer();
        var (neu, skip) = SocialPlan.CsvImport(s, "Titel;Kanäle\nA;instagram\nB;myspace\n");
        Assert.Equal(1, neu); Assert.Contains("Zeile 3: unbekannter Kanal „myspace“", skip.Single());
        Assert.Throws<InvalidDataException>(() => SocialPlan.CsvImport(s, "x;y\n1;2\n"));
    }

    [Fact(DisplayName = "T-0820c STUDIO-SOCIAL-01 Social: ICS enthält nur geplante Beiträge mit Erinnerung und liest sich zurück")]
    public void Ics()
    {
        var s = Leer();
        var a = SocialPlan.Neuer(s, "Geplant", new DateOnly(2027, 3, 4)); a.Text = "Text, mit Komma"; a.Erinnerung = 45; SocialPlan.StatusSetzen(s, a.Id, "geplant", Jetzt);
        SocialPlan.Neuer(s, "Entwurf", new DateOnly(2027, 3, 5));
        var ics = SocialPlan.IcsExport(s);
        Assert.Contains("TRIGGER:-PT45M", ics);
        var ev = Trendo.Core.Sys.Ics.Import(ics).Single();
        Assert.Equal(new DateTime(2027, 3, 4, 9, 0, 0), ev.Start); Assert.Equal(45, ev.RemindMin);
        Assert.Contains("Trendo veröffentlicht nichts", ev.Notes); Assert.Contains("Text, mit Komma", ev.Notes);
        Assert.Equal(2, Trendo.Core.Sys.Ics.Import(SocialPlan.IcsExport(s, auchEntwuerfe: true)).Count);
    }

    [Fact(DisplayName = "T-0820c STUDIO-SOCIAL-01 Social: KI-Entwurf über der Grenze wird abgelehnt, nicht gekürzt; gültiger Entwurf bekommt Hashtags")]
    public void Ki_entwurf()
    {
        var s = Leer();
        var e = Assert.Throws<InvalidOperationException>(() => SocialPlan.KiEntwurf(s, "Lang", new string('x', 300), "x", "", ""));
        Assert.Contains("hält die Grenzen nicht ein", e.Message); Assert.Empty(s.Beitraege);
        Assert.Throws<InvalidOperationException>(() => SocialPlan.KiEntwurf(s, "A", "Text", "myspace", "", ""));
        var b = SocialPlan.KiEntwurf(s, "Herbst", "Neue Karte.", "Instagram, linkedin", "#herbst kaffee", "2027-03-04 10:30");
        Assert.Equal(["instagram", "linkedin"], b.Kanaele); Assert.Equal("ki", b.Herkunft); Assert.Equal("2027-03-04T10:30", b.Zeit);
        Assert.EndsWith("#herbst #kaffee", b.Text);
    }

    [Fact(DisplayName = "T-0820c STUDIO-SOCIAL-01 Social: Zuschnitt in der Mitte auf das Kanalformat")]
    public void Zuschnitt()
    {
        Assert.Equal((0, 0, 1000, 1000), SocialPlan.Zuschnitt(1000, 1000, SocialPlan.FormatOf("ig-quadrat")!));
        Assert.Equal((500, 0, 2000, 2000), SocialPlan.Zuschnitt(3000, 2000, SocialPlan.FormatOf("ig-quadrat")!));
        var (x, y, w, h) = SocialPlan.Zuschnitt(1080, 1080, SocialPlan.FormatOf("li-quer")!);
        Assert.Equal(1080, w); Assert.InRange(h, 564, 566); Assert.Equal((1080 - h) / 2, y); Assert.Equal(0, x);
    }

    [Fact(DisplayName = "T-0820c STUDIO-SOCIAL-01 Social: Dokument speichern und laden behält alle Felder")]
    public void Speichern_laden()
    {
        var d = SocialPlan.Beispiel(new DateOnly(2027, 3, 1));
        var s = SocialPlan.Lesen(d); SocialPlan.GruppeSetzen(s, "Neu", "#eins, zwei;#drei");
        var target = new JsonObject(); SocialPlan.Schreiben(target, s);
        var back = SocialPlan.Lesen(JsonNode.Parse(target.ToJsonString())!.AsObject());
        Assert.Equal(3, back.Beitraege.Count); Assert.Equal(["#eins", "#zwei", "#drei"], back.Hashtags.Single(g => g.Name == "Neu").Tags);
        Assert.Equal("ig-hoch", back.Beitraege.Single(b => b.Id == "b1").Format);
    }

    [Fact(DisplayName = "T-0820c STUDIO-SOCIAL-01 Auftrag außerhalb des Studios: Zeilen → geprüfter Redaktionsplan (CSV) im Projekt, ohne Veröffentlichung")]
    public void Adapter()
    {
        var all = PromptActions.CreateDefault();
        var ad = all.Single(a => a.StudioId == "STUDIO-SOCIAL-01");
        Assert.False(ad.CanPerformSideEffect); Assert.Equal(SideEffectClass.None, ad.Effect);
        Assert.NotEmpty(ad.Missing(new Dictionary<string, string>()));
        Assert.Equal(CapabilityLevel.Partial, CapabilityCatalog.Level("STUDIO-SOCIAL-01", all));
        Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["beitraege"] = "| | |" }));
        T0820cAdapterLauf.Run("STUDIO-SOCIAL-01", "20.03.2027 | 09:30 | instagram, linkedin | Neue Karte | Unsere neue Frühlingskarte ist da. #frühling\n21.03.2027 | 12:00 | x | Mittag | Heute Suppe.",
            "redaktionsplan.csv", csv =>
            {
                var s = new SocialDaten(); var (n, skip) = SocialPlan.CsvImport(s, csv);
                Assert.Equal(2, n); Assert.Empty(skip);
                var b = s.Beitraege.Single(x => x.Titel == "Neue Karte");
                Assert.Equal(["instagram", "linkedin"], b.Kanaele); Assert.Equal("2027-03-20T09:30", b.Zeit); Assert.Contains("#frühling", b.Text);
            });
    }
}

/// <summary>T-0820c „Produktfotos für Shops“: Freistellen ohne KI, Zusammensetzen auf Shop-Vorgabe, Prüfung, Bildtext.</summary>
public class T0820c_Produktfoto
{
    /// <summary>Hellgraues Foto 300 × 200 mit rotem Motiv 100 × 60 bei (120, 80).</summary>
    static Rgba Foto()
    {
        var img = Rgba.Fill(300, 200, 238, 238, 236);
        for (var y = 80; y < 140; y++) for (var x = 120; x < 220; x++) { var o = (y * 300 + x) * 4; img.Px[o] = 200; img.Px[o + 1] = 30; img.Px[o + 2] = 40; }
        return img;
    }

    [Fact(DisplayName = "T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Freistellen vom Rand findet das Motiv")]
    public void Maske_aus_rand()
    {
        var m = Produktfoto.MaskeAusRand(Foto(), 40);
        var r = Produktfoto.Rahmen(m, 300, 200)!.Value;
        Assert.InRange(r.X, 119, 121); Assert.InRange(r.Y, 79, 81); Assert.InRange(r.W, 99, 102); Assert.InRange(r.H, 59, 62);
        Assert.Equal(0, m[0]); Assert.Equal(255, m[110 * 300 + 170]);
        Assert.Null(Produktfoto.Rahmen(Produktfoto.MaskeAusRand(Rgba.Fill(50, 50, 10, 10, 10), 10), 50, 50));
    }

    [Fact(DisplayName = "T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Amazon-Hauptbild 2000 × 2000, Rand reinweiß, Motiv füllt 85 %, Prüfung ohne Fehler")]
    public void Zusammensetzen_amazon()
    {
        var foto = Foto(); var e = new FotoEinstellung { Vorgabe = "amazon", Hintergrund = "#336699", Schatten = "boden" };
        var outp = Produktfoto.Zusammensetzen(foto, Produktfoto.MaskeAusRand(foto, 40), e);
        Assert.Equal(2000, outp.W); Assert.Equal(2000, outp.H);
        Assert.Equal((255, 255, 255, 255), outp.At(0, 0)); // Weiß-Pflicht schlägt eigene Farbe
        var v = Produktfoto.Wirksam(e);
        var bef = Produktfoto.Pruefen(outp, v, 900_000);
        Assert.DoesNotContain(bef, b => b.Fehler);
        Assert.Contains(bef, b => b.Text.StartsWith("Motiv füllt 8"));
        var mitte = outp.At(1000, 1000); Assert.True(mitte.R > 150 && mitte.G < 80, $"Mitte ist {mitte}");
    }

    [Fact(DisplayName = "T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Prüfung meldet grauen Rand, falsche Größe und zu große Datei")]
    public void Pruefen_meldet()
    {
        var v = Produktfoto.VorgabeOf("amazon");
        var grau = Rgba.Fill(2000, 2000, 240, 240, 240);
        var b = Produktfoto.Pruefen(grau, v, 11_000_000);
        Assert.Contains(b, x => x.Fehler && x.Text.Contains("nicht reinweiß"));
        Assert.Contains(b, x => x.Fehler && x.Text.StartsWith("Datei"));
        Assert.Contains(Produktfoto.Pruefen(Rgba.Fill(800, 800, 255, 255, 255), v), x => x.Fehler && x.Text.Contains("mindestens 1000"));
        // Etsy: Größe über 1 MB ist nur Empfehlung → Hinweis, kein Fehler
        Assert.Contains(Produktfoto.Pruefen(Rgba.Fill(2000, 2000, 255, 255, 255), Produktfoto.VorgabeOf("etsy"), 2_000_000), x => !x.Fehler && x.Text.StartsWith("Datei"));
    }

    [Fact(DisplayName = "T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: eigene Vorgabe mit transparentem Hintergrund, JPG bekommt Weiß")]
    public void Eigen_transparent()
    {
        var e = new FotoEinstellung { Vorgabe = "eigen", Hintergrund = "transparent", EigenBreite = 800, EigenHoehe = 600, EigenFormat = "png", Schatten = "kein", Fuellung = 60 };
        var v = Produktfoto.Wirksam(e);
        Assert.Equal((800, 600, "png", 0.6), (v.Breite, v.Hoehe, v.Format, v.Fuellung));
        Assert.Equal(0, Produktfoto.HintergrundFarbe(e, v).A);
        e.EigenFormat = "jpg"; Assert.Equal(255, Produktfoto.HintergrundFarbe(e, Produktfoto.Wirksam(e)).A);
        var foto = Foto(); e.EigenFormat = "png";
        var outp = Produktfoto.Zusammensetzen(foto, Produktfoto.MaskeAusRand(foto, 40), e);
        Assert.Equal(0, outp.At(0, 0).A); Assert.Equal(255, outp.At(400, 300).A);
    }

    [Fact(DisplayName = "T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: KI-Maske mit falscher Größe wird abgelehnt, Rauschen wird 0")]
    public void Ki_maske()
    {
        Assert.Throws<InvalidDataException>(() => Produktfoto.MaskeAusGrau(new byte[10], 4, 4));
        var m = Produktfoto.MaskeAusGrau([0, 5, 8, 255], 2, 2);
        Assert.Equal(new byte[] { 0, 0, 8, 255 }, m);
        Assert.Throws<InvalidOperationException>(() => Produktfoto.Zusammensetzen(Foto(), new byte[300 * 200], new FotoEinstellung()));
    }

    [Fact(DisplayName = "T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Bildtext und Dateiname (Umlaute ausgeschrieben, „Foto von“ fällt weg, zu lang abgelehnt)")]
    public void Bildtext()
    {
        Assert.Equal("rote-tasse-gross-oekologisch", Produktfoto.Dateiname("Rote Tasse  groß – ökologisch!"));
        Assert.Equal("cafe-creme", Produktfoto.Dateiname("Café Crème"));
        var s = new FotoDaten(); Assert.Throws<InvalidOperationException>(() => Produktfoto.BildtextSetzen(s, "Eine rote Tasse", ""));
        Produktfoto.Hinzufuegen(s, [Path.Combine(Path.GetTempPath(), "Ä Tasse.jpg")]);
        var p = Produktfoto.BildtextSetzen(s, "Foto von  einer roten Keramiktasse auf weißem Grund", "");
        Assert.Equal("einer roten Keramiktasse auf weißem Grund", p.AltText);
        Assert.Equal("einer-roten-keramiktasse-auf-weissem-grund", p.DateiName);
        Assert.Equal("einer-roten-keramiktasse-auf-weissem-grund-etsy.jpg", Produktfoto.AusgabeName(p, Produktfoto.VorgabeOf("etsy")));
        Assert.Throws<InvalidOperationException>(() => Produktfoto.BildtextSetzen(s, new string('a', 251), ""));
        Assert.Throws<InvalidOperationException>(() => Produktfoto.BildtextSetzen(s, "kurz", ""));
    }

    [Fact(DisplayName = "T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Modelldatei mit falscher Prüfsumme wird nicht übernommen")]
    public async Task Modell_pruefsumme()
    {
        var dir = Directory.CreateTempSubdirectory("trendo-t0820c-modell-").FullName;
        try
        {
            var m = Freisteller.Of("ki-schnell")!;
            var (ok, msg) = await Freisteller.LadenAsync(_ => Task.FromResult<Stream>(new MemoryStream(new byte[1000])), dir, m);
            Assert.False(ok); Assert.False(string.IsNullOrWhiteSpace(msg));
            Assert.False(File.Exists(Path.Combine(dir, m.Datei)));
            Assert.Equal((320, 240, 812), Freisteller.Parse("Lade Modell …\n{\"breite\":320,\"hoehe\":240,\"ms\":812}\n"));
            Assert.Throws<FormatException>(() => Freisteller.Parse("Fehler"));
        }
        finally { try { Directory.Delete(dir, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    }

    [Fact(DisplayName = "T-0820c STUDIO-PRODUCTPHOTO-01 Produktfoto: Dokument speichern und laden")]
    public void Speichern_laden()
    {
        var s = Produktfoto.Lesen(Produktfoto.Neu()); s.Einstellung.Vorgabe = "etsy"; s.Einstellung.Methode = "ki-genau";
        Assert.Equal(2, Produktfoto.Hinzufuegen(s, ["C:/a/Tasse Ü.jpg", "C:/a/b.png", "C:/a/b.png"]));
        Assert.Throws<InvalidDataException>(() => Produktfoto.Hinzufuegen(s, ["C:/a/notiz.txt"]));
        var d = new JsonObject(); Produktfoto.Schreiben(d, s);
        var back = Produktfoto.Lesen(JsonNode.Parse(d.ToJsonString())!.AsObject());
        Assert.Equal(("etsy", "ki-genau", 2), (back.Einstellung.Vorgabe, back.Einstellung.Methode, back.Bilder.Count));
    }

    [Fact(DisplayName = "T-0820c STUDIO-PRODUCTPHOTO-01 Auftrag außerhalb des Studios: Shop-Vorgaben mit Stand und Quelle als Datei im Projekt")]
    public void Adapter()
    {
        var all = PromptActions.CreateDefault();
        var ad = all.Single(a => a.StudioId == "STUDIO-PRODUCTPHOTO-01");
        Assert.False(ad.CanPerformSideEffect); Assert.Equal(SideEffectClass.None, ad.Effect);
        Assert.NotEmpty(ad.Missing(new Dictionary<string, string>()));
        Assert.Equal(CapabilityLevel.Partial, CapabilityCatalog.Level("STUDIO-PRODUCTPHOTO-01", all));
        Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["shop"] = "myshop" }));
        T0820cAdapterLauf.Run("STUDIO-PRODUCTPHOTO-01", "shop: etsy", "vorgaben-etsy.md", md =>
        {
            Assert.Contains("# Bildvorgaben: Etsy", md); Assert.Contains("Stand " + Produktfoto.Stand, md);
            Assert.Contains("Mindestens 2000 px", md); Assert.Contains("Etsy-Hilfe", md);
        });
    }
}

/// <summary>T-0820c „Terminbuchung“: freie Zeiten mit Puffer, Ausnahmen, eigenem Kalender, Buchen, ICS, Buchungsseite, Testserver nur auf Loopback.</summary>
public class T0820c_Termine
{
    static readonly DateTime Jetzt = new(2027, 3, 1, 8, 0, 0); // Montag; Vorlauf 12 h → erst ab Dienstag
    static readonly DateOnly Di = new(2027, 3, 2);

    static BuchungsDaten Daten()
    {
        var s = Terminbuchung.Lesen(Terminbuchung.Neu(DateOnly.FromDateTime(Jetzt)));
        s.Anbieter = "Praxis Muster"; s.Email = "termine@example.org";
        return s;
    }

    static List<DateTime> Starts(BuchungsDaten s, DateOnly tag, IEnumerable<(DateTime, DateTime, string)>? kal = null) =>
        [.. Terminbuchung.FreieZeiten(s, "t1", tag, tag, Jetzt, kal).Select(x => x.Start)];

    [Fact(DisplayName = "T-0820c STUDIO-BOOKING-01 Termine: freie Zeiten im Wochenplan, Vorlauf und Raster")]
    public void Freie_zeiten()
    {
        var s = Daten();
        Assert.Empty(Starts(s, DateOnly.FromDateTime(Jetzt))); // Montag: Vorlauf 12 Stunden
        var di = Starts(s, Di);
        Assert.Equal(14, di.Count); Assert.Equal(new DateTime(2027, 3, 2, 9, 0, 0), di[0]); Assert.Equal(new DateTime(2027, 3, 2, 16, 30, 0), di[^1]);
        Assert.DoesNotContain(new DateTime(2027, 3, 2, 12, 0, 0), di);
        Assert.Empty(Starts(s, new DateOnly(2027, 3, 6))); // Samstag geschlossen
    }

    [Fact(DisplayName = "T-0820c STUDIO-BOOKING-01 Termine: Puffer nach einer Buchung sperrt die Zeit davor und danach")]
    public void Puffer()
    {
        var s = Daten();
        Terminbuchung.Buchen(s, "t1", new DateTime(2027, 3, 2, 10, 0, 0), "Erika Muster", "erika@example.org", "", "", Jetzt);
        var di = Starts(s, Di);
        Assert.Equal(11, di.Count);
        foreach (var h in new[] { (9, 30), (10, 0), (10, 30) }) Assert.DoesNotContain(new DateTime(2027, 3, 2, h.Item1, h.Item2, 0), di);
        Assert.Contains(new DateTime(2027, 3, 2, 9, 0, 0), di); Assert.Contains(new DateTime(2027, 3, 2, 11, 0, 0), di);
        var e = Assert.Throws<InvalidOperationException>(() => Terminbuchung.Buchen(s, "t1", new DateTime(2027, 3, 2, 10, 30, 0), "Max Muster", "", "", "", Jetzt));
        Assert.Contains("nicht frei", e.Message); Assert.Contains("Nächste freie Zeit: 02.03.2027 09:00", e.Message);
        // Abgesagt gibt die Zeit wieder frei
        Terminbuchung.Absagen(s, s.Buchungen[0].Id); Assert.Equal(14, Starts(s, Di).Count);
    }

    [Fact(DisplayName = "T-0820c STUDIO-BOOKING-01 Termine: Ausnahmen (geschlossen oder eigene Zeiten) und Tagesgrenze")]
    public void Ausnahmen()
    {
        var s = Daten();
        s.Ausnahmen.Add(new Ausnahme { Datum = "2027-03-02", Grund = "Urlaub" });
        s.Ausnahmen.Add(new Ausnahme { Datum = "2027-03-03", Zeiten = "10:00-11:00" });
        Assert.Empty(Starts(s, Di));
        Assert.Equal([new DateTime(2027, 3, 3, 10, 0, 0), new DateTime(2027, 3, 3, 10, 30, 0)], Starts(s, new DateOnly(2027, 3, 3)));
        s.Typen[0].MaxProTag = 1;
        Terminbuchung.Buchen(s, "t1", new DateTime(2027, 3, 4, 9, 0, 0), "A. Muster", "", "", "", Jetzt);
        Assert.Empty(Starts(s, new DateOnly(2027, 3, 4)));
        Assert.Throws<FormatException>(() => Terminbuchung.Fenster("12:00-09:00"));
        Assert.Throws<FormatException>(() => Terminbuchung.Fenster("9-12, 11-13"));
        Assert.Equal("09:00-12:00, 13:30-17:00", Terminbuchung.FensterText(Terminbuchung.Fenster("13:30 bis 17, 9–12")));
    }

    [Fact(DisplayName = "T-0820c STUDIO-BOOKING-01 Termine: eigener Kalender belegt Zeiten, Bestätigen prüft erneut")]
    public void Kalender_abgleich()
    {
        var s = Daten();
        var kal = new List<(DateTime, DateTime, string)> { (new DateTime(2027, 3, 2, 13, 0, 0), new DateTime(2027, 3, 2, 14, 0, 0), "Zahnarzt") };
        var di = Starts(s, Di, kal);
        Assert.Equal(12, di.Count); Assert.DoesNotContain(new DateTime(2027, 3, 2, 13, 30, 0), di); Assert.Contains(new DateTime(2027, 3, 2, 14, 0, 0), di);
        var b = Terminbuchung.Buchen(s, "t1", new DateTime(2027, 3, 2, 15, 0, 0), "Max Muster", "max@example.org", "", "", Jetzt);
        var spaeter = new List<(DateTime, DateTime, string)> { (new DateTime(2027, 3, 2, 15, 0, 0), new DateTime(2027, 3, 2, 15, 30, 0), "Telefonat") };
        Assert.Throws<InvalidOperationException>(() => Terminbuchung.Bestaetigen(s, b.Id, Jetzt, spaeter));
        Terminbuchung.Bestaetigen(s, b.Id, Jetzt, kal); Assert.Equal("bestaetigt", b.Status);
        Assert.Throws<InvalidOperationException>(() => Terminbuchung.Buchen(s, "t1", new DateTime(2027, 3, 2, 9, 0, 0), "X", "keine-mail", "", "", Jetzt));
    }

    [Fact(DisplayName = "T-0820c STUDIO-BOOKING-01 Termine: ICS-Export liest sich zurück, Anfrage der Buchungsseite wird Buchung, fremder Termin wird belegt")]
    public void Ics_ein_aus()
    {
        var s = Daten();
        var b = Terminbuchung.Buchen(s, "t1", new DateTime(2027, 3, 2, 9, 0, 0), "Jörg Muster", "joerg@example.org", "0123", "Bitte, mit Komma", Jetzt);
        var ev = Trendo.Core.Sys.Ics.Import(Terminbuchung.IcsExport(s)).Single();
        Assert.Equal(new DateTime(2027, 3, 2, 9, 0, 0), ev.Start); Assert.Equal(new DateTime(2027, 3, 2, 9, 30, 0), ev.End);
        Assert.Contains("Notiz: Bitte, mit Komma", ev.Notes); Assert.Equal("trendo-buchung-" + b.Id, ev.Uid);
        // Eigener Export wieder eingelesen: nichts doppelt
        var r0 = Terminbuchung.IcsImport(s, Terminbuchung.IcsExport(s)); Assert.Equal((0, 0), (r0.Anfragen, r0.Belegt));
        // So schreibt die Buchungsseite eine Anfrage (Text wie im Skript der Seite)
        var anfrage = "BEGIN:VCALENDAR\r\nVERSION:2.0\r\nPRODID:-//Terminanfrage//DE\r\nMETHOD:REQUEST\r\nBEGIN:VEVENT\r\nUID:anfrage-1-2\r\nDTSTAMP:20270301T070000Z\r\n" +
            "DTSTART:20270302T110000\r\nDTEND:20270302T113000\r\nSUMMARY:Terminanfrage: Beratung (30 Minuten) – Erika Muster\r\n" +
            "DESCRIPTION:Name: Erika Muster\\nE-Mail: erika@example.org\\nTelefon: \\nTyp: t1\\nNotiz: Rückruf\\, bitte\r\nEND:VEVENT\r\n" +
            "BEGIN:VEVENT\r\nUID:x1\r\nDTSTART:20270302T140000\r\nDTEND:20270302T150000\r\nSUMMARY:Teamrunde\r\nEND:VEVENT\r\nEND:VCALENDAR\r\n";
        var (a, f, hint) = Terminbuchung.IcsImport(s, anfrage);
        Assert.Equal((1, 1), (a, f)); Assert.Empty(hint);
        var neu = s.Buchungen.Single(x => x.Herkunft == "ics");
        Assert.Equal(("Erika Muster", "erika@example.org", "Rückruf, bitte", "angefragt", "2027-03-02T11:00"), (neu.Name, neu.Email, neu.Notiz, neu.Status, neu.Start));
        Assert.DoesNotContain(new DateTime(2027, 3, 2, 14, 0, 0), Starts(s, Di));
        Assert.Equal(1, Terminbuchung.IcsImport(s, anfrage).Hinweise.Count); // doppelt → Hinweis, keine zweite Buchung
        Assert.Throws<InvalidDataException>(() => Terminbuchung.IcsImport(s, "kein Kalender"));
    }

    [Fact(DisplayName = "T-0820c STUDIO-BOOKING-01 Termine: Buchungsseite ist eigenständig, Daten lesbar, Namen sicher maskiert")]
    public void Buchungsseite()
    {
        var s = Daten(); s.Anbieter = "Praxis <Muster> </script><script>alert(1)</script>";
        Terminbuchung.TypAnlegen(s, "Behandlung", 60, 10, 15, "Musterstraße 1", "Ausführlich");
        var html = BuchungsSeite.Html(s, Jetzt, 14);
        Assert.StartsWith("<!DOCTYPE html>", html);
        Assert.DoesNotContain("<script>alert(1)", html);
        Assert.DoesNotMatch(@"(src|href)\s*=\s*""https?:", html); // keine fremden Dateien, kein Tracking
        var d = BuchungsSeite.DatenAus(html);
        Assert.Equal(s.Anbieter, d["anbieter"]!.GetValue<string>());
        var typen = d["typen"]!.AsArray(); Assert.Equal(2, typen.Count);
        Assert.Equal(Terminbuchung.FreieZeiten(s, "t1", DateOnly.FromDateTime(Jetzt), DateOnly.FromDateTime(Jetzt).AddDays(14), Jetzt).Count, typen[0]!["zeiten"]!.AsArray().Count);
        Assert.Equal("2027-03-02T09:00", typen[0]!["zeiten"]![0]!.GetValue<string>());
        Assert.Contains("id=\"mail\"", html);
        s.Email = ""; Assert.DoesNotContain("id=\"mail\"", BuchungsSeite.Html(s, Jetzt));
        s.Typen.ForEach(t => t.Aktiv = false); Assert.Empty(BuchungsSeite.DatenAus(BuchungsSeite.Html(s, Jetzt))["typen"]!.AsArray());
    }

    [Fact(DisplayName = "T-0820c STUDIO-BOOKING-01 Termine: Termintyp anlegen prüft Eingaben, Dokument speichern und laden")]
    public void Typ_und_speichern()
    {
        var s = Daten();
        Assert.Throws<InvalidOperationException>(() => Terminbuchung.TypAnlegen(s, "", 30, 0, 0, "", ""));
        Assert.Throws<InvalidOperationException>(() => Terminbuchung.TypAnlegen(s, "Kurz", 2, 0, 0, "", ""));
        Assert.Throws<InvalidOperationException>(() => Terminbuchung.TypAnlegen(s, "Beratung (30 Minuten)", 30, 0, 0, "", ""));
        var t = Terminbuchung.TypAnlegen(s, "Fußpflege", 45, 5, 10, "Raum 2", ""); Assert.Equal(30, t.Raster);
        var d = new JsonObject(); Terminbuchung.Schreiben(d, s);
        var back = Terminbuchung.Lesen(JsonNode.Parse(d.ToJsonString())!.AsObject());
        Assert.Equal(("Praxis Muster", 2, 45, 5), (back.Anbieter, back.Typen.Count, back.Typen[1].Dauer, back.Typen[1].PufferVor));
    }

    [Fact(DisplayName = "T-0820c STUDIO-BOOKING-01 Auftrag außerhalb des Studios: Termin, Dauer und Zeiten → Buchungsseite (HTML) im Projekt, ohne Veröffentlichung")]
    public void Adapter()
    {
        var all = PromptActions.CreateDefault();
        var ad = all.Single(a => a.StudioId == "STUDIO-BOOKING-01");
        Assert.False(ad.CanPerformSideEffect); Assert.Equal(SideEffectClass.None, ad.Effect);
        Assert.Equal(3, ad.Missing(new Dictionary<string, string>()).Count);
        Assert.Equal(CapabilityLevel.Partial, CapabilityCatalog.Level("STUDIO-BOOKING-01", all));
        Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["dauer"] = "2", ["zeiten"] = "Mo-Fr 12-9" }));
        Assert.Equal(["09:00-12:00", "09:00-12:00", "09:00-12:00", "09:00-12:00", "09:00-12:00", "10:00-13:00", ""], TerminSeiteAdapter.Woche("Mo-Fr 9-12; Sa 10:00-13:00"));
        T0820cAdapterLauf.Run("STUDIO-BOOKING-01", "termin: Erstgespräch\ndauer: 45\nzeiten: Mo-So 08:00-20:00\nanbieter: Praxis Muster\nemail: termine@example.org", "buchungsseite.html", html =>
        {
            var d = BuchungsSeite.DatenAus(html);
            Assert.Equal("Praxis Muster", d["anbieter"]!.GetValue<string>());
            var t = d["typen"]!.AsArray().Single()!;
            Assert.Equal(("Erstgespräch", 45), (t["name"]!.GetValue<string>(), t["dauer"]!.GetValue<int>()));
            Assert.NotEmpty(t["zeiten"]!.AsArray());
        });
    }
}

static class T0820cAdapterLauf
{
    /// <summary>Wie T0788: echter Lauf über StudioWorkflow in einem frischen Kern, Artefakt muss geprüft (Verified) im Projekt liegen.</summary>
    public static void Run(string studio, string prompt, string artefakt, Action<string> check)
    {
        var all = PromptActions.CreateDefault();
        var root = Directory.CreateTempSubdirectory("trendo-t0820c-").FullName;
        try
        {
            var core = new TrendoCore(Path.Combine(root, "daten"), new InMemorySecretStore(), offline: true);
            var project = core.Projects.Create("probe", "Probe").Id;
            var wf = new StudioWorkflow(core, all);
            var ctx = new StudioExecutionContext(project, Principal.LocalOwner, CancellationToken.None, ResourceBudget.Default);
            var req = new StudioPromptRequest("t0820c-1", project, studio, prompt, [], "de", null, PrivacyMode.Local, new Provenance("test", null, null));
            var done = wf.Los(project, wf.Start(req, ctx).RunId, ctx);
            Assert.True(done.Status == RunStatus.Verified, done.Status + ": " + string.Join(" | ", done.Errors.Concat(done.Warnings).Concat(done.QaResults.Select(q => q.Detail))));
            var file = core.Projects.ResolveInProject(project, done.Artifacts.Single(a => a.RelativePath.EndsWith(artefakt, StringComparison.Ordinal)).RelativePath);
            check(File.ReadAllText(file, Encoding.UTF8));
        }
        finally { try { Directory.Delete(root, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    }
}
