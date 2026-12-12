using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json.Nodes;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Cad;
using Trendo.Core.PromptAction;
using Trendo.Core.Technik.Holz;
using Trendo.Core.Technik.Mcu;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0823b: Fachkern „Werkstatt &amp; Holzbau“. Sollwerte stehen als von Hand gerechnete Zahlen im Test, nicht als Formel des Programms.</summary>
public class T0823b_Holz(ITestOutputHelper log)
{
    static HolzProjekt Leer(double kerf = 3, double rand = 0) => new() { Saegeblatt = kerf, Besaeumen = rand };
    static HolzTeil T(string n, double l, double b, int z = 1, string faser = "egal") => new() { Id = n, Name = n, L = l, B = b, D = 18, Anzahl = z, Material = "M", Faser = faser };
    static HolzLager L(double l, double b, int z = 0, decimal preis = 0, bool rest = false, string id = "p1") => new() { Id = id, Name = id, L = l, B = b, D = 18, Material = "m", Anzahl = z, Preis = preis, Rest = rest };
    static ZuschnittPlan Gut(HolzProjekt p) { var r = Saege.Rechnen(p); Assert.Empty(r.Fehlend); Assert.Empty(Saege.Pruefen(p, r)); return r; }

    [Fact]
    public void Saegeblatt_zaehlt_zwischen_den_teilen()
    {
        // 2 × 500 + 3 mm Blatt = 1003: auf 1003 passt es genau, auf 1002 nicht
        var p = Leer(); p.Teile.Add(T("a", 500, 400, 2, "laengs")); p.Lager.Add(L(1003, 400)); Assert.Single(Gut(p).Tafeln);
        p.Lager[0].L = 1002; Assert.Equal(2, Gut(p).Tafeln.Count);
    }

    [Fact]
    public void Besaeumen_nimmt_beide_raender()
    {
        // 1000 − 2 × 10 = 980 nutzbar
        var p = Leer(3, 10); p.Teile.Add(T("a", 980, 480)); p.Lager.Add(L(1000, 500)); var s = Gut(p).Tafeln[0].Stuecke[0]; Assert.Equal((10, 10), (s.X, s.Y));
        p.Teile[0].L = 981; Assert.Contains("passt auf keine", Saege.Rechnen(p).Fehlend[0]);
    }

    [Fact]
    public void Maserung_wird_eingehalten()
    {
        var p = Leer(); p.Teile.Add(T("a", 300, 900, 1, "laengs")); p.Lager.Add(L(1000, 500)); Assert.Single(Saege.Rechnen(p).Fehlend); // 900 quer zur 500 breiten Platte geht nicht
        p.Teile[0].Faser = "quer"; var s = Gut(p).Tafeln[0].Stuecke[0]; Assert.Equal((900, 300), (s.W, s.H));
        p.Teile[0].Faser = "egal"; Assert.True(Gut(p).Tafeln[0].Stuecke[0].Gedreht);
    }

    [Fact]
    public void Leisten_best_moeglich()
    {
        // 2500er Stange, Enden 0, Blatt 3: 1500+900 = 2403 · 1200+1200 = 2403 → 2 Stangen
        var p = Leer(); foreach (var (n, l, z) in new[] { ("a", 1500, 1), ("b", 900, 1), ("c", 1200, 2) }) { var t = T(n, l, 40, z); t.Art = "leiste"; p.Teile.Add(t); }
        var la = L(2500, 40); la.Art = "leiste"; p.Lager.Add(la); var r = Gut(p); Assert.Equal(2, r.Tafeln.Count); Assert.Equal(94, r.Tafeln[0].Reste[0].W, 3); // 2500 − 2403 = 97, der Schnitt zum Rest kostet noch ein Blatt: 94
    }

    [Fact]
    public void Reststuecke_zuerst_und_ins_lager()
    {
        var p = Leer(); p.Teile.Add(T("a", 400, 300)); p.Lager.Add(L(2500, 1250, 2, 50)); p.Lager.Add(L(600, 500, 1, 0, true, "rest"));
        var r = Gut(p); Assert.True(Assert.Single(r.Tafeln).Lager.Rest); Assert.DoesNotContain(Verbinden.Einkauf(p, r), z => z.Art == "Platte");
        var n = Saege.ResteInsLager(p, r); Assert.Equal(n, p.Lager.Count(l => l.Rest)); Assert.DoesNotContain(p.Lager, l => l.Id == "rest"); Assert.Equal(2, p.Lager.Single(l => l.Id == "p1").Anzahl); Assert.Null(Holz.Problem(p));
    }

