using System.Runtime.InteropServices;

namespace Trendo.App;

/// <summary>T-0819 Punkt 7: Windows-Meldung („Druck fertig“, „Druck fehlgeschlagen“), auch wenn Trendo im Hintergrund ist. Über das Infobereich-Symbol
/// (Shell_NotifyIcon mit Infotext) – Windows 11 zeigt das als normale Benachrichtigung. Das Symbol verschwindet nach kurzer Zeit wieder.
/// Kein Paket, keine Registrierung, keine Änderung an Windows-Einstellungen.</summary>
internal static class WinNotify
{
    const int NIM_ADD = 0, NIM_MODIFY = 1, NIM_DELETE = 2, NIF_ICON = 2, NIF_TIP = 4, NIF_INFO = 0x10, NIIF_INFO = 1, NIIF_WARNING = 2;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct NotifyIconData
    {
        public int cbSize; public IntPtr hWnd; public int uID; public int uFlags; public int uCallbackMessage; public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public int dwState; public int dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public int uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public int dwInfoFlags; public Guid guidItem; public IntPtr hBalloonIcon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIconW(int msg, ref NotifyIconData data);
    [DllImport("user32.dll")] static extern IntPtr LoadIconW(IntPtr hInstance, IntPtr name);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr ExtractIconW(IntPtr hInst, string file, int index);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);

    static int _id = 4711;
    // T-0819 (L5): offene Symbole merken – beim Beenden entfernen, sonst bleibt ein Geister-Symbol im Infobereich
    static readonly Dictionary<int, (NotifyIconData Data, bool Own)> Open = [];
    static readonly object Gate = new();
    static (string Key, DateTime At) _last;

    /// <summary>Dieselbe Meldung innerhalb dieser Zeit nicht doppelt zeigen.</summary>
    public static TimeSpan RepeatWindow { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>Doppelt? (gleicher Titel und Text kurz hintereinander). Öffentlich für Tests.</summary>
    public static bool IsRepeat(string title, string text, DateTime now)
    {
        lock (Gate)
        {
            var key = title + "|" + text;
            if (_last.Key == key && now - _last.At < RepeatWindow) return true;
            _last = (key, now); return false;
        }
    }

    /// <summary>Alle noch sichtbaren Symbole entfernen (beim Schließen von Trendo).</summary>
    public static void RemoveAll()
    {
        if (!OperatingSystem.IsWindows()) return;
        List<(NotifyIconData Data, bool Own)> list;
        lock (Gate) { list = [.. Open.Values]; Open.Clear(); }
        foreach (var (d, own) in list)
            try { var c = d; Shell_NotifyIconW(NIM_DELETE, ref c); if (own) DestroyIcon(c.hIcon); }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or MarshalDirectiveException) { }
    }

    static void Remove(int id)
    {
        (NotifyIconData Data, bool Own) e;
        lock (Gate) { if (!Open.Remove(id, out e)) return; } // schon beim Beenden entfernt
        var c = e.Data; Shell_NotifyIconW(NIM_DELETE, ref c); if (e.Own) DestroyIcon(c.hIcon);
    }

    /// <summary>Meldung zeigen. false, wenn das nicht ging (kein Windows, kein Fenster) – die Meldung in Trendo selbst gibt es dann trotzdem.</summary>
    public static bool Show(IntPtr hwnd, string title, string text, bool warning)
    {
        if (!OperatingSystem.IsWindows() || hwnd == IntPtr.Zero) return false;
        if (IsRepeat(title, text, DateTime.UtcNow)) return true; // T-0819 (L5): keine doppelte Meldung
        try
        {
            var icon = Environment.ProcessPath is { } exe ? ExtractIconW(IntPtr.Zero, exe, 0) : IntPtr.Zero;
            var own = icon != IntPtr.Zero && icon != (IntPtr)1; // aus der Programmdatei geladen: nach dem Entfernen freigeben
            if (!own) icon = LoadIconW(IntPtr.Zero, (IntPtr)32512); // IDI_APPLICATION (geteilt, nicht freigeben)
            var d = new NotifyIconData
            {
                cbSize = Marshal.SizeOf<NotifyIconData>(), hWnd = hwnd, uID = Interlocked.Increment(ref _id), uFlags = NIF_ICON | NIF_TIP, hIcon = icon,
                szTip = "Trendo 3D-Druck", szInfo = text.Length > 250 ? text[..250] : text, szInfoTitle = title.Length > 60 ? title[..60] : title, dwInfoFlags = warning ? NIIF_WARNING : NIIF_INFO,
            };
            // erst das Symbol ohne Text, dann einmal die Meldung – vorher kam sie mit ADD und MODIFY zweimal
            if (!Shell_NotifyIconW(NIM_ADD, ref d)) { if (own) DestroyIcon(icon); return false; }
            lock (Gate) Open[d.uID] = (d, own);
            d.uFlags = NIF_ICON | NIF_TIP | NIF_INFO;
            Shell_NotifyIconW(NIM_MODIFY, ref d);
            var id = d.uID;
            _ = Task.Delay(TimeSpan.FromSeconds(15)).ContinueWith(_ => Remove(id), TaskScheduler.Default);
            return true;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or MarshalDirectiveException) { return false; }
    }
}
