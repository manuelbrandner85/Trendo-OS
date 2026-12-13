using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Lernen;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829d: neue Themen (unabhängig nachgerechnet), Fehlerliste, Einstufung, Bericht, Vorlesen/Sprechen.</summary>
public class T0829d_Nachhilfe
{
    static ProgramDocument Doc(string fach = "mathe", int klasse = 5) => new("STUDIO-TUTOR-01", "Test", Nachhilfe.Neu(fach, klasse));
    static string Loesung(JsonObject u) => ((JsonArray)u["antworten"]!)[0]!.GetValue<string>();

    // ── Rechnet den Aufgabentext selbst aus – ohne den Generator zu benutzen ──
    static double Z(string s) => double.Parse(s.Replace('−', '-').Replace(',', '.'), CultureInfo.InvariantCulture);
    static double[] Zahlen(string s) => [.. Regex.Matches(s, @"[−-]?\d+(?:,\d+)?").Select(m => Z(m.Value))];
    static (int Z, int N) Kuerzen(int z, int n) { int a = z, b = n; while (b != 0) (a, b) = (b, a % b); return (z / a, n / a); }
    static string Nachrechnen(string id, string f)
    {
        Match M(string p) { var m = Regex.Match(f, p); Assert.True(m.Success, id + ": " + f); return m; }
        string D(double v) => Math.Round(v, 6).ToString(CultureInfo.InvariantCulture);
        switch (id)
        {
            case "m-plusminus" or "m-abziehen" or "m-negativ" or "m-komma" or "m-addieren":
            { var m = M(@": ([−]?[\d,]+) ([+−]) ([\d,]+) ="); return D(m.Groups[2].Value == "+" ? Z(m.Groups[1].Value) + Z(m.Groups[3].Value) : Z(m.Groups[1].Value) - Z(m.Groups[3].Value)); }
            case "m-einmaleins" or "m-malnehmen": { var m = M(@"(\d+) · (\d+)"); return D(Z(m.Groups[1].Value) * Z(m.Groups[2].Value)); }
            case "m-runden": { var m = M(@"Runde (\d+) auf (\w+)"); var st = m.Groups[2].Value switch { "Zehner" => 10m, "Hunderter" => 100m, _ => 1000m }; return (Math.Round(decimal.Parse(m.Groups[1].Value) / st, MidpointRounding.AwayFromZero) * st).ToString("0"); }
            case "m-laengen": { var m = M(@"Wie viele (\w+) sind ([\d,]+) (\w+)\?"); double mm(string e) => e switch { "mm" => 1, "cm" => 10, "m" => 1000, _ => 1_000_000 }; return D(Z(m.Groups[2].Value) * mm(m.Groups[3].Value) / mm(m.Groups[1].Value)); }
            case "m-rechteck": { var z = Zahlen(f); return D(f.Contains("Umfang") ? z[0] + z[1] + z[0] + z[1] : z[0] * z[1]); }
            case "m-bruchplus": { var m = M(@"(\d+)/(\d+) \+ (\d+)/(\d+)"); int G(int i) => int.Parse(m.Groups[i].Value); var (z, n) = Kuerzen(G(1) * G(4) + G(3) * G(2), G(2) * G(4)); return $"{z}/{n}"; }
            case "m-dreisatz": { var z = Zahlen(f); return D(z[1] / z[0] * z[2]); }
            case "m-mittelwert": { var z = Zahlen(f); Assert.Equal(4, z.Length); return D(z.Average()); }
            case "m-winkel": { var z = Zahlen(f); var w = 180 - z[0] - z[1]; Assert.InRange(w, 1, 178); return D(w); }
            case "m-potenzen": { var m = M(@"(\d+)([²³⁴⁵⁶])"); return D(Math.Pow(Z(m.Groups[1].Value), "⁰¹²³⁴⁵⁶".IndexOf(m.Groups[2].Value[0]))); }
            case "m-zufall": { var z = Zahlen(f); var (a, n) = Kuerzen((int)z[0], (int)(z[0] + z[1])); return $"{a}/{n}"; }
            case "m-funktion": { var m = M(@"y = (−?\d+)x ([+−]) (\d+)\. Berechne y für x = (−?\d+)\."); var b = Z(m.Groups[3].Value) * (m.Groups[2].Value == "+" ? 1 : -1); return D(Z(m.Groups[1].Value) * Z(m.Groups[4].Value) + b); }
            case "m-quadratisch":
            {
                var m = M(@"x²(?: ([+−]) (\d*)x)? − (\d+) = 0"); var p = m.Groups[1].Success ? (m.Groups[2].Value == "" ? 1 : Z(m.Groups[2].Value)) * (m.Groups[1].Value == "+" ? 1 : -1) : 0; var q = -Z(m.Groups[3].Value);
                var w = Math.Sqrt(p * p / 4 - q); Assert.True(-p / 2 - w < 0); return D(-p / 2 + w); // p-q-Formel
            }
            case "m-ableitung": { var m = M(@"f\(x\) = (\d+)x([²³]) \+ (\d+)\. Berechne f'\((\d+)\)"); double F(double x) => Z(m.Groups[1].Value) * Math.Pow(x, m.Groups[2].Value == "²" ? 2 : 3) + Z(m.Groups[3].Value); var x0 = Z(m.Groups[4].Value); const double h = 1e-4; return Math.Round((F(x0 + h) - F(x0 - h)) / (2 * h), 3).ToString(CultureInfo.InvariantCulture); }
            case "p-tempo": { var z = Zahlen(f); return D(f.StartsWith("Ein Auto") ? z[0] * z[1] : z[0] / z[1]); }
            case "p-dichte": { var z = Zahlen(f); return D(z[0] / z[1]); }
            case "p-ohm": { var z = Zahlen(f); return D(f.StartsWith("Widerstand") ? z[0] * z[1] : z[0] / z[1]); }
            default: throw new Xunit.Sdk.XunitException("Kein Nachrechner für " + id);
        }
    }

