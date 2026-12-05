using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Bibliothek;
using Trendo.Core.Cad;
using Trendo.Core.Print3D;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0819 Rest: Warteschlange, Kalibrierung, Seriennummer/Pfad-Schutz, IP-Wechsel-Prüfung, AMS nach Material der Datei, 3MF-/ZIP-Grenzen an echt
/// entpackten Bytes, Profil-Zwischenspeicher, MQTT-Grenze, Rückmeldung erst nach neuer Statusmeldung, Verbindungsverlust, Verlauf „Ende unbekannt“.</summary>
public class BambuT0819RestTests
{
    const string Serial = "01S00C987654321", Other = "03W00A200000002";

    static string NewDir() { var d = Path.Combine(Path.GetTempPath(), "trendo-t0819-rest-" + Guid.NewGuid().ToString("N"), "3d-druck ä"); Directory.CreateDirectory(d); return d; }
    static void Drop(string dir) { try { Directory.Delete(Path.GetDirectoryName(dir)!, true); } catch (IOException) { } }

    static string Gcode3mf(string dir, string name)
    {
        var f = Path.Combine(dir, name + ".gcode.3mf");
        using var z = ZipFile.Open(f, ZipArchiveMode.Create);
        using var w = new StreamWriter(z.CreateEntry("Metadata/plate_1.gcode").Open()); w.Write("G1 X1\n");
        return f;
    }

    [Fact(DisplayName = "T-0819 Sicherheit 2: Seriennummer nur A–Z/0–9 (8–20), klein wird groß; Pfad-Zeichen werfen; FileIn bleibt im Ordner")]
    public void Seriennummer_und_pfad()
    {
        Assert.True(BambuSerial.IsValid(Serial)); Assert.Equal(Serial, BambuSerial.Normalize(" 01s00c987654321 "));
        foreach (var bad in new[] { "../../x", "..\\..\\boot", "01S00C98765432/", "ABC", "01S00C9876543210123456", "01S00C 98765", "", null })
            Assert.False(BambuSerial.IsValid(bad), bad);
        Assert.Contains("8 bis 20", Assert.Throws<ArgumentException>(() => BambuSerial.Normalize("..\\..\\Windows")).Message);
        var dir = NewDir();
        try
        {
            Assert.Equal(Path.Combine(Path.GetFullPath(dir), $"zertifikat-{Serial}.txt"), BambuSerial.FileIn(dir, "zertifikat-", Serial, ".txt"));
            Assert.Throws<InvalidOperationException>(() => BambuSerial.FileIn(dir, "zertifikat-", "..\\..\\x", ".txt"));
            Assert.Throws<InvalidOperationException>(() => BambuSerial.FileIn(dir, "..\\", Serial, ".txt")); // auch ein Präfix darf nicht hinaus
        }
        finally { Drop(dir); }
        // Netzsuche: USN mit Pfadzeichen ist kein Drucker
        const string notify = "NOTIFY * HTTP/1.1\r\nNT: urn:bambulab-com:device:3dprinter:1\r\nLocation: 192.168.1.40\r\nUSN: {0}\r\nDevModel.bambu.com: C12\r\n\r\n";
        Assert.Null(BambuDiscovery.Parse(string.Format(notify, "..\\..\\Windows\\x")));
        Assert.Equal(Serial, BambuDiscovery.Parse(string.Format(notify, "01s00c987654321"))!.Serial);
    }

    [Fact(DisplayName = "T-0819 Sicherheit 1: neue Drucker-Adresse nur im privaten Heimnetz, im selben /24 wie bisher und wie der PC; Loopback nur von Loopback")]
    public void Ip_wechsel_pruefen()
    {
        string[] own = ["192.168.1.23"];
        Assert.Null(BambuIpChange.Reject("192.168.1.40", "192.168.1.41", own));
        Assert.Null(BambuIpChange.Reject("127.0.0.2", "127.0.0.3", []));
        Assert.NotNull(BambuIpChange.Reject("192.168.1.40", "8.8.8.8", own));          // Internet
        Assert.NotNull(BambuIpChange.Reject("192.168.1.40", "192.168.2.41", ["192.168.2.5"])); // anderes Netz als bisher
        Assert.NotNull(BambuIpChange.Reject("192.168.1.40", "192.168.1.41", ["10.0.0.5"]));    // PC nicht in diesem Netz
        Assert.NotNull(BambuIpChange.Reject("192.168.1.40", "127.0.0.1", own));        // plötzlich Loopback
        Assert.NotNull(BambuIpChange.Reject("192.168.1.40", "100.100.1.41", own));     // Tailscale ist kein Heimnetz für den Drucker
        Assert.NotNull(BambuIpChange.Reject("192.168.1.40", "fe80::1", own));          // nur IPv4
        Assert.NotNull(BambuIpChange.Reject("192.168.1.40", "kaputt", own));
    }

