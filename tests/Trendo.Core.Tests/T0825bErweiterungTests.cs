using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Entwickeln.Browser;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825b „Browser-Erweiterungen“: Plan, Manifest je Browser, wenige Rechte, Maskierung, Codeprüfung, Testseite.</summary>
public class T0825bErweiterungTests
{
    static ErwPlan V(string id) => ErwVorlagen.Neu(id, "k");
    static string T(SortedDictionary<string, byte[]> d, string n) => Encoding.UTF8.GetString(d[n]);
    static string[] R(JsonObject m) => m["permissions"] is JsonArray a ? [.. a.Select(x => x!.GetValue<string>())] : [];

    [Fact]
    public void Vorlagen_sind_gueltig_und_jede_genannte_Datei_ist_da()
    {
        foreach (var v in ErwVorlagen.Alle) foreach (var b in ErwExport.Browser)
        {
            var p = V(v.Id); Assert.Null(p.Problem()); Assert.Empty(ErwPruefung.Code(p)); Assert.Equal(p.Json().ToJsonString(), ErwPlan.Aus(p.Json()).Json().ToJsonString()); var d = ErwExport.Dateien(p, b.Id); var m = JsonNode.Parse(T(d, "manifest.json"))!.AsObject(); Assert.Equal(3, m["manifest_version"]!.GetValue<int>());
            void Da(JsonNode? n) { if (n is JsonObject o) foreach (var x in o) Da(x.Value); else if (n is JsonArray a) foreach (var x in a) Da(x); else if (n is JsonValue w && w.TryGetValue<string>(out var s) && System.Text.RegularExpressions.Regex.IsMatch(s, @"^[a-z/0-9-]+\.(js|css|html|png)\z")) Assert.True(d.ContainsKey(s), $"{v.Id}/{b.Id}: {s} fehlt"); }
            Da(m); foreach (var h in d.Keys.Where(k => k.EndsWith(".html"))) { var t = T(d, h); Assert.DoesNotContain("NAME", t); Assert.DoesNotMatch("<script>|onclick|style=", t); foreach (System.Text.RegularExpressions.Match x in System.Text.RegularExpressions.Regex.Matches(t, "(?:src|href)=\"([^\"]+)\"")) Assert.True(d.ContainsKey(x.Groups[1].Value), x.Value); }
            foreach (var n in new[] { 16, 32, 48, 128 }) { var png = d[$"symbole/symbol-{n}.png"]; Assert.Equal(n, png[19] | png[18] << 8); } Assert.DoesNotContain("_AKZENT", d.ContainsKey("fenster.css") ? T(d, "fenster.css") : "");
        }
    }

    [Fact]
    public void Rechte_bleiben_so_klein_wie_moeglich()
    {
        Assert.Equal(["storage"], R(ErwExport.Manifest(V("woerter"), "chrome"))); Assert.Equal(["activeTab", "storage", "scripting", "contextMenus"], R(ErwExport.Manifest(V("ruhe"), "edge"))); Assert.Equal(["activeTab", "storage", "contextMenus", "sidePanel"], R(ErwExport.Manifest(V("notizen"), "chrome"))); Assert.Equal(["activeTab", "storage", "contextMenus"], R(ErwExport.Manifest(V("notizen"), "firefox")));
        Assert.All(ErwVorlagen.Alle, v => Assert.False(ErwExport.Manifest(V(v.Id), "chrome").ContainsKey("host_permissions"))); var m = ErwExport.Manifest(V("woerter"), "chrome"); Assert.Equal("*://example.com/*", Assert.Single(m["content_scripts"]![0]!["matches"]!.AsArray())!.GetValue<string>()); Assert.False(ErwExport.Manifest(V("ruhe"), "chrome").ContainsKey("content_scripts"));
        Assert.Contains("127.0.0.1", ErwExport.Manifest(V("ruhe"), "chrome", true).ToJsonString()); foreach (var v in ErwVorlagen.Alle) foreach (var b in ErwExport.Browser) Assert.DoesNotContain("127.0.0.1", T(ErwExport.Dateien(V(v.Id), b.Id), "manifest.json"));
        var alle = V("woerter"); alle.Wo = "alle"; Assert.Equal((ErwPruefung.Alle, 2), (ErwPruefung.Rechte(alle)[0].Id, ErwPruefung.Rechte(alle)[0].Ampel)); Assert.Contains("Bank", ErwPruefung.Rechte(alle)[0].Darf); Assert.Equal(1, ErwPruefung.Rechte(V("woerter"))[0].Ampel); Assert.All(ErwPruefung.Rechte(V("ruhe")), r => Assert.Equal(0, r.Ampel)); Assert.All(ErwPruefung.Rechte(V("notizen")), r => Assert.NotEqual("", r.Warum));
    }

