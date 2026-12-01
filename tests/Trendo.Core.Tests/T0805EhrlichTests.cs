using Xunit;

namespace Trendo.Core.Tests;

[CollectionDefinition("T0805 Blender ohne Transport", DisableParallelization = true)]
public sealed class T0805BlenderSammlung;

/// <summary>T-0805 Punkt 1: BlenderLink ohne <see cref="IBlenderWire"/> meldet „getrennt“ mit „Was tun“ statt einer InvalidOperationException.
/// Der Transport ist eine gemeinsame statische Einstellung – darum läuft die Klasse allein (keine parallelen Blender-Tests), und der alte Wert kommt zurück.
/// Es startet kein Blender (nachgebildeter Startweg).</summary>
[Collection("T0805 Blender ohne Transport")]
public class T0805BlenderOhneTransportTests
{
    [Fact(DisplayName = "T-0805 P1: ohne Transport – Verbinden, Neu verbinden und Auftrag melden „getrennt“ mit „Was tun“, keine InvalidOperationException, nichts gestartet")]
    public async Task Ohne_transport_getrennt()
    {
        var alt = BlenderBridge.Wire;
        BlenderBridge.Wire = null;
        var host = new BlenderLinkTests.FakeHost(() => 0);
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0805-blender-" + Guid.NewGuid().ToString("N")[..6]);
        var exe = Path.Combine(dir, "blender.exe"); Directory.CreateDirectory(dir); File.WriteAllText(exe, "");
        try
        {
            using var link = new BlenderLink(exe, host, stateDir: Path.Combine(dir, "zustand"));
            var st = await link.EnsureAsync(); // vorher: InvalidOperationException „Kein Transport zur Blender-Brücke gesetzt“
            Assert.Equal(BlenderLinkState.Getrennt, st.State);
            Assert.Contains("Was tun", st.Text);
            Assert.False(st.Usable);
            var re = await link.ReconnectAsync();
            Assert.Equal(BlenderLinkState.Getrennt, re.State);
            var ex = await Assert.ThrowsAsync<BlenderLinkException>(() => link.RunAsync("Probe", "result=1"));
            Assert.Contains("getrennt", ex.Message);
            Assert.False(await BlenderBridge.ListeningAsync(BlenderBridge.DefaultPort, TimeSpan.FromMilliseconds(200)));
            var be = await Assert.ThrowsAsync<BlenderBridgeException>(() => BlenderBridge.ExecuteAsync(BlenderBridge.DefaultPort, "result=1", TimeSpan.FromSeconds(1)));
            Assert.Contains("Was tun", be.Message);
            Assert.Empty(host.Started); // kein Blender gestartet
        }
        finally
        {
            BlenderBridge.Wire = alt;
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }

    [Fact(DisplayName = "T-0805 KR K4: Herzschlag – verbundenes Blender, dann fällt der Transport weg: Zustand wird „getrennt“ mit „Was tun“ (vorher blieb „verbunden“ stehen, der Fehler landete nur im Protokoll)")]
    public async Task Herzschlag_ohne_transport_getrennt()
    {
        BlenderTestWire.Install();
        var alt = BlenderBridge.Wire;
        var host = new BlenderLinkTests.FakeHost(() => 0);
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0805-herz-" + Guid.NewGuid().ToString("N")[..6]);
        var exe = Path.Combine(dir, "blender.exe"); Directory.CreateDirectory(dir); File.WriteAllText(exe, "");
        var port = BlenderBridge.FreePort();
        using var offen = new BlenderLinkTests.FakeAddon(port, 777); host.Foreign.Add(777); // ein schon offenes Blender (fremd, nachgebildet)
        try
        {
            using var link = new BlenderLink(exe, host, port, stateDir: Path.Combine(dir, "zustand"))
            { Heartbeat = TimeSpan.FromMilliseconds(40), ForeignProbeInterval = TimeSpan.FromMilliseconds(40), ProbeInterval = TimeSpan.FromMilliseconds(40) };
            Assert.Equal(BlenderLinkState.Verbunden, (await link.EnsureAsync()).State);
            using var halten = link.Keep(); // Herzschlag läuft
            BlenderBridge.Wire = null; // Transport fällt weg
            for (var i = 0; i < 150 && link.Status.State != BlenderLinkState.Getrennt; i++) await Task.Delay(20);
            Assert.Equal(BlenderLinkState.Getrennt, link.Status.State);
            Assert.Contains("Was tun", link.Status.Text);
            Assert.Empty(host.Started);
        }
        finally
        {
            BlenderBridge.Wire = alt;
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }
}

/// <summary>T-0805 Korrekturrunde K2: Zusatz zu „Tests nicht bestanden“ – kein „(Exit 0)“ bei roten Tests mit Exit 0.</summary>
public class T0805CliZusatzTests
{
    [Fact(DisplayName = "T-0805 KR K2: „nicht bestanden“ mit Exit 0 ohne Zusatz, sonst Exit-Code bzw. Grund der unvollständigen Ausgabe")]
    public void Zusatz()
    {
        Assert.Equal("", Cli.Zusatz(new Cli.Result(0, "", "")));
        Assert.Equal(" (Exit 1)", Cli.Zusatz(new Cli.Result(1, "", "")));
        Assert.Equal($" ({Cli.IncompleteText})", Cli.Zusatz(new Cli.Result(0, "", "", true)));
        Assert.Equal("Exit 2", Cli.Grund(new Cli.Result(2, "", "")));
    }
}
