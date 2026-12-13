using System.Text;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;

namespace Trendo.Core.Sys;

/// <summary>T-0832b: Beim Schwärzen kommt nur mit, was auf den Seiten zu sehen ist. Formularfelder hängen über Namen, Werte, Vorgaben und Elternknoten quer durch das Dokument zusammen;
/// statt einzeln zu prüfen, was davon zur geschwärzten Stelle gehört, wird ihr Aussehen fester Seiteninhalt und das Formular entfällt ganz – ebenso Lesezeichen, Anlagen, Skripte,
/// benannte Ziele und alle Angaben zur Datei.</summary>
sealed partial class PdfUebernahme
{
    int _ohneAussehen;

    /// <summary>Die Datei, aus der geschwärzt wird – auch wenn keine ihrer Seiten unverändert bleibt.</summary>
    public void Quelldatei(PdfDocument d) => _folge.Add((d, 0));
    /// <summary>Geschwärzte Seite, die nur noch ein Bild ist: Links von anderen Seiten springen weiter dorthin.</summary>
    public void Bildseite(PdfDocument d, int i, PdfPage neu) => _erste.TryAdd((d, i), neu);

    sealed partial class Quelle
    {
        /// <summary>Gab es Filme, Töne oder 3D-Modelle auf einer Seite? Beim Schwärzen bleibt davon nur das Vorschaubild.</summary>
        public bool Medien;

        /// <summary>Anmerkung auf das Sichtbare beschränken: von einem Feld bleibt nur Lage und gezeigtes Aussehen, Verstecktes und Dateianhänge werden zur leeren Hülle, Skripte entfallen.</summary>
        void Schlicht(PdfDictionary a)
        {
            var e = a.Elements; var art = e.GetName("/Subtype"); var feld = art == "/Widget" || e.ContainsKey("/FT"); var versteckt = (e.GetInteger("/F") & (2 | 32)) != 0 || EbeneAus(e["/OC"]); // Hidden, NoView, ausgeblendete Ebene
            var medium = art is "/RichMedia" or "/Screen" or "/Movie" or "/Sound" or "/3D"; if (medium && !versteckt) Medien = true;
            if (feld || medium || art is "/FileAttachment" or "/Popup" || versteckt)
            {
                PdfItem? bild = null;
                if (!versteckt && Wert((Wert(e["/AP"]) as PdfDictionary)?.Elements["/N"]) is PdfDictionary n) // bei Ankreuz- und Optionsfeldern gilt nur der gezeigte Zustand
                    bild = n.Stream is not null ? ((PdfDictionary)Wert(e["/AP"])!).Elements["/N"] : Wert(e["/AS"]) is PdfName z && Wert(n.Elements[z.Value]) is PdfDictionary { Stream: not null } ? n.Elements[z.Value] : null;
                var leer = feld && bild is null && !versteckt && Ausgefuellt(a);
                foreach (var k in e.Keys.ToList()) if (k is not "/Rect") e.Remove(k);
                e["/Subtype"] = new PdfName("/Widget"); if (leer) e["/TrLeer"] = new PdfBoolean(true);
                if (bild is not null) { var ap = new PdfDictionary(a.Owner); ap.Elements["/N"] = bild; e["/AP"] = ap; }
                return;
            }
            e.Remove("/AA"); e.Remove("/Popup"); e.Remove("/RC"); if (Wert(e["/A"]) is PdfDictionary akt && akt.Elements.GetName("/S") is not ("/URI" or "/GoTo")) e.Remove("/A");
            if (Wert(e["/A"]) is PdfDictionary weiter) weiter.Elements.Remove("/Next");
        }

        /// <summary>Trägt das Feld (selbst oder von einem Knoten darüber) einen Wert, den man sehen müsste?</summary>
        static bool Ausgefuellt(PdfDictionary w)
        {
            var o = w; for (var t = 0; t < 64 && o is not null; t++, o = Wert(o.Elements["/Parent"]) as PdfDictionary)
                if (Wert(o.Elements["/V"]) is { } v) return v switch { PdfName n => n.Value is not ("/Off" or "/"), PdfNull => false, PdfArray a => a.Elements.Count > 0, PdfDictionary => true, _ => Wort(v) is { Length: > 0 } };
            return false;
        }

