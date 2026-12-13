namespace Trendo.Core;

/// <summary>T-0828e: Hintergrundarbeit, bei der nur der letzte Wunsch zählt (z. B. beim schnellen Blättern das zuletzt gewählte Foto).
/// Es läuft höchstens eine Arbeit; kommen währenddessen neue, wartet nur die jüngste, die übrigen entfallen.</summary>
public sealed class NurLetzte
{
    readonly object _lock = new(); Action? _next; bool _busy;

    public bool Busy { get { lock (_lock) return _busy; } }

    public void Start(Action work)
    {
        lock (_lock) { _next = work; if (_busy) return; _busy = true; }
        _ = Task.Run(Loop);
    }

    void Loop()
    {
        while (true)
        {
            Action work;
            lock (_lock) { if (_next is not { } n) { _busy = false; return; } work = n; _next = null; }
            try { work(); }
            catch (Exception e) when (e is not OutOfMemoryException) { System.Diagnostics.Trace.WriteLine("NurLetzte: " + e); } // die Arbeit meldet ihre Fehler selbst; hier nur: weitermachen
        }
    }
}
