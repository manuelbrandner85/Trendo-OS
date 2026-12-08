using System.Diagnostics;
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
using Trendo.Core.Entwickeln.Spielserver;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825k: Punkte und eigene Dateien überstehen jeden Start, auch wenn Claude ihn auslöst; Räume je Spieler sind begrenzt.</summary>
[Collection("Claude")]
public class T0825kSpielserver_Ui
{
    const string K = MainWindow.SpielserverKey;
    static Einstellungen E(params string[] listen) => new() { Listen = [.. listen.Select(l => new Liste { Id = l })] };
    static void Melde(SpielServer.Server s, string id, string liste, long p) => s.Buch.Melden(id, s.Buch.Lauf(id, liste), p);
    static async Task Start(MainWindow w, ProgramDocument d) { await w.GsStart(d); Assert.True(w.GsServer(d) is not null, w.ProgramMessage(K)); w.Show(K); Settle(); }
    static async Task Aus(MainWindow w) { w.Show(K); Settle(); Tap(w, "gs-aus"); await Until(() => w.ProgramMessage(K).Contains("ist aus"), 15000, () => w.ProgramMessage(K)); w.Show(K); Settle(); }
    static void Offen(ProgramDocument d) => d.Edit("Test", x => { foreach (var l in x["listen"]!.AsArray()) { l!["minSekunden"] = 0; l["jeSekunde"] = 0; } });

    [Fact(DisplayName = "T-0825k G2: Punkte einer fehlenden Liste bleiben über Neustart, Verdichten und Umbenennen eines Spielers; Löschen eines Spielers nimmt sie mit")]
    public void Fehlende_Liste()
    {
        var dir = Directory.CreateTempSubdirectory("t0825k-").FullName; var g = RandomNumberGenerator.GetBytes(32);
        try
        {
            string a, z; using (var b = new Spielbuch(E("eins", "zwei"), dir, g)) { (a, _, _) = b.Anmelden("Erika Muster"); (z, _, _) = b.Anmelden("Zoë"); b.Melden(a, b.Lauf(a, "zwei"), 70); b.Melden(z, b.Lauf(z, "zwei"), 50); }
            for (var i = 0; i < 2; i++) using (var b = new Spielbuch(E("eins"), dir, g)) { b.Umbenennen(a, "Erika " + i); Assert.Contains("70", b.Auskunft(a).ToJsonString()); }
            using (var b = new Spielbuch(E("eins", "zwei"), dir, g)) Assert.Equal([70L, 50L], b.Plaetze("zwei").Select(p => p.Punkte));
            using (var b = new Spielbuch(E("eins"), dir, g)) b.Loeschen(z); using (var b = new Spielbuch(E("eins", "zwei"), dir, g)) { Assert.Equal(70, Assert.Single(b.Plaetze("zwei")).Punkte); b.Melden(a, b.Lauf(a, "zwei"), 90); }
            using (var b = new Spielbuch(E("eins"), dir, g)) b.Loeschen(a); Assert.DoesNotContain(a, File.ReadAllText(Path.Combine(dir, "journal.jsonl")));
        }
        finally { Directory.Delete(dir, true); }
    }

