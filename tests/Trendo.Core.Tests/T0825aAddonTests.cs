using System.IO.Compression;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Addon;
using Trendo.Core.PromptAction;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0825a STUDIO-ADDON-01: Kern. Blender, Godot und VS Code starten nur mit TRENDO_T0825A_ECHT, sichtbar und mit eigenem Profil.</summary>
public class T0825a_Addon(ITestOutputHelper log)
{
    const string Boese = "A\"b'\\\n${process.exit(7)}`</script>{stufen}%s Ä😀\u2028";
    static string Tmp() => Directory.CreateTempSubdirectory("trendo-ad-").FullName;
    static string? Blender => Trendo.Core.Bibliothek.ModelConverter.FindBlender();
    static string? Godot => Trendo.Core.Programs.EngineTargets.FindGodot([Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Godot")], d => Directory.Exists(d) ? Directory.GetFiles(d, "Godot*.exe") : []).Select(x => x.Exe).FirstOrDefault();
    async Task<AdProbe> Probe(AdBuch b) { var o = Tmp(); try { var r = await AddonProbe.Starten(b, o, Blender, Godot, default, p => log.WriteLine("PID " + p)); log.WriteLine(r.Wo + "\n" + r.Fehler + "\n" + string.Join("\n", r.Befehle.Select(x => $"== {x.Id} {x.Ok} {x.Text}\n{x.Nachher}"))); return r; } finally { try { Directory.Delete(o, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { log.WriteLine("Rest: " + e.Message); } } }
    static AdBuch Frei(string ziel) { var b = Addonbuch.Vorlage(ziel); foreach (var x in b.Befehle) x.Name = new string([.. Boese.Where(c => !char.IsControl(c))]); b.Autor = b.Befehle[0].Name; if (ziel != "obsidian") b.Name = b.Autor; if (ziel != "blender") b.Satz = b.Autor; b.Einstellungen.Add(new() { Id = "text", Name = b.Autor, Wert = b.Autor }); b.Einstellungen.Add(new() { Id = "art", Name = "Art", Typ = "wahl", Wahl = ["eins", "zw\"ei"], Wert = "zw\"ei" }); b.Einstellungen.Add(new() { Id = "an", Name = "An", Typ = "schalter", Wert = "ja" }); return b; }

    [Fact(DisplayName = "T-0825a STUDIO-ADDON-01 Regeln: jede Vorlage ist sauber; falsche Version, Kennung, Beschreibung, Taste, Zahl, Auswahl, Webseite und doppelte Taste werden gefunden; Passwort-Einstellung warnt; Wechsel des Programms behält Passendes")]
    public void Regeln()
    {
        foreach (var z in Addonbuch.Ziele) { var b = Addonbuch.Vorlage(z.Id); Assert.Empty(Addonbuch.Pruefen(b)); Assert.Equal(Addonbuch.Json(b).ToJsonString(), Addonbuch.Json(Addonbuch.Lesen(Addonbuch.Json(b))).ToJsonString()); Assert.True(z.Bausteine.Length >= 4); } Assert.Contains(Addonbuch.Pruefen(new()), x => x.Ansicht == "befehle");
        foreach (var (ziel, f, text) in new (string, Action<AdBuch>, string)[]
        {
            ("blender", b => b.Version = "1.0", "drei Zahlen"), ("blender", b => b.Satz += ".", "Satzzeichen"), ("blender", b => b.Satz = new string('a', 65), "64"), ("blender", b => b.Kennung = "a-b", "Unterstrich"), ("blender", b => b.Ab = "3.6.0", "ab Blender"), ("blender", b => b.Bis = "4.1.0", "neuere"), ("blender", b => b.Befehle[1].Werte["stufen"] = "abc", "Zahl"), ("blender", b => b.Befehle[1].Werte["hoehe"] = "99", "zwischen"), ("blender", b => b.Befehle[0].Taste = "T", "Taste"), ("blender", b => b.Befehle[1].Taste = "Strg+Alt+B", "vergeben"),
            ("obsidian", b => b.Kennung = "mein-plugin", "plugin"), ("obsidian", b => b.Name = "Grüße", "Umlaute"), ("vscode", b => b.Kennung = "A b", "Bindestrich"), ("vscode", b => b.Ab = "*", "kleinste"), ("vscode", b => b.Befehle[2].Werte["art"] = "schräg", "passt nicht"), ("vscode", b => b.Webseite = "javascript:x", "https"), ("godot", b => b.Befehle.Clear(), "noch nichts"), ("godot", b => b.Einstellungen[0].Wert = "x", "keine Zahl"), ("godot", b => Addonbuch.Dazu(b, "code").Code = "func x(): pass", "@tool"),
        }) { var b = Addonbuch.Vorlage(ziel); f(b); Assert.Contains(Addonbuch.Pruefen(b), x => x.Fehler && x.Text.Contains(text, StringComparison.Ordinal)); Assert.Throws<InvalidOperationException>(() => AddonCode.Paket(b)); }
        var g = Addonbuch.Vorlage("vscode"); g.Einstellungen[0].Name = "API-Key"; Assert.Contains(Addonbuch.Pruefen(g), x => !x.Fehler && x.Text.Contains("Passwörter")); Assert.Equal(["Groß oder klein schreiben"], Addonbuch.Wechsel(g, "obsidian")); Assert.Equal((3, "1.5.0", "text-helfer"), (g.Befehle.Count, g.Ab, g.Kennung));
        foreach (var f in new Action<JsonObject>[] { o => o["ziel"] = "word", o => o["befehle"]![0]!["id"] = "../x", o => o["befehle"]![0]!["baustein"] = "os.system", o => o["einstellungen"]![0]!["id"] = "datum", o => o["einstellungen"]![0]!["id"] = "a b", o => o["befehle"]![1]!["id"] = o["befehle"]![0]!["id"]!.ToString(), o => o["v"] = 2, o => o["befehle"]![0]!["code"] = new string('x', 60_001), o => o["name"] = "a\nb" }) { var o = Addonbuch.Json(Addonbuch.Vorlage("blender")); f(o); Assert.Throws<InvalidDataException>(() => Addonbuch.Lesen(o)); }
        Assert.Equal(("x", 7), AddonProbe.Ort("File \"C:\\tmp\\eigen_x.py\", line 7, in ausfuehren")); Assert.Equal(("a_b", 3), AddonProbe.Ort("at C:\\x\\eigen_a_b.js:3:9")); Assert.Null(AddonProbe.Ort("nichts"));
    }

    [Fact(DisplayName = "T-0825a STUDIO-ADDON-01 Pakete: Aufbau je Programm, gültiges JSON und XML, boshafte Namen bleiben Text (Python, JavaScript und TOML echt gelesen)")]
    public async Task Pakete()
    {
        foreach (var (z, soll) in new[] { ("blender", "blender_manifest.toml"), ("godot", "addons/raster_helfer/plugin.cfg"), ("vscode", "extension/package.json"), ("obsidian", "notiz-helfer/manifest.json") }) { using var a = new ZipArchive(new MemoryStream(AddonCode.Paket(Addonbuch.Vorlage(z)))); Assert.Contains(a.Entries, e => e.FullName == soll); Assert.All(a.Entries, e => Assert.DoesNotContain("\\", e.FullName)); }
        var v = Frei("vscode"); using (var a = new ZipArchive(new MemoryStream(AddonCode.Paket(v)))) { using var s = a.GetEntry("extension.vsixmanifest")!.Open(); Assert.Contains(System.Xml.Linq.XDocument.Load(s).Descendants(), e => e.Name.LocalName == "DisplayName" && e.Value == v.Name); } var p = JsonNode.Parse(AddonCode.Dateien(v)["package.json"])!; Assert.Equal(v.Name, p["displayName"]!.ToString()); Assert.Equal("ctrl+alt+k", p["contributes"]!["keybindings"]![0]!["key"]!.ToString());
        var o = Tmp(); try
        {
            if (Cli.Find("python") is not { } py) { Ueberspringen.Weil("Python fehlt."); return; } var b = Frei("blender"); var d = AddonCode.Dateien(b); EwDateien.Ordner(o, new Dictionary<string, string> { ["a.py"] = d["__init__.py"], ["m.toml"] = d["blender_manifest.toml"], ["name.txt"] = b.Name, ["t.py"] = "import ast,tomllib,sys\nn=open('name.txt',encoding='utf-8').read()\nassert tomllib.load(open('m.toml','rb'))['name']==n\nb=ast.parse(open('a.py',encoding='utf-8').read())\nl=[s.value.value for c in b.body if isinstance(c,ast.ClassDef) for s in c.body if isinstance(s,ast.Assign) and s.targets[0].id=='bl_label']\nassert l==[n]*5,l\nprint('gut')\n" });
            var r = await EwProzess.Lauf(py, ["-I", "t.py"], o, TimeSpan.FromSeconds(60), default); Assert.True(r.Aus.Trim() == "gut", r.Alles);
        }
        finally { Directory.Delete(o, true); }
    }

    [Fact(DisplayName = "T-0825a STUDIO-ADDON-01 Obsidian: jeder Befehl läuft in Node gegen die nachgebaute Schnittstelle, auch mit boshaften Namen und Texten; eigener Code meldet Befehl und Zeile")]
    public async Task Obsidian()
    {
        if (Cli.Find("node") is null) { Ueberspringen.Weil("Node.js fehlt."); return; } var b = Frei("obsidian"); b.Befehle[1].Werte["text"] = Boese + "{datei}"; var r = await Probe(b); Assert.True(r.Ok, r.Fehler); Assert.Equal("- [ ] birne gelb\n- [ ] Apfel rot\n- [ ] birne gelb\n- [ ] Ärmel blau", r.Befehle[0].Nachher); Assert.Equal(Boese + "Einkauf", r.Befehle[1].Nachher); Assert.Equal("Apfel rot\nÄrmel blau\nbirne gelb", r.Befehle[2].Nachher); Assert.Equal("8 Wörter, 42 Zeichen", r.Befehle[3].Text); Assert.False(r.Befehle[3].Geaendert);
        var c = Addonbuch.Vorlage("obsidian"); var x = Addonbuch.Dazu(c, "code", "Zeilen zählen"); r = await Probe(c); Assert.Equal("4 Zeilen", r.Befehle[^1].Text); x.Code = "module.exports = async () => {\n  kaputt();\n};\n"; r = await Probe(c); Assert.False(r.Ok); Assert.Contains("kaputt", r.Befehle[^1].Text); x.Code = "module.exports = {{{"; r = await Probe(c); Assert.False(r.Ok); Assert.Contains("SyntaxError", r.Fehler);
    }

    static string? Echt(string? programm) => Environment.GetEnvironmentVariable("TRENDO_T0825A_ECHT") is not { Length: > 0 } ? "Echter Programmstart nur mit TRENDO_T0825A_ECHT." : programm is null ? "Das Programm ist nicht installiert." : null;

    [Fact(DisplayName = "T-0825a STUDIO-ADDON-01 ECHT Blender: Paket im eigenen Fenster mit eigenem Profil installiert, Boden, Treppe, Reihe und Nummern stimmen, boshafte Namen schaden nicht, eigener Code meldet die Zeile (nur mit TRENDO_T0825A_ECHT)")]
    public async Task EchtBlender()
    {
        if (Echt(Blender) is { } w) { Ueberspringen.Weil(w); return; } var b = Frei("blender"); b.Name = "Szene \"1\" 'x' </b>"; var x = Addonbuch.Dazu(b, "code", "Kaputt"); x.Code = "import bpy\n\n\ndef ausfuehren(context, einstellung):\n    wert = einstellung(\"stufen\")\n    return wert.gibtsnicht\n"; var r = await Probe(b); Assert.True(r.Fehler.Length == 0, r.Fehler); Assert.Equal(5, r.Befehle.Count);
        Assert.All(r.Befehle[..4], y => Assert.True(y.Ok && y.Geaendert, y.Id + y.Text)); Assert.Equal("Kiste A (0, 0, 0.5) 8 Punkte\nKiste B (2, 0, 0.5) 8 Punkte\nKiste C (4, 0, 0.5) 8 Punkte", r.Befehle[0].Nachher); Assert.Contains("Treppe (0, 0, 0) 36 Punkte", r.Befehle[1].Nachher); Assert.Contains("(4.8, 0, 1.5)", r.Befehle[2].Nachher); Assert.Contains("Teil_03", r.Befehle[3].Nachher); Assert.False(r.Befehle[4].Ok); Assert.Equal((x.Id, 6), AddonProbe.Ort(r.Befehle[4].Text));
    }

    [Fact(DisplayName = "T-0825a STUDIO-ADDON-01 ECHT Godot: Add-on im eigenen Editorfenster eingeschaltet, Raster, Reihe, Nummern und Zählen stimmen, eigener Code läuft (nur mit TRENDO_T0825A_ECHT)")]
    public async Task EchtGodot()
    {
        if (Echt(Godot) is { } w) { Ueberspringen.Weil(w); return; } var b = Frei("godot"); for (var i = 0; i < b.Befehle.Count; i++) b.Befehle[i].Name += i; Addonbuch.Dazu(b, "code", "Eigener"); var r = await Probe(b); Assert.True(r.Ok, r.Fehler);
        Assert.Contains("A (16", r.Befehle[0].Nachher); Assert.Contains("B (112", r.Befehle[0].Nachher); Assert.Contains("C (141", r.Befehle[1].Nachher); Assert.Contains("Teil_03", r.Befehle[2].Nachher); Assert.Equal("4 × Node2D", r.Befehle[3].Text); Assert.Equal("3 Knoten ausgewählt", r.Befehle[4].Text);
    }

    [Fact(DisplayName = "T-0825a STUDIO-ADDON-01 ECHT VS Code: VSIX in ein eigenes Profil installiert, Einfügen, Sortieren, Schreibweise und Zählen stimmen, eigener Code meldet die Zeile (nur mit TRENDO_T0825A_ECHT)")]
    public async Task EchtVsCode()
    {
        var b = Frei("vscode"); if (Echt(AddonProbe.Fehlt(b, null, null) is null ? "da" : null) is { } w) { Ueberspringen.Weil(w); return; } var x = Addonbuch.Dazu(b, "code", "Kaputt"); x.Code = "module.exports = async (vscode) => {\n  return vscode.gibts.nicht;\n};\n"; var r = await Probe(b); Assert.True(r.Fehler.Length == 0, r.Fehler);
        Assert.Matches(@"^Untitled-\d+, Erika Muster, \d\d\.\d\d\.\d{4}\n\z", r.Befehle[0].Nachher); Assert.Equal("Apfel rot\nÄrmel blau\nbirne gelb", r.Befehle[1].Nachher); Assert.StartsWith("BIRNE GELB\nAPFEL", r.Befehle[2].Nachher); Assert.Equal("8 Wörter, 42 Zeichen", r.Befehle[3].Text); Assert.False(r.Befehle[4].Ok); Assert.Equal((x.Id, 2), AddonProbe.Ort(r.Befehle[4].Text));
    }

    [Fact(DisplayName = "T-0825a STUDIO-ADDON-01 Auftrag: aus Name und Rasterweite wird ein Godot-Skript; falsche Angaben werden abgelehnt")]
    public void Adapter()
    {
        var text = ""; T0824cAdapter.Lauf("STUDIO-ADDON-01", "name: Mein Raster\nraster: 32", "mein_raster.gd", s => text = s); Assert.Contains("@tool", text); Assert.Contains("\"rasterweite\": 32.0", text); var a = new AddonAdapter(); foreach (var (k, v) in new[] { ("raster", "0"), ("raster", "viel"), ("name", new string('x', 61)) }) Assert.NotEmpty(a.Validate(new Dictionary<string, string> { [k] = v }));
    }
}
