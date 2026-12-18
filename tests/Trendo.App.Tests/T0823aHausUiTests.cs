using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MQTTnet;
using MQTTnet.Server;
using Trendo.Core;
using Trendo.Core.Haus;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Geraete;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0823a „Haus &amp; Netz“: Heimautomation, Heizung &amp; Energie, Netzwerk planen – vom Klick bis zur Datei. Kein Test schaltet ein echtes Gerät oder spricht mit dem Heimnetz:
/// Entweder steht ein Ersatz im Speicher bereit oder ein eigener Testserver auf 127.0.0.1. Echtlauf mit Ollama nur mit TRENDO_T0823A_ECHT=&lt;Ordner&gt;.
[Collection("Claude")]
public class T0823aHaus_Ui
{
    const string HS = MainWindow.HeimKey, HZ = MainWindow.HeizungKey, NP = MainWindow.NetzplanKey;

    internal sealed class FakeNetz : IHeimNetz
    {
        public readonly List<string> Aufrufe = [];
        public Task<List<HsZustand>> LesenAsync(HsZiel ziel, string geheim, IReadOnlyList<HsGeraet> geraete, CancellationToken ct) { Aufrufe.Add($"lesen {ziel.Adresse.Host} {geheim}"); return Task.FromResult(new List<HsZustand> { new("light.licht_flur", "on", "Licht Flur", ""), new("sensor.keller", "14.5", "Temperatur Keller", "°C") }); }
        public Task<SysErgebnis> SchaltenAsync(HsZiel ziel, string geheim, HsGeraet geraet, HsBaustein was, CancellationToken ct) { Aufrufe.Add($"schalten {geraet.Entity} {was.Wert} {geheim}"); return Task.FromResult(new SysErgebnis(true, "Gesendet.")); }
    }

