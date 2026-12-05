using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Trendo.Core.Print3D;

/// <summary>T-0819 Kalibrierung: geführte Abläufe am Drucker und Kalibrier-Testdrucke.
/// <para>Am Drucker nur der offen dokumentierte LAN-Befehl <c>print.calibration</c> (OpenBambuAPI, mqtt.md): Feld „option“ als Bitmaske –
/// 1 = Lidar, 2 = Bett vermessen, 4 = Vibration ausgleichen, 8 = Motorgeräusch ausgleichen. Weitere Kalibrierbefehle (Fluss, Pressure Advance) sind nicht
/// offen dokumentiert; Fluss und Vibration gibt es zusätzlich als Prüfungen vor einem Druck (Felder im Druckauftrag, siehe <see cref="PrintStartChecks"/>).</para>
/// <para>Testdrucke sind eigene, hier erzeugte Modelle und laufen über den normalen Weg „Für den Drucker vorbereiten“. Ergebnisse trägt die Person ein,
/// Trendo speichert sie als Notiz in 3d-druck/kalibrierung.json.</para></summary>
public static class BambuCalibration
{
    public const int Lidar = 1, BedLevel = 2, Vibration = 4, MotorNoise = 8;

    /// <summary>MQTT-Nachricht zum Starten der Kalibrierung.</summary>
    public static string Command(int option, string seq) => option is < 1 or > 15 ? throw new ArgumentException("Unbekannte Kalibrierung.")
        : new JsonObject { ["print"] = new JsonObject { ["sequence_id"] = seq, ["command"] = "calibration", ["option"] = option } }.ToJsonString();

    /// <summary>Ein geführter Ablauf am Drucker: was er tut, was vorher zu tun ist.</summary>
    public sealed record Routine(string Id, int Option, string Title, string What, string Before);

    static bool IsX1(string model) => model.StartsWith("X1", StringComparison.OrdinalIgnoreCase);
    static bool IsA1(string model) => model.StartsWith("A1", StringComparison.OrdinalIgnoreCase);

    /// <summary>Abläufe, die das Druckermodell laut Bambu-Menü kann: Bett und Vibration alle; Lidar nur X1 (hat einen Lidar-Sensor); Motorgeräusch nur A1-Reihe.</summary>
    public static IReadOnlyList<Routine> For(string model)
    {
        const string empty = "Druckplatte leer und eingelegt, Druckkopf frei, kein Druck läuft.";
        var list = new List<Routine>
        {
            new("bett", BedLevel, "Bett vermessen", "Der Drucker tastet die Druckplatte an vielen Punkten ab und merkt sich Unebenheiten. Danach haftet die erste Schicht überall gleich gut.", empty),
            new("vibration", Vibration, "Vibration ausgleichen", "Der Drucker rüttelt kurz kräftig in beide Richtungen und misst, wie er schwingt. Danach druckt er schnelle Bewegungen ohne Wellen an den Kanten.", empty + " Der Drucker steht fest und wackelt nicht."),
        };
        if (IsX1(model)) list.Add(new("lidar", Lidar, "Lidar abgleichen", "Der Lidar-Sensor misst eine Prüffläche. Danach erkennt der Drucker die erste Schicht und Fehler zuverlässiger.", empty));
        if (IsA1(model)) list.Add(new("motor", MotorNoise, "Motorgeräusch ausgleichen", "Der Drucker misst seine Motoren und stellt sie leiser ein.", empty));
        return list;
    }

    // ───────────── Testdrucke ─────────────

    /// <summary>Kalibrier-Testdruck: Name, Erklärung, Modell.</summary>
    public sealed record TestPrint(string Id, string Title, string What, string HowToRead);

    public static readonly TestPrint[] TestPrints =
    [
        new("masswuerfel", "Maßwürfel 20 mm", "Ein Würfel mit genau 20 mm Kantenlänge. Er zeigt, ob der Drucker maßhaltig druckt.", "Nach dem Druck mit einem Messschieber Breite (X), Tiefe (Y) und Höhe (Z) messen und eintragen. Trendo rechnet die Abweichung aus."),
        new("spalttest", "Spalt-Test", "Fünf Stifte in fünf Rahmen mit Spalt 0,1 bis 0,5 mm (von links nach rechts). Er zeigt, wie eng bewegliche Teile sein dürfen.", "Nach dem Druck jeden Stift drücken. Eintragen, ab welchem Spalt sich der Stift frei bewegt."),
        new("temperaturturm", "Temperaturturm", "Ein Turm aus Stufen mit Brücke; jede Stufe druckt mit einer anderen Düsentemperatur (unten am heißesten, je Stufe 5 °C kühler).", "Die Stufe mit sauberer Brücke, wenig Fäden und glatter Wand ist die beste Temperatur. Die Werte stehen in der Notiz je Stufe."),
    ];

