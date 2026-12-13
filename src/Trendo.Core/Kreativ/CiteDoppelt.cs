using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Trendo.Core.Kreativ;

/// <summary>T-0829f2: Doppelte Quellen erkennen und zusammenführen. Doppelt ist nur, was sich in keiner Angabe widerspricht; worin sich zwei Einträge trotzdem unterscheiden,
/// entscheidet die Person, und was sie nicht übernimmt, bleibt als Notiz stehen.</summary>
public static partial class CiteKit
{
    /// <summary>Die Angaben einer Quelle in der Reihenfolge, in der sie beim Zusammenführen gezeigt werden (Schlüssel wie im Dokument).</summary>
    public static readonly IReadOnlyList<(string Key, string Label, Func<Source, string> Get, Func<Source, string, Source> Set)> Fields =
    [
        ("kind", "Art", s => s.Kind, (s, v) => s with { Kind = v }), ("authors", "Autorin / Autor", s => s.Authors, (s, v) => s with { Authors = v }), ("editors", "Herausgeber", s => s.Editors, (s, v) => s with { Editors = v }),
        ("title", "Titel", s => s.Title, (s, v) => s with { Title = v }), ("year", "Jahr", s => s.Year, (s, v) => s with { Year = v }), ("journal", "Zeitschrift, Sammelband oder Webseite", s => s.Journal, (s, v) => s with { Journal = v }),
        ("volume", "Jahrgang (Band)", s => s.Volume, (s, v) => s with { Volume = v }), ("issue", "Heft", s => s.Issue, (s, v) => s with { Issue = v }), ("pages", "Seiten", s => s.Pages, (s, v) => s with { Pages = v }),
        ("publisher", "Verlag", s => s.Publisher, (s, v) => s with { Publisher = v }), ("place", "Ort", s => s.Place, (s, v) => s with { Place = v }), ("edition", "Auflage", s => s.Edition, (s, v) => s with { Edition = v }),
        ("isbn", "ISBN", s => s.Isbn, (s, v) => s with { Isbn = v }), ("doi", "DOI", s => s.Doi, (s, v) => s with { Doi = v }), ("url", "Adresse (URL)", s => s.Url, (s, v) => s with { Url = v }), ("accessed", "Abgerufen am", s => s.Accessed, (s, v) => s with { Accessed = v }),
    ];

    /// <summary>ISBN ohne Striche; zehnstellige werden dreizehnstellig, damit beide Schreibweisen derselben Ausgabe gleich sind. Leer, wenn es keine ist.</summary>
    public static string NormIsbn(string? isbn)
    {
        var t = new string((isbn ?? "").Where(c => char.IsAsciiDigit(c) || c is 'x' or 'X').ToArray()).ToUpperInvariant();
        if (t.Length == 13) return t.Contains('X') ? "" : t; if (t.Length != 10 || t[..9].Contains('X')) return "";
        var z = "978" + t[..9]; var sum = 0; for (var i = 0; i < 12; i++) sum += (z[i] - '0') * (i % 2 == 0 ? 1 : 3); return z + (10 - sum % 10) % 10;
    }

