using System.Globalization;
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
    public const int MaxKeywordLength = 80, MaxKeywords = 200;
    const long MaxBytes = 8 * 1024 * 1024;

    static readonly XNamespace X = "adobe:ns:meta/", Rdf = "http://www.w3.org/1999/02/22-rdf-syntax-ns#", Dc = "http://purl.org/dc/elements/1.1/", Xmp = "http://ns.adobe.com/xap/1.0/",
        Digi = "http://www.digikam.org/ns/1.0/", Lr = "http://ns.adobe.com/lightroom/1.0/", Own = "https://trendo-os.local/ns/erkennung/1.0/";

    public static string SidecarPath(string image) => VisionTags.SidecarPath(image);

    /// <summary>Seitendatei, aus der gelesen wird: „foto.jpg.xmp“, sonst „foto.xmp“ (Schreibweise von Lightroom und Bridge); null, wenn es keine gibt.</summary>
    public static string? Existing(string image)
    {
        if (File.Exists(SidecarPath(image))) return SidecarPath(image);
        var alt = Path.ChangeExtension(image, ".xmp");
        return File.Exists(alt) ? alt : null;
    }

    /// <summary>Angaben zum Foto; ohne Seitendatei leer. Beschädigte Seitendatei: <see cref="InvalidDataException"/>.</summary>
    public static PhotoMark Read(string image) => Existing(image) is { } f ? ReadFile(f) : PhotoMark.None;

    public static PhotoMark ReadFile(string sidecar) => Marks(Load(sidecar));

    static XDocument Load(string file)
    {
        if (new FileInfo(file).Length > MaxBytes) throw new InvalidDataException($"Die Seitendatei „{Path.GetFileName(file)}“ ist ungewöhnlich groß und wird nicht gelesen.");
        try
        {
            // fremde Datei: keine DTD, keine Verweise nach außen
            using var r = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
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

    /// <summary>Angaben ändern: liest den aktuellen Stand der Seitendatei, ändert nur Sterne, Farbmarke und Schlagwörter und schreibt sie in einem Zug zurück.
    /// Gibt den Stand davor und danach zurück (für „Rückgängig“).</summary>
    public static (PhotoMark Before, PhotoMark After) Update(string image, Func<PhotoMark, PhotoMark> change)
    {
        if (!File.Exists(image)) throw new FileNotFoundException($"„{Path.GetFileName(image)}“ gibt es nicht mehr. Lies den Ordner neu ein.", image);
        var file = SidecarPath(image); var from = Existing(image);
        var doc = from is null ? Empty() : Load(from);
        var before = Marks(doc); var want = change(before);
        var after = want with { Rating = Math.Clamp(want.Rating, -1, 5), Keywords = want.Keywords.Select(CleanKeyword).OfType<string>().Distinct(StringComparer.CurrentCultureIgnoreCase).Take(MaxKeywords).ToList() };
        if (after.Same(before)) return (before, before);
        Apply(doc, before, after);
        if (after.IsEmpty && from == file && OnlyOwn(doc)) File.Delete(file); // die eigene, jetzt leere Seitendatei bleibt nicht liegen
        else AtomicFile.WriteAllText(file, Text(doc));
        return (before, after);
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
        if (after.Keywords.SequenceEqual(before.Keywords)) return;
        foreach (var d in Descriptions(doc).ToList()) d.Elements(Dc + "subject").Remove();
        if (after.Keywords.Count > 0) main.Add(new XElement(Dc + "subject", new XElement(Rdf + "Bag", after.Keywords.Select(k => new XElement(Rdf + "li", k)))));
        // Schlagwortbäume anderer Programme mitführen, sonst taucht ein entferntes Wort dort wieder auf
        var gone = before.Keywords.Except(after.Keywords, StringComparer.CurrentCultureIgnoreCase).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        var added = after.Keywords.Except(before.Keywords, StringComparer.CurrentCultureIgnoreCase).ToList();
        foreach (var (name, sep) in new[] { (Digi + "TagsList", '/'), (Lr + "hierarchicalSubject", '|') })
            foreach (var list in Descriptions(doc).Elements(name).Elements().Where(e => e.Name.Namespace == Rdf).ToList())
            {
                foreach (var li in list.Elements(Rdf + "li").Where(x => gone.Contains(x.Value.Split(sep)[^1].Trim())).ToList()) li.Remove();
                foreach (var a in added) list.Add(new XElement(Rdf + "li", a));
            }
    }

    /// <summary>„Bilder erkennen“ schreibt seine Seitendatei neu: Sterne, Farbmarke und Schlagwörter der Person aus der bisherigen Fassung kommen in die neue.
    /// Ohne eigene Angaben (oder bei unlesbarer alter Fassung) bleibt der neue Text, wie er ist.</summary>
    internal static string CarryOver(string oldFile, string newText)
    {
        try
        {
            var old = Load(oldFile);
            if (!Descriptions(old).Any(d => (string?)d.Attribute(Own + OwnMarker) == "1")) return newText;
            var keep = Marks(old);
            var doc = XDocument.Parse(newText, LoadOptions.PreserveWhitespace); var now = Marks(doc);
            Apply(doc, now, new(keep.Rating, keep.Label, keep.Keywords.Concat(now.Keywords).Distinct(StringComparer.CurrentCultureIgnoreCase).Take(MaxKeywords).ToList()));
            return Text(doc);
        }
        catch (InvalidDataException) { return newText; }
    }
}
