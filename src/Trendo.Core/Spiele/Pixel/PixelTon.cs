using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Media;
using Trendo.Core.Spiele.Klang;

namespace Trendo.Core.Spiele.Pixel;

/// <summary>Übernommener Klang: eine bis vier Varianten als PCM (16 Bit, mono, <see cref="PixelTon.Rate"/>) in Base64.</summary>
public sealed class PixelKlang
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public List<string> Daten { get; set; } = [];
    /// <summary>Lizenz, Urheber und Quelle in einer Zeile; steht in jedem Export.</summary>
    public string Lizenz { get; set; } = "";
}

/// <summary>T-0824i: Ton eines Pixel-Spiels. Er hört nur zu, was <see cref="PixelLauf.Klang"/> meldet, und ändert den Ablauf nie.
/// Ohne Einrichtung klingt jedes Spiel mit Klängen, die <see cref="KlangErzeuger"/> selbst rechnet.</summary>
public sealed class PixelTon
{
    public const int Rate = 22050, MaxKlaenge = 24, MaxVarianten = 4, MaxWerte = 3 * Rate, MaxBytes = 2_000_000, MaxPaket = 60_000_000, MaxEntpackt = 150_000_000, MaxDateien = 400;
    public const string Stumm = "-";

    public bool Aus { get; set; }
    public List<PixelKlang> Klaenge { get; set; } = [];
    /// <summary>Ereignis → Kennung eines übernommenen Klangs oder <see cref="Stumm"/>. Fehlt der Eintrag, gilt der eigene Klang von Trendo.</summary>
    public Dictionary<string, string> Zuordnung { get; set; } = [];

    /// <summary>Reihenfolge = Bit in <see cref="PixelLauf.Klang"/>; „level“ (128) ergibt sich aus dem Levelwechsel. Worte: Vorbelegung nach dem Namen im Klangpaket.</summary>
    public static readonly (string Id, string Name, string Art, string Sorte, int Saat, double Db, string[] Worte)[] Ereignisse =
    [
        ("sprung", "Sprung", "sprung", "", 3, -9, ["sprung", "spring", "jump", "hüpf"]),
        ("sammeln", "Münze oder Gegenstand eingesammelt", "muenze", "", 5, -10, ["münze", "muenze", "coin", "sammel", "pickup", "gold"]),
        ("treffer", "Treffer, Leben verloren", "treffer", "dumpf", 1, -3, ["treffer", "hit", "hurt", "schaden"]),
        ("schuss", "Schuss", "laser", "", 4, -14, ["schuss", "laser", "shoot", "shot"]),
        ("besiegt", "Gegner besiegt", "explosion", "", 2, -10, ["besiegt", "explosion", "gegner", "enemy"]),
        ("gewonnen", "Ziel erreicht, Spiel gewonnen", "glocke", "", 1, -6, ["ziel", "gewonnen", "sieg", "victory", "geschafft"]),
        ("verloren", "Spiel verloren", "tuer", "zu", 2, -3, ["verloren", "game over", "gameover", "niederlage"]),
        ("level", "Nächstes Level", "powerup", "", 2, -10, ["level", "aufwertung", "powerup", "power-up"]),
    ];

    public PixelKlang? Klang(string ereignis) => Zuordnung.TryGetValue(ereignis, out var id) ? Klaenge.FirstOrDefault(k => k.Id == id) : null;
    /// <summary>Welche Ereignisse nach einem Schritt klingen.</summary>
    public static int Bits(int klang, bool neuesLevel) => klang & 127 | (neuesLevel ? 128 : 0);

