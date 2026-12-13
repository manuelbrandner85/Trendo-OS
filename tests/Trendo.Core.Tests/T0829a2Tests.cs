using System.Diagnostics;
using System.Text.Json.Nodes;
using Trendo.Core.Buero;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829a2: Befunde der Abnahme am Kern von „Bewerbung“ und „Karten“ – Anrede, Umbruch, Ersatzschrift, Einlesen, Listen, schlanke Kartendatei.</summary>
public class T0829a2_Kern
{
    [Fact(DisplayName = "T-0829a2: Zwischenstände einer Eingabe sind ein Rückgängig-Schritt; ein fremder Schritt dazwischen bleibt eigenständig; zurück zum Anfang hinterlässt keinen leeren Schritt")]
    public void Zwischenstaende()
    {
        var d = new Trendo.Core.Programs.ProgramDocument("X", "Test", new System.Text.Json.Nodes.JsonObject { ["t"] = "A", ["z"] = "1" });
        var s = d.EditWeiter("Text", j => j["t"] = "B", 0); s = d.EditWeiter("Text", j => j["t"] = "BC", s); Assert.NotEqual(0, s);
        Assert.True(d.Undo()); Assert.Equal("A", d.Text("t")); Assert.False(d.CanUndo); Assert.True(d.Redo()); Assert.Equal("BC", d.Text("t"));
        d.Set("z", "2"); d.EditWeiter("Text", j => j["t"] = "D", s);
        Assert.True(d.Undo()); Assert.Equal(("BC", "2"), (d.Text("t"), d.Text("z"))); Assert.True(d.Undo()); Assert.Equal("1", d.Text("z"));
        Assert.True(d.Undo()); Assert.Equal("A", d.Text("t"));
        s = d.EditWeiter("Text", j => j["t"] = "X", 0); Assert.Equal(0, d.EditWeiter("Text", j => j["t"] = "A", s)); Assert.False(d.CanUndo);
    }

    static Lebenslauf Cv() => CvBeispiel.Akte().Cv;
    static IEnumerable<SatzTeil> Text(Satz s) => s.Seiten.SelectMany(p => p.Teile).Where(t => t.Art == "text");
    static string Texte(Satz s) => string.Join("\n", Text(s).Select(t => t.Text));
    static void ImRahmen(Satz s, double rechts, double ab = 0) => Assert.All(Text(s).Where(t => t.X >= ab && t.Y < 285), t => Assert.True(t.X + t.W <= rechts + 0.6, $"„{t.Text[..Math.Min(30, t.Text.Length)]}“ endet bei {t.X + t.W:0.0} mm statt {rechts:0.0} mm"));

    [Theory(DisplayName = "T-0829a2: eigene Anrede steht genau einmal im Brief – auch nach dem Ändern von Anrede und Text auf der Seite")]
    [InlineData("Liebes Team,")]
    [InlineData("Liebe Frau Beispiel,")]
    [InlineData("Guten Morgen zusammen!")]
    [InlineData("Sehr geehrte Frau Muster,")]
    [InlineData("An das Team der Musterfirma")]
    public void Anrede_once(string anrede)
    {
        var a = CvBeispiel.Akte(); a.Anschreiben = "Mein Text steht hier.\n\nZweiter Absatz.";
        Assert.True(CvFeld.Setz(a, "brief.anrede", anrede)); Assert.True(CvFeld.Setz(a, "brief.text", "Neuer Text.\n\nZweiter Absatz.")); Assert.StartsWith(anrede, CvFeld.BriefTeile(a).Anrede);
        var t = Texte(CvSatz.Brief(a.Cv, a.Stelle, a.Anschreiben, new DateTime(2026, 12, 1)));
        Assert.Equal(2, t.Split(anrede).Length); Assert.Equal(anrede.StartsWith("Sehr") ? 2 : 1, t.Split("Sehr geehrte").Length); Assert.Equal("Neuer Text.\n\nZweiter Absatz.", CvFeld.BriefTeile(a).Text);
    }

