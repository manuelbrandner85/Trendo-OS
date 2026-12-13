using System.Text.RegularExpressions;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;

namespace Trendo.Core.Sys;

/// <summary>T-0829e2 (B3): was zum Dokument gehört und nicht zur einzelnen Seite – Formular, Lesezeichen, Anlagen, Ebenen, Titel. PDFsharp übernimmt davon nichts;
/// es wird hier für die übernommenen Seiten neu aufgebaut. Nichts davon darf auf eine entfernte Seite zurückführen (T-0832). Beim Schwärzen kommt davon gar nichts mit (PdfUebernahmeSchwaerzen.cs).</summary>
sealed partial class PdfUebernahme
{
    readonly List<(PdfPage Seite, PdfDocument Doc, Feld F)> _formular = [];
    readonly List<(PdfDocument Doc, int Nr)> _folge = []; bool _leere;
    readonly Dictionary<PdfObject, PdfObject> _kopien = new(ReferenceEqualityComparer.Instance), _ebenen = new(ReferenceEqualityComparer.Instance);
    readonly HashSet<PdfObject> _gepaart = new(ReferenceEqualityComparer.Instance);

    /// <summary>Formularfeld zu einer Anmerkung: Stelle in /Annots, ob die Anmerkung selbst das Feld ist, und der Weg vom Feld bis zur Wurzel.</summary>
    /// <paramref name="Geerbt"/>: was die Anzeige von einem Knoten darüber bekommen hat.
    sealed record Feld(int Annot, bool Selbst, List<PdfDictionary> Pfad, PdfDictionary Anzeige, List<(string Was, PdfDictionary Von)> Geerbt)
    {
        public bool Knopf => Anzeige.Elements.GetName("/FT") == "/Btn";
    }

    /// <summary>Stand der Felder vor der ersten Änderung: zu welchen Seiten jeder Knoten gehört, und die Angaben jeder Anzeige samt allen Knoten darüber.</summary>
    sealed record Felderstand(Dictionary<PdfObject, HashSet<int>> Seiten, List<(int Seite, PdfDictionary Anzeige, List<string> Worte)> Anzeigen);
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<PdfDocument, Felderstand> _urstand = []; // beim Teilen wird dieselbe Quelle mehrmals benutzt
    static Felderstand Urstand(PdfDocument d) => _urstand.GetValue(d, static d =>
    {
        var s = new Felderstand(new(ReferenceEqualityComparer.Instance), []); var worte = new Dictionary<PdfObject, List<string>>(ReferenceEqualityComparer.Instance);
        for (var i = 0; i < d.PageCount; i++)
            if (Wert(d.Pages[i].Elements["/Annots"]) is PdfArray a)
                foreach (var w in a.Elements.Select(Wert).OfType<PdfDictionary>())
                {
                    if (w.Elements.GetName("/Subtype") != "/Widget" && !w.Elements.ContainsKey("/FT")) continue;
                    var alle = new List<string>();
                    foreach (var k in Kette(w))
                    {
                        if (!s.Seiten.TryGetValue(k, out var n)) s.Seiten[k] = n = []; n.Add(i);
                        if (!worte.TryGetValue(k, out var f)) worte[k] = f = [.. Feldworte(k)]; alle.AddRange(f);
                    }
                    s.Anzeigen.Add((i, w, alle));
                }
        return s;
    });
    /// <summary>Gehört der Knoten auch zu einem Feld auf einer Seite, die fehlt?</summary>
    bool AuchEntfernt(PdfDocument d, PdfDictionary knoten) => Urstand(d).Seiten.TryGetValue(knoten, out var n) && n.Any(i => !_erste.ContainsKey((d, i)));
    /// <summary>Was die Anzeige nicht behalten darf, weil es von einem solchen Knoten kommt. Die Wahl eines Optionsfelds entscheidet <see cref="Knopf"/>.</summary>
    IEnumerable<string> NichtErben(PdfDocument d, Feld f) => f.Geerbt.Where(g => !f.Knopf && g.Was is "/V" or "/DV" or "/RV" or "/Opt" or "/I" && !f.Knopf && AuchEntfernt(d, g.Von)).Select(g => g.Was);
    int _ohneWert;
    readonly HashSet<string> _umbenannt = new(StringComparer.Ordinal);


