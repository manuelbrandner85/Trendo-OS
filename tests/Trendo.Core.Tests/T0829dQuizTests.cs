using System.Globalization;
using System.Text.Json.Nodes;
using Trendo.Core.Wissen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829d: Quiz – Reihenfolge, Schieberegler, Umfrage, Bilder, Antwortformen und Live-Spiel (ohne Netz).</summary>
public class T0829d_Quiz
{
    internal const string Png = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";
    static Quiz Neu(params QuizFrage[] f) => new() { Titel = "Test", FragenMischen = false, AntwortenMischen = false, Fragen = [.. f] };
    static QuizFrage Reihe() => new() { Typ = "reihenfolge", Text = "Von klein nach groß", Punkte = 2, Antworten = [new() { Text = "Maus" }, new() { Text = "Hund" }, new() { Text = "Elefant" }] };
    static QuizFrage Berg() => new() { Typ = "schieber", Text = "Wie hoch?", Schieber = new() { Von = 0, Bis = 9000, Schritt = 10, Ziel = 2960, Toleranz = 50, Einheit = "m" } };
    static QuizFrage Meinung() => new() { Typ = "umfrage", Text = "Wie war es?", Punkte = 3, Antworten = [new() { Text = "Gut" }, new() { Text = "Geht so" }] };
    static QuizFrage Wahl() => new() { Typ = "auswahl", Text = "2 + 2?", Antworten = [new() { Text = "4", Richtig = true }, new() { Text = "5" }] };

    [Fact(DisplayName = "Quiz: altes gespeichertes Quiz lädt und wird Zeichen für Zeichen gleich geschrieben – neue Felder erscheinen nur, wenn sie benutzt werden")]
    public void Old_quiz_is_unchanged()
    {
        const string alt = """{"titel":"Alt","beschreibung":"","fragen":[{"id":"aa","typ":"auswahl","text":"F?","antworten":[{"text":"A","richtig":true},{"text":"B","richtig":false}],"paare":[],"punkte":2,"sekunden":0,"erklaerung":"weil"}],"sekunden":20,"fragenMischen":true,"antwortenMischen":false,"bestehen":60,"tempoBonus":true,"maxPunkte":2}""";
        var q = Quiz.FromJson(JsonNode.Parse(alt)); Assert.Equal(alt, q.ToJsonText()); Assert.Equal(2, q.MaxPunkte); Assert.Null(q.Bilder);
    }

    [Fact(DisplayName = "Quiz: Reihenfolge zählt richtige Plätze, Schieberegler den Spielraum, Umfrage nie Punkte")]
    public void Scoring()
    {
        var r = Reihe(); Assert.Equal(1, QuizKit.Anteil(r, QuizEingabe.Folge(0, 1, 2))); Assert.Equal(1 / 3.0, QuizKit.Anteil(r, QuizEingabe.Folge(0, 2, 1)), 6); Assert.Equal(0, QuizKit.Anteil(r, QuizEingabe.Folge(0, 0, 0))); Assert.Equal(0, QuizKit.Anteil(r, new()));
        var s = Berg(); foreach (var (z, a) in new[] { (2960d, 1d), (3010, 1), (2910, 1), (3011, 0), (double.NaN, 0) }) Assert.Equal(a, QuizKit.Anteil(s, QuizEingabe.Wert(z)));
        Assert.Equal("2960 m (± 50)", QuizKit.Loesung(s)); Assert.Equal("Maus → Hund → Elefant", QuizKit.Loesung(r));
        var q = Neu(Reihe(), Berg(), Meinung()); Assert.Equal(3, q.MaxPunkte); Assert.Equal(0, QuizKit.Punkte(q, q.Fragen[2], QuizEingabe.Auswahl(0), 1));
        var sp = new QuizSpiel(q, 1); sp.Antworten(QuizEingabe.Folge(0, 1, 2), 1); sp.Antworten(QuizEingabe.Wert(0), 1); sp.Antworten(QuizEingabe.Auswahl(1), 1); Assert.Equal(67, sp.Prozent); Assert.True(sp.Bestanden); Assert.Equal([1], sp.Eingaben[2].Gewaehlt!);
        var u = new QuizSpiel(Neu(Meinung()), 1); u.Antworten(QuizEingabe.Auswahl(0), 1); Assert.True(u.NurUmfrage && u.Bestanden);
    }

