using Trendo.Core;
using Xunit;

namespace Trendo.Core.Tests;

public class T0828eNurLetzteTests
{
    [Fact(DisplayName = "T-0828e NurLetzte: höchstens eine Arbeit zugleich, nur der jüngste Wunsch folgt, ein Fehler hält nichts an")]
    public void Nur_der_letzte()
    {
        var n = new NurLetzte(); using var tor = new ManualResetEventSlim(); using var laeuft = new ManualResetEventSlim(); using var fertig = new ManualResetEventSlim(); var liste = new List<int>(); int zugleich = 0, hoechstens = 0;
        void Arbeit(int i) { hoechstens = Math.Max(hoechstens, Interlocked.Increment(ref zugleich)); lock (liste) liste.Add(i); if (i == 0) { laeuft.Set(); tor.Wait(TimeSpan.FromSeconds(20)); } Interlocked.Decrement(ref zugleich); if (i == 0) throw new InvalidOperationException("Absicht"); if (i == 9) fertig.Set(); }
        n.Start(() => Arbeit(0)); Assert.True(laeuft.Wait(TimeSpan.FromSeconds(20))); for (var i = 1; i < 10; i++) { var k = i; n.Start(() => Arbeit(k)); }
        tor.Set(); Assert.True(fertig.Wait(TimeSpan.FromSeconds(20))); Assert.Equal([0, 9], liste); Assert.Equal(1, hoechstens);
        Assert.True(SpinWait.SpinUntil(() => !n.Busy, TimeSpan.FromSeconds(20))); using var neu = new ManualResetEventSlim(); n.Start(neu.Set); Assert.True(neu.Wait(TimeSpan.FromSeconds(20)));
    }
}