    [Fact(DisplayName = "Nachhilfe: jede erzeugte Aufgabe der neuen Themen stimmt – 400 je Thema aus dem Text unabhängig nachgerechnet, keine negativen Ergebnisse in der Grundschule")]
    public void Generated_exercises_are_correct()
    {
        string[] alt = ["m-teilen", "m-kuerzen", "m-prozent", "m-gleichung", "m-pythagoras"]; // seit T-0782 geprüft
        var rng = new Random(4711);
        foreach (var t in Nachhilfe.Themen.Where(t => t.Generator is not null && !alt.Contains(t.Id)))
            for (var i = 0; i < 400; i++)
            {
                var x = t.Generator!(rng); var soll = Nachrechnen(t.Id, x.Frage); var ist = x.Antworten[0].Replace('−', '-').Replace(',', '.');
                if (soll.Contains('/')) { var getippt = soll.EndsWith("/1") ? soll[..^2] : soll; Assert.True(Nachhilfe.Vergleiche(x, getippt).Richtig && Nachhilfe.Musterloesung(x).Split(' ')[0] == getippt, $"{x.Frage} → {Nachhilfe.Musterloesung(x)}, getippt {getippt}"); } // T-0829d2: so, wie man es schreibt („1“, nicht „1/1“)
                else Assert.True(Math.Abs(double.Parse(ist, CultureInfo.InvariantCulture) - double.Parse(soll, CultureInfo.InvariantCulture)) < 1e-6, $"{x.Frage} → {ist}, soll {soll}");
                Assert.True(Nachhilfe.Vergleiche(x, x.Antworten[0]).Richtig, x.Frage);
                Assert.False(Nachhilfe.Vergleiche(x, "99999").Richtig);
                if (t.BisKlasse <= 5 && !soll.Contains('/')) Assert.True(double.Parse(soll, CultureInfo.InvariantCulture) >= 0, x.Frage);
                Assert.True(x.Hinweise.Count >= 2 && x.Erklaerung.Length > 8, x.Frage);
            }
    }

