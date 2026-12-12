using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Trendo.Core;

// Liegt im App-Projekt, nicht in Trendo.Core: die lokale Vorschau braucht den Loopback-Host und Chrome.
// QA-019 verbietet System.Net.Http und System.Net.Sockets in der Kernbibliothek.

public sealed record WebsitePreviewResult(bool Ok, string Path, string Note);

/// <summary>Bildvorschau über einen lokalen Chrome oder Chromium. Kein CDN, kein WebView im Fenster.</summary>
public static partial class WebsitePreview
{
    public static string? FindBrowser()
    {
        foreach (var name in new[] { "google-chrome", "google-chrome-stable", "chromium", "chromium-browser", "msedge", "microsoft-edge" })
            if (Cli.Find(name) is { } path) return path;
        if (!OperatingSystem.IsWindows()) return null;
        var roots = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        };
        foreach (var root in roots)
        {
            foreach (var rel in new[]
            {
                Path.Combine("Google", "Chrome", "Application", "chrome.exe"),
                Path.Combine("Microsoft", "Edge", "Application", "msedge.exe")
            })
            {
                var full = Path.Combine(root, rel);
                if (File.Exists(full)) return full;
            }
        }
        return null;
    }

    /// <summary><paramref name="errors"/>: sammelt Skriptfehler, Konsolen-Fehler und nicht gefundene Dateien der Seite („echt testen“).</summary>
    /// <param name="domPath">Falls gesetzt: Die fertig gezeichnete Seite wird dort als HTML abgelegt, und zu breiter Inhalt landet in <paramref name="errors"/> (Prüfung des Exports, A6).</param>
    public static async Task<WebsitePreviewResult> CaptureAsync(string projectDir, int width, int height, string pngPath, string? query = null, CancellationToken ct = default, List<string>? errors = null, string? domPath = null)
    {
        var index = Path.Combine(projectDir, "index.html");
        if (!File.Exists(index)) return new(false, "", "Die Seite hat keine index.html.");
        var browser = FindBrowser();
        if (browser is null) return new(false, "", "Kein Chrome oder Chromium. Die Bildvorschau geht hier nicht. Öffne die index.html im Browser.");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(pngPath))!);
        using var host = WebsiteHost.Start(projectDir);
        var url = host.Origin + "/index.html" + (string.IsNullOrWhiteSpace(query) ? "" : "?" + query.TrimStart('?'));
        await ShotAsync(browser, url, width, height, pngPath, ct, errors, domPath);
        return File.Exists(pngPath) ? new(true, pngPath, width < 700 ? "Handy" : "Desktop") : new(false, "", "Die Vorschau hat kein Bild geschrieben.");
    }

    /// <summary>T-0718: Eine schon ausgelieferte Seite (z. B. nach dem Hochladen auf den eigenen Server) unter ihrer Adresse in echtem Chrome öffnen –
    /// Bild, Skriptfehler und nicht gefundene Dateien wie bei <see cref="CaptureAsync"/>.</summary>
    public static async Task<WebsitePreviewResult> CaptureUrlAsync(string url, int width, int height, string pngPath, List<string>? errors = null, string? domPath = null, CancellationToken ct = default)
    {
        var browser = FindBrowser();
        if (browser is null) return new(false, "", "Kein Chrome oder Chromium. Die Bildvorschau geht hier nicht.");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(pngPath))!);
        await ShotAsync(browser, url, width, height, pngPath, ct, errors, domPath);
        return File.Exists(pngPath) ? new(true, pngPath, width < 700 ? "Handy" : "Desktop") : new(false, "", "Die Vorschau hat kein Bild geschrieben.");
    }

    static Task ShotAsync(string browser, string url, int width, int height, string pngPath, CancellationToken ct, List<string>? errors = null, string? domPath = null) =>
        RunBrowserAsync(browser, width, height, 45, ct, errors is null ? null : e => Collect(e, errors), async (cdp, tok) =>
        {
            await cdp.Call("Page.enable", new { }, tok);
            if (errors is not null) { await cdp.Call("Runtime.enable", new { }, tok); await cdp.Call("Log.enable", new { }, tok); }
            await cdp.Call("Emulation.setDeviceMetricsOverride", new { width, height, deviceScaleFactor = 1, mobile = width < 700 }, tok);
            await cdp.Call("Page.navigate", new { url }, tok);
            await WaitReady(cdp, tok);
            await Task.Delay(errors is null ? 400 : 1200, tok); // beim echten Test etwas länger laufen lassen, damit späte Fehler auffallen
            if (errors is not null) await cdp.Call("Runtime.evaluate", new { expression = "1" }, tok); // ausstehende Meldungen abholen
            if (domPath is not null)
            {
                var dom = await cdp.Call("Runtime.evaluate", new { expression = "document.documentElement.outerHTML", returnByValue = true }, tok);
                await File.WriteAllTextAsync(domPath, "<!doctype html>\n" + ResultValue(dom), tok);
                var over = await cdp.Call("Runtime.evaluate", new { expression = "Math.max(document.documentElement.scrollWidth, document.body ? document.body.scrollWidth : 0) - window.innerWidth", returnByValue = true }, tok);
                if (errors is not null && double.TryParse(ResultValue(over), System.Globalization.CultureInfo.InvariantCulture, out var extra) && extra > 1)
                    lock (errors) errors.Add($"Waagerechtes Scrollen bei {width} Pixeln Breite ({extra:0} Pixel zu breit).");
            }
            var shot = await cdp.Call("Page.captureScreenshot", new { format = "png" }, tok);
            var data = ResultString(shot, "data");
            if (string.IsNullOrWhiteSpace(data)) throw new InvalidOperationException("Chrome hat kein Bild geliefert.");
            await File.WriteAllBytesAsync(pngPath, Convert.FromBase64String(data), tok);
        });

    /// <summary>Warten, bis die Seite „fertig“ meldet (höchstens 8 s).</summary>
    static async Task WaitReady(Cdp cdp, CancellationToken tok)
    {
        var until = DateTime.UtcNow.AddSeconds(8);
        while (DateTime.UtcNow < until)
        {
            tok.ThrowIfCancellationRequested();
            var state = await cdp.Call("Runtime.evaluate", new { expression = "document.documentElement && document.documentElement.dataset.fertig || ''", returnByValue = true }, tok);
            if (ResultValue(state) == "1") break;
            await Task.Delay(120, tok);
        }
    }

    /// <summary>W3 (Stufe 3 Webseite bauen): Inhalt jeder exportierten Seite ins HTML legen, damit er ohne Skript lesbar ist (Suchmaschinen, Vorschauen).
    /// Ein Browser für alle Seiten; die Seiten laufen mit „?vorrendern“, also ohne Bewegung, damit der ruhende Zustand gespeichert wird.
    /// Liefert die Zahl der vorgerenderten Seiten oder einen Hinweis, wenn kein Chrome oder Edge da ist.</summary>
    public static async Task<(int Done, string? Note)> RenderStaticAsync(string outDir, IReadOnlyList<string> relPaths, CancellationToken ct = default)
    {
        var browser = FindBrowser();
        if (browser is null) return (0, "Kein Chrome oder Edge gefunden: Der Inhalt steht erst nach dem Laden der Seite im HTML.");
        if (relPaths.Count == 0) return (0, null);
        var done = 0;
        using var host = WebsiteHost.Start(outDir);
        // Zeitbudget: bis 8 s Warten je Seite plus Laden; bei sehr vielen Seiten höchstens 15 Minuten
        await RunBrowserAsync(browser, 1440, 900, Math.Clamp(20 + relPaths.Count * 10, 30, 900), ct, null, async (cdp, tok) =>
        {
            await cdp.Call("Page.enable", new { }, tok);
            foreach (var rel in relPaths)
            {
                var file = Path.Combine(outDir, rel.Replace('/', Path.DirectorySeparatorChar));
                var html = await File.ReadAllTextAsync(file, tok);
                if (!html.Contains(WebDesignExport.RootMarker, StringComparison.Ordinal)) continue; // schon vorgerendert
                await cdp.Call("Page.navigate", new { url = host.Origin + "/" + string.Join('/', rel.Split('/').Select(Uri.EscapeDataString)) + "?vorrendern" }, tok);
                await WaitReady(cdp, tok);
                await Task.Delay(150, tok);
                var inner = ResultValue(await cdp.Call("Runtime.evaluate", new { expression = "(function(){var r=document.getElementById('root');return document.documentElement.dataset.fertig==='1'&&r?r.innerHTML:'';})()", returnByValue = true }, tok));
                if (inner.Length == 0) continue;
                html = html.Replace(WebDesignExport.RootMarker, "<div id=\"root\">" + inner + "</div>", StringComparison.Ordinal)
                           .Replace("<noscript>Diese Seite braucht JavaScript.</noscript>\n", "", StringComparison.Ordinal);
                await File.WriteAllTextAsync(file, html, tok);
                done++;
            }
        });
        return (done, done < relPaths.Count ? $"{relPaths.Count - done} Seite(n) ließen sich nicht vorrendern." : null);
    }

    /// <summary>Z8/K6: HTML mit dem GrapesJS-Kern (assets/import.js im Editor-Bündel) in einen Baum übersetzen. Der Browser lädt dabei nur die Import-Seite aus dem Programm;
    /// das HTML wird als Text übergeben, nicht geladen – Bilder, Skripte oder Adressen darin ruft niemand ab.</summary>
    public static async Task<(string? Json, string? Error)> ParseHtmlAsync(string editorDir, string html, CancellationToken ct = default)
    {
        if (!File.Exists(Path.Combine(editorDir, "import.html")) || !File.Exists(Path.Combine(editorDir, "assets", "import.js"))) return (null, "Der HTML-Leser fehlt im Programm (Assets/webdesign/import.html).");
        var browser = FindBrowser();
        if (browser is null) return (null, "Zum Einlesen von HTML braucht Trendo Chrome oder Edge auf diesem PC.");
        string? json = null;
        using var host = WebsiteHost.Start(editorDir);
        await RunBrowserAsync(browser, 800, 600, 60, ct, null, async (cdp, tok) =>
        {
            await cdp.Call("Page.enable", new { }, tok);
            await cdp.Call("Page.navigate", new { url = host.Origin + "/import.html" }, tok);
            await WaitReady(cdp, tok);
            var r = await cdp.Call("Runtime.evaluate", new { expression = "window.trendoParseHtml(" + JsonSerializer.Serialize(html) + ")", returnByValue = true }, tok);
            json = ResultValue(r);
        });
        return string.IsNullOrEmpty(json) ? (null, "Das HTML ließ sich nicht lesen.") : (json, null);
    }

    /// <summary>T-0690: Eine Seite (z. B. ein gebautes Spiel) in echtem Chrome bedienen – mit echten Tastendrücken über den Debug-Kanal, nicht mit nachgebildeten Ereignissen.
    /// Schritte: „down“/„up“ (Taste, z. B. ArrowRight, Space, Enter, KeyX), „wait“ (Millisekunden), „eval“ (JavaScript, Wert kommt in die Ergebnisliste),
    /// „until“ (wartet höchstens <see cref="PlayStep.Ms"/> ms, bis der Ausdruck wahr ist; Ergebnis „true“ oder „false“), „shot“ (Bild als PNG nach <see cref="PlayStep.Arg"/>).</summary>
    public sealed record PlayStep(string Kind, string Arg = "", int Ms = 0);

    static readonly Dictionary<string, (int Vk, string Key)> PlayKeys = new()
    {
        ["ArrowLeft"] = (37, "ArrowLeft"), ["ArrowUp"] = (38, "ArrowUp"), ["ArrowRight"] = (39, "ArrowRight"), ["ArrowDown"] = (40, "ArrowDown"),
        ["Space"] = (32, " "), ["Enter"] = (13, "Enter"), ["Escape"] = (27, "Escape"), ["KeyX"] = (88, "x"), ["KeyE"] = (69, "e"), ["KeyN"] = (78, "n"), ["KeyP"] = (80, "p"), ["ShiftLeft"] = (16, "Shift"),
    };

    /// <summary>Liefert die Werte aller „eval“- und „until“-Schritte in Reihenfolge. Ohne Chrome/Edge: Ok = false mit Hinweis (nichts wird nachgebildet).</summary>
    public static async Task<(bool Ok, string Note, List<string> Values)> PlayAsync(string projectDir, IReadOnlyList<PlayStep> steps, int width = 800, int height = 640, List<string>? errors = null, int seconds = 90, CancellationToken ct = default)
    {
        var values = new List<string>();
        if (!File.Exists(Path.Combine(projectDir, "index.html"))) return (false, "Im Ordner liegt keine index.html.", values);
        var browser = FindBrowser();
        if (browser is null) return (false, "Kein Chrome oder Edge auf diesem PC – das Spiel lässt sich hier nicht automatisch im Browser prüfen.", values);
        using var host = WebsiteHost.Start(projectDir);
        await RunBrowserAsync(browser, width, height, seconds, ct, errors is null ? null : e => Collect(e, errors), async (cdp, tok) =>
        {
            await cdp.Call("Page.enable", new { }, tok);
            if (errors is not null) { await cdp.Call("Runtime.enable", new { }, tok); await cdp.Call("Log.enable", new { }, tok); }
            await cdp.Call("Emulation.setDeviceMetricsOverride", new { width, height, deviceScaleFactor = 1, mobile = false }, tok);
            await cdp.Call("Page.navigate", new { url = host.Origin + "/index.html" }, tok);
            async Task<string> Eval(string js) => ResultValue(await cdp.Call("Runtime.evaluate", new { expression = js, returnByValue = true }, tok));
            async Task<bool> Until(string js, int ms)
            {
                var end = DateTime.UtcNow.AddMilliseconds(Math.Max(100, ms));
                while (DateTime.UtcNow < end) { if (await Eval("!!(" + js + ")") is "True" or "true") return true; await Task.Delay(50, tok); }
                return false;
            }
            await Until("document.readyState==='complete'", 8000);
            foreach (var s in steps)
            {
                tok.ThrowIfCancellationRequested();
                switch (s.Kind)
                {
                    case "down" or "up":
                        if (!PlayKeys.TryGetValue(s.Arg, out var k)) throw new ArgumentException("Unbekannte Taste: " + s.Arg);
                        await cdp.Call("Input.dispatchKeyEvent", new { type = s.Kind == "down" ? "rawKeyDown" : "keyUp", code = s.Arg, key = k.Key, windowsVirtualKeyCode = k.Vk, nativeVirtualKeyCode = k.Vk }, tok);
                        if (s.Ms > 0) await Task.Delay(s.Ms, tok);
                        break;
                    case "wait": await Task.Delay(s.Ms, tok); break;
                    case "stop": host.Dispose(); break; // T-0825b: Server aus, die Seite muss aus ihrem Offline-Speicher laufen
                    case "install": values.Add(InstallProblem(await cdp.Call("Page.getInstallabilityErrors", new { }, tok))); break;
                    case "eval": values.Add(await Eval(s.Arg)); break;
                    case "until": values.Add(await Until(s.Arg, s.Ms) ? "true" : "false"); break;
                    case "shot":
                        var data = ResultString(await cdp.Call("Page.captureScreenshot", new { format = "png" }, tok), "data");
                        if (!string.IsNullOrWhiteSpace(data)) { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(s.Arg))!); await File.WriteAllBytesAsync(s.Arg, Convert.FromBase64String(data), tok); }
                        break;
                    default: throw new ArgumentException("Unbekannter Schritt: " + s.Kind);
                }
            }
            if (errors is not null) await Eval("1"); // ausstehende Fehlermeldungen abholen
        });
        return (true, Path.GetFileName(browser), values);
    }

    /// <summary>T-0825b: was den Browser am Installieren der Web-App hindert, leer = nichts.</summary>
    static string InstallProblem(JsonDocument e) => e.RootElement.TryGetProperty("result", out var r) && r.TryGetProperty("installabilityErrors", out var l) ? string.Join(", ", l.EnumerateArray().Select(x => x.GetProperty("errorId").GetString())) : "keine Auskunft";

    /// <summary>Chrome ohne Fenster starten, mit dem Debug-Kanal verbinden und <paramref name="work"/> ausführen. Danach endet Chrome samt Hilfsprozessen sicher.</summary>
    static async Task RunBrowserAsync(string browser, int width, int height, int seconds, CancellationToken ct, Action<JsonElement>? onEvent, Func<Cdp, CancellationToken, Task> work)
    {
        // T-0729: eigenes Profil je Lauf; es wird ganz unten genau einmal gelöscht – erst nach dem Ende aller Chrome-Prozesse (Job) und mit Wiederholungen.
        // Das Löschen läuft ohne den Aufrufer-Thread zu blockieren (DeleteAsync), denn die Vorschau wird oft vom Oberflächen-Thread gestartet.
        var profile = TempDir.Create("trendo-chrome-").Path;
        try
        {
            var port = FreePort();
            var psi = new ProcessStartInfo(browser)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (var arg in new[]
            {
                "--headless=new", "--no-sandbox", "--disable-dev-shm-usage", "--hide-scrollbars", "--no-first-run",
                "--disable-extensions", "--disable-background-networking", "--remote-allow-origins=*",
                "--remote-debugging-port=" + port, "--user-data-dir=" + profile, "--window-size=" + width + "," + height,
                "--use-gl=angle", "--use-angle=swiftshader", "--enable-unsafe-swiftshader", "about:blank"
            }) psi.ArgumentList.Add(arg);
            using var job = new ProcessJob(); // Chrome-Hilfsprozesse enden mit dem Job – Kill(true) erwischt nicht alle
            using var process = Process.Start(psi) ?? throw new InvalidOperationException("Chrome ließ sich nicht starten.");
            job.Add(process);
            _ = process.StandardOutput.ReadToEndAsync();
            _ = process.StandardError.ReadToEndAsync();
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
            ClientWebSocket? socket = null;
            // ReceiveAsync und GetStringAsync lassen den Abbruch auf diesem Chrome oft liegen. Dann bleibt der Prozess stehen.
            using var wake = timeout.Token.Register(() => Cut(socket, http, process));
            try
            {
                var task = Run();
                var done = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds))); // Prüfung 04.11.2026: unter Last (oder auf langsamen PCs) reichten 27 s nicht
                if (done != task)
                {
                    Cut(socket, http, process);
                    var again = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(2)));
                    if (again != task) throw new TimeoutException("Die Vorschau hat nicht rechtzeitig geantwortet.");
                }
                await task;
            }
            finally
            {
                Cut(socket, http, process);
                try { socket?.Dispose(); } catch { /* schon zu */ }
                // T-0826c: alle Chrome-Prozesse beenden UND abwarten, bis Windows sie abgebaut hat – erst dann ist das Profil frei. Vorher wurde nur der
                // Hauptprozess 3 s abgewartet; unter Volllast hielten die übrigen das Profil noch bis zu 55 s (gemessen), das Löschen unten gab nach 5 s auf.
                // Im Thread-Pool, nicht auf dem Oberflächen-Thread.
                await Task.Run(() => { job.TerminateAndWait(TimeSpan.FromSeconds(90)); try { process.WaitForExit(3000); } catch (InvalidOperationException) { } }).ConfigureAwait(false);
                job.Dispose(); // was dann noch lebt, endet spätestens hier
            }

            async Task Run()
            {
                var wsUrl = await PageSocket(http, port, process, timeout.Token);
                socket = new ClientWebSocket();
                await socket.ConnectAsync(new Uri(wsUrl), timeout.Token);
                await work(new Cdp(socket) { OnEvent = onEvent }, timeout.Token);
            }
        }
        finally
        {
            // Hier sind job und process schon entsorgt (Ende des using-Blocks oben) – Chrome ist also beendet.
            // Chrome-Hilfsprozesse geben Dateien nach dem Job-Ende oft erst nach Sekunden frei (Befund: 585 Profile à 70 MB blieben liegen)
            await TempDir.DeleteAsync(profile, attempts: 25, delayMs: 200).ConfigureAwait(false);
        }
    }

    /// <summary>Fehlermeldung der Seite in verständlicher Form merken (ohne Adresse des lokalen Servers).</summary>
    static void Collect(JsonElement e, List<string> errors)
    {
        var method = e.TryGetProperty("method", out var m) ? m.GetString() : null;
        if (!e.TryGetProperty("params", out var p)) return;
        string? text = null;
        if (method == "Runtime.exceptionThrown" && p.TryGetProperty("exceptionDetails", out var d))
        {
            var msg = d.TryGetProperty("exception", out var ex) && ex.TryGetProperty("description", out var desc) ? desc.GetString() : d.TryGetProperty("text", out var t) ? t.GetString() : "Fehler";
            var line = d.TryGetProperty("lineNumber", out var ln) ? ln.GetInt32() + 1 : 0;
            var src = d.TryGetProperty("url", out var u) ? System.IO.Path.GetFileName(new Uri(u.GetString() ?? "x:/", UriKind.Absolute).AbsolutePath) : "";
            text = $"Skriptfehler{(src.Length > 0 ? " in " + src : "")}{(line > 0 ? " Zeile " + line : "")}: {msg?.Split('\n')[0]}";
        }
        else if (method == "Runtime.consoleAPICalled" && p.TryGetProperty("type", out var ty) && ty.GetString() == "error" && p.TryGetProperty("args", out var args))
            text = "Konsole: " + string.Join(" ", args.EnumerateArray().Select(a => a.TryGetProperty("value", out var v) ? v.ToString() : a.TryGetProperty("description", out var ds) ? ds.GetString() : ""));
        else if (method == "Log.entryAdded" && p.TryGetProperty("entry", out var en) && en.TryGetProperty("level", out var lv) && lv.GetString() == "error")
        {
            var raw = en.TryGetProperty("text", out var tx) ? tx.GetString() ?? "Fehler" : "Fehler";
            var path = en.TryGetProperty("url", out var eu) && eu.GetString() is { Length: > 0 } uu && Uri.TryCreate(uu, UriKind.Absolute, out var lu) ? lu.AbsolutePath.TrimStart('/') : "";
            if (path.Equals("favicon.ico", StringComparison.OrdinalIgnoreCase)) return; // fehlendes Seitensymbol fragt der Browser von selbst an – kein Fehler der Seite
            text = raw.Contains("404") && path.Length > 0 ? $"Datei nicht gefunden: {path} (die Seite verlinkt sie, sie liegt aber nicht im Projekt)" : raw + (path.Length > 0 ? $" ({path})" : "");
        }
        if (text is null) return;
        text = System.Text.RegularExpressions.Regex.Replace(text, @"https?://127\.0\.0\.1:\d+/", "");
        if (text.Length > 300) text = text[..300] + "…";
        lock (errors) if (!errors.Contains(text)) errors.Add(text);
    }

    static void Cut(ClientWebSocket? socket, HttpClient http, Process process)
    {
        try { socket?.Abort(); } catch { /* noch nicht verbunden */ }
        try { http.CancelPendingRequests(); } catch { /* schon zu */ }
        try { if (!process.HasExited) process.Kill(true); } catch { /* schon zu */ }
    }

    /// <summary>Adresse des Debug-Kanals der Seite. T-0771: wartet, bis Chrome ihn öffnet – solange das Zeitbudget des Laufs (<paramref name="ct"/>) reicht
    /// und Chrome noch läuft. Vorher waren es feste 40 Versuche (etwa 6 s, wenn Chrome die Verbindung sofort ablehnt): Unter Volllast startet Chrome
    /// langsamer, der Lauf brach dann ab, obwohl noch fast das ganze Budget übrig war.</summary>
    static async Task<string> PageSocket(HttpClient http, int port, Process chrome, CancellationToken ct)
    {
        while (!chrome.HasExited)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var json = await http.GetStringAsync("http://127.0.0.1:" + port + "/json/list", ct);
                using var doc = JsonDocument.Parse(json);
                foreach (var item in doc.RootElement.EnumerateArray())
                {
                    var type = item.TryGetProperty("type", out var t) ? t.GetString() : "";
                    if (type != "page") continue;
                    if (item.TryGetProperty("webSocketDebuggerUrl", out var url) && url.GetString() is { Length: > 0 } ws)
                        return ws;
                }
            }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested) { } // einzelne Anfrage zu langsam (2 s): noch einmal
            await Task.Delay(150, ct);
        }
        throw new InvalidOperationException("Chrome hat keinen Vorschau-Kanal geöffnet.");
    }

    static string ResultValue(JsonDocument doc)
    {
        if (!doc.RootElement.TryGetProperty("result", out var result)) return "";
        if (!result.TryGetProperty("result", out var inner)) return "";
        if (!inner.TryGetProperty("value", out var value)) return "";
        return value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : value.ToString();
    }

    static string ResultString(JsonDocument doc, string name)
    {
        if (!doc.RootElement.TryGetProperty("result", out var result)) return "";
        return result.TryGetProperty(name, out var value) ? value.GetString() ?? "" : "";
    }

    public static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    sealed class Cdp(ClientWebSocket socket)
    {
        int _id;
        /// <summary>Ereignisse ohne Antwort-Nummer (Konsole, Fehler) – nur wenn jemand zuhört.</summary>
        public Action<JsonElement>? OnEvent { get; init; }
        public async Task<JsonDocument> Call(string method, object args, CancellationToken ct)
        {
            var id = ++_id;
            var payload = JsonSerializer.Serialize(new { id, method, @params = args });
            var bytes = Encoding.UTF8.GetBytes(payload);
            await socket.SendAsync(bytes, WebSocketMessageType.Text, true, ct);
            while (true)
            {
                var text = await Read(ct);
                var doc = JsonDocument.Parse(text);
                if (!doc.RootElement.TryGetProperty("id", out var got) || got.GetInt32() != id) { if (OnEvent is { } on && doc.RootElement.TryGetProperty("method", out _)) on(doc.RootElement); doc.Dispose(); continue; }
                if (doc.RootElement.TryGetProperty("error", out var error))
                {
                    var message = error.TryGetProperty("message", out var m) ? m.GetString() : "unbekannt";
                    doc.Dispose();
                    throw new InvalidOperationException("Chrome hat „" + method + "“ abgelehnt: " + message);
                }
                return doc;
            }
        }

        async Task<string> Read(CancellationToken ct)
        {
            using var ms = new MemoryStream();
            var buf = new byte[64 * 1024];
            while (true)
            {
                var receive = socket.ReceiveAsync(buf, ct);
                // T-0771: eine einzelne Antwort darf so lange brauchen, wie das Zeitbudget des Laufs reicht (höchstens 60 s statt fest 25 s) – unter
                // Volllast brauchte Chrome für das Einlesen einer Seite mit GrapesJS länger als 25 s, obwohl das Budget (60 s) noch reichte. Läuft das
                // Budget ab, endet das Warten sofort (vorher hing es dann bis zu 25 s weiter).
                using var guard = CancellationTokenSource.CreateLinkedTokenSource(ct);
                var finished = await Task.WhenAny(receive, Task.Delay(TimeSpan.FromSeconds(60), guard.Token));
                guard.Cancel();
                if (finished != receive)
                {
                    try { socket.Abort(); } catch { /* schon zu */ }
                    throw new TimeoutException("Die Vorschau hat nicht geantwortet.");
                }
                var part = await receive;
                if (part.MessageType == WebSocketMessageType.Close) throw new InvalidOperationException("Die Vorschau wurde unterbrochen.");
                ms.Write(buf, 0, part.Count);
                if (part.EndOfMessage) break;
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }
    }
}