    /// <summary>Fingerabdrücke der Schriften, die Formularfelder brauchen – sie dürfen auch auf entfernten Seiten vorkommen.</summary>
    public HashSet<string> Schriften { get; } = [];
    /// <summary>Was nicht übernommen werden konnte, in Worten.</summary>
    public List<string> Verlust { get; } = [];

    /// <summary>Anmerkung und alle Knoten darüber bis zur Wurzel.</summary>
    static List<PdfDictionary> Kette(PdfDictionary w) { var l = new List<PdfDictionary> { w }; while (l.Count < 64 && Wert(l[^1].Elements["/Parent"]) is PdfDictionary p) l.Add(p); return l; }
    public void LeereSeite() => _leere = true;

    bool Alle(PdfDocument d) => _folge.Where(x => x.Doc == d).Select(x => x.Nr).Distinct().Count() == d.PageCount;

    /// <summary>Nach der letzten Seite: Verweise, Formular, Lesezeichen, Anlagen, Ebenen und Angaben zur Datei in das Ergebnis übernehmen.</summary>
    public void Abschliessen()
    {
        var quellen = _folge.Select(x => x.Doc).Distinct().ToList(); Verknuepfen();
        if (schwaerzen) { Ebenen(quellen); foreach (var d in quellen) Verlust.AddRange(PdfBestand.Von(d).Verlust(new(true, Schwaerzen: true))); if (_ohneAussehen > 0) Verlust.Add(_ohneAussehen == 1 ? "Inhalt von 1 ausgefüllten Formularfeld, weil die PDF kein Aussehen dafür enthält" : $"Inhalt von {_ohneAussehen} ausgefüllten Formularfeldern, weil die PDF kein Aussehen dafür enthält"); return; }
        Formular(); Lesezeichen(quellen); Anlagen(quellen); Ebenen(quellen);
        if (_ohneWert > 0) Verlust.Add(_ohneWert == 1 ? "Eintrag eines Formularfelds, das es auch auf einer fehlenden Seite gibt (sichtbar bleibt er)" : $"Einträge von {_ohneWert} Formularfeldern, die es auch auf fehlenden Seiten gibt (sichtbar bleiben sie)");
        foreach (var d in quellen)
        {
            var alle = Alle(d); var folge = quellen.Count == 1 && !_leere && _folge.Select(x => x.Nr).SequenceEqual(Enumerable.Range(0, d.PageCount));
            foreach (var v in PdfBestand.Von(d).Verlust(new(true, alle, folge))) if (!Verlust.Contains(v)) Verlust.Add(v);
            if (quellen.Count > 1 || !alle) continue; // Titel und Verfasser gelten nur, wenn es noch dasselbe Dokument ist
            foreach (var k in new[] { "/Title", "/Author", "/Subject", "/Keywords" }) if (Einfach(Wert(d.Info.Elements[k])) is PdfString s) ziel.Info.Elements[k] = s;
            if (Einfach(Wert(d.Internals.Catalog.Elements["/Lang"])) is PdfString sprache) ziel.Internals.Catalog.Elements["/Lang"] = sprache;
            if (folge && d.Internals.Catalog.Elements["/PageLabels"] is { } z && Kopie(z) is { } neu) ziel.Internals.Catalog.Elements["/PageLabels"] = neu;
        }
    }

    // ---------- Kopieren ----------

    static PdfItem? Einfach(PdfItem? i) => i switch
    {
        null or PdfNull or PdfNullObject => null,
        PdfStringObject s => new PdfString(s.Value, PdfStringEncoding.Unicode),
        PdfNameObject n => new PdfName(n.Value),
        PdfIntegerObject n => new PdfInteger(n.Value),
        PdfRealObject r => new PdfReal(r.Value),
        PdfBooleanObject b => new PdfBoolean(b.Value),
        _ => i.Clone(),
    };

