using System.Globalization;
using System.Security.Cryptography;
using System.Xml;
using System.Xml.Linq;

namespace Trendo.Core.Kreativ;

/// <summary>T-0828b (FO-10): was die Person zu einem Foto festhält. <paramref name="Rating"/> 0–5 Sterne, −1 = abgelehnt (wie in XMP üblich);
/// <paramref name="Label"/> eine Kennung aus <see cref="PhotoXmp.Labels"/> oder der unveränderte Text eines anderen Programms; leer = keine.</summary>
public sealed record PhotoMark(int Rating, string Label, IReadOnlyList<string> Keywords)
{
    public static readonly PhotoMark None = new(0, "", []);
    public bool IsEmpty => Rating == 0 && Label.Length == 0 && Keywords.Count == 0;
    public bool Same(PhotoMark o) => Rating == o.Rating && Label == o.Label && Keywords.SequenceEqual(o.Keywords);
}

/// <summary>T-0828b (FO-10): Sterne, Farbmarke und Schlagwörter eines Fotos in seiner XMP-Seitendatei „foto.jpg.xmp“ – so lesen digiKam, darktable und andere
/// Bildverwaltungen sie ebenfalls. Das Foto selbst wird nie angefasst. Eine vorhandene Seitendatei (auch die eines anderen Programms oder die aus
/// „Bilder erkennen“) behält alles, was sie sonst enthält; eine beschädigte wird nicht überschrieben, sondern gemeldet.</summary>
public static class PhotoXmp
{
    /// <summary>Farbmarken: Kennung, Anzeige, Wert in „xmp:Label“, Nummer in „digiKam:ColorLabel“, Farbe.</summary>
    public static readonly IReadOnlyList<(string Id, string Name, string Xmp, int DigiKam, string Hex)> Labels =
    [
        ("rot", "Rot", "Red", 1, "#E5484D"), ("gelb", "Gelb", "Yellow", 3, "#E8C547"), ("gruen", "Grün", "Green", 4, "#46A758"),
        ("blau", "Blau", "Blue", 5, "#4C8DF6"), ("violett", "Violett", "Purple", 6, "#A970E0"),
    ];
    /// <summary>Eigenes Kennzeichen: Diese Seitendatei enthält Angaben der Person (die Erkennung darf sie beim Neuschreiben nicht verlieren).</summary>
    public const string OwnMarker = "verwaltung";
    /// <summary>T-0828e: Grenzen nur für neu eingegebene Schlagwörter (Länge, Zahl je Eingabe). Was schon in der Seitendatei steht, bleibt, wie es ist.</summary>
    public const int MaxKeywordLength = 80, MaxKeywords = 200;
    const long MaxBytes = 8 * 1024 * 1024;

    static readonly XNamespace X = "adobe:ns:meta/", Rdf = "http://www.w3.org/1999/02/22-rdf-syntax-ns#", Dc = "http://purl.org/dc/elements/1.1/", Xmp = "http://ns.adobe.com/xap/1.0/",
        Digi = "http://www.digikam.org/ns/1.0/", Lr = "http://ns.adobe.com/lightroom/1.0/", Own = "https://trendo-os.local/ns/erkennung/1.0/";

    public static string SidecarPath(string image) => VisionTags.SidecarPath(image);

    /// <summary>T-0828e: Einer Seitendatei, die eine Verknüpfung ist, wird nicht gefolgt: weder lesen noch schreiben noch mitnehmen.</summary>
    public const string LinkText = "Die Bewertungsdatei ist eine Verknüpfung und wird nicht benutzt.";
    static string NoLink(string sidecar) => Verknuepfung.Ist(sidecar) ? throw new InvalidDataException($"„{Path.GetFileName(sidecar)}“: {LinkText}") : sidecar;
    /// <summary>Gibt es die Seitendatei, und ist sie eine echte Datei?</summary>
    internal static bool Usable(string sidecar) => File.Exists(sidecar) && !Verknuepfung.Ist(sidecar);
    /// <summary>Hat das Foto eine Seitendatei (beide Schreibweisen), die nur eine Verknüpfung ist?</summary>
    public static bool HasLinkedSidecar(string image) => new[] { SidecarPath(image), Path.ChangeExtension(image, ".xmp") }.Any(f => File.Exists(f) && Verknuepfung.Ist(f));

