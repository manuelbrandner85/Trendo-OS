// Wer hält Dateien unter einem Ordner offen? Restart-Manager-Abfrage, nur lesen.
using System.Runtime.InteropServices;

foreach (var dir in args)
{
    var files = Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).ToArray();
    var halter = new Dictionary<int, string>();
    foreach (var f in files)
    {
        if (RmStartSession(out var s, 0, Guid.NewGuid().ToString()) != 0) continue;
        try
        {
            RmRegisterResources(s, 1, [f], 0, null, 0, null);
            uint need = 0, have = 0, reasons = 0;
            var r = RmGetList(s, out need, ref have, null, ref reasons);
            if (r == 234 && need > 0)
            {
                var info = new RM_PROCESS_INFO[need]; have = need;
                if (RmGetList(s, out need, ref have, info, ref reasons) == 0)
                    foreach (var i in info.Take((int)have)) halter[i.Process.dwProcessId] = i.strAppName;
            }
        }
        finally { RmEndSession(s); }
    }
    Console.WriteLine($"{Path.GetFileName(dir)}: {files.Length} Dateien, Halter: {(halter.Count == 0 ? "keiner" : string.Join(", ", halter.Select(h => $"{h.Key} {h.Value}")))}");
}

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
