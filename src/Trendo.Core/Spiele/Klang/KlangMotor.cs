using Trendo.Core.Media;

namespace Trendo.Core.Spiele.Klang;

/// <summary>Was im Probelauf passiert ist, mit genauer Zeit in Samples.</summary>
public sealed record KlangMeldung(long Sample, string Art, string Text) { public double Zeit => Sample / (double)SpielKlang.Rate; }

/// <summary>Der Spielmotor: Musik nach Lage, Ereignisse mit Zufall und Stimmengrenzen, Mischpult, Absenken bei Sprache, Begrenzer. Derselbe Motor läuft live (als Tonquelle) und rechnet den Probelauf als Datei.
/// <see cref="Lage"/>, <see cref="Start"/> und <see cref="Stopp"/> sind aus jedem Thread erlaubt.</summary>
public sealed class KlangMotor : IPcmSource
{
    const int R = SpielKlang.Rate, Vorschau = 128, Blende = R * 3 / 100, Einsatz = R * 3 / 1000;

    sealed class Stimme { public required KlangEreignis E; public required AudioBuf A; public double Pos, Schritt; public float G; public long Seit; public bool Schleife; public int Aus = -1; public required string Klang; }
    sealed class MusikLauf { public required KlangAbschnitt A; public required Dictionary<string, AudioBuf> Spuren; public long Beginn; public int Aus = -1; }

    readonly KlangBuch _b; readonly Random _r; readonly Dictionary<string, AudioBuf> _klang = []; readonly Dictionary<string, Dictionary<string, AudioBuf>> _musik = [];
    readonly List<Stimme> _stimmen = []; readonly List<MusikLauf> _laeufe = []; readonly Dictionary<string, (float Ist, float Soll)> _spur = []; readonly Dictionary<string, string> _zuletzt = []; readonly Dictionary<string, long> _wann = [];
    readonly Lock _tor = new(); readonly int _takt; readonly List<(long Zeit, Action Tun)> _plan = []; readonly List<KlangMeldung> _log = [];
    readonly float[][] _puffer = [new float[Vorschau], new float[Vorschau]]; readonly float[] _min = new float[Vorschau], _roh = new float[Vorschau]; double _minSumme = Vorschau; long _n, _knapp = long.MinValue / 2;
    double _duck = 1; int _lage; long _musikStart = -1; readonly bool _mitMusik;
    public float MinGewinn { get; private set; } = 1;

    /// <summary>Rechnet alle Klänge und Schleifen vor (kann bei vielen Klängen einen Moment dauern, deshalb nicht im Bedien-Thread aufrufen).</summary>
    public KlangMotor(KlangBuch b, int saat, bool musik = true)
    {
        SpielKlang.GruppenErgaenzen(b); _b = b; _r = new(saat); _takt = KlangNoten.SamplesJeTakt(b.Musik); _mitMusik = musik && b.Musik.Abschnitte.Count > 0 && b.Musik.Spuren.Count > 0; Array.Fill(_min, 1); Array.Fill(_roh, 1);
        foreach (var id in b.Ereignisse.SelectMany(e => e.Varianten).Select(v => v.Klang).Distinct()) _klang[id] = KlangErzeuger.Rechnen(SpielKlang.Klang(b, id)!);
        if (_mitMusik) foreach (var a in b.Musik.Abschnitte) _musik[a.Id] = b.Musik.Spuren.ToDictionary(s => s.Id, s => KlangNoten.Schleife(b.Musik, a, s));
        foreach (var s in b.Musik.Spuren) _spur[s.Id] = (s.AbLage <= 0 ? 1 : 0, s.AbLage <= 0 ? 1 : 0);
    }

    public int Rate => R; public int Channels => 2; public double Seconds => 3600; public void Seek(double seconds) { } public void Dispose() { }
    public int Lage { get { lock (_tor) return _lage; } set { lock (_tor) { var v = Math.Clamp(value, 0, 100); if (v == _lage) return; _lage = v; Melde("lage", $"Lage {v}"); } } }
    public IReadOnlyList<KlangMeldung> Protokoll { get { lock (_tor) return [.. _log]; } }
    public string Abschnitt { get { lock (_tor) return _laeufe.LastOrDefault(l => l.Aus < 0)?.A.Name ?? ""; } }
    public int AktiveStimmen { get { lock (_tor) return _stimmen.Count(s => s.Aus < 0); } }
    void Melde(string art, string text) { if (_log.Count < 5000) _log.Add(new(_n, art, text)); }

