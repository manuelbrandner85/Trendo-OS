using System.Text;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Microsoft.VisualBasic.FileIO;
using Trendo.Core;
using Trendo.Core.Arch;
using Trendo.Core.Business;
using Trendo.Core.Haus;
using Trendo.Core.PromptAction;
using Trendo.Core.Wissen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0823c „Garten planen“ (STUDIO-GARDEN-01) und „Renovieren &amp; Material“ (STUDIO-RENOVATE-01). Erwartungswerte stammen aus den Quellen oder sind von Hand nachgerechnet, nicht aus dem Programm übernommen.</summary>
public sealed class T0823c_Haus
{
    static DateOnly D(int j, int m, int t) => new(j, m, t);
    static GartenBuch Vier() { var b = new GartenBuch { Jahr = 2027, Frost = "10.05.", Breite = 1000, Tiefe = 800 }; for (var i = 0; i < 4; i++) Garten.Neues(b, "beet", 120, 300); return b; }
    static RenoRaum Raum(double l, double b, double h, params RenoArbeit[] a) => new() { Id = "r", Name = "Raum", L = l, B = b, H = h, Arbeiten = [.. a] };

    // ---------------- Garten ----------------

    [Fact(DisplayName = "T-0823c GARTEN Abstände: Zoll-Werte der USDA-Tabelle 2 richtig in cm (Möhre 14–16 → 38, 2–3 → 6; Tomate 24–36 → 76, 18–36 → 69), jede Pflanze mit Quelle und bekannter Familie")]
    public void Garten_katalog()
    {
        var m = GartenKatalog.Hole("moehre")!; var t = GartenKatalog.Hole("tomate")!;
        Assert.Equal((38, 6), (m.Reihe, m.Abstand)); // 15 × 2,54 = 38,1; 2,5 × 2,54 = 6,35
        Assert.Equal((76, 69), (t.Reihe, t.Abstand)); // 30 × 2,54 = 76,2; 27 × 2,54 = 68,58
        Assert.Equal(34, GartenKatalog.Alle.Count);
        Assert.All(GartenKatalog.Alle, p => { Assert.Null(Garten.PflanzeProblem(p)); Assert.NotEmpty(p.Quelle); });
        Assert.All(GartenKatalog.Quellen.Concat(Renovieren.Quellen), q => { Assert.StartsWith("https://", q.Adresse); Assert.NotEmpty(q.Stand); Assert.NotEmpty(q.Recht); });
        foreach (var n in new[] { "Tomaten", "Möhren", "Karotten", "Gurken", "Radieschen", "Zwiebeln", "Kartoffeln" }) Assert.NotNull(Garten.Finde(new(), n));
        Assert.Null(Garten.Finde(new(), "Plastikblume"));
    }

    [Theory(DisplayName = "T-0823c GARTEN Pflanzfenster: Tabelle 4 zum Frostdatum; zwischen zwei Spalten geradlinig; außerhalb Randspalte; ohne Angabe kein Termin")]
    [InlineData("tomate", "10.05.", "15.05.", "10.06.")]
    [InlineData("moehre", "30.04.", "10.04.", "01.06.")]
    [InlineData("moehre", "05.05.", "15.04.", "08.06.")] // Mitte zwischen 10.4./20.4. und 1.6./15.6.
    [InlineData("tomate", "01.04.", "20.04.", "01.06.")]
    [InlineData("gurke", "30.05.", "", "")]
    public void Garten_fenster(string id, string frost, string von, string bis)
    {
        var f = Garten.Fenster(new GartenBuch { Frost = frost }, GartenKatalog.Hole(id)!, 2028); // Schaltjahr: gleiche Kalendertage
        Assert.Equal((von, bis), (f?.Von.ToString("dd.MM.") ?? "", f?.Bis.ToString("dd.MM.") ?? ""));
    }

    [Theory(DisplayName = "T-0823c GARTEN Pflanzenzahl: nachgerechnet aus Reihen- und Pflanzabstand, längs oder quer, je nachdem was mehr ergibt")]
    [InlineData("moehre", 120, 300, 300, 150)] // längs 3 Reihen × 50 = 150; quer 7 × 20 = 140
    [InlineData("tomate", 120, 300, 300, 4)]   // längs 1 × 4 = 4; quer 3 × 1 = 3
    [InlineData("kopfsalat", 120, 100, 120, 6)] // längs 2 × 3 = 6; quer 3 × 2 = 6
    [InlineData("zucchini", 60, 60, 60, 0)]
    public void Garten_anzahl(string id, double b, double t, double laenge, int erwartet)
    {
        Assert.Equal(erwartet, Garten.Anzahl(new GartenElement { B = b, T = t }, GartenKatalog.Hole(id)!, laenge).Anzahl);
    }