    /// <summary>Seitendatei, aus der gelesen wird: „foto.jpg.xmp“, sonst „foto.xmp“ (Schreibweise von Lightroom und Bridge); null, wenn es keine gibt.</summary>
    public static string? Existing(string image)
    {
        if (File.Exists(SidecarPath(image))) return NoLink(SidecarPath(image));
        var alt = Path.ChangeExtension(image, ".xmp");
        return File.Exists(alt) ? NoLink(alt) : null;
    }

    /// <summary>Seitendateien, die nur zu diesem Foto gehören – „foto.xmp“ also nicht, wenn eine RAW-Datei oder ein zweites Foto gleichen Namens sie auch braucht.</summary>
    public static IReadOnlyList<string> Belonging(string image)
    {
        var res = new List<string>(); if (Usable(SidecarPath(image))) res.Add(SidecarPath(image));
        var shared = Path.ChangeExtension(image, ".xmp"); if (Usable(shared) && !PhotoOrganizer.NeededBy(shared, image).Any()) res.Add(shared);
        return res;
    }

    /// <summary>Angaben zum Foto; ohne Seitendatei leer. Beschädigte Seitendatei: <see cref="InvalidDataException"/>.</summary>
    public static PhotoMark Read(string image) => Existing(image) is { } f ? ReadFile(f) : PhotoMark.None;

    public static PhotoMark ReadFile(string sidecar) => Marks(Load(sidecar));

