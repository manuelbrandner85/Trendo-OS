using Trendo.Core.Technik.Mcu;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0823k (29): Monitor-Ausgabe in begrenzten Zeilen. Prüft neue Bausteine, daher ohne Vergleichslauf auf der Basis.</summary>
public class T0823kMcuNeuTests
{
    [Fact]
    public async Task Monitor_zeilen_sind_begrenzt()
    {
        var l = new List<string>(); await McuCli.LiesAsync(new StringReader("eins\r\nzwei\n\ndrei\rvier"), l.Add); Assert.Equal(["eins", "zwei", "", "drei", "vier"], l);
        l.Clear(); var s = await McuCli.LiesAsync(new StringReader(new string('x', 2_500_000)), l.Add); Assert.Equal(2500, l.Count); Assert.All(l, z => Assert.Equal(McuCli.MaxZeile, z.Length)); Assert.True(s.Length <= 8192);
        Assert.Equal(4_000_000, (await McuCli.LiesAsync(new StringReader(new string('y', 5_000_000)), null)).Length);
    }
}
