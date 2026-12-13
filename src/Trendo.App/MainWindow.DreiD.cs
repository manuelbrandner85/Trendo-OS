using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Avalonia.Automation;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SkiaSharp;
using Trendo.Core;
using Trendo.Core.Bibliothek;
using Trendo.Core.DreiD;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0824b: gemeinsame Teile der Studios Materialien, Figuren und Architektur-Rundgang: Blender-Lauf mit Fortschritt und Abbruch, geprüfte Bilder, Ablage für eingelesene Dateien.</summary>
public partial class MainWindow
{
    /// <summary>Für Tests: Ersatz für Blender (Szene, Fortschritt, Abbruch).</summary>
    public Func<JsonObject, IProgress<double>, CancellationToken, Task>? DdBlenderErsatz { get; set; }
    /// <summary>Für Tests: zuletzt gestarteter Hintergrundlauf.</summary>
    public Task DdLetzterLauf { get; private set; } = Task.CompletedTask;
    readonly Dictionary<string, (CancellationTokenSource Cts, string Dok)> _ddLauf = new(StringComparer.OrdinalIgnoreCase); bool _ddZu;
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

    /// <summary>Nach Hintergrundarbeit: neu zeichnen nur, wenn die Person noch auf der Seite ist. Sonst eine kurze Meldung, nie ein Sprung zurück.</summary>
    void DdNachher(string key) { if (_ddZu) return; if (CurrentView.Equals(key, StringComparison.OrdinalIgnoreCase)) Show(key); else if (_progMsg.GetValueOrDefault(key) is { Length: > 0 } m) Toast($"{Programs[key].Title}: {m}", ("Öffnen", () => Show(key))); }
    /// <summary>Ergebnis einer Hintergrundarbeit übernehmen: Fehler wie bei <see cref="ProgramRun"/>, aber ohne Zurückspringen.</summary>
    void DdErgebnis(string key, Action a)
    {
        if (_ddZu) return; try { a(); _progErr.Remove(key); } catch (Exception ex) when (ex is IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException or InvalidDataException or FormatException or OverflowException or System.Text.RegularExpressions.RegexMatchTimeoutException) { var fe = FriendlyError.From(ex); _progMsg[key] = fe.Sentence; _progErr[key] = (fe, () => DdErgebnis(key, a)); } DdNachher(key);
    }
    /// <summary>Dokument oder Trendo schließt: laufende Arbeit dazu endet, auch der selbst gestartete Blender- oder FFmpeg-Prozess.</summary>
    void DdDokumentZu(string key, ProgramDocument d) { PwDokumentZu(d); T29DokumentZu(d); ImgDokumentZu(d); CiDokumentZu(d); if (_ddLauf.TryGetValue(key, out var l) && l.Dok == d.Id) l.Cts.Cancel(); EwOrdnerWeg(d); if (_rgFrage?.Doc == d.Id) RgFrageZu(null); if (_skAufnahme is not null && _skAufnahmeDok == d.Id) SkAufnahmeWeg(); if (_skMotorDok == d.Id || key == KlangKey) SkStopp(); GsStopp(d.Id); }
    void DdAllesZu() { _ddZu = true; PwAllesZu(); T29AllesZu(); ImgDokumentZu(null); CiDokumentZu(null); foreach (var l in _ddLauf.Values.ToList()) l.Cts.Cancel(); _fsCts?.Cancel(); EwAllesWeg(); if (_skAufnahme is not null) SkAufnahmeWeg(); SkStopp(); GsAlleStoppen(); }
    static void DdWeg(string ordner) { try { if (Directory.Exists(ordner)) Directory.Delete(ordner, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* eigener Zwischenordner, noch in Benutzung: bleibt liegen */ } }

    /// <summary>Blender im Hintergrund. Je Programm läuft höchstens ein Auftrag; der Zustand wird immer zurückgesetzt, auch bei Fehler und Abbruch.</summary>
    Task DdRechnen(ProgramDocument d, string key, string meldung, Func<CancellationToken, string, (JsonObject Szene, string[] Skripte)> bauen, Func<string> fertig, TimeSpan? zeit = null, Func<CancellationToken, string, Task>? danach = null) => DdArbeit(d, key, meldung, async ct =>
    {
        var o = DdZwischen(); try
        {
            var (szene, skripte) = await Task.Run(() => bauen(ct, o), ct); if (skripte.Length > 0) await DdBlender(key, szene, skripte, zeit, ct); /* sonst ist beim Bauen schon alles gerechnet */ if (danach is not null) await danach(ct, o); return fertig();
        }
        finally { DdWeg(o); }
    });
    async Task DdBlender(string key, JsonObject szene, string[] skripte, TimeSpan? zeit, CancellationToken ct)
    {
        var p = new Progress<double>(v => DdStand(key, v)); if (DdBlenderErsatz is { } ersatz) { await ersatz(szene, p, ct); return; } if (_opt.Isolated) throw new InvalidOperationException("Im abgeschotteten Testmodus startet Trendo kein Blender.");
        await BlenderLauf.Starten(ModelConverter.FindBlender() ?? throw new InvalidOperationException(DdOhneBlender), szene, [.. skripte.Select(DdSkript)], p, zeit, ct, TimeSpan.FromMinutes(20));
    }
    void DdStand(string key, double v) { _ddStand[key] = v; if (_ddBalken.TryGetValue(key, out var b)) { b.IsIndeterminate = v < 0; b.Value = Math.Max(0, v) * 100; } }
    /// <summary>.blend-Datei schreiben: wie jede Berechnung mit Fortschritt und „Abbrechen“. Fehler gehen an den Export.</summary>
    async Task<string> DdBlendExport(ProgramDocument d, string key, string name, string[] skripte, string ziel, Func<CancellationToken, string, JsonObject> bauen)
    {
        if (!DdBlenderDa) throw new InvalidOperationException(DdOhneBlender); if (DdLaeuft(key)) throw new InvalidOperationException("Es läuft gerade schon eine Berechnung. Warte kurz oder brich sie ab."); using var cts = new CancellationTokenSource(); _ddLauf[key] = (cts, d.Id); DdStand(key, 0); string? o = null;
        try
        {
            if (CurrentView == key) _ui.Post(() => { if (DdLaeuft(key) && CurrentView == key && !_ddZu) Show(key); }); o = DdZwischen(); var neu = Path.Combine(o, name); var s = await Task.Run(() => bauen(cts.Token, o), cts.Token); s["blend"] = neu; await DdBlender(key, s, skripte, null, cts.Token); cts.Token.ThrowIfCancellationRequested(); var b = await File.ReadAllBytesAsync(neu, cts.Token); DdPfadeWeg(b, o, name); return RzAtomic(ziel, t => File.WriteAllBytes(t, b));
        }
        catch (OperationCanceledException e) { throw new InvalidOperationException("Abgebrochen. Es wurde nichts gespeichert.", e); } catch (Exception e) when (e is TimeoutException or System.ComponentModel.Win32Exception) { throw new InvalidOperationException(GtFehler(e), e); }
        finally { _ddLauf.Remove(key); _ddBalken.Remove(key); if (o is not null) DdWeg(o); }
    }
    Task DdArbeit(ProgramDocument d, string key, string meldung, Func<CancellationToken, Task<string>> arbeit, bool offen = false) => DdLetzterLauf = DdArbeitKern(d, key, meldung, arbeit, offen);
    async Task DdArbeitKern(ProgramDocument d, string key, string meldung, Func<CancellationToken, Task<string>> arbeit, bool offen)
    {
        if (DdLaeuft(key)) { _progMsg[key] = "Es läuft gerade schon eine Berechnung."; Show(key); return; }
        using var cts = new CancellationTokenSource(); _ddLauf[key] = (cts, d.Id); _ddStand[key] = offen ? -1 : 0; _progMsg[key] = meldung; _progErr.Remove(key); Show(key);
        try { var m = await arbeit(cts.Token); _progMsg[key] = m; }
        catch (OperationCanceledException) { _progMsg[key] = "Abgebrochen. Es wurde nichts gespeichert."; }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException or UnauthorizedAccessException or InvalidDataException or TimeoutException or System.ComponentModel.Win32Exception) { _progMsg[key] = GtFehler(ex); }
        catch (Exception ex) { _progMsg[key] = FriendlyError.Say(ex); } // Hintergrundaufgabe: nie stumm hängen bleiben
        finally { _ddLauf.Remove(key); _ddBalken.Remove(key); _ddZeile.Remove(key); _ddZeileText.Remove(key); DdNachher(key); }
    }
    /// <summary>T-0825k: Was ein laufendes Werkzeug gerade tut, etwa welches Abbild es lädt. Steht unter dem Fortschritt, höchstens zweimal je Sekunde neu.</summary>
    readonly Dictionary<string, string> _ddZeile = new(StringComparer.OrdinalIgnoreCase); readonly Dictionary<string, TextBlock> _ddZeileText = new(StringComparer.OrdinalIgnoreCase);
    Action<string> DdZeilen(string key, Func<string, string?> lesbar)
    {
        var zuletzt = -1000L; var lauf = _ddLauf.TryGetValue(key, out var l) ? l.Cts : null; return z =>
        {
            if (Environment.TickCount64 - Interlocked.Read(ref zuletzt) < 500 || lesbar(z) is not { Length: > 0 } t) return; Interlocked.Exchange(ref zuletzt, Environment.TickCount64);
            _ui.Post(() => { if (!_ddLauf.TryGetValue(key, out var j) || j.Cts != lauf) return; _ddZeile[key] = t; if (_ddZeileText.TryGetValue(key, out var b)) (b.Text, b.IsVisible) = (t, true); });
        };
    }
    public void DdAbbrechen(string key) { if (_ddLauf.TryGetValue(key, out var c)) c.Cts.Cancel(); }
    /// <summary>Fortschritt und „Abbrechen“ über jeder Ansicht, solange etwas läuft. Die Bildansicht zeigt beides selbst.</summary>
    void DdStreifen(Grid g, string key, string prefix, bool selbst) { if (selbst || DdFortschritt(key, prefix) is not { } x) return; x.Margin = new Avalonia.Thickness(0, 0, 0, Raster.A8); var s = new StackPanel { Children = { x } }; if (g.Children.FirstOrDefault(c => Grid.GetRow(c) == 1) is { } plan) { g.Children.Remove(plan); s.Children.Add(plan); } Grid.SetRow(s, 1); g.Children.Add(s); }

