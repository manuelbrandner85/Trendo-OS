using System.Text;
using System.Text.RegularExpressions;

namespace Trendo.Core.Technik.Mcu;

/// <summary>T-0823b/T-0823k: Zugangsdaten im Sketch erkennen und herausnehmen. Arduino-Brauch: <c>arduino_secrets.h</c> mit SECRET_SSID und SECRET_PASS.
/// Erkannte Werte stehen nie im Dokument, Export oder Protokoll – nur im Arbeitsspeicher und für die Dauer des Übersetzens im Arbeitsordner.
/// Der Text wird in Wörter, Texte und Kommentare zerlegt, dann gelten feste Regeln (Zuweisung, Vergleich, bekannte Aufrufe). Vollständig ist so eine Erkennung nie,
/// deshalb heißt es überall „erkannte Zugangsdaten“ und die Person sieht vor dem Weitergeben selbst nach.</summary>
public static partial class McuGeheim
{
    public const string Datei = "arduino_secrets.h";
    /// <summary>Steht in der Arbeitsfläche, bevor jemand exportiert.</summary>
    public const string ExportHinweis = "Trendo nimmt erkannte Zugangsdaten aus dem Sketch. Sieh ihn vor dem Weitergeben selbst kurz durch.";
    /// <summary>Namen in arduino_secrets.h und ihre Beschriftung.</summary>
    public static readonly (string Name, string Text)[] Felder = [("SECRET_SSID", "WLAN-Name"), ("SECRET_PASS", "WLAN-Passwort"), ("SECRET_USER", "Benutzername"), ("SECRET_KEY", "Schlüssel oder Dienst-Passwort")];
    const string Ssid = "SECRET_SSID", Pass = "SECRET_PASS", User = "SECRET_USER", Key = "SECRET_KEY";
    const RegexOptions Opt = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    const int Weit = 400; // so viele Wörter und Zeichen sieht eine Regel höchstens voraus

    // ---------------- Namen ----------------

    [GeneratedRegex(@"ssid|passw?or[dt]|kennwort|passwd|passphrase|(?<!com|kom|by)pass(?!end|iv|ier|age|eng|t(?![a-z]))|psk|pwd|token(?!i[sz])|api_?key|(?:wlan|wifi|wi_fi|netz|auth|access|privat|private)_?key|secret|schl(?:ue|ü)ssel|credential|user_?name|mqtt_?user|(?:wifi|wlan|mqtt|netz|net|my|ap|ota)_?pw(?!m)", Opt, 2000)] private static partial Regex Wort();
    [GeneratedRegex(@"(?:^|_|(?<=[a-z0-9]))(?:pw|Pw|PW)(?=$|_|[0-9]|[A-Z][a-z])", RegexOptions.CultureInvariant, 2000)] private static partial Regex PwTeil();
    [GeneratedRegex(@"(?:^|_)auth(?:$|_)|(?:^|[a-z0-9])Auth(?:$|_)", RegexOptions.CultureInvariant, 2000)] private static partial Regex AuthTeil();

    /// <summary>Welcher SECRET_-Name gehört zu diesem Wort? null = kein Geheimname.</summary>
    static string? Rolle(string w)
    {
        if (w.Length is 0 or > 200 || !Wort().IsMatch(w) && !PwTeil().IsMatch(w)) return null;
        var s = w.ToLowerInvariant(); bool H(string x) => s.Contains(x, StringComparison.Ordinal);
        return H("ssid") ? Ssid : H("user") && !H("pass") ? User : (H("wlan") || H("wifi")) && !H("token") && !H("api") ? Pass : H("mqtt") || H("token") || H("key") || H("secret") || H("schl") || H("user") ? Key : Pass;
    }
    /// <summary>„token“ heißt oft nur „Wort aus einem Befehl“: dann zählt ein Vergleich erst, wenn der Text nach einem Schlüssel aussieht.</summary>
    static bool Schwach(string w) => w.Contains("token", StringComparison.OrdinalIgnoreCase);
    static bool WieSchluessel(string t) => t.Length >= 12 || t.Any(char.IsDigit);

    /// <summary>Namen, hinter denen Paare aus WLAN-Name und Passwort stehen: <c>netze[] = {{"Netz", "Passwort"}}</c>.</summary>
    [GeneratedRegex(@"netz(?!teil|spannung|frequenz|strom|plan)|wlan|wi_?fi|network|hotspot|access_?point|credential|zugang|ssid|^ap(?:s|_?list)", Opt, 2000)] private static partial Regex Netzliste();
    [GeneratedRegex(@"men(?:u|ü)|text|tit(?:el|le)|label|stat(?:us|e)|meldung|message|hilfe|help|seite|page|sprach|lang|befehl|command|cmd|event|err(?:or)?|fehler|mod(?:e|us)|topic|thema|farbe|color|icon|symbol|taste|button", Opt, 2000)] private static partial Regex Anzeige();
    static bool WieNetze(string w) => w.Length is > 0 and <= 200 && Netzliste().IsMatch(w) && !Anzeige().IsMatch(w);

