using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Trendo.Core.Lernen;
using Trendo.Core.Wissen;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0798 Lernen-Restpunkte: (x−1)^(−0,99) im Mathe-Helfer, Zeitgrenze, Nachhilfe-Filter, Zahlwort-Minus, SVG im Kurs-Export.</summary>
[Collection("T0798 Zeitmessung")]
public class T0798LernenRestTests(ITestOutputHelper log)
{
    /// <summary>T-0799 K2: Zeitmessung bester von drei Läufen (wie bei Benchmarks üblich). Ehrlich: gemessen wird der <b>warme</b> Lauf – vorher läuft ein
    /// Aufwärmlauf (JIT, erster Aufruf des Kerns), der nicht zählt; ein kalter erster Aufruf in der App kann länger dauern. Fremdlast auf dem PC (parallele App-Tests, LibreOffice)
    /// verlängert einzelne Läufe, nicht aber den schnellsten. Die Grenzen selbst bleiben (300 ms bzw. 1,5 s – „spürbar schnell“).
    /// Ein Lauf, den die 3-s-Grenze des Kerns abbricht, zählt als 3 s.</summary>
    long Bester(Func<Loesung> lauf, out Loesung? letzte)
    {
        var best = long.MaxValue; letzte = null;
        for (var i = 0; i < 3; i++)
        {
            var sw = Stopwatch.StartNew();
            try { letzte = lauf(); } catch (OperationCanceledException) { }
            var ms = sw.ElapsedMilliseconds; log.WriteLine($"Lauf {i + 1}: {ms} ms");
            best = Math.Min(best, letzte is null ? Math.Max(ms, 3000) : ms);
        }
        return best;
    }

    static Loesung R(MatheArt art, string e, string? von = null, string? bis = null) => MatheKern.Rechne(new MatheAuftrag(art, e, null, von, bis));
    void Zeige(Loesung l) { log.WriteLine(l.Aufgabe + " → " + l.Ergebnis); foreach (var s in l.Schritte) log.WriteLine("  · " + s.Text + ": " + s.Formel); foreach (var p in l.Proben) log.WriteLine("  Probe: " + p.Text); }

    // ---------- 1. (x − 1)^(−0,99) ----------

    [Theory(DisplayName = "T-0798 P1: ∫ von 1 bis 2 (x − 1)^(−0,99) dx = 100 (konvergiert, a > −1) mit grüner Gegenrechnung – vorher „existiert vermutlich nicht“")]
    [InlineData("(x-1)^(-0,99)")]
    [InlineData("(x−1)^(−0,99)")]
    [InlineData("(x-1)^(-0.99)")]
    public void Integral_verschobene_potenz(string f)
    {
        var l = R(MatheArt.Integrieren, f, "1", "2"); Zeige(l);
        Assert.EndsWith("= 100", l.Ergebnis);
        Assert.DoesNotContain("existiert", l.Ergebnis);
        Assert.True(l.ProbeOk, string.Join(" | ", l.Proben.Select(p => p.Text)));
    }

    [Fact(DisplayName = "T-0798 P1: Potenzregel auch für m·x + q: ∫₁³ (2x − 2)^(−1/2) = 2, ∫₀¹ (1 − x)^(−1/2) = 2; a ≤ −1 bleibt divergent")]
    public void Integral_lineare_basis()
    {
        var a = R(MatheArt.Integrieren, "(2x-2)^(-1/2)", "1", "3"); Zeige(a);
        Assert.EndsWith("= 2", a.Ergebnis); Assert.True(a.ProbeOk, string.Join(" | ", a.Proben.Select(p => p.Text)));
        var b = R(MatheArt.Integrieren, "(1-x)^(-1/2)", "0", "1"); Zeige(b);
        Assert.EndsWith("= 2", b.Ergebnis); Assert.True(b.ProbeOk, string.Join(" | ", b.Proben.Select(p => p.Text)));
        var c = R(MatheArt.Integrieren, "(x-1)^(-1.01)", "1", "2"); Zeige(c);
        Assert.Contains("existiert nicht", c.Ergebnis);
        var d = R(MatheArt.Integrieren, "(x-1)^(-0,99)", "0", "2"); Zeige(d);
        Assert.Contains("nicht definiert", d.Ergebnis); // links von 1 keine reellen Werte
    }

