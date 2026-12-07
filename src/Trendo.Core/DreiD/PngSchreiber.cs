using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Trendo.Core.DreiD;

/// <summary>T-0824b: PNG-Ausgabe für Texturkarten: 1 oder 3 Kanäle mit 8 Bit, Höhe mit 16 Bit. Ohne Zusatzblöcke, also ohne Pfade oder Namen in der Datei.</summary>
public static class PngSchreiber
{
    static readonly uint[] Tab = Tabelle();
    static uint[] Tabelle() { var t = new uint[256]; for (uint n = 0; n < 256; n++) { var c = n; for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; t[n] = c; } return t; }

    public static byte[] Bytes8(int w, int h, int kanaele, byte[] px)
    {
        if (kanaele is not (1 or 3) || px.Length != (long)w * h * kanaele) throw new ArgumentException("Bildgröße passt nicht.");
        var z = w * kanaele; return Datei(w, h, 8, kanaele == 1 ? 0 : 2, z, (y, zeile) => px.AsSpan(y * z, z).CopyTo(zeile));
    }

    /// <summary>Graustufen mit 16 Bit (0 … 1) für Höhenkarten.</summary>
    public static byte[] Grau16(int w, int h, float[] px)
    {
        if (px.Length != (long)w * h) throw new ArgumentException("Bildgröße passt nicht.");
        return Datei(w, h, 16, 0, w * 2, (y, zeile) => { for (var x = 0; x < w; x++) BinaryPrimitives.WriteUInt16BigEndian(zeile[(x * 2)..], (ushort)(Math.Clamp(px[y * w + x], 0f, 1f) * 65535f + .5f)); });
    }

    delegate void Fuellen(int y, Span<byte> zeile);

    static byte[] Datei(int w, int h, byte bit, int farbe, int laenge, Fuellen fuellen)
    {
        using var ms = new MemoryStream(); ms.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        var kopf = new byte[13]; BinaryPrimitives.WriteInt32BigEndian(kopf, w); BinaryPrimitives.WriteInt32BigEndian(kopf.AsSpan(4), h); kopf[8] = bit; kopf[9] = (byte)farbe; Block(ms, "IHDR", kopf);
        using (var daten = new MemoryStream())
        {
            using (var z = new ZLibStream(daten, CompressionLevel.Fastest, true))
            {
                byte[] vor = new byte[laenge], roh = new byte[laenge], aus = new byte[laenge + 1]; aus[0] = 2; // Filter „Up“
                for (var y = 0; y < h; y++)
                {
                    fuellen(y, roh); for (var i = 0; i < laenge; i++) aus[i + 1] = (byte)(roh[i] - vor[i]);
                    z.Write(aus); (vor, roh) = (roh, vor);
                }
            }
            Block(ms, "IDAT", daten.ToArray());
        }
        Block(ms, "IEND", []); return ms.ToArray();
    }

    static void Block(Stream s, string art, byte[] d)
    {
        Span<byte> z = stackalloc byte[4]; BinaryPrimitives.WriteInt32BigEndian(z, d.Length); s.Write(z); var a = Encoding.ASCII.GetBytes(art); s.Write(a); s.Write(d);
        var c = 0xFFFFFFFFu; foreach (var b in a) c = Tab[(c ^ b) & 255] ^ (c >> 8); foreach (var b in d) c = Tab[(c ^ b) & 255] ^ (c >> 8);
        BinaryPrimitives.WriteUInt32BigEndian(z, c ^ 0xFFFFFFFFu); s.Write(z);
    }
}
