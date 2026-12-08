using System.IO.Compression;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Trendo.Core;
using Trendo.Core.DreiD;
using Trendo.Core.Programs;
using Xunit;
using RgKern = Trendo.Core.DreiD.Rundgang;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0824b: Studio Architektur-Rundgang (STUDIO-ARCHTOUR-01), vom Klick bis zur Datei. Blender ist durch Ersatz im Speicher ersetzt.</summary>
public partial class T0824bDreiD_Ui
{
    const string RG = MainWindow.RgKey, PLAN = "architektur";

    [AvaloniaFact(DisplayName = "T-0824b Rundgang: Knopfleiste aus → Menü „Beispielwohnung begehen“, „Kamerapunkt merken“, „Bild rechnen“ (Blender-Ersatz) → Bild")]
    public async Task Rundgang_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); JsonObject? szene = null; w.DdBlenderErsatz = (s, _, _) => { szene = s.DeepClone().AsObject(); Assert.True(File.Exists(s["haus"]!.GetValue<string>())); File.WriteAllBytes(s["out"]!.GetValue<string>(), PngSchreiber.Bytes8(32, 20, 3, new byte[32 * 20 * 3])); return Task.CompletedTask; };
        try
        {
            w.Width = 1600; w.Height = 1100; w.Show(RG); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(RG)!; Assert.Null(w.TryFind<Image>("rg-bild")); Menue(w, RG, "rg-start"); Assert.NotNull(w.TryFind<Image>("rg-bild")); var n = MainWindow.RgProjektVon(d).Punkte.Count; Menue(w, RG, "rg-punkt"); Assert.Equal(n + 1, MainWindow.RgProjektVon(d).Punkte.Count);
            Menue(w, RG, "rg-rechnen"); await Until(() => w.DdLetzterLauf.IsCompleted, 30000); Settle(); Assert.StartsWith("Das Bild ist fertig", w.ProgramMessage(RG)); Assert.NotNull(w.TryFind<Image>("rg-foto-bild")); Assert.Equal(960, (int)szene!["w"]!); Assert.False(Directory.Exists(Path.GetDirectoryName(szene["haus"]!.GetValue<string>()))); Assert.False(w.DdLaeuft(RG));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b Rundgang: gehen mit Taste, Tür zu hält auf und geht beim Berühren auf, Karte und Raumwahl springen, Licht und Raum ändern, Export HTML, GLB, Ansicht, Bilder")]
    public async Task Rundgang_klick_bis_datei()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, RG); Tap(w, "prog-first-step"); var a = w.RgStandort(d); w.Find<Canvas>("rg-ansicht").Focus(); Settle(); w.KeyPress(Key.W, RawInputModifiers.None, PhysicalKey.W, "w"); w.KeyRelease(Key.W, RawInputModifiers.None, PhysicalKey.W, "w"); Settle(); var b = w.RgStandort(d); Assert.True(Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y) > .03, "Taste W bewegt nicht"); Assert.Equal(a.Blick, b.Blick);
            for (var i = 0; i < 40; i++) w.RgSchritt(d, .4, 0); var wand = w.RgStandort(d); for (var i = 0; i < 5; i++) w.RgSchritt(d, .4, 0); Assert.Equal(wand.X, w.RgStandort(d).X, .02); // Ende an der Wand
            var h = w.RgBau(MainWindow.RgProjektVon(d)); var t = h.Tueren[0]; var vor = t.Mitte + t.Quer * .6f; w.RgSprung(d, 0, vor.X, vor.Y); var offen = w.RgStandort(d).Offen; w.RgTuer(d); Assert.Equal(offen - 1, w.RgStandort(d).Offen); w.RgTuer(d); Assert.Equal(offen, w.RgStandort(d).Offen);
            w.RgSetMode(d, 1); w.Show(RG); Settle(); Tippe(w, "rg-datum", "21.12.2026"); Assert.Equal("2026-12-21", MainWindow.RgProjektVon(d).Datum); w.RgEinstellung(d, "ort", "München"); w.RgEinstellung(d, "nord", "40"); Assert.Equal(40, w.RgBau(MainWindow.RgProjektVon(d)).Nord, 1); w.RgRaumGehen(d, h.Raeume[1].Id); w.RgRaumFeld(d, "boden", "fliesen"); w.RgRaumFeld(d, "farbe", "#AEB8A0"); w.RgRaumFeld(d, "lampe", "1"); var r = w.RgBau(MainWindow.RgProjektVon(d)).Raeume[1]; Assert.Equal(("fliesen", true), (r.Belag, r.Lampe)); var stand = d.Data.ToJsonString(); Assert.ThrowsAny<ArgumentException>(() => w.RgEinstellung(d, "datum", "morgen")); Assert.ThrowsAny<ArgumentException>(() => w.RgEinstellung(d, "auge", "9")); Assert.ThrowsAny<ArgumentException>(() => w.RgRaumFeld(d, "farbe", "rot")); Assert.Equal(stand, d.Data.ToJsonString());
            w.RgSetMode(d, 2); w.Show(RG); Settle(); Tap(w, "rg-item-1"); Tippe(w, "rg-p-name", "Ruheraum"); Tap(w, "rg-p-hoch"); Assert.Equal("Ruheraum", MainWindow.RgProjektVon(d).Punkte[0].Name);
            var html = File.ReadAllText(await Exportiere(w, RG, "html")); Assert.Contains("default-src 'none'", html); Assert.DoesNotContain("://", html); Assert.True(new GlbDatei(File.ReadAllBytes(await Exportiere(w, RG, "glb"))).Dreiecke > 20000);
            RealClick(w, w.Find<Button>("prog-export-ansichten")); await Until(() => w.ProgramMessage(RG).StartsWith("Exportiert:", StringComparison.Ordinal) && w.ProgramMessage(RG).Contains(".zip"), 60000); using var z = ZipFile.OpenRead(w.ProgramMessage(RG)["Exportiert: ".Length..].Trim()); Assert.Equal(MainWindow.RgProjektVon(d).Punkte.Count, z.Entries.Count); Assert.All(z.Entries, e => Assert.True(e.Length > 20000));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b Rundgang: Grundriss aus „Wohnung planen“ kommt als Kopie, offen und aus Datei; kaputte und leere Pläne ändern nichts; das Original bleibt")]
    public void Rundgang_plan()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var q = Open(w, PLAN, "haus"); var hg = Trendo.Core.Arch.FloorPlan.From(q.Data); hg.Background = new() { Path = "C:/Geheim-Ordner/plan.png", CmPerPx = 1 }; hg.WriteTo(q.Data); var original = q.Data.ToJsonString(); var d = Open(w, RG); Assert.NotNull(w.TryFind<ComboBox>("rg-planwahl")); Tap(w, "rg-b-plan"); var p = MainWindow.RgProjektVon(d); Assert.True(w.RgBau(p).Raeume.Count >= 4 && p.Punkte.Count > 0); Assert.DoesNotContain("Geheim-Ordner", d.Data.ToJsonString()); w.RgEinstellung(d, "nord", "77"); Assert.Equal(original, q.Data.ToJsonString());
            var f = Path.Combine(root, "plan.tdoc"); q.Save(f); var d2 = Open(w, RG, "wohnung"); w.RgPlanDatei(d2, f); Assert.Equal(w.RgBau(p).Raeume.Count, w.RgBau(MainWindow.RgProjektVon(d2)).Raeume.Count); Assert.DoesNotContain(root, d2.Data.ToJsonString().Replace("\\\\", "\\")); var stand = d2.Data.ToJsonString();
            foreach (var (n, t) in new[] { ("a.tdoc", "kein json"), ("b.tdoc", ""), ("c.tdoc", "{\"studio\":\"SPEC-01\",\"data\":{\"rooms\":[null]}}"), ("d.txt", "x"), ("e.tdoc", new string('[', 20000)) }) { var x = Path.Combine(root, n); File.WriteAllText(x, t); Assert.ThrowsAny<Exception>(() => w.RgPlanDatei(d2, x)); Assert.Equal(stand, d2.Data.ToJsonString()); } Assert.Throws<InvalidOperationException>(() => w.RgPlanSetzen(d2, [], "leer")); Assert.Equal(stand, d2.Data.ToJsonString());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b Rundgang Video: Abbruch speichert nichts und räumt auf; FFmpeg-Fehler steht verständlich da; ohne FFmpeg ein nächster Schritt; mit echtem FFmpeg entsteht ein MP4")]
    public async Task Rundgang_video()
    {
        var (w, _, _) = Ui.Open(); string? ordner = null;
        try
        {
            var d = Open(w, RG, "wohnung"); Assert.Contains("FFmpeg", Assert.ThrowsAny<Exception>((Action)(() => _ = w.RgVideoRechnen(d, false))).Message); w.RgFfmpegPath = "gibt-es-nicht.exe"; var weg = new TaskCompletionSource();
            w.DdBlenderErsatz = async (s, _, ct) => { ordner = s["ordner"]!.GetValue<string>(); weg.TrySetResult(); await Task.Delay(-1, ct); }; w.Show(RG); Settle(); _ = w.RgVideoRechnen(d, true); await Until(() => weg.Task.IsCompleted, 30000); Settle(); Tap(w, "rg-abbrechen"); await Until(() => w.DdLetzterLauf.IsCompleted); Assert.StartsWith("Abgebrochen", w.ProgramMessage(RG)); Assert.False(Directory.Exists(ordner)); Assert.False(w.DdLaeuft(RG));
            w.DdBlenderErsatz = (s, _, _) => { ordner = s["ordner"]!.GetValue<string>(); Assert.True(s["kameras"]!.AsArray().Count > 48); for (var i = 0; i < 6; i++) { using var b = new SkiaSharp.SKBitmap(64, 36); b.Erase(SkiaSharp.SKColors.Gray); using var o = File.Create(Path.Combine(ordner, $"bild{i:00000}.jpg")); b.Encode(o, SkiaSharp.SKEncodedImageFormat.Jpeg, 90); } return Task.CompletedTask; };
            _ = w.RgVideoRechnen(d, true); await Until(() => w.DdLetzterLauf.IsCompleted, 30000); Assert.DoesNotContain("fertig", w.ProgramMessage(RG)); Assert.False(w.DdLaeuft(RG)); Assert.False(Directory.Exists(ordner)); var ff = Cli.Find("ffmpeg"); Assert.SkipWhen(ff is null, "FFmpeg ist auf diesem PC nicht vorhanden."); w.RgFfmpegPath = ff; _ = w.RgVideoRechnen(d, true); await Until(() => w.DdLetzterLauf.IsCompleted, 60000); Settle(); Assert.StartsWith("Das Video ist fertig", w.ProgramMessage(RG)); Assert.False(Directory.Exists(ordner));
            RealClick(w, w.Find<Button>("prog-export-video")); await Until(() => w.ProgramMessage(RG).StartsWith("Exportiert:", StringComparison.Ordinal)); Assert.Equal("ftyp", System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(w.ProgramMessage(RG)["Exportiert: ".Length..].Trim()), 4, 4));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b Rundgang: KI-Sperre und Claude-Brücke – den Grundriss übernimmt nur die Person")]
    public async Task Rundgang_importe_nur_person()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var q = Open(w, PLAN, "haus"); var f = Path.Combine(root, "plan.tdoc"); q.Save(f); var d = Open(w, RG, "wohnung"); var vorher = d.Data.ToJsonString(); KiAktiv(w, 1); w.RgPlanDatei(d, f); w.RgPlanOffen(d); Assert.Equal(vorher, d.Data.ToJsonString()); KiAktiv(w, 0);
            w.Show(RG); Settle(); var m = await PlatteE2E.Bridge(w, RG, Path.Combine(root, "claude-rg")); foreach (var k in new[] { "prog-cmd-rg-plan", "prog-cmd-rg-datei", "rg-b-plan", "rg-b-datei" }) { var r = await PlatteE2E.Klick(w, m, k, ja: true); Settle(); Assert.True(r.Failed, k + ": " + r.Text); } Assert.Equal(vorher, d.Data.ToJsonString());
        }
        finally { KiAktiv(w, 0); PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824b Rundgang KI: Kamerapunkt erst als Vorschau, „Ja, behalten“ = ein Rückgängig-Schritt; Standort bleibt unsichtbar; Vorhandenes ist geschützt")]
    public async Task Rundgang_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; w.InstalledModelsOverride = () => [new InstalledModel("ersatz", 1)];
        try
        {
            await KiWeg(w, RG, "wohnung", Plan("kamerapunkt.anlegen", new JsonObject { ["raum"] = "Küche" }), "Füg bitte noch einen Kamerapunkt in der Küche hinzu", "Geheim-Rundgang-4711", d => w.RgEinstellung(d, "name", "Geheim-Rundgang-4711"));
            var a = RgKern.Json(RgKern.Vorlage("wohnung")); var b = RgKern.Lesen(a); b.Uhr = 3; Assert.NotNull(MainWindow.RgKiCheck(a, RgKern.Json(b))); b = RgKern.Lesen(a); b.Punkte.RemoveAt(0); Assert.NotNull(MainWindow.RgKiCheck(a, RgKern.Json(b))); b = RgKern.Lesen(a); RgKern.Anfuegen(b, "X", 0, 1, 1, 0); Assert.Null(MainWindow.RgKiCheck(a, RgKern.Json(b)));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.InstalledModelsOverride = null; w.Close(); }
    }
}
