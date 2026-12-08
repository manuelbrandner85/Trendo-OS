using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Entwickeln.Geraete;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825b: Kern von „Android-Apps“ und „TV- &amp; Uhr-Apps“.</summary>
public sealed class T0825bGeraeteTests
{
    public const string Boese = "A\"b'c\\d ${x} $y </script> \u2028 ÄÖÜß 😀 & <i> `%s` */ //";

    /// <summary>Zufällige App mit allen Auslösern und Folgen, immer gleich je Startwert.</summary>
    public static AppPlan Zufall(int start, string geraet = "handy")
    {
        var z = new Random(start); string[] texte = ["1", "{a}", "{b}", "{t}", "2,5", "{zeile.2}", "0", "{l.anzahl}", "-7,25", "{l.summe2}", "{a.zeit}", "{unbekannt}"];
        var p = new AppPlan { Kennung = "z", Geraet = geraet, Name = "Zufall " + start, Paket = "test.zufall" + start, Werte = [new() { Id = "a", Start = "3" }, new() { Id = "b", Start = "-0,5" }, new() { Id = "t", Art = "text", Start = Boese }, new() { Id = "j", Art = "janein", Start = "ja", Merken = false }],
            Listen = [new() { Id = "l", Felder = ["Eins", "Zwei"], Start = [[Boese, "4,5"], ["x", "y"]] }, new() { Id = "m", Felder = ["Nur"], Merken = false }],
            Seiten = [new() { Id = "s1", Name = "Eins", Teile = [new() { Id = "x1", Art = "text", Text = Boese + " {a} {b.geld} {t} {a.zeit} {l.summe2} {l.offen} {zeile.1}" }, new() { Id = "e1", Art = "eingabe", Text = "T", Ziel = "t" }, new() { Id = "e2", Art = "zahlfeld", Text = "A", Ziel = "a" }, new() { Id = "c1", Art = "schalter", Text = "J", Ziel = "j" }, new() { Id = "li", Art = "liste", Ziel = "l" }] }, new() { Id = "s2", Name = "Zwei", Teile = [new() { Id = "lm", Art = "liste", Ziel = "m" }] }] };
        for (var i = 0; i < 8; i++) p.Seiten[i % 2].Teile.Add(new() { Id = "k" + i, Art = "knopf", Text = "K" + i });
        for (var i = 0; i < 24; i++)
        {
            var wenn = AppPlan.Ausloeser[i % 6].Id; var ziele = p.AusloeserZiele(wenn).ToList(); var r = new AppRegel { Id = "r" + i, Wenn = wenn, Ziel = ziele.Count == 0 ? "" : ziele[z.Next(ziele.Count)].Id };
            if (z.Next(2) == 0) (r.FallsWert, r.FallsOp, r.FallsZu) = (new[] { "a", "b", "t", "j", "l.anzahl", "zeile.2", "l.summe2" }[z.Next(7)], AppPlan.Vergleiche[z.Next(8)].Id, texte[z.Next(texte.Length)]);
            for (var n = 1 + z.Next(3); n > 0; n--)
            {
                var t = AppPlan.Taten[z.Next(AppPlan.Taten.Length)]; var q = p.Ziele(t.Ziel).ToList();
                r.Dann.Add(new() { Was = t.Id, Ziel = q.Count == 0 ? "" : q[z.Next(q.Count)].Id, Text = t.Id switch { "oeffnen" => z.Next(2) == 0 ? "https://example.org/a?b=1&c=%20" : "{t}", "liste_dazu" or "zeile_aendern" => "{t}|{a}", "meldung" => Boese + "{b}", _ when t.Ziel == "zahl" => new[] { "1", "{a}", "{b}", "2,5", "-7,25", "0", "{zeile.2}" }[z.Next(7)], _ => texte[z.Next(texte.Length)] } });
            }
            p.Regeln.Add(r);
        }
        return p;
    }

