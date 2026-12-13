using System.Globalization;
using System.IO.Compression;
using System.Text;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.IO;

namespace Trendo.Core.Sys;

/// <summary>Eine PDF lässt sich nicht sicher lesen (beschädigt, präpariert, nicht unterstützte Verschlüsselung). Die Meldung ist für Menschen geschrieben und nennt die Datei.</summary>
public sealed class PdfNichtLesbarException(string message, Exception? inner = null) : InvalidOperationException(message, inner);

/// <summary>T-0832: einziger Weg, eine fremde PDF mit PDFsharp zu öffnen. PDFsharp folgt Verweisen ungeprüft – ein Kreis im Seitenbaum oder sehr tiefe
/// Verschachtelung beendet das ganze Programm (Stapelüberlauf, nicht abfangbar), ein Kreis in /Prev hängt es auf. Darum wird die Datei vorher selbst gelesen:
/// Verschachtelung, Querverweis-Kette, Objektströme und Längenangaben aus den Bytes, danach Seitenbaum und Formularfelder im geladenen Modell,
/// noch bevor PDFsharp sie durchläuft. Außerdem: Verschlüsselung, die (wie bei MuPDF) direkt im Trailer steht, übersieht PDFsharp – sie wird als eigenes
/// Objekt angehängt (nur im Speicher), damit PDFsharp sie anwendet.</summary>
public static class PdfOeffner
{
    const int MaxTiefe = 100, MaxBaum = 64, MaxSeiten = 100_000, MaxFassungen = 5_000, MaxFelder = 100_000;
    const long MaxEntpackt = 256L << 20;

    public static PdfDocument Open(string path, PdfDocumentOpenMode mode, string? password = null)
    {
        var len = new FileInfo(path).Length; // wirft FileNotFoundException mit Pfad, wenn die Datei fehlt
        if (len > int.MaxValue - 4096) throw new PdfNichtLesbarException($"„{Path.GetFileName(path)}“ ist mit mehr als 2 GB zu groß.");
        return Open(File.ReadAllBytes(path), Path.GetFileName(path), mode, password);
    }

    /// <summary>Bild für PDFsharp laden. <c>XImage</c> behandelt eine Datei mit PDF-Kennung als PDF, auch wenn sie „logo.png“ heißt, und liest sie ungeprüft
    /// ein – eine präparierte Datei hätte so Trendo beendet (T-0832). Hier sind nur echte Bilder erlaubt.</summary>
    public static PdfSharp.Drawing.XImage Bild(string path)
    {
        byte[]? ohne; using (var f = File.OpenRead(path)) ohne = NurBild(f, Path.GetFileName(path));
        return ohne is null ? PdfSharp.Drawing.XImage.FromFile(path) : PdfSharp.Drawing.XImage.FromStream(new MemoryStream(ohne, 0, ohne.Length, false, true));
    }

    /// <inheritdoc cref="Bild(string)"/>
    public static PdfSharp.Drawing.XImage Bild(Stream stream) { var p = stream.Position; var ohne = NurBild(stream, "Bild"); stream.Position = p; return PdfSharp.Drawing.XImage.FromStream(ohne is null ? stream : new MemoryStream(ohne, 0, ohne.Length, false, true)); }

    /// <summary>null = unbedenklich. Ein echtes Foto darf „%PDF“ in einem Kommentar tragen: dann kommt es ohne diese Begleitangaben zurück.</summary>
    static byte[]? NurBild(Stream s, string name)
    {
        var anfang = s.Position; var kopf = new byte[2048]; var n = s.ReadAtLeast(kopf, kopf.Length, false);
        if (kopf.AsSpan(0, n).IndexOf("%PDF"u8) < 0) return null;
        var png = kopf.AsSpan(0, n).StartsWith((ReadOnlySpan<byte>)[0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10]);
        if ((png || kopf[0] == 0xFF && kopf[1] == 0xD8) && s.Length - anfang <= 512 << 20)
        {
            s.Position = anfang; var b = new byte[s.Length - anfang]; s.ReadExactly(b);
            if ((png ? PngOhneText(b) : JpegOhneText(b)) is { } r && r.AsSpan(0, Math.Min(2048, r.Length)).IndexOf("%PDF"u8) < 0) return r;
        }
        throw new PdfNichtLesbarException($"„{name}“ ist kein Bild, sondern eine PDF-Datei.");
    }

