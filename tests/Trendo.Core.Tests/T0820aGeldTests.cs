using PdfSharp.Pdf.IO;
using Trendo.Core.Business;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0820a (Etappe 0.9.138 „Business &amp; Geld“): Fachkerne Mahnwesen, Belege &amp; Spesen, Preiskalkulation – Werte von Hand nachgerechnet.</summary>
public class T0820a_Geld
{
    static DateOnly D(int y, int m, int d) => new(y, m, d);
    static string Tmp() => Directory.CreateDirectory(Path.Combine(TempDir.SystemTemp, "trendo-t0820a-kern-" + Guid.NewGuid().ToString("N")[..8])).FullName;

    // ---------------- Mahnwesen ----------------

    [Fact(DisplayName = "T-0820a Mahnwesen: Verzugszinsen B2B 30 Tage nach Fälligkeit, je Basiszins-Halbjahr ein Abschnitt (1,27 % → 1,52 %), Pauschale 40 €")]
    public void Zinsen_b2b_halbjahre()
    {
        var b = new MahnBuch();
        var f = Mahnwesen.Anlegen(b, "RE-2026-001", "Beispiel GmbH", 1000m, D(2026, 5, 15), unternehmer: true);
        var (beginn, grund) = Mahnwesen.Verzugsbeginn(f);
        Assert.Equal(D(2026, 6, 15), beginn); Assert.Contains("§ 286 Abs. 3", grund);
        var z = Mahnwesen.Zinsen(f, b.Einstellungen, D(2026, 7, 14));
        Assert.Equal(2, z.Abschnitte.Count);
        Assert.Equal((D(2026, 6, 15), D(2026, 6, 30), 16, 10.27m, 4.50m), (z.Abschnitte[0].Von, z.Abschnitte[0].Bis, z.Abschnitte[0].Tage, z.Abschnitte[0].Satz, z.Abschnitte[0].Zins)); // 1000 × 10,27 % × 16/365 = 4,5019
        Assert.Equal((D(2026, 7, 1), 14, 10.52m, 4.04m), (z.Abschnitte[1].Von, z.Abschnitte[1].Tage, z.Abschnitte[1].Satz, z.Abschnitte[1].Zins)); // 1000 × 10,52 % × 14/365 = 4,0351
        var fo = Mahnwesen.Forderung(f, b.Einstellungen, D(2026, 7, 14));
        Assert.Equal(40m, fo.Pauschale); Assert.Equal(1048.54m, fo.Gesamt);
    }

    [Fact(DisplayName = "T-0820a Mahnwesen: Verbraucher ohne Hinweis erst durch die Mahnung im Verzug, erstes Schreiben ohne Gebühr, 5 Prozentpunkte, keine Pauschale; Stufen, Fristen, Mahnsperre, Zahlung beendet den Lauf")]
    public void Verbraucher_stufen_und_zahlung()
    {
        var b = new MahnBuch();
        var f = Mahnwesen.Anlegen(b, "RE-2026-002", "Max Mustermann", 500m, D(2026, 9, 1), unternehmer: false);
        var g = Mahnwesen.Anlegen(b, "RE-2026-003", "Muster & Partner", 80m, D(2026, 9, 1), unternehmer: true); g.Gesperrt = true;
        Assert.Null(Mahnwesen.Verzugsbeginn(f).Beginn);
        Assert.Equal("nicht-faellig", Mahnwesen.Naechster(b, f, D(2026, 9, 1)).Art);
        var lauf = Mahnwesen.Mahnlauf(b, D(2026, 10, 1));
        var (fall, e1) = Assert.Single(lauf); Assert.Same(f, fall); // gesperrter Fall bleibt außen vor
        Assert.Equal(0, e1.Stufe); Assert.Equal(0m, e1.Gebuehr); Assert.Equal("2026-10-08", e1.FristBis);
        Assert.Equal(D(2026, 10, 2), Mahnwesen.Verzugsbeginn(f).Beginn);
        Assert.Equal("warten", Mahnwesen.Naechster(b, f, D(2026, 10, 8)).Art);
        Assert.Throws<InvalidOperationException>(() => Mahnwesen.Mahnen(b, f, D(2026, 10, 5)));
        var e2 = Mahnwesen.Mahnen(b, f, D(2026, 10, 9));
        Assert.Equal(1, e2.Stufe); Assert.Equal(5m, e2.Gebuehr); Assert.Equal(0m, e2.Pauschale);
        // 500 × (1,52 + 5) % × 8 Tage (02.10.–09.10.) / 365 = 0,7145 → 0,71
        Assert.Equal(0.71m, e2.Zinsen); Assert.Equal(505.71m, e2.Summe);
        var e3 = Mahnwesen.Mahnen(b, f, D(2026, 10, 20));
        Assert.Equal(2, e3.Stufe);
        Assert.Equal("ausgeschoepft", Mahnwesen.Naechster(b, f, D(2026, 11, 1)).Art);
        Mahnwesen.Zahlung(f, 200m, D(2026, 11, 2));
        Assert.Equal(300m, f.Offen); Assert.NotEqual("bezahlt", Mahnwesen.Naechster(b, f, D(2026, 11, 2)).Art);
        Mahnwesen.Zahlung(f, 300m, D(2026, 11, 3));
        Assert.Equal("bezahlt", Mahnwesen.Naechster(b, f, D(2026, 11, 3)).Art);
        Assert.Empty(Mahnwesen.Mahnlauf(b, D(2026, 12, 1)));
        Assert.Equal("gesperrt", Mahnwesen.Naechster(b, g, D(2026, 12, 1)).Art);
    }