    [Fact(DisplayName = "T-0798 P1: Definitionsbereich ehrlich – (x − 1)^(−0,99) nur für x > 1, negative Basis ohne Wert (keine komplexen Zahlen)")]
    public void Definitionsbereich()
    {
        foreach (var art in new[] { MatheArt.Vereinfachen, MatheArt.Ableiten, MatheArt.Integrieren })
        {
            var l = R(art, "(x-1)^(-0,99)"); Zeige(l);
            var s = Assert.Single(l.Schritte, s => s.Text.StartsWith("Definitionsbereich"));
            Assert.Equal("Definitionsbereich: x > 1", s.Text);
            Assert.Contains("keinen reellen Wert", s.Formel);
        }
        Assert.Contains(R(MatheArt.Vereinfachen, "(3-x)^(1/2)").Schritte, s => s.Text == "Definitionsbereich: x ≤ 3");
        Assert.Contains(R(MatheArt.Vereinfachen, "(x-1)^(-1/3)").Schritte, s => s.Text == "Definitionsbereich: x ≠ 1"); // ∛ wie in der Schule
        Assert.DoesNotContain(R(MatheArt.Vereinfachen, "(x-1)^2").Schritte, s => s.Text.StartsWith("Definitionsbereich"));
        // Werte: links von 1 nicht definiert (NaN), nie ein vorgetäuschter Wert
        var f = TermLeser.Lies("(x-1)^(-0.99)");
        Assert.True(double.IsNaN(Auswertung.Wert(f, new Dictionary<string, double> { ["x"] = 0.5 })));
        Assert.True(double.IsNaN(Trendo.Core.Calc.Eval("(0.5-1)^(-0.99)")));
    }

    [Fact(DisplayName = "T-0798 P1: Graph – Polstelle zwischen zwei Abtaststellen wird nicht als Linie verbunden; glatte Kurven bleiben ohne Lücke")]
    public void Graph_polstelle()
    {
        // 1/(x − 1): bei 500 Schritten von −10 bis 9,99 trifft keine Abtaststelle genau 1
        var p = Trendo.Core.Calc.Plot("1/(x-1)", -10, 9.99, 500);
        var links = p.FindLastIndex(q => q.X < 1 && double.IsFinite(q.Y)); var rechts = p.FindIndex(q => q.X > 1 && double.IsFinite(q.Y));
        Assert.Contains(p.Skip(links).Take(rechts - links + 1), q => double.IsNaN(q.Y));
        // (x − 1)^(−0,99): links von 1 kein einziger Wert, rechts endlich
        var g = Trendo.Core.Calc.Plot("(x-1)^(-0.99)", -2, 4, 500);
        Assert.All(g.Where(q => q.X <= 1), q => Assert.True(double.IsNaN(q.Y)));
        Assert.All(g.Where(q => q.X > 1.001), q => Assert.True(double.IsFinite(q.Y)));
        // tan: beide Polstellen bei ±π/2 getrennt
        var t = Trendo.Core.Calc.Plot("tan(x)", -4, 4, 500);
        foreach (var pol in new[] { -Math.PI / 2, Math.PI / 2 }) Assert.Contains(t, q => double.IsNaN(q.Y) && Math.Abs(q.X - pol) < 0.02);
        // keine falschen Lücken: Parabel, Sinus (Nulldurchgänge), spitzes Maximum
        foreach (var e in new[] { "x^2", "sin(x)", "1/(x^2+0.0001)", "x^3-x" })
            Assert.DoesNotContain(Trendo.Core.Calc.Plot(e, -3, 3.01, 500), q => double.IsNaN(q.Y));
    }

    // ---------- 2. Zeitgrenze ----------

    [Fact(DisplayName = "T-0798 P2: zu große Potenz wird sofort abgelehnt (vorher 0,5–1,1 s Rechnen bis zur 5000-Glieder-Grenze) – gemessen warm: bester von 3 Läufen nach einem Aufwärmlauf")]
    public void Zu_gross_sofort()
    {
        R(MatheArt.Vereinfachen, "(a+b)^2"); // Aufwärmen
        // T-0803: statt still unverändert kommt jetzt sofort die Meldung „mehr als 5000 Glieder … Was tun“ (ArgumentException, wie andere Grenzen)
        var best = long.MaxValue; string? meldung = null;
        for (var i = 0; i < 3; i++)
        {
            var sw = Stopwatch.StartNew();
            meldung = Assert.Throws<ArgumentException>(() => R(MatheArt.Ausmultiplizieren, "(x+y+z+w+v+1)^30")).Message;
            best = Math.Min(best, sw.ElapsedMilliseconds);
        }
        log.WriteLine($"bester Lauf {best} ms → {meldung}");
        Assert.Contains("5000 Glieder", meldung); Assert.Contains("Was tun", meldung);
        Assert.True(best < 300, $"{best} ms");
    }

