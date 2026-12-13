using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;
using Trendo.Core.Lernen;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829d2: Befunde der Abnahme von „Nachhilfe“ und „Quiz“ – Eingaben so, wie Lernende sie wirklich tippen, dazu Gegenproben.</summary>
public class T0829d2_Fix
{
    static Nachhilfe.Item Bruch(string soll, string frage = "Rechne und kürze: 1/3 + 4/6 = ?") => new(frage, [soll], "", [], "bruch");
    static Nachhilfe.Item Zahl(string soll, string? einheit, string frage = "Wie groß ist es?") => new(frage, [soll], "", [], "zahl", einheit);
    static Nachhilfe.Item Fest(string anfang) => Nachhilfe.Themen.Where(t => t.Items is not null).SelectMany(t => t.Items!).Single(i => i.Frage.StartsWith(anfang, StringComparison.Ordinal));
    static int Ggt(int a, int b) => b == 0 ? a : Ggt(b, a % b);

    // ---------- 1 Brüche ----------

    [Fact(DisplayName = "T-0829d2 Bruch: ganze Ergebnisse gelten als „1“, unechte Brüche auch gemischt – 2000 Aufgaben mit echten Eingaben")]
    public void Bruch_wie_getippt()
    {
        var r = new Random(1); var ganz = 0; var gemischt = 0; var t = Nachhilfe.ThemaById("m-bruchplus")!;
        for (var i = 0; i < 2000; i++)
        {
            var x = t.Generator!(r); var m = Regex.Match(x.Frage, @"(\d+)/(\d+) \+ (\d+)/(\d+)"); int G(int k) => int.Parse(m.Groups[k].Value);
            int z = G(1) * G(4) + G(3) * G(2), n = G(2) * G(4), g = Ggt(z, n); z /= g; n /= g;
            string getippt = n == 1 ? $"{z}" : $"{z}/{n}";
            Assert.True(Nachhilfe.Vergleiche(x, getippt).Richtig, $"{x.Frage} {getippt}");
            Assert.StartsWith(getippt, Nachhilfe.Musterloesung(x)); Assert.DoesNotContain("/1 ", Nachhilfe.Musterloesung(x) + " "); Assert.DoesNotContain("/1.", x.Erklaerung);
            if (n == 1) { ganz++; Assert.False(Nachhilfe.Vergleiche(x, $"{z + 1}").Richtig); Assert.False(Nachhilfe.Vergleiche(x, "1/2").Richtig); }
            else if (z > n) { gemischt++; Assert.True(Nachhilfe.Vergleiche(x, $"{z / n} {z % n}/{n}").Richtig); Assert.True(Nachhilfe.Vergleiche(x, $"{z / n} und {z % n} / {n}").Richtig); Assert.False(Nachhilfe.Vergleiche(x, $"{z / n} {z % n + 1}/{n}").Richtig); Assert.False(Nachhilfe.Vergleiche(x, $"{z / n}").Richtig); Assert.Contains($"{z / n} {z % n}/{n}", Nachhilfe.Musterloesung(x)); }
        }
        Assert.True(ganz > 50 && gemischt > 200, $"{ganz} {gemischt}");
    }