    [Fact]
    public void Vorrat_reicht_nicht_wird_gesagt()
    {
        var p = Leer(); p.Teile.Add(T("a", 900, 450, 3)); p.Lager.Add(L(1000, 500, 2)); var r = Saege.Rechnen(p);
        Assert.Contains("1 Stück ohne Platz", Assert.Single(r.Fehlend)); Assert.Contains(Saege.Pruefen(p, r), x => x.Contains("2 von 3"));
    }

    /// <summary>Der Prüfer muss falsche Pläne erkennen – sonst wäre jede grüne Prüfung wertlos.</summary>
    [Fact]
    public void Pruefer_erkennt_falsche_plaene()
    {
        var p = Leer(); p.Teile.Add(T("a", 400, 200, 2)); var l = L(1000, 1000); p.Lager.Add(l);
        ZuschnittPlan Pl(params (double X, double Y, double W, double H)[] s) => new([new(l, [.. s.Select(q => new PlanStueck("a", "a", q.X, q.Y, q.W, q.H, false))], [])], []);
        Assert.Empty(Saege.Pruefen(p, Pl((0, 0, 400, 200), (403, 0, 400, 200))));
        Assert.Contains(Saege.Pruefen(p, Pl((0, 0, 400, 200), (399, 0, 400, 200))), x => x.Contains("überlappen"));
        Assert.Contains(Saege.Pruefen(p, Pl((0, 0, 400, 200), (402, 0, 400, 200))), x => x.Contains("sägbar")); // nur 2 mm für ein 3-mm-Blatt
        Assert.Contains(Saege.Pruefen(p, Pl((0, 0, 400, 200), (700, 0, 400, 200))), x => x.Contains("ragt"));
        Assert.Contains(Saege.Pruefen(p, Pl((0, 0, 400, 200))), x => x.Contains("1 von 2"));
        Assert.Contains(Saege.Pruefen(p, Pl((0, 0, 400, 200), (403, 0, 390, 200))), x => x.Contains("falsches Maß"));
        // Windrad aus fünf Teilen: ohne Überlappung, aber mit keinem durchgehenden Schnitt teilbar
        var w = Leer(0); w.Teile.Add(T("a", 600, 300, 4)); w.Teile.Add(T("m", 300, 300)); var wl = L(900, 900); w.Lager.Add(wl);
        var rad = new ZuschnittPlan([new(wl, [new("a", "a", 0, 0, 600, 300, false), new("a", "a", 600, 0, 300, 600, true), new("a", "a", 300, 600, 600, 300, false), new("a", "a", 0, 300, 300, 600, true), new("m", "m", 300, 300, 300, 300, false)], [])], []);
        Assert.Contains("sägbar", Assert.Single(Saege.Pruefen(w, rad)));
    }

    [Fact]
    public void Zufallsplaene_sind_immer_saegbar()
    {
        var z = new Random(823); long max = 0;
        for (var i = 0; i < 150; i++)
        {
            var p = Leer(z.Next(0, 5), z.Next(0, 2) * 10); for (var k = 0; k < z.Next(1, 14); k++) p.Teile.Add(T("t" + k, z.Next(60, 1200), z.Next(40, 1100), z.Next(1, 6), Holz.Fasern[z.Next(3)]));
            p.Lager.Add(L(2500, 1250, 0, 60)); if (i % 3 == 0) p.Lager.Add(L(1250, 1250, 0, 35, false, "halb")); if (i % 4 == 0) p.Lager.Add(L(700, 500, 2, 0, true, "rest"));
            var sw = Stopwatch.StartNew(); var r = Saege.Rechnen(p); max = Math.Max(max, sw.ElapsedMilliseconds);
            if (r.Fehlend.Count == 0) Assert.Empty(Saege.Pruefen(p, r)); else Assert.All(r.Fehlend, f => Assert.Contains("passt auf keine", f));
            foreach (var t in r.Tafeln) foreach (var rest in t.Reste) Assert.DoesNotContain(t.Stuecke, s => s.X < rest.X + rest.W - .01 && rest.X < s.X + s.W - .01 && s.Y < rest.Y + rest.H - .01 && rest.Y < s.Y + s.H - .01);
        }
        log.WriteLine($"150 Zufallspläne, längster {max} ms");
    }

    [Fact]
    public void Messung_grosser_plan()
    {
        var z = new Random(1); var p = Leer(3.2, 10); for (var k = 0; k < 120; k++) p.Teile.Add(T("t" + k, z.Next(100, 900), z.Next(80, 600), 5)); p.Lager.Add(L(2800, 2070, 0, 60)); // 600 Stücke = Höchstmenge
        // T-0826f: gemessene Rechenzeit, Grenze 8 s wie bisher × Lastfaktor
        ZuschnittPlan? r = null; var m = Lastmessung.Measure(() => r = Gut(p), parallel: false); log.WriteLine($"600 Stücke: {r!.Tafeln.Count} Tafeln, Nutzung {r.Nutzung:P1}");
        Lastmessung.Below(log, "Zuschnittplan 600 Stücke", m, 8000); Assert.True(r.Nutzung > 0.7);
    }

