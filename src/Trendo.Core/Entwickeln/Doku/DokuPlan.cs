using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;
using YamlDotNet.RepresentationModel;

namespace Trendo.Core.Entwickeln.Doku;

/// <summary>Eine Seite. <see cref="Unter"/> ist die Seite darüber im Baum. <see cref="Fremd"/>: aus einer Datei eingelesen.</summary>
public sealed class DkSeite { public string Id { get; set; } = ""; public string Titel { get; set; } = ""; public string Datei { get; set; } = ""; public string Unter { get; set; } = ""; public string Text { get; set; } = ""; public bool Fremd { get; set; } }
public sealed class DkBild { public string Datei { get; set; } = ""; public string Daten { get; set; } = ""; }
/// <summary>Eingefrorener Stand für ältere Programmversionen.</summary>
public sealed class DkVersion { public string Name { get; set; } = ""; public string Datum { get; set; } = ""; public List<DkSeite> Seiten { get; set; } = []; }

/// <summary>T-0825c: Dokument von „Dokumentation schreiben“.</summary>
public sealed class DkBuch
{
    public int V { get; set; } = 1; public string Name { get; set; } = "Meine Dokumentation"; public string Version { get; set; } = "1.0"; public string Farbe { get; set; } = "#8A6A12"; public List<DkSeite> Seiten { get; set; } = []; public List<DkBild> Bilder { get; set; } = []; public List<DkVersion> Versionen { get; set; } = [];
    /// <summary>Die Person erlaubt KI-Diensten, eingelesene Seiten zu lesen und zu ändern.</summary>
    public bool Freigabe { get; set; }
    public string Notiz { get; set; } = ""; public string Ansicht { get; set; } = "schreiben"; public string Aktiv { get; set; } = "";
}
public sealed record DkFund(bool Schwer, string Seite, string Text);

