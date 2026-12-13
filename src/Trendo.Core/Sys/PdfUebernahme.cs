using System.Security.Cryptography;
using System.Text;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.IO;

namespace Trendo.Core.Sys;

/// <summary>T-0832: Seiten aus einer PDF in eine neue übernehmen, ohne dass andere Seiten unsichtbar mitkommen. PDFsharp kopiert zu einer Seite alles,
/// was über Verweise erreichbar ist – Formularfelder (/Parent → /Kids → andere Seiten), interne Links (/Dest) und gemeinsame Ressourcen ziehen so ganze
/// Seiten samt Text, Feldwerten und Bildern mit. Hier werden diese Verweise vorher gelöst: Verweise auf Seiten, fremde Anmerkungen, Felder und die
/// Dokumentstruktur entfallen, Ressourcen werden auf das beschränkt, was der Seiteninhalt nennt. Interne Links zeigen danach auf die neue Seite.</summary>
sealed partial class PdfUebernahme(PdfDocument ziel, bool schwaerzen = false)
{
    readonly Dictionary<PdfDocument, Quelle> _quellen = new(ReferenceEqualityComparer.Instance);
    readonly Dictionary<(PdfDocument, int), PdfPage> _erste = [];
    readonly List<(PdfDictionary Anmerkung, PdfDocument Doc, Verweis V)> _links = [];

    sealed record Verweis(int Annot, int Seite, List<PdfItem> Rest);

    Quelle Von(PdfDocument src) => _quellen.TryGetValue(src, out var q) ? q : _quellen[src] = new Quelle(src, schwaerzen);

    /// <summary>Seite <paramref name="i"/> (0-basiert) anhängen.</summary>
    public PdfPage Seite(PdfDocument src, int i)
    {
        var (links, felder) = Von(src).Vorbereiten(i); var alt = src.Pages[i]; var neu = ziel.AddPage(alt);
        if (Wert(alt.Elements["/UserUnit"]) is PdfReal or PdfInteger) neu.Elements["/UserUnit"] = Wert(alt.Elements["/UserUnit"])!.Clone(); // PDFsharp übernimmt den Maßstab nicht
        _erste.TryAdd((src, i), neu); _formular.AddRange(felder.Select(f => (neu, src, f))); _folge.Add((src, i));
        // die Anmerkung selbst merken: ihr Platz in der Liste stimmt nicht mehr, sobald Formularfelder herausgenommen sind
        if (Wert(neu.Elements["/Annots"]) is PdfArray an) foreach (var l in links) if (l.Annot < an.Elements.Count && Wert(an.Elements[l.Annot]) is PdfDictionary a) _links.Add((a, src, l));
        if (!schwaerzen && src.Internals.Catalog.Elements.ContainsKey("/OCProperties")) EbenenPaaren(alt, neu);
        if (schwaerzen) Festschreiben(neu);
        return neu;
    }

    /// <summary>Nach der letzten Seite: interne Links auf die neuen Seiten richten (Ziel nicht übernommen → Link ohne Ziel).</summary>
    void Verknuepfen()
    {
        foreach (var (d, q) in _quellen) // fehlen Seiten und war ein Inhalt nicht lesbar, ist nicht sicher, was davon zu ihnen gehört
            if (q.Unlesbar is { } i && (schwaerzen || !Alle(d)))
                throw new PdfNichtLesbarException($"Seite {i + 1}{(d.Tag is string f ? $" von „{f}“" : "")} enthält Daten, die Trendo nicht lesen kann (beschädigt oder ungewöhnlich gepackt). Deshalb lässt sich nicht ausschließen, dass etwas von den entfernten Stellen unsichtbar erhalten bleibt. Es wurde keine Datei erstellt, das Original ist unverändert.");
        foreach (var (link, doc, v) in _links)
            if (_erste.TryGetValue((doc, v.Seite), out var z)) link.Elements["/Dest"] = new PdfArray(ziel, [z.Reference!, .. v.Rest.Select(r => r.Clone())]);
        if (!schwaerzen) Ebenen();
    }