    /// <summary>Objekt mit allem, worauf es verweist, in das Ergebnis kopieren – nie Seiten, Anmerkungen, Katalog oder Dokumentstruktur. Verweise werden nicht rekursiv verfolgt.</summary>
    PdfItem? Kopie(PdfItem? start, HashSet<string>? abdruecke = null)
    {
        var offen = new Queue<(PdfObject Alt, PdfObject Neu)>(); var r = Eins(start);
        while (offen.TryDequeue(out var x)) Fuellen(x.Alt, x.Neu);
        return r;

        PdfItem? Eins(PdfItem? i)
        {
            if (i is PdfReference v)
            {
                if (v.Value is not (PdfDictionary or PdfArray)) return Einfach(v.Value);
                if (_kopien.TryGetValue(v.Value, out var da)) return da.Reference;
                if (v.Value is PdfDictionary d && (d.Elements.GetName("/Type") is "/Page" or "/Pages" or "/Catalog" or "/StructElem" or "/StructTreeRoot" or "/Outlines" || IstAnmerkung(d))) return null;
                PdfObject neu = v.Value is PdfDictionary ? new PdfDictionary(ziel) : new PdfArray(ziel);
                ziel.Internals.AddObject(neu); _kopien[v.Value] = neu; offen.Enqueue((v.Value, neu)); return neu.Reference;
            }
            if (i is not (PdfDictionary or PdfArray)) return Einfach(i);
            PdfObject direkt = i is PdfDictionary ? new PdfDictionary(ziel) : new PdfArray(ziel);
            Fuellen((PdfObject)i, direkt); return direkt; // direkte Verschachtelung ist beim Öffnen auf 100 begrenzt
        }
        void Fuellen(PdfObject alt, PdfObject neu)
        {
            if (alt is PdfArray a) { foreach (var e in a.Elements) ((PdfArray)neu).Elements.Add(Eins(e) ?? PdfNull.Value); return; }
            var d = (PdfDictionary)alt; var n = (PdfDictionary)neu;
            foreach (var (k, e) in d.Elements) if (k != "/Length" && Eins(e) is { } w) n.Elements[k] = w;
            if (d.Stream is { } s) { n.CreateStream(s.Value); if (abdruecke is not null) foreach (var f in Abdruecke(d)) abdruecke.Add(f); }
        }
    }

    // ---------- Formular ----------

    // Ein Elternknoten trägt nur Namen und Art weiter. Wert, Vorgabe, Auswahlliste und Hinweise können zu einer entfernten Seite gehören; was davon für ein behaltenes Feld gilt, steht am Feld selbst.
    static readonly string[] Gemeinsam = ["/T", "/FT", "/Ff", "/Q", "/DA"], AmFeld = ["/FT", "/Ff", "/V", "/DV", "/RV", "/MaxLen", "/Opt", "/T", "/TU", "/TM", "/TI", "/I"], NurName = ["/T", "/TU", "/TM", "/TI"];
    [GeneratedRegex(@"/([^\s/()<>\[\]{}%]+)\s+[-+.\d]+\s+Tf")] private static partial Regex Schriftname();