    [Fact(DisplayName = "T-0823c GARTEN Termine: Tomate bei Frost 10.05. – vorziehen 7 Wochen vorher (27.03.), auspflanzen 15.05., ernten 60 bis 90 Tage später (14.07. bis 13.08.); ICS liest ical.net mit denselben Tagen")]
    public void Garten_termine_und_ics()
    {
        var b = Vier(); var p = Garten.Setze(b, b.Elemente[0].Id, "tomate"); b.Aufgaben.Add(new() { Id = "a1", Datum = "2027-03-01", Text = "Beete; lockern, jäten" });
        var t = Garten.Termine(b, 2027);
        Assert.Equal([("eigene", D(2027, 3, 1)), ("vorziehen", D(2027, 3, 27)), ("pflanzen", D(2027, 5, 15)), ("ernten", D(2027, 7, 14))], t.Select(x => (x.Art, x.Von)));
        Assert.Equal(D(2027, 8, 13), t[^1].Bis);
        b.Erledigt.Add(p.Id + "-vorziehen");
        var cal = Ical.Net.Calendar.Load(Garten.Ics(b, 2027))!; // fremder Parser
        Assert.Equal(3, cal.Events.Count);
        Assert.All(cal.Events, e => Assert.False(e.DtStart!.HasTime));
        var e = cal.Events.Single(x => x.Summary == "Tomate auspflanzen"); Assert.Equal(D(2027, 5, 15), e.DtStart!.Date); Assert.Equal(D(2027, 6, 11), e.DtEnd!.Date);
        Assert.Contains(cal.Events, x => x.Summary == "Beete; lockern, jäten");
    }

    [Fact(DisplayName = "T-0823c GARTEN Fruchtfolge: gleiche Familie zu früh warnt mit frühestem Jahr; das Folgejahr verteilt vier Beete ohne Verstoß und ersetzt nie vorhandene Pflanzungen")]
    public void Garten_fruchtfolge()
    {
        var b = Vier(); var ids = b.Elemente.Select(e => e.Id).ToList();
        foreach (var (i, p) in new[] { (0, "tomate"), (1, "moehre"), (2, "buschbohne"), (3, "kopfkohl") }) Garten.Setze(b, ids[i], p, 300);
        for (var n = 1; n <= 3; n++)
        {
            var (jahr, anzahl, verstoesse) = Garten.FolgejahrPlanen(b); Assert.Equal((2027 + n, 4, 0), (jahr, anzahl, verstoesse));
            Assert.DoesNotContain(Garten.Hinweise(b, jahr), h => h.Text.Contains("standen hier schon"));
        }
        foreach (var id in ids) Assert.Equal(4, b.Pflanzungen.Where(p => p.Beet == id).Select(p => p.Pflanze).Distinct().Count()); // Vierfelderwirtschaft
        b.Jahr = 2029; Assert.Contains("ersetzt sie nicht", Assert.Throws<InvalidOperationException>(() => Garten.FolgejahrPlanen(b)).Message);
        var w = Vier(); w.Pflanzungen.Add(new() { Id = "alt", Beet = w.Elemente[0].Id, Pflanze = "kartoffel", Jahr = 2025, Laenge = 100 }); Garten.Setze(w, w.Elemente[0].Id, "tomate");
        Assert.Contains(Garten.Hinweise(w, 2027), h => h.Stufe == "warnung" && h.Text.Contains("2025 (Kartoffel)") && h.Text.Contains("Frühestens 2029"));
    }

    [Fact(DisplayName = "T-0823c GARTEN Mischkultur und Platz: gute und ungünstige Nachbarn, Nachkultur nach der Ernte auf demselben Streifen, volles Beet wird gemeldet")]
    public void Garten_nachbarn()
    {
        var b = Vier(); var id = b.Elemente[0].Id; Garten.Setze(b, id, "moehre", 150); Garten.Setze(b, id, "zwiebel", 150);
        Assert.Contains(Garten.Hinweise(b, 2027), h => h.Stufe == "gut" && h.Text.Contains("Möhre neben Steckzwiebel"));
        Assert.Throws<InvalidOperationException>(() => Garten.Setze(b, id, "kopfkohl"));
        var c = b.Elemente[1].Id; Garten.Setze(b, c, "kartoffel", 150); Garten.Setze(b, c, "tomate", 150);
        Assert.Contains(Garten.Hinweise(b, 2027), h => h.Stufe == "warnung" && h.Text.Contains("Kartoffel neben Tomate"));
        var d = b.Elemente[2].Id; Garten.Setze(b, d, "radieschen", 300); // 01.04. + 40 Tage = 11.05.
        var nach = Garten.Setze(b, d, "tomate", 300); Assert.Equal((0, 300), (nach.Ab, nach.Laenge)); // ab 15.05. frei
        Assert.DoesNotContain(Garten.Hinweise(b, 2027), h => h.Text.Contains("demselben Streifen"));
    }

