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

    /// <summary>Alle eigenen IPv4-Adressen dieses PCs außer Loopback (WLAN, Kabel, Tailscale, virtuelle Karten) – der Gegentest prüft jede.</summary>
    static List<IPAddress> OwnNonLoopback() => [.. NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .SelectMany(n => n.GetIPProperties().UnicastAddresses).Select(u => u.Address)
        .Where(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)).Distinct()];

    /// <summary>Erreichbar? (Die Liste offener TCP-Ports zeigt in dieser Arbeitsumgebung die eigenen Ports nicht – darum echte Verbindungsversuche:
    /// über 127.0.0.1 muss es gehen, über keine eigene Nicht-Loopback-Adresse.)</summary>
    static async Task<bool> Reachable(IPAddress a, int port)
    {
        using var c = new System.Net.Sockets.TcpClient();
        try { await c.ConnectAsync(a, port).WaitAsync(TimeSpan.FromSeconds(5)); return true; }
        catch (Exception e) when (e is System.Net.Sockets.SocketException or TimeoutException) { return false; }
    }

    /// <summary>Gegentest: der Port ist über keine eigene Nicht-Loopback-Adresse erreichbar. Gibt die geprüften Adressen zurück (leer = kein Netz).</summary>
    static async Task<int> NoneReachable(int port)
    {
        var all = OwnNonLoopback();
        foreach (var a in all) Assert.False(await Reachable(a, port), $"über eine eigene Netzadresse erreichbar ({(PhoneAccess.IsTailscale(a) ? "Tailscale" : "Heimnetz/andere Karte")}) – lauscht im Netz");
        return all.Count;
    }

    [AvaloniaFact(DisplayName = "T-0796 Korrektur M1: Handy-Zugang im Testfenster (ohne vorgegebene Adressen) lauscht nur auf 127.0.0.1")]
    public async Task Handy_nur_lokal()
    {
        var port = PhoneAccess.DefaultPort;
        if (await Reachable(IPAddress.Loopback, port)) { Assert.Skip($"Port {port} ist schon belegt (z. B. ein laufendes Trendo mit Handy-Zugang)."); return; }
        var (w, _, _) = Ui.Open();
        try
        {
            Assert.True(await w.EnsurePhoneServerAsync());
            // immer, auch ohne Netz: der laufende Server ist nur an Loopback gebunden
            var srv = w.PhoneServer!;
            Assert.NotEmpty(srv.Addresses);
            Assert.All(srv.Addresses, a => Assert.True(IPAddress.IsLoopback(a), "Handy-Zugang gebunden an eine Netzadresse"));
            Assert.True(await Reachable(IPAddress.Loopback, port), "über 127.0.0.1 nicht erreichbar");
            await NoneReachable(port); // Gegentest über alle eigenen Netzadressen (ohne Netz: nichts zu prüfen)
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0796 Korrektur M1: „Ordner teilen“ über die Eingabeleiste lauscht im Testfenster nur auf 127.0.0.1")]
    public async Task Teilen_nur_lokal()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var dir = Path.Combine(root, "teilen"); Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, "a.txt"), "a");
            var start = typeof(MainWindow).GetMethod("StartApprovedShare", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var msg = (string)start.Invoke(w, [dir, TimeSpan.FromMinutes(5)])!;
            Assert.Contains("Geteilt", msg);
            var share = w.ActiveShare!;
            Assert.True(IPAddress.IsLoopback(share.Address), $"teilt auf {share.Address}"); // immer, auch ohne Netz
            Assert.True(await Reachable(IPAddress.Loopback, share.Port), "über 127.0.0.1 nicht erreichbar");
            await NoneReachable(share.Port); // Gegentest über alle eigenen Netzadressen
            await share.DisposeAsync();
        }
        finally { w.Close(); }
    }
}
