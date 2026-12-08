using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Trendo.Core.Programs;
using Trendo.Core;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0824i: kleine Reste aus 0.9.140 in der Oberfläche – Gradtage erst nach Rückfrage ersetzen, letzte Sekunde im Sketch.</summary>
[Collection("Claude")]
public class T0824iReste_Ui
{
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }
    static ProgramDocument Open(MainWindow w, string key, string tpl) { w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Erweitert); w.Show(key); var d = w.ProgramNew(key, tpl); w.Show(key); Settle(); return d; }
    static bool Steht(string root, string was) => Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Any(f => { try { using var s = new StreamReader(new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)); return s.ReadToEnd().Contains(was); } catch (IOException) { return false; } });

    [AvaloniaTheory(DisplayName = "T-0824i Gradtage: Vorhandene Jahre stehen mit altem und neuem Wert da; „Behalten“ ändert nichts, „Ersetzen“ ist ein Rückgängig-Schritt; die KI darf nicht antworten")]
    [InlineData("beispiel"), InlineData("leer")]
    public void Gradtage_fragen(string vorlage)
    {
        var (w, _, root) = Ui.Open(); var feld = typeof(MainWindow).GetField("_kiActing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        try
        {
            var d = Open(w, MainWindow.HeizungKey, vorlage); var csv = Path.Combine(root, "g.csv"); File.WriteAllText(csv, "Jahr;Gradtage\n2001;3000\n"); w.HzImport(d, csv); double Wert() => MainWindow.HzBuchVon(d).Gradtage.Single(g => g.Jahr == 2001).Wert; Assert.Equal(3000, Wert());
            void Nochmal() { File.WriteAllText(csv, "Jahr;Gradtage\n2001;3111\n"); w.HzImport(d, csv); w.Show(MainWindow.HeizungKey); Settle(); }
            Nochmal(); Assert.Equal(3000, Wert()); Assert.Contains("2001", w.ProgramMessage(MainWindow.HeizungKey)); Assert.Contains(w.GetLogicalTexts(), x => x.Contains("2001: 3.000 → 3.111")); Tap(w, "hz-ersetzen-nein"); Assert.Equal(3000, Wert()); Assert.DoesNotContain(w.GetLogicalTexts(), x => x.Contains("→ 3.111"));
            Nochmal(); feld.SetValue(w, 1); w.HzGradtageErsetzen(d, true); Assert.Equal(3000, Wert()); feld.SetValue(w, 0); var n = d.History.Count; w.Show(MainWindow.HeizungKey); Settle(); Tap(w, "hz-ersetzen-ja"); Assert.Equal(3111, Wert()); Assert.Equal(n + 1, d.History.Count);
        }
        finally { feld.SetValue(w, 0); w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0824i Sketch: Tippen und sofort schließen (Reiter, Fenster) oder den Reiter wechseln verliert nichts; Zugangsdaten landen in keiner Datei")]
    [InlineData("reiter"), InlineData("fenster"), InlineData("wechsel")]
    public void Letzte_sekunde(string weg)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, MainWindow.McuKey, "esp32"); Tap(w, "prog-cmd-mc-v-code"); w.Find<AvaloniaEdit.TextEditor>("mc-editor").Document.Text = "// letzte Sekunde 824\nchar pass[] = \"geheim123\";\n"; Assert.DoesNotContain("Sekunde 824", d.Data.ToJsonString());
            if (weg == "wechsel") { w.ProgramNew(MainWindow.McuKey, "beispiel"); w.McSetMode(w.ProgramActive(MainWindow.McuKey)!, 1); w.Show(MainWindow.McuKey); Settle(); Assert.Contains("Sekunde 824", d.Data.ToJsonString()); Assert.DoesNotContain("geheim123", d.Data.ToJsonString()); return; }
            if (weg == "reiter") { w.Find<AvaloniaEdit.TextEditor>("mc-editor").TextArea.Focus(); Settle(); Taste(w); Assert.DoesNotContain(d, w.ProgramDocs(MainWindow.McuKey)); } else w.Close();
            Assert.True(Steht(root, "Sekunde 824"), "Der Sketch fehlt in Datei und Sicherung."); Assert.False(Steht(root, "geheim123"));
        }
        finally { if (weg != "fenster") w.Close(); }
    }
    static void Taste(MainWindow w) { Avalonia.Headless.HeadlessWindowExtensions.KeyPressQwerty(w, Avalonia.Input.PhysicalKey.W, Avalonia.Input.RawInputModifiers.Control); Settle(); }
}
