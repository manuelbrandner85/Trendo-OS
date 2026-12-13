using System.Globalization;
using Trendo.Core.Buero;
using Trendo.Core.Office;
using Trendo.Core.Wissen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829c6, zweiter Teil: kaufmännisches Runden, CSV, lange Nummern, Proben bei sehr großen Zahlen. Nur vorhandene Schnittstellen, damit dieselben Tests auf dem alten Stand (5d7f2dbe) rot sind.</summary>
public class T0829c6FolgeTests
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    static CellValue F(string formel) { var doc = new SheetDoc(); doc.Sheets[0].Set(0, 0, formel); return new SheetCalc(doc).Value(doc.Sheets[0], 0, 0); }
    static Loesung R(string e, MatheArt a = MatheArt.Automatisch) => MatheKern.Rechne(new MatheAuftrag(a, e));
    /// <summary>Referenz ohne Gleitkomma: netto·satz/100 in Cent, halbe Cent nach oben.</summary>
    static long SteuerCent(long cent, int satz) => (cent * satz * 2 + 100) / 200;

    // ---------- 1 ----------
    [Theory(DisplayName = "T-0829c6 (1) RUNDEN, AUFRUNDEN, ABRUNDEN, KÜRZEN und VRUNDEN rechnen mit der gezeigten Dezimalzahl")]
    [InlineData("=RUNDEN(42,5*0,19;2)", 8.08)] [InlineData("=RUNDEN(1,005;2)", 1.01)] [InlineData("=RUNDEN(-1,005;2)", -1.01)] [InlineData("=RUNDEN(2,675;2)", 2.68)] [InlineData("=RUNDEN(1,115;2)", 1.12)] [InlineData("=RUNDEN(1,0049999;2)", 1)] [InlineData("=RUNDEN(0,285;2)", 0.29)]
    [InlineData("=RUNDEN(1234,5;0)", 1235)] [InlineData("=RUNDEN(1250;-2)", 1300)] [InlineData("=RUNDEN(1234;-2)", 1200)] [InlineData("=RUNDEN(1234567890123,45;1)", 1234567890123.5)] [InlineData("=RUNDEN(0,1+0,2;15)", 0.3)] [InlineData("=RUNDEN(1E20;2)", 1e20)] [InlineData("=RUNDEN(0;2)", 0)]
    [InlineData("=AUFRUNDEN(1,1*1,1;2)", 1.21)] [InlineData("=AUFRUNDEN(1,001;2)", 1.01)] [InlineData("=AUFRUNDEN(2,0000000001;0)", 3)] [InlineData("=AUFRUNDEN(4,35;2)", 4.35)] [InlineData("=AUFRUNDEN(-1,001;2)", -1.01)] [InlineData("=AUFRUNDEN(101;-2)", 200)]
    [InlineData("=ABRUNDEN(4,35;2)", 4.35)] [InlineData("=ABRUNDEN(1,999;2)", 1.99)] [InlineData("=ABRUNDEN(2,9999999999;0)", 2)] [InlineData("=ABRUNDEN(-1,999;2)", -1.99)] [InlineData("=ABRUNDEN(199;-2)", 100)] [InlineData("=ABRUNDEN(0,3-0,1;1)", 0.2)]
    [InlineData("=KÜRZEN(8,2;2)", 8.2)] [InlineData("=KÜRZEN(-4,359;2)", -4.35)] [InlineData("=VRUNDEN(6,05;0,1)", 6.1)]
    public void Runden(string formel, double soll) { var v = F(formel); Assert.True(v.IsNumber, $"{formel}: {v}"); Assert.Equal(soll, v.Number); }

    [Fact(DisplayName = "T-0829c6 (1) 0,01 bis 1000 € mit 7, 19 und 3 %: RUNDEN, Euro-Format, Rechnung, E-Rechnung und Kasse stimmen auf den Cent mit der Rechnung in ganzen Cent überein")]
    public void AlleCent()
    {
        var doc = new SheetDoc(); var s = doc.Sheets[0]; s.Set(0, 1, "=RUNDEN(A1*B2;2)"); s.Set(0, 2, "=A1*B2"); var fehler = new Dictionary<string, (int Anzahl, string Erster)>();
        void Pruefe(string was, long cent, int satz, long soll, decimal ist) { if (ist == soll / 100m) return; var (n, e) = fehler.GetValueOrDefault(was, (0, $"{cent / 100m} € × {satz} %: {ist} statt {soll / 100m}")); fehler[was] = (n + 1, e); }
        foreach (var satz in new[] { 7, 19, 3 }) for (long c = 1; c <= 100_000; c++)
        {
            var soll = SteuerCent(c, satz); var euro = c / 100m; var roh = (double)euro * (satz / 100.0);
            Pruefe("Anzeige in Euro", c, satz, soll, decimal.Parse(SheetFormat.Display(CellValue.Num(roh), NumFmt.Euro).Replace(" €", ""), De));
            var inv = new Invoice("1", new(2026, 1, 1), "A", "B", [new("x", 1, euro)], satz, false); Pruefe("Rechnung", c, satz, soll, Finance.Totals(inv).Vat); Pruefe("E-Rechnung", c, satz, soll, ERechnung.Sum(inv).Vat);
            if (satz == 19) Pruefe("Kasse brutto", c, satz, c + soll, CashRegister.Gross((double)euro, false));
            Pruefe("Kasse Rabatt", c, satz, soll, -(CashRegister.DiscountLine(euro, satz, 0)?.Sum ?? 0)); Pruefe("Bon-Zeile", c, satz, soll, new CashLine("x", satz / 100m, euro).Sum);
            Pruefe("Zahlungsgebühr", c, satz, soll, (decimal)BusinessOps.Fee(new BusinessOps.PayOption("x", satz, 0, ""), (double)euro));
            if (c % 7 == 0 || c < 2000) { s.Set(0, 0, euro.ToString(De)); s.Set(1, 1, (satz / 100m).ToString(De)); Pruefe("RUNDEN", c, satz, soll, (decimal)new SheetCalc(doc).Value(s, 0, 1).Number); }
        }
        Assert.True(fehler.Count == 0, string.Join("\n", fehler.Select(x => $"{x.Key}: {x.Value.Anzahl} falsch, z. B. {x.Value.Erster}")));
    }

    [Fact(DisplayName = "T-0829c6 (1) Verträge und Haushalt: halbe Cent werden aufgerundet, Teilzahlungen ergeben zusammen weiter den ganzen Betrag")]
    public void Anteile()
    {
        for (var c = 1; c <= 20_000; c++)
        {
            var k = c / 100m; Assert.Equal((c * 2 + 12) / 24 / 100m, Vertraege.ProMonat(new Vertrag { Kosten = k, Intervall = "jahr" })); Assert.Equal((c * 2 + 6) / 12 / 100m, Vertraege.ProMonat(new Vertrag { Kosten = k, Intervall = "halbjahr" }));
            Assert.Equal((c * 2 + 12) / 24 / 100m, new Recurring("a", "b", k, "jährlich", default, default, 1).PerMonth);
        }
        Assert.Equal(0.83, Architecture2Kosten(2.5, 0.33)); Assert.Equal(1.01, Fashion2Stueck(1.005));
    }
    static double Architecture2Kosten(double m, double preis) => Interior.Cost(new MaterialNeed(0, 0, 0, m, 0, 0), 0, 0, preis).Skirting;
    static double Fashion2Stueck(double preis) => FashionPlus.Tier(preis, 1, []).Unit;

    // ---------- 2 ----------
    static string Csv(string text)
    {
        var p = Path.Combine(Path.GetTempPath(), "trendo-c6-" + Guid.NewGuid().ToString("N") + ".csv");
        try { File.WriteAllText(p, text); var s = SheetFiles.ReadCsv(p).Sheets[0]; return string.Join(" / ", Enumerable.Range(0, s.MaxRow + 1).Select(r => string.Join(" | ", Enumerable.Range(0, s.MaxCol + 1).Select(c => s.Get(r, c)?.Raw ?? "")).TrimEnd(' ', '|'))); } finally { File.Delete(p); }
    }

    [Theory(DisplayName = "T-0829c6 (2) CSV: eine Spalte bleibt eine Spalte, auch mit Dezimalkomma oder „Müller, Hans“")]
    [InlineData("19,99\n5,00\n", "19,99 / 5,00")] [InlineData("19,99", "19,99")] [InlineData("Preis\r\n19,99\r\n-1.234,50\r\n", "Preis / 19,99 / -1.234,50")] [InlineData("19,99 €\n5 €\n7,5 %", "19,99 € / 5 € / 7,5 %")] [InlineData("Müller, Hans\nMeier, Eva\n", "Müller, Hans / Meier, Eva")] [InlineData("Name\nMüller, Hans\n", "Name / Müller, Hans")]
    [InlineData("\"Müller, Hans\"\n\"Meier, Eva\"", "Müller, Hans / Meier, Eva")] [InlineData("Brot 2,50\nMilch 1,20", "Brot 2,50 / Milch 1,20")] [InlineData("Hallo, Welt\nDas ist gut\nJa, nein, doch", "Hallo, Welt / Das ist gut / Ja, nein, doch")] [InlineData("nur Text\nnoch einer", "nur Text / noch einer")] [InlineData("", "")] [InlineData("Titel\n\n1,5\n\n2,5", "Titel /  / 1,5 /  / 2,5")]
    public void EineSpalte(string text, string soll) => Assert.Equal(soll, Csv(text));

    [Theory(DisplayName = "T-0829c6 (2) CSV: echte Spalten werden weiter getrennt, mit Semikolon, Tabulator oder Komma")]
    [InlineData("Artikel;Preis\nBrot;2,50\nMilch;1,20", "Artikel | Preis / Brot | 2,50 / Milch | 1,20")] [InlineData("Name,Preis\nBrot,2.50\nMilch,1.20", "Name | Preis / Brot | 2.50 / Milch | 1.20")] [InlineData("a,b,c\n1,2,3\n4,5,6", "a | b | c / 1 | 2 | 3 / 4 | 5 | 6")] [InlineData("1,2,3\n4,5,6", "1 | 2 | 3 / 4 | 5 | 6")] [InlineData("x,y\n1,2\n3,4", "x | y / 1 | 2 / 3 | 4")]
    [InlineData("a\tb\n1,5\t2", "a | b / 1,5 | 2")] [InlineData("Name;Ort\nMüller, Hans;Ulm", "Name | Ort / Müller, Hans | Ulm")] [InlineData("\"a\",\"b,c\"\n\"1,5\",\"2\"", "a | b,c / 1,5 | 2")] [InlineData("Name, Alter\nEva, 30\nTom, 41", "Name |  Alter / Eva |  30 / Tom |  41")] [InlineData("a;b", "a | b")] [InlineData("a,b", "a | b")]
    [InlineData("Konto 123\nStand 1.1.2026\nDatum;Text;Betrag\n1.1.;Miete, kalt;-500,00\n2.1.;Gas, Strom;-80,50", "Konto 123 / Stand 1.1.2026 / Datum | Text | Betrag / 1.1. | Miete, kalt | -500,00 / 2.1. | Gas, Strom | -80,50")] [InlineData("sep=,\n1,5\n2,5", "1 | 5 / 2 | 5")] [InlineData("a;\"b\nc;d\"\n1;2", "a | b\nc;d / 1 | 2")]
    public void Spalten(string text, string soll) => Assert.Equal(soll, Csv(text));

    [Fact(DisplayName = "T-0829c6 (2, 3) Speichern und Öffnen als CSV: eine Spalte Preise, Namen und lange Nummern kommen unverändert zurück")]
    public void CsvHinUndZurueck()
    {
        foreach (var werte in new[] { new[] { "19,99", "5,5", "1234,56" }, ["Müller, Hans", "Meier, Eva"], ["4006381333931", "123456789012345", "100000000000"], ["Nummer", "4006381333931"], ["1,23456789012345", "0,0001234567891"], ["98765432109876543210"], ["a\tb", "c;d", "e\"f"], ["a,b", "c,d"], ["Eva,1", "Tom,2"] })
        {
            var doc = new SheetDoc(); for (var i = 0; i < werte.Length; i++) doc.Sheets[0].Set(i, 0, werte[i]); var p = Path.Combine(Path.GetTempPath(), "trendo-c6-" + Guid.NewGuid().ToString("N") + ".csv");
            try { SheetFiles.WriteCsv(doc, doc.Sheets[0], p); var s = SheetFiles.ReadCsv(p).Sheets[0]; Assert.Equal(0, s.MaxCol); Assert.Equal(werte, Enumerable.Range(0, werte.Length).Select(r => s.Get(r, 0)!.Raw)); } finally { File.Delete(p); }
        }
    }

    // ---------- 3 ----------
    [Theory(DisplayName = "T-0829c6 (3) Ganze Zahlen bis 15 Stellen stehen mit allen Ziffern da, in der Zelle und mit &\"\"")]
    [InlineData("4006381333931", "4006381333931")] [InlineData("100000000000", "100000000000")] [InlineData("999999999999999", "999999999999999")] [InlineData("-4006381333931", "-4006381333931")] [InlineData("1000000000000000", "1E+15")] [InlineData("12345678901", "12345678901")]
    public void Ziffern(string raw, string soll)
    {
        var doc = new SheetDoc(); var s = doc.Sheets[0]; s.Set(0, 0, raw); s.Set(0, 1, "=A1&\"\""); var calc = new SheetCalc(doc); Assert.Equal(soll, calc.Display(s, 0, 0)); Assert.Equal(soll, calc.Display(s, 0, 1));
    }

    [Theory(DisplayName = "T-0829c6 (3) &\"\" und CSV verlieren keine Nachkommastellen, Rechenreste erscheinen nicht")]
    [InlineData("=1234,56789012&\"\"", "1234,56789012")] [InlineData("=(0,1+0,2)&\"\"", "0,3")] [InlineData("=(1/3)&\"\"", "0,333333333333333")] [InlineData("=1E-7&\"\"", "1E-07")] [InlineData("=LÄNGE(4006381333931)", "13")] [InlineData("=LINKS(4006381333931;3)", "400")]
    public void Verketten(string f, string soll) { var doc = new SheetDoc(); doc.Sheets[0].Set(0, 0, f); Assert.Equal(soll, new SheetCalc(doc).Display(doc.Sheets[0], 0, 0)); }

    [Fact(DisplayName = "T-0829c6 (3) Ausfüllen zählt lange Nummern genau weiter und lässt keine Stellen weg")]
    public void Ausfuellen()
    {
        Assert.Equal(["4006381333932", "4006381333933"], SheetSeries.Continue(["4006381333931"], 2)); Assert.Equal(["4006381333935", "4006381333937"], SheetSeries.Continue(["4006381333931", "4006381333933"], 2)); Assert.Equal(["98765432109876543211"], SheetSeries.Continue(["98765432109876543210"], 1));
        Assert.Equal(["1234,56789014"], SheetSeries.Continue(["1234,56789012", "1234,56789013"], 1)); Assert.Equal(["0,3", "0,4"], SheetSeries.Continue(["0,1", "0,2"], 2)); Assert.Equal(["2", "3"], SheetSeries.Continue(["1"], 2)); Assert.Equal(["3E-07"], SheetSeries.Continue(["1E-07", "2E-07"], 1));
    }

    // ---------- 4 ----------
    [Theory(DisplayName = "T-0829c6 (4) Sehr große Zwischenwerte: richtiges Ergebnis, nie eine rote Probe")]
    [InlineData("e^1000/e^1000", "1")] [InlineData("ln(e^1000)", "1000")] [InlineData("ln(e^1000)+1", "1001")] [InlineData("e^1000*e^(-1000)", "1")] [InlineData("2*e^1000/e^1000", "2")] [InlineData("e^1001/e^1000", "e")] [InlineData("e^(1000x)/e^(1000x)", "1")] [InlineData("e^(-1000)*e^1000", "1")] [InlineData("ln(e^(10^10))", "10000000000")]
    public void Riesig(string e, string soll) { var l = R(e, MatheArt.Vereinfachen); Assert.StartsWith(soll, l.Ergebnis); Assert.True(l.ProbeOk || l.Unsicher, string.Join(" ", l.Proben.Select(p => p.Text))); Assert.DoesNotContain("✗", string.Join(" ", l.Proben.Select(p => p.Text))); }

    [Theory(DisplayName = "T-0829c6 (4) 0⁰ bekommt einen kurzen Hinweis, x⁰ und 10⁰ nicht")]
    [InlineData("0^0", true)] [InlineData("0^0+1", true)] [InlineData("(1-1)^0", true)] [InlineData("0^(2-2)", true)] [InlineData("x^0", false)] [InlineData("10^0", false)] [InlineData("2*3", false)] [InlineData("0^2", false)]
    public void NullHochNull(string e, bool hinweis) { var l = R(e); Assert.Equal(hinweis, l.Schritte.Any(s => (s.Text + s.Formel).Contains("0⁰"))); }

    // ---------- 6, 7 ----------
    [Theory(DisplayName = "T-0829c6 (6) Gradzeichen: ° ist genau π/180")]
    [InlineData("tan(45°)", "1")] [InlineData("sin(30°)", "1/2")] [InlineData("sin 30°", "1/2")] [InlineData("cos(60 °)", "1/2")] [InlineData("2·sin(30°)+1", "2")] [InlineData("sin(-30°)", "−1/2")] [InlineData("sin(30°)^2", "1/4")] [InlineData("tan(90°)", "nicht definiert")] [InlineData("tan(270°)", "nicht definiert")] [InlineData("1/cos(90°)", "nicht definiert")] [InlineData("cos(45°+45°)", "0")] [InlineData("cos((45+45)°)", "0")] [InlineData("cos(90º)", "0")] [InlineData("tan(44,5°+0,5°)", "1")] [InlineData("180°-pi", "0")] [InlineData("180°", "π")] [InlineData("2·sin(45°)+1", "√2 + 1")] [InlineData("tan(60°)", "√3")]
    public void Grad(string e, string soll) { var l = R(e); Assert.Equal(soll, l.Ergebnis.Split(" ≈ ")[0]); Assert.True(l.OhneWert || l.ProbeOk, string.Join(" ", l.Proben.Select(p => p.Text))); }

    [Theory(DisplayName = "T-0829c6 (6) Gradzeichen mit Zahlenwert")]
    [InlineData("2·sin(45°)+1", 2.414213562373095)] [InlineData("sin(10°)", 0.17364817766693)] [InlineData("cos(x°)", 0.5)] [InlineData("sin(2·15°)", 0.5)]
    public void GradWert(string e, double soll) { Assert.Equal(soll, Auswertung.Wert(TermLeser.Lies(e), new Dictionary<string, double> { ["x"] = 60 }), 12); Assert.DoesNotContain(R(e).Proben, p => p.Text.Contains('✗')); }

    [Fact(DisplayName = "T-0829c6 (6) Alle Vielfachen von 15° von −720° bis 720°: der genaue Wert stimmt mit der Zahlenrechnung überein")]
    public void AlleWinkel()
    {
        for (var g = -720; g <= 720; g += 15) foreach (var f in new[] { "sin", "cos", "tan" })
        {
            if (f == "tan" && Math.Abs(g) % 180 == 90) continue; var l = R($"{f}({g}°)"); Assert.True(l.ProbeOk, $"{f}({g}°): {l.Ergebnis}");
            var w = g * Math.PI / 180; var soll = f switch { "sin" => Math.Sin(w), "cos" => Math.Cos(w), _ => Math.Tan(w) }; Assert.Equal(soll, Auswertung.Wert(TermLeser.Lies(l.Ergebnis.Split(" ≈ ")[0])), 9); if (g % 30 == 0 || g % 45 == 0) Assert.DoesNotContain(f, l.Ergebnis);
        }
    }

    [Fact(DisplayName = "T-0829c6 (6) 20 °C ist kein Winkel, ein Gradzeichen ohne Zahl auch nicht; Ableiten und Lösen mit Grad")]
    public void GradGrenzen()
    {
        Assert.Contains("Temperatur", Assert.Throws<FormatException>(() => R("20 °C+1")).Message); Assert.Throws<FormatException>(() => R("°+1"));
        var l = R("x*tan(45°)", MatheArt.Ableiten); Assert.Equal("f'(x) = 1", l.Ergebnis); Assert.True(l.ProbeOk); Assert.Contains("1/2", R("x=sin(30°)").Ergebnis);
    }

    [Theory(DisplayName = "T-0829c6 (7) Ableiten und Integrieren: ein nicht definierter Teil heißt „nicht definiert“, ohne rote Probe")]
    [InlineData("tan(pi/2)*x")] [InlineData("x+tan(90°)")] [InlineData("x^2/cos(pi/2)")] [InlineData("ln(-1)*x")] [InlineData("sin(tan(pi/2)*x)")]
    public void AbleitungOhneWert(string e)
    {
        foreach (var art in new[] { MatheArt.Ableiten, MatheArt.Integrieren }) { var l = R(e, art); Assert.Equal("nicht definiert", l.Ergebnis); Assert.True(l.OhneWert); Assert.DoesNotContain(l.Proben, p => p.Text.Contains('✗')); }
    }

    [Theory(DisplayName = "T-0829c6 (4) Eine wirklich falsche Umformung bleibt rot: Probe an endlichen Stellen unverändert streng")]
    [InlineData("sin(x)^2+cos(x)^2")] [InlineData("e^x*e^x")] [InlineData("ln(x)+ln(x)")]
    public void ProbeBleibt(string e) => Assert.True(R(e, MatheArt.Vereinfachen).ProbeOk);
}

