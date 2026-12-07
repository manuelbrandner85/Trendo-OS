using Trendo.Core.Business;
using Trendo.Core.Haus;
using Trendo.Core.Sys.Geraete;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0823a (Etappe 0.9.140 „Technik“): Fachkerne Heizung &amp; Energie, Netzwerk planen, Heimautomation. Erwartete Zahlen sind von Hand oder aus der genannten Quelle gerechnet.</summary>
public class T0823a_Haus
{
    static HzBuch Haus(double aussen = -10) => new() { Klasse = 4, Aussen = aussen, Heizarten = [new() { Id = "h", Name = "Gas", Faktor = 0.9, PreisCt = 10 }] };
    static HzStand S(string d, double s, double? n = null) => new() { Datum = d, Stand = s, NeuerAnfang = n };
    static string Datei(string endung) => Path.Combine(Directory.CreateDirectory(Path.Combine(TempDir.SystemTemp, "trendo-t0823a-" + Guid.NewGuid().ToString("N")[..8])).FullName, "x" + endung);

    // ================================================================ Heizung

    [Fact(DisplayName = "T-0823a Heizlast: Raum mit Wand, Fenster und Kellerdecke = 840 W Bauteile + 255 W Lüftung (Handrechnung); oberste Decke mit Faktor 0,8 = 276,5 W")]
    public void Heizlast()
    {
        var b = Haus(); var r = Heizung.NeuerRaum(b, "Wohnen", 20);
        r.Bauteile = [Heizung.NeuesBauteil(b, "wand-massiv", 10), Heizung.NeuesBauteil(b, "fenster-kunststoff", 2), Heizung.NeuesBauteil(b, "keller-beton", 20)];
        var l = Heizung.Last(b, r); Assert.Equal(840, l.Transmission, 6); Assert.Equal(255, l.Lueftung, 6); Assert.Equal(1095, l.Summe, 6);
        b.Aussen = -12; var bad = Heizung.NeuerRaum(b, "Bad", 16, innen: 24); bad.Bauteile = [Heizung.NeuesBauteil(b, "decke-holz", 16)];
        Assert.Equal(276.48, Heizung.Last(b, bad).Transmission, 6);
        bad.Bauteile[0].Grenze = "beheizt"; Assert.Equal(0, Heizung.Last(b, bad).Transmission);
        b.Aussen = null; Assert.Empty(Heizung.Lasten(b)); Assert.Contains("Außentemperatur", Assert.Throws<InvalidOperationException>(() => Heizung.Last(b, r)).Message);
    }

    [Theory(DisplayName = "T-0823a U-Werte: Stichproben aus BAnz AT 04.12.2020 B1, Tabellen 2 und 3")]
    [InlineData("wand-duenn", 0, 3.0)] [InlineData("wand-zweischalig", 3, 1.4)] [InlineData("keller-beton", 2, 2.3)] [InlineData("dach-holz", 0, 2.6)] [InlineData("fenster-alu", 6, 3.2)] [InlineData("fenster-holz", 7, 1.6)] [InlineData("decke-massiv", 8, 0.2)] [InlineData("fenster-einfach", 5, null)]
    public void U_werte(string art, int klasse, double? u) => Assert.Equal(u, Heizung.UWert(art, klasse));

    [Fact(DisplayName = "T-0823a Dämmung: U 1,0 mit 14 cm λ 0,035 = 0,20; U 0,6 mit 20 cm λ 0,04 = 0,15; Baujahr wechseln zieht nur Tabellenwerte mit")]
    public void Daemmung()
    {
        Assert.Equal(0.2, Heizung.NachDaemmung(1, 14, 0.035), 9); Assert.Equal(0.15, Heizung.NachDaemmung(0.6, 20, 0.04), 9);
        var b = Haus(); var r = Heizung.NeuerRaum(b, "A", 10); r.Bauteile = [Heizung.NeuesBauteil(b, "wand-massiv", 1), Heizung.NeuesBauteil(b, "wand-massiv", 1)]; r.Bauteile[1].U = 0.25;
        Assert.Empty(Heizung.KlasseSetzen(b, 0)); Assert.Equal([2.2, 0.25], r.Bauteile.Select(t => t.U));
    }

    [Theory(DisplayName = "T-0823a Heizkörper: 1000 W Normleistung geben bei 75/65 1000 W, bei 55/45 rund 511 W, bei 45/35 rund 297 W")]
    [InlineData(75, 65, 1000)] [InlineData(55, 45, 511)] [InlineData(45, 35, 297)] [InlineData(30, 19, 0)]
    public void Heizkoerper(double v, double r, double watt) => Assert.InRange(Heizung.HeizkoerperLeistung(1000, v, r, 20, 1.3), watt - 1, watt + 1);

