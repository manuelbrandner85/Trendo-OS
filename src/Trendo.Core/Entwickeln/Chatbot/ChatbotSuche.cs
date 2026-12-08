using System.Text;
using System.Text.RegularExpressions;

namespace Trendo.Core.Entwickeln.Chatbot;

/// <summary>Ein Absatz aus einem Wissenstext mit seinen Wortstämmen.</summary>
public sealed record CbStueck(string Titel, string Abschnitt, string Text, HashSet<string> Worte, HashSet<string> Kopf) { public string Quelle => Abschnitt.Length > 0 ? $"{Titel}, {Abschnitt}" : Titel; }

/// <summary>T-0825c: Suche ohne KI. Dieselben Regeln stehen in chatbot.js, ein Test vergleicht beide.</summary>
public static partial class ChatbotSuche
{
    static readonly string[] Endungen = ["ern", "em", "en", "er", "es", "e", "n", "s"];
    /// <summary>Wörter ohne eigenen Sinn, gefaltet und als Stamm.</summary>
    public static readonly string[] Stopp = [.. "der die das den dem des ein eine einen einem einer eines und oder aber ich du er sie es wir ihr mein dein euer eure ist sind war hat habt haben habe hast wird werden kann kannst können könnt könnte muss müssen soll darf dürfen gibt gib mir mich dir dich uns euch in im an am auf zu zum zur von vom bei mit für aus um über unter nach vor wie was wer wo wann welche welcher welches warum wieso ob dass auch noch nur nicht kein keine bitte hallo danke mal denn so man sich etwas the is are to of".Split(' ').Select(w => Stamm(Falten(w))).Distinct()];
    static readonly HashSet<string> StoppSatz = [.. Stopp];
    public static string Falten(string t) { t = t.Normalize(NormalizationForm.FormC).ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss"); return new string([.. t.Normalize(NormalizationForm.FormD).Where(c => c is < '̀' or > 'ͯ')]).Trim(); }
    public static string Stamm(string w) { if (w.Length > 4 && !char.IsAsciiDigit(w[0])) foreach (var e in Endungen) if (w.EndsWith(e, StringComparison.Ordinal) && w.Length - e.Length >= 3) return w[..^e.Length]; return w; }
    [GeneratedRegex("[a-z0-9]+")] private static partial Regex Wort();
    [GeneratedRegex(@"\A {0,3}#{1,6}[ \t]+(\S.{0,199})\z")] private static partial Regex Kopfzeile();
    public static IEnumerable<string> Staemme(string t) => Wort().Matches(Falten(t)).Select(m => Stamm(m.Value)).Where(w => !StoppSatz.Contains(w));

    /// <summary>Zerlegt Wissenstexte an Leerzeilen. Zeilen mit # sind Überschriften.</summary>
    public static List<CbStueck> Stuecke(CbBuch b)
    {
        var r = new List<CbStueck>(); foreach (var w in b.Wissen)
        {
            var abschnitt = ""; var zeilen = new List<string>();
            void Raus()
            {
                var t = string.Join('\n', zeilen).Trim(); zeilen.Clear(); if (t.Length == 0) return; HashSet<string> kopf = [.. Staemme(w.Titel + " " + abschnitt + " " + w.Woerter)];
                while (t.Length > 0) { var n = t.Length; if (n > 1200) { n = t.LastIndexOfAny(['.', '!', '?', '\n', ' '], 1199) + 1; if (n < 200) n = 1200; if (char.IsHighSurrogate(t[n - 1])) n--; } var s = t[..n].Trim(); t = t[n..].Trim(); if (s.Length > 0) r.Add(new(w.Titel, abschnitt, s, [.. Staemme(s), .. kopf], kopf)); }
            }
            foreach (var z in w.Text.Replace("\r\n", "\n").Split('\n')) if (Kopfzeile().Match(z) is { Success: true } m) { Raus(); abschnitt = m.Groups[1].Value.TrimEnd('#', ' ', '\t'); } else if (z.Trim().Length == 0) Raus(); else zeilen.Add(z);
            Raus();
        }
        return r;
    }
    /// <summary>Gleich, gemeinsamer Wortanfang ab fünf Zeichen oder ein Tippfehler ab sechs Zeichen.</summary>
    public static bool Passt(string a, string b) => a == b || Math.Min(a.Length, b.Length) is var n && n >= 5 && !char.IsAsciiDigit(a[0]) && (a.StartsWith(b, StringComparison.Ordinal) || b.StartsWith(a, StringComparison.Ordinal) || n >= 6 && EinFehler(a, b));
    static bool EinFehler(string a, string b) { if (a.Length > b.Length) (a, b) = (b, a); if (b.Length - a.Length > 1) return false; var i = 0; while (i < a.Length && a[i] == b[i]) i++; return a.Length == b.Length ? a[(i + 1)..] == b[(i + 1)..] || i + 1 < a.Length && a[i] == b[i + 1] && a[i + 1] == b[i] && a[(i + 2)..] == b[(i + 2)..] : a[i..] == b[(i + 1)..]; }
    /// <summary>Bester Absatz oder null. Seltene Wörter zählen mehr; der Anteil der gefundenen Wörter muss die Schwelle erreichen.</summary>
    public static (CbStueck Stueck, double Anteil)? Suchen(IReadOnlyList<CbStueck> l, string frage, double schwelle)
    {
        var f = Staemme(frage).Distinct().Take(40).ToList(); if (f.Count == 0 || l.Count == 0) return null; var treffer = f.Select(w => l.Select(s => s.Worte.Any(x => Passt(w, x))).ToArray()).ToList(); var gewicht = treffer.Select(t => { var n = t.Count(x => x); return Math.Log(1 + (l.Count - n + 0.5) / (n + 0.5)); }).ToList(); var summe = gewicht.Sum(); (int I, double A, int K)? best = null;
        for (var i = 0; i < l.Count; i++) { double a = 0; var k = 0; for (var j = 0; j < f.Count; j++) if (treffer[j][i]) { a += gewicht[j]; if (l[i].Kopf.Any(x => Passt(f[j], x))) k++; } a = Math.Floor(a / summe * 1e6 + 0.5); if (a > 0 && (best is not { } v || a > v.A || a == v.A && k > v.K)) best = (i, a, k); }
        return best is { } z && z.A >= Math.Floor(schwelle * 1e6 + 0.5) ? (l[z.I], z.A / 1e6) : null;
    }
}
