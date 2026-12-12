// Experiment T-0826c: Erwischt Process.Kill(true) ein Kind, das im selben Zeittakt wie der Elternprozess entsteht?
using System.Diagnostics;
using System.Runtime.InteropServices;

var dir = Path.Combine(Path.GetTempPath(), "t0826c-killprobe"); Directory.CreateDirectory(dir);
var cmd = Path.Combine(dir, "e.cmd");
File.WriteAllText(cmd, "@echo off\r\necho A\r\nping -n 30 127.0.0.1 >nul\r\n");
int n = args.Length > 0 ? int.Parse(args[0]) : 100, gleich = 0, ueberlebt = 0, ueberlebtGleich = 0;
for (var i = 0; i < n; i++)
{
    var psi = new ProcessStartInfo(cmd) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
    using var p = Process.Start(psi)!;
    p.StandardOutput.ReadLine();
    Process? kind = null;
    for (var w = 0; w < 200 && kind is null; w++) { kind = Kinder(p.Id).FirstOrDefault(); if (kind is null) Thread.Sleep(5); }
    if (kind is null) { Console.WriteLine($"{i}: kein Kind gefunden"); p.Kill(true); continue; }
    var eq = kind.StartTime <= p.StartTime; if (eq) gleich++;
    p.Kill(true); p.WaitForExit();
    var lebt = !kind.WaitForExit(1000);
    if (lebt) { ueberlebt++; if (eq) ueberlebtGleich++; kind.Kill(); }
    if (eq || lebt) Console.WriteLine($"{i}: cmd {p.StartTime:HH:mm:ss.fffffff} ping {kind.StartTime:HH:mm:ss.fffffff} gleich={eq} ueberlebt={lebt}");
}
Console.WriteLine($"ERGEBNIS n={n} gleicheStartzeit={gleich} ueberlebt={ueberlebt} davonGleich={ueberlebtGleich}");

static IEnumerable<Process> Kinder(int pid)
{
    foreach (var q in Process.GetProcessesByName("PING"))
    {
        var info = new PBI();
        try { if (NtQueryInformationProcess(q.Handle, 0, ref info, Marshal.SizeOf<PBI>(), out _) == 0 && (int)info.Parent == pid) yield return q; } finally { }
    }
}
[DllImport("ntdll.dll")] static extern int NtQueryInformationProcess(IntPtr h, int cls, ref PBI info, int len, out int ret);
[StructLayout(LayoutKind.Sequential)] struct PBI { public IntPtr R1, Peb, R2a, R2b, Pid, Parent; }
