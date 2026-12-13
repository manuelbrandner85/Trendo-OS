using System.Text;

namespace Trendo.Core.Wissen;

/// <summary>T-0829c (MH-15): Matrizen, Vektoren und beschreibende Statistik – exakt mit Brüchen, mit Rechenweg und einer Probe, die anders rechnet als der Weg.
/// Schreibweise: „[1 2; 3 4]“ (Zeilen mit „;“, Einträge mit Leerzeichen), „[1; 2; 3]“ ist ein Vektor; „·“ Produkt oder Skalarprodukt, „×“ Kreuzprodukt, „^-1“, „^T“, „det[…]“.</summary>
public static partial class MatheKern
{
    const int MaxMatrix = 8;
    /// <summary>T-0829c: Grenzen gegen ausufernde Rechnungen – Stellenzahl je Eintrag (1000 Binärstellen ≈ 300 Ziffern), Rechenschritte, Verschachtelung, Länge eines gezeigten Schritts.</summary>
    const int MaxMatrixBits = 1000, MaxOperationen = 200, MaxVerschachtelung = 100, MaxSchrittText = 6000;

    static Bruch Klein(Bruch b) => b.Bits <= MaxMatrixBits ? b : throw new OverflowException("Die Zahlen werden zu groß (mehr als rund 300 Stellen) – bitte kleinere Hochzahlen oder Einträge nehmen.");
    static MWert Klein(MWert w) { foreach (var b in w.M) Klein(b); return w; }
    static string Gekuerzt(string s) => s.Length <= MaxSchrittText ? s : s[..MaxSchrittText] + " … (gekürzt)";

    sealed record MWert(Bruch[,] M, bool Skalar)
    {
        public int Z => M.GetLength(0);
        public int S => M.GetLength(1);
        public bool Vektor => !Skalar && (Z == 1 || S == 1);
        public static MWert Zahl(Bruch b) => new(new[,] { { b } }, true);
        public Bruch[] Liste => [.. M.Cast<Bruch>()];
        public override string ToString()
        {
            if (Skalar) return M[0, 0].ToString();
            var sb = new StringBuilder("[");
            for (var i = 0; i < Z; i++) { if (i > 0) sb.Append("; "); for (var j = 0; j < S; j++) { if (j > 0) sb.Append("  "); sb.Append(M[i, j]); } }
            return sb.Append(']').ToString();
        }
        public string Latex
        {
            get
            {
                static string B(Bruch b) => TermText.Latex(new Zahl(b));
                if (Skalar) return B(M[0, 0]);
                return "\\begin{pmatrix}" + string.Join(" \\\\ ", Enumerable.Range(0, Z).Select(i => string.Join(" & ", Enumerable.Range(0, S).Select(j => B(M[i, j]))))) + "\\end{pmatrix}";
            }
        }
        public bool Gleich(MWert o) => Z == o.Z && S == o.S && Liste.SequenceEqual(o.Liste);
    }