    [Fact(DisplayName = "T-0829d2 Bruch: nicht gekürzt, Kommazahl, gemischte Zahl mit unechtem Rest, „erweitere auf Viertel“")]
    public void Bruch_Rueckmeldungen()
    {
        Assert.Contains("kürzen", Nachhilfe.Vergleiche(Bruch("1/1"), "6/6").Rueckmeldung); Assert.Contains("kürzen", Nachhilfe.Vergleiche(Bruch("7/6"), "1 2/12").Rueckmeldung);
        Assert.Contains("Ganze", Nachhilfe.Vergleiche(Bruch("13/6"), "1 7/6").Rueckmeldung); Assert.False(Nachhilfe.Vergleiche(Bruch("13/6"), "1 7/6").Richtig);
        var k = Nachhilfe.Vergleiche(Bruch("3/4"), "0,75"); Assert.False(k.Richtig || k.Zaehlt); Assert.Contains("keine Kommazahl", k.Rueckmeldung);
        Assert.True(Nachhilfe.Vergleiche(Bruch("1"), "1").Richtig); Assert.True(Nachhilfe.Vergleiche(Bruch("1/1"), "1,0").Richtig); Assert.True(Nachhilfe.Vergleiche(Bruch("-7/6"), "-1 1/6").Richtig); Assert.False(Nachhilfe.Vergleiche(Bruch("-7/6"), "1 1/6").Richtig);
        var e = Bruch("2/4", "Erweitere 1/2 auf Viertel."); Assert.True(Nachhilfe.Vergleiche(e, "2/4").Richtig); var h = Nachhilfe.Vergleiche(e, "1/2"); Assert.False(h.Richtig); Assert.DoesNotContain("kürzen", h.Rueckmeldung);
        Assert.False(Nachhilfe.Vergleiche(Bruch("7/6"), "1 1/0").Zaehlt); Assert.False(Nachhilfe.Vergleiche(Bruch("7/6"), "99999999999999999999 1/6").Richtig);
        var d = new ProgramDocument("STUDIO-TUTOR-01", "T", Nachhilfe.Neu("mathe", 7)); // eigene Übung mit gemischter Zahl als Lösung
        var u = Nachhilfe.UebungAnlegen(d, "m-bruchplus", "Rechne: 1/2 + 2/3", "1 1/6", "", [], "eigen"); Assert.True(Nachhilfe.Pruefen(d, "7/6").Richtig);
        Assert.True(Nachhilfe.VerraetLoesung("Das ergibt 1.", ["1/1"])); Assert.True(Nachhilfe.VerraetLoesung("Zusammen ist das ein Ganzes.", ["1/1"])); Assert.False(Nachhilfe.VerraetLoesung("1/3 ist dasselbe wie 2/6. Was ist 2 + 4?", ["1/1"]));
    }

    // ---------- 3 Einheiten ----------

    [Theory(DisplayName = "T-0829d2 Einheiten: übliche Schreibweisen gelten")]
    [InlineData("Grad", "93°", 93)] [InlineData("Grad", "93 °", 93)] [InlineData("Grad", "93 grad", 93)]
    [InlineData("Euro", "30 €", 30)] [InlineData("Euro", "30€", 30)] [InlineData("Euro", "30 EUR", 30)] [InlineData("Euro", "€ 30", 30)] [InlineData("Euro", "30,00 Euro", 30)] [InlineData("Euro", "dreißig Euro", 30)]
    [InlineData("cm²", "66 cm2", 66)] [InlineData("cm²", "66 cm^2", 66)] [InlineData("cm²", "66 qcm", 66)] [InlineData("cm²", "66 cm²", 66)] [InlineData("cm²", "66 Quadratzentimeter", 66)] [InlineData("cm²", "66 cm hoch 2", 66)]
    [InlineData("cm", "22 Zentimeter", 22)] [InlineData("cm", "22cm.", 22)] [InlineData("m", "1500 Meter", 1500)] [InlineData("km", "1,5 Kilometer", 1.5)] [InlineData("mm", "20 Millimeter", 20)]
    public void Einheit_gilt(string einheit, string eingabe, double wert) { var p = Nachhilfe.Vergleiche(Zahl(wert.ToString(System.Globalization.CultureInfo.InvariantCulture), einheit), eingabe); Assert.True(p.Richtig, p.Rueckmeldung); }

    [Theory(DisplayName = "T-0829d2 Einheiten: falsche Einheit wird genannt und zählt nicht als Versuch")]
    [InlineData("cm²", "66 cm")] [InlineData("cm²", "66 m2")] [InlineData("cm²", "66 cm3")] [InlineData("cm", "66 cm²")] [InlineData("cm", "66 Meter")] [InlineData("Euro", "66 %")] [InlineData("Euro", "66 Dollar")] [InlineData("Euro", "66 Cent")] [InlineData("Grad", "66 €")] [InlineData("km", "66 m")]
    public void Einheit_falsch(string einheit, string eingabe) { var p = Nachhilfe.Vergleiche(Zahl("66", einheit), eingabe); Assert.False(p.Richtig || p.Zaehlt); Assert.Contains("gefragt ist " + einheit, p.Rueckmeldung); }

