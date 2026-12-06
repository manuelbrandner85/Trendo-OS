using System.Runtime.InteropServices;
using SkiaSharp;
using Trendo.Core;
using Trendo.Core.Business.Produktfoto;

namespace Trendo.App;

/// <summary>T-0820c: Laden und Speichern für „Produktfotos für Shops“ mit SkiaSharp (MIT) – der Fachkern <see cref="Produktfoto"/> rechnet auf RGBA-Puffern.
/// Fotos werden nach der EXIF-Ausrichtung gedreht (Handyfotos) und für die Verarbeitung auf höchstens <see cref="MaxKante"/> Pixel verkleinert.</summary>
public static class ProduktfotoSkia
{
    /// <summary>Längste Seite, mit der gerechnet wird – größer bringt für Shop-Bilder (höchstens 2048 px) nichts und kostet Zeit.</summary>
    public const int MaxKante = 3000;

    /// <summary>Foto laden (RGBA, nicht vormultipliziert), aufgerichtet und ggf. verkleinert.</summary>
    public static Rgba Laden(string file, int maxKante = MaxKante)
    {
        if (!File.Exists(file)) throw new FileNotFoundException("Das Foto gibt es nicht mehr.", file);
        using var stream = File.OpenRead(file);
        using var codec = SKCodec.Create(stream) ?? throw new InvalidDataException($"„{Path.GetFileName(file)}“ ist kein lesbares Foto.");
        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        if ((long)info.Width * info.Height > 100_000_000) throw new InvalidDataException("Das Foto ist zu groß (höchstens 100 Megapixel).");
        using var raw = new SKBitmap(info);
        var res = codec.GetPixels(info, raw.GetPixels());
        if (res is not (SKCodecResult.Success or SKCodecResult.IncompleteInput)) throw new InvalidDataException($"„{Path.GetFileName(file)}“ lässt sich nicht lesen ({res}).");
        using var upright = Aufrichten(raw, codec.EncodedOrigin);
        var bmp = upright ?? raw;
        var k = Math.Min(1.0, maxKante / (double)Math.Max(bmp.Width, bmp.Height));
        if (k < 1.0)
        {
            using var small = bmp.Resize(new SKImageInfo(Math.Max(1, (int)Math.Round(bmp.Width * k)), Math.Max(1, (int)Math.Round(bmp.Height * k)), SKColorType.Rgba8888, SKAlphaType.Premul), new SKSamplingOptions(SKCubicResampler.Mitchell))
                ?? throw new InvalidOperationException("Verkleinern hat nicht geklappt.");
            return Aus(small);
        }
        return Aus(bmp);
    }

    /// <summary>Drehung nach EXIF (90°, 180°, 270°). Gespiegelte Ausrichtungen sind bei Kameras selten und bleiben, wie sie sind.</summary>
    static SKBitmap? Aufrichten(SKBitmap src, SKEncodedOrigin o)
    {
        var deg = o switch { SKEncodedOrigin.RightTop => 90, SKEncodedOrigin.BottomRight => 180, SKEncodedOrigin.LeftBottom => 270, _ => 0 };
        if (deg == 0) return null;
        var swap = deg != 180;
        var dst = new SKBitmap(new SKImageInfo(swap ? src.Height : src.Width, swap ? src.Width : src.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var c = new SKCanvas(dst);
        c.Clear(SKColors.Transparent);
        c.Translate(dst.Width / 2f, dst.Height / 2f); c.RotateDegrees(deg); c.Translate(-src.Width / 2f, -src.Height / 2f);
        c.DrawBitmap(src, 0, 0);
        return dst;
    }

    /// <summary>In RGBA ohne Vormultiplikation umrechnen (Skia rechnet intern vormultipliziert).</summary>
    static Rgba Aus(SKBitmap bmp)
    {
        var info = new SKImageInfo(bmp.Width, bmp.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        var px = new byte[bmp.Width * bmp.Height * 4];
        var h = GCHandle.Alloc(px, GCHandleType.Pinned);
        try
        {
            using var pm = bmp.PeekPixels() ?? throw new InvalidOperationException("Das Foto lässt sich nicht umrechnen.");
            if (!pm.ReadPixels(info, h.AddrOfPinnedObject(), info.RowBytes)) throw new InvalidOperationException("Das Foto lässt sich nicht umrechnen.");
        }
        finally { h.Free(); }
        return new Rgba(bmp.Width, bmp.Height, px);
    }

    /// <summary>Graustufen-Maske (PNG der KI) lesen – Breite × Höhe Werte 0..255.</summary>
    public static (byte[] Werte, int W, int H) MaskeLaden(string file)
    {
        using var codec = SKCodec.Create(file) ?? throw new InvalidDataException("Die Maske der KI ist nicht lesbar.");
        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Gray8, SKAlphaType.Opaque);
        var px = new byte[info.Width * info.Height];
        var h = GCHandle.Alloc(px, GCHandleType.Pinned);
        try { var r = codec.GetPixels(info, h.AddrOfPinnedObject()); if (r != SKCodecResult.Success) throw new InvalidDataException($"Die Maske der KI ist nicht lesbar ({r})."); }
        finally { h.Free(); }
        return (px, info.Width, info.Height);
    }

    static SKBitmap Bitmap(Rgba img)
    {
        var bmp = new SKBitmap(new SKImageInfo(img.W, img.H, SKColorType.Rgba8888, SKAlphaType.Unpremul));
        Marshal.Copy(img.Px, 0, bmp.GetPixels(), img.Px.Length);
        return bmp;
    }

    /// <summary>Als PNG oder JPG kodieren. JPG: Transparenz wird auf Weiß gelegt.</summary>
    public static byte[] Kodieren(Rgba img, string format, int qualitaet = 92)
    {
        using var bmp = Bitmap(img);
        if (format == "png") { using var i = SKImage.FromBitmap(bmp); using var d = i.Encode(SKEncodedImageFormat.Png, 100); return d.ToArray(); }
        using var flat = new SKBitmap(new SKImageInfo(img.W, img.H, SKColorType.Rgba8888, SKAlphaType.Opaque));
        using (var c = new SKCanvas(flat)) { c.Clear(SKColors.White); c.DrawBitmap(bmp, 0, 0); }
        using var im = SKImage.FromBitmap(flat); using var data = im.Encode(SKEncodedImageFormat.Jpeg, Math.Clamp(qualitaet, 40, 100));
        return data.ToArray();
    }

    /// <summary>Speichern (atomar). Bei JPG mit Größengrenze wird die Qualität in Schritten bis 64 gesenkt, bis die Datei passt. Rückgabe: Bytes und Qualität.</summary>
    public static (long Bytes, int Qualitaet) Speichern(Rgba img, string file, string format, int qualitaet, long maxBytes)
    {
        var q = qualitaet; var bytes = Kodieren(img, format, q);
        while (format == "jpg" && maxBytes > 0 && bytes.Length > maxBytes && q > 64) { q -= 6; bytes = Kodieren(img, format, q); }
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        AtomicFile.WriteAllBytes(file, bytes);
        return (bytes.Length, q);
    }
}