    [Fact(DisplayName = "Nachhilfe: jede feste Aufgabe ist eindeutig – alle erlaubten Antworten gelten, Auswahl enthält die Lösung, kein Hinweis verrät sie wörtlich")]
    public void Fixed_exercises_are_sound()
    {
        Assert.Equal(Nachhilfe.Themen.Count, Nachhilfe.Themen.Select(t => t.Id).Distinct().Count());
        foreach (var t in Nachhilfe.Themen)
        {
            Assert.Contains(Nachhilfe.Faecher, f => f.Id == t.Fach); Assert.True(t.VonKlasse <= t.BisKlasse);
            if (t.Items is null) { Assert.NotNull(t.Generator); continue; }
            Assert.True(t.Items.Count >= 4, t.Id); Assert.Equal(t.Items.Count, t.Items.Select(i => i.Frage).Distinct().Count());
            foreach (var i in t.Items)
            {
                Assert.All(i.Antworten, a => Assert.True(Nachhilfe.Vergleiche(i, a).Richtig, $"{i.Frage}: {a}"));
                if (i.Art != "wahl") { Assert.All(i.Hinweise, h => Assert.False(Nachhilfe.VerraetLoesung(h, i.Antworten, i.Frage), $"{i.Frage}: {h}")); continue; }
                var u = new JsonObject { ["thema"] = t.Id, ["frage"] = i.Frage, ["art"] = "wahl", ["antworten"] = new JsonArray(i.Antworten[0]) };
                var w = Nachhilfe.Auswahl(u); Assert.Contains(i.Antworten[0], w); Assert.InRange(w.Count, 2, 6); Assert.Equal(w.Count, w.Distinct().Count());
                Assert.Single(w, x => Nachhilfe.Vergleiche(i, x).Richtig); // genau ein Knopf ist richtig
            }
        }
    }

    [Fact(DisplayName = "Nachhilfe: sieben Fächer, jede Klasse von 1 bis 13 hat in Mathe Themen; der bisherige Pfad bleibt vorn")]
    public void Path_covers_more()
    {
        Assert.Equal(7, Nachhilfe.Faecher.Count); Assert.All(Nachhilfe.Faecher, f => Assert.Contains(Nachhilfe.Themen, t => t.Fach == f.Id));
        for (var k = 1; k <= 13; k++) Assert.NotEmpty(Nachhilfe.Pfad("mathe", k));
        Assert.Equal("m-einmaleins", Nachhilfe.Pfad("mathe", 5)[0].Id); Assert.Equal("m-teilen", Nachhilfe.Pfad("mathe", 5)[2].Id);
        Assert.True(Nachhilfe.Themen.Count >= 45);
    }

    [Fact(DisplayName = "Nachhilfe: falsche Aufgabe kommt in die Liste, lässt sich genau so nochmal üben und verschwindet erst bei richtig im ersten Versuch")]
    public void Retry_list()
    {
        var d = Doc(); Nachhilfe.ThemaWaehlen(d, "m-einmaleins"); Assert.Null(Nachhilfe.NochmalUeben(d));
        var u = Nachhilfe.NaechsteUebung(d); var frage = u["frage"]!.GetValue<string>(); var loesung = Loesung(u);
        Nachhilfe.Pruefen(d, "9999"); Assert.Equal(0, Nachhilfe.NochmalAnzahl(d));
        Assert.True(Nachhilfe.Pruefen(d, loesung).Richtig); Assert.Equal(1, Nachhilfe.NochmalAnzahl(d)); // erst im zweiten Versuch
        Nachhilfe.NaechsteUebung(d); var v = Nachhilfe.NochmalUeben(d)!; Assert.Equal(frage, v["frage"]!.GetValue<string>());
        Nachhilfe.Pruefen(d, "9999"); Nachhilfe.LoesungZeigen(d); Assert.Equal(1, Nachhilfe.NochmalAnzahl(d)); // nicht doppelt
        Nachhilfe.NochmalUeben(d); Assert.True(Nachhilfe.Pruefen(d, loesung).Richtig); Assert.Equal(0, Nachhilfe.NochmalAnzahl(d));
        d.Undo(); Assert.Equal(1, Nachhilfe.NochmalAnzahl(d));
        Assert.Null(Nachhilfe.KiSicht(d.Data)["nochmal"]); // die KI sieht keine Lösungen
    }

