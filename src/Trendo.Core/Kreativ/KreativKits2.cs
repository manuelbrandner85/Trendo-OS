using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Trendo.Core.Sys;

namespace Trendo.Core.Kreativ;

/// <summary>Bücher schreiben: Manuskript in Kapiteln („# Titel“), Statistik je Kapitel und E-Book im offenen EPUB-3-Format.</summary>
public static partial class BookKit
{
    public sealed record Chapter(string Title, string Body, int Words);
    public sealed record Stats(int Words, int Pages, int ReadMinutes, int Chapters, double GoalPercent);

    [GeneratedRegex(@"[\p{L}\p{N}][\p{L}\p{N}'’\-]*")]
    private static partial Regex WordRx();

    public static int Words(string text) => WordRx().Matches(text ?? "").Count;

    /// <summary>Kapitel beginnen mit „# Titel“. Text davor wird zum Kapitel „Vorwort“.</summary>
    public static IReadOnlyList<Chapter> Chapters(string manuscript)
    {
        var list = new List<Chapter>(); string? title = null; var body = new StringBuilder();
        void Flush()
        {
            var b = body.ToString().Trim();
            if (title is not null || b.Length > 0) list.Add(new(title ?? "Vorwort", b, Words(b)));
            body.Clear();
        }
        foreach (var raw in (manuscript ?? "").Replace("\r", "").Split('\n'))
        {
            if (raw.StartsWith("# ", StringComparison.Ordinal)) { Flush(); title = raw[2..].Trim(); if (title.Length == 0) title = $"Kapitel {list.Count + 1}"; }
            else body.Append(raw).Append('\n');
        }
        Flush();
        return list;
    }

    /// <summary>Normseite mit etwa 250 Wörtern, Lesetempo etwa 200 Wörter je Minute.</summary>
    public static Stats Of(string manuscript, int goal)
    {
        var ch = Chapters(manuscript); var w = ch.Sum(c => c.Words);
        return new(w, Math.Max(w == 0 ? 0 : 1, (int)Math.Ceiling(w / 250.0)), Math.Max(w == 0 ? 0 : 1, (int)Math.Ceiling(w / 200.0)), ch.Count,
            goal > 0 ? Math.Round(Math.Min(100, 100.0 * w / goal), 1) : 0);
    }

    /// <summary>Nächste Kapitelüberschrift für „Neues Kapitel“.</summary>
    public static string NextChapter(string manuscript) => $"{(manuscript ?? "").TrimEnd()}\n\n# Kapitel {Chapters(manuscript).Count(c => c.Title != "Vorwort") + 1}\n\n";

    static string Inline(string s)
    {
        var x = KreativSafe.Xml(s);
        x = Regex.Replace(x, @"\*\*\*(.+?)\*\*\*", "<strong><em>$1</em></strong>");
        x = Regex.Replace(x, @"\*\*(.+?)\*\*", "<strong>$1</strong>");
        x = Regex.Replace(x, @"(?<!\*)\*(?!\s)(.+?)(?<!\s)\*(?!\*)", "<em>$1</em>");
        // Verschachtelte Sternchen können ungültiges XHTML ergeben: dann lieber ohne Hervorhebung
        try { _ = System.Xml.Linq.XElement.Parse("<p>" + x + "</p>"); return x; }
        catch (System.Xml.XmlException) { return KreativSafe.Xml(s); }
    }

    static string Xhtml(string title, string inner) =>
        $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<!DOCTYPE html>\n<html xmlns=\"http://www.w3.org/1999/xhtml\" xmlns:epub=\"http://www.idpf.org/2007/ops\" xml:lang=\"de\" lang=\"de\">\n<head><meta charset=\"utf-8\"/><title>{KreativSafe.Xml(title)}</title></head>\n<body>\n{inner}\n</body>\n</html>\n";

    static string Paragraphs(string body) =>
        string.Join("\n", Regex.Split(body ?? "", @"\n\s*\n").Select(p => p.Trim()).Where(p => p.Length > 0)
            .Select(p => p.StartsWith("## ", StringComparison.Ordinal) ? $"<h2>{Inline(p[3..])}</h2>" : $"<p>{string.Join("<br/>", p.Split('\n').Select(Inline))}</p>"));

    /// <summary>Feste Kennung aus Titel und Autor, damit eine neue Fassung als dasselbe Buch erkannt wird.</summary>
    public static string BookId(string title, string author)
    {
        var h = SHA256.HashData(Encoding.UTF8.GetBytes(title + "\n" + author));
        h[6] = (byte)((h[6] & 0x0F) | 0x50); h[8] = (byte)((h[8] & 0x3F) | 0x80);
        return "urn:uuid:" + new Guid(h.AsSpan(0, 16), bigEndian: true).ToString();
    }

