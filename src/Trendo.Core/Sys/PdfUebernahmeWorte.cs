using PdfSharp.Pdf;

namespace Trendo.Core.Sys;

/// <summary>T-0829e2: Nachweis auch für Zeichenketten. Was an Feldern und Lesezeichen nur zu entfernten Seiten gehört, wird aus der Quelle gelesen
/// und im geschriebenen Ergebnis gesucht (siehe <see cref="PdfTools.SchreibenGeprueft"/>).</summary>
sealed partial class PdfUebernahme
{
    /// <summary>Name, Wert, Vorgabe, Auswahlliste und Hinweise eines Felds. Leeres zählt nicht.</summary>
    internal static IEnumerable<string> Feldworte(PdfDictionary f, HashSet<string>? ohne = null)
    {
        foreach (var k in AmFeld)
        {
            if (k == "/FT" || ohne?.Contains(k) == true) continue;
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
        HashSet<string> felder = new(StringComparer.Ordinal), titel = new(StringComparer.Ordinal), gutFelder = new(_umbenannt, StringComparer.Ordinal), gutTitel = new(StringComparer.Ordinal);
        foreach (var (d, q) in _quellen)
        {
            bool Da(int i) => _erste.ContainsKey((d, i)); var ganz = Alle(d);
            foreach (var (t, z) in TitelVon(d)) if (ganz || z is null || q.Ziel(z) is { } w && Da(w.Seite)) gutTitel.Add(t); else titel.Add(t);
            foreach (var (i, _, worte) in Urstand(d).Anzeigen) if (!Da(i)) felder.UnionWith(worte);
            var imFormular = _formular.Where(x => x.Doc == d).ToLookup(x => (PdfObject)x.F.Anzeige, x => x.F, ReferenceEqualityComparer.Instance);
            foreach (var (i, w, _) in Urstand(d).Anzeigen)
                if (Da(i)) { var f = imFormular[w].FirstOrDefault(); if (f is null || !f.Knopf || !w.Elements.ContainsKey("/Opt")) gutFelder.UnionWith(Feldworte(w, f is null ? [] : [.. NichtErben(d, f)])); }
        }
        foreach (var (_, doc, f) in _formular)
        {
            gutFelder.UnionWith(f.Pfad.Select(k => Wort(k.Elements["/T"]) ?? "")); if (!AuchEntfernt(doc, f.Pfad[0])) foreach (var k in NurName) if (Wort(f.Pfad[0].Elements[k]) is { } s) gutFelder.Add(s);
            if (!f.Knopf) continue;
            gutFelder.UnionWith(Zustaende(f.Anzeige)); if (f.Selbst) { gutFelder.UnionWith(Feldworte(f.Anzeige)); continue; }
            if (Wert(f.Pfad[0].Elements["/Kids"]) is PdfArray kinder && Wert(f.Anzeige.Elements["/Opt"]) is PdfArray opt) // von der Liste eines Optionsfelds nur der eigene Eintrag
                for (var i = 0; i < Math.Min(kinder.Elements.Count, opt.Elements.Count); i++) if (ReferenceEquals(Wert(kinder.Elements[i]), f.Anzeige) && Wort(opt.Elements[i]) is { } s) gutFelder.Add(s);
        }
        felder.ExceptWith(gutFelder); titel.ExceptWith(gutTitel); return new(felder, titel);
    }
}