    [Fact(DisplayName = "Nachhilfe: die Wiederholungsliste bleibt auf 50 Aufgaben begrenzt und gilt je Fach")]
    public void Retry_list_is_bounded()
    {
        var d = Doc();
        for (var i = 0; i < 60; i++) { Nachhilfe.ThemaWaehlen(d, "m-malnehmen"); Nachhilfe.NaechsteUebung(d, new Random(i)); Nachhilfe.Pruefen(d, "1"); Nachhilfe.LoesungZeigen(d); }
        Assert.Equal(Nachhilfe.MaxNochmal, Nachhilfe.NochmalAnzahl(d)); Nachhilfe.FachWaehlen(d, "deutsch", 5); Assert.Equal(0, Nachhilfe.NochmalAnzahl(d));
    }

    [Fact(DisplayName = "Nachhilfe: Einstufung – Gekonntes wird „Vertraut“, das erste nicht sichere Thema wird Startpunkt; Geübtes bleibt unangetastet, Verlauf bleibt leer")]
    public void Placement_test()
    {
        var d = Doc("mathe", 5); Nachhilfe.EinstufungStarten(d, new Random(3)); var (_, von) = Nachhilfe.EinstufungStand(d); Assert.Equal(12, von);
        Assert.Null(Nachhilfe.KiSicht(d.Data)["einstufung"]); Assert.False(Nachhilfe.EinstufungAntwort(d, "  ").Zaehlt); Assert.Equal(1, Nachhilfe.EinstufungStand(d).Nummer);
        string? drittes = null;
        for (var i = 0; i < von; i++)
        {
            var a = Nachhilfe.EinstufungAufgabe(d)!; if (i == 4) drittes = a["thema"]!.GetValue<string>();
            var p = Nachhilfe.EinstufungAntwort(d, i < 4 || i == 5 ? Loesung(a) : null); Assert.DoesNotContain("falsch", p.Rueckmeldung, StringComparison.OrdinalIgnoreCase);
        }
        Assert.False(Nachhilfe.EinstufungLaeuft(d)); Assert.Equal(drittes, d.Text("thema")); Assert.Contains("5 von 12", Nachhilfe.EinstufungText(d));
        Assert.Equal("vertraut", Nachhilfe.Stand(d, Nachhilfe.Pfad("mathe", 5)[0]).Stufe); Assert.Equal("versucht", Nachhilfe.Stand(d, Nachhilfe.ThemaById(drittes)!).Stufe);
        Assert.Empty(d.List("verlauf")); Assert.Throws<InvalidOperationException>(() => Nachhilfe.EinstufungAntwort(d, "1"));
        d.Undo(); Assert.True(Nachhilfe.EinstufungLaeuft(d)); Nachhilfe.EinstufungBeenden(d); Assert.False(Nachhilfe.EinstufungLaeuft(d));
        foreach (var f in Nachhilfe.Faecher) for (var k = 1; k <= 13; k++) if (Nachhilfe.Pfad(f.Id, k).Count > 0) { var e = Doc(f.Id, k); Nachhilfe.EinstufungStarten(e, new Random(k)); Assert.InRange(Nachhilfe.EinstufungStand(e).Von, 2, 12); }
    }

    [Fact(DisplayName = "Nachhilfe: altes Dokument ohne die neuen Felder lädt, lässt sich üben und enthält danach nur, was gebraucht wird")]
    public void Old_documents_still_work()
    {
        var d = Doc("deutsch", 5); Assert.False(d.Data.ContainsKey("nochmal")); Assert.False(d.Data.ContainsKey("einstufung")); var vorher = d.Data.ToJsonString();
        Assert.Equal(0, Nachhilfe.NochmalAnzahl(d)); Assert.Equal("", Nachhilfe.EinstufungText(d)); Assert.Equal((0, 0), Nachhilfe.EinstufungStand(d)); Nachhilfe.EinstufungBeenden(d); Nachhilfe.Bericht(d); Assert.Equal(vorher, d.Data.ToJsonString());
        var u = Nachhilfe.NaechsteUebung(d); Nachhilfe.Pruefen(d, Loesung(u)); Assert.False(d.Data.ContainsKey("nochmal")); Assert.False(d.Data.ContainsKey("einstufung"));
    }

