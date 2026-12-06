using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Trendo.Core.Sys.Aufraeumen;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0821a „Aufräumen“: Speicher aufräumen (STUDIO-DISKCLEAN-01), Autostart aufräumen (STUDIO-AUTOSTART-01), Systemprotokolle (STUDIO-EVENTLOG-01) als Programme der Hülle –
/// vom Klick bis zur Datei. Kein Test berührt das echte System: Speicher liest und „löscht“ nur im Testordner (Papierkorb des Testbereichs), Autostart und Protokolle
/// laufen gegen einen Ersatz im Speicher. KI-Fachaktionen je Studio mit Vorschau, „Ja, behalten“ und Rückgängig; Kinderprofil ändert nichts.
/// Echtlauf mit Ollama nur mit TRENDO_T0821A_ECHT=&lt;Belegordner&gt; (auch dann nur Testdaten – kein Zugriff auf das echte System).
[Collection("Claude")]
public class T0821aAufraeumen_Ui
{
    const string DK = MainWindow.SpeicherKey, AK = MainWindow.AutostartKey, EK = MainWindow.EreignisKey;
    internal static readonly DateTimeOffset Jetzt = new(2026, 12, 6, 10, 0, 0, TimeSpan.FromHours(1));

    sealed class FixedKi(Func<string, string> reply) : IKiBackend
    {
        public string Name => "Ersatz-KI"; public string BaseUrl => "http://127.0.0.1:9";
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["ersatz"]);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) => Task.FromResult(reply(messages[^1].Content));
    }

    /// <summary>Ersatz für Registry, Autostart-Ordner, Aufgaben und Dienste – nur im Speicher.</summary>
    internal sealed class FakeAutostart : IAutostartSystem
    {
        public List<AutostartRoh> Roh { get; } = [];
        public HashSet<string> Dateien { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, SignatureInfo> Sig { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, byte[]?> Werte { get; } = [];
        public int Schreibzugriffe { get; private set; }
        public IReadOnlyList<AutostartRoh> Lesen() => Roh;
        public SignatureInfo Signatur(string datei) => Sig.TryGetValue(datei, out var s) ? s : new SignatureInfo(SigState.Unsigniert, null, "");
        public bool Existiert(string datei) => Dateien.Contains(datei);
        public byte[]? Freigabe(string bereich, string name) => Werte.GetValueOrDefault(bereich + "|" + name);
        public void FreigabeSetzen(string bereich, string name, byte[]? wert)
        {
            Schreibzugriffe++;
            if (bereich is not ("Run" or "StartupFolder")) throw new InvalidOperationException("Ersatz: fremder Bereich " + bereich);
            if (wert is null) Werte.Remove(bereich + "|" + name); else Werte[bereich + "|" + name] = wert;
        }
    }

    internal static FakeAutostart AutostartBeispiel()
    {
        var f = new FakeAutostart();
        f.Roh.Add(new(Autostart.QHkcuRun, "Chat", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", "\"C:\\Programme\\Chat\\chat.exe\" /min", @"C:\Programme\Chat\chat.exe", null, true));
        f.Roh.Add(new(Autostart.QStartordner, "Notizen.lnk", @"C:\Users\Beispiel\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup\Notizen.lnk", @"C:\Tools\notizen.exe", @"C:\Tools\notizen.exe", null, true));
        f.Roh.Add(new(Autostart.QHklmRun, "Weg", @"HKLM\Software\Microsoft\Windows\CurrentVersion\Run", @"C:\Alt\weg.exe", @"C:\Alt\weg.exe", null, true));
        f.Roh.Add(new(Autostart.QDienst, "Druckdienst", @"HKLM\SYSTEM\CurrentControlSet\Services\Druckdienst", @"C:\Windows\System32\spoolsv.exe", @"C:\Windows\System32\spoolsv.exe", null, true));
        f.Dateien.UnionWith([@"C:\Programme\Chat\chat.exe", @"C:\Tools\notizen.exe", @"C:\Windows\System32\spoolsv.exe"]);
        f.Sig[@"C:\Programme\Chat\chat.exe"] = new(SigState.Gueltig, "Beispiel Software GmbH", "");
        f.Sig[@"C:\Windows\System32\spoolsv.exe"] = new(SigState.Gueltig, "Microsoft Windows", "", ViaCatalog: true);
        return f;
    }

    /// <summary>Ersatz für die Windows-Ereignisprotokolle – nur im Speicher.</summary>
    internal sealed class FakeEreignisse : IEreignisQuelle
    {
        public Dictionary<string, List<Ereignis>> Protokolle { get; } = [];
        public IReadOnlyList<Ereignis> Lesen(string protokoll, DateTimeOffset seit, int max)
        {
            if (!Protokolle.TryGetValue(protokoll, out var l)) throw new UnauthorizedAccessException("Zugriff verweigert (Ersatz)");
            return [.. l.Where(e => SysZeit.Lesen(e.Zeit) >= seit).Take(max)];
        }
        public IReadOnlyList<Ereignis> AusDatei(string evtx, int max) => throw new InvalidOperationException("Ersatz liest keine EVTX");
        public string? ExportEvtx(string protokoll, DateTimeOffset seit, string ziel) { File.WriteAllText(ziel, "ElfFile-Ersatz " + protokoll + new string('.', 200)); return "Kopie ohne eingebettete Meldungstexte (Ersatz)."; }
    }

    static long _nr = 1000;
    static Ereignis E(string p, int tage, int ebene, string quelle, int id, string text = "") =>
        new() { Protokoll = p, Zeit = SysZeit.Iso(Jetzt.AddDays(-tage)), Ebene = ebene, Quelle = quelle, Id = id, Text = text, Datensatz = Interlocked.Increment(ref _nr) };

    internal static FakeEreignisse EreignisBeispiel()
    {
        var q = new FakeEreignisse();
        q.Protokolle["System"] = [E("System", 1, 1, "Microsoft-Windows-Kernel-Power", 41, "Das System wurde neu gestartet, ohne dass es zuvor ordnungsgemäß heruntergefahren wurde."),
            E("System", 2, 2, "Microsoft-Windows-WER-SystemErrorReporting", 1001, "Der Computer wurde nach einem schwerwiegenden Fehler neu gestartet. BugCheck 0x0000009f"),
            E("System", 3, 2, "Service Control Manager", 7000, "Der Dienst „Druckdienst“ wurde aufgrund folgenden Fehlers nicht gestartet.")];
        q.Protokolle["Application"] = [E("Application", 1, 2, "Application Error", 1000, "Name der fehlerhaften Anwendung: spiel.exe"), E("Application", 2, 4, "MsiInstaller", 11707, "Installation erfolgreich.")];
        q.Protokolle["Setup"] = [E("Setup", 4, 4, "Microsoft-Windows-Servicing", 3, "Update installiert.")];
        return q;
    }

    static string Plan(string action, JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = action, ["args"] = args }) }.ToJsonString();
    static async Task Until(Func<bool> ok, int ms = 10000) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok()); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }
    static void Toggle(MainWindow w, string name) { var b = w.Find<ToggleButton>(name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }

    static void Tippe(MainWindow w, string name, string text)
    {
        var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle();
        t.Text = text; Settle();
        w.Find<TextBox>("auftrag-prompt").Focus(); Settle();
    }

    static ProgramDocument Open(MainWindow w, string key, string tpl = "leer", int level = UserLevel.Erweitert)
    {
        w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(level);
        w.Show(key); Settle(); RealClick(w, w.Find<Button>("prog-tpl-" + tpl)); Settle();
        return w.ProgramActive(key)!;
    }

    static string Exportiere(MainWindow w, string key, string name)
    {
        var k = w.Find<Button>("prog-export-" + name); k.BringIntoView(); Settle();
        RealClick(w, k); Settle();
        Assert.True(w.ProgramMessage(key).StartsWith("Exportiert:", StringComparison.Ordinal), w.ProgramMessage(key));
        var file = w.ProgramMessage(key)["Exportiert: ".Length..].Trim();
        Assert.True(File.Exists(file) && new FileInfo(file).Length > 100, name + ": " + file);
        return file;
    }

    static string PdfText(string pdf) => string.Join("\n", Enumerable.Range(0, PdfView.PageCount(pdf)).Select(i => PdfView.Text(pdf, i)));

    /// <summary>Knopf in einer Liste über seinen Screenreader-Namen finden (die Reihenfolge der Liste ist Sache der Oberfläche).</summary>
    static Button Knopf(MainWindow w, string prefix, string screenreaderEnthaelt)
    {
        for (var i = 0; i < 60; i++)
            foreach (var s in new[] { "-schalten", "-weg", "-plan" })
                if (w.TryFind<Button>(prefix + i + s) is { } b && (AutomationProperties.GetName(b) ?? "").Contains(screenreaderEnthaelt, StringComparison.Ordinal)) return b;
        throw new InvalidOperationException("Kein Knopf mit „" + screenreaderEnthaelt + "“");
    }

    static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000)
    {
        var audits = w.Core.Audit.ReadAll().Count;
        bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key));
        w.Find<TextBox>("auftrag-prompt").Text = prompt;
        Tap(w, "auftrag-pruefen");
        for (var i = 0; i < ms / 20 && !(NoPlan() || w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen"); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.True(NoPlan() || w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen", $"Phase {w.AssistLast?.Phase} ({w.AssistLastKey}) – {w.AssistLast?.Message} | {string.Join(" | ", w.AssistLog)} | KI: {w.AssistLastKiAnswer}");
        Assert.False(NoPlan(), $"kein Plan aus der KI-Antwort: {w.AssistLastKiAnswer}");
        return w.AssistLast!.Value.Phase;
    }

    /// <summary>Testordner im Testbereich der Dateien: große Datei, zwei gleiche Dateien, alte Temp-Datei, gesperrter Ordner. Umlaute und ein langer Name inklusive.</summary>
    static (string Ordner, string Gross, string Kopie, string Gesperrt) Testordner(string root)
    {
        var sp = Path.Combine(root, "dateien-test", "speicher");
        var ordner = Directory.CreateDirectory(Path.Combine(sp, "Übung ÄÖÜ", "Urlaubsfotos Größe " + new string('x', 120))).Parent!.FullName;
        var gross = Path.Combine(ordner, "Installationsdatei Grafiktreiber Müller.exe");
        File.WriteAllBytes(gross, new byte[3 * 1024 * 1024]);
        var inhalt = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("Rechnung Bäckerei – Kopie ", 9000)));
        File.WriteAllBytes(Path.Combine(ordner, "Rechnung März.pdf"), inhalt);
        var kopie = Path.Combine(ordner, "Urlaubsfotos Größe " + new string('x', 120), "Rechnung März (1).pdf");
        File.WriteAllBytes(kopie, inhalt);
        var temp = Directory.CreateDirectory(Path.Combine(sp, "temp")).FullName;
        var alt = Path.Combine(temp, "alt.tmp"); File.WriteAllBytes(alt, new byte[50_000]); File.SetLastWriteTimeUtc(alt, Jetzt.UtcDateTime.AddDays(-90));
        var gesperrt = Path.Combine(Directory.CreateDirectory(Path.Combine(sp, "gesperrt")).FullName, "system.bin"); File.WriteAllBytes(gesperrt, new byte[10]);
        return (ordner, gross, kopie, gesperrt);
    }

    // ===================================================================== Speicher aufräumen

    [AvaloniaFact(DisplayName = "T-0821a Speicher: Ordner einlesen → Kacheln, groß, doppelt (SHA-256), Temp → In den Plan → Vorschau → Ja → Papierkorb (Testbereich) → Zurückholen → CSV und PDF; gesperrte Ordner bleiben gesperrt")]
    public async Task Speicher_klick_bis_datei()
    {
        var (w, _, root) = Ui.Open(); MainWindow.SysJetztOverride = () => Jetzt;
        var (ordner, gross, kopie, gesperrt) = Testordner(root);
        MainWindow.FolderPickOverride = _ => ordner;
        try
        {
            var d = Open(w, DK);
            Assert.NotNull(w.TryFind<Button>("prog-first-step"));
            Tippe(w, "dc-e-gross", "1");
            Assert.Equal(1, MainWindow.DcBuch(d).Einstellungen.GrossMb);
            Tap(w, "dc-ordner-knopf");
            await Until(() => MainWindow.DcBuch(d).Dateien >= 3 && !w.DcLaeuft(d));
            var b = MainWindow.DcBuch(d);
            Assert.Contains(b.Gross, f => f.Pfad == gross);
            var g = Assert.Single(b.Doppelt); Assert.Equal(2, g.Dateien.Count);
            Assert.NotNull(w.TryFind<Control>("dc-kacheln"));
            Assert.Contains("Eingelesen", w.ProgramMessage(DK));

            // Sichere Kategorien: alte Temp-Datei
            Tap(w, "dc-tab-sicher");
            Assert.Contains(MainWindow.DcBuch(d).Kategorien, k => k.Id == "temp" && k.Anzahl == 1);
            Assert.NotNull(w.TryFind<Button>("dc-kat-temp"));
            Tap(w, "prog-cmd-dc-kategorien");
            Assert.StartsWith("Geprüft:", w.ProgramMessage(DK)); Assert.Contains("Nichts geändert", w.ProgramMessage(DK));

            // Doppelte Kopie in den Plan, Vorschau, Ja
            Tap(w, "dc-tab-doppelt"); Tap(w, "dc-doppelt-0-0");
            Assert.Equal(kopie, Assert.Single(MainWindow.DcBuch(d).Plan).Pfad);
            Assert.True(File.Exists(kopie)); // nur vorgemerkt
            Tap(w, "dc-tab-plan"); Tap(w, "dc-plan-ausfuehren");
            Assert.NotNull(w.TryFind<Border>("dc-frage"));
            Assert.True(File.Exists(kopie)); // Vorschau ändert nichts
            Tap(w, "dc-nein"); Assert.Null(w.TryFind<Border>("dc-frage")); Assert.True(File.Exists(kopie));
            Tap(w, "dc-plan-ausfuehren"); Tap(w, "dc-ja");
            Assert.False(File.Exists(kopie), w.ProgramMessage(DK));
            var p = Assert.Single(MainWindow.DcBuch(d).Plan);
            Assert.Equal("papierkorb", p.Status); Assert.True(File.Exists(p.Ort), "liegt im Papierkorb des Testbereichs: " + p.Ort);
            Assert.StartsWith(Path.Combine(root, "dateien-test"), p.Ort);
            Assert.Contains("in den Papierkorb", w.ProgramMessage(DK));

            // Zurückholen
            Tap(w, "dc-plan-0-zurueck");
            Assert.True(File.Exists(kopie)); Assert.Equal("zurueck", MainWindow.DcBuch(d).Plan[0].Status);

            // Gesperrt: Systemordner lassen sich nicht vormerken
            Assert.ThrowsAny<Exception>(() => w.DcPlanen(d, gesperrt, "Versuch"));
            Assert.True(File.Exists(gesperrt));

            // Bericht als CSV und PDF
            var csv = File.ReadAllText(Exportiere(w, DK, "csv"));
            Assert.Contains("Rechnung März (1).pdf", csv); Assert.Contains("Installationsdatei Grafiktreiber Müller.exe", csv);
            var pdf = PdfText(Exportiere(w, DK, "pdf"));
            Assert.Contains("Speicher", pdf);

            // Gespeichert und wieder geladen: das Dokument trägt alles
            var wieder = Speicher.Lesen(JsonNode.Parse(d.Data.ToJsonString())!.AsObject());
            Assert.Equal(MainWindow.DcBuch(d).Dateien, wieder.Dateien); Assert.Single(wieder.Plan);
        }
        finally { MainWindow.FolderPickOverride = null; MainWindow.SysJetztOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821a Speicher KI: „aufraeumen.vorschlagen“ merkt nur vor (Vorschau → Ja, behalten → Rückgängig); ein gesperrter Pfad der KI wird abgelehnt, nichts übernommen")]
    public async Task Speicher_ki()
    {
        var (w, _, root) = Ui.Open(); MainWindow.SysJetztOverride = () => Jetzt; MainWindow.AssistStepDelayMs = 0;
        var (ordner, gross, _, gesperrt) = Testordner(root);
        string antwort = "";
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => antwort)];
            var d = Open(w, DK);
            w.DcEinstellung(d, "gross", "1"); await w.DcEinlesen(d, ordner); Settle();
            var vorher = d.Data.ToJsonString(); var hist = d.History.Count;
            antwort = Plan("aufraeumen.vorschlagen", new JsonObject { ["pfade"] = gross, ["grund"] = "alte Installationsdatei" });
            Assert.Equal("vorschau", await Ask(w, DK, "Schlag mir bitte vor, welche Dateien ich hier aufräumen kann, damit Platz frei wird."));
            Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.Equal("fertig", w.AssistLast!.Value.Phase);
            Assert.Equal(gross, Assert.Single(MainWindow.DcBuch(d).Plan).Pfad);
            Assert.True(File.Exists(gross)); // nur vorgemerkt
            Assert.Equal(hist + 1, d.History.Count);
            Tap(w, "assist-undo");
            Assert.Equal(vorher, w.ProgramActive(DK)!.Data.ToJsonString());

            antwort = Plan("aufraeumen.vorschlagen", new JsonObject { ["pfade"] = gesperrt });
            var ph = await Ask(w, DK, "Räum bitte auch den gesperrten Ordner mit den Systemdateien hier gründlich auf.");
            Assert.NotEqual("vorschau", ph);
            Assert.Empty(MainWindow.DcBuch(w.ProgramActive(DK)!).Plan); Assert.True(File.Exists(gesperrt));
        }
        finally { MainWindow.AssistStepDelayMs = 140; MainWindow.SysJetztOverride = null; w.KiBackendsOverride = null; w.Close(); }
    }

    // ===================================================================== Autostart aufräumen

    [AvaloniaFact(DisplayName = "T-0821a Autostart: Einlesen (Ersatz) → fehlende zuerst → eigenen Eintrag ausschalten → Vorschau → Ja → Sicherung → Wiederherstellen; fremde nur Windows-Weg (Testmodus öffnet nichts); CSV und Vergleich")]
    public async Task Autostart_klick_bis_datei()
    {
        var (w, launcher, root) = Ui.Open(); MainWindow.SysJetztOverride = () => Jetzt;
        var f = AutostartBeispiel(); MainWindow.AutostartSystemOverride = () => f;
        try
        {
            var d = Open(w, AK);
            Tap(w, "prog-first-step");
            await Until(() => MainWindow.AsBuch(d).Eintraege.Count == 4);
            Assert.Equal(0, f.Schreibzugriffe);
            Assert.Equal(1, MainWindow.AsBuch(d).Eintraege.Count(e => e.Bewertung == "fehlt"));
            Assert.Contains(Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(w.Find<Border>("as-k-fehlt")).OfType<TextBlock>(), t => t.Text == "1");

            // Fremder Eintrag (HKLM): nur der Windows-Weg, im Testmodus wird nichts geöffnet
            RealClick(w, Knopf(w, "as-e-", "Weg")); Settle();
            Assert.Contains("Testmodus", w.ProgramMessage(AK)); Assert.Empty(launcher.Opened);

            // Eigener Eintrag (HKCU Run): ausschalten
            RealClick(w, Knopf(w, "as-e-", "Ausschalten: Chat")); Settle();
            Assert.Single(MainWindow.AsBuch(d).Plan); Assert.Equal(0, f.Schreibzugriffe);
            Tap(w, "as-plan-ausfuehren"); Assert.NotNull(w.TryFind<Border>("as-frage")); Assert.Equal(0, f.Schreibzugriffe);
            Tap(w, "as-ja");
            Assert.Equal(1, f.Schreibzugriffe);
            Assert.False(MainWindow.AsBuch(d).Eintraege.First(e => e.Name == "Chat").Aktiv, w.ProgramMessage(AK));
            var s = Assert.Single(MainWindow.AsBuch(d).Sicherungen);
            Assert.True(Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Any(x => x.Contains(Path.Combine("Autostart", "Sicherungen"), StringComparison.OrdinalIgnoreCase)), "Sicherung als Datei");
            Tap(w, "as-s-0-zurueck");
            Assert.Equal(2, f.Schreibzugriffe);
            Assert.True(MainWindow.AsBuch(d).Eintraege.First(e => e.Name == "Chat").Aktiv, w.ProgramMessage(AK));

            // CSV und Vergleich mit dem eigenen Stand
            var csvDatei = Exportiere(w, AK, "csv");
            var csv = File.ReadAllText(csvDatei);
            Assert.Contains("Chat", csv); Assert.Contains("Druckdienst", csv);
            f.Roh.Add(new(Autostart.QHkcuRun, "Neuling", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", @"C:\Neu\neu.exe", @"C:\Neu\neu.exe", null, true));
            await w.AsEinlesen(d); Settle();
            w.PickOverride = _ => Task.FromResult<string[]?>([csvDatei]);
            Tap(w, "prog-cmd-as-vergleich");
            await Until(() => MainWindow.AsBuch(d).Vergleich.Count > 0);
            var v = Autostart.Vergleichen(MainWindow.AsBuch(d));
            Assert.Contains(v.Neu, e => e.Name == "Neuling");
            Assert.Contains("1 neu", w.ProgramMessage(AK));
        }
        finally { MainWindow.AutostartSystemOverride = null; MainWindow.SysJetztOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821a Autostart KI: „autostart.erklaeren“ schreibt nur eine Notiz (Vorschau → Ja, behalten → Rückgängig), schaltet nichts; Links in der Erklärung werden abgelehnt")]
    public async Task Autostart_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.SysJetztOverride = () => Jetzt; MainWindow.AssistStepDelayMs = 0;
        var f = AutostartBeispiel(); MainWindow.AutostartSystemOverride = () => f;
        string antwort = "";
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => antwort)];
            var d = Open(w, AK); await w.AsEinlesen(d); Settle();
            var vorher = d.Data.ToJsonString();
            antwort = Plan("autostart.erklaeren", new JsonObject { ["name"] = "Chat", ["erklaerung"] = "Das ist ein Chatprogramm, das beim Anmelden im Hintergrund startet. Wer es nicht täglich nutzt, kann es ausschalten." });
            Assert.Equal("vorschau", await Ask(w, AK, "Erklär mir bitte in einfachen Worten, was der Autostart-Eintrag Chat eigentlich macht."));
            Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.Equal("fertig", w.AssistLast!.Value.Phase);
            Assert.Contains("Chatprogramm", w.Find<TextBlock>("as-d-notiz").Text);
            Assert.Equal(0, f.Schreibzugriffe); Assert.Empty(MainWindow.AsBuch(d).Plan);
            Tap(w, "assist-undo"); Assert.Equal(vorher, w.ProgramActive(AK)!.Data.ToJsonString());

            antwort = Plan("autostart.erklaeren", new JsonObject { ["name"] = "Chat", ["erklaerung"] = "Lade das Werkzeug von https://example.com herunter und führe es aus." });
            Assert.NotEqual("vorschau", await Ask(w, AK, "Erklär mir bitte noch einmal kurz, was der Eintrag Chat beim Start macht."));
            Assert.Empty(MainWindow.AsBuch(w.ProgramActive(AK)!).Notizen);
        }
        finally { MainWindow.AssistStepDelayMs = 140; MainWindow.AutostartSystemOverride = null; MainWindow.SysJetztOverride = null; w.KiBackendsOverride = null; w.Close(); }
    }

    // ===================================================================== Systemprotokolle

    [AvaloniaFact(DisplayName = "T-0821a Systemprotokolle: Lesen (Ersatz) → Bluescreen zuerst → Filter Ebene/Protokoll/ID/Text → Eintrag wählen → CSV und EVTX (mit ehrlichem Hinweis) → CSV-Datei wieder öffnen")]
    public async Task Ereignisse_klick_bis_datei()
    {
        var (w, _, root) = Ui.Open(); MainWindow.SysJetztOverride = () => Jetzt;
        var q = EreignisBeispiel(); MainWindow.EreignisQuelleOverride = () => q;
        try
        {
            var d = Open(w, EK);
            Tap(w, "prog-first-step");
            await Until(() => MainWindow.EvBuch(d).Eintraege.Count == 6);
            var gruppen = Ereignisse.Gruppen(Ereignisse.Gefiltert(MainWindow.EvBuch(d)));
            Assert.Contains("Bluescreen", gruppen[0].Titel, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Wichtig", w.ProgramMessage(EK));

            // Eintrag wählen → Detail
            Tap(w, "ev-e-0-0");
            Assert.Contains("System", w.Find<TextBlock>("ev-d-kopf").Text);
            Assert.Contains("BugCheck", w.Find<SelectableTextBlock>("ev-d-text").Text);
            Assert.Contains("(+01:00)", w.Find<TextBlock>("ev-d-kopf").Text); // Zeit mit Zeitzone

            // Filter: nur Fehler (Ebene 2) im Protokoll Anwendung
            Assert.Equal([1, 2, 3], MainWindow.EvBuch(d).Filter.Ebenen); // Vorgabe: Kritisch, Fehler, Warnung
            Toggle(w, "ev-ebene-1"); Toggle(w, "ev-ebene-3");
            Assert.Equal([2], MainWindow.EvBuch(d).Filter.Ebenen);
            Toggle(w, "ev-prot-application");
            var sicht = Ereignisse.Gefiltert(MainWindow.EvBuch(d));
            Assert.Equal("Application Error", Assert.Single(sicht).Quelle);
            Tap(w, "ev-filter-weg");
            Tippe(w, "ev-f-ids", "7000, 41");
            Assert.Equal(2, Ereignisse.Gefiltert(MainWindow.EvBuch(d)).Count);
            Tippe(w, "ev-f-ids", "abc");
            Assert.Contains("Zahlen", w.ProgramMessage(EK));
            Tippe(w, "ev-f-ids", "");
            Tippe(w, "ev-f-text", "Druckdienst");
            Assert.Equal(7000, Assert.Single(Ereignisse.Gefiltert(MainWindow.EvBuch(d))).Id);
            Tippe(w, "ev-f-text", "");

            // Ausgaben
            var csvDatei = Exportiere(w, EK, "csv");
            var csv = File.ReadAllText(csvDatei);
            Assert.Contains("BugCheck 0x0000009f", csv); Assert.Contains("Kernel-Power", csv);
            Exportiere(w, EK, "evtx");
            Assert.Contains("Meldungstexte", w.EvEvtxHinweis); Settle();
            Assert.Contains("EVTX-Kopie", w.Find<TextBlock>("prog-status-text").Text);

            // Gespeicherte CSV öffnen (Umlaute und Leerzeichen im Namen)
            var kopie = Path.Combine(root, "Protokoll März Büro.csv"); File.Copy(csvDatei, kopie);
            w.PickOverride = _ => Task.FromResult<string[]?>([kopie]);
            Tap(w, "prog-cmd-ev-datei");
            await Until(() => MainWindow.EvBuch(d).Herkunft.StartsWith("Datei:", StringComparison.Ordinal));
            Assert.Equal(4, MainWindow.EvBuch(d).Eintraege.Count); // die CSV enthält die gefilterten Einträge (Vorgabe ohne „Information“)
            Assert.Contains(MainWindow.EvBuch(d).Eintraege, e => e.Text.Contains("BugCheck 0x0000009f") && e.Quelle == "Microsoft-Windows-WER-SystemErrorReporting" && e.Id == 1001);
            // Von einer Datei gibt es keine EVTX-Kopie – ehrlich gesagt
            var ev = w.Find<Button>("prog-export-evtx"); ev.BringIntoView(); Settle(); RealClick(w, ev); Settle();
            Assert.Contains("dieses PCs", w.ProgramMessage(EK));
        }
        finally { MainWindow.EreignisQuelleOverride = null; MainWindow.SysJetztOverride = null; w.PickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821a Systemprotokolle KI: „ereignis.erklaeren“ speichert die Erklärung beim Eintrag (Vorschau → Ja, behalten → Rückgängig); das Protokoll bleibt unverändert")]
    public async Task Ereignisse_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.SysJetztOverride = () => Jetzt; MainWindow.AssistStepDelayMs = 0;
        var q = EreignisBeispiel(); MainWindow.EreignisQuelleOverride = () => q;
        string antwort = "";
        try
        {
            w.KiBackendsOverride = () => [new FixedKi(_ => antwort)];
            var d = Open(w, EK); await w.EvEinlesen(d); Settle();
            var vorher = d.Data.ToJsonString(); var eintraege = MainWindow.EvBuch(d).Eintraege.Count;
            antwort = Plan("ereignis.erklaeren", new JsonObject { ["quelle"] = "Microsoft-Windows-Kernel-Power", ["id"] = "41", ["erklaerung"] = "Der PC ging aus, ohne vorher ordentlich herunterzufahren – etwa durch Stromausfall oder Festhalten des Einschaltknopfs. Passiert das öfter, Netzteil und Treiber prüfen." });
            Assert.Equal("vorschau", await Ask(w, EK, "Erklär mir bitte in einfachen Worten, was der Eintrag Kernel-Power mit der Nummer 41 bedeutet."));
            Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.Equal("fertig", w.AssistLast!.Value.Phase);
            Assert.Contains("Netzteil", w.Find<TextBlock>("ev-d-ki").Text);
            Assert.Equal(eintraege, MainWindow.EvBuch(d).Eintraege.Count);
            Tap(w, "assist-undo"); Assert.Equal(vorher, w.ProgramActive(EK)!.Data.ToJsonString());
        }
        finally { MainWindow.AssistStepDelayMs = 140; MainWindow.EreignisQuelleOverride = null; MainWindow.SysJetztOverride = null; w.KiBackendsOverride = null; w.Close(); }
    }

    // ===================================================================== Rechte

    static (MainWindow W, string Root) KindOeffnen()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        new UserSettings { Child = true, Name = "Kind" }.Save(root);
        var core = new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher(), offline: false);
        var w = new MainWindow(core, new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser"));
        w.ProgramBand = true; // T-0822/T-0821i: wie Ui.Open – die Klick-Helfer treffen echte Knöpfe der Knopfleiste; Standard „aus“ prüft T0822Menueleiste_Ui
        w.FreigabeConfirm = _ => Task.FromResult(true);
        w.Show(); Settle();
        return (w, root);
    }

    [AvaloniaFact(DisplayName = "T-0821a RechteKern Speicher: Kinderprofil sieht und plant, „Plan ausführen“ verweigert mit klarem Satz – kein Ja-Knopf, nichts verschoben, Audit rbac.denied")]
    public async Task RechteKern_speicher_kind()
    {
        var (w, root) = KindOeffnen(); MainWindow.SysJetztOverride = () => Jetzt;
        var (ordner, gross, _, _) = Testordner(root);
        try
        {
            var d = Open(w, DK);
            w.DcEinstellung(d, "gross", "1"); await w.DcEinlesen(d, ordner); Settle();
            w.DcPlanen(d, gross, "Kind"); w.Show(DK); Settle();
            Tap(w, "dc-tab-plan");
            Assert.False(w.Find<Button>("dc-plan-ausfuehren").IsEnabled); // Knopf aus, mit Satz darunter
            Assert.Contains(w.GetLogicalTexts(), t => t == SystemRechte.NurErwachseneSystem);
            Tap(w, "prog-cmd-dc-ausfuehren"); // auch über das Menüband: klarer Satz, kein Ja-Knopf
            Assert.Null(w.TryFind<Button>("dc-ja"));
            Assert.Contains(SystemRechte.NurErwachseneSystem, w.ProgramMessage(DK));
            Assert.Throws<UnauthorizedAccessException>(() => w.DcFragen(d));
            Assert.Throws<InvalidOperationException>(() => w.DcJa(d));
            Assert.True(File.Exists(gross));
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "rbac.denied" && a.Detail == "speicher.aufraeumen");
        }
        finally { MainWindow.SysJetztOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821a RechteKern Autostart: Kinderprofil liest, ändert aber nichts – „Plan ausführen“ verweigert, Ersatz-System ohne Schreibzugriff")]
    public async Task RechteKern_autostart_kind()
    {
        var (w, _) = KindOeffnen(); MainWindow.SysJetztOverride = () => Jetzt;
        var f = AutostartBeispiel(); MainWindow.AutostartSystemOverride = () => f;
        try
        {
            var d = Open(w, AK); await w.AsEinlesen(d); Settle();
            Assert.Equal(4, MainWindow.AsBuch(d).Eintraege.Count);
            w.AsPlanen(d, MainWindow.AsBuch(d).Eintraege.First(e => e.Name == "Chat").Id, true); w.Show(AK); Settle();
            Assert.False(w.Find<Button>("as-plan-ausfuehren").IsEnabled);
            Assert.Contains(w.GetLogicalTexts(), t => t == SystemRechte.NurErwachseneSystem);
            Tap(w, "prog-cmd-as-ausfuehren");
            Assert.Null(w.TryFind<Button>("as-ja"));
            Assert.Contains(SystemRechte.NurErwachseneSystem, w.ProgramMessage(AK));
            Assert.Throws<UnauthorizedAccessException>(() => w.AsFragen(d));
            Assert.Throws<InvalidOperationException>(() => w.AsJa(d));
            Assert.Equal(0, f.Schreibzugriffe);
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "rbac.denied" && a.Detail == "autostart.aendern");
        }
        finally { MainWindow.AutostartSystemOverride = null; MainWindow.SysJetztOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821a Sicherheit 3: Kinderprofil liest nur freigegebene Ordner – fremder Ordner abgelehnt (rbac.denied), keine Laufwerksknöpfe, keine Temp-Kategorien")]
    public async Task RechteKern_speicher_kind_nur_freigabe()
    {
        var (w, root) = KindOeffnen(); MainWindow.SysJetztOverride = () => Jetzt;
        var aussen = Directory.CreateDirectory(root + "-aussen").FullName; File.WriteAllBytes(Path.Combine(aussen, "fremd.bin"), new byte[2048]);
        try
        {
            var d = Open(w, DK);
            Assert.Null(w.TryFind<Button>("dc-lw-0"));
            Assert.NotNull(w.TryFind<Button>("dc-ordner-knopf")); // eigene Ordner gehen weiter über die Kinder-Dateiauswahl
            await w.DcEinlesen(d, aussen); Settle();
            Assert.Equal(0, MainWindow.DcBuch(d).Dateien);
            Assert.Equal(MainWindow.DcKindNurFreigabe, w.ProgramMessage(DK));
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "rbac.denied" && a.Detail == "speicher.einlesen");
            Assert.Throws<UnauthorizedAccessException>(() => w.DcKategorien(d));
            Assert.Empty(MainWindow.DcBuch(d).Kategorien);
            Tap(w, "dc-tab-sicher");
            Assert.False(w.Find<Button>("dc-kat-pruefen").IsEnabled);
        }
        finally { MainWindow.SysJetztOverride = null; w.Close(); try { Directory.Delete(aussen, true); } catch (IOException e) { Console.WriteLine("Aufräumen: " + e.Message); } }
    }

    [AvaloniaFact(DisplayName = "T-0821a Sicherheit 4/5: die KI löst keine Systemänderung aus – „Ja, ändern“, „Wiederherstellen“, „Ja, in den Papierkorb“ und „Zurückholen“ nur durch den Menschen; Autostart und Protokolle sind sensible Seiten")]
    public async Task Ki_loest_keine_systemaenderung_aus()
    {
        var (w, _, root) = Ui.Open(); MainWindow.SysJetztOverride = () => Jetzt;
        var f = AutostartBeispiel(); MainWindow.AutostartSystemOverride = () => f;
        var (ordner, gross, _, _) = Testordner(root);
        try
        {
            Assert.Contains(AK, MainWindow.ClaudeSensitivePages); Assert.Contains(EK, MainWindow.ClaudeSensitivePages);

            // Autostart
            var a = Open(w, AK); await w.AsEinlesen(a); Settle();
            w.AsPlanen(a, MainWindow.AsBuch(a).Eintraege.First(e => e.Name == "Chat").Id, true); w.AsFragen(a);
            var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => w.KiSchrittAusfuehren(AK, () => w.AsJa(a)));
            Assert.Equal(MainWindow.SysNurMensch, ex.Message);
            Assert.Equal(0, f.Schreibzugriffe);
            Assert.Equal(1, w.AsJa(a)); Assert.Equal(1, f.Schreibzugriffe); // der Mensch darf
            var sid = Assert.Single(MainWindow.AsBuch(w.ProgramActive(AK)!).Sicherungen).Id;
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => w.KiSchrittAusfuehren(AK, () => w.AsWiederherstellen(w.ProgramActive(AK)!, sid)));
            Assert.Equal(1, f.Schreibzugriffe);

            // Speicher
            var d = Open(w, DK); w.DcEinstellung(d, "gross", "1"); await w.DcEinlesen(d, ordner); Settle();
            w.DcPlanen(d, gross, "Test"); w.DcFragen(d);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => w.KiSchrittAusfuehren(DK, () => w.DcJa(d)));
            Assert.True(File.Exists(gross));
            w.DcJa(d); Assert.False(File.Exists(gross));
            var pid = MainWindow.DcBuch(w.ProgramActive(DK)!).Plan.Single(p => p.Status == "papierkorb").Id;
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => w.KiSchrittAusfuehren(DK, () => w.DcZurueck(w.ProgramActive(DK)!, pid)));
            Assert.False(File.Exists(gross));
            w.DcZurueck(w.ProgramActive(DK)!, pid); Assert.True(File.Exists(gross));
        }
        finally { MainWindow.AutostartSystemOverride = null; MainWindow.SysJetztOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821a E2E über die Brücke: Claude klickt „Ja, ändern“, „Wiederherstellen“, „Ja, in den Papierkorb“, „Zurückholen“ – Karte nennt die Wirkung; Nein: nichts geändert; selbst mit Ja ändert die KI nichts (nur der Mensch)")]
    public async Task E2E_systemaenderung_nur_durch_menschen()
    {
        var (w, _, root) = Ui.Open(); MainWindow.SysJetztOverride = () => Jetzt;
        var f = AutostartBeispiel(); MainWindow.AutostartSystemOverride = () => f;
        var (ordner, gross, _, _) = Testordner(root);
        try
        {
            // Autostart: Plan und Vorschau stellt die Person her, Claude soll „Ja, ändern“ drücken
            var a = Open(w, AK); await w.AsEinlesen(a); Settle();
            w.AsPlanen(a, MainWindow.AsBuch(a).Eintraege.First(e => e.Name == "Chat").Id, true); w.AsFragen(a); w.Show(AK); Settle();
            var m = await PlatteE2E.Bridge(w, AK, Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "as-ja", "Autostart-Einträge dieses PCs aus- oder einschalten", ordner);
            Assert.Contains("Ausschalten: Chat", nein.Karte); Assert.Equal(0, f.Schreibzugriffe);
            w.Show(AK); Settle();
            await PlatteE2E.Klick(w, m, "as-ja", ja: true);
            Assert.Equal(0, f.Schreibzugriffe); Assert.Equal(MainWindow.SysNurMensch, w.ProgramMessage(AK));
            w.AsFragen(w.ProgramActive(AK)!); w.AsJa(w.ProgramActive(AK)!); Assert.Equal(1, f.Schreibzugriffe); // die Person selbst
            w.Show(AK); Settle();
            var nein2 = await PlatteE2E.Nein(w, m, "as-s-0-zurueck", "einen gesicherten Autostart-Zustand zurückschreiben", ordner);
            Assert.Contains("Chat", nein2.Karte);
            w.Show(AK); Settle();
            await PlatteE2E.Klick(w, m, "as-s-0-zurueck", ja: true);
            Assert.Equal(1, f.Schreibzugriffe);

            // Speicher
            var d = Open(w, DK); w.DcEinstellung(d, "gross", "1"); await w.DcEinlesen(d, ordner); Settle();
            w.DcPlanen(d, gross, "Test"); w.DcFragen(d); w.Show(DK); Settle();
            m = await PlatteE2E.Bridge(w, DK, Path.Combine(root, "bruecke2"));
            var nein3 = await PlatteE2E.Nein(w, m, "dc-ja", "die Dateien im Aufräum-Plan in den Papierkorb legen", ordner);
            Assert.Contains(Path.GetFileName(gross), nein3.Karte);
            w.Show(DK); Settle();
            await PlatteE2E.Klick(w, m, "dc-ja", ja: true);
            Assert.True(File.Exists(gross)); Assert.Equal(MainWindow.SysNurMensch, w.ProgramMessage(DK));
            w.DcFragen(w.ProgramActive(DK)!); w.DcJa(w.ProgramActive(DK)!); Assert.False(File.Exists(gross)); // die Person selbst
            w.Show(DK); Settle(); Tap(w, "dc-tab-plan");
            var nein4 = await PlatteE2E.Nein(w, m, "dc-plan-0-zurueck", "eine Datei aus dem Papierkorb an ihren alten Platz zurücklegen", ordner);
            Assert.Contains(Path.GetFileName(gross), nein4.Karte);
            w.Show(DK); Settle();
            await PlatteE2E.Klick(w, m, "dc-plan-0-zurueck", ja: true);
            Assert.False(File.Exists(gross));
        }
        finally { PlatteE2E.End(); MainWindow.AutostartSystemOverride = null; MainWindow.SysJetztOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821a Sichtprüfung: Zahlenfelder im Speicher-Inspektor ohne „Datei wählen …“, Filter-Chips der Systemprotokolle gewählt nur mit goldenem Rand (eine goldene Fläche je Ansicht)")]
    public void Sichtpruefung_felder_und_chips()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Open(w, DK, level: UserLevel.Profi);
            foreach (var n in new[] { "dc-e-gross", "dc-e-alt", "dc-e-download", "dc-e-temp", "dc-e-dup" })
                if (w.TryFind<TextBox>(n) is not null) Assert.True(w.TryFind<Button>(n + "-pick") is null, n + ": Zahlenfeld bekam einen Datei-Knopf");
            Assert.NotNull(w.TryFind<TextBox>("dc-e-temp"));

            Open(w, EK, level: UserLevel.Profi);
            var chip = w.Find<ToggleButton>("ev-ebene-1");
            Assert.True(chip.IsChecked);
            // ohne eigene Farbe für „gewählt“ füllt das Fluent-Design den Chip deckend mit der Akzentfarbe (Gold) – dann gäbe es vier goldene Flächen
            Assert.True(chip.Resources.TryGetValue("ToggleButtonBackgroundChecked", out var bg), "Chip ohne eigene Farbe für „gewählt“");
            Assert.True(Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(bg).Color.A < 0x80, "gewählter Chip ist eine deckende Fläche");
        }
        finally { w.Close(); }
    }

    // ===================================================================== Echtlauf

    static string? Beleg() => Environment.GetEnvironmentVariable("TRENDO_T0821A_ECHT") is { Length: > 0 } d ? Directory.CreateDirectory(d).FullName : null;

    [AvaloniaFact(DisplayName = "T-0821a ECHT: lokale KI (Ollama) in allen drei Studios – Aufräumen vorschlagen, Autostart erklären, Ereignis erklären; je Vorschau, „Ja, behalten“, Prüfung, Rückgängig (nur mit TRENDO_T0821A_ECHT; Systemteile bleiben Ersatz)")]
    public async Task Real_local_ki()
    {
        if (Beleg() is not { } beleg) { Assert.Skip("Echtlauf nur mit TRENDO_T0821A_ECHT=<Belegordner> (braucht Ollama mit Modell auf diesem PC)."); return; }
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; MainWindow.SysJetztOverride = () => Jetzt;
        var fa = AutostartBeispiel(); MainWindow.AutostartSystemOverride = () => fa;
        var fe = EreignisBeispiel(); MainWindow.EreignisQuelleOverride = () => fe;
        var (ordner, gross, kopie, _) = Testordner(root);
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
            L($"- Plan ({w.Find<TextBlock>("assist-source").Text?.Trim()}, {sw.Elapsed.TotalSeconds:F0} s): {string.Join(" → ", w.AssistLast!.Value.Steps)}");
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
            w.KiBackendsOverride = () => [new OllamaBackend()];
            Ui.UseRealModels(w);
            _ = w.InstalledModels; Assert.Equal("ollama-api", w.LastModelScan?.Source);
            if (Environment.GetEnvironmentVariable("TRENDO_ASSIST_MODELL") is { Length: > 0 } own) KiModel.Select(w.Core.DataRoot, own, w.Core.Audit);
            var choice = w.KiModelChoice;
            L("# T-0821a ECHT: KI-Fachaktionen in Speicher aufräumen, Autostart aufräumen, Systemprotokolle"); L("");
            L($"Datum: {DateTime.Now:yyyy-MM-dd HH:mm} · KI: Ollama 127.0.0.1:11434 · Modell: {choice.Model} ({choice.Reason})");
            L("Bedienung über die Oberfläche (Vorlage, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt.");
            L("Systemteile sind Ersatz: Testordner im Testbereich, Autostart- und Protokoll-Ersatz im Speicher. Nichts am echten PC geändert.");

            var dd = Open(w, DK);
            w.DcEinstellung(dd, "gross", "1"); await w.DcEinlesen(dd, ordner); Settle();
            await Lauf(DK, "Speicher aufräumen: aufraeumen.vorschlagen", dd, "Schlag mir vor, welche Dateien ich aufräumen kann: die doppelte Kopie der Rechnung und die alte Installationsdatei.", () =>
            {
                var plan = MainWindow.DcBuch(dd).Plan;
                foreach (var p in plan) L($"- Vorgemerkt: {Path.GetFileName(p.Pfad)} ({Speicher.Groesse(p.Bytes)}) – Grund „{p.Grund}“, Status {p.Status}");
                Assert.NotEmpty(plan); Assert.All(plan, p => Assert.Equal("geplant", p.Status));
                Assert.True(File.Exists(gross) && File.Exists(kopie)); // nichts verschoben
            });

            var ad = Open(w, AK); await w.AsEinlesen(ad); Settle();
            await Lauf(AK, "Autostart aufräumen: autostart.erklaeren", ad, "Erklär mir, was der Autostart-Eintrag Chat ist und ob ich ihn brauche.", () =>
            {
                var b = MainWindow.AsBuch(ad); var (id, text) = b.Notizen.Single();
                L($"- Notiz zu „{b.Eintraege.First(e => e.Id == id).Name}“: „{text.ReplaceLineEndings(" ")}“");
                Assert.Null(Autostart.KiTextProblem(text)); Assert.Equal(0, fa.Schreibzugriffe); Assert.Empty(b.Plan);
            });

            var ed = Open(w, EK); await w.EvEinlesen(ed); Settle();
            await Lauf(EK, "Systemprotokolle: ereignis.erklaeren", ed, "Erklär mir den Eintrag Kernel-Power mit der Ereignis-ID 41.", () =>
            {
                var b = MainWindow.EvBuch(ed); var (k, text) = b.Erklaerungen.Single();
                var e = b.Eintraege.First(x => x.Schluessel == k);
                L($"- Erklärung zu „{e.Quelle}“ ({e.Id}): „{text.ReplaceLineEndings(" ")}“");
                Assert.Null(Autostart.KiTextProblem(text)); Assert.Equal(6, b.Eintraege.Count);
            });
            L(""); L("Ergebnis: bestanden.");
        }
        catch (Exception e) { L(""); L("FEHLER: " + e.Message); throw; }
        finally
        {
            File.WriteAllText(Path.Combine(beleg, "echtlauf-lokale-ki.md"), System.Text.RegularExpressions.Regex.Replace(log.ToString(), @"(?i)(users[\\/]+)" + System.Text.RegularExpressions.Regex.Escape(Environment.UserName) + @"(?![a-z0-9])", "$1<user>"), new UTF8Encoding(false));
            MainWindow.AssistStepDelayMs = 140; MainWindow.SysJetztOverride = null; MainWindow.AutostartSystemOverride = null; MainWindow.EreignisQuelleOverride = null;
            w.KiBackendsOverride = null; w.VramOverride = null; w.OllamaTagsOverride = null; w.Close();
        }
    }

    // ---------------- Befund 7: Brücke – Zustimmung und geschwärzte Sicht auch für Programmwerkzeuge ----------------

    static async Task<JsonObject> Ruf(TrendoMcp m, string tool, JsonObject args)
    {
        var t = m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = args } });
        for (var i = 0; i < 3000 && !t.IsCompleted; i++) { Settle(); await Task.Delay(2); }
        Assert.True(t.IsCompleted, tool + ": Schritt endete nicht"); Settle();
        return (await t)!["result"]!.AsObject();
    }
    static bool Fehl(JsonObject r) => (bool)r["isError"]!;
    static string Txt(JsonObject r) => (string)r["content"]![0]!["text"]!;

    [AvaloniaFact(DisplayName = "T-0821a Sicherheit 7: Programmwerkzeuge der Brücke (dokument_lesen, befehl, werkzeug, exportieren, speichern, dokument_setzen) fragen bei Autostart und Systemprotokollen zuerst; „nur für die Person“-Befehle laufen nie über Claude; Export und Speichern nur als geschwärzte Sicht")]
    public async Task Bruecke_programmwerkzeuge_nur_mit_zustimmung_und_sicht()
    {
        var (w, _, root) = Ui.Open(); MainWindow.SysJetztOverride = () => Jetzt;
        var f = AutostartBeispiel();
        const string Geheim = "ghp_Abcdefghijklmnopqrstuvwxyz0123456789";
        f.Roh.Add(new(Autostart.QHkcuRun, "Sync", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", "\"C:\\Tools\\sync.exe\" --token=" + Geheim + " --password Kennwort7x", @"C:\Tools\sync.exe", null, true));
        MainWindow.AutostartSystemOverride = () => f;
        var q = EreignisBeispiel();
        q.Protokolle["Application"].Add(E("Application", 1, 2, "Sync", 9, "Anmeldung fehlgeschlagen: password=Kennwort8y für https://erika:Kennwort9z@example.org"));
        MainWindow.EreignisQuelleOverride = () => q;
        var gefragt = new List<string>(); var privatJa = false;
        w.ClaudeConsentOverride = frage => { gefragt.Add(frage); return Task.FromResult(privatJa && frage.Contains("mit privaten Inhalten", StringComparison.Ordinal)); };
        try
        {
            var a = Open(w, AK); await w.AsEinlesen(a); Settle();
            var e = Open(w, EK); await w.EvEinlesen(e); Settle();
            Open(w, DK); // Claude steht auf einer anderen Seite und nennt das Programm nur im Argument
            var ordner = Path.Combine(root, "bruecke-b7"); Directory.CreateDirectory(ordner);
            var m = w.ClaudeBridgeForTest(ordner, DK);
            var lesbar = f.Lesen().Count;

            // a) die Person sagt Nein zur privaten Seite: kein Werkzeug liefert Daten oder schreibt etwas
            foreach (var key in new[] { AK, EK })
            {
                foreach (var (tool, args) in new (string, JsonObject)[]
                         {
                             ("dokument_lesen", new() { ["programm"] = key }),
                             ("befehl", new() { ["programm"] = key, ["name"] = key == AK ? "as-einlesen" : "ev-einlesen" }),
                             ("exportieren", new() { ["programm"] = key, ["format"] = "csv", ["datei"] = "liste.csv" }),
                             ("speichern", new() { ["programm"] = key }),
                             ("dokument_setzen", new() { ["programm"] = key, ["pfad"] = "notizen", ["wert"] = new JsonObject() }),
                             ("werkzeug", new() { ["programm"] = key, ["name"] = "x" }),
                         })
                {
                    gefragt.Clear();
                    var r = await Ruf(m, tool, args);
                    Assert.True(Fehl(r), $"{key}/{tool} lief ohne Zustimmung: {Txt(r)}");
                    Assert.Contains("Nicht bestätigt", Txt(r));
                    Assert.Contains(gefragt, x => x.Contains(key, StringComparison.Ordinal) && x.Contains("mit privaten Inhalten", StringComparison.Ordinal));
                }
            }
            Assert.Empty(Directory.EnumerateFiles(ordner, "*", SearchOption.AllDirectories));

            // b) mit Ja zur privaten Seite: „nur für die Person“-Befehle bleiben gesperrt
            privatJa = true;
            var nurPerson = await Ruf(m, "befehl", new JsonObject { ["programm"] = AK, ["name"] = "as-einlesen" });
            Assert.True(Fehl(nurPerson), "as-einlesen lief über Claude: " + Txt(nurPerson));
            var nurPerson2 = await Ruf(m, "befehl", new JsonObject { ["programm"] = EK, ["name"] = "Protokolle lesen" });
            Assert.True(Fehl(nurPerson2), "ev-einlesen lief über Claude: " + Txt(nurPerson2));

            // c) Export und Speichern schreiben nur die geschwärzte Sicht in den Projektordner, nie die Rohdaten
            var csv = await Ruf(m, "exportieren", new JsonObject { ["programm"] = AK, ["format"] = "csv", ["datei"] = "autostart.csv" });
            Assert.False(Fehl(csv), Txt(csv));
            var csv2 = await Ruf(m, "exportieren", new JsonObject { ["programm"] = EK, ["format"] = "csv", ["datei"] = "ereignisse.csv" });
            Assert.False(Fehl(csv2), Txt(csv2));
            var evtx = await Ruf(m, "exportieren", new JsonObject { ["programm"] = EK, ["format"] = "evtx", ["datei"] = "kopie.evtx" });
            Assert.True(Fehl(evtx), "EVTX (Rohdaten) ging über Claude: " + Txt(evtx));
            var sp = await Ruf(m, "speichern", new JsonObject { ["programm"] = AK });
            Assert.False(Fehl(sp), Txt(sp));
            var sp2 = await Ruf(m, "speichern", new JsonObject { ["programm"] = EK });
            Assert.False(Fehl(sp2), Txt(sp2));
            Assert.Null(w.ProgramActive(AK)!.Path); Assert.Null(w.ProgramActive(EK)!.Path); // das Original speichert nur die Person
            var dateien = Directory.EnumerateFiles(ordner, "*", SearchOption.AllDirectories).ToList();
            Assert.True(dateien.Count >= 4, "zu wenig Dateien: " + string.Join(", ", dateien.Select(Path.GetFileName)));
            Assert.DoesNotContain(dateien, x => x.EndsWith(".evtx", StringComparison.OrdinalIgnoreCase));
            foreach (var datei in dateien)
            {
                var inhalt = File.ReadAllText(datei);
                foreach (var g in new[] { Geheim, "Kennwort7x", "Kennwort8y", "Kennwort9z", "--token" }) Assert.DoesNotContain(g, inhalt);
            }
            Assert.Contains(dateien, x => File.ReadAllText(x).Contains("sync.exe", StringComparison.OrdinalIgnoreCase)); // die Sicht ist nicht leer

            // d) die Arbeitsdatei des Claude-Chats (.tdoc mit Rohdaten) entsteht für diese Programme nicht
            Assert.False(w.ClaudeArbeitsdateiErlaubt(AK)); Assert.False(w.ClaudeArbeitsdateiErlaubt(EK)); Assert.False(w.ClaudeArbeitsdateiErlaubt(DK));
            Assert.Equal(lesbar, f.Lesen().Count); Assert.Equal(0, f.Schreibzugriffe);
        }
        finally { w.ClaudeConsentOverride = null; MainWindow.AutostartSystemOverride = null; MainWindow.EreignisQuelleOverride = null; MainWindow.SysJetztOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821a Sicherheit 7: andere Programme bleiben gleich – ohne private Seite keine Rückfrage, Lesen und Speichern wie bisher, Arbeitsdatei erlaubt")]
    public async Task Bruecke_andere_programme_unveraendert()
    {
        var (w, _, root) = Ui.Open();
        var gefragt = new List<string>();
        w.ClaudeConsentOverride = frage => { gefragt.Add(frage); return Task.FromResult(false); };
        try
        {
            var key = MainWindow.Programs.Keys.First(k => !MainWindow.ClaudeSensitivePages.Contains(k) && !w.AssistLocalOnly(k) && MainWindow.Programs[k].KiView is null && MainWindow.Programs[k].Templates.Any(t => t.Id == "leer"));
            Open(w, key);
            var ordner = Path.Combine(root, "bruecke-b7b"); Directory.CreateDirectory(ordner);
            var m = w.ClaudeBridgeForTest(ordner, key);
            var lesen = await Ruf(m, "dokument_lesen", new JsonObject { ["programm"] = key });
            Assert.False(Fehl(lesen), Txt(lesen));
            var sp = await Ruf(m, "speichern", new JsonObject { ["programm"] = key });
            Assert.False(Fehl(sp), Txt(sp));
            Assert.Equal(w.ProgramActive(key)!.Path, Directory.EnumerateFiles(ordner, "*", SearchOption.AllDirectories).Single()); // wie bisher: das Dokument selbst
            Assert.Empty(gefragt);
            Assert.True(w.ClaudeArbeitsdateiErlaubt(key));
        }
        finally { w.ClaudeConsentOverride = null; w.Close(); }
    }
}
