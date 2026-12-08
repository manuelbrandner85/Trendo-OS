using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.DreiD;
using Xunit;

namespace Trendo.Core.Tests;

public partial class T0824kTests
{
    /// <summary>BVH mit A-Pose (Arme 45° nach unten) oder T-Pose, Y oder Z oben. Im zweiten Bild heben sich die Arme der A-Pose in die Waagrechte.</summary>
    internal static string BvhText(bool aPose = false, bool zOben = false, string vor = "")
    {
        string V(float x, float y, float z) => zOben ? FormattableString.Invariant($"{x} {-z} {y}") : FormattableString.Invariant($"{x} {y} {z}"); var sb = new StringBuilder("HIERARCHY\n"); var arme = new List<int>(); var gel = 0; var c = aPose ? MathF.Sqrt(.5f) : 1; var t = aPose ? -MathF.Sqrt(.5f) : 0;
        void J(string n, float x, float y, float z, params Action[] kinder) { if (n.EndsWith("Arm", StringComparison.Ordinal) && !n.Contains("Fore")) arme.Add(gel); gel++; sb.Append($"{(gel == 1 ? "ROOT" : "JOINT")} {vor}{n}\n{{\nOFFSET {V(x, y, z)}\nCHANNELS {(gel == 1 ? "6 Xposition Yposition Zposition" : "3")} Xrotation Yrotation Zrotation\n"); foreach (var k in kinder) k(); if (kinder.Length == 0) sb.Append($"End Site\n{{\nOFFSET {V(0, 0, 5)}\n}}\n"); sb.Append("}\n"); }
        Action Arm(string s, int x) => () => J(s + "Shoulder", 3 * x, 15, 0, () => J(s + "Arm", 14 * x, 0, 0, () => J(s + "ForeArm", 28 * x * c, 28 * t, 0, () => J(s + "Hand", 25 * x * c, 25 * t, 0)))); Action Bein(string s, int x) => () => J(s + "UpLeg", 9 * x, -5, 0, () => J(s + "Leg", 0, -42, 0, () => J(s + "Foot", 0, -40, 0, () => J(s + "ToeBase", 0, -6, 13))));
        J("Hips", 0, 0, 0, () => J("Spine", 0, 10, 0, () => J("Chest", 0, 20, 0, () => J("Neck", 0, 20, 0, () => J("Head", 0, 10, 0)), Arm("Left", 1), Arm("Right", -1))), Bein("Left", 1), Bein("Right", -1));
        sb.Append("MOTION\nFrames: 4\nFrame Time: 0.0333333\n"); for (var i = 0; i < 4; i++) { sb.Append(V(0, 95, 0)); for (var g = 0; g < gel; g++) { var w = i < 2 || !aPose || !arme.Contains(g) ? 0 : arme.IndexOf(g) == 0 ? 45 : -45; sb.Append(zOben ? $" 0 {-w} 0" : $" 0 0 {w}"); } sb.Append('\n'); } return sb.ToString();
    }
    static FigurProjekt MitDatei(string datei, string herkunft = "") { var j = FigurPlan.Json(FigurPlan.Vorlage("gang")); j["bewegungen"]!.AsArray().Add(new JsonObject { ["id"] = "b9", ["name"] = "Fremd", ["art"] = "datei", ["datei"] = datei, ["herkunft"] = herkunft }); return FigurPlan.Lesen(j); }
    static string? Sperre(FigurProjekt p, byte[] datei) { var f = new FigurDatei(FigurPlan.Beispiel); var l = FigurPlan.Alle(FigurPlan.Lesen(FigurPlan.Json(p)), f.S, _ => datei); var t = new Func<byte[]>[] { () => f.Glb(l, false), () => f.Paket("unreal", "x", l, false, ""), () => f.Paket("godot", "x", l, true, "") }.Select(x => { try { x(); return null; } catch (InvalidOperationException e) { return e.Message; } }).Distinct().ToArray(); return Assert.Single(t); }

    // ---------------- 1: Mixamo-Bewegungen ----------------

    [Fact(DisplayName = "T-0824k 1: Mixamo-Bewegung aus GLB und BVH auf der Beispielfigur ist als GLB, für Unreal und für Godot gesperrt, auch im Ablauf und nach Speichern und Laden")]
    public void Mixamo_gesperrt()
    {
        var f = new FigurDatei(FigurPlan.Beispiel); var g = Bewegungen.Rechnen("gehen", f.S, 1.3f); var glb = f.Glb([new() { Name = "mixamo.com", Bilder = g.Bilder, Weg = g.Weg }], false); var bvh = Encoding.UTF8.GetBytes(BvhText(vor: "mixamorig:"));
        foreach (var (n, b) in new[] { ("x.glb", glb), ("x.bvh", bvh) }) foreach (var h in new[] { "", "eigen" }) Assert.Contains("Mixamo", Sperre(MitDatei(n, h), b));
        var p = MitDatei("x.glb"); p.Ablauf.Add(new() { Bewegung = "b9" }); var l = FigurPlan.Alle(p, f.S, _ => glb); Assert.Throws<InvalidOperationException>(() => f.Glb([l[^1]], false)); // nur der überblendete Ablauf
    }

