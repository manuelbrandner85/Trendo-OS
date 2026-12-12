using System.Text;

namespace Trendo.Core.Tests;

/// <summary>T-0828b: baut echte EXIF-Blöcke (APP1) für selbst erzeugte Testfotos. Wird auch von den Oberflächentests benutzt.</summary>
public static class ExifBau
{
    public sealed record Angaben(DateTime? Taken = null, string Make = "", string Model = "", string Lens = "", (double Lat, double Lon)? Gps = null, int Orientation = 1, int Iso = 0, (uint N, uint D)? Exposure = null, (uint N, uint D)? FNumber = null, (uint N, uint D)? Focal = null);

    /// <summary>EXIF-Block hinter die JPEG-Kennung setzen.</summary>
    public static byte[] In(byte[] jpg, Angaben a) { var b = App1(a); return [jpg[0], jpg[1], .. b, .. jpg[2..]]; }

    public static byte[] App1(Angaben a)
    {
        var t = new List<byte>(); // Anfang des TIFF-Blocks, kleines Ende zuerst
        static byte[] L2(int v) => [(byte)v, (byte)(v >> 8)];
        static byte[] L4(long v) => [(byte)v, (byte)(v >> 8), (byte)(v >> 16), (byte)(v >> 24)];
        static byte[] Rat(params (uint N, uint D)[] r) => r.SelectMany(x => L4(x.N).Concat(L4(x.D))).ToArray();
        static byte[] Txt(string s) => [.. Encoding.UTF8.GetBytes(s), 0];
        // Verzeichnis: Nummer, Art, Anzahl, Daten; längere Daten folgen dahinter
        byte[] Dir(int at, List<(int Tag, int Type, int Count, byte[] Data)> e)
        {
            var head = new List<byte>(L2(e.Count)); var tail = new List<byte>(); var dataAt = at + 2 + e.Count * 12 + 4;
            foreach (var (tag, type, count, data) in e.OrderBy(x => x.Tag))
            {
                head.AddRange(L2(tag)); head.AddRange(L2(type)); head.AddRange(L4(count));
                if (data.Length <= 4) head.AddRange([.. data, .. new byte[4 - data.Length]]);
                else { head.AddRange(L4(dataAt + tail.Count)); tail.AddRange(data); if (tail.Count % 2 == 1) tail.Add(0); }
            }
            head.AddRange(L4(0)); return [.. head, .. tail];
        }
        var main = new List<(int, int, int, byte[])> { (0x0112, 3, 1, L2(a.Orientation)) };
        if (a.Make.Length > 0) main.Add((0x010F, 2, Txt(a.Make).Length, Txt(a.Make)));
        if (a.Model.Length > 0) main.Add((0x0110, 2, Txt(a.Model).Length, Txt(a.Model)));
        var exif = new List<(int, int, int, byte[])>();
        if (a.Taken is { } when) exif.Add((0x9003, 2, 20, Txt(when.ToString("yyyy:MM:dd HH:mm:ss"))));
        if (a.Lens.Length > 0) exif.Add((0xA434, 2, Txt(a.Lens).Length, Txt(a.Lens)));
        if (a.Iso > 0) exif.Add((0x8827, 3, 1, L2(a.Iso)));
        if (a.Exposure is { } ex) exif.Add((0x829A, 5, 1, Rat(ex)));
        if (a.FNumber is { } fn) exif.Add((0x829D, 5, 1, Rat(fn)));
        if (a.Focal is { } fo) exif.Add((0x920A, 5, 1, Rat(fo)));
        var gps = new List<(int, int, int, byte[])>();
        if (a.Gps is { } g)
        {
            static byte[] Grad(double v) { v = Math.Abs(v); var d = (uint)v; var m = (uint)((v - d) * 60); var s = (uint)Math.Round(((v - d) * 60 - m) * 60 * 1000); return Rat((d, 1), (m, 1), (s, 1000)); }
            gps.Add((1, 2, 2, Txt(g.Lat < 0 ? "S" : "N"))); gps.Add((2, 5, 3, Grad(g.Lat))); gps.Add((3, 2, 2, Txt(g.Lon < 0 ? "W" : "E"))); gps.Add((4, 5, 3, Grad(g.Lon)));
        }
        main.Add((0x8769, 4, 1, L4(0))); if (gps.Count > 0) main.Add((0x8825, 4, 1, L4(0)));
        var exifAt = 8 + Dir(8, main).Length; var exifBytes = Dir(exifAt, exif); var gpsAt = exifAt + exifBytes.Length;
        main = main.Select(m => m.Item1 switch { 0x8769 => (m.Item1, m.Item2, m.Item3, L4(exifAt)), 0x8825 => (m.Item1, m.Item2, m.Item3, L4(gpsAt)), _ => m }).ToList();
        t.AddRange("II"u8.ToArray()); t.AddRange(L2(42)); t.AddRange(L4(8)); t.AddRange(Dir(8, main)); t.AddRange(exifBytes); if (gps.Count > 0) t.AddRange(Dir(gpsAt, gps));
        var len = 2 + 6 + t.Count;
        return [0xFF, 0xE1, (byte)(len >> 8), (byte)len, .. "Exif\0\0"u8.ToArray(), .. t];
    }
}
