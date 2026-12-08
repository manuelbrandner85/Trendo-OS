using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.DreiD;
using Trendo.Core.PromptAction;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0824b STUDIO-CHARACTER-01: Figur lesen, Haltungen, Bewegungen, Übertragen, Ausgabe.</summary>
public class T0824b_Figur
{
    static string Asset(string n) { var d = new DirectoryInfo(AppContext.BaseDirectory); while (d is not null && !File.Exists(Path.Combine(d.FullName, "Trendo.sln"))) d = d.Parent; return Path.Combine(d!.FullName, "src", "Trendo.App", "Assets", n); }
    static readonly Lazy<byte[]> Roh = new(() => FigurPlan.Beispiel); static FigurDatei Figur() => new(Roh.Value);

    [Fact(DisplayName = "T-0824i Figur: Die Skelettlinien liegen auch ohne Haltung im Körper (vorher hingen die Arme gerade herunter)")]
    public void Skelett_passt_in_der_Ruhelage_zum_Netz()
    {
        var f = Figur(); var punkte = f.Netze(null).SelectMany(n => n.P).ToArray(); float Weg(System.Numerics.Vector3 o) => punkte.Min(p => (p - o).Length());
        foreach (var r in new[] { Rolle.HandL, Rolle.HandR, Rolle.UnterarmL, Rolle.UnterarmR, Rolle.FussL, Rolle.FussR, Rolle.Kopf }) Assert.True(Weg(f.S.RuheOrt(r)) < .1f, $"{r}: {Weg(f.S.RuheOrt(r))} m neben dem Körper");
        var spitze = punkte.MaxBy(p => p.X); float Hand(System.Numerics.Vector3 o) => (spitze - o).Length(); // Fingerspitze der abgespreizten Hand
        Assert.True(Hand(f.S.RuheOrt(Rolle.HandL)) < .25f && Hand(f.S.Stellen(new()).Ort(Rolle.HandL)) > .25f, $"neu {Hand(f.S.RuheOrt(Rolle.HandL))} m, alte Linie {Hand(f.S.Stellen(new()).Ort(Rolle.HandL))} m");
    }

    [Fact(DisplayName = "Figur: Beispielfigur ist vollständig, 1,78 m groß, steht auf dem Boden, jeder Punkt hängt am Skelett, Lizenz CC0")]
    public void Beispiel() { var f = Figur(); Assert.True(f.S.Brauchbar, string.Join(",", f.S.Fehlt)); Assert.InRange(f.Hoehe, 1.77f, 1.82f); Assert.All(f.Pruefen(), p => Assert.True(p.Gut, p.Was + ": " + p.Text)); Assert.Contains("CC0", f.Herkunft); Assert.Equal(53, f.G.Length); Assert.True(f.D.Dreiecke > 20000); }

    [Theory(DisplayName = "Figur: Grad und Drehung passen in beide Richtungen zusammen")]
    [InlineData(Rolle.OberarmL, 60, 30, 20)] [InlineData(Rolle.OberarmR, 120, 15, -30)] [InlineData(Rolle.OberschenkelR, 80, 20, 10)] [InlineData(Rolle.Ruecken, 30, -20, 35)] [InlineData(Rolle.UnterschenkelL, 110, 0, 0)] [InlineData(Rolle.OberarmL, 0, 140, 0)]
    public void Grad(Rolle r, float b, float n, float d) { var e = FigurKern.InGrad(r, FigurKern.AusGrad(r, new(b, n, d))); Assert.Equal(b, e.X, 1); Assert.Equal(n, e.Y, 1); Assert.Equal(d, e.Z, 1); }

