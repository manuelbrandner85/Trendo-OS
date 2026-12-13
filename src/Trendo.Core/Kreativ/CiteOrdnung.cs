using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Trendo.Core.Kreativ;

/// <summary>T-0829f: Was „Recherche mit Quellen“ über das reine Zitieren hinaus braucht – Sammlungen und Schlagwörter, Suchen und Sortieren, Doppelte zusammenführen,
/// Herausgeber, 2024a/2024b, sicheres Lesen fremder Dateien und die Regel, dass Angaben einer KI als solche erkennbar bleiben.</summary>
public static partial class CiteKit
{
    /// <summary>Platzhalter für ein Sternchen, das zum Titel gehört und keine Kursivmarke ist.</summary>
    const string Star = "";

    static readonly (string Tex, string Sign)[] TexWords =
        [(@"\textasciitilde", "\u0004"), (@"\textasciicircum", "^"), (@"\textendash", "–"), (@"\textemdash", "—"), (@"\ldots", "…"), (@"\dots", "…"), (@"\-", ""), (@"\/", "")];

    static Source Masked(Source s)
    {
        static string M(string v) => v.IndexOfAny(['*', '\n', '\r']) < 0 ? v : v.Replace("*", Star).Replace("\r", "").Replace('\n', ' ');
        return s with { Authors = M(s.Authors), Editors = M(s.Editors), Title = M(s.Title), Year = M(s.Year), Publisher = M(s.Publisher), Place = M(s.Place), Edition = M(s.Edition), Journal = M(s.Journal), Volume = M(s.Volume), Issue = M(s.Issue), Pages = M(s.Pages), Url = M(s.Url), Doi = M(s.Doi) };
    }

    /// <summary>Text mit Kursivmarken in Stücke zerlegt; „\*“ ist ein gewöhnliches Sternchen.</summary>
    public static List<(string Text, bool Italic)> Spans(string md)
    {
        var res = new List<(string, bool)>(); var on = false;
        foreach (var part in (md ?? "").Replace("\\*", Star).Split('*')) { if (part.Length > 0) res.Add((part.Replace(Star, "*"), on)); on = !on; }
        return res;
    }

    /// <summary>Unter wem die Quelle steht: die Autoren, ohne Autor die Herausgeber (beim Beitrag im Sammelband stehen die Herausgeber beim Band).</summary>
    public static IReadOnlyList<Person> Lead(Source s) => s.Authors.Trim().Length > 0 || s.Kind == "beitrag" ? People(s.Authors) : People(s.Editors);

    static string PlacePublisher(Source s) => s.Place.Trim().Length > 0 && s.Publisher.Trim().Length > 0 ? $"{s.Place.Trim()}: {s.Publisher.Trim()}" : s.Publisher.Trim() + s.Place.Trim();

    static string EditorsApa(IReadOnlyList<Person> ps)
    {
        static string N(Person p) => p.First.Length == 0 ? p.Last : $"{Initials(p.First)} {p.Last}";
        if (More(ps)) return string.Join(", ", ps.Take(ps.Count - 1).Select(N)) + " et al.";
        var n = ps.Select(N).ToList();
        return n.Count switch { 1 => n[0], 2 => $"{n[0]} & {n[1]}", _ => string.Join(", ", n.Take(n.Count - 1)) + ", & " + n[^1] };
    }

    static string EditorsDin(IReadOnlyList<Person> ps) => More(ps) || ps.Count > 3 ? DinOther(ps[0]) + " u. a." : ps.Count == 1 ? DinOther(ps[0]) : string.Join(", ", ps.Take(ps.Count - 1).Select(DinOther)) + " und " + DinOther(ps[^1]);

    /// <summary>Kurztitel für den Beleg im Text: am Wortende gekürzt.</summary>
    static string Short(string title)
    {
        var t = Regex.Replace(title.Trim(), @"\s+", " "); if (new StringInfo(t).LengthInTextElements <= 40) return t;
        var cut = KreativSafe.Cut(t, 40); var sp = cut.LastIndexOf(' '); return (sp > 15 ? cut[..sp] : cut).TrimEnd(' ', ',', ':', '–', '-') + " …";
    }

    // ---------- Schlagwörter, Sammlungen, Anhänge ----------