    /// <summary>Anmerkung oder Formularfeld (ein Notizfenster zählt nicht, es hängt an seiner Notiz).</summary>
    internal static bool IstAnmerkung(PdfDictionary o) => (o.Elements.GetName("/Type") == "/Annot" || o.Elements.ContainsKey("/FT") || o.Elements.ContainsKey("/Rect") && o.Elements.ContainsKey("/Subtype") && o.Stream is null) && o.Elements.GetName("/Subtype") != "/Popup";

    internal static PdfItem? Wert(PdfItem? i) => i is PdfReference r ? r.Value : i;

    sealed partial class Quelle
    {
        readonly PdfDocument _d; readonly bool _schwaerzen; readonly Dictionary<PdfObjectID, int> _seiten = [], _annots = []; readonly HashSet<PdfObjectID> _felder = [];
        readonly Dictionary<string, PdfItem?> _namen = new(StringComparer.Ordinal); readonly Dictionary<int, (List<Verweis>, List<Feld>)> _fertig = []; readonly HashSet<PdfObject> _beschnitten = new(ReferenceEqualityComparer.Instance);

        /// <summary>Erste Seite, auf der ein Inhalt nicht entpackbar war (0-basiert) – ihre gemeinsamen Ressourcen sind dann nicht beschränkt.</summary>
        public int? Unlesbar { get; private set; }

        public Quelle(PdfDocument d, bool schwaerzen)
        {
            _d = d; _schwaerzen = schwaerzen; Urstand(d); // vor der ersten Änderung merken, was zu welcher Seite gehört
            for (var i = 0; i < d.PageCount; i++)
            {
                if (d.Pages[i].Reference is { } r) _seiten.TryAdd(r.ObjectID, i);
                if (Wert(d.Pages[i].Elements["/Annots"]) is PdfArray a) foreach (var e in a.Elements) if (e is PdfReference ar) _annots.TryAdd(ar.ObjectID, i);
            }
            var kat = d.Internals.Catalog; var st = new Stack<PdfItem?>();
            if (Wert(kat.Elements["/AcroForm"]) is PdfDictionary form) st.Push(form.Elements["/Fields"]);
            while (st.TryPop(out var x)) // Baum ist beim Öffnen geprüft (kein Kreis)
            {
                if (x is PdfReference r && !_felder.Add(r.ObjectID)) continue;
                if (Wert(x) is PdfArray a) foreach (var e in a.Elements) st.Push(e); else if (Wert(x) is PdfDictionary f) st.Push(f.Elements["/Kids"]);
            }
            if (Wert(kat.Elements["/Dests"]) is PdfDictionary alt) foreach (var (k, v) in alt.Elements) _namen.TryAdd(k, v);
            var gesehen = new HashSet<PdfObject>(ReferenceEqualityComparer.Instance);
            st.Push((Wert(kat.Elements["/Names"]) as PdfDictionary)?.Elements["/Dests"]);
            while (st.TryPop(out var x))
            {
                if (Wert(x) is not PdfDictionary k || !gesehen.Add(k)) continue;
                if (Wert(k.Elements["/Kids"]) is PdfArray kids) foreach (var e in kids.Elements) st.Push(e);
                if (Wert(k.Elements["/Names"]) is PdfArray n) for (var i = 0; i + 1 < n.Elements.Count; i += 2) if (Wort(n.Elements[i]) is { } s) _namen.TryAdd(s, n.Elements[i + 1]);
            }
        }

        /// <summary>Ziel eines Links: Seite dieser Datei und die restlichen Angaben (/XYZ, /Fit …).</summary>
        public (int Seite, List<PdfItem> Angaben)? Ziel(PdfItem? z)
        {
            for (var i = 0; i < 4; i++)
            {
                z = Wert(z);
                if (Wort(z) is { } name) { if (!_namen.TryGetValue(name, out z)) return null; continue; }
                if (z is PdfDictionary d) { z = d.Elements["/D"]; continue; }
                if (z is not PdfArray a || a.Elements.Count == 0 || a.Elements[0] is not PdfReference r || !_seiten.TryGetValue(r.ObjectID, out var s)) return null;
                return (s, [.. a.Elements.Skip(1).Select(Wert).Where(e => e is PdfName or PdfInteger or PdfReal or PdfNull).Select(e => e!)]);
            }
            return null;
        }

