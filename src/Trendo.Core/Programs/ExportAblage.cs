using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace Trendo.Core.Programs;

/// <summary>T-0825d (1): „Exportieren“ ersetzt nichts. Der Export schreibt in einen eigenen, versteckten Zwischenordner neben dem Ziel; erst wenn alles geschrieben ist,
/// kommen die Dateien mit freiem Namen an ihren Platz („Name (2)“, „Name (3)“ …). Verschoben wird nie über eine vorhandene Datei.
/// <list type="bullet">
/// <item>Die Nummer steckt schon im Namen, mit dem der Export schreibt. Mehrere Dateien (OBJ und MTL, Bild und Nachweis) bekommen so dieselbe Nummer, Verweise stimmen.</item>
/// <item>Schreibt ein Export unabhängig vom Wunschnamen immer denselben Namen (DATEV „EXTF_…“), kommt die Nummer beim Ablegen dazu.</item>
/// <item>Ein Unterordner als Ziel (Arduino, Webspace, Newsletter-Bilder) gilt als belegt, sobald es ihn gibt: ein Export mischt sich nie in einen vorhandenen Ordner.</item>
/// <item>Laufende Exporte halten ihren Namen frei; ein anderes Programm oder ein zweites Trendo führt beim Ablegen zur nächsten Nummer.</item>
/// <item>Bricht der Export ab, verschwindet der Zwischenordner. Nach einem Absturz räumt ihn der nächste Export in diesem Ordner weg.</item>
/// </list></summary>
public sealed class ExportAblage : IDisposable
{
    public const string Vorsilbe = ".trendo-export-";
    static readonly StringComparer Pfad = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    static readonly HashSet<string> Vergeben = new(Pfad);
    static readonly ConcurrentDictionary<string, ExportAblage> Offen = new(Pfad);
    static readonly TimeSpan RestAb = TimeSpan.FromMinutes(10);

    readonly string _wunsch, _dir, _stufe, _innen; readonly Func<string, IReadOnlyList<string>> _ziele;
    readonly FileStream _belegt; readonly List<Action<string>> _danach = []; Geplant _plan;

    sealed record Geplant(string Datei, int Feste, List<string> Namen);
    sealed class NeuSchreiben : IOException;

    /// <summary>Hierhin schreibt der Export (im Zwischenordner, mit dem endgültigen Namen).</summary>
    public string Schreibziel => Path.Combine(_innen, Path.GetFileName(_plan.Datei));