    [Fact]
    public void Vorlagen_sind_gueltig_und_ohne_Hinweise()
    {
        foreach (var v in AppVorlagen.Alle) { var p = AppVorlagen.Neu(v.Id, "k"); Assert.True(p.Problem() is null, v.Id + ": " + p.Problem()); Assert.True(p.Hinweise().Count == 0, v.Id + ": " + string.Join(" ", p.Hinweise())); Assert.Equal(p.Json().ToJsonString(), AppPlan.Aus(p.Json()).Json().ToJsonString()); }
        for (var i = 0; i < 30; i++) Assert.Null(Zufall(i).Problem());
    }

    [Fact]
    public void Vorlagen_tun_was_sie_sollen()
    {
        var l = new AppLauf(AppVorlagen.Neu("trinkgeld", "k")); l.Starten(); l.Eingabe("rechnung", "86,40"); l.Tippen("t5"); l.Tippen("t8"); l.Tippen("t9"); Assert.Equal(("12,96", "99,36", "33,12"), (l.Werte["trinkgeld"], l.Werte["gesamt"], l.Werte["jeder"]));
        l = new AppLauf(AppVorlagen.Neu("ausgaben", "k"), _ => "08.12.2026"); l.Tippen("t5"); Assert.Contains("meldung:Trag einen Betrag ein, zum Beispiel 12,50.", l.Wirkung); l.Eingabe("wofuer", "Brot"); l.Eingabe("betrag", "3,5"); l.Tippen("t5"); l.Eingabe("wofuer", "Käse"); l.Eingabe("betrag", "4.25"); l.Tippen("t5");
        Assert.Equal("7,75 €", l.Fuelle("{ausgaben.summe2} €")); Assert.Equal("", l.Werte["wofuer"]); l.ZeileTippen("t6", 0); Assert.Equal("s2", l.Seite); l.Tippen("t10"); Assert.Equal(("s1", "4,25"), (l.Seite, l.Fuelle("{ausgaben.summe2}")));
        l = new AppLauf(AppVorlagen.Neu("einkauf", "k")); l.ZeileTippen("t5", 1); Assert.Equal("2", l.Fuelle("{einkauf.offen}")); l.Tippen("t6"); Assert.Equal(["Brot", "Äpfel"], l.Listen["einkauf"].Select(z => z.F[0])); l.Tippen("t4"); Assert.Equal("meldung:Bitte zuerst ausfüllen.", l.Wirkung[^1]);
        l = new AppLauf(AppVorlagen.Neu("notizen", "k")); l.ZeileTippen("t4", 0); l.Eingabe("inhalt", "Neu\nzweite | Zeile"); l.Tippen("t8"); Assert.Equal(["Ideen", "Neu\nzweite | Zeile"], l.Listen["notizen"][0].F);
        l = new AppLauf(AppVorlagen.Neu("medien", "k")); l.ZeileTippen("t2", 2); l.Tippen("t5"); Assert.Equal("oeffnen:https://www.arte.tv/de/", l.Wirkung[^1]);
    }

    [Fact]
    public void Timer_endet_genau_holt_nach_und_merkt_sich_den_Stand()
    {
        var p = AppVorlagen.Neu("uhrtimer", "k"); var l = new AppLauf(p); l.Takt(5); Assert.Equal("3:00", l.Fuelle("{rest.zeit}")); l.Tippen("t4"); l.Takt(179); Assert.Equal(("0:01", true), (l.Fuelle("{rest.zeit}"), l.Timer)); Assert.Empty(l.Wirkung);
        var m = new AppLauf(p); Assert.Equal(1000, m.Laden(l.Sichern(1000))); Assert.True(m.Timer); m.Takt(50); Assert.Equal(("0:00", false), (m.Fuelle("{rest.zeit}"), m.Timer)); Assert.Equal(["vibrieren", "meldung:Die Zeit ist um."], m.Wirkung); m.Tippen("t6"); Assert.Equal("3:00", m.Fuelle("{rest.zeit}"));
    }

