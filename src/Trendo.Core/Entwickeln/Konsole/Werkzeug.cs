#nullable enable
using System.Globalization;
using System.Text;

namespace Trendo.Core.Entwickeln.Konsole.Laufzeit;

/// <summary>Beendet das Programm mit einem Exitcode. 1 = Fehler bei der Arbeit, 2 = falsch aufgerufen.</summary>
public sealed class Ende(int code, string text) : Exception(text)
{
    public int Code => code;
}

/// <summary>Eine Angabe: argument, option, schalter oder zaehler. Typen: text, ganz, zahl, wahl, datei, ordner, pfad, geheim.</summary>
public sealed class Teil(string art, string name, string kurz, string typ, string hilfe)
{
    public string Art => art;
    public string Name => name;
    public string Kurz => kurz;
    public string Typ => typ;
    public string Hilfe => hilfe;
    public bool Pflicht;
    public bool Mehrfach;
    public string Vorgabe = "";
    public string Umgebung = "";
    public string[] Werte = [];
    public double? Min;
    public double? Max;
    public string Wo => art == "argument" ? "<" + name + ">" : "--" + name;
}

/// <summary>Ist die Umgebungsvariable WERKZEUG_NUR_ORDNER gesetzt, sieht das Programm nur Dateien in diesem Ordner. Verknüpfungen, "..", volle Pfade und Gerätenamen gehen dann nicht.</summary>
public static class Grenze
{
    public const string Name = "WERKZEUG_NUR_ORDNER";
    static readonly string[] Geraete = ["con", "prn", "aux", "nul", "conin$", "conout$", "clock$"];

    public static bool Leer(string p) => p.Trim(' ').Length == 0 || p.Any(char.IsControl);

    public static string Pfad(string p, string? ordner)
    {
        if (string.IsNullOrEmpty(ordner)) return p;
        var ziel = ordner;
        foreach (var t in p.Split('/', '\\'))
        {
            if (t == ".") continue;
            var n = t.Split('.')[0].TrimEnd(' ').ToLowerInvariant();
            var geraet = Geraete.Contains(n) || (n.Length == 4 && n[..3] is "com" or "lpt" && "0123456789¹²³".Contains(n[3]));
            if (t.Length == 0 || t.Contains(':') || t[^1] is '.' or ' ' || geraet) throw new UnauthorizedAccessException(p);
            ziel = Path.Combine(ziel, t);
            try
            {
                if ((File.GetAttributes(ziel) & FileAttributes.ReparsePoint) != 0) throw new UnauthorizedAccessException(p);
            }
            catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { continue; } // gibt es noch nicht
        }
        return ziel;
    }
}

/// <summary>Textdateien: UTF-8 oder, wenn das nicht passt, Windows-1252. Beim Überschreiben bleiben Kodierung, BOM und Zeilenenden der alten Datei.</summary>
public static class Textform
{
    const string Oben = "€\u0081‚ƒ„…†‡ˆ‰Š‹Œ\u008dŽ\u008f\u0090‘’“”•–—˜™š›œ\u009džŸ";
    static readonly UTF8Encoding Streng = new(false, true);

    /// <summary>Art: utf8, bom, ansi oder utf16 (wird nicht gelesen).</summary>
    public static (string Art, string Text) Lies(byte[] b)
    {
        if (b is [0xff, 0xfe, ..] or [0xfe, 0xff, ..]) return ("utf16", "");
        try { return b is [0xef, 0xbb, 0xbf, ..] ? ("bom", Streng.GetString(b, 3, b.Length - 3)) : ("utf8", Streng.GetString(b)); }
        catch (DecoderFallbackException) { return ("ansi", string.Concat(b.Select(x => x is >= 0x80 and < 0xa0 ? Oben[x - 0x80] : (char)x))); }
    }

