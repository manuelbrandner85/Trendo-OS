using System.Text.Json;

namespace Trendo.Core.Print3D;

/// <summary>T-0819 Punkt 7 und 12: Druckverlauf dauerhaft im Datenordner (3d-druck/druckverlauf.json): was wann auf welchem Drucker lief,
/// mit Dauer, Gramm und Kosten. Daraus kommen auch die Betriebsstunden für die Wartungserinnerung.</summary>
public sealed record PrintJob(string Id, DateTimeOffset Start, string PrinterSerial, string PrinterName, string File, int Seconds, double Grams, double Euro, string Result)
{
    /// <summary>Ergebnis in Alltagswörtern.</summary>
    public string ResultText => Result switch { "fertig" => "Fertig", "fehler" => "Fehlgeschlagen", "abgebrochen" => "Abgebrochen", _ => "Gestartet" };
}

public static class PrintHistory
{
    public static string FileOf(string dir) => Path.Combine(dir, "druckverlauf.json");

    public static List<PrintJob> Load(string dir)
    {
        try { return File.Exists(FileOf(dir)) ? JsonSerializer.Deserialize<List<PrintJob>>(File.ReadAllText(FileOf(dir))) ?? [] : []; }
        catch (JsonException) { return []; }
    }

    static void Save(string dir, List<PrintJob> list) { Directory.CreateDirectory(dir); AtomicFile.WriteAllText(FileOf(dir), JsonSerializer.Serialize(list.TakeLast(500).ToList())); }

    public static PrintJob Add(string dir, PrintJob job) { var l = Load(dir); l.Add(job); Save(dir, l); return job; }

    /// <summary>Letzten laufenden Druck dieses Druckers abschließen (fertig, fehler, abgebrochen). false, wenn keiner offen war.</summary>
    public static bool Finish(string dir, string serial, string result)
    {
        var l = Load(dir);
        var i = l.FindLastIndex(j => j.PrinterSerial == serial && j.Result == "gestartet");
        if (i < 0) return false;
        l[i] = l[i] with { Result = result }; Save(dir, l); return true;
    }

    /// <summary>Druckstunden eines Druckers aus dem Verlauf (fertige und gestartete Drucke nach ihrer geplanten Dauer).</summary>
    public static double Hours(IEnumerable<PrintJob> jobs, string serial) => jobs.Where(j => j.PrinterSerial == serial && j.Result is "fertig" or "gestartet").Sum(j => j.Seconds) / 3600.0;
}

/// <summary>T-0819 Punkt 12: Wartung nach Betriebsstunden – Richtwerte aus den Wartungsanleitungen der Hersteller (gerundet), je Aufgabe der zuletzt erledigte Stand.</summary>
public static class PrintMaintenance
{
    public sealed record MaintTask(string Id, string Title, double EveryHours, string How);
    public static readonly MaintTask[] Tasks =
    [
        new("platte", "Druckplatte reinigen", 20, "Platte abnehmen, mit warmem Wasser und Spülmittel waschen, gut trocknen. Nicht mit den Fingern auf die Druckfläche fassen."),
        new("stangen", "Führungen säubern und schmieren", 200, "Staub von Stangen und Schienen wischen, dünn das mitgelieferte Fett auftragen."),
        new("duese", "Düse prüfen", 300, "Düse auf Ablagerungen prüfen; bei Fäden oder schwachem Fluss einen Reinigungs-Durchlauf oder eine neue Düse."),
        new("riemen", "Riemen prüfen", 500, "Riemenspannung prüfen; Riemen dürfen nicht durchhängen."),
    ];

    public static string FileOf(string dir) => Path.Combine(dir, "wartung.json");

    /// <summary>Druckstunden, bei denen die Aufgabe zuletzt erledigt wurde – je Drucker und Aufgabe.</summary>
    public static Dictionary<string, double> Load(string dir)
    {
        try { return File.Exists(FileOf(dir)) ? JsonSerializer.Deserialize<Dictionary<string, double>>(File.ReadAllText(FileOf(dir))) ?? [] : []; }
        catch (JsonException) { return []; }
    }

    public static void Done(string dir, string serial, string taskId, double atHours)
    {
        var d = Load(dir); d[serial + "|" + taskId] = atHours;
        Directory.CreateDirectory(dir); AtomicFile.WriteAllText(FileOf(dir), JsonSerializer.Serialize(d));
    }

    /// <summary>Fällige Aufgaben: seit der letzten Erledigung mindestens so viele Druckstunden wie das Intervall.</summary>
    public static IReadOnlyList<(MaintTask Task, double Since)> Due(string dir, string serial, double hoursNow)
    {
        var d = Load(dir);
        return [.. Tasks.Select(t => (t, Since: hoursNow - d.GetValueOrDefault(serial + "|" + t.Id))).Where(x => x.Since >= x.t.EveryHours)];
    }
}

/// <summary>T-0819: Einstellungen des 3D-Druck-Studios (Stufe, Druckermodell, Qualität, Material, Stützen, Spulenpreis) – in 3d-druck/einstellungen.json.</summary>
public sealed record PrintPrefs
{
    public bool Pro { get; init; }
    public string Model { get; init; } = "";
    public PrintQuality Quality { get; init; } = PrintQuality.Standard;
    public string Material { get; init; } = "pla";
    public bool Supports { get; init; }
    public double EuroPerKg { get; init; } = 20;
    public bool WizardDone { get; init; }

    public static string FileOf(string dir) => Path.Combine(dir, "einstellungen.json");
    public static PrintPrefs Load(string dir)
    {
        try { return File.Exists(FileOf(dir)) ? JsonSerializer.Deserialize<PrintPrefs>(File.ReadAllText(FileOf(dir))) ?? new() : new(); }
        catch (JsonException) { return new(); }
    }
    public void Save(string dir) { Directory.CreateDirectory(dir); AtomicFile.WriteAllText(FileOf(dir), JsonSerializer.Serialize(this)); }

    /// <summary>Druckqualität als Schätz-Einstellung für die eigene Vorschau (Schichthöhe, Wände, Füllung).</summary>
    public static (double Layer, int Walls, int Infill) Estimate(PrintQuality q) => q switch
    {
        PrintQuality.Schnell => (0.28, 2, 15), PrintQuality.Fein => (0.12, 2, 15), PrintQuality.Stabil => (0.2, 4, 40), _ => (0.2, 2, 15),
    };

    public static string Label(PrintQuality q) => q switch
    {
        PrintQuality.Schnell => "Schnell – gröber, deutlich kürzer",
        PrintQuality.Fein => "Fein – glatte Oberfläche, dauert länger",
        PrintQuality.Stabil => "Stabil – dickere Wände, mehr Füllung",
        _ => "Standard – gut für fast alles",
    };
}
