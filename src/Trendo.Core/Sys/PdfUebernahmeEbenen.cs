using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;

namespace Trendo.Core.Sys;

/// <summary>T-0832c: Ebenen. Ob eine Ebene ausgeblendet ist, steht nicht auf der Seite, sondern am Dokument – ohne diese Angaben würde Verstecktes im Ergebnis plötzlich sichtbar.</summary>
sealed partial class PdfUebernahme
{
    readonly Dictionary<PdfObject, PdfDictionary> _ebenen = new(ReferenceEqualityComparer.Instance); readonly HashSet<PdfObject> _gepaart = new(ReferenceEqualityComparer.Instance);

    /// <summary>Alte und neue Seite im Gleichschritt durchgehen und die Ebenen einander zuordnen.</summary>
    void EbenenPaaren(PdfPage alt, PdfPage neu)
    {
        var st = new Stack<(PdfItem? A, PdfItem? N)>(); foreach (var k in new[] { "/Resources", "/Contents", "/Annots" }) st.Push((alt.Elements[k], neu.Elements[k]));
        while (st.TryPop(out var x))
        {
            if (Wert(x.A) is PdfDictionary a && Wert(x.N) is PdfDictionary n)
            {
                if (!_gepaart.Add(a)) continue;
                if (a.Elements.GetName("/Type") == "/OCG" && n.Reference is not null) _ebenen.TryAdd(a, n);
                foreach (var (k, v) in a.Elements) if (n.Elements[k] is { } w) st.Push((v, w));
            }
            else if (Wert(x.A) is PdfArray aa && Wert(x.N) is PdfArray na && _gepaart.Add(aa)) for (var i = 0; i < Math.Min(aa.Elements.Count, na.Elements.Count); i++) st.Push((aa.Elements[i], na.Elements[i]));
        }
    }

    /// <summary>Ausgeblendete Ebenen bleiben ausgeblendet.</summary>
    void Ebenen()
    {
        if (_ebenen.Count == 0) return;
        var alle = new PdfArray(ziel); var aus = new PdfArray(ziel); var folge = new PdfArray(ziel); var selbst = new PdfArray(ziel);
        foreach (var d in _quellen.Keys)
        {
            if (Wert(d.Internals.Catalog.Elements["/OCProperties"]) is not PdfDictionary p || Wert(p.Elements["/OCGs"]) is not PdfArray ocgs) continue;
            var sicht = Wert(p.Elements["/D"]) as PdfDictionary;
            HashSet<PdfObject> Menge(string k) => new((Wert(sicht?.Elements[k]) as PdfArray)?.Elements.Select(Wert).OfType<PdfObject>() ?? [], ReferenceEqualityComparer.Instance);
            var an = Menge("/ON"); var weg = Menge("/OFF"); var grundAus = sicht?.Elements.GetName("/BaseState") == "/OFF";
            foreach (var o in ocgs.Elements.Select(Wert).OfType<PdfObject>())
            {
                if (!_ebenen.TryGetValue(o, out var n)) continue;
                alle.Elements.Add(n.Reference!); folge.Elements.Add(n.Reference!); if (weg.Contains(o) || grundAus && !an.Contains(o)) aus.Elements.Add(n.Reference!);
            }
            foreach (var e in (Wert(sicht?.Elements["/AS"]) as PdfArray)?.Elements.Select(Wert).OfType<PdfDictionary>() ?? []) // Ebenen, die sich nur beim Ansehen oder Drucken zeigen
            {
                var teil = new PdfArray(ziel); foreach (var o in (Wert(e.Elements["/OCGs"]) as PdfArray)?.Elements.Select(Wert).OfType<PdfObject>() ?? []) if (_ebenen.TryGetValue(o, out var n)) teil.Elements.Add(n.Reference!);
                if (teil.Elements.Count == 0 || Wert(e.Elements["/Event"]) is not PdfName fall) continue;
                var arten = new PdfArray(ziel); foreach (var c in (Wert(e.Elements["/Category"]) as PdfArray)?.Elements.Select(Wert).OfType<PdfName>() ?? []) arten.Elements.Add(new PdfName(c.Value));
                var neu = new PdfDictionary(ziel); neu.Elements["/Event"] = new PdfName(fall.Value); neu.Elements["/Category"] = arten; neu.Elements["/OCGs"] = teil; selbst.Elements.Add(neu);
            }
        }
        if (alle.Elements.Count == 0) return;
        var anzeige = new PdfDictionary(ziel); anzeige.Elements["/Order"] = folge; anzeige.Elements["/OFF"] = aus; if (selbst.Elements.Count > 0) anzeige.Elements["/AS"] = selbst;
        var oc = new PdfDictionary(ziel); oc.Elements["/OCGs"] = alle; oc.Elements["/D"] = anzeige; ziel.Internals.Catalog.Elements["/OCProperties"] = oc;
    }

