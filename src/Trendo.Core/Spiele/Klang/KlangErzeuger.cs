using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Trendo.Core.Business;
using Trendo.Core.Media;

namespace Trendo.Core.Spiele.Klang;

public sealed record KlangArt(string Id, string Name, double Standard, double Min, double Max, bool Schleife, bool Retro, (string Id, string Name)[] Sorten);

/// <summary>Erzeugt alle Klänge rechnerisch. Gleiche Regler und gleiche Saat ergeben dieselben Samples.
/// Schleifen sind von sich aus nahtlos: ganze Schwingungszahlen, Ereignisse laufen über das Ende in den Anfang, Rauschen wird übergeblendet, Filter und Hall laufen im Kreis.</summary>
public static class KlangErzeuger
{
    const int R = SpielKlang.Rate;

    public static readonly KlangArt[] Arten =
    [
        new("sprung", "Sprung", 0.3, 0.05, 3, false, true, []), new("muenze", "Münze", 0.35, 0.05, 3, false, true, []),
        new("treffer", "Treffer", 0.35, 0.05, 3, false, false, [("dumpf", "dumpf"), ("holz", "Holz"), ("metall", "Metall")]),
        new("schritte", "Schritt", 0.32, 0.1, 1, false, false, [("holz", "Holz"), ("stein", "Stein"), ("kies", "Kies"), ("gras", "Gras"), ("schnee", "Schnee")]),
        new("wind", "Wind", 6, 1, 30, true, false, []), new("tuer", "Tür", 1.2, 0.2, 4, false, false, [("knarren", "knarrt auf"), ("zu", "fällt zu"), ("klopfen", "Klopfen")]),
        new("motor", "Motor", 2, 0.5, 10, true, false, []), new("laser", "Schuss", 0.3, 0.05, 3, false, true, []), new("explosion", "Explosion", 1, 0.1, 4, false, true, []),
        new("powerup", "Aufwertung", 0.6, 0.05, 3, false, true, []), new("auswahl", "Menü-Klick", 0.08, 0.03, 1, false, true, []), new("glocke", "Glocke", 1.5, 0.1, 6, false, false, []),
        new("regen", "Regen", 6, 1, 30, true, false, []), new("feuer", "Feuer", 6, 1, 30, true, false, []),
    ];
    public static KlangArt Art(string id) => Arten.FirstOrDefault(a => a.Id == id) ?? throw new ArgumentException($"Klangart „{id}“ gibt es nicht.");

    static readonly ConcurrentDictionary<string, AudioBuf> Merker = new();
    static string Schluessel(KlangDef k) { var c = BizJson.Clone(k); c.Id = c.Name = c.Lizenz = c.Urheber = c.Quelle = c.Abruf = ""; return BizJson.To(c).ToJsonString(); }

    /// <summary>Fertiger Klang bei 44,1 kHz mit Lautstärke (gemerkt; nicht verändern).</summary>
    public static AudioBuf Rechnen(KlangDef k)
    {
        if (SpielKlang.KlangProblem(k) is { } p) throw new ArgumentException(p);
        var s = Schluessel(k); if (Merker.TryGetValue(s, out var da) && k.Art != "datei") return da;
        var a = k.Art == "datei" ? Aufnahme(k) : Roh(k); a = Nachbearbeiten(a, k);
        var spitze = a.Data.SelectMany(c => c).Aggregate(0f, (m, v) => Math.Max(m, Math.Abs(v))); var g = (float)(SpielKlang.Linear(k.PegelDb - 3) / Math.Max(1e-6, spitze));
        foreach (var c in a.Data) for (var i = 0; i < c.Length; i++) c[i] *= g;
        if (k.Art != "datei") { if (Merker.Count > 400) Merker.Clear(); Merker[s] = a; }
        return a;
    }

    // ---------------- Bausteine ----------------

    static double Hoch(double halbtoene) => Math.Pow(2, halbtoene / 12);
    static double Koeff(double hz) => 1 - Math.Exp(-2 * Math.PI * Math.Min(hz, R * 0.45) / R);