    /// <summary>E-Book (EPUB 3): mimetype unkomprimiert zuerst, Inhaltsverzeichnis, ein XHTML je Kapitel.</summary>
    public static byte[] Epub(string title, string author, string manuscript, DateTimeOffset modified)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Gib dem Buch einen Titel.");
        var ch = Chapters(manuscript);
        if (ch.Count == 0) throw new InvalidOperationException("Das Buch hat noch keinen Text.");
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            void Put(string name, string text, CompressionLevel level = CompressionLevel.Optimal)
            {
                using var w = new StreamWriter(zip.CreateEntry(name, level).Open(), new UTF8Encoding(false));
                w.Write(text);
            }
            Put("mimetype", "application/epub+zip", CompressionLevel.NoCompression);
            Put("META-INF/container.xml", "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\"><rootfiles><rootfile full-path=\"OEBPS/content.opf\" media-type=\"application/oebps-package+xml\"/></rootfiles></container>\n");
            var t = KreativSafe.Xml(title.Trim()); var a = KreativSafe.Xml(author.Trim());
            var items = new StringBuilder(); var spine = new StringBuilder(); var nav = new StringBuilder();
            for (var i = 0; i < ch.Count; i++)
            {
                var id = $"k{i + 1:000}";
                Put($"OEBPS/{id}.xhtml", Xhtml(ch[i].Title, $"<section epub:type=\"chapter\"><h1>{KreativSafe.Xml(ch[i].Title)}</h1>\n{Paragraphs(ch[i].Body)}</section>"));
                items.Append(CultureInfo.InvariantCulture, $"<item id=\"{id}\" href=\"{id}.xhtml\" media-type=\"application/xhtml+xml\"/>");
                spine.Append(CultureInfo.InvariantCulture, $"<itemref idref=\"{id}\"/>");
                nav.Append(CultureInfo.InvariantCulture, $"<li><a href=\"{id}.xhtml\">{KreativSafe.Xml(ch[i].Title)}</a></li>");
            }
            Put("OEBPS/nav.xhtml", Xhtml("Inhalt", $"<nav epub:type=\"toc\" id=\"toc\"><h1>Inhalt</h1><ol>{nav}</ol></nav>"));
            Put("OEBPS/content.opf",
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<package xmlns=\"http://www.idpf.org/2007/opf\" version=\"3.0\" unique-identifier=\"bookid\" xml:lang=\"de\">" +
                $"<metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:identifier id=\"bookid\">{BookId(title.Trim(), author.Trim())}</dc:identifier><dc:title>{t}</dc:title><dc:language>de</dc:language>" +
                (a.Length > 0 ? $"<dc:creator>{a}</dc:creator>" : "") +
                $"<meta property=\"dcterms:modified\">{modified.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)}</meta></metadata>" +
                $"<manifest><item id=\"nav\" href=\"nav.xhtml\" media-type=\"application/xhtml+xml\" properties=\"nav\"/>{items}</manifest><spine>{spine}</spine></package>\n");
        }
        return ms.ToArray();
    }
}

/// <summary>Animation &amp; Motion: Ebenen mit Schlüsselbildern je Eigenschaft, Übergänge (Easing), Abtasten und animiertes SVG.</summary>
public static class AnimKit
{
    public sealed record Key(double T, double V, string Ease = "ein-aus");
    public sealed record Layer(string Id, string Shape, string Text, string Color, double W, double H, Dictionary<string, List<Key>> Tracks);

    public static readonly IReadOnlyList<string> Props = ["x", "y", "skalierung", "drehung", "deckkraft"];
    public static readonly IReadOnlyList<(string Id, string Label)> Eases = [("linear", "Gleichmäßig"), ("ein", "Langsam anfangen"), ("aus", "Langsam enden"), ("ein-aus", "Weich"), ("federnd", "Federnd")];
    public static readonly IReadOnlyList<string> Shapes = ["rechteck", "kreis", "text"];
    public const double StageW = 1280, StageH = 720;

    public static double Default(string prop) => prop switch { "skalierung" or "deckkraft" => 1, "x" => StageW / 2, "y" => StageH / 2, _ => 0 };

    public static double Ease(string ease, double p)
    {
        p = Math.Clamp(p, 0, 1);
        return ease switch
        {
            "linear" => p,
            "ein" => p * p,
            "aus" => 1 - (1 - p) * (1 - p),
            "federnd" => Bounce(p),
            _ => p < 0.5 ? 4 * p * p * p : 1 - Math.Pow(-2 * p + 2, 3) / 2,
        };
    }

    static double Bounce(double p)
    {
        const double n = 7.5625, d = 2.75;
        if (p < 1 / d) return n * p * p;
        if (p < 2 / d) { p -= 1.5 / d; return n * p * p + 0.75; }
        if (p < 2.5 / d) { p -= 2.25 / d; return n * p * p + 0.9375; }
        p -= 2.625 / d; return n * p * p + 0.984375;
    }

    /// <summary>Wert zur Zeit t: vor dem ersten Schlüssel der erste, nach dem letzten der letzte, dazwischen mit dem Übergang des früheren Schlüssels.</summary>
    public static double Value(IReadOnlyList<Key>? keys, string prop, double t)
    {
        if (keys is null || keys.Count == 0) return Default(prop);
        var k = keys.OrderBy(x => x.T).ToList();
        if (t <= k[0].T) return k[0].V;
        if (t >= k[^1].T) return k[^1].V;
        for (var i = 0; i < k.Count - 1; i++)
            if (t <= k[i + 1].T)
            {
                var span = k[i + 1].T - k[i].T;
                var p = span <= 0 ? 1 : (t - k[i].T) / span;
                return k[i].V + (k[i + 1].V - k[i].V) * Ease(k[i].Ease, p);
            }
        return k[^1].V;
    }

