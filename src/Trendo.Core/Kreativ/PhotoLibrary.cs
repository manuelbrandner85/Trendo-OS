using System.Collections.Concurrent;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Trendo.Core.Sys;

namespace Trendo.Core.Kreativ;

/// <summary>T-0828b (FO-11): Bild-Fingerabdruck. Zwei Differenz-Hashes (waagerecht und senkrecht, je 64 Bit) aus dem stark verkleinerten Graubild, die mittlere Farbe und das Seitenverhältnis.
/// Verkleinern, Neukomprimieren und leichte Helligkeitsänderungen ändern nur wenige Bits; andere Motive liegen weit auseinander.</summary>
public readonly record struct PhotoPrint(ulong H, ulong V, byte R, byte G, byte B, byte Wide = 128)
{
    public const int Bits = 128;
    /// <summary>Voreinstellung und Grenzen der Ähnlichkeit (abweichende Bits von 128).</summary>
    public const int Default = 12, Strict = 4, Loose = 28;

    /// <summary>Fingerabdruck aus RGBA-Bytes (aufgerichtet, beliebige Größe ab 1 × 1).</summary>
    public static PhotoPrint From(byte[] rgba, int w, int h)
    {
        if (w <= 0 || h <= 0 || rgba.Length < (long)w * h * 4) throw new ArgumentException("Die Bilddaten passen nicht zur Größe.");
        const int n = 9; Span<double> g = stackalloc double[n * n]; double sr = 0, sg = 0, sb = 0;
        for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                // Flächenmittel je Feld; bei winzigen Bildern mindestens ein Bildpunkt
                int x0 = x * w / n, x1 = Math.Max(x0 + 1, (x + 1) * w / n), y0 = y * h / n, y1 = Math.Max(y0 + 1, (y + 1) * h / n);
                double r = 0, gr = 0, b = 0; var c = 0;
                for (var yy = y0; yy < y1 && yy < h; yy++) for (var xx = x0; xx < x1 && xx < w; xx++) { var p = (yy * w + xx) * 4; r += rgba[p]; gr += rgba[p + 1]; b += rgba[p + 2]; c++; }
                if (c > 0) { r /= c; gr /= c; b /= c; }
                g[y * n + x] = 0.299 * r + 0.587 * gr + 0.114 * b; sr += r; sg += gr; sb += b;
            }
        ulong hh = 0, vv = 0;
        for (var y = 0; y < 8; y++)
            for (var x = 0; x < 8; x++)
            {
                var bit = 1UL << (y * 8 + x);
                if (g[y * n + x] > g[y * n + x + 1] + 1) hh |= bit; // +1: Rauschen in einfarbigen Flächen zählt nicht
                if (g[y * n + x] > g[(y + 1) * n + x] + 1) vv |= bit;
            }
        static byte C(double s) => (byte)Math.Clamp(Math.Round(s / (n * n)), 0, 255);
        return new(hh, vv, C(sr), C(sg), C(sb), (byte)Math.Round(255.0 * w / (w + h)));
    }

    public int Distance(PhotoPrint o) => BitOperations.PopCount(H ^ o.H) + BitOperations.PopCount(V ^ o.V);
    int ColorGap(PhotoPrint o) => Math.Max(Math.Abs(R - o.R), Math.Max(Math.Abs(G - o.G), Math.Abs(B - o.B)));
    /// <summary>Fast ohne Zeichnung (einfarbig): der Hash sagt dann nichts, es zählt die Farbe.</summary>
    bool Plain => BitOperations.PopCount(H) + BitOperations.PopCount(V) < 4;
    public bool Similar(PhotoPrint o, int limit) => Distance(o) <= limit && ColorGap(o) <= (Plain || o.Plain ? 4 : 32) && Math.Abs(Wide - o.Wide) <= 20; // leichter Beschnitt ja, hochkant gegen quer nie
}

