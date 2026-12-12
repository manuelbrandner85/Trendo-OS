// Experiment T-0826c: Wie WebsitePreview – Chrome starten, danach job.Add. Liegen danach Chrome-Prozesse dieses Profils außerhalb des Jobs?
// Und: Ist das Profil nach Job-Ende + Kill(true) löschbar?
using System.Diagnostics;
using System.Runtime.InteropServices;

int n = args.Length > 0 ? int.Parse(args[0]) : 20;
var chrome = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
int laeufeMitAusreissern = 0, ausreisserGesamt = 0, profilBlieb = 0;
for (var i = 0; i < n; i++)
{
    var profile = Path.Combine(Path.GetTempPath(), "t0826c-chrome-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(profile);
    var psi = new ProcessStartInfo(chrome) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var a in new[] { "--headless=new", "--no-sandbox", "--disable-dev-shm-usage", "--hide-scrollbars", "--no-first-run", "--disable-extensions", "--disable-background-networking",
        "--remote-debugging-port=0", "--user-data-dir=" + profile, "--window-size=800,600", "--use-gl=angle", "--use-angle=swiftshader", "--enable-unsafe-swiftshader", "about:blank" }) psi.ArgumentList.Add(a);
    var job = Job();
    using var p = Process.Start(psi)!;
    var t0 = Stopwatch.GetTimestamp();
    AssignProcessToJobObject(job, p.Handle);
    var addMs = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
    _ = p.StandardOutput.ReadToEndAsync(); _ = p.StandardError.ReadToEndAsync();
    Thread.Sleep(2500);
    var mitProfil = Mit(profile);
    var draussen = mitProfil.Where(q => { IsProcessInJob(q.Handle, job, out var drin); return !drin; }).ToList();
    if (draussen.Count > 0) { laeufeMitAusreissern++; ausreisserGesamt += draussen.Count; }
    Console.WriteLine($"{i}: add nach {addMs:0.0} ms, {mitProfil.Count} Prozesse, außerhalb des Jobs: {draussen.Count} {string.Join(" ", draussen.Select(d => d.Id))}");
    try { if (!p.HasExited) p.Kill(true); } catch { }
    CloseHandle(job);
    p.WaitForExit(3000);
    var ok = false; for (var k = 0; k < 25 && !ok; k++) { try { Directory.Delete(profile, true); ok = true; } catch (IOException) { Thread.Sleep(200); } catch (UnauthorizedAccessException) { Thread.Sleep(200); } }
    if (!ok)
    {
        profilBlieb++;
        var rest = Mit(profile); Console.WriteLine($"   Profil blieb, noch {rest.Count} Prozesse: {string.Join(" ", rest.Select(r => r.Id))}");
        foreach (var r in rest) try { r.Kill(); } catch { } // eigene Chrome-Prozesse dieses Experiments (eigenes Profil)
        Thread.Sleep(1000); try { Directory.Delete(profile, true); } catch (Exception e) { Console.WriteLine("   " + e.Message); }
    }
}
Console.WriteLine($"ERGEBNIS n={n} laeufeMitProzessenAusserhalbJob={laeufeMitAusreissern} prozesseAusserhalb={ausreisserGesamt} profilBlieb={profilBlieb}");

static List<Process> Mit(string profile)
{
    var l = new List<Process>();
    foreach (var q in Process.GetProcessesByName("chrome"))
    {
        try { if (Cmd(q).Contains(profile, StringComparison.OrdinalIgnoreCase)) l.Add(q); } catch { }
    }
    return l;
}
static string Cmd(Process q)
{
    // Befehlszeile über NtQueryInformationProcess (Klasse 60 = ProcessCommandLineInformation)
    var buf = Marshal.AllocHGlobal(65536);
    try
    {
        if (NtQueryInformationProcess(q.Handle, 60, buf, 65536, out _) != 0) return "";
        var len = Marshal.ReadInt16(buf); var ptr = Marshal.ReadIntPtr(buf, IntPtr.Size);
        return Marshal.PtrToStringUni(ptr, len / 2);
    }
    finally { Marshal.FreeHGlobal(buf); }
}
static nint Job()
{
    var h = CreateJobObjectW(0, null);
    var info = new EXT { Basic = new() { LimitFlags = 0x2000 } };
    SetInformationJobObject(h, 9, ref info, (uint)Marshal.SizeOf<EXT>()); return h;
}
[DllImport("ntdll.dll")] static extern int NtQueryInformationProcess(IntPtr h, int cls, IntPtr buf, int len, out int ret);
[DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern nint CreateJobObjectW(nint a, string? name);
[DllImport("kernel32.dll", SetLastError = true)] static extern bool SetInformationJobObject(nint job, int cls, ref EXT info, uint len);
[DllImport("kernel32.dll", SetLastError = true)] static extern bool AssignProcessToJobObject(nint job, nint process);
[DllImport("kernel32.dll", SetLastError = true)] static extern bool IsProcessInJob(nint process, nint job, out bool result);
[DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(nint h);
[StructLayout(LayoutKind.Sequential)] struct BASIC { public long A, B; public uint LimitFlags; public nuint MinWs, MaxWs; public uint ActiveProcessLimit; public nuint Affinity; public uint PriorityClass, SchedulingClass; }
[StructLayout(LayoutKind.Sequential)] struct IO { public ulong a, b, c, d, e, f; }
[StructLayout(LayoutKind.Sequential)] struct EXT { public BASIC Basic; public IO Io; public nuint P1, P2, P3, P4; }
