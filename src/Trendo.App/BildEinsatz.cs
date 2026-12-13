using System.Security.Cryptography;
using System.Text;
using SkiaSharp;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>Bilddateien für Skia öffnen. Mit einem Pfad öffnet Skia die Datei selbst, und jedes Hilfsprogramm, das Trendo im selben Augenblick startet, erbt den offenen Griff:
/// Das Foto wäre gesperrt (nicht löschbar, nicht verschiebbar), bis dieses Programm endet. Hier öffnet .NET die Datei – der Griff wird nie vererbt (T-0830b).</summary>
internal static class SkBild
{
    static FileStream? Strom(string datei)
    {
        try { return new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 65536); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return null; } // wie Skia: kein Bild
    }
    /// <summary>Wie <c>SKCodec.Create(pfad)</c>: <c>null</c>, wenn es die Datei nicht gibt oder sie kein Bild ist. Der Codec schließt die Datei mit.</summary>
    public static SKCodec? Codec(string datei)
    {
        var s = Strom(datei); if (s is null) return null;
        var c = SKCodec.Create(s); if (c is null) s.Dispose(); return c;
    }
    /// <summary>Wie <c>SKBitmap.Decode(pfad)</c>.</summary>
    public static SKBitmap? Decode(string datei) { using var c = Codec(datei); return c is null ? null : SKBitmap.Decode(c); }
}

/// <summary>T-0829a2: Bilder vor dem Einfügen nach ihrem Inhalt prüfen (nicht nach der Endung) und, wo nötig, eine Kopie in Druckgröße anlegen.
/// Das Original bleibt immer unverändert; PNG und JPEG in üblicher Größe werden unverändert benutzt.</summary>
public static class BildEinsatz
{
    /// <summary>Längste Seite in Pixeln: Bewerbungsfoto (wenige Zentimeter) und ganze Seite A4 mit 300 dpi.</summary>
    public const int Foto = 1600, Seite = 3508;
    const long MaxPixel = 600_000_000;

    static SKCodec Oeffnen(string datei)
    {
        if (!File.Exists(datei)) throw new FileNotFoundException("Die Bilddatei gibt es nicht.", datei);
        var c = SkBild.Codec(datei); if (c is { Info: { Width: > 0, Height: > 0 } }) return c;
        c?.Dispose(); throw Kaputt(datei);
    }
    static InvalidDataException Kaputt(string datei) => new($"„{Path.GetFileName(datei)}“ ist kaputt oder kein Bild, das Trendo lesen kann. Es wurde nichts eingefügt – bitte ein anderes JPG oder PNG wählen.");

    static bool Passt(SKCodec c, string datei, int kante)
    {
        var ext = Path.GetExtension(datei).ToLowerInvariant();
        return (c.EncodedFormat == SKEncodedImageFormat.Jpeg && ext is ".jpg" or ".jpeg" || c.EncodedFormat == SKEncodedImageFormat.Png && ext == ".png") && c.EncodedOrigin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default && Math.Max(c.Info.Width, c.Info.Height) <= kante * 3 / 2
            && Trendo.Core.Buero.CvSatz.BildMassGewaehlt(datei).W > 0; // und das PDF muss es lesen können (nicht jede PNG-Spielart geht)
    }

    /// <summary>Dauert das Vorbereiten spürbar? Dann gehört es in den Hintergrund.</summary>
    public static bool Schwer(string datei)
    {
        try { using var c = SkBild.Codec(datei); return c is not null && (long)c.Info.Width * c.Info.Height > 12_000_000; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return false; }
    }

    /// <summary>T-0829a2: Liegt die Datei im Netz oder hinter einer Verknüpfung, würde Trendo sie aus dem Dokument heraus nicht mehr öffnen (<see cref="Trendo.Core.Buero.Dokumentdatei"/>).</summary>
    public static bool Woanders(string datei) => Trendo.Core.Buero.Dokumentdatei.Grund(datei, null, out _) is not null;

