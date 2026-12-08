using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Trendo.Core.Entwickeln.Doku;

/// <summary>Ein öffentlicher Baustein aus dem Quelltext.</summary>
public sealed record DkTeil(string Art, string Name, string Zeile, string Text, bool Innen);

/// <summary>T-0825c: liest öffentliche Funktionen und Kommentare aus C#, Python und JavaScript. Der Quelltext wird nur gelesen, nie gebaut oder gestartet.</summary>
public static partial class DokuQuelle
{
    public static string? Sprache(string datei) => Path.GetExtension(datei).ToLowerInvariant() switch { ".cs" => "csharp", ".py" => "python", ".js" or ".mjs" or ".cjs" or ".jsx" or ".ts" or ".tsx" => "javascript", _ => null };

    /// <summary>Ersetzt Texte und Kommentare durch Leerzeichen, damit nichts darin wie Code aussieht. Länge und Zeilen bleiben gleich.</summary>
    static string Blind(string c, string sprache)
    {
        var r = c.ToCharArray(); void Weg(int a, int b) { for (var k = a; k < b && k < r.Length; k++) if (r[k] != '\n') r[k] = ' '; } int Bis(string s, int ab) { var k = c.IndexOf(s, Math.Min(ab, c.Length), StringComparison.Ordinal); return k < 0 ? c.Length : k + s.Length; } bool Da(int i, string s) => string.CompareOrdinal(c, i, s, 0, s.Length) == 0; var py = sprache == "python";
        for (var i = 0; i < c.Length;)
        {
            int e; if (py ? c[i] == '#' : Da(i, "//")) { e = c.IndexOf('\n', i); if (e < 0) e = c.Length; } else if (!py && Da(i, "/*")) e = Bis("*/", i + 2); else if (py && (Da(i, "\"\"\"") || Da(i, "'''"))) e = Bis(c.Substring(i, 3), i + 3);
            else if (sprache == "csharp" && Da(i, "\"\"\"")) { var n = 3; while (i + n < c.Length && c[i + n] == '"') n++; e = Bis(new string('"', n), i + n); }
            else if (sprache == "csharp" && (Da(i, "@\"") || Da(i, "$@\"") || Da(i, "@$\""))) { e = c.IndexOf('"', i) + 1; while (e < c.Length) { if (c[e] != '"') { e++; continue; } if (e + 1 < c.Length && c[e + 1] == '"') { e += 2; continue; } e++; break; } }
            else if (c[i] is '"' or '\'' || c[i] == '`' && sprache == "javascript") { var q = c[i]; e = i + 1; while (e < c.Length && c[e] != q && (c[e] != '\n' || q == '`')) e += c[e] == '\\' ? 2 : 1; e = Math.Min(c.Length, e + 1); if (e > i && c[e - 1] == '\n') e--; }
            else { i++; continue; } Weg(i, e); i = Math.Max(e, i + 1);
        }
        return new(r);
    }

    [GeneratedRegex(@"(?:^|(?<=[{};]))[ \t]*(?:\[[^\n]{0,400}\][ \t]*)?public[ \t]+(?:(?:static|sealed|abstract|partial|readonly|ref|unsafe|new|virtual|override|async|const|required|extern|event|delegate|volatile|implicit|explicit)[ \t]+){0,6}(?:(?<art>class|interface|struct|enum|record(?:[ \t]+(?:class|struct))?)[ \t]+(?<typ>\w{1,120})|[^=;(){}\n]{0,300}?\b(?<name>\w{1,120})[ \t]*(?:<[^<>()\n]{0,120}>[ \t]*)?(?<ende>\(|\{|=|;|$))", RegexOptions.Multiline, 3000)] private static partial Regex CsRx();
    [GeneratedRegex(@"^(?<ein>[ ]*)(?:async[ ]+)?(?<art>def|class)[ ]+(?<name>\w{1,120})", RegexOptions.Multiline, 3000)] private static partial Regex PyRx();
    [GeneratedRegex(@"^(?:export[ ]+(?<def>default[ ]+)?)(?:abstract[ ]+)?(?:(?:async[ ]+)?(?<art>function|class|const|let|var|interface|type|enum)\b[ ]*\*?[ ]*)(?<name>[\w$]{0,120})|^(?:module\.)?exports\.(?<cjs>[\w$]{1,120})[ ]*=", RegexOptions.Multiline, 3000)] private static partial Regex JsRx();