    public static double ValueOf(Layer l, string prop, double t) => Value(l.Tracks.GetValueOrDefault(prop), prop, t);

    /// <summary>Setzt oder ersetzt den Schlüssel einer Eigenschaft zur Zeit t (gleiche Zeit auf 1/100 s).</summary>
    public static void SetKey(Layer l, string prop, double t, double v, string ease = "ein-aus")
    {
        if (!Props.Contains(prop)) throw new ArgumentException("Unbekannte Eigenschaft: " + prop);
        if (!l.Tracks.TryGetValue(prop, out var list)) l.Tracks[prop] = list = [];
        list.RemoveAll(k => Math.Abs(k.T - t) < 0.005);
        list.Add(new(Math.Round(Math.Max(0, t), 2), v, Eases.Any(e => e.Id == ease) ? ease : "ein-aus"));
        list.Sort((a, b) => a.T.CompareTo(b.T));
    }

    /// <summary>Länge der Animation: letzter Schlüssel, mindestens 1 Sekunde.</summary>
    public static double Duration(IEnumerable<Layer> layers) =>
        Math.Max(1, layers.SelectMany(l => l.Tracks.Values).SelectMany(k => k).Select(k => k.T).DefaultIfEmpty(0).Max());

    static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    static string ShapeSvg(Layer l) => l.Shape switch
    {
        "kreis" => $"<ellipse cx=\"0\" cy=\"0\" rx=\"{F(l.W / 2)}\" ry=\"{F(l.H / 2)}\" fill=\"{l.Color}\"/>",
        "text" => $"<text x=\"0\" y=\"0\" font-size=\"{F(l.H)}\" text-anchor=\"middle\" dominant-baseline=\"central\" font-family=\"Segoe UI\" font-weight=\"700\" fill=\"{l.Color}\">{KreativSafe.Xml(l.Text)}</text>",
        _ => $"<rect x=\"{F(-l.W / 2)}\" y=\"{F(-l.H / 2)}\" width=\"{F(l.W)}\" height=\"{F(l.H)}\" rx=\"12\" fill=\"{l.Color}\"/>",
    };

    /// <summary>Animiertes SVG (SMIL), abgetastet mit <paramref name="fps"/> Bildern je Sekunde, läuft in Browsern in Schleife.</summary>
    public static string Svg(IReadOnlyList<Layer> layers, string background, int fps = 30)
    {
        var dur = Duration(layers); var n = Math.Clamp((int)Math.Ceiling(dur * fps), 2, 3000);
        var times = Enumerable.Range(0, n + 1).Select(i => dur * i / n).ToList();
        var keyTimes = string.Join(";", times.Select(t => (t / dur).ToString("0.######", CultureInfo.InvariantCulture)));
        string Values(Func<double, string> f) => string.Join(";", times.Select(f));
        var bg = LogoKit.IsHex(background) ? background : "#101827";
        var sb = new StringBuilder($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F(StageW)}\" height=\"{F(StageH)}\" viewBox=\"0 0 {F(StageW)} {F(StageH)}\"><rect width=\"100%\" height=\"100%\" fill=\"{bg}\"/>");
        var common = $"dur=\"{F(dur)}s\" repeatCount=\"indefinite\" calcMode=\"linear\" keyTimes=\"{keyTimes}\"";
        foreach (var l in layers)
        {
            if (!LogoKit.IsHex(l.Color)) throw new ArgumentException($"Farbe der Ebene „{l.Id}“ als #RRGGBB angeben.");
            sb.Append("<g>");
            sb.Append($"<animateTransform attributeName=\"transform\" type=\"translate\" {common} values=\"{Values(t => F(ValueOf(l, "x", t)) + " " + F(ValueOf(l, "y", t)))}\"/>");
            sb.Append("<g>");
            sb.Append($"<animateTransform attributeName=\"transform\" type=\"rotate\" {common} values=\"{Values(t => F(ValueOf(l, "drehung", t)))}\"/>");
            sb.Append($"<animateTransform attributeName=\"transform\" type=\"scale\" additive=\"sum\" {common} values=\"{Values(t => F(ValueOf(l, "skalierung", t)))}\"/>");
            sb.Append($"<g><animate attributeName=\"opacity\" {common} values=\"{Values(t => F(Math.Clamp(ValueOf(l, "deckkraft", t), 0, 1)))}\"/>{ShapeSvg(l)}</g>");
            sb.Append("</g></g>");
        }
        return sb.Append("</svg>").ToString();
    }

    /// <summary>Bildfolge zu Video (H.264, für jeden Player).</summary>
    public static IReadOnlyList<string> VideoArgs(string framePattern, int fps, string output) =>
        ["-y", "-framerate", fps.ToString(CultureInfo.InvariantCulture), "-i", framePattern, "-c:v", "libx264", "-pix_fmt", "yuv420p", "-movflags", "+faststart", output];
}

