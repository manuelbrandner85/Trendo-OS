using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Trendo.Core;

/// <summary>Windows-Job-Objekt mit „beim Schließen alles beenden“: Ein hineingelegter Prozess und alle seine Unterprozesse (z. B. Chrome-Hilfsprozesse)
/// enden spätestens, wenn das Job-Objekt geschlossen wird – auch wenn Trendo abstürzt. Auf anderen Systemen tut es nichts.</summary>
public sealed class ProcessJob : IDisposable
{
    nint _handle;

    public ProcessJob()
    {
        if (!OperatingSystem.IsWindows()) return;
        _handle = CreateJobObjectW(0, null);
        if (_handle == 0) throw new Win32Exception(Marshal.GetLastWin32Error());
        var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION { BasicLimitInformation = new() { LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE } };
        if (!SetInformationJobObject(_handle, JobObjectExtendedLimitInformation, ref info, (uint)Marshal.SizeOf<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>()))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    /// <summary>Prozess hineinlegen; false, wenn es nicht ging (dann bleibt nur das normale Beenden).</summary>
    public bool Add(Process p)
    {
        if (_handle == 0) return false;
        try { return AssignProcessToJobObject(_handle, p.Handle); } catch (Exception e) when (e is InvalidOperationException or Win32Exception) { return false; }
    }

    /// <summary>T-0826c: Alle Prozesse im Job beenden und warten, bis Windows sie wirklich abgebaut hat. Ein beendeter Prozess hält seine offenen Dateien,
    /// bis er ganz fort ist – unter Volllast brauchten die elf Chrome-Prozesse einer Vorschau dafür 9 bis 55 s (gemessen), so lange ließ sich ihr Profil
    /// nicht löschen. true, wenn danach kein Prozess des Jobs mehr lebt; false bei Zeitüberschreitung (dann beendet spätestens <see cref="Dispose"/> den Rest).</summary>
    public bool TerminateAndWait(TimeSpan timeout)
    {
        if (_handle == 0) return true;
        var end = Stopwatch.GetTimestamp() + (long)(timeout.TotalSeconds * Stopwatch.Frequency);
        uint Left() { var l = (end - Stopwatch.GetTimestamp()) * 1000 / Stopwatch.Frequency; return l <= 0 ? 0u : (uint)Math.Min(l, int.MaxValue); }
        // Griffe VOR dem Beenden holen: Nur über sie lässt sich das wirkliche Ende abwarten; die Nummern allein könnten danach schon neu vergeben sein.
        var handles = new List<nint>();
        try
        {
            foreach (var id in ProcessIds())
            {
                var h = OpenProcess(SYNCHRONIZE | PROCESS_QUERY_LIMITED_INFORMATION, false, id);
                if (h == 0) continue; // schon fort
                if (IsProcessInJob(h, _handle, out var inJob) && inJob) handles.Add(h); else CloseHandle(h); // Nummer inzwischen neu vergeben
            }
            if (!TerminateJobObject(_handle, 1) && ActiveProcesses() > 0) return false;
            foreach (var h in handles) if (WaitForSingleObject(h, Left()) != WAIT_OBJECT_0) return false;
            // Was zwischen Liste und Beenden noch entstand, hat TerminateJobObject mit beendet – warten, bis der Job leer meldet
            while (ActiveProcesses() > 0) { if (Left() == 0) return false; Thread.Sleep(20); }
            return true;
        }
        finally { foreach (var h in handles) CloseHandle(h); }
    }

    List<uint> ProcessIds()
    {
        for (var size = 64; ; size *= 4)
        {
            var bytes = 8 + size * IntPtr.Size; var buf = Marshal.AllocHGlobal(bytes);
            try
            {
                if (!QueryInformationJobObject(_handle, JobObjectBasicProcessIdList, buf, bytes, out _)) { if (Marshal.GetLastWin32Error() == ERROR_MORE_DATA && size < 65536) continue; return []; }
                int assigned = Marshal.ReadInt32(buf), listed = Marshal.ReadInt32(buf, 4);
                if (assigned > listed && size < 65536) continue;
                var ids = new List<uint>(listed);
                for (var i = 0; i < listed; i++) ids.Add((uint)Marshal.ReadIntPtr(buf, 8 + i * IntPtr.Size));
                return ids;
            }
            finally { Marshal.FreeHGlobal(buf); }
        }
    }

    int ActiveProcesses()
    {
        var info = new JOBOBJECT_BASIC_ACCOUNTING_INFORMATION();
        return QueryInformationJobObject(_handle, JobObjectBasicAccountingInformation, ref info, Marshal.SizeOf<JOBOBJECT_BASIC_ACCOUNTING_INFORMATION>(), out _) ? (int)info.ActiveProcesses : 0;
    }

    /// <summary>T-0826f: Rechenzeit aller Prozesse, die je im Job waren (Benutzer- plus Kernelzeit, auch schon beendete Unterprozesse).
    /// Damit sieht ein Aufrufer, ob ein Programm samt seinen Hilfsprozessen noch arbeitet. Auf anderen Systemen immer 0.</summary>
    public TimeSpan CpuTime
    {
        get
        {
            if (_handle == 0) return TimeSpan.Zero;
            var info = new JOBOBJECT_BASIC_ACCOUNTING_INFORMATION();
            return QueryInformationJobObject(_handle, JobObjectBasicAccountingInformation, ref info, Marshal.SizeOf<JOBOBJECT_BASIC_ACCOUNTING_INFORMATION>(), out _)
                ? TimeSpan.FromTicks(info.TotalUserTime + info.TotalKernelTime) : TimeSpan.Zero;
        }
    }

    public void Dispose() { if (_handle != 0) { CloseHandle(_handle); _handle = 0; } }

    const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x2000;
    const int JobObjectExtendedLimitInformation = 9;
    const int JobObjectBasicAccountingInformation = 1, JobObjectBasicProcessIdList = 3;
    const uint SYNCHRONIZE = 0x00100000, PROCESS_QUERY_LIMITED_INFORMATION = 0x1000, WAIT_OBJECT_0 = 0;
    const int ERROR_MORE_DATA = 234;

    [StructLayout(LayoutKind.Sequential)]
    struct JOBOBJECT_BASIC_ACCOUNTING_INFORMATION
    {
        public long TotalUserTime, TotalKernelTime, ThisPeriodTotalUserTime, ThisPeriodTotalKernelTime;
        public uint TotalPageFaultCount, TotalProcesses, ActiveProcesses, TotalTerminatedProcesses;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize, MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass, SchedulingClass;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct IO_COUNTERS { public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount; }
    [StructLayout(LayoutKind.Sequential)]
    struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public nuint ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] private static extern nint CreateJobObjectW(nint attributes, string? name);
    [DllImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static extern bool SetInformationJobObject(nint job, int infoClass, ref JOBOBJECT_EXTENDED_LIMIT_INFORMATION info, uint length);
    [DllImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static extern bool AssignProcessToJobObject(nint job, nint process);
    [DllImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static extern bool CloseHandle(nint handle);
    [DllImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static extern bool TerminateJobObject(nint job, uint exitCode);
    [DllImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static extern bool QueryInformationJobObject(nint job, int infoClass, nint info, int length, out int returned);
    [DllImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static extern bool QueryInformationJobObject(nint job, int infoClass, ref JOBOBJECT_BASIC_ACCOUNTING_INFORMATION info, int length, out int returned);
    [DllImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] private static extern bool IsProcessInJob(nint process, nint job, [MarshalAs(UnmanagedType.Bool)] out bool result);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint processId);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern uint WaitForSingleObject(nint handle, uint milliseconds);
}
