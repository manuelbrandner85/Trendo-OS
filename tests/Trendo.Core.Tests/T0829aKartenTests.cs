using System.Text.Json.Nodes;
using Trendo.Core.Buero;
using Trendo.Core.Kreativ;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829a: Kartenseite als Vektor-Dokument – alte Dateien, freie Lage, Formen, Ornamente, Umschläge. Fläche und Druck-PDF nutzen dasselbe Dokument.</summary>
public class T0829a_Karten
{
    static string Tmp() => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0829a-" + Guid.NewGuid().ToString("N"))).FullName;

    [Fact(DisplayName = "T-0829a: alte Kartendatei (nur Text, Höhe, Ausrichtung) lädt unverändert, steht mit 8 mm Rand und bleibt nach Öffnen und Speichern der Fläche gleich")]
    public void Old_files_round_trip()
    {
        var alt = JsonNode.Parse("""{"format":"a6","hintergrund":"#FFF4E0","vorne":{"hintergrund":"","bild":"","bildModus":"","texte":[{"text":"Alles Gute, {Name}","y":0.25,"groesse":24,"schrift":"Georgia","farbe":"#7F1D1D","ausrichtung":"links","fett":true,"kursiv":false}]}}""");
        var k = Karte.FromJson(alt); var t = k.Vorne.Texte[0];
        Assert.Null(t.X); Assert.Null(t.Breite); Assert.Equal(1, t.Deckkraft); Assert.False(t.IstForm);
        var v = KartenKit.SeiteDoc(k, "vorne"); var s = Assert.Single(v.Shapes);
        Assert.Equal((1050.0, 1480.0), (v.W, v.H)); Assert.Equal((80.0, 890.0, "start"), (s.X, s.W, s.Anchor)); Assert.True(s.Wrap);
        KartenKit.SeiteSetzen(k, "vorne", v); var n = k.Vorne.Texte[0];
        Assert.Null(n.X); Assert.Null(n.Breite); Assert.Equal((t.Text, t.Groesse, t.Schrift, t.Farbe, t.Ausrichtung, t.Fett), (n.Text, n.Groesse, n.Schrift, n.Farbe, n.Ausrichtung, n.Fett)); Assert.Equal(0.25, n.Y, 4);
        Assert.DoesNotContain("\"x\"", k.ToJson().ToJsonString()); Assert.DoesNotContain("\"form\"", k.ToJson().ToJsonString());
    }

    [Fact(DisplayName = "T-0829a: verschobene, gedrehte Texte, Formen, Gruppen, Sperre und Deckkraft überstehen Speichern und Laden")]
    public void Free_layout_round_trip()
    {
        var k = KartenVorlagen.Neu("hochzeit"); var v = KartenKit.SeiteDoc(k, "vorne");
        var s = v.Shapes[0]; s.X = 200; s.W = 500; s.Rot = 12; s.Opacity = 0.6; s.Locked = true; VectorKit.FitWrapped(s);
        v.Shapes.InsertRange(0, KartenZier.Neu("ecken", v.W, v.H, "#C9A227")); v.Shapes[^1].Hidden = true;
        KartenKit.SeiteSetzen(k, "vorne", v);
        var k2 = Karte.FromJson(JsonNode.Parse(k.ToJson().ToJsonString())); var v2 = KartenKit.SeiteDoc(k2, "vorne");
        Assert.Equal(v.Shapes.Count, v2.Shapes.Count);
        var t = v2.Find(s.Id)!; Assert.Equal((Math.Round(s.X, 1), 500.0, 12.0, 0.6, true), (Math.Round(t.X, 1), Math.Round(t.W, 1), t.Rot, t.Opacity, t.Locked)); Assert.Equal(s.Y, t.Y, 0);
        Assert.True(v2.Shapes[^1].Hidden); Assert.Equal(8, v2.Shapes.Count(x => x.Group == v.Shapes[0].Group && x.Kind == "path")); Assert.Equal(v.Shapes.Select(x => x.Kind), v2.Shapes.Select(x => x.Kind));
    }

    [Fact(DisplayName = "T-0829a: Platzhalter erscheinen gefüllt, bearbeitet wird der Originaltext; fester Textkasten bricht um und wächst nach unten")]
    public void Placeholders_and_wrap()
    {
        var k = KartenVorlagen.Neu("einladung"); k.Ort = "Gemeindesaal Musterstadt"; var v = KartenKit.SeiteDoc(k, "innen-rechts", new Gast { Name = "Erika Muster" });
        var s = v.Shapes.First(x => x.Text.Contains("{Ort}")); Assert.Contains("Gemeindesaal Musterstadt", string.Join("\n", VectorKit.Lines(s))); Assert.Contains("{Ort}", s.Text);
        Assert.Contains(v.Shapes, x => x.Shown.Contains("Erika Muster"));
        var h = s.H; var y = s.Y; s.W = 260; VectorKit.FitWrapped(s); Assert.True(s.H > h); Assert.Equal(y, s.Y, 3);
    }