    [Fact(DisplayName = "T-0823a Zähler: Zählerwechsel zählt richtig (100 + 50 m³), ohne Wechsel-Eintrag ist der kleinere Stand ein Fehler statt negativer Verbrauch")]
    public void Zaehlerwechsel()
    {
        var z = new HzZaehler { Name = "Gas", Staende = [S("2024-01-01", 900), S("2024-07-01", 1000, 0), S("2025-01-01", 50)] };
        Assert.Equal([100d, 50d], Heizung.Abschnitte(z).Teile.Select(t => t.Menge)); var (m, tage) = Heizung.Monate(z, 2024);
        Assert.Equal(366, tage); Assert.Equal(1500, m.Sum(), 6); Assert.Equal(1000.0 / 182 * 29, m[1], 6); // Februar im Schaltjahr
        z.Staende[1].NeuerAnfang = null; var (teile, fehler) = Heizung.Abschnitte(z); Assert.Single(teile); Assert.Contains("Zählerwechsel", Assert.Single(fehler));
    }

    [Fact(DisplayName = "T-0823a Witterung: 20.000 kWh mit 3.000 Warmwasser, Mittel 3300 / Jahr 3000 = 21.700; Berlin 2010 (Faktor 0,79) macht aus 10.000 kWh 7.900; nur volle Jahre")]
    public void Witterung()
    {
        Assert.Equal(21700, Heizung.Bereinigen(20000, 3000, 3000, 3300), 6); Assert.Equal(7900, Heizung.Bereinigen(10000, 0, 100, 79), 6); Assert.Equal([15, 5.1, 0], new[] { 5, 14.9, 15 }.Select(t => Math.Round(Heizung.Gradtag(t), 6)));
        var b = Haus(); b.WarmwasserKwh = 3000; b.GradMittel = 3300; b.Gradtage = [new() { Jahr = 2023, Wert = 3000 }, new() { Jahr = 2024, Wert = 3000 }];
        var z = new HzZaehler { Staende = [S("2023-01-01", 0), S("2024-01-01", 2000), S("2024-03-01", 2300)] }; b.Zaehler = [z]; var j = Heizung.Jahre(b, z);
        Assert.Equal(21700, j[0].Bereinigt!.Value, 6); Assert.Equal(60, j[1].Tage); Assert.Null(j[1].Bereinigt); Assert.Equal(21700 * 0.9, Heizung.Nutzwaerme(b)!.Value, 6);
        Assert.Equal(18700 * 0.9 / (0.024 * 3300) * 30, Heizung.LastAusVerbrauch(b)!.Value, 6);
        b.WarmwasserKwh = null; b.Wohnflaeche = 100; Assert.Equal(3200, Heizung.WarmwasserJahr(b, z), 6); z.Brennwert = true; Assert.Equal(3552, Heizung.WarmwasserJahr(b, z), 6); z.Energie = "Heizöl EL"; Assert.Equal(3200, Heizung.WarmwasserJahr(b, z), 6);
    }

    [Fact(DisplayName = "T-0823a Vergleich: Wärmepumpe JAZ 3 (6.000 kWh, 1.950 €, 2.850 € mit Anschaffung, 3.360 kg CO2), Gas (20.000 kWh, 4.800 kg); Dämmung spart 640 kWh und 64 €")]
    public void Vergleich()
    {
        var w = Heizung.Vergleich(new() { Energie = "Strom", Faktor = 3, PreisCt = 30, GrundEuro = 150, InvestEuro = 18000, Jahre = 20 }, 18000);
        Assert.Equal([6000, 1950, 2850, 3360], new[] { w.Energie, w.Betrieb, w.Gesamt, w.Co2Kg!.Value }.Select(x => Math.Round(x, 6)));
        var g = Heizung.Vergleich(new() { Faktor = 0.9 }, 18000); Assert.Equal((20000, 4800, true), (Math.Round(g.Energie, 6), Math.Round(g.Co2Kg!.Value, 6), g.PreisFehlt));
        var b = Haus(); b.GradMittel = 3000; var r = Heizung.NeuerRaum(b, "A", 10); r.Bauteile = [Heizung.NeuesBauteil(b, "wand-massiv", 10)];
        var m = Heizung.Wirkung(b, new() { Art = "wand-massiv", DickeCm = 14, Lambda = 0.035, KostenEuro = 640 }); // 0,024·3000·0,8·10 = 576 kWh Wärme ÷ 0,9
        Assert.Equal(640, m.SparKwh, 6); Assert.Equal(64, m.SparEuro!.Value, 6); Assert.Equal(10, m.Jahre!.Value, 6);
    }

