// Kleiner Spiele-Server: Bestenlisten, Spieler, Spielstände und Räume. Nur .NET, keine Fremdpakete.
// Dieselbe Datei läuft im Studio „Spiele-Server & Bestenlisten“ und im exportierten Projekt.
using System.Collections.Concurrent;
using System.Net;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SpielServer;

public sealed class Liste
{
    public string Id { get; set; } = "punkte";
    /// <summary>Unter diesem Namen liegen die Punkte in der Datei. Er bleibt gleich, wenn sich die Kennung ändert. Leer heißt: wie die Kennung.</summary>
    public string Ablage { get; set; } = "";
    internal string Ort => string.IsNullOrEmpty(Ablage) ? Id : Ablage;
    public string Name { get; set; } = "Punkte";
    /// <summary>true: mehr ist besser. false: weniger ist besser, zum Beispiel Zeit.</summary>
    public bool Hoeher { get; set; } = true;
    /// <summary>best, letzter oder summe.</summary>
    public string Modus { get; set; } = "best";
    public long Min { get; set; }
    public long Max { get; set; } = 1_000_000;
    /// <summary>Höchster glaubhafter Zuwachs je Sekunde Spielzeit, 0 = keine Prüfung.</summary>
    public double JeSekunde { get; set; }
    /// <summary>So lange dauert ein Lauf mindestens.</summary>
    public double MinSekunden { get; set; }
}

public sealed class Einstellungen
{
    public string Name { get; set; } = "Mein Spiel";
    public List<Liste> Listen { get; set; } = [];
    /// <summary>Punktmeldungen je Spieler und Minute.</summary>
    public int MeldungenJeMinute { get; set; } = 20;
    /// <summary>Alle Anfragen je Gerät und Minute.</summary>
    public int AnfragenJeMinute { get; set; } = 300;
    /// <summary>Neue Spieler je Gerät und Stunde.</summary>
    public int NeueJeStunde { get; set; } = 20;
    public int StandKb { get; set; } = 64;
    public int RaumSpieler { get; set; } = 4;
    public int LaufMinuten { get; set; } = 240;
    /// <summary>Wann Tag und Woche wechseln.</summary>
    public string Zeitzone { get; set; } = "Europe/Berlin";
    /// <summary>Webseiten, die den Server aus dem Browser nutzen dürfen. Seiten von diesem PC (http://127.0.0.1 oder localhost) gehen immer, solange der Server nur lokal lauscht. Als Datei geöffnete Seiten gehen nie: Sie melden sich als „null“, und das kann auch eine fremde Webseite. Leg solche Spiele in den Ordner www.</summary>
    public List<string> Webseiten { get; set; } = [];
    public List<string> GesperrteWoerter { get; set; } = [];
    /// <summary>true nur hinter einem eigenen Webserver, der X-Forwarded-For selbst setzt.</summary>
    public bool HinterWebserver { get; set; }
}

public sealed record Wert(long Punkte, DateTimeOffset Zeit);
public sealed record Platz(int Rang, string Spieler, string Name, long Punkte, DateTimeOffset Zeit);
public sealed record SpielerInfo(string Id, string Name, bool Gesperrt, DateTimeOffset Seit, int Eintraege);
public sealed record Abgelehnt(DateTimeOffset Zeit, string Spieler, string Name, string Liste, long Punkte, string Grund);
public sealed class RegelException(int status, string text) : Exception(text) { public int Status => status; }

/// <summary>Alle Daten im Speicher, jede Änderung sofort als Zeile in journal.jsonl. Löschen schreibt die Datei neu, damit nichts Persönliches liegen bleibt.</summary>
public sealed class Spielbuch : IDisposable
{
    sealed class Person { public string Id = "", Name = "", Schluessel = ""; public bool Gesperrt; public DateTimeOffset Seit; public Dictionary<string, (string Daten, int Nr, DateTimeOffset Zeit)> Staende = []; public Queue<DateTimeOffset> Meldungen = new(), Sicherungen = new(); }
    sealed class Topf { public readonly Dictionary<string, Wert> Werte = []; public List<(string Id, Wert W)>? Sortiert; public Dictionary<string, int>? Rang; }
    const int MaxSpieler = 200_000, MaxZeile = 8_000_000, SicherungenJeMinute = 30; const long MaxStaende = 512L << 20, Wachstum = 16L << 20;
    long _staende, _grund;
    readonly object _tor = new(); readonly Einstellungen _e; readonly TimeZoneInfo _zone; readonly byte[] _geheim; readonly string _datei; readonly FileStream _sperre; FileStream _schreiber = null!; bool _zu;
    readonly List<JsonObject> _offen = []; // Punktzeilen einer Liste, die gerade fehlt. Sie bleiben in der Datei, bis die Liste wieder da ist oder jemand sie löscht.
    readonly Dictionary<string, Person> _spieler = []; readonly Dictionary<string, string> _namen = new(StringComparer.Ordinal); readonly Dictionary<string, Topf> _toepfe = []; readonly Dictionary<string, DateTimeOffset> _benutzt = []; readonly LinkedList<Abgelehnt> _abgelehnt = new();
    public Func<DateTimeOffset> Uhr { get; }
    public Einstellungen Einstellungen => _e;

