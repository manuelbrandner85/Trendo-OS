using System.Net;
using System.Net.Sockets;
using System.Text;
using Trendo.Core.Print3D;

namespace Trendo.App;

/// <summary>T-0819 Punkt 4: „Verbindung prüfen“ – Schritt für Schritt, was zwischen PC und Drucker klappt: Netz, Port 8883, Anmeldung, Statusmeldung,
/// Dateiübertragung (FTPS 990) und Kamera. Nur lesend: es wird nichts gesendet, was den Drucker bewegt oder heizt, und keine Datei übertragen.</summary>
public static class BambuDiag
{
    /// <summary>Ok: true = klappt, false = klappt nicht, null = übersprungen oder nur Hinweis.</summary>
    public sealed record Step(string Id, string Title, bool? Ok, string Detail);

    /// <summary>Ports des Druckers (für Tests auf 127.0.0.1 umstellbar).</summary>
    public sealed record PortSet(int Mqtt = 8883, int Ftp = 990, int Camera = 6000, int Rtsp = 322);
    public static PortSet Ports { get; set; } = new();
    public static TimeSpan StatusWait { get; set; } = TimeSpan.FromSeconds(8);

    public static async Task<List<Step>> RunAsync(BambuPrinter p, string? accessCode, IReadOnlyList<string> ownIps, Func<string?> knownThumb, Action<string> rememberThumb, CancellationToken ct)
    {
        var steps = new List<Step>();
        var pt = Ports;
        void Skip(params (string Id, string Title)[] rest) { foreach (var (id, t) in rest) steps.Add(new(id, t, null, "Übersprungen, weil ein Schritt davor nicht klappte.")); }
        var after2 = new[] { ("login", "Anmeldung mit dem Zugangscode"), ("status", "Statusmeldung vom Drucker"), ("ftp", "Dateiübertragung (Port 990)"), ("camera", "Kamera") };

        // 1 Netz
        if (!IPAddress.TryParse(p.Ip, out var ip) || !Trendo.Core.PhoneAccess.AllowedAddress(ip))
        {
            steps.Add(new("net", "Netz", false, $"„{p.Ip}“ ist keine Adresse im Heimnetz. Die richtige IP steht am Drucker unter Einstellungen → Netzwerk.")); Skip([("port", "Drucker erreichbar (Port 8883)"), .. after2]); return steps;
        }
        var same = ip.Equals(IPAddress.Loopback) || BambuDiscovery.SameNetwork(ownIps, p.Ip);
        steps.Add(new("net", "Netz", same ? true : null, same ? $"Drucker ({p.Ip}) und PC sind im selben Netz." : $"Der Drucker ({p.Ip}) scheint in einem anderen Netz zu sein als dieser PC ({string.Join(", ", ownIps.DefaultIfEmpty("keine Adresse"))}). Beide müssen am selben Router hängen."));

        // 2 Port 8883
        try
        {
            using var tcp = new TcpClient();
            using var lim = CancellationTokenSource.CreateLinkedTokenSource(ct); lim.CancelAfter(TimeSpan.FromSeconds(5));
            await tcp.ConnectAsync(ip, pt.Mqtt, lim.Token);
            steps.Add(new("port", "Drucker erreichbar (Port 8883)", true, "Der Drucker nimmt Verbindungen an."));
        }
        catch (Exception e) when (e is SocketException or OperationCanceledException && !ct.IsCancellationRequested)
        {
            steps.Add(new("port", "Drucker erreichbar (Port 8883)", false, "Der Drucker antwortet nicht. Ist er eingeschaltet, stimmt die IP-Adresse, und ist „Nur LAN“ an? Nach einem Neustart des Routers bekommt der Drucker oft eine neue IP – dann „Drucker im Netz finden“."));
            Skip(after2); return steps;
        }

        // 3 Anmeldung + 4 Status
        if (accessCode is not { Length: > 0 }) { steps.Add(new("login", "Anmeldung mit dem Zugangscode", false, "Der Zugangscode fehlt. Er steht am Drucker unter Einstellungen → Netzwerk.")); Skip(after2[1..]); return steps; }
        try
        {
            await using var s = await BambuNet.OpenTls(p.Ip, pt.Mqtt, knownThumb, rememberThumb, ct);
            await s.WriteAsync(Mqtt.Connect("trendo-pruefen-" + Guid.NewGuid().ToString("N")[..6], "bblp", accessCode), ct);
            using var lim = CancellationTokenSource.CreateLinkedTokenSource(ct); lim.CancelAfter(TimeSpan.FromSeconds(6));
            var ack = await Mqtt.ReadAsync(s, lim.Token);
            if (ack is not { Type: 2 } a || a.Body.Length < 2 || a.Body[1] != 0)
            {
                var wrong = ack is { Type: 2 } bad && bad.Body.Length >= 2 && bad.Body[1] is 4 or 5;
                steps.Add(new("login", "Anmeldung mit dem Zugangscode", false, wrong ? "Der Zugangscode stimmt nicht. Er ändert sich, wenn am Drucker „Nur LAN“ aus- und wieder eingeschaltet wird – bitte neu ablesen." : "Der Drucker hat die Anmeldung abgelehnt."));
                Skip(after2[1..]); return steps;
            }
            steps.Add(new("login", "Anmeldung mit dem Zugangscode", true, "Zugangscode stimmt, die Verbindung ist verschlüsselt."));
            await s.WriteAsync(Mqtt.Subscribe(1, $"device/{p.Serial}/report"), ct);
            await s.WriteAsync(Mqtt.Publish($"device/{p.Serial}/request", "{\"pushing\":{\"sequence_id\":\"1\",\"command\":\"pushall\"}}"), ct);
            using var wait = CancellationTokenSource.CreateLinkedTokenSource(ct); wait.CancelAfter(StatusWait);
            BambuStatus? st = null;
            try
            {
                while (st is null && await Mqtt.ReadAsync(s, wait.Token) is { } pk)
                    if (pk.Type == 3 && Mqtt.ParsePublish(pk.Body) is var (topic, payload) && topic.EndsWith("/report", StringComparison.Ordinal)) st = new BambuStatus().Merge(payload);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
            steps.Add(st is null
                ? new("status", "Statusmeldung vom Drucker", false, "Angemeldet, aber der Drucker schickt keinen Zustand. Stimmt die Seriennummer? (Einstellungen → Gerät)")
                : new("status", "Statusmeldung vom Drucker", true, $"Der Drucker meldet: {st.StateText}" + (st.Nozzle > 0 ? $", Düse {st.Nozzle:0} °C" : "") + "."));
            try { await s.WriteAsync(Mqtt.Disconnect(), ct); } catch (IOException) { }
        }
        catch (BambuNet.CertificateChangedException)
        {
            steps.Add(new("login", "Anmeldung mit dem Zugangscode", false, "Der Drucker zeigt ein anderes Sicherheitszertifikat als beim ersten Verbinden. Das ist nach einem Firmware-Update normal – dann „Zertifikat zurücksetzen“."));
            Skip(after2[1..]); return steps;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            steps.Add(new("login", "Anmeldung mit dem Zugangscode", false, "Der Drucker nimmt die Verbindung an, antwortet aber nicht auf die Anmeldung. Drucker kurz aus- und wieder einschalten und erneut prüfen."));
            Skip(after2[1..]); return steps;
        }
        catch (Exception e) when (e is IOException or SocketException or TimeoutException or System.Security.Authentication.AuthenticationException)
        {
            steps.Add(new("login", "Anmeldung mit dem Zugangscode", false, "Die verschlüsselte Verbindung kam nicht zustande: " + Trendo.Core.FriendlyError.Say(e)));
            Skip(after2[1..]); return steps;
        }

        // 5 FTPS: nur anmelden und wieder abmelden
        try
        {
            await using var c = await BambuNet.OpenTls(p.Ip, pt.Ftp, knownThumb, _ => { }, ct);
            var r = new StreamReader(c, Encoding.ASCII); var w = new StreamWriter(c, Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };
            using var lim = CancellationTokenSource.CreateLinkedTokenSource(ct); lim.CancelAfter(TimeSpan.FromSeconds(8));
            async Task<string> Reply() { string? l; do { l = await r.ReadLineAsync(lim.Token) ?? throw new IOException("Verbindung beendet."); } while (l.Length < 4 || l[3] == '-'); return l; }
            await Reply(); await w.WriteLineAsync("USER bblp"); await Reply(); await w.WriteLineAsync("PASS " + accessCode);
            var ok = (await Reply()).StartsWith("230", StringComparison.Ordinal);
            try { await w.WriteLineAsync("QUIT"); } catch (IOException) { }
            steps.Add(new("ftp", "Dateiübertragung (Port 990)", ok, ok ? "Trendo kann Druckdateien auf die Speicherkarte legen." : "Anmeldung für die Dateiübertragung abgelehnt. Steckt eine Speicherkarte im Drucker?"));
        }
        catch (Exception e) when (e is IOException or SocketException or TimeoutException or OperationCanceledException or System.Security.Authentication.AuthenticationException && !ct.IsCancellationRequested)
        {
            steps.Add(new("ftp", "Dateiübertragung (Port 990)", false, "Die Dateiübertragung ist nicht erreichbar. Ohne sie kann Trendo nicht drucken (Steckt die Speicherkarte? Ist „Nur LAN“ an?). " + Trendo.Core.FriendlyError.Say(e)));
        }

        // 6 Kamera
        var x1 = p.Model.StartsWith("X1", StringComparison.OrdinalIgnoreCase) || p.Model.StartsWith("H2", StringComparison.OrdinalIgnoreCase);
        try
        {
            if (x1)
            {
                using var tcp = new TcpClient(); using var lim = CancellationTokenSource.CreateLinkedTokenSource(ct); lim.CancelAfter(TimeSpan.FromSeconds(5));
                await tcp.ConnectAsync(ip, pt.Rtsp, lim.Token);
                steps.Add(new("camera", "Kamera", true, "Der Kamera-Stream (Port 322) ist erreichbar. Für das Bild braucht Trendo FFmpeg."));
            }
            else
            {
                using var lim = CancellationTokenSource.CreateLinkedTokenSource(ct); lim.CancelAfter(TimeSpan.FromSeconds(8));
                var img = await BambuCameraNet.SnapshotAsync(p.Ip, accessCode, knownThumb, _ => { }, lim.Token, pt.Camera);
                steps.Add(new("camera", "Kamera", true, $"Kamerabild empfangen ({img.Length / 1024} KB)."));
            }
        }
        catch (Exception e) when (e is IOException or SocketException or TimeoutException or OperationCanceledException or System.Security.Authentication.AuthenticationException && !ct.IsCancellationRequested)
        {
            steps.Add(new("camera", "Kamera", false, "Kein Kamerabild. Drucken geht trotzdem. Beim X1 und H2 muss am Drucker „LAN-Liveansicht“ an sein. " + Trendo.Core.FriendlyError.Say(e)));
        }
        return steps;
    }
}