    /// <summary>Gedämpfte Eigenschwingungen, wie sie Holz, Metall oder eine Tür beim Anschlag zeigen.</summary>
    static void Moden(double[] x, int ab, double staerke, double p, bool kreis, params (double Hz, double Sek, double Amp)[] moden)
    {
        foreach (var (hz, sek, amp) in moden)
        {
            var n = (int)(sek * 5 * R); var w = 2 * Math.PI * hz * p / R; if (hz * p > R * 0.45) continue;
            for (var i = 0; i < n; i++) { var j = ab + i; if (j >= x.Length) { if (!kreis) break; j %= x.Length; } x[j] += Math.Sin(w * i) * Math.Exp(-i / (sek * R)) * amp * staerke * Math.Min(1, i / 30.0); }
        }
    }

    /// <summary>Kurzer Rauschstoß mit Band von/bis.</summary>
    static void Stoss(double[] x, Random r, int ab, double sek, double amp, double tief, double hoch, bool kreis = false)
    {
        var n = (int)(sek * 5 * R); double l = 0, l2 = 0, h = 0; double a = Koeff(hoch), b = Koeff(tief);
        for (var i = 0; i < n; i++)
        {
            l += a * (r.NextDouble() * 2 - 1 - l); l2 += a * (l - l2); h += b * (l2 - h); var j = ab + i; if (j >= x.Length) { if (!kreis) break; j %= x.Length; }
            if (j >= 0) x[j] += (l2 - h) * amp * Math.Exp(-i / (sek * R)) * Math.Min(1, i / 40.0);
        }
    }

    /// <summary>Gleichmäßiges Rauschen, das nahtlos im Kreis läuft (gleiche Leistung in der Überblendung).</summary>
    static double[] Rauschkreis(Random r, int n, Func<double, double> filter)
    {
        var f = Math.Min(n / 2, R / 2); var y = new double[n + f]; for (var i = 0; i < 4000; i++) filter(r.NextDouble() * 2 - 1);
        for (var i = 0; i < y.Length; i++) y[i] = filter(r.NextDouble() * 2 - 1);
        for (var i = 0; i < f; i++) { var t = (i + 0.5) / f * Math.PI / 2; y[i] = y[i] * Math.Sin(t) + y[n + i] * Math.Cos(t); }
        return y[..n];
    }
    static Func<double, double> Tief(double hz, int stufen) { var s = new double[stufen]; var a = Koeff(hz); return v => { for (var i = 0; i < s.Length; i++) { s[i] += a * (v - s[i]); v = s[i]; } return v; }; }
    static Func<double, double> Band(double tief, double hoch, int stufen) { var t = Tief(hoch, stufen); double h = 0; var b = Koeff(tief); return v => { v = t(v); h += b * (v - h); return v - h; }; }

