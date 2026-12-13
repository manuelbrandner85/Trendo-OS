using System.Diagnostics;
using System.Runtime.InteropServices;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0829c6: Rechenzeit eines Arbeitsfadens statt der Wanduhr. Auf einem ausgelasteten Rechner maß die Uhr die anderen Programme mit, und Zeitgrenzen-Tests wurden ohne Fehler rot.</summary>
static class Fadenzeit
{
    [DllImport("kernel32")] static extern IntPtr GetCurrentThread();
    [DllImport("kernel32")] static extern bool GetThreadTimes(IntPtr faden, out long start, out long ende, out long kern, out long nutzer);
    [StructLayout(LayoutKind.Sequential)] struct Zeit { public long Sekunden, Nano; }
    [DllImport("libc", EntryPoint = "clock_gettime")] static extern int ClockGettime(int uhr, out Zeit zeit);

    /// <summary>Bisherige Rechenzeit des laufenden Fadens in Millisekunden (Windows GetThreadTimes, Linux CLOCK_THREAD_CPUTIME_ID; anderswo die Wanduhr, also höchstens strenger).</summary>
    public static double Jetzt()
    {
        if (OperatingSystem.IsWindows() && GetThreadTimes(GetCurrentThread(), out _, out _, out var kern, out var nutzer)) return (kern + nutzer) / 1e4;
        if (OperatingSystem.IsLinux() && ClockGettime(3, out var z) == 0) return z.Sekunden * 1000.0 + z.Nano / 1e6;
        return Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency;
    }

    /// <summary>Führt <paramref name="was"/> in einem eigenen Faden aus und gibt dessen Rechenzeit zurück. Echtes Hängen fängt die Wanduhr nach <paramref name="hoechstens"/> Sekunden ab.</summary>
    public static double Miss(Action was, int stapel = 0, double hoechstens = 20)
    {
        double ms = 0; Exception? fehler = null;
        var faden = new Thread(() => { var ab = Jetzt(); try { was(); } catch (Exception e) when (e is not OutOfMemoryException) { fehler = e; } ms = Jetzt() - ab; }, stapel) { IsBackground = true };
        faden.Start(); Assert.True(faden.Join(TimeSpan.FromSeconds(hoechstens)), $"hängt: nach {hoechstens} s keine Antwort"); Assert.True(fehler is null, fehler?.ToString()); return ms;
    }
}

public class FadenzeitTests
{
    [Fact(DisplayName = "T-0829c6 (5) Gemessen wird die Arbeit des Fadens, nicht das Warten; echtes Hängen fällt trotzdem auf")]
    public void Misst()
    {
        Assert.InRange(Fadenzeit.Miss(() => Thread.Sleep(400)), 0, 200);
        Assert.InRange(Fadenzeit.Miss(() => { var ab = Fadenzeit.Jetzt(); while (Fadenzeit.Jetzt() - ab < 300) Thread.SpinWait(1000); }), 280, 5000);
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Fadenzeit.Miss(() => Thread.Sleep(3000), hoechstens: 0.3));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Fadenzeit.Miss(() => throw new InvalidOperationException("Probe")));
    }
}