/// <summary>Ein Foto der Bibliothek: feste Angaben aus der Datei, dazu Sterne, Farbmarke und Schlagwörter aus der Seitendatei.</summary>
public sealed class PhotoItem
{
    public required string Path { get; init; }
    public required DateTime Taken { get; init; }
    public bool FromExif { get; init; }
    public long Bytes { get; init; }
    public long Ticks { get; init; }
    public string Camera { get; init; } = "";
    public string Lens { get; init; } = "";
    public string Exposure { get; init; } = "";
    public string FNumber { get; init; } = "";
    public int? Iso { get; init; }
    public string Focal { get; init; } = "";
    public double? Lat { get; init; }
    public double? Lon { get; init; }
    /// <summary>Liegt nur in der Cloud (z. B. OneDrive „online verfügbar“): Lesen würde die Datei herunterladen, deshalb erst beim Öffnen durch die Person.</summary>
    public bool CloudOnly { get; init; }
    public PhotoPrint? Print { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public PhotoMark Mark { get; set; } = PhotoMark.None;
    /// <summary>Warum die Seitendatei nicht gelesen werden konnte; leer = alles in Ordnung.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string MarkProblem { get; set; } = "";
    [System.Text.Json.Serialization.JsonIgnore] public string Name => System.IO.Path.GetFileName(Path);
    [System.Text.Json.Serialization.JsonIgnore] public string Folder => System.IO.Path.GetDirectoryName(Path) ?? "";
    [System.Text.Json.Serialization.JsonIgnore] public bool HasPlace => Lat is not null && Lon is not null;
}

/// <summary>Filter der Fotobibliothek; jede gesetzte Angabe schränkt weiter ein.</summary>
public sealed record PhotoFilter
{
    public string Text { get; init; } = "";
    /// <summary>0 = alle, 1–5 = ab so vielen Sternen, −1 = nur abgelehnte, −2 = nur ohne Sterne.</summary>
    public int Stars { get; init; }
    /// <summary>Kennung einer Farbmarke, „ohne“ oder leer.</summary>
    public string Label { get; init; } = "";
    public string Keyword { get; init; } = "";
    public string Camera { get; init; } = "";
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public bool OnlyPlace { get; init; }
    public (double Lat, double Lon, double Km)? Near { get; init; }
    public bool IsEmpty => this == new PhotoFilter();

    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public IEnumerable<PhotoItem> Apply(IEnumerable<PhotoItem> items)
    {
        var words = Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return items.Where(p => Match(p, words));
    }

    bool Match(PhotoItem p, string[] words)
    {
        if (Stars > 0 && p.Mark.Rating < Stars || Stars == -1 && p.Mark.Rating != -1 || Stars == -2 && p.Mark.Rating != 0) return false;
        if (Label.Length > 0 && (Label == "ohne" ? p.Mark.Label.Length > 0 : p.Mark.Label != Label)) return false;
        if (Keyword.Length > 0 && !p.Mark.Keywords.Contains(Keyword, StringComparer.CurrentCultureIgnoreCase)) return false;
        if (Camera.Length > 0 && !p.Camera.Equals(Camera, StringComparison.OrdinalIgnoreCase)) return false;
        if (From is { } f && p.Taken < f.Date || To is { } t && p.Taken >= t.Date.AddDays(1)) return false;
        if (OnlyPlace && !p.HasPlace) return false;
        if (Near is { } n && (!p.HasPlace || Geo.Haversine(new GeoPoint(n.Lat, n.Lon), new GeoPoint(p.Lat!.Value, p.Lon!.Value)) > n.Km)) return false;
        if (words.Length == 0) return true;
        var dir = System.IO.Path.GetFileName(p.Folder); var date = p.Taken.ToString("d. MMMM yyyy dd.MM.yyyy", De);
        return words.All(w => Has(p.Name, w) || Has(dir, w) || Has(p.Camera, w) || Has(p.Lens, w) || Has(date, w) || p.Mark.Keywords.Any(k => Has(k, w)));

        static bool Has(string s, string w) => s.Contains(w, StringComparison.CurrentCultureIgnoreCase);
    }
}

/// <summary>T-0828b: Fotobibliothek – Ordner einlesen (Aufnahmedaten, Ort, Seitendateien), Zeitachse, Sortierung, ähnliche Fotos und Orte für die Karte.
/// Liest nur; ein Verzeichnis der Angaben (<c>fotos/bibliothek.json</c> im Datenordner) macht das nächste Öffnen schnell.</summary>
public sealed class PhotoLibrary(string dataRoot)
{
    public const int Max = 50_000;
    const int IndexVersion = 1, HeadBytes = 256 * 1024;
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    string IndexFile => System.IO.Path.Combine(dataRoot, "fotos", "bibliothek.json");
    sealed record Index(int Version, List<PhotoItem> Items);

