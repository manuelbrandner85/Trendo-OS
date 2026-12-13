using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SkiaSharp;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using A11y = Trendo.Core.Sys.A11y;

namespace Trendo.App.Tests;

/// <summary>T-0829d: gemeinsame Handgriffe der Tests für „Nachhilfe“ und „Quiz“.</summary>
internal static class T0829dHilfe
{
    internal static (MainWindow W, string Root) Fenster(string stil = "trendo", string design = "dunkel", int breite = 1600, int hoehe = 1000, int stufe = UserLevel.Erweitert)
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        var s = UserSettings.Load(root); (s.SetupDone, s.Style, s.Theme) = (true, stil, design); s.Save(root);
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher()), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = breite, Height = hoehe };
        w.FreigabeConfirm = _ => Task.FromResult(true); w.ProgramSetLevel(stufe); w.Show(); Settle();
        if (w.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == "splash") is { Parent: Panel p } s0) p.Children.Remove(s0); // Startbild blendet sonst erst nach 1,5 s aus und läge auf den Bildern
        return (w, root);
    }
    /// <summary>Design zurück auf „dunkel“ – die Farben der Oberfläche gelten je Prozess.</summary>
    internal static void Zu(MainWindow w, string root, string stil = "trendo", string design = "dunkel")
    {
        w.Close(); if (stil == "trendo" && design == "dunkel") return;
        var s = UserSettings.Load(root); (s.Style, s.Theme) = ("trendo", "dunkel"); s.Save(root);
        new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher()), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")).Close();
    }

    /// <summary>Auf einen Zustand warten, nie auf eine feste Zeit.</summary>
    internal static async Task Bis(Func<bool> ok, string was, int ms = 20000)
    {
        var bis = DateTime.UtcNow.AddMilliseconds(ms);
        while (!ok()) { Assert.True(DateTime.UtcNow < bis, "nicht eingetreten: " + was); Dispatcher.UIThread.RunJobs(); await Task.Delay(15); }
        Settle();
    }

    internal static void Taste(MainWindow w, Key k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPress(k, m, PhysicalKey.None, null); Settle(); w.KeyRelease(k, m, PhysicalKey.None, null); Settle(); }
    /// <summary>Ins Feld klicken und tippen – ohne das Feld danach zu verlassen.</summary>
    internal static void Tippe(MainWindow w, string feld, string text)
    {
        var t = V<TextBox>(w, feld); t.BringIntoView(); Settle(); RealClick(w, V<TextBox>(w, feld)); Settle(); t = V<TextBox>(w, feld); Assert.True(t.IsFocused, feld + " hat nach dem Klick keinen Cursor");
        t.SelectAll(); foreach (var c in text) w.KeyTextInput(c.ToString()); Settle();
    }
    internal static void Klick(MainWindow w, string name) { Settle(); V<Control>(w, name).BringIntoView(); Settle(); RealClick(w, V<Control>(w, name)); Settle(); }
    internal static T? Wenn<T>(MainWindow w, string name) where T : Control { Settle(); return w.GetVisualDescendants().OfType<T>().LastOrDefault(c => c.Name == name && c.IsEffectivelyVisible && c.Bounds.Width > 0); }

    internal static string Foto(string ordner, string name, int b, int h, SKEncodedImageFormat f = SKEncodedImageFormat.Png)
    {
        using var bm = new SKBitmap(b, h); using (var c = new SKCanvas(bm))
        {
            using var himmel = new SKPaint { Color = new SKColor(0x8F, 0xB8, 0xD8) }; using var berg = new SKPaint { Color = new SKColor(0x4A, 0x5D, 0x4E), IsAntialias = true }; using var schnee = new SKPaint { Color = SKColors.White, IsAntialias = true };
            c.DrawRect(0, 0, b, h, himmel); using var p = new SKPath(); p.MoveTo(0, h); p.LineTo(b * .45f, h * .2f); p.LineTo(b, h); p.Close(); c.DrawPath(p, berg);
            using var q = new SKPath(); q.MoveTo(b * .36f, h * .36f); q.LineTo(b * .45f, h * .2f); q.LineTo(b * .57f, h * .38f); q.Close(); c.DrawPath(q, schnee);
        }
        using var img = SKImage.FromBitmap(bm); using var d = img.Encode(f, 90); var pfad = Path.Combine(ordner, name); File.WriteAllBytes(pfad, d.ToArray()); return pfad;
    }

    /// <summary>Bilder zum Ansehen: nur mit TRENDO_TEST_BILDER=1 und TRENDO_BILD_ORDNER, nie im Repo.</summary>
    internal static void Bild(MainWindow w, string name)
    {
        if (Environment.GetEnvironmentVariable("TRENDO_TEST_BILDER") != "1" || Environment.GetEnvironmentVariable("TRENDO_BILD_ORDNER") is not { Length: > 0 } dir) return;
        Directory.CreateDirectory(dir); Settle(); w.UpdateLayout(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); w.CaptureRenderedFrame()?.Save(Path.Combine(dir, name + ".png"), new PngBitmapEncoderOptions());
    }

    /// <summary>Alle sichtbaren Texte unter <paramref name="wo"/> mit weniger als 4,5:1 (gesperrte Bedienelemente zählen nicht). Gemischt wird mit allen Flächen dahinter.</summary>
    internal static List<string> Kontraste(Control wo)
    {
        static Color Ueber(Color u, Color o, double a) { a *= o.A / 255.0; byte M(byte x, byte y) => (byte)Math.Round(x + (y - x) * a); return Color.FromRgb(M(u.R, o.R), M(u.G, o.G), M(u.B, o.B)); }
        static string H(Color x) => $"#{x.R:X2}{x.G:X2}{x.B:X2}";
        var r = new List<string>();
        foreach (var t in wo.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.IsEffectivelyEnabled && t.Bounds.Width > 0 && t.Text is { Length: > 0 } x && x.Trim().Length > 0 && t.Foreground is ISolidColorBrush))
        {
            var weg = t.GetVisualAncestors().ToList(); weg.Reverse(); var c = Colors.Black; var deck = t.Opacity;
            foreach (var v in weg)
            {
                var f = v switch { Border b => b.Background, Panel p => p.Background, ContentPresenter p => p.Background, Window p => p.Background, _ => null };
                if (f is ISolidColorBrush s) c = Ueber(c, s.Color, s.Opacity); else if (f is IGradientBrush { GradientStops.Count: > 0 } g) c = Ueber(c, g.GradientStops[0].Color, g.Opacity);
                deck *= v is Window ? 1 : v.Opacity;
                if (v is TextBox tb && tb.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == "PART_BorderElement") is { Background: ISolidColorBrush s2 } rand && !weg.Contains(rand)) c = Ueber(c, s2.Color, s2.Opacity);
            }
            var fg = (ISolidColorBrush)t.Foreground!; var schrift = Ueber(c, fg.Color, fg.Opacity * deck); var k = A11y.Contrast(H(schrift), H(c));
            if (k < 4.5) r.Add($"„{(t.Text!.Length > 40 ? t.Text[..40] : t.Text)}“ {H(schrift)} auf {H(c)} = {k:0.00}");
        }
        return r;
    }

    /// <summary>Jedes bedienbare Element hat einen Namen für Vorleseprogramme: eigener Name, Beschriftung oder Platzhalter.</summary>
    internal static List<string> OhneNamen(Control wo) =>
        [.. wo.GetVisualDescendants().OfType<Control>().Where(c => c is Button or TextBox or ComboBox or Slider or CheckBox && c.IsEffectivelyVisible && c.Focusable && c.Name is { Length: > 0 } n && !n.StartsWith("PART_", StringComparison.Ordinal))
            .Where(c => AutomationProperties.GetName(c) is not { Length: > 0 } && !(c is ContentControl { Content: string { Length: > 2 } }) && !(c is ContentControl cc && cc.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Length > 2)) && !(c is TextBox { PlaceholderText.Length: > 0 }))
            .Select(c => $"{c.GetType().Name} {c.Name}")];
}
