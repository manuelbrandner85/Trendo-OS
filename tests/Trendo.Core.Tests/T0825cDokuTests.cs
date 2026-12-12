using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Entwickeln.Doku;
using Trendo.Core.PromptAction;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825c „Dokumentation schreiben“: Markdown, Prüfung, Gerüst aus Quelltext, Ordner, Webseite und PDF.</summary>
public class T0825cDokuTests
{
    static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");
    static string H(string md) => DokuMarkdown.Html(DokuMarkdown.Lesen(md), s => DokuPlan.Aussen(s.Url) && s.Art == "link" ? s.Url : null);
    static string T(byte[] b) => Encoding.UTF8.GetString(b);
    static void InOrdner(Action<string> f) { var o = Directory.CreateTempSubdirectory("t0825c-").FullName; try { f(o); } finally { Directory.Delete(o, true); } }
    static void Datei(string o, string n, string t) { var f = Path.Combine(o, n); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, t); }

    [Fact(DisplayName = "T-0825c Doku: Überschriften, Listen, Tabellen, Hinweise, Code und Auszeichnung werden richtig gelesen")]
    public void Markdown()
    {
        var h = H("# Titel\n\nEin **fetter**, *schräger* und `a<b`-Text mit [Verweis](https://example.org/a_b).\n\n- eins\n  - innen\n- zwei\n\n3. drei\n4. vier\n\n| A | B |\n|---|--:|\n| x \\| y | `1|2` |\n\n!!! warning \"Vorsicht\"\n    Heiß.\n\n> [!TIP]\n> Gut.\n\n```cs\nvar x = \"1\"; // ok\n```\n\n---\n");
        foreach (var x in new[] { "<h1 id=\"titel\">Titel</h1>", "<strong>fetter</strong>", "<em>schräger</em>", "<code>a&lt;b</code>", "href=\"https://example.org/a_b\"", "<li>eins<ul><li>innen</li></ul>", "<ol start=\"3\">", "<td class=\"l\">x | y</td>", "<td class=\"r\"><code>1|2</code></td>", "hinweis warning", "Vorsicht", "hinweis tip", "k-string", "k-comment", "<hr>" }) Assert.Contains(x, h.Replace("&#228;", "ä"));
        Assert.Equal(["a", "a-1", "b"], DokuMarkdown.Lesen("# A\n# A\n## C {#b}").OfType<DkKopf>().Select(k => k.Anker)); Assert.Equal("snake_case_name und 2*3*4", DokuMarkdown.Nur("snake_case_name und 2\\*3\\*4"));
    }

    [Theory(DisplayName = "T-0825c Doku: Fremdes HTML und gefährliche Verweise bleiben wirkungsloser Text")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("[x](javascript:alert(1))")]
    [InlineData("[x](JaVaScRiPt:alert`1`)")]
    [InlineData("[x](data:text/html,<script>1</script>)")]
    [InlineData("![x\" onerror=\"alert(1)](https://boese.example/x.png)")]
    [InlineData("<img src=x onerror=alert(1)>")]
    [InlineData("# <svg onload=alert(1)>")]
    [InlineData("```\"><script>alert(1)</script>\n</code></pre><script>\n```")]
    [InlineData("!!! note \"<script>1</script>\"\n    <iframe src=//x>")]
    [InlineData("| <b onclick=1> |\n|---|\n| </table><script> |")]
    public void Feindlich(string md)
    {
        var b = new DkBuch { Name = "</title><script>alert(1)</script>" }; DokuPlan.Neu(b, "<script>alert(2)</script>", "", md); var l = DokuExport.Web(b).ToDictionary(x => x.Pfad, x => T(x.Daten)); var h = l["index.html"]; Assert.Equal(3, h.Split("<script").Length); foreach (var x in new[] { "<svg", "<img", "<iframe", "<b ", "href=\"j", "href=\"J", "href=\"data:text", "boese.example/x.png\"" }) Assert.DoesNotContain(x, h); Assert.DoesNotContain("<script", l["suche.js"]); Assert.Contains("default-src 'none'", h);
    }

    [Fact(DisplayName = "T-0825c Doku: Tief verschachtelte und riesige Texte werden in Sekunden gelesen")]
    public void Riesig()
    {
        // T-0826f: gemessene Rechenzeit, Grenze 20 s wie bisher × Lastfaktor
        var uhr = Lastmessung.Measure(() => { foreach (var t in new[] { new string('>', 100_000), string.Concat(Enumerable.Range(0, 2000).Select(i => new string(' ', Math.Min(i * 2, 400)) + "- x\n")), string.Concat(Enumerable.Repeat("[", 60_000)), string.Concat(Enumerable.Repeat("**a", 30_000)), string.Concat(Enumerable.Repeat("`a", 30_000)), string.Concat(Enumerable.Repeat("_a ", 30_000)), new string('|', 50_000) + "\n|-|", string.Concat(Enumerable.Repeat("!!! note\n    ", 5000)), new string('#', 50_000), string.Concat(Enumerable.Repeat("<!--", 30_000)) }) H(t); }, parallel: false); Lastmessung.Below("tief verschachtelte und riesige Texte", uhr, 20_000);
    }

    [Fact(DisplayName = "T-0825c Doku: Die Prüfung findet tote Verweise, fehlende Bilder, leere Seiten, übersprungene Überschriften und lange Sätze")]
    public void Pruefung()
    {
        Assert.Empty(DokuPlan.Pruefen(DokuPlan.Beispiel())); var b = DokuPlan.Beispiel(); b.Seiten[0].Text = $"# A\n\n### C\n\n[x](weg.md) [y](einrichtung.md#fehlt) ![](bilder/x.png) ![z](https://example.org/z.png) [raus](../../x.md)\n\n{string.Join(' ', Enumerable.Repeat("wort", 31))}.\n"; DokuPlan.Neu(b, "Leer"); var l = DokuPlan.Pruefen(b);
        foreach (var x in new[] { "„weg.md“ führt ins Leere", "Abschnitt „fehlt“", "„bilder/x.png“ fehlt", "liegt im Internet", "„../../x.md“ führt ins Leere", "Ebene 2", "31 Wörter", "ist leer" }) Assert.Contains(l, f => f.Text.Contains(x)); Assert.Equal(6, l.Count(f => f.Schwer));
    }

    [Fact(DisplayName = "T-0825c Doku: Seiten ordnen, einrücken, entfernen und Versionen einfrieren")]
    public void Baum()
    {
        var b = new DkBuch(); var a = DokuPlan.Neu(b, "Start"); var c = DokuPlan.Neu(b, "Über uns"); var e = DokuPlan.Neu(b, "CON"); Assert.Equal(["index.md", "ueber-uns.md", "con-seite.md"], b.Seiten.Select(s => s.Datei)); DokuPlan.Einruecken(b, c, true); DokuPlan.Einruecken(b, e, true); Assert.Equal((a.Id, a.Id), (c.Unter, e.Unter)); DokuPlan.Schieben(b, e, -1); Assert.Equal(["Start", "CON", "Über uns"], DokuPlan.Baum(b.Seiten).Select(x => x.Seite.Titel)); DokuPlan.Entfernen(b, a); Assert.All(b.Seiten, s => Assert.Equal("", s.Unter));
        DokuPlan.Einfrieren(b, "1.1", "08.12.2026"); e.Text = "neu"; Assert.Equal(("1.1", "1.0", ""), (b.Version, b.Versionen[0].Name, b.Versionen[0].Seiten[0].Text)); Assert.Null(DokuPlan.Problem(b)); Assert.Throws<ArgumentException>(() => DokuPlan.Einfrieren(b, "1.1", ""));
    }

    [Fact(DisplayName = "T-0825c Doku: Kaputte Dokumente werden mit Grund abgelehnt")]
    public void Kaputt()
    {
        void Nein(Action<JsonObject> f) { var j = DokuPlan.Json(DokuPlan.Beispiel()); f(j); Assert.ThrowsAny<Exception>(() => DokuPlan.Lesen(j)); }
        foreach (var p in new[] { "../x.md", "/x.md", "C:/x.md", "a\\b.md", "nul.md", "x.html", ".git/x.md", "a//b.md", "x.md.", "EINRICHTUNG.md" }) Nein(j => j["seiten"]![0]!["datei"] = p); Nein(j => j["seiten"]![0]!["unter"] = "s1"); Nein(j => j["seiten"]![0]!["unter"] = "weg"); Nein(j => j["seiten"]![0] = null); Nein(j => j["seiten"]![0]!["text"] = new string('x', 500_001)); Nein(j => j["farbe"] = "red;}"); Nein(j => j["version"] = "../1"); Nein(j => j["versionen"]![0]!["seiten"]![0]!["datei"] = "../x.md"); Nein(j => j["v"] = 2); Nein(j => j["bilder"] = new JsonArray(new JsonObject { ["datei"] = "bilder/x.png", ["daten"] = Convert.ToBase64String("<svg onload=alert(1)>  "u8) }));
        Assert.Throws<InvalidDataException>(() => DokuPlan.BildNeu(new(), "x.png", "<svg xmlns='x'></svg>"u8.ToArray())); var bombe = (byte[])Png.Clone(); bombe[16] = bombe[20] = 0; bombe[17] = bombe[21] = 1; Assert.True(DokuPlan.BildZeigbar(Png)); Assert.False(DokuPlan.BildZeigbar(bombe));
    }

    [Fact(DisplayName = "T-0825c Doku: Aus C#, Python und JavaScript entstehen nur öffentliche Funktionen mit ihrem Kommentar; Text und Kommentare täuschen nichts vor")]
    public void Quelle()
    {
        var cs = DokuQuelle.Lesen("""
            /// <summary>Rechnet <see cref="T:Geld"/> um.</summary>
            public sealed class Rechner<T>
            {
                /* public void Kommentar() { } */
                string s = @"
                public void ImText() { }";
                /// <summary>Addiert &lt;zwei&gt; Zahlen.</summary>
                /// <param name="a">Erste Zahl</param>
                /// <returns>Die Summe</returns>
                [Obsolete("x")]
                public static int Plus(int a, string t = "){;") => a;
                public string Name { get; set; } = "";
                private void Geheim() { }
                internal void Intern() { }
            }
            """, "csharp"); Assert.Equal(["Rechner", "Plus", "Name"], cs.Select(x => x.Name)); Assert.Equal("Rechnet Geld um.", cs[0].Text); Assert.Equal("Addiert <zwei> Zahlen.\n- a: Erste Zahl\n- Ergebnis: Die Summe", cs[1].Text); Assert.Equal("public static int Plus(int a, string t = \"){;\")", cs[1].Zeile);
        var py = DokuQuelle.Lesen("class Konto:\n    \"\"\"Ein Konto.\"\"\"\n    def buchen(self, betrag: int = 0) -> None:\n        '''Bucht\n        Geld.'''\n        def innen(): pass\n    def _intern(self): pass\n\nasync def laden(\n    pfad: str,\n):\n    pass\nx = \"\"\"\ndef im_text(): pass\n\"\"\"\n# def weg(): pass\n", "python"); Assert.Equal(["Konto", "buchen", "laden"], py.Select(x => x.Name)); Assert.Equal(["Ein Konto.", "Bucht\nGeld.", ""], py.Select(x => x.Text)); Assert.Equal("def buchen(self, betrag: int = 0) -> None", py[1].Zeile);
        var js = DokuQuelle.Lesen("/**\n * Lädt Daten.\n * @param {string} url - Adresse\n * @returns {Promise} Daten\n */\nexport async function laden(url = \"{\") { }\nfunction privat() {}\nexport const doppelt = x => x * 2;\nexport default class Uhr { }\nexports.alt = 1;\nconst t = `\nexport function imText() {}`;\n", "javascript"); Assert.Equal(["laden", "doppelt", "Uhr", "alt"], js.Select(x => x.Name)); Assert.Equal("Lädt Daten.\n- url: Adresse\n- Ergebnis: Daten", js[0].Text);
        var md = DokuQuelle.Seite("a.js", "javascript", [new("Funktion", "f", "f(```)", "<script>x</script> [k](javascript:1)\n# Kopf\n- p: ok", false)]); Assert.DoesNotContain("javascript:1\"", H(md)); Assert.DoesNotContain("<script", H(md)); Assert.Single(DokuMarkdown.Lesen(md).OfType<DkKopf>(), k => k.Ebene == 1); Assert.Single(DokuMarkdown.Lesen(md).OfType<DkListe>());
    }

    [Fact(DisplayName = "T-0825c Doku: Das Gerüst liest einen Projektordner, ohne ihn zu ändern; Bibliotheken bleiben außen vor, Vorhandenes bleibt")]
    public void Geruest() => InOrdner(o =>
    {
        Datei(o, "src/A.cs", "/// <summary>Nur A.</summary>\npublic class A { public int B() => 1; }"); Datei(o, "src/leer.cs", "class X { }"); Datei(o, "node_modules/x/i.js", "export const a = 1;"); Datei(o, "obj/G.cs", "public class G { }"); Datei(o, ".git/h.py", "def h(): pass"); Datei(o, "w.py", "def w():\n    \"\"\"Wetter.\"\"\"\n"); Datei(o, "A.csproj", "<Project><Target Name=\"x\"><Exec Command=\"calc\" /></Target></Project>"); var vor = Directory.GetFiles(o, "*", SearchOption.AllDirectories).Length; var b = DokuPlan.Beispiel(); var alt = DokuPlan.Json(b)["seiten"]!.AsArray().Select(x => x!.ToJsonString()).ToList(); var r = DokuQuelle.Geruest(b, DokuQuelle.Suchen(o));
        Assert.Equal((2, 3, 1), r); Assert.Equal(["Quelltext", "src/A.cs", "w.py"], b.Seiten.Skip(4).Select(s => s.Titel)); Assert.All(b.Seiten.Skip(4), s => Assert.True(s.Fremd)); Assert.Null(DokuPlan.Problem(b)); Assert.Single(System.Text.RegularExpressions.Regex.Matches(b.Seiten[5].Text, "Nur A")); Assert.Equal(alt, DokuPlan.Json(b)["seiten"]!.AsArray().Take(4).Select(x => x!.ToJsonString())); Assert.Equal(vor, Directory.GetFiles(o, "*", SearchOption.AllDirectories).Length); Assert.DoesNotContain(o, DokuPlan.Json(b).ToJsonString());
    });

    [Fact(DisplayName = "T-0825c Doku: MkDocs-Ordner hin und zurück; Titel mit Sonderzeichen brechen nicht aus der YAML aus")]
    public void Ordner() => InOrdner(o =>
    {
        var b = DokuPlan.Beispiel(); b.Name = "A \"b\" ${x}: !ENV #c\\"; b.Seiten[3].Titel = "'x': [\"y\"] 😀 ä"; var bild = DokuPlan.BildNeu(b, "Foto.PNG", Png); b.Seiten[0].Text += $"\n![Punkt]({bild})\n"; foreach (var (p, k) in DokuPlan.Ordner(b, false)) { var f = Path.Combine(o, p); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, k); }
        var (c, hin) = DokuPlan.Einlesen(o); Assert.Empty(hin); Assert.Null(DokuPlan.Problem(c)); Assert.Equal(b.Name, c.Name); Assert.Equal(b.Seiten.Select(s => (s.Titel, s.Text)).Order(), c.Seiten.Where(s => !s.Datei.StartsWith("abschnitt")).Select(s => (s.Titel, s.Text)).Order()); Assert.Equal(Png, Convert.FromBase64String(Assert.Single(c.Bilder).Daten)); Assert.All(c.Seiten, s => Assert.True(s.Fremd));
        var g = DokuPlan.Ordner(b, true).ToDictionary(x => x.Pfad, x => T(x.Daten)); Assert.Contains("> [!TIP]\n> **Schneller Start**\n>\n> Mit **Strg+N**", g["docs/index.md"]); Assert.Contains("](docs/einrichtung.md)", g["README.md"]); Assert.False(g.ContainsKey("mkdocs.yml"));
    });

    [Theory(DisplayName = "T-0825c Doku: Feindliche mkdocs.yml wird abgelehnt oder bleibt wirkungslos")]
    [InlineData("docs_dir: ../../", "außerhalb")]
    [InlineData("docs_dir: 'C:/Windows'", "außerhalb")]
    [InlineData("a: &a [x]\nb: [*a, *a", "nicht lesbar")]
    [InlineData("TIEF", "verschachtelt")]
    public void Yaml(string y, string grund) => InOrdner(o => { Datei(o, "docs/index.md", "# A"); Datei(o, "mkdocs.yml", y == "TIEF" ? "a: " + new string('[', 90_000) : y); Assert.Contains(grund, Assert.Throws<InvalidDataException>(() => DokuPlan.Einlesen(o)).Message); });

    [Fact(DisplayName = "T-0825c Doku: Python-Anweisungen in mkdocs.yml, kaputte Bilder und fehlende Menüpunkte werden übergangen und gemeldet")]
    public void YamlHarmlos() => InOrdner(o => { Datei(o, "docs/index.md", "---\ntitle: x\n---\n# Anfang"); Datei(o, "docs/b.png", "kein Bild, nur Text zum Testen"); Datei(o, "mkdocs.yml", "site_name: !!python/object/apply:os.system ['calc']\nplugins: [macros]\nnav:\n  - Start: index.md\n  - Weg: ../../geheim.md\n  - https://example.org\n"); var (b, hin) = DokuPlan.Einlesen(o); Assert.Equal("# Anfang", b.Seiten.Single().Text.Trim()); Assert.Empty(b.Bilder); Assert.Equal(3, hin.Count); });

    [Fact(DisplayName = "T-0825c Doku: Die Webseite enthält Menü, Suche, Versionen und nur Verweise, die es wirklich gibt")]
    public void Web()
    {
        var b = DokuPlan.Beispiel(); b.Notiz = "GEHEIM"; b.Seiten[2].Datei = "mehr dazu/alle (neu).md"; b.Seiten[1].Text = b.Seiten[1].Text.Replace("einstellungen.md#alle-werte", "mehr%20dazu/alle%20%28neu%29.md#alle-werte"); var l = DokuExport.Web(b).ToDictionary(x => x.Pfad, x => T(x.Daten)); Assert.DoesNotContain(l.Values, t => t.Contains("GEHEIM")); Assert.Contains("versionen/1-0/index.html", l.Keys.Select(k => k.Replace("10/", "1-0/")));
        var n = 0; foreach (var (p, h) in l.Where(x => x.Key.EndsWith(".html"))) foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(h, "(?:href|src)=\"([^\"#]+)(?:#([^\"]*))?\"")) { var u = System.Net.WebUtility.HtmlDecode(m.Groups[1].Value); if (u.StartsWith("data:")) continue; var z = DokuPlan.Ziel(p, u)!.Value.Datei; Assert.True(l.ContainsKey(z), $"{p}: {u} -> {z}"); if (m.Groups[2].Length > 0) Assert.Contains($"id=\"{Uri.UnescapeDataString(m.Groups[2].Value)}\"", l[z]); n++; } Assert.True(n > 40);
        foreach (var f in new[] { "#FFFF00", "#000000", "#8A6A12", "#FF0000" }) foreach (var g in new[] { "#F4F3EF", "#22242A", "#FFFFFF" }) Assert.Matches("^#[0-9A-F]{6}$", DokuExport.Lesbar(f, g)); Assert.NotEqual("#FFFF00", DokuExport.Lesbar("#FFFF00", "#FFFFFF"));
    }

    [Fact(DisplayName = "T-0825c Doku: Das PDF hat Deckblatt, Inhalt und jede Seite; Bilder und lange Codezeilen passen hinein")]
    public void Pdf()
    {
        var b = DokuPlan.Beispiel(); b.Seiten[0].Text += $"\n![Punkt]({DokuPlan.BildNeu(b, "a.png", Png)})\n\n```\n{new string('x', 900)}\n```\n\n| {string.Join(" | ", Enumerable.Range(1, 9))} |\n|{string.Concat(Enumerable.Repeat("---|", 9))}\n| {new string('y', 200)} |\n"; var p = DokuExport.Pdf(b); Assert.StartsWith("%PDF", Encoding.Latin1.GetString(p, 0, 8)); Assert.True(PdfSharp.Pdf.IO.PdfReader.Open(new MemoryStream(p), PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import).PageCount >= 6); Assert.Throws<InvalidOperationException>(() => DokuExport.Pdf(new()));
    }

    [Fact(DisplayName = "T-0825c Doku: Auftrag von außen erzeugt eine Webseite mit Suche")]
    public void Adapter_webseite() { T0824cAdapter.Lauf("STUDIO-DOCS-01", "seiten: Start = So beginnst du; Einrichten = Lade das Programm", "index.html", s => { Assert.Contains("So beginnst du", s); Assert.Contains("einrichten.html", s); }); Assert.NotEmpty(new DokuWebseiteAdapter().Validate(new Dictionary<string, string> { ["seiten"] = "ohne Gleichzeichen" })); }
}
