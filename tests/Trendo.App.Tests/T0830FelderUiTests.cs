using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0830 (3): Felder, die erst mit Doppelklick, F2 oder beim Tippen in einer Fläche erscheinen (Zelle, Folie, Messreihe, Baustein), verlieren bei Strg+S und beim Schließen nichts.</summary>
public class T0830Felder_Ui
{
    static void Taste(MainWindow w, PhysicalKey k, RawInputModifiers m = RawInputModifiers.Control) { w.KeyPressQwerty(k, m); w.KeyReleaseQwerty(k, m); Settle(); }
    static T V<T>(MainWindow w, string name) where T : Control => w.GetVisualDescendants().OfType<T>().First(c => c.Name == name && c.IsEffectivelyVisible);

    [AvaloniaTheory(DisplayName = "T-0830 (3) Tabelle: eine Zelle, in der noch der Cursor steht, ist mit Strg+S in der Datei und nach dem Schließen des Fensters in der Mappe")]
    [InlineData(false)] [InlineData(true)]
    public void Tabelle(bool schliessen)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.SheetNew(); var f = Path.Combine(root, "mappe.xlsx"); Assert.True(w.SheetSaveAs(f)); w.Show("tabelle"); Settle(); w.SheetSelect("B2"); w.SheetGrid!.Focus(); Settle(); foreach (var c in "4711") { w.KeyTextInput(c.ToString()); Settle(); }
            if (schliessen) { w.CloseWindow(w.Windows.Stack.First().Id); Settle(); Assert.Equal("4711", w.SheetDisplay("B2")); return; }
            Taste(w, PhysicalKey.S); Assert.False(w.SheetDirty); Assert.Equal("4711", w.SheetDisplay("B2")); w.SheetOpen(f); Assert.Equal("4711", w.SheetDisplay("B2"));
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0830 (3) Präsentation: ein Text, in dem noch der Cursor steht, ist mit Strg+S in der Datei und nach dem Schließen des Fensters auf der Folie")]
    [InlineData(false)] [InlineData(true)]
    public void Praesentation(bool schliessen)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000; string Titel() => string.Join("|", w.Deck.Slides[0].Shapes.Select(s => s.Text));
        try
        {
            w.DeckNew(); var f = Path.Combine(root, "folien.pptx"); Assert.True(w.DeckSaveAs(f)); w.Show("praesentation"); Settle(); w.CaptureRenderedFrame(); w.DeckSelect(0); w.DeckCanvas!.Focus(); Settle(); Taste(w, PhysicalKey.F2, RawInputModifiers.None);
            var feld = Assert.IsType<TextBox>(w.FocusManager?.GetFocusedElement()); feld.SelectAll(); w.KeyTextInput("Getippt 0830"); Settle();
            if (schliessen) { w.CloseWindow(w.Windows.Stack.First().Id); Settle(); Assert.Contains("Getippt 0830", Titel()); return; }
            Taste(w, PhysicalKey.S); Assert.False(w.DeckDirty); w.DeckOpen(f); Assert.Contains("Getippt 0830", Titel());
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0830 (3) Messreihe: ein Wert, in dem noch der Cursor steht, geht bei Strg+S, Autosichern und Strg+W nicht verloren")]
    [InlineData("speichern")] [InlineData("autosichern")] [InlineData("schliessen")]
    public void Messreihe(string weg)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000; w.AutoSaveDocs = true;
        try
        {
            var key = MainWindow.StudioPages["SPEC-05"]; var d = w.ProgramNew(key, "leer"); var f = Path.Combine(root, "messung.tdoc"); d.Save(f); w.Show(key); Settle(); var g = V<MeasureGrid>(w, "ms-grid"); g.Focus(); Settle(); foreach (var c in "4711") { w.KeyTextInput(c.ToString()); Settle(); }
            if (weg == "speichern") Taste(w, PhysicalKey.S); else if (weg == "autosichern") w.ProgramAutosaveAll(); else { Taste(w, PhysicalKey.W); Assert.Empty(w.ProgramDocs(key)); }
            Assert.Contains("4711", ProgramDocument.Load(f).Data.ToJsonString());
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0830 (3) Tagesplaner: der Name im Block, in dem noch der Cursor steht, geht bei Strg+S, Autosichern und Strg+W nicht verloren")]
    [InlineData("speichern")] [InlineData("autosichern")] [InlineData("schliessen")]
    public void Tagesleiste(string weg)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000; w.AutoSaveDocs = true; MainWindow.DayNowOverride = () => new DateTime(2026, 11, 16, 7, 0, 0);
        try
        {
            const string key = "tagesplaner-programm"; var d = w.ProgramNew(key, "leer"); var f = Path.Combine(root, "tag.tdoc"); d.Save(f); w.Show(key); Settle(); V<Button>(w, "prog-first-step").Press(); Settle();
            var t = V<TextBox>(w, "dp-blk-edit"); Settle(); Assert.True(t.IsFocused); t.SelectAll(); w.KeyTextInput("Getippt 0830"); Settle();
            if (weg == "speichern") Taste(w, PhysicalKey.S); else if (weg == "autosichern") w.ProgramAutosaveAll(); else { Taste(w, PhysicalKey.W); Assert.Empty(w.ProgramDocs(key)); }
            Assert.Contains("Getippt 0830", ProgramDocument.Load(f).Data.ToJsonString());
        }
        finally { MainWindow.DayNowOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830 (3) Autosichern mitten im Wort nimmt den Cursor nicht weg: danach geht das Tippen im selben Feld weiter")]
    public void Weitertippen()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000; w.AutoSaveDocs = true;
        try
        {
            const string key = MainWindow.FlyKey; var d = w.ProgramNew(key, "beispiel"); d.Save(Path.Combine(root, "flyer.tdoc")); w.Show(key); Settle(); var t = V<TextBox>(w, "fly-beschnitt"); t.BringIntoView(); Settle(); t.Focus(); t.SelectAll(); w.KeyTextInput("4"); Settle();
            w.ProgramAutosaveAll(); Settle(); Assert.Equal(4, Trendo.Core.Business.Gestalten.DruckKit.Beschnitt(ProgramDocument.Load(d.Path!).Data)); w.KeyTextInput(",5"); Settle(); Assert.Equal("4,5", V<TextBox>(w, "fly-beschnitt").Text); Taste(w, PhysicalKey.S); Assert.Equal(4.5, Trendo.Core.Business.Gestalten.DruckKit.Beschnitt(ProgramDocument.Load(d.Path!).Data));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830 (4) Flyer „Beschnitt“: Ungültiges wird beim Namen gemeldet und bleibt stehen; der alte Wert bleibt im Dokument")]
    public void Beschnitt()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            const string key = MainWindow.FlyKey; var d = w.ProgramNew(key, "beispiel"); w.Show(key); Settle(); var alt = d.Data.ToJsonString(); var t = V<TextBox>(w, "fly-beschnitt"); t.BringIntoView(); Settle();
            foreach (var falsch in new[] { "drei", "-2", "" }) { t = V<TextBox>(w, "fly-beschnitt"); t.Focus(); t.SelectAll(); if (falsch.Length > 0) w.KeyTextInput(falsch); else t.Text = ""; Settle(); Taste(w, PhysicalKey.Enter, RawInputModifiers.None); Assert.Contains("Beschnitt", w.ProgramMessage(key)); Assert.NotNull(w.ProgramError(key)); Assert.Equal(falsch, V<TextBox>(w, "fly-beschnitt").Text ?? ""); Assert.Equal(alt, d.Data.ToJsonString()); }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830 (4) Strg+S mit einer ungültigen Angabe in einem anderen Feld: der Cursor steht danach im Feld mit dem Fehler")]
    public void Cursor()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            const string key = MainWindow.BookingKey; w.ProgramNew(key, "beispiel"); w.Show(key); Settle(); var t = V<TextBox>(w, "bk-f-email"); t.BringIntoView(); t.Focus(); t.SelectAll(); w.KeyTextInput("abc"); Settle();
            var anderes = w.GetVisualDescendants().OfType<TextBox>().First(x => x.Name?.StartsWith("bk-f-", StringComparison.Ordinal) == true && x.Name != "bk-f-email" && x.IsEffectivelyVisible); anderes.Focus(); Settle();
            V<TextBox>(w, anderes.Name!).Focus(); Settle(); Taste(w, PhysicalKey.S); Assert.Contains("E-Mail", w.ProgramMessage(key)); var da = Assert.IsType<TextBox>(w.FocusManager?.GetFocusedElement()); Assert.Equal("bk-f-email", da.Name); Assert.Equal("abc", da.Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830 (4) Eine gemeldete ungültige Angabe hält nicht fest: im nächsten Feld bleibt der Cursor, Strg+Z wirkt beim zweiten Mal, Speichern weist sie weiter ab")]
    public void Haelt_nicht_fest()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            const string key = MainWindow.BookingKey; var d = w.ProgramNew(key, "beispiel"); d.Edit("Titel", x => x["t0830"] = 1); w.Show(key); Settle(); var t = V<TextBox>(w, "bk-f-email"); t.BringIntoView(); t.Focus(); t.SelectAll(); w.KeyTextInput("abc"); Settle();
            var anderes = w.GetVisualDescendants().OfType<TextBox>().First(x => x.Name?.StartsWith("bk-f-", StringComparison.Ordinal) == true && x.Name != "bk-f-email" && x.IsEffectivelyVisible).Name!; V<TextBox>(w, anderes).Focus(); Settle();
            Assert.Contains("E-Mail", w.ProgramMessage(key)); Assert.Equal(anderes, (w.FocusManager?.GetFocusedElement() as TextBox)?.Name);
            t = V<TextBox>(w, "bk-f-email"); t.Focus(); t.Text = "abcd"; Settle(); V<Button>(w, "prog-undo").Press(); Settle(); Assert.NotNull(d.Data["t0830"]); Assert.NotNull(w.ProgramError(key));
            V<Button>(w, "prog-undo").Press(); Settle(); Assert.Null(d.Data["t0830"]); Assert.Equal("abcd", V<TextBox>(w, "bk-f-email").Text); Taste(w, PhysicalKey.S); Assert.Null(d.Path); Assert.Contains("E-Mail", w.ProgramMessage(key));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830b Quiz: Kommazahl bei ganzen Sekunden und Text im Schätz-Feld werden mit Feldname gemeldet und bleiben stehen; Speichern wartet, bis es verbessert ist")]
    public void Quiz()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; w.ProgramSetLevel(Trendo.Core.Programs.UserLevel.Profi);
        try
        {
            const string key = MainWindow.QuizKey; var d = w.ProgramNew(key, "beispiel"); d.Save(Path.Combine(root, "q.tdoc")); w.Show(key); Settle(); w.QuizAdd(d, "schieber"); Settle(); var s = MainWindow.QuizOf(d).Fragen.FindIndex(f => f.Typ == "schieber"); Assert.True(s >= 0); V<Control>(w, $"quiz-q-{s}").BringIntoView(); Settle(); RealClick(w, V<Control>(w, $"quiz-q-{s}")); Settle();
            foreach (var (feld, falsch, wort, gut) in new[] { ("quiz-q-time", "7,5", "Zeit der Frage", "8"), ($"quiz-q-{s}-s-ziel", "viel", "", "") })
            {
                var t = V<TextBox>(w, feld); t.BringIntoView(); Settle(); var alt = t.Text!; t.Focus(); t.SelectAll(); w.KeyTextInput(falsch); Settle(); Taste(w, PhysicalKey.S);
                Assert.NotNull(w.ProgramError(key)); Assert.Contains(wort, w.ProgramMessage(key)); Assert.Equal(falsch, V<TextBox>(w, feld).Text); Assert.Equal(feld, (w.FocusManager?.GetFocusedElement() as TextBox)?.Name);
                t = V<TextBox>(w, feld); t.SelectAll(); w.KeyTextInput(gut.Length > 0 ? gut : alt); Settle(); Taste(w, PhysicalKey.S); Assert.Null(w.ProgramError(key)); Assert.False(d.Dirty);
            }
            Assert.Equal(8, MainWindow.QuizOf(ProgramDocument.Load(d.Path!)).Fragen[s].Sekunden);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830 (4) Reiterwechsel mit einer ungültigen Angabe: die Meldung nennt das Dokument, in dem sie steht")]
    public void Reiter()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            const string key = MainWindow.BookingKey; var a = w.ProgramNew(key, "beispiel"); a.Title = "Erste Mappe"; w.ProgramNew(key, "beispiel"); w.Show(key); Settle(); RealClick(w, V<Button>(w, "prog-tab-0")); Settle(); Assert.Same(a, w.ProgramActive(key));
            var t = V<TextBox>(w, "bk-f-email"); t.BringIntoView(); t.Focus(); t.SelectAll(); w.KeyTextInput("abc"); Settle(); RealClick(w, V<Button>(w, "prog-tab-1")); Settle();
            Assert.NotSame(a, w.ProgramActive(key)); Assert.Contains("Erste Mappe", w.ProgramMessage(key)); Assert.Contains("E-Mail", w.ProgramMessage(key));
        }
        finally { w.Close(); }
    }
}