    /// <summary>Spalte des Spalt-Tests in mm.</summary>
    public static readonly double[] Gaps = [0.1, 0.2, 0.3, 0.4, 0.5];

    /// <summary>Höhe einer Turm-Stufe in mm.</summary>
    public const double TowerStep = 8;

    /// <summary>Temperaturen des Turms (unten nach oben) je Material, 5 °C Schritte, innerhalb der üblichen Bereiche der Hersteller.</summary>
    public static IReadOnlyList<int> TowerTemps(string material) => material switch
    {
        "petg" => [255, 250, 245, 240, 235, 230],
        "abs" or "asa" => [270, 265, 260, 255, 250, 245],
        "tpu" => [240, 235, 230, 225, 220],
        _ => [230, 225, 220, 215, 210, 205, 200],
    };

    /// <summary>Modell eines Testdrucks in Millimetern (liegt auf z = 0).</summary>
    public static Mesh Model(string id, string material = "pla")
    {
        var m = new Mesh();
        switch (id)
        {
            case "masswuerfel":
                Mesh3D.AddBox(m, 0, 20, 0, 20, 0, 20);
                break;
            case "spalttest":
                // je Spalt ein Rahmen 12 × 12 mm (Wand 2 mm) mit einem freien Stift in der Mitte; alles 5 mm hoch, getrennte Teile
                const double frame = 12, wall = 2, h = 5;
                for (var i = 0; i < Gaps.Length; i++)
                {
                    double x0 = i * (frame + 3), g = Gaps[i];
                    Mesh3D.AddBox(m, x0, x0 + frame, 0, wall, 0, h); Mesh3D.AddBox(m, x0, x0 + frame, frame - wall, frame, 0, h);
                    Mesh3D.AddBox(m, x0, x0 + wall, wall, frame - wall, 0, h); Mesh3D.AddBox(m, x0 + frame - wall, x0 + frame, wall, frame - wall, 0, h);
                    Mesh3D.AddBox(m, x0 + wall + g, x0 + frame - wall - g, wall + g, frame - wall - g, 0, h);
                }
                Mesh3D.AddBox(m, 0, Gaps.Length * (frame + 3) - 3, -6, -2, 0, 1); // Leiste davor: links = 0,1 mm
                break;
            case "temperaturturm":
                // je Stufe: Sockel 30 × 10 × 1, zwei Pfeiler, Brücke darüber (Brückenlänge 20 mm)
                var n = TowerTemps(material).Count;
                for (var i = 0; i < n; i++)
                {
                    var z = i * TowerStep;
                    Mesh3D.AddBox(m, 0, 30, 0, 10, z, z + 1);
                    Mesh3D.AddBox(m, 0, 5, 0, 10, z + 1, z + TowerStep - 1); Mesh3D.AddBox(m, 25, 30, 0, 10, z + 1, z + TowerStep - 1);
                    Mesh3D.AddBox(m, 0, 30, 0, 10, z + TowerStep - 1, z + TowerStep);
                }
                break;
            default: throw new ArgumentException("Unbekannter Testdruck.");
        }
        return m;
    }

    /// <summary>Maßwürfel auswerten: Abweichung je Achse in Prozent (positiv = zu groß) und ein Satz zum Ergebnis.</summary>
    public static (double X, double Y, double Z, string Text) CubeResult(double x, double y, double z)
    {
        if (new[] { x, y, z }.Any(v => v is < 10 or > 30 || double.IsNaN(v))) throw new ArgumentException("Bitte die gemessenen Maße in Millimetern eintragen (etwa 19,5 bis 20,5).");
        double D(double v) => Math.Round((v - 20) / 20 * 100, 2);
        var (dx, dy, dz) = (D(x), D(y), D(z));
        var worst = new[] { dx, dy, dz }.Select(Math.Abs).Max();
        var text = worst <= 0.5 ? "Maßhaltig – Abweichung höchstens 0,5 %."
            : $"Abweichung bis {worst.ToString("0.##", CultureInfo.GetCultureInfo("de-DE"))} %. Für passgenaue Teile das Modell entsprechend größer oder kleiner skalieren"
              + (Math.Abs(dz) > 0.5 && Math.Max(Math.Abs(dx), Math.Abs(dy)) <= 0.5 ? " – nur die Höhe weicht ab: meist erste Schicht zu dick oder zu dünn (Bett vermessen)." : ".");
        return (dx, dy, dz, text);
    }

