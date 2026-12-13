using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0829c5: Was im Hintergrund fertig wird, erneuert nur seinen eigenen Teil der Seite – wer gerade tippt, merkt nichts davon.
[Collection("Claude")]
public class T0829c5_Ui
{
    const string M = MainWindow.MatheKey;

    static MainWindow Oeffne(string f)
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Erweitert);
        w.ProgramNew(M, "leer"); w.ProgramActive(M)!.Edit("Rechnung", x => x["rechnungen"] = new JsonArray(new JsonObject { ["art"] = "ableiten", ["eingabe"] = f })); w.Show(M); Kurz(); return w;
    }
    static void Kurz() { Dispatcher.UIThread.RunJobs(DispatcherPriority.Render); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    static void Warte(MainWindow w) { var uhr = System.Diagnostics.Stopwatch.StartNew(); while (w.MhRechnetNoch && uhr.ElapsedMilliseconds < 25_000) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); } Assert.False(w.MhRechnetNoch); Settle(); }

    /// Tippt „2x+abc“ und markiert „abc“ (rückwärts markiert, damit auch die Richtung zählt).
    static TextBox Tippe(MainWindow w)
    {
        var t = w.Find<TextBox>("mh-eingabe"); t.Focus(); Assert.True(t.IsFocused); w.KeyTextInput("2x+abc"); (t.CaretIndex, t.SelectionStart, t.SelectionEnd) = (3, 6, 3); Assert.Equal("abc", t.SelectedText); Assert.True(w.MhRechnetNoch, "der Hintergrund war zu früh fertig, der Test prüft nichts"); return t;
    }
    static void Unveraendert(MainWindow w)
    {
        var t = Assert.IsType<TextBox>(w.FocusManager!.GetFocusedElement()); Assert.Equal("mh-eingabe", t.Name); Assert.Equal(("2x+abc", 6, 3, 3), (t.Text, t.SelectionStart, t.SelectionEnd, t.CaretIndex));
        w.KeyTextInput("5"); Assert.Equal("2x+5", w.Find<TextBox>("mh-eingabe").Text);
    }

    // ---------- 2 und 3 ----------
    [AvaloniaFact(DisplayName = "T-0829c5 (2, 3) Wird der langsame Graph fertig, bleiben Fokus, Cursor und Auswahl; die Seite wird nicht neu aufgebaut")]
    public void Graph_stoert_nicht()
    {
        var w = Oeffne("cot(cot(cot(cot(x))))");
        try
        {
            for (var i = 0; i < 400 && w.TryFind<TextBlock>("mh-graph-rechnet") is null; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); }
            Assert.NotNull(w.TryFind<TextBlock>("mh-graph-rechnet")); var t = Tippe(w); var ergebnis = w.Find<TextBlock>("mh-ergebnis");
            Warte(w); Assert.Equal(2, w.Find<GraphView>("mh-graph").Series.Count); Assert.Null(w.TryFind<TextBlock>("mh-graph-rechnet"));
            Unveraendert(w); Assert.Same(t, w.Find<TextBox>("mh-eingabe")); Assert.Same(ergebnis, w.Find<TextBlock>("mh-ergebnis"));
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829c5 (2, 3) Wird die gespeicherte Rechnung fertig, bleiben Fokus, Cursor und Auswahl; nur Liste, Rechenweg und Statuszeile werden neu")]
    [InlineData("cot(cot(cot(x)))")] [InlineData("cot(cot(cot(cot(cot(x)))))")]
    public void Rechnung_stoert_nicht(string f)
    {
        using var weiter = new ManualResetEventSlim(); MainWindow.MhKernFuerTests = (a, zeit) => { if (zeit is not null) throw new OperationCanceledException(); weiter.Wait(20_000); return MatheKern.Rechne(a); };
        MainWindow? w = null;
        try
        {
            w = Oeffne(f); Settle(); Assert.Null(w.TryFind<TextBlock>("mh-ergebnis")); Assert.Contains("rechnet noch", w.Find<TextBlock>("prog-status-text").Text); var t = Tippe(w); weiter.Set(); Warte(w);
            Assert.NotNull(w.TryFind<TextBlock>("mh-ergebnis")); Assert.DoesNotContain("rechnet noch", w.Find<TextBlock>("prog-status-text").Text); Assert.StartsWith("f'(x) = ", ((TextBlock)((StackPanel)((Grid)w.Find<Button>("mh-zeile-0").Content!).Children[1]).Children[1]).Text);
            Unveraendert(w); Assert.Same(t, w.Find<TextBox>("mh-eingabe"));
        }
        finally { weiter.Set(); MainWindow.MhKernFuerTests = null; w?.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c5 (2) Kommt das Ergebnis von „Rechnen“ später, bleibt das inzwischen Getippte mit Fokus, Cursor und Auswahl")]
    public void Rechnen_spaeter()
    {
        using var weiter = new ManualResetEventSlim(); var w = Oeffne("x^2"); Settle();
        try
        {
            MainWindow.MhKernFuerTests = (a, zeit) => { if (zeit is not null) throw new OperationCanceledException(); weiter.Wait(20_000); return MatheKern.Rechne(a); };
            var d = w.ProgramActive(M)!; var t = w.Find<TextBox>("mh-eingabe"); t.Focus(); w.KeyTextInput("3x+7=22"); w.MhRechnen(d); t.SelectAll(); w.KeyTextInput("\b"); t.Text = ""; Tippe(w); weiter.Set(); Warte(w);
            Assert.Equal(2, d.List("rechnungen").Count); Unveraendert(w);
        }
        finally { weiter.Set(); MainWindow.MhKernFuerTests = null; w.Close(); }
    }

    // ---------- 4 ----------
    [AvaloniaTheory(DisplayName = "T-0829c5 (4) Meldung und Rechenweg sagen „nicht definiert“ bzw. „zu groß für eine Dezimalzahl“, nicht „Probe nicht bestanden“")]
    [InlineData("ln(0)", "nicht definiert")] [InlineData("ln(-1)", "nicht definiert")] [InlineData("asin(2)", "nicht definiert")] [InlineData("e^1000", "zu groß für eine Dezimalzahl")]
    public void Ohne_Wert(string f, string text)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.ProgramSetLevel(UserLevel.Erweitert); w.ProgramNew(M, "leer"); w.Show(M); Settle(); var d = w.ProgramActive(M)!; w.Find<TextBox>("mh-eingabe").Focus(); w.KeyTextInput(f); w.MhRechnen(d); w.Show(M); Settle(); Warte(w);
            var alles = string.Join("\n", w.ActivePageRoot!.GetLogicalTexte()); Assert.Contains(text, w.Find<TextBlock>("mh-ergebnis").Text); Assert.Contains(text, alles);
            Assert.DoesNotContain("nicht bestanden", alles); Assert.DoesNotContain("ließ sich an keiner Stelle", alles); Assert.DoesNotContain("ohne bestandene", alles); Assert.DoesNotContain("✗", alles);
        }
        finally { w.Close(); }
    }
}

static class T0829c5Hilfe
{
    public static IEnumerable<string> GetLogicalTexte(this Control c) => Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(c).OfType<TextBlock>().Select(t => t.Text ?? "");
}