    [Fact]
    public void Rechnen_runden_und_Grenzen()
    {
        string R(string a, string was, string b) { var p = AppVorlagen.Neu("uhrzaehler", "k"); p.Werte[0].Start = a; p.Regeln = [new() { Id = "r1", Ziel = "t2", Dann = [new() { Was = was, Ziel = "stand", Text = b }] }]; Assert.Null(p.Problem()); var l = new AppLauf(p); l.Tippen("t2"); return l.Wirkung.Count > 0 ? l.Wirkung[0] : l.Werte["stand"]; }
        Assert.Equal("0,3", R("0,1", "plus", "0,2")); Assert.Equal("3,33", R("10", "geteilt", "3")); Assert.Equal("-6,67", R("-20", "geteilt", "3")); Assert.Equal("0,01", R("0,1", "mal", "0,05")); Assert.Equal("meldung:Durch null teilen geht nicht.", R("1", "geteilt", "0")); Assert.Equal("meldung:Die Zahl ist zu groß.", R("999999999", "mal", "2")); Assert.Equal("meldung:Bitte eine Zahl eintragen, zum Beispiel 12,50.", R("1", "plus", "{heute}"));
        foreach (var s in new[] { "", "1.000", "1,234", "abc", "١", "1e5", "--1", "1\n" }) Assert.Null(AppLauf.Zahl(s)); Assert.Equal(1250, AppLauf.Zahl(" 12.5 "));
        foreach (var s in new[] { "http://a.de", "https://", "javascript:alert(1)", "https://a.de/\"x", "https://a.de/<b>", "https://a.de /", "intent://x", "https://a.de@b.de/", "https://a.de/\n" }) Assert.False(AppLauf.AdresseGut(s), s); Assert.True(AppLauf.AdresseGut("https://www.example.org:8443/pfad/[1]?q=a&b=%C3%A4#x"));
        var k = Zufall(1); k.Regeln = [new() { Id = "r1", Wenn = "aendert", Ziel = "a", Dann = [new() { Was = "plus", Ziel = "a", Text = "1" }] }]; var kreis = new AppLauf(k); kreis.Eingabe("a", "1"); Assert.Equal("meldung:Die Regeln drehen sich im Kreis.", Assert.Single(kreis.Wirkung));
    }

    [Fact]
    public void Kaputte_Plaene_werden_abgelehnt()
    {
        void Nein(Action<AppPlan> tat) { var p = AppVorlagen.Neu("einkauf", "k"); tat(p); Assert.NotNull(p.Problem()); }
        Nein(p => p.Paket = "a"); Nein(p => p.Paket = "app.class.x"); Nein(p => p.Paket = "app.x\n"); Nein(p => p.Paket = "../x.y"); Nein(p => p.Version = "1.0\""); Nein(p => p.Farbe = "#fff"); Nein(p => p.Code = 0); Nein(p => p.Symbol = "x"); Nein(p => p.Name = " "); Nein(p => p.Seiten.Clear()); Nein(p => p.Seiten[0].Teile[4].Ziel = "weg");
        Nein(p => p.Werte[0].Id = "a b"); Nein(p => p.Listen[0].Id = "neu"); Nein(p => p.Listen[0].Start.Add(["a", "b"])); Nein(p => p.Regeln[0].Ziel = "t1"); Nein(p => p.Regeln[0].Dann[0].Was = "x"); Nein(p => p.Regeln[0].Dann.Clear()); Nein(p => p.Regeln[0].FallsWert = "gibtsnicht"); Nein(p => p.Regeln[0].Dann[0] = new() { Was = "oeffnen", Text = "http://a" }); Nein(p => p.Seiten[0].Teile[1].Text = "\u0000"); Nein(p => p.Seiten[0].Teile[1].Id = "t1");
        Nein(p => p.Bilder.Add(new() { Id = "b1", Daten = "kein Bild" })); Nein(p => p.Bilder.Add(new() { Id = "b1", Daten = Convert.ToBase64String(new byte[500]) })); Assert.Throws<BizDatenException>(() => AppPlan.Aus(new JsonObject { ["seiten"] = new JsonArray((JsonNode?)null) }));
        var s = AppVorlagen.Neu("ausgaben", "k"); Assert.Equal(3, s.SeiteWeg("s2")); Assert.Null(s.Problem()); Assert.Throws<InvalidOperationException>(() => s.SeiteWeg("s1")); Assert.Equal("rest_in_sekunden", AppPlan.AlsId("Rest in Sekunden", [], "x")); Assert.Equal("gruesse2", AppPlan.AlsId("1. Grüße!", ["gruesse"], "x"));
    }