    [GeneratedRegex(@"^(\d{2,9})–(\d{1,8})$", RegexOptions.CultureInvariant)] private static partial Regex KurzeSeitenRx();
    /// <summary>„2“, „2.“, „2. Aufl.“, „2nd ed.“ – nur die Nummer. Mit einem Zusatz („2., überarbeitete Auflage“) bleibt es eine eigene Angabe.</summary>
    [GeneratedRegex(@"^\s*(\d{1,4})\s*(?:\.|st|nd|rd|th)?\s*(?:Aufl(?:\.|age)?|ed(?:\.|ition)?)?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex AuflageRx();

    /// <summary>Vergleichswerte einer Quelle, einmal berechnet.</summary>
    sealed class Merkmale
    {
        public readonly string Art, Doi, Isbn, Url, Titel, TitelU, Jahr, Werk, WerkU, Band, Heft, Seiten, Auflage; public readonly (string Nach, string NachU, string Vor, string VorU)[] Personen, Hrsg; public readonly bool MehrP, MehrH;
        public Merkmale(Source s)
        {
            static string N(string v) => NormTitle(v).Replace(" ", "");
            Art = s.Kind; Doi = NormDoi(s.Doi); Isbn = NormIsbn(s.Isbn); Url = NormUrl(s.Url); Titel = NormTitle(s.Title); TitelU = NormTitle(Umlaute(s.Title)); Jahr = N(s.Year); Werk = NormTitle(s.Journal); WerkU = NormTitle(Umlaute(s.Journal)); Band = N(s.Volume); Heft = N(s.Issue);
            Seiten = SeitenGanz(PageRange(s.Pages).Replace(" ", "").ToLowerInvariant()); Auflage = AuflageRx().Match(s.Edition) is { Success: true } a ? a.Groups[1].Value.TrimStart('0') is "1" or "" ? "" : a.Groups[1].Value.TrimStart('0') : N(s.Edition);
            (Personen, MehrP) = P(s.Authors); (Hrsg, MehrH) = P(s.Editors);
            static ((string, string, string, string)[], bool) P(string v) { var l = People(v); return ([.. l.Where(p => !IsMore(p)).Select(p => (N(p.Last), N(Umlaute(p.Last)), N(p.First), N(Umlaute(p.First))))], l.Any(IsMore)); }
        }
        /// <summary>„Müller“ und „Mueller“: zweite Vergleichsform mit ausgeschriebenen Umlauten. „Muller“ erkennt weiter die erste.</summary>
        static string Umlaute(string v) => v.Normalize(NormalizationForm.FormC).Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("Ä", "Ae").Replace("Ö", "Oe").Replace("Ü", "Ue");
        /// <summary>„1234–45“ meint 1234–1245.</summary>
        static string SeitenGanz(string s) => KurzeSeitenRx().Match(s) is { Success: true } m && m.Groups[1].Value is var von && m.Groups[2].Value is var bis && bis.Length < von.Length && string.CompareOrdinal(von[..^bis.Length] + bis, von) > 0 ? von + "–" + von[..^bis.Length] + bis : s;

        public string Alles => string.Join('\u001F', Art, Doi, Isbn, Url, Titel, TitelU, Jahr, Werk, WerkU, Band, Heft, Seiten, Auflage, string.Join('|', Personen), MehrP, string.Join('|', Hrsg), MehrH);

        static bool Passt(string a, string b) => a.Length == 0 || b.Length == 0 || a == b;
        /// <summary>„Z. Gartenbau“ und „Zeitschrift für Gartenbau“: jedes Wort der kürzeren Form beginnt, der Reihe nach, ein Wort der längeren.</summary>
        static bool WerkPasst(string a, string b)
        {
            if (Passt(a, b)) return true; var (k, l) = (a.Split(' '), b.Split(' ')); if (k.Length > l.Length || k.Length == l.Length && a.Length > b.Length) (k, l) = (l, k);
            if (k.Length < 2) return false; var i = 0; foreach (var w in l) if (i < k.Length && w.StartsWith(k[i], StringComparison.Ordinal)) i++; return i == k.Length && l[0].StartsWith(k[0], StringComparison.Ordinal);
        }
        /// <summary>Nur die erste Seite angegeben passt zum ganzen Bereich.</summary>
        static bool SeitenPasst(string a, string b) => Passt(a, b) || a.StartsWith(b + "–", StringComparison.Ordinal) || b.StartsWith(a + "–", StringComparison.Ordinal);
        static bool PersonenPasst((string Nach, string NachU, string Vor, string VorU)[] a, bool mehrA, (string Nach, string NachU, string Vor, string VorU)[] b, bool mehrB)
        {
            if (a.Length == 0 || b.Length == 0) return true; if (a.Length != b.Length && !(a.Length < b.Length ? mehrA : mehrB)) return false;
            for (var i = 0; i < Math.Min(a.Length, b.Length); i++)
                if (a[i].Nach != b[i].Nach && a[i].NachU != b[i].NachU || !Vorname(a[i].Vor, b[i].Vor) && !Vorname(a[i].VorU, b[i].VorU)) return false;
            return true;
            static bool Vorname(string x, string y) => x.Length == 0 || y.Length == 0 || x[0] == y[0] && (x.Length < 3 || y.Length < 3 || x.StartsWith(y[..3], StringComparison.Ordinal)); // „E.“ passt zu „Erika“, „Eva“ nicht
        }

        public bool Widerspricht(Merkmale o) => !(Passt(Doi, o.Doi) && Passt(Isbn, o.Isbn) && Passt(Jahr, o.Jahr) && Passt(Band, o.Band) && Passt(Heft, o.Heft) && Passt(Auflage, o.Auflage) && SeitenPasst(Seiten, o.Seiten)
            && (Art != o.Art || WerkPasst(Werk, o.Werk) || WerkPasst(WerkU, o.WerkU)) && PersonenPasst(Personen, MehrP, o.Personen, o.MehrP) && PersonenPasst(Hrsg, MehrH, o.Hrsg, o.MehrH));

        /// <summary>Dieselbe Quelle? Ein gleicher Titel allein reicht nicht: Dazu muss Person, Jahr, Werk oder Seite stimmen.</summary>
        public bool Doppelt(Merkmale o)
        {
            if (Widerspricht(o)) return false;
            if (Doi.Length > 0 && Doi == o.Doi || Url.Length > 0 && Url == o.Url || Isbn.Length > 0 && Isbn == o.Isbn && Art == "buch" && o.Art == "buch") return true; // die ISBN eines Sammelbands teilen sich viele Beiträge
            static bool G(string a, string b) => a.Length > 0 && a == b;
            return Titel.Length > 3 && (Titel == o.Titel || TitelU == o.TitelU) && Art == o.Art && (G(Jahr, o.Jahr) || Personen.Length > 0 && o.Personen.Length > 0 || Hrsg.Length > 0 && o.Hrsg.Length > 0 || Werk.Length > 0 && o.Werk.Length > 0 || G(Seiten, o.Seiten));
        }
    }

    /// <summary>Gruppen doppelter Quellen: gleiche DOI, ISBN oder Adresse, oder gleicher Titel mit einer weiteren gleichen Angabe – und kein Widerspruch in DOI, ISBN, Jahr, Personen, Zeitschrift, Band, Heft, Auflage oder Seiten.
    /// Innerhalb einer Gruppe passt jeder Eintrag zu jedem; über einen Dritten werden nie zwei verschiedene verbunden.</summary>
    public static List<List<Source>> Duplicates(IReadOnlyList<Source> sources)
    {
        var gruppen = new List<(List<Source> L, List<Merkmale> M)>(); var nach = new Dictionary<string, List<int>>(StringComparer.Ordinal); var gleich = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var s in sources)
        {
            var m = new Merkmale(s); var alles = m.Alles;
            // wortgleiche Einträge in einem Schritt – auch bei tausenden gleichen Titeln schnell
            if (gleich.TryGetValue(alles, out var at) && m.Doppelt(m)) { gruppen[at].L.Add(s); continue; }
            var schluessel = new List<string>(4); if (m.Doi.Length > 0) schluessel.Add("d" + m.Doi); if (m.Isbn.Length > 0) schluessel.Add("i" + m.Isbn); if (m.Url.Length > 0) schluessel.Add("u" + m.Url); if (m.Titel.Length > 3) { schluessel.Add("t" + m.Titel); if (m.TitelU != m.Titel) schluessel.Add("t" + m.TitelU); }
            var ziel = -1;
            foreach (var k in schluessel) if (nach.TryGetValue(k, out var l)) foreach (var g in l) if ((ziel < 0 || g < ziel) && gruppen[g].M.TrueForAll(m.Doppelt)) { ziel = g; break; }
            if (ziel < 0) { ziel = gruppen.Count; gruppen.Add(([], [])); }
            gruppen[ziel].L.Add(s); gruppen[ziel].M.Add(m); gleich.TryAdd(alles, ziel);
            foreach (var k in schluessel) { if (!nach.TryGetValue(k, out var l)) nach[k] = l = []; if (l.Count == 0 || l[^1] != ziel) l.Add(ziel); }
        }
        return [.. gruppen.Where(g => g.L.Count > 1).Select(g => g.L)];
    }

    /// <summary>Reihenfolge, in der die Einträge beim Zusammenführen gelten: der vollständigste zuerst, KI-Angaben zuletzt.</summary>
    static List<Source> Rang(IReadOnlyList<Source> same) => [.. same.OrderBy(s => FromKi(s) ? 1 : 0).ThenByDescending(s => Fields.Count(f => f.Get(s).Trim().Length > 0))];

    /// <summary>Angaben, in denen sich die Einträge unterscheiden, mit allen vorkommenden Werten (der vorgeschlagene zuerst). Reine Lücken zählen nicht.</summary>
    public static List<(string Key, string Label, List<string> Values)> Differences(IReadOnlyList<Source> same)
    {
        var order = Rang(same); var res = new List<(string, string, List<string>)>();
        foreach (var f in Fields) if (order.Select(s => f.Get(s).Trim()).Where(v => v.Length > 0).Distinct().ToList() is { Count: > 1 } v) res.Add((f.Key, f.Label, v));
        return res;
    }

    public const string NichtUebernommen = "Beim Zusammenführen nicht übernommen:";

    /// <summary>Aus mehreren Einträgen derselben Quelle wird einer. <paramref name="choice"/> nennt je Angabe den gewählten Wert; ohne Wahl gilt der vollständigste Eintrag, die übrigen füllen Lücken.
    /// Schlagwörter, Sammlungen, Notizen und Anhänge kommen zusammen. Jeder Wert, der nicht übernommen wird, steht danach in den Notizen.</summary>
    public static Source Merge(IReadOnlyList<Source> same, IReadOnlyDictionary<string, string>? choice = null)
    {
        if (same.Count == 0) throw new ArgumentException("Nichts zum Zusammenführen.", nameof(same));
        var order = Rang(same); var top = order[0]; var res = top; var rest = new List<string>(); var von = new HashSet<Source>(ReferenceEqualityComparer.Instance);
        foreach (var (key, label, get, set) in Fields)
        {
            var werte = order.Select(s => get(s).Trim()).Where(v => v.Length > 0).Distinct().ToList(); if (werte.Count == 0) continue;
            var nimm = choice is not null && choice.TryGetValue(key, out var c) ? werte.Contains(c.Trim()) ? c.Trim() : throw new ArgumentException($"„{label}“: Diesen Wert hat keiner der Einträge.") : werte[0];
            res = set(res, nimm); if (key != "kind") von.Add(order.First(s => get(s).Trim() == nimm)); // Herkunft: wer Angaben beigesteuert hat, bleibt genannt
            rest.AddRange(werte.Where(v => v != nimm).Select(v => $"{label}: {(key == "kind" ? Kinds.FirstOrDefault(k => k.Id == v).Label ?? v : v)}"));
        }
        var herkunft = order.Where(von.Contains).Select(s => s.Origin).Where(o => o.Length > 0).Distinct().ToList();
        rest.AddRange(order.Select(s => s.Origin).Where(o => o.Length > 0 && !herkunft.Contains(o)).Distinct().Select(o => "Herkunft: " + o));
        var notizen = order.Select(s => s.Notes.Trim()).Where(n => n.Length > 0).Distinct(); if (rest.Count > 0) notizen = notizen.Append(NichtUebernommen + "\n" + string.Join('\n', rest));
        return res with
        {
            Tags = OneEach(order.SelectMany(s => Lines(s.Tags))), Collections = OneEach(order.SelectMany(s => Lines(s.Collections))), Files = string.Join('\n', order.SelectMany(s => Lines(s.Files)).Distinct(StringComparer.OrdinalIgnoreCase)),
            Notes = string.Join("\n\n", notizen), Origin = string.Join(" + ", herkunft),
        };
    }
}