    /// <summary>Druckdatei des Temperaturturms nachbearbeiten: bei jeder Stufe die Düsentemperatur setzen (M104). Die Schichtwechsel erkennt Trendo an der
    /// Höhenangabe, die Bambu Studio und OrcaSlicer in die Datei schreiben („; Z_HEIGHT:“). Die Prüfsumme (plate_1.gcode.md5) wird neu berechnet.
    /// Rückgabe: Anzahl gesetzter Temperaturen. Wirft, wenn die Datei keine Höhenangaben hat (dann wäre der Turm wertlos).</summary>
    public static int ApplyTowerTemperatures(string gcode3mf, IReadOnlyList<int> temps, double step = TowerStep)
    {
        if (temps.Count == 0 || temps.Any(t => t is < 150 or > 300)) throw new ArgumentException("Temperaturen 150 bis 300 °C.");
        var tmp = gcode3mf + ".turm-tmp";
        File.Copy(gcode3mf, tmp, true);
        try
        {
            int set;
            using (var zip = ZipFile.Open(tmp, ZipArchiveMode.Update))
            {
                var entry = zip.GetEntry("Metadata/plate_1.gcode") ?? throw new InvalidDataException("In der Druckdatei fehlt der Druckablauf (plate_1.gcode).");
                string text; using (var r = new StreamReader(entry.Open(), Encoding.UTF8)) text = r.ReadToEnd();
                (text, set) = InsertTemps(text, temps, step);
                if (set == 0) throw new InvalidDataException("In der Druckdatei stehen keine Schichthöhen – der Temperaturturm lässt sich so nicht einstellen.");
                entry.Delete();
                var bytes = new UTF8Encoding(false).GetBytes(text);
                using (var w = zip.CreateEntry("Metadata/plate_1.gcode", CompressionLevel.Optimal).Open()) w.Write(bytes);
                if (zip.GetEntry("Metadata/plate_1.gcode.md5") is { } md5)
                {
                    md5.Delete();
                    using var w = new StreamWriter(zip.CreateEntry("Metadata/plate_1.gcode.md5").Open(), new UTF8Encoding(false));
                    w.Write(Convert.ToHexString(MD5.HashData(bytes)));
                }
            }
            File.Move(tmp, gcode3mf, true);
            return set;
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }

    /// <summary>Kern der Nachbearbeitung (öffentlich für Tests): nach jeder „; Z_HEIGHT: z“-Zeile, ab der eine neue Stufe beginnt, „M104 S…“ einfügen.
    /// Stufe 0 bleibt bei der Temperatur des Slicers für die erste Schicht und wird ab Schicht 2 gesetzt.</summary>
    public static (string Text, int Set) InsertTemps(string gcode, IReadOnlyList<int> temps, double step)
    {
        var sb = new StringBuilder(gcode.Length + temps.Count * 40);
        var current = -1; var set = 0; var layers = 0;
        foreach (var line in gcode.Split('\n'))
        {
            sb.Append(line).Append('\n');
            var t = line.TrimEnd('\r');
            if (!t.StartsWith("; Z_HEIGHT:", StringComparison.Ordinal) || !double.TryParse(t[11..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var z)) continue;
            layers++;
            if (layers < 2) continue; // erste Schicht: Temperatur des Slicers (Haftung)
            var stage = Math.Min(temps.Count - 1, (int)Math.Floor((z - 1e-6) / step));
            if (stage == current || stage < 0) continue;
            current = stage; set++;
            sb.Append(CultureInfo.InvariantCulture, $"M104 S{temps[stage]} ; Trendo Temperaturturm Stufe {stage + 1}\n");
        }
        if (sb.Length > 0 && !gcode.EndsWith('\n')) sb.Length--;
        return (sb.ToString(), set);
    }

    // ───────────── Notizen ─────────────

    public sealed record Note(string Id, DateTimeOffset At, string PrinterSerial, string PrinterName, string Kind, string Result, string Remark);

    public static string FileOf(string dir) => Path.Combine(dir, "kalibrierung.json");

    public static List<Note> Load(string dir)
    {
        try { return File.Exists(FileOf(dir)) ? JsonSerializer.Deserialize<List<Note>>(File.ReadAllText(FileOf(dir))) ?? [] : []; }
        catch (JsonException) { return []; }
    }

    public static Note Add(string dir, string serial, string printerName, string kind, string result, string remark)
    {
        if (result.Length > 2000 || remark.Length > 2000) throw new ArgumentException("Die Notiz ist zu lang (höchstens 2000 Zeichen).");
        var n = new Note(Guid.NewGuid().ToString("N")[..8], DateTimeOffset.Now, serial, printerName, kind, result.Trim(), remark.Trim());
        var l = Load(dir); l.Add(n);
        Directory.CreateDirectory(dir); AtomicFile.WriteAllText(FileOf(dir), JsonSerializer.Serialize(l.TakeLast(300).ToList()));
        return n;
    }
}
