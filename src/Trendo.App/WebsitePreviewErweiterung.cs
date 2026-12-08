using System.Diagnostics;
using System.Net.WebSockets;
using System.Text.Json;

namespace Trendo.Core;

/// <summary>T-0825b: eine Browser-Erweiterung in Edge oder Chrome laden. Immer mit eigenem leerem Profil, nur gegen eine Testseite auf 127.0.0.1.
/// Chrome nimmt den Startparameter --load-extension seit Version 137 nicht mehr an; geladen wird deshalb über den Debug-Kanal (Extensions.loadUnpacked), geprüft am 08.12.2026 mit Chrome 159 und Edge 158.</summary>
public static partial class WebsitePreview
{
    /// <summary>Installierte Browser, die eine entpackte Erweiterung laden können.</summary>
    public static List<(string Id, string Name, string Pfad)> ErweiterungsBrowser()
    {
        var r = new List<(string, string, string)>(); if (!OperatingSystem.IsWindows()) return r; var wurzeln = new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.LocalApplicationData }.Select(Environment.GetFolderPath).ToList();
        foreach (var (id, name, rel) in new[] { ("edge", "Edge", @"Microsoft\Edge\Application\msedge.exe"), ("chrome", "Chrome", @"Google\Chrome\Application\chrome.exe") }) if (wurzeln.Select(w => Path.Combine(w, rel)).FirstOrDefault(File.Exists) is { } f) r.Add((id, name, f)); return r;
    }

    public sealed record ErweiterungLauf(List<string> Werte, List<string> Fehler);

    /// <param name="ordner">Entpackte Erweiterung.</param>
    /// <param name="seite">Ordner mit der Testseite (index.html).</param>
    /// <param name="sichtbar">Fenster zeigen und warten, bis die Person es schließt. Sonst unsichtbar die Schritte ausführen.</param>
    /// <param name="schritte">Adresse („/…“ auf der Testseite, „popup.html“ in der Erweiterung, leer = auf der Seite bleiben) und Ausdruck, auf dessen nicht leeres Ergebnis höchstens 8 Sekunden gewartet wird.</param>
    public static async Task<ErweiterungLauf> ErweiterungAsync(string browser, string ordner, string seite, bool sichtbar, IReadOnlyList<(string Adresse, string Js)> schritte, CancellationToken ct)
    {
        var r = new ErweiterungLauf([], []); var profil = TempDir.Create("trendo-chrome-").Path; try
        {
            using var host = WebsiteHost.Start(seite); var port = FreePort(); var psi = new ProcessStartInfo(browser) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var a in new[] { "--no-first-run", "--no-default-browser-check", "--disable-background-networking", "--disable-sync", "--lang=de", "--enable-unsafe-extension-debugging", "--remote-debugging-port=" + port, "--user-data-dir=" + profil }) psi.ArgumentList.Add(a);
            if (!sichtbar) { psi.ArgumentList.Add("--headless=new"); psi.ArgumentList.Add("--window-size=1000,800"); } psi.ArgumentList.Add("about:blank");
            using var job = new ProcessJob(); using var process = Process.Start(psi) ?? throw new InvalidOperationException("Der Browser ließ sich nicht starten."); job.Add(process); _ = process.StandardOutput.ReadToEndAsync(CancellationToken.None); _ = process.StandardError.ReadToEndAsync(CancellationToken.None);
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) }; using var ende = CancellationTokenSource.CreateLinkedTokenSource(ct); ende.CancelAfter(TimeSpan.FromSeconds(90)); using var weg = ende.Token.Register(() => { try { if (!process.HasExited) process.Kill(true); } catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { /* schon beendet; der Job räumt den Rest auf */ } });
            try
            {
                var ws = await PageSocket(http, port, process, ende.Token); string id; using (var v = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.1:{port}/json/version", ende.Token)))
                using (var s = new ClientWebSocket()) { await s.ConnectAsync(new Uri(v.RootElement.GetProperty("webSocketDebuggerUrl").GetString()!), ende.Token); using var a = await new Cdp(s).Call("Extensions.loadUnpacked", new { path = ordner }, ende.Token); id = ResultString(a, "id"); }
                using var sock = new ClientWebSocket(); await sock.ConnectAsync(new Uri(ws), ende.Token); var cdp = new Cdp(sock) { OnEvent = e => Collect(e, r.Fehler) }; foreach (var m in new[] { "Page.enable", "Runtime.enable", "Log.enable" }) (await cdp.Call(m, new { }, ende.Token)).Dispose();
                foreach (var (adresse, js) in schritte)
                {
                    if (adresse != "") { (await cdp.Call("Page.navigate", new { url = adresse.StartsWith('/') ? host.Origin + adresse : $"chrome-extension://{id}/{adresse}" }, ende.Token)).Dispose(); }
                    var bis = DateTime.UtcNow.AddSeconds(8); var w = ""; while (js != "" && w == "" && DateTime.UtcNow < bis) { using var x = await cdp.Call("Runtime.evaluate", new { expression = js, returnByValue = true, awaitPromise = true }, ende.Token); w = ResultValue(x); if (w == "") await Task.Delay(100, ende.Token); } r.Werte.Add(w);
                }
                if (sichtbar) { ende.CancelAfter(Timeout.Infinite); sock.Abort(); await process.WaitForExitAsync(ct); }
            }
            catch (Exception e) when (e is WebSocketException or HttpRequestException or OperationCanceledException) { ct.ThrowIfCancellationRequested(); throw new InvalidOperationException("Der Browser hat nicht rechtzeitig geantwortet. Versuch es noch einmal.", e); }
            ct.ThrowIfCancellationRequested();
        }
        finally { await TempDir.DeleteAsync(profil, attempts: 25, delayMs: 200).ConfigureAwait(false); }
        return r;
    }
}
