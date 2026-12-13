using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

namespace Trendo.Core;

/// <summary>X-09: Was belegt gerade Arbeitsspeicher? Nur Lesen – Trendo beendet keine fremden Programme.</summary>
public sealed record ProcInfo(string Name, int Count, long Bytes, string? Studio);

public static class ResourceMonitor
{
    public static readonly Dictionary<string, string> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ollama"] = "KI", ["ollama app"] = "KI", ["blender"] = "3D Studio", ["UnrealEditor"] = "Game Studio", ["soffice"] = "Office", ["soffice.bin"] = "Office",
        ["mpv"] = "Medien", ["kdenlive"] = "Medien", ["TrendoOS"] = "Trendo OS", ["Code"] = "Entwickler", ["SumatraPDF"] = "PDF",
    };

    public static IReadOnlyList<ProcInfo> Group(IEnumerable<(string Name, long Bytes)> procs, int top = 12) =>
        procs.GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g => new ProcInfo(g.Key, g.Count(), g.Sum(x => x.Bytes), Known.GetValueOrDefault(g.Key)))
            .OrderByDescending(p => p.Bytes).Take(top).ToList();

    public static IReadOnlyList<ProcInfo> Snapshot(int top = 12)
    {
        var list = new List<(string, long)>();
        foreach (var p in Process.GetProcesses()) { try { list.Add((p.ProcessName, p.WorkingSet64)); } catch { } finally { p.Dispose(); } }
        return Group(list, top);
    }

    public static string Size(long b) => b >= 1L << 30 ? $"{b / (double)(1L << 30):0.0} GB" : $"{b / (double)(1L << 20):0} MB";
}

/// <summary>SYS-02: Notizen (notizen.json im Benutzerdatenordner).</summary>
public sealed record Note(string Id, string Text, DateTime Changed);

public sealed class NoteStore(string dataRoot)
{
    private string File_ => Path.Combine(dataRoot, "notizen.json");
    public List<Note> All() { try { return File.Exists(File_) ? JsonSerializer.Deserialize<List<Note>>(File.ReadAllText(File_)) ?? [] : []; } catch (JsonException) { return []; } }
    private void Save(List<Note> l) { var t = File_ + ".tmp"; File.WriteAllText(t, JsonSerializer.Serialize(l)); SafeFile.Move(t, File_); }
    public Note Add(string text) { var l = All(); var n = new Note(Guid.NewGuid().ToString("N")[..8], text.Trim(), DateTime.Now); l.Insert(0, n); Save(l); return n; }
    public void Update(string id, string text) { var l = All(); var i = l.FindIndex(n => n.Id == id); if (i >= 0) { l[i] = l[i] with { Text = text.Trim(), Changed = DateTime.Now }; Save(l); } }
    public void Delete(string id) { var l = All(); l.RemoveAll(n => n.Id == id); Save(l); }
}

/// <summary>SYS-02 / N11: Rechner – + − × ÷ ^ %, Klammern, Komma oder Punkt; wissenschaftlich mit Funktionen (sin, cos, tan, asin, acos, atan, sqrt/√, ln, log, abs, exp), n!, π, e
/// und einer Variablen x für die Grafikansicht. Winkel in Grad oder Bogenmaß. Kein eval, eigener Parser.</summary>
public static class Calc
{
    public static readonly string[] Functions = ["sin", "cos", "tan", "asin", "acos", "atan", "sqrt", "ln", "log", "abs", "exp", "round", "floor", "ceil", "sign"]; // T-0799: floor/ceil/sign (Sprungfunktionen)

    public static double Eval(string expr) => Eval(expr, true, null);

