using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Trendo.App;

// T-0820c: liegt in der App, nicht im Kern – der Kern bleibt ohne Netz-Abhängigkeit (QA-019).
/// <summary>T-0820c: kleiner Testserver für die Buchungsseite – lauscht nur auf 127.0.0.1 (Loopback), liefert genau eine Seite aus und nimmt nichts an.
/// Für die Vorschau im eigenen Browser; von anderen Geräten ist er nicht erreichbar. Die Seite selbst erzeugt <see cref="Trendo.Core.Business.Termine.BuchungsSeite"/>.</summary>
public sealed class BuchungsServer : IDisposable
{
    readonly TcpListener _l;
    readonly CancellationTokenSource _cts = new();
    readonly Func<string> _html;
    public int Port { get; }
    public IPEndPoint Endpunkt => (IPEndPoint)_l.LocalEndpoint;
    public string Adresse => $"http://127.0.0.1:{Port}/";
    public int Abrufe { get; private set; }

    public BuchungsServer(Func<string> html)
    {
        _html = html;
        _l = new TcpListener(IPAddress.Loopback, 0);
        _l.Start();
        Port = ((IPEndPoint)_l.LocalEndpoint).Port;
        _ = Task.Run(LoopAsync);
    }

    async Task LoopAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            TcpClient c;
            try { c = await _l.AcceptTcpClientAsync(_cts.Token); }
            catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException or SocketException) { return; }
            _ = Task.Run(() => AnswerAsync(c));
        }
    }

    async Task AnswerAsync(TcpClient c)
    {
        using (c)
        {
            try
            {
                c.ReceiveTimeout = 5000; c.SendTimeout = 5000;
                var st = c.GetStream(); var buf = new byte[8192]; var n = 0; var head = "";
                while (n < buf.Length)
                {
                    var r = await st.ReadAsync(buf.AsMemory(n), _cts.Token); if (r == 0) break; n += r;
                    head = Encoding.ASCII.GetString(buf, 0, n); if (head.Contains("\r\n\r\n", StringComparison.Ordinal)) break;
                }
                var line = head.Split("\r\n")[0].Split(' ');
                byte[] body; string status, type = "text/html; charset=utf-8";
                if (line.Length >= 2 && line[0] == "GET" && line[1] is "/" or "/index.html") { body = Encoding.UTF8.GetBytes(_html()); status = "200 OK"; Abrufe++; }
                else if (line.Length >= 2 && line[0] != "GET") { body = Encoding.UTF8.GetBytes("Nur Lesen."); status = "405 Method Not Allowed"; type = "text/plain; charset=utf-8"; }
                else { body = Encoding.UTF8.GetBytes("Nicht gefunden."); status = "404 Not Found"; type = "text/plain; charset=utf-8"; }
                var hdr = $"HTTP/1.1 {status}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nContent-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; form-action 'none'; base-uri 'none'\r\nConnection: close\r\n\r\n";
                await st.WriteAsync(Encoding.ASCII.GetBytes(hdr), _cts.Token); await st.WriteAsync(body, _cts.Token);
            }
            catch (Exception e) when (e is IOException or OperationCanceledException or SocketException or ObjectDisposedException) { }
        }
    }

    bool _weg;
    public void Dispose()
    {
        if (_weg) return; _weg = true;
        _cts.Cancel(); try { _l.Stop(); } catch (SocketException) { }
        _cts.Dispose();
    }
}
