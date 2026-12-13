using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using SkiaSharp;
using Trendo.Core.Sys;

namespace Trendo.App;

/// <summary>Was die PDF-Werkstatt über eine Datei weiß – im Hintergrund gelesen, gültig, solange sich Zeit und Größe der Datei nicht ändern.
/// <paramref name="Zustand"/>: ok, bild, geschuetzt, kaputt, fehlt, abgelehnt (leer, zu groß, nicht lesbar).</summary>
public sealed record PwInfo(string Zustand, string Text, int Seiten = 0, long Laenge = 0, long Stand = 0, IReadOnlyList<(double W, double H)>? Masse = null)
{
    public bool Gut => Zustand is "ok" or "bild";

    /// <summary>Datei ansehen. Wirft nie: jeder Fehler wird zu einem Zustand mit verständlichem Text. Die Größe wird vor dem Lesen geprüft.</summary>
    public static PwInfo Lesen(string datei)
    {
        long laenge = 0, stand = 0;
        try
        {
            laenge = PdfRaster.Pruefen(datei); stand = File.GetLastWriteTimeUtc(datei).Ticks; var gross = Groesse(laenge);
            if (IstBild(datei))
            {
                using var codec = SKCodec.Create(datei);
                return codec is null || codec.Info.Width <= 0 || codec.Info.Height <= 0 ? new("kaputt", "Das ist kein lesbares Bild", 0, laenge, stand)
                    : new("bild", $"Bild {codec.Info.Width} × {codec.Info.Height} px · {gross}", 0, laenge, stand, [(codec.Info.Width, codec.Info.Height)]);
            }
            var masse = PdfView.Sizes(datei);
            return masse.Count == 0 ? new("kaputt", "Die PDF enthält keine Seiten", 0, laenge, stand) : new("ok", $"{masse.Count.ToString("#,##0", De)} {(masse.Count == 1 ? "Seite" : "Seiten")} · {gross}", masse.Count, laenge, stand, masse);
        }
        catch (PDFtoImage.Exceptions.PdfPasswordProtectedException) { return new("geschuetzt", $"Mit Passwort geschützt · {Groesse(laenge)}", 0, laenge, stand); }
        catch (PDFtoImage.Exceptions.PdfUnsupportedSecuritySchemeException) { return new("geschuetzt", "Mit einem Schutz versehen, den Trendo nicht öffnen kann", 0, laenge, stand); }
        catch (FileNotFoundException) { return new("fehlt", "Datei nicht gefunden – verschoben oder gelöscht?"); }
        catch (PdfBesetztException e) { return new("abgelehnt", e.Message, 0, laenge, 0); } // Stand 0: beim nächsten Mal neu lesen
        catch (InvalidDataException e) { return new("abgelehnt", e.Message, 0, laenge, stand); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return new("abgelehnt", "Nicht lesbar – wird die Datei gerade von einem anderen Programm benutzt?", 0, laenge, stand); }
        catch (Exception e) when (e is not OutOfMemoryException) { return new("kaputt", "Beschädigt – die Datei lässt sich nicht lesen", 0, laenge, stand); }
    }

    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public static string Groesse(long b) => b >= 1 << 20 ? (b / 1048576.0).ToString("0.0", De) + " MB" : $"{Math.Max(1, b / 1024)} KB";
    public static bool IstBild(string f) => Path.GetExtension(f).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg";
}

/// <summary>T-0829e: Seitenvorschauen der PDF-Werkstatt. Genau ein Hintergrundfaden zeichnet; zuletzt angeforderte Seiten kommen zuerst, nicht mehr sichtbare fallen aus der Warteschlange.
/// Fertige Bilder liegen in einem Speicher mit fester Obergrenze. Aufruf nur aus dem Oberflächenfaden.</summary>
public sealed class PdfSeitenbilder(Action<Action> zurOberflaeche, long speicher = 96L << 20)
{
    sealed class Wunsch { public required string Schluessel; public required string Datei; public int Seite, Dreh, B, H; public readonly List<(Image Ziel, Action<bool> Fertig)> Ziele = []; }
    readonly List<Wunsch> _offen = []; readonly object _sperre = new(); bool _laeuft;
    readonly Dictionary<string, LinkedListNode<(string Schluessel, Bitmap? Bild, long Bytes)>> _da = []; readonly LinkedList<(string Schluessel, Bitmap? Bild, long Bytes)> _alter = []; long _bytes;

    /// <summary>Zahl der bisher wirklich gezeichneten Seiten (für Tests: nur Sichtbares wird gezeichnet).</summary>
    public int Gezeichnet { get; private set; }
    public long Belegt => _bytes;
    public bool Leer { get { lock (_sperre) return _offen.Count == 0 && !_laeuft; } }

