using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Pixel;

namespace Trendo.Core.Spiele.Mods;

/// <summary>Schnappschuss des Originalspiels. Art: pixel („Pixel-Spiele“) oder spiele („Spiele bauen“). Das Spiel selbst wird nie angefasst.</summary>
public sealed class ModSpiel { public string Art { get; set; } = ""; public string Kennung { get; set; } = ""; public string Name { get; set; } = ""; public JsonObject? Daten { get; set; } }

public sealed class ModBraucht { public string Id { get; set; } = ""; public string Name { get; set; } = ""; public string Ab { get; set; } = "1.0.0"; }

/// <summary>Ein Eintrag fügt genau einen Inhalt hinzu oder ersetzt ihn. Ziel ist die Kennung im Spiel.</summary>
public sealed class ModEintrag
{
    public string Art { get; set; } = "";
    public string Ziel { get; set; } = "";
    public string Name { get; set; } = "";
    public JsonObject Inhalt { get; set; } = [];
    /// <summary>Woher der Inhalt stammt; leer = selbst gemacht.</summary>
    public string Quelle { get; set; } = "";
    public string Lizenz { get; set; } = "";
    [JsonIgnore] public string Schluessel => Art + ":" + Ziel;
}

public sealed class Mod
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Version { get; set; } = "1.0.0";
    public string Text { get; set; } = "";
    public string Autor { get; set; } = "";
    public string Lizenz { get; set; } = "Alle Rechte bei der Person, die den Mod gebaut hat";
    public List<ModBraucht> Braucht { get; set; } = [];
    public List<ModEintrag> Eintraege { get; set; } = [];
    public bool An { get; set; } = true;
    /// <summary>Aus einer Paketdatei eingelesen.</summary>
    public bool Fremd { get; set; }
    /// <summary>Kennung der Arbeitskopie und Prüfsumme des Stands, aus dem sie entstand.</summary>
    public string Arbeit { get; set; } = "";
    public string ArbeitStand { get; set; } = "";
}

// Inhalte, wie sie im Mod stehen. Bilder und Karten tragen Farben und Kacheln selbst, damit sie zu jeder Palette passen.
public sealed class ModBild { public List<string> Farben { get; set; } = []; public PixelBild Bild { get; set; } = new(); }
public sealed class ModLevel { public PixelLevel Level { get; set; } = new(); public Dictionary<string, string> Kacheln { get; set; } = []; public string Himmel { get; set; } = "#000000"; }
public sealed class ModWert { public int Wert { get; set; } }
public sealed class ModSpieleLevel { public List<string> Zeilen { get; set; } = []; public List<string> Deko { get; set; } = []; }
public sealed class ModPng { public string Png { get; set; } = ""; }

/// <summary>T-0824a „Mods für eigene Spiele“: Werkbank für ein Spiel. Reihenfolge = Ladereihenfolge, der spätere Mod gewinnt. Nur Daten, nie Programmcode.</summary>
public sealed class ModWerk
{
    public const int MaxMods = 40, MaxEintraege = 300, MaxBraucht = 20;
    public int V { get; set; } = 1;
    public ModSpiel Spiel { get; set; } = new();
    public List<Mod> Mods { get; set; } = [];
    /// <summary>Eintrag → Mod, der trotz Reihenfolge gewinnen soll.</summary>
    public Dictionary<string, string> Vorrang { get; set; } = [];

    public JsonObject Json() => BizJson.To(this);
    public static ModWerk Aus(JsonNode? n) => BizJson.From<ModWerk>(n);
    public Mod? ModOf(string id) => Mods.FirstOrDefault(m => m.Id == id);

    /// <summary>Arten in der Reihenfolge, in der sie angewendet werden: Bilder zuerst, weil der Rest darauf verweist.</summary>
    public static readonly (string Id, string Name)[] Arten = [("bild", "Bild"), ("kachel", "Kachel"), ("art", "Figur"), ("regel", "Regel"), ("level", "Level"), ("wert", "Wert")];
    public static string ArtName(string art) => Arten.FirstOrDefault(a => a.Id == art).Name ?? art;
    static int Rang(string art) => Array.FindIndex(Arten, a => a.Id == art);

    /// <summary>Werte je Spielart: Kennung, Name, kleinster und größter Wert.</summary>
    public static (string Id, string Name, int Min, int Max)[] Werte(string spielArt) => spielArt == "pixel"
        ? [("leben", "Leben der Spielfigur", 1, 9), ("tempo", "Tempo der Spielfigur", 10, 240), ("sprung", "Sprunghöhe in Bildpunkten", 8, 160), ("takt", "Schusspause in Zehntelsekunden", 1, 100)]
        : [("lives", "Leben", 1, 9), ("speed", "Tempo", 1, 10), ("timeLimit", "Zeitgrenze in Sekunden (0 = keine)", 0, 3600)];

    // ---------------- Originalspiel ----------------

    public static ModSpiel AusPixel(PixelSpiel s) => s.Problem() is { } p ? throw new ArgumentException(p) : new() { Art = "pixel", Kennung = s.Kennung, Name = s.Name, Daten = s.Json() };

