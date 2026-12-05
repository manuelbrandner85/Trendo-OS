using System.Collections.Concurrent;
using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;

namespace Trendo.Core.Print3D;

/// <summary>T-0819: Druckqualität in Alltagswörtern statt Millimetern.</summary>
public enum PrintQuality { Schnell, Standard, Fein, Stabil }

/// <summary>T-0819: Profile des installierten Slicers (Bambu Studio oder OrcaSlicer) zur Laufzeit lesen und zu vollständigen JSON-Dateien auflösen.
/// Die mitgelieferten Profile sind vererbt („inherits“, „include“); die Befehlszeile des Slicers braucht sie aufgelöst. Es wird nichts kopiert oder ins
/// Repo übernommen – Trendo liest nur die Dateien des getrennt installierten Programms.</summary>
public static class BambuProfiles
{
    public sealed record Choice(string Machine, string Process, string Filament);
    public sealed record ProfileFiles(string Machine, string Process, string Filament);

    static readonly ConcurrentDictionary<string, FolderCache.Entry<Dictionary<string, (string File, JsonObject Json)>>> Cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Ordner mit den Bambu-Profilen neben der Programmdatei (Bambu Studio und OrcaSlicer: resources/profiles/BBL).</summary>
    public static string? Root(string slicerExe)
    {
        var dir = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(slicerExe)) ?? "", "resources", "profiles", "BBL");
        return Directory.Exists(dir) ? dir : null;
    }

    /// <summary>Name der Maschinen-Vorlage zum Druckermodell („A1 mini“ → „Bambu Lab A1 mini 0.4 nozzle“).</summary>
    public static string MachineName(string model) => $"Bambu Lab {(model.Trim().Length == 0 ? "A1" : model.Trim())} 0.4 nozzle";

    /// <summary>T-0819: Der Zwischenspeicher gilt nur, solange sich die Profildateien nicht ändern (Anzahl, Größe, Änderungszeit) – nach einem Update
    /// des Slicers liest Trendo die neuen Vorlagen ohne Neustart.</summary>
    static Dictionary<string, (string File, JsonObject Json)> Index(string root, string kind) =>
        FolderCache.Get(Cache, Path.Combine(root, kind), "*.json", dir =>
        {
            var d = new Dictionary<string, (string, JsonObject)>(StringComparer.Ordinal);
            if (!Directory.Exists(dir)) return d;
            foreach (var f in Directory.EnumerateFiles(dir, "*.json", SearchOption.AllDirectories))
            {
                try { if (ParseLenient(File.ReadAllText(f)) is JsonObject o && o["name"] is JsonValue nv && nv.TryGetValue<string>(out var n) && n.Length > 0) d.TryAdd(n, (f, o)); }
                catch (Exception e) when (e is JsonException or IOException or InvalidOperationException or UnauthorizedAccessException) { }
            }
            return d;
        });

    /// <summary>JSON lesen wie der Slicer selbst: doppelte Schlüssel (kommen in den mitgelieferten Profilen vor) – der letzte gilt.</summary>
    public static JsonNode? ParseLenient(string json)
    {
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        return Convert(doc.RootElement);
        static JsonNode? Convert(JsonElement e) => e.ValueKind switch
        {
            JsonValueKind.Object => Obj(e),
            JsonValueKind.Array => new JsonArray([.. e.EnumerateArray().Select(Convert)]),
            JsonValueKind.String => JsonValue.Create(e.GetString()),
            JsonValueKind.Number => e.TryGetInt64(out var l) ? JsonValue.Create(l) : JsonValue.Create(e.GetDouble()),
            JsonValueKind.True => JsonValue.Create(true),
            JsonValueKind.False => JsonValue.Create(false),
            _ => null,
        };
        static JsonObject Obj(JsonElement e) { var o = new JsonObject(); foreach (var p in e.EnumerateObject()) o[p.Name] = Convert(p.Value); return o; }
    }

    /// <summary>Ein Profil mit allen Vorfahren und eingebundenen Vorlagen zu einem vollständigen Satz auflösen (Kind überschreibt Eltern).</summary>
    public static JsonObject Resolve(string root, string kind, string name)
    {
        var idx = Index(root, kind);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        JsonObject Go(string n)
        {
            if (!seen.Add(n)) throw new InvalidOperationException($"Profil „{n}“ erbt im Kreis.");
            if (!idx.TryGetValue(n, out var e)) throw new InvalidOperationException($"Das Profil „{n}“ fehlt im Slicer-Ordner.");
            var r = Str(e.Json["inherits"]) is { Length: > 0 } parent ? Go(parent) : new JsonObject();
            if (e.Json["include"] is JsonArray inc)
                foreach (var i in inc.Select(Str).OfType<string>())
                    if (idx.TryGetValue(i, out var t)) foreach (var kv in t.Json) if (kv.Key is not ("name" or "instantiation" or "inherits" or "include")) r[kv.Key] = kv.Value?.DeepClone();
            foreach (var kv in e.Json) r[kv.Key] = kv.Value?.DeepClone();
            r.Remove("inherits"); r.Remove("include");
            return r;
        }
        return Go(name);
    }

    static string? Str(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    static bool Compatible(JsonObject resolved, string machine) =>
        resolved["compatible_printers"] is not JsonArray a || a.Count == 0 || a.Any(x => Str(x) == machine);

    /// <summary>Welche Profile zu Druckermodell, Qualität und Material passen. Wirft mit verständlicher Meldung, wenn das Modell unbekannt ist.</summary>
    public static Choice Pick(string root, string model, PrintQuality q, string materialId)
    {
        var machine = MachineName(model);
        if (!Index(root, "machine").ContainsKey(machine)) throw new InvalidOperationException($"Für den Drucker „{model}“ bringt der Slicer keine Vorlage mit. Bitte das Druckermodell prüfen.");
        var m = Resolve(root, "machine", machine);
        var procs = Index(root, "process").Where(p => p.Value.Json["instantiation"]?.ToString() == "true" && p.Value.Json["compatible_printers"] is JsonArray a && a.Any(x => Str(x) == machine)).Select(p => p.Key).ToList();
        string? Find(params string[] prefixes) => prefixes.Select(px => procs.FirstOrDefault(n => n.StartsWith(px, StringComparison.Ordinal))).FirstOrDefault(n => n is not null);
        var std = Str(m["default_print_profile"]) is { } dp && procs.Contains(dp) ? dp : Find("0.20mm Standard") ?? procs.FirstOrDefault()
            ?? throw new InvalidOperationException($"Für „{model}“ fehlt eine Druck-Vorlage im Slicer.");
        var process = q switch
        {
            PrintQuality.Schnell => Find("0.28mm Extra Draft", "0.24mm Draft", "0.24mm") ?? std,
            PrintQuality.Fein => Find("0.12mm Fine", "0.12mm High Quality", "0.16mm High Quality", "0.16mm Optimal") ?? std,
            PrintQuality.Stabil => Find("0.20mm Strength") ?? std,
            _ => std,
        };
        var prefix = materialId switch { "petg" => "Bambu PETG Basic", "abs" => "Bambu ABS", "tpu" => "Bambu TPU 95A", "asa" => "Bambu ASA", _ => "Bambu PLA Basic" };
        var generic = materialId switch { "petg" => "Generic PETG", "abs" => "Generic ABS", "tpu" => "Generic TPU", "asa" => "Generic ASA", _ => "Generic PLA" };
        var fidx = Index(root, "filament");
        string? FindFil(string px) => fidx.Where(f => f.Key.StartsWith(px, StringComparison.Ordinal) && f.Value.Json["instantiation"]?.ToString() == "true" && !f.Key.Contains("nozzle", StringComparison.Ordinal))
            .Select(f => f.Key).OrderBy(k => k.Length).FirstOrDefault(k => Compatible(Resolve(root, "filament", k), machine));
        var fil = FindFil(prefix) ?? FindFil(generic)
            ?? (m["default_filament_profile"] is JsonArray df && Str(df.FirstOrDefault()) is { } d0 && fidx.ContainsKey(d0) ? d0 : null)
            ?? throw new InvalidOperationException($"Für „{model}“ fehlt eine Filament-Vorlage im Slicer.");
        return new(machine, process, fil);
    }

    /// <summary>Aufgelöste Profile als JSON in <paramref name="dir"/> schreiben. Stützen und Stabil-Werte als Änderung im Druck-Profil.</summary>
    public static ProfileFiles Write(string root, Choice c, string dir, PrintQuality q, bool supports, int? infillPercent = null)
    {
        Directory.CreateDirectory(dir);
        var m = Resolve(root, "machine", c.Machine); var p = Resolve(root, "process", c.Process); var f = Resolve(root, "filament", c.Filament);
        if (supports) { p["enable_support"] = "1"; p["support_type"] = "tree(auto)"; }
        else p["enable_support"] = "0";
        if (q == PrintQuality.Stabil && !c.Process.Contains("Strength", StringComparison.Ordinal)) { p["wall_loops"] = "4"; p["sparse_infill_density"] = "40%"; }
        if (infillPercent is { } inf) p["sparse_infill_density"] = Math.Clamp(inf, 0, 100).ToString(CultureInfo.InvariantCulture) + "%";
        string Save(string name, JsonObject o) { var path = Path.Combine(dir, name); File.WriteAllText(path, o.ToJsonString(new JsonSerializerOptions { WriteIndented = true })); return path; }
        return new(Save("maschine.json", m), Save("druck.json", p), Save("filament.json", f));
    }

    /// <summary>Druckfläche aus der Maschinen-Vorlage (printable_area, printable_height); null, wenn nicht lesbar.</summary>
    public static Cad.PrintPrep.Plate? Plate(string root, string model)
    {
        try
        {
            var m = Resolve(root, "machine", MachineName(model));
            var pts = (m["printable_area"] as JsonArray ?? []).Select(x => Str(x)?.Split('x')).OfType<string[]>().Where(a => a.Length == 2)
                .Select(a => (X: double.Parse(a[0], CultureInfo.InvariantCulture), Y: double.Parse(a[1], CultureInfo.InvariantCulture))).ToList();
            if (pts.Count < 3 || !double.TryParse(m["printable_height"]?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var h)) return null;
            return new($"Bambu Lab {model}", pts.Max(p => p.X) - pts.Min(p => p.X), pts.Max(p => p.Y) - pts.Min(p => p.Y), h);
        }
        catch (Exception e) when (e is InvalidOperationException or FormatException or JsonException) { return null; }
    }
}