    [Fact(DisplayName = "T-0819 A: Warteschlange je Drucker – einreihen (Kopie), verschieben, entfernen; Start erst nach „Platte frei“, danach wieder belegt; dauerhaft")]
    public void Warteschlange()
    {
        var dir = NewDir();
        try
        {
            var a = PrintQueue.Add(dir, Serial, Gcode3mf(dir, "Halter"));
            var b = PrintQueue.Add(dir, Serial, Gcode3mf(dir, "Deckel"));
            var x = PrintQueue.Add(dir, Other, Gcode3mf(dir, "Fremd"));
            Assert.Throws<ArgumentException>(() => PrintQueue.Add(dir, Serial, Path.Combine(dir, "modell.stl")));
            Assert.Throws<ArgumentException>(() => PrintQueue.Add(dir, "..\\x", Gcode3mf(dir, "Böse")));
            Assert.StartsWith(Path.Combine(PrintQueue.JobDir(dir), a.Id), a.File); Assert.True(File.Exists(a.File));
            Assert.Equal(["Halter", "Deckel"], PrintQueue.For(dir, Serial).Select(j => j.Name));
            Assert.True(PrintQueue.Move(dir, b.Id, -1)); Assert.False(PrintQueue.Move(dir, b.Id, -1)); // fremder Drucker dazwischen zählt nicht
            Assert.Equal(["Deckel", "Halter"], PrintQueue.For(dir, Serial).Select(j => j.Name));
            var idle = new BambuStatus { State = "IDLE" };
            // ohne „Platte frei“ startet nichts – auch wenn der Drucker bereit ist
            Assert.Contains("Druckplatte", PrintQueue.Blocker(dir, Serial, idle, connected: true));
            Assert.Contains("verbinden", PrintQueue.Blocker(dir, Serial, idle, connected: false));
            PrintQueue.ConfirmPlateFree(dir, Serial);
            Assert.Contains("beschäftigt", PrintQueue.Blocker(dir, Serial, new BambuStatus { State = "RUNNING" }, true));
            Assert.Null(PrintQueue.Blocker(dir, Serial, idle, true));
            var next = PrintQueue.Next(dir, Serial)!; Assert.Equal(b.Id, next.Id);
            PrintQueue.MarkStarted(dir, next.Id);
            Assert.False(PrintQueue.IsPlateFree(dir, Serial)); // ab Start belegt
            Assert.Throws<InvalidOperationException>(() => PrintQueue.Remove(dir, next.Id)); // läuft gerade
            Assert.Contains("druckt noch", PrintQueue.Blocker(dir, Serial, new BambuStatus { State = "RUNNING" }, true));
            // fertig: Kopie weg, Platte bleibt belegt, der nächste wartet auf die Bestätigung
            Assert.Equal(b.Id, PrintQueue.Finish(dir, Serial)!.Id); Assert.False(Directory.Exists(Path.GetDirectoryName(b.File)));
            Assert.Contains("Druckplatte", PrintQueue.Blocker(dir, Serial, new BambuStatus { State = "FINISH" }, true));
            // Übertragen schiefgegangen: zurück auf „wartet“, Platte wie bestätigt frei
            PrintQueue.ConfirmPlateFree(dir, Serial); PrintQueue.MarkStarted(dir, a.Id); PrintQueue.Revert(dir, a.Id);
            Assert.True(PrintQueue.IsPlateFree(dir, Serial)); Assert.Equal("wartet", PrintQueue.Next(dir, Serial)!.State);
            Assert.True(PrintQueue.Remove(dir, a.Id)); Assert.False(Directory.Exists(Path.GetDirectoryName(a.File)));
            // dauerhaft und gefiltert: ein manipulierter Eintrag mit fremdem Pfad fällt weg
            Assert.Equal(x.Id, Assert.Single(PrintQueue.Load(dir).Jobs).Id); // dauerhaft: nach dem Neuladen noch da
            var json = JsonNode.Parse(File.ReadAllText(PrintQueue.FileOf(dir)))!;
            json["Jobs"]![0]!["File"] = "C:\\Windows\\win.ini";
            File.WriteAllText(PrintQueue.FileOf(dir), json.ToJsonString());
            Assert.Empty(PrintQueue.Load(dir).Jobs);
        }
        finally { Drop(dir); }
    }

