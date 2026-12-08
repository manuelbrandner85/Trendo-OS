using System.Text.RegularExpressions;

namespace Trendo.Core.Entwickeln.Server;

/// <summary>T-0825c: hält Passwörter und Schlüssel aus Compose-Dateien und Dockerfiles heraus. Im Dokument steht nur ein Platzhalter, der Wert liegt im Geheimnis-Speicher.</summary>
public static partial class ServerGeheim
{
    [GeneratedRegex(@"(PASS(WORD|WORT|WD|PHRASE)?|PWD|SECRET|TOKEN|API_?KEY|ACCESS_?KEY(_ID)?|PRIVATE_?KEY|ENCRYPTION_?KEY|SECRET_?KEY(_BASE)?|CREDENTIALS?|GEHEIM\w*)(_[A-Z0-9]{1,3})?$", RegexOptions.IgnoreCase)] private static partial Regex Wort();
    [GeneratedRegex(@"(?<v>://[^/\s:@""'$]*:)(?<w>(?!\$)[^@/\s""']+)(?=@)|(?<v>(?:--?(?:requirepass|masterauth|[a-z-]*(?:password|passwd|secret|token|api-?key))|\b[A-Za-z_]*(?:password|passwort|passwd|pwd|secret|token|api_?key))(?:\s*=\s*|\s*:\s+|(?<=--?[a-z-]+)\s+)[""']?)(?<w>(?![$<&|])[^\s""',;)\]}]{3,})|(?<v>)(?<w>-----BEGIN [A-Z ]*PRIVATE KEY-----[\s\S]*?(?:-----END [A-Z ]*PRIVATE KEY-----|$)|\b(?:ghp_|gho_|github_pat_|glpat-|sk-|sk_live_|xox[bap]-|AKIA)[A-Za-z0-9_-]{12,})", RegexOptions.IgnoreCase)] private static partial Regex ImText();
    [GeneratedRegex(@"\A(\$\{[A-Za-z_][A-Za-z0-9_]*(:?\?[^}]*|:?-)?\}|\$[A-Za-z_][A-Za-z0-9_]*)\z")] private static partial Regex Verweis();
    [GeneratedRegex(@"\A\$\{([A-Za-z_][A-Za-z0-9_]*):?-(.+)\}\z", RegexOptions.Singleline)] private static partial Regex Vorgabe();
    [GeneratedRegex(@"\$(?:(?<d>\$)|\{(?<n>[A-Za-z_][A-Za-z0-9_]*)(?<r>[^}]*)\}|(?<n>[A-Za-z_][A-Za-z0-9_]*)|)")] private static partial Regex Dollars();

    public static bool Schluesselwort(string name) => Wort().IsMatch(name) && !name.Contains("RANDOM", StringComparison.OrdinalIgnoreCase) && !name.Contains("ALLOW_EMPTY", StringComparison.OrdinalIgnoreCase);
    /// <summary>Steht hier ein Geheimnis im Klartext?</summary>
    public static bool IstGeheim(string name, string wert) => wert.Trim() is { Length: > 0 } w && !Verweis().IsMatch(w) && (Schluesselwort(name) || ImText().IsMatch(w));
    public static bool ImKlartext(string text) => ImText().IsMatch(text);
    public static string Name(string dienst, string feld) { var n = Regex.Replace($"{dienst}_{feld}".ToUpperInvariant().Replace("Ä", "AE").Replace("Ö", "OE").Replace("Ü", "UE"), "[^A-Z0-9_]", "_"); return char.IsDigit(n[0]) ? "_" + n : n; }
    /// <summary>Ersetzt jedes Geheimnis durch einen Platzhalter und legt die Werte getrennt ab.</summary>
    public static string Saeubern(string dienst, string name, string wert, IDictionary<string, string> tresor)
    {
        if (!IstGeheim(name, wert)) return wert; string Ablegen(string feld, string w) { var n = Name(dienst, feld); var k = n; for (var i = 2; tresor.TryGetValue(k, out var da) && da != w; i++) k = n + "_" + i; tresor[k] = w; return "${" + k + ":?fehlt}"; }
        if (Schluesselwort(name)) { if (Vorgabe().Match(wert.Trim()) is { Success: true } m) { tresor[m.Groups[1].Value] = m.Groups[2].Value; return "${" + m.Groups[1].Value + ":?fehlt}"; } return Ablegen(name, wert.Replace("$$", "$")); }
        return ImText().Replace(wert, m => m.Groups["v"].Value + Ablegen("GEHEIM", m.Groups["w"].Value.Replace("$$", "$")));
    }
    /// <summary>Für Protokolle: bekannte Werte und typische Muster unkenntlich machen.</summary>
    public static string Schwaerzen(string text, IEnumerable<string> werte) { foreach (var w in werte.Where(w => w.Length >= 3).OrderByDescending(w => w.Length)) text = text.Replace(w, "•••", StringComparison.Ordinal); return ImText().Replace(text, m => m.Groups["v"].Value + "•••"); }
    /// <summary>Alle Platzhalter, die beim Start einen Wert brauchen. Solche mit eigener Vorgabe zählen nicht.</summary>
    public static List<string> Namen(string text) => [.. Dollars().Matches(text).Where(m => m.Groups["n"].Success && !m.Groups["r"].Value.TrimStart(':').StartsWith('-') && !m.Groups["r"].Value.TrimStart(':').StartsWith('+')).Select(m => m.Groups["n"].Value).Distinct()];
    /// <summary>Werte, die Compose ohne Nachfrage aus der Umgebung dieses PCs nähme: durchgereichte Namen und Platzhalter mit eigener Vorgabe.</summary>
    public static List<string> VomPc(SvBuch b) { var t = ServerCompose.Schreiben(b); var n = Namen(t); return [.. b.Dienste.SelectMany(d => d.Umgebung.Where(u => u.Durch).Select(u => u.Name)).Concat(Dollars().Matches(t).Where(m => m.Groups["n"].Success).Select(m => m.Groups["n"].Value)).Distinct().Where(x => !n.Contains(x))]; }
    public static bool Dollar(string w) => Dollars().Matches(w).Any(m => m.Value == "$");
    public static string DollarFest(string w) => Dollars().Replace(w, m => m.Value == "$" ? "$$" : m.Value);
}