    /// <summary>Selbst ausgewählte Datei von woanders: unveränderte Kopie unter <paramref name="ordner"/>\Bilder bzw. \Anlagen. Was schon auf diesem PC liegt, bleibt, wo es ist.</summary>
    public static string AufDiesemPc(string datei, string ordner)
    {
        if (!Woanders(datei)) return datei;
        var ziel = Path.Combine(ordner, Path.GetExtension(datei).Equals(".pdf", StringComparison.OrdinalIgnoreCase) ? "Anlagen" : "Bilder", Kennung(datei, 0), Path.GetFileName(datei)); if (File.Exists(ziel)) return ziel;
        Directory.CreateDirectory(Path.GetDirectoryName(ziel)!); Trendo.Core.AtomicFile.WriteAllBytes(ziel, File.ReadAllBytes(datei)); return ziel;
    }
    static string Kennung(string datei, int kante)
    {
        var fi = new FileInfo(datei);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{fi.FullName.ToLowerInvariant()}|{fi.Length}|{fi.LastWriteTimeUtc.Ticks}|{kante}")))[..10].ToLowerInvariant();
    }

    /// <summary>Prüfen und vorbereiten. Ergebnis: das Original, wenn es so gedruckt werden kann und auf diesem PC liegt, sonst eine Kopie unter <paramref name="ordner"/>\Bilder (gleicher Name, gleicher Inhalt = gleiche Kopie).</summary>
    public static string Vorbereiten(string datei, string ordner, int kante)
    {
        using var c = Oeffnen(datei);
        if (Passt(c, datei, kante)) { using var _ = Lesen(c, datei, 64); return AufDiesemPc(datei, ordner); } // klein lesen genügt, um Abgeschnittenes zu erkennen
        using var bild = Aufrecht(c, datei, kante); var durchsichtig = bild.AlphaType != SKAlphaType.Opaque;
        var ziel = Path.Combine(ordner, "Bilder", Kennung(datei, kante), Path.GetFileNameWithoutExtension(datei) + (durchsichtig ? ".png" : ".jpg")); if (File.Exists(ziel)) return ziel;
        Directory.CreateDirectory(Path.GetDirectoryName(ziel)!); Trendo.Core.AtomicFile.WriteAllBytes(ziel, Packen(bild, durchsichtig)); return ziel;
    }

    /// <summary>Für Bilder, die im Dokument selbst liegen: geprüfte PNG- oder JPEG-Bytes mit höchstens <paramref name="maxBytes"/>, dazu die passende Endung und die Größe.</summary>
    public static (byte[] Bytes, string Endung, int W, int H) Eingebettet(string datei, long maxBytes, int kante = Seite)
    {
        using var c = Oeffnen(datei); var fi = new FileInfo(datei);
        if (Passt(c, datei, kante) && fi.Length <= maxBytes) { using var _ = Lesen(c, datei, 64); return (File.ReadAllBytes(datei), Path.GetExtension(datei).ToLowerInvariant(), c.Info.Width, c.Info.Height); }
        for (var k = kante; ; k = k * 3 / 4)
        {
            using var bild = Aufrecht(c, datei, k); var durchsichtig = bild.AlphaType != SKAlphaType.Opaque; var b = Packen(bild, durchsichtig);
            if (b.Length <= maxBytes) return (b, durchsichtig ? ".png" : ".jpg", bild.Width, bild.Height);
            if (k < 400) throw new InvalidDataException($"„{Path.GetFileName(datei)}“ ist auch verkleinert noch zu groß.");
        }
    }

    static byte[] Packen(SKBitmap b, bool durchsichtig) { using var img = SKImage.FromBitmap(b); using var d = img.Encode(durchsichtig ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg, 92); return d.ToArray(); }

