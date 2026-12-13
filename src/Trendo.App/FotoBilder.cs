using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SkiaSharp;
using Trendo.Core.Kreativ;

namespace Trendo.App;

/// <summary>T-0828b: Bilder der Fotobibliothek – verkleinert dekodieren (JPEG direkt in der passenden Stufe), nach EXIF aufrichten, begrenzt im Speicher halten.
/// Angefordert wird nur, was das Raster gerade zeigt; die zuletzt gezeigten Kacheln kommen zuerst an die Reihe.</summary>
public sealed class FotoBilder : IDisposable
{
    /// <summary>Höchstens so viel Speicher für Vorschaubilder; älteste unbenutzte gehen zuerst.</summary>
    public const long MaxBytes = 160L * 1024 * 1024;
    /// <summary>Größere Bilder zeigt Trendo nicht (Schutz vor Speicherbomben): 120 Megapixel.</summary>
    const long MaxPixels = 120_000_000;

    sealed class Entry { public Bitmap? Bmp; public long Bytes; public int Used; public long Stamp; }
    sealed record Job(string Key, string Path, int Edge, List<(Func<bool> Wanted, Action<Bitmap?> Take)> Done);

    readonly Dictionary<string, Entry> _cache = new(StringComparer.OrdinalIgnoreCase); // nur auf dem Oberflächen-Thread
    readonly Dictionary<string, Job> _open = new(StringComparer.OrdinalIgnoreCase);
    readonly LinkedList<Job> _queue = new();
    readonly int _max = Math.Clamp(Environment.ProcessorCount / 2, 2, 6);
    int _running; long _bytes, _clock; bool _disposed;

    static string KeyOf(PhotoItem p, int edge) => $"{edge}|{p.Ticks}|{p.Path}";
    /// <summary>Feste Stufen, damit der Größenregler nicht für jeden Bildpunkt neu dekodiert.</summary>
    public static int EdgeFor(double px) => px <= 170 ? 170 : px <= 340 ? 340 : 680;
    public long CachedBytes => _bytes;
    public int Waiting => _open.Count;

    /// <summary>Vorschaubild sofort (aus dem Speicher) oder später über <paramref name="done"/>. Jedes gelieferte Bild gehört bis <see cref="Release"/> der Kachel.</summary>
    public void Request(PhotoItem p, int edge, Func<bool> wanted, Action<Bitmap?> done)
    {
        var key = KeyOf(p, edge);
        if (_cache.TryGetValue(key, out var e)) { e.Used++; e.Stamp = ++_clock; done(e.Bmp); return; }
        if (p.CloudOnly) { done(null); return; }
        if (_open.TryGetValue(key, out var j)) { j.Done.Add((wanted, done)); return; }
        j = new(key, p.Path, edge, [(wanted, done)]); _open[key] = j;
        lock (_queue) _queue.AddFirst(j);
        Pump();
    }

    public void Release(PhotoItem p, int edge) { if (_cache.TryGetValue(KeyOf(p, edge), out var e) && e.Used > 0) e.Used--; }

    void Pump()
    {
        while (!_disposed && _running < _max)
        {
            Job? j; lock (_queue) { j = _queue.First?.Value; if (j is not null) _queue.RemoveFirst(); }
            if (j is null) return;
            if (!j.Done.Any(x => x.Wanted())) { _open.Remove(j.Key); continue; } // längst weitergescrollt; kommt die Kachel zurück, fordert sie neu an
            _running++;
            _ = Task.Run(() =>
            {
                Bitmap? b = null;
                try { b = Decode(j.Path, j.Edge); } catch (Exception ex) { System.Diagnostics.Trace.WriteLine("Vorschaubild: " + ex.Message); } // jede Ursache: die Kachel zeigt „Keine Vorschau möglich“
                finally { UiThread.Post(() => Finish(j, b)); } // T-0828e: den Ladeplatz immer freigeben, sonst laden nach ein paar Fehlern keine Bilder mehr
            });
        }
    }

    void Finish(Job j, Bitmap? b)
    {
        _running--; _open.Remove(j.Key);
        if (_disposed) { b?.Dispose(); return; }
        try { Give(j, b); } finally { Pump(); }
    }

    void Give(Job j, Bitmap? b)
    {
        var e = _cache[j.Key] = new Entry { Bmp = b, Bytes = b is null ? 0 : (long)b.PixelSize.Width * b.PixelSize.Height * 4, Used = j.Done.Count, Stamp = ++_clock };
        _bytes += e.Bytes;
        foreach (var d in j.Done) d.Take(b);
        if (_bytes > MaxBytes)
            foreach (var (k, old) in _cache.Where(x => x.Value.Used == 0).OrderBy(x => x.Value.Stamp).ToList())
            {
                _cache.Remove(k); _bytes -= old.Bytes; old.Bmp?.Dispose();
                if (_bytes <= MaxBytes * 3 / 4) break;
            }
    }

