using System.Globalization;
using System.Text.RegularExpressions;

namespace Trendo.Core.Wissen;

/// <summary>T-0829c: ein Objekt der Graphfläche. <paramref name="Art"/>: funktion, punkt, regler (Zahl mit Schieberegler), wert (aus anderen berechnet), figur.</summary>
public sealed record GraphObjekt(string Name, string Art, string Def)
{
    public double Min { get; init; } = -5;
    public double Max { get; init; } = 5;
    public double Schritt { get; init; } = 0.1;
}

/// <summary>Ergebnis zu einem Objekt: aufgelöster Term und übersetzte Funktion, Koordinaten oder Wert – oder eine verständliche Fehlermeldung.</summary>
public sealed class GraphWert
{
    public Term? Term { get; init; }
    public Func<double, double>? F { get; init; }
    public (double X, double Y)? Punkt { get; init; }
    public double? Zahl { get; init; }
    /// <summary>Figur: strecke, gerade, kreis, vieleck mit den Eckpunkten (Kreis: Mittelpunkt) und Radius.</summary>
    public string Figur { get; init; } = "";
    public IReadOnlyList<(double X, double Y)> Ecken { get; init; } = [];
    public double Radius { get; init; }
    public string Anzeige { get; init; } = "";
    public string? Fehler { get; init; }
    /// <summary>Punkt mit festen Zahlen (frei verschiebbar).</summary>
    public bool Frei { get; init; }
    /// <summary>Punkt auf einer Kurve „(a; f(a))“: Name der Funktion (verschiebbar entlang der Kurve).</summary>
    public string AufKurve { get; init; } = "";
}

/// <summary>T-0829c Mathe-Helfer: alle Objekte der Algebra-Liste miteinander verknüpft (f(x), f'(x), Regler a, Punkte A). Rechnet mit dem vorhandenen
/// <see cref="TermLeser"/>; die Winkel sind im Bogenmaß wie im übrigen Mathe-Helfer.</summary>
public sealed partial class GraphWelt
{
    public const int MaxObjekte = 60;
    /// <summary>T-0829c: Grenzen gegen präparierte Dokumente – Länge einer Festlegung, Verschachtelung samt Verweisketten, Größe eines Terms, Stellen einer Zahl, Zeit für den ganzen Aufbau.</summary>
    const int MaxDef = 2000, MaxKette = 100, MaxGroesse = Term.MaxGroesse, MaxZahlBits = 2000;
    static readonly TimeSpan Aufbauzeit = TimeSpan.FromSeconds(1);
    int _tiefe;
    readonly Dictionary<string, GraphObjekt> _obj = new(StringComparer.Ordinal);
    readonly Dictionary<string, GraphWert> _wert = new(StringComparer.Ordinal);
    readonly Dictionary<string, Term> _terme = new(StringComparer.Ordinal);
    readonly HashSet<string> _stapel = new(StringComparer.Ordinal);

    public IReadOnlyList<GraphObjekt> Objekte { get; }

    public GraphWelt(IEnumerable<GraphObjekt> objekte)
    {
        using var zeit = Rechenzeit.Grenze(Aufbauzeit);
        Objekte = [.. objekte.Take(MaxObjekte)];
        foreach (var o in Objekte) _obj.TryAdd(o.Name, o);
        foreach (var o in Objekte) if (!_wert.ContainsKey(o.Name)) _wert[o.Name] = Rechnen(o);
    }

    public GraphWert this[string name] => _wert.TryGetValue(name, out var w) ? w : new GraphWert { Fehler = $"„{name}“ gibt es nicht." };

