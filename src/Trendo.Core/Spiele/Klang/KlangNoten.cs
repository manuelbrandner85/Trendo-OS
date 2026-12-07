using Trendo.Core.Media;

namespace Trendo.Core.Spiele.Klang;

/// <summary>Noten- und Schlagzeugraster zu fertigen Schleifen. Ein Takt hat eine ganze Zahl Samples, das Ausklingen der letzten Noten läuft in den Schleifenanfang. Damit wiederholt sich jede Schleife samplegenau.</summary>
public static class KlangNoten
{
    const int R = SpielKlang.Rate;
    public static readonly (string Id, string Name)[] Instrumente = [("bass", "Bass"), ("flaeche", "Fläche"), ("zupf", "Gezupfte Saite"), ("glocke", "Glockenspiel"), ("chip", "Chip-Klang"), ("floete", "Flöte"), ("schlagzeug", "Schlagzeug")];
    public static readonly (int Ton, string Name)[] Trommeln = [(49, "Becken"), (46, "Hi-Hat offen"), (42, "Hi-Hat zu"), (45, "Tom"), (39, "Klatschen"), (38, "Snare"), (36, "Bassdrum")];

    public static string InstrumentName(string id) => Instrumente.FirstOrDefault(i => i.Id == id).Name ?? id;
    public static double Frequenz(int ton) => 440 * Math.Pow(2, (ton - 69) / 12.0);
    public static int SamplesJeTakt(KlangMusik m) => (int)Math.Round(60.0 / m.Bpm * m.Schlaege * R);
    /// <summary>Sample eines Sechzehntels; der Taktanfang ist immer genau ein Vielfaches der Taktlänge.</summary>
    public static int SampleVon(KlangMusik m, int sechzehntel) { var jt = m.Schlaege * 4; return sechzehntel / jt * SamplesJeTakt(m) + (int)Math.Round(sechzehntel % jt * (double)SamplesJeTakt(m) / jt, MidpointRounding.AwayFromZero); }

    /// <summary>Eine Spur eines Abschnitts als Stereo-Schleife, ohne Spurlautstärke.</summary>
    public static AudioBuf Schleife(KlangMusik m, KlangAbschnitt a, KlangSpur s)
    {
        var n = a.Takte * SamplesJeTakt(m); var x = new double[n]; var ende = a.Takte * m.Schlaege * 4;
        foreach (var (note, i) in a.Noten.Where(q => q.Spur == s.Id).OrderBy(q => q.Start).ThenBy(q => q.Ton).Select((q, i) => (q, i)))
        {
            var ab = SampleVon(m, note.Start); var bis = SampleVon(m, Math.Min(ende, note.Start + note.Laenge)); var t = s.Instrument == "schlagzeug" ? Trommel(note.Ton, i) : Ton(s.Instrument, Frequenz(note.Ton), Math.Max(64, bis - ab), i); var g = Math.Pow(note.Staerke / 127.0, 1.5);
            for (var j = 0; j < t.Length; j++) x[(ab + j) % n] += t[j] * g;
        }
        var w = (s.Seite / 100.0 + 1) * Math.PI / 4; double l = Math.Cos(w) * 0.5, r = Math.Sin(w) * 0.5; // gleiche Leistung links und rechts
        return new(R, [Array.ConvertAll(x, v => (float)(v * l)), Array.ConvertAll(x, v => (float)(v * r))]);
    }

    static double Blep(double t, double dt) { if (t < dt) { t /= dt; return t + t - t * t - 1; } if (t > 1 - dt) { t = (t - 1) / dt; return t * t + t + t + 1; } return 0; }
    static double Saege(double t, double dt) => 2 * t - 1 - Blep(t, dt);
    static double Puls(double t, double dt, double b) => (t < b ? 1 : -1) + Blep(t, dt) - Blep((t + 1 - b) % 1, dt);

