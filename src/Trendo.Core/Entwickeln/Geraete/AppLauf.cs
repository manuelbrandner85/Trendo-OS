using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace Trendo.Core.Entwickeln.Geraete;

/// <summary>T-0825b: führt einen <see cref="AppPlan"/> aus. lauf.js und Lauf.kt sind dieselbe Logik in anderer Sprache; ein Test vergleicht alle drei nach zufälligen Bedienfolgen.
/// Alle Werte sind Text: Zahlen mit Komma und höchstens zwei Nachkommastellen, Ja-Nein als „ja“ und „nein“.</summary>
public sealed class AppLauf
{
    public sealed class Zeile { public string[] F = []; public bool H; }
    public static readonly Regex Platz = new(@"\{([a-z][a-z0-9_]*(?:\.[a-z0-9]+)?)\}", RegexOptions.CultureInvariant);
    static readonly Regex ZahlForm = new(@"^(-?)([0-9]{1,9})(?:[.,]([0-9]{1,2}))?\z", RegexOptions.CultureInvariant);
    static readonly Regex AdressForm = new(@"^https://[A-Za-z0-9.-]+(:[0-9]{1,5})?([/?#][!#-&(-;=?-\[\]_a-z~]*)?\z", RegexOptions.CultureInvariant);
    const long Grenze = 99_999_999_999; const int MaxArbeit = 2_000_000;
    const string KeineZahl = "Bitte eine Zahl eintragen, zum Beispiel 12,50.", Leer = "Bitte zuerst ausfüllen.";

    readonly AppPlan _p; readonly Func<string, string> _uhr; readonly List<string> _weg = [];
    Zeile? _zeile; List<Zeile>? _liste; int _ab, _arbeit; bool _auf;
    public Dictionary<string, string> Werte { get; } = [];
    public Dictionary<string, List<Zeile>> Listen { get; } = [];
    public string Seite { get; private set; }
    public bool Timer { get; private set; }
    /// <summary>Was die Oberfläche tun soll: „meldung:…“, „vibrieren“, „oeffnen:…“, „ende“.</summary>
    public List<string> Wirkung { get; } = [];

    /// <param name="uhr">Liefert „heute“ (TT.MM.JJJJ) und „uhrzeit“ (HH:MM).</param>
    public AppLauf(AppPlan plan, Func<string, string>? uhr = null)
    {
        _p = plan; _uhr = uhr ?? (k => DateTime.Now.ToString(k == "heute" ? "dd.MM.yyyy" : "HH:mm", System.Globalization.CultureInfo.InvariantCulture));
        foreach (var w in plan.Werte) Werte[w.Id] = w.Start;
        foreach (var l in plan.Listen) Listen[l.Id] = [.. l.Start.Select(z => new Zeile { F = [.. z] })];
        Seite = plan.Seiten[0].Id;
    }
    /// <summary>T-0825k: Je Bedienung bleiben höchstens die letzten zehn Wirkungen, es öffnet sich höchstens eine Adresse, und die Rechenarbeit ist begrenzt.</summary>
    void Beginn() { _ab = Wirkung.Count; _arbeit = 0; _auf = false; }
    void Wirke(string w) { if (w.StartsWith("oeffnen:", StringComparison.Ordinal)) { if (_auf) return; _auf = true; } if (Wirkung.Count - _ab >= 10) Wirkung.RemoveAt(Wirkung.FindIndex(_ab, x => !x.StartsWith("oeffnen:", StringComparison.Ordinal))); Wirkung.Add(w); }
    public void Starten() { Beginn(); Ereignis("start", "", -1); Ereignis("seite", Seite, -1); }
    public void Tippen(string teil) { Beginn(); Ereignis("tippen", teil, -1); }
    public void ZeileTippen(string teil, int zeile) { Beginn(); Ereignis("zeile", teil, zeile); }
    public void Eingabe(string wert, string text) { Beginn(); if (Setze(wert, text)) Ereignis("aendert", wert, -1); }
    public void Zurueck() { Beginn(); if (Heim()) Ereignis("seite", Seite, -1); }
    /// <summary>Holt vergangene Sekunden nach, höchstens einen Tag.</summary>
    public void Takt(long sekunden) { Beginn(); for (var i = 0L; i < Math.Min(sekunden, 86_400) && Timer; i++) Ereignis("takt", "", -1); }

