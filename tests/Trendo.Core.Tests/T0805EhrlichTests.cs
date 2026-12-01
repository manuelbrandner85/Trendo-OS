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
}