    public static List<DkTeil> Lesen(string code, string sprache)
    {
        code = code.Replace("\r\n", "\n").Replace("\t", "    "); var blind = Blind(code, sprache); var r = new List<DkTeil>(); var zeilen = code.Split('\n'); var ab = new int[zeilen.Length]; for (int i = 1; i < ab.Length; i++) ab[i] = ab[i - 1] + zeilen[i - 1].Length + 1; int Zeile(int p) { var k = Array.BinarySearch(ab, p); return k < 0 ? ~k - 1 : k; }
        foreach (Match m in (sprache switch { "csharp" => CsRx(), "python" => PyRx(), _ => JsRx() }).Matches(blind).Take(2000))
        {
            var g = m.Groups; var start = m.Index; while (start < code.Length && code[start] == ' ') start++; var z = Zeile(start);
            if (sprache == "csharp") { var typ = g["typ"].Success; var name = typ ? g["typ"].Value : g["name"].Value; if (name.Length == 0 || name is "public") continue; var p = code.IndexOf("public", start, StringComparison.Ordinal); r.Add(new(typ ? "Typ" : g["ende"].Value == "(" ? "Funktion" : "Wert", name, Kopf(code, blind, p < 0 ? start : p, ";{=", true), blind[ab[z]..start].Trim().Length > 0 ? "" : XmlText(DavorCs(zeilen, z)), !typ)); }
            else if (sprache == "python") { var name = g["name"].Value; var ein = g["ein"].Length; if (name.StartsWith('_') || ein > 0 && !InKlasse(blind, ab, z, ein)) continue; var kopf = Kopf(code, blind, start, ":", true); r.Add(new(g["art"].Value == "class" ? "Typ" : "Funktion", name, kopf, DocPy(code, blind, start), ein > 0)); }
            else { var name = g["cjs"].Success ? g["cjs"].Value : g["name"].Value is { Length: > 0 } n ? n : "default"; var art = g["art"].Value; r.Add(new(art is "class" or "interface" or "type" or "enum" ? "Typ" : art == "function" || blind.AsSpan(start, Math.Min(200, blind.Length - start)).IndexOf("=>") > 0 ? "Funktion" : "Wert", name, Kopf(code, blind, start, "{;=", art is "function" or "class"), JsDoc(zeilen, z), false)); }
        }
        return r;
    }
    /// <summary>Deklaration bis zum ersten Endzeichen außerhalb von Klammern, höchstens 600 Zeichen.</summary>
    static string Kopf(string code, string blind, int a, string ende, bool klammern) { var t = 0; var i = a; for (; i < blind.Length && i < a + 600; i++) { var c = blind[i]; if (c is '(' or '[') t++; else if (c is ')' or ']') t--; else if (t <= 0 && ende.Contains(c) && !(c == '=' && i + 1 < blind.Length && blind[i + 1] == '=')) break; else if (!klammern && c == '\n') break; } return Regex.Replace(code[a..i], @"\s+", " ").Trim(); }
    static bool InKlasse(string blind, int[] ab, int z, int ein) { for (var i = z - 1; i >= 0; i--) { var e = i + 1 < ab.Length ? ab[i + 1] - 1 : blind.Length; var l = blind[ab[i]..e]; if (l.Trim().Length == 0) continue; var n = l.Length - l.TrimStart(' ').Length; if (n < ein) return n == 0 && Regex.IsMatch(l, @"\Aclass [A-Za-z]"); } return false; }
    static string DavorCs(string[] z, int i) { var l = new List<string>(); for (i--; i >= 0; i--) { var t = z[i].Trim(); if (t.StartsWith("///", StringComparison.Ordinal)) l.Insert(0, t[3..].Trim()); else if (!(t.StartsWith('[') && t.EndsWith(']') && l.Count == 0)) break; } return string.Join("\n", l); }
    static string XmlText(string t)
    {
        string X(string s) => WebUtility.HtmlDecode(Regex.Replace(Regex.Replace(s, @"<(?:see|paramref|typeparamref|seealso)\s[^>]{0,40}?(?:cref|name|langword|href)=""(?:[A-Z]:)?([^""]{1,200})""[^>]{0,40}/?>", "$1"), "<[^>]{0,200}>", "")).Replace("\n", " ").Trim(); if (t.Length > 8000) t = t[..8000]; var r = new StringBuilder(); if (Regex.Match(t, "<summary>(.*?)(?:</summary>|\\z)", RegexOptions.Singleline) is { Success: true } s) r.Append(X(s.Groups[1].Value)); else r.Append(X(Regex.Replace(t, "<(param|returns).*", "", RegexOptions.Singleline)));
        foreach (Match p in Regex.Matches(t, @"<param name=""(\w{1,80})"">(.*?)</param>", RegexOptions.Singleline)) r.Append($"\n- {p.Groups[1].Value}: {X(p.Groups[2].Value)}"); if (Regex.Match(t, "<returns>(.*?)</returns>", RegexOptions.Singleline) is { Success: true } q) r.Append($"\n- Ergebnis: {X(q.Groups[1].Value)}"); return r.ToString().Trim();
    }
    static string DocPy(string code, string blind, int a) { var t = 0; var i = a; for (; i < blind.Length; i++) { if (blind[i] is '(' or '[') t++; else if (blind[i] is ')' or ']') t--; else if (blind[i] == ':' && t <= 0) break; } i++; while (i < code.Length && char.IsWhiteSpace(code[i])) i++; if (i + 3 >= code.Length) return ""; var q = code.Substring(i, 3); if (q is not ("\"\"\"" or "'''")) return ""; var e = code.IndexOf(q, i + 3, StringComparison.Ordinal); if (e < 0) return ""; return string.Join("\n", code[(i + 3)..Math.Min(e, i + 4000)].Split('\n').Select(x => x.Trim())).Trim(); }
    static string JsDoc(string[] z, int i)
    {
        i--; if (i < 0 || !z[i].TrimEnd().EndsWith("*/", StringComparison.Ordinal)) return ""; var l = new List<string>(); for (; i >= 0; i--) { var t = z[i].Trim(); l.Insert(0, t); if (t.StartsWith("/*", StringComparison.Ordinal)) break; } if (i < 0 || !l[0].StartsWith("/**", StringComparison.Ordinal)) return "";
        return string.Join("\n", l.Select(x => { x = x.TrimStart('/').TrimStart('*').Trim(); if (x.EndsWith("*/", StringComparison.Ordinal)) x = x[..^2].Trim(); x = x.TrimEnd('/').TrimEnd('*').Trim(); return Regex.Replace(Regex.Replace(x, @"\A@param\s+(?:\{[^}]{0,200}\}\s*)?(\[?[\w$.]{1,80}\]?)\s*-?\s*", "- $1: "), @"\A@returns?\s+(?:\{[^}]{0,200}\}\s*)?-?\s*", "- Ergebnis: "); }).Where(x => x.Length > 0 && !x.StartsWith('@')));
    }

