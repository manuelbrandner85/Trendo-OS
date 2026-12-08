using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Kreativ;
using Trendo.Core.Spiele.Pixel;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0824a: Pixel-Spiele – Regeln, Vorlagen, Wiederholbarkeit, Vergleich Studio gegen HTML und Godot, Einlesen fremder Dateien, Exporte.</summary>
public class T0824aPixelTests(ITestOutputHelper log)
{
    internal static PixelDaten D(string id) => PixelBau.Daten(Spiel(id));
    internal static PixelSpiel Spiel(string id) => id == "alles" ? Alles("seite") : id == "alles-oben" ? Alles("oben") : id == "alles-weltraum" ? Alles("weltraum") : PixelVorlagen.Neu(id, "test-" + id);

    /// <summary>Prüfspiel: jedes Verhalten, jeder Auslöser und jede Folge kommen vor.</summary>
    static PixelSpiel Alles(string ansicht)
    {
        var s = PixelVorlagen.Neu("leer", "test-alles"); s.Ansicht = ansicht; var b = s.Bilder[0].Id; s.Regeln.Clear(); s.Arten.Clear();
        s.Bilder.Add(new() { Id = "gross", Name = "Groß", W = 24, H = 32, Fps = 7, Ebenen = [new() { Name = "a" }, new() { Name = "b", Sichtbar = false }], Bilder = [[new('3', 768), new('4', 768)], [new('5', 768), new('6', 768)]] });
        s.Bilder.Add(new() { Id = "klein", Name = "Klein", W = 8, H = 8, Ebenen = [new() { Name = "a" }], Bilder = [[new('7', 64)]] });
        foreach (var v in PixelSpiel.Verhalten) s.Arten.Add(new() { Id = v.Id, Name = v.Name, Bild = v.Id is "boss" ? "gross" : v.Id is "schuss" or "wellen" ? "klein" : b, Verhalten = v.Id, Tempo = 47, Leben = 2, Takt = 9 });
        foreach (var a in s.Arten) if (a.Id is "laeuft" or "boss" or "fliegt") a.Feuert = "schuss";
        s.Arten.Add(new() { Id = "kiste", Name = "Kiste", Bild = b, Fest = true });
        s.Spieler.Schuss = "schuss"; s.Spieler.Leben = 9; s.Spieler.BildLauf = "klein";
        PixelTat T(string was, int n = 1, string art = "", string text = "") => new() { Was = was, N = n, Art = art, Text = text };
        void R(string wenn, string art, int n, params PixelTat[] d) => s.Regeln.Add(new() { Id = "r" + s.Regeln.Count, Wenn = wenn, Art = art, N = n, Dann = [.. d] });
        R("start", "", 1, T("text", text: "Über „Öl“ – ß? 100 % (ja): 3×4!")); R("beruehrt", "steht", 1, T("sammeln"), T("punkte", 7), T("speichern")); R("beruehrt", "laeuft", 1, T("treffer"), T("hoch", 30));
        R("beruehrt", "kiste", 1, T("weg"), T("verbrauchen", 1, "steht")); s.Regeln[^1].UndArt = "steht";
        if (ansicht == "seite") R("springt", "laeuft", 1, T("schaden"), T("hoch", 50));
        foreach (var a in new[] { "laeuft", "fliegt", "verfolgt", "boss", "wellen", "faellt", "schwebt" }) R("trifft", a, 1, T("schaden"), T("punkte", 3));
        R("besiegt", "laeuft", 1, T("erzeugen", 1, "steht")); R("beruehrt", "schuss", 1, T("weg"), T("leben", -1)); R("beruehrt", "verfolgt", 1, T("zurueck")); R("takt", "", 2, T("erzeugen", 1, "faellt")); R("takt", "", 3, T("erzeugen", 1, "wellen"));
        R("takt", "", 11, T("entfernen", 1, "schuss"), T("leben", 2)); R("taste", "", 1, T("punkte", 1)); R("zeit", "", 5, T("erzeugen", 1, "laeuft")); R("punkte", "", 60, T("text", text: "Sechzig")); R("alleweg", "fliegt", 1, T("punkte", 9));
        R("zeit", "", 40, T("weiter")); R("punkte", "", 9999, T("gewonnen")); R("zeit", "", 41, T("verloren"));
        var l = s.Level[0]; var w = ansicht == "weltraum" ? 20 : 34; var hoehe = ansicht == "weltraum" ? 40 : 16;
        l.Boden = [.. Enumerable.Range(0, hoehe).Select(y => new string('.', w))]; l.Hinten = [.. l.Boden]; l.StartX = 4; l.StartY = hoehe - 4; l.Objekte.Clear();
        if (ansicht != "weltraum") { l.Boden[^1] = l.Boden[^2] = new string('0', w / 2) + "...." + new string('0', w - w / 2 - 4); l.Boden[10] = l.Boden[10][..8] + "1111" + l.Boden[10][12..]; l.Boden[13] = l.Boden[13][..20] + "2" + l.Boden[13][21..]; }
        s.Kacheln.Add(new() { Id = "e", Name = "Einweg", Z = "1", Bild = s.Kacheln[0].Bild, Art = "einweg" }); s.Kacheln.Add(new() { Id = "g", Name = "Gefahr", Z = "2", Bild = s.Kacheln[0].Bild, Art = "gefahr" });
        var i = 0; foreach (var a in s.Arten.Where(a => a.Verhalten != "schuss")) { l.Objekte.Add(new() { Art = a.Id, X = 6 + i * 3 % 13, Y = hoehe - 4 - i % 5 }); i++; }
        s.Level.Add(PixelSpiel.Aus(s.Json()).Level[0]); s.Level[1].Id = "l2";
        return s;
    }