    public static byte[] Schreib(byte[] alt, List<string> zeilen, string p)
    {
        var (art, text) = Lies(alt);
        if (art == "utf16") throw Utf16(p);
        var crlf = text.Split("\r\n").Length - 1;
        var neu = string.Concat(zeilen.Select(z => z + (crlf * 2 > text.Count(c => c == '\n') ? "\r\n" : "\n")));
        if (art != "ansi") return [.. art == "bom" ? new byte[] { 0xef, 0xbb, 0xbf } : [], .. Encoding.UTF8.GetBytes(neu)];
        var b = new List<byte>();
        foreach (var r in neu.EnumerateRunes())
        {
            var oben = r.IsBmp ? Oben.IndexOf((char)r.Value) : -1;
            if (oben < 0 && r.Value is >= 0x80 and < 0xa0 or > 0xff) throw new Ende(1, $"Fehler: Die Datei ist in Windows-1252 gespeichert, „{r}“ passt nicht hinein. Speichere sie als UTF-8: {p}");
            b.Add((byte)(oben < 0 ? r.Value : 0x80 + oben));
        }
        return [.. b];
    }
    public static Ende Utf16(string p) => new(1, $"Fehler: Die Datei ist in UTF-16 gespeichert. Speichere sie als UTF-8: {p}");
}

public sealed class Befehl(string name, string hilfe, Action<Lauf>? tun)
{
    public string Name => name;
    public string Hilfe => hilfe;
    public Action<Lauf>? Tun => tun;
    public List<Teil> Teile = [];
    public List<Befehl> Unter = [];
}

/// <summary>Was ein Befehl tut: Werte lesen, Listen bearbeiten, Text ausgeben. Vorlagen setzen {name} ein.</summary>
public sealed class Lauf(Stream aus, Stream fehler)
{
    readonly Dictionary<string, List<string>> werte = new(StringComparer.Ordinal);
    public Func<string, string> Pfad = p => p;
    /// <summary>Wird vor jeder größeren Arbeit mit der Menge in Zeichen gerufen. Wer das Programm einbettet, kann hier abbrechen.</summary>
    public Action<double> Menge = _ => { };
    /// <summary>Selbst geschriebene Zahlen wie 1.125. Der Punkt ist dort sicher ein Komma.</summary>
    public HashSet<string> Eigene = new(StringComparer.Ordinal);

    static double Gross(List<string> l) => l.Sum(z => z.Length + 16.0);
    string Ort(string p) => Grenze.Leer(p) ? throw new ArgumentException("leer") : Pfad(p);

    public void Werte(string name, List<string> liste) => werte[name] = liste;
    List<string> Liste(string name)
    {
        if (!werte.TryGetValue(name, out var l)) werte[name] = l = [];
        return l;
    }

    public string Text(string vorlage)
    {
        Menge(vorlage.Length + 16.0);
        var s = new StringBuilder();
        for (var i = 0; i < vorlage.Length; i++)
        {
            var c = vorlage[i];
            if ((c is '{' or '}') && i + 1 < vorlage.Length && vorlage[i + 1] == c) { s.Append(c); i++; continue; }
            var zu = c == '{' ? vorlage.IndexOf('}', i) : -1;
            if (zu < 0) { s.Append(c); continue; }
            var l = Liste(vorlage[(i + 1)..zu]);
            Menge(Gross(l));
            s.AppendJoin(", ", l);
            i = zu;
        }
        return s.ToString();
    }

    static void Schreib(Stream ziel, string text) => ziel.Write(Encoding.UTF8.GetBytes(text + "\n"));
    public void Drucke(string vorlage) => Schreib(aus, Text(vorlage));
    public void Melde(string vorlage) => Schreib(fehler, Text(vorlage));
    public void Beende(int code, string vorlage)
    {
        var t = Text(vorlage);
        if (code == 0 && t.Length > 0) { Schreib(aus, t); t = ""; }
        throw new Ende(code, t);
    }

    public double Zahl(string name)
    {
        Menge(Gross(Liste(name)));
        return AlsZahl(string.Join(", ", Liste(name)));
    }
    double AlsZahl(string t)
    {
        if (Zahlen.Unklar(t) && !Eigene.Contains(t)) throw new Ende(1, $"Fehler: {Zahlen.Frage(t)}");
        return Zahlen.Lies(t) ?? throw new Ende(1, $"Fehler: „{t}“ ist keine Zahl.");
    }
    public double Anzahl(string name) => Liste(name).Count;
    public double Laenge(string name)
    {
        Menge(Gross(Liste(name)));
        return Liste(name).Sum(z => (double)z.EnumerateRunes().Count());
    }

