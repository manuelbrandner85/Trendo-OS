using PdfSharp.Pdf.Content;
using PdfSharp.Pdf.Content.Objects;
using PdfSharp.Pdf.IO;
using Trendo.Core.Haus;
using Trendo.Core.Wissen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0823k: Netzwerk planen – 100 m über Patchfelder (R-W7), lesbare Zeichnung und PDF (S-W6). Läuft auch gegen den Stand vor der Korrektur.</summary>
public class T0823k_Netz
{
    static (NpBuch B, NpGeraet S, NpGeraet P, NpGeraet D) Strecke(double m1, double m2, int port2 = 1)
    {
        var b = new NpBuch(); var s = Netzplan.NeuesGeraet(b, "Switch"); var p = Netzplan.NeuesGeraet(b, "Patchfeld"); var d = Netzplan.NeuesGeraet(b, "PC");
        Netzplan.Verbinden(b, s.Id, p.Id, meter: m1); Netzplan.Verbinden(b, d.Id, p.Id, meter: m2).NachPort = port2; return (b, s, p, d);
    }
    static List<string> Lang(NpBuch b) => [.. Netzplan.Pruefen(b).Where(f => f.Fehler && f.Text.Contains("bis 100 m")).Select(f => f.Text)];

    [Fact]
    public void Sechzig_und_neunzig_meter_durch_das_patchfeld_sind_ein_fehler() { var t = Assert.Single(Lang(Strecke(60, 90).B)); Assert.Contains("60 + 90 = 150 m", t); Assert.Contains("Switch 1 – Patchfeld 1 – PC 1", t); }

    [Theory]
    [InlineData(10, 90, 1, 0)] // genau 100 m gehen noch
    [InlineData(10, 90.5, 1, 1)]
    [InlineData(60, 90, 2, 0)] // anderer Port: keine Verbindung durch das Patchfeld
    [InlineData(101, 5, 2, 1)]
    public void Grenze_und_anderer_port(double a, double z, int port, int fehler) => Assert.Equal(fehler, Lang(Strecke(a, z, port).B).Count);

    [Fact]
    public void Zwei_patchfelder_und_ring_werden_einmal_gemeldet()
    {
        var b = new NpBuch(); NpGeraet N(string a) => Netzplan.NeuesGeraet(b, a); var (s, p, q, c) = (N("Switch"), N("Patchfeld"), N("Patchfeld"), N("PC"));
        Netzplan.Verbinden(b, p.Id, q.Id, meter: 80); Netzplan.Verbinden(b, s.Id, p.Id, meter: 15).NachPort = 1; Netzplan.Verbinden(b, q.Id, c.Id, meter: 15).VonPort = 1; Assert.Contains("15 + 80 + 15 = 110 m", Assert.Single(Lang(b)));
        b.Kabel.RemoveRange(1, 2); Netzplan.Verbinden(b, p.Id, q.Id, meter: 80); b.Kabel[1].VonPort = b.Kabel[1].NachPort = 1; Assert.Single(Lang(b)); // Patchfelder im Kreis: endet trotzdem
    }

    static List<TimelineKit.PText> Texte(NpBuch b) => [.. Netzplan.Szene(b).Prims.OfType<TimelineKit.PText>()];

    [Fact]
    public void Lange_namen_stehen_ganz_im_plan()
    {
        var b = new NpBuch(); var g = Netzplan.NeuesGeraet(b, "Kamera", "Kamera Einfahrt Nordseite"); g.Ip = "192.168.100.200"; var t = Texte(b);
        Assert.Contains("Kamera Einfahrt Nordseite", string.Join(" ", t.Where(x => x.Bold).Select(x => x.Text))); Assert.Contains(t, x => x.Text == "192.168.100.200");
        g.Name = new string('W', 60); Assert.Contains(Texte(b), x => x.Text.EndsWith('…')); g.Name = string.Concat(Enumerable.Repeat("😀", 30)); Assert.All(Texte(b), x => Assert.False(char.IsHighSurrogate(x.Text[^1]) || x.Text.Contains('�') || char.IsLowSurrogate(x.Text[0])));
    }

    [Theory]
    [InlineData(7, 4)]
    [InlineData(12, 4)]
    [InlineData(30, 6)]
    public void Anordnen_bricht_reihen_um_und_fuehrt_kein_kabel_ueber_geraete(int n, int hoechstens)
    {
        var b = new NpBuch(); Netzplan.NeuesGeraet(b, "Router"); var s = Netzplan.NeuesGeraet(b, "Switch"); s.Ports = 48; Netzplan.Verbinden(b, b.Geraete[0].Id, s.Id);
        for (var i = 0; i < n; i++) Netzplan.Verbinden(b, s.Id, Netzplan.NeuesGeraet(b, "PC").Id);
        Assert.All(b.Geraete.GroupBy(g => g.Y), r => Assert.True(r.Count() <= hoechstens + 2)); Netzplan.Ordnen(b); Assert.All(b.Geraete.GroupBy(g => g.Y), r => Assert.True(r.Count() <= hoechstens));
        foreach (var g in b.Geraete) Assert.DoesNotContain(b.Geraete, o => o != g && Math.Abs(o.X - g.X) < Netzplan.B && Math.Abs(o.Y - g.Y) < Netzplan.H);
        foreach (var l in Netzplan.Szene(b).Prims.OfType<TimelineKit.PLine>()) Assert.DoesNotContain(b.Geraete, g => Math.Max(l.X1, l.X2) > g.X + 1 && Math.Min(l.X1, l.X2) < g.X + Netzplan.B - 1 && Math.Max(l.Y1, l.Y2) > g.Y + 1 && Math.Min(l.Y1, l.Y2) < g.Y + Netzplan.H - 1);
    }

    [Fact]
    public void Fuenfhundert_geraete_bleiben_lesbar_gespeichert() { var b = new NpBuch(); for (var i = 0; i < 500; i++) Netzplan.NeuesGeraet(b, "PC"); Assert.Equal(500, Netzplan.Lesen(Netzplan.Json(b)).Geraete.Count); }

    static IEnumerable<double> Schriften(CObject o) => o is COperator { OpCode.Name: "Tf" } t ? [t.Operands[1] is CReal r ? r.Value : ((CInteger)t.Operands[1]).Value] : o is CSequence s ? s.SelectMany(Schriften) : [];

    [Theory]
    [InlineData(0)]
    [InlineData(7)] // alter, breiter Plan: eine Reihe mit sieben Geräten
    [InlineData(40)]
    public void Pdf_schrift_mindestens_sieben_punkt(int breit)
    {
        var b = Netzplan.Lesen(Netzplan.Beispiel()); for (var i = 0; i < breit; i++) { var g = i + 2 < b.Geraete.Count ? b.Geraete[i + 2] : Netzplan.NeuesGeraet(b, "PC"); (g.X, g.Y) = (40 + i * 156, 400); }
        var f = Path.Combine(Path.GetTempPath(), "t0823k-" + Guid.NewGuid().ToString("N") + ".pdf");
        try { using var d = PdfReader.Open(Netzplan.Pdf(b, f), PdfDocumentOpenMode.Import); var l = d.Pages.Cast<PdfSharp.Pdf.PdfPage>().SelectMany(p => Schriften(ContentReader.ReadContent(p))).ToList(); Assert.NotEmpty(l); Assert.True(l.Min(Math.Abs) >= 6.99, $"kleinste Schrift {l.Min(Math.Abs)} pt"); }
        finally { File.Delete(f); }
    }
}
