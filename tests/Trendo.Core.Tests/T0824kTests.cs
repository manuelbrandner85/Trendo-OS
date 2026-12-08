using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.DreiD;
using Trendo.Core.Kreativ;
using Trendo.Core.Spiele.Brett;
using Trendo.Core.Spiele.Mods;
using Trendo.Core.Spiele.Pixel;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0824k Korrekturrunde „3D &amp; Spiele“: je behobenem Fehler ein Test, der auf dem Stand davor fehlschlug.</summary>
public partial class T0824kTests
{
    static JsonObject J(string s) => JsonNode.Parse(s.Replace((char)39, (char)34))!.AsObject();
    static byte[] Glb(Action<JsonObject> f) { var j = J("{'asset':{'version':'2.0'},'buffers':[{'byteLength':64}],'bufferViews':[{'buffer':0,'byteLength':64}],'nodes':[],'accessors':[],'meshes':[{'primitives':[]}]}"); f(j); return MaterialAusgabe.GlbPacken(j, new byte[64]); }

    // ---------------- 7, 14: GLB ----------------

    [Fact(DisplayName = "T-0824k 7: Netze mal Knoten werden vor dem Lesen gezählt, auch übersprungene Einträge")]
    public void Glb_begrenzt_Wiederholungen()
    {
        var b = Glb(j => { for (var i = 0; i < 1500; i++) j["meshes"]![0]!["primitives"]!.AsArray().Add(J("{'mode':1,'attributes':{'POSITION':0}}")); for (var i = 0; i < 1500; i++) j["nodes"]!.AsArray().Add(J("{'mesh':0}")); });
        Assert.Contains("zu viele Teile", Assert.Throws<InvalidDataException>(() => new GlbDatei(b)).Message);
    }

    [Fact(DisplayName = "T-0824k 14: leere Einträge in der GLB-Datei geben eine verständliche Meldung")]
    public void Glb_leere_Zahlenreihe()
    {
        var b = Glb(j => { j["accessors"]!.AsArray().Add((JsonNode?)null); j["meshes"]![0]!["primitives"]!.AsArray().Add(J("{'attributes':{'POSITION':0}}")); j["nodes"]!.AsArray().Add(J("{'mesh':0}")); });
        var x = Record.Exception(() => new GlbDatei(b)); Assert.IsType<InvalidDataException>(x); Assert.Contains("GLB", x.Message);
    }

    // ---------------- 8: Mods ----------------

    static Mod Mod(ModWerk w, string name) { var m = ModBau.Neu(w); m.Name = name; return m; }
    static ModEintrag Neu(ModWerk w, string art, string ziel, string name, Action<JsonObject>? tat = null)
    { var e = BizJson.Clone(w.Original().First(x => x.Art == art)); (e.Ziel, e.Name) = (ziel, name); if (art is "kachel" or "art") { e.Inhalt["id"] = ziel; e.Inhalt["name"] = name; } tat?.Invoke(e.Inhalt); return e; }

    [Fact(DisplayName = "T-0824k 8: ein späterer Mod ersetzt neue Kacheln und Schuss-Arten eines früheren")]
    public void Mods_ersetzen_neue_Inhalte()
    {
        var w = new ModWerk { Spiel = ModWerk.AusPixel(PixelVorlagen.Neu("huepfen", "s")) }; var a = Mod(w, "Aufbau"); var b = Mod(w, "Besser");
        var level = w.Original().First(x => x.Art == "level"); var l = BizJson.Clone(level); var kz = l.Inhalt["kacheln"]!.AsObject(); kz[kz.First().Key] = "k-neu";
        a.Eintraege = [Neu(w, "kachel", "k-neu", "Eis"), l, Neu(w, "art", "a-schuss", "Pfeil", o => o["verhalten"] = "schuss"), Neu(w, "art", "a-schuetze", "Schütze", o => o["feuert"] = "a-schuss")];
        b.Eintraege = [Neu(w, "kachel", "k-neu", "Besseres Eis"), Neu(w, "art", "a-schuss", "Besserer Pfeil", o => o["verhalten"] = "schuss")];
        var s = PixelSpiel.Aus(w.Anwenden()); Assert.Equal("Besseres Eis", s.Kacheln.Single(k => k.Id == "k-neu").Name); Assert.Equal("Besserer Pfeil", s.Arten.Single(x => x.Id == "a-schuss").Name); Assert.Equal("a-schuss", s.Arten.Single(x => x.Id == "a-schuetze").Feuert);
        Assert.Contains(s.Level[0].Boden.Concat(s.Level[0].Hinten), z => z.Contains(s.Kacheln.Single(k => k.Id == "k-neu").Z[0]));
    }