    [Fact(DisplayName = "T-0829d2 Einheiten: Physik nimmt die Einheit aus der Aufgabe an, andere nicht; ohne Einheit bleibt „nur eine Zahl“")]
    public void Einheit_aus_der_Aufgabe()
    {
        var v = Zahl("35", null, "Ein Zug fährt 70 km in 2 Stunden. Wie schnell ist er (in km/h, nur die Zahl)?");
        Assert.True(Nachhilfe.Vergleiche(v, "35").Richtig); Assert.True(Nachhilfe.Vergleiche(v, "35 km/h").Richtig); Assert.False(Nachhilfe.Vergleiche(v, "35 km").Richtig); Assert.Contains("km/h", Nachhilfe.Vergleiche(v, "35 km").Rueckmeldung);
        Assert.True(Nachhilfe.Vergleiche(Zahl("6", null, "Wie groß ist die Dichte (in g/cm³, nur die Zahl)?"), "6 g/cm3").Richtig); Assert.True(Nachhilfe.Vergleiche(Zahl("6", null, "Wie groß ist die Spannung (in Volt, nur die Zahl)?"), "6 V").Richtig);
        Assert.Contains("ohne Einheit", Nachhilfe.Vergleiche(Zahl("21", null, "Rechne: 3 · 7 = ?"), "21 €").Rueckmeldung);
    }

    // ---------- 4 natürliche Antworten ----------

    [Theory(DisplayName = "T-0829d2 Wissen: richtige Antworten in natürlicher Form gelten")]
    [InlineData("Wie viele Monate hat", "12 Monate")] [InlineData("Wie viele Monate hat", "zwölf Monate.")] [InlineData("Wie viele Monate hat", "Es sind 12")]
    [InlineData("Wie viele Bundesländer", "16 Bundesländer")] [InlineData("Wie viele Bundesländer", "sechzehn Länder")] [InlineData("Wie viele Sinne", "5 Sinne")] [InlineData("Wie viele Sinne", "fünf")]
    [InlineData("Welcher Monat hat im normalen", "im Februar")] [InlineData("Welcher Monat hat im normalen", "der Februar")] [InlineData("Welcher Monat hat im normalen", "Es ist der Februar.")] [InlineData("Welche Jahreszeit kommt nach", "der Frühling")]
    [InlineData("Welche Himmelsrichtung ist auf", "im Norden")] [InlineData("Welche Himmelsrichtung ist auf", "der Norden")] [InlineData("Welche Himmelsrichtung liegt gegenüber", "der Osten")] [InlineData("In welcher Himmelsrichtung steht", "im Süden")]
    [InlineData("Welches Element hat das Zeichen Au", "das Gold")] [InlineData("Welches Element hat das Zeichen O?", "der Sauerstoff")] [InlineData("Welches Element hat das Zeichen Fe", "Das ist Eisen")] [InlineData("Mit welchem Organ denkst", "mit dem Hirn")] [InlineData("Mit welchem Organ atmest", "mit der Lunge")]
    public void Natuerlich(string frage, string eingabe) { var p = Nachhilfe.Vergleiche(Fest(frage), eingabe); Assert.True(p.Richtig, p.Rueckmeldung); Assert.DoesNotContain("Achte", p.Rueckmeldung); }