    // ---------------- Zerlegen ----------------

    enum A { Wort, Text, Kommentar, Zahl, Sonst }
    /// <param name="Innen">Beginn des Inhalts (Text nach den Anführungszeichen, Kommentar nach // oder /*).</param>
    /// <param name="Zeile">Nummer der Präprozessorzeile, 0 = normaler Code.</param>
    readonly record struct T(A Art, int Von, int Bis, int Innen, int InnenBis, int Zeile);

    static List<T> Zerlegen(string c)
    {
        var r = new List<T>(); int i = 0, zeile = 0, nr = 0; var anfang = true;
        while (i < c.Length)
        {
            var ch = c[i]; int von = i;
            if (ch == '\n') { if (!(i > 0 && (c[i - 1] == '\\' || c[i - 1] == '\r' && i > 1 && c[i - 2] == '\\'))) { zeile = 0; anfang = true; } i++; continue; }
            if (char.IsWhiteSpace(ch) || ch == '\\') { i++; continue; }
            if (ch == '/' && i + 1 < c.Length && c[i + 1] is '/' or '*')
            {
                var block = c[i + 1] == '*'; var e = c.IndexOf(block ? "*/" : "\n", i + 2, StringComparison.Ordinal); if (e < 0) e = c.Length; else if (!block && c[e - 1] == '\r') e--;
                i = block && e < c.Length ? e + 2 : e; r.Add(new(A.Kommentar, von, i, von + 2, Math.Max(von + 2, e), zeile)); continue;
            }
            if (anfang && ch == '#') zeile = ++nr;
            anfang = false;
            if (char.IsLetter(ch) || ch == '_')
            {
                while (i < c.Length && (char.IsLetterOrDigit(c[i]) || c[i] == '_')) i++;
                if (i >= c.Length || c[i] != '"' || c[von..i] is not ("R" or "L" or "u" or "U" or "u8" or "LR" or "uR" or "UR" or "u8R")) { r.Add(new(A.Wort, von, i, von, i, zeile)); continue; }
                if (c[i - 1] == 'R' && c.IndexOf('(', i, Math.Min(18, c.Length - i)) is >= 0 and var k)
                {
                    var schluss = ")" + c[(i + 1)..k] + "\""; var e = c.IndexOf(schluss, k + 1, StringComparison.Ordinal); var offen = e < 0; if (offen) e = c.Length;
                    i = offen ? e : e + schluss.Length; r.Add(new(A.Text, von, i, k + 1, e, zeile)); continue;
                }
            }
            if (c[i] == '"')
            {
                var innen = ++i; while (i < c.Length && c[i] != '"' && c[i] != '\n') { if (c[i] == '\\' && i + 1 < c.Length) { i++; if (c[i] == '\r' && i + 1 < c.Length && c[i + 1] == '\n') i++; } i++; }
                if (i > c.Length) i = c.Length; var zu = i < c.Length && c[i] == '"'; var e = i; if (!zu && e > innen && c[e - 1] == '\r') e--;
                i = zu ? i + 1 : e; r.Add(new(A.Text, von, i, innen, e, zeile)); continue;
            }
            if (ch == '\'') { var e = i + 1; while (e < c.Length && e - i < 12 && c[e] != '\'' && c[e] != '\n') e += c[e] == '\\' ? 2 : 1; if (e < c.Length && c[e] == '\'') { i = e + 1; r.Add(new(A.Zahl, von, i, von, i, zeile)); continue; } }
            if (char.IsDigit(ch)) { while (i < c.Length && (char.IsLetterOrDigit(c[i]) || c[i] is '.' or '_')) i++; r.Add(new(A.Zahl, von, i, von, i, zeile)); continue; }
            i += i + 1 < c.Length && c.AsSpan(i, 2) is "==" or "!=" or "<=" or ">=" or "->" or "::" or "+=" or "&&" or "||" ? 2 : 1; r.Add(new(A.Sonst, von, i, von, i, zeile));
        }
        return r;
    }

    // ---------------- Regeln ----------------

