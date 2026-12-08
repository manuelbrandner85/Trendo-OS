using PdfSharp.Fonts;

namespace Trendo.Core.Sys;

public static partial class PdfTools
{
    /// <summary>Schriften für PDFsharp einrichten (auch für andere PDF-Ersteller wie den Brief).</summary>
    public static void EnsureFonts() => Fonts.Ensure();

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, HashSet<int>?> Zeichen = new();
    /// <summary>T-0825i: Kann die Schrift, die PDFsharp für diese Familie nimmt, das Zeichen zeichnen? Unbekannte Schriftdateien gelten als vollständig.</summary>
    public static bool HatZeichen(string familie, int zeichen)
    {
        var l = Zeichen.GetOrAdd(familie, f =>
        {
            EnsureFonts(); try { return GlobalFontSettings.FontResolver is { } r && r.ResolveTypeface(f, false, false) is { } i && r.GetFont(i.FaceName) is { } b ? Cmap(b) : null; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentOutOfRangeException or InvalidOperationException) { return null; }
        });
        return l is null || l.Contains(zeichen);
    }
    /// <summary>Zeichenliste einer TrueType-Datei: Format 12, sonst Format 4.</summary>
    static HashSet<int>? Cmap(byte[] b)
    {
        int W(int o) => System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(o, 2)); int L(int o) => System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(o, 4));
        var c = Enumerable.Range(0, W(4)).Select(i => 12 + 16 * i).Where(o => b.AsSpan(o, 4).SequenceEqual("cmap"u8)).Select(o => L(o + 8)).FirstOrDefault(); if (c == 0) return null;
        var t = Enumerable.Range(0, W(c + 2)).Select(i => c + 4 + 8 * i).Where(o => W(o) is 0 or 3).Select(o => c + L(o + 4)).Where(o => W(o) is 4 or 12).OrderByDescending(W).FirstOrDefault(); if (t == 0) return null; var r = new HashSet<int>();
        if (W(t) == 12) { for (var g = 0; g < L(t + 12); g++) { var o = t + 16 + 12 * g; for (var z = L(o); z <= Math.Min(L(o + 4), 0x10FFFF); z++) if (L(o + 8) + z - L(o) != 0) r.Add(z); } return r; }
        var n = W(t + 6); for (var s = 0; s < n; s += 2) { int ende = W(t + 14 + s), von = W(t + 16 + n + s), um = W(t + 16 + 2 * n + s), ab = t + 16 + 3 * n + s, weg = W(ab); for (var z = von; z <= ende && z < 0xFFFF; z++) if ((weg == 0 ? (z + um) & 0xFFFF : W(ab + weg + 2 * (z - von))) != 0) r.Add(z); } return r;
    }

    /// <summary>PDFsharp braucht Schriften für Formularfelder: unter Windows die Systemschriften, unter Linux (USB/Pi) DejaVu oder Liberation aus /usr/share/fonts.</summary>
    internal static class Fonts
    {
        static readonly object Gate = new();
        public static void Ensure()
        {
            lock (Gate)
            {
                if (GlobalFontSettings.FontResolver is not null) return;
                if (OperatingSystem.IsWindows()) { GlobalFontSettings.UseWindowsFontsUnderWindows = true; GlobalFontSettings.FontResolver = new WindowsFonts(); }
                else GlobalFontSettings.FontResolver = new LinuxFonts();
            }
        }
    }

    /// <summary>Windows-Schriften direkt aus den Schriftdateien (Wunsch 03.11.2026: Brief-Designs mit Calibri, Georgia, Segoe UI …).
    /// PDFsharp selbst kennt unter Windows nur wenige Familien. Unbekannte Familien: Datei nach dem Namen suchen, sonst Arial – nie „keine Schrift“.</summary>
    sealed class WindowsFonts : IFontResolver
    {
        // Familie → Dateien (normal, fett, kursiv, fett-kursiv)
        static readonly Dictionary<string, string[]> Files = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Arial"] = ["arial", "arialbd", "ariali", "arialbi"], ["Calibri"] = ["calibri", "calibrib", "calibrii", "calibriz"],
            ["Candara"] = ["candara", "candarab", "candarai", "candaraz"], ["Constantia"] = ["constan", "constanb", "constani", "constanz"],
            ["Corbel"] = ["corbel", "corbelb", "corbeli", "corbelz"], ["Segoe UI"] = ["segoeui", "segoeuib", "segoeuii", "segoeuiz"],
            ["Georgia"] = ["georgia", "georgiab", "georgiai", "georgiaz"], ["Garamond"] = ["gara", "garabd", "garait", "garabd"],
            ["Verdana"] = ["verdana", "verdanab", "verdanai", "verdanaz"], ["Trebuchet MS"] = ["trebuc", "trebucbd", "trebucit", "trebucbi"],
            ["Tahoma"] = ["tahoma", "tahomabd", "tahoma", "tahomabd"], ["Cambria"] = ["cambria", "cambriab", "cambriai", "cambriaz"],
            ["Courier New"] = ["cour", "courbd", "couri", "courbi"], ["Times New Roman"] = ["times", "timesbd", "timesi", "timesbi"],
            ["Consolas"] = ["consola", "consolab", "consolai", "consolaz"], ["Comic Sans MS"] = ["comic", "comicbd", "comici", "comicz"],
            ["Impact"] = ["impact", "impact", "impact", "impact"], ["Lucida Console"] = ["lucon", "lucon", "lucon", "lucon"],
            ["Segoe Print"] = ["segoepr", "segoeprb", "segoepr", "segoeprb"], ["Segoe Script"] = ["segoesc", "segoescb", "segoesc", "segoescb"],
            ["Sitka"] = ["sitka", "sitkab", "sitkai", "sitkaz"], ["Bahnschrift"] = ["bahnschrift", "bahnschrift", "bahnschrift", "bahnschrift"],
        };
        static IEnumerable<string> Dirs() => [Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Fonts")];
        static string? Find(string stem) => Dirs().Select(d => Path.Combine(d, stem + ".ttf")).FirstOrDefault(File.Exists);

        public FontResolverInfo? ResolveTypeface(string familyName, bool bold, bool italic)
        {
            var want = (bold ? 1 : 0) + (italic ? 2 : 0);
            if (Files.TryGetValue(familyName.Trim(), out var f))
            {
                if (Find(f[want]) is not null) return new FontResolverInfo(f[want]);
                if (Find(f[0]) is not null) return new FontResolverInfo(f[0], bold, italic); // Schnitt fehlt: nachbilden
            }
            // unbekannte Familie: Datei mit dem Namen (ohne Leerzeichen) – sonst Arial
            var stem = new string(familyName.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
            if (stem.Length > 0 && Find(stem) is not null) return new FontResolverInfo(stem, bold, italic);
            var arial = Files["Arial"];
            if (Find(arial[want]) is not null) return new FontResolverInfo(arial[want]);
            return Find(arial[0]) is not null ? new FontResolverInfo(arial[0], bold, italic) : null;
        }
        public byte[]? GetFont(string faceName) => Find(faceName) is { } file ? File.ReadAllBytes(file) : null;
    }

    sealed class LinuxFonts : IFontResolver
    {
        static readonly string[] Candidates = ["/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf", "/usr/share/fonts/TTF/DejaVuSans.ttf"];
        public FontResolverInfo? ResolveTypeface(string familyName, bool bold, bool italic) => new("trendo-sans");
        public byte[]? GetFont(string faceName) => Candidates.FirstOrDefault(File.Exists) is { } f ? File.ReadAllBytes(f) : null;
    }
}