    [Fact]
    public void Regal_masse_von_hand()
    {
        var p = new HolzProjekt(); Holz.Anfuegen(p, "regal", 800, 1800, 300, 18, 3, "Fichte");
        var seite = p.Teile.Single(t => t.Name == "Seite"); var boden = p.Teile.Single(t => t.Name == "Boden");
        Assert.Equal((2, 1800.0, 300.0), (seite.Anzahl, seite.L, seite.B)); Assert.Equal((5, 764.0, 300.0), (boden.Anzahl, boden.L, boden.B)); // 800 − 2 × 18
        Assert.Equal((800, 300, 1800), Holz.Aussen(p)); Assert.Equal(7.42, Holz.KantenMeter(p), 6); // 2 × 1,8 + 5 × 0,764
        Assert.Empty(Saege.Pruefen(p, Saege.Rechnen(p)));
    }

    [Theory]
    [InlineData("regal", 900, 2000, 350, 18, 4)]
    [InlineData("tisch", 1400, 750, 800, 27, 0)]
    [InlineData("kasten", 600, 350, 400, 18, 0)]
    public void Vorlagen_passen_zusammen(string art, double b, double h, double t, double d, int n)
    {
        var p = new HolzProjekt(); Holz.Anfuegen(p, art, b, h, t, d, n, "Holz"); Assert.Equal((b, t, h), Holz.Aussen(p));
        var a = Holz.Aufbau(p); Assert.DoesNotContain(a, x => x.Frei);
        for (var i = 0; i < a.Count; i++) for (var k = i + 1; k < a.Count; k++) // keine zwei Teile stecken ineinander
            { var u = a[i]; var v = a[k]; Assert.False(u.X < v.X + v.Dx - .2 && v.X < u.X + u.Dx - .2 && u.Y < v.Y + v.Dy - .2 && v.Y < u.Y + u.Dy - .2 && u.Z < v.Z + v.Dz - .2 && v.Z < u.Z + u.Dz - .2, $"{u.Teil.Name}/{v.Teil.Name}"); }
        Assert.Empty(Saege.Pruefen(p, Saege.Rechnen(p))); var netz = Holz.Netz(p); Assert.True(netz.Triangles >= a.Count * 12); Assert.Equal((a.Min(x => x.X) / 10, a.Max(x => x.X + x.Dx) / 10, a.Max(x => x.Z + x.Dz) / 10), (netz.V.Min(v => v.X), Math.Round(netz.V.Max(v => v.X), 6), Math.Round(netz.V.Max(v => v.Z), 6)));
        var vorher = Holz.Json(p).ToJsonString(); Holz.Anfuegen(p, art, b, h, t, d, n, "Holz"); Assert.Equal(art[..1].ToUpperInvariant() + art[1..] + " 2", p.Teile[^1].Gruppe); Assert.NotEqual(vorher, Holz.Json(p).ToJsonString());
    }

    [Fact]
    public void Kante_verkleinert_zuschnitt()
    {
        var p = new HolzProjekt { KantenDicke = 2 }; var t = T("a", 800, 300); t.KanteL1 = t.KanteL2 = t.KanteB1 = true; Assert.Equal((798, 296), Holz.Zuschnitt(p, t));
        p.Teile.Add(t); Assert.Equal(1.9, Holz.KantenMeter(p), 6); // 2 × 0,8 + 0,3
    }

    [Fact]
    public void Bohrmasse_von_hand()
    {
        var p = new HolzProjekt(); p.Teile.Add(T("s", 1800, 300)); p.Teile.Add(T("b", 764, 300)); var v = new HolzVerbindung { TeilA = "s", TeilB = "b" };
        var d = Verbinden.Rechnen(p, v); // 18 mm: 6 bis 9 mm → 8 × 40; Fläche 18 − 3 = 15; Stirn 40 + 2 − 15 = 27
        Assert.Equal(("Holzdübel 8 × 40 mm", 15.0, 27.0), (d.Mittel, d.TiefeFlaeche, d.TiefeStirn)); Assert.Equal([40, 150, 260], d.Positionen); Assert.Empty(d.Warnungen); // 220 frei, 2 Felder zu 110
        v.D = 10; Assert.Contains("reißen", Assert.Single(Verbinden.Rechnen(p, v).Warnungen));
        v = new() { Art = "schraube", TeilA = "s", TeilB = "b", D = 5, Kern = 3, Laenge = 50 }; var s = Verbinden.Rechnen(p, v); Assert.Equal((2.1, 32.0), (s.BohrerStirn, s.TiefeStirn)); // 70 % von 3; 50 − 18
        v.Hartholz = true; Assert.Equal(2.7, Verbinden.Rechnen(p, v).BohrerStirn); // 90 % von 3
        v.Laenge = 20; Assert.Contains(Verbinden.Rechnen(p, v).Warnungen, x => x.Contains("zu kurz"));
    }

