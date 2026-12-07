using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SkiaSharp;
using Trendo.Core;
using Trendo.Core.Bibliothek;
using Trendo.Core.DreiD;

namespace Trendo.App;

/// <summary>T-0824b: gemeinsame Teile der Studios Materialien, Figuren und Architektur-Rundgang: Blender-Lauf mit Fortschritt und Abbruch, geprüfte Bilder, Ablage für eingelesene Dateien.</summary>
public partial class MainWindow
{
    /// <summary>Für Tests: Ersatz für Blender (Szene, Fortschritt, Abbruch).</summary>
    public Func<JsonObject, IProgress<double>, CancellationToken, Task>? DdBlenderErsatz { get; set; }
    /// <summary>Für Tests: zuletzt gestarteter Hintergrundlauf.</summary>
    public Task DdLetzterLauf { get; private set; } = Task.CompletedTask;
    readonly Dictionary<string, CancellationTokenSource> _ddLauf = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, ProgressBar> _ddBalken = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, double> _ddStand = new(StringComparer.OrdinalIgnoreCase);

    public bool DdLaeuft(string key) => _ddLauf.ContainsKey(key);
    bool DdBlenderDa => DdBlenderErsatz is not null || ModelConverter.FindBlender() is not null;
    const string DdOhneBlender = "Dafür braucht Trendo Blender (kostenlos). Richte es unter „Programme einrichten“ ein, alles andere geht ohne.";

    (string Pfad, string Sha) DdSkript(string name)
    {
        var dir = Path.Combine(_core.DataRoot, "cache", "blender"); Directory.CreateDirectory(dir); using var s = AssetLoader.Open(new Uri($"avares://TrendoOS/Assets/blender/{name}")); using var m = new MemoryStream(); s.CopyTo(m);
        var f = Path.Combine(dir, name); File.WriteAllBytes(f, m.ToArray()); return (f, BlenderScript.Sha(m.ToArray()));
    }