    public void Setze(string ziel, string vorlage) => werte[ziel] = [Text(vorlage)];
    public void Rechne(string ziel, double wert)
    {
        var t = Zahlen.Form(wert);
        Eigene.Add(t);
        werte[ziel] = [t];
    }

    public void Lies(string ziel, string datei, bool fehltOk)
    {
        var p = Text(datei);
        byte[] b;
        try
        {
            var ort = Ort(p);
            Menge(new FileInfo(ort) is { Exists: true } f ? f.Length * 4.0 : 0);
            b = File.ReadAllBytes(ort);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            if (!fehltOk) throw new Ende(1, $"Fehler: Die Datei gibt es nicht: {p}");
            werte[ziel] = [];
            return;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { throw new Ende(1, $"Fehler: Die Datei lässt sich nicht lesen: {p}"); }
        var (art, t) = Textform.Lies(b);
        if (art == "utf16") throw Textform.Utf16(p);
        if (t.Length == 0) { werte[ziel] = []; return; }
        if (t.EndsWith('\n')) t = t[..^1];
        werte[ziel] = [.. t.Split('\n').Select(z => z.EndsWith('\r') ? z[..^1] : z)];
    }

    /// <summary>Schreibt erst eine Zwischendatei, damit bei einem Fehler die alte Datei heil bleibt.</summary>
    public void Schreibe(string quelle, string datei)
    {
        var p = Text(datei);
        try
        {
            var ziel = Ort(p);
            var neu = Ort(p + ".neu");
            var da = new FileInfo(ziel);
            Menge(Gross(Liste(quelle)) + (da.Exists ? da.Length * 4.0 : 0));
            File.WriteAllBytes(neu, Textform.Schreib(da.Exists ? File.ReadAllBytes(ziel) : [], Liste(quelle), p));
            File.Move(neu, ziel, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { throw new Ende(1, $"Fehler: Die Datei lässt sich nicht schreiben: {p}"); }
    }

    public void Haenge(string ziel, string vorlage)
    {
        var t = Text(vorlage);
        Liste(ziel).Add(t);
    }
    public void Entferne(string ziel, double nr)
    {
        var l = Liste(ziel);
        if (!(nr >= 1 && nr <= l.Count) || nr != Math.Floor(nr)) throw new Ende(1, $"Fehler: Eintrag {Zahlen.Form(nr)} gibt es nicht. Vorhanden: {l.Count}");
        l.RemoveAt((int)nr - 1);
    }
    public void Filtere(string ziel, string vorlage, bool ohne)
    {
        var t = Zahlen.Klein(Text(vorlage));
        Menge(Gross(Liste(ziel)));
        Liste(ziel).RemoveAll(z => Zahlen.Klein(z).Contains(t, StringComparison.Ordinal) == ohne);
    }
    public void Ersetze(string ziel, string von, string nach)
    {
        string a = Text(von), b = Text(nach);
        if (a.Length == 0) return;
        Menge(Gross(Liste(ziel)) * Math.Max(1, (double)b.Length / a.Length));
        werte[ziel] = [.. Liste(ziel).Select(z => z.Replace(a, b, StringComparison.Ordinal))];
    }
    public void Sortiere(string ziel, bool rueckwaerts)
    {
        var neu = Liste(ziel).ToList();
        Menge(Gross(neu) * (2 + Math.Log2(neu.Count + 1)));
        neu.Sort((a, b) => Zahlen.Vergleich(Zahlen.Grund(a), Zahlen.Grund(b)) is var g && g != 0 ? g : Zahlen.Vergleich(Zahlen.Klein(a), Zahlen.Klein(b)) is var v && v != 0 ? v : Zahlen.Vergleich(a, b));
        if (rueckwaerts) neu.Reverse();
        werte[ziel] = neu;
    }
    public void Kuerze(string ziel, double anzahl)
    {
        var l = Liste(ziel);
        var n = (int)Math.Clamp(Math.Floor(anzahl), 0, l.Count);
        l.RemoveRange(n, l.Count - n);
    }
    public void Worte(string ziel, string quelle)
    {
        Menge(Gross(Liste(quelle)) * 4);
        werte[ziel] = [.. Liste(quelle).SelectMany(z => z.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries))];
    }
    public void Jede(string quelle, string vorlage)
    {
        var l = Liste(quelle).ToList();
        for (var i = 0; i < l.Count; i++)
        {
            werte["nr"] = [(i + 1).ToString(CultureInfo.InvariantCulture)];
            werte["zeile"] = [l[i]];
            Drucke(vorlage);
        }
    }

    public bool Ist(string name, string wie, string vorlage)
    {
        Menge(Gross(Liste(name)));
        var l = string.Join(", ", Liste(name));
        if (wie == "leer") return l.Length == 0;
        if (wie == "da") return l.Length > 0;
        var r = Text(vorlage);
        if (wie == "gleich") return l == r;
        if (wie == "ungleich") return l != r;
        if (wie == "enthaelt") return Zahlen.Klein(l).Contains(Zahlen.Klein(r), StringComparison.Ordinal);
        double a, b;
        if (Zahlen.Datum(l) is { } x && Zahlen.Datum(r) is { } y) (a, b) = (x, y);
        else (a, b) = (AlsZahl(l), AlsZahl(r));
        return wie == "groesser" ? a > b : a < b;
    }
}

/// <summary>Zahlen und Text so, dass alle Sprachen dasselbe ausgeben: höchstens sechs Nachkommastellen, kaufmännisch gerundet.</summary>
public static class Zahlen
{
    static string OhneVorzeichen(string t) => t.Length > 0 && t[0] is '+' or '-' ? t[1..] : t;
    static bool Ziffern(string t, int von, int bis) => t.Length >= von && t.Length <= bis && t.All(char.IsAsciiDigit);

    /// <summary>Tausend oder eins? „1.000“ und „12.500“ können beides heißen, „0.125“ und „1.5“ nicht.</summary>
    public static bool Unklar(string t) => OhneVorzeichen(t).Split('.') is [var a, var b] && Ziffern(a, 1, 3) && a[0] != '0' && Ziffern(b, 3, 3);
    public static string Frage(string t) => $"„{t}“ ist nicht eindeutig. Schreib {t.Replace(".", "")} oder {t.Replace('.', ',')}.";

    /// <summary>Liest 1234,5 und 1234.5, dazu 1.234,50 und 1.234.567 mit Tausenderpunkten.</summary>
    public static double? Lies(string t)
    {
        var teile = OhneVorzeichen(t).Split(',');
        var gruppen = teile[0].Split('.');
        if (teile.Length <= 2 && gruppen.Length > (teile.Length == 2 ? 1 : 2) && Ziffern(gruppen[0], 1, 3) && gruppen[0][0] != '0' && gruppen[1..].All(g => Ziffern(g, 3, 3))) t = t.Replace(".", "");
        t = t.Replace(',', '.');
        var k = OhneVorzeichen(t);
        if (!k.Any(char.IsAsciiDigit) || k.Length > 30 || k.Any(c => !char.IsAsciiDigit(c) && c != '.') || k.Count(c => c == '.') > 1 || k.Split('.')[0].Length > 15) return null;
        return double.Parse(t, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
    }

    /// <summary>31.12.2026 oder 2026-12-31 als vergleichbare Zahl.</summary>
    public static int? Datum(string t)
    {
        var s = t.Split('.');
        if (s.Length != 3)
        {
            s = t.Split('-');
            Array.Reverse(s);
            if (s.Length != 3 || s[0].Length != 2 || s[1].Length != 2) return null;
        }
        if (!Ziffern(s[0], 1, 2) || !Ziffern(s[1], 1, 2) || !Ziffern(s[2], 4, 4)) return null;
        var (tag, monat, jahr) = (int.Parse(s[0], CultureInfo.InvariantCulture), int.Parse(s[1], CultureInfo.InvariantCulture), int.Parse(s[2], CultureInfo.InvariantCulture));
        var schalt = jahr % 4 == 0 && (jahr % 100 != 0 || jahr % 400 == 0);
        var tage = monat == 2 ? (schalt ? 29 : 28) : monat is 4 or 6 or 9 or 11 ? 30 : 31;
        return monat is >= 1 and <= 12 && tag >= 1 && tag <= tage ? jahr * 10000 + monat * 100 + tag : null;
    }

    public static string Form(double x)
    {
        var a = Math.Abs(x);
        if (!(a < 1e15)) throw new Ende(1, "Fehler: Die Zahl ist zu groß.");
        string t;
        if (a < 9e9)
        {
            var s = (long)Math.Floor(a * 1e6 + 0.5);
            t = (s / 1000000).ToString(CultureInfo.InvariantCulture);
            if (s % 1000000 != 0) t += "." + (s % 1000000).ToString("000000", CultureInfo.InvariantCulture).TrimEnd('0');
        }
        else t = ((long)Math.Floor(a + 0.5)).ToString(CultureInfo.InvariantCulture);
        return x < 0 && t != "0" ? "-" + t : t;
    }

    public static double Teile(double a, double b) => b != 0 ? a / b : throw new Ende(1, "Fehler: Durch null geteilt.");
    public static double Rest(double a, double b) => b != 0 ? a - b * Math.Floor(a / b) : throw new Ende(1, "Fehler: Durch null geteilt.");
    public static double Wurzel(double a) => a >= 0 ? Math.Sqrt(a) : throw new Ende(1, "Fehler: Wurzel aus einer negativen Zahl.");
    public static double Boden(double a) => Math.Floor(a);
    public static double Rund(double x, double stellen)
    {
        var p = 1.0;
        for (var i = 0; i < stellen && i < 6; i++) p *= 10;
        var y = Math.Abs(x) * p;
        if (y < 1e12) y *= 1.000000000000001; // 1.005 * 100 ist am Rechner etwas weniger als 100.5
        var r = Math.Floor(y + 0.5) / p;
        return x < 0 ? -r : r;
    }

    public static string Klein(string t) => string.Concat(t.Select(c => c is >= 'A' and <= 'Z' || (c is >= 'À' and <= 'Þ' && c != '×') ? (char)(c + 32) : c));
    static readonly string[] Grundform = "ss a a a a a a ae c e e e e i i i i d n o o o o o ÷ o u u u u y th y".Split(' ');
    /// <summary>Zum Sortieren wie im Wörterbuch: ä wie a, ß wie ss, é wie e.</summary>
    public static string Grund(string t) => string.Concat(Klein(t).Select(c => c is >= 'ß' and <= 'ÿ' ? Grundform[c - 'ß'] : c.ToString()));
    public static int Vergleich(string a, string b)
    {
        var x = a.EnumerateRunes().ToArray();
        var y = b.EnumerateRunes().ToArray();
        for (var i = 0; i < x.Length && i < y.Length; i++)
            if (x[i] != y[i]) return x[i].CompareTo(y[i]);
        return x.Length.CompareTo(y.Length);
    }

    /// <summary>Der ähnlichste Name mit höchstens zwei Tippfehlern, sonst leer.</summary>
    public static string Vorschlag(string wort, IEnumerable<string> namen)
    {
        var w = wort.EnumerateRunes().ToArray();
        var (best, abstand) = ("", 3);
        foreach (var name in namen)
        {
            var n = name.EnumerateRunes().ToArray();
            var z = Enumerable.Range(0, n.Length + 1).ToArray();
            for (var i = 1; i <= w.Length; i++)
            {
                var ecke = z[0];
                z[0] = i;
                for (var j = 1; j <= n.Length; j++)
                {
                    var neu = Math.Min(Math.Min(z[j], z[j - 1]) + 1, ecke + (w[i - 1] == n[j - 1] ? 0 : 1));
                    ecke = z[j];
                    z[j] = neu;
                }
            }
            if (z[^1] < abstand && z[^1] < n.Length) (best, abstand) = (name, z[^1]);
        }
        return best;
    }
}

/// <summary>Liest den Aufruf, prüft alle Angaben, zeigt Hilfe und startet den Befehl.</summary>
public sealed class Programm(string version, Befehl wurzel)
{
    public Func<string, string> Pfad = p => Grenze.Pfad(p, Environment.GetEnvironmentVariable(Grenze.Name));
    public Func<string, string?> Umgebung = Environment.GetEnvironmentVariable;
    public Action<double> Menge = _ => { };

    public int Start(string[] args, Stream aus, Stream fehler)
    {
        try { Fuehre(args, aus, fehler); return 0; }
        catch (Ende e)
        {
            if (e.Message.Length > 0) Schreib(fehler, e.Message + "\n");
            return e.Code;
        }
    }

    static string Weg(List<Befehl> kette) => string.Join(" ", kette.Select(b => b.Name));
    static Ende Falsch(List<Befehl> kette, string text) => new(2, $"Fehler: {text}\nHilfe: {Weg(kette)} --help");
    static string Meinst(string wort, IEnumerable<string> namen, string vor) => Zahlen.Vorschlag(wort, namen) is { Length: > 0 } v ? $" Meintest du „{vor}{v}“?" : "";
    static bool IstOption(string a) => a.Length > 1 && a[0] == '-' && Zahlen.Lies(a) is null;
    static void Schreib(Stream ziel, string text) => ziel.Write(Encoding.UTF8.GetBytes(text));

    void Fuehre(string[] args, Stream aus, Stream fehler)
    {
        var kette = new List<Befehl> { wurzel };
        var gegeben = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var lose = new List<string>();
        var nurText = false;
        var i = 0;

        IEnumerable<Teil> Optionen() => kette.SelectMany(b => b.Teile).Where(t => t.Art != "argument");
        void Merke(Teil t, string? wert)
        {
            if (!gegeben.TryGetValue(t.Name, out var l)) gegeben[t.Name] = l = [];
            if (t.Art is "schalter" or "zaehler")
            {
                if (wert is not null) throw Falsch(kette, $"{t.Wo} nimmt keinen Wert an.");
                l.Add("ja");
                return;
            }
            if (t.Typ == "geheim") throw Falsch(kette, $"{t.Wo} steht nie im Aufruf. Setz dafür die Umgebungsvariable {t.Umgebung}.");
            if (wert is null)
            {
                if (i + 1 >= args.Length || IstOption(args[i + 1])) throw Falsch(kette, $"{t.Wo} braucht einen Wert.");
                wert = args[++i];
            }
            if (!t.Mehrfach) l.Clear();
            l.Add(wert);
        }

        for (; i < args.Length; i++)
        {
            var a = args[i];
            if (!nurText && a == "--") nurText = true;
            else if (!nurText && a.StartsWith("--", StringComparison.Ordinal))
            {
                var g = a.IndexOf('=');
                var name = g < 0 ? a[2..] : a[2..g];
                var t = Optionen().FirstOrDefault(x => x.Name == name);
                if (t is null && name == "help") { Schreib(aus, Hilfe(kette)); return; }
                if (t is null && name == "version") { Schreib(aus, $"{wurzel.Name} {version}\n"); return; }
                if (t is null) throw Falsch(kette, $"Unbekannte Option „--{name}“.{Meinst(name, Optionen().Select(x => x.Name), "--")}");
                Merke(t, g < 0 ? null : a[(g + 1)..]);
            }
            else if (!nurText && IstOption(a))
            {
                for (var k = 1; k < a.Length; k++)
                {
                    var c = a[k].ToString();
                    var t = Optionen().FirstOrDefault(x => x.Kurz == c);
                    if (t is null && c == "h") { Schreib(aus, Hilfe(kette)); return; }
                    if (t is null && c == "V") { Schreib(aus, $"{wurzel.Name} {version}\n"); return; }
                    if (t is null) throw Falsch(kette, $"Unbekannte Option in „{a}“.");
                    if (t.Art is "schalter" or "zaehler") { Merke(t, null); continue; }
                    var rest = a[(k + 1)..];
                    Merke(t, rest.Length == 0 ? null : rest[0] == '=' ? rest[1..] : rest);
                    break;
                }
            }
            else if (kette[^1].Unter.Count > 0)
            {
                var u = kette[^1].Unter.FirstOrDefault(b => b.Name == a);
                if (u is not null) kette.Add(u);
                else if (a is "hilfe" or "help")
                {
                    foreach (var n in args[(i + 1)..])
                        if (kette[^1].Unter.FirstOrDefault(b => b.Name == n) is { } v) kette.Add(v);
                    Schreib(aus, Hilfe(kette));
                    return;
                }
                else throw Falsch(kette, $"Unbekannter Befehl „{a}“.{Meinst(a, kette[^1].Unter.Select(b => b.Name), "")}");
            }
            else lose.Add(a);
        }
        if (kette[^1].Unter.Count > 0) throw new Ende(2, Hilfe(kette).TrimEnd('\n'));

        var stellen = kette[^1].Teile.Where(t => t.Art == "argument").ToList();
        for (var n = 0; n < lose.Count; n++)
        {
            if (n >= stellen.Count && !(stellen.Count > 0 && stellen[^1].Mehrfach)) throw Falsch(kette, $"Zu viel angegeben: „{lose[n]}“.");
            var t = stellen[Math.Min(n, stellen.Count - 1)];
            if (!gegeben.TryGetValue(t.Name, out var l)) gegeben[t.Name] = l = [];
            l.Add(lose[n]);
        }

        var lauf = new Lauf(aus, fehler) { Pfad = Pfad, Menge = Menge };
        foreach (var t in kette.SelectMany(b => b.Teile))
        {
            var da = gegeben.GetValueOrDefault(t.Name) ?? [];
            if (t.Art == "zaehler") { lauf.Werte(t.Name, [da.Count.ToString(CultureInfo.InvariantCulture)]); continue; }
            if (t.Art == "schalter") { lauf.Werte(t.Name, da.Count > 0 ? ["ja"] : []); continue; }
            if (da.Count == 0 && t.Umgebung.Length > 0 && Umgebung(t.Umgebung) is { Length: > 0 } u) da = [u];
            if (da.Count == 0 && t.Vorgabe.Length > 0) da = [t.Vorgabe];
            if (da.Count == 0 && t.Pflicht) throw Falsch(kette, t.Typ == "geheim" ? $"Die Umgebungsvariable {t.Umgebung} fehlt." : $"Es fehlt: {t.Wo}");
            var gut = da.Select(w => Pruefe(kette, t, w)).ToList();
            if (t.Typ is "ganz" or "zahl") lauf.Eigene.UnionWith(gut);
            lauf.Werte(t.Name, gut);
        }
        kette[^1].Tun?.Invoke(lauf);
    }

    string Pruefe(List<Befehl> kette, Teil t, string wert)
    {
        if (t.Typ is "ganz" or "zahl")
        {
            if (Zahlen.Unklar(wert)) throw Falsch(kette, $"{t.Wo}: {Zahlen.Frage(wert)}");
            var z = Zahlen.Lies(wert);
            if (z is null || (t.Typ == "ganz" && z != Math.Floor(z.Value))) throw Falsch(kette, $"{t.Wo}: „{wert}“ ist keine {(t.Typ == "ganz" ? "ganze " : "")}Zahl.");
            if (z < t.Min || z > t.Max) throw Falsch(kette, $"{t.Wo}: erlaubt ist {Bereich(t)}.");
            return Zahlen.Form(z.Value);
        }
        if (t.Typ == "wahl" && !t.Werte.Contains(wert)) throw Falsch(kette, $"{t.Wo}: „{wert}“ geht nicht. Erlaubt: {string.Join(", ", t.Werte)}");
        if (t.Typ is "datei" or "ordner")
        {
            bool da;
            try { da = !Grenze.Leer(wert) && (t.Typ == "datei" ? File.Exists(Pfad(wert)) : Directory.Exists(Pfad(wert))); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { da = false; }
            if (!da) throw Falsch(kette, $"{t.Wo}: {(t.Typ == "datei" ? "Die Datei" : "Den Ordner")} gibt es nicht: {wert}");
        }
        return wert;
    }

    static string Bereich(Teil t) =>
        t.Min is { } a && t.Max is { } b ? $"{Zahlen.Form(a)} bis {Zahlen.Form(b)}" : t.Min is { } c ? $"mindestens {Zahlen.Form(c)}" : t.Max is { } d ? $"höchstens {Zahlen.Form(d)}" : "";

    /// <summary>Hilfe zu einem Befehl, ohne etwas auszuführen.</summary>
    public string Hilfetext(params string[] weg)
    {
        var kette = new List<Befehl> { wurzel };
        foreach (var n in weg)
            if (kette[^1].Unter.FirstOrDefault(b => b.Name == n) is { } u) kette.Add(u);
        return Hilfe(kette);
    }

    static string Hilfe(List<Befehl> kette)
    {
        var b = kette[^1];
        var s = new StringBuilder();
        if (b.Hilfe.Length > 0) s.Append(b.Hilfe).Append("\n\n");
        s.Append("Aufruf: ").Append(Weg(kette));
        if (b.Unter.Count > 0) s.Append(" <befehl>");
        s.Append(" [Optionen]");
        var stellen = b.Teile.Where(t => t.Art == "argument").ToList();
        foreach (var t in stellen)
        {
            var n = $"<{t.Name}>{(t.Mehrfach ? " ..." : "")}";
            s.Append(' ').Append(t.Pflicht ? n : $"[{n}]");
        }
        s.Append('\n');
        Tabelle(s, "Befehle", [.. b.Unter.Select(u => (u.Name, u.Hilfe))]);
        Tabelle(s, "Angaben", [.. stellen.Select(t => (t.Name, Erklaerung(t)))]);
        var opt = kette.SelectMany(x => x.Teile).Where(t => t.Art != "argument").ToList();
        var zeilen = opt.Select(t => ($"{(t.Kurz.Length > 0 ? $"-{t.Kurz}, " : "    ")}--{t.Name}{(t.Art == "option" && t.Typ != "geheim" ? $" <{t.Typ}>" : "")}", Erklaerung(t))).ToList();
        if (opt.All(t => t.Name != "help")) zeilen.Add(($"{(opt.Any(t => t.Kurz == "h") ? "    " : "-h, ")}--help", "Zeigt diese Hilfe"));
        if (opt.All(t => t.Name != "version")) zeilen.Add(($"{(opt.Any(t => t.Kurz == "V") ? "    " : "-V, ")}--version", "Zeigt die Version"));
        Tabelle(s, "Optionen", zeilen);
        return s.ToString();
    }

    static string Erklaerung(Teil t)
    {
        var z = new List<string>();
        if (t.Typ == "wahl") z.Add(string.Join(", ", t.Werte));
        if (Bereich(t) is { Length: > 0 } b) z.Add(b);
        if (t.Vorgabe.Length > 0) z.Add("Vorgabe: " + t.Vorgabe);
        if (t.Umgebung.Length > 0) z.Add("Umgebungsvariable: " + t.Umgebung);
        if (t.Pflicht && t.Art == "option") z.Add("Pflicht");
        if (t.Mehrfach && t.Art == "option") z.Add("mehrfach möglich");
        return z.Count == 0 ? t.Hilfe : $"{t.Hilfe} ({string.Join("; ", z)})".TrimStart(' ');
    }

    static void Tabelle(StringBuilder s, string titel, List<(string Links, string Rechts)> zeilen)
    {
        if (zeilen.Count == 0) return;
        var w = zeilen.Max(z => z.Links.Length);
        s.Append('\n').Append(titel).Append(":\n");
        foreach (var (l, r) in zeilen) s.Append($"  {l.PadRight(w)}  {r}".TrimEnd(' ')).Append('\n');
    }
}