    // ---------------- Zahlen und Texte ----------------

    /// <summary>Zahl in Hundertsteln oder null.</summary>
    public static long? Zahl(string? t)
    {
        var m = ZahlForm.Match((t ?? "").Trim(' ')); if (!m.Success) return null;
        var n = long.Parse(m.Groups[2].Value) * 100; var k = m.Groups[3].Value; if (k != "") n += long.Parse(k.Length == 1 ? k + "0" : k);
        return m.Groups[1].Value == "-" ? -n : n;
    }
    static string Zwei(long n) => (n < 10 ? "0" : "") + n;
    public static string ZahlText(long n) { var a = Math.Abs(n); var k = a % 100; return (n < 0 ? "-" : "") + a / 100 + (k == 0 ? "" : k % 10 == 0 ? "," + k / 10 : "," + Zwei(k)); }
    static string Geld(long n) { var a = Math.Abs(n); return (n < 0 ? "-" : "") + a / 100 + "," + Zwei(a % 100); }
    static string Zeit(long n) { var s = Math.Max(0, n / 100); var h = s / 3600; return (h > 0 ? h + ":" + Zwei(s / 60 % 60) : "" + s / 60) + ":" + Zwei(s % 60); }
    static BigInteger Runde(BigInteger a, BigInteger b) { var neg = a.Sign * b.Sign < 0; a = BigInteger.Abs(a); b = BigInteger.Abs(b); var q = (2 * a + b) / (2 * b); return neg ? -q : q; }
    public static bool AdresseGut(string? t) => t is { Length: <= 500 } && AdressForm.IsMatch(t);
    static string Kurz(string t) { if (t.Length <= AppPlan.MaxText) return t; t = t[..AppPlan.MaxText]; return char.IsHighSurrogate(t[^1]) ? t[..^1] : t; }

    string? Wert(string key)
    {
        _arbeit++;
        if (key is "heute" or "uhrzeit") return _uhr(key);
        var i = key.IndexOf('.'); var vorn = i < 0 ? key : key[..i]; var hinten = i < 0 ? "" : key[(i + 1)..];
        if (vorn == "zeile") return hinten is not ("1" or "2" or "3" or "4") ? null : _zeile is { } z && hinten[0] - '1' < z.F.Length ? z.F[hinten[0] - '1'] : "";
        if (Werte.TryGetValue(vorn, out var w)) return hinten switch { "" => w, "zeit" => Zahl(w) is { } a ? Zeit(a) : w, "geld" => Zahl(w) is { } b ? Geld(b) : w, _ => null };
        if (!Listen.TryGetValue(vorn, out var l)) return null; _arbeit += l.Count;
        if (hinten == "anzahl") return "" + l.Count;
        if (hinten == "offen") return "" + l.Count(x => !x.H);
        if (hinten is not ("summe1" or "summe2" or "summe3" or "summe4")) return null;
        var s = hinten[5] - '1'; var summe = 0L; foreach (var x in l) if (s < x.F.Length && Zahl(x.F[s]) is { } q) summe += q; return Geld(summe);
    }
    /// <summary>Ersetzt {namen} in einem Durchgang. Unbekanntes bleibt stehen, eingesetzter Text wird nicht noch einmal ersetzt.</summary>
    public string Fuelle(string text) => Platz.Replace(text, m => Wert(m.Groups[1].Value) ?? m.Value);

    bool Falls(AppRegel r)
    {
        if (r.FallsWert == "") return true;
        var a = Wert(r.FallsWert) ?? ""; if (r.FallsOp == "leer") return a == ""; if (r.FallsOp == "nichtleer") return a != "";
        var b = Fuelle(r.FallsZu); var x = Zahl(a); var y = Zahl(b); var beide = x is not null && y is not null;
        return r.FallsOp switch { "gleich" => beide ? x == y : a == b, "ungleich" => beide ? x != y : a != b, "groesser" => beide && x > y, "kleiner" => beide && x < y, "mindestens" => beide && x >= y, _ => beide && x <= y };
    }

