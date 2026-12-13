using System.Diagnostics;
using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>Etappe „Kreativ &amp; KI“ Teil 3 (T-0614): Videos mit KI, KI-Agenten bauen, KI-Modelle vergleichen, Eigene KI trainieren.
/// Nutzt Vorhandenes: lokale Bild-KI wie „Bilder mit KI“ (<see cref="CoverModel"/>, <see cref="ImageAiKit"/>), FFmpeg (<see cref="FfmpegPath"/>),
/// die eingerichteten KI-Quellen (<see cref="DefaultKiBackends"/> über <see cref="IntelligenceCore"/>), eigene Rollen des KI-Teams (<see cref="AgentCenter.AddCustomRole"/>),
/// Claude über den Zugang der Person (<see cref="ClaudeFromStudioBar"/>) und die kie.ai-Leiste.</summary>
public partial class MainWindow
{
    const string VideoAiKey = "video-ki-programm", AgentsKey = "agenten-bauen-programm", ModelsKey = "modelle-vergleichen-programm", TrainKey = "ki-trainieren-programm";

    private void InitKreativStudios3() { InitVideoAi(); InitAgentsStudio(); InitModels(); InitTrain(); }

    static readonly IBrush WarnBrush = Brush.Parse("#F5A524"), ErrBrush = Brush.Parse("#F87171"), OkBrush = Brush.Parse("#4ADE80");
    static IBrush StatusBrush(string msg) => msg.StartsWith('✕') ? ErrBrush : msg.StartsWith('⚠') ? WarnBrush : msg.StartsWith('✓') ? OkBrush : Muted;

    /// <summary>Feld, das beim Verlassen übernimmt (für Listenzeilen, deren Wert nicht direkt im Dokument liegt).</summary>
    TextBox KrField(string key, string name, string value, string placeholder, Action<string> apply, bool multi = false, double width = double.NaN)
    {
        var t = new TextBox { Name = name, Text = value, PlaceholderText = placeholder, Width = width, AcceptsReturn = multi, TextWrapping = multi ? TextWrapping.Wrap : TextWrapping.NoWrap };
        void Commit() { if ((t.Text ?? "") != value) { var v = t.Text ?? ""; value = v; ProgramRun(key, () => apply(v)); } }
        t.LostFocus += (_, _) => Commit();
        OnEnter(t, Commit);
        return t;
    }