    /// <summary>Abschnitt für eine Lage: der mit der höchsten Schwelle, die erreicht ist.</summary>
    public static KlangAbschnitt? AbschnittFuer(KlangMusik m, int lage) => m.Abschnitte.Where(a => a.AbLage <= lage).OrderByDescending(a => a.AbLage).FirstOrDefault() ?? m.Abschnitte.OrderBy(a => a.AbLage).FirstOrDefault();

    // ---------------- Ereignisse ----------------

    public bool Start(string ereignis) { lock (_tor) return Starten(ereignis); }

    bool Starten(string id)
    {
        if (_b.Ereignisse.FirstOrDefault(x => x.Id == id) is not { } e) return false;
        if (e.Varianten.Count == 0) { Melde("leer", $"{e.Name}: kein Klang zugeordnet"); return false; }
        if (_wann.TryGetValue(id, out var w) && _n - w < (long)Math.Round(e.Abstand * R)) { Melde("abstand", $"{e.Name}: zu schnell hintereinander, ausgelassen"); return false; }
        var aktiv = _stimmen.Where(s => s.Aus < 0).ToList(); Stimme? weg = null; var eigene = aktiv.Where(s => s.E.Id == id).ToList();
        if (eigene.Count >= e.Hoechstens)
        {
            if (e.WennVoll == "keiner") { Melde("voll", $"{e.Name}: schon {eigene.Count} gleichzeitig, ausgelassen"); return false; }
            weg = e.WennVoll == "leisester" ? eigene.MinBy(s => s.G) : eigene.MinBy(s => s.Seit);
        }
        else if (aktiv.Count >= _b.Stimmen)
        {
            weg = aktiv.OrderBy(s => s.E.Prioritaet).ThenBy(s => s.Seit).First();
            if (weg.E.Prioritaet > e.Prioritaet) { Melde("voll", $"{e.Name}: alle Stimmen mit Wichtigerem belegt, ausgelassen"); return false; }
        }
        if (weg is not null) { weg.Aus = 0; Melde("ersetzt", $"{weg.E.Name}: beendet, weil {e.Name} Platz braucht"); }
        var wahl = e.NichtZweimal && e.Varianten.Count > 1 && _zuletzt.TryGetValue(id, out var z) ? e.Varianten.Where(v => v.Klang != z).ToList() : e.Varianten; if (wahl.Count == 0) wahl = e.Varianten;
        var los = _r.Next(wahl.Sum(v => v.Gewicht)); var va = wahl[0]; foreach (var v in wahl) { if (los < v.Gewicht) { va = v; break; } los -= v.Gewicht; }
        var ton = e.TonVon + _r.NextDouble() * (e.TonBis - e.TonVon); var db = e.LautVon + _r.NextDouble() * (e.LautBis - e.LautVon); var k = SpielKlang.Klang(_b, va.Klang)!; _zuletzt[id] = va.Klang; _wann[id] = _n;
        _stimmen.Add(new() { E = e, A = _klang[va.Klang], Schritt = Math.Pow(2, ton / 12), G = (float)SpielKlang.Linear(db), Seit = _n, Schleife = k.Schleife, Klang = va.Klang });
        Melde("start", string.Create(System.Globalization.CultureInfo.GetCultureInfo("de-DE"), $"{e.Name}: {k.Name}, {ton:+0.0;−0.0;0.0} Halbtöne, {db:+0.0;−0.0;0.0} dB")); return true;
    }

    // Ein neuer Einsatz kommt in 3 ms (der Anschlag bleibt knackig), Altes klingt 30 ms aus.

    /// <summary>Alle laufenden Klänge des Ereignisses ausblenden.</summary>
    public void Stopp(string ereignis) { lock (_tor) Beenden(ereignis); }
    void Beenden(string id) { foreach (var s in _stimmen.Where(s => s.E.Id == id && s.Aus < 0)) { s.Aus = 0; Melde("stopp", $"{s.E.Name}: gestoppt"); } }

    // ---------------- Mischen ----------------