/// <summary>Misst Rechenzeit mit 20 MB Text: läuft allein, sonst zählt die Speicherbereinigung der gleichzeitig laufenden Tests mit.</summary>
[CollectionDefinition("CSV-Aufwand allein", DisableParallelization = true)] public class CsvAufwandAllein;

[Collection("CSV-Aufwand allein")]
public class T0829c6CsvAufwandTests
{
    /// <summary>T-0829c7: Maßstab für „der Rechner ist gerade langsam“ – feste Arbeit mit ähnlichem Muster (20 MB schreiben, umwandeln, durchlaufen), ohne unser Programm.</summary>
    static double Vergleich() => Fadenzeit.Miss(() =>
    {
        var b = new byte[20_000_000]; Array.Fill(b, (byte)'5'); var text = System.Text.Encoding.UTF8.GetString(b); var sb = new System.Text.StringBuilder(); long n = 0;
        for (var i = 0; i < 20; i++) sb.Append(text, i * 1_000_000, 1_000_000); foreach (var ch in sb.ToString()) if (ch is ',' or ';') n++; GC.KeepAlive(n);
    }, hoechstens: 120);

    [Theory(DisplayName = "T-0829c6 (2, Sicherheit) CSV mit 20 Zeilen zu je 1 Mio. Leerzeichen oder Ziffern: unter 1 s Rechenzeit, Inhalt unverändert")]
    [InlineData("1,5", ' ', "x")] [InlineData("1,", '5', "x")] [InlineData("", '5', ",5x")] [InlineData("", '5', "")] [InlineData("", ' ', "1,5")] [InlineData("a, 5", ' ', "x")] [InlineData("a,", ' ', "b, c")] [InlineData("1.234", '.', ",5")] [InlineData("a, ", '1', ".x")]
    public void CsvAufwand(string vor, char zeichen, string nach)
    {
        var zeile = vor + new string(zeichen, 1_000_000) + nach; var p = Path.Combine(Path.GetTempPath(), "trendo-c6-" + Guid.NewGuid().ToString("N") + ".csv");
        try
        {
            File.WriteAllText(p, string.Join("\n", Enumerable.Repeat(zeile, 20))); Sheet? s = null; double Miss() => Fadenzeit.Miss(() => s = SheetFiles.ReadCsv(p).Sheets[0], hoechstens: 120);
            // Speicherbereinigung und andere Programme bremsen auch die Rechenzeit. Darum zählt die beste von höchstens fünf Messungen, und dauert die feste Vergleichsarbeit direkt daneben
            // länger als sonst (rund 30 ms), wächst die Grenze im gleichen Maß. Quadratischer Aufwand wären bei 1 Mio. Zeichen rund 10¹² Schritte je Zeile, also Minuten: Das fällt weiter auf, spätestens an der Wanduhr (120 s).
            var gc = GC.GetTotalPauseDuration(); double ms = 0, grenze = 1000; for (var i = 0; i < 5; i++) { ms = Miss(); if (ms <= 1000) break; grenze = Math.Max(1000, 32 * Vergleich()); if (ms <= grenze) break; GC.Collect(); }
            Assert.True(ms <= grenze, $"{ms:0} ms Rechenzeit, Grenze {grenze:0} ms, Speicherbereinigung {(GC.GetTotalPauseDuration() - gc).TotalMilliseconds:0} ms"); Assert.Equal(19, s!.MaxRow); for (var r = 0; r < 20; r++) Assert.True(string.Join(",", Enumerable.Range(0, s.MaxCol + 1).Select(c => s.Get(r, c)?.Raw ?? "")) == zeile, $"Zeile {r + 1} verändert");
        }
        finally { File.Delete(p); }
    }
}
