// Experiment T-0826c: Wie WebsitePreview – Chrome starten, danach job.Add. Liegen danach Chrome-Prozesse dieses Profils außerhalb des Jobs?
// Und: Ist das Profil nach Job-Ende + Kill(true) löschbar?
using System.Diagnostics;
using System.Runtime.InteropServices;

int n = args.Length > 0 ? int.Parse(args[0]) : 20;
var chrome = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
double langsamst = 0, maxWarten = 0; var zeitenHoch = new List<double>(); var zeitenNormal = new List<double>(); int laeufeMitAusreissern = 0, ausreisserGesamt = 0, profilBlieb = 0;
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
    // Abhilfe: alle Prozesse des Jobs festhalten, Job beenden, auf ihr wirkliches Ende warten, dann EIN Löschversuch
    var hoch = i % 2 == 1;
    var ids = Ids(job); var handles = ids.Select(id => OpenProcess(0x00100000 /*SYNCHRONIZE*/ | 0x0200 /*SET_INFORMATION*/, false, id)).Where(h => h != 0).ToArray();
    var tw = Stopwatch.StartNew();
    if (hoch) foreach (var h in handles) SetPriorityClass(h, 0x00000080 /*HIGH*/);
    TerminateJobObject(job, 1);
    foreach (var h in handles) { WaitForSingleObject(h, 120_000); CloseHandle(h); }
    var aktiv = Aktiv(job);
    var warten = tw.Elapsed.TotalMilliseconds; if (warten > maxWarten) maxWarten = warten;
    CloseHandle(job);
    var ok = false; try { Directory.Delete(profile, true); ok = true; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.WriteLine("   " + e.Message); }
    (hoch ? zeitenHoch : zeitenNormal).Add(warten); Console.WriteLine($"   {(hoch ? "HOCH  " : "NORMAL")} {handles.Length} Prozesse im Job, Ende abgewartet nach {warten:0} ms, danach aktiv laut Job: {aktiv}, ein Löschversuch: {(ok ? "gelöscht" : "FEHLGESCHLAGEN")}");
    if (!ok)
    {
        profilBlieb++;
        var rest = Mit(profile);
        Console.WriteLine($"   Profil blieb, noch {rest.Count} Chrome-Prozesse mit Profil, Halter laut Restart Manager: {Halter(profile)}");
        var sw = Stopwatch.StartNew(); var weg = false;
        while (!weg && sw.Elapsed < TimeSpan.FromSeconds(120)) { try { Directory.Delete(profile, true); weg = true; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Thread.Sleep(250); } }
        Console.WriteLine($"   löschbar nach weiteren {sw.Elapsed.TotalSeconds:0.0} s: {weg}");
        if (sw.Elapsed.TotalSeconds > langsamst) langsamst = sw.Elapsed.TotalSeconds;
    }
}
Console.WriteLine($"VERGLEICH normal: {string.Join(" ", zeitenNormal.Select(z => z.ToString("0")))} ms | hoch: {string.Join(" ", zeitenHoch.Select(z => z.ToString("0")))} ms");
Console.WriteLine($"ERGEBNIS n={n} laeufeMitProzessenAusserhalbJob={laeufeMitAusreissern} prozesseAusserhalb={ausreisserGesamt} profilBlieb={profilBlieb} laengsteZusatzzeit={langsamst:0.0}s laengstesWarten={maxWarten:0}ms");

static uint[] Ids(nint job)
{
    var buf = Marshal.AllocHGlobal(8 + 8 * 512);
    try
    {
        if (!QueryInformationJobObject(job, 3, buf, 8 + 8 * 512, out _)) return [];
        var n = Marshal.ReadInt32(buf, 4); var l = new uint[n];
        for (var i = 0; i < n; i++) l[i] = (uint)Marshal.ReadIntPtr(buf, 8 + i * IntPtr.Size);
        return l;
    }
    finally { Marshal.FreeHGlobal(buf); }
}
static int Aktiv(nint job)
{
    var buf = Marshal.AllocHGlobal(64);
    try { return QueryInformationJobObject(job, 1, buf, 48, out _) ? Marshal.ReadInt32(buf, 40) : -1; } finally { Marshal.FreeHGlobal(buf); }
}
[DllImport("kernel32.dll", SetLastError = true)] static extern bool QueryInformationJobObject(nint job, int cls, IntPtr info, int len, out int ret);
[DllImport("kernel32.dll", SetLastError = true)] static extern bool SetPriorityClass(nint h, uint cls);
[DllImport("kernel32.dll", SetLastError = true)] static extern bool TerminateJobObject(nint job, uint code);
[DllImport("kernel32.dll", SetLastError = true)] static extern nint OpenProcess(uint access, bool inherit, uint pid);
[DllImport("kernel32.dll", SetLastError = true)] static extern uint WaitForSingleObject(nint h, uint ms);
static string Halter(string dir)
{
    var halter = new Dictionary<int, string>();
    foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
    {
        if (RmStartSession(out var s, 0, Guid.NewGuid().ToString()) != 0) continue;
        try
        {
            RmRegisterResources(s, 1, [f], 0, null, 0, null);
            uint need = 0, have = 0, reasons = 0;
            if (RmGetList(s, out need, ref have, null, ref reasons) == 234 && need > 0)
            {
                var info = new RM_PROCESS_INFO[need]; have = need;
                if (RmGetList(s, out need, ref have, info, ref reasons) == 0)
                    foreach (var i in info.Take((int)have)) halter[i.Process.dwProcessId] = i.strAppName + " (" + Path.GetFileName(f) + ")";
            }
        }
        finally { RmEndSession(s); }
    }
    return halter.Count == 0 ? "keiner" : string.Join(", ", halter.Select(h => $"{h.Key} {h.Value}"));
}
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
[DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmStartSession(out uint session, int flags, string key);
[DllImport("rstrtmgr.dll")] static extern int RmEndSession(uint session);
[DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmRegisterResources(uint s, uint nFiles, string[] files, uint nApps, RM_UNIQUE_PROCESS[]? apps, uint nSvc, string[]? svcs);
[DllImport("rstrtmgr.dll")] static extern int RmGetList(uint s, out uint needed, ref uint count, [In, Out] RM_PROCESS_INFO[]? info, ref uint reasons);
[StructLayout(LayoutKind.Sequential)] struct RM_UNIQUE_PROCESS { public int dwProcessId; public System.Runtime.InteropServices.ComTypes.FILETIME ProcessStartTime; }
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct RM_PROCESS_INFO
{
    public RM_UNIQUE_PROCESS Process;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string strAppName;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string strServiceShortName;
    public int ApplicationType; public uint AppStatus; public uint TSSessionId;
    [MarshalAs(UnmanagedType.Bool)] public bool bRestartable;
}
[StructLayout(LayoutKind.Sequential)] struct BASIC { public long A, B; public uint LimitFlags; public nuint MinWs, MaxWs; public uint ActiveProcessLimit; public nuint Affinity; public uint PriorityClass, SchedulingClass; }
[StructLayout(LayoutKind.Sequential)] struct IO { public ulong a, b, c, d, e, f; }
[StructLayout(LayoutKind.Sequential)] struct EXT { public BASIC Basic; public IO Io; public nuint P1, P2, P3, P4; }
