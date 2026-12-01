using System.Diagnostics;
using System.Xml.Linq;
using Trendo.Core.Sys;
using Trendo.Core.Wissen;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0801 Mathe-/Kurs-Rest (Teil C), lange Pfade (Punkt 5) und Wörterbuch (Punkt 8). Die Fälle zu Punkt 1–5 und der Korrekturrunde 1 nutzen nur
/// Schnittstellen, die es schon vor T-0801 gab (Rot-Beleg gegen den alten Stand); die P8-Fälle nutzen die neue <c>Speller.Woerterbuch</c>
/// (Rot-Beleg für P8: App-Test <c>T0801AltRest_Ui.Text_pruefen_mit_werkzeugordner</c>).</summary>
[Collection("T0798 Zeitmessung")]
public class T0801MatheAltRestTests(ITestOutputHelper log)
{
    static Loesung R(MatheArt art, string e, string? von = null, string? bis = null) => MatheKern.Rechne(new MatheAuftrag(art, e, null, von, bis));

    // ---------- 1. Bruch beim uneigentlichen Integral ----------

    [Theory(DisplayName = "T-0801 P1 (Befund T-0798 M2): Grenzwert gliedweise – ein exakt herleitbarer Bruch wird gezeigt, auch wenn die Extrapolation über ganz F daneben liegt")]
    [InlineData("x^(-0.9)+x^(-0.85)+ln(x)", "0", "1", "47/3")]   // vorher ≈ 15,63163842 (falscher Wert, drei Geschwindigkeiten gemischt)
    [InlineData("x^(-0.99)+ln(x)", "0", "1", "99")]               // vorher „existiert vermutlich nicht (unsicher)“
    [InlineData("x^(-0.85)+ln(x)", "0", "1", "17/3")]             // Schutz: ging schon
    [InlineData("ln(x)", "0", "1", "−1")]                         // Schutz: ein Glied, wie bisher
    public void Bruch_gliedweise(string f, string von, string bis, string bruch)
    {
        var l = R(MatheArt.Integrieren, f, von, bis); log.WriteLine(l.Ergebnis);
        Assert.Contains(" = " + bruch, l.Ergebnis);
        Assert.DoesNotContain("existiert", l.Ergebnis);
    }

    [Theory(DisplayName = "T-0801 P1: kein erfundener Bruch – irrationale Grenzwerte bleiben „≈ …“")]
    [InlineData("(3-3x)^(-0.99)", "0", "1", "≈ 33,7015564")]   // (100/3)·3^0,01 (T-0798 K1)
    [InlineData("ln(x)", "0", "2", "≈ −0,61370564")]            // 2·ln 2 − 2
    [InlineData("(x-1)^(-1/3)+ln(x)", "1", "2", "≈ 1,88629436")] // 3/2 + 2·ln 2 − 1
    public void Kein_falscher_bruch(string f, string von, string bis, string erwartet)
    {
        var l = R(MatheArt.Integrieren, f, von, bis); log.WriteLine(l.Ergebnis);
        Assert.EndsWith(erwartet, l.Ergebnis);
        Assert.DoesNotContain("/", l.Ergebnis.Split('=', '≈').Last());
    }

    // ---------- 2. Potenzen nahe 5000 Gliedern ----------

    long Bester(Func<object?> lauf)
    {
        lauf(); // Aufwärmen (JIT)
        var best = long.MaxValue;
        for (var i = 0; i < 3; i++) { var sw = Stopwatch.StartNew(); lauf(); best = Math.Min(best, sw.ElapsedMilliseconds); log.WriteLine($"Lauf {i + 1}: {sw.ElapsedMilliseconds} ms"); }
        return best;
    }