    [Fact]
    public void Einkauf_summe_von_hand()
    {
        var p = new HolzProjekt { DuebelPreis = 0.10m, KantenPreis = 1 }; Holz.Anfuegen(p, "regal", 800, 1800, 300, 18, 3, "Fichte"); p.Lager[0].Preis = 40; p.Beschlaege.Add(new() { Id = "w", Name = "Wandwinkel", Anzahl = 2, Preis = 1.5m });
        var e = Verbinden.Einkauf(p, Saege.Rechnen(p)); // 1 Platte 40 · Kante 7,42 × 1,1 = 8,162 → 8,2 m · 10 Stöße × 3 Dübel = 30 → 3,00 · Winkel 3,00
        Assert.Equal("30 Stück", e.Single(x => x.Was.StartsWith("Holzdübel")).Menge); Assert.Equal(54.20m, e.Sum(x => x.Preis));
    }

    [Fact]
    public void Csv_hin_und_zurueck()
    {
        var p = Holz.Lesen(Holz.Vorlage("kasten")); p.Teile[0].Name = "=Formel;\"x\""; p.Teile[0].L = 123.5; var csv = Holz.Csv(p); Assert.Contains("\"'=Formel", csv);
        var r = Holz.CsvLesen(csv); Assert.Equal(p.Teile.Select(t => (t.Name, t.Anzahl, t.L, t.B, t.D, t.Material, t.Art, t.Faser, t.KanteL1, t.Gruppe)), r.Select(t => (t.Name, t.Anzahl, t.L, t.B, t.D, t.Material, t.Art, t.Faser, t.KanteL1, t.Gruppe)));
        Assert.Equal((2, 500.0), (Holz.CsvLesen("Length,Width,Thickness,Qty,Label\n500,300,18,2,Panel")[0].Anzahl, Holz.CsvLesen("Length,Width,Thickness,Qty,Label\n500,300,18,2,Panel")[0].L));
        Assert.Contains("Zeile 3", Assert.Throws<InvalidDataException>(() => Holz.CsvLesen("Name;Länge;Breite;Dicke\na;1;1;1\nb;x;1;1")).Message);
        Assert.Throws<InvalidDataException>(() => Holz.CsvLesen("a;b\n1;2"));
    }

    [Fact]
    public void Dxf_wird_vom_cad_leser_verstanden()
    {
        var p = Holz.Lesen(Holz.Vorlage("regal")); var plan = Saege.Rechnen(p); var r = CadDxf.Parse(Holz.Dxf(p, plan)); Assert.Empty(r.Skipped);
        var t = Holz.Dxf(p, plan); Assert.Equal(7, t.Split("\r\nTEXT\r\n8\r\n").Length - 1 - plan.Tafeln.Count); Assert.Contains("$INSUNITS\r\n70\r\n4\r\n", t);
    }

    [Fact]
    public void Pdf_und_kaputte_daten()
    {
        foreach (var (id, _) in Holz.Moebel) { var p = Holz.Lesen(Holz.Vorlage(id)); Assert.Equal("%PDF"u8.ToArray(), Holz.Pdf(p, Saege.Rechnen(p))[..4]); }
        Assert.Throws<BizDatenException>(() => Holz.Lesen(JsonNode.Parse("{\"teile\":null}"))); Assert.Throws<BizDatenException>(() => Holz.Lesen(JsonNode.Parse("{\"saegeblatt\":-1}")));
        Assert.Throws<BizDatenException>(() => Holz.Lesen(JsonNode.Parse("{\"teile\":[{\"name\":\"a\",\"l\":0,\"b\":1,\"d\":1}]}")));
        Assert.Throws<ArgumentException>(() => Holz.Anfuegen(new(), "regal", double.NaN, 1, 1, 18, 1, ""));
    }

    [Fact]
    public void Adapter_stueckliste()
    {
        var ad = PromptActions.CreateDefault().Single(a => a.StudioId == "STUDIO-WOODWORK-01"); Assert.False(ad.CanPerformSideEffect);
        Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["art"] = "rakete", ["breite"] = "800", ["hoehe"] = "1800", ["tiefe"] = "300" }));
        var teile = Holz.CsvLesen(T0823bAdapterLauf.Datei("STUDIO-WOODWORK-01", "Art: Regal\nBreite: 800\nHöhe: 1800\nTiefe: 300\nBöden: 2", "stueckliste.csv"));
        // Seiten laufen durch: innen 800 − 2 × 18 = 764
        Assert.Equal(2, teile.Where(t => t.L == 1800).Sum(t => t.Anzahl)); Assert.Equal(4, teile.Where(t => t.L == 764).Sum(t => t.Anzahl));
    }
}

