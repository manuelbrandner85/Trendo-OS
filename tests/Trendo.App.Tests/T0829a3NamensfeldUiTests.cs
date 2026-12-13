using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core.Buero;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0829a2, zweite Abnahme: Ein offenes einzeiliges Feld auf der Seite verdeckt die Zeile darunter nicht.</summary>
public class T0829a3Namensfeld_Ui
{
    [AvaloniaTheory(DisplayName = "T-0829a2 (2. Abnahme) Name und jede andere einzeilige Angabe auf der Seite: das offene Feld endet über der nächsten Zeile und zeigt den ganzen Text")]
    [InlineData("klassisch", 0)] [InlineData("modern", 0)] [InlineData("kompakt", 0)] [InlineData("klassisch", 0.8)] [InlineData("modern", 1.4)]
    public void Offen(string layout, double abstand)
    {
        var a = CvBeispiel.Akte(); a.Cv.Layout = layout; a.Cv.Abstand = abstand; var n = 0;
        foreach (var (satz, nr) in CvSatz.Lebenslauf(a.Cv).Seiten.Select((s, i) => (s, i + 1)))
        {
            var b = new SatzBlatt(satz, nr, f => CvFeld.Lies(a, f)); var w = new Window { Width = 900, Height = 1300, Content = new ScrollViewer { Content = b } }; w.Show();
            try
            {
                foreach (var f in satz.Felder().Where(f => CvFeld.Lies(a, f.Feld) is { Mehrzeilig: false } && f.H < f.Erstes.H * 1.5))
                {
                    Assert.True(b.Bearbeite(f.Feld)); StartMenu_Ui.Settle(); var t = b.Offen!; n++;
                    foreach (var z in satz.Teile.Where(z => z.Art == "text" && z.Text.Length > 0 && z.Feld != f.Feld && z.Y > f.Y + f.H / 2 && (z.X + z.W) * SatzBlatt.M > t.Bounds.X && z.X * SatzBlatt.M < t.Bounds.Right))
                        Assert.True(t.Bounds.Bottom <= z.Y * SatzBlatt.M + 0.5, $"„{f.Feld}“ endet bei {t.Bounds.Bottom:0.0}, „{z.Text}“ beginnt bei {z.Y * SatzBlatt.M:0.0}");
                    Assert.True(t.Bounds.Y <= f.Y * SatzBlatt.M + 2 && t.Bounds.Height >= t.FontSize * 1.1 + 3, $"„{f.Feld}“ schneidet den Text ab ({t.Bounds})");
                }
            }
            finally { w.Close(); }
        }
        Assert.True(n > 5, $"nur {n} Felder");
    }
}
