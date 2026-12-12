using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Media;
using Trendo.Core.Spiele.Klang;
using Trendo.Core.Spiele.Pixel;
using Trendo.Core.Technik.Mcu;
using Xunit;

namespace Trendo.Core.Tests;

public partial class T0824kTests
{
    // ---------------- 18: tone() ----------------

    [Theory(DisplayName = "T-0824k 18: tone() zählt nur als echter Aufruf")]
    [InlineData("// tone(8, 440);\nvoid loop(){}", false), InlineData("/* früher:\n tone(8, 440); */", false), InlineData("/* offen tone(8)", false), InlineData("Serial.println(\"tone(8) aus\");", false), InlineData("print(\"a\\\"tone(8)\");", false), InlineData("char* t = R\"x(\" tone(8) \")x\";", false), InlineData("int n = 1; // it's\nmilestone(3);", false)]
    [InlineData("tone(8, 440);", true), InlineData("Serial.print(\"//\"); tone (8, 440);", true), InlineData("char c = '\"'; tone(8, 440); // \"", true), InlineData("/* a */ tone(8);", true), InlineData("long z = 1'000'000; tone(8);", true)]
    public void Tone_aufruf(string code, bool stoert)
    {
        var p = new McuProjekt { Board = "uno" }; Mcu.Hinzu(p, "led-dimmbar").Pins["Signal"] = "D3"; p.Code = code; Assert.Equal(stoert, Mcu.Pruefen(p).Any(b => b.Text.Contains("tone()", StringComparison.Ordinal)));
    }

    // ---------------- 19: Godot-Klangskript ----------------