    [Fact(DisplayName = "T-0823a Heizung einlesen: eigene CSV kommt gleich zurück, „1.234“ und Unsinn werden je Zeile gemeldet, unvollständige Gradtag-Jahre nicht übernommen, DWD-Spalten gehen")]
    public void Heizung_einlesen()
    {
        var b = Heizung.Lesen(Heizung.Beispiel()); var neu = new HzBuch(); var (n, h) = Heizung.StaendeLesen(neu, Heizung.StaendeCsv(b)); Assert.Equal(14, n); Assert.Empty(h);
        Assert.Equal(Heizung.StaendeCsv(b), Heizung.StaendeCsv(neu)); Assert.Equal(Heizung.Jahre(b, b.Zaehler[0]).Select(j => j.Kwh), Heizung.Jahre(neu, neu.Zaehler[0]).Select(j => j.Kwh));
        var (m, f) = Heizung.StaendeLesen(new HzBuch(), "Datum;Stand\n01.01.2024;1.234\n31.02.2024;5\n01.03.2024;12.345,6\n01.03.2024;7\n"); Assert.Equal(1, m); Assert.Contains(f, x => x.Contains("nicht eindeutig")); Assert.Contains(f, x => x.Contains("31.02.2024")); Assert.Contains(f, x => x.Contains("schon einen Stand"));
        var g = new HzBuch(); var tage = string.Concat(Enumerable.Range(0, 365).Select(i => $"1;{new DateOnly(2023, 1, 1).AddDays(i):yyyyMMdd}; 10.0\n")); Assert.Equal(1, Heizung.GradtageLesen(g, "STATIONS_ID;MESS_DATUM; TMK\n" + tage + "1;20240101;-999\n").Jahre); Assert.Equal(3650, g.Gradtage.Single().Wert);
        var (j, hj) = Heizung.GradtageLesen(g, "Jahr;Monat;Gradtage\n2022;1;500\n"); Assert.Equal(0, j); Assert.Contains("1 von 12", Assert.Single(hj));
        var boese = new HzBuch { Zaehler = [new() { Name = "=1+1", Staende = [S("2024-01-01", 1)] }] }; Assert.Contains("\"'=1+1\"", Heizung.StaendeCsv(boese));
    }

    [Fact(DisplayName = "T-0823a Heizung KI und Datei: Sicht ohne Namen, Zähler und Preise; nur ein neuer Raum erlaubt; kaputte Datei wird gemeldet; PDF entsteht")]
    public void Heizung_ki()
    {
        var o = Heizung.Beispiel(); var sicht = Heizung.Json(Heizung.KiSicht(Heizung.Lesen(o))).ToJsonString(); Assert.DoesNotContain("Schlafzimmer", sicht); Assert.DoesNotContain("41200", sicht); Assert.DoesNotContain("18000", sicht);
        var b = Heizung.Lesen(o); var r = Heizung.KiRaum(b, new Dictionary<string, string> { ["name"] = "Büro", ["flaeche"] = "12 m²", ["wand"] = "8", ["fenster"] = "1,5" }); Assert.Equal((12, 8, 1.5), (r.Flaeche, r.Bauteile[0].Flaeche, r.Bauteile[1].Flaeche)); Assert.Null(Heizung.KiPruefen(Heizung.Lesen(o), Heizung.Lesen(Heizung.Json(b))));
        b.Zaehler[0].Staende[0].Stand = 1; Assert.NotNull(Heizung.KiPruefen(Heizung.Lesen(o), b)); Assert.Throws<ArgumentException>(() => Heizung.KiRaum(b, new Dictionary<string, string> { ["name"] = "X", ["flaeche"] = "viel" }));
        o["klasse"] = 99; Assert.Contains("nichts überschrieben", Assert.Throws<BizDatenException>(() => Heizung.Lesen(o)).Message);
        var pdf = Heizung.Pdf(Heizung.Lesen(Heizung.Beispiel()), Datei(".pdf")); Assert.Equal("%PDF"u8.ToArray(), File.ReadAllBytes(pdf)[..4]);
    }

    // ================================================================ Netzwerk

    [Theory(DisplayName = "T-0823a Subnetz: Netz, Maske, erste und letzte Adresse, Anzahl für IPv4 (auch /31, /32) und IPv6")]
    [InlineData("192.168.10.77/24", "192.168.10.0/24", "255.255.255.0", "192.168.10.1", "192.168.10.254", "254", "privat (RFC 1918)")]
    [InlineData("10.1.2.200 255.255.255.224", "10.1.2.192/27", "255.255.255.224", "10.1.2.193", "10.1.2.222", "30", "privat (RFC 1918)")]
    [InlineData("203.0.113.4/31", "203.0.113.4/31", "255.255.255.254", "203.0.113.4", "203.0.113.5", "2", "öffentlich")]
    [InlineData("8.8.8.8/32", "8.8.8.8/32", "255.255.255.255", "8.8.8.8", "8.8.8.8", "1", "öffentlich")]
    [InlineData("fd00:1::5/64", "fd00:1::/64", "/64", "fd00:1::1", "fd00:1::ffff:ffff:ffff:ffff", "2^64", "privat, ULA (RFC 4193)")]
    public void Subnetz(string ein, string netz, string maske, string erste, string letzte, string anzahl, string bereich)
    {
        var n = IpNetz.Lesen(ein); Assert.Equal((netz, maske, erste, letzte, anzahl, bereich), (n.ToString(), n.Maske, IpNetz.Text(n.Erste, n.V6), IpNetz.Text(n.Letzte, n.V6), IpNetz.Zahl(n.Nutzbar), n.Bereich));
    }

