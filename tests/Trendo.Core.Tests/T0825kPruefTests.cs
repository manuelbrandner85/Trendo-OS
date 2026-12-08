using System.Diagnostics;
using Trendo.Core.Entwickeln.Browser;
using Trendo.Core.Sys.Sichern;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825k: Prüfungen enden immer, beschädigte Stände sind nie Grundlage, weite Seitenmuster fallen auf.</summary>
public sealed class T0825kPruefTests : IDisposable
{
    readonly string _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0825k-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void Codepruefung_endet_auch_bei_boesartigem_Code()
    {
        foreach (var (js, css) in new[] { (new string('{', 40_000), ""), (string.Concat(Enumerable.Repeat("createElement(", 2_800)), ""), ("", string.Concat(Enumerable.Repeat("url ", 10_000))) })
        { var p = new ErwPlan { Js = js, Css = css }; var t = Stopwatch.StartNew(); ErwPruefung.Code(p); Assert.True(t.Elapsed < TimeSpan.FromSeconds(10), t.Elapsed.ToString()); }
        var f = ErwPruefung.Code(new ErwPlan { Js = "let a;\nfetch('x')" }); Assert.Contains(f, x => !x.Rot && x.Zeile == 2);
    }

    [Theory, InlineData("*.com", 2), InlineData("*.co.uk", 2), InlineData("*.github.io", 2), InlineData("*.beispiel.de", 1), InlineData("*.orf.at", 1), InlineData("beispiel.co.uk", 1), InlineData("*.beispiel.co.uk", 1)]
    public void Ganze_Endungen_sind_rot(string seite, int ampel) => Assert.Equal(ampel, ErwPruefung.Erklaer(seite).Ampel);

    [Theory, InlineData("\"dateien\":[null]"), InlineData("\"quellen\":null,\"dateien\":[]"), InlineData("\"quellen\":[null],\"dateien\":[{\"q\":1}]"), InlineData("\"quellen\":[{\"nr\":1}],\"dateien\":[]"), InlineData("\"quellen\":[],\"dateien\":[{\"q\":7,\"pfad\":\"a.txt\",\"sha256\":\"" + Sha + "\"}]")]
    public void Beschaedigte_Inhaltsliste_ergibt_eine_volle_Sicherung(string inhalt)
    {
        var q = Directory.CreateDirectory(Path.Combine(_root, "Quelle")).FullName; var z = Directory.CreateDirectory(Path.Combine(_root, "Ziel")).FullName; File.WriteAllText(Path.Combine(q, "a.txt"), "abc"); var a = new SicherAuftrag { Id = "s1", Name = "Test", Quellen = [q], Ziel = z, NurGeaendert = true, Format = SicherFormat.Ordner }; var t = new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
        var eins = Sicherung.Sichern(Principal.LocalOwner, a, null, t, null, null, default, 1000, false); var m = Path.Combine(eins.Stand.Pfad, "manifest.json"); File.SetAttributes(m, FileAttributes.Normal); File.WriteAllText(m, $"{{\"format\":\"{Sicherung.ManifestFormat}\",\"version\":1,{inhalt}}}");
        var zwei = Sicherung.Sichern(Principal.LocalOwner, a, null, t.AddMinutes(1), null, null, default, 1000, false); Assert.Equal((3L, 1), (zwei.NeuBytes, zwei.Dateien)); Assert.True(Sicherung.Pruefen(zwei.Stand, null).Gut);
    }
    const string Sha = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
}