    static AudioBuf Roh(KlangDef k)
    {
        var n = Math.Max(64, (int)Math.Round(k.Laenge * R)); var p = Hoch(k.Ton); var r = new Random(k.Saat); double W(double s) => 1 + (r.NextDouble() * 2 - 1) * s; var art = Art(k.Art);
        if (art.Retro) return Retro(k, n, p);
        var x = new double[n]; double[]? y = null;
        switch (k.Art)
        {
            case "treffer":
                var d = Math.Max(0.02, k.Laenge / 5);
                if (k.Sorte == "dumpf") { double ph = 0; for (var i = 0; i < n; i++) { var t = i / (double)R; ph += 2 * Math.PI * (55 + 120 * Math.Exp(-t * 28)) * p / R; x[i] = Math.Sin(ph) * Math.Exp(-t / d) * Math.Min(1, i / 40.0); } Stoss(x, r, 0, 0.012, 1.2 * W(0.3), 200 * p, 3200 * p); }
                else if (k.Sorte == "holz") { Moden(x, 0, 1, p, false, (320 * W(0.06), d * 0.4, 1), (805 * W(0.06), d * 0.25, 0.6), (1430 * W(0.06), d * 0.15, 0.35)); Stoss(x, r, 0, 0.006, 1.4, 500 * p, 6000 * p); }
                else { Moden(x, 0, 1, p, false, (620 * W(0.05), d, 0.7), (1710 * W(0.05), d * 0.8, 0.6), (2930 * W(0.05), d * 0.6, 0.45), (4470 * W(0.05), d * 0.4, 0.3), (6230 * W(0.05), d * 0.3, 0.2)); Stoss(x, r, 0, 0.004, 1.2, 1500 * p, 12000); }
                break;
            case "schritte":
                // Ferse, dann Ballen
                foreach (var (ab, st) in new[] { (0, 1.0), ((int)(k.Laenge * 0.28 * W(0.15) * R), 0.6 * W(0.2)) })
                    switch (k.Sorte)
                    {
                        case "holz": Moden(x, ab, st, p, false, (118 * W(0.08), 0.03, 1), (245 * W(0.08), 0.02, 0.6), (520 * W(0.1), 0.01, 0.25)); Stoss(x, r, ab, 0.005, 0.7 * st, 400 * p, 3500 * p); break;
                        case "stein": Moden(x, ab, st, p, false, (190 * W(0.1), 0.012, 0.6)); Stoss(x, r, ab, 0.007, 1.8 * st, 700 * p, 7000 * p); break;
                        case "kies": for (var i = 0; i < 26; i++) Stoss(x, r, ab + r.Next((int)(k.Laenge * 0.4 * R)), 0.002 + r.NextDouble() * 0.004, st * (0.4 + r.NextDouble()), 1200 * p, (3000 + r.NextDouble() * 6000) * p); break;
                        case "gras": Stoss(x, r, ab, 0.035, st, 900 * p, 5200 * p); for (var i = 0; i < 8; i++) Stoss(x, r, ab + r.Next((int)(0.08 * R)), 0.004, st * 0.6, 2000 * p, 7000 * p); break;
                        default: for (var i = 0; i < 60; i++) Stoss(x, r, ab + r.Next((int)(k.Laenge * 0.5 * R)), 0.003, st * 0.5 * r.NextDouble(), 500 * p, 2600 * p); Stoss(x, r, ab, 0.05, 0.5 * st, 250 * p, 1500 * p); break;
                    }
                break;
            case "tuer":
                if (k.Sorte == "knarren")
                {
                    // Haften und Gleiten: viele kleine Rucke, deren Abstand sich langsam ändert, regen das Türblatt an
                    double t = 0.01, ph = r.NextDouble() * 6; while (t < k.Laenge * 0.92) { var u = t / k.Laenge; var f = (34 + 38 * Math.Sin(Math.PI * u) + 9 * Math.Sin(u * 17 + ph)) * p; Moden(x, (int)(t * R), Math.Sin(Math.PI * Math.Min(1, u + 0.05)) * W(0.35), p, false, (430 * W(0.02), 0.008, 0.8), (1060 * W(0.02), 0.006, 0.7), (1890 * W(0.03), 0.004, 0.4)); t += W(0.12) / f; }
                }
                else if (k.Sorte == "zu") { Moden(x, 0, 1, p, false, (74 * W(0.06), 0.09, 1), (148 * W(0.06), 0.05, 0.6), (330 * W(0.06), 0.025, 0.3)); Stoss(x, r, 0, 0.015, 1.3, 150 * p, 2500 * p); var s = (int)(0.07 * R * W(0.2)); Moden(x, s, 0.35, p, false, (2300 * W(0.05), 0.008, 1), (3900 * W(0.05), 0.005, 0.6)); }
                else for (var i = 0; i < 3; i++) Moden(x, (int)(i * k.Laenge / 3.6 * R * W(0.02)), W(0.15), p, false, (210 * W(0.04), 0.02, 1), (470 * W(0.04), 0.012, 0.6), (1150 * W(0.05), 0.005, 0.3));
                break;
            case "glocke": Moden(x, 0, 1, p, false, (523.25, k.Laenge / 5, 1), (523.25 * 2.76, k.Laenge / 9, 0.45), (523.25 * 5.4, k.Laenge / 16, 0.2)); break;
            case "wind":
                // Böen: ganze Perioden je Schleife, deshalb passt auch die Lautstärke an der Naht
                y = new double[n]; double p1 = r.NextDouble() * 6.28, p2 = r.NextDouble() * 6.28; int b1 = Math.Max(1, (int)Math.Round(k.Laenge / 6)), b2 = Math.Max(2, (int)Math.Round(k.Laenge / 2.6));
                foreach (var z in new[] { x, y }) { var tief = Rauschkreis(r, n, Band(90 * p, 420 * p, 3)); var hoch = Rauschkreis(r, n, Band(350 * p, 1300 * p, 3)); for (var i = 0; i < n; i++) { var t = 2 * Math.PI * i / n; var g = 0.55 + 0.28 * Math.Sin(b1 * t + p1) + 0.17 * Math.Sin(b2 * t + p2); z[i] = tief[i] * (0.35 + 0.65 * g) + hoch[i] * g * g * 0.9; } }
                break;
            case "motor":
                // Viertakter mit vier Zylindern: ganze Zahl von Zündspielen je Schleife
                var spiele = Math.Max(1, (int)Math.Round(27 * p * k.Laenge / 4)); var zuend = spiele * 4; double[] zyl = [W(0.12), W(0.12), W(0.12), W(0.12)]; var ger = Rauschkreis(r, n, Band(200, 1800 * p, 2));
                for (var i = 0; i < n; i++) { var u = (double)i / n * zuend; var z = (int)u % 4; var f = u - Math.Floor(u); var druck = Math.Exp(-f * 5) * Math.Min(1, f * 25) * zyl[z] + Math.Exp(-5) * 0; var th = 2 * Math.PI * (double)i / n; x[i] = druck * (Math.Sin(2 * Math.PI * f * 3) + 0.5 * Math.Sin(2 * Math.PI * f * 7)) + 0.35 * Math.Sin(th * zuend) + 0.2 * Math.Sin(th * spiele * 2) + ger[i] * (0.3 + druck) * 1.2; }
                break;
            case "regen":
                y = new double[n];
                foreach (var z in new[] { x, y }) { var bett = Rauschkreis(r, n, Band(700 * p, 5200 * p, 2)); for (var i = 0; i < n; i++) z[i] = bett[i] * 0.5; for (var i = 0; i < k.Laenge * 70; i++) Stoss(z, r, r.Next(n), 0.001 + r.NextDouble() * 0.004, 0.2 + r.NextDouble() * 0.5, 900 * p, (2000 + r.NextDouble() * 5000) * p, true); }
                break;
            case "feuer":
                y = new double[n];
                foreach (var z in new[] { x, y }) { var glut = Rauschkreis(r, n, Band(60 * p, 380 * p, 2)); for (var i = 0; i < n; i++) z[i] = glut[i] * (1 + 0.25 * Math.Sin(2 * Math.PI * Math.Round(k.Laenge * 1.5) * i / n)); for (var i = 0; i < k.Laenge * 14; i++) Stoss(z, r, r.Next(n), 0.0008 + Math.Pow(r.NextDouble(), 3) * 0.006, 0.4 + Math.Pow(r.NextDouble(), 3) * 3, 900 * p, 8000 * p, true); }
                break;
        }
        if (!k.Schleife) foreach (var z in y is null ? [x] : new[] { x, y }) Aus(z, art.Schleife);
        static float[] F(double[] v) => Array.ConvertAll(v, a => (float)a);
        return new(R, y is null ? [F(x)] : [F(x), F(y)]);
    }