    [Fact(DisplayName = "T-0823a Aufteilen: /24 für 50, 100, 10 und 2 Geräte = /26, /25, /28, /30 (größte zuerst); /48 hat 65.536 /64; falsche Eingaben mit Satz")]
    public void Aufteilen()
    {
        var t = IpNetz.Lesen("192.168.1.0/24").NachGeraeten([("A", 50), ("B", 100), ("C", 10), ("D", 2)]); Assert.Equal(["192.168.1.128/26", "192.168.1.0/25", "192.168.1.192/28", "192.168.1.208/30"], t.Select(x => x.Netz.ToString()));
        Assert.Throws<ArgumentException>(() => IpNetz.Lesen("192.168.1.0/25").NachGeraeten([("A", 100), ("B", 100)]));
        var (l, n) = IpNetz.Lesen("2001:db8::/48").Teilen(64, 3); Assert.Equal((UInt128)65536, n); Assert.Equal("2001:db8:0:2::/64", l[2].ToString());
        foreach (var s in new[] { "192.168.1.0", "192.168.1.300/24", "192.168.01.1/24", "1.2.3.4/33", "1.2.3.4 255.0.255.0", "fe80::1%3/64", "x/24" }) Assert.Throws<ArgumentException>(() => IpNetz.Lesen(s));
        Assert.Equal("0.0.0.0/0", IpNetz.Lesen("1.2.3.4/0").ToString()); Assert.Equal("::/0", IpNetz.Lesen("fd00::1/0").ToString());
    }

    [Fact(DisplayName = "T-0823a Netzplan prüfen: Beispiel ohne Befund; doppelte IP, Broadcast, DHCP, Gateway, Überschneidung, VLAN, Port, 100 m, Ring werden gefunden")]
    public void Netz_pruefen()
    {
        var b = Netzplan.Lesen(Netzplan.Beispiel()); Assert.Empty(Netzplan.Pruefen(b)); void Findet(Action<NpBuch> tu, string text) { var x = Netzplan.Lesen(Netzplan.Beispiel()); tu(x); Assert.Contains(Netzplan.Pruefen(x), f => f.Text.Contains(text)); }
        Findet(x => x.Geraete[3].Ip = "192.168.10.1", "doppelt vergeben"); Findet(x => x.Geraete[3].Ip = "192.168.10.255", "Broadcast"); Findet(x => x.Geraete[3].Ip = "192.168.10.150", "DHCP-Bereich"); Findet(x => x.Geraete[3].Ip = "10.9.9.9", "keinem Netz");
        Findet(x => x.Netze[0].Gateway = "192.168.11.1", "Gateway"); Findet(x => x.Netze[1].Cidr = "192.168.10.128/25", "überschneiden"); Findet(x => x.Netze[1].Vlan = 10, "VLAN 10 ist doppelt"); Findet(x => x.Netze[1].Vlan = 4095, "gibt es nicht"); Findet(x => x.Netze[0].Cidr6 = "fd00::/56", "/64");
        Findet(x => x.Kabel[1].VonPort = x.Kabel[2].VonPort, "doppelt belegt"); Findet(x => x.Kabel[1].Meter = 101, "bis 100 m"); Findet(x => { var s = Netzplan.NeuesGeraet(x, "Switch"); Netzplan.Verbinden(x, x.Geraete[1].Id, s.Id); Netzplan.Verbinden(x, x.Geraete[1].Id, s.Id); }, "Ring"); Findet(x => Netzplan.NeuesGeraet(x, "PC"), "nicht verbunden");
        Assert.Equal("192.168.10.3", Netzplan.FreieIp(b, b.Netze[0])); Assert.Equal("192.168.30.2", Netzplan.FreieIp(b, b.Netze[2]));
    }

    [Fact(DisplayName = "T-0823a PoE: 2 WLAN-Punkte (30 W), Kamera (15,4 W), Telefon (7 W) = 82,4 W; 80 W Budget reicht nicht; Versorgung geht durch das Patchfeld")]
    public void Poe()
    {
        var b = Netzplan.Lesen(Netzplan.Beispiel()); var p = Assert.Single(Netzplan.Poe(b)); Assert.Equal(82.4, p.Bedarf, 6); Assert.Equal(4, p.Verbraucher); Assert.True(p.Passt); b.Geraete[1].PoeBudget = 80; Assert.Contains(Netzplan.Pruefen(b), f => f.Text.Contains("PoE reicht nicht"));
        var x = new NpBuch(); var s = Netzplan.NeuesGeraet(x, "Switch"); s.PoeBudget = 15.4; var f = Netzplan.NeuesGeraet(x, "Patchfeld"); var k = Netzplan.NeuesGeraet(x, "Kamera"); Netzplan.Verbinden(x, s.Id, f.Id); var c = Netzplan.Verbinden(x, f.Id, k.Id);
        Assert.Null(Netzplan.PoeQuelle(x, k)); c.VonPort = 1; Assert.Same(s, Netzplan.PoeQuelle(x, k)); Assert.Empty(Netzplan.Pruefen(x)); k.PoeKlasse = 5; Assert.Contains(Netzplan.Pruefen(x), z => z.Text.Contains("nur bis Klasse 4"));
    }

