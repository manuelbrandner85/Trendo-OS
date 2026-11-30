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

    /// <summary>Eigene Heimnetz-Adresse dieses PCs (IPv4, nicht Loopback) – null, wenn keine da ist.</summary>
    static IPAddress? OwnLan() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .SelectMany(n => n.GetIPProperties().UnicastAddresses).Select(u => u.Address)
        .FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !IPAddress.IsLoopback(a) && PhoneAccess.AllowedAddress(a));

    /// <summary>Erreichbar? (Die Liste offener TCP-Ports zeigt in dieser Arbeitsumgebung die eigenen Ports nicht – darum echte Verbindungsversuche:
    /// über 127.0.0.1 muss es gehen, über die eigene Heimnetz-Adresse nicht.)</summary>
    static async Task<bool> Reachable(IPAddress a, int port)
    {
        using var c = new System.Net.Sockets.TcpClient();
        try { await c.ConnectAsync(a, port).WaitAsync(TimeSpan.FromSeconds(5)); return true; }
        catch (Exception e) when (e is System.Net.Sockets.SocketException or TimeoutException) { return false; }
    }

    [AvaloniaFact(DisplayName = "T-0796 Korrektur M1: Handy-Zugang im Testfenster (ohne vorgegebene Adressen) lauscht nur auf 127.0.0.1")]
    public async Task Handy_nur_lokal()
    {
        var lan = OwnLan();
        if (lan is null) { Assert.Skip("Kein Heimnetz an diesem PC – der Gegentest über die eigene Heimnetz-Adresse ist nicht möglich."); return; }
        var port = PhoneAccess.DefaultPort;
        if (await Reachable(IPAddress.Loopback, port)) { Assert.Skip($"Port {port} ist schon belegt (z. B. ein laufendes Trendo mit Handy-Zugang)."); return; }
        var (w, _, _) = Ui.Open();
        try
        {
            Assert.True(await w.EnsurePhoneServerAsync());
            Assert.True(await Reachable(IPAddress.Loopback, port), "über 127.0.0.1 nicht erreichbar");
            Assert.False(await Reachable(lan, port), "über die Heimnetz-Adresse erreichbar – lauscht im Netz");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0796 Korrektur M1: „Ordner teilen“ über die Eingabeleiste lauscht im Testfenster nur auf 127.0.0.1")]
    public async Task Teilen_nur_lokal()
    {
        var lan = OwnLan();
        if (lan is null) { Assert.Skip("Kein Heimnetz an diesem PC – der Gegentest über die eigene Heimnetz-Adresse ist nicht möglich."); return; }
        var (w, _, root) = Ui.Open();
        try
        {
            var dir = Path.Combine(root, "teilen"); Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, "a.txt"), "a");
            var start = typeof(MainWindow).GetMethod("StartApprovedShare", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var msg = (string)start.Invoke(w, [dir, TimeSpan.FromMinutes(5)])!;
            Assert.Contains("Geteilt", msg);
            var share = w.ActiveShare!;
            Assert.True(IPAddress.IsLoopback(share.Address), $"teilt auf {share.Address}");
            Assert.True(await Reachable(IPAddress.Loopback, share.Port), "über 127.0.0.1 nicht erreichbar");
            Assert.False(await Reachable(lan, share.Port), "über die Heimnetz-Adresse erreichbar – lauscht im Netz");
            await share.DisposeAsync();
        }
        finally { w.Close(); }
    }
}