    [Fact(DisplayName = "T-0819 B: Kalibrierung – dokumentierter Befehl mit Bitmaske, Abläufe je Modell, Testmodelle in mm, Maßwürfel-Auswertung, Notizen dauerhaft")]
    public void Kalibrierung()
    {
        var cmd = JsonNode.Parse(BambuCalibration.Command(BambuCalibration.BedLevel, "7"))!["print"]!;
        Assert.Equal(("calibration", 2, "7"), (cmd["command"]!.GetValue<string>(), cmd["option"]!.GetValue<int>(), cmd["sequence_id"]!.GetValue<string>()));
        Assert.Throws<ArgumentException>(() => BambuCalibration.Command(16, "1"));
        Assert.Equal(["bett", "vibration"], BambuCalibration.For("P1S").Select(r => r.Id));
        Assert.Contains(BambuCalibration.For("X1C"), r => r.Id == "lidar" && r.Option == 1);
        Assert.Contains(BambuCalibration.For("A1 mini"), r => r.Id == "motor" && r.Option == 8);
        Assert.DoesNotContain(BambuCalibration.For("A1"), r => r.Id == "lidar");
        var (min, max) = PrintPrep.Bounds(BambuCalibration.Model("masswuerfel"));
        Assert.Equal((0d, 0d, 0d, 20d, 20d, 20d), (min.X, min.Y, min.Z, max.X, max.Y, max.Z));
        Assert.Equal(7 * BambuCalibration.TowerStep, PrintPrep.Bounds(BambuCalibration.Model("temperaturturm", "pla")).Max.Z, 3);
        Assert.Equal(6 * BambuCalibration.TowerStep, PrintPrep.Bounds(BambuCalibration.Model("temperaturturm", "petg")).Max.Z, 3);
        Assert.Throws<ArgumentException>(() => BambuCalibration.Model("gibtsnicht"));
        var ok = BambuCalibration.CubeResult(20.05, 19.95, 20);
        Assert.Equal((0.25, -0.25, 0), (ok.X, ok.Y, ok.Z)); Assert.Contains("Maßhaltig", ok.Text);
        Assert.Contains("erste Schicht", BambuCalibration.CubeResult(20, 20, 20.4).Text);
        Assert.Throws<ArgumentException>(() => BambuCalibration.CubeResult(double.NaN, 20, 20));
        var dir = NewDir();
        try
        {
            BambuCalibration.Add(dir, Serial, "Werkstatt", "spalttest", "frei ab 0,2 mm", "PLA grau");
            Assert.Throws<ArgumentException>(() => BambuCalibration.Add(dir, Serial, "Werkstatt", "x", new string('a', 2001), ""));
            var n = Assert.Single(BambuCalibration.Load(dir)); Assert.Equal(("spalttest", "frei ab 0,2 mm", "PLA grau"), (n.Kind, n.Result, n.Remark));
        }
        finally { Drop(dir); }
    }

    [Fact(DisplayName = "T-0819 B: Temperaturturm – M104 je Stufe ab Schicht 2, erste Schicht bleibt beim Slicer")]
    public void Turm_temperaturen_einfuegen()
    {
        var sb = new StringBuilder();
        for (var z = 0.2; z <= 24.01; z += 0.2) sb.Append(System.Globalization.CultureInfo.InvariantCulture, $"; Z_HEIGHT: {z:0.##}\nG1 X1\n");
        var (text, set) = BambuCalibration.InsertTemps(sb.ToString(), [230, 225, 220], 8);
        Assert.Equal(3, set);
        var lines = text.Split('\n');
        Assert.DoesNotContain("M104", lines[1]); // erste Schicht unverändert
        Assert.Equal("M104 S230 ; Trendo Temperaturturm Stufe 1", lines[Array.IndexOf(lines, "; Z_HEIGHT: 0.4") + 1]);
        Assert.Equal("M104 S225 ; Trendo Temperaturturm Stufe 2", lines[Array.IndexOf(lines, "; Z_HEIGHT: 8.2") + 1]);
        Assert.Equal("M104 S220 ; Trendo Temperaturturm Stufe 3", lines[Array.IndexOf(lines, "; Z_HEIGHT: 16.2") + 1]);
        Assert.Equal(0, BambuCalibration.InsertTemps("G1 X1\nG1 X2\n", [230], 8).Set);
    }

