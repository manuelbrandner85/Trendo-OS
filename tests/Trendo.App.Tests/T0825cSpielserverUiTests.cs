using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using SpielServer;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Entwickeln.Spielserver;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825c: der Spiele-Server selbst (Regeln, Datei, Netz). Dieselbe Quelldatei steckt im exportierten Projekt.</summary>
public sealed class T0825cSpielbuch_Ui : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("t0825c-").FullName; readonly byte[] _geheim = RandomNumberGenerator.GetBytes(32); DateTimeOffset _jetzt = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
    public void Dispose() => Directory.Delete(_dir, true);
    static Einstellungen E() => new() { Listen = [new() { Id = "punkte", Max = 1000, JeSekunde = 10, MinSekunden = 5 }, new() { Id = "zeit", Hoeher = false, Min = 1000, Max = 99_999 }, new() { Id = "summe", Modus = "summe" }, new() { Id = "letzter", Modus = "letzter" }], GesperrteWoerter = ["böse"], MeldungenJeMinute = 4 };
    Spielbuch Neu(Einstellungen? e = null) => new(e ?? E(), _dir, _geheim, () => _jetzt); // T-0825i: Die Uhr gilt schon beim Laden, sonst hing der Neustart-Test an der echten Uhrzeit
    string Journal => Path.Combine(_dir, "journal.jsonl");
    long Melde(Spielbuch b, string s, string liste, long p, double sek = 60) { var l = b.Lauf(s, liste); _jetzt = _jetzt.AddSeconds(sek); return b.Melden(s, l, p).Punkte; }
    static void Nein(int code, Action f) => Assert.Equal(code, Assert.Throws<RegelException>(f).Status);

    [Fact(DisplayName = "T-0825c Spiele-Server: Höher, niedriger, Summe und letzter Lauf ordnen richtig; Gleichstand gewinnt der frühere")]
    public void Ordnung()
    {
        using var b = Neu(); var (a, _, _) = b.Anmelden("Erika Muster"); var (z, _, _) = b.Anmelden("Zoë"); Melde(b, a, "punkte", 50); Melde(b, z, "punkte", 50); Assert.Equal(50, Melde(b, a, "punkte", 20)); Assert.Equal([a, z], b.Plaetze("punkte").Select(p => p.Spieler));
        Melde(b, a, "zeit", 9000); Melde(b, z, "zeit", 4000); Assert.Equal([z, a], b.Plaetze("zeit").Select(p => p.Spieler)); Melde(b, a, "summe", 5); Assert.Equal(12, Melde(b, a, "summe", 7)); Melde(b, a, "letzter", 9); Assert.Equal(3, Melde(b, a, "letzter", 3)); Assert.Equal(2, b.Plaetze("zeit", "immer", 1, a).Single().Rang);
    }

    [Fact(DisplayName = "T-0825c Spiele-Server: Tag und Woche wechseln um Mitternacht in Berlin, montags beginnt die Woche")]
    public void Zeitraeume()
    {
        using var b = Neu(); var (a, _, _) = b.Anmelden("Erika Muster"); _jetzt = new(2026, 12, 13, 22, 58, 0, TimeSpan.Zero); /* Sonntag 23:58 in Berlin */ Melde(b, a, "punkte", 9); Assert.Single(b.Plaetze("punkte", "tag")); Assert.Single(b.Plaetze("punkte", "woche")); _jetzt = new(2026, 12, 13, 23, 1, 0, TimeSpan.Zero); Assert.Empty(b.Plaetze("punkte", "tag")); Assert.Empty(b.Plaetze("punkte", "woche")); Assert.Single(b.Plaetze("punkte")); Nein(400, () => b.Plaetze("punkte", "jahr"));
    }

    [Fact(DisplayName = "T-0825c Spiele-Server: Gefälschte, doppelte, fremde, zu schnelle und zu hohe Meldungen zählen nicht und stehen in der Liste")]
    public void Schummeln()
    {
        using var b = Neu(); var (a, _, _) = b.Anmelden("Erika Muster"); var (z, _, _) = b.Anmelden("Zoë"); var l = b.Lauf(a, "punkte"); _jetzt = _jetzt.AddSeconds(20); Nein(400, () => b.Melden(a, l[..^1] + (l[^1] == '0' ? '1' : '0'), 5)); Nein(400, () => b.Melden(a, l.Replace("punkte.", "summe."), 5)); Nein(400, () => b.Melden(z, l, 5)); Nein(422, () => b.Melden(a, l, 999)); Nein(422, () => b.Melden(a, l, 1001)); Assert.Empty(b.Plaetze("punkte"));
        Nein(429, () => b.Melden(a, l, 5)); _jetzt = _jetzt.AddSeconds(61); b.Melden(a, l, 5); Nein(409, () => b.Melden(a, l, 6)); var kurz = b.Lauf(a, "punkte"); _jetzt = _jetzt.AddSeconds(1); Nein(422, () => b.Melden(a, kurz, 1)); var alt = b.Lauf(z, "punkte"); _jetzt = _jetzt.AddHours(5); Nein(400, () => b.Melden(z, alt, 1)); Nein(400, () => b.Melden(z, null, 1)); Nein(400, () => b.Melden(z, "a.b.c.d.ü", 1)); Assert.True(b.Auffaellig().Count >= 9); Assert.Single(b.Plaetze("punkte"));
        b.Sperren(a, true); Assert.Empty(b.Plaetze("punkte")); b.Sperren(a, false); Assert.Single(b.Plaetze("punkte"));
    }

    [Fact(DisplayName = "T-0825c Spiele-Server: Namen sind eindeutig und geprüft, Schlüssel liegen nur als Prüfwert vor")]
    public void Namen()
    {
        using (var b = Neu()) { var (a, s, _) = b.Anmelden(" Erika   Muster "); Assert.Equal("Erika Muster", b.NameVon(a)); Nein(409, () => b.Anmelden("ERIKA MUSTER")); foreach (var n in new[] { "x", "<b>hallo</b>", "a\nb", "Der BÖSE Wolf", new string('a', 21), "\uD800x", null }) Nein(400, () => b.Anmelden(n)); Nein(401, () => b.Wer(a, s + "x")); Assert.Equal(a, b.Wer(a, s)); b.Umbenennen(a, "Neuer Name"); b.Anmelden("Erika Muster"); b.Sperren(a, true); Nein(403, () => b.Wer(a, s)); Assert.Equal(a, b.Wer(a, s, true)); Assert.DoesNotContain(s, b.Auskunft(a).ToJsonString()); b.Dispose(); Assert.DoesNotContain(s, File.ReadAllText(Journal)); }
    }

    [Fact(DisplayName = "T-0825c Spiele-Server: Nach dem Neustart ist alles da, ein alter Lauf zählt nicht noch einmal; Löschen entfernt auch auf der Platte")]
    public void Neustart()
    {
        string a, z, l; using (var b = Neu()) { (a, _, _) = b.Anmelden("Erika Muster"); (z, _, _) = b.Anmelden("Zoë"); l = b.Lauf(a, "punkte"); _jetzt = _jetzt.AddSeconds(30); b.Melden(a, l, 40); Melde(b, z, "summe", 7); Melde(b, z, "summe", 8); Assert.Equal(1, b.StandSichern(a, "1", "{\"level\":3,\"t\":\"Ä😀\"}", 0)); Nein(409, () => b.StandSichern(a, "1", "alt", 0)); Nein(413, () => b.StandSichern(a, "1", new string('x', 70_000), 1)); Nein(400, () => b.Stand(a, "../x")); Assert.Throws<IOException>(() => Neu()); }
        for (var i = 0; i < 2; i++) using (var b = Neu()) { Assert.Equal(40, b.Plaetze("punkte").Single().Punkte); Assert.Equal(15, b.Plaetze("summe", "tag").Single().Punkte); Assert.Contains("Ä😀", b.Stand(a, "1")!.Value.Daten); Nein(409, () => b.Melden(a, l, 41)); }
        using (var b = Neu()) { b.Loeschen(a); Assert.Empty(b.Plaetze("punkte")); Nein(404, () => b.Auskunft(a)); } var t = File.ReadAllText(Journal); Assert.DoesNotContain("Erika", t); Assert.DoesNotContain(a, t); Assert.Contains("Zoë", t); Assert.False(File.Exists(Journal + ".neu"));
    }

    [Fact(DisplayName = "T-0825c Spiele-Server: Eine halbe letzte Zeile wird verkraftet, eine kaputte Datei stoppt den Start und bleibt unverändert")]
    public void Kaputte_Datei()
    {
        using (var b = Neu()) b.Anmelden("Erika Muster"); File.AppendAllText(Journal, "{\"a\":\"p\",\"l\":\"pun"); using (var b = Neu()) { Assert.Equal(1, b.Anzahl); b.Anmelden("Zoë"); } using (var b = Neu()) Assert.Equal(2, b.Anzahl);
        File.WriteAllText(Journal, "kaputt\n" + File.ReadAllText(Journal)); var vor = File.ReadAllBytes(Journal); Assert.Contains("Zeile 1", Assert.Throws<InvalidDataException>(() => Neu()).Message); Assert.Equal(vor, File.ReadAllBytes(Journal));
    }

    [Fact(DisplayName = "T-0825c Spiele-Server sicher: Das Journal wächst beim Sichern nicht ohne Ende, Sichern ist je Spieler begrenzt, nach dem Verdichten ist alles da")]
    public void Journal_bleibt_klein()
    {
        string a; using (var b = Neu()) { (a, _, _) = b.Anmelden("Erika Muster"); for (var i = 0; i < 700; i++) { _jetzt = _jetzt.AddSeconds(10); b.StandSichern(a, "1", new string('x', 60_000) + i, i); } Assert.InRange(new FileInfo(Journal).Length, 1, 25_000_000); _jetzt = _jetzt.AddMinutes(2); Melde(b, a, "punkte", 40); for (var i = 0; i < 30; i++) b.StandSichern(a, "2", "x", i); Nein(429, () => b.StandSichern(a, "2", "x", 30)); }
        using (var b = Neu()) { Assert.EndsWith("699", b.Stand(a, "1")!.Value.Daten); Assert.Equal(40, b.Plaetze("punkte").Single().Punkte); }
    }

    [Fact(DisplayName = "T-0825c Spiele-Server sicher: Eine riesige Zeile im Journal wird abgelehnt statt geladen, die Datei bleibt")]
    public void Riesige_Zeile()
    {
        string a; using (var b = Neu()) (a, _, _) = b.Anmelden("Erika Muster"); File.AppendAllText(Journal, $"{{\"a\":\"g\",\"s\":\"{a}\",\"p\":\"1\",\"d\":\"{new string('x', 20_000_000)}\",\"n\":1,\"t\":0}}\n"); var n = new FileInfo(Journal).Length; Assert.Contains("Zeile 2", Assert.Throws<InvalidDataException>(() => Neu()).Message); Assert.Equal(n, new FileInfo(Journal).Length);
    }

    [Fact(DisplayName = "T-0825c Spiele-Server sicher: Origin null (fremde Seite im abgeschotteten Rahmen) kommt nicht durch")]
    public async Task Ohne_Herkunft()
    {
        await using var s = await Server.Starten(Neu(), IPAddress.Loopback, 0, null, null); using var h = new HttpClient { BaseAddress = new($"http://127.0.0.1:{s.Port}") }; void Null(HttpRequestMessage q) => q.Headers.TryAddWithoutValidation("Origin", "null"); Assert.Equal(403, (await Ruf(h, HttpMethod.Get, "/api", null, null, Null)).Code); Assert.Equal(403, (await Ruf(h, HttpMethod.Options, "/api/spieler", null, null, Null)).Code); Assert.Equal(200, (await Ruf(h, HttpMethod.Get, "/api")).Code);
        var o = Directory.CreateTempSubdirectory("t0825c-www-").FullName;
        try { File.WriteAllText(Path.Combine(o, "Mein Spiel.html"), "<p>da</p>"); File.WriteAllText(Path.Combine(o, ".geheim.html"), "x"); await using var t = await Server.Starten(new Spielbuch(new() { Listen = [new()], Webseiten = ["null"] }, Path.Combine(o, "daten"), new byte[32]), IPAddress.Loopback, 0, o, null); using var g = new HttpClient { BaseAddress = new($"http://127.0.0.1:{t.Port}") }; Assert.Equal("<p>da</p>", await g.GetStringAsync("/Mein%20Spiel.html")); foreach (var x in new[] { "/.geheim.html", "/daten%2Fjournal.jsonl", "/..%2Fx.html", "/daten%5Cx.html" }) Assert.Equal(404, (int)(await g.GetAsync(x)).StatusCode); Assert.Equal(403, (await Ruf(g, HttpMethod.Get, "/api", null, null, Null)).Code); }
        finally { Directory.Delete(o, true); }
        var e = SpielserverPlan.Einbau(SpielserverPlan.Beispiel(), "pixel"); Assert.Contains("location.origin", e); Assert.Contains("content=\"default-src 'none'; script-src 'self' 'unsafe-inline'; connect-src 'self'", e);
    }

    static async Task<(int Code, JsonNode? Json)> Ruf(HttpClient h, HttpMethod m, string weg, JsonNode? k = null, (string Id, string Key)? wer = null, Action<HttpRequestMessage>? mehr = null)
    {
        using var q = new HttpRequestMessage(m, weg); if (k is not null) q.Content = JsonContent.Create(k); if (wer is { } w) { q.Headers.Add("X-Spieler", w.Id); q.Headers.Add("Authorization", "Bearer " + w.Key); } mehr?.Invoke(q); using var a = await h.SendAsync(q); var t = await a.Content.ReadAsStringAsync(); return ((int)a.StatusCode, t.Length == 0 ? null : JsonNode.Parse(t));
    }

    [Fact(DisplayName = "T-0825c Spiele-Server im Netz: fremde Webseiten und fremde Hostnamen kommen nicht durch, Verwaltung nur mit Schlüssel, kaputte Anfragen bekommen eine Antwort")]
    public async Task Netz()
    {
        var e = E(); e.Webseiten = ["https://spiel.example"]; e.NeueJeStunde = 2; const string V = "verwaltung-nur-im-test-1"; await using var s = await Server.Starten(Neu(e), IPAddress.Loopback, 0, null, V); using var h = new HttpClient { BaseAddress = new($"http://127.0.0.1:{s.Port}") };
        Assert.Equal(403, (await Ruf(h, HttpMethod.Get, "/api", null, null, q => q.Headers.Add("Origin", "https://boese.example"))).Code); Assert.Equal(200, (await Ruf(h, HttpMethod.Get, "/api", null, null, q => q.Headers.Add("Origin", "https://spiel.example"))).Code); Assert.Equal(421, (await Ruf(h, HttpMethod.Get, "/api", null, null, q => q.Headers.Host = "boese.example")).Code); Assert.Equal(403, (await Ruf(h, HttpMethod.Get, "/verwaltung/spieler", null, null, q => { q.Headers.Add("Origin", "https://spiel.example"); q.Headers.Add("Authorization", "Bearer " + V); })).Code);
        var (c, n) = await Ruf(h, HttpMethod.Post, "/api/spieler", new JsonObject { ["name"] = "Erika Muster" }); Assert.Equal(201, c); var ich = ((string)n!["id"]!, (string)n["schluessel"]!); Assert.Equal(401, (await Ruf(h, HttpMethod.Post, "/api/lauf", new JsonObject { ["liste"] = "summe" })).Code); var lauf = (string)(await Ruf(h, HttpMethod.Post, "/api/lauf", new JsonObject { ["liste"] = "summe" }, ich)).Json!["lauf"]!; Assert.Equal(400, (await Ruf(h, HttpMethod.Post, "/api/punkte", new JsonObject { ["lauf"] = lauf, ["punkte"] = 1.5 }, ich)).Code); Assert.Equal(1, (int)(await Ruf(h, HttpMethod.Post, "/api/punkte", new JsonObject { ["lauf"] = lauf, ["punkte"] = 12 }, ich)).Json!["rang"]!); Assert.Equal("Erika Muster", (string)(await Ruf(h, HttpMethod.Get, "/api/listen/summe?zeit=woche")).Json![0]!["name"]!);
        foreach (var t in new[] { "{", "[]", "\"x\"", new string('[', 500), "{\"name\":5}" }) { using var a = await h.PostAsync("/api/spieler", new StringContent(t, Encoding.UTF8, "application/json")); Assert.InRange((int)a.StatusCode, 400, 429); Assert.Contains("fehler", await a.Content.ReadAsStringAsync()); } try { using var h3 = new HttpClient { BaseAddress = h.BaseAddress }; using var gross = await h3.PutAsync("/api/stand/1", new ByteArrayContent(new byte[2_000_000])); Assert.InRange((int)gross.StatusCode, 400, 413); } catch (HttpRequestException) { /* Der Server legt bei zu großen Anfragen auch einfach auf. */ } Assert.Equal(429, (await Ruf(h, HttpMethod.Post, "/api/spieler", new JsonObject { ["name"] = "Noch einer" })).Code);
        Assert.Equal(401, (await Ruf(h, HttpMethod.Get, "/verwaltung/spieler")).Code); Assert.Single((await Ruf(h, HttpMethod.Get, "/verwaltung/spieler", null, null, q => q.Headers.Add("Authorization", "Bearer " + V))).Json!.AsArray()); Assert.Equal(204, (await Ruf(h, HttpMethod.Delete, "/api/spieler", null, ich)).Code); Assert.Equal(401, (await Ruf(h, HttpMethod.Get, "/api/spieler", null, ich)).Code); Assert.Equal(0, s.Buch.Anzahl);
        using var gross2 = new Spielbuch(E(), Path.Combine(_dir, "zwei"), _geheim); await Assert.ThrowsAsync<IOException>(() => Server.Starten(gross2, IPAddress.Loopback, s.Port, null, null));
    }

    [Fact(DisplayName = "T-0825c Spiele-Server: Zwei Spieler reden im Raum, der dritte passt nicht hinein, ohne Anmeldung geht nichts")]
    public async Task Raum()
    {
        var e = E(); e.RaumSpieler = 2; await using var s = await Server.Starten(Neu(e), IPAddress.Loopback, 0, null, null); using var h = new HttpClient { BaseAddress = new($"http://127.0.0.1:{s.Port}") }; var sp = new[] { "Anna", "Ben", "Cem" }.Select(n => s.Buch.Anmelden(n)).ToList(); var code = (string)(await Ruf(h, HttpMethod.Post, "/api/raum", null, (sp[0].Id, sp[0].Schluessel))).Json!["raum"]!; using var zeit = new CancellationTokenSource(20_000);
        async Task<ClientWebSocket> Rein(string id, string key, string raum) { var w = new ClientWebSocket(); await w.ConnectAsync(new($"ws://127.0.0.1:{s.Port}/api/raum/{raum}"), zeit.Token); await Schick(w, new JsonObject { ["id"] = id, ["schluessel"] = key }); return w; } async Task Schick(ClientWebSocket w, JsonObject o) => await w.SendAsync(Encoding.UTF8.GetBytes(o.ToJsonString()), WebSocketMessageType.Text, true, zeit.Token); async Task<JsonNode?> Lies(ClientWebSocket w) { var p = new byte[9000]; var r = await w.ReceiveAsync(p.AsMemory(), zeit.Token); return r.MessageType == WebSocketMessageType.Close ? null : JsonNode.Parse(Encoding.UTF8.GetString(p, 0, r.Count)); }
        using var a = await Rein(sp[0].Id, sp[0].Schluessel, code); Assert.Equal(sp[0].Id, (string)(await Lies(a))!["gastgeber"]!); using var b = await Rein(sp[1].Id, sp[1].Schluessel, code); Assert.Equal(2, (await Lies(b))!["spieler"]!.AsArray().Count); Assert.Equal("Ben", (string)(await Lies(a))!["name"]!); using var c = await Rein(sp[2].Id, sp[2].Schluessel, code); Assert.Null(await Lies(c)); Assert.Contains("voll", c.CloseStatusDescription); using var f = await Rein(sp[2].Id, "falsch", code); Assert.Null(await Lies(f)); using var w = await Rein(sp[2].Id, sp[2].Schluessel, "GIBTSNICHT"); Assert.Null(await Lies(w));
        await Schick(a, new() { ["daten"] = new JsonObject { ["x"] = 3, ["t"] = "</script>Ä😀" } }); var m = await Lies(b); Assert.Equal(sp[0].Id, (string)m!["von"]!); Assert.Equal("</script>Ä😀", (string)m["daten"]!["t"]!); await a.CloseAsync(WebSocketCloseStatus.NormalClosure, "", zeit.Token); m = await Lies(b); Assert.Equal("weg", (string)m!["typ"]!); Assert.Equal(sp[1].Id, (string)m["gastgeber"]!);
    }
}

