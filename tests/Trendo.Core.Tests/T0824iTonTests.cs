using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.DreiD;
using Trendo.Core.Media;
using Trendo.Core.Spiele.Klang;
using Trendo.Core.Spiele.Mods;
using Trendo.Core.Spiele.Pixel;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0824i: Ton in „Pixel-Spiele“. Nichts klingt hörbar: geprüft werden die Werte, die eine Ersatz-Ausgabe bekommt.</summary>
public class T0824iTonTests(Xunit.Abstractions.ITestOutputHelper log)
{
    static readonly Lazy<Dictionary<string, byte[]>> Paket = new(() => SpielklangPaket.Dateien(SpielKlang.BeispielBuch(), "Beispiel"));
    static byte[] Zip(IReadOnlyDictionary<string, byte[]> d) { using var t = TempDir.Create("trendo-ui-"); var f = Path.Combine(t.Path, "p.zip"); SpielklangPaket.Zip(d, f); return File.ReadAllBytes(f); }
    static PixelSpiel Huepfen() => PixelVorlagen.Neu("huepfen", "t");

    [Fact(DisplayName = "T-0824i TON Neues Spiel klingt ohne Einrichtung: acht eigene Klänge, hörbar, kurz, immer gleich; altes Spiel ohne Tondaten bleibt lesbar")]
    public void Standard()
    {
        var s = Huepfen(); Assert.Null(s.Problem()); var d = s.Ton.Daten(); Assert.Equal(8, d.Length); Assert.All(d, v => Assert.Single(v)); Assert.Equal(8, d.Select(v => v[0]).Distinct().Count());
        foreach (var v in d) { var b = Convert.FromBase64String(v[0]); var spitze = 0; for (var i = 0; i < b.Length; i += 2) spitze = Math.Max(spitze, Math.Abs((int)BitConverter.ToInt16(b, i))); Assert.InRange(spitze, 1500, 32000); Assert.InRange(b.Length / 2, 500, PixelTon.MaxWerte); }
        Assert.Equal(d.SelectMany(x => x), new PixelTon().Daten().SelectMany(x => x));
        var j = s.Json(); j.Remove("ton"); var alt = PixelSpiel.Aus(j); Assert.Null(alt.Problem()); Assert.Equal(8, alt.Ton.Daten().Length); Assert.Equal(s.SpielSumme(), alt.SpielSumme());
    }

    [Fact(DisplayName = "T-0824i TON Übernahme aus Projekt und Paket: sinnvoll vorbelegt, ersetzt nie, doppelt einlesen legt nichts doppelt an, Dauerklang und Musik bleiben draußen und werden genannt")]
    public void Uebernahme()
    {
        foreach (var v in new[] { PixelTon.AusBuch(SpielKlang.BeispielBuch()), PixelTon.AusPaket(Zip(Paket.Value)) })
        {
            var s = Huepfen(); s.Ton.Zuordnung["treffer"] = PixelTon.Stumm; var belegt = s.Ton.Dazu(v); Assert.Null(s.Problem());
            Assert.Equal("Sprung", s.Ton.Klang("sprung")!.Name); Assert.Equal("Münze", s.Ton.Klang("sammeln")!.Name); Assert.Equal(PixelTon.Stumm, s.Ton.Zuordnung["treffer"]); Assert.Equal(["Sprung", "Münze oder Gegenstand eingesammelt"], belegt);
            Assert.DoesNotContain(s.Ton.Klaenge, k => k.Name == "Wind"); Assert.Contains("1 Dauerklang ist nicht dabei.", v.Hinweise); Assert.Contains("Die Musik ist nicht dabei.", v.Hinweise); Assert.Equal(4, s.Ton.Klaenge.Single(k => k.Name == "Schritte").Daten.Count);
            var n = s.Ton.Klaenge.Count; Assert.Empty(s.Ton.Dazu(PixelTon.AusBuch(SpielKlang.BeispielBuch()))); if (v.Klaenge[0].Daten[0] == PixelTon.AusBuch(SpielKlang.BeispielBuch()).Klaenge[0].Daten[0]) Assert.Equal(n, s.Ton.Klaenge.Count);
            Assert.Equal(s.Ton.Klaenge.Count - 2, s.Ton.Aufraeumen()); Assert.Null(s.Problem());
            var w = PixelSpiel.Aus(s.Json()); Assert.Equal(s.Summe(), w.Summe());
        }
    }