    static Loesung Matrix(string eingabe)
    {
        var schritte = new List<Schritt>(); var proben = new List<Probe>();
        var p = new MatrixLeser(eingabe, schritte, proben); var w = p.Alles();
        var ergebnis = w.ToString(); var latex = w.Latex;
        if (!p.Gerechnet)
        {
            if (w.Skalar) throw new FormatException("Hier fehlt eine Matrix, z. B. [1 2; 3 4].");
            if (w.Vektor)
            {
                var q = w.Liste.Aggregate(Bruch.Null, (a, b) => a + b * b); var t = V(Term.Hoch(new Zahl(q), new Bruch(1, 2)));
                schritte.Add(new Schritt("Länge (Betrag) des Vektors: Wurzel aus der Summe der Quadrate", $"√({string.Join(" + ", w.Liste.Select(b => Geklammert(b) + "²"))}) = √({q})"));
                var wert = Auswertung.Wert(t); ergebnis = $"Länge = {A(t)}" + (t is Zahl ? "" : $" ≈ {Zahlwort(Math.Round(wert, 6))}"); latex = "|\\vec{a}| = " + TermText.Latex(t);
                var hyp = w.Liste.Aggregate(0.0, (a, b) => double.Hypot(a, b.AlsDouble())); var ok = Math.Abs(hyp - wert) <= 1e-9 * Math.Max(1, wert);
                proben.Add(new Probe(ok, $"{(ok ? "✓" : "✗")} Gegenrechnung Schritt für Schritt mit dem Satz des Pythagoras: {Zahlwort(Math.Round(hyp, 6))}"));
            }
            else if (w.Z == w.S)
            {
                var det = Determinante(w, schritte, proben);
                ergebnis = $"Determinante = {det}"; latex = $"\\det = {TermText.Latex(new Zahl(det))}";
                if (!det.IstNull) { var inv = Inverse(w, schritte, proben); ergebnis += $"; Inverse = {inv}"; latex += $",\\quad A^{{-1}} = {inv.Latex}"; }
                else { schritte.Add(new Schritt("Die Determinante ist 0", "Die Matrix hat keine Inverse (sie ist singulär).")); ergebnis += "; keine Inverse"; }
            }
            else
            {
                var r = Rang(w.M, schritte); var rt = Rang(Transponiert(w).M, []); ergebnis = $"Rang = {r}"; latex = $"\\operatorname{{Rang}} = {r}";
                proben.Add(new Probe(r == rt, $"{(r == rt ? "✓" : "✗")} Zeilenrang {r} = Spaltenrang {rt}"));
            }
        }
        return new Loesung(MatheArt.Matrix, eingabe, "Berechne: " + eingabe, [.. schritte.Select(x => x with { Formel = Gekuerzt(x.Formel) })], ergebnis, latex, [.. proben.Select(x => x with { Text = Gekuerzt(x.Text) })], "", "");
    }

    static string Geklammert(Bruch b) => b.Vorzeichen < 0 || !b.IstGanz ? $"({b})" : b.ToString();

    static MWert Transponiert(MWert a) { var r = new Bruch[a.S, a.Z]; for (var i = 0; i < a.Z; i++) for (var j = 0; j < a.S; j++) r[j, i] = a.M[i, j]; return new(r, false); }

    static MWert Mal(MWert a, MWert b)
    {
        var r = new Bruch[a.Z, b.S];
        for (var i = 0; i < a.Z; i++) for (var j = 0; j < b.S; j++) { Rechenzeit.Pruefe(); var s = Bruch.Null; for (var k = 0; k < a.S; k++) s += a.M[i, k] * b.M[k, j]; r[i, j] = s; }
        return new(r, false);
    }

    static int Rang(Bruch[,] m0, List<Schritt> schritte)
    {
        var m = (Bruch[,])m0.Clone(); int z = m.GetLength(0), s = m.GetLength(1), r = 0;
        for (var sp = 0; sp < s && r < z; sp++)
        {
            Rechenzeit.Pruefe();
            var p = Enumerable.Range(r, z - r).FirstOrDefault(i => !m[i, sp].IstNull, -1); if (p < 0) continue;
            if (p != r) for (var j = 0; j < s; j++) (m[p, j], m[r, j]) = (m[r, j], m[p, j]);
            for (var i = r + 1; i < z; i++) { if (m[i, sp].IstNull) continue; var f = m[i, sp] / m[r, sp]; for (var j = sp; j < s; j++) m[i, j] -= f * m[r, j]; }
            r++;
        }
        schritte.Add(new Schritt("Auf Stufenform bringen (Gauß-Verfahren) und die Zeilen zählen, die nicht null sind", new MWert(m, false).ToString()));
        return r;
    }