    /// <summary>Vorschau in <paramref name="ziel"/> holen. <paramref name="b"/>/<paramref name="h"/>: Bildpunkte der ungedrehten Seite. <paramref name="fertig"/>(false) = keine Vorschau möglich.</summary>
    public void Holen(Image ziel, string datei, long stand, int seite, int dreh, int b, int h, Action<bool> fertig)
    {
        b = Math.Clamp(b, 1, 4000); h = Math.Clamp(h, 1, 4000); var k = $"{datei}|{stand}|{seite}|{dreh}|{b}x{h}"; ziel.Tag = k;
        if (_da.TryGetValue(k, out var n)) { _alter.Remove(n); _alter.AddFirst(n); ziel.Source = n.Value.Bild; fertig(n.Value.Bild is not null); return; }
        lock (_sperre)
        {
            var w = _offen.FirstOrDefault(x => x.Schluessel == k); if (w is null) w = new() { Schluessel = k, Datei = datei, Seite = seite, Dreh = dreh, B = b, H = h }; else _offen.Remove(w);
            w.Ziele.Add((ziel, fertig)); _offen.Add(w);
            if (!_laeuft) { _laeuft = true; _ = Task.Run(Arbeiten); }
        }
        ziel.DetachedFromVisualTree += Weg;
    }

    void Weg(object? s, VisualTreeAttachmentEventArgs e)
    {
        var i = (Image)s!; i.DetachedFromVisualTree -= Weg;
        lock (_sperre) for (var k = _offen.Count - 1; k >= 0; k--) { _offen[k].Ziele.RemoveAll(z => z.Ziel == i); if (_offen[k].Ziele.Count == 0) _offen.RemoveAt(k); }
    }

    void Arbeiten()
    {
        string? datei = null; byte[]? inhalt = null; // die zuletzt gelesene Datei, solange hintereinander Seiten daraus gebraucht werden
        while (true)
        {
            Wunsch w; lock (_sperre) { if (_offen.Count == 0) { _laeuft = false; return; } w = _offen[^1]; _offen.RemoveAt(_offen.Count - 1); }
            Bitmap? bild = null; var bytes = 64L; var besetzt = false;
            try
            {
                var name = w.Schluessel[..w.Schluessel.IndexOf('|', w.Datei.Length + 1)];
                if (PwInfo.IstBild(w.Datei)) { using var sk = Bild(w.Datei, w.B, w.H); if (sk is not null) (bild, bytes) = Wandeln(sk); }
                else
                {
                    if (datei != name) { inhalt = null; PdfRaster.Pruefen(w.Datei); inhalt = File.ReadAllBytes(w.Datei); datei = name; }
                    using var sk = PdfView.RenderSk(inhalt!, w.Seite, w.B, w.H, w.Dreh); (bild, bytes) = Wandeln(sk);
                }
            }
            catch (PdfBesetztException) { besetzt = true; }
            catch (Exception) { bild = null; datei = null; inhalt = null; } // keine Vorschau: die Kachel sagt es; die Seite bleibt nutzbar
            zurOberflaeche(() =>
            {
                Gezeichnet++; if (!besetzt && !_da.ContainsKey(w.Schluessel)) { _da[w.Schluessel] = _alter.AddFirst((w.Schluessel, bild, bytes)); _bytes += bytes; }
                while (_bytes > speicher && _alter.Last is { } alt && _alter.Count > 1) { _alter.RemoveLast(); _da.Remove(alt.Value.Schluessel); _bytes -= alt.Value.Bytes; }
                foreach (var (ziel, fertig) in w.Ziele) if (Equals(ziel.Tag, w.Schluessel)) { ziel.Source = bild; fertig(bild is not null); }
            });
        }
    }

    static (Bitmap, long) Wandeln(SKBitmap sk)
    {
        using var klar = sk.ColorType == SKColorType.Bgra8888 ? null : sk.Copy(SKColorType.Bgra8888); var q = klar ?? sk;
        return (new Bitmap(Avalonia.Platform.PixelFormat.Bgra8888, Avalonia.Platform.AlphaFormat.Premul, q.GetPixels(), new PixelSize(q.Width, q.Height), new Vector(96, 96), q.RowBytes), (long)q.RowBytes * q.Height);
    }

    /// <summary>Verkleinertes Bild; riesige Bilder (über 120 Millionen Punkte) werden nicht entpackt.</summary>
    static SKBitmap? Bild(string datei, int b, int h)
    {
        PdfRaster.Pruefen(datei); using var c = SKCodec.Create(datei); if (c is null || (long)c.Info.Width * c.Info.Height > 120_000_000) return null;
        var g = c.GetScaledDimensions(Math.Clamp(Math.Max(b / (float)c.Info.Width, h / (float)c.Info.Height), 0.05f, 1f)); using var roh = SKBitmap.Decode(c, new SKImageInfo(g.Width, g.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
        return roh?.Resize(new SKImageInfo(b, h, SKColorType.Bgra8888, SKAlphaType.Premul), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
    }
}
