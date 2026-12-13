using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Trendo.Core.Lernen;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0829dHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0829d2: Befunde der Abnahme von „Nachhilfe“ und „Quiz“ in der Oberfläche und über echtes HTTP (nur 127.0.0.x).</summary>
[Collection("Claude")]
public class T0829d2_Ui
{
    const string Q = MainWindow.QuizKey, K = MainWindow.CourseKey, N = MainWindow.TutorKey;
    static ProgramDocument Neu(MainWindow w, string key, string vorlage = "leer") { w.Show(key); var d = w.ProgramNew(key, vorlage); w.Show(key); Settle(); return d; }
    static string Texte(MainWindow w) => string.Join("\n", w.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text));
    static string Bildpunkt(byte wert) { using var bm = new SkiaSharp.SKBitmap(64, 48); bm.Erase(new SkiaSharp.SKColor(wert, 120, 60)); using var im = SkiaSharp.SKImage.FromBitmap(bm); return "data:image/png;base64," + Convert.ToBase64String(im.Encode(SkiaSharp.SKEncodedImageFormat.Png, 90).ToArray()); }
    static void Bildquiz(Quiz q, string typ = "auswahl")
    {
        q.Titel = "Bilder"; q.Fragen.Clear(); q.Bilder = new() { ["b1"] = Bildpunkt(10), ["b2"] = Bildpunkt(120), ["b3"] = Bildpunkt(250) };
        q.Fragen.Add(new() { Typ = typ, Text = "Welches Bild ist richtig?", Bild = "b3", Antworten = [new() { Bild = "b2", Richtig = true }, new() { Bild = "b1" }] });
        q.Fragen.Add(new() { Typ = "wahrfalsch", Text = "Zweite Frage", Bild = "b1", Antworten = QuizKit.WahrFalsch(true) });
    }

    // ---------- 2 leeres Quiz ----------

    [AvaloniaTheory(DisplayName = "T-0829d2 Leeres Quiz: Startkarte und Text dahinter überlappen sich nirgends, alles ist ganz zu sehen")]
    [InlineData("trendo", "dunkel"), InlineData("windows", "hell"), InlineData("mac", "hell"), InlineData("linux", "dunkel")]
    public void Leeres_Quiz_ohne_Ueberlappung(string stil, string design)
    {
        var schlecht = new List<string>();
        foreach (var (b, h) in new[] { (1600, 1000), (1100, 760) })
            foreach (var stufe in new[] { UserLevel.Einfach, UserLevel.Erweitert })
                foreach (var band in new[] { true, false })
                {
                    var (w, root) = Fenster(stil, design, b, h, stufe);
                    try
                    {
                        Neu(w, Q); BandSchalten(w, band); w.Show(Q); Settle(); Bild(w, $"d2-leer-{stil}-{b}-{(stufe == UserLevel.Einfach ? "einfach" : "erweitert")}-{(band ? "band" : "ohne")}");
                        Rect R(Visual v) => new Rect(v.Bounds.Size).TransformToAABB(v.TransformToVisual(w)!.Value);
                        var karte = w.GetVisualDescendants().OfType<Control>().Single(c => c.Name == "prog-first" && c.IsEffectivelyVisible); var kr = R(karte);
                        var ws = w.Find<Control>("prog-workspace"); var andere = ws.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Bounds.Width > 0 && t.Text is { Length: > 0 } && !t.GetVisualAncestors().Contains(karte)).ToList();
                        Assert.NotEmpty(andere); var wo = $"{stil} {b} {stufe} {band}";
                        foreach (var t in andere) { var s = kr.Intersect(R(t)); if (s.Width > 1 && s.Height > 1) schlecht.Add($"{wo}: „{t.Text}“ liegt {s.Width:0}×{s.Height:0} unter der Karte"); }
                        foreach (var t in karte.GetVisualDescendants().OfType<TextBlock>()) if (!R(ws).Inflate(1).Contains(R(t))) schlecht.Add($"{wo}: „{t.Text}“ ragt hinaus");
                        Klick(w, w.GetVisualDescendants().OfType<Button>().First(x => x.GetVisualAncestors().Contains(karte) && x.IsEffectivelyVisible).Name!); Assert.Single(MainWindow.QuizOf(w.ProgramActive(Q)!).Fragen);
                    }
                    finally { Zu(w, root, stil, design); }
                }
        Assert.True(schlecht.Count == 0, string.Join("\n", schlecht));
    }
    static void BandSchalten(MainWindow w, bool an) { if (w.ProgramBand != an) { w.ProgramBand = an; Settle(); } }

    // ---------- 8 Kürzel ----------

    [AvaloniaTheory(DisplayName = "T-0829d2 Kürzel: wirken in jedem Stil genau einmal – mit und ohne Fokus, auf der Startseite und im Dokument, in mehreren Programmen")]
    [InlineData("trendo"), InlineData("windows"), InlineData("mac"), InlineData("linux")]
    public void Kuerzel(string stil)
    {
        var (w, root) = Fenster(stil);
        try
        {
            void OhneFokus() { w.Focusable = true; w.Focus(); Settle(); Assert.True(w.FocusManager.GetFocusedElement() is null or MainWindow, "Fokus: " + w.FocusManager.GetFocusedElement()); }
            foreach (var key in new[] { Q, K, N })
            {
                w.Show(key); Settle(); OhneFokus(); var vorher = w.ProgramDocs(key).Count; Taste(w, Key.N, RawInputModifiers.Control); Assert.Equal(vorher + 1, w.ProgramDocs(key).Count); // Startseite
                OhneFokus(); Taste(w, Key.N, RawInputModifiers.Control); Assert.Equal(vorher + 2, w.ProgramDocs(key).Count);
                OhneFokus(); Taste(w, Key.W, RawInputModifiers.Control); Assert.Equal(vorher + 1, w.ProgramDocs(key).Count);
            }
            var d = Neu(w, Q, "beispiel"); int Fragen() => MainWindow.QuizOf(d).Fragen.Count;
            OhneFokus(); Taste(w, Key.D, RawInputModifiers.Control); Assert.Equal(6, Fragen()); OhneFokus(); Taste(w, Key.Z, RawInputModifiers.Control); Assert.Equal(5, Fragen());
            OhneFokus(); Taste(w, Key.N, RawInputModifiers.Control | RawInputModifiers.Shift); Assert.Equal(6, Fragen());
            Klick(w, "quiz-q-0"); Taste(w, Key.D, RawInputModifiers.Control); Assert.Equal(7, Fragen()); // Fokus in der Seite
            Klick(w, "quiz-q-0"); Tippe(w, "quiz-q-0-text", "Neuer Text D N S"); Assert.Equal(7, Fragen()); Taste(w, Key.D, RawInputModifiers.Control); Assert.Equal(8, Fragen()); Assert.Equal("Neuer Text D N S", MainWindow.QuizOf(d).Fragen[0].Text);
            w.QuizChange(d, "ein Satz", q => q.Fragen.RemoveRange(1, q.Fragen.Count - 1)); w.Show(Q); Settle(); OhneFokus(); Assert.Null(Wenn<Control>(w, "quiz-play-check")); Taste(w, Key.F5); Assert.NotNull(Wenn<Control>(w, "quiz-play-check"));
            // anderes Programm vorn: das Kürzel trifft nur dieses
            w.Show(K); Settle(); OhneFokus(); Taste(w, Key.D, RawInputModifiers.Control); Assert.Equal(1, Fragen());
        }
        finally { Zu(w, root, stil); }
    }

    // ---------- 7 Beschädigte Dateien ----------

    [AvaloniaTheory(DisplayName = "T-0829d2 Beschädigte Datei: Quiz, Kurs und Nachhilfe öffnen nicht leer, sagen warum und lassen die Datei unverändert")]
    [InlineData(Q, """{"quiz":{"titel":"Mein Quiz","fragen":[{"typ":"auswahl","text":"Wichtig","punkte":"zwei"}]}}""", "Frage 1")] [InlineData(Q, """{"quiz":{"titel":"Mein Quiz","fragen":[null]}}""", "Frage 1")]
    [InlineData(K, """{"kurs":{"titel":"Mein Kurs","kapitel":[{"titel":"K","lektionen":[null]}]}}""", "beschädigt")] [InlineData(N, """{"fach":"mathe","klasse":5,"themen":["x"]}""", "Lernstand")]
    public void Beschaedigt(string key, string json, string nennt)
    {
        var (w, root) = Fenster();
        try
        {
            var gut = Neu(w, key); var pfad = Path.Combine(root, "kaputt.tdoc"); new ProgramDocument(gut.Studio, "Kaputt", (JsonObject)JsonNode.Parse(json)!).Save(pfad); var vorher = File.ReadAllBytes(pfad); var n = w.ProgramDocs(key).Count;
            var e = Assert.Throws<InvalidDataException>(() => w.ProgramOpen(key, pfad)); Assert.Contains(nennt, e.Message); Assert.Contains("Sicherungskopie", e.Message); Assert.Equal(n, w.ProgramDocs(key).Count); Assert.NotNull(w.ProgramMismatch(key));
            w.Show(key); Settle(); Assert.Equal(vorher, File.ReadAllBytes(pfad));
            // dieselben Daten in einem schon offenen Dokument: ändern lehnt ab statt zu überschreiben
            if (key == N) return; gut.Edit("von außen", x => x[key == Q ? "quiz" : "kurs"] = ((JsonObject)JsonNode.Parse(json)!)[key == Q ? "quiz" : "kurs"]!.DeepClone()); var stand = gut.Data.ToJsonString();
            Assert.Throws<Trendo.Core.Business.BizDatenException>(() => { if (key == Q) w.QuizChange(gut, "x", q => q.Titel = "Neu"); else w.CourseChange(gut, "x", c => c.Titel = "Neu"); }); Assert.Equal(stand, gut.Data.ToJsonString()); w.Show(key); Settle();
        }
        finally { Zu(w, root); }
    }

    // ---------- 5 Bildantworten ----------

    [AvaloniaFact(DisplayName = "T-0829d2 Bildantworten: Spiel, Auswertung, PDF, Export-Meldung und Karteikarten benennen das Bild oder sagen, was fehlt")]
    public void Bildantworten()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Neu(w, Q); w.QuizChange(d, "Bilder", q => { Bildquiz(q); q.Fragen.RemoveAt(1); q.AntwortenMischen = false; q.Fragen[0].Antworten.Reverse(); }); w.Show(Q); Settle();
            w.QuizStartPlay(d); w.Show(Q); Settle(); Assert.Contains("Bild A", Texte(w)); Klick(w, "quiz-play-opt-0"); Klick(w, "quiz-play-check"); Assert.Contains("Lösung: Bild B", Texte(w)); Bild(w, "d2-bildantwort"); Klick(w, "quiz-play-next"); Assert.Contains("– Bild B", Texte(w)); w.QuizStopPlay(d);
            var mit = Path.Combine(root, "m.pdf"); QuizPdf.Write(MainWindow.QuizOf(d), mit); Assert.Contains("Bild A", PdfView.Text(mit, 0)); Assert.Matches(@"1\.\s*Bild B", PdfView.Text(mit, 1)); var ohne = Path.Combine(root, "o.pdf"); MainWindow.QuizOf(d).Also(q => { q.Fragen[0].Antworten.ForEach(a => a.Text = "Wort"); QuizPdf.Write(q, ohne); });
            if (Environment.GetEnvironmentVariable("TRENDO_BILD_ORDNER") is { Length: > 0 } dir) File.Copy(mit, Path.Combine(dir, "d2-loesungsblatt.pdf"), true);
            w.Show(Q); Settle(); w.QuizCheckNow(d); w.Show(Q); Settle(); Assert.Contains("Antworten nur als Bild", Texte(w));
            Assert.Equal(0, w.QuizToCards(d)); w.Show(Q); Settle(); Assert.Contains("Ihre Lösung ist nur ein Bild", Texte(w)); Assert.DoesNotContain(w.Learn.Store.Cards, c => c.Back.Trim().Length == 0 || c.Front.Contains("Welches Bild"));
            foreach (var art in new[] { "gift", "text" }) { BandSchalten(w, true); w.Show(Q); Settle(); BueroAusbau_Ui.Cmd(w, "prog-export-" + art); Settle(); Assert.Contains("die Bilder selbst fehlen", Texte(w)); Assert.Contains("Exportiert: ", Texte(w)); }
        }
        finally { Zu(w, root); }
    }

    // ---------- 6 und Kleinigkeiten: Live ----------

    static async Task<(int Status, byte[] Daten, string? Typ)> Post(HttpClient http, QuizLiveServer s, string p, string json)
    {
        var t = Task.Run(async () => { using var a = await http.PostAsync(s.Url + p, new StringContent(json, Encoding.UTF8, "application/json")); return ((int)a.StatusCode, await a.Content.ReadAsByteArrayAsync(), a.Content.Headers.ContentType?.MediaType); });
        await Bis(() => t.IsCompleted, "Antwort auf " + p); return await t;
    }
    static JsonObject Json(byte[] b) => (JsonObject)JsonNode.Parse(b)!;

    [AvaloniaFact(DisplayName = "T-0829d2 Live: 30 Geräte laden jedes Bild einmal; die laufenden Abfragen bleiben klein, fremde und künftige Bilder gibt es nicht")]
    public async Task Live_Bilder()
    {
        var q = new Quiz(); Bildquiz(q); q.FragenMischen = false; var l = new QuizLive(q); using var s = new QuizLiveServer(l, IPAddress.Loopback); using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        var k = new List<string>(); for (var i = 0; i < 30; i++) k.Add((string)Json((await Post(http, s, "beitreten", $$"""{"code":"{{l.Code[..3]}} {{l.Code[3..]}}","name":"Gerät {{i}}"}""")).Daten)["schluessel"]!);
        l.Starten(); long abfragen = 0; foreach (var g in k) for (var n = 0; n < 5; n++) { var z = await Post(http, s, "zustand", $$"""{"schluessel":"{{g}}"}"""); Assert.Equal(200, z.Status); abfragen += z.Daten.Length; Assert.DoesNotContain("base64", Encoding.UTF8.GetString(z.Daten)); }
        Assert.True(abfragen / 150 < 1000, $"{abfragen / 150} Bytes je Abfrage");
        string B(string key, int pos, int nr) => $$"""{"schluessel":"{{key}}","frage":{{pos}},"nr":{{nr}}}""";
        foreach (var nr in new[] { 0, 1, 2 }) { var b = await Post(http, s, "bild", B(k[0], 0, nr)); Assert.Equal(200, b.Status); Assert.Equal("image/png", b.Typ); Assert.Equal(QuizBild.Bytes(q.Bilder![nr == 0 ? "b3" : q.Fragen[0].Antworten[l.AntwortFolge[nr - 1]].Bild!]), b.Daten); }
        foreach (var falsch in new[] { B("fremd", 0, 1), B(k[0], 1, 0), B(k[0], 0, 3), B(k[0], 0, -1), """{"schluessel":5,"frage":"x"}""" }) Assert.Equal(404, (await Post(http, s, "bild", falsch)).Status);
        using var r = await http.GetAsync(s.Url); Assert.Contains("img-src blob:", r.Headers.GetValues("Content-Security-Policy").Single()); using var g2 = await http.GetAsync(s.Url + "bild"); Assert.Equal(HttpStatusCode.NotFound, g2.StatusCode);
    }

    [AvaloniaFact(DisplayName = "T-0829d2 Live: ein Gerät mit 200 Leerverbindungen sperrt die anderen nicht aus; unlesbarer Name gibt eine deutsche Meldung")]
    public async Task Live_Leerverbindungen_und_Name()
    {
        var q = new Quiz(); Bildquiz(q); var l = new QuizLive(q); using var s = new QuizLiveServer(l, IPAddress.Loopback); var leer = new List<TcpClient>();
        try
        {
            for (var i = 0; i < 200; i++) { var c = new TcpClient(); await c.ConnectAsync(IPAddress.Loopback, s.Port); leer.Add(c); }
            using var anders = new HttpClient(new SocketsHttpHandler { ConnectCallback = async (x, ct) => { var so = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp); so.Bind(new IPEndPoint(IPAddress.Parse("127.0.0.2"), 0)); await so.ConnectAsync(IPAddress.Loopback, s.Port, ct); return new NetworkStream(so, true); } }) { Timeout = TimeSpan.FromSeconds(2) };
            var a = await Post(anders, s, "beitreten", $$"""{"code":"{{l.Code}}","name":"Ada"}"""); Assert.Equal(200, a.Status);
            foreach (var name in new[] { "\\ud800", "a\\udc00b" }) { var e = await Post(anders, s, "beitreten", $$"""{"code":"{{l.Code}}","name":"{{name}}"}"""); Assert.Equal(409, e.Status); Assert.Contains("Dieser Name lässt sich nicht lesen", (string?)Json(e.Daten)["fehler"]); }
            Assert.Equal(200, (await Post(anders, s, "beitreten", $$"""{"code":"{{l.Code}}","name":"Zoë 🎈 Ärmel"}""")).Status); Assert.Contains("Zoë 🎈 Ärmel", l.Namen);
        }
        finally { foreach (var c in leer) c.Dispose(); }
    }

    [AvaloniaFact(DisplayName = "T-0829d2 Live: zweimal „Zusammen spielen“ mit offener Rückfrage startet nur ein Spiel; geschlossenes Quiz startet keins; andere Netzwerkadresse wählbar")]
    public async Task Live_Start()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Neu(w, Q, "beispiel"); var frage = new TaskCompletionSource<bool>(); var gefragt = 0; w.FreigabeConfirm = _ => { gefragt++; return frage.Task; };
            w.QuizLiveNetze = () => [("WLAN", IPAddress.Loopback), ("Kabel", IPAddress.Parse("127.0.0.3"))];
            var a = w.QuizLiveStarten(d); var b = w.QuizLiveStarten(d); await Bis(() => gefragt == 2, "beide Rückfragen"); frage.SetResult(true); await Bis(() => a.IsCompleted && b.IsCompleted, "beide Starts"); Settle();
            var s = w.QuizLiveJetzt!; Assert.Contains("Es läuft schon ein gemeinsames Spiel", Texte(w)); w.Show(Q); Settle(); Assert.Equal(s.Url, V<SelectableTextBlock>(w, "quiz-live-adresse").Text); Assert.Same(s, w.QuizLiveJetzt); Bild(w, "d2-live-netz");
            V<ComboBox>(w, "quiz-live-netz").SelectedIndex = 1; Settle(); var neu = w.QuizLiveJetzt!; Assert.Equal("127.0.0.3", neu.Adresse.ToString()); Assert.Equal(s.Spiel.Code, neu.Spiel.Code); Assert.Equal(neu.Url, V<SelectableTextBlock>(w, "quiz-live-adresse").Text);
            using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) }) { var t = http.GetAsync(neu.Url); await Bis(() => t.IsCompleted, "neue Adresse"); Assert.Equal(HttpStatusCode.OK, (await t).StatusCode); var alt = http.GetAsync(s.Url); await Bis(() => alt.IsCompleted, "alte Adresse"); Assert.True(alt.IsFaulted); }
            neu.Spiel.Beitreten(neu.Spiel.Code, "Ada"); w.QuizLivePruefen(); Settle(); Assert.Null(Wenn<ComboBox>(w, "quiz-live-netz")); Assert.Throws<InvalidOperationException>(() => w.QuizLiveAdresse(IPAddress.Loopback)); Klick(w, "quiz-live-ende");
            frage = new(); gefragt = 0; w.FreigabeConfirm = _ => { gefragt++; return frage.Task; }; var c = w.QuizLiveStarten(d); await Bis(() => gefragt == 1, "Rückfrage"); w.ProgramClose(Q, w.ProgramDocs(Q).IndexOf(d)); frage.SetResult(true); await Bis(() => c.IsCompleted, "Start"); Assert.Null(w.QuizLiveJetzt);
        }
        finally { Zu(w, root); }
    }

    [Fact(DisplayName = "T-0829d2 Live: echte Netzwerkadapter mit Router stehen vor virtuellen und VPN-Adaptern")]
    public void Netzrang()
    {
        const NetworkInterfaceType E = NetworkInterfaceType.Ethernet, F = NetworkInterfaceType.Wireless80211;
        var wlan = ShareServer.NetzRang("WLAN", "Intel(R) Wi-Fi 6 AX201", F, true); var kabelOhne = ShareServer.NetzRang("Ethernet", "Realtek PCIe GbE", E, false);
        foreach (var v in new[] { ShareServer.NetzRang("vEthernet (WSL)", "Hyper-V Virtual Ethernet Adapter", E, true), ShareServer.NetzRang("Ethernet 3", "VirtualBox Host-Only Ethernet Adapter", E, false), ShareServer.NetzRang("Firma", "WireGuard Tunnel", NetworkInterfaceType.Tunnel, true), ShareServer.NetzRang("VMware Network Adapter VMnet8", "VMware", E, false) }) Assert.True(wlan < kabelOhne && kabelOhne < v);
    }

    // ---------- Statuszeile ----------

    [AvaloniaTheory(DisplayName = "T-0829d2 Statuszeile: mindestens 4,5:1 in jedem Stil, auch schmal und „Einfach“")]
    [InlineData("trendo", "dunkel"), InlineData("trendo", "hell"), InlineData("windows", "hell"), InlineData("mac", "hell"), InlineData("mac", "dunkel"), InlineData("linux", "hell"), InlineData("linux", "dunkel")]
    public void Statuszeile(string stil, string design)
    {
        var schlecht = new List<string>();
        foreach (var stufe in new[] { UserLevel.Einfach, UserLevel.Erweitert })
        {
            var (w, root) = Fenster(stil, design, 1100, 760, stufe);
            try { foreach (var key in new[] { Q, N }) { Neu(w, key, key == Q ? "beispiel" : "leer"); Bild(w, $"d2-status-{stil}-{design}-{stufe}-{key}"); schlecht.AddRange(Kontraste(w.Find<Control>("prog-status")).Select(x => $"{stufe} {key}: {x}")); } }
            finally { Zu(w, root, stil, design); }
        }
        Assert.True(schlecht.Count == 0, string.Join("\n", schlecht));
    }
}
