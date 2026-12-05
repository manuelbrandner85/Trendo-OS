using System.Net;
using System.Net.Sockets;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Print3D;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0819 Rest: Warteschlange (Start erst nach „Platte ist frei“), Kalibrierung (Rückfrage, dokumentierter Befehl, Notiz), neue Drucker-Adresse
/// (nie still, automatisch nur mit passendem Zertifikat), Kamera ohne FFmpeg-Ausweichen, Fokus bleibt, entprellt speichern, Weiterversuchen, Aufräumen beim Schließen.
/// Testdrucker nur auf 127.0.0.1.</summary>
public class Druck3dT0819Rest_Ui
{
    static void Pump() => Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    const string Serial = "01S00C987654321";

    static async Task Until(Func<bool> ok, CancellationToken ct, int ms = 5000)
    {
        for (var i = 0; i < ms / 20 && !ok(); i++) { Pump(); await Task.Delay(20, ct); }
        Pump();
    }

    static Func<Task<Stream>> Open(int port, CancellationToken ct) => async () => { var t = new TcpClient(); await t.ConnectAsync(IPAddress.Loopback, port, ct); return t.GetStream(); };

    /// <summary>Nachgebauter Drucker: meldet „bereit“, sammelt alle Befehle; <paramref name="onCmd"/> darf antworten.</summary>
    static async Task Serve(TcpListener l, List<string> sent, CancellationToken ct, Func<NetworkStream, string, Task>? onCmd = null, string state = "IDLE")
    {
        using var c = await l.AcceptTcpClientAsync(ct); var s = c.GetStream();
        await Mqtt.ReadAsync(s, ct); await s.WriteAsync(new byte[] { 0x20, 2, 0, 0 }, ct);
        var sub = (await Mqtt.ReadAsync(s, ct))!.Value; await s.WriteAsync(new byte[] { 0x90, 3, sub.Body[0], sub.Body[1], 0 }, ct);
        await Mqtt.ReadAsync(s, ct);
        await s.WriteAsync(Mqtt.Publish($"device/{Serial}/report", "{\"print\":{\"gcode_state\":\"" + state + "\",\"mc_percent\":0}}"), ct);
        try
        {
            while (await Mqtt.ReadAsync(s, ct) is { } p)
            {
                if (p.Type != 3) continue;
                var pl = Mqtt.ParsePublish(p.Body).Payload;
                if (pl.Contains("pushall")) continue;
                lock (sent) sent.Add(pl);
                if (onCmd is not null) await onCmd(s, pl);
            }
        }
        catch (Exception e) when (e is IOException or OperationCanceledException or ObjectDisposedException) { }
    }

    static string Gcode(string root, string name)
    {
        Directory.CreateDirectory(root);
        var f = Path.Combine(root, name + ".gcode.3mf");
        using var z = System.IO.Compression.ZipFile.Open(f, System.IO.Compression.ZipArchiveMode.Create);
        using var w = new StreamWriter(z.CreateEntry("Metadata/plate_1.gcode").Open()); w.Write("G1 X1\n");
        return f;
    }

