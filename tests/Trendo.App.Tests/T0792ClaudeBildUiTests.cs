using System.Runtime.InteropServices;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0792 N9: Claude-Ausweichweg „bild“ – Warnung „keine Grafikkarte“ als Statuszeile (Rückruf) und Abbruch über das Token des Claude-Laufs.
/// sd-cli ist ersetzt (<c>SdRunOverride</c>); braucht die neue Signatur von <see cref="MainWindow.KiToolRun"/> (auf main 0.9.116 nicht übersetzbar).</summary>
[Collection("Claude")]
public class T0792_ClaudeBild_Ui
{
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle h, uint code, IntPtr inBuf, uint inSize, IntPtr outBuf, uint outSize, out uint returned, IntPtr overlapped);

    static void Sparse(string path, long length)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var fs = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite);
        if (!DeviceIoControl(fs.SafeFileHandle, 0x000900C4, IntPtr.Zero, 0, IntPtr.Zero, 0, out _, IntPtr.Zero)) throw new IOException("sparse geht nicht");
        fs.SetLength(length);
    }

    [AvaloniaFact(DisplayName = "T-0792 N9 Claude-Ausweichweg „bild“: ohne Grafikkarte Statuszeile mit Dauer, Anhalten bricht sd-cli ab, kein Entwurf")]
    public async Task Claude_bild_cpu_cancel()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var exe = w.KiStore.RuntimeExe(KiRuntime.StableDiffusionCpp); Directory.CreateDirectory(Path.GetDirectoryName(exe)!); File.WriteAllText(exe, "MZ");
            var m = KiLibrary.Models.First(x => x.Id == "flux2-klein-4b"); foreach (var f in m.Files) Sparse(w.KiStore.ModelFile(m, f), f.Bytes);
            var cancelled = false;
            w.SdRunOverride = async (e, a, line, ct) =>
            {
                line("[I] flash attention auto: CPU -> on (CPU) --- flash_attn.cpp:66");
                try { await Task.Delay(TimeSpan.FromMinutes(5), ct); } catch (OperationCanceledException) { cancelled = true; return new Cli.Result(Cli.Cancelled, "", "Abgebrochen"); }
                return new Cli.Result(1, "", "");
            };
            var folder = Path.Combine(root, "projekt"); Directory.CreateDirectory(folder);
            using var cts = new CancellationTokenSource();
            string? status = null;
            var run = w.KiToolRun("bild", "ein Haus", folder, "medien/haus.png", null, cts.Token, t => status = t);
            for (var i = 0; i < 1500 && status is null; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); await Task.Delay(10); }
            Assert.NotNull(status);
            Assert.Contains("Keine passende Grafikkarte", status); Assert.Contains("Minuten", status);
            cts.Cancel(); // wie ■ „Anhalten“ im Claude-Bereich
            var (ok, msg) = await run;
            Assert.False(ok); Assert.True(cancelled);
            Assert.Contains("angehalten", msg);
            Assert.False(File.Exists(Path.Combine(folder, "medien", "haus.png")));
        }
        finally { w.SdRunOverride = null; w.Close(); }
    }
}