    static Bruch Determinante(MWert a, List<Schritt> schritte, List<Probe> proben)
    {
        var n = a.Z; var m = (Bruch[,])a.M.Clone(); var det = Bruch.Eins;
        if (n == 1) det = m[0, 0];
        else if (n == 2)
        {
            det = m[0, 0] * m[1, 1] - m[0, 1] * m[1, 0];
            schritte.Add(new Schritt("Determinante 2×2: a·d − b·c", $"{Geklammert(m[0, 0])}·{Geklammert(m[1, 1])} − {Geklammert(m[0, 1])}·{Geklammert(m[1, 0])} = {det}"));
        }
        else
        {
            var tausch = 0;
            for (var sp = 0; sp < n; sp++)
            {
                Rechenzeit.Pruefe();
                var p = Enumerable.Range(sp, n - sp).FirstOrDefault(i => !m[i, sp].IstNull, -1);
                if (p < 0) { det = Bruch.Null; break; }
                if (p != sp) { tausch++; for (var j = 0; j < n; j++) (m[p, j], m[sp, j]) = (m[sp, j], m[p, j]); }
                for (var i = sp + 1; i < n; i++) { var f = m[i, sp] / m[sp, sp]; for (var j = sp; j < n; j++) m[i, j] -= f * m[sp, j]; }
            }
            schritte.Add(new Schritt("Auf Dreiecksform bringen (Vielfache von Zeilen abziehen ändert die Determinante nicht)" + (tausch > 0 ? $"; {tausch} Zeilentausch ändert das Vorzeichen" : ""), new MWert(m, false).ToString()));
            if (!det.IstNull) { for (var i = 0; i < n; i++) det *= m[i, i]; if (tausch % 2 == 1) det = -det; }
            schritte.Add(new Schritt("Determinante = Produkt der Diagonale" + (tausch % 2 == 1 ? " mal (−1)" : ""), $"{string.Join("·", Enumerable.Range(0, n).Select(i => Geklammert(m[i, i])))}{(tausch % 2 == 1 ? "·(−1)" : "")} = {det}"));
        }
        var l = Laplace(a.M); proben.Add(new Probe(l == det, $"{(l == det ? "✓" : "✗")} Entwicklung nach der ersten Zeile (Laplace): {l}"));
        return det;
    }

    static Bruch Laplace(Bruch[,] m)
    {
        Rechenzeit.Pruefe(); var n = m.GetLength(0); if (n == 1) return m[0, 0]; if (n == 2) return m[0, 0] * m[1, 1] - m[0, 1] * m[1, 0];
        var s = Bruch.Null;
        for (var k = 0; k < n; k++)
        {
            if (m[0, k].IstNull) continue;
            var u = new Bruch[n - 1, n - 1]; for (var i = 1; i < n; i++) for (int j = 0, q = 0; j < n; j++) if (j != k) u[i - 1, q++] = m[i, j];
            s += (k % 2 == 0 ? Bruch.Eins : Bruch.MinusEins) * m[0, k] * Laplace(u);
        }
        return s;
    }

    static MWert Inverse(MWert a, List<Schritt> schritte, List<Probe> proben)
    {
        if (a.Z != a.S) throw new ArgumentException("Nur quadratische Matrizen haben eine Inverse.");
        var n = a.Z; var m = new Bruch[n, 2 * n]; for (var i = 0; i < n; i++) { for (var j = 0; j < n; j++) { m[i, j] = a.M[i, j]; m[i, n + j] = i == j ? Bruch.Eins : Bruch.Null; } } // ein leerer Bruch hätte den Nenner 0
        for (var sp = 0; sp < n; sp++)
        {
            Rechenzeit.Pruefe();
            var p = Enumerable.Range(sp, n - sp).FirstOrDefault(i => !m[i, sp].IstNull, -1); if (p < 0) throw new ArgumentException("Diese Matrix hat keine Inverse (ihre Determinante ist 0).");
            if (p != sp) for (var j = 0; j < 2 * n; j++) (m[p, j], m[sp, j]) = (m[sp, j], m[p, j]);
            var d = m[sp, sp]; for (var j = 0; j < 2 * n; j++) m[sp, j] /= d;
            for (var i = 0; i < n; i++) if (i != sp && !m[i, sp].IstNull) { var f = m[i, sp]; for (var j = 0; j < 2 * n; j++) m[i, j] -= f * m[sp, j]; }
        }
        var r = new Bruch[n, n]; for (var i = 0; i < n; i++) for (var j = 0; j < n; j++) r[i, j] = m[i, n + j];
        var inv = new MWert(r, false);
        schritte.Add(new Schritt("Inverse: Matrix und Einheitsmatrix nebeneinander schreiben und links die Einheitsmatrix erzeugen (Gauß-Jordan)", inv.ToString()));
        var e = Mal(a, inv); var ok = true; for (var i = 0; i < n; i++) for (var j = 0; j < n; j++) ok &= e.M[i, j] == (i == j ? Bruch.Eins : Bruch.Null);
        proben.Add(new Probe(ok, $"{(ok ? "✓" : "✗")} Matrix mal Inverse = {e}"));
        return inv;
    }