    void Formular()
    {
        if (_formular.Count == 0) return;
        var wurzeln = new PdfArray(ziel); var knoten = new Dictionary<PdfObject, PdfDictionary>(ReferenceEqualityComparer.Instance); var namen = new Dictionary<string, PdfDocument>(StringComparer.Ordinal);
        var form = new PdfDictionary(ziel); ziel.Internals.AddObject(form); var schriften = new PdfDictionary(ziel); var benutzt = new HashSet<string>(StringComparer.Ordinal);
        foreach (var gruppe in _formular.GroupBy(x => (object)x.F.Pfad[0], ReferenceEqualityComparer.Instance))
        {
            var (_, doc, feld) = gruppe.First(); var pfad = feld.Pfad;
            var sicht = new List<PdfDictionary>(); foreach (var x in gruppe) if (Eigenstaendig(x.Seite, x.F.Annot) is { } w && !sicht.Any(y => ReferenceEquals(y, w))) sicht.Add(w);
            if (sicht.Count == 0) continue;
            var weg = NichtErben(doc, feld).ToList(); if (weg.Contains("/V")) _ohneWert++;
            foreach (var w in sicht) foreach (var k in weg) w.Elements.Remove(k);
            PdfDictionary unten;
            if (sicht.Count == 1 && feld.Selbst) unten = sicht[0]; // Feld und Anmerkung sind dasselbe Objekt
            else
            {
                unten = new PdfDictionary(ziel); ziel.Internals.AddObject(unten); var kinder = new PdfArray(ziel);
                foreach (var k in AmFeld) if (sicht[0].Elements[k] is { } v) unten.Elements[k] = v; // der wirksame Wert (geerbt oder eigen) steht seit FeldLoesen an der Anzeige
                foreach (var k in NurName) if ((k == "/T" || !AuchEntfernt(doc, pfad[0])) && Kopie(pfad[0].Elements[k]) is { } v) unten.Elements[k] = v;
                if (unten.Elements.GetName("/FT") == "/Sig") unten.Elements.Remove("/V");
                if (unten.Elements.GetName("/FT") == "/Btn") Knopf(unten, pfad[0], [.. gruppe.Select(x => x.F)], sicht);
                unten.Elements["/Kids"] = kinder;
                foreach (var f in sicht) { foreach (var k in AmFeld) f.Elements.Remove(k); f.Elements["/Parent"] = unten.Reference; kinder.Elements.Add(f.Reference!); }
            }
            foreach (var f in sicht) Merken(f.Elements["/DA"]);
            for (var t = 1; ; t++)
            {
                if (t == pfad.Count) { Wurzel(unten, doc); break; }
                var da = knoten.TryGetValue(pfad[t], out var oben); if (!da) { knoten[pfad[t]] = oben = Knoten(pfad[t]); oben.Elements["/Kids"] = new PdfArray(ziel); }
                ((PdfArray)oben!.Elements["/Kids"]!).Elements.Add(unten.Reference!); unten.Elements["/Parent"] = oben.Reference; if (da) break; unten = oben;
            }
        }
        foreach (var doc in _formular.Select(x => x.Doc).Distinct())
        {
            if (Wert(doc.Internals.Catalog.Elements["/AcroForm"]) is not PdfDictionary alt) continue;
            if (Wert(alt.Elements["/NeedAppearances"]) is PdfBoolean { Value: true } or PdfBooleanObject { Value: true } && _ohneWert == 0) form.Elements["/NeedAppearances"] = new PdfBoolean(true);
            if (Wert(alt.Elements["/DR"]) is PdfDictionary dr && Wert(dr.Elements["/Font"]) is PdfDictionary fonts)
                foreach (var (k, v) in fonts.Elements) if (benutzt.Contains(k.TrimStart('/')) && !schriften.Elements.ContainsKey(k) && Kopie(v, Schriften) is { } s) schriften.Elements[k] = s;
        }
        var res = new PdfDictionary(ziel); res.Elements["/Font"] = schriften; form.Elements["/DR"] = res; form.Elements["/Fields"] = wurzeln; ziel.Internals.Catalog.Elements["/AcroForm"] = form.Reference;

        void Merken(PdfItem? da) { if (Einfach(Wert(da)) is PdfString s) foreach (Match m in Schriftname().Matches(s.Value)) benutzt.Add(m.Groups[1].Value); }
        PdfDictionary Knoten(PdfDictionary alt)
        {
            var n = new PdfDictionary(ziel); ziel.Internals.AddObject(n);
            foreach (var k in Gemeinsam) if (Kopie(alt.Elements[k]) is { } w) n.Elements[k] = w;
            Merken(n.Elements["/DA"]); return n;
        }
        void Wurzel(PdfDictionary w, PdfDocument doc)
        {
            if (Einfach(Wert(w.Elements["/T"])) is PdfString t) // gleichnamige Felder aus verschiedenen Dateien bleiben eigene Felder
            {
                var name = t.Value; for (var i = 2; namen.TryGetValue(name, out var von) && von != doc; i++) name = $"{t.Value}_{i}";
                namen.TryAdd(name, doc); if (name != t.Value) _umbenannt.Add(name); if (name != t.Value) w.Elements["/T"] = new PdfString(name, PdfStringEncoding.Unicode);
            }
            if (Wert(doc.Internals.Catalog.Elements["/AcroForm"]) is PdfDictionary f)
                foreach (var k in new[] { "/DA", "/Q" }) if (!w.Elements.ContainsKey(k) && Einfach(Wert(f.Elements[k])) is { } v) { w.Elements[k] = v; if (k == "/DA") Merken(v); }
            wurzeln.Elements.Add(w.Reference!);
        }
    }

