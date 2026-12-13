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
    public static string OneEach(IEnumerable<string> list) => string.Join('\n', list.Select(x => KreativSafe.Cut(OneLine(x), 80)).Where(x => x.Length > 0).Distinct(StringComparer.CurrentCultureIgnoreCase));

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
        foreach (var g in list.Select((s, i) => (s, i)).Where(x => Regex.IsMatch(x.s.Year.Trim(), @"^\d{4}$")).Select(x => (x.s, x.i, Who: string.Join('|', Lead(x.s).Select(p => p.Last + "," + p.First)).ToLower(De)))
            .Where(x => x.Who.Length > 0).GroupBy(x => (x.Who, x.s.Year.Trim())).Where(g => g.Skip(1).Any()).ToList())
        {
            var n = 0; foreach (var x in g.OrderBy(x => x.s.Title, cmp)) { var letters = ""; for (var k = n++ + 1; k > 0; k = (k - 1) / 26) letters = (char)('a' + (k - 1) % 26) + letters; list[x.i] = x.s with { Year = x.s.Year.Trim() + letters }; }
        }
        return list;
    }

    // ---------- Doppelte zusammenführen ----------

    /// <summary>Aus mehreren Einträgen derselben Quelle wird einer: der vollständigste gilt, die übrigen füllen nur Lücken. Schlagwörter, Sammlungen, Notizen und Anhänge kommen zusammen.</summary>
    public static Source Merge(IReadOnlyList<Source> same)
    {
        if (same.Count == 0) throw new ArgumentException("Nichts zum Zusammenführen.", nameof(same));
        static int Full(Source s) => new[] { s.Authors, s.Editors, s.Title, s.Year, s.Publisher, s.Place, s.Edition, s.Journal, s.Volume, s.Issue, s.Pages, s.Url, s.Doi, s.Accessed }.Count(v => v.Trim().Length > 0);
        // eine KI-Angabe verdrängt nie eine andere
        var order = same.OrderBy(s => FromKi(s) ? 1 : 0).ThenByDescending(Full).ToList(); var top = order[0];
        string Fill(Func<Source, string> f) => order.Select(f).FirstOrDefault(v => v.Trim().Length > 0) ?? "";
        var res = top with
        {
            Authors = Fill(s => s.Authors), Editors = Fill(s => s.Editors), Title = Fill(s => s.Title), Year = Fill(s => s.Year), Publisher = Fill(s => s.Publisher), Place = Fill(s => s.Place), Edition = Fill(s => s.Edition), Journal = Fill(s => s.Journal),
            Volume = Fill(s => s.Volume), Issue = Fill(s => s.Issue), Pages = Fill(s => s.Pages), Url = Fill(s => s.Url), Doi = Fill(s => s.Doi), Accessed = Fill(s => s.Accessed),
            Tags = OneEach(order.SelectMany(s => Lines(s.Tags))), Collections = OneEach(order.SelectMany(s => Lines(s.Collections))), Files = string.Join('\n', order.SelectMany(s => Lines(s.Files)).Distinct(StringComparer.OrdinalIgnoreCase)),
            Notes = string.Join("\n\n", order.Select(s => s.Notes.Trim()).Where(n => n.Length > 0).Distinct()),
        };
        // Herkunft: wer Angaben beigesteuert hat, bleibt genannt
        var froms = order.Where(s => s.Origin.Length > 0 && (ReferenceEquals(s, top) || Full(res) > Full(top))).Select(s => s.Origin).Distinct().ToList();
        return res with { Origin = string.Join(" + ", froms) };
    }

    // ---------- Herkunft ----------

    /// <summary>So beginnt die Herkunft einer Angabe, die eine KI gemacht hat.</summary>
    public const string KiOrigin = "KI";
    /// <summary>Stammen Angaben dieser Quelle von einer KI und hat sie noch niemand geprüft?</summary>
    public static bool FromKi(Source s) => Regex.IsMatch(s.Origin, @"(^|\+ )KI\b(?! · von dir geprüft)");
    public static string Checked(string origin, DateTime at) => Regex.Replace(origin, @"(^|\+ )KI\b(?! · von dir geprüft)", $"$1KI · von dir geprüft am {at:dd.MM.yyyy}");

    const string ByHand = " · danach von Hand geändert";
    /// <summary>Wer Angaben aus dem Netz oder aus einer Datei ändert, hat nicht mehr genau das, was dort stand.</summary>
    public static string Edited(string origin) => origin.Length == 0 || origin.EndsWith(ByHand, StringComparison.Ordinal) ? origin : origin + ByHand;

    static string Facts(Source s) => string.Join('\u001F', s.Kind, s.Authors, s.Editors, s.Title, s.Year, s.Publisher, s.Place, s.Edition, s.Journal, s.Volume, s.Issue, s.Pages, s.Url, s.Doi, s.Accessed);

    /// <summary>Haben sich die Angaben selbst geändert – nicht nur Notizen, Schlagwörter, Sammlungen oder Anhänge?</summary>
    public static bool SameFacts(Source a, Source b) => Facts(a) == Facts(b);

    /// <summary>Kennung einer Angabe, die Trendo selbst geholt hat. Sie gilt nur für genau diesen Inhalt: Ändert die KI danach etwas daran, zählt sie nicht mehr.</summary>
    public static string OwnKey(Source s) => "q\u001F" + s.Id + "\u001F" + s.Origin + "\u001F" + s.Notes + "\u001F" + Facts(s);
    public static string OwnKey(Quote q) => string.Join('\u001F', "z", q.Id, q.SourceId, q.Text, q.Page, q.Note);

    /// <summary>Prüft, was eine KI am Dokument geändert hat: Neue oder geänderte Quellenangaben und Zitate müssen als KI-Angabe gekennzeichnet sein. <paramref name="own"/> = Kennungen (<see cref="OwnKey(Source)"/>) der Angaben, die Trendo selbst aus Crossref, einer Datei oder dem Recherche-Studio geholt hat.</summary>
    /// <returns>null = in Ordnung, sonst ein Satz für die Person.</returns>
    public static string? KiProblem(IReadOnlyList<Source> before, IReadOnlyList<Quote> quotesBefore, IReadOnlyList<Source> after, IReadOnlyList<Quote> quotesAfter, IReadOnlySet<string> own)
    {
        var had = before.GroupBy(s => s.Id).ToDictionary(g => g.Key, g => g.First()); var empty = Facts(new Source());
        foreach (var s in after)
        {
            var old = had.GetValueOrDefault(s.Id);
            if (s.Files != (old?.Files ?? "")) return "Anhänge legst nur du selbst an.";
            if (old is null && own.Contains(OwnKey(s))) continue;
            if (s.Notes != (old?.Notes ?? "") && !KiNotiz(s.Notes, old?.Notes ?? "")) return "Deine Notizen bleiben: Die KI darf nur etwas anhängen, und ihr Zusatz muss mit „KI“ beginnen. Nichts wurde übernommen.";
            if (own.Contains(OwnKey(s)) || (old is null ? Facts(s with { Kind = "buch", Accessed = "" }) == empty && s.Origin.Length == 0 : Facts(s) == Facts(old) && s.Origin == old.Origin)) continue;
            if (!KiHerkunft(s.Origin, old?.Origin ?? "")) return $"Die Angaben zu „{Short(s.Title)}“ kommen von der KI und müssen so gekennzeichnet sein (Herkunft beginnt mit „KI“). Nichts wurde übernommen.";
        }
        var quotes = quotesBefore.GroupBy(q => q.Id).ToDictionary(g => g.Key, g => g.First());
        foreach (var q in quotesAfter)
            if (!(quotes.TryGetValue(q.Id, out var o) && o == q) && !own.Contains(OwnKey(q)) && !q.Note.StartsWith(KiOrigin, StringComparison.Ordinal)) return "Ein Zitat von der KI muss so gekennzeichnet sein (Notiz beginnt mit „KI“). Nichts wurde übernommen.";
        return null;
    }

    /// <summary>Kennzeichnet diese Herkunft die Angabe ehrlich als KI-Angabe? Erlaubt sind „KI …“ allein oder hinter der unveränderten alten Herkunft – kein behaupteter Abruf, kein „geprüft“.</summary>
    static bool KiHerkunft(string neu, string alt)
    {
        if (neu == alt) return Regex.IsMatch(alt, @"(^|\+ )KI\b(?! · von dir geprüft)");
        var rest = alt.Length > 0 && neu.StartsWith(alt + " + ", StringComparison.Ordinal) ? neu[(alt.Length + 3)..] : neu;
        return Regex.IsMatch(rest, @"^KI\b") && !rest.Contains(" + ", StringComparison.Ordinal) && !rest.Contains("geprüft", StringComparison.OrdinalIgnoreCase) && !rest.Contains(ByHand, StringComparison.Ordinal);
    }
    /// <summary>Notiz nach einer KI-Änderung: Was dastand, bleibt vorn stehen; der Zusatz beginnt in einer neuen Zeile mit „KI“.</summary>
    static bool KiNotiz(string neu, string alt) => neu.StartsWith(alt, StringComparison.Ordinal) && Regex.IsMatch(neu[alt.Length..], alt.Trim().Length == 0 ? @"^\s*KI\b" : @"^[ \t\r]*\n\s*KI\b");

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