    [Fact(DisplayName = "T-0824k 8: die Meldung nennt den Mod, der das Problem macht")]
    public void Mods_Meldung_nennt_den_richtigen()
    {
        var w = new ModWerk { Spiel = ModWerk.AusPixel(PixelVorlagen.Neu("huepfen", "s")) }; var a = Mod(w, "Gut"); var b = Mod(w, "Kaputt"); var c = Mod(w, "Auch gut");
        a.Eintraege = [Neu(w, "art", "a-eins", "Eins")]; b.Eintraege = [Neu(w, "art", "a-eins", "Zwei", o => o["bild"] = "gibt-es-nicht")]; c.Eintraege = [Neu(w, "art", "a-drei", "Drei")];
        Assert.StartsWith("Der Mod „Kaputt“", Assert.Throws<ArgumentException>(() => w.Anwenden()).Message);
    }

    // ---------------- 9, 25: Tiled ----------------

    static byte[] Bildsatz() { var p = new Pixmap(48, 16); for (var i = 0; i < 48 * 16; i++) (p.Px[i * 4], p.Px[i * 4 + 1], p.Px[i * 4 + 2], p.Px[i * 4 + 3]) = ((byte)(i % 48 / 16 * 100), 50, 20, 255); return PngCodec.Encode(p); }
    const string FestZwei = "<tile id=\"1\"><properties><property name=\"fest\" type=\"bool\" value=\"true\"/></properties></tile>";
    static byte[] Karte(string fest, int saetze, params (string Name, Func<int, int, uint> F)[] ebenen) => Encoding.UTF8.GetBytes("<map orientation=\"orthogonal\" width=\"20\" height=\"12\" tilewidth=\"16\" tileheight=\"16\">" + string.Concat(Enumerable.Range(0, saetze).Select(i => $"<tileset firstgid=\"{1 + i * 3}\" name=\"S{i}\" tilewidth=\"16\" tileheight=\"16\" columns=\"3\"><image source=\"satz.png\"/>{fest}</tileset>"))
        + string.Concat(ebenen.Select(e => $"<layer name=\"{e.Name}\" width=\"20\" height=\"12\"><data encoding=\"csv\">{string.Join(",", Enumerable.Range(0, 240).Select(i => e.F(i % 20, i / 20)))}</data></layer>")) + "</map>");
    static (PixelSpiel S, PixelLevel L, List<string> H) Lies(byte[] k) { var s = PixelVorlagen.Neu("leer", "t"); var (l, h) = PixelImport.Tiled(s, k, "K", n => n == "satz.png" ? Bildsatz() : null, ""); return (s, l, h); }
    static string Art(PixelSpiel s, char c) => c == '.' ? "" : s.Kacheln.Single(k => k.Z[0] == c).Art;
    static uint Boden(int x, int y) => y >= 10 ? 2u : 0; static uint Zier(int x, int y) => y == 9 && x == 4 || y == 10 && x == 6 ? 3u : 0;

    [Theory(DisplayName = "T-0824k 9: Tiled – der Boden liegt vorn und ist fest, Zierde bleibt frei"), InlineData(true), InlineData(false)]
    public void Tiled_Boden_und_Zierde(bool mitFest)
    {
        var (s, l, _) = Lies(Karte(mitFest ? FestZwei : "", 1, ("Ground", Boden), ("Decoration", Zier)));
        Assert.Equal("fest", Art(s, l.Boden[10][0])); Assert.Equal("frei", Art(s, l.Boden[9][4])); Assert.Equal("fest", Art(s, l.Boden[10][6])); Assert.All(l.Hinten.Take(10), z => Assert.Equal(new string('.', 20), z));
    }

    [Theory(DisplayName = "T-0824k 9: Tiled – Hintergrund, Boden und Zierde über einem Bodenfeld"), InlineData(true), InlineData(false)]
    public void Tiled_drei_Ebenen(bool mitFest)
    {
        var (s, l, _) = Lies(Karte(mitFest ? FestZwei : "", 1, ("Background", (_, _) => 1), ("Ground", Boden), ("Deco", Zier)));
        Assert.Equal("fest", Art(s, l.Boden[10][6])); Assert.Equal("fest", Art(s, l.Boden[11][6])); Assert.Equal("frei", Art(s, l.Boden[9][4])); Assert.Equal("frei", Art(s, l.Hinten[0][0])); Assert.Equal('.', l.Boden[0][0]);
    }