    /// <summary>Bild lesen, bei JPEG schon beim Lesen verkleinert (ein 108-Megapixel-Foto braucht so keine 400 MB Arbeitsspeicher).</summary>
    static SKBitmap Lesen(SKCodec c, string datei, int kante)
    {
        if ((long)c.Info.Width * c.Info.Height > MaxPixel) throw new InvalidDataException($"„{Path.GetFileName(datei)}“ ist zu groß ({c.Info.Width} × {c.Info.Height} Pixel).");
        var s = c.GetScaledDimensions(Math.Min(1f, MathF.Ceiling(8f * kante / Math.Max(c.Info.Width, c.Info.Height)) / 8)); // JPEG geht in Achteln: nie kleiner als gewünscht, den Rest macht Aufrecht
        var info = new SKImageInfo(s.Width, s.Height, SKColorType.Bgra8888, c.Info.AlphaType == SKAlphaType.Opaque ? SKAlphaType.Opaque : SKAlphaType.Premul);
        var b = new SKBitmap(); if (!b.TryAllocPixels(info)) { b.Dispose(); throw new InvalidDataException($"„{Path.GetFileName(datei)}“ ist zu groß für den Arbeitsspeicher."); }
        if (c.GetPixels(info, b.GetPixels()) == SKCodecResult.Success) return b;
        b.Dispose(); throw Kaputt(datei);
    }

    /// <summary>Auf höchstens <paramref name="kante"/> Pixel verkleinert und so gedreht, wie die Kamera es meint (das PDF kennt diese Angabe nicht).</summary>
    static SKBitmap Aufrecht(SKCodec c, string datei, int kante)
    {
        using var roh = Lesen(c, datei, kante); var f = Math.Min(1f, kante / (float)Math.Max(roh.Width, roh.Height)); float w = Math.Max(1, MathF.Round(roh.Width * f)), h = Math.Max(1, MathF.Round(roh.Height * f));
        var o = c.EncodedOrigin; var quer = o is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var b = new SKBitmap(new SKImageInfo((int)(quer ? h : w), (int)(quer ? w : h), SKColorType.Bgra8888, roh.AlphaType)); using var g = new SKCanvas(b); g.Clear(SKColors.Transparent);
        var m = o switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1), SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1), SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1), SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1), SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1), _ => SKMatrix.Identity,
        };
        g.SetMatrix(m); using var img = SKImage.FromBitmap(roh); g.DrawImage(img, new SKRect(0, 0, w, h), new SKSamplingOptions(SKCubicResampler.Mitchell)); g.Flush(); return b;
    }
}

public partial class MainWindow
{
    /// <summary>Ordner für Kopien: der Arbeitsordner des Programms. Hat die Person ihn selbst ins Netz gelegt, stattdessen der Datenordner auf diesem PC – sonst wäre die Kopie gleich wieder „woanders“.</summary>
    string BildOrdner(string key)
    {
        var o = WorkFolder(Programs[key].Folder);
        return BildEinsatz.Woanders(o) ? Path.Combine(_core.DataRoot, "projekte", Programs[key].Folder) : o;
    }

    /// <summary>Bilder einfügen: kleine sofort, große erst im Hintergrund auf Druckgröße bringen (die Oberfläche bleibt bedienbar). Fehler erscheinen wie bei jedem Befehl als Meldung.</summary>
    /// <returns>Fertig, wenn eingefügt ist (oder eine Meldung steht).</returns>
    async Task BilderEinfuegen(string key, ProgramDocument d, IReadOnlyList<string> dateien, int kante, Action<List<string>> einfuegen)
    {
        var ordner = BildOrdner(key);
        bool IstBild(string f) => Path.GetExtension(f).ToLowerInvariant() is not (".pdf" or ".svg" or ".csv" or ".txt");
        string Fertig(string f) => IstBild(f) ? BildEinsatz.Vorbereiten(f, ordner, kante) : Path.GetExtension(f).Equals(".pdf", StringComparison.OrdinalIgnoreCase) ? BildEinsatz.AufDiesemPc(f, ordner) : f;
        if (!dateien.Any(f => BildEinsatz.Woanders(f) || IstBild(f) && BildEinsatz.Schwer(f))) { ProgramRun(key, () => einfuegen([.. dateien.Select(Fertig)])); return; }
        _progMsg[key] = "Die Datei wird vorbereitet …"; if (CurrentView == key) Show(key);
        List<string>? fertig = null; Exception? fehler = null;
        try { fertig = await Task.Run(() => dateien.Select(Fertig).ToList()); }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or InvalidOperationException) { fehler = e; }
        if (!ProgramDocs(key).Contains(d)) return; // inzwischen geschlossen
        ProgramRun(key, () => { if (fehler is not null) throw new InvalidDataException(fehler.Message, fehler); einfuegen(fertig!); });
    }
}
