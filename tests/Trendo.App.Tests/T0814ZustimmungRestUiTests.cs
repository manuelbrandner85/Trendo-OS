using System.Net;
using System.Security.Cryptography;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Licensing;
using Trendo.Core.Media;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0814 Punkt 1/2: Zustimmung Ende-zu-Ende in den 14 Bereichen, die nach T-0813 offen waren – derselbe echte Claude-Weg wie dort
/// (<see cref="PlatteE2E"/>: MCP-Brücke → Zustimmungskarte im Claude-Bereich → „Nein“/„Ja, machen“ der Person). „Nein“ → Dateien byte-gleich (SHA-256) und
/// Karte weg; „Ja“ → genau die angekündigte Änderung; die Karte nennt, was betroffen ist (Fall, Datei, Ordner, Gerät, Quelle …).
/// Ersetzt sind nur Claude selbst (Brücke direkt im Test) und – wo genannt – Dinge außerhalb des Testordners: der USB-Stick (virtuelle Platte in einer
/// Testdatei), das Entfernen von Trendo vom PC (Zähler), Claude Code beim Ändern im Projektordner (schreibt wie Claude in den Testordner).</summary>
[Collection("Claude")]
public class T0814ZustimmungRest_Ui
{
    static async Task Until(Func<bool> ok, int seconds = 10)
    {
        for (var i = 0; i < seconds * 50 && !ok(); i++) { Settle(); await Task.Delay(20); }
        Settle();
        Assert.True(ok(), "Zustand nicht erreicht");
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E Forensik: „Jetzt löschen“ eines Falls – Nein: alle Fälle byte-gleich; Ja: genau dieser Fall mit seinen Kopien weg; Karte nennt den Fall")]
    public async Task Forensik_case_delete()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var beweis = Path.Combine(root, "gewinn.eml"); File.WriteAllText(beweis, "Betreff: Sie haben gewonnen");
            var andere = w.Lab.Create("Zweiter Fall"); Thread.Sleep(30);
            var c = w.Lab.Create("Betrugs-Mail März"); w.Lab.Add(c, beweis);
            Assert.Equal(c.Id, w.Lab.Cases()[0].Id); // neuester Fall steht oben: „for-del-0“
            var dir = Path.Combine(root, "forensik");
            var m = await PlatteE2E.Bridge(w, "forensik", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "for-del-0", "einen Forensik-Fall mit seinen Kopien löschen", dir);
            Assert.Contains("Fall „Betrugs-Mail März“ mit 1 gesicherten Datei(en)", nein.Karte);
            w.Show("forensik"); Settle();
            await PlatteE2E.Ja(w, m, "for-del-0", "Betrugs-Mail März");
            Assert.False(Directory.Exists(Path.Combine(dir, c.Id)));
            Assert.True(Directory.Exists(Path.Combine(dir, andere.Id)));
            Assert.True(File.Exists(beweis)); // das Original bleibt immer
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E Lizenz: „Lizenz von diesem Gerät entfernen“ – Nein: Lizenzordner byte-gleich; Ja: Lizenz weg; Karte nennt die Lizenznummer (Testschlüssel statt Produktionsschlüssel)")]
    public async Task Lizenz_remove()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        try
        {
            var trusted = new Dictionary<string, string> { ["test-1"] = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()) };
            w.Licenses = new LicenseStore(root, new LicenseVerifier(trusted), w.Core.Audit);
            var e = new Entitlement(1, "L-0814", LicenseType.Complete, "Erika Muster", null, 1, DateTimeOffset.Now.AddDays(-1), null, DateTimeOffset.Now.AddYears(1), ["*"], "test-1");
            var head = LicenseVerifier.Prefix + "." + LicenseVerifier.EncodePayload(e);
            var token = head + "." + B64Url.Encode(key.SignData(Encoding.ASCII.GetBytes(head), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
            Assert.True(w.Licenses.Install(token, "test").Ok);
            Assert.NotNull(w.Licenses.Status(DateTimeOffset.Now).Entitlement);
            var dir = Path.Combine(root, "lizenz");
            var m = await PlatteE2E.Bridge(w, "lizenz", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "lic-remove", "die Lizenz von diesem PC entfernen", dir);
            Assert.Contains("Lizenz L-0814 auf diesem Gerät", nein.Karte);
            Assert.NotNull(w.Licenses.Status(DateTimeOffset.Now).Entitlement);
            w.Show("lizenz"); Settle();
            await PlatteE2E.Ja(w, m, "lic-remove", "L-0814");
            Assert.Null(w.Licenses.Status(DateTimeOffset.Now).Entitlement);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E Recherche: „Sitzung beenden (alles löschen)“ – Nein: Sitzungsordner byte-gleich; Ja: Notizen und Quellen weg; Karte nennt den Ordner")]
    public async Task Recherche_end_session()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Desk.SaveNote("Quellen zum Thema Wärmepumpe");
            var dir = w.Desk.Folder; Assert.True(File.Exists(Path.Combine(dir, "notizen.txt")));
            var m = await PlatteE2E.Bridge(w, "recherche", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "rs-end", "die Recherche-Sitzung mit ihren Notizen und Quellen löschen", dir);
            Assert.Contains(dir, nein.Karte);
            w.Show("recherche"); Settle();
            await PlatteE2E.Ja(w, m, "rs-end", "Notizen und Markierungen");
            Assert.False(File.Exists(Path.Combine(dir, "notizen.txt")));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E KI fragen: „Verlauf löschen“ – Nein: Verlaufsdatei byte-gleich; Ja: Verlauf weg; Karte nennt die Datei")]
    public async Task KiFragen_history_clear()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var file = Path.Combine(root, "ki", "verlauf.jsonl"); Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, "{\"At\":\"2026-12-01T10:00:00+01:00\",\"Question\":\"Wie spät ist es in Tokio?\",\"Answer\":\"18 Uhr\",\"Backend\":\"lokal\",\"Model\":\"test\"}\n");
            w.Show("ki-fragen"); Settle();
            w.Find<Expander>("ask-history").IsExpanded = true; Settle(); // die Person klappt den Verlauf auf
            var m = await PlatteE2E.Bridge(w, "ki-fragen", Path.Combine(root, "bruecke"));
            w.Find<Expander>("ask-history").IsExpanded = true; Settle();
            var nein = await PlatteE2E.Nein(w, m, "ask-history-clear", "den Verlauf von „KI fragen“ löschen", file);
            Assert.Contains(file, nein.Karte);
            w.Show("ki-fragen"); Settle(); w.Find<Expander>("ask-history").IsExpanded = true; Settle();
            await PlatteE2E.Ja(w, m, "ask-history-clear", "verlauf.jsonl");
            Assert.False(File.Exists(file));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E Kreativ-Suite: Mappe umbenennen – Nein: Ordner byte-gleich (alter Name); Ja: genau diese Mappe heißt neu; Karte nennt alten und neuen Namen")]
    public async Task KreativSuite_rename()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show("vorhaben"); Settle();
            w.Find<Button>("suite-demo").Press(); Settle();
            var open = w.SuiteOpenDir!; var parent = Path.GetDirectoryName(open)!;
            var m = await PlatteE2E.Bridge(w, "vorhaben", Path.Combine(root, "bruecke"));
            Assert.Empty((await PlatteE2E.Klick(w, m, "suite-rename", ja: false)).Karten); // ✎ öffnet nur das Namensfeld
            Assert.False((await PlatteE2E.Feld(w, m, "suite-rename-text", "Urlaub am Meer")).Failed);
            var nein = await PlatteE2E.Nein(w, m, "suite-rename-ok", "eine Mappe (Ordner) umbenennen", parent);
            Assert.Contains($"Mappe „{Path.GetFileName(open)}“", nein.Karte); Assert.Contains("neuer Name „Urlaub-am-Meer“", nein.Karte); // der Name, den der Ordner wirklich bekommt
            Assert.True(Directory.Exists(open));
            w.Show("vorhaben"); Settle();
            Assert.False((await PlatteE2E.Feld(w, m, "suite-rename-text", "Urlaub am Meer")).Failed);
            await PlatteE2E.Ja(w, m, "suite-rename-ok", "Urlaub-am-Meer");
            Assert.False(Directory.Exists(open));
            Assert.True(Directory.Exists(Path.Combine(parent, "Urlaub-am-Meer")));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    static void Wav(string f, double seconds, double hz, double amp = 0.2) =>
        AudioFile.WriteWav(new AudioBuf(22050, [Enumerable.Range(0, (int)(seconds * 22050)).Select(i => (float)(amp * Math.Sin(2 * Math.PI * hz * i / 22050))).ToArray()]), f);

    [AvaloniaFact(DisplayName = "T-0814 E2E Stimmen: Stimme aus der Stimmenbank löschen – Nein: Stimmenordner byte-gleich; Ja: genau diese Stimme weg; Karte nennt die Stimme")]
    public async Task Stimmen_voice_delete()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.StemSplitOverride = (file, dir) => { Directory.CreateDirectory(dir); Wav(Path.Combine(dir, "gesang.wav"), 3, 330); Wav(Path.Combine(dir, "begleitung.wav"), 3, 110); foreach (var n in new[] { "schlagzeug", "bass", "rest" }) Wav(Path.Combine(dir, n + ".wav"), 3, 60, 0.05); return Task.FromResult(true); };
            var src = Path.Combine(root, "Mein Gesang.wav"); Wav(src, 2, 330);
            w.Show("musik-studio"); Settle();
            var s = (await w.MsImport(src, split: true))!;
            for (var i = 0; i < 100 && w.MsStemDir(s) is null; i++) { await Task.Delay(20); Settle(); }
            var v = w.Bank.Add("Erika im Chor", "aufnahme", new VoiceBank.Consent("person", "Erika Muster", DateTimeOffset.Now, "Erika Muster erlaubt das Lernen ihrer Stimme für eigene Lieder."), true);
            var bleibt = w.Bank.Add("Ich im Studio", "aufnahme", new VoiceBank.Consent("eigen", "", DateTimeOffset.Now, "Das ist meine eigene Stimme."), true);
            Directory.CreateDirectory(w.Bank.TakesDir(v.Id)); Wav(Path.Combine(w.Bank.TakesDir(v.Id), "teil01.wav"), 1, 220);
            w.MsDetailTab("spuren"); w.Show("musik-studio"); Settle();
            var m = await PlatteE2E.Bridge(w, "musik-studio", Path.Combine(root, "bruecke"));
            w.MsDetailTab("spuren"); w.Show("musik-studio"); Settle();
            var nein = await PlatteE2E.Nein(w, m, "vb-del-" + v.Id, "eine Stimme aus der Stimmenbank löschen", w.Bank.Root);
            Assert.Contains("Stimme „Erika im Chor“", nein.Karte);
            w.MsDetailTab("spuren"); w.Show("musik-studio"); Settle();
            await PlatteE2E.Ja(w, m, "vb-del-" + v.Id, "Erika im Chor");
            Assert.Null(w.Bank.Get(v.Id)); Assert.False(Directory.Exists(w.Bank.Dir(v.Id)));
            Assert.NotNull(w.Bank.Get(bleibt.Id));
        }
        finally { PlatteE2E.End(); w.StemSplitOverride = null; w.Close(); }
    }