    /// <summary>Ende ausblenden, damit nichts knackt; Dauergeräusche ohne Schleife auch am Anfang.</summary>
    static void Aus(double[] x, bool auchAnfang)
    {
        var f = Math.Min(x.Length / 4, auchAnfang ? R / 2 : 400); for (var i = 0; i < f; i++) { x[^(i + 1)] *= i / (double)f; if (auchAnfang) x[i] *= i / (double)f; }
    }

    static AudioBuf Retro(KlangDef k, int n, double p)
    {
        var s = Sfxr.Preset(k.Art, k.Saat);
        // Hüllkurve auf die gewünschte Länge strecken (Dauer wächst mit dem Quadrat des Reglers), Tonverlauf im gleichen Maß mitziehen; Frequenz ist proportional zu Regler² + 0,001
        var alt = (s.Attack * s.Attack + s.Sustain * s.Sustain + s.Decay * s.Decay) * 100000; var f = n / Math.Max(1, alt); var q = Math.Sqrt(f);
        s = s with { Attack = s.Attack * q, Sustain = s.Sustain * q, Decay = s.Decay * q, FreqLimit = 0, FreqRamp = s.FreqRamp / Math.Cbrt(f), FreqDeltaRamp = s.FreqDeltaRamp / Math.Cbrt(f * f), ArpSpeed = s.ArpSpeed >= 1 ? 1 : Math.Clamp(1 - (1 - s.ArpSpeed) * q, 0, 0.999),
            BaseFreq = Math.Sqrt(Math.Max(0, (s.BaseFreq * s.BaseFreq + 0.001) * p - 0.001)) };
        var y = Sfxr.Render(s, 10).Data[0]; var x = new float[n]; Array.Copy(y, x, Math.Min(n, y.Length)); double g = 0; for (var i = 0; i < n; i++) { g += 0.0029 * (x[i] - g); x[i] -= (float)g; } // ungleiche Pulse haben einen Gleichanteil: Hochpass bei 20 Hz
        var aus = Math.Min(200, n / 4); for (var i = 0; i < aus; i++) x[^(i + 1)] *= i / (float)aus;
        return new(R, [x]);
    }