    [Fact(DisplayName = "T-0824k 19 ECHT Godot: unter allen Schwellen spielt der Abschnitt mit der kleinsten, eine stumme Sprachgruppe senkt nichts ab, wie im Studio (nur mit TRENDO_T0824A_GODOT)")]
    public void Godot_klang_wie_Studio()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0824A_GODOT") is not { Length: > 0 } exe) { Ueberspringen.Weil("Echter Godot-Lauf nur mit TRENDO_T0824A_GODOT."); return; }
        foreach (var stumm in new[] { true, false })
        {
            using var t = TempDir.Create("trendo-ui-"); var b = SpielKlang.Lesen(SpielKlang.Json(SpielKlang.BeispielBuch())); b.Gruppen.Single(g => g.Id == "sprache").Stumm = stumm; b.Musik.Abschnitte[0].AbLage = 70; b.Musik.Abschnitte[1].AbLage = 30; b.AbsenkenDb = -12;
            foreach (var a in b.Musik.Abschnitte.Skip(2)) a.AbLage = 90; var k = SpielKlang.NeuerKlang(b, "glocke", null, 1); k.Laenge = 3; SpielKlang.NeuesEreignis(b, "Ansage", "sprache", [k.Id]).Id = "ansage";
            TrendoGodot(t.Path, b, "extends Node\nfunc _ready() -> void:\n\tSpielklang.lage = 0\n\tSpielklang.start(\"ansage\")\n\tawait get_tree().create_timer(1.0).timeout\n\tprint(\"ABSCHNITT \", Spielklang._abschnitt.id)\n\tprint(\"LEISER \", Spielklang._duck < -3.0)\n\tSpielklang.set_process(false)\n\tfor k in Spielklang.get_children():\n\t\tk.stop(); k.queue_free()\n\tawait get_tree().create_timer(0.5).timeout\n\tget_tree().quit()\n");
            T0824iTonTests.Godot(exe, t.Path, "--editor", "--quit-after", "400", "--import"); var aus = T0824iTonTests.Godot(exe, t.Path); T0824iTonTests.Sauber(aus); Assert.Equal($"ABSCHNITT {b.Musik.Abschnitte[1].Name.ToLowerInvariant()} LEISER {(stumm ? "false" : "true")}", string.Join(" ", aus.Split((char)10).Select(z => z.Trim()).Where(z => z.StartsWith("ABSCHNITT", StringComparison.Ordinal) || z.StartsWith("LEISER", StringComparison.Ordinal))));
        }
    }
    static void TrendoGodot(string ordner, KlangBuch b, string skript)
    {
        T0824iTonTests.Schreibe(Path.Combine(ordner, "spielklang"), SpielklangPaket.Dateien(b, "Beispiel", "godot"));
        File.WriteAllText(Path.Combine(ordner, "project.godot"), "config_version=5\n\n[application]\nconfig/name=\"Klangprobe\"\nrun/main_scene=\"res://probe.tscn\"\n\n[autoload]\nSpielklang=\"*res://spielklang/spielklang.gd\"\n\n[rendering]\nrenderer/rendering_method=\"gl_compatibility\"\n");
        File.WriteAllText(Path.Combine(ordner, "probe.tscn"), "[gd_scene load_steps=2 format=3]\n\n[ext_resource type=\"Script\" path=\"res://probe.gd\" id=\"1\"]\n\n[node name=\"P\" type=\"Node\"]\nscript = ExtResource(\"1\")\n"); File.WriteAllText(Path.Combine(ordner, "probe.gd"), skript);
    }

    // ---------------- 20: Pixel ----------------

    static PixelSpiel Feld(Action<PixelSpiel> f)
    {
        var s = PixelVorlagen.Neu("leer", "t-k"); s.Regeln.Clear(); s.Arten.Clear(); s.Spieler.Leben = 3; var b = s.Bilder[0].Id; s.Bilder.Add(new() { Id = "klein", Name = "Klein", W = 8, H = 8, Ebenen = [new() { Name = "a" }], Bilder = [[new('7', 64)]] });
        s.Arten.Add(new() { Id = "kugel", Name = "Kugel", Bild = "klein", Verhalten = "schuss", Tempo = 240 }); s.Arten.Add(new() { Id = "kiste", Name = "Kiste", Bild = b, Fest = true, Leben = 2 }); s.Spieler.Schuss = "kugel";
        var l = s.Level[0]; l.Objekte.Clear(); l.Boden = [.. Enumerable.Range(0, 12).Select(y => new string(y > 9 ? '0' : '.', 30))]; l.Hinten = [.. Enumerable.Repeat(new string('.', 30), 12)]; (l.StartX, l.StartY) = (2, 8); f(s); return s;
    }
    static PixelTat Tat(string was, int n = 1) => new() { Was = was, N = n };

    [Theory(DisplayName = "T-0824k 20: gewonnen bleibt gewonnen, auch wenn im selben Schritt eine Regel „verloren“ sagt oder das letzte Leben weg ist")]
    [InlineData("gewonnen", "verloren"), InlineData("gewonnen", "leben"), InlineData("weiter", "verloren"), InlineData("weiter", "leben")]
    public void Gewonnen_bleibt(string erst, string dann)
    {
        var s = Feld(s => { s.Regeln.Add(new() { Id = "a", Wenn = "zeit", N = 1, Dann = [Tat(erst)] }); s.Regeln.Add(new() { Id = "b", Wenn = "zeit", N = 1, Dann = [Tat(dann, dann == "leben" ? -9 : 1)] }); });
        var l = new PixelLauf(PixelBau.Daten(s)); for (var i = 0; i < 400 && l.Modus == 0; i++) l.Schritt(0); Assert.Equal(1, l.Modus); for (var i = 0; i < 100; i++) l.Schritt(0); Assert.Equal(1, l.Modus);
    }

    /// <summary>Schießt nach rechts, verschiebt die Kugel in der Höhe und liefert, wie weit sie kommt (Punkte).</summary>
    static int Weit(PixelSpiel s, int hoehe = 0)
    {
        var l = new PixelLauf(PixelBau.Daten(s)); for (var i = 0; i < 30; i++) l.Schritt(0); var art = s.Arten.FindIndex(a => a.Id == "kugel"); for (var i = 0; i < 10 && l.Zahl(art) == 0; i++) l.Schritt(PixelLauf.Rechts | PixelLauf.B);
        var k = l.O.First(o => o.A == art); k.Y += hoehe * 256; var weit = 0; for (var i = 0; i < 200 && k.Weg == 0; i++) { weit = Math.Max(weit, k.X >> 8); l.Schritt(0); } return weit;
    }

    [Fact(DisplayName = "T-0824k 20: ein Schuss endet an der Wand, die er nur mit dem Rand streift, und an festen Gegenständen; frei fliegt er weiter")]
    public void Schuss_endet()
    {
        Assert.True(Weit(Feld(_ => { })) > 200);
        Assert.InRange(Weit(Feld(s => s.Level[0].Objekte.Add(new() { Art = "kiste", X = 8, Y = 9 }))), 60, 8 * 16);
        // Die Wand steht eine Reihe höher: Die Kugel (8 hoch) ragt nur mit zwei Punkten hinein, ihre Mitte fliegt darunter vorbei
        var w = Feld(s => s.Level[0].Boden[7] = new string('.', 8) + "0" + new string('.', 21)); var l = new PixelLauf(PixelBau.Daten(w)); for (var i = 0; i < 30; i++) l.Schritt(0); var art = w.Arten.FindIndex(a => a.Id == "kugel"); for (var i = 0; i < 10 && l.Zahl(art) == 0; i++) l.Schritt(PixelLauf.Rechts | PixelLauf.B);
        var y = (l.O.First(o => o.A == art).Y >> 8) + l.D.Arten[art][8]; Assert.InRange(Weit(w, 8 * 16 - 2 - y), 60, 8 * 16);
    }

    [Fact(DisplayName = "T-0824k 20: ein festes Ziel mit Trefferregel nimmt weiter Schaden, der Schuss fliegt nicht hindurch")]
    public void Schuss_trifft_festes_Ziel()
    {
        var s = Feld(s => { s.Level[0].Objekte.Add(new() { Art = "kiste", X = 8, Y = 9 }); s.Regeln.Add(new() { Id = "t", Wenn = "trifft", Art = "kiste", Dann = [Tat("punkte", 5), Tat("schaden")] }); });
        var l = new PixelLauf(PixelBau.Daten(s)); for (var i = 0; i < 30; i++) l.Schritt(0); for (var i = 0; i < 400; i++) l.Schritt(i % 60 == 0 ? PixelLauf.B : 0); Assert.Equal((10, 0), (l.Punkte, l.Zahl(s.Arten.FindIndex(a => a.Id == "kiste"))));
    }

    // ---------------- 25: Klangpaket ----------------

    [Fact(DisplayName = "T-0824k 25: das Klangpaket bricht vor dem Umrechnen ab, wenn es zu groß wird")]
    public void Klangpaket_grenze()
    {
        var m = typeof(SpielklangPaket).GetMethod("Dateien")!; Assert.Contains(m.GetParameters(), p => p.Name == "maxGesamt"); var b = SpielKlang.BeispielBuch(); var ogg = 0;
        object? Ruf(long max) => m.Invoke(null, [b, "x", "", (Func<byte[], int, byte[]>)((_, _) => { ogg++; return [1]; }), max]);
        var x = Assert.Throws<TargetInvocationException>(() => Ruf(100_000)).InnerException; Assert.IsType<InvalidOperationException>(x); Assert.Contains("Klangpaket wird größer", x.Message); Assert.Equal(0, ogg); Assert.NotNull(Ruf(500_000_000)); Assert.True(ogg > 0);
        // Die Schätzung deckt die Musik wirklich ab: knapp unter der echten Größe wird abgelehnt
        var echt = SpielklangPaket.Dateien(b, "x").Where(f => f.Key.EndsWith(".wav", StringComparison.Ordinal)).Sum(f => (long)f.Value.Length); Assert.Throws<TargetInvocationException>(() => Ruf(echt * 98 / 100));
    }

    [Fact(DisplayName = "T-0824k 25: Einlesen prüft Töne am Dateikopf, ohne sie im Speicher umzurechnen")]
    public void Klangpaket_lesen_sparsam()
    {
        var b = new KlangBuch(); var k = SpielKlang.NeuerKlang(b, "glocke", null, 1); SpielKlang.NeuesEreignis(b, "Test", "effekte", [k.Id]); var d = SpielklangPaket.Dateien(b, "x"); var plan = JsonNode.Parse(d["spielklang.json"])!; const int n = 20_000_000;
        var pfad = (string)plan["klaenge"]![0]!["dateien"]!["wav"]!; plan["klaenge"]![0]!["samples"] = n; d["spielklang.json"] = Encoding.UTF8.GetBytes(plan.ToJsonString());
        var w = new byte[44 + n]; "RIFF"u8.CopyTo(w); BitConverter.TryWriteBytes(w.AsSpan(4), 36 + n); "WAVEfmt "u8.CopyTo(w.AsSpan(8)); BitConverter.TryWriteBytes(w.AsSpan(16), 16); w[20] = 1; w[22] = 1; BitConverter.TryWriteBytes(w.AsSpan(24), 44100); BitConverter.TryWriteBytes(w.AsSpan(28), 44100); w[32] = 1; w[34] = 8; "data"u8.CopyTo(w.AsSpan(36)); BitConverter.TryWriteBytes(w.AsSpan(40), n); d[pfad] = w;
        var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) foreach (var (name, v) in d) { using var s = z.CreateEntry(name).Open(); s.Write(v); }
        ms.Position = 0; var vor = GC.GetAllocatedBytesForCurrentThread(); SpielklangPaket.Lesen(ms); var mehr = GC.GetAllocatedBytesForCurrentThread() - vor; Assert.True(mehr < 4L * n, $"{mehr / 1_000_000} MB belegt, Datei hat {n / 1_000_000} MB");
    }

    [Fact(DisplayName = "T-0824k: SCHEMA.md nennt jedes Feld aus spielklang.json, und das Paket hat jedes genannte Feld")]
    public void Schema_stimmt()
    {
        var o = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(o, "Trendo.sln"))) o = Path.GetDirectoryName(o)!;
        var doc = File.ReadAllText(Path.Combine(o, "docs", "programme", "spielklang-programm", "SCHEMA.md")); var plan = JsonNode.Parse(SpielklangPaket.Dateien(SpielKlang.Lesen(SpielKlang.Json(SpielKlang.BeispielBuch())), "Beispiel")["spielklang.json"])!; var felder = new HashSet<string>();
        void Sammeln(JsonNode? n, string pfad) { if (n is JsonArray a) foreach (var x in a) Sammeln(x, pfad); else if (n is JsonObject j) foreach (var (k, v) in j) { if (!pfad.EndsWith("/spuren", StringComparison.Ordinal) || !pfad.Contains("abschnitte", StringComparison.Ordinal)) felder.Add(k); Sammeln(v, pfad + "/" + k); } }
        Sammeln(plan, ""); Assert.All(felder, f => Assert.True(doc.Contains($"`{f}`") || doc.Contains($"`{f}[]`"), f));
        var tabelle = doc[doc.IndexOf("## Plan", StringComparison.Ordinal)..doc.IndexOf("## Abspielen", StringComparison.Ordinal)]; var werte = new[] { "trendo-spielklang", "null", "ogg", "aeltester", "leisester", "keiner", "schlag", "takt", "ende", "effekte", "sprache", "umgebung", "oberflaeche", "summe" };
        Assert.All(System.Text.RegularExpressions.Regex.Matches(tabelle, "`([a-z_-]+)([[][]])?`").Select(m => m.Groups[1].Value).Except(werte), f => Assert.Contains(f, felder));
        Assert.Contains("kleinsten `ab_lage`", doc); Assert.Contains("sinkt nichts", doc);
    }

    // ---------------- 3: Blender endet wirklich ----------------

    sealed class Melder(Action tu) : IProgress<double> { public void Report(double value) => tu(); }

    [Theory(DisplayName = "T-0824k 3: Abbruch und ein Fehler beim Melden beenden den gestarteten Prozess samt Kindern")]
    [InlineData(true), InlineData(false)]
    public async Task Blender_endet(bool abbruch)
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("Ersatzprogramm ist eine Windows-Befehlsdatei."); return; }
        using var t = TempDir.Create("trendo-ui-"); var marke = Path.Combine(t.Path, "fertig.txt"); var cmd = Path.Combine(t.Path, "ersatz.cmd"); var py = Path.Combine(t.Path, "leer.py"); File.WriteAllText(py, "");
        // T-0826c: Das Ersatzprogramm schreibt die Marke erst, wenn der Test es nach dem Abbruch ausdrücklich erlaubt („weiter.txt“). Vorher lief es
        // fest 3 s: Las Trendo unter Volllast die erste Zeile erst danach (Volltest 0142c: 7,6 s bis zum Abbruch), war es schon fertig – rot, obwohl richtig
        // beendet. Jetzt gilt: Lebt der Prozess nach dem Abbruch noch, sieht er die Erlaubnis und schreibt die Marke – egal wie langsam der Rechner ist.
        var weiter = Path.Combine(t.Path, "weiter.txt");
        File.WriteAllText(cmd, $"@echo off\r\necho TRENDO_FORTSCHRITT 0.1\r\nset n=0\r\n:warten\r\nif exist \"{weiter}\" goto weiter\r\nset /a n+=1\r\nif %n% geq 120 exit /b 1\r\nping -n 2 127.0.0.1 >nul\r\ngoto warten\r\n:weiter\r\necho x> \"{marke}\"\r\necho TRENDO_OK\r\n"); using var cts = new CancellationTokenSource(); var gemeldet = 0;
        var sha = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(py))); var lauf = Trendo.Core.DreiD.BlenderLauf.Starten(cmd, [], [(py, sha)], new Melder(() => { gemeldet++; if (abbruch) cts.Cancel(); else throw new InvalidOperationException("Ansicht ist zu"); }), null, cts.Token);
        if (abbruch) await Assert.ThrowsAnyAsync<OperationCanceledException>(() => lauf); else Assert.Equal("Ansicht ist zu", (await Assert.ThrowsAsync<InvalidOperationException>(() => lauf)).Message);
        Assert.Equal(1, gemeldet); File.WriteAllText(weiter, "x"); await Task.Delay(5000); Assert.False(File.Exists(marke), "Das Programm lief weiter.");
    }
}
