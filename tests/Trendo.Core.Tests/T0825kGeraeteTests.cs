using Trendo.Core.Entwickeln.Geraete;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825k: Geräte-Apps bleiben bedienbar, auch wenn ihre Regeln es nicht wollen.</summary>
public class T0825kGeraeteTests
{
    static AppPlan Plan(string wenn, string ziel, params AppTat[] dann) { var p = T0825bGeraeteTests.Zufall(1); p.Regeln = [new() { Id = "r1", Wenn = wenn, Ziel = ziel, Dann = [.. dann] }]; return p; }
    static AppTat D(string was, string ziel = "", string text = "") => new() { Was = was, Ziel = ziel, Text = text };

    /// <summary>Für den Vergleich mit lauf.js: Kreise, viele Adressen und teure Timer.</summary>
    public static IEnumerable<AppPlan> Plaene() => [
        Plan("aendert", "a", D("oeffnen", "", "https://a.de/"), D("oeffnen", "", "https://b.de/"), D("meldung", "", "{a}"), D("plus", "a", "1")), Plan("aendert", "t", D("meldung", "", string.Concat(Enumerable.Repeat("{t}", 50))), D("timer_start")),
        Plan("start", "", D("timer_start")) is var p && Dazu(p, "takt", "", D("plus", "a", "1")) && Dazu(p, "aendert", "a", D("plus", "a", "1")) ? p : p, Plan("start", "", D("timer_start")) is var q && Dazu(q, "takt", "", D("liste_dazu", "l", "x|1"), D("setze", "t", string.Concat(Enumerable.Repeat("{l.summe2}", 40)))) ? q : q];
    static bool Dazu(AppPlan p, string wenn, string ziel, params AppTat[] dann) { p.Regeln.Add(new() { Id = "r" + (p.Regeln.Count + 1), Wenn = wenn, Ziel = ziel, Dann = [.. dann] }); return true; }

    [Fact]
    public void Eine_Bedienung_oeffnet_hoechstens_eine_Adresse_und_zeigt_hoechstens_zehn_Meldungen()
    {
        var l = new AppLauf(Plan("aendert", "a", D("oeffnen", "", "https://a.de/"), D("oeffnen", "", "https://b.de/"), D("meldung", "", "x"), D("plus", "a", "1"))); l.Eingabe("a", "9");
        Assert.Equal(["oeffnen:https://a.de/"], l.Wirkung.Where(w => w.StartsWith("oeffnen:"))); l.Wirkung.Clear();
        l = new(Plan("aendert", "a", D("meldung", "", "{a}"), D("plus", "a", "1"))); l.Eingabe("a", "9"); Assert.Equal(10, l.Wirkung.Count); Assert.Equal("meldung:Die Regeln drehen sich im Kreis.", l.Wirkung[^1]); l.Eingabe("a", "9"); Assert.Equal(20, l.Wirkung.Count);
    }

    [Fact]
    public void Lange_Meldungen_werden_gekuerzt()
    {
        var l = new AppLauf(Plan("aendert", "t", D("meldung", "", string.Concat(Enumerable.Repeat("{t}", 50))))); l.Eingabe("t", new string('x', 400)); Assert.Equal(8 + AppPlan.MaxText, Assert.Single(l.Wirkung).Length);
    }

    [Fact]
    public void Ein_Timer_im_Kreis_hoert_auf_statt_jede_Sekunde_zu_melden()
    {
        var p = Plan("takt", "", D("plus", "a", "1")); p.Regeln.Add(new() { Id = "r2", Wenn = "aendert", Ziel = "a", Dann = [D("plus", "a", "1")] }); var l = new AppLauf(p); l.Laden("t\t0\n"); l.Takt(86_400); Assert.False(l.Timer); Assert.Equal("meldung:Die Regeln drehen sich im Kreis.", Assert.Single(l.Wirkung));
    }

    [Fact]
    public void Ein_ganzer_Tag_mit_teuren_Regeln_bleibt_kurz_und_ein_normaler_Timer_holt_alles_nach()
    {
        var teuer = Plan("takt", "", Enumerable.Range(0, 5).Select(_ => D("setze", "t", string.Concat(Enumerable.Repeat("{l.summe2}", 40)))).ToArray()); Assert.Null(teuer.Problem()); var l = new AppLauf(teuer); for (var i = l.Listen["l"].Count; i < AppPlan.MaxZeilen; i++) l.Listen["l"].Add(new() { F = ["x", "1,25"] }); l.Laden("t\t0\n");
        var lauf = Task.Run(() => l.Takt(86_400)); Assert.True(lauf.Wait(TimeSpan.FromSeconds(20)), "Die App hängt."); Assert.False(l.Timer);
        var n = new AppLauf(Plan("takt", "", D("plus", "a", "1"), D("setze", "t", "{a.zeit} {b}"))); n.Eingabe("a", "0"); n.Laden("t\t0\n"); n.Takt(86_400); Assert.Equal("86400", n.Werte["a"]); Assert.True(n.Timer);
    }

    [Fact]
    public void Ausgaben_sagen_wenn_der_Betrag_keine_Zahl_ist()
    {
        foreach (var b in new[] { "1.000", "abc", "" }) { var l = new AppLauf(AppVorlagen.Neu("ausgaben", "k")); l.Eingabe("wofuer", "Brot"); l.Eingabe("betrag", b); l.Tippen("t5"); Assert.StartsWith("meldung:", Assert.Single(l.Wirkung)); Assert.Equal("Brot", l.Werte["wofuer"]); }
    }

    [Fact]
    public void Anleitung_warnt_vor_dem_Datenverlust_beim_Wechsel_der_Test_APK()
    {
        var t = string.Concat(AppExport.Kotlin(AppVorlagen.Neu("einkauf", "k")).Where(x => x.Key.Contains("LIESMICH")).Select(x => System.Text.Encoding.UTF8.GetString(x.Value))); Assert.Contains("Testschlüssel", t); Assert.Contains("gespeicherten Daten verloren", t);
    }

    [Fact]
    public void Nur_ein_fertig_geladenes_Gradle_zaehlt()
    {
        using var temp = TempDir.Create("trendo-ui-"); var o = Path.Combine(temp.Path, "wrapper", "dists", $"gradle-{AppExport.Gradle}-bin", "abc"); Assert.False(AppExport.GradleDa(temp.Path)); Directory.CreateDirectory(o); var zip = Path.Combine(o, $"gradle-{AppExport.Gradle}-bin.zip"); File.WriteAllText(zip + ".part", ""); Assert.False(AppExport.GradleDa(temp.Path)); File.WriteAllText(zip + ".ok", ""); Assert.True(AppExport.GradleDa(temp.Path));
    }
}