    [Fact(DisplayName = "T-0823c GARTEN Mengen: Wasser gegen zwei Beispiele der USDA-Quelle (30 × 50 Fuß ≈ 900 Gallonen, 1 Acre ≈ 28.000 Gallonen je Zoll); Erde und Mulch von Hand nachgerechnet, ganze Säcke")]
    public void Garten_mengen()
    {
        static double Gallonen(double b, double t) => Garten.Mengen(new() { Breite = 20000, Tiefe = 20000, Elemente = [new() { Id = "x", B = b, T = t }] }).WasserWoche / 3.785411784;
        Assert.InRange(Gallonen(30 * 30.48, 50 * 30.48), 890, 960); // Quelle rundet auf etwa 900
        Assert.InRange(Gallonen(6361.49, 6361.49), 26500, 28500);   // 4046,86 m²; Quelle: etwa 28.000
        var b = Vier(); b.Fuellhoehe = 20; b.Mulch = 10; b.Regen = 10; var m = Garten.Mengen(b); // 4 × 3,6 m² = 14,4 m²
        Assert.Equal((2880, 72, 1440, 24), (Math.Round(m.ErdeLiter, 6), m.ErdeSaecke, Math.Round(m.MulchLiter, 6), m.MulchSaecke)); Assert.Equal(14.4 * 15.4, m.WasserWoche, 6);
        b.Regen = 40; Assert.Equal(0, Garten.Mengen(b).WasserWoche);
    }

    [Fact(DisplayName = "T-0823c GARTEN Austausch: CSV liest ein fremder strenger Parser, Formeln entschärft, Import legt eigene Pflanzen an und nennt fehlerhafte Zeilen; SVG ist gültiges XML im Maßstab 1 Einheit = 1 cm")]
    public void Garten_csv_svg()
    {
        var b = Garten.BeispielBuch(2027); b.Eigene.Add(new() { Id = "e1", Name = "=HYPERLINK(1); \"Melde\"", Familie = GartenKatalog.Fuchs, Reihe = 30, Abstand = 20, Quelle = "Samentüte", Ab = "01.04.", Bis = "01.05." });
        var csv = Garten.PflanzenCsv(b); var rows = Csv(csv);
        Assert.All(rows, r => Assert.Equal(Garten.CsvKopf.Length, r.Length)); Assert.Equal(36, rows.Count); Assert.Equal("'=HYPERLINK(1); \"Melde\"", rows[1][0]);
        var moehre = rows.Single(r => r[0] == "Möhre"); Assert.Equal(["38", "6", "20.04.", "15.06."], new[] { moehre[2], moehre[3], moehre[9], moehre[10] });
        var leer = new GartenBuch { Jahr = 2027 }; var (neu, weg) = Garten.PflanzenEinlesen(leer, csv); Assert.Equal((1, 34), (neu, weg.Count)); Assert.Equal("=HYPERLINK(1); \"Melde\"", leer.Eigene[0].Name);
        var (n2, w2) = Garten.PflanzenEinlesen(leer, "Name;Reihenabstand cm;Abstand cm\nMelisse;40;30,5\nKaputt;abc;3\nNull;0;3\n"); Assert.Equal((1, 2), (n2, w2.Count)); Assert.Equal(30.5, leer.Eigene[1].Abstand);
        Assert.Throws<InvalidOperationException>(() => Garten.PflanzenEinlesen(leer, "a;b\n1;2"));
        var x = XDocument.Parse(TimelineKit.ToSvg(Garten.Plan(b, true), "Garten")); // fremder XML-Parser
        Assert.Contains(x.Descendants().Where(e => e.Name.LocalName == "rect"), r => (string?)r.Attribute("width") == "120" && (string?)r.Attribute("height") == "400");
    }

