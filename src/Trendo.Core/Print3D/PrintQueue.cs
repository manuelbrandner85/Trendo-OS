using System.Text.Json;

namespace Trendo.Core.Print3D;

/// <summary>T-0819 Druck-Warteschlange: vorbereitete Druckdateien je Drucker in fester Reihenfolge, dauerhaft in 3d-druck/warteschlange.json.
/// Jede Datei wird beim Einreihen in den eigenen Ordner 3d-druck/warteschlange/&lt;Nummer&gt;/ kopiert – ein späteres Vorbereiten desselben Modells
/// überschreibt sie nicht. Der nächste Auftrag startet nie von selbst: erst, wenn die Person bestätigt, dass die Druckplatte frei ist.</summary>
public static class PrintQueue
{
    public sealed record Job(string Id, string PrinterSerial, string Name, string File, DateTimeOffset Added, string State = "wartet")
    {
        public string StateText => State switch { "laeuft" => "Druckt", _ => "Wartet" };
    }

    /// <summary>Gesamtstand: Aufträge in Reihenfolge und je Drucker, ob die Platte als frei bestätigt ist (fehlt = belegt bzw. unbekannt).</summary>
    public sealed record State(List<Job> Jobs, Dictionary<string, bool> PlateFree);

    public static string FileOf(string dir) => Path.Combine(dir, "warteschlange.json");
    public static string JobDir(string dir) => Path.Combine(dir, "warteschlange");
    public const int MaxJobs = 200;