    [Fact(DisplayName = "T-0829a2: ein Wort mit 20.000 Zeichen friert nichts ein und bleibt in der Spalte (Lebenslauf und Anschreiben)")]
    public void Long_word()
    {
        var cv = Cv(); cv.Person.Profil = new string('m', 20_000); var sw = Stopwatch.StartNew(); var s = CvSatz.Lebenslauf(cv); Assert.True(sw.Elapsed.TotalSeconds < 3, $"{sw.Elapsed.TotalSeconds:0.0} s");
        ImRahmen(s, 190); Assert.Equal(20_000, Text(s).Where(t => t.Feld == "person.profil").Sum(t => t.Text.Length));
        sw.Restart(); var b = CvSatz.Brief(cv, new CvStelle { Position = "Verkauf" }, "Guten Tag,\n\n" + new string('m', 20_000), new DateTime(2026, 12, 1)); Assert.True(sw.Elapsed.TotalSeconds < 3, $"Brief {sw.Elapsed.TotalSeconds:0.0} s"); ImRahmen(b, 195, 24);
    }

    [Theory(DisplayName = "T-0829a2: lange Überschriften, Zeitangaben und Sprachnamen brechen um statt über den Rand zu laufen")]
    [InlineData("klassisch")]
    [InlineData("modern")]
    [InlineData("kompakt")]
    public void Headings_and_dates_wrap(string layout)
    {
        var cv = Cv(); cv.Layout = layout; const string lang = "Ehrenamtliche Tätigkeiten und Engagement im Verein sowie in der Nachbarschaftshilfe der Gemeinde seit vielen Jahren";
        CvTeile.Aendern(cv, "beruf", a => a.Titel = lang); CvTeile.Aendern(cv, "kenntnisse", a => a.Titel = lang); cv.Stationen[0].Von = "seit dem Frühjahr des Jahres 2015"; cv.Stationen[0].Bis = "bis zum Ende der Elternzeit"; cv.Sprachen[0].Name = "Deutsche Gebärdensprache mit Zertifikat";
        var s = CvSatz.Lebenslauf(cv); var modern = layout == "modern"; ImRahmen(s, modern ? 192 : 190, modern ? 70 : 0);
        if (modern) Assert.All(Text(s).Where(t => t.X < 64), t => Assert.True(t.X + t.W <= 60, t.Text)); // Seitenleiste ist 64 mm breit
        else Assert.All(Text(s).Where(t => t.X < 21 && t.Feld.StartsWith("st.s1.")), t => Assert.True(t.X + t.W <= 20 + (layout == "kompakt" ? 30 : 36), t.Text)); // Datumsspalte
        Assert.True(Text(s).Count(t => t.Feld == "abschnitt.beruf") > 1); Assert.Equal(lang.ToUpperInvariant().Replace(" ", ""), string.Concat(Text(s).Where(t => t.Feld == "abschnitt.beruf").Select(t => t.Text)).Replace(" ", ""));
        // nichts liegt übereinander: Zeilen derselben Spalte halten Abstand
        foreach (var p in s.Seiten) foreach (var a in p.Teile.Where(t => t.Art == "text" && t.Text.Trim().Length > 0)) foreach (var b in p.Teile.Where(t => t.Art == "text" && t.Text.Trim().Length > 0 && t != a && t.Basis > a.Basis + 0.1))
            Assert.False(b.Basis - a.Basis < 2.4 && b.X < a.X + a.W - 0.3 && a.X < b.X + b.W - 0.3, $"„{a.Text}“ und „{b.Text}“ liegen übereinander");
    }