    public Spielbuch(Einstellungen e, string ordner, byte[] geheim, Func<DateTimeOffset>? uhr = null)
    {
        Uhr = uhr ?? (() => DateTimeOffset.UtcNow); if (geheim.Length < 32) throw new ArgumentException("Der Schlüssel ist zu kurz."); if (Pruefen(e) is { } f) throw new InvalidDataException(f); _e = e; _geheim = geheim; _zone = TimeZoneInfo.FindSystemTimeZoneById(e.Zeitzone); Directory.CreateDirectory(ordner); _datei = Path.Combine(ordner, "journal.jsonl");
        try { _sperre = new FileStream(Path.Combine(ordner, "sperre"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose); } catch (IOException x) { throw new IOException("Dieser Datenordner wird schon von einem laufenden Server benutzt.", x); }
        try { Laden(); _schreiber = Neu(); } catch { _sperre.Dispose(); throw; }
    }

    public static string? Pruefen(Einstellungen e)
    {
        if (e.Listen.Count is 0 or > 20) return "Der Server braucht 1 bis 20 Bestenlisten."; if (e.Listen.Select(l => l.Id).Distinct().Count() != e.Listen.Count) return "Zwei Bestenlisten haben dieselbe Kennung."; if (e.Listen.Select(l => l.Ort).Distinct().Count() != e.Listen.Count) return "Zwei Bestenlisten haben dieselbe Ablage."; if (!TimeZoneInfo.TryFindSystemTimeZoneById(e.Zeitzone, out _)) return $"Die Zeitzone „{e.Zeitzone}“ kennt dieser Rechner nicht.";
        foreach (var l in e.Listen) { if (!Regex.IsMatch(l.Id, @"\A[a-z0-9][a-z0-9-]{0,29}\z")) return $"„{l.Id}“ geht nicht als Kennung. Erlaubt sind kleine Buchstaben, Ziffern und Bindestrich."; if (!Regex.IsMatch(l.Ort, @"\A[a-z0-9][a-z0-9-]{0,29}\z")) return $"„{l.Ort}“ geht nicht als Ablage."; if (l.Min > l.Max) return $"Bei „{l.Name}“ ist der kleinste Wert größer als der größte."; if (Math.Max(Math.Abs((decimal)l.Min), Math.Abs((decimal)l.Max)) > 9_007_199_254_740_991m) return $"Bei „{l.Name}“ ist eine Grenze zu groß für Browserspiele."; if (l.Modus is not ("best" or "letzter" or "summe")) return $"Bei „{l.Name}“ fehlt, was zählt."; if (!double.IsFinite(l.JeSekunde) || l.JeSekunde < 0 || !double.IsFinite(l.MinSekunden) || l.MinSekunden is < 0 or > 86400) return $"Bei „{l.Name}“ passt ein Grenzwert nicht."; }
        return e.MeldungenJeMinute is < 1 or > 100_000 || e.AnfragenJeMinute is < 1 or > 10_000_000 || e.NeueJeStunde is < 1 or > 1_000_000 || e.StandKb is < 1 or > 1024 || e.RaumSpieler is < 2 or > 16 || e.LaufMinuten is < 1 or > 1440 ? "Eine Begrenzung liegt außerhalb des erlaubten Bereichs." : null;
    }

    // ---------------- Spieler ----------------

    static string Zufall(int n) => Convert.ToHexString(RandomNumberGenerator.GetBytes(n)).ToLowerInvariant();
    static string Hash(string t) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(t)));
    static string Faltung(string n) => n.Normalize(NormalizationForm.FormKC).ToLowerInvariant();
    string NamePruefen(string? n)
    {
        n = Regex.Replace((n ?? "").Trim(), " +", " "); if (n.Length > 80) throw new RegelException(400, "Der Name ist zu lang."); try { n = n.Normalize(NormalizationForm.FormC); } catch (ArgumentException) { throw new RegelException(400, "Der Name enthält ungültige Zeichen."); } if (!Regex.IsMatch(n, @"\A[\p{L}\p{M}\p{N} _.\-]{2,20}\z")) throw new RegelException(400, "Der Name braucht 2 bis 20 Zeichen: Buchstaben, Ziffern, Leerzeichen, Punkt, Binde- oder Unterstrich."); var f = Faltung(n); return _e.GesperrteWoerter.Any(w => w.Trim().Length > 0 && f.Contains(Faltung(w.Trim()), StringComparison.Ordinal)) ? throw new RegelException(400, "Dieser Name ist nicht erlaubt.") : n;
    }
    public (string Id, string Schluessel, string Name) Anmelden(string? name)
    {
        var n = NamePruefen(name); lock (_tor) { if (_spieler.Count >= MaxSpieler) throw new RegelException(503, "Der Server ist voll."); if (_namen.ContainsKey(Faltung(n))) throw new RegelException(409, "Diesen Namen gibt es schon."); var s = Zufall(24); var p = new Person { Id = Zufall(8), Name = n, Schluessel = Hash(s), Seit = Uhr() }; Schreiben(ZSpieler(p)); _spieler[p.Id] = p; _namen[Faltung(n)] = p.Id; return (p.Id, s, n); }
    }
    /// <summary>Wirft 401 bei falscher Anmeldung und 403 bei gesperrten Spielern.</summary>
    public string Wer(string? id, string? schluessel, bool gesperrtOk = false)
    {
        lock (_tor) { if (id is null || schluessel is null || schluessel.Length > 200 || !_spieler.TryGetValue(id, out var p) || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(p.Schluessel), Encoding.ASCII.GetBytes(Hash(schluessel)))) throw new RegelException(401, "Anmeldung ungültig."); return p.Gesperrt && !gesperrtOk ? throw new RegelException(403, "Dieser Spieler ist gesperrt.") : p.Id; }
    }
    public string NameVon(string id) { lock (_tor) return _spieler.TryGetValue(id, out var p) ? p.Name : ""; }
    public void Umbenennen(string id, string? name) { var n = NamePruefen(name); lock (_tor) { var p = _spieler[id]; if (_namen.TryGetValue(Faltung(n), out var da) && da != id) throw new RegelException(409, "Diesen Namen gibt es schon."); var alt = p.Name; p.Name = n; try { Verdichten(); } catch { p.Name = alt; throw; } _namen.Remove(Faltung(alt)); _namen[Faltung(n)] = id; } }
    public void Loeschen(string id)
    {
        lock (_tor) { if (!_spieler.Remove(id, out var p)) throw new RegelException(404, "Diesen Spieler gibt es nicht."); _namen.Remove(Faltung(p.Name)); foreach (var t in _toepfe.Values) if (t.Werte.Remove(id)) t.Sortiert = null; _offen.RemoveAll(z => (string?)z["s"] == id); for (var n = _abgelehnt.First; n is not null;) { var w = n.Next; if (n.Value.Spieler == id) _abgelehnt.Remove(n); n = w; } _staende -= p.Staende.Values.Sum(g => Bytes(g.Daten)); Verdichten(); }
    }
    public void Sperren(string id, bool an) { lock (_tor) { if (!_spieler.TryGetValue(id, out var p)) throw new RegelException(404, "Diesen Spieler gibt es nicht."); Schreiben(new JsonObject { ["a"] = "x", ["s"] = id, ["an"] = an }); p.Gesperrt = an; foreach (var t in _toepfe.Values) t.Sortiert = null; } }
    public List<SpielerInfo> Spieler(string suche = "", int max = 200) { var f = Faltung(suche.Trim()); lock (_tor) return [.. _spieler.Values.Where(p => f.Length == 0 || Faltung(p.Name).Contains(f, StringComparison.Ordinal)).OrderByDescending(p => p.Seit).Take(max).Select(p => new SpielerInfo(p.Id, p.Name, p.Gesperrt, p.Seit, _toepfe.Count(t => t.Key.EndsWith("|immer", StringComparison.Ordinal) && t.Value.Werte.ContainsKey(p.Id))))]; }
    public int Anzahl { get { lock (_tor) return _spieler.Count; } }
    public List<Abgelehnt> Auffaellig() { lock (_tor) return [.. _abgelehnt]; }
    /// <summary>Alles, was über einen Spieler gespeichert ist. Der Schlüssel liegt nur als Prüfwert vor.</summary>
    public JsonObject Auskunft(string id)
    {
        lock (_tor) { if (!_spieler.TryGetValue(id, out var p)) throw new RegelException(404, "Diesen Spieler gibt es nicht."); return new() { ["id"] = p.Id, ["name"] = p.Name, ["seit"] = p.Seit.ToString("O"), ["gesperrt"] = p.Gesperrt, ["punkte"] = new JsonArray([.. _toepfe.Where(t => t.Value.Werte.ContainsKey(id)).Select(t => (JsonNode)new JsonObject { ["liste"] = Kennung(t.Key.Split('|')[0]), ["zeitraum"] = t.Key.Split('|')[1], ["punkte"] = t.Value.Werte[id].Punkte, ["zeit"] = t.Value.Werte[id].Zeit.ToString("O") }), .. _offen.Where(z => (string?)z["s"] == id).Select(z => (JsonNode)new JsonObject { ["liste"] = (string?)z["l"], ["zeitraum"] = "lauf", ["punkte"] = (long)z["w"]!, ["zeit"] = DateTimeOffset.FromUnixTimeMilliseconds((long)z["t"]!).ToString("O") })]), ["staende"] = new JsonArray([.. p.Staende.Select(s => (JsonNode)new JsonObject { ["platz"] = s.Key, ["nr"] = s.Value.Nr, ["zeit"] = s.Value.Zeit.ToString("O"), ["daten"] = s.Value.Daten })]), ["abgelehnt"] = new JsonArray([.. _abgelehnt.Where(a => a.Spieler == id).Select(a => (JsonNode)new JsonObject { ["zeit"] = a.Zeit.ToString("O"), ["liste"] = a.Liste, ["punkte"] = a.Punkte, ["grund"] = a.Grund })]) }; }
    }

    // ---------------- Läufe und Punkte ----------------

    string Kennung(string ort) => _e.Listen.FirstOrDefault(l => l.Ort == ort)?.Id ?? ort;
    Liste ListeVon(string? id) => _e.Listen.FirstOrDefault(l => l.Id == id) ?? throw new RegelException(404, "Diese Bestenliste gibt es nicht.");
    string Siegel(string t) => Convert.ToHexString(HMACSHA256.HashData(_geheim, Encoding.UTF8.GetBytes(t))).ToLowerInvariant();
    /// <summary>Beginn eines Laufs. Der Zettel ist vom Server unterschrieben, gilt einmal und nur für diesen Spieler und diese Liste.</summary>
    public string Lauf(string spieler, string? liste) { var t = $"{ListeVon(liste).Id}.{spieler}.{Uhr().ToUnixTimeMilliseconds()}.{Zufall(8)}"; return t + "." + Siegel(t); }
    public (int Rang, long Punkte, bool Neu) Melden(string spieler, string? lauf, long punkte)
    {
        var jetzt = Uhr(); lock (_tor)
        {
            if (!_spieler.TryGetValue(spieler, out var p)) throw new RegelException(401, "Anmeldung ungültig."); var teile = (lauf ?? "").Split('.'); Liste? l = null; Exception Nein(int code, string grund) { _abgelehnt.AddFirst(new Abgelehnt(jetzt, p.Id, p.Name, l?.Id ?? "", punkte, grund)); while (_abgelehnt.Count > 200) _abgelehnt.RemoveLast(); return new RegelException(code, grund); }
            while (p.Meldungen.TryPeek(out var alt) && jetzt - alt > TimeSpan.FromMinutes(1)) p.Meldungen.Dequeue(); if (p.Meldungen.Count >= _e.MeldungenJeMinute) throw Nein(429, "Zu viele Meldungen. Warte eine Minute."); p.Meldungen.Enqueue(jetzt);
            if (teile.Length != 5 || lauf!.Length > 300 || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(teile[4]), Encoding.ASCII.GetBytes(Siegel(string.Join('.', teile[..4]))))) throw Nein(400, "Der Lauf ist nicht vom Server unterschrieben."); if (teile[1] != spieler) throw Nein(400, "Der Lauf gehört einem anderen Spieler."); l = ListeVon(teile[0]);
            var start = DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(teile[2], System.Globalization.CultureInfo.InvariantCulture)); var dauer = (jetzt - start).TotalSeconds; if (dauer < 0 || dauer > _e.LaufMinuten * 60) throw Nein(400, "Der Lauf ist abgelaufen."); if (_benutzt.ContainsKey(teile[3])) throw Nein(409, "Dieser Lauf wurde schon gemeldet.");
            if (punkte < l.Min || punkte > l.Max) throw Nein(422, "Der Wert liegt außerhalb der Grenzen."); if (dauer < l.MinSekunden) throw Nein(422, "Der Lauf war zu kurz."); if (l.JeSekunde > 0 && l.Hoeher && punkte - Math.Max(0, l.Min) > l.JeSekunde * (dauer + 1)) throw Nein(422, "So viele Punkte sind in dieser Zeit nicht möglich.");
            var vorher = TopfVon(l, "immer").Werte.GetValueOrDefault(spieler); Schreiben(new JsonObject { ["a"] = "p", ["l"] = l.Ort, ["s"] = spieler, ["w"] = punkte, ["t"] = jetzt.ToUnixTimeMilliseconds(), ["n"] = teile[3] }); Buchen(l, spieler, punkte, jetzt); _benutzt[teile[3]] = start; if (_benutzt.Count > 5000 && _benutzt.Count % 1000 == 0) foreach (var k in _benutzt.Where(x => jetzt - x.Value > TimeSpan.FromMinutes(_e.LaufMinuten + 1)).Select(x => x.Key).ToList()) _benutzt.Remove(k);
            var nun = TopfVon(l, "immer").Werte[spieler]; Pflegen(); return (Rang(l, "immer", spieler), nun.Punkte, vorher != nun);
        }
    }
    string Zeitraum(string art, DateTimeOffset t) { var d = TimeZoneInfo.ConvertTime(t, _zone).Date; return art switch { "immer" => "immer", "tag" => "T" + d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), "woche" => "W" + d.AddDays(-(((int)d.DayOfWeek + 6) % 7)).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), _ => throw new RegelException(400, "Zeitraum ist tag, woche oder immer.") }; }
    Topf TopfVon(string key) { if (!_toepfe.TryGetValue(key, out var t)) _toepfe[key] = t = new(); return t; }
    Topf TopfVon(Liste l, string zeitraum) => TopfVon(l.Ort + "|" + zeitraum);
    void Buchen(Liste l, string spieler, long punkte, DateTimeOffset zeit)
    {
        foreach (var art in new[] { "immer", "woche", "tag" }) { var t = TopfVon(l, Zeitraum(art, zeit)); var da = t.Werte.GetValueOrDefault(spieler); if (da is not null && l.Modus == "best" && (l.Hoeher ? punkte <= da.Punkte : punkte >= da.Punkte)) continue; t.Werte[spieler] = new(da is not null && l.Modus == "summe" ? Math.Clamp(da.Punkte + punkte, -9_007_199_254_740_991, 9_007_199_254_740_991) : punkte, zeit); t.Sortiert = null; }
    }
    List<(string Id, Wert W)> Sortiert(Liste l, string zeitraum)
    {
        if (!_toepfe.TryGetValue(l.Ort + "|" + zeitraum, out var t)) return []; if (t.Sortiert is { } s) return s; s = [.. t.Werte.Where(x => _spieler.TryGetValue(x.Key, out var p) && !p.Gesperrt).Select(x => (x.Key, x.Value))]; s.Sort((a, b) => a.W.Punkte != b.W.Punkte ? l.Hoeher ? b.W.Punkte.CompareTo(a.W.Punkte) : a.W.Punkte.CompareTo(b.W.Punkte) : a.W.Zeit != b.W.Zeit ? a.W.Zeit.CompareTo(b.W.Zeit) : string.CompareOrdinal(a.Id, b.Id)); t.Rang = s.Select((x, i) => (x.Id, i)).ToDictionary(x => x.Id, x => x.i); return t.Sortiert = s;
    }
    int Rang(Liste l, string zeitraum, string spieler) { Sortiert(l, zeitraum); return _toepfe.TryGetValue(l.Ort + "|" + zeitraum, out var t) && t.Rang is { } r && r.TryGetValue(spieler, out var i) ? i + 1 : 0; }
    /// <summary>Oberste Plätze oder die Plätze rund um einen Spieler.</summary>
    public List<Platz> Plaetze(string? liste, string art = "immer", int anzahl = 10, string? um = null)
    {
        lock (_tor) { var l = ListeVon(liste); var z = Zeitraum(art, Uhr()); var s = Sortiert(l, z); anzahl = Math.Clamp(anzahl, 1, 100); var ab = 0; if (um is not null) { var r = Rang(l, z, um); if (r == 0) return []; ab = Math.Clamp(r - 1 - anzahl / 2, 0, Math.Max(0, s.Count - anzahl)); } return [.. s.Skip(ab).Take(anzahl).Select((x, i) => new Platz(ab + i + 1, x.Id, _spieler[x.Id].Name, x.W.Punkte, x.W.Zeit))]; }
    }
    public void ListeLeeren(string? liste) { string o; lock (_tor) o = ListeVon(liste).Ort; AblageLeeren(o); }
    /// <summary>Löscht alle Punkte einer Ablage endgültig, auch wenn es die Bestenliste dazu nicht mehr gibt. Spieler und Spielstände bleiben.</summary>
    public void AblageLeeren(string ort) { lock (_tor) { foreach (var k in _toepfe.Keys.Where(k => k.StartsWith(ort + "|", StringComparison.Ordinal)).ToList()) _toepfe.Remove(k); _offen.RemoveAll(z => (string?)z["l"] == ort); Verdichten(); } }
    /// <summary>Gespeicherte Punkte, zu denen gerade keine Bestenliste gehört, mit der Zahl der Spieler.</summary>
    public List<(string Ort, int Spieler)> Verwaist() { lock (_tor) return [.. _toepfe.SelectMany(t => t.Value.Werte.Keys.Select(s => (Ort: t.Key.Split('|')[0], S: s))).Concat(_offen.Select(z => (Ort: (string)z["l"]!, S: (string)z["s"]!))).Where(x => _e.Listen.All(l => l.Ort != x.Ort)).GroupBy(x => x.Ort).Select(g => (g.Key, g.Select(x => x.S).Distinct().Count())).OrderBy(x => x.Key, StringComparer.Ordinal)]; }

    // ---------------- Spielstände ----------------

    static string PlatzPruefen(string? p) => p is not null && Regex.IsMatch(p, @"\A[a-z0-9]{1,16}\z") ? p : throw new RegelException(400, "Der Speicherplatz heißt zum Beispiel 1 oder auto.");
    static long Bytes(string? t) => t is null ? 0 : Encoding.UTF8.GetByteCount(t);
    /// <summary>Jede Sicherung kostet Platz und Schreibzeit, darum gilt eine Höchstzahl je Spieler.</summary>
    static void Takt(Person p, DateTimeOffset jetzt) { while (p.Sicherungen.TryPeek(out var alt) && jetzt - alt > TimeSpan.FromMinutes(1)) p.Sicherungen.Dequeue(); if (p.Sicherungen.Count >= SicherungenJeMinute) throw new RegelException(429, "Zu viele Sicherungen. Warte eine Minute."); p.Sicherungen.Enqueue(jetzt); }
    /// <summary>Speichert nur, wenn <paramref name="nr"/> noch stimmt. So überschreibt kein altes Gerät einen neueren Stand.</summary>
    public int StandSichern(string spieler, string? platz, string daten, int nr)
    {
        platz = PlatzPruefen(platz); if (Encoding.UTF8.GetByteCount(daten) > _e.StandKb * 1024) throw new RegelException(413, $"Der Spielstand ist größer als {_e.StandKb} KB."); lock (_tor) { var p = _spieler[spieler]; var da = p.Staende.TryGetValue(platz, out var s) ? s.Nr : 0; if (da != nr) throw new RegelException(409, "Es gibt schon einen neueren Spielstand. Lade ihn zuerst."); if (da == 0 && p.Staende.Count >= 5) throw new RegelException(409, "Mehr als 5 Spielstände gehen nicht."); var t = Uhr(); Takt(p, t); var mehr = Bytes(daten) - Bytes(s.Daten); if (mehr > 0 && _staende + mehr > MaxStaende) throw new RegelException(507, "Der Platz für Spielstände ist voll."); Schreiben(new JsonObject { ["a"] = "g", ["s"] = spieler, ["p"] = platz, ["d"] = daten, ["n"] = nr + 1, ["t"] = t.ToUnixTimeMilliseconds() }); p.Staende[platz] = (daten, nr + 1, t); _staende += mehr; Pflegen(); return nr + 1; }
    }
    public (string Daten, int Nr, DateTimeOffset Zeit)? Stand(string spieler, string? platz) { platz = PlatzPruefen(platz); lock (_tor) return _spieler[spieler].Staende.TryGetValue(platz, out var s) ? s : null; }
    public void StandWeg(string spieler, string? platz) { platz = PlatzPruefen(platz); lock (_tor) { var p = _spieler[spieler]; if (!p.Staende.ContainsKey(platz)) return; Takt(p, Uhr()); p.Staende.Remove(platz, out var s); _staende -= Bytes(s.Daten); Verdichten(); } }

    // ---------------- Datei ----------------

    static readonly JsonSerializerOptions Json = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static JsonObject ZSpieler(Person p) => new() { ["a"] = "s", ["s"] = p.Id, ["n"] = p.Name, ["k"] = p.Schluessel, ["t"] = p.Seit.ToUnixTimeMilliseconds(), ["x"] = p.Gesperrt };
    FileStream Neu() { var f = new FileStream(_datei, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read, 0); f.Seek(0, SeekOrigin.End); return f; }
    void Schreiben(JsonObject z) { if (_zu) throw new RegelException(503, "Der Server wird gerade beendet."); var ab = _schreiber.Position; try { _schreiber.Write(Encoding.UTF8.GetBytes(z.ToJsonString(Json) + "\n")); } catch (IOException) { _schreiber.SetLength(ab); _schreiber.Position = ab; throw; } /* keine halbe Zeile mitten in der Datei */ }
    /// <summary>Zeile für Zeile mit fester Höchstlänge. „Ganz“ heißt: Die Zeile endet mit einem Zeilenumbruch.</summary>
    static IEnumerable<(int Nr, string Text, bool Ganz)> Zeilen(string datei)
    {
        using var r = new StreamReader(datei, new UTF8Encoding(false, false)); var puffer = new char[65536]; var z = new StringBuilder(); var nr = 1; int n;
        while ((n = r.Read(puffer)) > 0)
            for (var i = 0; i < n;)
            {
                var ende = Array.IndexOf(puffer, '\n', i, n - i); var bis = ende < 0 ? n : ende; if (z.Length + bis - i > MaxZeile) throw new InvalidDataException($"Die Datei journal.jsonl ist in Zeile {nr} zu lang. Der Server hat nichts geändert.");
                z.Append(puffer, i, bis - i); i = bis + 1; if (ende < 0) continue; yield return (nr++, z.ToString(), true); z.Clear();
            }
        if (z.Length > 0) yield return (nr, z.ToString(), false);
    }
    void Laden()
    {
        if (!File.Exists(_datei)) return; foreach (var (nr, z, ganz) in Zeilen(_datei))
        {
            if (z.Length == 0) continue; try { Anwenden(JsonNode.Parse(z)!.AsObject()); }
            catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException or KeyNotFoundException or NullReferenceException or ArgumentException) { if (!ganz) break; /* halbe letzte Zeile nach Stromausfall */ throw new InvalidDataException($"Die Datei journal.jsonl ist in Zeile {nr} beschädigt. Der Server hat nichts geändert.", e); }
        }
        Aufraeumen(); Verdichten();
    }
    /// <summary>Vergangene Tage und Wochen fallen weg.</summary>
    void Aufraeumen() { var (tag, woche) = (Zeitraum("tag", Uhr()), Zeitraum("woche", Uhr())); foreach (var k in _toepfe.Keys.Where(k => !k.EndsWith("|immer", StringComparison.Ordinal) && k.Split('|') is [_, var z] && z != tag && z != woche).ToList()) _toepfe.Remove(k); }
    /// <summary>Die Datei wächst mit jeder Änderung. Ab einer festen Menge schreibt der Server sie neu; alles ist da schon gespeichert.</summary>
    void Pflegen()
    {
        if (_schreiber.Position - _grund <= Math.Max(Wachstum, _grund / 2)) return; Aufraeumen();
        try { Verdichten(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _grund = _schreiber.Position; /* nichts verloren: Die alte Datei gilt weiter, der nächste Versuch folgt */ }
    }
    void Anwenden(JsonObject z)
    {
        DateTimeOffset T() => DateTimeOffset.FromUnixTimeMilliseconds((long)z["t"]!); var s = (string?)z["s"] ?? ""; switch ((string?)z["a"])
        {
            case "s": { var p = new Person { Id = s, Name = (string)z["n"]!, Schluessel = (string)z["k"]!, Seit = T(), Gesperrt = (bool)z["x"]! }; _spieler.Add(s, p); _namen.Add(Faltung(p.Name), s); break; }
            case "x": _spieler[s].Gesperrt = (bool)z["an"]!; break;
            case "p": { var (ort, wert, zeit) = ((string)z["l"]!, (long)z["w"]!, T()); if (_spieler.ContainsKey(s)) if (_e.Listen.FirstOrDefault(l => l.Ort == ort) is { } li) Buchen(li, s, wert, zeit); else _offen.Add(z); } _benutzt[(string)z["n"]!] = T(); break;
            case "w": TopfVon((string)z["l"]!).Werte[s] = new((long)z["w"]!, T()); break;
            case "g": { var l = _spieler[s].Staende; var k = (string)z["p"]!; var d = (string)z["d"]!; _staende += Bytes(d) - Bytes(l.GetValueOrDefault(k).Daten); l[k] = (d, (int)z["n"]!, T()); break; }
            case "b": _benutzt[(string)z["n"]!] = T(); break;
            default: throw new FormatException("unbekannte Zeile");
        }
    }
    /// <summary>Schreibt den heutigen Stand als neue Datei und tauscht sie aus. Gelöschtes ist danach auch auf der Platte weg.</summary>
    void Verdichten()
    {
        var neu = _datei + ".neu"; using (var w = new StreamWriter(neu, false, new UTF8Encoding(false)) { NewLine = "\n" })
        {
            foreach (var p in _spieler.Values) { w.WriteLine(ZSpieler(p).ToJsonString(Json)); foreach (var (k, g) in p.Staende) w.WriteLine(new JsonObject { ["a"] = "g", ["s"] = p.Id, ["p"] = k, ["d"] = g.Daten, ["n"] = g.Nr, ["t"] = g.Zeit.ToUnixTimeMilliseconds() }.ToJsonString(Json)); }
            foreach (var (k, t) in _toepfe) foreach (var (s, x) in t.Werte) w.WriteLine(new JsonObject { ["a"] = "w", ["l"] = k, ["s"] = s, ["w"] = x.Punkte, ["t"] = x.Zeit.ToUnixTimeMilliseconds() }.ToJsonString(Json)); foreach (var z in _offen) w.WriteLine(z.ToJsonString(Json)); foreach (var (n, t) in _benutzt.Where(x => Uhr() - x.Value < TimeSpan.FromMinutes(_e.LaufMinuten + 1))) w.WriteLine(new JsonObject { ["a"] = "b", ["n"] = n, ["t"] = t.ToUnixTimeMilliseconds() }.ToJsonString(Json));
        }
        _schreiber?.Dispose(); try { File.Move(neu, _datei, true); } finally { if (_schreiber is not null) _schreiber = Neu(); } _grund = new FileInfo(_datei).Length;
    }
    public void Dispose() { lock (_tor) { if (_zu) return; _zu = true; _schreiber.Dispose(); _sperre.Dispose(); } }
}