    [Fact(DisplayName = "T-0824i TON Lizenz und Urheber stehen in HTML und Godot; ohne Lizenz kommt kein Klang ins Spiel")]
    public void Lizenz()
    {
        var f = new Dictionary<string, byte[]>(Paket.Value); Plan(f, p => { var k = p["klaenge"]![0]!; (k["lizenz"], k["urheber"], k["quelle"]) = ("CC BY 4.0", "Erika Muster", "https://example.org/--><script>x"); });
        var s = Huepfen(); s.Ton.Dazu(PixelTon.AusPaket(Zip(f))); var g = Encoding.UTF8.GetString(PixelExport.Godot(s)["LIZENZEN.txt"]); Assert.Contains("Sprung, CC BY 4.0, Erika Muster", g); Assert.Contains("von Trendo erzeugt", g);
        var h = PixelExport.Html(s); Assert.Contains("CC BY 4.0, Erika Muster", h); Assert.DoesNotContain("--><script>x", h); Assert.Equal(Huepfen().Ton.Aus, s.Ton.Aus);
        foreach (var l in new[] { "", "ohne Lizenz" }) { Plan(f, p => p["klaenge"]![0]!["lizenz"] = l); Assert.Contains("Lizenz", Assert.Throws<InvalidDataException>(() => PixelTon.AusPaket(Zip(f))).Message); }
    }
    static void Plan(Dictionary<string, byte[]> f, Action<JsonNode> t) { var p = JsonNode.Parse(f["spielklang.json"])!; t(p); f["spielklang.json"] = Encoding.UTF8.GetBytes(p.ToJsonString()); }

    [Fact(DisplayName = "T-0824i TON Feindliche Klangpakete: Pfade, Anzahl, Größe, Verweise, leere, überlange und kaputte Daten werden abgewiesen")]
    public void Feindlich()
    {
        void Nein(Action<Dictionary<string, byte[]>> t) { var f = new Dictionary<string, byte[]>(Paket.Value); t(f); var z = Zip(f); var e = Record.Exception(() => PixelTon.AusPaket(z)); Assert.True(e is InvalidDataException or InvalidOperationException, e?.ToString() ?? "angenommen"); Assert.Matches("Klang", e.Message); }
        Nein(f => f["../boese.wav"] = [1]); Nein(f => f["C:/boese.wav"] = [1]); Nein(f => f["a\\b.wav"] = [1]); Nein(f => { for (var i = 0; i < PixelTon.MaxDateien; i++) f["x/" + i] = [1]; }); Nein(f => f.Remove("spielklang.json")); Nein(f => f["bombe.bin"] = new byte[PixelTon.MaxEntpackt + 1]);
        Nein(f => Plan(f, p => p["ereignisse"]![0]!["varianten"]![0]!["klang"] = "fehlt")); Nein(f => Plan(f, p => p["ereignisse"]![0]!["laut_von"] = "laut")); Nein(f => Plan(f, p => p["gruppen"] = 5)); Nein(f => Plan(f, p => p.AsObject().Remove("gruppen")));
        Nein(f => Plan(f, p => { var e = p["ereignisse"]!.AsArray(); var v = e[0]!; for (var i = 0; i < 30; i++) e.Add(v.DeepClone()); }));
        Nein(f => { f["lang.wav"] = SpielklangPaket.Wav(new AudioBuf(8000, [new float[8000 * 61]]), false); Plan(f, p => { var k = p["klaenge"]![0]!; k["dateien"]!["wav"] = "lang.wav"; k["samples"] = 8000 * 61; }); });
        Nein(f => { f["leer.wav"] = SpielklangPaket.Wav(new AudioBuf(48000, [[]]), false); Plan(f, p => { var k = p["klaenge"]![0]!; k["dateien"]!["wav"] = "leer.wav"; k["samples"] = 0; }); });
        Assert.Contains("60 MB", Assert.Throws<InvalidDataException>(() => PixelTon.AusPaket(new byte[PixelTon.MaxPaket + 1])).Message);
        void Kaputt(Action<PixelTon> t) { var s = Huepfen(); s.Ton.Klaenge.Add(new() { Id = "a", Name = "A", Lizenz = "frei", Daten = ["AAAA"] }); s.Ton.Klaenge[0].Daten = [Convert.ToBase64String(new byte[4])]; Assert.Null(s.Problem()); t(s.Ton); Assert.NotNull(s.Problem()); }
        Kaputt(t => t.Klaenge[0].Daten = ["</script>"]); Kaputt(t => t.Klaenge[0].Daten = [Convert.ToBase64String(new byte[PixelTon.MaxWerte * 2 + 2])]); Kaputt(t => t.Klaenge[0].Lizenz = ""); Kaputt(t => t.Klaenge[0].Id = "-"); Kaputt(t => t.Zuordnung["sprung"] = "weg"); Kaputt(t => t.Zuordnung["quatsch"] = "a"); Kaputt(t => t.Klaenge = null!);
        Kaputt(t => { for (var i = 0; i < 20; i++) t.Klaenge.Add(new() { Id = "k" + i, Name = "K", Lizenz = "frei", Daten = [Convert.ToBase64String(new byte[PixelTon.MaxWerte * 2])] }); });
    }