/// <summary>Fotos verwalten: Plan zum Einsortieren nach Aufnahmedatum in einen Zielordner, wahlweise umbenennen, ohne zu überschreiben.</summary>
public static class PhotoOrganizer
{
    public static readonly IReadOnlyList<(string Id, string Label)> Schemes = [("jahr-monat", "Jahr / Monat"), ("jahr", "Nur Jahr"), ("tag", "Jahr / Tag")];
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public static string Folder(DateTime d, string scheme) => scheme switch
    {
        "jahr" => d.ToString("yyyy", De),
        "tag" => Path.Combine(d.ToString("yyyy", De), d.ToString("yyyy-MM-dd", De)),
        _ => Path.Combine(d.ToString("yyyy", De), d.ToString("MM", De) + " " + d.ToString("MMMM", De)),
    };

    public static string FileName(Photo p, bool rename) => rename ? p.Taken.ToString("yyyy-MM-dd HH-mm-ss", De) + Path.GetExtension(p.Path).ToLowerInvariant() : Path.GetFileName(p.Path);

    /// <summary>Plan: Ziel „Zielordner/Schema/Datei“. Gleiche Namen bekommen „ (2)“, liegt ein Foto schon richtig, bleibt es weg. Doppelte Dateien (gleicher Inhalt) können übersprungen werden.</summary>
    public static List<Move> Plan(IEnumerable<Photo> photos, string target, string scheme, bool rename, bool skipDuplicates = true)
    {
        if (!KreativSafe.LocalPath(target)) throw new ArgumentException("Wähle einen Zielordner auf diesem Rechner.");
        var list = photos.OrderBy(p => p.Taken).ThenBy(p => p.Path, StringComparer.OrdinalIgnoreCase).ToList();
        var skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (skipDuplicates)
            foreach (var g in PhotoAlbum.Duplicates(list)) foreach (var d in g.Skip(1)) skip.Add(d.Path);
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var plan = new List<Move>(); var claims = new Dictionary<string, (string Stem, bool Shared)>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in list.Where(p => !skip.Contains(p.Path)))
        {
            var dir = Path.Combine(target, Folder(p.Taken, scheme));
            var name = FileName(p, rename); var dst = Path.Combine(dir, name);
            if (string.Equals(Path.GetFullPath(dst), Path.GetFullPath(p.Path), StringComparison.OrdinalIgnoreCase)) continue;
            // schon einsortiert (gleicher Inhalt unter dem Namen oder einem „(n)“-Namen)? Dann nicht noch einmal
            var already = false; var shared = PhotoXmp.Usable(Shared(p.Path));
            for (var i = 2; used.Contains(dst) || File.Exists(dst) || SidecarProblem(p.Path, dst) || Claimed(p.Path, dst, shared); i++)
            {
                if (!used.Contains(dst) && File.Exists(dst) && SameContent(dst, p.Path)) { already = true; break; }
                dst = Path.Combine(dir, Path.GetFileNameWithoutExtension(name) + $" ({i})" + Path.GetExtension(name));
            }
            if (already) continue;
            used.Add(dst); claims[Shared(dst)] = (Shared(p.Path), shared || claims.TryGetValue(Shared(dst), out var c) && c.Shared); plan.Add(new(p.Path, dst));
        }
        return plan;

