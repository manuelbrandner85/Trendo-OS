using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Trendo.Core.Wissen;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0829dHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0831: AltGr-Zeichen lösen keine Strg-Kürzel aus, und Kürzel treffen nur das aktive Fenster.</summary>
[Collection("Claude")]
public class T0831_Ui
{
    [AvaloniaTheory(DisplayName = "T-0831 AltGr: „@“ und „€“ bleiben Zeichen – keine Befehlsleiste, kein Tabellen- oder Textbefehl; Strg+Q und Strg+K öffnen die Leiste weiter")]
    [InlineData("trendo"), InlineData("windows"), InlineData("mac"), InlineData("linux")]
    public void AltGr(string stil)
    {
        var (w, root) = Fenster(stil);
        try
        {
            const RawInputModifiers altGr = RawInputModifiers.Control | RawInputModifiers.Alt;
            var verschluckt = new List<string>();
            w.AddHandler(InputElement.KeyDownEvent, (_, e) => { if (e.Handled && e.KeyModifiers.HasFlag(KeyModifiers.Alt)) verschluckt.Add($"{w.CurrentView}: {e.Key}"); }, RoutingStrategies.Bubble, handledEventsToo: true);
            foreach (var (seite, art) in new[] { ("tabelle", typeof(SheetGridView)), ("praesentation", typeof(SlideView)), ("text", typeof(TextPageView)) })
            {
                (seite switch { "tabelle" => () => w.SheetNew(), "praesentation" => () => w.DeckNew(), _ => (Action)(() => w.TextNew()) })(); w.Show(seite); Settle(); if (w.GetVisualDescendants().OfType<Control>().LastOrDefault(c => art.IsInstanceOfType(c) && c.IsEffectivelyVisible) is not { } feld) { Assert.Fail($"{seite}: Fläche fehlt"); return; }
                feld.Focus(); Settle(); Assert.True(feld.IsKeyboardFocusWithin, seite);
                foreach (var k in new[] { Key.Q, Key.E, Key.M, Key.D8 }) { Taste(w, k, altGr); Assert.False(w.CommandPaletteOpen, $"{seite}: {k}"); feld.Focus(); Settle(); }
            }
            Assert.True(verschluckt.Count == 0, "Zeichen verschluckt: " + string.Join(", ", verschluckt));
            foreach (var k in new[] { Key.Q, Key.K }) { Taste(w, k, RawInputModifiers.Control); Assert.True(w.CommandPaletteOpen, k.ToString()); w.ClosePalette(); Settle(); }
        }
        finally { Zu(w, root, stil); }
    }

    [AvaloniaTheory(DisplayName = "T-0831 Kürzel: ein minimiertes Programm bekommt keine Tasten")]
    [InlineData("trendo"), InlineData("windows"), InlineData("mac"), InlineData("linux")]
    public void Minimiert(string stil)
    {
        var (w, root) = Fenster(stil);
        try
        {
            w.Show(MainWindow.CourseKey); w.ProgramNew(MainWindow.CourseKey, "leer"); w.Show(MainWindow.CourseKey); Settle();
            w.Show(MainWindow.QuizKey); var d = w.ProgramNew(MainWindow.QuizKey, "beispiel"); w.Show(MainWindow.QuizKey); Settle(); var vorher = MainWindow.QuizOf(d).Fragen.Count;
            void Ohne() { w.Focusable = true; w.Focus(); Settle(); Assert.True(w.FocusManager.GetFocusedElement() is null or MainWindow); }
            Assert.Equal(MainWindow.QuizKey, w.Windows.Active?.Page); var id = w.Windows.Active!.Id; if (w.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name is { } n && (n.StartsWith("win-min") || n == "head-min") && b.IsEffectivelyVisible) is { } min) RealClick(w, min);
            else Taste(w, Key.H, RawInputModifiers.Meta); // GNOME zeigt keinen Knopf: Super+H
            Settle(); Assert.True(w.Windows.Get(id)!.Minimized, "nicht minimiert, Knöpfe: " + string.Join(", ", w.GetVisualDescendants().OfType<Button>().Where(b => b.Name?.Contains("min") == true).Select(b => b.Name + b.Bounds))); Assert.Equal(MainWindow.CourseKey, w.CurrentView);
            Ohne(); Taste(w, Key.D, RawInputModifiers.Control); Assert.Equal(vorher, MainWindow.QuizOf(d).Fragen.Count);
            Ohne(); Taste(w, Key.W, RawInputModifiers.Control); Assert.Contains(d, w.ProgramDocs(MainWindow.QuizKey));
        }
        finally { Zu(w, root, stil); }
    }
}