    /// <summary>Spielbild als PNG (dreifach vergrößert) in den Ordner TRENDO_T0824A_BILDER.</summary>
    internal static void Foto(PixelLauf s, string name)
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0824A_BILDER") is not { Length: > 0 } dir) return;
        var f = new byte[320 * 180]; s.Male(f); var p = new Pixmap(960, 540);
        for (var i = 0; i < 960 * 540; i++)
        {
            var (r, g, b) = PixelExport.Rgb(s.D.Farben[f[i / 960 / 3 * 320 + i % 960 / 3] - 1]);
            (p.Px[i * 4], p.Px[i * 4 + 1], p.Px[i * 4 + 2], p.Px[i * 4 + 3]) = (r, g, b, 255);
        }
        Directory.CreateDirectory(dir); File.WriteAllBytes(Path.Combine(dir, name + ".png"), PngCodec.Encode(p));
    }
    static byte[] Zufallsband(int saat, int n) { var r = new Random(saat); var o = new byte[n]; byte e = 0; for (var i = 0; i < n; i++) { if (i % 11 == 0) e = (byte)r.Next(64); o[i] = e; } return o; }

    [Theory]
    [InlineData("huepfen", 2)]
    [InlineData("abenteuer", 2)]
    [InlineData("weltraum", 2)]
    [InlineData("leer", 1)]
    public void Jede_Vorlage_wird_bis_zum_Ziel_gespielt(string id, int level)
    {
        var d = D(id); var e = PixelBot.Suche(d, maxMs: 240_000);
        Assert.True(e.Geschafft, $"{id}: nur {e.Level} Level, {e.Band.Length} Schritte");
        Assert.Equal(level, e.Level);
        // Das gefundene Band noch einmal von vorn abspielen: gleiche Eingaben, gleiches Ende
        var s = new PixelLauf(d); var lv = -1;
        for (var t = 0; t < e.Band.Length; t++) { s.Schritt(e.Band[t]); if (s.T == 200 && s.Lv != lv) { lv = s.Lv; Foto(s, $"{id}-level{lv + 1}"); } if (t % 600 == 599) Foto(s, $"{id}-{t / 60 + 1}s"); }
        Foto(s, id + "-ziel");
        Assert.Equal((1, e.Punkte, e.Leben), (s.Modus, s.Punkte, s.Leben));
        Assert.NotEqual(0, s.Klang & 32);
        log.WriteLine($"{id}: Ziel nach {e.Band.Length / 60} s, {e.Punkte} Punkte, {e.Leben} Leben");
    }

    [Theory]
    [InlineData("huepfen")]
    [InlineData("abenteuer")]
    [InlineData("weltraum")]
    public void Jede_Vorlage_kann_verloren_werden(string id)
    {
        var d = D(id); var band = PixelBot.Niederlage(d); Assert.NotNull(band);
        var s = new PixelLauf(d); foreach (var b in band) s.Schritt(b);
        Foto(s, id + "-verloren");
        Assert.Equal((2, 0), (s.Modus, s.Leben));
        log.WriteLine($"{id}: verloren nach {band.Length / 60} s");
    }

    /// <summary>Bänder für die Vergleichsläufe: Sieg, Niederlage und wildes Drücken.</summary>
    static IEnumerable<(string Name, byte[] Band)> Baender(string id, PixelDaten d)
    {
        if (!id.StartsWith("alles", StringComparison.Ordinal)) { yield return ("sieg", PixelBot.Suche(d, maxMs: 240_000).Band); if (id != "leer") yield return ("niederlage", PixelBot.Niederlage(d)!); }
        yield return ("zufall1", Zufallsband(1, 2700)); yield return ("zufall2", Zufallsband(2, 2700));
    }

    [Theory]
    [InlineData("huepfen")]
    [InlineData("abenteuer")]
    [InlineData("weltraum")]
    [InlineData("alles")]
    [InlineData("alles-oben")]
    [InlineData("alles-weltraum")]
    public void Html_Datei_spielt_Schritt_fuer_Schritt_wie_das_Studio(string id)
    {
        if (EchtWerkzeuge.Node() is not { } node) { Ueberspringen.Weil("Node.js fehlt."); return; }
        using var t = TempDir.Create("trendo-ui-"); var spiel = Spiel(id); var d = PixelBau.Daten(spiel); File.WriteAllText(Path.Combine(t.Path, "spiel.html"), PixelExport.Html(spiel));
        File.WriteAllText(Path.Combine(t.Path, "lauf.js"), """
            const fs = require("fs"), h = fs.readFileSync("spiel.html", "utf8"), m = { exports: {} };
            const daten = JSON.parse(h.split('id="daten">')[1].split("</script>")[0]), code = h.split("<script>\n")[1].split("</script>")[0];
            new Function("module", code)(m);
            const s = new m.exports.Lauf(daten), aus = [];
            for (const e of fs.readFileSync("band.txt", "utf8").split(",")) { s.schritt(+e); aus.push(s.summe()); }
            const f = new Uint8Array(57600); s.male(f); fs.writeFileSync("summen.txt", aus.join("\n")); fs.writeFileSync("bild.bin", f);
            """);
        foreach (var (name, band) in Baender(id, d))
        {
            File.WriteAllText(Path.Combine(t.Path, "band.txt"), string.Join(",", band));
            using (var p = Process.Start(new ProcessStartInfo(node, "lauf.js") { WorkingDirectory = t.Path, UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true })!)
            { var err = p.StandardError.ReadToEnd(); Assert.True(p.WaitForExit(120_000)); Assert.True(p.ExitCode == 0, err); }
            var summen = File.ReadAllLines(Path.Combine(t.Path, "summen.txt")); Assert.Equal(band.Length, summen.Length);
            var s = new PixelLauf(d);
            for (var i = 0; i < band.Length; i++) { s.Schritt(band[i]); Assert.True(s.Summe().ToString() == summen[i], $"{id}/{name}: anders ab Schritt {i + 1} (Level {s.Lv + 1}, T {s.T})"); }
            var f = new byte[57600]; s.Male(f); Assert.True(f.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(t.Path, "bild.bin"))), $"{id}/{name}: letztes Bild ist anders");
            log.WriteLine($"{id}/{name}: {band.Length} Schritte und letztes Bild gleich (Node, Code aus der HTML-Datei), Ende: {(s.Modus == 1 ? "Ziel" : s.Modus == 2 ? "verloren" : "läuft")}, {s.Punkte} Punkte");
        }
    }

    /// <summary>Die unveränderte HTML-Datei in einem echten Browser (Edge oder Chrome ohne Fenster), nur mit TRENDO_T0824A_BROWSER=Pfad zur Programmdatei.</summary>
    [Fact]
    public void Html_Datei_spielt_im_echten_Browser_wie_das_Studio()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0824A_BROWSER") is not { Length: > 0 } exe) { Ueberspringen.Weil("Echter Browser-Lauf nur mit TRENDO_T0824A_BROWSER."); return; }
        foreach (var id in new[] { "huepfen", "abenteuer", "weltraum" })
        {
            using var t = TempDir.Create("trendo-ui-"); var spiel = Spiel(id); var d = PixelBau.Daten(spiel); var (_, band) = Baender(id, d).First(); var f = Path.Combine(t.Path, "spiel.html");
            File.WriteAllText(f, PixelExport.Html(spiel) + $"<script>{{const e=trendoBand([{string.Join(",", band)}]),p=document.createElement('pre');p.textContent='ERGEBNIS'+e.summen.join(',')+'|'+e.bild.join(',')+'ENDE';document.body.append(p)}}</script>");
            var si = new ProcessStartInfo(exe) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            foreach (var a in new[] { "--headless=new", "--disable-gpu", "--mute-audio", "--no-first-run", "--disable-extensions", "--user-data-dir=" + Path.Combine(t.Path, "profil"), "--dump-dom", new Uri(f).AbsoluteUri }) si.ArgumentList.Add(a);
            using var p = Process.Start(si)!; p.ErrorDataReceived += (_, _) => { }; p.BeginErrorReadLine(); var dom = p.StandardOutput.ReadToEndAsync(); if (!dom.Wait(120_000)) { p.Kill(true); Assert.Fail(id + ": Browser wurde nicht fertig"); } p.WaitForExit(20_000);
            var r = dom.Result.Split("<pre>ERGEBNIS")[1].Split("ENDE")[0].Split('|'); var s = new PixelLauf(d); var summen = r[0].Split(','); Assert.Equal(band.Length, summen.Length);
            for (var i = 0; i < band.Length; i++) { s.Schritt(band[i]); Assert.True(s.Summe().ToString() == summen[i], $"{id}: anders ab Schritt {i + 1}"); }
            var bild = new byte[57600]; s.Male(bild); Assert.Equal(string.Join(",", bild), r[1]); log.WriteLine($"{id}: {band.Length} Schritte und letztes Bild gleich (echter Browser, {Path.GetFileName(exe)})");
        }
    }

    /// <summary>Echter Vergleich mit Godot: sichtbares Fenster, nur mit TRENDO_T0824A_GODOT=Pfad zur Godot-Programmdatei.</summary>
    [Fact]
    public void Godot_Projekt_spielt_Schritt_fuer_Schritt_wie_das_Studio()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0824A_GODOT") is not { Length: > 0 } exe) { Ueberspringen.Weil("Echter Godot-Lauf nur mit TRENDO_T0824A_GODOT."); return; }
        foreach (var id in new[] { "huepfen", "abenteuer", "weltraum", "alles", "alles-oben", "alles-weltraum" })
        {
            using var t = TempDir.Create("trendo-ui-"); var spiel = Spiel(id); var d = PixelBau.Daten(spiel);
            foreach (var (k, v) in PixelExport.Godot(spiel)) { var z = Path.Combine(t.Path, k); Directory.CreateDirectory(Path.GetDirectoryName(z)!); File.WriteAllBytes(z, v); }
            var (name, band) = Baender(id, d).First();
            string F(string n) => Path.Combine(t.Path, n);
            File.WriteAllText(F("band.txt"), string.Join(",", band));
            var si = new ProcessStartInfo(exe) { WorkingDirectory = t.Path, UseShellExecute = false };
            foreach (var a in new[] { "--path", t.Path, "--", "--band=" + F("band.txt"), "--aus=" + F("summen.txt"), "--bild=" + F("bild.png") }) si.ArgumentList.Add(a);
            using (var p = Process.Start(si)!) { if (!p.WaitForExit(180_000)) { p.Kill(true); Assert.Fail(id + ": Godot wurde nicht fertig"); } Assert.Equal(0, p.ExitCode); }
            var summen = File.ReadAllLines(F("summen.txt")); var s = new PixelLauf(d); Assert.Equal(band.Length, summen.Length);
            for (var i = 0; i < band.Length; i++) { s.Schritt(band[i]); Assert.True(s.Summe().ToString() == summen[i], $"{id}/{name}: anders ab Schritt {i + 1} (Level {s.Lv + 1}, T {s.T})"); }
            var f = new byte[57600]; s.Male(f); var bild = PngCodec.Decode(File.ReadAllBytes(F("bild.png"))); var anders = 0; Assert.Equal((320, 180), (bild.W, bild.H));
            for (var i = 0; i < 57600; i++) { var (r, g, b) = PixelExport.Rgb(d.Farben[f[i] - 1]); var q = bild.At(i % 320, i / 320); if ((q.R, q.G, q.B) != (r, g, b)) anders++; }
            if (Environment.GetEnvironmentVariable("TRENDO_T0824A_BILDER") is { Length: > 0 } dir) File.Copy(F("bild.png"), Path.Combine(dir, $"godot-{id}.png"), true);
            log.WriteLine($"{id}/{name}: {band.Length} Schritte gleich (Godot), abweichende Bildpunkte im letzten Bild: {anders}");
            Assert.Equal(0, anders);
        }
    }

    [Fact]
    public void Gleiche_Eingaben_ergeben_denselben_Verlauf_und_Kopien_laufen_gleich_weiter()
    {
        var d = D("alles"); PixelLauf a = new(d), b = new(d); var band = Zufallsband(7, 1500);
        for (var i = 0; i < band.Length; i++) { if (i == 700) b = b.Kopie(); a.Schritt(band[i]); b.Schritt(band[i]); Assert.Equal(a.Summe(), b.Summe()); }
        var c = new PixelLauf(d); foreach (var e in Zufallsband(8, 1500)) c.Schritt(e);
        Assert.NotEqual(a.Summe(), c.Summe());
    }

    // ---- Regeln im Einzelnen ----
    [Fact]
    public void Tor_bleibt_ohne_Schluessel_zu_und_geht_mit_Schluessel_auf()
    {
        var s = PixelVorlagen.Neu("abenteuer", "t"); s.Level.RemoveAt(1); var l = s.Level[0]; l.Objekte.Clear(); l.StartX = 20; l.StartY = 11; l.Objekte.Add(new() { Art = "tor", X = 23, Y = 11 });
        l.Objekte.Add(new() { Art = "schluessel", X = 14, Y = 11 });
        var lauf = new PixelLauf(PixelBau.Daten(s)); var tor = s.Arten.FindIndex(a => a.Id == "tor");
        for (var i = 0; i < 120; i++) lauf.Schritt(PixelLauf.Rechts);
        Assert.Equal(1, lauf.Zahl(tor)); Assert.True(lauf.X >> 8 < 23 * 16); // steht davor
        for (var i = 0; i < 180; i++) lauf.Schritt(PixelLauf.Links);
        Assert.Equal(1, lauf.Sam[s.Arten.FindIndex(a => a.Id == "schluessel")]);
        for (var i = 0; i < 260; i++) lauf.Schritt(PixelLauf.Rechts);
        Assert.Equal(0, lauf.Zahl(tor)); Assert.Equal(0, lauf.Sam[s.Arten.FindIndex(a => a.Id == "schluessel")]); Assert.True(lauf.X >> 8 > 24 * 16);
    }

    [Fact]
    public void Draufspringen_besiegt_seitlich_beruehren_kostet_ein_Leben()
    {
        var s = PixelVorlagen.Neu("huepfen", "t"); s.Level.RemoveAt(1); var l = s.Level[0]; l.Objekte.Clear(); l.Objekte.Add(new() { Art = "igel", X = 8, Y = 10 }); s.ArtOf("igel")!.Tempo = 0;
        var d = PixelBau.Daten(s); var a = new PixelLauf(d); for (var i = 0; i < 120; i++) a.Schritt(PixelLauf.Rechts);
        Assert.Equal((2, 0), (a.Leben, a.Punkte));
        l.StartX = 8; l.StartY = 6; var b = new PixelLauf(PixelBau.Daten(s)); for (var i = 0; i < 90; i++) b.Schritt(0);
        Assert.Equal((3, 50, 0), (b.Leben, b.Punkte, b.Zahl(s.Arten.FindIndex(x => x.Id == "igel"))));
    }

    [Fact]
    public void Einweg_Brett_traegt_von_oben_und_laesst_von_unten_durch()
    {
        var s = PixelVorlagen.Neu("huepfen", "t"); s.Level.RemoveAt(1); var l = s.Level[0]; l.Objekte.Clear(); l.StartX = 12; l.StartY = 10; s.Spieler.Sprung = 80;
        var lauf = new PixelLauf(PixelBau.Daten(s)); lauf.Schritt(0); lauf.Schritt(0); lauf.Schritt(0);
        for (var i = 0; i < 120; i++) lauf.Schritt(i < 40 ? PixelLauf.A : 0);
        Assert.Equal(7 * 16, lauf.Y >> 8); // steht auf dem Brett in Reihe 8
    }

    [Fact]
    public void Regeltext_ist_ein_Satz_und_jede_Vorlage_ist_fehlerfrei()
    {
        var s = PixelVorlagen.Neu("abenteuer", "t");
        Assert.Equal("Wenn der Spieler „Truhe“ berührt und der Spieler 3 × „Kristall“ hat, dann gibt es 500 Punkte und ist das Spiel gewonnen.", s.RegelText(s.Regeln[^1]));
        foreach (var v in PixelVorlagen.Alle) { var x = PixelVorlagen.Neu(v.Id, "k"); Assert.Null(x.Problem()); Assert.Empty(x.Hinweise()); Assert.Equal(x.Summe(), PixelSpiel.Aus(JsonNode.Parse(x.Json().ToJsonString())).Summe()); }
        Assert.Equal(PixelSchrift.Vorrat.Length, PixelSchrift.Zeilen.Length); Assert.Equal(('♥', '×'), (PixelSchrift.Vorrat[PixelSchrift.Herz], PixelSchrift.Vorrat[PixelSchrift.Mal]));
        Assert.All(PixelSchrift.Zeilen, z => Assert.Equal(7, z.Length));
    }

    [Fact]
    public void Kaputte_Spieldaten_werden_mit_klarem_Satz_abgelehnt()
    {
        void Nein(string teil, Action<PixelSpiel> f) { var s = PixelVorlagen.Neu("huepfen", "t"); f(s); var p = s.Problem(); Assert.NotNull(p); Assert.Contains(teil, p); Assert.Throws<ArgumentException>(() => PixelBau.Daten(s)); }
        Nein("fehlen Teile", s => s.Bilder = null!); Nein("fehlen Teile", s => s.Level.Add(null!)); Nein("keine Farbe", s => s.Farben[0] = "rot"); Nein("doppelt", s => s.Bilder[1].Id = s.Bilder[0].Id);
        Nein("falsche Größe", s => s.Bilder[0].Bilder[0][0] = "..."); Nein("nicht in der Palette", s => s.Bilder[0].Bilder[0][0] = new string('z', 256)); Nein("Seitenlängen", s => s.Bilder[0].W = 100000);
        Nein("nicht rechteckig", s => s.Level[0].Boden[3] = "...."); Nein("Kachel, die es nicht gibt", s => s.Level[0].Boden[0] = new string('z', s.Level[0].W)); Nein("neben der Karte", s => s.Level[0].Objekte[0].X = 999);
        Nein("nicht mehr gibt", s => s.Level[0].Objekte[0].Art = "x"); Nein("unbekannten Auslöser", s => s.Regeln[0].Wenn = "system"); Nein("unbekannte Folge", s => s.Regeln[0].Dann[0].Was = "starte"); Nein("Figur wählen", s => s.Regeln[1].Art = "x");
        Nein("kein Schuss", s => s.Spieler.Schuss = "igel"); Nein("wenn es still", s => s.ArtOf("igel")!.Fest = true); Nein("Kennung", s => s.Kennung = "../x"); Nein("genau 20 Felder", s => { s.Ansicht = "weltraum"; s.Regeln.RemoveAll(r => r.Wenn == "springt"); });
    }

    // ---- Einlesen ----
    static byte[] Png(int w, int h, Func<int, int, (byte, byte, byte, byte)> f) { var p = new Pixmap(w, h); for (var i = 0; i < w * h; i++) (p.Px[i * 4], p.Px[i * 4 + 1], p.Px[i * 4 + 2], p.Px[i * 4 + 3]) = f(i % w, i / w); return PngCodec.Encode(p); }

    [Fact]
    public void Png_wird_zerlegt_und_die_Palette_waechst_bis_zur_Grenze()
    {
        var s = PixelVorlagen.Neu("leer", "t"); var vorher = s.Bilder.Count;
        var (b, h) = PixelImport.Bild(s, PixelImport.Png(Png(48, 16, (x, _) => x >= 32 ? ((byte)0, (byte)0, (byte)0, (byte)0) : x < 16 ? ((byte)255, (byte)0, (byte)1, (byte)255) : ((byte)0xe9, (byte)0xb9, (byte)0x3c, (byte)255))), "Test", 16, 16, "eigene Datei");
        Assert.Equal((2, vorher + 1, 31), (b.Bilder.Count, s.Bilder.Count, s.Farben.Count)); Assert.Equal(new string('G', 256), b.Bilder[1][0]); Assert.Contains("1 neue Farbe", string.Join(" ", h)); Assert.Null(s.Problem());
        var (_, h2) = PixelImport.Bild(s, PixelImport.Png(Png(16, 16, (x, y) => ((byte)(x * 16), (byte)(y * 16), 99, 255))), "Bunt", 16, 16, "");
        Assert.Equal(PixelSpiel.MaxFarben, s.Farben.Count); Assert.Contains("Palette ist voll", string.Join(" ", h2)); Assert.Null(s.Problem());
        Assert.Contains("nicht in Bilder", Assert.Throws<ArgumentException>(() => PixelImport.Bild(s, new Pixmap(17, 16), "x", 16, 16, "")).Message);
        Assert.Contains("durchsichtig", Assert.Throws<ArgumentException>(() => PixelImport.Bild(s, new Pixmap(16, 16), "x", 16, 16, "")).Message);
    }

    [Fact]
    public void Riesige_und_kaputte_Png_werden_vor_dem_Entpacken_abgelehnt()
    {
        var gut = Png(16, 16, (_, _) => (1, 2, 3, 255)); var gelesen = 0; Pixmap L(byte[] d) { gelesen++; return PngCodec.Decode(d); }
        var riesig = (byte[])gut.Clone(); riesig[16] = 0x7f; Assert.Contains("höchstens", Assert.Throws<InvalidDataException>(() => PixelImport.Png(riesig, L)).Message);
        var minus = (byte[])gut.Clone(); minus[16] = 0xff; Assert.Throws<InvalidDataException>(() => PixelImport.Png(minus, L));
        Assert.Throws<InvalidDataException>(() => PixelImport.Png("GIF89a"u8.ToArray(), L)); Assert.Throws<InvalidDataException>(() => PixelImport.Png(new byte[PixelImport.MaxBildBytes + 1], L));
        Assert.Equal(0, gelesen);
        Assert.Throws<InvalidDataException>(() => PixelImport.Png(gut[..60], L));
    }

    static byte[] Satzbild => Png(34, 16, (x, y) => x is 16 or 17 ? ((byte)0, (byte)0, (byte)0, (byte)0) : x < 16 ? (y < 8 ? ((byte)255, (byte)0, (byte)0, (byte)255) : ((byte)0, (byte)255, (byte)0, (byte)255)) : ((byte)0, (byte)0, (byte)255, (byte)255));
    static string Csv(int w, int h, Func<int, int, uint> f) => string.Join(",", Enumerable.Range(0, w * h).Select(i => f(i % w, i / w)));
    static byte[] Tmx(int w, int h, string daten, string attr = "encoding=\"csv\"", string satz = "<image source=\"satz.png\" width=\"34\" height=\"16\"/><tile id=\"1\"><properties><property name=\"fest\" type=\"bool\" value=\"true\"/></properties></tile>", string karte = "", string kopf = "") =>
        Encoding.UTF8.GetBytes($"<?xml version=\"1.0\"?>{kopf}<map orientation=\"orthogonal\" width=\"{w}\" height=\"{h}\" tilewidth=\"16\" tileheight=\"16\" {karte}><tileset firstgid=\"1\" name=\"Wiese\" tilewidth=\"16\" tileheight=\"16\" spacing=\"2\" columns=\"2\">{satz}</tileset>" +
            $"<layer name=\"Hintergrund\" width=\"{w}\" height=\"{h}\"><data encoding=\"csv\">{Csv(w, h, (_, _) => 1)}</data></layer><layer name=\"Boden\" width=\"{w}\" height=\"{h}\"><data {attr}>{daten}</data></layer></map>");
    static byte[]? Ordner(string n) => n == "satz.png" ? Satzbild : null;

    [Fact]
    public void Tiled_Karte_kommt_als_neues_Level_dazu()
    {
        var s = PixelVorlagen.Neu("leer", "t"); var alt = s.Level[0].Boden.ToList();
        var (l, h) = PixelImport.Tiled(s, Tmx(24, 14, Csv(24, 14, (x, y) => y == 13 ? 2u : x == 5 && y == 5 ? 1 | 0x40000000u : 0)), "Wiese", Ordner, "CC0, Testbild");
        Assert.Equal((2, 24, 14), (s.Level.Count, l.W, l.H)); Assert.Equal(alt, s.Level[0].Boden); Assert.Null(s.Problem());
        PixelKachel K(char c) => s.Kacheln.Single(k => k.Z[0] == c); string Px(char c) => s.BildOf(K(c).Bild)!.Bilder[0][0];
        Assert.Equal("fest", K(l.Boden[13][0]).Art); Assert.Equal("frei", K(l.Hinten[0][0]).Art);
        Assert.Equal(Px(l.Hinten[0][0])[..16], Px(l.Boden[5][5])[^16..]); // gespiegelt: oben ist jetzt unten
        Assert.NotEqual(Px(l.Boden[5][5])[0], Px(l.Boden[5][5])[^1]); Assert.Equal((0, 12), (l.StartX, l.StartY)); Assert.Contains(h, x => x.Contains("Eigenschaft „fest“"));
        Assert.All(s.Bilder.TakeLast(3), b => Assert.Equal("CC0, Testbild", b.Herkunft));
        _ = new PixelLauf(PixelBau.Daten(s));
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("zlib", " compression=\"zlib\"")]
    [InlineData("gzip", " compression=\"gzip\"")]
    public void Tiled_liest_gepackte_Daten_und_lehnt_Packbomben_ab(string art, string attr)
    {
        string Pack(byte[] d) { using var m = new MemoryStream(); using (Stream z = art == "zlib" ? new ZLibStream(m, CompressionLevel.Optimal, true) : art == "gzip" ? new GZipStream(m, CompressionLevel.Optimal, true) : new MemoryStream()) { if (art == "") m.Write(d); else z.Write(d); } return Convert.ToBase64String(m.ToArray()); }
        var roh = new byte[20 * 12 * 4]; roh[0] = 2; var s = PixelVorlagen.Neu("leer", "t");
        var (l, _) = PixelImport.Tiled(s, Tmx(20, 12, Pack(roh), "encoding=\"base64\"" + attr), "K", Ordner, ""); Assert.NotEqual('.', l.Boden[0][0]);
        var summe = s.Summe(); var uhr = Stopwatch.StartNew();
        Assert.Throws<InvalidDataException>(() => PixelImport.Tiled(s, Tmx(20, 12, Pack(new byte[art == "" ? 5000 : 200_000_000]), "encoding=\"base64\"" + attr), "K", Ordner, ""));
        Assert.True(uhr.ElapsedMilliseconds < 20_000); Assert.Equal(summe, s.Summe());
    }

    [Fact]
    public void Feindliche_Tiled_Dateien_aendern_nichts()
    {
        var s = PixelVorlagen.Neu("leer", "t"); var summe = s.Summe(); var gefragt = new List<string>();
        byte[]? O(string n) { gefragt.Add(n); return Ordner(n); }
        void Nein(byte[] d, string teil) { var e = Assert.Throws<InvalidDataException>(() => PixelImport.Tiled(s, d, "x", O, "")); Assert.Contains(teil, e.Message); Assert.Equal(summe, s.Summe()); }
        var leer = Csv(20, 12, (_, _) => 0u);
        foreach (var pfad in new[] { "../../geheim.png", "C:/Windows/x.png", "\\\\server\\x.png", "ordner/x.png", "http://x/y.png" }) Nein(Tmx(20, 12, leer, satz: $"<image source=\"{pfad}\"/>"), "anderen Ordner");
        Assert.Empty(gefragt);
        Nein(Tmx(20, 12, leer, satz: "<image source=\"fehlt.png\"/>"), "liegt nicht neben");
        Nein(Tmx(20, 12, leer, kopf: "<!DOCTYPE map [<!ENTITY a \"aaaa\"><!ENTITY b \"&a;&a;\">]>"), "beschädigt");
        Nein(Tmx(20, 12, leer, karte: "infinite=\"1\""), "Endlose"); Nein(Encoding.UTF8.GetBytes("<map orientation=\"orthogonal\" width=\"99999\" height=\"99999\"/>"), "höchstens");
        Nein(Tmx(20, 12, "1,2,3"), "fehlen"); Nein(Tmx(20, 12, leer + ",1"), "beschädigt"); Nein(Tmx(20, 12, "x"), "beschädigt"); Nein(Tmx(20, 12, Csv(20, 12, (_, _) => 900)), "außerhalb"); Nein(Tmx(20, 12, "AAAA", "encoding=\"base64\" compression=\"zstd\""), "Packart");
        Nein("<svg/>"u8.ToArray(), "keine Tiled"); Nein("{}"u8.ToArray(), "keine Tiled"); Nein("[1]"u8.ToArray(), "keine Tiled"); Nein("{\"layers\":"u8.ToArray(), "beschädigt"); Nein(new byte[PixelImport.MaxKarteBytes + 1], "5 MB");
        Nein(Encoding.UTF8.GetBytes(new string('[', 200_000)), "beschädigt"); Nein(Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("<map>", 60)) + string.Concat(Enumerable.Repeat("</map>", 60))), "tief");
        Nein(Encoding.UTF8.GetBytes("{\"layers\":[{\"type\":\"tilelayer\",\"data\":[1,\"x\"]}],\"tilesets\":[],\"width\":2,\"height\":1,\"tilewidth\":16,\"tileheight\":16}"), "beschädigt");
    }

    [Fact]
    public void Tiled_Json_aus_Trendo_selbst_laesst_sich_lesen()
    {
        var j = new JsonObject
        {
            ["orientation"] = "orthogonal", ["infinite"] = false, ["width"] = 10, ["height"] = 8, ["tilewidth"] = 8, ["tileheight"] = 8,
            ["tilesets"] = new JsonArray(new JsonObject { ["firstgid"] = 1, ["name"] = "S", ["tilewidth"] = 8, ["tileheight"] = 8, ["columns"] = 4, ["image"] = "satz.png" }),
            ["layers"] = new JsonArray(new JsonObject { ["type"] = "tilelayer", ["name"] = "Karte", ["width"] = 10, ["height"] = 8, ["data"] = new JsonArray([.. Enumerable.Range(0, 80).Select(i => (JsonNode)(i >= 70 ? 1 : 0))]) }, new JsonObject { ["type"] = "objectgroup", ["objects"] = new JsonArray(new JsonObject()) }),
        };
        var s = PixelVorlagen.Neu("leer", "t"); var (l, h) = PixelImport.Tiled(s, Encoding.UTF8.GetBytes(j.ToJsonString()), "K", Ordner, "");
        Assert.Equal((20, 12), (l.W, l.H)); Assert.Equal("fest", s.Kacheln.Single(k => k.Z[0] == l.Boden[7][0]).Art);
        foreach (var t in new[] { "ergänzt", "umgerechnet", "Objekte aus Tiled", "vorderen Ebene" }) Assert.Contains(h, x => x.Contains(t));
    }

    // ---- Exporte ----
    [Fact]
    public void Html_ist_eine_Datei_ohne_Netz_und_Namen_brechen_nicht_aus()
    {
        var s = PixelVorlagen.Neu("huepfen", "t"); s.Name = "</script><img src=x onerror=alert(1)>"; s.Bilder[0].Herkunft = "--><script>alert(2)</script>"; s.Regeln[0].Dann[0].Text = "</script><b>";
        var h = PixelExport.Html(s);
        Assert.DoesNotContain("<img", h); Assert.DoesNotContain("alert(2)</script>", h); Assert.Equal(3, h.Split("</script>").Length - 1); Assert.Equal(3, h.Split("<script").Length - 1); // Spieldaten, Tondaten (T-0824i), Code
        Assert.DoesNotContain("http://", h); Assert.DoesNotContain("https://", h); Assert.Contains("default-src 'none'", h); Assert.True(h.Length < 900_000);
    }

    [Fact]
    public void Godot_Dateien_und_Bilderbogen_sind_vollstaendig_und_immer_gleich()
    {
        var s = PixelVorlagen.Neu("weltraum", "t"); s.Name = "A\"\n[x]\nb=1"; var g = PixelExport.Godot(s);
        Assert.Contains("config/name=\"A'[x]b=1\"\n", Encoding.UTF8.GetString(g["project.godot"])); Assert.Contains("LIZENZEN.txt", g.Keys); Assert.Equal(PixelExport.Zip(g), PixelExport.Zip(PixelExport.Godot(s)));
        var (png, json) = PixelExport.Bogen(s); var bild = PngCodec.Decode(png); var j = JsonNode.Parse(json)!; var f = j["frames"]!.AsArray();
        Assert.Equal(s.Bilder.Sum(b => b.Bilder.Count), f.Count); Assert.Equal((bild.W, bild.H), ((int)j["meta"]!["size"]!["w"]!, (int)j["meta"]!["size"]!["h"]!));
        // Rückweg: Schiff aus dem Bogen ausschneiden und vergleichen
        var r = f.First(x => (string)x!["filename"]! == "schiff 1")!["frame"]!; var t = s.BildOf("schiff")!.Zusammen(1);
        for (var i = 0; i < 256; i++) { var q = bild.At((int)r["x"]! + i % 16, (int)r["y"]! + i / 16); Assert.Equal(t[i] == '.', q.A == 0); if (q.A != 0) Assert.Equal(PixelExport.Rgb(s.Farben[PixelSpiel.Zeichen.IndexOf(t[i]) - 1]), (q.R, q.G, q.B)); }
    }

    // ---------------- Malen und umbauen ----------------

    static string Malen(string werkzeug, int x0, int y0, int x1, int y1, bool sx = false, bool sy = false, string? feld = null) => new(PixelMalen.Strich((feld ?? new('.', 16)).ToCharArray(), 4, 4, werkzeug, x0, y0, x1, y1, '3', sx, sy));

    [Fact]
    public void Werkzeuge_malen_genau_die_erwarteten_Punkte()
    {
        Assert.Equal("3....3....3....3", Malen("linie", 0, 0, 3, 3)); Assert.Equal("33333..33..33333", Malen("rechteck", 0, 0, 3, 3)); Assert.Equal("3..3............", Malen("stift", 0, 0, 0, 0, sx: true));
        Assert.Equal("3..3........3..3", Malen("stift", 0, 0, 0, 0, true, true)); Assert.Equal("3...........3...", Malen("stift", 0, 0, 0, 0, sy: true));
        Assert.Equal("331.331.111.....", Malen("fuellen", 0, 0, 0, 0, feld: "..1...1.111.....")); // Füllen hält an der Grenze an
        Assert.Equal("1...............", Malen("schieben", 3, 3, 0, 0, feld: "...............1")); Assert.Equal("................", Malen("radierer", 0, 0, 3, 0, feld: "1111............"));
    }

    [Fact]
    public void Drehen_Ebenen_und_Einzelbilder_bleiben_zusammen()
    {
        var b = PixelBild.Leer("b", "B", 8, 8); b.Bilder[0][0] = "1" + new string('.', 63); var vorher = b.Bilder[0][0];
        PixelMalen.Drehen(b, "rechts"); Assert.Equal(7, b.Bilder[0][0].IndexOf('1')); PixelMalen.Drehen(b, "rechts"); Assert.Equal(63, b.Bilder[0][0].IndexOf('1')); PixelMalen.Drehen(b, "waagerecht"); PixelMalen.Drehen(b, "senkrecht"); Assert.Equal(vorher, b.Bilder[0][0]);
        PixelMalen.EbeneDazu(b); PixelMalen.BildDazu(b, 0); b.Bilder[1][1] = new('2', 64); Assert.Equal((2, 2, 6), (b.Bilder.Count, b.Ebenen.Count, b.Fps)); Assert.All(b.Bilder, f => Assert.Equal(2, f.Count));
        Assert.Equal(vorher, b.Zusammen(0)); Assert.Equal(new('2', 64), b.Zusammen(1)); Assert.Equal(0, PixelMalen.EbeneTauschen(b, 1, -1)); Assert.Equal("12", b.Zusammen(1)[..2]);
        Assert.Equal(0, PixelMalen.BildTauschen(b, 1, -1)); Assert.Equal('2', b.Zusammen(0)[1]); PixelMalen.BildWeg(b, 0); PixelMalen.EbeneWeg(b, 0); Assert.Equal(vorher, b.Zusammen(0));
        Assert.Throws<InvalidOperationException>(() => PixelMalen.BildWeg(b, 0)); Assert.Throws<InvalidOperationException>(() => PixelMalen.EbeneWeg(b, 0));
        for (var i = 1; i < PixelSpiel.MaxEinzelbilder; i++) PixelMalen.BildDazu(b, 0);
        Assert.Throws<ArgumentException>(() => PixelMalen.BildDazu(b, 0)); Assert.Throws<ArgumentException>(() => PixelMalen.Drehen(PixelBild.Leer("c", "C", 16, 32), "rechts"));
    }

    [Fact]
    public void Loeschen_und_Groesse_lassen_das_Spiel_gueltig()
    {
        foreach (var id in new[] { "huepfen", "abenteuer", "weltraum" })
        {
            var s = PixelVorlagen.Neu(id, "t"); Assert.Throws<InvalidOperationException>(() => PixelMalen.BildLoeschen(s, s.Spieler.Bild));
            foreach (var k in s.Kacheln.ToList()) { PixelMalen.KachelLoeschen(s, k.Id); Assert.Null(s.Problem()); }
            foreach (var a in s.Arten.ToList()) { PixelMalen.ArtLoeschen(s, a.Id); Assert.Null(s.Problem()); }
            Assert.All(s.Level, l => Assert.Empty(l.Objekte)); PixelMalen.LevelNeu(s); PixelMalen.LevelNeu(s, s.Level[0]); Assert.Null(s.Problem()); Assert.Equal(s.Level.Count, s.Level.Select(l => l.Id).Distinct().Count());
        }
        var q = PixelVorlagen.Neu("huepfen", "t"); var l = q.Level[0]; var (h, unten, y) = (l.H, l.Boden[^1], l.StartY); PixelMalen.LevelGroesse(l, l.W, h + 4, true);
        Assert.Equal((h + 4, unten, y + 4), (l.H, l.Boden[^1], l.StartY)); Assert.True(PixelMalen.LevelGroesse(l, PixelSpiel.MinBreite, l.H, true) > 0); Assert.Null(q.Problem()); Assert.Throws<ArgumentException>(() => PixelMalen.LevelGroesse(l, 100_000, 12, true));
    }

    [Fact]
    public void Regel_aus_Worten_kennt_Namen_und_lehnt_Unbekanntes_ab()
    {
        var s = PixelVorlagen.Neu("huepfen", "t"); var a = s.Arten.First(x => x.Verhalten == "steht"); var r = PixelMalen.RegelAusWorten(s, "beruehrt", "„" + a.Name.ToUpperInvariant() + "“", "", "punkte", "", "25", "");
        Assert.Equal((a.Id, "punkte", 25), (r.Art, r.Dann[0].Was, r.Dann[0].N)); s.Regeln.Add(r); Assert.Null(s.Problem());
        Assert.Contains("gibt es in diesem Spiel nicht", Assert.Throws<ArgumentException>(() => PixelMalen.RegelAusWorten(s, "beruehrt", "Drache", "", "punkte", "", "1", "")).Message);
        foreach (var (wenn, dann, zahl) in new[] { ("löschen", "punkte", "1"), ("beruehrt", "programm", "1"), ("beruehrt", "punkte", "viel") }) Assert.Throws<ArgumentException>(() => PixelMalen.RegelAusWorten(s, wenn, a.Name, "", dann, "", zahl, ""));
    }

    [Fact]
    public void Adapter_spiel()
    {
        var ad = Trendo.Core.PromptAction.PromptActions.CreateDefault().Single(a => a.StudioId == "STUDIO-PIXELGAME-01"); Assert.False(ad.CanPerformSideEffect);
        Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["vorlage"] = "rennspiel" }));
        var h = T0823bAdapterLauf.Datei("STUDIO-PIXELGAME-01", "Vorlage: Abenteuer\nTitel: Erikas Insel", "spiel.html"); Assert.Contains("<title>Erikas Insel</title>", h); Assert.Contains("id=\"daten\"", h);
    }
}