    static readonly HashSet<string> Huelle = new(StringComparer.Ordinal) { "F", "PSTR", "String", "FPSTR", "string", "QStringLiteral" };
    static readonly HashSet<string> KeinTyp = new(StringComparer.Ordinal) { "return", "else", "new", "throw", "case", "goto", "delete", "do", "and", "or", "not", "co_return", "co_await", "co_yield" };
    static readonly HashSet<string> Kopieren = new(StringComparer.Ordinal) { "strcpy", "strncpy", "strlcpy", "strcat", "strncat", "strlcat", "memcpy", "memmove", "sprintf", "snprintf" };
    static readonly HashSet<string> Vergleichen = new(StringComparer.Ordinal) { "strcmp", "strncmp", "strcasecmp", "strncasecmp", "memcmp", "strstr" };
    [GeneratedRegex(@"^set\w*(?:passw?or[dt]|kennwort|passwd|pass|psk|token|key|passphrase|secret|pwd|pw)$", Opt, 2000)] private static partial Regex Setzen();
    [GeneratedRegex(@"authorization|api-?key|token|x-auth|secret", Opt, 2000)] private static partial Regex Kopfzeile();

    /// <summary>Erkannte feste Zugangsdaten durch Namen aus arduino_secrets.h ersetzen. Auch halb getippte Texte ohne schließendes Anführungszeichen. Gibt den sauberen Code und die Zahl der Ersetzungen.</summary>
    public static (string Code, int Anzahl) Saeubern(string code)
    {
        var (s, n, namen) = Lauf(code, false);
        if (namen && !Einbindung().IsMatch(s)) s = $"#include \"{Datei}\"\n" + s;
        return (s, n);
    }
    [GeneratedRegex("^[ \t]*#[ \t]*include[ \t]*[\"<]arduino_secrets\\.h[\">]", RegexOptions.Multiline | Opt, 2000)] private static partial Regex Einbindung();