    /// <summary>„Neu einlesen“: Bilder, die nicht gingen (gesperrt, Laufwerk weg), beim nächsten Zeigen noch einmal versuchen.</summary>
    public void ForgetFailed() { foreach (var k in _cache.Where(x => x.Value.Bmp is null).Select(x => x.Key).ToList()) _cache.Remove(k); }

    /// <summary>Wie oft Vorschaubilder gerade gebunden sind (Tests).</summary>
    internal int InUse => _cache.Values.Sum(e => e.Used);

    public void Dispose()
    {
        _disposed = true; lock (_queue) _queue.Clear();
        foreach (var e in _cache.Values) e.Bmp?.Dispose();
        _cache.Clear(); _open.Clear(); _bytes = 0;
    }

    // ---------- Dekodieren ----------

    /// <summary>Bild verkleinert (längste Kante höchstens <paramref name="edge"/>) und aufrecht; null, wenn es kein lesbares Bild ist.</summary>
    public static Bitmap? Decode(string path, int edge)
    {
        using var bmp = Load(path, edge); if (bmp is null) return null;
        return new Bitmap(PixelFormat.Bgra8888, AlphaFormat.Premul, bmp.GetPixels(), new PixelSize(bmp.Width, bmp.Height), new Vector(96, 96), bmp.RowBytes);
    }

    /// <summary>Echte Größe in Bildpunkten, schon aufgerichtet – nur aus dem Dateikopf.</summary>
    public static (int W, int H)? Size(string path)
    {
        try
        {
            using var s = Open(path); using var c = SKCodec.Create(s); if (c is null) return null;
            return (int)c.EncodedOrigin >= 5 ? (c.Info.Height, c.Info.Width) : (c.Info.Width, c.Info.Height);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Fingerabdruck für „Ähnliche Fotos“; null, wenn das Bild nicht lesbar ist.</summary>
    public static PhotoPrint? Print(string path)
    {
        using var bmp = Load(path, 160); if (bmp is null) return null;
        using var rgba = new SKBitmap(new SKImageInfo(bmp.Width, bmp.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var c = new SKCanvas(rgba)) { c.Clear(SKColors.White); c.DrawBitmap(bmp, 0, 0); }
        return PhotoPrint.From(rgba.Bytes, rgba.Width, rgba.Height);
    }

    static FileStream Open(string path) => new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); // .NET-Datenstrom: Umlaute und lange Pfade gehen

    /// <summary>Verkleinertes, aufgerichtetes Bild als Pixel.</summary>
    public static SKBitmap? Load(string path, int edge)
    {
        using var s = Open(path); using var codec = SKCodec.Create(s); if (codec is null) return null;
        var full = codec.Info; if (full.Width <= 0 || full.Height <= 0 || (long)full.Width * full.Height > MaxPixels) return null;
        var k = Math.Min(1f, edge / (float)Math.Max(full.Width, full.Height));
        var dim = codec.GetScaledDimensions(k); // nächstgrößere Stufe des Dateiformats; sonst die volle Größe
        if (Math.Max(dim.Width, dim.Height) < edge && k < 1) dim = codec.GetScaledDimensions(Math.Min(1f, k * 2));
        using var raw = new SKBitmap(new SKImageInfo(dim.Width, dim.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
        if (raw.GetPixels() == IntPtr.Zero) return null;
        if (codec.GetPixels(raw.Info, raw.GetPixels()) is not (SKCodecResult.Success or SKCodecResult.IncompleteInput)) return null;
        var f = Math.Min(1f, edge / (float)Math.Max(raw.Width, raw.Height));
        int w = Math.Max(1, (int)Math.Round(raw.Width * f)), h = Math.Max(1, (int)Math.Round(raw.Height * f));
        var o = codec.EncodedOrigin; var swap = (int)o >= 5;
        var dst = new SKBitmap(new SKImageInfo(swap ? h : w, swap ? w : h, SKColorType.Bgra8888, SKAlphaType.Premul));
        using var c = new SKCanvas(dst); c.Clear(SKColors.Transparent);
        // alle acht EXIF-Lagen, auch die gespiegelten (Selfies mancher Handys)
        switch (o)
        {
            case SKEncodedOrigin.TopRight: c.Translate(w, 0); c.Scale(-1, 1); break;
            case SKEncodedOrigin.BottomRight: c.Translate(w, h); c.RotateDegrees(180); break;
            case SKEncodedOrigin.BottomLeft: c.Translate(0, h); c.Scale(1, -1); break;
            case SKEncodedOrigin.LeftTop: c.RotateDegrees(90); c.Scale(1, -1); break;
            case SKEncodedOrigin.RightTop: c.Translate(h, 0); c.RotateDegrees(90); break;
            case SKEncodedOrigin.RightBottom: c.Translate(h, w); c.RotateDegrees(90); c.Scale(-1, 1); break;
            case SKEncodedOrigin.LeftBottom: c.Translate(0, w); c.RotateDegrees(270); break;
        }
        using var img = SKImage.FromBitmap(raw);
        c.DrawImage(img, new SKRect(0, 0, w, h), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        return dst;
    }
}