    static string S(JsonNode? n) => n?.GetValueKind() == JsonValueKind.String ? n.GetValue<string>() : "";
    static List<string> Zeilen(JsonNode? n) => [.. (n as JsonArray ?? []).Select(S).Where(z => z.Length > 0)];
    static JsonArray Feld(IEnumerable<string> z) => new([.. z.Select(x => (JsonNode)x)]);
    static int Zahl(JsonObject d, string k, int sonst) => d[k] is JsonValue v && double.TryParse(v.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n) && Math.Abs(n) < 1e6 ? (int)n : sonst;

    /// <summary>Warum ein Spiel aus „Spiele bauen“ keine Mods bekommen kann, sonst null.</summary>
    public static string? SpieleHindernis(JsonObject d) => S(d["browser"]) == ""
        ? "Mods gehen hier nur für Browserspiele. Dieses Spiel ist für eine Spiele-Engine wie Unreal geplant." : S(d["title"]).Trim() == "" ? "Das Spiel hat noch keinen Titel." : null;
    public static ModSpiel AusSpiele(JsonObject d)
    {
        if (SpieleHindernis(d) is { } h) throw new ArgumentException(h);
        var k = d.DeepClone().AsObject(); k.Remove("modArbeit"); string name = S(d["title"]).Trim(), art = S(d["browser"]);
        if (art == "plattform" && Zeilen(k["level"]).Count == 0) k["level"] = Feld(GameDesign.View(d) == "oben" ? GameDesign.DefaultTopDown : GameStudio.DefaultPlatform);
        GameDesign.SettingsOf(k); // wirft verständlich, wenn das Spiel selbst nicht stimmt
        return new() { Art = "spiele", Kennung = "spiele-" + Sha(Encoding.UTF8.GetBytes(name.ToLowerInvariant() + "|" + art))[..16], Name = Kurz(name, 60), Daten = k };
    }
    internal static string Sha(byte[] b) => Convert.ToHexStringLower(SHA256.HashData(b));
    internal static string Kurz(string t, int max) { var s = new string([.. (t ?? "").Select(c => char.IsControl(c) ? ' ' : c)]).Trim(); return s.Length > max ? s[..max] : s; }

    // ---------------- Spiel als Liste von Inhalten ----------------

    static int Platz(char c) => PixelSpiel.Zeichen.IndexOf(c) - 1;
    static ModBild Tragbar(PixelSpiel s, PixelBild b)
    {
        var k = BizJson.Clone(b); var farben = new List<string>();
        char Neu(char c)
        {
            if (c == '.') return c;
            var f = s.Farben[Platz(c)].ToLowerInvariant(); var i = farben.IndexOf(f); if (i < 0) { i = farben.Count; farben.Add(f); }
            return PixelSpiel.Zeichen[i + 1];
        }
        k.Bilder = [.. k.Bilder.Select(f => f.Select(e => new string([.. e.Select(Neu)])).ToList())]; return new() { Farben = farben, Bild = k };
    }
    static ModLevel Tragbar(PixelSpiel s, PixelLevel l)
    {
        var k = BizJson.Clone(l); var karte = new Dictionary<char, char>(); var namen = new Dictionary<string, string>();
        char Neu(char c)
        {
            if (c == '.') return c;
            if (!karte.TryGetValue(c, out var n)) { karte[c] = n = PixelSpiel.Zeichen[karte.Count + 1]; namen[n.ToString()] = s.Kacheln.First(x => x.Z[0] == c).Id; }
            return n;
        }
        k.Boden = [.. k.Boden.Select(z => new string([.. z.Select(Neu)]))]; k.Hinten = [.. k.Hinten.Select(z => new string([.. z.Select(Neu)]))];
        k.Himmel = "0"; return new() { Level = k, Kacheln = namen, Himmel = s.Farben[Platz(l.Himmel[0])].ToLowerInvariant() };
    }