    /// <summary>Referenz: der alte allgemeine Weg (bis T-0798) – Potenz durch Quadrieren, jedes Produkt zweier Glieder mit neuem Exponenten-Wörterbuch,
    /// Schlüssel-Text und Bruch-Multiplikation (mit ggT). Nachgebaut im Test, weil der Kern ihn nicht mehr enthält; im selben Lauf gemessen.</summary>
    static Dictionary<string, (SortedDictionary<string, int> E, Bruch C)> RefMal(Dictionary<string, (SortedDictionary<string, int> E, Bruch C)> a, Dictionary<string, (SortedDictionary<string, int> E, Bruch C)> b)
    {
        var r = new Dictionary<string, (SortedDictionary<string, int> E, Bruch C)>();
        foreach (var (ea, ca) in a.Values)
            foreach (var (eb, cb) in b.Values)
            {
                var e = new SortedDictionary<string, int>(ea, StringComparer.Ordinal);
                foreach (var (v, n) in eb) e[v] = e.GetValueOrDefault(v) + n;
                var k = string.Join("*", e.Select(kv => kv.Key + "^" + kv.Value));
                var c = ca * cb;
                if (r.TryGetValue(k, out var have)) { var s = have.C + c; if (s.IstNull) r.Remove(k); else r[k] = (have.E, s); } else if (!c.IstNull) r[k] = (e, c);
            }
        return r;
    }