    [Fact(DisplayName = "T-0823c GARTEN Speichern: Hin und zurück gleich; kaputte Maße, fremde Pflanze, unbekannte Art und fehlende Listen werden abgelehnt statt leer geöffnet; kürzeres Beet kürzt die Streifen")]
    public void Garten_lesen()
    {
        var b = Garten.BeispielBuch(2027); var j = Garten.Json(b); Assert.Equal(j.ToJsonString(), Garten.Json(Garten.Lesen((JsonObject)j.DeepClone())).ToJsonString());
        foreach (var kaputt in new Action<GartenBuch>[] { x => x.Elemente[0].B = -5, x => x.Elemente[0].X = 99999, x => x.Pflanzungen[0].Pflanze = "gibtsnicht", x => x.Elemente[0].Art = "vulkan", x => x.Frost = "40.13.", x => x.Elemente = null! })
        { var c = Garten.BeispielBuch(2027); kaputt(c); Assert.Throws<BizDatenException>(() => Garten.Lesen(Garten.Json(c))); }
        Garten.Groesse(b, b.Elemente[0], 120, 200); Assert.Null(Garten.Problem(b)); Assert.Equal(115, b.Pflanzungen[0].Laenge);
    }

    // ---------------- Renovieren ----------------

    [Fact(DisplayName = "T-0823c RENOVIEREN Aufmaß: 5 × 4 × 2,50 m mit Tür 1,8 m² und Fenster 1,7 m² = 41,5 m² (Beispiel der Quelle); Rechenweg sichtbar; Übermessen bis 2,5 m² zieht nichts ab")]
    public void Reno_aufmass()
    {
        var r = Raum(500, 400, 250); r.Oeffnungen = [new() { Art = "tuer", B = 90, H = 200, Bruestung = 0 }, new() { B = 170, H = 100 }];
        var f = Renovieren.Flaechen(r, 2.5); Assert.Equal((20, 45, 41.5, 45, 18, 17.1), (f.Boden, f.WandBrutto, Math.Round(f.Wand, 6), f.WandAufmass, f.Umfang, Math.Round(f.Sockel, 6)));
        Assert.Contains("Wände ohne Öffnungen: 45 − 3,5 = 41,5 m²", f.Rechenweg);
        Assert.Equal(43.2, Renovieren.Flaechen(r, 1.7).WandAufmass, 6); // nur die Tür (1,8) ist größer als 1,7
    }

    [Fact(DisplayName = "T-0823c RENOVIEREN Schrägen: 4 × 3 m, Höhe 2,50, Kniestock 1,00, Tiefe 2,00 → schräge Länge 2,5 m (3-4-5-Dreieck), Schräge 10 m², Decke 4 m², Wände 26 m²; zwei Schrägen nachgerechnet")]
    public void Reno_schraegen()
    {
        var r = Raum(400, 300, 250); r.Schraegen = 1; r.Knie = 100; r.SchraegTiefe = 200; var f = Renovieren.Flaechen(r);
        // Wände einzeln: hohe Wand 4×2,5=10; Kniestock 4×1=4; zwei Giebel je 3×2,5 − 2×1,5/2 = 6 → zusammen 26
        Assert.Equal((10, 4, 26), (Math.Round(f.Schraege, 6), Math.Round(f.Decke, 6), Math.Round(f.WandBrutto, 6)));
        var z = Raum(500, 400, 240); z.Schraegen = 2; z.Knie = 120; z.SchraegTiefe = 160; var g = Renovieren.Flaechen(z);
        // schräge Länge √(1,6² + 1,2²) = 2; Schrägen 2×5×2=20; Decke 5×0,8=4; Wände 2×5×1,2=12 + Giebel 2×(4×2,4 − 2×1,6×1,2/2)=15,36
        Assert.Equal((20, 4, 27.36), (Math.Round(g.Schraege, 6), Math.Round(g.Decke, 6), Math.Round(g.WandBrutto, 6)));
    }

    [Fact(DisplayName = "T-0823c RENOVIEREN Farbe: Beispiele der Quelle (41,5 m² → 13,0 l; 10 m² → 3,1 l), auf ganze Gebinde gerundet")]
    public void Reno_farbe()
    {
        var r = Raum(500, 400, 250, Renovieren.Neu("farbe")); r.Oeffnungen = [new() { Art = "tuer", B = 90, H = 200, Bruestung = 0 }, new() { B = 170, H = 100 }];
        Assert.Equal(13.0, Renovieren.Bedarf(r).Single().Menge, 1);
        var d = Renovieren.Neu("farbe"); d.Ziel = "decke"; Assert.Equal(3.1, Renovieren.Bedarf(Raum(400, 250, 250, d)).Single().Menge, 1);
        var p = Renovieren.Einkauf(new() { Raeume = [r] }).Single(); Assert.Equal("1 Eimer zu 10 Liter + 1 Eimer zu 5 Liter", Renovieren.PackText(p)); Assert.Null(p.Kosten); // kein Preis erfunden
    }