    // ---------------- Regeln ----------------

    bool Setze(string id, string text) { text = Kurz(text); if (Werte[id] == text) return false; Werte[id] = text; return true; }
    bool Halt(string meldung) { Wirke("meldung:" + meldung); return false; }
    void Verloren() { if (_zeile is not null && !_liste!.Contains(_zeile)) _zeile = null; }
    void Spalten(string[] f, string text) { var teile = text.Split('|'); for (var i = 0; i < f.Length; i++) f[i] = i < teile.Length ? Kurz(Fuelle(teile[i]).Trim(' ')) : ""; }
    bool Heim() { if (_weg.Count == 0) { Wirke("ende"); return false; } Seite = _weg[^1]; _weg.RemoveAt(_weg.Count - 1); return true; }

    /// <summary>Erst alle Bedingungen prüfen, dann alle passenden Regeln von oben nach unten ausführen. Geänderte Werte lösen danach „Wert ändert sich“ aus.</summary>
    void Ereignis(string wenn, string ziel, int zeile)
    {
        if (wenn == "zeile") { var l = Listen[_p.TeilOf(ziel)!.Ziel]; if (zeile < 0 || zeile >= l.Count) return; _liste = l; _zeile = l[zeile]; }
        var offen = new Queue<(string Wenn, string Ziel)>(); offen.Enqueue((wenn, ziel)); var schritte = 0;
        while (offen.Count > 0)
        {
            if (++schritte > 50) { Kreis(wenn); return; }
            var e = offen.Dequeue();
            foreach (var r in _p.Regeln.Where(r => r.Wenn == e.Wenn && r.Ziel == e.Ziel && Falls(r)).ToList()) foreach (var t in r.Dann) { if (++_arbeit > MaxArbeit) { Kreis(wenn); return; } if (!Tue(t, offen)) return; }
        }
    }
    /// <summary>Ein Timer, dessen Regeln sich im Kreis drehen, hört auf, sonst kommt die Meldung jede Sekunde wieder.</summary>
    void Kreis(string wenn) { if (wenn == "takt") Timer = false; Halt("Die Regeln drehen sich im Kreis."); }

    bool Tue(AppTat t, Queue<(string, string)> offen)
    {
        switch (t.Was)
        {
            case "setze":
                var w = Fuelle(t.Text); var art = _p.WertOf(t.Ziel)!.Art;
                if (art == "zahl") { if (Zahl(w) is not { } g) return Halt(KeineZahl); w = ZahlText(g); } else if (art == "janein") w = w == "ja" ? "ja" : "nein";
                if (Setze(t.Ziel, w)) offen.Enqueue(("aendert", t.Ziel)); return true;
            case "plus" or "minus" or "mal" or "geteilt":
                if (Zahl(Werte[t.Ziel]) is not { } a || Zahl(Fuelle(t.Text)) is not { } b) return Halt(KeineZahl);
                if (t.Was == "geteilt" && b == 0) return Halt("Durch null teilen geht nicht.");
                var n = t.Was switch { "plus" => (BigInteger)a + b, "minus" => (BigInteger)a - b, "mal" => Runde((BigInteger)a * b, 100), _ => Runde((BigInteger)a * 100, b) };
                if (BigInteger.Abs(n) > Grenze) return Halt("Die Zahl ist zu groß.");
                if (Setze(t.Ziel, ZahlText((long)n))) offen.Enqueue(("aendert", t.Ziel)); return true;
            case "umschalten": Setze(t.Ziel, Werte[t.Ziel] == "ja" ? "nein" : "ja"); offen.Enqueue(("aendert", t.Ziel)); return true;
            case "liste_dazu":
                var l = Listen[t.Ziel]; var f = new string[_p.ListeOf(t.Ziel)!.Felder.Count];
                Spalten(f, t.Text);
                if (f[0] == "") return Halt(Leer); if (l.Count >= AppPlan.MaxZeilen) return Halt("Die Liste ist voll.");
                l.Add(new() { F = f }); return true;
            case "liste_leeren": Listen[t.Ziel].Clear(); Verloren(); return true;
            case "liste_erledigte": Listen[t.Ziel].RemoveAll(x => x.H); Verloren(); return true;
            case "zeile_haken" or "zeile_weg" or "zeile_aendern":
                if (_zeile is null) return Halt("Bitte zuerst eine Zeile wählen.");
                if (t.Was == "zeile_haken") _zeile.H = !_zeile.H; else if (t.Was == "zeile_weg") { _liste!.Remove(_zeile); Verloren(); } else { var c = new string[_zeile.F.Length]; Spalten(c, t.Text); if (c[0] == "") return Halt(Leer); _zeile.F = c; }
                return true;
            case "seite": if (t.Ziel == Seite) return true; _weg.Add(Seite); if (_weg.Count > 20) _weg.RemoveAt(0); Seite = t.Ziel; offen.Enqueue(("seite", Seite)); return true;
            case "zurueck": if (Heim()) offen.Enqueue(("seite", Seite)); return true;
            case "meldung": Wirke("meldung:" + Kurz(Fuelle(t.Text))); return true;
            case "timer_start": Timer = true; return true;
            case "timer_stop": Timer = false; return true;
            case "vibrieren": Wirke("vibrieren"); return true;
            default:
                var u = Fuelle(t.Text); if (!AdresseGut(u)) return Halt("Diese Adresse lässt sich nicht öffnen. Sie muss mit https:// anfangen.");
                Wirke("oeffnen:" + u); return true;
        }
    }