    // ---------------- Regler ----------------

    static AudioBuf Nachbearbeiten(AudioBuf a, KlangDef k)
    {
        if (k.Hell == 50 && k.Hart == 0 && k.Hall == 0) return a;
        var n = a.Length; var schwanz = k.Schleife ? 0 : (int)(k.Hall / 100 * 1.6 * R); var runden = k.Schleife ? 1 + (int)Math.Ceiling(2.0 * R / n) : 1; var db = (k.Hell - 50) / 50 * 14; double gt = SpielKlang.Linear(-db / 2), gh = SpielKlang.Linear(db / 2), d = 1 + k.Hart / 100 * 11, td = Math.Tanh(d);
        var erg = a.Data.Select((c, kanal) =>
        {
            var y = new float[n + schwanz]; var sp = Math.Max(1e-6, c.Max(v => Math.Abs(v))); double lo = 0; var ko = Koeff(1200); var hall = k.Hall > 0 ? new Hallraum(kanal) : null; var nass = k.Hall / 100 * 0.6;
            // Schleifen laufen mehrmals durch, behalten wird die letzte Runde: Filter und Hall sind dann eingeschwungen und die Naht stimmt
            for (var run = 0; run < runden; run++)
                for (var i = 0; i < n + schwanz; i++)
                {
                    double v = i < n ? c[i] / sp : 0; if (k.Hart > 0) v = Math.Tanh(v * d) / td; lo += ko * (v - lo); v = lo * gt + (v - lo) * gh;
                    if (hall is not null) v = v * (1 - nass * 0.4) + hall.Weiter(v) * nass; y[i] = (float)v;
                }
            for (var i = 0; schwanz > 0 && i < Math.Min(2000, y.Length); i++) y[^(i + 1)] *= i / 2000f;
            return y;
        }).ToArray();
        return new(R, erg);
    }

    /// <summary>Hall nach Schroeder: vier Kammfilter, zwei Allpässe.</summary>
    sealed class Hallraum(int kanal)
    {
        readonly double[][] _k = [.. new[] { 1557, 1617, 1491, 1422 }.Select(l => new double[l + kanal * 23])], _a = [new double[225 + kanal * 23], new double[556 + kanal * 23]]; readonly double[] _d = new double[4]; long _i;
        public double Weiter(double v)
        {
            double s = 0; for (var j = 0; j < 4; j++) { var b = _k[j]; var p = (int)(_i % b.Length); var o = b[p]; _d[j] += 0.7 * (o - _d[j]); b[p] = v + _d[j] * 0.78; s += o; }
            s *= 0.4; foreach (var b in _a) { var p = (int)(_i % b.Length); var o = b[p]; var e = s + o * 0.5; b[p] = e; s = o - e * 0.5; }
            _i++; return s;
        }
    }

    // ---------------- Aufnahmen ----------------

    public const long MaxDatei = 100_000_000; public const double MaxSekunden = 600;
    static readonly string[] Endungen = [".wav", ".mp3", ".ogg", ".flac"];
    public static IReadOnlyList<string> AufnahmeEndungen => Endungen;
    public static string Pruefsumme(byte[] b) => Convert.ToHexStringLower(SHA256.HashData(b));