    [Fact(DisplayName = "Figur: Richtungen stimmen – Arm heben geht nach vorn oben, Knie beugen bringt den Fuß nach hinten, Ellbogen beugen die Hand nach vorn, zur Seite heißt vom Körper weg")]
    public void Richtung()
    {
        var s = Figur().S; Skelett.Stellung St(Rolle r, float b, float n = 0) { var p = new Pose(); p.Q[(int)r] = FigurKern.AusGrad(r, new(b, n, 0)); return s.Stellen(p); } var g = s.Stellung0; foreach (var o in new[] { 0, 8 })
        {
            var x = o == 0 ? 1 : -1; Assert.True(g.Ort(Rolle.HandL + o).X * x > 0); Assert.True(g.Ort(Rolle.HandL + o).Y < g.Ort(Rolle.UnterarmL + o).Y); var a = St(Rolle.OberarmL + o, 90); Assert.True(a.Ort(Rolle.HandL + o).Z > g.Ort(Rolle.HandL + o).Z + .4f); Assert.True(St(Rolle.UnterarmL + o, 90).Ort(Rolle.HandL + o).Z > .15f); Assert.True(St(Rolle.UnterschenkelL + o, 90).Ort(Rolle.FussL + o).Z < -.3f);
            Assert.True(St(Rolle.OberarmL + o, 0, 80).Ort(Rolle.HandL + o).X * x > g.Ort(Rolle.HandL + o).X * x + .3f); Assert.True(St(Rolle.OberschenkelL + o, 0, 30).Ort(Rolle.FussL + o).X * x > g.Ort(Rolle.FussL + o).X * x + .2f);
        }
        Assert.True(St(Rolle.Ruecken, 40).Ort(Rolle.Kopf).Z > g.Ort(Rolle.Kopf).Z + .1f);
    }

    [Fact(DisplayName = "Figur: Arm und Bein greifen genau ans Ziel, Knie zeigt nach vorn, außer Reichweite meldet den Abstand")]
    public void Greifen()
    {
        var s = Figur().S; var p = new Pose(); var z = s.Stellung0.Ort(Rolle.HandR) + new Vector3(-.1f, .4f, .3f); Assert.Equal(0, s.Greifen(p, Rolle.HandR, z)); Assert.True((s.Stellen(p).Ort(Rolle.HandR) - z).Length() < .003f); var f = s.Stellung0.Ort(Rolle.FussL) + new Vector3(0, .25f, .2f); Assert.Equal(0, s.Greifen(p, Rolle.FussL, f)); var st = s.Stellen(p); Assert.True((st.Ort(Rolle.FussL) - f).Length() < .003f); Assert.True(st.Ort(Rolle.UnterschenkelL).Z > st.Ort(Rolle.FussL).Z);
        Assert.InRange(FigurKern.InGrad(Rolle.UnterschenkelL, p.Q[(int)Rolle.UnterschenkelL]).X, 5, 145); Assert.True(s.Greifen(p, Rolle.HandL, new(5, 1, 0)) > 3);
    }

    [Fact(DisplayName = "Figur: Grenzen halten Gelenke im möglichen Bereich")]
    public void Grenzen() { var p = new Pose(); p.Q[(int)Rolle.UnterschenkelL] = FigurKern.AusGrad(Rolle.UnterschenkelL, new(-40, 0, 0)); var q = FigurKern.Begrenzen(p); Assert.Equal(0, FigurKern.InGrad(Rolle.UnterschenkelL, q.Q[(int)Rolle.UnterschenkelL]).X, 1); Assert.Equal(new Vector3(150, 0, 80), FigurKern.Begrenzen(Rolle.UnterarmR, new(200, 9, 99))); }

    [Theory(DisplayName = "Figur: Bewegungen – Füße rutschen nicht, Schleife ohne Sprung, nichts sinkt in den Boden, Gelenke bleiben in ihren Grenzen")]
    [InlineData("stehen", 1)] [InlineData("stehen", 2)] [InlineData("gehen", 1.3)] [InlineData("gehen", .7)] [InlineData("gehen", 1.8)] [InlineData("laufen", 3)] [InlineData("laufen", 4.5)] [InlineData("sitzen", .46)] [InlineData("springen", .3)] [InlineData("springen", .5)]
    public void Bewegung(string art, double wert)
    {
        var s = Figur().S; var a = Bewegungen.Rechnen(art, s, (float)wert); var m = Bewegungen.Messen(s, a); Assert.True(m.Rutschen < .006f, $"Rutschen {m.Rutschen * 1000:0.0} mm"); Assert.True(m.TiefsterPunkt > -.006f, $"Boden {m.TiefsterPunkt * 1000:0.0} mm"); Assert.True(m.UeberGrenze == 0, $"{m.UeberGrenze} über Grenze: {m.Schlimmstes} " + string.Join(" | ", a.Bilder.SelectMany((p, i) => Enumerable.Range(1, 18).Select(r => (i, r, e: FigurKern.InGrad((Rolle)r, p.Q[r])))).Where(x => FigurKern.Ueber((Rolle)x.r, x.e) > 2).Take(14).Select(x => $"{x.i} {(Rolle)x.r} {x.e:0}"))); if (a.Schleife || art == "springen") Assert.True(m.Schleifensprung < .012f, $"Sprung {m.Schleifensprung * 1000:0.0} mm");
        if (art == "stehen") Assert.True(m.Gleichgewicht > .02f, $"Gleichgewicht {m.Gleichgewicht}"); for (var i = 1; i < a.Bilder.Count; i++) { var x = s.Stellen(a.Bilder[i - 1]); var y = s.Stellen(a.Bilder[i]); for (var r = 0; r < FigurKern.Rollen; r++) Assert.True((x.Rp[r] - y.Rp[r]).Length() * a.Rate < 14, $"Bild {i}: {(Rolle)r} springt"); }
    }

