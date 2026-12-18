using System.Text.Json.Nodes;
using Trendo.Core;
using Trendo.Core.Buero;
using Trendo.Core.Kreativ;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829a2, zweite Abnahme: Schriften von rechts nach links, Steuerzeichen, zerlegte Umlaute, Emoji mit Hautfarbe und Anrede.</summary>
public class T0829a3_Schrift
{
    static readonly DateTime Tag = new(2026, 12, 1);
    static string Texte(Satz s) => string.Join("\n", s.Seiten.SelectMany(p => p.Teile).Where(t => t.Art == "text").Select(t => t.Text));
    static BewerbungsAkte Akte() => CvBeispiel.Akte();
    static Karte Karte(string text) { var k = KartenVorlagen.Neu("geburtstag"); k.Vorne.Texte[0].Text = text; return k; }

    [Theory(DisplayName = "T-0829a2 (2. Abnahme): Arabisch und Hebräisch werden mit klarer Meldung gesperrt statt in falscher Reihenfolge gedruckt")]
    [InlineData("مرحبا")] [InlineData("שלום")] [InlineData("Grüße \uFEE1")]
    public void Rtl(string text)
    {
        void Gesperrt(List<CvFinding> l) { var f = Assert.Single(l, x => x.Luecke); Assert.Contains("rechts nach links", f.Text); Assert.Contains("Reihenfolge", f.Text); Assert.Throws<InvalidDataException>(() => CvFinding.NurDruckbar(l)); }
        var a = Akte(); a.Cv.Person.Titel = text; Gesperrt(CvCheck.Run(a.Cv, Tag));
        a = Akte(); a.Anschreiben = "Liebes Team,\n\n" + text; Gesperrt(CvCheck.Brief(a)); Gesperrt(KartenKit.Pruefen(Karte(text)));
        var ziel = Path.Combine(Path.GetTempPath(), "t0829a3-" + Guid.NewGuid().ToString("N") + ".pdf"); Assert.Throws<InvalidDataException>(() => KartenPdf.Write(Karte(text), ziel));
        var k = Karte("Liebe(r) {Name},"); k.Gaeste = [new Gast { Id = "g1", Name = text }]; foreach (var f in new Action[] { () => KartenPdf.WriteSerie(k, ziel), () => KartenPdf.WriteUmschlaege(k, ziel) }) Assert.Contains("„" + text + "“", Assert.Throws<InvalidDataException>(f).Message);
        var o = Directory.CreateDirectory(ziel + "-mappe").FullName;
        try { a = Akte(); a.Anlagen = [Path.Combine(o, text + ".pdf")]; File.WriteAllText(a.Anlagen[0], "%PDF"); Assert.Contains("Reihenfolge", Assert.Throws<InvalidDataException>(() => Mappe.Erstellen(a, "x.pdf", "y.pdf", ziel, Path.Combine(o, "w"))).Message); } // Dateiname steht auf dem Deckblatt
        finally { Directory.Delete(o, true); }
        Assert.False(File.Exists(ziel));
        Assert.DoesNotContain(CvCheck.Run(Akte().Cv, Tag), x => x.Luecke); Assert.DoesNotContain(KartenKit.Pruefen(Karte("Grüße aus Köln → Αθήνα, Москва")), x => x.Luecke);
    }

    [Fact(DisplayName = "T-0829a2 (2. Abnahme): Tab wird zum Leerzeichen, U+2028 zum Zeilenumbruch, übrige Steuerzeichen fallen weg – auf Seite und im PDF; gespeichert bleibt, was getippt wurde")]
    public void Steuerzeichen()
    {
        const string roh = "Eins\tZwei\u0007\u2028Drei\u0085Vier\u00AD\u202E!"; var erwartet = new[] { "Eins Zwei", "Drei", "Vier!" };
        var a = Akte(); a.Cv.Person.Profil = roh; a.Anschreiben = "Liebes Team,\n\n" + roh;
        foreach (var t in new[] { Texte(CvSatz.Lebenslauf(a.Cv)), Texte(CvSatz.Brief(a.Cv, a.Stelle, a.Anschreiben, Tag)) })
        {
            var z = t.Split('\n'); foreach (var e in erwartet) Assert.Contains(e, z); Assert.DoesNotContain(t, c => c != '\n' && (char.IsControl(c) || c is '\u2028' or '\u00AD' or '\u202E'));
        }
        Assert.Equal(erwartet, VectorKit.Lines(new VShape { Kind = "text", Text = roh, Font = "Arial", FontSize = 20, W = 400 })); Assert.Equal(erwartet, VectorKit.Lines(new VShape { Kind = "text", Text = roh, Font = "Arial", FontSize = 20, W = 400, Wrap = true }));
        Assert.Equal([("Eins Zwei", "Arial")], Schriftsatz.Stuecke("Eins\tZwei\u0007", "Arial"));
        Assert.Equal(roh, BewerbungsAkte.FromJson(a.ToJson()).Cv.Person.Profil);
        var w = Path.Combine(Path.GetTempPath(), "t0829a3-" + Guid.NewGuid().ToString("N") + ".docx"); try { Trendo.Core.Office.DocxFormat.Write(CvText.Doc(a.Cv), w); Assert.Contains("Zwei", Trendo.Core.Office.DocxFormat.Read(w).PlainText()); } finally { File.Delete(w); } Assert.DoesNotContain(CvCheck.Run(a.Cv, Tag), x => x.Luecke);
    }