    public static State Load(string dir)
    {
        try
        {
            if (!File.Exists(FileOf(dir))) return new([], []);
            var s = JsonSerializer.Deserialize<State>(File.ReadAllText(FileOf(dir)));
            // nur gültige Einträge: Seriennummer geprüft, Datei im eigenen Warteschlangen-Ordner
            var jobs = (s?.Jobs ?? []).Where(j => j is not null && BambuSerial.IsValid(j.PrinterSerial) && Inside(dir, j.File)).ToList();
            return new(jobs, (s?.PlateFree ?? []).Where(kv => BambuSerial.IsValid(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value));
        }
        catch (JsonException) { return new([], []); }
    }

    static void Save(string dir, State s) { Directory.CreateDirectory(dir); AtomicFile.WriteAllText(FileOf(dir), JsonSerializer.Serialize(s)); }

    static bool Inside(string dir, string file)
    {
        var root = Path.GetFullPath(JobDir(dir)).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(file).StartsWith(root, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Aufträge eines Druckers in Reihenfolge.</summary>
    public static List<Job> For(string dir, string serial) => [.. Load(dir).Jobs.Where(j => j.PrinterSerial == serial)];

    /// <summary>Vorbereitete Datei (.gcode.3mf) hinten anstellen. Die Datei wird in den Warteschlangen-Ordner kopiert.</summary>
    public static Job Add(string dir, string serial, string gcode3mf)
    {
        serial = BambuSerial.Normalize(serial);
        if (!gcode3mf.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("In die Warteschlange kommen nur vorbereitete Druckdateien – erst „Für den Drucker vorbereiten“.");
        if (!File.Exists(gcode3mf)) throw new ArgumentException("Die Druckdatei gibt es nicht mehr. Bitte neu vorbereiten.");
        var s = Load(dir);
        if (s.Jobs.Count >= MaxJobs) throw new ArgumentException($"Die Warteschlange ist voll (höchstens {MaxJobs} Aufträge).");
        var id = Guid.NewGuid().ToString("N")[..10];
        var folder = Path.Combine(JobDir(dir), id); Directory.CreateDirectory(folder);
        var name = Path.GetFileName(gcode3mf);
        var target = Path.Combine(folder, name);
        File.Copy(gcode3mf, target);
        var job = new Job(id, serial, name.Replace(".gcode.3mf", "", StringComparison.OrdinalIgnoreCase), target, DateTimeOffset.Now);
        s.Jobs.Add(job); Save(dir, s);
        return job;
    }

    /// <summary>Auftrag entfernen (nicht, solange er druckt) und seine Kopie löschen. false = gibt es nicht.</summary>
    public static bool Remove(string dir, string id)
    {
        var s = Load(dir);
        var j = s.Jobs.FirstOrDefault(x => x.Id == id); if (j is null) return false;
        if (j.State == "laeuft") throw new InvalidOperationException("Dieser Auftrag druckt gerade. Erst den Druck beenden oder abwarten.");
        s.Jobs.Remove(j); Save(dir, s);
        DeleteCopy(dir, j);
        return true;
    }

    static void DeleteCopy(string dir, Job j)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(j.File));
        if (folder is null || !Inside(dir, j.File) || Path.GetFileName(folder) != j.Id) return; // nur der eigene Unterordner dieses Auftrags
        try { Directory.Delete(folder, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // bleibt liegen, stört nicht
    }

    /// <summary>Innerhalb desselben Druckers eine Stelle nach vorn (−1) oder hinten (+1). false = geht nicht (schon vorn/hinten).</summary>
    public static bool Move(string dir, string id, int delta)
    {
        if (delta is not (-1 or 1)) throw new ArgumentException("Nur eine Stelle nach oben oder unten.");
        var s = Load(dir);
        var i = s.Jobs.FindIndex(x => x.Id == id); if (i < 0) return false;
        var serial = s.Jobs[i].PrinterSerial;
        var k = i + delta;
        while (k >= 0 && k < s.Jobs.Count && s.Jobs[k].PrinterSerial != serial) k += delta;
        if (k < 0 || k >= s.Jobs.Count || s.Jobs[k].State == "laeuft" || s.Jobs[i].State == "laeuft") return false;
        (s.Jobs[i], s.Jobs[k]) = (s.Jobs[k], s.Jobs[i]); Save(dir, s);
        return true;
    }

    /// <summary>Nächster wartender Auftrag dieses Druckers oder null.</summary>
    public static Job? Next(string dir, string serial) => Load(dir).Jobs.FirstOrDefault(j => j.PrinterSerial == serial && j.State == "wartet");

    public static bool IsPlateFree(string dir, string serial) => Load(dir).PlateFree.GetValueOrDefault(serial);

    /// <summary>Die Person bestätigt: Platte ist leer und sauber.</summary>
    public static void ConfirmPlateFree(string dir, string serial)
    {
        serial = BambuSerial.Normalize(serial);
        var s = Load(dir); s.PlateFree[serial] = true; Save(dir, s);
    }

    /// <summary>Darf der nächste Auftrag jetzt starten? Null = ja, sonst der Grund in Alltagssprache.</summary>
    public static string? Blocker(string dir, string serial, BambuStatus? status, bool connected)
    {
        if (Next(dir, serial) is null) return "In der Warteschlange wartet kein Auftrag für diesen Drucker.";
        if (Load(dir).Jobs.Any(j => j.PrinterSerial == serial && j.State == "laeuft") && status?.State is not ("FINISH" or "FAILED" or "IDLE")) return "Der Drucker druckt noch einen Auftrag aus der Warteschlange.";
        if (!connected || status is null) return "Erst mit dem Drucker verbinden.";
        if (status.State is "RUNNING" or "PAUSE" or "PREPARE" or "SLICING") return "Der Drucker ist beschäftigt. Warten, bis der Druck fertig ist.";
        if (!IsPlateFree(dir, serial)) return "Erst die Druckplatte abräumen und bestätigen, dass sie frei ist.";
        return null;
    }

    /// <summary>Auftrag als gestartet markieren – die Platte gilt ab jetzt als belegt.</summary>
    public static void MarkStarted(string dir, string id)
    {
        var s = Load(dir);
        var i = s.Jobs.FindIndex(x => x.Id == id); if (i < 0) return;
        s.Jobs[i] = s.Jobs[i] with { State = "laeuft" }; s.PlateFree[s.Jobs[i].PrinterSerial] = false; Save(dir, s);
    }

    /// <summary>Laufender Auftrag dieses Druckers ist zu Ende (fertig, fehlgeschlagen, abgebrochen): aus der Schlange nehmen, Kopie löschen.
    /// Die Platte bleibt belegt, bis die Person sie frei meldet. Rückgabe: der beendete Auftrag oder null.</summary>
    public static Job? Finish(string dir, string serial)
    {
        var s = Load(dir);
        var j = s.Jobs.FirstOrDefault(x => x.PrinterSerial == serial && x.State == "laeuft"); if (j is null) return null;
        s.Jobs.Remove(j); s.PlateFree[serial] = false; Save(dir, s);
        DeleteCopy(dir, j);
        return j;
    }

    /// <summary>Start ging schief (Übertragen fehlgeschlagen): Auftrag wieder auf „wartet“, Platte bleibt wie bestätigt frei.</summary>
    public static void Revert(string dir, string id)
    {
        var s = Load(dir);
        var i = s.Jobs.FindIndex(x => x.Id == id); if (i < 0) return;
        s.Jobs[i] = s.Jobs[i] with { State = "wartet" }; s.PlateFree[s.Jobs[i].PrinterSerial] = true; Save(dir, s);
    }
}