/// <summary>T-0825c „Spiele-Server &amp; Bestenlisten“ vom Klick bis zur Datei.</summary>
[Collection("Claude")]
public class T0825cSpielserver_Ui
{
    const string K = MainWindow.SpielserverKey;
    static GsBuch B(ProgramDocument d) => MainWindow.GsLies(d);

    [AvaloniaFact(DisplayName = "T-0825c Spiele-Server: Über die Menüleiste anlegen und bearbeiten; falsche Eingaben ändern nichts")]
    public void Bauen()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            var d = Open(w, K); w.Show(K); Settle(); Menue(w, K, "gs-neu-mehr"); Menue(w, K, "gs-neu-weniger"); Assert.Equal(2, B(d).Listen.Count); Assert.False(SpielserverPlan.Aktiv(B(d))!.Hoeher); Tippe(w, "gs-name", "Schnellste Runde"); Tippe(w, "gs-id", "runde"); Tippe(w, "gs-max", "90.000"); var l = SpielserverPlan.Aktiv(B(d))!; Assert.Equal(("runde", "Schnellste Runde", 90_000L), (l.Id, l.Name, l.Max)); Tippe(w, "gs-id", "Böse Id"); Assert.Contains("Kennung", w.ProgramMessage(K)); Assert.Equal("runde", SpielserverPlan.Aktiv(B(d))!.Id);
            foreach (var a in SpielserverPlan.Ansichten) Menue(w, K, "gs-v-" + a.Id); Menue(w, K, "gs-v-schutz"); Tippe(w, "gs-woerter", "eins\nzwei"); Assert.Equal(2, B(d).GesperrteWoerter.Count); Tippe(w, "gs-seiten", "https://spiel.example/"); Assert.Equal("https://spiel.example", B(d).Webseiten.Single()); Tippe(w, "gs-port", "80"); Assert.Equal(8095, B(d).Port); Menue(w, K, "gs-v-listen"); Menue(w, K, "gs-weg"); Assert.Single(B(d).Listen); d.Undo(); Assert.Equal(2, B(d).Listen.Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c Spiele-Server: Starten, Punkte melden, Liste sehen, sperren, Daten sichern und löschen; alle Exporte entstehen; mit dem Fenster endet der Server")]
    public async Task Betrieb()
    {
        var (w, _, root) = Ui.Open(); var zu = false;
        try
        {
            var d = Open(w, K, "beispiel"); GeldSetz(d); Tap(w, "prog-cmd-gs-start"); await Until(() => w.GsServer(d) is not null, 20000, () => w.ProgramMessage(K)); await Until(() => w.ProgramMessage(K).Contains("nur auf diesem PC")); w.Show(K); Settle(); var s = w.GsServer(d)!; using var h = new HttpClient { BaseAddress = new($"http://127.0.0.1:{s.Port}") }; Assert.Contains("Fang den Punkt", await h.GetStringAsync("/")); Assert.Contains("class SpielServer", await h.GetStringAsync("/spielserver.js")); Assert.Equal(HttpStatusCode.NotFound, (await h.GetAsync("/journal.jsonl")).StatusCode);
            var (id, _, _) = s.Buch.Anmelden("Erika Muster"); var lauf = s.Buch.Lauf(id, "punkte"); s.Buch.Melden(id, lauf, 12); Tap(w, "gs-neu-laden"); Assert.NotNull(w.TryFind<Control>("gs-platz-1")); var r = await T0825cHilfe.Alle(w, K, "projekt", "browser", "godot", "einstellungen", "liste"); Assert.Contains("1;\"Erika Muster\";12", File.ReadAllText(r["liste"]).Replace("1;Erika Muster;12", "1;\"Erika Muster\";12")); using (var z = ZipFile.OpenRead(r["projekt"])) Assert.Equal(11, z.Entries.Count);
            Tap(w, "gs-daten-" + id); Assert.Contains("Erika Muster", File.ReadAllText(Assert.Single(Directory.GetFiles(root, $"Auskunft {id}.json", SearchOption.AllDirectories)))); Tap(w, "gs-sperr-" + id); Assert.Empty(s.Buch.Plaetze("punkte")); Tap(w, "gs-sperr-" + id); Assert.Single(s.Buch.Plaetze("punkte")); Tap(w, "gs-del-" + id); Assert.Equal(1, s.Buch.Anzahl); Tap(w, "gs-weg-nein"); Assert.Equal(1, s.Buch.Anzahl); Tap(w, "gs-del-" + id); Tap(w, "gs-weg-ja"); Assert.Equal(0, s.Buch.Anzahl);
            Assert.DoesNotContain(w.Core.Secrets.Get("spielserver-" + B(d).Kennung)!, d.Data.ToJsonString()); Tap(w, "gs-aus"); await Until(() => w.ProgramMessage(K).Contains("ist aus"), 10000); w.Show(K); Settle(); await Assert.ThrowsAnyAsync<HttpRequestException>(() => h.GetAsync("/api")); Tap(w, "gs-an"); await Until(() => w.GsServer(d) is not null); var port = w.GsServer(d)!.Port; w.Close(); zu = true; using var h2 = new HttpClient(); await Assert.ThrowsAnyAsync<HttpRequestException>(() => h2.GetAsync($"http://127.0.0.1:{port}/api"));
        }
        finally { if (!zu) w.Close(); }
    }
    /// <summary>Ohne Mindestdauer, damit der Test nicht neun Sekunden spielt.</summary>
    static void GeldSetz(ProgramDocument d) => d.Edit("Test", x => { x["listen"]![0]!["minSekunden"] = 0; });

    [AvaloniaFact(DisplayName = "T-0825c Spiele-Server: Der Lasttest misst echte Anfragen, die Liste stimmt danach; eigene Daten bleiben unberührt")]
    public async Task Last()
    {
        var (w, _, _) = Ui.Open();
        try { var d = Open(w, K, "beispiel"); var beleg = Environment.GetEnvironmentVariable("TRENDO_T0825C_ECHT"); _ = beleg is null ? w.GsLasttest(d, 10, 1) : w.GsLasttest(d); await Until(() => w.ProgramMessage(K).Contains("je Sekunde") || w.ProgramMessage(K).Contains("Fehler"), 60000, () => w.ProgramMessage(K)); Assert.Contains("kein Fehler", w.ProgramMessage(K)); w.Show(K); Settle(); Assert.NotNull(w.TryFind<Control>("gs-last-ok")); var f = File.ReadAllText(await Exportiere(w, K, "bericht")); Assert.Contains("| Bestenliste stimmt | ja |", f); if (beleg is not null) File.WriteAllText(Path.Combine(beleg, "spielserver-lasttest.md"), f); Assert.Null(w.GsServer(d)); }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c Spiele-Server: Das exportierte Projekt baut mit dotnet, startet nur auf 127.0.0.1 und merkt sich Punkte über einen Neustart")]
    public async Task Projekt()
    {
        var o = Directory.CreateTempSubdirectory("t0825c-projekt-").FullName; Process? p = null;
        try
        {
            var b = SpielserverPlan.Beispiel(); b.Name = "Ä \"Test\" ${x} 😀"; b.Listen[0].MinSekunden = 0; foreach (var (pfad, text) in SpielserverPlan.Projekt(b)) { var f = Path.Combine(o, pfad); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, text); }
            Process Start(params string[] a) { var i = new ProcessStartInfo("dotnet") { WorkingDirectory = o, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = new UTF8Encoding(false), UseShellExecute = false, CreateNoWindow = true }; foreach (var x in a) i.ArgumentList.Add(x); i.Environment["SPIEL_PORT"] = "0"; i.Environment["MSBUILDDISABLENODEREUSE"] = "1"; return Process.Start(i)!; }
            using (var bau = Start("build", "-c", "Release", "-o", "fertig", "--disable-build-servers", "-nologo")) { var t = bau.StandardOutput.ReadToEndAsync(); await bau.WaitForExitAsync(); Assert.True(bau.ExitCode == 0, await t); Assert.DoesNotContain("warning", await t); }
            async Task<HttpClient> An() { p = Start(Path.Combine("fertig", "SpielServer.dll")); var z = await p.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(30)); Assert.Contains("läuft auf http://127.0.0.1:", z ?? await p.StandardError.ReadToEndAsync()); return new() { BaseAddress = new(System.Text.RegularExpressions.Regex.Match(z!, @"http://127\.0\.0\.1:\d+").Value) }; } async Task Aus() { p!.Kill(true); await p.WaitForExitAsync(); p.Dispose(); p = null; }
            using (var h = await An()) { Assert.Equal(b.Name, (string)JsonNode.Parse(await h.GetStringAsync("/api"))!["name"]!); Assert.Contains("Fang den Punkt", await h.GetStringAsync("/")); var n = JsonNode.Parse(await (await h.PostAsJsonAsync("/api/spieler", new { name = "Erika Muster" })).Content.ReadAsStringAsync())!; h.DefaultRequestHeaders.Add("X-Spieler", (string)n["id"]!); h.DefaultRequestHeaders.Add("Authorization", "Bearer " + (string)n["schluessel"]!); var l = JsonNode.Parse(await (await h.PostAsJsonAsync("/api/lauf", new { liste = "punkte" })).Content.ReadAsStringAsync())!; Assert.True((await h.PostAsJsonAsync("/api/punkte", new { lauf = (string)l["lauf"]!, punkte = 7 })).IsSuccessStatusCode); Assert.Equal(HttpStatusCode.NotFound, (await h.GetAsync("/verwaltung/spieler")).StatusCode); await Aus(); }
            using (var h = await An()) { Assert.Equal(7, (int)JsonNode.Parse(await h.GetStringAsync("/api/listen/punkte"))![0]!["punkte"]!); await Aus(); }
        }
        finally { if (p is not null) { p.Kill(true); p.WaitForExit(); } for (var i = 0; ; i++) try { Directory.Delete(o, true); break; } catch (Exception e) when (i < 20 && e is IOException or UnauthorizedAccessException) { await Task.Delay(200); } }
    }

