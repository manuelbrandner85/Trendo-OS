using System.IO.Compression;
using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Arch;
using Trendo.Core.DreiD;
using Trendo.Core.PromptAction;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0824b STUDIO-ARCHTOUR-01: Sonnenstand, Haus aus dem Grundriss, Gehen mit Kollision, Kamerafahrt, Ausgabe.</summary>
public class T0824b_Rundgang
{
    static RgHaus Haus(string v) => new(Rundgang.Vorlage(v), _ => null);
    static readonly IReadOnlySet<string> Zu = new HashSet<string>();
    static RgProjekt EinRaum(Action<FloorPlan>? mehr = null) { var f = new FloorPlan(); f.AddRectRoom(0, 0, 400, 300, "Zimmer", "wohnen"); f.AddRectRoom(412, 0, 800, 300, "Neben", "schlafen"); f.AddOpening("tuer", 406, 150); f.AddOpening("fenster", 200, -6, 120); mehr?.Invoke(f); var d = new JsonObject(); f.WriteTo(d); return new() { Plan = d }; }

    [Fact(DisplayName = "Sonne: Beispiel des NREL-Verfahrens SPA (17.10.2003, 39,742476° N, 105,1786° W): Zenit 50,11162°, Richtung 194,34024°")]
    public void Sonne_nrel()
    {
        var (h, r) = Sonnenstand.Rechnen(new DateTime(2003, 10, 17, 19, 30, 30), 39.742476, -105.1786); Assert.InRange(90 - h, 50.11162 - .02, 50.11162 + .02); Assert.InRange(r, 194.34024 - .03, 194.34024 + .03);
    }
    [Fact(DisplayName = "Sonne: Meeus Beispiel 25.a (13.10.1992, 0 Uhr): Deklination −7,78507°, Rektaszension 198,38083°")]
    public void Sonne_meeus() { var (d, r, _) = Sonnenstand.Ort(new DateTime(1992, 10, 13)); Assert.InRange(d, -7.795, -7.775); Assert.InRange(r, 198.37, 198.395); }
    [Fact(DisplayName = "Sonne: Berlin am 21.06.2026 geht sie um 04:43 auf und um 21:33 unter; am Pol im Winter gar nicht; mittags steht sie im Süden")]
    public void Sonne_aufgang()
    {
        var a = Sonnenstand.AufUnter(new(2026, 6, 21), 52.52, 13.405, 1, true)!.Value; Assert.InRange(a.Auf.TotalMinutes, 4 * 60 + 42, 4 * 60 + 44.5); Assert.InRange(a.Unter.TotalMinutes, 21 * 60 + 32, 21 * 60 + 34.5); Assert.Null(Sonnenstand.AufUnter(new(2026, 12, 21), 80, 15, 1, false)); var p = new RgProjekt(); Assert.Equal(60.9, Enumerable.Range(0, 96).Max(i => Rundgang.Sonne(p, i / 4.0).Hoehe), 1); Assert.Equal("Süden", Rundgang.Himmelsrichtung(Rundgang.Sonne(p, 13.2).Richtung));
    }
    [Theory(DisplayName = "Sommerzeit: wechselt am letzten Sonntag im März und Oktober")]
    [InlineData(2026, 3, 28, 11)]
    [InlineData(2026, 3, 29, 10)]
    [InlineData(2026, 10, 24, 10)]
    [InlineData(2026, 10, 25, 11)]
    public void Sommerzeit(int j, int m, int t, int utc) => Assert.Equal(utc, Sonnenstand.Utc(new(j, m, t, 12, 0, 0), 1, true).Hour);

    [Fact(DisplayName = "Sonne im Plan: Norden 0 ist oben, mittags kommt sie von unten; um 90° gedreht kommt sie von links")]
    public void Sonne_nord() { var s = Rundgang.ZurSonne((30, 180), 0); Assert.True(s.Z > .8f && s.Y is > .49f and < .51f); s = Rundgang.ZurSonne((30, 180), 90); Assert.True(s.X < -.8f); }

    [Fact(DisplayName = "Haus: Räume, Türen, Fenster und Treppe kommen aus dem Grundriss, in Metern; Boden und Decke liegen auf der richtigen Höhe")]
    public void Aufbau()
    {
        var p = EinRaum(); var h = new RgHaus(p, _ => null); Assert.Equal(["Zimmer", "Neben"], h.Raeume.Select(r => r.Name)); Assert.Equal(12, h.Raeume[0].Flaeche, 1); Assert.Single(h.Tueren); Assert.Single(h.Fenster); Assert.Equal(1.2f, h.Fenster[0].Breite, 2); Assert.Equal(1, h.Fenster[0].Raum); var g = Haus("haus"); Assert.Equal(2, g.Plaene.Count); var t = Assert.Single(g.Treppen); Assert.Equal((g.Plaene[1].Elevation - g.Plaene[0].Elevation) / 100, t.Hub, 2); Assert.True(g.Netze.Sum(n => n.I.Length) > 3000); Assert.All(g.Netze, n => Assert.All(n.P, q => Assert.True(float.IsFinite(q.X + q.Y + q.Z))));
    }

