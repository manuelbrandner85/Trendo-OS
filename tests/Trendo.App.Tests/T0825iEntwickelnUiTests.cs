using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Entwickeln.Spielserver;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Pixel;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825i: Pixel-Spiele mit dem Spiele-Server, Kinderprofil in den Paketen b und c.</summary>
[Collection("Claude")]
public class T0825iEntwickeln_Ui
{
    const string PX = MainWindow.PixelKey, GS = MainWindow.SpielserverKey;
    const string AlteRegel = "content=\"default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src data:\"";

    /// <summary>X gibt 10 Punkte, nach vier Sekunden ist das Spiel gewonnen.</summary>
    static PixelSpiel Kurz(string name)
    {
        var s = PixelVorlagen.Neu("leer", "t0825i"); s.Name = name; s.Regeln = [new() { Id = "r1", Wenn = "taste", Dann = [new() { Was = "punkte", N = 10 }] }, new() { Id = "r2", Wenn = "zeit", N = 4, Dann = [new() { Was = "gewonnen" }] }]; Assert.Null(s.Problem()); return s;
    }
    static void Setz(ProgramDocument d, PixelSpiel s) => d.Edit("Testspiel", x => { foreach (var (k, v) in s.Json().ToList()) x[k] = v?.DeepClone(); });
    static string Www(MainWindow w, string root, ProgramDocument g) => Directory.GetDirectories(root, "www", SearchOption.AllDirectories).Single(o => Path.GetFileName(Path.GetDirectoryName(o)) == MainWindow.GsLies(g).Kennung);

    [Fact(DisplayName = "T-0825i Pixel-Spiele: Ohne Bestenliste bleibt die HTML-Datei ohne Netz, mit ihr spricht sie nur mit dem eigenen Server; Prüfsumme und Spielcode bleiben gleich")]
    public void Html()
    {
        var s = Kurz("Sprung </style> & \"Co\""); var aus = PixelExport.Html(s); var j = s.Json().ToJsonString(); var summe = s.SpielSumme(); Assert.Contains(AlteRegel, aus); Assert.DoesNotContain("spielserver", aus, StringComparison.OrdinalIgnoreCase); Assert.DoesNotContain("connect-src", aus); Assert.DoesNotContain("bestenliste", j);
        s.Bestenliste = true; var an = PixelExport.Html(s, "a\"><b>"); Assert.Equal(summe, s.SpielSumme()); Assert.DoesNotContain(AlteRegel, an); Assert.Contains("content=\"default-src 'none'; script-src 'self' 'unsafe-inline'; connect-src 'self'; style-src 'unsafe-inline'; img-src data:\"", an); Assert.Contains("<script src=\"spielserver.js\"></script>", an); Assert.DoesNotContain("<b>", an); Assert.Single(System.Text.RegularExpressions.Regex.Matches(an, "Content-Security-Policy"));
        static string Teil(string h) { var i = h.IndexOf("<script type=\"application/json\" id=\"daten\">", StringComparison.Ordinal); return h[i..h.IndexOf("</script>", h.LastIndexOf("id=\"tondaten\"", StringComparison.Ordinal) + 400, StringComparison.Ordinal)]; }
        Assert.Equal(Teil(aus), Teil(an)); Assert.True(PixelSpiel.Aus(s.Json()).Bestenliste); s.Bestenliste = false; Assert.Equal(aus, PixelExport.Html(s)); Assert.Equal(j, s.Json().ToJsonString());
        foreach (var (name, soll) in new[] { ("index", "Spiel index"), ("INDEX", "Spiel INDEX"), ("con", "Spiel con"), ("../..\\böse", "böse"), ("", "Spiel"), ("a\0b:c", "a b c"), ("\uD800", "Spiel"), (".versteckt", "versteckt"), ("Sprung & Co.", "Sprung Co") }) Assert.Equal(soll, SpielserverPlan.SeitenName(name));
    }