    [Fact]
    public void Manifest_je_Browser()
    {
        var c = ErwExport.Manifest(V("notizen"), "chrome"); var f = ErwExport.Manifest(V("notizen"), "firefox"); Assert.Equal("hintergrund.js", c["background"]!["service_worker"]!.GetValue<string>()); Assert.Null(f["background"]!["service_worker"]); Assert.Equal("leiste.html", c["side_panel"]!["default_path"]!.GetValue<string>()); Assert.Equal("leiste.html", f["sidebar_action"]!["default_panel"]!.GetValue<string>()); Assert.False(f.ContainsKey("side_panel")); Assert.False(c.ContainsKey("sidebar_action"));
        Assert.Equal("none", f["browser_specific_settings"]!["gecko"]!["data_collection_permissions"]!["required"]![0]!.GetValue<string>()); Assert.False(c.ContainsKey("browser_specific_settings")); var k = ErwExport.Manifest(V("woerter"), "chrome")["commands"]!["umschalten"]!; Assert.Equal("Alt+Shift+W", k["suggested_key"]!["default"]!.GetValue<string>()); var n = V("notizen"); n.Kuerzel = "Alt+Shift+N"; Assert.NotNull(ErwExport.Manifest(n, "chrome")["commands"]!["_execute_action"]);
    }

    [Fact]
    public void Eingaben_sind_maskiert()
    {
        var p = V("notizen"); p.Name = "</title><script>\"' ${x} ART 😀"; p.Beschreibung = "\"böse\" \\ </script>"; p.Teile.Add(new() { Id = "b1", Suche = "</script>${a}`\"'\\ ä😀", Ersatz = "$& $1 <b>" }); Assert.Null(p.Problem()); var d = ErwExport.Dateien(p, "chrome");
        foreach (var h in new[] { "popup.html", "leiste.html", "optionen.html" }) { Assert.Contains("&lt;/title&gt;&lt;script&gt;", T(d, h)); Assert.Contains("ART 😀", T(d, h)); Assert.DoesNotContain("<script>", T(d, h)); } Assert.DoesNotContain("<", T(d, "plan.js")); var m = JsonNode.Parse(T(d, "manifest.json"))!; Assert.Equal((p.Name, p.Beschreibung), (m["name"]!.GetValue<string>(), m["description"]!.GetValue<string>()));
        var j = T(d, "plan.js"); Assert.Equal(p.Teile[0].Suche, JsonNode.Parse(j["globalThis.PLAN = ".Length..^2])!["teile"]![0]!["suche"]!.GetValue<string>()); Assert.Contains("\\</title\\>", ErwExport.Checkliste(p));
    }

    [Theory]
    [InlineData("a{} body{background:red")]
    [InlineData("*")]
    [InlineData(".a, Body")]
    [InlineData(".a;b")]
    [InlineData("a/*")]
    [InlineData("")]
    [InlineData(".a,")]
    public void Auswahl_bricht_nicht_aus(string s) { var p = V("ruhe"); p.Teile[0].Suche = s; Assert.Contains("Auswahl", p.Problem()); Assert.Throws<InvalidOperationException>(() => ErwExport.Dateien(p, "chrome")); }

    [Fact]
    public void Kaputte_Plaene_werden_abgelehnt()
    {
        void N(Action<ErwPlan> a) { var p = V("woerter"); a(p); Assert.NotNull(p.Problem()); } N(p => p.Name = ""); N(p => p.Name = new('x', 46)); N(p => p.Name = "a\nb"); N(p => p.Version = "1.0-beta"); N(p => p.Version = "01"); N(p => p.Version = "0.0"); N(p => p.Seiten = ["*"]); N(p => p.Seiten = ["beispiel.de/*\",\"<all_urls>"]); N(p => p.Seiten = ["*.de*"]); N(p => p.Kuerzel = "F5"); N(p => p.Gecko = "x"); N(p => p.Wo = "x"); N(p => p.Symbol = "x"); N(p => p.Farbe = "rot"); N(p => p.Teile[0].Suche = " "); N(p => p.Teile[1].Id = "b1"); N(p => p.Teile[0].Art = "spion"); N(p => p.Js = "\0"); N(p => p.Css = new('x', ErwPlan.MaxCode + 1));
        Assert.Throws<BizDatenException>(() => ErwPlan.Aus(JsonNode.Parse("{\"teile\":[null]}")!.AsObject())); Assert.Throws<BizDatenException>(() => ErwPlan.Aus(JsonNode.Parse("{\"js\":null}")!.AsObject())); Assert.Equal("www.beispiel.de", ErwPlan.SeiteAus(" https://www.Beispiel.de:443/a?b#c ")); Assert.True(ErwPlan.SeiteGut("*.beispiel.co.uk"));
    }