    /// <summary>Ein Ton mit Ausklang; <paramref name="halten"/> in Samples.</summary>
    static double[] Ton(string inst, double f, int halten, int saat)
    {
        double An(int i, double s) => Math.Min(1, i / (s * R)); double Ab(int i, double s) => i < halten ? 1 : Math.Max(0, 1 - (i - halten) / (s * R)); static double K(double hz) => 1 - Math.Exp(-2 * Math.PI * Math.Min(hz, R * 0.45) / R);
        var dt = f / R; double[] y; double p = 0, p2 = 0.33, p3 = 0.71, a = 0, b = 0;
        switch (inst)
        {
            case "bass":
                y = new double[halten + (int)(0.06 * R)]; for (var i = 0; i < y.Length; i++) { p = (p + dt) % 1; var c = K(Math.Max(f * 2, 180 + 1300 * Math.Exp(-i / (0.12 * R)))); a += c * (Saege(p, dt) - a); b += c * (a - b); y[i] = (b * 0.9 + 0.45 * Math.Sin(2 * Math.PI * p)) * An(i, 0.004) * Ab(i, 0.06) * (0.6 + 0.4 * Math.Exp(-i / (0.25 * R))); }
                return y;
            case "flaeche":
                y = new double[halten + (int)(0.6 * R)]; var k = K(Math.Min(2200, f * 4)); for (var i = 0; i < y.Length; i++) { p = (p + dt) % 1; p2 = (p2 + dt * 1.0035) % 1; p3 = (p3 + dt * 0.9965) % 1; a += k * ((Saege(p, dt) + Saege(p2, dt) + Saege(p3, dt)) / 3 - a); b += k * (a - b); y[i] = b * 0.55 * An(i, 0.25) * Ab(i, 0.6); }
                return y;
            case "zupf":
            {
                // Saite nach Karplus-Strong. Die Länge der Verzögerung wird mit einem Allpass auf Bruchteile genau gestimmt; das Mittelwertfilter zählt ein halbes Sample.
                y = new double[halten + (int)(1.2 * R)]; var l = R / f - 0.5; var m = (int)Math.Floor(l - 0.1); var fr = l - m; var c = (1 - fr) / (1 + fr); var r = new Random(saat * 31 + (int)(f * 7)); var z = new double[m]; for (var i = 0; i < m; i++) { a += 0.5 * (r.NextDouble() * 2 - 1 - a); z[i] = a; }
                var mit = z.Average(); for (var i = 0; i < m; i++) z[i] -= mit; double vor = 0, ax = 0, ay = 0; var d = Math.Pow(0.001, 1 / (f * 3.0)); for (var i = 0; i < y.Length; i++) { var o = z[i % m]; var t = d * 0.5 * (o + vor); vor = o; var ap = c * t + ax - c * ay; ax = t; ay = ap; z[i % m] = ap; y[i] = o * 1.3 * Ab(i, 1.2) * An(i, 0.001); }
                return y;
            }
            case "glocke":
                y = new double[(int)(1.8 * R)]; for (var i = 0; i < y.Length; i++) { var t = i / (double)R; y[i] = (Math.Sin(2 * Math.PI * f * t) * Math.Exp(-t * 3) + 0.35 * Math.Sin(2 * Math.PI * f * 3.93 * t) * Math.Exp(-t * 8) * (f * 3.93 < R * 0.45 ? 1 : 0)) * An(i, 0.002) * Math.Min(1, (y.Length - i) / 2000.0) * 0.7; }
                return y;
            case "chip":
                y = new double[halten + (int)(0.03 * R)]; for (var i = 0; i < y.Length; i++) { p = (p + dt) % 1; y[i] = Puls(p, dt, 0.25) * 0.38 * An(i, 0.002) * Ab(i, 0.03) * (0.55 + 0.45 * Math.Exp(-i / (0.1 * R))); }
                return y;
            default:
            {
                y = new double[halten + (int)(0.12 * R)]; var r = new Random(saat + 1); var kn = K(f * 2); for (var i = 0; i < y.Length; i++) { var vib = 1 + 0.004 * Math.Sin(2 * Math.PI * 5 * i / R) * Math.Min(1, i / (0.4 * R)); p = (p + dt * vib) % 1; a += kn * (r.NextDouble() * 2 - 1 - a); y[i] = (0.6 * Math.Sin(2 * Math.PI * p) + 0.12 * Math.Sin(4 * Math.PI * p) + 0.05 * Math.Sin(6 * Math.PI * p) + a * 0.06) * An(i, 0.05) * Ab(i, 0.12); }
                return y;
            }
        }
    }

