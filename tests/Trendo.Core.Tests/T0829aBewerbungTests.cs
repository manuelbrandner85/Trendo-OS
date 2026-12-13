using System.Text.Json.Nodes;
using Trendo.Core.Buero;
using Trendo.Core.Office;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829a: Lebenslauf, Anschreiben und Deckblatt als gesetzte Seite – Grundlage für Bildschirm und PDF. Abschnitte, Gestaltung, Sprache, Felder, JSON Resume.</summary>
public class T0829a_Bewerbung
{
    static Lebenslauf Cv() => CvBeispiel.Akte().Cv;
    static string Texte(Satz s) => string.Join("\n", s.Seiten.SelectMany(p => p.Teile).Where(t => t.Art == "text").Select(t => t.Text));
    static string Tmp() => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0829a-" + Guid.NewGuid().ToString("N"))).FullName;

    [Fact(DisplayName = "T-0829a: alte Bewerbungsdatei lädt unverändert und bekommt beim Speichern keine neuen Angaben")]
    public void Old_files_unchanged()
    {
        var alt = JsonNode.Parse("""{"cv":{"person":{"name":"Erika Muster","titel":"Kauffrau"},"stationen":[{"id":"s1","art":"beruf","titel":"Verkauf","firma":"Laden","ort":"Musterstadt","von":"01.2020","bis":"","text":"Kasse"}],"kenntnisse":["Excel"],"layout":"modern","akzent":"#0F766E","unterschrift":""},"anschreiben":"Guten Tag"}""");
        var a = BewerbungsAkte.FromJson(alt); var neu = a.ToJson()["cv"]!.AsObject();
        Assert.Equal(("Erika Muster", "modern", "#0F766E", "Kasse", "Guten Tag"), (a.Cv.Person.Name, a.Cv.Layout, a.Cv.Akzent, a.Cv.Stationen[0].Text, a.Anschreiben));
        foreach (var k in new[] { "abschnitte", "schriftWahl", "groesse", "abstand", "sprache", "stationenVonHand", "ausbildungVonHand" }) Assert.False(neu.ContainsKey(k), k);
        Assert.Equal(CvTeile.Fest, CvTeile.Alle(a.Cv).Select(x => x.Id));
    }

    [Fact(DisplayName = "T-0829a: Abschnitte verschieben, ausblenden, umbenennen und selbst anlegen wirkt gleich auf Seite, Text für Portale und Word-Datei")]
    public void Sections_everywhere()
    {
        var cv = Cv(); CvTeile.Verschieben(cv, 2, 1); CvTeile.Aendern(cv, "interessen", a => a.Aus = true); CvTeile.Aendern(cv, "beruf", a => a.Titel = "Mein Weg");
        var id = CvTeile.Neu(cv, "Projekte", "- Digitale Ablage\nSeit 2022");
        foreach (var t in new[] { Texte(CvSatz.Lebenslauf(cv)), CvText.Ats(cv), CvText.Doc(cv).PlainText() })
        {
            int P(string s) => t.IndexOf(s, StringComparison.OrdinalIgnoreCase);
            Assert.True(P("Mittlere Reife") >= 0 && P("Mittlere Reife") < P("Mein Weg"), t); Assert.DoesNotContain("Laufen", t); Assert.DoesNotContain("Berufserfahrung", t, StringComparison.OrdinalIgnoreCase);
            Assert.True(P("Digitale Ablage") > P("DATEV") && P("Projekte") > 0, t);
        }
        cv = BewerbungsAkte.FromJson(new BewerbungsAkte { Cv = cv }.ToJson()).Cv; Assert.Equal("Projekte", CvTeile.Alle(cv)[^1].Titel);
        CvTeile.Loeschen(cv, "beruf"); Assert.Contains(CvTeile.Alle(cv), a => a.Id == "beruf"); // feste Abschnitte lassen sich nur ausblenden
        CvTeile.Loeschen(cv, id); Assert.DoesNotContain(CvTeile.Alle(cv), a => a.Id == id);
    }