    [Theory(DisplayName = "T-0823c RENOVIEREN Tapete: Beispiele der Quelle ohne die Reserverolle (5 × 4 m → 34 Bahnen, 12 Rollen; 4 × 3 m → 27 Bahnen, 9 Rollen; Rapport 64 cm → Bahn 3,20 m)")]
    [InlineData(1800, 0, 34, 260, 3, 12)]
    [InlineData(1400, 0, 27, 260, 3, 9)]
    [InlineData(1800, 64, 34, 320, 3, 12)]
    public void Reno_tapete(double umfang, double rapport, int bahnen, double laenge, int je, int rollen) => Assert.Equal((bahnen, laenge, je, rollen), Renovieren.Tapete(umfang, 250, 53, 1005, rapport, 10));

    [Fact(DisplayName = "T-0823c RENOVIEREN Fliesen-Überschlag, Kleber und Fugen: Beispiele der Quellen (12 m² 30×60 → 66/73; 10 m² 60×60 → 28/31; 12 m² Kleber 19,2 kg; Fugen 30×30, 5×5 mm, 10 m² → 2,67 kg)")]
    public void Reno_fliesen()
    {
        Assert.Equal((66, 73), Renovieren.FliesenUeberschlag(12, 60, 30, 3, 10)); Assert.Equal((28, 31), Renovieren.FliesenUeberschlag(10, 60, 60, 3, 10));
        Assert.Equal(2.667, Renovieren.Fugenmoertel(30, 30, 5, 5) * 10, 3); Assert.Equal(1.6 * 90 / 180000 * 30 * 10, Renovieren.Fugenmoertel(60, 30, 3, 10) , 6); // (600+300)/(600×300) × 3 × 10 × 1,6
        Assert.Equal(19.2, Renovieren.Bedarf(Raum(400, 300, 250, Renovieren.Neu("fliesen"))).Single(x => x.Material == "Fliesenkleber").Menge, 6);
        var w = Renovieren.Neu("fliesen"); w.Ziel = "waende"; w.BisHoehe = 120; var r = Raum(300, 200, 250, w); r.Oeffnungen = [new() { Art = "tuer", B = 80, H = 200, Bruestung = 0 }, new() { B = 100, H = 100, Bruestung = 90 }];
        Assert.Equal(12 - 0.96 - 0.3, Renovieren.ZielFlaeche(r, w), 6); // Fenster ragt nur 30 cm in den Streifen
    }

    [Fact(DisplayName = "T-0823c RENOVIEREN Verlegeplan Fliesen: 3 × 2 m mit 50 × 50 ohne Fuge = genau 24 ganze; 3,10 × 2 m braucht 4 Reststreifen aus einer Fliese = 25; jede Fläche ohne Lücke bedeckt")]
    public void Reno_fliesenplan()
    {
        var a = Renovieren.Neu("fliesen"); a.L = a.B = 50; a.Fuge = 0; var v = Renovieren.Verlegeplan(Raum(300, 200, 250), a)!; Assert.Equal((24, 0), (v.Stueck, Math.Round(v.Verschnitt, 6)));
        var w = Renovieren.Verlegeplan(Raum(310, 200, 250), a)!; Assert.Equal(25, w.Stueck); Assert.Equal(310 * 200, w.Teile.Sum(t => t.B * t.H), 3);
        a.Muster = "versetzt"; var z = Renovieren.Verlegeplan(Raum(300, 200, 250), a)!; Assert.Equal(300 * 200, z.Teile.Sum(t => t.B * t.H), 3); Assert.InRange(z.Stueck, 24, 28);
        a.Muster = "diagonal"; Assert.Null(Renovieren.Verlegeplan(Raum(300, 200, 250), a));
    }

