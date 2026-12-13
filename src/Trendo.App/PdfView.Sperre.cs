namespace Trendo.App;

/// <summary>T-0829e2 (W2): PDFium ist mit einer anderen Datei beschäftigt oder braucht ungewöhnlich lange. Die Meldung ist für die Person geschrieben.</summary>
public sealed class PdfBesetztException(string message) : InvalidOperationException(message);

/// <summary>T-0829e2 (W2): PDFium rechnet immer nacheinander und lässt sich nicht abbrechen. Damit eine kaputte Datei nie ganz Trendo anhält, läuft jeder Aufruf aus der Oberfläche
/// in einem Hintergrundfaden und wird höchstens <see cref="Geduld"/> lang abgewartet. Kommt das Ergebnis später, meldet es <see cref="Nachgereicht"/>.
/// Hintergrundarbeit wartet, solange PDFium vorankommt; hängt es länger als <see cref="HaengtNach"/> an einer Stelle, gibt es eine Meldung statt endlosem Warten.</summary>
public static partial class PdfView
{
    static readonly object Gate = new();
    /// <summary>So lange wartet die Oberfläche höchstens (Tests auf langsamen Rechnern: länger).</summary>
    public static TimeSpan Geduld { get; set; } = TimeSpan.FromMilliseconds(1200);
    public static TimeSpan HaengtNach { get; set; } = TimeSpan.FromSeconds(45);
    /// <summary>Ein Ergebnis, auf das die Oberfläche nicht mehr gewartet hat, ist da (oder gescheitert). Kommt aus einem Hintergrundfaden.</summary>
    public static event Action? Nachgereicht;

    const string Dauert = "Die PDF wird noch gelesen, das dauert ungewöhnlich lange. Du kannst solange weiterarbeiten.";
    public const string HaengtText = "Eine andere PDF hält das Lesen von PDFs gerade auf, vermutlich ist sie beschädigt. Speichere deine Arbeit und starte Trendo neu, dann geht es wieder.";

    static long _seit; // Beginn des laufenden Schritts in PDFium, 0 = frei
    static readonly List<(string Schluessel, Task Arbeit)> Spaeter = []; const int MaxSpaeter = 16;

    /// <summary>Steckt PDFium seit längerem an einer Stelle fest?</summary>
    public static bool Haengt => Volatile.Read(ref _seit) is > 0 and var s && Environment.TickCount64 - s > HaengtNach.TotalMilliseconds;
    /// <summary>Lange Arbeit kommt voran (nächste Seite).</summary>
    static void Lebt() => Volatile.Write(ref _seit, Environment.TickCount64);

    static string Stand(string was, string path, string? password) { var i = new FileInfo(path); return $"{was}|{path}|{(i.Exists ? i.LastWriteTimeUtc.Ticks : 0)}|{(i.Exists ? i.Length : 0)}|{password}"; }

    internal static T MitSperre<T>(Func<T> f)
    {
        if (Monitor.IsEntered(Gate)) return f();
        while (!Monitor.TryEnter(Gate, 0)) { if (Haengt) throw new PdfBesetztException(HaengtText); if (Monitor.TryEnter(Gate, 200)) break; }
        try { Lebt(); return f(); } finally { Volatile.Write(ref _seit, 0); Monitor.Exit(Gate); }
    }

    /// <summary>PDFium benutzen. <paramref name="schluessel"/>: damit wird ein verspätetes Ergebnis wiedergefunden; null = es wird verworfen (selbst erzeugte Dateien, längere Geduld).</summary>
    internal static T Im<T>(string? schluessel, Func<T> f)
    {
        if (Monitor.IsEntered(Gate) || !UiThread.CheckAccess()) return MitSperre(f);
        var voll = false;
        lock (Spaeter)
        {
            var i = schluessel is null ? -1 : Spaeter.FindIndex(x => x.Schluessel == schluessel);
            if (i >= 0)
            {
                var da = (Task<T>)Spaeter[i].Arbeit; if (!da.IsCompleted) throw new PdfBesetztException(Haengt ? HaengtText : Dauert);
                if (da.IsCompletedSuccessfully) return da.Result; // bleibt liegen: beim nächsten Zeichnen wird es wieder gebraucht
                Spaeter.RemoveAt(i); return da.GetAwaiter().GetResult();
            }
            voll = Spaeter.Any(x => !x.Arbeit.IsCompleted); // schon eine Sache unterwegs: nicht noch einmal warten
            if (Spaeter.Count(x => !x.Arbeit.IsCompleted) >= MaxSpaeter) throw new PdfBesetztException(Haengt ? HaengtText : Dauert);
        }
        var t = Task.Run(() => MitSperre(f)); bool fertig;
        try { fertig = t.Wait(voll ? TimeSpan.FromMilliseconds(60) : schluessel is null && Geduld > TimeSpan.Zero ? TimeSpan.FromSeconds(20) : Geduld); } catch (AggregateException) { fertig = true; }
        if (fertig) return t.GetAwaiter().GetResult();
        if (schluessel is not null)
            lock (Spaeter)
            {
                while (Spaeter.Count >= MaxSpaeter && Spaeter.FindIndex(x => x.Arbeit.IsCompleted) is >= 0 and var alt) Spaeter.RemoveAt(alt);
                Spaeter.Add((schluessel, t));
            }
        _ = t.ContinueWith(x => { _ = x.Exception; Nachgereicht?.Invoke(); }, TaskScheduler.Default);
        throw new PdfBesetztException(Haengt ? HaengtText : Dauert);
    }
}