        public (List<Verweis> Links, List<Feld> Felder) Vorbereiten(int i)
        {
            if (_fertig.TryGetValue(i, out var fertig)) return fertig;
            var seite = _d.Pages[i]; var links = new List<Verweis>(); var felder = new List<Feld>(); var eigene = new HashSet<PdfObject>(ReferenceEqualityComparer.Instance);
            if (Wert(seite.Elements["/Annots"]) is PdfArray an)
                for (var k = 0; k < an.Elements.Count; k++)
                {
                    if (Wert(an.Elements[k]) is not PdfDictionary a) continue;
                    eigene.Add(a); var e = a.Elements; if (_schwaerzen) Schlicht(a);
                    if (e.ContainsKey("/Dest")) { if (Ziel(e["/Dest"]) is { } z) links.Add(new(k, z.Seite, z.Angaben)); e.Remove("/Dest"); }
                    if (Wert(e["/A"]) is PdfDictionary act && act.Elements.GetName("/S") == "/GoTo") { if (Ziel(act.Elements["/D"]) is { } z) links.Add(new(k, z.Seite, z.Angaben)); e.Remove("/A"); }
                    e.Remove("/P"); if (e.GetName("/Subtype") != "/Widget") continue;
                    if (Pfad(a, an.Elements[k]) is { } pfad) felder.Add(new(k, ReferenceEquals(pfad[0], a), pfad, a, FeldLoesen(a, pfad[0])));
                    else e.Remove("/Parent"); // gehört zu keinem Formular: nichts erben
                }
            if (Wert(seite.Elements["/Resources"]) is PdfDictionary res) { if (Namen(Inhalt(seite), res) is { } namen) seite.Elements["/Resources"] = Nur(res, namen); else Unlesbar ??= i; }
            foreach (var key in new[] { "/Resources", "/Contents", "/Annots" }) Loesen(seite.Elements[key], i, eigene);
            return _fertig[i] = (links, felder);
        }

        /// <summary>Weg vom Feld (dem ersten mit eigenem Namen) bis zur Wurzel; null, wenn die Anmerkung zu keinem Formular gehört.</summary>
        List<PdfDictionary>? Pfad(PdfDictionary w, PdfItem eintrag)
        {
            var o = w; for (var t = 0; t < 64 && !o.Elements.ContainsKey("/T") && Wert(o.Elements["/Parent"]) is PdfDictionary p; t++) o = p;
            if (!o.Elements.ContainsKey("/T")) return null;
            var l = new List<PdfDictionary> { o }; while (l.Count < 64 && Wert(l[^1].Elements["/Parent"]) is PdfDictionary p) l.Add(p);
            return eintrag is PdfReference r && _felder.Contains(r.ObjectID) || l.Any(x => x.Reference is { } v && _felder.Contains(v.ObjectID)) ? l : null;
        }

        /// <summary>Feld von seinem Baum trennen; was es von dort erbt, steht danach am Feld selbst. Art und Schrift gelten von jedem Knoten darüber; Vorgabe, Auswahlliste und Formatierung
        /// nur von dem Knoten, der den wirksamen Wert liefert (ohne Wert: vom Feld selbst) – sonst gehören sie womöglich zu einem Feld auf einer entfernten Seite.</summary>
        /// <returns>Was geerbt wurde und von welchem Knoten: erst am Ende steht fest, ob der auch für eine entfernte Seite gilt.</returns>
        static List<(string Was, PdfDictionary Von)> FeldLoesen(PdfDictionary w, PdfDictionary feld)
        {
            var geerbt = new List<(string, PdfDictionary)>();
            var kette = Kette(w); var wert = kette.Find(x => x.Elements.ContainsKey("/V")); w.Elements.Remove("/Parent");
            if (kette.Select(x => Wert(x.Elements["/FT"])).FirstOrDefault(x => x is not null) is PdfName { Value: "/Sig" }) // eine Unterschrift gilt nur für die unveränderte Datei; das Bild davon bleibt
            { foreach (var k in new[] { "/V", "/Lock", "/SV" }) w.Elements.Remove(k); w.Elements["/FT"] = new PdfName("/Sig"); return geerbt; }
            foreach (var o in kette.Skip(1))
            {
                foreach (var k in new[] { "/FT", "/Ff", "/DA", "/Q", "/MaxLen" }) Erben(o, k);
                if (ReferenceEquals(o, wert ?? feld)) foreach (var k in new[] { "/V", "/DV", "/RV", "/Opt", "/I" }) Erben(o, k);
                else if (ReferenceEquals(o, feld)) Erben(o, "/Opt"); // die eigene Auswahlliste gehört immer zum Feld
            }
            return geerbt;
            void Erben(PdfDictionary o, string k) { if (w.Elements.ContainsKey(k) || o.Elements[k] is not { } v) return; w.Elements[k] = v; geerbt.Add((k, o)); }
        }

