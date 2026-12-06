using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.App;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>Design-41-Übertragung: Studiofilter, Suche und Einstellungsabschnitte schalten wirklich um.</summary>
public class Design41RolloutTests
{
    static void Press(Button b) { b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Dispatcher.UIThread.RunJobs(); }
    static void Type(TextBox box, string text) { box.Text = text; Dispatcher.UIThread.RunJobs(); }

    [AvaloniaFact(DisplayName = "Alle Studios: Bereich und Suche filtern die Karten, Alle zeigt wieder alles")]
    public void Studio_filter_and_search()
    {
        var (w, _, _) = Ui.Open();
        w.Show("studios");
        var all = w.GetLogicalDescendants().OfType<Button>().Count(b => b.Name?.StartsWith("studio-card-") == true);
        Assert.True(all >= 37, $"nur {all} Karten");
        Press(w.Find<Button>("studio-filter-business")!);
        var biz = w.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith("studio-card-") == true).Select(b => b.Name).ToList();
        Assert.Contains("studio-card-STUDIO-ONLINE-BUSINESS-01", biz);
        Assert.DoesNotContain("studio-card-CORE-05", biz);
        Assert.True(biz.Count < all);
        Type(w.Find<TextBox>("txt-studio-search")!, "Rechnung");
        var narrowed = w.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith("studio-card-") == true).Select(b => b.Name).ToList();
        Assert.Contains("studio-card-SPEC-11", narrowed);
        Assert.DoesNotContain("studio-card-STUDIO-ONLINE-BUSINESS-01", narrowed);
        Press(w.Find<Button>("studio-filter-alle")!);
        Type(w.Find<TextBox>("txt-studio-search")!, "Brief");
        var found = w.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith("studio-card-") == true).Select(b => b.Name).ToList();
        Assert.Contains("studio-card-STUDIO-LETTER-01", found);
        Assert.DoesNotContain("studio-card-CORE-06", found);
        Press(w.Find<Button>("studio-filter-alle")!);
        Assert.True(w.GetLogicalDescendants().OfType<Button>().Count(b => b.Name?.StartsWith("studio-card-") == true) >= 37);
        w.Close();
    }

    // T-0816c (D11, Entscheidung des Nutzers 04.12.2026): alle Abschnitte stehen jetzt untereinander auf einer Seite; die Sprungmarken
    // (gleiche Namen settings-nav-*) bringen den Abschnitt in Sicht (eigener Test T0816cDesign_Ui), statt die anderen auszublenden.
    // Früher prüfte dieser Test das Ausblenden der übrigen Abschnitte – das ist die bewusst geänderte Vorgabe.
    [AvaloniaFact(DisplayName = "Einstellungen: Sprungmarken führen zu jedem Abschnitt, alle Abschnitte bleiben auf der Seite, Aussehen steht zuerst")]
    public void Settings_sections()
    {
        var (w, _, _) = Ui.Open();
        w.Show("settings");
        Assert.True(w.Find<Button>("theme-dunkel")!.IsVisible);
        Assert.True(w.Find<StackPanel>("settings-section-bedienung")!.IsVisible);
        Press(w.Find<Button>("settings-nav-bedienung")!);
        Assert.True(w.Find<StackPanel>("settings-section-bedienung")!.IsVisible);
        Assert.True(w.Find<Button>("size-100")!.IsVisible);
        Assert.True(w.Find<StackPanel>("settings-section-aussehen")!.IsVisible);
        Press(w.Find<Button>("settings-nav-hintergrund")!);
        Assert.True(w.Find<Button>("wall-bergsee-nacht")!.IsVisible);
        Press(w.Find<Button>("settings-nav-aussehen")!);
        Assert.True(w.Find<Button>("theme-dunkel")!.IsVisible);
        // T-0816c2 (K8): jede Sprungmarke bringt ihren Abschnitt wirklich in den sichtbaren Bereich (IsVisible allein sagt das nicht)
        foreach (var id in new[] { "start", "aussehen", "mehr", "farbe", "bedienung", "hintergrund" })
        {
            Press(w.Find<Button>("settings-nav-" + id)!);
            for (var i = 0; i < 4; i++) { Dispatcher.UIThread.RunJobs(); w.UpdateLayout(); }
            var sec = w.Find<StackPanel>("settings-section-" + id)!;
            var scroll = Avalonia.VisualTree.VisualExtensions.GetVisualAncestors(sec).OfType<ScrollViewer>().First();
            var at = Avalonia.VisualExtensions.TranslatePoint(sec, new Avalonia.Point(0, 0), scroll);
            Assert.True(at is { } p && p.Y >= -1 && p.Y < scroll.Viewport.Height - 24, $"{id}: Abschnitt nicht im sichtbaren Bereich (oben bei {at?.Y:0} px, sichtbar 0–{scroll.Viewport.Height:0} px)");
        }
        w.Close();
    }

    [AvaloniaFact(DisplayName = "KI: die Seite lässt sich erneut öffnen, Status bleibt „Nicht verbunden“")]
    public void Ki_reopen_keeps_status()
    {
        var (w, _, _) = Ui.Open();
        w.Show("ki"); w.Show("settings"); w.Show("ki");
        Assert.Equal("Nicht verbunden", w.Find<TextBlock>("ki-status")!.Text);
        Assert.False(w.Find<TextBox>("ki-input")!.IsEnabled);
        w.Close();
    }
}