    /// <summary>Bild eines Bereichs (nur auf Wunsch: TRENDO_T0819_SHOT = Ordner) – für die Sichtprüfung von Warteschlange, Kalibrierung, Adress-Rückfrage.</summary>
    static void Shot(MainWindow w, string file, string control)
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0819_SHOT") is not { Length: > 0 } dir) return;
        w.Width = 1500; w.Height = 1000; Pump();
        w.Find<Control>(control).BringIntoView(); Pump(); w.UpdateLayout(); Pump();
        Directory.CreateDirectory(dir); w.CaptureRenderedFrame()?.Save(Path.Combine(dir, file));
    }

    static int Starts(List<string> sent) { lock (sent) return sent.Count(x => x.Contains("\"project_file\"")); }

    [AvaloniaFact(DisplayName = "T-0819 A: Warteschlange – einreihen, verschieben, entfernen; nächster Druck nur nach „Platte ist frei“, nach „fertig“ nie automatisch; Tastaturfokus bleibt")]
    public async Task Warteschlange_platte_frei()
    {
        var (w, _, root) = Ui.Open(); var ct = TestContext.Current.CancellationToken;
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port;
        var sent = new List<string>();
        try
        {
            w.PrintPro = true; w.PrintUploadOverride = _ => Task.CompletedTask;
            w.SavePrinter("Werkstatt", "127.0.0.1", Serial, "abc12345");
            var srv = Serve(l, sent, ct);
            Assert.True(await w.ConnectPrinter(Open(port, ct)));
            await Until(() => w.PrinterClient?.Status.State == "IDLE", ct);
            w.Open3dPrint(Gcode(root, "Halter")); Pump();
            Shot(w, "1-warteschlange-leer.png", "print-queue");
            w.Find<Button>("print-queue-add").Press(); Pump();
            w.Open3dPrint(Gcode(root, "Deckel")); Pump();
            w.Find<Button>("print-queue-add").Press(); Pump();
            var jobs = w.PrintQueueJobs; Assert.Equal(["Halter", "Deckel"], jobs.Select(j => j.Name));
            // verschieben per Tastatur-Knopf: Fokus bleibt auf dem Knopf nach dem Neuaufbau
            var up = w.Find<Button>("print-queue-up-" + jobs[1].Id); up.Focus(NavigationMethod.Tab); up.Press(); Pump();
            Assert.Equal(["Deckel", "Halter"], w.PrintQueueJobs.Select(j => j.Name));
            Assert.Equal("print-queue-down-" + jobs[1].Id, (w.FocusManager?.GetFocusedElement() as Control)?.Name); // ganz oben ist „hoch“ gesperrt → Fokus auf „runter“ desselben Auftrags
            // ohne Bestätigung startet nichts – auch nicht bei bereitem Drucker
            Assert.Equal(0, Starts(sent));
            Assert.Contains("nicht geprüft", w.Find<TextBlock>("print-queue-plate").Text);
            Shot(w, "2-warteschlange-zwei-auftraege.png", "print-queue");
            w.Find<Button>("print-queue-next").Press();
            await Until(() => Starts(sent) == 1, ct);
            Assert.Equal(1, Starts(sent)); lock (sent) Assert.Contains("Deckel", sent.Last(x => x.Contains("project_file")));
            Assert.Equal("laeuft", w.PrintQueueJobs[0].State);
            Assert.False(w.Find<Button>("print-queue-del-" + w.PrintQueueJobs[0].Id).IsEnabled); // läuft: nicht entfernbar
            // Drucker meldet fertig: Auftrag raus, nächster startet NICHT von selbst
            w.PrinterClient!.Feed("""{"print":{"gcode_state":"RUNNING","mc_percent":50}}"""); Pump();
            w.PrinterClient!.Feed("""{"print":{"gcode_state":"FINISH","mc_percent":100}}"""); Pump();
            await Until(() => w.PrintQueueJobs.Count == 1, ct);
            Assert.Equal("Halter", Assert.Single(w.PrintQueueJobs).Name);
            await Task.Delay(300, ct); Pump();
            Assert.Equal(1, Starts(sent));
            Assert.Contains("belegt", w.Find<TextBlock>("print-queue-plate").Text);
            // entfernen
            w.Find<Button>("print-queue-del-" + w.PrintQueueJobs[0].Id).Press(); Pump();
            Assert.Empty(w.PrintQueueJobs);
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "3ddruck.platte.frei");
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "3ddruck.warteschlange.start");
            _ = srv;
        }
        finally { w.PrintUploadOverride = null; await w.DisconnectPrinter(); l.Stop(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 B: Kalibrierung – erst Rückfrage, dann dokumentierter Befehl „calibration“ mit Bitmaske; Testdruck auf die Platte; Maßwürfel-Ergebnis als Notiz")]
    public async Task Kalibrierung_ablauf_und_notiz()
    {
        var (w, _, _) = Ui.Open(); var ct = TestContext.Current.CancellationToken;
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port;
        var sent = new List<string>();
        try
        {
            w.PrintPro = true; w.PrinterAckTimeout = TimeSpan.FromSeconds(3);
            w.SavePrinter("Werkstatt", "127.0.0.1", Serial, "abc12345", model: "P1S");
            // der Drucker beginnt die Kalibrierung: neuer Schritt in stg_cur
            var srv = Serve(l, sent, ct, async (s, pl) => { if (pl.Contains("\"calibration\"")) await s.WriteAsync(Mqtt.Publish($"device/{Serial}/report", """{"print":{"gcode_state":"RUNNING","stg_cur":1}}"""), ct); });
            Assert.True(await w.ConnectPrinter(Open(port, ct)));
            await Until(() => w.PrinterClient?.Status.State == "IDLE", ct);
            w.Show("3d-druck"); Pump();
            Assert.Null(w.TryFind<Control>("print-cal-lidar")); // P1S hat keinen Lidar
            w.Find<Button>("print-cal-start-bett").Press(); Pump();
            lock (sent) Assert.Empty(sent); // nur Rückfrage
            Assert.Contains("Hände weg", string.Join("|", w.GetLogicalTexts()));
            Shot(w, "3-kalibrierung-rueckfrage.png", "print-calibration");
            w.Find<Button>("print-cal-no").Press(); Pump();
            Assert.Null(w.TryFind<Control>("print-cal-yes"));
            w.Find<Button>("print-cal-start-bett").Press(); Pump();
            w.Find<Button>("print-cal-yes").Press();
            await Until(() => w.CalibrationNotes.Count == 1, ct);
            lock (sent) Assert.Contains(sent, x => x.Contains("\"command\":\"calibration\"") && x.Contains("\"option\":2"));
            var note = Assert.Single(w.CalibrationNotes); Assert.Equal(("bett", Serial), (note.Kind, note.PrinterSerial)); Assert.Contains("begonnen", note.Result);
            // Testdruck: Maßwürfel kommt als eigenes Modell auf die Platte
            w.PrinterClient!.Feed("""{"print":{"gcode_state":"IDLE"}}"""); Pump();
            w.Find<Button>("print-cal-test-masswuerfel").Press(); Pump();
            Assert.EndsWith(".stl", w.PrintFile); Assert.Contains(Path.Combine("3d-druck", "kalibrierung"), w.PrintFile);
            Assert.Equal(20, w.PrintMesh!.V.Max(v => v.Z) - w.PrintMesh!.V.Min(v => v.Z), 3);
            w.Find<TextBox>("print-cal-cube-x").Text = "20,1"; w.Find<TextBox>("print-cal-cube-y").Text = "20.0"; w.Find<TextBox>("print-cal-cube-z").Text = "19,9";
            w.Find<TextBox>("print-cal-remark").Text = "PLA grau";
            w.Find<Button>("print-cal-save").Press(); Pump();
            var cube = w.CalibrationNotes.Last(); Assert.Equal("masswuerfel", cube.Kind); Assert.Contains("+0,5 %", cube.Result); Assert.Equal("PLA grau", cube.Remark);
            Assert.Contains("PLA grau", string.Join("|", w.GetLogicalTexts())); // in „Letzte Ergebnisse“
            Shot(w, "4-kalibrierung-ergebnis.png", "print-cal-notes");
            _ = srv;
        }
        finally { await w.DisconnectPrinter(); l.Stop(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 Sicherheit 1: neue Adresse automatisch nur mit gemerktem Fingerabdruck und gleichem Zertifikat – sonst nur Angebot; abgelehnte Adressen bleiben draußen")]
    public async Task Ip_wechsel_nur_mit_zertifikat()
    {
        var (w, _, _) = Ui.Open();
        var dir = Path.Combine(w.Core.DataRoot, "3d-druck");
        try
        {
            w.SavePrinter("Werkstatt", "127.0.0.2", Serial, "abc12345");
            var probes = new List<string>();
            w.DiscoverOverride = () => Task.FromResult(new List<BambuFound> { new("127.0.0.3", Serial, "C12", "Werkstatt", "lan", false) });
            // ohne gemerkten Fingerabdruck: keine Probe, nur Angebot
            w.PrinterCertProbe = (ip, th) => { probes.Add(ip); return Task.FromResult(true); };
            Assert.Null(await w.RefreshPrinterIp(w.Printer!));
            Assert.Empty(probes); Assert.Equal("127.0.0.2", w.Printer!.Ip); Assert.Single(w.PrinterIpOffers);
            // Fingerabdruck da, aber dort meldet sich ein anderes Zertifikat: nur Angebot
            File.WriteAllText(Path.Combine(dir, $"zertifikat-{Serial}.txt"), "AABBCC");
            w.PrinterCertProbe = (ip, th) => { probes.Add(ip + "/" + th); return Task.FromResult(false); };
            Assert.Null(await w.RefreshPrinterIp(w.Printer!));
            Assert.Equal(["127.0.0.3/AABBCC"], probes); Assert.Equal("127.0.0.2", w.Printer!.Ip);
            // gleiches Zertifikat: automatisch, gemerkt als „automatisch“ mit alter Adresse
            w.PrinterCertProbe = (_, _) => Task.FromResult(true);
            Assert.Equal("127.0.0.3", await w.RefreshPrinterIp(w.Printer!));
            Assert.Equal(("127.0.0.3", true, "127.0.0.2"), (w.Printer!.Ip, w.Printer.IpAuto, w.Printer.PreviousIp));
            Assert.Empty(w.PrinterIpOffers);
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "3ddruck.ip.auto");
            // automatisch gewechselt: kein FFmpeg-Ausweichen (FFmpeg prüft das Zertifikat nicht)
            Assert.False(w.CameraFfmpegAllowed(w.Printer!, new IOException("x")));
            // meldet sich unter der neuen Adresse doch ein anderes Zertifikat: alte Adresse zurück, KEIN Zertifikat-Reset anbieten
            Assert.False(await w.ConnectPrinter(() => Task.FromException<Stream>(new BambuNet.CertificateChangedException("FREMD"))));
            Assert.Equal(("127.0.0.2", false), (w.Printer!.Ip, w.Printer.IpAuto));
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "3ddruck.ip.zurueck");
            w.PrintPro = true; w.Show("3d-druck"); Pump();
            Assert.Null(w.TryFind<Control>("print-cert-ask"));
            Assert.Equal("AABBCC", File.ReadAllText(Path.Combine(dir, $"zertifikat-{Serial}.txt"))); // gemerkter Fingerabdruck bleibt
            w.PrinterCertProbe = (_, _) => Task.FromResult(true);
            Assert.Equal("127.0.0.3", await w.RefreshPrinterIp(w.Printer!));
            // Speichern durch die Person macht die Adresse wieder „bestätigt“
            w.SavePrinter("Werkstatt", "127.0.0.3", Serial, null);
            Assert.True(w.CameraFfmpegAllowed(w.Printer!, new IOException("x")));
            Assert.False(w.CameraFfmpegAllowed(w.Printer!, new System.Security.Authentication.AuthenticationException("x")));
            File.Delete(Path.Combine(dir, $"zertifikat-{Serial}.txt"));
            Assert.False(w.CameraFfmpegAllowed(w.Printer!, new IOException("x"))); // ohne Fingerabdruck nie
            // Adresse aus dem Internet: abgelehnt, protokolliert, kein Angebot
            w.DiscoverOverride = () => Task.FromResult(new List<BambuFound> { new("8.8.8.8", Serial, "C12", "Werkstatt", "lan", false) });
            await w.FindPrinters(); Pump();
            Assert.Empty(w.PrinterIpOffers); Assert.Equal("127.0.0.3", w.Printer!.Ip);
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "3ddruck.ip.abgelehnt");
            // „Nein“ beim Angebot
            w.DiscoverOverride = () => Task.FromResult(new List<BambuFound> { new("127.0.0.9", Serial, "C12", "Werkstatt", "lan", false) });
            await w.FindPrinters(); w.Show("3d-druck"); Pump();
            Shot(w, "5-neue-adresse-rueckfrage.png", "print-ip-offer");
            w.Find<Button>("print-ip-reject").Press(); Pump();
            Assert.Empty(w.PrinterIpOffers); Assert.Equal("127.0.0.3", w.Printer!.Ip);
        }
        finally { w.DiscoverOverride = null; w.PrinterCertProbe = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 Sicherheit 3: Adresse aus der Suche erst nach TLS-Probe mit gemerktem Fingerabdruck; FFmpeg nur an geprüfter Adresse; kein Zertifikat-Reset für Such-Adressen")]
    public async Task Ip_rueckfrage_nur_mit_zertifikat()
    {
        var (w, _, _) = Ui.Open();
        var dir = Path.Combine(w.Core.DataRoot, "3d-druck"); var cert = Path.Combine(dir, $"zertifikat-{Serial}.txt");
        var io = new IOException("Kamera antwortet nicht");
        try
        {
            w.SavePrinter("Werkstatt", "127.0.0.2", Serial, "abc12345");
            File.WriteAllText(cert, "AABBCC");
            // 1) von Hand gespeichert, aber nie mit dem gemerkten Zertifikat verbunden: kein FFmpeg (sendet den Zugangscode ohne Zertifikatsprüfung)
            Assert.Null(w.Printer!.CertVerifiedAtIp);
            Assert.False(w.CameraFfmpegAllowed(w.Printer!, io));
            w.DiscoverOverride = () => Task.FromResult(new List<BambuFound> { new("127.0.0.3", Serial, "C12", "Werkstatt", "lan", false) });
            var probes = new List<string>();
            // 2) Rückfrage „Ja“, aber dort meldet sich ein anderes Zertifikat: nicht übernommen, protokolliert
            await w.FindPrinters(); Assert.Single(w.PrinterIpOffers);
            w.PrinterCertProbe = (ip, th) => { probes.Add(ip + "/" + th); return Task.FromResult(false); };
            Assert.False(await w.AcceptPrinterIp(Serial));
            Assert.Equal(["127.0.0.3/AABBCC"], probes);
            Assert.Equal(("127.0.0.2", false), (w.Printer!.Ip, w.Printer.IpFromDiscovery)); Assert.Empty(w.PrinterIpOffers);
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "3ddruck.ip.fremd");
            // 3) Drucker antwortet gerade nicht: nicht übernommen, Angebot bleibt
            await w.FindPrinters();
            w.PrinterCertProbe = (_, _) => Task.FromException<bool>(new IOException("weg"));
            Assert.False(await w.AcceptPrinterIp(Serial));
            Assert.Equal("127.0.0.2", w.Printer!.Ip); Assert.Single(w.PrinterIpOffers);
            // 4) ohne gemerkten Fingerabdruck: gar keine Probe, nie übernehmen
            File.Delete(cert); probes.Clear();
            w.PrinterCertProbe = (ip, th) => { probes.Add(ip); return Task.FromResult(true); };
            Assert.False(await w.AcceptPrinterIp(Serial));
            Assert.Empty(probes); Assert.Equal("127.0.0.2", w.Printer!.Ip);
            File.WriteAllText(cert, "AABBCC");
            // 5) gleiches Zertifikat: übernommen, Herkunft und alte Adresse gemerkt, an dieser Adresse geprüft → FFmpeg erlaubt
            await w.FindPrinters(); w.Show("3d-druck"); Pump();
            w.Find<Button>("print-ip-accept").Press(); await Until(() => w.Printer!.Ip == "127.0.0.3", CancellationToken.None);
            Assert.Equal(("127.0.0.3", false, true, "127.0.0.2", "127.0.0.3"), (w.Printer!.Ip, w.Printer.IpAuto, w.Printer.IpFromDiscovery, w.Printer.PreviousIp, w.Printer.CertVerifiedAtIp));
            Assert.Equal("127.0.0.3", Assert.Single(BambuFleet.Load(dir)).CertVerifiedAtIp); // dauerhaft gespeichert
            Assert.True(w.CameraFfmpegAllowed(w.Printer!, io));
            Assert.False(w.CameraFfmpegAllowed(w.Printer! with { Ip = "127.0.0.4" }, io)); // nur genau an der geprüften Adresse
            // 6) Zertifikat-Problem an einer Such-Adresse (wie nach „Verbindung prüfen“): keine Reset-Karte, Reset gesperrt, Fingerabdruck bleibt
            w.PrinterCertProblem = true; w.PrintPro = true; w.Show("3d-druck"); Pump();
            Assert.Null(w.TryFind<Control>("print-cert-ask"));
            w.ResetPrinterCertificate();
            Assert.Equal("AABBCC", File.ReadAllText(cert));
            Assert.DoesNotContain(w.Core.Audit.ReadAll(), a => a.Action == "3ddruck.zertifikat.zurueck");
            // 7) beim Verbinden meldet sich dort ein anderes Zertifikat: zurück zur vorherigen Adresse wie beim automatischen Wechsel
            Assert.False(await w.ConnectPrinter(() => Task.FromException<Stream>(new BambuNet.CertificateChangedException("FREMD"))));
            Assert.Equal(("127.0.0.2", false, null), (w.Printer!.Ip, w.Printer.IpFromDiscovery, w.Printer.PreviousIp));
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "3ddruck.ip.zurueck");
            Assert.False(w.CameraFfmpegAllowed(w.Printer!, io)); // an der alten Adresse nie bestätigt
            // 8) Such-Adresse ohne gemerkten Fingerabdruck wird nie per „erstes Zertifikat merken“ verbunden
            await w.FindPrinters(); w.PrinterCertProbe = (_, _) => Task.FromResult(true);
            Assert.True(await w.AcceptPrinterIp(Serial));
            File.Delete(cert); var opened = false;
            Assert.False(await w.ConnectPrinter(() => { opened = true; return Task.FromException<Stream>(new IOException("x")); }));
            Assert.False(opened); Assert.Equal("127.0.0.2", w.Printer!.Ip);
            // 9) von Hand unter „Profi“ gespeichert: Herkunft „Suche“ weg – Reset wieder möglich (die Person hat die Adresse am Drucker abgelesen)
            File.WriteAllText(cert, "AABBCC");
            await w.FindPrinters(); Assert.True(await w.AcceptPrinterIp(Serial));
            w.SavePrinter("Werkstatt", "127.0.0.3", Serial, null);
            Assert.Equal((false, null, "127.0.0.3"), (w.Printer!.IpFromDiscovery, w.Printer.PreviousIp, w.Printer.CertVerifiedAtIp));
            w.PrinterCertProblem = true; w.Show("3d-druck"); Pump();
            Assert.NotNull(w.TryFind<Control>("print-cert-ask"));
            w.SavePrinter("Werkstatt", "127.0.0.5", Serial, null); // neue Adresse von Hand: noch nicht geprüft
            Assert.False(w.CameraFfmpegAllowed(w.Printer!, io));
        }
        finally { w.DiscoverOverride = null; w.PrinterCertProbe = null; w.Close(); }
    }

    /// <summary>TLS-Testdrucker auf 127.0.0.1 mit eigenem Zertifikat: nimmt beliebig viele Verbindungen an (TLS-Probe und MQTT-Anmeldung).</summary>
    static async Task ServeTls(TcpListener l, System.Security.Cryptography.X509Certificates.X509Certificate2 cert, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient c;
            try { c = await l.AcceptTcpClientAsync(ct); } catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException or SocketException) { return; }
            _ = Task.Run(async () =>
            {
                using (c)
                    try
                    {
                        await using var s = new System.Net.Security.SslStream(c.GetStream());
                        await s.AuthenticateAsServerAsync(new System.Net.Security.SslServerAuthenticationOptions { ServerCertificate = cert }, ct);
                        if (await Mqtt.ReadAsync(s, ct) is null) return; // TLS-Probe: trennt ohne Anmeldung
                        await s.WriteAsync(new byte[] { 0x20, 2, 0, 0 }, ct);
                        var sub = (await Mqtt.ReadAsync(s, ct))!.Value; await s.WriteAsync(new byte[] { 0x90, 3, sub.Body[0], sub.Body[1], 0 }, ct);
                        await Mqtt.ReadAsync(s, ct);
                        await s.WriteAsync(Mqtt.Publish($"device/{Serial}/report", "{\"print\":{\"gcode_state\":\"IDLE\",\"mc_percent\":0}}"), ct);
                        while (await Mqtt.ReadAsync(s, ct) is not null) { }
                    }
                    catch (Exception e) when (e is IOException or OperationCanceledException or ObjectDisposedException or System.Security.Authentication.AuthenticationException or SocketException) { }
            }, ct);
        }
    }

    static System.Security.Cryptography.X509Certificates.X509Certificate2 TestCert()
    {
        using var rsa = System.Security.Cryptography.RSA.Create(2048);
        var req = new System.Security.Cryptography.X509Certificates.CertificateRequest("CN=Testdrucker", rsa, System.Security.Cryptography.HashAlgorithmName.SHA256, System.Security.Cryptography.RSASignaturePadding.Pkcs1);
        using var tmp = req.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddDays(1));
        return System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadPkcs12(tmp.Export(System.Security.Cryptography.X509Certificates.X509ContentType.Pfx), null);
    }

    [AvaloniaFact(DisplayName = "T-0819 Sicherheit 3 (echtes TLS auf 127.0.0.1): erst nach Verbindung mit dem gemerkten Zertifikat gilt die Adresse als geprüft – dann erst FFmpeg; echte TLS-Probe erkennt ein fremdes Zertifikat")]
    public async Task Ip_geprueft_nur_nach_echter_tls_verbindung()
    {
        var (w, _, _) = Ui.Open();
        var dir = Path.Combine(w.Core.DataRoot, "3d-druck"); var certFile = Path.Combine(dir, $"zertifikat-{Serial}.txt");
        using var cert = TestCert();
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var oldPort = MainWindow.PrinterMqttPort; MainWindow.PrinterMqttPort = ((IPEndPoint)l.LocalEndpoint).Port;
        var srv = ServeTls(l, cert, cts.Token);
        var io = new IOException("Kamera antwortet nicht");
        try
        {
            w.SavePrinter("Werkstatt", "127.0.0.1", Serial, "abc12345");
            Assert.False(w.CameraFfmpegAllowed(w.Printer!, io)); // noch nie verbunden
            Assert.True(await w.ConnectPrinter());
            Assert.Equal(cert.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256), File.ReadAllText(certFile).Trim());
            Assert.Equal("127.0.0.1", w.Printer!.CertVerifiedAtIp);
            Assert.Equal("127.0.0.1", Assert.Single(BambuFleet.Load(dir)).CertVerifiedAtIp);
            Assert.True(w.CameraFfmpegAllowed(w.Printer!, io));
            await w.DisconnectPrinter();
            // gemerkter Fingerabdruck passt nicht zum Gerät: echte TLS-Probe (ohne Ersatz) lehnt die Adresse aus der Suche ab
            File.WriteAllText(certFile, "AABBCC");
            w.SavePrinter("Werkstatt", "127.0.0.2", Serial, null);
            w.DiscoverOverride = () => Task.FromResult(new List<BambuFound> { new("127.0.0.1", Serial, "C12", "Werkstatt", "lan", false) });
            await w.FindPrinters(); Assert.Single(w.PrinterIpOffers);
            Assert.False(await w.AcceptPrinterIp(Serial));
            Assert.Equal("127.0.0.2", w.Printer!.Ip);
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "3ddruck.ip.fremd");
            // richtiger Fingerabdruck: echte Probe klappt, Adresse übernommen und als geprüft gemerkt
            File.WriteAllText(certFile, cert.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256));
            await w.FindPrinters();
            Assert.True(await w.AcceptPrinterIp(Serial));
            Assert.Equal(("127.0.0.1", true, "127.0.0.1"), (w.Printer!.Ip, w.Printer.IpFromDiscovery, w.Printer.CertVerifiedAtIp));
        }
        finally { cts.Cancel(); l.Stop(); MainWindow.PrinterMqttPort = oldPort; w.DiscoverOverride = null; await w.DisconnectPrinter(); w.Close(); try { await srv; } catch (OperationCanceledException) { } }
    }

    [AvaloniaFact(DisplayName = "T-0819 L2: Zertifikat zurücksetzen erst nach Ja/Nein-Rückfrage")]
    public async Task Zertifikat_reset_rueckfrage()
    {
        var (w, _, _) = Ui.Open();
        var dir = Path.Combine(w.Core.DataRoot, "3d-druck");
        try
        {
            w.PrintPro = true;
            w.SavePrinter("Werkstatt", "127.0.0.2", Serial, "abc12345");
            var cert = Path.Combine(dir, $"zertifikat-{Serial}.txt"); File.WriteAllText(cert, "AABBCC");
            // der Drucker meldet sich mit anderem Zertifikat (z. B. nach Firmware-Update)
            Assert.False(await w.ConnectPrinter(() => Task.FromException<Stream>(new BambuNet.CertificateChangedException("NEU"))));
            w.Show("3d-druck"); Pump();
            w.Find<Button>("print-cert-ask").Press(); Pump();
            Assert.True(File.Exists(cert)); Assert.Equal("print-cert-no", (w.FocusManager?.GetFocusedElement() as Control)?.Name);
            w.Find<Button>("print-cert-no").Press(); Pump();
            Assert.True(File.Exists(cert)); Assert.NotNull(w.TryFind<Control>("print-cert-ask"));
            w.Find<Button>("print-cert-ask").Press(); Pump();
            w.Find<Button>("print-cert-reset").Press(); Pump();
            Assert.False(File.Exists(cert));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 H1: Stützen umschalten baut neu auf, der Tastaturfokus bleibt auf dem Schalter; Größen-Regler und Spulenpreis entprellt")]
    public void Fokus_und_entprellt()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var stl = Path.Combine(root, "würfel.stl"); Directory.CreateDirectory(root); var m = new Mesh(); Mesh3D.AddBox(m, 0, 2, 0, 2, 0, 2); Mesh3D.WriteStl(m, stl);
            w.PrintPro = false; w.Open3dPrint(stl); Pump();
            var sup = w.Find<CheckBox>("print-supports"); sup.Focus(NavigationMethod.Tab); Pump();
            Assert.True(sup.IsFocused, "Vorbedingung: Schalter hat den Fokus");
            var builds = w.PrintPageBuilds;
            sup.IsChecked = !(sup.IsChecked ?? false); Pump();
            Assert.True(w.PrintPageBuilds > builds); // neu gebaut …
            var focused = w.FocusManager?.GetFocusedElement() as Control;
            Assert.Equal("print-supports", focused?.Name); Assert.NotSame(sup, focused); // … und der neue Schalter hat den Fokus
            // Größen-Regler: fünf Pfeiltasten-Schritte, kein Neuaufbau bis der Wert ruht
            w.PrintScaleDelay = TimeSpan.FromHours(1);
            builds = w.PrintPageBuilds;
            var size = w.Find<Slider>("print-size");
            for (var i = 1; i <= 5; i++) { size.Value = 100 + i * 5; Pump(); }
            Assert.Equal(builds, w.PrintPageBuilds);
            Assert.Equal("Größe 125 %", w.Find<TextBlock>("print-size-label").Text);
            w.PrintScaleNow(); Pump();
            Assert.Equal(builds + 1, w.PrintPageBuilds);
            // Spulenpreis: Tippen speichert nicht je Taste, erst nach der Pause (bzw. beim Schließen)
            w.PrintPro = true; w.Show("3d-druck"); Pump();
            w.PrintPrefsDelay = TimeSpan.FromHours(1);
            var saves = w.PrintPrefsSaves;
            var price = w.Find<TextBox>("print-spool-price");
            foreach (var t in new[] { "2", "25", "25,", "25,5" }) { price.Text = t; Pump(); }
            Assert.Equal(saves, w.PrintPrefsSaves);
            w.FlushPrintPrefs();
            Assert.Equal(saves + 1, w.PrintPrefsSaves);
            Assert.Equal(25.5, PrintPrefs.Load(Path.Combine(w.Core.DataRoot, "3d-druck")).EuroPerKg);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 M3: Abbrechen ohne Bestätigung des Druckers trägt nicht „abgebrochen“ ein")]
    public async Task Abbrechen_nur_bestaetigt()
    {
        var (w, _, root) = Ui.Open(); var ct = TestContext.Current.CancellationToken;
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port;
        var sent = new List<string>();
        try
        {
            w.PrinterAckTimeout = TimeSpan.FromMilliseconds(300);
            w.SavePrinter("Werkstatt", "127.0.0.1", Serial, "abc12345");
            var srv = Serve(l, sent, ct);
            Assert.True(await w.ConnectPrinter(Open(port, ct)));
            w.Open3dPrint(Gcode(root, "teil")); Pump(); w.AskPrint();
            await w.ConfirmPrint(true, _ => Task.CompletedTask); Pump();
            w.PrinterClient!.Feed("""{"print":{"gcode_state":"RUNNING","mc_percent":20}}"""); Pump();
            w.Show("3d-druck"); Pump();
            w.Find<Button>("print-stop").Press(); Pump();
            w.Find<Button>("print-stop-yes").Press();
            await Until(() => string.Join("|", w.GetLogicalTexts()).Contains("nicht reagiert"), ct);
            lock (sent) Assert.Contains(sent, x => x.Contains("\"command\":\"stop\""));
            Assert.Equal("gestartet", Assert.Single(w.PrintJobs).Result); // nicht still „abgebrochen“
            _ = srv;
        }
        finally { await w.DisconnectPrinter(); l.Stop(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 M4: Nach den schnellen Versuchen versucht Trendo im Hintergrund weiter und verbindet wieder, sobald der Drucker zurück ist")]
    public async Task Weiter_versuchen()
    {
        var (w, _, _) = Ui.Open(); var ct = TestContext.Current.CancellationToken;
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port;
        var sent = new List<string>();
        try
        {
            w.PrinterReconnectDelays = [TimeSpan.FromMilliseconds(30)];
            w.PrinterRetryEvery = TimeSpan.FromMilliseconds(400);
            w.SavePrinter("Werkstatt", "127.0.0.1", Serial, "abc12345");
            // erste Verbindung bricht ab, der Drucker ist eine Weile weg
            var first = Task.Run(async () =>
            {
                using var c = await l.AcceptTcpClientAsync(ct); var s = c.GetStream();
                await Mqtt.ReadAsync(s, ct); await s.WriteAsync(new byte[] { 0x20, 2, 0, 0 }, ct);
                var sub = (await Mqtt.ReadAsync(s, ct))!.Value; await s.WriteAsync(new byte[] { 0x90, 3, sub.Body[0], sub.Body[1], 0 }, ct);
                await Mqtt.ReadAsync(s, ct); l.Stop();
            }, ct);
            Assert.True(await w.ConnectPrinter(Open(port, ct)));
            w.Show("3d-druck"); Pump();
            await Until(() => w.PrinterRetrying, ct);
            Assert.True(w.PrinterRetrying);
            Assert.Contains("versuche weiter", w.Find<TextBlock>("print-link").Text);
            // Drucker wieder da
            l = new TcpListener(IPAddress.Loopback, port); l.Start();
            var second = Serve(l, sent, ct);
            await Until(() => w.PrinterClient is { Connected: true } && !w.PrinterRetrying, ct, 8000);
            Assert.True(w.PrinterClient!.Connected); Assert.False(w.PrinterRetrying);
            Assert.StartsWith("● Verbunden", w.Find<TextBlock>("print-link").Text);
            await first; _ = second;
        }
        finally { await w.DisconnectPrinter(); l.Stop(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 L1: Schließen beendet Verbindung, Download-Beobachter und speichert offene Einstellungen")]
    public async Task Schliessen_raeumt_auf()
    {
        var (w, _, _) = Ui.Open(); var ct = TestContext.Current.CancellationToken;
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port;
        try
        {
            w.SavePrinter("Werkstatt", "127.0.0.1", Serial, "abc12345");
            var srv = Serve(l, [], ct);
            Assert.True(await w.ConnectPrinter(Open(port, ct)));
            var c = w.PrinterClient!;
            w.PrintBrowserOpen(Trendo.Core.Bibliothek.DownloadPickup.Sites[0].Name, "halter"); Pump();
            Assert.True(w.PrintBrowserActive);
            w.PrintPro = true; w.Show("3d-druck"); Pump();
            w.PrintPrefsDelay = TimeSpan.FromHours(1);
            w.Find<TextBox>("print-spool-price").Text = "31"; Pump();
            var dir = Path.Combine(w.Core.DataRoot, "3d-druck");
            w.Close(); Pump();
            Assert.False(w.PrintBrowserActive);
            Assert.False(c.Connected); Assert.Null(w.PrinterClient);
            Assert.Equal(31, PrintPrefs.Load(dir).EuroPerKg);
            _ = srv;
        }
        finally { l.Stop(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 M6: Kinderprofil startet Bambu Studio nicht – Meldung und Protokoll, kein Vorbereiten")]
    public async Task Kind_startet_keinen_slicer()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        new UserSettings { Child = true, Name = "Kind" }.Save(root);
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher(), offline: false), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser"));
        w.Show(); Pump();
        try
        {
            var exe = Path.Combine(root, "werkzeuge", "bambu-studio.exe"); Directory.CreateDirectory(Path.GetDirectoryName(exe)!); File.WriteAllText(exe, "MZ");
            var stl = Path.Combine(root, "teil.stl"); var m = new Mesh(); Mesh3D.AddBox(m, 0, 2, 0, 2, 0, 2); Mesh3D.WriteStl(m, stl);
            w.SlicerExeOverride = exe; w.Open3dPrint(stl); Pump();
            await w.PrepareForPrint(); Pump();
            Assert.Contains(Rbac.NurErwachseneProgramm, string.Join("|", w.GetLogicalTexts()));
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "rbac.denied" && a.Detail.Contains("Bambu Studio"));
            Assert.Equal(stl, w.PrintFile);
        }
        finally { w.SlicerExeOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 M1/M5: Ergebnis im Hintergrund holt die 3D-Druck-Seite nicht nach vorn; großes Modell lädt im Hintergrund, die Seite bleibt bedienbar")]
    public async Task Hintergrund_ohne_seitenwechsel()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            // Suche läuft, die Person wechselt die Seite: das Ergebnis reißt die Seite nicht zurück
            var gate = new TaskCompletionSource<List<BambuFound>>();
            w.DiscoverOverride = () => gate.Task;
            w.Show("3d-druck"); Pump();
            var find = w.FindPrinters();
            w.Show("text"); Pump(); var other = w.CurrentView; Assert.NotEqual("3d-druck", other);
            gate.SetResult([]); await find; Pump();
            Assert.Equal(other, w.CurrentView);
            // großes Modell (hier: Grenze 0 Bytes) im Hintergrund
            var stl = Path.Combine(root, "groß.stl"); Directory.CreateDirectory(root); var m = new Mesh(); Mesh3D.AddBox(m, 0, 2, 0, 2, 0, 2); Mesh3D.WriteStl(m, stl);
            w.PrintSyncLoadBytes = 0;
            w.Open3dPrint(stl);
            Assert.True(w.PrintLoading); Assert.Contains("wird geladen", string.Join("|", w.GetLogicalTexts()));
            await w.PrintLoadTask; Pump();
            Assert.False(w.PrintLoading); Assert.Equal(12, w.PrintMesh!.Triangles);
            // kaputte Datei im Hintergrund: Meldung statt Absturz
            var bad = Path.Combine(root, "kaputt.3mf"); File.WriteAllText(bad, "kein zip");
            w.Open3dPrint(bad); await w.PrintLoadTask; Pump();
            Assert.False(w.PrintLoading); Assert.Contains("Vorschau nicht möglich", string.Join("|", w.GetLogicalTexts()));
        }
        finally { w.DiscoverOverride = null; w.Close(); }
    }

    [Fact(DisplayName = "T-0819 L5: Windows-Meldung – dieselbe Meldung kurz hintereinander nur einmal, eine andere sofort")]
    public void Windows_meldung_nicht_doppelt()
    {
        var t = new DateTime(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);
        Assert.False(WinNotify.IsRepeat("Druck fertig", "halter-T0819", t));
        Assert.True(WinNotify.IsRepeat("Druck fertig", "halter-T0819", t.AddSeconds(3)));
        Assert.False(WinNotify.IsRepeat("Druck fertig", "deckel-T0819", t.AddSeconds(4)));
        Assert.False(WinNotify.IsRepeat("Druck fertig", "deckel-T0819", t.AddSeconds(30)));
    }
}