    static XDocument Load(string file)
    {
        NoLink(file);
        if (new FileInfo(file).Length > MaxBytes) throw new InvalidDataException($"Die Seitendatei „{Path.GetFileName(file)}“ ist ungewöhnlich groß und wird nicht gelesen.");
        try
        {
            // fremde Datei: keine DTD, keine Verweise nach außen
            using var s = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); // auch lesbar, während ein anderes Programm sie offen hat
            using var r = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            return XDocument.Load(r, LoadOptions.PreserveWhitespace);
        }
        catch (XmlException e) { throw new InvalidDataException($"Die Seitendatei „{Path.GetFileName(file)}“ ist beschädigt und bleibt deshalb unverändert.", e); }
    }

    static IEnumerable<XElement> Descriptions(XDocument d) => d.Descendants(Rdf + "RDF").Elements(Rdf + "Description");
    static string? Value(XDocument d, XName n) =>
        Descriptions(d).Select(x => (string?)x.Attribute(n) ?? (string?)x.Element(n)).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();
    static List<string> Bag(XDocument d, XName n) =>
        Descriptions(d).Elements(n).Descendants(Rdf + "li").Select(x => x.Value.Trim()).Where(v => v.Length > 0).Distinct(StringComparer.CurrentCultureIgnoreCase).ToList();

    static PhotoMark Marks(XDocument d)
    {
        var rating = double.TryParse(Value(d, Xmp + "Rating"), NumberStyles.Float, CultureInfo.InvariantCulture, out var r) && double.IsFinite(r) ? Math.Clamp((int)Math.Round(r), -1, 5) : 0;
        var label = "";
        if (Value(d, Xmp + "Label") is { } l) label = Labels.FirstOrDefault(x => l.Equals(x.Xmp, StringComparison.OrdinalIgnoreCase) || l.Equals(x.Name, StringComparison.OrdinalIgnoreCase)).Id ?? l;
        else if (int.TryParse(Value(d, Digi + "ColorLabel"), out var c)) label = Labels.FirstOrDefault(x => x.DigiKam == c).Id ?? "";
        return new(rating, label, Bag(d, Dc + "subject"));
    }

    /// <summary>Schlagwort in eine Zeile bringen; null, wenn nichts übrig bleibt.</summary>
    public static string? CleanKeyword(string? s)
    {
        var t = string.Join(' ', (s ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Trim(',', ';', ' ');
        t = string.Concat(t.Where(c => XmlConvert.IsXmlChar(c) || char.IsSurrogate(c)));
        return t.Length == 0 ? null : KreativSafe.Cut(t, MaxKeywordLength);
    }

    /// <summary>T-0828e: alles, was „Rückgängig“ braucht: der Stand davor und danach und, solange niemand sonst die Seitendatei geändert hat, ihre alten Bytes
    /// (<paramref name="OldBytes"/> null = es gab sie nicht oder sie war dafür zu groß, dann <paramref name="HadBytes"/> beachten).</summary>
    public sealed record Step(string Image, PhotoMark Before, PhotoMark After, bool HadBytes, byte[]? OldBytes, string? WrittenSha)
    {
        public bool Changed => !Before.Same(After);
    }
    const int MaxUndoBytes = 512 * 1024;

    /// <summary>Angaben ändern: liest den aktuellen Stand der Seitendatei, ändert nur Sterne, Farbmarke und Schlagwörter und schreibt sie in einem Zug zurück.
    /// Gibt den Stand davor und danach zurück.</summary>
    public static (PhotoMark Before, PhotoMark After) Update(string image, Func<PhotoMark, PhotoMark> change) { var s = Change(image, change); return (s.Before, s.After); }

    /// <summary>Wie <see cref="Update"/>, mit dem Nachweis für <see cref="Undo"/>. Geht das Schreiben nicht, nennt die Meldung die Ursache.</summary>
    public static Step Change(string image, Func<PhotoMark, PhotoMark> change, int attempts = SafeFile.Attempts) => Write(image, change, attempts, typed: true);

    static Step Write(string image, Func<PhotoMark, PhotoMark> change, int attempts, bool typed)
    {
        if (!File.Exists(image)) throw new FileNotFoundException($"„{Path.GetFileName(image)}“ gibt es nicht mehr. Lies den Ordner neu ein.", image);
        var file = NoLink(SidecarPath(image));
        try
        {
            var from = Existing(image); var doc = from is null ? Empty() : Load(from);
            var before = Marks(doc); var want = change(before);
            var after = want with { Rating = Math.Clamp(want.Rating, -1, 5), Keywords = typed ? Words(before.Keywords, want.Keywords) : want.Keywords };
            if (after.Same(before)) return new(image, before, before, false, null, null);
            if (File.Exists(file) && File.GetAttributes(file).HasFlag(FileAttributes.ReadOnly)) throw new IOException(ReadOnlyText(file)); // sofort sagen statt lange versuchen
            var old = from == file ? File.ReadAllBytes(file) : null; var keep = old is null || old.Length <= MaxUndoBytes;
            Apply(doc, before, after);
            // die eigene, jetzt leere Seitendatei bleibt nicht liegen – außer sie verdeckt „foto.xmp“, sonst kämen deren Sterne wieder
            if (after.IsEmpty && from == file && OnlyOwn(doc) && !File.Exists(Path.ChangeExtension(image, ".xmp"))) { File.Delete(file); return new(image, before, after, keep, keep ? old : null, null); }
            var bytes = new System.Text.UTF8Encoding(false).GetBytes(Text(doc)); AtomicFile.WriteAllBytes(file, bytes, attempts);
            return new(image, before, after, keep, keep ? old : null, Convert.ToHexString(SHA256.HashData(bytes)));
        }
        catch (Exception e) when (e is UnauthorizedAccessException || e is IOException && Busy(e)) { throw new IOException(Reason(file, e), e); }
    }

    /// <summary>T-0828e: eine Änderung zurücknehmen. Ist die Seitendatei noch genau so, wie Trendo sie geschrieben hat, kommen ihre alten Bytes zurück;
    /// hat inzwischen ein anderes Programm etwas geändert, wird nur die eigene Änderung zurückgenommen.</summary>
    public static PhotoMark Undo(Step s, int attempts = SafeFile.Attempts)
    {
        if (!File.Exists(s.Image)) throw new FileNotFoundException($"„{Path.GetFileName(s.Image)}“ gibt es nicht mehr. Lies den Ordner neu ein.", s.Image);
        var file = NoLink(SidecarPath(s.Image));
        try
        {
            if (File.Exists(file) && File.GetAttributes(file).HasFlag(FileAttributes.ReadOnly)) throw new IOException(ReadOnlyText(file));
            var now = File.Exists(file) ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))) : null;
            if (s.HadBytes && now == s.WrittenSha)
            {
                if (s.OldBytes is { } old) AtomicFile.WriteAllBytes(file, old, attempts); else if (now is not null) File.Delete(file);
                return Read(s.Image);
            }
        }
        catch (Exception e) when (e is UnauthorizedAccessException || e is IOException && Busy(e)) { throw new IOException(Reason(file, e), e); }
        var added = s.After.Keywords.Except(s.Before.Keywords, StringComparer.CurrentCultureIgnoreCase).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        var gone = s.Before.Keywords.Except(s.After.Keywords, StringComparer.CurrentCultureIgnoreCase).ToList();
        return Write(s.Image, m => new(s.After.Rating == s.Before.Rating ? m.Rating : s.Before.Rating, s.After.Label == s.Before.Label ? m.Label : s.Before.Label,
            added.Count + gone.Count == 0 ? m.Keywords : [.. m.Keywords.Where(k => !added.Contains(k)), .. gone.Where(k => !m.Keywords.Contains(k, StringComparer.CurrentCultureIgnoreCase))]), attempts, typed: false).After;
    }

    /// <summary>Vorhandene Wörter bleiben Zeichen für Zeichen, nur neu eingegebene werden aufgeräumt, gekürzt und begrenzt.</summary>
    static List<string> Words(IReadOnlyList<string> before, IReadOnlyList<string> want)
    {
        var have = before.ToHashSet(StringComparer.Ordinal); var res = new List<string>(); var seen = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase); var fresh = 0;
        foreach (var w in want)
            if (have.Contains(w)) { if (seen.Add(w)) res.Add(w); }
            else if (fresh < MaxKeywords && CleanKeyword(w) is { } k && seen.Add(k)) { res.Add(k); fresh++; }
        return res;
    }

    static bool Busy(Exception e) => (e.HResult & 0xFFFF) is 5 or 32 or 33;
    static string ReadOnlyText(string file) => $"„{Path.GetFileName(file)}“ ist schreibgeschützt. Nimm den Schreibschutz weg, dann klappt es.";
    static string Reason(string file, Exception e)
    {
        var name = Path.GetFileName(file);
        if (File.Exists(file))
            try { if (File.GetAttributes(file).HasFlag(FileAttributes.ReadOnly)) return ReadOnlyText(file); using var s = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { return $"„{name}“ ist gerade in einem anderen Programm geöffnet. Schließ es und versuch es noch einmal."; }
            catch (UnauthorizedAccessException) { return $"Trendo darf „{name}“ nicht ändern. Dafür fehlt das Recht."; }
        return e is UnauthorizedAccessException ? $"In diesem Ordner darf Trendo nicht schreiben, deshalb ist „{name}“ nicht gespeichert." : $"„{name}“ ließ sich nicht speichern. Versuch es noch einmal.";
    }

    static XDocument Empty() => new(new XProcessingInstruction("xpacket", "begin=\"﻿\" id=\"W5M0MpCehiHzreSzNTczkc9d\""),
        new XElement(X + "xmpmeta", new XAttribute(XNamespace.Xmlns + "x", X.NamespaceName), new XAttribute(X + "xmptk", "Trendo OS"),
            new XElement(Rdf + "RDF", new XAttribute(XNamespace.Xmlns + "rdf", Rdf.NamespaceName), new XElement(Rdf + "Description", new XAttribute(Rdf + "about", "")))),
        new XProcessingInstruction("xpacket", "end=\"w\""));

    static string Text(XDocument d) => string.Concat(d.Nodes().Select(n => n.ToString(SaveOptions.DisableFormatting) + "\n"));

    /// <summary>Enthält die Seitendatei außer den eigenen Angaben nichts (kein anderes Programm, keine Erkennung)?</summary>
    static bool OnlyOwn(XDocument d) => Descriptions(d).All(x => !x.Elements().Any() && x.Attributes().All(a => a.IsNamespaceDeclaration || a.Name == Rdf + "about" || a.Name == Own + OwnMarker));

    static void Apply(XDocument doc, PhotoMark before, PhotoMark after)
    {
        var rdf = doc.Descendants(Rdf + "RDF").FirstOrDefault() ?? throw new InvalidDataException("Die Seitendatei enthält keine XMP-Angaben und bleibt deshalb unverändert.");
        var main = rdf.Elements(Rdf + "Description").FirstOrDefault();
        if (main is null) rdf.Add(main = new XElement(Rdf + "Description", new XAttribute(Rdf + "about", "")));
        void Prefix(string p, XNamespace ns) { if (main.GetPrefixOfNamespace(ns) is null && main.GetNamespaceOfPrefix(p) is null) main.Add(new XAttribute(XNamespace.Xmlns + p, ns.NamespaceName)); }
        void Set(XName n, string? v)
        {
            foreach (var d in Descriptions(doc).ToList()) { d.Attribute(n)?.Remove(); d.Elements(n).Remove(); }
            if (v is not null) main.SetAttributeValue(n, v);
        }
        Prefix("xmp", Xmp); Prefix("dc", Dc); Prefix("trendo", Own);
        main.SetAttributeValue(Own + OwnMarker, after.IsEmpty ? null : "1");
        if (after.Rating != before.Rating) Set(Xmp + "Rating", after.Rating == 0 ? null : after.Rating.ToString(CultureInfo.InvariantCulture));
        if (after.Label != before.Label)
        {
            var l = Labels.FirstOrDefault(x => x.Id == after.Label);
            Set(Xmp + "Label", after.Label.Length == 0 ? null : l.Xmp ?? after.Label);
            if (l.Id is not null || Value(doc, Digi + "ColorLabel") is not null) { Prefix("digiKam", Digi); Set(Digi + "ColorLabel", l.Id is null ? null : l.DigiKam.ToString(CultureInfo.InvariantCulture)); }
        }
        // T-0828e: nur die geänderten Wörter anfassen – alle übrigen Einträge bleiben samt Reihenfolge und Schreibweise stehen
        var gone = before.Keywords.Except(after.Keywords, StringComparer.CurrentCultureIgnoreCase).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        var added = after.Keywords.Except(before.Keywords, StringComparer.CurrentCultureIgnoreCase).ToList();
        if (gone.Count + added.Count == 0) return;
        foreach (var li in Descriptions(doc).Elements(Dc + "subject").Descendants(Rdf + "li").Where(x => gone.Contains(x.Value.Trim())).ToList()) li.Remove();
        if (added.Count > 0)
        {
            var bag = Descriptions(doc).Elements(Dc + "subject").Elements().FirstOrDefault(e => e.Name.Namespace == Rdf);
            if (bag is null) { Descriptions(doc).Elements(Dc + "subject").Remove(); main.Add(new XElement(Dc + "subject", bag = new XElement(Rdf + "Bag"))); }
            foreach (var a in added) bag.Add(new XElement(Rdf + "li", a));
        }
        foreach (var empty in Descriptions(doc).Elements(Dc + "subject").Where(e => !e.Descendants(Rdf + "li").Any()).ToList()) empty.Remove();
        // Schlagwortbäume anderer Programme mitführen, sonst taucht ein entferntes Wort dort wieder auf
        foreach (var (name, sep) in new[] { (Digi + "TagsList", '/'), (Lr + "hierarchicalSubject", '|') })
            foreach (var list in Descriptions(doc).Elements(name).Elements().Where(e => e.Name.Namespace == Rdf).ToList())
            {
                foreach (var li in list.Elements(Rdf + "li").Where(x => gone.Contains(x.Value.Split(sep)[^1].Trim())).ToList()) li.Remove();
                foreach (var a in added) list.Add(new XElement(Rdf + "li", a));
            }
    }

    /// <summary>„Bilder erkennen“ schreibt seine Seitendatei neu: Sterne, Farbmarke und Schlagwörter der Person aus der bisherigen Fassung kommen in die neue.
    /// Ohne eigene Angaben bleibt der neue Text, wie er ist. T-0828e: null, wenn die alte Fassung beschädigt ist – dann darf nichts überschrieben werden.</summary>
    internal static string? CarryOver(string oldFile, string newText)
    {
        try
        {
            var old = Load(oldFile);
            if (!HasOwn(old)) return newText;
            var keep = Marks(old);
            var doc = XDocument.Parse(newText, LoadOptions.PreserveWhitespace); var now = Marks(doc);
            Apply(doc, now, new(keep.Rating, keep.Label, keep.Keywords.Concat(now.Keywords).Distinct(StringComparer.CurrentCultureIgnoreCase).ToList()));
            return Text(doc);
        }
        catch (InvalidDataException) { return null; }
    }

    static bool HasOwn(XDocument d) => Descriptions(d).Any(x => (string?)x.Attribute(Own + OwnMarker) == "1");

    /// <summary>Stehen in dieser Seitendatei Angaben, die in „Fotos verwalten“ vergeben wurden?</summary>
    internal static bool IsOwnFile(string sidecar)
    {
        try { return HasOwn(Load(sidecar)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { return false; }
    }
}