    [Fact(DisplayName = "T-0798 P2: (x + y + 1)^60 (1891 Glieder) ausmultiplizieren deutlich unter der 3-s-Grenze (vorher 1,8–2,8 s) – gemessen warm: bester von 3 Läufen nach einem Aufwärmlauf")]
    public void Ausmultiplizieren_schnell()
    {
        R(MatheArt.Vereinfachen, "(a+b)^2");
        var ms = Bester(() => R(MatheArt.Ausmultiplizieren, "(x+y+1)^60"), out var l);
        log.WriteLine($"bester Lauf {ms} ms");
        Assert.NotNull(l);
        Assert.StartsWith("x^60 + 60x^59y", l.Ergebnis);
        Assert.True(l.ProbeOk);
        Assert.True(ms < 1500, $"{ms} ms");
    }

    [Fact(DisplayName = "T-0798 P2: Zeitgrenze greift beim Ausmultiplizieren zuverlässig (Prüfung nach Schleifendurchläufen, nicht nach Gliederzahl)")]
    public void Zeitgrenze_greift()
    {
        // T-0833: (x+y+1)^60 rechnet auf dem GitHub-Rechner in 35 ms – knapp über den 30 ms, dann ist die Rechnung fertig, bevor die Grenze greifen kann.
        // (v+w+x+y+1)^16 (4845 Glieder, unter der 5000-Glieder-Sperre, Hochzahl unter 64) braucht hier gut das Doppelte von ^60; Grenze und Höchstdauer bleiben gleich.
        var sw = Stopwatch.StartNew();
        Assert.Throws<OperationCanceledException>(() => MatheKern.Rechne(new MatheAuftrag(MatheArt.Ausmultiplizieren, "(v+w+x+y+1)^16"), TimeSpan.FromMilliseconds(30)));
        Assert.True(sw.ElapsedMilliseconds < 1000, $"{sw.ElapsedMilliseconds} ms");
    }

    // ---------- 3. Nachhilfe-Filter ----------

    [Fact(DisplayName = "T-0798 P3: Lösungs-Filter (VerraetLoesung) im Mittel unter 3 ms je KI-Antwort (vorher gut 15 ms)")]
    public void Filter_schnell()
    {
        var text = "Gute Frage! Überleg mal: Wenn du von drei Äpfeln vier wegnimmst, wie viele fehlen dir dann? Denk an die Zahlengerade und an negative Zahlen. "
                 + "Schau, was links von der Null liegt. Probier es mit einem Bild aus – zum Beispiel mit dreiviertel einer Pizza oder zweieinhalb Stücken.";
        Nachhilfe.VerraetLoesung(text, ["-1"], "Rechne 3 − 4");
        // T-0801 Korrekturrunde 2: bester von 5 Blöcken à 50 Aufrufen statt eines einzigen Blocks – Fremdlast im Volltest verlängert einzelne Blöcke,
        // nicht den schnellsten. Die Grenze 3 ms bleibt (vorher gut 15 ms allein, 28–38 ms unter Last; neu um 0,1–0,3 ms auch unter 16 Rechenschleifen).
        var ms = double.MaxValue;
        for (var block = 0; block < 5; block++)
        {
            var sw = Stopwatch.StartNew();
            for (var i = 0; i < 50; i++) Assert.False(Nachhilfe.VerraetLoesung(text, ["-1"], "Rechne 3 − 4"));
            ms = Math.Min(ms, sw.Elapsed.TotalMilliseconds / 50);
        }
        log.WriteLine($"{ms:0.000} ms je Aufruf (bester von 5 Blöcken)");
        Assert.True(ms < 3, $"{ms:0.00} ms je Aufruf");
    }

    // ---------- 4. Zahlwort-Minus ----------

    [Theory(DisplayName = "T-0798 P4: Zahlwörter mit Minus – „minus drei“ verrät −3, nicht 3; minus null, minus einhalb, minus drei viertel")]
    [InlineData("Das Ergebnis ist minus drei.", "-3", true)]
    [InlineData("Das Ergebnis ist minus drei.", "3", false)]
    [InlineData("Das ist negativ drei", "-3", true)]
    [InlineData("Es kommt minus null heraus", "0", true)]
    [InlineData("minus einhalb", "-0,5", true)]
    [InlineData("minus einhalb", "0,5", false)]
    [InlineData("minus dreieinhalb", "-3,5", true)]
    [InlineData("Das sind minus drei viertel", "-3/4", true)]
    [InlineData("Das sind minus drei viertel", "3/4", false)]
    [InlineData("fünf minus drei", "2", true)]
    [InlineData("Ein Minuszeichen vor der Drei ändert das Vorzeichen", "-3", false)]
    public void Minus_im_text(string text, string antwort, bool verraet) =>
        Assert.Equal(verraet, Nachhilfe.VerraetLoesung(text, [antwort], "Rechne"));

