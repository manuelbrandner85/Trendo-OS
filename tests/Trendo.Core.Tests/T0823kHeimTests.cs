using System.Text;
using Trendo.Core.Business;
using Trendo.Core.Haus;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0823k: Befunde der Gegenprüfungen zur Heimautomation (R-W8, R-W9, R-K5, R-K6, S-W1, S-W2, S-K1, S-K2, S-K14).</summary>
public class T0823k_Heim
{
    static (HsBuch B, int Neu, List<string> Hinweise) Lies(string yaml) { var b = new HsBuch(); var (n, h) = HeimYaml.Lesen(b, yaml); return (b, n, h); }
    static string Ablauf(string ausloeser, string aktion = "{action: light.turn_on, target: {entity_id: light.x}}") => $"- alias: A\n  triggers: [{ausloeser}]\n  actions: [{aktion}]\n";
    const string Um8 = "{trigger: time, at: \"08:00:00\"}";

    [Theory(DisplayName = "T-0823k R-W8: data, target oder metadata als Vorlage, einfacher Wert oder Liste → Ablauf mit Grund nicht übernommen; leeres data bleibt erlaubt")]
    [InlineData("{action: light.turn_on, target: {entity_id: light.x}, data: \"{{ helligkeit }}\"}", "Vorlage")] [InlineData("{action: light.turn_on, entity_id: light.x, target: \"{{ ziel }}\"}", "Vorlage")]
    [InlineData("{action: light.turn_on, target: {entity_id: light.x}, data: 40}", "data")] [InlineData("{action: light.turn_on, target: {entity_id: light.x}, data: [a]}", "data")] [InlineData("{action: light.turn_on, target: {entity_id: light.x}, metadata: abc}", "metadata")]
    [InlineData("{action: light.turn_on, target: {entity_id: light.x}, data: {}}", "")] [InlineData("{action: light.turn_on, target: {entity_id: light.x}, data: null}", "")]
    public void Data_vorlage(string aktion, string grund)
    {
        var (_, n, h) = Lies(Ablauf(Um8, aktion)); if (grund.Length == 0) { Assert.Equal(1, n); return; }
        Assert.Equal(0, n); Assert.Contains("nicht übernommen", Assert.Single(h)); Assert.Contains(grund, h[0]);
    }

    [Theory(DisplayName = "T-0823k R-W9: „Gerät wechselt“ schreibt to: null; leeres to bleibt, fehlendes to bleibt fehlend; Probelauf löst beim Wechsel aus")]
    [InlineData("to: null", true)] [InlineData("to: ", true)] [InlineData("to: ~", true)] [InlineData("id: a", false)]
    public void To_null(string to, bool soll)
    {
        var (b, n, _) = Lies(Ablauf($"{{trigger: state, entity_id: light.y, {to}}}")); Assert.Equal((1, ""), (n, b.Ablaeufe[0].Wenn[0].Wert)); var y = HeimYaml.Schreiben(b); Assert.Equal(soll, y.Contains("to: null")); Assert.Equal(soll, y.Contains("to:"));
        var (c, _, _) = Lies(y); Assert.Equal(y.Split('\n').Skip(1), HeimYaml.Schreiben(c).Split('\n').Skip(1));
        c.Ereignisse.Add(new() { Zeit = "10:00", Entity = "light.y", Zustand = "on" }); Assert.Contains(HeimProbelauf.Laufen(c).Schritte, s => s is { Art: "start", Sekunde: 36000 });
    }

    [Fact(DisplayName = "T-0823k R-W9: im Studio angelegtes „jeder Wechsel“ ergibt to: null; to: \"\" in Anführungszeichen wird gemeldet")]
    public void To_null_neu()
    {
        var b = new HsBuch(); Heimautomation.NeuesGeraet(b, "light", "L", ""); b.Ablaeufe.Add(new() { Id = "a", Name = "A", Wenn = [new() { Art = "zustand", Entity = "light.l" }], Dann = [new() { Art = "melden", Text = "x" }] });
        Assert.Contains("entity_id: light.l\n      to: null\n", HeimYaml.Schreiben(b)); Assert.Equal(0, Lies(Ablauf("{trigger: state, entity_id: light.y, to: \"\"}")).Neu);
    }