        /// <summary>Gehört das Ziel des Verweises nicht zu Seite <paramref name="i"/> (andere Seite, deren Anmerkung, Formularfeld, Dokumentstruktur)?</summary>
        bool Fremd(PdfItem? x, int i, HashSet<PdfObject> eigene)
        {
            if (x is PdfReference r && (_seiten.ContainsKey(r.ObjectID) || (_felder.Contains(r.ObjectID) || _annots.TryGetValue(r.ObjectID, out var s) && s != i) && !eigene.Contains(r.Value))) return true;
            return Wert(x) is PdfDictionary d && !eigene.Contains(d) && (d.Elements.GetName("/Type") is "/Page" or "/Pages" or "/Catalog" or "/StructElem" or "/StructTreeRoot" or "/Outlines" or "/Bead" or "/Thread" || d.Elements.ContainsKey("/Pg") || IstAnmerkung(d));
        }

        void Loesen(PdfItem? start, int i, HashSet<PdfObject> eigene)
        {
            var gesehen = new HashSet<PdfObject>(ReferenceEqualityComparer.Instance); var st = new Stack<PdfItem?>(); st.Push(start);
            while (st.TryPop(out var x))
            {
                switch (Wert(x))
                {
                    case PdfDictionary d when gesehen.Add(d):
                        foreach (var key in d.Elements.Keys.ToList())
                        {
                            var v = d.Elements[key];
                            if (Fremd(v, i, eigene) || key is "/Dest" or "/D" && Wert(v) is PdfArray { Elements.Count: > 0 } z && Fremd(z.Elements[0], i, eigene)) d.Elements.Remove(key);
                            else st.Push(v);
                        }
                        var zeichen = Wert(d.Elements["/CharProcs"]) as PdfDictionary; // Schrift aus gezeichneten Zeichen: hat eigene Ressourcen wie ein Formular
                        if ((d.Stream is not null || zeichen is not null) && Wert(d.Elements["/Resources"]) is PdfDictionary r && _beschnitten.Add(d))
                            if (Namen(zeichen is null ? [d] : [.. zeichen.Elements.Values.Select(Wert).OfType<PdfDictionary>()], r) is { } n) d.Elements["/Resources"] = Nur(r, n); else Unlesbar ??= i;
                        break;
                    case PdfArray a when gesehen.Add(a):
                        for (var k = 0; k < a.Elements.Count; k++) if (Fremd(a.Elements[k], i, eigene)) a.Elements[k] = PdfNull.Value; else st.Push(a.Elements[k]);
                        break;
                }
            }
        }

        // ---------- Ressourcen auf das Benutzte beschränken ----------

        static List<PdfDictionary> Inhalt(PdfPage s) => Wert(s.Elements["/Contents"]) switch
        {
            PdfDictionary d => [d],
            PdfArray a => [.. a.Elements.Select(Wert).OfType<PdfDictionary>()],
            _ => [],
        };

