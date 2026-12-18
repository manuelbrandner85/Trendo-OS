using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0830d (W1): Beim Tippen stehen kurz Werte im Feld, die allein keinen Sinn ergeben („7“ auf dem Weg zu „75“). Die Seite muss damit zurechtkommen und einen Hinweis zeigen, statt mit einem Fehler zu enden.</summary>
public class T0830dZwischenwert_Ui(ITestOutputHelper log)
{
    static void Sichern(MainWindow w) { w.ProgramAutosaveAll(); Settle(); }
    static TextBox? Feld(MainWindow w, string name) => (w.ActivePageRoot ?? w).GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == name && t.IsEffectivelyVisible);
    static bool Kaputt(MainWindow w) => w.GetVisualDescendants().OfType<Border>().Any(b => b.Name == "error-page");

    [AvaloniaFact(DisplayName = "T-0830d (W1) Kleidung & Produkte: Stoffbreite 7 auf dem Weg zu 75 gibt einen Hinweis, die Seite bleibt, 75 kommt an")]
    public void Stoffbreite()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; w.AutoSaveDocs = true; const string key = "mode-programm";
        try
        {
            var d = w.ProgramNew(key, "tshirt"); d.Save(Path.Combine(root, "m.tdoc")); w.Show(key); Settle(); var t = Feld(w, "mode-p-fabricWidth")!; t.Focus(); t.SelectAll(); w.KeyTextInput("7"); Settle(); Sichern(w);
            Assert.False(Kaputt(w)); Assert.Contains(w.GetVisualDescendants().OfType<TextBlock>(), x => x.Text?.Contains("breiter als der Stoff", StringComparison.Ordinal) == true); Assert.Equal("mode-p-fabricWidth", (w.FocusManager?.GetFocusedElement() as TextBox)?.Name);
            w.KeyTextInput("5"); Settle(); w.FocusManager?.Focus(null); Settle(); Assert.Equal(75, d.Number("fabricWidth")); Assert.DoesNotContain(w.GetVisualDescendants().OfType<TextBlock>(), x => x.Text?.Contains("breiter als der Stoff", StringComparison.Ordinal) == true);
        }
        finally { w.Close(); }
    }

    const int Teile = 10;
    [AvaloniaTheory(DisplayName = "T-0830d (W1) Alle Programme: keine Seite endet mit einem Fehler, wenn ein Feld kurz leer, 0, negativ, winzig oder riesig ist")]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)] [InlineData(8)] [InlineData(9)]
    public void Programme(int teil)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; w.ProgramSetLevel(UserLevel.Profi); w.AutoSaveDocs = true; var fehler = new List<string>(); var geprueft = 0; var hinweise = new HashSet<string>();
        try
        {
            foreach (var (key, spec) in MainWindow.Programs.OrderBy(p => p.Key, StringComparer.Ordinal).Where((_, i) => i % Teile == teil).ToList())
            {
                var vorlage = (spec.Templates.FirstOrDefault(t => t.Id == "beispiel") ?? spec.Templates.FirstOrDefault(t => t.Id != "leer") ?? spec.Templates.FirstOrDefault())?.Id; if (vorlage is null) continue; string? basis = null; var nr = 0;
                ProgramDocument? Frisch()
                {
                    if (basis is not null && w.ProgramDocs(key) is [{ } da]) { da.ReplaceData(basis); w.Show(key); Settle(); return da; } // dasselbe Dokument auf Anfang: spart je Feld das Anlegen und Zeichnen
                    while (w.ProgramDocs(key).Count > 0) w.ProgramClose(key, 0); ProgramDocument d; try { d = w.ProgramNew(key, vorlage); } catch (Exception e) when (e is InvalidOperationException or IOException) { return null; }
                    if (basis is null) basis = d.Data.ToJsonString(); else d.ReplaceData(basis); Directory.CreateDirectory(Path.Combine(root, "c", key)); d.Save(Path.Combine(root, "c", key, $"d{nr++}.tdoc")); w.Show(key); Settle(); w.CaptureRenderedFrame(); return d;
                }
                if (Frisch() is null) continue;
                var felder = (w.ActivePageRoot ?? w).GetVisualDescendants().OfType<TextBox>().Where(t => t is { Name.Length: > 0, IsReadOnly: false, IsEffectivelyEnabled: true, IsEffectivelyVisible: true, PasswordChar: '\0' } && t.Bounds.Width > 0 && !new[] { "start-", "task", "search", "ki-", "dock-", "prog-", "claude-", "auftrag-", "desk-" }.Any(h => t.Name!.StartsWith(h, StringComparison.Ordinal))).GroupBy(t => t.Name!).Where(g => g.Count() == 1)
                    .Select(g => (Name: g.Key, Zahl: double.TryParse((g.First().Text ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out _))).ToList();
                foreach (var (name, zahl) in felder) foreach (var wert in zahl ? new[] { "", "0", "-1", "0,01", "1", "99999999" } : [""])
                    try
                    {
                        if (Frisch() is not { } d || Feld(w, name) is not { } t) break; t.BringIntoView(); Settle(); t.Focus(); Settle(); if (!t.IsFocused) break; t.SelectAll();
                        if (wert == "") { w.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None); w.KeyReleaseQwerty(PhysicalKey.Delete, RawInputModifiers.None); } else w.KeyTextInput(wert);
                        Settle(); geprueft++; void Pruefen(string wann) { w.CaptureRenderedFrame(); if (Kaputt(w)) fehler.Add($"{key} · {name} = „{wert}“ {wann}: {Grund(root)}"); foreach (var h in w.GetVisualDescendants().OfType<TextBlock>().Where(x => x.Name == "prog-teil-hinweis")) hinweise.Add($"{key} · {name} = „{wert}“: {h.Text}"); }
                        Sichern(w); Pruefen("nach dem Sichern"); w.FocusManager?.Focus(null); Settle(); Pruefen("nach dem Verlassen");
                    }
                    catch (Exception e) when (e is not OutOfMemoryException) { fehler.Add($"{key} · {name} = „{wert}“: {e.GetType().Name} {e.Message.Split('\n')[0]}"); }
                while (w.ProgramDocs(key).Count > 0) w.ProgramClose(key, 0); foreach (var a in w.Windows.Stack.ToList()) w.CloseWindow(a.Id);
            }
        }
        finally { w.Close(); }
        log.WriteLine($"{geprueft} Werte geprüft\n" + string.Join("\n", hinweise)); Assert.True(geprueft > 8, $"nur {geprueft} geprüft"); Assert.True(fehler.Count == 0, $"{fehler.Count} von {geprueft}:\n" + string.Join("\n", fehler));
    }
    /// <summary>Die ersten Zeilen des Fehlerberichts, den die Seite geschrieben hat.</summary>
    static string Grund(string root) => Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Where(f => Path.GetFileName(f).Contains("crash", StringComparison.OrdinalIgnoreCase) || f.Contains("absturz", StringComparison.OrdinalIgnoreCase)).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault() is { } f ? string.Join(" | ", File.ReadLines(f).Where(z => z.Trim().Length > 0).Take(9)) : "";
}