    /// <summary>Ausdrücke mit Matrizen: Summe, Produkt, Skalar- und Kreuzprodukt, Potenz, Inverse, Transponierte, Determinante.</summary>
    sealed class MatrixLeser(string roh, List<Schritt> schritte, List<Probe> proben)
    {
        readonly string s = roh.Replace('−', '-').Replace('–', '-').Replace('⋅', '·').Replace('*', '·').Replace("ᵀ", "^T").Replace("⁻¹", "^-1").Replace("²", "^2").Replace("³", "^3");
        int i, tiefe, operationen;
        public bool Gerechnet { get; private set; }
        void Leer() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        char Sieh() { Leer(); return i < s.Length ? s[i] : '\0'; }

        /// <summary>Vor jedem Rechenschritt: Zeit und Anzahl prüfen.</summary>
        void Zaehle() { Rechenzeit.Pruefe(); if (++operationen > MaxOperationen) throw new FormatException($"Die Aufgabe ist zu lang (höchstens {MaxOperationen} Rechenschritte) – bitte aufteilen."); }

        public MWert Alles()
        {
            var w = Summe(); Leer();
            if (i < s.Length) throw new FormatException($"Unerwartetes Zeichen „{s[i]}“ an Stelle {i + 1}. Matrizen schreibst du so: [1 2; 3 4].");
            return w;
        }

        MWert Summe()
        {
            var a = Produkt();
            while (Sieh() is '+' or '-')
            {
                var plus = s[i++] == '+'; var b = Produkt(); Gerechnet = true; Zaehle();
                if (a.Skalar != b.Skalar) throw new ArgumentException("Eine Zahl und eine Matrix lassen sich nicht zusammenzählen.");
                if (a.Z != b.Z || a.S != b.S) throw new ArgumentException($"Zum Zusammenzählen müssen beide gleich groß sein – hier {a.Z}×{a.S} und {b.Z}×{b.S}.");
                var r = new Bruch[a.Z, a.S]; for (var x = 0; x < a.Z; x++) for (var y = 0; y < a.S; y++) r[x, y] = plus ? a.M[x, y] + b.M[x, y] : a.M[x, y] - b.M[x, y];
                var c = Klein(new MWert(r, a.Skalar)); schritte.Add(new Schritt(plus ? "Eintrag für Eintrag zusammenzählen" : "Eintrag für Eintrag abziehen", $"{a} {(plus ? "+" : "−")} {b} = {c}"));
                var ok = Enumerable.Range(0, a.Liste.Length).All(k => (plus ? c.Liste[k] - b.Liste[k] : c.Liste[k] + b.Liste[k]) == a.Liste[k]); proben.Add(new Probe(ok, $"{(ok ? "✓" : "✗")} Rückrechnung ergibt wieder {a}"));
                a = c;
            }
            return a;
        }

        MWert Produkt()
        {
            var a = Faktor();
            while (Sieh() is '·' or '×' or '[' or 'd')
            {
                var kreuz = s[i] == '×'; if (s[i] is '·' or '×') i++;
                var b = Faktor(); Gerechnet = true; Zaehle(); a = Klein(kreuz ? Kreuz(a, b) : Punkt(a, b));
            }
            return a;
        }