    [Fact(DisplayName = "Nachhilfe: Lernbericht nennt Stand, Tage und offene Aufgaben sachlich – auch ohne Daten, als PDF, ODT und DOCX lesbar")]
    public void Report()
    {
        var d = Doc("englisch", 5); Assert.Contains(Text(Nachhilfe.Bericht(d)), t => t.Contains("noch nichts geübt"));
        var u = Nachhilfe.NaechsteUebung(d); Nachhilfe.Pruefen(d, Loesung(u), new DateTime(2026, 11, 2)); var u2 = Nachhilfe.NaechsteUebung(d); Nachhilfe.Pruefen(d, "zzz", new DateTime(2026, 11, 3)); Nachhilfe.LoesungZeigen(d, new DateTime(2026, 11, 3));
        var b = Text(Nachhilfe.Bericht(d, new DateTime(2026, 11, 4)));
        Assert.Contains(b, t => t == "2 Aufgaben an 2 Tagen: 1 sofort richtig, 0 nach weiteren Versuchen, 1 mit Lösungsweg."); Assert.Contains(b, t => t.Contains(u2["frage"]!.GetValue<string>()) && t.Contains(Loesung(u2)));
        Assert.DoesNotContain(b, t => Regex.IsMatch(t, "schlecht|versagt|faul|mangelhaft", RegexOptions.IgnoreCase));
        var dir = Directory.CreateTempSubdirectory("nh-bericht").FullName;
        try
        {
            var doc = Nachhilfe.Bericht(d); Assert.True(TextPdf.Export(doc, Path.Combine(dir, "b.pdf")) >= 1); OdtFormat.Write(doc, Path.Combine(dir, "b.odt")); DocxFormat.Write(doc, Path.Combine(dir, "b.docx"));
            Assert.StartsWith("%PDF", File.ReadAllText(Path.Combine(dir, "b.pdf"))[..8]); Assert.Contains(Text(OdtFormat.Read(Path.Combine(dir, "b.odt"))), t => t.Contains("Lernbericht: Englisch"));
        }
        finally { Directory.Delete(dir, true); }
        static List<string> Text(TextDoc d) => [.. d.Blocks.OfType<Para>().Select(p => p.Text)];
    }

    [Theory(DisplayName = "Nachhilfe: Vorlesen spricht Rechenzeichen, Brüche und Lücken als Wörter")]
    [InlineData("Rechne: 4 · 3 = ?", "Rechne: 4 mal 3 ist gleich wie viel?")]
    [InlineData("Rechne: −3 − 8 = ?", "Rechne: minus 3 minus 8 ist gleich wie viel?")]
    [InlineData("Rechne und kürze: 1/2 + 1/4 = ?", "Rechne und kürze: 1 durch 2 plus 1 durch 4 ist gleich wie viel?")]
    [InlineData("Rechne: 17 : 5 = ?", "Rechne: 17 geteilt durch 5 ist gleich wie viel?")]
    [InlineData("Berechne: 2³ = ?", "Berechne: 2 hoch 3 ist gleich wie viel?")]
    [InlineData("She ___ tennis every day.", "She Lücke tennis every day.")]
    public void Read_aloud(string frage, string soll) => Assert.Equal(soll, Nachhilfe.Vorlesetext(frage));

    [Theory(DisplayName = "Nachhilfe: gesprochene Antwort wird zur passenden Eingabe")]
    [InlineData("zahl", "Zwölf.", "12")]
    [InlineData("zahl", " Das sind 42!", "42")]
    [InlineData("zahl", "minus drei", "-3")]
    [InlineData("zahl", "3 Komma 5", "3,5")]
    [InlineData("bruch", "drei durch vier", "3/4")]
    [InlineData("rest", "drei Rest zwei", "3 R 2")]
    [InlineData("text", "Schoolyard.", "Schoolyard")]
    [InlineData("zahl", "[Musik]", "")]
    public void Speech(string art, string gehoert, string soll) => Assert.Equal(soll, Nachhilfe.AusSprache(new JsonObject { ["art"] = art, ["thema"] = "m-einmaleins" }, gehoert));