    public string? Problem()
    {
        if (Klaenge is null || Zuordnung is null || Klaenge.Any(k => k?.Name is null || k.Daten is null || k.Lizenz is null || k.Daten.Any(x => x is null))) return "Den Klängen des Spiels fehlen Teile.";
        if (Klaenge.Count > MaxKlaenge) return $"Mehr als {MaxKlaenge} übernommene Klänge gehen nicht.";
        if (Klaenge.Any(k => k.Id is not { Length: > 0 and <= 40 } || !k.Id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_') || k.Id == Stumm) || Klaenge.DistinctBy(k => k.Id).Count() != Klaenge.Count) return "Ein Klang hat eine ungültige Kennung.";
        long summe = 0;
        foreach (var k in Klaenge)
        {
            if (string.IsNullOrWhiteSpace(k.Name) || k.Name.Length > 40 || k.Name.Any(char.IsControl)) return "Jeder Klang braucht einen Namen mit höchstens 40 Zeichen.";
            if (string.IsNullOrWhiteSpace(k.Lizenz) || k.Lizenz.Length > 400 || k.Lizenz.Any(char.IsControl)) return $"Dem Klang „{k.Name}“ fehlt die Lizenz.";
            if (k.Daten.Count is < 1 or > MaxVarianten) return $"„{k.Name}“ braucht 1 bis {MaxVarianten} Varianten.";
            foreach (var t in k.Daten)
            {
                if (t.Length > MaxWerte * 8 / 3 + 4 || !System.Buffers.Text.Base64.IsValid(t, out var n) || n is < 2 or > MaxWerte * 2 || n % 2 != 0) return $"Die Tondaten von „{k.Name}“ sind beschädigt oder länger als 3 Sekunden.";
                summe += n;
            }
        }
        if (summe > MaxBytes) return "Die übernommenen Klänge sind zusammen zu lang (höchstens 45 Sekunden). Entferne unbenutzte Klänge.";
        return Zuordnung.Any(z => Ereignisse.All(e => e.Id != z.Key) || z.Value != Stumm && Klaenge.All(k => k.Id != z.Value)) ? "Ein Ereignis verweist auf einen Klang, den es nicht gibt." : null;
    }

    // ---------------- Klänge rechnen ----------------

    static readonly Lazy<string[]> Eigene = new(() => [.. Ereignisse.Select(e =>
    {
        var a = KlangErzeuger.Art(e.Art);
        return Pcm(KlangErzeuger.Rechnen(new KlangDef { Name = e.Name, Art = e.Art, Sorte = e.Sorte, Saat = e.Saat, Laenge = e.Id == "verloren" ? 0.8 : a.Standard, PegelDb = e.Db }), 0);
    })]);

    /// <summary>Mono, 22.050 Hz, höchstens 3 Sekunden mit weichem Ende.</summary>
    static string Pcm(AudioBuf a, double db)
    {
        var mono = new float[a.Length]; foreach (var c in a.Data) for (var i = 0; i < mono.Length; i++) mono[i] += c[i] / a.Channels;
        var schritt = a.Rate / (double)Rate; var n = Math.Clamp((int)(mono.Length / schritt), 1, MaxWerte); var y = KlangErzeuger.Umtasten(mono, 0, mono.Length, schritt, n);
        var blende = Math.Min(n, Rate / 100); var g = SpielKlang.Linear(db); var b = new byte[n * 2];
        for (var i = 0; i < n; i++) { var v = y[i] * g * Math.Min(1, (n - 1 - i) / (double)blende); BitConverter.TryWriteBytes(b.AsSpan(i * 2), (short)Math.Round(Math.Clamp(double.IsFinite(v) ? v : 0, -1, 1) * 32767)); }
        return Convert.ToBase64String(b);
    }

    /// <summary>Je Ereignis die Varianten, die wirklich klingen (leer = stumm). Grundlage für Studio, HTML und Godot.</summary>
    public string[][] Daten() => [.. Ereignisse.Select((e, i) => Zuordnung.GetValueOrDefault(e.Id) == Stumm ? [] : Klang(e.Id) is { } k ? [.. k.Daten] : new[] { Eigene.Value[i] })];
    /// <summary>Tondaten für HTML und Godot.</summary>
    public JsonObject Json() => new() { ["rate"] = Rate, ["aus"] = Aus, ["klang"] = new JsonArray([.. Daten().Select(v => (JsonNode)new JsonArray([.. v.Select(x => (JsonNode)x)]))]) };
    /// <summary>Nur Klänge, die auch im Export stecken.</summary>
    public string Lizenzen()
    {
        var sb = new StringBuilder("\nKlänge:\n");
        foreach (var e in Ereignisse) sb.Append($"- {e.Name}: {(Zuordnung.GetValueOrDefault(e.Id) == Stumm ? "kein Ton" : Klang(e.Id) is { } k ? $"{k.Name}, {k.Lizenz}" : "von Trendo erzeugt, frei verwendbar")}\n");
        return sb.ToString();
    }

    // ---------------- Klänge übernehmen ----------------

    /// <summary>Sofort umgerechnet, damit ein Paket mit vielen langen Dateien nicht den Speicher füllt.</summary>
    sealed record Quelle(string Name, List<(string Pcm, bool Lang, string Lizenz)> Varianten);
    static void Grenzen(long werte, int rate, int kanaele)
    {
        if (werte == 0 || rate is < 8000 or > 192000 || kanaele is < 1 or > 8) throw new InvalidDataException("Ein Klang im Paket ist leer oder hat ein unbekanntes Format.");
        if (werte > 60L * rate) throw new InvalidDataException("Ein kurzer Klang im Paket ist länger als eine Minute.");
    }
    /// <summary>Prüft Länge und Format am Dateikopf, bevor die Tondaten im Speicher auf das Mehrfache wachsen.</summary>
    static AudioBuf KurzeWav(byte[] b) { var k = AudioFile.WavKopf(b); Grenzen(k.Werte, k.Rate, k.Kanaele); return AudioFile.ReadWav(b); }
    static (string, bool, string) Um(AudioBuf a, double db, string lizenz) { Grenzen(a.Length, a.Rate, a.Channels); return (Pcm(a, db), a.Seconds > 3, lizenz); }
    static string Kurz(string? t, int max) { var s = new string([.. (t ?? "").Select(c => char.IsControl(c) ? ' ' : c)]).Trim(); return s.Length > max ? s[..max].TrimEnd() : s; }
    static string Zeile(string? lizenz, string? urheber, string? quelle) => string.Join(", ", new[] { Kurz(lizenz, 100), Kurz(urheber, 120), Kurz(quelle, 170) }.Where(x => x != ""));

    /// <summary>Aus einem Klangprojekt von „Spiel-Sound &amp; Musik“.</summary>
    public static Vorrat AusBuch(KlangBuch b)
    {
        double P(string id) => b.Gruppen.FirstOrDefault(g => g.Id == id) is { } g ? g.Stumm ? -90 : g.PegelDb : 0; var l = new List<Quelle>(); var schleifen = 0;
        foreach (var e in b.Ereignisse)
        {
            var va = e.Varianten.Select(v => SpielKlang.Klang(b, v.Klang)!).ToList(); if (va.Count == 0) continue; if (va.Any(k => k.Schleife)) { schleifen++; continue; }
            if (va.FirstOrDefault(k => SpielKlang.LizenzFehlt(k) is not null) is { } ohne) throw new InvalidOperationException($"„{ohne.Name}“: {SpielKlang.LizenzFehlt(ohne)}. Trag das in „Spiel-Sound & Musik“ unter „Lizenzen“ ein.");
            if (l.Count == MaxKlaenge) throw new InvalidDataException($"Das Klangprojekt hat mehr als {MaxKlaenge} kurze Ereignisse.");
            var db = (e.LautVon + e.LautBis) / 2 + P(e.Gruppe) + P("summe"); l.Add(new(e.Name, [.. va.Take(MaxVarianten).Select(k => Um(KlangErzeuger.Rechnen(k), db, k.Art == "datei" ? Zeile(SpielKlang.LizenzText(k), k.Urheber, k.Quelle) : SpielKlang.LizenzText(k)))]));
        }
        return Bau(l, schleifen, b.Musik.Abschnitte.Count > 0);
    }

    /// <summary>Aus einer Paketdatei. Sie gilt als feindlich: enge Grenzen für Größe, Anzahl, Pfade und Verweise.</summary>
    public static Vorrat AusPaket(byte[] zip)
    {
        if (zip.Length > MaxPaket) throw new InvalidDataException("Das Klangpaket ist größer als 60 MB.");
        var p = SpielklangPaket.Lesen(new MemoryStream(zip, false), MaxDateien, MaxEntpackt);
        try
        {
            var klang = p.Plan["klaenge"]!.AsArray().ToDictionary(k => (string)k!["id"]!, k => k!); var pegel = p.Plan["gruppen"]!.AsArray().ToDictionary(g => (string)g!["id"]!, g => (bool)g!["stumm"]! ? -90 : Math.Clamp((double)g["pegel_db"]!, -60, 12)); var l = new List<Quelle>(); var schleifen = 0;
            foreach (var e in p.Plan["ereignisse"]!.AsArray())
            {
                var va = e!["varianten"]!.AsArray().Select(v => klang[(string)v!["klang"]!]).ToList(); if (va.Count == 0) continue; if (va.Any(k => k["schleife"] is not null)) { schleifen++; continue; }
                if (l.Count == MaxKlaenge) throw new InvalidDataException($"Das Klangpaket hat mehr als {MaxKlaenge} Ereignisse.");
                var db = Math.Clamp(((double)e["laut_von"]! + (double)e["laut_bis"]!) / 2, -40, 12) + pegel.GetValueOrDefault((string)e["gruppe"]!) + pegel.GetValueOrDefault("summe");
                l.Add(new(Kurz((string?)e["name"], 40), [.. va.Take(MaxVarianten).Select(k =>
                    Um(KurzeWav(p.Dateien[(string)k["dateien"]!["wav"]!]), db, Kurz((string?)k["lizenz"], 100) is { Length: > 0 } z && z != "ohne Lizenz" ? Zeile(z, (string?)k["urheber"], (string?)k["quelle"]) : throw new InvalidDataException("Einem Klang im Paket fehlt die Lizenz. Ohne Lizenz kommt er in kein Spiel.")))]));
            }
            return Bau(l, schleifen, p.Plan["musik"]!["abschnitte"]!.AsArray().Count > 0);
        }
        catch (Exception e) when (e is NullReferenceException or FormatException or InvalidOperationException or KeyNotFoundException or ArgumentException or OverflowException or IndexOutOfRangeException) { throw new InvalidDataException("Dieses Klangpaket ist beschädigt.", e); }
    }

    /// <summary>Fertig umgerechnete Klänge, noch in keinem Spiel.</summary>
    public sealed record Vorrat(List<PixelKlang> Klaenge, List<string> Hinweise);
    static Vorrat Bau(List<Quelle> l, int schleifen, bool musik)
    {
        if (l.Count == 0) throw new InvalidDataException("Darin ist kein kurzer Klang mit Ereignis. Leg in „Spiel-Sound & Musik“ zuerst eines an.");
        var h = new List<string>(); if (l.Any(q => q.Varianten.Any(v => v.Lang))) h.Add("Lange Klänge enden nach 3 Sekunden."); if (schleifen > 0) h.Add(schleifen == 1 ? "1 Dauerklang ist nicht dabei." : $"{schleifen} Dauerklänge sind nicht dabei."); if (musik) h.Add("Die Musik ist nicht dabei.");
        return new([.. l.Select(q => new PixelKlang { Id = BizJson.NewId("t"), Name = q.Name == "" ? "Klang" : Kurz(q.Name, 40), Daten = [.. q.Varianten.Select(v => v.Pcm)], Lizenz = Kurz(string.Join("; ", q.Varianten.Select(v => v.Lizenz).Distinct()), 400) })], h);
    }

    /// <summary>Nimmt Klänge dazu und belegt nur Ereignisse, die noch den eigenen Klang haben. Ersetzt nie etwas. Liefert, was neu belegt ist.</summary>
    public List<string> Dazu(Vorrat v)
    {
        var neu = new List<PixelKlang>(); foreach (var k in v.Klaenge) if (Klaenge.FirstOrDefault(x => x.Name == k.Name && x.Lizenz == k.Lizenz && x.Daten.SequenceEqual(k.Daten)) is { } da) neu.Add(da); else { Klaenge.Add(k); neu.Add(k); }
        var belegt = new List<string>();
        foreach (var e in Ereignisse)
            if (!Zuordnung.ContainsKey(e.Id) && neu.FirstOrDefault(k => e.Worte.Any(w => k.Name.Contains(w, StringComparison.OrdinalIgnoreCase)) && !Zuordnung.ContainsValue(k.Id)) is { } t) { Zuordnung[e.Id] = t.Id; belegt.Add(e.Name); }
        return belegt;
    }
    public int Aufraeumen() => Klaenge.RemoveAll(k => !Zuordnung.ContainsValue(k.Id));
}

/// <summary>Mischt die Klänge im Studio. Läuft als endlose Tonquelle; <see cref="Spiele"/> ist aus jedem Thread erlaubt.</summary>
public sealed class PixelMischer : IPcmSource
{
    readonly float[][][] _k; readonly int[] _naechste = new int[PixelTon.Ereignisse.Length]; readonly List<(float[] D, int P)> _an = []; readonly Lock _tor = new();
    public PixelMischer(PixelTon t) => _k = [.. t.Daten().Select(v => v.Select(x => { var b = Convert.FromBase64String(x); var f = new float[b.Length / 2]; for (var i = 0; i < f.Length; i++) f[i] = BitConverter.ToInt16(b, i * 2) / 32768f; return f; }).ToArray())];
    public int Rate => PixelTon.Rate; public int Channels => 1; public double Seconds => 86400; public void Seek(double seconds) { } public void Dispose() { }
    public int Stimmen { get { lock (_tor) return _an.Count; } }
    public void Spiele(int bits)
    {
        lock (_tor) for (var i = 0; i < _k.Length; i++) if ((bits >> i & 1) != 0 && _k[i].Length > 0) { if (_an.Count >= 12) _an.RemoveAt(0); _an.Add((_k[i][_naechste[i]++ % _k[i].Length], 0)); }
    }
    public int Read(float[] buffer, int offset, int count)
    {
        lock (_tor)
        {
            Array.Clear(buffer, offset, count);
            for (var s = _an.Count - 1; s >= 0; s--) { var (d, p) = _an[s]; var n = Math.Min(count, d.Length - p); for (var i = 0; i < n; i++) buffer[offset + i] += d[p + i]; if (p + n >= d.Length) _an.RemoveAt(s); else _an[s] = (d, p + n); }
            for (var i = 0; i < count; i++) buffer[offset + i] = Math.Clamp(buffer[offset + i], -1f, 1f);
        }
        return count;
    }
}