        HashSet<PdfObject>? _aus;
        /// <summary>Gehört das Feld zu einer Ebene, die beim Öffnen ausgeblendet ist?</summary>
        bool EbeneAus(PdfItem? oc)
        {
            if (Wert(oc) is not PdfDictionary e) return false;
            if (_aus is null)
            {
                _aus = new(ReferenceEqualityComparer.Instance); var p = Wert(_d.Internals.Catalog.Elements["/OCProperties"]) as PdfDictionary; var d = Wert(p?.Elements["/D"]) as PdfDictionary;
                if (Wert(d?.Elements["/BaseState"]) is PdfName { Value: "/OFF" }) Nehmen(p?.Elements["/OCGs"], true);
                Nehmen(d?.Elements["/ON"], false); Nehmen(d?.Elements["/OFF"], true);
            }
            return Aus(e) || (Wert(e.Elements["/OCGs"]) switch { PdfArray a => a.Elements.Select(Wert).OfType<PdfObject>().Any(Aus), PdfDictionary x => Aus(x), _ => false });
            bool Aus(PdfObject x) => _aus!.Contains(x) || x is PdfDictionary g && Wert((Wert((Wert(g.Elements["/Usage"]) as PdfDictionary)?.Elements["/View"]) as PdfDictionary)?.Elements["/ViewState"]) is PdfName { Value: "/OFF" }; // gilt beim Ansehen auch so
            void Nehmen(PdfItem? l, bool aus) { if (Wert(l) is PdfArray a) foreach (var x in a.Elements.Select(Wert).OfType<PdfObject>()) if (aus) _aus!.Add(x); else _aus!.Remove(x); }
        }
    }

    static double[]? Zahlen(PdfItem? i, int n)
    {
        double[]? z = Wert(i) switch { PdfArray a when a.Elements.Count == n => [.. a.Elements.Select(Zahl)], PdfRectangle r when n == 4 => [r.X1, r.Y1, r.X2, r.Y2], _ => null };
        return z is not null && z.All(double.IsFinite) ? z : null;
    }
    static double Zahl(PdfItem? i) => Wert(i) switch { PdfInteger n => n.Value, PdfReal n => n.Value, PdfIntegerObject n => n.Value, PdfRealObject n => n.Value, _ => double.NaN };