    [Fact(DisplayName = "T-0823c RENOVIEREN Verlegeplan Boden: Reihen nachgerechnet, Querfugen überall mindestens 40 cm versetzt, keine Lücke, letzte Reihe ab 5 cm; nie weniger Dielen als die Fläche braucht")]
    public void Reno_bodenplan()
    {
        foreach (var (l, b) in new[] { (500.0, 400.0), (412, 333), (277, 251), (900, 120), (700, 640), (139, 300), (120, 200) })
        {
            var a = Renovieren.Neu("boden"); var v = Renovieren.Verlegeplan(Raum(l, b, 250), a)!; double w = l - 2, h = b - 2;
            Assert.Equal(w * h, v.Teile.Sum(t => t.B * t.H), 2); Assert.Equal((int)Math.Ceiling(h / 19.3 - 1e-9), v.Teile.Select(t => Math.Round(t.Y, 3)).Distinct().Count());
            Assert.True(Renovieren.KleinsterVersatz(v) >= 39.99, $"{l}×{b}: {Renovieren.KleinsterVersatz(v)}"); Assert.All(v.Teile, t => Assert.True(t.H >= 5, $"{l}×{b}: Reihe {t.H}"));
            Assert.True(v.Stueck * 138 * 19.3 >= w * h); Assert.True(v.Verschnitt < 35, $"{l}×{b}: {v.Verschnitt}");
        }
        var s = Renovieren.Verlegeplan(Raum(300, 2 + 19.3 * 10 + 2, 250), Renovieren.Neu("boden"))!; // Rest 2 cm → (19,3 + 2) ÷ 2 = 10,65 cm vorn und hinten
        Assert.Equal((10.65, 10.65), (Math.Round(s.Teile[0].H, 2), Math.Round(s.Teile[^1].H, 2)));
    }

    [Fact(DisplayName = "T-0823c RENOVIEREN Putz, Grundierung, Sockel: 45 m² × 10 mm × 0,8 = 360 kg + 5 % = 378 kg → 13 Sack; 45 m² × 0,2 = 9 l; 18 m − 0,9 m Tür + 10 % ÷ 2,40 m = 8 Leisten")]
    public void Reno_rest()
    {
        var b = new RenoBuch { Raeume = [Raum(500, 400, 250, Renovieren.Neu("putz"), Renovieren.Neu("grund"))] }; var e = Renovieren.Einkauf(b);
        Assert.Equal(378, e[0].Menge, 6); Assert.Equal("13 Säcke zu 30 kg", Renovieren.PackText(e[0])); Assert.Equal(9, e[1].Menge, 6);
        var r = Raum(500, 400, 250, Renovieren.Neu("sockel")); r.Oeffnungen = [new() { Art = "tuer", B = 90, H = 200, Bruestung = 0 }]; Assert.Equal(8, Renovieren.Bedarf(r).Single().Menge);
    }

    [Fact(DisplayName = "T-0823c RENOVIEREN Gebinde und Kosten: günstigste Mischung wie durch vollständiges Ausprobieren; gleiches Material aller Räume zusammen gerundet; Raumkosten ergeben die Summe")]
    public void Reno_kosten()
    {
        var packs = new List<RenoPackung> { new() { Inhalt = 10, Preis = 40 }, new() { Inhalt = 5, Preis = 18 }, new() { Inhalt = 2.5, Preis = 13 } };
        foreach (var menge in new[] { 0.5, 2.6, 7, 13, 21.3, 88 })
        {
            var best = (from x in Enumerable.Range(0, 12) from y in Enumerable.Range(0, 24) from z in Enumerable.Range(0, 40) where x * 10 + y * 5 + z * 2.5 >= menge select x * 40m + y * 18m + z * 13m).Min();
            Assert.Equal(best, Renovieren.Packen(menge, packs).Sum(p => p.Anzahl * p.Preis));
        }
        RenoArbeit F() { var a = Renovieren.Neu("farbe"); a.Packungen = [new() { Inhalt = 10, Preis = 40 }]; return a; }
        var b = new RenoBuch { Raeume = [Raum(200, 150, 250, F()), Raum(200, 150, 250, F())] }; b.Raeume[1].Id = "r2"; b.Raeume[1].Name = "Zwei"; // je 5,5 l
        var p2 = Renovieren.Einkauf(b).Single(); Assert.Equal(11, p2.Menge, 6); Assert.Equal(80, p2.Kosten); var k = Renovieren.Kosten(b); Assert.Equal((40m, 40m, 80m, 0), (k.JeRaum["r"], k.JeRaum["r2"], k.Summe, k.OhnePreis));
    }