        /// <summary>Alle Namen in den Inhalten – auch in Formularen, Mustern und Schriften ohne eigene Ressourcen (sie benutzen die der Seite).
        /// null = ein Inhalt ist nicht entpackbar, dann bleibt alles und <see cref="Unlesbar"/> ist gesetzt.</summary>
        static HashSet<string>? Namen(List<PdfDictionary> inhalte, PdfDictionary res)
        {
            var namen = new HashSet<string>(StringComparer.Ordinal); var gesehen = new HashSet<PdfObject>(ReferenceEqualityComparer.Instance); var offen = new Queue<PdfDictionary>(inhalte);
            while (true)
            {
                while (offen.TryDequeue(out var s)) { if (!gesehen.Add(s)) continue; if (Entpackt(s) is not { } b) return null; Sammeln(b, namen); }
                foreach (var art in new[] { "/XObject", "/Pattern", "/Font" })
                    if (Wert(res.Elements[art]) is PdfDictionary k)
                        foreach (var (name, v) in k.Elements)
                        {
                            if (!namen.Contains(name) || Wert(v) is not PdfDictionary x || gesehen.Contains(x) || x.Elements.ContainsKey("/Resources")) continue;
                            if (x.Stream is not null && x.Elements.GetName("/Subtype") != "/Image") offen.Enqueue(x);
                            else if (Wert(x.Elements["/CharProcs"]) is PdfDictionary cp) { gesehen.Add(x); foreach (var c in cp.Elements.Values) if (Wert(c) is PdfDictionary cs) offen.Enqueue(cs); }
                        }
                if (offen.Count == 0) return namen;
            }
        }

        static void Sammeln(byte[] b, HashSet<string> namen)
        {
            for (var i = 0; i < b.Length; i++)
            {
                if (b[i] != '/') continue;
                var e = i + 1; while (e < b.Length && b[e] > 32 && "()<>[]{}/%".IndexOf((char)b[e]) < 0) e++;
                var n = Encoding.Latin1.GetString(b, i, e - i); namen.Add(n);
                if (n.Contains('#')) namen.Add(System.Text.RegularExpressions.Regex.Replace(n, "#([0-9A-Fa-f]{2})", m => ((char)Convert.ToByte(m.Groups[1].Value, 16)).ToString()));
                i = e - 1;
            }
        }

        PdfDictionary Nur(PdfDictionary res, HashSet<string> namen)
        {
            var neu = new PdfDictionary(_d);
            foreach (var (art, v) in res.Elements)
            {
                if (Wert(v) is not PdfDictionary k) { neu.Elements[art] = v; continue; }
                var teil = new PdfDictionary(_d);
                foreach (var (name, x) in k.Elements) if (namen.Contains(name) || art == "/ColorSpace" && name.StartsWith("/Default", StringComparison.Ordinal)) teil.Elements[name] = x;
                if (teil.Elements.Count > 0 || art == "/Font") neu.Elements[art] = teil;
            }
            return neu;
        }
    }

    static readonly HashSet<string> Entpackbar = new(StringComparer.Ordinal) { "/FlateDecode", "/Fl", "/LZWDecode", "/LZW", "/ASCIIHexDecode", "/AHx", "/ASCII85Decode", "/A85" };

    /// <summary>Entpackter Datenstrom; null, wenn ein Filter nicht unterstützt ist oder die Daten kaputt sind. Leer ist ein gültiges Ergebnis (leere Seite, Leerzeichen einer gezeichneten Schrift).</summary>
    internal static byte[]? Entpackt(PdfDictionary d)
    {
        if (d.Stream is null) return [];
        List<PdfItem?> Liste(string k) => Wert(d.Elements[k]) switch { null or PdfNull => [], PdfArray a => [.. a.Elements.Select(Wert)], var x => [x] };
        var filter = Liste("/Filter"); var angaben = Liste("/DecodeParms"); var b = d.Stream.Value ?? [];
        try
        {
            for (var i = 0; i < filter.Count; i++) // einzeln statt über PDFsharp: das scheitert an DecodeParms[null]
            {
                var art = Wort(filter[i]) ?? "?"; var p = i < angaben.Count ? angaben[i] as PdfDictionary : null;
                if (art is "/RunLengthDecode" or "/RL") { if (Laufweiten(b) is not { } l) return null; b = l; }
                else if (art == "/Crypt") { if (Wort(p?.Elements["/Name"]) is not (null or "/Identity")) return null; } // Identity: nicht verschlüsselt
                else if (Entpackbar.Contains(art)) { if (LeerGepackt(b, art)) { b = []; continue; } if (art is "/ASCIIHexDecode" or "/AHx" && b.TakeWhile(x => x != '>').Any(x => x > 32 && !char.IsAsciiHexDigit((char)x))) return null; if (art is "/FlateDecode" or "/Fl" && ZuGross(b)) return null; b = PdfSharp.Pdf.Filters.Filtering.Decode(b, art, new PdfSharp.Pdf.Filters.FilterParms(p)); if (b is not { Length: > 0 }) return null; }
                else return null;
            }
            return b;
        }
        catch (Exception e) when (e is not OutOfMemoryException) { return null; }
    }