    [Theory(DisplayName = "T-0798 P4: Antwort „minus drei“ / „minus 3“ / „negativ drei“ wird als −3 gelesen (vorher „Hier ist eine Zahl gefragt.“)")]
    [InlineData("minus drei", true)]
    [InlineData("minus 3", true)]
    [InlineData("negativ drei", true)]
    [InlineData("−3", true)]
    [InlineData("drei", false)]
    [InlineData("minus vier", false)]
    public void Minus_als_antwort(string eingabe, bool richtig)
    {
        var p = Nachhilfe.Vergleiche(new Nachhilfe.Item("3 − 6 = ?", ["-3"], "", [], "zahl"), eingabe);
        Assert.True(p.Zaehlt, p.Rueckmeldung);
        Assert.Equal(richtig, p.Richtig);
    }

    // ---------- 5. SVG im Kurs-Export ----------

    const string Harmlos = """
<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="120" height="80" viewBox="0 0 120 80"><title>Dreieck</title><defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#D4A017"/><stop offset="1" stop-color="#2BB3A3"/></linearGradient></defs><style>.k { fill: url(#g); stroke: #222; }</style><polygon class="k" points="10,70 60,10 110,70"/><use xlink:href="#t" x="2"/><text id="t" x="60" y="76" text-anchor="middle" font-size="9">a² + b² = c²</text><image width="4" height="4" href="data:image/png;base64,iVBORw0KGgo="/></svg>
""";

    public static TheoryData<string, string, string> Boese => new()
    {
        { "script", """<svg xmlns="http://www.w3.org/2000/svg"><script>alert(1)</script><circle r="5"/></svg>""", "script" },
        { "onload", """<svg xmlns="http://www.w3.org/2000/svg" onload="alert(1)"><circle r="5" onclick="alert(2)"/></svg>""", "onload" },
        { "xlink:href=javascript:", """<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink"><a xlink:href="javascript:alert(1)"><circle r="5"/></a><use xlink:href=" java&#x09;script:alert(1)"/></svg>""", "javascript" },
        { "foreignObject", """<svg xmlns="http://www.w3.org/2000/svg"><foreignObject width="10" height="10"><div xmlns="http://www.w3.org/1999/xhtml"><iframe src="https://example.org"></iframe></div></foreignObject><circle r="5"/></svg>""", "foreignObject" },
        { "use href=http", """<svg xmlns="http://www.w3.org/2000/svg"><use href="http://example.org/x.svg#a"/><circle r="5"/></svg>""", "example.org" },
        { "CSS url(javascript:)", """<svg xmlns="http://www.w3.org/2000/svg"><style>circle { fill: url(javascript:alert(1)); } @import url(http://example.org/a.css);</style><circle r="5" style="fill:url('javascript:alert(2)')"/><rect width="2" height="2" fill="url(http://example.org/p.svg#x)"/></svg>""", "javascript" },
        { "CSS-Escape und @import", """<svg xmlns="http://www.w3.org/2000/svg"><style>@import url(http://example.org/a.css); rect { fill: url(\6a avascript:x) }</style><rect width="2" height="2"/></svg>""", "example.org" },
        { "Animation setzt href", """<svg xmlns="http://www.w3.org/2000/svg"><a><circle r="5"/><set attributeName="href" to="javascript:alert(1)"/><animate attributeName="href" values="javascript:alert(1)"/></a></svg>""", "javascript" },
        { "image nach außen", """<svg xmlns="http://www.w3.org/2000/svg"><image href="https://example.org/spur.png" width="1" height="1"/><image href="data:image/svg+xml;base64,PHN2Zz48L3N2Zz4=" width="1" height="1"/><circle r="5"/></svg>""", "example.org" },
    };