    [AvaloniaFact(DisplayName = "T-0825c Spiele-Server: Claude legt über die echte Brücke eine Liste an, ändert sie, speichert und exportiert")]
    public Task Claude_baut() => T0825cHilfe.ClaudeBaut(K, "beispiel", "gs-neu-mehr", "listen", "name", "einstellungen", f => Assert.Contains("von-claude", File.ReadAllText(f)));

    [AvaloniaFact(DisplayName = "T-0825c Spiele-Server Gegenprobe: Notiz, Kennung, weitere Webseiten, Starten und Stoppen bleiben für Claude gesperrt")]
    public Task Claude_grenzen() => T0825cHilfe.ClaudeGrenzen(K, "beispiel", [("notiz", "\"x\""), ("kennung", "\"abcdef0123456789\""), ("webseiten", "[\"https://boese.example\"]")], ["gs-ordner"]);

    [AvaloniaFact(DisplayName = "T-0825i Spiele-Server: Claude startet, öffnet und stoppt den Server im eigenen Projekt, im fremden nicht")]
    public async Task Claude_startet()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, K, "beispiel"); var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "c")); Task<PlatteE2E.Antwort> B(string b) => PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = b }, true); Assert.False((await B("gs-start")).Failed); await Until(() => w.GsServer(d) is not null, 15000, () => w.ProgramMessage(K)); Assert.False((await B("gs-spiel-auf")).Failed); Assert.False((await B("gs-stopp")).Failed); Assert.Null(w.GsServer(d));
            d.Edit("x", x => x["name"] = "Fremd"); d.NeueHerkunft(); Assert.False(w.EwVertraut(d)); var r = await B("gs-start"); Assert.True(r.Failed || r.Text.Contains("kommt nicht von diesem PC"), r.Text); Assert.Null(w.GsServer(d)); Assert.False(w.DdLaeuft(K));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c Spiele-Server: Die lokale KI legt eine Liste erst nach Ja an, Vorhandenes bleibt, Notizen gehen nicht an die KI")]
    public async Task Ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try { await KiLauf(w, K, Plan("bestenliste.anlegen", new() { ["name"] = "Schläge", ["besser"] = "weniger" }), "Leg bitte eine Bestenliste an, bei der wenige Schläge am besten sind", x => x["notiz"] = "GEHEIM-77", d => { Assert.Equal(3, B(d).Listen.Count); Assert.False(B(d).Listen[2].Hoeher); }); }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c ECHT: lokale KI in „Spiele-Server & Bestenlisten“")]
    public Task Echt_ki() => T0825cHilfe.Echt(K, "Spiele-Server & Bestenlisten", "ki-spielserver.md", "Leg bitte eine Bestenliste für die schnellste Rundenzeit in meinem Rennspiel an", d => { var l = B(d).Listen; Assert.Equal(3, l.Count); Assert.False(l[2].Hoeher); return $"Neue Bestenliste: {l[2].Name}, weniger ist besser"; });
}