/// <summary>Räume für Mehrspieler: Der Server reicht Nachrichten weiter und speichert sie nicht. Spielregeln prüft das Spiel, am besten beim Gastgeber.</summary>
sealed class Raeume(Spielbuch buch)
{
    sealed class Gast(string id, string name, WebSocket ws) { public string Id => id; public string Name => name; public WebSocket Ws => ws; public readonly SemaphoreSlim Tor = new(1, 1); }
    sealed class Raum(string von) { public string Von => von; public readonly List<Gast> Gaeste = []; public DateTimeOffset Leer = DateTimeOffset.UtcNow; }
    readonly Dictionary<string, Raum> _raeume = []; const string Zeichen = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public int Anzahl { get { lock (_raeume) return _raeume.Count; } }
    const int JeSpieler = 5; // Räume, die ein Spieler offen hält, und Räume, in denen er gleichzeitig ist
    public string Neu(string spieler) { lock (_raeume) { foreach (var k in _raeume.Where(r => r.Value.Gaeste.Count == 0 && DateTimeOffset.UtcNow - r.Value.Leer > TimeSpan.FromMinutes(2)).Select(r => r.Key).ToList()) _raeume.Remove(k); if (_raeume.Values.Count(r => r.Von == spieler) >= JeSpieler) throw new RegelException(429, $"Du hast schon {JeSpieler} Räume offen. Ein leerer Raum verschwindet nach zwei Minuten."); if (_raeume.Count >= 500) throw new RegelException(503, "Zu viele Räume offen."); string c; do c = RandomNumberGenerator.GetString(Zeichen, 6); while (_raeume.ContainsKey(c)); _raeume[c] = new(spieler); return c; } }
    static async Task Senden(Gast g, JsonObject o, CancellationToken ct)
    {
        using var zeit = CancellationTokenSource.CreateLinkedTokenSource(ct); zeit.CancelAfter(3000); try { await g.Tor.WaitAsync(zeit.Token); try { if (g.Ws.State == WebSocketState.Open) await g.Ws.SendAsync(Encoding.UTF8.GetBytes(o.ToJsonString()), WebSocketMessageType.Text, true, zeit.Token); } finally { g.Tor.Release(); } } catch (Exception e) when (e is OperationCanceledException or WebSocketException or ObjectDisposedException) { g.Ws.Abort(); }
    }
    static async Task<JsonObject?> Lesen(WebSocket ws, byte[] puffer, CancellationToken ct)
    {
        var n = 0; while (true) { var r = await ws.ReceiveAsync(new ArraySegment<byte>(puffer, n, puffer.Length - n), ct); if (r.MessageType != WebSocketMessageType.Text) return null; n += r.Count; if (r.EndOfMessage) break; if (n == puffer.Length) return null; } try { return JsonNode.Parse(Encoding.UTF8.GetString(puffer, 0, n), null, new() { MaxDepth = 16 }) as JsonObject; } catch (JsonException) { return null; }
    }
    static string? S(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
    public async Task Betreten(string code, WebSocket ws, CancellationToken ct)
    {
        var puffer = new byte[8192]; Gast? ich = null; Raum? raum = null; async Task Zu(string grund) { if (ws.State is WebSocketState.Open or WebSocketState.CloseReceived) { using var z = new CancellationTokenSource(2000); await ws.CloseOutputAsync(WebSocketCloseStatus.PolicyViolation, grund, z.Token); } }
        try
        {
            using (var zeit = CancellationTokenSource.CreateLinkedTokenSource(ct)) { zeit.CancelAfter(5000); var h = await Lesen(ws, puffer, zeit.Token); string id; try { id = buch.Wer(S(h?["id"]), S(h?["schluessel"])); } catch (RegelException e) { await Zu(e.Message); return; } ich = new(id, buch.NameVon(id), ws); }
            List<Gast> andere; string? nein = null; lock (_raeume) { if (!_raeume.TryGetValue(code, out raum)) nein = "Diesen Raum gibt es nicht."; else if (raum.Gaeste.Any(g => g.Id == ich.Id)) nein = "Du bist schon in diesem Raum."; else if (raum.Gaeste.Count >= buch.Einstellungen.RaumSpieler) nein = "Der Raum ist voll."; else if (_raeume.Values.Count(r => r.Gaeste.Any(g => g.Id == ich.Id)) >= JeSpieler) nein = "Du bist schon in zu vielen Räumen."; andere = nein is null ? [.. raum!.Gaeste] : []; if (nein is null) raum!.Gaeste.Add(ich); } if (nein is not null) { raum = null; await Zu(nein); return; }
            await Senden(ich, new() { ["typ"] = "willkommen", ["du"] = ich.Id, ["gastgeber"] = andere.Count == 0 ? ich.Id : andere[0].Id, ["spieler"] = new JsonArray([.. andere.Append(ich).Select(g => (JsonNode)new JsonObject { ["id"] = g.Id, ["name"] = g.Name })]) }, ct); foreach (var g in andere) await Senden(g, new() { ["typ"] = "dazu", ["id"] = ich.Id, ["name"] = ich.Name }, ct);
            var fenster = Environment.TickCount64; var zahl = 0; while (await Lesen(ws, puffer, ct) is { } m)
            {
                if (Environment.TickCount64 - fenster > 1000) (fenster, zahl) = (Environment.TickCount64, 0); if (++zahl > 60) { await Zu("Zu viele Nachrichten."); break; } var an = S(m["an"]); List<Gast> ziel; lock (_raeume) ziel = [.. raum!.Gaeste.Where(g => g != ich && (an is null || g.Id == an))]; foreach (var g in ziel) await Senden(g, new() { ["typ"] = "von", ["von"] = ich.Id, ["daten"] = m["daten"]?.DeepClone() }, ct);
            }
        }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException or IOException) { /* Verbindung weg: Abschied unten */ }
        finally
        {
            if (raum is not null && ich is not null) { List<Gast> rest; lock (_raeume) { raum.Gaeste.Remove(ich); raum.Leer = DateTimeOffset.UtcNow; rest = [.. raum.Gaeste]; } foreach (var g in rest) await Senden(g, new() { ["typ"] = "weg", ["id"] = ich.Id, ["gastgeber"] = rest[0].Id }, CancellationToken.None); }
            if (ws.State == WebSocketState.CloseReceived) try { using var z = new CancellationTokenSource(2000); await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", z.Token); } catch (Exception e) when (e is WebSocketException or OperationCanceledException or IOException) { /* Gegenseite ist schon weg */ }
        }
    }
    public void AlleZu() { lock (_raeume) foreach (var g in _raeume.Values.SelectMany(r => r.Gaeste)) g.Ws.Abort(); }
}

/// <summary>HTTP-Schicht. Ohne Verwaltungsschlüssel gibt es keine Verwaltung über das Netz.</summary>
public sealed class Server : IAsyncDisposable
{
    readonly WebApplication _app; readonly Raeume _raeume; public Spielbuch Buch { get; } public int Port { get; private set; } public int Raumzahl => _raeume.Anzahl;
    long _anfragen; public long Anfragen => Interlocked.Read(ref _anfragen);
    readonly ConcurrentDictionary<string, (long Fenster, int Zahl)> _zaehler = new();
    /// <summary>Höchstzahl je Zeitfenster. Adressen bleiben nur im Arbeitsspeicher.</summary>
    bool Frei(string key, int max, int sekunden) { var f = Environment.TickCount64 / 1000 / sekunden; if (_zaehler.Count > 50_000) _zaehler.Clear(); return _zaehler.AddOrUpdate(key, (f, 1), (_, a) => a.Fenster == f ? (f, a.Zahl + 1) : (f, 1)).Zahl <= max; }