    [Fact(DisplayName = "T-0824i TON Mischer: spielt genau die gemeldeten Ereignisse, wechselt Varianten, übersteuert nicht, stumme Ereignisse bleiben still")]
    public void Mischer()
    {
        var t = new PixelTon(); t.Zuordnung["schuss"] = PixelTon.Stumm; var m = new PixelMischer(t); var p = new float[512]; Assert.Equal(512, m.Read(p, 0, 512)); Assert.All(p, x => Assert.Equal(0, x));
        m.Spiele(8); Assert.Equal(0, m.Stimmen); m.Spiele(1 | 2); Assert.Equal(2, m.Stimmen); m.Read(p, 0, 512); Assert.Contains(p, x => x != 0); for (var i = 0; i < 200; i++) m.Read(p, 0, 512); Assert.Equal(0, m.Stimmen);
        for (var i = 0; i < 50; i++) m.Spiele(255); Assert.Equal(12, m.Stimmen); for (var i = 0; i < 20; i++) { m.Read(p, 0, 512); Assert.All(p, x => Assert.InRange(x, -1, 1)); }
        Assert.Equal(1 | 128, PixelTon.Bits(1, true)); Assert.Equal(127, PixelTon.Bits(255, false));
    }

    [Fact(DisplayName = "T-0824i TON Ton ändert den Spielverlauf nicht: gleiche Spieldaten und gleiche Summe mit, ohne und mit anderem Ton")]
    public void Verlauf()
    {
        var a = Huepfen(); var b = Huepfen(); b.Ton.Dazu(PixelTon.AusBuch(SpielKlang.BeispielBuch())); b.Ton.Aus = true; Assert.NotEqual(a.Summe(), b.Summe()); Assert.Equal(a.SpielSumme(), b.SpielSumme()); Assert.Equal(PixelBau.Daten(a).Json().ToJsonString(), PixelBau.Daten(b).Json().ToJsonString());
    }