    /// <summary>Tondatei prüfen und als Klang anlegen. <paramref name="datei"/> muss WAV oder MP3 sein (andere Formate wandelt die App vorher um).</summary>
    /// <param name="geprueft">Ergebnis von <see cref="Pruefen"/>, wenn die Datei schon im Hintergrund gelesen wurde.</param>
    public static KlangDef AusDatei(KlangBuch b, string datei, string name, (string Sha, double Laenge)? geprueft = null)
    {
        var (sha, laenge) = geprueft ?? Pruefen(datei);
        if (b.Klaenge.Count >= SpielKlang.MaxKlaenge) throw new InvalidOperationException($"Höchstens {SpielKlang.MaxKlaenge} Klänge."); name = name.Trim(); if (name.Length is 0) name = "Aufnahme"; if (name.Length > 50) name = name[..50];
        var k = new KlangDef { Art = "datei", Name = SpielKlang.FreierName(b.Klaenge.Select(x => x.Name), name), Datei = Path.GetFullPath(datei), Sha = sha, Laenge = laenge }; b.Klaenge.Add(k); b.AktivKlang = k.Id; return k;
    }

    /// <summary>Liest die Datei ganz und nennt Prüfsumme und Länge in Sekunden.</summary>
    public static (string Sha, double Laenge) Pruefen(string datei) { var bytes = Laden(datei); var a = Lies(datei, bytes); return a.Length < 64 ? throw new InvalidOperationException("Die Tondatei ist leer.") : (Pruefsumme(bytes), Math.Round(a.Seconds, 3)); }

    static byte[] Laden(string datei)
    {
        if (SichererPfad.LokalesBild(datei, [".wav", ".mp3"]) is not { } voll) throw new InvalidOperationException("Diese Tondatei öffnet Trendo nicht. Erlaubt sind WAV und MP3 auf diesem PC.");
        var fi = new FileInfo(voll); if (!fi.Exists) throw new InvalidOperationException($"„{fi.Name}“ fehlt. Leg die Datei zurück oder lies sie neu ein."); if (fi.Length > MaxDatei) throw new InvalidOperationException($"„{fi.Name}“ ist größer als 100 MB.");
        return File.ReadAllBytes(voll);
    }

    static AudioBuf Lies(string datei, byte[] bytes)
    {
        AudioBuf a;
        try { a = Path.GetExtension(datei).Equals(".wav", StringComparison.OrdinalIgnoreCase) ? AudioFile.ReadWav(bytes) : Mp3(bytes); }
        catch (Exception e) when (e is InvalidDataException or InvalidOperationException or IOException or ArgumentException or IndexOutOfRangeException or OverflowException or NotSupportedException or NullReferenceException or OutOfMemoryException) { throw new InvalidOperationException($"„{Path.GetFileName(datei)}“ ist keine lesbare Tondatei.", e); }
        if (a.Rate is < 4000 or > 384000 || a.Channels is < 1 or > 8) throw new InvalidOperationException("Abtastrate oder Kanalzahl der Datei passt nicht."); if (a.Seconds > MaxSekunden) throw new InvalidOperationException("Die Aufnahme ist länger als 10 Minuten.");
        foreach (var c in a.Data) for (var i = 0; i < c.Length; i++) if (!float.IsFinite(c[i])) c[i] = 0; else c[i] = Math.Clamp(c[i], -4, 4);
        return a;
    }

    /// <summary>MP3 aus dem Speicher: Eine kaputte Datei bleibt so nie gesperrt.</summary>
    static AudioBuf Mp3(byte[] bytes)
    {
        using var f = new NLayer.MpegFile(new MemoryStream(bytes)); var k = f.Channels; if (k is < 1 or > 2) throw new InvalidDataException("Kanäle"); var alle = new List<float>(); var buf = new float[k * 4096]; int n; while ((n = f.ReadSamples(buf, 0, buf.Length)) > 0) { if (alle.Count > MaxSekunden * f.SampleRate * k + buf.Length) break; alle.AddRange(buf.AsSpan(0, n)); }
        var d = Enumerable.Range(0, k).Select(_ => new float[alle.Count / k]).ToArray(); for (var i = 0; i < d[0].Length; i++) for (var c = 0; c < k; c++) d[c][i] = alle[i * k + c]; return new(f.SampleRate, d);
    }