    [AvaloniaFact(DisplayName = "T-0825k G2: Claude entfernt eine Liste und startet neu: Punkte bleiben. Neue Kennung nimmt sie mit. Löschen geht nur durch die Person")]
    public async Task Punkte_bleiben()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, K, "beispiel"); Offen(d); await Start(w, d); var (id, _, _) = w.GsServer(d)!.Buch.Anmelden("Erika Muster"); Melde(w.GsServer(d)!, id, "punkte", 120); await Aus(w); var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "c")); async Task B(string b) { var r = await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = b }, true); Assert.False(r.Failed, r.Text); await Until(() => !w.DdLaeuft(K), 15000); Settle(); }
            d.Edit("Wahl", x => x["aktiv"] = "punkte"); await B("gs-weg"); Assert.Single(MainWindow.GsLies(d).Listen); await B("gs-start"); w.Show(K); Settle(); Assert.NotNull(w.TryFind<Control>("gs-verwaist-punkte")); PlatteE2E.End(); Tap(w, "gs-aus"); await Until(() => !w.DdLaeuft(K) && w.GsServer(d) is null, 15000); d.Undo(); while (MainWindow.GsLies(d).Listen.Count < 2) d.Undo();
            await Start(w, d); Assert.Equal(120, Assert.Single(w.GsServer(d)!.Buch.Plaetze("punkte")).Punkte); Melde(w.GsServer(d)!, id, "punkte", 130); await Aus(w);
            d.Edit("Wahl", x => { x["aktiv"] = "punkte"; x["ansicht"] = "listen"; }); w.Show(K); Settle(); Tippe(w, "gs-id", "muenzen"); w.GsNeu(d, true); Assert.DoesNotContain(MainWindow.GsLies(d).Listen, l => l.Id == "punkte"); d.Edit("Wahl", x => x["aktiv"] = "muenzen"); await Start(w, d); Assert.Equal(130, Assert.Single(w.GsServer(d)!.Buch.Plaetze("muenzen")).Punkte);
            Tap(w, "gs-leer"); Tap(w, "gs-leer-nein"); Assert.Single(w.GsServer(d)!.Buch.Plaetze("muenzen")); Tap(w, "gs-leer"); Tap(w, "gs-leer-ja"); Assert.Empty(w.GsServer(d)!.Buch.Plaetze("muenzen")); Assert.Equal(1, w.GsServer(d)!.Buch.Anzahl);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825k G2: Wo die Punkte liegen, ändert Claude über die Brücke nicht")]
    public Task Ablage_fest() => T0825cHilfe.ClaudeGrenzen(K, "beispiel", [("listen/0/ablage", "\"andere\"")], []);

    [AvaloniaFact(DisplayName = "T-0825k G1: Eigene index.html bleibt, wenn Claude den Server startet; geänderte spielserver.js kommt zur Seite; das unveränderte Beispiel wird erneuert")]
    public async Task Eigene_Dateien()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, K, "beispiel"); await Start(w, d); await Aus(w); var index = Directory.GetFiles(root, "index.html", SearchOption.AllDirectories).Single(f => Path.GetFileName(Path.GetDirectoryName(f)) == "www"); var js = Path.Combine(Path.GetDirectoryName(index)!, "spielserver.js"); var vorlage = File.ReadAllText(js);
            d.Edit("Liste", x => x["listen"]![0]!["id"] = "sterne"); await Start(w, d); Assert.Contains("sterne", File.ReadAllText(index)); await Aus(w); File.WriteAllText(index, "<h1>Mein Spiel</h1>"); File.WriteAllText(js, "// meins");
            var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "c")); var r = await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = "gs-start" }, true); Assert.False(r.Failed, r.Text); await Until(() => w.GsServer(d) is not null && !w.DdLaeuft(K), 15000); Assert.Equal("<h1>Mein Spiel</h1>", File.ReadAllText(index)); Assert.Equal(vorlage, File.ReadAllText(js)); Assert.Contains("// meins", Directory.GetFiles(Path.GetDirectoryName(js)!, "*.js").Select(File.ReadAllText)); Assert.Contains("index.html bleibt", w.ProgramMessage(K));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [Fact(DisplayName = "T-0825k G3: Ein Spieler hält höchstens fünf Räume offen, andere Spieler können weiter öffnen")]
    public async Task Raeume()
    {
        var dir = Directory.CreateTempSubdirectory("t0825k-").FullName;
        try
        {
            await using var s = await SpielServer.Server.Starten(new Spielbuch(E("eins"), dir, RandomNumberGenerator.GetBytes(32)), IPAddress.Loopback, 0, null, null, CancellationToken.None); using var h = new HttpClient { BaseAddress = new($"http://127.0.0.1:{s.Port}") };
            async Task<HttpStatusCode> Auf((string Id, string Key, string) p) { using var q = new HttpRequestMessage(HttpMethod.Post, "/api/raum"); q.Headers.Add("X-Spieler", p.Id); q.Headers.Add("Authorization", "Bearer " + p.Key); using var a = await h.SendAsync(q); return a.StatusCode; }
            var e = s.Buch.Anmelden("Erika Muster"); var z = s.Buch.Anmelden("Zoë"); for (var i = 0; i < 5; i++) Assert.Equal(HttpStatusCode.Created, await Auf(e)); for (var i = 0; i < 20; i++) Assert.Equal(HttpStatusCode.TooManyRequests, await Auf(e)); Assert.Equal(HttpStatusCode.Created, await Auf(z)); Assert.Equal(6, s.Raumzahl);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact(DisplayName = "T-0825k B15: Eine neue Bestenliste nimmt die Punkte aller Vorlagen aus „Pixel-Spiele“ an, auch nach einem kurzen Lauf")]
    public void Vorgabe()
    {
        var b = new GsBuch(); var l = SpielserverPlan.Neu(b, "Punkte", true); Assert.True(l.JeSekunde >= 500 && l.MinSekunden <= 1 && l.Max >= 1_000_000, $"{l.JeSekunde} je Sekunde, ab {l.MinSekunden} s, bis {l.Max}");
    }

    [AvaloniaFact(DisplayName = "T-0825k B14: „Server stoppen“ hält die Oberfläche nicht an, auch wenn eine Anfrage hängt; der nächste Start wartet auf das Ende")]
    public async Task Stopp_im_Hintergrund()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, K, "beispiel"); await Start(w, d); var port = w.GsServer(d)!.Port; using var c = new System.Net.Sockets.TcpClient(); await c.ConnectAsync(IPAddress.Loopback, port, CancellationToken.None); await c.GetStream().WriteAsync(Encoding.ASCII.GetBytes($"POST /api/spieler HTTP/1.1\r\nHost: 127.0.0.1:{port}\r\nContent-Type: application/json\r\nContent-Length: 50\r\n\r\n{{"), CancellationToken.None); await Task.Delay(300, CancellationToken.None);
            var uhr = Stopwatch.StartNew(); Tap(w, "gs-aus"); Assert.True(uhr.ElapsedMilliseconds < 1500, $"Oberfläche stand {uhr.ElapsedMilliseconds} ms"); Assert.Null(w.GsServer(d)); await Until(() => !w.DdLaeuft(K), 15000); await Start(w, d);
        }
        finally { w.Close(); }
    }
}
