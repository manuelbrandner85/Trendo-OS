using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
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

/// <summary>T-0830d: Eine Autosicherung ist für die tippende Person nie zu sehen. Feld, Text, Cursor und Auswahl bleiben, und am Ende steht dasselbe im Dokument wie ohne sie.</summary>
public class T0830dEingabe_Ui(ITestOutputHelper log)
{
    static void Taste(MainWindow w, PhysicalKey k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPressQwerty(k, m); w.KeyReleaseQwerty(k, m); Settle(); }
    static void Sichern(MainWindow w) { w.ProgramAutosaveAll(); Settle(); }
    static TextBox? Cursor(MainWindow w) => w.FocusManager?.GetFocusedElement() as TextBox;
    static TextBox? Feld(MainWindow w, string name) => (w.ActivePageRoot ?? w).GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == name && t.IsEffectivelyVisible);
    /// <summary>Beim Anlegen vergebene Kennungen sind jedes Mal andere.</summary>
    static string Stand(ProgramDocument d) => Regex.Replace(d.Data.ToJsonString(), "\"id\":\"[^\"]*\"", "\"id\":\"#\"");

    [AvaloniaTheory(DisplayName = "T-0830d Feld leeren, Autosicherung läuft, weitertippen: Cursor und Text bleiben, das Getippte kommt an")]
    [InlineData("preise-programm", "pr-f-material")] [InlineData("newsletter-programm", "nl-betreff")] [InlineData("terminbuchung-programm", "")] [InlineData("server-programm", "")]
    public void Geleert(string key, string name)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; w.AutoSaveDocs = true; w.ProgramSetLevel(UserLevel.Profi);
        try
        {
            var d = w.ProgramNew(key, "beispiel"); d.Save(Path.Combine(root, "x.tdoc")); w.Show(key); Settle(); w.CaptureRenderedFrame();
            if (name == "") name = (w.ActivePageRoot ?? w).GetVisualDescendants().OfType<TextBox>().First(t => t is { Name.Length: > 0, IsReadOnly: false, IsEffectivelyVisible: true, Text.Length: > 0 } && !t.Name.StartsWith("prog-", StringComparison.Ordinal) && t.Bounds.Width > 0).Name!;
            var t = Feld(w, name)!; t.Focus(); Settle(); t.SelectAll(); Taste(w, PhysicalKey.Delete); Assert.Equal("", t.Text); var schritte = d.History.Count;
            for (var i = 0; i < 3; i++) { Sichern(w); Assert.Equal(name, Cursor(w)?.Name); Assert.Equal("", Cursor(w)!.Text ?? ""); }
            w.KeyTextInput("78"); Settle(); Assert.Equal("78", Cursor(w)?.Text); Sichern(w); Assert.Equal((name, "78", 2), (Cursor(w)?.Name, Cursor(w)?.Text, Cursor(w)!.CaretIndex));
            w.FocusManager?.Focus(null); Settle(); Assert.Equal("78", Feld(w, name)!.Text?.Split(',')[0]); Assert.Contains("78", d.Data.ToJsonString()); Assert.True(d.History.Count <= schritte + 1);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0830d Autosicherung bei „3,“, mit Auswahl und mitten im Text: alles bleibt, wie es war")]
    [InlineData("3,", 2, 2, "5", "3,5")] [InlineData("1234", 1, 3, "9", "194")] [InlineData("12", 1, 1, "0", "102")]
    public void Cursor_bleibt(string text, int von, int bis, string dazu, string soll)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; w.AutoSaveDocs = true; w.ProgramSetLevel(UserLevel.Profi);
        try
        {
            w.ProgramNew("preise-programm", "beispiel").Save(Path.Combine(root, "x.tdoc")); w.Show("preise-programm"); Settle(); w.CaptureRenderedFrame(); var t = Feld(w, "pr-f-material")!; t.Focus(); t.SelectAll(); w.KeyTextInput(text); Settle();
            t = Cursor(w)!; t.SelectionStart = von; t.SelectionEnd = bis; if (von == bis) t.CaretIndex = von; Sichern(w); t = Cursor(w)!; Assert.Equal(("pr-f-material", text, von, bis), (t.Name, t.Text, t.SelectionStart, t.SelectionEnd));
            w.KeyTextInput(dazu); Settle(); Assert.Equal(soll, Cursor(w)!.Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0830d Halb getippte Zahl gesichert, fertige Zahl passt nicht: im Dokument steht wieder der alte Wert, der Text bleibt zum Verbessern stehen")]
    [InlineData("heizung-programm", "hz-r-hoehe")] [InlineData("renovieren-programm", "re-h")] [InlineData("preise-programm", "pr-f-skonto")] [InlineData("garten-programm", "ga-laenge")]
    public void Abgelehnt(string key, string name)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; w.AutoSaveDocs = true; w.ProgramSetLevel(UserLevel.Profi);
        try
        {
            var d = w.ProgramNew(key, "beispiel"); d.Save(Path.Combine(root, "x.tdoc")); w.Show(key); Settle(); w.CaptureRenderedFrame(); var vorher = d.Data.ToJsonString(); var schritte = d.History.Count;
            foreach (var zwischen in new[] { false, true }) // auch dann, wenn die fertige Zahl ebenfalls schon einmal gesichert werden sollte
            {
                var t = Feld(w, name)!; t.Focus(); Settle(); t.SelectAll(); w.KeyTextInput("7"); Settle(); Sichern(w); Assert.NotEqual(vorher, d.Data.ToJsonString()); Cursor(w)!.CaretIndex = 1; w.KeyTextInput("5"); Settle(); Assert.Equal("75", Cursor(w)!.Text);
                if (zwischen) { Sichern(w); Assert.Equal((name, "75"), (Cursor(w)?.Name, Cursor(w)?.Text)); Assert.Equal(vorher, d.Data.ToJsonString()); Assert.Null(w.ProgramError(key)); }
                w.FocusManager?.Focus(null); Settle(); Assert.Equal(vorher, d.Data.ToJsonString()); Assert.NotNull(w.ProgramError(key)); Assert.Equal("75", Feld(w, name)!.Text); Assert.Equal(schritte, d.History.Count);
                Sichern(w); Assert.Equal(vorher, ProgramDocument.Load(d.Path!).Data.ToJsonString());
                t = Feld(w, name)!; t.Focus(); Settle(); t.SelectAll(); w.KeyTextInput("7"); Settle(); w.FocusManager?.Focus(null); Settle(); Assert.NotEqual(vorher, d.Data.ToJsonString()); Assert.Null(w.ProgramError(key)); // derselbe Wert, der schon einmal gesichert war
                d.Undo(); w.Show(key); Settle(); Assert.Equal(vorher, d.Data.ToJsonString());
            }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830d Quellen: Sammlung umbenennen, Autosicherung, Escape – die Sammlung heißt wieder wie vorher und bleibt gewählt")]
    public void Sammlung()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; w.AutoSaveDocs = true; const string key = "quellen-programm";
        try
        {
            var d = w.ProgramNew(key, "leer"); d.Save(Path.Combine(root, "q.tdoc")); w.CiteCollectionAdd(d, "Einleitung"); w.Show(key); Settle(); var vorher = d.Data.ToJsonString();
            var t = w.Find<TextBox>("cite-col-rename"); t.Focus(); t.SelectAll(); w.KeyTextInput("7"); Settle(); w.ProgramAutosaveAll(); Settle(); Assert.NotEqual(vorher, d.Data.ToJsonString());
            w.KeyTextInput("5"); Settle(); Taste(w, PhysicalKey.Escape); Assert.Equal(vorher, d.Data.ToJsonString()); Assert.Equal("Einleitung", w.Find<TextBox>("cite-col-rename").Text);
        }
        finally { w.Close(); }
    }

    /// <summary>Jedes Feld kommt immer dran. Alle vier Arten je Feld (leeren, halb tippen, jeweils auch mit Escape) dauern unter Last fast eine Stunde und laufen nur mit TRENDO_T0830D_ALLES=1; sonst wechseln sie sich von Feld zu Feld ab, zwei je Feld.</summary>
    static readonly bool Alles = Environment.GetEnvironmentVariable("TRENDO_T0830D_ALLES") == "1";
    const int Teile = 12;
    [AvaloniaTheory(DisplayName = "T-0830d Alle Programme, alle Felder der ersten Ansicht: leeren oder halb tippen, sichern, weitertippen, auch mit Escape, ergibt dasselbe wie ohne Autosicherung")]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)] [InlineData(8)] [InlineData(9)] [InlineData(10)] [InlineData(11)]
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
                    if (basis is not null && w.ProgramDocs(key) is [{ } da]) { da.ReplaceData(basis); w.Show(key); Settle(); return da; } // dasselbe Dokument auf Anfang: spart je Feld das Anlegen und Zeichnen
                    while (w.ProgramDocs(key).Count > 0) w.ProgramClose(key, 0); ProgramDocument d; try { d = w.ProgramNew(key, vorlage); } catch (Exception e) when (e is InvalidOperationException or IOException) { return null; }
                    if (basis is null) basis = d.Data.ToJsonString(); else d.ReplaceData(basis); Directory.CreateDirectory(Path.Combine(root, "c", key)); d.Save(Path.Combine(root, "c", key, $"d{nr++}.tdoc")); w.Show(key); Settle(); w.CaptureRenderedFrame(); return d;
                }
                if (Frisch() is null) continue;
                var felder = (w.ActivePageRoot ?? w).GetVisualDescendants().OfType<TextBox>().Where(t => t is { Name.Length: > 0, IsReadOnly: false, IsEffectivelyEnabled: true, IsEffectivelyVisible: true, PasswordChar: '\0' } && t.Bounds.Width > 0 && !new[] { "start-", "task", "search", "ki-", "dock-", "prog-ki", "claude-", "auftrag-", "desk-" }.Any(h => t.Name!.StartsWith(h, StringComparison.Ordinal))).GroupBy(t => t.Name!).Where(g => g.Count() == 1).Select(g => g.Key).ToList();
                foreach (var name in felder)
                    try
                    {
                        string? weg = null;
                        string? Lauf(string erst, bool sichern, bool esc)
                        {
                            weg = null; if (Frisch() is not { } d || Feld(w, name) is not { IsEffectivelyEnabled: true } t) return null;
                            t.BringIntoView(); Settle(); t.Focus(); Settle(); if (!t.IsFocused) return null; t.SelectAll(); if (erst == "") Taste(w, PhysicalKey.Delete); else { w.KeyTextInput(erst); Settle(); }
                            if (Cursor(w)?.Name != name) return null; // gibt den Cursor schon beim Tippen ab, nicht erst beim Sichern
                            if (sichern) { Sichern(w); if (Cursor(w) is not { } u || u.Name != name || (u.Text ?? "") != erst) { weg = $"nach der Autosicherung Cursor in „{Cursor(w)?.Name}“, Text „{Cursor(w)?.Text}“ statt „{erst}“"; return ""; } }
                            w.KeyTextInput(erst == "" ? "78" : "5"); Settle(); if (esc) Taste(w, PhysicalKey.Escape); w.FocusManager?.Focus(null); Settle(); return Stand(d);
                        }
                        var arten = new[] { ("", false), ("7", false), ("", true), ("7", true) }; var nummer = felder.IndexOf(name);
                        foreach (var (erst, esc) in Alles ? arten : [arten[nummer % 4], arten[(nummer + 1) % 4]])
                        {
                            if (Lauf(erst, false, esc) is not { } ohne) continue; var mit = Lauf(erst, true, esc); geprueft++; var was = $"{key} · {name} · {(erst == "" ? "geleert" : "halb getippt")}{(esc ? " + Escape" : "")}";
                            if (weg is not null) fehler.Add($"{was}: {weg}"); else if (mit != ohne && mit is not null) { var i = 0; while (i < Math.Min(mit.Length, ohne.Length) && mit[i] == ohne[i]) i++; string Um(string s) => s[Math.Max(0, i - 30)..Math.Min(s.Length, i + 30)]; fehler.Add($"{was}: ohne …{Um(ohne)} mit …{Um(mit)}"); }
                        }
                    }
                    catch (Exception e) when (e is not OutOfMemoryException) { fehler.Add($"{key} · {name}: {e.GetType().Name} {e.Message.Split('\n')[0]}"); }
                while (w.ProgramDocs(key).Count > 0) w.ProgramClose(key, 0); foreach (var a in w.Windows.Stack.ToList()) w.CloseWindow(a.Id);
            }
        }
        finally { w.Close(); }
        log.WriteLine($"{geprueft} Eingaben geprüft{(Alles ? "" : ", je Feld zwei von vier Arten (TRENDO_T0830D_ALLES=1 prüft alle)")}"); Assert.True(geprueft > 8, $"nur {geprueft} geprüft"); Assert.True(fehler.Count == 0, $"{fehler.Count} von {geprueft}:\n" + string.Join("\n", fehler));
    }
}