    [Fact(DisplayName = "T-0823a Netzplan Dateien: Geräte-CSV hin und zurück, NetBox-Spalten, schlechte Zeilen gemeldet; Material 108 m + 10 % = 119 m; SVG und PDF; Freitext entschärft")]
    public void Netz_dateien()
    {
        var b = Netzplan.Lesen(Netzplan.Beispiel()); var neu = new NpBuch(); var (n, h) = Netzplan.GeraeteLesen(neu, Netzplan.GeraeteCsvText(b)); Assert.Equal(9, n); Assert.Empty(h); Assert.Equal(b.Geraete.Select(g => (g.Name, g.Art, g.Ip, g.Ports, g.PoeKlasse, g.PoeBudget)), neu.Geraete.Select(g => (g.Name, g.Art, g.Ip, g.Ports, g.PoeKlasse, g.PoeBudget)));
        var (m, f) = Netzplan.GeraeteLesen(neu, "name,role,site,primary_ip4\nsw-1,Access Switch,Halle,10.0.0.2/24\nsw-1,Switch,,\nx,PC,,10.0.0.999\n"); Assert.Equal(1, m); Assert.Equal(("Switch", "10.0.0.2", "Halle"), (neu.Geraete[^1].Art, neu.Geraete[^1].Ip, neu.Geraete[^1].Ort)); Assert.Equal(2, f.Count);
        var k = Netzplan.Material(b)[0]; Assert.Equal(("Kabel Cat 6A", 8, 119), (k.Art, k.Anzahl, k.Meter)); b.Geraete[0].Name = "<b>=A&B"; Assert.Contains("\"'=", Netzplan.GeraeteCsvText(new NpBuch { Geraete = [new() { Name = "=X", Ports = 1 }] }));
        var nr = Netzplan.Szene(b).Prims.OfType<Wissen.TimelineKit.PText>().Where(t => t.Size == 9).ToList(); Assert.All(nr, t => Assert.DoesNotContain(nr, o => o != t && Math.Abs(o.X - t.X) < 10 && Math.Abs(o.Y - t.Y) < 9)); // Portnummern überdecken sich nicht
        System.Xml.Linq.XDocument.Parse(Wissen.TimelineKit.ToSvg(Netzplan.Szene(b, true), "Netzplan")); Assert.Equal("%PDF"u8.ToArray(), File.ReadAllBytes(Netzplan.Pdf(b, Datei(".pdf")))[..4]);
        var o = Netzplan.Beispiel(); o["kabel"]![0]!["von"] = "weg"; Assert.Throws<BizDatenException>(() => Netzplan.Lesen(o));
    }

    [Fact(DisplayName = "T-0823a Netzplan KI: Sicht ohne Namen, Orte und Adressen; drei Kameras am Switch; Änderung an vorhandenen Geräten abgelehnt")]
    public void Netz_ki()
    {
        var o = Netzplan.Beispiel(); var s = Netzplan.Json(Netzplan.KiSicht(Netzplan.Lesen(o))).ToJsonString(); Assert.DoesNotContain("192.168", s); Assert.DoesNotContain("Keller", s); Assert.DoesNotContain("Eingang", s);
        var b = Netzplan.Lesen(o); var l = Netzplan.KiGeraete(b, new Dictionary<string, string> { ["art"] = "Kamera", ["anzahl"] = "3", ["verbinden"] = "ja" }); Assert.Equal(3, l.Count); Assert.All(l, g => Assert.Equal("Switch Keller", Netzplan.PoeQuelle(b, g)!.Name)); Assert.Null(Netzplan.KiPruefen(Netzplan.Lesen(o), Netzplan.Lesen(Netzplan.Json(b))));
        b.Geraete[0].Ip = "1.1.1.1"; Assert.NotNull(Netzplan.KiPruefen(Netzplan.Lesen(o), b)); Assert.Throws<ArgumentException>(() => Netzplan.KiGeraete(b, new Dictionary<string, string> { ["art"] = "Toaster" })); Assert.Throws<ArgumentException>(() => Netzplan.KiGeraete(b, new Dictionary<string, string> { ["art"] = "PC", ["anzahl"] = "500" }));
    }

    // ================================================================ Heimautomation

    static HsBaustein X(string art, string e = "", string w = "", double min = 0, string zeit = "", string bis = "", double? ueber = null, double? unter = null) => new() { Id = BizJson.NewId("x"), Art = art, Entity = e, Wert = w, Minuten = min, Zeit = zeit, Bis = bis, Ueber = ueber, Unter = unter };
    static HsBuch Heim(string modus, HsBaustein wenn, HsBaustein[] und, params HsBaustein[] dann)
    {
        var b = new HsBuch(); foreach (var (a, n) in new[] { ("light", "L"), ("binary_sensor", "M"), ("sensor", "T") }) Heimautomation.NeuesGeraet(b, a, n, "");
        b.Ablaeufe.Add(new() { Id = "a", Name = "A", Modus = modus, Wenn = [wenn], Und = [.. und], Dann = [.. dann] }); return b;
    }
    static void E(HsBuch b, string z, string e, string w) => b.Ereignisse.Add(new() { Zeit = z, Entity = e, Zustand = w });
    static string Spur(HsBuch b, string e = "light.l") => string.Join(" ", HeimProbelauf.Laufen(b).Spuren[e].Skip(1).Select(s => Heimautomation.Uhr(s.Sekunde) + s.Zustand));