    // ---------- Auswerten ----------
    GraphWert Rechnen(GraphObjekt o)
    {
        var stapel = _stapel.ToArray(); var tiefe = _tiefe;
        try
        {
            if (o.Def.Length > MaxDef || o.Name.Length > 20) throw new FormatException($"Die Festlegung ist zu lang (höchstens {MaxDef} Zeichen).");
            switch (o.Art)
            {
                case "funktion":
                    {
                        var t = Loese(o.Name);
                        return new GraphWert { Term = t, F = Uebersetze(t), Anzeige = $"{o.Name}(x) = {Huebsch(o.Def)}" };
                    }
                case "punkt":
                    {
                        var (x, y) = Koordinaten(o.Def);
                        double X = Zahlwert(Lies(x), o.Name), Y = Zahlwert(Lies(y), o.Name);
                        var auf = KurveRegex().Match(y.Replace(" ", ""));
                        var kurve = auf.Success && auf.Groups[2].Value == x.Replace(" ", "") && Funktion(auf.Groups[1].Value) ? auf.Groups[1].Value : "";
                        return new GraphWert { Punkt = (X, Y), Anzeige = $"{o.Name} = ({Rund(X)} | {Rund(Y)})", Frei = IstZahltext(x) && IstZahltext(y), AufKurve = IstZahltext(x) ? kurve : "" };
                    }
                case "figur": return Figur(o);
                default:
                    {
                        var v = Zahlwert(Loese(o.Name), o.Name);
                        return new GraphWert { Zahl = v, Anzeige = o.Art == "regler" || IstZahltext(o.Def) ? $"{o.Name} = {Rund(v)}" : $"{o.Name} = {Huebsch(o.Def)} = {Rund(v)}" };
                    }
            }
        }
        catch (Exception e) when (e is FormatException or ArgumentException or DivideByZeroException or OverflowException or OperationCanceledException)
        {
            _stapel.Clear(); _stapel.UnionWith(stapel); _tiefe = tiefe; // nur die eigenen Verweise vergessen, nicht die der Aufrufer
            return new GraphWert { Fehler = e.Message, Anzeige = o.Art == "funktion" ? $"{Kurz(o.Name)}(x) = {Kurz(o.Def)}" : $"{Kurz(o.Name)} = {Kurz(o.Def)}" };
        }
    }

    static string Kurz(string s) => s.Length <= 300 ? s : s[..300] + " …";

    static double Zahlwert(Term t, string name)
    {
        if (t.Enthaelt("x")) throw new FormatException($"„{name}“ ist eine Zahl – „x“ darf darin nicht vorkommen.");
        var v = Auswertung.Wert(t);
        return double.IsFinite(v) ? v : throw new FormatException(double.IsNaN(v) ? $"„{name}“ lässt sich hier nicht ausrechnen (nicht definiert)." : $"„{name}“ ist zu groß zum Ausrechnen.");
    }

    /// <summary>Term eines Objekts, in dem nur noch x vorkommt.</summary>
    Term Loese(string name)
    {
        if (_terme.TryGetValue(name, out var fertig)) return fertig;
        if (!_obj.TryGetValue(name, out var o)) throw new FormatException($"„{name}“ ist noch nicht festgelegt.");
        if (!_stapel.Add(name)) throw new FormatException($"„{name}“ verweist im Kreis auf sich selbst.");
        var t = Lies(o.Def);
        // Regler und Werte auf ihre genaue Zahl zusammenfassen, damit Ketten (a = b + b, b = c + c, …) nicht wachsen; Wurzeln, π usw. bleiben als Term stehen
        if (o.Art is "regler" or "wert" && !t.Enthaelt("x") && Auswertung.Exakt(t) is { } zahl) t = zahl.Bits <= MaxZahlBits ? new Zahl(zahl) : throw new OverflowException($"„{name}“ wird zu groß (mehr als rund 600 Stellen).");
        _stapel.Remove(name);
        return _terme[name] = t;
    }

    /// <summary>Ausdruck lesen und Verweise auf andere Objekte einsetzen: f(…), f'(…), Regler, Werte sowie x(A) und y(A).</summary>
    Term Lies(string text)
    {
        Rechenzeit.Pruefe();
        if (text.Length > MaxDef) throw new FormatException($"Die Festlegung ist zu lang (höchstens {MaxDef} Zeichen).");
        if (++_tiefe > MaxKette) throw new FormatException("Zu viele ineinander verschachtelte Funktionen oder Verweise.");
        var t = LiesInnen(text); _tiefe--; return t;
    }

    /// <summary>Einsetzen mit Größenprüfung vor dem Aufbau: die Größe steht vorher fest, die Tiefe ist höchstens die Summe beider.</summary>
    static Term Einsetzen(Term t, string v, Term durch)
    {
        Rechenzeit.Pruefe();
        if (t.Groesse + t.Anzahl(v) * (durch.Groesse - 1L) > MaxGroesse) throw ZuGross();
        return Pruefe(t.Ersetze(v, durch));
    }
    static FormatException ZuGross() => new("Die Funktion ist zu groß geworden – bitte einfacher verschachteln.");
    static Term Pruefe(Term t) => t.Groesse <= MaxGroesse && t.Tiefe <= Term.MaxTiefe ? t : throw ZuGross();