    static double[] Trommel(int ton, int saat)
    {
        var r = new Random(ton * 101 + saat % 4); double N() => r.NextDouble() * 2 - 1; double l = 0, h = 0, p = 0;
        double[] Mach(double sek, Func<double, double> f) { var y = new double[(int)(sek * R)]; for (var i = 0; i < y.Length; i++) y[i] = f(i / (double)R) * Math.Min(1, (y.Length - i) / 300.0); return y; }
        double Hoch(double k) { var v = N(); h += k * (v - h); return v - h; }
        return ton switch
        {
            36 => Mach(0.35, t => { p += 2 * Math.PI * (48 + 130 * Math.Exp(-t * 38)) / R; return Math.Sin(p) * Math.Exp(-t * 11) * Math.Min(1, t * 900); }),
            38 => Mach(0.22, t => { p += 2 * Math.PI * 190 / R; l += 0.6 * (Hoch(0.15) - l); return (0.5 * Math.Sin(p) * Math.Exp(-t * 28) + 0.9 * l * Math.Exp(-t * 19)) * Math.Min(1, t * 1500); }),
            39 => Mach(0.2, t => Hoch(0.2) * 0.8 * (t < 0.03 ? Math.Exp(-t % 0.01 * 250) : Math.Exp(-(t - 0.03) * 28))),
            45 => Mach(0.35, t => { p += 2 * Math.PI * (95 + 60 * Math.Exp(-t * 20)) / R; return Math.Sin(p) * Math.Exp(-t * 10) * 0.8 * Math.Min(1, t * 900); }),
            46 => Mach(0.35, t => Hoch(0.65) * 0.6 * Math.Exp(-t * 10)),
            49 => Mach(1.2, t => Hoch(0.5) * 0.6 * Math.Exp(-t * 3.5)),
            _ => Mach(0.07, t => Hoch(0.65) * 0.6 * Math.Exp(-t * 60)),
        };
    }

    // ---------------- MIDI ----------------

    /// <summary>MIDI-Datei als neuer Abschnitt auf der gewählten Spur. Vorhandenes bleibt unverändert. Noten rasten auf Sechzehntel ein; was hinter 8 Takten liegt, wird gezählt und weggelassen.</summary>
    public static (KlangAbschnitt Neu, int Weg) MidiEinlesen(KlangBuch b, byte[] datei, string name, string spur)
    {
        if (datei.Length > 2_000_000) throw new InvalidOperationException("Die MIDI-Datei ist größer als 2 MB."); if (b.Musik.Abschnitte.Count >= SpielKlang.MaxAbschnitte) throw new InvalidOperationException($"Höchstens {SpielKlang.MaxAbschnitte} Abschnitte.");
        PianoRoll.ImportResult e; try { e = PianoRoll.FromMidi(datei); } catch (Exception x) when (x is IndexOutOfRangeException or ArgumentException or OverflowException) { throw new InvalidOperationException("Die MIDI-Datei ist beschädigt.", x); }
        if (e.Song is not { } song) throw new InvalidOperationException(e.Warnings.Count > 0 ? e.Warnings[0] : "Keine MIDI-Datei."); if (song.Notes.Count == 0) throw new InvalidOperationException("Die MIDI-Datei enthält keine Noten.");
        var jt = b.Musik.Schlaege * 4; var alle = song.Notes.Select(n => new KlangNote { Spur = spur, Start = (int)Math.Round(n.Start / 120.0), Laenge = Math.Clamp((int)Math.Round(n.Length / 120.0), 1, 224), Ton = n.Pitch, Staerke = Math.Clamp(n.Velocity, 1, 127) }).ToList();
        var takte = Math.Clamp((alle.Max(n => n.Start) + jt) / jt, 1, 8); var ok = alle.Where(n => n.Start < takte * jt && n.Ton is >= 12 and <= 108).DistinctBy(n => (n.Start, n.Ton)).Take(SpielKlang.MaxNoten).ToList(); name = name.Trim(); if (name.Length is 0) name = "MIDI";
        var a = new KlangAbschnitt { Name = SpielKlang.FreierName(b.Musik.Abschnitte.Select(x => x.Name), name.Length > 50 ? name[..50] : name), Takte = takte, AbLage = 100, Noten = ok }; b.Musik.Abschnitte.Add(a); b.AktivAbschnitt = a.Id; return (a, alle.Count - ok.Count);
    }