    [Fact(DisplayName = "T-0819 C: AMS-Zuordnung nach dem Material der Druckdatei – Sorte+Farbe, dann Sorte; fehlt eine Spule, kein Druck; ein Filament mit Warnung")]
    public void Ams_nach_material()
    {
        BambuTray T(int slot, string type, string color, bool active = false) => new(1, slot, type, color, 80, active);
        var trays = new[] { T(1, "PLA", "FFFFFFFF", active: true), T(2, "PETG", "000000FF"), T(3, "PLA", "FF0000FF"), T(4, "", "") };
        // Datei: Filament 1 rotes PLA, Filament 2 PETG → Fach 3 und 2 (Index 2 und 1)
        var p = AmsPlan.For(trays, [new(1, "PLA", "#FF0000"), new(2, "PETG", "#00FF00")]);
        Assert.True(p.Ok); Assert.Equal([2, 1], p.Mapping!); Assert.Empty(p.Warnings);
        // nur Sorte passt (Farbe nicht): aktives PLA-Fach
        Assert.Equal([0], AmsPlan.For(trays, [new(1, "PLA", "#00AE42")]).Mapping!);
        // Filament 2 ungenutzt → −1 an Stelle 1
        Assert.Equal([1, -1, 2], AmsPlan.For(trays, [new(1, "PETG", ""), new(3, "PLA", "#FF0000")]).Mapping!);
        // ABS fehlt bei zwei Filamenten → kein Plan
        var bad = AmsPlan.For(trays, [new(1, "PLA", ""), new(2, "ABS", "")]);
        Assert.False(bad.Ok); Assert.Null(bad.Mapping); Assert.Contains("ABS", Assert.Single(bad.Warnings));
        // ein einziges Filament, Sorte fehlt → aktives Fach mit Warnung
        var one = AmsPlan.For(trays, [new(1, "TPU", "")]);
        Assert.True(one.Ok); Assert.Equal([0], one.Mapping!); Assert.Contains("TPU", Assert.Single(one.Warnings));
        // AMS leer: Spule außen (kein Mapping); mehrere Filamente gehen dann nicht
        Assert.Null(AmsPlan.For([], [new(1, "PLA", "")]).Mapping); Assert.False(AmsPlan.For([], [new(1, "PLA", ""), new(2, "PLA", "")]).Ok);
    }

    [Fact(DisplayName = "T-0819 C: Filamente (Sorte, Farbe) aus slice_info.config der Druckdatei")]
    public void SliceInfo_filamente()
    {
        var dir = NewDir();
        try
        {
            var f = Path.Combine(dir, "zwei.gcode.3mf");
            using (var z = ZipFile.Open(f, ZipArchiveMode.Create))
            {
                using (var w = new StreamWriter(z.CreateEntry("Metadata/plate_1.gcode").Open())) w.Write("G1 X1\n");
                using (var w = new StreamWriter(z.CreateEntry("Metadata/slice_info.config").Open()))
                    w.Write("""<config><plate><filament id="2" type="PETG" color="#000000" used_m="1" used_g="3"/><filament id="1" type="PLA" color="#00AE42" used_m="2" used_g="6"/><filament id="99" type="X"/></plate></config>""");
            }
            var i = SliceInfo.Read(f);
            Assert.Equal([new SliceFilament(1, "PLA", "#00AE42"), new SliceFilament(2, "PETG", "#000000")], i.Filaments);
        }
        finally { Drop(dir); }
    }