/// <summary>T-0823b: Fachkern „Mikrocontroller“. Kein echtes Board, kein echter Anschluss.</summary>
public class T0823b_Mcu(ITestOutputHelper log)
{
    static McuProjekt P(string board, params (string Art, string Rolle, string Pin)[] t)
    {
        var p = new McuProjekt { Board = board }; foreach (var x in t) { var n = Mcu.Hinzu(p, x.Art); n.Pins[x.Rolle] = x.Pin; } return p;
    }
    static List<string> F(McuProjekt p) => [.. Mcu.Pruefen(p).Where(x => x.Fehler).Select(x => x.Text)];
    static List<string> W(McuProjekt p) => [.. Mcu.Pruefen(p).Where(x => !x.Fehler).Select(x => x.Text)];

    [Fact]
    public void Boards_sind_vollstaendig()
    {
        (int L, int R, int G)[] soll = [(14, 18, 20), (15, 15, 22), (19, 19, 32), (20, 20, 26)]; // Stifte links/rechts und GPIO laut Herstellerunterlagen
        Assert.Equal(soll, McuBoards.Alle.Select(b => (b.Links.Length, b.Rechts.Length, b.Pins.Count())));
        foreach (var b in McuBoards.Alle) { var ids = b.Links.Concat(b.Rechts).Select(p => p.Id).ToList(); Assert.Equal(ids.Count, ids.Distinct().Count()); Assert.NotEmpty(b.Quellen); foreach (var k in new[] { PinKann.Sda, PinKann.Scl, PinKann.Mosi, PinKann.Miso, PinKann.Sck }) Assert.Single(b.Pins, p => (p.Kann & k) != 0); }
        Assert.Equal(["D3", "D5", "D6", "D9", "D10", "D11"], McuBoards.Von("uno").Pins.Where(p => (p.Kann & PinKann.Pwm) != 0).Select(p => p.Id).OrderBy(x => int.Parse(x[1..])));
    }

    [Fact]
    public void Konflikte_werden_gefunden()
    {
        Assert.Contains("doppelt belegt", Assert.Single(F(P("uno", ("led", "Signal", "D7"), ("taster", "Signal", "D7")))));
        Assert.Contains("nur ein Eingang", Assert.Single(F(P("esp32", ("led", "Signal", "GPIO34")))));
        Assert.Contains("Pull-up", Assert.Single(F(P("esp32", ("taster", "Signal", "GPIO35")))));
        Assert.Contains("Flash", Assert.Single(F(P("esp32", ("led", "Signal", "GPIO6")))));
        Assert.Contains("kein PWM", Assert.Single(F(P("uno", ("led-dimmbar", "Signal", "D4")))));
        Assert.Contains("analogen Werte", Assert.Single(F(P("uno", ("poti", "Signal", "D4")))));
        Assert.Contains("nur ein analoger", Assert.Single(F(P("nano", ("led", "Signal", "A6"))))); Assert.Empty(F(P("nano", ("poti", "Signal", "A6"))));
        Assert.Contains("Boot-Pin", Assert.Single(W(P("esp32", ("led", "Signal", "GPIO12"))))); Assert.Contains("Seriell", Assert.Single(W(P("uno", ("led", "Signal", "D1")))));
        Assert.Contains("gibt es auf dem", Assert.Single(F(P("pico", ("led", "Signal", "D4"))))); Assert.Contains("keinen Pin", Assert.Single(F(P("uno", ("led", "Signal", "")))));
        var a = P("esp32", ("poti", "Signal", "GPIO4")); Assert.Empty(F(a)); a.Wlan = true; Assert.Contains("ADC2", Assert.Single(F(a)));
    }

    [Fact]
    public void Spannung_und_strom()
    {
        Assert.Empty(F(P("uno", ("ultraschall", "Echo", "D8")))); Assert.Contains("liefert 5 V", Assert.Single(F(P("pico", ("ultraschall", "Echo", "GP8")))));
        Assert.Equal(3, F(P("uno", ("sd", "CS", "D10"))).Count(x => x.Contains("verträgt 3,3 V"))); Assert.Empty(F(P("esp32", ("sd", "CS", "GPIO27"))));
        var p = P("uno", ("led", "Signal", "D7")); var b = McuBoards.Von("uno"); Assert.Equal(13.6, Mcu.Strom(b, p.Teile[0]), 1); // (5 − 2) ÷ 220
        p.Teile[0].Ohm = 150; Assert.Equal(20, Mcu.Strom(b, p.Teile[0]), 6); Assert.Empty(F(p)); // genau an der Grenze
        p.Teile[0].Ohm = 100; Assert.Contains("30 mA", Assert.Single(F(p)));
        var q = new McuProjekt { Board = "pico" }; for (var i = 0; i < 5; i++) Mcu.Hinzu(q, "ausgang").Ma = 10; Assert.Empty(F(q)); Mcu.Hinzu(q, "ausgang").Ma = 10; Assert.Contains("60 mA", Assert.Single(F(q))); // Grenze 50
    }