    /// <summary>Alle Noten einer Spur im Abschnitt als MIDI-Datei.</summary>
    public static byte[] Midi(KlangMusik m, KlangAbschnitt a, KlangSpur s) =>
        PianoRoll.ToMidi(new(m.Bpm, m.Schlaege, [.. a.Noten.Where(n => n.Spur == s.Id).Select(n => new PianoRoll.Note(n.Ton, n.Start * 120, n.Laenge * 120, n.Staerke))], $"{a.Name} {s.Name}"));

    // ---------------- Beispiel ----------------

    /// <summary>Eigene kleine Musik in a-Moll: ruhig, unterwegs, Kampf. Vier Spuren kommen mit steigender Lage dazu.</summary>
    public static void Beispiel(KlangMusik m)
    {
        KlangSpur S(string name, string inst, int lage, double db, int seite) { var s = new KlangSpur { Name = name, Instrument = inst, AbLage = lage, PegelDb = db, Seite = seite }; m.Spuren.Add(s); return s; }
        var fl = S("Fläche", "flaeche", 0, -8, 0); var me = S("Melodie", "zupf", 20, -7, 20); var ba = S("Bass", "bass", 40, -8, 0); var sz = S("Schlagzeug", "schlagzeug", 60, -7, 0); m.Bpm = 112;
        int[][] akkorde = [[57, 60, 64], [53, 57, 60], [55, 59, 62], [57, 60, 64]]; int[] grund = [33, 29, 31, 33];
        foreach (var (name, lage, art) in new[] { ("Ruhig", 0, 0), ("Unterwegs", 35, 1), ("Kampf", 75, 2) })
        {
            var a = new KlangAbschnitt { Name = name, AbLage = lage, Takte = 4 }; m.Abschnitte.Add(a);
            for (var t = 0; t < 4; t++)
            {
                var o = t * 16; void N(KlangSpur s, int start, int laenge, int ton, int st = 96) => a.Noten.Add(new() { Spur = s.Id, Start = o + start, Laenge = laenge, Ton = ton, Staerke = st });
                foreach (var n in akkorde[t]) N(fl, 0, 16, n, art == 2 ? 70 : 90);
                foreach (var (s, i) in (art switch { 0 => new[] { 0, 6, 12 }, 1 => [0, 3, 6, 8, 11, 14], _ => [0, 2, 4, 6, 8, 10, 12, 14] }).Select((s, i) => (s, i))) N(me, s, 2, akkorde[t][(i * 2 + t) % 3] + 12, 80 + i % 2 * 20);
                foreach (var s in art == 2 ? new[] { 0, 2, 4, 6, 8, 10, 12, 14 } : [0, 6, 8, 14]) N(ba, s, 2, grund[t] + (s is 6 or 14 ? 12 : 0), 100);
                foreach (var s in art == 2 ? new[] { 0, 3, 8, 10 } : [0, 8]) N(sz, s, 1, 36, 115); N(sz, 4, 1, 38, 105); N(sz, 12, 1, 38, 105); for (var s = 0; s < 16; s += 2) N(sz, s, 1, s == 14 ? 46 : 42, s % 4 == 0 ? 80 : 55);
            }
        }
    }
}