    [Fact(DisplayName = "T-0823a Probelauf: Bewegung schaltet Licht, 5 Minuten später aus; „Neu beginnen“ verlängert, „Nicht doppelt starten“ nicht; Nachtfenster über Mitternacht")]
    public void Probelauf_modus()
    {
        HsBaustein[] dann = [X("schalten", "light.l", "ein"), X("warten", min: 5), X("schalten", "light.l", "aus")];
        foreach (var (modus, soll) in new[] { ("single", "20:00on 20:05off"), ("restart", "20:00on 20:08off") }) { var b = Heim(modus, X("zustand", "binary_sensor.m", "on"), [X("uhrzeit", zeit: "18:00", bis: "06:00")], dann); E(b, "12:00", "binary_sensor.m", "on"); E(b, "12:01", "binary_sensor.m", "off"); E(b, "20:00", "binary_sensor.m", "on"); E(b, "20:01", "binary_sensor.m", "off"); E(b, "20:03", "binary_sensor.m", "on"); Assert.Equal(soll, Spur(b)); Assert.Contains(HeimProbelauf.Laufen(b).Schritte, s => s.Sekunde == 43200 && s.Art == "nein"); }
        var q = Heim("queued", X("zustand", "binary_sensor.m", "on"), [], dann); E(q, "20:00", "binary_sensor.m", "on"); E(q, "20:01", "binary_sensor.m", "off"); E(q, "20:03", "binary_sensor.m", "on"); Assert.Equal("20:00on 20:05off 20:05on 20:10off", Spur(q));
    }

    [Fact(DisplayName = "T-0823a Probelauf: Grenzwert löst nur beim Überschreiten aus, „seit“ erst nach voller Zeit, Sonne mit Abstand, Wochentag, Endlosschleife wird abgebrochen")]
    public void Probelauf_regeln()
    {
        var z = Heim("single", X("zahl", "sensor.t", ueber: 25), [], X("schalten", "light.l", "um")); foreach (var (u, w) in new[] { ("10:00", "26"), ("11:00", "27"), ("12:00", "24"), ("13:00", "25.5") }) E(z, u, "sensor.t", w); Assert.Equal("10:00on 13:00off", Spur(z));
        var s = Heim("single", X("zustand", "binary_sensor.m", "on", 10), [], X("schalten", "light.l", "ein")); E(s, "10:00", "binary_sensor.m", "on"); E(s, "10:09", "binary_sensor.m", "off"); E(s, "11:00", "binary_sensor.m", "on"); Assert.Equal("11:10on", Spur(s));
        var tag = X("uhrzeit"); tag.Tage = ["sat", "sun"]; var o = Heim("single", X("sonne", w: "sunset", min: -45), [tag], X("schalten", "light.l", "ein")); o.Untergang = "18:30"; Assert.Equal("", Spur(o)); o.Wochentag = "sun"; Assert.Equal("17:45on", Spur(o));
        var l = Heim("single", X("zustand", "light.l"), [], X("schalten", "light.l", "um")); l.Ablaeufe[0].Modus = "parallel"; E(l, "01:00", "light.l", "on"); Assert.True(HeimProbelauf.Laufen(l).Abgebrochen);
    }

    [Fact(DisplayName = "T-0823a YAML: Beispiel hin und zurück ergibt dieselben Abläufe und denselben Probelauf; Zustände stehen in Anführungszeichen")]
    public void Yaml_rund()
    {
        var b = Heimautomation.Lesen(Heimautomation.Beispiel()); b.Ablaeufe[0].Name = "Flur: \"Licht\" # 1"; b.Ablaeufe[1].Aktiv = false; b.Ablaeufe[2].Dann.Add(X("melden")); b.Ablaeufe[2].Dann[^1].Text = "Kaffee – fertig"; var y = HeimYaml.Schreiben(b); Assert.Contains("to: \"on\"", y); Assert.Contains("triggers:", y);
        var n = Heimautomation.Lesen(Heimautomation.Json(b)); n.Ablaeufe.Clear(); var (z, h) = HeimYaml.Lesen(n, y); Assert.Equal(4, z); Assert.Empty(h); Assert.Equal(b.Ablaeufe.Select(a => (a.Name, a.Aktiv, a.Modus)), n.Ablaeufe.Select(a => (a.Name, a.Aktiv, a.Modus)));
        Assert.Equal(HeimProbelauf.Laufen(b).Schritte.Select(s => (s.Sekunde, s.Text)), HeimProbelauf.Laufen(n).Schritte.Select(s => (s.Sekunde, s.Text))); Assert.Equal((0, 4), (HeimYaml.Lesen(n, y).Neu, HeimYaml.Lesen(n, y).Hinweise.Count));
    }

