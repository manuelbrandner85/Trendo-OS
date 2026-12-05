using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>Klickt jede Studio-Kachel über den echten Eingabeweg (Maus runter/hoch an der Bildschirmstelle), nicht über das Click-Ereignis.</summary>
public class StudioClickTests
{
    static void RealClick(Window w, Control c)
    {
        Dispatcher.UIThread.RunJobs();
        var p = c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), w) ?? throw new InvalidOperationException("nicht sichtbar: " + c.Name);
        // Was liegt wirklich an dieser Stelle? (fängt verdeckte/überlagerte Kacheln ab)
        var hit = w.InputHitTest(p) as Visual;
        Assert.True(hit is not null && (hit == c || hit.GetVisualAncestors().Contains(c)), $"{c.Name}: an der Stelle liegt {hit?.GetType().Name} statt der Kachel");
        w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left);
        for (var i = 0; i < 20; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); }
    }

    static async Task Settle() { for (var i = 0; i < 50; i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(10); } }

    /// <summary>T-0817: wie <see cref="Settle"/> (höchstens 50 × 10 ms), endet aber, sobald <paramref name="fertig"/> gilt – danach noch drei Runden
    /// für Nacharbeit. Vorher wartete jeder Schritt immer volle 0,5 s (bei 120 Karten × 3 Schritten über 3 Minuten reines Warten).
    /// Schlägt eine Karte fehl, wartet es wie bisher die volle Zeit, und die Prüfung danach wird rot.</summary>
    static async Task SettleBis(Func<bool> fertig)
    {
        for (var i = 0; i < 50 && !fertig(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(10); }
        for (var i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(10); }
    }

    /// <summary>Liegt die Mitte von <paramref name="c"/> sichtbar und unverdeckt im Fenster (dieselbe Prüfung wie in <see cref="RealClick"/>)?</summary>
    static bool Klickbar(Window w, Control c)
    {
        if (!c.IsEffectivelyVisible || c.Bounds.Width <= 0) return false;
        var p = c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), w);
        return p is { } q && w.InputHitTest(q) is Visual hit && (hit == c || hit.GetVisualAncestors().Contains(c));
    }

    static List<Button> Buttons(Window w, string prefix) => w.GetVisualDescendants().OfType<Button>().Where(b => b.Name?.StartsWith(prefix) == true && b.IsEffectivelyVisible).ToList();

    [AvaloniaFact(DisplayName = "Startseite: die neun bekannten Studios öffnen aus dem Startmenü per echtem Mausklick eine eigene Seite")]
    public async Task Startseite_Kacheln()
    {
        var (w, _, _) = Ui.Open();
        string[] ids = ["STUDIO-ONLINE-BUSINESS-01", "STUDIO-LETTER-01", "CORE-05", "CORE-06", "SYS-10", "CORE-02", "CORE-08", "CORE-07", "CORE-11"];
        foreach (var id in ids)
        {
            w.Show("start"); await SettleBis(() => Buttons(w, "start-button") is [var s] && Klickbar(w, s));
            Assert.Equal("start", w.CurrentView); // T-0817: kein Nachlauf des vorigen Klicks verfälscht den nächsten
            RealClick(w, Buttons(w, "start-button").Single()); await SettleBis(() => w.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "sm-az-" + id));
            var item = w.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "sm-az-" + id);
            item.BringIntoView(); await SettleBis(() => Buttons(w, "sm-az-" + id) is [var b] && Klickbar(w, b));
            RealClick(w, Buttons(w, "sm-az-" + id).Single()); await SettleBis(() => w.CurrentView is not ("start" or "studios" or "studio-deps")); // T-0817: OpenStudio zeigt erst „studio-deps“, dann die Seite
            Assert.NotEqual("start", w.CurrentView);
            Assert.NotEqual("studios", w.CurrentView);
            NurMitWerkzeugBedarf(w, id); // T-0817
        }
    }

    [AvaloniaFact(DisplayName = "Alle Studios + Bereiche: jede Karte ist klickbar und führt aus der Liste heraus")]
    public async Task Alle_Studios_Karten()
    {
        var (w, _, _) = Ui.Open();
        w.Show("studios"); await Settle();
        var names = Buttons(w, "studio-card-").Select(b => b.Name!).ToList();
        Assert.True(names.Count > 20, $"nur {names.Count} Karten");
        foreach (var n in names)
        {
            Rundgang.Zeige(w, "studios"); await SettleBis(() => Buttons(w, n).Count == 1); // T-0817: Fenster der vorher geöffneten Karten zu, sonst quadratisch langsam
            Assert.Equal("studios", w.CurrentView); // T-0817: kein Nachlauf des vorigen Klicks verfälscht den nächsten
            var card = Buttons(w, n).Single();
            card.BringIntoView(); await SettleBis(() => Klickbar(w, card));
            RealClick(w, card); await SettleBis(() => w.CurrentView is not ("studios" or "studio-deps")); // T-0817: OpenStudio zeigt erst „studio-deps“, dann die Seite
            Assert.NotEqual("studios", w.CurrentView);
            NurMitWerkzeugBedarf(w, n["studio-card-".Length..]); // T-0817
        }
    }

    // T-0817: „studio-deps“ darf nur bleiben, wenn das Studio Programme braucht (dann fehlt auf diesem PC eines – je nach Rechner
    // ein legitimes Ergebnis). Ein Studio ohne Werkzeugbedarf, das dort hängen bleibt, ist ein Fehler.
    static void NurMitWerkzeugBedarf(MainWindow w, string studio)
    {
        if (w.CurrentView == "studio-deps")
            Assert.True(Trendo.Core.StudioTools.Required.ContainsKey(studio), $"{studio}: bleibt auf „studio-deps“, braucht aber keine Programme");
    }

    [AvaloniaFact(DisplayName = "Jedes Studio mit Status IMPLEMENTED hat einen eigenen Bereich (keine Sackgasse)")]
    public void Kein_gebautes_Studio_ohne_Seite()
    {
        var (w, _, _) = Ui.Open();
        var missing = w.Studios.Where(s => s.ImplementationStatus is "IMPLEMENTED" or "TESTED" or "ACCEPTED" or "RELEASED" or "IN_PROGRESS" && w.PageForStudio(s.Id) is null).Select(s => s.Id).ToList();
        Assert.True(missing.Count == 0, "ohne Seite: " + string.Join(", ", missing));
    }
}