    [Theory(DisplayName = "T-0824k 9: Tiled – dieselbe Kachel im Hintergrund und im Boden: hinten frei, vorn fest"), InlineData(true), InlineData(false)]
    public void Tiled_Kachel_in_beiden(bool mitFest)
    {
        var (s, l, _) = Lies(Karte(mitFest ? FestZwei : "", 1, ("Background", (_, _) => 2), ("Ground", Boden)));
        Assert.Equal("frei", Art(s, l.Hinten[0][0])); Assert.Equal("fest", Art(s, l.Boden[10][0])); Assert.Equal(s.Kacheln.Single(k => k.Z[0] == l.Hinten[0][0]).Bild, s.Kacheln.Single(k => k.Z[0] == l.Boden[10][0]).Bild);
    }

    [Fact(DisplayName = "T-0824k 25: Tiled liest dasselbe Kachelbild nur einmal")]
    public void Tiled_liest_Bild_einmal()
    {
        var n = 0; var s = PixelVorlagen.Neu("leer", "t"); PixelImport.Tiled(s, Karte("", 8, ("Boden", Boden)), "K", f => Bildsatz(), "", b => { n++; return PngCodec.Decode(b); }); Assert.Equal(1, n);
    }

    // ---------------- 10, 11, 16: Material ----------------

    [Theory(DisplayName = "T-0824k 10/11: Kartennamen – die letzte passende Wortmarke zählt, Unreal-Normalen auch mit Ordner davor")]
    [InlineData("metal_plate_diff_1k.png", "farbe"), InlineData("metal_plate_disp_1k.png", "hoehe"), InlineData("rough_wood_diff_1k.png", "farbe"), InlineData("rough_wood_disp_1k.png", "hoehe"), InlineData("Metall_farbe.png", "farbe"), InlineData("metal_plate_nor_dx_1k.png", "normaldx"), InlineData("metal_plate_nor_gl_1k.png", "normal"), InlineData("metal_plate_arm_1k.png", "orm"), InlineData("rough_wood_rough_1k.png", "rauheit")]
    [InlineData("Metal032_1K-PNG_Color.png", "farbe"), InlineData("Metal032_1K-PNG_Metalness.png", "metall"), InlineData("Metal032_1K-PNG_NormalGL.png", "normal"), InlineData("Metal032_1K-PNG_NormalDX.png", "normaldx"), InlineData("Metal032_1K-PNG_Roughness.png", "rauheit"), InlineData("Metal032_1K-PNG_Displacement.png", "hoehe"), InlineData("Wood_1K_AmbientOcclusion.png", "ao")]
    [InlineData("Metall_normal_gl.png", "normal"), InlineData("Metall_normal_dx.png", "normaldx"), InlineData("Metall_rauheit.png", "rauheit"), InlineData("Metall_metall.png", "metall"), InlineData("Metall_hoehe.png", "hoehe"), InlineData("Metall_ao.png", "ao"), InlineData("T_Metall_BC.png", "farbe"), InlineData("T_Metall_N.png", "normaldx"), InlineData("T_Metall_ORM.png", "orm"), InlineData("T_Metall_H.png", "hoehe"), InlineData("Ordner/T_Metall_N.png", "normaldx"), InlineData("T_Ordner/Metall_normal.png", "normal")]
    public void Kartennamen(string datei, string rolle) => Assert.Equal(rolle, MaterialAusgabe.Rolle(datei));

    [Fact(DisplayName = "T-0824k 16: Farbe wird linear verkleinert, Normalen bleiben danach einen lang")]
    public void Karten_verkleinern()
    {
        RgbBild B(Func<int, (byte, byte, byte)> f) { var px = new byte[512 * 512 * 3]; for (var i = 0; i < 512 * 512; i++) (px[i * 3], px[i * 3 + 1], px[i * 3 + 2]) = f(i % 512 + i / 512); return new(512, 512, px); }
        var k = MaterialAusgabe.AusKarten(new Dictionary<string, RgbBild> { ["farbe"] = B(i => i % 2 == 0 ? ((byte)0, (byte)0, (byte)0) : ((byte)255, (byte)255, (byte)255)), ["normal"] = B(i => i % 2 == 0 ? ((byte)218, (byte)128, (byte)218) : ((byte)37, (byte)128, (byte)218)) }, new MatProjekt(), 256);
        Assert.InRange(k.Farbe[3 * 5000], 186, 190); double L(int i) { double x = k.Normal[i * 3] / 127.5 - 1, y = k.Normal[i * 3 + 1] / 127.5 - 1, z = k.Normal[i * 3 + 2] / 127.5 - 1; return Math.Sqrt(x * x + y * y + z * z); } Assert.InRange(L(5000), .98, 1.02);
    }

