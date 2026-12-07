using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0823k Terminbuchung: erster Schritt als Streifen über der Woche (20); Zeitenliste mit Tasten, Einzahl und Belegtes an vollen Tagen (27).</summary>
[Collection("Claude")]
public class T0823kTermin_Ui
{
    const string K = MainWindow.BookingKey;
    static ProgramDocument Neu(MainWindow w, int stufe = UserLevel.Einfach, double b = 1600, double h = 1000)
    {
        MainWindow.BookingNowOverride = () => new DateTime(2026, 12, 7, 0, 30, 0); w.Width = b; w.Height = h; w.ProgramSetLevel(stufe); w.Show(K); w.ProgramNew(K, "leer"); w.Show(K); Settle(); return w.ProgramActive(K)!;
    }
    static Rect Wo(MainWindow w, Control c) => new(c.TranslatePoint(new(0, 0), w)!.Value, c.TranslatePoint(new(c.Bounds.Width, c.Bounds.Height), w)!.Value); // kleine Fenster zeichnen verkleinert
    static void Taste(MainWindow w, PhysicalKey k) { w.KeyPressQwerty(k, RawInputModifiers.None); w.KeyReleaseQwerty(k, RawInputModifiers.None); Settle(); }

    [AvaloniaTheory(DisplayName = "T-0823k 20: Der erste Schritt liegt als Streifen über der Woche und verdeckt nichts")]
    [InlineData(UserLevel.Einfach, 1600, 1000)]
    [InlineData(UserLevel.Profi, 1100, 700)]
    public void Streifen(int stufe, double b, double h)
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            Neu(w, stufe, b, h); w.UpdateLayout(); Settle(); var karte = Wo(w, w.Find<Border>("prog-first")); var arbeit = Wo(w, w.Find<StackPanel>("bk-work"));
            Assert.True(karte.Bottom <= arbeit.Top + 0.5, $"Karte bis {karte.Bottom:0}, Inhalt ab {arbeit.Top:0}"); Assert.True(karte.Height is > 30 and < 140, $"Streifen {karte.Height:0} px hoch");
            RealClick(w, w.Find<Button>("prog-first-step")); Settle(); Assert.NotNull(w.TryFind<TextBox>("bk-f-anbieter"));
        }
        finally { MainWindow.BookingNowOverride = null; w.ProgramSetLevel(UserLevel.Profi); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k 20: Im normalen Fenster mit Knopfleiste nimmt der Streifen höchstens 110 px und höchstens ein Viertel der Arbeitsfläche – in allen Programmen mit Streifen")]
    public void Streifen_laesst_platz()
    {
        var (w, _, _) = Ui.Open(); var fehler = new List<string>(); var geprueft = 0;
        try
        {
            w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Erweitert);
            foreach (var s in MainWindow.Programs.Values.Where(s => s.FirstStepStreifen).ToList())
            {
                w.Show(s.Key); w.ProgramNew(s.Key, s.Templates[0].Id); w.Show(s.Key); Settle(); w.UpdateLayout(); Settle();
                if (w.GetVisualDescendants().OfType<Border>().FirstOrDefault(c => c.Name == "prog-first" && c.IsEffectivelyVisible) is not { } k) continue;
                var ws = k.GetVisualAncestors().OfType<Control>().First(c => c.Name == "prog-workspace"); geprueft++;
                if (k.Bounds.Height > 110 || k.Bounds.Height > ws.Bounds.Height / 4) fehler.Add($"{s.Key}: Streifen {k.Bounds.Height:0} von {ws.Bounds.Height:0} px");
            }
            Assert.True(fehler.Count == 0, string.Join("; ", fehler)); Assert.True(geprueft >= 15, $"nur {geprueft} Programme geprüft");
        }
        finally { w.ProgramSetLevel(UserLevel.Profi); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k 20: Außer im Videoschnitt verdeckt der erste Schritt in keinem Programm Knöpfe oder Felder des leeren Dokuments (1600 × 1000, Einfach, ganzes Fenster)")]
    public void Kein_programm_verdeckt()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); var fehler = new List<string>(); var geprueft = 0;
        try
        {
            w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Einfach);
            foreach (var s in MainWindow.Programs.Values.Where(s => s.FirstStep is not null && s.Key != "schnitt").ToList()) // Videoschnitt: V-02 schreibt die Karte mittig vor; dahinter liegen nur Abspielknöpfe, die ohne Stück nichts tun
            {
                w.Show(s.Key); w.ProgramNew(s.Key, s.Templates[0].Id); w.Show(s.Key); Settle();
                if (w.GetVisualDescendants().OfType<Button>().FirstOrDefault(c => c.Name == "win-max-" + s.Key && c.IsEffectivelyVisible) is { } max) { RealClick(w, max); Settle(); }
                w.UpdateLayout(); Settle();
                if (w.GetVisualDescendants().OfType<Border>().FirstOrDefault(c => c.Name == "prog-first" && c.IsEffectivelyVisible) is not { } k) continue;
                var r = Wo(w, k); var ws = k.GetVisualAncestors().OfType<Control>().First(c => c.Name == "prog-workspace"); geprueft++;
                var zu = ws.GetVisualDescendants().OfType<Control>().Where(c => c is (Button or TextBox or ComboBox or ListBoxItem or CheckBox or Slider) && c.TemplatedParent is null && c.IsEffectivelyVisible && c.IsEffectivelyEnabled && !k.IsVisualAncestorOf(c) && Wo(w, c).Intersects(r)).Select(c => c.Name ?? c.GetType().Name).ToList();
                if (zu.Count > 0) fehler.Add($"{s.Key}: {string.Join(", ", zu.Take(5))}");
            }
            Assert.True(fehler.Count == 0, string.Join("\n", fehler)); Assert.True(geprueft >= 40, $"nur {geprueft} Programme geprüft");
        }
        finally { w.ProgramSetLevel(UserLevel.Profi); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k 27: In der Zeitenliste wandern die Pfeiltasten, Enter übernimmt, Esc und Weggehen lassen alles beim Alten; auch aufgeklappt")]
    public void Zeitenliste()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            var d = Neu(w, UserLevel.Profi); w.BookingChange(d, "Raster", s => { s.Typen[0].Raster = 5; s.Anbieter = "Praxis Muster"; return 0; }); w.Show(K); Settle();
            ComboBox L() => w.Find<ComboBox>("bk-slot-list"); L().BringIntoView(); Settle(); L().Focus(NavigationMethod.Tab); Settle();
            for (var i = 0; i < 3; i++) Taste(w, PhysicalKey.ArrowDown);
            Assert.Equal(2, L().SelectedIndex); Assert.Null(w.TryFind<TextBlock>("bk-new-time"));
            Taste(w, PhysicalKey.Escape); Assert.Equal(-1, L().SelectedIndex); Assert.Null(w.TryFind<TextBlock>("bk-new-time"));
            Taste(w, PhysicalKey.ArrowDown); w.Find<ListBoxItem>("bk-day-0").Focus(NavigationMethod.Tab); Settle(); Assert.Equal(-1, L().SelectedIndex); Assert.Null(w.TryFind<TextBlock>("bk-new-time"));
            L().Focus(NavigationMethod.Tab); Settle(); Taste(w, PhysicalKey.ArrowDown); Taste(w, PhysicalKey.ArrowDown); var zeit = (string)L().SelectedItem!; Taste(w, PhysicalKey.Enter);
            Assert.Contains(zeit, w.Find<TextBlock>("bk-new-time").Text);
            // aufgeklappt: Enter auf dem Eintrag übernimmt beim Schließen
            L().BringIntoView(); L().Focus(NavigationMethod.Tab); Settle(); L().IsDropDownOpen = true; Settle(); Assert.Contains(zeit, w.Find<TextBlock>("bk-new-time").Text);
            L().SelectedIndex = 7; zeit = (string)L().SelectedItem!; L().IsDropDownOpen = false; Settle(); Assert.Contains(zeit, w.Find<TextBlock>("bk-new-time").Text);
        }
        finally { MainWindow.BookingNowOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k 27: „1 freie Zeit“ in der Einzahl; ein voller Tag ist per Taste erreichbar, Vorleser und Anzeige nennen das Belegte")]
    public void Voller_tag()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            var d = Neu(w); w.BookingChange(d, "Zeiten", s => { s.Anbieter = "Praxis Muster"; s.Typen[0].Raster = s.Typen[0].Dauer; s.Typen[0].VorlaufStunden = 0; s.Woche = ["09:00-12:00", "", "", "", "", "", ""]; s.Woche[1] = Fenster(s.Typen[0].Dauer); s.Woche[2] = Fenster(s.Typen[0].Dauer); return 0; });
            w.Show(K); Settle(); Assert.Contains("1 freie Zeit", AutomationProperties.GetName(w.Find<ListBoxItem>("bk-day-1"))!); Assert.DoesNotContain("1 freie Zeiten", AutomationProperties.GetName(w.Find<ListBoxItem>("bk-day-1"))!);
            w.BookingBook(d, "t1", new DateTime(2026, 12, 8, 9, 0, 0), "Erika Muster", "", "", ""); w.Show(K); Settle();
            var tag = w.Find<ListBoxItem>("bk-day-1"); Assert.True(tag.IsEffectivelyEnabled, "voller Tag ist gesperrt"); Assert.Contains("nichts frei", AutomationProperties.GetName(tag)!); Assert.Contains("Erika Muster", AutomationProperties.GetName(tag)!);
            var mo = w.Find<ListBoxItem>("bk-day-0"); mo.BringIntoView(); RealClick(w, mo); Settle(); mo.Focus(NavigationMethod.Tab); Settle(); Taste(w, PhysicalKey.ArrowRight);
            Assert.True(w.Find<ListBoxItem>("bk-day-1").IsSelected); Assert.Contains("Erika Muster", w.Find<TextBlock>("bk-slots-belegt").Text); Assert.False(w.Find<ListBoxItem>("bk-day-4").IsEffectivelyEnabled);
        }
        finally { MainWindow.BookingNowOverride = null; w.ProgramSetLevel(UserLevel.Profi); w.Close(); }
        static string Fenster(int min) => $"09:00-{new TimeOnly(9, 0).AddMinutes(min):HH:mm}";
    }
}
