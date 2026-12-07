using Trendo.Core.Wissen;
using Trendo.Core.PromptAction;
using Trendo.Core.Arch;
using Trendo.Core;
using Microsoft.VisualBasic.FileIO;
using System.Xml.Linq;
using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Media;
using Trendo.Core.Spiele.Klang;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0824c „Spiel-Sound &amp; Musik“ (STUDIO-GAMEAUDIO-01). Klänge werden als Samples gemessen, nie abgespielt. Sollwerte sind von Hand oder aus der Norm gerechnet.</summary>
public sealed class T0824c_Klang
{
    const int R = 44100;
    static float Spitze(AudioBuf a) => a.Data.SelectMany(c => c).Max(v => Math.Abs(v));
    static AudioBuf Sinus(double hz, double db, double sek, int rate = R, int kan = 2) { var a = AudioBuf.Silence(sek, rate, kan); foreach (var c in a.Data) for (var i = 0; i < c.Length; i++) c[i] = (float)(Math.Pow(10, db / 20) * Math.Sin(2 * Math.PI * hz * i / rate)); return a; }

    /// <summary>Stärke einer Frequenz (Goertzel mit Hann-Fenster), unabhängig vom Programmcode.</summary>
    static double Staerke(float[] x, int ab, int n, double hz, int rate = R) { double c = 0, s = 0; for (var i = 0; i < n; i++) { var w = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / n); c += x[ab + i] * w * Math.Cos(2 * Math.PI * hz * i / rate); s += x[ab + i] * w * Math.Sin(2 * Math.PI * hz * i / rate); } return Math.Sqrt(c * c + s * s) * 4 / n; }
    static double Grundton(float[] x, int ab, int n, double von, double bis) { double best = 0, f = 0; for (var h = von; h <= bis; h *= 1.0005) { var s = Staerke(x, ab, n, h); if (s > best) (best, f) = (s, h); } return f; }
    static double Schwerpunkt(float[] x) { var n = 1; while (n * 2 <= x.Length) n *= 2; n = Math.Min(n, 16384); double[] re = new double[n], im = new double[n]; for (var i = 0; i < n; i++) re[i] = x[i]; AudioDsp.Fft(re, im); double a = 0, b = 0; for (var i = 1; i < n / 2; i++) { var p = re[i] * re[i] + im[i] * im[i]; a += p * i; b += p; } return a / b * R / n; }
    static double Cent(double a, double b) => 1200 * Math.Log2(a / b);

    // ---------------- Erzeuger ----------------

    public static TheoryData<string, string> AlleArten() { var d = new TheoryData<string, string>(); foreach (var a in KlangErzeuger.Arten) foreach (var s in a.Sorten.Length == 0 ? [""] : a.Sorten.Select(x => x.Id)) d.Add(a.Id, s); return d; }

    [Theory(DisplayName = "T-0824c KLANG Erzeuger: jede Art hat genau die verlangte Länge, Spitze −3 dBFS, kein Gleichanteil und kein Knacken am Ende; gleiche Saat gleiche Samples, andere Saat anderer Klang"), MemberData(nameof(AlleArten))]
    public void Erzeuger(string art, string sorte)
    {
        var b = new KlangBuch(); var k = SpielKlang.NeuerKlang(b, art, sorte, 11); var a = KlangErzeuger.Rechnen(k);
        Assert.Equal((int)Math.Round(k.Laenge * R), a.Length); Assert.InRange(Spitze(a), 0.7070f, 0.7090f); // 10^(−3/20) = 0,7079
        Assert.All(a.Data, c => { Assert.All(c, v => Assert.True(float.IsFinite(v))); Assert.InRange(Math.Abs(c.Average()), 0, 0.06); if (!k.Schleife) Assert.InRange(Math.Abs(c[^1]), 0, 0.01); });
        var gleich = BizJson.Clone(k); gleich.PegelDb = -0.0001; var g = KlangErzeuger.Rechnen(gleich); Assert.True(a.Data[0].Zip(g.Data[0]).All(p => Math.Abs(p.First - p.Second) < 1e-3)); // anderer Schlüssel, also neu gerechnet
        if (art != "glocke") { gleich.Saat = 12; Assert.False(a.Data[0].SequenceEqual(KlangErzeuger.Rechnen(gleich).Data[0])); }
    }

    [Fact(DisplayName = "T-0824c KLANG Regler: 12 Halbtöne verdoppeln die Frequenz (Glocke 523,25 → 1046,5 Hz), dunkel/hell verschiebt den Schwerpunkt, Hall verlängert um 1,6 s je 100 %, Härte macht lauter bei gleicher Spitze")]
    public void Regler()
    {
        var k = new KlangDef { Art = "glocke", Laenge = 1.5 }; double F(double ton) { var c = BizJson.Clone(k); c.Ton = ton; return Grundton(KlangErzeuger.Rechnen(c).Data[0], 2000, 16384, 400, 1300); }
        Assert.InRange(Math.Abs(Cent(F(0), 523.25)), 0, 5); Assert.InRange(Math.Abs(Cent(F(12), 1046.5)), 0, 5); Assert.InRange(Math.Abs(Cent(F(-2), 466.16)), 0, 5);
        var s = new KlangDef { Art = "schritte", Sorte = "kies", Laenge = 0.4 }; double H(double hell) { var c = BizJson.Clone(s); c.Hell = hell; return Schwerpunkt(KlangErzeuger.Rechnen(c).Data[0]); } Assert.True(H(0) < H(50) * 0.8 && H(50) < H(100), $"{H(0)} {H(50)} {H(100)}");
        s.Hall = 50; Assert.Equal((int)(0.4 * R) + (int)(0.8 * R), KlangErzeuger.Rechnen(s).Length);
        var m = KlangErzeuger.Messen(KlangErzeuger.Rechnen(k)).Lufs; k.Hart = 80; Assert.True(KlangErzeuger.Messen(KlangErzeuger.Rechnen(k)).Lufs > m + 2);
    }

    [Theory(DisplayName = "T-0824c KLANG Schleifen: Wind, Regen, Feuer und Motor laufen ohne Sprung ins eigene Ende, auch mit Hall, Helligkeit und Härte")]
    [InlineData("wind", 0)] [InlineData("regen", 0)] [InlineData("feuer", 0)] [InlineData("motor", 0)] [InlineData("wind", 60)] [InlineData("motor", 60)]
    public void Schleifen(string art, double regler)
    {
        var k = SpielKlang.NeuerKlang(new(), art, null, 5); (k.Hall, k.Hart, k.Hell) = (regler, regler, 50 + regler / 2);
        foreach (var c in KlangErzeuger.Rechnen(k).Data)
        {
            // Sprung an der Naht gegen alle Sprünge im Klang; dazu der zweite Unterschied (Knick)
            var n = c.Length; double D(int i) => Math.Abs(c[(i + 1) % n] - c[i % n]); double K(int i) => Math.Abs(c[(i + 2) % n] - 2 * c[(i + 1) % n] + c[i % n]); var d = Enumerable.Range(0, n - 1).Select(D).Order().ToArray(); var kn = Enumerable.Range(0, n - 2).Select(K).Order().ToArray();
            Assert.True(D(n - 1) <= d[(int)(n * 0.9995)] * 1.05, $"{art}: Sprung {D(n - 1)}"); Assert.True(Math.Max(K(n - 1), K(n - 2)) <= kn[(int)(n * 0.9995)] * 1.05, $"{art}: Knick");
        }
    }

    [Fact(DisplayName = "T-0824c KLANG Varianten: gleiche Saat gibt dieselben vier Geschwister, alle in den Grenzen (±1,5 Halbtöne, ±12 % Länge); Aufnahmen und zu viele werden abgelehnt")]
    public void Varianten()
    {
        List<KlangDef> V(int saat) { var b = new KlangBuch(); return SpielKlang.Varianten(b, SpielKlang.NeuerKlang(b, "schritte", "stein", 1), 4, saat); } string T(KlangDef k) { k.Id = ""; return BizJson.To(k).ToJsonString(); }
        Assert.Equal(V(3).Select(T), V(3).Select(T)); Assert.NotEqual(V(3).Select(T), V(4).Select(T)); Assert.All(V(9), k => { Assert.InRange(k.Ton, -1.5, 1.5); Assert.InRange(k.Laenge, 0.32 * 0.879, 0.32 * 1.121); }); Assert.Equal(4, V(3).Select(k => k.Name).Distinct().Count());
        Assert.Throws<ArgumentException>(() => SpielKlang.Varianten(new(), new(), 17, 1)); Assert.Throws<InvalidOperationException>(() => SpielKlang.Varianten(new(), new() { Art = "datei" }, 2, 1));
    }

    // ---------------- Lautheit ----------------

    [Theory(DisplayName = "T-0824c KLANG Lautheit nach EBU R128: 1-kHz-Stereo-Sinus mit −23 dBFS misst −23,0 LUFS, −33 dBFS misst −33,0 (Prüfton nach ITU-R BS.2217), auch bei 44,1 kHz")]
    [InlineData(-23, 48000)] [InlineData(-33, 48000)] [InlineData(-23, 44100)] [InlineData(-18, 44100)]
    public void Lautheit(double db, int rate) { var (l, sp, kurz) = KlangErzeuger.Messen(Sinus(1000, db, 5, rate)); Assert.InRange(l, db - 0.1, db + 0.1); Assert.InRange(sp, db - 0.1, db + 0.1); Assert.False(kurz); }

    [Fact(DisplayName = "T-0824c KLANG Angleichen: Wind, Motor und Glocke treffen das Ziel auf 0,1 LU; ein kurzer Klick bleibt unter −1 dBTP und meldet, wie viel fehlt")]
    public void Angleichen()
    {
        foreach (var art in new[] { "wind", "motor", "glocke" }) { var k = SpielKlang.NeuerKlang(new(), art); Assert.Equal(0, KlangErzeuger.Angleichen(k, -23)); Assert.InRange(KlangErzeuger.Messen(KlangErzeuger.Rechnen(k)).Lufs, -23.1, -22.9); }
        var c = SpielKlang.NeuerKlang(new(), "treffer", "metall"); c.Laenge = 0.06; var fehlt = KlangErzeuger.Angleichen(c, -8); var m = KlangErzeuger.Messen(KlangErzeuger.Rechnen(c)); Assert.True(fehlt > 1 && m.Kurz); Assert.InRange(m.Spitze, -1.2, -1.0); Assert.InRange(m.Lufs + fehlt, -8.1, -7.9);
    }

    // ---------------- Musik ----------------

    [Fact(DisplayName = "T-0824c MUSIK Taktlänge: 120 Schläge, 4/4 → 88200 Samples; 100, 3/4 → 79380; 7. Sechzehntel bei 120 → 33075; 110 gerundet → 96218")]
    public void Takt()
    {
        int T(int bpm, int s) => KlangNoten.SamplesJeTakt(new() { Bpm = bpm, Schlaege = s }); Assert.Equal((88200, 79380, 96218), (T(120, 4), T(100, 3), T(110, 4))); // 60/110·4·44100 = 96218,18
        var m = new KlangMusik { Bpm = 120 }; Assert.Equal((33075, 88200, 2 * 88200 + 5513), (KlangNoten.SampleVon(m, 6), KlangNoten.SampleVon(m, 16), KlangNoten.SampleVon(m, 33))); // 5512,5 aufgerundet
    }

    [Theory(DisplayName = "T-0824c MUSIK Stimmung: jedes Instrument trifft a (440 Hz) und c′ (261,63 Hz) auf 6 Cent genau")]
    [InlineData("bass")] [InlineData("flaeche")] [InlineData("zupf")] [InlineData("glocke")] [InlineData("chip")] [InlineData("floete")]
    public void Stimmung(string inst)
    {
        foreach (var (ton, hz) in new[] { (69, 440.0), (60, 261.6256) })
        {
            var m = new KlangMusik { Bpm = 120, Spuren = [new() { Id = "s", Instrument = inst }], Abschnitte = [new() { Id = "a", Takte = 2, Noten = [new() { Spur = "s", Ton = ton, Laenge = 14 }] }] }; var x = KlangNoten.Schleife(m, m.Abschnitte[0], m.Spuren[0]); Assert.Equal(176400, x.Length);
            Assert.InRange(Math.Abs(Cent(Grundton(x.Data[0], 6000, 32768, hz * 0.94, hz * 1.06), hz)), 0, 6);
        }
    }

    [Fact(DisplayName = "T-0824c MUSIK Ausklang: eine Note auf dem letzten Sechzehntel klingt im Schleifenanfang weiter, die Summe der Energie bleibt erhalten und die Naht knackt nicht")]
    public void Ausklang()
    {
        KlangMusik M(int start) => new() { Bpm = 120, Spuren = [new() { Id = "s", Instrument = "glocke" }], Abschnitte = [new() { Id = "a", Takte = 1, Noten = [new() { Spur = "s", Ton = 72, Start = start }] }] };
        float[] X(int s) { var m = M(s); return KlangNoten.Schleife(m, m.Abschnitte[0], m.Spuren[0]).Data[0]; } var a = X(0); var b = X(15); var off = KlangNoten.SampleVon(M(0), 15); Assert.True(b.Take(4000).Max(Math.Abs) > 0.1); for (var i = 0; i < a.Length; i += 97) Assert.Equal(a[i], b[(i + off) % a.Length], 4);
    }

    static KlangBuch Test(string wechsel = "takt")
    {
        // ruhig: c″ (523,25 Hz), kampf: c‴ (1046,5 Hz); Schlagzeug ab Lage 60
        var b = new KlangBuch { Dauer = 8, Musik = new() { Bpm = 120, Wechsel = wechsel, Spuren = [new() { Id = "m", Instrument = "floete", PegelDb = 0 }, new() { Id = "d", Name = "Trommel", Instrument = "schlagzeug", AbLage = 60 }], Abschnitte = [new() { Id = "r", Name = "Ruhig", Takte = 2 }, new() { Id = "k", Name = "Kampf", Takte = 1, AbLage = 50 }] } };
        b.Musik.Abschnitte[0].Noten = [new() { Spur = "m", Ton = 72, Laenge = 32 }]; b.Musik.Abschnitte[1].Noten = [new() { Spur = "m", Ton = 84, Laenge = 16 }, new() { Spur = "d", Ton = 36 }]; b.Ablauf = [new() { Zeit = 2.7, Art = "lage", Lage = 80 }]; return SpielKlang.Lesen(SpielKlang.Json(b));
    }

    [Theory(DisplayName = "T-0824c MUSIK Wechsel: Lage steigt bei 2,7 s → bei 120 Schlägen wechselt der nächste Schlag bei 3,0 s, der nächste Takt bei 4,0 s, das Abschnittsende (2 Takte) bei 4,0 s; genau auf das Sample, auch im Ton messbar")]
    [InlineData("schlag", 132300)] [InlineData("takt", 176400)] [InlineData("ende", 176400)]
    public void Wechsel(string art, long sample)
    {
        var e = KlangMotor.Probelauf(Test(art)); Assert.Equal(sample, e.Protokoll.Single(p => p.Art == "musik" && p.Text.StartsWith("Wechsel", StringComparison.Ordinal)).Sample); Assert.Equal(sample, e.Protokoll.Single(p => p.Art == "spur").Sample);
        var x = e.Ton.Data[0]; Assert.True(Staerke(x, (int)sample - 9000, 8192, 523.25) > 4 * Staerke(x, (int)sample - 9000, 8192, 1046.5)); Assert.True(Staerke(x, (int)sample + 6000, 8192, 1046.5) > 10 * Staerke(x, (int)sample + 6000, 8192, 523.25));
    }

    [Fact(DisplayName = "T-0824c MUSIK Wechsel am Ende: Lage steigt bei 0,5 s → Takt wechselt bei 2 s, Ende erst bei 4 s; Rückkehr bei sinkender Lage")]
    public void WechselEnde()
    {
        long W(string a, double z) { var b = Test(a); b.Ablauf[0].Zeit = z; return KlangMotor.Probelauf(b).Protokoll.First(p => p.Text.StartsWith("Wechsel", StringComparison.Ordinal)).Sample; } Assert.Equal((88200L, 176400L), (W("takt", 0.5), W("ende", 0.5)));
        var c = Test(); c.Ablauf.Add(new() { Zeit = 5, Art = "lage", Lage = 0 }); Assert.Equal([176400L, 264600L], KlangMotor.Probelauf(c).Protokoll.Where(p => p.Text.StartsWith("Wechsel", StringComparison.Ordinal)).Select(p => p.Sample));
    }

    [Fact(DisplayName = "T-0824c MUSIK MIDI: hin und zurück gleich; Einlesen legt einen neuen Abschnitt an und lässt alles andere stehen; kaputte, leere und zu große Dateien werden abgelehnt")]
    public void Midi()
    {
        var b = SpielKlang.BeispielBuch(); var a = b.Musik.Abschnitte[1]; var s = b.Musik.Spuren[1]; var midi = KlangNoten.Midi(b.Musik, a, s); var vorher = BizJson.To(a).ToJsonString(); var (n, weg) = KlangNoten.MidiEinlesen(b, midi, "Neu", s.Id);
        string[] T(KlangAbschnitt x) => [.. x.Noten.Where(q => q.Spur == s.Id).OrderBy(q => q.Start).ThenBy(q => q.Ton).Select(q => $"{q.Start} {q.Laenge} {q.Ton} {q.Staerke}")]; Assert.Equal(T(a), T(n)); Assert.Equal(0, weg); Assert.Equal(4, n.Takte); Assert.Equal(vorher, BizJson.To(a).ToJsonString()); Assert.Null(SpielKlang.Problem(b));
        foreach (var kaputt in new[] { [], midi[..10], Encoding.ASCII.GetBytes("MThd zu kurz"), new byte[2_000_001] }) Assert.Throws<InvalidOperationException>(() => KlangNoten.MidiEinlesen(b, kaputt, "x", s.Id));
        for (var i = 15; i < midi.Length; i += 7) { var k = (byte[])midi.Clone(); k[i] ^= 0xFF; var c = BizJson.Clone(b); try { KlangNoten.MidiEinlesen(c, k, "x", s.Id); Assert.Null(SpielKlang.Problem(c)); } catch (InvalidOperationException) { } }
    }

    // ---------------- Ereignisse und Mischpult ----------------

    static KlangBuch Ein(Action<KlangBuch, KlangEreignis>? f = null, int klaenge = 1, double laenge = 2)
    {
        var b = new KlangBuch { Dauer = 6 }; var ids = Enumerable.Range(1, klaenge).Select(i => { var k = SpielKlang.NeuerKlang(b, "glocke", null, i); k.Laenge = laenge; return k.Id; }).ToList(); var e = SpielKlang.NeuesEreignis(b, "Test", "effekte", ids); f?.Invoke(b, e); return SpielKlang.Lesen(SpielKlang.Json(b));
    }

    [Fact(DisplayName = "T-0824c EREIGNIS Zufall: 4000 Auslösungen halten die Grenzen, Gewicht 3:1 gibt rund 75 %, „nie zweimal“ gilt immer, gleiche Saat gleiche Folge")]
    public void Zufall()
    {
        string[] Lauf(int saat, bool nicht, params int[] gew) { var b = Ein((_, e) => { (e.TonVon, e.TonBis, e.LautVon, e.LautBis, e.NichtZweimal, e.Hoechstens) = (-2, 3, -6, -1, nicht, 1); for (var i = 0; i < gew.Length; i++) e.Varianten[i].Gewicht = gew[i]; }, gew.Length); var m = new KlangMotor(b, saat, false); for (var i = 0; i < 4000; i++) m.Start(b.Ereignisse[0].Id); return [.. m.Protokoll.Where(p => p.Art == "start").Select(p => p.Text)]; }
        var a = Lauf(1, false, 3, 1); Assert.Equal(a, Lauf(1, false, 3, 1)); Assert.NotEqual(a, Lauf(2, false, 3, 1)); Assert.InRange(a.Count(t => t.Contains(": Glocke,")) / (double)a.Length, 0.72, 0.78); // Streuung ±0,7 %
        Assert.All(a, t => { var z = t.Replace('−', '-').Split(", "); double V(string s) => double.Parse(s.Split(' ')[0].Replace(',', '.').TrimStart('+'), System.Globalization.CultureInfo.InvariantCulture); Assert.InRange(V(z[1]), -2, 3); Assert.InRange(V(z[2]), -6, -1); });
        var n = Lauf(1, true, 1, 1, 1).Select(t => t.Split(", ")[0]).ToArray(); Assert.All(n.Zip(n.Skip(1)), p => Assert.NotEqual(p.First, p.Second));
    }

    [Fact(DisplayName = "T-0824c EREIGNIS Grenzen: höchstens 2 gleichzeitig (ältester, leisester, keiner), Mindestabstand, Wichtigkeit gewinnt bei vollen Stimmen")]
    public void Grenzen()
    {
        KlangMotor Drei(string voll) { var b = Ein((_, e) => (e.Hoechstens, e.WennVoll, e.LautVon) = (2, voll, -20)); var m = new KlangMotor(b, 4, false); var id = b.Ereignisse[0].Id; var buf = new float[2000]; for (var i = 0; i < 3; i++) { m.Start(id); m.Read(buf, 0, 2000); } return m; }
        foreach (var v in new[] { "aeltester", "leisester" }) { var m = Drei(v); Assert.Equal(2, m.AktiveStimmen); Assert.Single(m.Protokoll, p => p.Art == "ersetzt"); Assert.Equal(3, m.Protokoll.Count(p => p.Art == "start")); }
        var k = Drei("keiner"); Assert.Equal(2, k.Protokoll.Count(p => p.Art == "start")); Assert.Single(k.Protokoll, p => p.Art == "voll");
        var ab = Ein((_, e) => e.Abstand = 0.1); var s = new KlangMotor(ab, 1, false); Assert.True(s.Start(ab.Ereignisse[0].Id)); s.Read(new float[4409 * 2], 0, 4409 * 2); Assert.False(s.Start(ab.Ereignisse[0].Id)); s.Read(new float[2], 0, 2); Assert.True(s.Start(ab.Ereignisse[0].Id)); // 0,1 s = 4410 Samples
        var w = Ein((b, e) => { b.Stimmen = 4; (e.Hoechstens, e.Prioritaet) = (8, 3); SpielKlang.NeuesEreignis(b, "Wichtig", "sprache", [b.Klaenge[0].Id]).Prioritaet = 5; SpielKlang.NeuesEreignis(b, "Egal", "effekte", [b.Klaenge[0].Id]).Prioritaet = 1; });
        var x = new KlangMotor(w, 1, false); for (var i = 0; i < 4; i++) Assert.True(x.Start(w.Ereignisse[0].Id)); Assert.False(x.Start(w.Ereignisse[2].Id)); Assert.True(x.Start(w.Ereignisse[1].Id)); Assert.Equal(4, x.AktiveStimmen);
    }

    [Fact(DisplayName = "T-0824c MISCHPULT Absenken: Musik sinkt bei Sprache um 12 dB (gemessen am Ton) und kommt danach zurück; Gruppe −6 dB halbiert, stumm ist still")]
    public void Absenken()
    {
        var b = Test(); b.Ablauf.Clear(); b.AbsenkenDb = -12; b.AbsenkenAn = 50; b.AbsenkenAb = 100; var k = SpielKlang.NeuerKlang(b, "glocke"); (k.Laenge, k.Ton) = (3, 24); var e = SpielKlang.NeuesEreignis(b, "Ansage", "sprache", [k.Id]); (e.TonVon, e.TonBis) = (0, 0); b.Ablauf = [new() { Zeit = 2.2, Ereignis = e.Id }];
        double S(double sek) => Staerke(KlangMotor.Probelauf(b).Ton.Data[0], (int)(sek * R), 8192, 523.25); double vor = S(1), mit = S(3), nach = S(7); Assert.InRange(20 * Math.Log10(mit / vor), -12.6, -11.4); Assert.InRange(20 * Math.Log10(nach / vor), -0.5, 0.5);
        SpielKlang.Gruppe(b, "musik").PegelDb = -6; Assert.InRange(20 * Math.Log10(S(1) / vor), -6.1, -5.9); SpielKlang.Gruppe(b, "musik").Stumm = true; Assert.InRange(S(1), 0, 1e-6);
    }

    [Fact(DisplayName = "T-0824c MISCHPULT Begrenzer: 8 laute Glocken zugleich bleiben unter −1 dBTP, der Probelauf meldet das; leise Mischung bleibt unangetastet; gleiche Saat gleiche Samples")]
    public void Begrenzer()
    {
        var b = Ein((_, e) => (e.Hoechstens, e.TonVon, e.TonBis) = (16, 0, 0)); b.Ablauf = [.. Enumerable.Range(0, 8).Select(i => new KlangPunkt { Zeit = 1 + i * 0.0, Ereignis = b.Ereignisse[0].Id })]; var e = KlangMotor.Probelauf(b); Assert.InRange(e.Spitze, -3, -1); Assert.True(e.Begrenzt < -6);
        b.Ablauf.RemoveRange(1, 7); var l = KlangMotor.Probelauf(b); Assert.Equal(0, l.Begrenzt); Assert.Equal(l.Ton.Data[0], KlangMotor.Probelauf(b).Ton.Data[0]); Assert.Equal(44100, l.Protokoll.Single(p => p.Art == "start").Sample); Assert.InRange(Array.FindIndex(l.Ton.Data[0], v => v != 0), 44100, 44103);
    }

    // ---------------- Aufnahmen ----------------

    [Fact(DisplayName = "T-0824c AUFNAHME 48-kHz-WAV wird auf 44,1 kHz umgetastet (1 kHz bleibt 1 kHz), Ausschnitt und Naht stimmen; ohne Lizenz kein Export; veränderte, fehlende und kaputte Dateien werden gemeldet")]
    public void Aufnahme()
    {
        var d = Directory.CreateTempSubdirectory("t0824c-"); try
        {
            var f = Path.Combine(d.FullName, "Ton.wav"); AudioFile.WriteWav(Sinus(1000, -6, 2, 48000, 1), f); var b = new KlangBuch(); var k = KlangErzeuger.AusDatei(b, f, "Ton"); var a = KlangErzeuger.Rechnen(k); Assert.Equal(88200, a.Length); Assert.InRange(Grundton(a.Data[0], 1000, 16384, 950, 1050), 999, 1001);
            (k.Von, k.Bis, k.Schleife, k.Naht) = (0.5, 1.5, true, 20); Assert.Equal(44100 - 882, KlangErzeuger.Rechnen(k).Length);
            Assert.Contains("Lizenz fehlt", Assert.Throws<InvalidOperationException>(() => SpielklangPaket.Dateien(b, "x")).Message); k.Lizenz = "ccby"; Assert.Equal("Urheber fehlt", SpielKlang.LizenzFehlt(k)); (k.Urheber, k.Quelle) = ("=Erika Muster", "https://example.org/ton"); Assert.Null(SpielKlang.LizenzFehlt(k));
            var p = SpielklangPaket.Dateien(b, "x"); Assert.Contains("'=Erika Muster", Encoding.UTF8.GetString(p["lizenzen.csv"])); Assert.DoesNotContain(d.FullName.Replace("\\", "\\\\"), Encoding.UTF8.GetString(p["spielklang.json"]));
            AudioFile.WriteWav(Sinus(500, -6, 2), f); Assert.Contains("verändert", Assert.Throws<InvalidOperationException>(() => KlangErzeuger.Rechnen(k)).Message); File.Delete(f); Assert.Contains("fehlt", Assert.Throws<InvalidOperationException>(() => KlangErzeuger.Rechnen(k)).Message);
            foreach (var (n, inh) in new (string, byte[])[] { ("a.wav", []), ("b.wav", Encoding.ASCII.GetBytes("RIFFxxxxWAVEfmt ")), ("c.mp3", new byte[500]), ("d.exe", [1, 2]) }) { var g = Path.Combine(d.FullName, n); File.WriteAllBytes(g, inh); Assert.Throws<InvalidOperationException>(() => KlangErzeuger.AusDatei(b, g, "x")); }
            Assert.Throws<InvalidOperationException>(() => KlangErzeuger.AusDatei(b, @"\\server\x\a.wav", "x")); Assert.Single(b.Klaenge);
        }
        finally { d.Delete(true); }
    }

    // ---------------- Dokument und Paket ----------------

    [Fact(DisplayName = "T-0824c DOKUMENT Beispiel ist gültig und bleibt beim Speichern gleich; fehlende Felder, unsinnige Zahlen und lose Verweise werden gemeldet statt überschrieben")]
    public void Dokument()
    {
        var j = SpielKlang.Json(SpielKlang.BeispielBuch()); Assert.Equal(j.ToJsonString(), SpielKlang.Json(SpielKlang.Lesen(j)).ToJsonString()); Assert.Empty(SpielKlang.Lesen([]).Klaenge);
        void Weg(Action<JsonObject> f) { var k = (JsonObject)j.DeepClone(); f(k); Assert.Throws<BizDatenException>(() => SpielKlang.Lesen(k)); }
        Weg(k => k["klaenge"]![0]!["laenge"] = 1e9); Weg(k => k["ereignisse"]![0]!["varianten"]![0]!["klang"] = "weg"); Weg(k => k["musik"]!["bpm"] = 0); Weg(k => k["musik"]!["abschnitte"]![0]!["noten"]![0]!["start"] = 9999); Weg(k => k["klaenge"] = null); Weg(k => k["klaenge"]![0]!["art"] = "gibtsnicht"); Weg(k => k["ablauf"]![1]!["ereignis"] = "weg");
        var b = SpielKlang.Lesen(j); var id = b.Ereignisse[0].Varianten[0].Klang; SpielKlang.KlangWeg(b, id); SpielKlang.EreignisWeg(b, b.Ereignisse[1].Id); SpielKlang.SpurWeg(b, b.Musik.Spuren[0].Id); Assert.Null(SpielKlang.Problem(b)); b.Musik.Abschnitte[0].Takte = 1; Assert.NotNull(SpielKlang.Problem(b)); Assert.True(SpielKlang.Kuerzen(b) > 0); Assert.Null(SpielKlang.Problem(b));
    }

    [Fact(DisplayName = "T-0824c PAKET WAV mit smpl-Block (Schleife 0 bis n−1), Plan und Dateien passen zusammen; Godot- und Unreal-Beigaben; Leser weist kaputte, zu große und hinterhältige Pakete ab")]
    public void Paket()
    {
        var b = SpielKlang.BeispielBuch(); var f = SpielklangPaket.Dateien(b, "Beispiel", "godot"); Assert.Contains("spielklang.gd", f.Keys); Assert.Contains("spielklang_import.py", SpielklangPaket.Dateien(b, "Beispiel", "unreal").Keys); var w = f["klang/wind.wav"]; Assert.Equal("smpl", Encoding.ASCII.GetString(w, 36, 4));
        Assert.Equal((1, 0, 6 * R - 1), (BitConverter.ToInt32(w, 72), BitConverter.ToInt32(w, 88), BitConverter.ToInt32(w, 92))); Assert.Equal(w.Length - 8, BitConverter.ToInt32(w, 4)); Assert.Equal(6 * R, AudioFile.ReadWav(w).Length); // smpl: Schleifenzahl bei 36+8+28, Beginn +16, Ende +20
        var d = Directory.CreateTempSubdirectory("t0824c-"); try
        {
            var z = Path.Combine(d.FullName, "p.zip"); SpielklangPaket.Zip(f, z); var i = SpielklangPaket.Lesen(z); Assert.Equal(b.Klaenge.Count, i.Plan["klaenge"]!.AsArray().Count); Assert.Equal(KlangNoten.SamplesJeTakt(b.Musik) * 4, (int)i.Plan["musik"]!["abschnitte"]![0]!["samples"]!);
            int nr = 0; void Schlecht(Action<Dictionary<string, byte[]>> t) { var k = new Dictionary<string, byte[]>(f); t(k); var g = Path.Combine(d.FullName, $"s{nr++}.zip"); SpielklangPaket.Zip(k, g); Assert.StartsWith("Dieses Klangpaket", Assert.Throws<InvalidOperationException>(() => SpielklangPaket.Lesen(g)).Message); }
            byte[] J(string a, string n) => Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(f["spielklang.json"]).Replace(a, n)); Schlecht(k => k["../boese.txt"] = [1]); Schlecht(k => k["C:/x"] = [1]); Schlecht(k => k.Remove("klang/wind.wav")); Schlecht(k => k["klang/wind.wav"] = [1, 2, 3]); Schlecht(k => k["spielklang.json"] = new byte[5_000_000]); Schlecht(k => k["spielklang.json"] = Encoding.UTF8.GetBytes(new string('[', 5000)));
            Schlecht(k => k["spielklang.json"] = J("\"version\": 1", "\"version\": 9")); Schlecht(k => k["spielklang.json"] = J("\"klang\": \"sprung\"", "\"klang\": \"weg\"")); Schlecht(k => k.Remove("spielklang.json")); Schlecht(k => { for (var q = 0; q < 1001; q++) k["x/" + q] = []; });
            File.WriteAllBytes(z, [1, 2, 3]); Assert.Throws<InvalidOperationException>(() => SpielklangPaket.Lesen(z));
        }
        finally { d.Delete(true); }
        var da = new HashSet<string>(); Assert.Equal(["tuer_auf", "tuer_auf_2", "klang"], new[] { "Tür auf!", "tür  auf", "???" }.Select(n => SpielklangPaket.Dateiname(n, da)));
    }

    [Fact(DisplayName = "T-0824c PAKET OGG über FFmpeg: ffprobe liest Vorbis, 44,1 kHz, dieselbe Samplezahl und LOOPLENGTH")]
    public void Ogg()
    {
        if (Cli.Find("ffmpeg") is not { } ff || Cli.Find("ffprobe") is not { } fp) return; // ohne FFmpeg gibt es keinen OGG-Export
        var a = KlangErzeuger.Rechnen(SpielKlang.NeuerKlang(new(), "motor")); var o = SpielklangPaket.OggAus(ff, SpielklangPaket.Wav(a, true), a.Length); var f = Path.GetTempFileName(); try { File.WriteAllBytes(f, o); var t = Cli.Run(fp, ["-v", "error", "-show_streams", "-of", "default=nw=1", f]).ToString(); Assert.Contains("codec_name=vorbis", t); Assert.Contains("sample_rate=44100", t); Assert.Contains("duration_ts=" + a.Length, t); Assert.Contains("LOOPLENGTH=" + a.Length, t); } finally { File.Delete(f); }
    }

    [Fact(DisplayName = "T-0824c LEISTUNG Motor rechnet den Beispiel-Probelauf mindestens zehnmal schneller als Echtzeit")]
    public void Leistung()
    {
        var b = SpielKlang.BeispielBuch(); b.Dauer = 60; KlangMotor.Probelauf(b); var m = new KlangMotor(b, 1) { Lage = 100 }; var buf = new float[R * 2]; var s = System.Diagnostics.Stopwatch.StartNew(); for (var i = 0; i < 60; i++) m.Read(buf, 0, buf.Length); s.Stop(); Console.WriteLine($"T-0824c: 60 s Ton in {s.ElapsedMilliseconds} ms"); Assert.True(s.Elapsed.TotalSeconds < 6, s.Elapsed.ToString());
    }

    [Fact(DisplayName = "T-0824c STUDIO-GAMEAUDIO-01 Adapter: 4 Takte bei 120 Schlägen je Minute sind 8,000 Sekunden oder 352.800 Samples; unmögliches Tempo wird abgelehnt")]
    public void Adapter_schleife()
    {
        T0824cAdapter.Lauf("STUDIO-GAMEAUDIO-01", "tempo: 120\ntakte: 4", "schleife.md", s => { Assert.Contains("8,000 Sekunden", s); Assert.Contains("352.800 Samples", s); });
        Assert.NotEmpty(new SpielSchleifeAdapter().Validate(new Dictionary<string, string> { ["tempo"] = "9000", ["takte"] = "4" }));
    }
}

