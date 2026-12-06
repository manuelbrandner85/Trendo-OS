using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Geraete;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0821b „Geräte &amp; Verbindung“: Bluetooth (STUDIO-BLUETOOTH-01), Drucker &amp; Scanner (STUDIO-PRINTSCAN-01), Fernzugriff (STUDIO-REMOTE-01) als Programme der Hülle –
/// vom Klick bis zur Datei. Das echte System ist durch Test-Ersatz ersetzt: Kein Test koppelt, druckt, scannt oder verbindet wirklich. Jeder Eingriff zeigt erst eine Vorschau;
/// erst „Ja, ausführen“ ruft den Ersatz auf, „Nein“ ändert nichts. Kinderprofile werden abgelehnt (Protokoll „rbac.denied“). KI-Fachaktionen mit Vorschau, „Ja, behalten“,
/// Rückgängig; Echtlauf mit Ollama nur mit TRENDO_T0821B_ECHT=&lt;Ordner&gt; (liest dabei das echte System nur – über einen Nur-lesen-Ersatz, der jeden Eingriff ablehnt).
[Collection("Claude")]
public class T0821bGeraete_Ui
{
    const string BK = MainWindow.BluetoothKey, DK = MainWindow.DruckScanKey, FK = MainWindow.FernKey;
    const string Kopfhoerer = "Bluetooth#Bluetooth00:1a:7d:da:71:13-a4:c1:38:00:11:22", Lautsprecher = "Bluetooth#Bluetooth00:1a:7d:da:71:13-5c:f3:70:99:aa:bb";

    // ===================================================================== Test-Ersatz für das System

    internal sealed class FakeBt : IBluetoothSystem
    {
        public readonly List<string> Aufrufe = [];
        public bool GekoppeltLautsprecher;
        public Task<BtLesung> LesenAsync(bool suchen, CancellationToken ct = default)
        {
            Aufrufe.Add(suchen ? "suchen" : "lesen");
            var l = new List<BtGeraet> { new() { Id = Kopfhoerer, Name = "Kopfhörer Beispiel", Art = "Kopfhörer", Funk = "Classic", Gekoppelt = true, Verbunden = true, Akku = 64 } };
            if (suchen || GekoppeltLautsprecher) l.Add(new() { Id = Lautsprecher, Name = "Lautsprecher Beispiel", Art = "Lautsprecher", Funk = "Classic", Gekoppelt = GekoppeltLautsprecher, Signal = -58 });
            return Task.FromResult(new BtLesung(l, "an", "läuft", []));
        }
        public Task<SysErgebnis> KoppelnAsync(string id, CancellationToken ct = default) { Aufrufe.Add("koppeln " + id); GekoppeltLautsprecher = true; return Task.FromResult(new SysErgebnis(true, "Gekoppelt.")); }
        public Task<SysErgebnis> EntkoppelnAsync(string id, CancellationToken ct = default) { Aufrufe.Add("entkoppeln " + id); return Task.FromResult(new SysErgebnis(true, "Entkoppelt.")); }
    }

    const string DruckAusgabe = """
        {"art":"drucker","name":"Tintenstrahl Büro","treiber":"Microsoft IPP Class Driver","port":"WSD-1","standard":true,"offline":false,"status":3,"fehler":0,"netz":true,"frei":false,"jobs":[{"id":12,"doc":"Rechnung.pdf","zustand":"Error","bits":2,"seiten":2,"bytes":184000,"zeit":"2026-12-06T09:00:00+01:00"}]}
        {"art":"drucker","name":"Laser Flur","treiber":"PCL6","port":"IP_192.168.0.40","standard":false,"offline":true,"status":7,"fehler":9,"netz":true,"frei":false,"jobs":[]}
        {"art":"modus","windows":false}
        {"art":"scanner","id":"{6BDD1FC6-810F-11D0-BEC7-08002BE2092F}\\0001","name":"Flachbett"}
        """;

    internal sealed class FakeDruck : IDruckSystem
    {
        public readonly List<string> Aufrufe = [];
        public Task<DsLesung> LesenAsync(CancellationToken ct = default) { Aufrufe.Add("lesen"); return Task.FromResult(WindowsDruckSystem.Auswerten(DruckAusgabe)); }
        public Task<SysErgebnis> StandardSetzenAsync(string drucker, CancellationToken ct = default) { Aufrufe.Add("standard " + drucker); return Task.FromResult(new SysErgebnis(true, "Standard gesetzt.")); }
        public Task<SysErgebnis> TestseiteAsync(string drucker, CancellationToken ct = default) { Aufrufe.Add("testseite " + drucker); return Task.FromResult(new SysErgebnis(true, "Testseite gesendet.")); }
        public Task<SysErgebnis> AuftragAbbrechenAsync(string drucker, int auftrag, CancellationToken ct = default) { Aufrufe.Add($"abbrechen {drucker} {auftrag}"); return Task.FromResult(new SysErgebnis(true, "Abgebrochen.")); }
        public Task<SysErgebnis> ScannenAsync(string scannerId, int dpi, string farbe, string zielPng, CancellationToken ct = default)
        {
            Aufrufe.Add($"scannen {dpi} {farbe}");
            File.WriteAllBytes(zielPng, PngCodec.Encode(DocScan.TestPhoto(600, 450, [(130, 45), (465, 75), (505, 410), (85, 380)])));
            return Task.FromResult(new SysErgebnis(true, "Seite gescannt."));
        }
    }

    internal sealed class FakeFern : IFernSystem
    {
        public readonly List<FzStart> Starts = [];
        public readonly List<string> Tests = [];
        public bool OhneSsh;
        public Task<FzEigenerPc> EigenerPcAsync(CancellationToken ct = default) => Task.FromResult(new FzEigenerPc { Zeit = GeraeteZeit.JetztIso(), Edition = "Core", RdpMoeglich = false, RdpAn = null, Adressen = ["192.168.178.20"] });
        public Task<FzTest> TestenAsync(string host, int port, CancellationToken ct = default) { Tests.Add($"{host}:{port}"); return Task.FromResult(new FzTest(true, $"{host}:{port} antwortet (12 ms).", 12)); }
        public SysErgebnis Starten(FzStart start) { Starts.Add(start); return new SysErgebnis(true, "Gestartet."); }
        public string? Client(string art) => art == "ssh" ? (OhneSsh ? null : @"C:\Windows\System32\OpenSSH\ssh.exe") : @"C:\Windows\System32\mstsc.exe";
    }

