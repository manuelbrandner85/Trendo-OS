using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Trendo.App;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0830 (1): Beim Ausblenden eines Fensters verliert das Feld den Cursor, übernimmt den Text und zeichnet die Seite neu – mitten in der Schleife über die Fenster.</summary>
public class T0830Absturz_Ui
{
    const string Mahn = MainWindow.MahnKey;
    static (MainWindow W, ProgramDocument D) Auf()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Profi); w.ProgramNew(Mahn, "beispiel"); w.Show(Mahn); Settle();
        return (w, w.ProgramActive(Mahn)!);
    }

    [AvaloniaTheory(DisplayName = "T-0830 (1) Mahnungen: Text in „Kunde“, dann sofort minimieren, wechseln oder schließen – kein Absturz, der Text steht im Dokument, das Fenster ist wirklich weg")]
    [InlineData("taskleiste")]
    [InlineData("knopf")]
    [InlineData("andere-seite")]
    [InlineData("schliessen")]
    public void Minimieren(string weg)
    {
        var (w, d) = Auf();
        try
        {
            w.Show("notizen"); Settle(); w.Show(Mahn); Settle(); // ein zweites Fenster dahinter
            var id = w.Windows.Active!.Id; var t = w.Find<TextBox>("mn-f-kunde"); t.BringIntoView(); Settle(); t.Focus(); Settle(); Assert.True(t.IsFocused); t.SelectAll(); w.KeyTextInput("Gasthaus Linde"); Settle();
            switch (weg) { case "taskleiste": w.TaskbarClick(id); break; case "knopf": w.Find<Button>("win-min-" + id).Press(); break; case "andere-seite": w.CycleWindows(1); break; default: w.CloseWindow(id); break; }
            Settle();
            Assert.Contains("Gasthaus Linde", d.Data.ToJsonString());
            if (weg is "taskleiste" or "knopf") Assert.True(w.Windows.Get(id)!.Minimized); else if (weg == "schliessen") Assert.Null(w.Windows.Get(id));
            Assert.NotEqual(Mahn, w.CurrentView); Assert.NotEqual(id, w.Windows.Active?.Id);
            w.Show(Mahn); Settle(); Assert.Equal("Gasthaus Linde", w.Find<TextBox>("mn-f-kunde").Text);
        }
        finally { w.Close(); }
    }
}