    [Fact]
    public void Bus_darf_geteilt_werden()
    {
        var p = new McuProjekt(); Mcu.Hinzu(p, "i2c").Adresse = "0x3C"; Mcu.Hinzu(p, "i2c").Adresse = "0x76"; Assert.Empty(F(p)); p.Teile[1].Adresse = "0x3c"; Assert.Contains("Gleiche I2C-Adresse", Assert.Single(F(p)));
        p.Teile[1].Pins["SDA"] = "D7"; Assert.Contains(F(p), x => x.Contains("Das ist A4"));
    }

    [Fact]
    public void Automatische_pins_ohne_konflikt()
    {
        foreach (var b in McuBoards.Alle)
        {
            var p = new McuProjekt { Board = b.Id }; foreach (var a in Mcu.Arten.Where(a => a.Id is not ("sd" or "ultraschall"))) Mcu.Hinzu(p, a.Id);
            Assert.Empty(Mcu.Pruefen(p)); Assert.Null(Mcu.Problem(p)); Assert.Contains("void loop()", Mcu.Sketch(p));
            foreach (var z in McuBoards.Alle) { var q = BizJson.Clone(p); Mcu.BoardWechseln(q, z.Id); Assert.DoesNotContain(Mcu.Pruefen(q), x => x.Text.Contains("doppelt") || x.Text.Contains("keinen Pin")); }
        }
    }

    [Theory]
    [InlineData("const char* ssid = \"MeinNetz\";", "MeinNetz")]
    [InlineData("char password[] = \"geheim123\";", "geheim123")]
    [InlineData("#define WIFI_PASS \"geheim123\"", "geheim123")]
    [InlineData("#define SECRET_PASS \"geheim123\"", "geheim123")]
    [InlineData("WiFi.begin(\"MeinNetz\", \"geheim123\");", "MeinNetz|geheim123")]
    [InlineData("wifiMulti.addAP(\"MeinNetz\", \"geheim123\");", "MeinNetz|geheim123")]
    [InlineData("client.connect(\"esp\", \"nutzer9\", \"geheim123\");", "nutzer9|geheim123")]
    [InlineData("String apiKey = \"abc987\";", "abc987")]
    [InlineData("String pass(\"geheim123\");", "geheim123")]
    [InlineData("const char* password = \"geheim1", "geheim1")]
    [InlineData("// Passwort: geheim123", "geheim123")]
    [InlineData("String u = \"http://nutzer9:geheim123@box/x?token=abc987\";", "nutzer9|geheim123|abc987")]
    public void Zugangsdaten_verschwinden(string code, string geheim)
    {
        var (s, n) = McuGeheim.Saeubern(code); Assert.True(n > 0); foreach (var g in geheim.Split('|')) Assert.DoesNotContain(g, s); Assert.Equal((s, 0), McuGeheim.Saeubern(s));
    }

    [Theory]
    [InlineData("Serial.println(\"Passwort falsch\");")]
    [InlineData("const char* compass = \"Nord\";")]
    [InlineData("Serial.begin(9600); // Monitor")]
    [InlineData("char* pass = puffer;")]
    [InlineData("lcd.begin(\"x\");")]
    [InlineData("http.begin(basis + \"/x?pass=\" + pass + \"&token=\" + token);")]
    public void Normaler_code_bleibt(string code) => Assert.Equal((code, 0), McuGeheim.Saeubern(code));

    [Fact]
    public void Beispiele_bleiben_unveraendert() => Assert.All(Mcu.Beispiele, b => Assert.Equal((b.Code, 0), McuGeheim.Saeubern(b.Code)));