    [Fact(DisplayName = "T-0829a: gesperrte und ausgeblendete Elemente greift der Zeiger nicht; Ausgeblendetes fehlt im SVG")]
    public void Locked_hidden()
    {
        var d = new VDoc { W = 100, H = 100 }; d.Shapes.Add(new VShape { Id = "a", Kind = "rect", W = 50, H = 50, Fill = "#FF0000" });
        Assert.Equal(0, VectorKit.HitTop(d, 20, 20, 2)); d.Shapes[0].Locked = true; Assert.Equal(-1, VectorKit.HitTop(d, 20, 20, 2)); d.Shapes[0].Locked = false; d.Shapes[0].Hidden = true; Assert.Equal(-1, VectorKit.HitTop(d, 20, 20, 2)); Assert.DoesNotContain("id=\"a\"", VectorKit.ToSvg(d, false));
    }

    [Fact(DisplayName = "T-0829a: Formatwechsel behält Anteile der Texte, Rahmen folgen der Seite, Ornamente bleiben unverzerrt")]
    public void Format_change()
    {
        var k = KartenVorlagen.Neu("danke"); var v = KartenKit.SeiteDoc(k, "vorne");
        v.Shapes.InsertRange(0, KartenZier.Neu("rahmen", v.W, v.H, "#14532D")); var herz = KartenZier.Neu("herz", v.W, v.H, "#14532D")[0]; v.Shapes.Add(herz); var q = herz.W / herz.H; KartenKit.SeiteSetzen(k, "vorne", v);
        KartenKit.FormatWechseln(k, "quadrat"); var n = KartenKit.SeiteDoc(k, "vorne");
        var r = n.Shapes[0]; Assert.True(r.X > 0 && r.X + r.W < n.W && r.Y + r.H < n.H && r.W > n.W * 0.8); Assert.Equal(q, n.Shapes[^1].W / n.Shapes[^1].H, 2); Assert.DoesNotContain(KartenKit.Pruefen(k), f => f.Fehler && f.Feld != "Angaben");
    }

    [Fact(DisplayName = "T-0829a: alle Ornamente zeichnen, liegen auf der Seite und sind je Aufruf eigene Gruppen")]
    public void Ornaments()
    {
        foreach (var (id, name) in KartenZier.Alle)
        {
            var a = KartenZier.Neu(id, 1050, 1480, "#C9A227"); var b = VectorKit.Bounds(a);
            Assert.NotEmpty(a); Assert.True(b.X >= 0 && b.Y >= 0 && b.X + b.W <= 1050 && b.Y + b.H <= 1480, id); Assert.All(a, s => Assert.Equal(name, s.Name));
            Assert.Empty(a.Select(s => s.Id).Intersect(KartenZier.Neu(id, 1050, 1480, "#C9A227").Select(s => s.Id)));
        }
        Assert.Throws<ArgumentException>(() => KartenZier.Neu("gibtsnicht", 10, 10, "#000000"));
    }

    [Fact(DisplayName = "T-0829a: Druck-PDF enthält freie Texte und Formen; Vorlage anwenden behält Gäste, Angaben und Format")]
    public void Pdf_and_template()
    {
        var dir = Tmp();
        try
        {
            var k = KartenVorlagen.Neu("geburtstag", "a5"); k.Ort = "Gartenhaus"; k.Gaeste.Add(new Gast { Name = "Erika Muster" });
            var v = KartenKit.SeiteDoc(k, "vorne"); v.Shapes.AddRange(KartenZier.Neu("zweig", v.W, v.H, "#C9A227")); v.Shapes[0].Rot = 20; v.Shapes[0].Text = "Freudentag"; KartenKit.SeiteSetzen(k, "vorne", v);
            var f = Path.Combine(dir, "k.pdf"); Assert.Equal(2, KartenPdf.Write(k, f)); Assert.True(new FileInfo(f).Length > 2000);
            var n = KartenVorlagen.Anwenden(k, "weihnachten"); Assert.Equal(("a5", "Gartenhaus", 1), (n.Format, n.Ort, n.Gaeste.Count)); Assert.NotEqual(k.Hintergrund, n.Hintergrund);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact(DisplayName = "T-0829a: Umschläge je Gast ohne Absage in der Größe des Umschlags; Anschrift geht durch die CSV; ohne Gäste klare Meldung")]
    public void Envelopes()
    {
        var dir = Tmp();
        try
        {
            var k = KartenVorlagen.Neu("hochzeit"); Assert.Throws<InvalidOperationException>(() => KartenPdf.WriteUmschlaege(k, Path.Combine(dir, "leer.pdf")));
            Assert.Equal("c6", KartenKit.Umschlag(k).Id); k.Umschlag = "dl"; k.Absender = "Erika Muster\nMusterweg 1";
            k.Gaeste = [new() { Name = "Familie Muster", Anschrift = "Hauptstr. 2\n12345 Musterstadt", Status = "zugesagt" }, new() { Name = "Onkel Kurt", Status = "abgesagt" }, new() { Name = "Tante Ilse" }];
            var f = Path.Combine(dir, "u.pdf"); Assert.Equal(2, KartenPdf.WriteUmschlaege(k, f)); Assert.Equal(2, PdfTools.Read(f).Pages);
            Assert.Equal("Hauptstr. 2\n12345 Musterstadt", Gaeste.FromCsv(Gaeste.Csv(k.Gaeste))[0].Anschrift);
        }
        finally { Directory.Delete(dir, true); }
    }
}