    public int Read(float[] buffer, int offset, int count)
    {
        lock (_tor)
        {
            var n = count / 2; for (var i = 0; i < n;)
            {
                while (_plan.Count > 0 && _plan[0].Zeit <= _n) { var t = _plan[0].Tun; _plan.RemoveAt(0); t(); }
                if (_mitMusik) MusikPruefen();
                var bis = Math.Min(n - i, 256); if (_plan.Count > 0) bis = (int)Math.Min(bis, _plan[0].Zeit - _n); if (_mitMusik) bis = (int)Math.Min(bis, NaechsteGrenze() - _n); bis = Math.Max(1, bis);
                Stueck(buffer, offset + i * 2, bis); i += bis;
            }
            return n * 2;
        }
    }

    long Raster() => _b.Musik.Wechsel == "schlag" ? -1 : _takt;
    /// <summary>Grenze ab Beginn des laufenden Abschnitts; Schläge sind Bruchteile des Taktes, deshalb einzeln gerundet.</summary>
    long Grenze(long seit, bool nach)
    {
        if (Raster() > 0) { var q = seit / _takt; return nach ? (q + 1) * _takt : q * _takt; }
        var s = _b.Musik.Schlaege; var k = seit * s / _takt; long P(long x) => x / s * _takt + (long)Math.Round(x % s * (double)_takt / s); while (P(k) > seit) k--; while (P(k + 1) <= seit) k++; return P(nach ? k + 1 : k);
    }
    long NaechsteGrenze() { var l = _laeufe[^1]; return l.Beginn + Grenze(_n - l.Beginn, true); }

    void MusikPruefen()
    {
        if (_musikStart < 0) { _musikStart = _n; var a = AbschnittFuer(_b.Musik, _lage)!; _laeufe.Add(new() { A = a, Spuren = _musik[a.Id], Beginn = _n }); SpurenSetzen(true); Melde("musik", $"Musik beginnt: {a.Name}"); return; }
        var l = _laeufe[^1]; var seit = _n - l.Beginn; if (seit == 0 || Grenze(seit, false) != seit) return;
        if (_b.Musik.Wechsel == "ende" && seit % ((long)l.A.Takte * _takt) != 0) return;
        SpurenSetzen(false);
        if (AbschnittFuer(_b.Musik, _lage) is { } neu && neu.Id != l.A.Id) { l.Aus = 0; _laeufe.Add(new() { A = neu, Spuren = _musik[neu.Id], Beginn = _n }); Melde("musik", $"Wechsel: {l.A.Name} zu {neu.Name}"); }
    }

    void SpurenSetzen(bool sofort)
    {
        foreach (var s in _b.Musik.Spuren) { var soll = _lage >= s.AbLage ? 1f : 0f; var (ist, alt) = _spur[s.Id]; _spur[s.Id] = (sofort ? soll : ist, soll); if (!sofort && soll != alt) Melde("spur", soll > 0 ? $"{s.Name} kommt dazu" : $"{s.Name} geht weg"); }
    }

    float Pegel(string g) { var x = SpielKlang.Gruppe(_b, g); return x.Stumm ? 0 : (float)SpielKlang.Linear(x.PegelDb); }