    [Fact(DisplayName = "T-0829a2: Komma in Klammern trennt keinen Listeneintrag")]
    public void Comma_in_brackets()
    {
        var a = CvBeispiel.Akte(); CvFeld.Setz(a, "kenntnisse", "Excel (VBA, Power Query), DATEV; Word [Serienbrief, Makros]\nOffene Klammer (so, weiter");
        Assert.Equal(["Excel (VBA, Power Query)", "DATEV", "Word [Serienbrief, Makros]", "Offene Klammer (so", "weiter"], a.Cv.Kenntnisse);
        Assert.False(CvFeld.Setz(a, "kenntnisse", CvFeld.Lies(a, "kenntnisse")!.Value.Wert)); CvFeld.Setz(a, "kenntnisse", "Excel (VBA, Power Query), DATEV"); Assert.Equal(2, a.Cv.Kenntnisse.Count);
    }

    [Theory(DisplayName = "T-0829a2: JSON mit doppelten Angaben, überlangem Text oder zu vielen Einträgen: verständliche Meldung statt Systemtext")]
    [InlineData("doppelt", "doppelt")]
    [InlineData("tief", "doppelt")]
    [InlineData("lang", "zu lang")]
    [InlineData("viele", "zu viele")]
    public void Json_limits(string art, string meldung)
    {
        var json = art switch
        {
            "doppelt" => """{"basics":{"name":"Erika"},"basics":{"name":"Anna"}}""", "tief" => """{"basics":{"name":"Erika","name":"Anna"}}""",
            "lang" => """{"basics":{"name":"Erika","summary":"X"}}""".Replace("X", new string('m', 60_000)), _ => $$"""{"basics":{"name":"Erika"},"work":[{{string.Join(",", Enumerable.Repeat("""{"name":"A"}""", 1200))}}]}""",
        };
        var e = Assert.Throws<InvalidDataException>(() => JsonResume.Lesen(json)); Assert.Contains(meldung, e.Message); Assert.DoesNotContain("key", e.Message);
    }

    [Fact(DisplayName = "T-0829a2: Karte von früher laden und speichern ergibt genau dieselben Angaben; neue stehen nur in der Datei, wenn sie benutzt werden")]
    public void Old_card_stays_lean()
    {
        var alt = JsonNode.Parse("""{"format":"a6","anlass":"geburtstag","hintergrund":"#FFFFFF","akzent":"#B45309","vorne":{"hintergrund":"","bild":"","bildModus":"fuellen","texte":[{"text":"Alles Gute","schrift":"Georgia","groesse":28,"farbe":"#1F2937","ausrichtung":"mitte","y":0.4,"fett":true,"kursiv":false}]},"innenLinks":{"hintergrund":"","bild":"","bildModus":"fuellen","texte":[]},"innenRechts":{"hintergrund":"","bild":"","bildModus":"fuellen","texte":[]},"hinten":{"hintergrund":"","bild":"","bildModus":"fuellen","texte":[]},"datum":"","ort":"","antwortBis":"","beschnitt":3,"marken":true,"gaeste":[{"id":"g1","name":"Erika Muster","email":"","gruppe":"","personen":1,"status":"offen","essen":"","notiz":""}]}""")!;
        Assert.Equal(alt.ToJsonString(), Karte.FromJson(alt).ToJson().ToJsonString());
        var k = Karte.FromJson(alt); var t = k.Vorne.Texte[0]; t.Drehung = 12; t.Deckkraft = 0.5; t.Gesperrt = true; k.Umschlag = "dl"; k.Gaeste[0].Anschrift = "Musterweg 1"; var neu = Karte.FromJson(k.ToJson());
        Assert.Equal((12, 0.5, true, "dl", "Musterweg 1"), (neu.Vorne.Texte[0].Drehung, neu.Vorne.Texte[0].Deckkraft, neu.Vorne.Texte[0].Gesperrt, neu.Umschlag, neu.Gaeste[0].Anschrift));
        t.Deckkraft = 0; Assert.Equal(0, k.Copy().Vorne.Texte[0].Deckkraft); // ganz durchsichtig ist nicht „Standard“
    }
}