    /// <summary>Echtlauf: echtes System, aber nur lesen – jeder Eingriff wird abgelehnt, bevor er Windows erreicht.</summary>
    sealed class NurLesenBt(IBluetoothSystem echt) : IBluetoothSystem
    {
        public Task<BtLesung> LesenAsync(bool suchen, CancellationToken ct = default) => echt.LesenAsync(false, ct);
        public Task<SysErgebnis> KoppelnAsync(string id, CancellationToken ct = default) => throw new InvalidOperationException("Echtlauf: nur lesen.");
        public Task<SysErgebnis> EntkoppelnAsync(string id, CancellationToken ct = default) => throw new InvalidOperationException("Echtlauf: nur lesen.");
    }
    sealed class NurLesenDruck(IDruckSystem echt) : IDruckSystem
    {
        public Task<DsLesung> LesenAsync(CancellationToken ct = default) => echt.LesenAsync(ct);
        public Task<SysErgebnis> StandardSetzenAsync(string drucker, CancellationToken ct = default) => throw new InvalidOperationException("Echtlauf: nur lesen.");
        public Task<SysErgebnis> TestseiteAsync(string drucker, CancellationToken ct = default) => throw new InvalidOperationException("Echtlauf: nur lesen.");
        public Task<SysErgebnis> AuftragAbbrechenAsync(string drucker, int auftrag, CancellationToken ct = default) => throw new InvalidOperationException("Echtlauf: nur lesen.");
        public Task<SysErgebnis> ScannenAsync(string scannerId, int dpi, string farbe, string zielPng, CancellationToken ct = default) => throw new InvalidOperationException("Echtlauf: nur lesen.");
    }
    sealed class NurLesenFern(IFernSystem echt) : IFernSystem
    {
        public Task<FzEigenerPc> EigenerPcAsync(CancellationToken ct = default) => echt.EigenerPcAsync(ct);
        public Task<FzTest> TestenAsync(string host, int port, CancellationToken ct = default) => throw new InvalidOperationException("Echtlauf: keine Verbindungsprobe.");
        public SysErgebnis Starten(FzStart start) => throw new InvalidOperationException("Echtlauf: nichts starten.");
        public string? Client(string art) => echt.Client(art);
    }

