using System.IO.Compression;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Trendo.Core.Kreativ;
using Trendo.Core.Spiele.Pixel;

namespace Trendo.Core.Spiele.Mods;

/// <summary>Paketdatei .trendomod: ZIP mit manifest.json, lizenzen.txt, inhalt/NNNN.json und bilder/NNNN.png. Nur Daten. Fremde Pakete gelten als feindlich:
/// Es wird nichts auf die Platte entpackt, jede Datei hat eine feste Grenze und Prüfsumme, unbekannte Namen und Felder werden abgelehnt, Bilder neu gepackt.</summary>
public static partial class ModPaket
{
    public const string Endung = ".trendomod";
    public const long MaxPaket = 20L << 20, MaxGesamt = 40L << 20; public const int MaxDatei = 4 << 20, MaxBild = 2 << 20, MaxDateien = ModWerk.MaxEintraege + 2, MaxTiefe = 16, MaxSeite = 2048;

    public sealed class Datei { public string Name { get; set; } = ""; public long Bytes { get; set; } public string Sha256 { get; set; } = ""; }
    public sealed class Zeile { public string Art { get; set; } = ""; public string Ziel { get; set; } = ""; public string Name { get; set; } = ""; public string Quelle { get; set; } = ""; public string Lizenz { get; set; } = ""; public string Datei { get; set; } = ""; }
    public sealed class Manifest
    {
        public string Format { get; set; } = ""; public int Version { get; set; } public string SpielArt { get; set; } = ""; public string SpielKennung { get; set; } = ""; public string SpielName { get; set; } = "";
        public string Id { get; set; } = ""; public string Name { get; set; } = ""; public string ModVersion { get; set; } = ""; public string Text { get; set; } = ""; public string Autor { get; set; } = ""; public string Lizenz { get; set; } = "";
        public List<ModBraucht> Braucht { get; set; } = []; public List<Zeile> Eintraege { get; set; } = []; public List<Datei> Dateien { get; set; } = [];
    }