    static AudioBuf Aufnahme(KlangDef k)
    {
        var bytes = Laden(k.Datei); if (Pruefsumme(bytes) != k.Sha) throw new InvalidOperationException($"„{Path.GetFileName(k.Datei)}“ wurde verändert. Lies die Datei neu ein, damit Lizenz und Klang zusammenpassen.");
        var q = Lies(k.Datei, bytes); var kan = Math.Min(2, q.Channels); int von = (int)(k.Von * q.Rate), bis = k.Bis > 0 ? Math.Min(q.Length, (int)(k.Bis * q.Rate)) : q.Length; if (bis - von < 64) throw new InvalidOperationException("Der Ausschnitt ist zu kurz oder liegt hinter dem Ende der Aufnahme.");
        var schritt = q.Rate / (double)R * Hoch(k.Ton); var n = (int)Math.Round((bis - von) / schritt); if (n < 64) throw new InvalidOperationException("Der Ausschnitt ist zu kurz.");
        var erg = q.Data[..kan].Select(c => Umtasten(c, von, bis, schritt, n)).ToArray();
        if (k.Schleife) erg = [.. erg.Select(c => Naht(c, (int)(k.Naht / 1000 * R)))]; else foreach (var c in erg) for (var i = 0; i < 64; i++) c[^(i + 1)] *= i / 64f;
        return new(R, erg);
    }

    /// <summary>Umtasten mit gefenstertem Sinc (32 Stützstellen); beim Verkleinern wird die Grenzfrequenz mitgezogen.</summary>
    public static float[] Umtasten(float[] c, int von, int bis, double schritt, int n)
    {
        if (schritt == 1) return c[von..(von + n)];
        var y = new float[n]; var g = Math.Min(1, 1 / schritt) * 0.97; var h = (int)Math.Ceiling(16 / g);
        Parallel.For(0, (n + 4095) / 4096, t =>
        {
            for (var i = t * 4096; i < Math.Min(n, (t + 1) * 4096); i++)
            {
                var x = von + i * schritt; var m = (int)x; double s = 0, w = 0;
                for (var j = m - h + 1; j <= m + h; j++) { var d = (j - x) * g; var f = (Math.Abs(d) < 1e-9 ? 1 : Math.Sin(Math.PI * d) / (Math.PI * d)) * 0.5 * (1 + Math.Cos(Math.PI * (j - x) / (h + 1))); w += f; if (j >= von && j < bis) s += c[j] * f; }
                y[i] = (float)(s / w);
            }
        });
        return y;
    }

    /// <summary>Nahtlose Schleife: Das Ende wird in den Anfang geblendet und dann abgeschnitten. Das letzte Sample geht dadurch ohne Sprung in das erste über.</summary>
    public static float[] Naht(float[] c, int f)
    {
        f = Math.Min(f, c.Length / 2); if (f < 2) return c; var n = c.Length - f; var y = c[..n]; for (var i = 0; i < f; i++) { var t = (i + 0.5) / f; y[i] = (float)(c[i] * t + c[n + i] * (1 - t)); } return y;
    }

    // ---------------- Messen ----------------

    /// <summary>Lautheit, wie sie der Motor abspielt (Mono liegt gleich laut auf beiden Seiten). Unter 400 ms wird mit Stille auf ein Messfenster aufgefüllt.</summary>
    public static (double Lufs, double Spitze, bool Kurz) Messen(AudioBuf a)
    {
        var kurz = a.Length < (int)(0.4 * a.Rate); var min = (int)(0.4 * a.Rate); var d = a.Channels == 1 ? [a.Data[0], a.Data[0]] : a.Data; if (kurz) d = [.. d.Select(c => { var y = new float[min]; c.CopyTo(y, 0); return y; })];
        var b = new AudioBuf(a.Rate, d); return (AudioDsp.Lufs(b), AudioQa.TruePeak(b), kurz);
    }

    /// <summary>Pegel so setzen, dass der Klang das Ziel trifft. Die Spitze bleibt unter −1 dBTP; reicht der Platz nicht, sagt der Rückgabewert, wie viel fehlt.</summary>
    public static double Angleichen(KlangDef k, double ziel)
    {
        var (l, sp, _) = Messen(Rechnen(k)); if (double.IsInfinity(l)) throw new InvalidOperationException($"„{k.Name}“ ist zu leise zum Messen.");
        var soll = ziel - l; var darf = -1.05 - sp; var g = Math.Min(soll, darf); k.PegelDb = Math.Round(Math.Clamp(k.PegelDb + g, -60, 24), 2); return Math.Max(0, Math.Round(soll - g, 2));
    }
}