/// <summary>T-0829a2: Zeichen, die der gewählten Schrift fehlen, bekommen eine Ersatzschrift; was keine Schrift hat, meldet die Prüfung.</summary>
public class T0829a2_Schrift
{
    static string Tmp() => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0829a2-" + Guid.NewGuid().ToString("N"))).FullName;

    [Fact(DisplayName = "T-0829a2: Emoji und Japanisch stehen mit Ersatzschrift auf Seite und in jedem PDF (Lebenslauf, Anschreiben, Karte)")]
    public void Fallback()
    {
        if (!OperatingSystem.IsWindows()) { Assert.Single(Schriftsatz.Stuecke("Grüße", "Arial")); return; } // Ersatzschriften gehören zu Windows
        Assert.Equal([("Grüße ", "Arial"), ("🎉 ", "Segoe UI Symbol")], Schriftsatz.Stuecke("Grüße 🎉️ ", "Arial")); Assert.Equal("Yu Gothic", Schriftsatz.Stuecke("日本語", "Arial").Single().Familie);
        var a = CvBeispiel.Akte(); a.Cv.Person.Titel = "Kauffrau 🎉 日本語"; a.Anschreiben = "Liebes Team,\n\nviele Grüße 🎉 日本語"; var s = CvSatz.Lebenslauf(a.Cv);
        Assert.Contains(s.Seiten[0].Teile, t => t.Text.Contains("日本語") && t.Schrift == "Yu Gothic"); var d = Tmp();
        try
        {
            CvPdf.Write(a.Cv, Path.Combine(d, "cv.pdf")); LetterPdf.Write(Anschreiben.AlsBrief(a.Cv, a.Stelle, a.Anschreiben, new DateTime(2026, 12, 1)), Path.Combine(d, "b.pdf"));
            var k = KartenVorlagen.Neu("geburtstag"); k.Vorne.Texte[0].Text = "Alles Gute 🎉 日本語"; KartenPdf.Write(k, Path.Combine(d, "k.pdf"));
            foreach (var f in Directory.GetFiles(d)) { using var pdf = PdfSharp.Pdf.IO.PdfReader.Open(f, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import); var fonts = string.Join(" ", pdf.Internals.GetAllObjects().OfType<PdfSharp.Pdf.PdfDictionary>().Select(x => x.Elements.GetName("/BaseFont"))); Assert.Contains("Symbol", fonts); Assert.Contains("Gothic", fonts); }
            Assert.Contains(KartenKit.Pruefen(k), f => f.Text.Contains("einfarbig"));
        }
        finally { Directory.Delete(d, true); }
        Assert.DoesNotContain(CvCheck.Run(a.Cv, new DateTime(2026, 12, 1)), f => f.Feld == "Schrift");
    }

    [Fact(DisplayName = "T-0829a2: Zeichen ohne jede Schrift und ein kaputtes Foto stehen als Pflichtpunkt in der Prüfung")]
    public void Missing_is_reported()
    {
        var cv = CvBeispiel.Akte().Cv; cv.Person.Titel = "Test \U000F1234"; var f = Path.Combine(Tmp(), "foto.jpg"); File.WriteAllText(f, "kein Bild"); cv.Person.Foto = f;
        var l = CvCheck.Run(cv, new DateTime(2026, 12, 1)); Assert.Contains(l, x => x.Fehler && x.Feld == "Schrift"); Assert.Contains(l, x => x.Fehler && x.Feld == "Foto" && x.Text.Contains("foto.jpg")); Directory.Delete(Path.GetDirectoryName(f)!, true);
        var k = KartenVorlagen.Neu("geburtstag"); k.Vorne.Texte[0].Text = "Hallo \U000F1234"; Assert.Contains(KartenKit.Pruefen(k), x => x.Fehler && x.Text.Contains("Schrift"));
    }
}