    static (string Code, int Anzahl, bool Namen) Lauf(string c, bool imKommentar)
    {
        var alle = Zerlegen(c); var t = alle.Where(x => x.Art != A.Kommentar).ToList(); var neu = new Dictionary<int, string>(); /* Beginn im Text → Ersatz */ var n = 0; var namen = false;
        string W(int i) => i >= 0 && i < t.Count && t[i].Art is A.Wort or A.Sonst ? c[t[i].Von..t[i].Bis] : "";
        bool IstText(int i) => i >= 0 && i < t.Count && t[i].Art == A.Text;
        string Inhalt(int i) => c[t[i].Innen..t[i].InnenBis];
        bool Gleich(int a, int b) => a >= 0 && b >= 0 && a < t.Count && b < t.Count && t[a].Zeile == t[b].Zeile;
        int Gruppe(int i) { while (IstText(i + 1) && Gleich(i, i + 1)) i++; return i; } // "a" "b" ist ein Text
        string GruppeText(int i) { var e = Gruppe(i); return i == e ? Inhalt(i) : string.Concat(Enumerable.Range(i, e - i + 1).Select(Inhalt)); }
        void Ersetzen(int i, string durch)
        {
            if (neu.ContainsKey(t[i].Von)) return; var e = Gruppe(i); if (GruppeText(i).Length == 0) return;
            n++; if (durch.StartsWith("SECRET_", StringComparison.Ordinal)) namen = true; for (var k = i; k <= e; k++) neu[t[k].Von] = k == i ? durch : "";
        }
        int Zurueck(int i) // i steht auf ) ] } → passende öffnende Klammer oder -1
        {
            var tief = 0; for (var k = i; k >= 0 && i - k < 100; k--) { var w = W(k); if (w is ")" or "]" or "}") tief++; else if (w is "(" or "[" or "{" && --tief == 0) return k; }
            return -1;
        }
        // Name links von einem Vergleich oder Punkt: pass, cfg.pass, doc["pass"], pass[0], server.arg("pass"), pass.c_str()
        string? NameVor(int i, int stufe = 0)
        {
            if (i < 0 || stufe > 4) return null;
            if (t[i].Art == A.Wort) return Rolle(W(i)) is null ? null : W(i);
            if (W(i) is not (")" or "]") || Zurueck(i) is not (> 0 and var k)) return null;
            if (i - k == 2 && IstText(k + 1)) return Rolle(Inhalt(k + 1)) is null ? null : Inhalt(k + 1);
            if (W(i) == "]") return NameVor(k - 1, stufe + 1);
            return i - k == 1 && W(k - 2) is "." or "->" ? NameVor(k - 3, stufe + 1) : k == i - 2 && t[k + 1].Art == A.Wort && t[k - 1].Art != A.Wort ? NameVor(k + 1, stufe + 1) : null;
        }
        string? NameNach(int i)
        {
            while (t.Count > i + 2 && t[i].Art == A.Wort && W(i + 1) is "." or "->" or "::") i += 2;
            if (i >= t.Count || t[i].Art != A.Wort) return null;
            if (W(i + 1) is "(" or "[") return IstText(i + 2) && W(i + 3) is ")" or "]" && Rolle(Inhalt(i + 2)) is not null ? Inhalt(i + 2) : W(i + 1) == "[" && Rolle(W(i)) is not null ? W(i) : null;
            return Rolle(W(i)) is null ? null : W(i);
        }
        // Direkte Texte eines Ausdrucks ab i: nicht die in fremden Aufrufen (server.arg("pass")) oder Klammern []
        (int Ende, List<int> Texte, List<string> Worte, bool Plus) Ausdruck(int i, bool argument)
        {
            var offen = new Stack<(string Art, bool Fremd)>(); var l = new List<int>(); var w = new List<string>(); var plus = false; int start = i, fremd = 0, z = i < t.Count ? t[i].Zeile : 0;
            for (; i < t.Count && i - start < Weit && t[i].Zeile == z; i++)
            {
                if (IstText(i)) { if (fremd == 0 && !neu.ContainsKey(t[i].Von)) { l.Add(i); i = Gruppe(i); } continue; }
                var s = W(i);
                switch (s)
                {
                    case "(" or "[" or "{": { var f = s == "[" || s == "(" && i > start && t[i - 1].Art == A.Wort && !Huelle.Contains(W(i - 1)); offen.Push((s, f)); if (f) fremd++; break; }
                    case ")" or "]" or "}": if (offen.Count == 0) return (i, l, w, plus); if (offen.Pop().Fremd) fremd--; break;
                    case "," when offen.Count == 0: return (i, l, w, plus);
                    case ";" when !offen.Any(x => x.Art == "{") || argument: return (i, l, w, plus);
                    case "+": if (fremd == 0) plus = true; break;
                    default: if (fremd == 0 && t[i].Art == A.Wort) w.Add(s); break;
                }
            }
            return (i, l, w, plus);
        }
        List<(int Von, List<int> Texte, List<string> Worte, bool Plus)> Argumente(int auf) // auf = Index der Klammer
        {
            var r = new List<(int, List<int>, List<string>, bool)>(); var i = auf + 1;
            while (i < t.Count && i - auf < Weit && r.Count < 12) { var (e, l, w, p) = Ausdruck(i, true); if (e > i || W(e) == ",") r.Add((i, l, w, p)); if (W(e) != ",") break; i = e + 1; }
            return r;
        }
        static bool Baustein(string x) => x.Length == 0 || x[^1] is ' ' or '=' or ':' or '"' or '\'' or '&' or '/' or '?' or ',' or '{'; // "Bearer " + token
        void Wert(int i, string name) // Ausdruck ab i gehört zum Geheimnamen
        {
            var eigen = name.StartsWith("SECRET_", StringComparison.Ordinal); var (_, l, _, plus) = Ausdruck(i, false); var ziel = eigen ? "\"\"" : Rolle(name) ?? Key;
            foreach (var x in l) if (!(plus && Baustein(GruppeText(x)))) Ersetzen(x, ziel);
        }
        bool Zusatz(int i) => W(i) is "PROGMEM" or "ICACHE_RODATA_ATTR" or "DRAM_ATTR" or "RTC_DATA_ATTR" or "const";
        bool InitListe(int i) // Foo() : a(1), pass("x")
        {
            for (var k = 0; k < 20 && W(i - 1) == ","; k++) { if (W(i - 2) is not (")" or "}") || Zurueck(i - 2) is not (> 0 and var auf)) return false; i = auf - 1; }
            return W(i - 1) == ":" && W(i - 2) == ")" && Zurueck(i - 2) is > 0 and var a && W(a - 2) is "" or ";" or "}" or "{" or "::" or "explicit" or ":" or "constexpr" or "inline";
        }

        // Strukturen mit ihren Feldern: struct Zugang { const char* name; const char* passwort; };
        var felder = new Dictionary<string, List<string>>(StringComparer.Ordinal); var felderBei = new Dictionary<int, List<string>>(); // Name bzw. schließende Klammer → Feldnamen
        for (var i = 0; i < t.Count; i++)
        {
            if (W(i) is not ("struct" or "class")) continue; var auf = i + 1; while (auf - i < 8 && auf < t.Count && W(auf) is not ("{" or ";" or "(" or "=" or "[")) auf++;
            if (W(auf) != "{") continue;
            var l = new List<string>(); var wort = ""; var fertig = false; var methode = false; int tief = 1, spitz = 0, j = auf + 1;
            for (; j < t.Count && j - auf < Weit; j++)
            {
                var w = W(j); if (w is "}" or ")" or "]") { if (--tief == 0) break; if (tief == 1 && w == "}" && methode) (wort, fertig, methode) = ("", false, false); continue; }
                if (tief == 1)
                {
                    if (w == "<") spitz++; else if (w == ">") spitz = Math.Max(0, spitz - 1);
                    else if (spitz > 0) continue;
                    else if (w == ":" && wort is "public" or "private" or "protected") wort = "";
                    else if (w == "(") { if (!fertig) methode = fertig = true; }
                    else if (w is ";" or "," or "=" or "[" or "{" or ":") { if (!fertig && wort.Length > 0) l.Add(wort); fertig = true; if (w is ";" || w == "," && !methode) (wort, fertig, methode) = ("", false, false); }
                    else if (t[j].Art == A.Wort && !fertig) wort = w;
                }
                if (w is "{" or "(" or "[") tief++;
            }
            if (tief != 0 || l.Count == 0) continue;
            felderBei[j] = l; if (auf > i + 1 && t[i + 1].Art == A.Wort) felder[W(i + 1)] = l; if (W(i - 1) == "typedef" && j + 1 < t.Count && t[j + 1].Art == A.Wort) felder[W(j + 1)] = l;
        }
        (string Name, List<string>? Felder) Typ(int i) // Typ vor dem Variablennamen an Stelle i
        {
            var j = i - 1; while (j >= 0 && i - j < 6 && W(j) is "*" or "&" or "const") j--;
            if (W(j) == "}") return ("", felderBei.GetValueOrDefault(j));
            if (W(j) == ">") for (var k = j - 1; k >= 0 && j - k < 10 && W(k) != ";"; k--) if (felder.TryGetValue(W(k), out var f)) return (W(k), f);
            return j >= 0 && t[j].Art == A.Wort ? (W(j), felder.GetValueOrDefault(W(j))) : ("", null);
        }
        void Eintrag(int auf, List<string>? f, bool netz) // {"Netz", "Passwort"}; auf = Klammer
        {
            var a = Argumente(auf); bool Nur(int k) => k < a.Count && IstText(a[k].Von) && a[k].Texte.Count == 1;
            string? Feld(string x) => Rolle(x) ?? (x.ToLowerInvariant() is "name" or "netz" or "netzname" or "network" && f!.Any(y => Rolle(y) is Pass) ? Ssid : null);
            if (f is not null && f.Any(x => Rolle(x) is not null))
                for (var k = 0; k < a.Count; k++) { if (W(a[k].Von) != "." && Feld(f[k % f.Count]) is { } r) foreach (var x in a[k].Texte) if (!Schwach(f[k % f.Count]) || WieSchluessel(GruppeText(x))) Ersetzen(x, r); }
            if (netz && Nur(0) && Nur(1)) { Ersetzen(a[0].Von, Ssid); Ersetzen(a[1].Von, Pass); }
        }
        void Liste(int i) // Name an Stelle i, dahinter [] = { … } oder { … }
        {
            var k = i + 1; var feld = false; while (k - i < 30 && Gleich(i, k) && (W(k) == "[" || Zusatz(k))) { if (W(k) == "[") { feld = true; while (Gleich(i, k) && W(k) != "]" && k - i < 30) k++; } k++; }
            if (W(k) == "=") k++; if (k < t.Count && t[k].Art == A.Wort && W(k + 1) == "{") k++; if (W(k) != "{") return;
            var (typ, f) = Typ(i); var geheim = f is not null && f.Any(x => Rolle(x) is not null); var netz = WieNetze(W(i)) && !Anzeige().IsMatch(typ) || WieNetze(typ) && !Anzeige().IsMatch(W(i)); if (!geheim && !netz) return;
            var j = k + 1; var erste = true;
            for (; j < t.Count && j - k < 4000; erste = false)
            {
                if (W(j) == ",") { j++; continue; }
                if (t[j].Art == A.Wort && W(j + 1) is "{" or "(") j++;
                if (W(j) is not ("{" or "(")) break;
                var auf = j; if (W(auf + 1) == "{") auf++; Eintrag(auf, f, netz); // std::array hat eine Klammer mehr
                if (auf > j) { j = auf; continue; }
                var tief = 0; var e = j; for (; e < t.Count && e - j < Weit; e++) { if (W(e) is "{" or "(") tief++; else if (W(e) is "}" or ")" && --tief == 0) break; }
                if (tief != 0) break; j = e + 1;
            }
            if ((erste || W(j) != "}") && (geheim || !feld && WieNetze(typ))) Eintrag(k, f, !feld && WieNetze(typ)); // eine einzelne Struktur oder Liste ohne innere Klammern
        }

        for (var i = 0; i < t.Count; i++)
        {
            if (t[i].Zeile > 0 && W(i) == "#")
            {
                if (W(i + 1) != "define" || !Gleich(i, i + 2)) { var z = t[i].Zeile; while (i + 1 < t.Count && t[i + 1].Zeile == z) i++; continue; } // #include, #error … bleiben
                var name = W(i + 2); var wert = i + 3; if (!Gleich(i, wert) || W(wert) == "(" && t[wert].Von == t[i + 2].Bis) { i += 2; continue; } // Makro mit Parametern: der Rest wird wie Code gelesen
                var bekannt = !imKommentar && Felder.Any(f => f.Name == name) && IstText(wert) && !Gleich(i, Gruppe(wert) + 1) && GruppeText(wert).Length > 0;
                if (bekannt)
                { // sonst würde diese Zeile den Wert aus arduino_secrets.h wieder überschreiben
                    n++; namen = true; for (var k = i; k <= Gruppe(wert); k++) neu[t[k].Von] = k == i ? $"// {name} steht in der Datei mit den Zugangsdaten" : "";
                }
                else if (Rolle(name) is not null) Wert(wert, name);
                else if (AuthTeil().IsMatch(name) && IstText(wert) && GruppeText(wert) is { Length: >= 16 } g && !g.Contains(' ')) Ersetzen(wert, Key);
                i += 2; continue;
            }
            if (IstText(i))
            {
                if (neu.ContainsKey(t[i].Von)) continue;
                var e = Gruppe(i); var text = GruppeText(i); string? name = null;
                if (W(i - 1) is "==" or "!=") name = NameVor(i - 2); if (name is null && W(e + 1) is "==" or "!=") name = NameNach(e + 2);
                if (name is not null && (!Schwach(name) || WieSchluessel(text))) Ersetzen(i, Rolle(name)!);
                else if (i > 0 && t[i - 1].Art == A.Wort && Gleich(i - 1, i) && Rolle(W(i - 1)) is { } r && !W(i - 1).StartsWith("SECRET_", StringComparison.Ordinal)) Ersetzen(i, r); // halb getippt: password "geheim
                if (text.Contains("PRIVATE KEY-----", StringComparison.Ordinal)) Ersetzen(i, "\"\"");
                i = e; continue;
            }
            if (W(i) == "]" && IstText(i - 1) && W(i - 2) == "[" && W(i + 1) is "=" or "+=" && Rolle(Inhalt(i - 1)) is not null) { Wert(i + 2, Inhalt(i - 1)); continue; } // doc["pass"] = "…"
            if (t[i].Art != A.Wort) continue;
            var wort = W(i); var rolle = Rolle(wort);
            if (W(i + 1) is "[" or "=" or "{" || Zusatz(i + 1)) Liste(i);
            else if (W(i + 1) == "." && W(i + 2) is "push_back" or "emplace_back" or "add" or "insert" && W(i + 3) == "(" && WieNetze(wort)) Eintrag(W(i + 4) == "{" ? i + 4 : i + 3, null, true);
            if (rolle is not null || AuthTeil().IsMatch(wort))
            {
                var k = i + 1; while (Gleich(i, k) && (W(k) == "[" || Zusatz(k)) && k - i < 30) { if (W(k) == "[") { while (Gleich(i, k) && W(k) != "]" && k - i < 30) k++; } k++; }
                var deklariert = W(i + 1) is "{" or "(" && (W(i - 1) is "*" or "&" && W(i + 1) == "{" || i > 0 && t[i - 1].Art == A.Wort && Gleich(i - 1, i) && !KeinTyp.Contains(W(i - 1)) && t[i].Zeile == 0 || InitListe(i));
                if (rolle is null) { if (W(k) == "=" && IstText(k + 1) && GruppeText(k + 1) is { Length: >= 16 } g && !g.Contains(' ')) Ersetzen(k + 1, Key); }
                else if (W(k) is "=" or "+=") Wert(k + 1, wort);
                else if (deklariert && (W(i + 1) == "(" || k == i + 1)) Wert(i + 2, wort);
            }
            if (W(i + 1) is "." or "->" && rolle is not null && W(i + 3) == "(" && W(i + 2) is "equals" or "equalsIgnoreCase" or "compareTo" or "equalsConstantTime" or "compare" or "concat" or "assign" or "append" or "startsWith")
                foreach (var a in Argumente(i + 3)) foreach (var x in a.Texte) if (!Schwach(wort) || WieSchluessel(GruppeText(x))) Ersetzen(x, rolle);
            if (W(i + 1) == "(") Aufruf(i, wort);
        }

        void Aufruf(int i, string f)
        {
            var vor = W(i - 1) is "." or "->" or "::" ? W(i - 2).ToLowerInvariant() : ""; var kurz = f.EndsWith("_P", StringComparison.Ordinal) ? f[..^2] : f;
            void Feste(params string?[] namenJe) { var a = Argumente(i + 1); for (var k = 0; k < a.Count; k++) if (namenJe[Math.Min(k, namenJe.Length - 1)] is { } s) foreach (var x in a[k].Texte) Ersetzen(x, s); }
            if (vor == "blynk" && f is "begin" or "config") Feste(Key, f == "begin" ? Ssid : null, f == "begin" ? Pass : null, null);
            else if (vor == "firebase" && f == "begin") Feste(null, Key, null);
            else if (f is "addAP" or "softAP" or "beginAP" or "beginEnterprise" or "autoConnect" or "startConfigPortal" || f.Equals("begin", StringComparison.OrdinalIgnoreCase) && (vor.Contains("wifi") || vor.Contains("wlan") || vor.Contains("multi"))) Feste(Ssid, Pass, User, User, Pass);
            else if (f == "connect" && vor.Length > 0)
            {
                var a = Argumente(i + 1); if (a.Count < 3 || a.Count == 5 && a[2].Texte.Count == 0) return; // 5 Angaben ohne Passwort: letzter Wille (Thema, QoS, behalten, Text)
                if (t[a[2].Von].Art != A.Zahl) foreach (var x in a[1].Texte) Ersetzen(x, User);
                foreach (var x in a[2].Texte) Ersetzen(x, Key);
            }
            else if (f is "setCredentials" or "setUsernamePassword" or "setAuthorization" or "setAuthentication" or "authenticate" or "setProxyAuthorization") { if (Argumente(i + 1).Count == 1) Feste(Key); else Feste(User, Key, null); }
            else if (Setzen().IsMatch(f)) { var a = Argumente(i + 1); if (a.Count is 1 or 2) foreach (var x in a[^1].Texte) if (!f.Equals("setKey", StringComparison.OrdinalIgnoreCase) || GruppeText(x).Length >= 12) Ersetzen(x, f.Contains("pass", StringComparison.OrdinalIgnoreCase) ? Pass : Key); }
            else if (f is "addHeader" or "sendHeader" or "setHeader") { var a = Argumente(i + 1); if (a.Count >= 2 && a[0].Texte.Count == 1 && Kopfzeile().IsMatch(GruppeText(a[0].Texte[0])) && !a[1].Plus) foreach (var x in a[1].Texte) if (!GruppeText(x).Contains('%')) Ersetzen(x, Key); }
            else if (f is "writeField" or "writeFields") { var a = Argumente(i + 1); if (a.Count > 0) foreach (var x in a[^1].Texte) if (GruppeText(x).Length >= 12) Ersetzen(x, Key); }
            else if (f is "getString" or "value" or "putString" or "setenv") { var a = Argumente(i + 1); if (a.Count >= 2 && a[0].Texte.Count == 1 && Rolle(GruppeText(a[0].Texte[0])) is { } r) foreach (var x in a[1].Texte) Ersetzen(x, r); } // prefs.getString("pass", "…")
            else if (Kopieren.Contains(kurz) || Vergleichen.Contains(kurz))
            {
                var a = Argumente(i + 1); for (var k = 0; k < Math.Min(a.Count, kurz.EndsWith("printf", StringComparison.Ordinal) ? 12 : 2); k++)
                    if (a.Where((_, j) => j != k && j < 2).SelectMany(x => x.Worte).FirstOrDefault(x => Rolle(x) is not null && !x.StartsWith("SECRET_", StringComparison.Ordinal)) is { } name)
                        foreach (var x in a[k].Texte) if (!GruppeText(x).Contains('%') && (!Vergleichen.Contains(kurz) || !Schwach(name) || WieSchluessel(GruppeText(x)))) Ersetzen(x, Rolle(name)!);
            }
        }

        // Zusammensetzen: ersetzte Stellen, in allen übrigen Texten und Kommentaren noch Adressen, JSON und bekannte Schlüsselformen
        var sb = new StringBuilder(c.Length); var bis = 0;
        foreach (var x in alle)
        {
            if (neu.TryGetValue(x.Von, out var d)) { Luecke(x.Von, d.Length == 0); sb.Append(d); bis = x.Bis; continue; }
            if (x.Art is not (A.Text or A.Kommentar)) continue;
            Luecke(x.Von, false); var innen = c[x.Innen..x.InnenBis]; if (x.Art == A.Kommentar && !imKommentar) { var (k, m, _) = Lauf(innen, true); n += m; innen = KommentarZeilen(k, ref n); }
            sb.Append(c, x.Von, x.Innen - x.Von).Append(Innen(innen, ref n)).Append(c, x.InnenBis, x.Bis - x.InnenBis); bis = x.Bis;
        }
        sb.Append(c, bis, c.Length - bis); return (n == 0 ? c : sb.ToString(), n, namen);
        void Luecke(int von, bool weg) { if (!weg || c.AsSpan(bis, von - bis).Trim(" \t").Length > 0) sb.Append(c, bis, von - bis); bis = von; }
    }