    [Fact(DisplayName = "Figur: Gehen legt genau Tempo mal Zeit zurück, am Platz bleibt das Becken stehen; Sprunghöhe stimmt mit v² / 2g überein")]
    public void Weg()
    {
        var s = Figur().S; var g = Bewegungen.Rechnen("gehen", s, 1.3f); var v = 1.3f * MathF.Sqrt((s.M.Ober + s.M.Unter) / .88f); Assert.Equal(v * g.Dauer, g.Weg[^1].Z, 3); Assert.True(g.Bilder.Max(p => MathF.Abs(p.Becken.Z)) < .001f); Assert.InRange(60 * 2 / g.Dauer, 100, 125); // rund 110 Schritte je Minute, übliche Werte 100 bis 120
        var j = Bewegungen.Rechnen("springen", s, .3f, 120); var h = .3f * (s.M.Ober + s.M.Unter) / .88f; var oben = .035f * (s.M.Ober + s.M.Unter); Assert.Equal(h, j.Bilder.Max(p => p.Becken.Y) - oben, 2); var k = Enumerable.Range(0, j.Bilder.Count).MaxBy(i => j.Bilder[i].Becken.Y); Assert.InRange(-(j.Bilder[k + 4].Becken.Y - 2 * j.Bilder[k].Becken.Y + j.Bilder[k - 4].Becken.Y) * 900, 9.3f, 10.3f);
    }

    [Fact(DisplayName = "Figur: Schwerpunkt liegt im Stand bei gut der Hälfte der Körpergröße und lässt sich wieder über die Füße bringen")]
    public void Schwerpunkt()
    {
        var f = Figur(); var c = f.S.Schwerpunkt(f.S.Stellung0); Assert.InRange(c.Y / f.Hoehe, .52f, .60f); var p = new Pose(); p.Q[(int)Rolle.Ruecken] = FigurKern.AusGrad(Rolle.Ruecken, new(60, 0, 0)); p.Q[(int)Rolle.OberarmL] = p.Q[(int)Rolle.OberarmR] = FigurKern.AusGrad(Rolle.OberarmL, new(90, 0, 0)); var vor = f.S.Gleichgewicht(f.S.Stellen(p)); var q = f.S.Ausgleichen(p); var nach = f.S.Stellen(q); Assert.True(f.S.Gleichgewicht(nach) > .04f && f.S.Gleichgewicht(nach) > vor, $"{vor} {f.S.Gleichgewicht(nach)}"); Assert.True((nach.Ort(Rolle.FussL) - f.S.Stellung0.Ort(Rolle.FussL)).Length() < .004f);
    }

    [Fact(DisplayName = "Figur: Ausgabe als GLB lässt sich lesen, Netz und Bilder sind unverändert, Bewegung stimmt auf Millimeter, Vorwärtsweg nur auf Wunsch")]
    public void Ausgabe()
    {
        var f = Figur(); var a = Bewegungen.Rechnen("gehen", f.S, 1.3f); var b = f.Glb([a, Bewegungen.Rechnen("stehen", f.S, 1)], false); var g = new FigurDatei(b); Assert.Equal(["Gehen", "Stehen"], g.D.Animationen.Select(x => x.Name)); Assert.Equal(f.D.Dreiecke, g.D.Dreiecke); Assert.Equal(f.D.Bilder[0], g.D.Bilder[0]); Assert.Contains("CC0", g.Herkunft);
        var zur = Bewegungen.AusGlb(g.D, g.S, g.G, g.D.Animationen[0]); for (var i = 0; i < a.Bilder.Count; i += 5) { var x = f.S.Stellen(a.Bilder[i]); var y = g.S.Stellen(zur.Bilder[i]); foreach (var r in new[] { Rolle.HandL, Rolle.FussL, Rolle.FussR, Rolle.Kopf }) Assert.True((x.Ort(r) - y.Ort(r)).Length() < .003f, $"{i} {r} {(x.Ort(r) - y.Ort(r)).Length()}"); }
        float Vor(byte[] q) { var d = new GlbDatei(q); var w = d.Welt(d.Abspielen(d.Animationen[0], 99)); return w[d.K.FindIndex(k => k.Name == "pelvis")].M43 - d.Welt(d.Abspielen(d.Animationen[0], 0))[d.K.FindIndex(k => k.Name == "pelvis")].M43; } Assert.Equal(a.Weg[^1].Z, Vor(b), 2); Assert.Equal(0, Vor(f.Glb([a], true)), 2);
    }