    public static double Eval(string expr, bool degrees, double? x)
    {
        var s = expr.Replace(" ", "").Replace("×", "*").Replace("÷", "/").Replace("−", "-").Replace("√", "sqrt").Replace("π", "pi").Replace(',', '.').ToLowerInvariant();
        if (s.Length > 5000) throw new FormatException("Die Rechnung ist zu lang (höchstens 5000 Zeichen)");
        var tiefe = 0; var i = 0; var v = Sum(); if (i != s.Length) throw new FormatException($"Unerwartetes Zeichen „{s[i]}“");
        return v;
        double Sum() { var a = Prod(); while (i < s.Length && s[i] is '+' or '-') { var o = s[i++]; var b = Prod(); a = o == '+' ? a + b : a - b; } return a; }
        double Prod()
        {
            var a = Pow();
            while (i < s.Length && (s[i] is '*' or '/' || char.IsLetter(s[i]) || s[i] == '('))
            {
                var o = s[i] is '*' or '/' ? s[i++] : '*'; // 2x, 2pi, 3(4+1): Malzeichen darf fehlen
                var b = Pow(); if (o == '/' && b == 0) throw new DivideByZeroException("Teilen durch 0 geht nicht");
                a = o == '*' ? a * b : a / b;
            }
            return a;
        }
        double Pow() { var a = Unary(); if (i < s.Length && s[i] == '^') { i++; if (++tiefe > 300) throw new FormatException("Zu viele verschachtelte Hochzahlen"); a = Math.Pow(a, Pow()); tiefe--; } return a; }
        // T-0829c: jede Verschachtelung (Klammern, Vorzeichen, Hochzahlen, Funktionen) läuft über Unary und wird gezählt
        double Unary() { if (++tiefe > 300) throw new FormatException("Zu viele verschachtelte Klammern oder Vorzeichen"); var r = UnaryInnen(); tiefe--; return r; }
        double UnaryInnen() { if (i < s.Length && s[i] == '-') { i++; return -Pow(); } if (i < s.Length && s[i] == '+') { i++; return Pow(); } return Post(Atom()); }
        double Post(double a)
        {
            while (i < s.Length && s[i] is '%' or '!')
                if (s[i++] == '%') a /= 100;
                else { if (a < 0 || a != Math.Floor(a) || a > 170) throw new FormatException("Fakultät nur für ganze Zahlen von 0 bis 170"); var f = 1.0; for (var k = 2; k <= a; k++) f *= k; a = f; }
            return a;
        }
        double Atom()
        {
            if (i < s.Length && s[i] == '(') { i++; var a = Sum(); if (i >= s.Length || s[i] != ')') throw new FormatException("Klammer nicht geschlossen"); i++; return a; }
            if (i < s.Length && char.IsLetter(s[i]))
            {
                var st = i; while (i < s.Length && char.IsLetter(s[i])) i++;
                var name = s[st..i];
                switch (name)
                {
                    case "pi": return Math.PI;
                    case "e": return Math.E;
                    case "x": return x ?? throw new FormatException("x ist nur in der Grafikansicht erlaubt");
                }
                if (!Functions.Contains(name)) throw new FormatException($"Unbekannte Funktion „{name}“");
                var arg = Unary();
                double Rad(double d) => degrees ? d % 360 * Math.PI / 180 : d; // T-0829c6: ganze Umdrehungen zuerst weg (genau), sonst wird tan(90 + 180·10⁶) zur Zahl
                double Deg(double r) => degrees ? r * 180 / Math.PI : r;
                return name switch
                {
                    "sin" => Clean(Math.Sin(Rad(arg))), "cos" => Clean(Math.Cos(Rad(arg))), "tan" => Tan(Rad(arg)),
                    "asin" => Deg(Math.Asin(arg)), "acos" => Deg(Math.Acos(arg)), "atan" => Deg(Math.Atan(arg)),
                    "sqrt" => arg < 0 ? throw new FormatException("Keine Wurzel aus negativen Zahlen") : Math.Sqrt(arg),
                    "ln" => arg <= 0 ? throw new FormatException("Logarithmus nur für Zahlen größer 0") : Math.Log(arg),
                    "log" => arg <= 0 ? throw new FormatException("Logarithmus nur für Zahlen größer 0") : Math.Log10(arg),
                    "abs" => Math.Abs(arg), "exp" => Math.Exp(arg), "floor" => Math.Floor(arg), "ceil" => Math.Ceiling(arg), "sign" => Math.Sign(arg), _ => Math.Round(arg, MidpointRounding.AwayFromZero),
                };
            }
            var st2 = i; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
            if (st2 == i) throw new FormatException("Zahl erwartet");
            if (i < s.Length && s[i] == 'e' && i + 1 < s.Length && (char.IsDigit(s[i + 1]) || s[i + 1] is '-' or '+')) { i += 2; while (i < s.Length && char.IsDigit(s[i])) i++; }
            return double.Parse(s[st2..i], NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        static double Clean(double v) => Math.Abs(v) < 1e-12 ? 0 : v;
        static double Tan(double r) { var c = Math.Cos(r); if (Math.Abs(c) < 1e-12) throw new FormatException("Tangens ist hier nicht definiert"); return Clean(Math.Sin(r) / c); }
    }

    /// <summary>Grafikansicht: Funktion f(x) im Bereich abtasten. Nicht definierte Stellen werden NaN (Lücke in der Kurve).</summary>
    public static List<(double X, double Y)> Plot(string expr, double from, double to, int n = 400, bool degrees = false)
    {
        if (!(to > from)) throw new ArgumentException("Der Bereich muss von klein nach groß gehen.");
        Eval(expr, degrees, from + (to - from) / 3); // Fehler im Ausdruck sofort melden
        return Plot(xv => { try { var y = Eval(expr, degrees, xv); return double.IsFinite(y) ? y : double.NaN; } catch (Exception e) when (e is FormatException or DivideByZeroException) { return double.NaN; } }, from, to, n);
    }

    /// <summary>T-0829c: dieselbe Abtastung für eine schon übersetzte Funktion (Mathe-Helfer); nicht definierte Stellen liefert <paramref name="F"/> als NaN.</summary>
    public static List<(double X, double Y)> Plot(Func<double, double> F, double from, double to, int n = 400)
    {
        if (!(to > from)) throw new ArgumentException("Der Bereich muss von klein nach groß gehen.");
        var res = new List<(double, double)>(n + 2);
        double xAlt = double.NaN, yAlt = double.NaN;
        for (var k = 0; k <= n; k++)
        {
            var xv = from + (to - from) * k / n;
            var y = F(xv);
            // T-0798: Polstelle zwischen zwei Abtaststellen (z. B. 1/(x − 1) ohne Treffer genau bei 1) nicht als senkrechte Linie verbinden
            if (double.IsFinite(y) && double.IsFinite(yAlt) && PolDazwischen(F, xAlt, yAlt, xv, y) is { } pol) res.Add((pol, double.NaN));
            res.Add((xv, y));
            (xAlt, yAlt) = (xv, y);
        }
        return res;
    }

    /// <summary>T-0798: liegt zwischen a und b eine Polstelle oder Lücke? Bei Vorzeichenwechsel halbieren: an einer Nullstelle werden beide
    /// Ränder winzig, an einer Polstelle riesig. Ohne Vorzeichenwechsel nur, wenn die Mitte deutlich ausreißt – dann dem Anstieg folgen.
    /// Eine glatte Kurve (auch ein spitzer Hoch- oder Tiefpunkt) bleibt beschränkt und wird weiter verbunden.
    /// T-0799: zusätzlich logarithmische Pole (ln|x| wächst je Halbierung um gleich viel, eine glatte Kurve kommt zur Ruhe) und echte Sprünge
    /// (floor, sign, round: der Unterschied zwischen den Rändern bleibt beim Halbieren gleich groß, bei einer stetigen Kurve schrumpft er).</summary>
    static double? PolDazwischen(Func<double, double> f, double a, double fa, double b, double fb)
    {
        var skala = Math.Max(1e-9, Math.Max(Math.Abs(fa), Math.Abs(fb)));
        if (fa != 0 && fb != 0 && Math.Sign(fa) != Math.Sign(fb))
        {
            double a1 = a, fa1 = fa, b1 = b, fb1 = fb;
            for (var i = 0; i < 64 && b1 - a1 > 1e-15 * Math.Max(1, Math.Abs(a1)); i++)
            {
                var m = (a1 + b1) / 2; var fm = f(m);
                if (double.IsNaN(fm)) return m;
                if (fm == 0) return Sprung(f, a, fa, b, fb); // T-0801: genau 0 getroffen – bei sign(x)·10⁻⁹ ist das die Sprungstelle, eine stetige Nullstelle verwirft Sprung
                if (Math.Sign(fm) == Math.Sign(fa1)) { a1 = m; fa1 = fm; } else { b1 = m; fb1 = fm; }
            }
            if (Math.Min(Math.Abs(fa1), Math.Abs(fb1)) > 1e6 * skala) return (a1 + b1) / 2;
            return Sprung(f, a, fa, b, fb); // z. B. sign(x): ±1 bleibt beim Halbieren stehen
        }
        var mi = (a + b) / 2; var fmi = f(mi);
        if (double.IsNaN(fmi)) return mi;
        // T-0798 K1: Glatt zwischen den Stützstellen (Mitte nahe der Geraden) → keine Suche. Sonst das Betragsmaximum suchen (Fünf-Punkte-Schritt,
        // auch zu einem Rand hin – 1/(x − 1)² mit dem Pol dicht neben einer Stützstelle). Pol nur, wenn |f| dabei über das 10⁶-Fache des größten
        // Startwerts wächst. Vorher war der Maßstab nur der Randwert: lagen beide Stützstellen auf Nullstellen (sin grob abgetastet, ≈ 10⁻¹⁶),
        // galt jeder Bogen als Pol.
        var basis = Math.Max(skala, Math.Abs(fmi));
        // T-0799 K1: Maßstab für „glatt“ ist der Unterschied der Ränder, nicht der Wert selbst – sonst rutschte ln|x| bei feiner Abtastung
        // (Werte um −9, Abweichung der Mitte um 0,5) als glatt durch. Bei einer glatten Kurve weicht die Mitte nur um h²·f''/8 ab, also viel
        // weniger als der Unterschied h·f'; bei einem Pol bleibt die Abweichung gleich groß, egal wie dicht abgetastet wird.
        // Zweite Prüfung, unabhängig von der Abtastdichte: an Viertelpunkten die zweite Differenz vergleichen. Glatt heißt
        // fa − 2·fm + fb ≈ 4·(fq1 − 2·fm + fq3); liegt ein Pol dazwischen (auch dicht an einem Rand), passt das nicht.
        double q1 = (a + mi) / 2, q3 = (mi + b) / 2, fq1 = f(q1), fq3 = f(q3);
        if (double.IsNaN(fq1)) return q1;
        if (double.IsNaN(fq3)) return q3;
        double grob = fa - 2 * fmi + fb, fein = 4 * (fq1 - 2 * fmi + fq3);
        var stimmig = Math.Abs(grob - fein) <= 0.5 * Math.Max(Math.Abs(grob), Math.Abs(fein)) + 1e-9 * basis;
        if (stimmig && Math.Abs(fmi - (fa + fb) / 2) <= 0.1 * Math.Max(Math.Abs(fb - fa), 1e-12 * basis)) return Math.Abs(fb - fa) > SprungMin * Math.Max(1, skala) ? Sprung(f, a, fa, b, fb) : null;
        double x0 = a, y0 = Math.Abs(fa), x4 = b, y4 = Math.Abs(fb), x2 = mi, y2 = Math.Abs(fmi);
        var verlauf = new List<double>();
        for (var i = 0; i < 80 && x4 - x0 > 1e-15 * Math.Max(1, Math.Abs(x0)); i++)
        {
            double x1 = (x0 + x2) / 2, x3 = (x2 + x4) / 2, y1v = f(x1), y3v = f(x3);
            if (double.IsNaN(y1v)) return x1;
            if (double.IsNaN(y3v)) return x3;
            double y1 = Math.Abs(y1v), y3 = Math.Abs(y3v);
            var max = Math.Max(Math.Max(Math.Max(y0, y1), Math.Max(y2, y3)), y4);
            // T-0799 K1: kein früher Abbruch bei „10⁶-mal größer“ mehr – 1/(x² + 10⁻⁹) ist hoch, aber endlich; entscheidend ist, ob |f| bis zum Schluss weiter wächst
            if (double.IsInfinity(max)) return max == y0 ? x0 : max == y1 ? x1 : max == y2 ? x2 : max == y3 ? x3 : x4;
            verlauf.Add(max);
            if (max == y0 || max == y1) { (x4, y4) = (x2, y2); (x2, y2) = (x1, y1); }
            else if (max == y2) { (x0, y0) = (x1, y1); (x4, y4) = (x3, y3); }
            else { (x0, y0) = (x2, y2); (x2, y2) = (x3, y3); }
        }
        // T-0799: noch am Ende (Abstand ≈ 10⁻¹⁵) wächst |f| je Halbierung spürbar → Pol (1/x² ×4 je Schritt, ln|x| +0,69 je Schritt);
        // ein endlicher Gipfel (1/(x² + 10⁻⁹), x·sin(1/x)) kommt zur Ruhe
        if (verlauf.Count > 10 && verlauf[^1] - verlauf[^11] > 0.05 * Math.Max(1, verlauf[^1])) return x2; // über die letzten 10 Halbierungen
        return Math.Abs(fb - fa) > SprungMin * Math.Max(1, skala) ? Sprung(f, a, fa, b, fb) : null;
    }

    /// <summary>T-0801: kleinster Sprung, der getrennt wird – 10⁻¹² des Werts (mindestens 10⁻¹² absolut). Vorher 10⁻⁶: floor(x)/10⁷ und sign(x)·10⁻⁹
    /// blieben verbunden. Darunter liegt Rechenrauschen (z. B. sin²x + cos²x − 1 ≈ 10⁻¹⁶); solche Sprünge bleiben bewusst verbunden.</summary>
    public const double SprungMin = 1e-12;

    /// <summary>T-0801: Gegenprobe an der gefundenen Stelle m. Bei einem echten Sprung bleibt die Lücke f(m + δ) − f(m − δ) gleich groß, wenn δ
    /// hundertfach kleiner wird, und ist viel größer als die Änderung auf jeder Seite. Bei einer steilen, stetigen Kurve schrumpft sie mit δ,
    /// bei Rechenrauschen ist sie nicht größer als das Rauschen je Seite.</summary>
    static bool SeitenStabil(Func<double, double> f, double m, double breite)
    {
        var d2 = Math.Max(1e-11 * breite, 1e-13 * Math.Max(1, Math.Abs(m))); var d1 = Math.Min(100 * d2, breite / 4);
        if (d1 <= d2) return true;
        double l1 = f(m - d1), l2 = f(m - d2), r1 = f(m + d1), r2 = f(m + d2);
        if (double.IsNaN(l1) || double.IsNaN(l2) || double.IsNaN(r1) || double.IsNaN(r2)) return true; // Lücke daneben: ohnehin getrennt
        double g1 = Math.Abs(r1 - l1), g2 = Math.Abs(r2 - l2), seiten = Math.Abs(l1 - l2) + Math.Abs(r1 - r2);
        return g2 >= 0.5 * g1 && g2 > 4 * seiten;
    }

    /// <summary>T-0799: echter Sprung zwischen a und b? Halbieren zur Hälfte mit dem größeren Unterschied. Bei einer stetigen (auch steilen) Kurve
    /// schrumpft der Unterschied mit dem Abstand, bei einem Sprung bleibt er gleich groß. Gibt die Sprungstelle zurück, sonst null.</summary>
    static double? Sprung(Func<double, double> f, double a, double fa, double b, double fb)
    {
        // T-0799 K1: Maß ist die Schwankung je Hälfte (über ihren Mittelpunkt), nicht nur der Randunterschied – sonst wählte die Suche bei
        // ln|x| mit fast gleich weiten Rändern um 0 die falsche Hälfte (|f(a)| ≈ |f(m)|) und hielt den Pol für stetig.
        var d0 = Math.Abs(fb - fa); var mass = Math.Max(1, Math.Max(Math.Abs(fa), Math.Abs(fb))); var breite = b - a;
        var m = (a + b) / 2; var fm = f(m);
        if (double.IsNaN(fm)) return m;
        var schwankung = Math.Abs(fm - fa) + Math.Abs(fb - fm);
        for (var i = 0; i < 70 && b - a > 1e-15 * Math.Max(1, Math.Abs(a)); i++)
        {
            double q1 = (a + m) / 2, q3 = (m + b) / 2, f1 = f(q1), f3 = f(q3);
            if (double.IsNaN(f1)) return q1;
            if (double.IsNaN(f3)) return q3;
            double v1 = Math.Abs(f1 - fa) + Math.Abs(fm - f1), v3 = Math.Abs(f3 - fm) + Math.Abs(fb - f3);
            if (v1 >= v3) { (b, fb) = (m, fm); (m, fm) = (q1, f1); schwankung = v1; }
            else { (a, fa) = (m, fm); (m, fm) = (q3, f3); schwankung = v3; }
            if (schwankung <= Math.Max(SprungMin * mass, 1e-4 * d0)) return null; // schrumpft: stetig (ein Sprung ab 10⁻³ von d0 bleibt darüber stehen)
        }
        return schwankung > Math.Max(SprungMin * mass, 1e-3 * d0) && SeitenStabil(f, m, breite) ? m : null;
    }

    public static string Format(double v) => Math.Abs(v) is >= 1e15 or (> 0 and < 1e-9) ? v.ToString("0.##########E+0", CultureInfo.GetCultureInfo("de-DE")) : Math.Round(v, 10).ToString("#,##0.##########", CultureInfo.GetCultureInfo("de-DE"));
}

/// <summary>N11 Programmierer-Rechner: 64-Bit-Ganzzahlen in HEX/DEC/OCT/BIN, Bit-Operationen.</summary>
public static class ProgCalc
{
    public static long Parse(string text, int radix)
    {
        var t = text.Replace(" ", "").Replace("_", "").Replace(".", "");
        if (t.Length == 0) return 0;
        var neg = t.StartsWith('-'); if (neg) t = t[1..];
        if (radix == 16 && t.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) t = t[2..];
        if (radix == 2 && t.StartsWith("0b", StringComparison.OrdinalIgnoreCase)) t = t[2..];
        try { var v = radix == 10 ? long.Parse(t, CultureInfo.InvariantCulture) : (long)Convert.ToUInt64(t, radix); return neg ? -v : v; }
        catch (Exception e) when (e is FormatException or ArgumentException or OverflowException) { throw new FormatException($"„{text}“ ist keine gültige Zahl im {Name(radix)}-System."); }
    }

    public static string Name(int radix) => radix switch { 16 => "Hexadezimal", 8 => "Oktal", 2 => "Binär", _ => "Dezimal" };

    public static string Show(long v, int radix) => radix switch
    {
        10 => v.ToString(CultureInfo.InvariantCulture),
        16 => v.ToString("X"),
        8 => Convert.ToString(v, 8),
        _ => Group(Convert.ToString(v, 2)),
    };
    static string Group(string bin) { bin = bin.PadLeft((bin.Length + 3) / 4 * 4, '0'); return string.Join(' ', Enumerable.Range(0, bin.Length / 4).Select(k => bin.Substring(k * 4, 4))); }

    public static long Apply(string op, long a, long b) => op switch
    {
        "AND" => a & b, "OR" => a | b, "XOR" => a ^ b, "NAND" => ~(a & b), "NOR" => ~(a | b),
        "<<" => a << (int)b, ">>" => a >> (int)b, "+" => a + b, "-" => a - b, "*" => a * b,
        "/" => b == 0 ? throw new DivideByZeroException("Teilen durch 0 geht nicht") : a / b,
        "MOD" => b == 0 ? throw new DivideByZeroException("Teilen durch 0 geht nicht") : a % b,
        _ => throw new ArgumentException("Unbekannte Rechenart " + op),
    };
}

/// <summary>N11 Datumsrechner: Abstand zweier Tage und Tage addieren.</summary>
public static class DateCalc
{
    public static (int Years, int Months, int Days, int TotalDays, int Workdays) Between(DateTime a, DateTime b)
    {
        if (b < a) (a, b) = (b, a);
        a = a.Date; b = b.Date;
        var m = (b.Year - a.Year) * 12 + b.Month - a.Month; if (a.AddMonths(m) > b) m--; // wie Kalender: 31.01. + 1 Monat = 28.02.
        var d = (b - a.AddMonths(m)).Days; var y = m / 12; m %= 12;
        var work = 0; for (var t = a; t < b; t = t.AddDays(1)) if (t.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday) work++;
        return (y, m, d, (b - a).Days, work);
    }
    public static DateTime Add(DateTime d, int years, int months, int days) => d.AddYears(years).AddMonths(months).AddDays(days);
}

/// <summary>SYS-02 Medien / SYS-10 Office / SYS-03 Downloads: Dateien eines Ordners nach Art, neueste zuerst.</summary>
public static class FileShelf
{
    public static readonly string[] Media = [".mp3", ".m4a", ".flac", ".wav", ".ogg", ".mp4", ".mkv", ".mov", ".avi", ".webm"];
    public static readonly string[] Office = [".docx", ".doc", ".odt", ".xlsx", ".xls", ".ods", ".pptx", ".odp", ".pdf", ".txt", ".md", ".csv", ".rtf"];

    public static IReadOnlyList<FileInfo> Recent(IEnumerable<string> folders, string[]? ext, int max = 40, int depth = 2)
    {
        var res = new List<FileInfo>();
        foreach (var f in folders.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var q = new Queue<(string, int)>(); q.Enqueue((f, 0));
            while (q.Count > 0 && res.Count < 5000)
            {
                var (d, lv) = q.Dequeue();
                try
                {
                    foreach (var file in Directory.EnumerateFiles(d))
                        if (ext is null || ext.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)) res.Add(new FileInfo(file));
                    if (lv < depth) foreach (var s in Directory.EnumerateDirectories(d)) if (!Path.GetFileName(s).StartsWith('.')) q.Enqueue((s, lv + 1));
                }
                catch (UnauthorizedAccessException) { } catch (IOException) { }
            }
        }
        return res.Where(f => !f.Name.StartsWith("~$")).OrderByDescending(f => f.LastWriteTimeUtc).Take(max).ToList();
    }

    public static string Kind(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".docx" or ".doc" or ".odt" or ".rtf" or ".txt" or ".md" => "Text", ".xlsx" or ".xls" or ".ods" or ".csv" => "Tabelle", ".pptx" or ".odp" => "Präsentation", ".pdf" => "PDF",
        ".mp3" or ".m4a" or ".flac" or ".wav" or ".ogg" => "Musik", ".mp4" or ".mkv" or ".mov" or ".avi" or ".webm" => "Video",
        ".exe" or ".msi" => "Programm", ".zip" or ".7z" or ".rar" => "Archiv", ".jpg" or ".jpeg" or ".png" or ".webp" or ".gif" => "Bild", _ => "Datei",
    };
}