    // ---------------- In Texten und Kommentaren ----------------

    [GeneratedRegex(@"(?<a>[a-z][a-z0-9+.-]{0,20}://)(?![^\s/@""]{0,200}%s)[^\s/@""]{1,200}@", Opt, 2000)] private static partial Regex Url();
    [GeneratedRegex(@"(?<a>[?&](?:token|key|api_?key|appid|access_?token|pass\w{0,20}|pwd|pw)=)(?![%{<])[^&""'\\\s]+", Opt, 2000)] private static partial Regex UrlWert();
    [GeneratedRegex(@"(?<q>\\?[""'])(?<n>\w{2,40})\k<q>(?<m>\s{0,5}:\s{0,5})\k<q>(?![%{<])(?<w>[^""'\\\r\n]{1,400})", RegexOptions.CultureInvariant, 2000)] private static partial Regex JsonWert();
    [GeneratedRegex(@"\bgh[pousr]_[A-Za-z0-9]{30,255}|\bgithub_pat_[A-Za-z0-9_]{30,255}|\bxox[abprs]-[A-Za-z0-9-]{10,255}|\bsk-[A-Za-z0-9_-]{20,255}|\bAIza[0-9A-Za-z_-]{35}|\bAKIA[0-9A-Z]{16}|\beyJ[\w-]{10,2000}\.[\w-]{10,2000}\.[\w-]{5,2000}|(?<![0-9])[0-9]{8,10}:[A-Za-z0-9_-]{35}|(?<=\b[Bb]earer )[A-Za-z0-9._~+/-]{16,2000}=*|(?<=\b[Bb]asic )(?=[A-Za-z+/]*[0-9A-Z=])[A-Za-z0-9+/]{12,2000}=*", RegexOptions.CultureInvariant, 2000)] private static partial Regex Form();