    [Theory(DisplayName = "T-0829d2 Wissen, Gegenprobe: nichts Falsches wird angenommen")]
    [InlineData("Wie viele Monate hat", "12 Tage")] [InlineData("Wie viele Monate hat", "11 Monate")] [InlineData("Wie viele Monate hat", "Monate")] [InlineData("Wie viele Monate hat", "12 Monate oder 13")] [InlineData("Wie viele Monate hat", "112 Monate")]
    [InlineData("Wie viele Bundesländer", "16 Städte")] [InlineData("Wie viele Sinne", "6 Sinne")] [InlineData("Wie viele Sinne", "5 Finger")]
    [InlineData("Welcher Monat hat im normalen", "im Januar")] [InlineData("Welcher Monat hat im normalen", "die Februar")] [InlineData("Welcher Monat hat im normalen", "nicht im Februar")] [InlineData("Welcher Monat hat im normalen", "im Februar oder März")]
    [InlineData("Welche Himmelsrichtung ist auf", "im Nordosten")] [InlineData("Welche Himmelsrichtung ist auf", "im Süden")] [InlineData("Welche Himmelsrichtung ist auf", "das Norden")]
    [InlineData("Welches Element hat das Zeichen Au", "der Gold")] [InlineData("Welches Element hat das Zeichen Au", "Silber")] [InlineData("Welches Element hat das Zeichen O?", "das Wasserstoff")] [InlineData("Mit welchem Organ denkst", "mit dem Herz")] [InlineData("Mit welchem Organ denkst", "die Gehirn")]
    public void Gegenprobe(string frage, string eingabe) => Assert.False(Nachhilfe.Vergleiche(Fest(frage), eingabe).Richtig);

    [Fact(DisplayName = "T-0829d2 Wissen: keine feste Aufgabe nimmt die Lösung einer anderen Aufgabe desselben Themas an")]
    public void Keine_Verwechslung()
    {
        foreach (var t in Nachhilfe.Themen.Where(t => t.Items is not null))
            foreach (var a in t.Items!)
                foreach (var b in t.Items!)
                    foreach (var x in b.Antworten.Where(x => !a.Antworten.Contains(x, StringComparer.OrdinalIgnoreCase)))
                        foreach (var f in new[] { "", "im ", "der ", "die ", "das ", "mit der ", "mit dem ", "Es ist ", "nach " })
                            Assert.False(Nachhilfe.Vergleiche(a, f + x).Richtig && !a.Antworten.Contains((f + x).ToLowerInvariant(), StringComparer.OrdinalIgnoreCase), $"{a.Frage} ← {f + x}");
    }

    [Fact(DisplayName = "T-0829d2 Kleinigkeiten: „Die“ am Satzanfang ohne Hinweis, Rechteck ist nie breiter als lang")]
    public void Satzanfang_und_Rechteck()
    {
        var die = Fest("___ Sonne scheint"); Assert.Equal("Richtig!", Nachhilfe.Vergleiche(die, "Die").Rueckmeldung); Assert.Equal("Richtig!", Nachhilfe.Vergleiche(die, "die").Rueckmeldung); Assert.False(Nachhilfe.Vergleiche(die, "Der").Richtig);
        Assert.False(Nachhilfe.Vergleiche(Fest("Wir gehen heute ___"), "Schwimmen").Richtig);
        var r = new Random(2); var t = Nachhilfe.ThemaById("m-rechteck")!;
        for (var i = 0; i < 500; i++) { var m = Regex.Match(t.Generator!(r).Frage, @"(\d+) cm lang und (\d+) cm breit"); Assert.True(int.Parse(m.Groups[1].Value) >= int.Parse(m.Groups[2].Value), m.Value); }
    }

    // ---------- 5 Antworten nur als Bild ----------

    internal const string Png = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";
    internal static Quiz Bildquiz(string typ = "auswahl") => new() { Titel = "Bilder", AntwortenMischen = false, FragenMischen = false, Bilder = new() { ["b1"] = Png, ["b2"] = Png, ["b3"] = Png },
        Fragen = [new() { Typ = typ, Text = "Welches Bild zeigt den Hund?", Bild = null, Antworten = [new() { Bild = "b1" }, new() { Bild = "b2", Richtig = typ is "auswahl" or "mehrfach" }, new() { Bild = "b3" }] }] };