/// <summary>Seitenbaum, Prüfung und Markdown-Ordner.</summary>
public static partial class DokuPlan
{
    public static readonly (string Id, string Name)[] Ansichten = [("schreiben", "Schreiben"), ("pruefung", "Prüfung"), ("versionen", "Versionen"), ("bilder", "Bilder und Aussehen")];
    public const long MaxBilder = 6_000_000;
    [GeneratedRegex(@"\A[a-z0-9]{1,20}\z")] private static partial Regex Kurz();
    [GeneratedRegex(@"\A#[0-9A-Fa-f]{6}\z")] private static partial Regex Farbwert();
    [GeneratedRegex(@"\A[0-9A-Za-zäöüÄÖÜß][0-9A-Za-zäöüÄÖÜß ._\-]{0,29}\z")] private static partial Regex VersionName();
    [GeneratedRegex(@"\A(?:con|prn|aux|nul|com[0-9]|lpt[0-9])(?:\.|\z)", RegexOptions.IgnoreCase)] private static partial Regex Geraet();
    public static JsonObject Json(DkBuch b) => BizJson.To(b);
    public static DkBuch Lesen(JsonObject d) { var b = BizJson.From<DkBuch>(d); return Problem(b) is { } p ? throw new InvalidDataException(p) : b; }
    static bool T(string? t, int max) => t is not null && t.Length <= max && !t.Any(c => char.IsControl(c) && c is not '\n' and not '\t');
    /// <summary>Relativer Pfad ohne „..“, Laufwerk, Gerätenamen und Sonderzeichen.</summary>
    public static bool Pfad(string? p) => p is { Length: > 0 and <= 180 } && p.Split('/') is { Length: <= 8 } t && t.All(x => x.Length > 0 && x[0] is not ('.' or ' ') && x[^1] is not ('.' or ' ') && x.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.' or ' ' or '(' or ')' or '+' or ',') && !Geraet().IsMatch(x));
    static string? Seiten(List<DkSeite>? l)
    {
        if (l is null || l.Any(s => s is null)) return "Im Dokument fehlen Seiten."; if (l.Count > 600) return "Mehr als 600 Seiten gehen nicht."; if (l.Sum(s => (long)(s.Text?.Length ?? 0)) > 8_000_000) return "Die Seiten sind zusammen zu groß.";
        if (l.Any(s => s.Id is null || !Kurz().IsMatch(s.Id)) || l.Select(s => s.Id).Distinct().Count() != l.Count) return "Eine Kennung ist doppelt oder ungültig."; var da = l.ToDictionary(s => s.Id);
        foreach (var s in l) { if (!T(s.Titel, 120) || s.Titel.Trim().Length == 0) return "Eine Seite braucht einen Titel mit höchstens 120 Zeichen."; if (!T(s.Text, 500_000)) return $"„{s.Titel}“ ist zu lang oder enthält Steuerzeichen."; if (!Pfad(s.Datei) || !s.Datei.EndsWith(".md", StringComparison.Ordinal)) return "Der Dateiname endet auf .md und enthält keine Sonderzeichen, zum Beispiel einstieg.md."; if (s.Unter is null || s.Unter.Length > 0 && !da.ContainsKey(s.Unter)) return $"„{s.Titel}“ hängt an einer Seite, die es nicht gibt."; var n = 0; for (var x = s; x.Unter.Length > 0; x = da[x.Unter]) if (++n > 6) return "Der Seitenbaum ist tiefer als sechs Ebenen oder dreht sich im Kreis."; }
        return l.Select(s => s.Datei.ToLowerInvariant()).Distinct().Count() != l.Count ? "Zwei Seiten haben denselben Dateinamen." : l.Select(s => Html(s.Datei).ToLowerInvariant()).Distinct().Count() != l.Count ? "Zwei Seiten ergeben dieselbe Webseite." : null;
    }
    public static string Html(string datei) => datei[..^3] + ".html";
    public static string? Problem(DkBuch b)
    {
        if (b.V != 1) return "Diese Datei stammt aus einer anderen Version."; if (b.Bilder is null || b.Versionen is null || b.Bilder.Any(x => x?.Daten is null) || b.Versionen.Any(x => x is null)) return "Im Dokument fehlen Angaben.";
        if (!T(b.Name, 80) || b.Name.Trim().Length == 0) return "Die Dokumentation braucht einen Namen mit höchstens 80 Zeichen."; if (b.Version is null || !VersionName().IsMatch(b.Version)) return "Die Version besteht aus Buchstaben, Ziffern, Punkt und Bindestrich, zum Beispiel 1.0."; if (b.Farbe is null || !Farbwert().IsMatch(b.Farbe)) return "Die Farbe steht so: #8A6A12"; if (!T(b.Notiz, 20_000) || b.Aktiv is null || Ansichten.All(a => a.Id != b.Ansicht)) return "Ein Feld im Dokument ist ungültig."; if (Seiten(b.Seiten) is { } p) return p;
        if (b.Versionen.Count > 12) return "Mehr als 12 alte Versionen gehen nicht."; foreach (var v in b.Versionen) { if (v.Name is null || !VersionName().IsMatch(v.Name) || !T(v.Datum, 20)) return "Eine alte Version hat keinen gültigen Namen."; if (Seiten(v.Seiten) is { } q) return q; } if (b.Versionen.Select(v => Slug(v.Name)).Distinct().Count() != b.Versionen.Count) return "Zwei alte Versionen heißen gleich.";
        if (b.Bilder.Count > 300 || b.Bilder.Sum(x => (long)x.Daten.Length) > MaxBilder / 3 * 4 + 1200) return "Die Bilder sind zusammen größer als 6 MB."; if (b.Bilder.Select(x => x.Datei?.ToLowerInvariant()).Distinct().Count() != b.Bilder.Count) return "Zwei Bilder heißen gleich."; foreach (var x in b.Bilder) if (!Pfad(x.Datei) || !BildOk(x.Datei, x.Daten)) return "Ein Bild ist nicht lesbar. Erlaubt sind PNG, JPG, GIF und WebP."; return null;
    }
    /// <summary>Endung und Anfang der Datei passen zusammen. SVG ist nicht dabei, weil darin Code stecken kann.</summary>
    static bool BildOk(string datei, string daten) { Span<byte> k = stackalloc byte[12]; if (daten.Length < 16 || daten.Length % 4 != 0 || !Convert.TryFromBase64Chars(daten.AsSpan(0, 16), k, out _)) return false; return BildArt(k) is { } a && Path.GetExtension(datei).ToLowerInvariant() is var e && (e == a || e == ".jpeg" && a == ".jpg") && daten.AsSpan().TrimEnd('=').IndexOfAnyExcept(B64) < 0; }
    static readonly System.Buffers.SearchValues<char> B64 = System.Buffers.SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/");
    /// <summary>Höchstens 40 Millionen Bildpunkte. Die Größe steht im Dateikopf, vor dem Entpacken.</summary>
    public static bool BildZeigbar(byte[] d) { var (w, h) = d.Length < 30 ? (0, 0) : d[0] == 'G' ? (d[6] | d[7] << 8, d[8] | d[9] << 8) : d[0] != 'R' ? XrPlus.ImageSize(d) : d[15] switch { (byte)'X' => (1 + (d[24] | d[25] << 8 | d[26] << 16), 1 + (d[27] | d[28] << 8 | d[29] << 16)), (byte)'L' => (1 + ((d[21] | d[22] << 8) & 0x3FFF), 1 + ((d[22] >> 6 | d[23] << 2 | d[24] << 10) & 0x3FFF)), _ => ((d[26] | d[27] << 8) & 0x3FFF, (d[28] | d[29] << 8) & 0x3FFF) }; return w > 0 && h > 0 && (long)w * h <= 40_000_000; }
    static string? BildArt(ReadOnlySpan<byte> k) => k.Length > 4 && k[0] == 0x89 && k[1..4].SequenceEqual("PNG"u8) ? ".png" : k.Length > 3 && k[0] == 0xFF && k[1] == 0xD8 && k[2] == 0xFF ? ".jpg" : k.StartsWith("GIF8"u8) ? ".gif" : k.Length >= 12 && k.StartsWith("RIFF"u8) && k[8..12].SequenceEqual("WEBP"u8) ? ".webp" : null;

    // ---------------- Bauen ----------------

    public static string Slug(string t) { var a = DokuMarkdown.Anker(t.Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("Ä", "ae").Replace("Ö", "oe").Replace("Ü", "ue").Replace("ß", "ss")).Trim('-', '_'); a = new string([.. a.Where(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')]); return a.Length == 0 ? "seite" : Geraet().IsMatch(a) ? a + "-seite" : a[..Math.Min(60, a.Length)]; }
    static string Frei(Func<string, bool> da, string stamm, string endung) { for (var i = 1; ; i++) { var n = stamm + (i == 1 ? "" : "-" + i) + endung; if (!da(n)) return n; } }
    static string DateiFrei(DkBuch b, string stamm) => Frei(n => b.Seiten.Any(s => s.Datei.Equals(n, StringComparison.OrdinalIgnoreCase)), stamm, ".md");
    public static DkSeite? Aktiv(DkBuch b) => b.Seiten.FirstOrDefault(s => s.Id == b.Aktiv) ?? b.Seiten.FirstOrDefault();
    public static DkSeite Neu(DkBuch b, string titel, string unter = "", string text = "", string? datei = null, bool fremd = false) { if (b.Seiten.Count >= 600) throw new InvalidOperationException("Mehr als 600 Seiten gehen nicht."); var ids = b.Seiten.Select(s => s.Id).ToHashSet(); var i = b.Seiten.Count + 1; while (ids.Contains("s" + i)) i++; var s = new DkSeite { Id = "s" + i, Titel = titel, Unter = unter, Text = text, Fremd = fremd, Datei = datei ?? (b.Seiten.Count == 0 ? "index.md" : DateiFrei(b, Slug(titel))) }; b.Seiten.Add(s); b.Aktiv = s.Id; return s; }
    /// <summary>Seiten in Lesereihenfolge mit Ebene.</summary>
    public static List<(DkSeite Seite, int Ebene)> Baum(List<DkSeite> l) { var r = new List<(DkSeite, int)>(); var k = l.ToLookup(s => s.Unter); void Geh(string u, int e) { foreach (var s in k[u]) { r.Add((s, e)); Geh(s.Id, e + 1); } } Geh("", 0); return r; }
    /// <summary>Entfernt die Seite; Seiten darunter rücken eine Ebene hoch.</summary>
    public static void Entfernen(DkBuch b, DkSeite s) { foreach (var x in b.Seiten.Where(x => x.Unter == s.Id)) x.Unter = s.Unter; b.Seiten.Remove(s); b.Aktiv = ""; }
    public static void Schieben(DkBuch b, DkSeite s, int um) { var g = b.Seiten.Where(x => x.Unter == s.Unter).ToList(); var i = g.IndexOf(s) + um; if (i < 0 || i >= g.Count) return; var (p, q) = (b.Seiten.IndexOf(s), b.Seiten.IndexOf(g[i])); (b.Seiten[p], b.Seiten[q]) = (b.Seiten[q], b.Seiten[p]); }
    /// <summary>Unter die Seite davor hängen oder eine Ebene hoch.</summary>
    public static void Einruecken(DkBuch b, DkSeite s, bool tiefer) { if (!tiefer) { if (b.Seiten.FirstOrDefault(x => x.Id == s.Unter) is { } u) s.Unter = u.Unter; return; } var g = b.Seiten.Where(x => x.Unter == s.Unter).ToList(); var i = g.IndexOf(s); if (i > 0) s.Unter = g[i - 1].Id; }
    public static string BildNeu(DkBuch b, string name, byte[] daten) { if (daten.Length > 5_000_000) throw new InvalidDataException("Das Bild ist größer als 5 MB."); var a = BildArt(daten) ?? throw new InvalidDataException("Erlaubt sind PNG, JPG, GIF und WebP."); var d = "bilder/" + Frei(n => b.Bilder.Any(x => x.Datei.Equals("bilder/" + n, StringComparison.OrdinalIgnoreCase)), Slug(Path.GetFileNameWithoutExtension(name)), a); b.Bilder.Add(new() { Datei = d, Daten = Convert.ToBase64String(daten) }); return d; }
    public static void Einfrieren(DkBuch b, string neu, string datum) { if (b.Seiten.Count == 0) throw new InvalidOperationException("Leg zuerst eine Seite an."); if (b.Version == neu) throw new ArgumentException("Die neue Version braucht einen anderen Namen."); b.Versionen.Insert(0, new() { Name = b.Version, Datum = datum, Seiten = [.. b.Seiten.Select(s => new DkSeite { Id = s.Id, Titel = s.Titel, Datei = s.Datei, Unter = s.Unter, Text = s.Text, Fremd = s.Fremd })] }); b.Version = neu; }

    // ---------------- Verweise und Prüfung ----------------

    /// <summary>Löst einen Verweis von einer Seite aus auf. Null: zeigt aus der Dokumentation hinaus.</summary>
    public static (string Datei, string Anker)? Ziel(string von, string url)
    {
        var i = url.IndexOf('#'); var a = i < 0 ? "" : Uri.UnescapeDataString(url[(i + 1)..]); var p = i < 0 ? url : url[..i]; if (p.Length == 0) return (von, a); p = Uri.UnescapeDataString(p.Split('?')[0]); if (p.Contains(':') || p.Contains('\\')) return null;
        var t = p.StartsWith('/') ? [] : von.Split('/')[..^1].ToList(); foreach (var x in p.Split('/')) if (x == "..") { if (t.Count == 0) return null; t.RemoveAt(t.Count - 1); } else if (x is not ("" or ".")) t.Add(x); return (string.Join('/', t), a);
    }
    public static bool Aussen(string url) => url.Length <= 500 && Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" or "mailto" && !url.Any(c => char.IsControl(c) || c is ' ' or '"' or '<' or '>');
    public static string Weg(string von, string nach) { var a = von.Split('/')[..^1]; var b = nach.Split('/'); var n = 0; while (n < a.Length && n < b.Length - 1 && a[n] == b[n]) n++; return string.Concat(Enumerable.Repeat("../", a.Length - n)) + string.Join('/', b[n..]); }
    [GeneratedRegex(@"[^.!?]+[.!?]*")] private static partial Regex Satz();
    /// <summary>Tote Verweise, fehlende Bilder, leere Seiten, übersprungene Überschriften, lange Sätze, Zeichen ohne Bild im PDF.</summary>
    public static List<DkFund> Pruefen(DkBuch b)
    {
        var r = new List<DkFund>(); if (b.Seiten.Count == 0) return [new(true, "", "Es gibt noch keine Seite.")]; var gelesen = b.Seiten.ToDictionary(s => s.Datei, s => DokuMarkdown.Lesen(s.Text), StringComparer.OrdinalIgnoreCase); var bilder = b.Bilder.Select(x => x.Datei).ToHashSet(StringComparer.OrdinalIgnoreCase); var benutzt = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var anker = gelesen.ToDictionary(x => x.Key, x => DokuMarkdown.Alle(x.Value).OfType<DkKopf>().Select(k => k.Anker).ToHashSet(), StringComparer.OrdinalIgnoreCase);
        foreach (var (s, _) in Baum(b.Seiten))
        {
            void F(bool schwer, string t) => r.Add(new(schwer, s.Id, t)); var l = gelesen[s.Datei]; if (l.All(x => x is DkKopf)) { F(b.Seiten.All(x => x.Unter != s.Id), "Die Seite ist leer."); }
            foreach (var z in DokuMarkdown.Ziele(l))
            {
                if (Aussen(z.Url)) { if (z.Art == "bild") F(true, $"Das Bild „{Kurzform(z.Url)}“ liegt im Internet. Füg es als Datei ein."); continue; } var q = Ziel(s.Datei, z.Url); if (z.Art == "bild") { if (q is not { } bi || !bilder.Contains(bi.Datei)) F(true, $"Das Bild „{Kurzform(z.Url)}“ fehlt."); else { benutzt.Add(bi.Datei); if (z.Text.Trim().Length == 0) F(false, $"Das Bild „{Kurzform(z.Url)}“ hat keine Beschreibung."); } continue; }
                if (q is not { } ziel || !gelesen.ContainsKey(ziel.Datei)) F(true, $"Der Verweis „{Kurzform(z.Url)}“ führt ins Leere."); else if (ziel.Anker.Length > 0 && !anker[ziel.Datei].Contains(ziel.Anker)) F(true, $"Den Abschnitt „{Kurzform(ziel.Anker)}“ gibt es auf der Zielseite nicht.");
            }
            var e = 1; foreach (var k in DokuMarkdown.Alle(l).OfType<DkKopf>()) { if (k.Ebene > e + 1) F(false, $"Vor „{Kurzform(k.Text)}“ fehlt eine Überschrift der Ebene {e + 1}."); e = k.Ebene; } if (l.OfType<DkKopf>().Count(k => k.Ebene == 1) > 1) F(false, "Die Seite hat mehrere Hauptüberschriften.");
            foreach (var t in DokuMarkdown.Alle(l).OfType<DkAbsatz>().Select(a => DokuMarkdown.Nur(a.Text))) foreach (Match m in Satz().Matches(t)) if (m.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length is > 30 and var n) F(false, $"Ein Satz hat {n} Wörter: „{Kurzform(m.Value.Trim())}“");
            if (r.Count > 2000) break;
        }
        foreach (var x in b.Bilder.Where(x => !benutzt.Contains(x.Datei)).Take(50)) r.Add(new(false, "", $"Das Bild „{x.Datei}“ wird nirgends benutzt."));
        if (DokuExport.OhneZeichen(b) is { Count: > 0 } z0) r.Insert(0, new(false, "", $"Im PDF {(z0.Count == 1 ? "fehlt dieses Zeichen" : "fehlen diese Zeichen")}: {string.Join(" ", z0.Take(20))}{(z0.Count > 20 ? " und weitere" : "")}. Auf der Webseite {(z0.Count == 1 ? "ist es" : "sind sie")} da.")); return r;
    }
    static string Kurzform(string t) => t.Length > 70 ? t[..(char.IsHighSurrogate(t[68]) ? 68 : 69)] + "…" : t;

    // ---------------- Markdown-Ordner ----------------

    /// <summary>Ordner für MkDocs oder GitHub. Für GitHub werden Hinweise umgeschrieben und eine Startseite mit Inhalt kommt dazu.</summary>
    public static List<(string Pfad, byte[] Daten)> Ordner(DkBuch b, bool github)
    {
        if (b.Seiten.Count == 0) throw new InvalidOperationException("Leg zuerst eine Seite an."); byte[] U(string t) => new UTF8Encoding(false).GetBytes(t); var baum = Baum(b.Seiten); var r = b.Seiten.Select(s => ("docs/" + s.Datei, U(MitTitel(s, github ? GitHub(s.Text) : s.Text)))).Concat(b.Bilder.Select(x => ("docs/" + x.Datei, Convert.FromBase64String(x.Daten)))).ToList();
        if (github) r.Add(("README.md", U($"# {MdText(b.Name)}\n\nVersion {b.Version}\n\n{string.Concat(baum.Select(x => $"{new string(' ', x.Ebene * 2)}- [{MdText(x.Seite.Titel)}](docs/{string.Join('/', x.Seite.Datei.Split('/').Select(Uri.EscapeDataString))})\n"))}")));
        else { var s = new StringBuilder($"site_name: {Ya(b.Name)}\ndocs_dir: docs\nuse_directory_urls: false\nmarkdown_extensions:\n  - admonition\n  - tables\n  - fenced_code\n  - attr_list\nnav:\n"); var k = b.Seiten.ToLookup(x => x.Unter); void Geh(DkSeite x, int e) { var ein = new string(' ', 2 + e * 4); if (!k[x.Id].Any()) { s.Append($"{ein}- {Ya(x.Titel)}: {Ya(x.Datei)}\n"); return; } s.Append($"{ein}- {Ya(x.Titel)}:\n{ein}    - {Ya(x.Titel)}: {Ya(x.Datei)}\n"); foreach (var y in k[x.Id]) Geh(y, e + 1); } foreach (var x in k[""]) Geh(x, 0); r.Add(("mkdocs.yml", U(s.ToString()))); }
        return r;
    }
    static string Ya(string t) => "\"" + t.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ").Replace("\t", " ") + "\""; // in doppelten Anführungszeichen wirken weder !ENV noch Anker
    static string MdText(string t) => Regex.Replace(t.Replace('\n', ' ').Replace("&", "&amp;").Replace("<", "&lt;"), @"([\\`*_\[\]])", "\\$1");
    static string MitTitel(DkSeite s, string t) => DokuMarkdown.Lesen(s.Text).FirstOrDefault() is DkKopf { Ebene: 1 } ? t : $"# {MdText(s.Titel)}\n\n{t}";
    /// <summary>„!!! note“ wird zu „&gt; [!NOTE]“. Codeblöcke bleiben unberührt.</summary>
    static string GitHub(string t)
    {
        var z = t.Split('\n'); var s = new StringBuilder(); string? zaun = null; for (var i = 0; i < z.Length; i++)
        {
            var l = z[i].TrimStart(); if (zaun is null && (l.StartsWith("```", StringComparison.Ordinal) || l.StartsWith("~~~", StringComparison.Ordinal))) zaun = l[..3]; else if (zaun is not null && l.StartsWith(zaun, StringComparison.Ordinal)) zaun = null; else if (zaun is null && z[i].StartsWith("!!! ", StringComparison.Ordinal) && DokuMarkdown.Lesen(z[i]) is [DkHinweis h])
            { var a = DokuMarkdown.Arten.First(x => x.Id == h.Art); s.Append($"> [!{a.GitHub}]\n"); if (h.Titel != a.Titel) s.Append($"> **{MdText(h.Titel)}**\n>\n"); var leer = 0; for (i++; i < z.Length && (z[i].Trim().Length == 0 || z[i].StartsWith("    ", StringComparison.Ordinal)); i++) if (z[i].Trim().Length == 0) leer++; else { for (; leer > 0; leer--) s.Append(">\n"); s.Append("> ").Append(z[i][4..]).Append('\n'); } i--; s.Append('\n'); continue; }
            s.Append(z[i]); if (i < z.Length - 1) s.Append('\n');
        }
        return s.ToString();
    }

    /// <summary>Alle Dateien unter einem Ordner, ohne Verknüpfungen und versteckte Ordner, mit fester Obergrenze.</summary>
    public static List<string> Dateien(string ordner, Func<string, bool> nimm, HashSet<string> ohne, int max)
    {
        var r = new List<string>(); var q = new Stack<(DirectoryInfo D, int T)>(); var w = new DirectoryInfo(ordner); if (!w.Exists) throw new DirectoryNotFoundException("Den Ordner gibt es nicht."); if (w.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new InvalidDataException("Der Ordner ist eine Verknüpfung. Wähl den echten Ordner."); q.Push((w, 0)); var gesehen = 0;
        while (q.TryPop(out var x)) { foreach (var e in x.D.EnumerateFileSystemInfos().OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase)) { if (++gesehen > 60_000) throw new InvalidDataException("Der Ordner enthält zu viele Dateien. Wähl einen kleineren."); if (e.Attributes.HasFlag(FileAttributes.ReparsePoint) || e.Name.StartsWith('.')) continue; if (e is DirectoryInfo d) { if (x.T < 12 && !ohne.Contains(d.Name)) q.Push((d, x.T + 1)); } else if (nimm(e.Name)) { if (r.Count >= max) throw new InvalidDataException($"Mehr als {max} passende Dateien gehen nicht. Wähl einen kleineren Ordner."); r.Add(e.FullName); } } }
        r.Sort(StringComparer.OrdinalIgnoreCase); return r;
    }
    internal static string TextVon(string f, long max) { if (new FileInfo(f).Length > max) throw new InvalidDataException($"„{Path.GetFileName(f)}“ ist zu groß."); using var r = new StreamReader(f, new UTF8Encoding(false), true); var t = r.ReadToEnd().Replace("\r\n", "\n").Replace('\r', '\n'); if (t.Contains('\0')) throw new InvalidDataException($"„{Path.GetFileName(f)}“ ist kein Text."); return new string([.. t.Where(c => !char.IsControl(c) || c is '\n' or '\t')]); }
    [GeneratedRegex(@"\A---\n.*?\n---(?:\n|\z)", RegexOptions.Singleline | RegexOptions.NonBacktracking)] private static partial Regex Vorspann();

    /// <summary>Liest einen MkDocs-Ordner oder einen einfachen Markdown-Ordner. Erweiterungen und Skripte darin bleiben unbenutzt.</summary>
    public static (DkBuch Buch, List<string> Hinweise) Einlesen(string ordner)
    {
        var hin = new List<string>(); var b = new DkBuch { Name = Path.GetFileName(Path.TrimEndingDirectorySeparator(ordner)) is { Length: > 0 and <= 80 } n ? n : "Eingelesen" }; var docs = ordner; YamlSequenceNode? nav = null; var yml = new[] { "mkdocs.yml", "mkdocs.yaml" }.Select(x => Path.Combine(ordner, x)).FirstOrDefault(File.Exists);
        if (yml is not null)
        {
            if (new FileInfo(yml).Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new InvalidDataException("mkdocs.yml ist eine Verknüpfung."); var t = TextVon(yml, 200_000); var y = new YamlStream(); try { Server.ServerCompose.Vorab(t); y.Load(new StringReader(t)); } catch (YamlDotNet.Core.YamlException e) { throw new InvalidDataException($"mkdocs.yml ist nicht lesbar, Zeile {e.Start.Line}.", e); }
            var w = y.Documents.Count > 0 ? y.Documents[0].RootNode as YamlMappingNode : null; string? S(string k) => w is not null && w.Children.TryGetValue(new YamlScalarNode(k), out var v) ? (v as YamlScalarNode)?.Value : null; if (S("site_name") is { } sn && sn.Trim().Length is > 0 and <= 80 && T(sn, 80)) b.Name = sn.Trim(); var dd = (S("docs_dir") ?? "docs").Trim().TrimEnd('/'); if (dd.StartsWith("./", StringComparison.Ordinal)) dd = dd[2..]; if (!Pfad(dd)) throw new InvalidDataException("Der Ordner „docs_dir“ liegt außerhalb."); docs = ordner; foreach (var x in dd.Split('/')) { docs = Path.Combine(docs, x); if (Directory.Exists(docs) && new DirectoryInfo(docs).Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new InvalidDataException("Der Ordner mit den Seiten ist eine Verknüpfung."); }
            nav = w is not null && w.Children.TryGetValue(new YamlScalarNode("nav"), out var nv) ? nv as YamlSequenceNode : null;
        }
        var texte = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); string Rel(string f) => Path.GetRelativePath(docs, f).Replace('\\', '/'); long summe = 0; foreach (var f in Dateien(docs, x => x.EndsWith(".md", StringComparison.OrdinalIgnoreCase), Ohne, 500)) { var r = Rel(f)[..^3] + ".md"; if (!Pfad(r)) { hin.Add($"„{Path.GetFileName(f)}“ übersprungen, der Name enthält Sonderzeichen."); continue; } var t = Vorspann().Replace(TextVon(f, 500_000), "", 1); if ((summe += t.Length) > 8_000_000) throw new InvalidDataException("Die Seiten sind zusammen zu groß."); texte[r] = t; } if (texte.Count == 0) throw new InvalidDataException("In diesem Ordner liegt keine Markdown-Datei.");
        string Titel(string datei, string? t) => (t is { } x && x.Trim().Length > 0 && T(x, 120) ? x.Trim() : DokuMarkdown.Lesen(texte[datei]).OfType<DkKopf>().FirstOrDefault(k => k.Ebene == 1) is { } k && DokuMarkdown.Nur(k.Text).Trim() is { Length: > 0 and <= 120 } kt ? kt : Path.GetFileNameWithoutExtension(datei)) is var r && r.Length > 120 ? r[..120] : r; void Seite(string datei, string? titel, string unter) { var ti = Titel(datei, titel); Neu(b, ti, unter, texte[datei], datei, true); texte.Remove(datei); }
        void Nav(YamlSequenceNode l, string unter, int tiefe)
        {
            foreach (var x in l.Children) { var (titel, wert) = x is YamlMappingNode { Children.Count: > 0 } m ? ((m.Children[0].Key as YamlScalarNode)?.Value, m.Children[0].Value) : (null, x); if (wert is YamlScalarNode { Value: { } v }) { if (Ziel("x.md", v) is { } z && texte.ContainsKey(z.Datei)) Seite(texte.Keys.First(y => y.Equals(z.Datei, StringComparison.OrdinalIgnoreCase)), titel, unter); else hin.Add($"„{Kurzform(titel ?? v)}“ aus dem Menü übersprungen, dazu gibt es keine Seite."); } else if (wert is YamlSequenceNode s && tiefe < 5) { var g = titel is { } gt && gt.Trim().Length > 0 && T(gt, 120) ? gt.Trim() : "Abschnitt"; var id = Neu(b, g, unter, "", Frei(n => texte.ContainsKey(n) || b.Seiten.Any(q => q.Datei.Equals(n, StringComparison.OrdinalIgnoreCase)), "abschnitt-" + Slug(g), ".md"), true).Id; Nav(s, id, tiefe + 1); } else hin.Add("Ein Menüpunkt ist zu tief verschachtelt."); }
        }
        if (nav is not null) Nav(nav, "", 0); if (nav is not null && texte.Count > 0) hin.Add($"{texte.Count} Seiten standen nicht im Menü und liegen am Ende."); foreach (var d in texte.Keys.OrderBy(x => Path.GetFileName(x).ToLowerInvariant() is "index.md" or "readme.md" ? 0 : 1).ThenBy(x => x, StringComparer.OrdinalIgnoreCase).ToList()) Seite(d, null, "");
        long gross = 0; foreach (var f in Dateien(docs, x => Path.GetExtension(x).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp", Ohne, 2000)) { var r = Rel(f); var len = new FileInfo(f).Length; if (!Pfad(r) || len > 5_000_000 || gross + len > MaxBilder || b.Bilder.Count >= 300) { hin.Add($"Bild „{Kurzform(Path.GetFileName(f))}“ übersprungen, zu groß oder zu viele."); continue; } var d = Convert.ToBase64String(File.ReadAllBytes(f)); if (!BildOk(r, d)) { hin.Add($"Bild „{Kurzform(Path.GetFileName(f))}“ übersprungen, nicht lesbar."); continue; } gross += len; b.Bilder.Add(new() { Datei = r, Daten = d }); }
        b.Aktiv = b.Seiten[0].Id; return (b, hin);
    }
    internal static readonly HashSet<string> Ohne = new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", "node_modules", "dist", "build", "out", "target", "packages", "venv", "__pycache__", "site", "vendor", "coverage", "wwwroot" };

    public static DkBuch Beispiel()
    {
        var b = new DkBuch { Name = "Notizen-App", Version = "1.1" }; Neu(b, "Überblick", "", "# Überblick\n\nDie Notizen-App speichert Texte auf deinem Gerät. Beginn mit der [Einrichtung](einrichtung.md).\n\n!!! tip \"Schneller Start\"\n    Mit **Strg+N** legst du eine Notiz an.\n\n## Was sie kann\n\n- Notizen schreiben und suchen\n- Als Textdatei sichern\n  - einzeln\n  - alle zusammen\n");
        Neu(b, "Einrichtung", "", "# Einrichtung\n\n1. Lade das Programm.\n2. Starte es mit diesem Befehl:\n\n```bash\n# Port frei wählbar\nnotizen --port 8080\n```\n\n!!! warning\n    Der Ordner mit den Notizen muss beschreibbar sein.\n\nDanach liest du weiter bei den [Einstellungen](einstellungen.md#alle-werte).\n"); var id = b.Seiten[1].Id;
        Neu(b, "Einstellungen", id, "# Einstellungen\n\n## Alle Werte\n\n| Name | Bedeutung | Vorgabe |\n|---|---|---:|\n| `port` | Anschluss im Browser | 8080 |\n| `ordner` | Ort der Notizen | daten |\n"); Neu(b, "Schnittstelle", "", "# Schnittstelle\n\nSo legst du eine Notiz aus einem eigenen Programm an:\n\n```js\nconst antwort = await fetch(\"/api/notizen\", {\n  method: \"POST\", // neue Notiz\n  body: JSON.stringify({ titel: \"Einkauf\", text: \"Brot\" })\n});\n```\n");
        b.Versionen = [new() { Name = "1.0", Datum = "01.11.2026", Seiten = [new() { Id = "s1", Titel = "Überblick", Datei = "index.md", Text = "# Überblick\n\nDie erste Version speichert Notizen ohne Suche.\n" }] }]; b.Aktiv = "s1"; return b;
    }
}