    [Fact]
    public void Steuerkreuz_erreicht_alles_und_findet_unerreichbare_Seiten()
    {
        for (var i = 0; i < 20; i++) foreach (var s in Zufall(i, "tv").Seiten) Assert.Empty(AppFokus.Unerreichbar(AppFokus.Zeilen(s, _ => 3)));
        var p = AppVorlagen.Neu("tvtimer", "k"); var r = AppFokus.Zeilen(p.Seiten[0], _ => 0); Assert.Equal([["t4"], ["t3", "t5"], ["t6"]], r); Assert.Equal((1, 1), AppFokus.Nachbar(r, 1, 0, "rechts")); Assert.Equal((2, 0), AppFokus.Nachbar(r, 1, 1, "runter")); Assert.Equal((2, 0), AppFokus.Nachbar(r, 2, 0, "runter"));
        p.Seiten.Add(new() { Id = "s9", Name = "Insel", Teile = [new() { Id = "t90", Art = "eingabe", Text = "Name", Ziel = "x" }] }); p.Werte.Add(new() { Id = "x", Art = "text", Start = "" }); Assert.Contains("Zur Seite „Insel“ führt kein Weg.", p.Hinweise()); Assert.Contains(p.Hinweise(), h => h.Contains("Fernbedienung")); Assert.Null(p.Problem());
        var u = AppVorlagen.Neu("uhrzaehler", "k"); u.Seiten[0].Teile[2].Neben = u.Seiten[0].Teile[3].Neben = true; Assert.Contains(u.Hinweise(), h => h.Contains("Tippziele"));
    }

    [Fact]
    public void Farben_bleiben_lesbar()
    {
        foreach (var f in new[] { "#000000", "#ffffff", "#ffff00", "#0000ff", "#808080", "#1f6f5c", "#d98a3d" }) foreach (var g in new[] { "handy", "tv", "uhr" }) foreach (var d in new[] { false, true })
        {
            var a = AppFarben.Fuer(new() { Farbe = f, Geraet = g }, d); foreach (var (x, y, n) in new[] { (a.Text, a.Grund, 4.5), (a.Text, a.Flaeche, 4.5), (a.Leise, a.Grund, 4.5), (a.Leise, a.Flaeche, 4.5), (a.AufAkzent, a.Akzent, 4.5), (a.Rand, a.Grund, 3), (a.Rand, a.Flaeche, 3) }) Assert.True(AppFarben.Kontrast(x, y) >= n, $"{f} {g} {d}: {x} auf {y} = {AppFarben.Kontrast(x, y):0.00}");
        }
    }

    [Fact]
    public void Kotlin_Projekt_ist_vollstaendig_und_maskiert()
    {
        var p = Zufall(3); p.Name = "\"Böse\" ' \\ ${x} & <b> 😀"; Assert.Null(p.Problem()); var d = AppExport.Kotlin(p); string T(string n) => Encoding.UTF8.GetString(d[n]); foreach (var n in d.Keys.Where(k => k.EndsWith(".xml"))) System.Xml.Linq.XDocument.Parse(T(n));
        Assert.Contains("\\\"Böse\\\" \\' \\\\ ${x} &amp; &lt;b&gt; 😀", T("app/src/main/res/values/texte.xml")); var plan = T("app/src/main/kotlin/test/zufall3/Plan.kt"); Assert.Contains("\\${x} \\$y </script> \\u2028", plan); Assert.DoesNotContain('\u2028', plan); Assert.DoesNotContain("PAKET", T("app/src/main/kotlin/test/zufall3/Lauf.kt")); Assert.DoesNotContain("// wenn:", T("app/src/main/kotlin/test/zufall3/MainActivity.kt"));
        Assert.Equal("\\@string/x %s %d \\'", AppExport.AndroidText(" @string/x %s %d '")); Assert.Equal("\\?attr", AppExport.AndroidText("\n?attr")); Assert.Contains("formatted=\"false\"", T("app/src/main/res/values/texte.xml")); foreach (var n in d.Keys.Where(k => k.EndsWith(".kts") || k.EndsWith(".properties"))) Assert.DoesNotContain("Böse", T(n));
        Assert.Contains("keystore.properties\n", T(".gitignore")); Assert.DoesNotContain("keystore.properties", d.Keys); Assert.DoesNotContain("INTERNET", T("app/src/main/AndroidManifest.xml")); Assert.Contains("distributionSha256Sum=" + AppExport.GradleSumme, T("gradle/wrapper/gradle-wrapper.properties")); Assert.DoesNotContain('\r', T("gradlew"));
        var leer = AppExport.Kotlin(AppVorlagen.Neu("leer", "k")); Assert.DoesNotContain("uses-permission", Encoding.UTF8.GetString(leer["app/src/main/AndroidManifest.xml"])); Assert.DoesNotContain("Vibrator", Encoding.UTF8.GetString(leer["app/src/main/kotlin/app/beispiel/leer/MainActivity.kt"])); Assert.Contains("VIBRATE", Encoding.UTF8.GetString(AppExport.Kotlin(AppVorlagen.Neu("uhrtimer", "k"))["app/src/main/AndroidManifest.xml"]));
        var ablauf = T(".github/workflows/android.yml"); Assert.NotNull(new YamlDotNet.Serialization.DeserializerBuilder().Build().Deserialize<object>(ablauf)); Assert.All(ablauf.Split('\n').Where(z => z.Contains("uses:")), z => Assert.Matches("@[0-9a-f]{40} #", z)); Assert.DoesNotContain("secrets", ablauf);
    }

