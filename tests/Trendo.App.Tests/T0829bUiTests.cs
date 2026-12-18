using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0829b: gemeinsame Helfer. Bedient wird mit echten Maus- und Tastaturereignissen, gewartet auf Zustände (mit Höchstdauer), nicht auf Zeit.</summary>
static class T0829b
{
    public static void Pump() => Dispatcher.UIThread.RunJobs();
    /// <summary>Die Person lässt sich Zeit: Erst danach zählt dieselbe Handlung als Antwort auf eine Frage (T-0829f6).</summary>
    public static void Weile() => Uhr.Vor(TimeSpan.FromSeconds(2));
    static readonly TestUhr Uhr = new(); static T0829b() => MainWindow.FrageUhr = Uhr;
    /// <summary>Steht still, bis ein Test sie vorstellt: Ein langsamer Rechner macht aus einem Doppelklick keine zwei Klicks.</summary>
    sealed class TestUhr : TimeProvider { long _jetzt = System.GetTimestamp(); /* T-0830d: schließt an die echte Uhr an, sonst läge die erste Frage eines Laufs in der Zukunft */ public void Vor(TimeSpan t) => Interlocked.Add(ref _jetzt, (long)(t.TotalSeconds * TimestampFrequency)); public override long GetTimestamp() => Interlocked.Read(ref _jetzt); }
    public static void Until(Func<bool> ok, string what, int ms = 15000)
    {
        for (var t = System.Diagnostics.Stopwatch.StartNew(); t.ElapsedMilliseconds < ms;) { Pump(); if (ok()) return; Thread.Sleep(5); }
        Assert.Fail("Nicht erreicht: " + what);
    }
    public static T Get<T>(MainWindow w, string name) where T : Control { T? c = null; Until(() => (c = Find<T>(w, name)) is { IsEffectivelyVisible: true, Bounds.Width: > 0 }, name); return c!; }
    public static T? Find<T>(MainWindow w, string name) where T : Control { Pump(); return w.GetVisualDescendants().OfType<T>().LastOrDefault(c => c.Name == name); }
    /// <summary>Neuen Aufbau auch dem Treffertest bekannt machen – ohne Zeichentakt trifft die Maus noch den alten.</summary>
    public static void Takt(MainWindow w) { Pump(); w.UpdateLayout(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Pump(); }
    public static Point At(MainWindow w, Control c, double fx = 0.5, double fy = 0.5) { Takt(w); return c.TranslatePoint(new Point(c.Bounds.Width * fx, c.Bounds.Height * fy), w)!.Value; }
    public static void Click(MainWindow w, string name) { var c = Get<Control>(w, name); Assert.True(c.IsEffectivelyEnabled, name + " ist gesperrt"); c.BringIntoView(); Pump(); ClickAt(w, At(w, c)); }
    public static void ClickAt(MainWindow w, Point p, RawInputModifiers m = RawInputModifiers.None) { Weile(); w.MouseMove(p, m); w.MouseDown(p, MouseButton.Left, m); w.MouseUp(p, MouseButton.Left, m); Pump(); }
    public static void Type(MainWindow w, string box, string text) { var b = Get<TextBox>(w, box); b.BringIntoView(); b.Focus(); b.SelectAll(); Pump(); w.KeyTextInput(text); Pump(); }
    public static void Press(MainWindow w, PhysicalKey k, RawInputModifiers m = RawInputModifiers.None) { Weile(); w.KeyPressQwerty(k, m); w.KeyReleaseQwerty(k, m); Pump(); }
    public static MainWindow Look(MainWindow w, string name) { w.Show("settings"); Pump(); w.Find<Button>(name).Press(); Pump(); var n = w.ReopenedAs ?? w; Pump(); return n; }
    /// <summary>Mit TRENDO_TEST_BILDER=1 und TRENDO_BILD_ORDNER werden Bilder zum Ansehen abgelegt (nie im Repo).</summary>
    public static void Bild(MainWindow w, string name)
    {
        if (Environment.GetEnvironmentVariable("TRENDO_TEST_BILDER") != "1" || Environment.GetEnvironmentVariable("TRENDO_BILD_ORDNER") is not { Length: > 0 } dir) return;
        // Ohne laufende Nachrichtenschleife feuert der Zeitgeber des Startbildschirms nicht verlässlich: er verdeckte sonst die Seite, um die es geht
        foreach (var t in w.GetVisualDescendants().OfType<Border>().Where(t => t.Name == "splash").ToList()) t.IsVisible = false;
        for (var i = 0; i < 12; i++) { Pump(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Thread.Sleep(30); }
        w.CaptureRenderedFrame()?.Save(Path.Combine(dir, name + ".png"), new PngBitmapEncoderOptions());
    }
    static double Hell(Color c) { static double L(byte v) { var x = v / 255.0; return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); } return 0.2126 * L(c.R) + 0.7152 * L(c.G) + 0.0722 * L(c.B); }
    static Color Ueber(Color oben, double deckung, Color unten) { var a = oben.A / 255.0 * deckung; byte M(byte o, byte u) => (byte)Math.Round(o * a + u * (1 - a)); return Color.FromRgb(M(oben.R, unten.R), M(oben.G, unten.G), M(oben.B, unten.B)); }
    /// <summary>Barrierefreiheit der Arbeitsfläche: jedes bedienbare Element hat einen gesprochenen Namen, jeder Text auf einfarbigem Grund mindestens 4,5 : 1.</summary>
    public static void Barrierefrei(MainWindow w, string flaeche, string wo)
    {
        var root = Get<Control>(w, flaeche); var schlecht = new List<string>();
        foreach (var c in root.GetVisualDescendants().OfType<Control>().Where(c => c is Button or TextBox or CheckBox or ListBox or Expander && c.IsEffectivelyVisible && c.Name?.StartsWith("PART_") != true && c.TemplatedParent is null))
            if (string.IsNullOrWhiteSpace(Avalonia.Automation.AutomationProperties.GetName(c)) && (c as ContentControl)?.Content is not string { Length: > 0 } && (c as Expander)?.Header is not string && !c.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Length > 0)) schlecht.Add($"{wo}: {c.GetType().Name} „{c.Name}“ ohne Namen");
        foreach (var t in root.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.IsEffectivelyEnabled && t.Text?.Trim().Length > 0 && t.Foreground is ISolidColorBrush))
        {
            var lagen = new List<(Color C, double D)>(); var fest = false;
            foreach (var v in t.GetVisualAncestors())
            {
                var bg = v switch { Border x => x.Background, Panel x => x.Background, Avalonia.Controls.Presenters.ContentPresenter x => x.Background, _ => null };
                if (bg is ISolidColorBrush b && b.Color.A > 0) { lagen.Add((b.Color, b.Opacity)); if (b.Color.A == 255 && b.Opacity >= 1) { fest = true; break; } } else if (bg is not null and not ISolidColorBrush) break;
            }
            if (!fest) continue;
            var grund = lagen[^1].C; for (var i = lagen.Count - 2; i >= 0; i--) grund = Ueber(lagen[i].C, lagen[i].D, grund);
            var f = (ISolidColorBrush)t.Foreground!; var vorn = Ueber(f.Color, f.Opacity, grund); double h = Hell(vorn), d = Hell(grund), k = (Math.Max(h, d) + 0.05) / (Math.Min(h, d) + 0.05);
            if (k < 4.5) schlecht.Add($"{wo}: „{t.Text}“ {k:0.0} : 1 ({vorn} auf {grund})");
        }
        Assert.True(schlecht.Count == 0, string.Join("\n", schlecht.Distinct()));
    }
    /// <summary>Alles, was in der Arbeitsfläche als Text zu lesen ist.</summary>
    public static string Seen(Control c) => string.Join("\n", c.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text));
}

