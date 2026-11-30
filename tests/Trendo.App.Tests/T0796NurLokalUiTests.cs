using System.Net;
using System.Net.NetworkInformation;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0796: Im Testfenster (isoliert) lauscht die Handy-Suche (LocalSend) nur auf 127.0.0.1 – nicht auf allen Netzwerkkarten.
/// Geprüft mit der echten Liste offener UDP-Ports von Windows während der Suche.</summary>
public class T0796_NurLokal_Ui
{
    static int Free() { var u = new System.Net.Sockets.UdpClient(0); var p = ((IPEndPoint)u.Client.LocalEndPoint!).Port; u.Close(); return p; }

    [AvaloniaFact(DisplayName = "T-0796: LocalSend-Suche im Testfenster lauscht nur auf 127.0.0.1")]
    public async Task LocalSend_nur_lokal()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var port = Free();
            var find = w.LocalSendDiscover(2, LocalSend.MulticastAddress, port);
            List<IPEndPoint> open = [];
            for (var i = 0; i < 100 && open.Count == 0; i++)
            {
                await Task.Delay(20);
                open = IPGlobalProperties.GetIPGlobalProperties().GetActiveUdpListeners().Where(e => e.Port == port).ToList();
            }
            await find;
            Assert.NotEmpty(open);
            Assert.All(open, e => Assert.True(IPAddress.IsLoopback(e.Address), $"lauscht auf {e.Address}:{e.Port}"));
        }
        finally { w.Close(); }
    }
}