    [Fact]
    public void Web_App_ist_maskiert_und_vollstaendig()
    {
        var p = Zufall(4); p.Name = "</title><script>"; var d = AppExport.Web(p); string T(string n) => Encoding.UTF8.GetString(d[n]); Assert.DoesNotContain("<script>", T("index.html")); Assert.DoesNotContain("<", T("plan.js")); Assert.DoesNotContain('\u2028', T("plan.js")); Assert.DoesNotContain("HELL_", T("app.css")); Assert.DoesNotContain("DUNKEL_", T("app.css"));
        Assert.Equal(p.Name, JsonNode.Parse(T("manifest.webmanifest"))!["name"]!.GetValue<string>()); foreach (var n in d.Keys.Where(k => k is not ("sw.js" or "LIESMICH.txt"))) Assert.Contains("\"" + n + "\"", T("sw.js")); Assert.DoesNotContain("style=", T("index.html")); Assert.Throws<InvalidOperationException>(() => AppExport.Web(AppVorlagen.Neu("uhrtimer", "k")));
    }

    /// <summary>Dieselbe Bedienfolge in C# und in lauf.js (Node) ergibt denselben Zustand.</summary>
    [Fact]
    public void Web_App_verhaelt_sich_wie_das_Studio()
    {
        if (Cli.Find("node") is not { } node) { Ueberspringen.Weil("Node ist auf diesem PC nicht da."); return; }
        var faelle = AppVorlagen.Alle.Select(v => AppVorlagen.Neu(v.Id, "k")).Concat(Enumerable.Range(0, 300).Select(i => Zufall(i))).Concat(T0825kGeraeteTests.Plaene()).Select((p, i) => { var (f, s) = AppExport.Probe(p, i, 80); return (JsonNode)new JsonObject { ["plan"] = AppExport.WebPlan(p), ["folge"] = f, ["soll"] = s }; }).ToArray();
        using var temp = TempDir.Create("trendo-ui-"); var dir = temp.Path;
        try
        {
            File.WriteAllText(Path.Combine(dir, "f.json"), new JsonArray(faelle).ToJsonString()); File.WriteAllBytes(Path.Combine(dir, "lauf.js"), AppExport.Web(AppVorlagen.Neu("leer", "k"))["lauf.js"]);
            File.WriteAllText(Path.Combine(dir, "p.js"), """
                require("./lauf.js"); let n = 0;
                for (const x of JSON.parse(require("fs").readFileSync(__dirname + "/f.json", "utf8"))) {
                  const l = new AppLauf(x.plan, k => k === "heute" ? "08.12.2026" : "14:05");
                  for (const z of x.folge.split("\n")) { const t = z.split("\t"); if (t[0] === "start") l.starten(); else if (t[0] === "tippen") l.tippen(t[1]); else if (t[0] === "zeile") l.zeileTippen(t[1], +t[2]); else if (t[0] === "eingabe") l.eingabe(t[1], t[2]); else if (t[0] === "takt") l.takt(+t[1]); else l.zurueck(); }
                  const ist = l.seite + "\n" + l.wirkung.join("\n") + "\n" + x.plan.seiten.flatMap(s => s.teile).map(t => l.fuelle(t.text)).join("\n") + "\n" + l.sichern(1);
                  if (ist !== x.soll) { console.log("ANDERS " + n + " " + x.plan.name + "\n--- IST\n" + ist.slice(0, 1500) + "\n--- SOLL\n" + x.soll.slice(0, 1500)); process.exit(1); }
                  const m = new AppLauf(x.plan, () => ""); m.laden(l.sichern(5)); if (m.sichern(5) !== l.sichern(5)) { console.log("LADEN " + n); process.exit(1); } n++;
                }
                console.log("GLEICH " + n);
                """);
            var i = new ProcessStartInfo(node) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, StandardOutputEncoding = Encoding.UTF8 }; i.ArgumentList.Add(Path.Combine(dir, "p.js")); using var q = Process.Start(i)!; var err = q.StandardError.ReadToEndAsync(); var aus = q.StandardOutput.ReadToEnd(); q.WaitForExit(); Assert.True(aus.Trim() == $"GLEICH {faelle.Length}", aus + err.Result);
        }
        finally { File.Delete(Path.Combine(dir, "f.json")); }
    }

    [Fact(DisplayName = "T-0825b Bauen: neues Teil bringt seinen Wert mit, Umbenennen wirkt überall, Gebrauchtes lässt sich nicht löschen, Spalten und Zeilen bleiben stimmig")]
    public void Bauschritte()
    {
        foreach (var v in AppVorlagen.Alle) foreach (var a in AppBau.TeilArten(v.Geraet)) { var q = AppVorlagen.Neu(v.Id, "k"); if (a.Id is "bild" or "diashow" && q.Bilder.Count == 0) { Assert.Throws<InvalidOperationException>(() => AppBau.TeilDazu(q, q.Seiten[0].Id, a.Id)); continue; } AppBau.TeilDazu(q, q.Seiten[0].Id, a.Id); Assert.True(q.Problem() is null, v.Id + "/" + a.Id + ": " + q.Problem()); }
        Assert.DoesNotContain(AppBau.TeilArten("uhr"), a => a.Id is "bild" or "diashow");
        var p = AppVorlagen.Neu("ausgaben", "k"); var alt = p.Json().ToJsonString(); var id = AppBau.Umbenennen(p, "betrag", "Summe in Euro"); Assert.Equal("summe_in_euro", id); Assert.Null(p.Problem()); Assert.DoesNotContain("{betrag", p.Json().ToJsonString()); Assert.NotNull(p.WertOf(id)); AppBau.Umbenennen(p, id, "betrag"); Assert.Equal(alt, p.Json().ToJsonString());
        Assert.Contains("Regel 1", Assert.Throws<InvalidOperationException>(() => AppBau.DatenWeg(p, "betrag")).Message); var neu = AppBau.WertDazu(p, "zahl", "zahl"); AppBau.DatenWeg(p, neu); Assert.Equal(alt, p.Json().ToJsonString());
        var l = p.ListeOf("ausgaben")!; l.Start = AppBau.ZeilenAus(l, "Brot | 2,50 | heute\r\n\r\nMilch"); Assert.Equal("Brot | 2,50 | heute\nMilch |  | ", AppBau.ZeilenText(l)); AppBau.SpaltenSetzen(l, "Was, Geld"); Assert.All(l.Start, z => Assert.Equal(2, z.Count)); Assert.Throws<ArgumentException>(() => AppBau.SpaltenSetzen(l, "a,b,c,d,e")); Assert.Throws<ArgumentException>(() => AppBau.SpaltenSetzen(l, " , "));
        var e = AppVorlagen.Neu("einkauf", "k"); AppBau.TeilRuecken(e, e.Seiten[0].Teile[^1].Id, -99); Assert.Equal("knopf", e.Seiten[0].Teile[0].Art); AppBau.TeilRuecken(e, e.Seiten[0].Teile[0].Id, 99); Assert.Equal(AppVorlagen.Neu("einkauf", "k").Json().ToJsonString(), e.Json().ToJsonString());
    }

    [Fact(DisplayName = "T-0825b KI-Knopf: genau ein Knopf mit einer Folge; unbekannte Folge, falsches Ziel und jede andere Änderung werden abgelehnt")]
    public void Ki_knopf()
    {
        var a = AppVorlagen.Neu("uhrzaehler", "k"); var b = a.Kopie(); var zahl = a.Werte.First(w => w.Art == "zahl").Id; Assert.Contains("+10", AppBau.KnopfDazu(b, "+10", "plus", zahl.ToUpperInvariant(), "10", "")); Assert.Null(b.Problem()); Assert.True(AppBau.NurEinKnopf(a, b)); Assert.True(AppBau.NurEinKnopf(a, a.Kopie()));
        var l = new AppLauf(b); l.Starten(); l.Tippen(b.Regeln[^1].Ziel); Assert.Equal("10", l.Werte[zahl]);
        foreach (var f in new Action<AppPlan>[] { x => x.Name = "Anders", x => x.Regeln.RemoveAt(0), x => x.Seiten[0].Teile[0].Text = "x", x => x.Regeln[^1].Dann.Add(new() { Was = "vibrieren" }), x => x.Werte.Add(new() { Id = "neu" }) }) { var c = b.Kopie(); f(c); Assert.False(AppBau.NurEinKnopf(a, c)); }
        foreach (var (t, tat, ziel, seite) in new[] { ("x", "loeschalles", "", ""), ("x", "plus", "gibtsnicht", ""), ("", "vibrieren", "", ""), ("x", "zeile_weg", "", ""), ("x", "vibrieren", "", "Keller") }) Assert.Throws<ArgumentException>(() => AppBau.KnopfDazu(a.Kopie(), t, tat, ziel, "1", seite));
    }

    [Fact(DisplayName = "T-0825b Auftrag außerhalb des Studios: Store-Checkliste mit geprüfter Kennung")]
    public void Adapter_checkliste()
    {
        T0824cAdapter.Lauf("STUDIO-ANDROID-01", "kennung: de.muster.einkauf\nname: Einkauf", "checkliste.md", s => Assert.Contains("de.muster.einkauf", s));
        Assert.NotEmpty(new Trendo.Core.PromptAction.AndroidCheckAdapter().Validate(new Dictionary<string, string> { ["kennung"] = "Meine App" }));
    }

    [Fact(DisplayName = "T-0825b Auftrag außerhalb des Studios: 3 m und 55 Zoll ergeben 17,5 mm hohe Großbuchstaben und 20 sp")]
    public void Adapter_schrift()
    {
        T0824cAdapter.Lauf("STUDIO-TVWATCH-01", "abstand: 3\nzoll: 55", "schriftgroesse.md", s => { Assert.Contains("17,5 mm", s); Assert.Contains("20 sp", s); });
        Assert.NotEmpty(new Trendo.Core.PromptAction.TvSchriftAdapter().Validate(new Dictionary<string, string> { ["abstand"] = "3", ["zoll"] = "900" }));
    }

    /// <summary>Legt die Kotlin-Projekte aller Vorlagen für den echten Bau ab (TRENDO_T0825B_AUS). Sonst übersprungen.</summary>
    [Fact]
    public void Kotlin_Projekte_ablegen()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0825B_AUS") is not { Length: > 0 } aus) { Ueberspringen.Weil("Nur für den echten Bau."); return; }
        foreach (var (name, p) in AppVorlagen.Alle.Select(v => (v.Id, AppVorlagen.Neu(v.Id, "k"))).Append(("zufall", Zufall(5))).Concat(T0825kGeraeteTests.Plaene().Select((p, i) => ("grenze" + i, p)))) foreach (var (datei, inhalt) in AppExport.Kotlin(p)) { var f = Path.Combine(aus, name, datei); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, inhalt); }
    }
}