        MWert Punkt(MWert a, MWert b)
        {
            if (a.Skalar || b.Skalar)
            {
                var (k, m) = a.Skalar ? (a.M[0, 0], b) : (b.M[0, 0], a); var r = new Bruch[m.Z, m.S]; for (var x = 0; x < m.Z; x++) for (var y = 0; y < m.S; y++) r[x, y] = k * m.M[x, y];
                var c = new MWert(r, m.Skalar); schritte.Add(new Schritt("Jeden Eintrag mit der Zahl malnehmen", $"{a}·{b} = {c}"));
                var summe = m.Liste.Aggregate(Bruch.Null, (p, q) => p + q) * k; var ok0 = summe == c.Liste.Aggregate(Bruch.Null, (p, q) => p + q); proben.Add(new Probe(ok0, $"{(ok0 ? "✓" : "✗")} Summe aller Einträge: {summe}"));
                return c;
            }
            if (a.S == 1 && b.S == 1 && a.Z == b.Z && a.Z > 1) // zwei Spaltenvektoren: Skalarprodukt
            {
                var t = Bruch.Null; for (var x = 0; x < a.Z; x++) t += a.M[x, 0] * b.M[x, 0];
                schritte.Add(new Schritt("Skalarprodukt: Einträge paarweise malnehmen und zusammenzählen", string.Join(" + ", Enumerable.Range(0, a.Z).Select(x => $"{Geklammert(a.M[x, 0])}·{Geklammert(b.M[x, 0])}")) + $" = {t}"));
                Bruch Q(Func<int, Bruch> f) => Enumerable.Range(0, a.Z).Aggregate(Bruch.Null, (p, x) => p + f(x) * f(x));
                var qa = Q(x => a.M[x, 0]); var qb = Q(x => b.M[x, 0]); var pol = (Q(x => a.M[x, 0] + b.M[x, 0]) - qa - qb) / new Bruch(2);
                proben.Add(new Probe(pol == t, $"{(pol == t ? "✓" : "✗")} (|a + b|² − |a|² − |b|²) : 2 = {pol}"));
                if (t.IstNull) schritte.Add(new Schritt("Das Skalarprodukt ist 0", "Die beiden Vektoren stehen senkrecht aufeinander."));
                else if (!qa.IstNull && !qb.IstNull) schritte.Add(new Schritt("Winkel zwischen den Vektoren: cos(α) = a·b : (|a|·|b|)", $"α ≈ {Zahlwort(Math.Round(Math.Acos(Math.Clamp(t.AlsDouble() / Math.Sqrt(qa.AlsDouble() * qb.AlsDouble()), -1, 1)) * 180 / Math.PI, 4))}°"));
                return MWert.Zahl(t);
            }
            if (a.S != b.Z) throw new ArgumentException($"Das Produkt geht nicht: Die linke Matrix hat {a.S} Spalte(n), die rechte {b.Z} Zeile(n) – beides muss gleich sein.");
            var p2 = Mal(a, b);
            schritte.Add(new Schritt("Zeile mal Spalte: jeden Eintrag der Zeile mit dem passenden der Spalte malnehmen und zusammenzählen",
                $"erster Eintrag: {string.Join(" + ", Enumerable.Range(0, a.S).Select(k => $"{Geklammert(a.M[0, k])}·{Geklammert(b.M[k, 0])}"))} = {p2.M[0, 0]}"));
            schritte.Add(new Schritt("Alle Einträge", $"{a}·{b} = {p2}"));
            var v = new Bruch[b.S, 1]; for (var x = 0; x < b.S; x++) v[x, 0] = new Bruch(x + 2); var vv = new MWert(v, false);
            var ok = Mal(p2, vv).Gleich(Mal(a, Mal(b, vv))); proben.Add(new Probe(ok, $"{(ok ? "✓" : "✗")} Mit dem Testvektor {vv}: (A·B)·v = A·(B·v)"));
            return p2;
        }

        MWert Kreuz(MWert a, MWert b)
        {
            if (a.Skalar || b.Skalar || a.Liste.Length != 3 || b.Liste.Length != 3) throw new ArgumentException("Das Kreuzprodukt × gibt es nur für zwei Vektoren mit drei Einträgen, z. B. [1; 2; 3] × [4; 5; 6].");
            Bruch[] p = a.Liste, q = b.Liste; Bruch[] c = [p[1] * q[2] - p[2] * q[1], p[2] * q[0] - p[0] * q[2], p[0] * q[1] - p[1] * q[0]];
            var r = new MWert(new[,] { { c[0] }, { c[1] }, { c[2] } }, false);
            schritte.Add(new Schritt("Kreuzprodukt: a₂b₃ − a₃b₂, a₃b₁ − a₁b₃, a₁b₂ − a₂b₁", r.ToString()));
            Bruch S(Bruch[] x) => x[0] * c[0] + x[1] * c[1] + x[2] * c[2]; var ok = S(p).IstNull && S(q).IstNull; proben.Add(new Probe(ok, $"{(ok ? "✓" : "✗")} Das Ergebnis steht senkrecht auf beiden Vektoren (Skalarprodukte {S(p)} und {S(q)})"));
            return r;
        }