    [Fact(DisplayName = "T-0824k 1: Ohne Angabe bleibt eine eingelesene Bewegung gesperrt, „eigen“ und „andere“ geben sie frei, „mixamo“ sperrt auch die umgewandelte Kopie")]
    public void Herkunft_entscheidet()
    {
        var b = Encoding.UTF8.GetBytes(BvhText()); Assert.Contains("woher", Sperre(MitDatei("x.bvh"), b)); Assert.Contains("woher", Sperre(MitDatei("x.bvh", "offen"), b)); Assert.Null(Sperre(MitDatei("x.bvh", "eigen"), b)); Assert.Null(Sperre(MitDatei("x.bvh", "andere"), b)); Assert.Contains("Mixamo", Sperre(MitDatei("x.bvh", "mixamo"), b));
        var s = new FigurDatei(FigurPlan.Beispiel).S; var j = FigurPlan.Json(FigurPlan.Vorlage("gang")); var um = new FpBewegung { Id = "b8", Name = "Kopie", Art = "schluessel", Bilder = FigurPlan.InSchluessel(Bewegungen.Rechnen("gehen", s, 1.3f), s) }; var q = FigurPlan.Vorlage("gang"); q.Bewegungen.Add(um); j = FigurPlan.Json(q); Assert.Null(Sperre(FigurPlan.Lesen(j), b)); j["bewegungen"]![2]!["herkunft"] = "mixamo"; Assert.Contains("Mixamo", Sperre(FigurPlan.Lesen(j), b));
        j["bewegungen"]![2]!["herkunft"] = "quatsch"; Assert.Throws<InvalidDataException>(() => FigurPlan.Lesen(j));
    }

    // ---------------- 17: Laufen ----------------

    [Theory(DisplayName = "T-0824k 17: schnelle Bewegungen mit 60 Bildern je Sekunde; Gelenke, Rutschen und Eintauchen stimmen auch zwischen den Bildern")]
    [InlineData("laufen", 2.2)] [InlineData("laufen", 3)] [InlineData("laufen", 4)] [InlineData("laufen", 4.5)] [InlineData("laufen", 5)] [InlineData("springen", .3)] [InlineData("springen", .6)] [InlineData("gehen", 1.3)] [InlineData("gehen", 1.9)]
    public void Zwischen_den_Bildern(string art, double wert)
    {
        var s = new FigurDatei(FigurPlan.Beispiel).S; var a = FigurPlan.Rechnen(new() { Id = "b1", Name = "x", Art = art, Wert = wert }, s, _ => []); Assert.Equal(art == "gehen" ? 30 : 60, a.Rate);
        // eigene Messung mit 480 Bildern je Sekunde, unabhängig von der Messung im Studio
        var n = (int)(a.Dauer * 480); Vector3[]? vor = null; var weg = new Vector2[12]; float rutsch = 0, tief = 0, ueber = 0; for (var i = 0; i <= n; i++)
        {
            var p = a.Bei(i / 480f, out var w); var st = s.Stellen(p, w); var so = s.Sohle(st, false).Concat(s.Sohle(st, true)).ToArray(); tief = MathF.Min(tief, so.Min(x => x.Y)); for (var k = 0; k < 12; k++) { weg[k] = vor is null || so[k].Y > .001f || vor[k].Y > .001f ? default : weg[k] + new Vector2(so[k].X - vor[k].X, so[k].Z - vor[k].Z); rutsch = MathF.Max(rutsch, weg[k].Length()); } vor = so;
            for (var r = 1; r < FigurKern.Rollen; r++) ueber = MathF.Max(ueber, FigurKern.Ueber((Rolle)r, FigurKern.InGrad((Rolle)r, p.Q[r])));
        }
        Assert.True(rutsch < .01f && tief > -.003f && ueber <= 2, $"Rutschen {rutsch * 1000:0.0} mm, Eintauchen {-tief * 1000:0.0} mm, über der Grenze {ueber:0.0}°");
    }

    // ---------------- Offen geblieben: A-Pose und Z oben ----------------

    [Theory(DisplayName = "T-0824k: Skelett mit A-Pose, Y oder Z oben, überträgt die Armhaltung richtig")]
    [InlineData(false)] [InlineData(true)]
    public void APose(bool zOben)
    {
        var s = new FigurDatei(FigurPlan.Beispiel).S; var (a, q) = FigurPlan.Einlesen(Encoding.UTF8.GetBytes(BvhText(true, zOben)), "x.bvh", 0); var b = FigurPlan.Anpassen(a, q, s); foreach (var (bild, grad) in new[] { (0, -45f), (3, 0f) }) foreach (var o in new[] { 0, 8 })
        {
            var t = s.Stellen(b.Bilder[bild]); var v = Vector3.Normalize(t.Ort(Rolle.HandL + o) - t.Ort(Rolle.OberarmL + o)); Assert.Equal(grad, MathF.Asin(v.Y) * 180 / MathF.PI, 4f); Assert.True(v.X * (o == 0 ? 1 : -1) > .6f, v.ToString()); Assert.InRange(MathF.Abs(v.Z), 0, .08f); Assert.True(t.Ort(Rolle.Kopf).Y > 1.4f); Assert.InRange(s.Sohle(t, o == 8).Min(x => x.Y), -.02f, .03f);
        }
    }
}
