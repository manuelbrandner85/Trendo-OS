using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0830c (2, 3): Escape verwirft das Getippte auch dann, wenn die Autosicherung es schon übernommen hat; mehrere Autosicherungen einer Eingabe sind zusammen ein Rückgängig-Schritt;
/// und kein offenes Feld schreibt in ein anderes Objekt, wenn sich die Liste dahinter ändert.</summary>
public class T0830cEingabe_Ui(ITestOutputHelper log)
{
    static void Taste(MainWindow w, PhysicalKey k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPressQwerty(k, m); w.KeyReleaseQwerty(k, m); Settle(); }
    static T V<T>(MainWindow w, string name) where T : Control => w.GetVisualDescendants().OfType<T>().First(c => c.Name == name && c.IsEffectivelyVisible);
    static TextBox Cursor(MainWindow w) => Assert.IsType<TextBox>(w.FocusManager?.GetFocusedElement());

    /// <summary>Eine Fläche mit einem Textfeld, das sich mit Escape schließt: öffnen, Zahl der Rückgängig-Schritte, Wert im Dokument, Wert in der Datei (null = kein sofortiges Speichern), zurück.</summary>
    sealed record Flaeche(Action Oeffnen, Func<int> Schritte, Func<string> Wert, Func<string>? Datei, Action Undo, Action Redo, string Alt);
    static (MainWindow W, Flaeche F) Bauen(string art)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000; w.AutoSaveDocs = true;
        switch (art)
        {
            case "tabelle":
                w.SheetNew(); w.Show("tabelle"); Settle(); w.SheetSelect("B2"); w.SheetType("4711"); w.SheetSelect("B2"); Settle();
                return (w, new(() => { w.SheetSelect("B2"); w.SheetGrid!.Focus(); Settle(); Taste(w, PhysicalKey.F2); Cursor(w).SelectAll(); }, () => w.SheetUndoCount, () => w.SheetDisplay("B2"), null, w.SheetUndo, w.SheetRedo, "4711"));
            case "folie":
                w.DeckNew(); w.Show("praesentation"); Settle(); w.CaptureRenderedFrame(); var alt = w.Deck.Slides[0].Shapes[0].Text;
                return (w, new(() => { w.DeckSelect(0); w.DeckCanvas!.Focus(); Settle(); Taste(w, PhysicalKey.F2); Cursor(w).SelectAll(); }, () => w.DeckUndoCount, () => w.Deck.Slides[0].Shapes[0].Text, null, w.DeckUndo, w.DeckRedo, alt));
            case "messwert":
                {
                    var key = MainWindow.StudioPages["SPEC-05"]; var d = w.ProgramNew(key, "leer"); d.Save(Path.Combine(root, "m.tdoc")); w.Show(key); Settle(); w.SheetCell(0, 0, "4711"); Settle(); d.Save(); string Lies(JsonObject x) => Trendo.Core.Messdaten.MeasureSheet.From(x).Get(0, 0)?.ToString("0.###", CultureInfo.InvariantCulture) ?? "";
                    return (w, new(() => { while (w.SheetCursor.Row > 0) { V<MeasureGrid>(w, "ms-grid").Focus(); Taste(w, PhysicalKey.ArrowUp); } V<MeasureGrid>(w, "ms-grid").Focus(); Settle(); Taste(w, PhysicalKey.F2); Cursor(w).SelectAll(); }, () => d.History.Count, () => Lies(d.Data), () => Lies(ProgramDocument.Load(d.Path!).Data), () => d.Undo(), () => d.Redo(), "4711"));
                }
            case "tagesplaner":
                {
                    const string key = "tagesplaner-programm"; MainWindow.DayNowOverride = () => new DateTime(2026, 11, 16, 7, 0, 0); var d = w.ProgramNew(key, "leer"); d.Save(Path.Combine(root, "t.tdoc")); w.Show(key); Settle(); V<Button>(w, "prog-first-step").Press(); Settle(); Cursor(w).SelectAll(); w.KeyTextInput("Angebot"); Taste(w, PhysicalKey.Enter); d.Save(); var id = w.DaySel!;
                    string Lies(JsonObject x) => System.Text.RegularExpressions.Regex.Match(x.ToJsonString(), "\"title\":\"([^\"]*)\"").Groups[1].Value;
                    return (w, new(() => { w.DayEditing = id; w.Show(key); Settle(); Cursor(w).SelectAll(); }, () => d.History.Count, () => Lies(d.Data), () => Lies(ProgramDocument.Load(d.Path!).Data), () => d.Undo(), () => d.Redo(), "Angebot"));
                }
            case "baukasten":
                w.Show("baukasten"); Settle(); w.BuilderInsert("h1", 0); Settle(); w.BuilderSetBlock(0, b => b with { Text = "Willkommen" }); Settle();
                return (w, new(() => { w.BuilderEditInline(0); Settle(); Cursor(w).SelectAll(); }, () => w.BuilderUndoCount, () => w.BuilderScreenBlocks[0].Text, () => SitePage.Load(w.BuilderFile).Pages[0].Blocks[0].Text, w.BuilderUndo, w.BuilderRedo, "Willkommen"));
            case "desktop":
                {
                    const string id = "CORE-05"; w.SetOnDesktop(id, true); w.Show("desktop-symbole"); for (var i = 0; i < 50 && w.GetVisualDescendants().OfType<DeskEditIcon>().FirstOrDefault(x => x.Id == id) is not { Bounds.Width: > 0 }; i++) { Settle(); w.CaptureRenderedFrame(); Thread.Sleep(20); }
                    void Waehlen() { var ic = w.GetVisualDescendants().OfType<DeskEditIcon>().First(x => x.Id == id); var p = ic.TranslatePoint(new(ic.Bounds.Width / 2, ic.Bounds.Height / 2), w)!.Value; w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); Settle(); w.CaptureRenderedFrame(); Settle(); }
                    Waehlen(); V<TextBox>(w, "de-name").Focus(); Cursor(w).SelectAll(); w.KeyTextInput("Büro"); Taste(w, PhysicalKey.Enter); Settle(); string Lies(Trendo.Core.UserSettings s) => s.DesktopLook.Names.GetValueOrDefault(id, "");
                    return (w, new(() => { if (w.TryFind<TextBox>("de-name") is null) Waehlen(); V<TextBox>(w, "de-name").Focus(); Settle(); Cursor(w).SelectAll(); }, () => w.DesktopUndoCount, () => w.DeskTitle(id), () => Lies(Trendo.Core.UserSettings.Load(root)), w.DesktopUndo, w.DesktopRedo, "Büro"));
                }
        }
        throw new ArgumentException(art);
    }
    static void Sichern(MainWindow w) { w.ProgramAutosaveAll(); Settle(); }

    [AvaloniaTheory(DisplayName = "T-0830c (2) Escape verwirft das Getippte auch nach einer oder mehreren Autosicherungen, im Dokument und in der Datei; es bleibt kein Rückgängig-Schritt zurück")]
    [InlineData("tabelle")] [InlineData("folie")] [InlineData("messwert")] [InlineData("tagesplaner")] [InlineData("baukasten")] [InlineData("desktop")]
    public void Escape(string art)
    {
        var (w, f) = Bauen(art);
        try
        {
            Assert.Equal(f.Alt, f.Wert()); var schritte = f.Schritte();
            foreach (var mal in new[] { 0, 1, 3 })
            {
                f.Oeffnen(); Cursor(w); w.KeyTextInput("9"); Settle(); w.KeyTextInput("9"); Settle();
                for (var i = 0; i < mal; i++) { Sichern(w); Assert.Contains("99", f.Wert()); Assert.Equal(new string('9', 2 + i), Cursor(w).Text); w.KeyTextInput("9"); Settle(); }
                Taste(w, PhysicalKey.Escape); Assert.Equal(f.Alt, f.Wert()); Sichern(w); Assert.Equal(f.Alt, f.Wert()); if (f.Datei is { } datei) Assert.Equal(f.Alt, datei());
                Assert.True(schritte == f.Schritte(), $"nach {mal} Autosicherungen {f.Schritte()} statt {schritte} Schritte"); w.FocusManager?.Focus(null); Settle(); Assert.Equal(f.Alt, f.Wert());
            }
        }
        finally { MainWindow.DayNowOverride = null; w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0830c (2) Fünf Autosicherungen während einer Eingabe sind ein Rückgängig-Schritt, ob mit Enter oder mit einem Klick daneben beendet; danach beginnt ein neuer")]
    [InlineData("tabelle", true)] [InlineData("folie", false)] [InlineData("messwert", true)] [InlineData("messwert", false)] [InlineData("tagesplaner", true)] [InlineData("tagesplaner", false)] [InlineData("baukasten", true)] [InlineData("baukasten", false)] [InlineData("desktop", true)] [InlineData("desktop", false)]
    public void Ein_Schritt(string art, bool enter)
    {
        var (w, f) = Bauen(art);
        try
        {
            var schritte = f.Schritte(); f.Oeffnen(); w.KeyTextInput("9"); Settle(); for (var i = 0; i < 5; i++) { Sichern(w); w.KeyTextInput("9"); Settle(); }
            if (enter) Taste(w, PhysicalKey.Enter); else { w.FocusManager?.Focus(null); Settle(); }
            Assert.Equal("999999", f.Wert()); Assert.Equal(schritte + 1, f.Schritte()); Sichern(w); if (f.Datei is { } datei) Assert.Contains("999999", datei());
            f.Undo(); Settle(); Assert.Equal(f.Alt, f.Wert()); Assert.Equal(schritte, f.Schritte()); f.Redo(); Settle(); Assert.Equal("999999", f.Wert());
            f.Oeffnen(); w.KeyTextInput("7"); Settle(); Sichern(w); w.FocusManager?.Focus(null); Settle(); Assert.Equal("7", f.Wert()); Assert.Equal(schritte + 2, f.Schritte()); f.Undo(); Settle(); Assert.Equal("999999", f.Wert());
        }
        finally { MainWindow.DayNowOverride = null; w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0830c (2) Nach einer Autosicherung wieder den alten Wert getippt und verlassen: der alte Wert gilt")]
    [InlineData("tabelle")] [InlineData("folie")] [InlineData("messwert")] [InlineData("tagesplaner")] [InlineData("baukasten")] [InlineData("desktop")]
    public void Alter_Wert_getippt(string art)
    {
        var (w, f) = Bauen(art);
        try { f.Oeffnen(); w.KeyTextInput("99"); Settle(); Sichern(w); Cursor(w).SelectAll(); w.KeyTextInput(f.Alt); Settle(); w.FocusManager?.Focus(null); Settle(); Assert.Equal(f.Alt, f.Wert()); }
        finally { MainWindow.DayNowOverride = null; w.Close(); }
    }

    const int Teile = 8;
    [AvaloniaTheory(DisplayName = "T-0830c (2) Alle Programme der Hülle: drei Autosicherungen während einer Eingabe ergeben höchstens einen Rückgängig-Schritt, und Escape wirkt danach wie ohne Autosicherung")]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)]
    public void Programme(int teil)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; w.ProgramSetLevel(UserLevel.Profi); w.AutoSaveDocs = true; var fehler = new List<string>(); var geprueft = 0;
        try
        {
            foreach (var (key, spec) in MainWindow.Programs.OrderBy(p => p.Key, StringComparer.Ordinal).Where((_, i) => i % Teile == teil).ToList())
            {
                var vorlage = (spec.Templates.FirstOrDefault(t => t.Id == "beispiel") ?? spec.Templates.FirstOrDefault(t => t.Id != "leer") ?? spec.Templates.FirstOrDefault())?.Id; if (vorlage is null) continue; string? basis = null; var nr = 0;
                ProgramDocument? Frisch()
                {
                    while (w.ProgramDocs(key).Count > 0) w.ProgramClose(key, 0); ProgramDocument d; try { d = w.ProgramNew(key, vorlage); } catch (Exception e) when (e is InvalidOperationException or IOException) { return null; }
                    if (basis is null) basis = d.Data.ToJsonString(); else d.ReplaceData(basis); Directory.CreateDirectory(Path.Combine(root, "c", key)); d.Save(Path.Combine(root, "c", key, $"d{nr++}.tdoc")); w.Show(key); Settle(); w.CaptureRenderedFrame(); return d;
                }
                if (Frisch() is null) continue;
                var felder = (w.ActivePageRoot ?? w).GetVisualDescendants().OfType<TextBox>().Where(t => t is { Name.Length: > 0, IsReadOnly: false, IsEffectivelyEnabled: true, IsEffectivelyVisible: true, PasswordChar: '\0' } && t.Bounds.Width > 0 && !new[] { "start-", "task", "search", "ki-", "dock-", "prog-ki", "claude-", "auftrag-", "desk-" }.Any(h => t.Name!.StartsWith(h, StringComparison.Ordinal))).GroupBy(t => t.Name!).Where(g => g.Count() == 1).Select(g => g.Key).Take(6).ToList();
                foreach (var name in felder)
                    try
                    {
                        string? Lauf(int sichern, bool esc, out int schritte)
                        {
                            schritte = 0; if (Frisch() is not { } d || (w.ActivePageRoot ?? w).GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == name) is not { IsEffectivelyEnabled: true } t) return null;
                            t.BringIntoView(); Settle(); t.Focus(); Settle(); if (!t.IsFocused) return null; var vorher = d.History.Count; t.SelectAll(); w.KeyTextInput(double.TryParse((t.Text ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var z) ? z is >= 1 and < 9 ? "9" : "1" : "Getippt 0830"); Settle(); if (w.FocusManager?.GetFocusedElement() is not TextBox) return null; // Zahlenfelder im Zeichenprogramm geben den Cursor schon nach der ersten Ziffer ab, nicht erst beim Sichern (im Bericht)
                            for (var i = 0; i < sichern; i++) { Sichern(w); if (w.FocusManager?.GetFocusedElement() is not TextBox u || u.Name != name) return $"Cursor weg nach Autosicherung {i + 1}"; if (i < 2 && !double.TryParse(u.Text, out _)) { u.CaretIndex = u.Text?.Length ?? 0; w.KeyTextInput("x"); Settle(); } else if (i < 2) { u.SelectAll(); w.KeyTextInput(i == 0 ? "2" : "3"); Settle(); } }
                            if (esc) Taste(w, PhysicalKey.Escape); w.FocusManager?.Focus(null); Settle(); schritte = d.History.Count - vorher; return d.Data.ToJsonString();
                        }
                        var ohne = Lauf(0, false, out var einzeln); if (ohne is null || ohne == basis || w.ProgramError(key) is not null) continue;
                        var mit = Lauf(3, false, out var mehrfach); if (mit is null || w.ProgramError(key) is not null) continue; geprueft++;
                        if (mit.StartsWith("Cursor weg", StringComparison.Ordinal)) { fehler.Add($"{key} · {name}: {mit}"); continue; }
                        if (mehrfach > Math.Max(1, einzeln)) fehler.Add($"{key} · {name}: {mehrfach} Schritte statt {einzeln}");
                        var escOhne = Lauf(0, true, out _); if (escOhne == basis && Lauf(3, true, out _) is { } escMit && escMit != basis) fehler.Add($"{key} · {name}: Escape verwirft nach dem Autosichern nicht mehr");
                    }
                    catch (Exception e) when (e is not OutOfMemoryException) { fehler.Add($"{key} · {name}: {e.GetType().Name} {e.Message.Split('\n')[0]}"); }
                while (w.ProgramDocs(key).Count > 0) w.ProgramClose(key, 0); foreach (var a in w.Windows.Stack.ToList()) w.CloseWindow(a.Id);
            }
        }
        finally { w.Close(); }
        log.WriteLine($"{geprueft} Felder geprüft"); Assert.True(geprueft > 5, $"nur {geprueft} Felder geprüft"); Assert.True(fehler.Count == 0, $"{fehler.Count} von {geprueft}:\n" + string.Join("\n", fehler));
    }

    [AvaloniaTheory(DisplayName = "T-0830c (3) Folie: ein geleerter Bild-Platzhalter verschwindet erst beim Verlassen; weder Autosichern noch Weitertippen trifft das nächste Objekt")]
    [InlineData("weiter")] [InlineData("leer")] [InlineData("escape")]
    public void Platzhalter(string ende)
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.DeckNew(); var folie = w.Deck.Slides[0]; folie.Shapes.Clear(); folie.Shapes.Add(new SlideShape { Text = "Bild hier", Role = "pic", X = 2, Y = 2, W = 10, H = 5 }); folie.Shapes.Add(new SlideShape { Text = "Wichtiger Text", X = 2, Y = 9, W = 10, H = 3 }); folie.Shapes.Add(new SlideShape { Text = "Fuß", X = 2, Y = 14, W = 10, H = 2 });
            w.Show("praesentation"); Settle(); w.CaptureRenderedFrame(); string Texte() => string.Join("|", w.Deck.Slides[0].Shapes.Select(s => s.Text)); var schritte = w.DeckUndoCount;
            w.DeckSelect(0); w.DeckCanvas!.Focus(); Settle(); Taste(w, PhysicalKey.F2); Cursor(w).SelectAll(); Taste(w, PhysicalKey.Delete); Sichern(w); Assert.Equal("|Wichtiger Text|Fuß", Texte()); Sichern(w);
            if (ende == "weiter") { w.KeyTextInput("Neues Bild"); Settle(); Sichern(w); Assert.Equal("Neues Bild|Wichtiger Text|Fuß", Texte()); Taste(w, PhysicalKey.Enter, RawInputModifiers.Control); Assert.Equal("Neues Bild|Wichtiger Text|Fuß", Texte()); }
            else if (ende == "leer") { Taste(w, PhysicalKey.Enter, RawInputModifiers.Control); Assert.Equal("Wichtiger Text|Fuß", Texte()); }
            else { Taste(w, PhysicalKey.Escape); Assert.Equal("Bild hier|Wichtiger Text|Fuß", Texte()); Assert.Equal(schritte, w.DeckUndoCount); return; }
            Assert.Equal(schritte + 1, w.DeckUndoCount); w.DeckUndo(); Assert.Equal("Bild hier|Wichtiger Text|Fuß", Texte());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830c (3) Folie: wird die Reihenfolge der Objekte geändert, solange ein Textfeld offen ist (Claude, Handy), schreibt es weiter in sein eigenes Objekt; ist das Objekt weg, in keins")]
    public void Folie_Reihenfolge()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.DeckNew(); var s = w.Deck.Slides[0].Shapes; s.Clear(); foreach (var t in new[] { "A", "B", "C" }) s.Add(new SlideShape { Text = t, X = 2, Y = 2 + s.Count * 4, W = 10, H = 3 }); w.Show("praesentation"); Settle(); w.CaptureRenderedFrame(); string Texte() => string.Join("|", s.Select(x => x.Text));
            w.DeckSelect(0); w.DeckCanvas!.Focus(); Settle(); Taste(w, PhysicalKey.F2); Cursor(w).SelectAll(); w.KeyTextInput("A2"); Settle(); var a = s[0]; s.RemoveAt(0); s.Add(a); Sichern(w); Assert.Equal("B|C|A2", Texte()); s.Remove(a); w.KeyTextInput("x"); Settle(); Sichern(w); Taste(w, PhysicalKey.Enter, RawInputModifiers.Control); Assert.Equal("B|C", Texte());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830c (3) Tabelle: kommt eine Zeile dazu oder wechselt das Blatt, solange die Zelle offen ist, landet der Text in der richtigen Zelle")]
    public void Zelle_Ziel()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.SheetNew(); w.Show("tabelle"); Settle(); w.SheetSelect("B3"); w.SheetType("drei"); w.SheetSelect("B2"); w.SheetGrid!.Focus(); Settle(); w.KeyTextInput("zwei"); Settle(); Cursor(w); w.SheetSelect("B1"); Sichern(w); Assert.Equal("zwei", w.SheetDisplay("B2")); Assert.Equal("", w.SheetDisplay("B1"));
            w.FocusManager?.Focus(null); Settle(); Assert.Equal("zwei", w.SheetDisplay("B2")); Assert.Equal("", w.SheetDisplay("B1")); Assert.Equal("drei", w.SheetDisplay("B3"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830c (3) Baukasten: wird ein anderer Baustein eingefügt, solange ein Text offen ist, schreibt das Feld weiter in seinen eigenen Baustein")]
    public void Baustein_Ziel()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show("baukasten"); Settle(); while (w.BuilderScreenBlocks.Count > 0) w.BuilderPage.Pages[0].Blocks.RemoveAt(0); w.BuilderInsert("h1", 0); w.BuilderInsert("p", 1); Settle(); w.BuilderEditInline(0); Settle(); Cursor(w).SelectAll(); w.KeyTextInput("Titel"); Settle(); Sichern(w);
            w.BuilderPage.Pages[0].Blocks.Insert(0, new Trendo.Core.Block("hr", "")); w.KeyTextInput("!"); Settle(); Sichern(w); w.FocusManager?.Focus(null); Settle(); Assert.Equal("|Titel!|Neuer Text", string.Join("|", w.BuilderScreenBlocks.Select(b => b.Text)));
        }
        finally { w.Close(); }
    }
}