    /// <summary>Anderes Skelett: andere Namen, T-Haltung, Zentimeter, Z oben, andere Maße.</summary>
    internal static string BvhText(int bilder = 2, string kanal = "")
    {
        var sb = new StringBuilder("HIERARCHY\nROOT Hips\n{\nOFFSET 0 0 0\nCHANNELS 6 Xposition Yposition Zposition Zrotation Xrotation Yrotation\n"); void J(string n, string o, string innen) => sb.Append($"JOINT {n}\n{{\nOFFSET {o}\nCHANNELS 3 Zrotation Xrotation Yrotation\n{innen}"); const string E = "End Site\n{\nOFFSET 0 0 5\n}\n";
        J("Spine", "0 10 0", ""); J("Chest", "0 20 0", ""); J("Neck", "0 20 0", ""); J("Head", "0 10 0", E + "}\n}\n"); foreach (var (s, x) in new[] { ("Left", 1), ("Right", -1) }) { J(s + "Shoulder", $"{3 * x} 15 0", ""); J(s + "Arm", $"{14 * x} 0 0", ""); J(s + "ForeArm", $"{28 * x} 0 0", ""); J(s + "Hand", $"{25 * x} 0 0", E + "}\n}\n}\n}\n"); } sb.Append("}\n}\n"); foreach (var (s, x) in new[] { ("Left", 1), ("Right", -1) }) { J(s + "UpLeg", $"{9 * x} -5 0", ""); J(s + "Leg", "0 -42 0", ""); J(s + "Foot", "0 -40 0", ""); J(s + "ToeBase", "0 -6 13", E + "}\n}\n}\n}\n"); }
        sb.Append($"}}\nMOTION\nFrames: {bilder}\nFrame Time: 0.0333333\n"); for (var i = 0; i < bilder; i++) { sb.Append("0 95 0 0 0 0"); for (var k = 0; k < 20; k++) sb.Append(k == 6 ? $" 0 0 {-i * 45}" : kanal.Length > 0 ? " " + kanal : " 0 0 0"); sb.Append('\n'); } return sb.ToString();
    }

    [Fact(DisplayName = "Figur: BVH einlesen überträgt auf die Figur – T-Haltung bleibt T-Haltung, gebeugter Ellbogen bleibt gebeugt")]
    public void BvhLesen()
    {
        var a = Bvh.Lesen(BvhText(3), "Test", out _); var s = Figur().S; Assert.Equal(3, a.Bilder.Count); var t = s.Stellen(a.Bilder[0]); Assert.InRange(t.Ort(Rolle.HandL).Y - t.Ort(Rolle.OberarmL).Y, -.03f, .03f); Assert.True(t.Ort(Rolle.HandL).X > .55f && t.Ort(Rolle.HandR).X < -.55f); Assert.InRange(MathF.Min(s.Sohle(t, false).Min(p => p.Y), s.Sohle(t, true).Min(p => p.Y)), -.03f, .03f);
        Assert.Equal(90, FigurKern.InGrad(Rolle.UnterarmL, a.Bilder[2].Q[(int)Rolle.UnterarmL]).X, 0); Assert.Equal(0, FigurKern.InGrad(Rolle.UnterarmR, a.Bilder[2].Q[(int)Rolle.UnterarmR]).X, 0);
    }

