using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0829c6: Wer tan(pi/2) eintippt, liest „nicht definiert“ – nirgends auf der Seite eine Riesenzahl oder „Probe bestanden“.
[Collection("Claude")]
public class T0829c6_Ui
{
    const string M = MainWindow.MatheKey;

    [AvaloniaTheory(DisplayName = "T-0829c6 Eingabezeile: tan(π/2) und Verwandte zeigen „nicht definiert“")]
    [InlineData("tan(pi/2)")] [InlineData("2*tan(pi/2)+1")] [InlineData("cot(0)")] [InlineData("sin(pi/2)/cos(pi/2)")] [InlineData("1/sinh(0)")] [InlineData("tan(90°)")]
    public void Nicht_definiert(string f)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.ProgramSetLevel(UserLevel.Erweitert); w.ProgramNew(M, "leer"); w.Show(M); Settle(); var d = w.ProgramActive(M)!; w.Find<TextBox>("mh-eingabe").Focus(); w.KeyTextInput(f); w.MhRechnen(d); w.Show(M); Settle();
            var uhr = System.Diagnostics.Stopwatch.StartNew(); while (w.MhRechnetNoch && uhr.ElapsedMilliseconds < 25_000) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); } Settle();
            var alles = string.Join("\n", w.ActivePageRoot!.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? "")); Assert.Contains("nicht definiert", w.Find<TextBlock>("mh-ergebnis").Text); Assert.Contains("nicht definiert", alles);
            Assert.DoesNotContain("16331239", alles.Replace(".", "")); Assert.DoesNotContain("Probe bestanden", alles); Assert.DoesNotContain("alle Proben bestanden", alles); Assert.DoesNotContain("nicht bestanden", alles); Assert.DoesNotContain("✗", alles);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829c6 Eingabezeile: Winkel in Grad, große Zwischenwerte und 0⁰ mit richtigem Ergebnis und ohne rote Probe")]
    [InlineData("tan(45°)", "1")] [InlineData("sin(30°)", "1/2")] [InlineData("2·sin(45°)+1", "√2 + 1")] [InlineData("e^1000/e^1000", "1")] [InlineData("ln(e^1000)", "1000")] [InlineData("0^0", "1")]
    public void Grad_und_grosse_Zahlen(string f, string soll)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.ProgramSetLevel(UserLevel.Erweitert); w.ProgramNew(M, "leer"); w.Show(M); Settle(); var d = w.ProgramActive(M)!; w.Find<TextBox>("mh-eingabe").Focus(); w.KeyTextInput(f); w.MhRechnen(d); w.Show(M); Settle();
            var uhr = System.Diagnostics.Stopwatch.StartNew(); while (w.MhRechnetNoch && uhr.ElapsedMilliseconds < 25_000) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); } Settle();
            var alles = string.Join("\n", w.ActivePageRoot!.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? "")); Assert.StartsWith(soll, w.Find<TextBlock>("mh-ergebnis").Text); Assert.DoesNotContain("✗", alles); Assert.DoesNotContain("nicht geschlossen", alles);
            if (f == "0^0") Assert.Contains("0⁰", alles);
        }
        finally { w.Close(); }
    }
}
