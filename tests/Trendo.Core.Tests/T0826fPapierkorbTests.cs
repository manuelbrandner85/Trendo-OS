using Trendo.Core.Shell;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0826f: Im sechsten Volltest lag das ersetzte Element nachweislich im Windows-Papierkorb (<c>$I…</c> von 07:21:05,799 mit <c>$R…</c>),
/// Trendo meldete aber „nicht im Papierkorb“ (null) – Rückgängig hätte es nicht zurückgeholt. Ein anderer Prozess hält einen frisch angelegten
/// Vermerk <c>$I…</c> kurz offen (im Lauf belegt: Löschen des Vermerks direkt danach scheiterte mit „wird von einem anderen Prozess verwendet“);
/// Trendo las den Papierkorb genau einmal und übersprang den gerade nicht lesbaren Vermerk.
/// Der Test stellt das nach: ein zweiter Faden hält den Vermerk der EIGENEN Testdatei (eindeutige Endung) 0,8 s exklusiv offen.
/// Nutzt nur Schnittstellen, die es schon in 58ca45391 gibt (dort rot: null).</summary>
public class T0826f_Papierkorb
{
    [Fact(DisplayName = "T-0826f echter Papierkorb: ein anderer Prozess hält den frischen $I-Vermerk kurz offen – Trendo findet das gelöschte Element trotzdem, Rückgängig bleibt möglich")]
    public void Found_although_info_file_is_held()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("nur unter Windows prüfbar (Windows-Papierkorb)"); return; }
        var root = Path.Combine(Path.GetTempPath(), "trendo-t0826f-pk-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(root);
        var ext = ".t0826f" + Guid.NewGuid().ToString("N")[..8]; // nur der Vermerk dieser Testdatei trägt diese Endung – fremde Einträge bleiben unberührt
        var sid = System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value;
        var bin = Path.Combine(Path.GetPathRoot(Path.GetFullPath(root))!, "$Recycle.Bin", sid);
        string? found = null; var held = 0L;
        using var stop = new CancellationTokenSource();
        try
        {
            if (FileBrowser.WindowsTrashProblem(root) is { } why) Ueberspringen.Weil("BLOCKIERT – Temp-Laufwerk ohne nutzbaren Papierkorb: " + why);
            var f = Path.Combine(root, "baum" + ext); File.WriteAllText(f, "Inhalt bleibt");
            var holder = new Thread(() =>
            {
                // wartet auf den eigenen Vermerk und hält ihn dann exklusiv – wie der fremde Prozess im Volltest
                while (!stop.IsCancellationRequested)
                {
                    foreach (var i in Directory.Exists(bin) ? Directory.GetFiles(bin, "$I*" + ext) : [])
                        try
                        {
                            using var fs = new FileStream(i, FileMode.Open, FileAccess.Read, FileShare.None);
                            var sw = System.Diagnostics.Stopwatch.StartNew(); Thread.Sleep(800); Interlocked.Exchange(ref held, sw.ElapsedMilliseconds); return;
                        }
                        catch (IOException) { } // Windows schreibt ihn gerade noch
                    Thread.Sleep(1);
                }
            }) { IsBackground = true, Name = "T-0826f fremder Halter" };
            holder.Start();
            var fb = new FileBrowser();
            found = fb.Trash(f, FileBrowser.SystemRecycle);
            holder.Join(10000);
            Assert.False(File.Exists(f));
            Assert.True(Interlocked.Read(ref held) > 0, "Der Vermerk wurde nicht gehalten – die Nachstellung fand nicht statt.");
            Assert.NotNull(found); // 58ca45391: null, obwohl das Element im Papierkorb liegt
            Assert.StartsWith("$R", Path.GetFileName(found));
            Assert.Equal("Inhalt bleibt", File.ReadAllText(found!));
            fb.Restore(found!, f); // Rückgängig
            Assert.Equal("Inhalt bleibt", File.ReadAllText(f));
            Assert.False(File.Exists(Path.Combine(bin, "$I" + Path.GetFileName(found!)[2..])), "Vermerk $I bleibt nach dem Zurückholen liegen");
            found = null;
        }
        finally
        {
            stop.Cancel();
            // eigene Testdatei nie im Papierkorb lassen: nur Einträge mit der eigenen Endung
            if (Directory.Exists(bin))
                foreach (var e in Directory.GetFiles(bin, "$?*" + ext))
                    for (var k = 0; k < 100; k++) { try { File.Delete(e); break; } catch (IOException) { Thread.Sleep(50); } }
            Directory.Delete(root, true);
        }
    }
}