    [Fact(DisplayName = "Quiz: eine Reihenfolge erscheint nie schon gelöst, eine Umfrage bleibt unvermischt")]
    public void Display_order()
    {
        var q = Neu(Reihe(), Meinung());
        for (var seed = 0; seed < 300; seed++) { var i = QuizKit.AntwortReihenfolge(q, q.Fragen[0], seed); Assert.NotEqual([0, 1, 2], i); Assert.Equal([0, 1, 2], i.Order()); Assert.Equal([0, 1], QuizKit.AntwortReihenfolge(q, q.Fragen[1], seed)); }
    }

    [Fact(DisplayName = "Quiz: Prüfung meldet unmögliche Schieberegler und fehlende Bilder, lässt Antworten nur mit Bild zu")]
    public void Checks()
    {
        List<string> F(QuizFrage f) => [.. QuizKit.Pruefen(Neu(f)).Where(x => x.Fehler).Select(x => x.Text)];
        Assert.Empty(F(Berg())); Assert.Empty(F(Reihe())); Assert.Empty(F(Meinung()));
        foreach (var t in new Action<QuizSchieber>[] { s => s.Bis = 0, s => s.Ziel = 9999, s => { s.Schritt = 1000; s.Toleranz = 1; }, s => s.Schritt = 0, s => s.Toleranz = -1 }) { var b = Berg(); t(b.Schieber!); Assert.NotEmpty(F(b)); }
        var w = Wahl(); w.Bild = "b9"; Assert.Contains(F(w), t => t.Contains("Bild fehlt"));
        var q = Neu(Wahl()); var id = QuizBild.Ablegen(q, Png); foreach (var a in q.Fragen[0].Antworten) { a.Text = ""; a.Bild = id; } Assert.DoesNotContain(QuizKit.Pruefen(q), x => x.Fehler);
    }

    [Fact(DisplayName = "Quiz: Textformat – Reihenfolge, Schieberegler und Umfrage überstehen Schreiben und Lesen")]
    public void Text_round_trip()
    {
        var q = Neu(Reihe(), Berg(), Meinung(), Wahl()); var (f, weg) = QuizText.Parse(QuizText.Write(q.Fragen)); Assert.Empty(weg); Assert.Equal(["reihenfolge", "schieber", "umfrage", "auswahl"], f.Select(x => x.Typ));
        Assert.Equal(["Maus", "Hund", "Elefant"], f[0].Antworten.Select(a => a.Text)); Assert.Equal(2, f[0].Punkte);
        var s = f[1].Schieber!; Assert.Equal((0, 9000, 10, 2960, 50, "m"), (s.Von, s.Bis, s.Schritt, s.Ziel, s.Toleranz, s.Einheit));
        (f, weg) = QuizText.Parse("S: Temperatur?\n-20 bis 40 = 21,5 ± 0,5 Grad\n\nS: Ohne Bereich?\n\nU: Nur eine\n- Ja"); Assert.Equal(21.5, Assert.Single(f).Schieber!.Ziel); Assert.Equal(2, weg.Count);
    }

    [Fact(DisplayName = "Quiz: GIFT schreibt den Schieberegler als Zahlenfrage und nennt, was Moodle nicht kennt")]
    public void Gift()
    {
        var g = QuizGift.Write(Neu(Reihe(), Berg(), Meinung(), Wahl())); Assert.Contains("{#2960:50}", g); Assert.Equal(2, g.Split('\n').Count(z => z.StartsWith("// Frage") && z.Contains("fehlt")));
        Assert.Equal("2 + 2?", Assert.Single(QuizGift.Read(g).Quiz.Fragen).Text);
    }

    [Fact(DisplayName = "Quiz: Bilder liegen nur einmal im Quiz, fremde Adressen und kaputte Daten werden abgelehnt, Unbenutztes verschwindet")]
    public void Pictures()
    {
        var q = Neu(Wahl(), Wahl()); var a = QuizBild.Ablegen(q, Png); Assert.Equal(a, QuizBild.Ablegen(q, Png)); q.Fragen[0].Bild = a; Assert.Single(q.Bilder!);
        foreach (var bad in new[] { "https://example.org/x.png", "data:image/svg+xml;base64,PHN2Zz48L3N2Zz4AAAAAAAAAAAAA", "data:image/png;base64,\" onerror=x xxxxxxxxxxxxxxxxxxx", "C:/bild.png", "", Png + new string('A', QuizBild.MaxZeichen) }) { Assert.False(QuizBild.Gueltig(bad)); Assert.Throws<InvalidDataException>(() => QuizBild.Ablegen(q, bad)); }
        var c = Quiz.FromJson(q.ToJson()); Assert.Equal(Png, c.BildDaten(c.Fragen[0].Bild)); Assert.Null(c.BildDaten("b7")); c.Fragen[0].Bild = null; QuizBild.Aufraeumen(c); Assert.Null(c.Bilder);
        var h = QuizHtml.Html(q); Assert.Contains("data:image/png;base64,", h); Assert.DoesNotContain("http://example", h);
    }