    [Fact]
    public void Arduino_ordner_hin_und_zurueck()
    {
        var dir = Directory.CreateTempSubdirectory("t0823b-").FullName;
        try
        {
            var p = Mcu.Lesen(Mcu.BeispielEsp()); p.Notiz = "privat77"; p.Code = "WiFi.begin(\"MeinNetz\", \"geheim123\");\n"; var ziel = Path.Combine(dir, "Nacht Licht ü.ino");
            var ziele = Mcu.OrdnerZiele(p, ziel).Order().ToList(); /* T-0823k: danach bleibt die vorhandene arduino_secrets.h stehen */ var ino = Mcu.OrdnerSchreiben(p, ziel); Assert.Equal(Path.Combine(dir, "Nacht_Licht_ue", "Nacht_Licht_ue.ino"), ino);
            Assert.Equal(ziele, Directory.GetFiles(Path.GetDirectoryName(ino)!).Order()); foreach (var f in Directory.GetFiles(Path.GetDirectoryName(ino)!)) { var t = File.ReadAllText(f); Assert.DoesNotContain("geheim123", t); Assert.DoesNotContain("MeinNetz", t); Assert.DoesNotContain("privat77", t); }
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(ino)!, McuGeheim.Datei), "#define SECRET_PASS \"geheim123\""); File.AppendAllText(ino, "char pass[] = \"nochwas5\";\n");
            var (q, n, _) = Mcu.OrdnerLesen(ino); Assert.Equal(1, n); Assert.Equal(("esp32", 3), (q.Board, q.Teile.Count)); Assert.Equal(p.Teile.Select(t => t.Pins["SDA".Length > 0 && t.Art == "i2c" ? "SDA" : "Signal"]), q.Teile.Select(t => t.Pins[t.Art == "i2c" ? "SDA" : "Signal"])); Assert.DoesNotContain("geheim123", q.Code); Assert.DoesNotContain("nochwas5", q.Code);
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(ino)!, Mcu.ProjektDatei), "{kaputt"); Assert.Contains("beschädigt", Assert.Single(Mcu.OrdnerLesen(ino).Hinweise));
            var zip = Path.Combine(dir, "x.zip"); Mcu.Zip(p, "Licht", zip); using var z = ZipFile.OpenRead(zip); Assert.Contains(z.Entries, e => e.FullName == "Licht/Licht.ino");
            Assert.Throws<InvalidDataException>(() => Mcu.OrdnerLesen(Path.Combine(dir, "x.txt")));
        }
        finally { Directory.Delete(dir, true); }
        Assert.Equal("Sketch_con", Mcu.SketchName("con")); Assert.Equal("Sketch", Mcu.SketchName("../"));
    }

    [Fact]
    public void Ausgaben_und_kaputte_daten()
    {
        var p = Mcu.Lesen(Mcu.Beispiel()); Assert.Equal("%PDF"u8.ToArray(), Mcu.PinPdf(p, "Test")[..4]); p.Teile[0].Name = "=x"; Assert.Contains("\"'=x\"", Mcu.PinCsv(p));
        foreach (var j in new[] { "{\"board\":\"x\"}", "{\"teile\":null}", "{\"teile\":[{\"art\":\"led\",\"pins\":{\"Falsch\":\"D1\"}}]}", "{\"bibliotheken\":[\"--git-url\"]}", "{\"baud\":1}", "{\"teile\":[{\"art\":\"i2c\",\"adresse\":\"0x3C);x(\"}]}" }) Assert.Throws<BizDatenException>(() => Mcu.Lesen(JsonNode.Parse(j)));
        foreach (var s in new[] { "--fqbn", "COM1 --x", "192.168.0.5", "", "/dev/../x" }) Assert.Throws<ArgumentException>(() => McuCli.Port(s)); Assert.Equal("COM3", McuCli.Port("COM3"));
        Assert.Throws<ArgumentException>(() => McuCli.BibliothekLaden("--zip-path")); Assert.All(McuBoards.Alle, b => Assert.Contains("--skip-post-install", McuCli.PaketLaden(b)[1]));
        Assert.Equal(["--additional-urls", McuBoards.Von("esp32").PaketUrl, "core", "update-index"], McuCli.PaketLaden(McuBoards.Von("esp32"))[0]);
    }

    sealed class Ersatz(Func<IReadOnlyList<string>, CliAntwort> f) : IMcuSystem { public Task<CliAntwort> LaufAsync(IReadOnlyList<string> a, TimeSpan z, Action<string>? l = null, CancellationToken ct = default) => Task.FromResult(f(a)); }

    [Fact]
    public async Task Zugangsdaten_nur_waehrend_des_uebersetzens()
    {
        var dir = Directory.CreateTempSubdirectory("t0823b-").FullName; var gesehen = "";
        try
        {
            var p = new McuProjekt { Board = "esp32", Code = Mcu.Beispiele.Single(b => b.Id == "wlan").Code }; var g = new Dictionary<string, string> { ["SECRET_SSID"] = "MeinNetz", ["SECRET_PASS"] = "ge\"heim" };
            var (b, _) = await McuCli.BauenAsync<int>(new Ersatz(a => { gesehen = File.ReadAllText(Path.Combine(a[^1], McuGeheim.Datei)); return new(1, "{\"compiler_err\":\"x.ino:1: error: MeinNetz\",\"success\":false}", ""); }), p, "x", g, dir);
            Assert.Contains("ge\\\"heim", gesehen); Assert.False(b.Ok); Assert.DoesNotContain("MeinNetz", Assert.Single(b.Fehler)); Assert.Empty(Directory.GetFileSystemEntries(dir));
        }
        finally { Directory.Delete(dir, true); }
    }

    /// <summary>Echtlauf mit arduino-cli: nur mit TRENDO_T0823B_CLI (Programm) und TRENDO_T0823B_DATEN (Datenordner mit arduino:avr). Übersetzt nur, kein Anschluss, kein Hochladen.</summary>
    [Fact]
    public async Task Echtes_arduino_cli_uebersetzt()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0823B_CLI") is not { Length: > 0 } exe || Environment.GetEnvironmentVariable("TRENDO_T0823B_DATEN") is not { Length: > 0 } daten) { Ueberspringen.Weil("Echtlauf nur mit TRENDO_T0823B_CLI und TRENDO_T0823B_DATEN."); return; }
        var sys = new ArduinoCli(exe, daten); Assert.True(McuCli.PaketDa(McuBoards.Von("uno"), await sys.LaufAsync(McuCli.PaketListe(McuBoards.Von("uno")), TimeSpan.FromMinutes(1))));
        async Task<McuBau> B(McuProjekt p) => (await McuCli.BauenAsync<int>(sys, p, "Probe", new Dictionary<string, string>(), daten)).Bau;
        foreach (var board in new[] { "uno", "nano" })
        {
            var p = new McuProjekt { Board = board }; foreach (var a in Mcu.Arten.Where(a => a.Id != "servo")) Mcu.Hinzu(p, a.Id); p.Teile.Single(t => t.Art == "i2c").Adresse = "0x3C"; var r = await B(p); Assert.True(r.Ok, string.Join("\n", r.Fehler)); Assert.InRange(r.Flash, 1000, 32256); log.WriteLine($"{board}, alle Bauteile: {r.Meldung}");
        }
        foreach (var x in Mcu.Beispiele.Where(x => x.Id != "wlan")) { var r = await B(new McuProjekt { Code = x.Code }); Assert.True(r.Ok, x.Id + ": " + string.Join("\n", r.Fehler)); log.WriteLine($"{x.Id}: {r.Meldung}"); }
        var f = await B(new McuProjekt { Code = "void setup() { fehlt(); }\nvoid loop() {}\n" }); Assert.False(f.Ok); Assert.Contains(f.Fehler, x => x.Contains("fehlt")); log.WriteLine("Fehler erkannt: " + f.Fehler[0]);
    }

    [Fact]
    public void Adapter_pinplan()
    {
        var ad = PromptActions.CreateDefault().Single(a => a.StudioId == "STUDIO-MCU-01"); Assert.False(ad.CanPerformSideEffect);
        Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["teile"] = "rakete" }));
        var csv = T0823bAdapterLauf.Datei("STUDIO-MCU-01", "Teile: led, taster\nBoard: esp32", "pinplan.csv"); var zeilen = csv.TrimEnd().Split((char)10); Assert.Equal(3, zeilen.Length); Assert.All(zeilen.Skip(1), z => Assert.Contains("\"GPIO", z)); // GPIO… heißen die Pins nur am ESP32
    }
}