/// <summary>T-0829b (STUDIO-TRAIN-01): „Eigene KI trainieren“ in drei Spalten. Training und Auswertung laufen echt.</summary>
public class T0829bTrain_Ui
{
    const string K = "ki-trainieren-programm";

    static (MainWindow W, string Root, ProgramDocument D) Offen(string vorlage, double b = 1600, double h = 1000)
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = b; w.Height = h;
        w.ProgramNew(K, vorlage); w.Show(K); T0829b.Until(() => T0829b.Find<Border>(w, "train-result-card") is { Bounds.Width: > 0 }, "Seite angeordnet");
        return (w, root, w.ProgramActive(K)!);
    }
    static List<string> Labels(ProgramDocument d) => d.List("examples").Select(n => n!["label"]!.ToString()).ToList();
    static string[] Classes(ProgramDocument d) => [.. ((JsonArray)d.Data["classes"]!).Select(n => n!.ToString())];

    [AvaloniaFact(DisplayName = "T-0829b Training: drei Spalten nebeneinander, schmal untereinander; Arbeitsfläche gemeldet, ein Goldknopf")]
    public void Spalten()
    {
        var (w, _, _) = Offen("beispiel");
        try
        {
            double X(string n) => T0829b.At(w, T0829b.Get<Border>(w, n), 0, 0).X; double Y(string n) => T0829b.At(w, T0829b.Get<Border>(w, n), 0, 0).Y;
            Assert.True(X("train-card") < X("train-mid-card") && X("train-mid-card") < X("train-result-card")); Assert.Equal(Y("train-card"), Y("train-result-card"), 1);
            Assert.NotEmpty(w.ProgramCatalogInspect(K).Item1);
            w.ProgramBand = false; w.Show(K); var gold = T0829b.Get<Button>(w, "train-go-run").Background; // ohne Knopfleiste (Standard) ist „Trainieren“ in der Mitte der eine Goldknopf
            Assert.Single(T0829b.Find<Grid>(w, "train-work")!.GetVisualDescendants().OfType<Button>(), b => b.IsEffectivelyVisible && Equals(b.Background?.ToString(), gold?.ToString()));
            T0829b.Get<ScrollViewer>(w, "train-scroll").MaxWidth = 700; T0829b.Pump(); T0829b.Bild(w, "train-schmal");
            T0829b.Until(() => Y("train-mid-card") > Y("train-card") + 50, "Spalten untereinander");
            Assert.Equal(X("train-card"), X("train-result-card"), 1);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Training: von leer bis zur Antwort – Kategorien umbenennen, Beispiele tippen und einfügen, trainieren, Balken ergeben 100 Prozent")]
    public void Von_leer_bis_antwort()
    {
        var (w, _, d) = Offen("leer");
        try
        {
            Assert.False(T0829b.Get<Button>(w, "train-go-run").IsEnabled); // ohne Beispiele nichts zu trainieren
            T0829b.Type(w, "train-class-name-0", "Obst"); T0829b.Press(w, PhysicalKey.Enter);
            T0829b.Type(w, "train-class-name-1", "Werkzeug"); T0829b.Press(w, PhysicalKey.Enter);
            Assert.Equal(["Obst", "Werkzeug"], Classes(d));
            T0829b.Type(w, "train-new-0", "Apfel Birne"); T0829b.Press(w, PhysicalKey.Enter);
            T0829b.Until(() => w.FocusManager?.GetFocusedElement() is TextBox { Name: "train-new-0" }, "Feld bleibt bereit für das nächste Beispiel");
            T0829b.Get<TextBox>(w, "train-new-0").Text = "Banane Apfel\nKirsche Pflaume\n\nBirne Kirsche"; T0829b.Press(w, PhysicalKey.Enter);
            Assert.Equal("4 Beispiele", T0829b.Get<TextBlock>(w, "train-class-count-0").Text);
            T0829b.Get<TextBox>(w, "train-new-1").Text = "Hammer Zange\nSäge Hammer\nZange Bohrer\nBohrer Säge"; T0829b.Get<TextBox>(w, "train-new-1").Focus(); T0829b.Press(w, PhysicalKey.Enter);
            T0829b.Click(w, "train-go-run");
            Assert.StartsWith("✓ Trainiert mit 6 Beispielen, geprüft mit 2", w.ProgramMessage(K));
            T0829b.Type(w, "train-probe", "Apfel und Kirsche");
            Assert.StartsWith("Obst – ", T0829b.Get<TextBlock>(w, "train-probe-label").Text);
            var sum = T0829b.Get<ProgressBar>(w, "train-bar-0").Value + T0829b.Get<ProgressBar>(w, "train-bar-1").Value; Assert.Equal(1, sum, 3);
            T0829b.Type(w, "train-probe", "Xylophon"); Assert.NotNull(T0829b.Find<TextBlock>(w, "train-probe-guess")); // unbekanntes Wort: ehrlich geraten
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Training: Beispiel mit der Maus in eine andere Kategorie ziehen, mehrere zusammen, Esc bricht ab, Rückgängig holt zurück")]
    public void Ziehen()
    {
        var (w, _, d) = Offen("beispiel", 1700, 1300);
        try
        {
            Point Row(int i, double x = 0.3) => T0829b.At(w, T0829b.Get<TextBlock>(w, "train-ex-" + i), x);
            void Drag(Point a, Point b, bool esc = false)
            {
                w.MouseMove(a); w.MouseDown(a, MouseButton.Left);
                for (var i = 1; i <= 6; i++) { w.MouseMove(a + (b - a) * (i / 6.0), RawInputModifiers.LeftMouseButton); T0829b.Pump(); }
                if (esc) T0829b.Press(w, PhysicalKey.Escape);
                w.MouseUp(b, MouseButton.Left); T0829b.Pump();
            }
            Point Card(int c) => T0829b.At(w, T0829b.Get<Border>(w, "train-class-" + c), 0.5, 0.1);
            Assert.Equal("Rechnung", Labels(d)[0]);
            Drag(Row(0), Card(1), esc: true); Assert.Equal("Rechnung", Labels(d)[0]);
            Drag(Row(0, 0.7), Card(1)); /* andere Stelle, sonst gilt es als Doppelklick */ Assert.Equal("Termin", Labels(d)[0]); Assert.Equal("11 Beispiele", T0829b.Get<TextBlock>(w, "train-class-count-1").Text);
            T0829b.ClickAt(w, Row(1)); T0829b.ClickAt(w, Row(2), RawInputModifiers.Control); Drag(Row(1), Card(1));
            Assert.Equal(["Termin", "Termin", "Termin", "Rechnung"], Labels(d).Take(4));
            T0829b.Press(w, PhysicalKey.Z, RawInputModifiers.Control); Assert.Equal(["Termin", "Rechnung", "Rechnung"], Labels(d).Take(3));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Training: Datei auf eine Kategorie ziehen macht Beispiele; CSV auf die freie Fläche bringt Kategorien mit; Ordner mit Unterordnern ebenso")]
    public void Dateien_ablegen()
    {
        var (w, root, d) = Offen("leer");
        try
        {
            void Drop(Control on, string path, double fy)
            {
                var dt = new DataTransfer(); dt.Add(DataTransferItem.CreateFile(Directory.Exists(path) ? w.StorageProvider.TryGetFolderFromPathAsync(path).GetAwaiter().GetResult()! : w.StorageProvider.TryGetFileFromPathAsync(path).GetAwaiter().GetResult()!));
                var p = T0829b.At(w, on, 0.5, fy);
                foreach (var t in new[] { RawDragEventType.DragEnter, RawDragEventType.DragOver, RawDragEventType.Drop }) { w.DragDrop(p, t, dt, DragDropEffects.Copy); T0829b.Pump(); }
            }
            var txt = Path.Combine(root, "obst.txt"); File.WriteAllText(txt, "Apfel\nBirne\nKirsche\n");
            Drop(T0829b.Get<Border>(w, "train-class-1"), txt, 0.3);
            Assert.Equal(["Kategorie 2", "Kategorie 2", "Kategorie 2"], Labels(d));
            var csv = Path.Combine(root, "mit.csv"); File.WriteAllText(csv, "text;kategorie\nHammer;Werkzeug\nSäge;Werkzeug\n");
            Drop(T0829b.Get<Border>(w, "train-card"), csv, 0.01);
            Assert.Equal(["Kategorie 2", "Kategorie 2", "Kategorie 2", "Werkzeug", "Werkzeug"], Labels(d)); Assert.NotNull(T0829b.Find<Border>(w, "train-class-2"));
            var dir = Directory.CreateDirectory(Path.Combine(root, "daten")).FullName; Directory.CreateDirectory(Path.Combine(dir, "Tiere")); File.WriteAllText(Path.Combine(dir, "Tiere", "a.txt"), "Hund\nKatze");
            w.ProgramRun(K, () => w.TrainDropExamples(d, dir)); T0829b.Pump();
            Assert.Equal("Tiere", Labels(d)[^1]); Assert.Equal("Hund\nKatze", d.List("examples")[^1]!["text"]!.ToString()); // je Datei ein Beispiel
            w.ProgramRun(K, () => w.TrainDropExamples(d, Path.Combine(dir, "Tiere"))); Assert.Contains("keine Unterordner", w.ProgramMessage(K));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Training: Beispiel mit F2 bearbeiten, Esc verwirft, Entf entfernt; Kategorie löschen und mit Strg+Z zurückholen")]
    public void Tastatur_und_loeschen()
    {
        var (w, _, d) = Offen("beispiel", 1700, 1300);
        try
        {
            string T(int i) => d.List("examples")[i]!["text"]!.ToString(); var before = T(0);
            void Pick(int i) { T0829b.ClickAt(w, T0829b.At(w, T0829b.Get<TextBlock>(w, "train-ex-" + i), 0.3)); }
            Pick(0); T0829b.Press(w, PhysicalKey.F2); T0829b.Until(() => w.FocusManager?.GetFocusedElement() is TextBox { Name: "train-text-0" }, "Zeile wird bearbeitet");
            w.KeyTextInput("verworfen"); T0829b.Press(w, PhysicalKey.Escape); T0829b.Until(() => T0829b.Find<TextBox>(w, "train-text-0") is null, "Bearbeiten beendet"); Assert.Equal(before, T(0));
            Pick(0); T0829b.Press(w, PhysicalKey.F2); T0829b.Until(() => w.FocusManager?.GetFocusedElement() is TextBox { Name: "train-text-0" }, "Zeile wird bearbeitet");
            w.KeyTextInput("Neue Rechnung im Anhang"); T0829b.Press(w, PhysicalKey.Enter); Assert.Equal("Neue Rechnung im Anhang", T(0));
            Pick(1); T0829b.Press(w, PhysicalKey.Delete); Assert.Equal(29, d.List("examples").Count);
            T0829b.Click(w, "train-class-more-2"); T0829b.Until(() => T0829b.Get<Button>(w, "train-class-more-2").ContextMenu!.IsOpen, "Menü offen");
            T0829b.Get<Button>(w, "train-class-more-2").ContextMenu!.Items.OfType<MenuItem>().Single(m => m.Name == "train-class-del-2").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); T0829b.Pump();
            Assert.DoesNotContain("Werbung", Labels(d)); Assert.Equal(2, Classes(d).Length);
            w.Show(K); T0829b.Get<Button>(w, "train-class-add").Focus(); T0829b.Press(w, PhysicalKey.Z, RawInputModifiers.Control); Assert.Contains("Werbung", Labels(d)); Assert.Equal(29, d.List("examples").Count);
            w.ProgramRun(K, () => w.TrainRenameClass(d, "Termin", "Werbung")); Assert.Contains("Termin", Labels(d)); // doppelte Namen werden abgelehnt
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Training: echter Fortschritt im Hintergrund, „Abbrechen“ lässt das alte Modell stehen, danach läuft es zu Ende")]
    public void Fortschritt_und_abbrechen()
    {
        var (w, _, d) = Offen("beispiel");
        try
        {
            T0829b.Click(w, "train-go-run"); var model = d.Text("model"); Assert.NotEmpty(model);
            MainWindow.TrainTestDelayMs = 250; w.ProgramRun(K, () => d.Set("folds", "5", "Kreuzprüfung"));
            T0829b.Click(w, "train-go-run");
            T0829b.Until(() => T0829b.Find<ProgressBar>(w, "train-progress") is { Value: > 0, IsIndeterminate: false }, "Fortschritt steigt");
            Assert.Matches(@"\d+ von \d+ Schritten", T0829b.Get<TextBlock>(w, "train-progress-text").Text!); Assert.True(w.TrainRunning);
            T0829b.Bild(w, "train-laeuft");
            T0829b.Click(w, "train-cancel"); T0829b.Until(() => !w.TrainRunning, "angehalten");
            Assert.StartsWith("Training abgebrochen", w.ProgramMessage(K)); Assert.Equal(model, d.Text("model"));
            MainWindow.TrainTestDelayMs = 1; T0829b.Click(w, "train-go-run"); T0829b.Until(() => !w.TrainRunning && w.ProgramMessage(K).StartsWith("✓"), "fertig");
            Assert.StartsWith("Kreuzprüfung mit 5 Durchgängen: im Schnitt ", T0829b.Get<TextBlock>(w, "train-cross").Text);
        }
        finally { MainWindow.TrainTestDelayMs = 0; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Training: Güte stimmt mit einer eigenen Nachrechnung überein; Fehler führen zum Beispiel; Einstellungen verlangen neues Training")]
    public void Guete_nachgerechnet()
    {
        var (w, root, d) = Offen("beispiel");
        try
        {
            d.Edit("falsch", x => { for (var i = 0; i < 10; i += 3) x["examples"]![i]!["label"] = "Werbung"; }); w.Show(K); // absichtlich falsche Beispiele, damit Fehler vorkommen
            T0829b.Click(w, "train-go-run");
            var ex = d.List("examples").Select(n => new TextClassifier.Example(n!["text"]!.ToString(), n["label"]!.ToString())).ToList();
            var (tr, te) = TextClassifier.Split(ex, 0.2, 42); var m = TextClassifier.Train(tr); var right = te.Count(e => m.Predict(e.Text).Label == e.Label);
            Assert.Equal($"Genauigkeit {(100.0 * right / te.Count).ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("de-DE"))} %", T0829b.Get<TextBlock>(w, "train-accuracy").Text);
            Assert.StartsWith($"{right} von {te.Count} zurückgehaltenen", T0829b.Get<TextBlock>(w, "train-accuracy-how").Text); Assert.True(right < te.Count, "Vorgabe: mindestens ein Fehler");
            var miss = T0829b.Get<StackPanel>(w, "train-mistakes").Children.OfType<Button>().First(); var idx = int.Parse(miss.Name!["train-mistake-".Length..]);
            Assert.NotEqual(ex[idx].Label, m.Predict(ex[idx].Text).Label);
            T0829b.Click(w, miss.Name!); T0829b.Until(() => T0829b.Find<TextBox>(w, "train-text-" + idx) is not null, "Beispiel offen"); T0829b.Press(w, PhysicalKey.Escape);
            T0829b.Until(() => T0829b.Find<TextBox>(w, "train-text-" + idx) is null, "Bearbeiten beendet");
            T0829b.Get<Expander>(w, "train-settings").IsExpanded = true; T0829b.Pump();
            T0829b.Type(w, "train-p-alpha", "0,1"); T0829b.Press(w, PhysicalKey.Enter);
            Assert.Contains("neu", T0829b.Get<TextBlock>(w, "train-stale").Text); Assert.StartsWith("⚠", T0829b.Get<TextBlock>(w, "train-state").Text);
            T0829b.Type(w, "train-p-share", "80"); T0829b.Press(w, PhysicalKey.Enter); Assert.Contains("zwischen 0 und 50", w.ProgramMessage(K)); Assert.Equal("20", d.Text("share"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Training: falsch erkannter Text wird mit einem Klick Beispiel der richtigen Kategorie und nach neuem Training erkannt")]
    public void Aus_fehler_lernen()
    {
        var (w, _, d) = Offen("beispiel");
        try
        {
            T0829b.Click(w, "train-go-run"); T0829b.Type(w, "train-probe", "Zebrastreifen Quietscheente");
            Assert.NotNull(T0829b.Find<TextBlock>(w, "train-probe-guess"));
            var target = T0829b.Get<TextBlock>(w, "train-probe-label").Text!.StartsWith("Termin") ? (2, "Werbung") : (1, "Termin");
            T0829b.Click(w, "train-fix-" + target.Item1);
            Assert.Equal(("Zebrastreifen Quietscheente", target.Item2), (d.List("examples")[^1]!["text"]!.ToString(), Labels(d)[^1]));
            d.Set("share", "0", "ohne Prüfung"); w.Show(K); T0829b.Click(w, "train-go-run");
            Assert.StartsWith(target.Item2 + " – ", T0829b.Get<TextBlock>(w, "train-probe-label").Text);
            Assert.NotNull(T0829b.Find<TextBlock>(w, "train-nocheck")); Assert.Null(T0829b.Find<TextBlock>(w, "train-accuracy")); // ohne Prüfung keine Zahl
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Training: Dokument aus der Zeit vor dem Umbau lädt unverändert, seine Prüfung gilt weiter; Speichern und Laden erhält leere Kategorien")]
    public void Altes_dokument()
    {
        var (w, root, d) = Offen("beispiel");
        try
        {
            // so sah ein trainiertes Dokument bisher aus: nur examples, share, seed, probe, model, trained
            T0829b.Click(w, "train-go-run");
            var alt = new JsonObject { ["examples"] = d.Data["examples"]!.DeepClone(), ["share"] = "20", ["seed"] = "42", ["probe"] = "", ["model"] = d.Text("model") };
            alt["trained"] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", ((JsonArray)alt["examples"]!).Select(e => e!["text"] + "\t" + e["label"])) + "|20|42")));
            d.Edit("alt", x => { foreach (var k in x.Select(p => p.Key).ToList()) x.Remove(k); foreach (var (k, v) in alt) x[k] = v?.DeepClone(); }); var stand = d.Data.ToJsonString();
            w.Show(K); T0829b.Pump();
            Assert.StartsWith("Genauigkeit", T0829b.Get<TextBlock>(w, "train-accuracy").Text); Assert.Equal("10 Beispiele", T0829b.Get<TextBlock>(w, "train-class-count-0").Text);
            Assert.Equal(stand, d.Data.ToJsonString()); // Ansehen ändert nichts
            w.ProgramRun(K, () => w.TrainAddClass(d)); T0829b.Pump(); var f = Path.Combine(root, "ki.tdoc"); d.Save(f);
            var neu = ProgramDocument.Load(f); Assert.Equal(["Rechnung", "Termin", "Werbung"], Classes(neu).Take(3)); Assert.Equal(4, Classes(neu).Length); Assert.Equal(30, neu.List("examples").Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829b Training: in jedem Stil und Design bedienbar – jedes Element hat einen Namen, Text mindestens 4,5 : 1 (Bilder zum Ansehen)")]
    [InlineData("style-trendo", "theme-dunkel")]
    [InlineData("style-trendo", "theme-hell")]
    [InlineData("style-windows", "theme-hell")]
    [InlineData("style-mac", "theme-hell")]
    [InlineData("style-linux", "theme-dunkel")]
    public void Stile(string stil, string design)
    {
        var (w0, _, _) = Ui.Open(); var w = w0;
        try
        {
            w = T0829b.Look(T0829b.Look(w0, stil), design); w.Width = 1600; w.Height = 1000; var n = stil[6..] + "-" + design[6..];
            w.ProgramBand = false; w.ProgramNew(K, "leer"); w.Show(K); T0829b.Get<Button>(w, "train-class-add"); T0829b.Bild(w, "train-leer-" + n); T0829b.Barrierefrei(w, "train-work", "leer");
            w.ProgramNew(K, "beispiel"); w.Show(K); T0829b.Click(w, "train-go-run"); T0829b.Type(w, "train-probe", "Die Rechnung ist fällig"); T0829b.Pump();
            Assert.StartsWith("Rechnung – ", T0829b.Get<TextBlock>(w, "train-probe-label").Text); T0829b.Bild(w, "train-voll-" + n); T0829b.Barrierefrei(w, "train-work", "trainiert");
            w.Width = 1180; w.Height = 760; w.Show(K); T0829b.Pump(); T0829b.Bild(w, "train-klein-" + n);
        }
        finally { try { w = T0829b.Look(T0829b.Look(w, "style-trendo"), "theme-dunkel"); } catch (InvalidOperationException) { } w.Close(); }
    }
}

/// <summary>T-0829b (STUDIO-MODELS-01): „KI-Modelle vergleichen“ als Arena. Die Antworten kommen von Ersatzquellen bzw. einem Ersatz-Ollama auf 127.0.0.1 – nie von echten Modellen.</summary>
public class T0829bArena_Ui
{
    const string K = "modelle-vergleichen-programm";

    /// <summary>Ersatzquelle, die Stück für Stück antwortet; <see cref="Gate"/> hält nach dem ersten Stück an.</summary>
    sealed class Ki(string name, params string[] models) : IStreamingKiBackend
    {
        public readonly ConcurrentQueue<IReadOnlyList<KiMessage>> Asked = []; public TaskCompletionSource? Gate; public bool Fail;
        public string Name => name; public string BaseUrl => "http://127.0.0.1:1";
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(models);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> m, CancellationToken ct = default) => ChatStreamAsync(model, m, _ => { }, ct);
        public async Task<string> ChatStreamAsync(string model, IReadOnlyList<KiMessage> m, Action<string> on, CancellationToken ct = default)
        {
            Asked.Enqueue(m); if (Fail) throw new HttpRequestException("abgerissen");
            on("Erster Teil "); if (Gate is { } g) await g.Task.WaitAsync(ct); on("und Schluss."); return "Erster Teil und Schluss. " + name.Length;
        }
    }

    static (MainWindow W, string Root, ProgramDocument D) Offen(Ki[] kis, string vorlage = "beispiel")
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.KiBackendsOverride = () => kis;
        w.ProgramNew(K, vorlage); var d = w.ProgramActive(K)!;
        if (vorlage != "leer") d.Edit("Quellen", x => x["sources"] = new JsonArray([.. kis.Select(k => (JsonNode)$"{k.Name}|{k.ModelsAsync().Result[0]}")]));
        w.Show(K); T0829b.Until(() => T0829b.Find<Border>(w, "models-main") is { Bounds.Width: > 0 }, "Seite angeordnet"); return (w, root, d);
    }
    static Ki[] Zwei() => [new("Alphaquelle", "alpha-modell"), new("Betaquelle", "beta-modell")];
    static void Frage(MainWindow w, string q) { T0829b.Type(w, "models-question", q); T0829b.Press(w, PhysicalKey.Enter); T0829b.Until(() => !w.ModelsAsking, "Antworten da"); }
    static JsonNode Runde(ProgramDocument d, int i) => d.List("rounds")[i]!;

    [AvaloniaFact(DisplayName = "T-0829b Vergleich: Modelle suchen und anhaken, Eingabetaste stellt die Frage, Umschalt+Eingabetaste macht eine Zeile, Antworten nebeneinander")]
    public void Frage_per_tastatur()
    {
        var (w, _, d) = Offen(Zwei(), "leer");
        try
        {
            Assert.NotEmpty(w.ProgramCatalogInspect(K).Item1); // Arbeitsfläche meldet sich auch leer
            T0829b.Type(w, "models-question", "Hallo?"); T0829b.Press(w, PhysicalKey.Enter); Assert.Contains("Modelle suchen", w.ProgramMessage(K)); Assert.Equal("Hallo?", d.Text("question"));
            T0829b.Click(w, "models-go-find"); T0829b.Until(() => w.ProgramMessage(K).StartsWith("2 Modelle"), "Modelle gefunden");
            T0829b.Click(w, "models-src-0"); T0829b.Click(w, "models-src-1"); Assert.Equal(2, d.List("sources").Count);
            var box = T0829b.Get<TextBox>(w, "models-question"); box.Focus(); box.CaretIndex = 99; T0829b.Press(w, PhysicalKey.Enter, RawInputModifiers.Shift); Assert.Contains("\n", T0829b.Get<TextBox>(w, "models-question").Text); Assert.False(w.ModelsAsking);
            Frage(w, "Was ist ein Igel?");
            Assert.Equal("", d.Text("question")); Assert.Equal("Was ist ein Igel?", Runde(d, 0)["q"]!.ToString());
            var a = T0829b.At(w, T0829b.Get<TextBlock>(w, "models-head-0-0")); var b = T0829b.At(w, T0829b.Get<TextBlock>(w, "models-head-0-1")); Assert.Equal(a.Y, b.Y, 1); Assert.True(b.X > a.X + 200);
            Assert.True(T0829b.Get<TextBox>(w, "models-question").IsFocused); // gleich weiterschreiben
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Vergleich: Antwort erscheint laufend; blind nennt während und nach dem Fragen nichts den Modellnamen – auch die KI-Anzeige nicht")]
    public void Laufend_und_blind()
    {
        var kis = Zwei(); foreach (var k in kis) k.Gate = new(); var (w, _, d) = Offen(kis);
        try
        {
            void Geheim(string wo) { foreach (var n in new[] { "alpha-modell", "beta-modell" }) Assert.False(T0829b.Seen(T0829b.Find<Panel>(w, "models-chat")!).Contains(n), n + " verraten: " + wo); Assert.DoesNotContain("-modell", T0829b.Find<StackPanel>(w, "ki-progress") is { IsVisible: true } p ? T0829b.Seen(p) : ""); Assert.DoesNotContain("modell", w.ProgramMessage(K)); }
            var vor = d.History.Count; T0829b.Click(w, "models-go-ask");
            T0829b.Until(() => T0829b.Find<TextBlock>(w, "models-live-0")?.Text?.StartsWith("Erster Teil") == true, "Erstes Stück zu sehen");
            Assert.Equal("Kommt als Nächstes dran.", T0829b.Get<TextBlock>(w, "models-live-1").Text); w.RefreshKiProgress(); Geheim("während");
            T0829b.Bild(w, "arena-laeuft");
            foreach (var k in kis) k.Gate!.SetResult(); T0829b.Until(() => !w.ModelsAsking, "fertig");
            Geheim("nachher"); Assert.Null(T0829b.Find<TextBlock>(w, "models-time-0-0")); // auch das Tempo steht erst nach der Stimme da
            Assert.Equal(vor + 1, d.History.Count); Assert.Equal(2, kis.Sum(k => k.Asked.Count));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Vergleich: Abbrechen übernimmt nichts, die Frage bleibt; Rückgängig ist solange gesperrt")]
    public void Abbrechen()
    {
        var kis = Zwei(); foreach (var k in kis) k.Gate = new(); var (w, _, d) = Offen(kis);
        try
        {
            var q = d.Text("question"); T0829b.Click(w, "models-go-ask"); T0829b.Until(() => T0829b.Find<Button>(w, "models-go-stop") is not null && kis.Sum(k => k.Asked.Count) == 1, "läuft");
            w.Find<Button>("prog-undo").Press(); T0829b.Pump(); Assert.Contains("Rückgängig ist gesperrt", w.ProgramMessage(K));
            T0829b.Click(w, "models-go-stop"); T0829b.Until(() => !w.ModelsAsking, "angehalten", 3000);
            Assert.StartsWith("Abgebrochen", w.ProgramMessage(K)); Assert.Empty(d.List("rounds")); Assert.Equal(q, T0829b.Get<TextBox>(w, "models-question").Text); Assert.Equal(1, kis.Sum(k => k.Asked.Count));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Vergleich: Abstimmen per Knopf und Alt+Ziffer löst die Namen auf; Verlauf, Rangliste und Export zeigen die Stimme; Rückgängig nimmt sie zurück")]
    public void Abstimmen_und_rangliste()
    {
        var (w, root, d) = Offen(Zwei());
        try
        {
            w.ProgramBand = false; w.Show(K); Frage(w, "Eins?"); T0829b.Click(w, "models-vote-b");
            var sieger = Runde(d, 0)["answers"]![(int)Runde(d, 0)["order"]![1]!]!["source"]!.ToString(); Assert.Equal((int)Runde(d, 0)["order"]![1]!, (int)Runde(d, 0)["vote"]!);
            Assert.Equal("Antwort B – " + sieger, T0829b.Get<TextBlock>(w, "models-head-0-1").Text); Assert.Equal("Besser: " + sieger, T0829b.Get<TextBlock>(w, "models-vote-0").Text); Assert.Null(T0829b.Find<Border>(w, "models-vote"));
            Assert.NotNull(T0829b.Find<TextBlock>(w, "models-time-0-0")); T0829b.Bild(w, "arena-aufgeloest");
            Frage(w, "Zwei?"); T0829b.Press(w, PhysicalKey.Digit0, RawInputModifiers.Alt); Assert.Equal(-1, (int)Runde(d, 1)["vote"]!);
            Frage(w, "Drei?"); T0829b.Press(w, PhysicalKey.Digit9, RawInputModifiers.Alt); Assert.Equal(-2, (int)Runde(d, 2)["vote"]!);
            var hist = T0829b.Seen(T0829b.Get<ListBox>(w, "models-history")); Assert.Contains("Gleich gut", hist); Assert.Contains("Beide schlecht", hist); Assert.Contains("Besser: " + sieger, hist);
            T0829b.Click(w, "models-view-rang"); var t = T0829b.Get<Grid>(w, "models-rank-table").Children.OfType<TextBlock>().Select(x => x.Text).ToList();
            Assert.Equal(["1", sieger], t.Skip(8).Take(2)); Assert.Equal(["2", "1", "1", "0"], t.Skip(11).Take(4)); Assert.NotNull(T0829b.Find<TextBlock>(w, "models-rank-early"));
            string Ex(string n) { var f = Path.Combine(root, n); return File.ReadAllText(MainWindow.Programs[K].Exports.Single(e => e.Name == n).Write(d, f)); }
            Assert.Contains("- Frage 1: Besser: " + sieger + " (blind)", Ex("md")); Assert.Contains("1;" + sieger, Ex("rang-csv"));
            T0829b.Click(w, "models-view-chat"); T0829b.Get<Button>(w, "models-new").Focus(); T0829b.Press(w, PhysicalKey.Z, RawInputModifiers.Control); Assert.Null(Runde(d, 2)["vote"]); Assert.NotNull(T0829b.Find<Border>(w, "models-vote"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Vergleich: Offen zeigt die Namen sofort in gewählter Reihenfolge, zählt aber nicht als Blindstimme; eine fehlende Antwort verhindert die Abstimmung")]
    public void Offen_und_ausfall()
    {
        var kis = Zwei(); var (w, _, d) = Offen(kis);
        try
        {
            T0829b.Click(w, "models-open"); Frage(w, "Eins?"); Assert.Equal("Antwort A – Alphaquelle · alpha-modell", T0829b.Get<TextBlock>(w, "models-head-0-0").Text);
            T0829b.Click(w, "models-vote-a"); w.ModelsShow("rang"); Assert.NotNull(T0829b.Find<Grid>(w, "models-rank-table"));
            T0829b.Click(w, "models-rank-blind"); Assert.NotNull(T0829b.Find<TextBlock>(w, "models-rank-empty")); w.ModelsShow("chat");
            kis[1].Fail = true; T0829b.Click(w, "models-blind"); Frage(w, "Zwei?"); Assert.Contains("1 von 2 Antworten", w.ProgramMessage(K)); Assert.Null(T0829b.Find<Border>(w, "models-vote"));
            w.ProgramRun(K, () => w.ModelsVote(d, 1, 0)); Assert.Contains("mindestens zwei", w.ProgramMessage(K));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Vergleich: Nachfrage gibt jeder KI nur ihren eigenen Verlauf und dieselbe Anweisung mit; die Stimme löst das ganze Gespräch auf")]
    public void Nachfrage()
    {
        var kis = Zwei(); var (w, _, d) = Offen(kis);
        try
        {
            d.Set("system", "Antworte wie ein Pirat.", "Anweisung"); Frage(w, "Eins?"); T0829b.Click(w, "models-follow"); Frage(w, "Und warum?");
            foreach (var k in kis)
            {
                Assert.All(k.Asked, m => Assert.Equal("Antworte wie ein Pirat.", m[0].Content)); // MV-09: gleiche Bedingungen für alle
                var zweite = k.Asked.Last(); Assert.Equal(["system", "user", "assistant", "user"], zweite.Select(m => m.Role)); Assert.Equal("Eins?", zweite[1].Content); Assert.EndsWith("Schluss. " + k.Name.Length, zweite[2].Content); Assert.Equal("Und warum?", zweite[3].Content);
            }
            Assert.True((bool)Runde(d, 1)["follow"]!); Assert.Equal(Runde(d, 0)["order"]!.ToJsonString(), Runde(d, 1)["order"]!.ToJsonString());
            Assert.Single(T0829b.Get<ListBox>(w, "models-history").Items); Assert.Equal("Antwort A", T0829b.Get<TextBlock>(w, "models-head-0-0").Text);
            T0829b.Click(w, "models-vote-a"); Assert.Contains(" – ", T0829b.Get<TextBlock>(w, "models-head-0-0").Text); Assert.True((bool)Runde(d, 0)["revealed"]!); Assert.Null(Runde(d, 0)["vote"]);
            T0829b.Click(w, "models-new"); Assert.NotNull(T0829b.Find<StackPanel>(w, "models-empty")); Frage(w, "Neu?"); Assert.Equal(2, kis[0].Asked.Last().Count); // neue Frage ohne alten Verlauf
            Assert.True(T0829b.Get<ListBox>(w, "models-history").Bounds.Height > 60, "Verlauf hat keine Höhe"); var verlauf = T0829b.Get<ListBox>(w, "models-history"); verlauf.ScrollIntoView(1); T0829b.Takt(w); T0829b.ClickAt(w, T0829b.At(w, verlauf.ContainerFromIndex(1)!)); T0829b.Until(() => T0829b.Find<StackPanel>(w, "models-round-0") is not null, "altes Gespräch offen");
            w.ProgramRun(K, () => w.ModelsDeleteChat(d)); Assert.Equal("Neu?", Runde(d, 0)["q"]!.ToString()); Assert.True(d.Undo()); Assert.Equal(3, d.List("rounds").Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Vergleich: Dokument aus der Zeit vor dem Umbau lädt unverändert – Sterne, Aufdecken und Tabelle arbeiten weiter")]
    public void Altes_dokument()
    {
        var (w, root, d) = Offen(Zwei());
        try
        {
            const string runde = """{"q":"Alt?","revealed":false,"answers":[{"source":"X · x1","text":"eins","sec":1.5,"ok":true},{"source":"Y · y1","text":"zwei","sec":2,"ok":true}],"order":[1,0],"stars":[0,0]}""";
            d.Edit("alt", x => { foreach (var k in x.Select(p => p.Key).ToList()) x.Remove(k); x["question"] = "Entwurf"; x["sources"] = new JsonArray("X|x1", "Y|y1"); x["rounds"] = new JsonArray(JsonNode.Parse(runde)); x["seed"] = "42"; x["system"] = ""; x["series"] = ""; x["batch"] = new JsonArray(); });
            var stand = d.Data.ToJsonString(); w.Show(K); T0829b.Pump(); Assert.Equal(stand, d.Data.ToJsonString()); Assert.Equal("Entwurf", T0829b.Get<TextBox>(w, "models-question").Text);
            w.Height = 1200; T0829b.Pump(); // T-0829e5: mit Knopfleiste und doppelt breiter Ersatzschrift braucht die Kopfzeile zwei Zeilen (vorher abgeschnitten); bei 1000 px blieb der Liste vorher schon nur 20 px
            T0829b.Click(w, "models-star-0-0-2"); T0829b.Click(w, "models-star-0-1-5"); var r = Runde(d, 0); Assert.Equal("[5,2]", r["stars"]!.ToJsonString()); Assert.Equal(["q", "revealed", "answers", "order", "stars"], r.AsObject().Select(p => p.Key)); // keine neuen Felder hineingeschrieben
            T0829b.Click(w, "models-reveal-0"); Assert.Equal("Antwort B – X · x1", T0829b.Get<TextBlock>(w, "models-head-0-1").Text);
            var f = Path.Combine(root, "v.tdoc"); d.Save(f); Assert.Equal(d.Data.ToJsonString(), ProgramDocument.Load(f).Data.ToJsonString());
            w.ModelsShow("rang"); Assert.Equal("X · x1", T0829b.Get<Grid>(w, "models-table").Children.OfType<TextBlock>().ElementAt(6).Text);
        }
        finally { w.Close(); }
    }

    /// <summary>Ersatz-Ollama auf 127.0.0.1: zwei Modelle mit je 8 GB, merkt sich, was geladen ist und was gefragt wurde.</summary>
    sealed class ErsatzOllama : IDisposable
    {
        readonly HttpListener _l = new(); public readonly string Adresse; public readonly ConcurrentQueue<(string Pfad, JsonNode? Body)> Log = []; readonly HashSet<string> _geladen = []; public int HoechstensGeladen;
        public ErsatzOllama()
        {
            var t = new TcpListener(IPAddress.Loopback, 0); t.Start(); var port = ((IPEndPoint)t.LocalEndpoint).Port; t.Stop(); Adresse = $"http://127.0.0.1:{port}"; _l.Prefixes.Add(Adresse + "/"); _l.Start();
            _ = Task.Run(async () => { while (_l.IsListening) { HttpListenerContext c; try { c = await _l.GetContextAsync(); } catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or InvalidOperationException) { return; } await Antwort(c); } });
        }
        async Task Antwort(HttpListenerContext c)
        {
            var body = c.Request.HasEntityBody ? JsonNode.Parse(await new StreamReader(c.Request.InputStream, Encoding.UTF8).ReadToEndAsync()) : null; var p = c.Request.Url!.AbsolutePath; Log.Enqueue((p, body)); string Liste(IEnumerable<string> n) => new JsonObject { ["models"] = new JsonArray([.. n.Select(x => (JsonNode)new JsonObject { ["name"] = x, ["size"] = 8L << 30 })]) }.ToJsonString();
            string o;
            switch (p)
            {
                case "/api/tags": o = Liste(["gross-a", "gross-b"]); break;
                case "/api/ps": o = Liste(_geladen); break;
                case "/api/generate": _geladen.Remove(body!["model"]!.ToString()); o = "{\"done\":true}"; break;
                case "/api/chat": _geladen.Add(body!["model"]!.ToString()); HoechstensGeladen = Math.Max(HoechstensGeladen, _geladen.Count); o = "{\"message\":{\"role\":\"assistant\",\"content\":\"Guten \"},\"done\":false}\n{\"message\":{\"role\":\"assistant\",\"content\":\"Tag\"},\"done\":true}\n"; break;
                default: o = "{\"version\":\"0\"}"; break;
            }
            var b = Encoding.UTF8.GetBytes(o); c.Response.ContentLength64 = b.Length; await c.Response.OutputStream.WriteAsync(b); c.Response.Close();
        }
        public void Dispose() => _l.Close();
    }

    [AvaloniaFact(DisplayName = "T-0829b Vergleich: zwei 8-GB-Modelle auf 12 GB Grafikspeicher laufen nacheinander – das erste wird vorher entladen; Temperatur und Länge gehen je Modell mit")]
    public void Grafikspeicher_und_regler()
    {
        using var srv = new ErsatzOllama(); var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000; w.KiBackendsOverride = () => [new OllamaBackend(srv.Adresse)]; w.VramOverride = () => 12;
        try
        {
            w.ProgramNew(K, "beispiel"); var d = w.ProgramActive(K)!; d.Edit("Quellen", x => x["sources"] = new JsonArray("Ollama|gross-a", "Ollama|gross-b")); w.Show(K);
            T0829b.Click(w, "models-view-einst"); T0829b.Type(w, "models-temp-0", "3"); T0829b.Press(w, PhysicalKey.Enter); Assert.Contains("zwischen 0 und 2", w.ProgramMessage(K));
            T0829b.Type(w, "models-temp-0", "0,3"); T0829b.Press(w, PhysicalKey.Enter); T0829b.Type(w, "models-len-0", "200"); T0829b.Press(w, PhysicalKey.Enter);
            T0829b.Click(w, "models-view-chat"); T0829b.Click(w, "models-go-ask"); T0829b.Until(() => !w.ModelsAsking && d.List("rounds").Count == 1, "Antworten da");
            Assert.All((JsonArray)Runde(d, 0)["answers"]!, a => Assert.Equal("Guten Tag", a!["text"]!.ToString())); Assert.Equal(1, srv.HoechstensGeladen);
            var chats = srv.Log.Where(l => l.Pfad == "/api/chat").Select(l => l.Body!).ToList(); var erstes = chats[0]["model"]!.ToString();
            var weg = Assert.Single(srv.Log, l => l.Pfad == "/api/generate").Body!; Assert.Equal((erstes, 0), (weg["model"]!.ToString(), (int)weg["keep_alive"]!));
            var a1 = chats.Single(c => c["model"]!.ToString() == "gross-a")["options"]!; Assert.Equal((0.3, 200), ((double)a1["temperature"]!, (int)a1["num_predict"]!)); var b1 = chats.Single(c => c["model"]!.ToString() == "gross-b")["options"]!.AsObject(); Assert.False(b1.ContainsKey("temperature") || b1.ContainsKey("num_predict"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b Vergleich: ein Bild geht nur an Bildmodelle auf diesem PC; andere sagen ehrlich, dass sie es nicht ansehen können")]
    public void Bild_zur_frage()
    {
        Ki[] kis = [new("Alphaquelle", "llava:7b"), new("Betaquelle", "textmodell")]; var (w, root, d) = Offen(kis);
        try
        {
            var png = Path.Combine(root, "bild.png"); File.WriteAllBytes(png, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="));
            w.PickOverride = _ => Task.FromResult<string[]?>([png]); T0829b.Click(w, "models-image"); T0829b.Until(() => w.ProgramMessage(K).StartsWith("Das Bild"), "Bild angehängt");
            Frage(w, "Was siehst du?"); Assert.Single(kis[0].Asked); Assert.Single(kis[0].Asked.First()[^1].Images!); Assert.Empty(kis[1].Asked);
            Assert.Contains("kann keine Bilder ansehen", Runde(d, 0)["answers"]![1]!["text"]!.ToString()); Assert.Equal("bild.png", Runde(d, 0)["image"]!.ToString()); Assert.DoesNotContain(root.Replace("\\", "\\\\"), d.Data.ToJsonString()); // nur der Name, kein Pfad
            Frage(w, "Und ohne?"); Assert.Null(kis[0].Asked.Last()[^1].Images); // gilt nur für eine Frage
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829b Vergleich: in jedem Stil und Design bedienbar – jedes Element hat einen Namen, Text mindestens 4,5 : 1 (Bilder zum Ansehen)")]
    [InlineData("style-trendo", "theme-dunkel")]
    [InlineData("style-trendo", "theme-hell")]
    [InlineData("style-windows", "theme-hell")]
    [InlineData("style-mac", "theme-hell")]
    [InlineData("style-linux", "theme-dunkel")]
    public void Stile(string stil, string design)
    {
        var (w0, _, _) = Ui.Open(); var w = w0;
        try
        {
            w = T0829b.Look(T0829b.Look(w0, stil), design); w.Width = 1600; w.Height = 1000; var n = stil[6..] + "-" + design[6..]; var kis = Zwei(); w.KiBackendsOverride = () => kis;
            w.ProgramBand = false; w.ProgramNew(K, "leer"); w.Show(K); T0829b.Get<Button>(w, "models-go-find"); T0829b.Bild(w, "arena-leer-" + n); T0829b.Barrierefrei(w, "models-workspace", "leer");
            T0829b.Click(w, "models-go-find"); T0829b.Until(() => w.ProgramMessage(K).StartsWith("2 Modelle"), "Modelle"); T0829b.Click(w, "models-src-0"); T0829b.Click(w, "models-src-1"); T0829b.Bild(w, "arena-modelle-" + n);
            Frage(w, "Wie schreibe ich der Hausverwaltung wegen einer kaputten Heizung?"); T0829b.Bild(w, "arena-voll-" + n); T0829b.Barrierefrei(w, "models-workspace", "Antworten"); T0829b.Click(w, "models-vote-a"); Frage(w, "Und kürzer?"); T0829b.Click(w, "models-vote-tie"); T0829b.Bild(w, "arena-stimme-" + n); T0829b.Barrierefrei(w, "models-workspace", "abgestimmt");
            foreach (var v in new[] { "rang", "reihe", "einst" }) { T0829b.Click(w, "models-view-" + v); T0829b.Bild(w, $"arena-{v}-{n}"); T0829b.Barrierefrei(w, "models-workspace", v); }
            T0829b.Click(w, "models-view-chat"); w.Width = 1000; w.Height = 720; w.Show(K); T0829b.Pump(); T0829b.Get<TextBox>(w, "models-question"); T0829b.Bild(w, "arena-klein-" + n);
        }
        finally { try { w = T0829b.Look(T0829b.Look(w, "style-trendo"), "theme-dunkel"); } catch (InvalidOperationException) { } w.Close(); }
    }
}
