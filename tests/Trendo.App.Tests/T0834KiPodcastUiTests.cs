using System.Net;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0834 „KI-Podcast (Wondercraft)“ (STUDIO-AIPODCAST-01) vom Klick bis zur Folge im Studio „Podcast aufnehmen“. Statt der echten Wondercraft-Seite
/// läuft eine Ersatzseite auf 127.0.0.1 – kein Netzzugriff. Der eingebaute Browser (WebView2) läuft im Testmodus nicht; geprüft wird, welche Adresse
/// Trendo öffnet und dass Trendo die Seite selbst nie abruft. Bilder für die Sichtprüfung: TRENDO_T0834_SHOT = Ordner.</summary>
[Collection("Claude")]
public class T0834KiPodcast_Ui
{
    const string K = MainWindow.WcKey;

    /// <summary>Ersatzseite: zählt Abrufe. Trendo darf sie nie selbst abrufen (die Person bedient die Seite).</summary>
    sealed class Ersatzseite : IDisposable
    {
        readonly HttpListener _l = new(); public readonly Uri Adresse; public int Abrufe;
        public Ersatzseite()
        {
            var port = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); port.Start(); var p = ((IPEndPoint)port.LocalEndpoint).Port; port.Stop();
            Adresse = new Uri($"http://127.0.0.1:{p}/tools/ai-podcast-generator"); _l.Prefixes.Add($"http://127.0.0.1:{p}/"); _l.Start();
            _ = Task.Run(async () =>
            {
                while (true)
                {
                    HttpListenerContext k; try { k = await _l.GetContextAsync(); } catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or InvalidOperationException) { return; }
                    Interlocked.Increment(ref Abrufe); var b = "<html><body><h1>Ersatzseite</h1></body></html>"u8.ToArray(); k.Response.StatusCode = 200; await k.Response.OutputStream.WriteAsync(b); k.Response.Close();
                }
            });
        }
        public void Dispose() { _l.Stop(); _l.Close(); }
    }

    static void Shot(MainWindow w, string datei, string control)
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0834_SHOT") is not { Length: > 0 } dir) return;
        w.Width = 1500; w.Height = 1100; Settle();
        w.Find<Control>(control).BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        Directory.CreateDirectory(dir); w.CaptureRenderedFrame()?.Save(Path.Combine(dir, datei));
    }

    static string Mp3(string dir, string name, DateTime zeit, int bytes = 4096)
    {
        var p = Path.Combine(dir, name); File.WriteAllBytes(p, new byte[bytes]); File.SetCreationTime(p, zeit); File.SetLastWriteTime(p, zeit); return p;
    }

    [AvaloniaFact(DisplayName = "T-0834 KI-Podcast: Reihe planen, ehrliche Länge, Folge starten (Text kopiert, Seite geöffnet, nie abgerufen), MP3 nach Zustimmung übernehmen, ins Podcast-Studio")]
    public async Task Reihe_bis_Podcast_Studio()
    {
        var (w, launcher, root) = Ui.Open();
        using var seite = new Ersatzseite();
        var dl = Path.Combine(root, "Downloads Ä"); Directory.CreateDirectory(dl);
        try
        {
            w.DownloadsOverride = dl; w.WcSeiteOverride = seite.Adresse;
            var d = Open(w, K, "reihe");
            Assert.Equal(3, WondercraftReihe.Folgen(d.Data).Count);
            Assert.Contains("1:24", w.Find<TextBlock>("wc-laenge-hinweis").Text); // Standard 5 Minuten: ehrlicher Hinweis sichtbar
            Assert.Equal(WondercraftReihe.KontoHinweis, w.Find<TextBlock>("wc-konto").Text);
            Tap(w, "wc-laenge-1"); Assert.Null(w.TryFind<TextBlock>("wc-laenge-hinweis"));
            Assert.Equal("Wunschlänge: 1 Minuten, gewählt", AutomationProperties.GetName(w.Find<Button>("wc-laenge-1")));
            Tap(w, "wc-laenge-5");

            Tippe(w, "wc-titel", "Gärtnern auf dem Balkon");
            w.Find<ComboBox>("wc-anzahl").SelectedIndex = 1; Settle();
            Assert.Equal(2, WondercraftReihe.Folgen(w.ProgramActive(K)!.Data).Count);
            Tippe(w, "wc-thema-1", "Welche Pflanzen gut wachsen");
            Tippe(w, "wc-thema-2", "Gießen ohne Fehler");
            d = w.ProgramActive(K)!;
            Assert.Equal("Gärtnern auf dem Balkon", WondercraftReihe.Titel(d.Data));
            Assert.Contains("Folge 1 von 2 der Reihe „Gärtnern auf dem Balkon“", w.Find<SelectableTextBlock>("wc-text-1").Text);

            // ohne Zustimmung sieht Trendo nicht in den Download-Ordner
            var vorher = Mp3(dl, "alt.mp3", DateTime.Now.AddHours(-2));
            await w.WcNachsehen(d);
            Assert.Null(w.WcFund); Assert.Contains("Stimme zuerst zu", w.ProgramMessage(K));

            Tap(w, "wc-beobachten-ja");
            Assert.True(WondercraftReihe.Beobachten(w.ProgramActive(K)!.Data));
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "kipodcast.beobachten.ja");
            Tap(w, "wc-nachsehen-knopf");
            await Until(() => w.ProgramMessage(K).Contains("Starte zuerst eine Folge"));

            // Folge starten: Text in der Zwischenablage, Seite im eingebauten Browser, Schritt 1 abgehakt
            Tap(w, "wc-starten-1");
            await Until(() => w.WcLetzteAdresse.Length > 0);
            Assert.Equal(seite.Adresse.AbsoluteUri, w.WcLetzteAdresse);
            Assert.Equal(WondercraftReihe.Text(w.ProgramActive(K)!.Data, 1), w.LastClipboardText);
            Assert.Contains("Testmodus: " + seite.Adresse.AbsoluteUri, w.Find<TextBlock>("wc-web").Text);
            Assert.True(w.Find<CheckBox>("wc-schritt-1-0").IsChecked);
            Assert.Equal(1, WondercraftReihe.Aktiv(w.ProgramActive(K)!.Data));
            Shot(w, "kipodcast-reihe.png", "wc-reihe");

            // Checkliste per Hand
            w.Find<CheckBox>("wc-schritt-1-2").IsChecked = true; Settle();
            Assert.True(WondercraftReihe.Folgen(w.ProgramActive(K)!.Data)[0].Erledigt[2]);
            // Nur die aktuelle Folge zeigt die ganze Checkliste, die übrigen ihren Stand
            Assert.Null(w.TryFind<CheckBox>("wc-schritt-2-0"));
            Assert.Contains("0 von 7", w.Find<TextBlock>("wc-stand-2").Text);
            Assert.Null(w.TryFind<TextBlock>("wc-stand-1"));

            // Die Person lädt herunter: erst eine fremde Datei (Nein), dann die Folge (Ja)
            var fremd = Mp3(dl, "rechnung.mp3", DateTime.Now.AddSeconds(-1));
            Tap(w, "wc-nachsehen-knopf");
            await Until(() => w.WcFund is not null);
            Assert.Equal(fremd, w.WcFund);
            Tap(w, "wc-fund-nein");
            Assert.Null(w.WcFund);
            var neu = Mp3(dl, "Wondercraft – Pflanzen.mp3", DateTime.Now, 8192);
            Tap(w, "wc-nachsehen-knopf");
            await Until(() => w.WcFund is not null);
            Assert.Equal(neu, w.WcFund); // „alt.mp3“ (vor dem Start) und die abgelehnte kommen nicht wieder
            Assert.Equal("Folge für die gefundene MP3", AutomationProperties.GetName(w.Find<ComboBox>("wc-fund-folge")));
            Shot(w, "kipodcast-fund.png", "wc-downloads");
            Tap(w, "wc-fund-ja");
            d = w.ProgramActive(K)!;
            var f1 = WondercraftReihe.Folgen(d.Data)[0];
            Assert.True(File.Exists(f1.Datei)); Assert.Equal(8192, new FileInfo(f1.Datei).Length);
            Assert.Equal("Folge 01 – Welche Pflanzen gut wachsen.mp3", Path.GetFileName(f1.Datei));
            Assert.Contains(Path.Combine("Podcast", "Wondercraft"), f1.Datei);
            Assert.True(File.Exists(neu)); // Original bleibt
            Assert.True(f1.Erledigt[^1]);
            Assert.Contains("erzeugt mit Wondercraft", w.Find<TextBlock>("wc-datei-1").Text);
            Assert.True(File.Exists(vorher));

            // weniger Folgen: Folge 2 hat keine MP3 und fällt weg, Folge 1 behält ihre MP3 (Ablehnung bei MP3 prüft T0834KiPodcastTests.Reihe_Anzahl)
            w.Find<ComboBox>("wc-anzahl").SelectedIndex = 0; Settle();
            Assert.Equal(f1.Datei, WondercraftReihe.Folgen(w.ProgramActive(K)!.Data)[0].Datei);
            Assert.Single(WondercraftReihe.Folgen(w.ProgramActive(K)!.Data));
            w.Find<ComboBox>("wc-anzahl").SelectedIndex = 1; Settle();
            Assert.Equal(2, WondercraftReihe.Folgen(w.ProgramActive(K)!.Data).Count);
            Assert.Equal("Welche Pflanzen gut wachsen", WondercraftReihe.Folgen(w.ProgramActive(K)!.Data)[0].Thema);
            Shot(w, "kipodcast-folge.png", "wc-folge-1");

            // ins Studio „Podcast aufnehmen“
            Tap(w, "wc-anlegen-1");
            await Until(() => w.ProgramActive("podcast-programm") is { } p && PodcastEdit.Tracks(p.Data).Count == 1);
            var pd = w.ProgramActive("podcast-programm")!;
            Assert.Equal("Gärtnern auf dem Balkon – Folge 1: Welche Pflanzen gut wachsen", pd.Text("title"));
            Assert.Contains("Herkunft: erzeugt mit Wondercraft", pd.Text("description"));
            Assert.Contains("Bedingungen von Wondercraft", pd.Text("description"));
            Assert.Equal("00:00 Welche Pflanzen gut wachsen", pd.Text("chapters").Trim());
            Assert.Equal(f1.Datei, PodcastEdit.Tracks(pd.Data).Single().File);

            Assert.Equal(0, seite.Abrufe); // Trendo hat die Seite nie selbst abgerufen
            Assert.DoesNotContain(launcher.Opened, o => o.Contains("wondercraft", StringComparison.OrdinalIgnoreCase)); // keine echte Seite im Test
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0834 KI-Podcast: „Im Browser öffnen“ startet den normalen Browser mit der Seite; Abmelden löscht die Sitzung")]
    public void Browser_und_Abmelden()
    {
        var (w, launcher, root) = Ui.Open();
        using var seite = new Ersatzseite();
        try
        {
            w.WcSeiteOverride = seite.Adresse;
            Open(w, K, "beispiel");
            Tap(w, "wc-seite-browser");
            Assert.Contains(seite.Adresse.AbsoluteUri, launcher.Opened);
            Assert.Contains("im normalen Browser", w.ProgramMessage(K));
            var profil = Path.Combine(w.Core.DataRoot, "web-wondercraft"); Directory.CreateDirectory(profil); File.WriteAllText(Path.Combine(profil, "Cookies"), "x");
            w.Show(K); Settle();
            Tap(w, "wc-seite-abmelden");
            Assert.False(Directory.Exists(profil));
            Assert.Contains("Abgemeldet", w.ProgramMessage(K));
            Assert.Equal(0, seite.Abrufe);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0834 KI-Podcast im Kinderprofil: Seite erst nach Freigabe eines Erwachsenen, genau einmal")]
    public async Task Kinderprofil()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        new UserSettings { Child = true, Name = "Kind" }.Save(root);
        var launcher = new FakeLauncher();
        var core = new TrendoCore(root, new InMemorySecretStore(), launcher, offline: false);
        var w = new MainWindow(core, new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser"));
        w.Show(); Settle();
        using var seite = new Ersatzseite();
        try
        {
            w.WcSeiteOverride = seite.Adresse;
            var d = Open(w, K, "beispiel");
            Assert.NotNull(w.TryFind<TextBlock>("wc-kind"));
            Tap(w, "wc-seite-oeffnen");
            await Until(() => w.ProgramMessage(K) == MainWindow.WcKindWartet);
            Assert.Equal("", w.WcLetzteAdresse);
            var anfrage = Assert.Single(w.Core.Approvals.Pending(), a => a.Action == "kipodcast.seite");
            Assert.Equal(seite.Adresse.AbsoluteUri, anfrage.Target);
            Assert.Throws<UnauthorizedAccessException>(() => w.Core.Approvals.Approve(anfrage.Id, Principal.ChildProfile)); // Kind kann nicht selbst freigeben
            Tap(w, "wc-seite-oeffnen"); // noch offen: keine zweite Anfrage
            await Until(() => w.ProgramMessage(K) == MainWindow.WcKindWartet);
            Assert.Single(w.Core.Approvals.Pending(), a => a.Action == "kipodcast.seite");

            w.Core.Approvals.Approve(anfrage.Id, Principal.LocalOwner); // ein Erwachsener erlaubt es unter „Freigaben“
            Tap(w, "wc-seite-oeffnen");
            await Until(() => w.WcLetzteAdresse.Length > 0);
            Assert.Equal(seite.Adresse.AbsoluteUri, w.WcLetzteAdresse);
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "execution.done" && a.Detail.Contains(anfrage.Id));

            // die Freigabe gilt genau einmal: „Im Browser öffnen“ fragt neu
            Tap(w, "wc-seite-browser");
            await Until(() => w.ProgramMessage(K) == MainWindow.WcKindWartet);
            Assert.DoesNotContain(seite.Adresse.AbsoluteUri, launcher.Opened);
            Assert.Equal(0, seite.Abrufe);
        }
        finally { w.Close(); }
    }

    /// <summary>Echte MP3 aus dem Repo (ffmpeg/LAME, 2 s, 440 Hz) bzw. eine echte Sprachaufnahme (Podcast aus T-0697).</summary>
    static string RepoDatei(params string[] teile)
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
            if (Path.Combine([d.FullName, .. teile]) is var p && File.Exists(p)) return p;
        throw new FileNotFoundException(string.Join("/", teile) + " fehlt");
    }

    /// <summary>whisper.cpp-Ausgabe mit -ml 1 -ojf (ein Wort je Abschnitt, Sicherheit je Token) – wie im Kern-Test.</summary>
    static string WhisperJson(params (string Wort, int Von, int Bis, double P)[] w) => new System.Text.Json.Nodes.JsonObject
    {
        ["transcription"] = new System.Text.Json.Nodes.JsonArray([.. w.Select(x => (System.Text.Json.Nodes.JsonNode)new System.Text.Json.Nodes.JsonObject
        {
            ["text"] = " " + x.Wort, ["offsets"] = new System.Text.Json.Nodes.JsonObject { ["from"] = x.Von, ["to"] = x.Bis },
            ["tokens"] = new System.Text.Json.Nodes.JsonArray(new System.Text.Json.Nodes.JsonObject { ["text"] = " " + x.Wort, ["p"] = x.P }),
        })]),
    }.ToJsonString();

    /// <summary>Folge 1 mit echter MP3 übernehmen (ohne den Weg über den Download-Ordner, den prüft <see cref="Reihe_bis_Podcast_Studio"/>).</summary>
    static ProgramDocument MitMp3(MainWindow w, string root, string mp3)
    {
        var d = w.ProgramNew(K, "beispiel"); w.Show(K); Settle();
        var quelle = Path.Combine(root, "Wondercraft Folge.mp3"); File.Copy(mp3, quelle, true);
        d.Edit("Test", x => { WondercraftReihe.Starten(x, 1, DateTime.Now); WondercraftReihe.Uebernehmen(x, 1, quelle, w.WcOrdner(d)); });
        w.Show(K); Settle(); return d;
    }

    [AvaloniaFact(DisplayName = "T-0834 E2E KI-Podcast: „Bei Wondercraft abmelden“ über Seite, Menüband und Befehl – Nein: Anmeldeordner byte-gleich; Ja: Anmeldung weg")]
    public async Task Abmelden_mit_Zustimmung()
    {
        const string Wirkung = "die Wondercraft-Anmeldung auf diesem PC löschen";
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var profil = Path.Combine(root, "web-wondercraft");
            void Anmelden() { Directory.CreateDirectory(Path.Combine(profil, "Default")); File.WriteAllText(Path.Combine(profil, "Default", "Cookies"), "sitzung=geheim-nur-test"); }
            Anmelden();
            w.ProgramNew(K, "beispiel"); w.Show(K); Settle();
            var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "bruecke"));
            w.Show(K); Settle();

            var nein = await PlatteE2E.Nein(w, m, "wc-seite-abmelden", Wirkung, profil);
            Assert.Contains(profil, nein.Karte);                     // die Karte nennt den Ordner
            w.Show(K); Settle();
            await PlatteE2E.Ja(w, m, "wc-seite-abmelden", "web-wondercraft");
            Assert.False(Directory.Exists(profil));

            Anmelden(); w.Show(K); Settle();
            await PlatteE2E.Nein(w, m, "prog-cmd-wc-abmelden", Wirkung, profil);
            w.Show(K); Settle();
            await PlatteE2E.Ja(w, m, "prog-cmd-wc-abmelden", Wirkung);
            Assert.False(Directory.Exists(profil));

            Anmelden(); w.Show(K); Settle();
            var vorher = PlatteE2E.Snap(profil);
            var b = await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = "wc-abmelden" }, false);
            Assert.True(b.Failed, b.Text); Assert.Contains("Nicht bestätigt", b.Text);
            Assert.Equal(vorher, PlatteE2E.Snap(profil));
            w.Show(K); Settle();
            b = await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = "wc-abmelden" }, true);
            Assert.False(b.Failed, b.Text);
            Assert.False(Directory.Exists(profil));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0834 KI-Podcast: „Folge starten“ ist bei einer Folge mit übernommener MP3 gesperrt – Knopf, Hinweis und Befehl")]
    public async Task Starten_gesperrt_mit_mp3()
    {
        var (w, launcher, root) = Ui.Open();
        try
        {
            var d = MitMp3(w, root, RepoDatei("tests", "Trendo.App.Tests", "Daten", "ton-440hz-2s.mp3"));
            var vorher = d.Data.ToJsonString();
            var knopf = w.Find<Button>("wc-starten-1");
            Assert.False(knopf.IsEnabled);
            Assert.Equal(MainWindow.WcStartenGesperrt, ToolTip.GetTip(knopf));
            Assert.Equal(MainWindow.WcStartenGesperrt, w.Find<TextBlock>("wc-starten-hinweis-1").Text);
            Assert.True(w.Find<Button>("wc-starten-2").IsEnabled);    // Folge ohne MP3: weiter startbar
            Assert.Null(w.TryFind<TextBlock>("wc-starten-hinweis-2"));
            await w.WcStarten(d, 1);                          // auch am Befehl gesperrt, nicht nur am Knopf
            Assert.Equal(MainWindow.WcStartenGesperrt, w.ProgramMessage(K));
            Assert.Equal(vorher, d.Data.ToJsonString());              // nichts gestartet, nichts abgehakt
            Assert.Empty(launcher.Opened);
            // nach dem Lösen ist die Folge wieder startbar
            Tap(w, "wc-loesen-1");
            Assert.True(w.Find<Button>("wc-starten-1").IsEnabled);
            Assert.Null(w.TryFind<TextBlock>("wc-starten-hinweis-1"));
        }
        finally { w.Close(); }
    }

    sealed class StilleWiedergabe : IAudioOut
    {
        public readonly List<string> Geladen = [];
        public event Action<double, double>? Progress { add { } remove { } }
        public event Action? Ended { add { } remove { } }
        public void Load(string file) => Geladen.Add(file);
        public void SetPause(bool pause) { } public void Seek(double seconds) { } public void SetVolume(int percent) { } public void Stop() { } public void Dispose() { }
    }

    [AvaloniaFact(DisplayName = "T-0834 KI-Podcast Sicherheit: Abspielen im Trendo-Player; fremde, Netz- und Programmpfade aus dem Dokument werden nie geöffnet, geprüft oder angelegt")]
    public async Task Sicherheit_Dateipfade()
    {
        var (w, launcher, root) = Ui.Open();
        try
        {
            var still = new StilleWiedergabe(); w.AudioOverride = () => still; // nichts laut
            var d = MitMp3(w, root, RepoDatei("tests", "Trendo.App.Tests", "Daten", "ton-440hz-2s.mp3"));
            var echt = WondercraftReihe.Folgen(d.Data)[0].Datei;
            Assert.StartsWith(w.WcWurzel, echt);
            Tap(w, "wc-abspielen-1");
            Assert.Equal([echt], still.Geladen);                     // im Trendo-Player …
            Assert.DoesNotContain(launcher.Opened, o => o.Contains(".mp3", StringComparison.OrdinalIgnoreCase)); // … nie über die Windows-Dateizuordnung
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "kipodcast.abspielen");
            Assert.DoesNotContain("Launch(f.Datei)", File.ReadAllText(RepoDatei("src", "Trendo.App", "MainWindow.KiPodcast.cs")));

            // Netz- und Gerätepfade: die Dokumentschicht entschärft sie schon beim Speichern („gesperrt: …“, T-0829e); WcDatei weist sie auch selbst ab
            foreach (var p in new[] { @"\\server\freigabe\Folge.mp3", "//server/freigabe/Folge.mp3", @"\\?\C:\Folge.mp3", @"\\.\C:\Folge.mp3" })
            {
                Assert.Null(w.WcDatei(new WondercraftReihe.Folge(1, "", 1, null, p, [false]), out var g));
                Assert.Contains("Netzwerk", g);
            }
            var draussen = Path.Combine(root, "draussen.mp3"); File.Copy(echt, draussen);
            var programm = Path.Combine(Path.GetDirectoryName(echt)!, "start.exe"); File.Copy(echt, programm);
            foreach (var (pfad, grund) in new[] { (@"\\server\freigabe\Folge.mp3", ""), (@"\\?\C:\Folge.mp3", ""), (@"\\.\C:\Folge.mp3", ""), (draussen, "nicht im Podcast-Ordner"), (programm, "keine MP3") })
            {
                d.Edit("fremder Pfad", x => ((System.Text.Json.Nodes.JsonObject)((System.Text.Json.Nodes.JsonArray)x["folgen"]!)[0]!)["datei"] = pfad);
                w.Show(K); Settle();
                Assert.Contains("nutzt Trendo nicht", w.Find<TextBlock>("wc-datei-1").Text);
                Assert.Contains(grund, w.Find<TextBlock>("wc-datei-1").Text);
                Assert.False(w.Find<Button>("wc-abspielen-1").IsEnabled); Assert.False(w.Find<Button>("wc-anlegen-1").IsEnabled); Assert.False(w.Find<Button>("wc-pruefen-1").IsEnabled);
                w.WcAbspielen(d, 1);                                  // auch am Befehl gesperrt, nicht nur am Knopf
                Assert.Contains("nutzt Trendo nicht", w.ProgramMessage(K)); Assert.Contains(grund, w.ProgramMessage(K));
                Assert.False(await w.WcPruefen(d, 1));
                Assert.Null(await w.WcImPodcastStudio(d, 1));
                Assert.Single(still.Geladen);
                Assert.DoesNotContain(launcher.Opened, o => o.Contains(pfad, StringComparison.OrdinalIgnoreCase));
            }
            // ein fremder Pfad sperrt keine neue Übernahme durch Nachsehen im Netz: Trendo verlangt erst „lösen“
            Assert.Throws<InvalidOperationException>(() => d.Edit("x", x => WondercraftReihe.Uebernehmen(x, 1, draussen, w.WcOrdner(d))));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0834 KI-Podcast Sicherheit: Seitenaufrufe und neue Fenster nur gefiltert in der eigenen Ansicht, nie als eigenes Popup")]
    public void Sicherheit_Fenster()
    {
        var (w, launcher, _) = Ui.Open();
        try
        {
            var quelle = File.ReadAllText(RepoDatei("src", "Trendo.App", "MainWindow.KiPodcast.cs"));
            Assert.DoesNotContain("Handled = false", quelle);       // nie ein eigenes Popup (dafür gälte der Filter nicht)
            Assert.Contains("e.Handled = true;", quelle);
            var anmelden = new Uri("https://www.wondercraft.ai/login");
            Assert.Equal(anmelden, w.WcNeuesFenster(anmelden));      // erlaubt: in der vorhandenen, gefilterten Ansicht
            Assert.Empty(launcher.Opened);
            foreach (var u in new[] { "data:text/html,<b>x</b>", "about:srcdoc", "blob:https://www.example.com/1", "file:///C:/Windows/win.ini", "http://www.wondercraft.ai/" })
            {
                Assert.Null(w.WcNeuesFenster(new Uri(u))); Assert.False(w.WcSeitenaufruf(new Uri(u)));
                Assert.Empty(launcher.Opened);                       // keine https-Adresse: auch nicht im normalen Browser
            }
            Assert.True(w.WcSeitenaufruf(new Uri("blob:https://app.wondercraft.ai/abc")));
            Assert.True(w.WcSeitenaufruf(new Uri("about:blank")));
            var fremd = new Uri("https://cdn.example.net/folge.mp3");
            Assert.Null(w.WcNeuesFenster(fremd));                    // fremd: nur im normalen Browser (dort lädt die Person die Folge herunter)
            Assert.Equal([fremd.AbsoluteUri], launcher.Opened);
            Assert.False(w.WcSeitenaufruf(new Uri("https://www.example.com/werbung")));
            Assert.Single(launcher.Opened);                          // höchstens einmal je 3 Sekunden – keine Fensterflut
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0834 KI-Podcast im Kinderprofil: fremde Adressen öffnen sich erst nach Freigabe eines Erwachsenen, genau einmal")]
    public void Kinderprofil_extern()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        new UserSettings { Child = true, Name = "Kind" }.Save(root);
        var launcher = new FakeLauncher();
        var core = new TrendoCore(root, new InMemorySecretStore(), launcher, offline: false);
        var w = new MainWindow(core, new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser"));
        w.Show(); Settle();
        try
        {
            Open(w, K, "beispiel");
            var fremd = new Uri("https://www.example.com/spiel");
            Assert.Null(w.WcNeuesFenster(fremd));                    // Popup einer Seite
            Assert.False(w.WcSeitenaufruf(fremd));                   // Link in der Seite: noch offen, keine zweite Anfrage
            Assert.Empty(launcher.Opened);
            var anfrage = Assert.Single(w.Core.Approvals.Pending(), a => a.Action == "kipodcast.extern");
            Assert.Equal(fremd.AbsoluteUri, anfrage.Target);
            Assert.Contains("www.example.com", w.ProgramMessage(K)); Assert.Contains("Freigaben", w.ProgramMessage(K));
            Assert.Throws<UnauthorizedAccessException>(() => w.Core.Approvals.Approve(anfrage.Id, Principal.ChildProfile));
            w.Show(K); Settle();
            Assert.Null(w.TryFind<Button>("wc-extern-oeffnen-0"));   // erst nach der Freigabe

            // eine zweite Adresse, bevor der Erwachsene die erste erlaubt: beide Anfragen bleiben, jede bekommt ihren Knopf
            var zweite = new Uri("https://www.example.org/lied");
            w.WcExtern(zweite);
            var anfrage2 = Assert.Single(w.Core.Approvals.Pending(), a => a.Action == "kipodcast.extern" && a.Target == zweite.AbsoluteUri);
            Assert.Equal(2, w.Core.Approvals.Pending().Count(a => a.Action == "kipodcast.extern"));

            w.Core.Approvals.Approve(anfrage.Id, Principal.LocalOwner); // ein Erwachsener erlaubt beide unter „Freigaben“
            w.Core.Approvals.Approve(anfrage2.Id, Principal.LocalOwner);
            w.Show(K); Settle();
            Assert.Equal(2, w.WcExternFreigegeben.Count);
            Assert.Contains("www.example.com", w.Find<Button>("wc-extern-oeffnen-0").Content?.ToString());
            Assert.Contains("www.example.org", w.Find<Button>("wc-extern-oeffnen-1").Content?.ToString());
            Tap(w, "wc-extern-oeffnen-0");
            Assert.Equal([fremd.AbsoluteUri], launcher.Opened);
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "execution.done" && a.Detail.Contains(anfrage.Id));
            w.Show(K); Settle();
            Assert.Contains("www.example.org", w.Find<Button>("wc-extern-oeffnen-0").Content?.ToString()); // die zweite bleibt
            Assert.Null(w.TryFind<Button>("wc-extern-oeffnen-1"));
            Tap(w, "wc-extern-oeffnen-0");
            Assert.Equal([fremd.AbsoluteUri, zweite.AbsoluteUri], launcher.Opened);
            w.Show(K); Settle();
            Assert.Null(w.TryFind<Button>("wc-extern-oeffnen-0"));   // jede genau einmal
            w.WcExternOeffnen(anfrage.Id); w.WcExternOeffnen(anfrage2.Id); Assert.Equal(2, launcher.Opened.Count);
            w.WcExtern(fremd);                                       // schon ausgeführt: neu fragen, nicht still öffnen
            Assert.Single(w.Core.Approvals.Pending(), a => a.Action == "kipodcast.extern" && a.Target == fremd.AbsoluteUri);
            Assert.Equal(2, launcher.Opened.Count);

            Tap(w, "wc-bedingungen-oeffnen");                        // auch der Bedingungen-Link fragt im Kinderprofil erst
            Assert.Equal(2, launcher.Opened.Count);
            Assert.Single(w.Core.Approvals.Pending(), a => a.Action == "kipodcast.extern" && a.Target == WondercraftReihe.BedingungenUrl);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0834 KI-Podcast B: Begriffsliste (Vorschlag, Hinweis ändern, Ablehnung bleibt im Feld, Name ergänzen), Regie und Aussprache im Einfügetext, Feintuning mit Quelle")]
    public async Task Begriffe_und_Regie()
    {
        var (w, launcher, root) = Ui.Open();
        try
        {
            var d = w.ProgramNew(K, "beispiel"); w.Show(K); Settle();
            Assert.NotNull(w.TryFind<TextBlock>("wc-begriffe-leer"));
            Tippe(w, "wc-notizen", "Gast ist Erika Muster vom TÜV, es geht auch um Social Media und Upcycling.");
            Assert.Equal("Gast ist Erika Muster vom TÜV, es geht auch um Social Media und Upcycling.", WondercraftKlang.Notizen(d.Data));
            Tap(w, "wc-begriffe-vorschlagen");
            Assert.Equal(["TÜV", "Social", "Media", "Upcycling"], WondercraftKlang.Begriffe(d.Data).Select(b => b.Wort));
            Assert.Contains("4 Begriffe vorgeschlagen", w.ProgramMessage(K));
            Assert.Equal("als Wort sprechen", w.Find<TextBox>("wc-begriff-hinweis-0").Text);
            // Hinweis ändern
            Tippe(w, "wc-begriff-hinweis-2", "englisch: Mie-di-a");
            Assert.Equal("englisch: Mie-di-a", WondercraftKlang.Begriffe(d.Data)[2].Hinweis);
            // zu langes Wort: abgelehnt, bleibt im Feld stehen (T-0829a2), dann berichtigt
            var zuLang = new string('w', 61);
            w.Find<TextBox>("wc-begriff-neu").Text = zuLang; Tap(w, "wc-begriff-hinzu");
            Assert.Contains("zu lang", w.ProgramError(K)!.Technical + " " + w.ProgramError(K)!.Sentence);
            Assert.Equal(zuLang, w.Find<TextBox>("wc-begriff-neu").Text);
            Assert.Equal(4, WondercraftKlang.Begriffe(d.Data).Count);
            Tippe(w, "wc-begriff-neu", "Erika M");                    // Verlassen des Feldes fügt nichts hinzu (T-0830d)
            Assert.Equal(4, WondercraftKlang.Begriffe(d.Data).Count); Assert.Equal("Erika M", w.Find<TextBox>("wc-begriff-neu").Text);
            w.Find<TextBox>("wc-begriff-neu").Text = "Erika Muster"; Tap(w, "wc-begriff-hinzu");
            Assert.Equal("", w.Find<TextBox>("wc-begriff-neu").Text);
            Assert.Null(w.ProgramError(K));
            Assert.Contains(WondercraftKlang.Begriffe(d.Data), b => b.Wort == "Erika Muster" && b.Art == "eigener Begriff");
            // entfernen bleibt entfernt
            Tap(w, "wc-begriff-weg-1");
            Assert.DoesNotContain(WondercraftKlang.Begriffe(d.Data), b => b.Wort == "Social");
            Tap(w, "wc-begriffe-vorschlagen");
            Assert.DoesNotContain(WondercraftKlang.Begriffe(d.Data), b => b.Wort == "Social");
            Assert.Contains("Keine neuen Begriffe", w.ProgramMessage(K));
            // Einfügetext: Regie und Aussprache
            var text = w.Find<SelectableTextBlock>("wc-text-1").Text!;
            Assert.Contains(WondercraftKlang.Regie, text);
            Assert.Contains("„Media“ englisch: Mie-di-a", text);
            Assert.Contains("„TÜV“ als Wort sprechen", text);
            Assert.True(text.Length <= WondercraftReihe.MaxText);
            // Feintuning und Bedingungen
            Assert.False(w.Find<Expander>("wc-feintuning-auf").IsExpanded);
            w.Find<Expander>("wc-feintuning-auf").IsExpanded = true; Settle();
            Assert.True(w.Find<TextBlock>("wc-fein-1").IsEffectivelyVisible);
            Assert.Contains("Highlight a word, add emotion or a laugh", w.Find<TextBlock>("wc-fein-1").Text);
            Assert.Contains("kostenlosen Plan", string.Join(" ", w.Find<StackPanel>("wc-feintuning").Children.OfType<TextBlock>().Select(t => t.Text)));
            Tap(w, "wc-bedingungen-oeffnen");
            Assert.Contains(WondercraftReihe.BedingungenUrl, launcher.Opened);
            // bleibt nach Speichern und Laden
            var f = Path.Combine(root, "reihe.tdoc"); d.Save(f);
            var geladen = ProgramDocument.Load(f);
            Assert.Equal(4, WondercraftKlang.Begriffe(geladen.Data).Count);
            // Abmelden löscht die Anmeldung auf der Platte: Claude braucht dafür die Zustimmung der Person
            Assert.All(MainWindow.WcPlattenKnoepfe, k => Assert.True(ClaudeActions.DiskEffect(k), k));
            Assert.Equal("die Wondercraft-Anmeldung auf diesem PC löschen", ClaudeActions.DiskEffectText("prog-cmd-wc-abmelden"));
            Shot(w, "kipodcast-begriffe.png", "wc-begriffe");
            await Task.CompletedTask;
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0834 KI-Podcast B: Aussprache- und Klangprüfung der übernommenen MP3 – 16-kHz-WAV an Whisper, Funde mit Zeitmarke, Klang gemessen, ohne Whisper klarer Hinweis, Ergebnis bleibt an der Folge")]
    public async Task Pruefung_nach_Uebernahme()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = MitMp3(w, root, RepoDatei("tests", "Trendo.App.Tests", "Daten", "ton-440hz-2s.mp3"));
            d.Edit("Begriffe", x => { WondercraftKlang.BegriffSetzen(x, "NASA", "als Wort sprechen", "Abkürzung"); WondercraftKlang.BegriffSetzen(x, "Balkon", "", "eigener Begriff"); });
            w.Show(K); Settle();

            // ohne Spracherkennung (Testmodus): Klang gemessen, klarer Hinweis
            Tap(w, "wc-pruefen-1");
            await Until(() => WondercraftReihe.Pruefung(d.Data, 1) is not null);
            var zeilen = string.Join("\n", WondercraftKlang.Zeilen(WondercraftReihe.Pruefung(d.Data, 1)));
            Assert.Contains("fehlt die Spracherkennung (Whisper)", zeilen);
            Assert.Contains("Tonhöhe:", zeilen);

            // mit Spracherkennung (Ersatz): Whisper bekommt eine echte 16-kHz-Mono-WAV
            int rate = 0, kanaele = 0;
            w.WcWhisperOverride = wav =>
            {
                var a = Trendo.Core.Media.AudioFile.Read(wav); rate = a.Rate; kanaele = a.Channels;
                return Task.FromResult<string?>(WhisperJson(("Heute", 0, 300, 0.9), ("auf", 300, 500, 0.95), ("dem", 500, 600, 0.95), ("Balkon", 600, 1100, 0.9), ("Nasse", 61000, 61500, 0.22)));
            };
            Tap(w, "wc-pruefen-1");
            await Until(() => WondercraftKlang.Zeilen(WondercraftReihe.Pruefung(d.Data, 1)).Any(z => z.Contains("NASA", StringComparison.Ordinal)));
            Assert.Equal(16000, rate); Assert.Equal(1, kanaele);
            zeilen = string.Join("\n", WondercraftKlang.Zeilen(WondercraftReihe.Pruefung(d.Data, 1)));
            Assert.Contains("„NASA“: nicht erkannt", zeilen);
            Assert.Contains("1:01 · „Nasse“: unsicher erkannt (22 %)", zeilen);
            Assert.DoesNotContain("„Balkon“", zeilen);
            Assert.DoesNotContain("fehlt die Spracherkennung", zeilen);
            var anzeige = string.Join("\n", w.Find<StackPanel>("wc-pruefung-1").Children.OfType<TextBlock>().Select(t => t.Text));
            Assert.Contains("1:01 · „Nasse“", anzeige);
            Assert.Contains("keine Garantie", anzeige);
            Assert.Contains("geprüft", w.ProgramMessage(K));
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "kipodcast.pruefen");
            Assert.Empty(Directory.GetFiles(Path.GetTempPath(), "trendo-kipodcast-*.wav").Where(f => File.GetLastWriteTimeUtc(f) > DateTime.UtcNow.AddMinutes(-1)));
            Shot(w, "kipodcast-pruefung.png", "wc-pruefung-1");

            // Datei fehlt: verständliche Meldung, nichts abgestürzt
            var datei = WondercraftReihe.Folgen(d.Data)[0].Datei; File.Delete(datei);
            Assert.False(await w.WcPruefen(d, 1));
            Assert.Contains("keine MP3 zum Prüfen", w.ProgramMessage(K));
            // eine neue MP3 (lösen) verwirft die alte Prüfung
            d.Edit("lösen", x => WondercraftReihe.Loesen(x, 1));
            Assert.Null(WondercraftReihe.Pruefung(d.Data, 1));
        }
        finally { w.WcWhisperOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0834 KI-Podcast B (echt): whisper.cpp hört eine echte deutsche Sprachaufnahme und liefert Wörter mit Sicherheit – braucht Whisper aus der KI-Bibliothek")]
    public async Task Echte_Spracherkennung()
    {
        BrauchtDenPc.Wenn("whisper.cpp mit einem Modell „Sprache zu Text“ aus der KI-Bibliothek; auf dem GitHub-Rechner nicht eingerichtet");
        var (w, _, root) = Ui.Open();
        try
        {
            if (!w.WcWhisperBereit) { Assert.Skip("Braucht den PC – auf diesem PC ist kein Whisper-Modell („Sprache zu Text“) fertig geladen. In der KI-Bibliothek laden, dann läuft dieser Test."); return; }
            var d = MitMp3(w, root, RepoDatei("reports", "T-0697", "podcast-fertig.mp3"));
            w.WcWhisperOverride = w.WcWhisperLauf; // derselbe Aufruf wie im Studio
            Assert.True(await w.WcPruefen(d, 1));
            var e = WondercraftReihe.Pruefung(d.Data, 1)!;
            Assert.Null(e["ohne-whisper"]);
            Assert.NotNull(e["funde"]);
            Assert.Contains(WondercraftKlang.Zeilen(e), z => z.StartsWith("Tonhöhe:", StringComparison.Ordinal));
        }
        finally { w.WcWhisperOverride = null; w.Close(); }
    }
}