    /// <summary>JPEG ohne Kommentare und Begleitangaben (EXIF, XMP …); Farbprofil und Farbangaben bleiben.</summary>
    static byte[]? JpegOhneText(byte[] b)
    {
        using var o = new MemoryStream(); o.Write(b, 0, 2);
        for (var i = 2; i + 4 <= b.Length;)
        {
            if (b[i] != 0xFF) return null; var art = b[i + 1]; if (art == 0xFF) { i++; continue; }
            if (art == 0xDA) { o.Write(b, i, b.Length - i); return o.ToArray(); }
            var l = 2 + (b[i + 2] << 8 | b[i + 3]); if (i + l > b.Length) return null;
            if (art is not (0xE1 or (>= 0xE3 and <= 0xED) or 0xEF or 0xFE)) o.Write(b, i, l);
            i += l;
        }
        return null;
    }

    /// <summary>PNG ohne Textblöcke.</summary>
    static byte[]? PngOhneText(byte[] b)
    {
        using var o = new MemoryStream(); o.Write(b, 0, 8);
        for (var i = 8; i + 12 <= b.Length;)
        {
            var l = 12L + System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(i)); if (i + l > b.Length) return null;
            if (System.Text.Encoding.ASCII.GetString(b, i + 4, 4) is not ("tEXt" or "iTXt" or "zTXt" or "eXIf")) o.Write(b, i, (int)l);
            i += (int)l;
        }
        return o.ToArray();
    }

    /// <summary>Öffnen aus dem Speicher. Falsches oder fehlendes Passwort: <see cref="PdfReaderException"/> wie bisher; alles andere: <see cref="PdfNichtLesbarException"/>.</summary>
    public static PdfDocument Open(byte[] pdf, string name, PdfDocumentOpenMode mode, string? password = null)
    {
        var b = new Vorpruefung(pdf, name); var bytes = b.Pruefen();
        PdfDocument Lesen(PdfDocumentOpenMode m)
        {
            PdfDocument D() => password is null ? PdfReader.Open(new MemoryStream(bytes, false), m) : PdfReader.Open(new MemoryStream(bytes, false), password, m);
            if (!b.VersteckteObjekte) return D();
            // Verschlüsselte Objektströme lassen sich vorher nicht entpacken: mit großem Stapel lesen, danach die Tiefe im Modell prüfen
            PdfDocument? d = null; System.Runtime.ExceptionServices.ExceptionDispatchInfo? f = null;
            var t = new Thread(() => { try { d = D(); } catch (Exception e) { f = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e); } }, 256 << 20) { IsBackground = true, Name = "PDF lesen" };
            t.Start(); t.Join(); f?.Throw(); return d!;
        }
        var offen = false;
        try
        {
            // „Import“ lässt den Seitenbaum unberührt – so kann das Modell geprüft werden, bevor PDFsharp ihn (rekursiv) einebnet
            var d = Lesen(PdfDocumentOpenMode.Import);
            try
            {
                ModellPruefen(d, name, b.VersteckteObjekte);
                if (mode == PdfDocumentOpenMode.Import) { _ = d.PageCount; d.Tag = name; var r = d; d = null; return r; }
            }
            finally { d?.Dispose(); }
            offen = true; return Lesen(mode);
        }
        // T-0829e2 (W4): genau sagen, welches Passwort fehlt – das Öffnen-Passwort erlaubt nur das Lesen
        catch (PdfReaderException e) when (IstPasswort(e))
        {
            throw new PdfReaderException(offen
                ? $"„{name}“ lässt sich {(password is null ? "ohne Passwort" : "mit diesem Passwort")} nur lesen. Zum Ändern und zum Entfernen des Schutzes ist das Besitzer-Passwort nötig (auch Rechte- oder Master-Passwort genannt). Es kann anders lauten als das Passwort zum Öffnen."
                : password is null ? $"„{name}“ ist mit einem Passwort geschützt." : $"Das Passwort für „{name}“ stimmt nicht.", e);
        }
        catch (PdfNichtLesbarException) { throw; }
        catch (Exception e) when (e is not OutOfMemoryException) { throw new PdfNichtLesbarException($"„{name}“ ist beschädigt oder keine gültige PDF-Datei.", e); }
    }

    public static bool IstPasswort(PdfReaderException e) => e.Message.Contains("password", StringComparison.OrdinalIgnoreCase) || e.Message.Contains("Passwort", StringComparison.OrdinalIgnoreCase);

    /// <summary>Ist die Datei verschlüsselt (Trailer mit /Encrypt, auch direkt eingetragen)?</summary>
    public static bool Verschluesselt(string path) { var v = new Vorpruefung(File.ReadAllBytes(path), Path.GetFileName(path)); v.Pruefen(); return v.Geschuetzt; }

    static PdfItem? Ziel(PdfItem? i) => i is PdfReference r ? r.Value : i;

    /// <summary>Seitenbaum und Formularfelder: kein Kreis, begrenzte Tiefe und Anzahl – nicht rekursiv gelesen.</summary>
    static void ModellPruefen(PdfDocument d, string name, bool tiefePruefen)
    {
        PdfNichtLesbarException Nein(string was) => new($"„{name}“ ist beschädigt oder absichtlich so gebaut, dass Programme abstürzen ({was}). Trendo öffnet diese PDF nicht.");
        if (tiefePruefen)
        {
            var st = new Stack<(PdfItem Was, int Tiefe)>(d.Internals.GetAllObjects().Select(o => ((PdfItem)o, 0)));
            while (st.TryPop(out var x))
            {
                if (x.Tiefe > MaxTiefe) throw Nein("zu tief verschachtelt");
                if (x.Was is PdfDictionary w) { foreach (var v in w.Elements.Values) if (v is PdfDictionary or PdfArray) st.Push((v, x.Tiefe + 1)); }
                else if (x.Was is PdfArray a) foreach (var v in a.Elements) if (v is PdfDictionary or PdfArray) st.Push((v, x.Tiefe + 1));
            }
        }
        var kat = d.Internals.Catalog;
        var wurzel = Ziel(kat.Elements["/Pages"]) as PdfDictionary ?? throw Nein("kein Seitenbaum");
        Baum([wurzel], "/Kids", MaxSeiten, "Seitenbaum", pflicht: true);
        if (Ziel(kat.Elements["/AcroForm"]) is PdfDictionary form && Ziel(form.Elements["/Fields"]) is PdfArray felder)
        {
            var alle = Baum([.. felder.Elements.Select(e => Ziel(e) as PdfDictionary).OfType<PdfDictionary>()], "/Kids", MaxFelder, "Formularfelder", pflicht: false);
            foreach (var f in alle)
            {
                var t = 0; // Namen und geerbte Werte liest PDFsharp über /Parent nach oben
                for (var o = f; o is not null; o = Ziel(o.Elements["/Parent"]) as PdfDictionary) if (++t > MaxBaum) throw Nein("Formularfelder im Kreis");
            }
        }

        List<PdfDictionary> Baum(List<PdfDictionary> start, string kinder, int max, string was, bool pflicht)
        {
            var alle = new List<PdfDictionary>(); var weg = new HashSet<PdfDictionary>(ReferenceEqualityComparer.Instance);
            var st = new Stack<(PdfDictionary K, bool Ende)>(start.AsEnumerable().Reverse().Select(k => (k, false)));
            while (st.TryPop(out var x))
            {
                if (x.Ende) { weg.Remove(x.K); continue; }
                if (!weg.Add(x.K)) throw Nein(was + " im Kreis");
                if (weg.Count > MaxBaum) throw Nein(was + " zu tief");
                alle.Add(x.K); if (alle.Count > max) throw Nein(was + " zu groß");
                st.Push((x.K, true));
                if (x.K.Elements.GetName("/Type") == "/Page") continue;
                var kids = Ziel(x.K.Elements[kinder]);
                if (kids is null) { if (pflicht && x.K.Elements.GetName("/Type") == "/Pages") throw Nein(was + " ohne Seiten"); continue; }
                if (kids is not PdfArray a) throw Nein(was);
                foreach (var e in a.Elements)
                {
                    if (Ziel(e) is PdfDictionary k && (!pflicht || e is PdfReference)) st.Push((k, false));
                    else if (pflicht) throw Nein(was + " mit fehlender Seite");
                }
            }
            return alle;
        }
    }

    // ---------- Vorprüfung auf den Bytes ----------

    /// <summary>Ein gelesener Wert mit seiner Lage in den Bytes. <c>W</c>: Dictionary, List, Verweis (Nummer), long, string (Name mit „/“) oder null (übrige).</summary>
    sealed record Wert(object? W, int Von, int Bis);
    readonly record struct Verweis(int Nr);
    sealed class Zeichen(byte[] b, int pos, int ende) { public readonly byte[] B = b; public int P = pos; public readonly int Ende = ende; }

    sealed class Vorpruefung(byte[] pdf, string name)
    {
        long _gelesen, _entpackt;
        public bool Geschuetzt { get; private set; }
        /// <summary>Verschlüsselt und mit Objektströmen: deren Inhalt ist hier nicht prüfbar.</summary>
        public bool VersteckteObjekte { get; private set; }

        PdfNichtLesbarException Nein(string was) => new($"„{name}“ ist beschädigt oder absichtlich so gebaut, dass Programme abstürzen ({was}). Trendo öffnet diese PDF nicht.");

        public byte[] Pruefen()
        {
            if (pdf.Length < 32 || pdf.AsSpan(0, Math.Min(1024, pdf.Length)).IndexOf("%PDF-"u8) < 0) throw new PdfNichtLesbarException($"„{name}“ ist leer oder keine lesbare PDF-Datei.");
            var ketten = Kette(); Wert? direkt = null;
            for (var i = 0; i < ketten.Count; i++)
                if (Feld(ketten[i], "/Encrypt") is { } e && e.W is Verweis or Dictionary<string, Wert>)
                {
                    Geschuetzt = true;
                    if (e.W is Dictionary<string, Wert> && i == 0) direkt = e;
                    else if (i > 0 && Feld(ketten[0], "/Encrypt") is not { W: Verweis or Dictionary<string, Wert> }) throw new PdfNichtLesbarException($"„{name}“ ist auf eine Art verschlüsselt, die Trendo nicht sicher lesen kann. Bitte die PDF in dem Programm, das sie geschützt hat, ohne Passwort speichern.");
                }
            Objekte();
            return direkt is null ? pdf : MitVerweis(ketten[0], direkt);
        }

        static Wert? Feld(Wert? w, string k) => w?.W is Dictionary<string, Wert> d && d.TryGetValue(k, out var v) ? v : null;

        /// <summary>Querverweis-Kette ab „startxref“ rückwärts; jede Stelle höchstens einmal.</summary>
        List<Wert> Kette()
        {
            var r = new List<Wert>(); var sx = pdf.AsSpan().LastIndexOf("startxref"u8); if (sx < 0) return r;
            var z = new Zeichen(pdf, sx + 9, pdf.Length); var besucht = new HashSet<long>();
            for (var ort = Lies(z, 0)?.W as long?; ort is > 0 && ort < pdf.Length;)
            {
                if (!besucht.Add(ort.Value)) throw Nein("Querverweise im Kreis");
                if (r.Count >= MaxFassungen) throw Nein("zu viele Fassungen");
                z = new Zeichen(pdf, (int)ort.Value, pdf.Length); Leer(z); Wert? t;
                if (pdf.AsSpan(z.P).StartsWith("xref"u8))
                {
                    var i = pdf.AsSpan(z.P).IndexOf("trailer"u8); if (i < 0) break;
                    z.P += i + 7; t = Lies(z, 0);
                }
                else { var nr = Lies(z, 0); if (nr?.W is not long) break; Lies(z, 0); Wort(z); t = Lies(z, 0); }
                if (t?.W is not Dictionary<string, Wert>) break;
                r.Add(t); ort = Feld(t, "/Prev")?.W as long?;
            }
            return r;
        }

        /// <summary>Jede Stelle, an der „obj“ oder „trailer“ steht, so lesen, wie PDFsharp es täte (auch versteckte oder überlappende): Tiefe begrenzt,
        /// Gesamtarbeit begrenzt. Dazu Objektströme entpacken und Längenangaben prüfen.</summary>
        void Objekte()
        {
            var laengen = new List<int>(); var stroeme = new HashSet<int>();
            for (var p = 0; ;)
            {
                var i = pdf.AsSpan(p).IndexOf("trailer"u8); if (i < 0) break;
                p += i + 7; Lies(new Zeichen(pdf, p, pdf.Length), 0);
            }
            for (var p = 0; ;)
            {
                var i = pdf.AsSpan(p).IndexOf("obj"u8); if (i < 0) break;
                var an = p + i; p = an + 3;
                if (an > 0 && Buchstabe(pdf[an - 1])) continue; // endobj
                var z = new Zeichen(pdf, p, pdf.Length); var w = Lies(z, 0);
                if (w?.W is not Dictionary<string, Wert> d) continue;
                Leer(z); if (!pdf.AsSpan(z.P).StartsWith("stream"u8)) continue;
                z.P += 6; if (z.P < pdf.Length && pdf[z.P] == 13) z.P++; if (z.P < pdf.Length && pdf[z.P] == 10) z.P++;
                if (Nummer(an) is { } nr) stroeme.Add(nr);
                if (Feld(w, "/Length")?.W is Verweis l) laengen.Add(l.Nr);
                if (d.ContainsKey("/First") && d.ContainsKey("/N") || Feld(w, "/Type")?.W as string == "/ObjStm") Objektstrom(w, z.P);
            }
            if (laengen.Any(stroeme.Contains)) throw Nein("Längenangaben im Kreis");
        }

        void Objektstrom(Wert kopf, int ab)
        {
            if (Geschuetzt) { VersteckteObjekte = true; return; }
            var f = Feld(kopf, "/Filter")?.W; if (f is List<Wert> l) f = l.Count switch { 0 => null, 1 => l[0].W, _ => "?" };
            byte[] inhalt;
            if (f is null) inhalt = pdf[ab..];
            else if (f is "/FlateDecode" or "/Fl")
            {
                var o = new MemoryStream(); var puffer = new byte[81920];
                try
                {
                    using var s = new ZLibStream(new MemoryStream(pdf, ab, pdf.Length - ab, false), CompressionMode.Decompress);
                    for (int n; (n = s.Read(puffer)) > 0;) { if ((_entpackt += n) > MaxEntpackt) throw Nein("gepackte Objekte zu groß"); o.Write(puffer, 0, n); }
                }
                catch (InvalidDataException) { /* was bis hier lesbar war, wird geprüft */ }
                inhalt = o.ToArray();
            }
            else throw Nein("unbekannt gepackte Objekte");
            var erste = Feld(kopf, "/First")?.W as long? ?? 0; var z = new Zeichen(inhalt, 0, inhalt.Length);
            for (var n = Math.Min(Feld(kopf, "/N")?.W as long? ?? 0, inhalt.Length); n > 0; n--)
            {
                if (Lies(z, 0)?.W is not long || Lies(z, 0)?.W is not long lage) break;
                var an = erste + lage; if (an >= 0 && an < inhalt.Length) Lies(new Zeichen(inhalt, (int)an, inhalt.Length), 0);
            }
        }

        /// <summary>Nummer des Objekts, dessen „obj“ bei <paramref name="an"/> steht („12 0 obj“).</summary>
        int? Nummer(int an)
        {
            int Zurueck(ref int p) { while (p > 0 && IstLeer(pdf[p - 1])) p--; var e = p; while (p > 0 && e - p < 10 && pdf[p - 1] is >= 48 and <= 57) p--; return e > p && int.TryParse(Encoding.ASCII.GetString(pdf, p, e - p), out var n) ? n : -1; }
            var q = an; return Zurueck(ref q) >= 0 && Zurueck(ref q) is >= 0 and var nr ? nr : null;
        }

        /// <summary>Verschlüsselung aus dem Trailer als eigenes Objekt anhängen; neuer Querverweis-Abschnitt mit /Prev (PDF 1.7, 7.5.6) – nur im Speicher.</summary>
        byte[] MitVerweis(Wert trailer, Wert enc)
        {
            var l = Encoding.Latin1; string Roh(string k) => Feld(trailer, k) is { } w ? k + " " + l.GetString(pdf, w.Von, w.Bis - w.Von) : "";
            var alt = Lies(new Zeichen(pdf, pdf.AsSpan().LastIndexOf("startxref"u8) + 9, pdf.Length), 0)?.W as long? ?? 0;
            var nr = Math.Max(Feld(trailer, "/Size")?.W as long? ?? 0, 1); if (nr > 8_388_607) throw Nein("Objektnummern");
            while (pdf.AsSpan().IndexOf(l.GetBytes($"\n{nr} 0 obj")) >= 0) nr++;
            using var ms = new MemoryStream(); void W(string s) => ms.Write(l.GetBytes(s));
            ms.Write(pdf); W("\n"); var an = ms.Position; W($"{nr} 0 obj\n"); ms.Write(pdf, enc.Von, enc.Bis - enc.Von); W("\nendobj\n"); var x = ms.Position;
            W(string.Create(CultureInfo.InvariantCulture, $"xref\n{nr} 1\n{an:0000000000} 00000 n \ntrailer\n<</Size {nr + 1}{Roh("/Root")}{Roh("/Info")}{Roh("/ID")}/Encrypt {nr} 0 R/Prev {alt}>>\nstartxref\n{x}\n%%EOF\n"));
            return ms.ToArray();
        }

        // ---------- kleiner PDF-Leser ----------

        static bool IstLeer(byte c) => c is 0 or 9 or 10 or 12 or 13 or 32;
        static bool Trenner(byte c) => c is (byte)'(' or (byte)')' or (byte)'<' or (byte)'>' or (byte)'[' or (byte)']' or (byte)'{' or (byte)'}' or (byte)'/' or (byte)'%';
        static bool Buchstabe(byte c) => c is >= 65 and <= 90 or >= 97 and <= 122;

        static void Leer(Zeichen z)
        {
            while (z.P < z.Ende)
            {
                if (IstLeer(z.B[z.P])) z.P++;
                else if (z.B[z.P] == '%') while (z.P < z.Ende && z.B[z.P] is not (10 or 13)) z.P++;
                else break;
            }
        }

        static string Wort(Zeichen z)
        {
            Leer(z); var an = z.P; while (z.P < z.Ende && !IstLeer(z.B[z.P]) && !Trenner(z.B[z.P])) z.P++;
            return z.P - an > 64 ? "?" : Encoding.Latin1.GetString(z.B, an, z.P - an);
        }

        /// <summary>Den nächsten Wert lesen; null = hier steht kein Wert (Ende, Fremdes). Tiefer als <see cref="MaxTiefe"/> → abgelehnt.</summary>
        Wert? Lies(Zeichen z, int tiefe)
        {
            if (tiefe > MaxTiefe) throw Nein("zu tief verschachtelt");
            Leer(z); if (z.P >= z.Ende) return null;
            var von = z.P; var c = z.B[z.P];
            try
            {
                switch (c)
                {
                    case (byte)'/':
                        z.P++; var n = Wort(z);
                        return new("/" + (n.Contains('#') ? Entziffern(n) : n), von, z.P);
                    case (byte)'(':
                        for (var k = 0; z.P < z.Ende; z.P++)
                        {
                            var s = z.B[z.P]; if (s == '\\') { z.P++; continue; }
                            if (s == '(') k++; else if (s == ')' && --k == 0) { z.P++; break; }
                        }
                        z.P = Math.Min(z.P, z.Ende); return new(null, von, z.P);
                    case (byte)'<' when z.P + 1 < z.Ende && z.B[z.P + 1] == '<':
                        {
                            z.P += 2; var d = new Dictionary<string, Wert>(StringComparer.Ordinal);
                            while (true)
                            {
                                Leer(z); if (z.P >= z.Ende) return null;
                                if (z.B[z.P] == '>') { z.P = Math.Min(z.Ende, z.P + 2); return new(d, von, z.P); }
                                if (Lies(z, tiefe + 1) is not { W: string key }) return null;
                                Leer(z); if (z.P < z.Ende && z.B[z.P] == '>') continue;
                                if (Lies(z, tiefe + 1) is not { } v) return null;
                                d.TryAdd(key, v);
                            }
                        }
                    case (byte)'<':
                        while (z.P < z.Ende && z.B[z.P] != '>') z.P++;
                        z.P = Math.Min(z.Ende, z.P + 1); return new(null, von, z.P);
                    case (byte)'[':
                        {
                            z.P++; var a = new List<Wert>();
                            while (true)
                            {
                                Leer(z); if (z.P >= z.Ende) return null;
                                if (z.B[z.P] == ']') { z.P++; return new(a, von, z.P); }
                                if (Lies(z, tiefe + 1) is not { } v) return null;
                                a.Add(v);
                            }
                        }
                    case (byte)')' or (byte)'>' or (byte)']' or (byte)'{' or (byte)'}': return null;
                }
                var w = Wort(z); if (w is "endobj" or "stream" or "endstream" or "obj" or "xref" or "startxref" or "") return null;
                if (!long.TryParse(w, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var zahl)) return new(null, von, z.P);
                if (zahl is >= 0 and <= int.MaxValue) // „12 0 R“?
                {
                    var merk = z.P; Leer(z); var g = z.P; while (z.P < z.Ende && z.P - g < 6 && z.B[z.P] is >= 48 and <= 57) z.P++;
                    if (z.P > g) { Leer(z); if (z.P < z.Ende && z.B[z.P] == 'R' && (z.P + 1 >= z.Ende || IstLeer(z.B[z.P + 1]) || Trenner(z.B[z.P + 1]))) { z.P++; return new(new Verweis((int)zahl), von, z.P); } }
                    z.P = merk;
                }
                return new(zahl, von, z.P);
            }
            finally
            {
                // jeder Byte-Bereich zählt einmal je Einstieg – überlappende Objekte können die Arbeit nicht beliebig vervielfachen
                if (tiefe == 0 && (_gelesen += z.P - von) > 8L * pdf.Length + 8 * _entpackt + (1 << 20)) throw Nein("überlappende Objekte");
            }
        }

        static string Entziffern(string n)
        {
            var sb = new StringBuilder();
            for (var i = 0; i < n.Length; i++)
                if (n[i] == '#' && i + 2 < n.Length && byte.TryParse(n.AsSpan(i + 1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b)) { sb.Append((char)b); i += 2; } else sb.Append(n[i]);
            return sb.ToString();
        }
    }
}