    [Theory(DisplayName = "T-0798 P5: böses SVG wird bereinigt – kein Skript, keine on…-Attribute, kein foreignObject, keine Verweise nach außen; Kreis bleibt")]
    [MemberData(nameof(Boese))]
    public void Svg_boese(string fall, string svg, string verboten)
    {
        var s = SvgSauber.Bereinige(svg, out var weg);
        log.WriteLine($"{fall}: {s}"); log.WriteLine("  entfernt: " + string.Join("; ", weg));
        Assert.NotNull(s);
        Assert.DoesNotContain(verboten, s, StringComparison.OrdinalIgnoreCase);
        foreach (var w in new[] { "<script", "onload", "onclick", "javascript", "foreignObject", "iframe", "http://example", "https://example", "@import", "<set", "<animate", "data:image/svg" })
            Assert.DoesNotContain(w, s, StringComparison.OrdinalIgnoreCase);
        Assert.NotEmpty(weg);
        var doc = XDocument.Parse(s);
        Assert.True(doc.Descendants().Any(e => e.Name.LocalName is "circle" or "rect"), "die eigentliche Zeichnung bleibt");
    }

    [Fact(DisplayName = "T-0798 P5: harmloses SVG (Verlauf, style mit url(#id), use #id, Text, eingebettetes PNG) bleibt unverändert")]
    public void Svg_harmlos_unveraendert()
    {
        var s = SvgSauber.Bereinige(Harmlos, out var weg);
        Assert.NotNull(s); Assert.Empty(weg);
        Assert.True(XNode.DeepEquals(XDocument.Parse(Harmlos).Root, XDocument.Parse(s).Root), s);
    }

    [Fact(DisplayName = "T-0798 P5: Kurs-Webseite und SCORM-Paket enthalten das SVG nur bereinigt (harmloses SVG kommt vollständig an)")]
    public void Kurs_export_bereinigt()
    {
        var dir = Directory.CreateTempSubdirectory("trendo-t0798-");
        try
        {
            var boese = Path.Combine(dir.FullName, "boese.svg"); File.WriteAllText(boese, """<svg xmlns="http://www.w3.org/2000/svg" onload="alert(1)"><script>alert(2)</script><circle r="5"/></svg>""");
            var gut = Path.Combine(dir.FullName, "gut.svg"); File.WriteAllText(gut, Harmlos);
            var lek = new KursLektion { Titel = "Bilder" };
            lek.Bloecke.Add(new KursBlock { Id = "b-boese", Art = "bild", Bild = boese, Text = "böse" });
            lek.Bloecke.Add(new KursBlock { Id = "b-gut", Art = "bild", Bild = gut, Text = "gut" });
            var k = new Kurs { Titel = "SVG-Test", Kapitel = [new KursKapitel { Lektionen = [lek] }] };
            var html = KursHtml.Html(k);
            var json = JsonNode.Parse(System.Text.RegularExpressions.Regex.Match(html, "<script id=\"k-data\" type=\"application/json\">(.*?)</script>", System.Text.RegularExpressions.RegexOptions.Singleline).Groups[1].Value.Replace("<\\/", "</"))!;
            string Bild(string id) => Encoding.UTF8.GetString(Convert.FromBase64String(json["bilder"]![id]!.GetValue<string>().Split(',')[1]));
            var b = Bild("b-boese"); log.WriteLine(b);
            Assert.DoesNotContain("script", b); Assert.DoesNotContain("onload", b); Assert.Contains("circle", b);
            Assert.True(XNode.DeepEquals(XDocument.Parse(Harmlos).Root, XDocument.Parse(Bild("b-gut")).Root));
        }
        finally { dir.Delete(true); }
    }

    // ---------- Korrekturrunde 1 ----------

