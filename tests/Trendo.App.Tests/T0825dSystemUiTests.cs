using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Sichern;
using Xunit;
using Path = System.IO.Path;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0825d: Exportieren ersetzt nichts, gemessen am echten Knopf.</summary>
[Collection("Claude")]
public class T0825dSystem_Ui
{
    static async Task Until(Func<bool> f, Func<string> sonst) { for (var i = 0; i < 3000 && !f(); i++) { Settle(); await Task.Delay(5); } Assert.True(f(), sonst()); }

    [AvaloniaFact(DisplayName = "T-0825d 1: Zwei Hintergrund-Exporte gleichzeitig treffen nie denselben Namen; die Meldung nennt die geschriebene Datei; ein abgebrochener Export hinterlässt nichts und hängt nicht in „Wird exportiert“")]
    public async Task Hintergrund_exporte()
    {
        var (w, _, _) = Ui.Open(); const string K = "test-export-0825d"; var tore = new List<TaskCompletionSource<string>>(); var spec = MainWindow.Programs["quiz-programm"];
        var x = new ProgramExport("spaet", "Spät", ".txt", (_, f) => f) { WriteAsync = async (_, f) => { var t = new TaskCompletionSource<string>(); tore.Add(t); File.WriteAllText(f, "halb"); File.WriteAllText(f, await t.Task); return f; } };
        spec.Exports.Insert(0, x);
        try
        {
            const string Q = "quiz-programm"; w.Show(Q); var d = w.ProgramNew(Q, "leer"); d.Title = K; w.Show(Q); Settle();
            var erste = w.ProgramExportTarget(spec, d, x); var zweite = Path.ChangeExtension(erste, null) + " (2).txt"; var dir = Path.GetDirectoryName(erste)!;
            Klick(); Assert.StartsWith($"Wird exportiert: {K}.txt", w.ProgramMessage(Q)); Klick(); Assert.StartsWith($"Wird exportiert: {K} (2).txt", w.ProgramMessage(Q)); Assert.False(File.Exists(erste) || File.Exists(zweite));
            tore[1].SetResult("zwei"); await Until(() => File.Exists(zweite), () => w.ProgramMessage(Q)); Assert.Equal("Exportiert: " + zweite, w.ProgramMessage(Q)); tore[0].SetResult("eins"); await Until(() => File.Exists(erste), () => w.ProgramMessage(Q)); Assert.Equal("Exportiert: " + erste, w.ProgramMessage(Q));
            Assert.Equal("eins", File.ReadAllText(erste)); Assert.Equal("zwei", File.ReadAllText(zweite));
            Klick(); tore[2].SetCanceled(TestContext.Current.CancellationToken); await Until(() => w.ProgramMessage(Q).StartsWith("Export abgebrochen", StringComparison.Ordinal), () => w.ProgramMessage(Q)); Assert.Equal(2, Directory.GetFileSystemEntries(dir, "*" + K + "*").Length); Assert.Empty(Directory.GetDirectories(dir, ExportAblage.Vorsilbe + "*"));
            void Klick() { w.Show(Q); Settle(); w.Find<Button>("prog-export-spaet").Press(); Settle(); }
        }
        finally { spec.Exports.Remove(x); w.Close(); }
    }

