using System.Net.Sockets;
using Trendo.Core.Sys.Geraete;

namespace Trendo.App;

/// <summary>T-0821b „Erreichbar?“ im Fernzugriff: eine TCP-Verbindung zu Adresse und Port, nach 4 s Abbruch. Liegt in der App,
/// damit der Kern ohne Netz-Bibliothek bleibt (QA-019). Sendet nichts außer dem Verbindungsaufbau und trennt sofort.</summary>
public static class FernTcpProbe
{
    public static async Task<FzTest> TestenAsync(string host, int port, CancellationToken ct)
    {
        using var c = new TcpClient();
        using var zeit = CancellationTokenSource.CreateLinkedTokenSource(ct); zeit.CancelAfter(TimeSpan.FromSeconds(4));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try { await c.ConnectAsync(host, port, zeit.Token); return new(true, $"{host}:{port} antwortet ({sw.ElapsedMilliseconds} ms).", (int)sw.ElapsedMilliseconds); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return new(false, $"{host}:{port} antwortet nicht innerhalb von 4 s (ausgeschaltet, anderes Netz oder Firewall).", null); }
        catch (SocketException e)
        {
            return new(false, e.SocketErrorCode switch
            {
                SocketError.HostNotFound or SocketError.NoData => $"„{host}“ ist im Netz nicht bekannt (Name falsch oder Gerät nicht im selben Netz).",
                SocketError.ConnectionRefused => $"{host} ist da, aber Port {port} ist zu (Dienst aus oder Firewall).",
                _ => $"{host}:{port} nicht erreichbar ({e.SocketErrorCode}).",
            }, null);
        }
    }
}