/// <summary>T-0819: Ergebnis eines Laufs des Slicers aus der fertigen .gcode.3mf (Metadata/slice_info.config): Dauer und Gramm – die genauen Zahlen
/// für die Anzeige vor dem Druck.</summary>
public sealed record SliceInfo(bool HasGcode, int Seconds, double Grams, double Meters, bool Outside)
{
    /// <summary>T-0819: Filamente, die die Druckdatei wirklich braucht (Nummer im Projekt, Sorte wie „PLA“, Farbe) – Grundlage der AMS-Zuordnung.</summary>
    public IReadOnlyList<SliceFilament> Filaments { get; init; } = [];

    /// <summary>Höchstgröße der entpackten slice_info.config (die Datei kann aus dem Internet stammen).</summary>
    public const long MaxInfoBytes = 20_000_000;

    public static SliceInfo Read(string gcode3mf)
    {
        using var zip = ZipFile.OpenRead(gcode3mf);
        var g = zip.GetEntry("Metadata/plate_1.gcode");
        var info = zip.GetEntry("Metadata/slice_info.config");
        int sec = 0; double grams = 0, meters = 0; var outside = false; var fils = new List<SliceFilament>();
        if (info is not null)
        {
            XDocument x; using (var s = new Cad.PrintPrep.BudgetStream(info.Open(), MaxInfoBytes, MaxInfoBytes)) x = XDocument.Load(s);
            string? Meta(string k) => x.Descendants("metadata").FirstOrDefault(e => (string?)e.Attribute("key") == k)?.Attribute("value")?.Value;
            int.TryParse(Meta("prediction"), NumberStyles.Integer, CultureInfo.InvariantCulture, out sec);
            double.TryParse(Meta("weight"), NumberStyles.Float, CultureInfo.InvariantCulture, out grams);
            outside = Meta("outside") == "true";
            meters = x.Descendants("filament").Sum(e => double.TryParse((string?)e.Attribute("used_m"), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0);
            foreach (var f in x.Descendants("filament"))
                if (int.TryParse((string?)f.Attribute("id"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && id is >= 1 and <= 64)
                    fils.Add(new(id, ((string?)f.Attribute("type") ?? "").Trim(), ((string?)f.Attribute("color") ?? "").Trim()));
        }
        return new(g is not null && g.Length > 0, sec, grams, meters, outside) { Filaments = [.. fils.DistinctBy(f => f.Id).OrderBy(f => f.Id)] };
    }

    /// <summary>Kosten in Euro aus Gramm und Spulenpreis (Euro je Kilogramm).</summary>
    public double Euro(double euroPerKg) => Math.Round(Grams / 1000.0 * euroPerKg, 2);
    public string DurationText => Seconds <= 0 ? "unbekannt" : Seconds >= 3600 ? $"{Seconds / 3600} h {Seconds % 3600 / 60:00} min" : $"{Math.Max(1, Seconds / 60)} min";
}

/// <summary>Ein Filament der Druckdatei: Nummer im Projekt (1 = erstes Filament), Sorte („PLA“, „PETG“ …) und Farbe („#RRGGBB“).</summary>
public sealed record SliceFilament(int Id, string Type, string Color);

/// <summary>T-0819: Welches AMS-Fach bekommt welches Filament der Druckdatei? Entscheidend ist das Material in der Datei, nicht die Auswahl im Studio.</summary>
/// <param name="Ok">false = so nicht drucken (Spule fehlt) – die Warnungen sagen, was fehlt.</param>
public sealed record AmsPlan(IReadOnlyList<int>? Mapping, IReadOnlyList<string> Warnings, bool Ok = true)
{
    /// <summary>Plan bauen: je Filament der Datei erst ein freies Fach mit gleicher Sorte und Farbe, dann gleicher Sorte, dann (nur bei einem einzigen Filament)
    /// das aktive Fach mit Warnung. Ohne belegte Fächer: null = Spule außen. Index im Ergebnis = Filament-Nummer − 1, nicht benutzte Nummern = −1.</summary>
    public static AmsPlan For(IReadOnlyList<BambuTray> trays, IReadOnlyList<SliceFilament> filaments)
    {
        var loaded = trays.Where(t => t.Type.Length > 0).ToList();
        if (loaded.Count == 0) return filaments.Count > 1 ? new(null, ["Die Datei braucht mehrere Filamente, aber im AMS steckt keine Spule."], false) : new(null, []);
        static int Idx(BambuTray t) => (t.Ams - 1) * 4 + t.Slot - 1;
        if (filaments.Count == 0) return new([Idx(loaded.FirstOrDefault(t => t.Active) ?? loaded[0])], ["In der Druckdatei steht kein Material – Trendo nimmt das aktive Fach."]);
        static string Norm(string c) => c.TrimStart('#').ToUpperInvariant() is var h && h.Length >= 6 ? h[..6] : h;
        var used = new HashSet<int>(); var map = Enumerable.Repeat(-1, filaments.Max(f => f.Id)).ToArray(); var warn = new List<string>();
        foreach (var f in filaments)
        {
            bool Same(BambuTray t) => t.Type.Equals(f.Type, StringComparison.OrdinalIgnoreCase);
            bool Kind(BambuTray t) => f.Type.Length > 0 && t.Type.StartsWith(f.Type, StringComparison.OrdinalIgnoreCase);
            var free = loaded.Where(t => !used.Contains(Idx(t))).ToList();
            var pick = free.FirstOrDefault(t => Same(t) && Norm(t.ColorHex) == Norm(f.Color)) ?? free.FirstOrDefault(t => Same(t) && t.Active) ?? free.FirstOrDefault(Same)
                ?? free.FirstOrDefault(t => Kind(t) && t.Active) ?? free.FirstOrDefault(Kind);
            if (pick is null && filaments.Count == 1)
            {
                pick = free.FirstOrDefault(t => t.Active) ?? free.FirstOrDefault();
                if (pick is not null) warn.Add($"Die Datei ist für {(f.Type.Length > 0 ? f.Type : "ein anderes Material")} vorbereitet, im AMS steckt {pick.Type} (Fach {pick.Ams}-{pick.Slot}). Passt das nicht, neu vorbereiten.");
            }
            if (pick is null) { warn.Add($"Für Filament {f.Id} ({(f.Type.Length > 0 ? f.Type : "unbekannt")}) steckt keine passende Spule im AMS."); return new(null, warn, false); }
            used.Add(Idx(pick)); map[f.Id - 1] = Idx(pick);
        }
        return new(map, warn);
    }
}

/// <summary>T-0819: Fehlermeldungen des Druckers (HMS, print_error) in deutschem Klartext. Die Texte bringt Bambu Studio in resources/hms mit;
/// Trendo liest sie nur zur Laufzeit aus dem installierten Programm und kopiert sie nicht.</summary>
public static class BambuHmsText
{
    static readonly ConcurrentDictionary<string, FolderCache.Entry<Dictionary<string, string>>> Cache = new(StringComparer.OrdinalIgnoreCase);

    static Dictionary<string, string> Load(string hmsDir) => FolderCache.Get(Cache, hmsDir, "hms_de_*.json", dir =>
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(dir)) return d;
        foreach (var f in Directory.EnumerateFiles(dir, "hms_de_*.json"))
            try
            {
                if (BambuProfiles.ParseLenient(File.ReadAllText(f))?["data"] is not JsonObject data) continue;
                foreach (var part in new[] { "device_hms", "device_error" })
                    foreach (var e in (data[part]?["de"] as JsonArray ?? []).OfType<JsonObject>())
                        if (e["ecode"]?.GetValue<string>() is { } code && e["intro"]?.GetValue<string>() is { Length: > 0 } intro) d.TryAdd(code, intro.Trim());
            }
            catch (Exception e) when (e is JsonException or IOException or InvalidOperationException or UnauthorizedAccessException) { }
        return d;
    });

    /// <summary>Ordner mit den Texten neben dem Slicer (resources/hms) oder null.</summary>
    public static string? Dir(string? slicerExe) => slicerExe is null ? null : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(slicerExe)) ?? "", "resources", "hms") is var d && Directory.Exists(d) ? d : null;

    /// <summary>Text zu einem HMS-Code (16 Hex-Zeichen) oder einem print_error (8 Hex-Zeichen). null, wenn unbekannt.</summary>
    public static string? Lookup(string? hmsDir, string code) => hmsDir is null ? null : Load(hmsDir).GetValueOrDefault(code.Replace("_", "", StringComparison.Ordinal));

    /// <summary>Den Text in „Was ist los?“ und „Was tun?“ teilen: Der erste Satz beschreibt das Problem, der Rest die Abhilfe.</summary>
    public static (string What, string Todo) Split(string text)
    {
        var i = text.IndexOf(". ", StringComparison.Ordinal);
        return i < 0 ? (text, "Drucker prüfen; hilft das nicht, den Drucker aus- und wieder einschalten.") : (text[..(i + 1)], text[(i + 2)..].Trim());
    }
}