    [Fact(DisplayName = "T-0823a YAML fremd: alte Schreibweise (platform, service) geht; Vorlagen, !secret, unbekannte Schlüssel und Geräte-Auslöser lassen den ganzen Ablauf aus, mit Grund")]
    public void Yaml_fremd()
    {
        var b = new HsBuch(); var (n, h) = HeimYaml.Lesen(b, """
            - id: '17'
              alias: Alt
              trigger:
                platform: state
                entity_id: binary_sensor.tuer, binary_sensor.fenster
                to: 'on'
                for: {minutes: 2}
              action:
                - service: light.turn_on
                  entity_id: light.flur
                  data: {brightness_pct: 40}
                - delay: 90
                - service: cover.close_cover
                  target: {entity_id: [cover.a, cover.b]}
            - alias: Vorlage
              triggers: [{trigger: time, at: "{{ x }}"}]
              actions: [{action: light.turn_on, target: {entity_id: light.x}}]
            - alias: Geheim
              triggers: [{trigger: time, at: !secret zeit}]
              actions: [{action: light.turn_on, target: {entity_id: light.x}}]
            - alias: Von
              triggers: [{trigger: state, entity_id: light.x, from: "on"}]
              actions: [{action: light.turn_on, target: {entity_id: light.x}}]
            - alias: Gerät
              triggers: [{trigger: device, device_id: abc}]
              actions: [{action: light.turn_on, target: {entity_id: light.x}}]
            """);
        Assert.Equal(1, n); Assert.Equal(4, h.Count); var a = b.Ablaeufe.Single(); Assert.Equal(2, a.Wenn.Count); Assert.Equal(2, a.Wenn[0].Minuten); Assert.Equal((40, 1.5, 4), (a.Dann[0].Ueber!.Value, a.Dann[1].Minuten, a.Dann.Count)); Assert.DoesNotContain(b.Geraete, g => g.Entity == "light.x");
        Assert.Contains("Zeile", Assert.Throws<InvalidDataException>(() => HeimYaml.Lesen(b, "a: [1")).Message);
    }

    [Theory(DisplayName = "T-0823a Verbindung: unverschlüsselt nur im eigenen Netz, sonst https oder mqtts; Zugangsdaten in der Adresse abgelehnt")]
    [InlineData("ha", "homeassistant.local:8123", true)] [InlineData("ha", "http://192.168.178.5:8123", true)] [InlineData("ha", "https://ha.example.org", true)] [InlineData("ha", "http://ha.example.org", false)] [InlineData("ha", "http://8.8.8.8", false)] [InlineData("ha", "http://u:p@nas", false)] [InlineData("ha", "file:///c:/x", false)]
    [InlineData("ha", "http://192.168.1.1.example.org", false)] [InlineData("mqtt", "nas", true)] [InlineData("mqtt", "mqtts://broker.example.org", true)] [InlineData("mqtt", "mqtt://broker.example.org", false)] [InlineData("ha", "http://[fd00::5]:8123", true)]
    public void Verbindung(string art, string adresse, bool ok) { var b = new HsBuch { Verbindung = art, Adresse = adresse }; if (ok) Assert.True(Heimautomation.Ziel(b).Adresse.Port > 0); else Assert.Throws<ArgumentException>(() => Heimautomation.Ziel(b)); }

    [Fact(DisplayName = "T-0823a Heim KI: Sicht ohne Namen, Kennungen, Zustände, Adresse; neuer Ablauf ist aus; Türschloss, unklares Gerät und Fremdänderung abgelehnt")]
    public void Heim_ki()
    {
        var o = Heimautomation.Beispiel(); o["adresse"] = "192.168.178.5"; var s = Heimautomation.Json(Heimautomation.KiSicht(Heimautomation.Lesen(o))).ToJsonString(); foreach (var w in new[] { "Flur", "flur", "Wohnzimmer", "192.168", "Kaffee" }) Assert.DoesNotContain(w, s);
        var b = Heimautomation.Lesen(o); HsAblauf K(string dann, string aus = "sonnenuntergang", string wert = "") => Heimautomation.KiAblauf(b, new Dictionary<string, string> { ["ausloeser"] = aus, ["wert"] = wert, ["dann_geraet"] = dann, ["aktion"] = "ein" });
        var a = K("Stehlampe"); Assert.False(a.Aktiv); Assert.Equal("light.stehlampe", a.Dann[0].Entity); Assert.Null(Heimautomation.KiPruefen(Heimautomation.Lesen(o), Heimautomation.Lesen(Heimautomation.Json(b)))); b.Ablaeufe.Remove(a);
        Assert.Equal("22:00", K("Licht im Flur".Replace(" im", ""), "zeit", "22:00 Uhr").Wenn[0].Zeit); Assert.Throws<ArgumentException>(() => K("Licht")); Assert.Throws<ArgumentException>(() => K("Sauna")); Heimautomation.NeuesGeraet(b, "lock", "Schloss", ""); Assert.Contains("selbst", Assert.Throws<ArgumentException>(() => K("Schloss")).Message);
        Assert.NotNull(Heimautomation.KiPruefen(Heimautomation.Lesen(o), b)); Assert.Equal((1, 1), Heimautomation.Uebernehmen(b, [new("light.neu", "on", "Neu", ""), new("light.stehlampe", "on", "", ""), new("zone.home", "0", "", ""), new("../x", "1", "", "")]));
    }

