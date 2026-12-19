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
}