    [Fact(DisplayName = "T-0829d2 Bildantworten: Lösung, Textexport und Moodle nennen „Bild B“, „Prüfen“ sagt es vorher, keine Frage geht verloren")]
    public void Bildantworten_benannt()
    {
        var q = Bildquiz(); var f = q.Fragen[0];
        Assert.Equal("Bild B", QuizKit.Loesung(f)); Assert.Equal("Bild A", QuizKit.Loesung(f, [1, 2, 0])); Assert.Equal("Bild A → Bild B → Bild C", QuizKit.Loesung(Bildquiz("reihenfolge").Fragen[0]));
        var text = QuizText.Write(q.Fragen); var (zurueck, aus) = QuizText.Parse(text); Assert.Empty(aus); Assert.Equal(["Bild A", "Bild B", "Bild C"], zurueck.Single().Antworten.Select(a => a.Text)); Assert.Equal("Bild B", zurueck[0].Antworten.Single(a => a.Richtig).Text);
        var gift = QuizGift.Write(q); Assert.Contains("=Bild B", gift); Assert.DoesNotContain("{ }", gift); Assert.Contains("// Frage 1:", gift); Assert.Single(QuizGift.Read(gift).Quiz.Fragen);
        var m = Bildquiz("mehrfach"); Assert.Contains("%Bild B", QuizGift.Write(m));
        Assert.Contains(QuizKit.Pruefen(q), x => !x.Fehler && x.Text.Contains("Bild A")); Assert.DoesNotContain(QuizKit.Pruefen(new Quiz { Fragen = [QuizKit.Neu("auswahl")] }), x => x.Text.Contains("Bild A"));
    }

    [Fact(DisplayName = "T-0829d2 Bildantworten: Reihenfolge aus Bildern wird nach dem Bild gewertet, nicht immer als richtig")]
    public void Bildreihenfolge()
    {
        var q = Bildquiz("reihenfolge"); var f = q.Fragen[0];
        Assert.Equal(1, QuizKit.Anteil(f, QuizEingabe.Folge(0, 1, 2))); Assert.Equal(0, QuizKit.Anteil(f, QuizEingabe.Folge(1, 2, 0))); Assert.Equal(1.0 / 3, QuizKit.Anteil(f, QuizEingabe.Folge(0, 2, 1)), 6);
    }

    // ---------- 6 Live ----------

    [Fact(DisplayName = "T-0829d2 Live: Abfragen enthalten keine Bilddaten; Bilder gibt es nur für die offene Frage und nur für Mitspielende")]
    public void Live_Bilder()
    {
        var q = Bildquiz(); q.AntwortenMischen = true; q.Fragen.Add(new() { Typ = "wahrfalsch", Text = "Zweite", Bild = "b3", Antworten = QuizKit.WahrFalsch(true) }); q.Bilder!["b2"] = Png[..^6] + "mAAA==";
        var l = new QuizLive(q, seed: 5); var key = l.Beitreten(l.Code, "Ada"); Assert.Throws<KeyNotFoundException>(() => l.Bild(key, 0, 1)); l.Starten();
        var z = l.Zustand(key).ToJsonString(); Assert.DoesNotContain("base64", z); Assert.DoesNotContain("b2", z); Assert.DoesNotContain("richtig", z); Assert.True(z.Length < 1500, z);
        for (var k = 0; k < 3; k++) { var (typ, daten) = l.Bild(key, 0, k + 1); Assert.Equal("image/png", typ); Assert.Equal(QuizBild.Bytes(q.Bilder[q.Fragen[0].Antworten[l.AntwortFolge[k]].Bild!]), daten); }
        Assert.Throws<KeyNotFoundException>(() => l.Bild("fremd", 0, 1)); Assert.Throws<KeyNotFoundException>(() => l.Bild(key, 1, 0)); Assert.Throws<KeyNotFoundException>(() => l.Bild(key, 0, 0)); Assert.Throws<KeyNotFoundException>(() => l.Bild(key, 0, 9)); Assert.Throws<KeyNotFoundException>(() => l.Bild(key, 0, -1));
        l.Aufloesen(); Assert.Equal("Bild " + (char)('A' + l.AntwortFolge.IndexOf(1)), (string?)l.Zustand(key)["loesung"]); l.Weiter(); Assert.NotEmpty(l.Bild(key, 1, 0).Daten); Assert.Throws<KeyNotFoundException>(() => l.Bild(key, 0, 1));
        l.Aufloesen(); l.Weiter(); Assert.Equal(QuizLive.Phase.Ende, l.Stand); Assert.Throws<KeyNotFoundException>(() => l.Bild(key, 1, 0));
    }