    [Fact(DisplayName = "T-0819 C: 3MF-Grenze zählt die tatsächlich entpackten Bytes (nicht die Angabe im Zip) – deutsche Meldung")]
    public void Dreimf_grenze_entpackt()
    {
        var dir = NewDir();
        try
        {
            var f = Path.Combine(dir, "gross.3mf");
            var sb = new StringBuilder("""<?xml version="1.0"?><model unit="millimeter" xmlns="http://schemas.microsoft.com/3dmanufacturing/core/2015/02"><resources><object id="1"><mesh><vertices>""");
            for (var i = 0; i < 3000; i++) sb.Append(System.Globalization.CultureInfo.InvariantCulture, $"<vertex x=\"{i}\" y=\"0\" z=\"0\"/>");
            sb.Append("""<vertex x="0" y="1" z="0"/><vertex x="0" y="0" z="1"/></vertices><triangles><triangle v1="0" v2="3000" v3="3001"/></triangles></mesh></object></resources><build><item objectid="1"/></build></model>""");
            using (var z = ZipFile.Open(f, ZipArchiveMode.Create))
            using (var w = new StreamWriter(z.CreateEntry("3D/3dmodel.model", CompressionLevel.Optimal).Open())) w.Write(sb.ToString());
            Assert.True(new FileInfo(f).Length < 30_000); // gepackt klein, entpackt rund 100 KB
            Assert.Equal(1, PrintPrep.Read3mf(f).Triangles);
            var e = Assert.Throws<InvalidOperationException>(() => PrintPrep.Read3mf(f, 50_000));
            Assert.Contains("entpackt größer", e.Message);
            Assert.Contains("Dreiecke", Assert.Throws<InvalidOperationException>(() => PrintPrep.Read3mf(f, 1_000_000, maxTriangles: 0)).Message);
        }
        finally { Drop(dir); }
    }

