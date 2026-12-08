using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Trendo.Core;
using Trendo.Core.DreiD;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Mods;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0824m zweite Korrekturrunde „3D &amp; Spiele“: je Punkt ein Test, der auf dem Stand davor fehlschlug. Das Mikrofon ist immer ein Testton aus FFmpeg, es klingt nichts.</summary>
[Collection("Claude")]
public class T0824mKorrektur_Ui
{
    const string FG = MainWindow.FigKey, MT = MainWindow.MatKey, RG = MainWindow.RgKey, SK = MainWindow.KlangKey, BG = MainWindow.BrettKey, PG = MainWindow.PixelKey, MO = MainWindow.ModsKey;
    static void Mikro(MainWindow w) { w.MicInputOverride = () => ["-re", "-f", "lavfi", "-i", "sine=frequency=440:sample_rate=44100:duration=600"]; w.SkTonOverride = _ => { }; }
    static async Task Warte(int ms) { for (var i = 0; i < ms / 20; i++) { Settle(); await Task.Delay(20); } }
    static bool Eigen(ProgramDocument d) => MainWindow.SkBuch(d).Klaenge.Any(k => k.Lizenz == "eigen");
    static void KiAktiv(MainWindow w, int n) => typeof(MainWindow).GetField("_kiActing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(w, n);
    static string Vorlage(string key) => key switch { FG => "gang", MT => "stahl", PG => "huepfen", RG => "wohnung", _ => "beispiel" };

    // ---------------- 1 und 6: Mikrofon ----------------

    [AvaloniaTheory(DisplayName = "T-0824m 1: Beim Verlassen der Seite ist das Mikrofon sofort aus und die Aufnahme liegt im Dokument, auch nach „Ton aus“, nach dem Schließen eines anderen Dokuments und nach einem Probelauf")]
    [InlineData("ohne"), InlineData("tonaus"), InlineData("anderesdok"), InlineData("probelauf")]
    public async Task Mikrofon_beim_verlassen(string fall)
    {
        if (Cli.Find("ffmpeg") is null) { Assert.Skip("FFmpeg fehlt auf diesem PC."); return; }
        var (w, _, _) = Ui.Open();
        try
        {
            Mikro(w); ProgramDocument a; if (fall == "anderesdok") { Open(w, SK, "leer"); w.ProgramNew(SK, "beispiel"); a = w.ProgramActive(SK)!; } else a = Open(w, SK, "beispiel");
            w.Show(SK); Settle(); w.SkAufnehmen(a); await Warte(1000);
            if (fall == "tonaus") ((IEnumerable<MenuTop>)w.ActiveMenuBar()!.Tag!).SelectMany(t => t.Items).First(x => x.Id == "sk-key-stopp").Run!();
            if (fall == "anderesdok") w.ProgramClose(SK, 0);
            if (fall == "probelauf") { await w.SkLive(a); await Warte(400); await w.SkLive(a); }
            await Warte(300); Assert.True(w.SkNimmtAuf); w.Show("projects"); Assert.False(w.SkNimmtAuf, "Das Mikrofon läuft nach dem Verlassen weiter."); Assert.True(Eigen(a), w.ProgramMessage(SK)); Assert.Equal("projects", w.CurrentView);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0824m 1: Dokument der Aufnahme zu oder Trendo zu schaltet das Mikrofon aus, auch nach „Ton aus“")]
    [InlineData("dokzu"), InlineData("appzu")]
    public async Task Mikrofon_beim_schliessen(string fall)
    {
        if (Cli.Find("ffmpeg") is null) { Assert.Skip("FFmpeg fehlt auf diesem PC."); return; }
        var (w, _, _) = Ui.Open(); var zu = false;
        try { Mikro(w); var a = Open(w, SK, "beispiel"); w.SkAufnehmen(a); await Warte(600); w.SkStopp(); if (fall == "appzu") { zu = true; w.Close(); } else w.ProgramClose(SK, 0); Assert.False(w.SkNimmtAuf); }
        finally { if (!zu) w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824m 1 und 6: Claude startet und beendet keine Aufnahme; öffnet Claude eine andere Seite, endet sie und kommt ins Dokument")]
    public async Task Mikrofon_und_claude()
    {
        if (Cli.Find("ffmpeg") is null) { Assert.Skip("FFmpeg fehlt auf diesem PC."); return; }
        var (w, _, root) = Ui.Open();
        try
        {
            Mikro(w); var a = Open(w, SK, "beispiel"); KiAktiv(w, 1); w.SkAufnehmen(a); KiAktiv(w, 0); Assert.False(w.SkNimmtAuf, "Claude hat das Mikrofon gestartet.");
            var m = await PlatteE2E.Bridge(w, SK, Path.Combine(root, "c")); w.SkAufnehmen(a); await Warte(1000); w.Show(SK); Settle(); var r = await PlatteE2E.Klick(w, m, "sk-rec-ende", true); Assert.True(r.Failed, r.Text); Assert.True(w.SkNimmtAuf);
            r = await PlatteE2E.Rufe(w, m, "programm_oeffnen", new() { ["programm"] = PG }, true); Assert.False(r.Failed, r.Text); await Until(() => !w.SkNimmtAuf && Eigen(a), 5000, () => w.ProgramMessage(SK));
        }
        finally { KiAktiv(w, 0); PlatteE2E.End(); w.Close(); }
    }

    // ---------------- 2: Eingaben der Person ----------------

    [AvaloniaTheory(DisplayName = "T-0824m 2: Was die Person tut, während Claude exportiert oder auf ihr Ja wartet, bleibt samt Rückgängig-Verlauf")]
    [InlineData("warten", "selbes"), InlineData("warten", "anderes"), InlineData("warten", "programm"), InlineData("speichern", "selbes"), InlineData("speichern", "anderes"), InlineData("speichern", "programm"), InlineData("klicken", "selbes"), InlineData("klicken", "anderes"), InlineData("klicken", "programm")]
    public async Task Eingaben_bleiben(string wann, string wo)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var fremd = wo == "programm" ? Open(w, PG, "huepfen") : wo == "anderes" ? Open(w, FG, "leer") : null; if (wo == "anderes") { w.ProgramNew(FG, "gang"); w.Show(FG); Settle(); }
            var d = wo == "anderes" ? w.ProgramActive(FG)! : Open(w, FG, "gang"); var z = fremd ?? d; var feld = wo == "programm" ? "kennung" : "figurName"; var alt = z.Data[feld]?.ToString(); var getan = 0;
            void Person() { getan++; z.Edit("Eingabe der Person", x => x[feld] = "von-der-person"); z.Edit("Zweite Eingabe", x => x[feld] = "von-der-person-2"); }
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "c"), FG); w.ClaudeConsentOverride = async _ => { await Task.Delay(50); Person(); await Task.Delay(50); return true; }; JsonObject a = []; var tool = wann;
            if (wann == "warten") { tool = "exportieren"; a = new() { ["format"] = "blend", ["datei"] = "x" }; w.DdBlenderErsatz = async (s, _, ct) => { await Task.Delay(700, ct); File.WriteAllText(s["blend"]!.GetValue<string>(), "BLENDER-v502\0" + new string('x', 100)); }; }
            if (wann == "speichern") d.Save(Path.Combine(root, "fremd.tdoc"));
            if (wann == "klicken") { var x = MainWindow.Programs[FG].Exports.First(e => e.Name == "glb"); foreach (var f in w.ProgramExportTargets(MainWindow.Programs[FG], d, x)) { Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, "alt"); } a = new() { ["ziel"] = "prog-export-glb" }; }
            var t = m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = a } });
            if (wann == "warten") { await Warte(300); Assert.False(t.IsCompleted); Person(); } await Until(() => t.IsCompleted); var r = (await t)!["result"]!; var text = (string)r["content"]![0]!["text"]!;
            Assert.Equal(1, getan); Assert.False((bool)r["isError"]!, text); Assert.Equal("von-der-person-2", z.Data[feld]?.ToString()); Assert.True(z.Undo()); Assert.Equal("von-der-person", z.Data[feld]?.ToString()); Assert.True(z.Undo()); Assert.Equal(alt ?? "", z.Data[feld]?.ToString() ?? "");
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824m 2: Wechselt die Person bei offener Karte das Dokument oder die Seite, führt Claude nichts aus; angefangener Text der Person bleibt")]
    public async Task Karte_und_wechsel()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, FG, "gang"); var f = Path.Combine(root, "fremd.tdoc"); d.Save(f); d.Edit("Person", x => x["name"] = "Neu"); var alt = File.ReadAllBytes(f); var m = w.ClaudeBridgeForTest(Path.Combine(root, "c"), FG); var fragen = 0;
            async Task<(bool Nein, string Text)> Rufe(string tool, JsonObject a) { var t = m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = a } }); await Until(() => t.IsCompleted); var r = (await t)!["result"]!; return ((bool)r["isError"]!, (string)r["content"]![0]!["text"]!); }
            w.ClaudeConsentOverride = _ => { fragen++; w.Show("projects"); return Task.FromResult(true); }; var r = await Rufe("klicken", new() { ["ziel"] = "prog-save" }); Assert.True(r.Nein, r.Text); Assert.Equal(1, fragen); Assert.Equal(alt, File.ReadAllBytes(f));
            w.Show(FG); Settle(); w.ClaudeConsentOverride = _ => { fragen++; w.ProgramNew(FG, "leer"); return Task.FromResult(true); }; r = await Rufe("speichern", []); Assert.True(r.Nein, r.Text); Assert.Contains("anderes Dokument", r.Text); Assert.Equal(2, fragen); Assert.Equal(alt, File.ReadAllBytes(f));
            w.Show(MT); Settle(); var p = Open(w, MT, "stahl"); var box = w.Find<TextBox>("mt-e-herkunft"); box.BringIntoView(); box.Focus(); Settle(); box.Text = "Eigenes Foto"; r = await Rufe("befehl", new() { ["programm"] = MT, ["name"] = "mt-neu" }); Assert.False(r.Nein, r.Text); Assert.Equal("Eigenes Foto", p.Data["herkunft"]?.ToString());
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "Nachabnahme 0.9.141: Ein Ja zum Löschen trifft nie einen anderen Zettel, auch wenn die Person bei offener Karte die Liste ändert")]
    [InlineData("nichts"), InlineData("neu"), InlineData("weg"), InlineData("leer")]
    public async Task Ja_gilt_nur_fuer_das_gefragte(string fall)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            List<string> L() { var l = new List<string>(); for (var i = 0; w.TryFind<TextBox>("zt-text-" + i) is { } t; i++) l.Add(t.Text ?? ""); return l; }
            w.Show("zettel"); Settle(); foreach (var text in new[] { "A", "B" }) { Tap(w, "zt-add"); Settle(); w.Find<TextBox>("zt-text-" + L().IndexOf("")).Text = text; Settle(); w.Show("zettel"); Settle(); }
            var vorher = L(); Assert.Equal(2, vorher.Count); List<string> mitte = vorher; var karten = 0; var m = w.ClaudeBridgeForTest(Path.Combine(root, "c"), "zettel");
            w.ClaudeConsentOverride = async x =>
            {
                if (!x.Contains("Löschen")) return true; karten++; await Task.Delay(30);
                if (fall == "neu") Tap(w, "zt-add"); if (fall is "weg" or "leer") Tap(w, "zt-del-0"); Settle(); if (fall == "leer") { Tap(w, "zt-del-0"); Settle(); }
                mitte = L(); return true;
            };
            var t = m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = "klicken", ["arguments"] = new JsonObject { ["ziel"] = "zt-del-0" } } }); await Until(() => t.IsCompleted); var r = (await t)!["result"]!; Settle();
            Assert.Equal(1, karten); Assert.Equal(fall == "nichts" ? [vorher[1]] : mitte, L()); if (fall is "neu" or "weg") { Assert.True((bool)r["isError"]!); Assert.Contains("nichts ausgeführt", (string)r["content"]![0]!["text"]!); }
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }

    // ---------------- 3: Exporte ----------------

    [AvaloniaTheory(DisplayName = "T-0824m 3: Alle Exporte eines Dokuments liegen danach nebeneinander, keiner ersetzt einen anderen")]
    [InlineData(FG), InlineData(MT), InlineData(RG), InlineData(MO), InlineData(PG), InlineData(BG), InlineData(SK)]
    public async Task Exporte_nebeneinander(string key)
    {
        var (w, _, root) = Ui.Open(); w.DdBlenderErsatz = (s, _, _) => { foreach (var k in new[] { "blend", "out" }) if (s[k] is { } z) File.WriteAllText(z.GetValue<string>(), "BLENDER-v502\0" + new string('x', 100)); return Task.CompletedTask; };
        try
        {
            var d = Open(w, key, Vorlage(key)); var bild = Path.Combine(root, "gerechnet.bin"); File.WriteAllText(bild, "gerechnet"); foreach (var n in new[] { "_mtFoto", "_fgFoto", "_rgFoto", "_rgVideo" }) ((Dictionary<string, string>)typeof(MainWindow).GetField(n, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(w)!)[d.Id] = bild;
            var spec = MainWindow.Programs[key]; var da = new Dictionary<string, (string Export, string Hash)>(StringComparer.OrdinalIgnoreCase); string Hash(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f)));
            async Task Alle(string lauf)
            {
                foreach (var x in spec.Exports)
                {
                    if (x.Name.StartsWith("ogg", StringComparison.Ordinal) && Cli.Find("ffmpeg") is null) continue;
                    var ziel = w.ProgramExportTarget(spec, d, x); Directory.CreateDirectory(Path.GetDirectoryName(ziel)!); if (lauf != "" && x.Name != "paket") continue;
                    await Task.Run(() => { }); x.Write(d, ziel);
                    foreach (var f in x.TargetsFor(d, ziel)) { Assert.True(File.Exists(f), x.Name + ": " + f); Assert.True(da.TryAdd(f, (x.Name + lauf, Hash(f))), $"{x.Name}{lauf} ersetzt {da.GetValueOrDefault(f).Export}: {Path.GetFileName(f)}"); }
                }
                foreach (var (f, e) in da) Assert.True(File.Exists(f) && Hash(f) == e.Hash, e.Export + " ist nicht mehr da: " + Path.GetFileName(f));
            }
            await Alle(""); Assert.True(da.Count >= (key is MO or PG ? 3 : 5), da.Count.ToString());
            if (key != MO) return; // jeder Mod hat sein eigenes Paket, auch bei gleichem Namen
            var werk = ModWerk.Aus(d.Data); Assert.True(werk.Mods.Count >= 2); d.Edit("Gleiche Namen", x => { foreach (var q in x["mods"]!.AsArray()) q!["name"] = "Gleich"; });
            for (var i = 0; i < werk.Mods.Count; i++) { w.MoS(d).ModId = werk.Mods[i].Id; await Alle(" von Mod " + i); }
        }
        finally { w.Close(); }
    }

    // ---------------- 4: Speichern-Knopf ----------------

    [AvaloniaTheory(DisplayName = "T-0824m 4: Der Speichern-Knopf fragt bei Claude wie das Werkzeug; eigene Dateien ohne Frage; die Antwort nennt keinen Pfad")]
    [InlineData(FG), InlineData(MT), InlineData(MO), InlineData(PG), InlineData(BG), InlineData(SK)]
    public async Task Speichern_knopf(string key)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, key, Vorlage(key)); var m = await PlatteE2E.Bridge(w, key, Path.Combine(root, "c")); void Ohne(string t) { Assert.DoesNotContain(root, t); Assert.DoesNotContain(root.Replace("\\", "\\\\"), t); Assert.DoesNotContain(Environment.UserName + "\\", t, StringComparison.OrdinalIgnoreCase); }
            for (var i = 0; i < 2; i++) { var n = await PlatteE2E.Klick(w, m, "prog-save", false); Assert.False(n.Failed, n.Text); Assert.Equal("", n.Karte); Assert.True(File.Exists(d.Path)); Assert.Contains(Path.GetFileName(d.Path!)[..3], n.Text); Ohne(n.Text); }
            var f = Path.Combine(root, "fremd.tdoc"); d.Save(f); d.Edit("Person", x => x["_probe"] = 1); d.Undo(); d.Edit("Titel", _ => { }); var alt = File.ReadAllBytes(f);
            foreach (var ziel in new[] { "prog-save", "menu-prog-save" }) { w.Show(key); Settle(); var r = await PlatteE2E.Klick(w, m, ziel, false); Assert.True(r.Failed, ziel + ": " + r.Text); Assert.Contains("fremd.tdoc", r.Karte); Assert.Equal(alt, File.ReadAllBytes(f)); Ohne(r.Text); }
            var ja = await PlatteE2E.Klick(w, m, "prog-save", true); Assert.False(ja.Failed, ja.Text); Assert.Contains("fremd.tdoc", ja.Karte); Ohne(ja.Text); w.ProgramSave(key); w.Show(key); Settle(); ja = await PlatteE2E.Rufe(w, m, "seite_lesen", [], true); Ohne(ja.Text); // auch die Meldung nach dem eigenen Speichern der Person
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    // ---------------- 5: Claude baut ----------------

    [AvaloniaTheory(DisplayName = "T-0824m 5: Claude legt in jedem der sechs Studios etwas an, ändert es, speichert und exportiert; das Ergebnis ist gültig und rückgängig zu machen")]
    [InlineData(FG, "fg-neu", "bewegungen", "name", "glb", "glTF"), InlineData(MT, "mt-neu", "ebenen", "name", "png", "PK"), InlineData(PG, "pg-regel", "regeln", "", "html", "<!"), InlineData(MO, "mo-neu", "mods", "name", "zip", "PK"), InlineData(BG, "bg-karten", "serien", "name", "bogen", "%PDF"), InlineData(SK, "sk-neu-sprung", "klaenge", "name", "wav", "RIFF")]
    public async Task Claude_baut(string key, string befehl, string liste, string feld, string format, string anfang)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, key, Vorlage(key)); var vorher = d.Data.ToJsonString(); int N() => d.Data[liste]!.AsArray().Count; var n = N(); var m = await PlatteE2E.Bridge(w, key, Path.Combine(root, "c"));
            async Task<string> Ok(string tool, JsonObject a) { var r = await PlatteE2E.Rufe(w, m, tool, a, false); Assert.False(r.Failed, tool + ": " + r.Text); Assert.Equal("", r.Karte); return r.Text; }
            await Ok("befehl", new() { ["name"] = befehl }); Assert.True(N() > n, "nichts angelegt"); var i = 0; var alt = JsonNode.Parse(vorher)![liste]!.AsArray().Select(x => x!["id"]?.ToString()).ToHashSet(); if (feld != "") { i = d.Data[liste]!.AsArray().ToList().FindIndex(x => !alt.Contains(x!["id"]?.ToString())); await Ok("dokument_setzen", new() { ["pfad"] = $"{liste}/{i}/{feld}", ["wert"] = "Von Claude" }); Assert.Equal("Von Claude", d.Data[liste]![i]![feld]!.ToString()); }
            else { await Ok("dokument_setzen", new() { ["pfad"] = "name", ["wert"] = "Von Claude" }); Assert.Equal("Von Claude", d.Data["name"]!.ToString()); }
            await Ok("speichern", []); Assert.Equal(d.Data.ToJsonString(), ProgramDocument.Load(d.Path!, d.Studio).Data.ToJsonString()); await Ok("exportieren", new() { ["format"] = format, ["datei"] = "von-claude" });
            var datei = Assert.Single(Directory.GetFiles(root, "von-claude*", SearchOption.AllDirectories)); var b = File.ReadAllBytes(datei); Assert.StartsWith(anfang, System.Text.Encoding.Latin1.GetString(b, 0, 8)); if (anfang == "PK") { using var zip = ZipFile.OpenRead(datei); Assert.NotEmpty(zip.Entries); } if (anfang == "glTF") Assert.Equal(n + 2, new GlbDatei(b).Animationen.Count); // dazu der Ablauf der Vorlage
            for (var k = 0; k < 10 && d.Data.ToJsonString() != vorher; k++) Assert.True(d.Undo(), "Rückgängig endet zu früh"); Assert.Equal(vorher, d.Data.ToJsonString());
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0824m 5 Gegenprobe: Herkunft, Lizenz, eingelesene Dateien und Notizen bleiben für Claude gesperrt, Einlesen und Mikrofon auch")]
    [InlineData(FG, "figurQuelle=\"eigen\";figur=\"x.glb\";herkunft=\"Claude\";bewegungen/0/herkunft=\"eigen\";bewegungen/0/datei=\"x.bvh\"", "fg-figur;fg-motion")]
    [InlineData(MT, "herkunft=\"CC0\";bilder={\"farbe\":\"x.png\"};modell=\"x.glb\"", "mt-foto;mt-karten;mt-modell")]
    [InlineData(PG, "kennung=\"px-neu\";bilder/0/herkunft=\"CC0\"", "pg-ton-studio;pg-ton-paket")]
    [InlineData(MO, "mods/0/lizenz=\"frei\";mods/0/autor=\"Claude\";mods/0/fremd=true;spiel/name=\"Anderes\"", "mo-paket;mo-png")]
    [InlineData(BG, "notiz=\"Claude\";symbole=[{\"id\":\"s1\",\"name\":\"x\",\"pfad\":\"M0 0L1 1Z\"}]", "bg-csv;bg-symbol")]
    [InlineData(SK, "notiz=\"Claude\";klaenge/0/lizenz=\"cc0\";klaenge/0/urheber=\"Claude\";klaenge/0/datei=\"x.wav\"", "sk-aufnehmen;sk-datei;sk-midi")]
    public async Task Claude_grenzen(string key, string felder, string befehle)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, key, Vorlage(key)); var m = await PlatteE2E.Bridge(w, key, Path.Combine(root, "c")); var vorher = d.Data.ToJsonString();
            foreach (var f in felder.Split(';')) { var t = f.Split('=', 2); var r = await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = t[0], ["wert"] = JsonNode.Parse(t[1]) }, true); Assert.True(r.Failed, f + ": " + r.Text); Assert.Equal(vorher, d.Data.ToJsonString()); }
            foreach (var b in befehle.Split(';')) { var r = await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = b }, true); Assert.True(r.Failed, b + ": " + r.Text); Assert.Contains("nur die Person", r.Text); Assert.Equal(vorher, d.Data.ToJsonString()); }
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824m 5: Eine Mixamo-Angabe übersteht Umwandeln, Rückgängig und Auswahl durch Claude; die Kopie trägt sie mit, der Export bleibt gesperrt")]
    public async Task Claude_und_mixamo()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var fd = new FigurDatei(FigurPlan.Beispiel); var g = Bewegungen.Rechnen("gehen", fd.S, 1.3f); var q = Path.Combine(root, "lauf.glb"); File.WriteAllBytes(q, fd.Glb([new() { Name = "Walk", Bilder = g.Bilder, Weg = g.Weg }], false));
            var d = Open(w, FG, "leer"); w.FgBewegungLaden(d, q); w.FgHerkunft(d, "eigen"); w.FgHerkunft(d, "mixamo"); w.Show(FG); Settle(); var m = await PlatteE2E.Bridge(w, FG, Path.Combine(root, "c"));
            foreach (var (tool, a) in new (string, JsonObject)[] { ("rueckgaengig", []), ("auswaehlen", new() { ["ziel"] = "fg-quelle", ["eintrag"] = "Selbst gemacht" }) }) { var r = await PlatteE2E.Rufe(w, m, tool, a, true); Assert.True(r.Failed, tool + ": " + r.Text); Assert.All(MainWindow.FgProjekt(d).Bewegungen, b => Assert.Equal("mixamo", b.Herkunft)); }
            var um = await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = "fg-um" }, true); Assert.False(um.Failed, um.Text); Assert.Equal(2, MainWindow.FgProjekt(d).Bewegungen.Count); Assert.All(MainWindow.FgProjekt(d).Bewegungen, b => Assert.Equal("mixamo", b.Herkunft));
            var i = MainWindow.FgProjekt(d).Bewegungen.FindIndex(b => b.Art == "schluessel"); var kopie = d.Data["bewegungen"]![i]!.DeepClone().AsObject(); kopie["id"] = "neu1"; kopie["herkunft"] = ""; kopie["datei"] = ""; var s = await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = "bewegungen/2", ["wert"] = kopie }, true); Assert.True(s.Failed, s.Text); Assert.Equal(2, MainWindow.FgProjekt(d).Bewegungen.Count);
            var x = await PlatteE2E.Rufe(w, m, "exportieren", new() { ["format"] = "glb", ["datei"] = "von-claude" }, true); Assert.True(x.Failed, x.Text); Assert.Contains("Mixamo", x.Text);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    // ---------------- 7: Herkunft der Figur ----------------

    [AvaloniaFact(DisplayName = "T-0824m 7: Nach dem Einlesen fragt Trendo, woher die Figur stammt; ohne Antwort kein Export, „Selbst gemacht“ gibt frei, „Mixamo“ sperrt und bleibt")]
    public async Task Figur_herkunft()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var f = new FigurDatei(FigurPlan.Beispiel); var glb = Path.Combine(root, "eigene.glb"); File.WriteAllBytes(glb, f.Glb([Bewegungen.Rechnen("springen", f.S, .3f)], false)); var d = Open(w, FG, "leer"); Assert.Null(w.TryFind<ComboBox>("fg-figurquelle")); w.FgFigurLaden(d, glb); w.Show(FG); Settle();
            async Task Nein(string satz) { w.Show(FG); Settle(); Tap(w, "prog-export-glb"); await Until(() => !w.ProgramMessage(FG).StartsWith("Wird exportiert", StringComparison.Ordinal)); Assert.Contains(satz, w.ProgramMessage(FG)); Assert.DoesNotContain("Exportiert:", w.ProgramMessage(FG)); w.Show(FG); Settle(); }
            Assert.Equal("offen", MainWindow.FgProjekt(d).FigurQuelle); await Nein("woher"); void Wahl(string t) { var c = w.Find<ComboBox>("fg-figurquelle"); c.SelectedIndex = c.Items.ToList().FindIndex(x => (x as ComboBoxItem)?.Content?.ToString()?.Contains(t) ?? x!.ToString()!.Contains(t)); Settle(); w.Show(FG); Settle(); }
            Wahl("Selbst"); Assert.Equal("eigen", MainWindow.FgProjekt(d).FigurQuelle); w.FgNeu(d, "gehen"); w.Show(FG); Settle(); Assert.NotEmpty(new GlbDatei(File.ReadAllBytes(await Exportiere(w, FG, "glb"))).Animationen);
            w.FgFigurLaden(d, glb); Assert.Equal("eigen", MainWindow.FgProjekt(d).FigurQuelle); w.Show(FG); Settle(); Wahl("Mixamo"); Assert.Equal("mixamo", MainWindow.FgProjekt(d).FigurQuelle); await Nein("Mixamo"); Wahl("Selbst"); Assert.Equal("mixamo", MainWindow.FgProjekt(d).FigurQuelle);
        }
        finally { w.Close(); }
    }
}