    /// <summary>T-0825i: „Abbrechen“ neben dem Fortschritt. Ist es im kleinen Fenster nicht zu sehen, zeigt der Programmkopf eins.</summary>
    readonly Dictionary<string, Button> _ddStopp = new(StringComparer.OrdinalIgnoreCase);
    Button DdKopfAbbrechen(string key)
    {
        var b = GeldKnopf("prog-abbrechen", "Abbrechen", () => DdAbbrechen(key), "Beendet die Berechnung"); b.IsVisible = false; b.Margin = default; b.VerticalAlignment = VerticalAlignment.Center;
        b.LayoutUpdated += (_, _) => { var an = DdLaeuft(key) && _ddStopp.TryGetValue(key, out var s) && !DdZuSehen(s); if (b.IsVisible != an) b.IsVisible = an; }; return b;
    }
    /// <summary>Liegt das Element ganz in allen Flächen, in denen es steckt?</summary>
    static bool DdZuSehen(Control c)
    {
        if (!c.IsEffectivelyVisible || c.Bounds.Width <= 0) return false;
        foreach (var a in c.GetVisualAncestors()) { if (c.TransformToVisual(a) is not { } m) return false; var r = new Rect(c.Bounds.Size).TransformToAABB(m); if (r.X < -2 || r.Y < -2 || r.Right > a.Bounds.Width + 2 || r.Bottom > a.Bounds.Height + 2) return false; }
        return true;
    }