    /// <summary>Blender im Hintergrund. Je Programm läuft höchstens ein Auftrag; der Zustand wird immer zurückgesetzt, auch bei Fehler und Abbruch.</summary>
    Task DdRechnen(string key, string meldung, Func<CancellationToken, (JsonObject Szene, string[] Skripte)> bauen, Func<string> fertig, Action? aufraeumen = null, TimeSpan? zeit = null, Func<CancellationToken, Task>? danach = null) => DdLetzterLauf = DdRechnenKern(key, meldung, bauen, fertig, aufraeumen, zeit, danach);
    async Task DdRechnenKern(string key, string meldung, Func<CancellationToken, (JsonObject Szene, string[] Skripte)> bauen, Func<string> fertig, Action? aufraeumen, TimeSpan? zeit, Func<CancellationToken, Task>? danach)
    {
        if (DdLaeuft(key)) { _progMsg[key] = "Es wird gerade schon ein Bild gerechnet."; Show(key); return; }
        using var cts = new CancellationTokenSource(); _ddLauf[key] = cts; _ddStand[key] = 0; _progMsg[key] = meldung; Show(key);
        var p = new Progress<double>(v => { _ddStand[key] = v; if (_ddBalken.TryGetValue(key, out var b)) b.Value = v * 100; });
        try
        {
            var (szene, skripte) = await Task.Run(() => bauen(cts.Token), cts.Token);
            if (DdBlenderErsatz is { } ersatz) await ersatz(szene, p, cts.Token);
            else
            {
                if (_opt.Isolated) throw new InvalidOperationException("Im abgeschotteten Testmodus startet Trendo kein Blender.");
                await BlenderLauf.Starten(ModelConverter.FindBlender() ?? throw new InvalidOperationException(DdOhneBlender), szene, [.. skripte.Select(DdSkript)], p, zeit, cts.Token);
            }
            if (danach is not null) await danach(cts.Token);
            _progMsg[key] = fertig();
        }
        catch (OperationCanceledException) { _progMsg[key] = "Abgebrochen. Es wurde nichts gespeichert."; }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException or UnauthorizedAccessException or InvalidDataException or TimeoutException or System.ComponentModel.Win32Exception) { _progMsg[key] = GtFehler(ex); }
        catch (Exception ex) { _progMsg[key] = FriendlyError.Say(ex); } // Hintergrundaufgabe: nie stumm hängen bleiben
        finally { _ddLauf.Remove(key); _ddBalken.Remove(key); try { aufraeumen?.Invoke(); } catch (IOException) { /* eigener Zwischenordner bleibt bis zum nächsten Lauf */ } Show(key); }
    }
    public void DdAbbrechen(string key) { if (_ddLauf.TryGetValue(key, out var c)) c.Cancel(); }

    Control? DdFortschritt(string key, string prefix)
    {
        if (!DdLaeuft(key)) return null; var b = new ProgressBar { Name = prefix + "-fortschritt", Minimum = 0, Maximum = 100, Value = _ddStand.GetValueOrDefault(key) * 100, Width = 260, Height = 8 }; AutomationProperties.SetName(b, "Fortschritt"); _ddBalken[key] = b;
        return new WrapPanel { Children = { b.Also(x => x.Margin = new Avalonia.Thickness(0, 0, 12, 0)), GeldKnopf(prefix + "-abbrechen", "Abbrechen", () => DdAbbrechen(key), "Beendet die Berechnung") } };
    }

    /// <summary>Eigener Zwischenordner für einen Lauf.</summary>
    string DdZwischen() { var d = Path.Combine(_core.DataRoot, "cache", "dreid", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }

    /// <summary>Entfernt den Zwischenordner und alle Pfade unter dem Benutzerprofil aus einer .blend-Datei (Blender merkt sich dort auch den Ordner „Dokumente“).</summary>
    static void DdPfadeWeg(byte[] b, string ordner, string name) { BlenderLauf.PfadeEntfernen(b, ordner, name); if (Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) is { Length: > 3 } p) BlenderLauf.PfadeEntfernen(b, p, ""); }

    static Bitmap DdBitmap(int w, int h, byte[] rgb) => new(new MemoryStream(PngSchreiber.Bytes8(w, h, 3, rgb)));

    /// <summary>Fremdes Bild lesen: Größe wird vor dem Entpacken geprüft (höchstens 100 Millionen Bildpunkte), EXIF-Drehung berücksichtigt.</summary>
    static RgbBild DdFoto(byte[] bytes, int maxKante = 8192)
    {
        using var codec = SKCodec.Create(new MemoryStream(bytes)) ?? throw new InvalidDataException("Die Datei ist kein lesbares Bild.");
        int w = codec.Info.Width, h = codec.Info.Height; if (w < 16 || h < 16) throw new InvalidDataException("Das Bild ist zu klein."); if ((long)w * h > 100_000_000 || w > 16384 || h > 16384) throw new InvalidDataException("Das Bild ist zu groß. Mehr als 100 Millionen Bildpunkte gehen nicht.");
        using var roh = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Unpremul, SKColorSpace.CreateSrgb())); var res = codec.GetPixels(roh.Info, roh.GetPixels()); if (res != SKCodecResult.Success) throw new InvalidDataException("Das Bild ist beschädigt.");
        var um = codec.EncodedOrigin; var f = Math.Min(1.0, (double)maxKante / Math.Max(w, h)); using var klein = f < 1 ? roh.Resize(new SKImageInfo((int)(w * f), (int)(h * f), SKColorType.Rgba8888, SKAlphaType.Unpremul), new SKSamplingOptions(SKCubicResampler.Mitchell)) : null; var b = klein ?? roh; w = b.Width; h = b.Height; var px = b.GetPixelSpan(); var zeile = b.RowBytes;
        var quer = um is SKEncodedOrigin.RightTop or SKEncodedOrigin.LeftBottom; int W = quer ? h : w, H = quer ? w : h; var r = new byte[W * H * 3];
        for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) { var (X, Y) = um switch { SKEncodedOrigin.RightTop => (h - 1 - y, x), SKEncodedOrigin.LeftBottom => (y, w - 1 - x), SKEncodedOrigin.BottomRight => (w - 1 - x, h - 1 - y), _ => (x, y) }; int q = y * zeile + x * 4, z = (Y * W + X) * 3; r[z] = px[q]; r[z + 1] = px[q + 1]; r[z + 2] = px[q + 2]; }
        return new(W, H, r);
    }

    /// <summary>Eingelesene Dateien liegen unter ihrer Prüfsumme im Datenordner. Das Dokument merkt sich nur den Namen, nie den Ursprungspfad.</summary>
    string DdAblegen(byte[] b, string endung) { var n = Convert.ToHexStringLower(SHA256.HashData(b))[..32] + endung.ToLowerInvariant(); var d = Path.Combine(_core.DataRoot, "programme", "dreid"); Directory.CreateDirectory(d); var f = Path.Combine(d, n); if (!File.Exists(f)) File.WriteAllBytes(f, b); return n; }
    string DdDatei(string name)
    {
        if (name.Length == 0 || name != Path.GetFileName(name) || name.Contains("..")) throw new InvalidDataException("Der Dateiname ist ungültig.");
        var f = Path.Combine(_core.DataRoot, "programme", "dreid", name); return File.Exists(f) ? f : throw new FileNotFoundException("Die eingelesene Datei ist auf diesem PC nicht vorhanden. Lies sie noch einmal ein.");
    }
}