    // ---------------- 12: Schachtel ----------------

    static List<BrettLinie> Falze(BrettBild b, bool senkrecht) => [.. b.Formen.OfType<BrettLinie>().Where(l => l.Gestrichelt && (senkrecht ? l.X1 == l.X2 : l.Y1 == l.Y2))];
    /// <summary>Falzlinien liegen in der Mitte der Pappe. Gemessen wird am gefalteten Körper: von Falz zu Falz, abzüglich halber Wand je Seite und jeder innen liegenden Lasche.</summary>
    static (double L, double B, double H, double AL, double AB) Wanne(BrettBild b, double d)
    {
        var bodenX = Falze(b, true).GroupBy(l => l.X1).Where(g => g.Any(l => l.Y2 - l.Y1 > 0)).ToList(); var waagerecht = Falze(b, false).Select(l => l.Y1).Distinct().Order().ToList(); var my = b.H / 2; var seiten = Falze(b, true).Where(l => l.Y1 < my && l.Y2 > my).Select(l => l.X1).Order().ToList(); var laschen = Falze(b, true).Where(l => l.Y2 < my).Select(l => l.X1).Order().ToList();
        double a = seiten[1] - seiten[0], w = laschen[1] - laschen[0], t = waagerecht[^1] - waagerecht[0]; Assert.True(a - d >= w + d - 1e-9, "Die Laschen passen nicht zwischen die Seitenwände."); return (w - d, t - d, waagerecht[0] - d / 2, a + d, t + d);
    }

    [Theory(DisplayName = "T-0824k 12: Stülpschachtel – Innenmaß stimmt mit Laschen, der Deckel hat Luft"), InlineData(0.5), InlineData(1), InlineData(2)]
    public void Stuelpschachtel(double d)
    {
        var n = BrettDruck.Schachtel(new() { L = 200, B = 140, H = 40, Deckel = 25, Dicke = d }); var u = Wanne(n[0].Bild, d); var o = Wanne(n[1].Bild, d);
        Assert.Equal(200, u.L, 6); Assert.Equal(140, u.B, 6); Assert.Equal(40, u.H, 6); Assert.Equal(25, o.H, 6); Assert.Equal(1, o.L - u.AL, 6); Assert.Equal(1, o.B - u.AB, 6);
    }

    [Theory(DisplayName = "T-0824k 12: Faltschachtel – Innenmaß stimmt mit Klebe-, Staub- und Einstecklasche"), InlineData(0.5), InlineData(1), InlineData(2)]
    public void Faltschachtel(double d)
    {
        var b = BrettDruck.Schachtel(new() { Art = "falt", L = 65, B = 18, H = 90, Dicke = d })[0].Bild; var x = Falze(b, true).Select(l => l.X1).Distinct().Order().ToList(); Assert.Equal(4, x.Count); double rueck = x[1] - x[0], seite = x[2] - x[1], front = x[3] - x[2];
        var y = Falze(b, false).OrderBy(l => l.Y1).ToList(); var mitte = b.H / 2; double D(double xm, bool oben) => y.Where(l => l.X1 <= xm && l.X2 >= xm && (oben ? l.Y1 < mitte : l.Y1 > mitte)).Select(l => l.Y1).OrderBy(v => Math.Abs(v - mitte)).First(); double deckel = D(x[0] + rueck / 2, true), staub = D(x[1] + seite / 2, true), deckelU = D(x[0] + rueck / 2, false), staubU = D(x[1] + seite / 2, false), steck = y[0].Y1;
        Assert.Equal(65, rueck - d, 6); Assert.Equal(d, front - rueck, 6); // Die Klebelasche liegt innen, die letzte Seite um eine Pappdicke weiter außen.
        Assert.Equal(90, staubU - staub - d, 6); Assert.True(staub - deckel >= d - 1e-9 && deckelU - staubU >= d - 1e-9); // Staublaschen unter dem Deckel
        Assert.Equal(18, deckel - steck - d, 6); Assert.True(seite - d / 2 >= deckel - steck + d / 2 - 1e-9); // Einstecklasche hinter der Front
    }