    static Dictionary<string, (SortedDictionary<string, int> E, Bruch C)> RefHoch(string basis, int n)
    {
        var b = Polynom.Aus(TermLeser.Lies(basis))!.Glieder.ToDictionary(g => string.Join("*", g.Exp.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Key + "^" + kv.Value)),
            g => (new SortedDictionary<string, int>(g.Exp.ToDictionary(kv => kv.Key, kv => kv.Value), StringComparer.Ordinal), g.C));
        var r = new Dictionary<string, (SortedDictionary<string, int> E, Bruch C)> { [""] = (new SortedDictionary<string, int>(StringComparer.Ordinal), Bruch.Eins) };
        while (n > 0) { if ((n & 1) == 1) r = RefMal(r, b); n >>= 1; if (n > 0) b = RefMal(b, b); }
        return r;
    }

    // T-0801 Korrekturrunde 2: Unter Volllast (16 Rechenschleifen) brauchte der neue Weg bis 167 ms – eine feste Grenze von 75 ms wackelte.
    // Jetzt relativ: alter Weg (Referenz) und neuer Weg im selben Lauf, je bester von 3 – Fremdlast trifft beide. Verlangt: neu ≤ 0,5 × alt
    // (gemessen ohne Last etwa 0,1–0,35). Dazu eine großzügige feste Obergrenze von 400 ms gegen grobe Rückschritte. Beide Ergebnisse müssen gleich sein.
    [Theory(DisplayName = "T-0801 P2: Potenz bzw. Produkt nahe der 5000-Glieder-Grenze höchstens halb so lange wie der alte Weg (im selben Lauf gemessen, bester von 3) und unter 400 ms")]
    [InlineData("(x+y+z+1)^28", 4495, "x+y+z+1", 28, null, 0)]
    [InlineData("(x/2+y/3+1)^64", 2145, "x/2+y/3+1", 64, null, 0)]
    [InlineData("(x+y+z+1)^14*(x+y+z+2)^14", 4495, "x+y+z+1", 14, "x+y+z+2", 14)]
    public void Potenz_schnell(string term, int glieder, string basis1, int n1, string? basis2, int n2)
    {
        Polynom? p = null; Dictionary<string, (SortedDictionary<string, int> E, Bruch C)>? alt = null;
        var neu = Bester(() => p = Polynom.Aus(TermLeser.Lies(term))); // frisches Term-Objekt: der Merker greift nicht
        var ref_ = Bester(() => alt = basis2 is null ? RefHoch(basis1, n1) : RefMal(RefHoch(basis1, n1), RefHoch(basis2, n2)));
        log.WriteLine($"{term}: {p?.Anzahl} Glieder, neu bester Lauf {neu} ms, alter Weg {ref_} ms, Verhältnis {(double)neu / Math.Max(1, ref_):0.00}");
        Assert.Equal(glieder, p!.Anzahl);
        Assert.Equal(glieder, alt!.Count);
        foreach (var (e, c) in p.Glieder) Assert.Equal(alt[string.Join("*", e.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Key + "^" + kv.Value))].C, c);
        Assert.True(neu <= 0.5 * ref_, $"neu {neu} ms, alter Weg {ref_} ms");
        Assert.True(neu < 400, $"{neu} ms");
    }

    [Fact(DisplayName = "T-0801 P2: Ergebnis der schnellen Potenz stimmt exakt (Einsetzen mit Brüchen gegen die Potenz der eingesetzten Basis)")]
    public void Potenz_exakt()
    {
        foreach (var (term, basis, n) in new[] { ("(2x+3y-5z+7)^28", "2x+3y-5z+7", 28), ("(x/2+y/3+1)^64", "x/2+y/3+1", 64), ("(x-y)^64", "x-y", 64), ("(x^2+x*y+y^2+x+y+1)^40", "x^2+x*y+y^2+x+y+1", 40) })
        {
            var p = Polynom.Aus(TermLeser.Lies(term))!;
            var werte = new Dictionary<string, Bruch> { ["x"] = new(2, 3), ["y"] = new(-5, 7), ["z"] = new(3) };
            var b = Polynom.Aus(TermLeser.Lies(basis))!.Wert(werte)!.Value;
            Assert.Equal(b.Hoch(n), p.Wert(werte)!.Value);
        }
        Assert.Null(Polynom.Aus(TermLeser.Lies("(x+y+z+1)^30"))); // 5456 Glieder: Grenze bleibt
    }

    [Fact(DisplayName = "T-0801 P2: (x − y)^64·(x + y)^64 – Ordnung ab Hochzahl 100 richtig und Probe grün (vorher „47855699958816x^100y^28 − …“, Probe rot)")]
    public void Hochzahl_ueber_99()
    {
        var l = R(MatheArt.Ausmultiplizieren, "(x-y)^64*(x+y)^64"); log.WriteLine(l.Ergebnis[..120]);
        Assert.StartsWith("x^128 − 64x^126y² + 2016x^124y⁴", l.Ergebnis);
        Assert.True(l.ProbeOk);
        var g = R(MatheArt.Ausmultiplizieren, "(x^2+x*y+y^2+x+y+1)^40");
        Assert.StartsWith("x^80 + 40x^79y", g.Ergebnis);
        Assert.True(g.ProbeOk);
    }

    // ---------- 3. Kleine Sprünge im Graphen ----------

    static List<double> Luecken(string f, int n = 600, double von = -10, double bis = 10) =>
        [.. Calc.Plot(f, von, bis, n).Where(p => double.IsNaN(p.Y)).Select(p => p.X)];

    [Fact(DisplayName = "T-0801 P3 (Befund T-0799): kleine, echte Sprünge werden getrennt – floor(x)/10⁷, sign(x)·10⁻⁹, sign(x − 0,1)·10⁻⁹")]
    public void Kleine_spruenge()
    {
        var a = Luecken("floor(x)/1e7"); log.WriteLine("floor/1e7: " + string.Join(" ", a.Select(v => v.ToString("0.###"))));
        Assert.Equal(20, a.Count);
        foreach (var k in Enumerable.Range(-9, 19)) Assert.Contains(a, v => Math.Abs(v - k) < 1e-6);
        var b = Luecken("sign(x)*1e-9"); log.WriteLine("sign·1e-9: " + string.Join(" ", b));
        Assert.NotEmpty(b); Assert.All(b, v => Assert.True(Math.Abs(v) < 1e-6, v.ToString()));
        var c = Luecken("sign(x-0.1)*1e-9", 7, -1, 2); log.WriteLine("sign(x−0,1)·1e-9: " + string.Join(" ", c));
        Assert.Single(c); Assert.True(Math.Abs(c[0] - 0.1) < 1e-6);
    }

    [Theory(DisplayName = "T-0801 P3: steile, stetige Kurven und Rechenrauschen bleiben verbunden")]
    [InlineData("atan(1e6*x)")]
    [InlineData("atan(1e9*x)")]
    [InlineData("sin(x)^2+cos(x)^2-1")]
    [InlineData("(x+1e5)-x-1e5")]
    [InlineData("(x+1e-9)-x")]
    [InlineData("1/(x^2+1e-9)")]
    [InlineData("x^9")]
    [InlineData("exp(x)")]
    public void Stetig_verbunden(string f)
    {
        foreach (var n in new[] { 8, 600, 5000 }) Assert.Empty(Luecken(f, n));
    }

    // ---------- 4. SvgSauber und Backslash ----------

    [Fact(DisplayName = "T-0801 P4 (Befund T-0798 K6): harmlose Namen mit Backslash bleiben (id, class, font-family), Verweise mit Escape fallen weiter weg")]
    public void Svg_backslash()
    {
        const string svg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><text id="titel\1" class="a\b" font-family="Font\ Name" x="1" y="5">Hallo</text><rect fill="u\72l(http://e/x#a)" width="2" height="2"/><rect stroke="url(#a)" mask="u\72l(http://e/m)" width="1" height="1"/></svg>""";
        var s = SvgSauber.Bereinige(svg, out var weg)!; log.WriteLine(s); log.WriteLine(string.Join("; ", weg));
        var x = XDocument.Parse(s); var ns = XNamespace.Get(SvgSauber.SvgNs);
        var t = x.Root!.Element(ns + "text")!;
        Assert.Equal("Font\\ Name", (string?)t.Attribute("font-family"));
        Assert.Equal("titel\\1", (string?)t.Attribute("id"));
        Assert.Equal("a\\b", (string?)t.Attribute("class"));
        var rects = x.Root.Elements(ns + "rect").ToList();
        Assert.Null(rects[0].Attribute("fill"));
        Assert.Null(rects[1].Attribute("mask"));
        Assert.Equal("url(#a)", (string?)rects[1].Attribute("stroke"));
    }

    [Theory(DisplayName = "T-0801 P4: Skript-Wörter bleiben auch in id/class/font-family gesperrt")]
    [InlineData("font-family", "javascript:alert(1)")]
    [InlineData("id", "x\\\" onload=\\\"alert(1)")]
    [InlineData("class", "a url(http://e/x)")]
    public void Svg_backslash_boese(string attr, string wert)
    {
        var svg = $"""<svg xmlns="http://www.w3.org/2000/svg"><text {attr}="{System.Security.SecurityElement.Escape(wert)}">x</text></svg>""";
        var s = SvgSauber.Bereinige(svg, out _)!; log.WriteLine(s);
        var t = XDocument.Parse(s).Root!.Element(XNamespace.Get(SvgSauber.SvgNs) + "text")!;
        Assert.All(t.Attributes(), a => { Assert.DoesNotContain("javascript", a.Value); Assert.DoesNotContain("http://", a.Value); Assert.NotEqual("onload", a.Name.LocalName); });
    }

    // ---------- 5. Pfade über 1024 Zeichen ----------

    sealed class LangerOrdner : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), "trendo-T0801-lang-" + Guid.NewGuid().ToString("N")[..8]);
        public string Ziel => Path.Combine(Root, "ziel");
        public string Link => Path.Combine(Root, "verkn");
        public string Tief(int laenge)
        {
            var t = Link; while (t.Length < laenge) t = Path.Combine(t, "Ordner-mit-einem-recht-langen-Namen-fuer-den-Test-" + t.Length.ToString("0000"));
            Directory.CreateDirectory(t); return t;
        }
        public LangerOrdner()
        {
            Directory.CreateDirectory(Ziel);
            var psi = new ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var a in new[] { "/c", "mklink", "/J", Link, Ziel }) psi.ArgumentList.Add(a);
            using var p = Process.Start(psi)!; p.WaitForExit(15000);
            if (new DirectoryInfo(Link).LinkTarget is null) throw new InvalidOperationException("Junction ließ sich nicht anlegen");
        }
        public void Dispose()
        {
            try { if (new DirectoryInfo(Link).LinkTarget is not null) Directory.Delete(Link); } catch (IOException) { } // nur die Verknüpfung
            try { Directory.Delete(Root, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    [Theory(DisplayName = "T-0801 P5: Endpfad löst eine Junction auch in langen Pfaden auf (400 und über 1024 Zeichen) – Datenordner-Prüfung und Laufwerks-Auflösung")]
    [InlineData(400)]
    [InlineData(1100)]
    public void Langer_pfad_endpfad(int laenge)
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows prüfbar"); return; } // T-0805: nicht still bestanden
        using var o = new LangerOrdner();
        var tief = o.Tief(laenge);
        var echtZiel = DataLocation.FinalPath(o.Ziel)!;
        var datei = Path.Combine(tief, "datei.txt");
        log.WriteLine($"Pfadlänge {datei.Length}");
        var a = new WindowsDiskResolver().FinalPath(datei);
        Assert.StartsWith(echtZiel + Path.DirectorySeparatorChar, a, StringComparison.OrdinalIgnoreCase);
        var b = DataLocation.FinalPath(datei);
        Assert.NotNull(b);
        Assert.StartsWith(echtZiel + Path.DirectorySeparatorChar, b, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(DisplayName = "T-0801 P5: geschützter Ordner bleibt geschützt, auch über eine Junction in einem Pfad mit über 1024 Zeichen (vorher: nicht erkannt)")]
    public void Langer_pfad_schutz()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows prüfbar"); return; } // T-0805: nicht still bestanden
        using var o = new LangerOrdner();
        var tief = o.Tief(1100);
        ProtectedFolders.Protect(o.Ziel);
        Assert.True(ProtectedFolders.IsProtected(Path.Combine(o.Ziel, "a.txt")));
        Assert.True(ProtectedFolders.IsProtected(Path.Combine(tief, "neu.txt")), "über die Junction im langen Pfad nicht erkannt");
    }

    // ---------- 8. LibreOffice aus dem Trendo-Werkzeugordner (nur lesen) ----------

    [Fact(DisplayName = "T-0801 P8: Trendo findet LibreOffice und das deutsche Wörterbuch im echten Trendo-Werkzeugordner (nur Dateiprüfung, nichts gestartet, nichts geschrieben)")]
    public void LibreOffice_im_werkzeugordner()
    {
        var werkzeuge = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrendoWerkzeuge");
        var soffice = Vollpaket.IncludedPath(werkzeuge, "libreoffice");
        if (soffice is null || !File.Exists(soffice)) { Ueberspringen.Weil("kein LibreOffice im Trendo-Werkzeugordner."); return; }
        log.WriteLine("LibreOffice: " + Path.GetRelativePath(werkzeuge, soffice));
        var dic = Speller.Woerterbuch(werkzeuge);
        Assert.NotNull(dic);
        Assert.StartsWith(Path.Combine(werkzeuge, "libreoffice"), dic, StringComparison.OrdinalIgnoreCase);
        // echte Prüfung mit dem echten Wörterbuch (nur gelesen)
        var fehler = new Speller(dic!, Path.ChangeExtension(dic!, ".aff")).Mistakes("Das Haus ist schön. Ein Fehller steht hier.");
        log.WriteLine("vielleicht falsch: " + string.Join(", ", fehler));
        Assert.Contains("Fehller", fehler); Assert.DoesNotContain("Haus", fehler);
    }

    [Fact(DisplayName = "T-0801 P8: eine .dic ohne .aff im Werkzeugordner zählt nicht; mit beiden Dateien wird sie gewählt")]
    public void Woerterbuch_ohne_aff()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-T0801-wb-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            var d = Path.Combine(root, "libreoffice", "App", "libreoffice", "share", "extensions", "dict-de");
            Directory.CreateDirectory(d); File.WriteAllText(Path.Combine(d, "de_DE_frami.dic"), "1\nHaus\n");
            var w = Speller.Woerterbuch(root);
            Assert.False(w is not null && w.StartsWith(root, StringComparison.OrdinalIgnoreCase), "eine .dic ohne .aff darf nicht gewählt werden");
            File.WriteAllText(Path.Combine(d, "de_DE_frami.aff"), "SET UTF-8\n");
            Assert.Equal(Path.Combine(d, "de_DE_frami.dic"), Speller.Woerterbuch(root));
        }
        finally { try { Directory.Delete(root, true); } catch (IOException) { } }
    }

    // ---------- Korrekturrunde 1 (Gegenprüfung M1, K1): Gradgrenze 64 bleibt, kein Überlauf, Ordnung ohne feste Stellenzahl ----------
    // Erwartet ist jeweils das Ergebnis von main 526981c89 (vor T-0801); nur x^128 in der Probe und die Ordnung ab Hochzahl 100 sind neu.

    [Theory(DisplayName = "T-0801 KR1 M1: Gleichungen mit Hochzahl über 64 als Monom werden wie auf main gelöst (nicht „Grad 65 … bis Grad 64“)")]
    [InlineData("x^65=2", "x = 2^(1/65) ≈ 1,01072086")]
    [InlineData("x^100=1", "x₁ = 1;  x₂ = −1")]
    [InlineData("2*x^70=4", "x₁ = 2^(1/70) ≈ 1,00995129;  x₂ = −2^(1/70) ≈ −1,00995129")]
    [InlineData("x^10000=1", "x₁ = 1;  x₂ = −1")]
    [InlineData("(x^10000)^64=1", "x₁ = 1;  x₂ = −1")]
    public void Kr1_gleichung_wie_main(string g, string erwartet)
    {
        var l = R(MatheArt.Gleichung, g); log.WriteLine(l.Ergebnis);
        Assert.Equal(erwartet, l.Ergebnis);
        Assert.True(l.ProbeOk);
    }

    [Fact(DisplayName = "T-0801 KR1 M1: Ausmultiplizieren, Vereinfachen, Ableiten mit großen Hochzahlen wie auf main (kein Überlauf „1/x^…“, Probe grün, Ableitung kompakt)")]
    public void Kr1_grosse_hochzahlen_wie_main()
    {
        var a = R(MatheArt.Ausmultiplizieren, "(((x^10000)^64)^64)^64"); log.WriteLine(a.Ergebnis);
        // T-0803: Die Gleitkomma-Probe war hier nur scheinbar grün („0 und 0“ bei 0,7^2621440000) – jetzt ehrlich gelb (nicht sicher geprüft), Ergebnis wie main
        Assert.Equal("x^2621440000", a.Ergebnis); Assert.True(a.Unsicher, string.Join(" | ", a.Proben.Select(p => p.Text)));
        var v = R(MatheArt.Vereinfachen, "(x^10000+1)^20-(x^10000+1)^20"); log.WriteLine(v.Ergebnis);
        Assert.Equal("0", v.Ergebnis); Assert.True(v.Unsicher, string.Join(" | ", v.Proben.Select(p => p.Text)));
        var d = R(MatheArt.Ableiten, "(x^100+1)^3"); log.WriteLine(d.Ergebnis);
        Assert.Equal("f'(x) = 300x^99(x^100 + 1)²", d.Ergebnis);
        Assert.Null(Polynom.Aus(TermLeser.Lies("x^100"))); // Gradgrenze 64 im normalen Weg
    }

    [Fact(DisplayName = "T-0801 KR1: Hochzahl-Überlauf wird abgefangen – (((((x^64)^64)^64)^64)^64)^64 ergibt x^68719476736 statt x⁰ (auch auf main falsch)")]
    public void Kr1_kein_ueberlauf()
    {
        var l = R(MatheArt.Ausmultiplizieren, "(((((x^64)^64)^64)^64)^64)^64"); log.WriteLine(l.Ergebnis);
        Assert.Equal("x^68719476736", l.Ergebnis);
    }

    [Fact(DisplayName = "T-0801 KR1 K1: Ordnung gleich hoher Glieder ab Hochzahl 100 000 richtig (größere Hochzahl von x zuerst)")]
    public void Kr1_ordnung_grosse_hochzahl()
    {
        var l = R(MatheArt.Ausmultiplizieren, "((x^64)^64)^48*((y^64)^64)^27+((x^64)^64)^27*((y^64)^64)^48"); log.WriteLine(l.Ergebnis);
        Assert.Equal("x^196608y^110592 + x^110592y^196608", l.Ergebnis);
    }
}