    Term LiesInnen(string text)
    {
        var platz = new Dictionary<string, Term>(StringComparer.Ordinal);
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < text.Length;)
        {
            var m = AufrufRegex().Match(text, i);
            if (m.Success && Aufruf(text, m) is var (t, weiter))
            {
                var id = "q_" + (9000 + platz.Count).ToString(CultureInfo.InvariantCulture);
                platz[id] = t; sb.Append('(').Append(id).Append(')'); i = weiter; continue;
            }
            if (char.IsLetter(text[i])) // ganze Rechenwörter übernehmen, damit „sin(“ nicht als n( gilt; andere Buchstaben sind einzelne Faktoren („af(x)“ = a·f(x))
            {
                var j = i; while (j < text.Length && (char.IsLetterOrDigit(text[j]) || text[j] == '_')) j++;
                var wort = text[i..j]; for (var k = i; k < j; k++) TermLeser.Pruefe(text, k, j); // auch hinter einem Faktor: „xfloor(x)“
                if (wort.Length > 1 && !Rechenwoerter.Contains(wort) && !wort.Contains('_')) { sb.Append(text[i]); i++; continue; }
                sb.Append(wort); i = j; continue;
            }
            sb.Append(text[i]); i++;
        }
        var erg = Pruefe(TermLeser.Lies(sb.ToString())); // Größe vor dem ersten Durchlauf (Variablen)
        foreach (var v in erg.Variablen().ToList())
        {
            if (v == "x") continue;
            if (platz.TryGetValue(v, out var ein)) { erg = Einsetzen(erg, v, ein); continue; }
            if (_obj.TryGetValue(v, out var o) && o.Art is "regler" or "wert") { erg = Einsetzen(erg, v, Loese(v)); continue; }
            throw new FormatException(o is null ? $"„{v}“ ist noch nicht festgelegt. Lege dafür einen Regler an, z. B. „{v} = 1“." : $"„{v}“ ist keine Zahl.");
        }
        return erg;
    }

    /// <summary>f(…), f'(…) oder x(A), y(A) an dieser Stelle; null, wenn es keiner dieser Aufrufe ist.</summary>
    (Term, int)? Aufruf(string text, Match m)
    {
        var name = m.Groups[1].Value; var auf = m.Index + m.Length - 1;
        if (Funktion(name))
        {
            var zu = Klammer(text, auf); var arg = Lies(text[(auf + 1)..zu]); var t = Loese(name);
            for (var k = 0; k < m.Groups[2].Length; k++) t = Pruefe(MatheKern.Ableitung(t, "x"));
            return (Einsetzen(t, "x", arg), zu + 1);
        }
        if (m.Groups[2].Length > 0) throw new FormatException($"„{name}(x)“ ist noch nicht festgelegt.");
        if (name is "x" or "y")
        {
            var zu = Klammer(text, auf); var n = text[(auf + 1)..zu].Trim();
            if (!_obj.TryGetValue(n, out var o) || o.Art != "punkt") return null;
            var p = PunktWert(n); if (p.Punkt is not { } k) throw new FormatException(p.Fehler ?? $"„{n}“ ist kein Punkt.");
            return (AusDouble(name == "x" ? k.X : k.Y), zu + 1);
        }
        return null;
    }

    GraphWert PunktWert(string name)
    {
        if (_wert.TryGetValue(name, out var fertig)) return fertig;
        if (!_stapel.Add("." + name)) throw new FormatException($"„{name}“ verweist im Kreis auf sich selbst.");
        var w = Rechnen(_obj[name]); _stapel.Remove("." + name); return _wert[name] = w;
    }

    bool Funktion(string n) => _obj.TryGetValue(n, out var o) && o.Art == "funktion";

    static int Klammer(string s, int auf)
    {
        var t = 0;
        for (var i = auf; i < s.Length; i++) { if (s[i] is '(' or '[') t++; else if (s[i] is ')' or ']' && --t == 0) return i; }
        throw new FormatException("Eine Klammer ist nicht geschlossen.");
    }

    static Term AusDouble(double v) => new Zahl(new Bruch((System.Numerics.BigInteger)Math.Round(v * 1e9), 1_000_000_000));

    // ---------- Figuren ----------
    GraphWert Figur(GraphObjekt o)
    {
        var m = FigurRegex().Match(o.Def); if (!m.Success) throw new FormatException("Figur nicht verstanden. Beispiele: Strecke(A; B), Gerade(A; B), Kreis(A; 3), Vieleck(A; B; C).");
        var art = m.Groups[1].Value.ToLowerInvariant(); var teile = Teile(o.Def[m.Length..Klammer(o.Def, m.Length - 1)]);
        (double X, double Y) P(string s)
        {
            s = s.Trim();
            if (_obj.TryGetValue(s, out var po) && po.Art == "punkt") { var w = PunktWert(s); return w.Punkt ?? throw new FormatException($"Punkt {s}: {w.Fehler}"); }
            if (s.StartsWith('(')) { var (x, y) = Koordinaten(s); return (Zahlwert(Lies(x), o.Name), Zahlwert(Lies(y), o.Name)); }
            throw new FormatException($"Punkt „{s}“ gibt es nicht. Lege ihn zuerst an, z. B. „{(s.Length == 1 && char.IsUpper(s[0]) ? s : "A")} = (1; 2)“.");
        }
        static double D((double X, double Y) a, (double X, double Y) b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
        if (art is "strecke" or "gerade")
        {
            if (teile.Count != 2) throw new FormatException($"{m.Groups[1].Value} braucht genau zwei Punkte.");
            var a = P(teile[0]); var b = P(teile[1]); if (D(a, b) < 1e-12) throw new FormatException("Die beiden Punkte liegen aufeinander.");
            if (art == "strecke") return new GraphWert { Figur = art, Ecken = [a, b], Zahl = D(a, b), Anzeige = $"{o.Name}: {Huebsch(o.Def)}, Länge {Rund(D(a, b))}" };
            var m1 = (b.Y - a.Y) / (b.X - a.X);
            return new GraphWert { Figur = art, Ecken = [a, b], Anzeige = $"{o.Name}: {(Math.Abs(b.X - a.X) < 1e-12 ? $"x = {Rund(a.X)}" : Geradengleichung(m1, a.Y - m1 * a.X))}" };
        }
        if (art == "kreis")
        {
            if (teile.Count != 2) throw new FormatException("Kreis braucht den Mittelpunkt und den Radius (oder einen Punkt auf dem Kreis), z. B. Kreis(A; 3).");
            var c = P(teile[0]); var rt = teile[1].Trim();
            var r = _obj.TryGetValue(rt, out var ro) && ro.Art == "punkt" || rt.StartsWith('(') && rt.Contains(';') ? D(c, P(rt)) : Zahlwert(Lies(rt), o.Name);
            if (!(r > 0)) throw new FormatException("Der Radius muss größer als 0 sein.");
            return new GraphWert { Figur = art, Ecken = [c], Radius = r, Zahl = Math.PI * r * r, Anzeige = $"{o.Name}: Kreis um ({Rund(c.X)} | {Rund(c.Y)}), r = {Rund(r)}, Umfang {Rund(2 * Math.PI * r)}, Fläche {Rund(Math.PI * r * r)}" };
        }
        if (teile.Count is < 3 or > 20) throw new FormatException("Ein Vieleck braucht 3 bis 20 Punkte.");
        var e = teile.Select(P).ToList();
        double u = 0, f = 0;
        for (var i = 0; i < e.Count; i++) { var n = e[(i + 1) % e.Count]; u += D(e[i], n); f += e[i].X * n.Y - n.X * e[i].Y; }
        var kreuz = false; // die Gaußsche Flächenformel gilt nur ohne Überschneidung
        for (var i = 0; i < e.Count; i++)
            for (var j = i + 2; j < e.Count; j++)
                if (!(i == 0 && j == e.Count - 1)) kreuz |= Schneiden(e[i], e[i + 1], e[j], e[(j + 1) % e.Count]);
        return new GraphWert { Figur = art, Ecken = e, Zahl = kreuz ? null : Math.Abs(f) / 2, Anzeige = $"{o.Name}: {Huebsch(o.Def)}, Umfang {Rund(u)}, " + (kreuz ? "Seiten überschneiden sich (keine eindeutige Fläche)" : $"Fläche {Rund(Math.Abs(f) / 2)}") };
    }

    static bool Schneiden((double X, double Y) a, (double X, double Y) b, (double X, double Y) c, (double X, double Y) d)
    {
        static double K((double X, double Y) p, (double X, double Y) q, (double X, double Y) r) => (q.X - p.X) * (r.Y - p.Y) - (q.Y - p.Y) * (r.X - p.X);
        return K(a, b, c) * K(a, b, d) < 0 && K(c, d, a) * K(c, d, b) < 0;
    }

    static string Geradengleichung(double m, double b)
    {
        if (Math.Abs(m) < 1e-12) return "y = " + Rund(b);
        var mt = Math.Abs(m - 1) < 1e-12 ? "x" : Math.Abs(m + 1) < 1e-12 ? "−x" : Rund(m) + "x";
        return "y = " + mt + (Math.Abs(b) < 1e-12 ? "" : b > 0 ? " + " + Rund(b) : " − " + Rund(-b));
    }

    // ---------- Eingabezeile ----------
    /// <summary>Ist die Eingabe eine Festlegung für die Graphfläche („f(x) = x²“, „y = 2x“, „a = 2“, „A = (2; 3)“, „Kreis(A; 3)“)? Sonst null (dann ist es eine Rechnung).</summary>
    /// <param name="immer">Knopf „Zeichnen“: auch ein einfacher Ausdruck in x wird eine Funktion.</param>
    public static GraphObjekt? Eingabe(string text, IReadOnlyCollection<string> vorhanden, bool immer = false)
    {
        var t = text.Trim(); if (t.Length is 0 or > 500) return null;
        var m = DefFunktionRegex().Match(t);
        if (m.Success)
        {
            var rest = t[m.Length..].Trim(); if (rest.Length == 0) throw new FormatException("Hinter dem Gleichheitszeichen fehlt die Funktion.");
            if (rest.Contains('=')) throw new FormatException("In einer Funktion darf nur ein Gleichheitszeichen stehen.");
            if (!GueltigerName(m.Groups[1].Value)) throw new FormatException($"„{m.Groups[1].Value}“ ist als Name schon vergeben – nimm z. B. f, g oder h.");
            var v = m.Groups[2].Value; if (v != "x") rest = TermText.Eingabe(TermLeser.Lies(rest).Ersetze(v, new Var("x")));
            return new GraphObjekt(m.Groups[1].Value, "funktion", rest);
        }
        m = DefYRegex().Match(t);
        if (m.Success)
        {
            var rest = t[m.Length..].Trim();
            if (rest.Length == 0) throw new FormatException("Hinter „y =“ fehlt die Funktion.");
            return rest.Contains('y') || rest.Contains('=') ? null : new GraphObjekt(FreierName("funktion", vorhanden), "funktion", rest);
        }
        m = DefPunktRegex().Match(t); // deutsche Schreibweise „A(2|3)“
        if (m.Success && IstPunkt(t[m.Groups[1].Length..].Trim())) return new GraphObjekt(m.Groups[1].Value, "punkt", t[m.Groups[1].Length..].Trim());
        m = DefNameRegex().Match(t);
        var name = m.Success ? m.Groups[1].Value : ""; var def = m.Success ? t[m.Length..].Trim() : t;
        if (def.Contains('=')) return null;
        if (FigurRegex().IsMatch(def)) return new GraphObjekt(name.Length > 0 ? name : FreierName("figur", vorhanden), "figur", def);
        if (def.StartsWith('(') && IstPunkt(def) && (name.Length == 0 || char.IsUpper(name[0]))) return new GraphObjekt(name.Length > 0 ? name : FreierName("punkt", vorhanden), "punkt", def);
        if (name.Length > 0)
        {
            if (def.Length == 0 || !GueltigerName(name)) return null;
            if (char.IsUpper(name[0])) return immer ? throw new FormatException($"Großbuchstaben stehen für Punkte, z. B. „{name} = (2; 3)“.") : null;
            if (IstZahltext(def))
            {
                var g = Math.Max(5, Math.Ceiling(Math.Abs(Auswertung.Wert(TermLeser.Lies(def))) * 2));
                return new GraphObjekt(name, "regler", def) { Min = -g, Max = g, Schritt = g > 50 ? 1 : 0.1 };
            }
            if (!TermLeser.Lies(OhneStriche(def)).Enthaelt("x")) return new GraphObjekt(name, "wert", def);
            return immer || "fghkpqruvw".Contains(name[0]) ? new GraphObjekt(name, "funktion", def) : null;
        }
        if (!immer) return null;
        TermLeser.Lies(OhneStriche(t)); // Schreibfehler sofort melden
        return new GraphObjekt(FreierName("funktion", vorhanden), "funktion", t);
    }

    static string OhneStriche(string s) => s.Replace("'", "").Replace("’", "");

    static bool IstPunkt(string def)
    {
        if (!def.StartsWith('(') || Klammer(def, 0) != def.Length - 1) return false;
        var innen = def[1..^1]; return innen.Contains(';') || innen.Count(c => c == '|') == 1 || innen.Count(c => c == ',') == 1 && !innen.Contains('(');
    }

    /// <summary>Für unbekannte Buchstaben in einer Festlegung: die Regler, die noch fehlen (Wert 1).</summary>
    public static IReadOnlyList<GraphObjekt> FehlendeRegler(GraphObjekt neu, IEnumerable<GraphObjekt> vorhanden)
    {
        using var zeit = Rechenzeit.Grenze(Aufbauzeit);
        var alle = vorhanden.Where(o => o.Name != neu.Name).Append(neu).ToList(); var dazu = new List<GraphObjekt>();
        for (var k = 0; k < 12; k++)
        {
            if (new GraphWelt(alle)[neu.Name].Fehler is not { } f || FehltRegex().Match(f) is not { Success: true } m) break;
            var n = m.Groups[1].Value; if (!GueltigerName(n) || char.IsUpper(n[0]) || alle.Any(o => o.Name == n)) break;
            var r = new GraphObjekt(n, "regler", "1"); dazu.Add(r); alle.Add(r);
        }
        return dazu;
    }

    /// <summary>Ein Buchstabe, auf Wunsch mit Zahl („a_1“); x, y, e und i sind vergeben.</summary>
    public static bool GueltigerName(string n) => NameRegex().IsMatch(n) && n is not ("x" or "y" or "e" or "i");

    public static string FreierName(string art, IReadOnlyCollection<string> vorhanden)
    {
        var folge = art switch { "funktion" => "fghpqrst", "punkt" => "ABCDEFGHJKLMNPQRSTUVWZ", "figur" => "stuvw", _ => "abcdkmn" };
        foreach (var c in folge) if (!vorhanden.Contains(c.ToString())) return c.ToString();
        for (var i = 1; ; i++) if (!vorhanden.Contains($"{folge[0]}_{i}")) return $"{folge[0]}_{i}";
    }

    /// <summary>„(2; 3)“, „(2 | 3)“ oder „(2, 3)“ in die zwei Koordinaten zerlegen.</summary>
    public static (string X, string Y) Koordinaten(string def)
    {
        var s = def.Trim(); if (s.StartsWith('(') && Klammer(s, 0) == s.Length - 1) s = s[1..^1];
        var t = Teile(s);
        if (t.Count == 1 && s.Count(c => c == '|') == 1) t = [.. s.Split('|')];
        if (t.Count == 1 && s.Count(c => c == ',') == 1) t = [.. s.Split(',')];
        if (t.Count != 2 || t.Any(string.IsNullOrWhiteSpace)) throw new FormatException("Ein Punkt braucht zwei Koordinaten, z. B. (2; 3) oder (1,5; −2).");
        return (t[0].Trim(), t[1].Trim());
    }

    /// <summary>An „;“ trennen; ohne Strichpunkt auch an Kommas, die nicht zwischen zwei Ziffern stehen („A, B“).</summary>
    static List<string> Teile(string s)
    {
        var r = new List<string>(); int t = 0, a = 0; var strich = s.Contains(';');
        bool Trennt(int i) => strich ? s[i] == ';' : s[i] == ',' && !(i > 0 && i + 1 < s.Length && char.IsDigit(s[i - 1]) && char.IsDigit(s[i + 1]));
        for (var i = 0; i < s.Length; i++) { if (s[i] == '(') t++; else if (s[i] == ')') t--; else if (t == 0 && Trennt(i)) { r.Add(s[a..i]); a = i + 1; } }
        r.Add(s[a..]); return r;
    }

    public static bool IstZahltext(string s) => ZahlRegex().IsMatch(s.Trim());

    /// <summary>Festlegung schön schreiben. Hochgestellt wird nur eine vollständige ganze Hochzahl („x^20“ → „x²⁰“); „x^2,5“, „x^2^3“ oder „x^2e5“ bleiben stehen, wie sie gelesen werden.</summary>
    static string Huebsch(string def) => HochRegex().Replace(Regex.Replace(Regex.Replace(def.Trim(), @"\s*\*\s*", "·"), @"\s+", " "), m => string.Concat(m.Groups[1].Value.Select(c => "⁰¹²³⁴⁵⁶⁷⁸⁹"[c - '0']))).Replace('-', '−');

    /// <summary>Zahl für die Anzeige: höchstens vier Nachkommastellen (oder <paramref name="stellen"/>), ohne „−0“.</summary>
    public static string Rund(double v, int stellen = 4)
    {
        if (!double.IsFinite(v)) return "nicht definiert";
        if (Math.Abs(v) >= 1e15) return Zehner(v);
        if (Math.Abs(v) >= 1e7 || Math.Abs(v) is < 5e-5 and > 1e-9) return MatheKern.Zahlwort(double.Parse(v.ToString("G5", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));
        var r = Math.Round(v, stellen); if (r == 0) r = 0;
        return r.ToString("0." + new string('#', stellen), CultureInfo.GetCultureInfo("de-DE")).Replace('-', '−');
    }
    /// <summary>Für Werte, deren Rundungsrauschen schon entfernt ist: auch 10⁻¹² bleibt sichtbar und wird nicht zu 0.</summary>
    public static string RundGenau(double v) => v != 0 && Math.Abs(v) <= 1e-9 ? Math.Abs(v) < 1e-300 ? "≈ 0" : Zehner(v) : Rund(v);
    /// <summary>Sehr große und sehr kleine Zahlen mit Zehnerpotenz: 1,7608·10¹¹⁰.</summary>
    static string Zehner(double v)
    {
        var t = v.ToString("0.####E+0", CultureInfo.GetCultureInfo("de-DE")).Replace('-', '−').Split('E');
        return (t[0] is "1" or "−1" ? t[0][..^1] : t[0] + "·") + "10" + string.Concat(t[1].TrimStart('+').Select(c => c == '−' ? '⁻' : "⁰¹²³⁴⁵⁶⁷⁸⁹"[c - '0']));
    }
    /// <summary>„= 2“ bei genauem, „≈ 1,4142“ bei gerundetem Wert.</summary>
    public static string Gleich(double v, int stellen = 4) => (Math.Abs(v - Math.Round(v, stellen)) <= 1e-8 * Math.Max(1, Math.Abs(v)) * (stellen > 4 ? 1e-5 : 1) && (v == 0 || Math.Abs(v) > 1e-300) ? "= " : "≈ ") + Rund(v, stellen);

    // ---------- Übersetzen ----------
    /// <summary>Term in eine schnelle Funktion übersetzen (gleiche Regeln wie <see cref="Auswertung.Wert"/>); nicht definierte Stellen ergeben NaN.</summary>
    public static Func<double, double> Uebersetze(Term t)
    {
        var f = U(t, new Messung.Uebersetzer(true));
        return x => { var y = f(x); return double.IsFinite(y) ? y : double.NaN; };
    }

    static Func<double, double> U(Term t, Messung.Uebersetzer mess)
    {
        Func<double, double> V(Term teil) => U(teil, mess);
        if (!t.Enthaelt("x")) { var c = Auswertung.Wert(t); return _ => c; }
        switch (t)
        {
            case Var: return x => x;
            case Summe s: { var g = s.Glieder.Select(V).ToArray(); return x => { var r = 0.0; foreach (var h in g) r += h(x); return r; }; }
            case Produkt p:
                {
                    var k = 0; var fest = 1.0; var festRand = false; for (; k < p.Faktoren.Count && !p.Faktoren[k].Enthaelt("x"); k++) { var v = V(p.Faktoren[k])(0); festRand |= Math.Abs(v) is > 1e300 or < 1e-300; fest *= v; }
                    var g = p.Faktoren.Skip(k).Select(V).ToArray(); Func<double, Messwert>? genau = null;
                    return x =>
                    {
                        var r = fest; var rand = festRand; foreach (var h in g) { var v = h(x); rand |= Math.Abs(v) is > 1e300 or < 1e-300; r *= v; }
                        // T-0829c4: ∞·0 heißt hier meist nur, dass die Faktoren einzeln zu groß und zu klein sind (Ableitung von tanh): mit getrennter Größenordnung nachrechnen
                        if (!rand) return r; Rechenzeit.Pruefe(); var m = (genau ??= mess.Von(p))(x); return !m.Definiert ? r : Math.Abs(m.W) <= Messung.Winzig ? 0 : m.W;
                    };
                }
            case Potenz w:
                {
                    var b = V(w.Basis);
                    if (w.Exponent.Enthaelt("x")) { var e = V(w.Exponent); return x => { double v = b(x), h = e(x); return v == 0 && h == 0 ? double.NaN : Auswertung.Hoch(v, h); }; }
                    var ev = Auswertung.Wert(w.Exponent);
                    if (Auswertung.Exakt(w.Exponent) is { IstGanz: false } q && q.N % 2 == 1) // ungerade Wurzel: auch aus negativen Zahlen
                    {
                        var gerade = q.Z % 2 == 0;
                        return x => { var v = b(x); if (v >= 0) return Auswertung.Hoch(v, ev); var r = Auswertung.Hoch(-v, ev); return gerade ? r : -r; };
                    }
                    if (ev == 2) return x => { var v = b(x); return v * v; };
                    if (ev == -1) return x => { var v = b(x); return v == 0 ? double.NaN : 1 / v; }; // 1/0 ist nicht definiert und darf nicht als ∞ weitergerechnet werden
                    return x => Auswertung.Hoch(b(x), ev);
                }
            case Fkt f:
                {
                    var a = V(f.Argument);
                    return f.Name switch
                    {
                        "sin" => x => Math.Sin(a(x)), "cos" => x => Math.Cos(a(x)), "tan" => x => Math.Tan(a(x)), "asin" => x => Math.Asin(a(x)), "acos" => x => Math.Acos(a(x)),
                        "atan" => x => Math.Atan(a(x)), "ln" => x => Auswertung.Ln(a(x)), "log" => x => Auswertung.Log10(a(x)), "abs" => x => Math.Abs(a(x)), _ => _ => double.NaN,
                    };
                }
            default: return _ => double.NaN;
        }
    }

    static readonly HashSet<string> Rechenwoerter = new(TermLeser.Rechenwoerter, StringComparer.Ordinal) { "pi" };

    [GeneratedRegex(@"\^ ?([0-9]+)(?![0-9])(?![.,][0-9])(?!\s*[\^⁰¹²³⁴⁵⁶⁷⁸⁹!])(?![eE][+\-−]?[0-9])")] private static partial Regex HochRegex();
    [GeneratedRegex(@"\G([A-Za-z](?:_\d+)?)(['’]{0,3})\s*\(")] private static partial Regex AufrufRegex();
    [GeneratedRegex(@"^\s*([a-zA-Z](?:_\d{1,3})?)\s*\(\s*([a-z])\s*\)\s*=")] private static partial Regex DefFunktionRegex();
    [GeneratedRegex(@"^\s*y\s*=")] private static partial Regex DefYRegex();
    [GeneratedRegex(@"^([A-Z](?:_\d{1,3})?)\s*\(")] private static partial Regex DefPunktRegex();
    [GeneratedRegex(@"^\s*([A-Za-z](?:_\d{1,3})?)\s*=")] private static partial Regex DefNameRegex();
    [GeneratedRegex(@"^[A-Za-z](_\d{1,3})?$")] private static partial Regex NameRegex();
    [GeneratedRegex(@"^\s*(Strecke|Gerade|Kreis|Vieleck)\s*\(", RegexOptions.IgnoreCase)] private static partial Regex FigurRegex();
    [GeneratedRegex(@"^[+\-−]?\d+([.,]\d+)?$")] private static partial Regex ZahlRegex();
    [GeneratedRegex(@"^([A-Za-z](?:_\d+)?)\((.*)\)$")] private static partial Regex KurveRegex();
    [GeneratedRegex(@"^„([^“]+)“ ist noch nicht festgelegt")] private static partial Regex FehltRegex();
}
