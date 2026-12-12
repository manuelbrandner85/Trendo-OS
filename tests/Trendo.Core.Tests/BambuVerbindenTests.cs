using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using Trendo.Core.Cad;
using Trendo.Core.Print3D;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0819 Punkt 3, 7, 10, 12: Verbindungsabbruch erkennen, Befehlswirkung prüfen, AMS-Zuordnung, 3MF mit Bauteildateien, Platte je Modell, Druckverlauf, Wartung.</summary>
public class BambuVerbindenTests
{
    const string Serial = "01S00C123456789";

    /// <summary>Nachgebauter Drucker auf 127.0.0.1: nimmt die Anmeldung an, schickt dann <paramref name="afterConnect"/>.</summary>
    static async Task<(BambuClient Client, NetworkStream Server, TcpListener L)> Pair(CancellationToken ct, TimeSpan? silence = null)
    {
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        var accept = l.AcceptTcpClientAsync(ct).AsTask();
        var tcp = new TcpClient(); await tcp.ConnectAsync(IPAddress.Loopback, port, ct);
        var srv = (await accept).GetStream();
        var c = new BambuClient(new BambuPrinter("Test", "127.0.0.1", Serial), "12345678") { SilenceLimit = silence ?? TimeSpan.FromSeconds(60) };
        var connecting = c.ConnectAsync(tcp.GetStream(), ct);
        await Mqtt.ReadAsync(srv, ct); await srv.WriteAsync(new byte[] { 0x20, 2, 0, 0 }, ct);
        await Mqtt.ReadAsync(srv, ct); await Mqtt.ReadAsync(srv, ct);
        await connecting;
        return (c, srv, l);
    }

    [Fact(DisplayName = "T-0819 P3: Drucker beendet die Verbindung → Lost wird gemeldet und Connected ist false (vorher blieb „verbunden“ stehen)")]
    public async Task Abbruch_wird_erkannt()
    {
        var ct = CancellationToken.None;
        var (c, srv, l) = await Pair(ct);
        var lost = new TaskCompletionSource<string>();
        c.Lost += why => lost.TrySetResult(why);
        Assert.True(c.Connected);
        srv.Close(); l.Stop();
        var why = await lost.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
        Assert.False(c.Connected); Assert.False(string.IsNullOrWhiteSpace(why));
        await Assert.ThrowsAsync<IOException>(() => c.Light(true, ct)); // Befehle melden ehrlich „keine Verbindung“
        await c.DisposeAsync();
    }

    [Fact(DisplayName = "T-0819 P3: Drucker schweigt länger als erlaubt → Verbindung gilt als verloren")]
    public async Task Schweigen_wird_erkannt()
    {
        var ct = CancellationToken.None;
        var (c, srv, l) = await Pair(ct, TimeSpan.FromSeconds(2));
        var lost = new TaskCompletionSource<string>(); c.Lost += why => lost.TrySetResult(why);
        Assert.Contains("antwortet nicht", await lost.Task.WaitAsync(TimeSpan.FromSeconds(15), ct));
        await c.DisposeAsync(); srv.Dispose(); l.Stop();
    }

    [Fact(DisplayName = "T-0819 P3: Eigenes Trennen meldet keinen Verbindungsverlust")]
    public async Task Trennen_ist_kein_Verlust()
    {
        var ct = CancellationToken.None;
        var (c, srv, l) = await Pair(ct);
        var lost = false; c.Lost += _ => lost = true;
        await c.DisposeAsync(); await Task.Delay(300, ct);
        Assert.False(lost); srv.Dispose(); l.Stop();
    }

    [Fact(DisplayName = "T-0819 P3: Befehlswirkung – WaitForAsync erkennt die Übernahme im Status und meldet false ohne Reaktion")]
    public async Task Befehl_wirkt_oder_nicht()
    {
        var ct = CancellationToken.None;
        var (c, srv, l) = await Pair(ct);
        var wait = c.WaitForAsync((_, d) => d.LightOn == true, TimeSpan.FromSeconds(5), ct);
        await Mqtt.ReadAsync(srv, ct); // pushall
        await srv.WriteAsync(Mqtt.Publish($"device/{Serial}/report", """{"print":{"lights_report":[{"node":"chamber_light","mode":"on"}]}}"""), ct);
        Assert.True(await wait);
        Assert.False(await c.WaitForAsync((_, d) => d.SpeedLevel == 4, TimeSpan.FromMilliseconds(400), ct));
        await c.DisposeAsync(); srv.Dispose(); l.Stop();
    }

