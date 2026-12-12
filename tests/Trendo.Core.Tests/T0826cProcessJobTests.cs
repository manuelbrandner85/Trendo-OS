using System.Diagnostics;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0826c: <see cref="ProcessJob.TerminateAndWait"/> – beendet alle Prozesse des Jobs samt Kindern und kehrt erst zurück, wenn Windows sie
/// abgebaut hat. Grund: Ein beendeter Prozess hält seine Dateien, bis er ganz fort ist; unter Volllast blieb so das Chrome-Profil der Vorschau liegen (T-0729).</summary>
public class T0826cProcessJobTests
{
    [Fact(DisplayName = "T-0826c: TerminateAndWait beendet den Job samt Kindprozess und kehrt erst zurück, wenn deren offene Datei frei ist")]
    public void TerminateAndWait_frees_files()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("Job-Objekte gibt es nur unter Windows."); return; }
        using var t = TempDir.Create("trendo-ui-");
        var datei = Path.Combine(t.Path, "offen.txt");
        // Erst nach einer Sekunde startet das Kind, das die Datei offen hält – dann liegt die Befehlszeile schon im Job und das Kind erbt ihn
        // Arguments als Rohtext: cmd versteht das \"-Maskieren von ArgumentList nicht; /s nimmt nur die äußeren Anführungszeichen weg
        var psi = new ProcessStartInfo("cmd.exe", $"/d /s /c \"ping -n 2 127.0.0.1 >nul & ping -n 120 127.0.0.1 > \"{datei}\"\"") { UseShellExecute = false, CreateNoWindow = true };
        using var job = new ProcessJob();
        using var p = Process.Start(psi)!;
        Assert.True(job.Add(p));
        var bis = Stopwatch.StartNew();
        while (!Gesperrt(datei)) { Assert.True(bis.Elapsed < TimeSpan.FromSeconds(60), "Das Kind hat die Datei nicht geöffnet."); Thread.Sleep(50); }

        Assert.True(job.TerminateAndWait(TimeSpan.FromSeconds(90)));
        Assert.True(p.HasExited);
        File.Delete(datei); // ohne Wiederholung: die Datei muss jetzt frei sein
        Assert.False(File.Exists(datei));
    }

    [Fact(DisplayName = "T-0826c: TerminateAndWait auf einem leeren Job kehrt sofort mit true zurück")]
    public void TerminateAndWait_empty_job()
    {
        using var job = new ProcessJob();
        var sw = Stopwatch.StartNew();
        Assert.True(job.TerminateAndWait(TimeSpan.FromSeconds(5)));
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(5));
    }

    static bool Gesperrt(string pfad)
    {
        if (!File.Exists(pfad)) return false;
        try { using var _ = new FileStream(pfad, FileMode.Open, FileAccess.ReadWrite, FileShare.None); return false; }
        catch (IOException) { return true; }
    }
}