    static string Daten() => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0825d-ui-" + Guid.NewGuid().ToString("N")[..10])).FullName;
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); Assert.True(b.IsEffectivelyEnabled, name + " ist gesperrt"); RealClick(w, b); Settle(); }

    [AvaloniaFact(DisplayName = "T-0825d 2 (UI, Claude): verschobene Datei steht im Plan als „von … nach …“; nach dem Ja nur verschoben; „Verschieben zurücknehmen“ (fs-um-yes): Karte nennt die Wirkung, Nein und KI-Ja ändern nichts, die Person selbst bringt die Datei an den alten Ort")]
    public async Task Verschieben_platte()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; var dir = Daten(); var korb = new OrdnerPapierkorb(Path.Combine(dir, "korb")); MainWindow.PapierkorbOverride = korb; const string K = MainWindow.AbgleichKey;
        try
        {
            var l = Directory.CreateDirectory(Path.Combine(dir, "Links")).FullName; var r = Directory.CreateDirectory(Path.Combine(dir, "Rechts")).FullName; File.WriteAllText(Path.Combine(l, "Neu.txt"), "inhalt"); File.WriteAllText(Path.Combine(r, "Alt.txt"), "inhalt");
            var d = w.ProgramNew(K, "leer"); w.FsSetzeOrdner(d, true, l); w.FsSetzeOrdner(d, false, r); w.FsVergleichen(d); await Until(() => w.FsLauf is { IsCompleted: true } && w.FsPlan(d) is not null, () => w.ProgramMessage(K));
            w.FsFragen(d); w.Show(K); Settle(); Assert.Contains("rechts verschieben: von „Alt.txt“ nach „Neu.txt“", w.Find<TextBlock>("fs-plan-liste").Text); Assert.NotNull(w.Find<CheckBox>("fs-zeige-verschoben"));
            Tap(w, "fs-run-yes"); await Until(() => w.FsLauf is { IsCompleted: true } && w.FsPlan(d) is null, () => w.ProgramMessage(K)); Settle();
            Assert.Contains("1 verschoben", w.ProgramMessage(K)); Assert.True(File.Exists(Path.Combine(r, "Neu.txt")) && !File.Exists(Path.Combine(r, "Alt.txt"))); Assert.Empty(korb.Weggeworfen);
            Tap(w, "fs-um-zurueck"); Assert.Contains("von „Neu.txt“ zurück nach „Alt.txt“", w.Find<TextBlock>("fs-um-liste").Text);
            var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "bruecke")); await PlatteE2E.Nein(w, m, "fs-um-yes", "wieder an ihren alten Ort bringen", l, r);
            var vorher = PlatteE2E.Snap(l, r); var a = await PlatteE2E.Klick(w, m, "fs-um-yes", ja: true); Assert.Equal(vorher, PlatteE2E.Snap(l, r)); Assert.Contains(MainWindow.NurPersonSelbst, w.ProgramMessage(K) + a.Text);
            w.Show(K); Settle(); Tap(w, "fs-um-yes"); await Until(() => w.FsLauf is { IsCompleted: true }, () => w.ProgramMessage(K)); Settle(); Assert.True(File.Exists(Path.Combine(r, "Alt.txt")) && !File.Exists(Path.Combine(r, "Neu.txt")), w.ProgramMessage(K)); Assert.DoesNotContain(w.GetLogicalDescendants().OfType<Button>(), b => b.Name == "fs-um-zurueck");
        }
        finally { PlatteE2E.End(); MainWindow.PapierkorbOverride = null; w.Close(); Directory.Delete(dir, true); }
    }

    [AvaloniaFact(DisplayName = "T-0825d 3 (UI): „Nur Geändertes neu speichern“ ist aus, bis die Person den Haken setzt; der zweite Stand schreibt nichts neu und ist vollständig; „alles lesen und prüfen“ gilt genau einmal und findet eine Änderung mit gleicher Zeit und Größe")]
    public async Task Sicherung_haken()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1200; var dir = Daten(); const string K = MainWindow.SicherungKey;
        try
        {
            var q = Directory.CreateDirectory(Path.Combine(dir, "Quelle")).FullName; var ziel = Directory.CreateDirectory(Path.Combine(dir, "Ziel")).FullName; var datei = Path.Combine(q, "Brief.txt"); File.WriteAllText(datei, "alt");
            var d = w.ProgramNew(K, "leer"); w.SbQuelleDazu(d, q); w.SbSetzeZiel(d, ziel); w.Show(K); Settle();
            Assert.False(w.Find<CheckBox>("sb-geaendert").IsChecked); Assert.DoesNotContain(w.ActivePageRoot!.GetLogicalDescendants().OfType<CheckBox>(), c => c.Name == "sb-alles");
            w.Find<CheckBox>("sb-geaendert").IsChecked = true; Settle(); Assert.True(MainWindow.SbAktiv(d)!.NurGeaendert);
            await Sichern(1); await Sichern(2); Assert.Contains("davon 0 Byte neu geschrieben", w.ProgramMessage(K));
            var zeit = File.GetLastWriteTimeUtc(datei); File.WriteAllText(datei, "neu"); File.SetLastWriteTimeUtc(datei, zeit);
            w.Show(K); Settle(); w.Find<CheckBox>("sb-alles").IsChecked = true; Settle(); await Sichern(3); Assert.DoesNotContain("davon 0 Byte neu geschrieben", w.ProgramMessage(K));
            w.Show(K); Settle(); Assert.False(w.Find<CheckBox>("sb-alles").IsChecked);
            async Task Sichern(int n) { if (n > 1) await Task.Delay(1100); /* ein Stand je Sekunde */ w.SbSichern(d); await Until(() => Sicherung.Staende(MainWindow.SbAktiv(d)!).Count == n && w.ProgramMessage(K).Contains("neu geschrieben", StringComparison.Ordinal), () => w.ProgramMessage(K)); Settle(); }
        }
        finally { w.Close(); Directory.Delete(dir, true); }
    }

    [AvaloniaTheory(DisplayName = "T-0825d 4: lange Meldung nutzt den freien Platz des Programmkopfs – neben den Menüs, wenn die Dokumentzeile voll ist; nichts ragt hinaus, der Kopf wird nicht höher; voller Text beim Zeigen und per Tabulator, Esc schließt")]
    [InlineData(1600, 1000)]
    [InlineData(1100, 700)]
    public void Meldung_breit(int breite, int hoehe)
    {
        var (w, _, _) = Ui.Open(); w.Width = breite; w.Height = hoehe; w.ProgramBand = false; const string K = MainWindow.AbgleichKey;
        try
        {
            var meldung = "Abgleich fertig: 12 kopiert, 3 verschoben, 2 in den Papierkorb gelegt, 1 übersprungen, weil die Datei gerade offen ist.";
            for (var i = 0; i < 3; i++) w.ProgramNew(K, "leer").Title = "Bilder und Briefe vom Sommer " + i;
            w.ProgramSetLevel(UserLevel.Profi); Zeige(""); if (w.Windows.Active is { Maximized: false } win) { w.Windows.ToggleMaximize(win.Id); Zeige(""); }
            var band = Band(); var ohne = band.Bounds.Height; var knoepfe = Lage(band);
            Zeige(meldung); band = Band(); var note = band.GetVisualDescendants().OfType<SelectableTextBlock>().Single(t => t.Name == "prog-msg");
            Assert.Equal("prog-head-top", note.Parent?.Name); Assert.True(note.Bounds.Width >= 300, $"nur {note.Bounds.Width:0} px"); Assert.Equal(TextTrimming.CharacterEllipsis, note.TextTrimming);
            Assert.True(band.Bounds.Height <= ohne + 1, $"Kopf {ohne:0} → {band.Bounds.Height:0}"); Assert.Equal(knoepfe, Lage(band));
            var r = note.TranslatePoint(new Avalonia.Point(note.Bounds.Width, 0), band)!.Value; Assert.True(r.X <= band.Bounds.Width + 0.5, $"ragt hinaus: {r.X:0} > {band.Bounds.Width:0}");
            Assert.Equal(meldung, ((TextBlock)ToolTip.GetTip(note)!).Text); Assert.Equal(meldung, Avalonia.Automation.AutomationProperties.GetName(note));
            Assert.True(note.Focus(Avalonia.Input.NavigationMethod.Tab)); Settle(); Assert.True(ToolTip.GetIsOpen(note));
            w.KeyPressQwerty(Avalonia.Input.PhysicalKey.Escape, Avalonia.Input.RawInputModifiers.None); Settle(); Assert.False(ToolTip.GetIsOpen(note));
        }
        finally { w.Close(); }
        void Zeige(string m) { ((Dictionary<string, string>)typeof(MainWindow).GetField("_progMsg", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(w)!)[K] = m; w.Show(K); Settle(); w.UpdateLayout(); Settle(); w.UpdateLayout(); Settle(); }
        Border Band() => w.ActivePageRoot!.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "prog-band");
        static string Lage(Border band) => string.Join(" ", band.GetVisualDescendants().OfType<Control>().Where(c => c is Button or MenuItem or TextBox && c.IsEffectivelyVisible).Select(c => $"{c.Name}:{c.TranslatePoint(default, band)!.Value.X:0}/{c.Bounds.Width:0}"));
    }
}