    [Fact(DisplayName = "T-0829a2 (2. Abnahme): zerlegte Umlaute (aus PDF oder vom Mac kopiert) stehen zusammengesetzt auf der Seite, der gespeicherte Text bleibt")]
    public void Umlaute()
    {
        const string roh = "Gru\u0308ße aus Ko\u0308ln"; var a = Akte(); a.Cv.Person.Profil = roh; a.Anschreiben = "Liebes Team,\n\n" + roh;
        Assert.Contains("Grüße aus Köln", Texte(CvSatz.Lebenslauf(a.Cv)), StringComparison.Ordinal); Assert.Contains("Grüße aus Köln", Texte(CvSatz.Brief(a.Cv, a.Stelle, a.Anschreiben, Tag)), StringComparison.Ordinal);
        Assert.Equal("Grüße aus Köln", VectorKit.Lines(new VShape { Kind = "text", Text = roh, Font = "Arial", FontSize = 20, W = 400 })[0]); Assert.Equal(roh, a.Cv.Person.Profil); Assert.Equal(roh, CvFeld.Lies(a, "person.profil")!.Value.Wert);
        Assert.Equal("kaputt \uFFFD", Schriftsatz.Setzbar("kaputt \uD83C")); // halbes Emoji: kein Absturz
    }

    [Fact(DisplayName = "T-0829a2 (2. Abnahme): Emoji mit Hautfarbe ohne graues Quadrat dahinter")]
    public void Hautfarbe()
    {
        Assert.Equal("👍 👋 👩", string.Concat(Schriftsatz.Stuecke("👍🏽 👋🏿 👩🏻", "Arial").Select(x => x.Text))); Assert.Equal(4, Schriftsatz.Passt("👍🏽👋🏿", 0, 8, 1, t => 99)); if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("Schriftersatz mit Windows-Schriften (Segoe UI Emoji) gibt es nur unter Windows"); return; }
        Assert.DoesNotContain(Schriftsatz.Stuecke("Danke 👍🏽", "Arial"), s => s.Text.Contains("🏽")); Assert.DoesNotContain("🏽", CvSatzTitel("Danke 👍🏽"), StringComparison.Ordinal);
        static string CvSatzTitel(string t) { var a = Akte(); a.Cv.Person.Titel = t; return Texte(CvSatz.Lebenslauf(a.Cv)); }
    }

    [Theory(DisplayName = "T-0829a2 (2. Abnahme): Nur eine echte Anrede wird zur Anrede; eine erste Zeile mit Komma bleibt im Text")]
    [InlineData("mit großem Interesse habe ich Ihre Anzeige gelesen,", false)] [InlineData("Seit 2019 arbeite ich im Verkauf,", false)] [InlineData("Erika Muster,", false)] [InlineData("Werte sind mir wichtig,", false)] [InlineData("Liebe zum Detail zeichnet mich aus,", false)]
    [InlineData("Liebes Team,", true)] [InlineData("Liebe Frau Beispiel,", true)] [InlineData("Lieber Herr Beispiel,", true)] [InlineData("Sehr geehrte Damen und Herren,", true)] [InlineData("Guten Morgen zusammen!", true)] [InlineData("Werte Frau Muster,", true)] [InlineData("Moin liebes Team,", true)] [InlineData("Sehr verehrte Frau Dr. Muster,", true)] [InlineData("Hallo,", true)]
    public void Anrede(string zeile, bool echt)
    {
        var a = Akte(); a.Anschreiben = zeile + "\n\nich bewerbe mich."; var (an, tx) = CvFeld.BriefTeile(a);
        if (echt) { Assert.Equal(zeile, an); Assert.Equal("ich bewerbe mich.", tx); } else { Assert.StartsWith("Sehr geehrte", an); Assert.Equal(a.Anschreiben, tx); }
        Assert.Contains(zeile.Split(',')[0][..Math.Min(20, zeile.Split(',')[0].Length)], Texte(CvSatz.Brief(a.Cv, a.Stelle, a.Anschreiben, Tag)));
    }

    [Fact(DisplayName = "T-0829a2 (2. Abnahme): ins Anrede-Feld Getipptes gilt immer als Anrede – auch nach Speichern und Laden; alte Dateien und Dateien ohne eigene Anrede bleiben, wie sie sind")]
    public void Eigene_anrede()
    {
        var a = Akte(); Assert.DoesNotContain("eigeneAnrede", a.ToJson().ToJsonString()); a.Anschreiben = "Erster Absatz,\n\nzweiter.";
        Assert.True(CvFeld.Setz(a, "brief.anrede", "An die Werkstatt")); a = BewerbungsAkte.FromJson(JsonNode.Parse(a.ToJson().ToJsonString())); Assert.Equal(("An die Werkstatt,", "Erster Absatz,\n\nzweiter."), CvFeld.BriefTeile(a));
        Assert.True(CvFeld.Setz(a, "brief.text", "Neu,\n\nzwei.")); Assert.Equal(("An die Werkstatt,", "Neu,\n\nzwei."), CvFeld.BriefTeile(a)); Assert.Equal(2, Texte(CvSatz.Brief(a)).Split("An die Werkstatt").Length); Assert.DoesNotContain("Sehr geehrte", Texte(CvSatz.Brief(a)));
        Assert.True(CvFeld.Setz(a, "brief.anrede", "Hallo zusammen")); Assert.Equal("Hallo zusammen,", CvFeld.BriefTeile(a).Anrede); Assert.DoesNotContain("eigeneAnrede", a.ToJson().ToJsonString());
        a.Anschreiben = "An die Werkstatt,\n\nText"; Assert.StartsWith("Sehr geehrte", CvFeld.BriefTeile(a).Anrede); // nur getippt, nicht als Anrede gesetzt
    }
}