    [Fact(DisplayName = "Figur: anderes Skelett (Zentimeter, Z oben, andere Namen) wird erkannt, aufgerichtet und geht ohne Rutschen")]
    public void AnderesSkelett()
    {
        string[] n = ["Armature_Hips", "spine", "chest", "head", "upper_arm.L", "forearm.L", "hand.L", "upper_arm.R", "forearm.R", "hand.R", "thigh.L", "shin.L", "foot.L", "thigh.R", "shin.R", "foot.R"]; int[] e = [-1, 0, 1, 2, 2, 4, 5, 2, 7, 8, 0, 10, 11, 0, 13, 14]; Vector3[] y = [new(0, 60, 0), new(0, 70, 0), new(0, 85, 0), new(0, 105, 0), new(12, 98, 0), new(32, 98, 0), new(50, 98, 0), new(-12, 98, 0), new(-32, 98, 0), new(-50, 98, 0), new(6, 58, 0), new(6, 32, 1), new(6, 6, 0), new(-6, 58, 0), new(-6, 32, 1), new(-6, 6, 0)]; n[0] = "hips";
        var s = new Skelett(n, e, [.. y.Select(p => new Vector3(p.X, -p.Z, p.Y))], [.. n.Select(_ => Quaternion.Identity)], .01f); Assert.True(s.Brauchbar, string.Join(",", s.Fehlt)); Assert.True(s.Stellung0.Ort(Rolle.Kopf).Y > .9f); var a = Bewegungen.Rechnen("gehen", s, 1.3f); var m = Bewegungen.Messen(s, a); Assert.True(m.Rutschen < .006f && m.TiefsterPunkt > -.006f, m.ToString()); Assert.True(a.Weg[^1].Z / a.Dauer < 1.1f);
    }

    [Fact(DisplayName = "Figur: Übergang Stehen–Gehen–Stehen läuft ohne Sprung weiter, Füße rutschen im Übergang höchstens wenige Zentimeter; Schlüsselbilder treffen ihre Haltung")]
    public void Uebergang()
    {
        var s = Figur().S; Ablauf st = Bewegungen.Rechnen("stehen", s, 1), g = Bewegungen.Rechnen("gehen", s, 1.3f); var a = Bewegungen.Verbinden(s, "Los", [(st, 1.5f, 0), (g, 3, .4f), (st, 1.5f, .4f)]); Assert.Equal(6, a.Dauer, 1); for (var i = 1; i < a.Bilder.Count; i++) { var d = a.Weg[i].Z - a.Weg[i - 1].Z; Assert.InRange(d, -.001f, .06f); Assert.True((s.Stellen(a.Bilder[i], a.Weg[i]).Ort(Rolle.Kopf) - s.Stellen(a.Bilder[i - 1], a.Weg[i - 1]).Ort(Rolle.Kopf)).Length() < .08f); } Assert.InRange(a.Weg[^1].Z, 3.2f, 4.4f);
        var p = new Pose(); p.Q[(int)Rolle.OberarmL] = FigurKern.AusGrad(Rolle.OberarmL, new(90, 0, 0)); foreach (var k in Bewegungen.Kurven) { var l = new[] { new Bewegungen.Schluessel(0, new(), k.Id), new(1, p, k.Id), new(2, new(), k.Id) }; Assert.Equal(90, FigurKern.InGrad(Rolle.OberarmL, Bewegungen.Zwischen(l, 1).Q[(int)Rolle.OberarmL]).X, 1); if (k.Id == "gerade") Assert.Equal(45, FigurKern.InGrad(Rolle.OberarmL, Bewegungen.Zwischen(l, .5f).Q[(int)Rolle.OberarmL]).X, 1); if (k.Id == "halten") Assert.Equal(0, FigurKern.InGrad(Rolle.OberarmL, Bewegungen.Zwischen(l, .9f).Q[(int)Rolle.OberarmL]).X, 1); }
    }

    [Fact(DisplayName = "Figur: Übergänge Stehen–Gehen–Laufen–Stehen und Gehen–Sitzen rutschen unter 3 cm und sinken nicht ein")]
    public void Uebergang_fuesse()
    {
        var s = Figur().S; Ablauf A(string a, float w) => Bewegungen.Rechnen(a, s, w); Ablauf st = A("stehen", 1), g = A("gehen", 1.3f), l = A("laufen", 3); foreach (var a in new[] { Bewegungen.Verbinden(s, "a", [(st, 1.5f, 0), (g, 3, .4f), (st, 1.5f, .4f)]), Bewegungen.Verbinden(s, "b", [(g, 2.3f, 0), (l, 2, .4f), (g, 2, .4f)]), Bewegungen.Verbinden(s, "c", [(g, 2.1f, 0), (A("sitzen", .46f), 2.4f, .4f)]) }) { var m = Bewegungen.Messen(s, a); Assert.True(m.Rutschen < .03f && m.TiefsterPunkt > -.01f, m.ToString()); }
    }