        /// <summary>Jede Verschachtelung (Klammern, „det“, Vorzeichenketten) läuft hier durch und wird gezählt.</summary>
        MWert Faktor()
        {
            if (++tiefe > MaxVerschachtelung) throw new FormatException($"Zu viele verschachtelte Klammern oder Vorzeichen (höchstens {MaxVerschachtelung}).");
            Rechenzeit.Pruefe(); var w = FaktorInnen(); tiefe--; return w;
        }

        MWert FaktorInnen()
        {
            var c = Sieh();
            if (c == '-') { i++; var f = Faktor(); var r = new Bruch[f.Z, f.S]; for (var x = 0; x < f.Z; x++) for (var y = 0; y < f.S; y++) r[x, y] = -f.M[x, y]; return new(r, f.Skalar); }
            if (s.AsSpan(i).StartsWith("det", StringComparison.OrdinalIgnoreCase))
            {
                i += 3; var klammer = Sieh() == '('; if (klammer) i++; var m = klammer ? Summe() : Faktor(); if (klammer) { if (Sieh() != ')') throw new FormatException("Eine Klammer ist nicht geschlossen."); i++; }
                if (m.Skalar || m.Z != m.S) throw new ArgumentException("Eine Determinante gibt es nur für quadratische Matrizen."); Gerechnet = true; Zaehle();
                return MWert.Zahl(Determinante(m, schritte, proben));
            }
            MWert w;
            if (c == '[') w = Lies();
            else if (c == '(') { i++; w = Summe(); if (Sieh() != ')') throw new FormatException("Eine Klammer ist nicht geschlossen."); i++; }
            else
            {
                var a = i; while (i < s.Length && (char.IsAsciiDigit(s[i]) || s[i] is ',' or '.' or '/')) i++;
                if (a == i) throw new FormatException(c == '\0' ? "Die Rechnung hört mittendrin auf." : $"Unerwartetes Zeichen „{c}“ an Stelle {i + 1}. Matrizen schreibst du so: [1 2; 3 4].");
                w = MWert.Zahl(Zahlwort1(s[a..i]));
            }
            while (Sieh() == '^')
            {
                Zaehle(); i++; if (Sieh() is 'T' or 't') { i++; Gerechnet = true; var t = Transponiert(w); schritte.Add(new Schritt("Transponieren: Zeilen werden Spalten", t.ToString())); var zurueck = Transponiert(t).Gleich(w); proben.Add(new Probe(zurueck, (zurueck ? "✓" : "✗") + " Noch einmal gespiegelt entsteht wieder die Ausgangsmatrix")); w = t; continue; }
                var e = Hochzahl();
                if (w.Skalar) { w = Klein(MWert.Zahl(w.M[0, 0].Hoch(e))); continue; }
                if (w.Z != w.S) throw new ArgumentException("Potenzen und Inverse gibt es nur für quadratische Matrizen."); Gerechnet = true;
                var basis = e < 0 ? Klein(Inverse(w, schritte, proben)) : w; var r = basis; for (var k = 1; k < Math.Abs(e); k++) r = Klein(Mal(r, basis));
                if (Math.Abs(e) > 1)
                {
                    schritte.Add(new Schritt($"{Math.Abs(e)}-mal mit sich selbst malnehmen", r.ToString()));
                    var d1 = Laplace(w.M); var d2 = Laplace(r.M); proben.Add(new Probe(d1.Hoch(e) == d2, $"{(d1.Hoch(e) == d2 ? "✓" : "✗")} Determinante: {Geklammert(d1)} hoch {e} = {d2}"));
                }
                w = r;
            }
            return w;
        }