    sealed class FixedKi(Func<string, string> reply) : IKiBackend
    {
        public string Name => "Ersatz-KI"; public string BaseUrl => "http://127.0.0.1:9";
        public readonly List<string> Systems = [];
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["ersatz"]);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) { Systems.Add(messages[0].Content); return Task.FromResult(reply(messages[^1].Content)); }
    }

    // ===================================================================== Helfer

    static void Zuruecksetzen() { MainWindow.BluetoothSystemOverride = null; MainWindow.DruckSystemOverride = null; MainWindow.FernSystemOverride = null; }
    static string Plan(string action, JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = action, ["args"] = args }) }.ToJsonString();
    static async Task Until(Func<bool> ok, int ms = 10000) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok()); }
    static async Task Fertig(MainWindow w) { await Until(() => w.GtLetzterLauf.IsCompleted); Settle(); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }
    static string Hash(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))).ToLowerInvariant();

    static void Tippe(MainWindow w, string name, string text)
    {
        var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle();
        t.Text = text; Settle();
        w.Find<TextBox>("auftrag-prompt").Focus(); Settle();
    }

    static ProgramDocument Open(MainWindow w, string key, string tpl = "leer", int level = UserLevel.Erweitert)
    {
        w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(level);
        w.Show(key); Settle();
        if (w.ProgramActive(key) is null) RealClick(w, w.Find<Button>("prog-tpl-" + tpl));
        else { w.ProgramNew(key, tpl); w.Show(key); } // schon ein Dokument offen: neues wie mit Strg+N
        Settle();
        return w.ProgramActive(key)!;
    }

    static string Exportiere(MainWindow w, string key, string name)
    {
        RealClick(w, w.Find<Button>("prog-export-" + name)); Settle();
        Assert.True(w.ProgramMessage(key).StartsWith("Exportiert:", StringComparison.Ordinal), w.ProgramMessage(key));
        var file = w.ProgramMessage(key)["Exportiert: ".Length..].Trim();
        Assert.True(File.Exists(file) && new FileInfo(file).Length > 20, name + ": " + file);
        return file;
    }

    static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000)
    {
        var audits = w.Core.Audit.ReadAll().Count;
        bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key));
        w.Find<TextBox>("auftrag-prompt").Text = prompt;
        Tap(w, "auftrag-pruefen");
        for (var i = 0; i < ms / 20 && !(NoPlan() || w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen"); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.True(NoPlan() || w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen", $"Phase {w.AssistLast?.Phase} ({w.AssistLastKey}) – {w.AssistLast?.Message} | {string.Join(" | ", w.AssistLog)} | KI: {w.AssistLastKiAnswer} | {string.Join(" / ", w.GetLogicalTexts().Where(x => x.Contains('?')).Take(2))} | Protokoll: {string.Join(" / ", w.Core.Audit.ReadAll().Where(a => a.Action.StartsWith("assist") || a.Action.StartsWith("ki")).Select(a => a.Action + " " + a.Detail))} | Läufe: {w.AssistLog.Count}");
        Assert.False(NoPlan(), $"kein Plan aus der KI-Antwort: {w.AssistLastKiAnswer}");
        return w.AssistLast!.Value.Phase;
    }

    // ===================================================================== Bluetooth

    [AvaloniaFact(DisplayName = "T-0821b Bluetooth: erster Schritt liest Geräte → suchen → Lautsprecher koppeln: Vorschau ändert nichts, „Nein“ ruft nichts auf, „Ja“ koppelt (Ersatz) → Fehlersuche → CSV/JSON → Import aus Windows-CSV")]
    public async Task Bluetooth_klick_bis_datei()
    {
        var (w, _, root) = Ui.Open(); var bt = new FakeBt(); MainWindow.BluetoothSystemOverride = bt;
        try
        {
            var d = Open(w, BK);
            Assert.NotNull(w.TryFind<Button>("prog-first-step"));
            Tap(w, "prog-first-step"); await Fertig(w);
            Assert.Equal(["lesen"], bt.Aufrufe);
            var g = Assert.Single(MainWindow.BtBuchVon(d).Geraete);
            Assert.Equal(("Kopfhörer", (int?)64, true), (g.Art, g.Akku, g.Verbunden));
            Assert.Contains("1 Gerät gemeldet", w.ProgramMessage(BK));
            Tap(w, "prog-cmd-bt-suchen"); await Fertig(w);
            Assert.Equal(2, MainWindow.BtBuchVon(d).Geraete.Count);
            // eigener Name bleibt Trendo-Sache
            Tap(w, "bt-item-0"); Tippe(w, "bt-f-name", "Kopfhörer Büro");
            Assert.Equal("Kopfhörer Büro", MainWindow.BtBuchVon(d).Geraete[0].EigenerName);
            // Koppeln: Vorschau → Nein → Vorschau → Ja
            Tap(w, "bt-item-1");
            var vorher = d.Data.ToJsonString(); var n = bt.Aufrufe.Count;
            Tap(w, "prog-cmd-bt-koppeln");
            Assert.NotNull(w.TryFind<Border>("bt-plan")); Assert.Contains("Lautsprecher", w.GtPlan(BK)!.Titel);
            Assert.NotNull(w.TryFind<Button>("bt-plan-windows"));
            Assert.Equal(vorher, d.Data.ToJsonString()); Assert.Equal(n, bt.Aufrufe.Count);
            Tap(w, "bt-plan-nein");
            Assert.Null(w.TryFind<Border>("bt-plan")); Assert.Equal(n, bt.Aufrufe.Count); Assert.StartsWith("Nicht ausgeführt", w.ProgramMessage(BK));
            Tap(w, "prog-cmd-bt-koppeln"); Tap(w, "bt-plan-ja"); await Fertig(w);
            Assert.Equal("koppeln " + Lautsprecher, bt.Aufrufe[^1]);
            Assert.True(MainWindow.BtBuchVon(d).Geraete.First(x => x.Id == Lautsprecher).Gekoppelt);
            Assert.StartsWith("Erledigt:", w.ProgramMessage(BK));
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "geraete.bt-koppeln" && a.Detail.StartsWith("ok"));
            // Fehlersuche für die Kopfhörer
            Tap(w, "bt-item-0"); Tap(w, "prog-cmd-bt-v-hilfe");
            Assert.NotNull(w.TryFind<TextBlock>("bt-fazit"));
            var b = MainWindow.BtBuchVon(d); Assert.Equal(Kopfhoerer, b.FehlersucheFuer);
            var abstand = b.Fehlersuche.FindIndex(s => s.Id == "abstand");
            Tap(w, $"bt-nein-{abstand}");
            Assert.Equal("problem", MainWindow.BtBuchVon(d).Fehlersuche[abstand].Stand);
            Assert.Contains("Abstand", w.Find<TextBlock>("bt-fazit").Text);
            // Ausgaben
            var csv = File.ReadAllText(Exportiere(w, BK, "csv"));
            Assert.Contains("Kopfhörer Büro", csv); Assert.Contains("Lautsprecher Beispiel", csv);
            var json = JsonNode.Parse(File.ReadAllText(Exportiere(w, BK, "json")))!.AsObject();
            Assert.Equal(2, BluetoothStudio.Lesen(json).Geraete.Count);
            // Fremdformat: Windows-CSV (Get-PnpDevice) – Original bleibt unverändert
            var pnp = Path.Combine(root, "Geräte Ü.csv");
            File.WriteAllText(pnp, "\"Class\",\"FriendlyName\",\"InstanceId\",\"Status\"\r\n\"Bluetooth\",\"Tastatur Beispiel\",\"BTHLE\\DEV_C210BB667788\\7&1&0&C210BB667788\",\"OK\"\r\n\"Bluetooth\",\"Funk\",\"USB\\VID_8087&PID_0026\\5&1\",\"OK\"\r\n", new UTF8Encoding(true));
            var h = Hash(pnp);
            w.PickOverride = _ => Task.FromResult<string[]?>([pnp]);
            Tap(w, "prog-cmd-bt-import");
            await Until(() => MainWindow.BtBuchVon(w.ProgramActive(BK)!).Geraete.Count == 3);
            Assert.Contains("1 neu, 1 übersprungen", w.ProgramMessage(BK)); Assert.Equal(h, Hash(pnp));
            // Windows-Weg: im abgeschotteten Fenster nur die Meldung
            Tap(w, "prog-cmd-bt-windows"); Assert.Contains("ms-settings:bluetooth", w.ProgramMessage(BK));
        }
        finally { w.PickOverride = null; Zuruecksetzen(); w.Close(); }
    }

    // ===================================================================== Drucker & Scanner

    [AvaloniaFact(DisplayName = "T-0821b Drucker: lesen → Standard nach Ja (Rückweg angeboten) → Testseite „Nein“ druckt nicht → hängender Auftrag aus der Fehlersuche abbrechen nach Ja → Scannen nach Ja → Bild als Seite → PDF mit zwei Seiten, CSV")]
    public async Task Drucker_klick_bis_datei()
    {
        var (w, _, root) = Ui.Open(); var ds = new FakeDruck(); MainWindow.DruckSystemOverride = ds;
        try
        {
            var d = Open(w, DK);
            Tap(w, "prog-first-step"); await Fertig(w);
            var b = MainWindow.DsBuchVon(d);
            Assert.Equal(2, b.Drucker.Count); Assert.Single(b.Scanner);
            Assert.Contains("Auffälligkeit", w.ProgramMessage(DK));
            // Standard: Vorschau, dann Ja
            Tap(w, "ds-item-1"); var n = ds.Aufrufe.Count;
            Tap(w, "prog-cmd-ds-standard");
            Assert.NotNull(w.TryFind<Border>("ds-plan")); Assert.Contains("Tintenstrahl Büro", w.Find<TextBlock>("ds-plan-rueckweg").Text);
            Assert.Equal(n, ds.Aufrufe.Count);
            Tap(w, "ds-plan-ja"); await Fertig(w);
            Assert.Equal("standard Laser Flur", ds.Aufrufe[^1]);
            b = MainWindow.DsBuchVon(d);
            Assert.True(b.Drucker.First(x => x.Name == "Laser Flur").Standard); Assert.Equal("Tintenstrahl Büro", b.StandardVorher);
            Assert.NotNull(w.TryFind<Button>("ds-d-zurueck"));
            // Testseite: Nein → nichts gedruckt
            n = ds.Aufrufe.Count;
            Tap(w, "prog-cmd-ds-testseite"); Tap(w, "ds-plan-nein");
            Assert.Equal(n, ds.Aufrufe.Count); Assert.DoesNotContain(ds.Aufrufe, a => a.StartsWith("testseite"));
            // Fehlersuche: hängender Auftrag 12 → Abbrechen nach Ja
            Tap(w, "prog-cmd-ds-v-hilfe");
            Assert.NotNull(w.TryFind<Control>("ds-befund-0"));
            Tap(w, "ds-befund-abbrechen-0");
            Assert.Contains("Kein Rückweg", w.Find<TextBlock>("ds-plan-rueckweg").Text);
            Tap(w, "ds-plan-ja"); await Fertig(w);
            Assert.Equal("abbrechen Tintenstrahl Büro 12", ds.Aufrufe[^1]);
            Assert.Empty(MainWindow.DsBuchVon(d).Drucker.First(x => x.Name == "Tintenstrahl Büro").Auftraege);
            Tap(w, "ds-hilfe-merken");
            Assert.Contains(MainWindow.DsBuchVon(d).Diagnosen, x => x.Ursache == "Drucker offline" && x.Quelle == "Trendo");
            // Scannen nach Ja (Ersatz schreibt ein Testbild)
            Tap(w, "prog-cmd-ds-v-scannen");
            Tap(w, "prog-cmd-ds-scan");
            Assert.DoesNotContain(ds.Aufrufe, a => a.StartsWith("scannen"));
            Tap(w, "ds-plan-ja"); await Fertig(w);
            Assert.Equal($"scannen {MainWindow.DsBuchVon(d).Dpi} {MainWindow.DsBuchVon(d).Farbe}", ds.Aufrufe[^1]);
            var s = Assert.Single(MainWindow.DsBuchVon(d).Seiten);
            Assert.Equal("Scanner", s.Quelle); Assert.True(File.Exists(w.DsSeitenDatei(s)));
            // Fremdformat: Foto als Seite; Original bleibt
            var foto = Path.Combine(root, "Foto Übersicht.png");
            File.WriteAllBytes(foto, PngCodec.Encode(DocScan.TestPhoto(600, 450, [(120, 40), (470, 70), (500, 400), (90, 390)])));
            var h = Hash(foto);
            w.PickOverride = _ => Task.FromResult<string[]?>([foto]);
            Tap(w, "prog-cmd-ds-bild");
            await Until(() => MainWindow.DsBuchVon(w.ProgramActive(DK)!).Seiten.Count == 2);
            Assert.Equal(h, Hash(foto));
            // kaputtes Bild: Satz, keine Seite
            var kaputt = Path.Combine(root, "kaputt.png"); File.WriteAllText(kaputt, "kein Bild");
            w.PickOverride = _ => Task.FromResult<string[]?>([kaputt]);
            Tap(w, "prog-cmd-ds-bild"); await Until(() => w.ProgramMessage(DK).Contains("kein lesbares Bild"));
            Assert.Equal(2, MainWindow.DsBuchVon(w.ProgramActive(DK)!).Seiten.Count);
            // Ausgaben
            var pdf = Exportiere(w, DK, "pdf");
            Assert.Equal(2, PdfView.PageCount(pdf));
            var csv = File.ReadAllText(Exportiere(w, DK, "csv"));
            Assert.Contains("Laser Flur", csv);
        }
        finally { w.PickOverride = null; Zuruecksetzen(); w.Close(); }
    }

    // ===================================================================== Fernzugriff

    [AvaloniaFact(DisplayName = "T-0821b Fernzugriff: erste Verbindung anlegen → Adresse und Benutzer tippen → Verbinden: Vorschau schreibt nichts und startet nichts → Ja schreibt .rdp ohne Passwort und startet mstsc (Ersatz) → Erreichbar? → Dieser PC nur anzeigen")]
    public async Task Fernzugriff_klick_bis_start()
    {
        var (w, _, _) = Ui.Open(); var fz = new FakeFern(); MainWindow.FernSystemOverride = fz;
        try
        {
            var d = Open(w, FK);
            Tap(w, "prog-first-step");
            var p = Assert.Single(MainWindow.FzBuchVon(d).Profile); Assert.Equal("rdp", p.Art);
            Tippe(w, "fz-f-host", "buero-pc.fritz.box"); Tippe(w, "fz-f-benutzer", @"FIRMA\erika");
            p = MainWindow.FzBuchVon(d).Profile[0];
            Assert.Equal(("buero-pc.fritz.box", @"FIRMA\erika"), (p.Host, p.Benutzer));
            // ungültige Adresse wird abgelehnt (Satz), alter Wert bleibt
            Tippe(w, "fz-f-host", "-oProxyCommand=calc");
            Assert.Equal("buero-pc.fritz.box", MainWindow.FzBuchVon(d).Profile[0].Host); Assert.Contains("Adresse ungültig", w.ProgramMessage(FK));
            // Verbinden
            var vorher = d.Data.ToJsonString();
            Tap(w, "prog-cmd-fz-verbinden");
            Assert.NotNull(w.TryFind<Border>("fz-plan"));
            Assert.Contains("ohne Passwort", string.Join(" ", w.GtPlan(FK)!.Schritte));
            Assert.Empty(fz.Starts); Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "fz-plan-nein"); Assert.Empty(fz.Starts);
            Tap(w, "prog-cmd-fz-verbinden"); Tap(w, "fz-plan-ja"); await Fertig(w);
            var s = Assert.Single(fz.Starts);
            Assert.EndsWith("mstsc.exe", s.Programm);
            var rdp = Assert.Single(s.Argumente); Assert.True(File.Exists(rdp), rdp);
            var text = Encoding.Unicode.GetString(File.ReadAllBytes(rdp)[2..]);
            Assert.Contains("full address:s:buero-pc.fritz.box", text); Assert.DoesNotContain("password", text, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "geraete.fz-start");
            // SSH ohne Windows-ssh: ehrliche Meldung, kein Plan
            Tap(w, "prog-cmd-fz-neu-ssh"); Tippe(w, "fz-f-host", "192.168.178.30"); Tippe(w, "fz-f-benutzer", "pi");
            fz.OhneSsh = true;
            Tap(w, "prog-cmd-fz-verbinden");
            Assert.Null(w.GtPlan(FK)); Assert.Contains("OpenSSH-Client", w.ProgramMessage(FK));
            fz.OhneSsh = false;
            Tap(w, "prog-cmd-fz-verbinden"); Tap(w, "fz-plan-ja"); await Fertig(w);
            Assert.Equal(["--", "pi@192.168.178.30"], fz.Starts[^1].Argumente.TakeLast(2));
            // Erreichbar?
            Tap(w, "prog-cmd-fz-testen"); await Fertig(w);
            Assert.Equal("192.168.178.30:22", fz.Tests[^1]); Assert.Equal("ja", MainWindow.FzBuchVon(d).Profile[^1].Erreichbar);
            // Dieser PC: nur anzeigen
            Tap(w, "prog-cmd-fz-v-pc"); await Fertig(w);
            Assert.NotNull(w.TryFind<Control>("fz-pc-ehrlich"));
            Assert.Contains("nichts geändert", w.ProgramMessage(FK));
            Assert.Contains("Home", string.Join("|", w.GetLogicalTexts()));
        }
        finally { Zuruecksetzen(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821b Fernzugriff: Import .rdp mit Passwort und Startbefehl (verworfen, gemeldet, Original unverändert), SSH-config mit ProxyCommand, kaputte Datei mit Satz; Export .rdp, JSON, SSH-config, CSV")]
    public async Task Fernzugriff_import_export()
    {
        var (w, _, root) = Ui.Open(); MainWindow.FernSystemOverride = new FakeFern();
        try
        {
            var d = Open(w, FK, "beispiel");
            Assert.Equal(3, MainWindow.FzBuchVon(d).Profile.Count);
            var rdp = Path.Combine(root, "Server Übung.rdp");
            File.WriteAllText(rdp, "full address:s:10.0.0.5:3390\r\nusername:s:admin\r\npassword 51:b:01000000D08C9DDF\r\nalternate shell:s:cmd.exe /c calc\r\ndrivestoredirect:s:*\r\n", new UnicodeEncoding(false, true));
            var h = Hash(rdp);
            w.PickOverride = _ => Task.FromResult<string[]?>([rdp]);
            Tap(w, "prog-cmd-fz-import");
            await Until(() => MainWindow.FzBuchVon(w.ProgramActive(FK)!).Profile.Count == 4);
            var p = MainWindow.FzBuchVon(d).Profile[^1];
            Assert.Equal(("10.0.0.5", 3390, "admin"), (p.Host, p.Port, p.Benutzer));
            Assert.Contains("Passwort verworfen", w.ProgramMessage(FK)); Assert.Contains("Startbefehl", w.ProgramMessage(FK));
            Assert.Equal(h, Hash(rdp));
            var cfg = Path.Combine(root, "config");
            File.WriteAllText(cfg, "Host nas\n  HostName nas.local\n  User admin\n  Port 2200\n  ProxyCommand calc.exe\n");
            w.PickOverride = _ => Task.FromResult<string[]?>([cfg]);
            Tap(w, "prog-cmd-fz-import");
            await Until(() => MainWindow.FzBuchVon(w.ProgramActive(FK)!).Profile.Count == 5);
            Assert.Contains("ProxyCommand", w.ProgramMessage(FK));
            var kaputt = Path.Combine(root, "leer.rdp"); File.WriteAllText(kaputt, "username:s:x\r\n");
            w.PickOverride = _ => Task.FromResult<string[]?>([kaputt]);
            Tap(w, "prog-cmd-fz-import"); await Until(() => w.ProgramMessage(FK).Contains("full address"));
            Assert.Equal(5, MainWindow.FzBuchVon(w.ProgramActive(FK)!).Profile.Count);
            // Exporte: gewählte RDP-Verbindung (Büro-PC)
            Tap(w, "fz-item-0");
            var aus = Fernzugriff.RdpLesen(File.ReadAllBytes(Exportiere(w, FK, "rdp")), "x.rdp").Profil;
            Assert.Equal("buero-pc.fritz.box", aus.Host);
            var (l, _) = Fernzugriff.ProfileLesen(File.ReadAllText(Exportiere(w, FK, "json")));
            Assert.Equal(5, l.Count);
            var ssh = File.ReadAllText(Exportiere(w, FK, "ssh"));
            Assert.Contains("HostName nas.local", ssh); Assert.DoesNotContain("ProxyCommand", ssh);
            Assert.Contains("Büro-PC", File.ReadAllText(Exportiere(w, FK, "csv")));
        }
        finally { w.PickOverride = null; Zuruecksetzen(); w.Close(); }
    }

    // ===================================================================== Rechte

    [AvaloniaFact(DisplayName = "T-0821b Rechte: Kinderprofil sieht alles, ändert aber nichts – Koppeln, Standarddrucker, Testseite, Scannen und Verbinden werden mit Satz abgelehnt (Protokoll „rbac.denied“), der Ersatz wird nie aufgerufen")]
    public void Kind_aendert_nichts()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        new UserSettings { Child = true, Name = "Kind" }.Save(root);
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher(), offline: false), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser"));
        w.ProgramBand = true; // T-0822/T-0821i: wie Ui.Open – die Klick-Helfer treffen echte Knöpfe der Knopfleiste; Standard „aus“ prüft T0822Menueleiste_Ui
        w.Show(); Settle();
        var bt = new FakeBt(); var ds = new FakeDruck(); var fz = new FakeFern();
        MainWindow.BluetoothSystemOverride = bt; MainWindow.DruckSystemOverride = ds; MainWindow.FernSystemOverride = fz;
        try
        {
            var bd = Open(w, BK, "beispiel", UserLevel.Einfach);
            w.BtWaehlen(bd, "Bluetooth#Bluetooth00:1a:7d:da:71:13-5c:f3:70:99:aa:bb");
            Assert.False(w.BtKoppelnPlan(bd));
            Assert.Null(w.GtPlan(BK)); Assert.Equal(GeraeteRechte.NurErwachseneSystem, w.ProgramMessage(BK));
            var dd = Open(w, DK, "beispiel", UserLevel.Einfach);
            w.DsWaehlen(dd, "Laserdrucker Flur");
            Assert.False(w.DsStandardPlan(dd)); Assert.False(w.DsTestseitePlan(dd)); Assert.False(w.DsScanPlan(dd));
            Assert.Null(w.GtPlan(DK)); Assert.Equal(GeraeteRechte.NurErwachseneSystem, w.ProgramMessage(DK));
            var fd = Open(w, FK, "beispiel", UserLevel.Einfach);
            Assert.False(w.FzVerbindenPlan(fd));
            Assert.Null(w.GtPlan(FK)); Assert.Equal(GeraeteRechte.NurErwachseneSystem, w.ProgramMessage(FK));
            Assert.Empty(bt.Aufrufe); Assert.Empty(ds.Aufrufe); Assert.Empty(fz.Starts);
            var denied = w.Core.Audit.ReadAll().Where(a => a.Action == "rbac.denied").Select(a => a.Detail).ToList();
            Assert.Contains(denied, x => x.Contains("koppeln")); Assert.Contains(denied, x => x.Contains("Testseite")); Assert.Contains(denied, x => x.Contains("verbinden"));
        }
        finally { Zuruecksetzen(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821b Rechte: Profilwechsel zwischen Vorschau und „Ja“ – die zweite Prüfung beim Ausführen lehnt ab, nichts wird aufgerufen")]
    public async Task Ja_prueft_rechte_erneut()
    {
        var (w, _, _) = Ui.Open(); var ds = new FakeDruck(); MainWindow.DruckSystemOverride = ds;
        try
        {
            var d = Open(w, DK, "beispiel");
            w.DsWaehlen(d, "Laserdrucker Flur");
            Assert.True(w.DsTestseitePlan(d));
            // Profilwechsel simulieren: Rolle wie nach dem Wechsel auf ein Kinderprofil (privates Feld, nur im Test)
            typeof(MainWindow).GetField("_roleChild", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(w, true);
            await w.GtPlanAusfuehren(DK); Settle();
            Assert.Empty(ds.Aufrufe); Assert.Equal(GeraeteRechte.NurErwachseneSystem, w.ProgramMessage(DK));
        }
        finally { Zuruecksetzen(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821b KI-Sperre: Während Claude oder die KI bedient, lösen „Ja, ausführen“ (koppeln, Testseite, verbinden) und die Importe nichts aus – Satz, Protokoll „geraete.ki-abgelehnt“, Plan bleibt für die Person; die Knöpfe stehen in PlattenKnoepfe")]
    public async Task Ki_sperre_systemknoepfe()
    {
        var (w, _, root) = Ui.Open(); var bt = new FakeBt(); var ds = new FakeDruck(); var fz = new FakeFern();
        MainWindow.BluetoothSystemOverride = bt; MainWindow.DruckSystemOverride = ds; MainWindow.FernSystemOverride = fz;
        var feld = typeof(MainWindow).GetField("_kiActing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        try
        {
            foreach (var k in new[] { "bt-plan-ja", "ds-plan-ja", "fz-plan-ja", "prog-cmd-fz-import", "prog-cmd-bt-import", "prog-cmd-ds-bild", "menu-bt-plan-ja" })
                Assert.True(ClaudeActions.DiskEffect(k), k);
            var b = Open(w, BK, "beispiel");
            w.BtWaehlen(b, "Bluetooth#Bluetooth00:1a:7d:da:71:13-5c:f3:70:99:aa:bb"); w.Show(BK); Settle();
            Assert.True(w.BtKoppelnPlan(b)); Settle();
            var audits = w.Core.Audit.ReadAll().Count;
            feld.SetValue(w, 1); // ein Claude-/KI-Schritt läuft
            await w.GtPlanAusfuehren(BK); Settle();
            Assert.DoesNotContain(bt.Aufrufe, a => a.StartsWith("koppeln", StringComparison.Ordinal));
            Assert.NotNull(w.GtPlan(BK)); Assert.Contains("löst nur die Person selbst aus", w.ProgramMessage(BK));
            var dd = Open(w, DK, "beispiel"); w.DsWaehlen(dd, "Laserdrucker Flur");
            feld.SetValue(w, 0); Assert.True(w.DsTestseitePlan(dd)); feld.SetValue(w, 1);
            await w.GtPlanAusfuehren(DK); Settle();
            Assert.Empty(ds.Aufrufe); Assert.NotNull(w.GtPlan(DK));
            var fd = Open(w, FK, "beispiel"); var anzahl = MainWindow.FzBuchVon(fd).Profile.Count;
            var rdp = Path.Combine(root, "ki.rdp"); File.WriteAllBytes(rdp, Fernzugriff.RdpDatei(new FzProfil { Art = "rdp", Name = "KI", Host = "10.0.0.9", Port = 3389 }));
            Assert.Equal(0, w.FzImport(fd, rdp)); Assert.Equal(anzahl, MainWindow.FzBuchVon(fd).Profile.Count);
            Assert.Equal(3, w.Core.Audit.ReadAll().Skip(audits).Count(a => a.Action == "geraete.ki-abgelehnt"));
            // Die Person selbst: dieselben Schritte wirken
            feld.SetValue(w, 0);
            await w.GtPlanAusfuehren(DK); Settle();
            Assert.NotEmpty(ds.Aufrufe);
            Assert.Equal(1, w.FzImport(fd, rdp));
        }
        finally { feld.SetValue(w, 0); Zuruecksetzen(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821b Claude-Weg Ende zu Ende: Claude klickt „Ja, ausführen“ und die Importe über die echte Brücke – Karte nennt die Wirkung, „Nein“ lässt alles gleich, auch nach „Ja“ wird nichts gekoppelt, gedruckt, verbunden oder importiert")]
    public async Task Claude_loest_systemknoepfe_nicht_aus()
    {
        var (w, _, root) = Ui.Open(); var bt = new FakeBt(); var ds = new FakeDruck(); var fz = new FakeFern();
        MainWindow.BluetoothSystemOverride = bt; MainWindow.DruckSystemOverride = ds; MainWindow.FernSystemOverride = fz;
        try
        {
            var b = Open(w, BK, "beispiel");
            w.BtWaehlen(b, "Bluetooth#Bluetooth00:1a:7d:da:71:13-5c:f3:70:99:aa:bb"); w.Show(BK); Settle();
            Assert.True(w.BtKoppelnPlan(b)); Settle();
            var m = await PlatteE2E.Bridge(w, BK, Path.Combine(root, "claude-bt"));
            await PlatteE2E.Nein(w, m, "bt-plan-ja", "ein Bluetooth-Gerät mit Windows koppeln oder entkoppeln", Path.Combine(root, "claude-bt"));
            await PlatteE2E.Klick(w, m, "bt-plan-ja", ja: true); Settle();
            Assert.DoesNotContain(bt.Aufrufe, a => a.StartsWith("koppeln", StringComparison.Ordinal));
            Assert.NotNull(w.GtPlan(BK)); Assert.Contains("löst nur die Person selbst aus", w.ProgramMessage(BK));
            // T-0821i (Sicherheitsprüfung Befund 1): „nur für die Person“ (NurPerson) – die Brücke lehnt den Knopf schon vor dem Befehl ab
            var imp = await PlatteE2E.Klick(w, m, "prog-cmd-bt-import", ja: true); Settle();
            Assert.True(imp.Failed, imp.Text); Assert.Contains("„Geräteliste einlesen …“ startet nur die Person selbst", imp.Text);

            var dd = Open(w, DK, "beispiel"); w.DsWaehlen(dd, "Laserdrucker Flur");
            Assert.True(w.DsTestseitePlan(dd)); Settle();
            m = await PlatteE2E.Bridge(w, DK, Path.Combine(root, "claude-ds"));
            await PlatteE2E.Klick(w, m, "ds-plan-ja", ja: true); Settle();
            Assert.Empty(ds.Aufrufe); Assert.NotNull(w.GtPlan(DK));
            await PlatteE2E.Klick(w, m, "prog-cmd-ds-bild", ja: true); Settle();
            Assert.Empty(MainWindow.DsBuchVon(dd).Seiten);

            var fd = Open(w, FK, "beispiel"); var anzahl = MainWindow.FzBuchVon(fd).Profile.Count;
            Assert.True(w.FzVerbindenPlan(fd)); Settle();
            m = await PlatteE2E.Bridge(w, FK, Path.Combine(root, "claude-fz"));
            await PlatteE2E.Klick(w, m, "fz-plan-ja", ja: true); Settle();
            Assert.Empty(fz.Starts); Assert.NotNull(w.GtPlan(FK));
            await PlatteE2E.Klick(w, m, "prog-cmd-fz-import", ja: true); Settle();
            Assert.Equal(anzahl, MainWindow.FzBuchVon(fd).Profile.Count);
            Assert.True(w.Core.Audit.ReadAll().Count(a => a.Action is "geraete.ki-abgelehnt" or "claude.nur-person") >= 6); // T-0821i: Importe lehnt schon die Brücke ab (claude.nur-person)
        }
        finally { PlatteE2E.End(); Zuruecksetzen(); w.Close(); }
    }

    // ===================================================================== KI-Fachaktionen

    [AvaloniaFact(DisplayName = "T-0821b KI Bluetooth: „geraet.einordnen“ – Vorschau ändert nichts, „Ja, behalten“ setzt Art und Namen (ein Rückgängig-Schritt), Rückgängig nimmt es heraus; erfundene Art wird abgelehnt")]
    public async Task Bluetooth_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var answer = Plan("geraet.einordnen", new JsonObject { ["art"] = "Lautsprecher", ["name"] = "Lautsprecher Küche", ["notiz"] = "Steht auf dem Regal." });
        var ki = new FixedKi(_ => answer);
        try
        {
            w.KiBackendsOverride = () => [ki];
            var d = Open(w, BK, "beispiel");
            w.BtWaehlen(d, "Bluetooth#Bluetooth00:1a:7d:da:71:13-5c:f3:70:99:aa:bb"); w.Show(BK); Settle();
            var vorher = d.Data.ToJsonString(); var hist = d.History.Count;
            Assert.Equal("vorschau", await Ask(w, BK, "Ordne das gewählte Gerät ein und gib ihm einen kurzen Namen"));
            Assert.Contains("geraet.einordnen", ki.Systems[^1]);
            Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var g = MainWindow.BtBuchVon(d).Geraete.First(x => x.Name == "Lautsprecher Küche");
            Assert.Equal(("Lautsprecher", "Lautsprecher Küche", "Steht auf dem Regal."), (g.Art, g.EigenerName, g.Notiz));
            Assert.False(g.Gekoppelt); Assert.Equal(hist + 1, d.History.Count);
            Tap(w, "assist-undo");
            Assert.Equal(vorher, w.ProgramActive(BK)!.Data.ToJsonString());
            answer = Plan("geraet.einordnen", new JsonObject { ["art"] = "Kaffeemaschine" });
            var ph = await Ask(w, BK, "Ordne das gewählte Gerät bitte noch einmal neu ein");
            if (ph == "vorschau") { Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); Assert.Equal("fehler", w.AssistLast!.Value.Phase); }
            Assert.Equal(vorher, w.ProgramActive(BK)!.Data.ToJsonString());
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821b KI Drucker: „drucker.diagnose“ – Diagnose erst nach Ja, Rückgängig entfernt sie; unbekannter Drucker und erfundene Ursache werden abgelehnt, gedruckt wird nie")]
    public async Task Drucker_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; var ds = new FakeDruck(); MainWindow.DruckSystemOverride = ds;
        var answer = Plan("drucker.diagnose", new JsonObject { ["drucker"] = "Laserdrucker Flur", ["ursache"] = "Drucker offline", ["hinweis"] = "In Windows „Drucker offline verwenden“ ausschalten." });
        var ki = new FixedKi(_ => answer);
        try
        {
            w.KiBackendsOverride = () => [ki];
            var d = Open(w, DK, "beispiel");
            var vorher = d.Data.ToJsonString(); var hist = d.History.Count;
            Assert.Equal("vorschau", await Ask(w, DK, "Stell eine Diagnose für den Drucker, der offline ist"));
            Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var x = Assert.Single(MainWindow.DsBuchVon(d).Diagnosen);
            Assert.Equal(("Laserdrucker Flur", "Drucker offline", "KI"), (x.Drucker, x.Ursache, x.Quelle));
            Assert.Equal(hist + 1, d.History.Count);
            Tap(w, "assist-undo");
            Assert.Equal(vorher, w.ProgramActive(DK)!.Data.ToJsonString());
            foreach (var (dr, u) in new[] { ("Drucker im Keller", "Drucker offline"), ("Laserdrucker Flur", "Kosmische Strahlung") })
            {
                answer = Plan("drucker.diagnose", new JsonObject { ["drucker"] = dr, ["ursache"] = u });
                var ph = await Ask(w, DK, "Stell bitte noch eine Diagnose für den Drucker aus der Liste");
                if (ph == "vorschau") { Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); Assert.Equal("fehler", w.AssistLast!.Value.Phase); }
                Assert.Equal(vorher, w.ProgramActive(DK)!.Data.ToJsonString());
            }
            Assert.Empty(ds.Aufrufe);
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; Zuruecksetzen(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821b KI Fernzugriff: „profil.anlegen“ – neue SSH-Verbindung erst nach Ja, verbunden wird nicht, Rückgängig entfernt sie; Host mit „-“ am Anfang wird abgelehnt")]
    public async Task Fernzugriff_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; var fz = new FakeFern(); MainWindow.FernSystemOverride = fz;
        var answer = Plan("profil.anlegen", new JsonObject { ["art"] = "ssh", ["name"] = "NAS Keller", ["host"] = "192.168.178.40", ["port"] = "2200", ["benutzer"] = "admin" });
        var ki = new FixedKi(_ => answer);
        try
        {
            w.KiBackendsOverride = () => [ki];
            var d = Open(w, FK, "beispiel");
            var vorher = d.Data.ToJsonString(); var hist = d.History.Count;
            Assert.Equal("vorschau", await Ask(w, FK, "Leg eine SSH-Verbindung zum NAS im Keller an, 192.168.178.40, Port 2200, Benutzer admin"));
            Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var p = MainWindow.FzBuchVon(d).Profile[^1];
            Assert.Equal(("ssh", "NAS Keller", "192.168.178.40", 2200, "admin", ""), (p.Art, p.Name, p.Host, p.Port, p.Benutzer, p.Schluessel));
            Assert.Equal(hist + 1, d.History.Count); Assert.Empty(fz.Starts);
            Tap(w, "assist-undo");
            Assert.Equal(vorher, w.ProgramActive(FK)!.Data.ToJsonString());
            answer = Plan("profil.anlegen", new JsonObject { ["art"] = "ssh", ["name"] = "Böse", ["host"] = "-oProxyCommand=calc" });
            var ph = await Ask(w, FK, "Leg bitte noch eine weitere SSH-Verbindung zu einem Server an");
            if (ph == "vorschau") { Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); Assert.Equal("fehler", w.AssistLast!.Value.Phase); }
            Assert.Equal(vorher, w.ProgramActive(FK)!.Data.ToJsonString());
            Assert.Empty(fz.Starts);
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; Zuruecksetzen(); w.Close(); }
    }

    [Fact(DisplayName = "T-0821b KiCheck: Bluetooth nur Art/Name/Notiz, Drucker nur neue Diagnosen, Fernzugriff nur eine neue Verbindung ohne Schlüssel – Fremdänderungen werden abgelehnt")]
    public void Ki_check()
    {
        var bt = BluetoothStudio.Beispiel(); var bt2 = BluetoothStudio.Lesen(bt); bt2.Geraete[3].Gekoppelt = true;
        Assert.NotNull(MainWindow.BtKiCheck(bt, BluetoothStudio.Json(bt2)));
        var bt3 = BluetoothStudio.Lesen(bt); bt3.Geraete[3].EigenerName = "Box"; Assert.Null(MainWindow.BtKiCheck(bt, BluetoothStudio.Json(bt3)));
        var ds = DruckScan.Beispiel(); var ds2 = DruckScan.Lesen(ds); ds2.Drucker[0].Standard = false;
        Assert.NotNull(MainWindow.DsKiCheck(ds, DruckScan.Json(ds2)));
        var fz = Fernzugriff.Beispiel(); var fz2 = Fernzugriff.Lesen(fz);
        var neu = Fernzugriff.NeuesProfil(fz2, "ssh"); neu.Host = "nas"; neu.Schluessel = @"C:\x\id_ed25519";
        Assert.Contains("Schlüssel", MainWindow.FzKiCheck(fz, Fernzugriff.Json(fz2)));
        var fz3 = Fernzugriff.Lesen(fz); fz3.Profile[0].Host = "anderer-pc";
        Assert.NotNull(MainWindow.FzKiCheck(fz, Fernzugriff.Json(fz3)));
    }

    // ===================================================================== Echtlauf

    static string? EchtOrdner() => Environment.GetEnvironmentVariable("TRENDO_T0821B_ECHT") is { Length: > 0 } d ? Directory.CreateDirectory(d).FullName : null;

    [AvaloniaFact(DisplayName = "T-0821b ECHT: lokale KI (Ollama) in allen drei Studios und nur-lesende Abfrage des echten Systems (Bluetooth, Drucker, dieser PC) – nur mit TRENDO_T0821B_ECHT")]
    public async Task Real_local_ki()
    {
        if (EchtOrdner() is not { } ordner) { Assert.Skip("Echtlauf nur mit TRENDO_T0821B_ECHT=<Ordner> (braucht Ollama mit Modell und Windows)."); return; }
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var log = new StringBuilder();
        void L(string s) => log.AppendLine(s);
        var seen = 0;
        void KiAudit() { var all = w.Core.Audit.ReadAll(); foreach (var a in all.Skip(seen).Where(a => a.Action.StartsWith("ki.", StringComparison.Ordinal) || a.Action.StartsWith("assist.", StringComparison.Ordinal))) L($"  - Protokoll: {a.Action} {a.Detail}"); seen = all.Count; }
        async Task Lauf(string key, string titel, ProgramDocument d, string prompt, Action pruefe)
        {
            L(""); L($"## {titel}");
            seen = w.Core.Audit.ReadAll().Count;
            var vorher = d.Data.ToJsonString(); var hist = d.History.Count;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var ph = await Ask(w, key, prompt, 900_000); sw.Stop();
            L($"- Auftrag: {prompt}");
            L($"- Phase: {ph} – {w.AssistLast?.Message}");
            L($"- Plan ({sw.Elapsed.TotalSeconds:F0} s): {string.Join(" → ", w.AssistLast!.Value.Steps)}");
            L($"- KI-Antwort (roh): `{(w.AssistLastKiAnswer ?? "").Replace("`", "'").ReplaceLineEndings(" ")}`"); KiAudit();
            Assert.Equal("vorschau", ph);
            Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler", 60000);
            L($"- Nach „Ja, behalten“: {w.AssistLast!.Value.Phase} – {w.ProgramMessage(key)}"); KiAudit();
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            Assert.Equal(hist + 1, d.History.Count);
            pruefe();
            Tap(w, "assist-undo");
            var zurueck = vorher == w.ProgramActive(key)!.Data.ToJsonString();
            L($"- Rückgängig: Dokument wie vorher = {zurueck}");
            Assert.True(zurueck);
        }
        try
        {
            // 1) Echtes System – nur lesen; Gerätenamen kommen nicht ins Protokoll, nur Anzahlen
            MainWindow.BluetoothSystemOverride = new NurLesenBt(new WindowsBluetoothSystem(new RealProcessRunner()));
            MainWindow.DruckSystemOverride = new NurLesenDruck(new WindowsDruckSystem(new RealProcessRunner()));
            MainWindow.FernSystemOverride = new NurLesenFern(new WindowsFernSystem());
            L("# T-0821b ECHT: Geräte & Verbindung"); L("");
            L($"Datum: {DateTimeOffset.Now:yyyy-MM-dd HH:mm zzz}");
            L("Teil 1 – echtes Windows, nur lesen (Nur-lesen-Ersatz lehnt jeden Eingriff ab). Gerätenamen werden nicht protokolliert.");
            var bd = Open(w, BK); var sw = System.Diagnostics.Stopwatch.StartNew();
            Tap(w, "prog-cmd-bt-lesen"); await Until(() => w.GtLetzterLauf.IsCompleted, 120_000); Settle();
            var bb = MainWindow.BtBuchVon(bd);
            L($"- Bluetooth lesen ({sw.Elapsed.TotalSeconds:F1} s): {bb.Geraete.Count} gekoppelte Geräte, davon {bb.Geraete.Count(x => x.Verbunden)} verbunden, {bb.Geraete.Count(x => x.Akku is not null)} mit Akku; Funk {bb.Funk}, Dienst {bb.Dienst}; Arten: {string.Join(", ", bb.Geraete.GroupBy(x => x.Art).Select(g => $"{g.Key} {g.Count()}"))}");
            var dd = Open(w, DK); sw.Restart();
            Tap(w, "prog-cmd-ds-lesen"); await Until(() => w.GtLetzterLauf.IsCompleted, 120_000); Settle();
            var db = MainWindow.DsBuchVon(dd);
            L($"- Drucker lesen ({sw.Elapsed.TotalSeconds:F1} s): {db.Drucker.Count} Drucker ({db.Drucker.Count(DruckScan.Virtuell)} virtuell), {db.Drucker.Count(x => x.Standard)} Standard, {db.Drucker.Sum(x => x.Auftraege.Count)} Aufträge, {db.Scanner.Count} WIA-Scanner; Windows verwaltet Standard: {db.WindowsVerwaltetStandard}; Befunde: {DruckScan.Fehlersuche(db, GeraeteZeit.Jetzt).Count}");
            var fd = Open(w, FK); sw.Restart();
            Tap(w, "prog-cmd-fz-v-pc"); await Until(() => w.GtLetzterLauf.IsCompleted, 60_000); Settle();
            var e = MainWindow.FzBuchVon(fd).EigenerPc;
            L($"- Dieser PC ({sw.Elapsed.TotalSeconds:F1} s): Remotedesktop möglich: {e?.RdpMoeglich}, eingeschaltet: {e?.RdpAn?.ToString() ?? "unbekannt"}, Adressen: {e?.Adressen.Count ?? 0}; mstsc vorhanden: {new WindowsFernSystem().Client("rdp") is not null}, ssh vorhanden: {new WindowsFernSystem().Client("ssh") is not null}");
            Assert.NotNull(e);

            // 2) Lokale KI
            Zuruecksetzen(); MainWindow.DruckSystemOverride = new FakeDruck();
            w.KiBackendsOverride = () => [new OllamaBackend()];
            Ui.UseRealModels(w);
            _ = w.InstalledModels; Assert.Equal("ollama-api", w.LastModelScan?.Source);
            if (Environment.GetEnvironmentVariable("TRENDO_ASSIST_MODELL") is { Length: > 0 } own) KiModel.Select(w.Core.DataRoot, own, w.Core.Audit);
            var choice = w.KiModelChoice;
            L(""); L($"Teil 2 – KI: Ollama 127.0.0.1:11434 · Modell: {choice.Model} ({choice.Reason}). Bedienung über die Oberfläche (Vorlage „Beispiel“, Auftragszeile, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt.");

            var b2 = Open(w, BK, "beispiel");
            w.BtWaehlen(b2, "Bluetooth#Bluetooth00:1a:7d:da:71:13-5c:f3:70:99:aa:bb"); w.Show(BK); Settle();
            await Lauf(BK, "Bluetooth: geraet.einordnen", b2, "Ordne das gewählte Gerät ein: ein Bluetooth-Lautsprecher in der Küche. Gib ihm einen kurzen Namen.", () =>
            {
                var g = MainWindow.BtBuchVon(b2).Geraete.First(x => x.Id.EndsWith("99:aa:bb", StringComparison.Ordinal));
                L($"- Gerät: Art „{g.Art}“, eigener Name „{g.EigenerName}“, Notiz „{g.Notiz}“, gekoppelt {g.Gekoppelt} (unverändert)");
                Assert.Contains(g.Art, BluetoothStudio.Arten); Assert.False(g.Gekoppelt);
            });
            var d2 = Open(w, DK, "beispiel");
            await Lauf(DK, "Drucker & Scanner: drucker.diagnose", d2, "Stell eine Diagnose für den Laserdrucker Flur, der offline ist.", () =>
            {
                var x = MainWindow.DsBuchVon(d2).Diagnosen[^1];
                L($"- Diagnose: Drucker „{x.Drucker}“, Ursache „{x.Ursache}“, Hinweis „{x.Hinweis}“");
                Assert.Contains(x.Ursache, DruckScan.Ursachen);
            });
            var f2 = Open(w, FK, "beispiel");
            await Lauf(FK, "Fernzugriff: profil.anlegen", f2, "Leg eine SSH-Verbindung zum NAS im Keller an: Adresse 192.168.178.40, Benutzer admin.", () =>
            {
                var p = MainWindow.FzBuchVon(f2).Profile[^1];
                L($"- Verbindung: {p.Art} „{p.Name}“ {p.Host}:{p.Port}, Benutzer „{p.Benutzer}“, Schlüssel leer: {p.Schluessel.Length == 0}");
                Assert.Equal("ssh", p.Art); Assert.Equal("192.168.178.40", p.Host);
            });
            L(""); L("Ergebnis: bestanden.");
        }
        catch (Exception ex) { L(""); L("FEHLER: " + ex.Message); throw; }
        finally
        {
            File.WriteAllText(Path.Combine(ordner, "echtlauf-lokale-ki.md"), log.ToString().Replace(Environment.UserName, "<user>").Replace(Environment.MachineName, "<pc>"), new UTF8Encoding(false));
            MainWindow.AssistStepDelayMs = 140; Zuruecksetzen(); w.KiBackendsOverride = null; w.VramOverride = null; w.InstalledModelsOverride = null; w.Close();
        }
    }
}