    Server(WebApplication app, Spielbuch buch) { _app = app; Buch = buch; _raeume = new(buch); }
    /// <param name="port">0 sucht einen freien Port.</param>
    public static async Task<Server> Starten(Spielbuch buch, IPAddress adresse, int port, string? www, string? verwaltung, CancellationToken ct = default)
    {
        if (verwaltung is { Length: < 16 }) throw new ArgumentException("Der Verwaltungsschlüssel braucht mindestens 16 Zeichen."); var lokal = IPAddress.IsLoopback(adresse) && !buch.Einstellungen.HinterWebserver; var b = WebApplication.CreateSlimBuilder(); b.Logging.ClearProviders(); b.WebHost.ConfigureKestrel(k => { k.Listen(adresse, port); k.AddServerHeader = false; k.Limits.MaxRequestBodySize = 1_300_000; k.Limits.MaxConcurrentConnections = 2000; k.Limits.MaxConcurrentUpgradedConnections = 1000; k.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(10); }); b.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(3));
        var app = b.Build(); var s = new Server(app, buch); s.Wege(lokal, www is null ? null : Path.GetFullPath(www), verwaltung); try { await app.StartAsync(ct); } catch (IOException e) { await app.DisposeAsync(); throw new IOException($"Port {port} ist schon belegt. Nimm einen anderen.", e); } s.Port = new Uri(app.Urls.First().Replace("[::]", "127.0.0.1").Replace("0.0.0.0", "127.0.0.1")).Port; return s;
    }