    [Fact(DisplayName = "T-0829a: Stationen von Hand sortieren bleibt erhalten; ohne das gilt neueste zuerst")]
    public void Manual_order()
    {
        var cv = Cv(); cv.Stationen.Reverse(); Assert.Equal(["s1", "s2"], CvTeile.Stationen(cv).Select(s => s.Id));
        CvTeile.StationVerschieben(cv, 1, 0); Assert.Equal(["s2", "s1"], CvTeile.Stationen(cv).Select(s => s.Id));
        var t = Texte(CvSatz.Lebenslauf(cv)); Assert.True(t.IndexOf("08.2019", StringComparison.Ordinal) < t.IndexOf("01.2021", StringComparison.Ordinal));
        cv.StationenVonHand = false; Assert.Equal("s1", CvTeile.Stationen(cv)[0].Id);
    }

    [Fact(DisplayName = "T-0829a: Englisch stellt Überschriften, Sprachstufen und Zeiträume um, eigene Texte bleiben")]
    public void English()
    {
        var cv = Cv(); cv.Sprache = "en"; var t = Texte(CvSatz.Lebenslauf(cv)) + CvText.Ats(cv);
        Assert.Contains("WORK EXPERIENCE", t, StringComparison.OrdinalIgnoreCase); Assert.Contains("present", t); Assert.Contains("Rechnungen prüfen und buchen", t);
        foreach (var de in new[] { "heute", "Muttersprache", "Berufserfahrung", "Kenntnisse" }) Assert.DoesNotContain(de, t, StringComparison.OrdinalIgnoreCase);
    }