    [Fact(DisplayName = "T-0823c RENOVIEREN Ablauf: Putz trocknet 14 Tage, inzwischen geht es im anderen Raum weiter; Boden nach Farbe; fehlende Trockenzeit wird genannt")]
    public void Reno_ablauf()
    {
        var b = new RenoBuch { Beginn = "2027-03-01", Raeume = [Raum(500, 400, 250, Renovieren.Neu("boden"), Renovieren.Neu("farbe"), Renovieren.Neu("putz")), Raum(300, 300, 250, Renovieren.Neu("tapete"))] }; b.Raeume[1].Id = "r2"; b.Raeume[1].Name = "Zwei";
        var a = Renovieren.Ablauf(b, D(2020, 1, 1)); Assert.Equal(["Raum: Verputzen (Wände)", "Zwei: Tapezieren (Wände)", "Raum: Streichen (Wände)", "Raum: Boden verlegen"], a.Select(s => s.Titel));
        Assert.Equal([D(2027, 3, 1), D(2027, 3, 2), D(2027, 3, 16), D(2027, 3, 17)], a.Select(s => s.Von)); // 336 h − eine Nacht (12 h) = 13,5 → 14 Tage ab 02.03.
        Assert.Contains("Trockenzeit fehlt", a[1].Info);
    }

    [Fact(DisplayName = "T-0823c RENOVIEREN Grundriss übernehmen: Räume aus „Wohnung planen“ mit Fläche, Fenstern und Türen; gleiche Flächen wie dort")]
    public void Reno_grundriss()
    {
        var plan = new JsonObject(); FloorPlan.Template("wohnung").WriteTo(plan); var b = new RenoBuch(); var n = Renovieren.AusGrundriss(b, plan); Assert.True(n >= 1); Assert.Null(Renovieren.Problem(b));
        var level = FloorPlan.Levels(plan)[0]; var soll = level.Rooms.First(r => r.Area >= 2500); var f = level.Figures(soll); var ist = Renovieren.Flaechen(b.Raeume[0]);
        Assert.Equal(f.Area, ist.Boden, 1); Assert.Equal(f.Perimeter, ist.Umfang, 1); Assert.Equal(level.OpeningsOf(soll).Count(), b.Raeume[0].Oeffnungen.Sum(o => o.Anzahl));
        Assert.Throws<InvalidOperationException>(() => Renovieren.AusGrundriss(new(), []));
    }

    [Fact(DisplayName = "T-0823c RENOVIEREN Austausch: Aufmaß-CSV mit fremdem Parser lesbar, hin und zurück gleiche Flächen, fehlerhafte Zeilen mit Grund; kaputte Dateien werden abgelehnt")]
    public void Reno_csv()
    {
        var b = Renovieren.BeispielBuch(); b.Raeume[0].Name = "=1+1; \"Wohnen\""; var csv = Renovieren.AufmassCsv(b); var rows = Csv(csv);
        Assert.All(rows, r => Assert.Equal(Renovieren.CsvKopf.Length, r.Length)); Assert.Equal("'=1+1; \"Wohnen\"", rows[1][0]); Assert.All(Csv(Renovieren.EinkaufCsv(b)), r => Assert.Equal(5, r.Length));
        var c = new RenoBuch(); var (neu, weg) = Renovieren.AufmassEinlesen(c, csv); Assert.Equal((3, 0), (neu, weg.Count)); Assert.Equal(csv, Renovieren.AufmassCsv(c));
        var (n2, w2) = Renovieren.AufmassEinlesen(c, "Raum;Länge m;Breite m;Höhe m;Öffnungen\nFlur;3;1.2;2,5;\nX;abc;1;2;\nY;3;2;2,5;Loch\nZ;1;1;2;9 Tür 3 x 3\n"); Assert.Equal((1, 3), (n2, w2.Count)); Assert.Equal(4, c.Raeume.Count);
        var j = Renovieren.Json(b); Assert.Equal(j.ToJsonString(), Renovieren.Json(Renovieren.Lesen((JsonObject)j.DeepClone())).ToJsonString());
        foreach (var kaputt in new Action<RenoBuch>[] { x => x.Raeume[0].L = -1, x => x.Raeume[0].Arbeiten[0].Art = "zaubern", x => x.Raeume[0].Arbeiten[0].Packungen = [], x => x.Raeume[0].Oeffnungen[0].Anzahl = 40, x => x.Raeume = null!, x => x.Beginn = "morgen" })
        { var k = Renovieren.BeispielBuch(); kaputt(k); Assert.Throws<BizDatenException>(() => Renovieren.Lesen(Renovieren.Json(k))); }
    }

