using PdfSharp.Pdf;

namespace Trendo.Core.Sys;

/// <summary>T-0829e2: Nachweis auch für Zeichenketten. Was an Feldern, Lesezeichen und Anlagen nur zu entfernten oder geschwärzten Seiten gehört, wird aus der Quelle gelesen
/// und im geschriebenen Ergebnis gesucht (siehe <see cref="PdfTools.SchreibenGeprueft"/>).</summary>
sealed partial class PdfUebernahme
{
    /// <summary>Name, Wert, Vorgabe, Auswahlliste und Hinweise eines Felds. Leeres zählt nicht.</summary>
    internal static IEnumerable<string> Feldworte(PdfDictionary f)
    {
        foreach (var k in AmFeld)
        {
            if (k == "/FT") continue;
            if (Wort(f.Elements[k]) is { Length: > 0 } s) { if (s != "/Off") yield return s; }
            else if (Wert(f.Elements[k]) is PdfArray a)
                foreach (var e in a.Elements)
                    if (Wort(e) is { Length: > 0 } t) yield return t; else if (Wert(e) is PdfArray paar) foreach (var p in paar.Elements) if (Wort(p) is { Length: > 0 } u) yield return u;
        }
    }

    /// <summary>Alle Lesezeichen einer Datei: Titel und ihr eigenes Ziel (ohne eigenes Ziel das des Punkts darüber).</summary>
    internal static List<(string Titel, PdfItem? Ziel)> TitelVon(PdfDocument d)
    {
        var l = new List<(string, PdfItem?)>(); var gesehen = new HashSet<PdfObject>(ReferenceEqualityComparer.Instance); var st = new Stack<(PdfItem? Punkt, PdfItem? Oben)>();
        st.Push(((Wert(d.Internals.Catalog.Elements["/Outlines"]) as PdfDictionary)?.Elements["/First"], null));
        while (st.TryPop(out var x))
        {
            if (Wert(x.Punkt) is not PdfDictionary o || !gesehen.Add(o)) continue;
            var ziel = o.Elements["/Dest"] ?? (Wert(o.Elements["/A"]) is PdfDictionary a && a.Elements.GetName("/S") == "/GoTo" ? a.Elements["/D"] : null) ?? x.Oben;
            if (Wort(o.Elements["/Title"]) is { Length: > 0 } t) l.Add((t, ziel));
            st.Push((o.Elements["/Next"], x.Oben)); st.Push((o.Elements["/First"], ziel));
        }
        return l;
    }

    /// <summary>Was im Ergebnis nicht mehr stehen darf (nach <see cref="Abschliessen"/>).</summary>
    public PdfWorte Entfallen()
    {
        HashSet<string> felder = new(StringComparer.Ordinal), titel = new(StringComparer.Ordinal), anlagen = new(StringComparer.Ordinal), gutFelder = new(_umbenannt, StringComparer.Ordinal), gutTitel = new(StringComparer.Ordinal), gutAnlagen = new(StringComparer.Ordinal);
        foreach (var (d, q) in _quellen.Select(x => (x.Key, x.Value)).Concat(_geschwaerzt.Select(x => x.Doc).Distinct().Where(d => !_quellen.ContainsKey(d)).Select(d => (d, new Quelle(d)))))
        {
            var ganz = Alle(d) && !Schwarz(d); bool Da(int i) => _erste.ContainsKey((d, i)) && !_geschwaerzt.Contains((d, i));
            foreach (var (name, _) in AnlagenVon(d)) (ganz ? gutAnlagen : anlagen).Add(name);
            if (ganz) foreach (var (t, _) in TitelVon(d)) gutTitel.Add(t); // nichts entfernt
            else foreach (var (t, z) in TitelVon(d)) { if (z is null || q.Ziel(z) is { } w && Da(w.Seite)) gutTitel.Add(t); else titel.Add(t); }
            for (var i = 0; i < d.PageCount; i++)
                if (!Da(i) && Wert(d.Pages[i].Elements["/Annots"]) is PdfArray a)
                    foreach (var w in a.Elements.Select(Wert).OfType<PdfDictionary>().Where(w => w.Elements.GetName("/Subtype") == "/Widget")) foreach (var k in Kette(w)) felder.UnionWith(Feldworte(k));
        }
        foreach (var (_, _, f) in _formular)
        {
            if (Verdeckt(f)) { foreach (var k in f.Pfad) felder.UnionWith(Feldworte(k)); continue; }
            gutFelder.UnionWith(f.Pfad.Select(k => Wort(k.Elements["/T"]) ?? "")); foreach (var k in NurName) if (Wort(f.Pfad[0].Elements[k]) is { } s) gutFelder.Add(s);
            var knopf = f.Anzeige.Elements.GetName("/FT") == "/Btn"; gutFelder.UnionWith(Zustaende(f.Anzeige));
            if (!knopf || f.Selbst) gutFelder.UnionWith(Feldworte(f.Anzeige));
            else if (Wert(f.Pfad[0].Elements["/Kids"]) is PdfArray kinder && Wert(f.Anzeige.Elements["/Opt"]) is PdfArray opt) // von der Liste eines Optionsfelds nur der eigene Eintrag
                for (var i = 0; i < Math.Min(kinder.Elements.Count, opt.Elements.Count); i++) if (ReferenceEquals(Wert(kinder.Elements[i]), f.Anzeige) && Wort(opt.Elements[i]) is { } s) gutFelder.Add(s);
        }
        felder.ExceptWith(gutFelder); titel.ExceptWith(gutTitel); anlagen.ExceptWith(gutAnlagen);
        return new(felder, titel, anlagen);
    }
}
