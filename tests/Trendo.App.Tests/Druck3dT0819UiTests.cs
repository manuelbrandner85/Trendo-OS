using System.Net;
using System.Net.Sockets;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Print3D;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0819 3D-Druck-Studio: kein Flackern, Vorbereiten mit echtem Bambu Studio, Verbinden mit Abbruch und Neuverbinden,
/// Verbindung prüfen, Assistent, Einfach/Profi, Ampel, Zahlen, Verlauf, Windows-Meldung, Modellübernahme. Testdrucker nur auf 127.0.0.1.</summary>
public class Druck3dT0819_Ui
{
    static void Pump() => Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    const string Serial = "01S00C987654321";
    static string Report(int pct, string state = "RUNNING") => "{\"print\":{\"gcode_state\":\"" + state + "\",\"mc_percent\":" + pct + ",\"layer_num\":" + pct
        + ""","total_layer_num":100,"nozzle_temper":219.5,"nozzle_target_temper":220,"spd_lvl":2,"lights_report":[{"node":"chamber_light","mode":"off"}],"ams":{"tray_now":"0","ams":[{"id":"0","tray":[{"id":"0","tray_type":"PLA","tray_color":"2F86F6FF","remain":70}]}]}}}""";
    // 1×1-PNG für das Kamerabild
    static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    /// <summary>Nachgebauter Drucker: Anmeldung, Abo, erste Statusmeldung; danach liest er Befehle, bis <paramref name="hold"/> endet oder die Verbindung zu ist.</summary>
    static async Task Serve(TcpListener l, CancellationToken ct, Func<NetworkStream, Task>? afterLogin = null)
    {
        using var c = await l.AcceptTcpClientAsync(ct); var s = c.GetStream();
        await Mqtt.ReadAsync(s, ct); await s.WriteAsync(new byte[] { 0x20, 2, 0, 0 }, ct);
        var sub = (await Mqtt.ReadAsync(s, ct))!.Value; await s.WriteAsync(new byte[] { 0x90, 3, sub.Body[0], sub.Body[1], 0 }, ct);
        await Mqtt.ReadAsync(s, ct);
        await s.WriteAsync(Mqtt.Publish($"device/{Serial}/report", Report(10)), ct);
        if (afterLogin is not null) { await afterLogin(s); return; }
        try { while (await Mqtt.ReadAsync(s, ct) is not null) { } } catch (Exception e) when (e is IOException or OperationCanceledException) { }
    }

