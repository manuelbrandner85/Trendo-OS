using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.VisualTree;
using Trendo.Core.Programs;
using Xunit;
using Avalonia;
using static Trendo.App.Tests.StartMenu_Ui; 

namespace Trendo.App.Tests;

/// <summary>T-0823k Garten in der Oberfläche: erklärtes Einsetzen und eigener Abstand (25), Zählweise der Anbaupause, lesbare Auswahl in der Pflanzenliste (30).</summary>
[Collection("Claude")]
public class T0823kGarten_Ui
{
    const string GK = MainWindow.GartenKey;
    static ProgramDocument Open(MainWindow w, string tpl) { w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Einfach); w.Show(GK); var d = w.ProgramNew(GK, tpl); w.Show(GK); Settle(); return d; }
    static void Waehle(MainWindow w, string id) { w.Find<ListBox>("ga-liste").SelectedItem = w.Find<ListBox>("ga-liste").Items.OfType<ListBoxItem>().First(i => i.Name == "ga-p-" + id); Settle(); }
    static void Tippe(MainWindow w, string feld, string text) { var t = w.Find<TextBox>(feld); t.BringIntoView(); t.Focus(); t.Text = text; w.Find<TextBox>("ga-suche").Focus(); Settle(); }

    [AvaloniaFact(DisplayName = "T-0823k 25: Zuckermelone einsetzen erklärt, warum nichts passt; kleinerer Abstand am Streifen hilft, leeres Feld setzt ihn zurück")]
    public void Melone()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, "leer"); w.GaNeu(d, "beet"); w.Show(GK); Settle(); Waehle(w, "melone"); RealClick(w, w.Find<Button>("ga-k-setzen")); Settle();
            var m = w.ProgramMessage(GK); Assert.Contains("198 × 183 cm", m); Assert.Contains("Samentüte", m);
            Tippe(w, "ga-s-reihe-0", "100"); Tippe(w, "ga-s-abstand-0", "60"); Assert.Contains("3 Pflanzen", w.Find<TextBlock>("ga-s-0").Text);
            Tippe(w, "ga-s-reihe-0", "-5"); Assert.Contains("3 Pflanzen", w.Find<TextBlock>("ga-s-0").Text);
            Tippe(w, "ga-s-reihe-0", ""); Assert.Equal("198", w.Find<TextBox>("ga-s-reihe-0").Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k 25: Die Fruchtfolge nennt, wie die Anbaupause zählt; die Pflanzenliste markiert Termine, die man prüfen soll")]
    public void Zaehlweise()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, "beispiel"); Assert.Contains(w.Find<ListBox>("ga-liste").Items.OfType<ListBoxItem>().First(i => i.Name == "ga-p-knoblauch").GetVisualDescendants().Concat(((Panel)w.Find<ListBox>("ga-liste").Items.OfType<ListBoxItem>().First(i => i.Name == "ga-p-knoblauch").Content!).Children).OfType<TextBlock>(), t => t.Text!.Contains("Termin prüfen"));
            w.GaZeige(d, "folge"); w.Show(GK); Settle(); Assert.Contains(w.GetVisualDescendants().OfType<TextBlock>(), t => t.Text is { } s && s.Contains("So zählt Trendo") && s.Contains("2030"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k 30: Gewählte Pflanze in der Liste hat Kontrast ab 4,5:1, beide Zeilen, auch mit Fokus und beim Überfahren")]
    public void Auswahl_lesbar()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Open(w, "beispiel"); Waehle(w, "moehre"); var z = w.Find<ListBoxItem>("ga-p-moehre"); z.BringIntoView(); Settle(); Pruefe("gewählt");
            var mitte = z.TranslatePoint(new(z.Bounds.Width / 2, z.Bounds.Height / 2), w)!.Value; w.MouseMove(mitte, RawInputModifiers.None); Settle(); Pruefe("überfahren"); z.Focus(NavigationMethod.Tab); Settle(); Pruefe("Fokus");
            void Pruefe(string was)
            {
                var pr = z.GetVisualDescendants().OfType<ContentPresenter>().First(); var basis = Color.Parse("#17181C"); var grund = Misch(((ISolidColorBrush)pr.Background!).Color, pr.Background!.Opacity, basis);
                foreach (var t in ((Panel)z.Content!).Children.OfType<TextBlock>()) { var schrift = Misch(((ISolidColorBrush)t.Foreground!).Color, t.Opacity, grund); Assert.True(T0823kMcu_Ui.Kontrast(schrift, grund) >= 4.5, $"{was}, {t.Text}: {T0823kMcu_Ui.Kontrast(schrift, grund):0.0}"); Assert.True(T0823kMcu_Ui.Kontrast(schrift, Colors.White) > T0823kMcu_Ui.Kontrast(grund, Colors.White), was + ": helle Schrift auf Gold"); }
            }
        }
        finally { w.Close(); }
        static Color Misch(Color o, double a, Color u) { a *= o.A / 255.0; byte M(byte x, byte y) => (byte)Math.Round(x * a + y * (1 - a)); return Color.FromRgb(M(o.R, u.R), M(o.G, u.G), M(o.B, u.B)); }
    }
}
