using System.Text.Json.Nodes;

namespace Trendo.Core.Print3D;

/// <summary>T-0819: Ein Modell mit dem installierten Slicer (Bambu Studio oder OrcaSlicer, getrenntes Programm) für den Drucker vorbereiten.
/// Erfolg zählt nur, wenn die .gcode.3mf wirklich Metadata/plate_1.gcode enthält – nicht allein der Exitcode (der Slicer kann Hilfsprozesse offen halten).</summary>
public static class BambuSlice
{
    public sealed record SliceRequest(string Model, string Out3mf, string PrinterModel, PrintQuality Quality, string Material, bool Supports, int? Infill = null, bool AutoOrient = true);
    public sealed record SliceOutcome(bool Ok, string Message, SliceInfo? Info, BambuProfiles.Choice? Profiles);

    /// <summary>Höchstdauer eines Laufs. Ein kleiner Würfel braucht wenige Sekunden, große Modelle einige Minuten.</summary>
    public static readonly TimeSpan Limit = TimeSpan.FromMinutes(15);

    public static async Task<SliceOutcome> RunAsync(string slicerExe, SliceRequest r, string workDir, CancellationToken ct, Action<string>? onLine = null)
    {
        if (!File.Exists(slicerExe)) return new(false, "Das Vorbereitungs-Programm (Bambu Studio) wurde nicht gefunden.", null, null);
        if (!File.Exists(r.Model)) return new(false, $"Die Datei „{Path.GetFileName(r.Model)}“ gibt es nicht mehr.", null, null);
        if (BambuProfiles.Root(slicerExe) is not { } root) return new(false, "Im Ordner des Vorbereitungs-Programms fehlen die Drucker-Vorlagen (resources/profiles/BBL). Bitte das Programm neu einrichten.", null, null);
        // „;“ trennt in --load-settings die Dateien: dann einen Arbeitsordner ohne „;“ nehmen
        if (workDir.Contains(';')) workDir = Path.Combine(Path.GetTempPath(), "trendo-vorbereiten");
        if (workDir.Contains(';')) return new(false, "Der Arbeitsordner enthält ein „;“ – das kann Bambu Studio nicht lesen. Bitte den Trendo-Datenordner ohne „;“ wählen.", null, null);
        Directory.CreateDirectory(workDir);
        BambuProfiles.Choice choice; BambuProfiles.ProfileFiles files;
        try
        {
            choice = await Task.Run(() => BambuProfiles.Pick(root, r.PrinterModel, r.Quality, r.Material), ct).ConfigureAwait(false);
            files = BambuProfiles.Write(root, choice, workDir, r.Quality, r.Supports, r.Infill);
        }
        catch (InvalidOperationException e) { return new(false, e.Message, null, null); }
        // Der Slicer schreibt result.json in seinen Arbeitsordner; die Modelldatei als Kopie mit einfachem Namen, damit Sonderzeichen im Pfad nichts stören
        var model = Path.Combine(workDir, "modell" + Path.GetExtension(r.Model).ToLowerInvariant());
        File.Copy(r.Model, model, overwrite: true);
        var tmpOut = Path.Combine(workDir, "ergebnis.gcode.3mf");
        if (File.Exists(tmpOut)) File.Delete(tmpOut);
        var resultJson = Path.Combine(workDir, "result.json");
        if (File.Exists(resultJson)) File.Delete(resultJson);
        var args = BambuStudioCli.SliceArgs(model, tmpOut, files.Machine, files.Process, files.Filament, r.AutoOrient);
        var run = await Cli.RunStreamAsync(slicerExe, args, workDir, onLine, ct, (int)Limit.TotalMilliseconds).ConfigureAwait(false);
        if (run.Exit == Cli.Cancelled) return new(false, "Vorbereiten abgebrochen.", null, choice);
        if (run.Exit == -2) return new(false, $"Das Vorbereiten dauerte länger als {Limit.TotalMinutes:0} Minuten und wurde beendet. Das Modell ist vielleicht sehr groß – „In Bambu Studio öffnen“ geht immer.", null, choice);
        var reason = ResultText(resultJson);
        if (!File.Exists(tmpOut)) return new(false, "Bambu Studio hat keine Druckdatei erzeugt" + (reason is null ? "" : ": " + reason) + ".", null, choice);
        SliceInfo info;
        try { info = SliceInfo.Read(tmpOut); }
        catch (Exception e) when (e is InvalidDataException or IOException or System.Xml.XmlException) { return new(false, "Die erzeugte Druckdatei ist beschädigt: " + e.Message, null, choice); }
        if (!info.HasGcode) return new(false, "Die Druckdatei enthält keine Druckbahnen" + (reason is null ? "" : ": " + reason) + ".", info, choice);
        if (info.Outside) return new(false, "Das Modell passt nicht auf die Druckplatte dieses Druckers – bitte verkleinern oder drehen.", info, choice);
        File.Move(tmpOut, r.Out3mf, overwrite: true);
        return new(true, "Druckfertig.", info, choice);
    }

    /// <summary>Fehlertext aus result.json des Slicers (null bei Erfolg oder ohne Datei).</summary>
    public static string? ResultText(string resultJson)
    {
        try
        {
            if (!File.Exists(resultJson) || JsonNode.Parse(File.ReadAllText(resultJson)) is not JsonObject o) return null;
            var code = o["return_code"]?.GetValue<int>() ?? 0;
            return code == 0 ? null : (o["error_string"]?.GetValue<string>() ?? $"Fehler {code}");
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or IOException or InvalidOperationException or FormatException) { return null; }
    }
}
