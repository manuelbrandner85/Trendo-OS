using System.Diagnostics;
using System.Reflection;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using SkiaSharp;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0830b: Eine geladene Bilddatei gehört sofort wieder dem Menschen – löschen, umbenennen, verschieben geht, auch wenn Trendo im selben Augenblick ein Hilfsprogramm startet.</summary>
public class T0830bBilddatei_Ui
{
    static byte[] Jpg(bool gedreht)
    {
        using var b = new SKBitmap(400, 200); b.Erase(SKColors.Blue); using var img = SKImage.FromBitmap(b); using var d = img.Encode(SKEncodedImageFormat.Jpeg, 95); var j = d.ToArray();
        byte[] exif = [0xFF, 0xE1, 0, 34, .. "Exif\0\0"u8, .. "MM\0*"u8, 0, 0, 0, 8, 0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, 6, 0, 0, 0, 0, 0, 0];
        return gedreht ? [.. j[..2], .. exif, .. j[2..]] : j;
    }
    static void Ordner(Action<string> a) { var o = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0830b-" + Guid.NewGuid().ToString("N"))).FullName; try { a(o); } finally { Directory.Delete(o, true); } }

    [AvaloniaFact(DisplayName = "T-0830b Datei ist sofort nach dem Laden löschbar – heile, gedrehte und kaputte Bilder, auf jedem Ladeweg")]
    public void Sofort_loeschbar() => Ordner(root =>
    {
        var wege = new (string Name, Action<string> Laden)[]
        {
            ("Vorbereiten", f => BildEinsatz.Vorbereiten(f, root, BildEinsatz.Foto)), ("Eingebettet", f => BildEinsatz.Eingebettet(f, 1_000_000)), ("Schwer", f => BildEinsatz.Schwer(f)), ("Codec", f => SkBild.Codec(f)?.Dispose()),
            ("Decode", f => SkBild.Decode(f)?.Dispose()), ("Vorschaubild", f => TimelineCanvas.Thumb(f)), ("Anzeige", f => new Bitmap(f).Dispose()), ("PDF", f => PdfSharp.Drawing.XImage.FromFile(f).Dispose()),
        };
        foreach (var name in new[] { "quer.jpg", "Grüße 日.jpg" })
        foreach (var (art, bytes) in new[] { ("heil", Jpg(false)), ("gedreht", Jpg(true)), ("abgeschnitten", Jpg(false)[..600]), ("kein Bild", "kein Bild"u8.ToArray()), ("leer", []) })
        foreach (var (weg, laden) in wege)
        {
            var f = Path.Combine(root, name); File.WriteAllBytes(f, bytes);
            try { laden(f); } catch (Exception e) when (art is not ("heil" or "gedreht") && e is InvalidDataException or InvalidOperationException or ArgumentException) { }
            var x = Record.Exception(() => File.Delete(f)); Assert.True(x is null, $"{weg}, {art}, {name}: {x?.Message}");
        }
    });

    [AvaloniaFact(DisplayName = "T-0830b Ein Hilfsprogramm, das während des Ladens startet, hält das Bild nicht fest")]
    public void Hilfsprogramm_erbt_nichts() => Ordner(root =>
    {
        var f = Path.Combine(root, "quer.jpg"); File.WriteAllBytes(f, Jpg(false)); Process p;
        using (SkBild.Codec(f)) p = Process.Start(new ProcessStartInfo("cmd.exe", "/d /c pause") { RedirectStandardInput = true, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true })!; // wartet auf eine Taste
        try { Assert.False(p.HasExited); File.Delete(f); Assert.False(File.Exists(f)); }
        finally { p.StandardInput.WriteLine(); p.StandardInput.Close(); if (!p.WaitForExit(10_000)) p.Kill(true); p.Dispose(); }
    });

    [AvaloniaFact(DisplayName = "T-0830b Kein Programm gibt Skia einen Dateipfad – Bilder öffnet nur SkBild")]
    public void Nur_SkBild()
    {
        var m = typeof(MainWindow).Assembly.ManifestModule; var rufe = new List<MethodBase>();
        for (var t = 0x0A000001; ; t++) { try { if (m.ResolveMember(t) is MethodBase b) rufe.Add(b); } catch (ArgumentOutOfRangeException) { break; } catch (Exception e) when (e is ArgumentException or BadImageFormatException) { } }
        var skia = rufe.Where(b => b.DeclaringType == typeof(SKCodec) && b.Name == "Create" || b.DeclaringType == typeof(SKBitmap) && b.Name.StartsWith("Decode", StringComparison.Ordinal) || b.DeclaringType == typeof(SKFileStream)).ToList();
        Assert.NotEmpty(skia); Assert.DoesNotContain(skia, b => b.GetParameters() is [{ ParameterType: var p }, ..] && p == typeof(string));
    }
}