    [Fact(DisplayName = "Figur: Schlüsselbilder aus einer gerechneten Bewegung treffen Hände, Füße und Kopf auf 1 cm")]
    public void InSchluessel()
    {
        var s = Figur().S; foreach (var (art, w) in new[] { ("gehen", 1.3f), ("sitzen", .46f), ("springen", .35f) })
        {
            var a = Bewegungen.Rechnen(art, s, w); var k = FigurPlan.InSchluessel(a, s); Assert.InRange(k.Count, 3, a.Bilder.Count); var l = k.Select(b => new Bewegungen.Schluessel((float)b.T, b.Haltung(), b.Kurve)).ToList(); for (var i = 0; i < a.Bilder.Count; i++) { var x = s.Stellen(a.Bilder[i]); var y = s.Stellen(Bewegungen.Zwischen(l, i / a.Rate)); foreach (var r in new[] { Rolle.HandL, Rolle.HandR, Rolle.FussL, Rolle.FussR, Rolle.Kopf }) Assert.True((x.Ort(r) - y.Ort(r)).Length() < .0115f, $"{art} Bild {i} {r}"); }
        }
    }

    [Fact(DisplayName = "Figur: Dokument geht unverändert hin und zurück; beschädigte, übergroße und ausbrechende Angaben werden abgelehnt")]
    public void Dokument()
    {
        foreach (var v in FigurPlan.Vorlagen) { var j = FigurPlan.Json(FigurPlan.Vorlage(v.Id)); Assert.Equal(j.ToJsonString(), FigurPlan.Json(FigurPlan.Lesen(j)).ToJsonString()); }
        void Nein(Action<FigurProjekt> f) { var p = FigurPlan.Vorlage("gang"); f(p); Assert.Throws<InvalidDataException>(() => FigurPlan.Lesen(FigurPlan.Json(p))); }
        Nein(p => p.Figur = "../geheim.glb"); Nein(p => p.Figur = "C:/x.glb"); Nein(p => p.Name = ""); Nein(p => p.Faktor = -1); Nein(p => p.Bewegungen[0].Wert = 99); Nein(p => p.Bewegungen[0].Art = "fliegen"); Nein(p => p.Bewegungen[1].Id = p.Bewegungen[0].Id); Nein(p => p.Ablauf[0].Bewegung = "b99"); Nein(p => p.Ablauf[0].Sek = 1e9); Nein(p => { for (var i = 0; i < 70; i++) FigurPlan.Anfuegen(p, "gehen"); }); Nein(p => p.Bewegungen.Add(new() { Id = "b9", Name = "x", Art = "schluessel" })); Nein(p => p.Bewegungen.Add(new() { Id = "b9", Name = "x", Art = "schluessel", Bilder = [new() { Id = "k1", Q = { ["Kopf"] = [0, 0, 0, 0] } }] })); Nein(p => p.Rollen["Nase"] = "x");
        foreach (var t in new[] { "{\"bewegungen\":null}", "{\"bewegungen\":[null]}", "{\"ablauf\":5}", "{\"rollen\":[]}" }) Assert.Throws<InvalidDataException>(() => FigurPlan.Lesen((System.Text.Json.Nodes.JsonObject)System.Text.Json.Nodes.JsonNode.Parse(t)!)); Assert.Throws<ArgumentException>(() => FigurPlan.Anfuegen(new(), "gehen", 50));
    }

