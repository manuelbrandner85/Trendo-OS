using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace Trendo.Core.Business.Produktfoto;

/// <summary>Lokales KI-Modell zum Freistellen (ONNX). <paramref name="Art"/>: Vorverarbeitung im Startskript (u2net 320 px, ImageNet-Werte; isnet 1024 px, Mittelwert 0,5).</summary>
public sealed record FreistellModell(string Id, string Name, string Datei, string Url, long Bytes, string Md5, string Sha256, string Art, string Lizenz, string Herkunft);

/// <summary>T-0820c: KI-Freisteller über den vorhandenen Modellweg – Trendos KI-Laufzeit „Objekte“ (onnxruntime, numpy, Pillow aus PyPI, MIT/BSD/HPND)
/// und ein ONNX-Modell aus dem offiziellen GitHub-Release, nur mit passender Größe, MD5 (wie im rembg-Quelltext veröffentlicht) und SHA-256 übernommen.
/// Läuft auf dem Prozessor, kein Bild verlässt den PC. kie.ai bleibt nur ein Zusatzweg im Studio „Bild-KI“.</summary>
public static class Freisteller
{
    const string Rel = "https://github.com/danielgatis/rembg/releases/download/v0.0.0/";

    /// <summary>Geprüft am 06.12.2026: Lizenz der Gewichte Apache-2.0 (LICENSE in xuebinqin/U-2-Net und xuebinqin/DIS gelesen), ONNX-Fassung aus rembg (MIT).
    /// SHA-256 aus dem eigenen Download, MD5 stimmt mit rembg/sessions/*.py überein.</summary>
    public static readonly IReadOnlyList<FreistellModell> Modelle =
    [
        new("ki-schnell", "U²-Net klein (schnell, 4,6 MB)", "u2netp.onnx", Rel + "u2netp.onnx", 4_574_861, "8e83ca70e441ab06c318d82300c84806",
            "309c8469258dda742793dce0ebea8e6dd393174f89934733ecc8b14c76f4ddd8", "u2net", "Apache-2.0 (U-2-Net, Qin et al.); ONNX-Datei aus rembg (MIT)", "github.com/danielgatis/rembg, Release v0.0.0"),
        new("ki-genau", "IS-Net (genau, 179 MB)", "isnet-general-use.onnx", Rel + "isnet-general-use.onnx", 178_648_008, "fc16ebd8b0c10d971d3513d564d01e29",
            "60920e99c45464f2ba57bee2ad08c919a52bbf852739e96947fbb4358c0d964a", "isnet", "Apache-2.0 (DIS/IS-Net, Qin et al.); ONNX-Datei aus rembg (MIT)", "github.com/danielgatis/rembg, Release v0.0.0"),
    ];

    public static FreistellModell? Of(string methode) => Modelle.FirstOrDefault(m => m.Id == methode);

    /// <summary>Argumente für das Startskript trendo_freisteller.py (nach dem Repo-Platzhalter).</summary>
    public static IReadOnlyList<string> Args(string model, string art, string bild, string maske) => [model, art, bild, maske];

    /// <summary>Ausgabe des Skripts lesen (letzte Zeile JSON: breite, hoehe, ms).</summary>
    public static (int W, int H, int Ms) Parse(string stdout)
    {
        var line = (stdout ?? "").Trim().Split('\n').LastOrDefault()?.Trim() ?? "";
        JsonNode? j;
        try { j = JsonNode.Parse(line); } catch (System.Text.Json.JsonException) { j = null; }
        if (j is not JsonObject) throw new FormatException("Der Freisteller hat keine lesbare Antwort gegeben: " + (line.Length > 120 ? line[..120] + " …" : line));
        return (j["breite"]?.GetValue<int>() ?? 0, j["hoehe"]?.GetValue<int>() ?? 0, j["ms"]?.GetValue<int>() ?? 0);
    }

    /// <summary>Stimmt die Datei (Größe, MD5, SHA-256)?</summary>
    public static bool Passt(string file, FreistellModell m)
    {
        if (!File.Exists(file) || new FileInfo(file).Length != m.Bytes) return false;
        using var s = File.OpenRead(file);
        var sha = Convert.ToHexStringLower(SHA256.HashData(s)); s.Position = 0;
        var md5 = Convert.ToHexStringLower(MD5.HashData(s));
        return sha == m.Sha256 && md5 == m.Md5;
    }

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (long Laenge, DateTime Zeit, bool Ok)> Geprueft = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Wie oft wirklich gerechnet wurde (für Tests: der Cache spart das zweite Mal).</summary>
    public static int Pruefungen => _pruefungen;
    static int _pruefungen;

    /// <summary>T-0820k (K8): Laufzeit-Prüfung vor jeder Nutzung – Größe und SHA-256 der Modelldatei. Das Ergebnis gilt, solange Größe und Änderungszeit
    /// gleich bleiben (Cache je Dateistempel); wird die Datei ersetzt oder verändert, wird neu gerechnet.</summary>
    public static bool ModellGeprueft(string file, FreistellModell m)
    {
        FileInfo fi;
        try { fi = new FileInfo(file); if (!fi.Exists) return false; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return false; }
        var key = fi.FullName + "|" + m.Sha256;
        if (Geprueft.TryGetValue(key, out var c) && c.Laenge == fi.Length && c.Zeit == fi.LastWriteTimeUtc) return c.Ok;
        bool ok;
        try
        {
            Interlocked.Increment(ref _pruefungen);
            if (fi.Length != m.Bytes) ok = false;
            else { using var s = File.OpenRead(fi.FullName); ok = Convert.ToHexStringLower(SHA256.HashData(s)) == m.Sha256; }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; } // gerade gesperrt: nicht zwischenspeichern
        Geprueft[key] = (fi.Length, fi.LastWriteTimeUtc, ok);
        return ok;
    }

    /// <summary>Modell laden: erst in „.part“, dann Größe, MD5 und SHA-256 prüfen; nur bei Übereinstimmung übernommen, sonst verworfen.</summary>
    public static async Task<(bool Ok, string Message)> LadenAsync(Func<string, Task<Stream>> fetch, string dir, FreistellModell m, CancellationToken ct = default)
    {
        Directory.CreateDirectory(dir);
        var tmp = Path.Combine(dir, m.Datei + ".part");
        try
        {
            await using (var s = await fetch(m.Url)) await using (var f = File.Create(tmp)) await s.CopyToAsync(f, ct);
            if (!Passt(tmp, m)) { File.Delete(tmp); return (false, $"Download von {m.Name} verworfen: Prüfsumme oder Größe stimmt nicht."); }
            SafeFile.Move(tmp, Path.Combine(dir, m.Datei));
            return (true, $"{m.Name} geladen ({m.Lizenz}).");
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            try { File.Delete(tmp); } catch (IOException) { }
            return (false, "Download fehlgeschlagen: " + e.Message);
        }
    }
}