    [Fact(DisplayName = "T-0819 M7: ZIP sicher entpacken – kein „..\\“ hinaus, Grenze je Datei und gesamt an echt entpackten Bytes, flach ohne Unterordner")]
    public void SafeZip_grenzen()
    {
        var dir = NewDir();
        try
        {
            var zip = Path.Combine(dir, "paket.zip");
            using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                using (var w = new StreamWriter(z.CreateEntry("teile/a.stl").Open())) w.Write(new string('a', 4000));
                using (var w = new StreamWriter(z.CreateEntry("../../boese.txt").Open())) w.Write("x");
                using (var w = new StreamWriter(z.CreateEntry("b.stl").Open())) w.Write(new string('b', 4000));
            }
            var outDir = Path.Combine(dir, "aus");
            SafeZip.ExtractAll(zip, outDir);
            Assert.True(File.Exists(Path.Combine(outDir, "teile", "a.stl"))); Assert.True(File.Exists(Path.Combine(outDir, "b.stl")));
            Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(dir)!, "boese.txt"))); Assert.False(File.Exists(Path.Combine(dir, "boese.txt")));
            var flat = Path.Combine(dir, "flach"); SafeZip.ExtractAll(zip, flat, flat: true);
            Assert.True(File.Exists(Path.Combine(flat, "a.stl"))); Assert.True(File.Exists(Path.Combine(flat, "boese.txt"))); // flach: nur der Name, bleibt im Ordner
            Assert.Contains("Eine Datei", Assert.Throws<InvalidDataException>(() => SafeZip.ExtractAll(zip, Path.Combine(dir, "x1"), maxFile: 3000)).Message);
            Assert.Contains("Das Paket", Assert.Throws<InvalidDataException>(() => SafeZip.ExtractAll(zip, Path.Combine(dir, "x2"), maxTotal: 6000)).Message);
            Assert.Empty(Directory.EnumerateFiles(Path.Combine(dir, "x2"), "*.entpacken", SearchOption.AllDirectories)); // keine halben Dateien
        }
        finally { Drop(dir); }
    }

    [Fact(DisplayName = "T-0819 C: Profil-Zwischenspeicher erneuert sich, wenn sich die Dateien ändern (ohne Neustart)")]
    public void FolderCache_erneuert()
    {
        var dir = NewDir(); var old = FolderCache.RecheckAfter;
        try
        {
            FolderCache.RecheckAfter = TimeSpan.Zero;
            var cache = new ConcurrentDictionary<string, FolderCache.Entry<int>>();
            var builds = 0;
            int Count() => FolderCache.Get(cache, dir, "*.json", d => { builds++; return Directory.GetFiles(d, "*.json").Length; });
            File.WriteAllText(Path.Combine(dir, "a.json"), "{}");
            Assert.Equal(1, Count()); Assert.Equal(1, Count()); Assert.Equal(1, builds); // unverändert: nicht neu lesen
            File.WriteAllText(Path.Combine(dir, "b.json"), "{}");
            Assert.Equal(2, Count()); Assert.Equal(2, builds);
            File.WriteAllText(Path.Combine(dir, "b.json"), "{\"neu\":1}"); // gleiche Anzahl, andere Größe
            Count(); Assert.Equal(3, builds);
            FolderCache.RecheckAfter = TimeSpan.FromHours(1);
            File.WriteAllText(Path.Combine(dir, "c.json"), "{}");
            Assert.Equal(2, Count()); // innerhalb der Prüfpause gilt der gemerkte Stand
        }
        finally { FolderCache.RecheckAfter = old; Drop(dir); }
    }

    static byte[] Remaining(int len) { var l = new List<byte>(); do { var b = (byte)(len % 128); len /= 128; if (len > 0) b |= 128; l.Add(b); } while (len > 0); return [.. l]; }

    [Fact(DisplayName = "T-0819 L3: MQTT-Längenfeld über 1 MB wird abgelehnt, ohne den Speicher anzufordern")]
    public async Task Mqtt_hoechstens_1mb()
    {
        var ct = CancellationToken.None;
        var ok = new MemoryStream([0x30, .. Remaining(3), 1, 2, 3]);
        Assert.Equal(3, (await Mqtt.ReadAsync(ok, ct))!.Value.Body.Length);
        var big = new MemoryStream([0x30, .. Remaining(Mqtt.MaxPacket + 1)]);
        Assert.Contains("zu großes Paket", (await Assert.ThrowsAsync<IOException>(() => Mqtt.ReadAsync(big, ct))).Message);
        var edge = new MemoryStream([0x30, .. Remaining(Mqtt.MaxPacket)]); // genau 1 MB ist erlaubt (Rest fehlt → Ende)
        Assert.Null(await Mqtt.ReadAsync(edge, ct));
    }

    [Fact(DisplayName = "T-0819 M2: Rückmeldung zählt erst nach einer neuen Statusmeldung – der alte Zustand allein ist kein „übernommen“")]
    public async Task Warten_auf_neue_meldung()
    {
        var c = new BambuClient(new BambuPrinter("x", "127.0.0.1", Serial), "abc12345");
        c.Feed("""{"print":{"gcode_state":"RUNNING"}}""");
        var ms = TimeSpan.FromMilliseconds(100);
        Assert.False(await c.WaitForAsync((s, _) => s.State == "RUNNING", ms, CancellationToken.None)); // schon vorher so → kein Treffer
        var before = c.FeedCount;
        c.Feed("""{"print":{"gcode_state":"RUNNING","mc_percent":5}}""");
        Assert.True(await c.WaitForAsync((s, _) => s.State == "RUNNING", ms, CancellationToken.None, sinceFeed: before));
        Assert.Equal(before + 1, c.FeedCount);
    }

    [Fact(DisplayName = "T-0819 L4: Unerwarteter Fehler in der Leseschleife (hier: Fehler in einem Empfänger der Statusmeldung) meldet „Lost“, statt still „verbunden“ zu bleiben")]
    public async Task Verbindungsverlust_wird_gemeldet()
    {
        var ct = CancellationToken.None;
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port;
        try
        {
            var srv = Task.Run(async () =>
            {
                using var t = await l.AcceptTcpClientAsync(ct); var s = t.GetStream();
                await Mqtt.ReadAsync(s, ct); await s.WriteAsync(new byte[] { 0x20, 2, 0, 0 }, ct);
                var sub = (await Mqtt.ReadAsync(s, ct))!.Value; await s.WriteAsync(new byte[] { 0x90, 3, sub.Body[0], sub.Body[1], 0 }, ct);
                await Mqtt.ReadAsync(s, ct);
                await s.WriteAsync(Mqtt.Publish($"device/{Serial}/report", "{\"print\":{\"gcode_state\":\"RUNNING\"}}"), ct);
                await Task.Delay(2000, ct);
            }, ct);
            var lost = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            await using var c = new BambuClient(new BambuPrinter("x", "127.0.0.1", Serial), "abc12345");
            c.Lost += why => lost.TrySetResult(why);
            c.Changed += _ => throw new NullReferenceException("Empfänger kaputt"); // kein IO-Fehler – früher endete die Schleife dann still
            var tcp = new TcpClient(); await tcp.ConnectAsync(IPAddress.Loopback, port, ct);
            await c.ConnectAsync(tcp.GetStream(), ct);
            var why = await lost.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
            Assert.Contains("Verbindung unterbrochen", why); Assert.False(c.Connected);
            await srv;
        }
        finally { l.Stop(); }
    }

    [Fact(DisplayName = "T-0819 L8: Offene Verlaufseinträge werden „Ende unbekannt“ und zählen nicht als Druckstunden")]
    public void Verlauf_unbekannt()
    {
        var dir = NewDir();
        try
        {
            var start = DateTimeOffset.Now.AddHours(-5);
            PrintHistory.Add(dir, new("1", start, Serial, "W", "a.gcode.3mf", 3600, 10, 0.2, "gestartet"));
            PrintHistory.Add(dir, new("2", start, Other, "Z", "z.gcode.3mf", 3600, 10, 0.2, "gestartet"));
            PrintHistory.Add(dir, new("3", start.AddHours(1), Serial, "W", "b.gcode.3mf", 7200, 10, 0.2, "gestartet")); // neuer Druck: Nr. 1 ist vorbei
            var l = PrintHistory.Load(dir);
            Assert.Equal(("unbekannt", "gestartet", "gestartet"), (l[0].Result, l[1].Result, l[2].Result)); Assert.Equal("Ende unbekannt", l[0].ResultText);
            Assert.Equal(0, PrintHistory.Reconcile(dir, Serial, "RUNNING", DateTimeOffset.Now)); // druckt noch: nichts anfassen
            Assert.Equal(1, PrintHistory.Reconcile(dir, Serial, "IDLE", DateTimeOffset.Now));    // 4 h her, geplant 2 h + 30 min
            Assert.Equal(0, PrintHistory.Reconcile(dir, Other, "IDLE", start.AddHours(1)));      // noch in der geplanten Zeit
            Assert.True(PrintHistory.Finish(dir, Other, "fertig"));
            Assert.Equal(0, PrintHistory.Hours(PrintHistory.Load(dir), Serial)); // unbekannt zählt nicht
            Assert.Equal(1, PrintHistory.Hours(PrintHistory.Load(dir), Other));
        }
        finally { Drop(dir); }
    }
}