        /// <summary>Hochzahl hinter „^“. Ketten gelten wie überall von rechts: 2^3^2 = 2^(3^2) = 512; die Grenze gilt für die ganze Kette.</summary>
        int Hochzahl()
        {
            var kette = new List<int>();
            while (true)
            {
                Leer(); var a = i; if (Sieh() == '-') i++; while (i < s.Length && char.IsAsciiDigit(s[i])) i++;
                if (!int.TryParse(s[a..i].Trim(), out var z) || Math.Abs(z) > 12 || z == 0) throw new FormatException("Als Hochzahl gehen ganze Zahlen von −12 bis 12 (ohne 0) und T.");
                kette.Add(z); var j = i; while (j < s.Length && char.IsWhiteSpace(s[j])) j++;
                if (j >= s.Length || s[j] != '^') break;
                var k = j + 1; while (k < s.Length && char.IsWhiteSpace(s[k])) k++;
                if (k < s.Length && s[k] is 'T' or 't') break; // „^-1^T“: erst die Inverse, dann spiegeln
                i = j + 1;
            }
            var e = kette[^1];
            for (var n = kette.Count - 2; n >= 0; n--)
            {
                long r = kette[n] switch { 1 => 1, -1 => e % 2 == 0 ? 1 : -1, var k when e > 0 => (long)Math.Pow(k, e), _ => 0 }; // höchstens 12^12, als Gleitkommazahl genau
                if (r == 0) throw new FormatException("Die Hochzahlen ergeben zusammen keine ganze Zahl.");
                if (Math.Abs(r) > 12) throw new FormatException("Die Hochzahlen ergeben zusammen zu viel – die ganze Kette darf höchstens 12 ergeben (2^3^2 bedeutet 2^(3^2)).");
                e = (int)r;
            }
            return e;
        }

        static Bruch Zahlwort1(string t) => Bruch.TryLies(t, out var b) ? Klein(b) : throw new FormatException($"„{t}“ ist keine Zahl.");