    [Fact(DisplayName = "T-0823k S-W1: 10.000-mal „[“ und 10.000-fach verschachtelte Punkte geben eine Meldung statt Absturz")]
    public void Tiefe()
    {
        foreach (var t in new[] { new string('[', 10_000), string.Concat(Enumerable.Repeat("{a: ", 10_000)), string.Concat(Enumerable.Repeat("- ", 10_000)) }) Assert.Contains("verschachtelt", Assert.Throws<InvalidDataException>(() => Lies(t)).Message);
    }

    [Fact(DisplayName = "T-0823k S-W2: Verweise, die sich vervielfachen, werden in unter 100 MB abgelehnt; ein üblicher Verweis geht weiter")]
    public void Verweise()
    {
        var sb = new StringBuilder("- alias: A\n  triggers: [{trigger: state, entity_id: &l [" + string.Join(", ", Enumerable.Range(0, 20_000).Select(i => "light.a" + i)) + "], to: \"on\"}]\n  actions: [{delay: 1}]\n");
        for (var i = 0; i < 900; i++) sb.Append($"- alias: B{i}\n  triggers: [{{trigger: state, entity_id: *l, to: \"on\"}}]\n  actions: [{{delay: 1}}]\n");
        var vor = GC.GetAllocatedBytesForCurrentThread(); Assert.Contains("Verweise", Assert.Throws<InvalidDataException>(() => Lies(sb.ToString())).Message); Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - vor, 0, 100_000_000);
        var (b, n, _) = Lies("- alias: A\n  triggers: [" + Um8 + "]\n  actions: [{action: light.turn_on, target: &z {entity_id: light.x}}, {delay: 5}, {action: light.turn_off, target: *z}]\n"); Assert.Equal((1, 3), (n, b.Ablaeufe[0].Dann.Count)); Assert.Equal("light.x", b.Ablaeufe[0].Dann[2].Entity);
        Assert.Throws<InvalidDataException>(() => Lies("- &a [*a]"));
    }

    static HsBuch Probe(string von, string bis, string ausloeser = "10:00", double warten = 0)
    {
        var b = new HsBuch(); Heimautomation.NeuesGeraet(b, "light", "L", ""); var a = new HsAblauf { Id = "a", Name = "Nachtlicht", Wenn = [new() { Art = "zeit", Zeit = ausloeser }], Dann = [new() { Art = "schalten", Entity = "light.l", Wert = "ein" }] };
        if (von.Length + bis.Length > 0) a.Und.Add(new() { Art = "uhrzeit", Zeit = von, Bis = bis }); if (warten > 0) a.Dann.AddRange([new() { Art = "warten", Minuten = warten }, new() { Art = "schalten", Entity = "light.l", Wert = "aus" }]);
        b.Ablaeufe.Add(a); return b;
    }

    [Theory(DisplayName = "T-0823k R-K5: Uhrzeit-Bedingung wie in Home Assistant (condition.time): gleiche Zeiten gelten rund um die Uhr, auch „bis 00:00“")]
    [InlineData("08:00", "08:00", true)] [InlineData("", "00:00", true)] [InlineData("09:00", "10:00", false)] [InlineData("10:00", "11:00", true)] [InlineData("22:00", "09:00", false)] [InlineData("22:00", "10:01", true)] [InlineData("10:01", "", false)]
    public void Gleiche_zeiten(string von, string bis, bool laeuft) => Assert.Equal(laeuft, HeimProbelauf.Laufen(Probe(von, bis)).Schritte.Any(s => s.Art == "start"));

    [Fact(DisplayName = "T-0823k R-K6: Einschalten um 23:50 mit 20 Minuten Warten → Probelauf nennt das offene Ausschalten um 00:10; ohne Offenes steht nichts da")]
    public void Nach_mitternacht()
    {
        var s = HeimProbelauf.Laufen(Probe("", "", "23:50", 20)).Schritte[^1]; Assert.Contains("nach 24 Uhr", s.Text); Assert.Contains("L ausschalten", s.Text); Assert.Contains("00:10", s.Text); Assert.DoesNotContain(HeimProbelauf.Laufen(Probe("", "", "23:30", 20)).Schritte, x => x.Text.Contains("24 Uhr"));
        var b = Probe("", ""); b.Ablaeufe[0].Wenn = [new() { Art = "zustand", Entity = "light.l", Wert = "on", Minuten = 30 }]; b.Ereignisse = [new() { Zeit = "23:45", Entity = "light.l", Zustand = "on" }]; Assert.Contains("00:15", HeimProbelauf.Laufen(b).Schritte[^1].Text);
        b.Ereignisse.Add(new() { Zeit = "23:50", Entity = "light.l", Zustand = "off" }); Assert.DoesNotContain(HeimProbelauf.Laufen(b).Schritte, x => x.Text.Contains("24 Uhr"));
    }

    [Theory(DisplayName = "T-0823k S-K1: Zahlen-Schreibweisen öffentlicher Adressen gelten nicht als eigenes Netz")]
    [InlineData("mqtt://134744072", false)] [InlineData("mqtt://0x08080808", false)] [InlineData("134744072", false)] [InlineData("mqtt://0X8080808", false)] [InlineData("mqtt://nas2", true)] [InlineData("mqtt://192.168.1.4", true)]
    public void Zahlenadresse(string adresse, bool ok) { var b = new HsBuch { Verbindung = "mqtt", Adresse = adresse }; if (ok) Assert.NotNull(Heimautomation.Ziel(b)); else Assert.Contains("eigenen Netz", Assert.Throws<ArgumentException>(() => Heimautomation.Ziel(b)).Message); }

    [Fact(DisplayName = "T-0823k S-K2: fremder Text bei Wochentag, Modus oder Kennung kommt weder aus der Datei noch ins YAML")]
    public void Felder_geprueft()
    {
        const string boese = "mon]\n  initial_state: true\n#"; var b = Probe("08:00", "09:00"); b.Ablaeufe[0].Und[0].Tage = [boese]; Assert.Throws<InvalidOperationException>(() => HeimYaml.Schreiben(b)); Assert.Throws<BizDatenException>(() => Heimautomation.Lesen(Heimautomation.Json(b)));
        b = Probe("", ""); b.Ablaeufe[0].Modus = boese; Assert.Throws<InvalidOperationException>(() => HeimYaml.Schreiben(b));
        b = Probe("", ""); b.Geraete[0].Entity = b.Ablaeufe[0].Dann[0].Entity = "light.l\n  x: y"; Assert.Throws<InvalidOperationException>(() => HeimYaml.Schreiben(b));
        b = Probe("", ""); b.Ablaeufe[0].Wenn[0] = new() { Art = "sonne", Wert = boese }; Assert.Throws<InvalidOperationException>(() => HeimYaml.Schreiben(b));
    }

    [Fact(DisplayName = "T-0823k S-K14: 1.001 Abläufe – 1.000 gelesen und die Grenze gemeldet")]
    public void Viele_ablaeufe()
    {
        var (_, n, h) = Lies(string.Concat(Enumerable.Range(0, 1001).Select(i => $"- {{id: a{i}, alias: A{i}, triggers: [{Um8}], actions: [{{action: light.turn_on, target: {{entity_id: light.x}}}}]}}\n"))); Assert.Equal(1000, n); Assert.Contains("1.001", Assert.Single(h));
    }
}