    /// <summary>Benutzt die Seite (0-basiert) etwas auf einer ausgeblendeten Ebene? Beim Schwärzen wird sie dann als Bild übernommen: gezeigt wird, was zu sehen war, der Rest entfällt.</summary>
    public bool Verstecktes(PdfDocument src, int i) => src.Internals.Catalog.Elements.ContainsKey("/OCProperties") && Von(src).Verstecktes(i);

    /// <summary>T-0829e2: PDFium zeichnet Anmerkungen auch dann, wenn ihre Ebene ausgeblendet ist. Vor dem Zeichnen einer Seite, die beim Schwärzen zum Bild wird, kommen sie deshalb
    /// aus <paramref name="d"/> heraus. Ist nicht eindeutig, ob eine Verknüpfung von Ebenen etwas versteckt, gilt die Anmerkung als versteckt. false = es gab keine.</summary>
    public static bool OhneVersteckte(PdfDocument d)
    {
        if (!d.Internals.Catalog.Elements.ContainsKey("/OCProperties")) return false;
        var q = new Quelle(d, false); var weg = false;
        foreach (var p in d.Pages.Cast<PdfPage>())
        {
            if (Wert(p.Elements["/Annots"]) is not PdfArray l) continue; var bleibt = new PdfArray(d); var alle = l.Elements.Count;
            foreach (var a in l.Elements) if (Wert(a) is not PdfDictionary x || !q.AnmerkungAus(x)) bleibt.Elements.Add(a);
            if (bleibt.Elements.Count == alle) continue; weg = true; p.Elements["/Annots"] = bleibt;
        }
        return weg;
    }

    sealed partial class Quelle
    {
        public bool AnmerkungAus(PdfDictionary a)
        {
            if (Aus(a.Elements["/OC"])) return true;
            return Wert((Wert(a.Elements["/AP"]) as PdfDictionary)?.Elements["/N"]) is PdfDictionary n && (Aus(n.Elements["/OC"]) || n.Stream is null && Wert(a.Elements["/AS"]) is PdfName z && Wert(n.Elements[z.Value]) is PdfDictionary f && Aus(f.Elements["/OC"]));
            bool Aus(PdfItem? oc) => Wert(oc) is PdfDictionary d && (EbeneAus(d) || d.Elements.GetName("/Type") == "/OCMD" && (d.Elements.ContainsKey("/VE") || d.Elements.GetName("/P") is "/AnyOff" or "/AllOff"));
        }

        public bool Verstecktes(int i)
        {
            Vorbereiten(i); var gesehen = new HashSet<PdfObject>(ReferenceEqualityComparer.Instance); var st = new Stack<PdfItem?>(); foreach (var k in new[] { "/Resources", "/Contents", "/Annots" }) st.Push(_d.Pages[i].Elements[k]);
            while (st.TryPop(out var x))
                if (Wert(x) is PdfDictionary d && gesehen.Add(d))
                {
                    var art = d.Elements.GetName("/Type"); // eine Verknüpfung von Ebenen („keine ist an“, Formel) wird nicht ausgerechnet: sie könnte etwas verstecken
                    if (art is "/OCG" or "/OCMD" && EbeneAus(d) || art == "/OCMD" && (d.Elements.ContainsKey("/VE") || d.Elements.GetName("/P") is "/AnyOff" or "/AllOff")) return true;
                    foreach (var v in d.Elements.Values) st.Push(v);
                }
                else if (Wert(x) is PdfArray a && gesehen.Add(a)) foreach (var v in a.Elements) st.Push(v);
            return false;
        }
    }
}