    static string Innen(string s, ref int n)
    {
        if (s.Length < 5) return s; var k = n;
        s = Url().Replace(s, m => { k++; return m.Groups["a"].Value; });
        s = UrlWert().Replace(s, m => { k++; return m.Groups["a"].Value; });
        s = JsonWert().Replace(s, m => { if (Rolle(m.Groups["n"].Value) is null || m.Groups["w"].Value.StartsWith("SECRET_", StringComparison.Ordinal)) return m.Value; k++; var q = m.Groups["q"].Value; return q + m.Groups["n"].Value + q + m.Groups["m"].Value + q; });
        s = Form().Replace(s, _ => { k++; return ""; });
        n = k; return s;
    }

    [GeneratedRegex(@"(?<!\w)(?<n>\w{2,60})(?:\s{0,10}[:=]|(?<ist>\s{1,10}(?:ist|lautet|is)(?=\s)))\s{0,10}(?=\S)", Opt, 2000)] private static partial Regex Angabe();
    static readonly HashSet<string> Verweis = new(StringComparer.OrdinalIgnoreCase) { "siehe", "see", "steht", "stehen", "im", "in", "unter", "auf", "bitte", "wird", "werden", "kommt", "kommen", "aus", "vom", "von", "hier", "nicht", "kein", "keine", "from", "todo", "optional", "muss", "mindestens", "leer", "none", "dein", "deine", "your", "der", "die", "das", "the", "nur", "ein", "eine" };

