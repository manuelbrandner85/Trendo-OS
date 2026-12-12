using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using SpielServer;
using Trendo.Core;
using Trendo.Core.Entwickeln.Server;
using Trendo.Core.Entwickeln.Spielserver;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0825c (Etappe 0.9.142 „Entwickeln“): Studio „Spiele-Server &amp; Bestenlisten“ (STUDIO-GAMESERVER-01). Der Server läuft nur auf 127.0.0.1 und endet mit dem Dokument.
/// Dieselbe Quelldatei steckt im exportierten Projekt. Spielerdaten liegen im Arbeitsordner, der Schlüssel im Geheimnis-Speicher, nie im Dokument.</summary>
public partial class MainWindow
{
    public const string SpielserverKey = "spielserver-programm";
    public const string SpielserverStudio = "STUDIO-GAMESERVER-01";
    private void InitSpielserver() => RegisterProgram(FachTabs, GsSpec(), "spieleserver", "spiele-server", "bestenliste", "bestenlisten", "highscore", "leaderboard", "mehrspieler", "multiplayer", "spielstand", "nakama", "lootlocker");

    public sealed record GsMessung(int Spieler, double Sekunden, int Anfragen, int Fehler, double JeSekunde, double Mittel, double P95, double P99, double Laengste, bool ListeStimmt);
    readonly Dictionary<string, (SpielServer.Server Server, string Stand, string Kennung)> _gsLauf = []; readonly Dictionary<string, Task> _gsEnde = []; readonly Dictionary<string, (string Ort, string Name)> _gsLeer = []; readonly Dictionary<string, GsMessung> _gsMessung = []; readonly Dictionary<string, (string Id, string Name)> _gsWeg = []; readonly Dictionary<string, string> _gsSuche = [], _gsZeit = [], _gsZiel = [];
    static readonly CultureInfo GsDe = CultureInfo.GetCultureInfo("de-DE");
    public static GsBuch GsLies(ProgramDocument d) => SpielserverPlan.Lesen(d.Data);
    static T GsAendern<T>(ProgramDocument d, string label, Func<GsBuch, T> f) { var b = GsLies(d); var r = f(b); if (SpielserverPlan.Problem(b) is { } p) throw new ArgumentException(p); GeldSetzen(d, label, SpielserverPlan.Json(b)); return r; }
    static void GsTun(ProgramDocument d, string label, Action<GsBuch> f) => GsAendern(d, label, b => { f(b); return 0; });
    static void GsListeTun(ProgramDocument d, string label, Action<GsListe> f) => GsTun(d, label, b => f(SpielserverPlan.Aktiv(b) ?? throw new InvalidOperationException("Leg zuerst eine Bestenliste an.")));
    ServerBesitz? _gsBesitz; ServerBesitz GsProjekte => _gsBesitz ??= new(Path.Combine(_core.DataRoot, "entwickeln", "spielserver-projekte.json"));
    /// <summary>T-0825m: Buch lesen und vorher klären, ob die Kennung diesem Dokument gehört. An ihr hängen Spielerdaten, www-Ordner und Schlüssel. Eine Kopie bekommt eigene, das Original bleibt unberührt.</summary>
    GsBuch GsEigen(ProgramDocument d)
    {
        if (KennungEigen(d, SpielserverKey, GsProjekte)) _progMsg[SpielserverKey] = "Dieser Spiele-Server ist eine Kopie. Er bekommt eigene Spielerdaten, eigene Webseiten und einen eigenen Schlüssel, das Original bleibt unberührt.";
        return GsLies(d);
    }
    /// <summary>Der Server dieses Dokuments. Hat das Dokument inzwischen eine andere Kennung (zum Beispiel nach „Speichern unter“), läuft noch der Server des Originals: Der gilt hier nicht, damit Löschen nichts vom Original trifft.</summary>
    public SpielServer.Server? GsServer(ProgramDocument d) => _gsLauf.TryGetValue(d.Id, out var s) && s.Kennung == GsLies(d).Kennung ? s.Server : null;
    /// <summary>T-0825n: Läuft noch der Server zur alten Kennung dieses Dokuments?</summary>
    public bool GsAltLaeuft(ProgramDocument d) => _gsLauf.TryGetValue(d.Id, out var s) && s.Kennung != GsLies(d).Kennung;
    static Einstellungen GsEinstellungen(GsBuch b) => JsonSerializer.Deserialize<Einstellungen>(SpielserverPlan.Einstellungen(b), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

    // ---------------- Bestenlisten ----------------

    public void GsNeu(ProgramDocument d, bool hoeher) { var n = GsAendern(d, "Bestenliste angelegt", b => { b.Ansicht = "listen"; return SpielserverPlan.Neu(b, hoeher ? "Punkte" : "Zeit in Millisekunden", hoeher).Name; }); _progMsg[SpielserverKey] = $"„{n}“ angelegt. Stell rechts die Grenzwerte ein."; }
    void GsWeg(ProgramDocument d) { GsTun(d, "Bestenliste entfernt", b => { b.Listen.Remove(SpielserverPlan.Aktiv(b) ?? throw new InvalidOperationException("Es gibt keine Bestenliste.")); b.Aktiv = ""; }); _progMsg[SpielserverKey] = "Die Bestenliste ist entfernt. Gemeldete Punkte bleiben gespeichert, bis du sie unter „Server“ löschst."; }

    // ---------------- Betrieb ----------------

    /// <summary>Server starten, stoppen und öffnen: nur Erwachsene. Claude darf es bei eigenen Projekten, bei fremden nie.</summary>
    void GsDarf(ProgramDocument d) { EwErwachsen(); if (KiActing && !EwVertraut(d)) throw new InvalidOperationException("Dieses Projekt kommt nicht von diesem PC. Den Server bedient hier nur die Person selbst."); }
    public Task GsStart(ProgramDocument d)
    {
        GsDarf(d); var b = GsEigen(d); if (b.Listen.Count == 0) throw new InvalidOperationException("Leg zuerst eine Bestenliste an."); GsTun(d, "Ansicht", x => x.Ansicht = "server"); if (GsAltLaeuft(d)) throw new InvalidOperationException("Hier läuft noch der Server des Originals. Stopp ihn zuerst, dann startet dieser Spiele-Server mit eigenen Daten."); if (_gsLauf.ContainsKey(d.Id)) { _progMsg[SpielserverKey] = "Der Server läuft schon."; return Task.CompletedTask; }
        var name = "spielserver-" + b.Kennung; if (_core.Secrets.Get(name) is not { Length: > 0 } geheim) _core.Secrets.Set(name, geheim = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))); var basis = Path.Combine(WorkFolder("Spiele-Server"), b.Kennung); var port = _opt.Isolated ? 0 : b.Port;
        return DdArbeit(d, SpielserverKey, "Server startet …", async ct =>
        {
            if (_gsEnde.TryGetValue(b.Kennung, out var ende)) await ende.WaitAsync(TimeSpan.FromSeconds(10), ct); var hinweis = GsVorlagen(basis, b); var www = Path.Combine(basis, "www"); var buch = new Spielbuch(GsEinstellungen(b), Path.Combine(basis, "daten"), Convert.FromBase64String(geheim)); SpielServer.Server s; try { s = await SpielServer.Server.Starten(buch, IPAddress.Loopback, port, www, null, ct); } catch { buch.Dispose(); throw; }
            if (_ddZu || ct.IsCancellationRequested) { await s.DisposeAsync(); throw new OperationCanceledException(ct); } _gsLauf[d.Id] = (s, SpielserverPlan.Einstellungen(b), b.Kennung); return $"Der Server läuft auf Port {s.Port}, nur auf diesem PC." + hinweis;
        });
    }
    /// <summary>T-0825k: Trendo ersetzt im Ordner www nur, was es selbst geschrieben hat und seitdem niemand geändert hat. Eine eigene index.html bleibt. Eine geänderte spielserver.js kommt zur Seite, weil sie zum Server passen muss.</summary>
    static string GsVorlagen(string basis, GsBuch b)
    {
        var www = Path.Combine(basis, "www"); Directory.CreateDirectory(www); var merk = Path.Combine(basis, "vorlagen.json"); JsonObject stand; try { stand = File.Exists(merk) ? JsonNode.Parse(File.ReadAllText(merk)) as JsonObject ?? [] : []; } catch (JsonException) { stand = []; /* unlesbarer Merkzettel: alles gilt als selbst geändert */ }
        var m = ""; foreach (var (name, text) in new[] { ("index.html", SpielserverPlan.Spiel(b)), ("spielserver.js", SpielserverPlan.Browser()) })
        {
            var f = Path.Combine(www, name); var neu = Encoding.UTF8.GetBytes(text); var sha = Convert.ToHexString(SHA256.HashData(neu)); if (File.Exists(f))
            {
                var da = File.ReadAllBytes(f); if (da.AsSpan().SequenceEqual(neu)) { stand[name] = sha; continue; }
                if (stand[name] is not JsonValue v || !v.TryGetValue<string>(out var alt) || alt != Convert.ToHexString(SHA256.HashData(da))) { if (name == "index.html") { m += " Deine eigene index.html bleibt."; continue; } var i = 1; string z; do z = Path.Combine(www, $"spielserver-eigene{(i == 1 ? "" : "-" + i)}.js"); while (File.Exists(z) && i++ < 1000); File.Move(f, z, false); m += $" Deine geänderte spielserver.js heißt jetzt {Path.GetFileName(z)}."; }
            }
            AtomicFile.WriteAllText(f, text); stand[name] = sha;
        }
        AtomicFile.WriteAllText(merk, stand.ToJsonString()); return m;
    }
    /// <summary>Beendet den eigenen Server im Hintergrund. Alles Gemeldete ist da schon auf der Platte. Ein neuer Start wartet auf das Ende.</summary>
    Task GsStopp(string doc) => _gsLauf.Remove(doc, out var s) ? _gsEnde[s.Kennung] = Task.Run(async () => await s.Server.DisposeAsync()) : Task.CompletedTask;
    /// <summary>Beim Schließen von Trendo: alle zugleich, höchstens vier Sekunden. Danach endet der Server mit dem Programm.</summary>
    void GsAlleStoppen() { foreach (var k in _gsLauf.Keys.ToList()) GsStopp(k); Task.WhenAny(Task.WhenAll(_gsEnde.Values), Task.Delay(4000)).GetAwaiter().GetResult(); }
    internal SpielServer.Server GsDa(ProgramDocument d) => GsServer(d) ?? throw new InvalidOperationException("Starte zuerst den Server.");
    public Task GsAus(ProgramDocument d)
    {
        GsDarf(d); if (!GsAltLaeuft(d)) GsDa(d); var ende = GsStopp(d.Id); if (DdLaeuft(SpielserverKey)) { _progMsg[SpielserverKey] = "Der Server ist aus."; return ende; }
        return DdArbeit(d, SpielserverKey, "Server stoppt …", async ct => { try { await ende.WaitAsync(ct); } catch (OperationCanceledException) when (ct.IsCancellationRequested) { return "Der Server beendet sich im Hintergrund."; } return "Der Server ist aus."; });
    }
    void GsSpielen(ProgramDocument d) { GsDarf(d); var s = GsDa(d); if (!_opt.Isolated) Launch($"http://127.0.0.1:{s.Port}/"); _progMsg[SpielserverKey] = "Das Beispielspiel öffnet sich im Browser."; }
    /// <summary>Spiele aus diesem Ordner liefert der Server selbst aus. Als Datei geöffnete Seiten lehnt er ab.</summary>
    void GsOrdner(ProgramDocument d) { if (NurPersonSperre(SpielserverKey, "Ordner öffnen")) return; EwErwachsen(); var o = Path.Combine(WorkFolder("Spiele-Server"), GsEigen(d).Kennung, "www"); Directory.CreateDirectory(o); if (!_opt.Isolated) Launch(o); _progMsg[SpielserverKey] = $"Leg dein Spiel als HTML-Datei in diesen Ordner. Du öffnest es unter 127.0.0.1:{GsServer(d)?.Port ?? GsLies(d).Port}/name.html, solange der Server läuft."; }
    void GsAuskunft(ProgramDocument d, string id) { if (NurPersonSperre(SpielserverKey, "Spielerdaten sichern")) return; var f = ExportFrei(Path.Combine(WorkFolder("Spiele-Server"), $"Auskunft {id}.json")); AtomicFile.WriteAllText(f, GsDa(d).Buch.Auskunft(id).ToJsonString(new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping })); _progMsg[SpielserverKey] = "Die Daten dieses Spielers liegen im Ordner „Spiele-Server“."; }

    // ---------------- Lasttest ----------------

    /// <summary>Misst auf einem zweiten Server mit leeren Daten. Grenzen gegen Schummeln sind dabei aus, sonst würde der Test sich selbst sperren.</summary>
    public Task GsLasttest(ProgramDocument d, int spieler = 50, double sekunden = 5)
    {
        GsDarf(d); var b = GsLies(d); if (b.Listen.Count == 0) throw new InvalidOperationException("Leg zuerst eine Bestenliste an."); GsTun(d, "Ansicht", x => x.Ansicht = "last"); return DdArbeit(d, SpielserverKey, $"{spieler} Spieler melden Punkte …", async ct => { var m = await Task.Run(() => GsMessen(b, spieler, sekunden, ct), ct); _gsMessung[d.Id] = m; return m is { Fehler: 0, ListeStimmt: true } ? $"{m.JeSekunde.ToString("N0", GsDe)} Anfragen je Sekunde, kein Fehler." : "Der Lasttest hat Fehler gefunden."; });
    }
    async Task<GsMessung> GsMessen(GsBuch b, int spieler, double sekunden, CancellationToken ct)
    {
        var ordner = DdZwischen(); try
        {
            var e = GsEinstellungen(b); e.MeldungenJeMinute = 100_000; e.AnfragenJeMinute = 10_000_000; e.NeueJeStunde = 1_000_000; e.GesperrteWoerter = []; e.Listen = [new Liste { Id = "last", Name = "Last", Min = 0, Max = 1_000_000 }]; await using var s = await SpielServer.Server.Starten(new Spielbuch(e, ordner, RandomNumberGenerator.GetBytes(32)), IPAddress.Loopback, 0, null, null, ct);
            using var http = new HttpClient(new SocketsHttpHandler { MaxConnectionsPerServer = spieler, UseProxy = false }) { BaseAddress = new($"http://127.0.0.1:{s.Port}"), Timeout = TimeSpan.FromSeconds(20) }; var zeiten = new List<double>[spieler]; var beste = new long[spieler]; Array.Fill(beste, -1); var fehler = 0; var uhr = Stopwatch.StartNew();
            async Task Spieler(int i)
            {
                var z = zeiten[i] = []; var r = new Random(i); string? id = null, key = null; async Task<JsonNode?> Ruf(HttpMethod art, string weg, JsonObject? k)
                {
                    using var q = new HttpRequestMessage(art, weg); if (k is not null) q.Content = JsonContent.Create(k); if (id is not null) { q.Headers.Add("X-Spieler", id); q.Headers.Add("Authorization", "Bearer " + key); } var t = Stopwatch.GetTimestamp(); JsonNode? n = null; var ok = false;
                    try { using var a = await http.SendAsync(q, ct); n = await a.Content.ReadFromJsonAsync<JsonNode>(ct); ok = a.IsSuccessStatusCode; } catch (Exception x) when (x is HttpRequestException or JsonException || x is OperationCanceledException && !ct.IsCancellationRequested) { ok = false; }
                    z.Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds); if (ok) return n; Interlocked.Increment(ref fehler); return null;
                }
                if (await Ruf(HttpMethod.Post, "/api/spieler", new() { ["name"] = $"Test {i}" }) is not { } neu) return; (id, key) = ((string)neu["id"]!, (string)neu["schluessel"]!);
                while (uhr.Elapsed.TotalSeconds < sekunden) { ct.ThrowIfCancellationRequested(); var lauf = await Ruf(HttpMethod.Post, "/api/lauf", new() { ["liste"] = "last" }); var p = r.Next(1_000_000); if (lauf is not null && await Ruf(HttpMethod.Post, "/api/punkte", new() { ["lauf"] = (string)lauf["lauf"]!, ["punkte"] = p }) is not null) beste[i] = Math.Max(p, beste[i]); await Ruf(HttpMethod.Get, "/api/listen/last?zeit=woche", null); }
            }
            await Task.WhenAll(Enumerable.Range(0, spieler).Select(Spieler)); var dauer = uhr.Elapsed.TotalSeconds; var alle = zeiten.SelectMany(z => z).Order().ToList(); double P(double q) => alle.Count == 0 ? 0 : alle[Math.Min(alle.Count - 1, (int)(alle.Count * q))];
            return new(spieler, dauer, alle.Count, fehler, alle.Count / dauer, P(.5), P(.95), P(.99), alle.LastOrDefault(), s.Buch.Anzahl == spieler && beste.Where(x => x >= 0).OrderDescending().Take(100).SequenceEqual(s.Buch.Plaetze("last", "immer", 100).Select(p => p.Punkte)));
        }
        finally { DdWeg(ordner); }
    }

    // ---------------- Ansichten ----------------

    Control GsF(string n, string label, string wert, Action<string> set, double w = 120, bool multi = false) => GeldBeschriftet(label, GeldFeld(SpielserverKey, n, wert, label, set, w, multi));
    Button GsK(string n, string label, Action a, string? tip = null) => GeldKnopf(n, label, () => ProgramRun(SpielserverKey, a), tip);
    static long GsZahl(string t) => long.TryParse(t.Trim().Replace(".", ""), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var z) ? z : throw new ArgumentException("Hier steht eine ganze Zahl.");
    static double GsKomma(string t) => double.TryParse(t.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var z) ? z : throw new ArgumentException("Hier steht eine Zahl ab 0.");
    static List<string> GsZeilen(string t) => [.. t.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct()];
    Control GsWorkspace(ProgramDocument d)
    {
        EwVertraut(d); var b = GsEigen(d); var root = new FuellStapel { Dehnt = b.Ansicht is not ("schutz" or "server" or "last" or "code"), Name = "gs-work", [WorkSurface.KindProperty] = "Bestenlisten mit Grenzwerten, Schutz, laufender Server mit Spielern, Lasttest und Anbindung (wie Nakama und LootLocker)", Spacing = Raster.A12, Margin = new Thickness(4, 0, 10, 4) }; root.Children.Add(HausTabs(SpielserverKey, "gs", SpielserverPlan.Ansichten, b.Ansicht, a => GsTun(d, "Ansicht", x => x.Ansicht = a))); if (DdFortschritt(SpielserverKey, "gs") is { } lauf) root.Children.Add(lauf);
        if (GsAltLaeuft(d)) root.Children.Add(GeldKarte(BgS(HausZeile("Hier läuft noch der Server des Originals", K4Warn, "gs-alt", true), P("Dieses Dokument hat eine eigene Kennung bekommen, zum Beispiel durch „Speichern unter“. Der laufende Server gehört zur anderen Datei. Spieler und Daten löschen trifft hier nichts davon."), BgR(GeldKnopf("gs-alt-stopp", "Server des Originals stoppen", () => ProgramRun(SpielserverKey, () => _ = GsAus(d)))))));
        root.Children.Add(b.Ansicht switch { "schutz" => GsSchutz(d, b), "server" => GsBetrieb(d, b), "last" => GsLast(d), "code" => GsCode(d, b), _ => GsListen(d, b) }); return root;
    }
    Control GsListen(ProgramDocument d, GsBuch b)
    {
        var links = BgS(GsF("gs-spiel", "Name des Spiels", b.Name, t => GsTun(d, "Name", x => x.Name = t.Trim()), 260)); if (SpielserverPlan.Aktiv(b) is not { } l) { links.Children.Add(P("Noch keine Bestenliste.")); return GeldKarte(links); }
        links.Children.Add(H("Bestenlisten")); links.Children.Add(SkListe(SpielserverKey, "gs-listen", "Bestenlisten", [.. b.Listen.Select(x => (x.Id, x.Name, (x.Hoeher ? "mehr ist besser" : "weniger ist besser") + ", es zählt: " + SpielserverPlan.Modi.First(m => m.Id == x.Modus).Name))], l.Id, i => GsTun(d, "Liste gewählt", x => x.Aktiv = i), 340)); links.Children.Add(P("Jede Liste gibt es für heute, diese Woche und immer."));
        var r = BgS(H(l.Name), GsF("gs-name", "Name", l.Name, t => GsListeTun(d, "Name", x => x.Name = t.Trim()), 270), GsF("gs-id", "Kennung im Spielcode", l.Id, t => GsTun(d, "Kennung", x => SpielserverPlan.Umbenennen(x, SpielserverPlan.Aktiv(x)!, t.Trim())), 270), SkWahl(SpielserverKey, "gs-richtung", "Besser ist", [("mehr", "mehr"), ("weniger", "weniger, zum Beispiel Zeit")], l.Hoeher ? "mehr" : "weniger", t => GsListeTun(d, "Richtung", x => x.Hoeher = t == "mehr"), 270), SkWahl(SpielserverKey, "gs-modus", "Es zählt", SpielserverPlan.Modi, l.Modus, t => GsListeTun(d, "Modus", x => x.Modus = t), 270),
            BgR(GsF("gs-min", "Kleinster Wert", l.Min.ToString(CultureInfo.InvariantCulture), t => GsListeTun(d, "Grenze", x => x.Min = GsZahl(t)), 130), GsF("gs-max", "Größter Wert", l.Max.ToString(CultureInfo.InvariantCulture), t => GsListeTun(d, "Grenze", x => x.Max = GsZahl(t)), 130)), BgR(GsF("gs-tempo", "Punkte je Sekunde", l.JeSekunde.ToString(GsDe), t => GsListeTun(d, "Grenze", x => x.JeSekunde = GsKomma(t)), 130), GsF("gs-dauer", "Mindestdauer (s)", l.MinSekunden.ToString(GsDe), t => GsListeTun(d, "Grenze", x => x.MinSekunden = GsKomma(t)), 130)), P("Alles außerhalb dieser Werte lehnt der Server ab. Bei Punkten je Sekunde und Mindestdauer schaltet 0 die Prüfung aus."), GsK("gs-entfernen", "Bestenliste entfernen", () => GsWeg(d)));
        return SkSpalten("*,12,330", GeldKarte(links), GeldKarte(r, "gs-eigenschaften"));
    }
    Control GsSchutz(ProgramDocument d, GsBuch b)
    {
        Control Z(string n, string label, int wert, Action<GsBuch, int> set) => GsF(n, label, wert.ToString(CultureInfo.InvariantCulture), t => GsTun(d, label, x => set(x, (int)Math.Clamp(GsZahl(t), int.MinValue, int.MaxValue))), 170);
        var l = BgS(H("Begrenzungen"), BgR(Z("gs-meld", "Meldungen je Minute", b.MeldungenJeMinute, (x, v) => x.MeldungenJeMinute = v), Z("gs-anfr", "Anfragen je Minute", b.AnfragenJeMinute, (x, v) => x.AnfragenJeMinute = v), Z("gs-neue", "Neue Spieler je Stunde", b.NeueJeStunde, (x, v) => x.NeueJeStunde = v)), BgR(Z("gs-lauf", "Längster Lauf (Minuten)", b.LaufMinuten, (x, v) => x.LaufMinuten = v), Z("gs-kb", "Spielstand bis (KB)", b.StandKb, (x, v) => x.StandKb = v), Z("gs-raum", "Spieler je Raum", b.RaumSpieler, (x, v) => x.RaumSpieler = v)), BgR(Z("gs-port", "Port", b.Port, (x, v) => x.Port = v), GsF("gs-zone", "Zeitzone für Tag und Woche", b.Zeitzone, t => GsTun(d, "Zeitzone", x => x.Zeitzone = t.Trim()), 220)), GsF("gs-woerter", "Gesperrte Wörter in Spielernamen, je Zeile eines", string.Join("\n", b.GesperrteWoerter), t => GsTun(d, "Gesperrte Wörter", x => x.GesperrteWoerter = GsZeilen(t)), 420, true), GsF("gs-seiten", "Webseiten, auf denen dein Spiel läuft, je Zeile eine", string.Join("\n", b.Webseiten), t => GsTun(d, "Webseiten", x => x.Webseiten = [.. GsZeilen(t).Select(w => w.TrimEnd('/'))]), 420, true));
        var r = BgS(H("Was der Schutz kann"), P("Der Server unterschreibt jeden Lauf. Ein Lauf zählt einmal, nur für einen Spieler und nur innerhalb deiner Grenzwerte."), H("Was er nicht kann"), P("Das Spiel läuft beim Spieler. Wer es verändert, kann Punkte melden, die in deine Grenzen passen. Sperr solche Spieler unter „Server“.")); foreach (var h in SpielserverPlan.Hinweise(b)) r.Children.Add(HausZeile(h, K4Warn)); return SkSpalten("*,12,330", GeldKarte(l), GeldKarte(r));
    }
    Control GsBetrieb(ProgramDocument d, GsBuch b)
    {
        if (!_gsLauf.TryGetValue(d.Id, out var s)) return GeldKarte(BgS(H("Server aus"), P("Er läuft nur auf diesem PC und endet, wenn du das Dokument schließt. Punkte und Spieler bleiben gespeichert."), GeldKnopf("gs-an", "Server starten", () => ProgramRun(SpielserverKey, () => _ = GsStart(d)))));
        var buch = s.Server.Buch; var zeit = _gsZeit.GetValueOrDefault(d.Id, "immer"); var links = BgS(H($"Läuft auf http://127.0.0.1:{s.Server.Port}"), P($"{buch.Anzahl} Spieler, {s.Server.Raumzahl} Räume, {s.Server.Anfragen} Anfragen seit dem Start."), BgR(GsK("gs-spielen", "Beispielspiel öffnen", () => GsSpielen(d)), GsK("gs-neu-laden", "Aktualisieren", () => _progMsg[SpielserverKey] = $"Stand {DateTime.Now:HH:mm:ss}"), GsK("gs-aus", "Server stoppen", () => _ = GsAus(d)))); if (s.Stand != SpielserverPlan.Einstellungen(b)) links.Children.Add(HausZeile("Geänderte Einstellungen gelten nach dem nächsten Start.", K4Warn, "gs-alt"));
        if (_gsWeg.TryGetValue(d.Id, out var w)) links.Children.Add(GeldKarte(BgS(H($"„{w.Name}“ löschen?"), HausZeile("Name, Punkte und Spielstände sind danach endgültig weg.", K4Bad), BgR(GsK("gs-weg-ja", "Ja, löschen", () => { if (NurPersonSperre(SpielserverKey, "Spieler löschen")) return; _gsWeg.Remove(d.Id); buch.Loeschen(w.Id); _progMsg[SpielserverKey] = "Der Spieler und seine Daten sind gelöscht."; }), GsK("gs-weg-nein", "Nein", () => _gsWeg.Remove(d.Id)))), "gs-weg-frage"));
        if (_gsLeer.TryGetValue(d.Id, out var leer)) links.Children.Add(GeldKarte(BgS(H($"Alle Punkte von „{leer.Name}“ löschen?"), HausZeile("Die Punkte aller Spieler in dieser Liste sind danach endgültig weg. Spieler und Spielstände bleiben.", K4Bad), BgR(GsK("gs-leer-ja", "Ja, löschen", () => { if (NurPersonSperre(SpielserverKey, "Punkte löschen")) return; _gsLeer.Remove(d.Id); buch.AblageLeeren(leer.Ort); _progMsg[SpielserverKey] = "Die Punkte sind gelöscht."; }), GsK("gs-leer-nein", "Nein", () => _gsLeer.Remove(d.Id)))), "gs-leer-frage"));
        Button Leeren(string n, string ort, string name) => GsK(n, "Punkte löschen …", () => { if (!NurPersonSperre(SpielserverKey, "Punkte löschen")) _gsLeer[d.Id] = (ort, name); });
        var l = buch.Einstellungen.Listen.FirstOrDefault(x => x.Id == b.Aktiv) ?? buch.Einstellungen.Listen[0]; links.Children.Add(H(l.Name)); links.Children.Add(SkWahl(SpielserverKey, "gs-zeit", "Zeitraum", [("tag", "Heute"), ("woche", "Diese Woche"), ("immer", "Immer")], zeit, t => _gsZeit[d.Id] = t, 180)); var pl = buch.Plaetze(l.Id, zeit, 10); if (pl.Count == 0) links.Children.Add(P("Noch keine Punkte.")); foreach (var p in pl) links.Children.Add(HausZeile($"{p.Rang}. {p.Name}: {p.Punkte.ToString("N0", GsDe)}", null, "gs-platz-" + p.Rang)); links.Children.Add(Leeren("gs-leer", l.Ablage.Length == 0 ? l.Id : l.Ablage, l.Name));
        foreach (var v in buch.Verwaist()) links.Children.Add(BgS(HausZeile($"„{v.Ort}“ hat noch Punkte von {(v.Spieler == 1 ? "einem Spieler" : v.Spieler + " Spielern")}, aber keine Bestenliste mehr. Eine neue Liste mit dieser Kennung zeigt sie wieder.", K4Warn, "gs-verwaist-" + v.Ort), Leeren("gs-leer-" + v.Ort, v.Ort, v.Ort)));
        var r = BgS(H("Spieler"), GsF("gs-suche", "Name suchen", _gsSuche.GetValueOrDefault(d.Id, ""), t => _gsSuche[d.Id] = t, 220)); foreach (var p in buch.Spieler(_gsSuche.GetValueOrDefault(d.Id, ""), 6)) r.Children.Add(BgS(HausZeile(p.Name + (p.Gesperrt ? " (gesperrt)" : ""), p.Gesperrt ? K4Warn : null, "gs-sp-" + p.Id), BgR(GsK("gs-sperr-" + p.Id, p.Gesperrt ? "Freigeben" : "Sperren", () => { if (!NurPersonSperre(SpielserverKey, "Spieler sperren")) buch.Sperren(p.Id, !p.Gesperrt); }), GsK("gs-daten-" + p.Id, "Daten sichern", () => GsAuskunft(d, p.Id)), GsK("gs-del-" + p.Id, "Löschen …", () => { if (!NurPersonSperre(SpielserverKey, "Spieler löschen")) _gsWeg[d.Id] = (p.Id, p.Name); })))); if (buch.Anzahl > 6) r.Children.Add(P("Hier stehen höchstens sechs Spieler. Such nach dem Namen."));
        r.Children.Add(H("Abgelehnt")); var a = buch.Auffaellig(); if (a.Count == 0) r.Children.Add(P("Bisher nichts.")); foreach (var x in a.Take(8)) r.Children.Add(P($"{x.Name}, {x.Punkte}: {x.Grund}")); return SkSpalten("*,12,360", GeldKarte(links), GeldKarte(r));
    }
    Control GsLast(ProgramDocument d)
    {
        var l = BgS(H("Lasttest"), P("50 Spieler melden fünf Sekunden lang Punkte, so schnell es geht. Das läuft auf einem zweiten Server mit leeren Daten, deine Bestenlisten bleiben unberührt."), GeldKnopf("gs-last-start", "Lasttest starten", () => ProgramRun(SpielserverKey, () => _ = GsLasttest(d)))); if (!_gsMessung.TryGetValue(d.Id, out var m)) return GeldKarte(l);
        foreach (var (n, t) in new[] { ("Anfragen je Sekunde", m.JeSekunde.ToString("N0", GsDe)), ("Antwort, mittlerer Wert", m.Mittel.ToString("0.0", GsDe) + " ms"), ("95 von 100 Antworten unter", m.P95.ToString("0.0", GsDe) + " ms"), ("Längste Antwort", m.Laengste.ToString("0", GsDe) + " ms") }) l.Children.Add(HausZeile($"{n}: {t}")); l.Children.Add(HausZeile($"Fehler: {m.Fehler}", m.Fehler == 0 ? K4Good : K4Bad));
        l.Children.Add(HausZeile(m.ListeStimmt ? "Die Bestenliste stimmt mit allen Meldungen überein." : "Die Bestenliste stimmt nicht mit den Meldungen überein.", m.ListeStimmt ? K4Good : K4Bad, "gs-last-ok")); l.Children.Add(P("Server und Test teilen sich diesen PC. Im Internet zählt zusätzlich die Leitung.")); return GeldKarte(l);
    }
    Control GsCode(ProgramDocument d, GsBuch b)
    {
        var z = _gsZiel.GetValueOrDefault(d.Id, "browser"); var t = new TextBox { Name = "gs-code", Text = SpielserverPlan.Einbau(b, z), IsReadOnly = true, AcceptsReturn = true, FontFamily = new FontFamily("Cascadia Mono, Consolas, monospace"), FontSize = Schrift.Hilfe, MaxHeight = 460 }; AutomationProperties.SetName(t, "Code zum Einbauen");
        return GeldKarte(BgS(H("In dein Spiel einbauen"), SkWahl(SpielserverKey, "gs-ziel", "Spiel", [("browser", "Browserspiel"), ("pixel", "Pixel-Spiele"), ("godot", "Godot 4")], z, x => _gsZiel[d.Id] = x, 220), t, P(z == "godot" ? "Exportiere dazu „Anbindung für Godot“ und leg die Datei ins Projekt." : $"Leg deine Seite in den Ordner aus „Server“, „Ordner für eigene Spiele“. spielserver.js liegt nach dem ersten Start schon darin. Öffne sie dann unter http://127.0.0.1:{b.Port}/name.html, nicht per Doppelklick."), P("Ruf „start“ beim Spielbeginn auf und „melden“ am Ende. Der Server misst die Zeit dazwischen.")));
    }

    // ---------------- KI und Programm ----------------

    ProgramKiAction GsKiListe => new(new AssistAction("bestenliste.anlegen", "Bestenliste anlegen", ["bestenliste", "bestenlisten", "highscore", "rangliste", "anlegen", "punkte", "zeit"], [new AssistParam("name", "Name der Bestenliste, zum Beispiel Münzen"), new AssistParam("besser", "mehr oder weniger")]), (d, a) =>
        {
            var n = (a.GetValueOrDefault("name") ?? "").Trim().Trim('"', '„', '“'); if (n.Length == 0) throw new InvalidOperationException("Die KI hat keinen Namen genannt. Nichts übernommen."); var r = (a.GetValueOrDefault("besser") ?? "mehr").ToLowerInvariant(); GsTun(d, "Bestenliste angelegt", b => { b.Ansicht = "listen"; SpielserverPlan.Neu(b, n.Length > 40 ? n[..40] : n, !(r.Contains("wenig") || r.Contains("niedrig") || r.Contains("kurz") || r.Contains("schnell"))); });
        }, (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt die Bestenliste dazu. Gestartet wird nichts." };
    public static string? GsKiCheck(JsonObject vorher, JsonObject nachher) { var a = SpielserverPlan.Lesen(vorher); var b = SpielserverPlan.Lesen(nachher); b.Listen.RemoveAll(l => a.Listen.All(x => x.Id != l.Id)); (b.Ansicht, b.Aktiv) = (a.Ansicht, a.Aktiv); return SpielserverPlan.Json(a).ToJsonString() == SpielserverPlan.Json(b).ToJsonString() ? null : "Die KI darf hier nur neue Bestenlisten anlegen. Vorhandenes bleibt."; }
    public static string? GsClaudeCheck(JsonObject vorher, JsonObject nachher) { var a = SpielserverPlan.Lesen(vorher); var b = SpielserverPlan.Lesen(nachher); return a.Notiz != b.Notiz ? KiNotiz : a.Kennung != b.Kennung ? KiHerkunft : b.Webseiten.Except(a.Webseiten).Any() ? "Weitere Webseiten erlaubt nur die Person." : b.Listen.Any(l => a.Listen.FirstOrDefault(x => x.Id == l.Id) is { } alt ? SpielserverPlan.Ort(alt) != SpielserverPlan.Ort(l) : SpielserverPlan.Ort(l) != l.Id && a.Listen.All(x => SpielserverPlan.Ort(x) != SpielserverPlan.Ort(l))) ? "Wo die Punkte liegen, ändert die KI nicht." : null; }
    string GsZip(ProgramDocument d, string f) { EwErwachsen(); var l = SpielserverPlan.Projekt(GsLies(d)); return RzAtomic(f, t => { using var z = ZipFile.Open(t, ZipArchiveMode.Create); foreach (var (p, text) in l) { using var w = new StreamWriter(z.CreateEntry(p).Open(), new UTF8Encoding(false)); w.Write(text); } }); }
    string GsCsv(ProgramDocument d, string f)
    {
        if (NurPersonSperre(SpielserverKey, "Bestenliste exportieren")) throw new InvalidOperationException("Spielernamen exportiert nur die Person."); var b = GsLies(d); var s = GsDa(d).Buch; var id = s.Einstellungen.Listen.FirstOrDefault(x => x.Id == b.Aktiv)?.Id ?? s.Einstellungen.Listen[0].Id; return SvText(f, "﻿Platz;Name;Punkte;Zeit\r\n" + string.Concat(s.Plaetze(id, _gsZeit.GetValueOrDefault(d.Id, "immer"), 100).Select(p => $"{p.Rang};{Trendo.Core.Business.ExportZelle.Csv(p.Name)};{p.Punkte};{p.Zeit.ToLocalTime():dd.MM.yyyy HH:mm:ss}\r\n")));
    }
    string GsBericht(ProgramDocument d) => _gsMessung.TryGetValue(d.Id, out var m) ? string.Create(GsDe, $"# Lasttest {GsLies(d).Name}\n\n| Messwert | Ergebnis |\n|---|---|\n| Spieler gleichzeitig | {m.Spieler} |\n| Dauer | {m.Sekunden:0.0} s |\n| Anfragen | {m.Anfragen} |\n| Anfragen je Sekunde | {m.JeSekunde:0} |\n| Antwort, mittlerer Wert | {m.Mittel:0.00} ms |\n| 95 von 100 unter | {m.P95:0.00} ms |\n| 99 von 100 unter | {m.P99:0.00} ms |\n| Längste Antwort | {m.Laengste:0.0} ms |\n| Fehler | {m.Fehler} |\n| Bestenliste stimmt | {(m.ListeStimmt ? "ja" : "nein")} |\n\nServer und Test liefen auf demselben PC.\n") : throw new InvalidOperationException("Starte zuerst den Lasttest.");
    ProgramSpec GsSpec() => new(SpielserverKey, SpielserverStudio, "Spiele-Server & Bestenlisten")
    {
        Sentence = "Bestenlisten, Spielstände und Räume für deine Spiele, mit eigenem Server.", Folder = "Spiele-Server", FillHeight = true, ScrollWorkspace = true, GroupLevels = new() { ["Listen"] = 0, ["Server"] = 0, ["Ansehen"] = 0 }, SimplePrefer = ["gs-neu-mehr", "gs-neu-weniger", "gs-start", "gs-spiel-auf", "gs-last"],
        Templates = [new("leer", "Neuer Spiele-Server", "Ohne Bestenliste", () => SpielserverPlan.Json(new GsBuch { Kennung = SvKennung() })), new("beispiel", "Beispiel: Fang den Punkt", "Kleines Browserspiel mit zwei Bestenlisten", () => { var b = SpielserverPlan.Beispiel(); b.Kennung = SvKennung(); return SpielserverPlan.Json(b); })],
        Ribbon =
        [
            ("Listen", [new ProgramCmd("gs-neu-mehr", "Liste: mehr ist besser", d => GsNeu(d, true)) { NoKi = true }, new ProgramCmd("gs-neu-weniger", "Liste: weniger ist besser", d => GsNeu(d, false)) { NoKi = true }, new ProgramCmd("gs-weg", "Bestenliste entfernen", d => GsWeg(d), Level: 1) { NoKi = true }]),
            ("Server", [new ProgramCmd("gs-start", "Server starten", d => _ = GsStart(d), Tip: "Nur auf diesem PC erreichbar") { NoKi = true }, new ProgramCmd("gs-stopp", "Server stoppen", d => _ = GsAus(d)) { NoKi = true }, new ProgramCmd("gs-spiel-auf", "Beispielspiel öffnen", d => GsSpielen(d)) { NoKi = true }, new ProgramCmd("gs-ordner", "Ordner für eigene Spiele", d => GsOrdner(d), Level: 1) { NurPerson = true }, new ProgramCmd("gs-last", "Lasttest", d => _ = GsLasttest(d), Level: 1) { NoKi = true }]),
            ("Ansehen", [.. SpielserverPlan.Ansichten.Select(a => new ProgramCmd("gs-v-" + a.Id, a.Name, d => GsTun(d, "Ansicht", x => x.Ansicht = a.Id)) { NoKi = true })]),
        ],
        MainStep = d => GsLies(d).Listen.Count == 0 ? "gs-neu-mehr" : _gsLauf.ContainsKey(d.Id) ? "gs-spiel-auf" : "gs-start",
        Exports = SkEigeneNamen([SkSpaeter("projekt", "Server-Projekt (ZIP)", ".zip", GsZip), new("browser", "Anbindung für Browser (JavaScript)", ".js", (_, f) => SvKind(f, SpielserverPlan.Browser())), new("godot", "Anbindung für Godot (GDScript)", ".gd", (d, f) => SvKind(f, SpielserverPlan.Godot($"http://127.0.0.1:{GsLies(d).Port}"))), new("einstellungen", "Einstellungen (JSON)", ".json", (d, f) => SvKind(f, SpielserverPlan.Einstellungen(GsLies(d)))), new("liste", "Bestenliste (CSV)", ".csv", GsCsv), new("bericht", "Lasttest (Markdown)", ".md", (d, f) => SvText(f, GsBericht(d)))], (_, _) => null),
        SimpleExports = 3, KiActions = [GsKiListe], KiCheck = KiOderClaude(GsKiCheck, GsClaudeCheck), KiLocked = ["notiz", "kennung"], KiView = j => { var b = SpielserverPlan.Lesen(j); b.Notiz = ""; return SpielserverPlan.Json(b); }, KiNurSicht = true, KiDarfSichern = true, KiSichtExporte = ["projekt", "browser", "godot", "einstellungen"],
        KiHint = "In „Spiele-Server & Bestenlisten“ legst du mit „bestenliste.anlegen“ eine neue Bestenliste an. Dein Plan hat genau einen Schritt mit „name“ und „besser“. „besser“ ist „mehr“ bei Punkten und „weniger“ bei Zeiten oder Schlägen. Mit diesem Plan startest du keinen Server.",
        FirstStep = new("Erste Bestenliste anlegen", "Trendo legt eine Liste für Punkte an.", d => GsNeu(d, true), d => GsLies(d).Listen.Count == 0) { Befehl = "gs-neu-mehr" }, FirstStepStreifen = true, Workspace = GsWorkspace, DataCheck = d => GsLies(d),
        Status = d => { var n = GsLies(d).Listen.Count; return $"{(n == 1 ? "1 Bestenliste" : n + " Bestenlisten")} · Server {(_gsLauf.ContainsKey(d.Id) ? "läuft" : "aus")}"; },
        Help = "Dein Spiel meldet Punkte, der Server ordnet sie. Starte den Server und öffne das Beispielspiel, dann siehst du den ganzen Weg. Zum Veröffentlichen exportierst du das Server-Projekt. Es braucht .NET 10 oder Docker, die Anleitung liegt bei. Spieler geben nur einen Spielnamen an und können alles wieder löschen. Räume verbinden Spieler: Der Server reicht ihre Nachrichten weiter und speichert sie nicht.",
    };
}