    sealed class FixedKi(Func<string, string> reply) : IKiBackend
    {
        public string Name => "Ersatz-KI"; public string BaseUrl => "http://127.0.0.1:9";
        public readonly List<string> Alles = [];
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["ersatz"]);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) { Alles.Add(string.Join("\n", messages.Select(m => m.Content))); return Task.FromResult(reply(messages[^1].Content)); }
    }

    // ===================================================================== Helfer

    static string Plan(string action, JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = action, ["args"] = args }) }.ToJsonString();
    static async Task Until(Func<bool> ok, int ms = 10000, Func<string>? was = null) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok(), was?.Invoke()); }
    static async Task Fertig(MainWindow w) { await Until(() => w.GtLetzterLauf.IsCompleted, 20000); Settle(); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }
    static string Hash(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))).ToLowerInvariant();
    static void Tippe(MainWindow w, string name, string text) { var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle(); t.Text = text; Settle(); w.Find<TextBox>("auftrag-prompt").Focus(); Settle(); }
    static void Waehle(MainWindow w, string name, int i) { w.Find<ComboBox>(name).SelectedIndex = i; Settle(); }

    static ProgramDocument Open(MainWindow w, string key, string tpl = "leer", int level = UserLevel.Erweitert)
    {
        w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(level); w.Show(key); Settle();
        if (w.ProgramActive(key) is null) RealClick(w, w.Find<Button>("prog-tpl-" + tpl)); else { w.ProgramNew(key, tpl); w.Show(key); }
        Settle(); return w.ProgramActive(key)!;
    }

    static string Exportiere(MainWindow w, string key, string name)
    {
        RealClick(w, w.Find<Button>("prog-export-" + name)); Settle();
        Assert.True(w.ProgramMessage(key).StartsWith("Exportiert:", StringComparison.Ordinal), w.ProgramMessage(key));
        var f = w.ProgramMessage(key)["Exportiert: ".Length..].Trim(); Assert.True(File.Exists(f) && new FileInfo(f).Length > 20, name + ": " + f); return f;
    }

    static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000)
    {
        var audits = w.Core.Audit.ReadAll().Count; bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key));
        bool Da() => NoPlan() || w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen";
        w.Find<TextBox>("auftrag-prompt").Text = prompt; Tap(w, "auftrag-pruefen");
        await Until(Da, ms, () => $"Phase {w.AssistLast?.Phase} ({w.AssistLastKey}) – {w.AssistLast?.Message} | KI: {w.AssistLastKiAnswer}");
        Assert.False(NoPlan(), $"kein Plan aus der KI-Antwort: {w.AssistLastKiAnswer}"); return w.AssistLast!.Value.Phase;
    }

    static async Task Behalten(MainWindow w) { Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); }

    /// <summary>Datei über den Menü-/Leistenbefehl einlesen (Dateiauswahl ersetzt); das Original bleibt gleich.</summary>
    static async Task Einlesen(MainWindow w, string key, string cmd, string datei, string meldung)
    {
        var h = Hash(datei); w.PickOverride = _ => Task.FromResult<string[]?>([datei]); Tap(w, "prog-cmd-" + cmd);
        await Until(() => w.ProgramMessage(key).Contains(meldung), was: () => w.ProgramMessage(key)); Settle(); Assert.Equal(h, Hash(datei));
    }

    static List<MenuCmd> Flat(IEnumerable<MenuCmd> items) => [.. items.SelectMany(c => c.Sub is { } s ? Flat(s).Prepend(c) : [c])];
    static void Menue(MainWindow w, string key, string befehl)
    {
        Assert.True(w.ActiveMenuBar() is { IsEffectivelyVisible: true }, key + ": keine sichtbare Menüleiste");
        var l = w.ActiveMenuBar() is { Tag: IEnumerable<MenuTop> m } ? m.SelectMany(t => Flat(t.Items)).Where(c => !c.IsSeparator).ToList() : [];
        var e = l.FirstOrDefault(c => c.Id == "prog-cmd-" + befehl) ?? throw new Xunit.Sdk.XunitException($"{key}: „{befehl}“ fehlt im Menü");
        Assert.True(e.Enabled?.Invoke() ?? true); e.Run!(); Settle();
    }

    // ===================================================================== Heimautomation

    [AvaloniaFact(DisplayName = "T-0823a Heimautomation: Gerät → Ablauf mit Wenn/Und/Dann → Probelauf → YAML-Export lässt sich wieder einlesen, CSV; kaputte YAML ändert nichts")]
    public async Task Heim_klick_bis_datei()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, HS); Tap(w, "prog-first-step"); Tippe(w, "hs-g-name", "Licht Flur");
            Assert.Equal("Licht Flur", Assert.Single(MainWindow.HsBuchVon(d).Geraete).Name);
            Tap(w, "prog-cmd-hs-ablauf"); Tippe(w, "hs-wenn-0-zeit", "21:30"); Tippe(w, "hs-a-name", "Flur am Abend");
            Tap(w, "hs-und-plus-uhrzeit"); Tap(w, "hs-dann-plus-warten"); Tippe(w, "hs-dann-1-minuten", "10"); Tap(w, "hs-dann-plus-schalten"); Waehle(w, "hs-dann-2-wert", 1);
            var a = Assert.Single(MainWindow.HsBuchVon(d).Ablaeufe); Assert.Equal(("Flur am Abend", 1, 1, 3), (a.Name, a.Wenn.Count, a.Und.Count, a.Dann.Count));
            Tippe(w, "hs-wenn-0-zeit", "25:99"); Assert.Equal("21:30", MainWindow.HsBuchVon(d).Ablaeufe[0].Wenn[0].Zeit); Assert.Contains("Uhrzeit", w.ProgramMessage(HS));
            Tap(w, "prog-cmd-hs-probe"); Assert.Contains("1 Start, 2 Aktionen", w.ProgramMessage(HS)); Assert.NotNull(w.TryFind<ProbelaufAchse>("hs-achse"));
            Assert.Contains(w.GetLogicalTexts(), t => t.StartsWith("21:40", StringComparison.Ordinal));
            var yaml = Exportiere(w, HS, "yaml"); Assert.Contains("Flur am Abend", File.ReadAllText(yaml)); Assert.Contains("Licht Flur", File.ReadAllText(Exportiere(w, HS, "csv")));
            await Einlesen(w, HS, "hs-import", yaml, "„Flur am Abend“ gibt es schon"); Assert.Single(MainWindow.HsBuchVon(d).Ablaeufe);
            d = Open(w, HS); await Einlesen(w, HS, "hs-import", yaml, "1 Ablauf übernommen"); a = Assert.Single(MainWindow.HsBuchVon(d).Ablaeufe); Assert.Equal(("Flur am Abend", 3), (a.Name, a.Dann.Count));
            var kaputt = Path.Combine(root, "kaputt.yaml"); File.WriteAllText(kaputt, "- alias: [offen\n  trigger: {"); var vorher = d.Data.ToJsonString();
            w.PickOverride = _ => Task.FromResult<string[]?>([kaputt]); var alt = w.ProgramMessage(HS); Tap(w, "prog-cmd-hs-import"); await Until(() => w.ProgramMessage(HS) != alt); Assert.Equal(vorher, d.Data.ToJsonString());
        }
        finally { w.PickOverride = null; w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0823a Heimautomation Probetag: Alltagswörter für den Zustand passen zur Geräteart (auf, zu, offen, an, aus)")]
    [InlineData("Rollladen Wohnzimmer", "auf", "open")]
    [InlineData("Rollladen Wohnzimmer", "zu", "closed")]
    [InlineData("Haustür", "offen", "on")]
    [InlineData("Haustür", "zu", "off")]
    [InlineData("Heizung Wohnzimmer", "an", "heat")]
    [InlineData("Licht Flur", "aus", "off")]
    [InlineData("Temperatur Wohnzimmer", "21,5", "21.5")]
    public void Heim_ereignis_woerter(string geraet, string wort, string zustand)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, HS, "beispiel"); Tap(w, "prog-cmd-hs-v-2"); var b = MainWindow.HsBuchVon(d); var n = b.Ereignisse.Count;
            Waehle(w, "hs-e-geraet", b.Geraete.FindIndex(g => g.Name == geraet)); w.Find<TextBox>("hs-e-zustand").Text = wort; Tap(w, "hs-e-plus");
            b = MainWindow.HsBuchVon(d); Assert.True(b.Ereignisse.Count == n + 1, w.ProgramMessage(HS)); Assert.Equal(zustand, b.Ereignisse[^1].Zustand);
        }
        finally { w.Close(); }
    }

    static ProgramDocument MitVerbindung(MainWindow w, string adresse = "http://127.0.0.1:8123", string geheim = "geheim-token-1")
    {
        var d = Open(w, HS, "beispiel"); Tap(w, "prog-cmd-hs-v-3"); Tippe(w, "hs-v-adresse", adresse); w.Find<TextBox>("hs-v-geheim").Text = geheim; Settle(); return d;
    }

    [AvaloniaFact(DisplayName = "T-0823a Heimautomation Verbindung: Lesen aktualisiert, Schalten nur nach Vorschau und Ja; Token steht weder im Dokument noch im Export noch im Protokoll und gilt nicht für eine neue Adresse")]
    public async Task Heim_verbindung()
    {
        var (w, _, _) = Ui.Open(); var netz = new FakeNetz(); MainWindow.HeimNetzOverride = netz;
        try
        {
            var d = MitVerbindung(w); Tap(w, "hs-v-lesen"); await Fertig(w);
            Assert.Equal("lesen 127.0.0.1 geheim-token-1", Assert.Single(netz.Aufrufe)); Assert.Contains("1 neues Gerät", w.ProgramMessage(HS)); Assert.Equal("on", MainWindow.HsBuchVon(d).Geraete.First(g => g.Name == "Licht Flur").Zustand);
            Tap(w, "hs-kachel-0"); Tap(w, "hs-g-aus"); Assert.NotNull(w.TryFind<Border>("hs-plan")); Assert.Single(netz.Aufrufe);
            Tap(w, "hs-plan-nein"); Assert.Single(netz.Aufrufe);
            Tap(w, "hs-g-aus"); Tap(w, "hs-plan-ja"); await Fertig(w); Assert.Equal("schalten light.licht_flur aus geheim-token-1", netz.Aufrufe[^1]);
            Assert.DoesNotContain("geheim-token-1", d.Data.ToJsonString()); Assert.DoesNotContain("geheim-token-1", File.ReadAllText(Exportiere(w, HS, "yaml")) + File.ReadAllText(Exportiere(w, HS, "csv"))); Assert.DoesNotContain(w.Core.Audit.ReadAll(), a => a.Detail.Contains("geheim-token-1"));
            Tap(w, "prog-cmd-hs-v-3"); Tippe(w, "hs-v-adresse", "http://127.0.0.1:9999"); Tap(w, "hs-v-lesen"); await Fertig(w); Assert.Equal("lesen 127.0.0.1 ", netz.Aufrufe[^1]);
            Tap(w, "prog-cmd-hs-v-3"); Tippe(w, "hs-v-adresse", "http://beispiel.de"); Assert.Equal("http://127.0.0.1:9999", MainWindow.HsBuchVon(d).Adresse); // unverschlüsselt nur im eigenen Netz
        }
        finally { MainWindow.HeimNetzOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823a Rechte: Kinderprofil liest und schaltet nichts im Haus (Protokoll „rbac.denied“); Heizung und Netzplan sind reine Planung ohne Systemschritt")]
    public void Kind_schaltet_nicht()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root); new UserSettings { Child = true, Name = "Kind" }.Save(root);
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher(), offline: false), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")); w.ProgramBand = true; w.Show(); Settle();
        var netz = new FakeNetz(); MainWindow.HeimNetzOverride = netz;
        try
        {
            var d = Open(w, HS, "beispiel", UserLevel.Einfach); var b = MainWindow.HsBuchVon(d); b.Adresse = "http://127.0.0.1:8123"; foreach (var (k, v) in Heimautomation.Json(b)) d.Data[k] = v?.DeepClone();
            Assert.False(w.HsSchalten(d, b.Geraete[0].Id, new HsBaustein { Art = "schalten", Wert = "ein" })); Assert.Null(w.GtPlan(HS)); Assert.Equal(GeraeteRechte.NurErwachseneSystem, w.ProgramMessage(HS));
            _ = w.HsLesen(d); Assert.Equal(GeraeteRechte.NurErwachseneSystem, w.ProgramMessage(HS)); Assert.Empty(netz.Aufrufe); Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "rbac.denied");
            foreach (var k in new[] { HZ, NP }) { Open(w, k, "beispiel", UserLevel.Einfach); Assert.Null(w.GtPlan(k)); }
            Assert.Empty(netz.Aufrufe);
        }
        finally { MainWindow.HeimNetzOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823a KI-Sperre: Während Claude oder die KI bedient, wird nichts gelesen, geschaltet oder eingelesen; die Person selbst kann es danach")]
    public async Task Ki_sperre()
    {
        var (w, _, root) = Ui.Open(); var netz = new FakeNetz(); MainWindow.HeimNetzOverride = netz; var feld = typeof(MainWindow).GetField("_kiActing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        try
        {
            Assert.True(ClaudeActions.DiskEffect("hs-plan-ja"));
            var d = MitVerbindung(w); var g = MainWindow.HsBuchVon(d).Geraete[0].Id; HsBaustein Aus() => new() { Art = "schalten", Wert = "aus" };
            Assert.True(w.HsSchalten(d, g, Aus())); feld.SetValue(w, 1); await w.GtPlanAusfuehren(HS); await w.HsLesen(d); Assert.False(w.HsSchalten(d, g, Aus())); Assert.Empty(netz.Aufrufe);
            var hz = Open(w, HZ, "beispiel"); var np = Open(w, NP, "beispiel"); var (z1, z2) = (hz.Data.ToJsonString(), np.Data.ToJsonString());
            var csv = Path.Combine(root, "x.csv"); File.WriteAllText(csv, "Jahr;Gradtage\n2022;3100\n"); w.HzImport(hz, csv); File.WriteAllText(csv, "Name;Art\nPC 9;PC\n"); w.NpImport(np, csv); Assert.Equal((z1, z2), (hz.Data.ToJsonString(), np.Data.ToJsonString()));
            feld.SetValue(w, 0); w.NpImport(np, csv); Assert.NotEqual(z2, np.Data.ToJsonString()); await w.GtPlanAusfuehren(HS); Assert.Single(netz.Aufrufe);
        }
        finally { feld.SetValue(w, 0); MainWindow.HeimNetzOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823a Claude-Weg: Claude klickt „Ja, ausführen“ über die echte Brücke – Karte nennt die Wirkung, weder „Nein“ noch „Ja“ schaltet ein Gerät; „Geräte lesen“ lehnt die Brücke ab")]
    public async Task Claude_schaltet_nicht()
    {
        var (w, _, root) = Ui.Open(); var netz = new FakeNetz(); MainWindow.HeimNetzOverride = netz;
        try
        {
            var d = MitVerbindung(w); Assert.True(w.HsSchalten(d, MainWindow.HsBuchVon(d).Geraete[0].Id, new HsBaustein { Art = "schalten", Wert = "aus" })); w.Show(HS); Settle();
            var m = await PlatteE2E.Bridge(w, HS, Path.Combine(root, "claude-hs"));
            await PlatteE2E.Nein(w, m, "hs-plan-ja", "ein Gerät im Haus schalten", Path.Combine(root, "claude-hs"));
            await PlatteE2E.Klick(w, m, "hs-plan-ja", ja: true); Settle(); Assert.Empty(netz.Aufrufe); Assert.NotNull(w.GtPlan(HS));
            var r = await PlatteE2E.Klick(w, m, "hs-v-lesen", ja: true); Settle(); Assert.True(r.Failed, r.Text); Assert.Empty(netz.Aufrufe);
        }
        finally { PlatteE2E.End(); MainWindow.HeimNetzOverride = null; w.Close(); }
    }

    // ===================================================================== Verbindung gegen eigene Testserver (127.0.0.1)

    /// <summary>Kleiner HTTP-Server für eine Anfrage je Verbindung; merkt sich die Anfragen.</summary>
    sealed class MiniHttp : IDisposable
    {
        readonly TcpListener _l = new(IPAddress.Loopback, 0); public readonly List<string> Anfragen = []; public int Port => ((IPEndPoint)_l.LocalEndpoint).Port;
        public MiniHttp(Func<string, (string Status, string Kopf, string Text)> antwort)
        {
            _l.Start();
            _ = Task.Run(async () =>
            {
                while (true)
                {
                    TcpClient c; try { c = await _l.AcceptTcpClientAsync(); } catch (Exception e) when (e is SocketException or ObjectDisposedException or InvalidOperationException) { return; /* Server beendet */ }
                    using (c)
                    {
                        var s = c.GetStream(); var sb = new StringBuilder(); var buf = new byte[8192];
                        while (true) { var n = await s.ReadAsync(buf); if (n == 0) break; sb.Append(Encoding.UTF8.GetString(buf, 0, n)); var t = sb.ToString(); var k = t.IndexOf("\r\n\r\n", StringComparison.Ordinal); if (k < 0) continue; var len = System.Text.RegularExpressions.Regex.Match(t, @"Content-Length: (\d+)"); if (!len.Success || Encoding.UTF8.GetByteCount(t[(k + 4)..]) >= int.Parse(len.Groups[1].Value)) break; }
                        lock (Anfragen) Anfragen.Add(sb.ToString()); var (st, kopf, text) = antwort(sb.ToString()); var b = Encoding.UTF8.GetBytes(text);
                        await s.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {st}\r\nContent-Type: application/json\r\nContent-Length: {b.Length}\r\n{kopf}Connection: close\r\n\r\n")); await s.WriteAsync(b);
                    }
                }
            });
        }
        public void Dispose() => _l.Stop();
    }

    [Fact(DisplayName = "T-0823a HeimNetz HTTP (127.0.0.1): liest /api/states, schaltet über /api/services, 401 mit klarem Satz, Weiterleitung wird nicht gefolgt (Token bleibt hier)")]
    public async Task Netz_http()
    {
        var ct = TestContext.Current.CancellationToken; using var fremd = new MiniHttp(_ => ("200 OK", "", "[]"));
        using var s = new MiniHttp(a => a.Contains("Bearer falsch") ? ("401 Unauthorized", "", "") : a.Contains("Bearer weiter") ? ("302 Found", $"Location: http://127.0.0.1:{fremd.Port}/\r\n", "") : a.StartsWith("GET", StringComparison.Ordinal) ? ("200 OK", "", """[{"entity_id":"light.flur","state":"on","attributes":{"friendly_name":"Licht Flur"}}]""") : ("200 OK", "", "[]"));
        var z = Heimautomation.Ziel(new HsBuch { Verbindung = "ha", Adresse = $"http://127.0.0.1:{s.Port}" }); var n = new HeimNetz(); var g = new HsGeraet { Entity = "light.flur", Name = "Licht Flur" };
        Assert.Equal(new HsZustand("light.flur", "on", "Licht Flur", ""), Assert.Single(await n.LesenAsync(z, "abc", [], ct)));
        Assert.True((await n.SchaltenAsync(z, "abc", g, new HsBaustein { Art = "schalten", Entity = "light.flur", Wert = "aus" }, ct)).Ok); Assert.StartsWith("POST /api/services/light/turn_off", s.Anfragen[^1]); Assert.EndsWith("""{"entity_id":"light.flur"}""", s.Anfragen[^1]);
        Assert.Contains("lehnt", (await Assert.ThrowsAsync<InvalidOperationException>(() => n.LesenAsync(z, "falsch", [], ct))).Message);
        Assert.Contains("leitet weiter", (await Assert.ThrowsAsync<InvalidOperationException>(() => n.LesenAsync(z, "weiter", [], ct))).Message); Assert.Empty(fremd.Anfragen);
        await Assert.ThrowsAsync<InvalidOperationException>(() => n.LesenAsync(z, "a\r\nX: y", [], ct));
    }

    [Fact(DisplayName = "T-0823a HeimNetz MQTT (Broker im Test, 127.0.0.1): liest den gemerkten Wert des Themas und sendet ON an das Schalt-Thema")]
    public async Task Netz_mqtt()
    {
        var ct = TestContext.Current.CancellationToken; var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop(); var f = new MqttServerFactory();
        using var server = f.CreateMqttServer(new MqttServerOptionsBuilder().WithDefaultEndpoint().WithDefaultEndpointBoundIPAddress(IPAddress.Loopback).WithDefaultEndpointBoundIPV6Address(IPAddress.None).WithDefaultEndpointPort(port).Build());
        var gesendet = new List<string>(); server.InterceptingPublishAsync += e => { lock (gesendet) gesendet.Add(e.ApplicationMessage.Topic + "=" + e.ApplicationMessage.ConvertPayloadToString()); return Task.CompletedTask; };
        await server.StartAsync();
        try
        {
            await server.InjectApplicationMessage(new InjectedMqttApplicationMessage(new MqttApplicationMessageBuilder().WithTopic("flur/licht").WithPayload("ON").WithRetainFlag().Build()) { SenderClientId = "test" }, ct);
            var g = new HsGeraet { Entity = "light.flur", Name = "Licht Flur", ThemaLesen = "flur/licht", ThemaSchalten = "flur/licht/set" }; var z = Heimautomation.Ziel(new HsBuch { Verbindung = "mqtt", Adresse = $"127.0.0.1:{port}" }); var n = new HeimNetz();
            Assert.Equal("on", Assert.Single(await n.LesenAsync(z, "", [g], ct)).Zustand);
            Assert.True((await n.SchaltenAsync(z, "", g, new HsBaustein { Art = "schalten", Entity = g.Entity, Wert = "ein" }, ct)).Ok); Assert.Contains("flur/licht/set=ON", gesendet);
        }
        finally { await server.StopAsync(); }
    }

    // ===================================================================== Heizung & Energie

    [AvaloniaFact(DisplayName = "T-0823a Heizung: Raum mit Wand und Fenster → Heizlast; Zähler mit Ständen aus CSV, Gradtage aus CSV; Export PDF und CSV; falsche Eingabe ändert nichts")]
    public async Task Heizung_klick_bis_datei()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, HZ); Tap(w, "prog-first-step"); Tippe(w, "hz-aussen", "-10"); Tippe(w, "hz-r-flaeche", "20"); Tap(w, "hz-t-wand"); Tippe(w, "hz-t-flaeche-0", "12"); Tippe(w, "hz-t-u-0", "1,0"); Tap(w, "hz-t-fenster"); Tippe(w, "hz-t-flaeche-1", "3"); Tippe(w, "hz-t-u-1", "2,0");
            var b = MainWindow.HzBuchVon(d); var last = Assert.Single(Heizung.Lasten(b)); Assert.Equal(20, b.Raeume[0].Flaeche); Assert.InRange(last.Transmission, (12 * 1.0 + 3 * 2.0) * 30 - 1, (12 * 1.0 + 3 * 2.0 + 15 * 0.1) * 30 + 1);
            Tippe(w, "hz-r-flaeche", "viel"); Assert.Equal(20, MainWindow.HzBuchVon(d).Raeume[0].Flaeche); Assert.Contains("Fläche", w.ProgramMessage(HZ)); Assert.Contains("Zahl", w.ProgramMessage(HZ)); // die Hülle kürzt Fehlertexte am Doppelpunkt
            Tap(w, "prog-cmd-hz-zaehler"); var csv = Path.Combine(root, "Stände Ü.csv"); File.WriteAllText(csv, "Datum;Stand\r\n01.01.2024;1000\r\n01.01.2025;3000,5\r\n", new UTF8Encoding(true));
            await Einlesen(w, HZ, "hz-import", csv, "2 Zählerstände übernommen"); Assert.Equal(3000.5, MainWindow.HzBuchVon(d).Zaehler[0].Staende[^1].Stand);
            var gt = Path.Combine(root, "gradtage.csv"); File.WriteAllText(gt, "Jahr;Gradtage\r\n2023;3200\r\n2024;3000\r\n"); await Einlesen(w, HZ, "hz-import", gt, "Gradtage für 2 Jahre übernommen");
            Assert.True(PdfView.PageCount(Exportiere(w, HZ, "pdf")) >= 1); Assert.Contains("3000,5", File.ReadAllText(Exportiere(w, HZ, "staende"))); Assert.Contains("Raum 1", File.ReadAllText(Exportiere(w, HZ, "raeume")));
        }
        finally { w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823a Heizung: jede Ansicht des Beispiels zeigt Ergebnis und Quelle; Heizart und Maßnahme anlegen")]
    public void Heizung_ansichten()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, HZ, "beispiel"); Assert.NotNull(w.TryFind<Control>("hz-detail"));
            Tap(w, "prog-cmd-hz-v-1"); Assert.NotNull(w.TryFind<Control>("hz-diagramm")); Tap(w, "prog-cmd-hz-v-2"); Assert.NotNull(w.TryFind<Control>("hz-vergleich"));
            var n = MainWindow.HzBuchVon(d).Heizarten.Count; Tap(w, "prog-cmd-hz-heizart"); Assert.Equal(n + 1, MainWindow.HzBuchVon(d).Heizarten.Count);
            Tap(w, "prog-cmd-hz-v-3"); Assert.NotNull(w.TryFind<Control>("hz-wirkung")); n = MainWindow.HzBuchVon(d).Massnahmen.Count; Tap(w, "prog-cmd-hz-massnahme"); Assert.Equal(n + 1, MainWindow.HzBuchVon(d).Massnahmen.Count);
            Tap(w, "prog-cmd-hz-v-4"); Assert.Contains("BAnz", string.Join(" ", w.GetLogicalTexts()));
        }
        finally { w.Close(); }
    }

    // ===================================================================== Netzwerk planen

    [AvaloniaFact(DisplayName = "T-0823a Netzplan: Router und Switch setzen → im Plan mit der Maus verbinden und verschieben → doppelte Adresse wird gemeldet → Import CSV → PDF, SVG, CSV")]
    public async Task Netzplan_klick_bis_datei()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, NP); Tap(w, "prog-first-step"); Tap(w, "prog-cmd-np-neu-switch"); var b = MainWindow.NpBuchVon(d); Assert.Equal(2, b.Geraete.Count);
            Point Mitte(int i) { var c = w.Find<NetzplanCanvas>("np-plan"); var g = MainWindow.NpBuchVon(d).Geraete[i]; return c.TranslatePoint(c.AufSchirm(g.X + Netzplan.B / 2.0, g.Y + 20), w)!.Value; }
            Tap(w, "prog-cmd-np-verbinden"); var p = Mitte(0); w.MouseMove(p); w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); Settle();
            Assert.True(MainWindow.NpBuchVon(d).Kabel.Count == 1, w.ProgramMessage(NP));
            var x = MainWindow.NpBuchVon(d).Geraete[1].X; p = Mitte(1); w.MouseDown(p, MouseButton.Left); w.MouseMove(p + new Vector(60, 30)); w.MouseMove(p + new Vector(90, 40)); w.MouseUp(p + new Vector(90, 40), MouseButton.Left); Settle(); Assert.True(MainWindow.NpBuchVon(d).Geraete[1].X > x);
            Tap(w, "prog-cmd-np-netz"); Assert.Single(MainWindow.NpBuchVon(d).Netze);
            Tap(w, "prog-cmd-np-v-0"); w.NpKlick(d, b.Geraete[0].Id); w.Show(NP); Settle(); Tippe(w, "np-g-ip", "192.168.10.5"); w.NpKlick(d, b.Geraete[1].Id); w.Show(NP); Settle(); Tippe(w, "np-g-ip", "192.168.10.5");
            Tap(w, "prog-cmd-np-pruefen"); Assert.Contains("1 Fehler", w.ProgramMessage(NP)); Assert.Contains("192.168.10.5", string.Join(" ", Netzplan.Pruefen(MainWindow.NpBuchVon(d)).Where(f => f.Fehler).Select(f => f.Text)));
            var csv = Path.Combine(root, "Geräte Ü.csv"); File.WriteAllText(csv, "Name;Art;Ort;IPv4\r\nKamera Hof;Kamera;Hof;192.168.10.50\r\n", new UTF8Encoding(true)); await Einlesen(w, NP, "np-import", csv, "1 Gerät übernommen"); Assert.Equal(3, MainWindow.NpBuchVon(d).Geraete.Count);
            Assert.True(PdfView.PageCount(Exportiere(w, NP, "pdf")) >= 1); System.Xml.Linq.XDocument.Load(Exportiere(w, NP, "svg")); Assert.Contains("Kamera Hof", File.ReadAllText(Exportiere(w, NP, "geraete"))); Assert.Contains("Cat 6A", File.ReadAllText(Exportiere(w, NP, "material")));
        }
        finally { w.PickOverride = null; w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0823a Netzplan: Meldung nach dem Einsetzen passt zu jeder Geräteart (kein falsches „ihn“ oder „es“)")]
    [InlineData("Kamera")]
    [InlineData("Telefon")]
    [InlineData("Router")]
    public void Netzplan_meldung(string art)
    {
        var (w, _, _) = Ui.Open();
        try { var d = Open(w, NP); w.NpNeu(d, art); Assert.DoesNotContain(" ihn ", w.ProgramMessage(NP)); Assert.DoesNotContain(" es ", w.ProgramMessage(NP)); Assert.StartsWith(art + " hinzugefügt.", w.ProgramMessage(NP)); }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823a Netzplan Rechner: 192.168.50.0/24 in /26 zeigt vier Teile, IPv6 geht ebenso, ungültiges Netz ändert nichts; „nach Bedarf“ landet im Adressplan")]
    public void Netzplan_rechner()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, NP, "beispiel"); var n = MainWindow.NpBuchVon(d).Netze.Count; Tap(w, "prog-cmd-np-v-2"); Tippe(w, "np-r-netz", "192.168.50.0/24"); Tippe(w, "np-r-praefix", "26"); var t = string.Join(" ", w.GetLogicalTexts()); Assert.Contains("192.168.50.192/26", t);
            Tippe(w, "np-r-netz", "fd00:1::/62"); Tippe(w, "np-r-praefix", "64"); Assert.Contains("fd00:1:0:3::/64", string.Join(" ", w.GetLogicalTexts()));
            Tippe(w, "np-r-netz", "300.1.1.0/24"); Assert.Equal("300.1.1.0/24", w.Find<TextBox>("np-r-netz").Text); Assert.Contains("fd00:1:0:3::/64", string.Join(" ", w.GetLogicalTexts())); Assert.Equal(n, MainWindow.NpBuchVon(d).Netze.Count); // T-0830d: Abgelehntes bleibt zum Verbessern im Feld, die Rechnung bleibt beim letzten gültigen Netz
            Tippe(w, "np-r-netz", "192.168.50.0/24"); Tippe(w, "np-r-bedarf", "Büro 50; Gäste 25"); Tap(w, "np-r-uebernehmen"); Assert.Equal(["192.168.50.0/26", "192.168.50.64/27"], MainWindow.NpBuchVon(d).Netze.Skip(n).Select(x => x.Cidr));
        }
        finally { w.Close(); }
    }

    // ===================================================================== Menü ohne Knopfleiste

    [AvaloniaFact(DisplayName = "T-0823a Menü: Knopfleiste aus – Hauptaktion je Studio läuft über die Menüleiste (Probelauf, Raum hinzufügen, Plan prüfen)")]
    public void Menue_ohne_leiste()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); w.Width = 1600; w.Height = 1100;
        try
        {
            ProgramDocument Auf(string k) { w.Show(k); Settle(); RealClick(w, w.Find<Button>("prog-tpl-beispiel")); Settle(); Assert.False(w.ActivePageRoot!.GetLogicalDescendants().OfType<Control>().FirstOrDefault(c => c.Name == "prog-ribbon") is { IsEffectivelyVisible: true }); return w.ProgramActive(k)!; }
            Auf(HS); Menue(w, HS, "hs-probe"); Assert.Contains("Probelauf fertig", w.ProgramMessage(HS)); Assert.NotNull(w.TryFind<ProbelaufAchse>("hs-achse"));
            var hz = Auf(HZ); Menue(w, HZ, "hz-raum"); Assert.Equal(7, MainWindow.HzBuchVon(hz).Raeume.Count); Assert.Equal("Maßnahmen", w.Find<Button>("prog-next").Content); // fertig erfasst: vergleichen statt immer neue Maßnahmen anlegen
            Auf(NP); Menue(w, NP, "np-pruefen"); Assert.Contains("Keine Konflikte", w.ProgramMessage(NP));
        }
        finally { w.Close(); }
    }

    // ===================================================================== KI-Fachaktionen

    [AvaloniaTheory(DisplayName = "T-0823a KI: Vorschau ändert nichts, „Ja, behalten“ ist ein Rückgängig-Schritt, Rückgängig stellt alles her; die KI sieht keine privaten Namen und Adressen; unsinnige Antwort ändert nichts")]
    [InlineData(HS)]
    [InlineData(HZ)]
    [InlineData(NP)]
    public async Task Ki_aktion(string key)
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var (frage, gut, schlecht, privat) = key switch
        {
            HS => ("Leg einen Ablauf an: um 22:00 Uhr Licht Flur aus", Plan("ablauf.anlegen", new() { ["ausloeser"] = "zeit", ["wert"] = "22:00", ["dann_geraet"] = "Licht Flur", ["aktion"] = "aus" }), Plan("ablauf.anlegen", new() { ["ausloeser"] = "zeit", ["wert"] = "22:00", ["dann_geraet"] = "Raumschiff", ["aktion"] = "aus" }), "Kaffeemaschine"),
            HZ => ("Leg einen Raum an: Büro mit 14 m² und 2 m² Fenster", Plan("raum.anlegen", new() { ["name"] = "Büro", ["flaeche"] = "14", ["fenster"] = "2" }), Plan("raum.anlegen", new() { ["name"] = "Büro", ["flaeche"] = "-5" }), "43760"),
            _ => ("Setz vier Kameras in den Plan und schließ sie an", Plan("geraete.anlegen", new() { ["art"] = "Kamera", ["anzahl"] = "4", ["verbinden"] = "ja" }), Plan("geraete.anlegen", new() { ["art"] = "Kamera", ["anzahl"] = "999" }), "192.168.10.31"),
        };
        var antwort = gut; var ki = new FixedKi(_ => antwort);
        try
        {
            w.KiBackendsOverride = () => [ki]; var d = Open(w, key, "beispiel"); var vorher = d.Data.ToJsonString(); var hist = d.History.Count; Assert.Contains(privat, vorher); var anzahl = key == NP ? MainWindow.NpBuchVon(d).Geraete.Count : 0;
            Assert.Equal("vorschau", await Ask(w, key, frage)); Assert.Equal(vorher, d.Data.ToJsonString()); Assert.DoesNotContain(ki.Alles, t => t.Contains(privat));
            await Behalten(w); Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message); Assert.Equal(hist + 1, d.History.Count);
            if (key == HS) Assert.False(MainWindow.HsBuchVon(d).Ablaeufe[^1].Aktiv); else if (key == HZ) Assert.Equal("Büro", MainWindow.HzBuchVon(d).Raeume[^1].Name); else Assert.Equal(anzahl + 4, MainWindow.NpBuchVon(d).Geraete.Count);
            Tap(w, "assist-undo"); Assert.Equal(vorher, w.ProgramActive(key)!.Data.ToJsonString());
            antwort = schlecht; if (await Ask(w, key, frage + " bitte") == "vorschau") { await Behalten(w); Assert.Equal("fehler", w.AssistLast!.Value.Phase); }
            Assert.Equal(vorher, w.ProgramActive(key)!.Data.ToJsonString());
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823a ECHT: lokale KI (Ollama) in allen drei Studios – nur mit TRENDO_T0823A_ECHT")]
    public async Task Real_local_ki()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0823A_ECHT") is not { Length: > 0 } ordner) { Assert.Skip("Echtlauf nur mit TRENDO_T0823A_ECHT=<Ordner> (braucht Ollama mit Modell)."); return; }
        Directory.CreateDirectory(ordner); var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; var log = new StringBuilder(); void L(string s) => log.AppendLine(s);
        async Task Lauf(string key, string titel, string prompt, Func<ProgramDocument, string> pruefe)
        {
            var d = Open(w, key, "beispiel"); L(""); L($"## {titel}"); L($"- Auftrag: {prompt}"); var vorher = d.Data.ToJsonString(); var hist = d.History.Count; var sw = System.Diagnostics.Stopwatch.StartNew(); var ph = await Ask(w, key, prompt, 900_000);
            L($"- Phase ({sw.Elapsed.TotalSeconds:F0} s): {ph} – {w.AssistLast?.Message}"); L($"- KI-Antwort (roh): `{(w.AssistLastKiAnswer ?? "").Replace("`", "'").ReplaceLineEndings(" ")}`"); Assert.Equal("vorschau", ph); Assert.Equal(vorher, d.Data.ToJsonString());
            await Behalten(w); L($"- Nach „Ja, behalten“: {w.AssistLast!.Value.Phase} – {w.ProgramMessage(key)}"); Assert.Equal("fertig", w.AssistLast!.Value.Phase); Assert.Equal(hist + 1, d.History.Count); L("- Ergebnis: " + pruefe(d));
            Tap(w, "assist-undo"); var zurueck = vorher == w.ProgramActive(key)!.Data.ToJsonString(); L($"- Rückgängig: Dokument wie vorher = {zurueck}"); Assert.True(zurueck);
        }
        try
        {
            w.KiBackendsOverride = () => [new OllamaBackend()]; Ui.UseRealModels(w); _ = w.InstalledModels; if (Environment.GetEnvironmentVariable("TRENDO_ASSIST_MODELL") is { Length: > 0 } own) KiModel.Select(w.Core.DataRoot, own, w.Core.Audit);
            L("# T-0823a ECHT: Haus & Netz"); L(""); L($"Datum: {DateTimeOffset.Now:yyyy-MM-dd HH:mm zzz}"); L($"Ollama auf diesem PC, Modell: {w.KiModelChoice.Model}. Bedienung über die Oberfläche (headless), Vorlage „Beispiel“. Kein Gerät beteiligt, Claude nicht beteiligt.");
            await Lauf(HS, "Heimautomation: ablauf.anlegen", "Leg einen Ablauf an: um 22:00 Uhr Licht Flur ausschalten", d => { var b = MainWindow.HsBuchVon(d); var a = b.Ablaeufe[^1]; Assert.Equal("22:00", a.Wenn[0].Zeit); Assert.Equal(("light.licht_flur", "aus", false), (a.Dann[0].Entity, a.Dann[0].Wert, a.Aktiv)); return $"„{a.Name}“: {Heimautomation.Satz(b, a.Wenn[0], "wenn")} → {Heimautomation.Satz(b, a.Dann[0], "dann")}, ausgeschaltet"; });
            await Lauf(HZ, "Heizung & Energie: raum.anlegen", "Leg einen Raum an: Büro mit 14 m² Fläche, 10 m² Außenwand und 2 m² Fenster", d => { var b = MainWindow.HzBuchVon(d); var r = b.Raeume[^1]; Assert.Equal(14, r.Flaeche); Assert.Equal([10.0, 2.0], r.Bauteile.Select(t => t.Flaeche).OrderDescending()); return $"„{r.Name}“ {r.Flaeche} m², Heizlast {Heizung.Last(b, r).Summe:F0} W"; });
            await Lauf(NP, "Netzwerk planen: geraete.anlegen", "Setz vier Kameras in den Plan und schließ sie an", d => { var b = MainWindow.NpBuchVon(d); var l = b.Geraete.TakeLast(4).ToList(); Assert.All(l, g => Assert.Equal("Kamera", g.Art)); Assert.All(l, g => Assert.Contains(b.Kabel, k => k.Nach == g.Id || k.Von == g.Id)); return $"{l.Count} Kameras, angeschlossen: {string.Join(", ", l.Select(g => g.Name))}"; });
            L(""); L("Ergebnis: bestanden.");
        }
        catch (Exception ex) { L(""); L("FEHLER: " + ex.Message); throw; }
        finally { File.WriteAllText(Path.Combine(ordner, "echtlauf-lokale-ki.md"), log.ToString().Replace(Environment.UserName, "<user>").Replace(Environment.MachineName, "<pc>"), new UTF8Encoding(false)); MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.VramOverride = null; w.InstalledModelsOverride = null; w.Close(); }
    }
}