    ExportAblage(string wunsch, Func<string, IReadOnlyList<string>> ziele)
    {
        _wunsch = Path.GetFullPath(wunsch); _dir = Path.GetDirectoryName(_wunsch)!; _ziele = ziele;
        Directory.CreateDirectory(_dir); ResteWeg(_dir);
        _stufe = Path.Combine(_dir, Vorsilbe + Guid.NewGuid().ToString("N")[..8]); _innen = Path.Combine(_stufe, "x");
        Directory.CreateDirectory(_innen);
        try
        {
            if (OperatingSystem.IsWindows()) File.SetAttributes(_stufe, File.GetAttributes(_stufe) | FileAttributes.Hidden);
            _belegt = new FileStream(Path.Combine(_stufe, "belegt"), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        }
        catch { Weg(_stufe); throw; }
        try { lock (Vergeben) { _plan = Planen(_wunsch, _ziele, null); Merken(_plan, true); } } catch { _belegt.Dispose(); Weg(_stufe); throw; }
        Offen[_innen] = this;
    }

    /// <summary>Die Dateien, die ein Export jetzt wirklich anlegen würde (freie Namen). Für die Rückfrage vor einer KI-Aktion.</summary>
    public static IReadOnlyList<string> Vorschau(string wunsch, Func<string, IReadOnlyList<string>> ziele)
    {
        wunsch = Path.GetFullPath(wunsch); var dir = Path.GetDirectoryName(wunsch)!;
        Geplant p; lock (Vergeben) p = Planen(wunsch, ziele, null);
        return p.Feste > 0 ? [.. p.Namen.Select(n => Path.Combine(dir, n))] : [.. Ziele(ziele, p.Datei)];
    }

    /// <summary>Export ausführen. <paramref name="schreiben"/> bekommt das <see cref="Schreibziel"/> und gibt wie <c>ProgramExport.Write</c> Pfad oder Text zurück.</summary>
    /// <returns>Datei: die wirklich abgelegte Hauptdatei (null, wenn der Export nichts geschrieben hat). Text: die Rückgabe mit endgültigem Pfad.</returns>
    public static (string? Datei, string Text) Lauf(string wunsch, Func<string, IReadOnlyList<string>> ziele, Func<string, string> schreiben)
    {
        for (var i = 0; ; i++)
        {
            using var a = new ExportAblage(wunsch, ziele);
            var text = schreiben(a.Schreibziel);
            try { return a.Ablegen(text); } catch (NeuSchreiben) when (i < 20) { }
        }
    }

    /// <summary>Wie <see cref="Lauf"/> für Exporte im Hintergrund. <paramref name="beginn"/> bekommt sofort den vorgesehenen Pfad (für „Wird exportiert …“).</summary>
    public static async Task<(string? Datei, string Text)> LaufAsync(string wunsch, Func<string, IReadOnlyList<string>> ziele, Func<string, Task<string>> schreiben, Action<string>? beginn = null)
    {
        for (var i = 0; ; i++)
        {
            using var a = new ExportAblage(wunsch, ziele);
            if (i == 0) beginn?.Invoke(a.Geplantes);
            var text = await schreiben(a.Schreibziel);
            try { return a.Ablegen(text); } catch (NeuSchreiben) when (i < 20) { }
        }
    }

    string Geplantes => _plan.Feste > 0 ? Path.Combine(_dir, _plan.Namen[0]) : Ziele(_ziele, _plan.Datei)[0];

    /// <summary>Merkt sich ein Export seine Datei (z. B. „Ergebnis“ im Dokument), braucht er den endgültigen Pfad: <paramref name="tun"/> läuft nach dem Ablegen,
    /// außerhalb eines Exports über die Ablage sofort.</summary>
    public static void NachAblage(string datei, Action<string> tun)
    {
        if (Offen.TryGetValue(Path.GetDirectoryName(Path.GetFullPath(datei))!, out var a)) a._danach.Add(_ => tun(a.Endgueltig(datei))); else tun(datei);
    }

    // ---------------- Planen ----------------

    static List<string> Ziele(Func<string, IReadOnlyList<string>> ziele, string datei)
    {
        // Targets mancher Exporte lesen das Dokument und lehnen ein leeres ab. Den verständlichen Satz dazu liefert gleich der Export selbst.
        try { if (ziele(datei) is { Count: > 0 } z) return [.. z.Select(Path.GetFullPath)]; } catch (Exception e) when (e is InvalidOperationException or ArgumentException or InvalidDataException or FormatException) { }
        return [datei];
    }

    /// <summary>Oberste Namen unter dem Zielordner (Datei oder Unterordner).</summary>
    static List<string> Namen(Func<string, IReadOnlyList<string>> ziele, string datei, string dir) =>
        [.. Ziele(ziele, datei).Select(z => Path.GetRelativePath(dir, z).Split(Path.DirectorySeparatorChar)[0]).Distinct(Pfad)];

    static string MitNummer(string name, int n) => n <= 1 ? name : $"{Path.GetFileNameWithoutExtension(name)} ({n}){Path.GetExtension(name)}";
    static bool Da(string pfad) => File.Exists(pfad) || Directory.Exists(pfad);

    static Geplant Planen(string wunsch, Func<string, IReadOnlyList<string>> ziele, Geplant? eigene)
    {
        var dir = Path.GetDirectoryName(wunsch)!; List<string> erste = [];
        bool Frei(string name) { var p = Path.Combine(dir, name); return !Da(p) && (!Vergeben.Contains(p) || eigene?.Namen.Contains(name, Pfad) == true); }
        for (var i = 1; i < 10000; i++)
        {
            var datei = Path.Combine(dir, MitNummer(Path.GetFileName(wunsch), i)); var namen = Namen(ziele, datei, dir);
            if (i == 1) erste = namen;
            var fest = i > 1 && namen.SequenceEqual(erste, Pfad);
            if (fest) { if (namen.Count > 1) break; namen = [MitNummer(namen[0], i)]; }
            if (namen.All(Frei)) return new(datei, fest ? i : 0, namen);
        }
        throw new IOException("Kein freier Dateiname gefunden.");
    }

    void Merken(Geplant p, bool an) { foreach (var n in p.Namen) if (an) Vergeben.Add(Path.Combine(_dir, n)); else Vergeben.Remove(Path.Combine(_dir, n)); }

    // ---------------- Ablegen ----------------

    readonly Dictionary<string, string> _fertig = new(Pfad);

    (string? Datei, string Text) Ablegen(string text)
    {
        var da = Directory.GetFileSystemEntries(_innen).Select(e => Path.GetFileName(e)!).Order(Pfad).ToList();
        if (da.Count == 0) return (null, Endgueltig(text));
        string Name(string n) => _plan.Feste > 0 && da.Count == 1 ? MitNummer(n, _plan.Feste) : n;
        for (var versuch = 0; ; versuch++)
        {
            var ziel = da.ToDictionary(n => n, Name, Pfad);
            if (versuch > 0) ziel[da[0]] = _plan.Namen[0]; // eine einzelne Datei braucht keinen neuen Inhalt, nur den nächsten freien Namen
            if (Verschieben(ziel)) { foreach (var (von, nach) in ziel) _fertig[von] = nach; break; }
            if (da.Count > 1 || Directory.Exists(Path.Combine(_innen, da[0])) || versuch >= 50) throw new NeuSchreiben();
            lock (Vergeben) { var neu = Planen(_wunsch, _ziele, _plan); if (neu.Namen.Count != 1) throw new NeuSchreiben(); Merken(_plan, false); _plan = neu; Merken(_plan, true); }
        }
        var fertig = Endgueltig(text); foreach (var d in _danach) d(fertig);
        return (File.Exists(fertig) ? fertig : Haupt(), fertig);
    }

    string Haupt()
    {
        foreach (var z in Ziele(_ziele, _plan.Datei)) if (File.Exists(z)) return z;
        var p = Path.Combine(_dir, _fertig.Values.First());
        return File.Exists(p) ? p : Directory.EnumerateFiles(p, "*", SearchOption.AllDirectories).FirstOrDefault() ?? p;
    }

    /// <summary>Alles oder nichts: ist ein Name inzwischen belegt, kommt schon Abgelegtes zurück in den Zwischenordner.</summary>
    bool Verschieben(Dictionary<string, string> ziel)
    {
        var fertig = new List<(string Von, string Nach)>();
        void Zurueck() { foreach (var (von, nach) in Enumerable.Reverse(fertig)) EinzelnVerschieben(nach, von); }
        try
        {
            foreach (var (n, z) in ziel)
            {
                var von = Path.Combine(_innen, n); var nach = Path.Combine(_dir, z);
                if (!EinzelnVerschieben(von, nach)) { Zurueck(); return false; }
                fertig.Add((von, nach));
            }
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Zurueck(); throw; }
    }

    /// <summary>false: Am Ziel liegt schon etwas. Kurz gesperrte Dateien (Virenschutz) warten wie bei <see cref="SafeFile"/>.</summary>
    static bool EinzelnVerschieben(string von, string nach)
    {
        for (var i = 0; ; i++)
        {
            if (Da(nach)) return false;
            try { if (Directory.Exists(von)) Directory.Move(von, nach); else File.Move(von, nach, false); return true; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (Da(nach) && Da(von)) return false;
                if (!Da(von) || i >= SafeFile.Attempts - 1) throw;
                Thread.Sleep(25 * (i + 1));
            }
        }
    }

    /// <summary>Pfade im Zwischenordner durch die endgültigen ersetzen.</summary>
    string Endgueltig(string text)
    {
        foreach (var (von, nach) in _fertig.OrderByDescending(f => f.Key.Length)) text = text.Replace(Path.Combine(_innen, von), Path.Combine(_dir, nach), StringComparison.OrdinalIgnoreCase);
        return text.Replace(_innen, _dir, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        Offen.TryRemove(_innen, out _); lock (Vergeben) Merken(_plan, false);
        _belegt.Dispose(); Weg(_stufe);
    }

    static void Weg(string ordner)
    {
        for (var i = 0; i < 5; i++)
            try { if (Directory.Exists(ordner)) Directory.Delete(ordner, true); return; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Thread.Sleep(20 * (i + 1)); } // noch kurz gesperrt; sonst räumt der nächste Export auf
    }

    /// <summary>Zwischenordner eines abgestürzten Exports: nur eigener Name, eigene Form, alt genug, keine Verknüpfung, von niemandem belegt.</summary>
    static void ResteWeg(string dir)
    {
        try
        {
            foreach (var d in new DirectoryInfo(dir).EnumerateDirectories(Vorsilbe + "*"))
            {
                if (!Regex.IsMatch(d.Name, @"^\.trendo-export-[0-9a-f]{8}$") || d.Attributes.HasFlag(FileAttributes.ReparsePoint) || DateTime.UtcNow - d.CreationTimeUtc < RestAb) continue;
                if (d.EnumerateFileSystemInfos().Any(e => e.Attributes.HasFlag(FileAttributes.ReparsePoint) || e.Name is not ("x" or "belegt"))) continue;
                var schloss = Path.Combine(d.FullName, "belegt");
                try { if (File.Exists(schloss)) using (new FileStream(schloss, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { } } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { continue; } // läuft noch
                Weg(d.FullName);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* Aufräumen ist eine Zugabe, der Export geht vor */ }
    }
}