    static bool Hiesig(string? host) => host is "127.0.0.1" or "localhost" or "[::1]" or "::1";
    /// <summary>„null“ senden lokale Dateien, aber auch jede fremde Seite in einem abgeschotteten Rahmen. Darum gilt es nie.</summary>
    bool Erlaubt(string herkunft, bool lokal) => herkunft != "null" && (Buch.Einstellungen.Webseiten.Any(w => string.Equals(w.TrimEnd('/'), herkunft, StringComparison.OrdinalIgnoreCase)) || lokal && Uri.TryCreate(herkunft, UriKind.Absolute, out var u) && Hiesig(u.Host));
    static async Task<JsonObject> Koerper(HttpContext c) { try { return await JsonNode.ParseAsync(c.Request.Body, null, new() { MaxDepth = 32 }, c.RequestAborted) as JsonObject ?? throw new RegelException(400, "Erwartet wird ein JSON-Objekt."); } catch (JsonException) { throw new RegelException(400, "Das ist kein gültiges JSON."); } }
    static string? S(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
    static long Zahl(JsonNode? n) => n is JsonValue v ? v.TryGetValue<long>(out var l) ? l : v.TryGetValue<double>(out var d) && d == Math.Truncate(d) && Math.Abs(d) < 9.1e15 ? (long)d : throw new RegelException(400, "Punkte sind eine ganze Zahl.") : throw new RegelException(400, "Punkte sind eine ganze Zahl.");
    string Wer(HttpContext c, bool gesperrtOk = false) => Buch.Wer(c.Request.Headers["X-Spieler"], c.Request.Headers.Authorization.ToString() is var a && a.StartsWith("Bearer ", StringComparison.Ordinal) ? a[7..] : null, gesperrtOk);
    string Adresse(HttpContext c) => (Buch.Einstellungen.HinterWebserver ? c.Request.Headers["X-Forwarded-For"].ToString().Split(',')[^1].Trim() : null) is { Length: > 0 and < 60 } v ? v : c.Connection.RemoteIpAddress?.ToString() ?? "";

    void Wege(bool lokal, string? www, string? verwaltung)
    {
        _app.Use(async (c, weiter) =>
        {
            Interlocked.Increment(ref _anfragen); var h = c.Response.Headers; h.XContentTypeOptions = "nosniff"; h["Referrer-Policy"] = "no-referrer"; h.CacheControl = "no-store"; async Task Fehler(int code, string text) { if (c.Response.HasStarted) return; c.Response.StatusCode = code; await c.Response.WriteAsJsonAsync(new JsonObject { ["fehler"] = text }); }
            try
            {
                if (lokal && !Hiesig(c.Request.Host.Host)) { await Fehler(421, "Dieser Server ist nur auf diesem PC erreichbar."); return; }
                if (c.Request.Headers.Origin.ToString() is { Length: > 0 } o && !string.Equals(o, $"{c.Request.Scheme}://{c.Request.Host}", StringComparison.OrdinalIgnoreCase) && !(Buch.Einstellungen.HinterWebserver && string.Equals(o, "https://" + c.Request.Host, StringComparison.OrdinalIgnoreCase))) { if (c.Request.Path.StartsWithSegments("/verwaltung") || !Erlaubt(o, lokal)) { await Fehler(403, "Diese Webseite darf den Server nicht nutzen."); return; } h.AccessControlAllowOrigin = o; h.Vary = "Origin"; if (HttpMethods.IsOptions(c.Request.Method)) { h.AccessControlAllowMethods = "GET, POST, PUT, DELETE"; h.AccessControlAllowHeaders = "Content-Type, Authorization, X-Spieler"; h.AccessControlMaxAge = "600"; c.Response.StatusCode = 204; return; } }
                if (!Frei("a" + Adresse(c), Buch.Einstellungen.AnfragenJeMinute, 60)) { h.RetryAfter = "60"; await Fehler(429, "Zu viele Anfragen. Warte eine Minute."); return; } await weiter();
            }
            catch (RegelException e) { await Fehler(e.Status, e.Message); }
            catch (BadHttpRequestException e) { await Fehler(e.StatusCode, "Die Anfrage ist ungültig oder zu groß."); }
            catch (IOException) when (!c.RequestAborted.IsCancellationRequested) { await Fehler(507, "Der Server kann gerade nicht speichern."); }
        });
        _app.UseWebSockets(new() { KeepAliveInterval = TimeSpan.FromSeconds(20), KeepAliveTimeout = TimeSpan.FromSeconds(20) }); static IResult J(JsonNode n, int code = 200) => Results.Text(n.ToJsonString(), "application/json", Encoding.UTF8, code); static JsonArray Feld(IEnumerable<JsonNode> l) => new([.. l]);

        _app.MapGet("/api", () => J(new JsonObject { ["name"] = Buch.Einstellungen.Name, ["listen"] = Feld(Buch.Einstellungen.Listen.Select(l => new JsonObject { ["id"] = l.Id, ["name"] = l.Name, ["hoeher"] = l.Hoeher })) }));
        _app.MapPost("/api/spieler", async (HttpContext c) => { var k = await Koerper(c); if (!Frei("n" + Adresse(c), Buch.Einstellungen.NeueJeStunde, 3600)) throw new RegelException(429, "Von diesem Gerät kamen zu viele neue Spieler. Versuch es später."); var (id, s, n) = Buch.Anmelden(S(k["name"])); return J(new JsonObject { ["id"] = id, ["schluessel"] = s, ["name"] = n }, 201); });
        _app.MapGet("/api/spieler", (HttpContext c) => J(Buch.Auskunft(Wer(c, true)))); _app.MapDelete("/api/spieler", (HttpContext c) => { Buch.Loeschen(Wer(c, true)); return Results.NoContent(); });
        _app.MapPut("/api/spieler", async (HttpContext c) => { var w = Wer(c); var n = S((await Koerper(c))["name"]); if (!Frei("u" + w, 5, 3600)) throw new RegelException(429, "Der Name lässt sich nur fünfmal je Stunde ändern."); Buch.Umbenennen(w, n); return J(new JsonObject { ["name"] = Buch.NameVon(w) }); });
        _app.MapPost("/api/lauf", async (HttpContext c) => { var w = Wer(c); return J(new JsonObject { ["lauf"] = Buch.Lauf(w, S((await Koerper(c))["liste"])) }); });
        _app.MapPost("/api/punkte", async (HttpContext c) => { var w = Wer(c); var k = await Koerper(c); var (rang, p, neu) = Buch.Melden(w, S(k["lauf"]), Zahl(k["punkte"])); return J(new JsonObject { ["rang"] = rang, ["punkte"] = p, ["neu"] = neu }); });
        _app.MapGet("/api/listen/{id}", (string id, string? zeit, int? anzahl, string? um) => J(Feld(Buch.Plaetze(id, zeit ?? "immer", anzahl ?? 10, um).Select(p => new JsonObject { ["rang"] = p.Rang, ["spieler"] = p.Spieler, ["name"] = p.Name, ["punkte"] = p.Punkte, ["zeit"] = p.Zeit.ToString("O") }))));
        _app.MapGet("/api/stand/{platz}", (HttpContext c, string platz) => Buch.Stand(Wer(c), platz) is { } s ? J(new JsonObject { ["daten"] = s.Daten, ["nr"] = s.Nr, ["zeit"] = s.Zeit.ToString("O") }) : J(new JsonObject { ["fehler"] = "Hier ist noch nichts gespeichert." }, 404));
        _app.MapPut("/api/stand/{platz}", async (HttpContext c, string platz) => { var w = Wer(c); var k = await Koerper(c); return J(new JsonObject { ["nr"] = Buch.StandSichern(w, platz, S(k["daten"]) ?? throw new RegelException(400, "„daten“ ist ein Text."), (int)Math.Clamp(k["nr"] is null ? 0 : Zahl(k["nr"]), 0, int.MaxValue - 1)) }); }); _app.MapDelete("/api/stand/{platz}", (HttpContext c, string platz) => { Buch.StandWeg(Wer(c), platz); return Results.NoContent(); });
        _app.MapPost("/api/raum", (HttpContext c) => { var w = Wer(c); return J(new JsonObject { ["raum"] = _raeume.Neu(w) }, 201); }); _app.MapGet("/api/raum/{code}", async (HttpContext c, string code) => { if (!c.WebSockets.IsWebSocketRequest) throw new RegelException(400, "Räume laufen über WebSocket."); using var ws = await c.WebSockets.AcceptWebSocketAsync(); await _raeume.Betreten(code.ToUpperInvariant(), ws, c.RequestAborted); });

        if (verwaltung is not null)
        {
            void Darf(HttpContext c) { var a = c.Request.Headers.Authorization.ToString(); if (!Frei("v" + Adresse(c), 60, 60)) throw new RegelException(429, "Zu viele Versuche. Warte eine Minute."); if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(a)), SHA256.HashData(Encoding.UTF8.GetBytes("Bearer " + verwaltung)))) throw new RegelException(401, "Der Verwaltungsschlüssel stimmt nicht."); }
            _app.MapGet("/verwaltung/spieler", (HttpContext c, string? suche) => { Darf(c); return J(Feld(Buch.Spieler(suche ?? "").Select(p => new JsonObject { ["id"] = p.Id, ["name"] = p.Name, ["gesperrt"] = p.Gesperrt, ["seit"] = p.Seit.ToString("O") }))); }); _app.MapGet("/verwaltung/auffaellig", (HttpContext c) => { Darf(c); return J(Feld(Buch.Auffaellig().Select(a => new JsonObject { ["zeit"] = a.Zeit.ToString("O"), ["spieler"] = a.Spieler, ["name"] = a.Name, ["liste"] = a.Liste, ["punkte"] = a.Punkte, ["grund"] = a.Grund }))); });
            _app.MapPost("/verwaltung/sperren/{id}", (HttpContext c, string id) => { Darf(c); Buch.Sperren(id, true); return Results.NoContent(); }); _app.MapPost("/verwaltung/freigeben/{id}", (HttpContext c, string id) => { Darf(c); Buch.Sperren(id, false); return Results.NoContent(); }); _app.MapDelete("/verwaltung/spieler/{id}", (HttpContext c, string id) => { Darf(c); Buch.Loeschen(id); return Results.NoContent(); });
        }
        if (www is not null) _app.MapGet("/{datei?}", (HttpContext c, string? datei) =>
        {
            datei ??= "index.html"; if (!Regex.IsMatch(datei, @"\A[\p{L}\p{N}_-][\p{L}\p{N} ._-]{0,100}\.(html|js|css|json|png|jpg|webp|gif|svg|ico|mp3|ogg|wav|woff2)\z") || !File.Exists(Path.Combine(www, datei))) return J(new JsonObject { ["fehler"] = "Nicht gefunden." }, 404); c.Response.Headers.ContentSecurityPolicy = "default-src 'self'; style-src 'self' 'unsafe-inline'; script-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; media-src 'self' data: blob:; font-src 'self' data:; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
            return Results.File(Path.Combine(www, datei), Path.GetExtension(datei) switch { ".js" => "text/javascript; charset=utf-8", ".css" => "text/css; charset=utf-8", ".png" => "image/png", ".svg" => "image/svg+xml", ".json" => "application/json", ".jpg" => "image/jpeg", ".webp" => "image/webp", ".gif" => "image/gif", ".ico" => "image/x-icon", ".mp3" => "audio/mpeg", ".ogg" => "audio/ogg", ".wav" => "audio/wav", ".woff2" => "font/woff2", _ => "text/html; charset=utf-8" });
        });
    }
    public Task Warten() => _app.WaitForShutdownAsync();
    public async ValueTask DisposeAsync() { _raeume.AlleZu(); await _app.StopAsync(); await _app.DisposeAsync(); Buch.Dispose(); }
}
