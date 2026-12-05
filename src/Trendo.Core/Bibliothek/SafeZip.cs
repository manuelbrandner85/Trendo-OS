using System.IO.Compression;

namespace Trendo.Core.Bibliothek;

/// <summary>T-0819 (M7): ZIP-Pakete aus dem Internet sicher entpacken – nur innerhalb des Zielordners (kein „..\“), mit Obergrenzen für die
/// tatsächlich entpackten Bytes je Datei und insgesamt (die Größenangabe im Zip-Kopf kann lügen) und für die Anzahl der Dateien.</summary>
public static class SafeZip
{
    public const long MaxTotalBytes = 500L * 1024 * 1024, MaxFileBytes = 200L * 1024 * 1024;
    public const int MaxEntries = 10_000;

    /// <param name="flat">true = nur Dateinamen, ohne Unterordner aus dem Paket.</param>
    /// <returns>Anzahl entpackter Dateien.</returns>
    public static int ExtractAll(string zipFile, string dir, bool flat = false, long maxTotal = MaxTotalBytes, long maxFile = MaxFileBytes)
    {
        var root = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        Directory.CreateDirectory(root);
        long total = 0; var n = 0;
        using var z = ZipFile.OpenRead(zipFile);
        foreach (var e in z.Entries.Where(e => e.Name.Length > 0))
        {
            if (++n > MaxEntries) throw new InvalidDataException($"Das Paket enthält mehr als {MaxEntries:N0} Dateien – Trendo entpackt es nicht.");
            var target = Path.GetFullPath(Path.Combine(root, flat ? e.Name : e.FullName));
            if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) continue; // Pfad zeigt aus dem Ordner heraus: auslassen
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            var tmp = target + ".entpacken";
            try
            {
                using (var src = e.Open())
                using (var dst = File.Create(tmp))
                {
                    var buf = new byte[81920]; long file = 0; int r;
                    while ((r = src.Read(buf, 0, buf.Length)) > 0)
                    {
                        file += r; total += r;
                        if (file > maxFile) throw new InvalidDataException($"Eine Datei im Paket ist entpackt größer als {maxFile / 1048576} MB – Trendo bricht ab.");
                        if (total > maxTotal) throw new InvalidDataException($"Das Paket ist entpackt größer als {maxTotal / 1048576} MB – Trendo bricht ab.");
                        dst.Write(buf, 0, r);
                    }
                }
                File.Move(tmp, target, true);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
        return n;
    }
}