/// <summary>Liefert nur den Projektordner aus, auf 127.0.0.1. Kein Zugriff auf den Rest des PCs.</summary>
public sealed class WebsiteHost : IDisposable
{
    public string Origin { get; }
    readonly HttpListener _listener = new();
    readonly CancellationTokenSource _stop = new();
    readonly string _root;
    readonly Task _loop;

    WebsiteHost(string root, int port)
    {
        _root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        Origin = "http://127.0.0.1:" + port;
        _listener.Prefixes.Add(Origin + "/");
        _listener.Start();
        _loop = Task.Run(Serve);
    }

    public static WebsiteHost Start(string root)
    {
        Exception? last = null;
        for (var i = 0; i < 5; i++)
        {
            try { return new WebsiteHost(root, WebsitePreview.FreePort()); }
            catch (HttpListenerException ex) { last = ex; }
        }
        throw new InvalidOperationException("Die lokale Vorschau konnte nicht starten.", last);
    }

    async Task Serve()
    {
        while (!_stop.IsCancellationRequested)
        {
            HttpListenerContext ctx;
            try { ctx = await _listener.GetContextAsync(); }
            catch { break; }
            _ = Task.Run(() => Answer(ctx));
        }
    }

    void Answer(HttpListenerContext ctx)
    {
        try
        {
            if (ctx.Request.HttpMethod is not ("GET" or "HEAD")) { ctx.Response.StatusCode = 405; ctx.Response.Close(); return; }
            var rel = Uri.UnescapeDataString(ctx.Request.Url?.AbsolutePath ?? "/");
            if (rel.Contains('\\') || rel.Split('/', StringSplitOptions.RemoveEmptyEntries).Contains("..")) { ctx.Response.StatusCode = 403; ctx.Response.Close(); return; }
            if (rel == "/") rel = "/index.html";
            var full = Path.GetFullPath(Path.Combine(_root, rel.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
            if (!full.StartsWith(_root, StringComparison.Ordinal) || !File.Exists(full)) { ctx.Response.StatusCode = 404; ctx.Response.Close(); return; }
            var bytes = File.ReadAllBytes(full);
            ctx.Response.ContentType = Mime(full);
            ctx.Response.ContentLength64 = bytes.Length;
            ctx.Response.Headers["Cache-Control"] = "no-store";
            if (ctx.Request.HttpMethod != "HEAD") ctx.Response.OutputStream.Write(bytes);
            ctx.Response.Close();
        }
        catch { try { ctx.Response.Abort(); } catch { /* Verbindung schon zu */ } }
    }

    static string Mime(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".html" => "text/html; charset=utf-8",
        ".css" => "text/css; charset=utf-8",
        ".js" => "text/javascript; charset=utf-8",
        ".json" => "application/json",
        ".svg" => "image/svg+xml",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".webp" => "image/webp",
        ".mp4" => "video/mp4",
        ".webm" => "video/webm",
        ".glb" => "model/gltf-binary",
        ".gltf" => "model/gltf+json",
        ".txt" or ".md" => "text/plain; charset=utf-8",
        _ => "application/octet-stream"
    };

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Close();
        try { _loop.Wait(500); } catch { /* beenden reicht */ }
    }
}
