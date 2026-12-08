using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Trendo.Core.Entwickeln.Doku;

public abstract record DkBlock;
public sealed record DkKopf(int Ebene, string Text, string Anker) : DkBlock;
public sealed record DkAbsatz(string Text) : DkBlock;
public sealed record DkListe(bool Geordnet, int Start, IReadOnlyList<IReadOnlyList<DkBlock>> Punkte) : DkBlock;
/// <summary>Ausrichtung je Spalte: l, c oder r.</summary>
public sealed record DkTabelle(IReadOnlyList<string> Kopf, string Lage, IReadOnlyList<IReadOnlyList<string>> Zeilen) : DkBlock;
public sealed record DkCode(string Sprache, string Text) : DkBlock;
public sealed record DkHinweis(string Art, string Titel, IReadOnlyList<DkBlock> Inhalt) : DkBlock;
public sealed record DkZitat(IReadOnlyList<DkBlock> Inhalt) : DkBlock;
public sealed record DkLinie : DkBlock;
/// <summary>Art: text, fett, kursiv, weg (durchgestrichen), code, link, bild. Bei Bildern ist <see cref="Text"/> die Beschreibung.</summary>
public sealed record DkSpan(string Art, string Text, string Url, IReadOnlyList<DkSpan> Kinder);

/// <summary>T-0825c: Markdown für „Dokumentation schreiben“. Eigener, kleiner Leser mit festen Grenzen. HTML im Text wird nie ausgeführt, sondern als Text gezeigt.</summary>
public static partial class DokuMarkdown
{
    /// <summary>Hinweise: Kennung, deutscher Titel, Name bei GitHub.</summary>
    public static readonly (string Id, string Titel, string GitHub)[] Arten = [("note", "Hinweis", "NOTE"), ("tip", "Tipp", "TIP"), ("important", "Wichtig", "IMPORTANT"), ("warning", "Achtung", "WARNING"), ("danger", "Gefahr", "CAUTION")];
    static string Art(string a) => a.ToLowerInvariant() switch { "tip" or "hint" or "success" or "check" or "example" => "tip", "important" => "important", "warning" or "attention" => "warning", "danger" or "caution" or "error" or "failure" or "bug" => "danger", _ => "note" };
    [GeneratedRegex(@"\A {0,3}(#{1,6})[ \t]+(.+)\z")] private static partial Regex KopfRx();
    [GeneratedRegex(@"\A( *)([-*+]|[0-9]{1,6}[.)])[ \t]+(.*)\z")] private static partial Regex PunktRx();
    [GeneratedRegex(@"\A {0,3}(`{3,}|~{3,})[ \t]*([^`]*)\z")] private static partial Regex ZaunRx();
    [GeneratedRegex(@"\A {0,3}(?:(?:-[ \t]*){3,}|(?:\*[ \t]*){3,}|(?:_[ \t]*){3,})\z", RegexOptions.NonBacktracking)] private static partial Regex LinieRx();
    [GeneratedRegex(@"\A\|?[ \t]*:?-+:?[ \t]*(?:\|[ \t]*:?-+:?[ \t]*)*\|?[ \t]*\z", RegexOptions.NonBacktracking)] private static partial Regex TabelleRx();
    [GeneratedRegex(@"\A(?:!!!|\?\?\?\+?)[ \t]+([A-Za-z]{1,20})(?:[ \t]+[a-z]{1,20}){0,3}(?:[ \t]+""([^""]{0,200})"")?[ \t]*\z")] private static partial Regex HinweisRx();
    [GeneratedRegex(@"\A\[!([A-Za-z]{1,20})\][ \t]*(.{0,200})\z")] private static partial Regex GitHubRx();
    [GeneratedRegex(@"[ \t]*\{[ \t]*#([A-Za-z0-9_\-]{1,80})[^}]{0,80}\}[ \t]*\z")] private static partial Regex AnkerRx();
    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline | RegexOptions.NonBacktracking)] private static partial Regex KommentarRx();

    public static IReadOnlyList<DkBlock> Lesen(string text) => Bloecke([.. text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\t", "    ").Split('\n')], 0, new Dictionary<string, int>());
    static int Einzug(string z) { var n = 0; while (n < z.Length && z[n] == ' ') n++; return n; }
    static string Ohne(string z, int n) => z[Math.Min(n, Einzug(z))..];
    static List<DkBlock> Bloecke(List<string> z, int tiefe, Dictionary<string, int> anker)
    {
        var r = new List<DkBlock>(); var absatz = new List<string>(); void Raus() { var t = KommentarRx().Replace(string.Join("\n", absatz), "").Trim().Replace("\\\n", "\v").Replace('\n', ' '); absatz.Clear(); if (t.Length > 0) r.Add(new DkAbsatz(t)); }
        for (var i = 0; i < z.Count; i++)
        {
            var l = z[i]; if (l.Trim().Length == 0) { Raus(); continue; }
            if (ZaunRx().Match(l) is { Success: true } zaun) { Raus(); var ende = zaun.Groups[1].Value; var ein = Einzug(l); var code = new List<string>(); for (i++; i < z.Count && !(z[i].Trim() is var e && e.Length >= ende.Length && e.All(c => c == ende[0])); i++) code.Add(Ohne(z[i], ein)); r.Add(new DkCode(Sprache(zaun.Groups[2].Value), string.Join("\n", code))); continue; }
            if (KopfRx().Match(l) is { Success: true } k) { Raus(); var t = k.Groups[2].Value.TrimEnd(); t = t.TrimEnd('#') is { } o && (o.Length == 0 || o.EndsWith(' ')) ? o.TrimEnd() : t; var a = ""; if (AnkerRx().Match(t) is { Success: true } m) { a = m.Groups[1].Value; t = t[..m.Index]; } r.Add(new DkKopf(k.Groups[1].Length, t, Frei(anker, a.Length > 0 ? a : Anker(Nur(t))))); continue; }
            if (tiefe < 8 && HinweisRx().Match(l) is { Success: true } h) { Raus(); var innen = new List<string>(); for (i++; i < z.Count && (z[i].Trim().Length == 0 || Einzug(z[i]) >= 4); i++) innen.Add(Ohne(z[i], 4)); i--; var art = Art(h.Groups[1].Value); r.Add(new DkHinweis(art, h.Groups[2] is { Success: true, Value.Length: > 0 } ti ? ti.Value : Arten.First(x => x.Id == art).Titel, Bloecke(innen, tiefe + 1, anker))); continue; }
            if (tiefe < 8 && l.TrimStart().StartsWith('>')) { Raus(); var innen = new List<string>(); for (; i < z.Count && z[i].TrimStart().StartsWith('>'); i++) { var t = z[i].TrimStart()[1..]; innen.Add(t.StartsWith(' ') ? t[1..] : t); } i--; if (GitHubRx().Match(innen[0].Trim()) is { Success: true } g) { var art = Art(g.Groups[1].Value); r.Add(new DkHinweis(art, g.Groups[2].Value is { Length: > 0 } ti ? ti : Arten.First(x => x.Id == art).Titel, Bloecke(innen[1..], tiefe + 1, anker))); } else r.Add(new DkZitat(Bloecke(innen, tiefe + 1, anker))); continue; }
            if (LinieRx().IsMatch(l)) { Raus(); r.Add(new DkLinie()); continue; }
            if (l.Contains('|') && i + 1 < z.Count && z[i + 1].Contains('-') && z[i + 1].Contains('|') && TabelleRx().IsMatch(z[i + 1].Trim())) { Raus(); var kopf = Zellen(l); var lage = string.Concat(Zellen(z[i + 1]).Select(x => x.EndsWith(':') ? x.StartsWith(':') ? 'c' : 'r' : 'l')).PadRight(kopf.Count, 'l'); var zeilen = new List<IReadOnlyList<string>>(); for (i += 2; i < z.Count && z[i].Contains('|') && z[i].Trim().Length > 0; i++) { var c = Zellen(z[i]); zeilen.Add([.. Enumerable.Range(0, kopf.Count).Select(n => n < c.Count ? c[n] : "")]); } i--; r.Add(new DkTabelle(kopf, lage[..kopf.Count], zeilen)); continue; }
            if (tiefe < 8 && PunktRx().Match(l) is { Success: true } p && (absatz.Count == 0 || !char.IsAsciiDigit(p.Groups[2].Value[0]) || p.Groups[2].Value[..^1] == "1"))
            {
                Raus(); var ein = p.Groups[1].Length; var zahl = char.IsAsciiDigit(p.Groups[2].Value[0]); var punkte = new List<IReadOnlyList<DkBlock>>();
                while (i < z.Count && PunktRx().Match(z[i]) is { Success: true } q && q.Groups[1].Length >= ein && q.Groups[1].Length < ein + 2 && char.IsAsciiDigit(q.Groups[2].Value[0]) == zahl)
                {
                    var innen = new List<string> { q.Groups[3].Value }; for (i++; i < z.Count; i++) { if (z[i].Trim().Length == 0) { if (i + 1 < z.Count && Einzug(z[i + 1]) >= ein + 2 && z[i + 1].Trim().Length > 0) { innen.Add(""); continue; } break; } var e = Einzug(z[i]); if (e < ein + 2 && (PunktRx().IsMatch(z[i]) || KopfRx().IsMatch(z[i]) || ZaunRx().IsMatch(z[i]) || e < ein)) break; innen.Add(Ohne(z[i], Math.Max(ein + 2, Math.Min(e, ein + q.Groups[2].Length + 1)))); }
                    punkte.Add(Bloecke(innen, tiefe + 1, anker)); var j = i; while (j < z.Count && z[j].Trim().Length == 0) j++; if (j < z.Count && PunktRx().Match(z[j]) is { Success: true } w && w.Groups[1].Length >= ein && w.Groups[1].Length < ein + 2 && char.IsAsciiDigit(w.Groups[2].Value[0]) == zahl) i = j;
                }
                i--; r.Add(new DkListe(zahl, zahl ? int.Parse(p.Groups[2].Value[..^1], CultureInfo.InvariantCulture) : 1, punkte)); continue;
            }
            if (l.TrimStart().StartsWith("<!--", StringComparison.Ordinal)) { Raus(); while (i < z.Count && !z[i].Contains("-->", StringComparison.Ordinal)) i++; continue; }
            absatz.Add(l.EndsWith("  ", StringComparison.Ordinal) ? l.TrimStart().TrimEnd() + "\\" : l.Trim());
        }
        Raus(); return r;
    }
    static string Sprache(string s) { s = s.Trim().TrimStart('{', '.').Trim(); var n = 0; while (n < s.Length && n < 20 && (char.IsAsciiLetterOrDigit(s[n]) || s[n] is '#' or '+' or '-')) n++; return s[..n].ToLowerInvariant(); }
    static List<string> Zellen(string z) { var r = new List<string>(); var t = z.Trim(); if (t.StartsWith('|')) t = t[1..]; if (t.EndsWith('|') && !t.EndsWith("\\|", StringComparison.Ordinal)) t = t[..^1]; var s = new StringBuilder(); var code = false; for (var i = 0; i < t.Length; i++) if (t[i] == '\\' && i + 1 < t.Length && t[i + 1] == '|') { s.Append('|'); i++; } else if (t[i] == '|' && !code) { r.Add(s.ToString().Trim()); s.Clear(); } else { if (t[i] == '`') code = !code && t.IndexOf('`', i + 1) > 0; s.Append(t[i]); } r.Add(s.ToString().Trim()); return r; }
    /// <summary>Sprungmarke wie bei GitHub: klein, Leerzeichen zu Bindestrich, Satzzeichen weg.</summary>
    public static string Anker(string t) { var a = new string([.. t.Trim().ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_').Select(c => c == ' ' ? '-' : c)]); return a.Length == 0 ? "abschnitt" : a; }
    static string Frei(Dictionary<string, int> da, string a) { if (da.TryAdd(a, 0)) return a; string n; do n = $"{a}-{++da[a]}"; while (!da.TryAdd(n, 0)); return n; }

    [GeneratedRegex(@"\\(?<esc>[\\`*_{}\[\]()#+\-.!|<>~])|(?<!`)(?<t>`{1,3})(?!`)(?<c>[^\n]{1,400}?)(?<!`)\k<t>(?!`)|!\[(?<ba>[^\[\]]{0,300})\]\([ ]?<?(?<bu>[^\s()<>]{1,500})>?(?:[ ]+""[^""\n]{0,200}"")?[ ]?\)(?:\{[^}\n]{0,100}\})?|\[(?<la>[^\[\]]{1,300})\]\([ ]?<?(?<lu>[^\s()<>]{1,500}(?:\([^\s()<>]{0,100}\)[^\s()<>]{0,100})?)>?(?:[ ]+""[^""\n]{0,200}"")?[ ]?\)(?:\{[^}\n]{0,100}\})?|\*\*(?<b>[^\n]{1,600}?)\*\*|(?<!\w)__(?<b2>[^\n]{1,600}?)__(?!\w)|~~(?<s>[^~\n]{1,400})~~|\*(?<i>[^*\s][^*\n]{0,400})\*|(?<!\w)_(?<i2>[^_\s][^_\n]{0,400})_(?!\w)|<?(?<u>https?://[^\s<>""'`()]{1,500}[^\s<>""'`().,;:!?*_])>?", RegexOptions.None, 2000)]
    private static partial Regex InnenRx();
    public static IReadOnlyList<DkSpan> Innen(string t, int tiefe = 0)
    {
        if (tiefe > 4) return [new("text", t, "", [])]; var r = new List<DkSpan>(); var text = new StringBuilder(); void Raus() { if (text.Length > 0) r.Add(new("text", text.ToString(), "", [])); text.Clear(); } var ab = 0; DkSpan Mit(string art, string x, string url = "") { var k = Innen(x, tiefe + 1); return new(art, Nur(k), url, k); }
        try
        {
        foreach (Match m in InnenRx().Matches(t))
        {
            text.Append(t, ab, m.Index - ab); ab = m.Index + m.Length; var g = m.Groups; if (g["esc"].Success) { text.Append(g["esc"].Value); continue; }
            Raus(); r.Add(g["c"].Success ? new("code", g["c"].Value.Trim(), "", []) : g["bu"].Success ? new("bild", g["ba"].Value, g["bu"].Value, []) : g["lu"].Success ? Mit("link", g["la"].Value, g["lu"].Value) : g["b"].Success ? Mit("fett", g["b"].Value) : g["b2"].Success ? Mit("fett", g["b2"].Value) : g["s"].Success ? Mit("weg", g["s"].Value) : g["i"].Success ? Mit("kursiv", g["i"].Value) : g["i2"].Success ? Mit("kursiv", g["i2"].Value) : new("link", g["u"].Value, g["u"].Value, [new("text", g["u"].Value, "", [])]));
        }
        }
        catch (RegexMatchTimeoutException) { System.Diagnostics.Trace.WriteLine("Doku: Auszeichnung dauert zu lange, der Rest bleibt einfacher Text."); }
        text.Append(t, ab, t.Length - ab); Raus(); return r;
    }
    static string Nur(IEnumerable<DkSpan> l) => string.Concat(l.Select(s => s.Text));
    /// <summary>Text ohne Auszeichnung.</summary>
    public static string Nur(string t) => Nur(Innen(t)).Replace('\v', ' ');
    public static IEnumerable<DkBlock> Alle(IEnumerable<DkBlock> l) => l.SelectMany(b => (b switch { DkListe x => Alle(x.Punkte.SelectMany(p => p)), DkHinweis x => Alle(x.Inhalt), DkZitat x => Alle(x.Inhalt), _ => [] }).Prepend(b));
    public static IEnumerable<string> Texte(DkBlock b) => b switch { DkKopf k => [k.Text], DkAbsatz a => [a.Text], DkTabelle t => t.Kopf.Concat(t.Zeilen.SelectMany(z => z)), _ => [] };
    internal static IEnumerable<DkSpan> Tief(IEnumerable<DkSpan> l) => l.SelectMany(s => Tief(s.Kinder).Prepend(s));
    /// <summary>Alle Verweise und Bilder einer Seite.</summary>
    public static List<DkSpan> Ziele(IEnumerable<DkBlock> l) => [.. Alle(l).SelectMany(Texte).SelectMany(t => Tief(Innen(t))).Where(s => s.Art is "link" or "bild")];
    public static string Klartext(IEnumerable<DkBlock> l) => string.Join("\n", Alle(l).SelectMany(b => b is DkCode c ? [c.Text] : b is DkHinweis h ? [h.Titel] : Texte(b).Select(Nur)));

    // ---------------- HTML ----------------

    public static string E(string t) => WebUtility.HtmlEncode(t);
    /// <summary>Fertiges HTML. <paramref name="ziel"/> liefert die geprüfte Adresse oder null, dann bleibt nur der Text stehen.</summary>
    public static string Html(IEnumerable<DkBlock> l, Func<DkSpan, string?> ziel)
    {
        var s = new StringBuilder(); string T(string t) => Spans(Innen(t), ziel); foreach (var b in l) switch (b)
            {
                case DkKopf k: s.Append($"<h{k.Ebene} id=\"{E(k.Anker)}\">{T(k.Text)}</h{k.Ebene}>\n"); break;
                case DkAbsatz a: s.Append($"<p>{T(a.Text)}</p>\n"); break;
                case DkListe x: s.Append(x.Geordnet ? $"<ol start=\"{x.Start}\">" : "<ul>"); foreach (var p in x.Punkte) s.Append("<li>").Append(p is [DkAbsatz e, ..] ? T(e.Text) + Html(p.Skip(1), ziel) : Html(p, ziel)).Append("</li>"); s.Append(x.Geordnet ? "</ol>\n" : "</ul>\n"); break;
                case DkTabelle t: string Z(string tag, IReadOnlyList<string> z) => "<tr>" + string.Concat(z.Select((c, i) => $"<{tag}{(tag == "th" ? " scope=\"col\"" : "")} class=\"{t.Lage[i]}\">{T(c)}</{tag}>")) + "</tr>"; s.Append($"<div class=\"tabelle\" tabindex=\"0\" role=\"region\" aria-label=\"Tabelle\"><table><thead>{Z("th", t.Kopf)}</thead><tbody>{string.Concat(t.Zeilen.Select(z => Z("td", z)))}</tbody></table></div>\n"); break;
                case DkCode c: s.Append($"<pre tabindex=\"0\" aria-label=\"Code{(c.Sprache.Length > 0 ? " " + E(c.Sprache) : "")}\"><code>").Append(string.Concat(CodeColors.Tokens(c.Sprache, c.Text).Select(x => x.Kind == CodeColors.Kind.Plain ? E(x.Text) : $"<span class=\"k-{x.Kind.ToString().ToLowerInvariant()}\">{E(x.Text)}</span>"))).Append("</code></pre>\n"); break;
                case DkHinweis h: s.Append($"<div class=\"hinweis {h.Art}\" role=\"note\"><p class=\"titel\">{E(h.Titel)}</p>{Html(h.Inhalt, ziel)}</div>\n"); break;
                case DkZitat q: s.Append($"<blockquote>{Html(q.Inhalt, ziel)}</blockquote>\n"); break;
                case DkLinie: s.Append("<hr>\n"); break;
            }
        return s.ToString();
    }
    static string Spans(IEnumerable<DkSpan> l, Func<DkSpan, string?> ziel) => string.Concat(l.Select(s => s.Art switch
    {
        "code" => $"<code>{E(s.Text)}</code>", "fett" => $"<strong>{Spans(s.Kinder, ziel)}</strong>", "kursiv" => $"<em>{Spans(s.Kinder, ziel)}</em>", "weg" => $"<del>{Spans(s.Kinder, ziel)}</del>",
        "bild" => ziel(s) is { } b ? $"<img src=\"{E(b)}\" alt=\"{E(s.Text)}\">" : $"<em>[Bild fehlt: {E(s.Text.Length > 0 ? s.Text : s.Url)}]</em>", "link" => ziel(s) is { } u ? $"<a href=\"{E(u)}\"{(u.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? " rel=\"noopener noreferrer\"" : "")}>{Spans(s.Kinder, ziel)}</a>" : Spans(s.Kinder, ziel), _ => E(s.Text).Replace("\v", "<br>"),
    }));
}