    static IEnumerable<string> Texts(Control c) => c.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? "");

    static async Task Until(Func<bool> ok, CancellationToken ct, int ms = 5000)
    {
        for (var i = 0; i < ms / 20 && !ok(); i++) { Pump(); await Task.Delay(20, ct); }
        Pump();
    }

    static Func<Task<Stream>> Open(int port, CancellationToken ct) => async () => { var t = new TcpClient(); await t.ConnectAsync(IPAddress.Loopback, port, ct); return t.GetStream(); };

    [AvaloniaFact(DisplayName = "T-0819 P1: 20 Statusmeldungen und 5 Kamerabilder bauen die Seite nicht neu – Eingabe bleibt, 3D-Ansicht bleibt dieselbe, Werte laufen mit")]
    public async Task Kein_Flackern()
    {
        var (w, _, root) = Ui.Open(); var ct = TestContext.Current.CancellationToken;
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port;
        try
        {
            w.PrintPro = true;
            var stl = Path.Combine(root, "würfel.stl"); Directory.CreateDirectory(root); var m = new Mesh(); Mesh3D.AddBox(m, 0, 2, 0, 2, 0, 2); Mesh3D.WriteStl(m, stl);
            w.Open3dPrint(stl); Pump();
            w.SavePrinter("Werkstatt", "127.0.0.1", Serial, "abc12345");
            var srv = Serve(l, ct);
            Assert.True(await w.ConnectPrinter(Open(port, ct)));
            w.Show("3d-druck"); Pump();
            w.Find<TextBox>("print-nozzle").Text = "215"; // Nutzer tippt gerade
            var view = w.PrintPlateView; Assert.NotNull(view);
            var builds = w.PrintPageBuilds;
            for (var i = 1; i <= 20; i++) { w.PrinterClient!.Feed(Report(10 + i)); Pump(); }
            Assert.Equal(builds, w.PrintPageBuilds);
            Assert.Equal("215", w.Find<TextBox>("print-nozzle").Text);
            Assert.Same(view, w.PrintPlateView);
            Assert.Equal(30, w.Find<ProgressBar>("print-progress").Value);
            Assert.Contains("30 %", w.Find<TextBlock>("print-info").Text);
            var host = w.Find<ContentControl>("print-camera-host");
            for (var i = 0; i < 5; i++) { w.SetCameraImage(Png); Pump(); }
            Assert.Equal(builds, w.PrintPageBuilds);
            Assert.IsType<Image>(host.Content);
            Assert.Same(host, w.Find<ContentControl>("print-camera-host"));
            _ = srv;
        }
        finally { await w.DisconnectPrinter(); l.Stop(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 P3: Abbruch wird erkannt, „getrennt“ angezeigt und automatisch neu verbunden; ohne Drucker bleibt „getrennt“ mit Hinweis")]
    public async Task Abbruch_und_neu_verbinden()
    {
        var (w, _, root) = Ui.Open(); var ct = TestContext.Current.CancellationToken;
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port;
        try
        {
            w.PrinterReconnectDelays = [TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(100)];
            w.SavePrinter("Werkstatt", "127.0.0.1", Serial, "abc12345");
            // erste Verbindung bricht nach der Anmeldung ab, die zweite bleibt
            var first = Serve(l, ct, s => { s.Close(); return Task.CompletedTask; });
            Assert.True(await w.ConnectPrinter(Open(port, ct)));
            var c1 = w.PrinterClient;
            var second = Serve(l, ct);
            w.Show("3d-druck"); Pump();
            await Until(() => w.PrinterClient is { Connected: true } c && !ReferenceEquals(c, c1), ct);
            Assert.NotSame(c1, w.PrinterClient); Assert.True(w.PrinterClient!.Connected);
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "3ddruck.getrennt");
            Assert.Contains("Wieder verbunden", string.Join("|", w.GetLogicalTexts()));
            Assert.StartsWith("● Verbunden", w.Find<TextBlock>("print-link").Text);
            await first;
        }
        finally { await w.DisconnectPrinter(); l.Stop(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 P3: Drucker nicht mehr erreichbar – nach den Versuchen steht „Getrennt“ und ein klarer Hinweis, Befehle werden nicht still verschluckt")]
    public async Task Getrennt_bleibt_sichtbar()
    {
        var (w, _, _) = Ui.Open(); var ct = TestContext.Current.CancellationToken;
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port;
        try
        {
            w.PrinterReconnectDelays = [TimeSpan.FromMilliseconds(30), TimeSpan.FromMilliseconds(30)];
            w.SavePrinter("Werkstatt", "127.0.0.1", Serial, "abc12345");
            var srv = Serve(l, ct, async s => { await Task.Delay(100, ct); l.Stop(); s.Close(); });
            Assert.True(await w.ConnectPrinter(Open(port, ct)));
            w.PrintPro = true; w.Show("3d-druck"); Pump();
            await Until(() => !w.PrinterReconnecting && w.PrinterClient is { Connected: false } && string.Join("|", w.GetLogicalTexts()).Contains("bleibt getrennt"), ct);
            Assert.False(w.PrinterClient!.Connected);
            Assert.Contains("Getrennt", w.Find<TextBlock>("print-link").Text);
            Assert.Contains("bleibt getrennt", string.Join("|", w.GetLogicalTexts()));
            await w.PrinterLight(true); Pump();
            Assert.Contains("getrennt – der Befehl wurde nicht gesendet", string.Join("|", w.GetLogicalTexts()));
            await srv;
        }
        finally { await w.DisconnectPrinter(); l.Stop(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 P3: Befehl mit Rückmeldung – übernommen, wenn der Drucker den neuen Zustand meldet, sonst Hinweis auf den Entwicklermodus; ams_mapping beim Druckstart")]
    public async Task Befehl_rueckmeldung_und_ams()
    {
        var (w, _, root) = Ui.Open(); var ct = TestContext.Current.CancellationToken;
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port;
        var sent = new List<string>();
        try
        {
            w.PrinterAckTimeout = TimeSpan.FromSeconds(3);
            w.SavePrinter("Werkstatt", "127.0.0.1", Serial, "abc12345");
            var srv = Serve(l, ct, async s =>
            {
                while (await Mqtt.ReadAsync(s, ct) is { } p)
                {
                    if (p.Type != 3) continue;
                    var pl = Mqtt.ParsePublish(p.Body).Payload; lock (sent) sent.Add(pl);
                    // Licht wird übernommen (Drucker meldet es), Tempo nicht (Entwicklermodus aus)
                    if (pl.Contains("\"ledctrl\"")) await s.WriteAsync(Mqtt.Publish($"device/{Serial}/report", """{"print":{"lights_report":[{"node":"chamber_light","mode":"on"}]}}"""), ct);
                }
            });
            Assert.True(await w.ConnectPrinter(Open(port, ct)));
            await Until(() => w.PrinterDetails?.Trays.Count == 1, ct);
            w.Show("3d-druck"); Pump();
            await w.PrinterLight(true); Pump();
            Assert.Contains("Licht an – der Drucker hat es übernommen", string.Join("|", w.GetLogicalTexts()));
            w.PrinterAckTimeout = TimeSpan.FromMilliseconds(300);
            await w.PrinterSpeed(4); Pump();
            Assert.Contains("nicht reagiert", string.Join("|", w.GetLogicalTexts())); Assert.Contains("Entwicklermodus", string.Join("|", w.GetLogicalTexts()));
            // Druckstart mit passendem Fach (PLA in Fach 1-1)
            var g = Path.Combine(root, "teil.gcode.3mf"); File.WriteAllBytes(g, [1, 2, 3]);
            w.Open3dPrint(g); Pump(); w.AskPrint(); Pump();
            Assert.True(w.PrintConfirmOpen);
            await w.ConfirmPrint(true, _ => Task.CompletedTask); Pump();
            await Until(() => { lock (sent) return sent.Any(x => x.Contains("project_file")); }, ct);
            lock (sent) Assert.Contains(sent, x => x.Contains("\"project_file\"") && x.Contains("\"ams_mapping\":[0]") && x.Contains("\"use_ams\":true"));
            var job = Assert.Single(w.PrintJobs); Assert.Equal("gestartet", job.Result); Assert.Equal("teil.gcode.3mf", job.File);
        }
        finally { await w.DisconnectPrinter(); l.Stop(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 P7: Fertig-Meldung schließt den Verlauf ab und schickt eine Windows-Meldung; Verlauf bleibt nach Neustart erhalten")]
    public async Task Fertig_meldung_und_verlauf()
    {
        var (w, _, root) = Ui.Open(); var ct = TestContext.Current.CancellationToken;
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port;
        var notes = new List<(string T, string X, bool Warn)>();
        try
        {
            w.OsNotifyOverride = (t, x, warn) => notes.Add((t, x, warn));
            w.SavePrinter("Werkstatt", "127.0.0.1", Serial, "abc12345");
            var srv = Serve(l, ct);
            Assert.True(await w.ConnectPrinter(Open(port, ct)));
            var g = Path.Combine(root, "halter.gcode.3mf"); File.WriteAllBytes(g, [1, 2, 3]);
            w.Open3dPrint(g); Pump(); w.AskPrint();
            await w.ConfirmPrint(true, _ => Task.CompletedTask); Pump();
            w.PrinterClient!.Feed("""{"print":{"gcode_state":"RUNNING","mc_percent":99,"subtask_name":"halter"}}"""); Pump();
            w.PrinterClient!.Feed("""{"print":{"gcode_state":"FINISH","mc_percent":100,"subtask_name":"halter"}}"""); Pump();
            await Until(() => notes.Count > 0, ct);
            var n = Assert.Single(notes); Assert.Equal("Druck fertig", n.T); Assert.False(n.Warn); Assert.Contains("halter", n.X);
            Assert.Equal("fertig", Assert.Single(w.PrintJobs).Result);
            w.PrintPro = true; w.Show("3d-druck"); Pump();
            Assert.Contains("halter.gcode.3mf", string.Join("|", Texts(w.Find<StackPanel>("print-history"))));
            // dauerhaft: eine neue Fensterinstanz auf denselben Daten liest den Verlauf
            Assert.True(File.Exists(Path.Combine(w.Core.DataRoot, "3d-druck", "druckverlauf.json")));
            Assert.Equal("fertig", Assert.Single(PrintHistory.Load(Path.Combine(w.Core.DataRoot, "3d-druck"))).Result);
        }
        finally { w.OsNotifyOverride = null; await w.DisconnectPrinter(); l.Stop(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 P3: Zertifikat zurücksetzen löscht den gemerkten Fingerabdruck, Entfernen räumt Zertifikat, Code und drucker.json auf; neue IP per Suche übernommen; Firewall-Hinweis, wenn nichts gefunden wird")]
    public async Task Zertifikat_entfernen_ip_firewall()
    {
        var (w, _, _) = Ui.Open();
        var dir = Path.Combine(w.Core.DataRoot, "3d-druck");
        try
        {
            w.SavePrinter("Werkstatt", "127.0.0.2", Serial, "abc12345", model: "P1S");
            var cert = Path.Combine(dir, $"zertifikat-{Serial}.txt"); File.WriteAllText(cert, "AABBCC");
            w.ResetPrinterCertificate();
            Assert.False(File.Exists(cert));
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "3ddruck.zertifikat.zurueck");
            // IP-Wechsel: Suche findet denselben Drucker unter neuer Adresse
            w.DiscoverOverride = () => Task.FromResult(new List<BambuFound> { new("127.0.0.3", Serial, "C12", "Werkstatt", "lan", false) });
            Assert.False(await w.ConnectPrinter(() => Task.FromException<Stream>(new BambuNet.CertificateChangedException("NEU")))); // Zertifikat-Problem steht an
            await w.FindPrinters(); Pump();
            // T-0819 Sicherheitsbefund 1: nie still umstellen – erst Angebot, Zertifikat-Reset nicht im selben Ablauf
            Assert.Equal("127.0.0.2", w.Printer!.Ip);
            var offer = Assert.Single(w.PrinterIpOffers); Assert.Equal("127.0.0.3", offer.NewIp);
            w.Show("3d-druck"); Pump();
            Assert.NotNull(w.TryFind<Control>("print-ip-offer")); Assert.Null(w.TryFind<Control>("print-cert-ask"));
            // T-0819 Sicherheit 3: übernommen wird nur, wenn sich dort das gemerkte Zertifikat meldet
            File.WriteAllText(cert, "AABBCC"); w.PrinterCertProbe = (_, th) => Task.FromResult(th == "AABBCC");
            w.Find<Button>("print-ip-accept").Press(); Pump();
            Assert.Empty(w.PrinterIpOffers); Assert.False(w.Printer!.IpAuto);
            Assert.Equal((true, "127.0.0.2", "127.0.0.3"), (w.Printer.IpFromDiscovery, w.Printer.PreviousIp, w.Printer.CertVerifiedAtIp));
            Assert.Equal("127.0.0.3", w.Printer!.Ip); Assert.Equal("127.0.0.3", Assert.Single(w.PrinterList).Ip);
            Assert.Equal("P1S", w.Printer.Model); // Modell bleibt
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "3ddruck.ip");
            // nichts gefunden: Firewall-Hinweis (Trendo ändert die Firewall nicht)
            w.DiscoverOverride = () => Task.FromResult(new List<BambuFound>());
            await w.FindPrinters(); w.PrintPro = true; w.Show("3d-druck"); Pump();
            Assert.NotNull(w.TryFind<Control>("print-firewall-hint"));
            Assert.Contains("Firewall", string.Join("|", w.GetLogicalTexts()));
            // Entfernen räumt auf
            File.WriteAllText(cert, "AABBCC");
            w.RemovePrinter(Serial); Pump();
            Assert.False(File.Exists(cert)); Assert.Empty(w.PrinterList); Assert.Null(w.Printer);
            Assert.False(File.Exists(Path.Combine(dir, "drucker.json")));
            Assert.Null(w.Core.Secrets.Get(new BambuPrinter("", "", Serial).SecretKey));
        }
        finally { w.DiscoverOverride = null; w.PrinterCertProbe = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 P4: Verbindung prüfen – geschlossener Port: Netz ok, Port 8883 klappt nicht mit Hinweis, Rest übersprungen; im Testmodus kein Heimnetz")]
    public async Task Verbindung_pruefen()
    {
        var (w, _, _) = Ui.Open();
        var old = BambuDiag.Ports;
        try
        {
            // freien Port finden und wieder schließen: dort antwortet niemand
            var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var closed = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop();
            BambuDiag.Ports = new(Mqtt: closed, Ftp: closed, Camera: closed);
            var steps = await BambuDiag.RunAsync(new BambuPrinter("Werkstatt", "127.0.0.1", Serial), "abc12345", ["127.0.0.1"], () => null, _ => { }, CancellationToken.None);
            Assert.Equal(["net", "port", "login", "status", "ftp", "camera"], steps.Select(s => s.Id));
            Assert.True(steps[0].Ok); Assert.False(steps[1].Ok); Assert.Contains("Nur LAN", steps[1].Detail);
            Assert.All(steps.Skip(2), s => Assert.Null(s.Ok));
            // fremde Adresse: sofort „keine Adresse im Heimnetz“
            var bad = await BambuDiag.RunAsync(new BambuPrinter("x", "8.8.8.8", Serial), "abc12345", [], () => null, _ => { }, CancellationToken.None);
            Assert.False(bad[0].Ok); Assert.All(bad.Skip(1), s => Assert.Null(s.Ok));
            // im Testmodus prüft die Oberfläche nicht ins Heimnetz, sagt das aber
            w.SavePrinter("Werkstatt", "127.0.0.1", Serial, "abc12345");
            w.Show("3d-druck"); Pump();
            w.Find<Button>("print-diagnose").Press(); Pump();
            Assert.Contains("Heimnetz gesperrt", string.Join("|", w.GetLogicalTexts()));
        }
        finally { BambuDiag.Ports = old; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 P5: Einfach zeigt höchstens 5 Regler und „Drucken“, Profi alles; Stufe bleibt gespeichert; Assistent mit Warnung „Bambu Handy geht dann nicht mehr“")]
    public async Task Einfach_profi_und_assistent()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var stl = Path.Combine(root, "w.stl"); Directory.CreateDirectory(root); var m = new Mesh(); Mesh3D.AddBox(m, 0, 2, 0, 2, 0, 2); Mesh3D.WriteStl(m, stl);
            w.Open3dPrint(stl); Pump();
            Assert.False(w.PrintPro); // neue Nutzer: Einfach
            var simple = w.Find<StackPanel>("print-simple");
            var inputs = simple.GetLogicalDescendants().OfType<Control>().Count(c => c is ComboBox or Slider or CheckBox or NumericUpDown or TextBox);
            Assert.InRange(inputs, 1, 5);
            Assert.NotNull(w.TryFind<Button>("print-go"));
            Assert.Null(w.TryFind<ComboBox>("print-layer-height")); Assert.Null(w.TryFind<Button>("print-open-studio"));
            Assert.DoesNotContain(w.GetLogicalTexts(), t => t.Contains("AGPL") || t.Contains("Slicen"));
            w.Find<ToggleButton>("print-level-pro").Press(); Pump();
            Assert.True(w.PrintPro); Assert.NotNull(w.TryFind<ComboBox>("print-layer-height"));
            Assert.Contains("\"Pro\": true", File.ReadAllText(Path.Combine(w.Core.DataRoot, "3d-druck", "einstellungen.json")).Replace("\"Pro\":true", "\"Pro\": true"));
            w.Find<ToggleButton>("print-level-simple").Press(); Pump(); Assert.False(w.PrintPro);
            // Qualität Fein: feinere Schichten
            w.Find<ComboBox>("print-quality").SelectedIndex = (int)PrintQuality.Fein; Pump();
            Assert.Equal(PrintQuality.Fein, w.PrintPrefs.Quality); Assert.True(w.PrintSettings.Layer < 0.2);
            // Assistent
            w.Find<Button>("print-wizard-open").Press(); Pump();
            Assert.Equal(0, w.PrintWizardStep); Assert.False(w.Find<Button>("print-wizard-next").IsEnabled); // ohne Drucker kein „Weiter“
            w.DiscoverOverride = () => Task.FromResult(new List<BambuFound> { new("127.0.0.1", Serial, "N2S", "Werkstatt", "lan", true) });
            await w.FindPrinters(); w.Show("3d-druck"); Pump();
            w.Find<Button>("print-found-0").Press(); Pump();
            Assert.Equal(1, w.PrintWizardStep); Assert.Equal("A1", w.Printer!.Model);
            w.Find<TextBox>("print-wizard-code").Text = "12345678"; w.Find<Button>("print-wizard-code-save").Press(); Pump();
            Assert.Equal(2, w.PrintWizardStep); Assert.Equal("12345678", w.Core.Secrets.Get(w.Printer.SecretKey));
            Assert.Contains("Bambu Handy", string.Join("|", Texts(w.Find<Border>("print-wizard-warn"))));
            Assert.Equal("Überspringen", w.Find<Button>("print-wizard-next").Content);
            w.Find<CheckBox>("print-wizard-dev-ok").IsChecked = true; w.Show("3d-druck"); Pump();
            Assert.Equal("Weiter", w.Find<Button>("print-wizard-next").Content);
            w.Find<Button>("print-wizard-next").Press(); Pump();
            Assert.Equal(3, w.PrintWizardStep); Assert.NotNull(w.TryFind<Button>("print-wizard-test"));
            w.Find<Button>("print-wizard-close").Press(); Pump();
            Assert.Equal(-1, w.PrintWizardStep); Assert.True(w.PrintPrefs.WizardDone);
        }
        finally { w.DiscoverOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 P6/P7: Ampel rot → „Passend verkleinern“ macht grün; gelb → „Stützen einschalten“; Dauer, Gramm und € mit einstellbarem Spulenpreis")]
    public void Ampel_und_zahlen()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100;
        try
        {
            Directory.CreateDirectory(root);
            var big = Path.Combine(root, "gross.stl"); var m = new Mesh(); Mesh3D.AddBox(m, 0, 40, 0, 5, 0, 5); Mesh3D.WriteStl(m, big); // 400 mm lang
            w.Open3dPrint(big); Pump();
            Assert.Equal("rot", w.PrintTraffic!.Value.Color);
            w.Find<Button>("print-fix-fit").Press(); Pump();
            Assert.True(w.PrintReport!.Fits); Assert.Equal("gruen", w.PrintTraffic!.Value.Color);
            var t = Path.Combine(root, "t.stl"); var tm = new Mesh(); Mesh3D.AddBox(tm, -1, 1, -1, 1, 0, 6); Mesh3D.AddBox(tm, -4.5, 4.5, -1, 1, 6, 7.5); Mesh3D.WriteStl(tm, t);
            w.Open3dPrint(t); Pump();
            Assert.Equal("gelb", w.PrintTraffic!.Value.Color);
            Assert.NotNull(w.TryFind<Button>("print-fix-orient"));
            w.Find<Button>("print-fix-supports").Press(); Pump();
            Assert.True(w.PrintPrefs.Supports); Assert.Equal("gruen", w.PrintTraffic!.Value.Color);
            // Zahlen: Schätzung mit Euro; doppelter Spulenpreis → doppelte Kosten
            static double Euro(MainWindow w) => double.Parse(w.Find<TextBlock>("print-num-euro").Text!.Replace("ca.", "").Replace("€", "").Trim(), System.Globalization.CultureInfo.CurrentCulture);
            Assert.Contains("€", w.Find<TextBlock>("print-num-euro").Text);
            Assert.Contains("g", w.Find<TextBlock>("print-num-grams").Text);
            var e1 = Euro(w);
            w.Find<TextBox>("print-spool-price").Text = "40"; Pump();
            Assert.Equal(40, w.PrintPrefs.EuroPerKg);
            Assert.Equal(e1 * 2, Euro(w), 1);
            Assert.Throws<ArgumentException>(() => w.SetSpoolPrice(0));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 P10: Download aus dem eingebauten Browser – Übernahme nur mit Lizenz, landet mit Lizenz in der Bibliothek und auf der Platte; Thingiverse ohne Schlüssel sagt, was fehlt")]
    public async Task Modell_uebernahme()
    {
        var (w, _, root) = Ui.Open();
        var dl = Path.Combine(root, "Downloads mit Ümlaut"); Directory.CreateDirectory(dl);
        try
        {
            w.DownloadsOverride = dl; w.Show("3d-druck"); Pump();
            w.Find<Button>("print-search-models").Press(); Pump();
            Assert.NotNull(w.TryFind<StackPanel>("print-search"));
            // Thingiverse ohne Schlüssel: klare Meldung, Schlüsselfeld leer mit Anleitung
            await w.PrintSearch("Thingiverse", "vase"); Pump();
            Assert.Contains("Schlüssel", w.Find<TextBlock>("print-search-msg").Text);
            w.Find<ComboBox>("print-search-source").SelectedItem = "Thingiverse"; Pump();
            Assert.Equal("", w.Find<TextBox>("print-search-key").Text ?? "");
            // eingebauter Browser (im Test ohne Seite), Download landet im Download-Ordner
            w.PrintBrowserOpen("Printables", "vase"); Pump();
            Assert.Contains("Printables", string.Join("|", w.GetLogicalTexts()));
            var stl = Path.Combine(dl, "Väse groß.stl"); var m = new Mesh(); Mesh3D.AddBox(m, 0, 2, 0, 2, 0, 2); Mesh3D.WriteStl(m, stl);
            w.PrintPickupScan(); Pump();
            Assert.Equal(stl, Assert.Single(w.PrintPickupFiles));
            Assert.False(w.Find<Button>("print-pickup-take-0").IsEnabled); // ohne Lizenz kein Übernehmen
            w.PrintPickupTake(stl, "", ""); Pump();
            Assert.Single(w.PrintPickupFiles); Assert.Null(w.PrintFile);
            w.Find<ComboBox>("print-pickup-license-0").SelectedItem = "unbekannt – nur privat"; Pump();
            Assert.True(w.Find<Button>("print-pickup-take-0").IsEnabled);
            w.Find<TextBox>("print-pickup-author-0").Text = "Beispiel-Urheber";
            w.Find<Button>("print-pickup-take-0").Press(); Pump();
            Assert.Empty(w.PrintPickupFiles);
            Assert.EndsWith(".stl", w.PrintFile); Assert.NotEqual(stl, w.PrintFile); Assert.True(File.Exists(w.PrintFile));
            var lic = Directory.GetFiles(Path.Combine(w.Core.DataRoot, "bibliothek3d"), "*", SearchOption.AllDirectories).Select(File.ReadAllText).FirstOrDefault(t => t.Contains("unbekannt – nur privat"));
            Assert.NotNull(lic); Assert.Contains("Beispiel-Urheber", lic);
            Assert.NotNull(w.PrintReport);
        }
        finally { w.DownloadsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 P2: Freigabe von Bambu Studio erscheint im 3D-Druck-Studio (nicht auf „Projekte von GitHub“); ohne Programm klarer Hinweis")]
    public async Task Freigabe_im_studio()
    {
        var (w, l, root) = Ui.Open();
        try
        {
            Directory.CreateDirectory(root);
            var stl = Path.Combine(root, "w.stl"); var m = new Mesh(); Mesh3D.AddBox(m, 0, 2, 0, 2, 0, 2); Mesh3D.WriteStl(m, stl);
            w.SlicerExeOverride = Path.Combine(root, "fehlt", "bambu-studio.exe");
            w.Open3dPrint(stl); Pump();
            await w.PrepareForPrint(); Pump();
            Assert.Contains("Bambu Studio", string.Join("|", w.GetLogicalTexts())); Assert.False(w.PrintPreparing);
            Assert.NotNull(w.TryFind<Button>("print-install-studio"));
            Assert.DoesNotContain(w.GetLogicalTexts(), t => t.Contains("AGPL"));
            w.SlicerExeOverride = null;
            // Bambu Studio als GitHub-Programm (Testpaket), erster Lauf braucht die Freigabe
            var zip = Path.Combine(root, "bs.zip");
            using (var z = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create)) using (var s = new StreamWriter(z.CreateEntry("bambu-studio.exe").Open())) s.Write("MZ unsigniert");
            w.GitHubFetchOverride = _ => Task.FromResult<(GitHubApps.Release, string?)>((new GitHubApps.Release("v2.0", "", [new("Bambu_Studio_win.zip", "https://github.com/bambulab/BambuStudio/releases/download/v2.0/Bambu_Studio_win.zip", new FileInfo(zip).Length, null)]), zip));
            Assert.NotNull(await w.GitHubInstall(new OssRepo("bambulab/BambuStudio", "Slicer", "https://github.com/bambulab/BambuStudio", "https://github.com/bambulab/BambuStudio.git", 10, "AGPL-3.0", "C++", DateTimeOffset.UtcNow), start: false)); Pump();
            if (w.SetupFinishShown) { w.Find<Button>("setup-overlay-done").Press(); Pump(); }
            w.Open3dPrint(stl); Pump();
            await w.PrepareForPrint(); Pump(); await w.GitHubStartCheckTask; Pump();
            w.Show("3d-druck"); Pump();
            Assert.Equal("3d-druck", w.CurrentView);
            Assert.NotNull(w.TryFind<Border>("oss-firststart-card")); // Freigabe hier im Studio
            Assert.Empty(l.Opened); // nichts gestartet
            w.GitHubCancelStart(); Pump();
        }
        finally { w.SlicerExeOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 P2 (echt): Würfel in der Oberfläche mit echtem Bambu Studio vorbereiten – Datei druckfertig, Zahlen genau aus Bambu Studio, Vorlagen für das gewählte Modell")]
    public async Task Echt_vorbereiten_in_der_oberflaeche()
    {
        // echtes Programm: schlägt laut fehl, wenn Bambu Studio fehlt (kein stilles Überspringen)
        var env = Environment.GetEnvironmentVariable("TRENDO_BAMBU_STUDIO");
        var exe = env is { Length: > 0 } ? env : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrendoWerkzeuge", "gh-bambulab-bambustudio", "bambu-studio.exe");
        Assert.True(File.Exists(exe), $"Bambu Studio fehlt ({exe}). In Trendo unter „Programme von GitHub“ bambulab/BambuStudio einrichten oder TRENDO_BAMBU_STUDIO setzen.");
        var (w, _, root) = Ui.Open();
        try
        {
            var dir = Path.Combine(root, "Mein Ördner"); Directory.CreateDirectory(dir);
            var stl = Path.Combine(dir, "Würfel.stl"); var m = new Mesh(); Mesh3D.AddBox(m, 0, 2, 0, 2, 0, 2); Mesh3D.WriteStl(m, stl);
            w.SlicerExeOverride = exe;
            w.SetPrintModel("P1S");
            w.Open3dPrint(stl); Pump();
            await w.PrepareForPrint(); Pump();
            Assert.True(w.PrintFile!.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase), string.Join("|", w.GetLogicalTexts()));
            Assert.Equal("Bambu Lab P1S 0.4 nozzle", w.PrintProfiles!.Machine);
            Assert.InRange(w.PrintSliceInfo!.Grams, 1, 20);
            Assert.Contains("Genau", w.Find<TextBlock>("print-num-hint").Text);
            Assert.Contains("Druckfertig", string.Join("|", w.GetLogicalTexts()));
        }
        finally { w.SlicerExeOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819 P2: Nach „Druckfertig“ macht jede Änderung (Größe, Stützen, Qualität) die alte Druckdatei ungültig – „Drucken“ bereitet neu vor statt die alte zu schicken")]
    public async Task Aenderung_nach_vorbereiten()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            Directory.CreateDirectory(root);
            var stl = Path.Combine(root, "w.stl"); var m = new Mesh(); Mesh3D.AddBox(m, 0, 2, 0, 2, 0, 2); Mesh3D.WriteStl(m, stl);
            var inputs = new List<string>();
            w.SliceOverride = (model, out3mf) => { inputs.Add(model); File.WriteAllBytes(out3mf, [1, 2, 3]); return Task.FromResult(true); };
            w.Open3dPrint(stl); Pump();
            await w.PrepareForPrint(); Pump();
            Assert.EndsWith(".gcode.3mf", w.PrintFile);
            w.PrintScale(50); Pump();
            Assert.Equal(stl, w.PrintFile); // alte Druckdatei gilt nicht mehr
            await w.PrintGo(); Pump();
            Assert.Equal(2, inputs.Count); Assert.All(inputs, i => Assert.Equal(stl, i)); // neu vorbereitet, nie die .gcode.3mf als Eingabe
            w.SetPrintSupports(true); Assert.Equal(stl, w.PrintFile);
            await w.PrepareForPrint(); w.SetPrintQuality(PrintQuality.Fein); Assert.Equal(stl, w.PrintFile);
        }
        finally { w.SliceOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0819: Übergabe an Bambu Connect nur als Link mit Pfad und Namen (kein Cloud-Zugriff aus Trendo)")]
    public void Bambu_connect_link()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var link = w.BambuConnectLink(@"C:\Daten\Mein Teil.gcode.3mf");
            Assert.StartsWith("bambu-connect://import-file?path=", link);
            Assert.Contains("name=Mein%20Teil", link); Assert.Contains("C%3A%5CDaten%5CMein%20Teil.gcode.3mf", link);
        }
        finally { w.Close(); }
    }
}