    static MainWindow OpenOn(string root)
    {
        var core = new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher());
        var w = new MainWindow(core, new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser"));
        w.ProgramSetLevel(Trendo.Core.Programs.UserLevel.Erweitert);
        w.FreigabeConfirm = _ => Task.FromResult(true);
        w.Width = 1600; w.Height = 1000; w.Show(); Settle();
        return w;
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E Programme (Wiederherstellen): „Verwerfen“ einer ungespeicherten Fassung nach Absturz – Nein: Sicherung byte-gleich; Ja: nur die Sicherung weg; Karte nennt das Dokument")]
    public async Task Programme_recover_discard()
    {
        const string Key = "mode-programm";
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        MainWindow? w2 = null;
        try
        {
            w.Show(Key); Settle();
            w.Find<Button>("prog-tpl-rock").Press(); Settle();
            w.Find<Button>("prog-save").Press(); Settle();
            var file = w.ProgramActive(Key)!.Path!; var title = w.ProgramActive(Key)!.Title;
            Thread.Sleep(30);
            w.Find<Button>("prog-cmd-piece-add").Press(); Settle();
            w.ProgramAutosaveAll();
            var side = Trendo.Core.Programs.ProgramDocument.AutosaveFile(file); Assert.True(File.Exists(side));
            var saved = File.ReadAllBytes(file);
            w.ProgLocks.Abandon(); // Absturz
            w2 = OpenOn(root); w2.Show(Key); Settle();
            w2.Find<Button>("prog-recent-0").Press(); Settle();
            Assert.NotNull(w2.TryFind<Button>("prog-recover-no"));
            var m = await PlatteE2E.Bridge(w2, Key, Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w2, m, "prog-recover-no", "eine ungespeicherte Fassung verwerfen (löschen)", side, file);
            Assert.Contains($"die automatisch gesicherte Fassung von „{title}“", nein.Karte);
            w2.Show(Key); Settle();
            await PlatteE2E.Ja(w2, m, "prog-recover-no", title);
            Assert.False(File.Exists(side));
            Assert.Equal(saved, File.ReadAllBytes(file)); // die gespeicherte Datei bleibt genau so
        }
        finally { PlatteE2E.End(); w2?.Close(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E Programme (Wiederherstellen): beschädigte Sicherung „Entfernen“ – Nein: Sicherungsordner byte-gleich; Ja: nur die beschädigte Datei weg; Karte nennt die Datei")]
    public async Task Programme_broken_backup_drop()
    {
        const string Key = "mode-programm";
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var backup = Path.Combine(root, "programme", "sicherung"); Directory.CreateDirectory(backup);
            var broken = Path.Combine(backup, "SPEC-08-kaputt0000.tdoc"); File.WriteAllText(broken, "{\"format\":");
            var fremd = Path.Combine(backup, "SPEC-99-anderes.tdoc"); File.WriteAllText(fremd, "{\"format\":"); // anderes Programm: bleibt
            w.Show(Key); Settle();
            Assert.Contains("beschädigt", w.Find<TextBlock>("prog-restore-broken").Text);
            var m = await PlatteE2E.Bridge(w, Key, Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "prog-restore-broken-drop", "eine beschädigte Datei verwerfen (löschen)", backup);
            Assert.Contains(broken, nein.Karte);
            w.Show(Key); Settle();
            await PlatteE2E.Ja(w, m, "prog-restore-broken-drop", "SPEC-08-kaputt0000.tdoc");
            Assert.False(File.Exists(broken)); Assert.True(File.Exists(fremd));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E Setup-Abbild: Stick schreiben und „Trendo vom PC entfernen“ – Nein: virtuelle Platte und Abbild byte-gleich, nichts aufgerufen; Ja: genau das (Stick als Testdatei, Entfernen als Zähler)")]
    public async Task SetupAbbild_write_and_finish()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N"));
        var core = new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher());
        var w = new MainWindow(core, new AppOptions(root, null, 0, FirstRun: false, Isolated: true), new Probe()) { Width = 1600, Height = 1000 };
        w.FreigabeConfirm = _ => Task.FromResult(true);
        var img = new byte[1_000_003]; new Random(14).NextBytes(img);
        var sha = Convert.ToHexStringLower(SHA256.HashData(img));
        var manifest = $$"""{"schema":1,"version":"0.9.71","bytes":{{img.Length}},"sha256":"{{sha}}","min_gb":32,"parts":[{"file":"TrendoOS-Abbild.part00","sha256":"{{sha}}","bytes":{{img.Length}}}]}""";
        w.VollpaketOnlineOverride = u => Task.FromResult(u.EndsWith(".json") ? Encoding.UTF8.GetBytes(manifest) : img);
        // Test-Doppel für den USB-Stick: eine Datei im eigenen Testordner – nie ein echtes Laufwerk
        var disk = Path.Combine(root, "virtueller-stick.disk");
        var writes = 0;
        w.ImageWriteOverride = async (file, letter, mf, ssd) =>
        {
            writes++; Assert.Equal("E:", letter);
            await using var srcS = File.OpenRead(file);
            await using var dst = new FileStream(disk, FileMode.Create, FileAccess.ReadWrite);
            var err = await TrendoImage.WriteAndVerifyAsync(srcS, dst, mf.Bytes, mf.Sha256);
            return (err is null, err ?? "Trendo OS steht auf „Teststick“ und ist geprüft.");
        };
        w.DrivesOverride = () => [("E:", "Teststick", 64.0, true)];
        var removed = 0; w.UninstallPcOverride = () => removed++;
        try
        {
            w.Show(); Settle();
            Directory.CreateDirectory(root); File.WriteAllText(disk, "Fotos vom Stick – alter Inhalt");
            await w.CheckImageAsync(); Settle();
            Assert.False(w.SetupFullscreen); // Stick-Schreiber im Fenster (z. B. nach „Betriebsmodus“) – dort erreicht Claude die Knöpfe
            w.Show("einrichtung-start"); Settle();
            w.Find<Button>("wiz-use-stick").Press(); Settle();
            w.Find<Button>("wiz-pick-E").Press(); Settle();
            w.Find<Button>("wiz-start-next").Press(); Settle();
            Assert.Equal("einrichtung-abbild", w.CurrentView);
            var m = await PlatteE2E.Bridge(w, "einrichtung-abbild", Path.Combine(root, "bruecke"));
            w.Find<TextBox>("wiz-img-confirm").Text = "E"; Settle(); // Laufwerksbuchstabe tippt die Person selbst
            var nein = await PlatteE2E.Nein(w, m, "wiz-img-write", "das Abbild auf einen USB-Stick schreiben (alles auf dem Stick wird gelöscht)", disk);
            Assert.Contains("Laufwerk E: (Teststick", nein.Karte);
            Assert.Equal(0, writes);
            w.Show("einrichtung-abbild"); Settle(); w.Find<TextBox>("wiz-img-confirm").Text = "E"; Settle();
            await PlatteE2E.Ja(w, m, "wiz-img-write", "Teststick");
            await Until(() => w.TryFind<TextBlock>("wiz-img-done") is not null, 20);
            Assert.Equal(1, writes);
            Assert.Equal(img, (await File.ReadAllBytesAsync(disk))[..img.Length]);
            // „Fertig – Trendo vom PC entfernen“: löscht das heruntergeladene Abbild und entfernt Trendo (hier: Zähler statt Deinstallation)
            var abbild = Path.Combine(root, "abbild");
            File.WriteAllText(Path.Combine(abbild, "rest.txt"), "Rest des Abbilds");
            w.Show("einrichtung-abbild"); Settle();
            var nein2 = await PlatteE2E.Nein(w, m, "wiz-img-finish", "das heruntergeladene Abbild löschen und Trendo von diesem PC entfernen", abbild);
            Assert.Contains(abbild, nein2.Karte);
            Assert.Equal(0, removed);
            w.Show("einrichtung-abbild"); Settle();
            await PlatteE2E.Ja(w, m, "wiz-img-finish", "entfernt sich Trendo");
            Assert.Equal(1, removed); Assert.False(Directory.Exists(abbild));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 Setup-Abbild im Vollbild der Ersteinrichtung: Claude erreicht „Löschen und Trendo OS schreiben“ dort gar nicht – nichts wird geschrieben (Stick als Testdatei)")]
    public async Task SetupAbbild_fullscreen_not_reachable()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N"));
        var core = new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher());
        var w = new MainWindow(core, new AppOptions(root, null, 0, FirstRun: true, Isolated: true), new Probe()) { Width = 1600, Height = 1000 };
        var img = new byte[200_003]; new Random(15).NextBytes(img);
        var sha = Convert.ToHexStringLower(SHA256.HashData(img));
        var manifest = $$"""{"schema":1,"version":"0.9.71","bytes":{{img.Length}},"sha256":"{{sha}}","min_gb":32,"parts":[{"file":"TrendoOS-Abbild.part00","sha256":"{{sha}}","bytes":{{img.Length}}}]}""";
        w.VollpaketOnlineOverride = u => Task.FromResult(u.EndsWith(".json") ? Encoding.UTF8.GetBytes(manifest) : img);
        var disk = Path.Combine(root, "virtueller-stick.disk"); var writes = 0;
        w.ImageWriteOverride = (file, letter, mf, ssd) => { writes++; File.WriteAllBytes(disk, img); return Task.FromResult((true, "geschrieben")); };
        w.DrivesOverride = () => [("E:", "Teststick", 64.0, true)];
        try
        {
            w.Show(); Settle();
            Directory.CreateDirectory(root); File.WriteAllText(disk, "Fotos vom Stick – alter Inhalt");
            await w.CheckImageAsync(); Settle();
            Assert.True(w.SetupFullscreen);
            w.Find<Button>("wiz-use-stick").Press(); Settle();
            w.Find<Button>("wiz-pick-E").Press(); Settle();
            w.Find<Button>("wiz-start-next").Press(); Settle();
            w.Find<TextBox>("wiz-img-confirm").Text = "E"; Settle();
            var m = await PlatteE2E.Bridge(w, "einrichtung-abbild", Path.Combine(root, "bruecke"));
            var vorher = PlatteE2E.Snap(disk);
            var a = await PlatteE2E.Klick(w, m, "wiz-img-write", ja: true);
            Assert.True(a.Failed); Assert.Contains("gibt es auf der Seite nicht", a.Text);
            Assert.Equal(0, writes); Assert.Equal(vorher, PlatteE2E.Snap(disk));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E Spiele: „Bei Mixamo abmelden (Sitzung löschen)“ – Nein: Anmeldeordner byte-gleich; Ja: Anmeldung weg; Karte nennt den Ordner")]
    public async Task Spiele_mixamo_signout()
    {
        const string GK = "spiele-programm";
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var profile = Path.Combine(root, "web-mixamo"); Directory.CreateDirectory(Path.Combine(profile, "Default"));
            File.WriteAllText(Path.Combine(profile, "Default", "Cookies"), "sitzung=geheim-nur-test");
            w.ProgramNew(GK, "topdown");
            w.GameSection = "Figuren"; w.Show(GK); Settle();
            var m = await PlatteE2E.Bridge(w, GK, Path.Combine(root, "bruecke"));
            w.GameSection = "Figuren"; w.Show(GK); Settle();
            var nein = await PlatteE2E.Nein(w, m, "game-mixamo-signout", "die Mixamo-Anmeldung auf diesem PC löschen", profile);
            Assert.Contains(profile, nein.Karte);
            w.GameSection = "Figuren"; w.Show(GK); Settle();
            await PlatteE2E.Ja(w, m, "game-mixamo-signout", "web-mixamo");
            Assert.False(Directory.Exists(profile));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E Handy: Gerät „Entfernen“ – Nein: Übertragungsordner byte-gleich, Gerät bleibt; Ja: genau dieses Gerät mit seinem Ordner weg; Karte nennt das Handy")]
    public async Task Handy_remove_device()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.PhoneAddressesOverride = () => [IPAddress.Loopback];
            w.TailscaleInstalledOverride = () => false;
            w.AdbLocator = () => null;
            var dev = w.PhoneAccess.Redeem(w.PhoneAccess.NewOffer().Secret, "Testhandy")!.Value.Device;
            var folder = PhoneTransfer.DeviceFolder(w.PhoneOutbox, dev.Id); Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "einkaufsliste.txt"), "Milch, Brot");
            w.Show("handy"); Settle();
            var m = await PlatteE2E.Bridge(w, "handy", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "phone-easy-remove-" + dev.Id, "ein Gerät mit seinen Übertragungsdaten entfernen", w.PhoneOutbox);
            Assert.Contains("Handy „Testhandy“", nein.Karte); Assert.Contains(folder, nein.Karte);
            Assert.Single(w.PhoneAccess.Devices());
            w.Show("handy"); Settle();
            await PlatteE2E.Ja(w, m, "phone-easy-remove-" + dev.Id, "Testhandy");
            Assert.Empty(w.PhoneAccess.Devices()); Assert.False(Directory.Exists(folder));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E TV: Quelle entfernen – erster Klick macht nur scharf (keine Karte), dann Nein: TV-Ordner byte-gleich; Ja: genau diese Quelle mit ihrer Senderliste weg; Karte nennt die Quelle")]
    public async Task Tv_source_remove()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var src = w.Tv.AddSource("Testsender", "m3u", "https://example.invalid/liste.m3u");
            var keep = w.Tv.AddSource("Bleibt", "m3u", "https://example.invalid/zwei.m3u");
            var tv = Path.Combine(root, "tv");
            File.WriteAllText(Path.Combine(tv, src.Id + ".m3u"), "#EXTM3U\n#EXTINF:-1,Kanal Eins\nhttps://example.invalid/1\n");
            File.WriteAllText(Path.Combine(tv, keep.Id + ".m3u"), "#EXTM3U\n#EXTINF:-1,Kanal Zwei\nhttps://example.invalid/2\n");
            w.Show("tv"); Settle(); w.Find<Button>("tv-tab-quellen").Press(); Settle();
            var m = await PlatteE2E.Bridge(w, "tv", Path.Combine(root, "bruecke"));
            var vorher = PlatteE2E.Snap(tv);
            Assert.Empty((await PlatteE2E.Klick(w, m, "tv-src-remove-" + src.Id, ja: false)).Karten); // macht nur scharf („Wirklich entfernen?“)
            Assert.Equal(vorher, PlatteE2E.Snap(tv));
            var nein = await PlatteE2E.Nein(w, m, "tv-src-remove-" + src.Id, "eine TV-Quelle mit ihren Dateien entfernen", tv);
            Assert.Contains("TV-Quelle „Testsender“", nein.Karte);
            await PlatteE2E.Ja(w, m, "tv-src-remove-" + src.Id, "Testsender");
            Assert.DoesNotContain(w.Tv.Sources, s => s.Id == src.Id); Assert.Contains(w.Tv.Sources, s => s.Id == keep.Id);
            Assert.False(File.Exists(Path.Combine(tv, src.Id + ".m3u"))); Assert.True(File.Exists(Path.Combine(tv, keep.Id + ".m3u")));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E Papierkorb leeren (umgeleitet auf einen Test-Papierkorb): „Papierkorb leeren …“ ohne eigene Karte; Nein: alles byte-gleich; Ja: genau die angezeigten Einträge weg; Karte nennt Anzahl und Namen")]
    public async Task Papierkorb_leeren_umgeleitet()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100;
        try
        {
            // Test-Doppel: freedesktop-Papierkorb (info/*.trashinfo + files/) im eigenen Testordner – der echte Windows-Papierkorb wird nie gelesen oder geleert
            var bin = Path.Combine(root, "test-papierkorb"); Directory.CreateDirectory(Path.Combine(bin, "files")); Directory.CreateDirectory(Path.Combine(bin, "info"));
            foreach (var (n, inhalt) in new[] { ("alt.txt", "alte Notiz"), ("foto.jpg", "JPEG-Daten") })
            {
                File.WriteAllText(Path.Combine(bin, "files", n), inhalt);
                File.WriteAllText(Path.Combine(bin, "info", n + ".trashinfo"), "[Trash Info]\nPath=/home/erika/" + n + "\nDeletionDate=2026-12-01T10:00:00\n");
            }
            w.TrashBinsOverride = () => (null, bin);
            w.Show("alltag-dateien"); Settle();
            w.Find<Button>("trash-show").Press(); Settle(); // anzeigen drückt die Person
            Assert.Equal(2, w.TrashShown.Count);
            Assert.All(w.TrashShown, t => Assert.StartsWith(bin, t.DataFile)); // Sicherung: nur der Test-Papierkorb steht zur Wahl
            var m = await PlatteE2E.Bridge(w, "alltag-dateien", Path.Combine(root, "bruecke"));
            var vor = await PlatteE2E.Klick(w, m, "alltag-trash-empty", ja: false); // öffnet nur die Rückfrage der Seite – keine eigene Karte
            Assert.False(vor.Failed); Assert.Empty(vor.Karten);
            var nein = await PlatteE2E.Nein(w, m, "trash-yes", "den Papierkorb von Windows endgültig leeren", bin);
            Assert.Contains("2 Einträge", nein.Karte); Assert.Contains("„alt.txt“", nein.Karte); Assert.Contains("„foto.jpg“", nein.Karte);
            Assert.All(w.TrashShown, t => Assert.StartsWith(bin, t.DataFile));
            w.Show("alltag-dateien"); Settle();
            await PlatteE2E.Ja(w, m, "trash-yes", "alt.txt");
            Assert.Empty(Directory.GetFiles(Path.Combine(bin, "files"))); Assert.Empty(Directory.GetFiles(Path.Combine(bin, "info")));
        }
        finally { PlatteE2E.End(); w.TrashBinsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 Korrektur 1 E2E Webdesign-CMS: Eintrag und Sammlung löschen – Karte nennt Sammlung und Eintrag; erster Klick auf „Löschen“ der Sammlung ohne Karte; Nein: cms.trendo.json byte-gleich; Ja: genau der Eintrag bzw. die Sammlung weg, die anderen bleiben")]
    public async Task Webdesign_cms_delete()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.WebDesignMessage("{\"art\":\"speichern\",\"daten\":" + WebStart + "}"); Settle();
            var dir = w.WebDesignDir; var cms = Path.Combine(dir, WebDesignCms.FileName);
            Assert.Null(WebDesignCms.CreateCollection(dir, "rezepte", "Rezepte", "titel:text*"));
            Assert.Null(WebDesignCms.CreateCollection(dir, "termine", "Termine", "titel:text*"));
            Assert.Null(WebDesignCms.SetEntry(dir, "rezepte", "kuchen", new Dictionary<string, string> { ["titel"] = "Apfelkuchen" }));
            Assert.Null(WebDesignCms.SetEntry(dir, "rezepte", "suppe", new Dictionary<string, string> { ["titel"] = "Kürbissuppe" }));
            Assert.Null(WebDesignCms.SetEntry(dir, "termine", "fest", new Dictionary<string, string> { ["titel"] = "Sommerfest" }));
            w.Show("dev"); Settle();
            w.Find<Button>("web-cms-waehlen-0").Press(); Settle(); // die Person öffnet die Einträge von „Rezepte“
            var m = await PlatteE2E.Bridge(w, "dev", Path.Combine(root, "bruecke"));
            // Eintrag löschen: eine Karte, sie nennt Eintrag und Sammlung
            var nein = await PlatteE2E.Nein(w, m, "web-cms-eintrag-weg-0", "einen Eintrag aus den Inhalten (CMS) der Website löschen", cms);
            Assert.Contains("Eintrag „Apfelkuchen“ (kuchen) der Sammlung „Rezepte“", nein.Karte);
            Assert.Contains("ohne Papierkorb", nein.Karte);
            w.Show("dev"); Settle();
            await PlatteE2E.Ja(w, m, "web-cms-eintrag-weg-0", "„Apfelkuchen“");
            Assert.Equal(["suppe"], WebDesignCms.Load(dir).Single(c => c.Id == "rezepte").Eintraege.Select(e => e.Adresse));
            Assert.Equal(["fest"], WebDesignCms.Load(dir).Single(c => c.Id == "termine").Eintraege.Select(e => e.Adresse));
            // Sammlung löschen: der erste Klick macht nur scharf („Noch einmal klicken“) – keine Karte, nichts geändert
            w.Show("dev"); Settle();
            var vorher = PlatteE2E.Snap(cms);
            var scharf = await PlatteE2E.Klick(w, m, "web-cms-loeschen-1", ja: false);
            Assert.False(scharf.Failed); Assert.Empty(scharf.Karten);
            Assert.Equal(vorher, PlatteE2E.Snap(cms));
            var nein2 = await PlatteE2E.Nein(w, m, "web-cms-loeschen-1", "eine Sammlung mit allen Einträgen aus den Inhalten (CMS) der Website löschen", cms);
            Assert.Contains("Sammlung „Termine“ (termine) mit 1 Einträgen", nein2.Karte);
            w.Show("dev"); Settle();
            await PlatteE2E.Ja(w, m, "web-cms-loeschen-1", "„Termine“");
            Assert.Equal(["rezepte"], WebDesignCms.Load(dir).Select(c => c.Id));
            Assert.Equal(["suppe"], WebDesignCms.Load(dir).Single().Eintraege.Select(e => e.Adresse));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 Korrektur 2 (L-c) E2E Webdesign-Sprache entfernen: erster Klick ohne Karte (macht nur scharf); Nein: Projekt byte-gleich; Ja: genau diese Sprache weg, die Standardsprache bleibt; Karte nennt die Sprache")]
    public async Task Webdesign_sprache_delete()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.WebDesignMessage("{\"art\":\"speichern\",\"daten\":" + WebStart + "}"); Settle();
            var dir = w.WebDesignDir;
            w.WebDesignAddLanguage("en"); w.WebDesignAddLanguage("fr"); Settle();
            Assert.Equal(["de", "en", "fr"], WebDesignSite.Load(dir).Sprachen.OrderBy(s => s, StringComparer.Ordinal));
            w.Show("dev"); Settle();
            var m = await PlatteE2E.Bridge(w, "dev", Path.Combine(root, "bruecke"));
            var vorher = PlatteE2E.Snap(dir);
            var scharf = await PlatteE2E.Klick(w, m, "web-sprache-weg-0", ja: false); // macht nur scharf („Noch einmal klicken“)
            Assert.False(scharf.Failed); Assert.Empty(scharf.Karten);
            Assert.Equal(vorher, PlatteE2E.Snap(dir));
            var nein = await PlatteE2E.Nein(w, m, "web-sprache-weg-0", "eine Sprache der Website mit ihren Seiten löschen", dir);
            Assert.Contains("Sprache „", nein.Karte); Assert.Contains("(en) mit allen Übersetzungen", nein.Karte);
            w.Show("dev"); Settle();
            await PlatteE2E.Ja(w, m, "web-sprache-weg-0", "(en)");
            Assert.Equal(["de", "fr"], WebDesignSite.Load(dir).Sprachen.OrderBy(s => s, StringComparer.Ordinal));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 Korrektur 2 (M1) Laufzeitschutz: eine Vorfrage-Markierung, die nicht zur festen Liste passt, unterdrückt die Karte nie – Mutation PlatteVorfrage auf „Sprache entfernen“ und PlatteScharf auf „CMS-Eintrag löschen“: Karte da, Nein: byte-gleich")]
    public async Task Vorfrage_Markierung_nur_aus_der_Liste()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.WebDesignMessage("{\"art\":\"speichern\",\"daten\":" + WebStart + "}"); Settle();
            var dir = w.WebDesignDir;
            w.WebDesignAddLanguage("en"); Settle();
            Assert.Null(WebDesignCms.CreateCollection(dir, "rezepte", "Rezepte", "titel:text*"));
            Assert.Null(WebDesignCms.SetEntry(dir, "rezepte", "kuchen", new Dictionary<string, string> { ["titel"] = "Apfelkuchen" }));
            w.Show("dev"); Settle(); w.Find<Button>("web-cms-waehlen-0").Press(); Settle();
            var m = await PlatteE2E.Bridge(w, "dev", Path.Combine(root, "bruecke"));
            // genau die Mutation aus der Nachprüfung: ((Func<Control, Control>)(c => PlatteVorfrage(c)))(Act($"web-sprache-weg-{ln}", …)) – hier im Test auf den echten Knopf gelegt
            Control Mutiere(string name, Func<Control, Control> markiere) => markiere(w.GetLogicalDescendants().OfType<Control>().First(c => c.Name == name));
            for (var klick = 0; klick < 2; klick++) // auch ein zweiter Klick darf nicht ohne Karte durchgehen
            {
                w.Show("dev"); Settle();
                Mutiere("web-sprache-weg-0", (Func<Control, Control>)(c => MainWindow.PlatteVorfrage(c)));
                var a = await PlatteE2E.Klick(w, m, "web-sprache-weg-0", ja: false);
                Assert.True(a.Karten.Count > 0 && a.Failed, $"Klick {klick + 1}: Vorfrage-Markierung außerhalb der Liste hat die Karte unterdrückt: {a.Text}");
                Assert.Contains("en", WebDesignSite.Load(dir).Sprachen);
            }
            // PlatteScharf (ungeschärft) auf einem Knopf, der nicht als Zwei-Klick-Knopf in der Liste steht
            w.Show("dev"); Settle();
            Mutiere("web-cms-eintrag-weg-0", c => MainWindow.PlatteScharf(c, false, null));
            var cms = Path.Combine(dir, WebDesignCms.FileName);
            var nein = await PlatteE2E.Nein(w, m, "web-cms-eintrag-weg-0", "einen Eintrag aus den Inhalten (CMS) der Website löschen", cms);
            Assert.Equal(["kuchen"], WebDesignCms.Load(dir).Single().Eintraege.Select(e => e.Adresse));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    static Avalonia.Rect In(Avalonia.Controls.Control c, Avalonia.Visual bezug) => new(c.TranslatePoint(default, bezug)!.Value, c.Bounds.Size);

    [AvaloniaFact(DisplayName = "T-0814 Rest a: Notizbuch – das Titelfeld überdeckt „Umbenennen“ nicht mehr, auch bei offenem Claude-Bereich (Knöpfe rutschen unter den Titel); ohne Claude-Bereich bleibt alles in einer Zeile")]
    public async Task Notizbuch_titel_ueberdeckt_umbenennen_nicht()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show("notizbuch"); Settle();
            w.Find<TextBox>("nb-new-sec").Text = "Haushalt"; w.Find<Button>("nb-add-sec").Press(); Settle();
            w.Find<TextBox>("nb-new-page").Text = "Einkaufsliste für das Wochenende mit Grillabend"; w.Find<Button>("nb-add-page").Press(); Settle();
            w.Show("notizbuch"); Settle();
            var row = w.Find<Grid>("nb-title-row");
            Assert.Equal(0, Grid.GetRow(w.Find<WrapPanel>("nb-title-actions"))); // breit: Titel und Knöpfe in einer Zeile
            Assert.False(In(w.Find<TextBox>("nb-title"), row).Intersects(In(w.Find<Button>("nb-rename"), row)));
            await PlatteE2E.Bridge(w, "notizbuch", Path.Combine(root, "bruecke")); // öffnet den Claude-Bereich – die Seite wird schmal
            w.Show("notizbuch"); Settle(); Settle();
            row = w.Find<Grid>("nb-title-row");
            var t = In(w.Find<TextBox>("nb-title"), row); var r = In(w.Find<Button>("nb-rename"), row);
            Assert.True(t.Width > 100 && r.Width > 40, $"Titel {t}, Umbenennen {r}");
            Assert.False(t.Intersects(r), $"Titelfeld {t} überdeckt „Umbenennen“ {r}");
            Assert.True(r.Right <= row.Bounds.Width + 0.5, $"„Umbenennen“ ragt aus der Zeile: {r} / {row.Bounds.Width}");
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    const string WebStart = """{"root":{"props":{"title":"Start","description":"Kurz"}},"content":[{"type":"Text","props":{"id":"t","text":"Willkommen","align":"left"}}],"zones":{}}""";

    [AvaloniaFact(DisplayName = "T-0814 E2E Webdesign: Seite löschen – erster Klick fragt nur auf der Seite (keine Karte), dann Nein: Website-Ordner byte-gleich; Ja: genau diese Seite weg; Karte nennt die Seite")]
    public async Task Webdesign_page_delete()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.WebDesignMessage("{\"art\":\"speichern\",\"daten\":" + WebStart + "}"); Settle();
            w.Show("dev"); Settle();
            w.Find<TextBox>("web-seite-titel").Text = "Über uns";
            w.Find<Button>("web-seite-anlegen").Press(); Settle();
            w.Find<Button>("web-seite-oeffnen-0").Press(); Settle();
            Assert.Equal(["index", "ueber-uns"], WebDesignSite.Pages(w.WebDesignDir));
            var m = await PlatteE2E.Bridge(w, "dev", Path.Combine(root, "bruecke"));
            var vorher = PlatteE2E.Snap(w.WebDesignDir);
            Assert.Empty((await PlatteE2E.Klick(w, m, "web-seite-loeschen-1", ja: false)).Karten); // fragt nur auf der Seite („Noch einmal klicken“)
            Assert.Equal(vorher, PlatteE2E.Snap(w.WebDesignDir));
            var nein = await PlatteE2E.Nein(w, m, "web-seite-loeschen-1", "eine Seite der Website löschen", w.WebDesignDir);
            Assert.Contains("Seite „/ueber-uns“", nein.Karte);
            Assert.Equal(2, WebDesignSite.Pages(w.WebDesignDir).Count);
            await PlatteE2E.Ja(w, m, "web-seite-loeschen-1", "/ueber-uns");
            Assert.Equal(["index"], WebDesignSite.Pages(w.WebDesignDir));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E Code mit KI: Änderungen von Claude zurücknehmen (eine Datei, dann alle) – Nein: Projektordner byte-gleich; Ja: genau die genannten Dateien wie vor Claude; Karte nennt Ordner und Dateien")]
    public async Task CodeMitKi_revert()
    {
        const string K = "code-ki-programm";
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var proj = Path.Combine(root, "projekt"); Directory.CreateDirectory(proj);
        var rechner = Path.Combine(proj, "rechner.py"); const string Original = "def teile(a, b):\n    return a / b\n"; File.WriteAllText(rechner, Original);
        MainWindow.FolderPickOverride = _ => proj;
        // ERSETZT: statt Claude Code ein Ersatz, der wie Claude im Projektordner Dateien ändert
        MainWindow.ClaudeRunOverride = (args, dir, line, ct) =>
        {
            File.WriteAllText(Path.Combine(dir, "rechner.py"), "def teile(a, b):\n    if b == 0:\n        raise ValueError(\"null\")\n    return a / b\n");
            File.WriteAllText(Path.Combine(dir, "hinweis.md"), "Neu von Claude\n");
            line("{\"type\":\"result\",\"subtype\":\"success\",\"is_error\":false,\"result\":\"Prüfung ergänzt.\",\"session_id\":\"s1\",\"num_turns\":1}");
            return Task.FromResult(0);
        };
        try
        {
            w.Show(K); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle();
            w.Find<Button>("ca-open-big").Press(); Settle();
            await Until(() => w.ProgramActive(K)!.Text("root") == proj);
            var d = w.ProgramActive(K)!;
            d.Set("wish", "Teilen durch null abfangen", "Wunsch"); Settle();
            w.Find<Button>("prog-cmd-ca-change").Press(); Settle();
            await Until(() => w.CodeAiClaudeTask is { IsCompleted: true }, 30);
            Assert.True(w.CodeAiClaudePending);
            w.Find<WrapPanel>("ca-changes").Children.OfType<Button>().First(b => b.Content?.ToString()?.StartsWith("hinweis.md") == true).Press(); Settle(); // Person sieht sich hinweis.md an
            var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "ca-claude-revert-file", "eine Datei im Projekt auf den Stand vor Claude zurücksetzen (überschreibt)", proj);
            Assert.Contains($"Projektordner „{proj}“", nein.Karte); Assert.Contains("„hinweis.md“", nein.Karte); Assert.DoesNotContain("rechner.py", nein.Karte);
            w.Show(K); Settle();
            await PlatteE2E.Ja(w, m, "ca-claude-revert-file", "hinweis.md");
            Assert.False(File.Exists(Path.Combine(proj, "hinweis.md"))); Assert.Contains("ValueError", File.ReadAllText(rechner));
            w.Show(K); Settle();
            var nein2 = await PlatteE2E.Nein(w, m, "ca-claude-revert", "die Dateien im Projekt auf den Stand vor Claude zurücksetzen (überschreibt)", proj);
            Assert.Contains("„rechner.py“", nein2.Karte);
            w.Show(K); Settle();
            await PlatteE2E.Ja(w, m, "ca-claude-revert", "rechner.py");
            Assert.Equal(Original, File.ReadAllText(rechner)); Assert.False(w.CodeAiClaudePending);
        }
        finally { PlatteE2E.End(); MainWindow.ClaudeRunOverride = null; MainWindow.FolderPickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0814 E2E Abläufe: freigegebenen Ablauf „Ausführen“ – Nein: Downloads byte-gleich, nichts verschoben; Ja: genau die PDF verschoben; Karte nennt den Ablauf")]
    public async Task Ablaeufe_run()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var home = Path.Combine(root, "home"); Directory.CreateDirectory(Path.Combine(home, "Downloads"));
        var pdf = Path.Combine(home, "Downloads", "rechnung.pdf"); File.WriteAllText(pdf, "%PDF-1.4 Rechnung");
        MainWindow.WorkflowHome = home;
        try
        {
            w.Show("ablaeufe"); Settle();
            w.Find<Button>("wf-tpl-pdf").Press(); Settle();
            w.Find<Button>("wf-approve-0").Press(); Settle(); // die Person gibt den Ablauf selbst frei
            var name = w.Workflows.All()[0].Name;
            var m = await PlatteE2E.Bridge(w, "ablaeufe", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "wf-run-0", "einen Ablauf ausführen, der Dateien verschiebt, umbenennt oder ersetzt", home);
            Assert.Contains($"Ablauf „{name}“", nein.Karte);
            w.Show("ablaeufe"); Settle();
            await PlatteE2E.Ja(w, m, "wf-run-0", name);
            await Until(() => File.Exists(Path.Combine(home, "Documents", "PDF", "rechnung.pdf")));
            Assert.False(File.Exists(pdf));
        }
        finally { PlatteE2E.End(); MainWindow.WorkflowHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); w.Close(); }
    }
}