    [Fact(DisplayName = "T-0823c Fremdformat PDF: Gartenplan und Aufmaß liest das fremde Programm pdftotext – Pflanzen, Mengen, Rechenweg, Verlegeplan und Quellen stehen darin")]
    public void Pdf_mit_pdftotext()
    {
        var dir = Directory.CreateTempSubdirectory("t0823c-pdf-").FullName;
        try
        {
            var g = Path.Combine(dir, "garten.pdf"); var r = Path.Combine(dir, "aufmass.pdf"); Assert.True(Garten.Pdf(Garten.BeispielBuch(2027), g) >= 1); Assert.True(Renovieren.Pdf(Renovieren.BeispielBuch(), r, D(2027, 3, 1)) >= 2);
            if (GeldBeispiele.PdfToText() is not { } tool) { Ueberspringen.Weil("BLOCKIERT – pdftotext fehlt auf diesem PC"); return; }
            var t = GeldBeispiele.ReadPdfText(tool, g); foreach (var s in new[] { "Gemüsegarten 2027", "Tomate", "Beetfläche", "Home and Garden Bulletin 202" }) Assert.Contains(s, t);
            t = GeldBeispiele.ReadPdfText(tool, r); foreach (var s in new[] { "Einkaufsliste", "Preis fehlt", "Verlegeplan Laminat Eiche", "Wände ohne Öffnungen", "Knauf" }) Assert.Contains(s, t);
        }
        finally { Directory.Delete(dir, true); }
    }

    // ---------------- Aufträge außerhalb der Studios ----------------

    static void Lauf(string studio, string prompt, string artefakt, Action<string> check)
    {
        var all = PromptActions.CreateDefault(); var root = Directory.CreateTempSubdirectory("t0823c-adapter-").FullName;
        try
        {
            Assert.Equal(CapabilityLevel.Partial, CapabilityCatalog.Level(studio, all));
            var core = new TrendoCore(Path.Combine(root, "daten"), new InMemorySecretStore(), offline: true); var project = core.Projects.Create("probe", "Probe").Id; var wf = new StudioWorkflow(core, all);
            var ctx = new StudioExecutionContext(project, Principal.LocalOwner, CancellationToken.None, ResourceBudget.Default);
            var done = wf.Los(project, wf.Start(new StudioPromptRequest("t0823c-1", project, studio, prompt, [], "de", null, PrivacyMode.Local, new Provenance("test", null, null)), ctx).RunId, ctx);
            Assert.True(done.Status == RunStatus.Verified, done.Status + ": " + string.Join(" | ", done.Errors.Concat(done.Warnings).Concat(done.QaResults.Select(q => q.Detail))));
            check(File.ReadAllText(core.Projects.ResolveInProject(project, done.Artifacts.Single(a => a.RelativePath.EndsWith(artefakt, StringComparison.Ordinal)).RelativePath), Encoding.UTF8));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact(DisplayName = "T-0823c STUDIO-GARDEN-01 Adapter: 150 Möhren im Beet 1,2 × 3 m mit Quelle; unbekannte Pflanze wird abgelehnt")]
    public void Adapter_garten()
    {
        Lauf("STUDIO-GARDEN-01", "pflanze: Möhren\nbreite: 1,2\nlaenge: 3", "pflanzen.md", t => { Assert.Contains("150 Pflanzen", t); Assert.Contains("USDA", t); });
        Assert.NotEmpty(new GartenBedarfAdapter().Validate(new Dictionary<string, string> { ["pflanze"] = "Plastikblume", ["breite"] = "1", ["laenge"] = "1" }));
    }

    [Fact(DisplayName = "T-0823c STUDIO-RENOVATE-01 Adapter: Wandfarbe für 5 × 4 × 2,50 m = 14,14 Liter mit Rechenweg und ganzen Eimern; unmögliche Maße werden abgelehnt")]
    public void Adapter_farbe()
    {
        Lauf("STUDIO-RENOVATE-01", "laenge: 5\nbreite: 4\nhoehe: 2,5", "wandfarbe.md", t => { Assert.Contains("= 14,14 Liter", t); Assert.Contains("1 Eimer zu 10 Liter + 1 Eimer zu 5 Liter", t); });
        Assert.NotEmpty(new RenovierenFarbeAdapter().Validate(new Dictionary<string, string> { ["laenge"] = "5", ["breite"] = "-4", ["hoehe"] = "900" }));
    }

    static List<string[]> Csv(string text)
    {
        using var p = new TextFieldParser(new StringReader(text)) { TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true }; p.SetDelimiters(";");
        var rows = new List<string[]>(); while (!p.EndOfData) rows.Add(p.ReadFields() ?? []); return rows;
    }
}