    /// <summary>Optionsfeld: die Wahl gilt nur, wenn der gewählte Knopf noch da ist, und die Liste nennt nur die behaltenen Knöpfe (die Nummern bleiben gleich).</summary>
    static void Knopf(PdfDictionary feld, PdfDictionary alt, List<Feld> da, List<PdfDictionary> sicht)
    {
        if (Wert(alt.Elements["/Kids"]) is not PdfArray kinder) return;
        var bleibt = new HashSet<int>(); for (var i = 0; i < kinder.Elements.Count; i++) if (Wert(kinder.Elements[i]) is PdfDictionary k && da.Any(f => ReferenceEquals(f.Anzeige, k))) bleibt.Add(i);
        if (bleibt.Count == kinder.Elements.Count) return;
        var zustaende = sicht.SelectMany(Zustaende).ToHashSet(StringComparer.Ordinal);
        foreach (var k in new[] { "/V", "/DV" }) if (feld.Elements[k] is { } v && !zustaende.Contains(Wort(v) is { } s ? "/" + s.TrimStart('/') : "")) feld.Elements.Remove(k);
        if (Wert(feld.Elements["/Opt"]) is PdfArray opt)
        {
            var neu = new PdfArray(feld.Owner); for (var i = 0; i < opt.Elements.Count; i++) neu.Elements.Add(bleibt.Contains(i) ? opt.Elements[i] : new PdfString("")); feld.Elements["/Opt"] = neu;
        }
    }

    static IEnumerable<string> Zustaende(PdfDictionary w) => (Wert((Wert(w.Elements["/AP"]) as PdfDictionary)?.Elements["/N"]) as PdfDictionary) is { Stream: null } n ? n.Elements.Keys : [];
    static string? Wort(PdfItem? i) => Wert(i) switch { PdfString s => s.Value, PdfStringObject s => s.Value, PdfName n => n.Value, PdfNameObject n => n.Value, _ => null };

    /// <summary>Anmerkung der neuen Seite als eigenes Objekt (Felder werden über Verweise verbunden).</summary>
    PdfDictionary? Eigenstaendig(PdfPage seite, int annot)
    {
        if (Wert(seite.Elements["/Annots"]) is not PdfArray a || annot >= a.Elements.Count || Wert(a.Elements[annot]) is not PdfDictionary d) return null;
        if (d.Reference is null) { ziel.Internals.AddObject(d); a.Elements[annot] = d.Reference!; }
        return d;
    }

    // ---------- Lesezeichen ----------

    sealed record Eintrag(PdfItem? Titel, PdfPage? Seite, List<PdfItem> Angaben, PdfItem? Adresse, PdfItem? Farbe, PdfItem? Stil, bool Offen, List<Eintrag> Kinder);
    const int MaxLesezeichen = 50_000;