    [Theory(DisplayName = "T-0829a: gesetzte Seiten = PDF-Seiten, nichts steht außerhalb des Blatts, bei jeder Vorlage, Größe und Schrift")]
    [InlineData("klassisch", 0, "Arial")]
    [InlineData("modern", 2, "Georgia")]
    [InlineData("kompakt", 3, "Verdana")]
    public void Pages_match_pdf(string layout, double gr, string schrift)
    {
        var dir = Tmp();
        try
        {
            var cv = Cv(); cv.Layout = layout; cv.Groesse = gr; cv.Schrift = schrift; cv.Abstand = 1.2;
            for (var i = 0; i < 14; i++) cv.Stationen.Add(new() { Id = "x" + i, Titel = "Aushilfe " + i, Firma = "Beispielmarkt", Von = $"01.{2000 + i}", Bis = $"12.{2000 + i}", Text = string.Join("\n", Enumerable.Repeat("Warenannahme, Beratung und Kasse im laufenden Betrieb mit wechselnden Schichten und Aufgaben", 4)) });
            cv.Kenntnisse = [.. Enumerable.Range(1, 60).Select(i => "Programm Nummer " + i)];
            var s = CvSatz.Lebenslauf(cv); var pdf = Path.Combine(dir, "a.pdf"); var n = CvPdf.Write(cv, pdf);
            Assert.True(s.Seiten.Count > 1); Assert.Equal((s.Seiten.Count, s.Seiten.Count, s.Seiten.Count), (n, PdfTools.Read(pdf).Pages, CvCheck.Seiten(cv)));
            foreach (var t in s.Seiten.SelectMany(p => p.Teile).Where(t => t.Art == "text")) Assert.True(t.Basis <= 292 && t.X >= 5 && t.X + t.W <= 206, $"{t.Text} X {t.X:0} W {t.W:0} Basis {t.Basis:0}");
            var alles = Texte(s); for (var i = 1; i <= 60; i++) Assert.Contains("Programm Nummer " + i, alles); // auch eine volle Seitenleiste läuft weiter
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact(DisplayName = "T-0829a CV-11: Bewerbungsfoto steht auf der Seite im Seitenverhältnis und im PDF als Bild; fehlende Datei stört nicht")]
    public void Photo()
    {
        var dir = Tmp();
        try
        {
            var f = Path.Combine(dir, "foto.png"); File.WriteAllBytes(f, Mesh3D.Png(300, 400, [.. Enumerable.Repeat((byte)90, 300 * 400 * 3)]));
            foreach (var (l, _, _) in CvPdf.Layouts)
            {
                var cv = Cv(); cv.Layout = l; cv.Person.Foto = f; var bild = Assert.Single(CvSatz.Lebenslauf(cv).Seiten[0].Teile, t => t.Art == "bild");
                Assert.InRange(bild.H / bild.W, 1.2, 1.4); Assert.Equal("person.foto", bild.Feld);
                var (mit, ohne) = (Path.Combine(dir, l + "1.pdf"), Path.Combine(dir, l + "2.pdf")); CvPdf.Write(cv, mit);
                cv.Person.Foto = Path.Combine(dir, "weg.png"); CvPdf.Write(cv, ohne); Assert.DoesNotContain(CvSatz.Lebenslauf(cv).Seiten[0].Teile, t => t.Art == "bild");
                Assert.Contains("/Image", System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(mit))); Assert.DoesNotContain("/Subtype /Image", System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(ohne)).Replace("/Subtype/Image", "/Subtype /Image"));
            }
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact(DisplayName = "T-0829a: jede anklickbare Stelle der Seite lässt sich lesen und schreiben; der Wert steht danach auf der Seite")]
    public void Every_field_is_editable()
    {
        var a = CvBeispiel.Akte(); a.Cv.Unterschrift = "Musterstadt, 01.12.2026"; a.Cv.Person.Web = "muster.example"; a.Cv.Person.Geburtsdatum = "01.02.1990"; CvTeile.Neu(a.Cv, "Projekte", "Ablage");
        foreach (var l in CvPdf.Layouts)
        {
            a.Cv.Layout = l.Id; var felder = CvSatz.Lebenslauf(a.Cv).Seiten.SelectMany(s => s.Felder()).Select(f => f.Feld).Distinct().ToList();
            foreach (var f in new[] { "person.name", "person.email", "person.profil", "st.s1.titel", "st.s1.von", "st.s1.text", "ed.a1.note", "lang.1.name", "kenntnisse", "interessen", "unterschrift", "abschnitt.beruf" }) Assert.Contains(f, felder);
            foreach (var f in felder)
            {
                Assert.NotNull(CvFeld.Lies(a, f)); var b = a.Copy();
                var neu = f.EndsWith(".von") || f.EndsWith(".bis") ? "05.2018" : f.EndsWith(".stufe") ? "C1" : "Neuer Wert"; Assert.True(CvFeld.Setz(b, f, neu), f); Assert.Equal(neu, CvFeld.Lies(b, f)!.Value.Wert);
                if (!f.EndsWith(".stufe")) Assert.Contains(neu, Texte(CvSatz.Lebenslauf(b.Cv)), StringComparison.OrdinalIgnoreCase);
                if (!f.StartsWith("abschnitt") && !f.StartsWith("frei")) Assert.NotEqual("", CvFeld.Abschnitt(f));
            }
        }
        Assert.Null(CvFeld.Lies(a, "st.gibtsnicht.titel")); Assert.Null(CvFeld.Lies(a, "quatsch"));
    }

    [Fact(DisplayName = "T-0829a: Anschreiben als Seite – Empfänger, Betreff, Anrede und Text sind Felder; Anrede und Text lassen sich getrennt ändern")]
    public void Letter_page()
    {
        var a = CvBeispiel.Akte(); a.Anschreiben = Anschreiben.Entwurf(a.Cv, a.Stelle); var s = CvSatz.Brief(a.Cv, a.Stelle, a.Anschreiben, new DateTime(2026, 12, 13)); var felder = s.Seiten.SelectMany(p => p.Felder()).Select(f => f.Feld).ToHashSet();
        foreach (var f in new[] { "job.position", "job.firma", "brief.anrede", "brief.text" }) Assert.Contains(f, felder);
        foreach (var f in felder) Assert.NotNull(CvFeld.Lies(a, f));
        CvFeld.Setz(a, "brief.anrede", "Guten Tag Frau Beispiel,"); CvFeld.Setz(a, "brief.text", "Erster Absatz.\n\nZweiter Absatz."); Assert.Equal("Guten Tag Frau Beispiel,\n\nErster Absatz.\n\nZweiter Absatz.", a.Anschreiben);
        Assert.Contains("Zweiter Absatz.", Texte(CvSatz.Brief(a.Cv, a.Stelle, a.Anschreiben, new DateTime(2026, 12, 13))));
        Assert.Contains("Musterwerke AG", Texte(CvSatz.Deckblatt(a.Cv, a.Stelle, Mappe.Inhalt(a))));
    }