    [Fact(DisplayName = "T-0819 P3: Druckstart mit ams_mapping – passendes Fach nach Sorte, sonst aktives; ohne AMS kein Mapping")]
    public void Ams_mapping()
    {
        BambuTray[] trays = [new(1, 1, "PETG", "#fff", 50, true), new(1, 3, "PLA", "#000", 80, false), new(2, 2, "PLA", "#f00", 90, false)];
        Assert.Equal(2, BambuClient.PickTray(trays, "PLA"));   // erstes passendes PLA: Einheit 1, Fach 3 → 2
        Assert.Equal(0, BambuClient.PickTray(trays, "ABS"));   // keine Sorte passt → aktives Fach
        Assert.Null(BambuClient.PickTray([], "PLA"));
        var o = JsonNode.Parse(BambuClient.StartPayload("a.gcode.3mf", 1, true, "1", amsMapping: [5]))!["print"]!;
        Assert.Equal(5, o["ams_mapping"]![0]!.GetValue<int>());
        Assert.Null(JsonNode.Parse(BambuClient.StartPayload("a.gcode.3mf", 1, false, "1"))!["print"]!["ams_mapping"]);
    }

    [Fact(DisplayName = "T-0819 P10: 3MF wie aus Bambu Studio/MakerWorld – Netz in 3D/Objects/object_1.model, per p:path und Verschiebung eingebunden")]
    public void Dreimf_mit_Objektdateien()
    {
        var f = Path.Combine(Path.GetTempPath(), "trendo-t0819-" + Guid.NewGuid().ToString("N") + ".3mf");
        try
        {
            using (var z = ZipFile.Open(f, ZipArchiveMode.Create))
            {
                void W(string n, string t) { using var w = new StreamWriter(z.CreateEntry(n).Open()); w.Write(t); }
                W("3D/3dmodel.model", """<model unit="millimeter" xmlns="http://schemas.microsoft.com/3dmanufacturing/core/2015/02" xmlns:p="http://schemas.microsoft.com/3dmanufacturing/production/2015/06"><resources><object id="2" type="model"><components><component p:path="/3D/Objects/object_1.model" objectid="1" transform="1 0 0 0 1 0 0 0 1 0 0 0"/></components></object></resources><build><item objectid="2" transform="1 0 0 0 1 0 0 0 1 100 50 0"/></build></model>""");
                W("3D/Objects/object_1.model", """<model unit="millimeter" xmlns="http://schemas.microsoft.com/3dmanufacturing/core/2015/02"><resources><object id="1" type="model"><mesh><vertices><vertex x="0" y="0" z="0"/><vertex x="10" y="0" z="0"/><vertex x="0" y="10" z="0"/><vertex x="0" y="0" z="5"/></vertices><triangles><triangle v1="0" v2="1" v3="2"/><triangle v1="0" v2="1" v3="3"/></triangles></mesh></object></resources></model>""");
            }
            var m = PrintPrep.Read3mf(f);
            Assert.Equal(2, m.Triangles);
            var (lo, hi) = PrintPrep.Bounds(m);
            Assert.Equal((100, 50, 110, 60, 5), (lo.X, lo.Y, hi.X, hi.Y, hi.Z));
        }
        finally { File.Delete(f); }
    }

    /// <summary>Kleine 3MF nur mit 3D/3dmodel.model schreiben.</summary>
    static string Mini3mf(string resources, string build)
    {
        var f = Path.Combine(Path.GetTempPath(), "trendo-t0819-" + Guid.NewGuid().ToString("N") + ".3mf");
        using var z = ZipFile.Open(f, ZipArchiveMode.Create);
        using var w = new StreamWriter(z.CreateEntry("3D/3dmodel.model").Open());
        w.Write($"""<model unit="millimeter" xmlns="http://schemas.microsoft.com/3dmanufacturing/core/2015/02"><resources>{resources}</resources><build>{build}</build></model>""");
        return f;
    }

    static string Tri(int id, int count) => $"""<object id="{id}" type="model"><mesh><vertices><vertex x="0" y="0" z="0"/><vertex x="1" y="0" z="0"/><vertex x="0" y="1" z="0"/></vertices><triangles>{string.Concat(Enumerable.Repeat("""<triangle v1="0" v2="1" v3="2"/>""", count))}</triangles></mesh></object>""";
    static string Comps(int id, int child, int n) => $"""<object id="{id}" type="model"><components>{string.Concat(Enumerable.Repeat($"""<component objectid="{child}"/>""", n))}</components></object>""";