    [Theory(DisplayName = "T-0798 K1 M1: (m·x + q)^a mit |m| ≠ 1 nahe a = −1 – Wert stimmt und die Gegenrechnung ist grün (vorher NaN, Probe gelb)")]
    [InlineData("(3-3x)^(-0,99)", "0", "1", 0.99)]
    [InlineData("(3x-3)^(-0,99)", "1", "2", 0.99)]
    [InlineData("(3-3x)^(-0,9)", "0", "1", 0.9)]
    public void K1_gegenrechnung_steigung(string f, string von, string bis, double b)
    {
        var l = R(MatheArt.Integrieren, f, von, bis); Zeige(l);
        var soll = Math.Pow(3, -b) / (1 - b); // ∫₀¹ (3t)^(−b) dt
        var ist = double.Parse(l.Ergebnis.Split('≈')[^1].Trim().Replace(".", "").Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(soll, ist, 6);
        Assert.True(l.ProbeOk, string.Join(" | ", l.Proben.Select(p => p.Text)));
    }

    [Fact(DisplayName = "T-0798 K1 M2: irrationaler Grenzwert nur als „≈ …“, kein vorgetäuschter Bruch; echte Brüche bleiben")]
    public void K1_kein_falscher_bruch()
    {
        var l = R(MatheArt.Integrieren, "(3-3x)^(-0,99)", "0", "1"); Zeige(l);
        Assert.DoesNotContain("/", l.Ergebnis.Split(" dx")[1]);
        Assert.Contains("dx ≈ 33,7015564", l.Ergebnis);
        Assert.EndsWith("= 100", R(MatheArt.Integrieren, "(x-1)^(-0,99)", "1", "2").Ergebnis);
        Assert.EndsWith("= 15/4 ≈ 3,75", R(MatheArt.Integrieren, "x^(-2/3) + x^(1/3)", "0", "1").Ergebnis);
        Assert.EndsWith("= 3/2 ≈ 1,5", R(MatheArt.Integrieren, "x^(-1/3)", "0", "1").Ergebnis);
        Assert.EndsWith("= −1", R(MatheArt.Integrieren, "ln(x)", "0", "1").Ergebnis);
    }

    [Fact(DisplayName = "T-0798 K1 K1: grobe Abtastung zerreißt glatte Kurven nicht (sin mit n = 10 auf Nullstellen), Pole bleiben getrennt")]
    public void K1_grobe_abtastung()
    {
        var p = Trendo.Core.Calc.Plot("sin(x)", 0, 10 * Math.PI, 10);
        Assert.DoesNotContain(p, q => double.IsNaN(q.Y));
        Assert.DoesNotContain(Trendo.Core.Calc.Plot("x^9 - 50x", -3, 3.01, 7), q => double.IsNaN(q.Y));
        Assert.Contains(Trendo.Core.Calc.Plot("1/(x-1)", -10, 9.99, 20), q => double.IsNaN(q.Y));
        Assert.Contains(Trendo.Core.Calc.Plot("1/(x-1)^2", -10, 9.99, 20), q => double.IsNaN(q.Y) && Math.Abs(q.X - 1) < 1e-3);
        Assert.Contains(Trendo.Core.Calc.Plot("tan(x)", -1.7, 1.75, 9), q => double.IsNaN(q.Y));
    }

    [Fact(DisplayName = "T-0798 K1 K6: CSS-Escape in Darstellungsattributen (fill/stroke/mask/filter/clip-path/marker) wird entfernt")]
    public void K1_escape_in_attributen()
    {
        var svg = """<svg xmlns="http://www.w3.org/2000/svg"><rect width="2" height="2" fill="u\72l(http://e/x#a)" stroke="\75rl(http://e/s)" mask="u\rl(http://e/m)" filter="ur\l(http://e/f)" clip-path="\000075rl(http://e/c)" marker-end="u\72 l(http://e/k)"/></svg>""";
        var s = SvgSauber.Bereinige(svg, out var weg); log.WriteLine(s); log.WriteLine(string.Join("; ", weg));
        Assert.NotNull(s);
        Assert.DoesNotContain("\\", s); Assert.DoesNotContain("http://e", s);
        Assert.Contains("<rect", s);
        Assert.Equal(6, weg.Count(w => w.Contains("Escape")));
    }

    [Fact(DisplayName = "T-0798 K1 K3: eine Variable – (x + 1)^6000 wird ohne teure Vorabzählung sofort abgelehnt, (x + 1)^60 läuft")]
    public void K1_eine_variable_schnell()
    {
        var b = Polynom.Variable("x") + Polynom.Konstante(Bruch.Eins);
        b.Hoch(2);
        var sw = Stopwatch.StartNew();
        Assert.Throws<OverflowException>(() => b.Hoch(6000));
        log.WriteLine($"{sw.Elapsed.TotalMilliseconds:0.0} ms");
        Assert.True(sw.ElapsedMilliseconds < 50, $"{sw.ElapsedMilliseconds} ms");
        Assert.Equal(61, b.Hoch(60).Anzahl);
        Assert.Equal(61, (Polynom.Variable("x").Hoch(100) + Polynom.Konstante(Bruch.Eins)).Hoch(60).Anzahl); // dünn besetzt, große Spanne
    }
}

/// <summary>T-0799 K2: die Zeitmessungen aus T-0798 laufen nicht parallel zu anderen Klassen dieses Testlaufs.</summary>
[CollectionDefinition("T0798 Zeitmessung", DisableParallelization = true)]
public class T0798Zeitmessung { }
