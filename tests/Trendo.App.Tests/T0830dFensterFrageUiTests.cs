using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Trendo.App;
using Xunit;
using static Trendo.App.Tests.T0829b;

namespace Trendo.App.Tests;

/// <summary>T-0830d: Die Rückfrage beim Schließen eines Programmfensters hält sich an die Regeln aus T-0829f6. Kein Netz, keine KI.</summary>
[Collection("Claude")]
public class T0830dFensterFrage_Ui
{
    const string K = "stammbaum-programm", Feld = "fam-ev-date-0", Text = "irgendwann im Mai";

    [AvaloniaTheory(DisplayName = "T-0830d Programmfenster mit nicht lesbarem Datum: Doppelklick auf Schließen stellt nur die Frage; erst ein eigener Klick schließt"), InlineData(false), InlineData(true)]
    public void Doppelklick(bool knopf)
    {
        var (w, root) = T0829dHilfe.Fenster("trendo", hoehe: 1500);
        try
        {
            w.ProgramBand = false; w.AutoSaveDocs = false; w.ProgramNew(K, "beispiel"); w.Show(K); Pump();
            var t = Get<TextBox>(w, Feld); t.BringIntoView(); t.Focus(); Pump(); t = Get<TextBox>(w, Feld); t.Text = Text; Pump();
            var zu = "win-close-" + w.Windows.Active!.Id; Klick(w, zu, 2); Assert.Equal(K, w.CurrentView); Assert.Equal(Text, Get<TextBox>(w, Feld).Text); Assert.NotNull(Find<Control>(w, "prog-eingabe"));
            Klick(w, "prog-eingabe-zu", 1); Assert.Equal(K, w.CurrentView); Assert.NotNull(Find<Control>(w, "prog-eingabe")); // gleich hinterher: zählt noch nicht
            Weile(); Klick(w, knopf ? "prog-eingabe-zu" : zu, 1); Assert.DoesNotContain(w.Windows.Stack, x => x.Page == K);
        }
        finally { T0829dHilfe.Zu(w, root, "trendo"); }
    }

    static void Klick(MainWindow w, string name, int mal)
    {
        var c = Get<Control>(w, name); var p = At(w, c); w.MouseMove(p);
        for (var i = 0; i < mal; i++) { w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); Pump(); Takt(w); }
    }
}