    [Fact(DisplayName = "T-0829d2 Live: Reihenfolge und Zuordnen mit 35 Einträgen werden voll gewertet; Code mit Leerzeichen gilt")]
    public void Live_viele_und_Code()
    {
        foreach (var typ in new[] { "reihenfolge", "zuordnen" })
        {
            var f = typ == "zuordnen" ? new QuizFrage { Typ = typ, Text = "?", Paare = [.. Enumerable.Range(0, 35).Select(i => new QuizPaar { Links = "L" + i, Rechts = "R" + i })] } : new QuizFrage { Typ = typ, Text = "?", Antworten = [.. Enumerable.Range(0, 35).Select(i => new QuizAntwort { Text = "E" + i })] };
            var l = new QuizLive(new Quiz { Fragen = [f] }, 3); var key = l.Beitreten($" {l.Code[..3]} {l.Code[3..]} ", "Ada"); l.Starten(); var folge = l.AntwortFolge;
            l.Antworten(key, new JsonObject { ["frage"] = 0, [typ == "zuordnen" ? "paare" : "folge"] = new JsonArray([.. Enumerable.Range(0, 35).Select(i => (JsonNode)folge.IndexOf(i))]) }); l.Aufloesen();
            Assert.Equal(1, l.Bestenliste()[0].Punkte);
        }
        var m = new QuizLive(new Quiz { Fragen = [QuizKit.Neu("auswahl")] }); Assert.Throws<InvalidOperationException>(() => m.Beitreten(m.Code + "1", "Bo")); Assert.Throws<InvalidOperationException>(() => m.Beitreten(m.Code[..5], "Bo"));
    }

    [Fact(DisplayName = "T-0829d2 Mischen: jede Reihenfolge außer der richtigen kommt gleich oft vor (Programm und Webseite)")]
    public void Mischen_gleichmaessig()
    {
        var f = new QuizFrage { Typ = "reihenfolge", Text = "?", Antworten = [new() { Text = "a" }, new() { Text = "b" }, new() { Text = "c" }] }; var q = new Quiz { Fragen = [f] };
        foreach (var start in new[] { 0, 5000000 })
        {
            var z = new Dictionary<string, int>(); const int n = 50000; for (var s = 0; s < n; s++) { var k = string.Concat(QuizKit.AntwortReihenfolge(q, f, start + s)); z[k] = z.GetValueOrDefault(k) + 1; }
            Assert.False(z.ContainsKey("012")); Assert.Equal(5, z.Count); Assert.All(z.Values, v => Assert.InRange(v, n / 5 * 0.95, n / 5 * 1.05));
        }
        f.Antworten = [new() { Text = "a" }, new() { Text = "b" }]; for (var s = 0; s < 50; s++) Assert.Equal([1, 0], QuizKit.AntwortReihenfolge(q, f, s)); // nur eine Möglichkeit
        f.Antworten = [new() { Text = "a" }, new() { Text = "a" }]; Assert.Equal(2, QuizKit.AntwortReihenfolge(q, f, 1).Count); // lauter gleiche Einträge: kein Hängen
        Assert.DoesNotContain("order.push(inp.order.shift", QuizHtml.PlayerJs);
    }

    // ---------- 7 Beschädigte Daten ----------