    [Fact(DisplayName = "Quiz: PDF mit allen acht Fragetypen, Bildern und Lösungsblatt entsteht – auch mit unlesbarem Bild")]
    public void Pdf()
    {
        var p = Path.Combine(Path.GetTempPath(), "quiz-" + Guid.NewGuid().ToString("N") + ".pdf"); var q = Neu([.. QuizKit.Typen.Select(t => QuizKit.Neu(t.Id))]); q.Fragen[0].Bild = QuizBild.Ablegen(q, Png); q.Fragen[1].Bild = QuizBild.Ablegen(q, "data:image/webp;base64,UklGRiIAAABXRUJQVlA4TAAAAAAAAAAAAAAA");
        try { QuizPdf.Write(q, p); Assert.True(new FileInfo(p).Length > 2000); } finally { File.Delete(p); }
    }

    [Fact(DisplayName = "Quiz: zehn Antwortflächen mit eigener Form und eigener Farbe, weiße Schrift überall mindestens 4,5 : 1")]
    public void Shapes()
    {
        Assert.Equal(10, QuizFormen.Alle.Select(f => f.Pfad).Distinct().Count()); Assert.Equal(10, QuizFormen.Alle.Select(f => f.Farbe).Distinct().Count());
        foreach (var f in QuizFormen.Alle)
        {
            double L(int i) { var c = int.Parse(f.Farbe.AsSpan(i, 2), NumberStyles.HexNumber) / 255.0; return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); }
            Assert.True(1.05 / (0.2126 * L(1) + 0.7152 * L(3) + 0.0722 * L(5) + 0.05) >= 4.5, f.Name);
        }
    }

    // ── Live-Spiel ──

    [Fact(DisplayName = "Live-Spiel: beitreten nur mit Code, Lösung erst nach der Auflösung, Punkte und Bestenliste stimmen")]
    public void Live_flow()
    {
        var t = new DateTime(2026, 1, 1); var q = Neu(Wahl(), Reihe(), Meinung()); q.Sekunden = 20; var l = new QuizLive(q, 5, () => t);
        Assert.Matches("^[0-9]{6}$", l.Code); Assert.Throws<InvalidOperationException>(l.Starten); Assert.Throws<InvalidOperationException>(() => l.Beitreten(l.Code == "000000" ? "1" : "000000", "Ada"));
        var a = l.Beitreten(l.Code, " Ada  L. "); var b = l.Beitreten(l.Code, "Ben"); Assert.Equal(["Ada L.", "Ben"], l.Namen); Assert.Throws<InvalidOperationException>(() => l.Beitreten(l.Code, "ada l.")); Assert.Throws<InvalidOperationException>(() => l.Beitreten(l.Code, " <> "));
        l.Starten(); var z = l.Zustand(a); Assert.Equal("frage", (string)z["stand"]!); foreach (var geheim in new[] { "richtig", "loesung", "erklaerung" }) Assert.DoesNotContain(geheim, z.ToJsonString());
        JsonObject W(int frage, int i) => new() { ["frage"] = frage, ["wahl"] = new JsonArray(i) };
        l.Antworten(a, W(0, 0)); Assert.Throws<InvalidOperationException>(() => l.Antworten(a, W(0, 0))); Assert.False(l.Pruefen()); l.Antworten(b, W(0, 1)); Assert.True(l.Pruefen()); Assert.Equal([1, 1], l.Verteilung());
        Assert.Equal("4", (string)l.Zustand(b)["loesung"]!); Assert.Equal([(1, "Ada L.", 1d), (2, "Ben", 0d)], l.Bestenliste()); Assert.Throws<InvalidOperationException>(() => l.Antworten(b, W(0, 0)));
        l.Weiter(); var folge = l.AntwortFolge; l.Antworten(b, new() { ["frage"] = 1, ["folge"] = new JsonArray([.. Enumerable.Range(0, 3).Select(i => (JsonNode)folge.IndexOf(i))]) });
        t = t.AddSeconds(21); Assert.Throws<InvalidOperationException>(() => l.Antworten(a, new() { ["frage"] = 1, ["folge"] = new JsonArray(0, 1, 2) })); Assert.True(l.Pruefen()); Assert.Equal((1, "Ben", 2d), l.Bestenliste()[0]);
        l.Weiter(); l.Antworten(a, W(2, 0)); l.Antworten(b, W(2, 0)); l.Pruefen(); Assert.Null(l.Zustand(a)["loesung"]); l.Weiter(); Assert.Equal(QuizLive.Phase.Ende, l.Stand); Assert.Equal(1, (int)l.Zustand(b)["platz"]!); Assert.Throws<InvalidOperationException>(() => l.Beitreten(l.Code, "Cem"));
        Assert.Throws<KeyNotFoundException>(() => l.Zustand("x"));
    }

    [Fact(DisplayName = "Live-Spiel: unsinnige Antworten stören nicht, Codes lassen sich nicht durchprobieren, höchstens 60 Mitspielende")]
    public void Live_limits()
    {
        var t = new DateTime(2026, 1, 1); var l = new QuizLive(Neu([.. QuizKit.Typen.Select(x => QuizKit.Neu(x.Id))]), 1, () => t); var falsch = l.Code == "111111" ? "222222" : "111111";
        for (var i = 0; i < 10; i++) Assert.Contains("stimmt nicht", Assert.Throws<InvalidOperationException>(() => l.Beitreten(falsch, "X", "g")).Message);
        Assert.Contains("Minute", Assert.Throws<InvalidOperationException>(() => l.Beitreten(l.Code, "X", "g")).Message); t = t.AddMinutes(1.1); l.Beitreten(l.Code, "X", "g");
        for (var i = 1; i < QuizLive.MaxSpieler; i++) l.Beitreten(l.Code, "S" + i); Assert.Throws<InvalidOperationException>(() => l.Beitreten(l.Code, "Zuviel"));
        var k = new QuizLive(l.Quiz, 1, () => t); var s = k.Beitreten(k.Code, new string('a', 500)); Assert.Equal(QuizLive.MaxName, k.Namen[0].Length); k.Starten();
        for (var i = 0; i < k.Reihenfolge.Count; i++)
        {
            k.Antworten(s, (JsonObject)JsonNode.Parse($$"""{"frage":{{i}},"wahl":[99,-5,"x",null,1.5,{}],"folge":[7,7,7],"paare":["a"],"luecken":[1,null],"zahl":"viel"}""")!); k.Pruefen(); Assert.Equal(QuizLive.Phase.Aufloesung, k.Stand); k.Weiter();
        }
        Assert.Equal(QuizLive.Phase.Ende, k.Stand); Assert.Contains("&lt;b&gt;", QuizLive.Seite("<b>"));
    }

    [Fact(DisplayName = "Quiz: Zeilenumbrüche in Frage und Antwort zerlegen das Textformat nicht")]
    public void Line_breaks_in_text()
    {
        var q = Neu(new QuizFrage { Typ = "auswahl", Text = "Erste Zeile\nzweite Zeile", Antworten = [new() { Text = "Ja\r\nwirklich", Richtig = true }, new() { Text = "Nein" }] });
        var f = Assert.Single(QuizText.Parse(QuizText.Write(q.Fragen)).Fragen); Assert.Equal("Erste Zeile zweite Zeile", f.Text); Assert.Equal(["Ja wirklich", "Nein"], f.Antworten.Select(a => a.Text)); Assert.True(f.Antworten[0].Richtig);
    }

    [Fact(DisplayName = "Quiz: bösartig lange Zeilen bremsen das Einlesen nicht, zu viele Antworten und Bilder mit riesigen Abmessungen werden abgelehnt")]
    public void Hostile_input()
    {
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var lang = string.Concat(Enumerable.Range(0, 380).Select(_ => "Z: Paare\n" + "a" + new string(' ', 4900) + "b\n\n")); QuizText.Parse(lang);
        var (_, aus) = QuizText.Parse("? " + new string('x', 2_000_000) + "\n+ a\n- b"); Assert.Contains(aus, a => a.Contains("länger als 5000"));
        foreach (var c in new[] { "{", "}", "=", "~", "\\", "{=a", "-> " }) QuizGift.Read(string.Concat(Enumerable.Repeat(c, 1_000_000 / c.Length)));
        Assert.True(uhr.Elapsed.TotalSeconds < 15, $"{uhr.Elapsed.TotalSeconds:0.0} s");
        var f = QuizKit.Neu("auswahl"); while (f.Antworten.Count <= QuizKit.MaxAntworten) f.Antworten.Add(new() { Text = "x" + f.Antworten.Count });
        Assert.Contains(QuizKit.Pruefen(new Quiz { Fragen = [f] }), b => b.Fehler && b.Text.StartsWith("Zu viele Antworten"));
        var png = new byte[64]; new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }.CopyTo(png, 0); png[17] = 1; png[21] = 1; // 65536 × 65536
        Assert.Throws<InvalidDataException>(() => QuizBild.Bytes("data:image/png;base64," + Convert.ToBase64String(png)));
    }
}