    [Fact(DisplayName = "Gehen: niemand kommt durch Wände, Möbel oder geschlossene Türen; offene Tür geht; an der Wand gleitet man entlang")]
    public void Kollision()
    {
        var h = new RgHaus(EinRaum(f => f.AddItem("schrank", 200, 250)), _ => null); var t = h.Tueren[0].Id; var offen = new HashSet<string> { t }; var s = new Stand(0, 2, 1);
        foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-3, 2) }) { var z = s; for (var i = 0; i < 60; i++) z = h.Gehen(z, new Vector2(x, y) * .4f, Zu, out _); Assert.Equal(1, h.RaumBei(0, z.X, z.Y)); Assert.True(h.Frei(0, new(z.X, z.Y), RgHaus.Koerper - .01f, Zu)); }
        var v = new Stand(0, 3.3f, 1.5f); var a = h.Gehen(v, new(1.6f, 0), Zu, out var an); Assert.Equal(t, an); Assert.Equal(1, h.RaumBei(0, a.X, a.Y)); var b = h.Gehen(v, new(1.6f, 0), offen, out _); Assert.Equal(2, h.RaumBei(0, b.X, b.Y));
        var w = h.Gehen(new(0, .3f, 1), new(-.5f, .5f), Zu, out _); Assert.True(w.Y > 1.3f && w.X > .2f); var unten = h.Gehen(new(0, 2, 1), new(0, 1.9f), Zu, out _); Assert.True(unten.Y < 2.2f - RgHaus.Koerper + .02f, "Schrank hält nicht auf"); Assert.Equal(s, h.Gehen(s, new(float.NaN, 0), Zu, out _));
    }

    [Fact(DisplayName = "Treppe: hinauf ins Obergeschoss und wieder hinunter, die Augenhöhe steigt ohne Sprung")]
    public void Treppe()
    {
        var h = Haus("haus"); var t = h.Treppen[0]; var alle = h.Tueren.Select(x => x.Id).ToHashSet(); var u = t.Mitte - t.Rauf * (t.Tiefe / 2 + .3f); var s = new Stand(0, u.X, u.Y); var y = h.Auge(s).Y; for (var i = 0; i < 200 && s.Geschoss == 0; i++) { s = h.Gehen(s, t.Rauf * .05f, alle, out _); var n = h.Auge(s).Y; Assert.InRange(n - y, -.01f, .12f); y = n; } Assert.Equal(1, s.Geschoss); Assert.Equal(h.Plaene[1].Elevation / 100 + h.P.Auge, y, 2);
        for (var i = 0; i < 200 && !(s.Geschoss == 0 && s.Treppe is null); i++) s = h.Gehen(s, t.Rauf * -.05f, alle, out _); Assert.Equal((0, null), (s.Geschoss, s.Treppe));
    }

    [Theory(DisplayName = "Kamerafahrt: gleichmäßig, ohne Sprung, nie durch Wand oder Möbel, erreicht alle Punkte")]
    [InlineData("wohnung")]
    [InlineData("haus")]
    public void Fahrt(string v)
    {
        var h = Haus(v); var f = h.Fahrt(24); for (var i = 1; i < f.Count; i++) { Assert.True((f[i].Ort - f[i - 1].Ort).Length() < h.P.Tempo / 24 * 1.6, $"Sprung bei {i}"); Assert.True(MathF.Abs(f[i].Blick - f[i - 1].Blick) < 12, $"Blick springt bei {i}"); } var eben = f.Where(b => h.Plaene.Any(p => Math.Abs(b.Ort.Y - p.Elevation / 100 - h.P.Auge) < .001)).ToList(); Assert.All(eben, b => Assert.True(h.Frei(b.Ort.Y > 3 ? 1 : 0, new(b.Ort.X, b.Ort.Z), RgHaus.Koerper - .03f) || h.Treppen.Any(t => (t.Mitte - new Vector2(b.Ort.X, b.Ort.Z)).Length() < t.Tiefe), $"{b.Ort}"));
        Assert.All(h.P.Punkte, q => Assert.Contains(f, b => (new Vector2(b.Ort.X, b.Ort.Z) - new Vector2((float)q.X, (float)q.Y)).Length() < .02f)); h.P.Punkte.RemoveRange(1, h.P.Punkte.Count - 1); Assert.Throws<InvalidOperationException>(() => h.Fahrt(24));
    }
    [Fact(DisplayName = "Kamerafahrt: ohne Tür gibt es keinen Weg, das steht in der Meldung")]
    public void Kein_weg() { var p = EinRaum(f => f.Openings.RemoveAll(o => o.Kind == "tuer")); Rundgang.Anfuegen(p, "A", 0, 2, 1.5, 0); Rundgang.Anfuegen(p, "B", 0, 6, 1.5, 0); Assert.Contains("keinen freien Weg", Assert.Throws<InvalidOperationException>(() => new RgHaus(p, _ => null).Fahrt(24)).Message); }

    [Fact(DisplayName = "Licht: Tag heller als Nacht, Lampe hellt den dunklen Raum auf, Wandfarbe ist im Bild zu sehen")]
    public void Licht()
    {
        double[] Mittel(RgProjekt p, double uhr, float belichtung) { var h = new RgHaus(p, _ => null); var so = Rundgang.Sonne(p, uhr); var a = h.Auge(new(0, 3.2f, 2.4f)); var l = h.LichtBei(so, a); l.Belichtung = belichtung; var b = Raster.Zeichnen(h.Netze, RgHaus.Kamera(a, 270, 0), l, 96, 60, so.Hoehe > 0 ? Raster.Schatten(h.Netze, Rundgang.ZurSonne(so, h.Nord), 512) : null); return [.. Enumerable.Range(0, 3).Select(k => b.Where((_, i) => i % 3 == k).Average(x => x))]; }
        var p = EinRaum(); var id = new RgHaus(p, _ => null).Raeume[0].Id; var tag = Mittel(p, 12, 3); var nacht = Mittel(p, 0, 3); p.Raeume[id] = new() { Lampe = true }; var lampe = Mittel(p, 0, 3); Assert.True(tag[1] > nacht[1] + 20 && lampe[1] > nacht[1] + 20, $"{tag[1]:0} {nacht[1]:0} {lampe[1]:0}"); p.Raeume[id] = new() { Farbe = "#4B5E50" }; var gruen = Mittel(p, 12, 3); Assert.True(gruen[1] < tag[1] - 5 && gruen[1] - gruen[0] > tag[1] - tag[0] + 2);
    }

    [Fact(DisplayName = "GLB: lässt sich wieder lesen, richtige Größe, keine Verweise nach außen; leeres Projekt sagt, was fehlt")]
    public void Glb_lesen() { var h = Haus("wohnung"); var b = RundgangAusgabe.Glb(h); var g = new GlbDatei(b); Assert.True(g.Dreiecke > 1000); Assert.DoesNotContain("\"uri\"", g.Json.ToJsonString()); var w = g.Welt(); var x = g.Teile.SelectMany(t => t.P.Select(q => Vector3.Transform(q, w[t.Knoten]))).ToList(); Assert.InRange(x.Max(q => q.X) - x.Min(q => q.X), 9, 12); Assert.Throws<InvalidOperationException>(() => RundgangAusgabe.Glb(new RgHaus(Rundgang.Vorlage("leer"), _ => null))); }

    [Fact(DisplayName = "HTML: eine Datei ohne Nachladen, CSP sperrt alles Fremde, feindliche Namen bleiben Text, kein Benutzerpfad")]
    public void Html_sicher()
    {
        var p = Rundgang.Vorlage("wohnung"); p.Name = "</script><img src=x onerror=alert(1)>"; var f = Rundgang.Geschosse(p)[0]; f.Rooms[0].Name = "<b>\"'</script>"; f.WriteTo(p.Plan); p.Punkte[0].Name = "</script><script>x"; var s = RundgangAusgabe.Html(new RgHaus(p, _ => null)); Assert.Contains("default-src 'none'", s); Assert.DoesNotContain("://", s); Assert.DoesNotContain("<img", s); Assert.DoesNotContain("fetch(", s); Assert.DoesNotContain("XMLHttpRequest", s); Assert.Equal(Regex.Matches(s, "<script").Count, Regex.Matches(s, "</script>").Count); Assert.Equal(Regex.Matches(RundgangAusgabe.Html(Haus("wohnung")), "<script").Count, Regex.Matches(s, "<script").Count); Assert.DoesNotContain(Environment.UserName, Regex.Replace(s, "[A-Za-z0-9+/=]{200,}", ""), StringComparison.OrdinalIgnoreCase); Assert.True(s.Length < 12_000_000);
    }
    [Fact(DisplayName = "Blender-Szene: Möbel in Metern, Sonne, Lampen nur wenn an, Kamera auf Augenhöhe")]
    public void Szene() { var p = Rundgang.Vorlage("wohnung"); var h = new RgHaus(p, _ => null); p.Raeume[h.Raeume[0].Id] = new() { Lampe = true }; h = new(p, _ => null); var s = RundgangAusgabe.Szene(h, (30, 180), [new(h.Auge(new(0, 2, 2)), 0, 0)]); Assert.Single(s["lampen"]!.AsArray()); Assert.Equal(h.Plaene[0].Items.Count, s["items"]!.AsArray().Count); var k = s["kameras"]![0]!.AsArray().Select(x => (double)x!).ToArray(); Assert.Equal([2, -2, 1.65, 2, -1, 1.65], k.Select(x => Math.Round(x, 2))); Assert.Equal(285, (double)s["nord"]!, 1); }

    [Fact(DisplayName = "Feindliche Dokumente: unmögliche Maße, zu viele Teile, falsche Typen, Tiefe und ungültige Werte werden verständlich abgelehnt")]
    public void Feindlich()
    {
        var nr = 0; void Plan(Action<FloorPlan> f) { nr++; Assert.True(Record.Exception(() => new RgHaus(EinRaum(f), _ => null)) is InvalidDataException, $"Plan {nr}"); } Plan(f => f.Walls[0].X1 = 1e9); Plan(f => f.Walls[0].Height = 1e7); Plan(f => f.Openings[0].Width = -5); Plan(f => f.AddItem("sofa", 0, 0).W = 1e8); Plan(f => { for (var i = 0; i < Rundgang.MaxMoebel + 1; i++) f.AddItem("stuhl", 10, 10); }); Plan(f => f.Rooms[0].Points.AddRange(Enumerable.Repeat(f.Rooms[0].Points[0], 500)));
        foreach (var j in new[] { "{\"punkte\":5}", "{\"punkte\":[null]}", "{\"plan\":null}", "{\"raeume\":{\"a\":null}}", "{\"datum\":\"gestern\"}", "{\"uhr\":99}", "{\"breite\":1e300}", "{\"auge\":0}", "{\"raeume\":{\"a\":{\"farbe\":\"url(x)\"}}}", "{\"raeume\":{\"a\":{\"boden\":\"../x\"}}}", "{\"punkte\":[{\"id\":\"../a\",\"name\":\"x\"}]}", "{\"punkte\":[{\"id\":\"a\",\"name\":\"x\"},{\"id\":\"a\",\"name\":\"y\"}]}", "{\"name\":\"" + new string('x', 100) + "\"}", "{\"raeume\":" + string.Concat(Enumerable.Repeat("{\"a\":", 50)) + "1" + new string('}', 51) }) Assert.True(Record.Exception(() => Rundgang.Lesen(JsonNode.Parse(j)!.AsObject())) is InvalidDataException, j);
        Assert.Throws<InvalidDataException>(() => Rundgang.Geschosse(new() { Plan = JsonNode.Parse("{\"plan\":{\"walls\":[null],\"rooms\":7}}")!.AsObject() })); var p = new RgProjekt(); for (var i = 0; i < Rundgang.MaxPunkte; i++) Rundgang.Anfuegen(p, "P", 0, 0, 0, 0); Assert.Throws<InvalidOperationException>(() => Rundgang.Anfuegen(p, "P", 0, 0, 0, 0)); Assert.Equal(p.Punkte.Count, p.Punkte.Select(q => q.Name).Distinct().Count());
        Assert.DoesNotContain(Rundgang.Dateiname(new() { Name = "..\\..\\x:y|z" }), c => c is '\\' or ':' or '|' or '/');
    }

    [Fact(DisplayName = "Norden drehen ändert jedes Geschoss an seinem Platz, nichts geht verloren")]
    public void Geschosse_bleiben() { var p = Rundgang.Vorlage("haus"); var v = Rundgang.Geschosse(p); Rundgang.PlanAendern(p.Plan, g => g.North = 33); var n = Rundgang.Geschosse(p); Assert.Equal(v.Select(g => (g.LevelName, g.Rooms.Count, g.Items.Count)), n.Select(g => (g.LevelName, g.Rooms.Count, g.Items.Count))); Assert.All(n, g => Assert.Equal(33, g.North)); }

    [Fact(DisplayName = "Adapter: Beispiel als HTML-Datei; unbekanntes Haus und unmögliche Uhrzeit werden abgelehnt")]
    public void Adapter_html()
    {
        var ad = PromptActions.CreateDefault().Single(a => a.StudioId == "STUDIO-ARCHTOUR-01"); Assert.False(ad.CanPerformSideEffect); Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["haus"] = "schloss" })); Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["haus"] = "haus", ["uhr"] = "77" }));
        Assert.Contains("default-src 'none'", Encoding.UTF8.GetString(T0824bAdapterLauf.Datei("STUDIO-ARCHTOUR-01", "Haus: haus\nUhr: 15", ".html")));
    }
}