    /// <summary>Alles, was ein Mod an diesem Spiel ändern kann. Grundlage für Anzeige, Vergleich und Arbeitskopie.</summary>
    public static List<ModEintrag> Inhalte(string spielArt, JsonObject daten)
    {
        var l = new List<ModEintrag>();
        void Dazu<T>(string art, string ziel, string name, T inhalt, string quelle = "") => l.Add(new() { Art = art, Ziel = ziel, Name = name, Inhalt = BizJson.To(inhalt), Quelle = quelle });
        if (spielArt == "pixel")
        {
            var s = PixelSpiel.Aus(daten);
            foreach (var b in s.Bilder) Dazu("bild", b.Id, b.Name, Tragbar(s, b), b.Herkunft);
            foreach (var k in s.Kacheln) { var o = BizJson.Clone(k); o.Z = ""; Dazu("kachel", k.Id, k.Name, o); }
            foreach (var a in s.Arten) Dazu("art", a.Id, a.Name, a);
            foreach (var r in s.Regeln) Dazu("regel", r.Id, Kurz(s.RegelText(r), 200), r);
            foreach (var v in s.Level) Dazu("level", v.Id, v.Name, Tragbar(s, v));
            foreach (var w in Werte(spielArt)) Dazu("wert", w.Id, w.Name, new ModWert { Wert = w.Id switch { "leben" => s.Spieler.Leben, "tempo" => s.Spieler.Tempo, "sprung" => s.Spieler.Sprung, _ => s.Spieler.Takt } });
            return l;
        }
        var plattform = S(daten["browser"]) == "plattform";
        if (plattform)
        {
            foreach (var (id, name, z, deko) in SpieleLevel(daten)) Dazu("level", id, name, new ModSpieleLevel { Zeilen = z, Deko = deko });
            var bilder = GameDesign.Images(daten); var neu = daten["modBilder"] as JsonObject;
            foreach (var (id, _, name) in GameStudio.ImageKinds) Dazu("bild", id, name, new ModPng { Png = neu?.ContainsKey(id) == true ? S(neu[id]) : PngText(bilder.GetValueOrDefault(id)) });
        }
        foreach (var w in Werte(spielArt)) if (w.Id != "timeLimit" || plattform) Dazu("wert", w.Id, w.Name, new ModWert { Wert = Zahl(daten, w.Id, w.Id == "lives" ? 3 : w.Id == "speed" ? 5 : 0) });
        return l;
    }
    static List<JsonObject> WeitereLevel(JsonObject d) => [.. (d["levels"] as JsonArray ?? []).OfType<JsonObject>().Where(o => Zeilen(o["rows"]).Count > 0)];
    static List<(string Id, string Name, List<string> Z, List<string> Deko)> SpieleLevel(JsonObject d)
    {
        var l = new List<(string, string, List<string>, List<string>)> { ("level-1", S(d["levelName"]) is { Length: > 0 } n ? n : "Level 1", Zeilen(d["level"]), Zeilen(d["decor"])) };
        foreach (var o in WeitereLevel(d)) l.Add((S(o["modId"]) is { Length: > 0 } m ? m : $"level-{l.Count + 1}", S(o["name"]) is { Length: > 0 } ln ? ln : $"Level {l.Count + 1}", Zeilen(o["rows"]), Zeilen(o["decor"])));
        return l;
    }
    /// <summary>Bild eines Spiels aus „Spiele bauen“, neu gepackt (nur Bildpunkte). Fehlt die Datei, liegt sie im Netz oder passt sie nicht, bleibt der Eintrag leer.</summary>
    static string PngText(string? datei)
    {
        if (datei is not { Length: > 0 } || datei.StartsWith(@"\\", StringComparison.Ordinal) || !File.Exists(datei) || new FileInfo(datei).Length > ModPaket.MaxBild) return "";
        try { return Convert.ToBase64String(ModPaket.SauberesPng(File.ReadAllBytes(datei))); }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return ""; }
    }

    public List<ModEintrag> Original() => Inhalte(Spiel.Art, Spiel.Daten ?? throw new InvalidOperationException("Wähl zuerst ein Spiel."));

    // ---------------- Anwenden ----------------

    /// <summary>Ein Inhalt, den mehrere eingeschaltete Mods ändern: Mods in Ladereihenfolge und der Gewinner.</summary>
    public sealed record Konflikt(string Schluessel, string Art, string Name, List<Mod> Mods, Mod Sieger);
    public List<Konflikt> Konflikte() =>
        [.. Mods.Where(m => m.An).SelectMany(m => m.Eintraege.Select(e => (m, e))).GroupBy(x => x.e.Schluessel).Where(g => g.Count() > 1).Select(g =>
        { var l = g.Select(x => x.m).ToList(); return new Konflikt(g.Key, g.First().e.Art, g.First().e.Name, l, Sieger(g.Key, l)); })];
    Mod Sieger(string schluessel, List<Mod> l) => Vorrang.TryGetValue(schluessel, out var id) && l.FirstOrDefault(m => m.Id == id) is { } m ? m : l[^1];

    /// <summary>Spiel mit den eingeschalteten Mods als neue Daten. Das Original bleibt unverändert.
    /// <paramref name="vor"/>: nur Mods, die vor diesem geladen werden; <paramref name="mitDiesem"/>: diesen auch, selbst wenn er ausgeschaltet ist.</summary>
    public JsonObject Anwenden(Mod? vor = null, bool mitDiesem = false)
    {
        if (Spiel.Daten is null) throw new InvalidOperationException("Wähl zuerst ein Spiel.");
        var liste = Mods.TakeWhile(m => m != vor).Where(m => m.An).ToList(); if (vor is not null && mitDiesem) liste.Add(vor);
        var sieger = liste.SelectMany(m => m.Eintraege.Select(e => (m, e))).GroupBy(x => x.e.Schluessel).ToDictionary(g => g.Key, g => mitDiesem && g.Any(x => x.m == vor) ? vor! : Sieger(g.Key, [.. g.Select(x => x.m)]));
        if (liste.Count == 0) return Spiel.Art == "pixel" ? PixelSpiel.Aus(Spiel.Daten.DeepClone().AsObject()).Json() : Spiel.Daten.DeepClone().AsObject();
        var (erg, fehler, schuld) = Setzen(liste, sieger); if (fehler is null) return erg!;
        if (schuld is null) { var n = liste.Count; while (n > 1 && Setzen(liste[..(n - 1)], sieger).Fehler?.Message == fehler.Message) n--; schuld = liste[n - 1]; } // der Mod, ab dem genau dieses Problem besteht
        throw new ArgumentException($"Der Mod „{schuld.Name}“ passt so nicht zum Spiel: {fehler.Message}", fehler);
    }
    /// <summary>Setzt zuerst alle Gewinner aller Mods (Bilder vor Kacheln vor Figuren vor Leveln) und prüft dann einmal. So darf ein späterer Mod ersetzen, was ein früherer neu mitbringt.</summary>
    (JsonObject? Daten, Exception? Fehler, Mod? Mod) Setzen(List<Mod> liste, Dictionary<string, Mod> sieger)
    {
        var d = Spiel.Daten!.DeepClone().AsObject(); var s = Spiel.Art == "pixel" ? PixelSpiel.Aus(d) : null; Mod? dran = null;
        try
        {
            foreach (var (m, e) in liste.SelectMany(m => m.Eintraege.Where(e => sieger[e.Schluessel] == m).Select(e => (m, e))).OrderBy(x => Rang(x.e.Art))) { dran = m; if (s is not null) Setze(s, e, m); else SetzeSpiele(d, e); }
            dran = null; if (s is null) GameDesign.SettingsOf(d); else if (s.Problem() is { } p) throw new ArgumentException(p);
            return (s?.Json() ?? d, null, null);
        }
        catch (Exception e) when (e is ArgumentException or BizDatenException or InvalidDataException) { return (null, e, dran); }
    }
    static void Tausche<T>(List<T> l, T neu, Func<T, string> id) { var i = l.FindIndex(x => id(x) == id(neu)); if (i < 0) l.Add(neu); else l[i] = neu; }
    static char Farbe(PixelSpiel s, string hex)
    {
        var i = s.Farben.FindIndex(f => f.Equals(hex, StringComparison.OrdinalIgnoreCase)); if (i >= 0) return PixelSpiel.Zeichen[i + 1];
        if (s.Farben.Count < PixelSpiel.MaxFarben) { s.Farben.Add(hex); return PixelSpiel.Zeichen[s.Farben.Count]; }
        var z = PixelExport.Rgb(hex); // Palette voll: ähnlichste Farbe
        return PixelSpiel.Zeichen[1 + Enumerable.Range(0, s.Farben.Count).MinBy(n => { var f = PixelExport.Rgb(s.Farben[n]); int r = f.R - z.R, g = f.G - z.G, b = f.B - z.B; return 3 * r * r + 6 * g * g + b * b; })];
    }
    static void Setze(PixelSpiel s, ModEintrag e, Mod m)
    {
        switch (e.Art)
        {
            case "bild":
            {
                var q = ModPaket.Lies<ModBild>(e.Inhalt); if (ModPaket.BildProblem(q) is { } p) throw new ArgumentException(p);
                var t = q.Farben.Select(f => Farbe(s, f)).ToArray(); q.Bild.Id = e.Ziel; q.Bild.Bilder = [.. q.Bild.Bilder.Select(f => f.Select(x => new string([.. x.Select(c => c == '.' ? c : t[Platz(c)])])).ToList())];
                q.Bild.Herkunft = Kurz(string.Join(", ", new[] { $"Mod „{m.Name}“", e.Quelle, e.Lizenz == "" ? m.Lizenz : e.Lizenz }.Where(x => x != "")), 200); Tausche(s.Bilder, q.Bild, b => b.Id); break;
            }
            case "kachel": { var k = ModPaket.Lies<PixelKachel>(e.Inhalt); k.Id = e.Ziel; k.Z = s.Kacheln.FirstOrDefault(x => x.Id == e.Ziel)?.Z ?? s.NeuesZeichen().ToString(); Tausche(s.Kacheln, k, x => x.Id); break; }
            case "art": { var a = ModPaket.Lies<PixelArt>(e.Inhalt); a.Id = e.Ziel; a.Fremd |= m.Fremd; Tausche(s.Arten, a, x => x.Id); break; }
            case "regel": { var r = ModPaket.Lies<PixelRegel>(e.Inhalt); r.Id = e.Ziel; Tausche(s.Regeln, r, x => x.Id); break; }
            case "level":
            {
                var q = ModPaket.Lies<ModLevel>(e.Inhalt); if (ModPaket.LevelProblem(q) is { } p) throw new ArgumentException(p);
                var t = q.Kacheln.ToDictionary(x => x.Key[0], x => s.Kacheln.FirstOrDefault(k => k.Id == x.Value)?.Z[0] ?? throw new ArgumentException($"Dem Level „{q.Level.Name}“ fehlt eine Kachel, die es im Spiel nicht gibt."));
                string Z(string z) => new([.. z.Select(c => c == '.' ? c : t[c])]);
                q.Level.Id = e.Ziel; q.Level.Boden = [.. q.Level.Boden.Select(Z)]; q.Level.Hinten = [.. q.Level.Hinten.Select(Z)]; q.Level.Himmel = Farbe(s, q.Himmel).ToString(); Tausche(s.Level, q.Level, x => x.Id); break;
            }
            case "wert": { var w = WertOf("pixel", e); switch (e.Ziel) { case "leben": s.Spieler.Leben = w; break; case "tempo": s.Spieler.Tempo = w; break; case "sprung": s.Spieler.Sprung = w; break; default: s.Spieler.Takt = w; break; } break; }
            default: throw new ArgumentException("Ein Eintrag hat eine unbekannte Art.");
        }
    }
    internal static int WertOf(string spielArt, ModEintrag e)
    {
        var g = Werte(spielArt).FirstOrDefault(x => x.Id == e.Ziel); if (g.Id is null) throw new ArgumentException("Diesen Wert gibt es im Spiel nicht.");
        var w = ModPaket.Lies<ModWert>(e.Inhalt).Wert; return w >= g.Min && w <= g.Max ? w : throw new ArgumentException($"„{g.Name}“ geht nur von {g.Min} bis {g.Max}.");
    }
    static void SetzeSpiele(JsonObject d, ModEintrag e)
    {
        if (e.Art == "wert") { d[e.Ziel] = WertOf("spiele", e); return; }
        if (S(d["browser"]) != "plattform") throw new ArgumentException("Bei dieser Spielart lassen sich nur Werte ändern.");
        if (e.Art == "bild") { if (d["modBilder"] is not JsonObject b) d["modBilder"] = b = []; b[e.Ziel] = ModPaket.Lies<ModPng>(e.Inhalt).Png; return; }
        if (e.Art != "level") throw new ArgumentException("Dieser Eintrag gehört zu einem Pixel-Spiel.");
        var q = ModPaket.Lies<ModSpieleLevel>(e.Inhalt);
        if (e.Ziel == "level-1") { d["level"] = Feld(q.Zeilen); d["decor"] = Feld(q.Deko); d["levelName"] = e.Name; return; }
        if (d["levels"] is not JsonArray alle) d["levels"] = alle = [];
        var nr = SpieleLevel(d).FindIndex(x => x.Id == e.Ziel); JsonObject o;
        if (nr > 0) o = WeitereLevel(d)[nr - 1];
        else if (e.Ziel.StartsWith("level-", StringComparison.Ordinal)) throw new ArgumentException($"Das Level „{e.Name}“ gibt es im Spiel nicht mehr.");
        else alle.Add(o = new() { ["modId"] = e.Ziel });
        o["rows"] = Feld(q.Zeilen); o["decor"] = Feld(q.Deko); o["name"] = e.Name;
    }

    /// <summary>Legt Mod-Bilder als Dateien in <paramref name="ordner"/> und trägt sie ins Spiel ein (für Bau und Arbeitskopie).</summary>
    public static void BilderAblegen(JsonObject d, string ordner)
    {
        if (d["modBilder"] is not JsonObject liste) return; d.Remove("modBilder"); if (d["images"] is not JsonObject bilder) d["images"] = bilder = [];
        Directory.CreateDirectory(ordner);
        foreach (var (k, v) in liste) { var f = Path.Combine(ordner, k + ".png"); File.WriteAllBytes(f, Convert.FromBase64String(S(v))); bilder[k] = f; }
    }
    /// <summary>Baut ein Spiel aus „Spiele bauen“ mit Mods in einen neuen Ordner unter <paramref name="parent"/>.</summary>
    public string BaueSpiele(string parent)
    {
        var d = Anwenden(); BilderAblegen(d, Path.Combine(parent, "mod-bilder")); var ziel = Path.Combine(parent, "spiel"); Directory.CreateDirectory(ziel);
        var ordner = GameDesign.BuildBrowser(d, ziel); File.WriteAllText(Path.Combine(ordner, "MODS.txt"), ModListe()); return ordner;
    }
    public string ModListe()
    {
        var sb = new StringBuilder($"{Spiel.Name}\nEingebaute Mods in Ladereihenfolge:\n");
        foreach (var m in Mods.Where(m => m.An)) sb.Append('\n').Append(ModPaket.Lizenzen(m));
        return sb.ToString();
    }

    // ---------------- Prüfen und ordnen ----------------

    static int[]? Zahlen(string? v) => v?.Split('.') is { Length: 3 } t && t.All(x => x.Length is > 0 and <= 5 && x.All(char.IsAsciiDigit)) ? [.. t.Select(int.Parse)] : null;
    public static bool VersionOk(string? v) => Zahlen(v) is not null;
    public static int VersionVergleich(string a, string b) { int[] x = Zahlen(a) ?? [0, 0, 0], y = Zahlen(b) ?? [0, 0, 0]; for (var i = 0; i < 3; i++) if (x[i] != y[i]) return x[i].CompareTo(y[i]); return 0; }

    /// <summary>Probleme, die das Spielen verhindern (leer = alles passt).</summary>
    public List<string> Probleme()
    {
        var l = new List<string>(); var kreis = Mods.Where(Kreis).ToList();
        foreach (var m in Mods.Where(m => m.An))
            foreach (var b in m.Braucht)
            {
                var q = ModOf(b.Id); var name = q?.Name ?? (b.Name == "" ? b.Id : b.Name);
                if (q is null) l.Add($"„{m.Name}“ braucht den Mod „{name}“. Er fehlt.");
                else if (!q.An) l.Add($"„{m.Name}“ braucht den Mod „{name}“. Er ist ausgeschaltet.");
                else if (VersionVergleich(q.Version, b.Ab) < 0) l.Add($"„{m.Name}“ braucht „{name}“ ab Version {b.Ab}. Vorhanden ist {q.Version}.");
                else if (Mods.IndexOf(q) > Mods.IndexOf(m) && !kreis.Contains(m)) l.Add($"„{name}“ muss vor „{m.Name}“ stehen. „Reihenfolge ordnen“ erledigt das.");
            }
        if (kreis.Where(m => m.An).Select(m => $"„{m.Name}“").ToList() is { Count: > 0 } k) l.Add($"Diese Mods brauchen sich gegenseitig: {string.Join(", ", k)}. Nimm eine Abhängigkeit heraus.");
        if (l.Count == 0 && Spiel.Daten is not null) try { Anwenden(); } catch (ArgumentException e) { l.Add(e.Message); }
        return l;
    }
    bool Kreis(Mod start)
    {
        var offen = new Stack<string>(start.Braucht.Select(b => b.Id)); var da = new HashSet<string>();
        while (offen.TryPop(out var id)) { if (id == start.Id) return true; if (da.Add(id) && ModOf(id) is { } m) foreach (var b in m.Braucht) offen.Push(b.Id); }
        return false;
    }
    /// <summary>Benötigte Mods nach vorn, sonst bleibt die Reihenfolge. Wirft bei einem Kreis. Ergebnis: hat sich etwas geändert?</summary>
    public bool Ordnen()
    {
        if (Mods.FirstOrDefault(Kreis) is { } k) throw new InvalidOperationException($"„{k.Name}“ braucht über andere Mods sich selbst. Nimm zuerst eine Abhängigkeit heraus.");
        var neu = new List<Mod>(); void Rein(Mod m) { if (neu.Contains(m)) return; foreach (var b in m.Braucht) if (ModOf(b.Id) is { } q) Rein(q); neu.Add(m); }
        foreach (var m in Mods) Rein(m); var anders = !neu.SequenceEqual(Mods); Mods = neu; return anders;
    }

    static bool IdOk(string? s) => s is { Length: > 0 and <= 40 } && s.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
    static bool TextOk(string? t, int max, bool leer = true, bool zeilen = false) => t is not null && t.Length <= max && (leer || t.Trim() != "") && !t.Any(c => char.IsControl(c) && !(zeilen && c == '\n'));
    /// <summary>Form eines einzelnen Mods, auch für fremde Pakete.</summary>
    public static string? ModProblem(Mod m, string spielArt)
    {
        if (!IdOk(m.Id)) return "Die Kennung des Mods ist ungültig.";
        if (!TextOk(m.Name, 60, false)) return "Der Name des Mods darf 1 bis 60 Zeichen haben.";
        if (!VersionOk(m.Version)) return "Die Version besteht aus drei Zahlen, zum Beispiel 1.0.0.";
        if (!TextOk(m.Text, 1000, zeilen: true) || !TextOk(m.Autor, 60) || !TextOk(m.Lizenz, 200, false)) return "Die Beschreibung darf 1000 Zeichen haben, der Autor 60. Die Lizenz braucht 1 bis 200 Zeichen.";
        if (m.Braucht is null || m.Braucht.Count > MaxBraucht || m.Braucht.Any(b => b is null || !IdOk(b.Id) || !VersionOk(b.Ab) || !TextOk(b.Name, 60) || b.Id == m.Id) || m.Braucht.DistinctBy(b => b.Id).Count() != m.Braucht.Count) return "Eine Abhängigkeit des Mods ist ungültig.";
        if (m.Eintraege is null || m.Eintraege.Count > MaxEintraege) return $"Ein Mod hat höchstens {MaxEintraege} Einträge.";
        foreach (var e in m.Eintraege)
        {
            if (e is null || e.Inhalt is null || Rang(e.Art) < 0 || !IdOk(e.Ziel)) return "Ein Eintrag des Mods ist ungültig.";
            if (!TextOk(e.Name, 200, false) || !TextOk(e.Quelle, 200) || !TextOk(e.Lizenz, 200)) return "Ein Eintrag hat einen ungültigen Namen, eine ungültige Quelle oder eine ungültige Lizenz.";
            if (ModPaket.InhaltProblem(spielArt, e) is { } p) return $"{ArtName(e.Art)} „{Kurz(e.Name, 60)}“: {p}";
        }
        return m.Eintraege.DistinctBy(e => e.Schluessel).Count() != m.Eintraege.Count ? "Ein Inhalt kommt im Mod doppelt vor." : null;
    }
    public string? Problem()
    {
        if (Spiel is null || Mods is null || Vorrang is null || Mods.Any(m => m is null)) return "Der Werkbank fehlen Teile.";
        if (V != 1) return "Diese Datei stammt aus einer anderen Version von Trendo.";
        if (Spiel.Daten is null && Mods.Count > 0) return "Der Werkbank fehlt das Spiel.";
        if (Spiel.Daten is not null && Spiel.Art is not ("pixel" or "spiele")) return "Die Spielart ist unbekannt.";
        if (Spiel.Daten is not null && Spiel.Art == "pixel" && PixelSpiel.Aus(Spiel.Daten).Problem() is { } sp) return sp;
        if (Mods.Count > MaxMods) return $"Mehr als {MaxMods} Mods gehen nicht.";
        if (Mods.DistinctBy(m => m.Id).Count() != Mods.Count) return "Einen Mod gibt es doppelt.";
        return Mods.Select(m => ModProblem(m, Spiel.Art)).FirstOrDefault(p => p is not null);
    }

    // ---------------- Arbeitskopie und Vergleich ----------------

    /// <summary>Vergleichsform: Herkunftstexte zählen nicht als Änderung.</summary>
    static string Form(ModEintrag e) { var o = e.Inhalt.DeepClone().AsObject(); if (e.Art == "bild" && o["bild"] is JsonObject b) b["herkunft"] = ""; return (e.Art == "level" ? e.Name : "") + o.ToJsonString(); }

    /// <summary>Prüfsumme des Spiels ohne diesen Mod. Ändert sie sich, passt eine alte Arbeitskopie nicht mehr.</summary>
    public string Stand(Mod m) => Sha(Encoding.UTF8.GetBytes(Anwenden(m).ToJsonString()));

    /// <summary>Übernimmt alles, was in der bearbeiteten Fassung anders ist als ohne diesen Mod. Gelöschtes bleibt im Spiel und wird gemeldet.</summary>
    public List<string> Uebernehmen(Mod m, JsonObject bearbeitet)
    {
        var vorher = Anwenden(m); var basis = Inhalte(Spiel.Art, vorher); var alt = basis.ToDictionary(e => e.Schluessel); var bisher = m.Eintraege.ToDictionary(e => e.Schluessel); var hin = new List<string>();
        bearbeitet = bearbeitet.DeepClone().AsObject();
        if (Spiel.Art == "pixel")
        {
            if (PixelSpiel.Aus(bearbeitet).Problem() is { } p) throw new ArgumentException(p);
            PixelSpieler x = PixelSpiel.Aus(vorher).Spieler, y = PixelSpiel.Aus(bearbeitet).Spieler;
            if ((x.Bild, x.BildLauf, x.BildSprung, x.Schuss) != (y.Bild, y.BildLauf, y.BildSprung, y.Schuss)) hin.Add("Die Spielfigur behält ihre Bilder und ihren Schuss. Ändere das Bild selbst, statt ein anderes zu wählen.");
            if (PixelSpiel.Aus(vorher).Ansicht != PixelSpiel.Aus(bearbeitet).Ansicht) hin.Add("Die Ansicht des Spiels bleibt wie im Original.");
            if (BizJson.To(PixelSpiel.Aus(vorher).Ton).ToJsonString() != BizJson.To(PixelSpiel.Aus(bearbeitet).Ton).ToJsonString()) hin.Add("Die Klänge des Spiels bleiben wie im Original.");
        }
        else
        {
            GameDesign.SettingsOf(bearbeitet); var ids = SpieleLevel(vorher).Select(l => l.Id).ToList(); var da0 = new HashSet<string>(ids); var i = 0;
            foreach (var o in WeitereLevel(bearbeitet)) // Plätze des Originals behalten ihre Kennung, alles dahinter ist neu
                if (++i < ids.Count) { if (ids[i].StartsWith("level-", StringComparison.Ordinal)) o.Remove("modId"); else o["modId"] = ids[i]; }
                else if (!IdOk(S(o["modId"])) || !da0.Add(S(o["modId"]))) { var n = BizJson.NewId("neu"); o["modId"] = n; da0.Add(n); }
            if (new[] { "rules", "texts", "objects", "abilities", "weapon", "sounds", "anims", "view", "playerImage", "backgroundImage" }.Any(k => (vorher[k]?.ToJsonString() ?? "") != (bearbeitet[k]?.ToJsonString() ?? "")))
                hin.Add("Geänderte Regeln, Texte, Töne, Animationen und Objektwerte sind nicht im Mod. Das geht nur bei Pixel-Spielen.");
        }
        var neu = Inhalte(Spiel.Art, bearbeitet); var liste = new List<ModEintrag>();
        foreach (var e in neu)
        {
            if (alt.TryGetValue(e.Schluessel, out var v) && Form(v) == Form(e)) continue;
            if (Spiel.Art == "spiele" && e.Art == "bild" && S(e.Inhalt["png"]) == "") { hin.Add($"Das Bild für „{e.Name}“ ist nicht im Mod. Es fehlt oder ist kein PNG bis 2 MB."); continue; }
            if (bisher.TryGetValue(e.Schluessel, out var b) && Form(b) == Form(e)) (e.Quelle, e.Lizenz) = (b.Quelle, b.Lizenz);
            else if (Spiel.Art == "spiele" && e.Art == "bild") e.Quelle = "Bilddatei aus „Spiele bauen“"; // Lizenz fragt der Export ab
            liste.Add(e);
        }
        var da = neu.Select(e => e.Schluessel).ToHashSet(); var weg = basis.Count(e => !da.Contains(e.Schluessel));
        if (weg > 0) hin.Add(weg == 1 ? "1 Inhalt fehlt in der Arbeitskopie. Ein Mod löscht nichts, im Spiel bleibt er erhalten." : $"{weg} Inhalte fehlen in der Arbeitskopie. Ein Mod löscht nichts, im Spiel bleiben sie erhalten.");
        if (liste.Count > MaxEintraege) throw new ArgumentException($"Ein Mod hat höchstens {MaxEintraege} Einträge.");
        m.Eintraege = liste; return hin;
    }

    /// <summary>Was ein Eintrag gegenüber dem Original ändert: Feld, vorher, nachher. Neue Inhalte haben kein Vorher.</summary>
    public List<(string Feld, string Vorher, string Nachher)> Vergleich(ModEintrag e)
    {
        var l = new List<(string, string, string)>(); var o = Original().FirstOrDefault(x => x.Schluessel == e.Schluessel);
        void F(string f, string? a, string b) { if (o is null || a != b) l.Add((f, o is null ? "" : a ?? "", b)); }
        T? Alt<T>() where T : class => o is null ? null : ModPaket.Lies<T>(o.Inhalt);
        if (e.Art is not ("regel" or "wert")) F("Name", o?.Name, e.Name);
        switch (Spiel.Art, e.Art)
        {
            case (_, "wert"): F(e.Name, o?.Inhalt["wert"]?.ToString(), $"{WertOf(Spiel.Art, e)}"); break;
            case ("spiele", "level"):
            {
                var a = Alt<ModSpieleLevel>(); var b = ModPaket.Lies<ModSpieleLevel>(e.Inhalt); static string G(ModSpieleLevel x) => $"{x.Zeilen.Max(z => z.Length)} × {x.Zeilen.Count} Felder"; F("Größe", a is null ? null : G(a), G(b));
                foreach (var (z, n) in new[] { ('o', "Münzen"), ('E', "Gegner"), ('^', "Stacheln"), ('F', "Sprungfedern"), ('C', "Speicherpunkte"), ('K', "Schlüssel"), ('D', "Türen") })
                    if ((a, b.Zeilen.Sum(r => r.Count(c => c == z))) is var (q, zahl) && (q is not null || zahl > 0)) F(n, $"{q?.Zeilen.Sum(r => r.Count(c => c == z))}", $"{zahl}");
                if (a is not null && Enumerable.Range(0, Math.Max(a.Zeilen.Count, b.Zeilen.Count)).Sum(y => { string p = a.Zeilen.ElementAtOrDefault(y) ?? "", q = b.Zeilen.ElementAtOrDefault(y) ?? ""; return Enumerable.Range(0, Math.Max(p.Length, q.Length)).Count(x => p.ElementAtOrDefault(x) != q.ElementAtOrDefault(x)); }) is > 0 and var anders) l.Add(("Geänderte Felder", "", $"{anders}"));
                break;
            }
            case ("spiele", _): F("Bild", S(o?.Inhalt["png"]) == "" ? "Standardbild" : "bisheriges Bild", "neues Bild"); break;
            case (_, "level"):
            {
                var a = Alt<ModLevel>(); var b = ModPaket.Lies<ModLevel>(e.Inhalt); F("Größe", a is null ? null : $"{a.Level.W} × {a.Level.H} Felder", $"{b.Level.W} × {b.Level.H} Felder"); F("Figuren und Gegenstände", $"{a?.Level.Objekte.Count}", $"{b.Level.Objekte.Count}");
                F("Startpunkt", a is null ? null : $"Feld {a.Level.StartX + 1}, {a.Level.StartY + 1}", $"Feld {b.Level.StartX + 1}, {b.Level.StartY + 1}"); F("Hintergrundfarbe", a?.Himmel, b.Himmel);
                static string K(ModLevel m, int x, int y) => y < m.Level.H && x < m.Level.W && m.Level.Boden[y][x] is var c && c != '.' ? m.Kacheln[c.ToString()] : "";
                if (a is not null && Enumerable.Range(0, Math.Max(a.Level.H, b.Level.H)).Sum(y => Enumerable.Range(0, Math.Max(a.Level.W, b.Level.W)).Count(x => K(a, x, y) != K(b, x, y))) is > 0 and var felder) l.Add(("Geänderte Felder", "", $"{felder}"));
                break;
            }
            case (_, "bild"): { var a = Alt<ModBild>(); var b = ModPaket.Lies<ModBild>(e.Inhalt); F("Größe", a is null ? null : $"{a.Bild.W} × {a.Bild.H}", $"{b.Bild.W} × {b.Bild.H}"); F("Einzelbilder", $"{a?.Bild.Bilder.Count}", $"{b.Bild.Bilder.Count}"); F("Bilder je Sekunde", $"{a?.Bild.Fps}", $"{b.Bild.Fps}"); break; }
            case (_, "regel"): F("Regel", o?.Name, e.Name); break;
            case (_, "kachel"): { var a = Alt<PixelKachel>(); var b = ModPaket.Lies<PixelKachel>(e.Inhalt); static string? N(PixelKachel? k) => PixelSpiel.KachelArten.FirstOrDefault(x => x.Id == k?.Art).Name; F("Eigenschaft", N(a), N(b) ?? b.Art); if (a is not null && a.Bild != b.Bild) l.Add(("Bild", "", "anderes Bild")); break; }
            default:
            {
                var a = Alt<PixelArt>(); var b = ModPaket.Lies<PixelArt>(e.Inhalt); static string? V(PixelArt? x) => PixelSpiel.Verhalten.FirstOrDefault(v => v.Id == x?.Verhalten).Name; F("Verhalten", V(a), V(b) ?? b.Verhalten); F("Tempo", $"{a?.Tempo}", $"{b.Tempo}"); F("Leben", $"{a?.Leben}", $"{b.Leben}");
                F("Versperrt den Weg", a is null ? null : a.Fest ? "ja" : "nein", b.Fest ? "ja" : "nein"); if (a is not null && a.Bild != b.Bild) l.Add(("Bild", "", "anderes Bild")); if (a is not null && (a.Feuert, a.Takt) != (b.Feuert, b.Takt)) l.Add(("Schuss", "", "geändert")); break;
            }
        }
        return l;
    }
}