    /// <summary>Steht hier richtig gepackt „nichts“? PDFsharp liefert dafür dasselbe wie für kaputte Daten, deshalb wird es vorher erkannt.</summary>
    static bool LeerGepackt(byte[] b, string art)
    {
        if (b.All(x => x <= 32)) return true;
        var p = 0; int Bits(int n, bool hoch = false) { var v = 0; for (var i = 0; i < n; i++, p++) { if (p >= b.Length * 8) return -1; var bit = b[p >> 3] >> (hoch ? 7 - (p & 7) : p & 7) & 1; v = hoch ? v << 1 | bit : v | bit << i; } return v; }
        switch (art)
        {
            case "/ASCIIHexDecode" or "/AHx": return b.SkipWhile(x => x <= 32).First() == '>';
            case "/ASCII85Decode" or "/A85": return Encoding.Latin1.GetString([.. b.Where(x => x > 32)]) is "~>" or "<~~>";
            case "/LZWDecode" or "/LZW": var c = Bits(9, true); if (c == 256) c = Bits(9, true); return c == 257; // Anfang, Ende
            default: // RFC 1950/1951: Kopf, dann nur Blöcke ohne Inhalt
                if (b.Length < 2 || (b[0] & 15) != 8 || (b[0] << 8 | b[1]) % 31 != 0 || (b[1] & 32) != 0) return false;
                p = 16;
                while (true)
                {
                    int letzter = Bits(1), typ = Bits(2);
                    if (typ == 0) { p = p + 7 & ~7; if (Bits(16) != 0 || Bits(16) != 0xFFFF) return false; }
                    else if (typ == 1) { if (Bits(7) != 0) return false; }
                    else if (typ == 2) { using var z = new System.IO.Compression.ZLibStream(new MemoryStream(b), System.IO.Compression.CompressionMode.Decompress); return z.ReadByte() < 0 && b.AsSpan().TrimEnd("\r\n "u8).EndsWith((byte[])[0, 0, 0, 1]); } // eigene Tabellen: Ende und Prüfsumme von „nichts“
                    else return false;
                    if (letzter == 1) return true;
                }
        }
    }

    /// <summary>RunLengthDecode (ISO 32000, 7.4.5); null = beschädigt oder unsinnig groß.</summary>
    static byte[]? Laufweiten(byte[] b)
    {
        using var o = new MemoryStream();
        for (var i = 0; i < b.Length;)
        {
            int n = b[i++]; if (n == 128) return o.ToArray(); if (o.Length > 256 << 20) return null;
            if (n < 128) { if (i + n + 1 > b.Length) return null; o.Write(b, i, n + 1); i += n + 1; }
            else { if (i >= b.Length) return null; for (var k = 257 - n; k > 0; k--) o.WriteByte(b[i]); i++; }
        }
        return o.ToArray();
    }

    /// <summary>Ergäbe der Strom entpackt mehr als 256 MB? Vorher gezählt, damit eine präparierte Datei den Speicher nicht füllt.</summary>
    static bool ZuGross(byte[] b)
    {
        if (b.Length < 200_000) return false; // Deflate schafft höchstens das 1032-Fache
        var puffer = new byte[1 << 16]; long n = 0;
        try { using var z = new System.IO.Compression.ZLibStream(new MemoryStream(b, false), System.IO.Compression.CompressionMode.Decompress); for (int k; (k = z.Read(puffer)) > 0;) if ((n += k) > 256 << 20) return true; }
        catch (InvalidDataException) { } // beschädigt: das meldet das Entpacken selbst
        return false;
    }