    /// <summary>Kommentare sind fremder Text: Auszeichnung darin bleibt wirkungslos, Listenpunkte bleiben Listen.</summary>
    static string Md(string t) => string.Join("\n", t.Split('\n').Select(z => { var punkt = z.StartsWith("- ", StringComparison.Ordinal); var x = Regex.Replace(punkt ? z[2..] : z, @"([\\`*_\[\]<>#|!~])", "\\$1"); x = Regex.Replace(x, @"\A(\s*)([-+]|[0-9]+[.)])(?=\s)", m => m.Groups[1].Value + (char.IsAsciiDigit(m.Groups[2].Value[0]) ? m.Groups[2].Value[..^1] + "\\" + m.Groups[2].Value[^1] : "\\" + m.Groups[2].Value)); return punkt ? "- " + x : x; }));
    public static string Seite(string titel, string sprache, List<DkTeil> teile)
    {
        var s = new StringBuilder($"# {Md(titel)}\n"); foreach (var t in teile) { s.Append($"\n{(t.Innen ? "###" : "##")} {Md(t.Name)}\n\n```{sprache}\n{t.Zeile.Replace("```", "'''")}\n```\n\n"); var x = Md(t.Text); s.Append(x.Length > 0 ? Regex.Replace(x, @"(?<!\A)(?<!\n- [^\n]*)\n(?=- )", "\n\n") + "\n" : "Noch keine Beschreibung.\n"); }
        return s.ToString();
    }
    /// <summary>Durchsucht einen Projektordner. Verknüpfungen, Bibliotheken und erzeugte Dateien bleiben außen vor.</summary>
    public static List<(string Titel, string Text, int N, int Ohne)> Suchen(string ordner, CancellationToken ct = default)
    {
        var l = DokuPlan.Dateien(ordner, n => Sprache(n) is not null && !n.EndsWith(".min.js", StringComparison.OrdinalIgnoreCase) && !n.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase) && !n.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase), DokuPlan.Ohne, 3000); var seiten = new List<(string Titel, string Text, int N, int Ohne)>();
        foreach (var f in l) { ct.ThrowIfCancellationRequested(); if (new FileInfo(f).Length > 1_000_000) continue; var sp = Sprache(f)!; var t = Lesen(DokuPlan.TextVon(f, 1_000_000), sp); if (t.Count == 0) continue; var rel = Path.GetRelativePath(ordner, f).Replace('\\', '/'); var text = Seite(rel, sp, t); if (text.Length <= 500_000) seiten.Add((rel.Length > 120 ? "…" + rel[^119..] : rel, text, t.Count, t.Count(x => x.Text.Length == 0))); }
        if (seiten.Count == 0) throw new InvalidDataException("Hier gibt es keine öffentlichen Funktionen in C#, Python oder JavaScript."); return seiten;
    }
    /// <summary>Hängt ein Gerüst an: eine Seite je Quelldatei. Vorhandene Seiten bleiben unverändert.</summary>
    public static (int Seiten, int Teile, int Ohne) Geruest(DkBuch b, List<(string Titel, string Text, int N, int Ohne)> seiten)
    {
        if (b.Seiten.Count + seiten.Count + 1 > 600) throw new InvalidDataException("Das Projekt ergibt mehr als 600 Seiten. Wähl einen Unterordner."); var oben = DokuPlan.Neu(b, "Quelltext", "", $"# Quelltext\n\n{seiten.Count} Dateien mit öffentlichen Funktionen.\n", null, true); foreach (var s in seiten) DokuPlan.Neu(b, s.Titel, oben.Id, s.Text, null, true); b.Aktiv = oben.Id; return (seiten.Count, seiten.Sum(s => s.N), seiten.Sum(s => s.Ohne));
    }
}