    [Theory]
    [InlineData("eval('1')", true)]
    [InlineData("new Function('a')()", true)]
    [InlineData("setTimeout('a()', 1)", true)]
    [InlineData("document.querySelector('input[type=password]')", true)]
    [InlineData("const c = document . cookie", true)]
    [InlineData("addEventListener('keydown', x)", true)]
    [InlineData("document.createElement('script')", true)]
    [InlineData("chrome.history.search({})", true)]
    [InlineData("feld.addEventListener(\"input\", x)", true)]
    [InlineData("fetch('/a')", false)]
    [InlineData("new Image().src = u", false)]
    [InlineData("const w = feld.value", false)]
    [InlineData("a.innerHTML = b", false)]
    [InlineData("window['ev' + 'al']('x')", false)]
    [InlineData("document['coo' + 'kie']", false)]
    [InlineData("a = '\\x65'", false)]
    public void Code_wird_grob_geprueft(string js, bool rot)
    {
        var p = V("leer"); p.Js = "const a = 1;\n" + js; var f = ErwPruefung.Code(p); Assert.Contains(f, x => x.Rot == rot && x.Zeile == 2); if (rot) Assert.Contains("Zeile 2", Assert.Throws<InvalidOperationException>(() => ErwExport.Dateien(p, "firefox")).Message); else { Assert.DoesNotContain(f, x => x.Rot); ErwExport.Dateien(p, "firefox"); }
        p.Js = ""; p.Css = "a{background:url(https://x)}"; Assert.True(Assert.Single(ErwPruefung.Code(p)).Rot);
    }

    [Fact]
    public void Testseite_rechnet_wie_beschrieben()
    {
        var p = V("woerter"); var l = ErwTest.Bau(p, true); Assert.Equal("Unser Rundbrief kommt jeden Freitag. Im Rundbrief stehen neue Rezepte.", l[1].Text); Assert.Equal("Newsletter", l[^1].Text); Assert.Equal((8, 5), Assert.Single(l[3].Stellen)); Assert.Equal("Newsletter", ErwTest.Bau(p, false)[1].Text[6..16]);
        p.Test = "newsletter Newsletterin"; Assert.Equal("newsletter Newsletterin", ErwTest.Bau(p, true)[0].Text); p.Teile[0].Gross = false; Assert.Equal("Rundbrief Newsletterin", ErwTest.Bau(p, true)[0].Text); p.Teile[0].Ganz = false; p.Teile[0].Ersatz = "$0"; Assert.Equal("$0 $0in", ErwTest.Bau(p, true)[0].Text);
        var r = ErwTest.Bau(V("ruhe"), true); Assert.Equal(2, r.Count(a => a.Weg)); Assert.True(ErwTest.Ganz(V("ruhe"))); var s = V("ruhe"); s.Teile[0].Suche = "div > .a"; Assert.False(ErwTest.Ganz(s)); s.Test = "# <b>&\"\n> \" onfocus=\"x"; Assert.Contains("<h1 data-z>&lt;b&gt;&amp;&quot;</h1>", ErwTest.Html(s)); Assert.Contains("value=\"&quot; onfocus=&quot;x\"", ErwTest.Html(s));
    }

    [Fact]
    public void Ki_fuegt_genau_einen_Baustein_hinzu()
    {
        var a = V("woerter"); var b = V("woerter"); Assert.Equal("„Sale“ durch „Angebot“ ersetzen", b.TeilDazu("ersetzen", "Sale", "Angebot")); Assert.True(ErwPlan.NurEinTeil(a, b)); b.Wo = "alle"; Assert.False(ErwPlan.NurEinTeil(a, b)); b = V("woerter"); b.TeilDazu("lesbar", "", ""); b.TeilDazu("lesbar", "", ""); Assert.False(ErwPlan.NurEinTeil(a, b)); Assert.Throws<ArgumentException>(() => b.TeilDazu("mitlesen", "", ""));
    }

    /// <summary>Legt alle Vorlagen für die Prüfung mit Mozillas addons-linter ab (TRENDO_T0825B_ERW). Sonst übersprungen.</summary>
    [Fact]
    public void Vorlagen_ablegen()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0825B_ERW") is not { Length: > 0 } aus) { Ueberspringen.Weil("Nur für die Prüfung mit addons-linter."); return; }
        foreach (var v in ErwVorlagen.Alle) foreach (var b in ErwExport.Browser) foreach (var (n, x) in ErwExport.Dateien(V(v.Id), b.Id)) { var f = Path.Combine(aus, v.Id + "-" + b.Id, n); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, x); }
    }

    [Fact]
    public void Adapter_rechte()
    {
        T0824cAdapter.Lauf("STUDIO-BROWSEREXT-01", "rechte: storage, cookies, <all_urls>, beispiel.de", "rechte.md", s => { Assert.Contains("**rot** `cookies`", s); Assert.Contains("**grün** `storage`", s); Assert.Contains("**gelb** `beispiel.de`", s); Assert.True(s.IndexOf("cookies", StringComparison.Ordinal) < s.IndexOf("storage", StringComparison.Ordinal)); });
    }
}