        MWert Lies()
        {
            var zu = s.IndexOf(']', i); if (zu < 0) throw new FormatException("Die eckige Klammer „]“ fehlt.");
            if (s[(i + 1)..zu] is var innen && innen.Split(';').All(z => z.Trim().Any(char.IsWhiteSpace) is false) && KommaZahlen().Matches(innen) is { Count: > 0 } kommas)
                TermLeser.Hinweis($"„{kommas[0].Value}“ wurde als eine Dezimalzahl gelesen. Einträge trennst du mit Leerzeichen: [{innen.Replace(',', ' ').Trim()}].");
            var zeilen = s[(i + 1)..zu].Split(';').Select(z => z.Replace(", ", " ").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Zahlwort1).ToArray()).ToList(); i = zu + 1;
            if (zeilen.Any(z => z.Length == 0)) throw new FormatException("In der Matrix ist eine Zeile leer.");
            if (zeilen.Any(z => z.Length != zeilen[0].Length)) throw new FormatException("Jede Zeile der Matrix braucht gleich viele Einträge.");
            if (zeilen.Count > MaxMatrix || zeilen[0].Length > MaxMatrix) throw new FormatException($"Matrizen gehen bis {MaxMatrix}×{MaxMatrix}.");
            var m = new Bruch[zeilen.Count, zeilen[0].Length]; for (var x = 0; x < zeilen.Count; x++) for (var y = 0; y < zeilen[0].Length; y++) m[x, y] = zeilen[x][y];
            return new(m, false);
        }
    }

    [global::System.Text.RegularExpressions.GeneratedRegex("[0-9]+,[0-9]+")] private static partial global::System.Text.RegularExpressions.Regex KommaZahlen();

    // ---------- Statistik ----------
    static bool IstDatenliste(string s) { var t = s.Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries); return t.Length >= 3 && t.All(x => Bruch.TryLies(x, out _)); }

    static Loesung Statistik(string eingabe)
    {
        var teile = eingabe.Split(eingabe.Contains(';') ? [';', '\n'] : [' ', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (teile.Length > 1000) throw new FormatException("Höchstens 1000 Werte.");
        var d = teile.Select(t => Bruch.TryLies(t, out var b) ? b : throw new FormatException($"„{t}“ ist keine Zahl. Werte mit „;“ trennen, z. B. 2; 4; 4; 5; 7,5.")).ToList();
        if (d.Count < 2) throw new FormatException("Für eine Auswertung braucht es mindestens zwei Werte, getrennt mit „;“.");
        if (d.Any(b => b.Bits > MaxMatrixBits)) throw new FormatException("Ein Wert ist zu lang (höchstens rund 300 Stellen).");
        static Bruch Plus(Bruch a, Bruch b) { Rechenzeit.Pruefe(); var r = a + b; return r.Bits <= 50_000 ? r : throw new OverflowException("Die Brüche haben zu viele verschiedene Nenner – bitte als Dezimalzahlen eingeben."); }
        var n = new Bruch(d.Count); var sortiert = d.Order().ToList(); var s = new List<Schritt>();
        string B(Bruch b) => b.IstGanz ? b.ToString() : b.Dezimal(6);
        string G(Bruch b) => (Bruch.Lies(b.Dezimal(6).Replace("≈", "").Replace('−', '-').Replace(" ", "")) == b ? "= " : "≈ ") + B(b).Replace("≈", "").Trim();
        s.Add(new Schritt("Werte der Größe nach ordnen", string.Join("; ", sortiert.Take(60).Select(B)) + (sortiert.Count > 60 ? " …" : "")));
        var summe = d.Aggregate(Bruch.Null, Plus); var m = summe / n;
        s.Add(new Schritt("Mittelwert: Summe durch Anzahl", $"x̄ = {B(summe)} : {d.Count} {G(m)}"));
        var h = d.Count / 2; var med = d.Count % 2 == 1 ? sortiert[h] : (sortiert[h - 1] + sortiert[h]) / new Bruch(2);
        s.Add(new Schritt(d.Count % 2 == 1 ? "Median: der Wert in der Mitte" : "Median: Mittel der beiden mittleren Werte", $"Median {G(med)}"));
        var gr = sortiert.GroupBy(x => x).Select(g => (g.Key, N: g.Count())).ToList(); var max = gr.Max(g => g.N); var modus = max == 1 ? "kein Wert kommt mehrfach vor" : string.Join("; ", gr.Where(g => g.N == max).Select(g => B(g.Key))) + $" (je {max}-mal)";
        s.Add(new Schritt("Modus: der häufigste Wert", modus)); s.Add(new Schritt("Spannweite: größter minus kleinster Wert", $"{B(sortiert[^1])} − {Geklammert(sortiert[0])} {G(sortiert[^1] - sortiert[0])}"));
        var q = d.Aggregate(Bruch.Null, (a, b) => Plus(a, (b - m) * (b - m))); var v1 = q / n; var v2 = q / new Bruch(d.Count - 1);
        s.Add(new Schritt("Abstände zum Mittelwert quadrieren und zusammenzählen", $"Summe der Quadrate {G(q)}"));
        string W(Bruch v) { var t = Math.Sqrt(v.AlsDouble()); return (v.Wurzel() is not null && Math.Abs(t - Math.Round(t, 6)) < 1e-12 ? "= " : "≈ ") + Zahlwort(Math.Round(t, 6)); }
        s.Add(new Schritt("Alle Werte bekannt (Grundgesamtheit): durch n teilen, dann Wurzel", $"Varianz {G(v1)}, Standardabweichung σ {W(v1)}"));
        s.Add(new Schritt("Nur eine Stichprobe: durch n − 1 teilen, dann Wurzel", $"Varianz {G(v2)}, Standardabweichung s {W(v2)}"));
        // Proben rechnen anders: Verschiebungssatz und Summe der Abweichungen
        var q2 = d.Aggregate(Bruch.Null, (a, b) => Plus(a, b * b)) - n * m * m; var ab = d.Aggregate(Bruch.Null, (a, b) => Plus(a, b - m));
        Probe[] p = [new(ab.IstNull, $"{(ab.IstNull ? "✓" : "✗")} Die Abweichungen vom Mittelwert heben sich auf: Summe {ab}"), new(q2 == q, $"{(q2 == q ? "✓" : "✗")} Verschiebungssatz: Summe der Quadrate der Werte − n·x̄² {G(q2)}")];
        return new Loesung(MatheArt.Statistik, eingabe, $"Werte auswerten (n = {d.Count})", s, $"Mittelwert {G(m)}; Median {G(med)}; σ {W(v1)}; s {W(v2)}", $"\\bar{{x}} = {TermText.Latex(new Zahl(m))}", p, "", "");
    }
}