    static string KommentarZeilen(string s, ref int n)
    {
        if (s.Length < 4) return s; var zeilen = s.Split('\n');
        for (var i = 0; i < zeilen.Length; i++)
            foreach (Match m in Angabe().Matches(zeilen[i]))
            {
                if (Rolle(m.Groups["n"].Value) is null) continue;
                var ab = m.Index + m.Length; var rest = zeilen[i][ab..]; var cr = rest.EndsWith('\r'); var w = rest.TrimEnd('\r', ' ', '\t', '*'); var worte = w.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (worte.Length == 0 || w.StartsWith("(entfernt)", StringComparison.Ordinal) || w.StartsWith("SECRET_", StringComparison.Ordinal) || w.StartsWith("\"\"", StringComparison.Ordinal)) continue;
                static bool Geheim(string x) => x.Length >= 6 && x.Any(char.IsDigit) && x.Any(char.IsLetter);
                if ((m.Groups["ist"].Success || Verweis.Contains(worte[0].Trim(',', '.', ':'))) && !worte.Any(Geheim)) continue;
                zeilen[i] = zeilen[i][..ab] + "(entfernt)" + (cr ? "\r" : ""); n++; break;
            }
        return string.Join('\n', zeilen);
    }

    // ---------------- Datei mit den Zugangsdaten ----------------

    public static bool Enthaelt(string code) => Saeubern(code).Anzahl > 0;
    public static bool Braucht(string code) => code.Contains(Datei, StringComparison.Ordinal);
    static string C(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "");
    public static string Inhalt(IReadOnlyDictionary<string, string>? werte = null) => "// Zugangsdaten nur hier eintragen und diese Datei nicht weitergeben\n" + string.Concat(Felder.Select(f => $"#define {f.Name} \"{C(werte?.GetValueOrDefault(f.Name) ?? "")}\"\n"));
    public static string Schwaerzen(string text, IEnumerable<string> werte) { foreach (var w in werte.Where(w => w.Length > 0).OrderByDescending(w => w.Length)) text = text.Replace(w, "•••", StringComparison.Ordinal).Replace(C(w), "•••", StringComparison.Ordinal); return text; }
}