    Control? DdFortschritt(string key, string prefix)
    {
        if (!DdLaeuft(key)) return null; var b = new ProgressBar { Name = prefix + "-fortschritt", Minimum = 0, Maximum = 100, Value = Math.Max(0, _ddStand.GetValueOrDefault(key)) * 100, IsIndeterminate = _ddStand.GetValueOrDefault(key) < 0, Width = 260, Height = 8 }; AutomationProperties.SetName(b, "Fortschritt"); _ddBalken[key] = b;
        var zeile = P(_ddZeile.GetValueOrDefault(key, ""), Muted); (zeile.Name, zeile.IsVisible, zeile.VerticalAlignment) = (prefix + "-zeile", zeile.Text is { Length: > 0 }, VerticalAlignment.Center); _ddZeileText[key] = zeile;
        return new WrapPanel { Children = { b.Also(x => x.Margin = new Avalonia.Thickness(0, 0, 12, 0)), GeldKnopf(prefix + "-abbrechen", "Abbrechen", () => DdAbbrechen(key), "Beendet die Berechnung").Also(x => _ddStopp[key] = x), zeile } };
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

    /// <summary>Alle benutzten Bilder einer GLB-Datei. Die Größen stehen vor dem Entpacken fest: höchstens eine Milliarde Bildpunkte, große Bilder nacheinander, zusammen höchstens 512 MB im Speicher.</summary>
    public static Dictionary<int, Textur?> DdTexturen(GlbDatei g, IEnumerable<int> nr)
    {
        static (int W, int H) Mass(byte[] b) { using var c = SKCodec.Create(new MemoryStream(b)); return c is null ? default : (c.Info.Width, c.Info.Height); }
        var l = nr.Where(i => i >= 0 && i < g.Bilder.Count).Distinct().Select(i => (I: i, M: Mass(g.Bilder[i]))).ToList(); var ges = l.Sum(x => (long)x.M.W * x.M.H); if (ges > 1_000_000_000) throw new InvalidDataException("Die Bilder in der Datei sind zusammen zu groß. Verkleinere sie.");
        var kante = 2048; while (kante > 64 && l.Sum(x => { var f = Math.Min(1.0, (double)kante / Math.Max(1, Math.Max(x.M.W, x.M.H))); return x.M.W * f * x.M.H * f * 4; }) > 512L * 1024 * 1024) kante /= 2;
        return l.AsParallel().WithDegreeOfParallelism(ges > 100_000_000 ? 1 : Math.Clamp(Environment.ProcessorCount, 1, 16)).Select(x => (x.I, T: DdTextur(g.Bilder[x.I], kante))).ToDictionary(x => x.I, x => x.T);
    }
    /// <summary>Rohbild einer GLB-Datei als Textur (mit Deckung), höchstens 2048 Bildpunkte je Kante.</summary>
    static Textur? DdTextur(byte[] bytes, int kante = 2048)
    {
        using var codec = SKCodec.Create(new MemoryStream(bytes)); if (codec is null) return null; int w = codec.Info.Width, h = codec.Info.Height; if (w < 1 || h < 1 || (long)w * h > 70_000_000 || w > 16384 || h > 16384) return null;
        using var roh = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Unpremul)); if (codec.GetPixels(roh.Info, roh.GetPixels()) != SKCodecResult.Success) return null; var f = Math.Min(1.0, (double)kante / Math.Max(w, h)); using var klein = f < 1 ? roh.Resize(new SKImageInfo(Math.Max(1, (int)(w * f)), Math.Max(1, (int)(h * f)), SKColorType.Rgba8888, SKAlphaType.Unpremul), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)) : null;
        var b = klein ?? roh; var px = new byte[b.Width * b.Height * 4]; for (var y = 0; y < b.Height; y++) b.GetPixelSpan().Slice(y * b.RowBytes, b.Width * 4).CopyTo(px.AsSpan(y * b.Width * 4)); return new(b.Width, b.Height, px);
    }

    readonly System.Collections.Concurrent.ConcurrentDictionary<string, List<Netz3>> _ddMoebel = new();
    /// <summary>Ein mitgeliefertes Möbelstück als Netze (Meter, Y oben, Vorderseite +Z).</summary>
    List<Netz3> DdMoebel(string name) => _ddMoebel.GetOrAdd(name, n =>
    {
        using var s = AssetLoader.Open(new Uri($"avares://TrendoOS/Assets/moebel/{n}.glb")); using var m = new MemoryStream(); s.CopyTo(m); return DdNetze(new GlbDatei(m.ToArray()));
    });
    static List<Netz3> DdNetze(GlbDatei g)
    {
        var w = g.Welt(); var bild = g.Bilder.Select(b => DdTextur(b)).ToArray(); return [.. g.Teile.Where(t => t.Haut < 0).Select(t => { var q = t.Material >= 0 ? g.Stoffe[t.Material] : new("", new(.6f), .7f, 0, 0, -1); return new Netz3 { Name = t.Name, P = [.. t.P.Select(p => System.Numerics.Vector3.Transform(p, w[t.Knoten]))], N = [.. t.N.Select(p => System.Numerics.Vector3.Normalize(System.Numerics.Vector3.TransformNormal(p, w[t.Knoten])))], Uv = t.Uv, I = t.I, A = new(q.Farbe, q.Bild >= 0 && q.Bild < bild.Length ? bild[q.Bild] : null, q.Schnitt, Math.Clamp(q.Rau, .15f, 1), q.Metall) }; })];
    }
    /// <summary>RGB-Bild ohne Umweg über PNG, für laufende Ansichten.</summary>
    static WriteableBitmap DdSchnell(int w, int h, byte[] rgb)
    {
        var b = new WriteableBitmap(new Avalonia.PixelSize(w, h), new Avalonia.Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Opaque); using var l = b.Lock(); var z = new byte[w * 4]; for (var y = 0; y < h; y++) { for (int x = 0, q = y * w * 3; x < w; x++, q += 3) { z[x * 4] = rgb[q]; z[x * 4 + 1] = rgb[q + 1]; z[x * 4 + 2] = rgb[q + 2]; z[x * 4 + 3] = 255; } System.Runtime.InteropServices.Marshal.Copy(z, 0, l.Address + y * l.RowBytes, z.Length); } return b;
    }
}