    [Fact(DisplayName = "T-0829a CV-13: JSON Resume schreiben und wieder lesen behält alle Angaben samt eigenen Abschnitten")]
    public void Json_resume_round_trip()
    {
        var cv = Cv(); cv.Stationen[1].Art = "ehrenamt"; CvTeile.Neu(cv, "Zusatzwissen", "- Ersthelferin\n- Brandschutz"); cv.Ausbildung[0].Text = "Rechnungswesen";
        var n = JsonResume.Lesen(JsonResume.Schreiben(cv));
        Assert.Equal((cv.Person.Name, cv.Person.Titel, cv.Person.Email, cv.Person.Telefon, cv.Person.Strasse, cv.Person.Ort, cv.Person.Profil), (n.Person.Name, n.Person.Titel, n.Person.Email, n.Person.Telefon, n.Person.Strasse, n.Person.Ort, n.Person.Profil));
        Assert.Equal(cv.Stationen.Select(s => (s.Titel, s.Firma, s.Ort, s.Von, s.Bis, s.Art, s.Text)), n.Stationen.Select(s => (s.Titel, s.Firma, s.Ort, s.Von, s.Bis, s.Art, s.Text)));
        Assert.Equal(cv.Ausbildung.Select(s => (s.Abschluss, s.Einrichtung, s.Von, s.Bis, s.Note, s.Text)), n.Ausbildung.Select(s => (s.Abschluss, s.Einrichtung, s.Von, s.Bis, s.Note, s.Text)));
        Assert.Equal(cv.Kenntnisse, n.Kenntnisse); Assert.Equal(cv.Interessen, n.Interessen); Assert.Equal(cv.Sprachen.Select(s => (s.Name, s.Stufe)), n.Sprachen.Select(s => (s.Name, s.Stufe)));
        var f = CvTeile.Alle(n)[^1]; Assert.Equal(("Zusatzwissen", "- Ersthelferin\n- Brandschutz"), (f.Titel, f.Text));
    }

    [Fact(DisplayName = "T-0829a CV-13: fremde JSON-Resume-Datei (ISO-Daten, highlights, fluency, projects, certificates) wird gelesen; anderes JSON meldet verständlich")]
    public void Json_resume_foreign()
    {
        var cv = JsonResume.Lesen("""{"basics":{"name":"Erika Muster","location":{"postalCode":"12345","city":"Musterstadt"}},"work":[{"name":"Beispiel GmbH","position":"Leitung","startDate":"2020-03-15","summary":"Team geführt","highlights":["Umsatz verdoppelt"]}],"skills":[{"name":"Web","keywords":["HTML","CSS"]}],"languages":[{"language":"Englisch","fluency":"Native speaker"}],"projects":[{"name":"Archiv","description":"Aufbau"}],"certificates":[{"name":"Excel","issuer":"VHS","date":"2021-05-01"}]}""");
        Assert.Equal(("12345 Musterstadt", "03.2020", "", "Team geführt\nUmsatz verdoppelt"), (cv.Person.Ort, cv.Stationen[0].Von, cv.Stationen[0].Bis, cv.Stationen[0].Text.Replace("- ", "")));
        Assert.Equal(["HTML", "CSS"], cv.Kenntnisse); Assert.Equal("Muttersprache", cv.Sprachen[0].Stufe); Assert.Contains("Archiv, Aufbau", Texte(CvSatz.Lebenslauf(cv))); Assert.Contains("Excel, VHS, 05.2021", Texte(CvSatz.Lebenslauf(cv)));
        foreach (var falsch in new[] { "kein json", "[1,2]", "{\"a\":1}" }) Assert.Contains("JSON", Assert.Throws<InvalidDataException>(() => JsonResume.Lesen(falsch)).Message);
    }
}