/// <summary>T-0824c: Auftrag außerhalb des Studios bis zur geprüften Datei.</summary>
static class T0824cAdapter
{
    public static void Lauf(string studio, string prompt, string artefakt, Action<string> check)
    {
        var all = PromptActions.CreateDefault(); var root = Directory.CreateTempSubdirectory("t0824c-adapter-").FullName;
        try
        {
            Assert.Equal(CapabilityLevel.Partial, CapabilityCatalog.Level(studio, all));
            var core = new TrendoCore(Path.Combine(root, "daten"), new InMemorySecretStore(), offline: true); var project = core.Projects.Create("probe", "Probe").Id; var wf = new StudioWorkflow(core, all);
            var ctx = new StudioExecutionContext(project, Principal.LocalOwner, CancellationToken.None, ResourceBudget.Default);
            var done = wf.Los(project, wf.Start(new StudioPromptRequest("t0824c-1", project, studio, prompt, [], "de", null, PrivacyMode.Local, new Provenance("test", null, null)), ctx).RunId, ctx);
            Assert.True(done.Status == RunStatus.Verified, done.Status + ": " + string.Join(" | ", done.Errors.Concat(done.Warnings).Concat(done.QaResults.Select(q => q.Detail))));
            check(File.ReadAllText(core.Projects.ResolveInProject(project, done.Artifacts.Single(a => a.RelativePath.EndsWith(artefakt, StringComparison.Ordinal)).RelativePath), Encoding.UTF8));
        }
        finally { Directory.Delete(root, true); }
    }
}