    [Fact(DisplayName = "T-0824i TON Mods lassen Klänge und Zuordnung unversehrt")]
    public void Mods()
    {
        var s = Huepfen(); s.Ton.Dazu(PixelTon.AusBuch(SpielKlang.BeispielBuch())); s.Ton.Zuordnung["schuss"] = PixelTon.Stumm; var ton = s.Json()["ton"]!.ToJsonString(); var w = ModBau.Beispiel(); Assert.Contains(w.Mods, m => m.Eintraege.Count > 0);
        w.Spiel.Daten = s.Json(); foreach (var m in w.Mods) m.An = true; Assert.Equal(ton, w.Anwenden()!["ton"]!.ToJsonString()); Assert.DoesNotContain(w.Original(), e => e.Schluessel.Contains("ton", StringComparison.Ordinal) && e.Art == "ton");
    }

    /// <summary>Die Seite aus der HTML-Datei läuft in Node mit nachgebautem Browser. Die Ersatz-Ausgabe schreibt mit, welche Klänge starten.</summary>
    [Fact(DisplayName = "T-0824i TON HTML-Datei: dieselben Ereignisse wie im Studio an der Ersatz-Ausgabe; „Ton aus“ und M schweigen; kein Zugriff aufs Internet")]
    public void Html_ton()
    {
        if (EchtWerkzeuge.Node() is not { } node) { Ueberspringen.Weil("Node.js fehlt."); return; }
        using var t = TempDir.Create("trendo-ui-"); File.WriteAllText(Path.Combine(t.Path, "lauf.js"), """
            const fs = require("fs"), h = fs.readFileSync("spiel.html", "utf8"), teil = id => h.split('id="' + id + '">')[1].split("</script>")[0], code = h.split("<script>\n")[1].split("</script>")[0];
            const band = fs.readFileSync("band.txt", "utf8").split(",").map(Number), td = JSON.parse(teil("tondaten")), gespielt = []; let schritt = 0, bild = null; const hoerer = {};
            const el = id => ({ id, hidden: false, textContent: id === "daten" || id === "tondaten" ? teil(id) : "", focus() {}, click() { this.onclick(); }, addEventListener() {}, getContext: () => ({ createImageData: (w, g) => ({ data: new Uint8Array(w * g * 4) }), putImageData() {} }) });
            const els = {}, document = { getElementById: id => els[id] ??= el(id), querySelectorAll: () => [], addEventListener() {} };
            class AudioContext { constructor() { this.destination = "aus"; this.n = 0; } createBuffer(k, n, r) { const f = new Float32Array(n), nr = this.n++; return { nr, n, r, getChannelData: () => f }; } createBufferSource() { return { connect() {}, start() { gespielt.push(schritt + ":" + this.buffer.nr + ":" + this.buffer.n); } }; } }
            const window = { AudioContext, addEventListener() {} }, navigator = { getGamepads: () => [{ connected: true, buttons: Array.from({ length: 17 }, () => ({ pressed: false })), axes: [0, 0] }] };
            const pad = navigator.getGamepads()[0]; navigator.getGamepads = () => [pad];
            const b = (i, an) => pad.buttons[i].pressed = an;
            new Function("document", "window", "navigator", "addEventListener", "requestAnimationFrame", "AudioContext", "atob", code)(document, window, navigator, (n, f) => hoerer[n] = f, f => bild = f, AudioContext, atob);
            const zeit = i => i * 1000 / 60 + i * 1e-6; bild(0); els.start.onclick();
            if (process.argv[2] === "m") hoerer.keydown({ code: "KeyM", preventDefault() {} });
            for (schritt = 1; schritt <= band.length; schritt++) { const e = band[schritt - 1]; b(14, e & 1); b(15, e & 2); b(12, e & 4); b(13, e & 8); b(0, e & 16); b(1, e & 32); bild(zeit(schritt)); }
            fs.writeFileSync("ton.txt", gespielt.join("\n")); fs.writeFileSync("knopf.txt", els.ton.textContent);
            """);
        var s = Huepfen(); s.Ton.Dazu(PixelTon.AusBuch(SpielKlang.BeispielBuch())); var d = PixelBau.Daten(s); var band = PixelBot.Suche(d, maxMs: 240_000).Band; File.WriteAllText(Path.Combine(t.Path, "band.txt"), string.Join(",", band));
        string[] Lauf(PixelSpiel x, string arg = "")
        {
            File.WriteAllText(Path.Combine(t.Path, "spiel.html"), PixelExport.Html(x)); using var p = Process.Start(new ProcessStartInfo(node, "lauf.js " + arg) { WorkingDirectory = t.Path, UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true })!; var err = p.StandardError.ReadToEnd(); Assert.True(p.WaitForExit(120_000)); Assert.True(p.ExitCode == 0, err); return File.ReadAllLines(Path.Combine(t.Path, "ton.txt"));
        }
        // Was das Studio meldet: Ereignis für Ereignis, Varianten reihum
        var daten = s.Ton.Daten(); var erste = new int[8]; for (var i = 1; i < 8; i++) erste[i] = erste[i - 1] + daten[i - 1].Length; var n = new int[8]; var soll = new List<string>(); var l = new PixelLauf(d);
        for (var i = 0; i < band.Length; i++) { var lv = l.Lv; l.Schritt(band[i]); var k = PixelTon.Bits(l.Klang, l.Lv != lv); for (var e = 0; e < 8; e++) if ((k >> e & 1) != 0) { var v = n[e]++ % daten[e].Length; soll.Add($"{i + 1}:{erste[e] + v}:{Convert.FromBase64String(daten[e][v]).Length / 2}"); } }
        var ist = Lauf(s); Assert.True(n[0] > 0 && n[1] > 0 && n[5] == 1 && n[7] > 0, string.Join(",", n)); Assert.Equal(soll, ist); Assert.Equal("Ton aus", File.ReadAllText(Path.Combine(t.Path, "knopf.txt"))); log.WriteLine($"{band.Length} Schritte, {ist.Length} Klänge gleich; je Ereignis {string.Join(",", n)}");
        Assert.Empty(Lauf(s, "m")); s.Ton.Aus = true; Assert.Empty(Lauf(s)); Assert.Equal("Ton an", File.ReadAllText(Path.Combine(t.Path, "knopf.txt"))); Assert.Equal(soll, Lauf(s, "m")); Assert.DoesNotContain("http", PixelExport.Html(Huepfen()).Split("<script>\n")[1]);
    }