    // ---------------- Merken ----------------

    static string Mask(string s) => s.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
    static string Frei(string s) { var b = new StringBuilder(); for (var i = 0; i < s.Length; i++) { if (s[i] != '\\' || i + 1 == s.Length) { b.Append(s[i]); continue; } var c = s[++i]; b.Append(c switch { 'n' => '\n', 'r' => '\r', 't' => '\t', _ => c }); } return b.ToString(); }
    /// <summary>Alles, was gemerkt werden soll. „stand“ ist die Uhrzeit in Sekunden, damit ein laufender Timer nach dem Wiederöffnen stimmt.</summary>
    public string Sichern(long stand)
    {
        var b = new StringBuilder();
        foreach (var w in _p.Werte.Where(w => w.Merken)) b.Append("w\t" + w.Id + "\t" + Mask(Werte[w.Id]) + "\n");
        foreach (var l in _p.Listen.Where(l => l.Merken)) { b.Append("l\t" + l.Id + "\n"); foreach (var z in Listen[l.Id]) b.Append("z\t" + l.Id + "\t" + (z.H ? "1" : "0") + string.Concat(z.F.Select(f => "\t" + Mask(f))) + "\n"); }
        if (Timer) b.Append("t\t" + stand + "\n");
        return b.ToString();
    }
    /// <summary>Liest Gemerktes ein. Was nicht mehr zum Plan passt, wird ausgelassen. Antwort: Stand des Timers oder -1.</summary>
    public long Laden(string text)
    {
        var stand = -1L;
        foreach (var zeile in text.Split('\n'))
        {
            var t = zeile.Split('\t'); if (t.Length < 2) continue;
            if (t[0] == "w" && t.Length == 3 && _p.WertOf(t[1]) is { Merken: true }) Werte[t[1]] = Kurz(Frei(t[2]));
            else if (t[0] == "l" && _p.ListeOf(t[1]) is { Merken: true }) Listen[t[1]].Clear();
            else if (t[0] == "z" && _p.ListeOf(t[1]) is { Merken: true } l && t.Length == 3 + l.Felder.Count && Listen[t[1]].Count < AppPlan.MaxZeilen) Listen[t[1]].Add(new() { H = t[2] == "1", F = [.. t.Skip(3).Select(f => Kurz(Frei(f)))] });
            else if (t[0] == "t" && Regex.IsMatch(t[1], @"^[0-9]{1,12}\z")) { Timer = true; stand = long.Parse(t[1]); }
        }
        return stand;
    }
}