/// <summary>T-0819 B (echt): Temperaturturm mit dem installierten Bambu Studio vorbereiten und die Temperaturen je Stufe einsetzen. Fehlt das Programm,
/// schlägt der Test mit klarer Meldung fehl (kein stilles Überspringen).</summary>
public class BambuKalibrierungEchtTests
{
    [Fact(DisplayName = "T-0819 B (echt): Temperaturturm in Bambu Studio vorbereiten – M104 je Stufe in plate_1.gcode, MD5 passt, Datei bleibt lesbar")]
    public async Task Temperaturturm_echt()
    {
        var exe = BambuSliceEchtTests.StudioExe();
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0819-turm-" + Guid.NewGuid().ToString("N"), "Kalibrier Ördner");
        Directory.CreateDirectory(dir);
        try
        {
            var stl = Path.Combine(dir, "temperaturturm.stl");
            PrintPrep.WriteStlMm(BambuCalibration.Model("temperaturturm", "pla"), stl);
            var out3mf = Path.Combine(dir, "temperaturturm.gcode.3mf");
            var r = await BambuSlice.RunAsync(exe, new(stl, out3mf, "P1S", PrintQuality.Standard, "pla", Supports: false, AutoOrient: false), Path.Combine(dir, "arbeit"), CancellationToken.None);
            Assert.True(r.Ok, r.Message);
            var temps = BambuCalibration.TowerTemps("pla");
            Assert.Equal(temps.Count, BambuCalibration.ApplyTowerTemperatures(out3mf, temps));
            using var z = ZipFile.OpenRead(out3mf);
            string gcode; byte[] raw;
            using (var ms = new MemoryStream()) { using (var s = z.GetEntry("Metadata/plate_1.gcode")!.Open()) s.CopyTo(ms); raw = ms.ToArray(); gcode = Encoding.UTF8.GetString(raw); }
            foreach (var (t, i) in temps.Select((t, i) => (t, i))) Assert.Contains($"M104 S{t} ; Trendo Temperaturturm Stufe {i + 1}", gcode);
            using (var r5 = new StreamReader(z.GetEntry("Metadata/plate_1.gcode.md5")!.Open())) Assert.Equal(Convert.ToHexString(MD5.HashData(raw)), r5.ReadToEnd().Trim());
            Assert.True(SliceInfo.Read(out3mf).HasGcode);
            Assert.Contains(SliceInfo.Read(out3mf).Filaments, f => f.Type == "PLA");
        }
        finally { try { Directory.Delete(Path.GetDirectoryName(dir)!, true); } catch (IOException) { } }
    }
}