    [Fact(DisplayName = "T-0820a Mahnwesen: B2B – Mahngebühren werden auf die 40-€-Pauschale angerechnet (§ 288 Abs. 5 Satz 3 BGB)")]
    public void Pauschale_anrechnung()
    {
        var b = new MahnBuch();
        var f = Mahnwesen.Anlegen(b, "RE-1", "Beispiel GmbH", 100m, D(2026, 8, 1), true);
        f.Verlauf.Add(new() { Stufe = 1, Datum = "2026-09-10", FristBis = "2026-09-20", Gebuehr = 15 }); f.Stufe = 1;
        Assert.Equal(25m, Mahnwesen.Forderung(f, b.Einstellungen, D(2026, 9, 10)).Pauschale);
        f.Verlauf.Add(new() { Stufe = 2, Datum = "2026-09-25", FristBis = "2026-10-05", Gebuehr = 30 });
        Assert.Equal(0m, Mahnwesen.Forderung(f, b.Einstellungen, D(2026, 9, 25)).Pauschale);
    }

    [Fact(DisplayName = "T-0820a Mahnwesen: Basiszins-Tabelle lesen (Stand wählbar), fehlender Satz meldet sich verständlich; KI-Text ohne Drohung und ohne eigene Beträge")]
    public void Basiszins_und_ki_text()
    {
        var l = Mahnwesen.BasiszinsLesen("01.07.2026 1,52\n01.01.2027 1,80 %");
        Assert.Equal(2, l.Count); Assert.Equal(1.80m, l[1].Satz);
        Assert.Throws<FormatException>(() => Mahnwesen.BasiszinsLesen("ab Juli 1,5"));
        var b = new MahnBuch(); b.Einstellungen.Basiszins = [new() { Ab = "2026-07-01", Satz = 1.52m }];
        var f = Mahnwesen.Anlegen(b, "RE-9", "Beispiel GmbH", 100m, D(2026, 3, 1), true);
        var ex = Assert.Throws<InvalidOperationException>(() => Mahnwesen.Zinsen(f, b.Einstellungen, D(2026, 8, 1)));
        Assert.Contains("Basiszins", ex.Message);
        Assert.Null(Mahnwesen.KiTextProblem("wir möchten Sie freundlich an die Rechnung {nummer} erinnern und bitten um Zahlung bis {frist}.", f));
        Assert.Contains("schufa", Mahnwesen.KiTextProblem("Zahlen Sie sofort, sonst melden wir Sie bei der Schufa und es folgt mehr.", f)!, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Betrag", Mahnwesen.KiTextProblem("Bitte zahlen Sie die offenen 1.234,56 € bis zum Ende der Woche, vielen Dank.", f)!);
    }

    [Fact(DisplayName = "T-0820a Mahnwesen: aus „Geld“ werden überfällige Rechnungen übernommen (nicht doppelt), Zahlungseingang dort beendet den Lauf; PDF und Mahnliste entstehen")]
    public void Aus_geld_und_ausgaben()
    {
        var root = Tmp();
        try
        {
            var heute = D(2026, 11, 20);
            var rb = Rechnungen.Beispiel(D(2026, 10, 1));
            var kreis = new Nummernkreis(root);
            var v = rb.Vorgaenge[0];
            Rechnungen.Festschreiben(rb, v, kreis);
            Assert.Equal("ueberfaellig", Rechnungen.Status(v, heute).Id);
            var b = new MahnBuch();
            Assert.Equal((1, 0, 0), Mahnwesen.AusGeld(b, rb, kreis.Abgelegt(), heute));
            Assert.Equal((0, 0, 0), Mahnwesen.AusGeld(b, rb, kreis.Abgelegt(), heute));
            var f = Assert.Single(b.Faelle);
            Assert.Equal(v.Nummer, f.Rechnung); Assert.Equal("geld", f.Quelle); Assert.Equal(Rechnungen.Offen(v), f.Betrag); Assert.Equal("Erika Muster Webdesign", b.Absender.Name);
            var e = Mahnwesen.Mahnen(b, f, heute);
            var pdf = Path.Combine(root, "mahnung.pdf");
            Assert.Equal(1, Mahnwesen.Pdf(b, f, e, pdf));
            using (var doc = PdfReader.Open(pdf, PdfDocumentOpenMode.Import)) Assert.Equal(1, doc.PageCount);
            var csv = Mahnwesen.ListeCsv(b, heute);
            Assert.Contains(v.Nummer, csv); Assert.Contains("Zahlungserinnerung", csv);
            Rechnungen.ZahlungZuordnen(v, Rechnungen.Offen(v), heute.AddDays(2));
            Assert.Equal((0, 1, 0), Mahnwesen.AusGeld(b, rb, [], heute.AddDays(2)));
            Assert.True(f.Erledigt); Assert.Equal("bezahlt", Mahnwesen.Naechster(b, f, heute.AddDays(3)).Art);
            // im Dokument gespeichert und geladen
            var d = new ProgramDocument("STUDIO-DUNNING-01", "Mahnbuch", Mahnwesen.Json(b));
            var file = Path.Combine(root, "mahn.tdoc"); d.Save(file);
            var back = Mahnwesen.Lesen(ProgramDocument.Load(file, "STUDIO-DUNNING-01").Data);
            Assert.Equal(f.Rechnung, back.Faelle[0].Rechnung); Assert.Single(back.Faelle[0].Verlauf); Assert.Equal(3, back.Einstellungen.Stufen.Count);
        }
        finally { Directory.Delete(root, true); }
    }

    // ---------------- Spesen ----------------

    [Fact(DisplayName = "T-0820a Spesen: Verpflegung mehrtägig (14 € An/Ab, 28 € dazwischen), Frühstück kürzt um 5,60 €; eintägig nur über 8 Stunden; km 0,30/0,20 €")]
    public void Verpflegung_und_km()
    {
        var b = new SpesenBuch();
        var r = Spesen.NeueReise(b, new DateTime(2026, 11, 2, 7, 30, 0), new DateTime(2026, 11, 4, 18, 15, 0), "Messe", "Musterstadt", 312);
        r.Mahlzeiten = ["", "F", "F"];
        var t = Spesen.Verpflegung(r, b.Saetze);
        Assert.Equal([14m, 22.40m, 8.40m], t.Select(x => x.Betrag));
        Assert.Equal(93.60m, Spesen.Fahrt(r, b.Saetze));
        r.Fahrzeug = "motor"; Assert.Equal(62.40m, Spesen.Fahrt(r, b.Saetze));
        var kurz = Spesen.NeueReise(b, new DateTime(2026, 11, 5, 8, 0, 0), new DateTime(2026, 11, 5, 15, 30, 0));
        Assert.Equal(0m, Spesen.Verpflegung(kurz, b.Saetze).Single().Betrag);
        var lang = Spesen.NeueReise(b, new DateTime(2026, 11, 6, 7, 0, 0), new DateTime(2026, 11, 6, 17, 30, 0)); lang.Mahlzeiten = ["FMA"];
        Assert.Equal(0m, Spesen.Verpflegung(lang, b.Saetze).Single().Betrag); // 14 − (5,60 + 11,20 + 11,20) → nicht unter 0
        lang.Mahlzeiten = ["M"]; Assert.Equal(2.80m, Spesen.Verpflegung(lang, b.Saetze).Single().Betrag);
        var falsch = Spesen.NeueReise(b, new DateTime(2026, 11, 7, 9, 0, 0), new DateTime(2026, 11, 7, 8, 0, 0));
        Assert.Throws<ArgumentException>(() => Spesen.Verpflegung(falsch, b.Saetze));
        Assert.Contains(Spesen.Pruefen(b), p => p.Id == falsch.Id);
    }

    [Fact(DisplayName = "T-0820a Spesen: Belegtext (Texterkennung) → Datum, Summe, Steuersatz, Händler, Kategorie; Netto/Vorsteuer; Prüfung Bewirtung und Doppelte")]
    public void Belegtext_und_pruefung()
    {
        var v = Spesen.AusText("Tankstelle Beispiel\nMusterstr. 3, 12345 Musterstadt\n05.11.2026 14:22\nSuper E10 32,15 l x 1,819\nSUMME EUR 58,47\nMwSt 19% 9,34\nNetto 49,13");
        Assert.Equal(D(2026, 11, 5), v.Datum); Assert.Equal(58.47m, v.Betrag); Assert.Equal(19m, v.Satz); Assert.Equal("Tankstelle Beispiel", v.Haendler); Assert.Equal("Fahrtkosten", v.Kategorie);
        var leer = Spesen.AusText("unlesbar");
        Assert.Null(leer.Betrag); Assert.Null(leer.Datum);
        var b = new SpesenBuch();
        var x = Spesen.NeuerBeleg(b, D(2026, 11, 5)); x.Brutto = 119m; x.Satz = 19; x.Haendler = "Gasthaus Linde"; x.Kategorie = "Bewirtung";
        Assert.Equal(100m, Spesen.Netto(x)); Assert.Equal(19m, Spesen.Vorsteuer(x));
        var y = Spesen.NeuerBeleg(b, D(2026, 11, 5)); y.Brutto = 119m; y.Haendler = "gasthaus linde"; y.Kategorie = "Bewirtung";
        var p = Spesen.Pruefen(b);
        Assert.Contains(p, q => q.Id == x.Id && q.Text.Contains("Anlass"));
        Assert.Contains(p, q => q.Id == y.Id && q.Text.Contains("schon erfasst"));
        Assert.DoesNotContain(p, q => q.Id == x.Id && q.Text.Contains("schon erfasst"));
    }

    [Fact(DisplayName = "T-0820a Spesen: Summe, CSV, DATEV-Buchungsstapel über den vorhandenen Weg, Abrechnung als PDF, Speichern und Laden")]
    public void Ausgaben_und_datev()
    {
        var root = Tmp();
        try
        {
            var b = Spesen.Lesen(Spesen.Beispiel(D(2026, 11, 20)));
            var s = Spesen.Summe(b);
            // Reise 10.11. 07:30 – 12.11. 18:15, Frühstück an Tag 2 und 3: 14 + 22,40 + 8,40 = 44,80; 312 km × 0,30 = 93,60
            Assert.Equal(44.80m, s.Verpflegung); Assert.Equal(93.60m, s.Fahrt);
            Assert.Equal(178m + 86.40m + 44.80m + 93.60m, s.Erstattung); Assert.Equal(23.80m, s.FirmaBezahlt);
            var csv = Spesen.Csv(b); Assert.Contains("Hotel am Markt", csv); Assert.Contains("312 km", csv);
            var bu = Spesen.Buchungen(b);
            Assert.Equal(5, bu.Count); Assert.All(bu, e => Assert.True(e.Amount < 0));
            var stapel = Datev.Stapel(bu, 2026, new DatevKonten());
            Assert.StartsWith("\"EXTF\";700;21;\"Buchungsstapel\"", stapel);
            Assert.Contains("178,00;\"H\"", stapel);
            var pdf = Path.Combine(root, "abrechnung.pdf");
            Assert.True(Spesen.Pdf(b, pdf) >= 1);
            var d = new ProgramDocument("STUDIO-EXPENSE-01", "Spesen", Spesen.Json(b)); var f = Path.Combine(root, "s.tdoc"); d.Save(f);
            Assert.Equal(3, Spesen.Lesen(ProgramDocument.Load(f, "STUDIO-EXPENSE-01").Data).Belege.Count);
        }
        finally { Directory.Delete(root, true); }
    }

    // ---------------- Kalkulation ----------------

    static KalkVariante Bsp() => new() { Id = "v", Name = "Test", Material = 100, MaterialGk = 10, Stunden = 2, Stundenlohn = 25, FertigungsGk = 120, VerwaltungsGk = 10, VertriebsGk = 5, Wagnis = 2, Gewinn = 10, Skonto = 2, Rabatt = 0, Ust = 19, Fixkosten = 10000, Menge = 100 };

    [Fact(DisplayName = "T-0820a Kalkulation: Zuschlagskalkulation von Hand nachgerechnet (Selbstkosten 253, Barverkauf 283,36, Skonto im Hundert 289,14, brutto 344,08)")]
    public void Vorwaerts_von_hand()
    {
        var e = Kalkulation.Vorwaerts(Bsp());
        Assert.Equal(253m, e.Selbstkosten); Assert.Equal(283.36m, e.Barverkauf); Assert.Equal(289.14m, e.ListeNetto); Assert.Equal(344.08m, e.Brutto);
        Assert.Equal(150m, e.Variabel); Assert.Equal(133.36m, e.Db);
        Assert.Equal(220m, e.Zeilen.Single(z => z.Name == "= Herstellkosten").Betrag);
        var mitRabatt = Bsp(); mitRabatt.Rabatt = 10;
        Assert.Equal(321.27m, Kalkulation.Vorwaerts(mitRabatt).ListeNetto); // 289,14 / 0,90 = 321,2667
        var bad = Bsp(); bad.Skonto = 60;
        Assert.Throws<ArgumentException>(() => Kalkulation.Vorwaerts(bad));
    }

    [Fact(DisplayName = "T-0820a Kalkulation: Rückwärts vom Marktpreis, Staffelpreise, Deckungsbeitrag und Gewinnschwelle, Vergleich mehrerer Varianten")]
    public void Rueckwaerts_staffel_breakeven()
    {
        var v = Bsp();
        var r = Kalkulation.Rueckwaerts(v, 300m);
        Assert.Equal(41m, r.Gewinn); Assert.Equal(16.21m, r.GewinnProzent); Assert.True(r.Lohnt); // 300 − 6,00 Skonto = 294 − 253
        Assert.False(Kalkulation.Rueckwaerts(v, 250m).Lohnt);
        v.Staffel = [new() { AbMenge = 10, Nachlass = 5 }];
        var st = Kalkulation.Staffelpreise(v);
        Assert.Equal(2, st.Count); Assert.Equal(274.68m, st[1].Netto);
        var be = Kalkulation.Gewinnschwelle(v);
        Assert.Equal(75m, be.Menge); Assert.Equal(75 * 283.36m, be.Umsatz);
        var k = Kalkulation.Kurve(v);
        Assert.True(k[0].Kosten == 10000m && k[0].Erloes == 0m);
        Assert.True(k[^1].Erloes > k[^1].Kosten); // nach der Gewinnschwelle liegt der Erlös über den Kosten
        var verlust = Bsp(); verlust.Gewinn = 0; verlust.Wagnis = 0; verlust.VerwaltungsGk = 0; verlust.VertriebsGk = 0; verlust.Skonto = 0; verlust.MaterialGk = 0; verlust.FertigungsGk = 0;
        Assert.Null(Kalkulation.Gewinnschwelle(verlust).Menge); // DB = 0 → keine Gewinnschwelle
        var b = Kalkulation.Lesen(Kalkulation.Beispiel());
        var cmp = Kalkulation.Vergleich(b);
        Assert.Equal(2, cmp.Count); Assert.Equal("Holztisch Eiche", cmp[1][0]);
    }

    [Fact(DisplayName = "T-0820a Kalkulation: XLSX mit echten Formeln – der Tabellen-Kern rechnet beim Wiederöffnen dasselbe wie Trendo; CSV und PDF entstehen")]
    public void Xlsx_formeln_rechnen()
    {
        var root = Tmp();
        try
        {
            var b = new KalkBuch(); var v = Bsp(); v.Rabatt = 10; b.Varianten.Add(v); b.Aktiv = v.Id;
            var x = Path.Combine(root, "kalk.xlsx"); Kalkulation.Xlsx(b, x);
            var doc = SheetFiles.Open(x); var sh = doc.Sheets[0]; var calc = new SheetCalc(doc);
            var e = Kalkulation.Vorwaerts(v);
            Assert.Equal((double)e.Selbstkosten, calc.Value(sh, 14, 2).Number, 2);
            Assert.Equal((double)e.ListeNetto, calc.Value(sh, 21, 2).Number, 2);
            Assert.Equal((double)e.Brutto, calc.Value(sh, 23, 2).Number, 2);
            Assert.Equal((double)Kalkulation.Gewinnschwelle(v).Menge!.Value, calc.Value(sh, 27, 2).Number, 0);
            Assert.Equal("Vergleich", doc.Sheets[1].Name);
            Assert.Contains("Listenpreis brutto", Kalkulation.Csv(b));
            var pdf = Path.Combine(root, "kalk.pdf"); Assert.True(Kalkulation.Pdf(b, pdf) >= 1);
        }
        finally { Directory.Delete(root, true); }
    }
}