/// <summary>T-0819: Zwischenspeicher für Dateien des installierten Slicers, der sich bei Änderungen im Ordner selbst erneuert. Geprüft wird höchstens alle
/// <see cref="RecheckAfter"/> (eine Vorbereitung liest dieselben Vorlagen sehr oft hintereinander).</summary>
public static class FolderCache
{
    public sealed record Entry<T>(T Value, string Stamp, DateTime CheckedUtc);

    /// <summary>Wie lange ein geprüfter Stand ohne erneuten Blick in den Ordner gilt.</summary>
    public static TimeSpan RecheckAfter { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>Kennung des Ordnerinhalts: Anzahl, Gesamtgröße und jüngste Änderung der passenden Dateien.</summary>
    public static string Stamp(string dir, string pattern)
    {
        if (!Directory.Exists(dir)) return "fehlt";
        long n = 0, size = 0, newest = 0;
        try
        {
            foreach (var f in new DirectoryInfo(dir).EnumerateFiles(pattern, SearchOption.AllDirectories))
            { n++; size += f.Length; newest = Math.Max(newest, f.LastWriteTimeUtc.Ticks); }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return "unlesbar-" + DateTime.UtcNow.Ticks; }
        return string.Create(CultureInfo.InvariantCulture, $"{n}/{size}/{newest}");
    }

    public static T Get<T>(ConcurrentDictionary<string, Entry<T>> cache, string dir, string pattern, Func<string, T> build)
    {
        var now = DateTime.UtcNow;
        if (cache.TryGetValue(dir, out var e) && now - e.CheckedUtc < RecheckAfter) return e.Value;
        var stamp = Stamp(dir, pattern);
        if (e is not null && e.Stamp == stamp) { cache[dir] = e with { CheckedUtc = now }; return e.Value; }
        var fresh = new Entry<T>(build(dir), stamp, now);
        cache[dir] = fresh;
        return fresh.Value;
    }
}