    /// <summary>Streng: keine unbekannten oder doppelten Felder, keine null-Werte, begrenzte Tiefe.</summary>
    static readonly JsonSerializerOptions Streng = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, MaxDepth = MaxTiefe, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, AllowDuplicateProperties = false, RespectNullableAnnotations = true };
    static readonly JsonSerializerOptions Schoen = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    [GeneratedRegex(@"^(manifest\.json|lizenzen\.txt|inhalt/[0-9]{4}\.json|bilder/[0-9]{4}\.png)$", RegexOptions.CultureInvariant)] private static partial Regex NameOk();

    internal static T Lies<T>(JsonNode n) { try { return n.Deserialize<T>(Streng) ?? throw new InvalidDataException("Ein Inhalt ist leer."); } catch (JsonException) { throw new InvalidDataException("Ein Inhalt hat unbekannte oder falsche Angaben."); } }

    // ---------------- Inhalte prüfen ----------------

    internal static string? BildProblem(ModBild q)
    {
        if (q.Farben.Count > PixelSpiel.MaxFarben || q.Farben.Any(f => f is not { Length: 7 } || f[0] != '#' || f.AsSpan(1).IndexOfAnyExcept("0123456789abcdefABCDEF") >= 0)) return "Die Farben sind ungültig.";
        return new PixelSpiel { Farben = q.Farben }.BildProblem(q.Bild);
    }
    internal static string? LevelProblem(ModLevel q)
    {
        var l = q.Level; if (string.IsNullOrWhiteSpace(l.Name) || l.Name.Length > 40) return "Jedes Level braucht einen Namen mit höchstens 40 Zeichen.";
        if (q.Kacheln.Count > PixelSpiel.MaxKacheln || q.Kacheln.Any(k => k.Key is not { Length: 1 } || PixelSpiel.Zeichen.IndexOf(k.Key[0]) < 1 || k.Value is not { Length: > 0 and <= 40 })) return "Die Kachelliste ist ungültig.";
        if (q.Himmel is not { Length: 7 } || q.Himmel[0] != '#' || q.Himmel.AsSpan(1).IndexOfAnyExcept("0123456789abcdefABCDEF") >= 0) return "Die Hintergrundfarbe ist ungültig.";
        if (l.Boden.Count > PixelSpiel.MaxHoehe || l.Hinten.Count != l.Boden.Count || l.Objekte.Count > PixelSpiel.MaxObjekte || l.Objekte.Any(o => o is null)) return "Die Karte ist zu groß oder unvollständig.";
        return l.Boden.Concat(l.Hinten).Any(z => z is null || z.Length != l.W || z.Length > PixelSpiel.MaxBreite || z.Any(c => c != '.' && !q.Kacheln.ContainsKey(c.ToString()))) ? "Die Karte ist nicht rechteckig oder nutzt eine unbekannte Kachel." : null;
    }
    internal static string? SpieleLevelProblem(ModSpieleLevel q) =>
        q.Zeilen.Count is < 1 or > 16 || q.Deko.Count > 16 || q.Zeilen.Concat(q.Deko).Any(z => z is null || z.Length is < 1 or > 200) ? "Ein Level hat 1 bis 16 Zeilen mit höchstens 200 Feldern."
        : q.Zeilen.Any(z => z.Any(c => !GameStudio.Tiles.Contains(c))) || q.Deko.Any(z => z.Any(c => !GameStudio.DecoTiles.Contains(c))) ? "Das Level enthält ein unbekanntes Feld." : null;

    /// <summary>Prüft einen Eintrag ohne das Spiel. Ob Verweise passen, prüft das Anwenden.</summary>
    public static string? InhaltProblem(string spielArt, ModEintrag e)
    {
        try
        {
            switch (spielArt, e.Art)
            {
                case (_, "wert"): ModWerk.WertOf(spielArt, e); return null;
                case ("pixel", "bild"): return BildProblem(Lies<ModBild>(e.Inhalt));
                case ("pixel", "kachel"): Lies<PixelKachel>(e.Inhalt); return null;
                case ("pixel", "art"): Lies<PixelArt>(e.Inhalt); return null;
                case ("pixel", "regel"): return Lies<PixelRegel>(e.Inhalt).Dann.Count is < 1 or > PixelSpiel.MaxTaten ? "Die Regel hat keine gültige Folge." : null;
                case ("pixel", "level"): return LevelProblem(Lies<ModLevel>(e.Inhalt));
                case ("spiele", "level"): return SpieleLevelProblem(Lies<ModSpieleLevel>(e.Inhalt));
                case ("spiele", "bild"):
                    if (GameStudio.ImageKinds.All(k => k.Id != e.Ziel)) return "Für diese Objektart gibt es kein Bild.";
                    var b = Convert.FromBase64String(Lies<ModPng>(e.Inhalt).Png); if (b.Length > MaxBild) return "Das Bild ist größer als 2 MB."; PixelImport.PngMasse(b); return null;
                default: return "Diese Art von Inhalt gibt es im Spiel nicht.";
            }
        }
        catch (Exception x) when (x is InvalidDataException or ArgumentException or FormatException) { return x is FormatException ? "Das Bild ist beschädigt." : x.Message; }
    }

    /// <summary>Liest nur die Bildpunkte und packt sie neu. Angehängte Daten und Zusatzblöcke fallen weg.</summary>
    public static byte[] SauberesPng(byte[] png, Func<byte[], Pixmap>? leser = null)
    {
        if (png.Length > MaxBild) throw new InvalidDataException("Das Bild ist größer als 2 MB.");
        var (w, h) = PixelImport.PngMasse(png); if (w > MaxSeite || h > MaxSeite) throw new InvalidDataException($"Das Bild ist größer als {MaxSeite} × {MaxSeite} Bildpunkte.");
        var neu = PngCodec.Encode(PixelImport.Png(png, leser), fast: false); return neu.Length <= MaxBild ? neu : throw new InvalidDataException("Das Bild ist neu gepackt größer als 2 MB. Nimm ein kleineres.");
    }

    // ---------------- Schreiben ----------------

    public static string Lizenzen(Mod m)
    {
        var sb = new StringBuilder($"{m.Name} {m.Version}{(m.Autor == "" ? "" : " von " + m.Autor)}\nLizenz des Mods: {m.Lizenz}\n");
        foreach (var e in m.Eintraege) sb.Append($"- {ModWerk.ArtName(e.Art)} „{e.Name}“: {(e.Quelle == "" ? "gehört zum Mod" : e.Quelle)}{(e.Lizenz == "" ? "" : ", " + e.Lizenz)}\n");
        return sb.ToString();
    }
    /// <summary>Einträge mit fremder Quelle, denen die Lizenz fehlt. Solange es welche gibt, entsteht kein Paket und kein Spiel zum Weitergeben.</summary>
    public static List<ModEintrag> OhneLizenz(Mod m) => [.. m.Eintraege.Where(e => e.Art == "bild" && e.Quelle != "" && e.Lizenz == "")];
    public static void LizenzPflicht(Mod m)
    { var o = OhneLizenz(m); if (o.Count > 0) throw new InvalidOperationException($"Im Mod „{m.Name}“ fehlt die Lizenz für „{o[0].Name}“{(o.Count == 1 ? "" : o.Count == 2 ? " und 1 weiteres Bild" : $" und {o.Count - 1} weitere Bilder")}. Trag sie unter „Inhalt“ ein."); }

    public static byte[] Schreibe(ModSpiel spiel, Mod m)
    {
        if (m.Eintraege.Count == 0) throw new InvalidOperationException("Der Mod ist noch leer.");
        if (ModWerk.ModProblem(m, spiel.Art) is { } p) throw new ArgumentException(p);
        LizenzPflicht(m); var dateien = new SortedDictionary<string, byte[]>(StringComparer.Ordinal); var utf = new UTF8Encoding(false);
        var f = new Manifest { Format = "trendo-mod", Version = 1, SpielArt = spiel.Art, SpielKennung = spiel.Kennung, SpielName = spiel.Name, Id = m.Id, Name = m.Name, ModVersion = m.Version, Text = m.Text, Autor = m.Autor, Lizenz = m.Lizenz, Braucht = m.Braucht };
        foreach (var e in m.Eintraege)
        {
            var bild = spiel.Art == "spiele" && e.Art == "bild"; var name = $"{(bild ? "bilder" : "inhalt")}/{f.Eintraege.Count + 1:0000}.{(bild ? "png" : "json")}";
            dateien[name] = bild ? Convert.FromBase64String(Lies<ModPng>(e.Inhalt).Png) : utf.GetBytes(e.Inhalt.ToJsonString());
            f.Eintraege.Add(new() { Art = e.Art, Ziel = e.Ziel, Name = e.Name, Quelle = e.Quelle, Lizenz = e.Lizenz, Datei = name });
        }
        dateien["lizenzen.txt"] = utf.GetBytes(Lizenzen(m)); f.Dateien = [.. dateien.Select(x => new Datei { Name = x.Key, Bytes = x.Value.Length, Sha256 = ModWerk.Sha(x.Value) })];
        dateien["manifest.json"] = utf.GetBytes(JsonSerializer.Serialize(f, Schoen));
        if (dateien.Values.Any(b => b.Length > MaxDatei) || dateien.Values.Sum(b => (long)b.Length) > MaxGesamt) throw new InvalidOperationException("Der Mod ist zu groß für eine Paketdatei (höchstens 40 MB).");
        var zip = PixelExport.Zip(dateien); return zip.Length <= MaxPaket ? zip : throw new InvalidOperationException("Der Mod ist zu groß für eine Paketdatei (gepackt höchstens 20 MB).");
    }

    // ---------------- Lesen ----------------

    static InvalidDataException Nein(string grund) => new("Dieses Mod-Paket wird nicht eingelesen: " + grund);

    /// <summary>Liest ein fremdes Paket für genau dieses Spiel. Der Mod kommt ausgeschaltet zurück. <paramref name="leser"/>: PNG-Leser der Oberfläche.</summary>
    public static Mod Lade(byte[] paket, ModSpiel spiel, Func<byte[], Pixmap>? leser = null)
    {
        if (paket.Length > MaxPaket) throw Nein("Es ist größer als 20 MB.");
        var dateien = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        try
        {
            using var z = new ZipArchive(new MemoryStream(paket, false), ZipArchiveMode.Read); if (z.Entries.Count > MaxDateien) throw Nein("Es enthält zu viele Dateien.");
            long summe = 0;
            foreach (var e in z.Entries)
            {
                if (!NameOk().IsMatch(e.FullName) || e.FullName.EndsWith('\n')) throw Nein($"„{ModWerk.Kurz(e.FullName, 60)}“ gehört nicht in ein Mod-Paket. Erlaubt sind nur Daten und Bilder, keine Programme.");
                if (dateien.ContainsKey(e.FullName)) throw Nein("Eine Datei kommt doppelt vor.");
                using var s = e.Open(); using var ms = new MemoryStream(); var puffer = new byte[81920]; int n; // nie der angegebenen Größe glauben
                while ((n = s.Read(puffer)) > 0) { if (ms.Length + n > MaxDatei || (summe += n) > MaxGesamt) throw Nein("Es wird beim Entpacken zu groß."); ms.Write(puffer, 0, n); }
                dateien[e.FullName] = ms.ToArray();
            }
        }
        catch (InvalidDataException e) when (!e.Message.StartsWith("Dieses Mod-Paket", StringComparison.Ordinal)) { throw Nein("Die Datei ist kein gültiges ZIP oder beschädigt."); }
        catch (Exception e) when (e is IOException or NotSupportedException or ArgumentException or OverflowException) { throw Nein("Die Datei ist beschädigt oder verschlüsselt."); }

        if (!dateien.Remove("manifest.json", out var mb)) throw Nein("Das Inhaltsverzeichnis fehlt.");
        var f = Json<Manifest>(mb, "Das Inhaltsverzeichnis");
        if (f.Format != "trendo-mod") throw Nein("Es ist kein Mod aus Trendo."); if (f.Version != 1) throw Nein("Es stammt aus einer anderen Version von Trendo.");
        if (f.SpielArt != spiel.Art || f.SpielKennung != spiel.Kennung) throw Nein($"Es gehört zu einem anderen Spiel („{ModWerk.Kurz(f.SpielName, 60)}“).");
        if (f.Dateien.Any(d => d is null) || f.Eintraege.Any(e => e is null) || f.Eintraege.Count > ModWerk.MaxEintraege) throw Nein("Das Inhaltsverzeichnis ist ungültig.");
        if (f.Dateien.Count != dateien.Count || f.Dateien.DistinctBy(d => d.Name).Count() != f.Dateien.Count) throw Nein("Inhaltsverzeichnis und Dateien passen nicht zusammen.");
        foreach (var d in f.Dateien) if (!dateien.TryGetValue(d.Name, out var b) || b.Length != d.Bytes || !ModWerk.Sha(b).Equals(d.Sha256, StringComparison.Ordinal)) throw Nein($"Die Prüfsumme von „{ModWerk.Kurz(d.Name, 60)}“ stimmt nicht. Das Paket ist beschädigt oder verändert.");
        dateien.Remove("lizenzen.txt"); if (f.Eintraege.Count == 0 || f.Eintraege.Count != dateien.Count || f.Eintraege.DistinctBy(e => e.Datei).Count() != dateien.Count) throw Nein("Einträge und Dateien passen nicht zusammen.");

        var m = new Mod { Id = f.Id, Name = f.Name, Version = f.ModVersion, Text = f.Text, Autor = f.Autor, Lizenz = f.Lizenz, Braucht = f.Braucht, An = false, Fremd = true };
        foreach (var e in f.Eintraege)
        {
            if (!dateien.TryGetValue(e.Datei, out var b)) throw Nein("Einträge und Dateien passen nicht zusammen.");
            var bild = spiel.Art == "spiele" && e.Art == "bild"; if (bild != e.Datei.StartsWith("bilder/", StringComparison.Ordinal)) throw Nein("Ein Eintrag verweist auf die falsche Datei.");
            JsonObject inhalt;
            if (bild) { try { inhalt = new() { ["png"] = Convert.ToBase64String(SauberesPng(b, leser)) }; } catch (Exception x) when (x is InvalidDataException or NotSupportedException or ArgumentException or IOException or IndexOutOfRangeException) { throw Nein($"Das Bild „{ModWerk.Kurz(e.Name, 60)}“ ist beschädigt oder zu groß."); } }
            else inhalt = Json<JsonObject>(b, "Ein Inhalt");
            m.Eintraege.Add(new() { Art = e.Art, Ziel = e.Ziel, Name = e.Name, Quelle = e.Quelle, Lizenz = e.Lizenz, Inhalt = inhalt });
        }
        return ModWerk.ModProblem(m, spiel.Art) is { } p ? throw Nein(p) : m;
    }
    static T Json<T>(byte[] b, string was) { try { return JsonSerializer.Deserialize<T>(b, Streng) ?? throw Nein($"{was} ist leer."); } catch (Exception e) when (e is JsonException or ArgumentException) { throw Nein($"{was} hat unbekannte, doppelte oder zu tief verschachtelte Angaben."); } }
}