    // ---------------- 13, 14, 15, 21: Brettspiel ----------------

    static BrettBuch Rennen(int felder, string wuerfel) { var b = new BrettBuch(); b.Plan.Mass = 20; Brettspiel.StreckeAnlegen(b, felder); b.Regeln.Wuerfel = wuerfel; return b; }

    [Fact(DisplayName = "T-0824k 13: ist der Wurf zu hoch, wirkt das Feld nicht noch einmal")]
    public void Zu_hoher_Wurf()
    {
        var b = Rennen(4, "1W{2}"); b.Regeln.Genau = true; var f = Brettspiel.Strecke(b); f[1].Wirkung = "vor"; f[1].Wert = 1; f[2].Wirkung = "punkte"; f[2].Wert = 5; var p = new BrettPartie(b, 2, BrettZufall.Aus(1, 0)); var z = BrettZufall.Aus(1, 1);
        p.Zug(z); Assert.Equal((3, 0), (p.Nr[0], p.Punkte[0])); p.Zug(z); p.Zug(z); Assert.Equal((3, 0), (p.Nr[0], p.Punkte[0]));
    }

    [Fact(DisplayName = "T-0824k 14: fehlende Angaben im Brettspiel geben eine verständliche Meldung")]
    public void Brett_leere_Angaben()
    {
        var d = Brettspiel.Json(Brettspiel.BeispielBuch()); d["regeln"]!["kartenserie"] = null; var x = Record.Exception(() => Brettspiel.Lesen(d)); Assert.IsType<InvalidOperationException>(x); Assert.Contains("Brettspiel", x.Message);
        var schlecht = new List<string>(); void Geh(JsonObject o, string pfad) { foreach (var (k, v) in o.ToList()) { if (v is JsonObject c) Geh(c, pfad + "/" + k); else if (v is JsonArray a) { if (a.Count > 0 && a[0] is JsonObject e) Geh(e, pfad + "/" + k); } o[k] = null; var e2 = Record.Exception(() => Brettspiel.Lesen(d2!)); if (e2 is not (null or InvalidOperationException)) schlecht.Add($"{pfad}/{k}: {e2.GetType().Name}"); o[k] = v?.DeepClone(); } }
        d2 = Brettspiel.Json(Brettspiel.BeispielBuch()); Geh(d2, ""); Assert.Empty(schlecht);
    }
    JsonObject? d2;

    [Fact(DisplayName = "T-0824k 15: eigener CSV-Export kommt unverändert zurück, Tabulator-Dateien werden richtig gelesen")]
    public void Brett_csv()
    {
        var b = Brettspiel.BeispielBuch(); var s = b.Serien[0]; s.Karten[0].Werte[0] = "-2 Felder, =Pech"; s.Karten[1].Werte[0] = "'zitiert"; var (n, _) = Brettspiel.CsvEinlesen(b, Brettspiel.Csv(s), "x"); Assert.Equal(["-2 Felder, =Pech", "'zitiert"], n.Karten.Take(2).Select(k => k.Werte[0]));
        (n, _) = Brettspiel.CsvEinlesen(b, "Anzahl\tTitel\tText, lang; gut\r\n3\tBrücke\t\"vor, oder\tzurück\"\r\n", "y"); Assert.Equal(["Titel", "Text, lang; gut"], n.Spalten); Assert.Equal((3, "Brücke", "vor, oder\tzurück"), (n.Karten[0].Anzahl, n.Karten[0].Werte[0], n.Karten[0].Werte[1]));
    }

    [Fact(DisplayName = "T-0824k 21: die angebrochene letzte Runde zählt nur mit den gespielten Zügen")]
    public void Letzte_Runde()
    {
        // Zwei Felder je Wurf, fünf Felder: Person 1 ist nach drei eigenen Zügen im Ziel. Das sind bei vier Personen neun Züge.
        var b = Rennen(5, "1W{2}"); b.Regeln.Sekunden = 60; var s = BrettPartie.Simulieren(b, 4, 100, 1); Assert.Equal(9, s.Minuten, 9); Assert.Equal(3, s.Runden, 9);
    }
}