    /// <summary>Einträge einer Liste, je Zeile einer.</summary>
    public static List<string> Lines(string? list) => [.. (list ?? "").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0)];

    /// <summary>Eine Liste ohne Leeres und Doppeltes (Groß- und Kleinschreibung zählt nicht).</summary>
    public static string OneEach(IEnumerable<string> list) => string.Join('\n', list.Select(OneLine).Where(x => x.Length > 0).Distinct(StringComparer.CurrentCultureIgnoreCase));

    public static bool Has(string list, string entry) => Lines(list).Contains(entry, StringComparer.CurrentCultureIgnoreCase);

    // ---------- Suchen und Sortieren ----------

    public static readonly IReadOnlyList<(string Id, string Label)> SortKeys = [("person", "Person"), ("titel", "Titel"), ("jahr", "Jahr"), ("art", "Art")];

    /// <summary>Alle Wörter müssen vorkommen – in Angaben, Notizen oder Schlagwörtern. Umlaute und Akzente dürfen fehlen.</summary>
    public static List<Source> Search(IEnumerable<Source> sources, string? query)
    {
        var words = NormTitle(query).Split(' ', StringSplitOptions.RemoveEmptyEntries); var list = sources as List<Source> ?? [.. sources];
        if (words.Length == 0) return list;
        return [.. list.Where(s => { var text = NormTitle(string.Join(' ', s.Title, s.Authors, s.Editors, s.Year, s.Journal, s.Publisher, s.Place, s.Doi, s.Url, s.Notes, s.Tags, s.Collections)); return words.All(w => text.Contains(w, StringComparison.Ordinal)); })];
    }

    public static List<Source> Sort(IEnumerable<Source> sources, string key, bool down)
    {
        var cmp = StringComparer.Create(De, CompareOptions.IgnoreCase); var list = Sorted(sources);
        Func<Source, string> by = key switch { "titel" => s => s.Title.Trim(), "jahr" => s => s.Year.Trim(), "art" => s => Kinds.FirstOrDefault(k => k.Id == s.Kind).Label ?? "", _ => SortKey };
        // Leeres immer ans Ende, egal in welche Richtung
        var full = list.Where(s => by(s).Length > 0); return [.. down ? full.OrderByDescending(by, cmp) : full.OrderBy(by, cmp), .. list.Where(s => by(s).Length == 0)];
    }

    /// <summary>Gleiche Personen im gleichen Jahr werden unterscheidbar: 2024a, 2024b (nach Titel). Nur für die Ausgabe, die gespeicherten Angaben bleiben.</summary>
    public static List<Source> Distinct(IEnumerable<Source> sources)
    {
        var list = sources.ToList(); var cmp = StringComparer.Create(De, CompareOptions.IgnoreCase);
        foreach (var g in list.Select((s, i) => (s, i)).Where(x => Regex.IsMatch(YearOf(x.s), @"^(\d{4}|o\. ?J\.)$")).Select(x => (x.s, x.i, Who: string.Join('|', Lead(x.s).Select(p => p.Last + "," + p.First)).ToLower(De)))
            .Where(x => x.Who.Length > 0).GroupBy(x => (x.Who, YearOf(x.s).Replace(" ", ""))).Where(g => g.Skip(1).Any()).ToList())
        {
            var n = 0; foreach (var x in g.OrderBy(x => x.s.Title, cmp)) { var letters = ""; for (var k = n++ + 1; k > 0; k = (k - 1) / 26) letters = (char)('a' + (k - 1) % 26) + letters; list[x.i] = x.s with { Year = char.IsDigit(YearOf(x.s)[0]) ? YearOf(x.s) + letters : "o. J.-" + letters }; }
        }
        return list;
    }

    // ---------- Herkunft ----------

    const string ByHand = " · danach von Hand geändert";
    /// <summary>Wer Angaben aus dem Netz oder aus einer Datei ändert, hat nicht mehr genau das, was dort stand.</summary>
    public static string Edited(string origin) => origin.Length == 0 || origin.EndsWith(ByHand, StringComparison.Ordinal) ? origin : origin + ByHand;

    static string Facts(Source s) => string.Join('\u001F', s.Kind, s.Authors, s.Editors, s.Title, s.Year, s.Publisher, s.Place, s.Edition, s.Journal, s.Volume, s.Issue, s.Pages, s.Url, s.Doi, s.Accessed, s.Isbn);

    /// <summary>Haben sich die Angaben selbst geändert – nicht nur Notizen, Schlagwörter, Sammlungen oder Anhänge?</summary>
    public static bool SameFacts(Source a, Source b) => Facts(a) == Facts(b);

    // ---------- fremde Dateien lesen ----------

    /// <summary>Liest eine BibTeX- oder RIS-Datei: höchstens <see cref="MaxBibChars"/> Bytes, keine Verknüpfungen; UTF-8, UTF-16 mit Kennung oder sonst Windows-1252 (ältere Programme).</summary>
    public static string ReadText(string file)
    {
        if (!KreativSafe.LocalFile(file, MaxBibChars) || Verknuepfung.Lesen(file) != Verknuepfung.Art.Daten) throw new InvalidOperationException("Wähle eine BibTeX- oder RIS-Datei auf diesem Rechner (höchstens 5 MB).");
        using var fs = File.OpenRead(file); var buf = new byte[MaxBibChars + 1]; var n = fs.ReadAtLeast(buf, buf.Length, throwOnEndOfStream: false);
        if (n > MaxBibChars) throw new InvalidOperationException("Die Datei ist zu groß (höchstens 5 MB).");
        return Decode(buf.AsSpan(0, n));
    }

    public static string Decode(ReadOnlySpan<byte> b)
    {
        if (b.StartsWith((byte[])[0xEF, 0xBB, 0xBF])) return Encoding.UTF8.GetString(b[3..]);
        if (b.StartsWith((byte[])[0xFF, 0xFE])) return Encoding.Unicode.GetString(b[2..]);
        if (b.StartsWith((byte[])[0xFE, 0xFF])) return Encoding.BigEndianUnicode.GetString(b[2..]);
        try { return new UTF8Encoding(false, true).GetString(b); }
        catch (DecoderFallbackException) { return CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetString(b); }
    }
}