    [Fact(DisplayName = "Figur: Adapter erzeugt eine GLB mit Figur und Bewegung, unbekannte Art und unmöglicher Wert werden abgelehnt")]
    public void Adapter_bewegung()
    {
        var ad = PromptActions.CreateDefault().Single(a => a.StudioId == "STUDIO-CHARACTER-01"); Assert.False(ad.CanPerformSideEffect); Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["art"] = "fliegen" })); Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["art"] = "gehen", ["wert"] = "500" }));
        var d = new GlbDatei(T0824bAdapterLauf.Datei("STUDIO-CHARACTER-01", "Art: gehen\nWert: 1,2", ".glb")); Assert.Single(d.Animationen); Assert.True(d.Dreiecke > 20000);
    }

    static byte[] Aendern(Func<string, string> f) { var d = new GlbDatei(Roh.Value); return MaterialAusgabe.GlbPacken((System.Text.Json.Nodes.JsonObject)System.Text.Json.Nodes.JsonNode.Parse(f(d.Json.ToJsonString()))!, d.Bin); }
    static JsonObject J(string s) => JsonNode.Parse(s.Replace((char)39, (char)34))!.AsObject();
    /// <summary>64 KB Daten, dazu die Beschreibung. Die Tests setzen eine kleine Speichergrenze, damit auch ein Fehler den PC nicht füllt.</summary>
    static byte[] Klein(Action<JsonObject> f) { var j = J("{'asset':{'version':'2.0'},'buffers':[{'byteLength':65536}],'bufferViews':[{'buffer':0,'byteLength':65536}],'nodes':[{'name':'a','mesh':0}],'accessors':[{'bufferView':0,'componentType':5126,'count':4800,'type':'VEC3'},{'bufferView':0,'componentType':5126,'count':4096,'type':'SCALAR'}],'meshes':[{'primitives':[]}],'images':[],'skins':[],'animations':[]}"); f(j); return MaterialAusgabe.GlbPacken(j, new byte[65536]); }
    static void Mal(JsonNode? l, int n, Func<int, string> s) { for (var i = 0; i < n; i++) l!.AsArray().Add(J(s(i))); }
    const long MB = 1 << 20;
    [Fact(DisplayName = "GLB: viele Verweise auf dieselben Daten belegen den Speicher nur einmal, jede neue Kopie zählt vorher gegen die Grenze")]
    public void Speichergrenze()
    {
        static void Nein(string teil, Action<JsonObject> f) { var x = Assert.Throws<InvalidDataException>(() => new GlbDatei(Klein(f), MB)); Assert.Contains(teil, x.Message); }
        var g = new GlbDatei(Klein(j => Mal(j["images"], 200, _ => "{'bufferView':0}")), MB); Assert.Equal(200, g.Bilder.Count); Assert.All(g.Bilder, b => Assert.Same(g.Bilder[0], b));
        const string K = "{'sampler':0,'target':{'node':0,'path':'translation'}}"; void Anim(JsonObject j, int n) { j["animations"]!.AsArray().Add(J("{'samplers':[{'input':1,'output':0}],'channels':[]}")); j["accessors"]![0]!["count"] = 4096; Mal(j["animations"]![0]!["channels"], n, _ => K); }
        g = new GlbDatei(Klein(j => Anim(j, 2000)), MB); Assert.Equal(2000, g.Animationen[0].Kurven.Count); Assert.All(g.Animationen[0].Kurven, k => { Assert.Same(g.Animationen[0].Kurven[0].Zeiten, k.Zeiten); Assert.Same(g.Animationen[0].Kurven[0].Werte, k.Werte); });
        Nein("Speicher", j => { Mal(j["bufferViews"], 40, i => $"{{'buffer':0,'byteOffset':{i},'byteLength':65000}}"); Mal(j["images"], 40, i => $"{{'bufferView':{i + 1}}}"); });
        Nein("Speicher", j => Mal(j["meshes"]![0]!["primitives"], 40, _ => "{'attributes':{'POSITION':0}}"));
        Nein("Speicher", j => { j["animations"]!.AsArray().Add(J("{'samplers':[],'channels':[]}")); Mal(j["accessors"], 40, _ => "{'bufferView':0,'componentType':5126,'count':4096,'type':'VEC3'}"); var a = j["animations"]![0]!; Mal(a["samplers"], 40, i => $"{{'input':1,'output':{i + 2}}}"); Mal(a["channels"], 40, i => $"{{'sampler':{i},'target':{{'node':0,'path':'translation'}}}}"); foreach (var x in j["accessors"]!.AsArray().Skip(2)) x!["type"] = "VEC4"; });
        Nein("mehr als 256 Bilder", j => Mal(j["images"], 257, _ => "{'bufferView':0}")); Nein("zu viele Skelette", j => Mal(j["skins"], 257, _ => "{'joints':[0]}")); Nein("keine Daten", j => { Anim(j, 1); j["accessors"]![1]!.AsObject().Remove("bufferView"); }); Nein("keine Daten", j => { Anim(j, 1); j["accessors"]![0]!.AsObject().Remove("bufferView"); });
        Nein("keine Daten", j => { Mal(j["accessors"], 1, _ => "{'componentType':5125,'count':3,'type':'SCALAR'}"); Mal(j["meshes"]![0]!["primitives"], 1, _ => "{'attributes':{'POSITION':0},'indices':2}"); });
        Assert.Equal(GlbDatei.MaxSpeicher, typeof(GlbDatei).GetConstructors()[0].GetParameters()[1].DefaultValue); Assert.True(new FigurDatei(Roh.Value).S.Brauchbar);
    }
    [Fact(DisplayName = "BVH: eine Datei voller kurzer Wörter braucht kein Vielfaches ihrer Größe, zu viele Kanäle werden abgelehnt")]
    public void Bvh_speicher()
    {
        var text = "HIERARCHY ROOT a { OFFSET 0 0 0 CHANNELS 7 " + string.Concat(Enumerable.Repeat("1 ", 2_000_000)); var vor = GC.GetAllocatedBytesForCurrentThread(); Assert.Throws<InvalidDataException>(() => Bvh.Lesen(text, "x", out _)); Assert.True(GC.GetAllocatedBytesForCurrentThread() - vor < 1_000_000);
        var viel = "HIERARCHY ROOT a { OFFSET 0 0 0 " + string.Concat(Enumerable.Repeat("CHANNELS 1 Xposition ", 3001)) + "}"; Assert.Contains("zu viele Kanäle", Assert.Throws<InvalidDataException>(() => Bvh.Lesen(viel, "x", out _)).Message);
    }

    [Fact(DisplayName = "Figur: kaputte und feindliche Dateien werden verständlich abgelehnt, Mixamo-Figuren nicht ausgegeben")]
    public void Feindlich()
    {
        foreach (var b in new byte[][] { [], [1, 2, 3], Roh.Value[..5000], [.. Roh.Value[..20], .. new byte[4000]], Aendern(s => s.Replace("\"buffers\":[{", "\"buffers\":[{\"uri\":\"../../geheim.bin\",")), Aendern(s => s.Replace("\"images\":[{", "\"images\":[{\"uri\":\"file:///c:/x.png\",")), Aendern(s => s.Replace("\"bufferView\":0,", "\"bufferView\":99999,")), Aendern(s => s.Replace("\"children\":[1]", "\"children\":[0]")), Aendern(s => s.Replace("\"joints\":[0,", "\"joints\":[77777,")), Aendern(s => s.Replace("\"count\":9205", "\"count\":19999999")), Aendern(s => s.Replace("\"asset\":{", "\"extensionsRequired\":[\"KHR_draco_mesh_compression\"],\"asset\":{")) }) { var x = Assert.Throws<InvalidDataException>(() => new FigurDatei(b)); Assert.DoesNotContain("Exception", x.Message); }
        var tief = Encoding.UTF8.GetBytes(new string('[', 5000)); var r = new byte[20 + tief.Length + 8]; BitConverter.TryWriteBytes(r, 0x46546C67); r[4] = 2; BitConverter.TryWriteBytes(r.AsSpan(8), r.Length); BitConverter.TryWriteBytes(r.AsSpan(12), tief.Length); BitConverter.TryWriteBytes(r.AsSpan(16), 0x4E4F534A); tief.CopyTo(r, 20); Assert.Throws<InvalidDataException>(() => new GlbDatei(r));
        var m = new FigurDatei(Aendern(s => s.Replace("\"name\":\"pelvis\"", "\"name\":\"mixamorig:Hips\""))); Assert.True(m.Mixamo); Assert.Contains("Spiele bauen", Assert.Throws<InvalidOperationException>(() => m.Glb([], true)).Message);
        foreach (var t in new[] { "", "HIERARCHY", "HIERARCHY ROOT a { OFFSET 0 0 x }", BvhText().Replace("Frames: 2", "Frames: 999999"), BvhText().Replace("Frames: 2", "Frames: 30"), BvhText().Replace("0.0333333", "0"), BvhText().Replace("LeftLeg", "Quatsch"), "HIERARCHY ROOT a { " + string.Concat(Enumerable.Repeat("JOINT b { ", 900)) }) Assert.Throws<InvalidDataException>(() => Bvh.Lesen(t, "x", out _));
    }
}