    [Fact(DisplayName = "Nachhilfe: zu jedem Fach gibt es von jeder Klasse aus eine passende Klasse mit Themen")]
    public void Fitting_grade()
    {
        foreach (var f in Nachhilfe.Faecher) for (var k = 1; k <= 13; k++)
        {
            var p = Nachhilfe.PassendeKlasse(f.Id, k); Assert.NotEmpty(Nachhilfe.Pfad(f.Id, p)); if (Nachhilfe.Pfad(f.Id, k).Count > 0) Assert.Equal(k, p);
        }
    }

    [Fact(DisplayName = "Nachhilfe: angefangener Text bleibt beim Speichern, ist kein Rückgängig-Schritt, steht nicht in den Dokumentdaten und gilt nur für die offene Aufgabe")]
    public void Drafts()
    {
        var d = Doc(); Nachhilfe.NaechsteUebung(d, new Random(1)); var top = d.TopStep; var feld = Nachhilfe.AntwortFeld(Nachhilfe.Uebung(d));
        Nachhilfe.EntwurfSetzen(d, feld, "geheim42"); Nachhilfe.EntwurfSetzen(d, "ki", "Wie?"); Assert.True(d.Dirty); Assert.Equal(top, d.TopStep); Assert.DoesNotContain("geheim42", d.Data.ToJsonString());
        var f = Path.Combine(Path.GetTempPath(), "trendo-entwurf-" + Guid.NewGuid().ToString("N") + ".json");
        try { d.Save(f); Assert.Equal("geheim42", Nachhilfe.Entwurf(ProgramDocument.Load(d.Path!), feld)); } finally { File.Delete(d.Path ?? f); }
        Nachhilfe.EntwurfSetzen(d, "antwort:andere", "x"); Assert.Equal("", Nachhilfe.Entwurf(d, feld)); Assert.Equal("Wie?", Nachhilfe.Entwurf(d, "ki")); Nachhilfe.EntwurfSetzen(d, "ki", ""); Assert.Equal("", Nachhilfe.Entwurf(d, "ki"));
    }

    [Fact(DisplayName = "Nachhilfe: CSV ist entschärft und kommt unverändert zurück; überlange Zeilen und riesige Dateien werden begrenzt und genannt")]
    public void Csv_safe_and_bounded()
    {
        var d = Doc(); Nachhilfe.ThemaWaehlen(d, "m-prozent"); Nachhilfe.UebungAnlegen(d, "m-prozent", "=1+1 ist wie viel?", "-3|2", "@Weg; \"so\"", [], "eigen");
        var csv = Nachhilfe.CsvExport(d); Assert.Contains("\"'=1+1", csv); Assert.DoesNotContain(";\"=", csv); Assert.DoesNotContain(";\"@", csv);
        var z = Doc(); Assert.Equal(1, Nachhilfe.CsvImport(z, csv).Uebernommen);
        Assert.Equal(Nachhilfe.Eigene(d, "m-prozent")[0].Item.Frage, Nachhilfe.Eigene(z, "m-prozent")[0].Item.Frage); Assert.Equal(Nachhilfe.Eigene(d, "m-prozent")[0].Item.Erklaerung, Nachhilfe.Eigene(z, "m-prozent")[0].Item.Erklaerung);
        z.Data["eigene"]![0]!["frage"] = new string('1', 2_000_000); Assert.Equal(5000, Nachhilfe.Eigene(z, "m-prozent")[0].Item.Frage.Length); // verändertes Dokument
        var viel = string.Concat(Enumerable.Range(0, 1500).Select(i => $"Prozent berechnen;Aufgabe {i};{i}\n")) ; var (n, aus) = Nachhilfe.CsvImport(Doc(), "Prozent berechnen;" + new string('x', 6000) + ";1\n" + viel);
        Assert.Equal(1000, n); Assert.Contains(aus, a => a.Contains("länger als 5000")); Assert.Contains(aus, a => a.Contains("höchstens 1000"));
    }
}