    // ---------------- Echtläufe mit Godot (sichtbares Fenster, stumm über --audio-driver Dummy) ----------------

    internal static string Godot(string exe, string ordner, params string[] arg)
    {
        var si = new ProcessStartInfo(exe) { WorkingDirectory = ordner, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        foreach (var a in (string[])["--audio-driver", "Dummy", "--path", ordner, .. arg]) si.ArgumentList.Add(a);
        using var p = Process.Start(si)!; var o = p.StandardOutput.ReadToEndAsync(); var e = p.StandardError.ReadToEndAsync(); if (!p.WaitForExit(180_000)) { p.Kill(true); Assert.Fail("Godot wurde nicht fertig"); } return $"Ende {p.ExitCode}\n{o.Result}\n{e.Result}";
    }
    internal static void Schreibe(string ordner, IReadOnlyDictionary<string, byte[]> d) { foreach (var (k, v) in d) { var z = Path.Combine(ordner, k); Directory.CreateDirectory(Path.GetDirectoryName(z)!); File.WriteAllBytes(z, v); } }
    internal static void Sauber(string aus) { Assert.StartsWith("Ende 0", aus); Assert.DoesNotContain("SCRIPT ERROR", aus); Assert.DoesNotContain("Parse Error", aus); Assert.DoesNotContain("ERROR:", aus); }

    [Fact(DisplayName = "T-0824i ECHT Godot: Pixel-Spiel meldet dieselben Klänge, Taste für Taste (nur mit TRENDO_T0824A_GODOT)")]
    public void Godot_pixelton()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0824A_GODOT") is not { Length: > 0 } exe) { Ueberspringen.Weil("Echter Godot-Lauf nur mit TRENDO_T0824A_GODOT."); return; }
        using var t = TempDir.Create("trendo-ui-"); var s = Huepfen(); s.Ton.Dazu(PixelTon.AusBuch(SpielKlang.BeispielBuch())); Schreibe(t.Path, PixelExport.Godot(s));
        File.WriteAllText(Path.Combine(t.Path, "probe.gd"), "extends \"res://spiel.gd\"\nvar n := 0\nfunc _ready() -> void:\n\tsuper()\n\tset_physics_process(false)\nfunc _process(_d: float) -> void:\n\tif n == 8:\n\t\tstumm = true; klang(255); print(\"STUMM \", get_child_count())\n\t\tget_tree().quit(); return\n\tvar vor := get_child_count()\n\tklang(1 << n)\n\tvar p := get_child(get_child_count() - 1) as AudioStreamPlayer\n\tprint(\"KLANG \", n, \" \", get_child_count() - vor, \" \", p.playing, \" \", p.stream.data.size() / 2)\n\tp.free()\n\tn += 1\n");
        File.WriteAllText(Path.Combine(t.Path, "probe.tscn"), File.ReadAllText(Path.Combine(t.Path, "spiel.tscn")).Replace("res://spiel.gd", "res://probe.gd"));
        var aus = Godot(exe, t.Path, "res://probe.tscn"); log.WriteLine(aus); Sauber(aus); var d = s.Ton.Daten(); for (var i = 0; i < 8; i++) Assert.Contains($"KLANG {i} 1 true {Convert.FromBase64String(d[i][0]).Length / 2}", aus); Assert.Contains("STUMM 0", aus);
    }