    /// <summary>Fotos der Ordner (mit Unterordnern, ohne versteckte), neueste zuerst. <paramref name="progress"/> meldet die Zahl der gelesenen Fotos,
    /// <paramref name="report"/> sammelt, was fehlt und warum.</summary>
    public List<PhotoItem> Scan(IEnumerable<string> folders, IProgress<int>? progress = null, CancellationToken ct = default, int max = Max, PhotoReport? report = null)
    {
        var known = LoadIndex(); report ??= new();
        var files = new List<FileInfo>(); var sidecars = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in PhotoFolders.Files(folders.Where(KreativSafe.LocalDir), 16, report, ct))
        {
            var ext = f.Extension.ToLowerInvariant();
            if (ext == ".xmp") sidecars.Add(f.FullName);
            else if (files.Count < max && MediaLibrary.Pictures.Contains(ext)) files.Add(f);
        }
        foreach (var l in report.Links) if (PhotoFolders.Sidecar(l.Path)) sidecars.Add(l.Path); // am Foto steht dann, dass sie eine Verknüpfung ist und nicht benutzt wird
        var items = new ConcurrentBag<PhotoItem>(); var done = 0;
        Parallel.ForEach(files, new ParallelOptions { CancellationToken = ct, MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount, 2, 8) }, f =>
        {
            PhotoItem it;
            try
            {
                var ticks = f.LastWriteTimeUtc.Ticks;
                it = known.TryGetValue(f.FullName, out var k) && k.Bytes == f.Length && k.Ticks == ticks && k.CloudOnly == Cloud(f) ? k : ReadItem(f, ticks);
            }
            catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException && Directory.Exists(System.IO.Path.GetPathRoot(f.FullName))) { return; } // zwischen Auflisten und Lesen gelöscht
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { report.AddPhoto(f.FullName, PhotoReport.Reason(e)); return; }
            if (sidecars.Contains(PhotoXmp.SidecarPath(it.Path)) || sidecars.Contains(System.IO.Path.ChangeExtension(it.Path, ".xmp"))) ReloadMark(it);
            items.Add(it);
            if (Interlocked.Increment(ref done) is var n && n % 100 == 0) progress?.Report(n);
        });
        var list = items.OrderByDescending(p => p.Taken).ThenBy(p => p.Path, StringComparer.OrdinalIgnoreCase).ToList();
        if (list.Any(p => !known.TryGetValue(p.Path, out var k) || !ReferenceEquals(k, p))) SaveIndex(list, known);
        return list;
    }

    /// <summary>Sterne, Farbmarke und Schlagwörter neu aus der Seitendatei lesen; eine unlesbare wird am Foto vermerkt.</summary>
    public static void ReloadMark(PhotoItem p)
    {
        try { p.Mark = PhotoXmp.Read(p.Path); p.MarkProblem = ""; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { p.Mark = PhotoMark.None; p.MarkProblem = e.Message; }
    }

    /// <summary>FILE_ATTRIBUTE_RECALL_ON_DATA_ACCESS bzw. „offline“: der Inhalt liegt nicht auf diesem PC.</summary>
    static bool Cloud(FileInfo f) => ((int)f.Attributes & 0x400000) != 0 || f.Attributes.HasFlag(FileAttributes.Offline);

    static PhotoItem ReadItem(FileInfo f, long ticks)
    {
        if (Cloud(f)) return new() { Path = f.FullName, Taken = f.LastWriteTime, Bytes = f.Length, Ticks = ticks, CloudOnly = true };
        byte[] head;
        using (var s = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            head = new byte[(int)Math.Min(s.Length, HeadBytes)]; // die Aufnahmedaten stehen am Anfang der Datei
            s.ReadExactly(head);
        }
        var e = VisionKit.Exif(head); var taken = e?.Taken ?? PhotoSorter.ExifDate(f.FullName);
        return new()
        {
            Path = f.FullName, Taken = taken ?? f.LastWriteTime, FromExif = taken is not null, Bytes = f.Length, Ticks = ticks,
            Camera = e?.Camera ?? "", Lens = e?.Lens ?? "", Exposure = e?.Exposure ?? "", FNumber = e?.FNumber ?? "", Iso = e?.Iso, Focal = e?.Focal ?? "", Lat = e?.Gps?.Lat, Lon = e?.Gps?.Lon,
        };
    }

    Dictionary<string, PhotoItem> LoadIndex()
    {
        try
        {
            if (File.Exists(IndexFile) && JsonSerializer.Deserialize<Index>(File.ReadAllBytes(IndexFile)) is { Version: IndexVersion, Items: { } l })
                return l.Where(p => p?.Path is not null).DistinctBy(p => p.Path, StringComparer.OrdinalIgnoreCase).ToDictionary(p => p.Path, StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { } // nur ein Zwischenspeicher: dann wird neu gelesen
        return new(StringComparer.OrdinalIgnoreCase);
    }

    void SaveIndex(List<PhotoItem> now, Dictionary<string, PhotoItem> known)
    {
        // andere Ordner bleiben im Verzeichnis, solange es die Fotos noch gibt und Platz ist
        var have = now.Select(p => p.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var keep = known.Values.Where(p => !have.Contains(p.Path)).Take(Math.Max(0, Max - now.Count)).Where(p => File.Exists(p.Path));
        try { Directory.CreateDirectory(System.IO.Path.GetDirectoryName(IndexFile)!); AtomicFile.WriteAllBytes(IndexFile, JsonSerializer.SerializeToUtf8Bytes(new Index(IndexVersion, [.. now, .. keep]))); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // ohne Verzeichnis dauert nur das nächste Öffnen länger
    }

    /// <summary>Nach dem Berechnen der Fingerabdrücke: Verzeichnis sichern, damit die nächste Suche sofort antwortet.</summary>
    public void Remember(List<PhotoItem> items) => SaveIndex(items, LoadIndex());

    // ---------- Ordnen ----------

    public static readonly IReadOnlyList<(string Id, string Label)> Sorts = [("neu", "Neueste zuerst"), ("alt", "Älteste zuerst"), ("name", "Nach Name"), ("sterne", "Beste zuerst")];

    public static List<PhotoItem> Sort(IEnumerable<PhotoItem> items, string sort) => (sort switch
    {
        "alt" => items.OrderBy(p => p.Taken),
        "name" => items.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase),
        "sterne" => items.OrderByDescending(p => p.Mark.Rating).ThenByDescending(p => p.Taken),
        _ => items.OrderByDescending(p => p.Taken),
    }).ThenBy(p => p.Path, StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>Überschriften für das Raster: Monate bei Sortierung nach Zeit, Sterne bei „Beste zuerst“, sonst eine Liste.</summary>
    public static List<(string Title, List<PhotoItem> Photos)> Sections(IReadOnlyList<PhotoItem> sorted, string sort) => sort switch
    {
        "name" => sorted.Count == 0 ? [] : [("Alle nach Name", [.. sorted])],
        "sterne" => Group(sorted, p => p.Mark.Rating, r => r switch { -1 => "Abgelehnt", 0 => "Ohne Sterne", 1 => "1 Stern", _ => $"{r} Sterne" }),
        _ => Group(sorted, p => (p.Taken.Year, p.Taken.Month), m => new DateTime(m.Year, m.Month, 1).ToString("MMMM yyyy", De)),
    };
    static List<(string, List<PhotoItem>)> Group<T>(IReadOnlyList<PhotoItem> l, Func<PhotoItem, T> key, Func<T, string> title) where T : notnull => l.GroupBy(key).Select(g => (title(g.Key), g.ToList())).ToList();

    /// <summary>Zeitachse: Jahre mit ihren Monaten und Anzahlen, neueste zuerst.</summary>
    public static List<(int Year, int Count, List<(int Month, string Name, int Count)> Months)> Timeline(IEnumerable<PhotoItem> items) =>
        items.GroupBy(p => p.Taken.Year).OrderByDescending(g => g.Key)
            .Select(g => (g.Key, g.Count(), g.GroupBy(p => p.Taken.Month).OrderByDescending(m => m.Key).Select(m => (m.Key, De.DateTimeFormat.GetMonthName(m.Key), m.Count())).ToList())).ToList();

    // ---------- Ähnliche Fotos ----------

    /// <summary>Gruppen ähnlicher Fotos. Das beste Foto steht vorn (Sterne, dann Dateigröße, dann das ältere) und ist der Vorschlag zum Behalten.
    /// Verglichen wird immer mit dem ersten Foto der Gruppe – so wandert eine Gruppe nicht über viele kleine Schritte zu einem anderen Motiv.</summary>
    public static List<List<PhotoItem>> Similar(IEnumerable<PhotoItem> items, int limit, CancellationToken ct = default)
    {
        var groups = new List<(PhotoPrint Print, List<PhotoItem> Photos)>();
        foreach (var p in items.Where(p => p.Print is not null).OrderBy(p => p.Taken).ThenBy(p => p.Path, StringComparer.OrdinalIgnoreCase))
        {
            ct.ThrowIfCancellationRequested();
            var mine = p.Print!.Value; var best = -1; var bd = int.MaxValue;
            for (var i = 0; i < groups.Count; i++) if (groups[i].Print.Similar(mine, limit) && groups[i].Print.Distance(mine) is var d && d < bd) { best = i; bd = d; }
            if (best >= 0) groups[best].Photos.Add(p); else groups.Add((mine, [p]));
        }
        return groups.Where(g => g.Photos.Count > 1)
            .Select(g => g.Photos.OrderByDescending(p => p.Mark.Rating).ThenByDescending(p => p.Bytes).ThenBy(p => p.Taken).ThenBy(p => p.Path.Length).ToList())
            .OrderByDescending(g => g.Count).ThenByDescending(g => g[0].Taken).ToList();
    }

    // ---------- Orte ----------

    public sealed record Place(double Lat, double Lon, int Count, double Km);

    /// <summary>Fotos mit Ort zu höchstens <paramref name="max"/> Stellen zusammengefasst (Raster, das bei vielen Orten gröber wird).
    /// <see cref="Place.Km"/> ist der Umkreis, in dem alle Fotos der Stelle liegen.</summary>
    public static List<Place> Places(IEnumerable<PhotoItem> items, int max = 200)
    {
        var l = items.Where(p => p.HasPlace).ToList();
        for (var step = 0.001; ; step *= 4)
        {
            var groups = l.GroupBy(p => ((long)Math.Floor(p.Lat!.Value / step), (long)Math.Floor(p.Lon!.Value / step))).ToList();
            if (groups.Count > max && step < 90) continue;
            return groups.Select(g =>
            {
                double lat = g.Average(p => p.Lat!.Value), lon = g.Average(p => p.Lon!.Value); var c = new GeoPoint(lat, lon);
                return new Place(lat, lon, g.Count(), Math.Max(0.05, g.Max(p => Geo.Haversine(c, new GeoPoint(p.Lat!.Value, p.Lon!.Value))) * 1.01));
            }).OrderByDescending(p => p.Count).ToList();
        }
    }
}
