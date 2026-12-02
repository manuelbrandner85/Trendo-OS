using Avalonia.Headless;
using Avalonia.Threading;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0807 (Wackler 1): „The calling thread cannot access this object because a different thread owns it“ aus
/// <c>AvaloniaHeadlessPlatform.Initialize → DefaultRenderLoop.Add</c> in <c>HeadlessUnitTestSession.EnsureIsolatedApplication</c>.
/// Ursache (Avalonia 12.1.4, Quelltext gelesen): Vor JEDEM Oberflächentest setzt der Testrahmen den Dispatcher zurück
/// (<c>Dispatcher.ResetBeforeUnitTests</c> → <c>s_uiThread = null</c>) und baut die Anwendung neu auf. Den neuen Dispatcher legt erst
/// <c>DefaultRenderLoop.Add</c> an – nach Laufzeit-, Schrift- und Zeichen-Einrichtung. Greift in dieser Lücke ein ANDERER Thread auf
/// <c>Dispatcher.UIThread</c> zu (z. B. das Fenster-Aufräumen nach einem gewöhnlichen [Fact] auf einem Test-Thread oder Hintergrund-Arbeit
/// eines früheren Tests), wird DIESER Thread zum „UI-Thread“, und <c>VerifyAccess</c> im Testrahmen scheitert. Unter Last wird die Lücke länger.
/// Der Test stellt genau das nach: ein fremder Thread fragt ununterbrochen <c>Dispatcher.UIThread.CheckAccess()</c>, während der Testrahmen
/// 40-mal die Anwendung neu aufsetzt.</summary>
public class T0807AvaloniaStart_Ui
{
    readonly ITestOutputHelper _log;
    public T0807AvaloniaStart_Ui(ITestOutputHelper log) => _log = log;

    [Fact(DisplayName = "T-0807: fremder Thread fragt Dispatcher.UIThread, während der Testrahmen die Anwendung 40× neu aufsetzt – jeder Start gehört dem Oberflächen-Thread")]
    public async Task Fremder_thread_beim_neuaufsetzen()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(T0807AvaloniaStart_Ui).Assembly);
        var vorher = TestApp.Uebernahmen;
        using var stop = new CancellationTokenSource();
        long zugriffe = 0;
        var stoerer = new Thread(() =>
        {
            while (!stop.IsCancellationRequested) { _ = Dispatcher.UIThread.CheckAccess(); zugriffe++; }
        }) { IsBackground = true, Name = "T-0807 Störer" };
        stoerer.Start();
        var fehler = new List<string>();
        try
        {
            for (var i = 0; i < 40; i++)
            {
                try
                {
                    var eigener = await session.Dispatch(() => Dispatcher.UIThread.CheckAccess(), TestContext.Current.CancellationToken);
                    if (!eigener) fehler.Add($"Start {i + 1}: Dispatcher gehört nicht dem Oberflächen-Thread");
                }
                catch (InvalidOperationException ex) { fehler.Add($"Start {i + 1}: {ex.Message}"); }
            }
        }
        finally { stop.Cancel(); stoerer.Join(); }
        _log.WriteLine($"Zugriffe des Störers: {zugriffe:N0}; vom Testrahmen erkannte und behobene Übernahmen: {TestApp.Uebernahmen - vorher}");
        Assert.True(zugriffe > 1000, $"Störer lief nicht wirklich ({zugriffe} Zugriffe) – Nachstellung ohne Aussage");
        Assert.True(fehler.Count == 0, $"{fehler.Count} von 40 Starts gescheitert: " + string.Join(" | ", fehler.Distinct().Take(3)));
    }
}