    // ---------- Nachweis ----------

    /// <summary>Fingerabdrücke aller Datenströme, die nur über die genannten Seiten erreichbar sind (nicht über die übrigen) – nach <see cref="Seite"/> für alle übrigen.</summary>
    public static HashSet<string> NurDort(PdfDocument src, IReadOnlyCollection<int> seiten)
    {
        HashSet<string> Von(IEnumerable<int> s)
        {
            var r = new HashSet<string>(); var gesehen = new HashSet<PdfObject>(ReferenceEqualityComparer.Instance); var st = new Stack<PdfItem?>();
            foreach (var i in s) foreach (var k in new[] { "/Resources", "/Contents", "/Annots", "/Thumb" }) st.Push(src.Pages[i].Elements[k]);
            while (st.TryPop(out var x))
                if (Wert(x) is PdfDictionary d && gesehen.Add(d))
                {
                    if (d.Elements.GetName("/Type") is "/Page" or "/Pages" or "/Catalog") continue;
                    foreach (var f in Abdruecke(d)) r.Add(f);
                    foreach (var v in d.Elements.Values) st.Push(v);
                }
                else if (Wert(x) is PdfArray a && gesehen.Add(a)) foreach (var v in a.Elements) st.Push(v);
            return r;
        }
        var dort = Von(seiten); dort.ExceptWith(Von(Enumerable.Range(0, src.PageCount).Except(seiten)));
        return dort;
    }

    internal static IEnumerable<string> Abdruecke(PdfDictionary d)
    {
        if (d.Stream is not { } s || s.Value is not { Length: > 0 } roh) yield break;
        yield return Convert.ToHexString(SHA256.HashData(roh));
        if (Entpackt(d) is { Length: > 0 } b) yield return Convert.ToHexString(SHA256.HashData(b));
    }
}

/// <summary>Zeichenketten, die nur zu entfernten Seiten gehören – nach Ort getrennt, denn derselbe Text darf an anderer Stelle stehen.</summary>
public sealed record PdfWorte(IReadOnlySet<string> Felder, IReadOnlySet<string> Titel);

public static partial class PdfTools
{
    /// <summary>Zusammengestellte PDF schreiben und das Ergebnis selbst prüfen, bevor es unter seinem Namen erscheint: so viele Seitenobjekte wie sichtbare Seiten,
    /// keine Anmerkung oder Feld ohne Seite, keine ältere Fassung, kein Datenstrom aus <paramref name="verboten"/>, geschwärzte Seiten (<paramref name="nurBild"/>)
    /// bestehen nur aus einem Bild, und dann gibt es in der ganzen Datei weder Formular noch Lesezeichen, Anlagen, Skripte, benannte Ziele oder Angaben zur Datei. Schlägt eine Prüfung fehl, entsteht keine Datei.</summary>
    public static void SchreibenGeprueft(PdfDocument ziel, string output, IReadOnlyCollection<int> nurBild, IReadOnlySet<string>? verboten = null, PdfWorte? worte = null)
    {
        var seiten = ziel.PageCount;
        using var z = AtomicFile.Zwischen(output);
        Save(ziel, z.Path);
        if (Reste(z.Path, seiten, nurBild, verboten, worte) is { } was)
            throw new PdfNichtLesbarException($"„{Path.GetFileName(output)}“ wurde nicht gespeichert: Die Selbstprüfung hat im Ergebnis noch Reste gefunden ({was}). Es gibt keine Datei, das Original ist unverändert.");
        SafeFile.Move(z.Path, output);
    }

