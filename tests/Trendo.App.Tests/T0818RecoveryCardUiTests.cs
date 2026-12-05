using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0818: Die Wiederherstellen-Karte (<c>RecoveryCardView</c>) in einer schmalen Spalte – hier die Noten-Ansicht im Musik-Studio (462 px).
/// Vorher dockten „Wiederherstellen“ und „Verwerfen“ rechts in derselben Zeile wie der Titel: Der Titel bekam 28 px, brach Zeichen für Zeichen um (412 px hoch),
/// und die Knöpfe rutschten weit unter die Karte – mit Design A (höhere Fensterfläche) genau unter die Abspielleiste.
/// Geprüft: Knöpfe und Titel liegen innerhalb der Karte, der Titel hat Platz, der Knopf ist mit einem echten Klick erreichbar.</summary>
public class T0818RecoveryCard_Ui
{
    static Rect At(Control c, Visual root) => new(c.TranslatePoint(default, root) ?? default, c.Bounds.Size);
    static Control Named(MainWindow w, string name) => w.GetVisualDescendants().OfType<Control>().Single(c => c.Name == name && c.IsEffectivelyVisible);

    [AvaloniaFact(DisplayName = "T-0818 Wiederherstellen-Karte in schmaler Spalte: Knöpfe und Titel bleiben in der Karte, Knopf ist anklickbar")]
    public void Karte_in_schmaler_Spalte()
    {
        MainWindow.LinkTypingDelay = TimeSpan.FromMilliseconds(300);
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100; Settle();
        static void Open(MainWindow x) { x.Show("musik-studio"); x.MsPage("studio"); Settle(); x.Find<Button>("ms-mode-noten").Press(); Settle(); }
        MainWindow? w2 = null;
        try
        {
            Open(w);
            w.MsRollToggle(60, 0); w.Show("musik-studio"); Settle();
            var until = DateTime.Now + MainWindow.LinkTypingDelay + TimeSpan.FromMilliseconds(300);
            while (DateTime.Now < until) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
            Settle();
            w.ProgramAutosaveAll();
            w.Close();

            w2 = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher()), new AppOptions(root, null, 0, Isolated: true), new Probe("browser"));
            w2.ProgramSetLevel(UserLevel.Erweitert); w2.FreigabeConfirm = _ => Task.FromResult(true); w2.Width = 1600; w2.Height = 1100; w2.Show(); Settle();
            Open(w2);

            var card = At(Named(w2, "ms-roll-recovery"), w2);
            Assert.True(card.Width < 520, $"Gegenprobe: Die Karte soll schmal sein (Breite {card.Width:0})");
            foreach (var name in new[] { "ms-roll-restore-0", "ms-roll-discard-0" })
            {
                var b = At(Named(w2, name), w2);
                Assert.True(card.Contains(b.TopLeft) && card.Contains(b.BottomRight), $"{name} {b} liegt nicht in der Karte {card}");
            }
            var title = w2.GetVisualDescendants().OfType<TextBlock>().Single(t => t.IsEffectivelyVisible && (t.Text ?? "").StartsWith("„Melodie", StringComparison.Ordinal));
            var tr = At(title, w2);
            Assert.True(tr.Width >= 200, $"Titel nur {tr.Width:0} px breit – wird Zeichen für Zeichen umgebrochen");
            Assert.True(card.Contains(tr.BottomRight), $"Titel {tr} ragt aus der Karte {card}");
            var player = At(Named(w2, "ms-player"), w2);
            Assert.True(card.Bottom <= player.Top, $"Karte {card} reicht unter die Abspielleiste {player}");

            RealClick(w2, w2.Find<Button>("ms-roll-restore-0")); Settle();
            Assert.Equal("60@0", string.Join(",", w2.MsRoll.Notes.Select(n => n.Pitch + "@" + n.Start)));
        }
        finally { w2?.Close(); }
    }
}
