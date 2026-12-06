using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Business.Gestalten;
using Trendo.Core.Business.Produktfoto;
using Trendo.Core.Business.Social;
using Trendo.Core.Business.Termine;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0820k: Korrekturrunde der Business-Etappe – je Befund ein Test, der auf dem Stand 9aa5b574d rot war
/// (Rot-Protokolle unter reports/T-0820k/logs/). Beispielnamen und -adressen sind erfunden.</summary>
public class T0820k_Korrektur
{
    static string Tmp()
    {
        var d = Path.Combine(Path.GetTempPath(), "trendo-t0820k-kern", "Größe Ü " + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(d); return d;
    }

    static List<string> KopfZeilen(string eml) => [.. eml[..eml.IndexOf("\r\n\r\n", StringComparison.Ordinal)].Split("\r\n")];

    // ---------------------------------------------------------------- W1: Mail-Köpfe, Block-Kennungen, Absender

    [Fact(DisplayName = "T-0820k W1 Newsletter: CR/LF im Betreff und Absendernamen schleust keine Kopfzeile ein (kein „Bcc:“)")]
    public void W1_newsletter_kopf_einzeilig()
    {
        var d = Newsletter.Beispiel();
        d["betreff"] = "Angebot\r\nBcc: fremd@example.org";
        d["absenderName"] = "Hofladen\nReply-To: fremd@example.org";
        var eml = Newsletter.Eml(d, new DateTimeOffset(2027, 3, 1, 9, 0, 0, TimeSpan.FromHours(1)));
        var kopf = KopfZeilen(eml);
        Assert.DoesNotContain(kopf, z => z.StartsWith("Bcc:", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(kopf, z => z.StartsWith("Reply-To:", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(kopf, z => z.StartsWith("Subject: Angebot Bcc: fremd@example.org", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "T-0820k W1 Newsletter: Absender-E-Mail mit Zeilenumbruch wird abgewiesen, Empfänger auch")]
    public void W1_newsletter_absender_geprueft()
    {
        var d = Newsletter.Beispiel();
        d["absenderEmail"] = "post@example.org\r\nBcc: fremd@example.org";
        Assert.Throws<InvalidOperationException>(() => Newsletter.Eml(d, DateTimeOffset.Now));
        var ok = Newsletter.Beispiel();
        Assert.Throws<ArgumentException>(() => Newsletter.Eml(ok, DateTimeOffset.Now, "kunde@example.org\r\nBcc: fremd@example.org"));
    }

    [Fact(DisplayName = "T-0820k W1 Newsletter: Block-Kennungen nur ^[A-Za-z0-9_-]{1,40}$ – fremde Kennung wird gemeldet, nicht ausgegeben und nicht gespeichert")]
    public void W1_block_ids()
    {
        var d = Newsletter.Beispiel();
        var bl = (JsonArray)d["bloecke"]!;
        var fremd = bl[0]!.DeepClone().AsObject(); fremd["id"] = "x\"><img src=x onerror=alert(1)>"; bl.Add(fremd);
        Assert.Contains(Newsletter.Pruefen(d), b => b.Stufe == "Fehler" && b.Text.Contains("ungültiger Kennung"));
        Assert.DoesNotContain(Newsletter.Bloecke(d), b => b.Id.Contains('"'));
        Assert.DoesNotContain("onerror", Newsletter.Html(d, _ => null));
        Assert.False(Newsletter.GueltigeId(new string('a', 41)));
        Assert.True(Newsletter.GueltigeId("blk_01-A"));
        Assert.ThrowsAny<Exception>(() => Newsletter.Speichern(d, [Newsletter.NeuerBlock("text") with { Id = "a b" }]));
    }

    [Fact(DisplayName = "T-0820k W1 E-Mail-Entwurf (.eml): CR/LF in Empfänger, Kopie und Betreff schleust keine Kopfzeile ein")]
    public void W1_mail_toeml()
    {
        var eml = MailCenter.ToEml(new MailDraft("kunde@example.org\r\nBcc: fremd@example.org", "Rechnung\r\nX-Evil: 1", "Hallo", Cc: "chef@example.org\nBcc: b@example.org"),
            new DateTimeOffset(2027, 3, 1, 9, 0, 0, TimeSpan.FromHours(1)));
        var kopf = KopfZeilen(eml);
        Assert.DoesNotContain(kopf, z => z.StartsWith("Bcc:", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(kopf, z => z.StartsWith("X-Evil:", StringComparison.OrdinalIgnoreCase));
    }

    // ---------------------------------------------------------------- W2 + K10: Ausgabe nur fertig, Abmelden mit einem Klick, kodierte Wörter

    [Fact(DisplayName = "T-0820k W2 Newsletter: ohne Abmeldelink entsteht weder HTML noch ein sendefertiger X-Unsent-Entwurf")]
    public void W2_ausgabe_nur_fertig()
    {
        var dir = Tmp();
        var d = Newsletter.Beispiel(); d["abmeldung"] = "";
        var e1 = Assert.Throws<InvalidOperationException>(() => Newsletter.Eml(d, DateTimeOffset.Now));
        Assert.Contains("Abmeldelink", e1.Message);
        var html = Path.Combine(dir, "nl.html");
        Assert.Throws<InvalidOperationException>(() => Newsletter.SchreibeHtml(d, html));
        Assert.False(File.Exists(html));
        // fertig: geht
        Assert.Contains("X-Unsent: 1", Newsletter.Eml(Newsletter.Beispiel(), DateTimeOffset.Now));
    }

    [Fact(DisplayName = "T-0820k K10 Newsletter: List-Unsubscribe-Post (RFC 8058) bei https; kodierte Wörter (RFC 2047) höchstens 75 Zeichen")]
    public void K10_one_click_und_woerter()
    {
        var d = Newsletter.Beispiel();
        d["betreff"] = "Größte Überraschung im Hofladen: Äpfel, Öl, Süßkartoffeln und frische Grünkohl-Rezepte für die ganze Familie";
        var kopf = KopfZeilen(Newsletter.Eml(d, DateTimeOffset.Now));
        Assert.Contains("List-Unsubscribe-Post: List-Unsubscribe=One-Click", kopf);
        var woerter = string.Join("\n", kopf).Split([' ', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries).Where(w => w.StartsWith("=?", StringComparison.Ordinal)).ToList();
        Assert.True(woerter.Count >= 2, string.Join("\n", kopf));
        Assert.All(woerter, w => Assert.True(w.Length <= 75, w));
        Assert.All(kopf, z => Assert.True(z.Length <= 998, z));
        // mailto-Abmeldung: kein One-Click-Kopf (RFC 8058 verlangt https)
        var m = Newsletter.Beispiel(); m["abmeldung"] = "mailto:abmelden@example.org";
        Assert.DoesNotContain(KopfZeilen(Newsletter.Eml(m, DateTimeOffset.Now)), z => z.StartsWith("List-Unsubscribe-Post", StringComparison.Ordinal));
    }

    // ---------------------------------------------------------------- W3: sichere Pfade

    [Fact(DisplayName = "T-0820k W3 Pfade: Netzwerk-, Geräte-, ..-Pfade, Datenströme, Gerätenamen und fremde Endungen werden abgewiesen; lange Pfade und Umlaute bleiben erlaubt")]
    public void W3_sicherer_pfad()
    {
        foreach (var p in new[] { @"\\server\freigabe\bild.png", "//server/freigabe/bild.png", @"\\?\C:\bild.png", @"\\.\C:\bild.png", @"C:\a\..\bild.png", @"bild.png",
                                   @"C:\bild.exe", @"C:\bild.lnk", @"C:\start.bat", @"C:\bild.png:versteckt", @"C:\CON.png", @"C:\b*.png", "" })
            Assert.NotNull(SichererPfad.Grund(p, SichererPfad.BildEndungen, out _));
        var dir = Tmp();
        var lang = Path.Combine(dir, string.Join('\\', Enumerable.Range(0, 12).Select(i => "Ordner mit Ümlauten " + i)), "Produkt Größe ß.png");
        Assert.True(lang.Length > 260);
        Assert.Null(SichererPfad.Grund(lang, SichererPfad.BildEndungen, out var voll));
        Assert.Equal(Path.GetFullPath(lang), voll);
        Assert.NotNull(SichererPfad.LokalerOrdner(dir));
        var alt = SichererPfad.IstNetzlaufwerk;
        try
        {
            SichererPfad.IstNetzlaufwerk = _ => true; // auf dem Prüf-PC gibt es kein verbundenes Netzlaufwerk
            Assert.Contains("Netzlaufwerk", SichererPfad.Grund(Path.Combine(dir, "a.png"), SichererPfad.BildEndungen, out _));
            Assert.Null(SichererPfad.LokalerOrdner(dir));
        }
        finally { SichererPfad.IstNetzlaufwerk = alt; }
    }

    [Fact(DisplayName = "T-0820k W3 Social-CSV und Produktfotos: Bildpfad aus fremder Quelle nur als lokales Bild")]
    public void W3_social_und_produktfotos()
    {
        var s = SocialPlan.Lesen(SocialPlan.Neu(new DateOnly(2027, 3, 1)));
        var (neu, skip) = SocialPlan.CsvImport(s, "Titel;Text;Bild\nA;Hallo;\\\\server\\f\\a.png\nB;Hallo;C:\\Bilder\\start.exe\nC;Hallo;C:\\Bilder\\Größe.png\n");
        Assert.Equal(1, neu);
        Assert.Equal(2, skip.Count);
        Assert.Contains(skip, x => x.Contains("Netzwerk"));
        Assert.Contains(skip, x => x.Contains("kein Bild"));
        Assert.Equal(@"C:\Bilder\Größe.png", s.Beitraege.Single(b => b.Titel == "C").Bild);
        var f = Produktfoto.Lesen(Produktfoto.Neu());
        Assert.Throws<InvalidDataException>(() => Produktfoto.Hinzufuegen(f, [@"\\server\f\foto.jpg"]));
        Assert.Throws<InvalidDataException>(() => Produktfoto.Hinzufuegen(f, [@"C:\a\..\foto.jpg"]));
        Assert.Empty(f.Bilder);
    }

    // ---------------------------------------------------------------- W4: Reise über Mitternacht ohne Übernachtung

    [Fact(DisplayName = "T-0820k W4 Spesen: 10.03. 20:00 bis 11.03. 06:00 ohne Übernachtung = einmal 14 € (§ 9 Abs. 4a S. 3 Nr. 3 Hs. 2 EStG)")]
    public void W4_mitternacht_ohne_uebernachtung()
    {
        var b = new SpesenBuch();
        var r = new SpesenReise { Id = "r1", Beginn = "2027-03-10T20:00", Ende = "2027-03-11T06:00", MitUebernachtung = false };
        var tage = Spesen.Verpflegung(r, b.Saetze);
        Assert.Equal(14m, tage.Sum(t => t.Pauschale - t.Kuerzung));
        // mit Übernachtung bleibt es bei An- und Abreisetag (je 14 €)
        r.MitUebernachtung = true;
        Assert.Equal(28m, Spesen.Verpflegung(r, b.Saetze).Sum(t => t.Pauschale - t.Kuerzung));
        // ohne Übernachtung unter 8 Stunden: nichts
        var kurz = new SpesenReise { Id = "r2", Beginn = "2027-03-10T22:00", Ende = "2027-03-11T05:00", MitUebernachtung = false };
        Assert.Equal(0m, Spesen.Verpflegung(kurz, b.Saetze).Sum(t => t.Pauschale - t.Kuerzung));
        // mehrtägig ohne Übernachtung geht nicht
        Assert.Throws<ArgumentException>(() => Spesen.Verpflegung(new SpesenReise { Id = "r3", Beginn = "2027-03-10T08:00", Ende = "2027-03-12T18:00", MitUebernachtung = false }, b.Saetze));
    }

    // ---------------------------------------------------------------- W5: DATEV-Stapel der Spesen

    [Fact(DisplayName = "T-0820k W5 Spesen-DATEV: Firmenkonto gegen Bank, privat Ausgelegtes und Pauschalen gegen das Verrechnungskonto (SKR 03/04), ungültige Reise gemeldet")]
    public void W5_datev_geldkonto()
    {
        var b = new SpesenBuch
        {
            Belege =
            [
                new SpesenBeleg { Id = "b1", Datum = "2027-03-02", Haendler = "Firma bezahlt", Brutto = 119m, Zahlart = "Firmenkonto", Kategorie = "Büromaterial" },
                new SpesenBeleg { Id = "b2", Datum = "2027-03-03", Haendler = "Privat bezahlt", Brutto = 23.80m, Zahlart = "privat ausgelegt", Kategorie = "Porto" },
            ],
            Reisen =
            [
                new SpesenReise { Id = "r1", Zweck = "Messe", Beginn = "2027-03-10T07:00", Ende = "2027-03-10T19:00", Km = 100 },
                new SpesenReise { Id = "r2", Zweck = "Kaputt", Beginn = "kein Datum", Ende = "2027-03-10T19:00" },
            ],
        };
        var k03 = new DatevKonten { Berater = "1001", Mandant = "1", Bank = "1200", Kontenrahmen = "SKR 03" };
        var (z, fehler) = Spesen.DatevZeilen(b, k03);
        Assert.Equal("1200", z.Single(x => x.Buchung.Text.Contains("Firma bezahlt")).Geldkonto);
        Assert.Equal("1755", z.Single(x => x.Buchung.Text.Contains("Privat bezahlt")).Geldkonto);
        Assert.All(z.Where(x => x.Buchung.Text.Contains("pauschale")), x => Assert.Equal("1755", x.Geldkonto));
        Assert.Equal(2, z.Count(x => x.Buchung.Text.Contains("pauschale")));
        Assert.Contains(fehler, f => f.Contains("Kaputt"));
        var k04 = new DatevKonten { Berater = "1001", Mandant = "1", Bank = "1800", Kontenrahmen = "SKR 04" };
        Assert.Equal("3790", Spesen.DatevZeilen(b, k04).Zeilen.Single(x => x.Buchung.Text.Contains("Privat bezahlt")).Geldkonto);
        b.Auslage = "privateinlage";
        Assert.Equal("1890", Spesen.DatevZeilen(b, k03).Zeilen.Single(x => x.Buchung.Text.Contains("Privat bezahlt")).Geldkonto);
        Assert.Equal("2180", Spesen.DatevZeilen(b, k04).Zeilen.Single(x => x.Buchung.Text.Contains("Privat bezahlt")).Geldkonto);
        // Stapel: die Bank-Zeile hat 1200 als Konto, die private nicht
        var stapel = Datev.Stapel(z, 2027, k03, new DateTime(2027, 3, 31, 12, 0, 0));
        var zeilen = stapel.Split("\r\n");
        Assert.Contains(zeilen, l => l.Contains("Firma bezahlt") && l.Contains(";1200;"));
        Assert.Contains(zeilen, l => l.Contains("Privat bezahlt") && l.Contains(";1755;"));
    }

    [Fact(DisplayName = "T-0820k W5 DATEV: Berater- oder Mandantennummer 0 oder leer wird vor dem Export abgelehnt")]
    public void W5_berater_mandant()
    {
        Assert.NotNull(Datev.KopfFehler(new DatevKonten { Berater = "0", Mandant = "1" }));
        Assert.NotNull(Datev.KopfFehler(new DatevKonten { Berater = "1001", Mandant = "0" }));
        Assert.NotNull(Datev.KopfFehler(new DatevKonten { Berater = "", Mandant = "" }));
        Assert.NotNull(Datev.KopfFehler(new DatevKonten { Berater = "10000000", Mandant = "1" }));
        Assert.Null(Datev.KopfFehler(new DatevKonten { Berater = "1001", Mandant = "99999" }));
    }

    // ---------------------------------------------------------------- W6: ICS mit Zeitzone, Falten, METHOD, UID

    static readonly CalEvent Termin = new("buchung;1,a\\b", new DateTime(2027, 3, 30, 10, 0, 0), new DateTime(2027, 3, 30, 11, 0, 0),
        "Beratung für Erika Muster – Größenänderung, Überprüfung und Abstimmung der Unterlagen mit Ä Ö Ü ß", "Praxis Muster", "Zeile 1\rZeile 2");

    [Fact(DisplayName = "T-0820k W6 ICS: deutsche Zeit mit TZID und VTIMEZONE, METHOD:PUBLISH, Zeilen höchstens 75 Oktette (UTF-8-sicher), einzelnes CR weg, UID maskiert")]
    public void W6_export_berlin()
    {
        var ics = Ics.Export([Termin], null, Ics.Berlin);
        Assert.Contains("METHOD:PUBLISH\r\n", ics);
        Assert.DoesNotContain("METHOD:REQUEST", ics);
        Assert.Contains("BEGIN:VTIMEZONE\r\nTZID:Europe/Berlin", ics);
        Assert.Contains("DTSTART;TZID=Europe/Berlin:20270330T100000\r\n", ics);
        Assert.Contains("DTEND;TZID=Europe/Berlin:20270330T110000\r\n", ics);
        foreach (var l in ics.Split("\r\n")) Assert.True(Encoding.UTF8.GetByteCount(l) <= 75, l);
        Assert.DoesNotContain("\uFFFD", Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(ics)));
        var entfaltet = ics.Replace("\r\n ", "");
        Assert.Contains("UID:buchung\\;1\\,a\\\\b\r\n", entfaltet);
        Assert.DoesNotContain("Zeile 1\rZeile", entfaltet);
        var zurueck = Assert.Single(Ics.Import(ics, Ics.Berlin));
        Assert.Equal(Termin.Uid, zurueck.Uid);
        Assert.Equal(Termin.Title, zurueck.Title);
        Assert.Equal(new DateTime(2027, 3, 30, 10, 0, 0), zurueck.Start);
    }

    [Fact(DisplayName = "T-0820k W6 ICS: andere Zeitzone schreibt UTC mit „Z“; Import rechnet „Z“ und fremde TZID in deutsche Zeit um")]
    public void W6_utc_und_import()
    {
        var utc = Ics.Export([Termin], null, TimeZoneInfo.Utc);
        Assert.Contains("DTSTART:20270330T100000Z\r\n", utc);
        var z = "BEGIN:VCALENDAR\r\nVERSION:2.0\r\nBEGIN:VEVENT\r\nUID:z1\r\nDTSTART:20270330T080000Z\r\nDTEND:20270330T090000Z\r\nSUMMARY:Z\r\nEND:VEVENT\r\n"
              + "BEGIN:VEVENT\r\nUID:ny\r\nDTSTART;TZID=America/New_York:20270115T090000\r\nDTEND;TZID=America/New_York:20270115T100000\r\nSUMMARY:NY\r\nEND:VEVENT\r\nEND:VCALENDAR\r\n";
        var ev = Ics.Import(z, Ics.Berlin);
        Assert.Equal(new DateTime(2027, 3, 30, 10, 0, 0), ev.Single(e => e.Uid == "z1").Start); // Sommerzeit: UTC+2
        Assert.Equal(new DateTime(2027, 1, 15, 15, 0, 0), ev.Single(e => e.Uid == "ny").Start); // New York UTC−5, Berlin UTC+1
    }

    [Fact(DisplayName = "T-0820k W6 Terminbuchung: Zeiten in der Sommerzeit-Lücke, doppelte Oktober-Zeiten und Termine über die Umstellung gibt es nicht")]
    public void W6_zeitumstellung()
    {
        Assert.False(Terminbuchung.GibtEs(new DateTime(2027, 3, 28, 2, 0, 0), new DateTime(2027, 3, 28, 2, 30, 0)));   // Lücke
        Assert.False(Terminbuchung.GibtEs(new DateTime(2027, 3, 28, 1, 30, 0), new DateTime(2027, 3, 28, 3, 30, 0)));  // über die Umstellung
        Assert.False(Terminbuchung.GibtEs(new DateTime(2027, 10, 31, 2, 15, 0), new DateTime(2027, 10, 31, 2, 45, 0))); // doppelt
        Assert.True(Terminbuchung.GibtEs(new DateTime(2027, 3, 28, 9, 0, 0), new DateTime(2027, 3, 28, 10, 0, 0)));
    }

    [Fact(DisplayName = "T-0820k W6 ICS: Trendos eigene Datei mit TZID=Europe/Berlin bleibt beim eigenen Leser – Wiederholung bleibt Reihe, UID unverändert; fremde Dateien mit TZID gehen weiter an ical.net")]
    public void W6_eigene_datei_routing()
    {
        var reihe = new CalEvent("sport", new DateTime(2027, 1, 12, 18, 0, 0), new DateTime(2027, 1, 12, 19, 0, 0), "Sport", Repeat: Repeat.Woechentlich);
        var ics = Ics.Export([reihe], null, Ics.Berlin);
        Assert.Contains(";TZID=Europe/Berlin:", ics);
        Assert.False(IcsForeign.NeedsFullParser(ics));
        var zurueck = Assert.Single(Ics.Import(ics, Ics.Berlin));
        Assert.Equal(("sport", Repeat.Woechentlich, reihe.Start), (zurueck.Uid, zurueck.Repeat, zurueck.Start));
        // Fremde Dateien (anderer PRODID oder andere Zone) und Trendo-Dateien mit fremden Regeln bleiben beim vollständigen Leser
        Assert.True(IcsForeign.NeedsFullParser(ics.Replace("PRODID:-//Kalender//DE", "PRODID:-//Google Inc//Google Calendar 70.9054//EN")));
        Assert.True(IcsForeign.NeedsFullParser(ics.Replace("TZID=Europe/Berlin:", "TZID=America/New_York:")));
        Assert.True(IcsForeign.NeedsFullParser(ics.Replace("RRULE:FREQ=WEEKLY", "RRULE:FREQ=WEEKLY;COUNT=3")));
    }

    // ---------------------------------------------------------------- K2, K3: Social-Grenzen

    [Fact(DisplayName = "T-0820k K2 Social: X zählt gewichtet – Emoji (auch mit ZWJ) und CJK doppelt, Links 23, Quelle und Stand im Kanal")]
    public void K2_x_gewichtet()
    {
        var x = SocialPlan.KanalOf("x")!;
        Assert.Equal(4, SocialPlan.Zeichen("a\U0001F600b", x));
        Assert.Equal(4, SocialPlan.Zeichen("日本", x));
        Assert.Equal(2, SocialPlan.Zeichen("\U0001F468\u200D\U0001F469\u200D\U0001F467\u200D\U0001F466", x)); // Familie: eine Folge = 2
        Assert.Equal(16, SocialPlan.Zeichen("Hello, world! \U0001F44B", x)); // Beispiel aus docs.x.com
        Assert.Equal(4, SocialPlan.Zeichen("cafe\u0301", x)); // NFC: „café“ = 4
        Assert.Equal(6 + 23, SocialPlan.Zeichen("Hallo https://example.org/ein/langer/pfad", x));
        Assert.Equal(1, SocialPlan.Zeichen("\u00A9", x)); // © ohne Emoji-Variante ist Text
        var b = new Beitrag { Text = new string('日', 141), Kanaele = ["x"] };
        Assert.Contains(SocialPlan.Pruefen(b), f => f.Fehler && f.Text.StartsWith("X: 282 von höchstens 280"));
        Assert.Contains("docs.x.com", x.Quelle); Assert.Equal(SocialPlan.Stand, x.Stand);
        // andere Kanäle zählen weiter sichtbare Zeichen
        Assert.Equal(3, SocialPlan.Zeichen("a\U0001F600b", SocialPlan.KanalOf("instagram")!));
    }

    [Fact(DisplayName = "T-0820k K3 Social: Instagram höchstens 5 Hashtags (Stand Dezember 2025, Quelle genannt)")]
    public void K3_instagram_hashtags()
    {
        var ig = SocialPlan.KanalOf("instagram")!;
        Assert.Equal(5, ig.MaxHashtags);
        Assert.Contains("Mosseri", ig.Quelle); Assert.Contains("19.12.2025", ig.Quelle);
        Assert.DoesNotContain(SocialPlan.Pruefen(new Beitrag { Text = "#a #b #c #d #e", Kanaele = ["instagram"] }), f => f.Fehler);
        Assert.Contains(SocialPlan.Pruefen(new Beitrag { Text = "#a #b #c #d #e #f", Kanaele = ["instagram"] }), f => f.Fehler && f.Text.Contains("6 Hashtags, erlaubt sind 5"));
    }

    // ---------------------------------------------------------------- K5: unpassende Daten nicht still leeren

    [Fact(DisplayName = "T-0820k K5 BizJson: unpassende Daten melden (mit Feld) statt still leer; fehlender Datensatz bleibt leer")]
    public void K5_bizjson_meldet()
    {
        var kaputt = new JsonObject { ["belege"] = new JsonArray(new JsonObject { ["brutto"] = "zwölf Euro" }) };
        var e = Assert.Throws<BizDatenException>(() => Spesen.Lesen(kaputt));
        Assert.Contains("passen nicht", e.Message); Assert.Contains("brutto", e.Message); Assert.Contains("nichts überschrieben", e.Message);
        Assert.Throws<BizDatenException>(() => BizJson.From<SpesenBuch>(new JsonArray()));
        Assert.Empty(BizJson.From<SpesenBuch>(null).Belege);
        Assert.Empty(Spesen.Lesen(new JsonObject()).Belege);
    }

    [Fact(DisplayName = "T-0820k K5 Rechnungsbuch: unpassende Datei wird nicht überschrieben – Sicherungskopie daneben, passende .bak zurückgeholt oder klare Meldung")]
    public void K5_rechnungsbuch()
    {
        var root = Tmp(); var store = new RechnungsBuchStore(root);
        Directory.CreateDirectory(Path.GetDirectoryName(store.Datei)!);
        const string falsch = "{\"kunden\":\"keine Liste\"}";
        File.WriteAllText(store.Datei, falsch);
        var e = Assert.Throws<BizDatenException>(() => store.Laden());
        Assert.Contains("Sicherungskopie", e.Message);
        Assert.Equal(falsch, File.ReadAllText(store.Datei)); // unverändert
        var kopie = Assert.Single(Directory.GetFiles(Path.GetDirectoryName(store.Datei)!, "rechnungsbuch.unpassend-*.json"));
        Assert.Equal(falsch, File.ReadAllText(kopie));
        // mit passender Sicherung: zurückgeholt, Hinweis gesetzt
        File.WriteAllText(store.Datei + ".bak", new RechnungsBuch().ToJson().ToJsonString());
        Thread.Sleep(1100); // neuer Zeitstempel für die zweite Sicherungskopie
        var b = store.Laden();
        Assert.NotNull(b); Assert.Contains("zurückgeholt", store.Wiederhergestellt);
        Assert.Equal(2, Directory.GetFiles(Path.GetDirectoryName(store.Datei)!, "rechnungsbuch.unpassend-*.json").Length);
    }

    // ---------------------------------------------------------------- K8: Modell zur Laufzeit prüfen

    [Fact(DisplayName = "T-0820k K8 Freisteller: Modell per SHA-256 geprüft, Ergebnis je Dateistempel zwischengespeichert, Änderung fällt auf")]
    public void K8_modell_pruefung()
    {
        var dir = Tmp(); var f = Path.Combine(dir, "modell.onnx");
        var inhalt = Encoding.UTF8.GetBytes("ein kleines Testmodell " + Guid.NewGuid()); File.WriteAllBytes(f, inhalt);
        var m = new FreistellModell("test", "Test", "modell.onnx", "https://example.org/m.onnx", inhalt.Length, "", Convert.ToHexStringLower(SHA256.HashData(inhalt)), "u2net", "MIT", "Test");
        var vorher = Freisteller.Pruefungen;
        Assert.True(Freisteller.ModellGeprueft(f, m));
        Assert.True(Freisteller.ModellGeprueft(f, m));
        Assert.Equal(vorher + 1, Freisteller.Pruefungen); // zweites Mal aus dem Cache
        var anders = (byte[])inhalt.Clone(); anders[0] ^= 0xFF; File.WriteAllBytes(f, anders);
        File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddMinutes(1));
        Assert.False(Freisteller.ModellGeprueft(f, m)); // gleiche Größe, anderer Inhalt
        Assert.False(Freisteller.ModellGeprueft(Path.Combine(dir, "fehlt.onnx"), m));
    }
}