/// <summary>T-0823b: ein Auftrag über den Auftragsweg bis zur geprüften Datei, offline.</summary>
static class T0823bAdapterLauf
{
    public static string Datei(string studio, string prompt, string artefakt)
    {
        var all = PromptActions.CreateDefault(); var root = Directory.CreateTempSubdirectory("t0823b-adapter-").FullName;
        try
        {
            var core = new TrendoCore(Path.Combine(root, "daten"), new InMemorySecretStore(), offline: true); var project = core.Projects.Create("probe", "Probe").Id; var wf = new StudioWorkflow(core, all);
            var ctx = new StudioExecutionContext(project, Principal.LocalOwner, CancellationToken.None, ResourceBudget.Default);
            var done = wf.Los(project, wf.Start(new StudioPromptRequest("t0823b-1", project, studio, prompt, [], "de", null, PrivacyMode.Local, new Provenance("test", null, null)), ctx).RunId, ctx);
            Assert.True(done.Status == RunStatus.Verified, done.Status + ": " + string.Join(" | ", done.Errors.Concat(done.Warnings).Concat(done.QaResults.Select(q => q.Detail))));
            return File.ReadAllText(core.Projects.ResolveInProject(project, done.Artifacts.Single(a => a.RelativePath.EndsWith(artefakt, StringComparison.Ordinal)).RelativePath));
        }
        finally { Directory.Delete(root, true); }
    }
}