    /// <summary>Aussehen der Felder in den Seiteninhalt übernehmen (ISO 32000, 12.5.5: BBox mal Matrix auf das Rechteck abbilden) und die Anmerkungen entfernen.</summary>
    void Festschreiben(PdfPage seite)
    {
        if (Wert(seite.Elements["/Annots"]) is not PdfArray annots) return;
        var sb = new StringBuilder(); var bleibt = new List<PdfItem>(); var formen = new List<(string Name, PdfDictionary Form)>();
        foreach (var e in annots.Elements.ToList())
        {
            if (Wert(e) is not PdfDictionary a) continue;
            if (a.Elements.GetName("/Subtype") != "/Widget") { bleibt.Add(e); continue; }
            if (a.Elements.ContainsKey("/TrLeer")) _ohneAussehen++;
            if (Wert((Wert(a.Elements["/AP"]) as PdfDictionary)?.Elements["/N"]) is not PdfDictionary { Stream: not null, Reference: not null } form || Zahlen(a.Elements["/Rect"], 4) is not { } r || Zahlen(form.Elements["/BBox"], 4) is not { } b) continue;
            var m = Zahlen(form.Elements["/Matrix"], 6) ?? [1, 0, 0, 1, 0, 0]; var ecken = new[] { (b[0], b[1]), (b[2], b[1]), (b[0], b[3]), (b[2], b[3]) }.Select(p => (X: m[0] * p.Item1 + m[2] * p.Item2 + m[4], Y: m[1] * p.Item1 + m[3] * p.Item2 + m[5])).ToList();
            double x0 = ecken.Min(p => p.X), y0 = ecken.Min(p => p.Y), w = ecken.Max(p => p.X) - x0, h = ecken.Max(p => p.Y) - y0; if (!(w > 0 && h > 0)) continue;
            double rx = Math.Min(r[0], r[2]), ry = Math.Min(r[1], r[3]), sx = Math.Abs(r[2] - r[0]) / w, sy = Math.Abs(r[3] - r[1]) / h;
            form.Elements["/Type"] = new PdfName("/XObject"); form.Elements["/Subtype"] = new PdfName("/Form"); // im Aussehen eines Felds darf beides fehlen
            var name = "/TrFeld" + formen.Count; formen.Add((name, form)); sb.Append(FormattableString.Invariant($"q {sx:0.######} 0 0 {sy:0.######} {rx - x0 * sx:0.####} {ry - y0 * sy:0.####} cm {name} Do Q\n"));
        }
        foreach (var a in annots.Elements.Select(Wert).OfType<PdfDictionary>().Where(a => a.Elements.GetName("/Subtype") == "/Widget")) a.Elements.Clear(); // verweist noch etwas darauf, steht dort nichts mehr
        annots.Elements.Clear(); foreach (var e in bleibt) annots.Elements.Add(e); if (bleibt.Count == 0) seite.Elements.Remove("/Annots");
        if (formen.Count == 0) return;
        // die Ressourcen können mehreren Seiten gehören: eigene Kopie der Verzeichnisse
        var res = new PdfDictionary(ziel); if (Wert(seite.Elements["/Resources"]) is PdfDictionary ra) foreach (var (k, v) in ra.Elements) res.Elements[k] = v;
        var xo = new PdfDictionary(ziel); if (Wert(res.Elements["/XObject"]) is PdfDictionary xa) foreach (var (k, v) in xa.Elements) xo.Elements[k] = v;
        var frei = formen.ToDictionary(x => x.Name, x => x.Name); foreach (var (n, form) in formen) { var neu = n; while (xo.Elements.ContainsKey(neu)) neu += "x"; frei[n] = neu; xo.Elements[neu] = form.Reference!; }
        var text = sb.ToString(); foreach (var (n, neu) in frei) if (n != neu) text = text.Replace(n + " Do", neu + " Do", StringComparison.Ordinal);
        res.Elements["/XObject"] = xo; seite.Elements["/Resources"] = res;
        seite.Contents.PrependContent().CreateStream("q\n"u8.ToArray()); seite.Contents.AppendContent().CreateStream(Encoding.ASCII.GetBytes("\nQ\n" + text));
    }

    /// <summary>Selbstprüfung nach dem Schwärzen: nichts, was über die Seiten hinausgeht, darf in der Datei stehen. null = sauber.</summary>
    internal static string? NichtGeschwaerzt(PdfDocument d)
    {
        foreach (var k in d.Internals.Catalog.Elements.Keys) // /Metadata schreibt PDFsharp beim Speichern immer neu aus den Angaben, die gleich darunter geprüft werden
            if (k is not ("/Type" or "/Pages" or "/Version" or "/PageLayout" or "/PageMode" or "/ViewerPreferences" or "/OCProperties" or "/Metadata")) return k switch { "/AcroForm" => "ein Formular", "/Outlines" => "Lesezeichen", _ => "Angaben zum ganzen Dokument: " + k[1..] };
        foreach (var k in new[] { "/Title", "/Author", "/Subject", "/Keywords" }) if (Wort(d.Info.Elements[k]) is { Length: > 0 }) return "Angaben zur Datei";
        var st = new Stack<PdfItem?>(d.Internals.GetAllObjects()); var gesehen = new HashSet<PdfObject>(ReferenceEqualityComparer.Instance);
        while (st.TryPop(out var x))
        {
            if (x is PdfArray a && gesehen.Add(a)) { foreach (var e in a.Elements) st.Push(e); continue; } // Verweise stehen schon in der Liste aller Objekte
            if (x is not PdfDictionary o || !gesehen.Add(o)) continue;
            var el = o.Elements;
            if (el.ContainsKey("/FT") || el.GetName("/Subtype") == "/Widget") return "ein Formularfeld";
            if (el.GetName("/Type") is "/Filespec" or "/EmbeddedFile" || el.ContainsKey("/EF") || el.GetName("/Subtype") == "/FileAttachment") return "eine Anlage";
            if (el.ContainsKey("/JS") || el.ContainsKey("/AA") || el.GetName("/S") == "/JavaScript") return "ein Skript";
            foreach (var v in el.Values) st.Push(v);
        }
        return null;
    }
}