    void Lesezeichen(List<PdfDocument> quellen)
    {
        var alle = new List<Eintrag>(); var gesehen = new HashSet<PdfObject>(ReferenceEqualityComparer.Instance);
        foreach (var d in quellen) if (Wert(d.Internals.Catalog.Elements["/Outlines"]) is PdfDictionary o && _quellen.TryGetValue(d, out var q)) alle.AddRange(Lies(d, q, o.Elements["/First"], 0));
        if (alle.Count == 0) return;
        var wurzel = new PdfDictionary(ziel); ziel.Internals.AddObject(wurzel); wurzel.Elements["/Type"] = new PdfName("/Outlines");
        wurzel.Elements["/Count"] = new PdfInteger(Setzen(wurzel, alle)); ziel.Internals.Catalog.Elements["/Outlines"] = wurzel.Reference;

        List<Eintrag> Lies(PdfDocument d, Quelle q, PdfItem? start, int tiefe, bool obenWeg = false)
        {
            var l = new List<Eintrag>(); if (tiefe > 60) return l;
            for (var x = Wert(start) as PdfDictionary; x is not null && gesehen.Count < MaxLesezeichen && gesehen.Add(x); x = Wert(x.Elements["/Next"]) as PdfDictionary)
            {
                var aktion = Wert(x.Elements["/A"]) as PdfDictionary; var was = aktion?.Elements.GetName("/S");
                var zeigt = x.Elements.ContainsKey("/Dest") ? x.Elements["/Dest"] : was == "/GoTo" ? aktion!.Elements["/D"] : null; var wohin = zeigt is null ? null : q.Ziel(zeigt);
                PdfPage? seite = null; if (wohin is { } z) _erste.TryGetValue((d, z.Seite), out seite);
                var weg = zeigt is not null ? seite is null : obenWeg; var kinder = Lies(d, q, x.Elements["/First"], tiefe + 1, weg); // ohne eigenes Ziel (Webadresse, Überschrift) gehört es zum Punkt darüber
                var adresse = was == "/URI" ? Einfach(Wert(aktion!.Elements["/URI"])) : null;
                if (weg || seite is null && adresse is null && kinder.Count == 0) { l.AddRange(kinder); continue; } // Seite fehlt: auch der Titel entfällt, Unterpunkte rücken auf
                l.Add(new(Einfach(Wert(x.Elements["/Title"])), seite, seite is null ? [] : wohin!.Value.Angaben, adresse, Kopie(x.Elements["/C"]), Einfach(Wert(x.Elements["/F"])), x.Elements.GetInteger("/Count") > 0, kinder));
            }
            return l;
        }
        int Setzen(PdfDictionary oben, List<Eintrag> kinder)
        {
            var sicht = kinder.Count; PdfDictionary? vor = null;
            foreach (var e in kinder)
            {
                var n = new PdfDictionary(ziel); ziel.Internals.AddObject(n); n.Elements["/Title"] = e.Titel ?? new PdfString(""); n.Elements["/Parent"] = oben.Reference;
                if (e.Seite is { } s) n.Elements["/Dest"] = new PdfArray(ziel, [s.Reference!, .. e.Angaben.Select(a => a.Clone())]);
                if (e.Adresse is { } u) { var a = new PdfDictionary(ziel); a.Elements["/S"] = new PdfName("/URI"); a.Elements["/URI"] = u; n.Elements["/A"] = a; }
                if (e.Farbe is { } c) n.Elements["/C"] = c;
                if (e.Stil is { } f) n.Elements["/F"] = f;
                if (vor is null) oben.Elements["/First"] = n.Reference; else { vor.Elements["/Next"] = n.Reference; n.Elements["/Prev"] = vor.Reference; }
                if (e.Kinder.Count > 0) { var k = Setzen(n, e.Kinder); n.Elements["/Count"] = new PdfInteger(e.Offen ? k : -k); if (e.Offen) sicht += k; }
                vor = n;
            }
            if (vor is not null) oben.Elements["/Last"] = vor.Reference;
            return sicht;
        }
    }