        // zwei verschiedene Fotos gleichen Namensstamms dürfen sich am Ziel keine „foto.xmp“ teilen
        bool Claimed(string from, string to, bool mine) => claims.TryGetValue(Shared(to), out var c) && !c.Stem.Equals(Shared(from), StringComparison.OrdinalIgnoreCase) && (c.Shared || mine);
    }

    // ---------- Seitendateien (T-0828e) ----------

    /// <summary>„foto.xmp“ – die Schreibweise von Lightroom und Bridge; RAW und JPG einer Aufnahme teilen sie sich.</summary>
    static string Shared(string photo) => Path.ChangeExtension(photo, ".xmp");

    /// <summary>Liegt am Ziel schon eine Seitendatei, die nicht zu diesem Foto gehört, oder bekäme ein dort liegendes Foto die Angaben dieses Fotos?</summary>
    static bool SidecarProblem(string from, string to)
    {
        if (File.Exists(PhotoXmp.SidecarPath(to))) return true;
        string sf = Shared(from), st = Shared(to);
        if (File.Exists(st)) return !PhotoXmp.Usable(sf) || !SameContent(sf, st);
        return PhotoXmp.Usable(sf) && NeededBy(st, to).Any();
    }

    /// <summary>Andere Dateien gleichen Namensstamms im selben Ordner, die eine gemeinsame „foto.xmp“ noch brauchen.</summary>
    internal static IEnumerable<string> NeededBy(string shared, string except)
    {
        var dir = Path.GetDirectoryName(shared)!; var stem = Path.GetFileNameWithoutExtension(shared);
        return !Directory.Exists(dir) ? [] : Directory.EnumerateFiles(dir, stem + ".*").Where(f => Path.GetFileNameWithoutExtension(f).Equals(stem, StringComparison.OrdinalIgnoreCase)
            && !Path.GetExtension(f).Equals(".xmp", StringComparison.OrdinalIgnoreCase) && !f.Equals(except, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Seitendateien eines schon umgezogenen Fotos nachziehen. „foto.xmp“ bleibt liegen und wird nur kopiert, solange ein anderes Foto sie braucht.
    /// Vorher muss geklärt sein, dass am Ziel nichts Fremdes liegt; überschrieben wird nie. <paramref name="done"/>: was mitging und ob es am Ziel neu ist.</summary>
    static void Follow(string from, string to, bool copy, Action<LogItem, bool> done)
    {
        string own = PhotoXmp.SidecarPath(from), sf = Shared(from);
        if (PhotoXmp.Usable(own)) One(own, PhotoXmp.SidecarPath(to), copy);
        if (PhotoXmp.Usable(sf)) One(sf, Shared(to), copy || NeededBy(sf, from).Any());

        void One(string a, string b, bool keep)
        {
            var sha = J.Sha(a); var there = File.Exists(b);
            if (there) { if (!keep && SameContent(a, b)) File.Delete(a); } // das zweite Foto des Paars: die Datei ist schon da
            else if (keep) File.Copy(a, b, overwrite: false);
            else File.Move(a, b, overwrite: false);
            done(new(a, b, sha), !there);
        }
    }

    static bool SameContent(string a, string b)
    {
        if (Verknuepfung.Ist(a) || Verknuepfung.Ist(b)) return false;
        try { return new FileInfo(a).Length == new FileInfo(b).Length && J.Sha(a) == J.Sha(b); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    public sealed record LogItem(string From, string To, string Sha);
    public sealed record RunLog(DateTime When, string Kind, List<LogItem> Items)
    {
        /// <summary>T-0828b: Seitendateien (Sterne, Farbmarke, Schlagwörter), die mit ihrem Foto mitgegangen sind. Fehlt in älteren Protokollen.</summary>
        public List<LogItem>? Sidecars { get; init; }
        /// <summary>T-0828e: Am Ziel lag beim Lauf keine fremde Seitendatei – was dort jetzt liegt, gehört zum Foto. Fehlt in älteren Protokollen.</summary>
        public bool Clean { get; init; }
    }

    /// <summary>Kopiert oder verschiebt Datei für Datei direkt zum Ziel (ohne Zwischennamen), überschreibt nie. Läge am Ziel eine fremde Seitendatei, bleibt das Foto, wo es ist.
    /// Das Protokoll für „Rückgängig“ entsteht auch, wenn der Lauf mittendrin abbricht (z. B. Platte voll); eine halbe Kopie wird gelöscht.</summary>
    public static string Run(Principal by, AuditLog audit, List<Move> plan, string undoDir, bool copy)
    {
        foreach (var m in plan) ChildWrite.DemandMove(by, m.From, m.To, audit, fromReadOnly: copy); // T-0764 (13. Prüfrunde): Zielordner frei getippt – Kinder nur in der Freigabe
        var done = new List<LogItem>(); var sidecars = new List<LogItem>(); var placed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        Directory.CreateDirectory(undoDir);
        var log = Path.Combine(undoDir, $"fotos-{(copy ? "kopiert" : "verschoben")}-{DateTime.Now:yyyyMMdd-HHmmss-fff}.json");
        try
        {
            foreach (var m in plan)
            {
                if (File.Exists(m.To) || !File.Exists(m.From) || Verknuepfung.Ist(m.From)) continue;
                var pair = placed.GetValueOrDefault(Shared(m.To))?.Equals(Shared(m.From), StringComparison.OrdinalIgnoreCase) == true && !File.Exists(PhotoXmp.SidecarPath(m.To));
                if (!pair && SidecarProblem(m.From, m.To)) continue; // seit dem Probelauf aufgetaucht
                Directory.CreateDirectory(Path.GetDirectoryName(m.To)!);
                var sha = J.Sha(m.From);
                if (copy)
                {
                    try { File.Copy(m.From, m.To, overwrite: false); }
                    catch (IOException) { if (File.Exists(m.To) && new FileInfo(m.To).Length != new FileInfo(m.From).Length) File.Delete(m.To); throw; }
                }
                else File.Move(m.From, m.To, overwrite: false);
                done.Add(new(m.From, m.To, sha)); placed[Shared(m.To)] = Shared(m.From);
                var mine = new List<(LogItem Item, bool New)>();
                try { Follow(m.From, m.To, copy, (i, fresh) => mine.Add((i, fresh))); } // sonst verlöre das Foto Sterne und Schlagwörter
                catch (Exception e) when (!copy && e is IOException or UnauthorizedAccessException)
                {
                    // Seitendatei gesperrt: Foto und Angaben bleiben zusammen am alten Platz
                    foreach (var (i, fresh) in mine) if (!File.Exists(i.From)) File.Move(i.To, i.From); else if (fresh) File.Delete(i.To);
                    if (!File.Exists(m.From)) { File.Move(m.To, m.From); done.RemoveAt(done.Count - 1); }
                    throw;
                }
                foreach (var (i, _) in mine) if (!sidecars.Any(x => x.To.Equals(i.To, StringComparison.OrdinalIgnoreCase))) sidecars.Add(i);
            }
        }
        finally { File.WriteAllText(log, JsonSerializer.Serialize(new RunLog(DateTime.Now, copy ? "kopieren" : "verschieben", done) { Sidecars = sidecars, Clean = true })); }
        return log;
    }

    /// <summary>Macht einen Lauf rückgängig: Kopien werden nur gelöscht, wenn sie samt Seitendatei unverändert sind; verschobene Fotos kommen mit ihren Angaben zurück
    /// (auch mit erst danach vergebenen Sternen), wenn am alten Platz nichts im Weg liegt. Was nicht geht, bleibt unangetastet und wird gezählt.
    /// T-0830: Ist eine Datei gerade gesperrt, laufen die übrigen weiter; das Protokoll behält die gesperrten, damit ein zweiter Versuch sie noch erreicht.</summary>
    public static (int Done, int Skipped) Undo(Principal by, AuditLog audit, string log)
    {
        var l = JsonSerializer.Deserialize<RunLog>(File.ReadAllText(log)) ?? throw new InvalidDataException("Protokoll unlesbar.");
        foreach (var m in l.Items) ChildWrite.DemandMove(by, m.To, m.From, audit, fromReadOnly: false); // T-0764 (13. Prüfrunde)
        var known = (l.Sidecars ?? []).DistinctBy(x => x.To, StringComparer.OrdinalIgnoreCase).ToDictionary(x => x.To, x => x.Sha, StringComparer.OrdinalIgnoreCase);
        // Seitendatei am Ziel: gehört sie zum Foto? Bei älteren Protokollen nur, was mitging oder in „Fotos verwalten“ entstand
        bool Ours(string f) => PhotoXmp.Usable(f) && (l.Clean || known.ContainsKey(f) || PhotoXmp.IsOwnFile(f));
        bool Untouched(string f) => known.TryGetValue(f, out var sha) && J.Sha(f) == sha;
        int ok = 0, skip = 0; var rest = new List<LogItem>();
        foreach (var m in l.Items)
        {
            bool r; try { r = Eins(m); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { r = false; rest.Add(m); }
            if (r) ok++; else skip++;
        }
        if (rest.Count == 0) File.Delete(log); else File.WriteAllText(log, JsonSerializer.Serialize(l with { Items = rest }));
        return (ok, skip);

        bool Eins(LogItem m)
        {
            string own = PhotoXmp.SidecarPath(m.To), st = Shared(m.To), ownBack = PhotoXmp.SidecarPath(m.From), sharedBack = Shared(m.From);
            if (!File.Exists(m.To) || Verknuepfung.Ist(m.To) || J.Sha(m.To) != m.Sha) return false;
            if (l.Kind == "kopieren")
            {
                if (Ours(own) && !Untouched(own) || Ours(st) && !Untouched(st)) return false; // die Kopie wurde inzwischen bewertet
                var weg = new List<string> { m.To }; if (Ours(own)) weg.Add(own); if (Ours(st) && !NeededBy(st, m.To).Any()) weg.Add(st);
                Entfernen(weg); return true;
            }
            // Geht eine Seitendatei nicht zurück, bleibt auch das Foto: lieber am neuen Platz mit Sternen als am alten ohne
            if (File.Exists(m.From) || Ours(own) && File.Exists(ownBack) && !SameContent(own, ownBack) || Ours(st) && File.Exists(sharedBack) && !SameContent(st, sharedBack) && !Untouched(st)) return false;
            Directory.CreateDirectory(Path.GetDirectoryName(m.From)!);
            bool photoBack = false, ownMoved = false;
            try
            {
                File.Move(m.To, m.From); photoBack = true;
                if (Ours(own)) { if (File.Exists(ownBack)) File.Delete(own); else { File.Move(own, ownBack); ownMoved = true; } }
                if (Ours(st))
                {
                    var needed = NeededBy(st, m.To).Any();
                    if (File.Exists(sharedBack)) { if (!needed) File.Delete(st); } else if (needed) File.Copy(st, sharedBack); else File.Move(st, sharedBack);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (ownMoved) File.Move(ownBack, own); // gesperrt: Foto und Angaben bleiben zusammen am neuen Platz
                if (photoBack) File.Move(m.From, m.To);
                throw;
            }
            return true;
        }
    }

    /// <summary>T-0830: Foto und Seitendateien zusammen löschen oder gar nicht. Erst bekommen alle einen Zwischennamen (daran scheitert eine gesperrte Datei), dann werden sie gelöscht; so bleibt keine .xmp ohne Foto zurück.</summary>
    static void Entfernen(IReadOnlyList<string> dateien)
    {
        var weg = new List<(string Alt, string Neu)>();
        try
        {
            foreach (var f in dateien) { var neu = f + ".trendo-" + Guid.NewGuid().ToString("N")[..8]; File.Move(f, neu); weg.Add((f, neu)); }
            foreach (var (_, neu) in weg) { File.SetAttributes(neu, FileAttributes.Normal); File.Delete(neu); } // schreibgeschützte Fotos werden schreibgeschützt kopiert
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            foreach (var (alt, neu) in weg) if (File.Exists(neu) && !File.Exists(alt)) File.Move(neu, alt);
            throw;
        }
    }

    /// <summary>Überblick: Fotos je Jahr, ohne Aufnahmedatum, doppelte.</summary>
    public static (IReadOnlyList<(int Year, int Count)> Years, int NoExif, int Duplicates) Summary(IReadOnlyList<Photo> photos) =>
        (photos.GroupBy(p => p.Taken.Year).OrderByDescending(g => g.Key).Select(g => (g.Key, g.Count())).ToList(),
         photos.Count(p => !p.FromExif), PhotoAlbum.Duplicates(photos).Sum(g => g.Count - 1));
}

/// <summary>Bilder mit KI: Stile, Formate, Aufruf der lokalen Bild-KI (stable-diffusion.cpp) und Herkunftsnachweis je Bild.</summary>
public static partial class ImageAiKit
{
    public sealed record Style(string Id, string Label, string Prompt);
    public static readonly IReadOnlyList<Style> Styles =
    [
        new("foto", "Foto", "photorealistic photograph, natural light, realistic materials, high detail"),
        new("illustration", "Illustration", "clean digital illustration, soft shading, vibrant but balanced colors"),
        new("aquarell", "Aquarell", "watercolor painting on textured paper, soft edges, gentle colors"),
        new("3d", "3D-Render", "3d render, studio lighting, soft shadows, clean materials"),
        new("pixel", "Pixel-Art", "pixel art, 16-bit, crisp pixels, limited palette"),
        new("skizze", "Bleistiftskizze", "pencil sketch, graphite on paper, hatching"),
        new("ohne", "Ohne Stil", ""),
    ];
    public static readonly IReadOnlyList<(string Id, string Label, int W, int H)> Formats = [("quadrat", "Quadrat 1:1", 1, 1), ("quer", "Quer 16:9", 16, 9), ("hoch", "Hoch 9:16", 9, 16), ("foto", "Foto 4:3", 4, 3)];
    public const string Negative = "text, letters, watermark, logo, signature, blurry, deformed, extra fingers, bad anatomy, lowres";

    /// <summary>Größe in Vielfachen von 64; Fläche wie Grundgröße² (aus den Modelldaten <see cref="KiImageGen.Size"/>: FLUX.2 klein und SDXL 1024, SD 512).</summary>
    public static (int W, int H) Size(string format, int baseSize)
    {
        var f = Formats.FirstOrDefault(x => x.Id == format); if (f.Id is null) f = Formats[0];
        var area = (double)baseSize * baseSize; var w = Math.Sqrt(area * f.W / f.H); var h = area / w;
        static int R(double v) => Math.Max(256, (int)Math.Round(v / 64) * 64);
        return (R(w), R(h));
    }

    // Wortstämme ohne Ende-Grenze, damit auch gebeugte Formen und Zusammensetzungen greifen („nackter“, „Nacktfoto“, „nudity“)
    [GeneratedRegex(@"\b(nackt|nude|nudit|naked|porn|sex|erotik|erotisch|nsfw|topless|unbekleid|oben ohne|dessous|lingerie|hentai)", RegexOptions.IgnoreCase)]
    private static partial Regex BlockRx();

    /// <summary>Grund, warum die Beschreibung nicht gemalt wird, sonst null.</summary>
    public static string? Blocked(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt)) return "Beschreibe, was auf dem Bild sein soll.";
        if (TooLong(prompt, "Die Beschreibung") is { } lang) return lang;
        return BlockRx().IsMatch(prompt) ? "Solche Bilder malt Trendo nicht." : null;
    }

    /// <summary>Nur die Inhaltssperre, ohne Längengrenze (für Liedtexte und andere lange Felder).</summary>
    public static bool Offensive(string? text) => BlockRx().IsMatch(text ?? "");

    public static string FullPrompt(string prompt, string style) =>
        Styles.FirstOrDefault(s => s.Id == style) is { Prompt.Length: > 0 } s ? $"{prompt.Trim()}, {s.Prompt}" : prompt.Trim();

    /// <summary>Startwert je Variante: gleich bleibende Abstände, damit eine Variante wiederholbar ist.</summary>
    public static int Seed(int baseSeed, int variant) => unchecked((baseSeed & 0x7FFFFFFF) + variant * 7919) & 0x7FFFFFFF;

    public static IReadOnlyList<string> Args(string modelFile, string prompt, string style, string negative, string output, int w, int h, int seed, bool xl) =>
        ["-m", modelFile, "-p", FullPrompt(prompt, style), "-n", string.IsNullOrWhiteSpace(negative) ? Negative : negative, "-o", output,
         "--steps", xl ? "4" : "1", "--cfg-scale", "1.0", "-W", w.ToString(CultureInfo.InvariantCulture), "-H", h.ToString(CultureInfo.InvariantCulture),
         "--seed", seed.ToString(CultureInfo.InvariantCulture), "--vae-tiling"];

    /// <summary>T-0790: Argumente aus den Modelldaten (<see cref="KiLibrary.ImageArgs"/>): Stil an die Beschreibung, Ausschlussliste und VAE-Kacheln nur
    /// bei Modellen mit einer Datei (SD/SDXL Turbo) – FLUX.2 klein läuft genau nach seiner Doku.</summary>
    public static IReadOnlyList<string> Args(KiLibraryModel m, Func<KiFile, string> file, string prompt, string style, string negative, string output, int w, int h, int seed) =>
        KiLibrary.ImageArgs(m, file, FullPrompt(prompt, style), output, w, h, seed,
            m.Image?.Layout == KiImageLayout.SingleFile ? (string.IsNullOrWhiteSpace(negative) ? Negative : negative) : null, vaeTiling: true);

    /// <summary>T-0790: Zeigt eine Zeile der sd-cli-Ausgabe, dass ohne Grafikkarte gerechnet wird? stable-diffusion.cpp meldet beim Start je Baustein,
    /// auf welchem Gerät er läuft – „flash attention auto: CPU -> …“ bzw. „conv2d direct auto: CPU -> …“ (mit Grafikkarte steht dort „Vulkan0 -> …“).
    /// Gesehen im Rohlog vom 28.11.2026 (Fassung master-1015-e41fbcf), dazu die ggml-Meldung, dass Vulkan kein Gerät fand.</summary>
    public static bool RunsOnCpu(string? line) =>
        line is not null && (Regex.IsMatch(line, @"\bauto: CPU ->") || line.Contains("ggml_vulkan: No devices found", StringComparison.OrdinalIgnoreCase)
            || line.Contains("ggml_vulkan: Found 0 Vulkan devices", StringComparison.OrdinalIgnoreCase));

    /// <summary>T-0790: Grobe Dauer je Bild ohne Grafikkarte, in Minuten. Gemessen 28.11.2026 mit FLUX.2 klein 1024 × 1024 auf einem
    /// AMD Ryzen 7 5700X: 193 s je Schritt – bei 4 Schritten plus Laden und Dekodieren rund 15 Minuten. Andere Modelle: nach Fläche und Schritten hochgerechnet.</summary>
    public static int CpuMinutes(KiLibraryModel m, int w, int h)
    {
        var steps = m.Image?.Steps ?? 4;
        var perStep = 193.0 * (w * (double)h) / (1024.0 * 1024) * (m.Image?.Layout == KiImageLayout.Flux2 ? 1 : 0.4);
        return Math.Max(1, (int)Math.Ceiling((steps * perStep + 120) / 60));
    }

    /// <summary>T-0790: Deutliche Meldung, wenn sd-cli keine Grafikkarte findet.</summary>
    public static string CpuNotice(KiLibraryModel m, int w, int h, int count) =>
        $"⚠ Keine passende Grafikkarte gefunden – die Bild-KI rechnet jetzt auf dem Prozessor. Ein Bild dauert so etwa {CpuMinutes(m, w, h)} Minuten" +
        (count > 1 ? $" (für {count} Bilder rund {CpuMinutes(m, w, h) * count} Minuten)" : "") + ". Du kannst es weiterlaufen lassen oder abbrechen.";

    /// <summary>T-0790: Modell und Lizenz aus dem Herkunftsnachweis neben einem Bild (Datei.png.json) – null, wenn keiner da oder unlesbar.</summary>
    public static (string? Model, string? License) ProvenanceOf(string png)
    {
        try
        {
            var f = png + ".json";
            if (!File.Exists(f) || new FileInfo(f).Length > 256 * 1024) return (null, null);
            using var j = JsonDocument.Parse(File.ReadAllText(f));
            string? S(string k) => j.RootElement.ValueKind == JsonValueKind.Object && j.RootElement.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            return (S("Model"), S("License"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return (null, null); }
    }

    /// <summary>T-0738: Fehlerausgabe von sd-cli in einen Was-tun-Satz übersetzen (null = unbekannt). Grundlage sind die Meldungen von
    /// stable-diffusion.cpp/ggml (Vulkan) bei vollem Grafikspeicher, fehlender/kaputter Modelldatei und Zeitüberschreitung.</summary>
    public static string? ErrorHint(string? output)
    {
        var o = output ?? "";
        bool Has(string s) => o.Contains(s, StringComparison.OrdinalIgnoreCase);
        if (Has("OutOfDeviceMemory") || Has("out of memory") || Has("failed to allocate") || Has("OutOfHostMemory"))
            return "Der Grafikspeicher reicht gerade nicht. Was tun: andere KI-Programme schließen (z. B. die Musik-KI) und noch einmal „Bilder malen“.";
        if (Has("Zeitüberschreitung") || Has("timed out"))
            return "Das Malen hat zu lange gedauert. Was tun: kleineres Format oder weniger Varianten wählen.";
        if (Has("load_from_file") || Has("failed to load") || Has("invalid safetensor") || Has("unknown model"))
            return "Das Bildmodell ließ sich nicht laden. Was tun: in der KI-Bibliothek unter „Bilder erzeugen“ das Modell entfernen und neu einrichten.";
        return null;
    }

    /// <param name="License">T-0790: Lizenz des tatsächlich genutzten Modells (z. B. „Apache-2.0“ bei FLUX.2 klein).</param>
    /// <param name="BasedOn">T-0829f: Dateiname des Bildes, an dem weitergearbeitet wurde.</param>
    public sealed record Provenance(string Generator, string Model, string Prompt, string Style, string Negative, int Seed, int Width, int Height, DateTime CreatedUtc, string Sha256, bool AiGenerated = true, string? License = null, string? BasedOn = null);

    /// <summary>Herkunftsnachweis neben dem Bild (Datei.png.json): KI-erzeugt, Modell, Beschreibung, Startwert, Prüfsumme.</summary>
    public static string WriteProvenance(string png, Provenance p)
    {
        var f = png + ".json";
        File.WriteAllText(f, JsonSerializer.Serialize(p with { Sha256 = J.Sha(png) }, new JsonSerializerOptions { WriteIndented = true }));
        return f;
    }
}