    // ================================================================ Fachaktionen

    static string Lauf(string studio, string prompt, string datei)
    {
        var all = PromptAction.PromptActions.CreateDefault(); var ad = all.Single(a => a.StudioId == studio); Assert.False(ad.CanPerformSideEffect); Assert.Equal(PromptAction.SideEffectClass.None, ad.Effect);
        var root = Directory.CreateTempSubdirectory("t0823a-adapter-").FullName;
        try
        {
            var core = new TrendoCore(Path.Combine(root, "daten"), new InMemorySecretStore(), offline: true); var project = core.Projects.Create("probe", "Probe").Id;
            var ctx = new PromptAction.StudioExecutionContext(project, Principal.LocalOwner, CancellationToken.None, PromptAction.ResourceBudget.Default); var wf = new PromptAction.StudioWorkflow(core, all);
            var done = wf.Los(project, wf.Start(new PromptAction.StudioPromptRequest("t0823a-1", project, studio, prompt, [], "de", null, PromptAction.PrivacyMode.Local, new PromptAction.Provenance("test", null, null)), ctx).RunId, ctx);
            Assert.True(done.Status == PromptAction.RunStatus.Verified, done.Status + ": " + string.Join(" | ", done.Errors.Concat(done.Warnings).Concat(done.QaResults.Select(q => q.Detail))));
            return File.ReadAllText(core.Projects.ResolveInProject(project, done.Artifacts.Single(a => a.RelativePath.EndsWith(datei, StringComparison.Ordinal)).RelativePath));
        }
        finally { Directory.Delete(root, true); }
    }
    static IReadOnlyList<PromptAction.ValidationFinding> Funde(string studio, params (string, string)[] f) => PromptAction.PromptActions.CreateDefault().Single(a => a.StudioId == studio).Validate(f.ToDictionary(x => x.Item1, x => x.Item2));

    [Fact(DisplayName = "T-0823a STUDIO-SMARTHOME-01 Adapter: Ablauf als YAML, ausgeschaltet, schaltet nichts; Türschloss und falsche Uhrzeit werden abgelehnt")]
    public void Adapter_heim()
    {
        var y = Lauf("STUDIO-SMARTHOME-01", "Zeit: 22:00\nKennung: light.flur\nAktion: aus", "ablauf.yaml"); Assert.Contains("light.flur", y); Assert.Contains("light.turn_off", y); Assert.Contains("22:00", y); Assert.Contains("initial_state: false", y);
        Assert.NotEmpty(Funde("STUDIO-SMARTHOME-01", ("zeit", "22:00"), ("kennung", "lock.haustuer"), ("aktion", "ein"))); Assert.NotEmpty(Funde("STUDIO-SMARTHOME-01", ("zeit", "25:00"), ("kennung", "light.flur"), ("aktion", "ein")));
    }

    [Fact(DisplayName = "T-0823a STUDIO-HEATING-01 Adapter: Raum überschlagen – Lüften von Hand 20 m² × 2,5 m × 0,5 × 0,34 × 32 K = 272 W; Quellen und Überschlag-Hinweis stehen in der Datei; -60 °C wird abgelehnt")]
    public void Adapter_heizung()
    {
        var m = Lauf("STUDIO-HEATING-01", "Fläche: 20\nAußen: -12\nInnen: 20\nHöhe: 2,5\nAußenwand: 12\nFenster: 3\nBaujahr: 1975", "heizlast.md"); Assert.Contains("Lüften: 272 W", m); Assert.Contains("1969–1978", m); Assert.Contains("BAnz", m); Assert.Contains(Heizung.Hinweis, m);
        Assert.NotEmpty(Funde("STUDIO-HEATING-01", ("flaeche", "20"), ("aussen", "-60"))); Assert.NotEmpty(Funde("STUDIO-HEATING-01", ("flaeche", "abc"), ("aussen", "-12")));
    }

    [Fact(DisplayName = "T-0823a STUDIO-NETPLAN-01 Adapter: /24 in vier /26 mit 62 nutzbaren Adressen; kürzeres Präfix und falsches Netz werden abgelehnt")]
    public void Adapter_netz()
    {
        var z = Lauf("STUDIO-NETPLAN-01", "Netz: 192.168.10.0/24\nPräfix: 26", "teilnetze.csv").Split('\n', StringSplitOptions.RemoveEmptyEntries); Assert.Equal(5, z.Length); Assert.Equal("192.168.10.192/26;255.255.255.192;192.168.10.193;192.168.10.254;62", z[4].Trim().Replace("\"", ""));
        Assert.NotEmpty(Funde("STUDIO-NETPLAN-01", ("netz", "192.168.10.0/24"), ("praefix", "20"))); Assert.NotEmpty(Funde("STUDIO-NETPLAN-01", ("netz", "300.1.1.0/24"), ("praefix", "26")));
    }
}