    // ---------- Anlagen ----------

    /// <summary>Angehängte Dateien: Name und Dateiangabe (Namensbaum im Katalog).</summary>
    internal static List<(string Name, PdfItem Datei)> AnlagenVon(PdfDocument d)
    {
        var l = new List<(string, PdfItem)>(); var gesehen = new HashSet<PdfObject>(ReferenceEqualityComparer.Instance); var st = new Stack<PdfItem?>();
        st.Push((Wert(d.Internals.Catalog.Elements["/Names"]) as PdfDictionary)?.Elements["/EmbeddedFiles"]);
        while (st.TryPop(out var x))
        {
            if (Wert(x) is not PdfDictionary k || !gesehen.Add(k)) continue;
            if (Wert(k.Elements["/Kids"]) is PdfArray kids) foreach (var e in kids.Elements) st.Push(e);
            if (Wert(k.Elements["/Names"]) is PdfArray n)
                for (var i = 0; i + 1 < n.Elements.Count; i += 2) if (Einfach(Wert(n.Elements[i])) is PdfString s && Wert(n.Elements[i + 1]) is PdfDictionary) l.Add((s.Value, n.Elements[i + 1]));
        }
        return l;
    }

    /// <summary>Anlagen gehören zum ganzen Dokument und bleiben auch, wenn Seiten fehlen – das wird vorher und nachher gesagt (<see cref="PdfBestand.AnlagenHinweis"/>).</summary>
    void Anlagen(List<PdfDocument> quellen)
    {
        var alle = new SortedDictionary<string, PdfItem>(StringComparer.Ordinal); var zugehoerig = new PdfArray(ziel);
        foreach (var d in quellen)
        {
            foreach (var (name, datei) in AnlagenVon(d))
            {
                var n = name; for (var i = 2; alle.ContainsKey(n); i++) n = $"{Path.GetFileNameWithoutExtension(name)} ({i}){Path.GetExtension(name)}";
                if (Kopie(datei) is { } k) alle[n] = k;
            }
            if (Wert(d.Internals.Catalog.Elements["/AF"]) is PdfArray af) foreach (var e in af.Elements) if (Kopie(e) is { } k) zugehoerig.Elements.Add(k);
        }
        if (alle.Count > 0)
        {
            var liste = new PdfArray(ziel); foreach (var (n, k) in alle) { liste.Elements.Add(new PdfString(n, n.All(char.IsAscii) ? PdfStringEncoding.RawEncoding : PdfStringEncoding.Unicode)); liste.Elements.Add(k); }
            var baum = new PdfDictionary(ziel); baum.Elements["/Names"] = liste; var namen = new PdfDictionary(ziel); namen.Elements["/EmbeddedFiles"] = baum; ziel.Internals.Catalog.Elements["/Names"] = namen;
        }
        if (zugehoerig.Elements.Count > 0) ziel.Internals.Catalog.Elements["/AF"] = zugehoerig;
    }

    // ---------- Ebenen ----------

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

    /// <summary>Ausgeblendete Ebenen bleiben ausgeblendet – ohne diese Angaben würden sie plötzlich sichtbar.</summary>
    void Ebenen(List<PdfDocument> quellen)
    {
        if (_ebenen.Count == 0) return;
        var alle = new PdfArray(ziel); var aus = new PdfArray(ziel); var folge = new PdfArray(ziel);
        foreach (var d in quellen)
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
        }
        if (alle.Elements.Count == 0) return;
        var anzeige = new PdfDictionary(ziel); anzeige.Elements["/Order"] = folge; anzeige.Elements["/OFF"] = aus;
        var oc = new PdfDictionary(ziel); oc.Elements["/OCGs"] = alle; oc.Elements["/D"] = anzeige; ziel.Internals.Catalog.Elements["/OCProperties"] = oc;
    }
}