    void Stueck(float[] ziel, int ab, int n)
    {
        Span<float> l = stackalloc float[n], r = stackalloc float[n]; l.Clear(); r.Clear();
        // Musik zuerst: nur sie wird bei Sprache abgesenkt
        if (_mitMusik)
        {
            foreach (var s in _b.Musik.Spuren)
            {
                var (ist, soll) = _spur[s.Id]; var g = (float)SpielKlang.Linear(s.PegelDb); var stufe = 1f / Blende; var neu = ist;
                foreach (var lauf in _laeufe)
                {
                    var d = lauf.Spuren[s.Id].Data; var len = d[0].Length; neu = ist; if (ist == 0 && soll == 0) continue;
                    for (var i = 0; i < n; i++)
                    {
                        if (neu < soll) neu = Math.Min(soll, neu + 1f / Einsatz); else if (neu > soll) neu = Math.Max(soll, neu - stufe);
                        var v = neu * g; if (lauf.Aus >= 0) v *= Math.Max(0, 1 - (lauf.Aus + i) * stufe); else if (_n + i - lauf.Beginn < Einsatz) v *= (_n + i - lauf.Beginn) / (float)Einsatz; var p = (int)((_n + i - lauf.Beginn) % len); l[i] += d[0][p] * v; r[i] += d[1][p] * v;
                    }
                }
                _spur[s.Id] = (neu, soll);
            }
            foreach (var lauf in _laeufe) if (lauf.Aus >= 0) lauf.Aus += n; _laeufe.RemoveAll(x => x.Aus >= Blende);
        }
        var sprache = _stimmen.Any(s => s.E.Gruppe == "sprache" && s.Aus < 0) && !SpielKlang.Gruppe(_b, "sprache").Stumm; var zielDuck = sprache ? SpielKlang.Linear(_b.AbsenkenDb) : 1; var kd = 1 - Math.Exp(-3 / ((sprache ? _b.AbsenkenAn : _b.AbsenkenAb) / 1000 * R)); var gm = Pegel("musik");
        for (var i = 0; i < n; i++) { _duck += kd * (zielDuck - _duck); var v = (float)(gm * _duck); l[i] *= v; r[i] *= v; }
        foreach (var s in _stimmen)
        {
            var g = s.G * Pegel(s.E.Gruppe); var a = s.A.Data[0]; var b = s.A.Data[^1]; var len = a.Length;
            for (var i = 0; i < n; i++)
            {
                if (s.Pos >= len) { if (s.Schleife) s.Pos %= len; else { s.Aus = Blende; break; } }
                var p = (int)s.Pos; var f = (float)(s.Pos - p); var q = p + 1 < len ? p + 1 : s.Schleife ? 0 : p; var v = g; if (s.Aus >= 0) { v *= Math.Max(0, 1 - s.Aus / (Blende / 4f)); if (++s.Aus >= Blende) break; }
                l[i] += (a[p] + (a[q] - a[p]) * f) * v; r[i] += (b[p] + (b[q] - b[p]) * f) * v; s.Pos += s.Schritt;
            }
        }
        _stimmen.RemoveAll(s => s.Aus >= Blende / 4);
        // Begrenzer mit 128 Samples Vorschau: kleinster nötiger Gewinn im Fenster, darüber gemittelt, damit nichts knackt
        const float decke = 0.841f; var sum = Pegel("summe");
        for (var i = 0; i < n; i++)
        {
            float x = l[i] * sum, y = r[i] * sum, m = Math.Max(Math.Abs(x), Math.Abs(y)); var k = (int)(_n % Vorschau); _roh[k] = m > decke ? decke / m : 1; if (m > decke) _knapp = _n;
            var min = 1f; if (_n - _knapp < Vorschau) foreach (var v in _roh) min = Math.Min(min, v);
            _minSumme += min - _min[k]; _min[k] = min; if (_n - _knapp > 2 * Vorschau) _minSumme = Vorschau; var g = (float)Math.Min(1, _minSumme / Vorschau); MinGewinn = Math.Min(MinGewinn, g);
            ziel[ab + i * 2] = Math.Clamp(_puffer[0][k] * g, -decke, decke); ziel[ab + i * 2 + 1] = Math.Clamp(_puffer[1][k] * g, -decke, decke); _puffer[0][k] = x; _puffer[1][k] = y; _n++;
        }
    }

    // ---------------- Probelauf als Datei ----------------

    public sealed record Ergebnis(AudioBuf Ton, IReadOnlyList<KlangMeldung> Protokoll, double Lufs, double Spitze, double Begrenzt);

    /// <summary>Ablauf durchrechnen. Gleiche Saat, gleiches Ergebnis auf das Sample genau.</summary>
    public static Ergebnis Probelauf(KlangBuch b)
    {
        var m = new KlangMotor(b, b.Saat); foreach (var p in b.Ablauf.OrderBy(p => p.Zeit).ThenBy(p => p.Art == "lage" ? 0 : 1)) m._plan.Add(((long)Math.Round(p.Zeit * R), () => { if (p.Art == "lage") m.Lage = p.Lage; else if (p.Art == "start") m.Starten(p.Ereignis); else m.Beenden(p.Ereignis); }));
        var n = (int)Math.Round(b.Dauer * R); var roh = new float[(n + Vorschau) * 2]; m.Read(roh, 0, roh.Length); var l = new float[n]; var r = new float[n]; for (var i = 0; i < n; i++) { l[i] = roh[(i + Vorschau) * 2]; r[i] = roh[(i + Vorschau) * 2 + 1]; }
        var a = new AudioBuf(R, [l, r]); return new(a, [.. m.Protokoll.Where(x => x.Sample <= n)], AudioDsp.Lufs(a), AudioQa.TruePeak(a), Math.Round(20 * Math.Log10(m.MinGewinn), 2));
    }
}