    /// <summary>Alles außer den Seiten übernehmen, Verluste nennen, prüfen und schreiben.</summary>
    static void Abschluss(PdfUebernahme um, PdfDocument ziel, string output, List<string>? verlust, IReadOnlyCollection<int>? nurBild = null, HashSet<string>? verboten = null)
    {
        um.Abschliessen(); if (verlust is not null) foreach (var v in um.Verlust) if (!verlust.Contains(v)) verlust.Add(v);
        verboten?.ExceptWith(um.Schriften); SchreibenGeprueft(ziel, output, nurBild ?? [], verboten, nurBild is { Count: > 0 } ? null : um.Entfallen());
    }

    /// <summary>Was in der Datei noch steht, obwohl es nicht dürfte; null = sauber.</summary>
    static string? Reste(string datei, int seiten, IReadOnlyCollection<int> nurBild, IReadOnlySet<string>? verboten, PdfWorte? worte)
    {
        using var d = OpenImport(datei);
        if (d.PageCount != seiten) return "falsche Seitenzahl";
        var alle = d.Internals.GetAllObjects(); var sichtbar = new HashSet<PdfObject>(ReferenceEqualityComparer.Instance); var ids = new HashSet<PdfObjectID>(); var n = 0;
        foreach (var p in d.Pages.Cast<PdfPage>())
        {
            ids.Add(p.Reference!.ObjectID);
            if (PdfUebernahme.Wert(p.Elements["/Annots"]) is not PdfArray a) continue;
            foreach (var e in a.Elements) // mit einer sichtbaren Anmerkung sind auch die Formularfelder darüber erlaubt
                for (var o = PdfUebernahme.Wert(e) as PdfObject; o is not null && sichtbar.Add(o);) o = PdfUebernahme.Wert((o as PdfDictionary)?.Elements["/Parent"]) as PdfObject;
        }
        foreach (var o in alle.OfType<PdfDictionary>())
        {
            var art = o.Elements.GetName("/Type");
            if (art == "/Page") { n++; if (!ids.Contains(o.Reference!.ObjectID)) return "eine unsichtbare Seite"; }
            else if (PdfUebernahme.IstAnmerkung(o) && !sichtbar.Contains(o)) return "eine Anmerkung oder ein Formularfeld ohne Seite";
            if (verboten is { Count: > 0 } && PdfUebernahme.Abdruecke(o).Any(verboten.Contains)) return "Inhalt einer entfernten Stelle";
        }
        if (n != ids.Count) return "unsichtbare Seiten";
        if (worte is not null)
        {
            foreach (var o in alle.OfType<PdfDictionary>()) if ((o.Elements.ContainsKey("/T") || o.Elements.ContainsKey("/FT") || o.Elements.GetName("/Subtype") == "/Widget") && PdfUebernahme.Feldworte(o).Any(worte.Felder.Contains)) return "Angaben eines entfernten Formularfelds";
            if (PdfUebernahme.TitelVon(d).Any(x => worte.Titel.Contains(x.Titel))) return "Titel eines entfernten Lesezeichens";
        }
        if (nurBild.Count > 0 && PdfUebernahme.NichtGeschwaerzt(d) is { } rest) return rest;
        foreach (var i in nurBild)
        {
            var p = d.Pages[i]; var res = PdfUebernahme.Wert(p.Elements["/Resources"]) as PdfDictionary;
            if (p.Elements.ContainsKey("/Annots") || p.Elements.ContainsKey("/Thumb") || p.Elements.ContainsKey("/Metadata") || res is null || res.Elements.ContainsKey("/Font")) return "Text auf einer geschwärzten Seite";
            if (PdfUebernahme.Wert(res.Elements["/XObject"]) is not PdfDictionary { Elements.Count: 1 } x || x.Elements.Values.Any(v => (PdfUebernahme.Wert(v) as PdfDictionary)?.Elements.GetName("/Subtype") != "/Image")) return "mehr als das Bild auf einer geschwärzten Seite";
        }
        var roh = File.ReadAllBytes(datei).AsSpan(); // eine einzige Fassung: genau ein Querverweis am Ende
        return roh.IndexOf("startxref"u8) != roh.LastIndexOf("startxref"u8) && roh.IndexOf("/Prev "u8) >= 0 ? "eine ältere Fassung" : null;
    }
}