    [Theory(DisplayName = "T-0829d2 Beschädigt: Quiz, Kurs und Nachhilfe melden unlesbare Daten verständlich statt leer zu öffnen")]
    [InlineData("quiz", """{"quiz":{"titel":"X","fragen":[{"typ":"auswahl","text":"A","punkte":"zwei"}]}}""", "Frage 1")]
    [InlineData("quiz", """{"quiz":{"titel":"X","fragen":[{"typ":"auswahl","text":"A"},null]}}""", "Frage 2")]
    [InlineData("quiz", """{"quiz":{"titel":"X","fragen":[{"typ":"auswahl","text":"A","antworten":[null]}]}}""", "Frage 1")]
    [InlineData("quiz", """{"quiz":{"titel":null,"fragen":null}}""", "")] [InlineData("quiz", """{"quiz":"weg"}""", "")]
    [InlineData("kurs", """{"kurs":{"titel":"X","kapitel":[{"titel":"K","lektionen":[{"minuten":"fünf"}]}]}}""", "")] [InlineData("kurs", """{"kurs":{"kapitel":[null]}}""", "")] [InlineData("kurs", """{"kurs":{"kapitel":[{"lektionen":[{"bloecke":[{"art":"quiz","quiz":{"fragen":[null]}}]}]}]}}""", "")]
    [InlineData("nachhilfe", """{"fach":"mathe","klasse":5,"themen":"weg"}""", "")] [InlineData("nachhilfe", """{"fach":"mathe","klasse":5,"eigene":[null]}""", "")] [InlineData("nachhilfe", """{"fach":"mathe","klasse":5,"uebung":{"frage":"x","antworten":"1"}}""", "")] [InlineData("nachhilfe", """{"fach":"mathe","klasse":5,"themen":{"m-teilen":{"runden":"x"}}}""", "")]
    public void Beschaedigt(string was, string json, string nennt)
    {
        var d = (JsonObject)JsonNode.Parse(json)!; var e = Assert.Throws<BizDatenException>(() => { if (was == "quiz") QuizKit.DatenPruefen(d["quiz"]); else if (was == "kurs") KursKit.DatenPruefen(d["kurs"]); else Nachhilfe.DatenPruefen(d); });
        Assert.Contains(nennt, e.Message); Assert.DoesNotMatch(@"System\.|JSON|Path|could not|null", e.Message);
    }

    [Fact(DisplayName = "T-0829d2 Beschädigt, Gegenprobe: neue, alte und volle Dokumente gelten; „null“ in Listen stürzt beim Lesen nicht ab")]
    public void Heile_Daten()
    {
        QuizKit.DatenPruefen(null); QuizKit.DatenPruefen(new Quiz().ToJson()); QuizKit.DatenPruefen(Bildquiz().ToJson()); QuizKit.DatenPruefen(JsonNode.Parse("""{"titel":"Alt","fragen":[{"id":"a","typ":"auswahl","text":"A","antworten":[{"text":"x","richtig":true},{"text":"y"}]}],"unbekannt":1}"""));
        KursKit.DatenPruefen(null); KursKit.DatenPruefen(new Kurs { Kapitel = [new() { Lektionen = [new() { Bloecke = [new() { Art = "quiz", Quiz = Bildquiz() }, new()] }] }], Lernende = [new() { Name = "Ada" }] }.ToJson());
        var d = new ProgramDocument("STUDIO-TUTOR-01", "T", Nachhilfe.Neu("mathe", 5)); Nachhilfe.DatenPruefen(d.Data);
        for (var i = 0; i < 7; i++) { Nachhilfe.NaechsteUebung(d, new Random(i)); Nachhilfe.Pruefen(d, "99"); Nachhilfe.LoesungZeigen(d); } Nachhilfe.UebungAnlegen(d, "m-teilen", "Wie viel ist 8 : 4?", "2", "", ["Denk an 4 + 4."], "eigen"); Nachhilfe.EinstufungStarten(d); Nachhilfe.DatenPruefen(d.Data); Nachhilfe.DatenPruefen(new JsonObject());
        var q = Quiz.FromJson(JsonNode.Parse("""{"titel":null,"fragen":[null,{"typ":"auswahl","text":null,"antworten":[null,{"text":null}],"paare":null}]}""")); Assert.Single(q.Fragen); Assert.Equal("", q.Fragen[0].Antworten.Single().Text); _ = QuizKit.Pruefen(q);
        Assert.Throws<BizDatenException>(() => Quiz.Lesen(JsonNode.Parse("""{"fragen":[{"punkte":"x"}]}""")));
    }
}
