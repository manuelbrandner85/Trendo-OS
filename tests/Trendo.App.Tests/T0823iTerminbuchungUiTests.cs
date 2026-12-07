using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Trendo.Core.Business.Termine;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0823i: Die Seite „Terminbuchung“ zeigte je freier Zeit der Woche einen Knopf (montags über 70). Jetzt: Tag wählen, dann dessen freie Zeiten.
/// Feste Uhr für jeden Wochentag, damit das Ergebnis nicht vom Tag des Testlaufs abhängt.</summary>
[Collection("Claude")]
public class T0823iTerminbuchung_Ui
{
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); Assert.True(b.IsEffectivelyEnabled, name + " ist gesperrt"); RealClick(w, b); Settle(); }

    static void Tag(MainWindow w, int i) { var t = w.Find<ListBoxItem>("bk-day-" + i); t.BringIntoView(); Settle(); Assert.True(t.IsEffectivelyEnabled, $"Tag {i} ist gesperrt"); RealClick(w, t); Settle(); Assert.True(t.IsSelected, $"Tag {i} ist nicht gewählt"); }

    static ProgramDocument Neu(MainWindow w, DateTime jetzt, string vorlage, int stufe)
    {
        MainWindow.BookingNowOverride = () => jetzt;
        w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(stufe);
        w.Show(MainWindow.BookingKey); w.ProgramNew(MainWindow.BookingKey, vorlage); w.Show(MainWindow.BookingKey); Settle();
        return w.ProgramActive(MainWindow.BookingKey)!;
    }

    /// <summary>Angebotene Anfangszeiten des gewählten Tages – als Knöpfe oder (bei sehr vielen) in der Liste.</summary>
    static List<string> Angebot(MainWindow w, int tag) => w.TryFind<ComboBox>("bk-slot-list") is { } l
        ? [.. l.Items.OfType<string>()]
        : [.. w.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith($"bk-slot-{tag}-", StringComparison.Ordinal) == true).Select(b => (string)b.Content!)];

    [AvaloniaTheory(DisplayName = "T-0823i Terminbuchung: an jedem Wochentag höchstens 40 Knöpfe in „Einfach“ (feste Uhr)")]
    [InlineData("2026-12-07T00:30", "leer")] // Montag
    [InlineData("2026-12-07T08:00", "beispiel")] // Montag
    [InlineData("2026-12-09T08:00", "leer")] // Mittwoch
    [InlineData("2026-12-13T20:00", "leer")] // Sonntag
    public void Uebersichtlich(string jetzt, string vorlage)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Neu(w, DateTime.Parse(jetzt, CultureInfo.InvariantCulture), vorlage, UserLevel.Einfach);
            w.UpdateLayout(); Settle();
            var r = UebersichtEinfach_Ui.Of(MainWindow.BookingKey, w.ActivePageRoot!);
            Assert.True(r.Buttons <= UebersichtEinfach_Ui.MaxButtons && r.NoWord <= UebersichtEinfach_Ui.MaxNoWord && r.Words <= UebersichtEinfach_Ui.MaxWords,
                $"{jetzt} {vorlage}: {r.Buttons} Knöpfe ({r.All.Count(n => n.StartsWith("bk-slot-", StringComparison.Ordinal))} freie Zeiten), {r.NoWord} ohne Wort, {r.Words} Wörter");
        }
        finally { MainWindow.BookingNowOverride = null; w.ProgramSetLevel(UserLevel.Profi); w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0823i Terminbuchung: jede freie Zeit der Woche bleibt wählbar – Tag für Tag genau die Zeiten des Fachkerns, auch bei 5-Minuten-Raster")]
    [InlineData(30)]
    [InlineData(5)]
    public void Jede_Zeit_waehlbar(int raster)
    {
        var jetzt = new DateTime(2026, 12, 7, 0, 30, 0);
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Neu(w, jetzt, "leer", UserLevel.Einfach);
            w.BookingChange(d, "Raster", s => { s.Typen[0].Raster = raster; s.Anbieter = "Praxis Muster"; return 0; }); w.Show(MainWindow.BookingKey); Settle(); // Name eingetragen: Karte „erster Schritt“ ist weg
            var montag = new DateOnly(2026, 12, 7); var gesamt = 0;
            for (var i = 0; i < 7; i++)
            {
                var soll = Terminbuchung.FreieZeiten(MainWindow.BookingOf(d), "t1", montag.AddDays(i), montag.AddDays(i), jetzt).Select(x => x.Start.ToString("HH:mm", CultureInfo.InvariantCulture)).ToList();
                var tag = w.Find<ListBoxItem>("bk-day-" + i);
                Assert.Equal(soll.Count > 0, tag.IsEffectivelyEnabled);
                if (soll.Count == 0) continue;
                Tag(w, i);
                Assert.Equal(soll, Angebot(w, i)); gesamt += soll.Count;
                var r = UebersichtEinfach_Ui.Of(MainWindow.BookingKey, w.ActivePageRoot!);
                Assert.True(r.Buttons <= UebersichtEinfach_Ui.MaxButtons, $"Tag {i}, Raster {raster}: {r.Buttons} Knöpfe");
            }
            Assert.True(gesamt > (raster == 5 ? 300 : 50), $"nur {gesamt} freie Zeiten");
        }
        finally { MainWindow.BookingNowOverride = null; w.ProgramSetLevel(UserLevel.Profi); w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0823i Terminbuchung: anderen Tag wählen, letzte Zeit des Tages nehmen, Buchung eintragen – als Knopf und aus der Liste")]
    [InlineData(30, "16:30")]
    [InlineData(5, "16:30")]
    public void Anderer_Tag_buchen(int raster, string zeit)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Neu(w, new DateTime(2026, 12, 7, 0, 30, 0), "leer", UserLevel.Profi);
            w.BookingChange(d, "Raster", s => s.Typen[0].Raster = raster); w.Show(MainWindow.BookingKey); Settle();
            Tag(w, 3); // Donnerstag
            if (raster == 5)
            {
                var l = w.Find<ComboBox>("bk-slot-list");
                l.SelectedItem = zeit; l.Focus(); Settle(); Assert.Null(w.TryFind<TextBlock>("bk-new-time")); // T-0823k: wählen allein übernimmt nicht, erst Enter
                w.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None); Settle();
            }
            else Tap(w, w.GetLogicalDescendants().OfType<Button>().Single(b => b.Name?.StartsWith("bk-slot-3-", StringComparison.Ordinal) == true && (string)b.Content! == zeit).Name!);
            Assert.Contains(zeit, w.Find<TextBlock>("bk-new-time").Text);
            w.Find<TextBox>("bk-new-name").Text = "Erika Muster";
            Tap(w, "bk-new-save");
            var b = MainWindow.BookingOf(w.ProgramActive(MainWindow.BookingKey)!).Buchungen.Single();
            Assert.Equal(("Erika Muster", "2026-12-10T" + zeit), (b.Name, b.Start));
            Assert.DoesNotContain(zeit, Angebot(w, 3)); // Tag bleibt gewählt, die Zeit ist weg
            Assert.NotEmpty(Angebot(w, 3));
        }
        finally { MainWindow.BookingNowOverride = null; w.Close(); }
    }
}