    [Fact(DisplayName = "T-0824i ECHT Godot: Skript des Klangpakets spielt Ereignisse, wechselt Musik nach Lage, stoppt Dauerklänge, rechnet den Gesamtpegel ein (nur mit TRENDO_T0824A_GODOT)")]
    public void Godot_klangpaket()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0824A_GODOT") is not { Length: > 0 } exe) { Ueberspringen.Weil("Echter Godot-Lauf nur mit TRENDO_T0824A_GODOT."); return; }
        using var t = TempDir.Create("trendo-ui-"); var b = SpielKlang.Lesen(SpielKlang.Json(SpielKlang.BeispielBuch())); b.Gruppen.Single(g => g.Id == "summe").PegelDb = -6; b.Musik.Wechsel = "schlag"; Schreibe(Path.Combine(t.Path, "spielklang"), SpielklangPaket.Dateien(b, "Beispiel", "godot"));
        File.WriteAllText(Path.Combine(t.Path, "project.godot"), "config_version=5\n\n[application]\nconfig/name=\"Klangprobe\"\nrun/main_scene=\"res://probe.tscn\"\n\n[autoload]\nSpielklang=\"*res://spielklang/spielklang.gd\"\n\n[rendering]\nrenderer/rendering_method=\"gl_compatibility\"\n");
        File.WriteAllText(Path.Combine(t.Path, "probe.tscn"), "[gd_scene load_steps=2 format=3]\n\n[ext_resource type=\"Script\" path=\"res://probe.gd\" id=\"1\"]\n\n[node name=\"P\" type=\"Node\"]\nscript = ExtResource(\"1\")\n");
        File.WriteAllText(Path.Combine(t.Path, "probe.gd"), "extends Node\nfunc _ready() -> void:\n\tfor e in Spielklang._plan.ereignisse:\n\t\tSpielklang.start(e.id)\n\t\tprint(\"START \", e.id, \" \", Spielklang._stimmen.any(func(s): return s.id == e.id and s.player.playing))\n\tSpielklang.stopp(\"wind\")\n\tprint(\"WIND \", Spielklang._stimmen.any(func(s): return s.id == \"wind\"))\n\tprint(\"PEGEL \", AudioServer.get_bus_volume_db(AudioServer.get_bus_index(\"effekte\")))\n\tawait get_tree().create_timer(0.5).timeout\n\tprint(\"MUSIK \", Spielklang._abschnitt.id, \" \", Spielklang._musik.size() > 0 and Spielklang._musik[0].playing)\n\tSpielklang.lage = 100\n\tawait get_tree().create_timer(3.0).timeout\n\tprint(\"MUSIK2 \", Spielklang._abschnitt.id, \" \", Spielklang._musik.size() > 0 and Spielklang._musik[0].playing)\n\tSpielklang._starte_abschnitt({\"id\": \"still\", \"spuren\": {}, \"samples\": 0, \"takte\": 1})\n\tawait get_tree().create_timer(0.3).timeout\n\tprint(\"NACH STILLE \", Spielklang._abschnitt.id)\n\tSpielklang.set_process(false)\n\tfor k in Spielklang.get_children():\n\t\tk.stop(); k.queue_free()\n\tawait get_tree().create_timer(0.5).timeout\n\tget_tree().quit()\n");
        var imp = Godot(exe, t.Path, "--editor", "--quit-after", "400", "--import"); log.WriteLine(imp); Assert.DoesNotContain("WARNING", imp); var aus = Godot(exe, t.Path); log.WriteLine(aus); Sauber(aus);
        var plan = JsonNode.Parse(File.ReadAllText(Path.Combine(t.Path, "spielklang", "spielklang.json")))!; foreach (var e in plan["ereignisse"]!.AsArray()) Assert.Contains($"START {e!["id"]} true", aus);
        string Ab(int lage) => (string)plan["musik"]!["abschnitte"]!.AsArray().Where(a => (int)a!["ab_lage"]! <= lage).MaxBy(a => (int)a!["ab_lage"]!)!["id"]!; var eff = b.Gruppen.Single(g => g.Id == "effekte").PegelDb - 6;
        Assert.Contains("WIND false", aus); Assert.Contains($"PEGEL {eff.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}", aus); Assert.Contains($"MUSIK {Ab(0)} true", aus); Assert.Contains($"MUSIK2 {Ab(100)} true", aus); Assert.NotEqual(Ab(0), Ab(100)); Assert.Contains($"NACH STILLE {Ab(100)}", aus);
    }

    [Fact(DisplayName = "T-0824i ECHT Godot: Export von „Materialien“ und „Figuren“ lädt ohne Fehler; Material hat alle Karten, Figur bewegt sich in Schleifen (nur mit TRENDO_T0824A_GODOT)")]
    public void Godot_material_und_figur()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0824A_GODOT") is not { Length: > 0 } exe) { Ueberspringen.Weil("Echter Godot-Lauf nur mit TRENDO_T0824A_GODOT."); return; }
        using var t = TempDir.Create("trendo-ui-"); void Aus(byte[] zip) { using var z = new ZipArchive(new MemoryStream(zip)); z.ExtractToDirectory(t.Path, true); }
        var p = MaterialKern.Vorlage("fliesen"); p.Px = 1024; Aus(MaterialAusgabe.Godot(p, MaterialRechner.Rechnen(p, 1024))); var n = MaterialAusgabe.Name(p);
        var f = new FigurDatei(FigurPlan.Beispiel); Aus(f.Paket("godot", "figur", [Bewegungen.Rechnen("gehen", f.S, 1.3f), Bewegungen.Rechnen("springen", f.S, .3f)], true, ""));
        File.WriteAllText(Path.Combine(t.Path, "project.godot"), "config_version=5\n\n[application]\nconfig/name=\"Exportprobe\"\nrun/main_scene=\"res://probe.tscn\"\n\n[display]\nwindow/size/viewport_width=1280\nwindow/size/viewport_height=800\n");
        File.WriteAllText(Path.Combine(t.Path, "probe.tscn"), "[gd_scene load_steps=2 format=3]\n\n[ext_resource type=\"Script\" path=\"res://probe.gd\" id=\"1\"]\n\n[node name=\"P\" type=\"Node3D\"]\nscript = ExtResource(\"1\")\n");
        File.WriteAllText(Path.Combine(t.Path, "probe.gd"), """
            extends Node3D
            func _ready() -> void:
            	var m: ORMMaterial3D = load("res://NAME/NAME.tres")
            	print("MATERIAL ", m.albedo_texture.get_width(), " ", m.normal_texture.get_width(), " ", m.orm_texture.get_width(), " ", m.uv1_triplanar)
            	var b := MeshInstance3D.new(); b.mesh = PlaneMesh.new(); b.mesh.size = Vector2(8, 8); b.material_override = m; add_child(b)
            	var w := MeshInstance3D.new(); w.mesh = BoxMesh.new(); w.position = Vector3(-1.2, 0.5, 0); w.material_override = m; add_child(w)
            	var f: Node3D = load("res://figur.glb").instantiate(); add_child(f)
            	var c := Camera3D.new(); add_child(c); c.look_at_from_position(Vector3(1.4, 1.5, 3.2), Vector3(-0.3, 0.85, 0))
            	var s := DirectionalLight3D.new(); s.rotation_degrees = Vector3(-50, 35, 0); s.shadow_enabled = true; add_child(s)
            	var e := WorldEnvironment.new(); e.environment = Environment.new(); e.environment.background_mode = Environment.BG_COLOR; e.environment.background_color = Color(0.5, 0.55, 0.6); e.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR; e.environment.ambient_light_color = Color.WHITE; e.environment.ambient_light_energy = 0.5; add_child(e)
            	var a: AnimationPlayer = f.find_children("*", "AnimationPlayer")[0]; var k: Skeleton3D = f.find_children("*", "Skeleton3D")[0]
            	for n in a.get_animation_list(): print("BEWEGUNG ", n, " ", a.get_animation(n).loop_mode, " ", snappedf(a.get_animation(n).length, 0.01))
            	a.play(a.get_animation_list()[0])
            	var fuss := -1
            	for i in k.get_bone_count():
            		if k.get_bone_name(i).to_lower().begins_with("foot"): fuss = i; break
            	var von := 9.0; var bis := -9.0
            	for i in 60:
            		await get_tree().process_frame
            		var z := k.get_bone_global_pose(fuss).origin.z; von = minf(von, z); bis = maxf(bis, z)
            		if i == 30: get_viewport().get_texture().get_image().save_png("res://bild.png")
            	var hoch := 0.0
            	for x: MeshInstance3D in f.find_children("*", "MeshInstance3D"): hoch = maxf(hoch, (x.global_transform * x.get_aabb()).end.y)
            	print("SCHRITT ", bis - von > 0.1, " HOEHE ", hoch > 1.6 and hoch < 2.0, " KNOCHEN ", k.get_bone_count(), " ", bis - von, " ", hoch)
            	get_tree().quit()

            """.ReplaceLineEndings("\n").Replace("NAME", n));
        var imp = Godot(exe, t.Path, "--import"); log.WriteLine(imp); Sauber(imp); var aus = Godot(exe, t.Path); log.WriteLine(aus);
        if (Environment.GetEnvironmentVariable("TRENDO_T0824A_BILDER") is { Length: > 0 } dir && File.Exists(Path.Combine(t.Path, "bild.png"))) File.Copy(Path.Combine(t.Path, "bild.png"), Path.Combine(dir, "godot-material-figur.png"), true);
        Sauber(aus); Assert.Contains("MATERIAL 1024 1024 1024 true", aus); Assert.Matches("BEWEGUNG Gehen\\S* 1 ", aus); Assert.Matches("BEWEGUNG Springen\\S* 0 ", aus); Assert.Contains("SCHRITT true HOEHE true KNOCHEN", aus);
    }
}