    [Fact(DisplayName = "T-0819 Sicherheit: 3MF-„Bauteil-Bombe“ (6 Ebenen × 10 Verweise = 1 Mio. Einsätze in wenigen KB) bricht mit klarer Meldung ab statt den PC zu blockieren")]
    public void Dreimf_bauteil_bombe()
    {
        var res = Tri(1, 1) + string.Concat(Enumerable.Range(2, 6).Select(i => Comps(i, i - 1, 10)));
        var f = Mini3mf(res, """<item objectid="7"/>""");
        try
        {
            Assert.True(new FileInfo(f).Length < 10_000);
            // T-0826f: gemessene Rechenzeit, Grenze 10 s wie bisher × Lastfaktor (Volltest: 2,6–5,4 s)
            InvalidOperationException? e = null;
            var m = Lastmessung.Measure(() => e = Assert.Throws<InvalidOperationException>(() => PrintPrep.Read3mf(f)), parallel: false);
            Assert.Contains("zu oft", e!.Message); Assert.Contains("100", e.Message);
            Lastmessung.Below("3MF-Bauteil-Bombe", m, 10_000);
        }
        finally { File.Delete(f); }
    }

    [Fact(DisplayName = "T-0819 Sicherheit: 3MF, die über Bauteile mehr als 20 Mio. Dreiecke erzeugen würde, bricht mit Meldung ab (nicht still gekürzt)")]
    public void Dreimf_dreiecks_budget()
    {
        // 3000 Dreiecke × 10⁴ Einsätze = 30 Mio. Dreiecke bei nur 11.111 Bauteil-Aufrufen
        var res = Tri(1, 3000) + string.Concat(Enumerable.Range(2, 4).Select(i => Comps(i, i - 1, 10)));
        var f = Mini3mf(res, """<item objectid="5"/>""");
        try
        {
            var e = Assert.Throws<InvalidOperationException>(() => PrintPrep.Read3mf(f));
            Assert.Contains("Dreiecke", e.Message);
        }
        finally { File.Delete(f); }
    }

    [Fact(DisplayName = "T-0819 Sicherheit: 3MF mit Kreisverweis (Bauteil A → B → A) wird als fehlerhaft gemeldet")]
    public void Dreimf_kreisverweis()
    {
        var f = Mini3mf(Comps(2, 3, 1) + Comps(3, 2, 1), """<item objectid="2"/>""");
        try
        {
            var e = Assert.Throws<InvalidOperationException>(() => PrintPrep.Read3mf(f));
            Assert.Contains("Kreisverweis", e.Message);
        }
        finally { File.Delete(f); }
    }

    [Fact(DisplayName = "T-0819 P10/12: Maßprüfung je Druckermodell – A1 mini 180 mm, A1/P1S 256 mm, H2D 350 mm")]
    public void Platte_je_Modell()
    {
        Assert.Equal(180, PrintPrep.PlateFor("A1 mini").W);
        Assert.Equal(256, PrintPrep.PlateFor("P1S").W);
        Assert.Equal(350, PrintPrep.PlateFor("H2D").W);
        var big = new Trendo.Core.Mesh(); Trendo.Core.Mesh3D.AddBox(big, 0, 200, 0, 200, 0, 20); // PrintPrep rechnet in mm: 200 mm
        Assert.False(PrintPrep.Analyze(PrintPrep.Place(big, PrintPrep.PlateFor("A1 mini")), PrintPrep.PlateFor("A1 mini")).Fits);
    }

    [Fact(DisplayName = "T-0819 P7/12: Druckverlauf dauerhaft gespeichert, Abschluss je Drucker, Druckstunden und fällige Wartung")]
    public void Verlauf_und_Wartung()
    {
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0819-verlauf-" + Guid.NewGuid().ToString("N"));
        try
        {
            PrintHistory.Add(dir, new("1", DateTimeOffset.Now, Serial, "Werkstatt", "halter.gcode.3mf", 25 * 3600, 120, 2.4, "gestartet"));
            Assert.True(PrintHistory.Finish(dir, Serial, "fertig"));
            Assert.False(PrintHistory.Finish(dir, Serial, "fertig")); // nichts mehr offen
            var l = PrintHistory.Load(dir);
            Assert.Equal("Fertig", Assert.Single(l).ResultText);
            Assert.Equal(25, PrintHistory.Hours(l, Serial), 3);
            Assert.Contains(PrintMaintenance.Due(dir, Serial, 25), d => d.Task.Id == "platte");
            PrintMaintenance.Done(dir, Serial, "platte", 25);
            Assert.DoesNotContain(PrintMaintenance.Due(dir, Serial, 25), d => d.Task.Id == "platte");
            new PrintPrefs { Pro = true, Model = "P1S", Quality = PrintQuality.Fein, EuroPerKg = 24.5 }.Save(dir);
            Assert.Equal(("P1S", PrintQuality.Fein, 24.5, true), (PrintPrefs.Load(dir).Model, PrintPrefs.Load(dir).Quality, PrintPrefs.Load(dir).EuroPerKg, PrintPrefs.Load(dir).Pro));
        }
        finally { Directory.Delete(dir, true); }
    }
}
