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
    public static bool IstGeheim(string name, string wert) => wert.Trim() is { Length: > 0 } w && !NurVerweis(w) && (Schluesselwort(name) || ImText().IsMatch(w));
    static bool NurVerweis(string w) => Verweis().IsMatch(w) || Vorgabe().Match(w) is { Success: true } m && NurVerweis(m.Groups[2].Value);
    public static bool ImKlartext(string text) => ImText().IsMatch(text);
    public static string Name(string dienst, string feld) { var n = Regex.Replace($"{dienst}_{feld}".ToUpperInvariant().Replace("Ä", "AE").Replace("Ö", "OE").Replace("Ü", "UE"), "[^A-Z0-9_]", "_"); if (char.IsDigit(n[0])) n = "_" + n; return Reserviert(n) ? "GEHEIM_" + n : n; }
    [GeneratedRegex(@"\A((DOCKER|COMPOSE|BUILDKIT|BUILDX|PODMAN|CONTAINERS?|LD|DYLD|DOTNET|CORECLR|COMPLUS|GIT|SSH|XDG|OTEL)_.*|PYTHON.*|.*_PROXY|PWD|SHELL|NODE_OPTIONS|GODEBUG|REGISTRY_AUTH_FILE|KUBECONFIG)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex Fest();
    /// <summary>Umgebung, ohne die Docker oder Podman nicht läuft. Alles andere bleibt auf diesem PC.</summary>
    public static readonly IReadOnlyList<string> Systemwerte = ["SystemRoot", "windir", "SystemDrive", "ComSpec", "PATH", "PATHEXT", "TEMP", "TMP", "TMPDIR", "USERPROFILE", "HOMEDRIVE", "HOMEPATH", "HOME", "USERNAME", "USER", "APPDATA", "LOCALAPPDATA", "ProgramData", "ALLUSERSPROFILE", "ProgramFiles", "ProgramFiles(x86)", "ProgramW6432", "CommonProgramFiles", "PROCESSOR_ARCHITECTURE", "NUMBER_OF_PROCESSORS", "OS", "LANG", "XDG_RUNTIME_DIR", "XDG_CONFIG_HOME", "XDG_DATA_HOME", "DBUS_SESSION_BUS_ADDRESS", "DOCKER_HOST", "DOCKER_CONTEXT", "DOCKER_CONFIG", "DOCKER_CERT_PATH", "DOCKER_TLS_VERIFY", "DOCKER_API_VERSION", "CONTAINER_HOST", "CONTAINER_CONNECTION", "HTTP_PROXY", "HTTPS_PROXY", "NO_PROXY", "ALL_PROXY"];
    /// <summary>Diese Namen steuern Docker oder Windows selbst. Ein Plan darf sie nie mit einem eigenen Wert belegen.</summary>
    public static bool Reserviert(string name) => Fest().IsMatch(name) || Systemwerte.Contains(name, StringComparer.OrdinalIgnoreCase);
    [GeneratedRegex(@"\A[A-Za-z_][A-Za-z0-9_]*\z")] private static partial Regex Variable();
    public static bool Erlaubt(string name) => Variable().IsMatch(name) && !Reserviert(name);
    /// <summary>Ersetzt jedes Geheimnis durch einen Platzhalter und legt die Werte getrennt ab.</summary>
    public static string Saeubern(string dienst, string name, string wert, IDictionary<string, string> tresor)
    {
        if (!IstGeheim(name, wert)) return wert; string Ablegen(string feld, string w) { var n = Name(dienst, feld); var k = n; for (var i = 2; tresor.TryGetValue(k, out var da) && da != w; i++) k = n + "_" + i; tresor[k] = w; return "${" + k + ":?fehlt}"; }
        if (Schluesselwort(name)) { if (Vorgabe().Match(wert.Trim()) is { Success: true } m) return Ablegen(name, m.Groups[2].Value.Replace("$$", "$")); return Ablegen(name, wert.Replace("$$", "$")); }
        return ImText().Replace(wert, m => m.Groups["v"].Value + Ablegen("GEHEIM", m.Groups["w"].Value.Replace("$$", "$")));
    }
    /// <summary>Für Protokolle: bekannte Werte und typische Muster unkenntlich machen.</summary>
    public static string Schwaerzen(string text, IEnumerable<string> werte) { foreach (var w in werte.Where(w => w.Length >= 3).OrderByDescending(w => w.Length)) text = text.Replace(w, "•••", StringComparison.Ordinal); return ImText().Replace(text, m => m.Groups["v"].Value + "•••"); }
    /// <summary>Alle Platzhalter, die beim Start einen Wert brauchen. Solche mit eigener Vorgabe zählen nicht.</summary>
    public static List<string> Namen(string text) => [.. Dollars().Matches(text).Where(m => m.Groups["n"].Success && !m.Groups["r"].Value.TrimStart(':').StartsWith('-') && !m.Groups["r"].Value.TrimStart(':').StartsWith('+')).Select(m => m.Groups["n"].Value).Where(Erlaubt).Distinct()];
    [GeneratedRegex(@"\$(?:\$|\{?(?<n>[A-Za-z_][A-Za-z0-9_]*))")] private static partial Regex JederName();
    /// <summary>Werte, die Compose ohne Nachfrage aus der Umgebung dieses PCs nähme: durchgereichte Namen und Platzhalter in jeder Tiefe, außer den Geheimnissen.</summary>
    public static List<string> VomPc(SvBuch b) { var t = ServerCompose.Schreiben(b); var n = Namen(t); return [.. ServerCompose.Durchgereicht(b).Concat(JederName().Matches(t).Where(m => m.Groups["n"].Success).Select(m => m.Groups["n"].Value)).Distinct().Where(x => !n.Contains(x))]; }
    /// <summary>Macht aus ${NAME:-Text} nur ${NAME}, auch verschachtelt. Der Text dahinter kann vertraulich sein.</summary>
    public static string OhneVorgabe(string s)
    {
        var r = new System.Text.StringBuilder();
        for (var i = 0; i < s.Length; i++)
        {
            if (s[i] != '$' || i + 1 >= s.Length || s[i + 1] != '{') { r.Append(s[i]); if (s[i] == '$' && i + 1 < s.Length && s[i + 1] == '$') r.Append(s[++i]); continue; }
            var j = i + 2; while (j < s.Length && (char.IsAsciiLetterOrDigit(s[j]) || s[j] == '_')) j++; r.Append(s, i, j - i).Append('}'); var tiefe = 1; for (; j < s.Length && tiefe > 0; j++) tiefe += s[j] switch { '{' => 1, '}' => -1, _ => 0 }; i = j - 1;
        }
        return r.ToString();
    }
    [GeneratedRegex(@"\A(\$\{[A-Za-z_][A-Za-z0-9_]*\}|\$[A-Za-z_][A-Za-z0-9_]*)\z")] private static partial Regex NurName();
    /// <summary>Wert für die KI: nur der Name des Platzhalters, sonst leer.</summary>
    public static string NurPlatzhalter(string s) => OhneVorgabe(s) is var t && NurName().IsMatch(t) ? t : "";
    [GeneratedRegex(@"\$\{[A-Za-z_][A-Za-z0-9_]*:?-([^{}]*)\}")] private static partial Regex Innen();
    /// <summary>So sähe der Text aus, wenn überall die Vorgabe gilt.</summary>
    public static string MitVorgabe(string s) { for (var i = 0; i < 20 && Innen().Replace(s, "$1") is var t && t != s; i++) s = t; return s; }
    public static bool Dollar(string w) => Dollars().Matches(w).Any(m => m.Value == "$");
    public static string DollarFest(string w) => Dollars().Replace(w, m => m.Value == "$" ? "$$" : m.Value);
}
