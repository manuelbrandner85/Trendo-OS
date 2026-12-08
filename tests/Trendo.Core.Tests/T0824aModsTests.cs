using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Mods;
using Trendo.Core.Spiele.Pixel;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0824a „Mods für eigene Spiele“: anwenden, ordnen, vergleichen, Pakete schreiben und feindliche Pakete ablehnen.</summary>
public class T0824aModsTests
{
    static ModWerk Werk(string vorlage = "huepfen") => new() { Spiel = ModWerk.AusPixel(PixelVorlagen.Neu(vorlage, "spiel-1")) };
    static JsonObject SpieleDoc(string id = "retro-plattform") => GameDesign.Templates.First(t => t.Id == id).Bible();
    static Mod Mod(ModWerk w, string name) { var m = ModBau.Neu(w); m.Name = name; return m; }
    static PixelSpiel Mit(ModWerk w) => PixelSpiel.Aus(w.Anwenden());
    static byte[] Png(int w, int h, byte r = 200) { var p = new Pixmap(w, h); for (var i = 0; i < w * h; i++) (p.Px[i * 4], p.Px[i * 4 + 1], p.Px[i * 4 + 2], p.Px[i * 4 + 3]) = (r, (byte)(i % 3 * 90), 10, 255); return PngCodec.Encode(p); }
    static byte[] Zip(params (string Name, byte[] Daten)[] d) { using var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) foreach (var (n, b) in d) { using var s = z.CreateEntry(n).Open(); s.Write(b); } return ms.ToArray(); }
    static Dictionary<string, byte[]> Auf(byte[] zip) { using var z = new ZipArchive(new MemoryStream(zip)); return z.Entries.ToDictionary(e => e.FullName, e => { using var s = e.Open(); using var m = new MemoryStream(); s.CopyTo(m); return m.ToArray(); }); }
    /// <summary>Ändert ein gültiges Paket und rechnet auf Wunsch die Prüfsummen neu, damit die eigentliche Prüfung drankommt.</summary>
    static byte[] Umbau(byte[] zip, Action<Dictionary<string, byte[]>, JsonObject> tat, bool summen = true)
    {
        var d = Auf(zip); var m = JsonNode.Parse(d["manifest.json"])!.AsObject(); tat(d, m);
        if (summen) m["dateien"] = new JsonArray([.. d.Where(x => x.Key != "manifest.json").Select(x => (JsonNode)new JsonObject { ["name"] = x.Key, ["bytes"] = x.Value.Length, ["sha256"] = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(x.Value)) })]);
        d["manifest.json"] = Encoding.UTF8.GetBytes(m.ToJsonString()); return Zip([.. d.Select(x => (x.Key, x.Value))]);
    }
    static string Abgelehnt(byte[] zip, ModSpiel s) { var m = Assert.Throws<InvalidDataException>(() => ModPaket.Lade(zip, s)).Message; Assert.StartsWith("Dieses Mod-Paket wird nicht eingelesen: ", m); return m; }

    // ---------------- Anwenden ----------------

    [Theory, InlineData("huepfen"), InlineData("abenteuer"), InlineData("weltraum")]
    public void Alle_Inhalte_zurueckgespielt_ergeben_dasselbe_Spiel_und_dasselbe_Bild(string vorlage)
    {
        var w = Werk(vorlage); var vorher = w.Spiel.Daten!.ToJsonString(); var m = Mod(w, "Alles"); m.Eintraege = w.Original(); Assert.Null(w.Problem()); var s = Mit(w); var o = PixelSpiel.Aus(w.Spiel.Daten);
        foreach (var b in s.Bilder) b.Herkunft = o.BildOf(b.Id)!.Herkunft; Assert.Equal(o.Summe(), s.Summe()); Assert.Equal(vorher, w.Spiel.Daten.ToJsonString());
        PixelLauf a = new(PixelBau.Daten(o)), z = new(PixelBau.Daten(Mit(w))); for (var i = 0; i < 600; i++) { var t = i / 20 % 4 == 0 ? 18 : 2; a.Schritt(t); z.Schritt(t); } Assert.Equal(a.Summe(), z.Summe());
    }

    [Fact]
    public void Der_spaetere_Mod_gewinnt_je_Eintrag_und_Vorrang_dreht_es_um()
    {
        var w = Werk(); var a = Mod(w, "A"); var b = Mod(w, "B"); ModBau.Wert(w, a, "leben", 7); ModBau.Wert(w, a, "sprung", 70); ModBau.Wert(w, b, "leben", 2);
        Assert.Equal((2, 70), (Mit(w).Spieler.Leben, Mit(w).Spieler.Sprung)); var k = Assert.Single(w.Konflikte()); Assert.Equal(("wert:leben", "B"), (k.Schluessel, k.Sieger.Name));
        w.Mods.Reverse(); Assert.Equal(7, Mit(w).Spieler.Leben); w.Vorrang["wert:leben"] = b.Id; Assert.Equal(2, Mit(w).Spieler.Leben); Assert.Equal("B", w.Konflikte()[0].Sieger.Name);
        b.An = false; Assert.Equal(7, Mit(w).Spieler.Leben); Assert.Empty(w.Konflikte()); a.An = false; Assert.Equal(PixelSpiel.Aus(w.Spiel.Daten).Summe(), Mit(w).Summe());
        Assert.Throws<ArgumentException>(() => ModBau.Wert(w, a, "leben", 99)); Assert.Throws<ArgumentException>(() => ModBau.Wert(w, a, "gibtsnicht", 1));
    }

    [Fact]
    public void Abhaengigkeiten_fehlen_falsche_Version_Reihenfolge_und_Kreis()
    {
        var w = Werk(); var a = Mod(w, "Aufbau"); var b = Mod(w, "Basis"); a.Braucht.Add(new() { Id = b.Id, Name = "Basis", Ab = "1.2.0" });
        Assert.Contains("ab Version 1.2.0", Assert.Single(w.Probleme())); b.Version = "1.10.0"; Assert.Contains("muss vor", Assert.Single(w.Probleme())); Assert.True(w.Ordnen()); Assert.Equal(["Basis", "Aufbau"], w.Mods.Select(m => m.Name)); Assert.Empty(w.Probleme()); Assert.False(w.Ordnen());
        b.An = false; Assert.Contains("ausgeschaltet", Assert.Single(w.Probleme())); w.Mods.Remove(b); Assert.Contains("fehlt", Assert.Single(w.Probleme())); w.Mods.Add(b); b.An = true;
        b.Braucht.Add(new() { Id = a.Id, Ab = "1.0.0" }); Assert.Contains(w.Probleme(), p => p.Contains("gegenseitig")); Assert.Throws<InvalidOperationException>(() => w.Ordnen());
        Assert.True(ModWerk.VersionVergleich("1.10.0", "1.9.9") > 0); foreach (var v in new[] { "1", "1.0", "a.b.c", "1.0.0-x", "", "1.-1.0", "999999.0.0" }) Assert.False(ModWerk.VersionOk(v), v);
    }

    [Fact]
    public void Unpassender_Mod_wird_mit_Namen_gemeldet_statt_das_Spiel_zu_zerstoeren()
    {
        var w = Werk(); var m = Mod(w, "Kaputt"); var r = w.Original().First(e => e.Art == "regel"); r.Inhalt["art"] = "gibtsnicht"; r.Inhalt["wenn"] = "beruehrt"; m.Eintraege.Add(r);
        Assert.Contains("Der Mod „Kaputt“ passt so nicht zum Spiel", Assert.Single(w.Probleme())); Assert.Null(PixelSpiel.Aus(w.Spiel.Daten).Problem());
    }

    [Fact]
    public void Arbeitskopie_bringt_Bild_Level_Regel_und_Figur_in_den_Mod_und_laesst_fremde_Mods_heraus()
    {
        var w = Werk(); var davor = Mod(w, "Davor"); ModBau.Wert(w, davor, "leben", 5); var m = Mod(w, "Umbau"); var orig = w.Spiel.Daten!.ToJsonString();
        var k = PixelSpiel.Aus(w.Anwenden(m, true)); k.Farben.Add("#12ab34"); var neu = PixelSpiel.Zeichen[k.Farben.Count]; k.Bilder[0].Bilder[0][0] = neu + k.Bilder[0].Bilder[0][0][1..]; k.Arten[0].Tempo = 77;
        PixelMalen.LevelNeu(k); k.Regeln.Add(new() { Id = "rneu", Wenn = "zeit", N = 60, Dann = [new() { Was = "verloren" }] }); var weg = k.Regeln[0]; k.Regeln.RemoveAt(0); Assert.Null(k.Problem());
        var h = w.Uebernehmen(m, k.Json()); Assert.Contains(h, x => x.Contains("Ein Mod löscht nichts")); Assert.Equal(["art", "bild", "level", "regel"], m.Eintraege.Select(e => e.Art).Order()); Assert.Null(w.Problem());
        var s = Mit(w); Assert.Equal((5, 77), (s.Spieler.Leben, s.Arten[0].Tempo)); Assert.Equal(k.Level.Count, s.Level.Count); Assert.Contains(s.Regeln, r => r.Id == weg.Id); Assert.Contains(s.Regeln, r => r.Id == "rneu"); Assert.Equal("#12ab34", s.Farben[PixelSpiel.Zeichen.IndexOf(s.Bilder[0].Bilder[0][0][0]) - 1]); Assert.Equal(orig, w.Spiel.Daten.ToJsonString());
        Assert.Contains(w.Vergleich(m.Eintraege.First(e => e.Art == "art")), x => x is ("Tempo", _, "77")); Assert.All(m.Eintraege, e => Assert.NotNull(w.Vergleich(e))); var stand = w.Stand(m); ModBau.Wert(w, davor, "leben", 4); Assert.NotEqual(stand, w.Stand(m));
        w.Uebernehmen(m, w.Anwenden(m)); Assert.Empty(m.Eintraege);
    }

    [Fact]
    public void Png_ersetzt_ein_Bild_nur_mit_Herkunft_und_passender_Groesse()
    {
        var w = Werk(); var m = Mod(w, "Bild"); var b = PixelSpiel.Aus(w.Spiel.Daten).Bilder.First(x => x is { W: 16, H: 16 });
        Assert.Throws<ArgumentException>(() => ModBau.Bild(w, m, b.Id, Png(16, 16), "", "")); ModBau.Bild(w, m, b.Id, Png(32, 16), "selbst gemacht", "CC0"); var s = Mit(w).BildOf(b.Id)!; Assert.Equal((2, b.Name), (s.Bilder.Count, s.Name)); Assert.Contains("CC0", s.Herkunft); Assert.Contains("CC0", PixelExport.Html(Mit(w)));
        Assert.Throws<ArgumentException>(() => ModBau.Bild(w, m, b.Id, Png(15, 15), "x", "y")); Assert.Throws<InvalidDataException>(() => ModBau.Bild(w, m, b.Id, [1, 2, 3], "x", "y"));
    }

    // ---------------- Spiele bauen ----------------

    [Theory, InlineData("retro-plattform"), InlineData("topdown")]
    public void Spiele_bauen_Level_Bild_und_Wert_landen_im_gebauten_Spiel_Original_bleibt(string vorlage)
    {
        var doc = SpieleDoc(vorlage); var orig = doc.ToJsonString(); var w = new ModWerk { Spiel = ModWerk.AusSpiele(doc) }; var m = Mod(w, "Umbau"); ModBau.Wert(w, m, "lives", 8); ModBau.Bild(w, m, "gegner", Png(20, 20), "selbst gemacht", "eigene Rechte");
        using var t = TempDir.Create("trendo-mod-"); var k = w.Anwenden(m, true); ModWerk.BilderAblegen(k, Path.Combine(t.Path, "kopie")); var z = k["level"]!.AsArray(); var zeile = z[3]!.GetValue<string>(); var frei = zeile.IndexOf('.', 1); z[3] = zeile[..frei] + "o" + zeile[(frei + 1)..];
        k["levels"] ??= new JsonArray(); k["levels"]!.AsArray().Add(new JsonObject { ["rows"] = z.DeepClone(), ["name"] = "Bonus" }); var h = w.Uebernehmen(m, k); Assert.Empty(h); Assert.Equal(["bild", "level", "level", "wert"], m.Eintraege.Select(e => e.Art).Order()); Assert.Null(w.Problem()); Assert.Empty(w.Probleme());
        var dir = w.BaueSpiele(t.Path); var config = File.ReadAllText(Path.Combine(dir, "config.js")); Assert.Contains("Bonus", config); Assert.Contains("Umbau", File.ReadAllText(Path.Combine(dir, "MODS.txt"))); Assert.Contains(Directory.GetFiles(dir, "*.png"), f => File.ReadAllBytes(f).Length > 60);
        Assert.Equal(orig, doc.ToJsonString()); Assert.Equal(8, GameDesign.SettingsOf(w.Anwenden()).Lives); Assert.Equal(3, GameDesign.SettingsOf(w.Spiel.Daten!).Lives);
        var p = ModPaket.Lade(ModPaket.Schreibe(w.Spiel, m), w.Spiel); Assert.Equal(4, p.Eintraege.Count); w.Mods = [p]; p.An = true; Assert.Empty(w.Probleme());
    }

    [Fact]
    public void Engine_Spiele_werden_ehrlich_abgelehnt_und_kleine_Browserspiele_haben_nur_Werte()
    {
        Assert.Contains("Browserspiele", Assert.Throws<ArgumentException>(() => ModWerk.AusSpiele(SpieleDoc("action3d"))).Message);
        var w = new ModWerk { Spiel = ModWerk.AusSpiele(SpieleDoc("retro-snake")) }; Assert.All(w.Original(), e => Assert.Equal("wert", e.Art)); Assert.DoesNotContain(w.Original(), e => e.Ziel == "timeLimit");
    }

    // ---------------- Pakete ----------------

    static (ModWerk W, Mod M, byte[] Zip) Paket() { var w = Werk(); var m = Mod(w, "Paketmod"); m.Eintraege = [.. w.Original().Where(e => e.Art is "level" or "bild" or "regel" or "wert" or "art" or "kachel")]; foreach (var e in m.Eintraege.Where(e => e.Quelle != "")) e.Lizenz = "CC0"; return (w, m, ModPaket.Schreibe(w.Spiel, m)); }

    [Fact]
    public void Paket_hin_und_zurueck_ist_gleich_und_kommt_ausgeschaltet_an()
    {
        var (w, m, zip) = Paket(); Assert.Equal(zip, ModPaket.Schreibe(w.Spiel, m)); var n = ModPaket.Lade(zip, w.Spiel); Assert.False(n.An); Assert.True(n.Fremd); Assert.Equal(m.Eintraege.Select(e => e.Schluessel + e.Inhalt.ToJsonString()), n.Eintraege.Select(e => e.Schluessel + e.Inhalt.ToJsonString()));
        Assert.All(Auf(zip).Keys, k => Assert.Matches(@"^(manifest\.json|lizenzen\.txt|inhalt/\d{4}\.json)$", k)); Assert.Contains("Lizenz des Mods", Encoding.UTF8.GetString(Auf(zip)["lizenzen.txt"])); Assert.DoesNotContain("users", Encoding.UTF8.GetString(Auf(zip)["manifest.json"]), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Paket_ohne_Inhalt_oder_ohne_Bildlizenz_entsteht_nicht()
    {
        var w = Werk(); var m = Mod(w, "Leer"); Assert.Throws<InvalidOperationException>(() => ModPaket.Schreibe(w.Spiel, m)); var e = w.Original().First(x => x.Art == "bild"); e.Quelle = "aus dem Netz"; e.Lizenz = ""; m.Eintraege.Add(e);
        Assert.Contains("fehlt die Lizenz", Assert.Throws<InvalidOperationException>(() => ModPaket.Schreibe(w.Spiel, m)).Message); e.Lizenz = "CC0"; Assert.NotEmpty(ModPaket.Schreibe(w.Spiel, m));
    }

    [Theory, InlineData("../boese.json"), InlineData("inhalt/../../x.json"), InlineData("C:/x.json"), InlineData("start.exe"), InlineData("inhalt/0001.js"), InlineData("spiel.gd"), InlineData("inhalt\\0001.json"), InlineData("inhalt/"), InlineData("bilder/0001.png.exe"), InlineData("manifest.json\n")]
    public void Fremde_Dateinamen_werden_abgelehnt(string name) { var (w, _, zip) = Paket(); Assert.Contains("gehört nicht in ein Mod-Paket", Abgelehnt(Umbau(zip, (d, _) => d[name] = [1]), w.Spiel)); }

    [Fact]
    public void Kaputte_veraenderte_und_riesige_Pakete_werden_abgelehnt()
    {
        var (w, m, zip) = Paket(); var s = w.Spiel; Abgelehnt([], s); Abgelehnt([1, 2, 3, 4], s); Abgelehnt(zip[..(zip.Length / 2)], s); Abgelehnt(Zip(("lizenzen.txt", [65])), s); Abgelehnt(new byte[ModPaket.MaxPaket + 1], s);
        Assert.Contains("Prüfsumme", Abgelehnt(Umbau(zip, (d, _) => d["inhalt/0001.json"] = [.. d["inhalt/0001.json"], 32], false), s)); Assert.Contains("zu groß", Abgelehnt(Umbau(zip, (d, _) => d["inhalt/0001.json"] = new byte[ModPaket.MaxDatei + 1]), s)); // 4 MB Nullen sind gepackt nur ein paar KB
        Assert.Contains("zu viele", Abgelehnt(Zip([.. Enumerable.Range(0, ModPaket.MaxDateien + 1).Select(i => ($"inhalt/{i:0000}.json", new byte[] { 123, 125 }))]), s)); Assert.Contains("zu groß", Abgelehnt(Zip([.. Enumerable.Range(0, 12).Select(i => ($"inhalt/{i:0000}.json", new byte[ModPaket.MaxDatei]))]), s));
        Assert.Contains("doppelt", Abgelehnt(Zip(("lizenzen.txt", [65]), ("lizenzen.txt", [66])), s)); Assert.Contains("passen nicht zusammen", Abgelehnt(Umbau(zip, (d, _) => d["inhalt/9999.json"] = "{}"u8.ToArray()), s));
        var r = new Random(7); for (var i = 0; i < 400; i++) { var b = (byte[])zip.Clone(); for (var n = 0; n < 4; n++) b[r.Next(b.Length)] = (byte)r.Next(256); try { var x = ModPaket.Lade(b, s); Assert.Null(ModWerk.ModProblem(x, s.Art)); } catch (InvalidDataException) { } } // Zufallsfehler: verständliche Ablehnung oder gültig, nie ein Absturz
    }

    [Fact]
    public void Feindliche_Angaben_im_Paket_werden_abgelehnt()
    {
        var (w, _, zip) = Paket(); var s = w.Spiel; void Nein(Action<Dictionary<string, byte[]>, JsonObject> t, string grund) => Assert.Contains(grund, Abgelehnt(Umbau(zip, t), s)); void Inhalt(string art, Func<JsonObject, string> tat, string grund) => Nein((d, m) => { var f = m["eintraege"]!.AsArray().First(e => e!["art"]!.GetValue<string>() == art)!["datei"]!.GetValue<string>(); d[f] = Encoding.UTF8.GetBytes(tat(JsonNode.Parse(d[f])!.AsObject())); }, grund);
        Nein((_, m) => m["skript"] = "alert(1)", "unbekannte"); Nein((_, m) => m["version"] = 2, "anderen Version"); Nein((_, m) => m["format"] = "zip", "kein Mod"); Nein((_, m) => m["spielKennung"] = "fremd", "anderen Spiel"); Nein((_, m) => m["name"] = null, "unbekannte"); Nein((_, m) => m["name"] = new string('x', 61), "Name"); Nein((_, m) => m["id"] = "../x", "Kennung"); Nein((_, m) => m["modVersion"] = "1", "Version");
        Nein((_, m) => m["eintraege"]![0]!["ziel"] = "../../x", "ungültig"); Nein((_, m) => m["eintraege"]![0]!["art"] = "programm", "ungültig"); Nein((_, m) => m["eintraege"]![1]!["ziel"] = m["eintraege"]![0]!["ziel"]!.DeepClone(), "doppelt"); Nein((_, m) => m["eintraege"]![0]!["datei"] = "lizenzen.txt", "passen nicht zusammen");
        Inhalt("art", o => { o["skript"] = "x"; return o.ToJsonString(); }, "unbekannte"); Inhalt("bild", o => { o["farben"]![0] = "url(x)"; return o.ToJsonString(); }, "Farben"); Inhalt("bild", o => { o["bild"]!["w"] = 100000; return o.ToJsonString(); }, "Seitenlängen"); Inhalt("level", o => { o["level"]!["boden"]![0] = "<script>"; return o.ToJsonString(); }, "Karte"); Inhalt("wert", o => { o["wert"] = 100000; return o.ToJsonString(); }, "bis");
        Inhalt("regel", _ => string.Concat(Enumerable.Repeat("{\"a\":", 5000)) + "1" + new string('}', 5000), "tief"); Inhalt("wert", _ => "{\"wert\":1,\"wert\":2}", "doppelte"); Inhalt("regel", o => { o["dann"] = new JsonArray(); return o.ToJsonString(); }, "Folge");
    }

    [Fact]
    public void Bilder_aus_Paketen_werden_neu_gepackt_und_Riesenbilder_abgelehnt()
    {
        var w = new ModWerk { Spiel = ModWerk.AusSpiele(SpieleDoc()) }; var m = Mod(w, "Bild"); ModBau.Bild(w, m, "muenze", Png(16, 16), "selbst gemacht", "CC0"); var zip = ModPaket.Schreibe(w.Spiel, m); byte[] anhang = [.. "MZ-PROGRAMM-ANHANG"u8];
        var n = ModPaket.Lade(Umbau(zip, (d, _) => d["bilder/0001.png"] = [.. d["bilder/0001.png"], .. anhang]), w.Spiel); var png = Convert.FromBase64String(n.Eintraege[0].Inhalt["png"]!.GetValue<string>()); Assert.True(png.AsSpan().IndexOf(anhang) < 0); Assert.Equal((16, 16), PixelImport.PngMasse(png));
        Assert.Contains("beschädigt oder zu groß", Abgelehnt(Umbau(zip, (d, _) => { d["bilder/0001.png"][16] = 0x7f; }), w.Spiel)); Assert.Contains("beschädigt oder zu groß", Abgelehnt(Umbau(zip, (d, _) => d["bilder/0001.png"] = [.. "<svg onload=x>"u8]), w.Spiel)); Assert.Contains("anderen Spiel", Abgelehnt(zip, Werk().Spiel));
    }

    [Fact]
    public void Beispiel_hat_eine_Ueberschneidung_und_ist_schaffbar()
    { var w = ModBau.Beispiel(); Assert.Null(w.Problem()); Assert.Empty(w.Probleme()); Assert.Equal("wert:leben", Assert.Single(w.Konflikte()).Schluessel); Assert.Equal((2, 60), (Mit(w).Spieler.Leben, Mit(w).Spieler.Sprung)); Assert.True(PixelBot.Suche(PixelBau.Daten(Mit(w))).Geschafft); Assert.NotNull(PixelBot.Niederlage(PixelBau.Daten(Mit(w)))); }

    [Fact]
    public void Adapter_mod()
    {
        var ad = Trendo.Core.PromptAction.PromptActions.CreateDefault().Single(a => a.StudioId == "STUDIO-MODS-01"); Assert.False(ad.CanPerformSideEffect); Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["vorlage"] = "weltraum", ["leben"] = "99" }));
        var h = T0823bAdapterLauf.Datei("STUDIO-MODS-01", "Vorlage: weltraum\nLeben: 5", "spiel-mit-mod.html"); Assert.Contains("id=\"daten\"", h); Assert.Contains("<title>", h);
    }
}
