// Experiment T-0826c: Ablauf wie BlenderLauf – Start, Job, erste Zeile lesen, sofort Kill(true), Job schließen; danach: schreibt der Rest der Befehlsdatei noch?
using System.Diagnostics;
using System.Runtime.InteropServices;

var mode = args.Length > 1 ? args[1] : "job"; // job | nojob
int n = args.Length > 0 ? int.Parse(args[0]) : 50;
var dir = Path.Combine(Path.GetTempPath(), "t0826c-killprobe2-" + Environment.ProcessId); Directory.CreateDirectory(dir);
var marken = new List<string>(); var addSpaet = 0;
for (var i = 0; i < n; i++)
{
    var marke = Path.Combine(dir, $"m{i}.txt"); marken.Add(marke); var cmd = Path.Combine(dir, $"e{i}.cmd");
    File.WriteAllText(cmd, $"@echo off\r\necho TRENDO_FORTSCHRITT 0.1\r\nping -n 4 127.0.0.1 >nul\r\necho x> \"{marke}\"\r\necho TRENDO_OK\r\n");
    var psi = new ProcessStartInfo(cmd) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
    using var p = Process.Start(psi)!;
    nint job = 0;
    if (mode == "job") { job = Job(); if (!AssignProcessToJobObject(job, p.Handle)) addSpaet++; }
    _ = p.StandardError.ReadToEndAsync();
    p.StandardOutput.ReadLine();
    try { if (!p.HasExited) p.Kill(true); } catch (Exception e) { Console.WriteLine($"{i}: {e.GetType().Name} {e.Message}"); }
    if (job != 0) CloseHandle(job);
}
Thread.Sleep(6000);
var weiter = marken.Count(File.Exists);
Console.WriteLine($"ERGEBNIS mode={mode} n={n} liefWeiter={weiter} addFehlgeschlagen={addSpaet}");
foreach (var f in Directory.GetFiles(dir)) File.Delete(f); Directory.Delete(dir);

static nint Job()
{
    var h = CreateJobObjectW(0, null);
    var info = new EXT { Basic = new() { LimitFlags = 0x2000 } };
    SetInformationJobObject(h, 9, ref info, (uint)Marshal.SizeOf<EXT>()); return h;
}
[DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern nint CreateJobObjectW(nint a, string? name);
[DllImport("kernel32.dll", SetLastError = true)] static extern bool SetInformationJobObject(nint job, int cls, ref EXT info, uint len);
[DllImport("kernel32.dll", SetLastError = true)] static extern bool AssignProcessToJobObject(nint job, nint process);
[DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(nint h);
[StructLayout(LayoutKind.Sequential)] struct BASIC { public long A, B; public uint LimitFlags; public nuint MinWs, MaxWs; public uint ActiveProcessLimit; public nuint Affinity; public uint PriorityClass, SchedulingClass; }
[StructLayout(LayoutKind.Sequential)] struct IO { public ulong a, b, c, d, e, f; }
[StructLayout(LayoutKind.Sequential)] struct EXT { public BASIC Basic; public IO Io; public nuint P1, P2, P3, P4; }