    [AvaloniaFact(DisplayName = "T-0825i Pixel-Spiele: Ein Klick legt das Spiel unter eigenem Namen auf den laufenden Server, ersetzt nichts und legt dasselbe Spiel nicht doppelt ab; auch Claude darf es, bei einem fremden Server nicht", Timeout = 120_000)]
    public async Task Ablegen()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, PX, "leer"); Setz(d, Kurz("index")); w.Show(PX); Settle(); Assert.Contains("Bestenliste ein", Assert.Throws<InvalidOperationException>(() => w.PgServer(d)).Message); w.Find<CheckBox>("pg-e-bestenliste").IsChecked = true; Settle(); Assert.True(MainWindow.PgSpiel(d).Bestenliste); Assert.Contains("Starte zuerst", Assert.Throws<InvalidOperationException>(() => w.PgServer(d)).Message);
            var g = Open(w, GS, "beispiel"); await w.GsStart(g); var s = w.GsServer(g)!; var www = Www(w, root, g); var start = File.ReadAllText(Path.Combine(www, "index.html")); File.WriteAllText(Path.Combine(www, "Spiel index.html"), "meins");
            w.Show(PX); Settle(); Tap(w, "pg-e-server"); Assert.Contains("„Spiel index 2.html“ liegt auf dem Server", w.ProgramMessage(PX)); var adresse = w.PgServer(d); Assert.Equal($"http://127.0.0.1:{s.Port}/Spiel%20index%202.html", adresse); Assert.Equal("meins", File.ReadAllText(Path.Combine(www, "Spiel index.html"))); Assert.Equal(start, File.ReadAllText(Path.Combine(www, "index.html"))); Assert.Equal(3, Directory.GetFiles(www, "*.html").Length);
            using var h = new HttpClient(); Assert.Contains("data-liste=\"punkte\"", await h.GetStringAsync(adresse)); w.PgAendern(d, "Test", x => x.Farben[0] = "#112233"); w.PgServer(d); Assert.True(File.Exists(Path.Combine(www, "Spiel index 3.html"))); Assert.Empty(Directory.GetFiles(www, "*.teil*"));
            var m = await PlatteE2E.Bridge(w, PX, Path.Combine(root, "c")); Task<PlatteE2E.Antwort> B(string b) => PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = b }, true); w.PgAendern(d, "Test", x => x.Farben[0] = "#223344"); var r = await B("pg-server"); Assert.False(r.Failed, r.Text); Assert.True(File.Exists(Path.Combine(www, "Spiel index 4.html")), r.Text);
            g.Edit("x", x => x["name"] = "Fremd"); g.NeueHerkunft(); w.PgAendern(d, "Test", x => x.Farben[0] = "#334455"); r = await B("pg-server"); Assert.Contains("kommt nicht von diesem PC", r.Text); Assert.False(File.Exists(Path.Combine(www, "Spiel index 5.html")));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825i Pixel-Spiele ECHT im Browser (leeres Profil, 127.0.0.1): mit der Tastatur gespielt, Punkte gemeldet, Liste stimmt; ohne Server läuft das Spiel weiter", Timeout = 240_000)]
    public async Task Echt()
    {
        if ((Environment.GetEnvironmentVariable("TRENDO_T0825I_BROWSER") ?? WebsitePreview.FindBrowser()) is not { } exe) { Assert.Skip("Kein Edge oder Chrome auf diesem PC."); return; }
        var beleg = Environment.GetEnvironmentVariable("TRENDO_T0825I_BELEG"); var ct = TestContext.Current.CancellationToken; var (w, _, _) = Ui.Open(); var profil = Directory.CreateTempSubdirectory("t0825i-profil-").FullName; Process? p = null;
        try
        {
            var d = Open(w, PX, "huepfen"); var spiel = MainWindow.PgSpiel(d); var kurz = Kurz("x"); spiel.Name = "Hüpfen mit Liste"; spiel.Regeln.AddRange(kurz.Regeln.Select((r, i) => { r.Id = "t" + i; if (r.Wenn == "zeit") r.N = 11; return r; })); spiel.Bestenliste = true; Setz(d, spiel);
            var g = Open(w, GS, "beispiel"); await w.GsStart(g); var s = w.GsServer(g)!; var (fremd, _, _) = s.Buch.Anmelden("Erika Muster"); foreach (var l in s.Buch.Einstellungen.Listen) (l.MinSekunden, l.JeSekunde) = (0, 0); s.Buch.Melden(fremd, s.Buch.Lauf(fremd, "punkte"), 20); var adresse = w.PgServer(d);
            var si = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true }; foreach (var a in new[] { "--headless=new", "--mute-audio", "--no-first-run", "--no-default-browser-check", "--disable-extensions", "--disable-background-networking", "--remote-allow-origins=*", "--remote-debugging-port=0", "--user-data-dir=" + profil, "--window-size=1600,1000", "about:blank" }) si.ArgumentList.Add(a);
            p = Process.Start(si)!; _ = p.StandardOutput.ReadToEndAsync(ct); _ = p.StandardError.ReadToEndAsync(ct); var portDatei = Path.Combine(profil, "DevToolsActivePort"); string? port = null; for (var i = 0; i < 200 && port is null; i++) { try { if (File.Exists(portDatei)) port = File.ReadAllLines(portDatei).FirstOrDefault(); } catch (IOException) { } if (port is null) await Task.Delay(100, ct); } Assert.NotNull(port);
            using var h = new HttpClient(); using var seiten = JsonDocument.Parse(await h.GetStringAsync($"http://127.0.0.1:{port}/json/list", ct)); var ws = seiten.RootElement.EnumerateArray().First(x => x.GetProperty("type").GetString() == "page").GetProperty("webSocketDebuggerUrl").GetString()!; await using var c = await PhoneSendT0767Tests.Cdp.Open(ws, ct);
            async Task<string> E(string js) => (await c.Call("Runtime.evaluate", new { expression = js, returnByValue = true, awaitPromise = true }, ct)).GetProperty("result").TryGetProperty("value", out var v) ? v.ToString() : ""; async Task W(string js, int sek = 20) { for (var i = 0; i < sek * 10; i++) { if (await E(js) == "True") return; await Task.Delay(100, ct); } Assert.Fail(js + " · " + await E("document.body.innerText")); }
            async Task Taste(string code, string key, int vk) { await c.Call("Input.dispatchKeyEvent", new { type = "rawKeyDown", code, key, windowsVirtualKeyCode = vk }, ct); await Task.Delay(120, ct); await c.Call("Input.dispatchKeyEvent", new { type = "keyUp", code, key, windowsVirtualKeyCode = vk }, ct); await Task.Delay(120, ct); } async Task Bild(string n) { if (beleg is { Length: > 0 }) File.WriteAllBytes(Path.Combine(beleg, n), Convert.FromBase64String((await c.Call("Page.captureScreenshot", new { format = "png" }, ct)).GetProperty("data").GetString()!)); }
            const string Text = "document.getElementById('best-text').textContent"; await c.Call("Page.navigate", new { url = adresse }, ct); await W("document.readyState==='complete' && document.querySelectorAll('#best-liste tr').length===1"); Assert.Equal("Erika Muster", await E("document.querySelector('#best-liste td:nth-child(2)').textContent"));
            await E("document.getElementById('best-name').focus()"); await c.Call("Input.insertText", new { text = "Mia Beispiel" }, ct); await Taste("KeyM", "m", 77); Assert.Equal("Ton aus", await E("document.getElementById('ton').textContent")); await Taste("Enter", "Enter", 13); await W(Text + "==='Dieser Lauf zählt.'"); for (var i = 0; i < 6; i++) await Taste("KeyX", "x", 88); // ein ruckelnder Browser verpasst auch mal eine Taste; verglichen wird der echte Punktestand
            await Bild("pixel-spiel-im-lauf.png"); await W(Text + ".includes('Punkte. Dein bester Platz')", 40); var text = await E(Text); var mia = s.Buch.Plaetze("punkte").Single(x => x.Name == "Mia Beispiel"); Assert.True(mia.Punkte > 20, text); Assert.StartsWith($"{mia.Punkte} Punkte. Dein bester Platz: 1.", text); Assert.Equal(1, mia.Rang); await W("document.querySelectorAll('#best-liste tr').length===2"); Assert.Equal($"1|Mia Beispiel|{mia.Punkte}", await E("[...document.querySelectorAll('#best-liste tr.ich td')].map(x=>x.textContent).join('|')")); await Bild("pixel-spiel-bestenliste.png");
            await c.Call("Emulation.setTouchEmulationEnabled", new { enabled = true, maxTouchPoints = 2 }, ct); foreach (var breit in new[] { 320, 360, 412 }) { await c.Call("Emulation.setDeviceMetricsOverride", new { width = breit, height = 915, deviceScaleFactor = 1, mobile = true }, ct); Assert.Equal("True", await E("document.documentElement.scrollWidth<=" + breit)); /* T-0825k C6: sechs Bedienknöpfe, groß genug und ganz im Bild */ Assert.Equal("6", await E($"[...document.querySelectorAll('#touch button')].filter(b=>{{const r=b.getBoundingClientRect();return r.width>=44&&r.height>=44&&r.left>=0&&r.right<={breit}}}).length")); } Assert.Equal("True", await E("getComputedStyle(document.querySelector('.tasten')).display==='none'&&document.getElementById('pause').offsetHeight>=44")); await Bild("pixel-spiel-bestenliste-handy.png"); await c.Call("Emulation.setTouchEmulationEnabled", new { enabled = false }, ct); await c.Call("Emulation.clearDeviceMetricsOverride", new { }, ct);
            await s.DisposeAsync(); await Taste("Enter", "Enter", 13); await W(Text + ".includes('nicht erreichbar. Das Spiel geht trotzdem weiter.')"); var vor = await E("document.getElementById('spiel').toDataURL()"); await Task.Delay(700, ct); Assert.NotEqual(vor, await E("document.getElementById('spiel').toDataURL()")); await Bild("pixel-spiel-ohne-server.png");
        }
        finally { if (p is not null) { try { if (!p.HasExited) p.Kill(true); p.WaitForExit(8000); } catch (InvalidOperationException) { } p.Dispose(); } w.Close(); for (var i = 0; i < 20 && Directory.Exists(profil); i++) try { Directory.Delete(profil, true); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { await Task.Delay(250, CancellationToken.None); } }
    }

    static readonly string[] NurPerson = [GS + "/liste"];
    /// <summary>Jeder Export jedes neuen Studios, auch die in T0813ExportZiele.VonHand genannten mit echtem dotnet, cargo und vpk.</summary>
    [AvaloniaTheory(DisplayName = "T-0825i Exporte zweimal: Die Person und Claude bekommen jedes Mal eine neue Datei, keine vorhandene ändert sich", Timeout = 900_000)]
    [InlineData(MainWindow.DesktopappKey, "rechner")] [InlineData(MainWindow.InstallerKey, "leer")] [InlineData(MainWindow.KonsoleKey, "umrechnen")] [InlineData(MainWindow.AddonKey, "")] [InlineData(MainWindow.AndroidKey, "")] [InlineData(MainWindow.TvUhrKey, "")] [InlineData(MainWindow.ErwKey, "")]
    [InlineData(MainWindow.ServerKey, "")] [InlineData(GS, "beispiel")] [InlineData(MainWindow.ChatbotKey, "")] [InlineData(MainWindow.DokuKey, "")]
    public async Task Zweimal(string key, string vorlage)
    {
        var fehlt = key == MainWindow.InstallerKey ? Trendo.Core.Entwickeln.Setup.SetupBau.Fehlt() : null; if (fehlt is not null) Assert.Skip(fehlt); var (w, _, root) = Ui.Open();
        try
        {
            var spec = MainWindow.Programs[key]; var d = Open(w, key, vorlage == "" ? spec.Templates.First(t => t.Id != "leer").Id : vorlage); w.Show(key); Settle();
            if (key == MainWindow.InstallerKey) foreach (var a in new Func<ProgramDocument, Task>[] { w.IbBeispiel, w.IbPruefen, w.IbBauen }) { await a(d); await T0825aHilfe.Fertig(w, key); }
            if (key == GS) { await w.GsStart(d); var (id, _, _) = w.GsServer(d)!.Buch.Anmelden("Erika Muster"); foreach (var l in w.GsServer(d)!.Buch.Einstellungen.Listen) l.MinSekunden = 0; w.GsServer(d)!.Buch.Melden(id, w.GsServer(d)!.Buch.Lauf(id, "punkte"), 5); await w.GsLasttest(d, 2, 0.5); }
            string? ordner = null; Dictionary<string, string> Stand() => ordner is null ? [] : Directory.GetFiles(ordner).Where(f => !f.EndsWith(ProgramDocument.Extension, StringComparison.Ordinal)).ToDictionary(f => f, f => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(f)))); var log = new List<string>();
            void Pruefe(string was, Dictionary<string, string> vor, string text) { var nach = Stand(); Assert.True(nach.Count > vor.Count, $"{was}: keine neue Datei. {text}"); foreach (var (f, h) in vor) Assert.True(nach.GetValueOrDefault(f) == h, $"{was} hat „{Path.GetFileName(f)}“ geändert"); log.Add($"{was}: {string.Join(", ", nach.Keys.Except(vor.Keys).Select(Path.GetFileName))}"); }
            var geht = new List<string>(); foreach (var x in spec.Exports) for (var i = 1; i <= 2; i++)
            {
                w.Show(key); Settle(); var alt = w.ProgramMessage(key); var vor = Stand(); Tap(w, "prog-export-" + x.Name); await Until(() => w.ProgramMessage(key) is var t && t != alt && !w.DdLaeuft(key) && !t.StartsWith("Wird exportiert", StringComparison.Ordinal), 300_000, () => x.Name + ": " + w.ProgramMessage(key)); if (w.ProgramMessage(key) is var nein && (nein.Contains("Kein Dienst hat") || nein.Contains("VSIX"))) break; // Vorlage ohne eigenes Dockerfile oder nicht für VS Code
                Assert.True(w.ProgramMessage(key).StartsWith("Exportiert: ", StringComparison.Ordinal), x.Name + ": " + w.ProgramMessage(key)); ordner ??= Path.GetDirectoryName(w.ProgramMessage(key)["Exportiert: ".Length..].Trim()); Pruefe($"{x.Name}, Person {i}", vor, w.ProgramMessage(key)); if (i == 2) geht.Add(x.Name);
            }
            var m = await PlatteE2E.Bridge(w, key, Path.Combine(root, "c")); foreach (var n in geht) for (var i = 1; i <= 2; i++)
            {
                var vor = Stand(); var r = await PlatteE2E.Rufe(w, m, "exportieren", new() { ["format"] = n, ["datei"] = "von-claude-" + n }, true); if (NurPerson.Contains(key + "/" + n)) { Assert.True(r.Failed, n + ": " + r.Text); Assert.Equal(vor, Stand()); log.Add($"{n}: nur die Person. {r.Text}"); break; }
                Assert.False(r.Failed, n + ": " + r.Text); await Until(() => Stand().Count > vor.Count, 300_000, () => n + ": " + w.ProgramMessage(key)); await Task.Delay(50); Pruefe($"{n}, Claude {i}", vor, r.Text);
            }
            if (Environment.GetEnvironmentVariable("TRENDO_T0825I_BELEG") is { Length: > 0 } b) File.WriteAllLines(Path.Combine(b, "exporte-" + key + ".txt"), log); Assert.True(log.Count >= 8, string.Join("; ", log));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825i Kinderprofil: Auch Android, TV und Uhr, Browser-Erweiterungen, Server und Spiele-Server bauen, starten und exportieren für ein Kind kein Programm; Entwerfen geht", Timeout = 120_000)]
    public void Kinderprofil()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root); new UserSettings { Child = true, Name = "Kind" }.Save(root);
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher(), offline: false), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { ProgramBand = true }; w.Show(); Settle();
        try
        {
            w.GappSdkSuche = () => ("sdk", "java"); w.GappGradleDa = () => true; w.GappGradle = (_, _, _, _, _) => throw new InvalidOperationException("gebaut"); w.ErwBrowserSuche = () => [("edge", "Edge", "msedge.exe")]; w.ErwBrowserLauf = (_, _, _, _, _) => throw new InvalidOperationException("gestartet");
            foreach (var (key, befehle, exporte) in new (string, string[], string[])[] { (MainWindow.AndroidKey, ["an-pruefen", "an-apk"], ["kotlin", "web"]), (MainWindow.TvUhrKey, ["tu-pruefen", "tu-apk"], ["kotlin", "web"]), (MainWindow.ErwKey, ["ew-test", "ew-zeigen", "ew-ordner"], ["chrome", "edge", "firefox"]),
                (MainWindow.ServerKey, ["sv-start", "sv-stopp", "sv-stand", "sv-container-weg", "sv-daten-weg", "sv-ordner"], ["compose", "projekt", "dockerfile"]), (GS, ["gs-start", "gs-stopp", "gs-spiel-auf", "gs-ordner", "gs-last"], ["projekt", "browser", "godot", "einstellungen"]) })
            {
                var spec = MainWindow.Programs[key]; w.Show(key); Settle(); var d = w.ProgramNew(key, spec.Templates.First(t => t.Id != "leer").Id); w.Show(key); Settle(); Assert.True(w.EwVertraut(d)); d.Edit("Name", x => x["name"] = "Vom Kind"); Assert.Equal("Vom Kind", d.Data["name"]?.ToString());
                foreach (var b in befehle) { var c = spec.Ribbon.SelectMany(x => x.Cmds).Single(x => x.Name == b); var e = Record.Exception(() => { c.Run(d); }); Assert.True(e?.Message == MainWindow.NurErwachseneAusfuehren, $"{b}: {e?.Message ?? "lief durch"}"); Assert.False(w.DdLaeuft(key), b); }
                foreach (var n in exporte) { var x = spec.Exports.Single(y => y.Name == n); var ziel = Path.Combine(root, "kind" + x.Extension); var e = Record.Exception(() => x.Write(d, ziel)); Assert.True(e?.Message == MainWindow.NurErwachseneAusfuehren, $"{key}/{n}: {e?.Message ?? "lief durch"}"); Assert.False(File.Exists(ziel)); }
            }
            var p = Open(w, PX, "leer"); w.PgBestenliste(p); Assert.Equal(MainWindow.NurErwachseneAusfuehren, Assert.Throws<InvalidOperationException>(() => w.PgServer(p)).Message);
        }
        finally { w.Close(); }
    }
}