    static string Sha256File(string file) { using var s = File.OpenRead(file); return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(s)); }
    static string Sha256Text(string text) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));

    async Task ClaudeOrHint(string key, string studio, string text)
    {
        if (!await ClaudeFromStudioBar(studio, text)) { _progMsg[key] = "Claude ist gerade nicht verbunden. Unter „KI-Quellen“ verbindest du Claude mit deinem eigenen Zugang."; Show(key); }
    }

    // ---------------- Videos mit KI ----------------

    const string VideoSample = "Ein alter Leuchtturm auf einer Klippe im Morgenlicht, Zoom rein, 5 s, Text: Ein neuer Tag\nMöwen fliegen über das ruhige Meer, Schwenk nach rechts, 4 s\nEin kleines Fischerboot im Hafen, ruhig, 4 s\nSonnenstrahlen auf den Wellen, Zoom raus, 5 s, Text: Guten Morgen";

    const string VideoSampleVoice = "Ein alter Leuchtturm auf einer Klippe im Morgenlicht, Zoom rein, 5 s, Text: Ein neuer Tag, Sprecher: Am Meer beginnt der Tag ganz leise.\nMöwen fliegen über das ruhige Meer, Schwenk nach rechts, 5 s, Sprecher: Die Möwen sind schon wach.\nSonnenstrahlen auf den Wellen, Zoom raus, 5 s, Sprecher: Guten Morgen.";

    static JsonObject VideoDoc(string idea) => new() { ["dir"] = Guid.NewGuid().ToString("N"), ["idea"] = idea, ["format"] = "quer", ["style"] = "foto", ["seed"] = "42", ["scenes"] = new JsonArray(), ["videos"] = new JsonArray() };

    static JsonObject SceneJson(VideoAiKit.Scene s, string source = "", int seed = 0) => new() { ["prompt"] = s.Prompt, ["sec"] = s.Seconds, ["motion"] = s.Motion, ["caption"] = s.Caption, ["speech"] = s.Speech, ["image"] = s.Image, ["clip"] = s.Clip, ["source"] = source, ["seed"] = seed };

    /// <summary>Nur eigene Clips und Tondateien im Ordner dieses Dokuments (höchstens 400 MB).</summary>
    bool VideoOwnMedia(ProgramDocument d, string path)
    {
        if (!KreativSafe.LocalFile(path, 400L * 1024 * 1024)) return false;
        return Path.GetFullPath(path).StartsWith(Path.GetFullPath(VideoDir(d)) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Eigener Bildordner des Dokuments. Die Kennung steht im Dokument, damit die Bilder nach dem Wiederöffnen dazugehören; fremde Werte (Pfade) zählen nicht.</summary>
    string VideoDir(ProgramDocument d) => Path.Combine(_core.DataRoot, "ki-videos", System.Text.RegularExpressions.Regex.IsMatch(d.Text("dir"), "^[0-9a-f]{32}$") ? d.Text("dir") : d.Id);

    /// <summary>Nur Bilder im eigenen Ordner dieses Dokuments (höchstens 25 MB) – eine fremde Projektdatei kann so keine anderen Dateien ins Video ziehen.</summary>
    bool VideoOwn(ProgramDocument d, string path)
    {
        if (!KreativSafe.LocalFile(path, KreativSafe.MaxImageBytes)) return false;
        var own = Path.GetFullPath(VideoDir(d)) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(own, StringComparison.OrdinalIgnoreCase);
    }

    List<VideoAiKit.Scene> VideoScenes(ProgramDocument d) => d.List("scenes").Select(n => n as JsonObject ?? new JsonObject()).Select(o =>
    {
        var motion = Js(o["motion"]); var img = Js(o["image"]); var clip = Js(o["clip"]);
        return new VideoAiKit.Scene(Js(o["prompt"]), Math.Clamp(ProgramDocument.ToNumber(o["sec"], VideoAiKit.DefaultScene), VideoAiKit.MinScene, VideoAiKit.MaxScene),
            VideoAiKit.Motions.Any(m => m.Id == motion) ? motion : "zoom-rein", KreativSafe.Cut(Js(o["caption"]), 200), img.Length > 0 && VideoOwn(d, img) ? img : "",
            KreativSafe.Cut(Js(o["speech"]), VideoAiKit.MaxSpeech), clip.Length > 0 && Path.GetExtension(clip).Equals(".mp4", StringComparison.OrdinalIgnoreCase) && VideoOwnMedia(d, clip) ? clip : "");
    }).ToList();

    static void VideoEditScene(ProgramDocument d, int i, string label, Action<JsonObject> change) =>
        d.Edit(label, x => { if (x["scenes"] is JsonArray a && i >= 0 && i < a.Count && a[i] is JsonObject o) change(o); });

    void VideoPlan(ProgramDocument d)
    {
        if (_videoBusy) throw new InvalidOperationException("Es wird gerade gemalt oder gebaut – einen Moment.");
        var scenes = VideoAiKit.Plan(d.Text("idea"));
        if (scenes.Count == 0) throw new InvalidOperationException("Schreib zuerst, was im Video zu sehen sein soll – je Zeile eine Szene.");
        var old = d.List("scenes").OfType<JsonObject>().ToList();
        // gleiche Beschreibung an gleicher Stelle: das Bild bleibt
        d.Edit("Szenen geplant", x => x["scenes"] = new JsonArray(scenes.Select((s, i) =>
            (JsonNode)(i < old.Count && Js(old[i]["prompt"]) == s.Prompt ? SceneJson(s with { Image = Js(old[i]["image"]), Clip = Js(old[i]["clip"]) }, Js(old[i]["source"]), (int)ProgramDocument.ToNumber(old[i]["seed"], 0)) : SceneJson(s))).ToArray()));
        var total = VideoAiKit.Total(scenes.Select(s => s.Seconds).ToList());
        _progMsg[VideoAiKey] = $"{scenes.Count} Szenen geplant, etwa {total.ToString("0.#", De)} Sekunden." + (total > VideoAiKit.MaxTotal ? " Das ist länger als 60 Sekunden – bitte kürzen." : " Jetzt „Schlüsselbilder malen“ oder eigene Bilder wählen.");
    }

    /// <summary>Tests: Video bauen statt FFmpeg (Argumente, Ziel → erfolgreich?).</summary>
    public static Func<IReadOnlyList<string>, string, bool>? VideoAiFfmpegOverride { get; set; }
    bool _videoBusy;

    /// <summary>Malt jedes fehlende Standbild mit der lokalen Bild-KI – derselbe Weg wie „Bilder mit KI“ (Test: <see cref="ImageAiOverride"/>).</summary>
    public async Task<int> VideoImages(ProgramDocument d)
    {
        if (_videoBusy) { _progMsg[VideoAiKey] = "Es wird schon gearbeitet – einen Moment."; Show(VideoAiKey); return 0; }
        var scenes = VideoScenes(d);
        if (scenes.Count == 0) { _progMsg[VideoAiKey] = "Plane zuerst die Szenen."; Show(VideoAiKey); return 0; }
        var todo = scenes.Select((s, i) => (s, i)).Where(x => x.s.Image.Length == 0).ToList();
        if (todo.Count == 0) { _progMsg[VideoAiKey] = "✓ Jede Szene hat schon ein Bild."; Show(VideoAiKey); return 0; }
        if (todo.FirstOrDefault(x => ImageAiKit.Blocked(x.s.Prompt) is not null) is { s: not null } bad) { _progMsg[VideoAiKey] = $"Szene {bad.i + 1}: {ImageAiKit.Blocked(bad.s.Prompt)}"; Show(VideoAiKey); return 0; }
        var cm = ImageAiOverride is null ? CoverModel() : null;
        if (ImageAiOverride is null && (cm is null || (_opt.Isolated && SdRunOverride is null))) // T-0790: Tests nur mit ersetztem sd-cli
        { _progMsg[VideoAiKey] = "Die Bild-KI ist noch nicht eingerichtet. Oben „Bild-KI einrichten“ öffnet die KI-Bibliothek – oder wähle je Szene ein eigenes Bild."; Show(VideoAiKey); return 0; }
        var fmt = d.Text("format");
        var (w, h) = ImageAiKit.Size(fmt == "hoch" ? "hoch" : fmt == "quadrat" ? "quadrat" : "quer", cm?.Model.Image?.Size ?? 1024); // T-0790: aus den Modelldaten
        var baseSeed = int.TryParse(d.Text("seed"), out var sd) ? sd : 42;
        var style = d.Text("style");
        var dir = VideoDir(d); Directory.CreateDirectory(dir);
        _videoBusy = true; var made = 0; var cancelled = false;
        var bct = BildKiBegin(VideoAiKey, $"Die Bild-KI malt {todo.Count} Szenenbild(er) …"); // T-0790 (M2b): Karte mit „Abbrechen“
        try
        {
            foreach (var (s, i) in todo)
            {
                var seed = ImageAiKit.Seed(baseSeed, i);
                _progMsg[VideoAiKey] = $"Male Bild für Szene {i + 1} ({made + 1} von {todo.Count}) …"; Show(VideoAiKey);
                var png = Path.Combine(dir, $"szene-{i + 1}-{DateTime.Now:yyyyMMdd-HHmmss}-{seed}.png");
                bool ok;
                using (await GpuSlot("bild", "Bild für ein Video"))
                {
                    if (ImageAiOverride is { } o) ok = await o(ImageAiKit.FullPrompt(s.Prompt, style), seed, png, w, h);
                    else
                    {
                        var args = ImageModelArgs(cm!.Value.Model, s.Prompt, style, "", png, w, h, seed);
                        var r = await SdRunMitHinweis(cm.Value.Model, cm.Value.Exe, args, png, w, h, todo.Count - made, t => BildKiSay(VideoAiKey, t), bct); // T-0790 (M2b)
                        if (r.Exit == Cli.Cancelled) { TryDelete(png); cancelled = true; break; }
                        ok = r.Ok;
                    }
                }
                if (!ok || !File.Exists(png)) { _progMsg[VideoAiKey] = "Die Bild-KI hat kein Bild geliefert. Ist die Grafikkarte gerade mit etwas anderem beschäftigt?"; break; }
                ImageAiKit.WriteProvenance(png, new("stable-diffusion.cpp", cm?.Model.Id ?? "test", s.Prompt, style, "", seed, w, h, DateTime.UtcNow, "", License: cm?.Model.License));
                VideoEditScene(d, i, "Bild gemalt", o => { if (Js(o["prompt"]) == s.Prompt) { o["image"] = png; o["source"] = "ki"; o["seed"] = seed; } });
                made++;
            }
            if (made > 0)
            {
                _core.Audit.Append(Principal.LocalOwner.Name, "video-ki.bilder", $"{made} Bilder");
                if (made == todo.Count) _progMsg[VideoAiKey] = $"✓ {made} Bild(er) fertig. Jetzt „Video bauen“." + (cm?.Model.Image?.LicenseNotice is { } lic ? " " + lic : "");
            }
            if (cancelled) _progMsg[VideoAiKey] = $"Abgebrochen – {made} Szenenbild(er) sind fertig, der Rest wurde nicht gemalt.";
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { _progMsg[VideoAiKey] = ex.Message; }
        finally { _videoBusy = false; BildKiEnd(); Show(VideoAiKey); }
        return made;
    }

    /// <summary>Eigenes Bild für eine Szene: wird in den Ordner des Dokuments kopiert, das Original bleibt unberührt.</summary>
    public async Task VideoOwnImage(ProgramDocument d, int i)
    {
        if (await PickMediaFile("video-bild", "Bild (PNG oder JPEG)", ["*.png", "*.jpg", "*.jpeg"]) is not { } f) return;
        ProgramRun(VideoAiKey, () =>
        {
            if (!KreativSafe.LocalFile(f, KreativSafe.MaxImageBytes)) throw new ArgumentException("Bitte ein Bild auf diesem Rechner wählen (höchstens 25 MB).");
            var ext = Path.GetExtension(f).ToLowerInvariant();
            if (ext is not (".png" or ".jpg" or ".jpeg")) throw new ArgumentException("Bitte ein PNG- oder JPEG-Bild.");
            var dir = VideoDir(d); Directory.CreateDirectory(dir);
            var dst = Path.Combine(dir, $"eigen-{i + 1}-{DateTime.Now:yyyyMMdd-HHmmss-fff}{ext}");
            File.Copy(f, dst, overwrite: false);
            VideoEditScene(d, i, "Eigenes Bild", o => { o["image"] = dst; o["source"] = "eigen"; o["seed"] = 0; });
            _progMsg[VideoAiKey] = $"Szene {i + 1}: eigenes Bild übernommen.";
        });
    }

    /// <summary>Einblendung als durchsichtiges Bild in Videogröße: dunkler Streifen unten mit weißer Schrift. Bleibt beim Zoomen ruhig stehen.</summary>
    static void VideoCaptionPng(string text, int w, int h, string file)
    {
        // T-0699: direkt mit SkiaSharp gezeichnet (ohne Oberfläche) – gleiche Wirkung, läuft auch ohne Bildschirm und im Hintergrund
        var size = (float)Math.Max(18, Math.Min(w, h) / 16.0);
        using var font = new SkiaSharp.SKFont(SkiaSharp.SKTypeface.FromFamilyName("Segoe UI", SkiaSharp.SKFontStyle.Bold) ?? SkiaSharp.SKTypeface.Default, size);
        using var white = new SkiaSharp.SKPaint { Color = SkiaSharp.SKColors.White, IsAntialias = true };
        using var band = new SkiaSharp.SKPaint { Color = new SkiaSharp.SKColor(0, 0, 0, 0xA6), IsAntialias = true };
        var maxW = w * 0.88f - size * 1.6f;
        var lines = new List<string>(); var cur = "";
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var next = cur.Length == 0 ? word : cur + " " + word;
            if (cur.Length > 0 && font.MeasureText(next) > maxW) { lines.Add(cur); cur = word; } else cur = next;
        }
        if (cur.Length > 0) lines.Add(cur);
        var lineH = size * 1.25f; var textW = lines.Count == 0 ? 0 : lines.Max(l => font.MeasureText(l));
        float bw = textW + size * 1.6f, bh = lines.Count * lineH + size * 0.8f, bx = (w - bw) / 2, by = h - h * 0.08f - bh;
        using var bmp = new SkiaSharp.SKBitmap(w, h, SkiaSharp.SKColorType.Rgba8888, SkiaSharp.SKAlphaType.Premul);
        using (var c = new SkiaSharp.SKCanvas(bmp))
        {
            c.Clear(SkiaSharp.SKColors.Transparent);
            c.DrawRoundRect(new SkiaSharp.SKRect(bx, by, bx + bw, by + bh), size / 3, size / 3, band);
            for (var i = 0; i < lines.Count; i++)
                c.DrawText(lines[i], w / 2f, by + size * 0.4f + lineH * i + size, SkiaSharp.SKTextAlign.Center, font, white);
        }
        using var img = SkiaSharp.SKImage.FromBitmap(bmp); using var data = img.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        using var fs = File.Create(file); data.SaveTo(fs);
    }

    /// <summary>Baut das MP4 mit FFmpeg: Kamerafahrt je Szene, Überblendung, Einblendungen. Nie überschreiben, Herkunftsnachweis daneben.</summary>
    public async Task<string?> VideoBuild(ProgramDocument d, string? output = null)
    {
        if (_videoBusy) { _progMsg[VideoAiKey] = "Es wird schon gearbeitet – einen Moment."; Show(VideoAiKey); return null; }
        var ff = VideoAiFfmpegOverride is null ? FfmpegPath : "ffmpeg";
        if (ff is null) { _progMsg[VideoAiKey] = "Für das Video fehlt FFmpeg. Du richtest es im Studio „Videos schneiden“ mit einem Klick ein."; Show(VideoAiKey); return null; }
        var scenes = VideoScenes(d);
        var sources = d.List("scenes").Select(n => Js((n as JsonObject)?["source"]) is { Length: > 0 } x ? x : "eigen").ToList(); // vor dem Start festhalten
        var problems = VideoAiKit.Check(scenes, needImages: true).Where(x => x.StartsWith('✕') || x.Contains("Noch kein Bild", StringComparison.Ordinal)).ToList();
        if (problems.Count > 0) { _progMsg[VideoAiKey] = problems[0].TrimStart('✕', '⚠', ' '); Show(VideoAiKey); return null; }
        var (w, h) = VideoAiKit.Size(d.Text("format"));
        output ??= Path.Combine(_core.DataRoot, "ki-videos", $"{AnimFileName(d.Title)}-{DateTime.Now:yyyyMMdd-HHmmss}.mp4");
        if (!KreativSafe.LocalPath(output)) { _progMsg[VideoAiKey] = "Bitte einen Speicherort auf diesem Rechner."; Show(VideoAiKey); return null; }
        if (File.Exists(output) || File.Exists(output + ".json")) { _progMsg[VideoAiKey] = "Diese Videodatei gibt es schon – sie wird nicht überschrieben."; Show(VideoAiKey); return null; }
        var tmp = Path.Combine(Path.GetTempPath(), "trendo-videoki-" + Guid.NewGuid().ToString("N")[..8]);
        _videoBusy = true; _progMsg[VideoAiKey] = "Video entsteht …"; Show(VideoAiKey);
        try
        {
            Directory.CreateDirectory(tmp); Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            var clips = new List<VideoAiKit.Clip>();
            for (var i = 0; i < scenes.Count; i++)
            {
                string? cap = null;
                if (scenes[i].Caption.Length > 0) { cap = Path.Combine(tmp, $"text-{i + 1}.png"); VideoCaptionPng(scenes[i].Caption, w, h, cap); }
                clips.Add(new(scenes[i].Image, scenes[i].Seconds, scenes[i].Motion, cap, scenes[i].Clip.Length > 0 ? scenes[i].Clip : null));
            }
            // Ton: Sprecher je Szene (lokale Stimme), Musik darunter; Untertitel aus den Sprechertexten
            var (voices, voiceNote) = await VideoVoices(d, scenes);
            var music = d.Text("music") is { Length: > 0 } mu && VideoOwnMedia(d, mu) ? mu : null;
            string? srt = null;
            if (scenes.Any(s => s.Speech.Length > 0)) { srt = Path.Combine(tmp, "untertitel.srt"); await File.WriteAllTextAsync(srt, VideoAiKit.Srt(scenes)); }
            var args = VideoAiKit.FfmpegArgs(clips, w, h, output, voices.Count > 0 || music is not null ? new VideoAiKit.Sound(voices, music) : null, srt);
            bool ok; var err = "";
            if (VideoAiFfmpegOverride is { } o) ok = o(args, output);
            else
            {
                var psi = new ProcessStartInfo(ff) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
                foreach (var a in args) psi.ArgumentList.Add(a);
                using var p = Process.Start(psi) ?? throw new InvalidOperationException("FFmpeg ließ sich nicht starten.");
                using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(15));
                try { err = await p.StandardError.ReadToEndAsync(limit.Token); await p.WaitForExitAsync(limit.Token); ok = p.ExitCode == 0; }
                catch (OperationCanceledException) { try { p.Kill(true); } catch (InvalidOperationException) { } ok = false; err = "FFmpeg hat zu lange gebraucht und wurde beendet."; }
            }
            if (!ok || !File.Exists(output))
            {
                var last = err.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "";
                _progMsg[VideoAiKey] = "FFmpeg konnte das Video nicht schreiben." + (last.Length > 0 ? " " + KreativSafe.Cut(last, 200) : "");
                return null;
            }
            // T-0790 (N4): bei KI-Szenenbildern Modell und Lizenz aus deren Herkunftsnachweis übernehmen
            var src = scenes.Select((s, i) =>
            {
                var kind = s.Clip.Length > 0 ? "ki-video" : i < sources.Count ? sources[i] : "eigen";
                var (model, license) = kind == "ki" && s.Image.Length > 0 ? ImageAiKit.ProvenanceOf(s.Image) : (null, null);
                return new VideoAiKit.SceneSource(s.Prompt, s.Seconds, s.Motion, s.Caption, kind, Sha256File(s.Clip.Length > 0 ? s.Clip : s.Image), model, license);
            }).ToList();
            var gen = "Trendo OS – Videos mit KI (FFmpeg: " + (scenes.Any(s => s.Clip.Length > 0) ? "KI-Videoclips Wan 2.2 und " : "") + "Schlüsselbilder mit Kamerafahrt" + (voices.Count > 0 ? ", Sprecher Piper" : "") + (music is not null ? ", Musik" : "") + (srt is not null ? ", Untertitel" : "") + ")";
            VideoAiKit.WriteProvenance(output, new(gen, src, w, h, VideoAiKit.Total(scenes.Select(s => s.Seconds).ToList()), DateTime.UtcNow, "", src.Any(s => s.Source is "ki" or "ki-video")));
            if (srt is not null && !File.Exists(Path.ChangeExtension(output, ".srt"))) File.Copy(srt, Path.ChangeExtension(output, ".srt"));
            d.Edit("Video gebaut", x => { if (x["videos"] is not JsonArray a) x["videos"] = a = []; a.Add(output); });
            _core.Audit.Append(Principal.LocalOwner.Name, "video-ki.video", $"{scenes.Count} Szenen {w}x{h}");
            _progMsg[VideoAiKey] = "✓ Video fertig: " + output + voiceNote;
            NotifyFileResult(_progMsg[VideoAiKey]);
            return output;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or ArgumentException or System.ComponentModel.Win32Exception) { _progMsg[VideoAiKey] = ex.Message; return null; }
        finally { _videoBusy = false; try { Directory.Delete(tmp, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } Show(VideoAiKey); }
    }

    /// <summary>Nur eigene fertige Videos (im Video-Ordner von Trendo).</summary>
    List<string> VideoList(ProgramDocument d)
    {
        var own = Path.GetFullPath(Path.Combine(_core.DataRoot, "ki-videos")) + Path.DirectorySeparatorChar;
        return d.List("videos").Select(Js).Where(p => p.Length > 0 && KreativSafe.LocalFile(p) && Path.GetFullPath(p).StartsWith(own, StringComparison.OrdinalIgnoreCase)
            && Path.GetExtension(p).Equals(".mp4", StringComparison.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>Echte KI-Videoclips (Kling) gibt es nur über das eigene kie.ai-Konto: öffnet das kie.ai-Feld oben in der Leiste.</summary>
    void VideoKie()
    {
        var b = this.GetVisualDescendants().OfType<Button>().FirstOrDefault(x => x.Name == "auftrag-kie" && x.IsEffectivelyVisible);
        if (b?.Flyout is { } fl) { fl.ShowAt(b); _progMsg[VideoAiKey] = "Im kie.ai-Feld „Video“ wählen (Kling). Das kostet Guthaben auf deinem eigenen kie.ai-Konto."; }
        else _progMsg[VideoAiKey] = "Echte KI-Videoclips (Kling) gibt es über dein eigenes kie.ai-Konto: oben in der Leiste „kie.ai“ → „Video“. Das ist kostenpflichtig und freiwillig.";
    }

    private void InitVideoAi() => RegisterProgram(FachTabs, new ProgramSpec(VideoAiKey, "STUDIO-VIDEOAI-01", "Videos mit KI")
    {
        Sentence = "Kurze Videos aus einer Beschreibung: Szenen planen, Schlüsselbilder lokal malen, daraus eine Bildfolge mit Kamerafahrt und Überblendung – einzelne Szenen auf Wunsch als echtes KI-Video (Wan 2.2) –, mit Sprecher, Musik und Untertiteln als MP4, höchstens 60 Sekunden.",
        Folder = "KI-Videos",
        ScrollWorkspace = true,
        Templates =
        [
            new("leer", "Neues Video", "Szenen selbst beschreiben", () => VideoDoc("")),
            new("beispiel", "Beispiel: Morgen am Meer", "Vier Szenen mit Einblendungen", () => VideoDoc(VideoSample)),
            new("beispiel-ton", "Beispiel mit Sprecher", "Drei Szenen mit Sprecher und Untertiteln", () => VideoDoc(VideoSampleVoice)),
        ],
        Ribbon =
        [
            ("Video", [
                new ProgramCmd("video-plan", "Szenen planen", VideoPlan, Primary: true, Tip: "Eine Szene je Zeile (oder je Absatz). Dauer „5 s“, Bewegung „Zoom rein“, „Text: …“ und „Sprecher: …“ werden erkannt."),
                new ProgramCmd("video-images", "Schlüsselbilder malen", d => _ = VideoImages(d), Tip: "Malt fehlende Schlüsselbilder mit der lokalen Bild-KI – wie im Studio „Bilder mit KI“."),
                new ProgramCmd("video-build", "Video bauen", d => _ = VideoBuild(d), Tip: "Braucht FFmpeg. Kamerafahrt oder KI-Clip je Szene, Überblendung, Einblendungen, Sprecher, Musik und Untertitel."),
                new ProgramCmd("video-setup", "Bild-KI einrichten", d => Show("ki-bibliothek"), Tip: "Öffnet die KI-Bibliothek."),
            ]),
            ("Ton", [
                new ProgramCmd("video-music", "Musik wählen …", d => _ = VideoMusicPick(d), Tip: "Eigene Musikdatei – läuft leise unter dem Sprecher."),
                new ProgramCmd("video-music-off", "Musik entfernen", d => d.Set("music", "", "Musik entfernt")),
            ]),
            ("Format", VideoAiKit.Formats.Select(f => new ProgramCmd("video-format-" + f.Id, f.Label, d => d.Set("format", f.Id, "Format " + f.Label))).ToList()),
            ("Stil", ImageAiKit.Styles.Where(s => s.Id is "foto" or "illustration" or "aquarell" or "3d").Select(s => new ProgramCmd("video-style-" + s.Id, s.Label, d => d.Set("style", s.Id, "Stil " + s.Label))).ToList()),
            ("KI", [
                new ProgramCmd("video-claude", "Szenen mit Claude verbessern", d => _ = ClaudeOrHint(VideoAiKey, "STUDIO-VIDEOAI-01", "Verbessere diesen Szenenplan für ein kurzes Video (höchstens 60 Sekunden). Schreib je Zeile eine Szene mit Bildbeschreibung, Dauer („5 s“), Bewegung (Zoom rein, Zoom raus, Schwenk nach links/rechts, ruhig) und optional „Text: …“. Keine echten Personen, keine fremden Marken:\n\n" + KreativSafe.Cut(d.Text("idea"), 6000)), Tip: "Nutzt deinen Claude-Zugang. Du entscheidest, was übernommen wird."),
                new ProgramCmd("video-kie", "Echter KI-Clip (kie.ai)", d => VideoKie(), Tip: "Bewegte KI-Clips (Kling) über dein eigenes kie.ai-Konto – kostenpflichtig, freiwillig."),
            ]),
        ],
        GroupLevels = new() { ["Stil"] = 1, ["KI"] = 1 },
        Exports =
        [
            new("mp4", "Neuestes Video (.mp4)", ".mp4", (d, f) => { var v = VideoList(d).LastOrDefault() ?? throw new InvalidOperationException("Noch kein Video gebaut."); File.Copy(v, f, true); if (File.Exists(v + ".json")) File.Copy(v + ".json", f + ".json", true); return f; }) { Targets = (d, f) => VideoList(d).LastOrDefault() is { } v && File.Exists(v + ".json") ? [f, f + ".json"] : [f] }, // T-0813 K1 (S1): Begleitdatei
            new("plan", "Szenenplan (.md)", ".md", (d, f) => { File.WriteAllText(f, VideoAiKit.PlanText(VideoScenes(d), d.Title)); return f; }),
        ],
        Workspace = VideoAiWorkspace,
        Properties = VideoAiProperties,
        Status = d => { var s = VideoScenes(d); return $"{s.Count} Szenen · {VideoAiKit.Total(s.Select(x => x.Seconds).ToList()).ToString("0.#", De)} s · {s.Count(x => x.Image.Length > 0)} Bilder · {s.Count(x => x.Clip.Length > 0)} KI-Clips · " + (FfmpegPath is not null || VideoAiFfmpegOverride is not null ? "FFmpeg bereit" : "FFmpeg fehlt"); },
        Help = "1. Beschreibe das Video: je Zeile eine Szene, z. B. „Ein Leuchtturm im Morgenlicht, Zoom rein, 5 s, Text: Guten Morgen, Sprecher: Am Meer beginnt der Tag.“ 2. „Szenen planen“. 3. „Schlüsselbilder malen“ (lokale Bild-KI) oder je Szene ein eigenes Bild wählen. 4. Optional je Szene „Mit Video-KI bewegen“: aus dem Schlüsselbild entsteht ein echter KI-Clip (Wan 2.2, lokal, einige Minuten je Szene). Sonst bewegt sich die Kamera über das Bild (Zoom, Schwenk). 5. Optional Musik wählen. 6. „Video bauen“ – mit Sprecher (lokale Stimme), Musik und Untertiteln, höchstens 60 Sekunden. Keine echten Personen, keine fremden Marken. Neben jedem Bild, Clip und Video liegt ein Herkunftsnachweis.",
    }, "video ki", "videos mit ki", "ki video", "video erzeugen", "text zu video", "ken burns", "diashow video", "kurzvideo", "erklärvideo", "kling");

    Control VideoAiWorkspace(ProgramDocument d)
    {
        var sp = new StackPanel { Name = "video-workspace", Spacing = 12, Margin = new Thickness(4, 0, 10, 4) };
        var idea = KrBox(d, "idea", "video-idea", "Je Zeile eine Szene, z. B. „Ein Leuchtturm im Morgenlicht, Zoom rein, 5 s, Text: Guten Morgen“", true);
        idea.MinHeight = 110;
        var hasScenes = VideoScenes(d).Count > 0;
        var plan = new Button { Name = "video-go-plan", Content = hasScenes ? "Szenen neu planen" : "Szenen planen", Padding = new Thickness(16, 7), IsEnabled = !_videoBusy };
        if (!hasScenes) plan.Classes.Add("accent"); // genau eine goldene Hauptaktion: erst planen, danach „Video bauen“
        plan.Click += (_, _) => ProgramRun(VideoAiKey, () => VideoPlan(d));
        sp.Children.Add(KrCard(new StackPanel { Spacing = 8, Children = { H("Was soll im Video zu sehen sein?", 14), idea, plan } }, "video-idea-card"));

        var scenes = VideoScenes(d);
        if (scenes.Count == 0) { sp.Children.Add(P("Noch keine Szenen. Beschreibung eintragen und „Szenen planen“.", Muted, 12)); return sp; }
        var total = VideoAiKit.Total(scenes.Select(s => s.Seconds).ToList());
        var list = new StackPanel { Name = "video-scenes", Spacing = 10 };
        list.Children.Add(H($"{scenes.Count} Szenen · {total.ToString("0.#", De)} von höchstens {VideoAiKit.MaxTotal:0} Sekunden", 14));
        list.Children.Add(new ProgressBar { Name = "video-length", Minimum = 0, Maximum = VideoAiKit.MaxTotal, Value = Math.Min(total, VideoAiKit.MaxTotal), Height = 6 });
        for (var i = 0; i < scenes.Count; i++)
        {
            var idx = i; var s = scenes[i];
            Control thumb;
            if (s.Image.Length > 0)
            {
                var img = new Image { Stretch = Stretch.UniformToFill, Width = 160, Height = 90 };
                try { using var fs = File.OpenRead(s.Image); img.Source = Bitmap.DecodeToWidth(fs, 320); }
                catch (Exception ex) when (ex is IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException) { }
                thumb = new Border { CornerRadius = new CornerRadius(6), ClipToBounds = true, Child = img };
            }
            else thumb = new Border { Width = 160, Height = 90, CornerRadius = new CornerRadius(6), Background = Brush.Parse("#0A0F1A"), Child = new TextBlock { Text = "noch kein Bild", Foreground = Muted, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            var prompt = KrField(VideoAiKey, $"video-s{idx}-prompt", s.Prompt, "Bildbeschreibung", v => VideoEditScene(d, idx, "Beschreibung", o => { if (o["prompt"]?.ToString() != v) { o["prompt"] = v; if (Js(o["source"]) == "ki") { o["image"] = ""; o["source"] = ""; } } }));
            var sec = KrField(VideoAiKey, $"video-s{idx}-sec", s.Seconds.ToString("0.#", CultureInfo.InvariantCulture), "s", v =>
            {
                if (!double.TryParse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var x) || x < VideoAiKit.MinScene || x > VideoAiKit.MaxScene) throw new FormatException($"Dauer zwischen {VideoAiKit.MinScene:0} und {VideoAiKit.MaxScene:0} Sekunden.");
                VideoEditScene(d, idx, "Dauer", o => o["sec"] = Math.Round(x, 1));
            }, width: 64);
            var motion = new ComboBox { Name = $"video-s{idx}-motion", ItemsSource = VideoAiKit.Motions.Select(m => m.Label).ToList(), SelectedIndex = Math.Max(0, VideoAiKit.Motions.ToList().FindIndex(m => m.Id == s.Motion)), MinWidth = 170 };
            motion.SelectionChanged += (_, _) => { var m = VideoAiKit.Motions[Math.Max(0, motion.SelectedIndex)].Id; if (m != s.Motion) ProgramRun(VideoAiKey, () => VideoEditScene(d, idx, "Bewegung", o => o["motion"] = m)); };
            var caption = KrField(VideoAiKey, $"video-s{idx}-caption", s.Caption, "Einblendung (optional)", v => VideoEditScene(d, idx, "Einblendung", o => o["caption"] = KreativSafe.Cut(v, 200)));
            var speech = KrField(VideoAiKey, $"video-s{idx}-speech", s.Speech, "Sprechertext (optional) – wird gesprochen und als Untertitel gezeigt", v => VideoEditScene(d, idx, "Sprechertext", o => o["speech"] = KreativSafe.Cut(v, VideoAiKit.MaxSpeech)), multi: true);
            var own = new Button { Name = $"video-s{idx}-own", Content = "Eigenes Bild …", Padding = new Thickness(8, 3) };
            own.Click += (_, _) => _ = VideoOwnImage(d, idx);
            var del = new Button { Name = $"video-s{idx}-del", Content = "Entfernen", Padding = new Thickness(8, 3), IsEnabled = !_videoBusy };
            del.Click += (_, _) => ProgramRun(VideoAiKey, () => d.Edit("Szene entfernt", x => { if (x["scenes"] is JsonArray a && idx < a.Count) a.RemoveAt(idx); }));
            var row2 = new WrapPanel { Children = { sec, new TextBlock { Text = "s", Foreground = Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 12, 0) }, motion, new Border { Width = 8 }, own, new Border { Width = 6 }, del } };
            if (s.Image.Length > 0 && VideoMoveReady)
            {
                var mv = new Button { Name = $"video-s{idx}-move", Content = s.Clip.Length > 0 ? "Neu bewegen" : "Mit Video-KI bewegen", Padding = new Thickness(8, 3), IsEnabled = !_videoBusy, Margin = new Thickness(6, 0, 0, 0) };
                ToolTip.SetTip(mv, "Aus dem Schlüsselbild entsteht ein echter KI-Clip (Wan 2.2, lokal) – einige Minuten.");
                mv.Click += (_, _) => _ = VideoMoveScene(d, idx);
                row2.Children.Add(mv);
            }
            if (s.Clip.Length > 0)
            {
                var still = new Button { Name = $"video-s{idx}-still", Content = "Wieder Kamerafahrt", Padding = new Thickness(8, 3), IsEnabled = !_videoBusy, Margin = new Thickness(6, 0, 0, 0) };
                still.Click += (_, _) => ProgramRun(VideoAiKey, () => VideoEditScene(d, idx, "Kamerafahrt", o => o["clip"] = ""));
                var play = new Button { Name = $"video-s{idx}-play", Content = "Clip abspielen", Padding = new Thickness(8, 3), Margin = new Thickness(6, 0, 0, 0) }; var cp = s.Clip;
                play.Click += (_, _) => Launch(cp);
                row2.Children.Add(still); row2.Children.Add(play);
            }
            var kind = new TextBlock { Name = $"video-s{idx}-kind", Text = $"Szene {idx + 1} · {VideoAiKit.Kind(s)}" + (s.Image.Length > 0 && s.Clip.Length == 0 ? Js((d.List("scenes")[idx] as JsonObject)?["source"]) == "eigen" ? " (eigenes Bild)" : " (KI-Bild)" : ""), Foreground = s.Clip.Length > 0 ? Brush.Parse("#E5B53A") : Text, FontWeight = FontWeight.SemiBold };
            var right = new StackPanel { Spacing = 6, Children = { kind, prompt, row2, caption, speech } };
            if (s.Image.Length > 0 && s.Clip.Length == 0) right.Children.Add(VideoMotionStrip(s.Image, s.Motion, idx));
            list.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,14,*"), Children = { thumb, Pos(right, 2) } });
        }
        sp.Children.Add(KrCard(list, "video-scenes-card"));
        var checks = VideoAiKit.Check(scenes, needImages: true);
        if (checks.Count > 0)
        {
            var cp = new StackPanel { Name = "video-checks", Spacing = 2 };
            foreach (var c in checks) cp.Children.Add(P(c, StatusBrush(c), 12));
            sp.Children.Add(cp);
        }
        var actions = new WrapPanel();
        var paint = new Button { Name = "video-go-images", Content = _videoBusy ? "Arbeitet …" : "Schlüsselbilder malen", Padding = new Thickness(14, 6), IsEnabled = !_videoBusy };
        paint.Click += (_, _) => _ = VideoImages(d);
        var build = new Button { Name = "video-go-build", Content = _videoBusy ? "Arbeitet …" : "Video bauen", Padding = new Thickness(14, 6), Margin = new Thickness(8, 0, 0, 0), IsEnabled = !_videoBusy };
        build.Classes.Add("accent");
        build.Click += (_, _) => _ = VideoBuild(d);
        var music = new Button { Name = "video-go-music", Content = d.Text("music").Length > 0 ? "Andere Musik …" : "Musik wählen …", Padding = new Thickness(14, 6), Margin = new Thickness(8, 0, 0, 0), IsEnabled = !_videoBusy };
        music.Click += (_, _) => _ = VideoMusicPick(d);
        actions.Children.Add(paint); actions.Children.Add(build); actions.Children.Add(music);
        sp.Children.Add(actions);
        // ehrlich: was bewegt sich wie, was ist für Ton und KI-Video eingerichtet
        var info = new StackPanel { Name = "video-tools", Spacing = 3 };
        var voices = scenes.Count(x => x.Speech.Length > 0);
        info.Children.Add(P((VideoMoveReady ? "✓ Video-KI (Wan 2.2) eingerichtet: Szenen mit „Mit Video-KI bewegen“ werden echte KI-Clips. " : "– Ohne Video-KI-Modell bewegt sich die Kamera über die Schlüsselbilder (Zoom, Schwenk, Überblendung) – das ist eine Bildfolge mit Kamerafahrt, kein KI-Video. ")
            + $"{scenes.Count(x => x.Clip.Length > 0)} von {scenes.Count} Szenen sind KI-Clips.", VideoMoveReady ? K4Good : Muted, 12));
        info.Children.Add(P(voices == 0 ? "Sprecher: keiner (je Szene „Sprechertext“ eintragen)." : VideoVoiceReady ? $"✓ Sprecher: {voices} Szene(n) mit lokaler Stimme, dazu Untertitel." : $"– Sprecher: {voices} Szene(n) mit Text, aber keine Stimme eingerichtet (KI-Bibliothek → „Vorlesen“). Untertitel kommen trotzdem.", voices > 0 && VideoVoiceReady ? K4Good : Muted, 12));
        info.Children.Add(P(d.Text("music") is { Length: > 0 } mu ? "✓ Musik: " + Path.GetFileName(mu) : "Musik: keine (optional).", d.Text("music").Length > 0 ? K4Good : Muted, 12));
        if (!VideoMoveReady) info.Children.Add(Nav2("Video-KI in der KI-Bibliothek …", "ki-bibliothek"));
        sp.Children.Add(KrCard(info, "video-tools-card"));
        var videos = VideoList(d);
        if (videos.Count > 0)
        {
            var vp = new StackPanel { Name = "video-done", Spacing = 4, Children = { H("Fertige Videos", 14) } };
            foreach (var (v, n) in videos.AsEnumerable().Reverse().Take(10).Select((v, n) => (v, n)))
            {
                var play = new Button { Name = $"video-play-{n}", Content = "Abspielen", Padding = new Thickness(8, 3) }; var path = v;
                play.Click += (_, _) => Launch(path);
                var folder = new Button { Name = $"video-folder-{n}", Content = "Ordner öffnen", Padding = new Thickness(8, 3), Margin = new Thickness(6, 0, 0, 0) };
                folder.Click += (_, _) => RevealInFolder(path);
                vp.Children.Add(new DockPanel { Children = { new StackPanel { [DockPanel.DockProperty] = Avalonia.Controls.Dock.Right, Orientation = Orientation.Horizontal, Children = { play, folder } }, new TextBlock { Text = Path.GetFileName(v), Foreground = Text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis } } });
            }
            sp.Children.Add(KrCard(vp));
        }
        return sp;
    }

    Control VideoAiProperties(ProgramDocument d)
    {
        var sp = new StackPanel { Spacing = 4 };
        var fmt = VideoAiKit.Formats.FirstOrDefault(f => f.Id == d.Text("format")); if (fmt.Id is null) fmt = VideoAiKit.Formats[0];
        var style = ImageAiKit.Styles.FirstOrDefault(s => s.Id == d.Text("style")) ?? ImageAiKit.Styles[0];
        sp.Children.Add(P($"Format: {fmt.Label} ({fmt.W} × {fmt.H}) · Stil: {style.Label}", Text, 12));
        sp.Children.Add(P("Startwert (gleich = gleiche Bilder)", null, 11)); sp.Children.Add(KrBox(d, "seed", "video-p-seed", "42"));
        sp.Children.Add(H("Regeln", 13));
        sp.Children.Add(P("Keine echten Personen, keine fremden Marken, Logos oder bekannte Figuren. Videos mit KI-Bildern als solche kennzeichnen, wenn du sie veröffentlichst.", Muted, 11));
        sp.Children.Add(P($"Jede Szene {VideoAiKit.MinScene:0}–{VideoAiKit.MaxScene:0} s, zusammen höchstens {VideoAiKit.MaxTotal:0} s. Überblendung {VideoAiKit.Fade.ToString("0.#", De)} s.", Muted, 11));
        return sp;
    }

    // ---------------- KI-Agenten bauen ----------------

    static JsonObject AgentDoc(AgentBlueprint a, string goal = "") => new()
    {
        ["name"] = a.Name, ["description"] = a.Description, ["instructions"] = a.Instructions, ["tools"] = new JsonArray(a.Tools.Select(t => (JsonNode)t).ToArray()),
        ["examples"] = a.Examples, ["limits"] = a.Limits, ["probe"] = "", ["studio"] = "STUDIO-AGENTS-01",
        // T-0698: Lauf in Trendo – Ziel, Trendo-Werkzeuge, Modell, Grenzen
        ["goal"] = goal, ["runtools"] = new JsonArray("lesen", "schreiben"), ["model"] = "", ["maxsteps"] = "12", ["maxmin"] = "10",
    };

    /// <summary>T-0698: Agent für den Lauf in Trendo aus dem Dokument. Ältere Dokumente ohne Lauf-Felder bekommen „lesen + schreiben“, 12 Schritte, 10 Minuten.</summary>
    static AgentDefinition AgentDefOf(ProgramDocument d)
    {
        var old = d.Text("maxsteps").Length == 0;
        List<string> tools = old ? ["lesen", "schreiben"] : d.List("runtools").Select(Js).Where(t => t.Length > 0).Distinct().ToList();
        var name = d.Text("name").Trim();
        var instr = d.Text("instructions").Trim() + (d.Text("limits").Trim() is { Length: > 0 } lim ? "\n\nGrenzen:\n" + lim : "");
        return new AgentDefinition
        {
            Id = AgentBlueprint.Slug(name), Name = name, Goal = d.Text("goal").Trim(), Instructions = instr, Tools = tools, Model = d.Text("model"),
            MaxSteps = int.TryParse(d.Text("maxsteps", "12"), out var s) ? s : -1, MaxMinutes = int.TryParse(d.Text("maxmin", "10"), out var m) ? m : -1,
        };
    }

    /// <summary>T-0698: „Agent starten“ – erst prüfen und speichern (Fehler als Meldung), dann im Hintergrund laufen lassen; das Protokoll erscheint live rechts.</summary>
    void AgentStart(ProgramDocument d)
    {
        if (AgentRunning) throw new InvalidOperationException("Es läuft schon ein Agent. Erst „Stopp“ oder warten.");
        var def = AgentDefOf(d);
        if (def.Name.Length == 0) throw new InvalidOperationException("Gib dem Agenten oben einen Kurznamen.");
        if (def.Goal.Length == 0) throw new InvalidOperationException("Schreib unter „Ziel des Laufs“, was der Agent erreichen soll.");
        def = Agents.SaveDefinition(def);
        _progMsg[AgentsKey] = $"Agent „{def.Name}“ läuft – das Protokoll steht rechts. Mit „Stopp“ hältst du ihn an.";
        AgentTask0 = AgentRunUi(def);
    }

    /// <summary>Für Tests: der zuletzt gestartete Lauf aus „KI-Agenten bauen“.</summary>
    public Task? AgentTask0 { get; private set; }

    async Task AgentRunUi(AgentDefinition def)
    {
        try
        {
            var task = StartAgentAsync(def, AgentsKey); Show(AgentsKey);
            var r = await task;
            _progMsg[AgentsKey] = (r.State == AgentRunState.Fertig ? "✓ " : "⚠ ") + $"Agent {AgentCenter.StateLabel(r.State)} nach {r.Steps} Schritten. Ergebnis im Projekt: {r.ResultFile}";
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or ProjectIsolationException or IOException) { _progMsg[AgentsKey] = "✕ " + FriendlyError.Say(ex); }
        Show(AgentsKey);
    }

    /// <summary>Gespeicherten Agenten ins offene Dokument laden (Lauf-Felder und Anweisungen).</summary>
    static void AgentLoad(ProgramDocument d, AgentDefinition a) => d.Edit($"Agent „{a.Name}“ geladen", x =>
    {
        x["name"] = a.Name; x["goal"] = a.Goal; x["instructions"] = a.Instructions; x["model"] = a.Model;
        x["runtools"] = new JsonArray(a.Tools.Select(t => (JsonNode)t).ToArray()); x["maxsteps"] = a.MaxSteps.ToString(); x["maxmin"] = a.MaxMinutes.ToString();
    });

    static AgentBlueprint AgentOf(ProgramDocument d) => new(d.Text("name").Trim(), d.Text("description").Trim(), d.Text("instructions"), d.List("tools").Select(Js).Where(t => t.Length > 0).Distinct().ToList(), d.Text("examples"), d.Text("limits"));

    static readonly AgentBlueprint AgentSample = new("briefe-pruefen", "Prüft Briefe und E-Mails auf Rechtschreibung, Ton und Vollständigkeit. Rufen, wenn ein Text vor dem Absenden durchgesehen werden soll.",
        "Du prüfst Briefe und E-Mails, bevor sie verschickt werden.\n\n1. Lies den ganzen Text.\n2. Markiere Rechtschreib- und Grammatikfehler mit Verbesserung.\n3. Prüfe den Ton: höflich, klar, passend zum Empfänger.\n4. Prüfe, ob Anliegen, Frist und Bitte am Schluss eindeutig sind.\n\nAntworte als Liste, wichtigste Punkte zuerst. Ändere nichts selbst, mach nur Vorschläge.",
        ["lesen", "suchen"], "Eingabe: „Sehr geehrte Frau Muster, anbei die Unterlagen. Mfg“\nGute Antwort: „1. „Mfg“ ausschreiben: „Mit freundlichen Grüßen“. 2. Kurz sagen, welche Unterlagen anbei sind.“",
        "Nichts selbst ändern oder senden. Keine persönlichen Daten aus dem Text weitergeben. Bei Rechtsfragen auf eine Fachberatung verweisen.");

    void AgentCheck(ProgramDocument d)
    {
        var f = AgentOf(d).Check();
        var errors = f.Count(x => x.Error);
        _progMsg[AgentsKey] = errors == 0 ? $"✓ Der Helfer ist vollständig{(f.Count > 0 ? $" ({f.Count} Hinweis{(f.Count == 1 ? "" : "e")})" : "")}." : $"✕ Noch {errors} Punkt{(errors == 1 ? "" : "e")} offen: {f.First(x => x.Error).Message}";
    }

    /// <summary>Speichert den Helfer als &lt;Projekt&gt;/.claude/agents/&lt;name&gt;.md – erst nach Ordnerwahl, vorhandene Dateien bleiben.</summary>
    public async Task<string?> AgentSave(ProgramDocument d)
    {
        var a = AgentOf(d);
        if (a.Check().FirstOrDefault(x => x.Error) is { } e) { _progMsg[AgentsKey] = "✕ " + e.Message; Show(AgentsKey); return null; }
        if (await PickFolderPath("Projektordner für den Helfer") is not { } dir) return null;
        string? file = null;
        ProgramRun(AgentsKey, () =>
        {
            file = a.SaveTo(dir);
            _core.Audit.Append(Principal.LocalOwner.Name, "agent.datei", a.Name);
            _progMsg[AgentsKey] = "✓ Gespeichert: " + file + " – Claude Code findet den Helfer in diesem Projekt.";
        });
        return file;
    }

    /// <summary>Übernimmt den Helfer als eigene Rolle ins KI-Team (vorhandenes Format „eigene Rollen“ von KI-Rollen und Teams).</summary>
    public AgentRole AgentToTeam(ProgramDocument d)
    {
        var a = AgentOf(d);
        if (a.Check().FirstOrDefault(x => x.Error) is { } e) throw new InvalidOperationException(e.Message);
        var (name, does, focus, write) = a.ToTrendoRole();
        var studio = d.Text("studio") is { Length: > 0 } s && StudioCatalog.For(s) is not null ? s : "STUDIO-AGENTS-01";
        var role = Agents.AddCustomRole(name, does, focus, studio, write, id => StudioCatalog.For(id)?.Name);
        _progMsg[AgentsKey] = $"✓ Als Rolle „{role.Name}“ im KI-Team von „{StudioCatalog.For(studio)?.Name}“ übernommen. Du findest sie unter „KI-Rollen und Teams“.";
        return role;
    }

    async Task AgentImport(ProgramDocument d)
    {
        if (await PickMediaFile("agent-datei", "Agent-Datei (.md)", ["*.md"]) is not { } f) return;
        ProgramRun(AgentsKey, () =>
        {
            if (!KreativSafe.LocalFile(f, 1024 * 1024)) throw new ArgumentException("Bitte eine Agent-Datei auf diesem Rechner (höchstens 1 MB).");
            var (a, dropped) = AgentBlueprint.FromClaudeMarkdown(File.ReadAllText(f));
            d.Edit("Agent-Datei geöffnet", x => { foreach (var (k, v) in AgentDoc(a)) if (k is not ("probe" or "studio")) x[k] = v?.DeepClone(); x["fremd"] = "ja"; });
            _progMsg[AgentsKey] = $"Helfer „{a.Name}“ geöffnet." + (dropped.Count > 0 ? $" ⚠ Nicht übernommen (nicht auf der sicheren Liste): {string.Join(", ", dropped)}." : "");
        });
    }

    string? _agentForeignAsk;

    void AgentTry(ProgramDocument d)
    {
        var a = AgentOf(d);
        if (a.Check().FirstOrDefault(x => x.Error) is { } e) throw new InvalidOperationException(e.Message);
        var probe = d.Text("probe").Trim();
        if (probe.Length == 0) throw new InvalidOperationException("Schreib rechts unter „Ausprobieren“, was der Helfer tun soll.");
        // fremde Datei: Claude arbeitet mit deinen Rechten – erst lesen, dann bewusst ein zweites Mal klicken
        if (d.Text("fremd") == "ja")
        {
            if (_agentForeignAsk != d.Id) { _agentForeignAsk = d.Id; _progMsg[AgentsKey] = "⚠ Dieser Helfer stammt aus einer fremden Datei. Lies Anweisungen und Werkzeuge, bevor Claude danach arbeitet. Nochmal „Ausprobieren“ klicken, wenn alles passt."; return; }
            _agentForeignAsk = null; d.Set("fremd", "", "Durchgesehen");
        }
        var tools = string.Join(", ", AgentBlueprint.AllTools.Where(t => a.Tools.Contains(t.Id)).Select(t => t.Label));
        _ = ClaudeOrHint(AgentsKey, "STUDIO-AGENTS-01", $"Arbeite für diesen einen Auftrag als der folgende Helfer. Halte dich genau an seine Anweisungen und Grenzen und nutze nur diese Werkzeuge: {tools}.\n\n{a.ToClaudeMarkdown()}\n\nAuftrag zum Ausprobieren:\n{KreativSafe.Cut(probe, 4000)}");
        _progMsg[AgentsKey] = "Claude probiert den Helfer rechts aus.";
    }

    private void InitAgentsStudio() => RegisterProgram(FachTabs, new ProgramSpec(AgentsKey, "STUDIO-AGENTS-01", "KI-Agenten bauen")
    {
        Sentence = "Eigene KI-Agenten bauen und in Trendo laufen lassen: Ziel, erlaubte Werkzeuge, Modell und Grenzen – mit Protokoll, Stopp und Zustimmung bei allem, was nach außen geht. Auch als Claude-Code-Agent oder Rolle im KI-Team.",
        Folder = "KI-Agenten",
        ScrollWorkspace = true,
        Templates =
        [
            new("leer", "Neuer Helfer", "Alles selbst beschreiben", () => AgentDoc(new("", "", "", ["lesen"]))),
            new("beispiel", "Beispiel: Briefe prüfen", "Liest Briefe und macht Vorschläge", () => AgentDoc(AgentSample, "Lies brief.md im Projekt und schreib deine Verbesserungsvorschläge als Liste in vorschlaege.md.")),
        ],
        Ribbon =
        [
            ("Lauf", [
                new ProgramCmd("agent-start", "Agent starten", AgentStart, Primary: true, Tip: "Speichert den Agenten und lässt ihn in Trendo arbeiten: Plan → Werkzeug → Ergebnis, jeder Schritt im Protokoll."),
                new ProgramCmd("agent-stop", "Stopp", _ => { if (!AgentRunning) throw new InvalidOperationException("Gerade läuft kein Agent."); StopAgent(); _progMsg[AgentsKey] = "Agent wird angehalten …"; }, Tip: "Hält den laufenden Agenten sofort an. Was er bis dahin geschrieben hat, bleibt."),
            ]),
            ("Helfer", [
                new ProgramCmd("agent-check", "Prüfen", AgentCheck, Tip: "Kurzname, Pflichtfelder, Werkzeuge und ob ein Schlüssel im Text steht."),
                new ProgramCmd("agent-slug", "Kurzname vorschlagen", d => { var s = AgentBlueprint.Slug(d.Text("name")); if (s.Length < 3) throw new InvalidOperationException("Schreib zuerst einen Namen."); d.Set("name", s, "Kurzname"); }),
                new ProgramCmd("agent-import", "Agent-Datei öffnen …", d => _ = AgentImport(d), Tip: "Liest einen vorhandenen Claude-Code-Agenten (.md) ein."),
            ]),
            ("Übernehmen", [
                new ProgramCmd("agent-save", "In Projektordner speichern …", d => _ = AgentSave(d), Tip: "Legt .claude/agents/<name>.md an. Vorhandene Dateien werden nie überschrieben."),
                new ProgramCmd("agent-team", "Als Rolle ins KI-Team", d => AgentToTeam(d), Tip: "Eigene Rolle unter „KI-Rollen und Teams“."),
                new ProgramCmd("agent-try", "Mit Claude ausprobieren", AgentTry, Tip: "Nutzt deinen Claude-Zugang mit den Anweisungen des Helfers."),
            ]),
        ],
        Exports =
        [
            new("md", "Claude-Code-Agent (.md)", ".md", (d, f) => { var a = AgentOf(d); if (a.Check().FirstOrDefault(x => x.Error) is { } e) throw new InvalidOperationException(e.Message); File.WriteAllText(f, a.ToClaudeMarkdown()); return f; }),
            new("rolle", "Trendo-Rolle (.json)", ".json", (d, f) =>
            {
                var a = AgentOf(d); if (a.Check().FirstOrDefault(x => x.Error) is { } e) throw new InvalidOperationException(e.Message);
                var (name, does, focus, write) = a.ToTrendoRole(); var studio = StudioCatalog.For(d.Text("studio")) is not null ? d.Text("studio") : "STUDIO-AGENTS-01";
                var role = new AgentRole("eigen." + studio.ToLowerInvariant() + "." + a.Name, name, does, StudioTeams.Prompt(new StudioRole(a.Name, name, does, focus, write), StudioCatalog.For(studio)?.Name ?? studio), write, studio);
                File.WriteAllText(f, System.Text.Json.JsonSerializer.Serialize(role, new System.Text.Json.JsonSerializerOptions { WriteIndented = true })); return f;
            }),
        ],
        Workspace = AgentsWorkspace,
        Properties = AgentsProperties,
        Status = d => { var f = AgentOf(d).Check(); var e = f.Count(x => x.Error); return (e == 0 ? "Vollständig" : $"{e} offen") + $" · {AgentOf(d).Tools.Count} Werkzeuge · {AgentOf(d).ToClaudeMarkdown().Length:N0} Zeichen"; },
        Help = "Agent starten: Kurzname und Ziel eintragen, Werkzeuge in Trendo ankreuzen, oben „Agent starten“ – rechts siehst du jeden Schritt; „Stopp“ hält ihn an, das Ergebnis liegt als Datei im Projekt des Agenten. Gib dem Helfer einen Kurznamen (klein, mit Bindestrichen), schreib in einem Satz, wofür er da ist, und darunter, wie er arbeiten soll. Wähle nur die Werkzeuge, die er wirklich braucht – „Befehle ausführen“ nur mit Vorsicht. Schreib nie Passwörter oder Schlüssel hinein. „Prüfen“ zeigt, was fehlt. Gespeichert wird erst, wenn du einen Projektordner wählst; vorhandene Dateien bleiben.",
    }, "agent", "agenten", "ki agent", "subagent", "eigener helfer", "assistent bauen", "claude agent", "ki helfer", "agent erstellen", "agenten bauen");

    Control AgentsWorkspace(ProgramDocument d)
    {
        var a = AgentOf(d); var findings = a.Check();
        IBrush? FieldBrush(string field) => findings.Any(f => f.Field == field && f.Error) ? ErrBrush : null;
        var form = new StackPanel { Name = "agent-form", Spacing = 6 };
        void Box(string key, string label, string hint, bool multi = false, double minH = 0)
        {
            form.Children.Add(P(label, FieldBrush(key) ?? Text, 12));
            var b = KrBox(d, key, "agent-" + key, hint, multi); if (minH > 0) b.MinHeight = minH;
            form.Children.Add(b);
        }
        Box("name", "Kurzname", "z. B. briefe-pruefen");
        Box("description", "Aufgabe (ein Satz: wofür, wann rufen)", "z. B. Prüft Briefe vor dem Absenden.");
        Box("instructions", "Anweisungen", "Wie soll der Helfer arbeiten? Schritte, Ton, Form der Antwort.", true, 150);
        form.Children.Add(P("Erlaubte Werkzeuge", FieldBrush("tools") ?? Text, 12));
        var tools = new WrapPanel { Name = "agent-tools" };
        foreach (var t in AgentBlueprint.AllTools)
        {
            var tid = t.Id;
            var cb = new CheckBox { Name = "agent-tool-" + t.Id, Content = t.Label + (t.Id == "befehle" ? " ⚠" : ""), IsChecked = a.Tools.Contains(t.Id), Margin = new Thickness(0, 0, 14, 0) };
            if (t.Warning is not null) ToolTip.SetTip(cb, t.Warning);
            cb.IsCheckedChanged += (_, _) => ProgramRun(AgentsKey, () => d.Edit("Werkzeuge", x =>
            {
                var cur = (x["tools"] as JsonArray)?.Select(Js).ToList() ?? [];
                if (cb.IsChecked == true) { if (!cur.Contains(tid)) cur.Add(tid); } else cur.Remove(tid);
                x["tools"] = new JsonArray(AgentBlueprint.AllTools.Where(z => cur.Contains(z.Id)).Select(z => (JsonNode)z.Id).ToArray());
            }));
            tools.Children.Add(cb);
        }
        form.Children.Add(tools);
        Box("examples", "Beispiele (optional)", "Eingabe und gute Antwort", true);
        Box("limits", "Grenzen", "Was der Helfer nie tun soll, z. B. nichts löschen, nichts senden.", true);

        // T-0698: Lauf in Trendo – Ziel, Werkzeuge als Häkchen (feste Liste), Modell, Grenzen
        var def = AgentDefOf(d);
        var run = new StackPanel { Name = "agent-run-form", Spacing = 6 };
        run.Children.Add(H("In Trendo ausführen", 14));
        if (def.Name.Length == 0 || def.Goal.Length == 0)
            run.Children.Add(new Border { Name = "agent-first-step", Padding = new Thickness(10, 8), CornerRadius = new CornerRadius(8), BorderBrush = Brush.Parse("#C9A227"), BorderThickness = new Thickness(1), Background = Brush.Parse("#22C9A227"),
                Child = P(def.Name.Length == 0 ? "Erster Schritt: Gib dem Agenten oben einen Kurznamen und schreib hier sein Ziel – dann oben „Agent starten“." : "Nächster Schritt: Schreib hier das Ziel des Laufs – dann oben „Agent starten“.", Text, 12.5) });
        run.Children.Add(P("Ziel des Laufs", def.Goal.Length == 0 ? WarnBrush : Text, 12));
        var goalBox = KrBox(d, "goal", "agent-goal-run", "Was soll der Agent erreichen? z. B. „Lies notizen.md und schreib daraus eine Aufgabenliste aufgaben.md“", true); goalBox.MinHeight = 60;
        run.Children.Add(goalBox);
        run.Children.Add(P("Werkzeuge in Trendo (nur diese darf er benutzen)", def.Tools.Count == 0 ? ErrBrush : Text, 12));
        var rt = new WrapPanel { Name = "agent-runtools" };
        foreach (var t in AgentTools.All)
        {
            var tid = t.Id;
            var cb = new CheckBox { Name = "agent-runtool-" + t.Id, Content = t.Label + (t.External ? " · nur mit Zustimmung" : ""), IsChecked = def.Tools.Contains(t.Id), Margin = new Thickness(0, 0, 14, 0) };
            ToolTip.SetTip(cb, t.Help);
            cb.IsCheckedChanged += (_, _) => ProgramRun(AgentsKey, () => d.Edit("Werkzeuge in Trendo", x =>
            {
                var cur = AgentDefOf(d).Tools.ToList();
                if (cb.IsChecked == true) { if (!cur.Contains(tid)) cur.Add(tid); } else cur.Remove(tid);
                x["runtools"] = new JsonArray(AgentTools.All.Where(z => cur.Contains(z.Id)).Select(z => (JsonNode)z.Id).ToArray());
                if (x["maxsteps"] is null) { x["maxsteps"] = "12"; x["maxmin"] = "10"; }
            }));
            rt.Children.Add(cb);
        }
        run.Children.Add(rt);
        var models = new[] { ("", "Haupt-KI von Trendo"), ("lokal", "Nur KI auf diesem PC"), ("claude", "Claude (dein Abo)") };
        var model = new ComboBox { Name = "agent-model", ItemsSource = models.Select(m => m.Item2).ToList(), SelectedIndex = Math.Max(0, Array.FindIndex(models, m => m.Item1 == (def.Model.StartsWith("lokal", StringComparison.Ordinal) ? "lokal" : def.Model))), MinWidth = 200 };
        model.SelectionChanged += (_, _) => { var v = models[Math.Max(0, model.SelectedIndex)].Item1; if (v != d.Text("model")) ProgramRun(AgentsKey, () => d.Set("model", v, "Modell")); };
        var steps = KrBox(d, "maxsteps", "agent-maxsteps", "Schritte"); steps.Width = 70;
        var mins = KrBox(d, "maxmin", "agent-maxmin", "Minuten"); mins.Width = 70;
        run.Children.Add(new WrapPanel { Children = {
            new StackPanel { Spacing = 2, Margin = new Thickness(0, 0, 14, 0), Children = { P("Modell", Muted, 11), model } },
            new StackPanel { Spacing = 2, Margin = new Thickness(0, 0, 14, 0), Children = { P("Höchstens Schritte", Muted, 11), steps } },
            new StackPanel { Spacing = 2, Children = { P("Höchstens Minuten", Muted, 11), mins } } } });
        run.Children.Add(P("Der Agent arbeitet nur in seinem eigenen Projekt. Etwas nach außen geben (Datei hinauskopieren, Studio-Aktion mit Wirkung) passiert nur, wenn du im Lauf zustimmst. E-Mails werden nur als Entwurf abgelegt, nie gesendet.", Muted, 11));
        // Lauf oben, damit der erste Schritt im Leerzustand sofort sichtbar ist; darunter die Beschreibung als Claude-Code-Agent
        form.Children.Insert(2, run); // nach „Kurzname“
        form.Children.Insert(3, new Border { Height = 1, Background = Brush.Parse("#33FFFFFF"), Margin = new Thickness(0, 8) });

        var right = new StackPanel { Name = "agent-preview", Spacing = 6 };
        right.Children.Add(AgentRunView(def));
        right.Children.Add(H("Prüfung", 14));
        if (findings.Count == 0) right.Children.Add(P("✓ Alles vollständig.", OkBrush, 12));
        foreach (var f in findings) right.Children.Add(P((f.Error ? "✕ " : "⚠ ") + f.Message, f.Error ? ErrBrush : WarnBrush, 12));
        right.Children.Add(H("Agent-Datei", 14));
        right.Children.Add(new TextBox { Name = "agent-md", Text = a.ToClaudeMarkdown(), IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Consolas, monospace"), FontSize = 12, MinHeight = 220 });
        return new Grid { ColumnDefinitions = new ColumnDefinitions("3*,14,2*"), Margin = new Thickness(4, 0, 10, 4), Children = { KrCard(form, "agent-card"), Pos(KrCard(right, "agent-preview-card"), 2) } };
    }

    /// <summary>T-0698: Lauf-Ansicht – Zustand, Stopp, offene Freigabe (Ja/Nein), Protokoll live, Ergebnisdatei.</summary>
    Control AgentRunView(AgentDefinition def)
    {
        var sp = new StackPanel { Name = "agent-run-view", Spacing = 4 };
        sp.Children.Add(H("Lauf", 14));
        var live = AgentLive is { } l && l.AgentId == def.Id ? l : null;
        var last = live ?? (def.Id.Length > 0 ? Agents.Runs(def.Id, 1).FirstOrDefault() : null);
        if (last is null) { sp.Children.Add(P("Noch kein Lauf. Ziel eintragen, Werkzeuge wählen, dann oben „Agent starten“.", Muted, 12)); return sp; }
        var running = AgentRunning && live is not null && live.State == AgentRunState.Laeuft;
        sp.Children.Add(new TextBlock { Name = "agent-run-state", Text = running ? $"läuft · Schritt {last.Steps} von höchstens {def.MaxSteps}" : $"{AgentCenter.StateLabel(last.State)} · {last.Steps} Schritte · {last.Started:dd.MM. HH:mm}" + (last.Backend is null ? "" : $" · {last.Backend}{(last.Model is null ? "" : " (" + last.Model + ")")}"),
            Foreground = last.State switch { AgentRunState.Fertig => OkBrush, AgentRunState.Fehler => ErrBrush, AgentRunState.Laeuft => Text, _ => WarnBrush }, FontSize = 12.5, TextWrapping = TextWrapping.Wrap });
        if (running)
        {
            var stop = new Button { Name = "agent-run-stop", Content = "■ Stopp", Padding = new Thickness(10, 3) };
            stop.Click += (_, _) => { StopAgent(); _progMsg[AgentsKey] = "Agent wird angehalten …"; Show(AgentsKey); };
            sp.Children.Add(stop);
        }
        if (running && AgentAsking is { } ask)
        {
            var yes = new Button { Name = "agent-approve-yes", Content = "Zustimmen", Padding = new Thickness(10, 3) };
            var no = new Button { Name = "agent-approve-no", Content = "Ablehnen", Padding = new Thickness(10, 3), Margin = new Thickness(6, 0, 0, 0) };
            yes.Click += (_, _) => { AnswerAgentApproval(true); Show(AgentsKey); };
            no.Click += (_, _) => { AnswerAgentApproval(false); Show(AgentsKey); };
            sp.Children.Add(new Border { Name = "agent-approve", Padding = new Thickness(10, 8), CornerRadius = new CornerRadius(8), BorderBrush = WarnBrush, BorderThickness = new Thickness(1),
                Child = new StackPanel { Spacing = 4, Children = { P("Der Agent möchte etwas nach außen geben:", Text, 12), P(ask.Description, Text, 12), P(ask.Preview ?? "", Muted, 11), new StackPanel { Orientation = Orientation.Horizontal, Children = { yes, no } } } } });
        }
        var log = new StackPanel { Name = "agent-log", Spacing = 2 };
        List<AgentLogEntry> entries; lock (last) entries = [.. last.Log];
        var i = 0;
        foreach (var e in entries.TakeLast(40))
        {
            var icon = e.Kind switch { "werkzeug" => "🔧", "ergebnis" => "✓", "blockiert" => "⛔", "freigabe" => "❓", "fehler" => "✕", "fertig" => "🏁", "stopp" => "■", "grenze" => "⏱", "start" => "▶", _ => "💭" };
            var brush = e.Kind switch { "blockiert" or "fehler" => ErrBrush, "freigabe" or "grenze" or "stopp" => WarnBrush, "fertig" or "ergebnis" => OkBrush, _ => Text };
            log.Children.Add(new SelectableTextBlock { Name = $"agent-log-{i++}", Text = $"{e.At:HH:mm:ss}  {icon} {e.Text}", Foreground = brush, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, MaxHeight = 120 });
        }
        sp.Children.Add(new ScrollViewer { Content = log, MaxHeight = 320 });
        if (last.ResultFile is { } rf && !running)
        {
            string? full = null; try { full = _core.Projects.ResolveInProject(last.ProjectId, rf); } catch (ProjectIsolationException) { }
            sp.Children.Add(new SelectableTextBlock { Name = "agent-run-result", Text = "Ergebnis: " + (full ?? rf), Foreground = Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap });
            if (last.FilesWritten.Count > 0) sp.Children.Add(P("Geschriebene Dateien: " + string.Join(", ", last.FilesWritten.Distinct()), Muted, 11));
        }
        return sp;
    }

    Control AgentsProperties(ProgramDocument d)
    {
        var sp = new StackPanel { Spacing = 4 };
        // T-0698: Liste der gespeicherten Agenten – laden, letzter Lauf, entfernen (Zeitplan/Auslöser: in „Abläufe“ den Baustein „Agent ausführen“ wählen)
        sp.Children.Add(H("Deine Agenten", 13));
        var defs = Agents.Definitions();
        if (defs.Count == 0) sp.Children.Add(P("Noch keiner gespeichert – „Agent starten“ speichert ihn automatisch.", Muted, 11));
        var k = 0;
        foreach (var a in defs)
        {
            var n = k++; var lastRun = Agents.Runs(a.Id, 1).FirstOrDefault();
            var load = new Button { Name = $"agent-list-load-{n}", Content = "Laden", Padding = new Thickness(6, 1), FontSize = 11 };
            load.Click += (_, _) => ProgramRun(AgentsKey, () => { if (ProgramActive(AgentsKey) is { } doc) AgentLoad(doc, a); });
            var del = new Button { Name = $"agent-list-del-{n}", Content = "Entfernen", Padding = new Thickness(6, 1), FontSize = 11, Margin = new Thickness(4, 0, 0, 0) };
            del.Click += (_, _) => ProgramRun(AgentsKey, () => { Agents.RemoveDefinition(a.Id); _progMsg[AgentsKey] = $"Agent „{a.Name}“ entfernt. Sein Projekt mit den Ergebnissen bleibt."; });
            sp.Children.Add(new Border { Name = $"agent-list-{n}", Padding = new Thickness(8, 6), CornerRadius = new CornerRadius(6), Background = Brush.Parse("#18FFFFFF"), Margin = new Thickness(0, 0, 0, 4),
                Child = new StackPanel { Spacing = 2, Children = {
                    new TextBlock { Text = a.Name, Foreground = Text, FontSize = 12.5, FontWeight = FontWeight.SemiBold },
                    P(string.Join(", ", a.Tools.Select(AgentTools.Label)) + (lastRun is null ? " · noch nie gelaufen" : $" · zuletzt {AgentCenter.StateLabel(lastRun.State)} ({lastRun.Started:dd.MM. HH:mm})"), Muted, 10.5),
                    new StackPanel { Orientation = Orientation.Horizontal, Children = { load, del } } } } });
        }
        sp.Children.Add(P("Zeitplan oder „neue Datei“: unter „Abläufe“ den Baustein „Agent ausführen“ anhängen.", Muted, 11));
        sp.Children.Add(H("Ausprobieren", 13));
        var probe = KrBox(d, "probe", "agent-p-probe", "Was soll der Helfer zum Test tun?", true); probe.MinHeight = 70;
        sp.Children.Add(probe);
        var go = new Button { Name = "agent-p-try", Content = "Mit Claude ausprobieren", Padding = new Thickness(10, 4), Margin = new Thickness(0, 4, 0, 8) };
        go.Click += (_, _) => ProgramRun(AgentsKey, () => AgentTry(d));
        sp.Children.Add(go);
        sp.Children.Add(H("Rolle im KI-Team", 13));
        sp.Children.Add(P("Studio, in dem die Rolle mitarbeitet", null, 11));
        var studios = StudioCatalog.ById.OrderBy(kv => kv.Value.Name, StringComparer.CurrentCulture).ToList();
        var box = new ComboBox { Name = "agent-p-studio", ItemsSource = studios.Select(kv => kv.Value.Name).ToList(), SelectedIndex = Math.Max(0, studios.FindIndex(kv => kv.Key == d.Text("studio"))), HorizontalAlignment = HorizontalAlignment.Stretch };
        box.SelectionChanged += (_, _) => { if (box.SelectedIndex >= 0 && studios[box.SelectedIndex].Key != d.Text("studio")) ProgramRun(AgentsKey, () => d.Set("studio", studios[box.SelectedIndex].Key, "Studio der Rolle")); };
        sp.Children.Add(box);
        sp.Children.Add(P("Werkzeuge sind eine feste, sichere Liste. Ohne Werkzeug-Angabe dürfte ein Claude-Code-Agent alles – deshalb ist mindestens eines Pflicht.", Muted, 11));
        return sp;
    }

    // ---------------- KI-Modelle vergleichen ----------------

    /// <summary>Gefundene Quellen: Schlüssel „Quelle|Modell“, Anzeige, ob Internet.</summary>
    List<(string Key, string Label, bool Remote)>? _modelsFound; List<string> _modelsMissing = []; bool _modelsBusy;

    static JsonObject ModelsDoc(string question, string series = "") => new() { ["question"] = question, ["sources"] = new JsonArray(), ["rounds"] = new JsonArray(), ["seed"] = "42", ["system"] = "", ["series"] = series, ["batch"] = new JsonArray(), ["starsOn"] = false };

    static JsonObject RoundJson(ModelCompare.Round r)
    {
        var o = new JsonObject
        {
            ["q"] = r.Question, ["revealed"] = r.Revealed,
            ["answers"] = new JsonArray(r.Answers.Select(a => (JsonNode)new JsonObject { ["source"] = a.Source, ["text"] = a.Text, ["sec"] = Math.Round(a.Seconds, 2), ["ok"] = a.Ok }).ToArray()),
            ["order"] = new JsonArray(r.Order.Select(i => (JsonNode)i).ToArray()), ["stars"] = new JsonArray(r.Stars.Select(i => (JsonNode)i).ToArray()),
        };
        // T-0829b: nur gesetzte Angaben schreiben – alte Runden bleiben Zeichen für Zeichen gleich
        if (r.Open) o["open"] = true; if (r.Follow) o["follow"] = true; if (r.Vote is { } v) o["vote"] = v; if (r.Image.Length > 0) o["image"] = r.Image;
        return o;
    }

    /// <summary>Runden aus dem Dokument; eine beschädigte Runde (Reihenfolge passt nicht zu den Antworten) wird übersprungen.</summary>
    static List<ModelCompare.Round> ModelsRounds(ProgramDocument d)
    {
        var list = new List<ModelCompare.Round>();
        foreach (var n in d.List("rounds"))
        {
            // beschädigte Runde bleibt als leere Runde stehen, damit die Stellen zum gespeicherten Dokument passen
            if (n is not JsonObject o) { list.Add(new("", [], [], [], true)); continue; }
            var ans = (o["answers"] as JsonArray ?? []).OfType<JsonObject>().Select(a => new ModelCompare.Answer(Js(a["source"]), Js(a["text"]), Math.Max(0, ProgramDocument.ToNumber(a["sec"], 0)), a["ok"]?.GetValueKind() == System.Text.Json.JsonValueKind.True)).ToList();
            var order = (o["order"] as JsonArray ?? []).Select(n => (int)ProgramDocument.ToNumber(n, -1)).ToList();
            var stars = (o["stars"] as JsonArray ?? []).Select(n => Math.Clamp((int)ProgramDocument.ToNumber(n, 0), 0, 5)).ToList();
            if (order.Count != ans.Count || stars.Count != ans.Count || order.Distinct().Count() != ans.Count || order.Any(i => i < 0 || i >= ans.Count)) { list.Add(new(Js(o["q"]), [], [], [], true)); continue; }
            bool On(string f) => o[f]?.GetValueKind() == System.Text.Json.JsonValueKind.True;
            int? vote = o["vote"] is null ? null : (int)ProgramDocument.ToNumber(o["vote"], -99); if (vote is { } v && (v < ModelCompare.VoteBad || v >= ans.Count)) vote = null;
            list.Add(new(Js(o["q"]), ans, order, stars, On("revealed")) { Open = On("open"), Follow = On("follow") && list.Count > 0, Vote = vote, Image = Js(o["image"]) });
        }
        return list;
    }

    static void ModelsSaveRound(ProgramDocument d, int index, ModelCompare.Round r, string label) =>
        d.Edit(label, x => { if (x["rounds"] is JsonArray a && index >= 0 && index < a.Count) a[index] = RoundJson(r); });

    IReadOnlyList<IKiBackend> ModelsBackends() => KiBackendsOverride?.Invoke() ?? DefaultKiBackends();

    /// <summary>Fragt jede eingerichtete Quelle nach ihren Modellen. Nicht erreichbare Quellen werden genannt, nichts stürzt ab.</summary>
    public async Task ModelsFind()
    {
        if (_modelsBusy) return;
        var found = new List<(string, string, bool)>(); var missing = new List<string>();
        _modelsBusy = true; _arenaSourcesOpen = true; _progMsg[ModelsKey] = "KI-Quellen werden gesucht …"; ModelsRedraw();
        try
        {
            foreach (var b in ModelsBackends())
            {
                try
                {
                    if (!await b.IsUpAsync()) { missing.Add($"{b.Name}: nicht erreichbar"); continue; }
                    var models = await b.ModelsAsync();
                    if (models.Count == 0) { missing.Add($"{b.Name}: kein Modell geladen"); continue; }
                    foreach (var m in models.Take(12)) found.Add(($"{b.Name}|{m}", $"{b.Name} · {m}", b is IRemoteKiBackend));
                }
                catch (Exception ex) when (ex is not OperationCanceledException) { missing.Add($"{b.Name}: {KreativSafe.Cut(Trendo.Core.FriendlyError.Say(ex), 120)}"); }
            }
        }
        finally { _modelsBusy = false; }
        _modelsFound = found; _modelsMissing = missing;
        _progMsg[ModelsKey] = found.Count == 0 ? "Keine KI-Quelle erreichbar. Unter „KI-Quellen“ richtest du eine KI auf diesem PC ein oder verbindest Claude mit deinem Zugang." : $"{found.Count} Modelle gefunden. Wähle mindestens zwei aus.";
        ModelsRedraw();
    }

    public void ModelsRate(ProgramDocument d, int round, int position, int stars)
    {
        var rs = ModelsRounds(d);
        if (round < 0 || round >= rs.Count) throw new InvalidOperationException("Diese Frage gibt es nicht.");
        ModelsSaveRound(d, round, ModelCompare.Rate(rs[round], position, stars), "Sterne");
    }

    public void ModelsReveal(ProgramDocument d, int round)
    {
        var rs = ModelsRounds(d);
        if (round < 0 || round >= rs.Count) throw new InvalidOperationException("Diese Frage gibt es nicht.");
        ArenaStore(d, rs, round, ModelCompare.Reveal(rs[round]), "Aufgedeckt");
        _progMsg[ModelsKey] = "Aufgedeckt. Unter „Rangliste“ steht die Ergebnistabelle über alle Fragen.";
    }

    private void InitModels() => RegisterProgram(FachTabs, new ProgramSpec(ModelsKey, "STUDIO-MODELS-01", "KI-Modelle vergleichen")
    {
        Sentence = "Dieselbe Frage an mehrere KIs: Antworten nebeneinander, blind abstimmen, dann die Namen sehen – mit eigener Rangliste.",
        Folder = "KI-Vergleiche",
        FillHeight = true,
        Templates =
        [
            new("leer", "Neuer Vergleich", "Eigene Frage stellen", () => ModelsDoc("")),
            new("beispiel", "Beispiel: Alltagsfrage", "Eine Frage zum Einstieg", () => ModelsDoc("Erkläre in drei Sätzen, wie man einen Brief an die Hausverwaltung wegen einer kaputten Heizung schreibt.")),
            new("reihe", "Beispiel: Fragenreihe", "Fünf Alltagsfragen in einem Durchgang", () => ModelsDoc("", "Was ist die Hauptstadt von Österreich?\nWie viel sind 17 mal 23?\nNenne drei Gemüsesorten, die im Herbst Saison haben.\nFormuliere höflich: „Die Heizung ist schon wieder kaputt.“\nErkläre in einem Satz, was ein Backup ist.")),
        ],
        Ribbon =
        [
            ("Vergleich", [
                new ProgramCmd("models-ask", "Frage stellen", d => _ = ModelsAsk(d), Tip: "Geht nacheinander an jede gewählte Quelle. KIs auf diesem PC antworten ohne Internet."),
                new ProgramCmd("models-find", "Modelle suchen", d => _ = ModelsFind(), Tip: "Zeigt die eingerichteten KI-Quellen und ihre Modelle."),
                new ProgramCmd("models-next", "Nächste Frage", d => ArenaNew(d), Tip: "Neuer Vergleich – die bisherigen bleiben im Verlauf."),
                new ProgramCmd("models-stop", "Frage abbrechen", d => ModelsAskCancel(), Tip: "Hält die laufende Frage an. Es wird nichts übernommen, die Frage bleibt stehen."),
                new ProgramCmd("models-delete", "Vergleich löschen", d => ModelsDeleteChat(d), Tip: "Löscht das gezeigte Gespräch. Strg+Z holt es zurück.") { NoKi = true },
            ]),
            ("Fragenreihe", [ // T-0739
                new ProgramCmd("models-batch", "Fragenreihe starten", d => { _arenaView = "reihe"; _ = ModelsBatchRun(d); }, Tip: "Jede Frage der Liste geht nacheinander an jedes gewählte Modell – Ergebnis als Tabelle."),
                new ProgramCmd("models-batch-file", "Fragen aus Datei …", d => { _arenaView = "reihe"; _ = ModelsBatchImport(d); }, Tip: "CSV (Spalte „Frage“ oder erste Spalte) oder TXT (eine Frage je Zeile)."),
                new ProgramCmd("models-batch-stop", "Abbrechen", d => ModelsBatchCancel(), Tip: "Hält den Durchgang an. Erhaltene Antworten bleiben, „Fragenreihe starten“ setzt fort."),
            ]),
            ("KI-Quellen", [
                new ProgramCmd("models-setup", "KI-Quellen einrichten", d => Show("ki-quellen"), Tip: "KI auf diesem PC einrichten oder Claude verbinden."),
            ]),
        ],
        Exports =
        [
            new("md", "Bericht (.md)", ".md", (d, f) => { var rs = ModelsRounds(d); File.WriteAllText(f, ModelCompare.Markdown(rs, d.Title) + ModelArena.VotesMarkdown(rs) + ModelArena.RankingMarkdown(ModelArena.Ranking(rs))); return f; }),
            new("csv", "Rohdaten (.csv)", ".csv", (d, f) => { File.WriteAllText(f, ModelCompare.Csv(ModelsRounds(d)), new System.Text.UTF8Encoding(true)); return f; }),
            new("rang-csv", "Rangliste (.csv)", ".csv", (d, f) => { var ranks = ModelArena.Ranking(ModelsRounds(d)); if (ranks.Count == 0) throw new InvalidOperationException("Noch keine Stimme – die Rangliste ist leer."); File.WriteAllText(f, ModelArena.RankingCsv(ranks), new System.Text.UTF8Encoding(true)); return f; }),
            new("reihe-csv", "Fragenreihe (.csv)", ".csv", (d, f) => { File.WriteAllText(f, ModelBatch.Csv(ModelsBatchResults(d)), new System.Text.UTF8Encoding(true)); return f; }),
            new("reihe-md", "Fragenreihe (.md)", ".md", (d, f) => { File.WriteAllText(f, ModelBatch.Markdown(ModelsBatchResults(d), d.Title, (int)d.Number("batchQuestions", 0), d.Flag("batchCancelled"))); return f; }),
        ],
        Workspace = ModelsWorkspace,
        SimpleExports = 5, // auch „Einfach“ zeigt alle Dateien – die Rangliste ist sonst nirgends zu speichern
        Menus = ModelsMenus,
        Status = d => { var r = ModelsRounds(d); string N(int n, string one, string many) => n == 1 ? "1 " + one : $"{n} {many}"; return $"{N(r.Count, "Frage", "Fragen")} · {N(r.Count(x => x.Vote is not null), "Stimme", "Stimmen")} · {N(d.List("sources").Count, "Modell", "Modelle")} gewählt" + (d.List("batch").Count is > 0 and var b ? $" · Fragenreihe: {N(b, "Antwort", "Antworten")}" : ""); },
        Help = "1. „Modelle suchen“ und mindestens zwei anhaken. 2. Unten eine Frage eintippen und die Eingabetaste drücken. 3. Die Antworten erscheinen gemischt als A und B nebeneinander, während sie entstehen. Wähl „A ist besser“, „B ist besser“, „Gleich gut“ oder „Beide schlecht“ (Alt+1, Alt+2, Alt+0, Alt+9) – danach stehen die Namen darüber. „Offen“ zeigt die Namen sofort. „Nachfrage“ setzt das Gespräch fort; jede KI kennt ihre bisherigen Antworten. Links steht der Verlauf, unter „Rangliste“ zählen deine Stimmen. Unter „Einstellungen“ gibst du allen KIs dieselbe Anweisung, schaltest Sterne ein und stellst Temperatur und Länge je Modell ein. Viele Fragen auf einmal: „Fragenreihe“. Claude nutzt deinen eigenen Zugang; KIs auf diesem PC antworten ohne Internet, nacheinander, damit der Grafikspeicher reicht.",
    }, "modelle vergleichen", "ki vergleich", "llm vergleich", "blindtest", "ki test", "welche ki ist besser", "modell vergleich", "benchmark", "chatbot vergleich");

    // ---------------- Eigene KI trainieren ----------------

    static readonly (string Text, string Label)[] TrainSample =
    [
        ("Ihre Rechnung Nummer 2041 ist bis zum 30. fällig", "Rechnung"), ("Bitte überweisen Sie den offenen Betrag", "Rechnung"), ("Zahlungserinnerung für Ihre Bestellung", "Rechnung"),
        ("Anbei die Rechnung für die Reparatur", "Rechnung"), ("Der Betrag wird von Ihrem Konto abgebucht", "Rechnung"), ("Mahnung: Rechnung noch nicht bezahlt", "Rechnung"),
        ("Gutschrift über 12 Euro auf Ihr Konto", "Rechnung"), ("Ihre monatliche Abrechnung liegt vor", "Rechnung"), ("Bitte zahlen Sie die Gebühr bis Freitag", "Rechnung"),
        ("Rechnungsbetrag inklusive Mehrwertsteuer", "Rechnung"),
        ("Können wir den Termin auf Dienstag verschieben", "Termin"), ("Einladung zur Besprechung am Montag um 10 Uhr", "Termin"), ("Ihr Arzttermin ist am 14. um 9:30 Uhr", "Termin"),
        ("Treffen wir uns morgen im Café", "Termin"), ("Erinnerung: Elternabend am Donnerstag", "Termin"), ("Der Kurs beginnt nächste Woche um 18 Uhr", "Termin"),
        ("Bitte bestätigen Sie den Termin für die Wartung", "Termin"), ("Wann passt es dir für ein kurzes Gespräch", "Termin"), ("Die Sitzung wurde auf 15 Uhr verlegt", "Termin"),
        ("Neuer Termin für die Besichtigung der Wohnung", "Termin"),
        ("Nur heute 30 Prozent Rabatt auf alles", "Werbung"), ("Jetzt den Newsletter abonnieren und sparen", "Werbung"), ("Gratis Versand ab 20 Euro Bestellwert", "Werbung"),
        ("Entdecken Sie unsere neue Kollektion", "Werbung"), ("Exklusives Angebot nur für Sie", "Werbung"), ("Sichern Sie sich jetzt Ihren Gutschein", "Werbung"),
        ("Großer Sommerschlussverkauf hat begonnen", "Werbung"), ("Gewinnen Sie eine Reise beim Gewinnspiel", "Werbung"), ("Die besten Angebote der Woche im Überblick", "Werbung"),
        ("Testen Sie unser Abo einen Monat kostenlos", "Werbung"),
    ];

    static JsonObject TrainDoc(IEnumerable<(string Text, string Label)> ex) => new()
    {
        ["examples"] = new JsonArray(ex.Select(e => (JsonNode)new JsonObject { ["text"] = e.Text, ["label"] = e.Label }).ToArray()),
        ["share"] = "20", ["seed"] = "42", ["model"] = "", ["trained"] = "", ["probe"] = "",
    };

    static List<TextClassifier.Example> TrainExamples(ProgramDocument d) =>
        d.List("examples").Select(n => n as JsonObject ?? new JsonObject()).Select(o => new TextClassifier.Example(KreativSafe.Cut(Js(o["text"]), 5000), KreativSafe.Cut(Js(o["label"]).Trim(), 80))).ToList();

    static string TrainHash(ProgramDocument d) => Sha256Text(string.Join("\n", TrainExamples(d).Select(e => e.Text + "\t" + e.Label)) + "|" + d.Text("share") + "|" + d.Text("seed")
        + (TrainAlpha(d) == 1 ? "" : "|glättung " + TrainAlpha(d).ToString(CultureInfo.InvariantCulture)) + (d.Flag("keepFill") ? "|füllwörter" : "")); // T-0829b: nur wenn nicht Standard – alte Dokumente behalten ihre Prüfung

    static double TrainShare(ProgramDocument d) => double.TryParse(d.Text("share").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var s) ? Math.Clamp(s, 0, 50) / 100 : 0.2;
    static int TrainSeed(ProgramDocument d) => int.TryParse(d.Text("seed"), out var s) ? s : 42;

    static TextClassifier? TrainModel(ProgramDocument d)
    {
        var json = d.Text("model"); if (json.Length == 0) return null;
        try { return TextClassifier.FromJson(json); }
        catch (Exception e) when (e is InvalidDataException or OverflowException or ArgumentException or InvalidOperationException or KeyNotFoundException) { return null; }
    }

    /// <summary>Auswertung des gespeicherten Modells mit derselben festen Prüfmenge – nur, wenn die Beispiele seit dem Training gleich geblieben sind.</summary>
    static (TextClassifier.Evaluation Eval, int Train)? TrainEval(ProgramDocument d) => TrainChecked(d) is { Eval: { } e } c ? (e, c.Train) : null;

    async Task TrainImport(ProgramDocument d)
    {
        if (await PickMediaFile("train-csv", "Beispiele (CSV)", ["*.csv", "*.txt"]) is not { } f) return;
        ProgramRun(TrainKey, () => TrainImportFile(d, f));
    }

    void TrainImportFile(ProgramDocument d, string f)
    {
        if (!KreativSafe.LocalFile(f, 20L * 1024 * 1024)) throw new ArgumentException("Bitte eine CSV-Datei auf diesem Rechner (höchstens 20 MB).");
        var ex = TextClassifier.FromCsv(File.ReadAllText(f));
        if (ex.Count == 0) throw new InvalidDataException("In der Datei stehen keine Beispiele. Erwartet: erste Spalte Text, zweite Spalte Kategorie.");
        d.Edit("CSV importiert", x => { if (x["examples"] is not JsonArray a) x["examples"] = a = []; foreach (var e in ex) a.Add(new JsonObject { ["text"] = e.Text, ["label"] = e.Label }); });
        _progMsg[TrainKey] = $"{ex.Count} Beispiele importiert. Jetzt „Trainieren“.";
    }

    async Task TrainLoad(ProgramDocument d)
    {
        if (await PickMediaFile("train-modell", "Trendo-Modell (.json)", ["*.json"]) is not { } f) return;
        ProgramRun(TrainKey, () =>
        {
            if (!KreativSafe.LocalFile(f, 50L * 1024 * 1024)) throw new ArgumentException("Bitte eine Modelldatei auf diesem Rechner (höchstens 50 MB).");
            var json = File.ReadAllText(f);
            TextClassifier m;
            try { m = TextClassifier.FromJson(json); } catch (Exception e) when (e is OverflowException or ArgumentException) { throw new InvalidDataException("Das Modell ist beschädigt."); }
            d.Edit("Modell geladen", x => { x["model"] = json; x["trained"] = ""; });
            _progMsg[TrainKey] = $"Modell geladen: {m.Labels.Count} Kategorien ({string.Join(", ", m.Labels.Take(8))}). Ausprobieren geht sofort.";
        });
    }

    private void InitTrain() => RegisterProgram(FachTabs, new ProgramSpec(TrainKey, "STUDIO-TRAIN-01", "Eigene KI trainieren")
    {
        Sentence = "Eine kleine KI mit eigenen Beispielen trainieren, die Texte in Kategorien sortiert – mit ehrlicher Prüfung und auf deinem Rechner.",
        Folder = "KI-Training",
        FillHeight = true,
        Templates =
        [
            new("leer", "Neues Modell", "Beispiele selbst eintragen", () => { var x = TrainDoc([]); TrainSetClasses(x, ["Kategorie 1", "Kategorie 2"]); return x; }),
            new("beispiel", "Beispiel: E-Mails sortieren", "30 Beispiele: Rechnung, Termin, Werbung", () => TrainDoc(TrainSample)),
        ],
        Ribbon =
        [
            ("Training", [
                new ProgramCmd("train-run", "Trainieren", d => TrainStart(d), Tip: "Feste Aufteilung: ein Teil zum Lernen, der Rest zum Prüfen."),
                new ProgramCmd("train-class", "Kategorie hinzufügen", d => TrainAddClass(d), Tip: "Eine neue, leere Kategorie."),
                new ProgramCmd("train-add", "Beispiel hinzufügen", d => TrainNewExample(d), Tip: "Springt in das Eingabefeld der ersten Kategorie."),
                new ProgramCmd("train-import", "CSV importieren …", d => _ = TrainImport(d), Tip: "Erste Spalte Text, zweite Kategorie."),
            ]),
            ("Modell", [
                new ProgramCmd("train-load", "Modell laden …", d => _ = TrainLoad(d), Tip: "Ein gespeichertes Trendo-Modell (.json) öffnen."),
            ]),
            // T-0740: das Modell benutzen – im Stapel auf CSV oder Ordner, mit Fortschritt und Abbrechen
            ("Anwenden", [
                new ProgramCmd("train-apply-csv", "CSV einordnen …", d => _ = TrainPickCsv(d), Tip: "Jede Zeile einer CSV-Datei bekommt Kategorie und Sicherheit."),
                new ProgramCmd("train-apply-folder", "Ordner einordnen …", d => _ = TrainPickFolder(d), Tip: "Jede Textdatei eines Ordners bekommt Kategorie und Sicherheit."),
                new ProgramCmd("train-batch-save-cmd", "Vorhersagen speichern …", d => _ = TrainSaveBatch(d), Tip: "Die Tabelle mit den Vorhersagen als CSV-Datei."),
            ]),
        ],
        GroupLevels = new() { ["Modell"] = 1 },
        Menus = TrainMenus,
        Exports =
        [
            new("json", "Modell (.json)", ".json", (d, f) => { File.WriteAllText(f, TrainModel(d)?.ToJson() ?? throw new InvalidOperationException("Noch nicht trainiert.")); return f; }),
            new("md", "Auswertung (.md)", ".md", (d, f) => { var e = TrainEval(d) ?? throw new InvalidOperationException("Erst trainieren (mit Prüfanteil)."); File.WriteAllText(f, TextClassifier.Report(e.Eval, e.Train, TextClassifier.Warnings(TrainExamples(d)), d.Title) + (TrainCross(d) is { } cv ? "\n" + TrainCrossText(cv) + "\n" : "")); return f; }),
            new("pred", "Vorhersagen (.csv)", ".csv", (d, f) => TrainWriteBatch(d, f)), // T-0740
            new("csv", "Beispiele (.csv)", ".csv", (d, f) => { File.WriteAllText(f, "text;kategorie\n" + string.Join("\n", TrainExamples(d).Where(e => e.Text.Length > 0 || e.Label.Length > 0).Select(e => $"\"{e.Text.Replace("\"", "\"\"")}\";\"{e.Label.Replace("\"", "\"\"")}\"")) + "\n", new System.Text.UTF8Encoding(true)); return f; }),
        ],
        Workspace = TrainWorkspace,
        Status = d => { var ex = TrainExamples(d); var e = TrainEval(d); return $"{ex.Count(x => x.Label.Length > 0)} Beispiele · {TrainClasses(d, ex).Count} Kategorien · " + (e is { } v ? $"Genauigkeit {(v.Eval.Accuracy * 100).ToString("0.#", De)} %" : TrainModel(d) is not null ? "Modell da" : "noch nicht trainiert"); },
        Help = "1. Leg links je Kategorie eine Karte an (z. B. Rechnung, Termin, Werbung) und gib Beispiele ein: tippen und Eingabetaste, Dateien auf die Karte ziehen oder eine CSV importieren. Beispiele lassen sich in eine andere Kategorie ziehen; F2 bearbeitet, Entf entfernt. 2. „Trainieren“ lernt mit einem Teil der Beispiele und prüft mit dem Rest. 3. Rechts gibst du einen neuen Text ein und siehst je Kategorie, wie sicher die KI ist. Lag sie falsch, übernimmt „Richtig ist …“ den Text als Beispiel. Darunter stehen Genauigkeit, Verwechslungen und die falsch erkannten Beispiele. Gut wird es ab etwa 20 Beispielen je Kategorie. „CSV-Datei einordnen“ und „Ordner einordnen“ wenden die fertige KI auf viele Texte an, „Vorhersagen speichern“ legt die Tabelle als CSV ab. Alles bleibt auf deinem Rechner.",
    }, "ki trainieren", "eigene ki", "textklassifikator", "klassifizieren", "maschinelles lernen", "machine learning", "naive bayes", "kategorien lernen", "texte sortieren", "modell trainieren");
}
